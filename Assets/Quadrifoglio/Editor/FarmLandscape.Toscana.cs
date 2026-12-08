using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Quadrifoglio.Editor
{
    internal sealed partial class FarmLandscape
    {
        internal static void TuscanSetting(Farmyard farm)
        {
            var pass=new FarmLandscape(farm);
            pass.ClearWayfinding();
            pass.BarnGarden();
            pass.WoodlandWell();
            pass.TuscanPlanting();
            pass.CasaColonica();
        }

        void ClearWayfinding()
        {
            var panels=new HashSet<string>{
                "Lane waypost","Direction board","Barn waypost","Barn fingerboard","Rabbit road signpost","Rabbit road fingerboard",
                "Harvest completion plaque","Field name board","Gate lettering","Practice row marker","Practice marker post",
                "Leaf marker","Crease post","Rabbit farm enamel sign","Enamel rabbit seal","Feeding dish nameplate","Feeding dish sign peg",
                "Hutch feeding sign","Sign hanger","Barn name board","Barn enamel plate","Roadside petrol sign","Sign chain","Hanging enamel board",
                "Rabbit Fold kitchen patch","Route marker","Shop sign","Tools enamel plate"
            };
            foreach(var t in original){
                if(!t)continue;
                bool field=t.parent && t.parent.name.StartsWith("Field gate - ");
                bool petrol=t.parent && t.parent.name=="Petrol station" && t.name.EndsWith("enamel plate");
                bool lettering=t.TryGetComponent<TextMesh>(out var text) &&
                    (t.parent.name is "Roads and countryside" or "Grandpa’s hutch" or "Rabbit farm" ||
                     t.parent.name.EndsWith(" leaf crease") || text.text is "PRACTICE ROW" or "SIT A WHILE" or "FIELD POST");
                if(panels.Contains(t.name)||petrol||lettering||(field && t.name.EndsWith("enamel plate")) || t.name=="Hollow leaf crease")
                    Object.DestroyImmediate(t.gameObject);
            }
            // Keep each collectible and its raycast target, now resting against a loose stone.
            foreach(var t in original.Where(t=>t && t.name.EndsWith(" pin") && t.parent.name=="Ada's post route" && t.name!="Apple pin")){
                var at=t.position;at.y=.19f;t.position=at;t.localEulerAngles=new(57,12,0);
                var rest=Part(t.parent,"Fieldstone",t.parent.InverseTransformPoint(at)+new Vector3(0,-.09f,.04f),new(.43f,.22f,.34f),"Paving");
                Skin(rest,stone);
            }
            var bag=One("Mail fingerpost");
            foreach(var child in bag.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            bag.name="Grove mailbag";bag.position=new(17,.14f,-9.1f);bag.localRotation=Quaternion.Euler(0,0,48);
            bag.GetComponent<BoxCollider>().center=new(0,.22f,0);bag.GetComponent<BoxCollider>().size=new(.68f,.62f,.42f);
            var pouch=Part(bag,"Leather satchel",new(0,.24f,0),new(.54f,.43f,.30f),"Leather");Skin(pouch,bale);
            var flap=Part(bag,"Folded flap",new(0,.35f,-.14f),new(.52f,.22f,.065f),"Timber");Skin(flap,bale);
            Part(bag,"Brass clasp",new(0,.275f,-.184f),new(.062f,.055f,.015f),"Brass");
            for(int i=0;i<3;i++)Part(bag,"Envelope",new(-.12f+i*.09f,.45f+i*.007f,0),new(.24f,.10f,.025f),"Linen").localEulerAngles=new(0,0,i*7-9);
        }

        void BarnGarden()
        {
            farm.Field.ArrangeBarnPractice();
            var bed=One("Practice soil");bed.position=new(-22.16f,.002f,11.37f);bed.localScale=new(4.56f,.05f,2.24f);
            foreach(int side in new[]{-1,1}){
                Part(bed.parent,"Terracotta bed edging",bed.localPosition+Vector3.forward*(side*1.16f)+Vector3.up*.06f,new(4.68f,.13f,.085f),"Tile");
                Part(bed.parent,"Terracotta bed edging",bed.localPosition+Vector3.right*(side*2.31f)+Vector3.up*.06f,new(.085f,.13f,2.41f),"Tile");
            }
        }

        void WoodlandWell()
        {
            var hollow=One("Foxglove Hollow");
            hollow.name="Radura del Pozzo";
            var bushes=Children(hollow,"Foxglove hedge");
            Skin(hollow.Find("Blackthorn banks"),Farmyard.HollowBanks(bushes,true));
            for(int i=0;i<bushes.Length;i++){
                var a=bushes[i].localPosition;var b=bushes[(i+1)%bushes.Length].localPosition;
                if(i==7 || i==8){bushes[i].GetComponent<Collider>().enabled=false;continue;}
                a.y=b.y=0;var c=new GameObject("Blackthorn barrier").AddComponent<BoxCollider>();
                c.transform.SetParent(hollow,false);c.transform.localPosition=(a+b)*.5f+Vector3.up*1.25f;
                c.transform.localRotation=Quaternion.LookRotation(b-a);c.size=new(.72f,2.5f,Vector3.Distance(a,b)+.20f);
            }
            var well=One("Hollow return stile");
            foreach(var t in well.Cast<Transform>().ToArray())Object.DestroyImmediate(t.gameObject);
            well.name="Pozzo delle Quattro Foglie";well.position=hollow.position;well.rotation=Quaternion.identity;
            var hit=well.GetComponent<BoxCollider>();hit.center=new(0,.89f,0);hit.size=new(2.1f,.58f,2.1f);
            var baseHit=well.gameObject.AddComponent<CapsuleCollider>();baseHit.center=Vector3.up*.48f;baseHit.radius=.96f;baseHit.height=1.0f;
            var masonry=FarmPropMeshes.Turned("Limestone well curb",new(.94f,.02f),new(1,.09f),new(.96f,.73f),new(1.03f,.78f),new(1.03f,.91f),new(.75f,.91f),new(.75f,.17f));
            Skin(Part(well,"Limestone curb",Vector3.zero,Vector3.one,"Plaster"),masonry);
            for(int row=0;row<3;row++)for(int i=0;i<13;i++){
                float a=(i+row*.5f)*360/13;var q=Quaternion.Euler(0,a,0);
                var block=Part(well,"Travertine course",q*new Vector3(0,.16f+row*.247f,.94f),new(.46f,.235f,.11f),i%4==0?"Paving":"Plaster");
                block.localRotation=q;Skin(block,stone);
            }
            Part(well,"Spring water",new(0,.31f,0),new(1.54f,.025f,1.54f),"Glass",PrimitiveType.Cylinder);
            for(int s=-1;s<=1;s+=2)Beam(well,"Chestnut post",new(s*.98f,0,.12f),new(s*.98f,2.15f,.12f),.14f,.16f,"Timber");
            Beam(well,"Windlass",new(-1.15f,1.63f,.12f),new(1.15f,1.63f,.12f),.14f,.16f,"Timber");
            Beam(well,"Draw rope",new(.33f,.48f,.13f),new(.33f,1.66f,.13f),.018f,.018f,"Ochre");
            for(int s=-1;s<=1;s+=2){
                var roof=Part(well,"Pantile canopy",new(s*.61f,2.35f,.12f),new(1.34f,.11f,1.40f),"Tile");
                roof.localRotation=Quaternion.Euler(0,0,-s*20);
                for(int i=0;i<8;i++)Part(roof,"Rounded pantile",new(0,.53f,i*.125f-.44f),new(1,.65f,.076f),"Tile",PrimitiveType.Sphere);
            }
            var seal=Group(well,"Brass clover seal",new(0,.925f,-.88f));seal.localEulerAngles=new(-18,0,0);
            Part(seal,"Coin rim",Vector3.zero,new(.32f,.023f,.32f),"Brass",PrimitiveType.Cylinder);
            for(int i=0;i<4;i++){
                var q=Quaternion.Euler(0,i*90+45,0);
                Part(seal,"Embossed leaf",q*new Vector3(0,.025f,.061f),new(.087f,.028f,.13f),"Shutter",PrimitiveType.Sphere).localRotation=q;
            }
        }

        void CasaColonica()
        {
            var house=One("Farmhouse");
            var arch=Group(house,"Pietra serena doorway",new(.27f,0,-2.40f));
            for(int side=-1;side<=1;side+=2)for(int i=0;i<7;i++){
                var jamb=Part(arch,"Stone jamb",new(side*.635f,.16f+i*.295f,0),new(.17f,.293f,.13f),"Paving");
                Skin(jamb,stone);
            }
            for(int i=0;i<11;i++){
                float a=(i+.5f)*Mathf.PI/11;
                var block=Part(arch,"Arch voussoir",new(.64f*Mathf.Cos(a),2.07f+.32f*Mathf.Sin(a),.0f),new(.19f,.14f,.14f),"Plaster");
                block.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(.32f*Mathf.Cos(a),.64f*Mathf.Sin(a))*Mathf.Rad2Deg);
                Skin(block,stone);
            }
            var pot=FarmPropMeshes.Turned("Tuscan terracotta oil jar",new(.18f,0),new(.22f,.04f),new(.36f,.37f),new(.32f,.54f),new(.22f,.62f),new(.20f,.72f),new(.24f,.73f),new(.24f,.78f),new(.18f,.78f),new(.177f,.65f));
            for(int side=-1;side<=1;side+=2){
                var at=new Vector3(side*(side>0?1.63f:1.50f),.04f,-3.28f);
                var jar=Part(house,"Terracotta orcio",at,new(.87f,.94f,.87f),"Tile");Skin(jar,pot);
                var rosemary=Part(house,"Rosemary tips",at+Vector3.up*.71f,new(.29f,.32f,.26f),"Leaf");
                Skin(rosemary,broadLeaves);
            }
        }

        void TuscanPlanting()
        {
            var garden=Group(farm.transform,"Podere San Luca",Vector3.zero);
            var orchardInk=Named("Tree crown").First().GetComponent<Renderer>().sharedMaterial;
            var oakLeaves=Farmyard.TuscanBough(false);
            var oliveLeaves=Farmyard.TuscanBough(true);
            var cypress=FarmPropMeshes.Turned("Italian cypress",new(.05f,0),new(.39f,.55f),new(.60f,1.48f),new(.53f,2.6f),new(.32f,3.65f),new(.16f,4.40f),new(.012f,4.92f));
            var bark=FarmPropMeshes.Turned("Tapered chestnut limb",new(.50f,-.50f),new(.44f,-.28f),new(.37f,.17f),new(.28f,.50f));
            void Limb(string name,Vector3 a,Vector3 b,float width){
                var t=Beam(garden,name,a,b,width,width*.89f,"Timber");Skin(t,bark);
            }
            void Cypress(float x,float z,int n){
                var at=new Vector3(x,0,z);if(lanes.Clearance(at)<.92f)return;float h=.84f+.12f*(n%4);
                Limb("Cypress trunk",at,at+Vector3.up*(1.32f*h),.24f);
                var foliage=Part(garden,"Cipresso",at+Vector3.up*(.72f*h),new(1.18f,h,1.18f),"Orchard");Skin(foliage,cypress);
                foliage.localRotation=Quaternion.Euler(n%3-1,n*67,2-n%4);
            }
            void Tree(Vector3 at,int n,bool olive){
                float h=(olive?1.32f:2.36f)+.14f*(n%4);
                var fork=at+new Vector3(.16f,h,.12f);
                Limb(olive?"Olive bole":"Holm oak bole",at,fork,olive?.54f:.48f);
                for(int j=0;j<3;j++){
                    var branch=Quaternion.Euler(0,n*69+j*120,0)*new Vector3(1.03f,.74f+j*.18f,0);
                    Limb("Forked bough",fork,fork+branch,.23f);
                    var t=Part(garden,olive?"Olive crown":"Holm oak crown",fork+branch+Vector3.up*.38f,olive?new(2.6f,1.45f,2.42f):new(3.66f,2.78f,3.38f),olive?"Grass":"Orchard");
                    Skin(t,olive?oliveLeaves:oakLeaves);t.GetComponent<Renderer>().sharedMaterial=orchardInk;t.localRotation=Quaternion.Euler(0,n*51+j*95,0);
                }
            }
            var trail=Farmyard.WellTrail;
            // A narrow footpath branches from the farmhouse lane and disappears under the oaks.
            for(int i=4;i<trail.Length-2;i++){
                var across=Vector3.Cross((trail[i+1]-trail[i-1]).normalized,Vector3.up);
                for(int side=-1;side<=1;side+=2){
                    Tree(trail[i]+across*(side*(2.85f+.72f*(i%3)))+ (trail[i+1]-trail[i]).normalized*(side*.83f),i*3+side,false);
                    Tree(trail[i]+across*(side*(7.2f+i%3))+new Vector3(.6f,0,1.8f),i*5+side,false);
                }
            }
            for(int i=0;i<23;i++){
                float a=i*2*Mathf.PI/23;
                if(Mathf.Cos(a)<-.63f && Mathf.Sin(a)>-.36f)continue;
                Tree(One("Pozzo delle Quattro Foglie").position+new Vector3(Mathf.Sin(a)*(10.5f+i%3),0,Mathf.Cos(a)*(11.2f+i%4)),i,false);
            }
            for(int i=0;i<8;i++)Cypress(5.5f+i*5.7f,-24.9f-.75f*Mathf.Sin(i),i);
            for(int i=0;i<5;i++)Cypress(55.2f+i*.68f,20+i*5.2f,i+1);
            for(int i=0;i<3;i++)Cypress(-27.6f,13+i*5.1f,i);
            for(int row=0;row<3;row++)for(int i=0;i<6;i++)
                Tree(new Vector3(-32-i*4.6f-row*.51f,0,15+row*5.4f),row*6+i,true);
            for(int i=0;i<26;i++){
                var p=new Vector3(-30.4f-i*.99f,0,12.5f+.25f*Mathf.Sin(i*.5f));
                for(int row=0;row<2;row++){
                    var t=Part(garden,"Olive terrace stone",p+new Vector3(row*-.43f,.19f+row*.28f,0),new(1.08f,.36f,.59f),i%4==0?"Plaster":"Paving");
                    Skin(t,stone);t.localRotation=Quaternion.Euler(0,i%7-3,0);
                }
            }
            var verge=Group(garden,"Woodland verge",Vector3.zero);
            verge.gameObject.AddComponent<MeshFilter>().sharedMesh=Farmyard.WoodlandVerge(trail);
            verge.gameObject.AddComponent<MeshRenderer>().sharedMaterial=One("Living verges").GetComponent<Renderer>().sharedMaterial;
            // Batch the static trees and stonework by material and spatial cell for culling.
            foreach(var sector in garden.GetComponentsInChildren<MeshFilter>().GroupBy(f=>(f.GetComponent<Renderer>().sharedMaterial,Mathf.FloorToInt(f.transform.position.x/24),Mathf.FloorToInt(f.transform.position.z/24))).ToArray()){
                var sources=sector.ToArray();var mesh=new Mesh{name="Tuscan planting and masonry"};
                mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(sources.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=garden.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());
                var tile=Group(garden,sector.Key.Item1.name+" landscape",Vector3.zero);
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;tile.gameObject.AddComponent<MeshRenderer>().sharedMaterial=sector.Key.Item1;
                foreach(var source in sources)Object.DestroyImmediate(source.gameObject);
            }
        }
    }
}
