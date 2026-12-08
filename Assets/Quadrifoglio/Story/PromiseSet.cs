using UnityEngine;

namespace Quadrifoglio
{
    // Physical sets and articulated props for the four story sequences.
    [System.Serializable]
    public sealed class PromiseSet
    {
        PromiseSet(){}

        public readonly Vector3 House = new(-4.6f,1.75f,-12.4f);
        public readonly Vector3 Flat = new(-1200f,0,0);
        public Vector3 Spawn => House + new Vector3(0,.08f,.62f);
        public Transform ShownCard, Card, Lid, Arm, Basket, PlacingHand, PracticeStem, LessonStem, FridgeCard, Pressed, FridgeClover, Cover;
        public GameObject Apartment;
        [SerializeField] Transform farmBucket,foldBucket,farmHay,foldHay;
        [field: SerializeField] internal Transform Feeder {get;private set;}
        public Transform Rabbit=>Feeder==yard.FoldDish?yard.FoldRabbit:yard.Rabbit;
        public Transform Bucket=>Feeder==yard.FoldDish?foldBucket:farmBucket;
        public Transform Hay=>Feeder==yard.FoldDish?foldHay:farmHay;
        public Vector3 PailPosition=>Bucket.position;
        // The rabbit noses the bail from the ground before hopping over to the dish.
        public static Vector3 BesidePail(Vector3 p)=>p+new Vector3(.60f,0,-.15f);
        public Vector3 MangerPosition=>Feeder.position;
        internal void FeedAt(Transform dish)=>Feeder=dish;
        readonly Transform root;
        readonly Material timber, plank, ink, ivory, metal, leaf, clay;
        [SerializeField] Farmyard yard;

        public PromiseSet(Farmyard yard, Texture2D drawing, Texture2D signed)
        {
            this.yard = yard;
            root = Group("The promise",yard.transform,Vector3.zero);
            timber=yard.Paintbox.Get(Pigment.Timber); plank=yard.Paintbox.Get(Pigment.Ochre);
            ink=yard.Paintbox.Get(Pigment.Ink); ivory=yard.Paintbox.Get(Pigment.Linen);
            metal=yard.Paintbox.Get(Pigment.Iron); leaf=yard.Paintbox.Get(Pigment.Orchard);
            clay=yard.Paintbox.Get(Pigment.Tile);
            Treehouse(drawing); FarmProps(); NewHome(signed);
            ShownCard=CardFace(root,new(.52f,1.42f,8.83f),drawing);
            ShownCard.localRotation=Quaternion.Euler(24,7,-7);
            ShownCard.localScale=Vector3.one*.61f;
            ShownCard.gameObject.SetActive(false);
        }

        static Transform Group(string name, Transform parent, Vector3 position)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=position;
            return t;
        }

        Transform Part(string name, Transform parent, Vector3 p, Vector3 size, Material mat,
                       PrimitiveType shape=PrimitiveType.Cube, bool solid=false)
        {
            var obj=GameObject.CreatePrimitive(shape);
            obj.name=name;
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=p; obj.transform.localScale=size;
            obj.GetComponent<Renderer>().sharedMaterial=mat;
            obj.GetComponent<Collider>().enabled=solid;
            return obj.transform;
        }

        void Lettering(Transform parent,string text,Vector3 p,float size,Color color)
        {
            var label=Group(text,parent,p).gameObject.AddComponent<TextMesh>();
            label.text=text; label.anchor=TextAnchor.MiddleCenter; label.alignment=TextAlignment.Center;
            label.fontSize=48; label.characterSize=size; label.color=color;
        }

        Transform CardFace(Transform parent, Vector3 p, Texture2D art)
        {
            var holder=Group("Childhood card",parent,p);
            var paper=yard.Paint(Color.white);
            paper.mainTexture=art;
            Part("Illustration",holder,Vector3.zero,new(1.12f,.70f,1),paper,PrimitiveType.Quad);
            return holder;
        }

        Transform CloverOnCard(Transform card)
        {
            var plant=yard.Field.Lucky;
            var t=Group("Keepsake clover",card,new(.27f,0,.115f));
            t.localRotation=Quaternion.Euler(-90,0,0);
            t.localScale=Vector3.one*.57f;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=plant.GetComponent<MeshFilter>().sharedMesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=plant.GetComponent<MeshRenderer>().sharedMaterial;
            return t;
        }

        void Treehouse(Texture2D art)
        {
            var h=Group("Mulberry treehouse",root,House);
            Part("Mulberry trunk",h,new(-1.90f,-.4f,-.66f),new(.92f,2.7f,.92f),timber,PrimitiveType.Cylinder,true);
            for(int i=0;i<5;i++)
            {
                float a=i*1.25f;
                var bough=Part("Mulberry bough",h,new(-1.55f+Mathf.Sin(a)*1.48f,3.65f+.24f*Mathf.Sin(a*2),-.5f+Mathf.Cos(a)*1.4f),
                    new(2.65f,1.56f,2.2f),leaf,PrimitiveType.Sphere);
                bough.localRotation=Quaternion.Euler(0,i*57,0);yard.MulberryBough(bough);
            }
            Part("Platform",h,new(0,-.105f,0),new(4.8f,.21f,3.8f),plank,solid:true);
            for(int i=-5;i<=5;i++)
                Part("Plank seam",h,new(i*.42f,.002f,0),new(.013f,.005f,3.76f),timber);
            for(int side=-1;side<=1;side+=2)
            {
                Part("Side wall",h,new(side*2.33f,.48f,0),new(.13f,.96f,3.76f),plank,solid:true);
                Part("Window sill",h,new(side*2.33f,1.01f,0),new(.23f,.1f,3.76f),timber);
                Part("Doorpost",h,new(side*1.18f,1.13f,1.84f),new(.15f,2.26f,.15f),timber,solid:true);
                Part("Front rail",h,new(side*1.74f,.55f,1.84f),new(1.10f,.14f,.14f),timber,solid:true);
            }
            Part("Back wall",h,new(0,1.1f,-1.85f),new(4.8f,2.2f,.14f),plank,solid:true);
            Part("Roof",h,new(0,2.48f,-.15f),new(5.1f,.13f,4),clay);
            for(int s=-1;s<=1;s+=2){
                Part("Window awning rail",h,new(s*2.32f,1.61f,-.04f),new(.095f,.09f,3.54f),timber);
                for(int k=0;k<5;k++){
                    var shingle=Part("Roof batten",h,new(s*(.27f+k*.50f),2.57f,-.15f),new(.042f,.042f,4.02f),timber);
                    shingle.localRotation=Quaternion.Euler(0,s*.3f,0);
                }
            }
            Part("Door lintel",h,new(0,2.22f,1.84f),new(2.48f,.13f,.15f),plank);
            // Two sets of pencil marks share the left jamb.
            for(int i=0;i<6;i++)
                Part("Summer height mark",h,new(-1.178f,.82f+i*.10f,1.748f),new(i%2==0?.13f:.075f,.012f,.013f),ink);
            var ramp=Part("Walkway to the field",h,new(0,-.92f,3.48f),new(2.16f,.15f,3.67f),plank,solid:true);
            ramp.localRotation=Quaternion.Euler(28.5f,0,0);
            Part("Window bench",h,new(0,.73f,-1.16f),new(2.23f,.14f,1.1f),timber,solid:true);
            foreach(int side in new[]{-1,1}) Part("Bench leg",h,new(side*.86f,.36f,-1.2f),new(.17f,.72f,.65f),plank);
            Part("Tin base",h,new(0,.84f,-1.12f),new(1.43f,.13f,.95f),metal);
            for(int i=0;i<2;i++)
                Part("Marble",h,new(-.633f,.953f,-.98f+i*.16f),Vector3.one*.084f,i==0?clay:ivory,PrimitiveType.Sphere);
            var penny=Part("Bent penny",h,new(.635f,.918f,-1.18f),new(.097f,.009f,.097f),clay,PrimitiveType.Cylinder);
            penny.localRotation=Quaternion.Euler(0,0,8);
            Lid=Group("Tin hinge",h,new(0,.92f,-1.60f));
            var lid=Part("Biscuit tin lid",Lid,new(0,0,.48f),new(1.45f,.055f,.96f),metal);
            lid.GetComponent<MeshFilter>().sharedMesh=yard.Paintbox.Castings.Enamel;
            var transfer=yard.Paintbox.Plate(FarmPlate.Workshop,Lid,new(0,.031f,.48f),1.04f,.52f);
            transfer.localRotation=Quaternion.Euler(90,180,0);
            Card=CardFace(h,new(0,.927f,-1.12f),art);
            // The top of the drawing points away from a reader standing in front of the bench.
            Card.localRotation=Quaternion.Euler(90,180,0);
            Pressed=CloverOnCard(Card); Pressed.gameObject.SetActive(false);
            PlacingHand=Group("Hand placing the keepsake",h,Vector3.zero);
            var glove=yard.Paintbox.Get(Pigment.Ochre);
            Part("Palm",PlacingHand,new(.155f,.065f,.02f),new(.14f,.085f,.12f),glove,PrimitiveType.Sphere);
            Part("Sleeve",PlacingHand,new(.30f,.082f,.03f),new(.23f,.13f,.14f),yard.Paintbox.Get(Pigment.Serge),PrimitiveType.Sphere);
            Part("Index finger",PlacingHand,new(.065f,.042f,-.014f),new(.12f,.033f,.038f),glove,PrimitiveType.Sphere);
            Part("Thumb",PlacingHand,new(.069f,.024f,.023f),new(.11f,.037f,.040f),glove,PrimitiveType.Sphere);
            PlacingHand.gameObject.SetActive(false);
            Cover=Group("Front cover hinge",Card,new(-.56f,0,0));
            Part("Card cover",Cover,new(.56f,0,-.025f),new(1.12f,.70f,.012f),clay);
            Cover.gameObject.SetActive(false);
        }

        void FarmProps()
        {
            var grandpa=yard.Grandpa;
            Arm=Group("Grandpa's picking arm",grandpa,new(.28f,.73f,-.04f));
            Part("Sleeve",Arm,new(.10f,-.15f,-.10f),new(.212f,.235f,.228f),ivory,PrimitiveType.Capsule);
            Part("Hand",Arm,new(.12f,-.39f,-.20f),new(.16f,.18f,.19f),yard.Paintbox.Get(Pigment.Skin),PrimitiveType.Sphere);
            Part("Index finger",Arm,new(.12f,-.456f,-.282f),new(.055f,.083f,.075f),yard.Paintbox.Get(Pigment.Skin),PrimitiveType.Sphere);
            Part("Rolled work cuff",Arm,new(.12f,-.325f,-.165f),new(.188f,.094f,.19f),ivory,PrimitiveType.Sphere);
            Part("Left cuff",grandpa,new(-.33f,.246f,-.08f),new(.204f,.115f,.215f),ivory,PrimitiveType.Sphere);
            Part("Resting hand",grandpa,new(-.33f,.152f,-.099f),new(.167f,.215f,.173f),yard.Paintbox.Get(Pigment.Skin),PrimitiveType.Sphere);
            Part("Resting thumb",grandpa,new(-.271f,.15f,-.153f),new(.072f,.118f,.071f),yard.Paintbox.Get(Pigment.Skin),PrimitiveType.Sphere);
            Part("Other sleeve",grandpa,new(-.32f,.42f,-.05f),new(.224f,.25f,.228f),ivory,PrimitiveType.Capsule);
            Feeder=yard.Dish;
            farmBucket=Group("Rabbit's pail",root,Farmyard.DishSite+new Vector3(-.48f,0,1.33f));
            Part("Pail",Bucket,new(0,.22f,0),new(.65f,.22f,.65f),metal,PrimitiveType.Cylinder);
            Part("Dark interior",Bucket,new(0,.446f,0),new(.55f,.007f,.55f),ink,PrimitiveType.Cylinder);
            Rabbit.position=BesidePail(PailPosition);
            foldBucket=Object.Instantiate(farmBucket,root);
            foldBucket.position=Farmyard.FoldDishSite+new Vector3(-.38f,0,1.25f);
            yard.FoldRabbit.position=BesidePail(foldBucket.position);
            var trough=yard.Dish;
            var sample=yard.Field.Sample;
            farmHay=Group("Fresh clover",trough,new(0,.255f,0));
            for(int i=0;i<9;i++)
            {
                var stem=Group("Fodder stem",Hay,new((i%3-1)*.18f,-.03f,i/3*.09f-.10f));
                stem.localRotation=Quaternion.Euler(55+i%3*8,i*139,0);
                stem.localScale=Vector3.one*.60f;
                CopyStem(stem,sample);
            }
            Hay.gameObject.SetActive(false);
            foldHay=Object.Instantiate(farmHay,yard.FoldDish,false);
            Feeder=yard.FoldDish;
            Basket=Group("Picking basket",root,new(.24f,1.06f,8.75f));
            Part("Basket base",Basket,new(0,.12f,0),new(.47f,.12f,.36f),plank,PrimitiveType.Cylinder);
            Part("Basket opening",Basket,new(0,.244f,0),new(.39f,.006f,.30f),timber,PrimitiveType.Cylinder);
            for (int i=0;i<3;i++)
                Part("Woven band",Basket,new(0,.055f+i*.069f,0),new(.482f,.012f,.374f),timber,PrimitiveType.Cylinder);
            for(int i=0;i<6;i++){
                var band=Part("Basket binding "+(i+1),Basket,new(0,.035f+i*.037f,0),new(.494f,.006f,.382f),
                    i%2==0?yard.Paintbox.Get(Pigment.Linen):yard.Paintbox.Get(Pigment.Orchard),PrimitiveType.Cylinder);
                band.gameObject.SetActive(false);
            }
            for(int i=0;i<18;i++){
                float a=i*2*Mathf.PI/18;
                var foot=new Vector3(.229f*Mathf.Cos(a),.023f,.177f*Mathf.Sin(a));
                var lip=new Vector3(.239f*Mathf.Cos(a+.045f),.225f,.185f*Mathf.Sin(a+.045f));
                var reed=Part("Willow rib",Basket,(foot+lip)*.5f,new(.012f,(lip-foot).magnitude,.012f),plank);
                reed.localRotation=Quaternion.FromToRotation(Vector3.up,lip-foot);
            }
            for(int side=-1;side<=1;side+=2){
                Part("Handle tab",Basket,new(side*.235f,.212f,0),new(.013f,.057f,.046f),yard.Paintbox.Get(Pigment.Leather));
                Part("Handle rivet",Basket,new(side*.244f,.215f,0),Vector3.one*.021f,yard.Paintbox.TurnedBrass,PrimitiveType.Sphere);
            }
            for (int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/12, b=(i+1)*Mathf.PI/12;
                var from=new Vector3(.21f*Mathf.Cos(a),.22f+.22f*Mathf.Sin(a),0);
                var to=new Vector3(.21f*Mathf.Cos(b),.22f+.22f*Mathf.Sin(b),0);
                var handle=Part("Basket handle",Basket,(from+to)*.5f,new(.019f,(to-from).magnitude+.006f,.024f),timber);
                handle.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);
            }
            for(int i=0;i<2;i++)
            {
                var stem=Group("Grandpa's sample",root,new(1.34f+i*.08f,1.055f,8.70f));
                stem.localScale=Vector3.one*.85f;
                stem.localRotation=Quaternion.Euler(0,i*45,0);
                CopyStem(stem,sample);
                if(i==1) LessonStem=stem;
                else {
                    PracticeStem=stem;
                    var hit=stem.gameObject.AddComponent<SphereCollider>();
                    hit.center=Vector3.up*.20f;hit.radius=.21f;hit.isTrigger=true;
                }
            }
        }

        static void CopyStem(Transform stem,Transform sample)
        {
            stem.gameObject.AddComponent<MeshFilter>().sharedMesh=sample.GetComponent<MeshFilter>().sharedMesh;
            stem.gameObject.AddComponent<MeshRenderer>().sharedMaterial=sample.GetComponent<MeshRenderer>().sharedMaterial;
        }

        void NewHome(Texture2D signed)
        {
            var room=Group("Sister's first home",root,Flat);
            Apartment=room.gameObject;
            Part("Kitchen floor",room,new(0,-.06f,0),new(11,.12f,9),plank);
            Part("Plaster wall",room,new(0,1.6f,1.44f),new(9,3.2f,.12f),yard.Paintbox.Get(Pigment.Plaster));
            Part("Skirting",room,new(0,.10f,1.35f),new(9,.17f,.08f),plank);
            Part("Fridge",room,new(.38f,1.08f,.77f),new(1.84f,2.16f,.96f),metal);
            Part("Fridge door",room,new(.38f,1.09f,.235f),new(1.82f,2.12f,.15f),ivory);
            Part("Handle",room,new(-.38f,1.15f,.08f),new(.05f,.58f,.09f),ink);
            FridgeCard=CardFace(room,new(.45f,1.43f,.145f),signed);
            FridgeCard.localRotation=Quaternion.Euler(0,0,-3);
            FridgeClover=CloverOnCard(FridgeCard);
            Part("Red magnet",FridgeCard,new(-.03f,.32f,-.032f),new(.095f,.095f,.035f),clay,PrimitiveType.Sphere);
            for(int i=0;i<3;i++)
            {
                var box=Group("Moving box",room,new(-1.28f-i%2*.96f,i==2?.70f:0,.48f-i%2*.45f));
                box.localRotation=Quaternion.Euler(0,6-i*7,0);
                Part("Cardboard",box,new(0,.35f,0),new(.88f,.70f,.68f),plank);
                Part("Packing tape",box,new(0,.704f,0),new(.12f,.012f,.67f),ivory);
                Lettering(box,i==1?"BOOKS":"KITCHEN",new(0,.38f,-.345f),.044f,Color.black);
            }
            for(int i=0;i<2;i++)
            {
                var mug=Group("Unpacked mug",room,new(-.68f-i*.32f,0,-.67f+i*.11f));
                Part("Cup",mug,new(0,.13f,0),new(.20f,.13f,.20f),i==0?ivory:clay,PrimitiveType.Cylinder);
                Part("Coffee",mug,new(0,.263f,0),new(.16f,.005f,.16f),ink,PrimitiveType.Cylinder);
                Part("Cup handle",mug,new(.11f,.15f,0),new(.09f,.11f,.055f),i==0?ivory:clay);
            }
            Apartment.SetActive(false);
        }
    }
}
