using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Your neighbourhood: the bins and freezers, the police car, which box an officer is walking up to, and how nervous they are.</summary>
    public class PoliceView : MonoBehaviour
    {
        static Game G => Game.Instance;
        public static PoliceView Now { get; private set; }
        sealed class Box { public int Kind, Look; public bool Full; public Transform Root, Lid; public Vector3 At; public float Open; public PixelText Text; public MeshRenderer Mark; }
        readonly Dictionary<int, Box> _boxes = new Dictionary<int, Box>();
        int _part = -1, _nana, _body;
        float _left, _nerves, _lamp, _siren, _rest, _drive, _yaw;
        Vector3 _mid, _carAt;
        Transform _car;
        Light _blue;
        WorldBoard _choose;
        PixelText _meter;
        readonly bool[] _grip = new bool[2];

        void Awake() { Now = this; }
        void OnDestroy() { if (Now == this) Now = null; if (_choose != null) Destroy(_choose.gameObject); }
        void Start()
        {
            _meter = PixelText.On(transform, "Nerves", 0.012f, Color.white, true, Layers.Actor);
            _meter.gameObject.SetActive(false);
        }

        static float N(string[] p, int i) { float f; return i < p.Length && float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0f; }

        public void Hear(RoundInfo r)
        {
            foreach (var o in r.Options)
            {
                if (!o.StartsWith("stat-")) continue;
                var p = o.Split(' ');
                if (p[0] == "stat-police")
                {
                    int part = (int)N(p, 1);
                    _left = N(p, 2); _nerves = N(p, 4); _nana = (int)N(p, 5); _body = (int)N(p, 6); _mid = new Vector3(N(p, 7), N(p, 8), N(p, 9));
                    if (part != _part) { if (part == 2) _drive = 0f; _part = part; }
                }
                else if (p[0] == "stat-car") { _carAt = new Vector3(N(p, 1), N(p, 2), N(p, 3)); _yaw = N(p, 4); }
                else if (p[0] == "stat-box") See((int)N(p, 1), (int)N(p, 2), new Vector3(N(p, 3), N(p, 4), N(p, 5)), N(p, 6), N(p, 7) > 0.5f, (int)N(p, 8));
            }
        }

        void See(int id, int kind, Vector3 at, float yaw, bool full, int look)
        {
            Box b;
            if (!_boxes.TryGetValue(id, out b))
            {
                b = new Box { Kind = kind, At = at, Root = new GameObject("Box " + PoliceMode.Names[kind]).transform };
                b.Root.SetParent(transform, false);
                b.Root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                var m = Make.Model(PoliceMode.Boxes[kind], b.Root);
                if (m != null)
                {
                    b.Lid = Make.Find(m.transform, "Trim_Lid") ?? Make.Find(m.transform, "White_Lid");
                    var box = m.AddComponent<BoxCollider>();
                    var bounds = new Bounds(at, Vector3.zero);
                    foreach (var r in m.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                    var d = new GameObject("Hit") { layer = Layers.World };
                    d.transform.SetParent(b.Root, false);
                    Destroy(box);
                    var c = d.AddComponent<BoxCollider>();
                    float s = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f ? 1f : 0f;
                    c.size = new Vector3(Mathf.Lerp(bounds.size.x, bounds.size.z, s), bounds.size.y, Mathf.Lerp(bounds.size.z, bounds.size.x, s)) * 0.94f;
                    c.center = new Vector3(0, bounds.center.y - at.y, 0);
                    b.Text = PixelText.On(b.Root, "What", 0.011f, Color.white, false, Layers.Actor);
                    b.Text.transform.localPosition = Vector3.up * (bounds.max.y - at.y + 0.35f);
                }
                _boxes[id] = b;
            }
            if (b.Look != look && look == 1 && full) Sfx.Play(Sfx.Bell, at + Vector3.up, 0.6f); // that's the wrong one!
            if (b.Look != 2 && look == 2 || b.Full != full) { b.Open = 1f; Sfx.Play(Sfx.Creak, at + Vector3.up, 0.7f); }
            b.Look = look;
            b.Full = full;
        }

        void Do(int what, int which = 0) { if (_rest > 0f) return; _rest = 0.5f; G.Do(new NetAct { Kind = ActKind.Perk, A = what, B = which }); }

        void Update()
        {
            var me = G.Player;
            if (me == null) return;
            float dt = Time.deltaTime;
            _rest -= dt;
            _left -= dt;
            Vector3 eye = me.HeadPosition;
            foreach (var b in _boxes.Values)
            {
                b.Open = Mathf.MoveTowards(b.Open, b.Look == 2 ? 1f : 0f, dt * 1.6f);
                if (b.Lid != null) b.Lid.localRotation = Quaternion.Euler(-78f * Mathf.SmoothStep(0f, 1f, b.Open), 0, 0);
                if (b.Text == null) continue;
                float far = (eye - b.At).magnitude;
                bool hot = b.Look > 0 && _part == 2, show = hot || far < 6f || b.Full && _part >= 1 && far < 60f;
                if (b.Text.gameObject.activeSelf != show) b.Text.gameObject.SetActive(show);
                if (!show) continue;
                string t = hot ? (b.Look == 2 ? "SEARCHING" : "NEXT") : b.Full ? "IT'S IN HERE" : PoliceMode.Names[b.Kind];
                if (b.Text.Text != t) b.Text.Text = t;
                b.Text.Ink = hot && b.Full ? new Color(1f, 0.25f, 0.2f) : hot ? new Color(1f, 0.85f, 0.3f) : b.Full ? new Color(0.35f, 0.8f, 1f) : Color.white;
                Vector3 d = b.Text.transform.position - eye; d.y = 0;
                if (d.sqrMagnitude > 0.01f) b.Text.transform.rotation = Quaternion.LookRotation(d);
                b.Text.transform.localScale = Vector3.one * Mathf.Clamp(far / 5f, 1f, 5f);
            }
            Car(dt);
            Choose(me);
            // How nervous they are: over the head of the one closest to you
            bool meter = _part == 2;
            if (_meter.gameObject.activeSelf != meter) _meter.gameObject.SetActive(meter);
            if (meter)
            {
                int n = Mathf.RoundToInt(_nerves / 10f);
                string s = "SUSPICION " + new string('I', n) + new string('.', 10 - n);
                if (_meter.Text != s) _meter.Text = s;
                _meter.Ink = Color.Lerp(new Color(0.6f, 1f, 0.6f), new Color(1f, 0.25f, 0.2f), _nerves / 100f);
                Vector3 f = me.Camera.transform.forward;
                Vector3 at = eye + Quaternion.Euler(0, me.Camera.transform.eulerAngles.y, 0) * new Vector3(0, 0.62f, 1.9f);
                _meter.transform.position = Vector3.Lerp(_meter.transform.position, at, 1f - Mathf.Exp(-5f * dt));
                _meter.transform.rotation = Quaternion.LookRotation(_meter.transform.position - eye);
            }
            if (!me.Dead) Hands(me);
        }

        void Car(float dt)
        {
            bool here = _part == 2;
            if (_car == null)
            {
                if (!here) return;
                _car = new GameObject("PoliceCar").transform;
                _car.SetParent(transform, false);
                Make.Model("PoliceCar", _car);
                _blue = new GameObject("Blue").AddComponent<Light>();
                _blue.transform.SetParent(_car, false);
                _blue.transform.localPosition = Vector3.up * 2.1f;
                _blue.type = LightType.Point; _blue.range = 16f;
            }
            if (_car.gameObject.activeSelf != here) _car.gameObject.SetActive(here);
            if (!here) return;
            _drive = Mathf.Min(1f, _drive + dt / 2.6f);
            float k = 1f - (1f - _drive) * (1f - _drive);
            var turn = Quaternion.Euler(0, _yaw, 0);
            _car.SetPositionAndRotation(_carAt - turn * Vector3.forward * 30f * (1f - k), turn);
            _lamp += dt * 5f;
            bool red = Mathf.Repeat(_lamp, 2f) > 1f;
            _blue.color = red ? new Color(1f, 0.15f, 0.1f) : new Color(0.2f, 0.4f, 1f);
            _blue.intensity = 2.2f * Mathf.Abs(Mathf.Sin(_lamp * Mathf.PI));
            foreach (var n in new[] { "PaneBlue_Lights", "Red_Lights" }) { var l = Make.Find(_car, n); if (l != null && l.gameObject.activeSelf != (n[0] == 'R') == red) l.gameObject.SetActive((n[0] == 'R') == red); }
            _siren -= dt;
            if (_siren < 0f && _drive < 1f) { _siren = 0.42f; Sfx.Note(Sfx.Horn, _car.position, 0.5f, red ? 1.5f : 1.9f); }
        }

        /// <summary>Which way there's room for a board, as near to straight on as it gets: it used to end up inside a bin.</summary>
        static Vector3 Clear(Vector3 head, Vector3 f, out float room)
        {
            room = 1.5f;
            foreach (int turn in new[] { 0, 35, -35, 70, -70, 110, -110, 180 })
            {
                Vector3 way = Quaternion.Euler(0, turn, 0) * f;
                if (!Physics.SphereCast(head, 0.45f, way, out _hit, 1.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return way;
            }
            room = 0.9f;
            return f;
        }
        static RaycastHit _hit;

        void Choose(PlayerRig me)
        {
            bool open = _part == 0;
            if (open && _choose == null)
            {
                Vector3 f = me.Camera.transform.forward; f.y = 0; f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
                float room;
                f = Clear(me.HeadPosition, f, out room);
                _choose = WorldBoard.Create(new Pose(me.HeadPosition + f * room + Vector3.up * 0.05f, Quaternion.LookRotation(-f)), new Vector2(1.5f, 1.0f), "WHAT HAVE YOU GOT?", false, transform);
                _choose.AddButton("GLOWING BANANAS", new Vector2(0, 0.12f), new Vector2(1.25f, 0.24f), () => { _rest = 0f; Do(PoliceMode.Pick, 0); });
                _choose.AddButton("A BODY", new Vector2(0, -0.20f), new Vector2(1.25f, 0.24f), () => { _rest = 0f; Do(PoliceMode.Pick, 1); });
            }
            if (!open && _choose != null) { Destroy(_choose.gameObject); _choose = null; }
        }

        void Hands(PlayerRig me)
        {
            if (!me.InVR)
            {
                if (Controls.Grab && LoadsView.Mine == 0) Reach(me.HeadPosition + Vector3.down * 0.5f, 2.2f);
                if (Controls.Use) Do(PoliceMode.Talk);
                return;
            }
            foreach (bool left in new[] { true, false })
            {
                int h = left ? 0 : 1;
                var node = Digits.Node(left);
                bool now = XRInputs.Grip(node) > 0.6f;
                Vector3 palm = (left ? me.LeftHandVisual : me.RightHandVisual).position;
                if (now && !_grip[h] && LoadsView.Mine == 0 && !me.Tools.HandBusy(node)) Reach(palm, 1.1f);
                _grip[h] = now;
                // Wave at an officer and he stops for a chat.
                Vector3 up = palm - me.HeadPosition;
                if (_part == 2 && up.y > 0.05f && up.magnitude < 0.9f && _rest <= 0f) Do(PoliceMode.Talk);
            }
        }

        void Reach(Vector3 p, float far)
        {
            int best = -1;
            foreach (var b in _boxes) if (b.Value.Full) { float d = (b.Value.At + Vector3.up * 0.7f - p).magnitude; if (d < far) { far = d; best = b.Key; } }
            if (best >= 0) Do(PoliceMode.Out, best);
        }
    }
}
