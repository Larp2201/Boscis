using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Digs a cave: say where the rooms and tunnels go, and this makes one smooth, bumpy rock surface around all of them
    /// ("surface nets" on a distance field), with lantern light painted into it. Air that touches the edge of the box stays open: that's a way in.
    /// </summary>
    public sealed class CaveMesh
    {
        struct Hole { public bool Room; public Vector3 A, B, R; public Vector3[] Way; }
        struct Lantern { public Vector3 At; public Color Color; public float Range; }

        readonly List<Hole> _holes = new List<Hole>();
        readonly List<Vector3> _pillars = new List<Vector3>(), _spikes = new List<Vector3>();
        readonly List<float> _waists = new List<float>();
        readonly List<Lantern> _lights = new List<Lantern>();
        public Color Dark = new Color(0.055f, 0.05f, 0.062f);
        /// <summary>Straight, solid walls here don't get bumps (the way in has to meet the hill).</summary>
        public float SmoothFromZ = float.MaxValue;

        /// <summary>A round hall: middle of its floor, half its width and depth, and how high it is.</summary>
        public CaveMesh Room(Vector3 floor, float rx, float rz, float high)
        {
            _holes.Add(new Hole { Room = true, A = floor, R = new Vector3(rx, high * 0.72f, rz), B = Vector3.up * high * 0.28f });
            return this;
        }

        /// <summary>A tunnel along these floor points.</summary>
        public CaveMesh Tunnel(float half, float high, params Vector3[] floor)
        {
            _holes.Add(new Hole { Way = floor, R = new Vector3(half, high * 0.62f, high * 0.38f) });
            return this;
        }

        /// <summary>A stone column from floor to roof, thinnest a bit above your head: x, z, how thick it is there, and how high the floor is.</summary>
        public CaveMesh Pillar(float x, float z, float thick, float floor = 0f) { _pillars.Add(new Vector3(x, thick, z)); _waists.Add(floor + 2.6f); return this; }

        /// <summary>A pointy rock that hangs from the roof (length above zero) or stands on the floor (below zero): x, length, z, seen from height y.</summary>
        public CaveMesh Spike(float x, float z, float length, float eye = 1f) { _spikes.Add(new Vector3(x, length, z)); _eyes.Add(eye); return this; }
        readonly List<float> _eyes = new List<float>();

        public CaveMesh Light(Vector3 at, Color color, float range) { _lights.Add(new Lantern { At = at, Color = color, Range = range }); return this; }

        /// <summary>Only what matters between these corners: looking up one spot goes through everything there is, so the less the better.</summary>
        public CaveMesh Near(Vector3 min, Vector3 max)
        {
            var c = new CaveMesh { Dark = Dark, SmoothFromZ = SmoothFromZ };
            foreach (var h in _holes)
            {
                Vector3 lo = h.A + h.B - h.R, hi = h.A + h.B + h.R;
                if (!h.Room)
                {
                    lo = hi = h.Way[0];
                    foreach (var w in h.Way) { lo = new Vector3(Mathf.Min(lo.x, w.x), Mathf.Min(lo.y, w.y), Mathf.Min(lo.z, w.z)); hi = new Vector3(Mathf.Max(hi.x, w.x), Mathf.Max(hi.y, w.y), Mathf.Max(hi.z, w.z)); }
                    lo -= new Vector3(h.R.x, 0, h.R.x);
                    hi += new Vector3(h.R.x, h.R.y + h.R.z, h.R.x);
                }
                const float m = 3.5f;
                if (lo.x - m > max.x || hi.x + m < min.x || lo.y - m > max.y || hi.y + m < min.y || lo.z - m > max.z || hi.z + m < min.z) continue;
                c._holes.Add(h);
            }
            for (int i = 0; i < _pillars.Count; i++)
            {
                // They get wide at the top: under a high roof one reaches far into the next piece, and forgetting it there leaves a hole between the two.
                float r = Mathf.Max(Wide(_pillars[i], _waists[i], min.y), Wide(_pillars[i], _waists[i], max.y)) + 3f;
                if (_pillars[i].x > min.x - r && _pillars[i].x < max.x + r && _pillars[i].z > min.z - r && _pillars[i].z < max.z + r) { c._pillars.Add(_pillars[i]); c._waists.Add(_waists[i]); }
            }
            foreach (var l in _lights)
                if (l.At.x + l.Range > min.x && l.At.x - l.Range < max.x && l.At.y + l.Range > min.y && l.At.y - l.Range < max.y && l.At.z + l.Range > min.z && l.At.z - l.Range < max.z) c._lights.Add(l);
            return c;
        }

        /// <summary>The same light for things that aren't rock.</summary>
        public void Shine(System.Action<Vector3, Color, float> lamp) { foreach (var l in _lights) lamp(l.At, l.Color, l.Range); }

        // ---------------------------------------------------------------- the shape

        /// <summary>Metres to the nearest rock: below zero is air.</summary>
        public float Distance(Vector3 p)
        {
            float d = 99f;
            float rough = p.z > SmoothFromZ ? 0f : Mathf.Clamp01((SmoothFromZ - p.z) * 0.4f);
            float bumps = float.NaN; // only worked out near the rock: it's the slow part
            System.Func<float> bump = () => (Noise(p * 0.42f) * 0.75f + Noise(p * 0.95f + Vector3.one * 7.3f) * 0.34f + (0.4f - Mathf.Abs(Noise(p * 0.7f + Vector3.one * 3.1f))) * 0.7f) * rough;
            float ripple = float.NaN;
            foreach (var h in _holes)
            {
                float body, floor;
                if (h.Room)
                {
                    Vector3 q = p - h.A - h.B;
                    float len = new Vector3(q.x / h.R.x, q.y / h.R.y, q.z / h.R.z).magnitude;
                    body = (len - 1f) * Mathf.Min(h.R.x, Mathf.Min(h.R.y, h.R.z));
                    floor = h.A.y;
                }
                else
                {
                    float across = Beside(h.Way, p, out floor) / h.R.x, up = (p.y - floor - h.R.z) / h.R.y;
                    body = (Mathf.Sqrt(across * across + up * up) - 1f) * Mathf.Min(h.R.x, h.R.y);
                }
                float cut = floor - p.y;
                if (Mathf.Abs(cut) < 0.6f)
                {
                    if (float.IsNaN(ripple)) ripple = Noise(new Vector3(p.x, 0, p.z) * 0.8f) * 0.05f * rough;
                    cut += ripple;
                }
                if (body < 1.9f && body > -1.9f)
                {
                    if (float.IsNaN(bumps)) bumps = bump();
                    // Rough, but never so rough that it closes a tunnel: whoever lives here has to get through.
                    body += h.Room ? bumps : Mathf.Min(bumps, 0.3f * Mathf.Min(h.R.x, h.R.y));
                }
                body = Mathf.Max(body, cut);
                if (body > d + 0.35f) continue;
                // Soft corners where a tunnel runs into a hall.
                float k = Mathf.Clamp01(0.5f + 0.5f * (d - body) / 0.35f);
                d = Mathf.Lerp(d, body, k) - 0.35f * k * (1f - k) * (p.y - floor > 0.5f ? 1f : 0f);
            }
            for (int i = 0; i < _pillars.Count; i++)
            {
                Vector3 c = _pillars[i];
                float ex = p.x - c.x, ez = p.z - c.z, wide = Wide(c, _waists[i], p.y);
                float far = wide - Mathf.Sqrt(ex * ex + ez * ez);
                if (far < d - 1f) continue;
                if (float.IsNaN(bumps)) bumps = bump();
                d = Mathf.Max(d, wide - bumps * 0.45f - Mathf.Sqrt(ex * ex + ez * ez));
            }
            return d;
        }

        /// <summary>How thick a column is at this height.</summary>
        static float Wide(Vector3 pillar, float waist, float y) => Mathf.Min(pillar.y * (1f + 0.045f * (y - waist) * (y - waist)), pillar.y + 5f);

        /// <summary>How far to the side of a tunnel's middle line this is, and how high its floor is there. The whole line at once: a slope goes on smoothly round a bend.</summary>
        static float Beside(Vector3[] way, Vector3 p, out float floor)
        {
            float best = float.MaxValue;
            floor = 0f;
            for (int i = 0; i + 1 < way.Length; i++)
            {
                float dx = way[i + 1].x - way[i].x, dz = way[i + 1].z - way[i].z;
                float t = Mathf.Clamp01(((p.x - way[i].x) * dx + (p.z - way[i].z) * dz) / Mathf.Max(1e-4f, dx * dx + dz * dz));
                float ex = p.x - way[i].x - dx * t, ez = p.z - way[i].z - dz * t, e = ex * ex + ez * ez;
                if (e >= best) continue;
                best = e;
                floor = Mathf.Lerp(way[i].y, way[i + 1].y, t);
            }
            return Mathf.Sqrt(best);
        }

        bool OnFloor(Vector3 p)
        {
            foreach (var h in _holes)
            {
                float reach = 1f + 0.5f / h.R.x, floor = h.A.y, far;
                if (h.Room) { float dx = (p.x - h.A.x) / h.R.x, dz = (p.z - h.A.z) / h.R.z; far = Mathf.Sqrt(dx * dx + dz * dz); }
                else far = Beside(h.Way, p, out floor) / h.R.x;
                if (far < reach && Mathf.Abs(p.y - floor) < 0.4f) return true;
            }
            return false;
        }

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 32767.5f - 1f;
            }
        }

        /// <summary>Smooth hills between -1 and 1.</summary>
        static float Noise(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = p.x - x, fy = p.y - y, fz = p.z - z;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy); fz = fz * fz * (3f - 2f * fz);
            float a = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx), Mathf.Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy);
            float b = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), Mathf.Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy);
            return Mathf.Lerp(a, b, fz);
        }

        /// <summary>Straight up from a spot in the air to the rock above.</summary>
        public float Ceiling(Vector3 from)
        {
            for (float y = 0f; y < 12f; y += 0.1f) if (Distance(from + Vector3.up * y) > 0f) return from.y + y;
            return from.y + 12f;
        }

        Vector3 Uphill(Vector3 p)
        {
            const float e = 0.12f;
            var g = new Vector3(Distance(p + Vector3.right * e) - Distance(p - Vector3.right * e), Distance(p + Vector3.up * e) - Distance(p - Vector3.up * e), Distance(p + Vector3.forward * e) - Distance(p - Vector3.forward * e));
            return g.sqrMagnitude > 1e-9f ? g.normalized : Vector3.up;
        }

        Color Lit(Vector3 p, Vector3 n)
        {
            Color c = Dark;
            foreach (var l in _lights)
            {
                Vector3 d = l.At - p;
                float far = d.magnitude;
                if (far > l.Range) continue;
                float fall = 1f - far / l.Range;
                c += l.Color * (fall * fall * Mathf.Clamp01(Vector3.Dot(d / Mathf.Max(far, 0.01f), n) * 0.7f + 0.3f) * 1.25f);
            }
            c *= 0.88f + 0.16f * Noise(p * 1.7f);
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
        }

        // ---------------------------------------------------------------- the surface

        /// <summary>One piece of rock (or floor), ready to become a mesh.</summary>
        public sealed class Part
        {
            public bool Floor;
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <summary>Everything between these corners, in pieces about <paramref name="chunk"/> cells wide.</summary>
        public List<Part> Dig(Vector3 min, Vector3 max, float cell, int chunk = 16)
        {
            var list = new List<Part>();
            int nx = Mathf.CeilToInt((max.x - min.x) / cell), nz = Mathf.CeilToInt((max.z - min.z) / cell);
            for (int z = 0; z < nz; z += chunk)
                for (int x = 0; x < nx; x += chunk) DigPiece(min, max, cell, x, z, chunk, list);
            if (_spikes.Count > 0) list.Add(Spikes());
            return list;
        }

        /// <summary>One piece of that, from this cell on. Pieces next to each other fit: they share the row of cells between them. Can be done on another thread.</summary>
        public void DigPiece(Vector3 min, Vector3 max, float cell, int fromX, int fromZ, int chunk, List<Part> into)
        {
            int allX = Mathf.CeilToInt((max.x - min.x) / cell), ny = Mathf.CeilToInt((max.y - min.y) / cell), allZ = Mathf.CeilToInt((max.z - min.z) / cell);
            int x0 = fromX > 0 ? fromX - 1 : 0, z0 = fromZ > 0 ? fromZ - 1 : 0;
            int nx = (fromX + chunk < allX ? fromX + chunk : allX) - x0, nz = (fromZ + chunk < allZ ? fromZ + chunk : allZ) - z0;
            Vector3 low = min + new Vector3(x0, 0, z0) * cell;
            Near(low, low + new Vector3(nx, ny, nz) * cell).DigBox(low, nx, ny, nz, cell, x0 > 0, z0 > 0, into);
        }

        void DigBox(Vector3 min, int nx, int ny, int nz, float cell, bool moreX, bool moreZ, List<Part> into)
        {
            if (_holes.Count == 0) return;
            int sx = nx + 1, sy = ny + 1;
            var v = new float[(nx + 1) * (ny + 1) * (nz + 1)];
            // Far from any rock face there's nothing to work out: one look at the middle of a block says so.
            const int block = 4;
            float half = block * 0.5f, safe = half * cell * 1.7321f + 2.1f;
            for (int bz = 0; bz <= nz; bz += block)
                for (int by = 0; by <= ny; by += block)
                    for (int bx = 0; bx <= nx; bx += block)
                    {
                        float mid = Distance(min + new Vector3(bx + half, by + half, bz + half) * cell);
                        bool all = mid > safe || mid < -safe;
                        for (int z = bz; z < bz + block && z <= nz; z++)
                            for (int y = by; y < by + block && y <= ny; y++)
                                for (int x = bx; x < bx + block && x <= nx; x++)
                                    v[x + sx * (y + sy * z)] = all ? mid : Distance(min + new Vector3(x, y, z) * cell);
                    }

            // One point in every cell the surface goes through, at the middle of where it crosses the cell's edges.
            var at = new int[nx * ny * nz];
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var corner = new float[8];
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        int inside = 0;
                        for (int i = 0; i < 8; i++)
                        {
                            corner[i] = v[x + (i & 1) + sx * (y + (i >> 1 & 1) + sy * (z + (i >> 2 & 1)))];
                            if (corner[i] < 0f) inside++;
                        }
                        int id = x + nx * (y + ny * z);
                        at[id] = -1;
                        if (inside == 0 || inside == 8) continue;
                        Vector3 sum = Vector3.zero;
                        int n = 0;
                        for (int i = 0; i < 8; i++)
                            for (int b = 1; b < 8; b <<= 1)
                            {
                                int j = i | b;
                                if (j == i || corner[i] < 0f == corner[j] < 0f) continue;
                                float t = corner[i] / (corner[i] - corner[j]);
                                sum += Vector3.Lerp(new Vector3(i & 1, i >> 1 & 1, i >> 2 & 1), new Vector3(j & 1, j >> 1 & 1, j >> 2 & 1), t);
                                n++;
                            }
                        Vector3 p = min + (new Vector3(x, y, z) + sum / n) * cell;
                        Vector3 up = Uphill(p);
                        // On sharp edges (floor meets wall) the average cuts the corner: pull it back onto the rock.
                        p -= up * Mathf.Clamp(Distance(p), -0.2f, 0.2f);
                        at[id] = points.Count;
                        points.Add(p);
                        normals.Add(-up);
                        colors.Add(Lit(p, -up));
                    }

            Part rockPart = null, floorPart = null;
            var quad = new int[4];
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        for (int axis = 0; axis < 3; axis++)
                        {
                            // The edge from this corner along an axis: if it goes through the surface, the four cells around it make a quad.
                            int ux = axis == 0 ? 1 : 0, uy = axis == 1 ? 1 : 0, uz = axis == 2 ? 1 : 0;
                            if ((axis != 0 || moreX) && x == 0 || axis != 1 && y == 0 || (axis != 2 || moreZ) && z == 0) continue;
                            float a = v[x + sx * (y + sy * z)], b = v[x + ux + sx * (y + uy + sy * (z + uz))];
                            if (a < 0f == b < 0f) continue;
                            for (int i = 0; i < 4; i++)
                            {
                                int o1 = i == 1 || i == 2 ? 1 : 0, o2 = i >= 2 ? 1 : 0;
                                int cx = x - (axis == 0 ? 0 : axis == 1 ? o2 : o1), cy = y - (axis == 1 ? 0 : axis == 2 ? o2 : o1), cz = z - (axis == 2 ? 0 : axis == 0 ? o2 : o1);
                                quad[i] = at[cx + nx * (cy + ny * cz)];
                            }
                            if (quad[0] < 0 || quad[1] < 0 || quad[2] < 0 || quad[3] < 0) continue;
                            Vector3 p0 = points[quad[0]], p1 = points[quad[1]], p2 = points[quad[2]], p3 = points[quad[3]];
                            Vector3 face = Vector3.Cross(p2 - p0, p3 - p1);
                            bool flip = a < 0f; // the quad looks along the axis; the air has to be in front of it
                            if (flip) face = -face;
                            face = face.normalized;
                            bool floor = face.y > 0.55f && OnFloor((p0 + p2) * 0.5f);
                            Part part = floor ? floorPart : rockPart;
                            if (part == null) { part = new Part { Floor = floor }; if (floor) floorPart = part; else rockPart = part; into.Add(part); }
                            int first = part.Points.Count;
                            float ax = Mathf.Abs(face.x), ay = Mathf.Abs(face.y), az = Mathf.Abs(face.z);
                            for (int i = 0; i < 4; i++)
                            {
                                Vector3 p = points[quad[i]];
                                part.Points.Add(p);
                                part.Normals.Add(Vector3.Lerp(normals[quad[i]], face, 0.7f).normalized); // a bit of an edge to every facet: rock, not dough
                                part.Colors.Add(colors[quad[i]]);
                                part.Uvs.Add(ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax >= az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                            }
                            if (flip) { part.Triangles.Add(first); part.Triangles.Add(first + 2); part.Triangles.Add(first + 1); part.Triangles.Add(first); part.Triangles.Add(first + 3); part.Triangles.Add(first + 2); }
                            else { part.Triangles.Add(first); part.Triangles.Add(first + 1); part.Triangles.Add(first + 2); part.Triangles.Add(first); part.Triangles.Add(first + 2); part.Triangles.Add(first + 3); }
                        }
        }

        public Part Spikes()
        {
            var part = new Part();
            const int sides = 7, rings = 4;
            for (int s = 0; s < _spikes.Count; s++)
            {
                Vector3 k = _spikes[s];
                bool hangs = k.y > 0f;
                float length = Mathf.Abs(k.y), wide = 0.12f + length * 0.2f;
                var from = new Vector3(k.x, _eyes[s], k.z);
                float root = from.y;
                if (hangs) root = Ceiling(from) + 0.35f; else while (root > from.y - 3f && Distance(new Vector3(k.x, root, k.z)) < 0f) root -= 0.05f;
                if (!hangs) root -= 0.15f;
                float dir = hangs ? -1f : 1f;
                System.Func<int, int, Vector3> at = (ring, side) =>
                {
                    float t = ring / (float)rings, a = side * Mathf.PI * 2f / sides + s;
                    float r = wide * (1f - t) * (1f - t * 0.45f) * (1f + 0.22f * Hash(side % sides, ring, s)) + 0.012f;
                    return new Vector3(k.x + Mathf.Cos(a) * r + t * t * 0.1f * Hash(s, 1, 1), root + dir * (t * (length + 0.35f)), k.z + Mathf.Sin(a) * r);
                };
                for (int ring = 0; ring < rings; ring++)
                    for (int side = 0; side < sides; side++)
                    {
                        var quad = new[] { at(ring, side), at(ring, side + 1), at(ring + 1, side + 1), at(ring + 1, side) };
                        float a = (side + 0.5f) * Mathf.PI * 2f / sides + s;
                        Vector3 n = new Vector3(Mathf.Cos(a), dir * 0.2f, Mathf.Sin(a)).normalized;
                        bool flip = Vector3.Dot(Vector3.Cross(quad[1] - quad[0], quad[2] - quad[0]), n) < 0f;
                        int first = part.Points.Count;
                        for (int i = 0; i < 4; i++)
                        {
                            part.Points.Add(quad[i]);
                            part.Normals.Add(n);
                            part.Colors.Add(Lit(quad[i], n));
                            part.Uvs.Add(new Vector2((side + (i == 1 || i == 2 ? 1 : 0)) * 0.3f, quad[i].y));
                        }
                        foreach (int i in flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) part.Triangles.Add(first + i);
                    }
            }
            return part;
        }

        /// <summary>Digs it and puts it in the world, solid and all.</summary>
        public void Build(Transform parent, Vector3 min, Vector3 max, float cell, string rock, string floor)
        {
            foreach (var p in Dig(min, max, cell)) Show(p, parent, rock, floor);
        }

        public static Mesh Pour(Part p)
        {
            var m = new Mesh { name = p.Floor ? "CaveFloor" : "CaveRock" };
            m.SetVertices(p.Points);
            m.SetNormals(p.Normals);
            m.SetUVs(0, p.Uvs);
            var small = new List<Color32>(p.Colors.Count);
            foreach (var c in p.Colors) small.Add(c);
            m.SetColors(small);
            m.SetTriangles(p.Triangles, 0);
            m.RecalculateBounds();
            return m;
        }

        public static GameObject Show(Part p, Transform parent, string rock, string floor) => Show(p, Pour(p), parent, rock, floor);
        public static GameObject Show(Part p, Mesh m, Transform parent, string rock, string floor, bool solid = true)
        {
            var go = new GameObject(m.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat(p.Floor ? floor : rock);
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = m;
            go.AddComponent<MeshGone>().Mesh = m;
            return go;
        }
    }

    /// <summary>Meshes made while playing have to be thrown away by hand.</summary>
    public class MeshGone : MonoBehaviour
    {
        public Mesh Mesh;
        void OnDestroy() { if (Mesh != null) Destroy(Mesh); }
    }
}
