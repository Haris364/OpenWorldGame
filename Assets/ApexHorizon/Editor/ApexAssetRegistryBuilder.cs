#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;

namespace ApexHorizon.Editor
{
    public static class ApexAssetRegistryBuilder
    {
        private const string QuaterniusFbxRoot = "Assets/ThirdParty/Quaternius/DowntownCityMegaKit/Exports/FBX (Unity)/";
        private const string PetrolRoot = "Assets/ThirdParty/3DAssetsDev/PetrolStation/";
        private const string CityRoadsRoot = "Assets/ThirdParty/Kenney/CityKitRoads/FBX/";

        [MenuItem("Apex Horizon/Stage 1 - Build & Verify Asset Registry")]
        public static void BuildAndVerifyRegistry()
        {
            string resDir = Path.Combine(Application.dataPath, "ApexHorizon/Resources");
            Directory.CreateDirectory(resDir);

            var registry = AssetDatabase.LoadAssetAtPath<ApexAssetRegistry>(ApexAssetRegistry.AssetFilePath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<ApexAssetRegistry>();
                AssetDatabase.CreateAsset(registry, ApexAssetRegistry.AssetFilePath);
            }

            // 1. Register all 16 vehicles from VehicleCatalog
            registry.Vehicles.Clear();
            foreach (var spec in VehicleCatalog.All)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(spec.assetPath);
                registry.Vehicles.Add(new VehicleModelEntry
                {
                    vehicleId = spec.id,
                    sourcePath = spec.assetPath,
                    license = spec.sourceAttribution,
                    modelPrefab = prefab
                });
            }

            // 2. Register Quaternius Downtown City MegaKit (Fixed "FBX (Unity)" path)
            registry.BuildingLarge = LoadModel(QuaterniusFbxRoot + "Building_Large_2.fbx");
            registry.BuildingMedium = LoadModel(QuaterniusFbxRoot + "Building_Medium_2_001.fbx");
            registry.BuildingSmall = LoadModel(QuaterniusFbxRoot + "Building_Small_1.fbx");
            registry.Street2Lane = LoadModel(QuaterniusFbxRoot + "Street_2Lane.fbx");
            registry.Street4WayIntersection = LoadModel(QuaterniusFbxRoot + "Street_4WayIntersection.fbx");
            registry.StreetTIntersection = LoadModel(QuaterniusFbxRoot + "Street_TIntersection.fbx");
            registry.StreetAsphalt9x9 = LoadModel(QuaterniusFbxRoot + "Street_Asphalt_9x9.fbx");
            registry.SidewalkStraight = LoadModel(QuaterniusFbxRoot + "Sidewalk_Straight_3m.fbx");
            registry.PropPlanter = LoadModel(QuaterniusFbxRoot + "Prop_Planter_Single.fbx");
            registry.PropBollard = LoadModel(QuaterniusFbxRoot + "Prop_Bollard.fbx");

            // 3. Register 3DAssetsDev Petrol Station (.glb)
            registry.PetrolCanopySection = LoadModel(PetrolRoot + "CanopySection.glb");
            registry.PetrolCanopyColumn = LoadModel(PetrolRoot + "CanopyColumn.glb");
            registry.PetrolFuelPump = LoadModel(PetrolRoot + "FuelPumpTwoHose.glb");
            registry.PetrolPumpIsland = LoadModel(PetrolRoot + "PumpIsland.glb");

            // 4. Register Kenney City Kit Roads (.fbx)
            registry.RoadStraight = LoadModel(CityRoadsRoot + "road-straight.fbx");
            registry.RoadStraightBarrier = LoadModel(CityRoadsRoot + "road-straight-barrier.fbx");
            registry.RoadCrossroad = LoadModel(CityRoadsRoot + "road-crossroad.fbx");
            registry.RoadCurve = LoadModel(CityRoadsRoot + "road-curve.fbx");
            registry.RoadBridge = LoadModel(CityRoadsRoot + "road-bridge.fbx");
            registry.StreetLightCurved = LoadModel(CityRoadsRoot + "light-curved.fbx");
            registry.StreetLightDouble = LoadModel(CityRoadsRoot + "light-curved-double.fbx");
            registry.TrafficLightHanging = LoadModel(CityRoadsRoot + "traffic-light-hanging.fbx");
            registry.ConstructionBarrier = LoadModel(CityRoadsRoot + "construction-barrier.fbx");

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Strict verification via runtime Resources.Load (same path standalone builds use!)
            var runtimeLoaded = Resources.Load<ApexAssetRegistry>(ApexAssetRegistry.ResourcePath);
            var lines = new List<string>();
            lines.Add("# STAGE 1 — ASSET PIPELINE VERIFICATION REPORT");
            lines.Add($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            lines.Add($"Unity Version: {Application.unityVersion}");
            lines.Add($"Registry Asset: `{ApexAssetRegistry.AssetFilePath}`");
            lines.Add($"Resources.Load<ApexAssetRegistry>(): {(runtimeLoaded != null ? "SUCCESS" : "FAILED")}");
            lines.Add("");

            int ok = 0;
            int missing = 0;

            void VerifyRef(string category, string name, GameObject go)
            {
                if (go == null)
                {
                    missing++;
                    lines.Add($"- [FAIL] **{category} / {name}**: NULL reference");
                    return;
                }
                int meshCount = go.GetComponentsInChildren<MeshFilter>(true).Length + go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                int renCount = go.GetComponentsInChildren<Renderer>(true).Length;
                if (meshCount == 0 || renCount == 0)
                {
                    missing++;
                    lines.Add($"- [FAIL] **{category} / {name}** (`{go.name}`): 0 meshes/renderers");
                }
                else
                {
                    ok++;
                    lines.Add($"- [PASS] **{category} / {name}** (`{go.name}`): {meshCount} mesh(es), {renCount} renderer(s)");
                }
            }

            if (runtimeLoaded != null)
            {
                foreach (var v in runtimeLoaded.Vehicles)
                    VerifyRef("Vehicle", v.vehicleId, v.modelPrefab);

                VerifyRef("Quaternius", "BuildingLarge", runtimeLoaded.BuildingLarge);
                VerifyRef("Quaternius", "BuildingMedium", runtimeLoaded.BuildingMedium);
                VerifyRef("Quaternius", "BuildingSmall", runtimeLoaded.BuildingSmall);
                VerifyRef("Quaternius", "Street2Lane", runtimeLoaded.Street2Lane);
                VerifyRef("Quaternius", "Street4WayIntersection", runtimeLoaded.Street4WayIntersection);
                VerifyRef("Quaternius", "StreetTIntersection", runtimeLoaded.StreetTIntersection);
                VerifyRef("Quaternius", "StreetAsphalt9x9", runtimeLoaded.StreetAsphalt9x9);
                VerifyRef("Quaternius", "SidewalkStraight", runtimeLoaded.SidewalkStraight);
                VerifyRef("Quaternius", "PropPlanter", runtimeLoaded.PropPlanter);
                VerifyRef("Quaternius", "PropBollard", runtimeLoaded.PropBollard);

                VerifyRef("PetrolStation", "CanopySection", runtimeLoaded.PetrolCanopySection);
                VerifyRef("PetrolStation", "CanopyColumn", runtimeLoaded.PetrolCanopyColumn);
                VerifyRef("PetrolStation", "FuelPumpTwoHose", runtimeLoaded.PetrolFuelPump);
                VerifyRef("PetrolStation", "PumpIsland", runtimeLoaded.PetrolPumpIsland);

                VerifyRef("CityKitRoads", "RoadStraight", runtimeLoaded.RoadStraight);
                VerifyRef("CityKitRoads", "RoadStraightBarrier", runtimeLoaded.RoadStraightBarrier);
                VerifyRef("CityKitRoads", "RoadCrossroad", runtimeLoaded.RoadCrossroad);
                VerifyRef("CityKitRoads", "RoadCurve", runtimeLoaded.RoadCurve);
                VerifyRef("CityKitRoads", "RoadBridge", runtimeLoaded.RoadBridge);
                VerifyRef("CityKitRoads", "StreetLightCurved", runtimeLoaded.StreetLightCurved);
                VerifyRef("CityKitRoads", "StreetLightDouble", runtimeLoaded.StreetLightDouble);
                VerifyRef("CityKitRoads", "TrafficLightHanging", runtimeLoaded.TrafficLightHanging);
                VerifyRef("CityKitRoads", "ConstructionBarrier", runtimeLoaded.ConstructionBarrier);
            }

            lines.Add("");
            lines.Add($"## Summary: {ok} Passed, {missing} Failed (Total Checked: {ok + missing})");

            string reportPath = Path.Combine(Directory.GetCurrentDirectory(), "STAGE1_ASSET_PIPELINE_REPORT.md");
            File.WriteAllLines(reportPath, lines);
            Debug.Log($"[ApexHorizon][Stage 1] Asset Registry Verified: {ok} Passed, {missing} Failed. Report: {reportPath}");

            if (missing > 0 && Application.isBatchMode)
                EditorApplication.Exit(1);
        }

        private static GameObject LoadModel(string assetPath)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (go == null)
                Debug.LogWarning($"[ApexAssetRegistryBuilder] Failed to load model at: {assetPath}");
            return go;
        }
    }
}
#endif
