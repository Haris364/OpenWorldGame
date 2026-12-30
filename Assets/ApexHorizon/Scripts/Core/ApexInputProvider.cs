using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexHorizon.Core
{
    /// <summary>
    /// Unified Unity 6 Input System provider for player vehicles (Keyboard + Gamepad).
    /// </summary>
    public class PlayerVehicleInputProvider : MonoBehaviour, IVehicleInputProvider
    {
        public bool InputEnabled { get; set; } = true;

        public VehicleControlInput GetVehicleInput()
        {
            var input = new VehicleControlInput();
            if (!InputEnabled) return input;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.Throttle = 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.Brake = 1f;

                float steer = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                input.Steer = steer;

                input.Handbrake = kb.spaceKey.isPressed;
                input.Boost = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                input.ShiftUp = kb.eKey.wasPressedThisFrame;
                input.ShiftDown = kb.qKey.wasPressedThisFrame;
                input.ToggleLights = kb.lKey.wasPressedThisFrame;
                input.Horn = kb.hKey.isPressed;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                float rt = pad.rightTrigger.ReadValue();
                float lt = pad.leftTrigger.ReadValue();
                float stickX = pad.leftStick.x.ReadValue();

                if (rt > 0.05f) input.Throttle = Mathf.Max(input.Throttle, rt);
                if (lt > 0.05f) input.Brake = Mathf.Max(input.Brake, lt);
                if (Mathf.Abs(stickX) > 0.08f) input.Steer = Mathf.Clamp(stickX, -1f, 1f);
                if (pad.buttonSouth.isPressed) input.Handbrake = true;
                if (pad.buttonWest.isPressed) input.Boost = true;
                if (pad.rightShoulder.wasPressedThisFrame) input.ShiftUp = true;
                if (pad.leftShoulder.wasPressedThisFrame) input.ShiftDown = true;
            }

            return input;
        }
    }
}
