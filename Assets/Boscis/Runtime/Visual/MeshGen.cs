using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Generated meshes: rounded boxes (with metre-scaled UVs so textures tile evenly).</summary>
    public static class MeshGen
    {
        static readonly Dictionary<long, Mesh> Cache = new Dictionary<long, Mesh>();

        /// <summary>A box of the given size with edges rounded by radius r (108 triangles; 12 for walls and floors, whose edges nobody sees).</summary>
        public static Mesh RoundedBox(Vector3 size, float r)
        {
            size = new Vector3(Mathf.Max(size.x, 0.001f), Mathf.Max(size.y, 0.001f), Mathf.Max(size.z, 0.001f));
            r = Mathf.Clamp(r, 0f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f);
            float big = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            if (size.x + size.y + size.z - big - thin > 2.4f || thin < 0.03f) r = 0f;
            long key = Q(size.x) * 73856093L ^ Q(size.y) * 19349663L ^ Q(size.z) * 83492791L ^ Q(r) * 2654435761L;
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var h = size * 0.5f;
            var verts = new List<Vector3>(96);
            var normals = new List<Vector3>(96);
            var uvs = new List<Vector2>(96);
            var colors = new List<Color32>(96);
            var tris = new List<int>(324);

            // Six faces: (normal axis, u axis, v axis)
            AddFace(Vector3.right, Vector3.forward, Vector3.up, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.left, Vector3.back, Vector3.up, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.up, Vector3.right, Vector3.forward, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.down, Vector3.right, Vector3.back, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.forward, Vector3.left, Vector3.up, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.back, Vector3.right, Vector3.up, h, r, verts, normals, uvs, tris);

            // Painted shading: walls get darker towards the floor, rounded edges catch the light.
            for (int i = 0; i < verts.Count; i++)
            {
                float up = Mathf.InverseLerp(-h.y, h.y, verts[i].y);
                float side = 1f - Mathf.Abs(normals[i].y);
                float tall = Mathf.Clamp01(size.y / 1.2f);
                float shade = 1f - (1f - up) * side * tall * 0.24f - Mathf.Max(0f, -normals[i].y) * 0.22f;
                float ax = Mathf.Abs(normals[i].x), ay = Mathf.Abs(normals[i].y), az = Mathf.Abs(normals[i].z);
                float edge = 1f - Mathf.InverseLerp(0.75f, 1f, Mathf.Max(ax, Mathf.Max(ay, az)));
                shade = Mathf.Clamp01(shade * 0.93f + edge * 0.07f);
                byte b = (byte)(shade * 255f);
                colors.Add(new Color32(b, b, b, 255));
            }

            var mesh = new Mesh { name = "RoundedBox" };
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        static readonly Dictionary<PrimitiveType, Mesh> Prims = new Dictionary<PrimitiveType, Mesh>();

        /// <summary>Unity's sphere/cylinder/... with painted shading (our shader multiplies by the mesh's colours).</summary>
        public static Mesh Primitive(PrimitiveType type)
        {
            Mesh m;
            if (Prims.TryGetValue(type, out m) && m != null) return m;
            var go = GameObject.CreatePrimitive(type);
            m = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            go.SetActive(false);
            Object.Destroy(go);
            m.name = "Boscis" + type;
            var v = m.vertices;
            var n = m.normals;
            var c = new Color32[v.Length];
            float half = Mathf.Max(0.001f, m.bounds.extents.y);
            for (int i = 0; i < v.Length; i++)
            {
                byte b = (byte)(255f * Mathf.Clamp01(0.86f + 0.14f * (v[i].y / half) * (1f - Mathf.Abs(n[i].y)) - Mathf.Max(0f, -n[i].y) * 0.2f + Mathf.Max(0f, n[i].y) * 0.14f));
                c[i] = new Color32(b, b, b, 255);
            }
            m.colors32 = c;
            Prims[type] = m;
            return m;
        }

        /// <summary>A flat disc in XZ, solid in the middle and see-through at the edge (blob shadows, glows). Alpha is in the colour's rings.</summary>
        public static Mesh Disc(int points = 20)
        {
            Mesh m;
            if (_disc != null) return _disc;
            var v = new Vector3[points + 1];
            var c = new Color32[points + 1];
            var n = new Vector3[points + 1];
            var t = new int[points * 3];
            c[0] = new Color32(255, 255, 255, 255);
            n[0] = Vector3.up;
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                v[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                c[i + 1] = new Color32(255, 255, 255, 0);
                n[i + 1] = Vector3.up;
                t[i * 3] = 0; t[i * 3 + 1] = 1 + (i + 1) % points; t[i * 3 + 2] = 1 + i;
            }
            m = new Mesh { name = "Disc", vertices = v, colors32 = c, normals = n, triangles = t };
            m.RecalculateBounds();
            return _disc = m;
        }
        static Mesh _disc;

        static long Q(float v) => (long)Mathf.Round(v * 1000f);

        static float[] Samples(float half, float r)
        {
            if (r <= 0.0001f) return new[] { -half, half };
            return new[] { -half, -half + r, half - r, half };
        }

        static void AddFace(Vector3 n, Vector3 u, Vector3 v, Vector3 h, float r,
                            List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            float hu = Mathf.Abs(Vector3.Dot(h, u)), hv = Mathf.Abs(Vector3.Dot(h, v)), hn = Mathf.Abs(Vector3.Dot(h, n));
            var su = Samples(hu, r);
            var sv = Samples(hv, r);
            int start = verts.Count;
            var inner = new Vector3(h.x - r, h.y - r, h.z - r);
            for (int j = 0; j < sv.Length; j++)
            for (int i = 0; i < su.Length; i++)
            {
                Vector3 p = n * hn + u * su[i] + v * sv[j];
                // Round: project onto the inner box, then push out by r along the difference.
                var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                Vector3 d = p - c;
                Vector3 nrm = d.sqrMagnitude > 1e-10f ? d.normalized : n;
                if (r > 0.0001f) p = c + nrm * r;
                verts.Add(p);
                normals.Add(nrm);
                uvs.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)));
            }
            int w = su.Length;
            for (int j = 0; j < sv.Length - 1; j++)
            for (int i = 0; i < w - 1; i++)
            {
                int a = start + j * w + i, b = a + 1, c2 = a + w, d2 = c2 + 1;
                tris.Add(a); tris.Add(c2); tris.Add(b);
                tris.Add(b); tris.Add(c2); tris.Add(d2);
            }
        }
    }
}
