using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace ApexHorizon.Rendering
{
    /// <summary>
    /// URP 17.7 RenderGraph-native ScriptableRendererFeature implementing:
    /// - Volumetric Height + Distance Fog with Henyey-Greenstein sun forward-scattering
    /// - Subtle depth-occluded Crepuscular God Rays around RenderSettings.sun
    /// </summary>
    public class ApexAtmosphereRendererFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            public bool Enabled = true;
            [Range(0f, 0.02f)] public float FogDensity = 0.00040f;
            [Range(0.01f, 0.25f)] public float FogHeightFalloff = 0.045f;
            public Color FogColor = new Color(0.62f, 0.74f, 0.88f, 1f);
            public Color SunScatterColor = new Color(1.0f, 0.82f, 0.56f, 1f);
            [Range(0f, 0.65f)] public float GodRayIntensity = 0.22f;
        }

        public Settings settings = new Settings();
        private Material _mat;
        private ApexAtmospherePass _pass;

        public override void Create()
        {
            Shader sh = Shader.Find("Hidden/ApexHorizon/AtmosphereVolumetricFogAndGodRays");
            if (sh != null)
                _mat = CoreUtils.CreateEngineMaterial(sh);
            _pass = new ApexAtmospherePass(settings)
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!settings.Enabled || _mat == null) return;
            if (renderingData.cameraData.cameraType == CameraType.Reflection || renderingData.cameraData.cameraType == CameraType.Preview)
                return;

            _pass.Setup(_mat, renderingData.cameraData.camera);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_mat);
        }

        private class ApexAtmospherePass : ScriptableRenderPass
        {
            private readonly Settings _settings;
            private Material _mat;
            private Camera _cam;

            private static readonly int FogDensityId = Shader.PropertyToID("_ApexFogDensity");
            private static readonly int FogFalloffId = Shader.PropertyToID("_ApexFogHeightFalloff");
            private static readonly int FogColorId = Shader.PropertyToID("_ApexFogColor");
            private static readonly int SunScatterId = Shader.PropertyToID("_ApexSunScatterColor");
            private static readonly int GodRayId = Shader.PropertyToID("_ApexGodRayIntensity");
            private static readonly int SunScreenPosId = Shader.PropertyToID("_ApexSunScreenPos");

            public ApexAtmospherePass(Settings s) => _settings = s;

            public void Setup(Material mat, Camera cam)
            {
                _mat = mat;
                _cam = cam;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (_mat == null || _cam == null) return;

                var resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer) return;

                // Update atmosphere parameters (also allows DynamicWeatherAndTimeSystem to override via global properties)
                _mat.SetFloat(FogDensityId, _settings.FogDensity);
                _mat.SetFloat(FogFalloffId, _settings.FogHeightFalloff);
                _mat.SetColor(FogColorId, _settings.FogColor);
                _mat.SetColor(SunScatterId, _settings.SunScatterColor);
                _mat.SetFloat(GodRayId, _settings.GodRayIntensity);

                Vector4 sunScreen = Vector4.zero;
                if (RenderSettings.sun != null)
                {
                    Vector3 sunDir = -RenderSettings.sun.transform.forward;
                    Vector3 vp = _cam.WorldToViewportPoint(_cam.transform.position + sunDir * 500f);
                    float facing = Mathf.Clamp01(Vector3.Dot(_cam.transform.forward, sunDir));
                    float elev = Mathf.Clamp01(sunDir.y * 4f + 0.1f);
                    sunScreen = new Vector4(vp.x, vp.y, vp.z > 0f ? facing * elev : 0f, 0f);
                }
                _mat.SetVector(SunScreenPosId, sunScreen);

                var src = resourceData.activeColorTexture;
                var desc = renderGraph.GetTextureDesc(src);
                desc.name = "_ApexAtmosphereTemp";
                desc.clearBuffer = false;
                var dst = renderGraph.CreateTexture(desc);

                var blitParams = new RenderGraphUtils.BlitMaterialParameters(src, dst, _mat, 0);
                renderGraph.AddBlitPass(blitParams, passName: "ApexVolumetricFogAndGodRays");
                resourceData.cameraColor = dst;
            }
        }
    }
}
