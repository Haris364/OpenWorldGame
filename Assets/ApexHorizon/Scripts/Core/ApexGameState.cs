using System;
using UnityEngine;

namespace ApexHorizon.Core
{
    public enum GameState
    {
        MainMenu,
        FreeRoam,
        Racing,
        Mission,
        Garage,
        Dealership,
        WorldMap,
        Paused,
        RaceResults
    }

    public enum RaceMode
    {
        FreeRoam = 0,
        StreetRace = 1,
        CircuitRace = 2,
        DragRace = 3,
        DriftCompetition = 4,
        TimeTrial = 5,
        CheckpointRace = 6,
        HighwayRace = 7,
        OffRoadRace = 8,
        AIChampionship = 9
    }

    public enum DrivetrainType
    {
        RWD,
        FWD,
        AWD
    }

    public enum WeatherType
    {
        Clear = 0,
        Cloudy = 1,
        Rainy = 2,
        Stormy = 3,
        Foggy = 4
    }

    public enum DistrictType
    {
        Downtown,
        Residential,
        Industrial,
        HighwayLoop,
        MountainPass,
        ForestVillage,
        RacingCircuit,
        DragStrip,
        DriftArena,
        DealershipPlaza
    }

    public enum CameraViewMode
    {
        Chase = 0,
        CloseChase = 1,
        Hood = 2,
        Cockpit = 3,
        Orbit = 4
    }

    public enum MissionType
    {
        TaxiRide,
        ExpressDelivery,
        CarOrderDelivery,
        HighwaySpeedTrap,
        DriftShowcase
    }

    public enum DifficultyLevel
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
        Pro = 3
    }

    [Serializable]
    public struct VehicleControlInput
    {
        public float Throttle;     // 0..1
        public float Brake;        // 0..1
        public float Steer;        // -1..1
        public bool Handbrake;
        public bool Boost;
        public bool ShiftUp;
        public bool ShiftDown;
        public bool ToggleLights;
        public bool Horn;
    }

    public interface IVehicleInputProvider
    {
        VehicleControlInput GetVehicleInput();
    }
}
