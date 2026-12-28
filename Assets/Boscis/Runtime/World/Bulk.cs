using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Lots of small coloured shapes in one mesh (fir trees, rocks): one draw call however many there are.</summary>
    public sealed class Bulk
    {
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<Color32> _c = new List<Color32>();
        readonly List<int> _t = new List<int>();
        public int Count => _v.Count;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 col, Color32? top = null)
        {
            int k = _v.Count;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            _v.Add(a); _v.Add(b); _v.Add(c);
            for (int i = 0; i < 3; i++) _n.Add(n);
            _c.Add(col); _c.Add(top ?? col); _c.Add(col);
            _t.Add(k); _t.Add(k + 1); _t.Add(k + 2);
        }

        /// <summary>A cone standing at a, open underneath; its tip can have another colour (snow).</summary>
        public void Cone(Vector3 a, float r, float high, int sides, Color32 col, Color32 tip, float turn = 0f, bool under = false)
        {
            Vector3 top = a + Vector3.up * high;
            for (int i = 0; i < sides; i++)
            {
                float p = (i + turn) * Mathf.PI * 2f / sides, q = (i + 1 + turn) * Mathf.PI * 2f / sides;
                if (high < 0f) { float o = p; p = q; q = o; } // upside down
                Vector3 u = a + new Vector3(Mathf.Cos(q) * r, 0, Mathf.Sin(q) * r), w = a + new Vector3(Mathf.Cos(p) * r, 0, Mathf.Sin(p) * r);
                Tri(u, top, w, col, tip);
                if (under) Tri(u, w, a, col); // you stand under it
            }
        }

        static readonly Color32 Pine = new Color32(34, 78, 54, 255), Pine2 = new Color32(28, 64, 48, 255), Snow = new Color32(236, 242, 250, 255), Bark = new Color32(84, 58, 40, 255), Stone = new Color32(112, 116, 126, 255);

        public void Fir(Vector3 at, float s, int seed)
        {
            Color32 g = seed % 2 == 0 ? Pine : Pine2;
            Cone(at + Vector3.down * 0.3f * s, 0.26f * s, 2.4f * s, 4, Bark, Bark);
            Cone(at + Vector3.up * 0.9f * s, 1.55f * s, 2.3f * s, 7, g, Snow, seed * 0.3f, true);
            Cone(at + Vector3.up * 2.2f * s, 1.2f * s, 2.0f * s, 7, g, Snow, seed * 0.7f);
            Cone(at + Vector3.up * 3.5f * s, 0.8f * s, 1.9f * s, 6, g, Snow, seed * 0.5f);
        }

        /// <summary>A rough lump of stone with snow on top.</summary>
        public void Rock(Vector3 at, float s, int seed)
        {
            const int N = 7;
            var rng = new System.Random(seed);
            var low = new Vector3[N]; var mid = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, r = s * (0.85f + (float)rng.NextDouble() * 0.4f), q = s * (0.55f + (float)rng.NextDouble() * 0.25f);
                low[i] = at + new Vector3(Mathf.Cos(a) * r, -0.4f * s, Mathf.Sin(a) * r);
                mid[i] = at + new Vector3(Mathf.Cos(a) * q, s * (0.55f + (float)rng.NextDouble() * 0.25f), Mathf.Sin(a) * q);
            }
            Vector3 top = at + Vector3.up * s * 0.95f;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                Tri(low[i], mid[i], mid[j], Stone); Tri(low[i], mid[j], low[j], Stone);
                Tri(mid[i], top, mid[j], Snow);
            }
        }

        public GameObject Done(Transform parent, string name, string mat = "White")
        {
            var m = new Mesh { name = name, indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(_v); m.SetNormals(_n); m.SetColors(_c); m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            var go = new GameObject(name) { layer = Layers.World };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        /// <summary>A trunk or a rock to bump into (Bulk itself is only for looking at).</summary>
        public static void Hit(Transform parent, Vector3 p, float r, float high)
        {
            var go = new GameObject("Hit") { layer = Layers.World };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p + Vector3.up * high * 0.5f;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = r; c.height = Mathf.Max(high, r * 2.1f);
            GameMap.NoNav(go);
        }
    }
}
