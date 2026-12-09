using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    // Reuse the painted crowns across the field, with a lighter common mesh for the dense parcels.
    public sealed class CloverField : MonoBehaviour
    {
        const int Columns=20, Rows=15;
        public const int StarterCount=Columns*Rows;
        [SerializeField] List<Transform> plants = new();
        readonly List<Transform> neighbours = new();
        readonly List<(Transform stem,Quaternion rest)> bending=new();
        [SerializeField] HarvestGround ground;
        [SerializeField] Mesh[] meshes = new Mesh[2];
        [SerializeField] Mesh parcelMesh;
        public const int Total=5000000;
        [field: SerializeField] public OuterMeadows Meadows { get; private set; }
        public int Harvested { get; private set; }
        internal int MapHarvestHundredths => (int)((long)Harvested*10000/Total);
        [field: SerializeField] public Texture2D StarterMap { get; private set; }
        public int StarterCut { get; private set; }
        bool starterMapDirty;
        // Indexed by the gate being opened. Each quota belongs to the immediately preceding field.
        internal int GateQuota(int i)=>(i==0?StarterCount:Meadows.Parcels[i-1].Count)*7/10;
        internal int GateCredit(int i)=>i==0?StarterCut:Meadows.Parcels[i-1].Harvested;
        internal string PreviousField(int i)=>i==0?"Prato dei Conigli":Meadows.Parcels[i-1].Name;
        internal bool GateReady(int i)=>(i==0 || Meadows.Parcels[i-1].IsOpen) && GateCredit(i)>=GateQuota(i);
        internal string GatePrompt(int i){
            var p=Meadows.Parcels[i];
            if(p.IsOpen)return p.Name+"  ·  Open";
            return GateReady(i)?"E · Open "+p.Name:$"{p.Name} locked  ·  Harvest in {PreviousField(i)}: {GateCredit(i):N0}/{GateQuota(i):N0}";
        }
        internal bool TryOpen(int i){
            var p=Meadows.Parcels[i];
            if(p.IsOpen || !GateReady(i))return false;
            p.IsOpen=true;
            questPlants[i+1].gameObject.SetActive(true);
            return true;
        }
        public Transform Sample => plants[IsQuest(plants[0])?1:0];
        [SerializeField] Transform aim;
        MeadowParcel aimedParcel;
        int aimedId;
        readonly List<int> candidates=new(48);
        readonly List<Transform> visuals=new(48);
        internal enum Gift { Red, Blue, Silver, Green, Violet, Ivory, Gold }
        internal static readonly string[] Recipients={"Nonno Enzo","Ada Bellini","the Folletti","Lorenzo the restorer","Nino the folletto","Adriano Vite","your sister Lucia"};
        static readonly Color32[] inks={new(210,60,56,255),new(67,146,235,255),new(182,208,222,255),new(72,202,90,255),new(170,99,213,255),new(243,222,177,255),new(240,178,45,255)};
        [SerializeField] Transform[] questPlants=new Transform[Recipients.Length];
        readonly Dictionary<Transform,Gift> gifts=new();
        readonly HashSet<Gift> pocket=new(),delivered=new();
        internal bool IsQuest(Transform stem)=>stem && gifts.ContainsKey(stem);
        internal Gift GiftOf(Transform stem)=>gifts[stem];
        internal bool Carrying(Gift gift)=>pocket.Contains(gift);
        internal bool Delivered(Gift gift)=>delivered.Contains(gift);
        internal bool Give(Gift gift)=>pocket.Remove(gift) && delivered.Add(gift);
        internal Transform Plant(Gift gift)=>questPlants[(int)gift];
        public Transform Lucky=>Plant(Gift.Gold);
        public Transform Spotted {get;private set;}
        void RegisterGift(int index,Transform stem){
            stem.name=(Gift)index+" quadrifoglio";
            questPlants[index]=stem;gifts.Add(stem,(Gift)index);
        }

        readonly Dictionary<Transform,int> starterAddresses=new();
        bool inSeason;
        internal void BeginSeason(){
            StarterMap=Instantiate(StarterMap);inSeason=true;
            for(int i=0;i<plants.Count;i++)starterAddresses.Add(plants[i],i);
            for(int i=0;i<questPlants.Length;i++)gifts.Add(questPlants[i],(Gift)i);
            foreach(var parcel in Meadows.Parcels)parcel.BeginSeason();
        }
        public void Sow(Material gray, Material green)
        {
            StarterMap=new Texture2D(Columns,Rows,TextureFormat.RGBA32,false){name="Prato dei Conigli coverage",filterMode=FilterMode.Point};
            var colors=new Color32[Columns*Rows];
            for(int i=0;i<colors.Length;i++)colors[i]=new(131,151,111,255);
            StarterMap.SetPixels32(colors);StarterMap.Apply(false);
            meshes[0] = PlantMesh(3);
            meshes[1] = PlantMesh(4);
            int luckyIndex = Random.Range(0,StarterCount);
            var farm=GetComponentInParent<Farmyard>();
            ground=new HarvestGround(farm.Paint(Color.white));
            parcelMesh=PlantMesh(3,true);
            Meadows=new OuterMeadows(farm,parcelMesh,gray);
            for (int i = 0; i < Columns * Rows; i++)
            {
                bool lucky = i == luckyIndex;
                var plant = new GameObject(lucky ? "Quadrifoglio" : "Clover");
                var t = plant.transform;
                t.SetParent(transform, false);
                t.localPosition = new Vector3((i % Columns - (Columns-1)*.5f) * .84f + Random.Range(-.12f,.12f), 0,
                    (i / Columns - (Rows-1)*.5f) * .84f + Random.Range(-.12f,.12f));
                t.localRotation = Quaternion.Euler(0, Random.Range(0f,360f), 0);
                t.localScale = Vector3.one * Random.Range(.78f, 1.16f);
                plant.AddComponent<MeshFilter>().sharedMesh = meshes[lucky ? 1 : 0];
                var renderer = plant.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = lucky ? farm.Paintbox.QuestLeaf(inks[0]) : gray;
                var hit = plant.AddComponent<SphereCollider>();
                hit.isTrigger = true;
                hit.center = Vector3.up * .20f;
                hit.radius = .205f;
                plants.Add(t);
                if(lucky)RegisterGift(0,t);
            }
            for(int i=0;i<Meadows.Parcels.Length;i++){
                var parcel=Meadows.Parcels[i];
                var t=Proxy("Quadrifoglio",meshes[1],i+1==(int)Gift.Green?green:farm.Paintbox.QuestLeaf(inks[i+1]),true);
                t.SetPositionAndRotation(parcel.Position(parcel.QuestId),parcel.Rotation(parcel.QuestId));
                t.localScale=Vector3.one*.75f;
                var hit=t.gameObject.AddComponent<SphereCollider>();hit.isTrigger=true;hit.center=Vector3.up*.18f;hit.radius=.18f;
                RegisterGift(i+1,t);t.gameObject.SetActive(false);
            }
            aim=Proxy("Aimed stem",meshes[0],gray,false);
        }

        [SerializeField] List<Transform> practice=new();
        float practiceReset;
#if UNITY_EDITOR
        public void ArrangeBarnPractice(){
            const int columns=9, rows=4;
            for(int i=0;i<columns*rows;i++){
                if(i>=practice.Count){var copy=Instantiate(practice[0],transform);copy.name="Practice clover";practice.Add(copy);}
                practice[i].position=new Vector3(-24.0f+(i%columns)*.46f,.012f,10.65f+(i/columns)*.48f);
            }
        }
#endif
        internal bool IsPractice(Transform stem)=>practice.Contains(stem);
        internal void LayPracticeRow(Vector3 start){
            for(int i=0;i<12;i++){
                var t=Instantiate(Sample,transform);t.name="Practice clover";
                t.position=start+new Vector3(i%4*.40f,0,i/4*.44f);
                practice.Add(t);
            }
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
            if(Meadows.IsLucky(p,id))return questPlants[System.Array.IndexOf(Meadows.Parcels,p)+1];
            aim.position=p.Position(id);aim.rotation=p.Rotation(id);return aim;
        }
        internal void StirGrass(Vector3 center,Vector3 direction){
            ground.Stir(center,direction);ResetBending();
            if(Mathf.Abs(center.x)>11 || Mathf.Abs(center.z)>9)return;
            foreach(var t in plants)if(t.gameObject.activeSelf && (t.position-center).sqrMagnitude<2)bending.Add((t,t.localRotation));
        }
        public int Mow(Vector3 center,Vector3 forward,float width,float depth,int limit,out bool spotted)
        {
            int count=Meadows.Mow(center,forward,width,depth,limit,out spotted);
            if(spotted)Spotted=questPlants[System.Array.IndexOf(Meadows.Parcels,Meadows.Spotted)+1];
            if(Mathf.Abs(center.x)<12+width && Mathf.Abs(center.z)<9+depth)
            {
                Vector3 side=new(forward.z,0,-forward.x);
                foreach(var t in plants)
                {
                    if(!t.gameObject.activeSelf)continue;
                    Vector3 d=t.position-center;
                    if(Mathf.Abs(Vector3.Dot(side,d))>width || Mathf.Abs(Vector3.Dot(forward,d))>depth)continue;
                    if(IsQuest(t)){Spotted=t;spotted=true;continue;}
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

        // The rake draws the row from the aimed stem toward the player; the scythe cuts across it.
        internal static bool InStroke(FieldTool tool, Vector3 delta, Vector3 forward, float spread)
        {
            if (tool == FieldTool.Hand) return delta.sqrMagnitude < 1.05f;
            float depth = Vector3.Dot(delta, forward);
            float sideways = Mathf.Abs(delta.x * forward.z - delta.z * forward.x);
            if (tool == FieldTool.Rake) return depth <= .12f && depth >= -1.9f - spread && sideways <= .48f + spread * .5f;
            return Mathf.Abs(depth) <= .7f + spread * .5f && sideways <= 1.55f + spread;
        }

        // Preview and commit use the same selection, including the remaining basket space.
        int Select(Transform first,Vector3 eye,Vector3 forward,HarvestLedger ledger,int bonus,out MeadowParcel parcel)
        {
            parcel=null;neighbours.Clear();candidates.Clear();
            if(!first)return 0;
            if(IsQuest(first))return ledger.Equipped==FieldTool.Hand && first.gameObject.activeSelf ? 1 : 0;
            bool training=IsPractice(first);
            int limit=training?ledger.HarvestLimit+bonus:Mathf.Min(ledger.Capacity-ledger.Stems,ledger.HarvestLimit+bonus);
            if(limit<=0)return 0;
            if(first==aim){
                parcel=aimedParcel;
                if(parcel==null || !parcel.IsOpen || !parcel.Standing(aimedId))return 0;
                Meadows.ManualCandidates(parcel,aimedId,eye,forward,ledger,bonus,limit,candidates);
                return Mathf.Min(limit,candidates.Count);
            }
            if(!Contains(first))return 0;
            if(limit>1){
                float reach=ledger.HarvestReach,spread=ledger.ToolLevel*.13f+bonus*.12f;
                foreach(var t in training?practice:plants){
                    if(t==first || IsQuest(t) || !t.gameObject.activeSelf)continue;
                    if((ledger.Equipped!=FieldTool.Rake || Vector3.Dot(t.position-eye,forward)>.18f) &&
                        InStroke(ledger.Equipped,t.position-first.position,forward,spread) &&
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
            if(IsQuest(first)){
                var gift=gifts[first];
                if(gift!=Gift.Red){
                    var plot=Meadows.Parcels[(int)gift-1];
                    Meadows.Take(plot,plot.QuestId);
                }
                pocket.Add(gift);Take(first,picked);return true;
            }
            for(int i=0;i<count;i++){
                if(IsPractice(first)){
                    var tuft=i==0?first:neighbours[i-1];picked.Add(tuft);tuft.gameObject.SetActive(false);
                    practiceReset=Time.time+2;continue;
                }
                if(!ledger.StoreStem())break;
                if(parcel==null){Take(i==0?first:neighbours[i-1],picked);continue;}
                int id=candidates[i];
                if(visuals.Count<=i)visuals.Add(Proxy("Harvested stem",meshes[0],Sample.GetComponent<Renderer>().sharedMaterial,false));
                var proxy=visuals[i];proxy.SetPositionAndRotation(parcel.Position(id),parcel.Rotation(id));
                proxy.localScale=Vector3.one*parcel.StemScale;
                picked.Add(proxy);Meadows.Take(parcel,id);Harvested++;
            }
            if(picked.Count>0 && !IsPractice(first)){
                Meadows.Track(first.position,forward);
                ground.Record(picked,ledger.Equipped,forward,parcel!=null);
                ResetBending();
                if(parcel==null){
                    var area=new Bounds(first.position,Vector3.zero);
                    foreach(var cut in picked)area.Encapsulate(cut.position);
                    area.Expand(1.6f);
                    foreach(var stem in plants)
                        if(stem.gameObject.activeSelf && area.Contains(stem.position))bending.Add((stem,stem.localRotation));
                }
            }
            return false;
        }

        void ResetBending()
        {
            foreach(var p in bending)p.stem.localRotation=p.rest;
            bending.Clear();
        }

        internal void Draw(Vector3 eye)
        {
            if(practiceReset>0 && Time.time>=practiceReset){
                foreach(var tuft in practice)tuft.gameObject.SetActive(true);practiceReset=0;
            }
            if(ground.Moving){
                foreach(var p in bending)
                    p.stem.localRotation=p.rest*Quaternion.Euler(ground.BendAt(p.stem.position),0,0);
            }else if(bending.Count>0)ResetBending();
            Meadows.Draw(eye,ground);
            ground.Draw(eye);
        }

        void Take(Transform plant, List<Transform> picked)
        {
            MarkStarter(plant);Harvested++;picked.Add(plant);
            plant.gameObject.SetActive(false);
        }

        void MarkStarter(Transform t)
        {
            if(!starterAddresses.TryGetValue(t,out int i))return;
            StarterCut++;StarterMap.SetPixel(i%Columns,i/Columns,new Color32(147,103,79,255));
            starterMapDirty=true;
        }
        public void FlushStarterMap(){if(starterMapDirty){StarterMap.Apply(false);starterMapDirty=false;}}

        static Mesh PlantMesh(int leaves,bool compact=false)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();
            var uv=new List<Vector2>();var triangles=new List<int>();
            void Vertex(Vector3 pos,Vector2 tex){
                vertices.Add(pos);uv.Add(tex);
            }
            void Triangle(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}

            // The petiole narrows and bends into the crown. Each blade has its own short neck.
            Vector3[] stalk={new(0,0,0),new(-.013f,.067f,.006f),new(-.006f,.133f,.014f),new(.021f,.187f,.018f)};
            var crown=stalk[stalk.Length-1];
            const int sides=6;
            for(int ring=0;ring<stalk.Length;ring++){
                float t=ring/(stalk.Length-1f);
                for(int k=0;k<sides;k++){
                    float angle=k*2*Mathf.PI/sides;
                    var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vertex(stalk[ring]+radial*Mathf.Lerp(.0115f,.007f,t),new(.16f,.07f+.09f*t));
                }
                if(ring==0)continue;
                for(int k=0;k<sides;k++){
                    int a=(ring-1)*sides+k,b=(ring-1)*sides+(k+1)%sides;
                    Triangle(a,a+sides,b);Triangle(b,a+sides,b+sides);
                }
            }

            // The centre stops at the notch while the two shoulders extend past it.
            // The cross-sections narrow again at the rounded ends of the lobes.
            float[] width={.005f,.023f,.062f,.101f,.118f,.116f,.096f,.064f};
            float[] spine={0,.023f,.054f,.085f,.117f,.143f,.161f,.174f};
            float[] edge={0,.023f,.059f,.097f,.132f,.160f,.184f,.195f};
            int columns=compact?5:9;
            int[] rows=compact?new[]{0,2,4,6,7}:new[]{0,1,2,3,4,5,6,7};
            for(int leaf=0;leaf<leaves;leaf++){
                float angle=leaf*360f/leaves+(leaf==1?-5:leaf==2?3:0);
                float lift=leaf==0?17:leaf==1?6:leaf==2?25:12;
                var turn=Quaternion.Euler(0,angle,0)*Quaternion.Euler(-lift,0,leaf%2==0?7:-10);
                float length=leaf==1?1.04f:leaf==2?.94f:1;
                var offset=new Vector2(leaf%2,leaf/2)*.5f;
                int first=vertices.Count;
                for(int row=0;row<rows.Length;row++)for(int k=0;k<columns;k++){
                    int j=rows[row];
                    float t=j/(width.Length-1f),s=k*2f/(columns-1)-1,side=Mathf.Abs(s);
                    float arch=Mathf.Sin(t*Mathf.PI);
                    float x=s*width[j]*(s<0?.97f:1.04f)*(leaves==4?.81f:1)+.006f*t*t;
                    float z=Mathf.Lerp(spine[j],edge[j],side)+
                        .026f*Mathf.Sin(side*Mathf.PI)*t*t*t;
                    // Lift the shoulders out of the midrib and let the outer edge roll down.
                    float y=.024f*arch-.013f*t*t+.032f*side*(.27f+.73f*arch)
                        -.025f*side*side*side*side*arch+.009f*s*t;
                    y*=Mathf.Clamp01(t*6f);
                    var pos=crown+turn*new Vector3(x,y,z*length);
                    var tex=offset+.5f*new Vector2(.018f+.964f*k/(columns-1),.018f+.964f*t);
                    Vertex(pos,tex);
                    if(row==0 || k==0)continue;
                    int i=first+row*columns+k;
                    Triangle(i-columns-1,i-1,i-columns);
                    Triangle(i-columns,i-1,i);
                }
            }
            var mesh = new Mesh { name = compact?"Meadow clover":$"{leaves}-leaf clover" };
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            mesh.GetNormals(normals);
            for(int i=0;i<stalk.Length*sides;i++){
                float angle=(i%sides)*2*Mathf.PI/sides;
                normals[i]=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            }
            mesh.SetNormals(normals);
            return mesh;
        }
        void OnDestroy() { if(inSeason){Meadows.Dispose();Destroy(StarterMap);} }
    }
}
