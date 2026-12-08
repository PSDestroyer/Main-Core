using System;
using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    // Geometry is in actor-local metres, with -Z towards the player. All outfits share one paint atlas.
    internal sealed class TailoredMesh
    {
        internal readonly List<Vector3> points=new();
        internal readonly List<Vector2> uvs=new();
        internal readonly List<int> indices=new();
        internal static Vector2 Swatch(int tile,float u,float v)=>new((tile%8+.07f+.86f*u)/8f,1-(tile/8+.07f+.86f*v)/6f);
        internal void Grid(int rows,int cols,int tile,Func<int,int,Vector3> sample,bool wrap=true)
        {
            int start=points.Count;
            for(int i=0;i<rows;i++)for(int j=0;j<cols;j++){
                points.Add(sample(i,j));uvs.Add(Swatch(tile,j/(cols-1f),1-i/(rows-1f)));
            }
            for(int i=0;i<rows-1;i++)for(int j=0;j<(wrap?cols:cols-1);j++){
                int a=start+i*cols+j,b=start+i*cols+(j+1)%cols;
                indices.AddRange(new[]{a,b,b+cols,a,b+cols,a+cols});
            }
        }
        // Rows give height, half-width, half-depth and the fore/aft centre of the section.
        internal void Cut(int tile,float x,params Vector4[] rows)
        {
            const int count=24;
            Vector3 Point(int i,int j){
                var r=rows[i];float a=j*2*Mathf.PI/count;
                return new(x+Mathf.Cos(a)*r.y,r.x,r.w-Mathf.Sin(a)*r.z);
            }
            Grid(rows.Length,count,tile,Point);
            foreach(int end in new[]{0,rows.Length-1})
                Grid(2,count,tile,(r,j)=>r==1?new(x,rows[end].x,rows[end].w):Point(end,end==0?(count-j)%count:j));
        }
        internal void Bead(int tile,Vector3 center,Vector3 radii,float roll=0){
            var rotation=Quaternion.Euler(0,0,roll);
            Grid(10,18,tile,(i,j)=>{
                float a=j*2*Mathf.PI/18,b=Mathf.Lerp(-Mathf.PI/2,Mathf.PI/2,i/9f);
                return center+rotation*Vector3.Scale(radii,new(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Sin(a)*Mathf.Cos(b)));
            });
        }
        internal void Cord(int tile,Vector3[] path,params float[] widths){
            Vector3[] right=new Vector3[path.Length],up=new Vector3[path.Length];
            for(int i=0;i<path.Length;i++){
                var d=(path[Math.Min(i+1,path.Length-1)]-path[Math.Max(0,i-1)]).normalized;
                var guide=i==0?(Mathf.Abs(d.z)<.9f?Vector3.forward:Vector3.up):right[i-1];
                right[i]=Vector3.ProjectOnPlane(guide,d).normalized;up[i]=Vector3.Cross(d,right[i]);
            }
            Vector3 Point(int i,int j)=>path[i]+widths[Math.Min(i,widths.Length-1)]*
                (right[i]*Mathf.Cos(j*Mathf.PI/5)+up[i]*Mathf.Sin(j*Mathf.PI/5));
            Grid(path.Length,10,tile,Point);
            foreach(int end in new[]{0,path.Length-1})Grid(2,10,tile,(r,j)=>r==1?path[end]:Point(end,end==0?(10-j)%10:j));
        }
        internal void Bib(int tile,Vector4[] garment,params Vector3[] edges){
            // One pair of pattern edges per height (y, left x, right x), lowest first.
            // Split at the tailoring stations so long strips also follow the change of shoulder slope.
            var rows=new List<Vector3>{edges[0]};
            for(int k=1;k<edges.Length;k++){
                var low=edges[k-1];var high=edges[k];
                foreach(var section in garment)if(section.x>low.x && section.x<high.x)
                    rows.Add(Vector3.Lerp(low,high,Mathf.InverseLerp(low.x,high.x,section.x)));
                rows.Add(high);
            }
            Grid(rows.Count,17,tile,(i,j)=>{
                var row=rows[i];float x=Mathf.Lerp(row.z,row.y,j/16f);
                return new(x,row.x,Front(garment,x,row.x)-.005f);
            },false);
        }
        internal static float Front(Vector4[] garment,float x,float y){
            int i=1;while(i<garment.Length-1 && garment[i].x<y)i++;
            var r=Vector4.Lerp(garment[i-1],garment[i],Mathf.InverseLerp(garment[i-1].x,garment[i].x,y));
            return r.w-r.z*Mathf.Sqrt(Mathf.Clamp01(1-(x*x)/(r.y*r.y)));
        }
        internal void Sleeve(int tile,Vector3 shoulder,Vector3 elbow,Vector3 wrist,float radius){
            // Sewn sleeve head rounds into the shoulder instead of ending on a diagonal cut.
            var path=new[]{wrist,Vector3.Lerp(wrist,elbow,.80f),elbow,Vector3.Lerp(elbow,shoulder,.72f),shoulder,
                shoulder+Vector3.up*radius*.52f,shoulder+Vector3.up*radius*.83f};
            float[] widths={.61f,.74f,.82f,.98f,.98f,.74f,.19f};
            Grid(path.Length,20,tile,(i,j)=>path[i]+radius*widths[i]*new Vector3(Mathf.Cos(j*Mathf.PI/10),0,-Mathf.Sin(j*Mathf.PI/10)));
        }
        internal void Panel(int tile,params Vector3[] outline){
            int start=points.Count;
            foreach(var v in outline){points.Add(v);uvs.Add(Swatch(tile,Mathf.Repeat(v.x*2+.5f,1),Mathf.Repeat(v.y*2,1)));}
            bool flip=Vector3.Cross(outline[1]-outline[0],outline[2]-outline[0]).z>0;
            for(int i=1;i<outline.Length-1;i++)indices.AddRange(new[]{start,start+(flip?i+1:i),start+(flip?i:i+1)});
        }
        internal Mesh Finish(string name){
            var mesh=new Mesh{name=name};mesh.SetVertices(points);mesh.SetUVs(0,uvs);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();return mesh;
        }
    }
}
