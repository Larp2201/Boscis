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
                    Filter = mf, Renderer = mf.GetComponent<Renderer>(), Whole = mf.sharedMesh, Key = Slicer.KeyOf(mf.sharedMesh),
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
            var rim = new List<Vector3>();
            var m = Slicer.Cut(whole, name, toBody, new Vector3(0, y, 0), above ? Vector3.up : Vector3.down, false, 0f, rim);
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
