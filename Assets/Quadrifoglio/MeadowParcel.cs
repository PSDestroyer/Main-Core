using System.Collections;
using UnityEngine;

namespace Quadrifoglio
{
    // A permanent address for every stem, including stems outside the camera's draw distance.
    public sealed class MeadowParcel
    {
        public readonly string Name;
        public readonly Vector3 Origin;
        public readonly int Columns, Rows, Count;
        public const float Pitch=.125f;
        public readonly Rect Bounds;
        readonly BitArray cut;
        readonly int seed, pixelsWide;
        readonly byte[] harvestedPerPixel;
        readonly Color32[] cover;
        readonly Texture2D texture;
        public int Harvested { get; private set; }
        bool dirty;
        public Texture2D Map => texture;

        public MeadowParcel(string name,Vector3 origin,int columns,int rows,int count,int seed,Transform parent,Material soil)
        {
            Name=name; Origin=origin; Columns=columns; Rows=rows; Count=count; this.seed=seed;
            Bounds=new(origin.x,origin.z,columns*Pitch,rows*Pitch);
            cut=new BitArray(count);
            pixelsWide=(columns+3)/4;
            int height=(rows+3)/4;
            harvestedPerPixel=new byte[pixelsWide*height];
            cover=new Color32[harvestedPerPixel.Length];
            for(int i=0;i<cover.Length;i++)
            {
                int x=i%pixelsWide*4,z=i/pixelsWide*4;
                cover[i]=CoverColour(i, x+z*columns>=count ? 16 : 0);
            }
            texture=new Texture2D(pixelsWide,height,TextureFormat.RGBA32,true){name=name+" coverage",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
            dirty=true; Flush();
            var floor=GameObject.CreatePrimitive(PrimitiveType.Quad);
            floor.name=name; floor.transform.SetParent(parent,false);
            floor.transform.position=origin+new Vector3(Bounds.width/2,.003f,Bounds.height/2);
            floor.transform.rotation=Quaternion.Euler(90,0,0);
            floor.transform.localScale=new(Bounds.width,Bounds.height,1);
            floor.GetComponent<Collider>().enabled=false;
            soil.mainTexture=texture;
            floor.GetComponent<Renderer>().sharedMaterial=soil;
        }

        uint Hash(int id)
        {
            uint n=unchecked((uint)(id+seed)*747796405u+2891336453u);
            n=((n >> (int)((n>>28)+4))^n)*277803737u;
            return (n>>22)^n;
        }
        public bool Standing(int id)=>id>=0 && id<Count && !cut[id];
        public Vector3 Position(int id)
        {
            uint n=Hash(id);
            return Origin+new Vector3((id%Columns+.25f+(n&255)/512f)*Pitch,0,(id/Columns+.25f+((n>>8)&255)/512f)*Pitch);
        }
        public Quaternion Rotation(int id)=>Quaternion.Euler(0,(Hash(id)>>16)%360,0);
        public RectInt Cells(Vector3 center,float radius)
        {
            int x0=Mathf.Clamp(Mathf.FloorToInt((center.x-radius-Origin.x)/Pitch),0,Columns);
            int z0=Mathf.Clamp(Mathf.FloorToInt((center.z-radius-Origin.z)/Pitch),0,Rows);
            int x1=Mathf.Clamp(Mathf.CeilToInt((center.x+radius-Origin.x)/Pitch),0,Columns);
            int z1=Mathf.Clamp(Mathf.CeilToInt((center.z+radius-Origin.z)/Pitch),0,Rows);
            return new(x0,z0,x1-x0,z1-z0);
        }
        Color32 CoverColour(int pixel,int cutCount)
        {
            int x=pixel%pixelsWide,z=pixel/pixelsWide;
            int fleck=(int)(Hash((x/7)+(z/3)*pixelsWide)%15)+(int)(Hash(pixel)%5)-9;
            return new Color32((byte)(131+fleck+cutCount),(byte)(151+fleck-cutCount*3),(byte)(111+fleck-cutCount*2),255);
        }
        public void Take(int id)
        {
            cut[id]=true; Harvested++;
            int pixel=id%Columns/4+id/Columns/4*pixelsWide;
            int amount=++harvestedPerPixel[pixel];
            cover[pixel]=CoverColour(pixel,amount);
            dirty=true;
        }
        public void Flush()
        {
            if(!dirty)return;
            texture.SetPixels32(cover);texture.Apply(true);dirty=false;
        }
        public void Dispose()=>Object.Destroy(texture);
    }
}
