using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Things you hold up in a crowd: flares with coloured smoke, and big flags. They hang on the model in your hand (ToolBelt.BuildTool), so everybody sees them.</summary>
    public static class Ultras
    {
        public static readonly Color Blue = new Color(0.10f, 0.32f, 1f), Green = new Color(0.08f, 0.72f, 0.24f), Red = new Color(1f, 0.12f, 0.08f), Yellow = new Color(1f, 0.80f, 0.10f);

        public static Color Colour(WeaponId w) => w == WeaponId.PyroGreen || w == WeaponId.FlagGreen ? Green : w == WeaponId.PyroRed ? Red : w == WeaponId.PyroYellow ? Yellow : Blue;

        public static void Dress(GameObject model, WeaponId w)
        {
            if (w == WeaponId.FlagBlue || w == WeaponId.FlagGreen) model.AddComponent<Cloth2>().Hang(w == WeaponId.FlagBlue ? "FlagBlue" : "FlagGreen");
            else model.AddComponent<Pyro>().Burn(Colour(w));
        }
    }

    /// <summary>A flare: a white-hot tip and a thick tail of smoke in its colour, that stays behind when you run.</summary>
    public class Pyro : MonoBehaviour
    {
        /// <summary>For the automatic playtest.</summary>
        public static int Burning;
        public const float Tip = 0.215f;
        static readonly Dictionary<Color, Material> Paints = new Dictionary<Color, Material>();
        static Material _soft;
        ParticleSystem _smoke, _sparks;
        Transform _hot;
        AudioSource _hiss;

        /// <summary>A soft round spot, for smoke and light.</summary>
        static Material Soft
        {
            get
            {
                if (_soft != null) return _soft;
                const int N = 64;
                var pic = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Soft", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                        float lumps = 0.72f + 0.28f * Mathf.PerlinNoise(x * 0.11f + 3f, y * 0.11f + 8f);
                        float a = Mathf.Clamp01(1f - d);
                        px[y * N + x] = new Color32(255, 255, 255, (byte)(255f * a * a * (3f - 2f * a) * lumps));
                    }
                pic.SetPixels32(px);
                pic.Apply(true, true);
                return _soft = new Material(Make.TextMaterial) { name = "Soft", mainTexture = pic };
            }
        }

        public void Burn(Color c)
        {
            Material paint;
            if (!Paints.TryGetValue(c, out paint)) Paints[c] = paint = Palette.Tinted("Red", c);
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r.name.Contains("Band")) r.sharedMaterial = paint;
            _hot = Make.Shape(PrimitiveType.Sphere, transform, "Hot", new Vector3(0, Tip, 0), Vector3.one * 0.035f, "Light").transform;
            _smoke = System("Smoke", 70, 11f, new Vector2(2.6f, 4.2f), new Vector2(0.5f, 1.1f), new Vector2(0.16f, 0.3f), -0.035f);
            Color a = Color.Lerp(c, Color.white, 0.12f), b = c * 0.62f;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, 0.55f), 0f), new GradientColorKey(a, 0.12f), new GradientColorKey(b, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.62f, 0.06f), new GradientAlphaKey(0.34f, 0.5f), new GradientAlphaKey(0f, 1f) });
            var tint = _smoke.colorOverLifetime; tint.enabled = true; tint.color = fade;
            var grow = _smoke.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 5.5f));
            var turn = _smoke.rotationOverLifetime; turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            _sparks = System("Sparks", 24, 26f, new Vector2(0.15f, 0.4f), new Vector2(1.2f, 2.6f), new Vector2(0.012f, 0.028f), 0.5f);
            var hot = _sparks.main; hot.startColor = Color.Lerp(c, Color.white, 0.7f);
            var glow = System("Glow", 3, 9f, new Vector2(0.12f, 0.2f), Vector2.zero, new Vector2(0.5f, 0.8f), 0f);
            var g = glow.main; g.simulationSpace = ParticleSystemSimulationSpace.Local; Color lit = Color.Lerp(c, Color.white, 0.25f); lit.a = 0.42f; g.startColor = lit;
            _smoke.Play(); _sparks.Play(); glow.Play();
        }

        ParticleSystem System(string name, int most, float rate, Vector2 life, Vector2 speed, Vector2 size, float falls)
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0, Tip, 0);
            go.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false; m.loop = true; m.maxParticles = most;
            m.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            m.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = falls;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.scalingMode = ParticleSystemScalingMode.Shape;
            var e = ps.emission; e.rateOverTime = rate;
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 14f; s.radius = 0.008f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Soft; r.renderMode = ParticleSystemRenderMode.Billboard; r.maxParticleSize = 3f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return ps;
        }

        void OnEnable() { Burning++; }
        void OnDisable() { Burning--; }

        void Start()
        {
            _hiss = Sfx.Looped(gameObject, Sfx.CrowdHum, 0.05f, false);
            Sfx.Play(Sfx.Torch, transform.position, 0.7f);
        }

        float _look;
        void Update()
        {
            if (_hot != null) _hot.localScale = Vector3.one * Random.Range(0.026f, 0.042f);
            _look -= Time.deltaTime;
            if (_look > 0f || _smoke == null) return;
            _look = 0.5f;
            // Smoke is the most expensive thing to draw there is: less of it when it's far away or when the headset is having a hard time.
            var g = Game.Instance;
            float d = g != null && g.Player != null ? (g.Player.HeadPosition - transform.position).magnitude : 0f;
            var e = _smoke.emission; e.rateOverTime = (d > 25f ? 4f : 11f) * (Pace.Level >= 2 ? 0.45f : Pace.Level == 1 ? 0.7f : 1f) * (Burning > 8 ? 0.6f : 1f);
            var s = _sparks.emission; s.enabled = d < 12f;
        }
    }

    /// <summary>A flag that is really cloth: a net of points, the edge at the pole held on to and everything else free. It hangs, ripples in the wind and whips round when you wave it.</summary>
    public class Cloth2 : MonoBehaviour
    {
        const int W = 13, H = 8;
        public const float Wide = 1.3f, High = 0.78f, Top = 1.24f;
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        readonly Vector3[] _at = new Vector3[W * H], _was = new Vector3[W * H], _out = new Vector3[W * H];
        readonly Color32[] _shade = new Color32[W * H];
        Mesh _mesh;
        Transform _cloth;
        float _wind, _left;
        bool _set;
        /// <summary>For the automatic playtest: how far its free corner is from where a board would have it.</summary>
        public static float Bent;

        public void Hang(string picture)
        {
            Material mat;
            if (!Mats.TryGetValue(picture, out mat) || mat == null)
                Mats[picture] = mat = new Material(Resources.Load<Shader>("Shaders/Cloth")) { name = picture, mainTexture = Resources.Load<Texture2D>("Textures/" + picture) };
            var go = new GameObject("Cloth") { layer = Layers.Actor };
            _cloth = go.transform;
            _cloth.SetParent(transform, false);
            _mesh = new Mesh { name = "Flag" };
            _mesh.MarkDynamic();
            var uv = new Vector2[W * H];
            var tri = new List<int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    uv[i] = new Vector2(x / (W - 1f), 1f - y / (H - 1f));
                    _shade[i] = new Color32(255, 255, 255, 255);
                    if (x < W - 1 && y < H - 1) { tri.Add(i); tri.Add(i + 1); tri.Add(i + W); tri.Add(i + 1); tri.Add(i + W + 1); tri.Add(i + W); }
                    _out[i] = Flat(x, y);
                }
            _mesh.vertices = _out; _mesh.uv = uv; _mesh.colors32 = _shade; _mesh.triangles = tri.ToArray();
            _mesh.bounds = new Bounds(new Vector3(0, 0.8f, 0), Vector3.one * 4f);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _wind = Random.value * 50f;
        }

        static Vector3 Flat(int x, int y) => new Vector3(x / (W - 1f) * Wide, Top - y / (H - 1f) * High, 0);
        void OnEnable() { _set = false; }
        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        void LateUpdate()
        {
            if (_cloth == null) return;
            var me = transform;
            // Somewhere else all of a sudden (a teleport, or just picked up): start again from there.
            if (!_set || (me.TransformPoint(Flat(0, 0)) - _at[0]).sqrMagnitude > 4f)
            {
                _set = true;
                for (int i = 0; i < _at.Length; i++) _at[i] = _was[i] = me.TransformPoint(Flat(i % W, i / W));
            }
            const float Step = 1f / 60f;
            _left = Mathf.Min(_left + Time.deltaTime, Step * 3f);
            float s = me.lossyScale.x, dx = Wide / (W - 1f) * s, dy = High / (H - 1f) * s, slant = Mathf.Sqrt(dx * dx + dy * dy);
            while (_left >= Step)
            {
                _left -= Step;
                _wind += Step;
                float gust = 4.4f + 2.6f * Mathf.PerlinNoise(_wind * 0.5f, 1f);
                float way = 0.7f + Mathf.Sin(_wind * 0.23f) * 0.5f;
                Vector3 wind = new Vector3(Mathf.Cos(way), 0.06f, Mathf.Sin(way)) * gust, across = new Vector3(-Mathf.Sin(way), 0, Mathf.Cos(way));
                for (int y = 0; y < H; y++)
                {
                    int e = y * W;
                    _was[e] = _at[e];
                    _at[e] = me.TransformPoint(Flat(0, y));
                    for (int x = 1; x < W; x++)
                    {
                        int i = e + x;
                        Vector3 v = (_at[i] - _was[i]) * 0.982f, p = _at[i];
                        // The wind pushes on whatever stands in its way, and rolls along the cloth in waves.
                        Vector3 a = _at[i] - _at[i - 1], b = _at[y > 0 ? i - W : i + W] - _at[i], n = Vector3.Cross(a, b).normalized;
                        Vector3 blow = wind + across * (Mathf.Sin(_wind * 8.5f - x * 0.85f + y * 0.35f) * 2.6f) - v / Step;
                        Vector3 f = n * Vector3.Dot(n, blow) * 3.1f + blow * 0.55f + Vector3.down * 3.8f;
                        _was[i] = p;
                        _at[i] = p + v + f * (Step * Step);
                    }
                }
                for (int k = 0; k < 3; k++)
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            int i = y * W + x;
                            if (x > 0) Hold(i - 1, i, dx, x == 1);
                            if (y > 0) Hold(i - W, i, dy, false);
                            if (x > 0 && y > 0) { Hold(i - W - 1, i, slant, x == 1); if (x > 1) Hold(i - 1, i - W, slant, false); }
                        }
            }
            // Light and shade in the folds: how much each bit is turned away from the one next to it.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x, l = x > 0 ? i - 1 : i, r = x < W - 1 ? i + 1 : i, u = y > 0 ? i - W : i, d = y < H - 1 ? i + W : i;
                    Vector3 n = Vector3.Cross(_at[r] - _at[l], _at[u] - _at[d]).normalized;
                    float lit = 0.80f + 0.20f * Vector3.Dot(n, new Vector3(0.55f, 0.45f, 0.70f)) * (n.y < -0.2f ? -1f : 1f);
                    byte c = (byte)(255f * Mathf.Clamp01(lit));
                    _shade[i] = new Color32(c, c, c, 255);
                    _out[i] = me.InverseTransformPoint(_at[i]);
                }
            _mesh.vertices = _out;
            _mesh.colors32 = _shade;
            Bent = (_out[W * H - 1] - Flat(W - 1, H - 1)).magnitude;
        }

        void Hold(int a, int b, float want, bool pinned)
        {
            // a sits on the pole when it's in the first column: then only b gives way.
            Vector3 d = _at[b] - _at[a];
            float m = d.magnitude;
            if (m < 1e-5f) return;
            d *= (m - want) / m;
            bool pa = a % W == 0, pb = b % W == 0;
            if (pa && pb) return;
            if (pa || pinned) _at[b] -= d;
            else if (pb) _at[a] += d;
            else { _at[a] += d * 0.5f; _at[b] -= d * 0.5f; }
        }
    }
}
