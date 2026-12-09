using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    public enum FarmStation { None, Brush, Mower, Tractor, Pump, Can, Rack, MountedCan, Combine }

    [System.Serializable]
    public sealed partial class MachineYard
    {
        MachineYard(){}

        readonly Material body,trim,rubber,steel,paint,brass,hide;
        readonly PostcardPaint palette;
        WorkshopCastings Castings=>palette.Castings;
        [SerializeField] Transform root;
        [SerializeField] SceneLookup<Transform,FarmStation> offers=new();
        [SerializeField] Transform[] rigs=new Transform[6], cutters=new Transform[6];
        [SerializeField] List<Transform> tractorWheels=new(),mowerWheels=new();
        [SerializeField] Transform[] knives=new Transform[6];
        [SerializeField] Transform mowerFuel,brushFuel;
        [SerializeField] ParticleSystem mowerExhaust,brushExhaust;
        Vector3 lastRigPosition;
        [SerializeField] Transform trailerGate;
        [SerializeField] Transform cartCan, carriedBrush, spool, trailerPile;
        [SerializeField] Transform[] brushSleeves=new Transform[2];
        float brushLowering;
        [SerializeField] internal CombineHarvester combine;
        public Transform Rig(FieldTool t)=>t==FieldTool.Combine?combine.transform:rigs[(int)t];
        public MachineYard(Farmyard yard,Transform eyes)
        {
            root=yard.transform;
            palette=yard.Paintbox;body=palette.Get(Pigment.Enamel);brass=palette.Get(Pigment.Brass);hide=palette.Get(Pigment.Leather);trim=yard.Paintbox.Get(Pigment.Linen);
            rubber=yard.Paintbox.Get(Pigment.Ink);steel=yard.Paintbox.Get(Pigment.Iron);paint=yard.Paintbox.Get(Pigment.Tile);
            bonnetEnamel=palette.WorkshopEnamel;brightSteel=palette.PolishedSteel;
            castIron=palette.ForgedIron;antiqueBrass=palette.TurnedBrass;
            var brush=Group("Brush cutter display",Farmyard.Barn+new Vector3(.1f,0,5.25f));rigs[3]=brush;offers.Add(brush,FarmStation.Brush);
            Box(brush,"Tool stand",new(0,.5f,0),new(1.65f,1,.62f),rubber);
            var display=BuildBrush(brush,out _,out _);display.localPosition=new(0,1.02f,0);display.localRotation=Quaternion.Euler(0,72,0);
            foreach(float z in new[]{-.25f,.39f}){
                float height=Mathf.Lerp(.30f,.04f,(z+.46f)/1.14f)-.03f;
                var fork=new Vector3(0,height,z);
                Tube(display,"Display cradle",new[]{new Vector3(-.065f,-.02f,z),fork+Vector3.left*.065f,fork+Vector3.down*.018f,fork+Vector3.right*.065f,new Vector3(.065f,-.02f,z)},.012f,antiqueBrass);
            }
            Label(brush,"BRUSH CUTTER",new(0,.65f,-.33f),.059f);
            carriedBrush=BuildBrush(eyes,out spool,out brushFuel);
            FitBrushGloves(palette.Get(Pigment.Ochre),palette.Get(Pigment.Serge),hide);
            PoseBrush(eyes.parent,0);
            brushExhaust=ExhaustPlume(carriedBrush,new(.159f,.363f,-.52f),.26f);carriedBrush.gameObject.SetActive(false);
            var mower=Group("Sickle-bar mower",Farmyard.Barn+new Vector3(5.9f,0,-.8f));mower.rotation=Quaternion.Euler(0,216,0);rigs[4]=mower;offers.Add(mower,FarmStation.Mower);
            Casting(mower,"Pressed engine cover",new(0,.64f,0),new(.86f,.59f,.90f),bonnetEnamel,Castings.Bonnet);
            Casting(mower,"Fuel tank",new(0,.98f,0),new(.65f,.18f,.56f),palette.ImplementRed,Castings.Enamel);
            Box(mower,"Filler cap",new(.16f,1.08f,.10f),new(.10f,.027f,.10f),brass,PrimitiveType.Cylinder);
            for(int i=0;i<5;i++)Box(mower,"Cooling fin",new(0,.54f+i*.054f,.443f),new(.55f,.018f,.038f),rubber);
            for(int side=-1;side<=1;side+=2){
                mowerWheels.Add(Wheel(mower,side*.54f,.35f,0,.70f));Beam(mower,new(side*.27f,.73f,-.23f),new(side*.37f,1.15f,-.99f),.065f,steel);}
            Beam(mower,new(-.39f,1.15f,-.99f),new(.39f,1.15f,-.99f),.08f,rubber);
            Beam(mower,new(0,.43f,.24f),new(0,.16f,1f),.16f,body);
            Tube(mower,"Clutch bail",new Vector3[]{new(-.31f,1.12f,-.90f),new(-.28f,1.23f,-1.04f),new(.28f,1.23f,-1.04f),new(.31f,1.12f,-.90f)},.016f,brightSteel);
            Tube(mower,"Clutch cable",new Vector3[]{new(-.31f,1.13f,-.93f),new(-.38f,.96f,-.74f),new(-.32f,.60f,-.44f),new(-.27f,.42f,-.14f)},.009f,rubber);
            Casting(mower,"Muffler",new(.39f,.68f,.20f),new(.18f,.28f,.31f),castIron,Castings.Enamel);
            Tube(mower,"Muffler outlet",new Vector3[]{new(.42f,.74f,.25f),new(.48f,.79f,.26f),new(.51f,.86f,.26f)},.026f,brightSteel);
            Starter(mower,new(-.438f,.66f,.11f),.34f);
            for(int i=0;i<3;i++)Box(mower,"Silencer louvre",new(.483f,.63f+i*.044f,.20f),new(.011f,.015f,.20f),brightSteel);
            for(int side=-1;side<=1;side+=2){
                Tube(mower,"Tank retaining strap",new Vector3[]{new(side*.204f,.907f,-.27f),new(side*.204f,1.058f,-.254f),new(side*.204f,1.078f,-.224f),new(side*.204f,1.078f,.22f),new(side*.204f,1.05f,.25f),new(side*.204f,.908f,.27f)},.014f,brightSteel);
                Tube(mower,"Grip",new Vector3[]{new(side*.22f,1.15f,-.99f),new(side*.385f,1.15f,-.99f)},.051f,rubber);
            }
            palette.Plate(FarmPlate.Workshop,mower,new(0,.767f,.453f),.26f,.105f,180);
            mowerExhaust=ExhaustPlume(mower,new(.51f,.87f,.26f),.46f);
            mowerFuel=SightGlass(mower,new(0,.985f,-.288f),.115f);
            cutters[4]=Bar(mower,1.25f,1.0f,FieldTool.Mower);
            var tractor=Group("Tractor and silage trailer",Farmyard.Barn+new Vector3(0,0,-.8f));tractor.rotation=Quaternion.Euler(0,180,0);rigs[5]=tractor;offers.Add(tractor,FarmStation.Tractor);
            var print=palette.InstrumentPrint();
            Box(tractor,"Chassis",new(0,.55f,.12f),new(1.05f,.33f,2.47f),castIron);
            Casting(tractor,"Bonnet",new(0,1,.78f),new(1.06f,.74f,1.45f),bonnetEnamel,Castings.TractorBonnet);
            Casting(tractor,"Radiator shell",new(0,.99f,1.49f),new(.85f,.56f,.14f),brightSteel,Castings.Enamel);
            Casting(tractor,"Recessed radiator",new(0,1,1.562f),new(.69f,.43f,.038f),rubber,Castings.Enamel);
            for(int j=-4;j<=4;j++){
                float x=j*.072f,top=.192f-.025f*Mathf.Abs(j)/4;
                Tube(tractor,"Chromed grille bar",new Vector3[]{new(x,1-top,1.58f),new(x,.86f,1.593f),new(x,1.10f,1.599f),new(x,1+top,1.58f)},.012f,brightSteel);
            }
            for(int j=-3;j<=3;j++)Box(tractor,"Radiator core fin",new(0,1+j*.051f,1.584f),new(.65f,.009f,.010f),castIron);
            Box(tractor,"Radiator badge",new(0,1.072f,1.616f),new(.102f,.069f,.019f),antiqueBrass,PrimitiveType.Sphere);
            Box(tractor,"Bumper iron",new(0,.63f,1.53f),new(1.12f,.10f,.16f),brightSteel);
            Powertrain(tractor);DriverSeat(tractor);Dashboard(tractor,print);Exhaust(tractor);
            for(int s=-1;s<=1;s+=2){
                tractorWheels.Add(Wheel(tractor,s*.73f,.57f,-.58f,1.14f));
                var pivot=Group("Steering knuckle",new(s*.64f,.38f,.91f),tractor);kingpins[(s+1)/2]=pivot;
                tractorWheels.Add(Wheel(pivot,0,0,0,.76f));
                Casting(tractor,"Rolled mudguard",new(s*.72f,.58f,-.58f),new(.39f,1,1),bonnetEnamel,Castings.Fender);
                Box(tractor,"Running board",new(s*.61f,.52f,.03f),new(.34f,.06f,.53f),brightSteel);
                Box(tractor,"Bonnet pinstripe",new(s*.535f,1.04f,.63f),new(.012f,.026f,.91f),trim);
                palette.Plate(FarmPlate.Tractor,tractor,new(s*.535f,.922f,.63f),.62f,.18f,-s*90);
                Box(tractor,"Headlamp bowl",new(s*.46f,1.18f,1.48f),new(.23f,.23f,.23f),antiqueBrass,PrimitiveType.Sphere);
                Box(tractor,"Milk glass headlamp",new(s*.46f,1.18f,1.563f),new(.185f,.185f,.085f),trim,PrimitiveType.Sphere);}
            Casting(tractor,"Gearbox housing",new(0,.65f,-.37f),new(.49f,.42f,.88f),bonnetEnamel,Castings.Enamel);
            Casting(tractor,"Instrument cowl",new(0,1.22f,.23f),new(.89f,.30f,.35f),bonnetEnamel,Castings.Enamel);
            for(int s=-1;s<=1;s+=2){
                Beam(tractor,new(s*.32f,.49f,1.14f),new(s*.62f,.16f,1.82f),.092f,body);
                for(int j=0;j<4;j++){
                    float z=1.01f+.073f*j,x=s*(.532f-.0015f*j);
                    Box(tractor,"Pressed side vent",new(x,1.007f,z),new(.014f,.16f,.032f),rubber);
                    Box(tractor,"Rolled vent lip",new(x+s*.007f,1.012f,z-.017f),new(.014f,.18f,.013f),brightSteel);
                }
                Box(tractor,"Step tread",new(s*.70f,.40f,-.13f),new(.23f,.06f,.37f),rubber);
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<4;j++)Box(tractor,"Block cooling rib",new(side*.44f,.735f+j*.039f,.49f),new(.076f,.018f,.66f),castIron);
                for(int j=0;j<3;j++)Box(tractor,"Step traction rib",new(side*.70f,.435f,-.21f+j*.077f),new(.19f,.018f,.020f),brightSteel);
                var latch=new Vector3(side*.535f,.946f,.22f);
                Tube(tractor,"Bonnet clasp",new[]{latch,latch+Vector3.up*.085f},.012f,brightSteel);
            }
            cutters[5]=Bar(tractor,2.35f,1.83f,FieldTool.Tractor);
            trailerPivot=BuildTrailer(tractor,out trailerGate,out trailerPile);
            var pump=Group("Petrol pump",Farmyard.PumpIsland);offers.Add(pump,FarmStation.Pump);pump.localRotation=Quaternion.Euler(0,-90,0);
            Casting(pump,"Cast iron plinth",new(0,.12f,0),new(1.12f,.22f,.86f),rubber,Castings.Enamel);
            Casting(pump,"Pump skirt",new(0,.65f,0),new(.88f,1.04f,.62f),paint,Castings.Enamel);
            Casting(pump,"Polished waist",new(0,1.12f,0),new(.92f,.095f,.65f),brass,Castings.Enamel);
            Casting(pump,"Meter housing",new(0,1.56f,0),new(1.0f,.85f,.65f),trim,Castings.Enamel);
            Box(pump,"Globe neck",new(0,2.01f,0),new(.21f,.075f,.21f),brass,PrimitiveType.Cylinder);
            Box(pump,"Enamel globe",new(0,2.26f,0),new(.55f,.55f,.25f),paint,PrimitiveType.Sphere);
            register=new PetrolRegister(pump,print,rubber,antiqueBrass);
            for(int s=-1;s<=1;s+=2){
                palette.Plate(FarmPlate.Workshop,pump,new(0,2.26f,s*.129f),.36f,.19f,s<0?0:180);
                palette.Plate(FarmPlate.Petrol,pump,new(0,.69f,s*.312f),.61f,.30f,s<0?0:180);
            }
            Vector3[] hose={new(.43f,1.53f,0),new(.61f,1.39f,0),new(.72f,.80f,0),new(.72f,.42f,0),new(.64f,.31f,-.04f),new(.55f,.34f,-.07f),new(.51f,.58f,-.13f),new(.54f,1.09f,-.13f)};
            for(int i=1;i<hose.Length;i++)Beam(pump,hose[i-1],hose[i],.048f,rubber);
            Beam(pump,hose[hose.Length-1],new(.48f,1.27f,-.13f),.074f,brass);
            Beam(pump,new(.48f,1.27f,-.13f),new(.42f,1.31f,-.10f),.035f,steel);
            var can=Group("Fuel can for sale",Farmyard.Barn+new Vector3(3.1f,0,5.15f));offers.Add(can,FarmStation.Can);
            Box(can,"Shelf",new(0,.37f,0),new(.9f,.74f,.7f),steel);Can(can,new(0,.75f,0));
            var rack=Group("Can carrier for sale",Farmyard.Barn+new Vector3(4.9f,0,5.15f));offers.Add(rack,FarmStation.Rack);
            Box(rack,"Shelf",new(0,.36f,0),new(.94f,.72f,.69f),steel);
            Rack(rack,new(0,.76f,0));Label(rack,"CAN RACK",new(0,.46f,-.36f),.057f);
            cartCan=Group("Cart can rack",new(.52f,.55f,-.39f),yard.Cart.transform);
            Rack(cartCan,Vector3.zero);Can(cartCan,Vector3.up*.06f);offers.Add(cartCan,FarmStation.MountedCan);
            cartCan.gameObject.SetActive(false);

        }
        Transform Group(string name,Vector3 pos,Transform parent=null){
            var t=new GameObject(name).transform;t.SetParent(parent?parent:root,false);t.localPosition=pos;return t;}
        Transform Box(Transform p,string name,Vector3 pos,Vector3 size,Material mat,PrimitiveType type=PrimitiveType.Cube){
            var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=mat;o.GetComponent<Collider>().isTrigger=true;return o.transform;}
        void Beam(Transform p,Vector3 a,Vector3 b,float width,Material mat){
            var t=Box(p,"Rail",(a+b)*.5f,new(width,(b-a).magnitude,width),mat);t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);}
        Transform Wheel(Transform p,float x,float y,float z,float size){
            var t=Box(p,"Wheel",new(x,y,z),new(size,Mathf.Clamp(size*.19f,.095f,.22f),size),rubber,PrimitiveType.Cylinder);
            t.localRotation=Quaternion.Euler(0,0,90);
            t.GetComponent<MeshFilter>().sharedMesh=Castings.Wheel;
            t.GetComponent<MeshRenderer>().sharedMaterials=new[]{rubber,trim,brass};return t;}
        Transform Casting(Transform parent,string name,Vector3 at,Vector3 size,Material finish,Mesh die){
            var t=Box(parent,name,at,size,finish);t.GetComponent<MeshFilter>().sharedMesh=die;return t;
        }
        Transform Bar(Transform p,float width,float z,FieldTool tool){
            var bar=Group("Cutter bar",new(0,.16f,z),p);
            var knife=Group("Sliding knife",Vector3.zero,bar);knives[(int)tool]=knife;
            Box(bar,"Cutter rail",Vector3.zero,new(width*2,.12f,.20f),steel);
            for(float x=-width+.10f;x<width;x+=.215f){
                Casting(bar,"Pointed knife guard",new(x,.024f,.17f),new(.105f,.10f,.34f),castIron,Castings.Knife);
                Casting(knife,"Honed sickle section",new(x,.035f,.145f),new(.213f,.038f,.23f),brightSteel,Castings.Knife);
            }
            for(int s=-1;s<=1;s+=2)Casting(bar,"End shoe",new(s*width,.011f,.07f),new(.15f,.18f,.43f),palette.ImplementRed,Castings.Enamel);
            return bar;}
        Transform BuildBrush(Transform p,out Transform disc,out Transform fuel){
            var m=Group("Brush cutter",Vector3.zero,p);Tube(m,"Drive tube",new Vector3[]{new(0,.30f,-.46f),new(0,.042f,.68f),new(0,.022f,.75f)},.026f,brightSteel);
            Casting(m,"Motor",new(0,.32f,-.44f),new(.27f,.25f,.35f),bonnetEnamel,Castings.Enamel);
            for(int i=0;i<4;i++)Box(m,"Air intake",new(.135f,.31f,-.53f+.047f*i),new(.012f,.12f,.015f),rubber);
            Casting(m,"Primer tank",new(0,.23f,-.42f),new(.24f,.08f,.26f),trim,Castings.Enamel);
            Tube(m,"Throttle cable",new Vector3[]{new(.211f,.319f,-.133f),new(.18f,.23f,-.05f),new(.03f,.23f,-.15f),new(.08f,.29f,-.35f)},.008f,rubber);
            Box(m,"Throttle trigger",new(.211f,.302f,-.133f),new(.032f,.044f,.048f),antiqueBrass);
            Casting(m,"Gear case",new(0,.068f,.727f),new(.115f,.105f,.14f),castIron,Castings.Enamel);
            Starter(m,new(-.137f,.333f,-.45f),.16f);
            Tube(m,"Bicycle handle",new Vector3[]{new(-.28f,.33f,-.16f),new(-.15f,.316f,-.11f),new(-.04f,.254f,-.083f),new(.04f,.254f,-.083f),new(.15f,.316f,-.11f),new(.28f,.33f,-.16f)},.017f,brightSteel);
            for(int side=-1;side<=1;side+=2){
                Tube(m,"Rubber grip",new Vector3[]{new(side*.185f,.32f,-.122f),new(side*.28f,.33f,-.16f)},.025f,rubber);
                Tube(m,"Tank band",new Vector3[]{new(side*.09f,.24f,-.55f),new(side*.09f,.185f,-.535f),new(side*.09f,.182f,-.31f),new(side*.09f,.24f,-.292f)},.007f,brightSteel);
            }
            Box(m,"Tank cap",new(-.091f,.265f,-.54f),new(.053f,.012f,.053f),antiqueBrass,PrimitiveType.Cylinder);
            Casting(m,"Heat shield",new(.137f,.351f,-.50f),new(.042f,.093f,.13f),brightSteel,Castings.Enamel);
            fuel=SightGlass(m,new(.026f,.23f,-.554f),.054f);
            disc=Group("Spool",new(0,.013f,.74f),m);
            Box(disc,"Line head",Vector3.zero,new(.145f,.029f,.145f),castIron,PrimitiveType.Cylinder);
            for(int side=-1;side<=1;side+=2)
                Tube(disc,"Cutting line",new Vector3[]{new(side*.051f,0,0),new(side*.156f,0,-side*.024f),new(side*.224f,0,-side*.051f)},.006f,trim);
            BrushGuard(m);
            return m;
        }

        void Starter(Transform engine,Vector3 position,float diameter){
            var cover=Group("Recoil starter",position,engine);
            cover.localScale=Vector3.one*diameter;
            cover.localRotation=Quaternion.Euler(0,-90,0);
            var drum=Box(cover,"Drawn starter housing",Vector3.forward*.025f,new(1,.075f,1),castIron,PrimitiveType.Cylinder);
            drum.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI*.25f;
                Vector3 outward=new(Mathf.Cos(a),Mathf.Sin(a),0);
                var slot=Box(cover,"Cooling slot",outward*.33f+Vector3.forward*.102f,new(.19f,.052f,.010f),rubber);
                slot.localRotation=Quaternion.Euler(0,0,i*45+24);
            }
            Box(cover,"Starter badge",Vector3.forward*.11f,new(.23f,.23f,.042f),antiqueBrass,PrimitiveType.Sphere);
            Tube(cover,"Pull cord",new Vector3[]{new(.21f,.37f,.04f),new(.34f,.51f,.06f),new(.39f,.58f,.06f)},.021f,trim);
            Tube(cover,"Starter grip",new Vector3[]{new(.28f,.65f,.06f),new(.49f,.51f,.06f)},.047f,rubber);
        }

        void FitBrushGloves(Material glove,Material cloth,Material leather){
            for(int i=0;i<2;i++){
                int side=i*2-1;
                var hand=Group(i==0?"Left work glove":"Throttle work glove",new(side*.233f,.326f,-.14f),carriedBrush);
                hand.localRotation=Quaternion.Euler(0,side*21,0);
                void Pad(string name,Vector3 at,Vector3 size,Material material){
                    Box(hand,name,at,size,material,PrimitiveType.Sphere);
                }
                Pad("Palm",new(0,.025f,-.014f),new(.102f,.055f,.105f),glove);
                Pad("Knuckle patch",new(0,.047f,.003f),new(.083f,.021f,.058f),leather);
                for(int finger=0;finger<4;finger++){
                    float x=side*(finger-1.5f)*.023f;
                    Pad("Curled finger",new(x,.003f,.026f),new(.025f,.061f,.032f),glove);
                }
                Pad("Thumb",new(-side*.045f,-.005f,-.011f),new(.036f,.044f,.064f),glove);
                Pad("Cuff",new(0,.011f,-.067f),new(.104f,.078f,.077f),cloth);
                brushSleeves[i]=Box(hand,"Work sleeve",Vector3.zero,Vector3.one,cloth,PrimitiveType.Sphere);
                foreach(var collider in hand.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            }
        }

        void PoseBrush(Transform player,float sweep){
            // Place the spool first so looking up or down cannot lift the motor into the camera.
            Vector3 head=Vector3.Lerp(new(.17f,.64f,1.40f),PoweredHarvest.BrushCutOffset(sweep)+Vector3.up*.11f,brushLowering);
            Quaternion rotation=player.rotation*Quaternion.Euler(Mathf.Lerp(10,26,brushLowering),-22+24*sweep*brushLowering,0);
            carriedBrush.SetPositionAndRotation(player.TransformPoint(head)-rotation*spool.localPosition,rotation);
            for(int i=0;i<brushSleeves.Length;i++){
                var sleeve=brushSleeves[i];
                if(!sleeve)continue;
                var wrist=sleeve.parent.TransformPoint(new(0,.011f,-.071f));
                var elbow=player.TransformPoint(new((i*2-1)*.29f,.94f,-.13f));
                var forearm=wrist-elbow;
                sleeve.SetPositionAndRotation((elbow+wrist)*.5f,Quaternion.FromToRotation(Vector3.up,forearm));
                sleeve.localScale=new(.117f,forearm.magnitude+.05f,.115f);
            }
        }

        void BrushGuard(Transform tool){
            const int segments=16;
            var vertices=new Vector3[(segments+1)*4];
            var uv=new Vector2[vertices.Length];
            var faces=new List<int>();
            var rim=new Vector3[segments+1];
            for(int i=0;i<=segments;i++){
                float angle=Mathf.Lerp(-76,76,(float)i/segments)*Mathf.Deg2Rad;
                var radial=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle));
                var centre=new Vector3(0,0,.74f);
                int k=4*i;
                vertices[k]=centre+radial*.09f+Vector3.up*.087f;
                vertices[k+1]=centre+radial*.258f+Vector3.up*.068f;
                vertices[k+2]=centre+radial*.265f+Vector3.up*.028f;
                vertices[k+3]=centre+radial*.09f+Vector3.up*.074f;
                rim[i]=vertices[k+2];
                for(int j=0;j<4;j++){
                    uv[k+j]=new Vector2((float)i/segments,j*.33f);
                    if(i==segments)continue;
                    int next=k+(j+1)%4;
                    faces.AddRange(new[]{k+j,k+j+4,next,next,k+j+4,next+4});
                }
            }
            faces.AddRange(new[]{0,2,1,0,3,2,segments*4,segments*4+1,segments*4+2,segments*4,segments*4+2,segments*4+3});
            Fitting(tool,"Pressed crescent guard",vertices,null,uv,faces,palette.ImplementRed);
            Tube(tool,"Rolled guard lip",rim,.006f,brightSteel);
        }

        Transform SightGlass(Transform rig,Vector3 at,float height){
            var frame=Group("Fuel sight glass",at,rig);
            frame.localScale=Vector3.one*height;
            Box(frame,"Sight bezel",Vector3.zero,new(.38f,1.14f,.085f),antiqueBrass);
            Box(frame,"Sight window",new(0,0,-.05f),new(.24f,1,.04f),rubber);
            var level=Group("Fuel level",Vector3.down*.5f,frame);
            Box(level,"Amber float",new(0,.5f,-.08f),new(.18f,1,.02f),palette.Get(Pigment.Ochre));
            for(int n=-1;n<=1;n++)Box(frame,"Graduation",new(.12f,n*.36f,-.09f),new(.1f,.029f,.018f),trim);
            return level;
        }
        void Rack(Transform p,Vector3 pos){
            Box(p,"Rack floor",pos,new(.41f,.07f,.32f),rubber);
            for(int i=-1;i<=1;i+=2){
                Box(p,"Rack side",pos+new Vector3(i*.19f,.14f,0),new(.035f,.29f,.32f),castIron);
                Tube(p,"Carrier rim",new[]{pos+new Vector3(i*.19f,.10f,-.15f),pos+new Vector3(i*.19f,.30f,-.15f),pos+new Vector3(i*.19f,.30f,.15f),pos+new Vector3(i*.19f,.10f,.15f)},.014f,brightSteel);
            }
        }
        void Can(Transform p,Vector3 pos){
            var can=Group("Petrol can",pos,p);
            Casting(can,"Can body",new(0,.21f,0),new(.34f,.41f,.25f),palette.ImplementRed,Castings.Enamel);
            for(int s=-1;s<=1;s+=2)Beam(can,new(s*.115f,.09f,-.128f),new(-s*.115f,.30f,-.128f),.012f,brass);
            Tube(can,"Rolled carry handle",new Vector3[]{new(-.13f,.39f,0),new(-.12f,.48f,0),new(-.09f,.50f,0),new(.04f,.50f,0),new(.063f,.41f,0)},.024f,brightSteel);
            Box(can,"Filler neck",new(.127f,.424f,.04f),new(.083f,.018f,.083f),castIron,PrimitiveType.Cylinder);
            Box(can,"Brass cap",new(.127f,.448f,.04f),new(.093f,.012f,.093f),antiqueBrass,PrimitiveType.Cylinder);
        }
        void Label(Transform p,string text,Vector3 pos,float size){
            var t=Group(text,pos,p);var label=t.gameObject.AddComponent<TextMesh>();label.text=text;label.fontSize=48;label.characterSize=size*.43f;label.anchor=TextAnchor.MiddleCenter;label.color=Color.white;}
        public FarmStation Hit(Transform hit){
            while(hit && hit!=root){if(combine && hit==combine.transform)return FarmStation.Combine;if(offers.TryGetValue(hit,out var station))return station;hit=hit.parent;}return FarmStation.None;}
        public void Mount(FieldTool t,bool mounted){
            if(t==FieldTool.Combine){combine.SetMounted(mounted);lastRigPosition=combine.transform.position;return;}
            foreach(var c in Rig(t).GetComponentsInChildren<Collider>())c.enabled=!mounted && (!c.isTrigger || !c.transform.IsChildOf(cutters[(int)t]));
            lastRigPosition=Rig(t).position;
        }
        public void ShowRack(bool owned,bool canOnRack){
            cartCan.gameObject.SetActive(owned);cartCan.Find("Petrol can").gameObject.SetActive(canOnRack);}
        public void BeginDelivery()=>register.Begin();
        public void ShowDelivery(float litres,int cents)=>register.SetDelivery(litres,cents);
        public void Present(FieldTool tool,Transform player,bool active,bool cutting,float sweep,HarvestLedger ledger,float unloading,bool brake,float steer,bool running){
            register.Tick(Time.deltaTime);
            bool driving=tool==FieldTool.Tractor;
            bool rolling=driving || tool is FieldTool.Mower or FieldTool.Combine;
            float travel=rolling?Vector3.Dot(player.position-lastRigPosition,player.forward):0;
            AnimateDriver(driving && active?steer:0,driving && active && running,cutting,
                Mathf.Abs(travel)/Mathf.Max(Time.deltaTime,.001f),ledger.Fuel(FieldTool.Tractor)/HarvestLedger.Tank(FieldTool.Tractor));
            mowerFuel.localScale=new(1,Mathf.Clamp01(ledger.Fuel(FieldTool.Mower)/HarvestLedger.Tank(FieldTool.Mower)),1);
            brushFuel.localScale=new(1,Mathf.Clamp01(ledger.Fuel(FieldTool.Brush)/HarvestLedger.Tank(FieldTool.Brush)),1);
            EnginePuffs(mowerExhaust,tool==FieldTool.Mower && active && running,cutting);
            carriedBrush.gameObject.SetActive(tool==FieldTool.Brush && active);
            if(carriedBrush.gameObject.activeSelf){
                brushLowering=Mathf.MoveTowards(brushLowering,cutting?1:0,Time.deltaTime*5);
                PoseBrush(player,sweep);
                EnginePuffs(brushExhaust,running,cutting);
                spool.Rotate(0,cutting?1000*Time.deltaTime:0,0);}
            else brushLowering=0;
            if(combine)combine.SetHeaderLevel(ledger.Level(Upgrade.Combine));
            if(tool==FieldTool.Combine){
                combine.transform.SetPositionAndRotation(player.position,player.rotation);
                combine.Present(travel,steer,active && cutting,unloading);
                lastRigPosition=player.position;
            }
            if(tool==FieldTool.Mower||tool==FieldTool.Tractor){
                var rig=Rig(tool);rig.SetPositionAndRotation(player.position,player.rotation);
                float size=(tool==FieldTool.Tractor?1.1f:.84f)+ledger.ToolLevel*.16f;
                cutters[(int)tool].localScale=new(size,1,1);
                cutters[(int)tool].localRotation=Quaternion.Euler(brake?-28:0,0,0);
                knives[(int)tool].localPosition=Vector3.right*(active && cutting?.085f*Mathf.Sin(Time.time*48):0);
                foreach(var wheel in driving?tractorWheels:mowerWheels)
                    wheel.Rotate(Vector3.up,-travel*2*Mathf.Rad2Deg/wheel.localScale.x,Space.Self);
                lastRigPosition=player.position;
                if(driving){
                    trailerGate.localRotation=Quaternion.Euler(-95*Mathf.Sin(unloading*Mathf.PI),0,0);
                    int load=ledger.Cargo(tool);trailerPile.gameObject.SetActive(load>0);
                    float h=.57f*load/ledger.CargoMax(tool)*(1-unloading);trailerPile.localScale=new(1.54f,h+.03f,2.08f);
                    trailerPile.localPosition=TrailerBed+Vector3.up*(.08f+h*.5f);
                }
            }
        }
        static void EnginePuffs(ParticleSystem plume,bool running,bool working){
            if(running){
                var emission=plume.emission;emission.rateOverTime=working?9:3;
                if(!plume.isEmitting)plume.Play();
            }else if(plume.isEmitting)plume.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        }
        internal void LowerBrush(float amount){
            carriedBrush.position+=Vector3.down*(.52f*amount);
            carriedBrush.Rotate(Vector3.right,18*amount,Space.Self);
        }
        public void DisableHeldColliders(){foreach(var c in carriedBrush.GetComponentsInChildren<Collider>(true))c.enabled=false;}
    }
}
