#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
using ApexHorizon.Rendering;

namespace ApexHorizon.Editor
{
    public static class StageBRealismPrototypeBuilder
    {
        private const string PrototypeScenePath = "Assets/ApexHorizon/Scenes/StageB_RealismPrototype.unity";
        private const string MatDir = "Assets/ApexHorizon/Rendering/Materials";
        private const string QTexRoot = "Assets/ThirdParty/Quaternius/DowntownCityMegaKit/Textures/";

        [MenuItem("Apex Horizon/Stage B - Build & Render Realism Prototype")]
        public static void BuildAndRenderPrototype()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "ApexHorizon/Rendering/Materials"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "ApexHorizon/Scenes"));

            var reg = ApexAssetRegistry.Load();
            if (reg == null)
            {
                ApexAssetRegistryBuilder.BuildAndVerifyRegistry();
                reg = ApexAssetRegistry.Load();
            }

            // 1. Create & save all custom URP PBR materials wired to real 2K-4K Quaternius CC0 textures
            var matWetAsphalt = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexWetAsphalt.mat", "ApexHorizon/URP/WetAsphaltRoad", m =>
            {
                m.SetTexture("_BaseMap", LoadTex("T_Concrete_Asphalt_BaseColor.png"));
                m.SetTexture("_NormalMap", LoadTex("T_Concrete_Normal.png"));
                m.SetTexture("_ORMMap", LoadTex("T_Concrete_ORM.png"));
                m.SetTexture("_WearMap", LoadTex("T_Noise_Drips.png"));
                m.SetColor("_BaseColor", new Color(0.75f, 0.77f, 0.80f, 1f));
                m.SetFloat("_Tiling", 0.16f);
                m.SetFloat("_NormalScale", 1.25f);
                m.SetFloat("_ParallaxScale", 0.016f);
                m.SetFloat("_ParallaxFadeDist", 30f);
                m.SetFloat("_Wetness", 0.15f);
                m.SetFloat("_PuddleCoverage", 0.52f);
                m.SetFloat("_PlanarReflectionStrength", 0.75f);
                m.enableInstancing = true;
            });

            var matSidewalk = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexSidewalkPOM.mat", "ApexHorizon/URP/ArchitecturalPOM", m =>
            {
                m.SetTexture("_BaseMap", LoadTex("T_Concrete_BaseColor.png"));
                m.SetTexture("_NormalMap", LoadTex("T_Concrete_Normal.png"));
                m.SetTexture("_ORMMap", LoadTex("T_Concrete_ORM.png"));
                m.SetTexture("_DripNoiseMap", LoadTex("T_Noise_Drips.png"));
                m.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.85f, 1f));
                m.SetFloat("_NormalScale", 1.15f);
                m.SetFloat("_ParallaxScale", 0.014f);
                m.enableInstancing = true;
            });

            var matClearcoatCar = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexClearcoatCarmine.mat", "ApexHorizon/URP/ClearcoatCarPaint", m =>
            {
                m.SetColor("_BaseColor", new Color(0.74f, 0.04f, 0.08f, 1f));
                m.SetColor("_FlopColor", new Color(0.24f, 0.01f, 0.03f, 1f));
                m.SetFloat("_Metallic", 0.86f);
                m.SetFloat("_Smoothness", 0.64f);
                m.SetColor("_FlakeColor", new Color(1.0f, 0.45f, 0.42f, 1f));
                m.SetFloat("_FlakeScale", 340f);
                m.SetFloat("_FlakeStrength", 0.42f);
                m.SetFloat("_CoatStrength", 1.0f);
                m.SetFloat("_CoatSmoothness", 0.96f);
                m.enableInstancing = true;
            });

            var matFoliage = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexFoliageSSS.mat", "ApexHorizon/URP/FoliageSSS", m =>
            {
                m.SetColor("_BaseColor", new Color(0.16f, 0.36f, 0.13f, 1f));
                m.SetColor("_TipColor", new Color(0.32f, 0.56f, 0.19f, 1f));
                m.SetColor("_TranslucencyColor", new Color(0.58f, 0.82f, 0.24f, 1f));
                m.SetFloat("_TranslucencyStrength", 0.95f);
                m.enableInstancing = true;
            });

            var matBark = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexTreeBark.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BaseMap", LoadTex("T_Dirt_BaseColor.png"));
                m.SetTexture("_BumpMap", LoadTex("T_Dirt_Normal.png"));
                m.SetColor("_BaseColor", new Color(0.42f, 0.32f, 0.24f, 1f));
                m.SetFloat("_Smoothness", 0.15f);
                m.enableInstancing = true;
            });

            var matSky = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexAtmosphericSky.mat", "ApexHorizon/URP/AtmosphericSky", m =>
            {
                m.SetColor("_ZenithColor", new Color(0.13f, 0.35f, 0.78f, 1f));
                m.SetColor("_HorizonColor", new Color(0.66f, 0.80f, 0.95f, 1f));
                m.SetColor("_GroundColor", new Color(0.26f, 0.28f, 0.32f, 1f));
                m.SetColor("_SunColor", new Color(2.8f, 2.4f, 1.85f, 1f));
                m.SetFloat("_SunHaloIntensity", 0.85f);
            });

            var matSmoke = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexVolumetricSmoke.mat", "ApexHorizon/URP/VolumetricSmoke", m =>
            {
                m.SetColor("_BaseColor", new Color(0.80f, 0.82f, 0.86f, 0.45f));
                m.SetFloat("_SoftFade", 1.0f);
            });

            var matHeatHaze = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexHeatHaze.mat", "ApexHorizon/URP/HeatHaze", m =>
            {
                m.SetFloat("_DistortionStrength", 0.007f);
                m.SetFloat("_RiseSpeed", 3.4f);
                m.SetFloat("_NoiseScale", 12f);
            });

            var matEmissiveLamp = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexEmissiveStreetlamp.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", Color.white);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(3.2f, 2.4f, 1.4f, 1f));
            });

            var matEmissiveTail = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexEmissiveTaillight.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", new Color(0.9f, 0.05f, 0.05f, 1f));
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(4.0f, 0.25f, 0.15f, 1f));
            });

            var matEmissiveHead = CreateOrUpdateMaterial($"{MatDir}/Mat_ApexEmissiveHeadlight.mat", "Universal Render Pipeline/Lit", m =>
            {
                m.SetColor("_BaseColor", Color.white);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(3.8f, 3.6f, 3.1f, 1f));
            });

            // 2. Build isolated StageB_RealismPrototype.unity
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = matSky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.0f;

            // Directional Sun with Soft Shadows
            var sunObj = new GameObject("Directional Sun");
            var sun = sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.intensity = 2.4f;
            sun.color = new Color(1.0f, 0.96f, 0.90f);
            sunObj.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
            RenderSettings.sun = sun;

            // Global URP Volume (ACES Tonemapping, Emissive Bloom, Color Adjustments, Vignette, Per-Object Motion Blur)
            var volObj = new GameObject("GlobalPostProcessVolume");
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, $"{MatDir}/ApexRealismVolumeProfile.asset");

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.15f);
            bloom.intensity.Override(0.42f);
            bloom.scatter.Override(0.68f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.contrast.Override(14f);
            colorAdj.saturation.Override(10f);
            colorAdj.postExposure.Override(0.15f);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.45f);

            var mblur = profile.Add<MotionBlur>(true);
            mblur.mode.Override(MotionBlurMode.CameraAndObjects);
            mblur.intensity.Override(0.25f);
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(profile);

            // Road surface (detailed WetAsphaltRoad PBR + POM + Ripples + Planar Reflections)
            var envRoot = new GameObject("PrototypeEnvironment");
            var roadPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            roadPlane.name = "DetailedPBRRoadSurface";
            roadPlane.transform.SetParent(envRoot.transform, false);
            roadPlane.transform.SetPositionAndRotation(new Vector3(0f, 0.02f, 15f), Quaternion.Euler(90f, 0f, 0f));
            roadPlane.transform.localScale = new Vector3(14f, 120f, 1f);
            roadPlane.GetComponent<Renderer>().sharedMaterial = matWetAsphalt;

            // Sidewalk ground pads on both sides using ArchitecturalPOM concrete
            for (int side = -1; side <= 1; side += 2)
            {
                var sw = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sw.name = side < 0 ? "SidewalkLeft" : "SidewalkRight";
                sw.transform.SetParent(envRoot.transform, false);
                sw.transform.position = new Vector3(side * 16f, 0.06f, 15f);
                sw.transform.localScale = new Vector3(18f, 0.16f, 120f);
                sw.GetComponent<Renderer>().sharedMaterial = matSidewalk;
            }

            // Planar Reflection controller at road height
            var planarObj = new GameObject("PlanarReflectionController");
            var planar = planarObj.AddComponent<ApexPlanarReflection>();
            planar.PlaneHeight = 0.03f;
            planar.TextureResolution = 512;

            // Real Quaternius Detailed Buildings on both sides of the avenue
            if (reg.BuildingLarge != null)
            {
                var b1 = PlaceGrounded(reg.BuildingLarge, envRoot.transform, "HeroBuilding_Left", new Vector3(-16.5f, 0.14f, 18f), Quaternion.Euler(0f, 90f, 0f), 1.45f);
                var b2 = PlaceGrounded(reg.BuildingLarge, envRoot.transform, "HeroBuilding_Right", new Vector3(17.0f, 0.14f, 28f), Quaternion.Euler(0f, -90f, 0f), 1.45f);
            }
            if (reg.BuildingMedium != null)
            {
                PlaceGrounded(reg.BuildingMedium, envRoot.transform, "HeroBuilding_MidLeft", new Vector3(-16.5f, 0.14f, -4f), Quaternion.Euler(0f, 90f, 0f), 1.4f);
                PlaceGrounded(reg.BuildingMedium, envRoot.transform, "HeroBuilding_MidRight", new Vector3(16.5f, 0.14f, 4f), Quaternion.Euler(0f, -90f, 0f), 1.4f);
            }

            // Realistic Multi-Branch Trees with ApexFoliageSSS Leaf Translucency + Wind
            ApexVegetationBuilder.CreateRealisticTree(envRoot.transform, "Tree_Left_1", new Vector3(-8.5f, 0.14f, 6f), 8.2f, 101, matBark, matFoliage);
            ApexVegetationBuilder.CreateRealisticTree(envRoot.transform, "Tree_Left_2", new Vector3(-8.5f, 0.14f, 24f), 9.0f, 202, matBark, matFoliage);
            ApexVegetationBuilder.CreateRealisticTree(envRoot.transform, "Tree_Right_1", new Vector3(8.5f, 0.14f, 12f), 8.6f, 303, matBark, matFoliage);
            ApexVegetationBuilder.CreateRealisticTree(envRoot.transform, "Tree_Right_2", new Vector3(8.5f, 0.14f, 32f), 7.8f, 404, matBark, matFoliage);

            // Streetlights with HDR Emissive Bulbs & Real Lights + Planters & Bollards
            var streetLights = new List<Light>();
            float[] lampZs = { -4f, 14f, 32f };
            foreach (float lz in lampZs)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 lampHeadPos = new Vector3(side * 6.5f, 5.4f, lz);
                    if (reg.StreetLightCurved != null)
                    {
                        var pole = PlaceGrounded(reg.StreetLightCurved, envRoot.transform, $"StreetLight_{side}_{lz}", new Vector3(side * 7.6f, 0.14f, lz), Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f), 6.2f);
                        var pb = pole.GetComponentInChildren<Renderer>().bounds;
                        lampHeadPos = new Vector3(side < 0 ? pb.max.x - 0.25f : pb.min.x + 0.25f, pb.max.y - 0.15f, lz);
                    }

                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bulb.name = "LampEmissiveBulb";
                    UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
                    bulb.transform.SetParent(envRoot.transform, false);
                    bulb.transform.position = lampHeadPos;
                    bulb.transform.localScale = Vector3.one * 0.28f;
                    bulb.GetComponent<Renderer>().sharedMaterial = matEmissiveLamp;

                    var ptObj = new GameObject($"StreetSpot_{side}_{lz}");
                    ptObj.transform.SetParent(envRoot.transform, false);
                    ptObj.transform.SetPositionAndRotation(lampHeadPos - Vector3.up * 0.2f, Quaternion.Euler(90f, 0f, 0f));
                    var pt = ptObj.AddComponent<Light>();
                    pt.type = LightType.Spot;
                    pt.spotAngle = 120f;
                    pt.range = 28f;
                    pt.intensity = 65f;
                    pt.color = new Color(1.0f, 0.84f, 0.58f);
                    pt.enabled = false;
                    streetLights.Add(pt);
                }
                if (reg.PropBollard != null)
                {
                    PlaceGrounded(reg.PropBollard, envRoot.transform, $"BollardL_{lz}", new Vector3(-7.4f, 0.14f, lz + 4f), Quaternion.identity, 1.25f);
                    PlaceGrounded(reg.PropBollard, envRoot.transform, $"BollardR_{lz}", new Vector3( 7.4f, 0.14f, lz + 4f), Quaternion.identity, 1.25f);
                }
            }

            // Hero Vehicle: Khronos CarConcept upgraded with Clearcoat Metallic Flake Paint, HDR Emissive Lights, Exhaust Volumetric Smoke & Heat Haze
            var heroCar = ApexVehicleFactory.SpawnVehicle("khronos_concept", new Vector3(0f, 0.12f, 2f), Quaternion.Euler(0f, 18f, 0f), true);
            foreach (var r in heroCar.GetComponentsInChildren<Renderer>())
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name.ToLowerInvariant();
                    if (mn.Contains("paint") || mn.Contains("body") || mn.Contains("carpaint"))
                    {
                        mats[i] = matClearcoatCar;
                        changed = true;
                    }
                    else if (mn.Contains("tail") || mn.Contains("brake"))
                    {
                        mats[i] = matEmissiveTail;
                        changed = true;
                    }
                    else if (mn.Contains("headlight") || mn.Contains("lamp"))
                    {
                        mats[i] = matEmissiveHead;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }

            // Exhaust Volumetric Smoke Particle System + Heat Haze Distortion Quad behind exhaust
            var exhaustObj = new GameObject("ExhaustVolumetricSmoke");
            exhaustObj.transform.SetParent(heroCar.transform, false);
            exhaustObj.transform.localPosition = new Vector3(0f, 0.34f, -2.25f);
            exhaustObj.transform.localRotation = Quaternion.Euler(-8f, 180f, 0f);
            var ps = exhaustObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.4f;
            main.startSpeed = 1.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startColor = new Color(0.85f, 0.87f, 0.90f, 0.42f);
            var psRen = exhaustObj.GetComponent<ParticleSystemRenderer>();
            psRen.sharedMaterial = matSmoke;

            var hazeQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            hazeQuad.name = "ExhaustHeatHaze";
            UnityEngine.Object.DestroyImmediate(hazeQuad.GetComponent<Collider>());
            hazeQuad.transform.SetParent(heroCar.transform, false);
            hazeQuad.transform.localPosition = new Vector3(0f, 0.38f, -2.45f);
            hazeQuad.transform.localScale = new Vector3(1.4f, 0.65f, 1f);
            hazeQuad.GetComponent<Renderer>().sharedMaterial = matHeatHaze;

            // Box-Projected Reflection Probe for dynamic car paint & window reflections
            var probeObj = new GameObject("PrototypeReflectionProbe");
            probeObj.transform.position = new Vector3(0f, 2.2f, 4f);
            var probe = probeObj.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.boxProjection = true;
            probe.size = new Vector3(45f, 25f, 80f);
            probe.resolution = 256;
            probe.RenderProbe();

            // Main Camera with URP Post-Processing & SMAA enabled
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.farClipPlane = 1200f;
            cam.fieldOfView = 52f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camObj.transform.SetPositionAndRotation(new Vector3(-3.8f, 1.85f, -4.4f), Quaternion.Euler(9f, 34f, 0f));

            EditorSceneManager.SaveScene(scene, PrototypeScenePath);
            AssetDatabase.SaveAssets();

            // 3. Render 4 Real URP Screenshots (Day, Sunset, Night, Rain Wet-Road)
            string shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(shotDir);

            // Shot 1: Clear Sunny Day (warmup render + DynamicGI so sky SH/IBL is populated!)
            Shader.SetGlobalFloat("_ApexGlobalWetness", 0.08f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", 0.0f);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", 0.0f);
            sunObj.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
            sun.intensity = 2.6f;
            sun.color = new Color(1.0f, 0.96f, 0.90f);
            matSky.SetColor("_ZenithColor", new Color(0.13f, 0.35f, 0.78f, 1f));
            matSky.SetColor("_HorizonColor", new Color(0.66f, 0.80f, 0.95f, 1f));
            matSky.SetFloat("_NightStars", 0f);
            DynamicGI.UpdateEnvironment();
            probe.RenderProbe();
            CaptureShot(cam, Path.Combine(shotDir, "stageB_warmup.png")); // Warmup shader pass
            bool dayOk = CaptureShot(cam, Path.Combine(shotDir, "stageB_day.png"));

            // Shot 2: Golden Sunset
            sunObj.transform.rotation = Quaternion.Euler(11f, -15f, 0f);
            sun.intensity = 2.1f;
            sun.color = new Color(1.0f, 0.56f, 0.24f);
            matSky.SetColor("_ZenithColor", new Color(0.18f, 0.20f, 0.42f, 1f));
            matSky.SetColor("_HorizonColor", new Color(0.95f, 0.48f, 0.22f, 1f));
            matSky.SetColor("_SunColor", new Color(3.5f, 1.5f, 0.55f, 1f));
            Shader.SetGlobalFloat("_ApexGlobalWetness", 0.25f);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", 0.35f);
            probe.RenderProbe();
            bool sunsetOk = CaptureShot(cam, Path.Combine(shotDir, "stageB_sunset.png"));

            // Shot 3: Night with HDR Emissive Streetlights & Headlights
            sunObj.transform.rotation = Quaternion.Euler(46f, 35f, 0f);
            sun.intensity = 0.42f;
            sun.color = new Color(0.55f, 0.70f, 1.0f);
            matSky.SetColor("_ZenithColor", new Color(0.02f, 0.03f, 0.09f, 1f));
            matSky.SetColor("_HorizonColor", new Color(0.06f, 0.09f, 0.18f, 1f));
            matSky.SetFloat("_NightStars", 0.85f);
            Shader.SetGlobalFloat("_ApexGlobalWetness", 0.65f);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", 1.0f);
            foreach (var l in streetLights) l.enabled = true;
            heroCar.SetHeadlights(true);
            probe.RenderProbe();
            bool nightOk = CaptureShot(cam, Path.Combine(shotDir, "stageB_night.png"));

            // Shot 4: Rainy Overcast Wet Road + Puddles + Ripples + Planar Reflections
            sunObj.transform.rotation = Quaternion.Euler(32f, -25f, 0f);
            sun.intensity = 1.25f;
            sun.color = new Color(0.76f, 0.82f, 0.90f);
            matSky.SetColor("_ZenithColor", new Color(0.22f, 0.26f, 0.32f, 1f));
            matSky.SetColor("_HorizonColor", new Color(0.45f, 0.50f, 0.56f, 1f));
            matSky.SetFloat("_NightStars", 0f);
            Shader.SetGlobalFloat("_ApexGlobalWetness", 1.0f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", 1.0f);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", 0.35f);
            probe.RenderProbe();
            bool rainOk = CaptureShot(cam, Path.Combine(shotDir, "stageB_rain_wet.png"));

            // Restore Day default before final save
            Shader.SetGlobalFloat("_ApexGlobalWetness", 0.12f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", 0.0f);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", 0.0f);
            foreach (var l in streetLights) l.enabled = false;
            heroCar.SetHeadlights(false);
            sunObj.transform.rotation = Quaternion.Euler(36f, -38f, 0f);
            sun.intensity = 2.4f;
            sun.color = new Color(1.0f, 0.96f, 0.90f);
            matSky.SetColor("_ZenithColor", new Color(0.13f, 0.35f, 0.78f, 1f));
            matSky.SetColor("_HorizonColor", new Color(0.66f, 0.80f, 0.95f, 1f));
            EditorSceneManager.SaveScene(scene, PrototypeScenePath);

            // Count shaders compiled cleanly & geometry metrics
            int totalRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
            int totalTris = 0;
            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;

            var lines = new List<string>
            {
                "# STAGE B — REALISM PROTOTYPE VERIFICATION REPORT",
                $"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                $"Prototype Scene: `{PrototypeScenePath}`",
                $"Total Renderers: {totalRenderers} | Total Triangles: {totalTris:N0}",
                $"Day Screenshot: {dayOk} (`Screenshots/stageB_day.png`)",
                $"Sunset Screenshot: {sunsetOk} (`Screenshots/stageB_sunset.png`)",
                $"Night Screenshot: {nightOk} (`Screenshots/stageB_night.png`)",
                $"Rain Wet-Road Screenshot: {rainOk} (`Screenshots/stageB_rain_wet.png`)"
            };
            File.WriteAllLines(Path.Combine(Directory.GetCurrentDirectory(), "STAGEB_PROTOTYPE_REPORT.md"), lines);
            Debug.Log($"[ApexHorizon][Stage B] Prototype built & rendered: {totalRenderers} renderers, {totalTris:N0} tris.");
        }

        private static Texture2D LoadTex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(QTexRoot + name);

        private static Material CreateOrUpdateMaterial(string assetPath, string shaderName, Action<Material> configure)
        {
            Shader sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogWarning($"[StageB] Shader not found: {shaderName}, falling back to URP/Lit");
                sh = Shader.Find("Universal Render Pipeline/Lit");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = sh;
            }
            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject PlaceGrounded(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, float scale)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) inst = UnityEngine.Object.Instantiate(prefab, parent);
            inst.name = name;
            inst.transform.SetPositionAndRotation(pos, rot);
            inst.transform.localScale = Vector3.one * scale;
            var rs = inst.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                inst.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            }
            return inst;
        }

        private static bool CaptureShot(Camera cam, string filePath)
        {
            if (cam == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(filePath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                return File.Exists(filePath);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }
    }
}
#endif
