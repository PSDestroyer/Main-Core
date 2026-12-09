using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void PlaceCombine(FieldSession session)
        {
            var hall=session.transform.Find("Equipment barn");
            var gallery=hall.Find("Implement gallery");
            var tractor=hall.Find("Tractor and silage trailer");
            var farm=new FarmLandscape(session.GetComponent<Farmyard>());
            var rig=Group(hall,"Combine harvester",Vector3.zero);
            var bayPosition=new Vector3(-5.22f,0,-.21f);
            rig.SetPositionAndRotation(gallery.TransformPoint(bayPosition),gallery.rotation*Quaternion.Euler(0,149,0));
            var body=rig.gameObject.AddComponent<CombineHarvester>();

            Transform Panel(string name,Vector3 pos,Vector3 size,string paint)=>
                farm.Part(rig,name,pos,size,paint);
            Transform Copy(string part,Vector3 offset){
                var source=tractor.Find(part);
                var copy=Object.Instantiate(source,rig,false);
                copy.name=source.name;copy.localPosition+=offset;
                return copy;
            }
            void Solid(Transform parent,Vector3 at,Vector3 size){
                var box=parent.gameObject.AddComponent<BoxCollider>();box.center=at;box.size=size;
            }
            Panel("Drive chassis",new(0,.72f,0),new(1.75f,.42f,3.86f),"Iron");
            var engine=Copy("Bonnet",new(0,.27f,-2.25f));
            engine.localScale=new(2.10f,1.15f,1.85f);
            Panel("Hopper throat",new(0,1.68f,-1.28f),new(1.48f,.6f,1.65f),"Ochre");
            Panel("Hopper interior",new(0,2.01f,-1.27f),new(2.11f,.12f,1.88f),"Ink");
            for(int side=-1;side<=1;side+=2){
                var wall=Panel("Flared hopper side",new(side*1.06f,2.16f,-1.27f),new(.11f,.61f,2.00f),"Ochre");
                wall.localRotation=Quaternion.Euler(0,0,-side*16);
                Panel("Hopper end",new(0,2.14f,-1.27f+side*.95f),new(2.17f,.55f,.09f),"Ochre");
                Panel("Rolled hopper rim",new(side*1.14f,2.46f,-1.27f),new(.11f,.065f,2.10f),"Linen");
                for(int louvre=0;louvre<7;louvre++)Panel("Engine vent",new(side*1.061f,1.32f,-2.04f+louvre*.135f),new(.035f,.24f,.058f),"Ink");
            }
            var cab=CombineHarvester.CabOffset;
            Panel("Operator platform",new(0,1.20f,.57f),new(1.85f,.15f,1.83f),"Iron");
            Copy("Suspended saddle",cab);
            var column=Copy("Steering column head",cab);
            Copy("Steering shaft",cab);
            Panel("Sun canopy",new(0,3.23f,.45f),new(2.03f,.12f,1.89f),"Ochre");
            foreach(float x in new[]{-.86f,.86f})foreach(float z in new[]{-.32f,1.23f})
                Panel("Canopy upright",new(x,2.20f,z),new(.061f,1.96f,.061f),"Iron");
            for(int rung=0;rung<4;rung++)Panel("Access step",new(-1.16f,.30f+rung*.25f,-.49f),new(.43f,.055f,.47f),"Iron");
            var tyres=new Transform[4];
            for(int i=0;i<4;i++){
                int side=(i%2)*2-1;bool front=i<2;
                var wheel=Object.Instantiate(tractor.Find("Wheel"),rig,false);
                float diameter=front?1.56f:1.06f;
                wheel.name=front?"Drive tyre":"Steering tyre";
                wheel.localPosition=new(side*(front?1.37f:1.35f),diameter*.5f,front?.68f:-1.72f);
                wheel.localScale=new(diameter,front?.24f:.18f,diameter);
                tyres[i]=wheel;
            }

            // The reel, cutter teeth and feeder span the same working width.
            var header=Group(rig,"Harvest header",new(0,0,CombineHarvester.HeaderOffset));
            float half=CombineHarvester.HeaderHalfWidth(0);
            farm.Part(header,"Cutter table",new(0,.29f,0),new(half*2,.13f,.73f),"Iron");
            farm.Part(header,"Crop backboard",new(0,.50f,-.36f),new(half*2,.44f,.09f),"Tile");
            for(int i=-23;i<=23;i++){
                var tooth=farm.Part(header,"Knife guard",new(i*.175f,.30f,.40f),new(.10f,.06f,.23f),"Linen");
                tooth.localRotation=Quaternion.Euler(0,25,0);
            }
            var reel=Group(header,"Pickup reel",new(0,.70f,.08f));
            for(int blade=0;blade<6;blade++){
                float a=blade*Mathf.PI/3;
                var radius=new Vector3(0,.35f*Mathf.Cos(a),.35f*Mathf.Sin(a));
                farm.Part(reel,"Reel bat",radius,new(half*2-.18f,.063f,.065f),"Ochre");
                foreach(float x in new[]{-half+.13f,0,half-.13f})
                    farm.Beam(reel,"Reel spider",Vector3.right*x,radius+Vector3.right*x,.041f,.05f,"Iron");
            }
            foreach(int side in new[]{-1,1}){
                farm.Beam(header,"Reel bearing arm",new(side*half,.33f,-.33f),new(side*half,.70f,.08f),.10f,.11f,"Tile");
                farm.Beam(rig,"Feeder lift",new(side*.49f,.91f,1.04f),new(side*.49f,.35f,2.38f),.18f,.30f,"Iron");
            }
            Solid(rig,new(0,1.05f,-.23f),new(2.05f,1.75f,3.90f));
            Solid(header,new(0,.49f,.02f),new(half*2,.61f,.87f));
            var outlet=Group(rig,"Unloading spout",new(1.58f,1.22f,-1.96f));
            var flap=farm.Part(outlet,"Discharge flap",Vector3.zero,new(.30f,.33f,.09f),"Iron");
            body.Fit(header,reel,column.Find("Steering wheel"),outlet,flap,tyres);
            FitCombineMetalwork(body);
            foreach(var lens in tractor.Cast<Transform>().Where(t=>t.name=="Milk glass headlamp")){
                var copy=Object.Instantiate(lens,rig,false);
                copy.name=lens.name;copy.localPosition=new(Mathf.Sign(lens.localPosition.x)*.84f,3.09f,1.39f);
            }
            FarmSceneAuthoring.FitHeadlamps(session);
            var bay=Group(gallery,"Combine display",bayPosition);
            bay.localRotation=Quaternion.Euler(0,149,0);
            Object.Instantiate(gallery.Find("Tractor and silage trailer bay/Pendant"),bay,false);
            var plate=Group(bay,"Combine maker plate",new(-1.82f,1.18f,-.49f));
            plate.localRotation=Quaternion.Euler(0,90,0);
            farm.Part(plate,"Ticket post",new(0,-.60f,.055f),new(.06f,1.2f,.06f),"Iron");
            farm.PriceCard(plate,Vector3.zero,"COMBINE   "+HarvestLedger.Money(HarvestLedger.ToolPrice(FieldTool.Combine)),1.40f);
            var serialized=new SerializedObject(session);
            serialized.FindProperty("<Power>k__BackingField.shop.combine").objectReferenceValue=body;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void FitCombineMetalwork(CombineHarvester body)
        {
            var rig=body.transform;
            var header=rig.Find("Harvest header");
            var reel=header.Find("Pickup reel");
            var metals=rig.parent.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(r=>r.sharedMaterials).Where(m=>m).ToLookup(m=>m.name);
            var parts=AssetDatabase.LoadAllAssetsAtPath("Assets/Quadrifoglio/CombinePressings.obj").OfType<Mesh>().ToArray();
            var ivory=IvoryMachineEnamel();
            FinishCombinePanels(rig,metals,ivory);
            Transform Pivot(Transform parent,string name,Vector3 position) =>
                parent.Find(name) ?? Group(parent,name,position);
            var casing=Pivot(rig,"Threshing chamber and fittings",Vector3.zero);
            var auger=Pivot(header,"Cross auger",new(0,.56f,-.55f));
            var knifeBar=Pivot(header,"Reciprocating sickle",Vector3.zero);
            foreach(var mesh in parts){
                var label=mesh.name.Split('_');
                var parent=label[0] switch {"Body"=>casing,"Knife"=>knifeBar,"Auger"=>auger,"Header"=>header,"Reel"=>reel,
                    _=>throw new System.InvalidOperationException(mesh.name)};
                Material finish=label[1] switch {"Red"=>metals["Rosso corsa lacquer"].First(),"Steel"=>metals["Drawn and polished steel"].First(),
                    "Dark"=>metals["Graphite engine casting"].First(),"Cream"=>ivory,"Brass"=>metals["Turned brass"].First(),
                    _=>throw new System.InvalidOperationException(mesh.name)};
                string name=mesh.name.Replace('_',' ');
                var existing=parent.Find(name);
                if(existing){
                    existing.GetComponent<MeshFilter>().sharedMesh=mesh;
                    existing.GetComponent<MeshRenderer>().sharedMaterial=finish;
                }else MountMesh(parent,name,Vector3.zero,mesh,finish);
            }
            var back=header.Find("Crop backboard");
            back.localPosition=new(0,.53f,-.81f);
            back.localScale=new(back.localScale.x,.50f,.07f);
            foreach(var guard in Children(header,"Knife guard")){
                guard.localScale=new(.046f,.064f,.24f);
                guard.localRotation=Quaternion.identity;
            }
            header.localScale=Vector3.one;
            var envelope=header.GetComponent<BoxCollider>();
            envelope.center=new(0,.51f,0);
            envelope.size=new(2*CombineHarvester.HeaderHalfWidth(0),.66f,1.72f);
            body.FitFeeder(auger,knifeBar);
        }
        static Material IvoryMachineEnamel()
        {
            const string path="Assets/Quadrifoglio/Combine ivory enamel.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material)return material;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor",new Color32(220,207,172,255));
            material.SetFloat("_Metallic",.54f);
            material.SetFloat("_Smoothness",.78f);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        static void FinishCombinePanels(Transform rig,ILookup<string,Material> metals,Material ivory)
        {
            foreach(Transform part in rig){
                string finish=part.name switch {
                    "Hopper throat" or "Flared hopper side" or "Hopper end"=>"Rosso corsa lacquer",
                    "Rolled hopper rim" or "Access step"=>"Drawn and polished steel",
                    "Hopper interior" or "Engine vent" or "Canopy upright" or "Drive chassis" or "Operator platform" or "Feeder lift"=>"Graphite engine casting",
                    _=>null};
                if(finish!=null)part.GetComponent<MeshRenderer>().sharedMaterial=metals[finish].First();
                if(part.name=="Sun canopy")part.GetComponent<Renderer>().sharedMaterial=ivory;
                if(part.name=="Drive tyre" || part.name=="Steering tyre"){
                    bool front=part.name=="Drive tyre";
                    part.localPosition=new(Mathf.Sign(part.localPosition.x)*(front?1.37f:1.35f),part.localPosition.y,front?.68f:-1.72f);
                    var renderer=part.GetComponent<Renderer>();
                    var wheel=renderer.sharedMaterials;
                    wheel[1]=ivory;wheel[2]=metals["Drawn and polished steel"].First();
                    renderer.sharedMaterials=wheel;
                }
                if(part.name=="Access step"){
                    part.localPosition=new(-1.16f,part.localPosition.y,-.49f);
                    part.localScale=new(.43f,.055f,.47f);
                }
            }
            var header=rig.Find("Harvest header");
            foreach(var part in header.GetComponentsInChildren<MeshRenderer>(true)){
                string finish=part.name switch{
                    "Crop backboard" or "Reel bearing arm"=>"Rosso corsa lacquer",
                    "Knife guard" or "Reel spider"=>"Drawn and polished steel",
                    "Cutter table" or "Reel bat"=>"Graphite engine casting", _=>null};
                if(finish!=null)part.sharedMaterial=metals[finish].First();
            }
        }

    }
}
