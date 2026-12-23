using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Something was torn off: strings of flesh (or cheese) hang on to both ends for a moment, get thinner the further apart they are,
    /// and snap one by one. Like the first slice out of a hot pizza, but quicker.
    /// </summary>
    public class Taffy : MonoBehaviour
    {
        const int Strings = 9, Rings = 9, Sides = 5, Most = 4;
        const float Longest = 0.95f; // seconds before the last one goes
        static readonly List<Taffy> All = new List<Taffy>();
        static readonly int[] Triangles = Weave();

        Transform _a, _b;
        Vector3 _atA, _atB;             // the middle of each torn end, seen from what it's on
        Vector3 _from;
        float _wide, _born, _start = -1f;
        readonly Vector2[] _spot = new Vector2[Strings];
        readonly float[] _thick = new float[Strings], _limit = new float[Strings], _late = new float[Strings], _gone = new float[Strings], _sway = new float[Strings];
        readonly Vector3[] _v = new Vector3[Strings * Rings * Sides], _n = new Vector3[Strings * Rings * Sides];
        Mesh _mesh;
        MeshRenderer _r;
        int _left = Strings;

        /// <summary>From <paramref name="at"/> on that body to whatever piece has just come off there.</summary>
        public static void Pull(Transform body, Vector3 at, float wide, Inside inside)
        {
            if (!Save.Gore || body == null || inside == Inside.Stone || inside == Inside.Crystal || inside == Inside.Stuffing) return;
            All.RemoveAll(x => x == null);
            if (All.Count >= Most) { Destroy(All[0].gameObject); All.RemoveAt(0); }
            var go = new GameObject("Taffy") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            var t = go.AddComponent<Taffy>();
            t._a = body;
            t._atA = body.InverseTransformPoint(at);
            t._from = at;
            t._wide = wide;
            t._born = Time.time;
            t.Make(inside);
            All.Add(t);
        }

        void Make(Inside inside)
        {
            var c = new Color32[_v.Length];
            for (int i = 0; i < Strings; i++)
            {
                bool fat = i < 3;
                float a = i * 2.4f + Random.value, d = fat ? 0.35f : 0.85f;
                _spot[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                _thick[i] = (fat ? 0.34f : 0.13f) * Random.Range(0.8f, 1.2f);
                _limit[i] = Random.Range(0.12f, fat ? 0.6f : 0.42f);
                _late[i] = Random.Range(0.3f, fat ? 1f : 0.8f) * Longest;
                _gone[i] = -1f;
                _sway[i] = Random.value * 6f;
                Color32 hue = Palette.Hue(inside == Inside.Plant ? "Vine" : fat ? "Flesh" : i % 3 == 0 ? "Nerve" : "BloodFresh");
                for (int k = 0; k < Rings * Sides; k++) c[i * Rings * Sides + k] = hue;
            }
            _mesh = new Mesh { name = "Taffy" };
            _mesh.MarkDynamic();
            _mesh.vertices = _v;
            _mesh.normals = _n;
            _mesh.colors32 = c;
            _mesh.triangles = Triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _r = gameObject.AddComponent<MeshRenderer>();
            _r.sharedMaterial = Palette.Mat("Meat");
            _r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _r.enabled = false;
        }

        static int[] Weave()
        {
            var t = new List<int>();
            for (int s = 0; s < Strings; s++)
                for (int r = 0; r < Rings - 1; r++)
                    for (int k = 0; k < Sides; k++)
                    {
                        int o = s * Rings * Sides + r * Sides, x = o + k, y = o + (k + 1) % Sides;
                        t.Add(x); t.Add(x + Sides); t.Add(y);
                        t.Add(y); t.Add(x + Sides); t.Add(y + Sides);
                    }
            return t.ToArray();
        }

        /// <summary>The piece is made by the host, so it can be a moment before it's here.</summary>
        bool Find()
        {
            NetThing best = null;
            float near = 1.7f * 1.7f;
            foreach (var t in NetThing.All.Values)
            {
                if (t == null || t.Kind != NetThing.Part || t.Born < _born - 0.25f || t.Tied) continue;
                float d = (t.transform.position - _from).sqrMagnitude;
                if (d < near) { near = d; best = t; }
            }
            if (best == null) return false;
            best.Tied = true;
            _b = best.transform;
            // Its own torn end, the one that's nearest.
            Vector3 end = _b.position;
            float close = float.MaxValue;
            foreach (var w in best.GetComponentsInChildren<WoundTag>())
            {
                float d = (w.transform.position - _from).sqrMagnitude;
                if (d < close) { close = d; end = w.transform.position; }
            }
            _atB = _b.InverseTransformPoint(end);
            _start = (end - _a.TransformPoint(_atA)).magnitude;
            _born = Time.time;
            _r.enabled = true;
            return true;
        }

        void LateUpdate()
        {
            if (_a == null || _left <= 0) { Destroy(gameObject); return; }
            if (_start < 0f) { if (!Find() && Time.time - _born > 0.7f) Destroy(gameObject); if (_start < 0f) return; }
            if (_b == null) { Destroy(gameObject); return; }
            Vector3 a = _a.TransformPoint(_atA), b = _b.TransformPoint(_atB), d = b - a;
            float len = d.magnitude, age = Time.time - _born;
            if (len > 6f) { Destroy(gameObject); return; } // somebody was put somewhere else
            Vector3 dir = len > 0.01f ? d / len : Vector3.up;
            Vector3 u = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized, w = Vector3.Cross(dir, u);
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            for (int i = 0; i < Strings; i++)
            {
                if (_gone[i] < 0f && (len > _start + _limit[i] || age > _late[i]))
                {
                    _gone[i] = Time.time;
                    _left--;
                    if (_left == 0) _left = 1; // the last ends still have to jump back
                    if (i < 3) Sfx.Play(Sfx.Splat, (a + b) * 0.5f, 0.25f);
                    Gore.Spots((a + b) * 0.5f, 3);
                }
                Draw(i, a, b, u, w, dir, len);
            }
            bool any = false;
            for (int i = 0; i < Strings; i++) if (_gone[i] < 0f || Time.time - _gone[i] < 0.16f) any = true;
            if (!any) { Destroy(gameObject); return; }
            _mesh.vertices = _v;
            _mesh.normals = _n;
            _mesh.RecalculateBounds();
        }

        void Draw(int i, Vector3 a, Vector3 b, Vector3 u, Vector3 w, Vector3 dir, float len)
        {
            float snap = _gone[i] < 0f ? 0f : Mathf.Clamp01((Time.time - _gone[i]) / 0.15f);
            // The same amount of goo has to do for more length: thin in the middle, thick where it's still stuck.
            float stretch = Mathf.Clamp01((len - _start * 0.5f) / (_limit[i] + 0.2f)), neck = Mathf.Lerp(0.75f, 0.12f, stretch), sag = Mathf.Lerp(0.02f, 0.09f, stretch) * (1f - snap);
            Vector3 off = (u * _spot[i].x + w * _spot[i].y) * _wide;
            for (int r = 0; r < Rings; r++)
            {
                float f = r / (Rings - 1f), hump = Mathf.Sin(f * Mathf.PI), at = f;
                float thick = _thick[i] * _wide * Mathf.Lerp(1f, neck, Mathf.Sqrt(Mathf.Max(0f, hump)));
                if (snap > 0f)
                {
                    // In two: each half jumps back to where it's stuck.
                    float mid = f < 0.5f ? f : 1f - f, back = mid * (1f - snap);
                    at = f < 0.5f ? back : 1f - back;
                    thick *= r == Rings / 2 ? 0f : (1f - snap * 0.8f);
                }
                Vector3 p = Vector3.Lerp(a, b, at) + off * (1f - hump * 0.45f * stretch) + Vector3.down * (hump * sag) + u * (Mathf.Sin(Time.time * 23f + _sway[i]) * 0.012f * hump * stretch);
                for (int k = 0; k < Sides; k++)
                {
                    float q = k * Mathf.PI * 2f / Sides;
                    Vector3 o = u * Mathf.Cos(q) + w * Mathf.Sin(q);
                    int x = (i * Rings + r) * Sides + k;
                    _v[x] = p + o * thick;
                    _n[x] = o;
                }
            }
        }

        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
