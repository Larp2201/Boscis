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
        public const float Neck = -0.150f, Waist = -0.335f, Middle = -0.24f, All = 9f;

        sealed class Piece { public MeshFilter Filter; public Renderer Renderer; public Mesh Whole; public Matrix4x4 ToBody; public string Key; public bool Skin; }

        readonly List<Piece> _pieces = new List<Piece>();
        readonly Transform _body;
        GameObject _bottom, _top, _side;
        float _lo = -All, _hi = All;
        int _half;
        static readonly Dictionary<string, Mesh> Done = new Dictionary<string, Mesh>();

        /// <param name="body">The space the heights are measured in.</param>
        /// <param name="model">The monkey model somewhere under it.</param>
        public BodySlicer(Transform body, GameObject model)
        {
            _body = body;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || Face.Is(mf.name)) continue; // a face goes with its head, whole
                _pieces.Add(new Piece
                {
                    Filter = mf, Renderer = mf.GetComponent<Renderer>(), Whole = mf.sharedMesh, Key = Slicer.KeyOf(mf.sharedMesh),
                    ToBody = body.worldToLocalMatrix * mf.transform.localToWorldMatrix, Skin = mf.name.StartsWith("Fur"),
                });
            }
        }

        /// <summary>Show only what's between these two heights, and (<paramref name="half"/> -1 or 1) only what's left or right of the middle.</summary>
        public void Keep(float lo, float hi, int half = 0)
        {
            if (lo == _lo && hi == _hi && half == _half) return;
            _lo = lo;
            _hi = hi;
            _half = half;
            foreach (var p in _pieces)
            {
                var m = p.Whole;
                if (lo > -All) m = Cut(m, p.Key, p.ToBody, lo, true);
                if (hi < All) m = Cut(m, p.Key + (lo > -All ? "+" + lo : ""), p.ToBody, hi, false);
                if (half != 0) m = Slicer.Cut(m, p.Key + (lo > -All ? "+" + lo : "") + (hi < All ? "-" + hi : "") + "|side" + half, p.ToBody, Vector3.zero, Vector3.right * half);
                p.Filter.sharedMesh = m;
                p.Renderer.enabled = m.vertexCount > 0;
            }
            Cap(ref _bottom, lo > -All, lo);
            Cap(ref _top, hi < All, hi);
            if (_side != null) Object.Destroy(_side);
            _side = null;
            if (half != 0 && !Save.Gore) _side = SideLid(half);
        }

        /// <summary>Without gore: stuffing, neatly closed.</summary>
        GameObject SideLid(int half)
        {
            foreach (var p in _pieces)
            {
                if (!p.Skin) continue;
                Mesh lid;
                string key = p.Key + "|sidelid";
                if (!Done.TryGetValue(key, out lid) || lid == null)
                {
                    var rim = new List<Vector3>();
                    Slicer.Cut(p.Whole, key, p.ToBody, Vector3.zero, Vector3.right, false, 0f, rim);
                    if (rim.Count < 5) return null;
                    Done[key] = lid = Lid(rim, Vector3.right);
                }
                var go = new GameObject("CutLid") { layer = _body.gameObject.layer };
                go.transform.SetParent(_body, false);
                go.AddComponent<MeshFilter>().sharedMesh = lid;
                go.AddComponent<MeshRenderer>().sharedMaterial = Palette.ModelMat("Belly");
                return go;
            }
            return null;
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
            if (rim.Count > 4 && !Done.ContainsKey(LidKey(key, y))) Done[LidKey(key, y)] = Lid(rim, Vector3.up);
            return m;
        }

        /// <summary>A flat lid over the hole, seen from both sides.</summary>
        static Mesh Lid(List<Vector3> rim, Vector3 axis)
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
            foreach (var up in new[] { axis, -axis })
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
