using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Quadrifoglio.Editor
{
    internal static class PostalTrailBake
    {
        const string Path = "Assets/Quadrifoglio/Resources/AdaFootpaths.asset";

        [MenuItem("Tools/Quadrifoglio/Bake postal footpaths")]
        internal static void Bake()
        {
            var yard = Object.FindFirstObjectByType<Farmyard>();
            if (Application.isPlaying || !yard || !yard.Ground)
                throw new System.InvalidOperationException("Open the farm in Edit Mode to bake Ada's walking routes.");
            var bounds = yard.Ground.GetComponent<Collider>().bounds;
            bounds.Expand(new Vector3(0, 36, 0));
            var sources = new List<NavMeshBuildSource>();
            UnityEngine.AI.NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0,
                new List<NavMeshBuildMarkup>(), sources);
            sources.RemoveAll(s => s.component is CharacterController ||
                s.component is Collider c && (c.isTrigger || c.name == "Gate hinge"));
            foreach (var road in yard.LandscapeRoutes())
                for (int i = 1; i < road.line.Length; i++)
                {
                    var leg = road.line[i] - road.line[i-1];
                    if (leg.sqrMagnitude < .001f) continue;
                    sources.Add(new NavMeshBuildSource {
                        shape = NavMeshBuildSourceShape.ModifierBox, area = 3,
                        transform = Matrix4x4.TRS((road.line[i] + road.line[i-1]) * .5f,
                            Quaternion.LookRotation(leg), Vector3.one),
                        size = new Vector3(road.width * 2, 1.5f, leg.magnitude + .2f)
                    });
                }
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = .29f;
            settings.agentHeight = 1.65f;
            settings.agentClimb = .24f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .16f;
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(Path);
            if (!data) data = new NavMeshData(settings.agentTypeID);
            if (!UnityEngine.AI.NavMeshBuilder.UpdateNavMeshData(data,settings,sources,bounds))
                throw new System.InvalidOperationException("Could not bake Ada's footpaths.");
            if (!AssetDatabase.Contains(data)) AssetDatabase.CreateAsset(data,Path);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
        }
    }
}
