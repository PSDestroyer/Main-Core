using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    public enum FarmStation { None, Brush, Mower, Tractor, Pump, Can, Rack, MountedCan }

    public sealed class MachineYard
    {
        readonly Material body,trim,rubber,steel,paint;
        readonly Transform root;
        readonly Dictionary<Transform,FarmStation> offers=new();
        readonly Transform[] rigs=new Transform[6], cutters=new Transform[6];
        readonly List<Transform> tractorWheels=new();
        Vector3 lastRigPosition;
        readonly Transform trailerGate, fuelNeedle;
        readonly Transform cartCan, carriedBrush, spool, trailerPile;
        public readonly Vector3 Bay=new(8.7f,0,14.5f);
        public Transform Rig(FieldTool t)=>rigs[(int)t];
        public MachineYard(Farmyard yard,Transform eyes)
        {
            root=yard.transform;
            body=yard.Paintbox.Get(Pigment.Tile);trim=yard.Paintbox.Get(Pigment.Linen);
            rubber=yard.Paintbox.Get(Pigment.Ink);steel=yard.Paintbox.Get(Pigment.Iron);paint=yard.Paintbox.Get(Pigment.Shutter);
            var brush=Group("Brush cutter display",new(-8.5f,0,13.8f));rigs[3]=brush;offers.Add(brush,FarmStation.Brush);
            Box(brush,"Tool stand",new(0,.5f,0),new(1.65f,1,.62f),rubber);
            var display=BuildBrush(brush,out _);display.localPosition=new(0,1.02f,0);display.localRotation=Quaternion.Euler(0,72,0);
            Label(brush,"BRUSH CUTTER",new(0,.65f,-.33f),.059f);
            carriedBrush=BuildBrush(eyes,out spool);carriedBrush.gameObject.SetActive(false);
            var mower=Group("Sickle-bar mower",new(-4.5f,0,15.5f));rigs[4]=mower;offers.Add(mower,FarmStation.Mower);
            Box(mower,"Engine block",new(0,.64f,0),new(.86f,.59f,.90f),body);
            Box(mower,"Fuel tank",new(0,1,0),new(.65f,.14f,.56f),trim);
            for(int side=-1;side<=1;side+=2){
                Wheel(mower,side*.54f,.35f,0,.70f);Beam(mower,new(side*.27f,.73f,-.23f),new(side*.37f,1.15f,-.99f),.065f,steel);}
            Beam(mower,new(-.39f,1.15f,-.99f),new(.39f,1.15f,-.99f),.08f,rubber);
            cutters[4]=Bar(mower,1.25f,1.0f);Label(root,"SICKLE-BAR MOWER",new(-4.5f,1.52f,16),.077f);
            var tractor=Group("Tractor and silage trailer",new(.8f,0,20.5f));rigs[5]=tractor;offers.Add(tractor,FarmStation.Tractor);
            Box(tractor,"Chassis",new(0,.55f,.12f),new(1.05f,.33f,2.47f),rubber);
            Box(tractor,"Bonnet",new(0,1,.78f),new(1.06f,.70f,1.45f),body);
            Box(tractor,"Seat",new(0,.91f,-.52f),new(.75f,.21f,.61f),rubber);
            Box(tractor,"Seat back",new(0,1.17f,-.80f),new(.75f,.55f,.14f),rubber);
            Box(tractor,"Exhaust",new(.43f,1.59f,1.02f),new(.1f,.82f,.1f),steel);
            for(int s=-1;s<=1;s+=2){
                tractorWheels.Add(Wheel(tractor,s*.73f,.57f,-.58f,1.14f));
                tractorWheels.Add(Wheel(tractor,s*.64f,.38f,.91f,.76f));
                Box(tractor,"Headlight",new(s*.35f,1.18f,1.53f),new(.22f,.16f,.05f),trim);}
            var steering=Group("Steering wheel",new(-.17f,1.48f,.50f),tractor);
            steering.localRotation=Quaternion.Euler(35,0,0);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
                var edge=new Vector3(Mathf.Cos(a)*.19f,Mathf.Sin(a)*.19f,0);
                Beam(steering,edge,new Vector3(Mathf.Cos(b)*.19f,Mathf.Sin(b)*.19f,0),.027f,rubber);
                if(i%4==0)Beam(steering,Vector3.zero,edge,.025f,steel);}
            var dial=Group("Fuel gauge",new(.15f,1.45f,.75f),tractor);
            dial.localRotation=Quaternion.Euler(32,0,0);
            Box(dial,"Gauge face",Vector3.zero,new(.25f,.22f,.035f),trim,PrimitiveType.Sphere);
            for(int i=0;i<7;i++){
                float a=(25+i*21.5f)*Mathf.Deg2Rad;
                var edge=new Vector3(Mathf.Cos(a)*.092f,Mathf.Sin(a)*.080f,-.020f);
                Box(dial,"Gauge tick",edge,new(.009f,.012f,.006f),rubber);}
            fuelNeedle=Group("Fuel needle",new(0,-.025f,-.023f),dial);
            Box(fuelNeedle,"Needle",new(0,.045f,0),new(.009f,.09f,.008f),body);
            cutters[5]=Bar(tractor,2.35f,1.83f);
            Beam(tractor,new(0,.52f,-1.1f),new(0,.50f,-2.1f),.12f,steel);
            Box(tractor,"Trailer bed",new(0,.65f,-3.05f),new(1.68f,.15f,2.31f),steel);
            for(int s=-1;s<=1;s+=2){Box(tractor,"Sideboard",new(s*.82f,1.02f,-3.05f),new(.09f,.69f,2.32f),paint);
                var board=Box(tractor,"Endboard",new(0,1.02f,-3.05f+s*1.13f),new(1.67f,.69f,.09f),paint);
                if(s<0){trailerGate=Group("Trailer gate",new(0,.68f,-4.18f),tractor);board.SetParent(trailerGate,true);}
                tractorWheels.Add(Wheel(tractor,s*.9f,.38f,-3.23f,.76f));}
            trailerPile=Box(tractor,"Trailer clover",new(0,.79f,-3.05f),new(1.55f,.1f,2.1f),trim);
            trailerPile.gameObject.SetActive(false);
            var pump=Group("Petrol pump",new(6.2f,0,12.6f));offers.Add(pump,FarmStation.Pump);
            Box(pump,"Concrete base",new(0,.1f,0),new(1.1f,.20f,.87f),steel);
            Box(pump,"Pedestal",new(0,.76f,0),new(.76f,1.20f,.55f),body);
            Box(pump,"Meter",new(0,1.50f,0),new(.9f,.57f,.60f),trim);
            Label(pump,"PETROL",new(0,1.55f,-.31f),.085f);
            Beam(pump,new(.39f,1.1f,0),new(.56f,.40f,0),.045f,rubber);
            Beam(pump,new(.56f,.4f,0),new(.63f,1.17f,0),.045f,rubber);
            var can=Group("Fuel can for sale",new(4.4f,0,12.8f));offers.Add(can,FarmStation.Can);
            Box(can,"Shelf",new(0,.37f,0),new(.9f,.74f,.7f),steel);Can(can,new(0,.75f,0));
            var rack=Group("Can carrier for sale",new(3.15f,0,12.8f));offers.Add(rack,FarmStation.Rack);
            Box(rack,"Shelf",new(0,.36f,0),new(.94f,.72f,.69f),steel);
            Rack(rack,new(0,.76f,0));Label(rack,"CAN RACK",new(0,.46f,-.36f),.057f);
            cartCan=Group("Cart can rack",new(.52f,.55f,-.39f),yard.Cart.transform);
            Rack(cartCan,Vector3.zero);Can(cartCan,Vector3.up*.06f);offers.Add(cartCan,FarmStation.MountedCan);
            cartCan.gameObject.SetActive(false);
            var bay=Group("Delivery bay",Bay);
            for(int s=-1;s<=1;s+=2)Box(bay,"Bay stripe",new(s*1.70f,.012f,0),new(.12f,.015f,5.9f),trim);
            Label(bay,"CLOVER DELIVERY",new(0,1.72f,3),.09f);
        }
        Transform Group(string name,Vector3 pos,Transform parent=null){
            var t=new GameObject(name).transform;t.SetParent(parent?parent:root,false);t.localPosition=pos;return t;}
        Transform Box(Transform p,string name,Vector3 pos,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Cube){
            var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=mat;o.GetComponent<Collider>().isTrigger=true;return o.transform;}
        void Beam(Transform p,Vector3 a,Vector3 b,float width,Material mat){
            var t=Box(p,"Rail",(a+b)*.5f,new(width,(b-a).magnitude,width),mat);t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);}
        Transform Wheel(Transform p,float x,float y,float z,float size){
            var t=Box(p,"Wheel",new(x,y,z),new(size,.12f,size),rubber,PrimitiveType.Cylinder);
            t.localRotation=Quaternion.Euler(0,0,90);
            Box(p,"Hub",new(x+Mathf.Sign(x)*.13f,y,z),Vector3.one*.22f,steel,PrimitiveType.Sphere);return t;}
        Transform Bar(Transform p,float width,float z){
            var bar=Group("Cutter bar",new(0,.16f,z),p);
            Box(bar,"Cutter rail",Vector3.zero,new(width*2,.12f,.20f),steel);
            for(float x=-width;x<width;x+=.22f)Box(bar,"Knife",new(x,0,.15f),new(.11f,.05f,.26f),trim);
            return bar;}
        Transform BuildBrush(Transform p,out Transform disc){
            var m=Group("Brush cutter",Vector3.zero,p);Beam(m,new(0,.30f,-.46f),new(0,0,.75f),.054f,steel);
            Box(m,"Motor",new(0,.32f,-.44f),new(.25f,.24f,.34f),body);Beam(m,new(-.24f,.30f,-.11f),new(.25f,.30f,-.11f),.045f,rubber);
            disc=Box(m,"Spool",new(0,.03f,.74f),new(.41f,.035f,.41f),rubber,PrimitiveType.Cylinder);
            Box(m,"Guard",new(0,.07f,.59f),new(.45f,.07f,.20f),paint);return m;}
        void Rack(Transform p,Vector3 pos){
            Box(p,"Rack floor",pos,new(.41f,.07f,.32f),rubber);
            for(int i=-1;i<=1;i+=2)Box(p,"Rack side",pos+new Vector3(i*.19f,.14f,0),new(.035f,.29f,.32f),steel);}
        void Can(Transform p,Vector3 pos){
            var can=Group("Petrol can",pos,p);
            Box(can,"Can body",new(0,.21f,0),new(.34f,.41f,.25f),body);
            Beam(can,new(-.1f,.48f,0),new(.10f,.48f,0),.06f,rubber);Box(can,"Cap",new(.11f,.43f,.04f),new(.077f,.07f,.077f),trim);}
        void Label(Transform p,string text,Vector3 pos,float size){
            var t=Group(text,pos,p);var label=t.gameObject.AddComponent<TextMesh>();label.text=text;label.fontSize=48;label.characterSize=size*.43f;label.anchor=TextAnchor.MiddleCenter;label.color=Color.white;}
        public FarmStation Hit(Transform hit){
            while(hit && hit!=root){if(offers.TryGetValue(hit,out var station))return station;hit=hit.parent;}return FarmStation.None;}
        public void Mount(FieldTool t,bool mounted){
            foreach(var c in Rig(t).GetComponentsInChildren<Collider>())c.enabled=!mounted && !c.transform.IsChildOf(cutters[(int)t]);
            lastRigPosition=Rig(t).position;
        }
        public void ShowRack(bool owned,bool canOnRack){
            cartCan.gameObject.SetActive(owned);cartCan.Find("Petrol can").gameObject.SetActive(canOnRack);}
        public void Present(FieldTool tool,Transform player,bool active,bool cutting,float sweep,HarvestLedger ledger,float unloading,bool brake){
            carriedBrush.gameObject.SetActive(tool==FieldTool.Brush && active);
            if(carriedBrush.gameObject.activeSelf){
                carriedBrush.localPosition=new(.25f,-.30f,.48f);carriedBrush.localRotation=Quaternion.Euler(16,sweep*28-10,-9);
                spool.Rotate(0,cutting?1000*Time.deltaTime:0,0);}
            if(tool==FieldTool.Mower||tool==FieldTool.Tractor){
                var rig=Rig(tool);rig.SetPositionAndRotation(player.position,player.rotation);
                float size=(tool==FieldTool.Tractor?1.1f:.84f)+ledger.ToolLevel*.16f;
                cutters[(int)tool].localScale=new(size,1,1);
                cutters[(int)tool].localRotation=Quaternion.Euler(brake?-28:0,cutting?Mathf.Sin(Time.time*80)*2:0,0);
                if(tool==FieldTool.Tractor){
                    fuelNeedle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(65,-65,ledger.Fuel(tool)/HarvestLedger.Tank(tool)));
                    float travel=Vector3.Dot(player.position-lastRigPosition,player.forward);
                    foreach(var wheel in tractorWheels)wheel.Rotate(Vector3.up,travel*110,Space.Self);
                    lastRigPosition=player.position;trailerGate.localRotation=Quaternion.Euler(-95*Mathf.Sin(unloading*Mathf.PI),0,0);
                    int load=ledger.Cargo(tool);trailerPile.gameObject.SetActive(load>0);
                    float h=.57f*load/ledger.CargoMax(tool)*(1-unloading);trailerPile.localScale=new(1.54f,h+.03f,2.08f);
                    trailerPile.localPosition=new(0,.73f+h*.5f,-3.05f);
                }
            }
        }
        public void DisableHeldColliders(){foreach(var c in carriedBrush.GetComponentsInChildren<Collider>(true))c.enabled=false;}
    }
}
