// Upgraded from Infinity Horizon Racing GraphicsSettingsConfig (MIT License, Copyright 2026 v10042998-ops)
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ApexHorizon.Core;

namespace ApexHorizon.Environment
{
    public class GraphicsSettingsManager : MonoBehaviour
    {
        public ApexSaveSystem SaveSystem { get; private set; }
        public DynamicWeatherAndTimeSystem WeatherSystem { get; set; }

        public void Initialize(ApexSaveSystem saveSystem, DynamicWeatherAndTimeSystem weather)
        {
            SaveSystem = saveSystem;
            WeatherSystem = weather;
            ApplyCurrentSettings();
        }

        public void ApplyCurrentSettings()
        {
            if (SaveSystem?.Data?.settings == null) return;
            var s = SaveSystem.Data.settings;

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(Mathf.Clamp(s.qualityLevel, 0, maxQuality), true);
            QualitySettings.vSyncCount = s.vsync ? 1 : 0;
            AudioListener.volume = Mathf.Clamp01(s.masterVolume);

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = Mathf.Clamp(s.shadowDistance, 40, 300);
                urp.renderScale = Mathf.Clamp(s.renderScale, 0.6f, 1.25f);
            }

            if (WeatherSystem != null)
            {
                WeatherSystem.WetRoadReflectionsEnabled = s.wetRoadReflections;
            }

            // Scale selective Planar Reflections by Quality Preset (High/Ultra only)
            var planar = FindAnyObjectByType<ApexHorizon.Rendering.ApexPlanarReflection>();
            if (planar != null)
            {
                planar.EnabledForQuality = s.wetRoadReflections && s.qualityLevel >= 2;
                planar.TextureResolution = s.qualityLevel >= 3 ? 768 : 512;
            }
        }

        public void SetPreset(int presetIndex)
        {
            if (SaveSystem?.Data?.settings == null) return;
            var s = SaveSystem.Data.settings;
            s.qualityLevel = Mathf.Clamp(presetIndex, 0, 3);
            s.shadowDistance = presetIndex switch { 0 => 70, 1 => 120, 2 => 180, _ => 260 };
            s.renderScale = presetIndex switch { 0 => 0.75f, 1 => 0.9f, 2 => 1.0f, _ => 1.15f };
            s.wetRoadReflections = presetIndex >= 1;
            ApplyCurrentSettings();
            SaveSystem.Save();
            ApexEvents.RaiseNotification($"Graphics Preset: {GetPresetName(s.qualityLevel)}");
        }

        public static string GetPresetName(int idx) => idx switch
        {
            0 => "Low",
            1 => "Medium",
            2 => "High",
            _ => "Ultra"
        };
    }
}
