using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Quadrifoglio
{
    // A thin second impression at overlapping silhouettes, printed over the game camera only.
    internal sealed class PostcardImpression : ScriptableRenderPass
    {
        readonly Camera camera;
        readonly UniversalAdditionalCameraData cameraData;
        readonly Material ink;
        sealed class Sheet { public Material ink; }

        public PostcardImpression(Camera camera,Material ink)
        {
            this.camera=camera;this.ink=ink;
            cameraData=camera.GetUniversalAdditionalCameraData();
            renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing;
            ConfigureInput(ScriptableRenderPassInput.Depth);
            RenderPipelineManager.beginCameraRendering+=Queue;
        }
        void Queue(ScriptableRenderContext context,Camera drawing)
        {
            if(drawing==camera)cameraData.scriptableRenderer.EnqueuePass(this);
        }
        public void Dispose()=>RenderPipelineManager.beginCameraRendering-=Queue;

        public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
        {
            var resources=frame.Get<UniversalResourceData>();
            if(!resources.cameraDepthTexture.IsValid())return;
            using var paint=graph.AddRasterRenderPass<Sheet>("Postcard key impression",out var sheet);
            sheet.ink=ink;
            paint.UseTexture(resources.cameraDepthTexture);
            paint.SetRenderAttachment(resources.activeColorTexture,0,AccessFlags.ReadWrite);
            paint.SetRenderFunc(static (Sheet s,RasterGraphContext ctx)=>
                ctx.cmd.DrawProcedural(Matrix4x4.identity,s.ink,0,MeshTopology.Triangles,3));
        }
    }
}
