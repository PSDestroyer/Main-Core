using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio.Editor
{
    // The distant field is painted into its coverage map. Draw the standing stems near the Scene camera.
    [InitializeOnLoad]
    internal static class MeadowSceneView
    {
        static CloverField field;
        static MeadowSceneView()=>RenderPipelineManager.beginCameraRendering+=Draw;
        static void Draw(ScriptableRenderContext context,Camera camera)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || camera.cameraType!=CameraType.SceneView)return;
            if(!field || !field.gameObject.activeInHierarchy)
                field=Object.FindFirstObjectByType<CloverField>();
            if(!field || field.Meadows?.Parcels==null)return;
            var focus=camera.transform.position;
            var ray=new Ray(focus,camera.transform.forward);
            // At meadow height, a shallow viewing angle can intersect the ground far beyond the visible crop.
            if(new Plane(Vector3.up,0).Raycast(ray,out float distance))
                focus=ray.GetPoint(Mathf.Min(distance,Mathf.Abs(focus.y)*2f));
            field.Meadows.DrawSceneView(focus,camera);
        }
    }
}
