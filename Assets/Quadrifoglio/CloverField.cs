using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    // The same two meshes are shared by every stem. Each leaflet is folded along its midrib.
    public sealed class CloverField : MonoBehaviour
    {
        const int Columns = 30, Rows = 22;
        readonly List<Transform> plants = new();
        readonly List<Transform> neighbours = new();
        readonly Mesh[] meshes = new Mesh[2];
        public const int Total=5000000;
        public OuterMeadows Meadows { get; private set; }
        public int Harvested { get; private set; }
        public Texture2D StarterMap { get; private set; }
        public int StarterCut { get; private set; }
        bool starterMapDirty;
        public Transform Sample => plants[plants[0]==Lucky?1:0];
        Transform aim;
        MeadowParcel aimedParcel;
        int aimedId;
        readonly List<int> candidates=new(48);
        readonly List<Transform> visuals=new(48);
        public Transform Lucky { get; private set; }

        public void Sow(Material gray, Material green)
        {
            StarterMap=new Texture2D(Columns,Rows,TextureFormat.RGBA32,false){name="Rabbit Fold coverage",filterMode=FilterMode.Point};
            var colors=new Color32[Columns*Rows];
            for(int i=0;i<colors.Length;i++)colors[i]=new(131,151,111,255);
            StarterMap.SetPixels32(colors);StarterMap.Apply(false);
            meshes[0] = PlantMesh(3);
            meshes[1] = PlantMesh(4);
            int luckyIndex = Random.Range(0,Total);
            Meadows=new OuterMeadows(GetComponentInParent<Farmyard>(),meshes[0],gray,luckyIndex-Columns*Rows);
            for (int i = 0; i < Columns * Rows; i++)
            {
                bool lucky = i == luckyIndex;
                var plant = new GameObject(lucky ? "Quadrifoglio" : "Clover");
                var t = plant.transform;
                t.SetParent(transform, false);
                t.localPosition = new Vector3((i % Columns - 14.5f) * .61f + Random.Range(-.12f,.12f), 0,
                    (i / Columns - 10.5f) * .61f + Random.Range(-.12f,.12f));
                t.localRotation = Quaternion.Euler(0, Random.Range(0f,360f), 0);
                t.localScale = Vector3.one * Random.Range(.78f, 1.16f);
                plant.AddComponent<MeshFilter>().sharedMesh = meshes[lucky ? 1 : 0];
                var renderer = plant.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = lucky ? green : gray;
                var hit = plant.AddComponent<SphereCollider>();
                hit.isTrigger = true;
                hit.center = Vector3.up * .20f;
                hit.radius = .205f;
                plants.Add(t);
                if (lucky) Lucky = t;
            }
            if(Meadows.LuckyParcel!=null)
            {
                Lucky=Proxy("Quadrifoglio",meshes[1],green,true);
                Lucky.position=Meadows.LuckyParcel.Position(Meadows.LuckyId);
                Lucky.localScale=Vector3.one*.75f;
                var hit=Lucky.gameObject.AddComponent<SphereCollider>();hit.isTrigger=true;hit.center=Vector3.up*.16f;hit.radius=.16f;
            }
            aim=Proxy("Aimed stem",meshes[0],gray,false);
        }

        public bool Contains(Transform t) => t && t.parent==transform && t.gameObject.activeSelf && t!=aim;
        Transform Proxy(string name,Mesh mesh,Material mat,bool visible)
        {
            var t=new GameObject(name).transform;t.SetParent(transform,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.enabled=visible;
            t.localScale=Vector3.one*.34f;return t;
        }
        public Transform AimAt(Vector3 point,Vector3 eye,float reach,bool tool)
        {
            var p=Meadows.At(point);
            if(p==null)return NearestToGroundHit(point,eye,reach,tool?.53f:.19f);
            point.y=0;int id=Meadows.Nearest(p,point,tool?.27f:.12f);
            if(id<0 || (p.Position(id)+Vector3.up*.08f-eye).sqrMagnitude>reach*reach)return null;
            aimedParcel=p;aimedId=id;
            if(Meadows.IsLucky(p,id))return Lucky;
            aim.position=p.Position(id);aim.rotation=p.Rotation(id);return aim;
        }
        public int Mow(Vector3 center,Vector3 forward,float width,float depth,int limit,out bool spotted)
        {
            int count=Meadows.Mow(center,forward,width,depth,limit,out spotted);
            if(Mathf.Abs(center.x)<12+width && Mathf.Abs(center.z)<9+depth)
            {
                Vector3 side=new(forward.z,0,-forward.x);
                foreach(var t in plants)
                {
                    if(!t.gameObject.activeSelf)continue;
                    Vector3 d=t.position-center;
                    if(Mathf.Abs(Vector3.Dot(side,d))>width || Mathf.Abs(Vector3.Dot(forward,d))>depth)continue;
                    if(t==Lucky){spotted=true;continue;}
                    if(count<limit){MarkStarter(t);t.gameObject.SetActive(false);count++;}
                }
            }
            if(count>0)Meadows.Track(center,forward);
            Harvested+=count;return count;
        }

        public Transform NearestToGroundHit(Vector3 hit, Vector3 eye, float reach,float radius=.53f)
        {
            Transform nearest = null;
            float best = radius*radius;
            foreach (var plant in plants)
            {
                if (!plant.gameObject.activeSelf) continue;
                float distance = (plant.position - hit).sqrMagnitude;
                if (distance < best && (plant.position + Vector3.up * .2f - eye).sqrMagnitude <= reach * reach)
                {
                    nearest = plant;
                    best = distance;
                }
            }
            return nearest;
        }

        // The rake follows the row away from the aimed stem; the scythe cuts across it.
        internal static bool InStroke(FieldTool tool, Vector3 delta, Vector3 forward, float spread)
        {
            if (tool == FieldTool.Hand) return delta.sqrMagnitude < 1.05f;
            float depth = Vector3.Dot(delta, forward);
            float sideways = Mathf.Abs(delta.x * forward.z - delta.z * forward.x);
            if (tool == FieldTool.Rake) return depth >= -.18f && depth <= 1.9f + spread && sideways <= .48f + spread * .5f;
            return Mathf.Abs(depth) <= .7f + spread * .5f && sideways <= 1.55f + spread;
        }

        // Preview and commit use the same selection, including the remaining basket space.
        int Select(Transform first,Vector3 eye,Vector3 forward,HarvestLedger ledger,int bonus,out MeadowParcel parcel)
        {
            parcel=null;neighbours.Clear();candidates.Clear();
            if(!first)return 0;
            if(first==Lucky)return ledger.Equipped==FieldTool.Hand && Lucky.gameObject.activeSelf ? 1 : 0;
            int limit=Mathf.Min(ledger.Capacity-ledger.Stems,ledger.HarvestLimit+bonus);
            if(limit<=0)return 0;
            if(first==aim){
                parcel=aimedParcel;
                if(parcel==null || !parcel.Standing(aimedId))return 0;
                Meadows.ManualCandidates(parcel,aimedId,eye,forward,ledger,bonus,limit,candidates);
                return Mathf.Min(limit,candidates.Count);
            }
            if(!Contains(first))return 0;
            if(limit>1){
                float reach=ledger.HarvestReach,spread=ledger.ToolLevel*.13f+bonus*.12f;
                foreach(var t in plants){
                    if(t==first || t==Lucky || !t.gameObject.activeSelf)continue;
                    if(InStroke(ledger.Equipped,t.position-first.position,forward,spread) &&
                        (t.position+Vector3.up*.2f-eye).sqrMagnitude<=reach*reach)neighbours.Add(t);
                }
                neighbours.Sort((a,b)=>(a.position-first.position).sqrMagnitude.CompareTo((b.position-first.position).sqrMagnitude));
            }
            return Mathf.Min(limit,neighbours.Count+1);
        }

        public void Preview(Transform first,Vector3 eye,Vector3 forward,HarvestLedger ledger,int bonus,List<Vector3> marks)
        {
            marks.Clear();
            int count=Select(first,eye,forward,ledger,bonus,out var parcel);
            for(int i=0;i<count;i++){
                if(parcel!=null)marks.Add(parcel.Position(candidates[i])+Vector3.up*.095f);
                else{
                    var stem=i==0?first:neighbours[i-1];
                    marks.Add(stem.position+Vector3.up*(.27f*stem.lossyScale.y));
                }
            }
        }

        public bool Pick(Transform first,Vector3 eye,Vector3 forward,HarvestLedger ledger,List<Transform> picked,int rhythmBonus=0)
        {
            picked.Clear();
            int count=Select(first,eye,forward,ledger,rhythmBonus,out var parcel);
            if(count==0)return false;
            if(first==Lucky){
                if(Meadows.LuckyParcel!=null)Meadows.Take(Meadows.LuckyParcel,Meadows.LuckyId);
                Take(Lucky,picked);return true;
            }
            for(int i=0;i<count;i++){
                if(!ledger.StoreStem())break;
                if(parcel==null){Take(i==0?first:neighbours[i-1],picked);continue;}
                int id=candidates[i];
                if(visuals.Count<=i)visuals.Add(Proxy("Harvested stem",meshes[0],Sample.GetComponent<Renderer>().sharedMaterial,false));
                var proxy=visuals[i];proxy.SetPositionAndRotation(parcel.Position(id),parcel.Rotation(id));
                picked.Add(proxy);Meadows.Take(parcel,id);Harvested++;
            }
            if(picked.Count>0)Meadows.Track(first.position,forward);
            return false;
        }

        void Take(Transform plant, List<Transform> picked)
        {
            MarkStarter(plant);Harvested++;picked.Add(plant);
            plant.gameObject.SetActive(false);
        }

        void MarkStarter(Transform t)
        {
            int i=t.GetSiblingIndex();if(i>=Columns*Rows)return;
            StarterCut++;StarterMap.SetPixel(i%Columns,i/Columns,new Color32(147,103,79,255));
            starterMapDirty=true;
        }
        public void FlushStarterMap(){if(starterMapDirty){StarterMap.Apply(false);starterMapDirty=false;}}

        static Mesh PlantMesh(int leaves)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();
            var uv=new List<Vector2>();var triangles=new List<int>();
            int Vertex(Vector3 pos,Vector3 normal,Vector2 tex){
                int id=vertices.Count;vertices.Add(pos);normals.Add(normal.normalized);uv.Add(tex);return id;
            }
            void Triangle(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}

            // Three progressively narrower rings describe the curved stalk.
            const int sides=5;
            var crown=new Vector3(.025f,.222f,.002f);
            for(int ring=0;ring<3;ring++){
                var pivot=ring==0?Vector3.zero:ring==1?new Vector3(.004f,.108f,-.006f):crown;
                for(int k=0;k<sides;k++){
                    float angle=k*2*Mathf.PI/sides;
                    var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vertex(pivot+radial*(.010f-ring*.0017f),radial,new(.02f,.03f));
                }
            }
            for(int k=0;k<sides;k++)for(int ring=0;ring<2;ring++){
                int a=ring*sides+k,b=ring*sides+(k+1)%sides;
                Triangle(a,a+sides,b);Triangle(b,a+sides,b+sides);
            }

            // Broad, rounded lobes with a cleft at the tip. The centre crease is painted on the surface.
            Vector2[] rim={new(0,-.009f),new(-.041f,.035f),new(-.079f,.065f),new(-.103f,.102f),
                new(-.105f,.135f),new(-.089f,.163f),new(-.067f,.179f),new(-.043f,.182f),
                new(-.023f,.171f),new(0,.150f),new(.022f,.173f),new(.046f,.186f),
                new(.071f,.180f),new(.094f,.161f),new(.105f,.133f),new(.102f,.099f),
                new(.083f,.068f),new(.044f,.036f)};
            for(int leaf=0;leaf<leaves;leaf++){
                var turn=Quaternion.Euler(0,leaf*360f/leaves,0)*Quaternion.Euler(-8-leaf*3,0,(leaf%2==0?1:-1)*6);
                var basePoint=crown+turn*new Vector3(0,0,.009f);
                // A separate back surface lets the same material light a turned-over picked stem.
                for(int face=0;face<2;face++){
                    float sign=face==0?1:-1;
                    int mid=Vertex(basePoint+turn*new Vector3(0,.029f,.09f),turn*(Vector3.up*sign),new(.5f,.47f));
                    for(int k=0;k<rim.Length;k++){
                        Vector2 r=rim[k];
                        float y=.014f*Mathf.Sin(r.y*16)+.010f*r.y/.186f+.004f*Mathf.Abs(r.x)/.105f;
                        var normal=new Vector3(r.x*.92f,1,(r.y-.085f)*1.3f)*sign;
                        Vertex(basePoint+turn*new Vector3(r.x,y,r.y),turn*normal,new(.5f+r.x*4.42f,.024f+r.y*5.12f));
                    }
                    for(int k=0;k<rim.Length;k++){
                        int a=mid+1+k,b=mid+1+(k+1)%rim.Length;
                        if(face==0)Triangle(mid,a,b);else Triangle(mid,b,a);
                    }
                }
            }
            var mesh = new Mesh { name = $"{leaves}-leaf clover" };
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);
            return mesh;
        }
        void OnDestroy() { Meadows?.Dispose(); if(StarterMap)Destroy(StarterMap); foreach (var mesh in meshes) if (mesh) Destroy(mesh); }
    }
}
