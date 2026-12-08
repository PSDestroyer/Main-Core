using UnityEngine;

namespace Quadrifoglio
{
    // The picking sleeve is authored as one mesh, with the hand and all five fingers included.
    // Bend it at the elbow for this shot and return the original asset to the tutorial afterwards.
    internal sealed class EnzoPhotoGesture
    {
        static readonly Vector3 Elbow=new(.098f,-.179f,-.07f);
        static readonly Vector3 Pinch=new(.097f,-.411f,-.239f);
        static readonly Vector3 PaperCorner=new(.132f,.081f,0);
        readonly Transform actor,arm,photo;
        readonly Collider target;
        readonly Vector3 actorStart,photoHome,size;
        readonly Quaternion bodyRest,armRest,paperRest;
        readonly MeshFilter sleeve;
        readonly Mesh original,flexed;
        readonly Vector3[] vertices,normals,bent,bentNormals;
        readonly float[] weights;
        public Vector3 TablePosition=>photo.parent.TransformPoint(photoHome);

        public EnzoPhotoGesture(Transform actor,Transform arm,Transform photo)
        {
            this.actor=actor;this.arm=arm;this.photo=photo;
            actorStart=actor.localPosition;bodyRest=actor.localRotation;armRest=arm.localRotation;
            photoHome=photo.localPosition;paperRest=photo.localRotation;size=photo.localScale;
            target=photo.parent.GetComponent<Collider>();target.enabled=false;
            photo.gameObject.SetActive(false);photo.parent.gameObject.SetActive(true);
            sleeve=arm.Find("Articulated shirt and hand")?.GetComponent<MeshFilter>();
            if(!sleeve)return;
            original=sleeve.sharedMesh;flexed=Object.Instantiate(original);flexed.MarkDynamic();
            sleeve.sharedMesh=flexed;vertices=original.vertices;normals=original.normals;
            bent=new Vector3[vertices.Length];bentNormals=new Vector3[vertices.Length];weights=new float[vertices.Length];
            var forearm=(Pinch-Elbow).normalized;
            for(int i=0;i<weights.Length;i++)
                weights[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.055f,.055f,Vector3.Dot(vertices[i]-Elbow,forearm)));
        }

        static float Beat(float time,float from,float until)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,until,time));

        public void Pose(float time)
        {
            float reach=Beat(time,.025f,.21f),draw=Beat(time,.21f,.40f),place=Beat(time,.44f,.76f);
            float withdraw=Beat(time,.80f,.98f),lean=place*(1-withdraw);
            actor.localPosition=actorStart+bodyRest*new Vector3(-.34f,-.038f,-.14f)*lean;
            actor.localRotation=bodyRest*Quaternion.Euler(-32f*lean,-5f*lean,0);
            arm.localRotation=armRest;
            var rest=arm.TransformPoint(Pinch);
            var pocket=actor.TransformPoint(new(.043f,.61f,-.207f));
            var displayed=actor.TransformPoint(new(.13f,.80f,-.38f));
            var tableRotation=photo.parent.rotation*paperRest;
            var corner=Vector3.Scale(PaperCorner,size);
            var onTable=TablePosition+tableRotation*corner;
            var grip=Vector3.Lerp(rest,pocket,reach);
            grip=Vector3.Lerp(grip,displayed,draw);
            grip=Vector3.Lerp(grip,onTable,place)+Vector3.up*(.105f*Mathf.Sin(place*Mathf.PI));
            grip=Vector3.Lerp(grip,rest,withdraw)+Vector3.up*(.09f*Mathf.Sin(withdraw*Mathf.PI));
            grip=BendArm(grip,reach*(1-withdraw));

            photo.gameObject.SetActive(time>=.21f);
            if(time<.21f)return;
            if(time>=.76f){
                photo.localScale=size;photo.SetLocalPositionAndRotation(photoHome,paperRest);return;
            }
            // Expose the top edge first, then the print as it clears the bib pocket.
            float reveal=Beat(time,.21f,.38f);
            photo.localScale=Vector3.Scale(size,new(Mathf.Lerp(.42f,1,reveal),reveal,1));
            var shown=bodyRest*Quaternion.Euler(-9,-15,-12);
            photo.rotation=Quaternion.Slerp(actor.parent.rotation*shown,tableRotation,place);
            photo.position=grip-photo.rotation*Vector3.Scale(PaperCorner,photo.localScale);
        }

        Vector3 BendArm(Vector3 worldGrip,float weight)
        {
            var dest=arm.InverseTransformPoint(worldGrip);
            if(!sleeve){
                arm.localRotation=armRest*Quaternion.FromToRotation(Pinch,dest);
                return arm.TransformPoint(Pinch);
            }
            float upper=Elbow.magnitude,lower=(Pinch-Elbow).magnitude;
            float length=Mathf.Clamp(dest.magnitude,Mathf.Abs(upper-lower)+.001f,upper+lower-.0001f);
            var axis=dest.normalized;
            float along=(upper*upper-lower*lower+length*length)/(2*length);
            var pole=Vector3.ProjectOnPlane(new Vector3(1,-.5f,.26f),axis).normalized;
            var elbow=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var shoulder=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Elbow,elbow),weight);
            var wrist=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(Pinch-Elbow,axis*length-elbow),weight);
            var joint=shoulder*Elbow;
            for(int i=0;i<bent.Length;i++){
                bent[i]=Vector3.Lerp(shoulder*vertices[i],joint+wrist*(vertices[i]-Elbow),weights[i]);
                bentNormals[i]=Vector3.Lerp(shoulder*normals[i],wrist*normals[i],weights[i]).normalized;
            }
            flexed.vertices=bent;flexed.normals=bentNormals;flexed.RecalculateBounds();
            return arm.TransformPoint(joint+wrist*(Pinch-Elbow));
        }

        public void Finish()
        {
            actor.SetLocalPositionAndRotation(actorStart,bodyRest);arm.localRotation=armRest;
            photo.localScale=size;photo.SetLocalPositionAndRotation(photoHome,paperRest);
            photo.gameObject.SetActive(true);target.enabled=true;
            ReleaseMesh();
        }

        public void ReleaseMesh()
        {
            if(sleeve)sleeve.sharedMesh=original;
            if(flexed)Object.Destroy(flexed);
        }
    }
}
