// Upgraded from Infinity Horizon Racing CameraController (MIT License, Copyright 2026 v10042998-ops)
using UnityEngine;
using UnityEngine.InputSystem;
using ApexHorizon.Core;
using ApexHorizon.Player;

namespace ApexHorizon.Vehicles
{
    /// <summary>
    /// Unified camera system supporting:
    /// - On-Foot Third-Person & First-Person character cameras (delegated to ApexPlayerController)
    /// - 5 Driving Camera Views: Chase, CloseChase, Hood, Cockpit (3D interior + live mirrors), Cinematic Orbit
    /// </summary>
    public class ApexCameraController : MonoBehaviour
    {
        public ApexPlayerController PlayerCharacter;
        public ApexVehicleController TargetVehicle;
        public CameraViewMode ViewMode = CameraViewMode.Chase;

        [Header("Chase Camera")]
        public float ChaseDistance = 6.6f;
        public float ChaseHeight = 2.35f;
        public float CloseChaseDistance = 4.6f;
        public float CloseChaseHeight = 1.68f;
        public float PositionStiffness = 9f;
        public float RotationStiffness = 8.5f;
        public float BaseFov = 62f;
        public float MaxSpeedFov = 80f;

        private Camera _cam;
        private float _orbitAngle = 25f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        public void SetPlayerCharacter(ApexPlayerController player)
        {
            PlayerCharacter = player;
        }

        public void SetTarget(ApexVehicleController vehicle)
        {
            DisableCockpitOn(TargetVehicle);
            TargetVehicle = vehicle;
            SyncMirrorState();
        }

        public void CycleViewMode()
        {
            if (PlayerCharacter != null && PlayerCharacter.IsOnFoot)
            {
                PlayerCharacter.SetFirstPersonMode(!PlayerCharacter.FirstPersonMode);
                return;
            }

            ViewMode = (CameraViewMode)(((int)ViewMode + 1) % 5);
            SyncMirrorState();
            ApexEvents.RaiseNotification($"Camera: {ViewMode}");
        }

        public void SetViewMode(CameraViewMode mode)
        {
            ViewMode = mode;
            SyncMirrorState();
        }

        private void DisableCockpitOn(ApexVehicleController v)
        {
            if (v == null) return;
            if (v.CockpitController != null) v.CockpitController.SetCockpitActive(false);
            else
            {
                if (v.RearViewMirrorCamera != null) v.RearViewMirrorCamera.enabled = false;
                if (v.LeftMirrorCamera != null) v.LeftMirrorCamera.enabled = false;
                if (v.RightMirrorCamera != null) v.RightMirrorCamera.enabled = false;
                if (v.CockpitInteriorRoot != null) v.CockpitInteriorRoot.SetActive(false);
            }
        }

        private void SyncMirrorState()
        {
            bool driving = PlayerCharacter == null || !PlayerCharacter.IsOnFoot;
            bool cockpit = driving && ViewMode == CameraViewMode.Cockpit;
            if (TargetVehicle == null) return;

            if (TargetVehicle.CockpitController != null)
            {
                TargetVehicle.CockpitController.SetCockpitActive(cockpit);
            }
            else
            {
                if (TargetVehicle.RearViewMirrorCamera != null) TargetVehicle.RearViewMirrorCamera.enabled = cockpit;
                if (TargetVehicle.LeftMirrorCamera != null) TargetVehicle.LeftMirrorCamera.enabled = cockpit;
                if (TargetVehicle.RightMirrorCamera != null) TargetVehicle.RightMirrorCamera.enabled = cockpit;
                if (TargetVehicle.CockpitInteriorRoot != null) TargetVehicle.CockpitInteriorRoot.SetActive(cockpit);
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
                CycleViewMode();
        }

        private void LateUpdate()
        {
            // On-Foot Mode: delegate smoothly to ApexPlayerController (3rd-person or 1st-person)
            if (PlayerCharacter != null && PlayerCharacter.IsOnFoot)
            {
                if (TargetVehicle != null && TargetVehicle.CockpitInteriorRoot != null && TargetVehicle.CockpitInteriorRoot.activeSelf)
                    DisableCockpitOn(TargetVehicle);

                PlayerCharacter.UpdateCharacterCamera(_cam);
                return;
            }

            if (TargetVehicle == null) return;
            Transform target = TargetVehicle.transform;
            float dt = Time.deltaTime;

            switch (ViewMode)
            {
                case CameraViewMode.Chase:
                    UpdateChaseCamera(target, ChaseDistance, ChaseHeight, 5.0f, 1.10f, dt);
                    break;

                case CameraViewMode.CloseChase:
                    UpdateChaseCamera(target, CloseChaseDistance, CloseChaseHeight, 6.2f, 0.95f, dt);
                    break;

                case CameraViewMode.Hood:
                    if (TargetVehicle.HoodCameraAnchor != null)
                    {
                        transform.position = TargetVehicle.HoodCameraAnchor.position;
                        transform.rotation = TargetVehicle.HoodCameraAnchor.rotation;
                    }
                    break;

                case CameraViewMode.Cockpit:
                    if (TargetVehicle.CockpitCameraAnchor != null)
                    {
                        transform.position = TargetVehicle.CockpitCameraAnchor.position;
                        transform.rotation = TargetVehicle.CockpitCameraAnchor.rotation;
                    }
                    break;

                case CameraViewMode.Orbit:
                    _orbitAngle += dt * 22f;
                    float rad = _orbitAngle * Mathf.Deg2Rad;
                    Vector3 orbitPos = target.position + new Vector3(Mathf.Sin(rad) * 5.8f, 2.0f, Mathf.Cos(rad) * 5.8f);
                    transform.position = orbitPos;
                    transform.LookAt(target.position + Vector3.up * 0.85f);
                    break;
            }

            if (_cam != null)
            {
                float speedNorm = Mathf.Clamp01(TargetVehicle.SpeedKmh / 260f);
                float targetFov = ViewMode == CameraViewMode.Cockpit
                    ? 68f
                    : Mathf.Lerp(BaseFov, MaxSpeedFov, speedNorm);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 6f);
            }
        }

        private void UpdateChaseCamera(Transform target, float dist, float height, float lookAhead, float lookHeight, float dt)
        {
            Vector3 desiredPos = target.position - target.forward * dist + Vector3.up * height;
            transform.position = Vector3.Lerp(transform.position, desiredPos, dt * PositionStiffness);
            Vector3 lookTarget = target.position + target.forward * lookAhead + Vector3.up * lookHeight;
            Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, dt * RotationStiffness);
        }
    }
}
