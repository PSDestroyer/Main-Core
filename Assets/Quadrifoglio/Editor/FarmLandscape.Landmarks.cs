using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        void WorkingLandmarks(){
            DressMill();DressSeats();DressTransferBench();DressCiderPress();DressRabbitYard();FinishLandmarkSurfaces();
        }

        Transform Disc(Transform root,string name,Vector3 p,float radius,float height,string finish){
            return Part(root,name,p,new(2*radius,height*.5f,2*radius),finish,PrimitiveType.Cylinder);
        }
        static Transform MountMesh(Transform root,string name,Vector3 at,Mesh mesh,Material finish){
            var t=Group(root,name,at);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
            return t;
        }
        static void Drop(Transform root,string name){
            foreach(var t in Children(root,name))Object.DestroyImmediate(t.gameObject);
        }
        // Fine wire and the thread of a screw share a single swept surface per object.
        Transform Coil(Transform root,string name,Vector3 origin,float radius,float height,int turns,float wire,string material){
            var points=new Vector3[turns*18+1];
            for(int i=0;i<points.Length;i++){
                float t=i/(float)(points.Length-1),a=t*turns*Mathf.PI*2;
                points[i]=new(Mathf.Cos(a)*radius,height*t,Mathf.Sin(a)*radius);
            }
            return MountMesh(root,name,origin,FarmPropMeshes.Tube(name,points,wire),paints[material]);
        }

        void DressMill(){
            var mill=One("Mill Rise windmill");
            Drop(mill,"Grassy mill mound");
            var tower=mill.Find("Mill tower");
            Skin(tower,FarmPropMeshes.Turned("Tapered limewashed mill",new(.592f,-1),new(.585f,-.91f),
                new(.548f,-.45f),new(.489f,.16f),new(.417f,.74f),new(.407f,1)));
            var cap=mill.Find("Mill cap");cap.localPosition=new(0,8.42f,0);cap.localScale=Vector3.one;
            Skin(cap,FarmPropMeshes.Turned("Bell roof with rolled eaves",new(0,-.07f),new(1.48f,-.07f),
                new(1.54f,0),new(1.49f,.12f),new(1.30f,.25f),new(1.12f,.53f),new(.89f,.90f),new(.48f,1.12f),new(.09f,1.21f),new(0,1.21f)));
            var footing=mill.Find("Stone mill footing");footing.localPosition=Vector3.up*.56f;
            footing.localScale=new(3.57f,.56f,3.57f);footing.GetComponent<Renderer>().sharedMaterial=paints["Paving"];
            foreach(var band in Children(mill,"Tower band")){
                float y=band.localPosition.y;
                float r=y<2?1.76f:y<6?1.45f:1.30f;
                band.localScale=new(2*r,.048f,2*r);
            }
            for(int row=0;row<3;row++)for(int j=0;j<16;j++){
                float a=(j+row*.5f)*Mathf.PI/8;
                var block=Part(mill,"Footing stone",new(Mathf.Sin(a)*1.72f,.185f+row*.36f,Mathf.Cos(a)*1.72f),
                    new(.71f,.37f,.21f),row==1?"Paving":"Iron");
                Skin(block,stone);block.localEulerAngles=new(0,a*Mathf.Rad2Deg,0);
            }
            Drop(mill,"Mill step");
            var door=mill.Find("Miller's door");door.localPosition=new(0,1.96f,-1.74f);
            for(int j=0;j<6;j++){
                float h=(j+1)*.187f;
                var step=Part(mill,"Dressed entry step",new(0,h*.5f,-3.48f+j*.307f),new(1.38f+.18f*(1-j/5f),h,.39f),"Paving");
                // The top of each tread is a continuous surface for the FPS controller.
                step.gameObject.AddComponent<BoxCollider>();
            }
            for(int s=-1;s<=1;s+=2)
                Part(mill,"Door jamb",new(s*.555f,1.95f,-1.76f),new(.13f,1.84f,.20f),"Timber");
            Part(mill,"Stone lintel",new(0,2.89f,-1.74f),new(1.32f,.19f,.27f),"Paving");
            foreach(float y in new[]{1.49f,2.46f})Part(mill,"Door strap",new(-.26f,y,-1.838f),new(.44f,.055f,.027f),"Iron");
            for(int i=0;i<4;i++){
                float y=new[]{3.8f,5.30f,6.62f,4.45f}[i],r=new[]{1.60f,1.51f,1.40f,1.56f}[i];
                var frame=Group(mill,"Deep mill casement",Vector3.up*y);
                frame.localRotation=Quaternion.Euler(0,new[]{-35,64,160,-132}[i],0);
                Part(frame,"Ochre reveal",new(0,0,-r),new(.69f,.91f,.16f),"Timber");
                Part(frame,"Recessed panes",new(0,.015f,-r-.086f),new(.54f,.74f,.03f),"Glass");
                Part(frame,"Centre mullion",new(0,0,-r-.12f),new(.048f,.75f,.035f),"Linen");
                Part(frame,"Cross rail",new(0,.03f,-r-.12f),new(.55f,.045f,.035f),"Linen");
                Part(frame,"Drip sill",new(0,-.46f,-r-.03f),new(.81f,.095f,.29f),"Paving");
            }
            var peak=Disc(mill,"Copper finial",new(0,9.81f,0),.034f,.43f,"Brass");
            Part(mill,"Weather vane",peak.localPosition+Vector3.up*.10f,new(.62f,.074f,.036f),"Brass");
            var sailMesh=FarmPropMeshes.Sailcloth();
            foreach(var sail in Children(mill.Find("Windshaft and four sails"),"Mill sail")){
                var cloth=sail.Find("Canvas");cloth.localPosition=Vector3.zero;cloth.localScale=Vector3.one;
                Skin(cloth,sailMesh);
                Beam(sail,"Stitched outer hem",new(.69f,2.08f,.075f),new(.69f,4.18f,.075f),.025f,.019f,"Ochre");
                for(int j=0;j<5;j++)Beam(sail,"Reefing tie",new(.69f,2.1f+j*.48f,.075f),new(.734f,2.15f+j*.48f,-.045f),.016f,.018f,"Timber");
            }
            var sacks=Group(mill,"Flour waiting at the door",new(1.78f,0,-1.91f));
            for(int j=0;j<2;j++){
                var baseAt=new Vector3(j*.36f,.33f,j*.14f);
                var bag=Part(sacks,"Flour sack",baseAt,new(.50f,.66f,.46f),"Linen");
                Skin(bag,bale);bag.localEulerAngles=new(3,18*j,5-11*j);
                Disc(sacks,"Gathered sack neck",baseAt+Vector3.up*.335f,.089f,.085f,"Ochre");
            }
        }

        void DressSeats(){
            foreach(var seat in Named("Waiting bench")){
                bool mill=seat.position.z>0;
                seat.position=mill?new(32.95f,0,49.62f):new(42.2f,0,-36.0f);
                seat.localRotation=Quaternion.Euler(0,mill?142:148,0);
                var top=seat.Find("Seat");top.localPosition=new(0,.49f,-.16f);top.localScale=new(1.72f,.084f,.16f);
                for(int j=1;j<=2;j++)Part(seat,"Oiled seat slat",new(0,.49f,-.16f+j*.18f),new(1.72f,.084f,.16f),"Timber");
                var back=seat.Find("Back rail");back.localPosition=new(0,.86f,.28f);back.localScale=new(1.73f,.15f,.068f);
                back.localEulerAngles=new(10,0,0);
                Part(seat,"Lower back slat",new(0,.685f,.252f),new(1.73f,.108f,.065f),"Shutter").localEulerAngles=back.localEulerAngles;
                var title=seat.GetComponentInChildren<TextMesh>();title.characterSize=.022f;title.transform.localPosition=new(0,.86f,.238f);
                foreach(var foot in Children(seat,"Foot")){
                    float x=foot.localPosition.x;foot.localScale=new(.15f,.085f,.56f);foot.localPosition=new(x,.09f,0);
                    foreach(int s in new[]{-1,1}){
                        Beam(seat,"Cast bench leg",new(x,.13f,s*.215f),new(x,.45f,s*.135f),.076f,.082f,"Iron");
                    }
                    Part(seat,"Through bolt",new(x,.86f,.237f),new(.039f,.039f,.02f),"Brass",PrimitiveType.Sphere);
                    Beam(seat,"Raked backstay",new(x,.29f,.13f),new(x,.94f,.33f),.075f,.073f,"Iron");
                    Part(seat,"Armrest",new(x,.679f,-.038f),new(.085f,.055f,.43f),"Timber");
                    Beam(seat,"Arm support",new(x,.51f,-.16f),new(x,.66f,-.19f),.047f,.048f,"Iron");
                }
                for(int j=0;j<5;j++){
                    var p=new Vector3((j-2)*.43f,.018f,-.45f+.065f*Mathf.Sin(j));
                    var flag=Part(seat,"Worn paving",p,new(.48f,.046f,.56f),"Paving");Skin(flag,stone);
                    flag.localEulerAngles=new(0,Mathf.Sin(j)*8,0);
                }
            }
        }

        void DressTransferBench(){
            var bench=One("Coachbuilder's bench");
            foreach(var leg in Children(bench,"Trestle")){
                var x=leg.localPosition.x;
                leg.localPosition=new(x,.40f,.30f);leg.localScale=new(.10f,.80f,.11f);
                Part(bench,"Bench front leg",new(x,.40f,-.30f),new(.10f,.80f,.11f),"Shutter");
                Part(bench,"Trestle foot",new(x,.075f,0),new(.16f,.12f,.79f),"Timber");
                Beam(bench,"Trestle diagonal",new(x,.12f,-.26f),new(x,.71f,.25f),.065f,.070f,"Timber");
            }
            Part(bench,"Lower shelf",new(0,.25f,.03f),new(1.80f,.071f,.56f),"Timber");
            Part(bench,"Bench apron",new(0,.69f,-.35f),new(1.93f,.19f,.095f),"Shutter");
            var label=bench.GetComponentInChildren<TextMesh>();label.text="PRESS";label.characterSize=.030f;label.transform.localPosition=new(-.56f,.69f,-.403f);
            var transferLabel=Object.Instantiate(label,bench);transferLabel.name="Transfer lettering";
            transferLabel.text="TRANSFER";transferLabel.transform.localPosition=new(.55f,.69f,-.403f);
            var press=bench.Find("Botanical screw press");
            var head=press.Find("Cross handle");head.localPosition=new(0,.43f,0);head.localScale=new(.65f,.073f,.12f);
            head.GetComponent<Renderer>().sharedMaterial=paints["Shutter"];
            var lid=press.Find("Upper platen");
            // The spindle and tommy bar follow the moving platen between commission stages.
            var spindle=Group(press,"Press spindle",Vector3.up*.25f);
            Disc(spindle,"Steel screw",new(0,.197f,0),.025f,.35f,"Iron");
            Coil(spindle,"Cut screw thread",new(0,.045f,0),.028f,.29f,10,.005f,"Brass");
            var bar=Disc(spindle,"Sliding tommy bar",new(0,.37f,0),.012f,.30f,"Iron");
            bar.localEulerAngles=new(0,0,90);
            foreach(int s in new[]{-1,1})
                Part(spindle,"Turned grip",new(s*.155f,.37f,0),new(.063f,.044f,.044f),"Leather",PrimitiveType.Sphere);
            spindle.SetParent(lid,true);
            for(int i=0;i<3;i++)
                Part(press,"Blotting paper",new(.002f*i,.079f+i*.005f,.002f*i),new(.49f,.004f,.38f),i==1?"Ochre":"Linen");
            var plate=bench.Find("Transfer plate");var blank=plate.Find("White enamel blank");
            Skin(blank,bale);blank.localScale=new(.43f,.034f,.30f);
            Part(plate,"Fitted transfer block",new(0,.007f,0),new(.52f,.028f,.395f),"Shutter");
            for(int j=0;j<2;j++){
                var bottle=new Vector3(.02f+j*.14f,.896f,.23f);
                Disc(bench,"Pigment bottle",bottle+Vector3.up*.061f,.053f,.115f,j==0?"Enamel":"Glass");
                Disc(bench,"Cork",bottle+Vector3.up*.13f,.031f,.034f,"Leather");
            }
            Beam(bench,"Transfer stylus",new(.21f,.905f,-.20f),new(.44f,.905f,-.31f),.018f,.018f,"Brass");
            for(int j=0;j<3;j++)Part(bench,"Pressing folio",new(-.41f+j*.015f,.31f+j*.054f,.01f),
                new(.55f,.050f,.39f),j==1?"Linen":"Leather").localEulerAngles=new(0,4-j*3,0);
        }

        void DressCiderPress(){
            var p=One("Cider Flats screw press");
            Drop(p,"Screw thread");
            Coil(p,"Continuous iron screw",new(0,1.72f,0),.089f,1.18f,11,.015f,"Iron");
            var barrel=Children(p,"Coopered barrel").OrderBy(t=>t.localPosition.x).First();barrel.gameObject.SetActive(false);
            foreach(var hoop in Children(p,"Iron hoop").Where(t=>Mathf.Abs(t.localPosition.x)<.05f))Object.DestroyImmediate(hoop.gameObject);
            var rail=FarmPropMeshes.Turned("Cider basket hoop",new(.47f,-.037f),new(.51f,-.037f),new(.51f,.037f),new(.47f,.037f),new(.47f,-.037f));
            for(int j=0;j<20;j++){
                float a=j*Mathf.PI*.1f;
                var stave=Part(p,"Press basket stave",new(Mathf.Sin(a)*.468f,1.12f,Mathf.Cos(a)*.468f),
                    new(.125f,.98f,.055f),j%4==1?"Ochre":"Timber");
                stave.localEulerAngles=new(0,a*Mathf.Rad2Deg,0);
            }
            foreach(float y in new[]{.76f,1.31f,1.55f})MountMesh(p,"Hooped band",Vector3.up*y,rail,paints["Iron"]);
            p.Find("Follower plate").localScale=new(.87f,.057f,.87f);
            var handle=p.Find("Press handle");handle.localPosition=new(0,3.20f,0);handle.localScale=new(1.62f,.071f,.071f);
            Disc(p,"Screw head",Vector3.up*3.10f,.116f,.28f,"Iron");
            foreach(int side in new[]{-1,1}){
                float x=side*.96f;
                var foot=Part(p,"Limestone sleeper",new(x,.14f,0),new(.53f,.28f,1.83f),"Paving");Skin(foot,stone);
                Beam(p,"Mortised knee brace",new(x,2.03f,0),new(x*.38f,2.74f,0),.12f,.18f,"Timber");
                Part(p,"Bearing strap",new(x,2.88f,-.23f),new(.18f,.41f,.035f),"Iron");
                foreach(float y in new[]{2.75f,3.00f})Part(p,"Coach bolt",new(x,y,-.26f),new(.062f,.06f,.032f),"Brass",PrimitiveType.Sphere);
                Part(p,"Handgrip",new(side*.80f,3.20f,0),new(.24f,.116f,.12f),"Leather",PrimitiveType.Sphere);
            }
            Disc(p,"Drain pan",new(0,.635f,0),.67f,.066f,"Brass");
            var chute=Part(p,"Runoff channel",new(0,.578f,-.83f),new(.19f,.037f,.57f),"Brass");chute.localEulerAngles=new(-12,0,0);
            foreach(int side in new[]{-1,1})Part(chute,"Folded lip",new(side*.47f,.69f,0),new(.085f,1.3f,1),"Brass");
            var bucket=Group(p,"Cider catch pail",new(0,.01f,-1.08f));
            MountMesh(bucket,"Open vessel",Vector3.up*.235f,pail,paints["Iron"]).localScale=new(.45f,.22f,.45f);
            var bail=Enumerable.Range(0,13).Select(i=>new Vector3(.205f*Mathf.Cos(i*Mathf.PI/12),.39f+.21f*Mathf.Sin(i*Mathf.PI/12),.05f)).ToArray();
            MountMesh(bucket,"Wire handle",Vector3.zero,FarmPropMeshes.Tube("Cider pail handle",bail,.012f),paints["Brass"]);
            foreach(var slat in Children(p,"Crate slat")){
                var pos=slat.localPosition;pos.y+=.15f;var slat2=Object.Instantiate(slat,p);slat2.name="Orchard crate rim";slat2.localPosition=pos;
                slat2.localScale=new(slat.localScale.x,.058f,slat.localScale.z);
            }
            var parked=Children(p,"Coopered barrel").First(t=>t.gameObject.activeSelf);
            Disc(p,"Bung",parked.localPosition+new Vector3(.10f,.42f,0),.042f,.043f,"Leather");
            for(int j=0;j<7;j++){
                var flag=Part(p,"Press yard paving",new((j%4-1.4f)*.61f,.022f,-.84f-j/4*.51f),new(.62f,.067f,.50f),"Paving");
                Skin(flag,stone);flag.localEulerAngles=new(0,Mathf.Sin(j*2f)*7,0);
            }
        }

        void FinishLandmarkSurfaces(){
            var benches=Named("Waiting bench").ToArray();
            foreach(var seat in benches)foreach(var foot in Children(seat,"Foot")){
                var p=foot.localPosition;foot.localPosition=new(p.x,.037f,p.z);
            }
            // Cut only the wayside planting rooted under the seats and their paving.
            var verge=One("Living verges").GetComponent<MeshFilter>();
            var source=verge.sharedMesh;var verts=source.vertices;var tris=source.triangles;
            var keep=new System.Collections.Generic.List<int>(tris.Length);
            for(int i=0;i<tris.Length;i+=3){
                var p=verge.transform.TransformPoint((verts[tris[i]]+verts[tris[i+1]]+verts[tris[i+2]])/3);
                bool underSeat=false;
                foreach(var seat in benches){
                    var local=seat.InverseTransformPoint(p);
                    if(Mathf.Abs(local.x)<1.17f && local.z>-.91f && local.z<.51f){underSeat=true;break;}
                }
                if(underSeat)continue;
                keep.Add(tris[i]);keep.Add(tris[i+1]);keep.Add(tris[i+2]);
            }
            var cut=Object.Instantiate(source);cut.name="Verge with clear rest bays";cut.SetTriangles(keep,0);verge.sharedMesh=cut;
            var bench=One("Coachbuilder's bench");
            foreach(var text in bench.GetComponentsInChildren<TextMesh>()){
                var pos=text.transform.localPosition;
                text.transform.localPosition=new(pos.x,.697f,-.458f);text.characterSize=.018f;
                Part(bench,"Tool nameplate",new(pos.x,.697f,-.439f),new(.82f,.148f,.024f),"Shutter");
            }
            var plate=bench.Find("Transfer plate");
            for(int s=-1;s<=1;s+=2){
                Part(plate,"Brass register stop",new(s*.20f,.047f,.142f),new(.09f,.035f,.037f),"Brass");
                Part(plate,"Corner guide",new(s*.235f,.044f,.105f),new(.025f,.028f,.092f),"Brass");
            }
            var roller=Disc(bench,"Ink roller",new(.85f,.96f,.11f),.052f,.19f,"Ink");roller.localEulerAngles=new(0,0,90);
            for(int s=-1;s<=1;s+=2)Beam(bench,"Roller fork",new(.85f+s*.106f,.96f,.11f),new(.85f,.945f,.013f),.012f,.014f,"Brass");
            Beam(bench,"Roller handle",new(.85f,.945f,.015f),new(.85f,.923f,-.13f),.032f,.034f,"Leather");
            var mill=One("Mill Rise windmill");
            var platform=Group(mill,"Miller's sack hoist",new(1.6f,3.82f,.03f));
            platform.localEulerAngles=new(0,-90,0);
            Part(platform,"Loading shutter",new(0,.56f,0),new(.86f,1.16f,.10f),"Shutter");
            for(int s=-1;s<=1;s+=2){
                Beam(platform,"Gallery bracket",new(s*.56f,-.73f,0),new(s*.56f,-.08f,-.88f),.11f,.105f,"Timber");
                Beam(platform,"Hatch jamb",new(s*.48f,0,0),new(s*.48f,1.25f,0),.11f,.13f,"Timber");
            }
            for(int j=0;j<5;j++)Part(platform,"Landing board",new(0,-.035f,-.10f-j*.19f),new(1.47f,.092f,.181f),"Timber");
            Part(platform,"Hoist jib",new(0,1.37f,-.58f),new(.17f,.18f,1.55f),"Timber");
            Beam(platform,"Jib brace",new(0,.86f,0),new(0,1.32f,-.81f),.095f,.12f,"Timber");
            var sheave=Disc(platform,"Pulley sheave",new(0,1.27f,-1.19f),.113f,.083f,"Iron");sheave.localEulerAngles=new(0,0,90);
            Beam(platform,"Hoist rope",new(.04f,1.24f,-1.26f),new(.04f,.22f,-1.26f),.022f,.022f,"Ochre");
            MountMesh(platform,"Sack hook",new(.04f,.21f,-1.26f),FarmPropMeshes.Tube("Forged sack hook",new Vector3[]{
                Vector3.zero,new(0,-.09f,0),new(0,-.125f,.046f),new(0,-.101f,.088f),new(0,-.045f,.09f)},.016f),paints["Iron"]);
            foreach(var band in Children(mill,"Tower band")){
                float y=band.localPosition.y;float r=y<2?1.775f:y<6?1.49f:1.30f;
                band.localScale=new(2*r,.043f,2*r);
            }
            for(int j=0;j<3;j++){
                var flag=Part(mill,"Doorway paving",new((j%2-.5f)*.5f,.016f,-3.9f-j*.25f),new(.73f,.059f,.48f),"Paving");
                Skin(flag,stone);flag.localEulerAngles=new(0,7*j,0);
            }
        }

        void DressRabbitYard(){
            var dish=One("Rabbits' feeding dish");var site=dish.position;
            var yard=Group(dish.parent,"Rabbit yard carpentry",dish.parent.InverseTransformPoint(site));
            var signs=Named("RABBIT FARM").Where(t=>t.GetComponent<TextMesh>()).ToArray();
            foreach(int end in new[]{-1,1}){
                float x=end*10;
                var entry=Group(yard,end<0?"Covered west gate":"East wicket",new(x,0,-2.85f));
                entry.localRotation=Quaternion.Euler(0,end*90,0);
                var board=Named("Rabbit farm enamel sign").Single(t=>Mathf.Abs(t.position.x-site.x-x)<.1f);
                var lintel=Named("Gate lintel").Single(t=>Mathf.Abs(t.position.x-site.x-x)<.1f);
                var lettering=signs.Where(t=>Mathf.Abs(t.position.x-site.x-x)<.2f).ToArray();
                if(end>0){
                    // A low side sign marks the second entrance; the vehicle lane stays open.
                    Object.DestroyImmediate(lintel.gameObject);
                    foreach(var post in Named("Farm gatepost").Where(t=>Mathf.Abs(t.position.x-site.x-x)<.1f)){
                        post.localScale=new(.24f,1.64f,.24f);post.position+=Vector3.down*1.32f;
                        var finial=Part(yard,"Wicket post cap",yard.InverseTransformPoint(post.position)+Vector3.up*.88f,new(.32f,.12f,.32f),"Shutter");
                        Skin(finial,bale);
                    }
                    board.position=entry.TransformPoint(new(3.22f,1.25f,0));board.localScale=new(.15f,.36f,1.77f);
                    foreach(var label in lettering){
                        bool west=label.position.x<entry.position.x;
                        label.position=board.position+Vector3.right*(west?-.083f:.083f);
                        label.GetComponent<TextMesh>().characterSize=.102f;
                    }
                    continue;
                }
                for(int s=-1;s<=1;s+=2){
                    Beam(entry,"Braced gate shoulder",new(s*3.23f,3.20f,0),new(s*2.42f,4.12f,0),.17f,.18f,"Timber");
                    var roof=Part(entry,"Clay gate roof",new(s*1.73f,4.79f,0),new(3.71f,.11f,1.29f),"Tile");
                    roof.localEulerAngles=new(0,0,-s*15);
                    for(int face=-1;face<=1;face+=2){
                        Beam(entry,"Cream bargeboard",new(0,5.23f,face*.64f),new(s*3.55f,4.28f,face*.64f),.09f,.086f,"Linen");
                        Beam(entry,"King-post truss",new(s*1.35f,4.32f,face*.13f),new(s*.08f,5.12f,face*.13f),.082f,.082f,"Timber");
                    }
                }
                Part(entry,"King post",new(0,4.73f,0),new(.13f,.90f,.17f),"Timber");
                Part(entry,"Ridge capping",new(0,5.275f,0),new(.18f,.12f,1.38f),"Tile");
                foreach(var label in lettering){
                    var t=label.GetComponent<TextMesh>();t.characterSize=.182f;
                    label.position+=label.right*.28f;
                    var face=Group(entry,"Enamel rabbit seal",Vector3.zero);
                    face.SetPositionAndRotation(board.position+label.right*(-1.44f)-label.forward*.105f,label.rotation);
                    Part(face,"Cream seal",Vector3.zero,new(.54f,.54f,.028f),"Ochre",PrimitiveType.Sphere);
                    Part(face,"Rabbit head",new(0,-.057f,-.026f),new(.235f,.199f,.035f),"Linen",PrimitiveType.Sphere);
                    for(int s=-1;s<=1;s+=2)Part(face,"Rabbit ear",new(s*.064f,.073f,-.028f),new(.073f,.201f,.025f),"Linen",PrimitiveType.Sphere).localEulerAngles=new(0,0,-s*12);
                    Part(face,"Enamel keyline",new(1.43f,-.283f,0),new(3.85f,.024f,.016f),"Ochre");
                }
            }
            foreach(var bar in Named("Whitewashed trailer alignment board").Concat(Named("Feed lane edge")))
                Object.DestroyImmediate(bar.gameObject);
            // Two pairs of setts indicate the unloading bay without crossing the wheel tracks.
            for(int side=-1;side<=1;side+=2)for(int j=0;j<3;j++){
                var sett=Part(yard,"Bay edge sett",new(side*(3.15f+.40f*j),.013f,-1.42f),new(.37f,.041f,.18f),"Paving");
                Skin(sett,stone);
            }
            foreach(int side in new[]{-1,1}){
                var h=Group(yard,"Nest house joinery",new(side*5.7f,0,2.85f));
                foreach(int j in new[]{-1,1}){
                    Part(h,"House rim beam",new(0,.24f,j*.61f),new(3.96f,.14f,.10f),"Timber");
                    Part(h,"Ridge end trim",new(j*1.97f,1.35f,0),new(.09f,.12f,1.91f),"Linen");
                    foreach(int z in new[]{-1,1})
                        Beam(h,"Rafter end",new(j*1.97f,1.85f,0),new(j*1.97f,1.45f,z*.95f),.09f,.10f,"Linen");
                }
                for(int j=-1;j<=1;j++){
                    var ramp=Part(h,"Rabbit run ramp",new(j*1.20f,.245f,-1.04f),new(.48f,.048f,.81f),"Timber");
                    ramp.localEulerAngles=new(-34,0,0);
                    for(int k=0;k<4;k++)Part(ramp,"Ramp cleat",new(0,.57f,-.36f+k*.24f),new(.88f,.32f,.032f),"Ochre");
                }
                Part(h,"Clay ridge tile",new(0,1.84f,0),new(4.18f,.115f,.17f),"Tile");
            }
            var sign=One("Feeding dish nameplate");
            var labelAtDish=Named("FEEDING DISH   ·   0.01 CC / STEM").Single();
            sign.position+=Vector3.up*.20f;labelAtDish.position+=Vector3.up*.20f;
            foreach(var peg in Named("Feeding dish sign peg")){
                peg.position+=Vector3.up*.10f;peg.localScale+=Vector3.up*.20f;
            }
        }
    }
}
