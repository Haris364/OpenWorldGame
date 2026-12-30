using UnityEngine;

namespace ApexHorizon.Vehicles
{
    /// <summary>
    /// Drives the functional 3D cockpit interior:
    /// - Rotating 3D steering wheel linked to steering input
    /// - Analog 3D Speedometer & Tachometer (RPM) needles
    /// - Live 3D digital instrument cluster (km/h, Gear, Fuel %)
    /// - Dynamic dashboard illumination (headlights / night)
    /// - Real-time Rear-View + Left/Right Side Mirror RenderTexture cameras (active only in Cockpit view)
    /// </summary>
    public class ApexCockpitController : MonoBehaviour
    {
        public ApexVehicleController Vehicle;
        public Transform SteeringWheelPivot;
        public Transform RpmNeedlePivot;
        public Transform SpeedNeedlePivot;
        public TextMesh SpeedDigitalText;
        public TextMesh GearDigitalText;
        public TextMesh FuelDigitalText;
        public Material DashGlowMaterial;

        public Camera RearMirrorCamera;
        public Camera LeftMirrorCamera;
        public Camera RightMirrorCamera;
        public RenderTexture RearMirrorRT;
        public RenderTexture LeftMirrorRT;
        public RenderTexture RightMirrorRT;

        private float _smoothSteer;
        private float _smoothRpm;
        private float _smoothSpeed;
        private float _textUpdateTimer;
        private bool _cockpitActive;

        public void SetCockpitActive(bool active)
        {
            _cockpitActive = active;
            gameObject.SetActive(active);
            if (RearMirrorCamera != null) RearMirrorCamera.enabled = active;
            if (LeftMirrorCamera != null) LeftMirrorCamera.enabled = active;
            if (RightMirrorCamera != null) RightMirrorCamera.enabled = active;
        }

        private void LateUpdate()
        {
            if (!_cockpitActive || Vehicle == null) return;

            float dt = Time.deltaTime;
            _smoothSteer = Mathf.Lerp(_smoothSteer, Vehicle.CurrentSteerNormalized, dt * 14f);
            _smoothRpm = Mathf.Lerp(_smoothRpm, Vehicle.EngineRpm, dt * 10f);
            _smoothSpeed = Mathf.Lerp(_smoothSpeed, Vehicle.SpeedKmh, dt * 10f);

            // Rotate 3-spoke steering wheel around its local forward/Z axis
            if (SteeringWheelPivot != null)
            {
                SteeringWheelPivot.localRotation = Quaternion.Euler(0f, 0f, -_smoothSteer * 165f);
            }

            // Analog RPM needle (800..7800 RPM -> +125 deg to -125 deg)
            if (RpmNeedlePivot != null)
            {
                float rpmNorm = Mathf.Clamp01((_smoothRpm - 800f) / 7000f);
                float angle = Mathf.Lerp(125f, -125f, rpmNorm);
                RpmNeedlePivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            // Analog Speed needle (0..280 km/h -> +125 deg to -125 deg)
            if (SpeedNeedlePivot != null)
            {
                float spdNorm = Mathf.Clamp01(_smoothSpeed / 280f);
                float angle = Mathf.Lerp(125f, -125f, spdNorm);
                SpeedNeedlePivot.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            // Live 3D digital cluster readout (throttled to ~15Hz for zero GC)
            _textUpdateTimer += dt;
            if (_textUpdateTimer >= 0.065f)
            {
                _textUpdateTimer = 0f;
                if (SpeedDigitalText != null)
                    SpeedDigitalText.text = $"{Mathf.RoundToInt(_smoothSpeed):000}";

                if (GearDigitalText != null)
                    GearDigitalText.text = Vehicle.CurrentGear == -1 ? "R"
                        : (Vehicle.CurrentGear == 0 ? "N" : $"G{Vehicle.CurrentGear}");

                if (FuelDigitalText != null)
                    FuelDigitalText.text = $"F {Mathf.RoundToInt(Vehicle.FuelNormalized * 100f)}%";
            }

            // Dashboard illumination responds to headlights
            if (DashGlowMaterial != null && DashGlowMaterial.HasProperty("_EmissionColor"))
            {
                float glow = Vehicle.HeadlightsOn ? 1.85f : 0.75f;
                DashGlowMaterial.SetColor("_EmissionColor", new Color(0.18f, 0.72f, 1.0f) * glow);
            }
        }

        private void OnDestroy()
        {
            if (RearMirrorRT != null) { RearMirrorRT.Release(); Destroy(RearMirrorRT); }
            if (LeftMirrorRT != null) { LeftMirrorRT.Release(); Destroy(LeftMirrorRT); }
            if (RightMirrorRT != null) { RightMirrorRT.Release(); Destroy(RightMirrorRT); }
        }
    }
}
