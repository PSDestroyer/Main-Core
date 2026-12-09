using UnityEngine;

namespace Quadrifoglio
{
    [DefaultExecutionOrder(100)]
    public sealed class GrandsonBody : MonoBehaviour
    {
        public const string UpperLayer = "Player Upper Body";
        public Transform torso;
        public Transform[] hips, knees, ankles, shoulders, elbows;
        [SerializeField] Transform head;
        [SerializeField] Transform[] wrists;
        [SerializeField] MeshFilter[] gloves;
        [SerializeField] Mesh[] steeringGloves;
        readonly Mesh[] relaxedGloves = new Mesh[2];
        Renderer[][] armParts;
        bool handsOnWheel;
        FieldSession session;
        CharacterController player;
        Camera eyes;
        Renderer[] parts;
        Vector3 previousPosition;
        float phase, stride, direction = 1, seated, airborne;
        bool visible = true;

        void Awake()
        {
            player = GetComponentInParent<CharacterController>();
            session = GetComponentInParent<FieldSession>();
            if (!player || !session) { enabled = false; return; }
            eyes = player.GetComponentInChildren<Camera>(true);
            if (eyes) eyes.cullingMask &= ~LayerMask.GetMask(UpperLayer);
            parts = GetComponentsInChildren<Renderer>();
            armParts = new Renderer[shoulders.Length][];
            for (int i = 0; i < shoulders.Length; i++)
            {
                armParts[i] = shoulders[i].GetComponentsInChildren<Renderer>();
                relaxedGloves[i] = gloves[i].sharedMesh;
            }
            previousPosition = player.transform.position;
        }

        void LateUpdate()
        {
            bool show = session.ScreenMode != FieldSession.View.Keepsake && session.ScreenMode != FieldSession.View.Film &&
                        session.ScreenMode != FieldSession.View.Discovery && session.ScreenMode != FieldSession.View.Found;
            if (show != visible)
            {
                foreach (var part in parts) part.enabled = show;
                visible = show;
            }
            Vector3 position = player.transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(position - previousPosition, Vector3.up);
            previousPosition = position;
            float dt = Time.deltaTime;
            if (!show || dt <= 0) return;
            bool driving = session.Power.Mounted && session.Ledger.Equipped == FieldTool.Tractor;
            float speed = delta.magnitude / dt;
            airborne = Mathf.MoveTowards(airborne, !session.Power.Mounted && !player.isGrounded ? 1 : 0, dt * 8);
            bool walking = player.isGrounded && !session.Power.Mounted && speed > .08f && speed < 12f;
            stride = Mathf.MoveTowards(stride, walking ? Mathf.Clamp01(speed / 3.1f) : 0, dt * 5);
            if (walking)
            {
                phase = Mathf.Repeat(phase + delta.magnitude * 4.0f, Mathf.PI * 2);
                direction = Vector3.Dot(delta, player.transform.forward) < -delta.magnitude * .35f ? -1 : 1;
            }
            seated = Mathf.MoveTowards(seated, driving ? 1 : 0, dt * 6f);
            transform.localPosition = driving ? new Vector3(-.04f,.36f,-.58f) : Vector3.back * .26f;
            if (driving != handsOnWheel)
            {
                handsOnWheel = driving;
                int layer = driving ? hips[0].gameObject.layer : LayerMask.NameToLayer(UpperLayer);
                for (int i = 0; i < armParts.Length; i++)
                {
                    foreach (var part in armParts[i]) part.gameObject.layer = layer;
                    float reach = driving ? 1.22f : 1f;
                    shoulders[i].localScale = Vector3.one * reach;
                    wrists[i].localScale = Vector3.one / reach;
                    gloves[i].sharedMesh = driving ? steeringGloves[i] : relaxedGloves[i];
                }
            }
            float wave = Mathf.Sin(phase) * stride;
            torso.localRotation = Quaternion.Euler(Mathf.Lerp(2 * stride, 19, seated), 3 * wave, 1.7f * wave);
            if (driving)
            {
                var gaze = eyes.transform.localEulerAngles;
                var neck = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0,gaze.x)-19,-48,48),
                    Mathf.Clamp(Mathf.DeltaAngle(0,gaze.y),-82,82),0);
                head.localRotation = Quaternion.RotateTowards(head.localRotation,neck,360*dt);
            }
            else head.localRotation = Quaternion.identity;
            for (int i = 0; i < 2; i++)
            {
                float swing = (i == 0 ? wave : -wave) * direction;
                float bend = Mathf.Max(0, -swing);
                hips[i].localRotation = Quaternion.Euler(Mathf.Lerp(-29 * swing - 15 * airborne, -82, seated),0,0);
                knees[i].localRotation = Quaternion.Euler(Mathf.Lerp(26 * bend + 31 * airborne, 82, seated),0,0);
                ankles[i].localRotation = Quaternion.Euler(Mathf.Lerp(10 * swing - 12 * bend - 10 * airborne, 0, seated),0,0);
                shoulders[i].localRotation = Quaternion.Euler(Mathf.Lerp(18 * swing, -50, seated),0,0);
                elbows[i].localRotation = Quaternion.Euler(-7 * stride,0,0);
                wrists[i].localRotation = Quaternion.identity;
                if (driving) GripWheel(i, session.Power.SteeringWheel);
            }
        }

        void GripWheel(int i, Transform wheel)
        {
            float side = i == 0 ? -1 : 1;
            float turn = Mathf.DeltaAngle(0, wheel.localEulerAngles.z);
            // The rising hand slides first, so both arms stay on their own side at full lock.
            float start = turn * side > 0 ? 28f : 54f;
            float slide = Mathf.InverseLerp(start, start + 60f, Mathf.Abs(turn));
            float shift = -Mathf.Sign(turn) * Mathf.SmoothStep(0, 96, slide);
            Vector3 radius = wheel.rotation * (Quaternion.AngleAxis(shift, Vector3.forward) * (side * Vector3.right));
            Vector3 alongRim = Vector3.Cross(wheel.forward, radius) * side;
            Vector3 fingerDirection = (wheel.forward + .28f * radius).normalized;
            var gloveRotation = Quaternion.LookRotation(alongRim, -fingerDirection);
            var contact = wheel.position + radius * (MachineYard.HandwheelRadius + .015f);
            // The palm is below and slightly forward of the model's wrist pivot.
            var palm = new Vector3(side * .005f,-.066f,.010f);
            var wristTarget = contact - .028f * wheel.forward - gloveRotation * palm;

            var upper = shoulders[i];
            var lower = elbows[i];
            var wrist = wrists[i];
            Vector3 reach = wristTarget - upper.position;
            Vector3 axis = reach.normalized;
            float upperLength = Vector3.Distance(upper.position, lower.position);
            float lowerLength = Vector3.Distance(lower.position, wrist.position);
            float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength-lowerLength)+.0001f, upperLength+lowerLength-.0001f);
            float along = (upperLength*upperLength - lowerLength*lowerLength + distance*distance)/(2*distance);
            float bend = Mathf.Sqrt(Mathf.Max(0, upperLength*upperLength-along*along));
            var pole = transform.TransformDirection(new Vector3(side*.8f,-1,-.25f));
            Vector3 elbowDirection = axis * along + Vector3.ProjectOnPlane(pole, axis).normalized * bend;
            upper.rotation = Quaternion.FromToRotation(lower.position-upper.position, elbowDirection) * upper.rotation;
            var end = upper.position + axis * distance;
            lower.rotation = Quaternion.FromToRotation(wrist.position-lower.position, end-lower.position) * lower.rotation;
            wrist.rotation = gloveRotation;
        }
    }
}
