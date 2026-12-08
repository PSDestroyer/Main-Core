using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    [System.Serializable]
    public sealed class OuterMeadows
    {
        OuterMeadows(){}

        [SerializeField] public MeadowParcel[] Parcels;
        internal MeadowParcel Spotted {get;private set;}
        public int Harvested { get; private set; }
        public Vector3 LastStart { get; private set; }
        public Vector3 LastEnd { get; private set; }
        public bool HasTrack { get; private set; }
        Vector3 focus=new(float.MaxValue,0,0);
        float nextRefresh,nextMap;
        bool changed;
        readonly List<Matrix4x4> instances=new(4096);
        readonly List<Matrix4x4> distantPatches=new(8192);
        Mesh patchMesh;
        const string DistanceKey="Quadrifoglio.CloverDrawDistance";
        internal static readonly int[] Distances={24,60,120};
        static int selectedDistance;
        int lastDistance;
        internal static int DrawDistance {
            get {
                if(selectedDistance==0){
                    int saved=PlayerPrefs.GetInt(DistanceKey,60);
                    selectedDistance=System.Array.IndexOf(Distances,saved)>=0?saved:60;
                }
                return selectedDistance;
            }
            set {
                if(System.Array.IndexOf(Distances,value)<0 || DrawDistance==value)return;
                selectedDistance=value;
                PlayerPrefs.SetInt(DistanceKey,value);PlayerPrefs.Save();
            }
        }
        // Each larger ring samples the same parcel grid at a coarser power-of-two stride.
        static readonly (float radius,float spacing)[] bands={(5,0),(13,.34f),(28,.66f),(64,1.15f),(120,1.9f)};
        readonly Matrix4x4[] batch=new Matrix4x4[511];
        [SerializeField] Mesh mesh;
        [SerializeField] Material gray;
        readonly List<(int id,float distance)> neighbours=new(512);

        public OuterMeadows(Farmyard yard,Mesh mesh,Material gray)
        {
            this.mesh=mesh;this.gray=gray;
            int seed=Random.Range(0,1000000);
            MeadowParcel Make(string name,string shortName,FarmPlate plate,float x,float z,int columns,int count,float pitch,Color32 leafTone,float gateX=8){
                var p=new MeadowParcel(name,new(x,0,z),columns,(count+columns-1)/columns,count,seed++,yard.transform,yard.Paint(Color.white),pitch,leafTone);
                p.ShortName=shortName;p.Plate=plate;p.Entrance=p.Origin+new Vector3(gateX,0,-.45f);
                return p;
            }
            Parcels=new[]{
                Make("Gelseto","Gelsi",FarmPlate.Grove,14,-8,50,1500,.62f,new(115,146,115,255)),
                Make("Frutteto Antico","Frutteto",FarmPlate.Orchard,74,-12,100,7500,.44f,new(147,157,105,255)),
                Make("Poggio del Mulino","Mulino",FarmPlate.Mill,14,60,250,37500,.21f,new(158,161,125,255)),
                Make("Piana delle Mele","Piana",FarmPlate.Orchard,137,-12,500,187500,.15f,new(159,148,105,255)),
                Make("Pascolo del Crinale","Crinale",FarmPlate.Meadow,72,60,500,937500,.135f,new(124,151,142,255),32),
                Make("Prato Lungo","Prato",FarmPlate.Meadow,145,60,2500,3828200,.125f,new(146,163,117,255))};
            foreach(var parcel in Parcels)parcel.QuestId=Random.Range(0,parcel.Count);
        }
        public MeadowParcel At(Vector3 p)
        {
            foreach(var plot in Parcels) if(plot.Bounds.Contains(new Vector2(p.x,p.z)))return plot;
            return null;
        }
        public bool IsLucky(MeadowParcel p,int id)=>p!=null && id==p.QuestId;
        public int Nearest(MeadowParcel p,Vector3 point,float radius)
        {
            if(!p.IsOpen)return -1;
            var area=p.Cells(point,radius);float best=radius*radius;int nearest=-1;
            for(int z=area.yMin;z<area.yMax;z++)for(int x=area.xMin;x<area.xMax;x++)
            {
                int id=z*p.Columns+x;if(!p.Standing(id))continue;
                float d=(p.Position(id)-point).sqrMagnitude;
                if(d<best){best=d;nearest=id;}
            }
            return nearest;
        }
        public void Take(MeadowParcel parcel,int id)
        {
            if(parcel.Take(id)){Harvested++;changed=true;}
        }
        public void ManualCandidates(MeadowParcel p,int first,Vector3 eye,Vector3 forward,HarvestLedger ledger,int bonus,int limit,List<int> result)
        {
            result.Clear();if(!p.IsOpen || !p.Standing(first))return;
            result.Add(first);
            if(limit<=1)return;
            Vector3 origin=p.Position(first);
            float reach=ledger.HarvestReach, spread=ledger.ToolLevel*.13f+bonus*.12f;
            // Dense parcels usually contain a whole stroke within half a metre.
            // A full local circle contains every stem nearer than its outer edge.
            void Gather(float radius,bool innerCircle)
            {
                neighbours.Clear();
                var area=p.Cells(origin,radius);
                for(int z=area.yMin;z<area.yMax;z++)for(int x=area.xMin;x<area.xMax;x++)
                {
                    int id=z*p.Columns+x;
                    if(id==first || !p.Standing(id) || IsLucky(p,id))continue;
                    Vector3 pos=p.Position(id),delta=pos-origin;
                    float distance=delta.sqrMagnitude;
                    if(innerCircle && distance>radius*radius)continue;
                    if((ledger.Equipped!=FieldTool.Rake || Vector3.Dot(pos-eye,forward)>.18f) &&
                        (pos+Vector3.up*.08f-eye).sqrMagnitude<=reach*reach &&
                        CloverField.InStroke(ledger.Equipped,delta,forward,spread))neighbours.Add((id,distance));
                }
            }
            Gather(.5f,true);
            if(neighbours.Count<limit-1)Gather(reach,false);
            neighbours.Sort((a,b)=>a.distance.CompareTo(b.distance));
            for(int i=0;i<neighbours.Count && result.Count<limit;i++)result.Add(neighbours[i].id);
        }
        public int Mow(Vector3 center,Vector3 forward,float halfWidth,float depth,int limit,out bool spotted)
        {
            spotted=false;int taken=0;
            foreach(var p in Parcels)
            {
                if(!p.IsOpen)continue;
                var area=p.Cells(center,halfWidth+depth);
                if(area.width==0||area.height==0)continue;
                Vector3 side=new(forward.z,0,-forward.x);
                for(int z=area.yMin;z<area.yMax;z++)for(int x=area.xMin;x<area.xMax;x++)
                {
                    int id=z*p.Columns+x;if(!p.Standing(id))continue;
                    var d=p.Position(id)-center;
                    if(Mathf.Abs(Vector3.Dot(d,side))>halfWidth || Mathf.Abs(Vector3.Dot(d,forward))>depth)continue;
                    if(IsLucky(p,id)){Spotted=p;spotted=true;continue;}
                    if(taken<limit){Take(p,id);taken++;}
                }
            }
            if(taken>0) Track(center,forward);
            return taken;
        }
        public void Track(Vector3 point,Vector3 direction)
        {
            if(!HasTrack || (LastEnd-point).sqrMagnitude>36 || Vector3.Dot((LastEnd-LastStart).normalized,direction)<.6f)
                LastStart=point-direction*.5f;
            LastEnd=point;HasTrack=true;
        }
        public void Draw(Vector3 eye)=>Draw(eye,null);
#if UNITY_EDITOR
        public void DrawSceneView(Vector3 focus,Camera camera)=>Draw(focus,null,camera);
#endif
        internal void Draw(Vector3 eye,HarvestGround ground,Camera camera=null)
        {
            if(!camera && Time.time>=nextMap){foreach(var p in Parcels)p.Flush();nextMap=Time.time+.4f;}
            eye.y=0;
            int distance=DrawDistance;
            if((eye-focus).sqrMagnitude>.16f || distance!=lastDistance || changed && Time.time>=nextRefresh)
            {
                focus=eye;lastDistance=distance;changed=false;nextRefresh=Time.time+.09f;
                instances.Clear();distantPatches.Clear();
                foreach(var parcel in Parcels)Gather(parcel,eye,distance);
            }
            var parameters=new RenderParams(gray){camera=camera,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            Submit(instances,mesh,parameters,ground);
            if(distantPatches.Count==0)return;
            if(!patchMesh)patchMesh=Resources.Load<GameObject>("MeadowCloverPatch").GetComponentInChildren<MeshFilter>().sharedMesh;
            Submit(distantPatches,patchMesh,parameters,null);
        }

        void Gather(MeadowParcel parcel,Vector3 eye,int distance)
        {
            float inner=0;
            foreach(var band in bands){
                if(inner>=distance)break;
                float outer=Mathf.Min(distance,band.radius);
                var cells=parcel.Cells(eye,outer);
                int stride=1;
                while(stride*parcel.Pitch<band.spacing)stride*=2;
                int firstX=(cells.xMin+stride-1)/stride*stride;
                int firstZ=(cells.yMin+stride-1)/stride*stride;
                for(int z=firstZ;z<cells.yMax;z+=stride)
                for(int x=firstX;x<cells.xMax;x+=stride){
                    int id=z*parcel.Columns+x;
                    if(!parcel.Standing(id) || IsLucky(parcel,id))continue;
                    Vector3 pos=parcel.Position(id);
                    float sq=(pos-eye).sqrMagnitude;
                    // Stable variation staggers the transition across the meadow as the player walks.
                    uint noise=unchecked((uint)id*2654435761u);
                    float shift=.90f+(noise>>24)*(.10f/255f);
                    float lodSq=sq/(shift*shift);
                    if(lodSq<inner*inner || lodSq>=outer*outer)continue;
                    float edge=outer==distance?Mathf.Clamp01((distance-Mathf.Sqrt(lodSq))/(distance*.10f)):1f;
                    bool detailed=inner<13;
                    Vector3 scale;
                    if(detailed){
                        float size=stride==1?parcel.StemScale:Mathf.Max(.62f,parcel.StemScale);
                        scale=Vector3.one*size;
                    }else{
                        float width=Mathf.Max(.58f,stride*parcel.Pitch);
                        scale=new Vector3(width,Mathf.Lerp(.7f,1,shift),width);
                    }
                    var list=detailed?instances:distantPatches;
                    list.Add(Matrix4x4.TRS(pos,parcel.Rotation(id),scale*edge));
                }
                inner=outer;
            }
        }

        void Submit(List<Matrix4x4> poses,Mesh model,RenderParams parameters,HarvestGround ground)
        {
            for(int i=0;i<poses.Count;i+=batch.Length){
                int length=Mathf.Min(batch.Length,poses.Count-i);
                poses.CopyTo(i,batch,0,length);
                if(ground!=null && ground.Moving)for(int j=0;j<length;j++){
                    float angle=ground.BendAt(batch[j].GetColumn(3));
                    if(Mathf.Abs(angle)>.03f)batch[j]*=Matrix4x4.Rotate(Quaternion.Euler(angle,0,0));
                }
                Graphics.RenderMeshInstanced(parameters,model,0,batch,length);
            }
        }
        public void Dispose(){foreach(var p in Parcels)p.Dispose();}
    }
}
