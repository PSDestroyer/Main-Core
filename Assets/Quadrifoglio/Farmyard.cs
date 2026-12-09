using UnityEngine;


namespace Quadrifoglio
{
    public sealed partial class Farmyard : MonoBehaviour
    {
        [field: SerializeField] internal PostcardPaint Paintbox { get; private set; }
        [field: SerializeField] internal SpeakingMouth GrandpaMouth { get; private set; }
        [field: SerializeField] internal FarmFace GrandpaFace {get;private set;}
        [field: SerializeField] public Transform Grandpa { get; private set; }
        [field: SerializeField] public Transform[] Rabbits { get; private set; } = new Transform[3];
        public Transform Rabbit => Rabbits[0];
        [field: SerializeField] public CloverField Field { get; private set; }
        [field: SerializeField] public FodderCart Cart { get; private set; }
        [field: SerializeField] public ToolRack Tools { get; private set; }
        [field: SerializeField] public Transform Ground {get;private set;}
        [field: SerializeField] public Transform Plot { get; private set; }
        public Vector3 ToolCounter => Barn+new Vector3(-4,0,5.3f);
        public Vector3 Counter => new(1, 0, 8.3f);
        internal Material Paint(Color color)
        {
            var mat = Paintbox.NewMaterial();
            mat.color = color;
            return mat;
        }

        Material GroundPaint(Pigment pigment, Vector2 tiling)
        {
            var mat=Paint(Color.white);
            mat.mainTexture=Colour(pigment).mainTexture;
            mat.mainTextureScale=tiling;
            return mat;
        }

        GameObject Shape(string label, PrimitiveType type, Vector3 position, Vector3 size, Material mat, bool solid = false)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = label;
            obj.transform.SetParent(transform, false);
            obj.transform.position = position;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) obj.GetComponent<Collider>().enabled = false;
            return obj;
        }
        GameObject Box(string label, Vector3 p, Vector3 s, Material m, bool solid = false) =>
            Shape(label, PrimitiveType.Cube, p, s, m, solid);

        public void Construct(Material fieldMaterial)
        {
            Paintbox = new PostcardPaint(fieldMaterial);
            canopyPaint=Paintbox.BrushMaterial(.075f);
            for(int i=0;i<crowns.Length;i++) crowns[i]=new MeadowPainting(103+i*13).OrchardTree(i);
            var soil=GroundPaint(Pigment.Earth,new(4.4f,3.2f)); var stone=Colour(Pigment.Grass); var wood=Colour(Pigment.Timber);
            var chalk=Colour(Pigment.Linen); var charcoal=Colour(Pigment.Ink);
            Ground=Box("Ground",new(150,-.21f,85),new(1000,.4f,650),Paintbox.Pasture(),true).transform;
            Plot = Box("Clover plot",new(0,-.045f,0),new(18.9f,.09f,13.9f),soil,true).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                if(side<0){
                    Box("Fence",new(-11.7f,.53f,-3.3f),new(.13f,.14f,13.4f),wood,true);
                    Box("Fence",new(-11.7f,.53f,9.85f),new(.13f,.14f,2.3f),wood,true);
                }
                else {
                    Box("Fence",new(11.7f,.53f,-5.7f),new(.13f,.14f,8.6f),wood,true);
                    Box("Fence",new(11.7f,.53f,8f),new(.13f,.14f,6),wood,true);
                }
                if (side > 0) {
                    Box("Fence",new(-5.1f,.53f,11),new(13.2f,.14f,.13f),wood,true);
                    Box("Fence",new(10.5f,.53f,11),new(2.4f,.14f,.13f),wood,true);
                }
                else
                {
                    Box("Fence",new(-8.75f,.53f,-10),new(5.9f,.14f,.13f),wood,true);
                    Box("Fence",new(.20f,.53f,-10),new(7.2f,.14f,.13f),wood,true);
                    Box("Fence",new(11f,.53f,-10),new(1.4f,.14f,.13f),wood,true);
                }
                for (int i=-10;i<=10;i+=2)
                {
                    if(side>0 ? i+.5f < -1.4f || i+.5f > 5f : i+.5f<3.6f || i+.5f>8.6f) Box("Fence post",new(side*11.7f,.48f,i+.5f),new(.16f,.96f,.16f),wood);
                    if (side > 0 || (i != -4 && (i<4 || i>10))) Box("Fence post",new(i,.48f,side*10.5f+.5f),new(.16f,.96f,.16f),wood);
                }
            }
            Box("Farm counter",Counter+new Vector3(0,.49f,.45f),new(3,.98f,.8f),Colour(Pigment.Shutter),true);
            Box("Countertop",Counter+new Vector3(0,1,.45f),new(3.2f,.1f,1),chalk,true);
            Grandpa = new GameObject("Grandpa").transform;
            Grandpa.SetParent(transform,false);
            Grandpa.position = new Vector3(1,.82f,9.55f);
            FarmClothes.DressFarmer(Grandpa,Paintbox);
            var head=Shape("Head",PrimitiveType.Sphere,new(1,1.94f,9.55f),new(.48f,.55f,.48f),Colour(Pigment.Skin)).transform;
            head.SetParent(Grandpa,true);
            GrandpaMouth=SpeakingMouth.Attach(head,-.20f,charcoal,Colour(Pigment.Tile));
            Shape("Hat brim",PrimitiveType.Cylinder,new(1,2.17f,9.55f),new(.83f,.035f,.75f),Colour(Pigment.Ochre)).transform.SetParent(Grandpa,true);
            Shape("Hat",PrimitiveType.Cylinder,new(1,2.27f,9.55f),new(.49f,.09f,.45f),Colour(Pigment.Ochre)).transform.SetParent(Grandpa,true);
            foreach (int side in new[]{-1,1})
                Shape(side<0?"Left eye":"Right eye",PrimitiveType.Sphere,new(1+side*.085f,1.98f,9.335f),Vector3.one*.045f,charcoal).transform.SetParent(Grandpa,true);
            Paintbox.Plate(FarmPlate.Rabbits,transform,new(1,.56f,8.312f),2.06f,.76f);
            for (int i=0;i<3;i++)
            {
                var p = new Vector3(3.3f+i*.76f,0,8.9f+i%2*.52f);
                var rabbit = new GameObject("Rabbit").transform;
                rabbit.SetParent(transform,false); rabbit.position=p;
                Rabbits[i]=rabbit;
                Shape("Body",PrimitiveType.Sphere,p+new Vector3(0,.23f,0),new(.47f,.43f,.62f),chalk).transform.SetParent(rabbit,true);
                Shape("Head",PrimitiveType.Sphere,p+new Vector3(0,.42f,-.22f),Vector3.one*.34f,chalk).transform.SetParent(rabbit,true);
                Shape("Tail",PrimitiveType.Sphere,p+new Vector3(0,.28f,.29f),Vector3.one*.17f,chalk).transform.SetParent(rabbit,true);
                Shape("Nose",PrimitiveType.Sphere,p+new Vector3(0,.397f,-.38f),new(.064f,.043f,.038f),wood).transform.SetParent(rabbit,true);
                for (int side=-1;side<=1;side+=2)
                {
                    var ear=Shape("Ear",PrimitiveType.Sphere,p+new Vector3(side*.076f,.62f,-.19f),new(.105f,.33f,.102f),chalk).transform;
                    ear.SetParent(rabbit,true);
                    var lining=Shape("Inner ear",PrimitiveType.Sphere,ear.position+new Vector3(0,.013f,-.044f),new(.056f,.23f,.026f),Colour(Pigment.Skin)).transform;
                    lining.SetParent(ear,true);
                    ear.rotation=Quaternion.Euler(i*4,0,-side*(8+i*5));
                    Shape("Eye",PrimitiveType.Sphere,p+new Vector3(side*.106f,.45f,-.343f),Vector3.one*.042f,charcoal).transform.SetParent(rabbit,true);
                    Shape("Hind paw",PrimitiveType.Sphere,p+new Vector3(side*.16f,.095f,.16f),new(.19f,.14f,.27f),chalk).transform.SetParent(rabbit,true);
                }
                if(i==1)Shape("Honey patch",PrimitiveType.Sphere,p+new Vector3(.13f,.32f,.04f),new(.255f,.26f,.36f),Colour(Pigment.Ochre)).transform.SetParent(rabbit,true);
                var face = new GameObject("Face").transform;
                face.SetParent(rabbit,false);
                face.localPosition = new Vector3(0,.36f,-.16f);
                for (int j=rabbit.childCount-1;j>=0;j--)
                {
                    var child=rabbit.GetChild(j);
                    if (child.name is "Head" or "Nose" or "Eye" or "Ear") child.SetParent(face,true);
                }
            }
            Tools = new ToolRack(wood, Paintbox.ForgedIron, Paintbox.PolishedSteel, Paintbox);
            EquipmentBarn();
            ConstructToolStall(wood, Colour(Pigment.Shutter));
            var cart = new GameObject("Fodder cart");
            cart.transform.SetParent(transform,false);
            cart.transform.position = ToolCounter + new Vector3(-2.95f,.03f,0);
            Cart = cart.AddComponent<FodderCart>();
            Cart.Assemble(Colour(Pigment.Shutter),charcoal,Colour(Pigment.Leaf));
            Paintbox.Plate(FarmPlate.Cart,Cart.transform,new(0,.68f,-.566f),.73f,.33f);
            Cart.Dress(Paintbox);
            var placard = ToolCounter + new Vector3(-2.95f,1.38f,.78f);
            Box("Cart price sign",placard,new(1.85f,.34f,.08f),charcoal);
            Sign("CART   " + HarvestLedger.Money(HarvestLedger.CartPrice),placard-Vector3.forward*.051f,.065f);
            // Orchard trees frame the path out of the fold.
            for (int i=0;i<18;i++)
            {
                float angle = i * 2.39996f;
                var p = new Vector3(Mathf.Cos(angle)*(20+2*Mathf.Cos(i)),0,Mathf.Sin(angle)*(18+2*Mathf.Sin(i)));
                // Keep the doorway and the tractor approach clear of orchard trunks.
                if(Mathf.Abs(p.x-Barn.x)<4.2f && p.z>4 && p.z<Barn.z-7)p.x=Barn.x-11;
                if(Mathf.Abs(p.x-Barn.x)<5.7f && p.z<Barn.z && p.z>-23f)p.x=Barn.x-11.5f;
                if(p.x<Petrol.x+2.45f && p.x>Petrol.x-5.65f && Mathf.Abs(p.z-Petrol.z)<3.8f)continue;
                if((Mathf.Abs(p.x-Barn.x)<11.8f && Mathf.Abs(p.z-Barn.z)<9.3f) || (p-Petrol).sqrMagnitude<14)continue;
                if(p.x>3 && p.x<15 && p.z< -9)continue;
                Canopy("Tree crown",p+Vector3.up*3.1f,new(3.2f,2.8f,3f),i);
            }
            // Larger trees frame the field without covering the work area or its approaches.
            foreach(int side in new[]{-1,1}){
                var p=side<0?new Vector3(-7.15f,0,11.35f):new Vector3(11.05f,0,10.9f);
                Canopy("Old pear tree",p+Vector3.up*3.6f,new(5.1f,4.1f,4.7f),side+3);
            }
            foreach(var rabbit in Rabbits)rabbit.position+=RabbitRunOffset;
            var fieldObject = new GameObject("Clover field");
            fieldObject.transform.SetParent(transform,false);
            Field = fieldObject.AddComponent<CloverField>();
            Field.Sow(Colour(Pigment.Clover),Colour(Pigment.Lucky));
            var drill=new Vector3(-10.7f,.04f,12);
            Box("Practice soil",drill+new Vector3(.6f,-.02f,.44f),new(2.05f,.04f,1.65f),soil);
            Field.LayPracticeRow(drill);
            Box("Practice row marker",drill+new Vector3(1.75f,.59f,.7f),new(1.3f,.38f,.09f),wood);
            Box("Practice marker post",drill+new Vector3(1.75f,.29f,.7f),new(.09f,.58f,.09f),wood);
            Sign("PRACTICE ROW",drill+new Vector3(1.75f,.59f,.648f),.076f);
            MeadowLandmarks(wood,Colour(Pigment.Plaster),stone);
            MeadowDetails();
            DressFarm();
        }

        void MeadowLandmarks(Material wood,Material chalk,Material stone)
        {
            for(int i=0;i<Field.Meadows.Parcels.Length;i++)BuildFieldGate(i,wood);
            for(int i=0;i<6;i++){
                var p=new Vector3(14+i*8.5f,0,25);
                Canopy("Mulberry canopy",p+Vector3.up*3.4f,new(5.2f,3.4f,4.4f),i);
            }
            for(int i=0;i<7;i++){
                var bale=Shape("Hay bale",PrimitiveType.Cylinder,new(148+i*11,.9f,57),new(1.8f,1.05f,1.8f),Colour(Pigment.Ochre));
                bale.transform.rotation=Quaternion.Euler(0,i*7,90);
            }
            for(int i=0;i<14;i++){
                var p=new Vector3(69+i%7*14,0,55+i/7*3.5f);
                if(Mathf.Abs(p.x-104)<4 || p.z<56)continue;
                Canopy("Fruit tree",p+Vector3.up*3,new(4,3.2f,4),i);}
            var mill=new Vector3(29,0,56);
            BuildWindmill(mill,wood,chalk,stone);
            Box("Barn waypost",new(-4.65f,.78f,7.98f),new(.13f,1.56f,.13f),wood);
            Box("Barn fingerboard",new(-4.65f,1.44f,7.98f),new(2.9f,.44f,.12f),Colour(Pigment.Tile));
            Sign("<  BARN  /  PETROL",new(-4.65f,1.44f,7.91f),.103f);
            Junction(new(4,0,-7.5f),"RABBIT FARM  >","SOUTH GATE  >");
        }

        void ConstructToolStall(Material wood, Material dark)
        {
            Vector3 p = ToolCounter;
            Box("Tool stall", p + new Vector3(0,.45f,.44f), new(3.5f,.90f,.8f), wood, true);
            Box("Backboard", p + new Vector3(0,1.56f,.79f), new(3.5f,1.5f,.14f), dark, true);
            foreach(int side in new[]{-1,1}){
                Box("Display panel",p+new Vector3(side*.88f,1.58f,.70f),new(1.51f,1.25f,.045f),Colour(Pigment.Linen));
                Box("Display peg",p+new Vector3(side*.88f,1.98f,.67f),new(.24f,.048f,.085f),wood);
            }
            Box("Shop sign", p + new Vector3(0,2.70f,.65f), new(2.34f,.85f,.22f), dark);
            Paintbox.Plate(FarmPlate.Tools,transform,p+new Vector3(0,2.70f,.53f),2.29f,.82f);
            Tools.Display(FieldTool.Rake, transform, p + new Vector3(-.88f,.92f,.49f));
            Tools.Display(FieldTool.Scythe, transform, p + new Vector3(1.02f,.92f,.49f));
            Sign("RAKE   " + HarvestLedger.Money(HarvestLedger.ToolPrice(FieldTool.Rake)), p + new Vector3(-.88f,.62f,.03f), .069f);
            Sign("SCYTHE   " + HarvestLedger.Money(HarvestLedger.ToolPrice(FieldTool.Scythe)), p + new Vector3(.88f,.62f,.03f), .069f);
            Sign("Row   +2 stems", p + new Vector3(-.88f,.35f,.03f), .054f);
            Sign("Swath   +5 stems", p + new Vector3(.88f,.35f,.03f), .054f);
        }

        Transform Sign(string text, Vector3 p, float scale)
        {
            var obj = new GameObject(text);
            obj.transform.SetParent(transform,false); obj.transform.position = p;
            var sign = obj.AddComponent<TextMesh>();
            sign.text = text; sign.anchor = TextAnchor.MiddleCenter; sign.alignment = TextAlignment.Center;
            sign.characterSize = scale; sign.fontSize = 42; sign.color = Color.white;
            obj.transform.localScale = Vector3.one * .37f;return obj.transform;
        }
        void OnDestroy(){Paintbox?.EndSession();}
    }
}
