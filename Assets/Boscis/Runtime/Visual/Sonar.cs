using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// How the Stalker sees. While it follows you: snow in its eyes. When it hunts: nothing. Every noise is a hollow ring that grows, like a drop on water, and where the ring
    /// goes through something its edges light up for a moment. Its own steps do that too, and so does everybody who taps on something, even behind a door.
    /// </summary>
    public sealed class Sonar : MonoBehaviour
    {
        public const int Off = 0, Snow = 1, Dusk = 2, Hunt = 3;
        /// <summary>For the automatic playtest: rings so far, and how many edges there are to light up.</summary>
        public static int Rings, Edges;
        public static int State { get; private set; }
        static Sonar _now;

        const int Most = 8;
        struct Ring { public Vector3 At; public float Age, Far, Bright, Stay; public bool Other; }
        readonly Ring[] _rings = new Ring[Most];
        readonly Vector4[] _at = new Vector4[Most], _how = new Vector4[Most];
        readonly Transform[] _hoop = new Transform[Most];
        readonly Material[] _hoopMat = new Material[Most];
        readonly List<MeshRenderer> _lines = new List<MeshRenderer>();
        Material _eyes, _pen;
        GameMap _map;
        float _amount, _dark, _on, _breath, _length = 4f;
        static readonly int AtId = Shader.PropertyToID("_SonarAt"), HowId = Shader.PropertyToID("_SonarHow"), OnId = Shader.PropertyToID("_SonarOn"),
            AmountId = Shader.PropertyToID("_Amount"), DarkId = Shader.PropertyToID("_Dark"), SeedId = Shader.PropertyToID("_Seed");
        const float Speed = 7.5f;

        /// <summary>The host says how your eyes are now.</summary>
        public static void Phase(int state, float seconds)
        {
            State = state;
            var g = Game.Instance;
            if (state == Off) { if (_now != null) { Destroy(_now.gameObject); _now = null; } return; }
            if (_now == null)
            {
                _now = new GameObject("Sonar").AddComponent<Sonar>();
                _now.transform.SetParent(g.Player.Camera.transform, false);
                _now.Build(g.Map);
            }
            if (seconds > 0f) _now._length = seconds;
        }

        /// <summary>Somebody made a noise there. loud: 1 = a step or a tap, 2 = a bang.</summary>
        public static void Noise(Vector3 at, float loud, bool other)
        {
            if (_now == null || State != Hunt && State != Dusk) return;
            var g = Game.Instance;
            _now.Start_(g.Map.Nearest(g.Player.HeadPosition, at), loud, other);
        }

        void Start_(Vector3 at, float loud, bool other)
        {
            int k = 0;
            float worst = float.MinValue;
            for (int i = 0; i < Most; i++)
            {
                float old = _rings[i].Bright <= 0f ? 99f : _rings[i].Age - (_rings[i].Other ? 1f : 0f);
                if (old > worst) { worst = old; k = i; }
            }
            _rings[k] = new Ring { At = at, Far = Mathf.Lerp(6f, 13f, Mathf.InverseLerp(0.6f, 2.2f, loud)), Bright = Mathf.Clamp(0.55f + loud * 0.35f, 0.6f, 1.2f), Stay = other ? 5f : 6.5f, Other = other };
            Rings++;
        }

        void Build(GameMap map)
        {
            _map = map;
            var shader = Resources.Load<Shader>("Shaders/Snow");
            if (shader != null && shader.isSupported)
            {
                _eyes = new Material(shader) { name = "Snow" };
                var go = new GameObject("Eyes") { layer = Layers.HudOnly };
                go.transform.SetParent(transform, false);
                var m = new Mesh { name = "Eyes", vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                Plain(go.AddComponent<MeshRenderer>(), _eyes);
            }
            var pen = Resources.Load<Shader>("Shaders/Lines");
            if (pen != null && pen.isSupported) { _pen = new Material(pen) { name = "Lines" }; StartCoroutine(Trace()); }
            // The hollow O itself, seen through everything: that's how you know where they are.
            for (int i = 0; i < Most; i++)
            {
                var go = new GameObject("Ripple") { layer = Layers.HudOnly };
                go.transform.SetParent(map.Dynamic, false);
                go.AddComponent<MeshFilter>().sharedMesh = Hoop();
                _hoopMat[i] = new Material(Make.TextMaterial) { name = "Ripple", renderQueue = 3950, mainTexture = Texture2D.whiteTexture };
                _hoopMat[i].SetFloat("_ZTest", 8f);
                Plain(go.AddComponent<MeshRenderer>(), _hoopMat[i]);
                go.SetActive(false);
                _hoop[i] = go.transform;
            }
        }

        static void Plain(MeshRenderer r, Material m)
        {
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Mesh _ring;
        static Mesh Hoop()
        {
            if (_ring != null) return _ring;
            const int n = 48;
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int k = 0; k < 3; k++) { v.Add(d * (0.90f + k * 0.05f)); c.Add(new Color(1, 1, 1, k == 1 ? 1f : 0f)); u.Add(new Vector2(0.5f, 0.5f)); }
                if (i == n) continue;
                int b = i * 3;
                for (int k = 0; k < 2; k++) t.AddRange(new[] { b + k, b + k + 1, b + k + 4, b + k, b + k + 4, b + k + 3 });
            }
            _ring = new Mesh { name = "Ripple" };
            _ring.SetVertices(v); _ring.SetColors(c); _ring.SetUVs(0, u); _ring.SetTriangles(t, 0); _ring.RecalculateBounds();
            return _ring;
        }

        /// <summary>Every edge of the map as a line, a piece at a time so nothing stutters.</summary>
        IEnumerator Trace()
        {
            Edges = 0;
            int work = 0;
            var spots = new Dictionary<Vector3Int, int>();
            var sides = new Dictionary<long, int>(); // an edge -> the first triangle on it, or -1 when it's flat there
            foreach (var trace in Stills.Traced)
            {
                spots.Clear(); sides.Clear();
                var v = trace.V; var t = trace.T;
                var id = new int[v.Count];
                for (int i = 0; i < v.Count; i++)
                {
                    var key = Vector3Int.RoundToInt(v[i] * 100f);
                    int k;
                    if (!spots.TryGetValue(key, out k)) spots[key] = k = i;
                    id[i] = k;
                    if (++work > 4000) { work = 0; yield return null; }
                }
                var ends = new List<long>();
                var facing = new Dictionary<long, Vector3>();
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    Vector3 a = v[t[i]], n = Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a).normalized;
                    for (int e = 0; e < 3; e++)
                    {
                        long p = id[t[i + e]], q = id[t[i + (e + 1) % 3]];
                        if (p == q) continue;
                        long key = p < q ? p << 32 | q : q << 32 | p;
                        Vector3 first;
                        if (!facing.TryGetValue(key, out first)) { facing[key] = n; ends.Add(key); }
                        else if (Mathf.Abs(Vector3.Dot(first, n)) > 0.8f) sides[key] = -1;
                    }
                    if (++work > 2500) { work = 0; yield return null; }
                }
                var pos = new List<Vector3>(); var other = new List<Vector3>(); var side = new List<Vector2>(); var tri = new List<int>();
                foreach (long key in ends)
                {
                    if (sides.ContainsKey(key)) continue;
                    Vector3 a = v[(int)(key >> 32)], b = v[(int)(key & 0xffffffff)];
                    if ((a - b).sqrMagnitude < 0.13f * 0.13f) continue;
                    int s = pos.Count;
                    pos.Add(a); pos.Add(a); pos.Add(b); pos.Add(b);
                    other.Add(b); other.Add(b); other.Add(a); other.Add(a);
                    side.Add(Vector2.right); side.Add(Vector2.left); side.Add(Vector2.left); side.Add(Vector2.right);
                    tri.Add(s); tri.Add(s + 1); tri.Add(s + 2); tri.Add(s + 2); tri.Add(s + 1); tri.Add(s + 3);
                    Edges++;
                    if (++work > 4000) { work = 0; yield return null; }
                }
                if (pos.Count == 0) continue;
                var m = new Mesh { name = "Lines", indexFormat = pos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(pos); m.SetNormals(other); m.SetUVs(0, side); m.SetTriangles(tri, 0); m.RecalculateBounds();
                var go = new GameObject("Lines") { layer = Layers.HudOnly };
                go.transform.SetParent(_map.Dynamic, false);
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<OwnMesh>();
                var r = go.AddComponent<MeshRenderer>();
                Plain(r, _pen);
                r.enabled = _on > 0f;
                _lines.Add(r);
                yield return null;
            }
        }

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Map != _map || g.Playing != GameMode.BeTheMonster) { Phase(Off, 0f); return; }
            float dt = Time.deltaTime;
            bool blind = State == Dusk || State == Hunt;
            // It goes dark slowly while it screams, and the snow comes back as slowly as the hunger does.
            _on = Mathf.MoveTowards(_on, blind ? 1f : 0f, dt / (blind ? _length : 1.5f));
            _amount = Mathf.MoveTowards(_amount, blind ? Mathf.Max(0f, 1f - _on * 1.3f) : 0.8f, dt * 0.8f);
            _dark = blind ? 0f : Mathf.MoveTowards(_dark, 0f, dt);
            if (_eyes != null)
            {
                _eyes.SetFloat(AmountId, _amount);
                _eyes.SetFloat(DarkId, _dark);
                _eyes.SetFloat(SeedId, Mathf.Floor(Time.time * 24f) % 97f);
            }
            // You always hear yourself breathe: never quite nothing.
            if (State == Hunt && (_breath -= dt) <= 0f) { _breath = 2.6f; Start_(g.Player.HeadPosition + Vector3.down * 0.3f, 0.5f, false); }
            var cam = g.Player.Camera.transform.position;
            for (int i = 0; i < Most; i++)
            {
                var r = _rings[i];
                if (r.Bright > 0f)
                {
                    r.Age += dt;
                    float gone = r.Age * Speed / r.Far;
                    // Gone once it's as far as it goes and what it lit up has faded.
                    if (gone > 1f + r.Stay / r.Far) r.Bright = 0f;
                    _rings[i] = r;
                    _at[i] = new Vector4(r.At.x, r.At.y, r.At.z, r.Age * Speed);
                    _how[i] = new Vector4(r.Bright * Mathf.Clamp01(1.25f - gone * 0.75f), r.Stay, r.Other ? 1f : 0f, 0f);
                    bool hoop = r.Other && gone < 0.7f;
                    if (_hoop[i].gameObject.activeSelf != hoop) _hoop[i].gameObject.SetActive(hoop);
                    if (hoop)
                    {
                        Vector3 look = r.At - cam;
                        if (look.sqrMagnitude > 0.01f) _hoop[i].rotation = Quaternion.LookRotation(look);
                        _hoop[i].position = r.At;
                        _hoop[i].localScale = Vector3.one * Mathf.Min(r.Age * Speed * 0.42f, 2.6f);
                        _hoopMat[i].color = new Color(1, 1, 1, _on * Mathf.Clamp01(1f - gone / 0.7f));
                    }
                }
                else { _at[i] = Vector4.zero; _how[i] = new Vector4(0, 1, 0, 0); if (_hoop[i].gameObject.activeSelf) _hoop[i].gameObject.SetActive(false); }
            }
            Shader.SetGlobalVectorArray(AtId, _at);
            Shader.SetGlobalVectorArray(HowId, _how);
            Shader.SetGlobalFloat(OnId, _on);
            foreach (var l in _lines)
            {
                bool near = _on > 0f && l.bounds.SqrDistance(cam) < 17f * 17f;
                if (l.enabled != near) l.enabled = near;
            }
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            foreach (var l in _lines) if (l != null) Destroy(l.gameObject);
            foreach (var h in _hoop) if (h != null) Destroy(h.gameObject);
            foreach (var m in _hoopMat) if (m != null) Destroy(m);
            if (_eyes != null) Destroy(_eyes);
            if (_pen != null) Destroy(_pen);
            if (_now == this) { _now = null; State = Off; }
        }

        // ---------------------------------------------------------------- the ones it listens to

        static float _quiet;
        /// <summary>Your hand landed on something, or you said something: if there's a Stalker about, it can hear that.</summary>
        public static void Made(Vector3 at, float loud)
        {
            var g = Game.Instance;
            if (g == null || g.Playing != GameMode.BeTheMonster || !(g.Map is PipesMap) || Time.time < _quiet || g.Player.Dead) return;
            _quiet = Time.time + 0.28f;
            g.Emit(new NetAct { Kind = ActKind.Fx, A = 57, B = g.MyId, P = Num.N(at), F = loud });
        }
    }
}
