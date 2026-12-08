using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio.Editor
{
    internal sealed class FarmCountryside
    {
        readonly FarmLanePainting lanes;
        readonly List<Rect> clearings=new();
        readonly List<Hill> hills=new();
        readonly System.Random seeds=new(32691);
        readonly Farmyard farm;
        const float Floor=-.01f;
        float Roll()=>(float)seeds.NextDouble();

        FarmCountryside(Farmyard farm)
        {
            this.farm=farm;
            lanes=new FarmLanePainting(farm);
            // Keep the soil, farmyards and headlands clear to work and turn in.
            foreach(var parcel in farm.Field.Meadows.Parcels)clearings.Add(parcel.Bounds);
            clearings.AddRange(new[]{
                Rect.MinMaxRect(-9.45f,-6.95f,9.45f,6.95f), Rect.MinMaxRect(-27,13,-7,29),
                Rect.MinMaxRect(-27,-11,-13,1), Rect.MinMaxRect(25,-37,47,-24),
                Rect.MinMaxRect(-2,24,8,34), Rect.MinMaxRect(-5,7,6,12),
                Rect.MinMaxRect(26,39,64,45.5f)});
            foreach(var t in farm.GetComponentsInChildren<Transform>(true)){
                float pad=t.name switch{
                    "Radura del Pozzo"=>7.5f,"Mill Rise windmill"=>4.2f,
                    "Lorenzo's coach house"=>5f,"Ada's sorting lodge"=>3.3f,_=>0};
                if(pad>0)clearings.Add(new Rect(t.position.x-pad,t.position.z-pad,2*pad,2*pad));
            }
            foreach(var c in farm.GetComponentsInChildren<Collider>(true)){
                if(!c.enabled || !c.gameObject.activeInHierarchy || c.transform==farm.Ground)continue;
                var b=c.bounds;
                if(b.size.x>24 || b.size.z>24 || b.min.y>2.2f || b.max.y<0)continue;
                clearings.Add(Rect.MinMaxRect(b.min.x-.1f,b.min.z-.1f,b.max.x+.1f,b.max.z+.1f));
            }
        }

        static float Clearance(List<Rect> areas,float x,float z)
        {
            float best=float.PositiveInfinity;
            foreach(var r in areas){
                float a=Mathf.Max(0,Mathf.Max(r.xMin-x,x-r.xMax));
                float b=Mathf.Max(0,Mathf.Max(r.yMin-z,z-r.yMax));
                best=Mathf.Min(best,a*a+b*b);
                if(best==0)break;
            }
            return Mathf.Sqrt(best);
        }

        internal static void Plant(Farmyard farm,string folder)
        {
            if(farm.GetComponentInChildren<PastureCover>(true))return;
            string path=folder+"/Countryside planting.asset";
            if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException("A planting library already exists at "+path);
            new FarmCountryside(farm).Bake(path);
        }

        void Bake(string path)
        {
            var data=ScriptableObject.CreateInstance<PasturePlanting>();
            data.name="Countryside planting";
            AssetDatabase.CreateAsset(data,path);
            var root=new GameObject("Pastures and hills").transform;
            root.SetParent(farm.transform,false);
            var original=farm.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="Living verges");
            data.paint=new Material(original.sharedMaterial){name="Wayside grasses and flowers",enableInstancing=true};
            data.paint.SetFloat("_CoverDistance",PastureCover.DrawDistance);
            AssetDatabase.AddObjectToAsset(data.paint,data);
            data.varieties=new Mesh[6];
            for(int i=0;i<data.varieties.Length;i++){
                data.varieties[i]=Farmyard.PastureTuft(i);
                AssetDatabase.AddObjectToAsset(data.varieties[i],data);
            }

            var ground=farm.Ground.GetComponent<Renderer>().sharedMaterial;
            void Rise(string name,int x,int z,int rx,int rz,float height){
                var hill=new Hill(name,x,z,rx,rz,height,lanes,clearings);
                hills.Add(hill);
                var mesh=hill.Surface();
                AssetDatabase.AddObjectToAsset(mesh,data);
                var obj=new GameObject(name);
                obj.transform.SetParent(root,false);obj.transform.position=new(x,0,z);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=ground;
                obj.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
            Rise("Bank above the rabbit lane",33,-13,12,4,1.0f);
            Rise("Mulberry knoll",54,4,7,13,2.1f);
            Rise("Orchard shoulder",98,39,23,9,2.9f);
            Rise("Rise above the cider route",126,7,6,17,1.7f);
            Rise("West olive hill",-74,6,30,21,6.4f);
            Rise("Lower olive bank",-42,-25,17,11,3.0f);
            Rise("South paddock rise",5,-44,23,10,2.6f);
            Rise("Mill downland",2,83,9,17,2.6f);
            Rise("Well wood ridge",-40,94,24,16,5.6f);
            Rise("Cider downland",183,-32,33,14,4.2f);
            Rise("Eastern ridge",289,20,57,24,8.4f);
            Rise("Haymakers' hill",478,154,18,65,5.1f);
            Rise("Long meadow ridge",324,285,80,23,9.3f);
            Rise("North ridge",115,349,57,23,8);
            Rise("Western skyline",-155,101,52,69,14);
            Rise("South ridge",93,-105,90,36,12.8f);
            data.cells=Scatter(farm.Ground.GetComponent<Collider>().bounds).ToArray();
            root.gameObject.AddComponent<PastureCover>().Bind(data);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }

        IEnumerable<PasturePlanting.Cell> Scatter(Bounds ground)
        {
            const int tile=24;
            for(int z=(int)ground.min.z;z<ground.max.z;z+=tile)
            for(int x=(int)ground.min.x;x<ground.max.x;x+=tile){
                var margin=new Rect(x-2,z-2,tile+4,tile+4);
                var nearby=clearings.FindAll(r=>r.Overlaps(margin));
                var slopes=hills.FindAll(h=>h.area.Overlaps(margin));
                bool central=x<223 && x+tile> -94 && z<107 && z+tile> -56;
                bool fringe=x<485 && x+tile> -112 && z<335 && z+tile> -78;
                int n=central?29:fringe?16:8;
                float step=tile/(float)n;
                var group=new List<PasturePlanting.Patch>();
                for(int j=0;j<n;j++)for(int i=0;i<n;i++){
                    var p=new Vector3(x+(i+.09f+.82f*Roll())*step,Floor,z+(j+.09f+.82f*Roll())*step);
                    if(p.x>ground.max.x-.8f || p.z>ground.max.z-.8f || Clearance(nearby,p.x,p.z)<.62f)continue;
                    float road=central || fringe?lanes.Clearance(p):100;
                    if(road<.58f)continue;
                    float patch=Mathf.PerlinNoise(p.x*.145f+69,p.z*.145f+114);
                    float drift=Mathf.PerlinNoise(p.x*.044f+43,p.z*.077f+175);
                    float shoulder=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.8f,6.5f,road));
                    float chance=Mathf.Clamp01(.10f+patch*.53f+(drift-.48f)*.91f+shoulder*.53f);
                    if(Roll()>chance)continue;
                    Vector2 slope=Vector2.zero;
                    foreach(var hill in slopes){
                        float h=hill.Sample(p.x,p.z,out var gradient);
                        if(h>p.y){p.y=h;slope=gradient;}
                    }
                    float accents=Roll();
                    int type=accents<.025f+drift*.058f?1:accents<.04f+Mathf.Max(0,drift-.50f)*.45f?2:
                        drift>.52f && accents<.41f?4:patch>.58f?3:patch<.41f?0:5;
                    float size=(.72f+Roll()*.55f)*Mathf.Lerp(.92f,1.22f,patch);
                    size=Mathf.Min(size,road/.64f);
                    group.Add(new PasturePlanting.Patch{position=p,size=size,yaw=Roll()*360,variety=type,slope=slope});
                }
                if(group.Count==0)continue;
                var bounds=new Bounds(group[0].position,Vector3.zero);
                foreach(var p in group)bounds.Encapsulate(p.position);
                bounds.Expand(3f);
                yield return new PasturePlanting.Cell{bounds=bounds,plants=group.ToArray()};
            }
        }

        // Use the same two triangles for the walking surface and the roots of its grass.
        sealed class Hill
        {
            public readonly Rect area;
            readonly string name;
            readonly int nx,nz;
            readonly float dx,dz;
            readonly Vector3[] points;

            public Hill(string name,int x,int z,int rx,int rz,float height,FarmLanePainting lanes,List<Rect> clearings)
            {
                this.name=name;
                area=new Rect(x-rx,z-rz,2*rx,2*rz);
                float resolution=height>6?2:1;
                nx=Mathf.CeilToInt(area.width/resolution);nz=Mathf.CeilToInt(area.height/resolution);
                dx=area.width/nx;dz=area.height/nz;
                var vicinity=new Rect(area.x-8,area.y-8,area.width+16,area.height+16);
                var nearby=clearings.FindAll(r=>r.Overlaps(vicinity));
                points=new Vector3[(nx+1)*(nz+1)];
                for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
                    float u=2f*i/nx-1,v=2f*j/nz-1;
                    float a=u+.22f*v*(1-u*u),b=v-.11f*(1-v*v)*Mathf.Sin(u*2.8f);
                    float dome=Mathf.Max(0,1-a*a-b*b);
                    var p=new Vector3(area.x+i*dx,0,area.y+j*dz);
                    float access=Mathf.Min(lanes.Clearance(p),Clearance(nearby,p.x,p.z));
                    float mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.1f,5.8f,access));
                    points[j*(nx+1)+i]=new Vector3(p.x-x,Floor-.025f+height*dome*dome*mask,p.z-z);
                }
            }

            public Mesh Surface()
            {
                var triangles=new List<int>();
                for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
                    int a=j*(nx+1)+i,b=a+1,c=a+nx+1,d=c+1;
                    if(Mathf.Max(Mathf.Max(points[a].y,points[b].y),Mathf.Max(points[c].y,points[d].y))<Floor)continue;
                    triangles.Add(a);triangles.Add(c);triangles.Add(b);
                    triangles.Add(b);triangles.Add(c);triangles.Add(d);
                }
                var mesh=new Mesh{name=name};mesh.vertices=points;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
                return mesh;
            }

            public float Sample(float x,float z,out Vector2 slope)
            {
                slope=Vector2.zero;
                if(!area.Contains(new Vector2(x,z)))return Floor;
                float gx=(x-area.x)/dx,gz=(z-area.y)/dz;
                int i=Mathf.Min(nx-1,(int)gx),j=Mathf.Min(nz-1,(int)gz);
                int a=j*(nx+1)+i,b=a+1,c=a+nx+1,d=c+1;
                float u=gx-i,v=gz-j;
                if(u+v<=1){
                    slope=new((points[b].y-points[a].y)/dx,(points[c].y-points[a].y)/dz);
                    return points[a].y+slope.x*u*dx+slope.y*v*dz;
                }
                slope=new((points[d].y-points[c].y)/dx,(points[d].y-points[b].y)/dz);
                return points[d].y-slope.x*(1-u)*dx-slope.y*(1-v)*dz;
            }
        }
    }
}
