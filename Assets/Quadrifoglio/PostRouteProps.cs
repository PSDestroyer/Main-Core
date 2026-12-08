using System.Collections.Generic;
using UnityEngine;
using Stop=Quadrifoglio.PostRoute.Stop;

namespace Quadrifoglio
{
    public sealed class PostRouteProps
    {
        public readonly Transform Root;
        internal SpeakingMouth AdaMouth {get;}
        readonly Material navy, linen, leather, brass, enamel, ink;
        readonly Dictionary<Collider,Stop> targets=new();
        readonly Farmyard host;
        readonly Transform[] pins=new Transform[5];
        readonly Transform sign,flag,brick,change,ears,kit;
        public PostRouteProps(Farmyard yard)
        {
            host=yard;
            Root=Group(yard.transform,"Ada's post route",Vector3.zero);
            navy=yard.Paintbox.Get(Pigment.Shutter);linen=yard.Paintbox.Get(Pigment.Linen);
            leather=yard.Paintbox.Get(Pigment.Timber);brass=yard.Paintbox.Get(Pigment.Ochre);
            enamel=yard.Paintbox.Get(Pigment.Tile);ink=yard.Paintbox.Get(Pigment.Ink);
            var ada=Group(Root,"Ada",new(9.4f,0,8.15f));
            foreach(int side in new[]{-1,1}){
                Part(ada,"Boot",new(side*.13f,.18f,-.01f),new(.19f,.36f,.25f),ink);
                Part(ada,"Sleeve",new(side*.28f,1,0),new(.21f,.46f,.26f),navy,PrimitiveType.Capsule);}
            Part(ada,"Postal coat",new(0,.88f,0),new(.56f,.60f,.39f),navy,PrimitiveType.Capsule);
            var head=Part(ada,"Head",new(0,1.68f,0),new(.39f,.46f,.39f),linen,PrimitiveType.Sphere);
            AdaMouth=SpeakingMouth.Attach(head,-.15f,ink,enamel);
            Part(ada,"Cap",new(0,1.89f,0),new(.48f,.075f,.46f),navy,PrimitiveType.Cylinder);
            Part(ada,"Visor",new(0,1.87f,-.18f),new(.37f,.035f,.23f),ink);
            Part(ada,"Cap badge",new(0,1.92f,-.215f),new(.08f,.07f,.02f),brass);
            foreach(int s in new[]{-1,1})Part(ada,"Eye",new(s*.073f,1.7f,-.177f),Vector3.one*.035f,ink,PrimitiveType.Sphere);
            var strap=Part(ada,"Satchel strap",new(0,1.1f,-.185f),new(.065f,.57f,.032f),leather);
            strap.localRotation=Quaternion.Euler(0,0,-30);
            Part(ada,"Mailbag",new(.25f,.81f,-.20f),new(.32f,.31f,.17f),leather);
            ears=Group(ada,"Stowaway ears",new(.25f,.99f,-.20f));
            foreach(int s in new[]{-1,1})Part(ears,"Ear",new(s*.055f,.04f,0),new(.06f,.20f,.065f),linen,PrimitiveType.Sphere);
            Target(ada,Stop.Ada,new(0,1.02f,0),new(.86f,2.05f,.65f));
            var desk=Group(Root,"Post desk",new(10.3f,0,8.2f));
            Bench(desk,1.05f,.85f);
            Letter(desk,new(-.1f,.89f,0));
            Label(desk,"FIELD POST",new(0,.67f,-.29f),.073f);
            kit=Group(desk,"Stamp thief",new(.24f,.92f,0));
            Part(kit,"Fur",new(0,.085f,0),new(.20f,.19f,.24f),linen,PrimitiveType.Sphere);
            foreach(int s in new[]{-1,1})Part(kit,"Ear",new(s*.045f,.21f,-.05f),new(.05f,.15f,.06f),linen,PrimitiveType.Sphere);
            kit.gameObject.SetActive(false);

            sign=Group(Root,"Mail fingerpost",new(17.0f,.18f,-9.1f));
            Part(sign,"Post",new(0,.61f,0),new(.12f,1.25f,.14f),leather);
            Part(sign,"Arrow",new(.08f,1.12f,0),new(.89f,.24f,.15f),navy);
            Label(sign,"MILL  >",new(.08f,1.12f,-.08f),.055f);
            sign.localRotation=Quaternion.Euler(0,0,72);
            Target(sign,Stop.Fingerpost,new(0,.67f,0),new(.65f,1.42f,.32f));

            var box=Group(Root,"Miller's mailbox",new(34.8f,0,55.3f));
            Part(box,"Post",new(0,.55f,0),new(.14f,1.10f,.15f),leather);
            Part(box,"Box",new(0,1.18f,0),new(.50f,.45f,.67f),enamel);
            Part(box,"Slot",new(0,1.25f,-.339f),new(.29f,.036f,.012f),ink);
            flag=Group(box,"Mail flag",new(.27f,1.17f,.10f));
            Part(flag,"Flagstaff",new(0,.18f,0),new(.033f,.37f,.033f),brass);
            Part(flag,"Flag",new(0,.32f,-.085f),new(.04f,.12f,.18f),enamel);
            flag.localRotation=Quaternion.Euler(-80,0,0);
            Target(box,Stop.Mailbox,new(0,.92f,0),new(.65f,.99f,.75f));

            var bench=Group(Root,"Orchard packing bench",new(72,0,56.6f));
            Bench(bench,1.8f,.8f);
            Part(bench,"Empty fruit crate",new(.46f,.99f,.04f),new(.55f,.32f,.40f),leather);
            brick=Part(bench,"Loose brick",new(-.46f,.11f,.05f),new(.38f,.18f,.23f),enamel);
            Target(brick,Stop.Cache,Vector3.zero,new(1.3f,1.35f,1.3f));
            change=Part(bench,"Coin purse",new(-.46f,.045f,.05f),new(.22f,.07f,.17f),leather,PrimitiveType.Sphere);

            MakePin(0,new(5.30f,0,7.35f));MakePin(1,new(22.45f,0,24.05f));
            MakePin(2,bench.position+new Vector3(-.62f,.82f,0),false);
            MakePin(3,new(25.1f,0,53.8f));MakePin(4,new(159.6f,0,56.05f));
        }
        static Transform Group(Transform parent,string label,Vector3 p){
            var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        static Transform Part(Transform parent,string label,Vector3 p,Vector3 size,Material material,PrimitiveType type=PrimitiveType.Cube){
            var obj=GameObject.CreatePrimitive(type);obj.name=label;
            obj.transform.SetParent(parent,false);obj.transform.localPosition=p;obj.transform.localScale=size;
            obj.GetComponent<Collider>().enabled=false;obj.GetComponent<Renderer>().sharedMaterial=material;return obj.transform;}
        static void Label(Transform parent,string value,Vector3 p,float size){
            var t=Group(parent,value,p);var text=t.gameObject.AddComponent<TextMesh>();text.text=value;
            text.characterSize=size*.44f;text.fontSize=48;text.anchor=TextAnchor.MiddleCenter;text.color=Color.white;}
        void Target(Transform root,Stop stop,Vector3 center,Vector3 size){
            var hit=root.gameObject.AddComponent<BoxCollider>();hit.center=center;hit.size=size;hit.isTrigger=true;targets.Add(hit,stop);}
        void Bench(Transform parent,float width,float height){
            Part(parent,"Boards",new(0,height-.04f,0),new(width,.09f,.55f),leather);
            foreach(int s in new[]{-1,1})Part(parent,"Trestle",new(s*(width/2-.12f),height*.48f,0),new(.11f,height*.95f,.45f),navy);}
        void Letter(Transform parent,Vector3 p){
            Part(parent,"Envelope",p,new(.31f,.021f,.20f),linen);
            Part(parent,"Stamp",p+new Vector3(.10f,.013f,.06f),new(.06f,.006f,.05f),enamel);}
        void MakePin(int i,Vector3 p,bool post=true){
            if(post){
                var stand=Group(Root,"Route marker",p);
                Part(stand,"Stake",new(0,.34f,0),new(.10f,.68f,.11f),leather);
                Part(stand,"Plaque",new(0,.68f,0),new(.36f,.34f,.08f),navy);
                p+=new Vector3(0,.70f,-.062f);
            }else p+=Vector3.up*.14f;
            var pin=Group(Root,PostRoute.PinNames[i]+" pin",p);pins[i]=pin;
            Part(pin,"Brass rim",Vector3.zero,new(.24f,.24f,.035f),brass,PrimitiveType.Sphere);
            Part(pin,"Enamel",new(0,0,-.018f),new(.21f,.21f,.025f),enamel,PrimitiveType.Sphere);
            Vector3 face=new(0,0,-.036f);
            if(i==3){
                for(int j=0;j<4;j++){
                    var r=Quaternion.Euler(0,0,j*90+23);
                    Part(pin,"Sail",face+r*(Vector3.up*.039f),new(.022f,.069f,.011f),linen).localRotation=r;}
            }else{
                Part(pin,"Emblem",face,new(.094f,.085f,.018f),linen,PrimitiveType.Sphere);
                if(i==0)foreach(int side in new[]{-1,1})
                    Part(pin,"Rabbit ear",face+new Vector3(side*.025f,.048f,0),new(.022f,.055f,.015f),linen,PrimitiveType.Sphere);
                if(i==1)foreach(int side in new[]{-1,1})
                    Part(pin,"Berry",face+new Vector3(side*.032f,.032f,0),new(.060f,.060f,.015f),linen,PrimitiveType.Sphere);
                if(i==2)Part(pin,"Apple leaf",face+new Vector3(.025f,.051f,0),new(.04f,.022f,.014f),linen);
                if(i==4)for(int j=0;j<8;j++){
                    var r=Quaternion.Euler(0,0,j*45);Part(pin,"Ray",face+r*(Vector3.up*.065f),new(.012f,.025f,.012f),linen).localRotation=r;}
            }
            Target(pin,(Stop)((int)Stop.Rabbit+i),Vector3.zero,new(.31f,.30f,.12f));
        }
        public Vector3 Position(Stop stop)
        {
            foreach(var target in targets)if(target.Value==stop)return target.Key.bounds.center;
            return Root.position;
        }
        public Stop Hit(Collider hit)=>hit && targets.TryGetValue(hit,out var stop)?stop:Stop.None;
        System.Collections.IEnumerator Animate(float duration,System.Action<float> pose)
        {
            float age=0;
            while(age<duration){
                pose(Mathf.SmoothStep(0,1,age/duration));
                yield return null;age+=Time.deltaTime;
            }
            pose(1);
        }
        public void FreeRabbit()
        {
            var from=ears.position-Vector3.up*.09f;var to=kit.position;
            ears.gameObject.SetActive(false);kit.gameObject.SetActive(true);
            host.StartCoroutine(Animate(.44f,t=>kit.position=Vector3.Lerp(from,to,t)+Vector3.up*(.42f*Mathf.Sin(t*Mathf.PI))));
        }
        public void RaiseSign()=>Straighten(sign);
        public void PostLetter()=>Straighten(flag);
        void Straighten(Transform prop)
        {
            var from=prop.localRotation;
            host.StartCoroutine(Animate(.36f,t=>prop.localRotation=Quaternion.Slerp(from,Quaternion.identity,t)));
        }
        public void TakePin(int i)
        {
            var pin=pins[i];var origin=pin.position;
            // Remove the pickup target as soon as the album owns the pin.
            foreach(var c in pin.GetComponents<Collider>())c.enabled=false;
            host.StartCoroutine(Animate(.36f,t=>{
                pin.position=origin+Vector3.up*(t*.24f);
                pin.localRotation=Quaternion.Euler(0,t*100,0);pin.localScale=Vector3.one*(1-t*t);
                if(t>=1)pin.gameObject.SetActive(false);
            }));
        }
        public void OpenCache()
        {
            var start=brick.localPosition;var purse=change.localPosition;
            host.StartCoroutine(Animate(.57f,t=>{
                brick.localPosition=start+Vector3.left*(.32f*Mathf.Min(1,2*t));brick.localRotation=Quaternion.Euler(0,t*22,0);
                change.localPosition=purse+Vector3.up*.14f*Mathf.Clamp01((t-.35f)/.65f);
                if(t>=1)change.gameObject.SetActive(false);
            }));
        }
    }
}
