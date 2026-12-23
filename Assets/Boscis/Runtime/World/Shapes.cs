using System;
using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Shapes for the physics: what you can touch is where you see it.
    /// Things that never move use their own triangles (<see cref="Shell"/>). Loose things and monsters can't, because the physics only
    /// moves convex shapes, so those are a few convex pieces that fit close (<see cref="Fit"/>), made by tools/blender/make_hulls.py.
    /// </summary>
    public static class Shapes
    {
        static Dictionary<string, Mesh[]> _hulls;
        static readonly Dictionary<string, Mesh> Shells = new Dictionary<string, Mesh>();
        static Mesh _egg;

        /// <summary>You go straight through leaves and water.</summary>
        static bool Leafy(MeshFilter f)
        {
            string a = f.name, b = f.sharedMesh.name;
            return a.StartsWith("Leaf") || a.StartsWith("Jungle") || a.StartsWith("Water") || b.StartsWith("Leaf") || b.StartsWith("Jungle") || b.StartsWith("Water");
        }

        /// <summary>The whole model as one shape, for something that stays where it is. Null when there's nothing solid about it.</summary>
        public static Mesh Shell(string model, Transform holder)
        {
            Mesh m;
            if (Shells.TryGetValue(model, out m)) return m;
            var v = new List<Vector3>();
            var t = new List<int>();
            foreach (var f in holder.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable || Leafy(f)) continue;
                var to = holder.worldToLocalMatrix * f.transform.localToWorldMatrix;
                bool flip = to.determinant < 0f;
                int first = v.Count;
                foreach (var p in f.sharedMesh.vertices) v.Add(to.MultiplyPoint3x4(p));
                var tri = f.sharedMesh.triangles;
                for (int i = 0; i < tri.Length; i += 3) { t.Add(first + tri[i]); t.Add(first + tri[flip ? i + 2 : i + 1]); t.Add(first + tri[flip ? i + 1 : i + 2]); }
            }
            if (t.Count > 0)
            {
                m = new Mesh { name = "Shell " + model, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
            }
            return Shells[model] = m;
        }

        /// <summary>Makes something that can move solid: the convex pieces of this model. False if there are none for it.</summary>
        public static bool Fit(GameObject on, string key, float scale = 1f, bool trigger = false)
        {
            var pieces = Pieces(key);
            if (pieces == null) return false;
            var go = on;
            if (scale != 1f)
            {
                go = new GameObject("Solid") { layer = on.layer };
                go.transform.SetParent(on.transform, false);
                go.transform.localScale = Vector3.one * scale;
            }
            foreach (var m in pieces)
            {
                var c = go.AddComponent<MeshCollider>();
                c.convex = true;
                c.isTrigger = trigger;
                c.sharedMesh = m;
            }
            return true;
        }

        public static bool Has(string key) => Pieces(key) != null;

        static Mesh[] Pieces(string key)
        {
            if (_hulls == null) Load();
            Mesh[] m;
            return _hulls.TryGetValue(key, out m) ? m : null;
        }

        static void Load()
        {
            _hulls = new Dictionary<string, Mesh[]>();
            var file = Resources.Load<TextAsset>("Models/Hulls");
            if (file == null) { Debug.LogError("[Boscis] Hulls.bytes is missing: nothing loose will be solid"); return; }
            var b = file.bytes;
            int at = 2;
            for (int n = BitConverter.ToUInt16(b, 0); n > 0; n--)
            {
                int len = b[at++];
                string key = System.Text.Encoding.UTF8.GetString(b, at, len);
                at += len;
                var list = new Mesh[b[at++]];
                for (int i = 0; i < list.Length; i++)
                {
                    var v = new Vector3[b[at++]];
                    var t = new int[b[at++] * 3];
                    for (int k = 0; k < v.Length; k++, at += 12) v[k] = new Vector3(BitConverter.ToSingle(b, at), BitConverter.ToSingle(b, at + 4), BitConverter.ToSingle(b, at + 8));
                    for (int k = 0; k < t.Length; k++) t[k] = b[at++];
                    list[i] = new Mesh { name = "Hull " + key, vertices = v, triangles = t };
                    list[i].RecalculateBounds();
                }
                _hulls[key] = list;
            }
        }

        /// <summary>A round shape that can be squashed. Unity's own ball stays round however flat the thing you see is.</summary>
        public static Mesh Egg()
        {
            if (_egg != null) return _egg;
            const int around = 12, up = 8;
            var v = new List<Vector3> { Vector3.up * 0.5f, Vector3.down * 0.5f };
            var t = new List<int>();
            for (int j = 1; j < up; j++)
                for (int i = 0; i < around; i++)
                {
                    float a = i * Mathf.PI * 2f / around, h = j * Mathf.PI / up;
                    v.Add(new Vector3(Mathf.Sin(h) * Mathf.Cos(a), Mathf.Cos(h), Mathf.Sin(h) * Mathf.Sin(a)) * 0.5f);
                }
            for (int i = 0; i < around; i++)
            {
                int k = (i + 1) % around, low = 2 + (up - 2) * around;
                t.Add(0); t.Add(2 + k); t.Add(2 + i);
                t.Add(1); t.Add(low + i); t.Add(low + k);
                for (int j = 0; j < up - 2; j++)
                {
                    int a = 2 + j * around + i, b = 2 + j * around + k;
                    t.Add(a); t.Add(b); t.Add(a + around);
                    t.Add(b); t.Add(b + around); t.Add(a + around);
                }
            }
            _egg = new Mesh { name = "Egg" };
            _egg.SetVertices(v);
            _egg.SetTriangles(t, 0);
            _egg.RecalculateBounds();
            return _egg;
        }
    }
}
