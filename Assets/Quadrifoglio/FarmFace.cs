using UnityEngine;

namespace Quadrifoglio
{
    // Pose the eyes and one character gesture independently of the mouth and story animation.
    [System.Serializable]
    internal sealed class FarmFace
    {
        FarmFace(){}

        [SerializeField] Transform leftEye,rightEye,brow,head;
        [SerializeField] Vector3 leftSize,rightSize,browRest;
        [SerializeField] Quaternion headRest;
        [SerializeField] float phase;
        float attention;

        public FarmFace(Transform left,Transform right,Transform eyebrow,Transform headPivot)
        {
            leftEye=left;rightEye=right;brow=eyebrow;head=headPivot;
            leftSize=left.localScale;rightSize=right.localScale;
            if(brow)browRest=brow.localPosition;
            if(head)headRest=head.localRotation;
            phase=brow?1.23f:3.07f;
        }

        public void Present(float time,float dt,bool engaged)
        {
            float cycle=Mathf.Repeat(time+phase,9.7f);
            float blink=Mathf.Max(Blink(cycle,.32f),Blink(cycle,4.6f+phase*.4f));
            var squash=new Vector3(1,1-.92f*blink,1);
            leftEye.localScale=Vector3.Scale(leftSize,squash);
            rightEye.localScale=Vector3.Scale(rightSize,squash);
            attention=Mathf.MoveTowards(attention,engaged?1:0,dt*3.2f);
            if(brow)brow.localPosition=browRest+Vector3.up*(attention*(.014f+.010f*Mathf.Cos(time*2.4f)));
            if(head)head.localRotation=headRest*Quaternion.Euler(1.8f*attention,0,attention*(5.8f+1.2f*Mathf.Sin(time*1.85f)));
        }
        static float Blink(float t,float start)
        {
            float u=t-start;
            return Mathf.SmoothStep(0,1,u/.08f)*(1-Mathf.SmoothStep(0,1,(u-.08f)/.12f));
        }
    }
}
