#if UNITY_EDITOR
using UnityEngine;

namespace Quadrifoglio
{
    internal sealed partial class MeadowPainting
    {
        // Slender irregular crowns keep their silhouette when seen from the other side of the valley.
        void Crown(Vector3 centre,Vector3 radii,Color dark,Color light,int sides=9)
        {
            const int rings=6;
            int first=vertices.Count;
            float phase=Unit()*6.28f;
            for(int j=0;j<=rings;j++)for(int i=0;i<sides;i++){
                float u=j/(float)rings,lat=u*Mathf.PI,a=i*2*Mathf.PI/sides+phase+.10f*(j%2);
                var n=new Vector3(Mathf.Cos(a)*Mathf.Sin(lat),-Mathf.Cos(lat),Mathf.Sin(a)*Mathf.Sin(lat));
                float wobble=1+.10f*Mathf.Sin(3*a+1.5f*j)+.06f*Mathf.Cos(5*a-.5f*j);
                var offset=Vector3.Scale(radii,n);offset.x*=wobble;offset.z*=wobble;
                Point(centre+offset,n,Color.Lerp(dark,light,Mathf.Clamp01(.12f+.70f*u+.13f*Mathf.Sin(a)+.09f*Unit())),.22f*u);
            }
            for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){
                int a=first+j*sides+i,b=first+j*sides+(i+1)%sides;
                if(j>0)Tri(a,a+sides,b);
                if(j<rings-1)Tri(b,a+sides,b+sides);
            }
        }

        public Mesh Cypress()
        {
            var dark=Ink(0x314a43);var sun=Ink(0x788563);
            Twig(Vector3.zero,new(.025f,3.85f,0),.16f,.071f,Ink(0x685747),Ink(0x86735a));
            Crown(new(0,2.83f,0),new(.65f,2.22f,.67f),dark,sun);
            Crown(new(.035f,4.54f,.025f),new(.40f,1.59f,.39f),dark,sun);
            for(int i=0;i<6;i++){
                float a=i*2.40f;var reach=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.32f;
                Crown(reach+Vector3.up*(2.09f+i*.26f),new(.34f,1.15f,.32f),dark,sun,7);
            }
            return Finish("Cipresso");
        }

        public Mesh Olive()
        {
            var bark=Ink(0x605b4d);var wood=Ink(0x9c8c72);
            var fork=new Vector3(.19f,1.03f,-.09f);
            Twig(new(0,-.04f,0),fork,.34f,.23f,bark,wood);
            for(int i=0;i<4;i++){
                float a=2.40f*i+.24f;var arm=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var elbow=fork+arm*.63f+Vector3.up*(.22f+.18f*Unit());
                var tip=elbow+arm*.27f+Vector3.up*(.60f+.20f*Unit());
                Twig(fork,elbow,.17f,.13f,bark,wood);Twig(elbow,tip,.13f,.065f,bark,wood);
                Crown(tip+Vector3.up*.27f,new(1.10f,.74f,.98f),Ink(0x586959),Ink(0xb6bb96));
                Crown(tip+arm*.58f,new(.68f,.48f,.56f),Ink(0x61755f),Ink(0xb8be9c),7);
            }
            return Finish("Pollarded olive");
        }

        // Lobed palmate leaves catch warm light along their folded centre vein.
        void VineLeaf(Vector3 stem,Vector3 outwards,float size)
        {
            var across=new Vector3(-outwards.z,0,outwards.x)*size;
            var blade=(outwards*.80f-Vector3.up*.75f)*size;
            var n=(outwards*.52f+Vector3.up*.76f).normalized;
            Color mid=Color.Lerp(Ink(0x5a7750),Ink(0xa1a05e),Unit());
            int centre=Point(stem+blade*.40f+Vector3.up*.023f,n,mid,.23f);
            Vector2[] outline={new(0,0),new(-.52f,-.06f),new(-.47f,.19f),new(-.83f,.27f),
                new(-.59f,.49f),new(-.67f,.66f),new(-.28f,.60f),new(0,1),new(.29f,.62f),
                new(.66f,.69f),new(.59f,.49f),new(.81f,.27f),new(.46f,.20f),new(.50f,-.04f)};
            for(int i=0;i<outline.Length;i++){
                var v=outline[i];
                Point(stem+across*v.x+blade*v.y,n+outwards*(v.x*.24f),Color.Lerp(mid,Ink(0x456447),.24f+.18f*v.x),.33f);
            }
            for(int i=0;i<outline.Length;i++)Tri(centre,centre+1+i,centre+1+(i+1)%outline.Length);
        }

        public Mesh Grapevine()
        {
            var bark=Ink(0x635642);var wood=Ink(0x927a51);
            var fork=new Vector3(.075f,.70f,0);
            Twig(new(-.09f,-.05f,0),new(.12f,.44f,.04f),.080f,.058f,bark,wood);
            Twig(new(.12f,.44f,.04f),fork,.061f,.044f,bark,wood);
            foreach(int side in new[]{-1,1}){
                var end=fork+new Vector3(side*.84f,.11f,.02f);
                Twig(fork,end,.048f,.017f,bark,wood);
                for(int j=0;j<4;j++){
                    var basePoint=Vector3.Lerp(fork,end,(j+.4f)/4);
                    var shoot=basePoint+new Vector3(side*(.11f+.12f*Unit()),.32f+.28f*Unit(),.11f*(j%2==0?1:-1));
                    Twig(basePoint,shoot,.016f,.006f,wood,Ink(0x89935a));
                    for(int k=0;k<5;k++){
                        float angle=k*2.40f+j+side;
                        var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                        var leaf=Vector3.Lerp(basePoint,shoot,.20f+.79f*k/4)+radial*.085f;
                        VineLeaf(leaf,radial,.14f+.078f*Unit());
                    }
                    if(j%2==0){
                        var cluster=basePoint+new Vector3(0,-.061f,.10f*side);
                        for(int k=0;k<6;k++){
                            float a=k*2.4f,r=.037f*(1-k/6f);
                            var berry=cluster+new Vector3(r*Mathf.Cos(a),-.021f*k,r*Mathf.Sin(a));
                            int top=Point(berry+Vector3.up*.046f,Vector3.up,Ink(0x80677d),.13f);
                            for(int l=0;l<5;l++){
                                float v=l*2*Mathf.PI/5;
                                var n=new Vector3(Mathf.Cos(v),0,Mathf.Sin(v));
                                Point(berry+n*.040f,n,Ink(0x67546b),.13f);
                            }
                            int bottom=Point(berry-Vector3.up*.045f,Vector3.down,Ink(0x443c4d),.13f);
                            for(int l=0;l<5;l++){
                                int a0=top+1+l,b=top+1+(l+1)%5;
                                Tri(top,b,a0);Tri(bottom,a0,b);
                            }
                        }
                    }
                }
            }
            return Finish("Vite a cordone");
        }
    }

    public sealed partial class Farmyard
    {
        public static Mesh EstateCypress()=>new MeadowPainting(37).Cypress();
        public static Mesh EstateOlive()=>new MeadowPainting(274).Olive();
        public static Mesh EstateVine()=>new MeadowPainting(619).Grapevine();
    }
}
#endif
