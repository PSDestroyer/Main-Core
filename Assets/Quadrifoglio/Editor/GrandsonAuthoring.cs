using UnityEditor;
using UnityEngine;

namespace Quadrifoglio.Editor
{
    internal static class GrandsonAuthoring
    {
        internal const string Folder = "Assets/Quadrifoglio/Characters/";
        internal static void Place(FieldSession session)
        {
            var player = session.GetComponentInChildren<CharacterController>(true).transform;
            if (!player.GetComponentInChildren<GrandsonBody>(true))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Returning Grandson.prefab");
                var avatar = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player);
                avatar.transform.localPosition = Vector3.back * .26f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(avatar.transform);
            }
            var jacket = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Indigo sleeves.mat");
            var suede = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Ochre gloves.mat");
            foreach (var group in session.GetComponentsInChildren<Transform>(true))
            {
                if (group.name is not ("Picking glove" or "Specimen in hand" or "Left work glove" or
                    "Throttle work glove" or "Hand placing the keepsake" or "Work sleeve")) continue;
                foreach (var part in group.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (part.sharedMaterial.name == "Gouache / Serge") part.sharedMaterial = jacket;
                    else if (part.sharedMaterial.name == "Gouache / Ochre") part.sharedMaterial = suede;
                }
            }
        }
    }
}
