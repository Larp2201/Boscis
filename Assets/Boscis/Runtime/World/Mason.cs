using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Builds a building: lay down boxes, beams, slopes and windows, and they become one thing with one mesh per material.
    /// Measured from its own middle, front towards -Z. Everything solid can be walked on and climbed.
    /// </summary>
    public sealed class Mason
    {
        sealed class Pile { public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Color32> C = new List<Color32>(); public readonly List<int> T = new List<int>(); }
        readonly Dictionary<string, Pile> _piles = new Dictionary<string, Pile>();
        readonly List<Vector3> _hardV = new List<Vector3>();
        readonly List<int> _hardT = new List<int>();
        readonly Transform _root;
        /// <summary>How light the next pieces are: 1 = as the material is.</summary>
        public float Tone = 1f;
        /// <summary>A bit darker towards the ground, up to this high: it makes things stand on the ground.</summary>
        public float Grime = 1.2f;
        /// <summary>Everything that's laid is turned and moved by this first.</summary>
        public Vector3 At;
        public Quaternion Turn = Quaternion.identity;

        public Transform Root => _root;

        public Mason(Transform parent, string name, Vector3 pos, float yaw)
        {
            _root = new GameObject(name).transform;
            _root.gameObject.layer = Layers.World;
            _root.SetParent(parent, false);
            _root.localPosition = pos;
            _root.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        Pile Of(string mat)
        {
            Pile p;
            if (!_piles.TryGetValue(mat, out p)) _piles[mat] = p = new Pile();
            return p;
        }

        /// <summary>
        /// Faces laid by hand have both sides: whole ceilings used to be missing because their corners were given the other way round.
        /// What's closed anyway (boxes, posts) uses Face and has only its outside.
        /// </summary>
        public void Tri(string mat, Vector3 a, Vector3 b, Vector3 c, bool solid = true) { Face(mat, a, b, c, solid); Face(mat, a, c, b, solid); }

        /// <summary>Four corners, seen from both sides.</summary>
        public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool solid = true) { Tri(mat, a, b, c, solid); Tri(mat, a, c, d, solid); }

        void Face(string mat, Vector3 a, Vector3 b, Vector3 c, bool solid)
        {
            var p = Of(mat);
            a = At + Turn * a; b = At + Turn * b; c = At + Turn * c;
            foreach (var v in new[] { a, b, c })
            {
                p.T.Add(p.V.Count);
                p.V.Add(v);
                float t = Tone * (Grime <= 0f ? 1f : Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(v.y / Grime)));
                byte k = (byte)Mathf.Clamp(Mathf.RoundToInt(t * 255f), 0, 255);
                p.C.Add(new Color32(k, k, k, 255));
            }
            if (!solid) return;
            foreach (var v in new[] { a, b, c }) { _hardT.Add(_hardV.Count); _hardV.Add(v); }
        }

        /// <summary>Four corners, clockwise when you look at it: only that side.</summary>
        void Side4(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool solid) { Face(mat, a, b, c, solid); Face(mat, a, c, d, solid); }

        [System.Flags] public enum Side { None = 0, Left = 1, Right = 2, Bottom = 4, Top = 8, Front = 16, Back = 32, All = 63 }

        public void Box(string mat, float x0, float y0, float z0, float x1, float y1, float z1, bool solid = true, Side skip = Side.None)
        {
            Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y0, z0), c = new Vector3(x1, y1, z0), d = new Vector3(x0, y1, z0);
            Vector3 e = new Vector3(x0, y0, z1), f = new Vector3(x1, y0, z1), g = new Vector3(x1, y1, z1), h = new Vector3(x0, y1, z1);
            Hexa(mat, a, b, c, d, e, f, g, h, solid, skip);
        }

        /// <summary>A box with its eight corners anywhere: front a b c d (from bottom left, anticlockwise), back e f g h behind them.</summary>
        public void Hexa(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 e, Vector3 f, Vector3 g, Vector3 h, bool solid = true, Side skip = Side.None)
        {
            if (Vector3.Dot(Vector3.Cross(c - a, d - b), e + f + g + h - a - b - c - d) < 0f)
            {
                // Given the other way round: it would be inside out, and you'd fall through it.
                Vector3 t = a; a = e; e = t; t = b; b = f; f = t; t = c; c = g; g = t; t = d; d = h; h = t;
                skip = skip & ~(Side.Front | Side.Back) | ((skip & Side.Front) != 0 ? Side.Back : Side.None) | ((skip & Side.Back) != 0 ? Side.Front : Side.None);
            }
            if ((skip & Side.Front) == 0) Side4(mat, a, d, c, b, solid);
            if ((skip & Side.Back) == 0) Side4(mat, f, g, h, e, solid);
            if ((skip & Side.Left) == 0) Side4(mat, e, h, d, a, solid);
            if ((skip & Side.Right) == 0) Side4(mat, b, c, g, f, solid);
            if ((skip & Side.Top) == 0) Side4(mat, d, h, g, c, solid);
            if ((skip & Side.Bottom) == 0) Side4(mat, a, b, f, e, solid);
        }

        /// <summary>A bar from here to there.</summary>
        public void Beam(string mat, Vector3 a, Vector3 b, float thick, bool solid = true, float tall = 0f)
        {
            Vector3 d = (b - a).normalized, r = Vector3.Cross(Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up, d).normalized * thick * 0.5f, u = Vector3.Cross(d, r).normalized * (tall > 0f ? tall : thick) * 0.5f;
            Hexa(mat, a - r - u, a + r - u, a + r + u, a - r + u, b - r - u, b + r - u, b + r + u, b - r + u, solid);
        }

        /// <summary>A round post, or a cone: standing at `foot`.</summary>
        public void Round(string mat, Vector3 foot, float r0, float r1, float high, int sides = 10, bool solid = true, bool top = true)
        {
            Vector3 up = foot + Vector3.up * high;
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                if (r1 > 0.001f) Side4(mat, foot + p * r0, up + p * r1, up + q * r1, foot + q * r0, solid); else Face(mat, foot + p * r0, up, foot + q * r0, solid);
                if (top && r1 > 0.001f) Face(mat, up, up + q * r1, up + p * r1, solid);
                if (r0 > 0.001f) Face(mat, foot, foot + p * r0, foot + q * r0, solid); // parasols and roofs are looked at from below
            }
        }

        /// <summary>A roof with a ridge along X.</summary>
        public void Gable(string mat, string ends, float x0, float x1, float z0, float z1, float y, float high, float over = 0.3f)
        {
            float m = (z0 + z1) * 0.5f, slope = high / (m - z0), t = 0.14f;
            Vector3 a = new Vector3(x0 - over, y - over * slope, z0 - over), b = new Vector3(x1 + over, y - over * slope, z0 - over), r = new Vector3(x0 - over, y + high, m), s = new Vector3(x1 + over, y + high, m), c = new Vector3(x0 - over, y - over * slope, z1 + over), d = new Vector3(x1 + over, y - over * slope, z1 + over);
            Vector3 k = Vector3.up * t;
            Hexa(mat, a, b, b + k, a + k, r, s, s + k, r + k);
            Hexa(mat, d, c, c + k, d + k, s, r, r + k, s + k);
            Tri(ends, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, y + high, m));
            Tri(ends, new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(x1, y + high, m));
        }

        public struct Win { public float Wide, High, Sill; public string Frame, Stone; public int Lit; public bool Bars; public string Glass; }

        /// <summary>
        /// Rows of windows on the front (z = <paramref name="z"/>), or with Turn on any other side. Frames and sills stick out a little.
        /// </summary>
        public void Windows(float x0, float x1, float y0, float floor, int cols, int rows, float z, Win w, int seed = 0)
        {
            float step = (x1 - x0) / cols;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float x = x0 + (c + 0.5f) * step, y = y0 + r * floor + w.Sill, hw = w.Wide * 0.5f;
                    int dice = ((c * 7 + r * 13 + seed * 5) * 2654435 & 0x7fffffff) % 97;
                    string glass = dice < w.Lit ? "NightGlow" : w.Glass ?? "Pane";
                    Quad(glass, new Vector3(x - hw, y, z - 0.02f), new Vector3(x - hw, y + w.High, z - 0.02f), new Vector3(x + hw, y + w.High, z - 0.02f), new Vector3(x + hw, y, z - 0.02f), false);
                    if (w.Stone != null)
                    {
                        Box(w.Stone, x - hw - 0.14f, y - 0.14f, z - 0.16f, x + hw + 0.14f, y, z, true, Side.Back);
                        Box(w.Stone, x - hw - 0.1f, y + w.High, z - 0.1f, x + hw + 0.1f, y + w.High + 0.2f, z, false, Side.Back);
                    }
                    if (w.Frame != null)
                    {
                        const float t = 0.06f;
                        float f = z - 0.05f;
                        Flat(w.Frame, x - hw, y, x - hw + t, y + w.High, f); Flat(w.Frame, x + hw - t, y, x + hw, y + w.High, f);
                        Flat(w.Frame, x - hw, y + w.High - t, x + hw, y + w.High, f); Flat(w.Frame, x - hw, y, x + hw, y + t, f);
                        Flat(w.Frame, x - hw, y + w.High * 0.5f - t * 0.5f, x + hw, y + w.High * 0.5f + t * 0.5f, f);
                        if (w.Bars) Flat(w.Frame, x - t * 0.4f, y, x + t * 0.4f, y + w.High, f);
                    }
                }
        }

        /// <summary>A flat rectangle facing the front.</summary>
        public void Flat(string mat, float x0, float y0, float x1, float y1, float z, bool solid = false)
            => Quad(mat, new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), solid);

        /// <summary>Steps going up along +Z: `deep` and `high` are the whole flight, not one step.</summary>
        public void Stairs(string mat, float x0, float x1, Vector3 foot, float deep, float high, int n)
        {
            for (int i = 0; i < n; i++) Box(mat, x0, foot.y, foot.z + deep * i / n, x1, foot.y + high * (i + 1) / n, foot.z + deep, true, Side.Bottom | (i < n - 1 ? Side.Back : Side.None));
        }

        /// <summary>Turns what was laid into meshes.</summary>
        public GameObject Done(bool walkable = true)
        {
            foreach (var kv in _piles)
            {
                // Pieces small enough to be poured into the big ones (Stills).
                for (int from = 0; from < kv.Value.V.Count; from += 3900)
                {
                    int n = Mathf.Min(3900, kv.Value.V.Count - from);
                    var m = new Mesh { name = _root.name };
                    m.SetVertices(kv.Value.V.GetRange(from, n));
                    m.SetColors(kv.Value.C.GetRange(from, n));
                    var t = new int[n];
                    for (int i = 0; i < n; i++) t[i] = i;
                    m.triangles = t;
                    m.RecalculateNormals();
                    m.RecalculateBounds();
                    m.SetUVs(0, GameMap.Metres(m.vertices, m.normals)); // or a whole wall is one dot of its picture
                    var go = new GameObject(kv.Key) { layer = Layers.World };
                    go.transform.SetParent(_root, false);
                    go.AddComponent<MeshFilter>().sharedMesh = m;
                    go.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat(kv.Key);
                }
            }
            if (_hardT.Count > 0)
            {
                var m = new Mesh { name = _root.name + " solid" };
                if (_hardV.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(_hardV);
                m.SetTriangles(_hardT, 0);
                m.RecalculateBounds();
                _root.gameObject.AddComponent<MeshCollider>().sharedMesh = m;
            }
            if (!walkable) GameMap.NoNav(_root.gameObject);
            return _root.gameObject;
        }
    }
}
