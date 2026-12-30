// Adapted and expanded from Infinity Horizon Racing (MIT License, Copyright 2026 v10042998-ops)
using System;
using UnityEngine;

namespace ApexHorizon.Core
{
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ApexEvents
    {
        public static event Action<GameState> OnGameStateChanged;
        public static event Action<int> OnCreditsChanged;
        public static event Action<int> OnReputationChanged;
        public static event Action<string> OnNotification;
        public static event Action<RaceMode> OnRaceStarted;
        public static event Action<RaceMode, int, float, int> OnRaceFinished; // mode, position, time, reward
        public static event Action<int, int> OnLapCompleted; // currentLap, totalLaps
        public static event Action<float, float> OnDriftUpdated; // currentScore, multiplier
        public static event Action<float, int> OnDriftBanked; // bankedScore, creditsAwarded
        public static event Action<WeatherType> OnWeatherChanged;
        public static event Action<int> OnPoliceHeatChanged;
        public static event Action<string> OnVehicleSwitched;
        public static event Action<float> OnFuelLow;

        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void RaiseCreditsChanged(int credits) => OnCreditsChanged?.Invoke(credits);
        public static void RaiseReputationChanged(int rep) => OnReputationChanged?.Invoke(rep);
        public static void RaiseNotification(string msg) => OnNotification?.Invoke(msg);
        public static void RaiseRaceStarted(RaceMode mode) => OnRaceStarted?.Invoke(mode);
        public static void RaiseRaceFinished(RaceMode mode, int pos, float time, int reward) => OnRaceFinished?.Invoke(mode, pos, time, reward);
        public static void RaiseLapCompleted(int lap, int total) => OnLapCompleted?.Invoke(lap, total);
        public static void RaiseDriftUpdated(float score, float mult) => OnDriftUpdated?.Invoke(score, mult);
        public static void RaiseDriftBanked(float score, int credits) => OnDriftBanked?.Invoke(score, credits);
        public static void RaiseWeatherChanged(WeatherType weather) => OnWeatherChanged?.Invoke(weather);
        public static void RaisePoliceHeatChanged(int heat) => OnPoliceHeatChanged?.Invoke(heat);
        public static void RaiseVehicleSwitched(string vehicleId) => OnVehicleSwitched?.Invoke(vehicleId);
        public static void RaiseFuelLow(float fuelNormalized) => OnFuelLow?.Invoke(fuelNormalized);
    }
}
