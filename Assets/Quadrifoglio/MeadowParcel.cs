using System.Collections;
using UnityEngine;

namespace Quadrifoglio
{
    // A permanent address for every stem, including stems outside the camera's draw distance.
    [System.Serializable]
    public sealed class MeadowParcel
    {
        MeadowParcel(){}

        [SerializeField] internal int QuestId;
        [SerializeField] public string Name;
        [SerializeField] public Vector3 Origin;
        [SerializeField] public int Columns, Rows, Count;
        [SerializeField] public float Pitch,StemScale;
        [SerializeField] internal string ShortName;
        [SerializeField] internal FarmPlate Plate;
        [SerializeField] public Rect Bounds;
        BitArray cut;
        [SerializeField] int seed, pixelsWide;
        [SerializeField] Color32 leafTone;
        byte[] harvestedPerPixel;
        Color32[] cover;
        [SerializeField] Texture2D texture;
        public bool IsOpen {get;internal set;}
        [field: SerializeField] public Vector3 Entrance {get;internal set;}
        public int Harvested { get; private set; }
        bool dirty;
        public Texture2D Map => texture;

        public MeadowParcel(string name,Vector3 origin,int columns,int rows,int count,int seed,Transform parent,Material soil,float pitch=.125f, Color32? leafColour=null)
        {
            Name=name; Origin=origin; Columns=columns; Rows=rows; Count=count; this.seed=seed;
            leafTone=leafColour??new Color32(131,151,111,255);
            Pitch=pitch;StemScale=Mathf.Clamp(pitch*2.72f,.34f,.84f);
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
            surface=floor.GetComponent<Renderer>();surface.sharedMaterial=soil;
        }

        [SerializeField] Renderer surface;
        Material seasonSoil;
        internal void BeginSeason(){
            cut=new BitArray(Count);
            texture=Object.Instantiate(texture);
            cover=texture.GetPixels32();
            harvestedPerPixel=new byte[cover.Length];
            seasonSoil=surface.material;seasonSoil.mainTexture=texture;
        }
        uint Hash(int id)
        {
            uint n=unchecked((uint)(id+seed)*747796405u+2891336453u);
            n=((n >> (int)((n>>28)+4))^n)*277803737u;
            return (n>>22)^n;
        }
        public bool Standing(int id)=>id>=0 && id<Count && (cut==null || !cut[id]);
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
            float px=Origin.x+x*Pitch*4,pz=Origin.z+z*Pitch*4;
            float bank=pz+.27f*px+3.5f*Mathf.Sin(px*.054f);
            int sunlight=Mathf.RoundToInt(5f*Mathf.Cos(bank*.35f)+3f*Mathf.Sin(px*.12f+pz*.09f));
            return new Color32((byte)(leafTone.r+fleck+sunlight+cutCount),(byte)(leafTone.g+fleck+sunlight/2-cutCount*3),(byte)(leafTone.b+fleck-sunlight/3-cutCount*2),255);
        }
#if UNITY_EDITOR
        public void PaintSummerCover(Color32 pigment)
        {
            leafTone=pigment;
            var pixels=new Color32[texture.width*texture.height];
            for(int i=0;i<pixels.Length;i++){
                int stem=(i%pixelsWide)*4+(i/pixelsWide)*4*Columns;
                pixels[i]=CoverColour(i,stem>=Count?16:0);
            }
            texture.SetPixels32(pixels);texture.Apply(true);
        }
#endif
        public bool Take(int id)
        {
            if(!IsOpen || !Standing(id))return false;
            cut[id]=true; Harvested++;
            int pixel=id%Columns/4+id/Columns/4*pixelsWide;
            int amount=++harvestedPerPixel[pixel];
            cover[pixel]=CoverColour(pixel,amount);
            dirty=true;return true;
        }
        public void Flush()
        {
            if(!dirty)return;
            texture.SetPixels32(cover);texture.Apply(true);dirty=false;
        }
        public void Dispose(){if(seasonSoil){Object.Destroy(seasonSoil);Object.Destroy(texture);}}
    }
}
