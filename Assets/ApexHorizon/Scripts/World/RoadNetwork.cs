using System;
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;

namespace ApexHorizon.World
{
    [Serializable]
    public class WorldPOI
    {
        public string id;
        public string displayName;
        public string poiType; // "Dealership", "Garage", "PetrolStation", "RaceStart", "Parking"
        public DistrictType district;
        public Vector3 position;
        public float headingDeg;
    }

    [Serializable]
    public class TrafficSignalNode
    {
        public Vector3 position;
        public float cycleDuration = 16f;
        public float phaseOffset;

        public bool IsNorthSouthGreen(float time)
        {
            float t = (time + phaseOffset) % cycleDuration;
            return t < cycleDuration * 0.5f;
        }
    }

    [Serializable]
    public class RoadRoute
    {
        public string routeId;
        public string displayName;
        public RaceMode primaryMode;
        public bool isLoop;
        public float laneWidth = 4.2f;
        public float speedLimitKmh = 80f;
        public List<Vector3> waypoints = new List<Vector3>();
    }

    public class RoadNetwork : MonoBehaviour
    {
        public List<RoadRoute> TrafficLoops = new List<RoadRoute>();
        public List<RoadRoute> RaceRoutes = new List<RoadRoute>();
        public List<WorldPOI> PointsOfInterest = new List<WorldPOI>();
        public List<TrafficSignalNode> TrafficSignals = new List<TrafficSignalNode>();
        public List<Vector3> PedestrianSidewalkNodes = new List<Vector3>();

        public RoadRoute GetRaceRoute(RaceMode mode)
        {
            for (int i = 0; i < RaceRoutes.Count; i++)
            {
                if (RaceRoutes[i].primaryMode == mode)
                    return RaceRoutes[i];
            }
            return RaceRoutes.Count > 0 ? RaceRoutes[0] : null;
        }

        public WorldPOI FindNearestPOI(Vector3 pos, string poiType, out float distance)
        {
            WorldPOI best = null;
            distance = float.MaxValue;
            foreach (var poi in PointsOfInterest)
            {
                if (!string.IsNullOrEmpty(poiType) && poi.poiType != poiType) continue;
                float d = Vector3.Distance(pos, poi.position);
                if (d < distance)
                {
                    distance = d;
                    best = poi;
                }
            }
            return best;
        }

        public bool IsBlockedByRedLight(Vector3 pos, Vector3 forward, float time)
        {
            for (int i = 0; i < TrafficSignals.Count; i++)
            {
                var sig = TrafficSignals[i];
                Vector3 toSig = sig.position - pos;
                toSig.y = 0f;
                float dist = toSig.magnitude;
                if (dist > 4f && dist < 16f && Vector3.Dot(forward.normalized, toSig.normalized) > 0.7f)
                {
                    bool movingNS = Mathf.Abs(forward.z) >= Mathf.Abs(forward.x);
                    bool nsGreen = sig.IsNorthSouthGreen(time);
                    if (movingNS != nsGreen) return true;
                }
            }
            return false;
        }
    }
}
