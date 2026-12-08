using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    public sealed class HarvestFeedback : MonoBehaviour
    {

        const float LuckySeconds = .92f;

        struct Stem
        {
            public Transform Visual;
            public Vector3 Root, Scale;
            public Quaternion Rotation, Bent;
            public float Start, Contact,Tempo;
            public int Stroke, Index;
            public FieldTool Tool;
            public Vector3 Sweep;
            public bool Touched;
            public bool Lucky;
        }

        readonly List<Stem> moving = new(24);
        readonly Stack<MeshFilter> available = new();
        [SerializeField] Camera eyes;
        [SerializeField] AudioSource[] voices;
        [SerializeField] AudioClip pluck, rake, scythe;
        ToolRack tools;
        ToolRhythm rhythm;
        int nextVoice;
        float lastPick = float.NegativeInfinity;
        float revealUntil;
        public int LastCount { get; private set; }
        public float CountOpacity => Mathf.Clamp01((lastPick + .60f - Time.time) / .28f);
        public bool RevealingLucky => Time.time < revealUntil;

        internal void BindTools(ToolRack rack,ToolRhythm beat){tools=rack;rhythm=beat;}
        public void Initialize(Camera camera,ToolRack tools,ToolRhythm rhythm,AudioClip pluck,AudioClip rake,AudioClip scythe)
        {
            eyes=camera; this.tools=tools; this.rhythm=rhythm;
            this.pluck=pluck; this.rake=rake; this.scythe=scythe;
            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++)
            {
                var emitter = new GameObject("Clover rustle");
                emitter.transform.SetParent(transform, false);
                var source = emitter.AddComponent<AudioSource>();
                source.playOnAwake = false;

                source.spatialBlend = .55f;
                source.dopplerLevel = 0;
                source.minDistance = 2;
                voices[i] = source;
            }
        }

        public void Show(List<Transform> picked, Transform lucky)
        {
            lastPick = Time.time;
            LastCount = picked.Count;
            for (int i = 0; i < picked.Count; i++)
            {
                var plant = picked[i];
                var tool=rhythm.Tool;
                Vector3 direction=tool==FieldTool.Hand
                    ? Vector3.ProjectOnPlane(eyes.transform.position-plant.position,Vector3.up).normalized
                    : tools.StrokeDirection;
                var axis=Vector3.Cross(Vector3.up,direction);
                if(axis.sqrMagnitude<.001f) axis=eyes.transform.right;
                float contact=tool==FieldTool.Hand ? .098f : ToolRhythm.Contact(tools.ContactFraction(plant.position));
                bool special=plant==lucky;
                moving.Add(new Stem {
                    Visual=BorrowVisual(plant), Root=plant.position, Scale=plant.lossyScale,
                    Rotation=plant.rotation, Bent=Quaternion.AngleAxis(tool==FieldTool.Scythe?72:32,axis)*plant.rotation,
                    Start=lastPick, Tempo=tool==FieldTool.Hand && !special?rhythm.HandTempo:1, Contact=contact, Tool=tool, Index=i, Stroke=rhythm.Stroke, Sweep=direction, Lucky=special
                });
                if(special) revealUntil=lastPick+contact+LuckySeconds;
            }
            if(rhythm.Tool!=FieldTool.Hand)
                Sound(rhythm.Tool==FieldTool.Rake?rake:scythe,picked[0].position,Mathf.Min(.92f,.54f+picked.Count*.047f));
        }

        void Sound(AudioClip clip,Vector3 root,float volume)
        {
            var source=voices[nextVoice];
            nextVoice=(nextVoice+1)%voices.Length;
            source.transform.position=root+Vector3.up*.2f;
            source.pitch=Random.Range(.96f,1.05f)*(clip==rake?Mathf.Lerp(1,.78f,Mathf.InverseLerp(1,12,LastCount)):1);
            source.volume=volume; source.clip=clip; source.Play();
        }

        Transform BorrowVisual(Transform plant)
        {
            if (!available.TryPop(out var visual))
            {
                var obj = new GameObject("Picked stem");
                obj.transform.SetParent(transform, false);
                visual = obj.AddComponent<MeshFilter>();
                obj.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            visual.sharedMesh = plant.GetComponent<MeshFilter>().sharedMesh;
            visual.GetComponent<MeshRenderer>().sharedMaterial = plant.GetComponent<MeshRenderer>().sharedMaterial;
            visual.transform.SetPositionAndRotation(plant.position, plant.rotation);
            visual.transform.localScale = plant.lossyScale;
            visual.gameObject.SetActive(true);
            return visual.transform;
        }

        int audibleBeat=-1;
        public void Present()
        {
            if(rhythm.Ready(Time.time,rhythm.Tool) && tools.IsPresented && audibleBeat!=rhythm.Stroke){
                audibleBeat=rhythm.Stroke;Sound(rhythm.Tool==FieldTool.Scythe?scythe:pluck,tools.WorkingPoint,.15f);
            }
            for(int i=moving.Count-1;i>=0;i--)
            {
                Stem stem=moving[i];
                float age=(Time.time-stem.Start)*stem.Tempo;
                float sinceContact=age-stem.Contact;
                if(sinceContact>=(stem.Lucky ? LuckySeconds : .45f))
                {
                    stem.Visual.gameObject.SetActive(false);
                    available.Push(stem.Visual.GetComponent<MeshFilter>());
                    moving.RemoveAt(i);
                    continue;
                }
                if(sinceContact>=0 && !stem.Touched)
                {
                    stem.Touched=true; moving[i]=stem;
                    if(stem.Tool==FieldTool.Scythe && !stem.Lucky) LeaveStubble(stem);
                    if(stem.Tool==FieldTool.Hand && stem.Index==0 || stem.Tool==FieldTool.Rake && stem.Index<3)
                        Sound(pluck,stem.Root,stem.Tool==FieldTool.Hand?.66f:.24f);
                }

                float bend=stem.Tool==FieldTool.Scythe ? Mathf.Clamp01(sinceContact/.095f)
                    : Mathf.InverseLerp(stem.Contact-.045f,stem.Contact,age);
                var rotation=Quaternion.Slerp(stem.Rotation,stem.Bent,bend);
                Vector3 root=stem.Root;
                Vector3 scale=stem.Scale;
                var basket=eyes.ViewportToWorldPoint(new(.70f,-.22f,.68f));
                if(stem.Lucky)
                {
                    float lift=Mathf.SmoothStep(0,1,sinceContact/.28f);
                    var face=Quaternion.LookRotation(eyes.transform.up,-eyes.transform.forward);
                    rotation=Quaternion.Slerp(rotation,face,lift);
                    scale*=Mathf.Lerp(1,.8f,lift);
                    var center=eyes.ViewportToWorldPoint(new(.50f,.50f,.72f));
                    root=Vector3.Lerp(root,center-face*Vector3.Scale(new(.025f,.23f,0),scale),lift);
                }
                else if(stem.Tool==FieldTool.Scythe)
                {
                    float fall=Mathf.Clamp01(sinceContact/.15f);
                    root+=stem.Sweep*.18f*fall+Vector3.up*(.12f*Mathf.Sin(Mathf.PI*fall));
                    float collect=Mathf.SmoothStep(0,1,(sinceContact-.15f)/.29f);
                    root=Vector3.Lerp(root,basket,collect);
                    scale*=Mathf.Lerp(1,.42f,collect);
                }
                else if(sinceContact>=0)
                {
                    float gather=Mathf.SmoothStep(0,1,sinceContact/.065f);
                    // Once another swing begins, the old bundle continues into the basket.
                    Vector3 grip=stem.Stroke==rhythm.Stroke && tools.IsPresented ? tools.WorkingPoint : basket;
                    var bunch=eyes.transform.right*((stem.Index%5-2)*.032f)+eyes.transform.up*((stem.Index%3)*.015f);
                    root=Vector3.Lerp(root,grip+bunch,gather);
                    if(stem.Tool==FieldTool.Hand)
                        rotation=Quaternion.AngleAxis(13*(stem.Index%5-2)*gather,eyes.transform.forward)*rotation;
                    float collect=Mathf.SmoothStep(0,1,(sinceContact-.16f)/.26f);
                    root=Vector3.Lerp(root,basket,collect);
                    scale*=Mathf.Lerp(1,.48f,gather);
                }
                stem.Visual.SetPositionAndRotation(root,rotation);
                stem.Visual.localScale=scale;
            }
        }

        readonly Queue<GameObject> stubble=new();
        void LeaveStubble(Stem stem)
        {
            var stub=stubble.Count>=160 ? stubble.Dequeue() : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stubble.Enqueue(stub);
            stub.name="Cut stalk"; stub.transform.SetParent(transform,false);
            stub.GetComponent<Collider>().enabled=false;
            stub.GetComponent<Renderer>().sharedMaterial=stem.Visual.GetComponent<Renderer>().sharedMaterial;
            stub.transform.position=stem.Root+Vector3.up*.024f;
            stub.transform.localScale=new(.019f,.024f,.019f);
        }
    }
}
