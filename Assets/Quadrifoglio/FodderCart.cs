using UnityEngine;

namespace Quadrifoglio
{
    public sealed class FodderCart : MonoBehaviour
    {
        [SerializeField] CharacterController axle;
        [SerializeField] Transform pile, gate;
        public Vector3 UnloadLip => transform.TransformPoint(new Vector3(0,.61f,.64f));
        public void OpenGate(float amount) => gate.localRotation = Quaternion.Euler(98f*amount,0,0);
        [SerializeField] Transform[] wheels = new Transform[2];
        public bool Pushing { get; private set; }

        public void Assemble(Material wood, Material iron, Material fodder)
        {
            Part("Cart bed",new(0,.45f,0),new(.95f,.12f,1.12f),wood);
            foreach (int side in new[] { -1, 1 })
            {
                Part("Sideboard",new(side*.45f,.68f,0),new(.08f,.45f,1.12f),wood);
                var board=Part("End board",new(0,.68f,side*.52f),new(.90f,.45f,.08f),wood);
                if (side==1)
                {
                    gate=new GameObject("Tailgate hinge").transform;
                    gate.SetParent(transform,false);
                    gate.localPosition=new(0,.455f,.52f);
                    board.SetParent(gate,true);
                }
                Part("Handle",new(side*.34f,.68f,-.71f),new(.065f,.065f,.64f),wood);
                var wheel = Part("Wheel",new(side*.54f,.33f,0),new(.64f,.07f,.64f),iron,PrimitiveType.Cylinder);
                wheel.localRotation = Quaternion.Euler(0,0,90);
                wheels[(side+1)/2] = wheel;
                var spoke = Part("Spoke",wheel.localPosition + Vector3.right * side*.08f,new(.025f,.43f,.05f),wood);
                spoke.SetParent(wheel,true);
            }
            pile = Part("Fodder",new(0,.52f,0),new(.84f,.01f,1.0f),fodder,PrimitiveType.Sphere);
            ShowLoad(0);
            axle = gameObject.AddComponent<CharacterController>();
            axle.center = Vector3.up*.48f; axle.height=.96f; axle.radius=.44f;
            axle.stepOffset=.15f; axle.skinWidth=.025f;
        }

        internal void Dress(PostcardPaint paint)
        {
            var pale=paint.Get(Pigment.Linen);var brass=paint.TurnedBrass;
            foreach(var wheel in wheels){
                wheel.Find("Spoke").gameObject.SetActive(false);
                wheel.GetComponent<MeshFilter>().sharedMesh=paint.Castings.Wheel;
                wheel.GetComponent<MeshRenderer>().sharedMaterials=new[]{paint.Get(Pigment.Ink),pale,brass};
            }
            for(int s=-1;s<=1;s+=2){
                var grip=Part("Leather push grip",new(s*.34f,.68f,-.94f),new(.087f,.107f,.087f),paint.Get(Pigment.Leather),PrimitiveType.Cylinder);
                grip.localRotation=Quaternion.Euler(90,0,0);
                var barrel=Part("Tailgate hinge barrel",new(s*.32f,.457f,.571f),new(.065f,.084f,.065f),paint.ForgedIron,PrimitiveType.Cylinder);
                barrel.localRotation=Quaternion.Euler(0,0,90);
                var leaf=Part("Tailgate hinge strap",new(s*.32f,.566f,.568f),new(.064f,.21f,.018f),paint.PolishedSteel);
                leaf.SetParent(gate,true);
                var stud=Part("Hinge rivet",new(s*.32f,.63f,.583f),Vector3.one*.027f,brass,PrimitiveType.Sphere);
                stud.SetParent(gate,true);
                Part("Worn top rail",new(s*.45f,.916f,0),new(.09f,.032f,1.15f),pale);
                for(int i=-1;i<=1;i++)Part("Board strap",new(s*.497f,.69f,i*.43f),new(.019f,.45f,.042f),brass);
            }
        }

        Transform Part(string label, Vector3 p, Vector3 s, Material material, PrimitiveType shape=PrimitiveType.Cube)
        {
            var obj=GameObject.CreatePrimitive(shape);
            obj.name=label;
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition=p;
            obj.transform.localScale=s;
            obj.GetComponent<Renderer>().sharedMaterial=material;
            obj.GetComponent<Collider>().isTrigger=true;
            return obj.transform;
        }

        public int Capacity { get; set; }=80;
        public float HaulFactor {get;set;}=1;
        [SerializeField] internal AudioClip Creak;
        AudioSource axleAudio;
        float load,roll,rollVelocity,lastSpeed,creakAt;
        public void ShowLoad(int stems)
        {
            pile.gameObject.SetActive(stems>0);
            load=Mathf.Clamp01((float)stems/Capacity);
            float height=.64f*load;
            pile.localScale=new(.84f,height,1);
            pile.localPosition=new(0,.51f+height*.5f,0);
        }

        public void TogglePush() => Pushing=!Pushing;
        public void Follow(Transform player, float dt)
        {
            if(dt<=0)return;
            float turn=Pushing?Mathf.DeltaAngle(transform.eulerAngles.y,player.eulerAngles.y):0;
            float lean=load*Mathf.Clamp(-turn*.7f,-14,14);
            roll=Mathf.SmoothDamp(roll,lean,ref rollVelocity,.15f,120,dt);
            pile.localRotation=Quaternion.Euler(Mathf.Clamp(lastSpeed*load,0,6),0,roll);
            if (!Pushing){lastSpeed=Mathf.MoveTowards(lastSpeed,0,dt*12);return;}
            Vector3 offset=player.position + player.forward*1.32f - transform.position;
            offset.y=0;
            Vector3 before=transform.position;
            axle.Move(Vector3.ClampMagnitude(offset,5.5f*dt*HaulFactor) + Vector3.down*(2f*dt));
            transform.rotation=Quaternion.RotateTowards(transform.rotation,player.rotation,300f*dt*HaulFactor);
            Vector3 moved=transform.position-before;
            float speed=Vector3.ProjectOnPlane(moved,Vector3.up).magnitude/dt;
            if(Creak && load>.12f && Time.time>=creakAt && (Mathf.Abs(speed-lastSpeed)>1.1f || Mathf.Abs(turn)>8 && speed>.25f)){
                if(!axleAudio){axleAudio=gameObject.AddComponent<AudioSource>();axleAudio.spatialBlend=1;axleAudio.playOnAwake=false;}
                axleAudio.pitch=.65f-.16f*load;axleAudio.PlayOneShot(Creak,.20f+.15f*load);creakAt=Time.time+.8f;
            }
            lastSpeed=speed;
            foreach(var wheel in wheels) wheel.Rotate(Vector3.up,-Vector3.Dot(moved,transform.forward)*2*Mathf.Rad2Deg/wheel.localScale.x,Space.Self);
            if (Vector3.Distance(player.position,transform.position)>3.2f) Pushing=false;
        }

        public bool AtFarmer(Vector3 counter)
        {
            var delta=transform.position-counter;
            return delta.x*delta.x+delta.z*delta.z <= 2.8f*2.8f;
        }
    }
}
