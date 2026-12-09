using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class Farmyard
    {
        internal static readonly Vector3 DishSite=new(36,0,-28.15f);
        internal static readonly Vector3 RabbitRunOffset=DishSite-new Vector3(3.44f,0,8.31f);
        [field: SerializeField] internal Transform Dish {get;private set;}
        internal static readonly Vector3 FoldDishSite=new(3.85f,0,8.21f);
        [field: SerializeField] internal Transform FoldDish {get;private set;}
        [field: SerializeField] internal Transform FoldRabbit {get;private set;}
        internal Transform NearestDish(Vector3 at)=>(at-FoldDish.position).sqrMagnitude<(at-Dish.position).sqrMagnitude?FoldDish:Dish;
        Mesh dishMesh;

        // Each road runs toward the next junction on the way to the feeding yard.
        static Vector3[] Lane(params Vector2[] points)=>System.Array.ConvertAll(points,p=>LanePoint(p.x,p.y));
        static readonly Vector3[][] FeedRoads={
            Lane(new(14,-20),new(18,-22),new(22,-27),new(26,-31),new(36,-31)),
            Lane(new(58,-20),new(54,-22),new(50,-27),new(46,-31),new(36,-31)),
            Lane(new(-16,14),new(-16,-12),new(-15,-16),new(-12,-19),new(-7,-20),new(14,-20)),
            Lane(new(22,-8.45f),new(22,-15),new(21,-19),new(18,-22)),
            Lane(new(145,-12.45f),new(145,-17),new(82,-17),new(72,-17),new(69,-19),new(63,-20),new(58,-20)),
            Lane(new(82,-12.45f),new(82,-17)),
            Lane(new(153,59.55f),new(153,56),new(149,54.5f),new(104,54.5f),new(76,54.5f),new(71,52),new(69,48),new(69,35),new(69,-19)),
            Lane(new(104,59.55f),new(104,54.5f)),
            Lane(new(22,59.55f),new(22,55),new(19,51),new(15,49),new(12,45),new(12,40),new(16,35),new(26,32),new(48,32),new(61,34),new(69,35)),
            Lane(new(7,-7.4f),new(7,-13),new(9,-17),new(14,-20))
        };

        internal Vector3 FeedingWaypoint(Vector3 position,Vector3 vehicleHeading)
        {
            var flat=new Vector3(position.x,0,position.z);
            foreach(var p in Field.Meadows.Parcels)
                if(p.Bounds.Contains(new Vector2(flat.x,flat.z)))return p.Entrance+Vector3.back*2;
            if(Mathf.Abs(flat.x)<11.65f && flat.z>=-9.8f && flat.z<=11)return new Vector3(7,0,-12);
            bool inYard=Mathf.Abs(flat.x-DishSite.x)<10.4f && flat.z>=-34.5f && flat.z<=DishSite.z+.38f;
            if(inYard){
                if(vehicleHeading==Vector3.zero)return DishSite;
                float side=vehicleHeading.x>=0?1:-1;
                return new Vector3(DishSite.x+4.7f*side,0,-31);
            }
            if(flat.x>22 && flat.x<50 && flat.z>=-24 && flat.z< -16)
                return flat.x<36?LanePoint(18,-22):LanePoint(54,-22);
            float best=float.MaxValue;var next=DishSite;
            foreach(var road in FeedRoads){
                if((flat-road[road.Length-1]).sqrMagnitude<10)continue;
                for(int i=1;i<road.Length;i++){
                    var track=road[i]-road[i-1];
                    float t=Mathf.Clamp01(Vector3.Dot(flat-road[i-1],track)/track.sqrMagnitude);
                    var foot=road[i-1]+track*t;
                    float distance=(flat-foot).sqrMagnitude;
                    if(distance>=best)continue;
                    best=distance;
                    next=distance>36?foot:Vector3.MoveTowards(foot,road[i],8);
                    if(distance<=36 && (next-flat).sqrMagnitude<9 && i+1<road.Length)next=Vector3.MoveTowards(road[i],road[i+1],7);
                }
            }
            return next;
        }

        void RabbitFarm()
        {
            var oak=Colour(Pigment.Timber);var cream=Colour(Pigment.Linen);var green=Paintbox.WorkshopEnamel;
            var tile=Colour(Pigment.Tile);var iron=Paintbox.ForgedIron;
            void Board(string name,float x,float y,float z,float w,float h,float depth,Material mat,bool solid=false)=>
                Box(name,DishSite+new Vector3(x,y,z),new(w,h,depth),mat,solid);
            void RoadSign(Vector3 at,float yaw,string text){
                var turn=Quaternion.Euler(0,yaw,0);
                Box("Rabbit road signpost",at+Vector3.up*.92f,new(.115f,1.84f,.115f),oak);
                Box("Rabbit road fingerboard",at+Vector3.up*1.62f,new(3.25f,.46f,.12f),green).transform.rotation=turn;
                Sign(text,at+Vector3.up*1.62f+turn*Vector3.back*.071f,.14f).rotation=turn;
            }
            RoadSign(new(-12.4f,0,8),180,"RABBIT FARM   AHEAD");
            RoadSign(new(14.4f,0,-23.8f),90,"RABBIT FARM   >");
            RoadSign(new(57.8f,0,-23.8f),-90,"<   RABBIT FARM");
            RoadSign(new(65.4f,0,-14.8f),180,"RABBIT FARM   >");
            foreach(int side in new[]{-1,1})
                Board("Whitewashed trailer alignment board",side*2.95f,.058f,-1.575f,.15f,.037f,4.45f,cream);
            // Two tall portals frame a clear drive-through. The rabbit run occupies the north side.
            foreach(int end in new[]{-1,1}){
                float x=end*10;
                foreach(float z in new[]{-6.1f,.4f}){
                    Board("Farm gatepost",x,2.14f,z,.24f,4.28f,.24f,oak,true);
                    Board("Gatepost shoe",x,.24f,z,.34f,.48f,.34f,iron);
                }
                Board("Gate lintel",x,4.21f,-2.85f,.29f,.23f,6.9f,oak);
                Board("Rabbit farm enamel sign",x,3.83f,-2.85f,.16f,.69f,4.05f,green);
                foreach(int face in new[]{-1,1})
                    Sign("RABBIT FARM",DishSite+new Vector3(x+face*.086f,3.84f,-2.85f),.21f).rotation=Quaternion.Euler(0,-face*90,0);
            }
            for(int row=0;row<2;row++){
                float h=.28f+row*.39f;
                Board("Paddock rail",0,h,5.3f,19.8f,.115f,.13f,oak,true);
                foreach(int s in new[]{-1,1}){
                    Board("Run end rail",s*9.85f,h,2.75f,.12f,.115f,5.1f,oak,true);
                    Board("Feeding rail",s*5.8f,h,.57f,7.9f,.10f,.12f,cream,true);
                }
            }
            for(int j=-4;j<=4;j++){
                Board("Paddock post",j*2.42f,.53f,5.3f,.15f,1.06f,.15f,oak);
                if(j!=0)Board("Feeding rail post",j*2.42f,.47f,.57f,.15f,.94f,.15f,green);
            }
            // The lane runs inside the yard fence, with an open tractor gate at each end.
            for(int j=-4;j<=4;j++)Board("Yard palisade post",j*2.42f,.54f,-6.15f,.14f,1.08f,.14f,oak,true);
            foreach(float h in new[]{.34f,.75f})Board("Yard boundary rail",0,h,-6.15f,19.8f,.09f,.11f,cream,true);
            // The hutch and its covered hay rack sit behind the feeding rail.
            foreach(int side in new[]{-1,1}){
                float x=side*5.7f;
                Board("Hutch floor",x,.30f,2.85f,3.85f,.15f,1.55f,oak);
                Board("Hutch siding",x,.92f,3.55f,3.85f,1.26f,.14f,green);
                for(int j=-1;j<=1;j++){
                    Board("Hutch divider",x+j*1.72f,.82f,2.86f,.10f,1.10f,1.45f,oak);
                    Board("Hutch sill",x+j*1.25f,.46f,2.12f,1.16f,.18f,.12f,cream);
                }
                for(int pen=-1;pen<=1;pen++){
                    float front=x+pen*1.20f;
                    Board("Nest box front",front,.83f,2.23f,.95f,.65f,.10f,green);
                    Shape("Arched nest opening",PrimitiveType.Sphere,DishSite+new Vector3(front,.71f,2.164f),new(.48f,.44f,.055f),Colour(Pigment.Ink));
                    Board("Nest landing",front,.50f,2.04f,.77f,.075f,.40f,oak);
                }
                for(int slope=-1;slope<=1;slope+=2)
                    Box("Hutch pantiles",DishSite+new Vector3(x,1.61f,2.86f+slope*.47f),new(4.13f,.13f,1.12f),tile).transform.rotation=Quaternion.Euler(slope*22,0,0);
            }
            Dish=new GameObject("Rabbits' feeding dish").transform;Dish.SetParent(transform,false);Dish.position=DishSite;
            // Revolve an actual shallow basin, including its rolled lip and glazed interior.
            Vector2[] profile={new(.03f,.04f),new(.72f,.04f),new(.91f,.13f),new(1f,.36f),new(.985f,.415f),new(.93f,.425f),new(.885f,.36f),new(.72f,.19f),new(0,.16f)};
            const int n=56;var verts=new Vector3[n*profile.Length];var uv=new Vector2[verts.Length];
            var tris=new System.Collections.Generic.List<int>[] {new(),new(),new()};
            for(int ring=0;ring<profile.Length;ring++)for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n;int k=ring*n+i;
                verts[k]=new(1.63f*profile[ring].x*Mathf.Cos(a),profile[ring].y,.81f*profile[ring].x*Mathf.Sin(a));
                uv[k]=new((float)i/n,ring*.16f);
                if(ring==profile.Length-1)continue;
                int b=ring*n+(i+1)%n;tris[ring<3?0:ring<5?1:2].AddRange(new[]{k,k+n,b,b,k+n,b+n});
            }
            dishMesh=new Mesh{name="Glazed rabbit feeding basin",vertices=verts,uv=uv,subMeshCount=3};
            for(int i=0;i<3;i++)dishMesh.SetTriangles(tris[i],i);dishMesh.RecalculateNormals();
            Dish.gameObject.AddComponent<MeshFilter>().sharedMesh=dishMesh;
            Dish.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{green,Paintbox.TurnedBrass,cream};
            var hit=Dish.gameObject.AddComponent<BoxCollider>();hit.center=Vector3.up*.22f;hit.size=new(3.2f,.43f,1.60f);
            GrandpaFeeder(oak,cream,green,tile);
            Board("Feeding dish nameplate",-3.15f,1.12f,.57f,3.15f,.40f,.09f,green);
            foreach(int s in new[]{-1,1})Board("Feeding dish sign peg",-3.15f+s*1.25f,.58f,.57f,.09f,1.14f,.09f,oak);
            Sign("FEEDING DISH   ·   0.01 CC / STEM",DishSite+new Vector3(-3.15f,1.12f,.515f),.092f);
            for(int s=-1;s<=1;s+=2)Board("Feed lane edge",0,.045f,-2.85f+s*1.62f,7.6f,.018f,.085f,cream);
        }

        void GrandpaFeeder(Material oak,Material cream,Material enamel,Material tile)
        {
            FoldDish=Instantiate(Dish,transform);
            FoldDish.name="Grandpa's feeding dish";
            FoldDish.position=FoldDishSite;FoldDish.localScale=new(.52f,.86f,.70f);
            FoldRabbit=Instantiate(Rabbits[1],transform);
            FoldRabbit.name="Grandpa's rabbit";FoldRabbit.position=FoldDishSite+new Vector3(.29f,0,.90f);
            var back=FoldDishSite+Vector3.forward*1.79f;
            Box("Rabbit shelter back",back+Vector3.up*.52f,new(2.02f,.99f,.10f),oak);
            foreach(int side in new[]{-1,1}){
                Box("Shelter cheek",back+new Vector3(side*.98f,.23f,-.57f),new(.08f,.46f,1.19f),cream);
                Box("Shelter post",back+new Vector3(side*.97f,.55f,-.94f),new(.09f,1.1f,.09f),oak);
            }
            Box("Rabbit shelter roof",back+new Vector3(0,1.17f,-.49f),new(2.24f,.11f,1.41f),tile).transform.rotation=Quaternion.Euler(-9,0,0);
            Box("Hutch feeding sign",back+new Vector3(0,.98f,-1.12f),new(1.91f,.33f,.07f),enamel);
            Sign("CLOVER   ·   0.01 CC / STEM",back+new Vector3(0,.98f,-1.161f),.084f);
        }
    }
}
