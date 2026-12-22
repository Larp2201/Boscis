using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Everything you can press outside VR, whatever you're playing on: keyboard + mouse, or the on-screen
    /// joystick and buttons the web page draws on phones (the page sends those in through Game.Pad...).
    /// </summary>
    public static class Controls
    {
        /// <summary>True once the page says this is a phone or tablet.</summary>
        public static bool Phone;
        static Vector2 _padMove, _padLook;
        static readonly HashSet<string> Held = new HashSet<string>(), Pressed = new HashSet<string>(), Next = new HashSet<string>();
        static Ray? _tap;
        static Vector2? _tapAt;

        // ---- from the page
        public static void PadMove(string xy) => _padMove = Vector2.ClampMagnitude(Parse(xy), 1f);
        public static void PadLook(string xy) => _padLook += Parse(xy);
        public static void PadDown(string b) { if (Held.Add(b)) Next.Add(b); }
        public static void PadUp(string b) => Held.Remove(b);
        /// <summary>A quick tap on the game picture; 0..1 from the bottom left.</summary>
        public static void PadTap(string xy) => _tapAt = Parse(xy);

        static Vector2 Parse(string s)
        {
            var p = (s ?? "").Split(',');
            float x, y;
            if (p.Length < 2 || !float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)
                || float.IsNaN(x) || float.IsNaN(y)) return Vector2.zero;
            return new Vector2(x, y);
        }

        /// <summary>Once per frame, before anything reads the controls.</summary>
        public static void NewFrame(Camera cam)
        {
            Pressed.Clear();
            foreach (var n in Next) Pressed.Add(n);
            Next.Clear();
            _tap = _tapAt.HasValue && cam != null ? cam.ViewportPointToRay(new Vector3(_tapAt.Value.x, _tapAt.Value.y, 0)) : (Ray?)null;
            _tapAt = null;
        }

        static bool Pad(string b) => Pressed.Contains(b);
        /// <summary>Keyboard letters only count when you're not typing on the computer.</summary>
        static bool Key(KeyCode k) => !Computer.Typing && Keys.Down(k);
        static bool KeyHeld(KeyCode k) => !Computer.Typing && Keys.Held(k);
        static bool MouseIn => Cursor.lockState == CursorLockMode.Locked;

        public static Vector2 Move
        {
            get
            {
                var v = _padMove;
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
            var v = _padLook;
            _padLook = Vector2.zero;
            if (MouseIn) v += Keys.MouseDelta() * 0.12f;
            if (KeyHeld(KeyCode.LeftArrow)) v.x -= 110f * Time.deltaTime;
            if (KeyHeld(KeyCode.RightArrow)) v.x += 110f * Time.deltaTime;
            if (KeyHeld(KeyCode.UpArrow)) v.y += 80f * Time.deltaTime;
            if (KeyHeld(KeyCode.DownArrow)) v.y -= 80f * Time.deltaTime;
            return v;
        }

        /// <summary>Tapped straight on something (phones).</summary>
        public static bool Tap(out Ray ray) { ray = _tap ?? default(Ray); return _tap.HasValue; }

        public static bool Jump => Key(KeyCode.Space) || Pad("jump");
        public static bool JumpHeld => KeyHeld(KeyCode.Space) || Held.Contains("jump");
        public static bool Down => KeyHeld(KeyCode.LeftControl);
        public static bool Run => KeyHeld(KeyCode.LeftShift) || _padMove.magnitude > 0.95f;
        public static bool Use => (MouseIn && Keys.MouseDown(0)) || Key(KeyCode.E) || Pad("use");
        public static bool UseHeld => (MouseIn && Keys.MouseHeld(0)) || KeyHeld(KeyCode.E) || Held.Contains("use");
        public static bool Grab => (MouseIn && Keys.MouseDown(1)) || Key(KeyCode.F) || Pad("grab");
        public static bool GrabHeld => (MouseIn && Keys.MouseHeld(1)) || KeyHeld(KeyCode.F) || Held.Contains("grab");
        public static bool Ability => Key(KeyCode.Q) || Pad("ability");
        public static bool Menu => Key(KeyCode.Tab) || Pad("menu");
        public static bool NextTool => Key(KeyCode.R) || Pad("tool");
        public static bool RipSelf => Key(KeyCode.X) || Pad("rip");
        public static bool Torch => Key(KeyCode.T) || Pad("torch");
        /// <summary>The menu on your wrist.</summary>
        public static bool Wrist => Key(KeyCode.M) || Pad("wrist");
        public static bool Hub => Key(KeyCode.H) || Pad("hub");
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
