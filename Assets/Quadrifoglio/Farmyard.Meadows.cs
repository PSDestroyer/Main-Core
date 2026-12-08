using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class Farmyard
    {
        // Dress the headlands and fence shoulders so every planted stem stays reachable.
        void MeadowDetails()
        {
            var oak=Colour(Pigment.Timber);var straw=Colour(Pigment.Ochre);var leaf=Colour(Pigment.Orchard);
            var red=Colour(Pigment.Tile);var cloth=Colour(Pigment.Linen);var steel=Paintbox.ForgedIron;
            Transform At(string name,Vector3 p){
                var t=new GameObject(name).transform;t.SetParent(transform,false);t.position=p;return t;
            }
            Transform Part(Transform root,string name,Vector3 p,Vector3 size,Material m,PrimitiveType shape=PrimitiveType.Cube){
                var t=Shape(name,shape,root.position+p,size,m).transform;t.SetParent(root,true);return t;
            }
            void Barrel(Transform root,Vector3 p,float h){
                Part(root,"Coopered barrel",p+Vector3.up*h*.49f,new(h*.65f,h*.49f,h*.65f),oak,PrimitiveType.Cylinder);
                foreach(float band in new[]{.16f,.74f,.94f})Part(root,"Iron hoop",p+Vector3.up*h*band,new(h*.68f,h*.024f,h*.68f),steel,PrimitiveType.Cylinder);
            }
            void Crate(Transform root,Vector3 p,Material fruit){
                Part(root,"Crate bottom",p+Vector3.up*.14f,new(.92f,.21f,.62f),oak);
                for(int side=-1;side<=1;side+=2){
                    Part(root,"Crate slat",p+new Vector3(side*.44f,.33f,0),new(.06f,.19f,.64f),straw);
                    Part(root,"Crate slat",p+new Vector3(0,.33f,side*.29f),new(.94f,.19f,.06f),straw);
                }
                for(int i=0;i<9;i++)Part(root,"Picked fruit",p+new Vector3((i%3-1)*.25f,.34f+.035f*(i%2),(i/3-1)*.166f),new(.22f,.18f,.20f),fruit,PrimitiveType.Sphere);
            }
            var fold=At("Rabbit Fold kitchen patch",new(-3.55f,0,8.76f));
            Part(fold,"Raised garden",new(0,.09f,0),new(2.85f,.18f,.94f),Colour(Pigment.Earth));
            foreach(int side in new[]{-1,1})Part(fold,"Bed edging",new(0,.14f,side*.47f),new(2.9f,.25f,.062f),oak);
            for(int i=0;i<12;i++){
                var p=new Vector3((i%6-2.5f)*.42f,.18f,(i/6-.5f)*.40f);
                Part(fold,"Carrot shoulder",p,new(.16f,.13f,.16f),red,PrimitiveType.Sphere);
                Part(fold,"Carrot tops",p+Vector3.up*.12f,new(.16f,.24f,.14f),leaf,PrimitiveType.Sphere);
            }

            var plots=Field.Meadows.Parcels;
            var grove=At("Mulberry pickers' baskets",plots[0].Entrance+new Vector3(7.6f,0,-.7f));
            Crate(grove,Vector3.zero,Colour(Pigment.Ink));Crate(grove,new(1.12f,0,.14f),Colour(Pigment.Ink));
            for(int i=0;i<5;i++){
                var r=plots[0].Bounds;var spot=new Vector3(r.xMin+3+i*6.3f,3.35f,r.yMax+1.9f);
                Canopy("Pollarded mulberry",spot,new(4.7f,3.4f,4.2f),i);
            }

            var orchard=At("Orchard picking ladder",plots[1].Entrance+new Vector3(8.5f,0,-.65f));
            for(int side=-1;side<=1;side+=2)Part(orchard,"Ladder upright",new(side*.43f,1.45f,0),new(.09f,3f,.09f),oak).localRotation=Quaternion.Euler(10,0,0);
            for(int i=0;i<7;i++)Part(orchard,"Ladder rung",new(0,.32f+i*.36f,(i*.36f-1.13f)*.176f),new(.91f,.069f,.075f),straw);
            Crate(orchard,new(1.04f,0,-.13f),red);
            for(int i=0;i<5;i++)Canopy("Old orchard apple tree",new(plots[1].Bounds.xMax+2,2.8f,plots[1].Origin.z+4+i*6),new(4.15f,2.8f,3.85f),i+2);

            var mill=At("Miller's grinding stones",plots[2].Entrance+new Vector3(-6,0,-.9f));
            for(int i=0;i<2;i++){
                var p=new Vector3(i*1.3f,.22f,0);
                Part(mill,"Millstone",p,new(1.15f,.21f,1.15f),Colour(Pigment.Iron),PrimitiveType.Cylinder);
                Part(mill,"Spindle socket",p+Vector3.up*.215f,new(.18f,.007f,.18f),steel,PrimitiveType.Cylinder);
            }

            var press=At("Cider Flats screw press",plots[3].Origin+new Vector3(-2.9f,0,1.8f));
            Part(press,"Press bed",new(0,.46f,0),new(2.40f,.29f,1.72f),oak);
            foreach(int side in new[]{-1,1})Part(press,"Press upright",new(side*.96f,1.48f,0),new(.26f,2.96f,.32f),oak);
            Part(press,"Press crossbeam",new(0,2.88f,0),new(2.44f,.37f,.43f),oak);
            Barrel(press,new(0,.60f,0),1.03f);
            Part(press,"Follower plate",new(0,1.68f,0),new(.80f,.075f,.80f),steel,PrimitiveType.Cylinder);
            Part(press,"Press screw",new(0,2.37f,0),new(.16f,.71f,.16f),steel,PrimitiveType.Cylinder);
            for(int i=0;i<7;i++)Part(press,"Screw thread",new(0,1.77f+i*.139f,0),new(.21f,.022f,.21f),Paintbox.PolishedSteel,PrimitiveType.Cylinder);
            Part(press,"Press handle",new(0,3.15f,0),new(1.57f,.095f,.095f),steel);
            Barrel(press,new(1.91f,0,-.43f),.83f);Crate(press,new(-1.87f,0,.35f),red);

            var ridge=At("Shepherd's shelter",plots[4].Entrance+new Vector3(10.6f,0,-1.38f));
            Part(ridge,"Stone footing",new(0,.21f,0),new(3.7f,.42f,1.78f),Colour(Pigment.Iron));
            Part(ridge,"Shelter back",new(0,1.02f,.64f),new(3.37f,1.40f,.15f),oak);
            for(int side=-1;side<=1;side+=2){
                Part(ridge,"Shelter post",new(side*1.57f,.98f,-.55f),new(.15f,1.92f,.15f),oak);
                Part(ridge,"Slate roof",new(0,1.98f,side*.47f),new(3.88f,.14f,1.08f),Colour(Pigment.Shutter)).localRotation=Quaternion.Euler(side*24,0,0);
            }
            Part(ridge,"Wool blanket",new(-.51f,.62f,.1f),new(1.23f,.33f,.67f),cloth);
            Part(ridge,"Shepherd's staff",new(1.12f,1.07f,-.40f),new(.061f,2.15f,.061f),straw).localRotation=Quaternion.Euler(0,0,-9);

            var wagon=At("Long Meadow hay wagon",plots[5].Entrance+new Vector3(9.3f,0,-1.02f));
            Part(wagon,"Hay wagon bed",new(0,.70f,0),new(3.25f,.21f,1.38f),oak);
            foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                Part(wagon,"Wagon wheel",new(x*1.08f,.42f,z*.75f),new(.84f,.068f,.84f),steel,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<5;i++){
                var pos=new Vector3(i<3?(i-1)*.97f:(i-3.5f)*.97f,i<3?1.12f:1.76f,0);
                Part(wagon,"Bound hay",pos,new(.90f,.65f,1.18f),straw);
                foreach(float offset in new[]{-.25f,.25f})Part(wagon,"Hay twine",pos+Vector3.right*offset,new(.029f,.666f,1.19f),oak);
            }
        }
    }
}
