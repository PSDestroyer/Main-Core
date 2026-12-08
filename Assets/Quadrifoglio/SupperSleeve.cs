using UnityEngine;

namespace Quadrifoglio
{
    // The same animated hand both passes the clover and pulls the cloth across the saucer.
    public sealed class SupperSleeve : MonoBehaviour
    {
        [SerializeField] Transform palm;
#if UNITY_EDITOR
        public void Fit(Transform hand){palm=hand;Pose();}
#endif
        void LateUpdate()=>Pose();
        void Pose()
        {
            var reach=transform.parent.InverseTransformPoint(palm.position)-transform.localPosition;
            if(reach.sqrMagnitude<.000001f)return;
            transform.localRotation=Quaternion.FromToRotation(Vector3.up,reach);
            transform.localScale=new(1,reach.magnitude,1);
        }
    }
}
