using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Vehicles;
using ApexHorizon.World;

namespace ApexHorizon.AI
{
    [System.Serializable]
    public struct SidewalkWaypoint
    {
        public Vector3 Position;
        public bool IsCrosswalkEntry;
    }

    /// <summary>
    /// Articulated pedestrian AI with sidewalk-only patrol loops, crosswalk vehicle-checking & waiting,
    /// whisker obstacle avoidance, and procedural walking limb animation.
    /// </summary>
    public class ArticulatedPedestrianAgent : MonoBehaviour
    {
        public List<SidewalkWaypoint> Path = new List<SidewalkWaypoint>();
        public int WaypointIndex;
        public float WalkSpeed = 1.55f;
        public RoadNetwork RoadNetwork;

        public Transform Torso;
        public Transform Head;
        public Transform LeftArmPivot;
        public Transform RightArmPivot;
        public Transform LeftLegPivot;
        public Transform RightLegPivot;

        public float CurrentSpeed { get; private set; }
        public bool IsWaitingAtCrosswalk { get; private set; }
        public bool IsAvoidingObstacle { get; private set; }
        public float MaxLegSwingObserved { get; private set; }
        public float DistanceWalked { get; private set; }

        private float _walkCycle;
        private float _baseTorsoY = 1.08f;

        private void Update()
        {
            TickPedestrian(Time.deltaTime, Time.time);
        }

        public void TickPedestrian(float dt, float worldTime)
        {
            if (Path == null || Path.Count < 2) return;

            SidewalkWaypoint targetWp = Path[WaypointIndex];
            Vector3 toTarget = targetWp.Position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist < 0.85f)
            {
                WaypointIndex = (WaypointIndex + 1) % Path.Count;
                return;
            }

            Vector3 desiredDir = toTarget.normalized;
            float targetSpeed = WalkSpeed;
            IsWaitingAtCrosswalk = false;
            IsAvoidingObstacle = false;

            // 1. Crosswalk safety check: wait at curb if a vehicle is approaching the crosswalk
            if (targetWp.IsCrosswalkEntry && dist < 3.5f)
            {
                if (IsVehicleApproachingCrosswalk(transform.position + desiredDir * 5.0f, 11f))
                {
                    targetSpeed = 0f;
                    IsWaitingAtCrosswalk = true;
                }
            }

            // 2. Forward & whisker obstacle avoidance (never walk into buildings, poles, or parked cars)
            if (targetSpeed > 0.1f)
            {
                Vector3 origin = transform.position + Vector3.up * 0.9f;
                bool hitCenter = Physics.Raycast(origin, desiredDir, out RaycastHit cHit, 2.0f) && cHit.collider.transform.root != transform;
                if (hitCenter)
                {
                    IsAvoidingObstacle = true;
                    Vector3 leftDir = Quaternion.Euler(0f, -45f, 0f) * desiredDir;
                    Vector3 rightDir = Quaternion.Euler(0f, 45f, 0f) * desiredDir;
                    bool leftFree = !Physics.Raycast(origin, leftDir, 2.0f);
                    bool rightFree = !Physics.Raycast(origin, rightDir, 2.0f);
                    if (leftFree) desiredDir = leftDir;
                    else if (rightFree) desiredDir = rightDir;
                    else targetSpeed = 0f;
                }
            }

            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, dt * 4.5f);

            if (CurrentSpeed > 0.05f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 7f);
                Vector3 step = transform.forward * (CurrentSpeed * dt);
                transform.position += step;
                DistanceWalked += step.magnitude;
            }

            AnimateWalkCycle(dt);
        }

        private bool IsVehicleApproachingCrosswalk(Vector3 crossCenter, float checkRadius)
        {
            var hits = Physics.OverlapSphere(crossCenter, checkRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].GetComponentInParent<ApexVehicleController>() != null)
                    return true;
            }
            return false;
        }

        private void AnimateWalkCycle(float dt)
        {
            float speedNorm = Mathf.Clamp01(CurrentSpeed / Mathf.Max(0.5f, WalkSpeed));
            if (speedNorm > 0.05f)
            {
                _walkCycle += dt * (4.2f + speedNorm * 2.4f);
            }
            else
            {
                _walkCycle = Mathf.Lerp(_walkCycle, 0f, dt * 6f);
            }

            float legAngle = Mathf.Sin(_walkCycle) * 28f * speedNorm;
            float armAngle = -Mathf.Sin(_walkCycle) * 22f * speedNorm;
            MaxLegSwingObserved = Mathf.Max(MaxLegSwingObserved, Mathf.Abs(legAngle));

            if (LeftLegPivot != null) LeftLegPivot.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            if (RightLegPivot != null) RightLegPivot.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
            if (LeftArmPivot != null) LeftArmPivot.localRotation = Quaternion.Euler(armAngle, 0f, 0f);
            if (RightArmPivot != null) RightArmPivot.localRotation = Quaternion.Euler(-armAngle, 0f, 0f);

            if (Torso != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.035f * speedNorm;
                Torso.localPosition = new Vector3(0f, _baseTorsoY + bob, 0f);
            }
        }
    }

    public static class PedestrianFactory
    {
        private static readonly Color[] JacketColors =
        {
            new Color(0.16f, 0.28f, 0.48f), // Navy
            new Color(0.58f, 0.16f, 0.18f), // Burgundy
            new Color(0.22f, 0.36f, 0.24f), // Olive
            new Color(0.24f, 0.24f, 0.28f), // Charcoal
            new Color(0.72f, 0.56f, 0.34f), // Tan coat
            new Color(0.42f, 0.22f, 0.46f)  // Plum
        };

        private static readonly Color[] PantsColors =
        {
            new Color(0.14f, 0.16f, 0.22f),
            new Color(0.18f, 0.17f, 0.16f),
            new Color(0.26f, 0.24f, 0.20f)
        };

        private static readonly Color[] SkinTones =
        {
            new Color(0.86f, 0.70f, 0.58f),
            new Color(0.74f, 0.55f, 0.42f),
            new Color(0.52f, 0.36f, 0.26f)
        };

        public static ArticulatedPedestrianAgent SpawnArticulatedPedestrian(Transform parent, string name, Vector3 position, int styleIndex)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(position.x, 0.02f, position.z);

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.88f, 0f);
            col.radius = 0.26f;
            col.height = 1.74f;

            var jacketMat = ApexVehicleFactory.CreateUrpMaterial(JacketColors[styleIndex % JacketColors.Length], 0.05f, 0.28f);
            var pantsMat = ApexVehicleFactory.CreateUrpMaterial(PantsColors[styleIndex % PantsColors.Length], 0.02f, 0.20f);
            var skinMat = ApexVehicleFactory.CreateUrpMaterial(SkinTones[styleIndex % SkinTones.Length], 0.0f, 0.32f);
            var hairMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.12f, 0.10f, 0.09f), 0.05f, 0.35f);
            var shoeMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.08f, 0.08f, 0.09f), 0.1f, 0.4f);

            var agent = root.AddComponent<ArticulatedPedestrianAgent>();

            // Unscaled UpperBodyPivot (prevents torso scale from shrinking head/arms!)
            var upperBody = new GameObject("UpperBodyPivot");
            upperBody.transform.SetParent(root.transform, false);
            upperBody.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            agent.Torso = upperBody.transform;

            // Torso mesh (hips to shoulders)
            CreateLimbPart(upperBody.transform, "TorsoMesh", PrimitiveType.Cube, Vector3.zero, new Vector3(0.40f, 0.56f, 0.22f), jacketMat);

            // Neck + Head + Hair (unscaled true human proportions)
            CreateLimbPart(upperBody.transform, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.11f, 0.06f, 0.11f), skinMat);
            var head = CreateLimbPart(upperBody.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.45f, 0f), new Vector3(0.23f, 0.26f, 0.23f), skinMat);
            CreateLimbPart(upperBody.transform, "Hair", PrimitiveType.Sphere, new Vector3(0f, 0.50f, -0.02f), new Vector3(0.24f, 0.18f, 0.24f), hairMat);
            agent.Head = head.transform;

            // Arms with shoulder pivots (unscaled!)
            agent.LeftArmPivot = CreatePivotedLimb(upperBody.transform, "LeftArmPivot", new Vector3(-0.27f, 0.22f, 0f), new Vector3(0f, -0.26f, 0f), new Vector3(0.11f, 0.52f, 0.11f), jacketMat, skinMat, false);
            agent.RightArmPivot = CreatePivotedLimb(upperBody.transform, "RightArmPivot", new Vector3( 0.27f, 0.22f, 0f), new Vector3(0f, -0.26f, 0f), new Vector3(0.11f, 0.52f, 0.11f), jacketMat, skinMat, false);

            // Legs with hip pivots + shoes
            agent.LeftLegPivot = CreatePivotedLimb(root.transform, "LeftLegPivot", new Vector3(-0.11f, 0.80f, 0f), new Vector3(0f, -0.38f, 0f), new Vector3(0.14f, 0.74f, 0.15f), pantsMat, shoeMat, true);
            agent.RightLegPivot = CreatePivotedLimb(root.transform, "RightLegPivot", new Vector3( 0.11f, 0.80f, 0f), new Vector3(0f, -0.38f, 0f), new Vector3(0.14f, 0.74f, 0.15f), pantsMat, shoeMat, true);

            return agent;
        }

        private static Transform CreatePivotedLimb(Transform parent, string pivotName, Vector3 pivotLocalPos, Vector3 meshOffset, Vector3 meshScale, Material mainMat, Material tipMat, bool isLeg)
        {
            var pivot = new GameObject(pivotName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pivotLocalPos;

            CreateLimbPart(pivot.transform, "Segment", PrimitiveType.Cube, meshOffset, meshScale, mainMat);
            if (isLeg)
                CreateLimbPart(pivot.transform, "Shoe", PrimitiveType.Cube, new Vector3(0f, -0.76f, 0.05f), new Vector3(0.14f, 0.09f, 0.24f), tipMat);
            else
                CreateLimbPart(pivot.transform, "Hand", PrimitiveType.Sphere, new Vector3(0f, -0.56f, 0f), new Vector3(0.09f, 0.10f, 0.09f), tipMat);

            return pivot.transform;
        }

        private static GameObject CreateLimbPart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (Application.isPlaying) Object.Destroy(go.GetComponent<Collider>());
            else Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Builds realistic Downtown sidewalk patrol loops (strictly on sidewalks at ±10.2m from avenue centerlines,
        /// with dedicated intersection crosswalk crossings at z = -108 / 0 / +108).
        /// </summary>
        public static List<List<SidewalkWaypoint>> BuildDowntownSidewalkLoops()
        {
            var loops = new List<List<SidewalkWaypoint>>();

            // Loop 1: Central Boulevard West & East Sidewalks with Crosswalks at Z=-106 & Z=+106
            loops.Add(new List<SidewalkWaypoint>
            {
                new SidewalkWaypoint { Position = new Vector3(-9.8f, 0.02f, -106f), IsCrosswalkEntry = false },
                new SidewalkWaypoint { Position = new Vector3(-9.8f, 0.02f,  106f), IsCrosswalkEntry = true  },
                new SidewalkWaypoint { Position = new Vector3( 9.8f, 0.02f,  106f), IsCrosswalkEntry = false },
                new SidewalkWaypoint { Position = new Vector3( 9.8f, 0.02f, -106f), IsCrosswalkEntry = true  }
            });

            // Loop 2: East Avenue (+120) Sidewalks with Crosswalks
            loops.Add(new List<SidewalkWaypoint>
            {
                new SidewalkWaypoint { Position = new Vector3(110.2f, 0.02f, -106f), IsCrosswalkEntry = false },
                new SidewalkWaypoint { Position = new Vector3(110.2f, 0.02f,  106f), IsCrosswalkEntry = true  },
                new SidewalkWaypoint { Position = new Vector3(129.8f, 0.02f,  106f), IsCrosswalkEntry = false },
                new SidewalkWaypoint { Position = new Vector3(129.8f, 0.02f, -106f), IsCrosswalkEntry = true  }
            });

            // Loop 3: West Avenue (-120) Sidewalks with Crosswalks
            loops.Add(new List<SidewalkWaypoint>
            {
                new SidewalkWaypoint { Position = new Vector3(-129.8f, 0.02f, -106f), IsCrosswalkEntry = false },
                new SidewalkWaypoint { Position = new Vector3(-129.8f, 0.02f,  106f), IsCrosswalkEntry = true  },
                new SidewalkWaypoint { Position = new Vector3(-110.2f, 0.02f,  106f), IsCrosswalkEntry = false },
                new SidewalkWaypoint { Position = new Vector3(-110.2f, 0.02f, -106f), IsCrosswalkEntry = true  }
            });

            return loops;
        }
    }
}
