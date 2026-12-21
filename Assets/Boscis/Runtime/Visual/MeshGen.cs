using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Generated meshes: rounded boxes (with metre-scaled UVs so textures tile evenly).</summary>
    public static class MeshGen
    {
        static readonly Dictionary<long, Mesh> Cache = new Dictionary<long, Mesh>();

        /// <summary>A box of the given size with edges rounded by radius r (~300 triangles).</summary>
        public static Mesh RoundedBox(Vector3 size, float r)
        {
            size = new Vector3(Mathf.Max(size.x, 0.001f), Mathf.Max(size.y, 0.001f), Mathf.Max(size.z, 0.001f));
            r = Mathf.Clamp(r, 0f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f);
            long key = Q(size.x) * 73856093L ^ Q(size.y) * 19349663L ^ Q(size.z) * 83492791L ^ Q(r) * 2654435761L;
            Mesh cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            var h = size * 0.5f;
            var verts = new List<Vector3>(216);
            var normals = new List<Vector3>(216);
            var uvs = new List<Vector2>(216);
            var tris = new List<int>(1800);

            // Six faces: (normal axis, u axis, v axis)
            AddFace(Vector3.right, Vector3.forward, Vector3.up, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.left, Vector3.back, Vector3.up, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.up, Vector3.right, Vector3.forward, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.down, Vector3.right, Vector3.back, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.forward, Vector3.left, Vector3.up, h, r, verts, normals, uvs, tris);
            AddFace(Vector3.back, Vector3.right, Vector3.up, h, r, verts, normals, uvs, tris);

            var mesh = new Mesh { name = "RoundedBox" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Cache[key] = mesh;
            return mesh;
        }

        static long Q(float v) => (long)Mathf.Round(v * 1000f);

        static float[] Samples(float half, float r)
        {
            if (r <= 0.0001f) return new[] { -half, half };
            return new[] { -half, -half + r * 0.3f, -half + r, half - r, half - r * 0.3f, half };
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
