// Adapted and substantially upgraded from Infinity Horizon Racing (MIT License, Copyright 2026 v10042998-ops)
using UnityEngine;
using ApexHorizon.Core;

namespace ApexHorizon.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ApexVehicleController : MonoBehaviour
    {
        [Header("Specification & Identity")]
        public string VehicleId = "khronos_concept";
        public bool IsPlayerVehicle = false;
        public DrivetrainType Drivetrain = DrivetrainType.RWD;
        public float BaseMotorTorque = 2800f;
        public float BaseBrakeTorque = 4400f;
        public float BaseMaxSpeedKmh = 250f;
        public float BaseMaxSteerAngle = 32f;
        public float AntiRollForce = 6500f;
        public float BaseGripFactor = 1.05f;
        public float FuelTankCapacity = 65f;

        [Header("Assists")]
        public bool AbsEnabled = true;
        public bool TractionControlEnabled = true;
        public bool ManualTransmission = false;

        [Header("Wheel Rig (FL, FR, RL, RR)")]
        public WheelCollider[] WheelColliders = new WheelCollider[4];
        public Transform[] WheelHubs = new Transform[4];       // Steer + suspension vertical travel (holds non-spinning brake calipers)
        public Transform[] WheelVisuals = new Transform[4];    // Spin pivot child (rotates around local X by WheelCollider RPM)
        public ParticleSystem ExhaustSmoke;

        [Header("Camera & Mirror Anchors")]
        public Transform CockpitCameraAnchor;
        public Transform HoodCameraAnchor;
        public GameObject CockpitInteriorRoot;
        public ApexCockpitController CockpitController;
        public Camera RearViewMirrorCamera;
        public Camera LeftMirrorCamera;
        public Camera RightMirrorCamera;
        public RenderTexture MirrorRenderTexture;

        [Header("Lights")]
        public Light[] Headlights;
        public Light[] BrakeLights;
        public Light[] PoliceStrobes;
        public bool IsPoliceUnit = false;

        // Runtime state
        public Rigidbody Rb { get; private set; }
        public float SpeedKmh { get; private set; }
        public float SpeedMs { get; private set; }
        public float EngineRpm { get; private set; } = 900f;
        public int CurrentGear { get; private set; } = 1; // -1 = R, 0 = N, 1..6
        public float FuelNormalized => Mathf.Clamp01(CurrentFuel / Mathf.Max(1f, FuelTankCapacity));
        public float CurrentFuel { get; set; } = 65f;
        public float HealthNormalized => Mathf.Clamp01(CurrentHealth / 100f);
        public float CurrentHealth { get; set; } = 100f;
        public float NitroNormalized { get; private set; } = 1f;
        public bool IsBraking { get; private set; }
        public bool IsHandbraking { get; private set; }
        public bool IsAbsActive { get; private set; }
        public bool IsTractionControlActive { get; private set; }
        public bool HeadlightsOn { get; private set; } = false;
        public float SurfaceGripMultiplier { get; set; } = 1.0f; // Modified by WeatherSystem (wet roads) / off-road
        public float SideslipAngleDeg { get; private set; }
        public float CurrentSteerNormalized => _currentInput.Steer;

        // Upgrade multipliers
        private float _engineMult = 1f;
        private float _turboMult = 1f;
        private float _brakeMult = 1f;
        private float _suspensionMult = 1f;
        private float _tireMult = 1f;

        private IVehicleInputProvider _inputProvider;
        private VehicleControlInput _currentInput;
        private static readonly float[] GearRatios = { 3.4f, 2.2f, 1.55f, 1.18f, 0.94f, 0.78f };
        private float _shiftCooldown;
        private float _strobeTimer;
        private bool _lowFuelNotified;
        private readonly float[] _wheelSpinAngles = new float[4];

        // Procedural Audio
        private AudioSource _engineAudio;
        private AudioSource _tireAudio;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.centerOfMass = new Vector3(0f, -0.32f, 0.1f);
            _inputProvider = GetComponent<IVehicleInputProvider>();
            SetupProceduralAudio();
        }

        public void SetInputProvider(IVehicleInputProvider provider)
        {
            _inputProvider = provider;
        }

        public void ApplySpec(VehicleSpec spec, VehicleCustomizationData custom = null)
        {
            VehicleId = spec.id;
            Drivetrain = spec.drivetrain;
            BaseMotorTorque = spec.motorTorqueNm;
            BaseBrakeTorque = spec.brakeTorqueNm;
            BaseMaxSpeedKmh = spec.maxSpeedKmh;
            BaseMaxSteerAngle = spec.maxSteerAngle;
            AntiRollForce = spec.antiRollForce;
            BaseGripFactor = spec.gripFactor;
            FuelTankCapacity = spec.fuelTankLiters;
            IsPoliceUnit = spec.isEmergencyVehicle && spec.id.Contains("police");

            if (Rb == null) Rb = GetComponent<Rigidbody>();
            Rb.mass = spec.massKg;

            if (custom != null)
            {
                _engineMult = 1f + custom.engineLevel * 0.10f;
                _turboMult = 1f + custom.turboLevel * 0.08f;
                _brakeMult = 1f + custom.brakesLevel * 0.10f;
                _suspensionMult = 1f + custom.suspensionLevel * 0.08f;
                _tireMult = 1f + custom.tiresLevel * 0.09f;
                CurrentHealth = Mathf.Clamp(custom.health, 15f, 100f);
                CurrentFuel = Mathf.Clamp(custom.fuel / 100f * FuelTankCapacity, 5f, FuelTankCapacity);
            }
            else
            {
                CurrentHealth = 100f;
                CurrentFuel = FuelTankCapacity;
            }

            ConfigureWheels(spec.suspensionSpring * _suspensionMult, spec.suspensionDamper * _suspensionMult);
        }

        private void ConfigureWheels(float springForce, float damperForce)
        {
            if (WheelColliders == null) return;
            for (int i = 0; i < WheelColliders.Length; i++)
            {
                var wc = WheelColliders[i];
                if (wc == null) continue;

                JointSpring spring = wc.suspensionSpring;
                spring.spring = springForce;
                spring.damper = damperForce;
                spring.targetPosition = 0.50f;
                wc.suspensionSpring = spring;
                wc.suspensionDistance = 0.20f;

                var fwd = wc.forwardFriction;
                fwd.extremumSlip = 0.35f;
                fwd.extremumValue = 1.15f;
                fwd.asymptoteSlip = 0.8f;
                fwd.asymptoteValue = 0.85f;
                fwd.stiffness = BaseGripFactor * _tireMult;
                wc.forwardFriction = fwd;

                var side = wc.sidewaysFriction;
                side.extremumSlip = 0.25f;
                side.extremumValue = 1.1f;
                side.asymptoteSlip = 0.65f;
                side.asymptoteValue = 0.8f;
                side.stiffness = BaseGripFactor * _tireMult * (i >= 2 ? 1.04f : 1.0f);
                wc.sidewaysFriction = side;
            }
        }

        private void Update()
        {
            if (_inputProvider != null)
                _currentInput = _inputProvider.GetVehicleInput();
            else
                _currentInput = default;

            if (_currentInput.ToggleLights)
                SetHeadlights(!HeadlightsOn);

            if (ManualTransmission)
            {
                if (_currentInput.ShiftUp && CurrentGear < GearRatios.Length) CurrentGear++;
                if (_currentInput.ShiftDown && CurrentGear > -1) CurrentGear--;
            }

            UpdateLights();
            UpdateAudio();
        }

        private void FixedUpdate()
        {
            if (WheelColliders == null || WheelColliders.Length < 4 || WheelColliders[0] == null)
                return;

            Vector3 vel = Rb.linearVelocity;
            SpeedMs = vel.magnitude;
            SpeedKmh = SpeedMs * 3.6f;

            Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
            Vector3 flatFwd = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            SideslipAngleDeg = flatVel.sqrMagnitude > 2f ? Vector3.Angle(flatVel, flatFwd) : 0f;

            float forwardSpeedMs = Vector3.Dot(vel, transform.forward);

            UpdateGearbox(forwardSpeedMs);
            ApplySteering();
            ApplyDriveAndBrakes(forwardSpeedMs);
            ApplyAntiRollBars();
            ApplyDownforceAndDrag();
            UpdateFuel(Time.fixedDeltaTime);
            UpdateWheelVisuals();
        }

        private void UpdateGearbox(float forwardSpeedMs)
        {
            if (_shiftCooldown > 0f) _shiftCooldown -= Time.fixedDeltaTime;

            float maxSpeedMs = (BaseMaxSpeedKmh * _engineMult * _turboMult) / 3.6f;

            if (!ManualTransmission)
            {
                if (_currentInput.Brake > 0.2f && forwardSpeedMs < 1.2f)
                {
                    CurrentGear = -1;
                }
                else if (CurrentGear < 1 && _currentInput.Throttle > 0.1f)
                {
                    CurrentGear = 1;
                }
                else if (CurrentGear >= 1 && _shiftCooldown <= 0f)
                {
                    float gearBand = maxSpeedMs / GearRatios.Length;
                    int desiredGear = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, forwardSpeedMs) / Mathf.Max(4f, gearBand)) + 1, 1, GearRatios.Length);
                    if (desiredGear != CurrentGear)
                    {
                        CurrentGear = desiredGear;
                        _shiftCooldown = 0.25f;
                    }
                }
            }

            float ratio = CurrentGear > 0 ? GearRatios[Mathf.Clamp(CurrentGear - 1, 0, GearRatios.Length - 1)] : 3.2f;
            float wheelRpm = Mathf.Abs(forwardSpeedMs) * 60f / (2f * Mathf.PI * 0.36f);
            float targetRpm = 900f + wheelRpm * ratio * 3.8f + _currentInput.Throttle * 950f;
            EngineRpm = Mathf.Lerp(EngineRpm, Mathf.Clamp(targetRpm, 850f, 7800f), Time.fixedDeltaTime * 8f);
        }

        private void ApplySteering()
        {
            float speedFactor = Mathf.Clamp01(SpeedKmh / 180f);
            float dynamicMaxAngle = Mathf.Lerp(BaseMaxSteerAngle, BaseMaxSteerAngle * 0.42f, speedFactor);
            float targetSteer = _currentInput.Steer * dynamicMaxAngle;

            // Ackermann-style inner/outer wheel toe bias
            float innerBias = 1.08f;
            float flAngle = targetSteer < 0f ? targetSteer * innerBias : targetSteer;
            float frAngle = targetSteer > 0f ? targetSteer * innerBias : targetSteer;

            WheelColliders[0].steerAngle = Mathf.Lerp(WheelColliders[0].steerAngle, flAngle, Time.fixedDeltaTime * 12f);
            WheelColliders[1].steerAngle = Mathf.Lerp(WheelColliders[1].steerAngle, frAngle, Time.fixedDeltaTime * 12f);
        }

        private void ApplyDriveAndBrakes(float forwardSpeedMs)
        {
            IsHandbraking = _currentInput.Handbrake;
            IsAbsActive = false;
            IsTractionControlActive = false;

            float maxSpeedKmhEffective = BaseMaxSpeedKmh * _engineMult * _turboMult;
            float damagePerfFactor = Mathf.Lerp(0.55f, 1.0f, HealthNormalized);
            bool hasFuel = !IsPlayerVehicle || CurrentFuel > 0.05f;

            float boostMult = 1f;
            if (_currentInput.Boost && NitroNormalized > 0.05f && _currentInput.Throttle > 0.2f && hasFuel)
            {
                boostMult = 1.35f;
                NitroNormalized = Mathf.Max(0f, NitroNormalized - Time.fixedDeltaTime * 0.25f);
            }
            else
            {
                NitroNormalized = Mathf.Min(1f, NitroNormalized + Time.fixedDeltaTime * 0.08f);
            }

            float motorInput = 0f;
            float brakeInput = 0f;

            if (CurrentGear == -1)
            {
                // Reverse gear when holding brake/reverse at low speed
                if (_currentInput.Brake > 0.1f) motorInput = -_currentInput.Brake * 0.85f;
                if (_currentInput.Throttle > 0.1f) brakeInput = _currentInput.Throttle;
            }
            else
            {
                motorInput = _currentInput.Throttle;
                brakeInput = _currentInput.Brake;
            }

            IsBraking = brakeInput > 0.1f;

            float totalTorque = 0f;
            if (hasFuel && SpeedKmh < maxSpeedKmhEffective * boostMult)
            {
                float gearTorqueFactor = CurrentGear > 0 ? GearRatios[Mathf.Clamp(CurrentGear - 1, 0, GearRatios.Length - 1)] * 0.55f : 2.15f;
                totalTorque = motorInput * BaseMotorTorque * _engineMult * _turboMult * damagePerfFactor * boostMult * gearTorqueFactor;
            }

            // Differential torque split
            float frontSplit = Drivetrain == DrivetrainType.FWD ? 1f : (Drivetrain == DrivetrainType.AWD ? 0.42f : 0f);
            float rearSplit = Drivetrain == DrivetrainType.RWD ? 1f : (Drivetrain == DrivetrainType.AWD ? 0.58f : 0f);

            float effectiveGrip = BaseGripFactor * _tireMult * SurfaceGripMultiplier;

            for (int i = 0; i < 4; i++)
            {
                var wc = WheelColliders[i];
                bool isRear = i >= 2;
                float split = isRear ? rearSplit * 0.5f : frontSplit * 0.5f;
                float wheelMotor = totalTorque * split;
                float wheelBrake = brakeInput * BaseBrakeTorque * _brakeMult * (isRear ? 0.35f : 0.65f);

                if (wc.GetGroundHit(out WheelHit hit))
                {
                    // Traction Control (TCS)
                    if (TractionControlEnabled && !IsHandbraking && Mathf.Abs(hit.forwardSlip) > 0.45f && Mathf.Abs(wheelMotor) > 50f)
                    {
                        wheelMotor *= 0.45f;
                        IsTractionControlActive = true;
                    }

                    // Anti-lock Braking System (ABS)
                    if (AbsEnabled && IsBraking && Mathf.Abs(hit.forwardSlip) > 0.55f)
                    {
                        wheelBrake *= 0.35f;
                        IsAbsActive = true;
                    }
                }

                // Handbrake & Drift rear-grip modulation
                var side = wc.sidewaysFriction;
                if (IsHandbraking && isRear)
                {
                    wheelBrake = Mathf.Max(wheelBrake, BaseBrakeTorque * 1.15f);
                    wheelMotor = 0f;
                    side.stiffness = effectiveGrip * 0.42f;
                }
                else
                {
                    side.stiffness = effectiveGrip * (isRear ? 1.02f : 1.0f);
                }
                wc.sidewaysFriction = side;

                var fwd = wc.forwardFriction;
                fwd.stiffness = effectiveGrip;
                wc.forwardFriction = fwd;

                wc.motorTorque = wheelMotor;
                wc.brakeTorque = wheelBrake;
            }
        }

        private void ApplyAntiRollBars()
        {
            ApplyAxleAntiRoll(WheelColliders[0], WheelColliders[1], AntiRollForce);
            ApplyAxleAntiRoll(WheelColliders[2], WheelColliders[3], AntiRollForce * 1.05f);
        }

        private void ApplyAxleAntiRoll(WheelCollider left, WheelCollider right, float force)
        {
            float travelL = 1f;
            float travelR = 1f;
            bool groundedL = left.GetGroundHit(out WheelHit hitL);
            bool groundedR = right.GetGroundHit(out WheelHit hitR);

            if (groundedL)
                travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / Mathf.Max(0.05f, left.suspensionDistance);
            if (groundedR)
                travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / Mathf.Max(0.05f, right.suspensionDistance);

            float antiRoll = (travelL - travelR) * force;
            if (groundedL) Rb.AddForceAtPosition(left.transform.up * -antiRoll, left.transform.position);
            if (groundedR) Rb.AddForceAtPosition(right.transform.up * antiRoll, right.transform.position);
        }

        private void ApplyDownforceAndDrag()
        {
            // Speed-squared aerodynamic downforce + drag
            float sqSpeed = SpeedMs * SpeedMs;
            Rb.AddForce(-transform.up * (sqSpeed * 0.45f));
            Rb.linearDamping = 0.04f + SpeedMs * 0.0012f;
            Rb.angularDamping = 0.45f;
        }

        private void UpdateFuel(float dt)
        {
            if (!IsPlayerVehicle) return;
            float burnRate = 0.015f + (_currentInput.Throttle * 0.075f) + (EngineRpm / 7500f) * 0.04f;
            CurrentFuel = Mathf.Max(0f, CurrentFuel - burnRate * dt);
            if (FuelNormalized < 0.15f && !_lowFuelNotified)
            {
                _lowFuelNotified = true;
                ApexEvents.RaiseFuelLow(FuelNormalized);
                ApexEvents.RaiseNotification("Low Fuel! Visit a Petrol Station to refuel.");
            }
            else if (FuelNormalized > 0.25f)
            {
                _lowFuelNotified = false;
            }
        }

        private void UpdateWheelVisuals()
        {
            if (WheelVisuals == null || WheelColliders == null) return;
            for (int i = 0; i < 4 && i < WheelVisuals.Length && i < WheelColliders.Length; i++)
            {
                var wc = WheelColliders[i];
                if (wc == null) continue;

                wc.GetWorldPose(out Vector3 worldPos, out Quaternion worldRot);

                // RPM-based rotation: 1 RPM = 6 deg/sec (handles forward, reverse, braking, and handbrake lockup)
                float deltaDeg = wc.rpm * 6f * Time.fixedDeltaTime;
                _wheelSpinAngles[i] = Mathf.Repeat(_wheelSpinAngles[i] + deltaDeg, 360f);

                Transform hub = (WheelHubs != null && i < WheelHubs.Length) ? WheelHubs[i] : null;
                if (hub != null && WheelVisuals[i] != null)
                {
                    hub.position = worldPos;
                    hub.localRotation = Quaternion.Euler(0f, wc.steerAngle, 0f);
                    WheelVisuals[i].localRotation = Quaternion.Euler(_wheelSpinAngles[i], 0f, 0f);
                }
                else if (WheelVisuals[i] != null)
                {
                    WheelVisuals[i].SetPositionAndRotation(worldPos, worldRot);
                }
            }

            // Modulate exhaust smoke emission subtly by throttle & RPM (minimal at idle)
            if (ExhaustSmoke != null)
            {
                var em = ExhaustSmoke.emission;
                em.rateOverTime = 1.5f + _currentInput.Throttle * 10f + (EngineRpm / 7500f) * 4f;
            }
        }

        public float GetWheelSpinAngle(int index) => (index >= 0 && index < 4) ? _wheelSpinAngles[index] : 0f;
        public float GetWheelRpm(int index) => (WheelColliders != null && index >= 0 && index < WheelColliders.Length && WheelColliders[index] != null) ? WheelColliders[index].rpm : 0f;

        public void SetHeadlights(bool on)
        {
            HeadlightsOn = on;
            if (Headlights == null) return;
            foreach (var l in Headlights)
                if (l != null) l.enabled = on;
        }

        private void UpdateLights()
        {
            if (BrakeLights != null)
            {
                foreach (var l in BrakeLights)
                    if (l != null) l.enabled = IsBraking || IsHandbraking;
            }

            if (IsPoliceUnit && PoliceStrobes != null && PoliceStrobes.Length >= 2)
            {
                _strobeTimer += Time.deltaTime * 8f;
                bool phase = ((int)_strobeTimer % 2) == 0;
                if (PoliceStrobes[0] != null) PoliceStrobes[0].enabled = phase;
                if (PoliceStrobes[1] != null) PoliceStrobes[1].enabled = !phase;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 7f)
            {
                float dmg = Mathf.Clamp((impact - 7f) * 1.4f, 1f, 25f);
                CurrentHealth = Mathf.Max(10f, CurrentHealth - dmg);
            }
        }

        public void RepairFull()
        {
            CurrentHealth = 100f;
        }

        public void RefuelFull()
        {
            CurrentFuel = FuelTankCapacity;
            _lowFuelNotified = false;
        }

        public void ResetUpright()
        {
            transform.position += Vector3.up * 1.2f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
        }

        private void SetupProceduralAudio()
        {
            _engineAudio = gameObject.AddComponent<AudioSource>();
            _engineAudio.loop = true;
            _engineAudio.spatialBlend = 0.7f;
            _engineAudio.playOnAwake = false;
            _engineAudio.volume = 0.22f;
            _engineAudio.clip = CreateProceduralEngineClip();
            _engineAudio.Play();

            _tireAudio = gameObject.AddComponent<AudioSource>();
            _tireAudio.loop = true;
            _tireAudio.spatialBlend = 0.7f;
            _tireAudio.playOnAwake = false;
            _tireAudio.volume = 0f;
            _tireAudio.clip = CreateProceduralTireScreechClip();
            _tireAudio.Play();
        }

        private void UpdateAudio()
        {
            if (_engineAudio != null)
            {
                float rpmNorm = Mathf.InverseLerp(850f, 7600f, EngineRpm);
                _engineAudio.pitch = Mathf.Lerp(0.65f, 2.35f, rpmNorm);
                _engineAudio.volume = (IsPlayerVehicle ? 0.24f : 0.08f) * (0.6f + rpmNorm * 0.6f);
            }

            if (_tireAudio != null)
            {
                bool screeching = SpeedKmh > 25f && (SideslipAngleDeg > 14f || IsHandbraking);
                float targetVol = screeching ? (IsPlayerVehicle ? 0.22f : 0.06f) : 0f;
                _tireAudio.volume = Mathf.Lerp(_tireAudio.volume, targetVol, Time.deltaTime * 10f);
                _tireAudio.pitch = Mathf.Lerp(0.85f, 1.25f, Mathf.Clamp01(SpeedKmh / 140f));
            }
        }

        private static AudioClip _sharedEngineClip;
        private static AudioClip _sharedTireClip;

        private static AudioClip CreateProceduralEngineClip()
        {
            if (_sharedEngineClip != null) return _sharedEngineClip;
            int sampleRate = 22050;
            int samples = sampleRate; // 1 second loop
            float[] data = new float[samples];
            float baseFreq = 58f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float wave = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.45f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 2f * t) * 0.28f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 3f * t) * 0.16f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 0.5f * t) * 0.11f;
                data[i] = Mathf.Clamp(wave, -1f, 1f) * 0.55f;
            }
            _sharedEngineClip = AudioClip.Create("ProceduralEngineLoop", samples, 1, sampleRate, false);
            _sharedEngineClip.SetData(data, 0);
            return _sharedEngineClip;
        }

        private static AudioClip CreateProceduralTireScreechClip()
        {
            if (_sharedTireClip != null) return _sharedTireClip;
            int sampleRate = 22050;
            int samples = sampleRate;
            float[] data = new float[samples];
            var rng = new System.Random(42);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float tone = Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 1620f * t) * 0.25f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.3f;
                data[i] = (tone + noise) * 0.4f;
            }
            _sharedTireClip = AudioClip.Create("ProceduralTireScreech", samples, 1, sampleRate, false);
            _sharedTireClip.SetData(data, 0);
            return _sharedTireClip;
        }
    }
}
