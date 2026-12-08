using UnityEngine;

namespace Quadrifoglio
{
    public sealed class FodderCart : MonoBehaviour
    {
        CharacterController axle;
        Transform pile, gate;
        public Vector3 UnloadLip => transform.TransformPoint(new Vector3(0,.61f,.64f));
        public void OpenGate(float amount) => gate.localRotation = Quaternion.Euler(98f*amount,0,0);
        readonly Transform[] wheels = new Transform[2];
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
            pile = Part("Fodder",new(0,.52f,0),new(.84f,.01f,1.0f),fodder);
            ShowLoad(0);
            axle = gameObject.AddComponent<CharacterController>();
            axle.center = Vector3.up*.48f; axle.height=.96f; axle.radius=.44f;
            axle.stepOffset=.15f; axle.skinWidth=.025f;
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
        public void ShowLoad(int stems)
        {
            pile.gameObject.SetActive(stems>0);
            float height=.64f*stems/Capacity;
            pile.localScale=new(.84f,height,1);
            pile.localPosition=new(0,.51f+height*.5f,0);
        }

        public void TogglePush() => Pushing=!Pushing;
        public void Follow(Transform player, float dt)
        {
            if (!Pushing) return;
            Vector3 offset=player.position + player.forward*1.32f - transform.position;
            offset.y=0;
            Vector3 before=transform.position;
            axle.Move(Vector3.ClampMagnitude(offset,5.5f*dt*HaulFactor) + Vector3.down*(2f*dt));
            transform.rotation=Quaternion.RotateTowards(transform.rotation,player.rotation,300f*dt*HaulFactor);
            Vector3 moved=transform.position-before;
            foreach(var wheel in wheels) wheel.Rotate(Vector3.up,Vector3.Dot(moved,transform.forward)*180f,Space.Self);
            if (Vector3.Distance(player.position,transform.position)>3.2f) Pushing=false;
        }

        public bool AtFarmer(Vector3 counter)
        {
            var delta=transform.position-counter;
            return delta.x*delta.x+delta.z*delta.z <= 2.8f*2.8f;
        }
    }
}
