using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Keyboard and mouse. The game is VR only: this is how the automatic tests walk around without a headset (the web page's "?test").
    /// </summary>
    public static class Controls
    {
        /// <summary>Keyboard letters only count when you're not typing on the computer.</summary>
        static bool Key(KeyCode k) => Keys.Down(k);
        static bool KeyHeld(KeyCode k) => Keys.Held(k);
        static bool MouseIn => Cursor.lockState == CursorLockMode.Locked;

        public static Vector2 Move
        {
            get
            {
                var v = Vector2.zero;
                if (KeyHeld(KeyCode.W)) v.y += 1;
                if (KeyHeld(KeyCode.S)) v.y -= 1;
                if (KeyHeld(KeyCode.D)) v.x += 1;
                if (KeyHeld(KeyCode.A)) v.x -= 1;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>Degrees to turn (x) and look up (y) this frame.</summary>
        public static Vector2 TakeLook()
        {
            var v = Vector2.zero;
            if (MouseIn) v += Keys.MouseDelta() * 0.12f;
            if (KeyHeld(KeyCode.LeftArrow)) v.x -= 110f * Time.deltaTime;
            if (KeyHeld(KeyCode.RightArrow)) v.x += 110f * Time.deltaTime;
            if (KeyHeld(KeyCode.UpArrow)) v.y += 80f * Time.deltaTime;
            if (KeyHeld(KeyCode.DownArrow)) v.y -= 80f * Time.deltaTime;
            return v;
        }

        public static bool Jump => Key(KeyCode.Space);
        public static bool JumpHeld => KeyHeld(KeyCode.Space);
        public static bool Down => KeyHeld(KeyCode.LeftControl);
        public static bool Run => KeyHeld(KeyCode.LeftShift);
        public static bool Use => (MouseIn && Keys.MouseDown(0)) || Key(KeyCode.E);
        public static bool UseHeld => (MouseIn && Keys.MouseHeld(0)) || KeyHeld(KeyCode.E);
        public static bool Grab => (MouseIn && Keys.MouseDown(1)) || Key(KeyCode.F);
        public static bool GrabHeld => (MouseIn && Keys.MouseHeld(1)) || KeyHeld(KeyCode.F);
        public static bool Ability => Key(KeyCode.Q);
        public static bool AbilityHeld => KeyHeld(KeyCode.Q);
        public static bool Menu => Key(KeyCode.Tab);
        public static bool NextTool => Key(KeyCode.R);
        public static bool RipSelf => Key(KeyCode.X);
        public static bool Torch => Key(KeyCode.T);
        /// <summary>The menu on your wrist.</summary>
        public static bool Wrist => Key(KeyCode.M);
        public static bool Bag => KeyHeld(KeyCode.B);
        public static bool Hub => Key(KeyCode.H);
        public static int Number => Key(KeyCode.Alpha1) ? 1 : Key(KeyCode.Alpha2) ? 2 : Key(KeyCode.Alpha3) ? 3 : Key(KeyCode.Alpha4) ? 4 : 0;
    }

    /// <summary>
    /// How things sit in a fist. "Hand" rotations have the fingers along +Z and the back of the hand along +Y (what our
    /// models use); see XRInputs for how that relates to the controller's grip.
    /// </summary>
    public static class Fist
    {
        static readonly Quaternion RightGrip = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.right));
        static readonly Quaternion LeftGrip = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.left));
        static readonly Quaternion Point = Quaternion.Euler(60f, 0, 0);
        static readonly Quaternion Tool = Quaternion.LookRotation(Vector3.down, Vector3.forward);

        /// <summary>Gun held in this hand: barrel +Z, sights +Y.</summary>
        public static Quaternion Gun(Quaternion hand, bool left) => hand * (left ? LeftGrip : RightGrip) * Point;
        /// <summary>Where the grip of a gun or a handle goes: in the closed fingers, under the palm (in the hand's own axes, metres).</summary>
        public static readonly Vector3 Palm = new Vector3(0, -0.0235f, 0.004f);
        /// <summary>Pickaxe or stick held in this hand: handle up +Y, business side +Z.</summary>
        public static Quaternion Stick(Quaternion hand, bool left) => hand * (left ? LeftGrip : RightGrip) * Tool;
        /// <summary>The hand that makes a gun point along <paramref name="aim"/>.</summary>
        public static Quaternion HandFor(Quaternion aim, bool left) => aim * Quaternion.Inverse(Point) * Quaternion.Inverse(left ? LeftGrip : RightGrip);
        public static Quaternion HandForStick(Quaternion stick, bool left) => stick * Quaternion.Inverse(Tool) * Quaternion.Inverse(left ? LeftGrip : RightGrip);
    }
}
