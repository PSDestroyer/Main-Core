using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Quadrifoglio
{
    internal sealed class PostalFootprints
    {
        const int VisibleSteps = 16;
        const float Spacing = .67f;
        readonly Transform[] soles;
        readonly NavMeshPath path = new();
        readonly Vector3[] corners = new Vector3[256];
        readonly NavMeshQueryFilter filter;
        readonly NavMeshDataInstance routes;
        readonly Material dust;
        Vector3 lastStart;
        bool placed;

        internal PostalFootprints(Transform tracks)
        {
            var data = Resources.Load<NavMeshData>("AdaFootpaths");
            routes = NavMesh.AddNavMeshData(data);
            filter = new NavMeshQueryFilter { agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID, areaMask = NavMesh.AllAreas };
            filter.SetAreaCost(0, 1.8f); // Prefer the painted lanes to cutting across a meadow.
            var prints = tracks.GetComponentsInChildren<MeshRenderer>(true);
            soles = prints.Take(VisibleSteps).Select(r => r.transform).ToArray();
            dust = new Material(prints[0].sharedMaterial) { name = "Ada's sunlit bootprints" };
            dust.color = new Color(1f, .84f, .56f);
            dust.EnableKeyword("_EMISSION");
            dust.SetColor("_EmissionColor",new Color(.33f,.22f,.085f));
            foreach (var r in prints) r.gameObject.SetActive(false);
            foreach (var sole in soles)
            {
                sole.parent.gameObject.SetActive(true);
                sole.GetComponent<Renderer>().sharedMaterial = dust;
                sole.localScale *= 1.24f;
            }
        }

        internal void Hide() => placed = false;

        internal void Dispose()
        {
            if (routes.valid) routes.Remove();
            Object.Destroy(dust);
        }

        internal void ShowFrom(Vector3 start, Vector3 destination)
        {
            if (placed && (start-lastStart).sqrMagnitude < .42f*.42f) return;
            lastStart = start;
            placed = true;
            int used = 0;
            if (NavMesh.SamplePosition(destination,out var end,3f,filter) &&
                NavMesh.SamplePosition(start,out var from,4f,filter) &&
                NavMesh.CalculatePath(from.position,end.position,filter,path))
            {
                int count = path.GetCornersNonAlloc(corners);
                float remaining = 0;
                for (int n=1; n<count; n++) remaining += Vector3.Distance(corners[n-1],corners[n]);
                // Measure from the desk so a footprint stays planted as the player walks past it.
                int index = Mathf.FloorToInt((remaining-.48f)/Spacing);
                float distance = remaining-index*Spacing;
                for (int n=1; n<count && used<soles.Length; n++)
                {
                    var leg = corners[n]-corners[n-1];
                    float length = leg.magnitude;
                    if (length < .001f) continue;
                    var direction = leg/length;
                    while (distance <= length && index>0 && used<soles.Length)
                    {
                        float side = (index & 1)==0 ? 1f : -1f;
                        var point = corners[n-1]+direction*distance+
                            Vector3.Cross(Vector3.up,direction)*(.105f*side);
                        var normal = Vector3.up;
                        if (Physics.Raycast(point+Vector3.up*.4f,Vector3.down,out var ground,.95f,
                                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                        {
                            point.y = ground.point.y;
                            normal = ground.normal;
                        }
                        var boot = soles[used++];
                        var forward = Vector3.ProjectOnPlane(direction,normal);
                        boot.SetPositionAndRotation(point+normal*.043f,Quaternion.LookRotation(forward,normal)*Quaternion.Euler(0,side*7,0));
                        boot.gameObject.SetActive(true);
                        distance += Spacing;
                        index--;
                    }
                    distance -= length;
                }
            }
            for (int i=used; i<soles.Length; i++) soles[i].gameObject.SetActive(false);
        }
    }
}
