using UnityEngine.Rendering.Universal;
namespace BrawlArcano.Art {
    /// <summary>Apply the permanent pigment finish once, on the final camera
    /// of a URP stack. This includes the viewmodel but never the overlay HUD.</summary>
    public sealed class FinalPigmentFeature:FullScreenPassRendererFeature {
        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData renderingData){
            if(!renderingData.cameraData.resolveFinalTarget)return;
            base.AddRenderPasses(renderer,ref renderingData);
        }
    }
}
