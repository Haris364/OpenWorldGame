using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexHorizon.Core
{
    [Serializable]
    public class VehicleModelEntry
    {
        public string vehicleId;
        public string sourcePath;
        public string license;
        public GameObject modelPrefab;
    }

    /// <summary>
    /// Serialized runtime-safe registry of all verified third-party 3D models (CC BY 4.0 & CC0 1.0).
    /// Stored at Assets/ApexHorizon/Resources/ApexAssetRegistry.asset so Unity includes all
    /// referenced models, meshes, and textures in both Editor and standalone Windows builds
    /// with zero runtime dependence on AssetDatabase.
    /// </summary>
    [CreateAssetMenu(fileName = "ApexAssetRegistry", menuName = "Apex Horizon/Asset Registry")]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ApexAssetRegistry : ScriptableObject
    {
        public const string ResourcePath = "ApexAssetRegistry";
        public const string AssetFilePath = "Assets/ApexHorizon/Resources/ApexAssetRegistry.asset";

        [Header("Vehicles (16 Models: Khronos CC BY 4.0 + Kenney Car Kit CC0)")]
        public List<VehicleModelEntry> Vehicles = new List<VehicleModelEntry>();

        [Header("Quaternius Downtown City MegaKit (CC0 1.0)")]
        public GameObject BuildingLarge;
        public GameObject BuildingMedium;
        public GameObject BuildingSmall;
        public GameObject Street2Lane;
        public GameObject Street4WayIntersection;
        public GameObject StreetTIntersection;
        public GameObject StreetAsphalt9x9;
        public GameObject SidewalkStraight;
        public GameObject PropPlanter;
        public GameObject PropBollard;

        [Header("3DAssetsDev Petrol Station (CC0 1.0)")]
        public GameObject PetrolCanopySection;
        public GameObject PetrolCanopyColumn;
        public GameObject PetrolFuelPump;
        public GameObject PetrolPumpIsland;

        [Header("Kenney City Kit Roads (CC0 1.0)")]
        public GameObject RoadStraight;
        public GameObject RoadStraightBarrier;
        public GameObject RoadCrossroad;
        public GameObject RoadCurve;
        public GameObject RoadBridge;
        public GameObject StreetLightCurved;
        public GameObject StreetLightDouble;
        public GameObject TrafficLightHanging;
        public GameObject ConstructionBarrier;

        private static ApexAssetRegistry _cached;

        public static ApexAssetRegistry Load()
        {
            if (_cached == null)
                _cached = Resources.Load<ApexAssetRegistry>(ResourcePath);
            return _cached;
        }

        public GameObject GetVehicleModel(string vehicleId)
        {
            for (int i = 0; i < Vehicles.Count; i++)
            {
                if (Vehicles[i].vehicleId == vehicleId)
                    return Vehicles[i].modelPrefab;
            }
            return null;
        }
    }
}
