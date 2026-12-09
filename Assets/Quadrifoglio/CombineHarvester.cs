using UnityEngine;

namespace Quadrifoglio
{
    public sealed class CombineHarvester : MonoBehaviour
    {
        public const float HeaderOffset=2.55f;
        public static readonly Vector3 CabOffset=new(0,.65f,.96f);
        public static float HeaderHalfWidth(int level)=>4.2f+.45f*level;

        [SerializeField] Transform header,reel,steeringWheel,outlet,dischargeFlap;
        [SerializeField] Transform auger,knifeBar;
        float knifePhase;
        [SerializeField] Transform[] wheels;
        [SerializeField] Collider[] parkedColliders;
        internal Transform Handwheel=>steeringWheel;
        internal Transform Outlet=>outlet;

#if UNITY_EDITOR
        public void FitFeeder(Transform feedAuger,Transform cutterBar)
        {
            auger=feedAuger;knifeBar=cutterBar;
        }
        public void Fit(Transform cuttingHead,Transform drum,Transform wheel,Transform spout,Transform flap,Transform[] tyres)
        {
            header=cuttingHead;reel=drum;steeringWheel=wheel;outlet=spout;dischargeFlap=flap;wheels=tyres;
            parkedColliders=GetComponentsInChildren<Collider>(true);
        }
#endif
        internal void SetMounted(bool mounted)
        {
            foreach(var solid in parkedColliders)solid.enabled=!mounted;
        }

        internal void SetHeaderLevel(int level)
        {
            float width=HeaderHalfWidth(level)/HeaderHalfWidth(0);
            if(!Mathf.Approximately(header.localScale.x,width))header.localScale=new(width,1,1);
        }

        internal void Present(float travel,float steer,bool cutting,float unloading)
        {
            if(cutting){
                float dt=Time.deltaTime;
                reel.Rotate(Vector3.right,185*dt,Space.Self);
                if(auger)auger.Rotate(Vector3.right,-260*dt,Space.Self);
                knifePhase=Mathf.Repeat(knifePhase+dt*32,2*Mathf.PI);
                if(knifeBar)knifeBar.localPosition=Vector3.right*(.048f*Mathf.Sin(knifePhase));
            }
            steeringWheel.localRotation=Quaternion.AngleAxis(-steer*120,Vector3.forward);
            foreach(var wheel in wheels)wheel.Rotate(Vector3.up,-travel*2*Mathf.Rad2Deg/wheel.localScale.x,Space.Self);
            dischargeFlap.localRotation=Quaternion.Euler(-65*Mathf.Sin(Mathf.PI*unloading),0,0);
        }
    }
}
