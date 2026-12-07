using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    // The same two meshes are shared by every stem. Each leaflet is folded along its midrib.
    public sealed class CloverField : MonoBehaviour
    {
        const int Columns = 30, Rows = 22;
        readonly List<Transform> plants = new();
        readonly List<Transform> neighbours = new();
        readonly Mesh[] meshes = new Mesh[2];
        public Transform Lucky { get; private set; }

        public void Sow(Material gray, Material green)
        {
            meshes[0] = PlantMesh(3);
            meshes[1] = PlantMesh(4);
            int luckyIndex = Random.Range(0, Columns * Rows);
            for (int i = 0; i < Columns * Rows; i++)
            {
                bool lucky = i == luckyIndex;
                var plant = new GameObject(lucky ? "Quadrifoglio" : "Clover");
                var t = plant.transform;
                t.SetParent(transform, false);
                t.localPosition = new Vector3((i % Columns - 14.5f) * .61f + Random.Range(-.12f,.12f), 0,
                    (i / Columns - 10.5f) * .61f + Random.Range(-.12f,.12f));
                t.localRotation = Quaternion.Euler(0, Random.Range(0f,360f), 0);
                t.localScale = Vector3.one * Random.Range(.78f, 1.16f);
                plant.AddComponent<MeshFilter>().sharedMesh = meshes[lucky ? 1 : 0];
                var renderer = plant.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = lucky ? green : gray;
                var hit = plant.AddComponent<SphereCollider>();
                hit.isTrigger = true;
                hit.center = Vector3.up * .20f;
                hit.radius = .205f;
                plants.Add(t);
                if (lucky) Lucky = t;
            }
        }

        public bool Contains(Transform t) => t != null && t.parent == transform && t.gameObject.activeSelf;

        public Transform NearestToGroundHit(Vector3 hit, Vector3 eye, float reach)
        {
            Transform nearest = null;
            float best = .53f * .53f;
            foreach (var plant in plants)
            {
                if (!plant.gameObject.activeSelf) continue;
                float distance = (plant.position - hit).sqrMagnitude;
                if (distance < best && (plant.position + Vector3.up * .2f - eye).sqrMagnitude <= reach * reach)
                {
                    nearest = plant;
                    best = distance;
                }
            }
            return nearest;
        }

        // The rake follows the row away from the aimed stem; the scythe cuts across it.
        static bool InStroke(FieldTool tool, Vector3 delta, Vector3 forward, float spread)
        {
            if (tool == FieldTool.Hand) return delta.sqrMagnitude < 1.05f;
            float depth = Vector3.Dot(delta, forward);
            float sideways = Mathf.Abs(delta.x * forward.z - delta.z * forward.x);
            if (tool == FieldTool.Rake) return depth >= -.18f && depth <= 1.9f + spread && sideways <= .48f + spread * .5f;
            return Mathf.Abs(depth) <= .7f + spread * .5f && sideways <= 1.55f + spread;
        }

        public bool Pick(Transform first, Vector3 eye, Vector3 forward, HarvestLedger ledger, List<Transform> picked, int rhythmBonus = 0)
        {
            int limit = ledger.HarvestLimit + rhythmBonus;
            float spread = ledger.ToolLevel * .13f + rhythmBonus * .12f;
            picked.Clear();
            if (!Contains(first)) return false;
            if (first != Lucky && !ledger.StoreStem()) return false;
            Take(first, picked);
            if (first == Lucky) return true;
            if (limit == 1 || ledger.Stems == ledger.Capacity) return false;
            float reach = ledger.HarvestReach;
            neighbours.Clear();
            foreach (var t in plants)
            {
                if (t.gameObject.activeSelf && InStroke(ledger.Equipped, t.position - first.position, forward, spread) &&
                    (t.position + Vector3.up * .2f - eye).sqrMagnitude <= reach * reach) neighbours.Add(t);
            }
            neighbours.Sort((a,b) => (a.position-first.position).sqrMagnitude.CompareTo((b.position-first.position).sqrMagnitude));
            int taken = 1;
            foreach (var t in neighbours)
            {
                if (taken >= limit || ledger.Stems == ledger.Capacity) break;
                Take(t, picked);
                if (t == Lucky) return true;
                ledger.StoreStem();
                taken++;
            }
            return false;
        }

        static void Take(Transform plant, List<Transform> picked)
        {
            picked.Add(plant);
            plant.gameObject.SetActive(false);
        }

        static Mesh PlantMesh(int leaves)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                int k = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                triangles.Add(k); triangles.Add(k+1); triangles.Add(k+2);
            }
            var crown = new Vector3(.025f,.23f,0);
            for (int j = 0; j < 5; j++)
            {
                Vector3 a = Quaternion.Euler(0,j * 72,0) * Vector3.forward * .012f;
                Vector3 b = Quaternion.Euler(0,(j+1) * 72,0) * Vector3.forward * .012f;
                Face(a, crown + a, b); Face(b, crown + a, crown + b);
            }
            Vector3[] outline = { new(0,0,0), new(-.075f,.012f,.082f), new(-.093f,.023f,.145f),
                new(-.056f,.032f,.193f), new(-.025f,.028f,.198f), new(0,.020f,.172f),
                new(.025f,.028f,.198f), new(.056f,.032f,.193f), new(.093f,.023f,.145f), new(.075f,.012f,.082f) };
            for (int l = 0; l < leaves; l++)
            {
                var turn = Quaternion.Euler(0,l*360f/leaves,0);
                Vector3 vein = crown + turn * new Vector3(0,.043f,.099f);
                for (int j=0;j<outline.Length;j++)
                {
                    var a = crown + turn * outline[j]; var b = crown + turn * outline[(j+1)%outline.Length];
                    Face(vein,a,b); Face(vein,b,a);
                }
            }
            var mesh = new Mesh { name = $"{leaves}-leaf clover" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
        void OnDestroy() { foreach (var mesh in meshes) if (mesh) Destroy(mesh); }
    }
}
