using UnityEngine;

namespace ApexHorizon.Rendering
{
    /// <summary>
    /// Selective planar reflection probe for wet roads and dealership forecourts.
    /// Renders a mirrored half-res RenderTexture into global _PlanarReflectionTex
    /// from LateUpdate (outside SRP camera rendering so it never triggers recursive SRP errors).
    /// Automatically disabled on Low/Medium quality presets for Windows PC scalability.
    /// </summary>
    [ExecuteAlways]
    public class ApexPlanarReflection : MonoBehaviour
    {
        public float PlaneHeight = 0.04f;
        public int TextureResolution = 512;
        public bool EnabledForQuality = true;
        public LayerMask ReflectLayers = ~0;

        private Camera _reflCam;
        private RenderTexture _reflRT;
        private float _lastEditRenderTime;

        private static readonly int PlanarTexId = Shader.PropertyToID("_PlanarReflectionTex");
        private static readonly int PlanarEnabledId = Shader.PropertyToID("_ApexPlanarReflectionEnabled");

        private void OnDisable()
        {
            Shader.SetGlobalFloat(PlanarEnabledId, 0f);
            Cleanup();
        }

        private void LateUpdate()
        {
            Camera srcCam = Camera.main;
            if (!EnabledForQuality || srcCam == null || srcCam == _reflCam)
            {
                Shader.SetGlobalFloat(PlanarEnabledId, 0f);
                return;
            }

            // Throttle reflection updates in Edit Mode to keep Scene View responsive
            if (!Application.isPlaying)
            {
                if (Time.realtimeSinceStartup - _lastEditRenderTime < 0.25f)
                    return;
                _lastEditRenderTime = Time.realtimeSinceStartup;
            }

            EnsureResources();
            if (_reflCam == null || _reflRT == null) return;

            // Mirror camera across horizontal plane y = PlaneHeight
            Vector3 pos = srcCam.transform.position;
            pos.y = 2f * PlaneHeight - pos.y;
            Vector3 fwd = srcCam.transform.forward;
            fwd.y = -fwd.y;
            Vector3 up = srcCam.transform.up;
            up.y = -up.y;

            _reflCam.CopyFrom(srcCam);
            _reflCam.cameraType = CameraType.Reflection;
            _reflCam.cullingMask = ReflectLayers;
            _reflCam.targetTexture = _reflRT;
            _reflCam.transform.position = pos;
            _reflCam.transform.rotation = Quaternion.LookRotation(fwd, up);
            _reflCam.farClipPlane = Mathf.Min(srcCam.farClipPlane, 350f);

            bool prevInvert = GL.invertCulling;
            GL.invertCulling = true;
            try
            {
                _reflCam.Render();
            }
            finally
            {
                GL.invertCulling = prevInvert;
            }

            Shader.SetGlobalTexture(PlanarTexId, _reflRT);
            Shader.SetGlobalFloat(PlanarEnabledId, 1f);
        }

        private void EnsureResources()
        {
            if (_reflRT == null || _reflRT.width != TextureResolution)
            {
                if (_reflRT != null) _reflRT.Release();
                _reflRT = new RenderTexture(TextureResolution, TextureResolution, 16, RenderTextureFormat.ARGBHalf)
                {
                    name = "ApexPlanarReflectionRT",
                    hideFlags = HideFlags.DontSave
                };
            }

            if (_reflCam == null)
            {
                var go = new GameObject("ApexPlanarReflectionCamera") { hideFlags = HideFlags.HideAndDontSave };
                _reflCam = go.AddComponent<Camera>();
                _reflCam.enabled = false;
            }
        }

        private void Cleanup()
        {
            if (_reflRT != null)
            {
                _reflRT.Release();
                if (Application.isPlaying) Destroy(_reflRT); else DestroyImmediate(_reflRT);
                _reflRT = null;
            }
            if (_reflCam != null)
            {
                if (Application.isPlaying) Destroy(_reflCam.gameObject); else DestroyImmediate(_reflCam.gameObject);
                _reflCam = null;
            }
        }
    }
}
