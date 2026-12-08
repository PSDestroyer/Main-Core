using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    // Opaque painted geometry. UV.y is how far the point may bend in the breeze.
    internal sealed class MeadowPainting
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

        public void Footpath(Vector3[] line,float width)
        {
            // A softly ragged ochre verge on each side of the worn centre.
            Color edge=Ink(0x959866),earth=Ink(0xc29d72),centre=Ink(0xd3b489);
            int last=-1;
            for(int segment=0;segment<line.Length-1;segment++){
                var a=line[segment];var b=line[segment+1];
                var axis=(b-a).normalized;var side=new Vector3(axis.z,0,-axis.x);
                int steps=Mathf.CeilToInt(Vector3.Distance(a,b)*3);
                for(int i=segment==0?0:1;i<=steps;i++){
                    float t=i/(float)steps;
                    var p=Vector3.Lerp(a,b,t);float w=width*(.96f+.08f*Unit());
                    int row=vertices.Count;
                    Point(p-side*(w+.18f*Unit()),Vector3.up,edge,0);
                    Point(p-side*w*.81f,Vector3.up,earth,0);
                    Point(p,Vector3.up,centre,0);
                    Point(p+side*w*.82f,Vector3.up,earth,0);
                    Point(p+side*(w+.15f*Unit()),Vector3.up,edge,0);
                    if(last>=0)for(int j=0;j<4;j++)Quad(last+j,row+j,row+j+1,last+j+1);
                    last=row;
                }
            }
        }
    }
}
