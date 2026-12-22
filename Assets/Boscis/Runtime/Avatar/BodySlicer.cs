using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Cuts a monkey's body straight through: at the waist when somebody is ripped in two, at the neck when they lose their head.
    /// Heights are in the body's own space (0 = the eyes). Cut meshes are kept, so doing it again costs nothing.
    /// </summary>
    public sealed class BodySlicer
    {
        public const float Neck = -0.150f, Waist = -0.335f, All = 9f;

        sealed class Piece { public MeshFilter Filter; public Renderer Renderer; public Mesh Whole; public Matrix4x4 ToBody; public string Key; public bool Skin; }

        readonly List<Piece> _pieces = new List<Piece>();
        readonly Transform _body;
        GameObject _bottom, _top;
        float _lo = -All, _hi = All;
        static readonly Dictionary<string, Mesh> Done = new Dictionary<string, Mesh>();

        /// <param name="body">The space the heights are measured in.</param>
        /// <param name="model">The monkey model somewhere under it.</param>
        public BodySlicer(Transform body, GameObject model)
        {
            _body = body;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                _pieces.Add(new Piece
                {
                    Filter = mf, Renderer = mf.GetComponent<Renderer>(), Whole = mf.sharedMesh, Key = mf.sharedMesh.name + mf.sharedMesh.GetInstanceID(),
                    ToBody = body.worldToLocalMatrix * mf.transform.localToWorldMatrix, Skin = mf.name.StartsWith("Fur"),
                });
            }
        }

        /// <summary>Show only what's between these two heights.</summary>
        public void Keep(float lo, float hi)
        {
            if (lo == _lo && hi == _hi) return;
            _lo = lo;
            _hi = hi;
            foreach (var p in _pieces)
            {
                var m = p.Whole;
                if (lo > -All) m = Cut(m, p.Key, p.ToBody, lo, true);
                if (hi < All) m = Cut(m, p.Key + (lo > -All ? "+" + lo : ""), p.ToBody, hi, false);
                p.Filter.sharedMesh = m;
                p.Renderer.enabled = m.vertexCount > 0;
            }
            Cap(ref _bottom, lo > -All, lo);
            Cap(ref _top, hi < All, hi);
        }

        void Cap(ref GameObject cap, bool on, float y)
        {
            if (cap != null) Object.Destroy(cap);
            cap = null;
            if (!on) return;
            foreach (var p in _pieces)
            {
                if (!p.Skin) continue;
                Mesh lid;
                Done.TryGetValue(LidKey(p.Key, y), out lid);
                if (lid == null) { Cut(p.Whole, p.Key, p.ToBody, y, true); Done.TryGetValue(LidKey(p.Key, y), out lid); }
                if (lid == null) continue;
                cap = new GameObject("CutLid") { layer = _body.gameObject.layer };
                cap.transform.SetParent(_body, false);
                cap.AddComponent<MeshFilter>().sharedMesh = lid;
                cap.AddComponent<MeshRenderer>().sharedMaterial = Palette.ModelMat(Save.Gore ? "Flesh" : "Belly");
                return;
            }
        }

        static string LidKey(string key, float y) => key + "|lid" + y;

        static Mesh Cut(Mesh whole, string key, Matrix4x4 toBody, float y, bool above)
        {
            string name = key + (above ? ">" : "<") + y;
            Mesh done;
            if (Done.TryGetValue(name, out done) && done != null) return done;

            var v = whole.vertices;
            var n = whole.normals;
            var c = whole.colors32;
            var t = whole.triangles;
            bool hasN = n.Length == v.Length, hasC = c.Length == v.Length;
            var h = new float[v.Length];
            for (int i = 0; i < v.Length; i++) h[i] = (toBody.MultiplyPoint3x4(v[i]).y - y) * (above ? 1f : -1f);

            var ov = new List<Vector3>();
            var on = new List<Vector3>();
            var oc = new List<Color32>();
            var ot = new List<int>();
            var rim = new List<Vector3>();
            var map = new int[v.Length];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            var poly = new int[4];

            for (int i = 0; i < t.Length; i += 3)
            {
                int count = 0;
                Vector3 cutA = Vector3.zero, cutB = Vector3.zero;
                int cuts = 0;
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
                            oc.Add(hasC ? c[a] : new Color32(255, 255, 255, 255));
                        }
                        poly[count++] = map[a];
                    }
                    if (h[a] >= 0f == h[b] >= 0f) continue;
                    float s = h[a] / (h[a] - h[b]);
                    poly[count++] = ov.Count;
                    Vector3 p = Vector3.Lerp(v[a], v[b], s);
                    ov.Add(p);
                    on.Add(hasN ? Vector3.Lerp(n[a], n[b], s).normalized : Vector3.up);
                    oc.Add(hasC ? Color32.Lerp(c[a], c[b], s) : new Color32(255, 255, 255, 255));
                    if (cuts++ == 0) cutA = p; else cutB = p;
                }
                for (int k = 2; k < count; k++) { ot.Add(poly[0]); ot.Add(poly[k - 1]); ot.Add(poly[k]); }
                if (cuts == 2) { rim.Add(toBody.MultiplyPoint3x4(cutA)); rim.Add(toBody.MultiplyPoint3x4(cutB)); }
            }
            var m = new Mesh { name = whole.name + "_Cut" };
            m.SetVertices(ov);
            m.SetNormals(on);
            m.SetColors(oc);
            m.SetTriangles(ot, 0);
            m.RecalculateBounds();
            Done[name] = m;
            if (rim.Count > 4 && !Done.ContainsKey(LidKey(key, y))) Done[LidKey(key, y)] = Lid(rim);
            return m;
        }

        /// <summary>A flat lid over the hole, seen from both sides.</summary>
        static Mesh Lid(List<Vector3> rim)
        {
            Vector3 mid = Vector3.zero;
            foreach (var p in rim) mid += p;
            mid /= rim.Count;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var c = new List<Color32>();
            var t = new List<int>();
            var dark = new Color32(120, 60, 60, 255);
            var light = new Color32(255, 235, 235, 255);
            foreach (var up in new[] { Vector3.up, Vector3.down })
                for (int i = 0; i + 1 < rim.Count; i += 2)
                {
                    Vector3 a = rim[i], b = rim[i + 1];
                    if (Vector3.Dot(Vector3.Cross(a - mid, b - mid), up) < 0f) { var x = a; a = b; b = x; }
                    int s = v.Count;
                    v.Add(mid); v.Add(a); v.Add(b);
                    n.Add(up); n.Add(up); n.Add(up);
                    c.Add(light); c.Add(dark); c.Add(dark);
                    t.Add(s); t.Add(s + 1); t.Add(s + 2);
                }
            var m = new Mesh { name = "CutLid" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
