using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void FinishFarmStops(Farmyard farm)
        {
            var pass=new FarmLandscape(farm);
            if(pass.One("Mulberry treehouse").Find("Children’s lookout"))return;
            pass.RidgeRefuge();
            pass.PackingTable();
            pass.MillPin();
            pass.RabbitPens();
            pass.BarnCounters();
            pass.Lookout();
            pass.FinishDisplays();
        }

        void RidgeRefuge()
        {
            var hut=One("Shepherd's shelter");
            hut.position=new(hut.position.x,0,58.83f);
            Skin(One("Hedgerows of the valley"),Farmyard.ValleyHedges());
            foreach(var name in new[]{"Slate roof","Shelter post","Stone footing","Shelter back"})Drop(hut,name);
            var work=Group(hut,"Shepherd's field shelter",Vector3.zero);
            Part(work,"Stone bench",new(0,.31f,.34f),new(3.47f,.30f,.63f),"Paving");
            for(int j=0;j<4;j++){
                float y=.18f+j*.29f;
                for(int i=0;i<6;i++){
                    var block=Part(work,"Fieldstone course",new(-1.44f+i*.57f+(j%2)*.045f,y,.70f),new(.60f,.31f,.30f),"Paving");
                    Skin(block,stone);
                }
            }
            for(int s=-1;s<=1;s+=2){
                Beam(work,"Chestnut post",new(s*1.63f,.01f,-.57f),new(s*1.63f,1.96f,-.57f),.14f,.15f,"Timber");
                Beam(work,"Rafter knee",new(s*1.63f,1.43f,-.57f),new(s*1.20f,1.96f,-.57f),.10f,.12f,"Timber");
            }
            ClayRoof(work,3.93f,1.98f,1.97f,.53f);
            var blanket=hut.Find("Wool blanket");blanket.localPosition=new(-.65f,.55f,.31f);blanket.localScale=new(1.05f,.16f,.59f);
            for(int j=0;j<3;j++)Part(work,"Woven stripe",new(-1.06f+j*.097f,.634f,.31f),new(.034f,.014f,.59f),"Serge");
            FinishFittings(work);
        }

        void SlattedBox(Transform g,Vector3 at,float w,float h,float d)
        {
            Part(g,"Crate bottom",at+Vector3.up*.027f,new(w,.054f,d),"Timber");
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<3;j++){
                    float y=(j+.6f)*h/3;
                    Part(g,"Chestnut slat",at+new Vector3(0,y,s*d*.5f),new(w,h*.25f,.033f),"Timber");
                    Part(g,"Crate end",at+new Vector3(s*w*.5f,y,0),new(.034f,h*.25f,d),"Ochre");
                }
                foreach(int k in new[]{-1,1})Part(g,"Crate corner",at+new Vector3(s*(w*.5f-.032f),h*.5f,k*(d*.5f-.032f)),new(.055f,h,.055f),"Timber");
            }
        }

        void PackingTable()
        {
            var table=One("Orchard packing bench");
            Drop(table,"Empty fruit crate");Drop(table,"Trestle");Drop(table,"Boards");
            var fit=Group(table,"Fruit packer's trestle",Vector3.zero);
            for(int j=0;j<4;j++)Part(fit,"Worktop board",new(0,.766f,-.218f+j*.145f),new(1.88f,.080f,.141f),"Timber");
            for(int s=-1;s<=1;s+=2){
                for(int k=-1;k<=1;k+=2)
                    Beam(fit,"Splayed leg",new(s*.78f,.02f,k*.26f),new(s*.70f,.73f,k*.18f),.081f,.091f,"Shutter");
                Part(fit,"Trestle tie",new(s*.75f,.30f,0),new(.08f,.09f,.49f),"Timber");
            }
            Part(fit,"Stretcher",new(0,.32f,.12f),new(1.52f,.09f,.075f),"Timber");
            SlattedBox(fit,new(.45f,.808f,.028f),.65f,.28f,.41f);
            for(int j=0;j<7;j++){
                var p=new Vector3(.24f+(j%3)*.18f,.97f+(j==6?.11f:0),(j/3%2)*.14f-.06f);
                MountMesh(fit,"Apple",p,bale,paints[j%3==0?"Ochre":"Tile"]).localScale=new(.159f,.153f,.159f);
                Beam(fit,"Apple stalk",p+Vector3.up*.068f,p+new Vector3(.016f,.105f,.003f),.012f,.013f,"Timber");
            }
            Part(fit,"Folded packing cloth",new(-.54f,.827f,-.016f),new(.48f,.038f,.36f),"Linen");
            var pin=One("Apple pin");pin.position=table.TransformPoint(new(-.54f,.862f,-.025f));pin.rotation=Quaternion.Euler(86,-13,0);
            for(int j=0;j<4;j++)Part(fit,"Cloth selvedge",new(-.74f+j*.025f,.849f,-.016f),new(.010f,.004f,.36f),"Serge");
            FinishFittings(fit);
        }

        void MillPin()
        {
            var pin=One("Mill sails pin");
            var nearby=Named("Fieldstone").OrderBy(t=>(t.position-pin.position).sqrMagnitude).First();
            Object.DestroyImmediate(nearby.gameObject);
            var baseAt=new Vector3(pin.position.x,0,pin.position.z);
            var group=Group(pin.parent,"Miller's spare runner stone",pin.parent.InverseTransformPoint(baseAt));
            var wheel=FarmPropMeshes.Turned("Worn runner with spindle eye",new(.08f,.016f),new(.39f,.016f),new(.42f,.048f),new(.417f,.137f),new(.383f,.167f),new(.077f,.167f),new(.067f,.135f),new(.08f,.016f));
            MountMesh(group,"Cut limestone",Vector3.zero,wheel,paints["Paving"]);
            for(int i=0;i<12;i++){
                var q=Quaternion.Euler(0,i*30,0);
                Beam(group,"Millstone furrow",q*new Vector3(.045f,.168f,.109f),q*new Vector3(.134f,.168f,.335f),.009f,.008f,"Timber");
            }
            pin.position=baseAt+new Vector3(.19f,.194f,-.095f);pin.rotation=Quaternion.Euler(90,-19,0);
            FinishFittings(group);
        }

        void RabbitPens()
        {
            var dish=One("Grandpa's feeding dish");
            var fold=Group(dish.parent,"Enzo's straw shelter",dish.parent.InverseTransformPoint(dish.position));
            var roof=One("Rabbit shelter roof");Drop(roof,"Roof cover strip");
            roof.GetComponent<Renderer>().sharedMaterial=paints["Timber"];
            var local=Group(fold,"Tiled lean-to",fold.InverseTransformPoint(roof.position));local.rotation=roof.rotation;
            RoofField(local,new(-1.16f,.068f,-.74f),new(1.16f,.068f,-.74f),new(-1.16f,.068f,.74f),new(1.16f,.068f,.74f));
            FinishFittings(local);
            for(int s=-1;s<=1;s+=2){
                var cheek=Named("Shelter cheek").Single(t=>Mathf.Sign(t.position.x-dish.position.x)==s);
                cheek.localScale=new(.09f,.16f,1.19f);cheek.position=new(cheek.position.x,.10f,cheek.position.z);
                for(int j=0;j<2;j++)Part(fold,"Pen rail",new(s*.98f,.27f+j*.19f,1.23f),new(.069f,.065f,1.19f),"Timber");
            }
            foreach(var bucket in Named("Pail").Select(t=>t.parent).Where(t=>t.name.StartsWith("Rabbit's pail"))){
                var rabbit=bucket.name.EndsWith("(Clone)")?One("Grandpa's rabbit"):farm.Rabbit;
                rabbit.position=PromiseSet.BesidePail(bucket.position);
            }
            // Straw is kept behind the dish, clear of the approach and the feeding animation.
            for(int j=0;j<64;j++){
                float a=j*2.39996f;float r=Mathf.Sqrt((j+.5f)/64);
                var p=new Vector3(Mathf.Cos(a)*r*.78f,.018f,1.22f+Mathf.Sin(a)*r*.48f);
                Beam(fold,"Loose straw",p,p+new Vector3(.14f*Mathf.Cos(j),.007f,.12f*Mathf.Sin(j)),.017f,.011f,"Ochre");
            }
            FinishFittings(fold);
            var yard=One("Rabbit yard carpentry");var trim=Group(yard,"Rabbit house doors and racks",Vector3.zero);
            foreach(var front in Named("Nest box front")){
                var at=trim.InverseTransformPoint(front.position);const float half=.475f;
                front.GetComponent<Renderer>().enabled=false;
                // Actual arched gaps with a recessed nest and a straw floor behind each landing.
                const int n=12;var low=new Vector2[n+3];var high=new Vector2[n+3];
                low[0]=new(-half,-.325f);low[n+2]=new(half,-.325f);
                for(int i=0;i<=n;i++){float a=Mathf.PI*i/n;low[i+1]=new(-.235f*Mathf.Cos(a),-.11f+.23f*Mathf.Sin(a));}
                low[1]=new(-.235f,-.325f);low[n+1]=new(.235f,-.325f);
                for(int i=0;i<low.Length;i++)high[i]=new(low[i].x,.325f);
                MountMesh(trim,"Arched nesting door",at,MasonryStrip("Cut nesting door",low,high,.092f),paints["Shutter"]);
                Part(trim,"Shaded nest lining",at+new Vector3(0,-.05f,.20f),new(.89f,.52f,.055f),"Timber");
                Part(trim,"Straw bed",at+new Vector3(0,-.303f,.09f),new(.73f,.052f,.25f),"Ochre");
                foreach(int s in new[]{-1,1})Part(trim,"Door strap",at+new Vector3(s*.374f,.18f,-.061f),new(.12f,.034f,.024f),"Iron");
            }
            foreach(var old in Named("Arched nest opening"))old.GetComponent<Renderer>().enabled=false;
            foreach(var t in Named("Hutch pantiles"))t.GetComponent<Renderer>().enabled=false;
            foreach(var overlay in Named("Pantiles").Where(t=>t.parent.name=="Farmyard pantiles" && (t.position-yard.position).sqrMagnitude<80))
                Object.DestroyImmediate(overlay.gameObject);
            foreach(var h in Named("Nest house joinery")){
                foreach(var old in Children(h,"Clay ridge tile"))old.GetComponent<Renderer>().enabled=false;
                var caps=Group(h,"Rounded ridge",Vector3.zero);
                foreach(int s in new[]{-1,1}){
                    float w=2.12f;
                    var left=new Vector3(s*w,1.44f,s*.96f);var right=new Vector3(-s*w,1.44f,s*.96f);
                    var a=new Vector3(left.x,1.86f,0);var b=new Vector3(right.x,1.86f,0);
                    RoofField(caps,left,right,a,b,.14f);
                    var deck=Part(caps,"Soffit boarding",new(0,1.61f,s*.48f),new(4.24f,.084f,1.05f),"Timber");
                    deck.localRotation=Quaternion.Euler(s*23.63f,0,0);
                    Beam(caps,"Drip edge",left,right,.085f,.085f,"Timber");
                }
                HipCaps(caps,new(-2.12f,1.86f,0),new(2.12f,1.86f,0));FinishFittings(caps);
            }
            FinishFittings(trim);
            // These trees are already baked into spatial batches. Move the complete trunks and crowns together.
            var planting=One("Podere San Luca");
            foreach(var f in planting.GetComponentsInChildren<MeshFilter>()){
                var verts=f.sharedMesh.vertices;bool changed=false;
                for(int i=0;i<verts.Length;i++){
                    var p=f.transform.TransformPoint(verts[i]);
                    if(p.x<26 || p.x>47 || p.z< -27 || p.z> -23)continue;
                    verts[i]=f.transform.InverseTransformPoint(p+Vector3.back*11.8f);changed=true;
                }
                if(changed){var copy=Object.Instantiate(f.sharedMesh);copy.name="Feeding yard windbreak";copy.vertices=verts;copy.RecalculateBounds();f.sharedMesh=copy;}
            }
        }

        void PriceCard(Transform fit,Vector3 at,string words,float width)
        {
            Part(fit,"Enamel holder",at,new(width,.153f,.033f),"Shutter");
            Part(fit,"Paper slip",at+Vector3.back*.019f,new(width-.038f,.122f,.009f),"Linen");
            var text=Group(fit,"Price",at+Vector3.back*.026f).gameObject.AddComponent<TextMesh>();
            text.text=words;text.fontSize=60;text.characterSize=.0132f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color32(56,56,46,255);
        }

        internal static void ArrangeBarnShop(Farmyard farm)
        {
            var hall=farm.transform.Find("Equipment barn");
            var floor=hall.Find("Threshing floor");
            var centre=new Vector3(floor.position.x,0,floor.position.z);
            if(hall.Find("Hand tool counter"))return;

            // Gather the loose parts while they still share the original counter's frame.
            var joinery=hall.Find("Implement maker's stall");
            var counter=Group(hall,"Hand tool counter",joinery.localPosition);
            foreach(var t in hall.Cast<Transform>().ToArray()){
                if(t==joinery || t.name is "Tool stall" or "Backboard" or "Display panel" or "Display peg"
                    or "Rake" or "Scythe" or "Fodder cart" or "Cart price sign" || t.GetComponent<TextMesh>() &&
                    (t.name.StartsWith("RAKE ") || t.name.StartsWith("SCYTHE ") || t.name.StartsWith("CART ")
                    || t.name.StartsWith("Row ") || t.name.StartsWith("Swath ")))
                    t.SetParent(counter,true);
            }
            counter.SetPositionAndRotation(centre+new Vector3(-7.65f,0,-1.45f),Quaternion.Euler(0,-90,0));

            void Park(string name,float x,float z,float yaw){
                hall.Find(name).SetPositionAndRotation(centre+new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
            }
            // Face the three adjacent trestles toward the customer aisle.
            Park("Brush cutter display",7.75f,-2.85f,90);
            Park("Fuel can for sale",7.75f,-1.39f,90);
            Park("Can carrier for sale",7.75f,-.36f,90);
            Park("Sickle-bar mower",5.90f,2.42f,180);
            Park("Tractor and silage trailer",0,.97f,180);

            // Short painted corners identify the two parking places even when the rigs are out.
            var marks=Group(hall,"Painted parking corners",hall.InverseTransformPoint(centre));
            var linen=farm.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials)
                .First(m=>m && m.name=="Gouache / Linen");
            float level=floor.GetComponent<Renderer>().bounds.max.y+.004f;
            void Stripe(float x,float z,float width,float length){
                var strip=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.name="Limewash";strip.transform.SetParent(marks,false);
                strip.transform.localPosition=new(x,level,z);strip.transform.localScale=new(width,.003f,length);
                var renderer=strip.GetComponent<MeshRenderer>();renderer.sharedMaterial=linen;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            void Bay(float x,float front,float rear,float halfWidth){
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
                    float z=end<0?front:rear;
                    Stripe(x+side*(halfWidth-.27f),z,.54f,.054f);
                    Stripe(x+side*halfWidth,z-end*.19f,.054f,.43f);
                }
            }
            Bay(0,-1.62f,6.16f,2.66f);
            Bay(5.90f,.79f,3.85f,1.54f);
        }

        void BarnCounters()
        {
            foreach(bool carrier in new[]{false,true}){
                var item=One(carrier?"Can carrier for sale":"Fuel can for sale");
                var shelf=item.Find("Shelf");shelf.localScale=new(.94f,.073f,.70f);shelf.localPosition=Vector3.up*(carrier?.718f:.715f);
                shelf.GetComponent<Renderer>().sharedMaterial=paints["Timber"];
                var fit=Group(item,"Workshop trestle",Vector3.zero);
                for(int s=-1;s<=1;s+=2){
                    for(int k=-1;k<=1;k+=2)Beam(fit,"Trestle leg",new(s*.36f,.02f,k*.26f),new(s*.31f,.69f,k*.19f),.076f,.085f,"Shutter");
                    Part(fit,"Foot tie",new(s*.34f,.24f,0),new(.07f,.075f,.49f),"Timber");
                }
                Part(fit,"Tool shelf",new(0,.27f,0),new(.72f,.055f,.43f),"Timber");
                Part(fit,"Apron",new(0,.62f,-.30f),new(.91f,.14f,.068f),"Timber");
                if(carrier){
                    Drop(item,"CAN RACK");
                    Beam(fit,"Carrier retaining strap",new(-.19f,.94f,-.15f),new(.19f,.94f,-.15f),.039f,.025f,"Leather");
                    Part(fit,"Buckle",new(.07f,.94f,-.17f),new(.066f,.061f,.017f),"Brass");
                }else{
                    var funnel=FarmPropMeshes.Turned("Tin filling funnel",new(.025f,0),new(.025f,.07f),new(.12f,.19f),new(.119f,.205f),new(.108f,.20f),new(.012f,.068f));
                    MountMesh(fit,"Filling funnel",new(.12f,.30f,0),funnel,paints["Iron"]);
                }
                PriceCard(fit,new(0,.62f,-.35f),(carrier?"CAN RACK":"PETROL CAN")+"   "+HarvestLedger.Money(carrier?HarvestLedger.RackPrice:HarvestLedger.CanPrice),.89f);
                FinishFittings(fit);
            }

            var hall=farm.transform.Find("Equipment barn");
            var work=Group(hall,"Implement maker's stall",hall.InverseTransformPoint(farm.ToolCounter));
            Drop(hall,"Canvas canopy");Drop(hall,"Awning post");
            foreach(var t in Children(hall,"Display panel"))t.GetComponent<Renderer>().sharedMaterial=paints["Plaster"];
            var counter=hall.Find("Tool stall");counter.GetComponent<Renderer>().sharedMaterial=paints["Shutter"];
            Part(work,"Hardwood counter lip",new(0,.898f,.43f),new(3.59f,.088f,.90f),"Timber");
            for(int s=-1;s<=1;s+=2){
                float x=s*.88f;
                Part(work,"Drawer edging",new(x,.48f,.030f),new(1.64f,.61f,.056f),"Timber");
                Part(work,"Drawer front",new(x,.482f,-.004f),new(1.56f,.54f,.035f),"Shutter");
                Part(work,"Label frame",new(x,.60f,-.032f),new(1.18f,.208f,.029f),"Brass");
                Part(work,"Label ground",new(x,.60f,-.050f),new(1.15f,.18f,.013f),"Ink");
                for(int k=-1;k<=1;k+=2){
                    var offset=new Vector3(x+k*.68f,.30f,-.021f);
                    Part(work,"Forged pull",offset,new(.102f,.026f,.044f),"Iron");
                }
                for(int i=1;i<6;i++)
                    Part(work,"Rack plank joint",new(x-.75f+i*.25f,1.58f,.668f),new(.012f,1.24f,.017f),"Leather");
                Part(work,"Leather hook pad",new(x,1.96f,.642f),new(.27f,.26f,.021f),"Leather");
            }
            foreach(var t in hall.GetComponentsInChildren<TextMesh>(true)){
                string v=t.text;
                if(v.StartsWith("RAKE ") || v.StartsWith("SCYTHE ")){var pos=t.transform.position;pos.y=farm.ToolCounter.y+.60f;pos.z=farm.ToolCounter.z-.063f;t.transform.position=pos;}
                if(v.StartsWith("Row ") || v.StartsWith("Swath ")){var pos=t.transform.position;pos.z=farm.ToolCounter.z-.032f;t.transform.position=pos;}
            }
            var cart=hall.Find("Cart price sign");
            if(cart){
                cart.localScale=new(1.40f,.26f,.07f);cart.GetComponent<Renderer>().sharedMaterial=paints["Shutter"];
                var at=work.InverseTransformPoint(cart.position);
                foreach(int s in new[]{-1,1})Part(work,"Price board bracket",at+new Vector3(s*.44f,.12f,.42f),new(.055f,.065f,.86f),"Timber");
                var cartLabel=hall.GetComponentsInChildren<TextMesh>().First(t=>t.text.StartsWith("CART "));
                cartLabel.transform.position=cart.position+Vector3.back*.040f;
                // Suspend the cart card from a wall-mounted price rail.
                Beam(work,"Price board rail",at+new Vector3(-.65f,.12f,.82f),at+new Vector3(.65f,.12f,.82f),.075f,.09f,"Timber");
            }
            FinishFittings(work);
        }

        void FinishDisplays()
        {
            var yard=One("Rabbit yard carpentry");
            var roof=Group(yard,"Hayrack and feeder",Vector3.zero);
            var ridge=One("Hutch ridge");var centre=yard.InverseTransformPoint(ridge.position);
            ridge.GetComponent<Renderer>().enabled=false;
            foreach(var t in Named("Hutch tiles"))t.GetComponent<Renderer>().sharedMaterial=paints["Timber"];
            for(int s=-1;s<=1;s+=2){
                var a=centre+new Vector3(s*1.90f,-.40f,s*.98f);
                var b=centre+new Vector3(-s*1.90f,-.40f,s*.98f);
                RoofField(roof,a,b,centre+Vector3.right*(s*1.90f),centre-Vector3.right*(s*1.90f),.145f);
            }
            HipCaps(roof,centre+Vector3.left*1.90f,centre+Vector3.right*1.90f);
            var crib=centre+new Vector3(-1.02f,-1.50f,.19f);
            Part(roof,"Hay crib bottom",crib,new(.77f,.09f,.40f),"Timber");
            for(int j=0;j<7;j++){
                var at=crib+new Vector3(-.32f+.105f*j,0,-.12f);
                Beam(roof,"Hay crib stave",at,at+new Vector3(0,.37f,-.15f),.036f,.040f,"Timber");
                Beam(roof,"Stored hay",at+Vector3.forward*.12f,at+new Vector3(.065f,.41f+.06f*Mathf.Sin(j),.16f),.053f,.055f,"Ochre");
            }
            FinishFittings(roof);

            var table=One("Orchard packing bench");var harvest=Group(table,"Picking crates",Vector3.zero);
            foreach(var bottom in Named("Apple crate floor")){
                var at=bottom.position-Vector3.up*.13f;
                foreach(var plank in Named("Crate side").Concat(Named("Crate end")).Where(t=>(t.position-at).sqrMagnitude<.38f))
                    plank.GetComponent<Renderer>().enabled=false;
                bottom.GetComponent<Renderer>().enabled=false;
                SlattedBox(harvest,table.InverseTransformPoint(at),.77f,.42f,.64f);
            }
            FinishFittings(harvest);
            var hut=One("Mulberry treehouse");var fittings=Group(hut,"Lookout shutters",Vector3.zero);
            for(int s=-1;s<=1;s+=2){
                var shutter=Group(fittings,"Folded lookout shutter",new(s*2.44f,1.56f,-.97f));
                shutter.localRotation=Quaternion.Euler(0,s*90,0);
                for(int j=0;j<4;j++)Part(shutter,"Painted shutter board",new((j-1.5f)*.14f,0,0),new(.137f,1.04f,.055f),"Shutter");
                for(int j=-1;j<=1;j+=2)Part(shutter,"Forged hinge",new(0,j*.32f,.039f),new(.53f,.048f,.025f),"Iron");
                FinishFittings(shutter);
            }
        }

        void Lookout()
        {
            var hut=One("Mulberry treehouse");var fit=Group(hut,"Children’s lookout",Vector3.zero);
            // A light timber roof around the living trunk, with an open collar on its west edge.
            Drop(hut,"Roof");Drop(hut,"Roof batten");
            float Height(float z)=>2.61f+.14f*(z+.10f);
            void Shingles(float x0,float x1,float z0,float z1,int courses){
                for(int row=0;row<courses;row++){
                    float a=Mathf.Lerp(z0,z1,row/(float)courses),b=Mathf.Lerp(z0,z1,(row+1f)/courses);
                    float run=x0;int col=0;
                    while(run<x1-.012f){
                        float w=Mathf.Min(x1-run,(col==0 && row%2==1)?.18f:.37f+.04f*Mathf.Sin(row*3+col));
                        float z=(a+b)*.5f;
                        Part(fit,"Chestnut shake",new(run+w*.5f,Height(z)+.025f,z),new(w-.006f,.065f,(b-a)*1.025f+.029f),col%5==row%4?"Leather":"Timber")
                            .localRotation=Quaternion.Euler(-5.2f,0,0);
                        col++;run+=w;
                    }
                }
            }
            Shingles(-2.59f,2.59f,-2.26f,-1.44f,3);Shingles(-1.10f,2.59f,-1.44f,.32f,5);Shingles(-2.59f,2.59f,.32f,2.08f,5);
            for(int side=-1;side<=1;side+=2){
                var ramp=hut.Find("Walkway to the field");
                Vector3 RampPoint(float t)=>hut.InverseTransformPoint(ramp.TransformPoint(new(side*.48f,.50f,t)));
                for(int i=0;i<3;i++){
                    var a=RampPoint(-.45f+i*.45f);
                    Beam(fit,"Ramp stanchion",a,a+Vector3.up*.81f,.066f,.070f,"Timber");
                    if(i==2)break;
                    var b=RampPoint(i*.45f);
                    var knots=new[]{a+Vector3.up*.77f,(a+b)*.5f+Vector3.up*.69f,b+Vector3.up*.77f};
                    MountMesh(fit,"Hand rope",Vector3.zero,FarmPropMeshes.Tube("Hemp hand rope",knots,.023f),paints["Ochre"]);
                }
                var wall=Children(hut,"Side wall").Single(t=>Mathf.Sign(t.localPosition.x)==side);
                wall.GetComponent<Renderer>().sharedMaterial=paints["Timber"];
                for(int j=0;j<6;j++)
                    Part(fit,"Overlapping weatherboard",new(side*2.411f,.12f+j*.15f,0),new(.049f,.158f,3.77f),j%3==0?"Leather":"Timber");
                Part(fit,"Corner knee",new(side*1.98f,2.43f,1.84f),new(.096f,.79f,.12f),"Timber").localEulerAngles=new(0,0,-side*42);
            }
            // A sketch shelf beside the original tin leaves the story camera's central view open.
            Part(fit,"Drawing ledge",new(1.64f,.91f,-1.59f),new(.88f,.082f,.38f),"Timber");
            for(int j=0;j<3;j++)Part(fit,"Sketchbook page",new(1.62f,.964f+j*.008f,-1.62f),new(.41f,.010f,.23f),"Linen").localEulerAngles=new(0,j*3,0);
            Beam(fit,"Carpenter's pencil",new(1.49f,.998f,-1.58f),new(1.76f,.998f,-1.65f),.015f,.017f,"Ochre");
            FinishFittings(fit);
        }
    }
}
