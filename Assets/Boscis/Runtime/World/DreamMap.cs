using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace Boscis
{
    /// <summary>
    /// Dream Core: hills that are too green under a sky that's too blue, a white picket fence, and little white houses with nobody in them.
    /// All of them are safe at night (BackroomsMode). One, never the same, has stairs down to a cellar, and down there is the door.
    /// </summary>
    public class DreamMap : LevelMap
    {
        const float Half = 64f, Step = 2f;
        /// <summary>Where the houses stand (x, z) and which way their door looks. Across a hole in the ground: odd and even metres, the ground is cut along them.</summary>
        static readonly Vector3[] Plots =
        {
            V(5, -20, 180), V(-21, -12, 180), V(30, -13, 270), V(-44, 5, 90), V(-9, 10, 180), V(17, 14, 180), V(45, 16, 180),
            V(-31, 30, 180), V(3, 36, 180), V(34, 41, 270), V(-13, 54, 180), V(-50, 45, 90)
        };
        const int FirstCellar = 3; // never one of those you see first

        /// <summary>The houses: the middle of the floor, and the way the door looks.</summary>
        public static readonly List<Pose> Homes = new List<Pose>();
        public static int Cellar { get; private set; }

        /// <summary>Is this in one of the houses (or in the cellar)?</summary>
        public static bool Inside(Vector3 p) => HomeOf(p) >= 0;
        public static int HomeOf(Vector3 p)
        {
            for (int i = 0; i < Homes.Count; i++)
            {
                Vector3 q = Quaternion.Inverse(Homes[i].rotation) * (p - Homes[i].position);
                if (Mathf.Abs(q.x) < 3.2f && Mathf.Abs(q.z) < 3.95f && q.y > -3.6f && q.y < 3.2f) return i;
            }
            return -1;
        }
        /// <summary>In front of the door of a house.</summary>
        public static Vector3 Doorstep(int i) => Homes[i].position + Homes[i].rotation * V(0, -0.1f, 6.2f);

        static float Raw(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half, away = Mathf.Clamp01(edge / 60f);
            return (Mathf.PerlinNoise(x * 0.021f + 17.3f, z * 0.021f + 4.1f) - 0.5f) * 12f + (Mathf.PerlinNoise(x * 0.055f + 3f, z * 0.055f + 9f) - 0.5f) * 2.2f + away * away * 9f;
        }
        static float Up(float x, float z)
        {
            float h = Raw(x, z);
            foreach (var p in Plots)
            {
                float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.y) * (z - p.y));
                if (d < 15f) h = Mathf.Lerp(Raw(p.x, p.y), h, Mathf.SmoothStep(0f, 1f, (d - 6.6f) / 8f));
            }
            return h;
        }
        /// <summary>The ground as it's drawn: straight between its corners.</summary>
        static float Drawn(float x, float z)
        {
            float x0 = Mathf.Floor(x / Step) * Step, z0 = Mathf.Floor(z / Step) * Step, u = (x - x0) / Step, w = (z - z0) / Step;
            float a = Up(x0, z0), b = Up(x0 + Step, z0), e = Up(x0, z0 + Step), f = Up(x0 + Step, z0 + Step);
            // The same two triangles GameMap.Land makes.
            if ((Mathf.RoundToInt((x0 + z0) / Step) & 1) == 0) return w > u ? a + (f - e) * u + (e - a) * w : a + (b - a) * u + (f - b) * w;
            return u + w < 1f ? a + (b - a) * u + (e - a) * w : f + (e - f) * (1f - u) + (b - f) * (1f - w);
        }
        static Vector3 On(float x, float z, float up = 0f) => V(x, Drawn(x, z) + up, z);

        protected override void BuildGeometry()
        {
            Air("backrooms_dream", new Color(0.09f, 0.36f, 0.95f), new Color(0.74f, 0.80f, 0.90f), new Color(0.62f, 0.82f, 1f), 70f, 330f, 1.25f);
            Indoors = false; Horizon = new Color(0.66f, 0.87f, 1f); Below = new Color(0.36f, 0.70f, 0.22f); Clouds = 0.62f; SunAngles = new Vector3(44f, 32f, 0); SunColor = new Color(1f, 0.96f, 0.82f);
            Far = 420f; Blades = 0.75f; Lush = true;

            int seed = Game.Instance != null ? Game.Instance.World.Seed : 5;
            Cellar = FirstCellar + (seed & 0x7fffffff) % (Plots.Length - FirstCellar);
            var c = Plots[Cellar];
            bool turned = Mathf.Abs(Mathf.Sin(c.z * Mathf.Deg2Rad)) > 0.5f;
            float hx = turned ? 4f : 3f, hz = turned ? 3f : 4f;
            Land(Up, -130, 130, -130, 130, Step, "DreamGrass", (x, z) => 0.80f + 0.20f * Mathf.PerlinNoise(x * 0.06f, z * 0.06f), (x, z) => Mathf.Abs(x - c.x) < hx && Mathf.Abs(z - c.y) < hz);

            Homes.Clear(); Horns.Clear();
            for (int i = 0; i < Plots.Length; i++) House(i);
            Paths();
            Fences();
            Odd();
            // More of them, further than you can go.
            foreach (var p in new[] { V(-92, 40, 160), V(-84, -30, 60), V(96, 8, 250), V(88, 62, 200), V(58, 96, 190), V(8, 100, 180), V(-46, 104, 170), V(104, -46, 290), V(-108, 84, 140), V(24, 122, 180) })
                NoNav(Prop("DreamHouse", V(p.x, Raw(p.x, p.y) - 0.1f, p.y), p.z, false));
            NoNav(Prop("OldWaterTower", V(-86f, Raw(-86f, 78f) - 0.4f, 78f), 30f, false)); NoNav(Prop("OldWaterTower", V(92f, Raw(92f, 104f) - 0.4f, 104f), 10f, false));
            foreach (var p in new[] { V(10.5f, -42, 0), V(-14, -28, 30), V(24, 1, 70), V(-27, 9, 10), V(9, 27, 50), V(-34, 47, 0), V(50, 34, 20) }) { NoNav(Prop("HornPole", On(p.x, p.y), p.z)); Horns.Add(On(p.x, p.y, 5.9f)); }

            Spawn = new Pose(On(0, -53f, 0.1f), Quaternion.identity);
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(On((k % 4 - 1.5f) * 1.6f, -54f + k / 4 * 1.6f, 0.1f));
            foreach (var p in new[] { V(-56, -24, 0), V(56, -36, 0), V(57, 54, 0), V(18, 58, 0), V(-32, 58, 0) }) MonsterSpawns.Add(On(p.x, p.y, 0.1f));
            for (int i = 0; i < Plots.Length; i++) { Vector3 d = Doorstep(i); HillSpots.Add(On(d.x, d.z, 0.1f)); }
            foreach (int i in new[] { 1, 2, 4, 6, 7, 9, 11 }) ItemSpots.Add(Homes[i].position + Homes[i].rotation * V(-2.2f, 0.1f, -2.6f));
            foreach (var p in new[] { V(-38, -20, 0), V(16, -4, 0), V(52, 2, 0), V(-20, 42, 0), V(22, 30, 0) }) ItemSpots.Add(On(p.x, p.y, 0.1f));
            Roam = new Bounds(V(0, 0, 0), V(Half * 2f, 34f, Half * 2f)); RoamDetail = 0.2f;
            Centre = On(0, 0);
        }
        /// <summary>The loudspeakers.</summary>
        public static readonly List<Vector3> Horns = new List<Vector3>();

        void House(int i)
        {
            var p = Plots[i];
            float y = Raw(p.x, p.y);
            var q = Quaternion.Euler(0, p.z, 0);
            Vector3 at = V(p.x, y, p.y), floor = at + V(0, 0.25f, 0);
            Homes.Add(new Pose(floor, q));
            System.Func<float, float, Vector3> f = (u, w) => floor + q * V(u, 0, w);
            Prop(i == Cellar ? "DreamCellar" : "DreamHouse", at, p.z);
            SwingDoor.Hang(Dynamic, "RoomDoor", at + q * V(-0.54f, 0.255f, 3.93f), p.z + 90f, 84f, 1.18f, 1.035f);
            Lamp(floor + V(0, 2.05f, 0), new Color(1f, 0.82f, 0.56f), 8.5f, 2.4f);
            if (i == Cellar) Debug.Log($"[Boscis] the cellar is under house {i} at {floor}");
            // Somebody furnished them, but not to live in.
            System.Action<string, float, float, float> put = (m, u, w, yaw) => NoNav(Prop(m, f(u, w), p.z + yaw));
            if (i == Cellar)
            {
                Exit = new Pose(floor + q * V(-0.6f, -3.1f, 3.62f), q * Quaternion.Euler(0, 180f, 0));
                Lamp(floor + q * V(-0.4f, -0.75f, 0.4f), new Color(1f, 0.76f, 0.48f), 10f, 2.6f);
                put("KitWingChair", 2.2f, -2.9f, 40f);
                foreach (var b in new[] { V(2.4f, -3.1f, 1.5f), V(2.3f, -3.1f, 2.6f) }) NoNav(Prop("KitBarrel", floor + q * b, 20f));
                NoNav(Prop("KitShelf", floor + q * V(1.6f, -3.1f, -3.3f), p.z));
                return;
            }
            switch (i % 6)
            {
                case 0: put("KitSmallTelly", 0f, -3.1f, 0f); put("KitArmchair", 0f, -0.6f, 180f); break;
                case 1: put("Piano", -2.4f, -0.4f, 90f); put("KitTallClock", 2.6f, -3.3f, 0f); break;
                case 2: put("KitBed", -2.3f, -2.3f, 0f); put("Nightstand", -1.3f, -3.3f, 0f); break;
                case 3: put("KitchenTable", 0f, -1.4f, 0f); put("KitCake", 0f, -1.4f, 0f); foreach (int s in new[] { -1, 1 }) put("KitchenChair", s * 1.15f, -1.4f, s * -90f); break;
                case 4: put("Bathtub", 0.6f, -3.4f, 0f); put("KitPlant", 2.5f, -3.2f, 0f); break;
                case 5: put("KitTallClock", -2.6f, -3.3f, 0f); put("KitTallClock", 0f, -3.3f, 0f); put("KitTallClock", 2.6f, -3.3f, 0f); break;
            }
        }

        /// <summary>Two pale tracks for every way: grass doesn't grow where somebody used to drive.</summary>
        void Paths()
        {
            Way(V(0, -56, 0), V(0, -44, 0), V(-2, -34, 0), V(-4, -26, 0), V(-6, -10, 0), V(2, 0, 0), V(8, 4, 0), V(6, 20, 0), V(-4, 26, 0), V(-6, 44, 0), V(-13, 46, 0));
            Way(V(-6, -10, 0), V(-14, -2, 0), V(-32, 5, 0), V(-37, 5, 0)); Way(V(2, 0, 0), V(16, -6, 0), V(23, -13, 0)); Way(V(8, 4, 0), V(17, 5, 0), V(34, 6, 0), V(45, 8, 0));
            Way(V(-4, 26, 0), V(-18, 20, 0), V(-31, 22, 0)); Way(V(6, 20, 0), V(16, 26, 0), V(26, 40, 0)); Way(V(-18, 20, 0), V(-40, 34, 0), V(-43, 45, 0));
        }
        void Way(params Vector3[] on)
        {
            // Rounded where it bends.
            var line = new List<Vector2>();
            for (int k = 0; k + 1 < on.Length; k++)
            {
                Vector2 a = on[Mathf.Max(0, k - 1)], b = on[k], c = on[k + 1], d = on[Mathf.Min(on.Length - 1, k + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt((c - b).magnitude));
                for (int i = k == 0 ? 0 : 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    line.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            }
            // No bend so tight that the inner track trips over itself.
            for (int turn = 0; turn < 40; turn++)
                for (int i = 1; i + 1 < line.Count; i++) line[i] = line[i] * 0.5f + (line[i - 1] + line[i + 1]) * 0.25f;
            foreach (float off in new[] { -0.75f, 0.75f })
            {
                var v = new List<Vector3>();
                var tri = new List<int>();
                for (int i = 0; i < line.Count; i++)
                {
                    Vector2 dir = (line[Mathf.Min(line.Count - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized, side = new Vector2(dir.y, -dir.x);
                    float wide = 0.27f + 0.045f * Mathf.Sin(i * 0.9f + off * 3f);
                    Vector2 l = line[i] + side * (off - wide), r = line[i] + side * (off + wide);
                    v.Add(On(l.x, l.y, 0.04f)); v.Add(On(r.x, r.y, 0.04f));
                    if (i == 0) continue;
                    int q = i * 2;
                    tri.AddRange(new[] { q - 2, q, q + 1, q - 2, q + 1, q - 1 });
                }
                NoNav(Piece("Track", v, tri, "Sand", false));
            }
        }

        void Fences()
        {
            // The one in front of you, with a gate that's open.
            for (float x = -36f; x < 36f; x += 2.4f)
            {
                if (Mathf.Abs(x + 1.2f) < 1.6f) continue;
                Picket(x, -46f + 1.6f * Mathf.Sin(x * 0.09f), x + 2.4f, -46f + 1.6f * Mathf.Sin((x + 2.4f) * 0.09f), true);
            }
            // And all the way round, because it has to end somewhere.
            for (float t = -Half; t < Half - 0.1f; t += 2.4f)
            {
                float u = Mathf.Min(Half, t + 2.4f);
                Picket(t, -Half, u, -Half, false); Picket(t, Half, u, Half, false); Picket(-Half, t, -Half, u, false); Picket(Half, t, Half, u, false);
            }
            Fence(-Half + 0.3f, Half - 0.3f, -Half + 0.3f, Half - 0.3f, -20f, 60f);
        }
        void Picket(float x0, float z0, float x1, float z1, bool solid)
        {
            Vector3 a = On(x0, z0), b = On(x1, z1), d = b - a;
            var p = Prop("PicketFence", (a + b) * 0.5f - V(0, 0.05f, 0), 0f, solid);
            p.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up), Vector3.up);
            p.transform.localRotation = Quaternion.AngleAxis(Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, Vector3.Cross(V(d.x, 0, d.z), Vector3.up).normalized) * p.transform.localRotation;
            NoNav(p);
        }

        /// <summary>Things that shouldn't be standing in a field.</summary>
        void Odd()
        {
            System.Action<string, float, float, float, float> put = (m, x, z, yaw, k) => { var g = Prop(m, On(x, z, -0.04f), yaw); if (k != 1f) g.transform.localScale = Vector3.one * k; NoNav(g); };
            put("KitSmallTelly", 14f, -31f, 200f, 1f); put("KitArmchair", 13.2f, -33.6f, 20f, 1f);
            put("Duck", -46f, -26f, 130f, 15f);
            put("DoorFrame", 31f, 3f, 160f, 1f);
            put("Bathtub", -35f, -9f, 60f, 1f);
            put("Piano", 53f, -14f, 220f, 1f);
            put("KitBed", 24f, 27f, 250f, 1f); put("FloorLamp", 25.2f, 25.6f, 0f, 1f);
            put("Slide", -20f, 34f, 160f, 1f);
            put("KitTallClock", -52f, 24f, 90f, 1f);
            put("PlayTree", 52f, 50f, 0f, 1f);
            put("SchoolDesk", 12f, 47f, 180f, 1f); put("SchoolDesk", 14f, 47.4f, 176f, 1f); put("Chalkboard", 13f, 51f, 180f, 1f);
        }
    }

    /// <summary>
    /// The car park under nowhere: two floors, a ramp, concrete pillars, tubes that buzz and cars nobody came back for.
    /// Two car batteries are lying about; the door's upstairs in the far corner.
    /// </summary>
    public class GarageMap : LevelMap
    {
        const float X = 41f, Z = 32f, H = 3.1f, F = 3.5f, Bay = 2.9f;
        static readonly Color[] Paints = { new Color(0.62f, 0.10f, 0.09f), new Color(0.12f, 0.24f, 0.55f), new Color(0.80f, 0.80f, 0.78f), new Color(0.09f, 0.09f, 0.10f), new Color(0.16f, 0.36f, 0.24f), new Color(0.72f, 0.60f, 0.36f), new Color(0.42f, 0.45f, 0.48f) };
        /// <summary>The middle of every row of bays, and which way its cars look.</summary>
        static readonly Vector2[] Rows = { new Vector2(-29.4f, 0), new Vector2(-18.6f, 180), new Vector2(-13.4f, 0), new Vector2(-2.6f, 180), new Vector2(2.6f, 0), new Vector2(13.4f, 180), new Vector2(18.6f, 0), new Vector2(29.4f, 180) };
        static readonly float[] Aisles = { -24f, -8f, 8f, 24f };

        protected override void BuildGeometry()
        {
            Air("backrooms_garage", new Color(0.10f, 0.12f, 0.12f), new Color(0.50f, 0.55f, 0.53f), new Color(0.20f, 0.24f, 0.23f), 9f, 60f, 0.12f);
            var rng = new Rng(77);
            Box("Floor", V(-X, -0.3f, -Z), V(X, 0, Z), "Concrete");
            // The floor upstairs, with a hole for the ramp, and the roof.
            const float R = 3.6f, A = -12f, B = 12f;
            Box("Slab", V(-X, H, -Z), V(X, F, A), "Concrete"); Box("Slab", V(-X, H, B), V(X, F, Z), "Concrete"); Box("Slab", V(-X, H, A), V(-R, F, B), "Concrete"); Box("Slab", V(R, H, A), V(X, F, B), "Concrete");
            NoNav(Box("Roof", V(-X, F + H, -Z), V(X, F + H + 0.3f, Z), "Concrete"));
            Ramp(V(0, 0, A - 0.02f), V(0, F, B), R * 2f, "Asphalt");
            foreach (int s in new[] { -1, 1 })
            {
                NoNav(Box("RampWall", V(s * (R + 0.12f) - 0.12f, 0, A), V(s * (R + 0.12f) + 0.12f, F + 1f, B), "Concrete", false));
                Deco("Stripe", V(s * (R + 0.12f), F + 1.01f, 0), V(0.25f, 0.03f, B - A), "LineYellow");
                NoNav(Prop("ParkMirror", V(s * (R + 0.26f), 2.2f, A + 0.5f), s * 90f, false));
            }
            NoNav(Box("Parapet", V(-R, F, A - 0.24f), V(R, F + 1f, A), "Concrete", false)); Deco("Stripe", V(0, F + 1.01f, A - 0.12f), V(R * 2f + 0.5f, 0.03f, 0.25f), "LineYellow");
            for (float z = A + 1.5f; z < B; z += 3f) Deco("Grip", V(0, (z - A) / (B - A) * F + 0.012f, z), V(R * 1.8f, 0.02f, 0.10f), "LineWhite");
            foreach (int s in new[] { -1, 1 }) { WallX("Outer", s * Z, -X, X, F + H, "Concrete"); WallZ("Outer", s * X, -Z, Z, F + H, "Concrete"); }

            int nr = 0;
            foreach (int floor in new[] { 0, 1 })
            {
                float y = floor * F;
                // A green or an orange line round the walls: that's how you know where you are.
                string dye = floor == 0 ? "PipeGreen" : "NeonOrange";
                foreach (int s in new[] { -1, 1 }) { Deco("Line", V(0, y + 1.25f, s * (Z - 0.16f)), V(X * 2f, 0.5f, 0.03f), dye); Deco("Line", V(s * (X - 0.16f), y + 1.25f, 0), V(0.03f, 0.5f, Z * 2f), dye); }
                for (float x = -36f; x <= 36f; x += 9f)
                    foreach (float z in new[] { -16f, 0f, 16f })
                    {
                        if (Mathf.Abs(x) < 5f) continue; // the ramp
                        NoNav(Prop("ParkColumn", V(x, y, z), 0f));
                        if (Mathf.Abs(x) % 18f < 1f) foreach (int s in new[] { -1, 1 }) Sign((floor == 0 ? "P2 " : "P1 ") + "ABC"[(int)(z / 16f) + 1], V(x, y + 1.9f, z + s * 0.312f), s > 0 ? 0f : 180f, 0.3f, new Color(0.08f, 0.09f, 0.10f));
                    }
                foreach (var row in Rows)
                    for (float x = -X + 2.6f; x < X - 2f; x += Bay)
                    {
                        if (Mathf.Abs(row.x) < 20f && Mathf.Abs(x) < 5.4f) continue;
                        bool door = floor == 1 && row.x > 25f && x > 29f, start = floor == 0 && row.x < -25f && x < -31f;
                        Deco("BayLine", V(x - Bay * 0.5f, y + 0.006f, row.x), V(0.10f, 0.012f, 4.9f), "LineWhite");
                        if (door || start) continue;
                        float back = row.y > 90f ? 1f : -1f;
                        if (rng.Next(3) == 0) NoNav(Prop("WheelStop", V(x, y, row.x + back * 2.1f), 0f, false));
                        if (rng.NextDouble() > 0.17) continue;
                        string m = nr % 7 == 3 ? "SnubVan" : nr % 11 == 5 ? "Jeep" : "Car";
                        NoNav(Prop(m, V(x + (float)rng.NextDouble() * 0.3f - 0.15f, y, row.x), row.y + (nr % 5 == 2 ? 180f : 0f) + (float)rng.NextDouble() * 4f - 2f, true, null, "Paint", Paints[nr % Paints.Length]));
                        nr++;
                    }
                foreach (float z in Aisles)
                {
                    // Arrows on the ground, tubes above, and pipes that go somewhere.
                    float way = z < 0 == (floor == 0) ? 1f : -1f;
                    for (float x = -31f; x <= 31f; x += 15.5f)
                    {
                        if (Mathf.Abs(x) < 5f && Mathf.Abs(z) < 12f) continue;
                        Deco("Arrow", V(x, y + 0.006f, z), V(2.2f, 0.012f, 0.16f), "LineWhite");
                        foreach (int s in new[] { -1, 1 }) Deco("Arrow", V(x + way * 0.82f, y + 0.007f, z + s * 0.26f), V(0.85f, 0.012f, 0.16f), "LineWhite", s * way * 38f);
                    }
                    for (float x = -36f; x <= 36f; x += 6f)
                    {
                        if (Mathf.Abs(x) < R && Mathf.Abs(z) < 12f && floor == 0) continue;
                        bool on = rng.Next(5) > 1;
                        NoNav(Prop("StripLight", V(x + 1.5f, y + H - 0.02f, z), 0f, false, null, on ? null : "Light", on ? (Color?)null : new Color(0.16f, 0.17f, 0.16f)));
                    }
                    if (Mathf.Abs(z) > 12f || floor == 1) { Tube(V(-X, y + H - 0.28f, z + 2.2f), V(X, y + H - 0.28f, z + 2.2f), 0.07f, "PipeRed"); Tube(V(-X, y + H - 0.24f, z - 2.4f), V(X, y + H - 0.24f, z - 2.4f), 0.11f, "PipeSteel"); }
                }
                foreach (var l in new[] { V(-30, 0, -24), V(0, 0, -24), V(30, 0, -24), V(-20, 0, -8), V(20, 0, -8), V(-34, 0, 8), V(14, 0, 8), V(-15, 0, 24), V(15, 0, 24) }) if (rng.Next(8) != 0) Lamp(l + V(1.5f, y + H - 0.5f, 0), new Color(0.80f, 1f, 0.88f), 15f, 1.9f);
                // What people leave in a car park.
                string[] left = { "KitCone", "KitTyre", "Trolley", "KitBin", "KitCone", "KitPallet", "BoxPile", "KitTyre" };
                for (int i = 0; i < 16; i++)
                {
                    float x = (float)rng.NextDouble() * 74f - 37f, z = Aisles[i % 4] + (i % 2 * 2 - 1) * (2.4f + (float)rng.NextDouble() * 0.3f);
                    if (Mathf.Abs(x) < 6f && Mathf.Abs(z) < 13.5f || x < -30f && z < -20f || x > 28f && z > 20f) continue;
                    NoNav(Prop(left[(i + floor * 3) % left.Length], V(x, y, z), rng.Next(360)));
                }
                for (int i = 0; i < 12; i++) Wet(V((float)rng.NextDouble() * 74f - 37f, y, Aisles[i % 4] + (float)rng.NextDouble() * 4f - 2f), 0.6f + (float)rng.NextDouble() * 1.2f, rng);
                foreach (var p in new[] { V(-X + 0.16f, y + 0.95f, -6f), V(-X + 0.16f, y + 0.95f, 14f) }) NoNav(Prop("KitExtinguisher", p, 90f, false));
            }
            Lamp(V(0, F + 0.6f, -1f), new Color(1f, 0.90f, 0.70f), 14f, 1.5f);
            // The way out for cars: shut for good. Next to it you pay.
            NoNav(Prop("ParkBarrier", V(36f, 0, -6f), 90f)); NoNav(Prop("ParkBarrier", V(36f, 0, -10f), 90f)); NoNav(Prop("MallShutter", V(X - 0.2f, 0, -8f), -90f)); NoNav(Prop("PayMachine", V(X - 0.4f, 0, -2.6f), -90f));
            NoNav(Prop("PayMachine", V(-X + 0.4f, F, 6f), 90f)); NoNav(Prop("PayMachine", V(26.6f, F, Z - 0.45f), 180f)); NoNav(Prop("Vending", V(24.6f, F, Z - 0.6f), 180f));
            NoNav(Prop("Supercar", V(-36.6f, F, 24f), 60f, true, null, "Paint", new Color(0.86f, 0.70f, 0.08f)));
            Lamp(V(35f, F + 2.4f, Z - 2f), new Color(0.5f, 1f, 0.62f), 9f, 1.7f);

            Spawn = new Pose(V(-37f, 0.05f, -29f), Quaternion.Euler(0, 40f, 0));
            Exit = new Pose(V(35f, F, Z - 0.3f), Quaternion.Euler(0, 180f, 0));
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(V(-38f + k % 4 * 1.7f, 0.05f, -25.4f + k / 4 * 1.5f));
            foreach (var p in new[] { V(20, 0, 24), V(-20, F, 24), V(24, F, -8), V(-30, F, -24) }) MonsterSpawns.Add(p);
            foreach (float y in new[] { 0f, F }) foreach (var p in new[] { V(-22, 0, -24), V(24, 0, -24), V(-24, 0, 8), V(24, 0, 8), V(0, 0, 24) }) HillSpots.Add(p + V(0, y, 0));
            foreach (var p in new[] { V(38, 0.05f, -24), V(38, 0.05f, 24), V(-38, 0.05f, 24), V(-38, 0.05f, 8), V(20, 0.05f, 8), V(-38, F + 0.05f, -24), V(0, F + 0.05f, -24), V(38, F + 0.05f, -24), V(38, F + 0.05f, 8), V(-20, F + 0.05f, 8), V(-20, F + 0.05f, 24) }) ItemSpots.Add(p);
            Roam = new Bounds(V(0, F, 0), V(X * 2f, F * 2f + 1f, Z * 2f)); RoamDetail = 0.2f;
        }

        void Wet(Vector3 at, float r, Rng rng)
        {
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = at + V(((float)rng.NextDouble() - 0.5f) * r, 0.004f + k * 0.002f, ((float)rng.NextDouble() - 0.5f) * r);
                var g = Make.Shape(PrimitiveType.Cylinder, Geo, "Puddle", p, V(r * (1.6f - k * 0.3f), 0.002f, r * (1.1f - k * 0.2f)), "WaterStill", false);
                g.transform.localRotation = Quaternion.Euler(0, rng.Next(180), 0);
            }
        }
    }
}
