using UnityEngine;

namespace Quadrifoglio
{
    // Measured in the actor's own coordinates so every seam follows the existing dialogue poses.
    internal sealed class FarmClothes : MonoBehaviour
    {
        Mesh coat;
        static Transform Piece(Transform parent,string name,Vector3 pos,Vector3 size,Material mat,PrimitiveType shape,float roll=0){
            var o=GameObject.CreatePrimitive(shape);o.name=name;o.transform.SetParent(parent,false);
            o.transform.localPosition=pos;o.transform.localScale=size;o.transform.localRotation=Quaternion.Euler(0,0,roll);
            o.GetComponent<Collider>().enabled=false;o.GetComponent<Renderer>().sharedMaterial=mat;return o.transform;
        }
        // Horizontal pattern sections give the shirt shoulders, a waist, and a hem.
        static void Tailor(Transform parent,string name,Vector3[] sections,Material material){
            var o=new GameObject(name);o.transform.SetParent(parent,false);
            const int sides=16;
            var points=new Vector3[sides*sections.Length];var uv=new Vector2[points.Length];
            var tris=new System.Collections.Generic.List<int>();
            for(int r=0;r<sections.Length;r++){
                var section=sections[r];
                for(int j=0;j<sides;j++){
                    float a=(j+.5f)*Mathf.PI*2/sides;
                    int k=r*sides+j;
                    points[k]=new(Mathf.Cos(a)*section.x,section.y,Mathf.Sin(a)*section.z);
                    uv[k]=new((Mathf.Cos(a)+1)*.5f,r/(sections.Length-1f));
                    if(r==0)continue;
                    int n=r*sides+(j+1)%sides;
                    tris.Add(k-sides);tris.Add(k);tris.Add(n);
                    tris.Add(k-sides);tris.Add(n);tris.Add(n-sides);
                }
            }
            for(int j=1;j<sides-1;j++){
                int top=points.Length-sides;
                tris.Add(top);tris.Add(top+j+1);tris.Add(top+j);
                tris.Add(0);tris.Add(j);tris.Add(j+1);
            }
            var mesh=new Mesh{name=name,vertices=points,uv=uv};mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=material;
            o.AddComponent<FarmClothes>().coat=mesh;
        }
        public static void DressFarmer(Transform actor,PostcardPaint paint){
            var shirt=paint.Get(Pigment.Linen);var denim=paint.Get(Pigment.Serge);
            var boot=paint.Get(Pigment.Leather);var brass=paint.Get(Pigment.Brass);var dark=paint.Get(Pigment.Ink);
            Tailor(actor,"Linen work shirt",new Vector3[]{new(.258f,.12f,.19f),new(.34f,.36f,.26f),
                new(.35f,.62f,.24f),new(.315f,.78f,.19f),new(.138f,.91f,.13f)},shirt);
            var hit=actor.gameObject.AddComponent<CapsuleCollider>();hit.center=new(0,.33f,0);hit.height=1.42f;hit.radius=.31f;
            Piece(actor,"Dungaree bib",new(0,.43f,-.218f),new(.49f,.50f,.082f),denim,PrimitiveType.Cube);
            Piece(actor,"Bib pocket",new(0,.46f,-.268f),new(.25f,.16f,.037f),denim,PrimitiveType.Cube);
            Piece(actor,"Pocket welt",new(0,.535f,-.284f),new(.26f,.016f,.018f),brass,PrimitiveType.Cube);
            Piece(actor,"Carpenter pencil",new(.075f,.555f,-.274f),new(.018f,.105f,.022f),paint.Get(Pigment.Tile),PrimitiveType.Cube,-6);
            Piece(actor,"Trouser seat",new(0,.065f,0),new(.64f,.40f,.46f),denim,PrimitiveType.Sphere);
            for(int s=-1;s<=1;s+=2){
                Piece(actor,"Trouser leg",new(s*.158f,-.27f,.012f*s),new(.28f,.31f,.33f),denim,PrimitiveType.Capsule,s*3);
                Piece(actor,"Work boot",new(s*.17f,-.69f,-.064f),new(.29f,.25f,.45f),boot,PrimitiveType.Sphere);
                Piece(actor,"Boot sole",new(s*.17f,-.783f,-.073f),new(.29f,.06f,.45f),dark,PrimitiveType.Sphere);
                Piece(actor,"Brass bib clasp",new(s*.15f,.615f,-.266f),new(.061f,.062f,.027f),brass,PrimitiveType.Sphere);
                Piece(actor,"Shirt collar",new(s*.10f,.814f,-.127f),new(.14f,.17f,.066f),shirt,PrimitiveType.Cube,s*-32);
            }
        }
        public static void DressPostwoman(Transform actor,PostcardPaint paint){
            var navy=paint.Get(Pigment.Serge);var ink=paint.Get(Pigment.Ink);var skin=paint.Get(Pigment.Skin);
            var brass=paint.Get(Pigment.Brass);var leather=paint.Get(Pigment.Leather);
            Tailor(actor,"Tailored postal coat",new Vector3[]{new(.29f,.61f,.198f),new(.235f,.94f,.17f),
                new(.24f,1.10f,.184f),new(.265f,1.28f,.179f),new(.122f,1.45f,.13f)},navy);
            Piece(actor,"Postal scarf",new(0,1.443f,-.013f),new(.26f,.13f,.26f),paint.Get(Pigment.Tile),PrimitiveType.Sphere);
            for(int s=-1;s<=1;s+=2){
                Piece(actor,"Trouser leg",new(s*.136f,.48f,0),new(.18f,.27f,.21f),ink,PrimitiveType.Capsule);
                Piece(actor,"Leather boot",new(s*.136f,.162f,-.039f),new(.203f,.29f,.29f),leather,PrimitiveType.Sphere);
                Piece(actor,"Boot welt",new(s*.136f,.052f,-.057f),new(.207f,.068f,.29f),ink,PrimitiveType.Sphere);
                Piece(actor,"Uniform sleeve",new(s*.265f,1.11f,-.003f),new(.165f,.20f,.196f),navy,PrimitiveType.Capsule,s*9);
                Piece(actor,"Sleeve cuff",new(s*.294f,.87f,-.029f),new(.157f,.12f,.161f),ink,PrimitiveType.Sphere);
                Piece(actor,"Hand",new(s*.292f,.78f,-.032f),new(.132f,.18f,.147f),skin,PrimitiveType.Sphere);
                Piece(actor,"Thumb",new(s*.242f,.79f,-.078f),new(.06f,.099f,.058f),skin,PrimitiveType.Sphere,s*20);
                Piece(actor,"Lapel",new(s*.079f,1.325f,-.15f),new(.09f,.19f,.034f),ink,PrimitiveType.Cube,s*-26);
            }
            for(int i=0;i<3;i++)Piece(actor,"Brass button",new(-.041f,1.16f-i*.15f,-.18f),new(.036f,.036f,.02f),brass,PrimitiveType.Sphere);
        }
        void OnDestroy(){if(coat)Destroy(coat);}
    }
}
