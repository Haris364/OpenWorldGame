// Ported & combined from raceGPS DayNightCycle.cpp (Apache 2.0, Copyright 2026 Lumen Helix Solutions)
// and Infinity Horizon Racing WeatherSystem.cs (MIT License, Copyright 2026 v10042998-ops).
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.AI;

namespace ApexHorizon.Environment
{
    public class DynamicWeatherAndTimeSystem : MonoBehaviour
    {
        [Header("Day / Night Cycle (raceGPS Port)")]
        [Range(0f, 24f)] public float TimeOfDayHours = 10.5f;
        public float DayLengthMinutes = 18f;
        public bool PauseTime = false;
        public Light SunLight;

        [Header("Weather & Wet Roads")]
        public WeatherType CurrentWeather = WeatherType.Clear;
        public Material RoadAsphaltMaterial;
        public bool WetRoadReflectionsEnabled = true;

        public ApexVehicleController PlayerVehicle { get; set; }
        public TrafficSystem TrafficSystem { get; set; }
        public List<Light> StreetLights { get; set; }

        public bool IsNight => TimeOfDayHours < 6.0f || TimeOfDayHours >= 19.5f;
        public float Wetness { get; private set; } // 0..1

        private ParticleSystem _rainParticles;
        private ReflectionProbe _reflectionProbe;
        private bool _lastNightState;

        public void Initialize(Light sun, Material roadMat, List<Light> streetLights)
        {
            SunLight = sun;
            RoadAsphaltMaterial = roadMat;
            StreetLights = streetLights;

            if (SunLight == null)
            {
                var sunObj = new GameObject("ApexSunLight");
                SunLight = sunObj.AddComponent<Light>();
                SunLight.type = LightType.Directional;
                SunLight.shadows = LightShadows.Soft;
                SunLight.shadowStrength = 0.85f;
            }

            CreateRainParticles();
            CreateWorldReflectionProbe();
            ApplyWeather(CurrentWeather);
            UpdateLighting();
        }

        private void CreateRainParticles()
        {
            var go = new GameObject("WeatherRainParticles");
            go.transform.SetParent(transform, false);
            _rainParticles = go.AddComponent<ParticleSystem>();
            var main = _rainParticles.main;
            main.maxParticles = 1800;
            main.startLifetime = 1.1f;
            main.startSpeed = 28f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.75f, 0.82f, 0.92f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = _rainParticles.emission;
            emission.rateOverTime = 0f;

            var shape = _rainParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(45f, 1f, 45f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _rainParticles.Play();
        }

        private void CreateWorldReflectionProbe()
        {
            var go = new GameObject("GlobalReflectionProbe");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 12f, 0f);
            _reflectionProbe = go.AddComponent<ReflectionProbe>();
            _reflectionProbe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            _reflectionProbe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            _reflectionProbe.size = new Vector3(3600f, 400f, 3600f);
            _reflectionProbe.intensity = 1.0f;
            _reflectionProbe.RenderProbe();
        }

        public void SetTimeOfDay(float hours)
        {
            TimeOfDayHours = Mathf.Repeat(hours, 24f);
            UpdateLighting();
        }

        public void ApplyWeather(WeatherType weather)
        {
            CurrentWeather = weather;
            if (_rainParticles != null)
            {
                var emission = _rainParticles.emission;
                emission.rateOverTime = weather switch
                {
                    WeatherType.Rainy => 750f,
                    WeatherType.Stormy => 1450f,
                    _ => 0f
                };
            }

            RenderSettings.fog = weather == WeatherType.Foggy || weather == WeatherType.Stormy || weather == WeatherType.Rainy;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = weather switch
            {
                WeatherType.Foggy => 0.0055f,
                WeatherType.Stormy => 0.0032f,
                WeatherType.Rainy => 0.0016f,
                _ => 0.00045f
            };

            ApexEvents.RaiseWeatherChanged(weather);
            if (_reflectionProbe != null) _reflectionProbe.RenderProbe();
        }

        private void Update()
        {
            if (!PauseTime)
            {
                float realSecPerDay = Mathf.Max(60f, DayLengthMinutes * 60f);
                TimeOfDayHours = Mathf.Repeat(TimeOfDayHours + (24f / realSecPerDay) * Time.deltaTime, 24f);
            }

            float targetWetness = (CurrentWeather == WeatherType.Rainy || CurrentWeather == WeatherType.Stormy) ? 1f : 0f;
            Wetness = Mathf.MoveTowards(Wetness, targetWetness, Time.deltaTime * 0.15f);

            // Wet road PBR smoothness, global shader wetness/ripples & tire grip physics
            if (RoadAsphaltMaterial != null && RoadAsphaltMaterial.HasProperty("_Smoothness"))
            {
                float smooth = WetRoadReflectionsEnabled ? Mathf.Lerp(0.25f, 0.88f, Wetness) : 0.25f;
                RoadAsphaltMaterial.SetFloat("_Smoothness", smooth);
            }

            float rainIntensity = CurrentWeather == WeatherType.Stormy ? 1.0f : (CurrentWeather == WeatherType.Rainy ? 0.72f : 0f);
            Shader.SetGlobalFloat("_ApexGlobalWetness", WetRoadReflectionsEnabled ? Wetness : 0f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", rainIntensity);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", IsNight ? 1.0f : Mathf.Clamp01(1f - Mathf.Abs(TimeOfDayHours - 19f) * 0.45f) * 0.35f);

            if (PlayerVehicle != null)
            {
                PlayerVehicle.SurfaceGripMultiplier = Mathf.Lerp(1.0f, 0.78f, Wetness);
            }

            // Keep rain cloud centered above active camera
            if (_rainParticles != null && Camera.main != null)
            {
                Vector3 c = Camera.main.transform.position;
                _rainParticles.transform.position = new Vector3(c.x, c.y + 22f, c.z);
            }

            UpdateLighting();
        }

        // Ported from raceGPS DayNightCycle.cpp (Apache 2.0)
        private void UpdateLighting()
        {
            if (SunLight == null) return;

            float dayProgress = TimeOfDayHours / 24f;
            float sunAngle = (dayProgress - 0.25f) * 360f; // Sunrise at 06:00
            float elevation = Mathf.Sin(sunAngle * Mathf.Deg2Rad) * 80f;

            bool night = IsNight;
            if (night)
            {
                // raceGPS moon-floor lighting keeps night readable & atmospheric
                SunLight.transform.rotation = Quaternion.Euler(46f, 35f, 0f);
                SunLight.color = new Color(0.66f, 0.78f, 1.0f);
                SunLight.intensity = 0.55f;
            }
            else
            {
                SunLight.transform.rotation = Quaternion.Euler(Mathf.Max(6f, elevation), sunAngle + 90f, 0f);
                float sunsetFactor = Mathf.Clamp01(1f - Mathf.Abs(elevation) / 22f);
                Color dayTint = new Color(1f, 0.98f, 0.94f);
                Color sunsetTint = new Color(1f, 0.64f, 0.34f);
                SunLight.color = Color.Lerp(dayTint, sunsetTint, sunsetFactor);
                float weatherDim = CurrentWeather == WeatherType.Stormy ? 0.45f : (CurrentWeather == WeatherType.Rainy || CurrentWeather == WeatherType.Cloudy ? 0.68f : 1.0f);
                SunLight.intensity = Mathf.Lerp(1.1f, 2.2f, Mathf.Clamp01(elevation / 55f)) * weatherDim;
            }

            Color skyColor = EvaluateSkyColor(TimeOfDayHours);
            if (CurrentWeather == WeatherType.Stormy || CurrentWeather == WeatherType.Rainy)
                skyColor = Color.Lerp(skyColor, new Color(0.24f, 0.28f, 0.34f), 0.55f);

            RenderSettings.ambientLight = skyColor * (night ? 0.45f : 0.75f);
            RenderSettings.fogColor = skyColor;

            // Drive procedural Atmospheric Skybox material if assigned
            var skyMat = RenderSettings.skybox;
            if (skyMat != null && skyMat.HasProperty("_ZenithColor"))
            {
                Color zenith = night ? new Color(0.02f, 0.04f, 0.11f) : Color.Lerp(skyColor * 0.48f, new Color(0.14f, 0.38f, 0.82f), 0.65f);
                if (CurrentWeather == WeatherType.Rainy || CurrentWeather == WeatherType.Stormy)
                    zenith = Color.Lerp(zenith, new Color(0.24f, 0.28f, 0.35f), 0.62f);
                skyMat.SetColor("_ZenithColor", zenith);
                skyMat.SetColor("_HorizonColor", skyColor);
                skyMat.SetFloat("_NightStars", night && CurrentWeather == WeatherType.Clear ? 0.85f : 0f);
                if (skyMat.HasProperty("_CloudCoverage"))
                {
                    float cov = CurrentWeather switch
                    {
                        WeatherType.Clear => 0.34f,
                        WeatherType.Cloudy => 0.72f,
                        WeatherType.Rainy => 0.88f,
                        WeatherType.Stormy => 0.96f,
                        WeatherType.Foggy => 0.55f,
                        _ => 0.36f
                    };
                    skyMat.SetFloat("_CloudCoverage", cov);
                }
                if (skyMat.HasProperty("_CloudBrightness"))
                {
                    float bright = night ? 0.28f : (CurrentWeather == WeatherType.Stormy ? 0.55f : (CurrentWeather == WeatherType.Rainy ? 0.72f : 1.08f));
                    skyMat.SetFloat("_CloudBrightness", bright);
                }
                if (Camera.main != null) Camera.main.clearFlags = CameraClearFlags.Skybox;
            }
            else if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = skyColor;
            }

            if (night != _lastNightState)
            {
                _lastNightState = night;
                if (StreetLights != null)
                {
                    foreach (var l in StreetLights)
                        if (l != null) l.enabled = night;
                }
                if (PlayerVehicle != null) PlayerVehicle.SetHeadlights(night);
                TrafficSystem?.SetNightSchedule(night);
            }
        }

        private static Color EvaluateSkyColor(float hour)
        {
            if (hour >= 6f && hour < 8f)
                return Color.Lerp(new Color(0.08f, 0.11f, 0.24f), new Color(0.84f, 0.62f, 0.44f), (hour - 6f) / 2f);
            if (hour >= 8f && hour < 10f)
                return Color.Lerp(new Color(0.84f, 0.62f, 0.44f), new Color(0.56f, 0.76f, 0.96f), (hour - 8f) / 2f);
            if (hour >= 10f && hour < 16f)
                return new Color(0.56f, 0.76f, 0.96f);
            if (hour >= 16f && hour < 18f)
                return Color.Lerp(new Color(0.56f, 0.76f, 0.96f), new Color(0.86f, 0.60f, 0.38f), (hour - 16f) / 2f);
            if (hour >= 18f && hour < 20f)
                return Color.Lerp(new Color(0.86f, 0.60f, 0.38f), new Color(0.05f, 0.08f, 0.18f), (hour - 18f) / 2f);
            return new Color(0.05f, 0.08f, 0.18f);
        }

        public string GetFormattedTime()
        {
            int h = Mathf.FloorToInt(TimeOfDayHours);
            int m = Mathf.FloorToInt((TimeOfDayHours - h) * 60f);
            return $"{h:00}:{m:00}";
        }
    }
}
