using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    public sealed class OuterMeadows
    {
        public readonly MeadowParcel[] Parcels;
        public MeadowParcel LuckyParcel { get; private set; }
        public int LuckyId { get; private set; }=-1;
        public int Harvested { get; private set; }
        public Vector3 LastStart { get; private set; }
        public Vector3 LastEnd { get; private set; }
        public bool HasTrack { get; private set; }
        Vector3 focus=new(float.MaxValue,0,0);
        float nextRefresh,nextMap;
        bool changed;
        readonly List<Matrix4x4> instances=new(4096);
        readonly Matrix4x4[] batch=new Matrix4x4[511];
        readonly Mesh mesh;
        readonly Material gray;
        readonly List<(int id,float distance)> neighbours=new(512);

        public OuterMeadows(Farmyard yard,Mesh mesh,Material gray,int luckyIndex)
        {
            this.mesh=mesh;this.gray=gray;
            int seed=Random.Range(0,1000000);
            MeadowParcel Make(string name,float x,float z,int w,int h,int count)=>new(name,new(x,0,z),w,h,count,seed++,yard.transform,yard.Paint(Color.white));
            Parcels=new[]{Make("Mulberry Grove",14,-8,400,250,100000),Make("Old Orchard",68,-8,800,500,400000),
                Make("Mill Rise",14,60,1000,1000,1000000),Make("Long Meadow",145,60,2500,1400,3499340)};
            foreach(var parcel in Parcels)
            {
                if(luckyIndex>=0 && luckyIndex<parcel.Count){LuckyParcel=parcel;LuckyId=luckyIndex;break;}
                luckyIndex-=parcel.Count;
            }
        }
        public MeadowParcel At(Vector3 p)
        {
            foreach(var plot in Parcels) if(plot.Bounds.Contains(new Vector2(p.x,p.z)))return plot;
            return null;
        }
        public bool IsLucky(MeadowParcel p,int id)=>p==LuckyParcel && id==LuckyId;
        public int Nearest(MeadowParcel p,Vector3 point,float radius)
        {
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
            parcel.Take(id); Harvested++;changed=true;
        }
        public void ManualCandidates(MeadowParcel p,int first,Vector3 eye,Vector3 forward,HarvestLedger ledger,int bonus,int limit,List<int> result)
        {
            result.Clear(); result.Add(first);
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
                    if((pos+Vector3.up*.08f-eye).sqrMagnitude<=reach*reach &&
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
                var area=p.Cells(center,halfWidth+depth);
                if(area.width==0||area.height==0)continue;
                Vector3 side=new(forward.z,0,-forward.x);
                for(int z=area.yMin;z<area.yMax;z++)for(int x=area.xMin;x<area.xMax;x++)
                {
                    int id=z*p.Columns+x;if(!p.Standing(id))continue;
                    var d=p.Position(id)-center;
                    if(Mathf.Abs(Vector3.Dot(d,side))>halfWidth || Mathf.Abs(Vector3.Dot(d,forward))>depth)continue;
                    if(IsLucky(p,id)){spotted=true;continue;}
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
        public void Draw(Vector3 eye)
        {
            if(Time.time>=nextMap){foreach(var p in Parcels)p.Flush();nextMap=Time.time+.4f;}
            eye.y=0;
            if((eye-focus).sqrMagnitude>.16f || changed && Time.time>=nextRefresh)
            {
                focus=eye;changed=false;nextRefresh=Time.time+.09f;instances.Clear();
                foreach(var p in Parcels)
                {
                    var area=p.Cells(eye,13);
                    for(int z=area.yMin;z<area.yMax;z++)for(int x=area.xMin;x<area.xMax;x++)
                    {
                        int id=z*p.Columns+x;if(!p.Standing(id)||IsLucky(p,id))continue;
                        float xDist=p.Origin.x+(x+.5f)*MeadowParcel.Pitch-eye.x,zDist=p.Origin.z+(z+.5f)*MeadowParcel.Pitch-eye.z;
                        float d=xDist*xDist+zDist*zDist;
                        int step=d<8?1:d<32?3:6;
                        if(d>169 || z%step!=0||x%step!=0)continue;
                        instances.Add(Matrix4x4.TRS(p.Position(id),p.Rotation(id),Vector3.one*(step==1?.34f:.49f)));
                    }
                }
            }
            for(int i=0;i<instances.Count;i+=batch.Length)
            {
                int length=Mathf.Min(batch.Length,instances.Count-i);instances.CopyTo(i,batch,0,length);
                var rp=new RenderParams(gray){shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
                Graphics.RenderMeshInstanced(rp,mesh,0,batch,length);
            }
        }
        public void Dispose(){foreach(var p in Parcels)p.Dispose();}
    }
}
