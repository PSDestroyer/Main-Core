using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    [System.Serializable]
    internal sealed partial class LoreProps
    {
        LoreProps(){}

        [SerializeField] internal Transform Root;
        [SerializeField] Farmyard yard;
        [SerializeField] Camera eyes;
        [SerializeField] SceneLookup<Collider,LoreSite> hits=new();
        [SerializeField] SceneLookup<LoreSite,Transform> sites=new();
        [SerializeField] Transform lens,coinHand,coin,coinFace,dewLight,copperHead,reflection,moon,guests,saucer,present,tracks,keeper,market;
        [SerializeField] Transform[] rubble=new Transform[3];
        [SerializeField] Vector3[] fallen=new Vector3[3];
        [SerializeField] Vector3 bowlHome;
        [SerializeField] Light sun;
        [SerializeField] Color dayFog,dayAmbient;
        [SerializeField] float sunlight;
        [SerializeField] BoxCollider guestHit,wallHit;
        internal static readonly Vector3 Hollow=new(-57,0,62);
        internal static readonly Vector3 WallSite=new(39,0,53);
        internal static readonly Vector3 RacerSite=new(37.7f,0,58);
        internal LoreProps(Farmyard farm,Camera camera)
        {
            yard=farm;eyes=camera;Root=Group(farm.transform,"Folded valley",Vector3.zero);
            sun=RenderSettings.sun;
            if(!sun)foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(light.type==LightType.Directional){sun=light;break;}
            daylightColour=sun?sun.color:Color.white;
            sunlight=sun?sun.intensity:1;dayFog=RenderSettings.fogColor;dayAmbient=RenderSettings.ambientSkyColor;
            bowlHome=farm.Dish.position;
            var dew=Target(LoreSite.Dew,"Hedge dew clover",new(-4.2f,.02f,-6.73f),new(.58f,.55f,.58f));
            Stem(dew,false,Pigment.Leaf);dewLight=Group(dew,"Morning droplets",Vector3.zero);
            for(int i=0;i<7;i++){
                var dir=Quaternion.Euler(0,120*(i%3)+9*(i/3),0)*Vector3.forward;
                Ball(dewLight,"Bead of dew",new Vector3(.018f,.245f+.018f*(i%2),.018f)+dir*(.12f+.025f*(i/3)),Vector3.one*.032f,Pigment.Linen);
            }
            var copper=Target(LoreSite.Copper,"Mill copper clover",new(27.4f,.07f,51.7f),new(.6f,.7f,.6f));
            copperHead=Group(copper,"Wind-turned crown",Vector3.zero);
            Stem(copperHead,false,Pigment.Orchard);
            for(int i=0;i<3;i++){
                var arm=Group(copperHead,"Hidden copper underside",new(.018f,.175f,.018f));
                arm.localRotation=Quaternion.Euler(-12,i*120,0);
                Ball(arm,"Copper underside",new(0,.006f,.115f),new(.15f,.012f,.18f),Pigment.Brass);
            }
            float brook=MeadowPainting.BrookZ(46);
            reflection=Target(LoreSite.Reflection,"Moon in the brook",new(46,.045f,brook-.38f),new(.85f,.16f,.85f));
            for(int i=0;i<3;i++){
                var r=Group(reflection,"Reflection",Vector3.zero);r.localRotation=Quaternion.Euler(0,i*120,0);
                Ball(r,"Silver blade",new(0,0,.13f),new(.16f,.009f,.23f),Pigment.Linen);
            }
            for(int i=0;i<4;i++)Ball(reflection,"Bankward ripple",new(.20f+i*.18f,0,-i*.16f),new(.16f+i*.04f,.012f,.034f),Pigment.Glass);
            moon=Target(LoreSite.Moon,"Clover beneath the bank",new(47,.04f,brook-1.36f),new(.58f,.5f,.56f));
            Stem(moon,false,Pigment.Linen);
            Ball(Root,"Overhanging brook stone",moon.position+new Vector3(.22f,.24f,.15f),new(.65f,.21f,.45f),Pigment.Iron);
            var guestsSite=Target(LoreSite.Guests,"The guests' place",bowlHome+new Vector3(2.28f,.025f,-.49f),new(.92f,.65f,.8f));
            guestHit=guestsSite.GetComponent<BoxCollider>();
            guests=Group(guestsSite,"Little People at supper",Vector3.zero);
            Folk(guests,new(-.24f,0,.02f),.32f,Pigment.Tile);Folk(guests,new(.22f,0,.11f),.26f,Pigment.Serge);
            saucer=Part(guestsSite,"A saucer of their own",new(0,.04f,0),new(.38f,.047f,.3f),Pigment.Enamel,PrimitiveType.Cylinder);
            present=Group(guestsSite,"A morning thank-you",new(-.06f,.10f,-.025f));
            Stem(present,false,Pigment.Leaf);Mint(present,new(.15f,.014f,-.06f),.13f);
            RestBench(Root,new(40.3f,0,-33.5f));RestBench(Root,new(31.8f,0,51.4f));
            tracks=Group(Root,"The crooked trail",new(16.8f,.025f,-10.15f));
            var piskie=Target(LoreSite.Piskie,"Piskie at the last footprint",tracks.position+Vector3.left*4.5f,new(.62f,.73f,.6f));
            Folk(piskie,Vector3.zero,.49f,Pigment.Shutter);
            Ball(piskie,"A brass lantern",new(.16f,.18f,-.07f),new(.085f,.13f,.085f),Pigment.Brass);
            var wall=Target(LoreSite.Wall,"The fallen wall",WallSite,new(2.4f,1.35f,.85f));
            wallHit=wall.GetComponent<BoxCollider>();
            keeper=Group(wall,"The wall spriggan",new(.83f,.18f,-.1f));Folk(keeper,Vector3.zero,.8f,Pigment.Orchard);
            for(int s=-1;s<=1;s+=2){
                Part(keeper,"Crooked twig antler",new(s*.14f,.78f,0),new(.039f,.30f,.031f),Pigment.Timber).localEulerAngles=new(10,0,-s*22);
                Part(keeper,"Twig fork",new(s*.19f,.82f,.01f),new(.023f,.15f,.026f),Pigment.Timber).localEulerAngles=new(8,0,-s*51);
                Ball(guests,"Spoon",new(s*.13f,.055f,-.08f),new(.043f,.015f,.066f),Pigment.Brass);
            }
            for(int i=0;i<5;i++)Ball(wall,"Mossy foundation",new(-1.25f+i*.55f,.23f,.2f),new(.64f,.47f,.57f),Pigment.Paving);
            for(int i=0;i<3;i++){
                fallen[i]=new(-1+i*.66f,.16f,-.51f-.14f*(i%2));
                rubble[i]=Ball(wall,"Tumbled limestone",fallen[i],new(.60f,.36f,.46f),Pigment.Plaster);
            }
            var crack=Target(LoreSite.Crack,"Leaf in the crack",WallSite+new Vector3(-.63f,.52f,-.30f),new(.43f,.46f,.39f));
            Stem(crack,false,Pigment.Brass);
            market=Group(Root,"Matchbox fair",new(29.5f,0,53.05f));BuildFair();market.localScale=Vector3.one*.60f;
            BuildWorkshop();BuildHollow();
            lens=Group(eyes.transform,"Grandpa's pressed sight clover",new(.09f,-.06f,.32f));
            var mount=Group(lens,"Pressed leaves",Vector3.zero);mount.localEulerAngles=new(74,0,0);
            Stem(mount,true,Pigment.Lucky);mount.localScale=Vector3.one*.35f;
            Part(lens,"Pinched stem",new(-.011f,-.043f,.044f),new(.012f,.12f,.009f),Pigment.Ochre);
            Ball(lens,"Thumb",new(.009f,-.084f,.04f),new(.043f,.07f,.043f),Pigment.Skin);
            coinHand=Group(eyes.transform,"Coin balanced on one finger",new(.11f,-.082f,.32f));
            Ball(coinHand,"Forefinger",new(0,-.022f,0),new(.035f,.083f,.041f),Pigment.Skin);
            coin=Group(coinHand,"Spinning shilling",new(0,.024f,0));coinFace=Mint(coin,Vector3.zero,.085f);
            HideHands();
        }
        [SerializeField] Color daylightColour;
        internal static Transform Group(Transform parent,string name,Vector3 at)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=at;return t;
        }
        internal Transform Part(Transform parent,string name,Vector3 at,Vector3 size,Pigment pigment,PrimitiveType shape=PrimitiveType.Cube)
        {
            var obj=GameObject.CreatePrimitive(shape);obj.name=name;var t=obj.transform;t.SetParent(parent,false);t.localPosition=at;t.localScale=size;
            obj.GetComponent<Collider>().enabled=false;obj.GetComponent<Renderer>().sharedMaterial=yard.Paintbox.Get(pigment);return t;
        }
        Transform Ball(Transform parent,string name,Vector3 at,Vector3 size,Pigment paint)=>Part(parent,name,at,size,paint,PrimitiveType.Sphere);
        internal void Label(Transform parent,string text,Vector3 at,float height)
        {
            var t=Group(parent,text,at);var m=t.gameObject.AddComponent<TextMesh>();m.text=text;m.characterSize=height*.043f;m.fontSize=48;m.anchor=TextAnchor.MiddleCenter;m.color=new(.98f,.91f,.73f);
        }
        Transform Target(LoreSite kind,string name,Vector3 at,Vector3 size)
        {
            var root=Group(Root,name,at);Register(kind,root,size);return root;
        }
        void Register(LoreSite kind,Transform t,Vector3 size)
        {
            var hit=t.gameObject.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=size;hit.center=new(0,size.y*.45f,0);
            hits.Add(hit,kind);sites.TryAdd(kind,t);
        }
        internal Vector3 Place(LoreSite kind)=>sites[kind].position;
        internal LoreSite Hit(Collider hit)=>hit && hits.TryGetValue(hit,out var site)?site:LoreSite.None;
        internal bool Visible(LoreSite site)=>site!=LoreSite.None && sites[site].gameObject.activeInHierarchy;
        static void Show(Transform t,bool value){if(t.gameObject.activeSelf!=value)t.gameObject.SetActive(value);}
        internal void DisplayGift(CloverField.Gift gift){
            Transform parent;
            Vector3 local;
            switch(gift){
                case CloverField.Gift.Red:parent=yard.transform;local=new(.67f,1.066f,8.77f);break;
                case CloverField.Gift.Blue:parent=bookCover;local=new(.13f,.022f,0);break;
                case CloverField.Gift.Silver:parent=sites[LoreSite.Guests];local=new(.11f,.07f,.02f);break;
                case CloverField.Gift.Violet:parent=sites[LoreSite.Piskie];local=new(.068f,.067f,-.039f);break;

                default:return;
            }
            var original=yard.Field.Plant(gift);
            var pressed=Group(parent,gift+" pressed keepsake",local);
            // Keep the pressed leaf at a consistent size even on the scaled signboard.
            pressed.SetParent(Root,true);pressed.localScale=new(.72f,.10f,.72f);
            pressed.gameObject.AddComponent<MeshFilter>().sharedMesh=original.GetComponent<MeshFilter>().sharedMesh;
            pressed.gameObject.AddComponent<MeshRenderer>().sharedMaterial=original.GetComponent<MeshRenderer>().sharedMaterial;
            pressed.SetParent(parent,true);
        }
        Transform inspection,inspectionGlove;
        Transform slidingDew;
        Vector3 beadStart;
        Variety inspected;
        float inspectionTime;
        internal void Inspect(Variety kind){
            if(inspection)Object.Destroy(inspection.gameObject);
            var source=kind==Variety.Dew?sites[LoreSite.Dew]:kind==Variety.Copper?copperHead:moon;
            inspection=Object.Instantiate(source,eyes.transform,false);
            inspection.name="Freshly picked "+kind;inspection.gameObject.SetActive(true);
            foreach(var hit in inspection.GetComponentsInChildren<Collider>())hit.enabled=false;
            inspection.localScale=Vector3.one*.55f;
            slidingDew=kind==Variety.Dew?inspection.Find("Morning droplets/Bead of dew"):null;
            if(slidingDew)beadStart=slidingDew.localPosition;
            inspectionGlove=yard.Tools.InspectionGlove(inspection);
            inspected=kind;inspectionTime=0;PoseInspection(0);
        }
        internal void PoseInspection(float dt){
            if(!inspection)return;
            inspectionTime+=dt;
            float t=Mathf.Clamp01(inspectionTime/.85f);
            inspection.localPosition=new(.09f,-.26f+Mathf.Sin(Mathf.PI*t)*.15f,.41f);
            inspection.localRotation=Quaternion.Euler(-22,inspected==Variety.Copper?154*t:12*t,-12);
            // The palm stays under the stem while the copper underside turns into view.
            inspectionGlove.rotation=eyes.transform.rotation*Quaternion.Euler(-28,-28,30);
            if(slidingDew)slidingDew.localPosition=beadStart+new Vector3(.14f*t,-.24f*t*t,0);
            if(t>=1){Object.Destroy(inspection.gameObject);inspection=null;}
        }
        internal void HideHands(){
            Show(lens,false);Show(coinHand,false);
            if(inspection){Show(inspection,false);Object.Destroy(inspection.gameObject);inspection=null;}
        }
        void Stem(Transform root,bool four,Pigment tone)
        {
            var t=Group(root,"Botanical specimen",Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=(four?yard.Field.Lucky:yard.Field.Sample).GetComponent<MeshFilter>().sharedMesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=yard.Paintbox.Get(tone);
        }
        Transform Mint(Transform parent,Vector3 at,float width)
        {
            var face=Group(parent,"Four-leaf relief",at);face.localScale=Vector3.one*width;
            Part(face,"Struck rim",Vector3.zero,new(1,.07f,1),Pigment.Brass,PrimitiveType.Cylinder);
            for(int i=0;i<4;i++){
                var baseLeaf=Group(face,"Embossed leaf",Vector3.zero);baseLeaf.localEulerAngles=new(0,i*90,0);
                Ball(baseLeaf,"Raised vein",new(0,.077f,.196f),new(.24f,.055f,.35f),i==0?Pigment.Linen:Pigment.Ochre);
            }
            return face;
        }
        void Folk(Transform parent,Vector3 at,float h,Pigment coat)
        {
            var figure=Group(parent,"Visitor",at);figure.localScale=Vector3.one*h;
            foreach(int s in new[]{-1,1})Ball(figure,"Boot",new(s*.15f,.09f,-.04f),new(.23f,.16f,.32f),Pigment.Leather);
            Ball(figure,"Coat",new(0,.34f,0),new(.55f,.52f,.38f),coat);
            Ball(figure,"Face",new(0,.65f,-.02f),new(.40f,.38f,.32f),Pigment.Skin);
            for(int s=-1;s<=1;s+=2)Ball(figure,"Eye",new(s*.075f,.68f,-.171f),Vector3.one*.036f,Pigment.Ink);
            Ball(figure,"Cap brim",new(0,.79f,-.04f),new(.51f,.10f,.43f),coat);
            Ball(figure,"Folded cap",new(.04f,.88f,0),new(.35f,.30f,.33f),coat).localEulerAngles=new(0,0,-24);
        }
        void RestBench(Transform parent,Vector3 at)
        {
            var seat=Group(parent,"Waiting bench",at);Register(LoreSite.Rest,seat,new(1.6f,1,.67f));
            Part(seat,"Seat",new(0,.48f,0),new(1.6f,.12f,.59f),Pigment.Timber);
            Part(seat,"Back rail",new(0,.84f,.24f),new(1.6f,.28f,.09f),Pigment.Shutter);
            Label(seat,"SIT A WHILE",new(0,.84f,.186f),.10f);
            for(int s=-1;s<=1;s+=2)Part(seat,"Foot",new(s*.55f,.22f,0),new(.12f,.44f,.37f),Pigment.Iron);
        }
        void BuildFair()
        {
            Part(market,"Matchbox drawer",new(0,.095f,0),new(1.25f,.19f,.57f),Pigment.Tile);
            Part(market,"Striped awning",new(0,.61f,0),new(1.44f,.05f,.67f),Pigment.Linen);
            for(int i=0;i<5;i++)Part(market,"Printed awning stripe",new(-.58f+i*.29f,.64f,0),new(.13f,.018f,.67f),Pigment.Tile);
            foreach(int s in new[]{-1,1})Part(market,"Matchstick",new(s*.62f,.37f,.22f),new(.033f,.52f,.033f),Pigment.Timber);
            Folk(market,new(0,.18f,.11f),.36f,Pigment.Serge);
            for(int i=0;i<2;i++){
                var slip=Group(market,i==0?"Piskie drawing":"Hollow postcard",new(i==0?-.39f:.39f,.19f,-.13f));
                Part(slip,"Printed card",new(0,.06f,0),new(.31f,.16f,.024f),Pigment.Shutter);
                Label(slip,i==0?"1":"3",new(0,.061f,-.015f),.09f);
                Register(i==0?LoreSite.Drawing:LoreSite.Postcard,slip,new(.43f,.4f,.4f));
            }
        }
        internal void Present(ValleyLore lore,float time,float spin,Vector3 origin)
        {
            float night=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.71f,Mathf.Repeat(time,240)/240f))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1,Mathf.Repeat(time,240)/240f)));
            if(sun){sun.intensity=Mathf.Lerp(sunlight,.51f,night);sun.color=Color.Lerp(daylightColour,new(.58f,.70f,1f),night);}
            RenderSettings.fogColor=Color.Lerp(dayFog,new(.29f,.34f,.48f),night);
            RenderSettings.ambientSkyColor=Color.Lerp(dayAmbient,new(.38f,.44f,.67f),night);
            if(RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Night"))RenderSettings.skybox.SetFloat("_Night",night);
            Show(sites[LoreSite.Dew],lore.Morning && lore.Growing(Variety.Dew));
            dewLight.localScale=Vector3.one*(1+.12f*Mathf.Sin(time*4));
            Show(sites[LoreSite.Copper],lore.Growing(Variety.Copper));
            copperHead.localEulerAngles=new(Mathf.Lerp(0,68,.5f+.5f*Mathf.Sin(time*1.8f)),0,8);
            Show(reflection,lore.Night && lore.Growing(Variety.Moon));
            reflection.localScale=Vector3.one*(1+.08f*Mathf.Sin(time*2.4f));
            Show(moon,lore.Night && lore.SawReflection && lore.Growing(Variety.Moon));
            bool visitors=lore.Night && lore.Lens && !lore.Bowled;
            Show(sites[LoreSite.Guests],visitors || lore.Bowled);
            Show(guests,visitors);Show(saucer,lore.Bowled);Show(present,lore.GiftReady);
            guestHit.enabled=visitors || lore.SupperTonight || lore.GiftReady || lore.Bowled && lore.Holding(CloverField.Gift.Silver);
            yard.Dish.position=bowlHome+Vector3.right*(lore.Night && !lore.Bowled?.48f:0);
            Show(tracks,lore.Lens);
            if(lore.Lens){
                var eye=eyes.transform.position;
                for(int i=0;i<tracks.childCount;i++){
                    var patch=tracks.GetChild(i);Show(patch,(patch.position-eye).sqrMagnitude<40f);
                }
            }
            Show(sites[LoreSite.Piskie],lore.Lens && lore.PiskieAwake || yard.Field.Delivered(CloverField.Gift.Violet) && !lore.ToyKept);
            Show(keeper,lore.Lens);
            wallHit.enabled=lore.Lens && (lore.Stones<3 || lore.Holding(CloverField.Gift.Ivory));
            for(int i=0;i<3;i++)rubble[i].localPosition=i<lore.Stones?new(-.89f+i*.60f,.53f,.15f):fallen[i];
            Show(sites[LoreSite.Crack],lore.CrackReady);
            Show(market,lore.MarketOpen);
            Show(lens,lore.Lens);
            Show(coinHand,spin>0);
            if(spin>0){
                var direction=Vector3.ProjectOnPlane(origin-eyes.transform.position,Vector3.up);
                float bearing=direction.sqrMagnitude>.0001f?Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg:0;
                coin.rotation=Quaternion.Euler(0,bearing+Mathf.Pow(Mathf.Clamp01((spin-1f)/2.5f),2)*1080,0);
                // Tip the disk toward the eye around the pointing leaf; its heading stays true.
                coin.Rotate(Vector3.forward,22,Space.Self);
                coinFace.localEulerAngles=Vector3.zero;
            }
            PresentWorkshop(lore.Job);
            if(magnet)PresentMemories(lore);
        }
    }
}
