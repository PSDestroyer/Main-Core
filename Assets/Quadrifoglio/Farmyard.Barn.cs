using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class Farmyard
    {
        internal static readonly Vector3 Barn = new(-16,0,21);
        internal static readonly Vector3 Petrol = new(-23.4f,0,-5);
        internal static Vector3 PumpIsland => Petrol+new Vector3(3.27f,.087f,-1.42f);
        internal static Vector3 PumpLane => new(Barn.x,0,Petrol.z);
        internal static bool InPumpLane(Vector3 position){
            var offset=position-PumpLane;
            return Mathf.Abs(offset.x)<=1.6f && Mathf.Abs(offset.z)<=3.1f && Mathf.Abs(offset.y)<1.5f;
        }
        void EquipmentBarn()
        {
            var red=GroundPaint(Pigment.Siding,new(6,1));var timber=Colour(Pigment.Timber);var cream=Colour(Pigment.Linen);
            var roof=GroundPaint(Pigment.Shutter,new(7,4));
            var planks=GroundPaint(Pigment.Timber,new(7,8));
            GameObject Board(string name,Vector3 at,Vector3 size,Material mat,bool solid=false)=>
                Box(name,Barn+at,size,mat,solid);
            Board("Threshing floor",new(0,-.028f,0),new(19,.07f,14),planks,true);
            Board("Rear barn wall",new(0,2.15f,7),new(19,4.3f,.22f),red,true);
            for(int side=-1;side<=1;side+=2){
                Board("Barn side wall",new(side*9.5f,2.15f,0),new(.22f,4.3f,14),red,true);
                Board("Barn front wall",new(side*6.75f,2.15f,-7),new(5.5f,4.3f,.22f),red,true);
                Board("Open sliding door",new(side*6.03f,1.95f,-7.19f),new(4,3.9f,.15f),timber);
                Board("Painted door brace",new(side*6.03f,1.94f,-7.29f),new(.14f,5.2f,.06f),cream)
                    .transform.rotation=Quaternion.Euler(0,0,side*45);
                for(int j=0;j<4;j++)
                    Board("Door frame",new(side*(4.11f+j*1.26f),1.98f,-7.31f),new(.075f,3.92f,.055f),cream);
                Board("Roof slope",new(side*4.86f,5.57f,0),new(10.35f,.22f,15.3f),roof,true)
                    .transform.rotation=Quaternion.Euler(0,0,-side*15);
                for(int j=0;j<4;j++)Board("Timber upright",new(side*9.28f,2.18f,-6.8f+j*4.5f),new(.24f,4.36f,.24f),timber);
                for(int j=0;j<3;j++){
                    var at=new Vector3(side*9.64f,2.5f,-4+j*4);
                    Board("Window casing",at,new(.08f,1.5f,1.8f),cream);
                    Board("Blue glass",at+Vector3.right*side*.054f,new(.05f,1.30f,1.59f),Colour(Pigment.Glass));
                    Board("Window mullion",at+Vector3.right*side*.09f,new(.045f,1.31f,.07f),cream);
                }
            }
            for(int j=0;j<9;j++){
                float w=18.9f-j*2.10f;
                foreach(float z in new[]{-7f,7f})
                    Board("Gable boards",new(0,4.42f+j*.26f,z),new(w,.28f,.17f),red);
            }
            foreach(float z in new[]{-3.7f,.8f,5.4f}){
                Board("Tie beam",new(0,4.26f,z),new(18.8f,.20f,.22f),timber);
                Board("King post",new(0,5.45f,z),new(.18f,2.28f,.20f),timber);
                for(int side=-1;side<=1;side+=2)
                    Board("Truss brace",new(side*2.65f,4.94f,z),new(5.6f,.16f,.19f),timber)
                        .transform.rotation=Quaternion.Euler(0,0,-side*14);
            }
            Board("Hayloft ledge",new(0,3.31f,6f),new(17.5f,.19f,1.65f),timber);
            for(int i=0;i<7;i++){
                var at=new Vector3(-7.6f+i*2.27f,3.77f,6f);
                Board("Straw bale",at,new(1.95f,.75f,1.28f),Colour(Pigment.Ochre));
                foreach(float band in new[]{-.61f,.61f})
                    Board("Bale tie",at+Vector3.right*band,new(.048f,.77f,1.30f),timber);
            }
            Board("Door rail",new(0,4.06f,-7.32f),new(17,.14f,.14f),timber);
            Board("Barn name board",new(0,5.19f,-7.17f),new(4.85f,1.94f,.16f),timber);
            Paintbox.Plate(FarmPlate.Barn,transform,Barn+new Vector3(0,5.19f,-7.275f),4.75f,1.89f);
            // Hanging lanterns pick out the implements inside the open bay.
            foreach(float x in new[]{-5f,4f}){
                Board("Lamp cable",new(x,4.9f,.6f),new(.035f,1.8f,.035f),timber);
                Shape("Barn lamp",PrimitiveType.Sphere,Barn+new Vector3(x,4.05f,.6f),new(.6f,.26f,.6f),cream);
                var lamp=new GameObject("Lantern glow").AddComponent<Light>();
                lamp.transform.SetParent(transform,false);lamp.transform.position=Barn+new Vector3(x,3.8f,.6f);
                lamp.type=LightType.Point;lamp.range=10;lamp.intensity=7;lamp.color=new Color32(255,230,183,255);
            }
            var concrete=GroundPaint(Pigment.Paving,new(4,3));
            Box("Service apron",new((Petrol.x+PumpLane.x+2f)*.5f,.022f,Petrol.z),new(PumpLane.x-Petrol.x+4.5f,.022f,8.6f),concrete);
            MotorService();
            for(int side=-1;side<=1;side+=2)for(int i=-2;i<=2;i++)
                Box("Service bay paint",PumpLane+new Vector3(side*2.65f,.04f,i*1.35f),new(.11f,.018f,.8f),cream);

        }

        void MotorService()
        {
            var green=Colour(Pigment.Enamel);var ivory=Colour(Pigment.Linen);
            var tile=Colour(Pigment.Tile);var wood=Colour(Pigment.Timber);
            var glass=Colour(Pigment.Glass);var brass=Colour(Pigment.Brass);
            Transform Part(string n,Vector3 at,Vector3 size,Material m,bool solid=false)=>
                Box(n,Petrol+at,size,m,solid).transform;
            Part("Service island",PumpIsland-Petrol+Vector3.down*.033f,new(1.96f,.09f,2.46f),Colour(Pigment.Iron));
            Part("Oil store foundation",new(-3.45f,.15f,0),new(3.0f,.30f,5.6f),Colour(Pigment.Earth),true);
            Part("Limewashed oil store",new(-3.45f,1.42f,0),new(2.84f,2.55f,5.45f),Colour(Pigment.Plaster),true);
            Part("Green dado",new(-3.44f,.47f,0),new(2.87f,.65f,5.48f),green);
            Part("Service hatch surround",new(-2.00f,1.68f,.84f),new(.10f,1.19f,2.28f),ivory);
            Part("Dark service hatch",new(-1.93f,1.65f,.84f),new(.055f,.96f,2.06f),glass);
            for(int j=0;j<3;j++)Part("Hatch mullion",new(-1.87f,1.66f,.17f+j*.65f),new(.055f,.97f,.04f),ivory);
            Part("Hatch sill",new(-1.80f,1.13f,.84f),new(.41f,.09f,2.35f),wood);
            Part("Store door",new(-1.97f,1.08f,-1.30f),new(.08f,1.96f,.94f),green);
            Part("Door light",new(-1.91f,1.54f,-1.30f),new(.05f,.66f,.65f),glass);
            Part("Latch",new(-1.88f,1,-1.63f),new(.08f,.06f,.13f),brass);
            for(int s=-1;s<=1;s+=2){
                Part("Glazed side window",new(-3.35f,1.60f,s*2.74f),new(1.58f,.82f,.065f),glass);
                Part("Window meeting rail",new(-3.35f,1.63f,s*2.79f),new(1.62f,.065f,.055f),ivory);
                Part("Window stile",new(-3.35f,1.61f,s*2.79f),new(.06f,.85f,.055f),ivory);
                Part("Service roof",new(-1.53f,3.15f,s*1.49f),new(7.48f,.18f,3.22f),green).localRotation=Quaternion.Euler(s*12,0,0);
                Part("Porch column",new(1.85f,1.50f,s*2.55f),new(.13f,2.87f,.14f),ivory);
                Part("Column shoe",new(1.85f,.31f,s*2.55f),new(.24f,.58f,.23f),green);
                Part("Eaves fascia",new(-1.53f,2.82f,s*3.01f),new(7.48f,.26f,.12f),ivory);
                Part("Coach line",new(-1.53f,2.78f,s*3.079f),new(7.50f,.065f,.027f),tile);
                var at=new Vector3(-1.80f,2.67f,s*3.13f);
                Part("Hanging enamel board",at,new(3.04f,1.24f,.10f),wood);
                Paintbox.Plate(FarmPlate.Petrol,transform,Petrol+at+Vector3.forward*s*.057f,2.99f,1.20f,s<0?0:180);
                Paintbox.Plate(FarmPlate.Workshop,transform,Petrol+at-Vector3.forward*s*.057f,2.99f,1.20f,s<0?180:0);
            }
            Part("Porch tie beam",new(1.84f,2.88f,0),new(.17f,.16f,5.35f),green);
            Part("King post",new(1.84f,3.16f,0),new(.14f,.65f,.13f),ivory);
            for(int s=-1;s<=1;s+=2){
                Part("Eaves bracket",new(1.84f,2.60f,s*2.22f),new(.10f,.94f,.11f),green).localRotation=Quaternion.Euler(s*45,0,0);
                Part("Sign chain",new(1.86f,2.77f,s*.84f),new(.025f,.30f,.025f),brass);
            }
            Part("Roadside petrol sign",new(1.87f,2.35f,0),new(.085f,.85f,2.20f),green);
            Paintbox.Plate(FarmPlate.Petrol,transform,Petrol+new Vector3(1.92f,2.35f,0),2.15f,.82f,-90);
            Part("Ridge roll",new(-1.53f,3.51f,0),new(7.55f,.13f,.16f),green);
            for(int j=0;j<6;j++){
                var at=new Vector3(-4.85f+j*1.33f,0,0);
                for(int side=-1;side<=1;side+=2)
                    Part("Roof standing seam",at+new Vector3(0,3.25f,side*1.49f),new(.044f,.037f,3.20f),green).localRotation=Quaternion.Euler(side*12,0,0);
            }
        }
    }
}
