using UnityEngine;

namespace Quadrifoglio
{
    [RequireComponent(typeof(Light))]
    public sealed class VehicleHeadlamp : MonoBehaviour
    {
        [SerializeField] MeshRenderer beam;
        [SerializeField] Renderer glass;
        FieldSession session;
        Light spot;
        MaterialPropertyBlock beamTint;
        MaterialPropertyBlock glassTint;
        Color daylightGlass;
        float fullIntensity, lastStrength=-1;
        static readonly int Strength=Shader.PropertyToID("_Strength");
        static readonly int BaseColor=Shader.PropertyToID("_BaseColor");

#if UNITY_EDITOR
        public void SetLenses(MeshRenderer volume,Renderer lens){beam=volume;glass=lens;}
#endif

        void Awake()
        {
            session=GetComponentInParent<FieldSession>();
            spot=GetComponent<Light>();
            fullIntensity=spot.intensity;
            beamTint=new MaterialPropertyBlock();
            glassTint=new MaterialPropertyBlock();
            daylightGlass=glass.sharedMaterial.color;
        }

        void LateUpdate()
        {
            float strength=session.Lore.Nightfall;
            bool lit=strength>.005f;
            if(strength!=lastStrength){
                lastStrength=strength;
                spot.enabled=beam.enabled=lit;
                spot.intensity=fullIntensity*strength;
                beamTint.SetFloat(Strength,strength);
                beam.SetPropertyBlock(beamTint);
                glass.GetPropertyBlock(glassTint);
                glassTint.SetColor(BaseColor,Color.Lerp(daylightGlass,new Color(2.9f,2.15f,1.25f),strength));
                glass.SetPropertyBlock(glassTint);
            }
            if(!lit)return;
            // Stop the shaft at solid scenery ahead, even when seen from the side.
            float length=spot.range;
            if(Physics.Raycast(transform.position,transform.forward,out var hit,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                length=Mathf.Clamp(hit.distance+.06f,.12f,length);
            float width=.18f+2f*length*Mathf.Tan(spot.spotAngle*.5f*Mathf.Deg2Rad);
            var t=beam.transform;
            t.localPosition=Vector3.forward*(length*.5f);
            t.localScale=new Vector3(width,width,length);
            beamTint.SetFloat("_Length",length);
            beamTint.SetFloat("_Width",width);
            beamTint.SetFloat("_Range",spot.range);
            beam.SetPropertyBlock(beamTint);
        }
    }
}
