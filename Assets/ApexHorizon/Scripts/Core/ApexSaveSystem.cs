// Adapted and expanded from Infinity Horizon Racing (MIT License, Copyright 2026 v10042998-ops)
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ApexHorizon.Core
{
    [Serializable]
    public class VehicleCustomizationData
    {
        public string vehicleId;
        public int engineLevel;      // 0..5
        public int turboLevel;       // 0..5
        public int brakesLevel;      // 0..5
        public int suspensionLevel;  // 0..5
        public int tiresLevel;       // 0..5
        public int paintIndex;       // index into paint palette
        public int rimColorIndex;    // 0=Silver, 1=Gunmetal, 2=MatteBlack, 3=Gold, 4=Bronze, 5=White
        public float metallic = 0.72f;
        public float smoothness = 0.85f;
        public bool hasSpoiler;
        public float health = 100f;
        public float fuel = 100f;
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public string raceId;
        public string driverName;
        public float bestTimeSeconds;
        public float bestDriftScore;
        public string vehicleId;
    }

    [Serializable]
    public class GraphicsSettingsData
    {
        public int qualityLevel = 2; // 0=Low,1=Medium,2=High,3=Ultra
        public int shadowDistance = 150;
        public float renderScale = 1.0f;
        public bool vsync = true;
        public bool wetRoadReflections = true;
        public float masterVolume = 0.8f;
        public float engineVolume = 0.85f;
        public bool manualTransmission = false;
        public bool absEnabled = true;
        public bool tractionControlEnabled = true;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int schemaVersion = 2;
        public string playerName = "Apex Driver";
        public int credits = 25000;
        public int reputation = 0;
        public int driverLevel = 1;
        public int totalRacesWon = 0;
        public int totalRacesCompleted = 0;
        public int totalMissionsCompleted = 0;
        public int totalCarsSold = 0;
        public float totalDistanceKm = 0f;
        public float bestDriftScore = 0f;
        public string activeVehicleId = "khronos_concept";
        public List<string> ownedVehicleIds = new List<string> { "khronos_concept", "kenney_sedan" };
        public List<VehicleCustomizationData> vehicleCustomizations = new List<VehicleCustomizationData>();
        public List<LeaderboardEntry> leaderboards = new List<LeaderboardEntry>();
        public GraphicsSettingsData settings = new GraphicsSettingsData();
        public float savedTimeOfDay = 10.5f;
        public int savedWeather = 0;
    }

    public class ApexSaveSystem
    {
        private readonly string _savePath;
        private readonly string _tempPath;
        public PlayerSaveData Data { get; private set; }

        public ApexSaveSystem()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "apex_horizon_save.json");
            _tempPath = _savePath + ".tmp";
            Load();
        }

        public void Load()
        {
            try
            {
                if (File.Exists(_savePath))
                {
                    string json = File.ReadAllText(_savePath);
                    var loaded = JsonUtility.FromJson<PlayerSaveData>(json);
                    if (loaded != null && loaded.ownedVehicleIds != null && loaded.ownedVehicleIds.Count > 0)
                    {
                        Data = loaded;
                        EnsureDefaults();
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ApexSaveSystem] Failed to load save, creating fresh profile: {ex.Message}");
            }

            Data = new PlayerSaveData();
            EnsureDefaults();
            Save();
        }

        public void ResetNewCareer()
        {
            Data = new PlayerSaveData();
            EnsureDefaults();
            Save();
            ApexEvents.RaiseCreditsChanged(Data.credits);
            ApexEvents.RaiseReputationChanged(Data.reputation);
        }

        private void EnsureDefaults()
        {
            if (Data.settings == null) Data.settings = new GraphicsSettingsData();
            if (Data.ownedVehicleIds == null || Data.ownedVehicleIds.Count == 0)
                Data.ownedVehicleIds = new List<string> { "khronos_concept", "kenney_sedan" };
            if (string.IsNullOrEmpty(Data.activeVehicleId) || !Data.ownedVehicleIds.Contains(Data.activeVehicleId))
                Data.activeVehicleId = Data.ownedVehicleIds[0];
            if (Data.vehicleCustomizations == null) Data.vehicleCustomizations = new List<VehicleCustomizationData>();
            if (Data.leaderboards == null) Data.leaderboards = new List<LeaderboardEntry>();

            foreach (var id in Data.ownedVehicleIds)
                GetOrCreateCustomization(id);
        }

        public VehicleCustomizationData GetOrCreateCustomization(string vehicleId)
        {
            for (int i = 0; i < Data.vehicleCustomizations.Count; i++)
            {
                if (Data.vehicleCustomizations[i].vehicleId == vehicleId)
                    return Data.vehicleCustomizations[i];
            }

            var created = new VehicleCustomizationData
            {
                vehicleId = vehicleId,
                paintIndex = vehicleId == "khronos_concept" ? 0 : 1,
                health = 100f,
                fuel = 100f
            };
            Data.vehicleCustomizations.Add(created);
            return created;
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(_savePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(_tempPath, json);
                if (File.Exists(_savePath))
                    File.Replace(_tempPath, _savePath, null);
                else
                    File.Move(_tempPath, _savePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ApexSaveSystem] Atomic save failed: {ex.Message}");
            }
        }

        public void RecordLeaderboard(string raceId, float timeSeconds, float driftScore, string vehicleId)
        {
            var existing = Data.leaderboards.Find(e => e.raceId == raceId);
            if (existing == null)
            {
                Data.leaderboards.Add(new LeaderboardEntry
                {
                    raceId = raceId,
                    driverName = Data.playerName,
                    bestTimeSeconds = timeSeconds,
                    bestDriftScore = driftScore,
                    vehicleId = vehicleId
                });
            }
            else
            {
                if (timeSeconds > 0f && (existing.bestTimeSeconds <= 0f || timeSeconds < existing.bestTimeSeconds))
                    existing.bestTimeSeconds = timeSeconds;
                if (driftScore > existing.bestDriftScore)
                    existing.bestDriftScore = driftScore;
                existing.vehicleId = vehicleId;
            }
            Save();
        }
    }
}
