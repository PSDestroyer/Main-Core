using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    public sealed class ToolRack
    {
        readonly Material wood, iron, honed;
        readonly Mesh blade;
        readonly GameObject[] held = new GameObject[3];
        readonly Dictionary<Collider, FieldTool> offers = new();
        Transform camera, thumb, fingers, sleeve;
        Transform active;
        Vector3 firstContact,lastContact,axis;
        Vector3 previousTip;
        bool chained;
        float span;
        public bool IsPresented => active!=null;
        public Vector3 WorkingPoint { get; private set; }


        public ToolRack(Material wood, Material iron, Material honed)
        {
            this.wood = wood;
            this.iron = iron;
            this.honed = honed;
            blade = BladeMesh();
        }

        // Separate faces for the dark steel and its narrow freshly honed edge.
        static Mesh BladeMesh()
        {
            var verts=new List<Vector3>(); var uv=new List<Vector2>();
            var steel=new List<int>(); var edge=new List<int>();
            const int segments=9;
            Vector3 Point(int i,int corner){
                float t=i/(float)segments, width=Mathf.Lerp(.095f,.003f,t*t);
                float y=1.27f+.13f*Mathf.Sin(t*Mathf.PI)-.12f*t*t;
                float z=-.06f*t;
                return corner switch {
                    0=>new(-.82f*t,y+width*.30f,z-.014f),
                    1=>new(-.82f*t,y-width*.40f,z-.012f),
                    2=>new(-.82f*t,y-width*.70f,z),
                    _=>new(-.82f*t,y+width*.30f,z+.016f)
                };
            }
            for(int i=0;i<segments;i++)for(int j=0;j<4;j++){
                int k=verts.Count, next=(j+1)%4;
                verts.Add(Point(i,j)); verts.Add(Point(i+1,j)); verts.Add(Point(i+1,next)); verts.Add(Point(i,next));
                float u=i/(float)segments,v=(i+1)/(float)segments;
                uv.Add(new(u,0));uv.Add(new(v,0));uv.Add(new(v,1));uv.Add(new(u,1));
                var tris=j==1?edge:steel;
                tris.Add(k);tris.Add(k+2);tris.Add(k+1);tris.Add(k);tris.Add(k+3);tris.Add(k+2);
            }
            var mesh=new Mesh{name="Honed scythe"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);
            mesh.subMeshCount=2;mesh.SetTriangles(steel,0);mesh.SetTriangles(edge,1);mesh.RecalculateNormals();
            return mesh;
        }

        public void Dispose()=>Object.Destroy(blade);

        public bool TryGetOffer(Collider hit, out FieldTool tool) => offers.TryGetValue(hit, out tool);

        public void Display(FieldTool tool, Transform parent, Vector3 position)
        {
            var model = Model(tool, parent);
            model.position = position;
            // Only the displayed parts receive a purchase ray. Leave the gap between the tools clear.
            foreach (var part in model.GetComponentsInChildren<BoxCollider>())
            {
                var size = part.transform.localScale;
                part.size = new Vector3(Mathf.Max(1f, .12f / size.x), 1f, Mathf.Max(1f, .12f / size.z));
                part.isTrigger = true;
                part.enabled = true;
                offers.Add(part, tool);
            }
        }

        Transform Model(FieldTool tool, Transform parent)
        {
            var root = new GameObject(HarvestLedger.ToolName(tool)).transform;
            root.SetParent(parent, false);
            Bar(root, "Shaft", Vector3.zero, Vector3.up * 1.28f, .055f, .055f, wood);
            for(int i=0;i<2;i++)
                Bar(root,"Ferrule",Vector3.up*(1.17f+i*.07f),Vector3.up*(1.20f+i*.07f),.066f,.066f,iron);
            if (tool == FieldTool.Rake)
            {
                Bar(root,"Crossbar",new(-.32f,1.28f,0),new(.32f,1.28f,0),.045f,.05f,iron);
                for (int i = -3; i <= 3; i++)
                    Bar(root,"Tine",new(i*.095f,1.28f,0),new(i*.095f,1.25f,-.19f),.025f,.025f,iron);
            }
            else
            {
                Bar(root,"Handle",new(0,.42f,0),new(.15f,.48f,-.04f),.05f,.05f,wood);
                Bar(root,"Blade",new(0,1.26f,0),new(-.28f,1.32f,-.02f),.10f,.032f,iron).GetComponent<Renderer>().enabled=false;
                Bar(root,"Blade",new(-.28f,1.32f,-.02f),new(-.58f,1.28f,-.04f),.075f,.028f,iron).GetComponent<Renderer>().enabled=false;
                Bar(root,"Tip",new(-.58f,1.28f,-.04f),new(-.82f,1.16f,-.06f),.04f,.02f,iron).GetComponent<Renderer>().enabled=false;
                var forged=new GameObject("Curved steel"); forged.transform.SetParent(root,false);
                forged.AddComponent<MeshFilter>().sharedMesh=blade;
                forged.AddComponent<MeshRenderer>().sharedMaterials=new[]{iron,honed};
            }
            return root;
        }

        static Transform Bar(Transform parent, string name, Vector3 a, Vector3 b, float width, float depth, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.GetComponent<Collider>().enabled = false;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var t = obj.transform;
            t.SetParent(parent, false);
            t.localPosition = (a + b) * .5f;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            t.localScale = new Vector3(width, (b-a).magnitude, depth);
            return t;
        }

        static Transform RoundedPart(Transform parent,string name,Vector3 position,Vector3 size,Material material)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name=name;
            obj.GetComponent<Collider>().enabled=false;
            obj.GetComponent<Renderer>().sharedMaterial=material;
            var t=obj.transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            t.localScale=size;
            return t;
        }

        public void AttachToCamera(Transform eye,Material glove,Material shirt)
        {
            camera=eye;
            var hand=new GameObject("Picking glove").transform;
            hand.SetParent(eye,false);
            sleeve=RoundedPart(eye,"Work sleeve",Vector3.zero,Vector3.one,shirt);
            sleeve.gameObject.SetActive(false);
            RoundedPart(hand,"Knitted cuff",new(.013f,-.009f,-.018f),new(.123f,.080f,.084f),shirt);
            RoundedPart(hand,"Palm",new(-.009f,.004f,.048f),new(.116f,.064f,.14f),glove);
            fingers=new GameObject("Fingers").transform;
            fingers.SetParent(hand,false); fingers.localPosition=new(-.02f,.012f,.085f);
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*.026f;
                var end=new Vector3(x,-.014f,.068f-.009f*Mathf.Abs(i-1));
                Bar(fingers,"Finger",new(x,0,0),end,.023f,.025f,glove);
                RoundedPart(fingers,"Fingertip",end+new Vector3(0,-.013f,.008f),new(.025f,.047f,.028f),glove);
            }
            thumb=Bar(hand,"Thumb",new(-.054f,0,.036f),new(-.088f,-.019f,.110f),.035f,.033f,glove);
            held[(int)FieldTool.Hand]=hand.gameObject;
            hand.gameObject.SetActive(false);
            foreach (var tool in new[] { FieldTool.Rake, FieldTool.Scythe })
            {
                var model=Model(tool,eye);
                held[(int)tool]=model.gameObject;
                model.gameObject.SetActive(false);
            }
        }

        public void Begin(List<Transform> picked,Vector3 forward,ToolRhythm rhythm,bool linked)
        {
            previousTip=WorkingPoint;
            chained=linked;
            axis=rhythm.Tool==FieldTool.Rake ? -forward : Vector3.Cross(Vector3.up,forward);
            if(rhythm.Reverse) axis=-axis;
            if(rhythm.Tool!=FieldTool.Hand)
                picked.Sort((a,b)=>Vector3.Dot(a.position-b.position,axis).CompareTo(0f));
            firstContact=picked[0].position+Vector3.up*.10f;
            lastContact=picked[picked.Count-1].position+Vector3.up*.10f;
            span=Vector3.Dot(lastContact-firstContact,axis);
            if(rhythm.Tool!=FieldTool.Hand && span<.45f)
            {
                float pad=(.45f-span)*.5f;
                firstContact-=axis*pad; lastContact+=axis*pad; span=.45f;
            }
        }

        public float ContactFraction(Vector3 root) =>
            span<.001f ? .5f : Mathf.Clamp01(Vector3.Dot(root-firstContact,axis)/span);

        public void Present(FieldTool tool,bool show,ToolRhythm rhythm)
        {
            float age=rhythm.Age(Time.time);
            bool working=rhythm.Stroke>0 && rhythm.Tool==tool;
            float release=rhythm.Armed ? ToolRhythm.Close : ToolRhythm.Open;
            bool moving=working && age<release+.20f;
            var desired=show && (tool!=FieldTool.Hand || moving) ? held[(int)tool].transform : null;
            if(active!=desired)
            {
                if(active) active.gameObject.SetActive(false);
                active=desired;
                if(active) active.gameObject.SetActive(true);
                sleeve.gameObject.SetActive(active && tool==FieldTool.Hand);
            }
            if(!active) return;
            var idle=camera.TransformPoint(new Vector3(.29f,-.39f,.42f));
            var rotation=camera.rotation*Quaternion.Euler(65,-10,-12);
            if(tool==FieldTool.Hand)
            {
                var pinch=firstContact+Vector3.up*.008f;
                float squeeze=Mathf.SmoothStep(0,1,(age-.045f)/.06f);
                var handPos=Vector3.Lerp(idle,pinch,Mathf.SmoothStep(0,1,age/ToolRhythm.ContactStart));
                var lifted=camera.TransformPoint(new Vector3(.12f,-.12f,.55f));
                handPos=Vector3.Lerp(handPos,lifted,Mathf.SmoothStep(0,1,(age-.105f)/.13f));
                WorkingPoint=Vector3.Lerp(handPos,idle,Mathf.SmoothStep(0,1,(age-.25f)/.19f));
                active.rotation=camera.rotation*Quaternion.Euler(12,-20,-25);
                active.localScale=Vector3.one*Mathf.Clamp(Vector3.Distance(camera.position,WorkingPoint)*1.5f,1,2.4f);
                active.position=WorkingPoint-active.TransformVector(new Vector3(-.033f,-.020f,.146f));
                var wrist=active.TransformPoint(new Vector3(.018f,-.01f,-.047f));
                var elbow=camera.TransformPoint(new Vector3(.54f,-.57f,.14f));
                sleeve.position=(elbow+wrist)*.5f;
                sleeve.rotation=Quaternion.FromToRotation(Vector3.up,wrist-elbow);
                sleeve.localScale=new(.133f,Vector3.Distance(wrist,elbow)+.06f,.122f);
                fingers.localRotation=Quaternion.Euler(33*squeeze,0,0);
                thumb.localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(-.034f+.039f*squeeze,-.019f,.074f));
                return;
            }
            active.SetPositionAndRotation(idle,rotation);
            active.localScale=Vector3.one*.54f;
            if(!moving) return;
            var edge=tool==FieldTool.Rake ? new Vector3(0,1.25f,-.17f) : new Vector3(-.46f,1.30f,-.04f);
            Vector3 idleTip=active.TransformPoint(edge);
            float sweep=Mathf.InverseLerp(ToolRhythm.ContactStart,ToolRhythm.ContactEnd,age);
            var tip=Vector3.Lerp(firstContact,lastContact,sweep);
            if(age<ToolRhythm.ContactStart)
                tip=Vector3.Lerp(chained ? previousTip : idleTip,firstContact,Mathf.SmoothStep(0,1,age/ToolRhythm.ContactStart));
            // Lift the rake teeth or carry the blade through to the far side, then hold for a linked swing.
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(ToolRhythm.ContactEnd,ToolRhythm.Open,age));
            tip+=lift*(tool==FieldTool.Rake ? Vector3.up*.22f : axis*.24f+Vector3.up*.10f);
            float recover=Mathf.SmoothStep(0,1,Mathf.InverseLerp(release,release+.20f,age));
            tip=Vector3.Lerp(tip,idleTip,recover);
            var shaft=tip-idle;
            if(shaft.sqrMagnitude<.001f) return;
            var across=Vector3.ProjectOnPlane(camera.right,shaft).normalized;
            var aim=Quaternion.LookRotation(Vector3.Cross(across,shaft).normalized,shaft.normalized);
            active.rotation=Quaternion.Slerp(aim,rotation,recover);
            active.localScale=new(.68f,Mathf.Lerp(shaft.magnitude/edge.y,.54f,recover),.68f);
            active.position=tip-active.TransformVector(edge);
            WorkingPoint=tip;
        }
    }
}
