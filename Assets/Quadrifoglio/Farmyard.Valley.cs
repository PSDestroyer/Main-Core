using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class Farmyard
    {
        [SerializeField] Transform millRotor;
        void Update(){
            if(millRotor)millRotor.Rotate(0,0,-9f*Time.deltaTime,Space.Self);
        }

        void BuildWindmill(Vector3 basePos,Material wood,Material plaster,Material grass)
        {
            int firstPart=transform.childCount;
            var slate=Colour(Pigment.Shutter);var pale=Colour(Pigment.Linen);
            Shape("Grassy mill mound",PrimitiveType.Sphere,basePos-Vector3.up*.15f,new(10,2.5f,5.2f),grass);
            Shape("Stone mill footing",PrimitiveType.Cylinder,basePos+Vector3.up*.94f,new(3.45f,.66f,3.45f),Colour(Pigment.Earth));
            Shape("Mill tower",PrimitiveType.Cylinder,basePos+Vector3.up*4.8f,new(2.98f,3.77f,2.98f),plaster);
            Shape("Mill cap",PrimitiveType.Sphere,basePos+Vector3.up*8.51f,new(3.55f,1.9f,3.55f),slate);
            foreach(float y in new[]{1.75f,5.6f,8.31f})
                Shape("Tower band",PrimitiveType.Cylinder,basePos+Vector3.up*y,new(3.09f,.09f,3.09f),wood);
            Box("Miller's door",basePos+new Vector3(0,1.95f,-1.48f),new(1.03f,1.68f,.16f),slate);
            for(int i=0;i<3;i++)
                Box("Mill step",basePos+new Vector3(0,.18f+i*.16f,-2.65f+i*.36f),new(1.4f,.33f+i*.22f,.50f),Colour(Pigment.Earth));
            var hub=basePos+new Vector3(0,7.66f,-1.97f);
            var axle=Shape("Mill driveshaft",PrimitiveType.Cylinder,hub+Vector3.forward*.38f,new(.46f,.68f,.46f),wood);
            axle.transform.rotation=Quaternion.Euler(90,0,0);
            millRotor=new GameObject("Windshaft and four sails").transform;
            millRotor.SetParent(transform,false);millRotor.position=hub;
            var boss=Shape("Windshaft cap",PrimitiveType.Sphere,hub,new(.68f,.68f,.48f),Colour(Pigment.Iron));
            boss.transform.SetParent(millRotor,true);
            for(int i=0;i<4;i++){
                var sail=new GameObject("Mill sail").transform;sail.SetParent(millRotor,false);sail.localRotation=Quaternion.Euler(0,0,90*i);
                void Batten(string name,float x,float y,float z,float w,float h,float depth,Material mat){
                    var piece=Box(name,hub,new(w,h,depth),mat).transform;piece.SetParent(sail,false);piece.localPosition=new(x,y,z);
                }
                Batten("Oak stock",0,2.13f,0,.13f,4.25f,.16f,wood);
                Batten("Outer spar",.72f,2.72f,0,.056f,2.99f,.07f,wood);
                Batten("Canvas",.36f,3.17f,.015f,.65f,1.99f,.035f,pale);
                for(int j=0;j<8;j++)Batten("Sail batten",.36f,1.28f+.41f*j,-.062f,.82f,.044f,.05f,wood);
            }
            millRotor.localRotation=Quaternion.Euler(0,0,23);
            var mill=new GameObject("Mill Rise windmill").transform;mill.position=basePos;
            for(int i=transform.childCount-1;i>=firstPart;i--)transform.GetChild(i).SetParent(mill,true);
            mill.SetParent(transform,true);
            mill.rotation=Quaternion.Euler(0,118,0);
        }

        void CottageYard(Vector3 centre)
        {
            var stone=Colour(Pigment.Iron);var beam=Colour(Pigment.Timber);var chalk=Colour(Pigment.Linen);
            var blue=Colour(Pigment.Shutter);var tile=Colour(Pigment.Tile);
            void Board(string n,Vector3 at,Vector3 size,Material m)=>Box(n,centre+at,size,m);
            Board("Stone plinth",new(0,.19f,0),new(7.4f,.38f,4.78f),stone);
            Board("Front stoop",new(.27f,.13f,-2.98f),new(2.86f,.26f,1.38f),stone);
            Board("Worn doorstep",new(.27f,.07f,-3.82f),new(2.24f,.14f,.42f),stone);
            var porch=Box("Porch roof",centre+new Vector3(.27f,2.56f,-3.04f),new(3.28f,.16f,1.74f),tile);
            porch.transform.rotation=Quaternion.Euler(-10,0,0);
            for(int s=-1;s<=1;s+=2){
                Board("Porch post",new(.27f+s*1.31f,1.30f,-3.62f),new(.11f,2.36f,.11f),chalk);
                Board("Porch foot",new(.27f+s*1.31f,.29f,-3.62f),new(.21f,.38f,.21f),stone);
                Board("Herb bed",new(s*2.69f,.10f,-3.02f),new(1.65f,.20f,.99f),beam);
                for(int j=0;j<7;j++){
                    var p=centre+new Vector3(s*2.69f+(j%4-1.5f)*.33f,.25f,-3.0f+(j/4-.5f)*.34f);
                    Shape("Kitchen sage",PrimitiveType.Sphere,p,new(.42f,.40f,.43f),Colour(Pigment.Orchard));
                    if(j%2==0)Shape("Marigold",PrimitiveType.Sphere,p+Vector3.up*.18f,new(.16f,.10f,.16f),Colour(Pigment.Ochre));
                }
            }
            // A low picket boundary leaves a generous break where the lane meets the stoop.
            for(int side=-1;side<=1;side+=2){
                float start=side<0?-3.66f:1.34f;
                for(int row=0;row<2;row++)Board("Garden rail",new(start+1.18f,.24f+row*.29f,-5.32f),new(2.57f,.067f,.081f),chalk);
                for(int k=0;k<8;k++)Board("Garden picket",new(start+k*.338f,.34f,-5.33f),new(.096f,.67f+(k%3)*.021f,.095f),chalk);
            }
            var barrel=centre+new Vector3(3.8f,.42f,-1.57f);
            Shape("Rain barrel",PrimitiveType.Cylinder,barrel,new(.69f,.42f,.69f),beam);
            foreach(float y in new[]{-.26f,.22f})Shape("Barrel hoop",PrimitiveType.Cylinder,barrel+Vector3.up*y,new(.72f,.038f,.72f),blue);
            Board("Downpipe",new(3.59f,1.93f,-1.57f),new(.09f,2.18f,.09f),blue);
            for(int i=0;i<5;i++){
                var at=centre+new Vector3(.25f-.06f*i,.04f,-4.24f-.55f*i);
                Shape("Garden flagstone",PrimitiveType.Cylinder,at,new(.93f,.04f,.56f),stone).transform.rotation=Quaternion.Euler(0,12*i,0);
            }
        }

        static Vector3 LanePoint(float x,float z)=>new(x,.023f,z);
        void PlaceJunctions()
        {
            Junction(new(11,0,-16),"RABBIT FARM  >","FEEDING DISH  >");
            Junction(new(60,0,-16),"<  RABBIT FARM","CIDER FLATS  >");
            Junction(new(100,0,51),"RIDGE PASTURE","LONG MEADOW  >");
            Junction(new(25.8f,0,-15.3f),"MULBERRY GROVE","OLD ORCHARD  >");
            Junction(new(64.5f,0,31f),"MILL RISE  <","LONG MEADOW  >");
            Junction(new(145.7f,0,51.3f),"LONG MEADOW  >","MILL RISE  <");
        }

        const float MillBridgeX=34.8f;

#if UNITY_EDITOR
        public static Vector3[] PostalFootpath => Lane(new(17,-10),new(15,-10.9f),new(13.1f,-9.5f),new(12.61f,-6.8f),
            new(12.65f,2),new(12.15f,6),new(12.0f,12.5f),new(11.2f,18),new(10.6f,24.5f),new(11.5f,32),
            new(8,34),new(3,35),new(.7f,36.2f),new(-1.3f,37.1f),new(-3.45f,37.15f));
        public static Vector3 MillBridgeCentre=>new(MillBridgeX,0,MeadowPainting.BrookZ(MillBridgeX));
        public static Vector3[] WellTrail => Lane(new(11.5f,32),new(8,34),new(3,35),new(-3,34.8f),new(-9,36),
            new(-15,39),new(-23,39.5f),new(-29,41),new(-34,45),new(-37,49),new(-42,51),
            new(-47,51.5f),new(-51,52.6f),new(-54,54),new(-56,56),new(-57,58.7f),new(-57,61));
        // Centre lines serve both the painted ground and the clearance check for roadside props.
        public System.Collections.Generic.IEnumerable<(Vector3[] line,float width,bool cart)> LandscapeRoutes()
        {
            yield return (PostalFootpath,.47f,false);
            yield return (Lane(new(32,32),new(33.4f,34.9f),new(34.8f,38.8f),new(34.8f,48.5f),new(35.3f,51.5f),new(35,54.4f)),.73f,false);
            yield return (WellTrail,.68f,false);
            foreach(var line in FeedRoads)yield return (line,3.15f,true);
            yield return (Lane(new(14,-20),new(58,-20)),3.15f,true);
            yield return (Lane(new(-4.6f,-7.30f),new(-3.35f,-7.82f),new(4.2f,-7.82f),new(8.9f,-7.6f),
                new(10.1f,-6.25f),new(10.28f,-1.8f),new(10.1f,4.25f),new(8.7f,6.56f),new(5.8f,7.25f),
                new(3.7f,7.51f),new(1.1f,7.48f),new(-2.6f,7.46f),new(-4.7f,7.51f)),.54f,false);
            yield return (Lane(new(10.1f,3.1f),new(11.1f,2.55f),new(12.65f,2),new(12.61f,-6.8f),
                new(13.1f,-9.5f),new(16,-11),new(21.8f,-11.2f)),.48f,false);
            yield return (Lane(new(-4.7f,7.51f),new(-8.5f,7.43f),new(-11.7f,6.35f),new(-14.4f,7.6f),new(-16,14)),.76f,false);
            var outer=farmhouse.TransformPoint(new(.24f,0,-7.45f));
            var step=farmhouse.TransformPoint(new(.27f,0,-3.86f));
            yield return (Lane(new(6.7f,7.18f),new(7.6f,10.8f),new(6.9f,14.5f),new(4.6f,18.8f),
                new(2.1f,19.2f),new(outer.x,outer.z),new(step.x,step.z)),.64f,false);
            yield return (Lane(new(13.2f,40),new(12,36),new(11.5f,32),new(11.2f,26),
                new(9.1f,22.1f),new(4.6f,18.8f)),.72f,false);
            yield return (Lane(new(22,51.8f),new(25,51.4f),new(28.9f,53.1f)),.74f,false);
            yield return (Lane(new(28.9f,53.1f),new(31,53.3f),new(35,54.4f),new(43,54.2f),new(54,53),new(71,52)),.91f,false);
        }
#endif

        void Junction(Vector3 foot,string top,string lower)
        {
            var wood=Colour(Pigment.Timber);
            Box("Lane waypost",foot+Vector3.up*.86f,new(.16f,1.72f,.16f),wood);
            foreach(var sign in new[]{(top,1.54f),(lower,1.18f)}){
                var at=foot+Vector3.up*sign.Item2;
                Box("Direction board",at,new(2.3f,.31f,.12f),Colour(Pigment.Shutter));
                Sign(sign.Item1,at+Vector3.back*.069f,.086f);
                Sign(sign.Item1.Replace("<","|").Replace(">","<").Replace("|",">"),at+Vector3.forward*.069f,.086f).rotation=Quaternion.Euler(0,180,0);
            }
        }

        void FieldMargins(MeadowPainting bed)
        {
            void Border(Vector3 a,Vector3 b,int clumps,float width){
                var along=b-a;var side=new Vector3(along.z,0,-along.x).normalized;
                for(int i=0;i<clumps;i++){
                    var p=Vector3.Lerp(a,b,bed.Unit())+side*((bed.Unit()-.5f)*width);
                    bed.Grass(p,.21f+bed.Unit()*.22f,6,.14f);
                    if(i%4==0)bed.Flower(p,.27f+bed.Unit()*.21f,i%5<2);
                }
            }
            Border(new(-6.7f,0,36.8f),new(-4.9f,0,40.2f),43,1.25f);
            for(int i=0;i<3;i++)Canopy("Kitchen orchard",new Vector3(-6.5f+i*3.7f,2.8f,40.9f+i%2*1.6f),new(3.2f,3f,3.3f),i);
            Border(new(15,0,28),new(59,0,28.5f),320,2.1f);
            Border(new(63.9f,0,26),new(64.5f,0,43),90,1.8f);
            Border(new(27,0,49.2f),new(62,0,48),210,2.6f);
            Border(new(83,0,58.2f),new(99,0,58.3f),90,1.0f);
            Border(new(109,0,58.2f),new(145,0,58.3f),180,1.0f);
            Border(new(14,0,-15),new(60,0,-15.8f),160,1.5f);
            // Staggered pollarded willows mark the damp ground below the mill.
            for(int i=0;i<7;i++){
                var p=new Vector3(28+i*4.9f,2.75f,44.4f+1.35f*Mathf.Sin(i*.82f));
                Canopy("Mill brook willow",p,new(2.7f,2.75f,2.6f),i+1);
            }
            bed.Brook();
            var stone=Colour(Pigment.Iron);
            for(int i=0;i<15;i++){
                float x=28+i*2.41f;
                var bank=new Vector3(x,.07f,MeadowPainting.BrookZ(x)+(i%2==0?1:-1)*1.16f);
                Shape("Brook stone",PrimitiveType.Sphere,bank,new(.5f+(i%3)*.15f,.28f,.43f),stone);
                bed.Grass(bank+Vector3.right*.34f,.57f+(i%3)*.1f,13,.22f);
            }
            // Orchard picking crates beside the packing bench.
            var wood=Colour(Pigment.Timber);var apples=Colour(Pigment.Tile);
            for(int i=0;i<3;i++){
                var p=new Vector3(75.7f+i*.86f,0,57.97f+(i%2)*.29f);
                Box("Apple crate floor",p+Vector3.up*.13f,new(.77f,.23f,.64f),wood);
                foreach(int s in new[]{-1,1}){
                    Box("Crate side",p+new Vector3(s*.36f,.32f,0),new(.055f,.22f,.64f),wood);
                    Box("Crate end",p+new Vector3(0,.32f,s*.29f),new(.75f,.22f,.055f),wood);
                }
                for(int j=0;j<6;j++)Shape("Harvest apple",PrimitiveType.Sphere,p+new Vector3((j%3-1)*.20f,.32f+(j%2)*.055f,(j/3-.5f)*.23f),Vector3.one*.23f,apples);
            }
        }
    }
}
