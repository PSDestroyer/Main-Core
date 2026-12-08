using UnityEngine;
using UnityEngine.Rendering;

namespace Quadrifoglio
{
    [ExecuteAlways]
    public sealed class PastureCover : MonoBehaviour
    {
        [SerializeField] PasturePlanting planting;
        public const float DrawDistance=85f;
        const int Batch=511;
        readonly Plane[] planes=new Plane[6];
        Matrix4x4[][] batches;
        int[] counts;

#if UNITY_EDITOR
        public void Bind(PasturePlanting value){planting=value;batches=null;}
#endif
        void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Draw;
        void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Draw;

        void Draw(ScriptableRenderContext context,Camera camera)
        {
            if(!planting || planting.cells==null || camera.cameraType==CameraType.Preview ||
                (camera.cullingMask & (1<<gameObject.layer))==0)return;
            if(batches==null){
                int n=planting.varieties.Length;
                counts=new int[n];batches=new Matrix4x4[n][];
                for(int i=0;i<n;i++)batches[i]=new Matrix4x4[Batch];
            }
            var at=camera.transform.position;
            var draw=new RenderParams(planting.paint){camera=camera,layer=gameObject.layer,
                shadowCastingMode=ShadowCastingMode.Off,receiveShadows=true};
            GeometryUtility.CalculateFrustumPlanes(camera,planes);
            foreach(var cell in planting.cells){
                if(cell.bounds.SqrDistance(at)>DrawDistance*DrawDistance || !GeometryUtility.TestPlanesAABB(planes,cell.bounds))continue;
                var poses=cell.Poses();
                for(int i=0;i<poses.Length;i++){
                    var p=cell.plants[i];
                    if((p.position-at).sqrMagnitude>DrawDistance*DrawDistance)continue;
                    int k=p.variety;
                    batches[k][counts[k]++]=poses[i];
                    if(counts[k]==Batch)Submit(k,draw);
                }
            }
            for(int k=0;k<counts.Length;k++)if(counts[k]>0)Submit(k,draw);
        }

        void Submit(int k,RenderParams draw)
        {
            Graphics.RenderMeshInstanced(draw,planting.varieties[k],0,batches[k],counts[k]);
            counts[k]=0;
        }
    }
}
