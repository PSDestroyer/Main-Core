using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Quadrifoglio
{
    internal sealed partial class LoreProps
    {
        [SerializeField] Transform pressLid,blankTransfer,wingBadge,pressedStem,restorerHead;
        [SerializeField] SpeakingMouth restorerMouth;
        float spokenAt=float.NegativeInfinity;
        internal RenderTexture SitePhoto {get;private set;}
        internal RenderTexture CarPhoto {get;private set;}

        void BuildWorkshop()
        {
            var car=Group(Root,"Brookside racing special",RacerSite);
            // An approved collaboration prefab can supply its own bodywork and BadgeMount.
            // The local-space mount faces -Z, with the mounting face at its origin.
            var partner=Resources.Load<GameObject>("MillCommissionCar");
            Transform mount=null;
            if(partner){
                var body=Object.Instantiate(partner,car,false);
                foreach(var node in body.GetComponentsInChildren<Transform>(true))if(node.name=="BadgeMount"){mount=node;break;}
            }else{
                Ball(car,"Boat tail",new(0,.73f,.95f),new(1.14f,.67f,1.7f),Pigment.Shutter);
                Part(car,"Chassis rails",new(0,.46f,0),new(1.19f,.22f,3.35f),Pigment.Iron);
                Ball(car,"Long riveted bonnet",new(0,.88f,-.64f),new(1.13f,.80f,2.08f),Pigment.Shutter);
                Part(car,"Radiator surround",new(0,.84f,-1.53f),new(.89f,.73f,.16f),Pigment.Brass);
                Part(car,"Radiator core",new(0,.84f,-1.62f),new(.76f,.61f,.03f),Pigment.Ink);
                for(int i=0;i<9;i++)Part(car,"Cooling fin",new(-.32f+i*.08f,.84f,-1.645f),new(.018f,.55f,.016f),Pigment.Iron);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<7;j++)Part(car,"Bonnet louvre",new(s*.51f,.92f,-1.14f+j*.105f),new(.025f,.22f,.029f),Pigment.Iron);
                    for(int axle=-1;axle<=1;axle+=2){
                        var wheel=Group(car,"Wire wheel",new(s*.76f,.43f,axle*1.15f));
                        var tyre=Part(wheel,"Tyre",Vector3.zero,new(.86f,.12f,.86f),Pigment.Ink,PrimitiveType.Cylinder);tyre.localEulerAngles=new(0,0,90);
                        var rim=Part(wheel,"Turned rim",new(s*.13f,0,0),new(.61f,.035f,.61f),Pigment.Iron,PrimitiveType.Cylinder);rim.localEulerAngles=new(0,0,90);
                        for(int j=0;j<8;j++)Part(wheel,"Spoke",new(s*.17f,0,0),new(.021f,.54f,.016f),Pigment.Brass).localEulerAngles=new(j*22.5f,0,0);
                        Ball(car,"Hammered mudguard",new(s*.79f,.93f,axle*1.15f),new(.42f,.13f,1.16f),Pigment.Shutter);
                    }
                    Ball(car,"Acetylene lamp",new(s*.57f,1.08f,-1.40f),new(.27f,.27f,.21f),Pigment.Brass);
                    Ball(car,"Lamp glass",new(s*.57f,1.08f,-1.51f),new(.21f,.21f,.04f),Pigment.Linen);
                }
                Ball(car,"Leather cockpit",new(0,.96f,.36f),new(.82f,.22f,.78f),Pigment.Ink);
                Ball(car,"Stitched seat",new(0,1.05f,.55f),new(.67f,.37f,.22f),Pigment.Leather);
                var wheelHub=Group(car,"Steering wheel",new(0,1.13f,.16f));wheelHub.localEulerAngles=new(62,0,0);
                for(int j=0;j<12;j++){
                    float a=j*Mathf.PI/6;
                    Part(wheelHub,"Wheel rim",new(.22f*Mathf.Sin(a),0,.22f*Mathf.Cos(a)),new(.119f,.026f,.026f),Pigment.Timber).localEulerAngles=new(0,j*30,0);
                }
            }
            if(!mount){mount=Group(car,"BadgeMount",new(.79f,.998f,-1.19f));mount.localEulerAngles=new(68,0,0);}
            var wing=Group(mount,"Wing badge fastener",Vector3.zero);
            Register(LoreSite.Wing,wing,new(.43f,.30f,.43f));wingBadge=Badge(wing);Show(wingBadge,false);
            var restorer=Target(LoreSite.Restorer,"The restorer",RacerSite+new Vector3(-2.45f,0,-.35f),new(.86f,1.96f,.75f));
            var tailor=Group(restorer,"Workshop overalls",Vector3.up*.80f);FarmClothes.DressFarmer(tailor,yard.Paintbox);
            tailor.GetComponent<CapsuleCollider>().enabled=false;
            restorerHead=Ball(restorer,"Head",new(0,1.71f,-.04f),new(.38f,.43f,.37f),Pigment.Skin);
            Ball(restorer,"Oilcloth cap",new(0,1.91f,-.045f),new(.44f,.17f,.46f),Pigment.Leather);
            for(int s=-1;s<=1;s+=2){
                Ball(restorer,"Eye",new(s*.074f,1.73f,-.21f),Vector3.one*.031f,Pigment.Ink);
                Ball(restorer,"Rolled sleeve",new(s*.343f,1.28f,-.03f),new(.18f,.42f,.21f),Pigment.Linen);
                Ball(restorer,"Hand",new(s*.35f,1.03f,-.065f),new(.14f,.24f,.14f),Pigment.Skin);
            }
            restorerMouth=SpeakingMouth.Attach(restorerHead,-.12f,yard.Paintbox.Get(Pigment.Ink),yard.Paintbox.Get(Pigment.Tile));
            var bench=Group(Root,"Coachbuilder's bench",RacerSite+new Vector3(2.75f,0,-.4f));
            Part(bench,"Workbench",new(0,.82f,0),new(2.24f,.14f,.87f),Pigment.Timber);
            for(int s=-1;s<=1;s+=2)Part(bench,"Trestle",new(s*.86f,.40f,0),new(.14f,.80f,.71f),Pigment.Shutter);
            var press=Group(bench,"Botanical screw press",new(-.56f,.91f,0));Register(LoreSite.Press,press,new(.75f,.7f,.63f));
            Part(press,"Lower platen",new(0,.035f,0),new(.62f,.068f,.49f),Pigment.Iron);
            pressLid=Part(press,"Upper platen",new(0,.25f,0),new(.63f,.085f,.5f),Pigment.Timber);
            for(int s=-1;s<=1;s+=2)Part(press,"Threaded upright",new(s*.27f,.19f,0),new(.049f,.2f,.049f),Pigment.Brass,PrimitiveType.Cylinder);
            Part(press,"Cross handle",new(0,.43f,0),new(.65f,.04f,.055f),Pigment.Leather);
            pressedStem=Group(press,"Pressed cutting",new(0,.07f,-.09f));pressedStem.localScale=new(.7f,.07f,.7f);Stem(pressedStem,true,Pigment.Leaf);
            var plate=Group(bench,"Transfer plate",new(.55f,.90f,0));Register(LoreSite.Plate,plate,new(.75f,.35f,.64f));
            Part(plate,"White enamel blank",new(0,.027f,0),new(.47f,.045f,.38f),Pigment.Linen);
            blankTransfer=Badge(plate);blankTransfer.localPosition=Vector3.up*.06f;blankTransfer.localEulerAngles=new(90,0,0);
            Label(bench,"PRESS       /       TRANSFER",new(0,.81f,-.445f),.085f);
        }
        Transform Badge(Transform parent)
        {
            var plate=Group(parent,"Hollow quatrefoil badge",Vector3.zero);
            Part(plate,"White enamel lozenge",Vector3.zero,new(.25f,.25f,.022f),Pigment.Linen).localEulerAngles=new(0,0,45);
            for(int i=0;i<4;i++){
                var leaf=Group(plate,"Transferred outline",Vector3.back*.018f);leaf.localEulerAngles=new(0,0,45+i*90);
                Ball(leaf,"Leaf",new(0,.052f,0),new(.068f,.108f,.012f),Pigment.Shutter);
            }
            return plate;
        }
        void BuildHollow()
        {
            var hollow=Group(Root,"Foxglove Hollow",Hollow);
            // The hollow is off the farm roads. Its gated footpath works from inside at any time.
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8f;
                var hedge=Ball(hollow,"Foxglove hedge",new(Mathf.Sin(a)*7,1.45f,Mathf.Cos(a)*7),new(3.6f,3.3f,2.2f),Pigment.Orchard);
                hedge.localEulerAngles=new(0,i*22.5f,0);hedge.GetComponent<Collider>().enabled=true;
            }
            for(int i=0;i<19;i++){
                float a=i*2.39996f;
                var stalk=Group(hollow,"Wild foxglove",new(Mathf.Cos(a)*(2.5f+i%3),0,Mathf.Sin(a)*(2.5f+i%3)));
                Part(stalk,"Stalk",new(0,.32f,0),new(.029f,.65f,.029f),Pigment.Leaf);
                for(int j=0;j<4;j++)Ball(stalk,"Flower bell",new(.067f*(j%2==0?1:-1),.45f+j*.075f,0),new(.11f,.15f,.11f),Pigment.Tile);
            }
            var gate=Target(LoreSite.WellSeal,"Hollow return stile",Hollow+new Vector3(2.8f,0,-2.4f),new(1.83f,1.48f,.64f));
            Part(gate,"Stile",new(0,.65f,0),new(1.53f,.14f,.54f),Pigment.Timber);
            Part(gate,"Waypost",new(0,1f,.10f),new(.13f,2f,.13f),Pigment.Timber);
            Part(gate,"Return board",new(0,1.43f,0),new(1.7f,.4f,.11f),Pigment.Shutter);
            Label(gate,"MILL FOOTPATH",new(0,1.43f,-.06f),.11f);
        }
        internal void TakeWellSeal()=>sites[LoreSite.WellSeal].Find("Brass clover seal").gameObject.SetActive(false);

        internal void TintBadge(Variety tint)
        {
            var pigment=tint==Variety.Dew?Pigment.Orchard:tint==Variety.Copper?Pigment.Brass:Pigment.Glass;
            foreach(var badge in new[]{blankTransfer,wingBadge})
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI*.5f;
                    Ball(badge,"Specimen enamel dot",new(.135f*Mathf.Sin(a),.135f*Mathf.Cos(a),-.016f),Vector3.one*.014f,pigment);
                }
        }
        string restorerLine;
        internal string RestorerLine=>Time.time-spokenAt<6?restorerLine:null;
        internal void Speak(string line){restorerLine="Lorenzo: "+line;restorerMouth.BeginLine(line,6);spokenAt=Time.time;}
        void PresentWorkshop(Commission job)
        {
            pressLid.localPosition=new(0,job==Commission.Pressed?.13f:.25f,0);
            Show(pressedStem,job==Commission.Pressed);Show(blankTransfer,job==Commission.Traced);Show(wingBadge,job==Commission.Mounted);
            restorerMouth.Present(Time.time-spokenAt);
        }
        internal RenderTexture Photograph(string title,Vector3 position,Vector3 focus,int width=448)
        {
            var print=new RenderTexture(width,width*2/3,24){name=title,antiAliasing=1};print.Create();
            var rig=new GameObject(title+" camera");var camera=rig.AddComponent<Camera>();
            camera.enabled=false;camera.clearFlags=CameraClearFlags.Skybox;camera.fieldOfView=47;
            camera.nearClipPlane=.05f;camera.farClipPlane=550;
            camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position));
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=print};
            RenderPipeline.SubmitRenderRequest(camera,request);
            Object.Destroy(rig);return print;
        }
        internal void TakeSitePhoto(Vector3 plant)
        {
            SitePhoto=Photograph("Poggio del Mulino • finder's print",plant+new Vector3(.57f,.45f,-.76f),plant+Vector3.up*.22f);
        }
        internal void MountAndPhotograph(FieldSession session)=>session.StartCoroutine(FastenBadge(session));
        System.Collections.IEnumerator FastenBadge(FieldSession session){
            Show(wingBadge,true);
            Vector3 seat=wingBadge.localPosition;
            var rest=wingBadge.localRotation;
            for(float age=0;age<.52f;age+=Time.deltaTime){
                float remaining=1-Mathf.SmoothStep(0,1,age/.52f);
                wingBadge.localPosition=seat+Vector3.back*(.24f*remaining);
                wingBadge.localRotation=rest*Quaternion.Euler(0,0,17*remaining);
                yield return null;
            }
            wingBadge.SetLocalPositionAndRotation(seat,rest);
            session.FastenRivet();yield return new WaitForSeconds(.18f);
            CarPhoto=Photograph("The brookside special • finished wing",RacerSite+new Vector3(3.15f,1.9f,-4.2f),RacerSite+Vector3.up*.78f);
            session.PaperRustle();
        }
        internal static void Release(RenderTexture print){if(print){print.Release();Object.Destroy(print);}}
        internal void Dispose(){postalTrail?.Dispose();Release(SitePhoto);Release(CarPhoto);}
    }
}
