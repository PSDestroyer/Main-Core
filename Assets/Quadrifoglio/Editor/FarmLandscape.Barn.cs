using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void TuscanBarn(Farmyard farm)
        {
            var hall=farm.transform.Find("Equipment barn");
            if(hall.Find("Fienile"))return;
            new FarmLandscape(farm).DressBarn(hall);
        }

        void DressBarn(Transform hall)
        {
            var floor=hall.Find("Threshing floor");
            var shell=Group(hall,"Fienile",hall.InverseTransformPoint(new Vector3(floor.position.x,0,floor.position.z)));
            foreach(string name in new[]{"Rear barn wall","Barn front wall","Barn side wall"})
                foreach(var wall in Children(hall,name))wall.GetComponent<Renderer>().sharedMaterial=paints["Plaster"];

            // Recess the plaster behind the inner faces of the portal bricks.
            const float plasterSetback=.02f;
            foreach(var wall in Children(hall,"Barn front wall")){
                float side=Mathf.Sign(wall.localPosition.x-shell.localPosition.x);
                wall.localPosition+=Vector3.right*(side*plasterSetback*.5f);
                wall.localScale-=Vector3.right*plasterSetback;
            }

            foreach(string name in new[]{"Open sliding door","Painted door brace","Door frame","Door rail","Gable boards"})
                Drop(hall,name);
            foreach(var roof in Children(hall,"Roof slope"))roof.GetComponent<Renderer>().enabled=false;

            var roofFrame=Group(shell,"Coppi and chestnut rafters",Vector3.zero);
            roofFrame.localRotation=Quaternion.Euler(0,90,0);
            ClayRoof(roofFrame,15.45f,20.15f,4.38f,2.70f,false);
            FinishFittings(roofFrame);

            var masonry=Group(shell,"Brick and fieldstone",Vector3.zero);
            void Panel(string name,Vector2[] low,Vector2[] high,float z,float depth,string pigment,bool solid=false)
            {
                var t=MountMesh(solid?shell:masonry,name,new(0,0,z),MasonryStrip(name,low,high,depth),paints[pigment]);
                if(solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=t.GetComponent<MeshFilter>().sharedMesh;
            }
            const float spring=3.82f;
            const int count=37;
            Vector2 Arch(float angle,float rx,float ry)=>new(-Mathf.Cos(angle)*rx,spring+Mathf.Sin(angle)*ry);
            float Soffit(float x)=>7.02f-Mathf.Abs(x)*.269f;
            var sill=new List<Vector2>{new(-9.5f,4.29f),new(-4.01f,4.29f)};
            for(int i=0;i<=count;i++)sill.Add(Arch(i*Mathf.PI/count,4,1.39f));
            sill.Add(new(4.01f,4.29f));sill.Add(new(9.5f,4.29f));
            Panel("Portal and gable",sill.ToArray(),sill.Select(p=>new Vector2(p.x,Soffit(p.x))).ToArray(),-7,.23f,"Plaster",true);
            Panel("Rear gable",new Vector2[]{new(-9.5f,4.29f),new(0,4.29f),new(9.5f,4.29f)},
                new Vector2[]{new(-9.5f,Soffit(9.5f)),new(0,Soffit(0)),new(9.5f,Soffit(9.5f))},7,.23f,"Plaster",true);
            for(int i=0;i<count;i++){
                float a=(i+.04f)*Mathf.PI/count,b=(i+.96f)*Mathf.PI/count;
                bool key=i==count/2;
                Panel(key?"Limestone keystone":"Radial brick",new[]{Arch(a,4,1.39f),Arch(b,4,1.39f)},
                    new[]{Arch(a,4.32f,key?1.83f:1.69f),Arch(b,4.32f,key?1.83f:1.69f)},
                    -7.038f,key?.42f:.36f,key?"Linen":"Tile");
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<15;j++){
                    float w=j%2==0?.34f:.46f;
                    Part(masonry,"Brick reveal",new(side*(4+w*.5f),(j+.5f)*spring/15,-7.03f),new(w,spring/15-.013f,.34f),"Tile");
                }
                Part(masonry,"Springer",new(side*4.19f,spring-.05f,-7.04f),new(.52f,.15f,.42f),"Linen");
                // Doors fold against the inside return, leaving the full width of the arch open.
                var door=Group(shell,"Chestnut door",new(side*4.17f,0,-6.95f));
                door.localRotation=Quaternion.Euler(0,-side*86,0);
                for(int i=0;i<10;i++)
                    Part(door,"Door board",new(side*(i+.5f)*.34f,1.87f,0),new(.332f,3.72f,.105f),"Timber");
                foreach(float h in new[]{.53f,2.93f})
                    Part(door,"Wrought strap",new(side*1.32f,h,-.076f),new(2.64f,.085f,.045f),"Iron");
                FinishFittings(door);
                BrickScreen(masonry,new(side*6.79f,2.46f,-7.16f),5,3);
            }
            BrickScreen(masonry,new(0,6.09f,-7.16f),3,2);
            // Alternating lengths keep the rubble courses bonded around corners and beneath the vents.
            void Footing(Vector3 origin,Vector3 direction,float length){
                for(int course=0;course<3;course++){
                    float run=0;
                    for(int i=0;run<length-.025f;i++){
                        float span=Mathf.Min(length-run,(i==0 && course==1)?.38f:.76f+.19f*Mathf.Sin(i*2.53f+course));
                        var t=Part(masonry,"Split fieldstone",origin+direction*(run+span*.5f)+Vector3.up*(.123f+course*.239f),
                            new(span+.025f,.263f,.24f),"Paving");
                        t.localRotation=Quaternion.FromToRotation(Vector3.right,direction);
                        Skin(t,stone);run+=span;
                    }
                }
            }
            for(int s=-1;s<=1;s+=2){
                Footing(new(s*4.34f,0,-7.10f),Vector3.right*s,5.2f);
                Footing(new(s*9.59f,0,-7),Vector3.forward,14);
                for(int i=0;i<9;i++){
                    float y=.91f+i*.41f;
                    foreach(int end in new[]{-1,1}){
                        float span=i%2==0?.63f:.36f;
                        Part(masonry,"Corner brick",new(s*(9.53f-span*.5f),y,end*7.075f),new(span,.17f,.14f),"Tile");
                        Part(masonry,"Corner return",new(s*9.595f,y,end*(7.03f-(.98f-span)*.5f)),new(.12f,.17f,.98f-span),"Tile");
                    }
                }
            }
            Footing(new(-9.5f,0,7.1f),Vector3.right,19);
            FinishFittings(masonry);
        }

        void BrickScreen(Transform root,Vector3 centre,int columns,int rows)
        {
            const float pitch=.37f;
            float w=columns*pitch,h=rows*pitch;
            Part(root,"Vent recess",centre,new(w+.11f,h+.09f,.08f),"Ink");
            foreach(int side in new[]{-1,1}){
                Part(root,"Clay coping",centre+new Vector3(0,side*(h*.5f+.052f),-.057f),new(w+.24f,.092f,.15f),"Tile");
                Part(root,"Vent cheek",centre+new Vector3(side*(w*.5f+.031f),0,-.040f),new(.066f,h,.106f),"Tile");
            }
            for(int j=0;j<rows;j++)for(int i=0;i<columns;i++){
                var at=centre+new Vector3((i+.5f)*pitch-w*.5f,(j+.5f)*pitch-h*.5f,-.078f);
                for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2)
                    Beam(root,"Diamond vent tile",at+Vector3.right*(s*pitch*.5f),at+Vector3.up*(t*pitch*.5f),.052f,.10f,"Tile");
            }
        }

        // Extrude two matching profiles, keeping the plaster faces and the reveal hard-edged.
        static Mesh MasonryStrip(string name,Vector2[] low,Vector2[] high,float depth)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
            Vector3 P(Vector2 p,int side)=>new(p.x,p.y,side*depth*.5f);
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});
                foreach(var v in new[]{a,b,c,d})uv.Add(new((v.x+v.z)*.48f,v.y*.48f));
                triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            for(int i=1;i<low.Length;i++){
                var a=low[i-1];var b=low[i];var c=high[i];var d=high[i-1];
                Face(P(a,-1),P(d,-1),P(c,-1),P(b,-1));Face(P(a,1),P(b,1),P(c,1),P(d,1));
                Face(P(a,-1),P(b,-1),P(b,1),P(a,1));Face(P(d,-1),P(d,1),P(c,1),P(c,-1));
            }
            int last=low.Length-1;
            Face(P(low[0],-1),P(low[0],1),P(high[0],1),P(high[0],-1));
            Face(P(low[last],-1),P(high[last],-1),P(high[last],1),P(low[last],1));
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            return mesh;
        }
    }
}
