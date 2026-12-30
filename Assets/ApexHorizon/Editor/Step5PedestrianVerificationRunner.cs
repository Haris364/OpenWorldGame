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
    public static class Step5PedestrianVerificationRunner
    {
        private const string MainScenePath = "Assets/ApexHorizon/Scenes/ApexHorizon_Main.unity";

        [MenuItem("Apex Horizon/Step 5 - Run Articulated Pedestrian Verification")]
        public static void RunPedestrianVerification()
        {
            EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            var world = UnityEngine.Object.FindAnyObjectByType<OpenWorldBuilder>();
            world.BuildWorld();

            var playerObj = GameObject.Find("Vehicle_khronos_concept_Player");
            var host = new GameObject("Step5PedTestHost");
            var traffic = host.AddComponent<TrafficSystem>();
            traffic.Initialize(world.RoadNetwork, playerObj != null ? playerObj.transform : host.transform);

            var peds = traffic.GetActivePedestrians();
            var report = new List<string>
            {
                "# STEP 5 — ARTICULATED PEDESTRIAN VERIFICATION REPORT",
                $"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                ""
            };
            int passed = 0, failed = 0;
            void Check(string name, bool ok, string detail)
            {
                if (ok) { passed++; report.Add($"- [PASS] **{name}**: {detail}"); }
                else { failed++; report.Add($"- [FAIL] **{name}**: {detail}"); }
            }

            // 1. Articulated multi-part hierarchy (no plain capsules)
            int fullyArticulated = 0;
            int insideBuilding = 0;
            foreach (var p in peds)
            {
                if (p.Torso != null && p.Head != null && p.LeftArmPivot != null && p.RightArmPivot != null && p.LeftLegPivot != null && p.RightLegPivot != null)
                    fullyArticulated++;
                var overlaps = Physics.OverlapSphere(p.transform.position + Vector3.up * 0.9f, 0.3f);
                foreach (var c in overlaps)
                    if (c.gameObject.name.Contains("Building")) { insideBuilding++; break; }
            }
            Check("Articulated Pedestrian Models (0 Capsules, 0 Inside Buildings)", peds.Count == 18 && fullyArticulated == 18 && insideBuilding == 0,
                $"Spawned {peds.Count} articulated pedestrians ({fullyArticulated}/18 full torso/head/arms/legs), inside buildings={insideBuilding}.");

            // 2. Simulate 8 seconds of sidewalk walking & procedural limb animation
            for (int s = 0; s < 160; s++)
            {
                for (int i = 0; i < peds.Count; i++)
                    peds[i].TickPedestrian(0.05f, s * 0.05f);
            }

            float maxWalked = 0f;
            float maxLegSwing = 0f;
            foreach (var p in peds)
            {
                maxWalked = Mathf.Max(maxWalked, p.DistanceWalked);
                maxLegSwing = Mathf.Max(maxLegSwing, p.MaxLegSwingObserved);
            }
            Check("Sidewalk Walking & Procedural Limb Animation", maxWalked > 6f && maxLegSwing > 15f,
                $"Max distance walked={maxWalked:F1} m, max procedural leg swing={maxLegSwing:F1} deg.");

            // 3. Crosswalk Safety Wait (place pedestrian right at crosswalk entry with player car on crosswalk)
            var cwPed = peds[0];
            cwPed.WaypointIndex = 1; // Crosswalk entry at (-9.8, 0.02, 106)
            cwPed.transform.position = new Vector3(-9.8f, 0.02f, 103.5f);
            if (playerObj != null)
            {
                playerObj.transform.position = new Vector3(-5f, 0.2f, 106f);
                Physics.SyncTransforms();
            }
            bool waited = false;
            for (int s = 0; s < 20; s++)
            {
                cwPed.TickPedestrian(0.05f, 10f + s * 0.05f);
                if (cwPed.IsWaitingAtCrosswalk) waited = true;
            }
            Check("Crosswalk Vehicle Detection & Curb Wait", waited,
                $"Pedestrian detected vehicle at crosswalk & waited at curb={waited}.");

            // Capture close-up screenshot of articulated pedestrians walking along Downtown sidewalk!
            var shotPed = peds[3];
            shotPed.transform.position = new Vector3(-9.8f, 0.02f, -32f);
            shotPed.transform.rotation = Quaternion.identity;
            for (int s = 0; s < 12; s++) shotPed.TickPedestrian(0.05f, s * 0.05f);

            string shotDir = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(shotDir);
            CapturePedestrianShot(shotPed.transform, Path.Combine(shotDir, "step5_pedestrians_live.png"));

            UnityEngine.Object.DestroyImmediate(host);
            report.Add("");
            report.Add($"## Summary: {passed} Passed, {failed} Failed");
            File.WriteAllLines(Path.Combine(Directory.GetCurrentDirectory(), "STEP5_PEDESTRIAN_REPORT.md"), report);
            Debug.Log($"[ApexHorizon][Step 5] Pedestrian Verification Complete: {passed} Passed, {failed} Failed.");
            if (failed > 0 && Application.isBatchMode) EditorApplication.Exit(1);
        }

        private static void CapturePedestrianShot(Transform ped, string filePath)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var camObj = new GameObject("TempPedShotCam");
            var cam = camObj.AddComponent<Camera>();
            cam.farClipPlane = 800f;
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var cd = camObj.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;
            camObj.transform.position = ped.position + ped.right * 2.6f + ped.forward * 2.8f + Vector3.up * 1.45f;
            camObj.transform.LookAt(ped.position + Vector3.up * 0.95f);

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
