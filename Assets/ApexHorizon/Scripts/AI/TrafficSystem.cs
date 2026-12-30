// Upgraded from Infinity Horizon Racing TrafficManager (MIT License, Copyright 2026 v10042998-ops)
// Step 4 Rebuild: Realistic smooth acceleration/braking, corner-speed control, smooth lane changes,
// multi-ray collision avoidance, stuck-vehicle recovery, player-distance recycling, and live wheel rotation/steering.
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.World;

namespace ApexHorizon.AI
{
    public class TrafficAgent : MonoBehaviour
    {
        public RoadRoute Route;
        public int WaypointIndex;
        public float CurrentLaneOffset = 3.2f;
        public float TargetLaneOffset = 3.2f;
        public float CruiseSpeedMs = 15f;
        public float CurrentSpeedMs { get; private set; }
        public float CurrentSteerDeg { get; private set; }
        public float WheelSpinDeg { get; private set; }
        public bool IsBrakingForObstacle { get; private set; }
        public bool IsBrakingForCorner { get; private set; }
        public bool IsStoppedAtRedLight { get; private set; }
        public int LaneChangesPerformed { get; private set; }

        private ApexVehicleController _vehicle;
        private float _stuckTimer;
        private float _laneCooldown;
        private float _wheelRadius = 0.45f;

        public void BindVehicle(ApexVehicleController vehicle)
        {
            _vehicle = vehicle;
            if (_vehicle != null && _vehicle.WheelColliders != null && _vehicle.WheelColliders.Length > 0 && _vehicle.WheelColliders[0] != null)
            {
                _wheelRadius = Mathf.Clamp(_vehicle.WheelColliders[0].radius, 0.25f, 0.60f);
            }
        }

        public void TickAgent(RoadNetwork net, Transform player, float dt, float worldTime, List<TrafficAgent> allAgents)
        {
            if (Route == null || Route.waypoints.Count < 2) return;

            int count = Route.waypoints.Count;
            Vector3 prevWp = Route.waypoints[(WaypointIndex - 1 + count) % count];
            Vector3 wp = Route.waypoints[WaypointIndex];
            Vector3 nextWp = Route.waypoints[(WaypointIndex + 1) % count];

            Vector3 segDir = (wp - prevWp);
            segDir.y = 0f;
            if (segDir.sqrMagnitude < 0.01f) segDir = transform.forward;
            else segDir.Normalize();

            Vector3 nextDir = (nextWp - wp);
            nextDir.y = 0f;
            if (nextDir.sqrMagnitude < 0.01f) nextDir = segDir;
            else nextDir.Normalize();

            // Smooth lane offset interpolation (no instant teleport swerves!)
            CurrentLaneOffset = Mathf.MoveTowards(CurrentLaneOffset, TargetLaneOffset, dt * 2.2f);
            if (_laneCooldown > 0f) _laneCooldown -= dt;

            Vector3 right = Vector3.Cross(Vector3.up, segDir);
            Vector3 target = wp + right * CurrentLaneOffset;

            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            float distToWp = toTarget.magnitude;

            if (distToWp < 8.5f)
            {
                WaypointIndex = (WaypointIndex + 1) % count;
                return;
            }

            Vector3 desiredDir = toTarget.normalized;
            float targetSpeed = CruiseSpeedMs;
            IsBrakingForCorner = false;
            IsBrakingForObstacle = false;
            IsStoppedAtRedLight = false;

            // 1. Corner-speed braking before turns/intersections
            float cornerAngle = Vector3.Angle(segDir, nextDir);
            if (cornerAngle > 22f && distToWp < 32f)
            {
                float cornerFactor = Mathf.InverseLerp(8f, 32f, distToWp);
                float turnMaxSpeed = Mathf.Lerp(5.5f, CruiseSpeedMs, cornerFactor);
                if (turnMaxSpeed < targetSpeed)
                {
                    targetSpeed = turnMaxSpeed;
                    IsBrakingForCorner = true;
                }
            }

            // 2. Traffic light obedience
            if (net.IsBlockedByRedLight(transform.position, transform.forward, worldTime))
            {
                targetSpeed = 0f;
                IsStoppedAtRedLight = true;
            }

            // 3. Multi-ray forward collision avoidance & smooth spacing
            float closestObstacle = 999f;
            Vector3 rayOrigin = transform.position + Vector3.up * 0.85f;
            Vector3[] rayOrigins =
            {
                rayOrigin + transform.forward * 2.2f,
                rayOrigin + transform.forward * 2.0f + transform.right * 0.75f,
                rayOrigin + transform.forward * 2.0f - transform.right * 0.75f
            };
            for (int r = 0; r < rayOrigins.Length; r++)
            {
                if (Physics.Raycast(rayOrigins[r], transform.forward, out RaycastHit hit, 18f))
                {
                    if (hit.collider.transform.root != transform)
                        closestObstacle = Mathf.Min(closestObstacle, hit.distance);
                }
            }

            if (closestObstacle < 18f)
            {
                IsBrakingForObstacle = true;
                if (closestObstacle < 6.5f)
                {
                    targetSpeed = 0f;
                }
                else
                {
                    float spacingSpeed = CruiseSpeedMs * Mathf.InverseLerp(6.5f, 18f, closestObstacle);
                    targetSpeed = Mathf.Min(targetSpeed, spacingSpeed);
                }
            }

            // 4. Stuck-vehicle / stationary-blocker recovery (only when NOT waiting at a red light)
            if ((CurrentSpeedMs < 1.5f || (IsBrakingForObstacle && closestObstacle < 10f)) && !IsStoppedAtRedLight)
            {
                _stuckTimer += dt;
                if (_stuckTimer > 1.2f && _laneCooldown <= 0f)
                {
                    float altLane = TargetLaneOffset > 0f ? -3.2f : 3.2f;
                    // Check side clearance against other vehicles before changing lane
                    Vector3 sideDir = (altLane > CurrentLaneOffset ? 1f : -1f) * transform.right;
                    bool sideBlocked = Physics.Raycast(rayOrigin, sideDir, out RaycastHit sideHit, 4.2f)
                        && sideHit.collider.GetComponentInParent<ApexVehicleController>() != null;
                    if (!sideBlocked)
                    {
                        TargetLaneOffset = altLane;
                        _laneCooldown = 5.0f;
                        LaneChangesPerformed++;
                    }
                    _stuckTimer = 0f;
                }
            }
            else
            {
                _stuckTimer = Mathf.Max(0f, _stuckTimer - dt * 2f);
            }

            // 5. Smooth acceleration (+5.5 m/s^2) and braking (-11.0 m/s^2)
            float accelRate = targetSpeed > CurrentSpeedMs ? 5.5f : 11.0f;
            CurrentSpeedMs = Mathf.MoveTowards(CurrentSpeedMs, targetSpeed, accelRate * dt);

            // 6. Smooth steering & forward motion
            float signedTurn = Vector3.SignedAngle(transform.forward, desiredDir, Vector3.up);
            float targetSteer = Mathf.Clamp(signedTurn * 1.15f, -30f, 30f);
            CurrentSteerDeg = Mathf.Lerp(CurrentSteerDeg, targetSteer, dt * 8f);

            if (CurrentSpeedMs > 0.05f)
            {
                float maxTurnRate = Mathf.Lerp(45f, 95f, Mathf.Clamp01(CurrentSpeedMs / 10f));
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, maxTurnRate * dt);
                transform.position += transform.forward * (CurrentSpeedMs * dt);
            }

            // 7. Live visual wheel rotation, front steering & brake lights
            UpdateVisualWheelsAndLights(dt, targetSpeed < CurrentSpeedMs - 0.6f || targetSpeed < 0.1f);
        }

        private void UpdateVisualWheelsAndLights(float dt, bool braking)
        {
            if (_vehicle == null) return;

            float deltaDeg = (CurrentSpeedMs * dt / Mathf.Max(0.2f, _wheelRadius)) * Mathf.Rad2Deg;
            WheelSpinDeg = Mathf.Repeat(WheelSpinDeg + deltaDeg, 360f);

            for (int i = 0; i < 4; i++)
            {
                Transform hub = (_vehicle.WheelHubs != null && i < _vehicle.WheelHubs.Length) ? _vehicle.WheelHubs[i] : null;
                Transform spin = (_vehicle.WheelVisuals != null && i < _vehicle.WheelVisuals.Length) ? _vehicle.WheelVisuals[i] : null;

                if (hub != null && i < 2)
                    hub.localRotation = Quaternion.Euler(0f, CurrentSteerDeg, 0f);
                if (spin != null)
                    spin.localRotation = Quaternion.Euler(WheelSpinDeg, 0f, 0f);
            }

            if (_vehicle.BrakeLights != null)
            {
                for (int i = 0; i < _vehicle.BrakeLights.Length; i++)
                    if (_vehicle.BrakeLights[i] != null)
                        _vehicle.BrakeLights[i].enabled = braking;
            }
        }
    }

    public class PedestrianWalker : MonoBehaviour
    {
        public Vector3 PointA;
        public Vector3 PointB;
        public float Speed = 1.6f;
        private bool _toB = true;

        private void Update()
        {
            Vector3 target = _toB ? PointB : PointA;
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (to.magnitude < 1.2f)
            {
                _toB = !_toB;
                return;
            }
            Vector3 dir = to.normalized;
            transform.position += dir * (Speed * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }

    public class TrafficSystem : MonoBehaviour
    {
        public RoadNetwork RoadNetwork { get; set; }
        public Transform PlayerTransform { get; set; }
        public int MaxTrafficCount = 16;
        public float DespawnDistance = 420f;
        public float MinSpawnDistanceFromPlayer = 55f;
        public int RecycledCount { get; private set; }

        private readonly List<TrafficAgent> _agents = new List<TrafficAgent>();
        private readonly List<ArticulatedPedestrianAgent> _pedestrians = new List<ArticulatedPedestrianAgent>();
        private float _recycleCheckTimer;

        private static readonly string[] TrafficCarIds =
        {
            "kenney_sedan", "kenney_taxi", "kenney_suv", "kenney_van", "kenney_hatchback_sports", "kenney_delivery", "kenney_sedan_sports"
        };

        public void Initialize(RoadNetwork roadNetwork, Transform player)
        {
            RoadNetwork = roadNetwork;
            PlayerTransform = player;
            SpawnInitialTraffic();
            SpawnPedestrians();
        }

        private void SpawnInitialTraffic()
        {
            if (RoadNetwork == null || RoadNetwork.TrafficLoops.Count == 0) return;

            var parent = new GameObject("TrafficPool");
            parent.transform.SetParent(transform, false);

            for (int i = 0; i < MaxTrafficCount; i++)
            {
                var route = RoadNetwork.TrafficLoops[i % RoadNetwork.TrafficLoops.Count];
                int segCount = route.waypoints.Count;
                int wpIdx = i % segCount;
                float frac = ((i / segCount) * 0.27f + 0.15f) % 0.85f;
                Vector3 wpA = route.waypoints[wpIdx];
                Vector3 wpB = route.waypoints[(wpIdx + 1) % segCount];
                Vector3 dir = (wpB - wpA).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, dir);
                float lane = (i % 2 == 0) ? 3.2f : -3.2f;

                Vector3 pos = Vector3.Lerp(wpA, wpB, frac) + right * lane;
                pos.y = 0.04f;
                // Ensure >= 18m spacing from any already-spawned traffic vehicle
                for (int tries = 0; tries < 6; tries++)
                {
                    bool tooClose = false;
                    for (int k = 0; k < _agents.Count; k++)
                        if (Vector3.Distance(_agents[k].transform.position, pos) < 18f) { tooClose = true; break; }
                    if (!tooClose) break;
                    frac = (frac + 0.17f) % 0.88f;
                    pos = Vector3.Lerp(wpA, wpB, frac) + right * lane;
                    pos.y = 0.04f;
                }
                Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

                var carCtrl = ApexVehicleFactory.SpawnVehicle(TrafficCarIds[i % TrafficCarIds.Length], pos, rot, false, null, parent.transform);
                carCtrl.enabled = false;
                if (carCtrl.Rb != null) carCtrl.Rb.isKinematic = true;

                var agent = carCtrl.gameObject.AddComponent<TrafficAgent>();
                agent.BindVehicle(carCtrl);
                agent.Route = route;
                agent.WaypointIndex = (wpIdx + 1) % segCount;
                agent.CurrentLaneOffset = lane;
                agent.TargetLaneOffset = lane;
                agent.CruiseSpeedMs = Mathf.Clamp(route.speedLimitKmh / 3.6f * 0.72f, 11f, 24f);
                _agents.Add(agent);
            }
        }

        private void SpawnPedestrians()
        {
            var loops = PedestrianFactory.BuildDowntownSidewalkLoops();
            var parent = new GameObject("ArticulatedPedestrians");
            parent.transform.SetParent(transform, false);

            int totalToSpawn = 18;
            for (int i = 0; i < totalToSpawn; i++)
            {
                var loop = loops[i % loops.Count];
                int wpA = (i / loops.Count) % loop.Count;
                int wpB = (wpA + 1) % loop.Count;
                float t = ((i * 0.19f) + 0.12f) % 0.82f;
                Vector3 pos = Vector3.Lerp(loop[wpA].Position, loop[wpB].Position, t);

                var ped = PedestrianFactory.SpawnArticulatedPedestrian(parent.transform, $"Pedestrian_{i}", pos, i);
                ped.Path = loop;
                ped.WaypointIndex = wpB;
                ped.WalkSpeed = 1.35f + (i % 4) * 0.15f;
                ped.RoadNetwork = RoadNetwork;
                _pedestrians.Add(ped);
            }
        }

        public IReadOnlyList<ArticulatedPedestrianAgent> GetActivePedestrians() => _pedestrians;

        public void TickAllTraffic(float dt, float worldTime)
        {
            if (RoadNetwork == null) return;

            for (int i = 0; i < _agents.Count; i++)
            {
                var a = _agents[i];
                if (a == null) continue;
                a.TickAgent(RoadNetwork, PlayerTransform, dt, worldTime, _agents);
            }

            // Periodic player-distance traffic recycling
            _recycleCheckTimer += dt;
            if (PlayerTransform != null && _recycleCheckTimer >= 0.75f)
            {
                _recycleCheckTimer = 0f;
                RecycleDistantTraffic();
            }
        }

        private void Update()
        {
            TickAllTraffic(Time.deltaTime, Time.time);
        }

        public void RecycleDistantTraffic()
        {
            if (PlayerTransform == null || RoadNetwork == null || RoadNetwork.TrafficLoops.Count == 0) return;
            Vector3 playerPos = PlayerTransform.position;

            for (int i = 0; i < _agents.Count; i++)
            {
                var a = _agents[i];
                if (a == null) continue;
                float dist = Vector3.Distance(a.transform.position, playerPos);
                if (dist > DespawnDistance)
                {
                    if (TryFindSpawnPointNearPlayer(playerPos, out RoadRoute route, out int nextWp, out Vector3 spawnPos, out Quaternion spawnRot, out float lane))
                    {
                        a.Route = route;
                        a.WaypointIndex = nextWp;
                        a.CurrentLaneOffset = lane;
                        a.TargetLaneOffset = lane;
                        a.transform.SetPositionAndRotation(spawnPos, spawnRot);
                        RecycledCount++;
                    }
                }
            }
        }

        private bool TryFindSpawnPointNearPlayer(Vector3 playerPos, out RoadRoute bestRoute, out int nextWpIdx, out Vector3 spawnPos, out Quaternion spawnRot, out float lane)
        {
            bestRoute = null;
            nextWpIdx = 0;
            spawnPos = Vector3.zero;
            spawnRot = Quaternion.identity;
            lane = 3.2f;

            for (int r = 0; r < RoadNetwork.TrafficLoops.Count; r++)
            {
                var route = RoadNetwork.TrafficLoops[r];
                int count = route.waypoints.Count;
                for (int w = 0; w < count; w++)
                {
                    Vector3 a = route.waypoints[w];
                    Vector3 b = route.waypoints[(w + 1) % count];
                    Vector3 mid = Vector3.Lerp(a, b, 0.5f);
                    float d = Vector3.Distance(mid, playerPos);
                    if (d >= MinSpawnDistanceFromPlayer && d <= DespawnDistance * 0.85f)
                    {
                        Vector3 dir = (b - a).normalized;
                        Vector3 right = Vector3.Cross(Vector3.up, dir);
                        Vector3 candidate = mid + right * 3.2f;
                        candidate.y = 0.04f;

                        bool clear = true;
                        for (int k = 0; k < _agents.Count; k++)
                        {
                            if (_agents[k] != null && Vector3.Distance(_agents[k].transform.position, candidate) < 20f)
                            { clear = false; break; }
                        }
                        if (clear)
                        {
                            bestRoute = route;
                            nextWpIdx = (w + 1) % count;
                            spawnPos = candidate;
                            spawnRot = Quaternion.LookRotation(dir, Vector3.up);
                            lane = 3.2f;
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public void SetNightSchedule(bool isNight)
        {
            for (int i = 0; i < _pedestrians.Count; i++)
                if (_pedestrians[i] != null)
                    _pedestrians[i].gameObject.SetActive(!isNight || i % 3 == 0);
        }

        public IReadOnlyList<TrafficAgent> GetActiveTraffic() => _agents;
    }
}
