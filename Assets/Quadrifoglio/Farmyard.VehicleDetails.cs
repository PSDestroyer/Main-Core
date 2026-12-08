#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    sealed partial class Coachwork
    {
        static Vector3 CirclePoint(Vector3 center,Vector3 right,Vector3 up,float angle)
            =>center+right*Mathf.Cos(angle)+up*Mathf.Sin(angle);

        void Ring(Material finish,Vector3 center,Vector3 right,Vector3 up,float thickness,int segments=28)
        {
            var path=new Vector3[segments+1];
            for(int i=0;i<segments;i++)path[i]=CirclePoint(center,right,up,i*2*Mathf.PI/segments);
            path[segments]=path[0];
            Pipe(finish,thickness,path);
        }

        // Normalized to the shared wheel die. Its Y axis is the axle; its crown radius is 0.5.
        internal static void FitFieldTyres(Transform tractor,Transform mower)
        {
            var wheels=tractor.GetComponentsInChildren<Transform>(true).Concat(mower.GetComponentsInChildren<Transform>(true))
                .Where(w=>w.name=="Wheel" && w.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh.name=="Chevron tyre with enamel rim").ToArray();
            if(wheels.Length==0)throw new System.InvalidOperationException("Expected the field wheels before fitting the tread.");
            const string name="Raised herringbone tread";
            var existing=wheels[0].Find(name);
            var mesh=existing?existing.GetComponent<MeshFilter>().sharedMesh:new Mesh{name=name};
            var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});
                uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            for(int lug=0;lug<16;lug++)for(int side=-1;side<=1;side+=2){
                Vector3 Point(float t,float u,bool top){
                    float a=(lug+(side>0?.22f:0))*2*Mathf.PI/16+t*.19f+u*(top?.060f:.083f);
                    float r=Mathf.Lerp(.484f,.466f,t)+(top?.035f:0);
                    return new(r*Mathf.Cos(a),side*Mathf.Lerp(.05f,.86f,t),r*Mathf.Sin(a));
                }
                // Wind the outward faces identically on both halves of the V.
                for(int k=0;k<3;k++){
                    float a=k/3f,b=(k+1)/3f;
                    Vector3 A(float t,float u,bool high)=>Point(t,side*u,high);
                    Quad(A(a,-1,true),A(b,-1,true),A(b,1,true),A(a,1,true));
                    Quad(A(a,-1,false),A(b,-1,false),A(b,-1,true),A(a,-1,true));
                    Quad(A(a,1,true),A(b,1,true),A(b,1,false),A(a,1,false));
                    if(k==0)Quad(A(a,1,false),A(a,-1,false),A(a,-1,true),A(a,1,true));
                    if(k==2)Quad(A(b,-1,false),A(b,1,false),A(b,1,true),A(b,-1,true));
                }
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();
            foreach(var wheel in wheels){
                var tread=wheel.Find(name);
                if(!tread){
                    tread=new GameObject(name).transform;tread.SetParent(wheel,false);
                    tread.gameObject.AddComponent<MeshFilter>();tread.gameObject.AddComponent<MeshRenderer>();
                }
                tread.GetComponent<MeshFilter>().sharedMesh=mesh;
                tread.GetComponent<MeshRenderer>().sharedMaterial=wheel.GetComponent<MeshRenderer>().sharedMaterials[0];
            }
            UnityEditor.EditorUtility.SetDirty(mesh);
        }

        // A turned fitting with a bevel and a closed face, oriented along the fastening axis.
        void Stud(Material finish,Vector3 center,Vector3 normal,float radius,float depth,int segments=8)
        {
            Vector3 guide=Mathf.Abs(normal.y)<.9f?Vector3.up:Vector3.forward;
            Vector3 across=Vector3.Cross(guide,normal).normalized;
            Vector3 up=Vector3.Cross(normal,across);
            Surface(finish,4,segments,(i,j)=>{
                float r=i==3?0:i==2?.82f:1;
                float d=i==0?0:i==1?.72f:1;
                return CirclePoint(center+normal*(d*depth),across*(radius*r),up*(radius*r),j*2*Mathf.PI/segments);
            },true);
        }

        void RibbedLamp(Vector3 center,float radius,float lensDepth)
        {
            Ring(p.chrome,center,Vector3.right*radius,Vector3.up*radius,.008f);
            for(int j=-3;j<=3;j++){
                float x=j*.22f,span=Mathf.Sqrt(1-x*x)*.91f;
                var flute=new Vector3[7];
                for(int k=0;k<flute.Length;k++){
                    float y=Mathf.Lerp(-span,span,k/6f);
                    float bulge=Mathf.Sqrt(Mathf.Max(0,1-x*x-y*y));
                    flute[k]=center+new Vector3(x*radius,y*radius,bulge*lensDepth+.0035f);
                }
                Pipe(p.ivory,.0032f,flute);
            }
        }

        internal void TractorHardware()
        {
            Retire("Bumper iron");
            var brass=vehicle.Find("Steering column head/Steering wheel/Horn boss");
            var warmMetal=brass.GetComponent<Renderer>().sharedMaterial;
            // Interlocking ballast plates and two towing eyes define the front below the grille.
            for(int k=0;k<4;k++){
                float y=.534f+k*.032f;
                Shell(p.iron,.40f,new Vector4[]{new(1.34f,.44f,y,y+.031f),new(1.51f,.52f,y,y+.031f),
                    new(1.60f,.455f,y+.002f,y+.029f)});
            }
            for(int side=-1;side<=1;side+=2){
                float x=.322f*side;
                Pipe(p.chrome,.020f,new(x-.042f,.625f,1.53f),new(x-.042f,.65f,1.64f),new(x-.028f,.647f,1.683f),
                    new(x+.028f,.647f,1.683f),new(x+.042f,.65f,1.64f),new(x+.042f,.625f,1.53f));
                Stud(warmMetal,new(x,.588f,1.604f),Vector3.forward,.023f,.012f,6);
                RibbedLamp(new(side*.46f,1.18f,1.564f),.0925f,.0425f);
                // Toggle catches hook the bonnet flange to the engine cradle.
                foreach(float z in new[]{.31f,.89f}){
                    Vector3 sideAxis=Vector3.right*side;
                    Pipe(p.iron,.014f,new(side*.515f,.737f,z),new(side*.54f,.782f,z),new(side*.54f,.856f,z));
                    Ring(p.chrome,new(side*.544f,.835f,z),Vector3.forward*.023f,Vector3.up*.047f,.006f);
                    Stud(warmMetal,new(side*.541f,.791f,z),sideAxis,.018f,.010f,6);
                }
            }
            // A slotted heat shield stands clear of the black silencer and its top flap.
            Vector3 stack=new(.36f,1.61f,.94f);
            for(int k=0;k<3;k++)
                Ring(p.chrome,stack+Vector3.up*((k-1)*.148f),Vector3.right*.097f,Vector3.forward*.097f,.009f);
            for(int j=0;j<12;j++){
                float a=j*Mathf.PI/6;
                Surface(p.chrome,2,4,(i,k)=>CirclePoint(stack+Vector3.up*(i==0?-.148f:.148f),
                    Vector3.right*.097f,Vector3.back*.097f,a+(k/3f-.5f)*.25f));
            }
            // A strapped tool locker sits on two saddles above the left rear mudguard.
            const float lockerX=-.73f;
            foreach(float z in new[]{-.83f,-.46f})
                Pipe(p.iron,.027f,new(lockerX-.12f,1.19f,z),new(lockerX-.12f,1.239f,z),new(lockerX+.12f,1.239f,z),new(lockerX+.12f,1.19f,z));
            Shell(p.wine,.46f,new Vector4[]{new(-.929f,.132f,1.24f,1.396f),new(-.90f,.15f,1.235f,1.408f),
                new(-.396f,.15f,1.235f,1.408f),new(-.367f,.132f,1.24f,1.396f)},lockerX);
            Shell(p.red,.43f,new Vector4[]{new(-.937f,.135f,1.396f,1.416f),new(-.90f,.155f,1.394f,1.435f),
                new(-.395f,.155f,1.394f,1.435f),new(-.36f,.135f,1.396f,1.416f)},lockerX);
            Pipe(p.chrome,.011f,new(lockerX,1.43f,-.72f),new(lockerX,1.467f,-.705f),new(lockerX,1.467f,-.60f),new(lockerX,1.43f,-.585f));
            foreach(float z in new[]{-.79f,-.51f})
                Ring(warmMetal,new(lockerX-.152f,1.389f,z),Vector3.forward*.018f,Vector3.up*.026f,.0045f,12);
            // Ignition barrel and key on a sloping panel below the existing fuel instrument.
            Shell(p.wine,.58f,new Vector4[]{new(.255f,.137f,1.337f,1.456f),new(.40f,.126f,1.32f,1.45f)},.383f);
            Vector3 panel=new(.383f,1.397f,.234f),normal=new Vector3(0,.34f,-.94f).normalized;
            Vector3 vertical=Vector3.Cross(Vector3.right,normal).normalized;
            Vector3 P(float x,float y)=>panel+Vector3.right*x+vertical*y;
            Panel(p.iron,new[]{P(-.132f,.052f),P(.132f,.052f),P(.132f,-.052f),P(-.132f,-.052f)});
            for(int s=-1;s<=1;s+=2)Stud(p.chrome,P(s*.113f,.029f),normal,.008f,.004f);
            var barrel=P(.043f,0);
            Stud(warmMetal,barrel,normal,.029f,.016f,20);
            Pipe(p.chrome,.006f,barrel+normal*.016f,barrel+normal*.051f+Vector3.down*.008f);
            Ring(warmMetal,barrel+normal*.054f+Vector3.down*.027f,Vector3.right*.014f,Vector3.up*.021f,.004f,20);
            Stud(p.wine,P(-.057f,0),normal,.022f,.014f,20);
        }

        internal void MowerHardware()
        {
            foreach(Transform part in vehicle)
                if(part.name=="Rail" && part.localPosition.z>0)part.GetComponent<Renderer>().enabled=false;
            Shell(p.iron,.7f,new Vector4[]{new(.24f,.086f,.339f,.49f),new(.46f,.074f,.29f,.421f),
                new(.63f,.084f,.238f,.376f),new(.83f,.075f,.192f,.291f),new(.987f,.072f,.145f,.228f)});
            // Cast reduction gearbox on the cutter tongue. The exposed shaft has a bolted flange at each end.
            Shell(p.wine,.61f,new Vector4[]{new(.52f,.088f,.25f,.405f),new(.59f,.121f,.23f,.423f),
                new(.74f,.138f,.203f,.40f),new(.82f,.11f,.19f,.354f)});
            Pipe(p.iron,.040f,new(0,.329f,.43f),new(0,.325f,.585f));
            Pipe(p.chrome,.026f,new(0,.326f,.796f),new(0,.242f,.99f));
            Shell(p.iron,.57f,new Vector4[]{new(.946f,.106f,.188f,.26f),new(1.017f,.105f,.186f,.25f),new(1.056f,.082f,.18f,.226f)});
            for(int s=-1;s<=1;s+=2)Stud(p.chrome,new(s*.063f,.25f,.984f),Vector3.up,.014f,.010f,6);
            for(int side=-1;side<=1;side+=2){
                Vector3 axis=Vector3.right*side;
                var bearing=new Vector3(.123f*side,.303f,.695f);
                Stud(p.iron,bearing,axis,.097f,.017f,24);
                Stud(p.chrome,bearing+axis*.016f,axis,.044f,.016f,20);
                for(int j=0;j<4;j++){
                    float a=(45+j*90)*Mathf.Deg2Rad;
                    Stud(p.chrome,CirclePoint(bearing+axis*.017f,Vector3.forward*.070f,Vector3.up*.070f,a),axis,.012f,.008f,6);
                }
                for(int k=0;k<4;k++)
                    Pipe(p.red,.009f,new(side*.132f,.27f,.59f+k*.045f),new(side*.130f,.356f,.59f+k*.045f),new(side*.108f,.39f,.59f+k*.045f));
            }
            // Short pressed splash guards protect the operator, leaving the front of each tyre exposed.
            for(int s=-1;s<=1;s+=2){
                var arch=new Vector4[12];
                for(int i=0;i<arch.Length;i++){
                    float a=Mathf.Lerp(-1.15f,.42f,i/(arch.Length-1f));
                    float y=.35f+Mathf.Cos(a)*.399f;
                    arch[i]=new(Mathf.Sin(a)*.399f,.102f+.018f*Mathf.Cos(a),y-.013f,y+.013f);
                }
                Shell(p.wine,.66f,arch,s*.54f);
                Pipe(p.chrome,.013f,new(s*.355f,.61f,-.25f),new(s*.46f,.646f,-.245f),new(s*.54f,.653f,-.245f));
            }
            // Throttle lever, hinge, outer cable, ferrule and exposed inner wire.
            Vector3 pivot=new(.315f,1.133f,-.925f);
            Stud(p.chrome,pivot,Vector3.right,.032f,.016f,16);
            Pipe(p.chrome,.011f,pivot,new(.337f,1.19f,-.94f),new(.346f,1.224f,-.981f));
            Oval(p.wine,new(.346f,1.228f,-.982f),.025f,.018f,.031f);
            Pipe(p.iron,.010f,pivot,new(.349f,1.02f,-.82f),new(.332f,.82f,-.57f),new(.245f,.69f,-.44f));
            Pipe(p.chrome,.006f,new(.245f,.69f,-.44f),new(.20f,.64f,-.40f));
            // A contrasting seam and filler-neck lip make the upper tank readable from the handles.
            for(int s=-1;s<=1;s+=2)Pipe(p.chrome,.006f,new(s*.29f,.956f,-.265f),new(s*.324f,.956f,-.233f),
                new(s*.324f,.956f,.22f),new(s*.294f,.956f,.264f));
            Ring(p.chrome,new(.16f,1.102f,.10f),Vector3.right*.048f,Vector3.forward*.048f,.005f);
        }

        void Windscreen()
        {
            const string name="Triplex windscreen";
            var existing=body.Find(name);
            var glass=existing?existing.GetComponent<Renderer>().sharedMaterial:new Material(p.chrome.shader){name=name};
            if(!existing){
                glass.SetFloat("_Surface",1);glass.SetOverrideTag("RenderType","Transparent");
                glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_ZWrite",0);glass.SetFloat("_Cull",(float)CullMode.Off);
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.SetShaderPassEnabled("ShadowCaster",false);
                glass.SetShaderPassEnabled("DepthOnly",false);
                glass.renderQueue=(int)RenderQueue.Transparent;glass.color=new(.59f,.81f,.79f,.21f);
                glass.SetFloat("_Smoothness",.84f);
            }
            for(int side=-1;side<=1;side+=2){
                Vector3 bottom=new(0,1.275f,.167f),top=new(0,1.472f,.106f);
                Vector3 foot=new(side*.38f,1.209f,.098f),shoulder=new(side*.371f,1.366f,.052f),corner=new(side*.325f,1.412f,.056f);
                Panel(glass,new[]{bottom,foot,shoulder,corner,top});
                Pipe(p.chrome,.009f,bottom,foot,shoulder,corner,top);
                Stud(p.chrome,foot,Vector3.right*side,.023f,.012f,12);
            }
            Pipe(p.chrome,.010f,new(0,1.275f,.167f),new(0,1.472f,.106f));
        }
        void Gauge(Vector3 face,float radius,float needle)
        {
            var axis=Vector3.back;
            Stud(p.chrome,face,axis,radius,.012f,28);
            face+=axis*.012f;
            Stud(p.ivory,face,axis,radius*.87f,.003f,28);
            face+=axis*.004f;
            for(int j=0;j<9;j++){
                float a=Mathf.Lerp(-2.33f,2.33f,j/8f);
                Vector3 direction=new(Mathf.Sin(a),Mathf.Cos(a),0);
                Pipe(p.iron,radius*.025f,face+direction*radius*.64f,face+direction*radius*.81f);
            }
            Vector3 hand=new(Mathf.Sin(needle),Mathf.Cos(needle),0);
            Pipe(p.wine,radius*.044f,face-hand*radius*.16f,face+hand*radius*.64f);
        }

        internal void RoadsterHardware()
        {
            Windscreen();
            // Leather bands follow the same superellipse as each station of the bonnet.
            foreach(var span in new[]{new Vector4(.32f,.55f,.505f,1.291f),new Vector4(1.249f,.511f,.495f,1.222f)}){
                Vector3 Band(int i,float dz){
                    float a=Mathf.Lerp(-.05f,Mathf.PI+.05f,i/32f),y=Mathf.Max(0,Mathf.Sin(a));
                    return new(Mathf.Sign(Mathf.Cos(a))*Mathf.Pow(Mathf.Abs(Mathf.Cos(a)),.78f)*(span.y+.007f),
                        (span.z+span.w)*.5f+((span.w-span.z)*.5f+.008f)*Mathf.Pow(y,.78f),span.x+dz);
                }
                Surface(p.leather,2,33,(r,c)=>Band(c,r==0?-.029f:.029f));
                for(int s=-1;s<=1;s+=2){
                    Vector3 buckle=Band(s>0?0:32,0)+Vector3.right*s*.007f;
                    Ring(p.chrome,buckle+Vector3.up*.022f,Vector3.forward*.034f,Vector3.up*.032f,.005f,12);
                }
            }
            // Four primaries merge ahead of the sill and a dark tailpipe opens ahead of the rear wheel.
            for(int k=0;k<4;k++){
                float z=.48f+.147f*k;
                Pipe(p.chrome,.027f,new(.50f,.774f,z),new(.567f,.756f,z),new(.592f,.705f,z-.024f),
                    new(.609f,.642f,z-.071f),new(.615f,.619f,z-.145f));
            }
            Pipe(p.chrome,.045f,new(.613f,.620f,.83f),new(.616f,.62f,.62f),new(.618f,.619f,.26f),new(.62f,.60f,-.48f));
            Ring(p.iron,new(.62f,.60f,-.48f),Vector3.right*.040f,Vector3.up*.040f,.006f);
            for(int s=-1;s<=1;s+=2)RibbedLamp(new(.57f*s,1.08f,1.511f),.105f,.020f);
            // The instrument panel faces the seat; the wood rim has spokes, a boss and a column.
            var wheel=vehicle.Find("Steering wheel");
            Vector3 Local(Vector3 v)=>body.InverseTransformPoint(wheel.TransformPoint(v));
            Retire("Wheel rim");
            var hub=Local(Vector3.zero);
            Vector3 rimX=Local(Vector3.right*.215f)-hub,rimY=Local(Vector3.forward*.215f)-hub;
            Ring(p.leather,hub,rimX,rimY,.016f,40);
            for(int j=0;j<3;j++)Pipe(p.chrome,.011f,hub,CirclePoint(hub,rimX,rimY,(j*120+30)*Mathf.Deg2Rad));
            Stud(p.chrome,hub,Vector3.Cross(rimX,rimY).normalized,.043f,.018f,20);
            Pipe(p.iron,.021f,hub,new(0,.933f,.10f));
            Shell(p.leather,.7f,new Vector4[]{new(-.048f,.417f,.99f,1.216f),new(.012f,.439f,.97f,1.224f)});
            Gauge(new(.043f,1.135f,-.050f),.067f,-1.85f);Gauge(new(.207f,1.125f,-.05f),.043f,-.56f);
            Gauge(new(-.17f,1.12f,-.05f),.045f,.31f);
            Retire("Leather cockpit","Stitched seat");
            Shell(p.iron,.62f,new Vector4[]{new(-.71f,.40f,.50f,.72f),new(-.30f,.421f,.48f,.70f),new(.02f,.405f,.47f,.70f)});
            Shell(p.leather,.62f,new Vector4[]{new(-.65f,.33f,.72f,.90f),new(-.47f,.361f,.74f,.90f),new(-.26f,.345f,.75f,.915f),new(-.21f,.29f,.78f,.895f)});
            Shell(p.leather,.70f,new Vector4[]{new(-.677f,.30f,.79f,1.168f),new(-.628f,.351f,.79f,1.186f),new(-.569f,.332f,.80f,1.156f)});
            for(int j=-3;j<=3;j++){
                float x=j*.082f;
                Oval(p.leather,new(x,.99f,-.567f),.048f,.182f,.058f);
            }
            // A rolled tyre section leaves daylight between the wire spokes and the brake drum.
            var tyre=vehicle.Find("Wire wheel/Tyre").GetComponent<Renderer>().sharedMaterial;
            Retire("Tyre");
            for(int s=-1;s<=1;s+=2)foreach(int axle in new[]{-1,1}){
                Vector3 center=new(s*.76f,.43f,axle*1.15f);
                Surface(tyre,15,48,(i,j)=>{
                    float phi=-i*Mathf.PI*2/14,angle=j*Mathf.PI*2/48;
                    float radius=.361f+.069f*Mathf.Cos(phi);
                    return CirclePoint(center+Vector3.right*(.125f*Mathf.Sin(phi)),Vector3.forward*radius,Vector3.up*radius,angle);
                },true);
                Stud(p.iron,center-Vector3.right*s*.036f,Vector3.right*s,.16f,.075f,32);
                Ring(p.chrome,center+Vector3.right*s*.119f,Vector3.forward*.324f,Vector3.up*.324f,.008f,40);
            }
        }
    }
}
#endif
