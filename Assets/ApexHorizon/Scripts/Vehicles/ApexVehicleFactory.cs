using System;
using System.Collections.Generic;
using UnityEngine;
using ApexHorizon.Core;

namespace ApexHorizon.Vehicles
{
    /// <summary>
    /// Unified vehicle factory that builds consistent-scale, URP-shaded, WheelCollider-equipped vehicles
    /// from the verified CC BY 4.0 (Khronos Car Concept) and CC0 1.0 (Kenney Car Kit 3.1) 3D models.
    /// Uses original imported wheel meshes (zero duplicate primitive cylinders), separates non-spinning
    /// brake calipers into steering/suspension hubs, and computes WheelCollider placement & radius
    /// from exact vehicle-root-local geometry.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ApexVehicleFactory
    {
        private static Shader _urpLitShader;

        public static Shader GetUrpLitShader()
        {
            if (_urpLitShader == null)
            {
                _urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_urpLitShader == null) _urpLitShader = Shader.Find("Standard");
            }
            return _urpLitShader;
        }

        public static ApexVehicleController SpawnVehicle(
            string vehicleId,
            Vector3 position,
            Quaternion rotation,
            bool isPlayer,
            VehicleCustomizationData custom = null,
            Transform parent = null)
        {
            var spec = VehicleCatalog.GetById(vehicleId);
            var root = new GameObject($"Vehicle_{spec.id}_{(isPlayer ? "Player" : "AI")}");
            if (parent != null) root.transform.SetParent(parent, false);

            // Build hierarchy at origin/identity first so all local-space geometry measurements are 100% exact
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = spec.massKg;

            var visualRoot = new GameObject("VisualBody");
            visualRoot.transform.SetParent(root.transform, false);

            Color paintColor = custom != null && custom.paintIndex >= 0 && custom.paintIndex < VehicleCatalog.PaintPalette.Length
                ? VehicleCatalog.PaintPalette[custom.paintIndex]
                : spec.defaultColor;
            float metallic = custom != null ? custom.metallic : 0.78f;
            float smoothness = custom != null ? custom.smoothness : 0.86f;

            var importedModel = TryAttachImportedModel(spec, root.transform, visualRoot.transform, paintColor, metallic, smoothness);
            if (importedModel == null)
            {
                BuildDetailedProceduralBody(visualRoot.transform, spec, paintColor, metallic, smoothness);
            }

            // Compute exact body local bounds for tight, non-clipping chassis collider
            Bounds bodyBounds = ComputeLocalBounds(root.transform, visualRoot.transform);
            var bodyColliderObj = new GameObject("ChassisCollider");
            bodyColliderObj.transform.SetParent(root.transform, false);
            var box = bodyColliderObj.AddComponent<BoxCollider>();
            float chassisBottom = Mathf.Max(bodyBounds.min.y + 0.28f, 0.30f);
            float chassisHeight = Mathf.Max(0.65f, bodyBounds.max.y - chassisBottom);
            box.center = new Vector3(bodyBounds.center.x, chassisBottom + chassisHeight * 0.5f, bodyBounds.center.z);
            box.size = new Vector3(Mathf.Clamp(bodyBounds.size.x * 0.88f, 1.4f, 2.4f), chassisHeight, Mathf.Clamp(bodyBounds.size.z * 0.94f, 3.2f, 5.4f));

            // Optional upgrade spoiler
            if (custom != null && custom.hasSpoiler)
            {
                AttachSpoiler(visualRoot.transform, paintColor);
            }

            var controller = root.AddComponent<ApexVehicleController>();
            controller.IsPlayerVehicle = isPlayer;

            // Bind real imported wheel assemblies (0 duplicate primitive wheels when imported wheels exist!)
            BuildWheelRigFromImportedGeometry(root.transform, importedModel, controller);

            // Headlights & Brake lights
            controller.Headlights = new Light[2];
            controller.BrakeLights = new Light[2];
            float frontZ = bodyBounds.max.z + 0.05f;
            float rearZ = bodyBounds.min.z - 0.05f;
            for (int s = 0; s < 2; s++)
            {
                float x = (s == 0 ? -1f : 1f) * (bodyBounds.extents.x * 0.68f);
                var hlObj = new GameObject($"Headlight_{s}");
                hlObj.transform.SetParent(root.transform, false);
                hlObj.transform.localPosition = new Vector3(x, 0.66f, frontZ);
                hlObj.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                var hl = hlObj.AddComponent<Light>();
                hl.type = LightType.Spot;
                hl.range = 65f;
                hl.spotAngle = 58f;
                hl.intensity = 22f;
                hl.color = new Color(1f, 0.96f, 0.88f);
                hl.enabled = false;
                controller.Headlights[s] = hl;

                var blObj = new GameObject($"BrakeLight_{s}");
                blObj.transform.SetParent(root.transform, false);
                blObj.transform.localPosition = new Vector3(x, 0.70f, rearZ);
                var bl = blObj.AddComponent<Light>();
                bl.type = LightType.Point;
                bl.range = 5.5f;
                bl.intensity = 4.5f;
                bl.color = new Color(1f, 0.08f, 0.05f);
                bl.enabled = false;
                controller.BrakeLights[s] = bl;
            }

            if (spec.isEmergencyVehicle && spec.id.Contains("police"))
            {
                controller.PoliceStrobes = new Light[2];
                for (int s = 0; s < 2; s++)
                {
                    var stObj = new GameObject($"PoliceStrobe_{s}");
                    stObj.transform.SetParent(root.transform, false);
                    stObj.transform.localPosition = new Vector3(s == 0 ? -0.35f : 0.35f, bodyBounds.max.y + 0.12f, 0.1f);
                    var l = stObj.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.range = 18f;
                    l.intensity = 12f;
                    l.color = s == 0 ? new Color(0.1f, 0.35f, 1f) : new Color(1f, 0.1f, 0.1f);
                    controller.PoliceStrobes[s] = l;
                }
            }

            // Cockpit & Hood camera anchors
            var hoodAnchor = new GameObject("HoodCameraAnchor");
            hoodAnchor.transform.SetParent(root.transform, false);
            hoodAnchor.transform.localPosition = new Vector3(0f, bodyBounds.max.y * 0.84f, bodyBounds.max.z * 0.42f);
            controller.HoodCameraAnchor = hoodAnchor.transform;

            var cockpitAnchor = new GameObject("CockpitCameraAnchor");
            cockpitAnchor.transform.SetParent(root.transform, false);
            float cockpitEyeY = Mathf.Clamp(bodyBounds.max.y * 0.83f, 1.04f, 1.38f);
            cockpitAnchor.transform.localPosition = new Vector3(-0.34f, cockpitEyeY, 0.02f);
            controller.CockpitCameraAnchor = cockpitAnchor.transform;

            if (isPlayer)
            {
                BuildCockpitInteriorAndMirror(root.transform, controller, cockpitEyeY);
                AttachExhaustSmokeAndHeatHaze(root.transform, controller, rearZ);
                var playerInput = root.AddComponent<PlayerVehicleInputProvider>();
                controller.SetInputProvider(playerInput);
            }

            controller.ApplySpec(spec, custom);

            // Finally place assembled vehicle at requested world position & rotation
            root.transform.SetPositionAndRotation(position, rotation);
            return controller;
        }

        private static void BuildWheelRigFromImportedGeometry(Transform root, GameObject importedModel, ApexVehicleController controller)
        {
            Transform[] foundWheels = new Transform[4];   // FL, FR, RL, RR
            Transform[] foundCalipers = new Transform[4]; // Optional non-spinning BrakePads (Khronos CarConcept)

            if (importedModel != null)
            {
                FindImportedWheelNodes(importedModel.transform, foundWheels, foundCalipers);
            }

            bool hasAllImportedWheels = foundWheels[0] != null && foundWheels[1] != null && foundWheels[2] != null && foundWheels[3] != null;

            Vector3[] fallbackOffsets =
            {
                new Vector3(-0.84f, 0.36f,  1.36f),
                new Vector3( 0.84f, 0.36f,  1.36f),
                new Vector3(-0.84f, 0.36f, -1.34f),
                new Vector3( 0.84f, 0.36f, -1.34f),
            };

            string[] names = { "FL", "FR", "RL", "RR" };
            const float suspensionDistance = 0.20f;
            const float targetPos = 0.50f;

            for (int i = 0; i < 4; i++)
            {
                Vector3 wheelCenterLocal;
                float wheelRadius;

                if (hasAllImportedWheels)
                {
                    Bounds wb = ComputeLocalBounds(root, foundWheels[i]);
                    wheelCenterLocal = wb.center;
                    wheelRadius = Mathf.Clamp(wb.extents.y, 0.24f, 0.58f);
                }
                else
                {
                    wheelCenterLocal = fallbackOffsets[i];
                    wheelRadius = 0.36f;
                }

                // Place WheelCollider slightly above rest wheelCenter so at targetPosition (0.5) the tire rests flush on y=0
                var wcObj = new GameObject($"WheelCollider_{names[i]}");
                wcObj.transform.SetParent(root, false);
                wcObj.transform.localPosition = new Vector3(
                    wheelCenterLocal.x,
                    wheelCenterLocal.y + suspensionDistance * targetPos,
                    wheelCenterLocal.z);
                var wc = wcObj.AddComponent<WheelCollider>();
                wc.radius = wheelRadius;
                wc.mass = 22f;
                wc.wheelDampingRate = 0.25f;
                wc.suspensionDistance = suspensionDistance;
                controller.WheelColliders[i] = wc;

                // Clean world-aligned Hub (steers + follows suspension) -> SpinPivot (pure local-X RPM rotation)
                var hubObj = new GameObject($"WheelHub_{names[i]}");
                hubObj.transform.SetParent(root, false);
                hubObj.transform.localPosition = wheelCenterLocal;
                hubObj.transform.localRotation = Quaternion.identity;
                controller.WheelHubs[i] = hubObj.transform;

                var spinObj = new GameObject($"WheelSpinPivot_{names[i]}");
                spinObj.transform.SetParent(hubObj.transform, false);
                spinObj.transform.localPosition = Vector3.zero;
                spinObj.transform.localRotation = Quaternion.identity;
                controller.WheelVisuals[i] = spinObj.transform;

                if (hasAllImportedWheels)
                {
                    // Reparent non-spinning brake caliper onto hub FIRST (if it was a child of the wheel node)
                    if (foundCalipers[i] != null)
                        foundCalipers[i].SetParent(hubObj.transform, true);

                    // Reparent the real imported wheel (tire + rim + brake disc) onto the spin pivot
                    foundWheels[i].SetParent(spinObj.transform, true);
                }
                else
                {
                    // Fallback procedural wheels ONLY when no imported model exists at all
                    BuildFallbackWheelMesh(spinObj.transform, wheelRadius);
                }
            }
        }

        private static void FindImportedWheelNodes(Transform modelRoot, Transform[] wheels, Transform[] calipers)
        {
            var all = modelRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (!t.gameObject.activeInHierarchy) continue;
                string n = t.name;
                string nl = n.ToLowerInvariant();

                // Ignore steering wheel & tailgate spare tire ("wheel-back" without left/right!)
                if (nl.Contains("steering")) continue;

                // 1. Khronos CarConcept exact caliper/pad nodes (non-spinning)
                if (nl.Contains("brakepad") || nl.Contains("caliper"))
                {
                    if (nl.Contains("frontl")) calipers[0] = t;
                    else if (nl.Contains("frontr")) calipers[1] = t;
                    else if (nl.Contains("rearl")) calipers[2] = t;
                    else if (nl.Contains("rearr")) calipers[3] = t;
                    continue;
                }

                // 2. Khronos CarConcept primary wheel assemblies (exact parent names: WheelFrontL, WheelFrontR, WheelRearL, WheelRearR)
                if (nl == "wheelfrontl") { wheels[0] = t; continue; }
                if (nl == "wheelfrontr") { wheels[1] = t; continue; }
                if (nl == "wheelrearl")  { wheels[2] = t; continue; }
                if (nl == "wheelrearr")  { wheels[3] = t; continue; }

                // 3. Kenney Car Kit 3.1 exact wheel names (preserves "wheel-back" SUV spare tire untouched!)
                if (nl == "wheel-front-left")  { wheels[0] = t; continue; }
                if (nl == "wheel-front-right") { wheels[1] = t; continue; }
                if (nl == "wheel-back-left")   { wheels[2] = t; continue; }
                if (nl == "wheel-back-right")  { wheels[3] = t; continue; }
            }
        }

        private static GameObject TryAttachImportedModel(VehicleSpec spec, Transform rootSpace, Transform visualRoot, Color paintColor, float metallic, float smoothness)
        {
            GameObject prefab = null;
            var registry = ApexAssetRegistry.Load();
            if (registry != null)
                prefab = registry.GetVehicleModel(spec.id);
            if (prefab == null)
                prefab = Resources.Load<GameObject>($"Vehicles/{spec.id}");
            if (prefab == null) return null;

            var inst = UnityEngine.Object.Instantiate(prefab, visualRoot);
            inst.name = "ImportedModel";

            // Disable ONLY trademark-bearing license plate nodes on Khronos CarConcept per CC BY 4.0 notice
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("license") || n.Contains("plate") || n.Contains("khronos") || n.Contains("3dcommerce"))
                {
                    t.gameObject.SetActive(false);
                }
            }

            // Normalize orientation, scale, and ground flush (y = 0) using exact root-local mesh geometry
            Bounds b = ComputeLocalBounds(rootSpace, inst.transform);
            if (b.size.z > 0.01f || b.size.x > 0.01f)
            {
                if (b.size.x > b.size.z * 1.15f)
                {
                    inst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    b = ComputeLocalBounds(rootSpace, inst.transform);
                }

                float longest = Mathf.Max(b.size.z, 0.5f);
                float targetLen = spec.category == "Heavy" || spec.category == "Emergency" ? 5.1f : 4.35f;
                float scale = targetLen / longest;
                inst.transform.localScale = Vector3.one * scale;

                b = ComputeLocalBounds(rootSpace, inst.transform);
                inst.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            }

            // Apply Clearcoat Metallic Flake car paint shader ONLY to body paint materials (preserve tire/rim/brake/glass/interior!)
            Shader clearcoatShader = Shader.Find("ApexHorizon/URP/ClearcoatCarPaint");
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                if (!r.gameObject.activeInHierarchy) continue;
                string objName = r.gameObject.name.ToLowerInvariant();
                if (objName.Contains("wheel") || objName.Contains("tire") || objName.Contains("rim") || objName.Contains("brake") || objName.Contains("glass") || objName.Contains("window") || objName.Contains("interior"))
                    continue;

                var mats = r.sharedMaterials;
                bool modified = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    var mat = mats[m];
                    if (mat == null) continue;
                    string mn = mat.name.ToLowerInvariant();
                    if (mn.Contains("paint") || mn.Contains("carpaint") || mn.Contains("carmine") || mn.Contains("body"))
                    {
                        if (clearcoatShader != null)
                        {
                            var cc = new Material(clearcoatShader);
                            cc.SetColor("_BaseColor", paintColor);
                            cc.SetColor("_FlopColor", paintColor * 0.35f);
                            cc.SetColor("_FlakeColor", Color.Lerp(paintColor, Color.white, 0.45f));
                            cc.SetFloat("_Metallic", Mathf.Max(0.75f, metallic));
                            cc.SetFloat("_Smoothness", Mathf.Clamp(smoothness * 0.78f, 0.45f, 0.75f));
                            cc.SetFloat("_FlakeScale", 340f);
                            cc.SetFloat("_FlakeStrength", 0.40f);
                            cc.SetFloat("_CoatStrength", 1.0f);
                            cc.SetFloat("_CoatSmoothness", 0.96f);
                            cc.enableInstancing = true;
                            mats[m] = cc;
                            modified = true;
                        }
                    }
                }
                if (modified) r.sharedMaterials = mats;
            }

            return inst;
        }

        public static Bounds ComputeLocalBounds(Transform rootSpace, Transform target)
        {
            var mfs = target.GetComponentsInChildren<MeshFilter>(false);
            bool init = false;
            Bounds result = default;
            Matrix4x4 worldToRoot = rootSpace.worldToLocalMatrix;

            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                if (mf.sharedMesh == null || !mf.gameObject.activeInHierarchy) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Matrix4x4 m = worldToRoot * mf.transform.localToWorldMatrix;
                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 p = m.MultiplyPoint3x4(c + new Vector3(sx * e.x, sy * e.y, sz * e.z));
                    if (!init) { result = new Bounds(p, Vector3.zero); init = true; }
                    else result.Encapsulate(p);
                }
            }
            return init ? result : new Bounds(Vector3.zero, Vector3.one * 0.7f);
        }

        private static void BuildFallbackWheelMesh(Transform spinPivot, float radius)
        {
            var wheelMat = CreateUrpMaterial(new Color(0.10f, 0.10f, 0.11f), 0.15f, 0.35f);
            var rimMat = CreateUrpMaterial(new Color(0.76f, 0.78f, 0.82f), 0.88f, 0.85f);

            var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.name = "FallbackTire";
            SafeDestroy(tire.GetComponent<Collider>());
            tire.transform.SetParent(spinPivot, false);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tire.transform.localScale = new Vector3(radius * 2f, 0.13f, radius * 2f);
            tire.GetComponent<Renderer>().sharedMaterial = wheelMat;

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "FallbackRim";
            SafeDestroy(rim.GetComponent<Collider>());
            rim.transform.SetParent(spinPivot, false);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            rim.transform.localScale = new Vector3(radius * 1.3f, 0.145f, radius * 1.3f);
            rim.GetComponent<Renderer>().sharedMaterial = rimMat;
        }

        private static void BuildDetailedProceduralBody(Transform visualRoot, VehicleSpec spec, Color paintColor, float metallic, float smoothness)
        {
            var paintMat = CreateUrpMaterial(paintColor, metallic, smoothness);
            var glassMat = CreateUrpMaterial(new Color(0.08f, 0.12f, 0.18f, 0.72f), 0.1f, 0.96f);
            var trimMat = CreateUrpMaterial(new Color(0.11f, 0.11f, 0.13f), 0.4f, 0.55f);

            CreatePart(visualRoot, "LowerBody", PrimitiveType.Cube, new Vector3(0f, 0.58f, 0f), new Vector3(1.88f, 0.56f, 4.35f), paintMat);
            CreatePart(visualRoot, "Cabin", PrimitiveType.Cube, new Vector3(0f, 1.15f, -0.15f), new Vector3(1.58f, 0.56f, 1.95f), glassMat);
            CreatePart(visualRoot, "FrontBumper", PrimitiveType.Cube, new Vector3(0f, 0.42f, 2.20f), new Vector3(1.86f, 0.28f, 0.16f), trimMat);
            CreatePart(visualRoot, "RearBumper", PrimitiveType.Cube, new Vector3(0f, 0.42f, -2.20f), new Vector3(1.86f, 0.28f, 0.16f), trimMat);
        }

        private static void BuildCockpitInteriorAndMirror(Transform root, ApexVehicleController controller, float eyeY = 1.06f)
        {
            float baseOffY = eyeY - 1.06f;

            var leatherMat = CreateUrpMaterial(new Color(0.08f, 0.08f, 0.10f), 0.12f, 0.36f);
            var alcantaraMat = CreateUrpMaterial(new Color(0.11f, 0.11f, 0.13f), 0.05f, 0.22f);
            var carbonMat = CreateUrpMaterial(new Color(0.14f, 0.15f, 0.17f), 0.45f, 0.68f);
            var chromeMat = CreateUrpMaterial(new Color(0.80f, 0.82f, 0.86f), 0.92f, 0.88f);
            var seatMat = CreateUrpMaterial(new Color(0.15f, 0.10f, 0.10f), 0.08f, 0.30f);
            var dialFaceMat = CreateUrpMaterial(new Color(0.03f, 0.04f, 0.06f), 0.10f, 0.80f);
            var needleMat = CreateUrpMaterial(new Color(0.95f, 0.14f, 0.10f), 0.2f, 0.7f);
            if (needleMat.HasProperty("_EmissionColor"))
            {
                needleMat.EnableKeyword("_EMISSION");
                needleMat.SetColor("_EmissionColor", new Color(1.0f, 0.18f, 0.10f) * 1.4f);
            }

            var dashGlowMat = CreateUrpMaterial(new Color(0.10f, 0.45f, 0.70f), 0.1f, 0.8f);
            if (dashGlowMat.HasProperty("_EmissionColor"))
            {
                dashGlowMat.EnableKeyword("_EMISSION");
                dashGlowMat.SetColor("_EmissionColor", new Color(0.18f, 0.72f, 1.0f) * 0.95f);
            }

            var interior = new GameObject("CockpitInterior");
            interior.transform.SetParent(root, false);
            var cockpitCtrl = interior.AddComponent<ApexCockpitController>();
            cockpitCtrl.Vehicle = controller;
            cockpitCtrl.DashGlowMaterial = dashGlowMat;

            // --- 1. Sculpted Upper & Lower Dashboard ---
            CreatePart(interior.transform, "DashUpperDeck", PrimitiveType.Cube,
                new Vector3(0f, 0.86f + baseOffY, 0.72f), new Vector3(1.52f, 0.14f, 0.46f), leatherMat);
            CreatePart(interior.transform, "DashLowerTrim", PrimitiveType.Cube,
                new Vector3(0f, 0.70f + baseOffY, 0.68f), new Vector3(1.50f, 0.22f, 0.34f), alcantaraMat);
            CreatePart(interior.transform, "DashAccentStrip", PrimitiveType.Cube,
                new Vector3(0f, 0.81f + baseOffY, 0.49f), new Vector3(1.44f, 0.014f, 0.02f), dashGlowMat);

            // --- 2. Instrument Binnacle Hood & Analog/Digital Gauges ---
            CreatePart(interior.transform, "InstrumentHood", PrimitiveType.Cube,
                new Vector3(-0.34f, 0.96f + baseOffY, 0.60f), new Vector3(0.42f, 0.03f, 0.24f), leatherMat);
            CreatePart(interior.transform, "InstrumentBackplate", PrimitiveType.Cube,
                new Vector3(-0.34f, 0.89f + baseOffY, 0.66f), new Vector3(0.38f, 0.13f, 0.02f), dialFaceMat);

            // Analog Tachometer (left dial) + rotating RPM needle
            var rpmDial = CreatePart(interior.transform, "RpmDialRing", PrimitiveType.Cylinder,
                new Vector3(-0.45f, 0.89f + baseOffY, 0.645f), new Vector3(0.095f, 0.008f, 0.095f), chromeMat);
            rpmDial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rpmFace = CreatePart(interior.transform, "RpmDialFace", PrimitiveType.Cylinder,
                new Vector3(-0.45f, 0.89f + baseOffY, 0.640f), new Vector3(0.084f, 0.008f, 0.084f), dialFaceMat);
            rpmFace.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var rpmPivot = new GameObject("RpmNeedlePivot");
            rpmPivot.transform.SetParent(interior.transform, false);
            rpmPivot.transform.localPosition = new Vector3(-0.45f, 0.89f + baseOffY, 0.632f);
            CreatePart(rpmPivot.transform, "RpmNeedle", PrimitiveType.Cube,
                new Vector3(0f, 0.018f, 0f), new Vector3(0.005f, 0.038f, 0.004f), needleMat);
            cockpitCtrl.RpmNeedlePivot = rpmPivot.transform;

            // Analog Speedometer (right dial) + rotating Speed needle
            var spdDial = CreatePart(interior.transform, "SpeedDialRing", PrimitiveType.Cylinder,
                new Vector3(-0.23f, 0.89f + baseOffY, 0.645f), new Vector3(0.095f, 0.008f, 0.095f), chromeMat);
            spdDial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spdFace = CreatePart(interior.transform, "SpeedDialFace", PrimitiveType.Cylinder,
                new Vector3(-0.23f, 0.89f + baseOffY, 0.640f), new Vector3(0.084f, 0.008f, 0.084f), dialFaceMat);
            spdFace.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var spdPivot = new GameObject("SpeedNeedlePivot");
            spdPivot.transform.SetParent(interior.transform, false);
            spdPivot.transform.localPosition = new Vector3(-0.23f, 0.89f + baseOffY, 0.632f);
            CreatePart(spdPivot.transform, "SpeedNeedle", PrimitiveType.Cube,
                new Vector3(0f, 0.018f, 0f), new Vector3(0.005f, 0.038f, 0.004f), needleMat);
            cockpitCtrl.SpeedNeedlePivot = spdPivot.transform;

            // Center Digital LCD Cluster (live km/h, Gear, Fuel)
            cockpitCtrl.SpeedDigitalText = CreateCockpitText(interior.transform, "DigitalSpeed",
                new Vector3(-0.34f, 0.915f + baseOffY, 0.630f), "000", 28, new Color(0.28f, 0.92f, 1.0f));
            cockpitCtrl.GearDigitalText = CreateCockpitText(interior.transform, "DigitalGear",
                new Vector3(-0.34f, 0.880f + baseOffY, 0.630f), "G1", 22, new Color(1.0f, 0.85f, 0.25f));
            cockpitCtrl.FuelDigitalText = CreateCockpitText(interior.transform, "DigitalFuel",
                new Vector3(-0.34f, 0.852f + baseOffY, 0.630f), "F 100%", 14, new Color(0.45f, 1.0f, 0.55f));

            // --- 3. Rotating 3-Spoke Steering Wheel & Column ---
            var col = CreatePart(interior.transform, "SteeringColumn", PrimitiveType.Cylinder,
                new Vector3(-0.34f, 0.84f + baseOffY, 0.51f), new Vector3(0.065f, 0.14f, 0.065f), carbonMat);
            col.transform.localRotation = Quaternion.Euler(72f, 0f, 0f);

            var wheelTiltHolder = new GameObject("SteeringWheelTiltHolder");
            wheelTiltHolder.transform.SetParent(interior.transform, false);
            wheelTiltHolder.transform.localPosition = new Vector3(-0.34f, 0.875f + baseOffY, 0.39f);
            wheelTiltHolder.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

            var wheelPivot = new GameObject("SteeringWheelPivot");
            wheelPivot.transform.SetParent(wheelTiltHolder.transform, false);
            cockpitCtrl.SteeringWheelPivot = wheelPivot.transform;

            // Center hub + 3 spokes + segmented circular rim
            var hub = CreatePart(wheelPivot.transform, "WheelHub", PrimitiveType.Cylinder,
                Vector3.zero, new Vector3(0.095f, 0.025f, 0.095f), leatherMat);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePart(wheelPivot.transform, "SpokeL", PrimitiveType.Cube, new Vector3(-0.08f, 0f, 0f), new Vector3(0.11f, 0.022f, 0.016f), chromeMat);
            CreatePart(wheelPivot.transform, "SpokeR", PrimitiveType.Cube, new Vector3( 0.08f, 0f, 0f), new Vector3(0.11f, 0.022f, 0.016f), chromeMat);
            CreatePart(wheelPivot.transform, "SpokeB", PrimitiveType.Cube, new Vector3(0f, -0.075f, 0f), new Vector3(0.024f, 0.10f, 0.016f), chromeMat);

            const int rimSegs = 16;
            const float rimRadius = 0.145f;
            for (int i = 0; i < rimSegs; i++)
            {
                float a = (i / (float)rimSegs) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * rimRadius, Mathf.Sin(a) * rimRadius, 0f);
                var seg = CreatePart(wheelPivot.transform, $"RimSeg_{i}", PrimitiveType.Cube,
                    pos, new Vector3(0.022f, 0.062f, 0.024f), i == 4 ? needleMat : leatherMat); // red top-center marker
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
            }

            // --- 4. Center Console, Infotainment Screen & Gear Shifter ---
            CreatePart(interior.transform, "CenterConsole", PrimitiveType.Cube,
                new Vector3(0f, 0.56f + baseOffY, 0.18f), new Vector3(0.28f, 0.24f, 1.08f), carbonMat);
            var screen = CreatePart(interior.transform, "InfotainmentScreen", PrimitiveType.Cube,
                new Vector3(0.02f, 0.88f + baseOffY, 0.62f), new Vector3(0.22f, 0.12f, 0.015f), dashGlowMat);
            screen.transform.localRotation = Quaternion.Euler(-12f, -8f, 0f);

            var shifter = CreatePart(interior.transform, "GearShifter", PrimitiveType.Cylinder,
                new Vector3(0f, 0.72f + baseOffY, 0.34f), new Vector3(0.018f, 0.08f, 0.018f), chromeMat);
            shifter.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            CreatePart(interior.transform, "ShiftKnob", PrimitiveType.Sphere,
                new Vector3(0f, 0.79f + baseOffY, 0.33f), Vector3.one * 0.045f, leatherMat);

            // --- 5. Driver & Passenger Bolstered Seats ---
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = side * 0.36f;
                string tag = side < 0 ? "Driver" : "Passenger";
                CreatePart(interior.transform, $"{tag}SeatBase", PrimitiveType.Cube,
                    new Vector3(sx, 0.48f + baseOffY, 0.02f), new Vector3(0.46f, 0.12f, 0.48f), seatMat);
                var back = CreatePart(interior.transform, $"{tag}SeatBack", PrimitiveType.Cube,
                    new Vector3(sx, 0.82f + baseOffY, -0.22f), new Vector3(0.44f, 0.64f, 0.10f), seatMat);
                back.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                CreatePart(interior.transform, $"{tag}Headrest", PrimitiveType.Cube,
                    new Vector3(sx, 1.15f + baseOffY, -0.30f), new Vector3(0.22f, 0.16f, 0.09f), leatherMat);
            }

            // --- 6. Interior Door Panels & A-Pillars ---
            for (int side = -1; side <= 1; side += 2)
            {
                float dx = side * 0.74f;
                CreatePart(interior.transform, side < 0 ? "DoorPanelL" : "DoorPanelR", PrimitiveType.Cube,
                    new Vector3(dx, 0.66f + baseOffY, 0.12f), new Vector3(0.08f, 0.46f, 1.18f), leatherMat);
                CreatePart(interior.transform, side < 0 ? "ArmrestL" : "ArmrestR", PrimitiveType.Cube,
                    new Vector3(dx - side * 0.04f, 0.68f + baseOffY, 0.14f), new Vector3(0.07f, 0.06f, 0.56f), alcantaraMat);
                var pillar = CreatePart(interior.transform, side < 0 ? "APillarL" : "APillarR", PrimitiveType.Cube,
                    new Vector3(side * 0.66f, 1.12f + baseOffY, 0.66f), new Vector3(0.055f, 0.52f, 0.075f), alcantaraMat);
                pillar.transform.localRotation = Quaternion.Euler(-38f, 0f, side * 12f);
            }

            // --- 7. Functional Rear-View Mirror + Left & Right Wing Mirrors ---
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? GetUrpLitShader();

            // Rear-view mirror (top center windshield)
            var rearRT = new RenderTexture(256, 96, 16) { name = "RearViewMirrorRT" };
            controller.MirrorRenderTexture = rearRT;
            cockpitCtrl.RearMirrorRT = rearRT;

            var rearCam = CreateMirrorCamera(root, "RearViewMirrorCamera",
                new Vector3(0f, 1.24f + baseOffY, -1.65f), Quaternion.Euler(2f, 180f, 0f), rearRT, 55f);
            controller.RearViewMirrorCamera = rearCam;
            cockpitCtrl.RearMirrorCamera = rearCam;

            CreatePart(interior.transform, "RearMirrorHousing", PrimitiveType.Cube,
                new Vector3(0f, 1.22f + baseOffY, 0.46f), new Vector3(0.24f, 0.075f, 0.025f), leatherMat);
            CreateMirrorSurface(interior.transform, "RearViewMirrorSurface",
                new Vector3(0f, 1.22f + baseOffY, 0.445f), new Vector3(-0.22f, 0.062f, 1f), Quaternion.identity, rearRT, unlitShader);

            // Left Wing Mirror
            var leftRT = new RenderTexture(192, 128, 16) { name = "LeftMirrorRT" };
            cockpitCtrl.LeftMirrorRT = leftRT;
            var leftCam = CreateMirrorCamera(root, "LeftMirrorCamera",
                new Vector3(-0.96f, 0.94f + baseOffY, 0.42f), Quaternion.Euler(3f, 192f, 0f), leftRT, 48f);
            controller.LeftMirrorCamera = leftCam;
            cockpitCtrl.LeftMirrorCamera = leftCam;

            CreatePart(interior.transform, "LeftWingMirrorHousing", PrimitiveType.Cube,
                new Vector3(-0.84f, 0.94f + baseOffY, 0.56f), new Vector3(0.18f, 0.105f, 0.04f), carbonMat);
            CreateMirrorSurface(interior.transform, "LeftWingMirrorSurface",
                new Vector3(-0.84f, 0.94f + baseOffY, 0.538f), new Vector3(-0.16f, 0.088f, 1f), Quaternion.Euler(0f, -14f, 0f), leftRT, unlitShader);

            // Right Wing Mirror
            var rightRT = new RenderTexture(192, 128, 16) { name = "RightMirrorRT" };
            cockpitCtrl.RightMirrorRT = rightRT;
            var rightCam = CreateMirrorCamera(root, "RightMirrorCamera",
                new Vector3(0.96f, 0.94f + baseOffY, 0.42f), Quaternion.Euler(3f, 168f, 0f), rightRT, 48f);
            controller.RightMirrorCamera = rightCam;
            cockpitCtrl.RightMirrorCamera = rightCam;

            CreatePart(interior.transform, "RightWingMirrorHousing", PrimitiveType.Cube,
                new Vector3(0.84f, 0.94f + baseOffY, 0.56f), new Vector3(0.18f, 0.105f, 0.04f), carbonMat);
            CreateMirrorSurface(interior.transform, "RightWingMirrorSurface",
                new Vector3(0.84f, 0.94f + baseOffY, 0.538f), new Vector3(-0.16f, 0.088f, 1f), Quaternion.Euler(0f, 14f, 0f), rightRT, unlitShader);

            controller.CockpitInteriorRoot = interior;
            controller.CockpitController = cockpitCtrl;
            cockpitCtrl.SetCockpitActive(false);
        }

        private static TextMesh CreateCockpitText(Transform parent, string name, Vector3 localPos, string text, int fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * 0.0085f;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = 1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        private static Camera CreateMirrorCamera(Transform root, string name, Vector3 localPos, Quaternion localRot, RenderTexture rt, float fov)
        {
            var camObj = new GameObject(name);
            camObj.transform.SetParent(root, false);
            camObj.transform.localPosition = localPos;
            camObj.transform.localRotation = localRot;
            var cam = camObj.AddComponent<Camera>();
            cam.targetTexture = rt;
            cam.fieldOfView = fov;
            cam.farClipPlane = 180f;
            cam.depth = -2;
            cam.enabled = false;
            return cam;
        }

        private static void CreateMirrorSurface(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, RenderTexture rt, Shader unlitShader)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            SafeDestroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPos;
            quad.transform.localRotation = localRot;
            quad.transform.localScale = localScale;
            var mat = new Material(unlitShader);
            mat.mainTexture = rt;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", rt);
            quad.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void AttachSpoiler(Transform visualRoot, Color paintColor)
        {
            var mat = CreateUrpMaterial(paintColor * 0.25f, 0.6f, 0.8f);
            CreatePart(visualRoot, "SpoilerWing", PrimitiveType.Cube, new Vector3(0f, 1.12f, -2.02f), new Vector3(1.76f, 0.06f, 0.28f), mat);
            CreatePart(visualRoot, "SpoilerPylonL", PrimitiveType.Cube, new Vector3(-0.62f, 0.96f, -2.00f), new Vector3(0.06f, 0.28f, 0.16f), mat);
            CreatePart(visualRoot, "SpoilerPylonR", PrimitiveType.Cube, new Vector3( 0.62f, 0.96f, -2.00f), new Vector3(0.06f, 0.28f, 0.16f), mat);
        }

        private static void AttachExhaustSmokeAndHeatHaze(Transform root, ApexVehicleController controller, float rearZ)
        {
            Shader smokeSh = Shader.Find("ApexHorizon/URP/VolumetricSmoke");
            if (smokeSh != null)
            {
                var exObj = new GameObject("ExhaustVolumetricSmoke");
                exObj.transform.SetParent(root, false);
                exObj.transform.localPosition = new Vector3(0f, 0.28f, rearZ - 0.05f);
                exObj.transform.localRotation = Quaternion.Euler(-5f, 180f, 0f);
                var ps = exObj.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 0.75f;
                main.startSpeed = 1.1f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
                main.startColor = new Color(0.82f, 0.84f, 0.88f, 0.14f);
                var emission = ps.emission;
                emission.rateOverTime = 2f;
                var ren = exObj.GetComponent<ParticleSystemRenderer>();
                ren.sharedMaterial = new Material(smokeSh);
                controller.ExhaustSmoke = ps;
            }

            Shader hazeSh = Shader.Find("ApexHorizon/URP/HeatHaze");
            if (hazeSh != null)
            {
                var haze = GameObject.CreatePrimitive(PrimitiveType.Quad);
                haze.name = "ExhaustHeatHaze";
                SafeDestroy(haze.GetComponent<Collider>());
                haze.transform.SetParent(root, false);
                haze.transform.localPosition = new Vector3(0f, 0.30f, rearZ - 0.18f);
                haze.transform.localScale = new Vector3(1.1f, 0.42f, 1f);
                haze.GetComponent<Renderer>().sharedMaterial = new Material(hazeSh);
            }
        }

        private static GameObject CreatePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            SafeDestroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static Material CreateUrpMaterial(Color color, float metallic, float smoothness)
        {
            var mat = new Material(GetUrpLitShader());
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (obj is Collider col)
            {
                col.enabled = false;
                UnityEngine.Object.DestroyImmediate(col);
                return;
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
