using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The voyage as you see it. The ship stands still, so nobody gets seasick; the sea slides past underneath, islands come alongside,
    /// the black ship catches up, arms come out of the water. Also what your hands do: the cannons, the wheel, the harbour's bell.
    /// </summary>
    public class PirateView : MonoBehaviour
    {
        static Game G => Game.Instance;
        public static PirateView Now { get; private set; }
        /// <summary>For the automatic playtest.</summary>
        public static int Shots;
        public string Report => Now == null ? "-" : $"{_now} {Mathf.RoundToInt(_hull)} {Mathf.RoundToInt(_food)} {_loot} {_isle} {(_sink >= 0f ? 1 : 0)} {_live} {_helm} {LoadsView.Knocks}";

        sealed class Arm { public Transform Root; public int Hp; public float Up, Slam = -1f; public Vector3 At, Aim; }
        sealed class Drift { public Transform Root; public float X, Z; public bool Seen; }
        sealed class Ball { public Transform Root; public Vector3 A, B; public float T, Time; public string How; }
        readonly List<Arm> _arms = new List<Arm>();
        readonly Dictionary<int, Drift> _drift = new Dictionary<int, Drift>();
        readonly List<Ball> _balls = new List<Ball>();
        readonly List<Transform> _foam = new List<Transform>(), _rocks = new List<Transform>();
        Sea _now = Sea.Sailing, _was = (Sea)99;
        float _left, _t, _hull = 100f, _food = 100f, _multi = 1f, _foeZ, _sink = -1f, _speed, _shownFoe, _swell = 0.16f, _spin, _rest, _tell, _gull = 4f, _flash, _day = 1f;
        int _port, _starboard, _helm = 1, _loot, _isle = -1, _live;
        Vector4 _sea;
        TextMesh _l, _r, _log;
        Transform _wheel, _whale, _wake;
        Weather _rain;
        WorldBoard _shop;
        Light _bolt;
        readonly float[] _turn = new float[2];
        readonly bool[] _held = new bool[2], _pulled = new bool[2];

        SeaMap Map => G.Map as SeaMap;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Awake() { Now = this; Shots = 0; }
        void OnDestroy()
        {
            if (Now == this) Now = null;
            foreach (var t in new[] { _wheel, _whale }) if (t != null) Destroy(t.gameObject);
            if (_shop != null) Destroy(_shop.gameObject);
        }

        void Start()
        {
            // The log: a board nailed to the mast, for whoever stands at the wheel, and what's ahead on both sides of it.
            _log = Make.Text(transform, "", V(0, 7.95f, -6.4f), 0.16f, new Color(1f, 0.93f, 0.72f));
            _l = Make.Text(transform, "", V(-1.7f, 7.55f, -6.6f), 0.2f, Color.white);
            _r = Make.Text(transform, "", V(1.7f, 7.55f, -6.6f), 0.2f, Color.white);
            foreach (var t in new[] { _log, _l, _r }) t.transform.rotation = Quaternion.identity;
            _wheel = new GameObject("Helm").transform;
            _wheel.position = SeaMap.Wheel;
            var rng = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                var f = Make.Shape(PrimitiveType.Sphere, transform, "Foam", Vector3.zero, V(0.5f + (float)rng.NextDouble() * 1.1f, 0.03f, 2f + (float)rng.NextDouble() * 4f), "Foam").transform;
                f.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float side = i % 2 == 0 ? -1f : 1f;
                f.position = V(side * (6.5f + (float)rng.NextDouble() * 34f), 0, (float)rng.NextDouble() * 180f - 90f);
                _foam.Add(f);
            }
            for (int i = 0; i < 4; i++)
            {
                var r = new GameObject("Rocks").transform;
                r.SetParent(transform, false);
                Make.Model("SeaRocks", r);
                r.position = V((i % 2 == 0 ? -1f : 1f) * (34f + i * 9f), -0.4f, -90f + i * 75f);
                r.rotation = Quaternion.Euler(0, i * 80f, 0);
                _rocks.Add(r);
            }
            // White water where the bow cuts through
            _wake = new GameObject("Wake").transform;
            _wake.SetParent(transform, false);
            foreach (int s in new[] { -1, 1 }) { var w = Make.Shape(PrimitiveType.Sphere, _wake, "Wake", V(s * 2.6f, 0.04f, 14f), V(0.8f, 0.16f, 9f), "Foam").transform; w.localRotation = Quaternion.Euler(0, s * 22f, 0); }
            _bolt = new GameObject("Lightning").AddComponent<Light>();
            _bolt.transform.SetParent(transform, false);
            _bolt.transform.position = V(6f, 26f, 10f);
            _bolt.type = LightType.Point; _bolt.range = 70f; _bolt.color = new Color(0.75f, 0.85f, 1f); _bolt.intensity = 0f; _bolt.enabled = false;
        }

        // ---------------------------------------------------------------- news

        static bool F(string s, out float f) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
        static float N(string[] p, int i) { float f; return i < p.Length && F(p[i], out f) ? f : 0f; }

        public void Hear(RoundInfo r)
        {
            foreach (var d in _drift.Values) d.Seen = false;
            int arms = 0;
            foreach (var o in r.Options)
            {
                if (!o.StartsWith("stat-")) continue;
                var p = o.Split(' ');
                switch (p[0])
                {
                    case "stat-sea":
                        _now = (Sea)(int)N(p, 1); _left = N(p, 2); _port = (int)N(p, 3); _starboard = (int)N(p, 4); _helm = (int)N(p, 5);
                        float t = N(p, 6);
                        if (_now != _was || Mathf.Abs(t - _t) > 0.7f) _t = t;
                        break;
                    case "stat-ship": _hull = N(p, 1); _food = N(p, 2); _loot = (int)N(p, 3); _multi = N(p, 4); _isle = (int)N(p, 5); break;
                    case "stat-foe":
                        _foeZ = N(p, 1);
                        float s = N(p, 3);
                        if (s < 0f || _sink < 0f) _sink = s;
                        break;
                    case "stat-arm": Limb((int)N(p, 1), (int)N(p, 2), V(N(p, 3), 0, N(p, 4))); arms++; break;
                    case "stat-drift": Float((int)N(p, 1), p.Length > 2 ? p[2] : "food", N(p, 3), N(p, 4)); break;
                }
            }
            for (int i = _arms.Count - 1; i >= arms; i--) { if (_arms[i].Up < 0.02f) { Destroy(_arms[i].Root.gameObject); _arms.RemoveAt(i); } else _arms[i].Hp = 0; }
            _live = 0;
            foreach (var a in _arms) if (a.Hp > 0) _live++;
            List<int> gone = null;
            foreach (var d in _drift) if (!d.Value.Seen) (gone ?? (gone = new List<int>())).Add(d.Key);
            if (gone != null) foreach (int k in gone) { Destroy(_drift[k].Root.gameObject); _drift.Remove(k); }
            if (_now != _was) Turn();
        }

        void Limb(int i, int hp, Vector3 at)
        {
            while (_arms.Count <= i) _arms.Add(null);
            if (_arms[i] == null)
            {
                var a = new Arm { Root = new GameObject("Arm").transform, At = at, Hp = hp };
                a.Root.SetParent(transform, false);
                Make.Model(i % 2 == 0 ? "KrakenA" : "KrakenB", a.Root);
                Layers.SetRecursive(a.Root.gameObject, Layers.Actor);
                _arms[i] = a;
            }
            _arms[i].Hp = hp;
        }

        void Float(int id, string look, float x, float z)
        {
            Drift d;
            if (!_drift.TryGetValue(id, out d))
            {
                d = new Drift { Root = new GameObject("Drift").transform, X = x, Z = z };
                d.Root.SetParent(transform, false);
                var m = Make.Model(look == "food" ? "RumBarrel" : "LootChest", d.Root);
                if (m != null && look == "food") { m.transform.localScale *= 0.62f; m.transform.localRotation = Quaternion.Euler(74f, 0, 0) * m.transform.localRotation; }
                _drift[id] = d;
            }
            d.Seen = true;
            d.Z = Mathf.Abs(d.Z - z) > 1.2f ? z : d.Z;
        }

        /// <summary>Something else begins: the weather and the light go with it.</summary>
        void Turn()
        {
            _was = _now;
            bool storm = _now == Sea.Storm, ghost = _now == Sea.Ghost;
            _day = storm ? 0.32f : ghost ? 0.22f : _now == Sea.Kraken ? 0.62f : 1f;
            G.Map.Lights.Set(_day, 1f, ghost, ghost);
            if (storm && _rain == null) { _rain = gameObject.AddComponent<Weather>(); _rain.What = Weather.Kind.Rain; _rain.Much = 90f; }
            if (!storm && _rain != null) { Destroy(_rain); _rain = null; }
            if (_now == Sea.Raiders) Sfx.Play(Sfx.Horn, V(-14f, 5f, -30f), 1f);
            if (_now == Sea.Kraken) { Sfx.Play(Sfx.Rumble, V(0, 0, 2f), 1f); Sfx.Play(Sfx.Bubbles, V(4f, 1f, 4f), 1f); }
            if (ghost) Sfx.Play(Sfx.Whisper, G.Player.HeadPosition, 0.8f);
            if (_now == Sea.Whale && _whale == null)
            {
                _whale = new GameObject("Whale").transform;
                Make.Model("Whale", _whale);
                Layers.SetRecursive(_whale.gameObject, Layers.Actor);
            }
            if (_now != Sea.Whale && _whale != null) { Destroy(_whale.gameObject); _whale = null; }
        }

        /// <summary>Fx 63: a ball on its way, a wave, an arm coming down.</summary>
        public static void Show(NetAct a, Vector3 p, Vector3 q)
        {
            var v = Now;
            if (v == null) return;
            if (a.S == "slam") { if (a.B >= 0 && a.B < v._arms.Count && v._arms[a.B] != null) { v._arms[a.B].Slam = 0f; v._arms[a.B].Aim = p; } return; }
            if (a.S == "wave") { v._swing = Mathf.Sign(p.x); v._swingT = 0f; Sfx.Play(Sfx.Rumble, p, 1f); return; }
            Shots++;
            Sfx.Play(Sfx.Boom, p, 0.9f);
            Gore.Dust(p, (q - p).normalized, 14);
            Flash.Show(p, 0.5f);
            if (a.B >= 0) Fx.Shake(p, 5f);
            var b = new Ball { A = p, B = q, Time = Mathf.Max(0.1f, a.F), How = a.S, Root = Make.Shape(PrimitiveType.Sphere, v.transform, "Ball", p, Vector3.one * 0.26f, "Black").transform };
            v._balls.Add(b);
        }
        float _swing, _swingT = 9f;

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            var map = Map;
            var me = G.Player;
            if (map == null || me == null) return;
            float dt = Time.deltaTime;
            _t += dt;
            _left -= dt;
            bool port = _now == Sea.Island || _now == Sea.Harbour;
            float still = port && _t > PirateMode.Coming - 2f && _left > PirateMode.Going - 1f ? 0f : 1f;
            _speed = Mathf.MoveTowards(_speed, (port ? 5f * still : _now == Sea.Storm ? 11f : _now == Sea.Kraken ? 1.5f : 8.5f), dt * 4f);
            _swell = Mathf.MoveTowards(_swell, _now == Sea.Storm ? 0.85f : port ? 0.07f : _now == Sea.Kraken ? 0.3f : _now == Sea.Ghost ? 0.05f : 0.2f, dt * 0.16f);
            _sea.y += _speed * dt;
            _sea.z = _swell;
            Shader.SetGlobalVector("_BoscisSea", _sea);

            // Whatever comes alongside
            float off = 0f;
            if (port)
            {
                if (_t < PirateMode.Coming) { float k = 1f - Mathf.Clamp01(_t / PirateMode.Coming); off = SeaMap.Away * k * k; }
                else if (_left < PirateMode.Going) { float k = Mathf.Clamp01(1f - _left / PirateMode.Going); off = -SeaMap.Away * k * k; }
            }
            map.Sail(port ? _isle : -1, off);
            if (_sink >= 0f) _sink += dt;
            _shownFoe = _now == Sea.Raiders && Mathf.Abs(_shownFoe - _foeZ) < 60f ? Mathf.Lerp(_shownFoe, _foeZ, 1f - Mathf.Exp(-5f * dt)) : _foeZ;
            map.Raid(_now == Sea.Raiders && _sink < 9f, _shownFoe, Mathf.Clamp01(Mathf.Max(0f, _sink) / 8f));
            if (_sink > 0f && _sink < 7f && Random.value < dt * 5f) { Vector3 b = V(SeaMap.FoeX + Random.Range(-3f, 4f), Random.Range(2f, 6f), _shownFoe + Random.Range(-9f, 9f)); Gore.Dust(b, Vector3.up, 6); if (Random.value < 0.3f) Sfx.Play(Sfx.RockBreak, b, 0.7f); }

            Water(dt);
            Arms(dt);
            Balls(dt);
            if (_whale != null) Whale(dt);
            Sky(dt);
            Signs(me);
            if (!me.Dead) { Wheel(me, dt); Guns(me); Chop(me, dt); }
            Harbour(me);
        }

        void Water(float dt)
        {
            float go = _speed * dt;
            foreach (var f in _foam)
            {
                Vector3 p = f.position;
                p.z -= go;
                if (p.z < -90f) { p.z += 180f; p.x = Mathf.Sign(p.x) * Random.Range(6.5f, 40f); }
                p.y = SeaMap.Wave(p.x, p.z, _sea) + 0.02f;
                f.position = p;
            }
            foreach (var r in _rocks)
            {
                Vector3 p = r.position;
                p.z -= go;
                if (p.z < -170f) p = V(Mathf.Sign(p.x) * Random.Range(40f, 85f), -0.4f, 170f);
                r.position = p;
                bool show = Mathf.Abs(p.x) > 60f || _now == Sea.Sailing || _now == Sea.Storm;
                if (r.gameObject.activeSelf != show) r.gameObject.SetActive(show);
            }
            _wake.localScale = V(1f, 1f, Mathf.Clamp(_speed / 8f, 0.05f, 1.3f));
            _wake.localPosition = V(0, 0, 14f * (1f - _wake.localScale.z));
            if (_speed > 5f && Random.value < dt * _speed * 0.7f) Gore.Flake(V(Random.Range(-1.6f, 1.6f), 0.7f, 18.6f), V(Random.Range(-1.5f, 1.5f), 2.4f, -2f), 0.8f);
            foreach (var d in _drift.Values)
            {
                d.Z -= 2.6f * dt;
                float y = SeaMap.Wave(d.X, d.Z, _sea);
                d.Root.SetPositionAndRotation(V(d.X, y + 0.05f, d.Z), Quaternion.Euler(Mathf.Sin(Time.time * 1.3f + d.Z) * 9f, d.X * 40f, Mathf.Cos(Time.time * 1.1f + d.X) * 11f));
            }
            // A wave over the side
            _swingT += dt;
            if (_swingT < 3f)
            {
                float k = _swingT / 1.8f;
                if (k < 1.15f && Random.value < dt * 60f) for (int i = 0; i < 3; i++) Gore.Flake(V(_swing * Mathf.Lerp(15f, 4f, Mathf.Clamp01(k)), Mathf.Lerp(0.5f, 5f, k), Random.Range(-12f, 14f)), V(-_swing * 5f, 1.5f, 0), 1f);
                if (k >= 1f && k - dt / 1.8f < 1f) { for (int i = 0; i < 6; i++) Gore.Splash(V(_swing * Random.Range(1f, 4f), 3.2f, Random.Range(-5f, 12f))); Sfx.Play(Sfx.Splash, V(_swing * 4f, 3f, 2f), 1f); Fx.Shake(V(0, 4f, 2f), 7f); }
            }
        }

        void Arms(float dt)
        {
            foreach (var a in _arms)
            {
                if (a == null) continue;
                a.Up = Mathf.MoveTowards(a.Up, a.Hp > 0 && _now == Sea.Kraken && _t > 1.5f ? 1f : 0f, dt * 0.45f);
                float side = Mathf.Sign(a.At.x), t = Time.time + a.At.z, k = a.Up * a.Up * (3f - 2f * a.Up), lean = 0f, yaw = 0f;
                if (a.Slam >= 0f)
                {
                    a.Slam += dt;
                    lean = a.Slam < 0.95f ? -16f * Mathf.SmoothStep(0f, 1f, a.Slam / 0.95f) : a.Slam < 1.3f ? Mathf.Lerp(-16f, 62f, (a.Slam - 0.95f) / 0.35f) : Mathf.Lerp(62f, 0f, (a.Slam - 1.7f) / 1.2f);
                    yaw = Mathf.Clamp((a.Aim.z - a.At.z) * -side * 9f, -45f, 45f) * Mathf.Clamp01(a.Slam * 2f);
                    if (a.Slam > 3f) a.Slam = -1f;
                }
                a.Root.SetPositionAndRotation(a.At + V(side * 1.1f, -9f * (1f - k) - 0.6f, 0), Quaternion.Euler(Mathf.Sin(t * 0.9f) * 3f, yaw, side * (lean + 5f + Mathf.Sin(t * 0.7f) * 4f)) * Quaternion.Euler(0, side > 0f ? 0f : 180f, 0));
            }
        }

        void Balls(float dt)
        {
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                var b = _balls[i];
                b.T += dt / b.Time;
                float far = (b.B - b.A).magnitude;
                b.Root.position = Vector3.Lerp(b.A, b.B, b.T) + Vector3.up * Mathf.Sin(Mathf.Clamp01(b.T) * Mathf.PI) * far * (b.How == "foe" ? 0.28f : 0.05f);
                if (b.T < 1f) continue;
                if (b.How == "sea") { Gore.Splash(b.B); Sfx.Play(Sfx.Splash, b.B, 0.7f); }
                else if (b.How == "hit") { Gore.Boom(b.B, 1.6f); Sfx.Play(Sfx.RockBreak, b.B, 1f); Gore.Dust(b.B, Vector3.right, 16); }
                Destroy(b.Root.gameObject);
                _balls.RemoveAt(i);
            }
        }

        /// <summary>Up out of the water on the right, down again, and then right under the ship.</summary>
        void Whale(float dt)
        {
            float t = _t, was = t - dt;
            Vector3 p; Quaternion r;
            if (t < 7.5f)
            {
                float k = Mathf.Clamp01((t - 3f) / 4f);
                p = V(17f, -9f + Mathf.Sin(k * Mathf.PI) * 14f, Mathf.Lerp(26f, -8f, k));
                r = Quaternion.Euler(Mathf.Lerp(-48f, 52f, k), 180f, Mathf.Sin(k * 3f) * 30f);
                if (was < 3.4f && t >= 3.4f || was < 6.4f && t >= 6.4f) { for (int i = 0; i < 9; i++) Gore.Splash(V(17f + Random.Range(-4f, 4f), 0.4f, p.z + Random.Range(-5f, 5f))); Sfx.Play(Sfx.Splash, p, 1f); Sfx.Play(Sfx.Boom, p, 0.5f); }
            }
            else if (t < 13f) { float k = (t - 7.5f) / 3.7f; p = V(0, Mathf.Lerp(-14f, -3.4f, Mathf.Clamp01(k)), 4f); r = Quaternion.Euler(-8f, 20f, 0); }
            else { p = V(-15f - (t - 13f) * 1.6f, -0.9f + Mathf.Sin(t * 0.9f) * 0.9f, -4f + (t - 13f) * 3.4f); r = Quaternion.Euler(Mathf.Cos(t * 0.9f) * -9f, -22f, 0); if (Random.value < dt * 14f) Gore.Flake(p + V(0, 2.2f, 3.6f), V(0, 5f, 0), 1.2f); }
            _whale.SetPositionAndRotation(p, r);
            var tail = Make.Find(_whale, "Whaleskin_Tail");
            if (tail != null) tail.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.4f) * 16f, 0, 0);
            foreach (int s in new[] { 0, 1 }) { var f = Make.Find(_whale, s == 0 ? "Whaleskin_FinL" : "Whaleskin_FinR"); if (f != null) f.localRotation = Quaternion.Euler(0, 0, (s == 0 ? 1f : -1f) * Mathf.Sin(t * 1.6f) * 18f); }
        }

        void Sky(float dt)
        {
            _flash -= dt;
            if (_now == Sea.Storm && _flash < -4f && Random.value < dt * 0.35f) { _flash = 0.35f; Sfx.Play(Sfx.Boom, V(Random.Range(-30f, 30f), 20f, 30f), 0.9f); }
            bool on = _flash > 0f && Random.value < 0.7f;
            if (_bolt.enabled != on) _bolt.enabled = on;
            if (on) _bolt.intensity = 5f;
            _gull -= dt;
            if (_gull < 0f && _now != Sea.Storm && _now != Sea.Ghost) { _gull = Random.Range(5f, 14f); Sfx.Play(Sfx.Gull, V(Random.Range(-15f, 15f), 14f, Random.Range(-10f, 20f)), 0.4f); }
        }

        void Signs(PlayerRig me)
        {
            bool choose = _now == Sea.Sailing;
            Color on = new Color(1f, 0.82f, 0.3f), no = new Color(0.72f, 0.78f, 0.85f, 0.85f);
            string l = choose ? "< " + Voyage.Name((Sea)_port) : "", r = choose ? Voyage.Name((Sea)_starboard) + " >" : "";
            if (_l.text != l) _l.text = l;
            if (_r.text != r) _r.text = r;
            _l.color = _helm < 0 ? on : no;
            _r.color = _helm > 0 ? on : no;
            string log = $"HULL {Mathf.CeilToInt(_hull)}   FOOD {Mathf.CeilToInt(_food)}   {_loot} x{_multi.ToString("0.##", CultureInfo.InvariantCulture)}" + (choose && _left > 0f ? $"   {Mathf.CeilToInt(_left)}" : "");
            if (_log.text != log) _log.text = log;
            _log.color = _hull < 30f || _food < 20f ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.93f, 0.72f);
        }

        // ---------------------------------------------------------------- your hands

        void Do(int what, int which = 0, float f = 0f) => G.Do(new NetAct { Kind = ActKind.Perk, A = what, B = which, F = f });

        void Wheel(PlayerRig me, float dt)
        {
            if (_now != Sea.Sailing) { _spin = Mathf.MoveTowards(_spin, 0f, dt * 60f); return; }
            float want = _helm * 40f;
            bool mine = false;
            foreach (bool left in new[] { true, false })
            {
                int h = left ? 0 : 1;
                Vector3 d = (left ? me.LeftHandVisual : me.RightHandVisual).position - SeaMap.Wheel;
                bool now = me.InVR && XRInputs.Grip(Digits.Node(left)) > 0.5f && Mathf.Abs(d.z) < 0.4f && new Vector2(d.x, d.y).magnitude < 1.1f;
                float a = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                if (now && _held[h]) { _spin += Mathf.Clamp(Mathf.DeltaAngle(_turn[h], a), -20f, 20f); mine = true; }
                _held[h] = now;
                _turn[h] = a;
            }
            if (!me.InVR && Controls.Grab && (me.HeadPosition - SeaMap.Wheel).sqrMagnitude < 5f) { Do(PirateMode.Steer, -_helm); return; }
            if (!mine) { _spin = Mathf.MoveTowards(_spin, want, dt * 45f); return; }
            _rest -= dt;
            if (_rest < 0f && Mathf.Abs(_spin) > 30f && (int)Mathf.Sign(_spin) != _helm) { _rest = 0.6f; Do(PirateMode.Steer, (int)Mathf.Sign(_spin)); Sfx.Play(Sfx.Creak, SeaMap.Wheel, 0.7f); }
        }

        void Guns(PlayerRig me)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 c = SeaMap.Cannons[i], back = c + V(-Mathf.Sign(c.x) * 0.95f, 0.72f, 0);
                if (!me.InVR) { if (Controls.Use && (me.HeadPosition - back).sqrMagnitude < 2.2f) { Do(PirateMode.Fire, i); return; } continue; }
                foreach (bool left in new[] { true, false })
                {
                    int h = left ? 0 : 1;
                    var node = Digits.Node(left);
                    bool near = ((left ? me.LeftHandVisual : me.RightHandVisual).position - back).sqrMagnitude < 0.5f * 0.5f;
                    if (!near || me.Tools.HandBusy(node)) continue;
                    if (Time.time > _tell) { _tell = Time.time + 20f; G.ShowHud("Trigger: fire!", 1.5f); }
                    bool now = XRInputs.Trigger(node) > 0.6f;
                    if (now && !_pulled[h]) { XRInputs.Buzz(node, 1f, 0.2f); Do(PirateMode.Fire, i); }
                    _pulled[h] = now;
                }
            }
        }

        float _chop;
        Vector3 _lastL, _lastR;
        /// <summary>A blade (or a fist) through one of those arms, or a shot at it.</summary>
        void Chop(PlayerRig me, float dt)
        {
            _chop -= dt;
            Vector3 l = me.LeftHandVisual.position, r = me.RightHandVisual.position;
            float speed = Mathf.Max((l - _lastL).magnitude, (r - _lastR).magnitude) / Mathf.Max(0.001f, dt);
            _lastL = l; _lastR = r;
            if (_chop > 0f || _now != Sea.Kraken) return;
            for (int i = 0; i < _arms.Count; i++)
            {
                var a = _arms[i];
                if (a == null || a.Hp <= 0 || a.Up < 0.5f) continue;
                Vector3 foot = a.Root.position, top = foot + a.Root.up * 9f;
                var w = Weapons.Get(me.Tools.Gun);
                bool blade = w != null && w.Melee;
                if (me.InVR && speed > 1.6f && (Off(r, foot, top) < (blade ? 1.7f : 0.9f) || Off(l, foot, top) < 0.9f) || !me.InVR && Controls.Use && blade && Off(me.HeadPosition, foot, top) < 3f)
                { _chop = 0.3f; Do(PirateMode.Whack, i, blade ? 1f : 0f); Sfx.Play(Sfx.Splat, r, 0.8f); return; }
            }
        }
        static float Off(Vector3 p, Vector3 a, Vector3 b) { Vector3 d = b - a; return (a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(0.01f, d.sqrMagnitude)) - p).magnitude; }

        /// <summary>Somebody shot something: was it an arm?</summary>
        public static void Hit(Vector3 from, Vector3 to, int by, WeaponId with)
        {
            var v = Now;
            var w = Weapons.Get(with);
            if (v == null || by != G.MyId || w == null || w.Melee || v._now != Sea.Kraken) return;
            Vector3 way = (to - from).normalized;
            for (int i = 0; i < v._arms.Count; i++)
            {
                var a = v._arms[i];
                if (a == null || a.Hp <= 0) continue;
                for (float k = 0f; k <= 1f; k += 0.12f)
                {
                    Vector3 q = a.Root.position + a.Root.up * 9f * k, d = q - from;
                    float along = Vector3.Dot(d, way);
                    if (along < 0f || along > 40f || (d - way * along).magnitude > 1.1f) continue;
                    v.Do(PirateMode.Whack, i, 1f);
                    return;
                }
            }
        }

        void Harbour(PlayerRig me)
        {
            bool open = _now == Sea.Harbour && _t > PirateMode.Coming && _left > PirateMode.Going;
            if (open && _shop == null)
            {
                Vector3 at = SeaMap.On(V(31.6f, 0, -2.4f)) + Vector3.up * 1.25f;
                _shop = WorldBoard.Create(new Pose(at, Quaternion.Euler(0, -65f, 0)), new Vector2(1.7f, 1.25f), "PORT PROBOSCIS", false, transform);
                _shop.AddButton("REPAIR THE SHIP   60", new Vector2(0, 0.22f), new Vector2(1.45f, 0.24f), () => Do(PirateMode.Buy, 0));
                _shop.AddButton("BARREL OF FOOD   40", new Vector2(0, -0.06f), new Vector2(1.45f, 0.24f), () => Do(PirateMode.Buy, 1));
                _shop.AddButton("GO HOME WITH IT ALL", new Vector2(0, -0.38f), new Vector2(1.45f, 0.28f), () => Do(PirateMode.Home)).SetStyle("Yellow");
            }
            if (_shop != null && _shop.gameObject.activeSelf != open) _shop.gameObject.SetActive(open);
        }
    }
}
