// Adapted & expanded from Infinity Horizon Racing RaceManager (MIT License, Copyright 2026 v10042998-ops)
using System;
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.World;
using ApexHorizon.AI;

namespace ApexHorizon.Racing
{
    /// <summary>
    /// Multiplayer-ready session abstraction so future networked races plug directly into ApexRaceManager.
    /// </summary>
    public interface IRaceSessionTransport
    {
        bool IsMultiplayer { get; }
        void BroadcastRaceStart(RaceMode mode, string routeId);
        void BroadcastCheckpoint(string participantId, int lap, int checkpointIndex, float raceTime);
        void BroadcastFinish(string participantId, float totalTime, int position);
    }

    public class LocalRaceSessionTransport : IRaceSessionTransport
    {
        public bool IsMultiplayer => false;
        public void BroadcastRaceStart(RaceMode mode, string routeId) { }
        public void BroadcastCheckpoint(string participantId, int lap, int checkpointIndex, float raceTime) { }
        public void BroadcastFinish(string participantId, float totalTime, int position) { }
    }

    public struct RaceResultSummary
    {
        public RaceMode Mode;
        public string RouteName;
        public int Position;
        public int TotalRacers;
        public float ElapsedTime;
        public float DriftScore;
        public int CreditsEarned;
        public int ReputationEarned;
    }

    public class ApexRaceManager : MonoBehaviour
    {
        public RoadNetwork RoadNetwork { get; set; }
        public ApexVehicleController PlayerVehicle { get; set; }
        public ApexDriftSystem DriftSystem { get; set; }
        public IRaceSessionTransport SessionTransport { get; set; } = new LocalRaceSessionTransport();

        public RaceMode ActiveMode { get; private set; } = RaceMode.FreeRoam;
        public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Normal;
        public bool IsRaceActive { get; private set; }
        public bool IsCountingDown { get; private set; }
        public float CountdownTimer { get; private set; }
        public float RaceElapsedTime { get; private set; }
        public int CurrentLap { get; private set; } = 1;
        public int TotalLaps { get; private set; } = 2;
        public int CurrentCheckpointIndex { get; private set; }
        public int TotalCheckpoints => _activeRoute != null ? _activeRoute.waypoints.Count : 0;
        public int PlayerPosition { get; private set; } = 1;
        public int TotalParticipants => 1 + _aiRacers.Count;
        public RaceResultSummary LastResult { get; private set; }
        public Vector3 NextCheckpointPosition { get; private set; }
        public bool HasActiveCheckpoint => IsRaceActive && _activeRoute != null && _activeRoute.waypoints.Count > 0;

        private RoadRoute _activeRoute;
        private readonly List<RacingAIOpponent> _aiRacers = new List<RacingAIOpponent>();
        private GameObject _checkpointBeacon;
        private float _driftModeDuration = 75f;

        private static readonly string[] OpponentVehiclePool =
        {
            "kenney_sedan_sports", "kenney_hatchback_sports", "kenney_race", "kenney_suv_luxury", "kenney_race_future"
        };

        public void StartRace(RaceMode mode, DifficultyLevel difficulty)
        {
            if (mode == RaceMode.FreeRoam)
            {
                AbortRace();
                return;
            }

            if (RoadNetwork == null || PlayerVehicle == null) return;

            CleanupAI();
            Difficulty = difficulty;
            ActiveMode = mode;
            _activeRoute = RoadNetwork.GetRaceRoute(mode);
            if (_activeRoute == null || _activeRoute.waypoints.Count < 2) return;

            TotalLaps = mode switch
            {
                RaceMode.DragRace => 1,
                RaceMode.CheckpointRace => 1,
                RaceMode.TimeTrial => 2,
                RaceMode.DriftCompetition => 1,
                RaceMode.AIChampionship => 3,
                _ => 2
            };

            CurrentLap = 1;
            CurrentCheckpointIndex = 1;
            RaceElapsedTime = 0f;
            CountdownTimer = 3.0f;
            IsCountingDown = true;
            IsRaceActive = true;

            if (DriftSystem != null) DriftSystem.ResetSessionScore();

            // Place player on starting grid facing first waypoint
            Vector3 startPos = _activeRoute.waypoints[0];
            Vector3 forward = (_activeRoute.waypoints[1] - startPos).normalized;
            Quaternion startRot = Quaternion.LookRotation(forward, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            PlaceVehicleOnGrid(PlayerVehicle, startPos + Vector3.up * 0.6f, startRot);
            SetPlayerInputEnabled(false);

            // Spawn AI opponents (except TimeTrial & DriftCompetition solo modes)
            int aiCount = mode switch
            {
                RaceMode.TimeTrial => 0,
                RaceMode.DriftCompetition => 0,
                RaceMode.DragRace => 1,
                RaceMode.AIChampionship => 4,
                _ => 3
            };

            for (int i = 0; i < aiCount; i++)
            {
                float latOffset = (i % 2 == 0 ? 1f : -1f) * 3.8f;
                float backOffset = -(i + 1) * 7.0f;
                Vector3 aiPos = startPos + right * latOffset + forward * backOffset + Vector3.up * 0.6f;

                string aiCarId = OpponentVehiclePool[i % OpponentVehiclePool.Length];
                var aiCtrl = ApexVehicleFactory.SpawnVehicle(aiCarId, aiPos, startRot, false);
                var ai = aiCtrl.gameObject.AddComponent<RacingAIOpponent>();
                ai.Initialize(aiCtrl, _activeRoute, Difficulty, (i - 1.5f) * 1.4f);
                ai.DrivingEnabled = false;
                _aiRacers.Add(ai);
            }

            UpdateCheckpointBeacon();
            SessionTransport?.BroadcastRaceStart(mode, _activeRoute.routeId);
            ApexEvents.RaiseGameStateChanged(GameState.Racing);
            ApexEvents.RaiseRaceStarted(mode);
            ApexEvents.RaiseNotification($"{_activeRoute.displayName} — Get Ready!");
        }

        public void AbortRace()
        {
            IsRaceActive = false;
            IsCountingDown = false;
            ActiveMode = RaceMode.FreeRoam;
            CleanupAI();
            if (_checkpointBeacon != null) _checkpointBeacon.SetActive(false);
            SetPlayerInputEnabled(true);
            ApexEvents.RaiseGameStateChanged(GameState.FreeRoam);
        }

        private void Update()
        {
            if (!IsRaceActive || _activeRoute == null || PlayerVehicle == null) return;

            if (IsCountingDown)
            {
                CountdownTimer -= Time.deltaTime;
                if (CountdownTimer <= 0f)
                {
                    IsCountingDown = false;
                    SetPlayerInputEnabled(true);
                    foreach (var ai in _aiRacers)
                        if (ai != null) ai.DrivingEnabled = true;
                    ApexEvents.RaiseNotification("GO! GO! GO!");
                }
                return;
            }

            RaceElapsedTime += Time.deltaTime;

            if (ActiveMode == RaceMode.DriftCompetition)
            {
                if (RaceElapsedTime >= _driftModeDuration)
                {
                    FinishRace();
                    return;
                }
            }

            CheckPlayerCheckpoint();
            UpdateRaceStandings();
        }

        private void CheckPlayerCheckpoint()
        {
            Vector3 target = _activeRoute.waypoints[CurrentCheckpointIndex];
            float dist = Vector3.Distance(
                new Vector3(PlayerVehicle.transform.position.x, 0f, PlayerVehicle.transform.position.z),
                new Vector3(target.x, 0f, target.z));

            if (dist < 24f)
            {
                SessionTransport?.BroadcastCheckpoint("player", CurrentLap, CurrentCheckpointIndex, RaceElapsedTime);
                CurrentCheckpointIndex++;

                if (CurrentCheckpointIndex >= _activeRoute.waypoints.Count)
                {
                    if (_activeRoute.isLoop && CurrentLap < TotalLaps)
                    {
                        CurrentLap++;
                        CurrentCheckpointIndex = 0;
                        ApexEvents.RaiseLapCompleted(CurrentLap, TotalLaps);
                        ApexEvents.RaiseNotification($"Lap {CurrentLap}/{TotalLaps}");
                    }
                    else
                    {
                        FinishRace();
                        return;
                    }
                }
                UpdateCheckpointBeacon();
            }
        }

        private void UpdateRaceStandings()
        {
            if (_aiRacers.Count == 0)
            {
                PlayerPosition = 1;
                return;
            }

            float playerProgress = ComputeProgressScore(CurrentLap, CurrentCheckpointIndex, PlayerVehicle.transform.position);
            int ahead = 0;
            foreach (var ai in _aiRacers)
            {
                if (ai == null) continue;
                float aiProg = ComputeProgressScore(ai.CurrentLap, ai.CurrentWaypointIndex, ai.transform.position);
                if (aiProg > playerProgress) ahead++;
            }
            PlayerPosition = 1 + ahead;
        }

        private float ComputeProgressScore(int lap, int wpIdx, Vector3 pos)
        {
            int count = Mathf.Max(1, _activeRoute.waypoints.Count);
            Vector3 target = _activeRoute.waypoints[wpIdx % count];
            float distToNext = Vector3.Distance(pos, target);
            return lap * 100000f + wpIdx * 1000f - distToNext;
        }

        private void FinishRace()
        {
            IsRaceActive = false;
            float driftScore = DriftSystem != null ? DriftSystem.TotalSessionDriftScore : 0f;

            if (ActiveMode == RaceMode.DriftCompetition)
            {
                PlayerPosition = driftScore >= 12000f ? 1 : (driftScore >= 6000f ? 2 : 3);
            }

            int baseReward = ActiveMode switch
            {
                RaceMode.AIChampionship => 14000,
                RaceMode.CircuitRace => 9000,
                RaceMode.HighwayRace => 7500,
                RaceMode.OffRoadRace => 7000,
                RaceMode.StreetRace => 6500,
                RaceMode.DriftCompetition => 6000,
                RaceMode.DragRace => 4500,
                _ => 5000
            };

            float diffMult = 1f + (int)Difficulty * 0.25f;
            float posMult = PlayerPosition == 1 ? 1.0f : (PlayerPosition == 2 ? 0.65f : (PlayerPosition == 3 ? 0.45f : 0.25f));
            int credits = Mathf.RoundToInt(baseReward * diffMult * posMult);
            int rep = Mathf.RoundToInt((PlayerPosition == 1 ? 180 : 80) * diffMult);

            LastResult = new RaceResultSummary
            {
                Mode = ActiveMode,
                RouteName = _activeRoute.displayName,
                Position = PlayerPosition,
                TotalRacers = TotalParticipants,
                ElapsedTime = RaceElapsedTime,
                DriftScore = driftScore,
                CreditsEarned = credits,
                ReputationEarned = rep
            };

            if (_checkpointBeacon != null) _checkpointBeacon.SetActive(false);
            CleanupAI();

            SessionTransport?.BroadcastFinish("player", RaceElapsedTime, PlayerPosition);
            ApexEvents.RaiseRaceFinished(ActiveMode, PlayerPosition, RaceElapsedTime, credits);
            ApexEvents.RaiseGameStateChanged(GameState.RaceResults);
        }

        private void UpdateCheckpointBeacon()
        {
            if (_activeRoute == null || _activeRoute.waypoints.Count == 0) return;
            NextCheckpointPosition = _activeRoute.waypoints[CurrentCheckpointIndex % _activeRoute.waypoints.Count];

            if (_checkpointBeacon == null)
            {
                _checkpointBeacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _checkpointBeacon.name = "ActiveCheckpointBeacon";
                Destroy(_checkpointBeacon.GetComponent<Collider>());
                _checkpointBeacon.transform.localScale = new Vector3(14f, 22f, 14f);
                var mat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.15f, 0.92f, 1f, 0.55f), 0f, 0.9f);
                _checkpointBeacon.GetComponent<Renderer>().sharedMaterial = mat;
            }
            _checkpointBeacon.SetActive(true);
            _checkpointBeacon.transform.position = NextCheckpointPosition + Vector3.up * 11f;
        }

        private static void PlaceVehicleOnGrid(ApexVehicleController v, Vector3 pos, Quaternion rot)
        {
            v.transform.SetPositionAndRotation(pos, rot);
            if (v.Rb != null)
            {
                v.Rb.linearVelocity = Vector3.zero;
                v.Rb.angularVelocity = Vector3.zero;
            }
        }

        private void SetPlayerInputEnabled(bool enabled)
        {
            if (PlayerVehicle == null) return;
            var pi = PlayerVehicle.GetComponent<PlayerVehicleInputProvider>();
            if (pi != null) pi.InputEnabled = enabled;
        }

        private void CleanupAI()
        {
            foreach (var ai in _aiRacers)
                if (ai != null) Destroy(ai.gameObject);
            _aiRacers.Clear();
        }

        public IReadOnlyList<RacingAIOpponent> GetActiveAIRacers() => _aiRacers;
    }
}
