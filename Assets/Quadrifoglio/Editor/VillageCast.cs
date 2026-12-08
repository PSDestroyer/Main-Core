using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal static partial class VillageCast
    {
        static TailoredMesh Headwear(Villager v, bool hairOnly=false){
            var m=new TailoredMesh();
            bool enzo=v==Villager.Enzo,ada=v==Villager.Ada,lorenzo=v==Villager.Lorenzo,folk=Folk(v);
            int hair=enzo||v==Villager.Pietro?Silver:ada?14:lorenzo?15:12;
            float half=ada?.099f:lorenzo?.113f:enzo?.120f:.126f;
            Vector3 Scalp(float a,float t){
                float front=Mathf.Cos(a);
                float edge=.003f+.066f*front-.014f*Mathf.Sin(2*a);
                if(enzo) edge+=.023f*Mathf.Max(0,front)*(.65f+.35f*Mathf.Cos(3*a));
                if(lorenzo) edge-=.024f*Mathf.Max(0,front)*(.55f+.45f*Mathf.Sin(3*a));
                float u=t*Mathf.PI*.5f;
                return new(half*Mathf.Sin(a)*Mathf.Cos(u),Mathf.Lerp(edge,ada||lorenzo?.127f:.151f,Mathf.Sin(u)),.006f-.105f*Mathf.Cos(a)*Mathf.Cos(u));
            }
            m.Grid(12,40,hair,(i,j)=>Scalp(-j*Mathf.PI/20,(folk?.63f:1)*i/11f));
            if(enzo){
                // The grandson's source skull is inset where his fringe covered it.
                // Restore Enzo's exposed temples up to the silhouette of his thinning hair.
                int start=m.points.Count;
                m.Grid(6,40,24,(i,j)=>{
                    var edge=Scalp(-j*Mathf.PI/20,0);
                    float depth=i/5f;
                    float radius=Mathf.Lerp(.74f,.996f,Mathf.Sin(depth*Mathf.PI*.5f));
                    return new Vector3(edge.x*radius,edge.y-.047f*(1-depth),.006f+(edge.z-.006f)*radius);
                });
                for(int k=start;k<m.points.Count;k++){
                    var p=m.points[k];
                    m.uvs[k]=TailoredMesh.Swatch(24,.5f-p.x/.26f,(.145f-p.y)/.30f);
                }
            }
            if(!folk){
                // Turn the hairline into the skull, including the high, receding temples.
                m.Grid(3,40,hair,(i,j)=>{
                    var edge=Scalp(-j*Mathf.PI/20,0);
                    return Vector3.Lerp(new Vector3(edge.x*.52f,edge.y+.004f,edge.z*.52f),edge,i*.5f);
                });
            }
            for(int k=0;k<25;k++){
                float a=.70f+k*(2*Mathf.PI-1.4f)/24;
                var end=Scalp(a+.09f,0);
                m.Cord(hair,new[]{Scalp(a-.28f,.54f),Scalp(a-.17f,.35f),Scalp(a,.12f),end+new Vector3(0,-.012f,0)},
                    .005f,.012f,.011f,.002f);
            }
            for(int s=-1;s<=1;s+=2){
                if(folk){
                    m.Cord(10,new[]{new Vector3(s*.11f,-.011f,.003f),new(s*.138f,.006f,.009f),new(s*.167f,.029f,.022f)},
                        .021f,.016f,.0015f);
                    m.Cord(11,new[]{new Vector3(s*.119f,-.006f,-.013f),new(s*.14f,.007f,-.006f),new(s*.158f,.023f,.012f)},.007f,.005f,.001f);
                }
                if(v==Villager.Pietro){
                    m.Cord(hair,new[]{new Vector3(s*.003f,-.056f,-.106f),new(s*.017f,-.055f,-.113f),new(s*.036f,-.059f,-.104f),
                        new(s*.052f,-.056f,-.091f)},.004f,.008f,.008f,.0015f);
                }
                if(enzo){
                    m.Cord(Silver,new[]{new Vector3(0,-.054f,-.108f),new(s*.013f,-.055f,-.109f),
                        new(s*.028f,-.058f,-.105f),new(s*.042f,-.061f,-.094f)},.003f,.0065f,.0045f,.001f);
                }
                if(lorenzo)m.Cord(hair,new[]{new Vector3(s*.106f,.032f,-.041f),new(s*.106f,0,-.042f),new(s*.101f,-.032f,-.035f)},.010f,.012f,.003f);
            }
            if(ada){
                for(int s=-1;s<=1;s+=2){
                    for(int k=0;k<4;k++)m.Cord(k==0?12:hair,new[]{new Vector3(s*.012f,.073f,-.085f),
                        new(s*(.045f+.004f*k),.071f-.003f*k,-.087f),new(s*.079f,.051f-.003f*k,-.069f),
                        new(s*.093f,.020f-.003f*k,-.047f)},.002f,.008f,.008f,.001f);
                }
                m.Bead(hair,new(.027f,-.050f,.102f),new(.049f,.048f,.042f));
                for(int i=0;i<6;i++)Loop(m,i==3?Claret:14,.0028f,new(.027f,-.069f+.007f*i,.102f),Vector3.right*(.041f+.003f*Mathf.Sin(i*.8f)),Vector3.forward*.037f);
            }
            if(lorenzo){
                // A short wave falls forward from the part at his left temple.
                for(int k=0;k<9;k++){
                    float t=k/8f;
                    m.Cord(k%4==0?14:hair,new[]{new Vector3(-.07f+t*.052f,.089f,-.070f),
                        new(-.048f+t*.086f,.077f,-.092f),new(-.018f+t*.091f,.053f+t*.012f,-.095f+t*.023f),
                        new(.004f+t*.079f,.045f+t*.014f,-.096f+t*.032f)},.002f,.009f,.008f,.001f);
                }
            }
            if(hairOnly)return m;
            if(!folk)m=new TailoredMesh();
            if(enzo){
                Vector3 Brim(float a,float r)=>new(.202f*r*Mathf.Cos(a),.088f-.028f*r*r+.010f*Mathf.Sin(2*a+.7f)*r*r,.003f-.167f*r*Mathf.Sin(a));
                m.Grid(6,48,Straw,(i,j)=>Brim(j*Mathf.PI/24,1-i*.10f));
                m.Grid(2,48,Straw,(i,j)=>Brim(-j*Mathf.PI/24,1-i*.47f)-Vector3.up*.006f);
                for(int k=0;k<6;k++){
                    var line=new Vector3[49];for(int j=0;j<49;j++)line[j]=Brim(j*Mathf.PI/24,.64f+k*.069f)+Vector3.up*.0015f;
                    Line(m,k==5?4:8,.0018f,line);
                }
                m.Cut(Straw,0,new(.077f,.129f,.115f,.004f),new(.1f,.126f,.111f,.004f),new(.157f,.105f,.093f,.005f),
                    new(.171f,.091f,.080f,.005f),new(.167f,.058f,.059f,.003f));
                m.Cut(6,0,new(.084f,.128f,.114f,.004f),new(.104f,.127f,.113f,.004f));
            }else if(ada){
                m.Cut(0,0,new(.068f,.111f,.101f,.003f),new(.083f,.125f,.115f,.005f),new(.112f,.130f,.117f,.007f),
                    new(.136f,.105f,.098f,.013f),new(.144f,.066f,.069f,.015f));
                m.Cut(2,0,new(.064f,.114f,.103f,0),new(.081f,.12f,.109f,0));
                m.Bead(2,new(0,.062f,-.087f),new(.107f,.009f,.069f));
                m.Bead(19,new(0,.088f,-.111f),new(.018f,.016f,.004f));
                Line(m,16,.002f,new(-.010f,.092f,-.116f),new(0,.083f,-.116f),new(.010f,.092f,-.116f));
            }else if(lorenzo){
                m.Bead(6,new(0,.072f,-.078f),new(.113f,.011f,.065f));
                m.Cut(4,0,new(.068f,.116f,.099f,0),new(.087f,.137f,.123f,-.013f),
                    new(.104f,.135f,.129f,-.014f),new(.134f,.095f,.087f,.007f),new(.143f,.041f,.038f,.018f));
                for(int s=-1;s<=1;s+=2){
                    Line(m,5,.0025f,new(s*.034f,.141f,.013f),new(s*.077f,.13f,-.038f),new(s*.093f,.111f,-.093f));
                    m.Bead(6,new(s*.045f,.103f,-.128f),new(.033f,.027f,.009f));
                    m.Bead(38,new(s*.045f,.104f,-.136f),new(.026f,.020f,.004f));
                    Loop(m,19,.003f,new(s*.045f,.104f,-.138f),Vector3.right*.029f,Vector3.up*.022f);
                }
                Line(m,6,.005f,new(-.022f,.107f,-.137f),new(0,.117f,-.143f),new(.022f,.107f,-.137f));
            }else{
                int coat=Coat(v);float side=v is Villager.Pietro or Villager.Sage?-1:1;
                m.Cut(coat,0,new(.057f,.127f,.111f,0),new(.07f,.139f,.120f,0),new(.085f,.132f,.114f,.005f));
                // Overlapping horizontal sections carry the crown continuously out of the hatband.
                Vector3[] crown={new(0,.077f,.128f),new(side*.001f,.099f,.130f),new(side*.012f,.127f,.117f),
                    new(side*.031f,.156f,.091f),new(side*.055f,.173f,.058f),new(side*.072f,.182f,.023f)};
                m.Grid(crown.Length,32,coat,(i,j)=>new Vector3(crown[i].x+crown[i].z*Mathf.Cos(j*Mathf.PI/16),crown[i].y,
                    .008f+.023f*i/5f-crown[i].z*.92f*Mathf.Sin(j*Mathf.PI/16)));
                m.Cord(coat,new[]{new Vector3(side*.058f,.165f,.024f),new(side*.084f,.172f,.026f),new(side*.111f,.16f,.028f),
                    new(side*.126f,.131f,.029f)},.043f,.036f,.025f,.003f);
                Loop(m,coat==Olive?8:Flax,.003f,new(0,.073f,0),Vector3.right*.136f,Vector3.forward*.118f);
                if(v==Villager.Merchant)m.Bead(19,new(.127f,.123f,.029f),new(.014f,.013f,.012f));
            }
            return m;
        }

        static Transform Anchor(Transform parent,string name,Vector3 at,float scale=1){
            var node=parent.Find(name);if(!node){node=new GameObject(name).transform;node.SetParent(parent,false);}node.localPosition=at;node.localScale=Vector3.one*scale;return node;
        }
        static T Ensure<T>(Transform t) where T:Component
        {
            return t.TryGetComponent<T>(out var component)?component:t.gameObject.AddComponent<T>();
        }
        static void Display(Transform t,Mesh mesh,Material material){
            var filter=Ensure<MeshFilter>(t);
            filter.sharedMesh=mesh;
            var renderer=Ensure<MeshRenderer>(t);
            renderer.sharedMaterial=material;renderer.enabled=true;
        }
        static Villager Visitor(Transform t){
            return t.parent.name switch{
                "Piskie at the last footprint"=>Villager.Nino,"The wall spriggan"=>Villager.Pietro,"Matchbox fair"=>Villager.Merchant,
                "Supper guest 1"=>Villager.Chestnut,"Supper guest 2"=>Villager.Sage,"Supper guest 3"=>Villager.Indigo,
                "Little People at supper"=>t.localPosition.x<0?Villager.Chestnut:Villager.Sage,
                _=>throw new System.InvalidOperationException("Unknown visitor at "+t.parent.name)};
        }
        internal static void Dress(FieldSession session)
        {
            var cast=session.GetComponentsInChildren<Transform>(true).Where(t=>t.name is "Grandpa" or "Ada" or "The restorer" or "Visitor").ToArray();
            if(cast.All(t=>t.Find("Tailored figure") && AssetDatabase.Contains(t.Find("Tailored figure").GetComponent<MeshFilter>().sharedMesh)))return;
            var source=AssetDatabase.LoadAllAssetsAtPath(Art+"ReturningGrandson.obj").OfType<Mesh>().Single(m=>m.name=="Head");
            var ink=Paint();
            var models=new Dictionary<(Villager,string),Mesh>();
            foreach(var actor in cast){
                // The baked cast is complete when the scene is opened again; edits before its first save may be previewed repeatedly.
                if(actor.Find("Tailored figure") && AssetDatabase.Contains(actor.Find("Tailored figure").GetComponent<MeshFilter>().sharedMesh))continue;
                var v=actor.name switch{"Grandpa"=>Villager.Enzo,"Ada"=>Villager.Ada,"The restorer"=>Villager.Lorenzo,_=>Visitor(actor)};
                bool folk=Folk(v),enzo=v==Villager.Enzo,ada=v==Villager.Ada;
                var headBase=ada?actor.Find("Head pivot"):actor;
                var head=folk?actor.Find("Face"):headBase.Find("Head");
                var position=head.localPosition;
                var eye=headBase.Find("Left eye");
                foreach(var old in actor.GetComponentsInChildren<MeshRenderer>(true)){
                    if(ada && (old.name is "Mailbag" or "Satchel flap" or "Satchel buckle" || old.transform.parent.name=="Stowaway ears"))continue;
                    old.enabled=false;
                }
                Mesh Shared(string label,System.Func<Mesh> make){
                    if(!models.TryGetValue((v,label),out var mesh)){mesh=make();models.Add((v,label),mesh);}
                    return mesh;
                }
                var clothes=Anchor(actor,"Tailored figure",enzo?Vector3.down*.82f:Vector3.zero,enzo?1.155f:ada||folk?1:1.034f);
                bool serving=actor.parent.name.StartsWith("Supper guest");
                var outfit=Shared(serving?"At supper":"Outfit",()=>(folk?LittleCoat(v,serving):WorkClothes(v)).Finish(v+" work clothes"));
                Display(clothes,outfit,ink);
                if(ada){
                    var mail=new TailoredMesh();
                    Line(mail,6,.022f,new(.18f,.875f,-.101f),new(.213f,.928f,-.162f),new(.268f,.934f,-.193f));
                    for(int k=0;k<12;k++){
                        float x=.108f+k*.025f;
                        Line(mail,8,.0018f,new(x,.817f,-.309f),new(x+.014f,.817f,-.309f));
                    }
                    mail.Panel(16,new(.16f,.964f,-.221f),new(.285f,.972f,-.223f),new(.294f,1.002f,-.219f),new(.167f,.996f,-.219f));
                    mail.Panel(17,new(.267f,.993f,-.224f),new(.281f,.993f,-.224f),new(.282f,.981f,-.224f),new(.268f,.981f,-.224f));
                    Display(Anchor(actor,"Mailbag stitching and letter",Vector3.zero),mail.Finish("Ada's stamped letter and bag binding"),ink);
                }
                if(enzo)Display(Anchor(actor.Find("Grandpa's picking arm"),"Articulated shirt and hand",Vector3.zero),PickingArm().Finish("Enzo's picking sleeve and fingers"),ink);
                if(v==Villager.Nino){
                    var bulb=actor.parent.Find("A brass lantern");bulb.GetComponent<MeshRenderer>().enabled=false;
                    var lantern=new TailoredMesh();
                    lantern.Cut(5,0,new(-.068f,.049f,.044f,0),new(-.059f,.055f,.048f,0),new(-.050f,.043f,.038f,0));
                    lantern.Cut(19,0,new(.037f,.056f,.048f,0),new(.045f,.055f,.049f,0),new(.061f,.028f,.025f,0),new(.07f,.021f,.021f,0));
                    lantern.Bead(9,new(0,-.015f,0),new(.025f,.036f,.022f));
                    for(int i=0;i<4;i++){
                        float a=(i+.5f)*Mathf.PI*.5f;
                        Line(lantern,19,.004f,new(.046f*Mathf.Cos(a),-.054f,.04f*Mathf.Sin(a)),new(.046f*Mathf.Cos(a),.041f,.04f*Mathf.Sin(a)));
                    }
                    Loop(lantern,19,.004f,new(0,.075f,0),Vector3.right*.038f,Vector3.up*.030f);
                    Display(Anchor(actor,"Nino's hand lantern",new(.226f,.181f,-.069f)),lantern.Finish("Lantern and bail"),ink);
                }
                if(serving){
                    // The original moving palm is also the target for the stem and the dishcloth.
                    var palm=actor.parent.Find("Serving hand");palm.GetComponent<MeshRenderer>().enabled=false;
                    var hand=Anchor(palm,"Serving fingers",Vector3.zero);
                    hand.localScale=new(6.8f,8.9f,7.65f);hand.localRotation=Quaternion.Euler(50,0,-20);
                    var fingers=new TailoredMesh();Hand(fingers,Vector3.zero,-1,1);Display(hand,fingers.Finish(v+" sharing hand"),ink);
                    var sleeve=Anchor(actor.parent,"Reaching sleeve",new(-.052f,.148f,0));
                    var wool=new TailoredMesh();wool.Cut(Coat(v),0,new(0,.016f,.016f,0),new(.18f,.023f,.023f,0),
                        new(.56f,.020f,.021f,.005f),new(.93f,.014f,.014f,0));
                    Display(sleeve,wool.Finish(v+" reaching sleeve"),ink);
                    (Ensure<SupperSleeve>(sleeve)).Fit(palm);
                }
                float size=folk?1.32f:enzo?1.43f:ada?1.25f:1.36f;
                var frame=Anchor(headBase,"Painted portrait",position,size);
                var face=Ensure<SkinnedMeshRenderer>(frame);
                face.sharedMaterial=ink;face.sharedMesh=Shared("Portrait",()=>Sculpt(source,v));face.localBounds=face.sharedMesh.bounds;
                (Ensure<VillagePortrait>(frame)).Bind(face,folk?null:head,eye,.6f+(int)v*.43f);
                Display(Anchor(frame,"Hair and headwear",Vector3.zero),Shared("Hat",()=>Headwear(v).Finish(v+" headwear")),ink);
                if(!folk)Display(Anchor(frame,"Hair",Vector3.zero),Headwear(v,true).Finish(v+" hair"),ink);
            }
        }
    }
}
