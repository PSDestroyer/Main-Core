using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class MachineYard
    {
        static readonly Vector3 HitchPin=new(0,.50f,-1.33f);
        static readonly Vector3 TrailerBed=new(0,.15f,-2.18f);
        static readonly Vector3 BodyCentre=TrailerBed+Vector3.up*.11f;
        static readonly Vector3 BodyHalfExtents=new(1.0f,.63f,1.18f);
        const float TongueToAxle=2.34f, HalfTrack=.90f, TrailerWheelRadius=.38f, MaximumFold=70f;
        [SerializeField] Transform trailerPivot;
        [SerializeField] Transform[] trailerWheels=new Transform[2];
        // Only the driver is excluded. A second solid hit always blocks the rig.
        readonly Collider[] trailerContacts=new Collider[2];
        float articulation;
        internal Vector3 TrailerLip=>trailerGate.position;
        internal Vector3 TrailerBedPosition=>trailerPivot.TransformPoint(TrailerBed);

        Transform BuildTrailer(Transform tractor,out Transform gate,out Transform pile)
        {
            var pivot=Group("Trailer hitch",HitchPin,tractor);
            for(int s=-1;s<=1;s+=2){
                Tube(tractor,"Drawbar clevis",new[]{new Vector3(0,.50f+s*.051f,-1.04f),HitchPin+new Vector3(0,s*.051f,-.045f)},.048f,castIron);
                Tube(pivot,"Tongue rail",new[]{new Vector3(0,0,-.027f),new Vector3(s*.09f,0,-.34f),new Vector3(s*.62f,.07f,-1.54f)},.044f,brightSteel);
            }
            Box(tractor,"Hitch pin",HitchPin,new(.067f,.11f,.067f),antiqueBrass,PrimitiveType.Cylinder);
            Box(pivot,"Drawbar eye",Vector3.zero,new(.16f,.024f,.16f),brightSteel,PrimitiveType.Cylinder);
            Box(pivot,"Trailer bed",TrailerBed,new(1.68f,.15f,2.31f),brightSteel);
            gate=Group("Trailer gate",TrailerBed+new Vector3(0,.03f,-1.13f),pivot);
            Box(gate,"Endboard",new(0,.34f,0),new(1.67f,.69f,.09f),paint);
            Box(pivot,"Endboard",TrailerBed+new Vector3(0,.37f,1.13f),new(1.67f,.69f,.09f),paint);
            Tube(pivot,"Trailer axle",new[]{new Vector3(-HalfTrack,-.12f,-TongueToAxle),new Vector3(HalfTrack,-.12f,-TongueToAxle)},.068f,castIron);
            for(int s=-1;s<=1;s+=2){
                Box(pivot,"Sideboard",TrailerBed+new Vector3(s*.82f,.37f,0),new(.09f,.69f,2.32f),paint);
                for(int j=-1;j<=1;j++)Box(pivot,"Sideboard strap",TrailerBed+new Vector3(s*.875f,.37f,j*.98f),new(.022f,.70f,.057f),antiqueBrass);
                Box(pivot,"Trailer top rail",TrailerBed+new Vector3(s*.82f,.73f,0),new(.12f,.055f,2.38f),hide);
                trailerWheels[(s+1)/2]=Wheel(pivot,s*HalfTrack,TrailerWheelRadius-HitchPin.y,-TongueToAxle,2*TrailerWheelRadius);
            }
            pile=Box(pivot,"Trailer clover",TrailerBed+Vector3.up*.14f,new(1.55f,.1f,2.1f),palette.Get(Pigment.Orchard),PrimitiveType.Sphere);
            pile.gameObject.SetActive(false);
            var parkedBody=pivot.gameObject.AddComponent<BoxCollider>();
            parkedBody.center=BodyCentre;parkedBody.size=BodyHalfExtents*2;
            return pivot;
        }

        bool Blocked(Vector3 centre,Vector3 extents,Quaternion rotation,Collider driver)
        {
            int count=Physics.OverlapBoxNonAlloc(centre,extents,trailerContacts,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            return count>1 || count==1 && trailerContacts[0]!=driver;
        }

        internal bool TryTow(Pose before,Pose after,Collider driver)
        {
            var oldPin=before.position+before.rotation*HitchPin;
            var newPin=after.position+after.rotation*HitchPin;
            var delta=newPin-oldPin;
            var oldHeading=before.rotation*Quaternion.Euler(0,articulation,0);
            var local=Quaternion.Inverse(oldHeading)*delta;
            // The axle rolls along its mid-step heading. Only lateral pin travel turns the trailer.
            float turn=2*Mathf.Atan2(local.x,2*TongueToAxle+local.z)*Mathf.Rad2Deg;
            var newHeading=oldHeading*Quaternion.Euler(0,turn,0);
            float fold=Mathf.DeltaAngle(after.rotation.eulerAngles.y,newHeading.eulerAngles.y);
            if(Mathf.Abs(fold)>MaximumFold && Mathf.Abs(fold)>Mathf.Abs(articulation))return false;
            if(Blocked(newPin+newHeading*BodyCentre,BodyHalfExtents,newHeading,driver)
                || Blocked(newPin+newHeading*new Vector3(0,0,-.54f),new Vector3(.22f,.065f,.49f),newHeading,driver))return false;

            articulation=fold;
            trailerPivot.localRotation=Quaternion.Euler(0,fold,0);
            var midHeading=oldHeading*Quaternion.Euler(0,turn*.5f,0);
            float run=Vector3.Dot(delta,midHeading*Vector3.forward);
            for(int i=0;i<trailerWheels.Length;i++){
                float wheelRun=run-(2*i-1)*HalfTrack*turn*Mathf.Deg2Rad;
                trailerWheels[i].Rotate(Vector3.up,-wheelRun/TrailerWheelRadius*Mathf.Rad2Deg,Space.Self);
            }
            return true;
        }
    }
}
