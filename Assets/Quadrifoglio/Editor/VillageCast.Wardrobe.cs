using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal static partial class VillageCast
    {
        static bool Folk(Villager v)=>(int)v>=(int)Villager.Nino;
        static int Coat(Villager v)=>v switch{
            Villager.Enzo=>3,Villager.Ada=>0,Villager.Lorenzo=>Olive,Villager.Pietro=>Olive,
            Villager.Chestnut=>Claret,Villager.Sage=>Moss,Villager.Nino=>Moss,_=>0};
        static void Line(TailoredMesh m,int tile,float width,params Vector3[] path)=>m.Cord(tile,path,width);
        static void Loop(TailoredMesh m,int tile,float width,Vector3 center,Vector3 across,Vector3 up){
            var path=new Vector3[33];for(int i=0;i<33;i++){float a=i*Mathf.PI/16;path[i]=center+Mathf.Cos(a)*across+Mathf.Sin(a)*up;}
            Line(m,tile,width,path);
        }
        static void Hand(TailoredMesh m,Vector3 at,int s,float size){
            Vector3 P(float x,float y,float z)=>at+new Vector3(s*x,y,z)*size;
            m.Bead(10,at,new Vector3(.039f,.056f,.043f)*size,-s*6);
            for(int i=0;i<4;i++){
                float z=.026f-i*.017f,len=.047f+.018f*Mathf.Sin(i*Mathf.PI/3);
                m.Cord(10,new[]{P(.008f,-.033f,z),P(.018f,-.048f,z),P(.015f,-len-.028f,z-.006f),P(.004f,-len-.030f,z-.012f)},
                    .012f*size,.012f*size,.009f*size,.004f*size);
            }
            m.Cord(10,new[]{P(-.018f,.012f,-.024f),P(-.034f,-.001f,-.050f),P(-.036f,-.028f,-.058f)},.018f*size,.014f*size,.009f*size);
        }
        static TailoredMesh WorkClothes(Villager v)
        {
            var m=new TailoredMesh();int coat=Coat(v);bool ada=v==Villager.Ada,farmer=v==Villager.Enzo;
            int trouser=farmer?0:ada?2:4;float shoulder=ada?.209f:.254f;
            foreach(int s in new[]{-1,1}){
                float x=s*(ada?.115f:.13f);
                m.Cut(7,x,new(.017f,.091f,.151f,-.048f),new(.037f,.094f,.155f,-.050f),new(.046f,.091f,.151f,-.047f));
                m.Cut(6,x,new(.043f,.093f,.15f,-.047f),new(.088f,.092f,.145f,-.054f),new(.12f,.083f,.115f,-.043f),
                    new(.16f,.067f,.085f,-.011f),new(.222f,.068f,.077f,0));
                for(int k=0;k<4;k++)Line(m,19,.0028f,new(x-.038f,.114f+k*.014f,-.139f+k*.016f),new(x+.034f,.12f+k*.014f,-.136f+k*.016f));
                m.Cut(trouser,x,new(.186f,.075f,.084f,0),new(.204f,.083f,.093f,0),new(.248f,.077f,.087f,.005f),
                    new(.389f,.077f,.088f,.010f),new(.481f,.084f,.107f,-.011f),new(.532f,.086f,.11f,-.008f),
                    new(.666f,.094f,.115f,0),new(.849f,.111f,.136f,0),new(.922f,.107f,.128f,0));
                Line(m,farmer?1:6,.0028f,new(x+s*.08f,.24f,0),new(x+s*.08f,.48f,-.012f),new(x+s*.1f,.72f,0));
            }
            m.Cut(trouser,0,new(.813f,.199f,.136f,.01f),new(.901f,.224f,.149f,.005f),new(1.010f,.205f,.133f,0));
            Vector4[] garment={new(ada?.76f:.94f,ada?.250f:.212f,.148f,0),new(.989f,.206f,.143f,0),new(1.11f,ada?.184f:.224f,.15f,0),
                new(1.29f,shoulder,.167f,.002f),new(1.387f,shoulder+.013f,.146f,.006f),new(1.425f,shoulder-.014f,.117f,.009f),new(1.486f,.082f,.077f,0)};
            m.Cut(coat,0,garment);
            m.Cut(10,0,new(1.445f,.080f,.074f,0),new(1.526f,.072f,.077f,0),new(1.599f,.075f,.078f,-.006f));
            if(farmer){
                m.Bib(0,garment,new(.95f,-.173f,.173f),new(1.035f,-.168f,.168f),new(1.14f,-.158f,.158f),
                    new(1.235f,-.147f,.147f),new(1.284f,-.14f,.14f),new(1.321f,-.115f,.115f));
                for(int s=-1;s<=1;s+=2){
                    Vector3 Edge(float y,float a,float b)=>new(y,Mathf.Min(s*a,s*b),Mathf.Max(s*a,s*b));
                    m.Bib(0,garment,Edge(1.303f,.083f,.124f),Edge(1.367f,.101f,.143f),Edge(1.414f,.118f,.154f),Edge(1.448f,.104f,.135f));
                    Loop(m,19,.0035f,new(s*.103f,1.318f,-.165f),Vector3.right*.021f,Vector3.up*.013f);
                    m.Bead(19,new(s*.105f,1.287f,-.166f),new(.009f,.009f,.005f));
                }
                m.Panel(1,new(-.079f,1.236f,-.170f),new(.077f,1.236f,-.17f),new(.072f,1.145f,-.169f),new(0,1.125f,-.17f),new(-.073f,1.145f,-.169f));
                Line(m,3,.0026f,new(-.07f,1.224f,-.172f),new(.069f,1.224f,-.172f));
                Line(m,17,.006f,new(.037f,1.232f,-.169f),new(.048f,1.273f,-.165f));
            }else{
                for(int s=-1;s<=1;s+=2){
                    m.Panel(ada?1:Moss,new(s*.061f,1.48f,-.063f),new(s*.127f,1.435f,-.099f),new(s*.082f,1.35f,-.164f),new(s*.026f,1.425f,-.105f));
                    float z=ada?-.141f:-.148f;
                    m.Panel(ada?0:Moss,new(s*.198f,1.087f,z+.043f),new(s*.073f,1.091f,z),new(s*.081f,.983f,z),new(s*.169f,.976f,z+.026f));
                    Line(m,ada?1:Olive,.0045f,new(s*.193f,1.09f,z+.039f),new(s*.078f,1.094f,z-.004f));
                }
                for(int k=0;k<4;k++)m.Bead(19,new(-.026f,1.334f-k*.09f,-.162f+k*.004f),new(.011f,.011f,.005f));
                if(ada){
                    // Her bag hangs from the opposite shoulder. The strap follows the curve of the postal coat.
                    m.Bib(6,garment,new(.847f,.172f,.215f),new(.967f,.115f,.166f),new(1.098f,.01f,.072f),
                        new(1.231f,-.083f,-.023f),new(1.365f,-.177f,-.119f),new(1.417f,-.183f,-.142f));
                    m.Cut(Claret,0,new(1.432f,.1f,.094f,0),new(1.46f,.102f,.092f,0),new(1.485f,.085f,.083f,0));
                    m.Bib(Claret,garment,new(1.31f,-.111f,-.104f),new(1.349f,-.102f,-.058f),new(1.405f,-.10f,-.055f),new(1.455f,-.079f,-.040f));
                }else{
                    m.Cut(6,0,new(.945f,.215f,.152f,0),new(.976f,.217f,.153f,0));
                    Loop(m,19,.004f,new(0,.958f,-.157f),Vector3.right*.028f,Vector3.up*.015f);
                    m.Panel(4,new(.085f,1.14f,-.142f),new(.178f,1.13f,-.107f),new(.169f,.91f,-.119f),new(.083f,.93f,-.148f));
                    Line(m,38,.012f,new(.108f,1.113f,-.145f),new(.123f,1.205f,-.139f));
                    m.Cord(38,new[]{new Vector3(.123f,1.193f,-.14f),new(.108f,1.212f,-.143f),new(.111f,1.228f,-.143f)},.013f,.010f,.005f);
                    m.Cord(38,new[]{new Vector3(.123f,1.193f,-.14f),new(.142f,1.205f,-.138f),new(.147f,1.221f,-.138f)},.013f,.010f,.005f);
                }
            }
            for(int s=-1;s<=1;s+=2){
                if(farmer && s==1)continue; // Enzo's demonstration arm pivots independently.
                float x=s*shoulder;
                var wrist=new Vector3(x+s*.068f,.908f,-.052f);
                m.Sleeve(coat,new(x,1.355f,0),new(x+s*.046f,1.143f,-.016f),wrist+Vector3.up*.041f,.100f);
                m.Cut(ada?2:farmer?Flax:Olive,wrist.x,new(.924f,.061f,.063f,wrist.z),new(.939f,.067f,.068f,wrist.z),new(.971f,.068f,.072f,wrist.z));
                Hand(m,wrist+Vector3.down*.032f,s,1);
            }
            return m;
        }
        static TailoredMesh PickingArm(){
            var m=new TailoredMesh();
            m.Sleeve(3,new(.002f,-.002f,.027f),new(.098f,-.179f,-.07f),new(.12f,-.307f,-.155f),.12f);
            m.Cut(Flax,.12f,new(-.323f,.087f,.083f,-.158f),new(-.301f,.094f,.087f,-.151f),new(-.276f,.091f,.088f,-.139f));
            Hand(m,new(.12f,-.363f,-.184f),1,1.27f);return m;
        }
        static TailoredMesh LittleCoat(Villager v,bool serving)
        {
            var m=new TailoredMesh();int coat=Coat(v);
            for(int s=-1;s<=1;s+=2){
                float x=s*.112f;
                m.Cut(4,x,new(.095f,.071f,.077f,0),new(.22f,.067f,.074f,.007f),new(.338f,.075f,.085f,0));
                m.Cut(6,x,new(.017f,.080f,.125f,-.05f),new(.051f,.087f,.138f,-.054f),new(.084f,.083f,.126f,-.046f),new(.131f,.071f,.082f,0));
                Line(m,v==Villager.Nino?Claret:19,.008f,new(x-.054f,.085f,-.135f),new(x,.096f,-.139f),new(x+.05f,.086f,-.14f));
            }
            m.Cut(coat,0,new(.214f,.209f,.126f,0),new(.247f,.211f,.13f,0),new(.36f,.169f,.118f,0),
                new(.469f,.193f,.135f,0),new(.51f,.169f,.116f,0),new(.557f,.091f,.071f,0));
            m.Cut(10,0,new(.512f,.080f,.067f,0),new(.606f,.077f,.067f,0));
            m.Cut(6,0,new(.323f,.186f,.128f,0),new(.353f,.181f,.128f,0));
            Loop(m,19,.006f,new(0,.338f,-.132f),Vector3.right*.025f,Vector3.up*.017f);
            for(int k=0;k<3;k++)m.Bead(19,new(.026f,.476f-k*.046f,-.136f),new(.010f,.01f,.005f));
            for(int s=-1;s<=1;s+=2){
                if(serving && s==-1)continue;
                var wrist=new Vector3(s*.225f,.326f,-.051f);
                m.Sleeve(coat,new(s*.174f,.463f,.006f),new(s*.212f,.413f,-.011f),wrist,.074f);
                Hand(m,wrist+Vector3.down*.019f,s,.80f);
            }
            if(v==Villager.Pietro){
                m.Bib(4,new Vector4[]{new(.203f,.209f,.134f,0),new(.249f,.211f,.136f,0),new(.36f,.169f,.134f,0),new(.483f,.193f,.143f,0)},new(.204f,-.152f,.152f),new(.26f,-.15f,.15f),new(.353f,-.129f,.129f),new(.434f,-.115f,.115f),new(.484f,-.109f,.109f));
                Line(m,6,.014f,new(.214f,.283f,-.083f),new(.223f,.157f,-.106f));
                m.Cord(38,new[]{new Vector3(.171f,.158f,-.109f),new(.256f,.158f,-.109f)},.033f);
            }else if(v==Villager.Nino){
                for(int k=0;k<4;k++){float a=k*Mathf.PI*.5f;m.Bead(34,new(.115f+.013f*Mathf.Cos(a),.087f,-.15f+.012f*Mathf.Sin(a)),new(.012f,.005f,.012f));}
            }else{
                m.Cut(v==Villager.Sage?Flax:Rust,0,new(.51f,.137f,.103f,0),new(.54f,.119f,.094f,0));
                m.Bead(4,new(.121f,.299f,-.101f),new(.044f,.061f,.031f));
            }
            return m;
        }
    }
}
