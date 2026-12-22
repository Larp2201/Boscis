using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Boscis
{
    /// <summary>
    /// Keyboard and mouse for the PC/browser version. Works with whichever input backend the project has on
    /// (the old Input Manager or the Input System package), so it never throws at runtime.
    /// </summary>
    public static class Keys
    {
        public static bool Held(KeyCode k)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(k);
#elif ENABLE_INPUT_SYSTEM
            var key = Map(k);
            return key != null && key.isPressed;
#else
            return false;
#endif
        }

        public static bool Down(KeyCode k)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(k);
#elif ENABLE_INPUT_SYSTEM
            var key = Map(k);
            return key != null && key.wasPressedThisFrame;
#else
            return false;
#endif
        }

        /// <summary>0 = left, 1 = right, 2 = middle.</summary>
        public static bool MouseDown(int button)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(button);
#elif ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return false;
            return button == 0 ? m.leftButton.wasPressedThisFrame : button == 1 ? m.rightButton.wasPressedThisFrame : m.middleButton.wasPressedThisFrame;
#else
            return false;
#endif
        }

        public static bool MouseHeld(int button)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(button);
#elif ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return false;
            return button == 0 ? m.leftButton.isPressed : button == 1 ? m.rightButton.isPressed : m.middleButton.isPressed;
#else
            return false;
#endif
        }

        /// <summary>Mouse movement this frame in pixels.</summary>
        public static Vector2 MouseDelta()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#elif ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m == null ? Vector2.zero : m.delta.ReadValue();
#else
            return Vector2.zero;
#endif
        }

        public static float Scroll()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#elif ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m == null ? 0f : Mathf.Sign(m.scroll.ReadValue().y) * (Mathf.Abs(m.scroll.ReadValue().y) > 0.01f ? 1f : 0f);
#else
            return 0f;
#endif
        }

        /// <summary>Characters typed this frame (for the name/room code boxes on PC).</summary>
        public static string Typed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.inputString;
#else
            return "";
#endif
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static UnityEngine.InputSystem.Controls.KeyControl Map(KeyCode k)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            switch (k)
            {
                case KeyCode.W: return kb.wKey;
                case KeyCode.A: return kb.aKey;
                case KeyCode.S: return kb.sKey;
                case KeyCode.D: return kb.dKey;
                case KeyCode.E: return kb.eKey;
                case KeyCode.F: return kb.fKey;
                case KeyCode.G: return kb.gKey;
                case KeyCode.Q: return kb.qKey;
                case KeyCode.R: return kb.rKey;
                case KeyCode.Tab: return kb.tabKey;
                case KeyCode.Space: return kb.spaceKey;
                case KeyCode.LeftShift: return kb.leftShiftKey;
                case KeyCode.LeftControl: return kb.leftCtrlKey;
                case KeyCode.Escape: return kb.escapeKey;
                case KeyCode.Alpha1: return kb.digit1Key;
                case KeyCode.Alpha2: return kb.digit2Key;
                case KeyCode.Alpha3: return kb.digit3Key;
                case KeyCode.Return: return kb.enterKey;
                case KeyCode.Backspace: return kb.backspaceKey;
                case KeyCode.T: return kb.tKey;
                case KeyCode.X: return kb.xKey;
                case KeyCode.Alpha4: return kb.digit4Key;
                case KeyCode.M: return kb.mKey;
                case KeyCode.H: return kb.hKey;
                case KeyCode.UpArrow: return kb.upArrowKey;
                case KeyCode.DownArrow: return kb.downArrowKey;
                case KeyCode.LeftArrow: return kb.leftArrowKey;
                case KeyCode.RightArrow: return kb.rightArrowKey;
                case KeyCode.RightShift: return kb.rightShiftKey;
                default: return null;
            }
        }
#endif
    }
}
