using System;
using UnityEngine;
using UnityEngine.InputSystem;
using ApexHorizon.Core;
using ApexHorizon.Vehicles;

namespace ApexHorizon.Player
{
    /// <summary>
    /// Playable human character controller: walking, running, gravity, ground detection,
    /// third-person & first-person character cameras, smooth procedural walk/run/idle/seated
    /// animation blending, procedural footsteps, and complete Vehicle Entry/Exit interaction.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public partial class ApexPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float WalkSpeed = 2.6f;
        public float RunSpeed = 5.8f;
        public float Gravity = -18.0f;
        public float TurnSmoothSpeed = 12f;

        [Header("Camera")]
        public bool FirstPersonMode = false;
        public float ThirdPersonDistance = 3.6f;
        public float ThirdPersonHeight = 1.65f;
        public float CameraYaw = 0f;
        public float CameraPitch = 14f;
        public Transform ThirdPersonCameraTarget;
        public Transform FirstPersonEyeAnchor;

        [Header("Articulated Rig")]
        public Transform VisualRoot;
        public Transform UpperBodyPivot;
        public GameObject HeadGroup;
        public Transform LeftArmPivot;
        public Transform RightArmPivot;
        public Transform LeftElbowPivot;
        public Transform RightElbowPivot;
        public Transform LeftLegPivot;
        public Transform RightLegPivot;
        public Transform LeftKneePivot;
        public Transform RightKneePivot;

        [Header("Vehicle Interaction")]
        public float VehicleInteractRange = 4.5f;

        public bool IsOnFoot { get; private set; } = true;
        public bool InputEnabled { get; set; } = true;
        public ApexVehicleController CurrentVehicle { get; private set; }
        public ApexVehicleController NearbyVehicle { get; private set; }
        public float HorizontalSpeed { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public float MaxLegSwingObserved { get; private set; }

        public event Action<ApexVehicleController> OnEnteredVehicle;
        public event Action<ApexVehicleController> OnExitedVehicle;

        private CharacterController _cc;
        private float _verticalVelocity;
        private float _animCycle;
        private float _lastStepSin;
        private AudioSource _footstepAudio;
        private static AudioClip _sharedFootstepClip;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            CameraYaw = transform.eulerAngles.y;
            SetupFootstepAudio();
        }

        private void Update()
        {
            if (!InputEnabled) return;

            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                if (IsOnFoot && NearbyVehicle != null)
                {
                    EnterVehicle(NearbyVehicle);
                    return;
                }
                else if (!IsOnFoot && CurrentVehicle != null)
                {
                    ExitVehicle();
                    return;
                }
            }

            if (!IsOnFoot)
            {
                UpdateSeatedPose();
                return;
            }

            if (kb != null && kb.vKey.wasPressedThisFrame)
            {
                SetFirstPersonMode(!FirstPersonMode);
            }

            // Read movement & look input
            Vector2 moveInput = Vector2.zero;
            bool runInput = false;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                runInput = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }

            var mouse = Mouse.current;
            if (mouse != null && (mouse.rightButton.isPressed || FirstPersonMode))
            {
                Vector2 delta = mouse.delta.ReadValue();
                CameraYaw += delta.x * 0.22f;
                CameraPitch = Mathf.Clamp(CameraPitch - delta.y * 0.18f, -30f, 60f);
            }

            TickOnFootMovement(moveInput, runInput, Time.deltaTime);
            ScanNearbyVehicles();
        }

        /// <summary>
        /// Scriptable on-foot movement tick (callable both from Update and automated Play/Edit verification).
        /// </summary>
        public void TickOnFootMovement(Vector2 moveInput, bool run, float dt)
        {
            if (_cc == null) _cc = GetComponent<CharacterController>();
            if (!IsOnFoot || _cc == null || !_cc.enabled) return;

            IsRunning = run && moveInput.sqrMagnitude > 0.05f;
            float targetSpeed = moveInput.sqrMagnitude > 0.01f ? (IsRunning ? RunSpeed : WalkSpeed) : 0f;

            Quaternion camRot = Quaternion.Euler(0f, CameraYaw, 0f);
            Vector3 moveDir = camRot * new Vector3(moveInput.x, 0f, moveInput.y);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * TurnSmoothSpeed);
            }

            if (_cc.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;
            else
                _verticalVelocity += Gravity * dt;

            Vector3 velocity = moveDir * targetSpeed + Vector3.up * _verticalVelocity;
            _cc.Move(velocity * dt);
            HorizontalSpeed = (moveDir * targetSpeed).magnitude;

            AnimateOnFoot(dt);
        }

        public void UpdateCharacterCamera(Camera cam)
        {
            if (!IsOnFoot || cam == null) return;

            if (FirstPersonMode && FirstPersonEyeAnchor != null)
            {
                cam.transform.position = FirstPersonEyeAnchor.position;
                cam.transform.rotation = Quaternion.Euler(CameraPitch, CameraYaw, 0f);
            }
            else if (ThirdPersonCameraTarget != null)
            {
                Quaternion orbit = Quaternion.Euler(CameraPitch, CameraYaw, 0f);
                Vector3 desired = ThirdPersonCameraTarget.position - orbit * Vector3.forward * ThirdPersonDistance;
                // Keep camera above ground
                desired.y = Mathf.Max(desired.y, transform.position.y + 0.55f);
                cam.transform.position = Vector3.Lerp(cam.transform.position, desired, Time.deltaTime * 12f);
                cam.transform.LookAt(ThirdPersonCameraTarget.position + Vector3.up * 0.1f);
            }
        }

        public void SetFirstPersonMode(bool fpv)
        {
            FirstPersonMode = fpv;
            if (HeadGroup != null) HeadGroup.SetActive(!fpv);
            ApexEvents.RaiseNotification(fpv ? "Character Camera: First-Person" : "Character Camera: Third-Person");
        }

        public void ScanNearbyVehicles()
        {
            NearbyVehicle = null;
            float bestDist = VehicleInteractRange;
            var allVehicles = FindObjectsByType<ApexVehicleController>();
            for (int i = 0; i < allVehicles.Length; i++)
            {
                var v = allVehicles[i];
                if (v == null || !v.gameObject.activeInHierarchy) continue;
                // Ignore kinematic AI traffic cars unless stationary
                if (v.Rb != null && v.Rb.isKinematic) continue;
                float d = Vector3.Distance(transform.position, v.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    NearbyVehicle = v;
                }
            }
        }

        public bool EnterVehicle(ApexVehicleController vehicle)
        {
            if (vehicle == null) return false;
            IsOnFoot = false;
            CurrentVehicle = vehicle;
            NearbyVehicle = null;
            HorizontalSpeed = 0f;

            if (_cc != null) _cc.enabled = false;

            // Seat character cleanly inside the driver cabin (hide exterior body mesh so low-slung supercar roofs & cockpit camera never clip)
            transform.SetParent(vehicle.transform, false);
            transform.localPosition = new Vector3(-0.36f, -0.22f, -0.08f);
            transform.localRotation = Quaternion.identity;
            if (VisualRoot != null) VisualRoot.gameObject.SetActive(false);
            if (HeadGroup != null) HeadGroup.SetActive(false);
            UpdateSeatedPose();

            // Enable vehicle driving controls
            vehicle.IsPlayerVehicle = true;
            var pi = vehicle.GetComponent<PlayerVehicleInputProvider>() ?? vehicle.gameObject.AddComponent<PlayerVehicleInputProvider>();
            pi.InputEnabled = true;
            vehicle.SetInputProvider(pi);

            OnEnteredVehicle?.Invoke(vehicle);
            ApexEvents.RaiseNotification($"Entered {VehicleCatalog.GetById(vehicle.VehicleId).displayName}");
            return true;
        }

        public bool ExitVehicle()
        {
            if (CurrentVehicle == null) return false;
            var exited = CurrentVehicle;

            // Disable player driving controls on exited vehicle & apply parking brake
            var pi = exited.GetComponent<PlayerVehicleInputProvider>();
            if (pi != null) pi.InputEnabled = false;
            if (exited.Rb != null && exited.SpeedKmh < 15f)
                exited.Rb.linearVelocity *= 0.25f;

            // Find safe non-clipping exit position beside driver door (left -> right -> rear fallback)
            Vector3 exitPos = FindSafeExitPosition(exited.transform);

            transform.SetParent(null, true);
            transform.position = exitPos;
            transform.rotation = Quaternion.Euler(0f, exited.transform.eulerAngles.y, 0f);
            CameraYaw = transform.eulerAngles.y;

            if (VisualRoot != null) VisualRoot.gameObject.SetActive(true);
            if (HeadGroup != null) HeadGroup.SetActive(!FirstPersonMode);
            if (_cc != null) _cc.enabled = true;

            CurrentVehicle = null;
            IsOnFoot = true;
            ResetLimbPoses();

            OnExitedVehicle?.Invoke(exited);
            ApexEvents.RaiseNotification("Exited Vehicle — On Foot");
            return true;
        }

        private Vector3 FindSafeExitPosition(Transform car)
        {
            Vector3[] candidates =
            {
                car.position - car.right * 2.15f + Vector3.up * 0.1f,  // Left (driver side)
                car.position + car.right * 2.15f + Vector3.up * 0.1f,  // Right (passenger side)
                car.position - car.forward * 3.1f + Vector3.up * 0.1f  // Behind car
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                Vector3 p = candidates[i];
                bool blocked = Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.55f, 0.26f);
                if (!blocked) return p;
            }
            return candidates[0];
        }

        private void AnimateOnFoot(float dt)
        {
            float maxSpd = IsRunning ? RunSpeed : WalkSpeed;
            float speedNorm = Mathf.Clamp01(HorizontalSpeed / Mathf.Max(0.5f, maxSpd));

            if (speedNorm > 0.05f)
            {
                float freq = IsRunning ? 9.5f : 5.6f;
                _animCycle += dt * freq;
                float s = Mathf.Sin(_animCycle);
                // Procedural footstep sound on zero-crossings
                if (_lastStepSin <= 0f && s > 0f || _lastStepSin >= 0f && s < 0f)
                    PlayFootstep();
                _lastStepSin = s;
            }
            else
            {
                _animCycle += dt * 1.8f; // subtle idle breathing
            }

            float legAmp = IsRunning ? 42f : 26f;
            float armAmp = IsRunning ? 38f : 20f;
            float legAngle = speedNorm > 0.05f ? Mathf.Sin(_animCycle) * legAmp * speedNorm : 0f;
            float armAngle = speedNorm > 0.05f ? -Mathf.Sin(_animCycle) * armAmp * speedNorm : 0f;
            MaxLegSwingObserved = Mathf.Max(MaxLegSwingObserved, Mathf.Abs(legAngle));

            if (LeftLegPivot != null) LeftLegPivot.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            if (RightLegPivot != null) RightLegPivot.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
            if (LeftKneePivot != null) LeftKneePivot.localRotation = Quaternion.Euler(Mathf.Max(0f, -legAngle * 0.75f), 0f, 0f);
            if (RightKneePivot != null) RightKneePivot.localRotation = Quaternion.Euler(Mathf.Max(0f, legAngle * 0.75f), 0f, 0f);

            if (LeftArmPivot != null) LeftArmPivot.localRotation = Quaternion.Euler(armAngle, 0f, 0f);
            if (RightArmPivot != null) RightArmPivot.localRotation = Quaternion.Euler(-armAngle, 0f, 0f);
            if (LeftElbowPivot != null) LeftElbowPivot.localRotation = Quaternion.Euler(IsRunning ? -65f : -18f * speedNorm, 0f, 0f);
            if (RightElbowPivot != null) RightElbowPivot.localRotation = Quaternion.Euler(IsRunning ? -65f : -18f * speedNorm, 0f, 0f);

            if (UpperBodyPivot != null)
            {
                float lean = IsRunning ? 10f * speedNorm : 0f;
                float breathe = Mathf.Sin(_animCycle) * (speedNorm > 0.05f ? 0.025f : 0.006f);
                UpperBodyPivot.localPosition = new Vector3(0f, 0.28f + Mathf.Abs(breathe), 0f);
                UpperBodyPivot.localRotation = Quaternion.Euler(lean, 0f, 0f);
            }
        }

        private void UpdateSeatedPose()
        {
            if (LeftLegPivot != null) LeftLegPivot.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            if (RightLegPivot != null) RightLegPivot.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            if (LeftKneePivot != null) LeftKneePivot.localRotation = Quaternion.Euler(72f, 0f, 0f);
            if (RightKneePivot != null) RightKneePivot.localRotation = Quaternion.Euler(72f, 0f, 0f);
            if (LeftArmPivot != null) LeftArmPivot.localRotation = Quaternion.Euler(-52f, 10f, 0f);
            if (RightArmPivot != null) RightArmPivot.localRotation = Quaternion.Euler(-52f, -10f, 0f);
            if (LeftElbowPivot != null) LeftElbowPivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            if (RightElbowPivot != null) RightElbowPivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
        }

        private void ResetLimbPoses()
        {
            Transform[] pivots = { LeftLegPivot, RightLegPivot, LeftKneePivot, RightKneePivot, LeftArmPivot, RightArmPivot, LeftElbowPivot, RightElbowPivot };
            foreach (var p in pivots) if (p != null) p.localRotation = Quaternion.identity;
        }

        private void SetupFootstepAudio()
        {
            _footstepAudio = gameObject.AddComponent<AudioSource>();
            _footstepAudio.spatialBlend = 0.5f;
            _footstepAudio.playOnAwake = false;
            _footstepAudio.volume = 0.25f;

            if (_sharedFootstepClip == null)
            {
                int sr = 22050;
                int len = sr / 12; // ~83ms crisp shoe tap
                float[] samples = new float[len];
                var rng = new System.Random(19);
                for (int i = 0; i < len; i++)
                {
                    float env = Mathf.Exp(-i / (len * 0.22f));
                    float thud = Mathf.Sin(2f * Mathf.PI * 115f * i / sr) * 0.55f;
                    float grit = ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
                    samples[i] = (thud + grit) * env * 0.6f;
                }
                _sharedFootstepClip = AudioClip.Create("ProceduralFootstep", len, 1, sr, false);
                _sharedFootstepClip.SetData(samples, 0);
            }
        }

        private void PlayFootstep()
        {
            if (_footstepAudio == null || _sharedFootstepClip == null || !IsGrounded) return;
            _footstepAudio.pitch = IsRunning ? UnityEngine.Random.Range(1.05f, 1.22f) : UnityEngine.Random.Range(0.88f, 1.04f);
            _footstepAudio.PlayOneShot(_sharedFootstepClip, IsRunning ? 0.32f : 0.18f);
        }
    }
}
