using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    // Opaque painted geometry. UV.y is how far the point may bend in the breeze.
    internal sealed partial class MeadowPainting
    {
        readonly List<Vector3> vertices = new(), normals = new();
        readonly List<Color32> colours = new();
        readonly List<Vector2> bend = new();
        readonly List<int> indices = new();
        readonly System.Random random;
        public MeadowPainting(int seed) => random = new System.Random(seed);
        public float Unit() => (float)random.NextDouble();
        static Color Ink(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        int Point(Vector3 p, Vector3 n, Color c, float freedom)
        {
            int index=vertices.Count;
            vertices.Add(p); normals.Add(n.normalized); colours.Add(c); bend.Add(new(0,freedom));
            return index;
        }
        void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
        void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}

        public Mesh Finish(string name)
        {
            var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetColors(colours);mesh.SetUVs(0,bend);
            mesh.SetTriangles(indices,0);var bounds=mesh.bounds;bounds.Expand(.25f);mesh.bounds=bounds;
            return mesh;
        }

        void Twig(Vector3 start,Vector3 end,float thickness,float tip,Color shade,Color lit)
        {
            var along=(end-start).normalized;
            var across=Vector3.Cross(along,Vector3.forward).normalized;
            var other=Vector3.Cross(along,across);
            int first=vertices.Count;
            const int sides=6;
            for(int j=0;j<sides;j++){
                float a=j*2*Mathf.PI/sides;
                var side=across*Mathf.Cos(a)+other*Mathf.Sin(a);
                Point(start+side*thickness,side,shade,0);
                Point(end+side*tip,side,lit,0);
            }
            for(int j=0;j<sides;j++){
                int a=first+j*2,b=first+((j+1)%sides)*2;
                Quad(a,b,b+1,a+1);
            }
        }

        void LeafMass(Vector3 centre,Vector3 size,Color shade,Color sun)
        {
            const int rings=6,sides=11;
            int first=vertices.Count;
            float phase=Unit()*6.28f;
            for(int ring=0;ring<=rings;ring++)for(int sector=0;sector<sides;sector++){
                float a=sector*2*Mathf.PI/sides+phase+(ring%2)*.16f, v=ring/(float)rings;
                float lat=v*Mathf.PI;
                var dir=new Vector3(Mathf.Sin(lat)*Mathf.Cos(a),-Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a));
                float lobes=1+.105f*Mathf.Sin(3*a+phase)*Mathf.Sin(lat)+.07f*Mathf.Cos(5*a-lat);
                var pos=centre+Vector3.Scale(size,dir)*lobes;
                float warmth=Mathf.Clamp01(.16f+.72f*v+.12f*Mathf.Cos(a)+.13f*(Unit()-.5f));
                Point(pos,(dir+Vector3.up*.22f).normalized,Color.Lerp(shade,sun,warmth),v*.65f);
            }
            for(int r=0;r<rings;r++)for(int k=0;k<sides;k++){
                int a=first+r*sides+k,b=first+r*sides+(k+1)%sides;
                if(r>0)Tri(a,a+sides,b);
                if(r<rings-1)Tri(b,a+sides,b+sides);
            }

            // Little overlapping leaf silhouettes break the round edge and catch the light.
            for(int k=0;k<46;k++){
                float y=Unit()*1.85f-.85f,a=Unit()*6.283f;
                float radius=Mathf.Sqrt(1-y*y);
                var n=new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);
                var anchor=centre+Vector3.Scale(n,size)*.99f;
                var side=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
                var blade=side*(.035f+.04f*Unit())+Vector3.up*(.015f+.014f*Unit());
                var tone=Color.Lerp(shade,sun,Mathf.Clamp01(.4f+.34f*y+.27f*Unit()));
                int v0=Point(anchor-blade*.58f,n,Color.Lerp(tone,shade,.18f),.55f);
                int v1=Point(anchor+Vector3.up*.026f+n*.013f,n,tone,.7f);
                int v2=Point(anchor+blade+n*.025f,n,Color.Lerp(tone,sun,.46f),.96f);
                int v3=Point(anchor-Vector3.up*.020f+n*.016f,n,tone,.7f);
                Quad(v0,v1,v2,v3);
            }
        }

#if UNITY_EDITOR
        public Mesh TuscanBough(bool olive)
        {
            var shade=Ink(olive?0x52665b:0x375449);
            var sun=Ink(olive?0xb6bea1:0x8eaa70);
            for(int i=0;i<4;i++){
                float a=i*2.40f;
                LeafMass(new Vector3(.24f*Mathf.Cos(a),.08f*(i%2),.23f*Mathf.Sin(a)),new(.36f,.27f+.08f*Unit(),.33f),shade,sun);
            }
            return Finish(olive?"Silver olive leaves":"Holm oak leaves");
        }
#endif
        public Mesh OrchardTree(int variety)
        {
            var shade=Ink(variety==2?0x496750:0x365c55);
            var sun=Ink(variety==1?0xbfc27b:variety==2?0xc8ad69:0x93ad74);
            var bark=Ink(0x684d46);
            Twig(new(-.038f,-1.18f,0),new(.028f,-.52f,0),.083f,.060f,bark,Ink(0x81614b));
            Twig(new(.028f,-.52f,0),new(.024f,-.02f,0),.060f,.032f,Ink(0x81614b),Ink(0x99684b));
            for(int i=0;i<6;i++){
                float a=i*2.40f+variety*.56f;
                float spread=i<4?.35f:.18f;
                var c=new Vector3(Mathf.Cos(a)*spread,(i<4?-.06f:.22f)+Unit()*.12f,Mathf.Sin(a)*spread);
                Twig(new(.01f,-.46f+Unit()*.17f,0),c,.038f,.017f,bark,Ink(0xa47e54));
                LeafMass(c,new(.28f+Unit()*.10f,.22f+Unit()*.12f,.26f+Unit()*.09f),shade,sun);
            }
            return Finish("Orchard boughs "+variety);
        }

        public Mesh MulberryBough()
        {
            var deep=Ink(0x436453);var light=Ink(0x9eaf70);
            LeafMass(new(-.18f,.03f,0),new(.36f,.39f,.42f),deep,light);
            LeafMass(new(.16f,.13f,.09f),new(.31f,.37f,.38f),deep,light);
            LeafMass(new(.02f,-.09f,-.17f),new(.39f,.31f,.30f),deep,light);
            return Finish("Overhanging mulberry leaves");
        }

        public Mesh Poplar()
        {
            var shadow=Ink(0x314f46);var sun=Ink(0x849467);
            Twig(Vector3.zero,new(.06f,3.74f,0),.16f,.055f,Ink(0x5a5146),Ink(0x897052));
            for(int i=0;i<14;i++){
                float t=i/13f,a=i*2.40f,r=.50f*Mathf.Sin((t*.85f+.12f)*Mathf.PI)*(1-t*.46f);
                var p=new Vector3(Mathf.Cos(a)*r,1.38f+t*4.05f,Mathf.Sin(a)*r);
                float w=.65f*(1-t*.76f);
                LeafMass(p,new(w,.74f-t*.37f,w*.88f),shadow,Color.Lerp(sun,Ink(0xadad74),t*.35f));
            }
            return Finish("Lombardy poplar");
        }

        public void Scuff(Vector3 p,Vector3 along,float length,float width,Color tone)
        {
            var side=Vector3.Cross(Vector3.up,along);
            int k=Point(p-along*length,Vector3.up,tone,0);
            Point(p-along*length*.32f+side*width,Vector3.up,tone,0);
            Point(p+along*length,Vector3.up,tone,0);
            Point(p+along*length*.30f-side*width,Vector3.up,tone,0);
            Quad(k,k+1,k+2,k+3);
        }

        // A continuous shadow below, with broken foliage on the sunward lip.
        public void Hedge(Vector3 start,Vector3 end,float height,float width,float joiningHeight=-1)
        {
            Vector3 along=(end-start).normalized,side=new Vector3(along.z,0,-along.x);
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(start,end)/.68f));
            var shadow=Ink(0x3e5a50);var mid=Ink(0x617f5d);var top=Ink(0x9caa70);
            int prev=-1;
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                float taper=joiningHeight<0?.33f+.67f*Mathf.Clamp01(Mathf.Min(i,steps-i)*.58f):1;
                var p=Vector3.Lerp(start,end,t)+side*(Mathf.Sin(i*.28f)*.27f);
                float crown=joiningHeight<0?height:Mathf.Lerp(height,joiningHeight,t);
                float h=crown*taper*(.86f+.14f*Mathf.Sin(i*.69f)+.22f*Unit());
                float w=width*(.83f+.26f*Unit())*taper;
                int row=vertices.Count;
                Point(p-side*w-Vector3.up*.045f,Vector3.up*.3f-side,shadow,0);
                Point(p-side*w*.88f+Vector3.up*h*.57f,-side+Vector3.up*.4f,Color.Lerp(shadow,mid,Unit()*.65f),.05f);
                Point(p-side*w*.54f+Vector3.up*h*.94f,Vector3.up-side*.4f,Color.Lerp(mid,top,Unit()*.61f),.25f);
                Point(p+side*w*.14f+Vector3.up*h,Vector3.up,Color.Lerp(mid,top,.43f+Unit()*.45f),.28f);
                Point(p+side*w*.80f+Vector3.up*h*.69f,side+Vector3.up*.7f,mid,.16f);
                Point(p+side*w-Vector3.up*.045f,side+Vector3.up*.3f,shadow,0);
                if(prev>=0){
                    for(int j=0;j<6;j++){
                        int next=(j+1)%6;
                        Quad(prev+j,row+j,row+next,prev+next);
                    }
                }
                if(i==0 || i==steps){
                    Vector3 outward=i==0?-along:along;
                    int shoulder=vertices.Count;
                    for(int j=0;j<6;j++){
                        int k=row+j;
                        var offset=vertices[k]-p;
                        var tipSide=p+offset*.72f+outward*w*.36f;
                        Point(tipSide, normals[k]+outward*.60f,colours[k],bend[k].y*.72f);
                    }
                    int tip=Point(p+outward*w*.56f+Vector3.up*h*.32f,outward,Color.Lerp(shadow,mid,.44f),.035f);
                    for(int j=0;j<6;j++){
                        int next=(j+1)%6;
                        if(i==0){
                            Quad(shoulder+j,row+j,row+next,shoulder+next);
                            Tri(tip,shoulder+j,shoulder+next);
                        }else{
                            Quad(row+j,shoulder+j,shoulder+next,row+next);
                            Tri(tip,shoulder+next,shoulder+j);
                        }
                    }
                }
                prev=row;
                for(int j=0;j<5;j++){
                    var q=p+along*((Unit()-.5f)*.61f)+side*(w*(Unit()-.56f))+Vector3.up*(h*(.88f+.15f*Unit()));
                    float d=.07f+.09f*Unit();var c=Color.Lerp(mid,top,Unit());
                    int k=Point(q-along*d,Vector3.up,c,.28f);
                    Point(q+Vector3.up*d*.78f,Vector3.up,c,.33f);
                    Point(q+along*d,Vector3.up,top,.37f);Tri(k,k+1,k+2);
                }
            }
        }

        public void WallVine(Vector3 root,float h,float reach)
        {
            var wood=Ink(0x795f43);var dark=Ink(0x4a6c54);var green=Ink(0x81995f);
            var last=root;
            for(int i=1;i<=13;i++){
                float t=i/13f;
                var q=root+new Vector3(reach*(t+.13f*Mathf.Sin(8*t)),h*t,-.012f*Mathf.Sin(t*5));
                Twig(last,q,.018f*(1-t*.65f),.011f,wood,wood);
                for(int j=0;j<4;j++){
                    float s=j%2==0?1:-1;
                    var end=q+new Vector3(s*(.11f+Unit()*.28f),.05f+Unit()*.27f,-.016f*j);
                    Twig(q,end,.009f,.005f,wood,wood);
                    var c=Color.Lerp(dark,green,Unit());float w=.066f+Unit()*.056f;
                    var n=Vector3.back;
                    int k=Point(end,n,c,0);Point(end+new Vector3(s*w,-w*.19f,-.023f),n,c,.1f);
                    Point(end+new Vector3(s*w*.63f,-w*1.76f,-.036f),n,c,.2f);
                    Point(end+new Vector3(-s*w*.43f,-w*.51f,-.02f),n,green,.12f);Quad(k,k+1,k+2,k+3);
                }
                last=q;
            }
        }

        public void Grass(Vector3 p,float height,int blades,float radius)
        {
            Color root=Ink(0x53694f),tip=Color.Lerp(Ink(0x93aa73),Ink(0xcfbc75),Unit());
            for(int i=0;i<blades;i++){
                float a=Unit()*6.28f;
                var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var start=p+outward*(radius*Unit());
                float h=height*(.52f+.65f*Unit());
                var w=new Vector3(-outward.z,0,outward.x)*h*(.085f+.08f*Unit());
                var n=(Vector3.up+outward*.45f).normalized;
                var mid=start+Vector3.up*(h*.53f)+outward*(h*.17f);
                var end=start+Vector3.up*h+outward*h*.56f;
                int k=Point(start-w,n,root,0);Point(start+w,n,root,0);
                Point(mid+w*.64f,n,tip,.20f);Point(mid-w*.64f,n,tip,.20f);
                Point(end,n,tip,.86f);Quad(k,k+1,k+2,k+3);Tri(k+3,k+2,k+4);
            }
        }

        public void Oat(Vector3 root,float height)
        {
            var top=root+new Vector3(.075f,height,.035f);
            var gold=Ink(0xb5a16b);
            Twig(root,top,.006f,.003f,Ink(0x77865a),gold);
            for(int i=0;i<5;i++){
                float side=i%2==0?-1:1;
                var basePoint=top-new Vector3(.009f,.03f,.004f)*i;
                var husk=basePoint+new Vector3(side*.035f,.012f,side*.012f);
                int k=Point(basePoint,Vector3.up,gold,.12f);
                Point(husk+Vector3.up*.012f,Vector3.up,Ink(0xe1c98c),.16f);
                Point(husk+new Vector3(side*.023f,-.021f,0),Vector3.up,gold,.18f);
                Point(husk-Vector3.up*.008f,Vector3.up,gold,.16f);
                Quad(k,k+1,k+2,k+3);
            }
        }

        public void Flower(Vector3 p,float h,bool poppy)
        {
            var head=p+new Vector3(.025f,h,-.018f);
            var stem=Ink(0x68846a);float lean=Unit()*.3f;
            Twig(p,head,.010f,.005f,stem,stem);
            int petals=poppy?5:8;
            var inner=Ink(poppy?0xc44e42:0xe9cd8c);var rim=Ink(poppy?0xf98262:0xffefc3);
            for(int j=0;j<petals;j++){
                float a=j*6.283f/petals+lean;
                var outwards=new Vector3(Mathf.Cos(a),.28f,Mathf.Sin(a));
                outwards.y+=outwards.z*.53f;
                float r=h*(poppy?.29f:.23f);
                var side=new Vector3(-outwards.z,0,outwards.x)*r*(poppy?.56f:.29f);
                int k=Point(head,Vector3.up,inner,.72f);
                Point(head+outwards*r*.64f-side,Vector3.up,rim,.72f);
                Point(head+outwards*r,Vector3.up,rim,.72f);
                Point(head+outwards*r*.64f+side,Vector3.up,rim,.72f);Quad(k,k+1,k+2,k+3);
            }
            var centre=Ink(poppy?0x493d42:0xd8a842);float centreSize=h*.080f;
            int peak=Point(head+Vector3.up*.020f,Vector3.up,centre,.72f);
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3;
                Point(head+new Vector3(Mathf.Cos(a)*centreSize,.011f,Mathf.Sin(a)*centreSize),Vector3.up,centre,.72f);
            }
            for(int i=0;i<6;i++)Tri(peak,peak+1+i,peak+1+(i+1)%6);
        }

        internal static float BrookZ(float x)=>42+1.8f*Mathf.Sin((x-27)*.129f);

        public void Brook()
        {
            float[] across={-1.34f,-1.04f,-.72f,-.25f,.48f,.83f,1.10f,1.35f};
            Color[] bank={Ink(0x879064),Ink(0x9b997a),Ink(0x739891),Ink(0x629296),
                Ink(0x679aa0),Ink(0x82a8a0),Ink(0x9b997a),Ink(0x879064)};
            int prev=-1;
            for(int i=0;i<=76;i++){
                float x=26+i*.52f;
                float taper=Mathf.Min(1,i/5f,(76-i)/5f);
                int row=vertices.Count;
                for(int j=0;j<across.Length;j++){
                    float z=BrookZ(x)+across[j]*taper*(.98f+.12f*Mathf.Sin(x*.72f))+.045f*Unit();
                    Point(new(x,.021f,z),Vector3.up,bank[j],0);
                    if(prev>=0 && j>0)Quad(prev+j-1,row+j-1,row+j,prev+j);
                }
                prev=row;
                if(i%3==1 && i>4 && i<73){
                    var mid=new Vector3(x,.026f,BrookZ(x)+(Unit()-.5f)*1.21f);
                    var tone=Ink(0x9ec0b6);
                    int k=Point(mid-Vector3.right*.31f,Vector3.up,tone,0);
                    Point(mid+Vector3.forward*.034f,Vector3.up,tone,0);
                    Point(mid+Vector3.right*.36f,Vector3.up,tone,0);
                    Tri(k,k+1,k+2);
                }
            }
        }

    }
}
