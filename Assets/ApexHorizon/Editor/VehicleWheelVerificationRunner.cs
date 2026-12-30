#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;

namespace ApexHorizon.Editor
{
    public static class VehicleWheelVerificationRunner
    {
        private const string MainScenePath = "Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity";

        [MenuItem("Apex Horizon/Step 3 - Rebuild Player Wheels & Run 3-Vehicle Verification")]
        public static void RunThreeVehicleVerification()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            // 1. Replace ONLY the baked player vehicle in ApexHorizon_Main.unity with the rebuilt real-wheel khronos_concept
            var oldPlayer = GameObject.Find("Vehicle_khronos_concept_Player");
            Vector3 spawnPos = oldPlayer != null ? oldPlayer.transform.position : new Vector3(0f, 0.25f, -40f);
            Quaternion spawnRot = oldPlayer != null ? oldPlayer.transform.rotation : Quaternion.identity;
            if (oldPlayer != null) UnityEngine.Object.DestroyImmediate(oldPlayer);

            var rebuiltPlayer = ApexVehicleFactory.SpawnVehicle("khronos_concept", new Vector3(spawnPos.x, 0.22f, spawnPos.z), spawnRot, true);
            var camCtrl = UnityEngine.Object.FindAnyObjectByType<ApexCameraController>();
            if (camCtrl != null) camCtrl.TargetVehicle = rebuiltPlayer;

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MainScenePath);
            AssetDatabase.SaveAssets();

            // 2. Test all 3 required vehicles: khronos_concept, kenney_sedan_sports, kenney_suv
            string[] testIds = { "khronos_concept", "kenney_sedan_sports", "kenney_suv" };
            string shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(shotDir);

            var report = new List<string>
            {
                "# STEP 3 — 3-VEHICLE WHEEL & PHYSICS VERIFICATION REPORT",
                $"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                $"Unity Version: {Application.unityVersion}",
                ""
            };

            int totalPassed = 0, totalFailed = 0;

            foreach (string vid in testIds)
            {
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                var existing = GameObject.Find("Vehicle_khronos_concept_Player");
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

                var car = ApexVehicleFactory.SpawnVehicle(vid, new Vector3(0f, 0.25f, -40f), Quaternion.identity, true);
                report.Add($"## Vehicle: `{vid}`");

                void Check(string label, bool ok, string detail)
                {
                    if (ok) { totalPassed++; report.Add($"- [PASS] **{label}**: {detail}"); }
                    else { totalFailed++; report.Add($"- [FAIL] **{label}**: {detail}"); }
                }

                // A. Zero duplicate primitive wheels + exactly 4 real imported wheel hubs & spin pivots
                int fallbackCount = 0;
                foreach (var t in car.GetComponentsInChildren<Transform>(true))
                    if (t.name.Contains("FallbackTire") || t.name.Contains("FallbackRim") || t.name == "WheelVisual_0")
                        fallbackCount++;

                int populatedSpinPivots = 0;
                for (int i = 0; i < 4; i++)
                    if (car.WheelHubs[i] != null && car.WheelVisuals[i] != null && car.WheelVisuals[i].childCount == 1)
                        populatedSpinPivots++;

                Check("Exactly 4 Real Imported Wheels (0 Duplicates)", fallbackCount == 0 && populatedSpinPivots == 4,
                    $"Fallback primitive wheels={fallbackCount}, real imported wheel spin pivots={populatedSpinPivots}/4, WheelCollider radii=({car.WheelColliders[0].radius:F2}, {car.WheelColliders[2].radius:F2} m).");

                // Model-specific preservation checks
                if (vid == "khronos_concept")
                {
                    bool calipersOnHubs = car.WheelHubs[0].Find("WheelFrontLBrakePad") != null && car.WheelHubs[1].Find("WheelFrontRBrakePad") != null;
                    Check("Khronos Brake Calipers Separated on Hubs (Non-Spinning)", calipersOnHubs,
                        $"Front calipers parented to WheelHub_FL/FR={calipersOnHubs}.");
                }
                else if (vid == "kenney_suv")
                {
                    Transform spare = null;
                    foreach (var t in car.GetComponentsInChildren<Transform>(true))
                        if (t.name.Equals("wheel-back", StringComparison.OrdinalIgnoreCase)) { spare = t; break; }
                    Check("Kenney SUV Tailgate Spare Tire Preserved", spare != null && spare.gameObject.activeInHierarchy,
                        $"wheel-back active={spare != null && spare.gameObject.activeInHierarchy}.");
                }

                // B. Real Physics Driving Simulation
                var prevSim = Physics.simulationMode;
                Physics.simulationMode = SimulationMode.Script;
                var awakeM = typeof(ApexVehicleController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                var updateM = typeof(ApexVehicleController).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
                var fixedM = typeof(ApexVehicleController).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                awakeM?.Invoke(car, null);

                var scripted = car.gameObject.AddComponent<Step3ScriptedInput>();
                car.SetInputProvider(scripted);

                void Step(int count, VehicleControlInput inp)
                {
                    scripted.Current = inp;
                    for (int s = 0; s < count; s++)
                    {
                        updateM?.Invoke(car, null);
                        fixedM?.Invoke(car, null);
                        Physics.Simulate(0.02f);
                    }
                }

                // Settle on suspension (0.6s) and capture grounded 3/4 close-up screenshot!
                float hubYBeforeSettle = car.WheelHubs[0].position.y;
                Step(30, default);
                int grounded = 0;
                foreach (var wc in car.WheelColliders) if (wc != null && wc.isGrounded) grounded++;
                float hubYAfterSettle = car.WheelHubs[0].position.y;
                bool suspMoved = Mathf.Abs(hubYAfterSettle - hubYBeforeSettle) > 0.002f;
                Check("Grounded Stance & Suspension Movement", grounded == 4 && suspMoved,
                    $"{grounded}/4 wheels grounded, FL hub Y settled {hubYBeforeSettle:F3} -> {hubYAfterSettle:F3} m.");

                // Capture clean side 3/4 close-up screenshot while settled on road (with slight front wheel turn!)
                Step(10, new VehicleControlInput { Steer = 0.65f });
                CaptureVehicleCloseUp(car.transform, Path.Combine(shotDir, $"wheel_test_{vid}.png"));

                // Forward Acceleration & Wheel Rotation
                float spinBeforeFwd = car.GetWheelSpinAngle(0);
                Step(110, new VehicleControlInput { Throttle = 1f });
                float peakKmh = car.SpeedKmh;
                float fwdRpm = car.GetWheelRpm(0);
                bool fwdSpinOk = fwdRpm > 50f && Mathf.Abs(Mathf.DeltaAngle(spinBeforeFwd, car.GetWheelSpinAngle(0))) > 15f;
                Check("Forward Acceleration & RPM Wheel Rotation", peakKmh > 30f && fwdSpinOk,
                    $"Speed={peakKmh:F1} km/h, FL RPM={fwdRpm:F0}, SpinAngle={car.GetWheelSpinAngle(0):F1} deg.");

                // Front Steering (visual hub yaw + vehicle turn)
                float yawBefore = car.transform.eulerAngles.y;
                Step(55, new VehicleControlInput { Throttle = 0.65f, Steer = 1f });
                float deltaYaw = Mathf.Abs(Mathf.DeltaAngle(yawBefore, car.transform.eulerAngles.y));
                float hubSteerYaw = Mathf.DeltaAngle(0f, car.WheelHubs[0].localEulerAngles.y);
                Check("Front Wheel Visual Steering & Turn", deltaYaw > 8f && hubSteerYaw > 10f,
                    $"Vehicle yaw delta={deltaYaw:F1} deg, WheelHub_FL visual yaw={hubSteerYaw:F1} deg.");

                // Braking + Handbrake
                float preBrakeKmh = car.SpeedKmh;
                Step(90, new VehicleControlInput { Brake = 1f, Handbrake = true });
                float postBrakeKmh = car.SpeedKmh;
                Check("Braking & Handbrake", postBrakeKmh < preBrakeKmh * 0.35f,
                    $"Speed {preBrakeKmh:F1} -> {postBrakeKmh:F1} km/h.");

                // Reverse Gear & Negative RPM Wheel Rotation
                Step(80, new VehicleControlInput { Brake = 1f });
                float revVel = Vector3.Dot(car.Rb.linearVelocity, car.transform.forward);
                float revRpm = car.GetWheelRpm(2);
                Check("Reverse Gear & Reverse Wheel Rotation", car.CurrentGear == -1 && revVel < -1.0f && revRpm < -20f,
                    $"Gear={car.CurrentGear}, forwardVel={revVel:F2} m/s, RL RPM={revRpm:F0}.");

                Physics.simulationMode = prevSim;
                report.Add("");
            }

            // Re-open clean saved Main Scene
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            report.Add($"## Summary: {totalPassed} Passed, {totalFailed} Failed");
            File.WriteAllLines(Path.Combine(Directory.GetCurrentDirectory(), "STEP3_VEHICLE_WHEEL_REPORT.md"), report);
            Debug.Log($"[ApexHorizon][Step 3] 3-Vehicle Wheel Verification Complete: {totalPassed} Passed, {totalFailed} Failed.");
            if (totalFailed > 0 && Application.isBatchMode) EditorApplication.Exit(1);
        }

        private static void CaptureVehicleCloseUp(Transform car, string filePath)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var camObj = new GameObject("TempVehicleCloseUpCam");
            var cam = camObj.AddComponent<Camera>();
            cam.farClipPlane = 800f;
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var cd = camObj.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;

            // Low 3/4 side angle clearly showing both front & rear wheel arches, rims, tires, brake discs, and ground contact
            Vector3 offset = car.right * 3.8f + car.up * 1.15f - car.forward * 2.4f;
            camObj.transform.position = car.position + offset;
            camObj.transform.LookAt(car.position + Vector3.up * 0.62f);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prevT = cam.targetTexture;
            var prevA = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render(); // warmup
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(filePath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = prevT;
                RenderTexture.active = prevA;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(camObj);
            }
        }

        private class Step3ScriptedInput : MonoBehaviour, IVehicleInputProvider
        {
            public VehicleControlInput Current;
            public VehicleControlInput GetVehicleInput() => Current;
        }
    }
}
#endif
