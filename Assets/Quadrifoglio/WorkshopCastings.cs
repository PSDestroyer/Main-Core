using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    // Dies shared by the machines in the valley workshop. All dimensions are local to the fitting.
    internal sealed class WorkshopCastings
    {
        public readonly Mesh Enamel, Bonnet, TractorBonnet, Wheel, Turning, Fender, Knife;
        public WorkshopCastings()
        {
            Enamel=Shell("Rolled enamel casing",false);
            Bonnet=Shell("Pressed tractor bonnet",true);
            TractorBonnet=RolledBonnet();
            Wheel=Tyre();
            Turning=TurnedHandle();
            Fender=Mudguard();Knife=CutterFinger();
        }

        public void Dispose()
        {
            foreach(var mesh in new[]{Enamel,Bonnet,TractorBonnet,Wheel,Turning,Fender,Knife})Object.Destroy(mesh);
        }

        sealed class Faces
        {
            readonly List<Vector3> vertices=new();
            readonly List<Vector2> uv=new();
            readonly List<List<int>> groups=new(){new()};
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int group=0)
            {
                while(groups.Count<=group)groups.Add(new());
                int n=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
                groups[group].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            public Mesh Finish(string name)
            {
                var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
                mesh.subMeshCount=groups.Count;
                for(int i=0;i<groups.Count;i++)mesh.SetTriangles(groups[i],i);
                mesh.RecalculateNormals();return mesh;
            }
        }

        static Mesh Shell(string name,bool hood)
        {
            var f=new Faces();
            float[] levels={-.5f,-.44f,.27f,.42f,.49f,.5f};
            float[] widths={.91f,.99f,1,.965f,.87f,.75f};
            Vector3 At(int j,int i){
                int corner=i%20/5, step=i%5;
                float a=(corner*90+step*22.5f)*Mathf.Deg2Rad;
                float radius=hood?.16f:.12f;
                float cx=corner==0||corner==3?.5f-radius:radius-.5f;
                float cz=corner<2?.5f-radius:radius-.5f;
                float z=(cz+radius*Mathf.Sin(a))*widths[j];
                float x=(cx+radius*Mathf.Cos(a))*widths[j]*(hood?1-.11f*(z+.5f):1);
                return new(x,levels[j]-(hood && levels[j]>0?.065f*(z+.5f):0),z);
            }
            for(int i=0;i<20;i++){
                for(int j=0;j<levels.Length-1;j++)f.Quad(At(j,i),At(j+1,i),At(j+1,i+1),At(j,i+1));
                f.Quad(At(5,i+1),At(5,i),new(0,hood?.4675f:.5f,0),new(0,hood?.4675f:.5f,0));
                f.Quad(At(0,i),At(0,i+1),Vector3.down*.5f,Vector3.down*.5f);
            }
            return f.Finish(name);
        }

        static Mesh RolledBonnet()
        {
            // The folded sill, vertical cheek, arched shoulders and centre crown share one sheet.
            Vector2[] cross={new(.80f,-.50f),new(.98f,-.44f),new(1,-.33f),new(1,.12f),
                new(.96f,.25f),new(.83f,.36f),new(.60f,.445f),new(.32f,.495f),new(0,.52f),
                new(-.32f,.495f),new(-.60f,.445f),new(-.83f,.36f),new(-.96f,.25f),new(-1,.12f),
                new(-1,-.33f),new(-.98f,-.44f),new(-.80f,-.50f)};
            float[] sections={-.5f,-.466f,-.34f,.17f,.32f,.42f,.475f,.50f};
            float[] halfWidths={.420f,.481f,.50f,.50f,.488f,.468f,.432f,.397f};
            var v=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            int sides=cross.Length;
            for(int z=0;z<sections.Length;z++)for(int j=0;j<sides;j++){
                var q=cross[j];float t=sections[z]+.5f;
                v.Add(new(q.x*halfWidths[z],q.y-Mathf.Max(0,q.y)*t*.145f,sections[z]));
                uv.Add(new(t,j/(float)(sides-1)));
            }
            for(int z=0;z<sections.Length-1;z++)for(int j=0;j<sides;j++){
                int a=z*sides+j,b=z*sides+(j+1)%sides;
                indices.AddRange(new[]{a,b,b+sides,a,b+sides,a+sides});
            }
            // Separate seam vertices keep the radiator edge crisp against the rolled shoulder.
            for(int end=0;end<2;end++){
                int start=v.Count,source=(end==0?0:sections.Length-1)*sides;
                for(int j=0;j<sides;j++){Vector3 p=v[source+j];v.Add(p);uv.Add(new(p.x+.5f,p.y+.5f));}
                for(int j=1;j<sides-1;j++){
                    indices.Add(start);indices.Add(start+(end==0?j+1:j));indices.Add(start+(end==0?j:j+1));}
            }
            var mesh=new Mesh{name="Rolled one-piece Fieldmaster bonnet"};mesh.SetVertices(v);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);mesh.RecalculateNormals();return mesh;
        }

        // Local Y is the axle. The rim, dish, raised tread and hub turn with the tyre.
        static Mesh Tyre()
        {
            var f=new Faces();const int sides=32;
            float[] radii={0,.09f,.145f,.245f,.275f,.30f,.39f,.47f,.485f,.485f,.47f,.39f,.30f,.275f,.245f,.145f,.09f,0};
            float[] depth={1.10f,1.10f,.65f,.63f,.87f,.96f,1.03f,.79f,.49f,-.49f,-.79f,-1.03f,-.96f,-.87f,-.63f,-.65f,-1.10f,-1.10f};
            Vector3 At(float angle,float r,float y)=>new(Mathf.Cos(angle)*r,y,Mathf.Sin(angle)*r);
            for(int i=0;i<sides;i++){
                float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                for(int j=0;j<radii.Length-1;j++){
                    int g=j<2 || j>=15?2:j<5 || j>=12?1:0;
                    f.Quad(At(a,radii[j],depth[j]),At(b,radii[j],depth[j]),At(b,radii[j+1],depth[j+1]),At(a,radii[j+1],depth[j+1]),g);
                }
                if(i%2!=0)continue;
                foreach(int s in new[]{-1,1}){
                    float k=a+.115f;
                    Vector3 u=At(a,.483f,0),v=At(k,.473f,s*.78f);
                    var w=At(k+.082f,.473f,s*.78f);var x=At(a+.082f,.483f,0);
                    var up=At(a+.05f,.021f,0);
                    if(s>0)f.Quad(u+up,v+up,w+up,x+up);else f.Quad(x+up,w+up,v+up,u+up);
                    f.Quad(u,u+up,v+up,v);f.Quad(w,w+up,x+up,x);
                }
            }
            for(int j=0;j<6;j++){
                float angle=j*Mathf.PI/3;
                foreach(int side in new[]{-1,1}){
                    var centre=At(angle,.192f,side*.65f);
                    Vector3 Corner(int k,float y)=>centre+At(k*Mathf.PI/3,.026f,y*side);
                    for(int k=0;k<6;k++){
                        var a=Corner(k,0);var b=Corner(k+1,0);
                        var c=Corner(k+1,.23f);var d=Corner(k,.23f);
                        if(side>0){f.Quad(a,d,c,b,2);f.Quad(c,d,centre+Vector3.up*.23f,centre+Vector3.up*.23f,2);}
                        else{f.Quad(b,c,d,a,2);f.Quad(d,c,centre-Vector3.up*.23f,centre-Vector3.up*.23f,2);}
                    }
                }
            }
            return f.Finish("Chevron tyre with enamel rim");
        }

        static Mesh TurnedHandle()
        {
            var f=new Faces();
            float[] y={-.5f,-.483f,-.455f,-.39f,-.16f,.27f,.46f,.5f};
            float[] r={.30f,.48f,.50f,.43f,.39f,.44f,.50f,.42f};
            Vector3 At(int j,int i){float a=i*Mathf.PI/5;return new(Mathf.Cos(a)*r[j],y[j],Mathf.Sin(a)*r[j]);}
            for(int i=0;i<10;i++){
                for(int j=0;j<r.Length-1;j++)f.Quad(At(j,i),At(j+1,i),At(j+1,i+1),At(j,i+1));
                f.Quad(At(7,i+1),At(7,i),Vector3.up*.5f,Vector3.up*.5f);
                f.Quad(At(0,i),At(0,i+1),Vector3.down*.5f,Vector3.down*.5f);
            }
            return f.Finish("Lathe turned ash");
        }

        static Mesh CutterFinger()
        {
            var f=new Faces();
            var heelL=new Vector3(-.5f,0,-.5f);var heelR=new Vector3(.5f,0,-.5f);
            var point=new Vector3(0,-.17f,.50f);var rib=new Vector3(0,.50f,-.43f);
            f.Quad(heelL,point,rib,heelL);f.Quad(rib,point,heelR,rib);
            f.Quad(heelR,point,heelL,heelR);f.Quad(heelL,rib,heelR,heelL);
            return f.Finish("Forged sickle guard");
        }

        static Mesh Mudguard()
        {
            var f=new Faces();
            Vector3 At(int i,float side,float r){
                float a=Mathf.Lerp(-68,74,i/14f)*Mathf.Deg2Rad;
                return new(side,Mathf.Cos(a)*r,Mathf.Sin(a)*r);
            }
            for(int i=0;i<14;i++){
                f.Quad(At(i,-.5f,.64f),At(i+1,-.5f,.64f),At(i+1,.5f,.64f),At(i,.5f,.64f));
                foreach(int s in new[]{-1,1}){
                    var a=At(i,s*.5f,.64f);var b=At(i+1,s*.5f,.64f);
                    if(s>0)f.Quad(a,b,At(i+1,.5f,.56f),At(i,.5f,.56f));
                    else f.Quad(b,a,At(i,-.5f,.56f),At(i+1,-.5f,.56f));
                }
                f.Quad(At(i,.5f,.56f),At(i+1,.5f,.56f),At(i+1,-.5f,.56f),At(i,-.5f,.56f));
            }
            return f.Finish("Rolled wheel arch");
        }
    }
}
