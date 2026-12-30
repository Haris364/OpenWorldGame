using System;
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;

namespace ApexHorizon.Vehicles
{
    [Serializable]
    public class VehicleSpec
    {
        public string id;
        public string displayName;
        public string category;
        public string sourceAttribution;
        public string assetPath;         // Path under Assets/ThirdParty/...
        public int price;
        public int requiredReputation;
        public float massKg = 1480f;
        public float motorTorqueNm = 2600f;
        public float brakeTorqueNm = 4200f;
        public float maxSpeedKmh = 240f;
        public float maxSteerAngle = 32f;
        public DrivetrainType drivetrain = DrivetrainType.RWD;
        public float suspensionSpring = 38000f;
        public float suspensionDamper = 4800f;
        public float antiRollForce = 6500f;
        public float gripFactor = 1.0f;
        public float fuelTankLiters = 65f;
        public bool isEmergencyVehicle = false;
        public Color defaultColor = new Color(0.75f, 0.09f, 0.12f);
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class VehicleCatalog
    {
        public static readonly Color[] PaintPalette = new Color[]
        {
            new Color(0.78f, 0.08f, 0.12f), // Carmine Red
            new Color(0.10f, 0.24f, 0.58f), // Cobalt Blue
            new Color(0.12f, 0.13f, 0.15f), // Graphite Metallic
            new Color(0.92f, 0.93f, 0.95f), // Pearl White
            new Color(0.95f, 0.68f, 0.08f), // Solar Amber
            new Color(0.08f, 0.48f, 0.26f), // British Racing Green
            new Color(0.45f, 0.12f, 0.58f), // Midnight Violet
            new Color(0.88f, 0.34f, 0.06f), // Sunset Orange
        };

        public static readonly string[] PaintNames = new string[]
        {
            "Carmine Red", "Cobalt Blue", "Graphite", "Pearl White",
            "Solar Amber", "Racing Green", "Midnight Violet", "Sunset Orange"
        };

        private static List<VehicleSpec> _vehicles;
        public static IReadOnlyList<VehicleSpec> All => _vehicles ??= BuildCatalog();

        public static VehicleSpec GetById(string id)
        {
            foreach (var v in All)
                if (v.id == id) return v;
            return All[0];
        }

        private static List<VehicleSpec> BuildCatalog()
        {
            return new List<VehicleSpec>
            {
                new VehicleSpec {
                    id = "khronos_concept", displayName = "Apex Concept GT (Hero PBR)", category = "Sports Coupe",
                    sourceAttribution = "Khronos Car Concept (CC BY 4.0, Darmstadt Graphics Group / Eric Chadwick)",
                    assetPath = "Assets/ThirdParty/Khronos/CarConcept/CarConcept.glb",
                    price = 65000, requiredReputation = 0, massKg = 1420f, motorTorqueNm = 3200f, brakeTorqueNm = 4800f,
                    maxSpeedKmh = 285f, drivetrain = DrivetrainType.AWD, gripFactor = 1.18f, defaultColor = PaintPalette[0]
                },
                new VehicleSpec {
                    id = "kenney_sedan", displayName = "Civic Tourer Sedan", category = "Street",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/sedan.fbx",
                    price = 14000, requiredReputation = 0, massKg = 1380f, motorTorqueNm = 2100f, brakeTorqueNm = 3600f,
                    maxSpeedKmh = 205f, drivetrain = DrivetrainType.FWD, gripFactor = 1.0f, defaultColor = PaintPalette[1]
                },
                new VehicleSpec {
                    id = "kenney_hatchback_sports", displayName = "Veloce RS Hatch", category = "Hot Hatch",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/hatchback-sports.fbx",
                    price = 22000, requiredReputation = 0, massKg = 1260f, motorTorqueNm = 2500f, brakeTorqueNm = 4100f,
                    maxSpeedKmh = 235f, drivetrain = DrivetrainType.FWD, gripFactor = 1.08f, defaultColor = PaintPalette[4]
                },
                new VehicleSpec {
                    id = "kenney_sedan_sports", displayName = "Monza S4 Sport", category = "Sports Sedan",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/sedan-sports.fbx",
                    price = 36000, requiredReputation = 150, massKg = 1460f, motorTorqueNm = 2950f, brakeTorqueNm = 4600f,
                    maxSpeedKmh = 265f, drivetrain = DrivetrainType.RWD, gripFactor = 1.12f, defaultColor = PaintPalette[0]
                },
                new VehicleSpec {
                    id = "kenney_suv", displayName = "Ridgeback 4x4 SUV", category = "Off-Road",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/suv.fbx",
                    price = 29000, requiredReputation = 100, massKg = 1920f, motorTorqueNm = 2900f, brakeTorqueNm = 4400f,
                    maxSpeedKmh = 200f, drivetrain = DrivetrainType.AWD, suspensionSpring = 46000f, gripFactor = 1.05f, defaultColor = PaintPalette[5]
                },
                new VehicleSpec {
                    id = "kenney_suv_luxury", displayName = "Sovereign V8 Luxury", category = "Luxury SUV",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/suv-luxury.fbx",
                    price = 52000, requiredReputation = 300, massKg = 2050f, motorTorqueNm = 3400f, brakeTorqueNm = 5000f,
                    maxSpeedKmh = 240f, drivetrain = DrivetrainType.AWD, suspensionSpring = 48000f, gripFactor = 1.10f, defaultColor = PaintPalette[2]
                },
                new VehicleSpec {
                    id = "kenney_race", displayName = "Apex GT3 Track", category = "Circuit Racer",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/race.fbx",
                    price = 95000, requiredReputation = 600, massKg = 1220f, motorTorqueNm = 3900f, brakeTorqueNm = 5800f,
                    maxSpeedKmh = 320f, drivetrain = DrivetrainType.RWD, gripFactor = 1.30f, defaultColor = PaintPalette[7]
                },
                new VehicleSpec {
                    id = "kenney_race_future", displayName = "Hyperion LM Prototype", category = "Hypercar",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/race-future.fbx",
                    price = 165000, requiredReputation = 1200, massKg = 1150f, motorTorqueNm = 4600f, brakeTorqueNm = 6500f,
                    maxSpeedKmh = 360f, drivetrain = DrivetrainType.AWD, gripFactor = 1.38f, defaultColor = PaintPalette[3]
                },
                new VehicleSpec {
                    id = "kenney_police", displayName = "Metro Interceptor", category = "Police",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/police.fbx",
                    price = 48000, requiredReputation = 250, massKg = 1620f, motorTorqueNm = 3300f, brakeTorqueNm = 5000f,
                    maxSpeedKmh = 275f, drivetrain = DrivetrainType.AWD, gripFactor = 1.16f, isEmergencyVehicle = true, defaultColor = PaintPalette[2]
                },
                new VehicleSpec {
                    id = "kenney_taxi", displayName = "Downtown Cab", category = "Commercial",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/taxi.fbx",
                    price = 16000, requiredReputation = 0, massKg = 1480f, motorTorqueNm = 2250f, brakeTorqueNm = 3800f,
                    maxSpeedKmh = 210f, drivetrain = DrivetrainType.RWD, gripFactor = 1.0f, defaultColor = PaintPalette[4]
                },
                new VehicleSpec {
                    id = "kenney_van", displayName = "Cargo Sprinter Van", category = "Commercial",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/van.fbx",
                    price = 19000, requiredReputation = 0, massKg = 1850f, motorTorqueNm = 2400f, brakeTorqueNm = 4000f,
                    maxSpeedKmh = 185f, drivetrain = DrivetrainType.RWD, gripFactor = 0.96f, defaultColor = PaintPalette[3]
                },
                new VehicleSpec {
                    id = "kenney_delivery", displayName = "Express Box Truck", category = "Logistics",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/delivery.fbx",
                    price = 28000, requiredReputation = 50, massKg = 2600f, motorTorqueNm = 3100f, brakeTorqueNm = 4800f,
                    maxSpeedKmh = 165f, drivetrain = DrivetrainType.RWD, gripFactor = 0.92f, defaultColor = PaintPalette[3]
                },
                new VehicleSpec {
                    id = "kenney_truck", displayName = "Titan Hauler", category = "Heavy",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/truck.fbx",
                    price = 42000, requiredReputation = 200, massKg = 3400f, motorTorqueNm = 4200f, brakeTorqueNm = 5600f,
                    maxSpeedKmh = 155f, drivetrain = DrivetrainType.AWD, gripFactor = 0.90f, defaultColor = PaintPalette[1]
                },
                new VehicleSpec {
                    id = "kenney_ambulance", displayName = "EMS Response Unit", category = "Emergency",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/ambulance.fbx",
                    price = 45000, requiredReputation = 250, massKg = 2400f, motorTorqueNm = 3000f, brakeTorqueNm = 4700f,
                    maxSpeedKmh = 195f, drivetrain = DrivetrainType.RWD, gripFactor = 0.98f, isEmergencyVehicle = true, defaultColor = PaintPalette[3]
                },
                new VehicleSpec {
                    id = "kenney_firetruck", displayName = "Metro Fire Engine", category = "Emergency",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/firetruck.fbx",
                    price = 68000, requiredReputation = 400, massKg = 4200f, motorTorqueNm = 4800f, brakeTorqueNm = 6200f,
                    maxSpeedKmh = 150f, drivetrain = DrivetrainType.AWD, gripFactor = 0.88f, isEmergencyVehicle = true, defaultColor = PaintPalette[0]
                },
                new VehicleSpec {
                    id = "kenney_garbage_truck", displayName = "Municipal Utility Truck", category = "Utility",
                    sourceAttribution = "Kenney Car Kit 3.1 (CC0 1.0)",
                    assetPath = "Assets/ThirdParty/Kenney/CarKit/FBX/garbage-truck.fbx",
                    price = 34000, requiredReputation = 100, massKg = 3800f, motorTorqueNm = 4100f, brakeTorqueNm = 5500f,
                    maxSpeedKmh = 140f, drivetrain = DrivetrainType.RWD, gripFactor = 0.88f, defaultColor = PaintPalette[5]
                }
            };
        }

        public static int GetUpgradeCost(int currentLevel)
        {
            return 1500 + (currentLevel * currentLevel * 1200) + currentLevel * 1000;
        }
    }
}
