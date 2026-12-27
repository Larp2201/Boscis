using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Draws what the small modes put in the world: golden bananas, bags, the potato, guns on the ground, the circle that shrinks, the next gate.</summary>
    public class PartyView : MonoBehaviour
    {
        public static bool Wants(GameMode? m) => m.HasValue && (int)m.Value >= (int)GameMode.Duel;

        sealed class Thing { public string Look; public int Owner; public Vector3 At; public Transform Root, Spin, Label; public bool Seen; }
        readonly Dictionary<string, Thing> _things = new Dictionary<string, Thing>();
        static readonly Dictionary<string, int> Count = new Dictionary<string, int>();
        /// <summary>For the automatic playtest.</summary>
        public static int Shown;
        RoundInfo _info;
        GameMode _mode;
        Transform _wall, _gate, _bar, _fill;
        float _wide = -1f, _tick, _fuse;

        public static PartyView On(ModeView v, GameMode mode) { var p = v.gameObject.AddComponent<PartyView>(); p._mode = mode; return p; }

        public void Hear(RoundInfo r)
        {
            _info = r;
            _fuse = r.Hazard;
            foreach (var t in _things.Values) t.Seen = false;
            Count.Clear();
            foreach (var o in r.Options)
            {
                var p = o.Split(' ');
                if (o.StartsWith("stat-") || o.StartsWith("load-") || o.StartsWith("knock-")) continue;
                int owner;
                float x, y, z;
                if (p.Length < 5 || !int.TryParse(p[1], out owner) || !Read(p[2], out x) || !Read(p[3], out y) || !Read(p[4], out z)) continue;
                int n;
                Count.TryGetValue(p[0], out n);
                Count[p[0]] = n + 1;
                string key = p[0].StartsWith("gun") || p[0].StartsWith("royale") || p[0].StartsWith("loot") || p[0] == "nana" ? p[0] + p[2] + p[4] : p[0] + n;
                Thing t;
                if (!_things.TryGetValue(key, out t)) { t = new Thing { Look = p[0] }; Build(t); _things[key] = t; }
                t.Seen = true;
                t.Owner = owner;
                t.At = new Vector3(x, y, z);
            }
            List<string> gone = null;
            foreach (var t in _things) if (!t.Value.Seen) (gone ?? (gone = new List<string>())).Add(t.Key);
            if (gone != null) foreach (var k in gone) { Destroy(_things[k].Root.gameObject); _things.Remove(k); }
            Shown = _things.Count;
        }
        static bool Read(string s, out float f) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);

        static GameObject Bare(PrimitiveType shape, Transform on, Vector3 at, Vector3 size, string mat)
        {
            var g = Make.Shape(shape, on, "Mark", at, size, mat);
            g.layer = Layers.Actor;
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        void Build(Thing t)
        {
            t.Root = new GameObject(t.Look).transform;
            t.Root.SetParent(transform, false);
            t.Spin = new GameObject("Spin").transform;
            t.Spin.SetParent(t.Root, false);
            string l = t.Look;
            if (IslandView.Loot(l, t.Root, t.Spin)) return;
            if (l.StartsWith("royale"))
            {
                string w = l.Substring(6);
                var m = Make.Model(w == "chest" ? "LootChest" : w == "crate" ? "SupplyCrate" : w == "med" ? "Medkit" : "PlateVest", t.Spin);
                if (m != null && w == "chest") { m.transform.localPosition = Vector3.up * 0.3f; m.transform.localScale *= 1.4f; }
                if (w == "crate" || w == "chest") Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 5f, new Vector3(0.09f, 5f, 0.09f), "Zone").GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Zone", w == "crate" ? new Color(1f, 0.4f, 0.2f, 0.5f) : new Color(1f, 0.85f, 0.3f, 0.35f));
                Layers.SetRecursive(t.Root.gameObject, Layers.Actor);
                return;
            }
            if (l.StartsWith("gun"))
            {
                int id;
                var w = int.TryParse(l.Substring(3), out id) ? Weapons.Get((WeaponId)id) : null;
                if (w != null) { var m = Make.Model(w.Model, t.Spin); if (m != null) m.transform.localScale *= 1.25f; }
                t.Spin.localPosition = Vector3.up * 0.5f;
                Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 0.02f, new Vector3(0.7f, 0.01f, 0.7f), "Zone");
                return;
            }
            int nr;
            if (l.StartsWith("job") && int.TryParse(l.Substring(3), out nr))
            {
                if (nr >= IslandMap.Jobs.Count) return;
                Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 0.05f, new Vector3(2.2f, 0.05f, 2.2f), "Zone");
                Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 9f, new Vector3(0.18f, 7f, 0.18f), "Zone");
                IslandView.Icon("job", t.Spin, Vector3.zero, 0.8f);
                t.Spin.localPosition = Vector3.up * 1.9f;
                t.Label = Make.Text(t.Root, IslandMap.Jobs[nr].Name, Vector3.up * 2.5f, 0.24f, Color.white).transform;
                return;
            }
            switch (l)
            {
                case "goal":
                    Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 0.06f, new Vector3(5f, 0.06f, 5f), "Zone").GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Zone", new Color(0.3f, 1f, 0.4f, 0.4f));
                    Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 30f, new Vector3(0.7f, 30f, 0.7f), "Zone").GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Zone", new Color(0.3f, 1f, 0.4f, 0.35f));
                    break;
                case "hoop":
                    for (int i = 0; i < 24; i++) Bare(PrimitiveType.Cube, t.Spin, Quaternion.Euler(0, 0, i * 15f) * new Vector3(0, 3f, 0), new Vector3(0.82f, 0.2f, 0.2f), "NeonOrange").transform.localRotation = Quaternion.Euler(0, 0, i * 15f);
                    break;
                case "nana":
                {
                    var m = Make.Model("Banana", t.Spin);
                    if (m != null) m.transform.localScale *= 2.4f;
                    break;
                }
                case "prey":
                    Bare(PrimitiveType.Cube, t.Spin, new Vector3(0, 1.7f, 0), Vector3.one * 0.22f, "MonsterEye").transform.localRotation = Quaternion.Euler(45f, 0, 45f);
                    break;
                case "gold0": case "gold1":
                {
                    var m = Make.Model("Banana", t.Spin);
                    if (m != null) { m.transform.localScale *= 5f; foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Palette.Mat("Gold"); }
                    t.Spin.localPosition = Vector3.up * 0.75f;
                    Bare(PrimitiveType.Sphere, t.Root, Vector3.up * 0.75f, Vector3.one * 1.1f, "Zone").GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Zone", Clear(CaptureMode.Coats[l == "gold0" ? 0 : 1], 0.22f));
                    break;
                }
                case "base0": case "base1":
                {
                    var c = Clear(CaptureMode.Coats[l == "base0" ? 0 : 1], 0.35f);
                    Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 0.08f, new Vector3(5f, 0.08f, 5f), "Zone").GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Zone", c);
                    Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 12f, new Vector3(0.4f, 12f, 0.4f), "Zone").GetComponent<Renderer>().sharedMaterial = Palette.Tinted("Zone", c);
                    break;
                }
                case "van":
                {
                    var m = Make.Model("SnubVan", t.Root);
                    if (m != null) { m.transform.localPosition = new Vector3(0, 0, 0); foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c); }
                    Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 0.06f, new Vector3(6f, 0.06f, 6f), "Zone");
                    Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 14f, new Vector3(0.4f, 12f, 0.4f), "Zone");
                    break;
                }
                case "vault": case "open":
                {
                    // A round steel door in a thick frame, shut or swung open.
                    Bare(PrimitiveType.Cube, t.Root, new Vector3(0, 1.1f, -0.75f), new Vector3(2.5f, 2.2f, 0.9f), "Gunmetal");
                    var hinge = new GameObject("Hinge").transform;
                    hinge.SetParent(t.Root, false);
                    hinge.localPosition = new Vector3(-0.85f, 1.1f, -0.26f);
                    hinge.localRotation = Quaternion.Euler(0, l == "open" ? 115f : 0f, 0);
                    Bare(PrimitiveType.Cylinder, t.Root, new Vector3(0, 1.1f, -0.31f), new Vector3(1.75f, 0.02f, 1.75f), "Black").transform.localRotation = Quaternion.Euler(90f, 0, 0);
                    Bare(PrimitiveType.Cylinder, hinge, new Vector3(0.85f, 0, 0), new Vector3(1.7f, 0.12f, 1.7f), "Zinc").transform.localRotation = Quaternion.Euler(90f, 0, 0);
                    for (int i = 0; i < 3; i++) Bare(PrimitiveType.Cube, hinge, new Vector3(0.85f, 0, 0.17f), new Vector3(0.95f, 0.07f, 0.07f), "Gold").transform.localRotation = Quaternion.Euler(0, 0, i * 60f);
                    if (l == "vault") Bare(PrimitiveType.Cylinder, t.Root, Vector3.up * 0.06f, new Vector3(6f, 0.06f, 6f), "Zone");
                    break;
                }
                case "bag":
                {
                    var m = Bare(PrimitiveType.Sphere, t.Spin, new Vector3(0, 0.24f, 0), new Vector3(0.46f, 0.46f, 0.4f), "Sack");
                    Bare(PrimitiveType.Cylinder, t.Spin, new Vector3(0, 0.49f, 0), new Vector3(0.15f, 0.06f, 0.15f), "Sack");
                    Bare(PrimitiveType.Cube, t.Spin, new Vector3(0, 0.25f, 0.2f), new Vector3(0.05f, 0.22f, 0.02f), "NeonGreen");
                    foreach (float y in new[] { 0.17f, 0.25f, 0.33f }) Bare(PrimitiveType.Cube, t.Spin, new Vector3(0, y, 0.2f), new Vector3(0.15f, 0.035f, 0.02f), "NeonGreen");
                    break;
                }
                case "potato":
                {
                    Bare(PrimitiveType.Sphere, t.Spin, Vector3.zero, new Vector3(0.17f, 0.24f, 0.16f), "Bark");
                    for (int i = 0; i < 5; i++) Bare(PrimitiveType.Sphere, t.Spin, Quaternion.Euler(i * 77f, i * 131f, 0) * new Vector3(0, 0, 0.077f), Vector3.one * 0.022f, "Black");
                    Bare(PrimitiveType.Cylinder, t.Spin, new Vector3(0, 0.15f, 0), new Vector3(0.018f, 0.05f, 0.018f), "White");
                    Bare(PrimitiveType.Sphere, t.Spin, new Vector3(0, 0.21f, 0), Vector3.one * 0.045f, "NeonOrange").name = "Spark";
                    break;
                }
                case "crown":
                {
                    var m = Make.Model("HatCrown", t.Spin);
                    if (m != null) m.transform.localScale *= 1.6f;
                    break;
                }
            }
        }

        static Color Clear(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void Update()
        {
            if (_info == null) return;
            var g = Game.Instance;
            float t = Time.time;
            foreach (var th in _things.Values)
            {
                var a = th.Owner >= 0 && th.Look != "boss" ? g.AvatarOf(th.Owner) : null;
                bool mine = th.Owner == g.MyId;
                if (th.Look == "boss") { Boss(th.Owner); continue; }
                if (th.Look == "goal" || th.Look == "hoop" || th.Look == "nana" || th.Look == "prey")
                {
                    // Only you see where your job goes.
                    if (th.Root.gameObject.activeSelf != mine) th.Root.gameObject.SetActive(mine);
                    th.Root.position = th.At;
                    Vector3 to = th.At - g.Player.HeadPosition;
                    if (th.Look == "hoop") { to.y = 0; if (to.sqrMagnitude > 9f) th.Spin.rotation = Quaternion.LookRotation(to); }
                    else th.Spin.localRotation = Quaternion.Euler(0, t * 110f, 0);
                    continue;
                }
                if (th.Label != null)
                {
                    Vector3 to = th.At - g.Player.HeadPosition;
                    to.y = 0;
                    bool near = to.sqrMagnitude < 26f * 26f;
                    if (th.Label.gameObject.activeSelf != near) th.Label.gameObject.SetActive(near);
                    if (near && to.sqrMagnitude > 0.1f) th.Label.rotation = Quaternion.LookRotation(to);
                    if (to.sqrMagnitude > 0.1f) th.Spin.rotation = Quaternion.LookRotation(to);
                }
                if (th.Look.StartsWith("loot"))
                {
                    // Small things: only when you're about to see them.
                    bool close = (th.At - g.Player.HeadPosition).sqrMagnitude < 40f * 40f;
                    if (th.Root.gameObject.activeSelf != close) th.Root.gameObject.SetActive(close);
                    th.Root.position = th.At;
                    continue;
                }
                Vector3 at = th.At;
                if (th.Look == "potato" && a != null) at = a.RightHand.position + Vector3.up * 0.1f;
                else if (a != null) at = (mine ? g.Player.HeadPosition : a.Body.position) + Vector3.up * (th.Look == "crown" ? 0.55f : th.Look == "bag" ? 0.42f : 0.1f);
                th.Root.position = at;
                if (th.Look == "crown" || th.Look.StartsWith("gold") || th.Look.StartsWith("gun")) th.Spin.localRotation = Quaternion.Euler(0, t * 90f, 0);
                if (th.Look.StartsWith("gold")) th.Root.localScale = Vector3.one * (a != null ? 0.6f : 1f);
            }
            if (_mode == GameMode.HotPotato && _info.Phase == RoundPhase.Playing && _things.Count > 0)
            {
                // It ticks, faster and faster.
                _fuse -= Time.deltaTime;
                _tick -= Time.deltaTime;
                foreach (var th in _things.Values) if (th.Look == "potato") th.Spin.localScale = Vector3.one * (1f + 0.35f * Mathf.Clamp01(1f - _fuse / 6f) * Mathf.Abs(Mathf.Sin(t * 12f)));
                if (_tick <= 0f) { _tick = Mathf.Clamp(_fuse * 0.07f, 0.09f, 0.9f); foreach (var th in _things.Values) Sfx.Play(Sfx.Click, th.Root.position, 0.8f); }
            }
            if (_mode == GameMode.LastMonkey || _mode == GameMode.Royale) Storm();
            if (_mode == GameMode.Parkour) Gates();
        }

        /// <summary>The circle: a wall of light that closes in.</summary>
        void Storm()
        {
            if (_info.Phase != RoundPhase.Playing) return;
            if (_wall == null)
            {
                var go = new GameObject("Circle");
                go.transform.SetParent(transform, false);
                go.layer = Layers.Actor;
                const int N = 64;
                var v = new Vector3[N * 2 + 2];
                var tri = new int[N * 12];
                for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2f / N; v[i * 2] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v[i * 2 + 1] = v[i * 2] + Vector3.up; }
                for (int i = 0; i < N; i++)
                {
                    int a = i * 2, k = i * 12;
                    int[] q = { a, a + 1, a + 3, a, a + 3, a + 2, a, a + 3, a + 1, a, a + 2, a + 3 };
                    for (int j = 0; j < 12; j++) tri[k + j] = q[j];
                }
                var mesh = new Mesh { vertices = v, triangles = tri };
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = Palette.Tinted("Zone", new Color(0.75f, 0.2f, 1f, 0.24f));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _wall = go.transform;
            }
            _wide = _wide < 0f ? _info.Hazard : Mathf.MoveTowards(_wide, _info.Hazard, Time.deltaTime * Mathf.Max(0.5f, Mathf.Abs(_info.Hazard - _wide) * 2f));
            Vector3 mid = Num.U(_info.Spot) + Vector3.down * 14f;
            _wall.position = (_wall.position - mid).sqrMagnitude > 400f ? mid : Vector3.Lerp(_wall.position, mid, 1f - Mathf.Exp(-4f * Time.deltaTime));
            _wall.localScale = new Vector3(_wide, _mode == GameMode.Royale ? 95f : 60f, _wide);
        }

        /// <summary>Your next gate: a ring of light.</summary>
        void Gates()
        {
            int me = -1;
            foreach (var a in _info.Actors) if (a.Id == Game.Instance.MyId) me = a.Score;
            bool on = me >= 0 && me + 1 < SkyCourseMap.Gates.Count;
            if (_gate == null)
            {
                if (!on) return;
                _gate = new GameObject("Gate").transform;
                _gate.SetParent(transform, false);
                for (int i = 0; i < 20; i++) Bare(PrimitiveType.Cube, _gate, Quaternion.Euler(0, 0, i * 18f) * new Vector3(0, 1.75f, 0), new Vector3(0.58f, 0.13f, 0.13f), "NeonGreen").transform.localRotation = Quaternion.Euler(0, 0, i * 18f);
                Bare(PrimitiveType.Cylinder, _gate, Vector3.up * 12f, new Vector3(0.25f, 10f, 0.25f), "Zone");
            }
            if (_gate.gameObject.activeSelf != on) _gate.gameObject.SetActive(on);
            if (!on) return;
            int s = SkyCourseMap.Gates[me + 1];
            Vector3 p = SkyCourseMap.Steps[s], way = p - SkyCourseMap.Steps[Mathf.Max(0, s - 1)];
            way.y = 0;
            _gate.position = p + Vector3.up * 1.55f;
            _gate.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, Time.time * 40f);
        }

        /// <summary>The boss is a giant on everybody's screen, with its health above it.</summary>
        void Boss(int id)
        {
            var b = NetThing.Get(id);
            if (_bar == null)
            {
                _bar = new GameObject("Health").transform;
                _bar.SetParent(transform, false);
                Bare(PrimitiveType.Cube, _bar, Vector3.zero, new Vector3(3.1f, 0.3f, 0.05f), "Black");
                _fill = Bare(PrimitiveType.Cube, _bar, new Vector3(0, 0, -0.04f), new Vector3(3f, 0.2f, 0.05f), "MonsterEye").transform;
            }
            _bar.gameObject.SetActive(b != null);
            if (b == null) return;
            if (b.GetComponent<Giant>() == null) b.gameObject.AddComponent<Giant>();
            _bar.position = b.transform.position + Vector3.up * (1.6f + MonsterBody.Of(b.Beast).Size * 2f * Giant.Size);
            _bar.rotation = Quaternion.LookRotation(_bar.position - Game.Instance.Player.HeadPosition);
            float k = Mathf.Clamp01(_info.Hazard);
            _fill.localScale = new Vector3(3f * k, 0.2f, 0.05f);
            _fill.localPosition = new Vector3(-1.5f * (1f - k), 0, -0.04f);
        }
    }
}
