using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        readonly Farmyard farm;
        readonly Transform[] original;
        readonly Dictionary<string,Material> paints;
        readonly FarmLanePainting lanes;
        readonly Mesh stone=FarmPropMeshes.Block("Split field limestone",.095f);
        readonly Mesh bale=FarmPropMeshes.Block("Pressed straw bundle",.034f);
        readonly Mesh fronds=FarmPropMeshes.Foliage("Divided kitchen foliage",11,.072f,.13f);
        readonly Mesh broadLeaves=FarmPropMeshes.Foliage("Woodland rosette",8,.18f,.10f);
        readonly Mesh rim=FarmPropMeshes.Turned("Banded wheel felloe",new(.35f,-.052f),new(.418f,-.052f),new(.426f,-.036f),
            new(.426f,.036f),new(.418f,.052f),new(.35f,.052f),new(.35f,-.052f));
        readonly Mesh pail=FarmPropMeshes.Turned("Rolled galvanized pail",new(.39f,-1),new(.40f,-1),new(.496f,.94f),
            new(.504f,1),new(.477f,1),new(.466f,.92f),new(.37f,-.88f),new(0,-.88f));
        FarmLandscape(Farmyard yard){
            farm=yard;original=farm.GetComponentsInChildren<Transform>(true);
            lanes=new FarmLanePainting(farm);
            paints=farm.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials)
                .Where(m=>m && m.name.StartsWith("Gouache / ")).GroupBy(m=>m.name.Substring(10)).ToDictionary(g=>g.Key,g=>g.First());
        }
        IEnumerable<Transform> Named(string name)=>original.Where(t=>t && t.name==name);
        Transform One(string name)=>Named(name).Single();
        static void Skin(Transform t,Mesh mesh)=>t.GetComponent<MeshFilter>().sharedMesh=mesh;
        static Transform Group(Transform parent,string name,Vector3 pos){
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        Transform Part(Transform parent,string name,Vector3 at,Vector3 size,string pigment,PrimitiveType shape=PrimitiveType.Cube){
            var o=GameObject.CreatePrimitive(shape);Object.DestroyImmediate(o.GetComponent<Collider>());
            var t=o.transform;t.SetParent(parent,false);o.name=name;t.localPosition=at;t.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=paints[pigment];return t;
        }
        Transform Beam(Transform parent,string name,Vector3 a,Vector3 b,float width,float depth,string pigment){
            var t=Part(parent,name,(a+b)*.5f,new(width,(b-a).magnitude,depth),pigment);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);return t;
        }
        static Transform[] Children(Transform t,string name)=>t.Cast<Transform>().Where(c=>c.name==name).ToArray();
        static void ReverseText(TextMesh front,Vector3 at,Quaternion rotation){
            var copy=Object.Instantiate(front.gameObject,front.transform.parent).GetComponent<TextMesh>();
            copy.name=front.name+" (reverse)";copy.transform.SetPositionAndRotation(at,rotation*Quaternion.Euler(0,180,0));
            copy.text=front.text.Replace("<","|").Replace(">","<").Replace("|",">");
        }

        internal static void Finish(Farmyard farm,string folder){
            var pass=new FarmLandscape(farm);
            pass.lanes.Bake(farm.Ground.GetComponent<Renderer>().sharedMaterial,folder);
            var oldLane=pass.Named("Farm lane").SingleOrDefault();
            if(oldLane){Skin(oldLane,Farmyard.PetrolYardMarks());oldLane.name="Petrol yard scuffs";}
            pass.Signs();pass.Treehouse();pass.Gardens();pass.Wagon();pass.HollowAndWall();pass.ClearRoads();
            pass.FinishDetails();
            pass.MeadowColours();
            pass.WorkingLandmarks();
        }

        void Signs(){
            var labels=farm.GetComponentsInChildren<TextMesh>(true);
            foreach(var pole in Named("Lane waypost").Concat(Named("Barn waypost")).Concat(Named("Rabbit road signpost"))){
                var size=pole.localScale;size.x=.105f;size.z=.080f;pole.localScale=size;
            }
            foreach(var board in Named("Direction board").Concat(Named("Barn fingerboard")).Concat(Named("Rabbit road fingerboard"))){
                var front=labels.OrderBy(l=>(l.transform.position-(board.position-board.forward*.07f)).sqrMagnitude).First();
                if(!labels.Any(l=>Vector3.Distance(l.transform.position,board.position+board.forward*.07f)<.04f))
                    ReverseText(front,board.position+board.forward*.078f,board.rotation);
                for(int s=-1;s<=1;s+=2)foreach(float z in new[]{-.53f,.53f})
                    Part(board,"Brass sign tack",new(s*.465f,.0f,z),new(.011f,.072f,.15f),"Brass",PrimitiveType.Sphere);
            }
            // Only posts that actually meet a rail belong along the starter paddock.
            var rails=Named("Fence").Select(t=>t.GetComponent<Renderer>().bounds).ToArray();
            foreach(var post in Named("Fence post")){
                if(!rails.Any(b=>b.SqrDistance(post.position)<.055f))Object.DestroyImmediate(post.gameObject);
            }
            foreach(var marker in Named("Leaf marker")){
                var root=marker.parent;var text=root.GetComponentInChildren<TextMesh>();
                string title=root.name.Replace(" crease","").ToUpperInvariant();
                marker.localScale=new(.68f,.27f,.073f);
                text.text=title;text.characterSize=.044f;text.transform.localPosition=marker.localPosition+Vector3.back*.044f;
                ReverseText(text,marker.position+marker.forward*.044f,marker.rotation);
                foreach(var mark in Children(root,"Chalk stitching")){
                    Skin(mark,stone);mark.localScale=new(.20f,.039f,.115f);mark.localPosition+=Vector3.down*.016f;
                    mark.localRotation=Quaternion.Euler(0,mark.GetSiblingIndex()*7,0);
                }
            }
            foreach(var stand in Named("Route marker")){
                var badge=stand.Find("Plaque");
                Part(badge,"Postal stripe",new(0,-.35f,.54f),new(.78f,.055f,.10f),"Linen");
                Part(badge,"Post horn medallion",new(0,.04f,.55f),new(.38f,.40f,.18f),"Brass",PrimitiveType.Sphere);
            }
        }

        void Treehouse(){
            var hut=One("Mulberry treehouse");
            var roof=hut.Find("Roof");roof.localEulerAngles=new(-8,0,0);roof.localPosition=new(0,2.61f,-.10f);
            roof.localScale=new(5.17f,.15f,4.35f);
            foreach(var batten in Children(hut,"Roof batten")){
                var p=batten.localPosition;p.y=2.71f;p.z=-.10f;batten.localPosition=p;
                batten.localEulerAngles=new(-8,0,0);batten.localScale=new(.054f,.045f,4.32f);
            }
            foreach(int s in new[]{-1,1}){
                Beam(hut,"Sawn sill beam",new(s*1.87f,-.26f,-1.90f),new(s*1.87f,-.26f,1.90f),.20f,.21f,"Timber");
                foreach(float z in new[]{-1.58f,1.50f}){
                    var foot=new Vector3(s*1.86f,-1.74f,z);
                    Part(hut,"Pier stone",foot+Vector3.up*.16f,new(.43f,.32f,.43f),"Paving");
                    Beam(hut,"Deck pier",foot+Vector3.up*.22f,new(s*1.86f,-.29f,z),.19f,.21f,"Timber");
                    Beam(hut,"Knee brace",new(s*1.86f,-.95f,z),new(s*1.22f,-.26f,z),.12f,.13f,"Timber");
                }
                foreach(float z in new[]{-1.78f,.2f,1.78f}){
                    float y=2.55f+z*.14f;
                    Beam(hut,"Window stud",new(s*2.32f,.94f,z),new(s*2.32f,y,z),.115f,.115f,"Timber");
                }
                Beam(hut,"Eave plate",new(s*2.34f,2.26f,-2.17f),new(s*2.34f,2.86f,1.99f),.13f,.15f,"Timber");
                Beam(hut,"Ramp stringer",new(s*1.02f,-.18f,1.88f),new(s*1.02f,-1.88f,5.09f),.12f,.15f,"Timber");
                Beam(hut,"Porch corner post",new(s*2.31f,-.1f,1.82f),new(s*2.31f,2.78f,1.82f),.14f,.14f,"Timber");
            }
            Beam(hut,"Front roof header",new(-2.52f,2.79f,1.90f),new(2.52f,2.79f,1.90f),.17f,.17f,"Timber");
            for(int i=0;i<9;i++){
                float x=-2.18f+i*.545f;
                Part(hut,"Rear wall batten",new(x,1.07f,-1.94f),new(.052f,2.14f,.046f),"Timber");
            }
            foreach(var wall in Children(hut,"Side wall"))for(int i=1;i<7;i++)
                Part(wall,"Cladding seam",new(Mathf.Sign(wall.localPosition.x)*.53f,0,i/7f-.5f),new(.16f,.97f,.009f),"Timber");
            var ramp=hut.Find("Walkway to the field");
            for(int i=0;i<10;i++)Part(ramp,"Tread batten",new(0,.54f,(i-4.5f)*.091f),new(.95f,.105f,.013f),"Timber");
            for(int i=0;i<3;i++){
                var start=new Vector3(-1.9f,1.36f,-.66f);
                Beam(hut,"Crown limb",start,start+new Vector3((i-1)*1.17f,1.94f,.77f-i*.54f),.21f,.24f,"Timber");
            }
        }

        void Gardens(){
            var patch=One("Rabbit Fold kitchen patch");
            for(int s=-1;s<=1;s+=2)
                Part(patch,"Bed end",new(s*1.42f,.14f,0),new(.066f,.25f,.94f),"Timber");
            int index=0;
            foreach(var top in Children(patch,"Carrot tops")){
                Skin(top,fronds);var p=top.localPosition;p.y=.205f;p.z+=.04f*Mathf.Sin(index*3.2f);top.localPosition=p;
                top.localRotation=Quaternion.Euler(0,index*137,0);
                top.localScale=new(.21f,.22f+.045f*Mathf.Cos(index++),.21f);
            }
            foreach(var root in Children(patch,"Carrot shoulder")){
                root.localPosition-=Vector3.up*.012f;root.localScale=new(.115f,.11f,.115f);
            }
            var house=One("Farmhouse");int i=0;
            foreach(var step in Children(house,"Garden flagstone").OrderByDescending(t=>t.localPosition.z)){
                Skin(step,stone);step.localScale=new(.98f,.085f,.59f);
                step.localEulerAngles=new(0,Mathf.Sin(i++*2.1f)*9,0);
            }
            foreach(var sage in Children(house,"Kitchen sage")){
                Skin(sage,broadLeaves);sage.localPosition-=Vector3.up*.11f;
                sage.localScale=new(.32f,.33f,.29f);sage.localEulerAngles=new(0,i++*137,0);
            }
            foreach(var bud in Children(house,"Marigold")){
                bud.localScale=new(.094f,.059f,.094f);bud.localPosition-=Vector3.up*.025f;
                for(int j=0;j<5;j++){
                    float a=j*Mathf.PI*.4f;
                    Part(bud,"Golden petal",new(Mathf.Cos(a)*.54f,0,Mathf.Sin(a)*.54f),new(.79f,.48f,.76f),"Ochre",PrimitiveType.Sphere);
                }
            }
            var roof=One("Rabbit shelter roof");roof.position+=Vector3.up*.31f;
            foreach(var post in Named("Shelter post")){post.position+=Vector3.up*.12f;post.localScale+=Vector3.up*.24f;}
            var sign=One("Hutch feeding sign");var letters=One("CLOVER   ·   0.01 CC / STEM");
            Vector3 shift=new(0,.105f,-.17f);sign.position+=shift;letters.position+=shift;
            foreach(int side in new[]{-1,1}){
                var at=sign.position+Vector3.right*(side*.83f);
                Beam(sign.parent,"Sign hanger",at+Vector3.up*.12f,at+new Vector3(0,.32f,.14f),.046f,.045f,"Timber");
            }
            foreach(var bucket in Named("Pail")){
                if(!bucket.parent.name.StartsWith("Rabbit's pail"))continue;
                Skin(bucket,pail);
                var baseGroup=bucket.parent;
                var bottom=baseGroup.Find("Dark interior");bottom.localPosition=Vector3.up*.064f;
                bottom.localScale=new(.47f,.007f,.47f);
                Vector3 last=new(-.30f,.39f,0);
                for(int j=1;j<=8;j++){
                    float a=j*Mathf.PI/8;
                    var next=new Vector3(-.30f*Mathf.Cos(a),.39f+.17f*Mathf.Sin(a),.20f*Mathf.Sin(a));
                    Beam(baseGroup,"Wire bail",last,next,.015f,.015f,"Iron");last=next;
                }
            }
            var verge=One("Living verges").GetComponent<MeshFilter>();
            var before=verge.sharedMesh;var verts=before.vertices;var tris=before.triangles;
            var keep=new List<int>(tris.Length);
            for(int j=0;j<tris.Length;j+=3){
                var at=verge.transform.TransformPoint((verts[tris[j]]+verts[tris[j+1]]+verts[tris[j+2]])/3);
                if(Mathf.Abs(at.x-patch.position.x)<1.51f && Mathf.Abs(at.z-patch.position.z)<.53f)continue;
                keep.Add(tris[j]);keep.Add(tris[j+1]);keep.Add(tris[j+2]);
            }
            var trimmed=Object.Instantiate(before);trimmed.name="Meadow margins outside the kitchen beds";
            trimmed.SetTriangles(keep,0);verge.sharedMesh=trimmed;
        }

        void Wagon(){
            var wagon=One("Long Meadow hay wagon");wagon.position+=new Vector3(.4f,0,-1.46f);wagon.localEulerAngles=new(0,-9,0);
            foreach(var wheel in Children(wagon,"Wagon wheel")){
                wheel.localScale=Vector3.one;wheel.localRotation=Quaternion.Euler(90,0,0);Skin(wheel,rim);
                var axle=wheel.localPosition;
                for(int j=0;j<8;j++){
                    float a=j*Mathf.PI*.25f;
                    Beam(wagon,"Ash spoke",axle,axle+new Vector3(.36f*Mathf.Sin(a),.36f*Mathf.Cos(a),0),.037f,.048f,"Timber");
                }
                Part(wagon,"Hub",axle,new(.145f,.11f,.145f),"Ochre",PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
            }
            foreach(int s in new[]{-1,1}){
                Beam(wagon,"Axle beam",new(s*1.08f,.42f,-.78f),new(s*1.08f,.42f,.78f),.14f,.14f,"Iron");
                Part(wagon,"Longitudinal frame",new(0,.55f,s*.48f),new(3.15f,.18f,.10f),"Timber");
                Beam(wagon,"Draw shaft",new(1.41f,.60f,s*.45f),new(3.03f,.25f,s*.31f),.087f,.087f,"Timber");
            }
            Beam(wagon,"Drawbar",new(2.95f,.26f,-.34f),new(2.95f,.26f,.34f),.080f,.080f,"Iron");
            foreach(var load in Children(wagon,"Bound hay"))Skin(load,bale);
            foreach(var tie in Children(wagon,"Hay twine")){
                var p=tie.localPosition;Object.DestroyImmediate(tie.gameObject);
                foreach(int s in new[]{-1,1})
                    Beam(wagon,"Binder twine",p+new Vector3(0,-.25f,s*.57f),p+new Vector3(0,.26f,s*.57f),.023f,.024f,"Leather");
                Beam(wagon,"Binder twine",p+new Vector3(0,.328f,-.51f),p+new Vector3(0,.328f,.51f),.023f,.023f,"Leather");
            }
            var rolls=Named("Hay bale").OrderBy(t=>t.position.x).ToArray();
            var rolled=FarmPropMeshes.Turned("Wound hay roll",new(0,-1),new(.44f,-1),new(.49f,-.94f),
                new(.5f,-.82f),new(.49f,-.55f),new(.5f,-.36f),new(.5f,.32f),new(.49f,.53f),new(.5f,.81f),new(.49f,.95f),new(.44f,1),new(0,1));
            var spiral=FarmPropMeshes.StrawSpiral();
            for(int j=0;j<rolls.Length;j++){
                var t=rolls[j];float x=j<4?166+(j%2)*2.32f:179+(j-4)*2.25f;
                float z=j<4?55.3f+j/2*2.04f:56.7f+.56f*Mathf.Sin(j*2);
                t.position=new(x,.88f,z);t.localEulerAngles=new(0,8+j%3*5,90);Skin(t,rolled);
                Skin(Part(t,"Wound straw",Vector3.zero,Vector3.one,"Timber"),spiral);
            }
        }

        void HollowAndWall(){
            var wall=One("The fallen wall");
            int index=0;
            foreach(var rock in Children(wall,"Mossy foundation").Concat(Children(wall,"Tumbled limestone"))){
                Skin(rock,stone);rock.localEulerAngles=new(index%3*3,index*19%34-17,index++%2*5);
                if(rock.name=="Mossy foundation"){
                    var m=Part(rock,"Moss cap",new(-.06f,.446f,.035f),new(.81f,.14f,.77f),"Orchard");Skin(m,stone);
                }
            }
            for(int side=-1;side<=1;side+=2){
                var at=new Vector3(side*1.57f,.18f,.21f);
                Skin(Part(wall,"Weathered end stone",at,new(.59f,.36f,.52f),"Paving"),stone);
                Skin(Part(wall,"Fern in the mortar",at+new Vector3(side*.19f,-.14f,-.16f),new(.29f,.31f,.24f),"Leaf"),fronds);
            }
            var hollow=One("Foxglove Hollow");var bushes=Children(hollow,"Foxglove hedge");
            for(int j=0;j<bushes.Length;j++){
                float a=j*2*Mathf.PI/bushes.Length;
                var t=bushes[j];
                t.localPosition=new(Mathf.Sin(a)*(7.15f+.72f*Mathf.Sin(a*3)),1.05f,Mathf.Cos(a)*(6.59f+.67f*Mathf.Cos(a*2)));
                t.localScale=new(3.0f,2.25f,1.55f);t.GetComponent<MeshRenderer>().enabled=false;
            }
            var bank=Group(hollow,"Blackthorn banks",Vector3.zero);bank.gameObject.AddComponent<MeshFilter>().sharedMesh=Farmyard.HollowBanks(bushes);
            bank.gameObject.AddComponent<MeshRenderer>().sharedMaterial=One("Living verges").GetComponent<Renderer>().sharedMaterial;
            var treeSource=Named("Tree crown").First();
            for(int j=0;j<5;j++){
                var at=bushes[(j*3+1)%bushes.Length].localPosition*1.20f;at.y=2.7f+.27f*(j%3);
                var t=Group(hollow,"Hollow hazel",at);t.localRotation=Quaternion.Euler(0,j*79,0);
                t.localScale=new(3.8f,at.y/1.15f,3.5f);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=treeSource.GetComponent<MeshFilter>().sharedMesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=treeSource.GetComponent<MeshRenderer>().sharedMaterial;
            }
            int n=0;
            foreach(var stalk in Children(hollow,"Wild foxglove")){
                var p=stalk.localPosition;float angle=n*2.4f;
                p.x=4.9f*Mathf.Cos(angle)+.6f*Mathf.Sin(n);p.z=4.5f*Mathf.Sin(angle);
                stalk.localPosition=p;stalk.localScale=Vector3.one*(.85f+.28f*(n++%3));
                Skin(Part(stalk,"Basal leaves",Vector3.zero,new(.34f,.29f,.34f),"Orchard"),broadLeaves);
                int j=0;
                foreach(var bell in Children(stalk,"Flower bell")){
                    bell.localEulerAngles=new(0,0,(j%2==0?1:-1)*28);
                    bell.localScale=new(.086f,.137f,.085f);j++;
                }
            }
            var stile=One("Hollow return stile");
            for(int s=-1;s<=1;s+=2){
                Beam(stile,"Stile leg",new(.57f*s,0,.06f),new(.57f*s,.68f,.03f),.13f,.13f,"Timber");
                Beam(stile,"Hand rail",new(.69f*s,.01f,.21f),new(.69f*s,1.18f,.21f),.082f,.082f,"Timber");
            }
            var board=stile.Find("Return board");var label=stile.GetComponentInChildren<TextMesh>();
            ReverseText(label,board.position+board.forward*.065f,board.rotation);
            stile.Find("Waypost").localPosition+=Vector3.down*.32f;
        }

        void FinishDetails(){
            foreach(var marker in Named("Leaf marker")){
                foreach(var label in marker.parent.GetComponentsInChildren<TextMesh>())label.characterSize=.022f;
                foreach(var slab in Children(marker.parent,"Chalk stitching"))
                    slab.GetComponent<Renderer>().sharedMaterial=paints["Paving"];
            }
            // One destination at the fork, followed by a second sign at the rabbit yard itself.
            foreach(var t in original.Where(t=>t && Mathf.Abs(t.position.x-11)<.02f && Mathf.Abs(t.position.z+16)<.10f)){
                if(Mathf.Abs(t.position.y-1.18f)<.02f && (t.name=="Direction board" || t.GetComponent<TextMesh>()))
                    Object.DestroyImmediate(t.gameObject);
            }
            // Both faces of this fingerboard and its post move together onto the shoulder.
            var barn=One("Barn fingerboard");var stake=One("Barn waypost");
            var delta=new Vector3(-1.10f,0,.75f);
            foreach(var label in farm.GetComponentsInChildren<TextMesh>(true))
                if(Vector3.Distance(label.transform.position,barn.position)<.16f)label.transform.position+=delta;
            barn.position+=delta;stake.position+=delta;

            var hut=One("Mulberry treehouse");
            foreach(var seam in Children(hut,"Plank seam")){
                seam.localPosition+=Vector3.up*.009f;seam.localScale=new(.012f,.012f,3.72f);
            }
            var shelter=One("Rabbit shelter roof");
            for(int j=-3;j<=3;j++)Part(shelter,"Roof cover strip",new(j*.14f,.53f,0),new(.012f,.30f,1.0f),"Tile");
            var back=One("Rabbit shelter back");
            for(int j=-3;j<=3;j++)Part(back,"Backboard joint",new(j*.13f,0,-.535f),new(.008f,.96f,.09f),"Timber");
            var wall=One("The fallen wall");
            foreach(var t in Children(wall,"Tumbled limestone"))t.GetComponent<Renderer>().sharedMaterial=paints["Paving"];
            for(int s=-1;s<=1;s+=2){
                // Unbroken dry-stone ends frame the three movable stones in the breach.
                for(int j=0;j<3;j++){
                    float x=s*(1.97f+j*.47f),z=.27f+j*.073f;
                    var foot=Part(wall,"Foundation course",new(x,.14f,z),new(.59f,.32f,.48f),"Paving");
                    Skin(foot,stone);foot.localEulerAngles=new(1,j*11*s,4*s);
                    if(j==2)continue;
                    var cap=Part(wall,"Lichen capstone",new(x-s*.14f,.385f,z),new(.62f,.19f,.43f),"Iron");
                    Skin(cap,stone);cap.localEulerAngles=new(3,-j*15*s,5*s);
                }
            }
            var hollow=One("Foxglove Hollow");
            Vector3[] clumps={new(-3.3f,0,-1.4f),new(-1.9f,0,3.5f),new(3.6f,0,2.7f),new(3.9f,0,-.2f)};
            int i=0;
            foreach(var stem in Children(hollow,"Wild foxglove")){
                float a=i*2.40f, spread=.38f+.26f*(i%4);
                stem.localPosition=clumps[i%4]+new Vector3(Mathf.Sin(a)*spread,0,Mathf.Cos(a)*spread);
                stem.localEulerAngles=new(0,i*123,Mathf.Sin(a)*5);i++;
            }
            var log=Beam(hollow,"Fallen hazel",new(-4.6f,.24f,.6f),new(-2.4f,.15f,1.86f),.36f,.32f,"Timber");
            Skin(log,stone);
            Beam(hollow,"Broken branch",new(-3.4f,.23f,1.27f),new(-3.24f,.56f,1.51f),.083f,.09f,"Timber");
            var wagon=One("Long Meadow hay wagon");
            foreach(var tie in Children(wagon,"Binder twine")){
                var p=tie.localPosition;
                // Follow the rounded edge at the shoulder of each square bale.
                if(Mathf.Abs(p.z)<.1f){
                    for(int s=-1;s<=1;s+=2)
                        Beam(wagon,"Binding shoulder",p+new Vector3(0,0,s*.51f),p+new Vector3(0,-.068f,s*.57f),.023f,.023f,"Leather");
                }else tie.localPosition+=Vector3.forward*(Mathf.Sign(p.z)*.024f);
            }
            var rolls=Named("Hay bale").OrderBy(t=>t.position.x).ThenBy(t=>t.position.z).ToArray();
            Vector3[] stored={new(168,.89f,55.8f),new(168,.89f,57.61f),new(168,2.43f,56.7f),
                new(170.18f,.89f,56.5f),new(179,.89f,56.6f),new(181.13f,.89f,56.88f),new(180.34f,.89f,54.86f)};
            for(int j=0;j<rolls.Length;j++){
                rolls[j].position=stored[j];rolls[j].localEulerAngles=new(0,j<3?0:7*j,90);
            }
        }

        void ClearRoads(){
            var trees=original.Where(t=>t && t.GetComponent<MeshFilter>() && t.GetComponent<MeshFilter>().sharedMesh &&
                (t.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Orchard boughs") || t.name=="Valley poplar")).ToArray();
            var plots=farm.Field.Meadows.Parcels;
            foreach(var tree in trees){
                var at=tree.position;
                if(lanes.Clearance(at)>.68f)continue;
                // Try the closest free shoulder, excluding entrances and cultivated ground.
                bool placed=false;
                for(int ring=1;ring<=16 && !placed;ring++)for(int angle=0;angle<24;angle++){
                    float a=angle*Mathf.PI/12;
                    var p=at+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(ring*.52f);
                    if(lanes.Clearance(p)<1.05f || plots.Any(q=>q.Bounds.Contains(new Vector2(p.x,p.z)) ||
                        Vector2.Distance(new(q.Entrance.x,q.Entrance.z),new(p.x,p.z))<4.6f))continue;
                    if(trees.Any(t=>t!=tree && Vector2.Distance(new(t.position.x,t.position.z),new(p.x,p.z))<1.75f))continue;
                    tree.position=p;placed=true;break;
                }
                if(!placed)Debug.LogWarning("Check clearance for "+tree.name+" at "+at);
            }
        }

        void MeadowColours(){
            var bells=FarmPropMeshes.Turned("Nodding foxglove corolla",new(.105f,-.39f),new(.18f,-.33f),
                new(.31f,-.21f),new(.43f,.10f),new(.49f,.27f),new(.43f,.33f),new(.38f,.27f),new(.27f,.01f),new(.11f,-.24f));
            var rose=new Material(paints["Linen"]){name="Foxglove rose",color=new Color32(189,119,153,255)};
            var straw=new Material(paints["Ochre"]){name="Sun-dried hay bindings",color=new Color32(218,181,123,255)};
            foreach(var bloom in Named("Flower bell")){
                int j=bloom.GetSiblingIndex();Skin(bloom,bells);
                bloom.GetComponent<Renderer>().sharedMaterial=rose;
                bloom.localRotation=Quaternion.Euler(55,j*137,120);
                bloom.localScale=new(.115f,.17f,.115f);
            }
            foreach(var roll in Named("Hay bale"))
                roll.Find("Wound straw").GetComponent<Renderer>().sharedMaterial=straw;
        }
    }
}
