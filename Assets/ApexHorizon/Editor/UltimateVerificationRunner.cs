using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ApexHorizon.Core;
using ApexHorizon.Player;
using ApexHorizon.Vehicles;
using ApexHorizon.Empire;
using ApexHorizon.World;

namespace ApexHorizon.Editor
{
    /// <summary>
    /// Bakes On-Foot Player Character + Upgraded 3D Cockpit Hero Vehicles + Cloudy Sky into ApexHorizon_Main.unity,
    /// runs the complete Ultimate Verification Suite, captures 5 high-res screenshots, and builds the Windows x64 executable.
    /// </summary>
    public static class UltimateVerificationRunner
    {
        private const string MainScenePath = "Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity";
        private const string SkyMatPath = "Assets/ApexHorizon/Rendering/Materials/ApexAtmosphericSky.mat";

        [MenuItem("Apex Horizon/Run Ultimate Rebuild Verification & Build")]
        public static void RunAll()
        {
            Debug.Log("[UltimateRebuild] === STARTING ULTIMATE REBUILD BAKE, VERIFICATION & WINDOWS BUILD ===");
            int passed = 0;
            int total = 6;

            // 1. Open main scene & upgrade sky material
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyMatPath);
            if (skyMat != null)
            {
                if (skyMat.HasProperty("_CloudCoverage")) skyMat.SetFloat("_CloudCoverage", 0.36f);
                if (skyMat.HasProperty("_CloudBrightness")) skyMat.SetFloat("_CloudBrightness", 1.08f);
                if (skyMat.HasProperty("_ZenithColor")) skyMat.SetColor("_ZenithColor", new Color(0.14f, 0.38f, 0.80f));
                if (skyMat.HasProperty("_HorizonColor")) skyMat.SetColor("_HorizonColor", new Color(0.58f, 0.78f, 0.96f));
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
                AssetDatabase.SaveAssets();
            }

            // 2. Refresh Hero Vehicles at Dealership Plaza (with full 3D Cockpit + Side Mirrors + Real Wheels)
            foreach (var oldVc in UnityEngine.Object.FindObjectsByType<ApexVehicleController>())
            {
                if (oldVc != null) UnityEngine.Object.DestroyImmediate(oldVc.gameObject);
            }
            foreach (var oldPc in UnityEngine.Object.FindObjectsByType<ApexPlayerController>())
            {
                if (oldPc != null) UnityEngine.Object.DestroyImmediate(oldPc.gameObject);
            }

            // Parked hero vehicle #1: Khronos Concept right by Dealership Plaza
            Vector3 heroPos = new Vector3(48.0f, 0.20f, 29.5f);
            Quaternion heroRot = Quaternion.Euler(0f, 155f, 0f);
            var heroCust = new VehicleCustomizationData { vehicleId = "khronos_concept", paintIndex = 0, metallic = 0.82f, smoothness = 0.90f };
            var heroCar = ApexVehicleFactory.SpawnVehicle("khronos_concept", heroPos, heroRot, true, heroCust);
            heroCar.name = "Vehicle_khronos_concept_Player";
            var heroInput = heroCar.GetComponent<PlayerVehicleInputProvider>();
            if (heroInput != null) heroInput.InputEnabled = false; // starts parked until player enters!

            // Parked hero vehicle #2: Kenney Sedan Sports beside Dealership Plaza
            Vector3 car2Pos = new Vector3(40.2f, 0.20f, 30.8f);
            Quaternion car2Rot = Quaternion.Euler(0f, 168f, 0f);
            var car2Cust = new VehicleCustomizationData { vehicleId = "kenney_sedan_sports", paintIndex = 2, metallic = 0.78f, smoothness = 0.88f };
            var car2 = ApexVehicleFactory.SpawnVehicle("kenney_sedan_sports", car2Pos, car2Rot, true, car2Cust);
            car2.name = "Vehicle_kenney_sedan_sports_Parked";
            car2.IsPlayerVehicle = false;
            var car2Input = car2.GetComponent<PlayerVehicleInputProvider>();
            if (car2Input != null) car2Input.InputEnabled = false;

            // 3. Bake Playable Human Character ON FOOT at Dealership Plaza
            Vector3 playerPos = new Vector3(44.2f, 0.05f, 24.5f);
            Quaternion playerRot = Quaternion.Euler(0f, 22f, 0f);
            var playerChar = ApexPlayerCharacterBuilder.SpawnPlayerCharacter(playerPos, playerRot);

            // Configure Main Camera behind On-Foot Player looking toward Dealership & Hero Cars
            Camera mainCam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                mainCam.farClipPlane = 1800f;
                var camCtrl = mainCam.GetComponent<ApexCameraController>() ?? mainCam.gameObject.AddComponent<ApexCameraController>();
                camCtrl.PlayerCharacter = playerChar;
                camCtrl.TargetVehicle = heroCar;
                playerChar.CameraYaw = 22f;
                playerChar.CameraPitch = 11f;
                Quaternion orbit = Quaternion.Euler(11f, 22f, 0f);
                Vector3 focus = playerChar.ThirdPersonCameraTarget != null
                    ? playerChar.ThirdPersonCameraTarget.position
                    : playerChar.transform.position + Vector3.up * 1.45f;
                mainCam.transform.position = focus - orbit * Vector3.forward * 3.9f + Vector3.right * 0.45f;
                mainCam.transform.LookAt(focus + Vector3.forward * 2.2f);
            }

            // Ensure balanced daylight sun in saved scene
            Light sun = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.transform.rotation = Quaternion.Euler(42f, 145f, 0f);
                sun.color = new Color(1f, 0.97f, 0.92f);
                sun.intensity = 1.95f;
            }
            Shader.SetGlobalFloat("_ApexGlobalWetness", 0.08f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", 0f);
            Shader.SetGlobalFloat("_ApexGlobalNightFactor", 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            Debug.Log("[UltimateRebuild] Saved upgraded ApexHorizon_Main.unity with On-Foot Player Character + 2 Parked Hero Cars + 3D Cockpits + Cloudy Sky.");

            // === RENDER SCREENSHOT 1: ON-FOOT PLAYER AT DEALERSHIP ===
            string shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(shotDir);
            DynamicGI.UpdateEnvironment();

            RenderShot(mainCam, Path.Combine(shotDir, "ultimate_onfoot_dealership.png"), 1280, 720);

            // === TEST 1: ON-FOOT CHARACTER WALK, RUN, ANIMATION & 1ST/3RD CAMERA ===
            int charMeshes = playerChar.GetComponentsInChildren<MeshRenderer>(true).Length;
            Vector3 startP = playerChar.transform.position;
            for (int f = 0; f < 35; f++)
                playerChar.TickOnFootMovement(Vector2.up, true, 0.02f);
            float walkedDist = Vector3.Distance(startP, playerChar.transform.position);
            playerChar.SetFirstPersonMode(true);
            bool fpvOk = playerChar.FirstPersonMode;
            playerChar.SetFirstPersonMode(false);

            bool t1 = playerChar.IsOnFoot && charMeshes >= 15 && walkedDist > 1.8f && playerChar.MaxLegSwingObserved > 20f && fpvOk;
            Debug.Log($"[UltimateRebuild][Test 1 - On-Foot Character] {(t1 ? "PASS" : "FAIL")} | IsOnFoot={playerChar.IsOnFoot} | ArticulatedParts={charMeshes} | RunDist={walkedDist:F2}m | MaxLegSwing={playerChar.MaxLegSwingObserved:F1}deg | 1stPersonToggle={fpvOk}");
            if (t1) passed++;

            // === TEST 2: VEHICLE ENTRY & SAFE EXIT ===
            var cc = playerChar.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            playerChar.transform.position = heroCar.transform.position - heroCar.transform.right * 2.4f;
            if (cc != null) cc.enabled = true;
            playerChar.ScanNearbyVehicles();
            bool detected = playerChar.NearbyVehicle == heroCar;
            bool entered = playerChar.EnterVehicle(heroCar);
            bool inCarState = !playerChar.IsOnFoot && playerChar.CurrentVehicle == heroCar && heroInput.InputEnabled;
            bool exited = playerChar.ExitVehicle();
            float exitDist = Vector3.Distance(playerChar.transform.position, heroCar.transform.position);
            bool outCarState = playerChar.IsOnFoot && playerChar.CurrentVehicle == null && exitDist >= 1.5f && exitDist <= 4.0f;

            bool t2 = detected && entered && inCarState && exited && outCarState;
            Debug.Log($"[UltimateRebuild][Test 2 - Vehicle Entry/Exit] {(t2 ? "PASS" : "FAIL")} | Detected={detected} | Entered={entered} | InCarState={inCarState} | Exited={exited} | ExitDist={exitDist:F2}m");
            if (t2) passed++;

            // === TEST 3: FULL 3D COCKPIT, LIVE MIRRORS, 5 CAMERAS & REAL WHEELS ===
            playerChar.EnterVehicle(heroCar);
            // Move hero car onto main Downtown Avenue facing north for clean cockpit & driving shots
            heroCar.transform.SetPositionAndRotation(new Vector3(0f, 0.16f, -35f), Quaternion.identity);
            var camController = mainCam.GetComponent<ApexCameraController>();
            camController.SetViewMode(CameraViewMode.Cockpit);

            var cockpit = heroCar.CockpitController;
            bool mirrorsActive = cockpit != null
                && cockpit.RearMirrorCamera != null && cockpit.RearMirrorCamera.enabled
                && cockpit.LeftMirrorCamera != null && cockpit.LeftMirrorCamera.enabled
                && cockpit.RightMirrorCamera != null && cockpit.RightMirrorCamera.enabled;
            bool gaugesPresent = cockpit != null
                && cockpit.SteeringWheelPivot != null
                && cockpit.RpmNeedlePivot != null
                && cockpit.SpeedNeedlePivot != null
                && cockpit.SpeedDigitalText != null;

            int fallbackWheels = 0;
            foreach (var tf in heroCar.GetComponentsInChildren<Transform>(true))
                if (tf.name.Contains("FallbackTire")) fallbackWheels++;

            // Position camera at cockpit anchor, render mirrors first, then capture Cockpit FPV screenshot!
            if (heroCar.CockpitCameraAnchor != null)
                mainCam.transform.SetPositionAndRotation(heroCar.CockpitCameraAnchor.position, heroCar.CockpitCameraAnchor.rotation);
            mainCam.fieldOfView = 70f;
            if (cockpit != null)
            {
                if (cockpit.SpeedDigitalText != null) cockpit.SpeedDigitalText.text = "128";
                if (cockpit.GearDigitalText != null) cockpit.GearDigitalText.text = "G4";
                if (cockpit.SteeringWheelPivot != null) cockpit.SteeringWheelPivot.localRotation = Quaternion.Euler(0f, 0f, -18f);
                if (cockpit.RpmNeedlePivot != null) cockpit.RpmNeedlePivot.localRotation = Quaternion.Euler(0f, 0f, -25f);
                if (cockpit.SpeedNeedlePivot != null) cockpit.SpeedNeedlePivot.localRotation = Quaternion.Euler(0f, 0f, 10f);
                cockpit.RearMirrorCamera?.Render();
                cockpit.LeftMirrorCamera?.Render();
                cockpit.RightMirrorCamera?.Render();
            }
            RenderShot(mainCam, Path.Combine(shotDir, "ultimate_cockpit_fpv.png"), 1280, 720);

            // Verify all 5 driving camera modes exist
            int camModeCount = Enum.GetValues(typeof(CameraViewMode)).Length;
            bool t3 = mirrorsActive && gaugesPresent && fallbackWheels == 0 && camModeCount == 5;
            Debug.Log($"[UltimateRebuild][Test 3 - 3D Cockpit & 5 Cameras] {(t3 ? "PASS" : "FAIL")} | MirrorsActive={mirrorsActive} | Gauges={gaugesPresent} | DuplicateWheels={fallbackWheels} | CameraModes={camModeCount}");
            if (t3) passed++;

            // === RENDER SCREENSHOT 3: DRIVING CHASE VIEW IN DOWNTOWN ===
            camController.SetViewMode(CameraViewMode.Chase);
            mainCam.fieldOfView = 62f;
            mainCam.transform.position = heroCar.transform.position - heroCar.transform.forward * 6.4f + Vector3.up * 2.25f + heroCar.transform.right * 0.9f;
            mainCam.transform.LookAt(heroCar.transform.position + heroCar.transform.forward * 5.0f + Vector3.up * 0.95f);
            RenderShot(mainCam, Path.Combine(shotDir, "ultimate_driving_chase.png"), 1280, 720);

            // === RENDER SCREENSHOT 4: RAIN & WET ROAD PUDDLES ===
            Shader.SetGlobalFloat("_ApexGlobalWetness", 1.0f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", 0.85f);
            if (skyMat != null)
            {
                if (skyMat.HasProperty("_CloudCoverage")) skyMat.SetFloat("_CloudCoverage", 0.92f);
                if (skyMat.HasProperty("_CloudBrightness")) skyMat.SetFloat("_CloudBrightness", 0.68f);
                if (skyMat.HasProperty("_ZenithColor")) skyMat.SetColor("_ZenithColor", new Color(0.20f, 0.24f, 0.30f));
                if (skyMat.HasProperty("_HorizonColor")) skyMat.SetColor("_HorizonColor", new Color(0.42f, 0.47f, 0.54f));
            }
            if (sun != null) { sun.intensity = 1.05f; sun.color = new Color(0.84f, 0.88f, 0.95f); }
            DynamicGI.UpdateEnvironment();
            RenderShot(mainCam, Path.Combine(shotDir, "ultimate_rain_wet.png"), 1280, 720);

            // === RENDER SCREENSHOT 5: GOLDEN-HOUR SUNSET WITH CLOUDS ===
            Shader.SetGlobalFloat("_ApexGlobalWetness", 0.22f);
            Shader.SetGlobalFloat("_ApexGlobalRainIntensity", 0f);
            if (skyMat != null)
            {
                if (skyMat.HasProperty("_CloudCoverage")) skyMat.SetFloat("_CloudCoverage", 0.54f);
                if (skyMat.HasProperty("_CloudBrightness")) skyMat.SetFloat("_CloudBrightness", 1.05f);
                if (skyMat.HasProperty("_ZenithColor")) skyMat.SetColor("_ZenithColor", new Color(0.18f, 0.28f, 0.56f));
                if (skyMat.HasProperty("_HorizonColor")) skyMat.SetColor("_HorizonColor", new Color(0.88f, 0.62f, 0.40f));
            }
            if (sun != null) { sun.transform.rotation = Quaternion.Euler(14f, 168f, 0f); sun.intensity = 1.65f; sun.color = new Color(1.0f, 0.76f, 0.48f); }
            DynamicGI.UpdateEnvironment();
            RenderShot(mainCam, Path.Combine(shotDir, "ultimate_sunset.png"), 1280, 720);

            // Restore sky material to clear daytime defaults so saved project stays crisp
            if (skyMat != null)
            {
                if (skyMat.HasProperty("_CloudCoverage")) skyMat.SetFloat("_CloudCoverage", 0.36f);
                if (skyMat.HasProperty("_CloudBrightness")) skyMat.SetFloat("_CloudBrightness", 1.08f);
                if (skyMat.HasProperty("_ZenithColor")) skyMat.SetColor("_ZenithColor", new Color(0.14f, 0.38f, 0.80f));
                if (skyMat.HasProperty("_HorizonColor")) skyMat.SetColor("_HorizonColor", new Color(0.58f, 0.78f, 0.96f));
                EditorUtility.SetDirty(skyMat);
                AssetDatabase.SaveAssets();
            }

            // === TEST 4: ASSET REGISTRY & VEHICLE CATALOG ===
            var reg = ApexAssetRegistry.Load();
            bool hasCityAssets = reg != null && reg.BuildingLarge != null && reg.BuildingMedium != null && reg.BuildingSmall != null
                && reg.RoadStraight != null && reg.RoadCrossroad != null && reg.PetrolFuelPump != null;
            bool t4 = reg != null && reg.Vehicles.Count >= 16 && hasCityAssets
                && VehicleCatalog.All.Count >= 16 && CarEmpireManager.RimColorPalette.Length == 6;
            Debug.Log($"[UltimateRebuild][Test 4 - Registry & Empire] {(t4 ? "PASS" : "FAIL")} | Vehicles={reg?.Vehicles.Count} | CityAssetsLoaded={hasCityAssets} | RimFinishes={CarEmpireManager.RimColorPalette.Length}");
            if (t4) passed++;

            // === TEST 5: ALL 4 SCENES IN BUILD SETTINGS ===
            string[] buildScenes =
            {
                "Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity",
                "Assets/ApexHorizon/Scenes/District_Downtown.unity",
                "Assets/ApexHorizon/Scenes/District_Circuit.unity",
                "Assets/ApexHorizon/Scenes/District_Mountain.unity"
            };
            bool allScenesExist = true;
            foreach (var sp in buildScenes)
                if (!File.Exists(sp)) allScenesExist = false;
            bool t5 = allScenesExist;
            Debug.Log($"[UltimateRebuild][Test 5 - Multi-District Scenes] {(t5 ? "PASS" : "FAIL")} | ScenesCount={buildScenes.Length}");
            if (t5) passed++;

            // Re-open the clean saved ApexHorizon_Main.unity before building!
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            // === TEST 6: WINDOWS X64 STANDALONE BUILD ===
            string buildPath = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows", "ApexHorizon.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(buildPath));
            var buildOpts = new BuildPlayerOptions
            {
                scenes = buildScenes,
                locationPathName = buildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(buildOpts);
            bool t6 = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded && File.Exists(buildPath);
            Debug.Log($"[UltimateRebuild][Test 6 - Windows x64 Build] {(t6 ? "PASS" : "FAIL")} | Result={report.summary.result} | Errors={report.summary.totalErrors} | SizeMB={report.summary.totalSize / (1024f * 1024f):F1}");
            if (t6) passed++;

            Debug.Log($"[UltimateRebuild] === FINAL SUMMARY: {passed}/{total} PASSED ===");
            if (passed < total)
                EditorApplication.Exit(1);
        }

        private static void RenderShot(Camera cam, string outPath, int w, int h)
        {
            if (cam == null) return;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render(); // Warmup pass for URP RenderGraph / reflections
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = prev;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            Debug.Log($"[UltimateRebuild] Rendered screenshot: {outPath}");
        }
    }
}
