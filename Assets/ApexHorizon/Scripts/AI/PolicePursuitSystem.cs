// Independently implemented Police Pursuit System inspired by Cop-Chase concepts.
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;

namespace ApexHorizon.AI
{
    public class PoliceUnitAI : MonoBehaviour, IVehicleInputProvider
    {
        public Transform TargetPlayer { get; set; }
        public ApexVehicleController Vehicle { get; set; }

        public VehicleControlInput GetVehicleInput()
        {
            var input = new VehicleControlInput();
            if (TargetPlayer == null || Vehicle == null) return input;

            Vector3 toPlayer = TargetPlayer.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 localDir = transform.InverseTransformDirection(toPlayer.normalized);
            float steer = Mathf.Clamp(localDir.x * 2.2f, -1f, 1f);

            // Obstacle avoidance
            if (Physics.Raycast(transform.position + Vector3.up * 0.8f, transform.forward, out RaycastHit hit, 12f))
            {
                if (hit.collider.transform.root != TargetPlayer.root)
                {
                    steer = localDir.x >= 0 ? 0.8f : -0.8f;
                }
            }

            input.Steer = steer;
            input.Throttle = dist > 8f ? 1f : 0.45f;
            input.Boost = dist > 45f;
            return input;
        }
    }

    public class PolicePursuitSystem : MonoBehaviour
    {
        public ApexVehicleController PlayerVehicle { get; set; }
        public int HeatLevel { get; private set; } // 0..5
        public float EvasionProgress { get; private set; } // 0..1
        public float BustProgress { get; private set; } // 0..1

        private readonly List<PoliceUnitAI> _units = new List<PoliceUnitAI>();
        private float _speedingTimer;

        private void Update()
        {
            if (PlayerVehicle == null) return;

            // Trigger heat if speeding aggressively in city core
            if (HeatLevel == 0 && PlayerVehicle.SpeedKmh > 175f && PlayerVehicle.transform.position.magnitude < 360f)
            {
                _speedingTimer += Time.deltaTime;
                if (_speedingTimer > 5f)
                {
                    SetHeatLevel(1);
                    _speedingTimer = 0f;
                }
            }
            else if (HeatLevel == 0)
            {
                _speedingTimer = Mathf.Max(0f, _speedingTimer - Time.deltaTime);
            }

            if (HeatLevel > 0)
            {
                UpdatePursuit();
            }
        }

        public void SetHeatLevel(int level)
        {
            int clamped = Mathf.Clamp(level, 0, 5);
            if (clamped == HeatLevel) return;
            HeatLevel = clamped;
            ApexEvents.RaisePoliceHeatChanged(HeatLevel);

            if (HeatLevel == 0)
            {
                DespawnAllPolice();
                EvasionProgress = 0f;
                BustProgress = 0f;
                return;
            }

            ApexEvents.RaiseNotification($"POLICE PURSUIT — Heat Level {HeatLevel}!");
            int desiredUnits = Mathf.Clamp(HeatLevel, 1, 3);
            while (_units.Count < desiredUnits)
                SpawnPoliceUnit();
        }

        private void SpawnPoliceUnit()
        {
            Vector3 spawnPos = PlayerVehicle.transform.position - PlayerVehicle.transform.forward * 55f + Vector3.right * (_units.Count * 6f) + Vector3.up * 0.6f;
            var ctrl = ApexVehicleFactory.SpawnVehicle("kenney_police", spawnPos, PlayerVehicle.transform.rotation, false);
            var ai = ctrl.gameObject.AddComponent<PoliceUnitAI>();
            ai.Vehicle = ctrl;
            ai.TargetPlayer = PlayerVehicle.transform;
            ctrl.SetInputProvider(ai);
            ctrl.SetHeadlights(true);
            _units.Add(ai);
        }

        private void UpdatePursuit()
        {
            float closest = float.MaxValue;
            foreach (var u in _units)
            {
                if (u == null) continue;
                float d = Vector3.Distance(u.transform.position, PlayerVehicle.transform.position);
                if (d < closest) closest = d;
            }

            // Bust logic if pinned at low speed
            if (closest < 10f && PlayerVehicle.SpeedKmh < 12f)
            {
                BustProgress += Time.deltaTime * 0.35f;
                EvasionProgress = 0f;
                if (BustProgress >= 1f)
                {
                    ApexEvents.RaiseNotification("BUSTED! Fined $1,500.");
                    SetHeatLevel(0);
                }
            }
            // Evasion logic when outrunning police (>140m)
            else if (closest > 140f)
            {
                BustProgress = 0f;
                EvasionProgress += Time.deltaTime * 0.14f;
                if (EvasionProgress >= 1f)
                {
                    ApexEvents.RaiseNotification("PURSUIT EVADED! +150 Rep");
                    SetHeatLevel(0);
                }
            }
            else
            {
                BustProgress = Mathf.Max(0f, BustProgress - Time.deltaTime * 0.5f);
                EvasionProgress = Mathf.Max(0f, EvasionProgress - Time.deltaTime * 0.1f);
            }
        }

        private void DespawnAllPolice()
        {
            foreach (var u in _units)
                if (u != null) Destroy(u.gameObject);
            _units.Clear();
        }

        public IReadOnlyList<PoliceUnitAI> GetActiveUnits() => _units;
    }
}
