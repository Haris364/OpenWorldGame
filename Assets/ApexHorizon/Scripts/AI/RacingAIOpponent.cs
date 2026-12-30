// Upgraded from Infinity Horizon Racing AIOpponent (MIT License, Copyright 2026 v10042998-ops)
// Drives the unified ApexVehicleController physics rig rather than overriding Rigidbody velocity.
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.World;

namespace ApexHorizon.AI
{
    public class RacingAIOpponent : MonoBehaviour, IVehicleInputProvider
    {
        public bool DrivingEnabled { get; set; } = true;
        public int CurrentWaypointIndex { get; private set; } = 1;
        public int CurrentLap { get; private set; } = 1;

        private ApexVehicleController _vehicle;
        private RoadRoute _route;
        private DifficultyLevel _difficulty = DifficultyLevel.Normal;
        private float _laneOffset;
        private float _stuckTimer;

        public void Initialize(ApexVehicleController vehicle, RoadRoute route, DifficultyLevel difficulty, float laneOffset)
        {
            _vehicle = vehicle;
            _route = route;
            _difficulty = difficulty;
            _laneOffset = laneOffset;
            _vehicle.SetInputProvider(this);
        }

        public VehicleControlInput GetVehicleInput()
        {
            var input = new VehicleControlInput();
            if (!DrivingEnabled || _route == null || _route.waypoints.Count == 0 || _vehicle == null)
                return input;

            Vector3 wp = _route.waypoints[CurrentWaypointIndex % _route.waypoints.Count];
            Vector3 nextWp = _route.waypoints[(CurrentWaypointIndex + 1) % _route.waypoints.Count];
            Vector3 segDir = (nextWp - wp).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, segDir);
            Vector3 targetPos = wp + right * _laneOffset;

            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist < 18f)
            {
                CurrentWaypointIndex++;
                if (CurrentWaypointIndex >= _route.waypoints.Count)
                {
                    if (_route.isLoop)
                    {
                        CurrentWaypointIndex = 0;
                        CurrentLap++;
                    }
                    else
                    {
                        CurrentWaypointIndex = _route.waypoints.Count - 1;
                    }
                }
            }

            Vector3 localDir = transform.InverseTransformDirection(toTarget.normalized);
            float steer = Mathf.Clamp(localDir.x * 2.1f, -1f, 1f);

            // Corner speed prediction
            float cornerAngle = Vector3.Angle(transform.forward, (nextWp - wp).normalized);
            float diffSpeedScale = _difficulty switch
            {
                DifficultyLevel.Easy => 0.72f,
                DifficultyLevel.Normal => 0.85f,
                DifficultyLevel.Hard => 0.96f,
                _ => 1.05f
            };

            float targetKmh = Mathf.Lerp(210f, 75f, Mathf.Clamp01(cornerAngle / 90f)) * diffSpeedScale;

            // Obstacle avoidance raycast
            if (Physics.Raycast(transform.position + Vector3.up * 0.8f, transform.forward, out RaycastHit hit, 16f))
            {
                if (hit.collider.GetComponentInParent<ApexVehicleController>() != null)
                {
                    steer = Mathf.Clamp(steer + (_laneOffset >= 0 ? 0.55f : -0.55f), -1f, 1f);
                    targetKmh *= 0.7f;
                }
            }

            if (_vehicle.SpeedKmh > targetKmh + 12f)
            {
                input.Brake = 0.65f;
                input.Throttle = 0f;
            }
            else
            {
                input.Throttle = Mathf.Clamp01((targetKmh - _vehicle.SpeedKmh) / 35f + 0.35f);
            }

            input.Steer = steer;

            // Stuck recovery
            if (_vehicle.SpeedKmh < 3f)
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 3.5f)
                {
                    _vehicle.ResetUpright();
                    _stuckTimer = 0f;
                }
            }
            else
            {
                _stuckTimer = 0f;
            }

            return input;
        }
    }
}
