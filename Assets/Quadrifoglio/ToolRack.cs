using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    [System.Serializable]
    public sealed class ToolRack
    {
        ToolRack(){}

        readonly Material wood, iron, honed;
        readonly Mesh blade;
        readonly PostcardPaint palette;
        [SerializeField] GameObject[] held = new GameObject[3];
        [SerializeField] SceneLookup<Collider, FieldTool> offers= new();
        [SerializeField] Transform camera, thumb, fingers, sleeve, glint;
        [SerializeField] Transform[] shafts=new Transform[3],heads=new Transform[3];
        public Vector3 StrokeDirection=>axis;
        Transform active;
        Vector3 firstContact,lastContact,axis;
        Vector3 previousTip;
        bool chained;
        float span;
        public bool IsPresented => active!=null;
        public Vector3 WorkingPoint { get; private set; }


        internal ToolRack(Material wood, Material iron, Material honed,PostcardPaint palette)
        {
            this.palette=palette;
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
            const int segments=16;
            Vector3 Point(int i,int corner){
                float t=i/(float)segments, width=Mathf.Lerp(.145f,.003f,t*t);
                float y=1.27f+.085f*Mathf.Sin(t*Mathf.PI)-.17f*t*t;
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

        internal Transform InspectionGlove(Transform parent){
            var glove=Object.Instantiate(held[(int)FieldTool.Hand],parent,false).transform;
            glove.name="Specimen in hand";glove.gameObject.SetActive(true);
            glove.SetLocalPositionAndRotation(new(.039f,-.11f,-.04f),Quaternion.Euler(-28,-28,30));glove.localScale=Vector3.one*1.35f;return glove;
        }

        public void Dispose()=>Object.Destroy(blade);

        internal void BindStand(){
            foreach(var tool in new[]{FieldTool.Rake,FieldTool.Scythe})
                if(displays.TryGetValue(tool,out var stand))standParts[tool]=stand.GetComponentsInChildren<Renderer>(true);
        }
        public bool TryGetOffer(Collider hit, out FieldTool tool) => offers.TryGetValue(hit, out tool);

        [SerializeField] SceneLookup<FieldTool,Transform> displays=new();
        FieldTool lifting;
        float liftStarted=float.NegativeInfinity;
        readonly Dictionary<FieldTool,Renderer[]> standParts=new();
        bool standLifted;
        void ShowStand(bool visible){
            if(standParts.TryGetValue(lifting,out var parts))foreach(var part in parts)part.enabled=visible;
        }
        internal void LiftFromStand(FieldTool tool){
            if(standLifted)ShowStand(true);
            lifting=tool;liftStarted=Time.time;standLifted=true;ShowStand(false);
        }
        internal Vector3 CounterShotPoint(Vector3 offset)
        {
            var rake=displays[FieldTool.Rake];
            var scythe=displays[FieldTool.Scythe];
            var focus=(rake.TransformPoint(Vector3.up*.67f)+scythe.TransformPoint(Vector3.up*.67f))*.5f;
            return focus+Quaternion.LookRotation(rake.forward,Vector3.up)*(offset-Vector3.up*.67f);
        }

        public void Display(FieldTool tool, Transform parent, Vector3 position)
        {
            var model = Model(tool, parent);
            model.position = position;displays[tool]=model;standParts[tool]=model.GetComponentsInChildren<Renderer>();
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

        Transform Model(FieldTool tool, Transform parent,bool carried=false)
        {
            var root = new GameObject(HarvestLedger.ToolName(tool)).transform;
            root.SetParent(parent, false);
            Transform Group(string name){
                var group=new GameObject(name).transform;group.SetParent(root,false);return group;
            }
            var shaft=Group("Haft");
            var head=Group("Working head");
            if(carried){shafts[(int)tool]=shaft;heads[(int)tool]=head;}
            var assembly=shaft;
            void Turn(string name,Vector3 a,Vector3 b,float w,Material m){
                var part=Bar(assembly,name,a,b,w,w,m);
                part.GetComponent<MeshFilter>().sharedMesh=palette.Castings.Turning;
            }
            var brass=palette.TurnedBrass;var leather=palette.Get(Pigment.Leather);
            float bend=tool==FieldTool.Scythe?.07f:0;
            var crook=new Vector3(bend,.53f,.02f);
            Turn("Ash shaft",Vector3.zero,crook,.066f,wood);
            Turn("Upper shaft",crook,Vector3.up*1.28f,.061f,wood);
            Turn("Worn lower grip",new(0,.006f,0),crook*.39f,.078f,leather);
            for(int i=0;i<3;i++)Turn("Whipped leather",crook*(.32f+i*.033f),crook*(.334f+i*.033f),.079f,brass);
            for(int i=0;i<2;i++)
                Turn("Ferrule",Vector3.up*(1.17f+i*.07f),Vector3.up*(1.20f+i*.07f),.075f,brass);
            if(tool==FieldTool.Scythe){
                Turn("Heel grip",new(.051f,.42f,.013f),new(.21f,.50f,-.04f),.067f,leather);
                Turn("Grip collar",new(.16f,.476f,-.025f),new(.173f,.482f,-.029f),.072f,brass);
            }
            assembly=head;
            Turn("Socket",new(0,1.17f,0),new(0,1.29f,0),.092f,iron);
            Turn("Peened socket pin",new(-.054f,1.235f,0),new(.054f,1.235f,0),.026f,honed);
            if (tool == FieldTool.Rake)
            {
                Bar(head,"Crossbar",new(-.32f,1.28f,0),new(.32f,1.28f,0),.045f,.05f,iron);
                for(int s=-1;s<=1;s+=2)
                    Bar(head,"Forged socket brace",new(0,1.095f,0),new(s*.22f,1.28f,0),.023f,.019f,iron);
                for (int i = -3; i <= 3; i++){
                    float x=i*.095f;
                    Bar(head,"Tine",new(x,1.28f,0),new(x,1.29f,.12f),.024f,.025f,iron);
                    Bar(head,"Polished tine tip",new(x,1.29f,.12f),new(x*1.025f,1.24f,.20f),.018f,.018f,honed);
                }
            }
            else
            {
                Turn("Blade clamp",new(0,1.252f,0),new(0,1.28f,0),.106f,brass);
                Bar(head,"Blade",new(0,1.26f,0),new(-.28f,1.32f,-.02f),.10f,.032f,iron).GetComponent<Renderer>().enabled=false;
                Bar(head,"Blade",new(-.28f,1.32f,-.02f),new(-.58f,1.28f,-.04f),.075f,.028f,iron).GetComponent<Renderer>().enabled=false;
                Bar(head,"Tip",new(-.58f,1.28f,-.04f),new(-.82f,1.16f,-.06f),.04f,.02f,iron).GetComponent<Renderer>().enabled=false;
                var forged=new GameObject("Curved steel"); forged.transform.SetParent(head,false);
                forged.AddComponent<MeshFilter>().sharedMesh=blade;
                forged.AddComponent<MeshRenderer>().sharedMaterials=new[]{iron,honed};
            }
            // Work about the socket, so reaching farther extends only the haft.
            foreach(Transform part in head)part.localPosition-=Vector3.up*1.28f;
            head.localPosition=Vector3.up*1.28f;
            return root;
        }

        static Transform Bar(Transform parent, string name, Vector3 a, Vector3 b, float width, float depth, Material material,PrimitiveType shape=PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(shape);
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
            glint=RoundedPart(eye,"Light on honed edge",Vector3.zero,Vector3.one,palette.Get(Pigment.Linen));
            glint.gameObject.SetActive(false);
            var hand=new GameObject("Picking glove").transform;
            hand.SetParent(eye,false);
            sleeve=RoundedPart(eye,"Work sleeve",Vector3.zero,Vector3.one,shirt);
            sleeve.gameObject.SetActive(false);
            RoundedPart(hand,"Knitted cuff",new(.013f,-.009f,-.018f),new(.123f,.080f,.084f),shirt);
            RoundedPart(hand,"Palm",new(-.009f,.004f,.048f),new(.116f,.064f,.14f),glove);
            RoundedPart(hand,"Suede knuckle patch",new(-.011f,.03f,.077f),new(.095f,.019f,.062f),palette.Get(Pigment.Leather));
            for(int i=-1;i<=1;i++)Bar(hand,"Backstitch",new(i*.023f-.004f,.038f,.056f),new(i*.023f+.001f,.039f,.083f),.0025f,.0025f,palette.Get(Pigment.Linen));
            fingers=new GameObject("Fingers").transform;
            fingers.SetParent(hand,false); fingers.localPosition=new(-.02f,.012f,.085f);
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*.026f;
                var end=new Vector3(x,-.014f,.068f-.009f*Mathf.Abs(i-1));
                Bar(fingers,"Finger",new(x,0,0),end,.023f,.025f,glove,PrimitiveType.Sphere);
                RoundedPart(fingers,"Fingertip",end+new Vector3(0,-.013f,.008f),new(.025f,.047f,.028f),glove);
            }
            thumb=Bar(hand,"Thumb",new(-.054f,0,.036f),new(-.088f,-.019f,.110f),.035f,.033f,glove,PrimitiveType.Sphere);
            held[(int)FieldTool.Hand]=hand.gameObject;
            hand.gameObject.SetActive(false);
            foreach (var tool in new[] { FieldTool.Rake, FieldTool.Scythe })
            {
                var model=Model(tool,eye,true);
                held[(int)tool]=model.gameObject;
                model.gameObject.SetActive(false);
            }
        }

        public void Begin(List<Transform> picked,Vector3 forward,ToolRhythm rhythm,bool linked)
        {
            previousTip=WorkingPoint;
            chained=linked;
            axis=rhythm.Tool==FieldTool.Scythe ? Vector3.Cross(forward,Vector3.up).normalized : -forward;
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

        internal void LowerForPicking(float amount){
            if(!active)return;
            active.position-=camera.up*(.62f*amount);
            active.Rotate(camera.right,32*amount,Space.World);
        }

        void ShowHeld(Transform desired,bool showSleeve)
        {
            if(active!=desired){
                if(active)active.gameObject.SetActive(false);
                active=desired;
                if(active)active.gameObject.SetActive(true);
            }
            sleeve.gameObject.SetActive(showSleeve);
            glint.gameObject.SetActive(false);
        }

        void PoseSleeve()
        {
            var wrist=active.TransformPoint(new Vector3(.012f,-.008f,-.026f));
            var elbow=camera.TransformPoint(new Vector3(.54f,-.57f,.14f));
            sleeve.position=(elbow+wrist)*.5f;
            sleeve.rotation=Quaternion.FromToRotation(Vector3.up,wrist-elbow);
            sleeve.localScale=new(.133f,Vector3.Distance(wrist,elbow)+.06f,.122f);
        }

        internal void HoldKeepsake(Vector3 contact,float turn)
        {
            var hand=held[(int)FieldTool.Hand].transform;
            ShowHeld(hand,true);
            hand.localScale=Vector3.one;
            hand.localRotation=Quaternion.Euler(-30,-52+12*turn,13-15*turn);
            fingers.localRotation=Quaternion.Euler(15-10*turn,0,0);
            thumb.localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(-.021f,.012f,.074f));
            // Seat the thumb pad on the near face. The fingers support the far side.
            hand.position+=contact-thumb.TransformPoint(Vector3.up*.43f);
            PoseSleeve();
        }

        public void Present(FieldTool tool,bool show,ToolRhythm rhythm)
        {
            if(standLifted && Time.time>=liftStarted+.38f){ShowStand(true);standLifted=false;}
            float age=rhythm.Age(Time.time)*(tool==FieldTool.Hand?rhythm.HandTempo:1);
            bool working=rhythm.Stroke>0 && rhythm.Tool==tool;
            float release=rhythm.Armed ? ToolRhythm.Close : ToolRhythm.Open;
            bool moving=working && age<release+.20f;
            var desired=show && (tool!=FieldTool.Hand || moving) ? held[(int)tool].transform : null;
            ShowHeld(desired,desired && tool==FieldTool.Hand);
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
                PoseSleeve();
                fingers.localRotation=Quaternion.Euler(33*squeeze,0,0);
                thumb.localRotation=Quaternion.FromToRotation(Vector3.up,new Vector3(-.034f+.039f*squeeze,-.019f,.074f));
                return;
            }
            var shaftModel=shafts[(int)tool];
            var head=heads[(int)tool];
            shaftModel.localScale=Vector3.one;
            head.SetLocalPositionAndRotation(Vector3.up*1.28f,Quaternion.identity);
            active.SetPositionAndRotation(idle,rotation);
            active.localScale=Vector3.one*.54f;
            float pickup=(Time.time-liftStarted)/.38f;
            if(tool==lifting && pickup<1 && !moving && displays.TryGetValue(tool,out var stand)){
                float t=Mathf.SmoothStep(0,1,pickup);
                active.SetPositionAndRotation(Vector3.Lerp(stand.position,idle,t)+Vector3.up*(.16f*Mathf.Sin(Mathf.PI*t)),Quaternion.Slerp(stand.rotation,rotation,t));
                active.localScale=Vector3.Lerp(stand.lossyScale,Vector3.one*.54f,t);
            }
            if(!moving) return;
            var edge=tool==FieldTool.Rake ? new Vector3(0,-.04f,.20f) : new Vector3(-.46f,-.025f,-.032f);
            Vector3 idleTip=head.TransformPoint(edge);
            float sweep=Mathf.InverseLerp(ToolRhythm.ContactStart,ToolRhythm.ContactEnd,age);
            var tip=Vector3.Lerp(firstContact,lastContact,sweep);
            if(tool==FieldTool.Scythe)
                tip+=Vector3.Cross(axis,Vector3.up)*(-.095f*Mathf.Sin(Mathf.PI*sweep));
            if(age<ToolRhythm.ContactStart)
            {
                float approach=Mathf.Clamp01(age/ToolRhythm.ContactStart);
                tip=Vector3.Lerp(chained ? previousTip : idleTip,firstContact,Mathf.SmoothStep(0,1,approach));
                if(chained)tip+=Vector3.up*(.20f*Mathf.Sin(approach*Mathf.PI));
            }
            // Lift the rake teeth or carry the blade through to the far side, then hold for a linked swing.
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(ToolRhythm.ContactEnd,ToolRhythm.Open,age));
            tip+=lift*(tool==FieldTool.Rake ? Vector3.up*.22f : axis*.24f+Vector3.up*.10f);
            float recover=Mathf.SmoothStep(0,1,Mathf.InverseLerp(release,release+.20f,age));
            tip=Vector3.Lerp(tip,idleTip,recover);
            float scale=Mathf.Lerp(.85f,.54f,recover);
            var ahead=Vector3.ProjectOnPlane(camera.forward,Vector3.up).normalized;
            var cuttingFace=Quaternion.LookRotation(Vector3.down,
                Quaternion.AngleAxis(tool==FieldTool.Scythe?45f:0f,Vector3.up)*ahead);
            float engagement=chained?1:Mathf.SmoothStep(0,1,age/ToolRhythm.ContactStart);
            var headRotation=Quaternion.Slerp(rotation,cuttingFace,engagement*(1-recover));
            var socket=tip-headRotation*(edge*scale);
            var shaft=socket-idle;
            if(shaft.sqrMagnitude<.001f)return;
            var across=Vector3.ProjectOnPlane(camera.right,shaft).normalized;
            active.SetPositionAndRotation(idle,Quaternion.LookRotation(Vector3.Cross(across,shaft),shaft));
            active.localScale=Vector3.one*scale;
            float length=shaft.magnitude/scale;
            shaftModel.localScale=new Vector3(1,length/1.28f,1);
            head.localPosition=Vector3.up*length;
            head.rotation=headRotation;
            WorkingPoint=tip;
            if(rhythm.Ready(Time.time,tool) && age<ToolRhythm.Open+.12f){
                float shine=Mathf.Sin(Mathf.PI*(age-ToolRhythm.Open)/.12f);
                glint.gameObject.SetActive(true);glint.SetPositionAndRotation(tip+Vector3.up*.012f,headRotation);
                glint.localScale=new(.085f*shine,.012f*shine,.013f*shine);
            }
        }
    }
}
