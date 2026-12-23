using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Cuts a mesh straight through along a plane. Results are kept, so making the same cut again costs nothing.</summary>
    public static class Slicer
    {
        static readonly Dictionary<string, Mesh> Done = new Dictionary<string, Mesh>();

        public static string KeyOf(Mesh m) => m.name + m.GetInstanceID();

        /// <param name="key">A name for this very cut (what's cut, where, which side).</param>
        /// <param name="to">From the mesh's own space to the one <paramref name="at"/> and <paramref name="side"/> are in.</param>
        /// <param name="side">What's on this side of the plane stays.</param>
        /// <param name="bake">Leave the result in that space too: for something that doesn't move along with the part any more.</param>
        /// <param name="within">Only what's this close to the cut (0 = everything).</param>
        /// <param name="rim">Gets the edges of the hole, two points each, in that space; nothing if this cut was made before.</param>
        public static Mesh Cut(Mesh whole, string key, Matrix4x4 to, Vector3 at, Vector3 side, bool bake = false, float within = 0f, List<Vector3> rim = null)
        {
            Mesh done;
            if (Done.TryGetValue(key, out done) && done != null) return done;

            var v = whole.vertices;
            var n = whole.normals;
            var c = whole.colors32;
            var t = whole.triangles;
            bool hasN = n.Length == v.Length, hasC = c.Length == v.Length;
            side.Normalize();
            var h = new float[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = to.MultiplyPoint3x4(v[i]);
                h[i] = Vector3.Dot(p - at, side);
                if (!bake) continue;
                v[i] = p;
                if (hasN) n[i] = to.MultiplyVector(n[i]).normalized;
            }
            bool flip = bake && to.determinant < 0f;

            var ov = new List<Vector3>();
            var on = new List<Vector3>();
            var oc = new List<Color32>();
            var ot = new List<int>();
            var map = new int[v.Length];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            var poly = new int[4];
            var white = new Color32(255, 255, 255, 255);

            for (int i = 0; i < t.Length; i += 3)
            {
                if (h[t[i]] < 0f && h[t[i + 1]] < 0f && h[t[i + 2]] < 0f) continue;
                if (within > 0f)
                {
                    Vector3 mid = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                    if (((bake ? mid : to.MultiplyPoint3x4(mid)) - at).sqrMagnitude > within * within) continue;
                }
                int count = 0, cuts = 0;
                Vector3 cutA = Vector3.zero, cutB = Vector3.zero;
                for (int k = 0; k < 3; k++)
                {
                    int a = t[i + k], b = t[i + (k + 1) % 3];
                    if (h[a] >= 0f)
                    {
                        if (map[a] < 0)
                        {
                            map[a] = ov.Count;
                            ov.Add(v[a]);
                            on.Add(hasN ? n[a] : Vector3.up);
                            oc.Add(hasC ? c[a] : white);
                        }
                        poly[count++] = map[a];
                    }
                    if (h[a] >= 0f == h[b] >= 0f) continue;
                    float s = h[a] / (h[a] - h[b]);
                    poly[count++] = ov.Count;
                    Vector3 p = Vector3.Lerp(v[a], v[b], s);
                    ov.Add(p);
                    on.Add(hasN ? Vector3.Lerp(n[a], n[b], s).normalized : Vector3.up);
                    oc.Add(hasC ? Color32.Lerp(c[a], c[b], s) : white);
                    if (cuts++ == 0) cutA = p; else cutB = p;
                }
                for (int k = 2; k < count; k++)
                {
                    ot.Add(poly[0]);
                    ot.Add(poly[flip ? k : k - 1]);
                    ot.Add(poly[flip ? k - 1 : k]);
                }
                if (cuts == 2 && rim != null)
                {
                    rim.Add(bake ? cutA : to.MultiplyPoint3x4(cutA));
                    rim.Add(bake ? cutB : to.MultiplyPoint3x4(cutB));
                }
            }
            var m = new Mesh { name = whole.name + "_Cut", indexFormat = ov.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(ov);
            m.SetNormals(on);
            m.SetColors(oc);
            m.SetTriangles(ot, 0);
            m.RecalculateBounds();
            return Done[key] = m;
        }
    }
}
