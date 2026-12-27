using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The bus: three bright orange characters on the front and the back, and the little keyboard beside the driver to change them. 38E, 41, whatever.</summary>
    public class BusSign : MonoBehaviour
    {
        public const int Most = 3;
        /// <summary>For the automatic playtest.</summary>
        public static string Last = "";
        static readonly string[] Rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL<", "ZXCVBNM" };
        const float Key = 0.036f;
        static readonly Color Orange = new Color(1f, 0.42f, 0.02f);
        Car _car;
        PixelText _front, _back, _small;
        Transform _pad;
        readonly bool[] _in = { true, true };
        float _again, _typed = -99f;
        public string Text { get; private set; }

        public static void Put(Car car)
        {
            var s = car.gameObject.AddComponent<BusSign>();
            s._car = car;
            s.Build();
        }

        void Build()
        {
            _front = Lamp("Number", new Vector3(0, 2.425f, 5.407f), Quaternion.Euler(0, 180f, 0), 0.031f);
            _back = Lamp("NumberBack", new Vector3(0, 2.62f, -5.305f), Quaternion.identity, 0.031f);
            var plate = Make.Box(transform, "BackBoard", new Vector3(0, 2.62f, -5.292f), new Vector3(0.75f, 0.32f, 0.012f), "Black", 0.004f, false);
            plate.layer = Layers.Actor;
            // On the driver's left, tilted up to their eyes.
            _pad = new GameObject("BusKeys").transform;
            _pad.SetParent(transform, false);
            _pad.localPosition = new Vector3(0.20f, 1.52f, 4.50f);
            _pad.localRotation = Quaternion.LookRotation(new Vector3(-0.42f, -0.62f, 0.52f), Vector3.up);
            Make.Box(_pad, "Pad", new Vector3(0, 0.03f, 0.012f), new Vector3(0.40f, 0.27f, 0.02f), "Black", 0.008f, false);
            Make.Box(_pad, "Screen", new Vector3(0, 0.115f, 0f), new Vector3(0.22f, 0.075f, 0.01f), "Gunmetal", 0.004f, false);
            _small = PixelText.On(_pad, "SmallNumber", 0.0068f, Orange, false, Layers.Small);
            _small.Lamps = true; _small.Shadow = false;
            _small.transform.localPosition = new Vector3(0, 0.111f, -0.008f);
            for (int r = 0; r < Rows.Length; r++)
                for (int c = 0; c < Rows[r].Length; c++)
                {
                    var at = At(r, c);
                    Make.Box(_pad, "Key", new Vector3(at.x, at.y, 0f), new Vector3(Key * 0.86f, Key * 0.86f, 0.012f), "Trim", 0.003f, false).layer = Layers.Small;
                    var t = PixelText.On(_pad, "KeyText", 0.0026f, new Color(0.05f, 0.05f, 0.06f), false, Layers.Small);
                    t.Shadow = false;
                    t.Text = Rows[r][c].ToString();
                    t.transform.localPosition = new Vector3(at.x, at.y - 0.001f, -0.0075f);
                }
            string[] some = { "41", "38E", "2", "61", "X9", "240" };
            // (The bus has no number of its own yet while it's being built.)
            Show(some[Mathf.Abs(Mathf.RoundToInt(transform.position.x * 7f + transform.position.z * 3f)) % some.Length]);
        }

        PixelText Lamp(string name, Vector3 at, Quaternion turn, float dot)
        {
            var t = PixelText.On(transform, name, dot, Orange, false, Layers.Actor);
            t.Lamps = true; t.Shadow = false;
            t.transform.localPosition = at;
            t.transform.localRotation = turn;
            return t;
        }

        static Vector3 At(int row, int col) => new Vector3((col - 4.5f) * Key + (row == 3 ? Key * 0.5f : 0f), 0.05f - row * Key, 0f);

        void Show(string text)
        {
            Text = text;
            _front.Text = _back.Text = text;
            _small.Text = text.Length == 0 ? "_" : text;
        }

        /// <summary>Everybody: what it says now.</summary>
        public static void Take(NetAct a)
        {
            var car = Car.Of(NetThing.Get(a.B));
            var s = car != null ? car.GetComponent<BusSign>() : null;
            if (s == null) return;
            var clean = "";
            foreach (char c in (a.S ?? "").ToUpperInvariant()) if (clean.Length < Most && (c >= '0' && c <= '9' || c >= 'A' && c <= 'Z')) clean += c;
            s.Show(clean);
            Last = clean;
        }

        void Type(char c, XRNode hand)
        {
            string t = Text;
            if (c == '<') t = t.Length > 0 ? t.Substring(0, t.Length - 1) : t;
            else t = t.Length >= Most || Time.time - _typed > 5f ? c.ToString() : t + c;   // full, or somebody else's old number: start again
            _typed = Time.time;
            XRInputs.Buzz(hand, 0.4f, 0.03f);
            Sfx.Play(Sfx.Key, _pad.position, 0.8f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 58, B = _car.Thing.Id, S = t });
        }

        /// <summary>For the automatic playtest: type a whole word.</summary>
        public void TypeAll(string word) { foreach (char c in word) Type(c, XRNode.LeftHand); }

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || _car.Thing == null) return;
            // Whoever came in later hears it too.
            _again += Time.deltaTime;
            if (g.IsHost && _again > 9f) { _again = 0f; g.Emit(new NetAct { Kind = ActKind.Fx, A = 58, B = _car.Thing.Id, S = Text }); }
            var p = g.Player;
            if (!p.InVR || (p.HeadPosition - _pad.position).sqrMagnitude > 2.2f) return;
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                Vector3 l = _pad.InverseTransformPoint(p.Fingertip(left, 0));
                bool near = Mathf.Abs(l.x) < 0.21f && Mathf.Abs(l.y) < 0.17f && l.z > -0.2f && l.z < 0.12f;
                if (!near) { _in[i] = true; continue; }
                p.Pointing(left);
                bool deep = l.z > -0.012f, tap = left && Digits.Tap(left, 0);
                if ((deep && !_in[i] || tap) && l.z < 0.08f)
                    for (int r = 0; r < Rows.Length; r++)
                        for (int c = 0; c < Rows[r].Length; c++)
                        {
                            Vector3 k = At(r, c);
                            if (Mathf.Abs(l.x - k.x) < Key * 0.5f && Mathf.Abs(l.y - k.y) < Key * 0.5f) { Type(Rows[r][c], Digits.Node(left)); r = 9; break; }
                        }
                _in[i] = deep;
            }
        }
    }
}
