using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    public sealed class HarvestFeedback : MonoBehaviour
    {
        const float TugSeconds = .075f;
        const float PluckSeconds = .40f;
        const float LuckySeconds = .92f;

        struct Stem
        {
            public Transform Visual;
            public Vector3 Root, Scale;
            public Quaternion Rotation, Bent;
            public float Start;
            public bool Lucky;
        }

        readonly List<Stem> moving = new(24);
        readonly Stack<MeshFilter> available = new();
        Camera eyes;
        AudioSource[] voices;
        int nextVoice;
        float lastPick = float.NegativeInfinity;
        float revealUntil;
        public int LastCount { get; private set; }
        public float CountOpacity => Mathf.Clamp01((lastPick + .60f - Time.time) / .28f);
        public bool RevealingLucky => Time.time < revealUntil;

        public void Initialize(Camera camera, AudioClip pluck)
        {
            eyes = camera;
            voices = new AudioSource[3];
            for (int i = 0; i < voices.Length; i++)
            {
                var emitter = new GameObject("Clover rustle");
                emitter.transform.SetParent(transform, false);
                var source = emitter.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.clip = pluck;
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
                // Pull from the root before releasing it. Neighbours trail the first stem slightly.
                Vector3 toHand = Vector3.ProjectOnPlane(eyes.transform.position - plant.position, Vector3.up);
                var axis = Vector3.Cross(Vector3.up, toHand.normalized);
                if (axis.sqrMagnitude < .01f) axis = eyes.transform.right;
                bool special = plant == lucky;
                float start = lastPick + i * .014f;
                moving.Add(new Stem {
                    Visual = BorrowVisual(plant),
                    Root = plant.position, Scale = plant.lossyScale,
                    Rotation = plant.rotation,
                    Bent = Quaternion.AngleAxis(26, axis) * plant.rotation,
                    Start = start, Lucky = special
                });
                if (special) revealUntil = start + LuckySeconds;
            }

            var source = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            source.transform.position = picked[0].position + Vector3.up * .2f;
            source.pitch = Random.Range(.92f, 1.09f);
            source.volume = .52f + .04f * (picked.Count - 1);
            source.Play();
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

        void LateUpdate()
        {
            for (int i = moving.Count - 1; i >= 0; i--)
            {
                Stem stem = moving[i];
                float age = Mathf.Max(0, Time.time - stem.Start);
                if (age >= (stem.Lucky ? LuckySeconds : PluckSeconds))
                {
                    stem.Visual.gameObject.SetActive(false);
                    available.Push(stem.Visual.GetComponent<MeshFilter>());
                    moving.RemoveAt(i);
                    continue;
                }

                float tug = Mathf.SmoothStep(0, 1, age / TugSeconds);
                float travel = Mathf.InverseLerp(TugSeconds, PluckSeconds, age);
                float ease = Mathf.SmoothStep(0, 1, travel);
                var rotation = Quaternion.Slerp(stem.Rotation, stem.Bent, tug);
                // Turn the lucky crown face-on and hold it in view before the victory panel appears.
                Vector3 destination = eyes.ViewportToWorldPoint(stem.Lucky
                    ? new Vector3(.5f, .50f, .72f) : new Vector3(.68f, -.20f, .72f));
                var endRotation = stem.Lucky
                    ? Quaternion.LookRotation(eyes.transform.up, -eyes.transform.forward)
                    : Quaternion.AngleAxis(30f, eyes.transform.forward) * stem.Bent;
                rotation = Quaternion.Slerp(rotation, endRotation, ease);
                var scale = stem.Scale * Mathf.Lerp(1f, stem.Lucky ? .80f : .48f, ease);
                // The mesh origin is at the root. Centre the crown for the close-up.
                if (stem.Lucky) destination -= endRotation * Vector3.Scale(new Vector3(.025f, .23f, 0), scale);
                var root = Vector3.Lerp(stem.Root, destination, ease);
                root += Vector3.up * (.22f * Mathf.Sin(Mathf.PI * travel));
                stem.Visual.SetPositionAndRotation(root, rotation);
                stem.Visual.localScale = scale;
            }
        }
    }
}
