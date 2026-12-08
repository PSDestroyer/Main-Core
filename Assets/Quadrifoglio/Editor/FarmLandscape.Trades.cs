using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void VillageTrades(Farmyard yard)
        {
            if(yard.transform.Find("Lorenzo's coach house"))return;
            var village=new FarmLandscape(yard);
            village.CoachHouse();
            village.SortingLodge();
            village.MillPostbox();
            village.Cartwright();
        }

        // Combine only the newly modelled fittings. Working hinges and hit targets stay on their own pivots.
        void FinishFittings(Transform root)
        {
            var pieces=root.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()).ToArray();
            foreach(var group in pieces.GroupBy(t=>t.GetComponent<Renderer>().sharedMaterial)){
                var mesh=new Mesh{name=root.name+" · "+group.Key.name};
                var parts=group.Select(t=>new CombineInstance{mesh=t.GetComponent<MeshFilter>().sharedMesh,
                    transform=root.worldToLocalMatrix*t.localToWorldMatrix}).ToArray();
                mesh.CombineMeshes(parts);
                MountMesh(root,mesh.name,Vector3.zero,mesh,group.Key);
            }
            foreach(var piece in pieces)Object.DestroyImmediate(piece.gameObject);
        }

        void SolidWall(Transform room,string name,Vector3 at,Vector3 size,string paint)
        {
            Part(room,name,at,size,paint);
            var solid=room.gameObject.AddComponent<BoxCollider>();
            solid.center=at;solid.size=size;
        }

        void ClayRoof(Transform room,float width,float depth,float eave,float rise,bool gableTie=true)
        {
            float x=width*.5f,z=depth*.5f;
            float slope=Mathf.Atan2(rise,z)*Mathf.Rad2Deg;
            float length=Mathf.Sqrt(z*z+rise*rise);
            // Each overlapping course has alternating rounded caps and valleys, with a visible drip edge.
            int courses=Mathf.CeilToInt(length/.37f),tiles=Mathf.CeilToInt(width/.24f),segmentsPerTile=width>12?4:6,columns=tiles*segmentsPerTile;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            foreach(int side in new[]{-1,1}){
                Part(room,"Chestnut roof decking",new(0,eave+rise*.5f,side*z*.5f),new(width,.11f,length),"Timber")
                    .localRotation=Quaternion.Euler(side*slope,0,0);
                for(int row=0;row<courses;row++){
                    int begin=vertices.Count;
                    for(int edge=0;edge<3;edge++)for(int i=0;i<=columns;i++){
                        float t=(row+(edge==0?0:1))/(float)courses;
                        float u=i/(float)columns;
                        float crown=.047f*(1+Mathf.Cos(i*(2*Mathf.PI/segmentsPerTile)))*.5f;
                        vertices.Add(new(Mathf.Lerp(-x,x,u),eave+rise*(1-t)+.066f+crown+(edge==1?.024f:0),side*z*t));
                        uv.Add(new(u*width,t*length));
                        if(edge==0 || i==0)continue;
                        int d=begin+edge*(columns+1)+i,c=d-1,b=d-columns-1,a=b-1;
                        if(side>0)triangles.AddRange(new[]{a,c,b,b,c,d});else triangles.AddRange(new[]{a,b,c,b,d,c});
                    }
                }
                Part(room,"Fascia",new(0,eave-.065f,side*z),new(width,.14f,.10f),"Timber");
            }
            var roof=new Mesh{name="Interlocking terracotta courses"};
            roof.SetVertices(vertices);roof.SetUVs(0,uv);roof.SetTriangles(triangles,0);roof.RecalculateNormals();
            MountMesh(room,"Clay roof",Vector3.zero,roof,paints["Tile"]);
            for(int i=0;i<Mathf.CeilToInt(width/.53f);i++){
                float n=Mathf.Ceil(width/.53f);
                var cap=Disc(room,"Ridge coppo",new(-x+width*(i+.5f)/n,eave+rise+.082f,0),.105f,width/n+.018f,"Tile");
                cap.localEulerAngles=new(0,0,90);
            }
            for(int s=-1;s<=1;s+=2){
                float gable=s*(x-.18f);
                for(int i=-1;i<=1;i+=2)
                    Beam(room,"Gable rafter",new(gable,eave-.05f,i*z),new(gable,eave+rise-.04f,0),.14f,.14f,"Timber");
                if(!gableTie)continue;
                Beam(room,"Tie beam",new(gable,eave-.08f,-z),new(gable,eave-.08f,z),.12f,.13f,"Timber");
                Beam(room,"King post",new(gable,eave-.08f,0),new(gable,eave+rise-.045f,0),.12f,.13f,"Timber");
            }
        }

        void Casement(Transform room,Vector3 at,float width,float height)
        {
            Part(room,"Recessed casement",at,new(width+.12f,height+.12f,.095f),"Timber");
            Part(room,"Blue glass",at+Vector3.back*.051f,new(width,height,.028f),"Glass");
            for(int i=-1;i<=1;i++)Part(room,"Painted glazing bar",at+new Vector3(width*i*.47f,0,-.081f),new(.037f,height,.033f),"Linen");
            Part(room,"Meeting rail",at+Vector3.back*.083f,new(width,.04f,.034f),"Linen");
            Part(room,"Stone sill",at+new Vector3(0,-height*.5f-.076f,-.026f),new(width+.23f,.093f,.22f),"Paving");
        }

        void CoachHouse()
        {
            var car=One("Brookside racing special");
            var room=Group(farm.transform,"Lorenzo's coach house",car.position+new Vector3(.57f,0,-.30f));
            const float side=3.95f, back=1.99f, front=-2.05f, eave=2.82f;
            SolidWall(room,"Limewashed rear wall",new(0,1.34f,back),new(7.92f,2.68f,.18f),"Plaster");
            Part(room,"Limestone plinth",new(0,.17f,back-.064f),new(7.94f,.34f,.19f),"Paving");
            Part(room,"Service floor",new(0,.006f,-.04f),new(7.87f,.028f,4.04f),"Paving");
            for(int s=-1;s<=1;s+=2){
                SolidWall(room,"Return wall",new(s*side,1.34f,.49f),new(.16f,2.68f,3.07f),"Plaster");
                SolidWall(room,"Door jamb",new(s*side,1.37f,front),new(.19f,2.74f,.20f),"Timber");
                Part(room,"Folded workshop door",new(s*(side-.14f),1.26f,front+.63f),new(.13f,2.48f,1.15f),"Shutter");
                for(int j=0;j<8;j++)Part(room,"Door tongue",new(s*(side-.216f),1.25f,front+.14f+j*.14f),new(.021f,2.44f,.019f),"Enamel");
                foreach(float h in new[]{.41f,1.95f})
                    Part(room,"Forged door strap",new(s*(side-.237f),h,front+.62f),new(.027f,.070f,1.10f),"Iron");
                Beam(room,"Portal brace",new(s*side,2.10f,front),new(s*(side-.62f),2.69f,front),.13f,.14f,"Timber");
                Casement(room,new(s*2.57f,1.68f,back-.123f),1.34f,.82f);
            }
            Part(room,"Portal beam",new(0,2.69f,front),new(8.14f,.22f,.24f),"Timber");
            ClayRoof(room,8.46f,4.64f,eave,.89f);
            // Hang the tools over a shallow bench, leaving the transfer press and photograph sightline open.
            Part(room,"Oiled worktop",new(0,.87f,1.56f),new(2.65f,.11f,.56f),"Timber");
            for(int s=-1;s<=1;s+=2)Part(room,"Bench foot",new(s*1.08f,.43f,1.55f),new(.13f,.86f,.42f),"Iron");
            Part(room,"Tool rack",new(0,1.60f,1.84f),new(2.43f,.70f,.09f),"Leather");
            for(int i=0;i<5;i++){
                float x=(i-2)*.34f,h=1.41f+i%3*.055f;
                Beam(room,"Spanner shank",new(x,h,1.761f),new(x,1.78f,1.761f),.043f,.039f,"Iron");
                for(int jaw=-1;jaw<=1;jaw+=2)Beam(room,"Open jaw",new(x,1.77f,1.76f),new(x+jaw*.07f,1.85f,1.76f),.043f,.047f,"Iron");
            }
            Part(room,"Vice pedestal",new(-.9f,.987f,1.51f),new(.28f,.15f,.24f),"Shutter");
            for(int j=0;j<2;j++)Part(room,"Vice jaw",new(-.9f,1.093f,1.40f+j*.14f),new(.29f,.09f,.07f),"Iron");
            FinishFittings(room);
        }

        void SortingLodge()
        {
            var nook=One("Old sorting nook");
            var room=Group(nook.parent,"Ada's sorting lodge",nook.localPosition+new Vector3(.61f,0,-.56f));
            SolidWall(room,"Ochre limewash",new(0,1.18f,1.04f),new(3.53f,2.36f,.16f),"Plaster");
            SolidWall(room,"West gable wall",new(-1.72f,1.18f,.31f),new(.15f,2.36f,1.53f),"Plaster");
            SolidWall(room,"Parcel wall",new(1.72f,.48f,.31f),new(.15f,.96f,1.53f),"Plaster");
            Part(room,"Flagstone floor",new(0,.009f,-.06f),new(3.48f,.026f,2.32f),"Paving");
            for(int s=-1;s<=1;s+=2){
                SolidWall(room,"Chestnut porch post",new(s*1.72f,1.21f,-1.27f),new(.14f,2.42f,.14f),"Timber");
                Part(room,"Chamfered stone shoe",new(s*1.72f,.16f,-1.27f),new(.27f,.32f,.27f),"Paving");
                Beam(room,"Porch knee",new(s*1.72f,1.87f,-1.27f),new(s*1.31f,2.31f,-1.27f),.10f,.11f,"Timber");
            }
            Part(room,"Office lintel",new(0,2.33f,-1.27f),new(3.65f,.17f,.17f),"Timber");
            ClayRoof(room,3.98f,3.10f,2.45f,.65f);
            var shelf=nook.Find("Weathered pigeonholes");
            // Fill selected compartments with tied bundles; the front counter remains usable.
            for(int j=0;j<3;j++)for(int i=0;i<3;i++){
                if((j+i)%3==2)continue;
                Vector3 bundle=room.InverseTransformPoint(nook.TransformPoint(new(-.14f+i*.77f,.82f+j*.36f,.038f)));
                float thick=.045f+(i+j)%3*.027f;
                Part(room,"Sorted letters",bundle,new(.36f,thick,.22f),"Linen").localEulerAngles=new(0,6*(i-j),0);
                Part(room,"Paper band",bundle+Vector3.up*.003f,new(.044f,thick+.01f,.229f),"Ochre");
            }
            Part(room,"Cabinet crown",room.InverseTransformPoint(shelf.position)+new Vector3(0,.88f,-.037f),new(2.64f,.09f,.25f),"Shutter");
            var desk=One("Post desk");var stamp=room.InverseTransformPoint(desk.TransformPoint(new(-.30f,.875f,.11f)));
            Disc(room,"Date stamp base",stamp,.066f,.025f,"Iron");
            Disc(room,"Stamp neck",stamp+Vector3.up*.045f,.025f,.08f,"Brass");
            Part(room,"Stamp handle",stamp+Vector3.up*.102f,new(.087f,.079f,.082f),"Leather",PrimitiveType.Sphere);
            foreach(var tree in Named("Kitchen orchard")){
                Vector3 away=tree.position-room.position;away.y=0;
                tree.position+=away.normalized*.95f;
            }
            FinishFittings(room);
        }

        // A barrel-vaulted sheet-metal shell with closed end faces.
        Mesh LetterChest()
        {
            var outline=new List<Vector2>{new(-.5f,0),new(.5f,0)};
            for(int i=0;i<=18;i++){
                float angle=Mathf.PI*i/18;
                outline.Add(new(.5f*Mathf.Cos(angle),.69f+.31f*Mathf.Sin(angle)));
            }
            var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            void Triangle(Vector3 a,Vector3 b,Vector3 c){
                int k=v.Count;v.Add(a);v.Add(b);v.Add(c);
                foreach(var p in new[]{a,b,c})uv.Add(new(p.x+p.z,p.y));
                faces.Add(k);faces.Add(k+1);faces.Add(k+2);
            }
            for(int j=0;j<outline.Count;j++){
                Vector2 p=outline[j],q=outline[(j+1)%outline.Count];
                Vector3 a=new(p.x,p.y,-.5f),b=new(q.x,q.y,-.5f),c=new(q.x,q.y,.5f),d=new(p.x,p.y,.5f);
                Triangle(a,b,c);Triangle(a,c,d);
                Triangle(new(0,.48f,-.5f),b,a);Triangle(new(0,.48f,.5f),d,c);
            }
            var mesh=new Mesh{name="Arched postal casting"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();return mesh;
        }

        void MillPostbox()
        {
            var box=One("Miller's mailbox");
            var casework=Group(box,"Mill collection box",Vector3.zero);
            var shell=LetterChest();
            void Casting(Vector3 at,Vector3 size,string material){
                MountMesh(casework,"Postal casting",at,shell,paints[material]).localScale=size;
            }
            box.Find("Box").GetComponent<Renderer>().enabled=false;
            box.Find("Slot").GetComponent<Renderer>().enabled=false;
            Casting(new(0,.945f,0),new(.53f,.52f,.68f),"Tile");
            Casting(new(0,.949f,-.350f),new(.538f,.519f,.026f),"Brass");
            Casting(new(0,.96f,-.368f),new(.503f,.492f,.024f),"Tile");
            Casting(new(0,.946f,.315f),new(.537f,.525f,.025f),"Leather");
            Part(casework,"Letter opening",new(0,1.278f,-.384f),new(.37f,.053f,.019f),"Ink");
            Part(casework,"Rain lip",new(0,1.319f,-.400f),new(.406f,.030f,.069f),"Brass").localEulerAngles=new(-10,0,0);
            Part(casework,"Envelope seal",new(0,1.158f,-.39f),new(.177f,.087f,.019f),"Linen");
            for(int s=-1;s<=1;s+=2){
                Beam(casework,"Envelope fold",new(s*.084f,1.195f,-.403f),new(0,1.15f,-.403f),.008f,.009f,"Leather");
                Part(casework,"Strap hinge",new(s*.162f,.983f,-.39f),new(.071f,.044f,.028f),"Iron");
                Beam(casework,"Knee under postbox",new(0,.69f,s*.045f),new(0,.925f,s*.255f),.060f,.064f,"Timber");
            }
            var escutcheon=Disc(casework,"Lock escutcheon",new(.178f,1.12f,-.397f),.031f,.023f,"Brass");
            escutcheon.localEulerAngles=new(90,0,0);
            Part(casework,"Keyway",new(.178f,1.12f,-.411f),new(.009f,.025f,.006f),"Ink");
            Part(casework,"Mounting shoe",new(0,.929f,0),new(.40f,.049f,.57f),"Iron");
            var shoe=Part(casework,"Cut stone foot",new(0,.12f,0),new(.33f,.24f,.37f),"Paving");Skin(shoe,stone);
            var flag=box.Find("Mail flag");
            var pin=Disc(casework,"Indicator spindle",flag.localPosition,.043f,.079f,"Brass");pin.localEulerAngles=new(0,0,90);
            var vane=flag.Find("Flag");vane.GetComponent<Renderer>().sharedMaterial=paints["Shutter"];
            var flash=Part(flag,"Copper flag tip",new(.025f,.32f,-.152f),new(.013f,.112f,.025f),"Brass");
            flash.localRotation=Quaternion.identity;
            FinishFittings(casework);
        }

        void Cartwright()
        {
            var cart=One("Fodder cart");
            var tub=Group(cart,"Fodder cart joinery",Vector3.zero);
            var gate=cart.Find("Tailgate hinge");
            var moving=Group(gate,"Handcart gate boards",Vector3.zero);
            foreach(var board in Children(cart,"Sideboard").Concat(Children(cart,"End board")).Concat(Children(gate,"End board")))
                board.GetComponent<Renderer>().enabled=false;
            for(int k=0;k<4;k++){
                float y=.501f+k*.108f;
                string wood=k==1?"Leather":"Timber";
                foreach(int side in new[]{-1,1})
                    Part(tub,"Chestnut side plank",new(side*.451f,y,0),new(.074f,.102f,1.11f),wood);
                Part(tub,"Headboard plank",new(0,y,-.522f),new(.85f,.102f,.061f),wood);
                Part(moving,"Tail plank",new(0,y-.455f,0),new(.85f,.102f,.060f),wood);
            }
            for(int s=-1;s<=1;s+=2){
                Beam(tub,"Axle hanger",new(s*.33f,.45f,-.29f),new(s*.39f,.32f,0),.049f,.053f,"Iron");
                Beam(tub,"Axle hanger",new(s*.39f,.32f,0),new(s*.33f,.45f,.29f),.049f,.053f,"Iron");
                for(int j=-1;j<=1;j++)foreach(float y in new[]{.54f,.846f})
                    Part(tub,"Carriage bolt",new(s*.513f,y,j*.43f),new(.022f,.031f,.031f),"Iron",PrimitiveType.Sphere);
                Part(tub,"Forged handle socket",new(s*.34f,.679f,-.595f),new(.093f,.089f,.17f),"Iron");
                Part(moving,"Gate corner shoe",new(s*.39f,.405f,.031f),new(.071f,.064f,.026f),"Iron");
            }
            FinishFittings(tub);FinishFittings(moving);
            SilageBody();
            var wagon=One("Long Meadow hay wagon");
            var rack=Group(wagon,"Hay rack and brake",Vector3.zero);
            for(int s=-1;s<=1;s+=2){
                float x=1.54f*s;
                for(int z=-1;z<=1;z+=2){
                    Beam(rack,"Flared ash standard",new(x,.68f,z*.56f),new(x+s*.14f,1.74f,z*.77f),.073f,.078f,"Timber");
                    Part(rack,"Stake socket",new(x,.79f,z*.60f),new(.11f,.19f,.13f),"Iron");
                }
                for(int k=0;k<3;k++){
                    float t=(k+1)*.30f;
                    Beam(rack,"Hay ladder rung",new(x+s*.14f*t,.68f+1.06f*t,-.56f-.21f*t),new(x+s*.14f*t,.68f+1.06f*t,.56f+.21f*t),.056f,.062f,"Ochre");
                }
            }
            Beam(rack,"Parking brake lever",new(-1.08f,.50f,-.79f),new(-.66f,1.23f,-.83f),.052f,.054f,"Iron");
            Beam(rack,"Brake grip",new(-.70f,1.17f,-.83f),new(-.59f,1.33f,-.83f),.067f,.065f,"Leather");
            FinishFittings(rack);
        }

        void SilageBody()
        {
            var hitch=One("Trailer hitch");
            var bed=hitch.Find("Trailer bed").localPosition;
            var body=Group(hitch,"Silage running gear",bed);
            var rear=Group(hitch.Find("Trailer gate"),"Drop gate fittings",Vector3.zero);
            for(int s=-1;s<=1;s+=2){
                float x=s*.873f;
                for(int bay=0;bay<2;bay++){
                    float z=bay==0?-.49f:.49f;
                    foreach(float h in new[]{.16f,.57f})
                        Part(body,"Pressed panel bead",new(x,h,z),new(.025f,.037f,.77f),"Tile");
                    Beam(body,"Diagonal pressing",new(x,.165f,z-.35f),new(x,.56f,z+.35f),.034f,.033f,"Tile");
                }
                foreach(float z in new[]{-.98f,0,.98f})foreach(float h in new[]{.10f,.65f})
                    Part(body,"Stake rivet",new(s*.895f,h,z),new(.023f,.038f,.038f),"Iron",PrimitiveType.Sphere);
                // Laminated springs are attached to the carriage, clear of the rotating wheels.
                for(int j=0;j<3;j++){
                    float span=.5f-.085f*j;
                    foreach(int end in new[]{-1,1})
                        Beam(body,"Spring leaf",new(s*.67f,-.235f-j*.019f,-.16f),new(s*.67f,-.109f-j*.03f,-.16f+end*span),.066f,.023f,"Iron");
                }
                Part(body,"Axle clamp",new(s*.67f,-.22f,-.16f),new(.11f,.135f,.067f),"Brass");
                Part(rear,"Drop gate strap",new(s*.57f,.26f,-.054f),new(.089f,.50f,.029f),"Iron");
                Disc(rear,"Hinge knuckle",new(s*.57f,.018f,-.069f),.044f,.24f,"Brass").localEulerAngles=new(0,0,90);
                Part(rear,"Latch backing",new(s*.72f,.58f,-.06f),new(.17f,.12f,.03f),"Iron");
                Beam(rear,"Over-centre latch",new(s*.73f,.57f,-.09f),new(s*.64f,.66f,-.097f),.034f,.043f,"Brass");
                Part(rear,"Reflector housing",new(s*.66f,.14f,-.061f),new(.137f,.082f,.037f),"Iron");
                Part(rear,"Amber reflector",new(s*.66f,.14f,-.083f),new(.104f,.053f,.016f),"Ochre");
            }
            for(int k=-3;k<=3;k++)Part(body,"Load floor board",new(k*.224f,.085f,0),new(.216f,.027f,2.15f),"Timber");
            FinishFittings(body);FinishFittings(rear);
        }
    }
}
