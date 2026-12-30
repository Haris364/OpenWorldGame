#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using ApexHorizon.Core;
using ApexHorizon.World;
using ApexHorizon.AI;

namespace ApexHorizon.Editor
{
    public static class Step4TrafficVerificationRunner
    {
        private const string MainScenePath = "Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity";

        [MenuItem("Apex Horizon/Step 4 - Run AI Traffic Verification")]
        public static void RunTrafficVerification()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            var world = UnityEngine.Object.FindAnyObjectByType<OpenWorldBuilder>();
            world.BuildWorld(); // Reuses baked world & populates RoadNetwork routes/signals

            var playerObj = GameObject.Find("Vehicle_khronos_concept_Player");
            var host = new GameObject("Step4TrafficTestHost");
            var traffic = host.AddComponent<TrafficSystem>();
            traffic.Initialize(world.RoadNetwork, playerObj != null ? playerObj.transform : host.transform);

            var agents = traffic.GetActiveTraffic();
            var report = new List<string>
            {
                "# STEP 4 — AI TRAFFIC VERIFICATION REPORT",
                $"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                ""
            };
            int passed = 0, failed = 0;
            void Check(string name, bool ok, string detail)
            {
                if (ok) { passed++; report.Add($"- [PASS] **{name}**: {detail}"); }
                else { failed++; report.Add($"- [FAIL] **{name}**: {detail}"); }
            }

            // 1. Spaced initial spawn (no overlapping cars) & zero duplicate primitive wheels
            float minSpacing = float.MaxValue;
            int fallbackWheels = 0;
            for (int i = 0; i < agents.Count; i++)
            {
                foreach (var t in agents[i].GetComponentsInChildren<Transform>(true))
                    if (t.name.Contains("FallbackTire")) fallbackWheels++;
                for (int j = i + 1; j < agents.Count; j++)
                    minSpacing = Mathf.Min(minSpacing, Vector3.Distance(agents[i].transform.position, agents[j].transform.position));
            }
            Check("Spaced Traffic Spawning & Real Wheels", agents.Count == 16 && minSpacing > 12f && fallbackWheels == 0,
                $"Spawned {agents.Count} traffic vehicles, min spacing={minSpacing:F1} m, fallback primitive wheels={fallbackWheels}.");

            // 2. Simulate 12 seconds of straight + corner + intersection traffic driving
            bool anyCornerBrake = false;
            bool anySteer = false;
            float maxSpeed = 0f;
            float maxWheelSpin = 0f;
            Vector3 startPos0 = agents[0].transform.position;

            for (int step = 0; step < 240; step++)
            {
                traffic.TickAllTraffic(0.05f, step * 0.05f);
                foreach (var a in agents)
                {
                    if (a.IsBrakingForCorner) anyCornerBrake = true;
                    if (Mathf.Abs(a.CurrentSteerDeg) > 4f) anySteer = true;
                    maxSpeed = Mathf.Max(maxSpeed, a.CurrentSpeedMs);
                    maxWheelSpin = Mathf.Max(maxWheelSpin, a.WheelSpinDeg);
                }
            }
            float distMoved0 = Vector3.Distance(startPos0, agents[0].transform.position);
            Check("Smooth Acceleration, Road Following & Corner Braking", maxSpeed > 10f && distMoved0 > 15f && anyCornerBrake,
                $"Peak speed={maxSpeed * 3.6f:F1} km/h, Agent0 traveled={distMoved0:F1} m, corner braking triggered={anyCornerBrake}.");
            Check("Visible Traffic Wheel Rotation & Front Steering", maxWheelSpin > 40f && anySteer,
                $"Max wheel spin={maxWheelSpin:F1} deg, front wheel visual steering active={anySteer}.");

            // 3. Collision Avoidance & Stuck-Vehicle Lane-Change Recovery
            var testAgent = agents[0];
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "TempTrafficBlocker";
            blocker.transform.position = testAgent.transform.position + testAgent.transform.forward * 8f + Vector3.up * 1f;
            blocker.transform.localScale = new Vector3(3f, 2f, 3f);
            Physics.SyncTransforms();

            bool avoided = false;
            int prevLaneChanges = testAgent.LaneChangesPerformed;
            for (int step = 0; step < 120; step++)
            {
                traffic.TickAllTraffic(0.05f, 20f + step * 0.05f);
                if (testAgent.IsBrakingForObstacle) avoided = true;
            }
            bool laneChanged = testAgent.LaneChangesPerformed > prevLaneChanges;
            UnityEngine.Object.DestroyImmediate(blocker);
            Check("Collision Avoidance & Stuck-Vehicle Lane Recovery", avoided && laneChanged,
                $"Obstacle detected & braked={avoided}, smooth lane-change recovery count={testAgent.LaneChangesPerformed}.");

            // 4. Player-Distance Traffic Recycling
            if (playerObj != null)
            {
                Vector3 origPlayerPos = playerObj.transform.position;
                // Move one agent 600m away (> DespawnDistance 420m) and trigger recycle
                agents[1].transform.position = origPlayerPos + new Vector3(600f, 0.04f, 0f);
                traffic.RecycleDistantTraffic();
                float distAfter = Vector3.Distance(agents[1].transform.position, origPlayerPos);
                Check("Player-Distance Traffic Recycling", traffic.RecycledCount > 0 && distAfter < traffic.DespawnDistance,
                    $"Recycled count={traffic.RecycledCount}, agent distance after recycle={distAfter:F1} m.");
            }

            // Capture live screenshot of traffic driving along Downtown Avenue!
            string shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(shotDir);
            CaptureTrafficShot(agents[0].transform, Path.Combine(shotDir, "step4_traffic_live.png"));

            UnityEngine.Object.DestroyImmediate(host);
            report.Add("");
            report.Add($"## Summary: {passed} Passed, {failed} Failed");
            File.WriteAllLines(Path.Combine(Directory.GetCurrentDirectory(), "STEP4_TRAFFIC_REPORT.md"), report);
            Debug.Log($"[ApexHorizon][Step 4] Traffic Verification Complete: {passed} Passed, {failed} Failed.");
            if (failed > 0 && Application.isBatchMode) EditorApplication.Exit(1);
        }

        private static void CaptureTrafficShot(Transform agent, string filePath)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var camObj = new GameObject("TempTrafficShotCam");
            var cam = camObj.AddComponent<Camera>();
            cam.farClipPlane = 1200f;
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var cd = camObj.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;
            camObj.transform.position = agent.position - agent.forward * 9.5f + agent.right * 4.5f + Vector3.up * 3.6f;
            camObj.transform.LookAt(agent.position + agent.forward * 4f + Vector3.up * 0.8f);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var prevT = cam.targetTexture;
            var prevA = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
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
    }
}
#endif
