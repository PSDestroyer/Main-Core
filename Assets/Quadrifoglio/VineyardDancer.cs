using UnityEngine;

namespace Quadrifoglio
{
    public sealed class VineyardDancer : MonoBehaviour
    {
        [SerializeField] Transform figure,chest,neck,palm,cutting;
        [SerializeField] Transform wineSurface;
        [SerializeField] AudioClip tread,tap,stamp;
        [SerializeField] Transform[] hips,knees,ankles,shoulders,elbows;
        [SerializeField] SkinnedMeshRenderer face;
        [SerializeField] MeshFilter leafMesh;
        [SerializeField] MeshRenderer leafPaint;
        [SerializeField] Vector3 footOrigin;
        const float BeatsPerMinute=106f;
        readonly AudioSource[] footsteps=new AudioSource[2];
        TreadingMust must;
        bool leafInWine;
        FieldSession session;
        float beat=.9f,speech,tasting=-1;
        internal bool Tasting=>tasting>=0;

#if UNITY_EDITOR
        public void Fit(GrandsonBody rig,Transform head,Transform hand,Transform sprig,Transform wine,SkinnedMeshRenderer portrait,
            AudioClip normalStep,AudioClip quickStep,AudioClip heavyStep)
        {
            figure=rig.transform;chest=rig.torso;neck=head;palm=hand;cutting=sprig;wineSurface=wine;face=portrait;
            hips=rig.hips;knees=rig.knees;ankles=rig.ankles;shoulders=rig.shoulders;elbows=rig.elbows;
            leafMesh=cutting.GetComponent<MeshFilter>();leafPaint=cutting.GetComponent<MeshRenderer>();
            footOrigin=figure.localPosition;PoseDance();
            tread=normalStep;tap=quickStep;stamp=heavyStep;
        }
#endif
        void Awake()
        {
            session=GetComponentInParent<FieldSession>();
            for(int i=0;i<footsteps.Length;i++){
                var emitter=new GameObject(i==0?"Left grape tread":"Right grape tread");
                emitter.transform.SetParent(transform,false);
                var source=emitter.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=1;
                source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=1.5f;source.maxDistance=13;
                source.volume=.64f;
                footsteps[i]=source;
            }
            must=new TreadingMust(wineSurface);
        }
        void OnDestroy()=>must?.Dispose();
        internal void Speak()=>speech=2.4f;
        internal void StartTasting(Transform original)
        {
            leafMesh.sharedMesh=original.GetComponent<MeshFilter>().sharedMesh;
            leafPaint.sharedMaterial=original.GetComponent<MeshRenderer>().sharedMaterial;
            tasting=0;cutting.position=palm.position;cutting.gameObject.SetActive(true);Speak();
        }
        internal bool AdvanceTasting(float dt)
        {
            if(!Tasting)return false;
            tasting+=dt;
            if(tasting<3.1f)return false;
            SetLeafInWine(1);
            tasting=-1;leafInWine=true;Speak();return true;
        }
        void LateUpdate()
        {
            if(session && session.ScreenMode is FieldSession.View.Pause or FieldSession.View.Settings)return;
            AdvanceDance(Time.deltaTime);
        }
        void AdvanceDance(float dt)
        {
            int previous=StepAt(beat);
            beat=Mathf.Repeat(beat+dt*BeatsPerMinute/60f,8f);
            int current=StepAt(beat);
            speech=Mathf.Max(0,speech-dt);
            must.Advance(dt);
            PoseDance();
            if(leafInWine)SetLeafInWine(1);
            if(current==previous || Tasting)return;
            // A foot lands at the end of its stride, when the next foot becomes the support.
            int landed=(current+9)%10;
            bool quick=landed%5 is 2 or 3,heavy=landed%5==4;
            var foot=ankles[current%2].TransformPoint(new Vector3(0,-.106f,.056f));
            must.Press(foot,quick,heavy);
            var source=footsteps[current%2];
            source.transform.position=foot;
            source.pitch=(landed%2==0)?1.035f:.965f;
            source.PlayOneShot(heavy?stamp:quick?tap:tread);
        }
        static int StepAt(float beat)
        {
            float bar=beat%4f;
            int step=bar<2f?(int)bar:bar<2.5f?2:bar<3f?3:4;
            return beat>=4f?step+5:step;
        }
        void PoseDance()
        {
            // Two walking beats, two quick treads, then a full stamp. The next bar leads with the other foot.
            float bar=beat%4f;
            int step=StepAt(beat)%5;
            bool quick=step==2 || step==3;
            float phase=quick?(bar-2f)*2f-(step-2):bar-Mathf.Floor(bar);
            float support=((step+(beat>=4f?1:0))%2==0)?-1f:1f;
            float weight=support*Mathf.Lerp(-1,1,Mathf.SmoothStep(0,1,phase/.44f));
            float lift=Pulse(phase,.12f,.66f,1f);
            float impact=Pulse(phase,0,.16f,.58f);
            float bow=Tasting?Mathf.SmoothStep(0,1,Mathf.Min(tasting/.55f,(3.1f-tasting)/.65f)):0;
            float dance=1-bow;
            float accent=step==4?1.35f:1f;
            float stride=quick?.48f:accent;
            float turn=Mathf.Sin(beat*Mathf.PI*.5f);
            figure.localPosition=footOrigin+new Vector3(.112f*weight*dance,
                -.056f-(step==4?.095f:.055f)*impact*dance-.025f*bow,.027f*turn*dance);
            figure.localRotation=Quaternion.Euler(0,(9*weight+5*turn)*dance,0);
            chest.localRotation=Quaternion.Euler(10+7*impact*dance+40*bow,(-24*weight+8*turn)*dance,
                (-12*weight-4*support*lift)*dance+14*bow);
            neck.localRotation=Quaternion.Euler(-6+7*impact*dance+17*bow,12*weight*dance,7*weight*dance);
            for(int i=0;i<2;i++){
                float side=i==0?-1:1;
                float raised=side==support?0:lift*stride*dance;
                var ankle=footOrigin+new Vector3(side*(.185f+.038f*raised),.161f+.23f*raised,
                    side*.040f+.115f*raised);
                PlantFoot(i,ankle,raised);
                float reach=(1-side*weight)*.5f;
                shoulders[i].localRotation=Quaternion.Euler(
                    Mathf.Lerp(-16-34*reach-8*turn,-48,bow),side*(10+12*reach)*dance,
                    side*(26+52*reach+8*lift)*dance);
                elbows[i].localRotation=Quaternion.Euler(Mathf.Lerp(-66+44*reach,-38,bow),0,side*6*dance);
            }
            face.SetBlendShapeWeight(0,speech>0?18+16*Mathf.Sin(speech*20):3);
            if(!Tasting)return;
            SetLeafInWine(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,1.65f,tasting)));
        }
        static float Pulse(float phase,float start,float peak,float end)
        {
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,peak,phase))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(peak,end,phase)));
        }

        // Solve in the vat's frame so the planted foot stays put as the hips shift above it.
        void PlantFoot(int i,Vector3 target,float raised)
        {
            var hip=hips[i];var knee=knees[i];var ankle=ankles[i];
            var origin=transform.InverseTransformPoint(hip.position);
            var direction=(target-origin).normalized;
            float thigh=knee.localPosition.magnitude,shin=ankle.localPosition.magnitude;
            float distance=Mathf.Clamp(Vector3.Distance(target,origin),Mathf.Abs(thigh-shin)+.001f,thigh+shin-.001f);
            float along=(thigh*thigh-shin*shin+distance*distance)/(2*distance);
            var bend=Vector3.ProjectOnPlane(new Vector3(i==0?-.18f:.18f,0,1),direction).normalized;
            var upper=direction*along+bend*Mathf.Sqrt(Mathf.Max(0,thigh*thigh-along*along));
            var lower=direction*distance-upper;
            hip.localRotation=Quaternion.FromToRotation(knee.localPosition,hip.parent.InverseTransformDirection(transform.TransformDirection(upper)));
            knee.localRotation=Quaternion.FromToRotation(ankle.localPosition,hip.InverseTransformDirection(transform.TransformDirection(lower)));
            ankle.rotation=transform.rotation*Quaternion.Euler(16*raised,i==0?-9:9,0);
        }

        void SetLeafInWine(float release)
        {
            var pinch=palm.TransformPoint(new Vector3(0,-.07f,.025f));
            var surface=wineSurface.position+transform.rotation*new Vector3(.32f,.034f,.64f);
            surface+=transform.up*must.HeightAt(surface);
            cutting.position=Vector3.Lerp(pinch,surface,release);
            cutting.rotation=transform.rotation*Quaternion.Euler(18*(1-release),24,12*(1-release));
            cutting.localScale=Vector3.Lerp(Vector3.one*.47f,new(.66f,.14f,.66f),release);
        }
    }
}
