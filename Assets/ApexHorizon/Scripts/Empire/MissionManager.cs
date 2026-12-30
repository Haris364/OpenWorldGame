// Independently implemented Open-World Mission System inspired by role-playing & business mission loops.
using System;
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.World;

namespace ApexHorizon.Empire
{
    [Serializable]
    public class OpenWorldMission
    {
        public string id;
        public string title;
        public string description;
        public MissionType type;
        public Vector3 destination;
        public float timeLimitSeconds;
        public float targetSpeedKmh;
        public int creditReward;
        public int reputationReward;
    }

    public class MissionManager : MonoBehaviour
    {
        public List<OpenWorldMission> AvailableMissions { get; } = new List<OpenWorldMission>();
        public OpenWorldMission ActiveMission { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool HasActiveMission => ActiveMission != null;
        public Vector3 ActiveDestination => ActiveMission != null ? ActiveMission.destination : Vector3.zero;

        private ApexVehicleController _player;
        private CarEmpireManager _empire;
        private GameObject _missionBeacon;

        public void Initialize(ApexVehicleController player, CarEmpireManager empire)
        {
            _player = player;
            _empire = empire;
            PopulateMissions();
        }

        public void SetPlayer(ApexVehicleController player) => _player = player;

        private void PopulateMissions()
        {
            AvailableMissions.Clear();
            AvailableMissions.Add(new OpenWorldMission
            {
                id = "m_taxi_downtown", title = "Downtown VIP Taxi Transfer",
                description = "Drive a VIP client from Downtown to the Apex Dealership Plaza before time runs out.",
                type = MissionType.TaxiRide, destination = new Vector3(60f, 0.5f, 42f),
                timeLimitSeconds = 95f, creditReward = 3200, reputationReward = 75
            });
            AvailableMissions.Add(new OpenWorldMission
            {
                id = "m_express_industrial", title = "Express Parts Delivery",
                description = "Rush racing engine parts to Harbor Industrial Warehouse District.",
                type = MissionType.ExpressDelivery, destination = new Vector3(420f, 0.5f, -340f),
                timeLimitSeconds = 110f, creditReward = 4500, reputationReward = 95
            });
            AvailableMissions.Add(new OpenWorldMission
            {
                id = "m_car_delivery_circuit", title = "Dealership Customer Car Delivery",
                description = "Deliver a newly tuned showroom vehicle to the Circuit Paddock Garage.",
                type = MissionType.CarOrderDelivery, destination = new Vector3(920f, 0.5f, -140f),
                timeLimitSeconds = 130f, creditReward = 6800, reputationReward = 140
            });
            AvailableMissions.Add(new OpenWorldMission
            {
                id = "m_highway_speedtrap", title = "Highway Ring Speed Trap (210 km/h)",
                description = "Hit 210 km/h on the Apex Ring Highway speed trap zone.",
                type = MissionType.HighwaySpeedTrap, destination = new Vector3(680f, 0.5f, 0f),
                timeLimitSeconds = 120f, targetSpeedKmh = 210f, creditReward = 5500, reputationReward = 120
            });
            AvailableMissions.Add(new OpenWorldMission
            {
                id = "m_mountain_courier", title = "Pinecrest Mountain Village Run",
                description = "Navigate the country roads up to Pinecrest Forest Village.",
                type = MissionType.ExpressDelivery, destination = new Vector3(0f, 0.5f, 1080f),
                timeLimitSeconds = 140f, creditReward = 7200, reputationReward = 160
            });
        }

        public void StartMission(OpenWorldMission mission)
        {
            if (mission == null) return;
            ActiveMission = mission;
            TimeRemaining = mission.timeLimitSeconds;

            if (_missionBeacon == null)
            {
                _missionBeacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _missionBeacon.name = "MissionTargetBeacon";
                Destroy(_missionBeacon.GetComponent<Collider>());
                _missionBeacon.transform.localScale = new Vector3(12f, 28f, 12f);
                var mat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.98f, 0.78f, 0.12f, 0.6f), 0f, 0.9f);
                _missionBeacon.GetComponent<Renderer>().sharedMaterial = mat;
            }
            _missionBeacon.SetActive(true);
            _missionBeacon.transform.position = mission.destination + Vector3.up * 14f;

            ApexEvents.RaiseGameStateChanged(GameState.Mission);
            ApexEvents.RaiseNotification($"Mission Started: {mission.title}");
        }

        public void CancelMission()
        {
            ActiveMission = null;
            if (_missionBeacon != null) _missionBeacon.SetActive(false);
            ApexEvents.RaiseGameStateChanged(GameState.FreeRoam);
        }

        private void Update()
        {
            if (ActiveMission == null || _player == null) return;

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                ApexEvents.RaiseNotification($"Mission Failed (Time Expired): {ActiveMission.title}");
                CancelMission();
                return;
            }

            float dist = Vector3.Distance(
                new Vector3(_player.transform.position.x, 0f, _player.transform.position.z),
                new Vector3(ActiveMission.destination.x, 0f, ActiveMission.destination.z));

            bool completed = false;
            if (ActiveMission.type == MissionType.HighwaySpeedTrap)
            {
                if (dist < 45f && _player.SpeedKmh >= ActiveMission.targetSpeedKmh)
                    completed = true;
            }
            else if (dist < 22f)
            {
                completed = true;
            }

            if (completed)
            {
                _empire?.AddCredits(ActiveMission.creditReward);
                _empire?.AddReputation(ActiveMission.reputationReward);
                if (_empire?.SaveSystem != null)
                {
                    _empire.SaveSystem.Data.totalMissionsCompleted++;
                    _empire.SaveSystem.Save();
                }
                ApexEvents.RaiseNotification($"MISSION COMPLETE! +${ActiveMission.creditReward:N0}, +{ActiveMission.reputationReward} Rep");
                CancelMission();
            }
        }
    }
}
