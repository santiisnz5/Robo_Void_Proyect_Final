using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace RobotSurvivor.Prototype
{
    // Own a runtime copy; do not modify the project's URP asset while playing.
    public sealed class PerformanceOptions
    {
        private readonly RenderPipelineAsset originalGraphics, originalQuality;
        private readonly UniversalRenderPipelineAsset runtime;
        private readonly Light[] lights;
        private readonly LightShadows[] oldShadows;
        private readonly int oldVsync, oldFrameRate;
        public bool Lightweight { get; private set; }
        public PerformanceOptions()
        {
            originalGraphics = GraphicsSettings.defaultRenderPipeline; originalQuality = QualitySettings.renderPipeline;
            var source = (originalQuality != null ? originalQuality : originalGraphics) as UniversalRenderPipelineAsset;
            if (source != null) { runtime = Object.Instantiate(source); GraphicsSettings.defaultRenderPipeline = runtime; QualitySettings.renderPipeline = runtime; }
            lights = Object.FindObjectsByType<Light>(); oldShadows = new LightShadows[lights.Length];
            for (int i = 0; i < lights.Length; i++) oldShadows[i] = lights[i].shadows;
            oldVsync = QualitySettings.vSyncCount; oldFrameRate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0; SetFrameBudget(false); SetLightweight(false);
        }
        public void SetFrameBudget(bool playing) => Application.targetFrameRate = playing ? 60 : 30;
        public void SetLightweight(bool enabled)
        {
            Lightweight = enabled;
            if (runtime != null) { runtime.renderScale = enabled ? .7f : .9f; runtime.shadowDistance = enabled ? 0 : 25; }
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].shadows = enabled ? LightShadows.None : LightShadows.Hard;
        }
        public void Dispose()
        {
            GraphicsSettings.defaultRenderPipeline = originalGraphics; QualitySettings.renderPipeline = originalQuality;
            QualitySettings.vSyncCount = oldVsync; Application.targetFrameRate = oldFrameRate;
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].shadows = oldShadows[i];
            if (runtime != null) Object.Destroy(runtime);
        }
    }
}
