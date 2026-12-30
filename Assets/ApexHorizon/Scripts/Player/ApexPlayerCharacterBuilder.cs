using UnityEngine;
using ApexHorizon.Vehicles;

namespace ApexHorizon.Player
{
    /// <summary>
    /// Builds a detailed, multi-joint articulated 3D human driver character (jacket, collar, belt,
    /// head, hair, sunglasses, upper/lower arms with elbows & driving gloves, upper/lower legs with
    /// knees & sneakers) with CharacterController and 3rd/1st-person camera anchors.
    /// </summary>
    public static class ApexPlayerCharacterBuilder
    {
        public static ApexPlayerController SpawnPlayerCharacter(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            var root = new GameObject("ApexPlayerCharacter");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, rotation);

            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.88f, 0f);
            cc.radius = 0.28f;
            cc.height = 1.76f;
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;

            var ctrl = root.AddComponent<ApexPlayerController>();

            // Realistic motorsport casual wardrobe materials
            var jacketMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.14f, 0.16f, 0.20f), 0.10f, 0.38f); // Dark leather racing jacket
            var stripeMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.82f, 0.12f, 0.14f), 0.08f, 0.40f); // Red motorsport stripe
            var jeansMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.16f, 0.22f, 0.32f), 0.02f, 0.18f);
            var skinMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.84f, 0.67f, 0.54f), 0.0f, 0.32f);
            var hairMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.10f, 0.08f, 0.07f), 0.05f, 0.35f);
            var glassMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.04f, 0.05f, 0.07f), 0.6f, 0.92f);
            var gloveMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.12f, 0.10f, 0.10f), 0.08f, 0.42f);
            var shoeMat = ApexVehicleFactory.CreateUrpMaterial(new Color(0.90f, 0.90f, 0.92f), 0.05f, 0.35f);

            var visualRoot = new GameObject("CharacterVisuals");
            visualRoot.transform.SetParent(root.transform, false);
            ctrl.VisualRoot = visualRoot.transform;

            // Pelvis (unscaled pivot at hip height 0.84m)
            var pelvis = new GameObject("PelvisPivot");
            pelvis.transform.SetParent(visualRoot.transform, false);
            pelvis.transform.localPosition = new Vector3(0f, 0.84f, 0f);
            CreateMeshPart(pelvis.transform, "PelvisMesh", PrimitiveType.Cube, Vector3.zero, new Vector3(0.36f, 0.14f, 0.21f), jeansMat);
            CreateMeshPart(pelvis.transform, "Belt", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.375f, 0.045f, 0.225f), gloveMat);

            // UpperBodyPivot (unscaled — prevents torso scale from shrinking head/arms!)
            var upperBody = new GameObject("UpperBodyPivot");
            upperBody.transform.SetParent(pelvis.transform, false);
            upperBody.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            ctrl.UpperBodyPivot = upperBody.transform;

            CreateMeshPart(upperBody.transform, "JacketTorso", PrimitiveType.Cube, Vector3.zero, new Vector3(0.41f, 0.50f, 0.23f), jacketMat);
            CreateMeshPart(upperBody.transform, "RacingStripeL", PrimitiveType.Cube, new Vector3(-0.12f, 0f, 0.118f), new Vector3(0.05f, 0.48f, 0.01f), stripeMat);
            CreateMeshPart(upperBody.transform, "RacingStripeR", PrimitiveType.Cube, new Vector3( 0.12f, 0f, 0.118f), new Vector3(0.05f, 0.48f, 0.01f), stripeMat);
            CreateMeshPart(upperBody.transform, "Collar", PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.18f, 0.04f, 0.18f), jacketMat);

            // Head group (hidden in First-Person character view so it never clips camera!)
            var headGroup = new GameObject("HeadGroup");
            headGroup.transform.SetParent(upperBody.transform, false);
            headGroup.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            ctrl.HeadGroup = headGroup;

            CreateMeshPart(headGroup.transform, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.11f, 0.06f, 0.11f), skinMat);
            CreateMeshPart(headGroup.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0f), new Vector3(0.22f, 0.25f, 0.23f), skinMat);
            CreateMeshPart(headGroup.transform, "Hair", PrimitiveType.Sphere, new Vector3(0f, 0.20f, -0.02f), new Vector3(0.23f, 0.17f, 0.23f), hairMat);
            CreateMeshPart(headGroup.transform, "Sunglasses", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.11f), new Vector3(0.18f, 0.055f, 0.04f), glassMat);

            // Articulated Arms (Shoulder -> UpperArm -> Elbow -> Forearm -> Glove)
            ctrl.LeftArmPivot = BuildArticulatedArm(upperBody.transform, "LeftArm", new Vector3(-0.26f, 0.20f, 0f), jacketMat, gloveMat, out ctrl.LeftElbowPivot);
            ctrl.RightArmPivot = BuildArticulatedArm(upperBody.transform, "RightArm", new Vector3( 0.26f, 0.20f, 0f), jacketMat, gloveMat, out ctrl.RightElbowPivot);

            // Articulated Legs (Hip -> Thigh -> Knee -> Shin -> Sneaker)
            ctrl.LeftLegPivot = BuildArticulatedLeg(pelvis.transform, "LeftLeg", new Vector3(-0.11f, -0.04f, 0f), jeansMat, shoeMat, out ctrl.LeftKneePivot);
            ctrl.RightLegPivot = BuildArticulatedLeg(pelvis.transform, "RightLeg", new Vector3( 0.11f, -0.04f, 0f), jeansMat, shoeMat, out ctrl.RightKneePivot);

            // Camera anchors
            var camTarget = new GameObject("ThirdPersonTarget");
            camTarget.transform.SetParent(root.transform, false);
            camTarget.transform.localPosition = new Vector3(0f, 1.48f, 0f);
            ctrl.ThirdPersonCameraTarget = camTarget.transform;

            var fpEye = new GameObject("FirstPersonEye");
            fpEye.transform.SetParent(root.transform, false);
            fpEye.transform.localPosition = new Vector3(0f, 1.60f, 0.14f);
            ctrl.FirstPersonEyeAnchor = fpEye.transform;

            return ctrl;
        }

        private static Transform BuildArticulatedArm(Transform parent, string prefix, Vector3 shoulderPos, Material sleeveMat, Material gloveMat, out Transform elbowPivot)
        {
            var shoulder = new GameObject($"{prefix}Shoulder");
            shoulder.transform.SetParent(parent, false);
            shoulder.transform.localPosition = shoulderPos;

            CreateMeshPart(shoulder.transform, $"{prefix}Upper", PrimitiveType.Cube, new Vector3(0f, -0.14f, 0f), new Vector3(0.11f, 0.28f, 0.11f), sleeveMat);

            var elbow = new GameObject($"{prefix}Elbow");
            elbow.transform.SetParent(shoulder.transform, false);
            elbow.transform.localPosition = new Vector3(0f, -0.28f, 0f);
            elbowPivot = elbow.transform;

            CreateMeshPart(elbow.transform, $"{prefix}Forearm", PrimitiveType.Cube, new Vector3(0f, -0.13f, 0f), new Vector3(0.095f, 0.26f, 0.095f), sleeveMat);
            CreateMeshPart(elbow.transform, $"{prefix}Hand", PrimitiveType.Sphere, new Vector3(0f, -0.27f, 0f), new Vector3(0.09f, 0.10f, 0.09f), gloveMat);
            return shoulder.transform;
        }

        private static Transform BuildArticulatedLeg(Transform parent, string prefix, Vector3 hipPos, Material pantsMat, Material shoeMat, out Transform kneePivot)
        {
            var hip = new GameObject($"{prefix}Hip");
            hip.transform.SetParent(parent, false);
            hip.transform.localPosition = hipPos;

            CreateMeshPart(hip.transform, $"{prefix}Thigh", PrimitiveType.Cube, new Vector3(0f, -0.20f, 0f), new Vector3(0.15f, 0.40f, 0.16f), pantsMat);

            var knee = new GameObject($"{prefix}Knee");
            knee.transform.SetParent(hip.transform, false);
            knee.transform.localPosition = new Vector3(0f, -0.40f, 0f);
            kneePivot = knee.transform;

            CreateMeshPart(knee.transform, $"{prefix}Shin", PrimitiveType.Cube, new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.38f, 0.14f), pantsMat);
            CreateMeshPart(knee.transform, $"{prefix}Sneaker", PrimitiveType.Cube, new Vector3(0f, -0.39f, 0.05f), new Vector3(0.14f, 0.09f, 0.26f), shoeMat);
            return hip.transform;
        }

        private static GameObject CreateMeshPart(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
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
    }
}
