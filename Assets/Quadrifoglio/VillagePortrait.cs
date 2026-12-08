using UnityEngine;

namespace Quadrifoglio
{
    public sealed class VillagePortrait : MonoBehaviour
    {
        [SerializeField] SkinnedMeshRenderer face;
        [SerializeField] Transform animatedEye;
        [SerializeField] float restHeight,phase;

#if UNITY_EDITOR
        public void Bind(SkinnedMeshRenderer renderer,Transform oldHead,Transform eye,float offset)
        {
            face=renderer;animatedEye=eye;restHeight=eye?eye.localScale.y:1;phase=offset;
            var mouth=oldHead?oldHead.GetComponentInChildren<SpeakingMouth>(true):null;
            if(mouth)mouth.UsePortrait(renderer);
        }
#endif
        void LateUpdate()
        {
            if(!face.isVisible)return;
            float t=Mathf.Repeat(Time.time+phase,4.8f+phase*.2f);
            float blink=animatedEye?1-animatedEye.localScale.y/restHeight:Mathf.Clamp01(1-Mathf.Abs(t-.11f)/.11f);
            face.SetBlendShapeWeight(2,Mathf.Clamp01(blink)*100);
        }
    }
}
