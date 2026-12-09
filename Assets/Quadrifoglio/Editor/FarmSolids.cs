using UnityEngine;

namespace Quadrifoglio.Editor
{
    // Author collision after the landscape is baked. A batch can span both sides of a
    // road, so a single bounding box for a batch would close the road between them.
    internal static class FarmSolids
    {
        internal static void Apply(Farmyard farm)
        {
            foreach(var part in farm.GetComponentsInChildren<Transform>(true)){
                switch(part.name){
                    case "Tractor and silage trailer":
                        ParkedBody(part,new(0,.77f,.17f),new(1.04f,.86f,2.56f));break;
                    case "Sickle-bar mower":
                        ParkedBody(part,new(0,.56f,.01f),new(.91f,.68f,.91f));break;
                    case "Brookside racing special":
                        ParkedBody(part,new(0,.66f,0),new(1.09f,.76f,3.22f));break;
                    case "Ada":case "The restorer":
                        Capsule(part,new(0,.84f,0),.205f,1.68f);break;
                }
                if(!part.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh ||
                    !part.TryGetComponent<MeshRenderer>(out var r) || !r.enabled)continue;
                var mesh=f.sharedMesh;
                if(mesh.name.StartsWith("Orchard boughs ")){
                    Capsule(part,new(-.006f,-.73f,0),.065f,.92f);continue;
                }
                if(mesh.name=="Lombardy poplar"){
                    Capsule(part,new(.028f,1.25f,0),.143f,2.5f);continue;
                }
                string owner=part.parent.name;
                if(owner=="Italian coachwork" && part.parent.parent.name=="Brookside racing special" &&
                    part.name=="Gouache · Ink"){Surface(f);continue;} // Four separate tyres in this static batch.
                if(part.name=="Wheel" && owner is ("Sickle-bar mower" or "Tractor and silage trailer" or "Steering knuckle" or "Trailer hitch")){
                    if(!HasSolid(part))part.gameObject.AddComponent<MeshCollider>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
                    continue;
                }
                // Static, disconnected pieces keep the gaps of the source mesh: primarily
                // tree trunks, vineyard posts, stone walls, roof decks and bench frames.
                if(Compound(owner,part.name)){
                    Surface(f);continue;
                }
                switch(part.name){
                    case "Mill tower":case "Stone mill footing":case "Millstone":case "Rain barrel":
                    case "Terracotta orcio":case "Flour sack":case "Coopered barrel":case "Wagon wheel":
                    case "Hay bale":case "Bound hay":case "Fallen hazel":case "Hedgerows of the valley":
                    case "Mossy foundation":case "Tumbled limestone":case "Foundation course":
                    case "Brook stone":case "Lichen capstone":case "Front stoop":case "Worn doorstep":
                        Surface(f);break;
                    case "Fence post":case "Paddock post":case "Deck pier":case "Porch corner post":
                    case "Porch column":case "Hutch floor":case "Hutch siding":case "Hutch divider":
                    case "Hutch side":case "Hutch upright":case "Hutch tiles":case "Rabbit hutch back":
                    case "Rabbit shelter back":case "Rabbit shelter roof":case "Shelter post":case "Shelter cheek":
                    case "Rabbit run ramp":case "Nest landing":case "Feeding rail post":case "Ladder upright":
                    case "Ladder rung":case "Press upright":case "Press bed":case "Press crossbeam":
                    case "Crate bottom":case "Crate slat":case "Press basket stave":case "Hay wagon bed":
                    case "Lower shelf":case "Workbench":case "Bench front leg":case "Weathered pigeonholes":
                    case "Window box":case "Herb bed":case "Cast iron plinth":case "Meter housing":
                    case "Pump skirt":case "Terracotta bed edging":case "Cutter rail":
                        Box(f);break;
                    case "Seat":case "Back rail":
                        if(owner=="Waiting bench")Box(f);break;
                    case "Trestle":case "Boards":
                        if(owner is "Post desk" or "Coachbuilder's bench")Box(f);break;
                    case "Post":
                        if(owner is "Miller's mailbox" or "Forgotten post")Box(f);break;
                    case "Tool stand":case "Shelf":
                        if(owner is "Brush cutter display" or "Fuel can for sale" or "Can carrier for sale")Box(f);break;
                }
            }
        }

        static bool Compound(string owner,string name)
        {
            if(owner=="Podere San Luca")return name is "Gouache / Timber landscape" or
                "Gouache / Paving landscape" or "Gouache / Plaster landscape";
            if(owner.StartsWith("Muretto del ") || owner=="Chestnut posts and training wire")return true;
            if(owner is "Chestnut door" or "Children’s lookout" or "Shepherd's field shelter" or "Fruit packer's trestle"
                or "Picking crates" or "Workshop trestle" or "Hayrack and feeder" or "Rabbit house doors and racks"
                or "Rounded ridge" or "Hay rack and brake" or "Miller's spare runner stone" or "Enzo's straw shelter")
                return name.EndsWith("/ Timber") || name.EndsWith("/ Shutter") || name.EndsWith("/ Paving") || name.EndsWith("/ Tile");
            return false;
        }

        static bool HasSolid(Transform part)
        {
            foreach(var c in part.GetComponents<Collider>())if(c.enabled && !c.isTrigger)return true;
            return false;
        }
        static void ParkedBody(Transform part,Vector3 center,Vector3 size)
        {
            if(HasSolid(part))return;
            var c=part.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;
        }
        static void Box(MeshFilter f)=>ParkedBody(f.transform,f.sharedMesh.bounds.center,f.sharedMesh.bounds.size);
        static void Capsule(Transform part,Vector3 center,float radius,float height)
        {
            if(HasSolid(part))return;
            var c=part.gameObject.AddComponent<CapsuleCollider>();c.center=center;c.radius=radius;c.height=height;
        }
        static void Surface(MeshFilter f)
        {
            if(!HasSolid(f.transform))f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        }
    }
}
