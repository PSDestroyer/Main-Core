using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal static class FarmPropMeshes
    {
        // Revolved around local Y. Closed profiles make hollow rims and open vessels.
        internal static Mesh Turned(string name,params Vector2[] profile){
            const int sides=32;
            var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int j=0;j<profile.Length;j++)for(int i=0;i<=sides;i++){
                float a=i*(Mathf.PI*2/sides);
                v.Add(new(Mathf.Cos(a)*profile[j].x,profile[j].y,Mathf.Sin(a)*profile[j].x));
                uv.Add(new(i/(float)sides,j/(float)(profile.Length-1)));
                if(j==0 || i==0)continue;
                int b=v.Count-1,a0=b-sides-2;triangles.AddRange(new[]{a0,b-1,b,a0,b,a0+1});
            }
            return Finish(name,v,uv,triangles);
        }

        // Hand-hewn blocks: uneven courses, broad faces and chipped corners.
        internal static Mesh Block(string name,float roughness){
            float[] levels={-.5f,-.34f,.31f,.5f};
            Vector2[] ring={new(-.41f,-.5f),new(.34f,-.5f),new(.5f,-.34f),new(.5f,.37f),
                new(.37f,.5f),new(-.38f,.5f),new(-.5f,.35f),new(-.5f,-.33f)};
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int j=0;j<4;j++)for(int i=0;i<8;i++){
                float f=(j==0 || j==3?.86f:1f)*(1+roughness*Mathf.Sin(i*3.7f+j*2.3f));
                float y=levels[j]+roughness*.55f*Mathf.Cos(i*2.4f);
                v.Add(new(ring[i].x*f,y,ring[i].y*f));uv.Add(new(ring[i].x+y,ring[i].y+y));
                int n=j*8+i,next=j*8+(i+1)%8;
                if(j<3)tris.AddRange(new[]{n,n+8,next+8,n,next+8,next});
                if(j==0 && i>0 && i<7)tris.AddRange(new[]{0,i,i+1,24,25+i,24+i});
            }
            return Finish(name,v,uv,tris);
        }

        internal static Mesh BootTread()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            void Strip(float z,float width,float nextZ,float nextWidth){
                int n=v.Count;
                v.Add(new(-width,0,z));v.Add(new(-nextWidth,0,nextZ));
                v.Add(new(nextWidth,0,nextZ));v.Add(new(width,0,z));
                for(int i=n;i<n+4;i++)uv.Add(new(v[i].x*3,v[i].z*3));
                faces.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            // Gaps between the heel, ball and toe read against the painted path.
            Strip(-.151f,.035f,-.140f,.052f);
            Strip(-.140f,.052f,-.074f,.056f);
            Strip(-.053f,.040f,-.014f,.054f);
            Strip(-.014f,.054f,.041f,.067f);
            Strip(.051f,.067f,.105f,.063f);
            Strip(.105f,.063f,.137f,.046f);
            Strip(.137f,.046f,.149f,.023f);
            return Finish("Boot tread in dust",v,uv,faces);
        }

        internal static Mesh StrawSpiral(){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int side=-1;side<=1;side+=2){
                int first=v.Count;
                for(int k=0;k<=50;k++){
                    float a=k*.36f,r=.022f+k*.0081f;
                    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var centre=Vector3.up*(side*1.004f)+radial*r;
                    v.Add(centre-radial*.005f);v.Add(centre+radial*.005f);
                    uv.Add(new(0,k*.1f));uv.Add(new(1,k*.1f));
                    int n=first+k*2;
                    if(k>0 && side>0)tris.AddRange(new[]{n-2,n,n-1,n-1,n,n+1});
                    if(k>0 && side<0)tris.AddRange(new[]{n-2,n-1,n,n-1,n+1,n});
                }
            }
            return Finish("Coiled straw ends",v,uv,tris);
        }

        internal static Mesh Foliage(string name,int count,float leafWidth,float curl){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int i=0;i<count;i++){
                float a=i*2.39996f;var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=Vector3.Cross(outwards,Vector3.up);
                float length=.75f+.23f*Mathf.Cos(4.6f*i);
                var tip=outwards*length*.69f+Vector3.up*length;
                var middle=tip*.51f+Vector3.up*curl;
                int k=v.Count;
                v.AddRange(new[]{Vector3.zero,middle-side*leafWidth,middle+Vector3.up*.065f,middle+side*leafWidth,tip});
                uv.AddRange(new[]{Vector2.zero,Vector2.up*.5f,new(.5f,.5f),new(1,.5f),Vector2.one});
                int[] front={0,1,2,0,2,3,1,4,2,2,4,3};
                for(int n=0;n<front.Length;n+=3)tris.AddRange(new[]{k+front[n],k+front[n+1],k+front[n+2],k+front[n+2],k+front[n+1],k+front[n]});
            }
            var mesh=Finish(name,v,uv,tris);var normals=new Vector3[v.Count];
            for(int i=0;i<normals.Length;i++)normals[i]=(Vector3.up+v[i]*.65f).normalized;
            mesh.normals=normals;return mesh;
        }

        internal static Mesh Tube(string name,Vector3[] path,float radius){
            const int sides=6;
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int j=0;j<path.Length;j++){
                var tangent=(path[Mathf.Min(j+1,path.Length-1)]-path[Mathf.Max(0,j-1)]).normalized;
                var normal=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.96f?Vector3.forward:Vector3.up).normalized;
                var binormal=Vector3.Cross(tangent,normal);
                for(int i=0;i<sides;i++){
                    float a=i*2*Mathf.PI/sides;
                    v.Add(path[j]+(normal*Mathf.Cos(a)+binormal*Mathf.Sin(a))*radius);uv.Add(new(i/(float)sides,j*.1f));
                    if(j==0)continue;
                    int n=j*sides+i,m=j*sides+(i+1)%sides;
                    tris.AddRange(new[]{n-sides,m-sides,n,m-sides,m,n});
                }
            }
            return Finish(name,v,uv,tris);
        }

        internal static Mesh Sailcloth(){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            const int across=5,along=12;
            for(int j=0;j<=along;j++)for(int i=0;i<=across;i++){
                float u=i/(float)across,t=j/(float)along;
                float belly=Mathf.Sin(u*Mathf.PI)*(.095f+.055f*Mathf.Sin(t*4*Mathf.PI));
                v.Add(new(.065f+u*.622f,2.08f+2.10f*t,.080f+belly));uv.Add(new(u,t));
                if(j==0||i==0)continue;
                int d=v.Count-1,c=d-1,b=d-across-1,a=b-1;
                tris.AddRange(new[]{a,c,b,b,c,d});
            }
            // Separate back vertices retain lit normals from either side of the windmill.
            int front=v.Count;v.AddRange(v.ToArray());uv.AddRange(uv.ToArray());int count=tris.Count;
            for(int i=0;i<count;i+=3)tris.AddRange(new[]{front+tris[i],front+tris[i+2],front+tris[i+1]});
            return Finish("Wind-filled canvas",v,uv,tris);
        }

        static Mesh Finish(string name,List<Vector3> v,List<Vector2> uv,List<int> triangles){
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
