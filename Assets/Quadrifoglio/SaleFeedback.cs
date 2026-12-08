using UnityEngine;

namespace Quadrifoglio
{
    // The ledger settles on E. These props only replay the delivery in the world.
    [System.Serializable]
    public sealed class SaleFeedback
    {
        SaleFeedback(){}

        const int PerContainer = 12;
        const int LargeDelivery = 10;
        [SerializeField] Farmyard yard;
        HarvestLedger ledger;
        PromiseSet set;
        [SerializeField] Transform basket;
        [SerializeField] Transform[] stems = new Transform[PerContainer*2];
        readonly Vector3[] launch = new Vector3[PerContainer*2];
        readonly bool[] released = new bool[PerContainer*2];
        FeedingRabbit[] farmRabbits,foldRabbits;
        FeedingRabbit[] rabbits;
        [SerializeField] AudioSource counterAudio, troughAudio;
        [SerializeField] AudioClip coins, wood, leaves, landing;
        float age;
        int handCount, cartCount, diners, delivered;
        bool running, clinked, landed, pouring;
        public string Receipt { get; private set; }
        public float ReceiptOpacity => running ? Mathf.Clamp01((2.4f-age)/.35f) : 0;
        public bool HoldingBasket => basket.gameObject.activeSelf;

        public SaleFeedback(HarvestLedger ledger,Farmyard yard,PromiseSet set,Camera camera,AudioClip coins,AudioClip wood,AudioClip leaves,AudioClip landing)
        {
            this.ledger=ledger; this.yard=yard; this.set=set;
            this.coins=coins; this.wood=wood; this.leaves=leaves; this.landing=landing;
            basket=Object.Instantiate(set.Basket,camera.transform,false);
            basket.name="Basket in hand";
            basket.localScale=Vector3.one*.82f;
            basket.gameObject.SetActive(false);
            var parent=new GameObject("Clover deliveries").transform;
            parent.SetParent(yard.transform,false);
            var sample=set.LessonStem;
            for (int i=0;i<stems.Length;i++)
            {
                var stem=Object.Instantiate(sample,parent,false);
                stem.name="Delivered clover";
                stem.gameObject.SetActive(false);
                stems[i]=stem;
            }
            farmRabbits=System.Array.ConvertAll(yard.Rabbits,r=>new FeedingRabbit(r));
            foldRabbits=new[]{new FeedingRabbit(yard.FoldRabbit)};
            counterAudio=Emitter(parent,set.MangerPosition+Vector3.up);
            troughAudio=Emitter(parent,set.MangerPosition+Vector3.up*.4f);
        }

        static AudioSource Emitter(Transform parent,Vector3 point)
        {
            var obj=new GameObject("Delivery sounds");
            obj.transform.SetParent(parent,false);
            obj.transform.position=point;
            var source=obj.AddComponent<AudioSource>();
            source.playOnAwake=false; source.spatialBlend=.6f; source.minDistance=2.5f; source.dopplerLevel=0;
            return source;
        }

        internal void Bind(HarvestLedger inventory,PromiseSet props){
            ledger=inventory;set=props;
            farmRabbits=System.Array.ConvertAll(yard.Rabbits,r=>new FeedingRabbit(r));
            foldRabbits=new[]{new FeedingRabbit(yard.FoldRabbit)};
        }
        internal void BindBasket(int rank){
            string band="Basket binding "+rank;
            set.Basket.Find(band).gameObject.SetActive(true);basket.Find(band).gameObject.SetActive(true);
        }

        public void Begin(int hand,int cart,int payment,bool firstDelivery,int bulk=0,Transform dish=null)
        {
            EndPour();
            if(running) Finish();
            set.FeedAt(dish?dish:yard.Dish);
            rabbits=set.Feeder==yard.FoldDish?foldRabbits:farmRabbits;
            counterAudio.transform.position=set.MangerPosition+Vector3.up;
            troughAudio.transform.position=set.MangerPosition+Vector3.up*.4f;
            handCount=hand; cartCount=cart;delivered=hand+cart+bulk;
            set.Hay.gameObject.SetActive(false);
            for(int i=0;i<set.Hay.childCount;i++)set.Hay.GetChild(i).gameObject.SetActive(i<delivered);
            age=0; landed=false; clinked=false; running=true;
            Receipt=$"{delivered:N0} {(delivered==1?"clover":"clovers")}  ·  +{HarvestLedger.Money(payment)}";
            System.Array.Clear(released,0,released.Length);
            basket.gameObject.SetActive(hand>0);
            diners=firstDelivery ? 0 : bulk>0 ? Mathf.Min(3,rabbits.Length) : delivered>=LargeDelivery ? Mathf.Min(2,rabbits.Length) : 1;
            System.Array.Sort(rabbits,(a,b)=>a.DistanceTo(set.MangerPosition).CompareTo(b.DistanceTo(set.MangerPosition)));
            for(int i=0;i<diners;i++) rabbits[i].Start(set.MangerPosition,i);
            if(cart>0) counterAudio.PlayOneShot(wood,.8f);
            if(hand>0) counterAudio.PlayOneShot(leaves,hand==1?.42f:.68f);
            Tick(0);
        }

        public void Tick(float dt)
        {
            if(!running) return;
            age+=dt;
            if(handCount>0)
            {
                float lift=Mathf.SmoothStep(0,1,age/.18f)*(1-Mathf.SmoothStep(0,1,(age-.66f)/.30f));
                basket.localPosition=new(.27f,-.60f+.37f*lift,.63f);
                float tip=Mathf.SmoothStep(0,1,(age-.12f)/.25f);
                basket.localRotation=Quaternion.Euler(12+64*tip,-16,8+31*tip);
                basket.gameObject.SetActive(age<.96f);
            }
            if(cartCount>0)
            {
                float open=Mathf.SmoothStep(0,1,age/.20f)*(1-Mathf.SmoothStep(0,1,(age-.80f)/.30f));
                yard.Cart.OpenGate(open);
                int visibleLoad=Mathf.RoundToInt(cartCount*(1-Mathf.InverseLerp(.17f,.60f,age)));
                yard.Cart.ShowLoad(visibleLoad+ledger.CartLoad);
            }
            AnimateStems(0,handCount);
            AnimateStems(PerContainer,cartCount);

            if(!landed && age>=.60f)
            {
                landed=true;set.Hay.gameObject.SetActive(true);
                troughAudio.PlayOneShot(delivered>=LargeDelivery ? landing : leaves,.62f);
            }
            if(!clinked && age>=.33f)
            {
                clinked=true;
                counterAudio.PlayOneShot(coins,.78f);
            }
            if(age<=1.15f)
            {
                float lift=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.33f));
                set.Arm.localRotation=Quaternion.Euler(29*lift,0,0);
            }
            for(int i=0;i<diners;i++) rabbits[i].Pose(age-i*.13f);
            if(age>=3.25f) Finish();
        }

        public void PourCargo(float progress,Vector3 outlet){
            if(progress<=0){EndPour();return;}
            if(running)Finish();
            if(!pouring){
                counterAudio.transform.position=outlet;
                counterAudio.PlayOneShot(wood,.76f);
            }
            pouring=true;
            for(int i=0;i<PerContainer;i++){
                float cycle=progress*4-i/(float)PerContainer;
                bool lastTuft=progress>.84f && i<3;
                float t=lastTuft?Mathf.Clamp01((progress-.84f-i*.013f)/.12f):Mathf.Repeat(cycle,1);
                var stem=stems[i];stem.gameObject.SetActive(cycle>=0 && (lastTuft || progress<.87f));
                var scatter=new Vector3(Mathf.Cos(i*2.4f)*.69f,.25f,Mathf.Sin(i*2.4f)*.30f);
                stem.position=Vector3.Lerp(outlet,yard.Dish.position+scatter,t)+Vector3.up*(1.25f*t*(1-t));
                stem.rotation=Quaternion.Euler(t*115,i*137,25);
                stem.localScale=Vector3.one*.65f;
            }
        }
        void EndPour(){
            if(!pouring)return;
            pouring=false;
            for(int i=0;i<PerContainer;i++)stems[i].gameObject.SetActive(false);
        }

        void AnimateStems(int offset,int sold)
        {
            int count=Mathf.Min(sold,PerContainer);
            for(int i=0;i<count;i++)
            {
                int index=offset+i;
                var stem=stems[index];
                float phase=(i+.5f)/count;
                float start=.20f+.23f*phase;
                float scatter=i*2.39996f;
                Vector3 spread=new(Mathf.Cos(scatter),0,Mathf.Sin(scatter));
                float t=Mathf.Clamp01((age-start)/.43f);
                if(!released[index])
                {
                    Vector3 origin=offset==0 ? basket.TransformPoint(new Vector3(0,.25f,.04f)) : yard.Cart.UnloadLip;
                    launch[index]=origin+spread*(i==0?0:.075f);
                    released[index]=age>=start;
                }
                bool visible=age<2.4f && (offset==0 || released[index]);
                stem.gameObject.SetActive(visible);
                if(!visible) continue;
                Vector3 end=set.MangerPosition+Vector3.up*.255f+Vector3.Scale(spread,new Vector3(.28f,0,.15f))*Mathf.Sqrt(phase);
                stem.position=Vector3.Lerp(launch[index],end,t)+Vector3.up*(4*t*(1-t)*.35f);
                stem.rotation=Quaternion.Euler(10+t*(55+i%4*11),scatter*Mathf.Rad2Deg+t*57,0);
                float scale=(.50f+.10f*(i%3))*(1-Mathf.InverseLerp(1.85f,2.4f,age));
                stem.localScale=Vector3.one*scale;
            }
        }

        public void Finish()
        {
            if(!running) return;
            running=false;
            basket.gameObject.SetActive(false);
            foreach(var stem in stems) stem.gameObject.SetActive(false);
            if(cartCount>0) { yard.Cart.OpenGate(0); yard.Cart.ShowLoad(ledger.CartLoad); }
            for(int i=0;i<diners;i++) rabbits[i].Rest();
            if(age<1.15f) set.Arm.localRotation=Quaternion.identity;
        }

        sealed class FeedingRabbit
        {
            readonly Transform root, face;
            readonly Transform[] ears=new Transform[2];
            Vector3 home, feeding;
            Quaternion rest, facing;

            public FeedingRabbit(Transform root)
            {
                this.root=root; face=root.Find("Face");
                int i=0;
                foreach(Transform part in face) if(part.name=="Ear") ears[i++]=part;
            }
            public float DistanceTo(Vector3 point) => (root.position-point).sqrMagnitude;
            public void Start(Vector3 trough,int side)
            {
                home=root.position; rest=root.rotation;
                feeding=trough+(side==2?new Vector3(.02f,0,1.13f):new Vector3(side==0?-.75f:.78f,0,.82f));
                facing=Quaternion.LookRotation((feeding-trough).normalized);
            }
            public void Pose(float time)
            {
                float inStep=Mathf.InverseLerp(.16f,.90f,time);
                float outStep=Mathf.InverseLerp(2.25f,3.08f,time);
                float atFeed=Mathf.SmoothStep(0,1,inStep)*(1-Mathf.SmoothStep(0,1,outStep));
                float hop=Mathf.Abs(Mathf.Sin(2*Mathf.PI*(inStep+outStep)))*.10f;
                root.position=Vector3.Lerp(home,feeding,atFeed)+Vector3.up*hop;
                root.rotation=Quaternion.Slerp(rest,facing,atFeed);
                float chew=(15+5*Mathf.Sin(time*24))*atFeed;
                face.localRotation=Quaternion.Euler(-chew,0,0);
                float perk=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(0,.46f,time))*16;
                for(int i=0;i<ears.Length;i++) ears[i].localRotation=Quaternion.Euler(perk,0,(i==0?1:-1)*perk*.5f);
            }
            public void Rest()
            {
                root.SetPositionAndRotation(home,rest);
                face.localRotation=Quaternion.identity;
                foreach(var ear in ears) ear.localRotation=Quaternion.identity;
            }
        }
    }
}
