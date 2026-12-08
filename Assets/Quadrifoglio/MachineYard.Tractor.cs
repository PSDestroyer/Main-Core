using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class MachineYard
    {
        readonly List<Mesh> fittings=new();
        [SerializeField] Transform[] kingpins=new Transform[2];
        [SerializeField] Transform handwheel, fuelNeedle, rainCap;
        [SerializeField] ParticleSystem exhaust;
        Material castIron,brightSteel,bonnetEnamel,antiqueBrass;
        [SerializeField] PetrolRegister register;

        internal const float HandwheelRadius = .234f;
        internal Transform SteeringWheel => handwheel;

        // Bent tubing keeps a continuous highlight around the wheel, coils and rolled seat edge.
        Transform Tube(Transform parent,string name,Vector3[] path,float radius,Material metal,bool loop=false)
        {
            const int sides=8;
            var v=new Vector3[path.Length*sides];var normals=new Vector3[v.Length];var uv=new Vector2[v.Length];
            var triangles=new List<int>();
            var previous=Vector3.zero;
            for(int i=0;i<path.Length;i++){
                var next=path[loop?(i+1)%path.Length:Mathf.Min(i+1,path.Length-1)];
                var prev=path[loop?(i+path.Length-1)%path.Length:Mathf.Max(i-1,0)];
                var tangent=(next-prev).normalized;
                var side=Vector3.ProjectOnPlane(i==0?(Mathf.Abs(tangent.y)<.8f?Vector3.up:Vector3.forward):previous,tangent).normalized;
                var across=Vector3.Cross(tangent,side);previous=side;
                for(int s=0;s<sides;s++){
                    float angle=2*Mathf.PI*s/sides;int k=i*sides+s;
                    normals[k]=side*Mathf.Cos(angle)+across*Mathf.Sin(angle);
                    v[k]=path[i]+normals[k]*radius;uv[k]=new((float)i/path.Length,s/(float)sides);
                    if(i==path.Length-1&&!loop)continue;
                    int b=i*sides+(s+1)%sides,c=((i+1)%path.Length)*sides+(s+1)%sides,d=((i+1)%path.Length)*sides+s;
                    triangles.AddRange(new[]{k,b,c,k,c,d});
                }
            }
            return Fitting(parent,name,v,normals,uv,triangles,metal);
        }
        Transform Fitting(Transform parent,string name,Vector3[] v,Vector3[] normals,Vector2[] uv,List<int> indices,Material material)
        {
            var mesh=new Mesh{name=name,vertices=v,uv=uv};mesh.SetTriangles(indices,0);
            if(normals==null)mesh.RecalculateNormals();else mesh.normals=normals;
            fittings.Add(mesh);var t=Group(name,Vector3.zero,parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;return t;
        }
        void Powertrain(Transform rig)
        {
            Tube(rig,"Rear axle",new Vector3[]{new(-.76f,.57f,-.58f),new(.76f,.57f,-.58f)},.114f,castIron);
            Box(rig,"Differential casing",new(0,.60f,-.58f),new(.62f,.49f,.54f),castIron,PrimitiveType.Sphere);
            Tube(rig,"Front axle beam",new Vector3[]{new(-.62f,.38f,.91f),new(-.25f,.33f,.91f),new(.25f,.33f,.91f),new(.62f,.38f,.91f)},.066f,castIron);
            Tube(rig,"Track rod",new Vector3[]{new(-.64f,.40f,.80f),new(.64f,.40f,.80f)},.021f,brightSteel);
            for(int s=-1;s<=1;s+=2){
                Tube(rig,"Steering drag link",new Vector3[]{new(s*.49f,.63f,.11f),new(s*.58f,.49f,.22f),new(s*.63f,.42f,.80f)},.021f,brightSteel);
                Box(rig,"Track rod end",new(s*.63f,.41f,.80f),Vector3.one*.080f,castIron,PrimitiveType.Sphere);
            }
            Box(rig,"Oil filter canister",new(-.49f,.68f,.33f),new(.133f,.114f,.133f),antiqueBrass,PrimitiveType.Cylinder);
            Tube(rig,"Oil delivery pipe",new Vector3[]{new(-.485f,.77f,.33f),new(-.54f,.80f,.35f),new(-.54f,.80f,.71f),new(-.49f,.74f,.75f)},.013f,brightSteel);
            Tube(rig,"Bonnet centre bead",new Vector3[]{new(0,1.373f,.23f),new(0,1.352f,.74f),new(0,1.334f,1.26f)},.012f,brightSteel);
            Box(rig,"Bonnet filler neck",new(-.17f,1.362f,.39f),new(.128f,.015f,.128f),castIron,PrimitiveType.Cylinder);
            Box(rig,"Knurled filler cap",new(-.17f,1.384f,.39f),new(.113f,.012f,.113f),antiqueBrass,PrimitiveType.Cylinder);
        }

        void DriverSeat(Transform tractor)
        {
            var seat=Group("Suspended saddle",new(0,1.14f,-.62f),tractor);
            Casting(tractor,"Suspension pedestal",new(0,.78f,-.64f),new(.40f,.32f,.40f),castIron,Castings.Enamel);
            for(int side=-1;side<=1;side+=2){
                var coil=new Vector3[54];
                for(int i=0;i<coil.Length;i++){
                    float t=i/(coil.Length-1f),a=t*Mathf.PI*9;
                    coil[i]=new(side*.195f+.067f*Mathf.Cos(a),-.30f+.25f*t,-.095f+.067f*Mathf.Sin(a));
                }
                Tube(seat,"Seat spring",coil,.014f,brightSteel);
                Tube(seat,"Backrest bracket",new Vector3[]{new(side*.25f,-.052f,-.09f),new(side*.25f,.04f,-.34f),new(side*.24f,.46f,-.42f)},.023f,brightSteel);
            }
            const int count=40;
            var vertices=new Vector3[2*count+1];var uv=new Vector2[vertices.Length];var tris=new List<int>();var seam=new Vector3[count];
            vertices[0]=new(0,.055f,.015f);uv[0]=Vector2.one*.5f;
            for(int i=0;i<count;i++){
                float a=i*2*Mathf.PI/count,x=Mathf.Cos(a),z=Mathf.Sin(a);
                var rim=new Vector3(x*(.433f-.064f*z),.115f+.052f*x*x-.052f*z,z*.362f);
                vertices[1+i]=rim;vertices[1+count+i]=rim-Vector3.up*.10f;seam[i]=rim-Vector3.up*.016f;
                uv[1+i]=new(x*.47f+.5f,z*.47f+.5f);uv[1+count+i]=uv[1+i]*.95f;
                int n=(i+1)%count;
                tris.AddRange(new[]{0,1+n,1+i,1+i,1+n,1+count+n,1+i,1+count+n,1+count+i});
            }
            Fitting(seat,"Dished leather saddle",vertices,null,uv,tris,hide);
            Tube(seat,"Welted saddle edge",seam,.010f,palette.Get(Pigment.Ochre),true);
            Casting(seat,"Pressed seat pan",new(0,-.016f,-.01f),new(.76f,.083f,.63f),bonnetEnamel,Castings.Enamel);
            var back=Group("Upholstered backrest",new(0,.403f,-.329f),seat);back.localRotation=Quaternion.Euler(-12,0,0);
            Casting(back,"Seat back binding",Vector3.zero,new(.82f,.42f,.108f),hide,Castings.Enamel);
            Casting(back,"Saddle leather backrest",new(0,.004f,.016f),new(.80f,.40f,.145f),hide,Castings.Enamel);
            Casting(back,"Stamped rear shell",new(0,.002f,-.046f),new(.78f,.38f,.081f),bonnetEnamel,Castings.Enamel);
            for(int side=-1;side<=1;side+=2)Box(back,"Bracket bolt",new(side*.24f,0,-.091f),new(.042f,.042f,.020f),brightSteel,PrimitiveType.Sphere);
            for(int j=-2;j<=2;j++)Casting(back,"Padded fluting",new(j*.140f,.012f,.069f),new(.14f,.31f,.055f),hide,Castings.Enamel);
            for(int s=-1;s<=1;s+=2){
                var boot=new Vector3(s*.43f,.74f,-.32f);var grip=boot+new Vector3(s*.04f,.34f,s*.065f);
                Tube(tractor,"Control lever",new[]{boot,grip},.014f,brightSteel);
                Box(tractor,"Lever knob",grip,new(.067f,.080f,.067f),s>0?hide:rubber,PrimitiveType.Sphere);
            }
        }
        internal static void FitSteeringCollar(Transform wheel,Material metal)
        {
            const float extension=.125f;
            wheel.localPosition=Vector3.back*extension;
            var collar=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name="Steering column collar";
            collar.transform.SetParent(wheel.parent,false);
            collar.transform.localPosition=wheel.localPosition*.5f;
            collar.transform.localRotation=Quaternion.Euler(90,0,0);
            collar.transform.localScale=new(.062f,extension*.51f,.062f);
            collar.GetComponent<Renderer>().sharedMaterial=metal;
            collar.GetComponent<Collider>().enabled=false;
        }
        void Dashboard(Transform tractor,Material print)
        {
            var mount=Group("Steering column head",new(-.115f,1.49f,.13f),tractor);mount.localRotation=Quaternion.Euler(44,0,0);
            Tube(tractor,"Steering shaft",new Vector3[]{new(-.115f,1.03f,.60f),mount.localPosition},.035f,brightSteel);
            handwheel=Group("Steering wheel",Vector3.zero,mount);
            FitSteeringCollar(handwheel,brightSteel);
            var rim=new Vector3[48];
            for(int i=0;i<rim.Length;i++){float a=i*2*Mathf.PI/rim.Length;rim[i]=new(Mathf.Sin(a)*HandwheelRadius,Mathf.Cos(a)*HandwheelRadius,0);}
            Tube(handwheel,"Bakelite wheel rim",rim,.020f,rubber,true);
            for(int i=0;i<3;i++)Tube(handwheel,"Pressed wheel spoke",new[]{Vector3.forward*.035f,rim[(i*16+8)%48]},.011f,brightSteel);
            Box(handwheel,"Horn boss",new(0,0,.012f),new(.085f,.085f,.054f),antiqueBrass,PrimitiveType.Sphere);
            Box(handwheel,"Steering spinner",rim[5]-Vector3.forward*.021f,new(.052f,.052f,.060f),hide,PrimitiveType.Sphere);

            var dial=Group("Fuel gauge",new(.199f,1.54f,.43f),tractor);dial.localRotation=Quaternion.Euler(29,0,0);
            Casting(dial,"Instrument nacelle",new(0,0,.072f),new(.405f,.37f,.20f),bonnetEnamel,Castings.Enamel);
            Box(dial,"Rolled gauge bezel",Vector3.zero,new(.339f,.339f,.073f),antiqueBrass,PrimitiveType.Sphere);
            const int steps=48;var v=new Vector3[steps+1];var uv=new Vector2[v.Length];var tris=new List<int>();
            uv[0]=new(192f/1024,192f/512);
            for(int i=0;i<steps;i++){
                float a=i*2*Mathf.PI/steps;var n=new Vector2(Mathf.Sin(a),Mathf.Cos(a));v[i+1]=n*.155f;
                uv[i+1]=new((192+n.x*186)/1024,(192+n.y*186)/512);
                tris.AddRange(new[]{0,i+1,(i+1)%steps+1});
            }
            Fitting(dial,"Calibrated fuel face",v,null,uv,tris,print).localPosition=Vector3.back*.039f;
            fuelNeedle=Group("Fuel needle",new(0,-.0125f,-.043f),dial);
            Box(fuelNeedle,"Vermilion pointer",new(0,.065f,0),new(.008f,.13f,.004f),paint);
            Box(dial,"Gauge pivot",new(0,-.0125f,-.051f),new(.026f,.026f,.012f),antiqueBrass,PrimitiveType.Sphere);
        }

        void Exhaust(Transform tractor)
        {
            Tube(tractor,"Exhaust manifold",new Vector3[]{new(.32f,1.04f,.75f),new(.424f,1.12f,.75f),new(.424f,1.23f,.94f),new(.36f,1.39f,.94f)},.045f,castIron);
            Box(tractor,"Exhaust stack",new(.36f,1.75f,.94f),new(.077f,.40f,.077f),brightSteel,PrimitiveType.Cylinder);
            Box(tractor,"Silencer",new(.36f,1.61f,.94f),new(.148f,.19f,.148f),castIron,PrimitiveType.Cylinder);
            for(int j=0;j<2;j++)Box(tractor,"Silencer seam",new(.36f,1.44f+.34f*j,.94f),new(.154f,.012f,.154f),brightSteel,PrimitiveType.Cylinder);
            Box(tractor,"Soot at outlet",new(.36f,2.151f,.94f),new(.068f,.003f,.068f),rubber,PrimitiveType.Cylinder);
            rainCap=Group("Exhaust cap hinge",new(.405f,2.154f,.94f),tractor);
            Box(rainCap,"Rain flap",new(-.045f,0,0),new(.109f,.007f,.109f),castIron,PrimitiveType.Cylinder);
            exhaust=ExhaustPlume(tractor,new(.36f,2.18f,.94f),1);
        }

        ParticleSystem ExhaustPlume(Transform parent,Vector3 outlet,float scale)
        {
            var stack=Group("Exhaust plume",outlet,parent);
            stack.localRotation=Quaternion.Euler(-90,0,0);
            var plume=stack.gameObject.AddComponent<ParticleSystem>();
            plume.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=plume.main;main.playOnAwake=false;main.loop=true;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.maxParticles=40;main.startLifetime=new ParticleSystem.MinMaxCurve(.87f,1.48f);
            main.startSize=new ParticleSystem.MinMaxCurve(.096f*scale,.155f*scale);main.startSpeed=new ParticleSystem.MinMaxCurve(.74f*scale,1.08f*scale);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
            var shape=plume.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.018f*scale;shape.angle=10;
            var size=plume.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.68f),new Keyframe(.58f,2.15f),new Keyframe(1,3.3f)));
            var colour=plume.colorOverLifetime;colour.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(.265f,.255f,.24f),0),new GradientColorKey(new Color(.63f,.62f,.58f),1)},
                new[]{new GradientAlphaKey(.06f,0),new GradientAlphaKey(.76f,.12f),new GradientAlphaKey(.42f,.5f),new GradientAlphaKey(0,1)});
            colour.color=gradient;
            var renderer=stack.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=palette.ExhaustInk();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            return plume;
        }

        void AnimateDriver(float steering,bool powered,bool working,float speed,float fuel)
        {
            handwheel.localRotation=Quaternion.AngleAxis(-steering*120,Vector3.forward);
            foreach(var pivot in kingpins)pivot.localRotation=Quaternion.Euler(0,steering*PoweredHarvest.SteeringLock,0);
            fuelNeedle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(60,-60,fuel));
            if(powered){
                var emission=exhaust.emission;emission.rateOverTime=working?18:Mathf.Lerp(6.5f,13,Mathf.Clamp01(speed/8f));
                rainCap.localRotation=Quaternion.Euler(0,0,-(working?61:37)-8*Mathf.Sin(Time.time*22));
                if(!exhaust.isEmitting)exhaust.Play();
            }else{
                rainCap.localRotation=Quaternion.identity;
                if(exhaust.isEmitting)exhaust.Stop(true,ParticleSystemStopBehavior.StopEmitting);
            }
        }
        public void Dispose(){
            register.Dispose();foreach(var mesh in fittings)Object.Destroy(mesh);
        }
    }
}
