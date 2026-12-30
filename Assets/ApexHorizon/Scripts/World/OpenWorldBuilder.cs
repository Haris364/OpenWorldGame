using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ApexHorizon.World
{
    /// <summary>
    /// Builds the unified, continuous Apex Horizon open world using real licensed 3D assets
    /// from ApexAssetRegistry (Quaternius Downtown City MegaKit CC0, Kenney City Kit Roads CC0,
    /// 3DAssetsDev Petrol Station CC0, and Kenney/Khronos display vehicles) plus a real Unity Terrain.
    /// Supports both Edit-Mode baking into ApexHorizon_Main.unity and runtime reuse without duplication.
    /// </summary>
    public class OpenWorldBuilder : MonoBehaviour
    {
        public bool IsBakedInScene = false;
        public RoadNetwork RoadNetwork;
        public WorldDistrictStreamer Streamer;
        public Material RoadAsphaltMaterial;
        public List<Light> StreetLights = new List<Light>();

        public void BuildWorld(bool saveTerrainAssetInEditor = false)
        {
            if (IsBakedInScene && transform.childCount > 0)
            {
                RoadNetwork = GetComponent<RoadNetwork>() ?? gameObject.AddComponent<RoadNetwork>();
                Streamer = GetComponent<WorldDistrictStreamer>() ?? gameObject.AddComponent<WorldDistrictStreamer>();
                if (RoadNetwork.TrafficLoops.Count == 0 || RoadNetwork.RaceRoutes.Count == 0)
                    RegisterRoutesAndPOIsOnly();
                return;
            }

            RoadNetwork = GetComponent<RoadNetwork>() ?? gameObject.AddComponent<RoadNetwork>();
            Streamer = GetComponent<WorldDistrictStreamer>() ?? gameObject.AddComponent<WorldDistrictStreamer>();
            StreetLights.Clear();

            var reg = ApexAssetRegistry.Load();
            if (RoadAsphaltMaterial == null)
                RoadAsphaltMaterial = ApexVehicleFactory.CreateUrpMaterial(new Color(0.18f, 0.18f, 0.20f), 0.05f, 0.28f);

            BuildRealTerrain(saveTerrainAssetInEditor);
            BuildRealRoadNetwork(reg);
            BuildRealDowntownBlocks(reg);
            BuildRealDealershipAndGarage(reg);
            BuildRealPetrolStations(reg);
            RegisterRoutesAndPOIsOnly();
        }

        private void BuildRealTerrain(bool saveAsset)
        {
            var terrainObj = new GameObject("ApexWorldTerrain");
            terrainObj.transform.SetParent(transform, false);
            terrainObj.transform.position = new Vector3(-1000f, -0.04f, -1000f);

            var td = new TerrainData
            {
                heightmapResolution = 257,
                size = new Vector3(2000f, 90f, 2000f)
            };

            // Flat central city/road basin (radius ~560m) transitioning smoothly into rolling hills around perimeter
            int res = td.heightmapResolution;
            float[,] heights = new float[res, res];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float wx = (x / (float)(res - 1)) * 2000f - 1000f;
                    float wz = (y / (float)(res - 1)) * 2000f - 1000f;
                    float dist = Mathf.Sqrt(wx * wx + wz * wz);
                    float hillMask = Mathf.Clamp01((dist - 540f) / 360f);

                    // Carve flat plateaus for Apex Grand Circuit (East) and Pinecrest Mountain Village (North)
                    float circuitClearX = Mathf.Max(0f, Mathf.Max(520f - wx, wx - 940f));
                    float circuitClearZ = Mathf.Max(0f, Mathf.Abs(wz) - 220f);
                    float circuitMask = Mathf.Clamp01(Mathf.Sqrt(circuitClearX * circuitClearX + circuitClearZ * circuitClearZ) / 65f);

                    float mtnClearX = Mathf.Max(0f, Mathf.Abs(wx) - 230f);
                    float mtnClearZ = Mathf.Max(0f, Mathf.Max(480f - wz, wz - 880f));
                    float mtnMask = Mathf.Clamp01(Mathf.Sqrt(mtnClearX * mtnClearX + mtnClearZ * mtnClearZ) / 65f);

                    hillMask *= circuitMask * mtnMask;

                    float h = hillMask * hillMask * (
                        Mathf.PerlinNoise(wx * 0.0035f + 10f, wz * 0.0035f + 10f) * 0.72f +
                        Mathf.PerlinNoise(wx * 0.009f + 42f, wz * 0.009f + 42f) * 0.28f);
                    heights[y, x] = h;
                }
            }
            td.SetHeights(0, 0, heights);

            // Configure URP TerrainLayer using verified Quaternius CC0 textures
            var grassLayer = new TerrainLayer { tileSize = new Vector2(24f, 24f) };
            var concreteLayer = new TerrainLayer { tileSize = new Vector2(18f, 18f) };
#if UNITY_EDITOR
            var dirtTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Quaternius/DowntownCityMegaKit/Textures/T_Dirt_BaseColor.png");
            var dirtNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Quaternius/DowntownCityMegaKit/Textures/T_Dirt_Normal.png");
            var concTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Quaternius/DowntownCityMegaKit/Textures/T_Concrete_BaseColor.png");
            var concNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/Quaternius/DowntownCityMegaKit/Textures/T_Concrete_Normal.png");
            if (dirtTex != null) grassLayer.diffuseTexture = dirtTex;
            if (dirtNorm != null) grassLayer.normalMapTexture = dirtNorm;
            if (concTex != null) concreteLayer.diffuseTexture = concTex;
            if (concNorm != null) concreteLayer.normalMapTexture = concNorm;

            if (saveAsset)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.dataPath, "ApexHorizon/Terrain"));
                AssetDatabase.CreateAsset(grassLayer, "Assets/ApexHorizon/Terrain/ApexGrassLayer.terrainlayer");
                AssetDatabase.CreateAsset(concreteLayer, "Assets/ApexHorizon/Terrain/ApexUrbanLayer.terrainlayer");
                td.terrainLayers = new[] { concreteLayer, grassLayer };
                AssetDatabase.CreateAsset(td, "Assets/ApexHorizon/Terrain/ApexWorldTerrain.asset");
            }
            else
            {
                td.terrainLayers = new[] { concreteLayer, grassLayer };
            }
#else
            td.terrainLayers = new[] { concreteLayer, grassLayer };
#endif

            // Paint urban concrete inside city core, natural dirt/earth outside
            int alphaRes = td.alphamapResolution;
            float[,,] alpha = new float[alphaRes, alphaRes, 2];
            for (int y = 0; y < alphaRes; y++)
            {
                for (int x = 0; x < alphaRes; x++)
                {
                    float wx = (x / (float)(alphaRes - 1)) * 2000f - 1000f;
                    float wz = (y / (float)(alphaRes - 1)) * 2000f - 1000f;
                    float urban = Mathf.Clamp01(1f - (Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) - 310f) / 140f);
                    alpha[y, x, 0] = urban;
                    alpha[y, x, 1] = 1f - urban;
                }
            }
            td.SetAlphamaps(0, 0, alpha);

            var terrain = terrainObj.AddComponent<Terrain>();
            terrain.terrainData = td;
            var tc = terrainObj.AddComponent<TerrainCollider>();
            tc.terrainData = td;

            // Ensure URP Terrain Lit material
            Shader urpTerrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (urpTerrainShader != null)
            {
                var tMat = new Material(urpTerrainShader);
                terrain.materialTemplate = tMat;
#if UNITY_EDITOR
                if (saveAsset)
                    AssetDatabase.CreateAsset(tMat, "Assets/ApexHorizon/Terrain/ApexTerrainMat.mat");
#endif
            }
        }

        private void BuildRealRoadNetwork(ApexAssetRegistry reg)
        {
            if (reg == null) return;
            var roadsRoot = new GameObject("UnifiedRoadNetwork");
            roadsRoot.transform.SetParent(transform, false);

            // Grid avenues at -240, -120, 0, 120, 240 using real Kenney CityKitRoads FBX tiles (scaled cleanly to 12m x 12m tiles!)
            float tileStep = 12f;
            float[] avenues = { -240f, -120f, 0f, 120f, 240f };

            // Measure base size of Kenney road-straight so scaling is exact
            float roadScale = ComputeUniformScaleToTargetWidth(reg.RoadStraight, tileStep);

            // 1. Place real 4-way intersections at every avenue crossing
            for (int ix = 0; ix < avenues.Length; ix++)
            {
                for (int iz = 0; iz < avenues.Length; iz++)
                {
                    Vector3 pos = new Vector3(avenues[ix], 0.02f, avenues[iz]);
                    var cross = SpawnAsset(reg.RoadCrossroad, roadsRoot.transform, $"Intersection_{ix}_{iz}", pos, Quaternion.identity, roadScale, true);

                    // Real 3D Hanging Traffic Light + Streetlights at core intersections
                    if (Mathf.Abs(avenues[ix]) <= 120f && Mathf.Abs(avenues[iz]) <= 120f)
                    {
                        if (reg.TrafficLightHanging != null)
                            SpawnAsset(reg.TrafficLightHanging, roadsRoot.transform, $"TrafficLight_{ix}_{iz}", pos + new Vector3(7.5f, 0f, 7.5f), Quaternion.Euler(0f, -45f, 0f), roadScale * 0.85f, false);
                        PlaceRealStreetLight(reg, roadsRoot.transform, pos + new Vector3(-8f, 0f, -8f), 45f, roadScale * 0.85f);
                    }
                }
            }

            // 2. Place connected straight road segments between every intersection (N-S and E-W)
            for (int a = 0; a < avenues.Length; a++)
            {
                float coord = avenues[a];
                for (int seg = 0; seg < avenues.Length - 1; seg++)
                {
                    float start = avenues[seg] + tileStep;
                    float end = avenues[seg + 1] - tileStep;
                    for (float t = start; t <= end + 0.1f; t += tileStep)
                    {
                        // Kenney road-straight runs along local X -> rotate 90 deg for N-S (Z), 0 deg for E-W (X)
                        SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"RoadNS_{a}_{t:F0}", new Vector3(coord, 0.02f, t), Quaternion.Euler(0f, 90f, 0f), roadScale, true);
                        SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"RoadEW_{a}_{t:F0}", new Vector3(t, 0.02f, coord), Quaternion.identity, roadScale, true);

                        // Streetlights every 36m along main boulevards
                        if (Mathf.Abs(coord) <= 120f && Mathf.Abs(Mathf.RoundToInt(t) % 36) < 2)
                        {
                            PlaceRealStreetLight(reg, roadsRoot.transform, new Vector3(coord + 7.5f, 0f, t), -90f, roadScale * 0.85f);
                        }
                    }
                }
            }

            // 3. Outer Boulevard Ring at ±360m connecting the city to future outer districts
            for (float t = -348f; t <= 348f; t += tileStep)
            {
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"RingN_{t:F0}", new Vector3(t, 0.02f, 360f), Quaternion.identity, roadScale, true);
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"RingS_{t:F0}", new Vector3(t, 0.02f, -360f), Quaternion.identity, roadScale, true);
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"RingE_{t:F0}", new Vector3(360f, 0.02f, t), Quaternion.Euler(0f, 90f, 0f), roadScale, true);
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"RingW_{t:F0}", new Vector3(-360f, 0.02f, t), Quaternion.Euler(0f, 90f, 0f), roadScale, true);
            }
            // Connectors from ±240 to ±360 on X=0 and Z=0
            for (float t = 252f; t <= 348f; t += tileStep)
            {
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"ConnN_{t:F0}", new Vector3(0f, 0.02f, t), Quaternion.Euler(0f, 90f, 0f), roadScale, true);
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"ConnS_{t:F0}", new Vector3(0f, 0.02f, -t), Quaternion.Euler(0f, 90f, 0f), roadScale, true);
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"ConnE_{t:F0}", new Vector3(t, 0.02f, 0f), Quaternion.identity, roadScale, true);
                SpawnAsset(reg.RoadStraight, roadsRoot.transform, $"ConnW_{t:F0}", new Vector3(-t, 0.02f, 0f), Quaternion.identity, roadScale, true);
            }
        }

        private void BuildRealDowntownBlocks(ApexAssetRegistry reg)
        {
            if (reg == null) return;
            var root = new GameObject("District_Downtown_Core");
            root.transform.SetParent(transform, false);

            GameObject[] buildings = { reg.BuildingLarge, reg.BuildingMedium, reg.BuildingSmall };
            float[] blockCenters = { -180f, -60f, 60f, 180f };
            var rng = new System.Random(101);

            foreach (float bx in blockCenters)
            {
                foreach (float bz in blockCenters)
                {
                    // Reserve (60, 60) for Apex Motors Dealership Plaza, (-60, -60) for Petrol Station & Parking, (-180, -60) for Garage
                    if (Mathf.Approximately(bx, 60f) && Mathf.Approximately(bz, 60f)) continue;
                    if (Mathf.Approximately(bx, -60f) && Mathf.Approximately(bz, -60f)) continue;
                    if (Mathf.Approximately(bx, -180f) && Mathf.Approximately(bz, -60f)) continue;

                    // Place 4 real Quaternius buildings per city block facing outward toward streets
                    Vector3[] offsets =
                    {
                        new Vector3(-24f, 0f, -24f),
                        new Vector3( 24f, 0f, -24f),
                        new Vector3(-24f, 0f,  24f),
                        new Vector3( 24f, 0f,  24f)
                    };
                    float[] yaws = { 180f, 180f, 0f, 0f };

                    for (int i = 0; i < 4; i++)
                    {
                        var prefab = buildings[rng.Next(buildings.Length)];
                        if (prefab == null) continue;
                        Vector3 pos = new Vector3(bx, 0f, bz) + offsets[i];
                        var b = SpawnAsset(prefab, root.transform, $"Building_{bx}_{bz}_{i}", pos, Quaternion.Euler(0f, yaws[i], 0f), 1.65f, true);
                        GroundObjectFlush(b, 0f);
                    }

                    // Place real Quaternius planters & bollards along block perimeter
                    if (reg.PropPlanter != null)
                    {
                        var p1 = SpawnAsset(reg.PropPlanter, root.transform, $"Planter_{bx}_{bz}_A", new Vector3(bx - 42f, 0f, bz), Quaternion.identity, 1.4f, true);
                        GroundObjectFlush(p1, 0f);
                        var p2 = SpawnAsset(reg.PropPlanter, root.transform, $"Planter_{bx}_{bz}_B", new Vector3(bx + 42f, 0f, bz), Quaternion.identity, 1.4f, true);
                        GroundObjectFlush(p2, 0f);
                    }
                    if (reg.PropBollard != null)
                    {
                        var bol = SpawnAsset(reg.PropBollard, root.transform, $"Bollard_{bx}_{bz}", new Vector3(bx - 44f, 0f, bz - 44f), Quaternion.identity, 1.3f, true);
                        GroundObjectFlush(bol, 0f);
                    }
                }
            }

            Streamer.RegisterChunk(DistrictType.Downtown, "Downtown Core", Vector3.zero, 950f, root, "District_Downtown");
        }

        private void BuildRealDealershipAndGarage(ApexAssetRegistry reg)
        {
            if (reg == null) return;
            var root = new GameObject("District_DealershipAndGarage");
            root.transform.SetParent(transform, false);

            // 1. Apex Motors Dealership Plaza at (60, 0, 60)
            Vector3 dealerPos = new Vector3(60f, 0f, 60f);
            if (reg.StreetAsphalt9x9 != null)
            {
                for (int x = -2; x <= 2; x++)
                    for (int z = -2; z <= 2; z++)
                        SpawnAsset(reg.StreetAsphalt9x9, root.transform, $"DealerLot_{x}_{z}", dealerPos + new Vector3(x * 16f, 0.03f, z * 16f), Quaternion.identity, 1.8f, true);
            }
            if (reg.BuildingLarge != null)
            {
                var showroom = SpawnAsset(reg.BuildingLarge, root.transform, "ApexMotorsShowroom", dealerPos + new Vector3(0f, 0f, 22f), Quaternion.Euler(0f, 180f, 0f), 1.85f, true);
                GroundObjectFlush(showroom, 0f);
            }

            // Real 3D Showroom Display Vehicles parked on dealership forecourt
            string[] displayCars = { "kenney_race", "kenney_suv_luxury", "kenney_sedan_sports", "kenney_race_future" };
            for (int i = 0; i < displayCars.Length; i++)
            {
                var carPrefab = reg.GetVehicleModel(displayCars[i]);
                if (carPrefab == null) continue;
                Vector3 carPos = dealerPos + new Vector3(-21f + i * 14f, 0.05f, -14f);
                var dc = SpawnAsset(carPrefab, root.transform, $"ShowroomCar_{displayCars[i]}", carPos, Quaternion.Euler(0f, 160f, 0f), 2.2f, true);
                GroundObjectFlush(dc, 0.05f);
            }

            // 2. Downtown Tune & Garage at (-180, 0, -60)
            Vector3 garagePos = new Vector3(-180f, 0f, -60f);
            if (reg.BuildingMedium != null)
            {
                var garageBldg = SpawnAsset(reg.BuildingMedium, root.transform, "DowntownGarageBuilding", garagePos + new Vector3(0f, 0f, 18f), Quaternion.Euler(0f, 180f, 0f), 1.75f, true);
                GroundObjectFlush(garageBldg, 0f);
            }
            if (reg.ConstructionBarrier != null)
            {
                SpawnAsset(reg.ConstructionBarrier, root.transform, "GarageBarrierL", garagePos + new Vector3(-16f, 0f, -14f), Quaternion.identity, 2.5f, true);
                SpawnAsset(reg.ConstructionBarrier, root.transform, "GarageBarrierR", garagePos + new Vector3( 16f, 0f, -14f), Quaternion.identity, 2.5f, true);
            }

            Streamer.RegisterChunk(DistrictType.DealershipPlaza, "Apex Dealership Plaza", dealerPos, 1100f, root);
        }

        private void BuildRealPetrolStations(ApexAssetRegistry reg)
        {
            if (reg == null) return;
            var root = new GameObject("PetrolStations");
            root.transform.SetParent(transform, false);

            Vector3[] stationPositions =
            {
                new Vector3(-60f, 0f, -60f),  // Central Downtown Station (immediately visible near spawn!)
                new Vector3(360f, 0f, 40f)    // East Ring Boulevard Station
            };

            for (int i = 0; i < stationPositions.Length; i++)
            {
                Vector3 sp = stationPositions[i];
                var station = new GameObject($"PetrolStation_{i}");
                station.transform.SetParent(root.transform, false);
                station.transform.position = sp;

                if (reg.StreetAsphalt9x9 != null)
                {
                    for (int x = -1; x <= 1; x++)
                        for (int z = -1; z <= 1; z++)
                            SpawnAsset(reg.StreetAsphalt9x9, station.transform, $"Forecourt_{x}_{z}", sp + new Vector3(x * 16f, 0.03f, z * 16f), Quaternion.identity, 1.8f, true);
                }

                // Real 3DAssetsDev CC0 Petrol Station GLB assembly
                if (reg.PetrolCanopySection != null)
                {
                    var canopy = SpawnAsset(reg.PetrolCanopySection, station.transform, "Canopy", sp + new Vector3(0f, 4.6f, 0f), Quaternion.identity, 2.2f, true);
                    GroundObjectFlush(canopy, 4.2f);
                }
                if (reg.PetrolCanopyColumn != null)
                {
                    var colL = SpawnAsset(reg.PetrolCanopyColumn, station.transform, "CanopyColumnL", sp + new Vector3(-5.5f, 0f, 0f), Quaternion.identity, 2.2f, true);
                    GroundObjectFlush(colL, 0f);
                    var colR = SpawnAsset(reg.PetrolCanopyColumn, station.transform, "CanopyColumnR", sp + new Vector3( 5.5f, 0f, 0f), Quaternion.identity, 2.2f, true);
                    GroundObjectFlush(colR, 0f);
                }
                if (reg.PetrolPumpIsland != null)
                {
                    var island = SpawnAsset(reg.PetrolPumpIsland, station.transform, "PumpIsland", sp, Quaternion.identity, 1.8f, true);
                    GroundObjectFlush(island, 0.03f);
                }
                if (reg.PetrolFuelPump != null)
                {
                    var p1 = SpawnAsset(reg.PetrolFuelPump, station.transform, "FuelPump_1", sp + new Vector3(-2.6f, 0.15f, 0f), Quaternion.identity, 1.5f, true);
                    GroundObjectFlush(p1, 0.12f);
                    var p2 = SpawnAsset(reg.PetrolFuelPump, station.transform, "FuelPump_2", sp + new Vector3( 2.6f, 0.15f, 0f), Quaternion.identity, 1.5f, true);
                    GroundObjectFlush(p2, 0.12f);
                }
                if (reg.BuildingSmall != null)
                {
                    var shop = SpawnAsset(reg.BuildingSmall, station.transform, "ForecourtShop", sp + new Vector3(0f, 0f, 18f), Quaternion.Euler(0f, 180f, 0f), 1.35f, true);
                    GroundObjectFlush(shop, 0f);
                }
            }
        }

        private void RegisterRoutesAndPOIsOnly()
        {
            RoadNetwork.TrafficLoops.Clear();
            RoadNetwork.RaceRoutes.Clear();
            RoadNetwork.PointsOfInterest.Clear();
            RoadNetwork.TrafficSignals.Clear();
            RoadNetwork.PedestrianSidewalkNodes.Clear();

            int sigIdx = 0;
            foreach (float x in new[] { -120f, 0f, 120f })
                foreach (float z in new[] { -120f, 0f, 120f })
                    RoadNetwork.TrafficSignals.Add(new TrafficSignalNode { position = new Vector3(x, 0f, z), cycleDuration = 16f, phaseOffset = (sigIdx++ % 2) * 8f });

            RoadNetwork.TrafficLoops.Add(new RoadRoute
            {
                routeId = "traffic_downtown_inner", displayName = "Downtown Inner Loop", isLoop = true, speedLimitKmh = 60f,
                waypoints = new List<Vector3> { new(-120, 0.5f, -120), new(120, 0.5f, -120), new(120, 0.5f, 120), new(-120, 0.5f, 120) }
            });
            RoadNetwork.TrafficLoops.Add(new RoadRoute
            {
                routeId = "traffic_city_outer", displayName = "City Avenue Loop", isLoop = true, speedLimitKmh = 75f,
                waypoints = new List<Vector3> { new(-240, 0.5f, -240), new(240, 0.5f, -240), new(240, 0.5f, 240), new(-240, 0.5f, 240) }
            });
            RoadNetwork.TrafficLoops.Add(new RoadRoute
            {
                routeId = "traffic_ring_boulevard", displayName = "Apex Ring Boulevard", isLoop = true, speedLimitKmh = 110f,
                waypoints = new List<Vector3> { new(-360, 0.5f, -360), new(360, 0.5f, -360), new(360, 0.5f, 360), new(-360, 0.5f, 360) }
            });

            var streetWaypoints = new List<Vector3>
            {
                new(0, 0.5f, -240), new(240, 0.5f, -240), new(240, 0.5f, 0),
                new(120, 0.5f, 0), new(120, 0.5f, 240), new(-120, 0.5f, 240),
                new(-240, 0.5f, 120), new(-240, 0.5f, -240)
            };
            var ringWaypoints = new List<Vector3>
            {
                new(0, 0.5f, -360), new(360, 0.5f, -360), new(360, 0.5f, 360), new(-360, 0.5f, 360), new(-360, 0.5f, -360)
            };

            var circuitWaypoints = new List<Vector3>
            {
                new(588, 0.5f, -144), new(888, 0.5f, -144), new(888, 0.5f, 144), new(588, 0.5f, 144)
            };
            var mountainWaypoints = new List<Vector3>
            {
                new(0, 0.5f, 528), new(180, 0.5f, 528), new(180, 0.5f, 828), new(-180, 0.5f, 828), new(-180, 0.5f, 528)
            };

            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "street_downtown", displayName = "Downtown Street Race", primaryMode = RaceMode.StreetRace, isLoop = true, waypoints = streetWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "highway_ring", displayName = "Apex Ring Highway Blitz", primaryMode = RaceMode.HighwayRace, isLoop = true, waypoints = ringWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "checkpoint_city", displayName = "City Checkpoint Dash", primaryMode = RaceMode.CheckpointRace, isLoop = false, waypoints = streetWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "circuit_race", displayName = "Apex Grand Circuit", primaryMode = RaceMode.CircuitRace, isLoop = true, waypoints = circuitWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "time_trial", displayName = "Grand Circuit Time Trial", primaryMode = RaceMode.TimeTrial, isLoop = true, waypoints = circuitWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "ai_championship", displayName = "Apex AI Championship", primaryMode = RaceMode.AIChampionship, isLoop = true, waypoints = circuitWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "drag_strip", displayName = "Avenue Quarter-Mile Drag", primaryMode = RaceMode.DragRace, isLoop = false, waypoints = new List<Vector3> { new(0, 0.5f, -340), new(0, 0.5f, -120), new(0, 0.5f, 120), new(0, 0.5f, 340) } });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "drift_comp", displayName = "Downtown Drift Showcase", primaryMode = RaceMode.DriftCompetition, isLoop = true, waypoints = streetWaypoints });
            RoadNetwork.RaceRoutes.Add(new RoadRoute { routeId = "offroad_rally", displayName = "Pinecrest Mountain Pass Rally", primaryMode = RaceMode.OffRoadRace, isLoop = true, waypoints = mountainWaypoints });

            RoadNetwork.PointsOfInterest.Add(new WorldPOI { id = "poi_dealership", displayName = "Apex Motors Dealership", poiType = "Dealership", district = DistrictType.DealershipPlaza, position = new Vector3(60f, 0.5f, 42f), headingDeg = 180f });
            RoadNetwork.PointsOfInterest.Add(new WorldPOI { id = "poi_garage", displayName = "Downtown Tune & Garage", poiType = "Garage", district = DistrictType.Downtown, position = new Vector3(-180f, 0.5f, -72f) });
            RoadNetwork.PointsOfInterest.Add(new WorldPOI { id = "poi_petrol_0", displayName = "Downtown Apex Fuel Station", poiType = "PetrolStation", district = DistrictType.Downtown, position = new Vector3(-60f, 0.5f, -66f) });
            RoadNetwork.PointsOfInterest.Add(new WorldPOI { id = "poi_petrol_1", displayName = "East Ring Fuel Station", poiType = "PetrolStation", district = DistrictType.HighwayLoop, position = new Vector3(360f, 0.5f, 34f) });
            RoadNetwork.PointsOfInterest.Add(new WorldPOI { id = "poi_circuit", displayName = "Apex Grand Circuit Paddock", poiType = "RaceStart", district = DistrictType.RacingCircuit, position = new Vector3(588f, 0.5f, -120f) });
            RoadNetwork.PointsOfInterest.Add(new WorldPOI { id = "poi_mountain", displayName = "Pinecrest Mountain Village", poiType = "RaceStart", district = DistrictType.ForestVillage, position = new Vector3(0f, 0.5f, 528f) });

            if (Streamer != null)
            {
                Streamer.RegisterChunk(DistrictType.RacingCircuit, "Apex Grand Circuit", new Vector3(740f, 0f, 0f), 950f, null, "District_Circuit");
                Streamer.RegisterChunk(DistrictType.ForestVillage, "Pinecrest Mountain Village", new Vector3(0f, 0f, 680f), 950f, null, "District_Mountain");
            }

            for (int i = -1; i <= 1; i++)
            {
                RoadNetwork.PedestrianSidewalkNodes.Add(new Vector3(i * 120f + 10f, 0.1f, -110f));
                RoadNetwork.PedestrianSidewalkNodes.Add(new Vector3(i * 120f + 10f, 0.1f, 110f));
            }
        }

        private void PlaceRealStreetLight(ApexAssetRegistry reg, Transform parent, Vector3 pos, float yawDeg, float scale)
        {
            if (reg.StreetLightCurved != null)
            {
                var pole = SpawnAsset(reg.StreetLightCurved, parent, "StreetLight", pos, Quaternion.Euler(0f, yawDeg, 0f), scale, false);
                GroundObjectFlush(pole, 0f);
            }
            var lObj = new GameObject("StreetLampLight");
            lObj.transform.SetParent(parent, false);
            lObj.transform.position = pos + Vector3.up * 7.8f;
            var l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 32f;
            l.intensity = 14f;
            l.color = new Color(1f, 0.86f, 0.62f);
            l.enabled = false;
            StreetLights.Add(l);
        }

        private static GameObject SpawnAsset(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, float uniformScale, bool ensureCollider)
        {
            if (prefab == null) return null;
            GameObject inst;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                if (inst == null) inst = Instantiate(prefab, parent);
            }
            else
            {
                inst = Instantiate(prefab, parent);
            }
#else
            inst = Instantiate(prefab, parent);
#endif
            inst.name = name;
            inst.transform.SetPositionAndRotation(pos, rot);
            inst.transform.localScale = Vector3.one * uniformScale;

            if (ensureCollider && inst.GetComponentInChildren<Collider>() == null)
            {
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh != null)
                    {
                        var mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
            }
            return inst;
        }

        private static float ComputeUniformScaleToTargetWidth(GameObject prefab, float targetSize)
        {
            if (prefab == null) return 1f;
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return 1f;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float maxXZ = Mathf.Max(b.size.x, b.size.z, 0.1f);
            return targetSize / maxXZ;
        }

        private static void GroundObjectFlush(GameObject go, float targetY)
        {
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float delta = targetY - b.min.y;
            go.transform.position += new Vector3(0f, delta, 0f);
        }
    }
}
