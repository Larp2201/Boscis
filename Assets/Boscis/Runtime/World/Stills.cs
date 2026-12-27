using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Makes a finished map cheap to draw. A map is thousands of boxes and props; drawn one by one that's thousands of jobs per eye.
    /// Here everything that never moves is poured together into a few big meshes per material and per piece of the map, and the light
    /// of the lamps is worked out once and painted into them, instead of for every pixel in every frame.
    /// The boxes stay where they are for walking and climbing; they just aren't drawn themselves any more.
    /// </summary>
    public static class Stills
    {
        const float CellUp = 9f;
        static readonly int LampsId = Shader.PropertyToID("_BoscisLamps");

        /// <summary>A lamp whose light is painted in. Broken ones flicker by themselves (<see cref="MapLights"/>).</summary>
        public struct Lamp { public Vector3 At; public Vector3 Light; public float Range; public bool Broken; }

        sealed class Source { public Vector3[] V, N; public Color32[] C; public Vector2[] U; public int[] T; public Afar.Rough Low; }

        /// <summary>One big mesh in the making.</summary>
        sealed class Pour
        {
            public Material Mat;
            public int Layer;
            public bool Lit, Shadow, Around;
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Color32> C = new List<Color32>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Vector4> L = new List<Vector4>();
            public readonly List<int> T = new List<int>();
            public Mesh Mesh;
            public Material Look;
            public Afar.Block Block;
            public Color Paint;
            public Afar.Picture Picture;
            public float Shines;
        }

        /// <summary>Which stretch of a big mesh was which thing: only kept when buildings can break (<see cref="Wrecks"/>).</summary>
        public sealed class Piece
        {
            readonly Pour _p;
            readonly int _from;
            public readonly int Count;
            public readonly Bounds Box;
            public readonly MeshRenderer Source;
            internal Piece(object pour, int from, int count, Bounds box, MeshRenderer source) { _p = (Pour)pour; _from = from; Count = count; Box = box; Source = source; }
            public Material Look => _p.Look;
            public int Layer => _p.Layer;
            public bool Shadow => _p.Shadow;

            public void Copy(List<Wrecks.Corner> to)
            {
                for (int i = _from; i < _from + Count; i++)
                {
                    int k = _p.T[i];
                    to.Add(new Wrecks.Corner { P = _p.V[k], N = _p.N[k], C = _p.C[k], U = _p.U[k], L = _p.Lit ? _p.L[k] : Vector4.zero });
                }
            }

            /// <summary>Takes it out of the big mesh: its triangles become nothing.</summary>
            public void Blank()
            {
                const UnityEngine.Rendering.MeshUpdateFlags quick = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
                if (_p.Block != null) _p.Block.Broken = true;
                if (_p.Mesh == null || Count == 0) return;
                if (_p.Mesh.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32) _p.Mesh.SetIndexBufferData(new uint[Count], 0, _from, Count, quick);
                else _p.Mesh.SetIndexBufferData(new ushort[Count], 0, _from, Count, quick);
            }
        }

        /// <summary>One poured mesh, kept so its edges can be drawn as lines (Sonar.cs).</summary>
        public sealed class Trace_ { public List<Vector3> V; public List<int> T; }
        public static readonly List<Trace_> Traced = new List<Trace_>();
        /// <summary>On while a map is built that somebody might only hear.</summary>
        public static bool Tracing;

        /// <summary>On before a map is built: remember what's where.</summary>
        public static bool Keep;
        public static readonly List<Piece> Kept = new List<Piece>();

        /// <summary>For the automatic playtest: how many meshes and triangles the map is now.</summary>
        public static int Meshes { get; private set; }
        public static int Triangles { get; private set; }

        /// <summary>How bright the painted lamps are now: the good ones, and the ones with a bad contact.</summary>
        public static void Shine(float good, float broken) => Shader.SetGlobalVector(LampsId, new Vector4(good, broken, 0, 0));

        static List<Lamp> _lamps;
        static readonly List<Lamp> Near = new List<Lamp>();
        static readonly Dictionary<Vector3, bool> Blocked = new Dictionary<Vector3, bool>();
        static readonly Dictionary<int, int> Corners = new Dictionary<int, int>();
        static readonly Dictionary<long, int> Halves = new Dictionary<long, int>();

        /// <param name="more">It comes on top of the map that's there already.</param>
        public static void Merge(Transform geo, List<Lamp> lamps, bool more = false)
        {
            _lamps = lamps;
            Kept.Clear();
            if (!more) Meshes = Triangles = 0;
            float began = Time.realtimeSinceStartup;
            Physics.SyncTransforms();
            // On a big map the pieces are bigger too: there would be thousands.
            var all = geo.GetComponentsInChildren<MeshRenderer>();
            var whole = new Bounds();
            foreach (var r in all) if (r.enabled && r.bounds.size.sqrMagnitude < 90000f) if (whole.size == Vector3.zero) whole = r.bounds; else whole.Encapsulate(r.bounds);
            bool wide = Mathf.Max(whole.size.x, whole.size.z) > 130f;
            float cell = wide ? 24f : 16f;
            int left = 0;
            var far = Afar.Begin(geo.parent, wide);
            var pours = new Dictionary<string, Pour>();
            var sources = new Dictionary<Mesh, Source>();
            foreach (var r in all)
            {
                var f = r.GetComponent<MeshFilter>();
                if (!r.enabled || f == null || f.sharedMesh == null || !f.sharedMesh.isReadable || r.GetComponent<TextMesh>() != null) continue;
                var mat = r.sharedMaterial;
                // The rock of the caves is in big pieces already, with its own light.
                if (mat == null || r.sharedMaterials.Length != 1 || f.sharedMesh.vertexCount > 4000 || mat.HasProperty("_Baked") && mat.GetFloat("_Baked") > 0f) { left++; continue; }
                Source s;
                if (!sources.TryGetValue(f.sharedMesh, out s)) sources[f.sharedMesh] = s = Read(f.sharedMesh);
                Vector3 c = r.bounds.center;
                Vector3 big = r.bounds.size;
                bool small = r.gameObject.layer == Layers.Small || Mathf.Max(big.x, Mathf.Max(big.y, big.z)) < 0.7f, shadow = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && r.bounds.size.sqrMagnitude > 0.16f;
                string key = mat.GetInstanceID() + " " + (small ? 1 : 0) + (shadow ? 1 : 0) + " " + Mathf.FloorToInt(c.x / cell) + " " + Mathf.FloorToInt(c.y / CellUp) + " " + Mathf.FloorToInt(c.z / cell);
                Pour p;
                if (!pours.TryGetValue(key, out p))
                    pours[key] = p = new Pour { Mat = mat, Layer = small ? Layers.StillSmall : Layers.Still, Shadow = shadow, Lit = mat.HasProperty("_Still"), Around = mat.HasProperty("_Tri") && mat.GetFloat("_Tri") > 0f };
                if (p.Block == null) { p.Block = far.At(c); Afar.Look(mat, out p.Paint, out p.Picture, out p.Shines); }
                int from = p.T.Count, corner = p.V.Count;
                Add(p, s, r.transform.localToWorldMatrix, r.bounds);
                if (!small && p.Paint.a > 0.25f && Mathf.Max(big.x, Mathf.Max(big.y, big.z)) > (wide ? 0.95f : 0.8f)) Rough(p, s, r.transform, corner);
                if (Keep) Kept.Add(new Piece(p, from, p.T.Count - from, r.bounds, r));
                r.enabled = false;
            }
            foreach (var p in pours.Values) Finish(p, geo.parent);
            far.Finish();
            Blocked.Clear();
            Near.Clear();
            Halves.Clear();
            Corners.Clear();
            _lamps = null;
            Debug.Log("[Boscis] map in " + Meshes + " pieces, " + Triangles + " triangles (from afar " + far.Triangles + " in " + far.Blocks + "), " + left + " left alone, " + (int)((Time.realtimeSinceStartup - began) * 1000f) + " ms");
        }

        /// <summary>The same thing as you see it from far away: fewer corners, its texture's average colour, the light of the corners it still has.</summary>
        static void Rough(Pour p, Source s, Transform t, int first)
        {
            if (s.Low == null) s.Low = Afar.Simplify(s.V, s.T, t.lossyScale);
            var low = s.Low;
            var to = p.Block;
            var m = t.localToWorldMatrix;
            var turn = m.inverse.transpose;
            bool flip = m.determinant < 0f;
            Vector4 mean = Vector4.zero;
            if (p.Lit) { for (int i = first; i < p.V.Count; i++) mean += p.L[i]; mean /= Mathf.Max(1, p.V.Count - first); }
            int k = to.V.Count;
            for (int i = 0; i < low.V.Length; i++)
            {
                int o = low.From[i];
                to.V.Add(m.MultiplyPoint3x4(low.V[i]));
                to.N.Add(turn.MultiplyVector(low.Bent ? low.N[i] : s.N[o]).normalized);
                to.C.Add(Afar.Shade(p.Paint, p.Picture, s.C[o], s.U[o]));
                Vector4 l = mean;
                int at;
                if (p.Lit) for (int side = 0; side < 4; side++) if (Corners.TryGetValue(o * 4 + side, out at)) { l = (l + p.L[at]) * 0.5f; break; }
                to.L.Add(l + new Vector4(p.Shines, p.Shines, p.Shines, 0f));
            }
            for (int i = 0; i < low.T.Length; i += 3) { to.T.Add(k + low.T[i]); to.T.Add(k + low.T[flip ? i + 2 : i + 1]); to.T.Add(k + low.T[flip ? i + 1 : i + 2]); }
        }

        static Source Read(Mesh m)
        {
            var s = new Source { V = m.vertices, N = m.normals, C = m.colors32, U = m.uv, T = m.triangles };
            if (s.C.Length != s.V.Length) { s.C = new Color32[s.V.Length]; for (int i = 0; i < s.C.Length; i++) s.C[i] = new Color32(255, 255, 255, 255); }
            if (s.U.Length != s.V.Length) s.U = new Vector2[s.V.Length];
            if (s.N.Length != s.V.Length) { m.RecalculateNormals(); s.N = m.normals; }
            return s;
        }

        static void Add(Pour p, Source s, Matrix4x4 m, Bounds bounds)
        {
            int first = p.V.Count;
            var turn = m.inverse.transpose;
            bool flip = m.determinant < 0f;
            Near.Clear();
            if (p.Lit) foreach (var l in _lamps) if (bounds.SqrDistance(l.At) < l.Range * l.Range) Near.Add(l);
            Halves.Clear();
            Corners.Clear();
            for (int i = 0; i < s.T.Length; i += 3)
            {
                int side = 3;
                if (p.Around)
                {
                    // No uv of its own: the picture goes on from the side this triangle faces most.
                    Vector3 n = m.MultiplyPoint3x4(s.V[s.T[i]]);
                    n = Vector3.Cross(m.MultiplyPoint3x4(s.V[s.T[i + 1]]) - n, m.MultiplyPoint3x4(s.V[s.T[i + 2]]) - n);
                    float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
                    side = x > y && x > z ? 0 : y > z ? 1 : 2;
                }
                int a = Corner(p, s, m, turn, s.T[i], side), b = Corner(p, s, m, turn, s.T[flip ? i + 2 : i + 1], side), c = Corner(p, s, m, turn, s.T[flip ? i + 1 : i + 2], side);
                if (Near.Count == 0) { p.T.Add(a); p.T.Add(b); p.T.Add(c); }
                else Split(p, a, b, c, 0);
            }
            if (p.Lit) for (int i = first; i < p.V.Count; i++) p.L.Add(Near.Count == 0 ? Vector4.zero : LampLight(p.V[i], p.N[i]));
        }

        static int Corner(Pour p, Source s, Matrix4x4 m, Matrix4x4 turn, int i, int side)
        {
            int at;
            if (Corners.TryGetValue(i * 4 + side, out at)) return at;
            at = p.V.Count;
            Vector3 v = m.MultiplyPoint3x4(s.V[i]);
            p.V.Add(v);
            p.N.Add(turn.MultiplyVector(s.N[i]).normalized);
            p.C.Add(s.C[i]);
            p.U.Add(side == 0 ? new Vector2(v.z, v.y) : side == 1 ? new Vector2(v.x, v.z) : side == 2 ? new Vector2(v.x, v.y) : s.U[i]);
            return Corners[i * 4 + side] = at;
        }

        /// <summary>Lamplight is painted into the corners, so big faces near a lamp need more of them. Every edge decides for itself, so neighbours always fit.</summary>
        static void Split(Pour p, int a, int b, int c, int depth)
        {
            float ab = Long(p, a, b), bc = Long(p, b, c), ca = Long(p, c, a), most = Mathf.Max(ab, Mathf.Max(bc, ca));
            if (most <= 0f || depth > 20) { p.T.Add(a); p.T.Add(b); p.T.Add(c); return; }
            int d = depth + 1;
            if (most == ab) { int m = Half(p, a, b); Split(p, a, m, c, d); Split(p, m, b, c, d); }
            else if (most == bc) { int m = Half(p, b, c); Split(p, a, b, m, d); Split(p, a, m, c, d); }
            else { int m = Half(p, c, a); Split(p, a, b, m, d); Split(p, m, b, c, d); }
        }

        /// <summary>How long this edge is, or 0 when it can stay whole.</summary>
        static float Long(Pour p, int a, int b)
        {
            float size = (p.V[a] - p.V[b]).magnitude;
            if (size < 1.7f) return 0f;
            Vector3 mid = (p.V[a] + p.V[b]) * 0.5f, n = p.N[a] + p.N[b];
            for (int i = 0; i < Near.Count; i++)
            {
                var l = Near[i];
                Vector3 d = l.At - mid;
                float far = l.Range * 0.8f + size * 0.6f;
                // Behind it, or too far away to matter: leave it whole. Close by it needs to be finer than further off.
                if (Vector3.Dot(d, n) < -0.4f || d.sqrMagnitude > far * far) continue;
                if (size > 3.4f || d.sqrMagnitude < 25f) return size;
            }
            return 0f;
        }

        static int Half(Pour p, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            int m;
            if (Halves.TryGetValue(key, out m)) return m;
            m = p.V.Count;
            p.V.Add((p.V[a] + p.V[b]) * 0.5f);
            p.N.Add((p.N[a] + p.N[b]).normalized);
            p.C.Add(Color32.Lerp(p.C[a], p.C[b], 0.5f));
            p.U.Add((p.U[a] + p.U[b]) * 0.5f);
            Halves[key] = m;
            return m;
        }

        /// <summary>The same sum the shader does for a real lamp, plus walls: light doesn't come through those.</summary>
        static Vector4 LampLight(Vector3 at, Vector3 n)
        {
            Vector4 sum = Vector4.zero;
            for (int i = 0; i < Near.Count; i++)
            {
                var l = Near[i];
                Vector3 d = l.At - at;
                float d2 = d.sqrMagnitude, f = d2 / (l.Range * l.Range);
                if (f >= 1f) continue;
                float wrap = Mathf.Clamp01(Vector3.Dot(n, d.normalized) * 0.72f + 0.28f);
                float k = wrap * wrap * 1.25f * (1f - f * f) * (1f - f * f) / (d2 + 0.5f); // a bit softer up close: there are only so many corners
                if (k < 0.002f || Behind(at + n * 0.06f, l.At)) continue;
                if (l.Broken) sum.w += k * (l.Light.x + l.Light.y + l.Light.z) / 3f;
                else sum += new Vector4(l.Light.x, l.Light.y, l.Light.z, 0) * k;
            }
            return sum;
        }

        static bool Behind(Vector3 from, Vector3 lamp)
        {
            // Neighbouring boxes share corners: asking once is enough.
            Vector3 key = new Vector3(Mathf.Round(from.x * 12f) + lamp.x * 7f, Mathf.Round(from.y * 12f) + lamp.y * 7f, Mathf.Round(from.z * 12f) + lamp.z * 7f);
            bool hit;
            if (Blocked.TryGetValue(key, out hit)) return hit;
            return Blocked[key] = Physics.Linecast(from, Vector3.MoveTowards(lamp, from, 0.25f), Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        static void Finish(Pour p, Transform parent)
        {
            var go = new GameObject("Still " + p.Mat.name) { layer = p.Layer };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var m = new Mesh { name = go.name, indexFormat = p.V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(p.V);
            m.SetNormals(p.N);
            m.SetColors(p.C);
            m.SetUVs(0, p.U);
            if (p.Lit) m.SetUVs(1, p.L);
            m.SetTriangles(p.T, 0);
            m.RecalculateBounds();
            if (Tracing) Traced.Add(new Trace_ { V = p.V, T = p.T });
            m.UploadMeshData(!Keep);
            p.Mesh = m;
            p.Look = p.Lit ? Palette.Still(p.Mat) : p.Mat;
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = p.Look;
            if (p.Block != null) p.Block.Has(r, p.Paint.a > 0.25f);
            r.shadowCastingMode = p.Shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            go.AddComponent<OwnMesh>();
            Meshes++;
            Triangles += p.T.Count / 3;
        }
    }
}
