using System.Collections.Generic;
using UnityEngine;


namespace Quadrifoglio
{
    public sealed class Farmyard : MonoBehaviour
    {
        readonly List<Material> materials = new();
        Material surface;
        public Transform Grandpa { get; private set; }
        public Transform[] Rabbits { get; } = new Transform[3];
        public Transform Rabbit => Rabbits[0];
        public CloverField Field { get; private set; }
        public FodderCart Cart { get; private set; }
        public ToolRack Tools { get; private set; }
        public Transform Ground {get;private set;}
        public Transform Plot { get; private set; }
        public Vector3 ToolCounter => new(-4.2f, 0, 8.3f);
        public Vector3 Counter => new(1, 0, 8.3f);
        Material Shade(float v) => Paint(new Color(v,v,v));
        internal Material Paint(Color color)
        {
            var mat = new Material(surface);
            mat.color = color;
            mat.SetFloat("_Smoothness", .08f);
            mat.enableInstancing = true;
            materials.Add(mat);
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
            surface = fieldMaterial;
            var soil = Shade(.32f); var stone = Shade(.47f); var wood = Shade(.37f);
            var chalk = Shade(.78f); var charcoal = Shade(.19f);
            Ground=Box("Ground",new(150,-.21f,85),new(1000,.4f,650),stone,true).transform;
            Plot = Box("Clover plot",new(0,-.045f,0),new(18.9f,.09f,13.9f),soil,true).transform;
            for (int side = -1; side <= 1; side += 2)
            {
                if(side<0) Box("Fence",new(side*11.7f,.53f,.5f),new(.13f,.14f,21),wood,true);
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
                    Box("Fence",new(4.15f,.53f,-10),new(15.1f,.14f,.13f),wood,true);
                }
                for (int i=-10;i<=10;i+=2)
                {
                    Box("Fence post",new(side*11.7f,.48f,i+.5f),new(.16f,.96f,.16f),wood);
                    if (side > 0 || i != -4) Box("Fence post",new(i,.48f,side*10.5f+.5f),new(.16f,.96f,.16f),wood);
                }
            }
            Box("Farm counter",Counter+new Vector3(0,.49f,.45f),new(3,.98f,.8f),wood,true);
            Box("Countertop",Counter+new Vector3(0,1,.45f),new(3.2f,.1f,1),chalk,true);
            Grandpa = new GameObject("Grandpa").transform;
            Grandpa.SetParent(transform,false);
            Grandpa.position = new Vector3(1,.82f,9.55f);
            Shape("Coat",PrimitiveType.Capsule,new(1,1.03f,9.55f),new(.72f,.8f,.55f),charcoal,true).transform.SetParent(Grandpa,true);
            Shape("Head",PrimitiveType.Sphere,new(1,1.94f,9.55f),new(.48f,.55f,.48f),chalk).transform.SetParent(Grandpa,true);
            Shape("Hat brim",PrimitiveType.Cylinder,new(1,2.17f,9.55f),new(.83f,.035f,.75f),wood).transform.SetParent(Grandpa,true);
            Shape("Hat",PrimitiveType.Cylinder,new(1,2.27f,9.55f),new(.49f,.09f,.45f),wood).transform.SetParent(Grandpa,true);
            foreach (int side in new[]{-1,1})
                Shape("Eye",PrimitiveType.Sphere,new(1+side*.085f,1.98f,9.335f),Vector3.one*.045f,charcoal).transform.SetParent(Grandpa,true);
            Sign("RABBIT FARM",new(1,.66f,8.335f),.105f);
            Sign("CLOVER   /   $0.01",new(1,.38f,8.335f),.066f);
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
                    Shape("Ear",PrimitiveType.Sphere,p+new Vector3(side*.075f,.62f,-.19f),new(.09f,.31f,.1f),chalk).transform.SetParent(rabbit,true);
                    Shape("Eye",PrimitiveType.Sphere,p+new Vector3(side*.106f,.45f,-.343f),Vector3.one*.042f,charcoal).transform.SetParent(rabbit,true);
                    Shape("Hind paw",PrimitiveType.Sphere,p+new Vector3(side*.16f,.095f,.16f),new(.19f,.14f,.27f),chalk).transform.SetParent(rabbit,true);
                }
                var face = new GameObject("Face").transform;
                face.SetParent(rabbit,false);
                face.localPosition = new Vector3(0,.36f,-.16f);
                for (int j=rabbit.childCount-1;j>=0;j--)
                {
                    var child=rabbit.GetChild(j);
                    if (child.name is "Head" or "Nose" or "Eye" or "Ear") child.SetParent(face,true);
                }
            }
            Tools = new ToolRack(wood, chalk);
            ConstructToolStall(wood, charcoal);
            var cart = new GameObject("Fodder cart");
            cart.transform.SetParent(transform,false);
            cart.transform.position = ToolCounter + new Vector3(-2.95f,.03f,0);
            Cart = cart.AddComponent<FodderCart>();
            Cart.Assemble(wood,charcoal,chalk);
            var placard = ToolCounter + new Vector3(-2.95f,1.38f,.78f);
            Box("Cart price sign",placard,new(1.85f,.34f,.08f),charcoal);
            Sign("CART   " + HarvestLedger.Money(HarvestLedger.CartPrice),placard-Vector3.forward*.051f,.065f);
            // Distant silhouettes give the graybox a horizon and a recognizable direction.
            for (int i=0;i<18;i++)
            {
                float angle = i * 2.39996f;
                var p = new Vector3(Mathf.Cos(angle)*20,0,Mathf.Sin(angle)*18);
                Box("Trunk",p+Vector3.up*1.2f,new(.44f,2.4f,.44f),wood);
                Shape("Tree crown",PrimitiveType.Sphere,p+Vector3.up*3.1f,new(2.4f,2.8f,2.2f),stone);
            }
            var fieldObject = new GameObject("Clover field");
            fieldObject.transform.SetParent(transform,false);
            Field = fieldObject.AddComponent<CloverField>();
            Field.Sow(Shade(.61f),Paint(new Color(.08f,.82f,.23f)));
            MeadowLandmarks(wood,chalk,stone);
        }

        void MeadowLandmarks(Material wood,Material chalk,Material stone)
        {
            foreach(var p in Field.Meadows.Parcels)
            {
                var entry=p.Origin+new Vector3(.7f,0,-.8f);
                Box("Field sign",entry+Vector3.up*1.25f,new(3.4f,.64f,.13f),wood);
                Box("Post",entry+Vector3.up*.65f,new(.12f,1.3f,.12f),wood);
                Sign(p.Name.ToUpperInvariant(),entry+new Vector3(0,1.28f,-.08f),.095f);
            }
            for(int i=0;i<6;i++){
                var p=new Vector3(14+i*8.5f,0,25);
                Shape("Mulberry trunk",PrimitiveType.Cylinder,p+Vector3.up*1.65f,new(.56f,1.65f,.56f),wood);
                Shape("Mulberry canopy",PrimitiveType.Sphere,p+Vector3.up*3.4f,new(5.2f,3.4f,4.4f),stone);
            }
            for(int i=0;i<7;i++){
                var bale=Shape("Hay bale",PrimitiveType.Cylinder,new(148+i*11,.9f,57),new(1.8f,1.05f,1.8f),wood);
                bale.transform.rotation=Quaternion.Euler(0,i*7,90);
            }
            for(int i=0;i<14;i++){
                var p=new Vector3(69+i%7*14,0,55+i/7*3.5f);
                Box("Orchard trunk",p+Vector3.up*1.5f,new(.45f,3,.45f),wood);
                Shape("Fruit tree",PrimitiveType.Sphere,p+Vector3.up*3,new(4,3.2f,4),stone);}
            var mill=new Vector3(29,0,56);
            Shape("Mill bank",PrimitiveType.Sphere,mill,new(12,3.8f,6),stone);
            Shape("Mill tower",PrimitiveType.Cylinder,mill+Vector3.up*4.8f,new(2.8f,4,2.8f),chalk);
            var hub=mill+new Vector3(0,7,-1.49f);
            for(int i=0;i<4;i++){
                var rot=Quaternion.Euler(0,0,i*90+25);
                var blade=Box("Mill sail",hub+rot*(Vector3.up*1.78f),new(.53f,3.5f,.11f),wood);blade.transform.rotation=rot;}
            var sign= new Vector3(7.6f,1.35f,10.6f);
            Box("Workshop sign",sign,new(3.2f,.62f,.12f),wood);Sign("MACHINERY  /  PETROL",sign+Vector3.back*.07f,.078f);
        }

        void ConstructToolStall(Material wood, Material dark)
        {
            Vector3 p = ToolCounter;
            Box("Tool stall", p + new Vector3(0,.45f,.44f), new(3.5f,.90f,.8f), wood, true);
            Box("Backboard", p + new Vector3(0,1.56f,.79f), new(3.5f,1.5f,.14f), dark, true);
            Box("Shop sign", p + new Vector3(0,2.55f,.65f), new(3.65f,.44f,.22f), dark);
            Sign("TOOLS", p + new Vector3(0,2.55f,.52f), .17f);
            Tools.Display(FieldTool.Rake, transform, p + new Vector3(-.88f,.92f,.49f));
            Tools.Display(FieldTool.Scythe, transform, p + new Vector3(1.02f,.92f,.49f));
            Sign("RAKE   " + HarvestLedger.Money(HarvestLedger.ToolPrice(FieldTool.Rake)), p + new Vector3(-.88f,.62f,.03f), .069f);
            Sign("SCYTHE   " + HarvestLedger.Money(HarvestLedger.ToolPrice(FieldTool.Scythe)), p + new Vector3(.88f,.62f,.03f), .069f);
            Sign("Row   +2 stems", p + new Vector3(-.88f,.35f,.03f), .054f);
            Sign("Swath   +5 stems", p + new Vector3(.88f,.35f,.03f), .054f);
        }

        void Sign(string text, Vector3 p, float scale)
        {
            var obj = new GameObject(text);
            obj.transform.SetParent(transform,false); obj.transform.position = p;
            var sign = obj.AddComponent<TextMesh>();
            sign.text = text; sign.anchor = TextAnchor.MiddleCenter; sign.alignment = TextAlignment.Center;
            sign.characterSize = scale; sign.fontSize = 42; sign.color = Color.white;
            obj.transform.localScale = Vector3.one * .37f;
        }
        void OnDestroy() { foreach (var mat in materials) Destroy(mat); }
    }
}
