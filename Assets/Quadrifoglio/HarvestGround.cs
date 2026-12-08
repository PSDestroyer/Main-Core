using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    // One brush impression per occupied ground cell. Only nearby tiles submit geometry.
    [System.Serializable]
    internal sealed class HarvestGround
    {
        HarvestGround(){}

        const int CellsPerTile=16;
        const float CellSize=.32f, TileSize=CellsPerTile*CellSize;
        readonly Dictionary<Vector2Int,Dictionary<int,(FieldTool tool,Matrix4x4 pose)>> tiles=new();
        [SerializeField] Mesh[] brushes=new Mesh[3];
        readonly List<Matrix4x4>[] visible={new(),new(),new()};
        readonly Matrix4x4[] batch=new Matrix4x4[511];
        [SerializeField] Material earth;
        readonly Texture2D soilTexture;
        Vector2Int lastTile;
        bool dirty=true;
        Vector3 strokeStart,strokeEnd;
        float strokeTime=float.NegativeInfinity;
        public bool Moving=>Time.time-strokeTime<.54f;

        public HarvestGround(Material earth)
        {
            this.earth=earth;
            soilTexture=PrintSoil();
            earth.mainTexture=soilTexture;earth.SetFloat("_AlphaClip",1);earth.SetFloat("_Cutoff",.48f);
            earth.EnableKeyword("_ALPHATEST_ON");earth.renderQueue=(int)RenderQueue.AlphaTest;
            for(int i=0;i<brushes.Length;i++)brushes[i]=Brush((FieldTool)i);
        }

        static Texture2D PrintSoil()
        {
            const int w=96,h=32;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float u=(x+.5f)/w,v=(y+.5f)/h;
                float grain=Mathf.PerlinNoise(u*27+3,v*7+2);
                float paper=Mathf.PerlinNoise(u*53,v*17+6);
                Color ink=Color.Lerp(new Color32(106,99,70,255),new Color32(168,140,95,255),grain);
                float edge=1-Mathf.Abs(v*2-1);
                ink.a=Mathf.Clamp01(edge*1.45f+grain*.63f+paper*.32f-.31f);
                if(grain+paper<.65f)ink.a*=.36f;
                pixels[y*w+x]=ink;
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,true){name="Broken earth brush",wrapMode=TextureWrapMode.Clamp};
            texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
        }

        static Mesh Brush(FieldTool tool)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
            // Taper both ends so the disturbed earth reads like a dry brushstroke.
            void Ribbon(Vector2 from,Vector2 to,float bow,float thickness)
            {
                var side=new Vector2(to.y-from.y,from.x-to.x).normalized;
                int start=vertices.Count;
                for(int i=0;i<=8;i++){
                    float t=i/8f,s=Mathf.Sin(t*Mathf.PI);
                    var mid=Vector2.Lerp(from,to,t)+side*(bow*s);
                    var edge=side*(thickness*(.06f+.94f*s));
                    vertices.Add(new(mid.x-edge.x,0,mid.y-edge.y));
                    vertices.Add(new(mid.x+edge.x,0,mid.y+edge.y));
                    uv.Add(new(t,0));uv.Add(new(t,1));
                    if(i==0)continue;
                    int a=start+i*2-2;
                    triangles.Add(a);triangles.Add(a+2);triangles.Add(a+1);
                    triangles.Add(a+1);triangles.Add(a+2);triangles.Add(a+3);
                }
            }
            if(tool==FieldTool.Hand){
                Ribbon(new(-.09f,-.035f),new(.082f,.04f),.014f,.051f);
            }else if(tool==FieldTool.Rake){
                for(int tine=-1;tine<=1;tine++)
                    Ribbon(new(tine*.077f,-.46f+tine*.026f),new(tine*.081f,.44f+tine*.043f),.018f,.014f);
            }else{
                Ribbon(new(-.51f,-.075f),new(.51f,-.035f),-.22f,.043f);
                Ribbon(new(-.42f,-.12f),new(.35f,.001f),-.17f,.016f);
            }
            var mesh=new Mesh{name=tool+" cut in the turf"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            return mesh;
        }

        void Stamp(FieldTool tool,Vector3 centre,Quaternion orientation,Vector3 size)
        {
            int x=Mathf.FloorToInt(centre.x/TileSize),z=Mathf.FloorToInt(centre.z/TileSize);
            var tile=new Vector2Int(x,z);
            if(!tiles.TryGetValue(tile,out var marks))tiles.Add(tile,marks=new());
            int cellX=Mathf.Clamp(Mathf.FloorToInt((centre.x-x*TileSize)/CellSize),0,CellsPerTile-1);
            int cellZ=Mathf.Clamp(Mathf.FloorToInt((centre.z-z*TileSize)/CellSize),0,CellsPerTile-1);
            dirty=true;
            centre.y=.014f;
            marks[cellZ*CellsPerTile+cellX]=(tool,Matrix4x4.TRS(centre,orientation,size));
        }

        public void Record(List<Transform> cut,FieldTool tool,Vector3 forward,bool dense)
        {
            if(cut.Count==0 || tool>FieldTool.Scythe)return;
            forward=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=Vector3.forward;
            var turn=Quaternion.LookRotation(forward);
            var axis=tool==FieldTool.Scythe?turn*Vector3.left:-forward;
            var origin=cut[0].position;
            float low=0,high=0;
            foreach(var stem in cut){
                float distance=Vector3.Dot(stem.position-origin,axis);
                low=Mathf.Min(low,distance);high=Mathf.Max(high,distance);
                if(tool==FieldTool.Hand)Stamp(tool,stem.position,stem.rotation,Vector3.one*(dense?.58f:1));
            }
            strokeStart=origin+axis*low;strokeEnd=origin+axis*high;strokeTime=Time.time;
            if(tool==FieldTool.Hand)return;
            float span=high-low+(dense?.23f:.47f),width=dense?.65f:1;
            Stamp(tool,(strokeStart+strokeEnd)*.5f,turn,
                tool==FieldTool.Rake?new(width,1,span):new(span,1,width));
        }

        internal void Stir(Vector3 center,Vector3 direction){
            strokeStart=center-direction*.45f;strokeEnd=center+direction*.45f;
            strokeTime=Time.time-.08f;
        }
        public float BendAt(Vector3 position)
        {
            var axis=strokeEnd-strokeStart;
            var delta=position-strokeStart;
            float along=Mathf.Clamp01(Vector3.Dot(axis,delta)/Mathf.Max(.0001f,axis.sqrMagnitude));
            float sqr=(delta-axis*along).sqrMagnitude;
            if(sqr>.77f*.77f)return 0;
            float distance=Mathf.Sqrt(sqr);
            float t=Mathf.Clamp01((Time.time-strokeTime-distance*.13f)/.42f);
            return Mathf.Sin(t*Mathf.PI*2)*(1-t)*(1-distance/.77f)*35f;
        }

        public void Draw(Vector3 eye)
        {
            var tile=new Vector2Int(Mathf.FloorToInt(eye.x/TileSize),Mathf.FloorToInt(eye.z/TileSize));
            if(dirty || lastTile!=tile){
                dirty=false;lastTile=tile;
                foreach(var list in visible)list.Clear();
                for(int dz=-2;dz<=2;dz++)for(int dx=-2;dx<=2;dx++){
                    if(!tiles.TryGetValue(tile+new Vector2Int(dx,dz),out var marks))continue;
                    foreach(var mark in marks.Values)visible[(int)mark.tool].Add(mark.pose);
                }
            }
            var rp=new RenderParams(earth){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            for(int i=0;i<brushes.Length;i++)for(int j=0;j<visible[i].Count;j+=batch.Length){
                int n=Mathf.Min(batch.Length,visible[i].Count-j);visible[i].CopyTo(j,batch,0,n);
                Graphics.RenderMeshInstanced(rp,brushes[i],0,batch,n);
            }
        }
        public void Dispose(){Object.Destroy(soilTexture);foreach(var mesh in brushes)Object.Destroy(mesh);}
    }
}
