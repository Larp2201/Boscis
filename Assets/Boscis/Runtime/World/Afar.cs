using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// What's far away doesn't need its hundreds of pieces: a map is cut into blocks, and a block that's far enough away is one simple mesh in one
    /// colour per corner instead (<see cref="Stills"/> makes them while it pours the map). What's behind the fog isn't drawn at all.
    /// </summary>
    public sealed class Afar : MonoBehaviour
    {
        /// <summary>A thing with fewer corners. From: which of the real corners this one is most like.</summary>
        public sealed class Rough { public Vector3[] V, N; public int[] From, T; public bool Bent; }
        /// <summary>A texture, small enough to look things up in.</summary>
        public sealed class Picture { public Color[] C; public Color Mean; public float Gain; public bool Own; public Vector2 Times; }

        public sealed class Block
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Color32> C = new List<Color32>();
            public readonly List<Vector4> L = new List<Vector4>();
            public readonly List<int> T = new List<int>();
            public readonly List<Renderer> Close = new List<Renderer>();
            /// <summary>Somebody knocked holes in it: only the real one knows about those.</summary>
            public bool Broken;
            public Bounds Box;
            public Renderer Simple;
            public int Now = -1;   // 0 = the real thing, 1 = the simple one, 2 = nothing

            public void Has(Renderer r, bool simple)
            {
                if (Close.Count == 0) Box = r.bounds; else Box.Encapsulate(r.bounds);
                Close.Add(r);
            }

            public void Show(int how)
            {
                if (Broken && how == 1 || Simple == null && how == 1) how = 0;
                if (how == Now) return;
                Now = how;
                foreach (var r in Close) if (r != null) r.forceRenderingOff = how != 0;
                if (Simple != null) Simple.forceRenderingOff = how != 1;
            }
        }

        readonly Dictionary<Vector2Int, Block> _at = new Dictionary<Vector2Int, Block>();
        readonly List<Block> _all = new List<Block>();
        bool _wide;
        int _next;
        public int Triangles { get; private set; }
        public int Blocks => _all.Count;
        /// <summary>For the automatic playtest: how many blocks are real, simple and gone.</summary>
        public static readonly int[] Seen = new int[3];

        /// <summary>From where else somebody's looking right now (a drone, a film, a scope), and how much further than usual.</summary>
        static Vector3 _also;
        static float _alsoUntil, _zoom = 1f, _zoomUntil;
        public static void Also(Vector3 eye) { _also = eye; _alsoUntil = Time.time + 0.5f; }
        public static void Zoom(float times) { _zoom = times; _zoomUntil = Time.time + 0.5f; }

        public static Afar Begin(Transform on, bool wide)
        {
            var a = new GameObject("Afar").AddComponent<Afar>();
            a.transform.SetParent(on, false);
            a._wide = wide;
            return a;
        }

        public Block At(Vector3 p)
        {
            float size = _wide ? 48f : 16f;
            var key = new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size));
            Block b;
            if (!_at.TryGetValue(key, out b)) { _at[key] = b = new Block(); _all.Add(b); }
            return b;
        }

        static Material _paint;
        public void Finish()
        {
            if (_paint == null) { _paint = new Material(Palette.Still(Palette.Mat("White"))) { name = "Afar" }; _paint.SetColor("_BaseColor", Color.white); _paint.SetFloat("_Smoothness", 0.1f); }
            foreach (var b in _all)
            {
                if (b.T.Count > 0)
                {
                    var go = new GameObject("Afar") { layer = Layers.Still };
                    go.transform.SetParent(transform, false);
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var m = new Mesh { name = "Afar", indexFormat = b.V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                    m.SetVertices(b.V);
                    m.SetNormals(b.N);
                    m.SetColors(b.C);
                    m.SetUVs(1, b.L);
                    m.SetTriangles(b.T, 0);
                    m.RecalculateBounds();
                    m.UploadMeshData(true);
                    Triangles += b.T.Count / 3;
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = _paint;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    r.forceRenderingOff = true;
                    b.Simple = r;
                    go.AddComponent<OwnMesh>();
                }
                b.V.Clear(); b.N.Clear(); b.C.Clear(); b.L.Clear(); b.T.Clear();
                b.V.TrimExcess(); b.N.TrimExcess(); b.C.TrimExcess(); b.L.TrimExcess(); b.T.TrimExcess();
            }
            _at.Clear();
        }

        /// <summary>From how far on the simple one will do.</summary>
        float Reach { get { int k = Pace.Level; return _wide ? k == 0 ? 120f : k == 1 ? 72f : k == 2 ? 52f : 38f : k == 0 ? 400f : k == 1 ? 46f : k == 2 ? 32f : 24f; } }

        void LateUpdate()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || g.Player.Camera == null || _all.Count == 0) return;
            Vector3 eye = g.Player.Camera.transform.position;
            float reach = Reach * (Time.time < _zoomUntil ? _zoom : 1f), end = g.Player.Camera.farClipPlane;
            if (RenderSettings.fog) end = Mathf.Min(end, RenderSettings.fogEndDistance);
            bool also = Time.time < _alsoUntil;
            // All of them after a jump or at the start, otherwise a few at a time.
            bool jump = (eye - _was).sqrMagnitude > 9f;
            _was = eye;
            int n = jump ? _all.Count : Mathf.Min(_all.Count, 1 + _all.Count / 8);
            for (int i = 0; i < n; i++)
            {
                _next = (_next + 1) % _all.Count;
                var b = _all[_next];
                float d = b.Box.SqrDistance(eye);
                if (also) d = Mathf.Min(d, b.Box.SqrDistance(_also));
                d = Mathf.Sqrt(d);
                b.Show(d > end + 2f ? 2 : d > (b.Now == 1 ? reach - 4f : reach) ? 1 : 0);
            }
            if (Time.frameCount % 30 != 0) return;
            Seen[0] = Seen[1] = Seen[2] = 0;
            foreach (var b in _all) if (b.Now >= 0) Seen[b.Now]++;
        }
        Vector3 _was = Vector3.one * 1e5f;

        // ---------------------------------------------------------------- fewer corners

        /// <summary>Corners that are close together become one. Thin things keep both their sides.</summary>
        public static Rough Simplify(Vector3[] v, int[] t, Vector3 scale)
        {
            var low = new Rough();
            if (t.Length <= 180 || v.Length == 0)
            {
                low.V = v;
                low.T = t;
                low.From = new int[v.Length];
                for (int i = 0; i < v.Length; i++) low.From[i] = i;
                return low;
            }
            Vector3 min = v[0], max = v[0];
            foreach (var p in v) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            Vector3 size = Vector3.Scale(max - min, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            float most = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), want = Mathf.Clamp(most / 7f, 0.12f, 1.1f);
            var step = Vector3.one;
            for (int a = 0; a < 3; a++) step[a] = Mathf.Max(1e-4f, Mathf.Min(want, size[a] * 0.45f) / Mathf.Max(1e-4f, Mathf.Abs(scale[a])));
            var where = new Dictionary<long, int>();
            var to = new int[v.Length];
            var sum = new List<Vector3>();
            var from = new List<int>();
            var many = new List<int>();
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = v[i] - min;
                long key = (long)(p.x / step.x + 0.5f) << 42 | (long)(p.y / step.y + 0.5f) << 21 | (long)(p.z / step.z + 0.5f);
                int k;
                if (!where.TryGetValue(key, out k)) { where[key] = k = sum.Count; sum.Add(Vector3.zero); from.Add(i); many.Add(0); }
                sum[k] += v[i];
                many[k]++;
                to[i] = k;
            }
            low.V = new Vector3[sum.Count];
            for (int i = 0; i < low.V.Length; i++) low.V[i] = sum[i] / many[i];
            low.N = new Vector3[low.V.Length];
            low.From = from.ToArray();
            low.Bent = true;
            var tris = new List<int>();
            var had = new HashSet<long>();
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = to[t[i]], b = to[t[i + 1]], c = to[t[i + 2]];
                if (a == b || b == c || a == c) continue;
                // The smallest first: the same triangle twice is one too many.
                while (a > b || a > c) { int o = a; a = b; b = c; c = o; }
                if (!had.Add((long)a << 42 | (long)b << 21 | (long)c)) continue;
                Vector3 n = Vector3.Cross(low.V[b] - low.V[a], low.V[c] - low.V[a]);
                low.N[a] += n; low.N[b] += n; low.N[c] += n;
                tris.Add(a); tris.Add(b); tris.Add(c);
            }
            for (int i = 0; i < low.N.Length; i++) low.N[i] = low.N[i].sqrMagnitude > 1e-12f ? low.N[i].normalized : Vector3.up;
            low.T = tris.ToArray();
            return low;
        }

        // ---------------------------------------------------------------- what colour things are

        static readonly Dictionary<Texture, Picture> Pictures = new Dictionary<Texture, Picture>();

        /// <summary>What a material looks like from afar. paint.a = 0: don't draw it there.</summary>
        public static void Look(Material m, out Color paint, out Picture picture, out float shines)
        {
            paint = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").linear : Color.white;
            bool clear = m.HasProperty("_SrcBlend") && m.GetFloat("_SrcBlend") > 1.5f || m.renderQueue >= 3000;
            if (!clear) paint.a = 1f;
            if (m.HasProperty("_Water") && m.GetFloat("_Water") > 0f) paint.a = 0f;
            shines = !m.HasProperty("_Smoothness") || !m.HasProperty("_Rim") ? 1.1f : m.HasProperty("_Emission") ? m.GetFloat("_Emission") : 0f;
            picture = null;
            var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") as Texture2D : null;
            if (tex == null || !m.HasProperty("_Gain")) return;
            if (!Pictures.TryGetValue(tex, out picture)) Pictures[tex] = picture = Small(tex);
            picture.Gain = m.GetFloat("_Gain");
            picture.Own = tex.name.StartsWith("Kit");
            picture.Times = m.GetTextureScale("_BaseMap");
        }

        const int Side = 64;
        static Picture Small(Texture2D tex)
        {
            var p = new Picture { Mean = new Color(0.21f, 0.21f, 0.21f, 1f), Gain = 1f };
            var rt = RenderTexture.GetTemporary(Side, Side, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var small = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
            small.ReadPixels(new Rect(0, 0, Side, Side), 0, 0);
            small.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            var c = small.GetPixels32();
            Destroy(small);
            p.C = new Color[c.Length];
            Color sum = Color.clear;
            for (int i = 0; i < c.Length; i++) { p.C[i] = ((Color)c[i]).linear; sum += p.C[i]; }
            if (sum.maxColorComponent > 0.01f) p.Mean = sum / c.Length;
            return p;
        }

        public static Color32 Shade(Color paint, Picture pic, Color32 painted, Vector2 uv)
        {
            Color c = paint * ((Color)painted).linear;
            if (pic != null)
            {
                Color t = pic.Mean;
                if (pic.Own && pic.C != null)
                {
                    int x = (int)(Mathf.Repeat(uv.x * pic.Times.x, 1f) * Side) % Side, y = (int)(Mathf.Repeat(uv.y * pic.Times.y, 1f) * Side) % Side;
                    t = pic.C[y * Side + x];
                }
                c = new Color(c.r * t.r * pic.Gain, c.g * t.g * pic.Gain, c.b * t.b * pic.Gain);
            }
            c = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b)).gamma;
            c.a = 1f;
            return c;
        }
    }

    /// <summary>Something with many parts that everybody can move about (a car): from far away it's one mesh, and even further away it's gone.</summary>
    public sealed class Faraway : MonoBehaviour
    {
        static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();
        static Material _paint;
        readonly List<Renderer> _parts = new List<Renderer>();
        Renderer _one;
        float _reach;
        int _now = -1;

        public static void On(GameObject go, string name, float reach)
        {
            var f = go.AddComponent<Faraway>();
            f._reach = reach;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) if (r.GetComponent<TextMesh>() == null) f._parts.Add(r);
            if (f._parts.Count < 4) { Destroy(f); return; }
            Mesh m;
            if (!Made.TryGetValue(name, out m) || m == null) Made[name] = m = Melt(go.transform, f._parts);
            if (_paint == null) { _paint = new Material(Palette.Mat("White")) { name = "Faraway" }; _paint.SetColor("_BaseColor", Color.white); _paint.SetFloat("_Smoothness", 0.35f); }
            var one = new GameObject("Faraway") { layer = Layers.Actor };
            one.transform.SetParent(go.transform, false);
            one.AddComponent<MeshFilter>().sharedMesh = m;
            f._one = one.AddComponent<MeshRenderer>();
            f._one.sharedMaterial = _paint;
            f._one.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f._one.forceRenderingOff = true;
        }

        static Mesh Melt(Transform root, List<Renderer> parts)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
            foreach (var r in parts)
            {
                var f = r.GetComponent<MeshFilter>();
                var mesh = f != null ? f.sharedMesh : null;
                if (mesh == null || !mesh.isReadable || r.sharedMaterial == null || !r.enabled) continue;
                Color paint; Afar.Picture pic; float shines;
                Afar.Look(r.sharedMaterial, out paint, out pic, out shines);
                if (paint.a < 0.25f) continue;
                Vector3[] mv = mesh.vertices, mn = mesh.normals;
                var mc = mesh.colors32; var mu = mesh.uv;
                var low = Afar.Simplify(mv, mesh.triangles, r.transform.lossyScale);
                var to = root.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var turn = to.inverse.transpose;
                bool flip = to.determinant < 0f;
                int k = v.Count;
                for (int i = 0; i < low.V.Length; i++)
                {
                    int o = low.From[i];
                    v.Add(to.MultiplyPoint3x4(low.V[i]));
                    n.Add(turn.MultiplyVector(low.Bent ? low.N[i] : o < mn.Length ? mn[o] : Vector3.up).normalized);
                    c.Add(Afar.Shade(paint, pic, o < mc.Length ? mc[o] : new Color32(255, 255, 255, 255), o < mu.Length ? mu[o] : Vector2.zero));
                }
                for (int i = 0; i < low.T.Length; i += 3) { t.Add(k + low.T[i]); t.Add(k + low.T[flip ? i + 2 : i + 1]); t.Add(k + low.T[flip ? i + 1 : i + 2]); }
            }
            var m = new Mesh { name = "Faraway", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        void LateUpdate()
        {
            if ((Time.frameCount + GetInstanceID()) % 8 != 0) return;
            var g = Game.Instance;
            if (g == null || g.Player == null) return;
            float d = (g.Player.HeadPosition - transform.position).magnitude, reach = _reach * (Pace.Level == 0 ? 2f : Pace.Level == 1 ? 1.2f : 0.9f);
            int how = g.Player.Watching ? 0 : d > reach * 7f ? 2 : d > (_now == 1 ? reach - 1.5f : reach) ? 1 : 0;
            if (how == _now) return;
            _now = how;
            foreach (var r in _parts) if (r != null) r.forceRenderingOff = how != 0;
            _one.forceRenderingOff = how != 1;
        }
    }
}
