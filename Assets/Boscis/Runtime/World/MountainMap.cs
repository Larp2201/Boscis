using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Lots of small coloured shapes in one mesh (fir trees, rocks): one draw call however many there are.</summary>
    public sealed class Bulk
    {
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<Color32> _c = new List<Color32>();
        readonly List<int> _t = new List<int>();
        public int Count => _v.Count;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 col, Color32? top = null)
        {
            int k = _v.Count;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            _v.Add(a); _v.Add(b); _v.Add(c);
            for (int i = 0; i < 3; i++) _n.Add(n);
            _c.Add(col); _c.Add(top ?? col); _c.Add(col);
            _t.Add(k); _t.Add(k + 1); _t.Add(k + 2);
        }

        /// <summary>A cone standing at a, open underneath; its tip can have another colour (snow).</summary>
        public void Cone(Vector3 a, float r, float high, int sides, Color32 col, Color32 tip, float turn = 0f)
        {
            Vector3 top = a + Vector3.up * high;
            for (int i = 0; i < sides; i++)
            {
                float p = (i + turn) * Mathf.PI * 2f / sides, q = (i + 1 + turn) * Mathf.PI * 2f / sides;
                Tri(a + new Vector3(Mathf.Cos(q) * r, 0, Mathf.Sin(q) * r), top, a + new Vector3(Mathf.Cos(p) * r, 0, Mathf.Sin(p) * r), col, tip);
            }
        }

        static readonly Color32 Pine = new Color32(34, 78, 54, 255), Pine2 = new Color32(28, 64, 48, 255), Snow = new Color32(236, 242, 250, 255), Bark = new Color32(84, 58, 40, 255), Stone = new Color32(112, 116, 126, 255);

        public void Fir(Vector3 at, float s, int seed)
        {
            Color32 g = seed % 2 == 0 ? Pine : Pine2;
            Cone(at + Vector3.down * 0.3f * s, 0.26f * s, 2.4f * s, 4, Bark, Bark);
            Cone(at + Vector3.up * 0.9f * s, 1.55f * s, 2.3f * s, 7, g, Snow, seed * 0.3f);
            Cone(at + Vector3.up * 2.2f * s, 1.2f * s, 2.0f * s, 7, g, Snow, seed * 0.7f);
            Cone(at + Vector3.up * 3.5f * s, 0.8f * s, 1.9f * s, 6, g, Snow, seed * 0.5f);
        }

        /// <summary>A rough lump of stone with snow on top.</summary>
        public void Rock(Vector3 at, float s, int seed)
        {
            const int N = 7;
            var rng = new System.Random(seed);
            var low = new Vector3[N]; var mid = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, r = s * (0.85f + (float)rng.NextDouble() * 0.4f), q = s * (0.55f + (float)rng.NextDouble() * 0.25f);
                low[i] = at + new Vector3(Mathf.Cos(a) * r, -0.4f * s, Mathf.Sin(a) * r);
                mid[i] = at + new Vector3(Mathf.Cos(a) * q, s * (0.55f + (float)rng.NextDouble() * 0.25f), Mathf.Sin(a) * q);
            }
            Vector3 top = at + Vector3.up * s * 0.95f;
            for (int i = 0; i < N; i++)
            {
                int j = (i + 1) % N;
                Tri(low[i], mid[i], mid[j], Stone); Tri(low[i], mid[j], low[j], Stone);
                Tri(mid[i], top, mid[j], Snow);
            }
        }

        public GameObject Done(Transform parent, string name, string mat = "White")
        {
            var m = new Mesh { name = name, indexFormat = _v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(_v); m.SetNormals(_n); m.SetColors(_c); m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            var go = new GameObject(name) { layer = Layers.World };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }

    /// <summary>
    /// A whole mountain to ski down: a gentle run, one with jumps and a steep one with moguls, a chairlift, and a village at the bottom.
    /// Far away from it (x = Endless.X) starts the run that never ends, which makes itself while you ski (<see cref="Endless"/>).
    /// </summary>
    public class MountainMap : GameMap
    {
        const float High0 = 230f, TopZ = -385f, EndZ = 330f;
        public static readonly Vector3 Top = new Vector3(0, High0 + 0.1f, -398f);
        public struct Gate { public Vector3 At; public Vector3 Way; public float Half; }
        public static readonly List<Gate> Gates = new List<Gate>();
        public static Endless Forever { get; private set; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The middle of a run at this z. 0 easy, 1 jumps, 2 steep.</summary>
        public static float Run(int which, float z)
        {
            float t = Mathf.Clamp01((z - TopZ) / (EndZ - TopZ)), bow = Mathf.Sin(t * Mathf.PI);
            return which == 0 ? -165f * bow + 34f * Mathf.Sin(t * 17f) * bow : which == 1 ? 26f * Mathf.Sin(t * 11f) * bow : 158f * bow - 18f * Mathf.Sin(t * 13f) * bow;
        }
        new static readonly float[] Wide = { 19f, 16f, 13f };

        /// <summary>How far from the nearest run (0 = on it).</summary>
        static float Off(float x, float z)
        {
            float best = 999f;
            for (int i = 0; i < 3; i++) best = Mathf.Min(best, Mathf.Abs(x - Run(i, z)) - Wide[i]);
            return Mathf.Max(0f, best);
        }

        public static float Snowline(float x, float z)
        {
            float t = Mathf.Clamp01((z - TopZ) / (EndZ - TopZ));
            float h = High0 * Mathf.Pow(1f - t, 1.22f);
            // The mountain falls away to both sides, and the top is round.
            float side = Mathf.Max(0f, Mathf.Abs(x) - 24f);
            h -= side * 0.10f * (1f - t) + Mathf.Max(0f, TopZ - 22f - z) * 0.9f;
            float off = Off(x, z), wild = Mathf.Clamp01(off / 14f) * Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1f - t) * 5f + 0.12f);
            h += wild * (3.2f + (Mathf.PerlinNoise(x * 0.024f + 31f, z * 0.024f + 7f) - 0.35f) * 17f + Mathf.PerlinNoise(x * 0.09f, z * 0.09f + 50f) * 2.4f);
            // Rollers on the easy one, moguls on the steep one
            float easy = Mathf.Clamp01(1.2f - Mathf.Abs(x - Run(0, z)) / Wide[0]), steep = Mathf.Clamp01(1.2f - Mathf.Abs(x - Run(2, z)) / Wide[2]), mid = Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1f - t) * 8f);
            h += easy * mid * 1.1f * Mathf.Sin(z * 0.085f) * (1f - steep);
            h += steep * mid * 0.42f * Mathf.Sin(z * 0.42f + Mathf.Sin(x * 0.35f) * 1.6f) * Mathf.Sin(x * 0.5f + z * 0.05f);
            // The far mountains that close the valley
            float edge = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - 275f, z - 415f));
            return h + edge * 1.3f + edge * edge * 0.004f;
        }

        protected override void BuildGeometry()
        {
            Id = "mountain";
            Gates.Clear();
            Sky = new Color(0.24f, 0.5f, 0.92f);
            Horizon = new Color(0.82f, 0.9f, 0.98f);
            SunAngles = new Vector3(34f, 40f, 0f);
            SunColor = new Color(1f, 0.95f, 0.86f);
            Ambient = new Color(0.62f, 0.68f, 0.8f);
            Clouds = 0.4f;
            Fog = true; FogColor = new Color(0.8f, 0.87f, 0.96f); FogStart = 160f; FogEnd = 640f;
            Far = 900f;
            FallY = -1e7f; // the run that never ends goes down for ever; Player/Skis.cs looks after falling
            Land(Snowline, -330, 330, -450, 474, 6f, "Snow", (x, z) => 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.05f + 3f, z * 0.05f + 8f) - 0.12f * Mathf.Clamp01(Mathf.Abs(Snowline(x + 4f, z) - Snowline(x - 4f, z)) * 0.08f));
            Fence(-322, 322, -446, 468, -60, 420);
            Forest();
            Marks();
            Kickers();
            Summit();
            Village();
            Chairlift();
            Forever = new GameObject("Endless").AddComponent<Endless>();
            Forever.transform.SetParent(Dynamic, false);
            Forever.Begin(Game.Instance != null ? Game.Instance.World.Seed : 1);

            Vector3 home = V(0, Snowline(0, 372f) + 0.1f, 372f);
            Spawn = new Pose(home, Quaternion.Euler(0, 180f, 0));
            for (int i = 0; i < 10; i++) RunnerSpawns.Add(V(-13f + i * 2.9f, Snowline(-13f + i * 2.9f, 366f) + 0.1f, 366f));
            MonsterSpawns.Add(V(20f, Snowline(20f, 360f), 360f));
            HillSpots.Add(home);
            ItemSpots.Add(home + V(4f, 0, 0)); ItemSpots.Add(home + V(-6f, 0, 2f));
            Centre = V(0, 0, 300f);
            Roam = new Bounds(V(0, Snowline(0, 372f), 376f), V(110f, 30f, 70f));
            PlaneRoom = 420f;
            High = 330f;
        }

        void Forest()
        {
            var rng = new System.Random(5);
            const float C = 82f;
            var bulk = new Dictionary<int, Bulk>();
            int put = 0;
            for (int i = 0; i < 2600 && put < 760; i++)
            {
                float x = (float)rng.NextDouble() * 600f - 300f, z = -350f + (float)rng.NextDouble() * 760f;
                float off = Off(x, z);
                if (off < 4.5f || off > 40f && rng.NextDouble() < 0.45 || z > 340f && Mathf.Abs(x) < 48f || Mathf.Abs(x - 62f) < 6f) continue;
                if (Mathf.PerlinNoise(x * 0.018f + 70f, z * 0.018f) < 0.33f) continue;
                float s = 1f + (float)rng.NextDouble() * 1.3f;
                Vector3 p = V(x, Snowline(x, z) - 0.15f, z);
                int key = Mathf.FloorToInt(x / C) * 100 + Mathf.FloorToInt(z / C);
                Bulk b;
                if (!bulk.TryGetValue(key, out b)) bulk[key] = b = new Bulk();
                bool rock = i % 11 == 0;
                if (rock) b.Rock(p, s * 1.4f, i); else b.Fir(p, s, i);
                put++;
                if (off > 30f) continue; // nobody gets that far into the wood at any speed
                Hit(Geo, p, rock ? s * 1.3f : 0.36f * s, rock ? s * 1.4f : 5f * s);
            }
            foreach (var b in bulk.Values) b.Done(Geo, "Forest");
        }

        /// <summary>Something to ski into.</summary>
        public static void Hit(Transform parent, Vector3 p, float r, float high)
        {
            var go = new GameObject("Hit") { layer = Layers.World };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p + Vector3.up * high * 0.5f;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = r; c.height = Mathf.Max(high, r * 2.1f);
            NoNav(go);
        }

        static void Pole(Mason m, Vector3 at, string col, float high = 1.9f)
        {
            m.Beam(col, at + Vector3.down * 0.3f, at + Vector3.up * high, 0.055f, false);
        }

        /// <summary>Gates to go through, and poles along the edges in the colour of the run.</summary>
        void Marks()
        {
            var m = new Mason(Geo, "Marks", Vector3.zero, 0f) { Grime = 0f };
            string[] col = { "Green", "Blue", "Black" };
            for (int i = 0; i < 3; i++)
            {
                for (float z = TopZ + 40f; z < EndZ - 10f; z += 26f)
                    foreach (int s in new[] { -1, 1 })
                    {
                        float x = Run(i, z) + s * (Wide[i] + 1f);
                        if (Off(x, z) < 0.5f) continue;
                        Vector3 p = V(x, Snowline(x, z), z);
                        Pole(m, p, col[i], 1.7f);
                        m.Box("NeonOrange", p.x - 0.05f, p.y + 1.5f, p.z - 0.05f, p.x + 0.05f, p.y + 1.72f, p.z + 0.05f, false, Mason.Side.None);
                    }
                int n = 0;
                for (float z = TopZ + 78f; z < EndZ - 24f; z += i == 0 ? 52f : 44f, n++)
                {
                    float x = Run(i, z) + (n % 2 == 0 ? 1f : -1f) * Wide[i] * 0.42f;
                    AddGate(m, V(x, Snowline(x, z), z), V(Run(i, z + 4f) - Run(i, z), 0, 4f).normalized, 2.6f, n % 2 == 0 ? "Red" : "Blue");
                }
            }
            m.Done(false);
        }

        void AddGate(Mason m, Vector3 at, Vector3 way, float half, string col)
        {
            Flags(m, at, way, half, col, Snowline);
            Gates.Add(new Gate { At = at, Way = way, Half = half });
        }

        /// <summary>Two flags to go between.</summary>
        public static void Flags(Mason m, Vector3 at, Vector3 way, float half, string col, System.Func<float, float, float> high)
        {
            Vector3 r = Vector3.Cross(Vector3.up, way);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 a = at + r * s * half, b = a + r * s * 0.8f;
                if (high != null) { a.y = high(a.x, a.z); b.y = high(b.x, b.z); }
                Pole(m, a, col); Pole(m, b, col);
                m.Quad(col, a + Vector3.up * 1.05f, a + Vector3.up * 1.8f, b + Vector3.up * 1.8f, b + Vector3.up * 1.05f, false);
                m.Quad(col, b + Vector3.up * 1.05f, b + Vector3.up * 1.8f, a + Vector3.up * 1.8f, a + Vector3.up * 1.05f, false);
            }
        }

        /// <summary>A ramp of snow. Its lip is where you take off.</summary>
        public static void Kicker(Mason m, Vector3 a, Vector3 way, float along, float half, float high, float drop)
        {
            Vector3 r = Vector3.Cross(Vector3.up, way).normalized * half, end = a + way * along + Vector3.down * drop, mid = Vector3.Lerp(a, end, 0.55f) + Vector3.up * high * 0.35f, lip = end + Vector3.up * high;
            a += Vector3.down * 0.25f;
            Vector3 deep = Vector3.down * 2.5f;
            m.Quad("Snow", a - r, mid - r, mid + r, a + r);
            m.Quad("Snow", mid - r, lip - r, lip + r, mid + r);
            m.Quad("Ice", lip - r, end - r + deep, end + r + deep, lip + r);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 q = r * s;
                if (s > 0) { m.Tri("Ice", a + q, mid + q, mid + q + deep * 0.6f); m.Quad("Ice", mid + q + deep * 0.6f, mid + q, lip + q, end + q + deep); }
                else { m.Tri("Ice", a + q, mid + q + deep * 0.6f, mid + q); m.Quad("Ice", mid + q, mid + q + deep * 0.6f, end + q + deep, lip + q); }
            }
            Vector3 up = Vector3.up * 0.03f, k = way * 0.35f;
            m.Quad("NeonOrange", lip - r - k + up - Vector3.up * 0.1f, lip - r + up, lip + r + up, lip + r - k + up - Vector3.up * 0.1f, false);
        }

        void Kickers()
        {
            var m = new Mason(Geo, "Kickers", Vector3.zero, 0f) { Grime = 0.3f };
            foreach (float t in new[] { 0.2f, 0.33f, 0.46f, 0.6f, 0.75f })
            {
                float z = Mathf.Lerp(TopZ, EndZ, t), x = Run(1, z);
                Vector3 a = V(x, Snowline(x, z), z), way = V(Run(1, z + 5f) - x, 0, 5f).normalized, b = a + way * 13f;
                Kicker(m, a, way, 13f, 5f, 3.1f, a.y - Snowline(b.x, b.z));
            }
            foreach (float t in new[] { 0.42f, 0.68f })
            {
                float z = Mathf.Lerp(TopZ, EndZ, t), x = Run(0, z) + 8f;
                Vector3 a = V(x, Snowline(x, z), z), way = V(Run(0, z + 5f) - Run(0, z), 0, 5f).normalized, b = a + way * 9f;
                Kicker(m, a, way, 9f, 3.4f, 1.7f, a.y - Snowline(b.x, b.z));
            }
            m.Done(false);
        }

        void Summit()
        {
            var m = new Mason(Geo, "Hut", V(-13f, Snowline(-13f, -402f) - 0.2f, -402f), 90f);
            m.Box("Plank", -3f, 0, 0, 3f, 2.6f, 4f);
            m.Gable("Snow", "Plank", -3.2f, 3.2f, -0.3f, 4.3f, 2.6f, 1.5f, 0.5f);
            m.Flat("Door", -0.5f, 0, 0.5f, 1.9f, -0.02f); m.Flat("PaneBlue", 1.2f, 1.1f, 2.4f, 1.9f, -0.02f); m.Flat("PaneBlue", -2.4f, 1.1f, -1.2f, 1.9f, -0.02f);
            m.Done(false);
            var g = new Mason(Geo, "StartGate", V(0, Snowline(0, TopZ + 4f), TopZ + 4f), 0f) { Grime = 0f };
            foreach (int s in new[] { -1, 1 }) g.Beam("Red", V(s * 7f, -0.5f, 0), V(s * 7f, 4.2f, 0), 0.35f, false);
            g.Box("Red", -7.2f, 3.9f, -0.2f, 7.2f, 5.1f, 0.2f, false, Mason.Side.None);
            for (int i = 0; i < 18; i++) g.Box(i % 2 == 0 ? "White" : "Black", -7.2f + i * 0.8f, 5.1f, -0.2f, -6.4f + i * 0.8f, 5.45f, 0.2f, false, Mason.Side.None);
            g.Done(false);
            Sign("MOUNT NOSE", V(0, Snowline(0, TopZ + 4f) + 4.5f, TopZ + 3.75f), 180f, 0.95f, Color.white);
            // Which way is which
            string[] name = { "EASY", "JUMPS", "STEEP" }; Color[] c = { new Color(0.3f, 0.9f, 0.35f), new Color(0.4f, 0.65f, 1f), Color.white };
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 9f, z = TopZ + 13f, h = Snowline(x, z);
                BoxAt("RunSign", V(x + 3f, h + 1.5f, z), V(2.2f, 0.7f, 0.1f), 0f, "Curtain", false, false);
                Deco("SignPost", V(x + 3f, h + 0.6f, z + 0.05f), V(0.1f, 1.8f, 0.1f), "Wood");
                Sign(name[i], V(x + 3f, h + 1.5f, z - 0.07f), 180f, 0.4f, c[i]);
            }
        }

        static readonly string[] Paints = { "HouseA", "HouseB", "HouseC", "RedSandstone", "Plank" };
        void Village()
        {
            for (int i = 0; i < 9; i++)
            {
                float a = (i - 4) * 0.33f, r = 44f + i % 2 * 9f;
                Vector3 p = V(Mathf.Sin(a) * r * 1.15f, 0, 352f + Mathf.Cos(a) * r);
                p.y = Snowline(p.x, p.z) - 0.3f;
                Chalet(p, Quaternion.LookRotation(V(p.x, 0, p.z - 355f)).eulerAngles.y, 3.4f + i % 3 * 0.6f, 5.2f, Paints[i % 5], i == 4);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = -21f + i * 6f;
                Vector3 p = V(x, Snowline(x, 384f), 384f);
                Prop("LampPost", p, 0f);
                Lamp(p + Vector3.up * 3f, new Color(1f, 0.8f, 0.5f), 8f, 1.1f);
            }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { float x = s * (6f + i * 5f); Prop("Bench", V(x, Snowline(x, 380f), 380f), 180f); }
            // The finish
            var g = new Mason(Geo, "FinishGate", V(0, Snowline(0, EndZ + 8f), EndZ + 8f), 0f) { Grime = 0f };
            foreach (int s in new[] { -1, 1 }) g.Beam("Blue", V(s * 12f, -0.5f, 0), V(s * 12f, 5f, 0), 0.4f, false);
            for (int i = 0; i < 24; i++) for (int k = 0; k < 2; k++) g.Box((i + k) % 2 == 0 ? "White" : "Black", -12f + i, 4.4f + k * 0.6f, -0.15f, -11f + i, 5f + k * 0.6f, 0.15f, false, Mason.Side.None);
            g.Done(false);
            // Press it and you're at the top again
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 at = V(s * 9f, Snowline(s * 9f, 356f), 356f);
                Deco("Post", at + V(0, 0.55f, 0), V(0.3f, 1.3f, 0.3f), "Metal");
                var b = WorldBoard.Create(new Pose(at + V(0, 1.25f, -0.2f), Quaternion.Euler(0, 180f, 0)), new Vector2(1.7f, 0.75f), "", false, Dynamic);
                b.AddButton("TO THE TOP", Vector2.zero, new Vector2(1.5f, 0.55f), () => Game.Instance.Player.ToTop());
            }
        }

        void Chalet(Vector3 p, float yaw, float w, float d, string paint, bool big)
        {
            if (big) { w += 3f; d += 2f; }
            float h = big ? 5.6f : 3.2f;
            var m = new Mason(Geo, "Chalet", p, yaw);
            m.Box("Limestone", -w, 0, 0, w, 1.1f, d);
            m.Box(paint, -w - 0.05f, 1.1f, -0.05f, w + 0.05f, h, d);
            m.Gable("Snow", paint, -w - 0.1f, w + 0.1f, -0.1f, d + 0.1f, h, w * 0.62f, 0.9f);
            m.Windows(-w + 0.4f, w - 0.4f, 1.1f, 2.1f, big ? 5 : 3, big ? 2 : 1, 0f, new Mason.Win { Wide = 0.9f, High = 1.0f, Sill = 0.7f, Frame = "White", Stone = "Plank", Lit = 2 }, (int)(p.x * 7f));
            m.Box("Plank", -w - 0.4f, 2.9f, -1.1f, w + 0.4f, 3.05f, 0f); // a balcony
            m.Box("Plank", -w - 0.4f, 3.05f, -1.12f, w + 0.4f, 3.75f, -1.04f);
            m.Box("Brick", w * 0.4f, h, d * 0.5f, w * 0.4f + 0.8f, h + w * 0.62f + 1.1f, d * 0.5f + 0.8f);
            m.Flat("Door", -0.5f, 0, 0.5f, 1.05f, -0.02f);
            m.Done();
        }

        void Chairlift()
        {
            const float X = 62f;
            var pts = new List<Vector3>();
            for (float z = 346f; z > -392f; z -= 62f) pts.Add(V(Mathf.Lerp(X, 12f, Mathf.Clamp01((-250f - z) / 140f)), 0, z));
            pts.Add(V(12f, 0, -396f));
            var m = new Mason(Geo, "Lift", Vector3.zero, 0f);
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i];
                p.y = Snowline(p.x, p.z);
                m.Beam("Metal", p + Vector3.down, p + Vector3.up * 8f, 0.4f, true);
                m.Beam("Metal", p + V(-2f, 8f, 0), p + V(2f, 8f, 0), 0.25f, false);
                pts[i] = p + Vector3.up * 8f;
            }
            for (int i = 0; i + 1 < pts.Count; i++) foreach (int s in new[] { -1, 1 }) m.Beam("Black", pts[i] + V(s * 1.9f, 0, 0), pts[i + 1] + V(s * 1.9f, 0, 0), 0.05f, false);
            m.Done(false);
            var c = new GameObject("Chairs").AddComponent<Chairs>();
            c.transform.SetParent(Dynamic, false);
            c.Line = pts.ToArray();
        }

        /// <summary>The chairs of the lift, round and round.</summary>
        sealed class Chairs : MonoBehaviour
        {
            public Vector3[] Line;
            readonly List<Transform> _all = new List<Transform>();
            float[] _at;
            void Start()
            {
                _at = new float[Line.Length];
                for (int i = 1; i < Line.Length; i++) _at[i] = _at[i - 1] + Vector3.Distance(Line[i], Line[i - 1]);
                for (int i = 0; i < 26; i++)
                {
                    var b = new GameObject("Chair").transform;
                    b.SetParent(transform, false);
                    Make.Box(b, "Bar", new Vector3(0, -0.9f, 0), new Vector3(0.06f, 1.8f, 0.06f), "Metal", 0f, false);
                    Make.Box(b, "Seat", new Vector3(0, -1.9f, 0.25f), new Vector3(1.5f, 0.08f, 0.5f), "Red", 0f, false);
                    Make.Box(b, "Back", new Vector3(0, -1.6f, 0f), new Vector3(1.5f, 0.6f, 0.07f), "Red", 0f, false);
                    foreach (var r in b.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _all.Add(b);
                }
            }
            void Update()
            {
                float all = _at[_at.Length - 1] * 2f;
                for (int i = 0; i < _all.Count; i++)
                {
                    float s = Mathf.Repeat(Time.time * 3.2f + i * all / _all.Count, all);
                    bool down = s > all / 2;
                    if (down) s = all - s;
                    int k = 0;
                    while (k < _at.Length - 2 && _at[k + 1] < s) k++;
                    Vector3 a = Line[k], b = Line[k + 1], d = (b - a) * (down ? -1f : 1f);
                    d.y = 0;
                    _all[i].SetPositionAndRotation(Vector3.Lerp(a, b, (s - _at[k]) / Mathf.Max(0.1f, _at[k + 1] - _at[k])) + new Vector3(down ? -1.9f : 1.9f, 0, 0), Quaternion.LookRotation(d));
                }
            }
        }
    }

    /// <summary>
    /// The run that never ends. Every machine works out the same one from the seed, a piece at a time, a bit ahead of whoever skis there:
    /// nothing about it has to be sent.
    /// </summary>
    public class Endless : MonoBehaviour
    {
        public const float X = 3000f, Long = 64f;
        const int Ahead = 7, Back = 1;
        int _seed;
        readonly float[] _p = new float[8];
        readonly Dictionary<int, GameObject> _pieces = new Dictionary<int, GameObject>();
        public struct Thing { public float S, U, R; public int Kind; } // 0 fir, 1 rock, 2 ramp, 3 gate, 4 snowman, 5 log

        public void Begin(int seed)
        {
            _seed = seed;
            var rng = new System.Random(seed * 31 + 7);
            for (int i = 0; i < _p.Length; i++) _p[i] = (float)rng.NextDouble() * 6.283f;
            for (int k = -1; k < 3; k++) Lay(k);
        }

        /// <summary>The middle of the run, so many metres along (measured along Z).</summary>
        public Vector3 Mid(float s)
        {
            float go = Mathf.Clamp01(s / 90f);
            float x = X + go * (62f * (Mathf.Sin(s * 0.0043f + _p[0]) - Mathf.Sin(_p[0])) + 21f * (Mathf.Sin(s * 0.0137f + _p[1]) - Mathf.Sin(_p[1])) + 4.2f * Mathf.Sin(s * 0.033f + _p[2]));
            float y = 400f - s * 0.33f + go * (13f * Mathf.Sin(s * 0.0063f + _p[3]) + 4.6f * Mathf.Sin(s * 0.0215f + _p[4]));
            return new Vector3(x, y, s);
        }
        public float Half(float s) => 11.5f + 3.5f * Mathf.Sin(s * 0.011f + _p[5]);
        public Vector3 Way(float s) => (Mid(s + 2f) - Mid(s - 2f)).normalized;

        /// <summary>The snow at u metres right of the middle.</summary>
        public Vector3 At(float s, float u)
        {
            Vector3 m = Mid(s);
            float w = Half(s), over = Mathf.Max(0f, Mathf.Abs(u) - w);
            float h = u * u * 0.004f + over * 0.55f + over * over * 0.016f + Mathf.PerlinNoise(s * 0.07f + 40f, u * 0.09f + _p[6]) * Mathf.Min(3f, over * 0.25f);
            return new Vector3(m.x + u, m.y + h, s);
        }

        /// <summary>What stands on this piece.</summary>
        public List<Thing> Things(int k)
        {
            var all = new List<Thing>();
            if (k < 1) return all;
            var rng = new System.Random(_seed ^ k * 7919);
            float s0 = k * Long, hard = Mathf.Clamp01(k / 40f);
            int what = rng.Next(5);
            if (what == 0) all.Add(new Thing { Kind = 2, S = s0 + 22f, U = ((float)rng.NextDouble() - 0.5f) * 9f, R = 4f });
            else if (what == 1) all.Add(new Thing { Kind = 2, S = s0 + 30f, U = 0f, R = 7f });
            else
            {
                int n = 1 + rng.Next(2 + Mathf.RoundToInt(hard * 3f));
                for (int i = 0; i < n; i++)
                {
                    float s = s0 + 8f + (i + 0.5f) * 48f / n, w = Half(s);
                    int kind = new[] { 0, 0, 1, 1, 4, 5 }[rng.Next(6)];
                    all.Add(new Thing { Kind = kind, S = s, U = ((float)rng.NextDouble() * 2f - 1f) * w * 0.85f, R = kind == 1 ? 0.9f + (float)rng.NextDouble() : kind == 0 ? 0.9f + (float)rng.NextDouble() * 0.6f : 1f });
                }
            }
            if (k % 2 == 0) all.Add(new Thing { Kind = 3, S = s0 + 56f, U = ((float)rng.NextDouble() * 2f - 1f) * Half(s0 + 56f) * 0.55f, R = 2.6f });
            return all;
        }

        void Lay(int k)
        {
            if (_pieces.ContainsKey(k)) return;
            var go = new GameObject("Run " + k);
            go.transform.SetParent(transform, false);
            _pieces[k] = go;
            const int Rows = 12;
            float[] us = { -70f, -46f, -31f, -22f, -16f, -11f, -5.5f, 0, 5.5f, 11f, 16f, 22f, 31f, 46f, 70f };
            var v = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); var n = new List<Vector3>();
            for (int r = 0; r <= Rows; r++)
                for (int i = 0; i < us.Length; i++)
                {
                    float s = (k + r / (float)Rows) * Long, u = us[i];
                    v.Add(At(s, u));
                    n.Add(Vector3.Cross(At(s + 1f, u) - At(s - 1f, u), At(s, u + 1f) - At(s, u - 1f)).normalized);
                    byte g = (byte)(Mathf.Abs(u) > Half(s) + 1f ? 224 : 250);
                    c.Add(new Color32(g, g, 255, 255));
                    if (r == Rows || i == us.Length - 1) continue;
                    int a = r * us.Length + i, b = a + us.Length;
                    t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
                }
            var m = new Mesh { name = "Run" };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            var land = new GameObject("Snow") { layer = Layers.World };
            land.transform.SetParent(go.transform, false);
            land.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = land.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Palette.Mat("Snow");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            land.AddComponent<MeshCollider>().sharedMesh = m;

            var rng = new System.Random(_seed + k * 131);
            var wood = new Bulk();
            for (int i = 0; i < 26; i++)
            {
                float s = (k + (float)rng.NextDouble()) * Long, over = 4f + Mathf.Pow((float)rng.NextDouble(), 1.4f) * 44f, u = (rng.Next(2) == 0 ? -1f : 1f) * (Half(s) + over);
                float size = 1f + (float)rng.NextDouble() * 1.4f;
                Vector3 p = At(s, u) + Vector3.down * 0.2f;
                if (i % 9 == 8) wood.Rock(p, size * 1.5f, i + k); else wood.Fir(p, size, i + k);
                if (over < 16f) MountainMap.Hit(go.transform, p, 0.4f * size, 5f * size);
            }
            var marks = new Mason(go.transform, "Marks", Vector3.zero, 0f) { Grime = 0f };
            foreach (var o in Things(k))
            {
                Vector3 p = At(o.S, o.U), way = Way(o.S);
                Vector3 flat = new Vector3(way.x, 0, way.z).normalized;
                if (o.Kind == 0) { wood.Fir(p, o.R, k); MountainMap.Hit(go.transform, p, 0.4f * o.R, 5f * o.R); }
                else if (o.Kind == 1) { wood.Rock(p, o.R, k * 3); MountainMap.Hit(go.transform, p, o.R * 0.85f, o.R * 1.8f); }
                else if (o.Kind == 2) { Vector3 e = p + flat * 12f; MountainMap.Kicker(marks, p, flat, 12f, o.R, 2.8f, p.y - At(e.z, e.x - Mid(e.z).x).y); }
                else if (o.Kind == 3) MountainMap.Flags(marks, p, flat, o.R, k % 4 == 0 ? "Red" : "Blue", null);
                else if (o.Kind == 4) Snowman(go.transform, p, flat);
                else
                {
                    Vector3 r = Vector3.Cross(Vector3.up, flat) * 2.6f;
                    marks.Beam("Bark", p - r + Vector3.up * 0.35f, p + r + Vector3.up * 0.35f, 0.7f);
                    marks.Beam("Snow", p - r * 0.9f + Vector3.up * 0.72f, p + r * 0.9f + Vector3.up * 0.72f, 0.3f, false);
                }
            }
            for (int i = 0; i < 4; i++) foreach (int side in new[] { -1, 1 })
            {
                float s = (k + (i + 0.5f) / 4f) * Long;
                Vector3 p = At(s, side * (Half(s) + 0.8f));
                marks.Beam("NeonOrange", p + Vector3.down * 0.3f, p + Vector3.up * 1.4f, 0.07f, false);
            }
            wood.Done(go.transform, "Wood");
            marks.Done(false);
        }

        static void Snowman(Transform on, Vector3 p, Vector3 way)
        {
            var t = new GameObject("Snowman").transform;
            t.SetParent(on, false);
            t.localPosition = p;
            t.localRotation = Quaternion.LookRotation(-way);
            float[] y = { 0.45f, 1.2f, 1.75f }, r = { 1.25f, 0.9f, 0.62f };
            for (int i = 0; i < 3; i++) Make.Shape(PrimitiveType.Sphere, t, "Ball", new Vector3(0, y[i], 0), Vector3.one * r[i], "White");
            foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, t, "Eye", new Vector3(s * 0.12f, 1.84f, 0.27f), Vector3.one * 0.08f, "Black");
            var nose = Make.Shape(PrimitiveType.Capsule, t, "Nose", new Vector3(0, 1.6f, 0.36f), new Vector3(0.14f, 0.2f, 0.14f), "Orange").transform; // a proboscis snowman
            nose.localRotation = Quaternion.Euler(20f, 0, 0);
            MountainMap.Hit(on, p, 0.55f, 2f);
        }

        void Update()
        {
            var rig = Game.Instance != null ? Game.Instance.Player : null;
            if (rig == null || rig.HeadPosition.x < X - 1200f) return;
            int k = Mathf.FloorToInt(rig.HeadPosition.z / Long);
            // One piece in a frame, the nearest first.
            for (int i = -Back; i <= Ahead; i++) if (k + i >= -1 && !_pieces.ContainsKey(k + i)) { Lay(k + i); break; }
            int gone = int.MinValue;
            foreach (var p in _pieces.Keys) if (p < k - Back - 1 || p > k + Ahead + 2) { gone = p; break; }
            if (gone == int.MinValue) return;
            foreach (var f in _pieces[gone].GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && (f.name == "Snow" || f.name == "Wood" || f.transform.parent != null && f.transform.parent.name == "Marks")) Destroy(f.sharedMesh);
            Destroy(_pieces[gone]);
            _pieces.Remove(gone);
        }
        /// <summary>It has to be there before you are.</summary>
        public void Ready(float s) { int k = Mathf.FloorToInt(s / Long); for (int i = -1; i <= 2; i++) if (k + i >= -1) Lay(k + i); Physics.SyncTransforms(); }
    }
}
