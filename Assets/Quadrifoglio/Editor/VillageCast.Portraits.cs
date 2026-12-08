using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal enum Villager { Enzo,Ada,Lorenzo,Nino,Pietro,Chestnut,Sage,Indigo,Merchant }

    internal static partial class VillageCast
    {
        const string Art="Assets/Quadrifoglio/Characters/";
        const int Moss=32,Olive=33,Claret=34,Silver=35,Straw=36,Rust=37,Slate=38,Flax=39;
        static Color Shade(Color c,float k)=>new(c.r*k,c.g*k,c.b*k,1);
        static float Bell(float n)=>Mathf.Exp(-n*n);

        static Material Paint()
        {
            var original=AssetDatabase.LoadAssetAtPath<Material>(Art+"Postcard workwear.mat");
            const int n=192,w=8*n;
            var rt=RenderTexture.GetTemporary(w,3*n,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var active=RenderTexture.active;
            var read=new Texture2D(w,3*n,TextureFormat.RGB24,false);
            Color32[] sample;
            try{
                Graphics.Blit(original.mainTexture,rt);RenderTexture.active=rt;
                read.ReadPixels(new Rect(0,0,w,3*n),0,0);read.Apply();sample=read.GetPixels32();
            }finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(read);}
            var tex=new Texture2D(w,6*n,TextureFormat.RGB24,true){name="Valley faces and workwear",wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[w*6*n];
            System.Array.Copy(sample,0,colors,3*n*w,sample.Length);
            Color32[] dyes={new(70,102,76,255),new(101,103,65,255),new(133,61,58,255),new(186,176,156,255),
                new(182,145,85,255),new(153,91,60,255),new(101,112,116,255),new(212,194,161,255)};
            for(int tile=0;tile<8;tile++)for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                float u=(i+.5f)/n,v=(j+.5f)/n;
                float thread=.012f*Mathf.Sin(i*1.7f+j*.23f)+.017f*Mathf.Cos(j*.55f-i*.04f);
                colors[(2*n-1-j)*w+tile*n+i]=Shade(dyes[tile],.96f+thread+.075f*Mathf.PerlinNoise(i*.10f,j*.035f));
                Color iris=sample[(n-1-j)*w+2*n+i];
                float tint=Mathf.Clamp01((.76f-iris.g)*4)*Mathf.Clamp01((iris.r-iris.b)*5);
                Color irisDye=tile switch{0=>new(.74f,1.06f,1.13f),1=>new(.81f,1.06f,.91f),2=>new(.90f,.87f,.84f),3=>new(.83f,1.07f,.85f),_=>Color.white};
                colors[(n-1-j)*w+tile*n+i]=Color.Lerp(iris,iris*irisDye,tint);
                Color face=sample[(n-1-j)*w+7*n+i];
                float x=Mathf.Abs((u-.5f)*.23f/.86f),y=1.775f-(v-.07f)*.30f/.86f;
                float age=tile==0?1:tile==2?.55f:tile==4?.8f:.12f;
                float crease=0;
                for(int k=0;k<3;k++){
                    crease+=Bell((y-1.676f-.008f*k-.0018f*Mathf.Cos(x*95f))/.0015f)*Bell(x/.065f);
                    crease+=Bell((y-1.619f+.004f*k+.13f*(x-.048f))/.0013f)*Bell((x-.048f)/.018f);
                    crease+=Bell((y-1.633f-(k-1)*.24f*(x-.062f))/.0014f)*Bell((x-.072f)/.010f);
                }
                face=Color.Lerp(face,new(.48f,.285f,.205f),Mathf.Clamp01(age*(tile<3?.17f:.28f)*crease));
                if(tile==0){
                    // Soft folds run from each nostril into the cheek, above a cooler jaw.
                    float fold=Bell((x-.027f-(1.586f-y)*.37f)/.0024f)*Bell((y-1.565f)/.027f);
                    face=Color.Lerp(face,new(.53f,.32f,.25f),.27f*fold);
                }else if(tile==1){
                    float cheeks=Bell((x-.058f)/.025f)*Bell((y-1.607f)/.014f);
                    face=Color.Lerp(face,new(.80f,.40f,.31f),cheeks*.11f);
                    float fleck=Mathf.SmoothStep(.0f,1,Mathf.Clamp01((Mathf.PerlinNoise(i*.52f,j*.52f)-.61f)*9));
                    face=Color.Lerp(face,new(.47f,.29f,.19f),fleck*cheeks*.21f);
                }else if(tile==2){
                    float beard=Mathf.Clamp01((1.561f+.039f*Mathf.Pow(x/.085f,2)-y)/.018f);
                    face=Color.Lerp(face,new(.37f,.31f,.29f),beard*(.23f+.11f*Mathf.PerlinNoise(i*.59f,j*.59f)));
                }
                if(tile==2 || tile==4)face=Shade(face,1-.16f*Bell((y-1.54f)/.035f)*Mathf.SmoothStep(0,1,x/.048f));
                colors[(3*n-1-j)*w+tile*n+i]=Shade(face,tile==2?.89f:tile==0?.94f:1);
            }
            tex.SetPixels32(colors);tex.Apply(true,true);
            return new Material(original){name="Valley portrait gouache",mainTexture=tex};
        }

        static Mesh Sculpt(Mesh source,Villager who)
        {
            var verts=source.vertices;var tex=source.uv;var triangles=source.triangles;
            var geo=new TailoredMesh();var remap=new Dictionary<int,int>();
            var opens=new List<Vector3>();var rounds=new List<Vector3>();var blinks=new List<Vector3>();
            var surface=new List<Vector3>();
            bool enzo=who==Villager.Enzo,ada=who==Villager.Ada,lorenzo=who==Villager.Lorenzo,folk=(int)who>=3;
            int faceTile=24+Mathf.Min((int)who,7);
            int Tile(int i)=>Mathf.Clamp((int)((1-tex[i].y)*3),0,2)*8+Mathf.Clamp((int)(tex[i].x*8),0,7);
            Vector3 Shape(Vector3 v){
                float x=v.x,y=v.y-1.63f,z=v.z;
                float chin=Bell((y+.089f)/.052f),nose=Bell(x/.022f)*Bell((y+.035f)/.026f);
                float front=Mathf.Clamp01((z-.04f)/.037f);
                if(!folk){
                    float side=Mathf.Abs(v.x);
                    float eye=Bell((side-.042f)/.033f)*front;
                    // Move the skin, lids and iris together. Ease the brow into the forehead
                    // and relax the corners of the closed mouth without breaking the lip seam.
                    float lid=Bell((y-.002f)/.019f);
                    y-=(y-.002f)*eye*lid*(enzo?.19f:ada?.12f:.15f);
                    float brow=Bell((y-.028f)/.012f);
                    y-=((y-.026f)*.26f+.0019f)*eye*brow;
                    float corner=Bell((side-.028f)/.016f)*Bell((y+.077f)/.016f);
                    y-=.0038f*corner*front;
                    float temple=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,.085f,y));
                    if(enzo){
                        x*=1.06f+.075f*chin+.07f*temple;
                        z+=.005f*nose+.0025f*front*Bell((side-.061f)/.026f)*Bell((y+.042f)/.036f);
                        y-=.0025f*nose*front;
                    }else if(ada){
                        x*=.994f+.012f*Bell((y+.020f)/.038f)-.032f*chin;
                        z-=.004f*nose*front;
                        y+=.0018f*nose*front;
                    }else{
                        x*=1.035f+.071f*chin;
                        x+=.0016f*nose*front;
                        z+=(.0045f*chin+.006f*Bell(v.x/.019f)*Bell((y+.013f)/.035f))*front;
                    }
                }else{
                    x*=1.20f+.10f*chin;
                    if(z>.04f)z+=nose*.020f;
                    float fullness=who==Villager.Chestnut?.23f:who==Villager.Merchant?.17f:who==Villager.Pietro?.09f:0;
                    x*=1+fullness*Bell((y+.043f)/.05f);y*=who==Villager.Nino?.99f:who==Villager.Indigo?.94f:.86f;
                    z+=(who==Villager.Pietro?.019f:who==Villager.Merchant?.012f:0)*nose;
                }
                return new(-x,y,-z);
            }
            float Smile(float x)=>1.550f+.005f*Mathf.Pow(Mathf.Min(1,Mathf.Abs(x)/.034f),2);
            Vector3 Jaw(Vector3 v){
                float d=v.y-Smile(v.x);
                return Vector3.down*(.014f*Bell(v.x/.045f)*Bell((d+.009f)/.040f)*Mathf.Clamp01(-d/.004f)*Mathf.Clamp01((v.z-.045f)/.04f));
            }
            int Add(int i,int tile){
                if(remap.TryGetValue(i,out int idx))return idx;
                var v=verts[i];idx=geo.points.Count;remap.Add(i,idx);geo.points.Add(Shape(v));
                int pigment=tile==23?faceTile:tile==18?40+Mathf.Min(7,(int)who):tile==14 && (enzo||who==Villager.Pietro)?Silver:tile;
                geo.uvs.Add(new((pigment%8+Mathf.Repeat(tex[i].x*8,1))/8,
                    1-(pigment/8+Mathf.Repeat((1-tex[i].y)*3,1))/6));
                Vector3 jaw=Jaw(v);opens.Add(jaw);rounds.Add(jaw*.74f);
                float blink=tile==18?1:tile==14 && v.y<1.65f?1:0;
                var closed=v;closed.y=1.632f;
                blinks.Add(folk?Vector3.up*((1.632f-v.y)*blink*.87f):(Shape(closed)-Shape(v))*blink);
                if(tile==23 && v.z>.05f && Mathf.Abs(v.x)<.045f && Mathf.Abs(v.y-1.552f)<.022f)surface.Add(v);
                return idx;
            }
            for(int i=0;i<triangles.Length;i+=3){
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];int tile=Tile(a);
                var v=(verts[a]+verts[b]+verts[c])/3;
                bool brow=tile==14 && v.z>.055f && Mathf.Abs(v.x)<.076f && v.y>1.614f && v.y<1.668f;
                if(tile!=23 && tile!=18 && tile!=10 && tile!=11 && !brow)continue;
                geo.indices.Add(Add(a,tile));geo.indices.Add(Add(b,tile));geo.indices.Add(Add(c,tile));
            }
            float LipDepth(float x,float y){
                float best=float.MaxValue,z=.1f;
                foreach(var v in surface){float d=(v.x-x)*(v.x-x)+(v.y-y)*(v.y-y);if(d<best){best=d;z=v.z;}}
                return z+.0037f;
            }
            int seam=geo.points.Count;
            for(int k=0;k<=20;k++){
                float u=(k-10)/10f,x=.031f*u,arc=1-u*u,y=Smile(x);
                for(int row=0;row<3;row++){
                    float h=y+(row==0?.0004f:row==1?-.0006f:-.0016f)*arc;
                    var v=new Vector3(x,h,LipDepth(x,h));geo.points.Add(Shape(v));
                    geo.uvs.Add(TailoredMesh.Swatch(row==2?20:15,.5f,.5f));
                    opens.Add(Vector3.up*(row==0?.002f:-.014f)*arc);rounds.Add(new(x*.33f,(row==0?.0015f:-.012f)*arc,0));blinks.Add(Vector3.zero);
                    if(k>0 && row>0){int i=seam+k*3+row;geo.indices.AddRange(new[]{i-4,i,i-1,i-4,i-3,i});}
                }
            }
            // Imported vertices face +Z. Shape rotates them half a turn to the farm's -Z front.
            var mesh=geo.Finish(who+" painted portrait");
            mesh.AddBlendShapeFrame("Open",100,opens.ToArray(),null,null);mesh.AddBlendShapeFrame("Round",100,rounds.ToArray(),null,null);
            mesh.AddBlendShapeFrame("Blink",100,blinks.ToArray(),null,null);return mesh;
        }
    }
}
