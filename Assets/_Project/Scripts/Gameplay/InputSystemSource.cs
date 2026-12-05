using SpaceRace.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SpaceRace.Gameplay
{
    /// <summary>
    /// Adapter over Unity Input System (Mouse, Touch, Keyboard) implementing IInputSource.
    /// Supports deterministic input overrides for automated tests.
    /// </summary>
    public sealed class InputSystemSource : IInputSource
    {
        private bool? _simulatedThrust;

        public void SetSimulatedThrust(bool? value)
        {
            _simulatedThrust = value;
        }

        public bool IsThrustHeld
        {
            get
            {
                if (_simulatedThrust.HasValue)
                {
                    return _simulatedThrust.Value;
                }

                bool keyHeld = false;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    keyHeld = kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed;
                }

                bool pointerHeld = false;
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.isPressed && !IsPointerOverUi(-1))
                {
                    pointerHeld = true;
                }

                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.isPressed)
                {
                    int touchId = touch.primaryTouch.touchId.ReadValue();
                    if (!IsPointerOverUi(touchId))
                    {
                        pointerHeld = true;
                    }
                }

                return keyHeld || pointerHeld;
            }
        }

        public bool WasPausePressedThisFrame()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame);
        }

        public bool WasConfirmPressedThisFrame()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return pointerId < 0 ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(pointerId);
        }
    }
}

