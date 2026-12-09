using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class FieldSession
    {
        float stepElapsed, stepDuration, stepFov;
        bool stepFromRig, pickOnLanding;
        Vector3 stepStart, stepEnd, stepCorner, stepEye;
        Quaternion stepLook;
        Transform stepFlower;

        void BeginStepToHand()
        {
            stepFlower=Power.LuckyBrake && Field.Spotted ? Field.Spotted : Field.IsQuest(target) ? target : null;
            stepStart=player.position;
            stepEnd=stepCorner=stepStart;
            stepFromRig=Power.Mounted;
            if(stepFromRig && !FindLanding()){
                Notify("No room to step down here.");
                return;
            }
            stepEye=eyes.transform.localPosition;
            stepLook=eyes.transform.rotation;
            stepFov=eyes.fieldOfView;
            stepDuration=Power.CabVehicle?.86f:stepFromRig?.56f:.32f;
            stepElapsed=0;
            pickOnLanding=false;
            if(stepFromRig){
                Power.Park();
                eyes.transform.localPosition=stepEye;
                eyes.fieldOfView=stepFov;
            }else Power.Suspend();
            rhythm.Reset();
            showStroke=false;
            Prompt="";
            pumpGlance=trailerGlance=driverLookYaw=0;
        }

        bool FindLanding()
        {
            // Follow the running board on the flower's side, then walk clear of the cutter.
            float side=stepFlower && Vector3.Dot(stepFlower.position-stepStart,player.right)<0 ? -1 : 1;
            float clearance=Ledger.Equipped==FieldTool.Combine?2.05f:Ledger.Equipped==FieldTool.Tractor?1.6f:1.05f;
            Vector3? freeBoard=null;
            for(int i=0;i<2;i++,side=-side){
                Vector3 outwards=player.right*side;
                var board=stepStart+outwards*clearance;
                Vector3 landing=board;
                if(stepFlower){
                    Vector3 beside=stepFlower.position+outwards*.79f+player.forward*.54f;
                    landing=beside;
                    landing.y=stepStart.y;
                }
                // Ignore clover triggers and the floor touching the soles.
                if(!ClearFooting(board) || !ClearPath(stepStart,board))continue;
                freeBoard??=board;
                if(!ClearFooting(landing) || !ClearPath(board,landing))continue;
                stepCorner=board;
                stepEnd=landing;
                return true;
            }
            if(!freeBoard.HasValue)return false;
            stepEnd=stepCorner=freeBoard.Value;
            return true;
        }

        bool ClearPath(Vector3 from,Vector3 to)
        {
            Vector3 travel=to-from;
            if(travel.sqrMagnitude<.001f)return true;
            float radius=motor.radius;
            return !Physics.CapsuleCast(from+Vector3.up*(radius+.11f),from+Vector3.up*(motor.height-radius),
                radius,travel.normalized,travel.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        bool ClearFooting(Vector3 at)
        {
            float radius=motor.radius+.025f;
            return !Physics.CheckCapsule(at+Vector3.up*(radius+.11f),at+Vector3.up*(motor.height-radius),
                radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        void AdvanceStep(float dt)
        {
            stepElapsed+=dt;
            float t=Mathf.Clamp01(stepElapsed/stepDuration);
            float ease=Mathf.SmoothStep(0,1,t);
            if(stepFromRig){
                // Move out sideways first so the camera passes beside the bonnet.
                player.position=Vector3.Lerp(Vector3.Lerp(stepStart,stepCorner,ease),Vector3.Lerp(stepCorner,stepEnd,ease),ease);
                float drop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.89f,t));
                eyes.transform.localPosition=Vector3.Lerp(stepEye,Vector3.up*1.48f,drop)
                    + Vector3.up*(.048f*Mathf.Sin(2*Mathf.PI*t)*Mathf.Sin(Mathf.PI*t));
            }
            Quaternion finish=stepLook;
            if(stepFlower && stepFlower.gameObject.activeInHierarchy){
                Vector3 flower=stepFlower.TransformPoint(Vector3.up*.18f);
                finish=Quaternion.LookRotation(flower-eyes.transform.position);
            }
            eyes.transform.rotation=Quaternion.Slerp(stepLook,finish,ease);
            eyes.fieldOfView=Mathf.Lerp(stepFov,WalkingFov,ease);
            if(t<1)return;
            if(!stepFromRig){
                Ledger.Equip(FieldTool.Hand);
                Power.EquipChanged();
            }
            // Hand the final world-facing direction back to the normal mouse-look controller.
            Vector3 facing=finish*Vector3.forward;
            player.rotation=Quaternion.Euler(0,Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg,0);
            pitch=Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(facing.y,-1,1))*Mathf.Rad2Deg,-80,88);
            eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
            verticalSpeed=-2;
            stepDuration=0;
            Physics.SyncTransforms();
            UpdateAim();
            bool collect=pickOnLanding && stepFlower && target==stepFlower;
            stepFlower=null;
            if(collect)Harvest();
        }
    }
}
