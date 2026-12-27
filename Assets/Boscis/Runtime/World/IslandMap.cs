using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    public enum JobKind { Carry, Rings, Gather, Taxi, Pins, Reach, Catch, Bus }

    /// <summary>A small job on Banana Island: who wants what, where to.</summary>
    public sealed class Job
    {
        public string Name, Say;
        public JobKind Kind;
        public SpawnItem Item;
        public Vector3 From, To;
        public float Seconds = 120f;
        public int Pay = 25, Many = 1;
        /// <summary>Drop it and it blows up.</summary>
        public bool Fragile;
        public Vector3[] Way = new Vector3[0];
    }

    /// <summary>
    /// Banana Island: a harbour town, a farm, an airstrip, a volcano, a lighthouse and a beach, with a road round it all.
    /// The Open World mode puts its jobs on it.
    /// </summary>
    public class IslandMap : GameMap
    {
        public static readonly List<Job> Jobs = new List<Job>();
        static Track _road;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Places: middle and how far it's flat round it.
        static readonly Vector3 Town = new Vector3(0, 0, -62), Farm = new Vector3(66, 0, 8), Strip = new Vector3(-70, 0, 12), Volcano = new Vector3(6, 0, 66), Light = new Vector3(84, 0, -62), Beach = new Vector3(-66, 0, -70), Camp = new Vector3(60, 0, 74);
        static readonly Vector3[] Loop =
        {
            new Vector3(0, 0, -50), new Vector3(34, 0, -52), new Vector3(62, 0, -44), new Vector3(74, 0, -20), new Vector3(48, 0, 4), new Vector3(50, 0, 34), new Vector3(56, 0, 60), new Vector3(34, 0, 84),
            new Vector3(6, 0, 104), new Vector3(-28, 0, 92), new Vector3(-44, 0, 66), new Vector3(-52, 0, 40), new Vector3(-54, 0, 8), new Vector3(-52, 0, -24), new Vector3(-46, 0, -52), new Vector3(-22, 0, -54),
        };

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float Off(Vector3 p, float x, float z, float flat, float soft) => Smooth(flat, flat + soft, Mathf.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z)));

        static float Shore(float x, float z)
        {
            float a = Mathf.Atan2(z, x);
            return 113f + 7f * Mathf.Sin(a * 3f + 1f) + 5f * Mathf.Sin(a * 5f) - Mathf.Sqrt(x * x + z * z);
        }

        public static float High(float x, float z)
        {
            float shore = Shore(x, z);
            // From the bottom of the sea over the beach onto the land
            float h = shore < 0f ? -1.2f + shore * 0.12f : Mathf.Lerp(-1.2f, 0f, Smooth(0f, 13f, shore));
            if (shore < 0f) return Mathf.Max(-4f, h);
            float road = 1e6f;
            if (_road != null) foreach (var p in _road.P) { float dx = p.x - x, dz = p.z - z, d = dx * dx + dz * dz; if (d < road) road = d; }
            float free = Smooth(5f, 17f, Mathf.Sqrt(road)) * Off(Town, x, z, 30f, 12f) * Off(Farm, x, z, 20f, 10f) * Off(Light, x, z, 8f, 8f) * Off(Camp, x, z, 9f, 8f) * Off(Beach, x, z, 14f, 10f)
                * Smooth(15f, 26f, Mathf.Max(Mathf.Abs(x - Strip.x), (Mathf.Abs(z - Strip.z) - 30f))) * Smooth(6f, 24f, shore);
            h += free * (Mathf.PerlinNoise(x * 0.035f + 20f, z * 0.035f + 7f) * 11f + Mathf.PerlinNoise(x * 0.11f, z * 0.11f) * 1.6f);
            // The volcano, with a hole in the top
            float v = Mathf.Sqrt((x - Volcano.x) * (x - Volcano.x) + (z - Volcano.z) * (z - Volcano.z));
            float cone = Mathf.Pow(Mathf.Clamp01(1f - v / 34f), 1.35f) * 40f;
            if (v < 7.5f) cone = Mathf.Min(cone, 24f + (v - 3f) * 1.4f);
            return h + cone * Smooth(4f, 9f, Mathf.Sqrt(road));
        }

        static Vector3 G(float x, float z, float up = 0f) => V(x, High(x, z) + up, z);

        protected override void BuildGeometry()
        {
            Id = "island";
            Sky = new Color(0.24f, 0.56f, 0.95f); Horizon = new Color(0.8f, 0.93f, 0.98f); Below = new Color(0.1f, 0.45f, 0.6f);
            SunAngles = new Vector3(50f, -30f, 0f); SunColor = new Color(1f, 0.95f, 0.82f); Clouds = 0.5f;
            Fog = true; FogColor = new Color(0.72f, 0.88f, 0.95f); FogStart = 120f; FogEnd = 420f;
            Roam = new Bounds(V(0, 6f, 0), V(214f, 34f, 214f));
            RoamDetail = 0.34f;
            FallY = -9f;
            PlaneRoom = 40f;
            _road = null;
            _road = new Track(Loop, true, 3f);

            Land(High, -132, 132, -132, 132, 4f, "Grass", (x, z) => 0.84f + 0.16f * Mathf.PerlinNoise(x * 0.05f + 3f, z * 0.05f + 9f));
            Cover("Sand", (x, z) => 11f - Shore(x, z));
            Cover("Rock", (x, z) => { float d = Vector2.Distance(new Vector2(x, z), new Vector2(Volcano.x, Volcano.z)); return 23f - d; });
            Box("Sea", V(-400, -0.95f, -400), V(400, -0.85f, 400), "Water", false, false);
            Fence(-128, 128, -128, 128, -6, 90);
            Road();
            TownStreet();
            Harbour();
            Lighthouse();
            FarmYard();
            Airstrip();
            Crater();
            BeachBar();
            Camping();
            Wild();
            Work();

            Spawn = new Pose(G(0, -44f, 0.1f), Quaternion.Euler(0, 180f, 0));
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(G(-10.5f + i * 3f, -46f, 0.1f));
            RunnerSpawns.Add(G(62, 2f, 0.1f)); RunnerSpawns.Add(G(-58, 10f, 0.1f)); RunnerSpawns.Add(G(-62, -64f, 0.1f)); RunnerSpawns.Add(G(56, 70f, 0.1f));
            MonsterSpawns.Add(G(56, 70, 0.1f)); HillSpots.Add(G(0, -62f, 0.1f)); HillSpots.Add(G(62, 6f, 0.1f)); HillSpots.Add(G(-62, 10f, 0.1f));
            foreach (var j in Jobs) if (j.Kind == JobKind.Gather) ItemSpots.Add(j.Way[0]);
            Centre = G(0, -62f);
        }

        /// <summary>The same ground again a finger higher where it's something else than grass.</summary>
        void Cover(string mat, System.Func<float, float, float> inside)
        {
            const float Step = 4f;
            // It dips under the grass at its edge: that makes a smooth line instead of steps.
            System.Func<float, float, bool> here = (x, z) => inside(x, z) > 0f;
            for (int bx = -132; bx < 132; bx += 66) for (int bz = -132; bz < 132; bz += 66)
            {
                var v = new List<Vector3>(); var t = new List<int>();
                for (float x = Mathf.Ceil(bx / Step) * Step; x < bx + 66; x += Step) for (float z = Mathf.Ceil(bz / Step) * Step; z < bz + 66; z += Step)
                {
                    if (!here(x, z) && !here(x + Step, z) && !here(x, z + Step) && !here(x + Step, z + Step)) continue;
                    int a = v.Count;
                    foreach (var c in new[] { V(x, 0, z), V(x, 0, z + Step), V(x + Step, 0, z + Step), V(x + Step, 0, z) }) v.Add(G(c.x, c.z, Mathf.Clamp(inside(c.x, c.z) * 0.05f, -0.2f, 0.05f)));
                    int i = Mathf.RoundToInt((x + 132f) / Step), k = Mathf.RoundToInt((z + 132f) / Step);
                    if ((i % 40 + k % 40) % 2 == 0) t.AddRange(new[] { a, a + 1, a + 2, a, a + 2, a + 3 }); else t.AddRange(new[] { a, a + 1, a + 3, a + 3, a + 1, a + 2 });
                }
                if (t.Count > 0) Piece("Ground " + mat, v, t, mat, false, true);
            }
        }

        void Road()
        {
            const float Half = 3f;
            int n = _road.P.Length;
            for (int from = 0; from < n; from += 24)
            {
                int many = Mathf.Min(24, n - from);
                var v = new List<Vector3>(); var t = new List<int>();
                for (int k = 0; k <= many; k++)
                {
                    int i = _road.Wrap(from + k);
                    Vector3 r = _road.Right(i);
                    for (int s = -1; s <= 1; s++) { Vector3 p = _road.P[i] + r * Half * s; p.y = High(p.x, p.z) + 0.07f; v.Add(p); }
                    if (k == many) break;
                    int a = k * 3;
                    for (int j = 0; j < 2; j++) t.AddRange(new[] { a + j, a + j + 3, a + j + 4, a + j, a + j + 4, a + j + 1 });
                }
                Piece("Road", v, t, "Tarmac", true, true);
            }
            var m = new Mason(Geo, "Lines", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 0; i < n; i += 3)
            {
                int j = _road.Wrap(i + 1);
                Vector3 a = _road.P[i], b = _road.P[j], ra = _road.Right(i) * 0.08f, rb = _road.Right(j) * 0.08f;
                a.y = High(a.x, a.z) + 0.085f; b.y = High(b.x, b.z) + 0.085f;
                m.Quad("LineWhite", a - ra, b - rb, b + rb, a + ra, false);
            }
            m.Done();
        }

        static bool OnRoad(Vector3 p, float d) { foreach (var q in _road.P) { float x = q.x - p.x, z = q.z - p.z; if (x * x + z * z < d * d) return true; } return false; }

        /// <summary>A house you can look into: four walls, a door that's open, a window either side, a roof.</summary>
        void House(Vector3 at, float yaw, float w, float d, float h, string wall, string roof, string sign = "", bool two = false)
        {
            var m = new Mason(Geo, "House", at, yaw) { Grime = 0.25f };
            float x = w * 0.5f, z = d * 0.5f, H = two ? h * 2f : h;
            m.Box("Plank", -x, -3.2f, -z, x, 0.06f, z);
            m.Box(wall, -x, 0, -z, -x + 0.2f, H, z); m.Box(wall, x - 0.2f, 0, -z, x, H, z); m.Box(wall, -x, 0, -z, x, H, -z + 0.2f);
            // The front, towards +z: a door in the middle
            m.Box(wall, -x, 0, z - 0.2f, -x + 0.5f, h, z); m.Box(wall, x - 0.5f, 0, z - 0.2f, x, h, z);
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -x + 0.5f : 0.75f, b = s < 0 ? -0.75f : x - 0.5f;
                m.Box(wall, a, 0, z - 0.2f, b, 0.8f, z); m.Box(wall, a, 2f, z - 0.2f, b, h, z);
                m.Box("White", a, 0.76f, z - 0.24f, b, 0.86f, z + 0.1f); m.Beam("White", V((a + b) / 2f, 0.86f, z - 0.1f), V((a + b) / 2f, 2f, z - 0.1f), 0.07f, false);
            }
            m.Box(wall, -0.75f, 2.2f, z - 0.2f, 0.75f, h, z);
            if (two) { m.Box(wall, -x, h, z - 0.2f, x, H, z); m.Box("Plank", -x + 0.2f, h - 0.15f, -z + 0.2f, x - 0.2f, h, z - 0.2f); foreach (float wx in new[] { -x * 0.55f, x * 0.55f }) { m.Flat("White", wx - 0.6f, h + 0.7f, wx + 0.6f, h + 2f, z + 0.01f); m.Flat("Window", wx - 0.5f, h + 0.8f, wx + 0.5f, h + 1.9f, z + 0.02f); } }
            m.Gable(roof, wall, -x, x, -z, z, H, Mathf.Min(w, d) * 0.34f, 0.4f);
            if (sign != "")
            {
                m.Box("Wood", -x * 0.7f, 2.3f, z + 0.02f, x * 0.7f, 2.95f, z + 0.12f);
                Sign(sign, at + Quaternion.Euler(0, yaw, 0) * V(0, 2.62f, z + 0.14f), yaw, 0.5f, Color.white);
            }
            m.Done();
        }

        void TownStreet()
        {
            // Two rows with the road between them, and a square with a fountain
            string[] wall = { "Yellow", "Pink", "White", "Blue", "Orange", "Green", "White" }, roof = { "Red", "Slate", "Orange", "Red", "Slate", "Red", "Orange" };
            string[] name = { "PIZZA", "POST", "PIANOS", "", "BANANA BANK", "", "HATS" };
            for (int i = 0; i < 7; i++) House(G(-27f + i * 9f, -36.5f), 180f, 7f, 6f, 3.1f, wall[i], roof[i], name[i], i % 2 == 0);
            string[] south = { "TOY SHOP", "", "TAXI", "", "FISH", "" };
            for (int i = 0; i < 6; i++) { float x = -31f + i * 10f + (i > 2 ? 11f : 0f); House(G(x, -65f), 0f, 7.4f, 6.4f, 3.1f, wall[(i + 3) % 7], roof[(i + 2) % 7], south[i], i % 3 == 1); }
            Round("Square", G(4.5f, -66f, -0.35f), 8.5f, 0.8f, "Concrete", true, true);
            Prop("Fountain", G(4.5f, -66f, 0.05f), 0f);
            for (int i = 0; i < 6; i++) { Vector3 p = G(4.5f, -66f, 0.05f) + Quaternion.Euler(0, 30f + i * 60f, 0) * V(0, 0, 6.8f); Prop(i % 2 == 0 ? "Bench" : "Palm", p, 30f + i * 60f + 180f); }
            for (int i = 0; i < 8; i++) Prop("LampPost", G(-34f + i * 10f, -46.6f + (i % 2) * -9.4f), i % 2 == 0 ? 180f : 0f);
            Halt(0, 14f, -45.6f); Halt(1, 53f, 14f); Halt(2, 62f, 62f); Halt(3, -47f, 40f); Halt(4, -46.5f, -28f); Leave(SpawnItem.Bus, G(22f, -51.2f, 0.1f), 93f); Prop("Mailbox", G(-15.5f, -41.8f), 180f); Prop("Hydrant", G(-24f, -58.2f), 0f); Prop("Dumpster", G(31f, -40f), 90f);
            Leave(SpawnItem.Car, G(-6f, -45f, 0.1f), 90f); Leave(SpawnItem.Jeep, G(21f, -59f, 0.1f), 90f); Leave(SpawnItem.Escooter, G(9f, -46f, 0.1f), 0f); Leave(SpawnItem.Ebike, G(-12f, -58f, 0.1f), 90f); Leave(SpawnItem.Skateboard, G(2f, -46f, 0.1f), 0f);
        }

        void Harbour()
        {
            var m = new Mason(Geo, "Pier", V(0, 0, 0), 0f);
            m.Box("Plank", -3f, -0.25f, -128f, 3f, 0.02f, -88f); m.Box("Plank", -16f, -0.25f, -118f, -3f, 0.02f, -112f); m.Box("Plank", 3f, -0.25f, -118f, 16f, 0.02f, -112f);
            for (float z = -127f; z < -88f; z += 5f) foreach (int s in new[] { -1, 1 }) m.Beam("Bark", V(s * 2.8f, -5f, z), V(s * 2.8f, 0.7f, z), 0.34f);
            for (float x = -15f; x <= 15f; x += 6f) foreach (int s in new[] { -1, 1 }) m.Beam("Bark", V(x, -5f, -115f + s * 2.8f), V(x, 0.7f, -115f + s * 2.8f), 0.34f);
            m.Hexa("Plank", V(-3f, -0.6f, -88f), V(3f, -0.6f, -88f), V(3f, -0.6f, -80f), V(-3f, -0.6f, -80f), V(-3f, 0.02f, -88f), V(3f, 0.02f, -88f), V(3f, 0.05f + High(3f, -80f), -80f), V(-3f, 0.05f + High(-3f, -80f), -80f));
            m.Done();
            for (int i = 0; i < 4; i++) Boat(V(-12f + i * 8f, -0.85f, -108.4f), 180f, new[] { "Red", "White", "Blue", "Yellow" }[i]);
            for (int i = 0; i < 5; i++) Prop(i % 2 == 0 ? "Crate" : "Barrel", V(-13f + i * 0.9f, 0.02f, -116.6f), i * 40f);
            Prop("RopeCoil", V(12f, 0.02f, -116.4f), 0f); Prop("PirateAnchor", G(8f, -84f), 30f);
        }

        void Boat(Vector3 at, float yaw, string paint)
        {
            var m = new Mason(Geo, "Boat", at, yaw) { Grime = 0f };
            m.Hexa(paint, V(-0.7f, -0.3f, -2.4f), V(0.7f, -0.3f, -2.4f), V(0.25f, -0.3f, 2.4f), V(-0.25f, -0.3f, 2.4f), V(-1.1f, 0.6f, -2.6f), V(1.1f, 0.6f, -2.6f), V(0.3f, 0.75f, 3f), V(-0.3f, 0.75f, 3f));
            m.Box("Plank", -0.95f, 0.6f, -2.4f, 0.95f, 0.66f, 1.2f); m.Box("White", -0.7f, 0.66f, -1.4f, 0.7f, 1.9f, 0.2f); m.Flat("Window", -0.5f, 1.15f, 0.5f, 1.7f, 0.21f); m.Beam("Metal", V(0, 1.9f, -0.6f), V(0, 4f, -0.6f), 0.06f);
            NoNav(m.Done(false));
        }

        void Lighthouse()
        {
            Vector3 p = G(Light.x, Light.z, -0.3f);
            var m = new Mason(Geo, "Lighthouse", p, 0f) { Grime = 0.1f };
            m.Round("Rock", V(0, -0.4f, 0), 5.5f, 4.6f, 0.9f, 16);
            for (int i = 0; i < 6; i++) m.Round(i % 2 == 0 ? "White" : "Red", V(0, 0.5f + i * 2.6f, 0), 2.6f - i * 0.17f, 2.6f - (i + 1) * 0.17f, 2.6f, 18);
            m.Round("Gunmetal", V(0, 16.1f, 0), 2.6f, 2.6f, 0.25f, 18);
            m.Round("LineYellow", V(0, 16.35f, 0), 1f, 1f, 1.7f, 12); m.Round("Red", V(0, 18.05f, 0), 1.6f, 0.1f, 1.3f, 14);
            for (int i = 0; i < 12; i++) { Vector3 a = Quaternion.Euler(0, i * 30f, 0) * V(0, 0, 2.5f), b = Quaternion.Euler(0, i * 30f + 30f, 0) * V(0, 0, 2.5f); m.Beam("Metal", a + V(0, 16.3f, 0), a + V(0, 17.2f, 0), 0.05f); m.Beam("Metal", a + V(0, 17.2f, 0), b + V(0, 17.2f, 0), 0.06f); }
            // Pegs to climb, in a spiral
            for (int i = 0; i < 34; i++) { float y = 0.9f + i * 0.45f; var q = Quaternion.Euler(0, i * 21f, 0); float r = 2.6f - (y - 0.5f) / 2.6f * 0.17f; m.Beam("Orange", q * V(0, 0, r - 0.2f) + V(0, y, 0), q * V(0, 0, r + 0.55f) + V(0, y, 0), 0.2f); }
            m.Done(false);
            Lamp(p + V(0, 17f, 0), new Color(1f, 0.9f, 0.6f), 26f, 1.2f);
            House(G(Light.x - 9f, Light.z + 6f), 120f, 5f, 4.4f, 2.8f, "White", "Red");
        }

        void FarmYard()
        {
            House(G(66f, 20f), 180f, 12f, 8f, 4.2f, "Red", "Slate", "FARM", true);
            House(G(78f, 8f), 270f, 6f, 5.4f, 2.9f, "White", "Red");
            var m = new Mason(Geo, "Farm", V(0, 0, 0), 0f);
            for (int r = 0; r < 7; r++) { if (OnRoad(G(69f + r * 1.9f, -8f), 5f) || OnRoad(G(69f + r * 1.9f, -3f), 5f)) continue; Vector3 a = G(69f + r * 1.9f, -8f, 0.02f), b = G(69f + r * 1.9f, 3f, 0.02f); m.Beam("Dirt", a, b, 0.7f, false, 0.3f); for (int k = 0; k < 7; k++) Small(Prop(r % 2 == 0 ? "Fern" : "SmallPlant", Vector3.Lerp(a, b, (k + 0.5f) / 7f) + Vector3.up * 0.14f, k * 60f + r * 31f, false)); }
            m.Round("Zinc", G(76f, 20f, -0.2f), 2f, 2f, 8f, 16); m.Round("Red", G(76f, 20f, 7.8f), 2.2f, 0.2f, 1.6f, 16);
            m.Done();
            for (int i = 0; i < 10; i++) { Vector3 p = G(66f + i * 2f, -9.6f); if (!OnRoad(p, 5f)) Prop("PicketFence", p, 0f); }
            for (int i = 0; i < 6; i++) { Vector3 p = G(57f + i % 3 * 1.7f, 13f + i / 3 * 1.4f); BoxAt("Bale", p + Vector3.up * 0.45f, V(1.5f, 0.9f, 1.1f), i * 11f, "Straw"); }
            Prop("Wagon", G(70f, 11f), 60f);
            Leave(SpawnItem.Horse, G(61f, 10f, 0.1f), 200f); Leave(SpawnItem.Car, G(54f, 9f, 0.1f), 180f);
        }

        void Airstrip()
        {
            float x = Strip.x, z = Strip.z;
            var m = new Mason(Geo, "Runway", V(0, 0, 0), 0f) { Grime = 0.1f };
            m.Box("Tarmac", x - 5.5f, -0.4f, z - 34f, x + 5.5f, 0.09f, z + 34f);
            m.Box("Concrete", x + 5.5f, -0.4f, z - 12f, x + 15.5f, 0.09f, z + 12f);
            for (int i = 0; i < 9; i++) m.Quad("LineWhite", V(x - 0.2f, 0.1f, z - 28f + i * 6.4f), V(x - 0.2f, 0.1f, z - 25f + i * 6.4f), V(x + 0.2f, 0.1f, z - 25f + i * 6.4f), V(x + 0.2f, 0.1f, z - 28f + i * 6.4f), false);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float a = x - 4.2f + i * 1.6f, b = z + e * 32f; m.Quad("LineWhite", V(a, 0.1f, b - 1.6f), V(a, 0.1f, b + 1.6f), V(a + 0.8f, 0.1f, b + 1.6f), V(a + 0.8f, 0.1f, b - 1.6f), false); }
            // A round hangar, open at both ends, and a tower to climb
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= 10; i++) { float t = Mathf.PI * i / 10f; Vector3 p = V(x + 10.5f + Mathf.Cos(t) * 4.8f, 0.05f + Mathf.Sin(t) * 5f, 0); if (i > 0) { m.Hexa("Zinc", last + V(0, 0, z - 11f), p + V(0, 0, z - 11f), p + V(0, 0, z - 1f), last + V(0, 0, z - 1f), last * 1f + V(0, 0.18f, z - 11f), p + V(0, 0.18f, z - 11f), p + V(0, 0.18f, z - 1f), last + V(0, 0.18f, z - 1f)); } last = p; }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("Red", V(x + 11f + a * 1.6f, 0, z + 8f + b * 1.6f), V(x + 11f + a * 1.2f, 6.2f, z + 8f + b * 1.2f), 0.26f);
            for (int k = 1; k < 7; k++) for (int s = 0; s < 4; s++) { var q = Quaternion.Euler(0, s * 90f, 0); m.Beam("White", V(x + 11f, 0, z + 8f) + q * V(-1.5f, k * 0.9f, 1.55f - k * 0.05f), V(x + 11f, 0, z + 8f) + q * V(1.5f, k * 0.9f, 1.55f - k * 0.05f), 0.12f); }
            m.Box("White", x + 9f, 6.2f, z + 6f, x + 13f, 6.4f, z + 10f, true, Mason.Side.None); m.Box("Red", x + 8.8f, 8.6f, z + 5.8f, x + 13.2f, 8.8f, z + 10.2f, true, Mason.Side.None);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("White", V(x + 11f + a * 1.9f, 6.4f, z + 8f + b * 1.9f), V(x + 11f + a * 1.9f, 8.6f, z + 8f + b * 1.9f), 0.14f);
            m.Done();
            Sign("BANANA AIR", V(x + 10.5f, 5.65f, z - 0.92f), 0f, 1.2f, new Color(1f, 0.85f, 0.2f));
            foreach (float e in new[] { z - 11f, z - 1f }) Box("HangarSign", V(x + 6.9f, 5f, e - 0.06f), V(x + 14.1f, 6.3f, e + 0.06f), "Gunmetal");
            Sign("BANANA AIR", V(x + 10.5f, 5.65f, z - 11.08f), 180f, 1.2f, new Color(1f, 0.85f, 0.2f));
            Leave(SpawnItem.Plane, V(x, 0.2f, z - 20f), 0f); Leave(SpawnItem.Plane, V(x + 10.5f, 0.2f, z - 6f), 270f); Leave(SpawnItem.GoKart, V(x + 13f, 0.2f, z + 2f), 180f);
        }

        void Crater()
        {
            Vector3 c = V(Volcano.x, 0, Volcano.z);
            Round("Lava", c + V(0, 25.2f, 0), 4.6f, 0.4f, "Lava");
            Lamp(c + V(0, 28f, 0), new Color(1f, 0.42f, 0.12f), 18f, 2.2f);
            for (int i = 0; i < 40; i++)
            {
                float a = i * 2.39996f, r = 9f + i * 0.55f, x = c.x + Mathf.Cos(a) * r, z = c.z + Mathf.Sin(a) * r;
                if (OnRoad(V(x, 0, z), 6f)) continue;
                Prop(i % 4 == 0 ? "Basalt" : "Boulder", G(x, z, -0.15f), i * 63f).transform.localScale = Vector3.one * (0.8f + i % 5 * 0.35f);
            }
            Prop("Treasure", G(c.x, c.z - 8.6f, 0.02f), 180f);
        }

        void BeachBar()
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = G(-76f + i * 6.5f, -62f + (i % 2) * 3f);
                var m = new Mason(Geo, "Hut", p, 200f + i * 14f);
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("Bark", V(a * 1.5f, -0.4f, b * 1.5f), V(a * 1.5f, 2.4f, b * 1.5f), 0.18f);
                m.Box("Plank", -1.7f, 0.05f, -1.7f, 1.7f, 0.25f, 1.7f); m.Box("Plank", -1.6f, 0.25f, 1.3f, 1.6f, 1.05f, 1.6f);
                m.Round("Straw", V(0, 2.3f, 0), 2.7f, 0.15f, 1.5f, 10);
                m.Done();
            }
            string[] c = { "Red", "Yellow", "Blue", "Pink", "Green" };
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = G(-86f + i * 4.6f, -78f + i % 3 * 3.4f, 0.02f);
                if (Shore(p.x, p.z) < 3f) continue;
                var m = new Mason(Geo, "Parasol", p, i * 40f) { Grime = 0f };
                m.Beam("White", V(0, -0.3f, 0), V(0, 2.2f, 0), 0.07f); m.Round(c[i % 5], V(0, 1.95f, 0), 1.5f, 0.05f, 0.55f, 10); m.Box(c[(i + 2) % 5], 0.7f, 0.02f, -1f, 1.5f, 0.07f, 1f);
                m.Done(false);
            }
            for (int i = 0; i < 16; i++) { Vector3 p = G(-92f + i * 3.7f, -56f - i % 4 * 8f); if (Shore(p.x, p.z) > 4f && !OnRoad(p, 6f)) Prop("Palm", p, i * 47f); }
            Leave(SpawnItem.Jeep, G(-56f, -62f, 0.1f), 30f);
        }

        void Camping()
        {
            for (int i = 0; i < 5; i++) { float a = i * 72f; Vector3 p = G(Camp.x, Camp.z) + Quaternion.Euler(0, a, 0) * V(0, 0, 6f); p = G(p.x, p.z); if (!OnRoad(p, 5.5f)) Prop("Tent", p, a + 180f); }
            Prop("Brazier", G(Camp.x, Camp.z), 0f); Lamp(G(Camp.x, Camp.z, 1.2f), new Color(1f, 0.6f, 0.25f), 10f, 1.4f);
            for (int i = 0; i < 4; i++) Prop("Stump", G(Camp.x + Mathf.Cos(i * 1.57f) * 2.4f, Camp.z + Mathf.Sin(i * 1.57f) * 2.4f), i * 50f);
        }

        void Wild()
        {
            var rng = new System.Random(31);
            for (int i = 0; i < 330; i++)
            {
                float a = i * 2.39996f, r = Mathf.Sqrt(i / 330f) * 108f, x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                Vector3 p = G(x, z, -0.08f);
                float shore = Shore(x, z);
                System.Func<Vector3, float, bool> at = (q, d) => (q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < d * d;
                if (shore < 3f || OnRoad(p, 5.5f) || at(Town, 36f) || at(Farm, 22f) || at(Volcano, 25f) || at(Light, 13f) || at(Camp, 10f) || at(Beach, 20f) || Mathf.Abs(x - Strip.x - 5f) < 14f && Mathf.Abs(z - Strip.z) < 38f || Mathf.Abs(x) < 5f && z < -60f) continue;
                string what = shore < 16f ? "Palm" : i % 5 == 0 ? "Boulder" : i % 5 == 1 ? "Bush" : i % 7 == 0 ? "Palm" : "Tree";
                Prop(what, p, i * 53f).transform.localScale = Vector3.one * (0.85f + (float)rng.NextDouble() * 0.6f);
            }
        }

        // ---------------------------------------------------------------- what there is to do

        static Vector3[] Along(int from, int many, int step, float up = 1.3f)
        {
            var w = new Vector3[many];
            for (int i = 0; i < many; i++) { var p = _road.P[_road.Wrap(from + i * step)]; w[i] = G(p.x, p.z, up); }
            return w;
        }

        /// <summary>A bus stop beside the road, somewhere near here, looking at the road.</summary>
        void Halt(int n, float x, float z)
        {
            int best = 0; float d = 1e9f;
            for (int i = 0; i < _road.P.Length; i++) { float a = _road.P[i].x - x, b = _road.P[i].z - z; if (a * a + b * b < d) { d = a * a + b * b; best = i; } }
            Vector3 mid = _road.P[best], r = _road.Right(best); r.y = 0; r.Normalize();
            float side = Vector3.Dot(V(x, 0, z) - V(mid.x, 0, mid.z), r) > 0f ? 1f : -1f;
            Vector3 p = mid + r * side * 4.9f;
            BusStop(G(p.x, p.z), Mathf.Atan2(-r.x * side, -r.z * side) * Mathf.Rad2Deg);
        }

        static void Work()
        {
            Jobs.Clear();
            System.Func<string, string, JobKind, SpawnItem, Vector3, Vector3, float, int, Job> job = (name, say, kind, item, from, to, sec, pay) => { var j = new Job { Name = name, Say = say, Kind = kind, Item = item, From = from, To = to, Seconds = sec, Pay = pay }; Jobs.Add(j); return j; };
            job("PIZZA RUN", "Crate of pizza to the campsite", JobKind.Carry, SpawnItem.Crate, G(-27, -42.5f, 0.1f), G(55, 70, 0.1f), 240, 30);
            job("SPECIAL DELIVERY", "This is dynamite. Bring it to the volcano. Don't drop it.", JobKind.Carry, SpawnItem.Dynamite, G(-18, -42.5f, 0.1f), G(-16, 58, 0.1f), 260, 60).Fragile = true;
            job("PIANO MOVERS", "The piano has to go to the beach", JobKind.Carry, SpawnItem.Piano, G(-9, -42.5f, 0.1f), G(-62, -62, 0.1f), 300, 60);
            job("BANK JOB", "Gold for the lighthouse keeper", JobKind.Carry, SpawnItem.Barrel, G(9, -42.5f, 0.1f), G(76, -56, 0.1f), 240, 40);
            job("COLD FEET", "The snowman wants to see the sea", JobKind.Carry, SpawnItem.Snowman, G(27, -42.5f, 0.1f), G(-1.5f, -78, 0.1f), 150, 40);
            job("BIG DUCK", "One duck, to the farm. It's growing.", JobKind.Carry, SpawnItem.BigDuck, G(-31, -60, 0.1f), G(58, 6, 0.1f), 280, 45);
            job("TOILET EMERGENCY", "The campsite needs one. Quickly.", JobKind.Carry, SpawnItem.Toilet, G(34, -60, 0.1f), G(64, 66, 0.1f), 200, 45);
            job("COOL BOX", "A fridge for the beach bar", JobKind.Carry, SpawnItem.Fridge, G(50, -36, 0.1f), G(-70, -66, 0.1f), 300, 50);
            job("WOBBLY", "Take the jelly to the airstrip in one piece", JobKind.Carry, SpawnItem.JellyCube, G(60, 13, 0.1f), G(-57, 18, 0.1f), 300, 50);
            job("HARVEST", "A big boulder of a pumpkin for the fish shop", JobKind.Carry, SpawnItem.Boulder, G(72, -4, 0.1f), G(20, -60, 0.1f), 260, 40);
            var r = job("ROAD TRIP", "Once round the island, through every ring", JobKind.Rings, SpawnItem.Car, G(5, -46.5f, 0.1f), Vector3.zero, 150, 60); r.Way = Along(4, 14, _road.P.Length / 14);
            r = job("SHORT CUT", "To the farm before the milk goes off", JobKind.Rings, SpawnItem.Car, G(37, -47, 0.1f), Vector3.zero, 45, 35); r.Way = Along(14, 7, 5);
            r = job("SKY MAIL", "Fly the plane through the rings", JobKind.Rings, SpawnItem.Plane, G(-61, 6, 0.1f), Vector3.zero, 150, 70);
            r.Way = new[] { V(-70, 14, 52), V(-46, 24, 88), V(6, 46, 66), V(56, 26, 40), V(84, 24, -30), V(40, 18, -90), V(-30, 16, -92), V(-70, 12, -44) };
            r = job("LOST BANANAS", "Twelve bananas fell off a truck on the beach", JobKind.Gather, SpawnItem.Banana, G(-54, -54, 0.1f), Vector3.zero, 110, 35);
            r.Way = new Vector3[12]; for (int i = 0; i < 12; i++) r.Way[i] = G(-82f + i * 3.4f, -72f + Mathf.Sin(i * 1.7f) * 7f, 0.45f);
            r = job("SHELL SEEKERS", "Ten golden bananas on the slope of the volcano", JobKind.Gather, SpawnItem.Banana, G(24, 92, 0.1f), Vector3.zero, 150, 50);
            r.Way = new Vector3[10]; for (int i = 0; i < 10; i++) { float a = 2.2f + i * 0.5f, d = 25f - i * 1.7f; r.Way[i] = G(Volcano.x + Mathf.Cos(a) * d, Volcano.z + Mathf.Sin(a) * d, 0.5f); }
            job("TAXI!", "Somebody has to be at the airstrip. Get a car, stop next to them.", JobKind.Taxi, SpawnItem.Car, G(-6, -59.5f, 0.1f), G(-55, 6, 0.1f), 180, 50);
            job("LAST BUS", "Take the farmer to town", JobKind.Taxi, SpawnItem.Car, G(55, 2, 0.1f), G(14, -48, 0.1f), 180, 45);
            job("STRIKE", "Ten pins on the pier. Knock them all down.", JobKind.Pins, SpawnItem.Pin, V(0, 0.05f, -92f), V(0, 0.05f, -106f), 60, 30);
            job("TOP OF THE LIGHT", "Climb the lighthouse and change the bulb", JobKind.Reach, SpawnItem.Lamp, G(77, -54, 0.1f), G(Light.x, Light.z, 17f), 120, 50);
            job("BUS DRIVER", "Drop 3 people off around the map. The bus is down the road.", JobKind.Bus, SpawnItem.Bus, G(18, -56.5f, 0.1f), G(22, -51, 0.1f), 420, 90).Many = 3;
            var c = job("RUNAWAYS", "Four monkeys ran away from the camp. Catch them!", JobKind.Catch, SpawnItem.Monkey, G(52, 80, 0.1f), G(40, 60, 0.1f), 120, 45); c.Many = 4;
        }
    }
}
