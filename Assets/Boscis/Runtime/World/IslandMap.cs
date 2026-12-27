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
    /// Banana Island: a harbour town, a farm, an airstrip, a volcano, a lighthouse and a beach, and in the east (IslandEast.cs) a carnival, a bank,
    /// shops and a gang by the docks. Across the sea there's a second island with an army base. The Open World mode puts its jobs on it.
    /// </summary>
    public partial class IslandMap : GameMap
    {
        public static readonly List<Job> Jobs = new List<Job>();
        static Track _road;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Places: middle and how far it's flat round it.
        static readonly Vector3 Town = new Vector3(0, 0, -62), Farm = new Vector3(66, 0, 8), Strip = new Vector3(-70, 0, 12), Volcano = new Vector3(6, 0, 66), Light = new Vector3(84, 0, -62), Beach = new Vector3(-66, 0, -70), Camp = new Vector3(60, 0, 74);
        static readonly Vector3[] Loop =
        {
            new Vector3(0, 0, -50), new Vector3(34, 0, -52), new Vector3(62, 0, -44), new Vector3(74, 0, -20), new Vector3(48, 0, 4), new Vector3(50, 0, 34), new Vector3(56, 0, 60), new Vector3(34, 0, 84),
            new Vector3(6, 0, 104), new Vector3(-28, 0, 92), new Vector3(-42, 0, 66), new Vector3(-45, 0, 40), new Vector3(-46, 0, 8), new Vector3(-46, 0, -24), new Vector3(-44, 0, -46), new Vector3(-22, 0, -54),
        };
        static readonly List<Track> _roads = new List<Track>();
        /// <summary>For the map in your watch: how far inland a spot is, the houses, the tarmac.</summary>
        public static float Coast(float x, float z) => Shore(x, z);
        public static IList<Vector3> Built3 => _built;
        public static IEnumerable<Vector3> Paved { get { foreach (var r in _roads) foreach (var p in r.P) yield return p; } }
        /// <summary>Points along the roads: where cars, police and people turn up.</summary>
        public static readonly List<Vector3> RoadPoints = new List<Vector3>();
        /// <summary>Everything, or (for the fights) only the first island?</summary>
        static bool Whole => Game.Instance == null || Garaged;

        /// <summary>Level ground: middle, how far round it, how soft its edge is.</summary>
        static readonly float[,] Pads =
        {
            { 0, -60, 45, 12 }, { 68, 12, 22, 10 }, { 84, -62, 10, 8 }, { 60, 74, 10, 8 }, { -66, -70, 15, 10 }, { -16, 14, 17, 9 }, { -90, 12, 11, 7 }, { 30, -84, 9, 8 },
            { 150, 4, 74, 14 }, { 0, 326, 78, 14 },
            { 146, -132, 58, 14 }, { -172, 12, 32, 12 }, { -165, -56, 22, 10 }, { 122, 376, 38, 12 }, { 154, 306, 16, 9 }, { 84, 296, 10, 8 }, { -230, 325, 78, 8 },
        };

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float Off(Vector3 p, float x, float z, float flat, float soft) => Smooth(flat, flat + soft, Mathf.Sqrt((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z)));

        static float Round(float x, float z, float cx, float cz, float r, float a3, float a5)
        {
            x -= cx; z -= cz;
            float a = Mathf.Atan2(z, x);
            return r + a3 * Mathf.Sin(a * 3f + 1f) + a5 * Mathf.Sin(a * 5f) - Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>How far from the sea this is (below 0: in it). The first island is two circles that melted together.</summary>
        static float Shore(float x, float z)
        {
            bool whole = Whole;
            if (z > 175f) return More(x, z, Round(x, z, 0, 330f, 99f, 6f, 4f));
            float a = Round(x, z, 0, 0, 113f, 7f, 5f), b = Round(x, z, 148f, 6f, 87f, 4f, 3f), d = Mathf.Abs(a - b);
            a = Mathf.Max(a, b) + (d < 40f ? (40f - d) * (40f - d) / 160f : 0f);
            return whole ? More(x, z, a) : a;
        }

        static readonly Dictionary<long, List<Vector3>> _squares = new Dictionary<long, List<Vector3>>();
        static int _sorted;
        static long Square(float x, float z, int i, int k) => (Mathf.FloorToInt(x / 20f) + i) * 100000L + Mathf.FloorToInt(z / 20f) + k;
        static float RoadAway(float x, float z)
        {
            // Only what's near counts, and this is asked a hundred thousand times: the points lie in a grid of squares.
            int n = 0; foreach (var r in _roads) n += r.P.Length;
            if (n != _sorted)
            {
                _sorted = n; _squares.Clear();
                foreach (var r in _roads) foreach (var p in r.P) { long k = Square(p.x, p.z, 0, 0); List<Vector3> l; if (!_squares.TryGetValue(k, out l)) _squares[k] = l = new List<Vector3>(); l.Add(p); }
            }
            float road = 1e6f;
            List<Vector3> near;
            for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++)
                if (_squares.TryGetValue(Square(x, z, i, k), out near)) foreach (var p in near) { float dx = p.x - x, dz = p.z - z, d = dx * dx + dz * dz; if (d < road) road = d; }
            return Mathf.Sqrt(road);
        }

        public static float High(float x, float z)
        {
            float shore = Shore(x, z);
            // From the bottom of the sea over the beach onto the land
            float h = shore < 0f ? -1.2f + shore * 0.12f : Mathf.Lerp(-1.2f, 0f, Smooth(0f, 13f, shore));
            if (shore < 0f) return Mathf.Max(-4f, h);
            float road = RoadAway(x, z), free = Smooth(5f, 17f, road) * Smooth(6f, 24f, shore) * Smooth(15f, 26f, Mathf.Max(Mathf.Abs(x - Strip.x), (Mathf.Abs(z - Strip.z) - 30f)));
            for (int i = 0; i < Pads.GetLength(0) && free > 0f; i++) free *= Off(V(x, 0, z), Pads[i, 0], Pads[i, 1], Pads[i, 2], Pads[i, 3]);
            if (free > 0f) h += free * (Mathf.PerlinNoise(x * 0.035f + 20f, z * 0.035f + 7f) * 11f + Mathf.PerlinNoise(x * 0.11f, z * 0.11f) * 1.6f);
            // The volcano, with a hole in the top
            float v = Mathf.Sqrt((x - Volcano.x) * (x - Volcano.x) + (z - Volcano.z) * (z - Volcano.z));
            if (v >= 34f) return h;
            float cone = Mathf.Pow(Mathf.Clamp01(1f - v / 34f), 1.35f) * 40f;
            if (v < 7.5f) cone = Mathf.Min(cone, 24f + (v - 3f) * 1.4f);
            return h + cone * Smooth(4f, 9f, road);
        }

        static Vector3 G(float x, float z, float up = 0f) => V(x, High(x, z) + up, z);

        protected override void BuildGeometry()
        {
            Id = "island";
            Sky = new Color(0.24f, 0.56f, 0.95f); Horizon = new Color(0.8f, 0.93f, 0.98f); Below = new Color(0.1f, 0.45f, 0.6f);
            SunAngles = new Vector3(50f, -30f, 0f); SunColor = new Color(1f, 0.95f, 0.82f); Clouds = 0.5f;
            Fog = true; FogColor = new Color(0.72f, 0.88f, 0.95f); FogStart = 150f; FogEnd = Whole ? 640f : 420f; Far = Whole ? 640f : 400f;
            Roam = Whole ? new Bounds(V(-16, 6f, -50f), V(536f, 34f, 356f)) : new Bounds(V(0, 6f, 0), V(214f, 34f, 214f));
            if (Whole) Roam2 = new Bounds(V(-50f, 6f, 348f), V(532f, 30f, 226f));
            RoamDetail = Whole ? 0.42f : 0.34f;
            FallY = -9f; OpenSea = -0.85f;
            PlaneRoom = 40f;
            Forget();
            _roads.Clear(); _sorted = 0;
            _road = new Track(Loop, true, 3f);
            _roads.Add(_road);
            if (Whole) { _roads.Add(new Track(EastRoad, false, 3f)); _roads.Add(new Track(FortRoad, false, 3f)); MoreRoads(); }

            if (Whole) { Ground(-292, 252, -236, 132); Ground(-324, 228, 226, 470); }
            else Ground(-132, 132, -132, 132);
            Box("Sea", V(-620, -0.95f, -560), V(560, -0.85f, 800), "Water", false, false);
            Fence(Whole ? -330 : -132, Whole ? 252 : 128, Whole ? -250 : -128, Whole ? 474 : 128, -6, 90);
            foreach (var r in _roads) Road(r);
            RoadPoints.Clear();
            foreach (var r in _roads) for (int i = 4; i < r.P.Length - 4; i += 5) RoadPoints.Add(G(r.P[i].x, r.P[i].z, 0.05f));
            TownStreet();
            Harbour();
            Lighthouse();
            FarmYard();
            Airstrip();
            Crater();
            BeachBar();
            Camping();
            if (Whole) { East(); Fort(); Dens(); More(); }
            Wild();
            Work();

            Spawn = new Pose(G(0, -44f, 0.1f), Quaternion.Euler(0, 180f, 0));
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(G(-10.5f + i * 3f, -46f, 0.1f));
            if (Whole) foreach (var at in new[] { "motel", "bureau", "camp", "villa", "village" }) RunnerSpawns.Add(Spots[at]);
            RunnerSpawns.Add(G(62, 2f, 0.1f)); RunnerSpawns.Add(G(-58, 10f, 0.1f)); RunnerSpawns.Add(G(-62, -64f, 0.1f)); RunnerSpawns.Add(G(56, 70f, 0.1f));
            MonsterSpawns.Add(G(56, 70, 0.1f)); HillSpots.Add(G(0, -62f, 0.1f)); HillSpots.Add(G(62, 6f, 0.1f)); HillSpots.Add(G(-62, 10f, 0.1f));
            foreach (var j in Jobs) if (j.Kind == JobKind.Gather) ItemSpots.Add(j.Way[0]);
            Centre = G(0, -62f);
        }

        void Ground(float x0, float x1, float z0, float z1)
        {
            Land(High, x0, x1, z0, z1, 4f, "Grass", (x, z) => 0.84f + 0.16f * Mathf.PerlinNoise(x * 0.05f + 3f, z * 0.05f + 9f), (x, z) => Whole && Shore(x, z) < -26f);
            Cover("Sand", x0, x1, z0, z1, (x, z) => { float s = Shore(x, z); return s < -26f ? -1f : 11f - s; });
            if (z0 < 0f) Cover("Rock", -28, 40, 32, 100, (x, z) => 23f - Vector2.Distance(new Vector2(x, z), new Vector2(Volcano.x, Volcano.z)));
        }

        /// <summary>The same ground again a finger higher where it's something else than grass.</summary>
        void Cover(string mat, float x0, float x1, float z0, float z1, System.Func<float, float, float> inside)
        {
            const float Step = 4f;
            // It dips under the grass at its edge: that makes a smooth line instead of steps.
            System.Func<float, float, bool> here = (x, z) => inside(x, z) > 0f;
            for (float bx = x0; bx < x1; bx += 68) for (float bz = z0; bz < z1; bz += 68)
            {
                var v = new List<Vector3>(); var t = new List<int>();
                for (float x = bx; x < bx + 68 && x < x1; x += Step) for (float z = bz; z < bz + 68 && z < z1; z += Step)
                {
                    if (!here(x, z) && !here(x + Step, z) && !here(x, z + Step) && !here(x + Step, z + Step)) continue;
                    int a = v.Count;
                    foreach (var c in new[] { V(x, 0, z), V(x, 0, z + Step), V(x + Step, 0, z + Step), V(x + Step, 0, z) }) v.Add(G(c.x, c.z, Mathf.Clamp(inside(c.x, c.z) * 0.05f, -0.2f, 0.05f)));
                    int i = Mathf.RoundToInt((x - (mat == "Rock" ? Whole ? -292f : -132f : x0)) / Step), k = Mathf.RoundToInt((z - (mat == "Rock" ? Whole ? -236f : -132f : z0)) / Step);
                    if ((i % 40 + k % 40) % 2 == 0) t.AddRange(new[] { a, a + 1, a + 2, a, a + 2, a + 3 }); else t.AddRange(new[] { a, a + 1, a + 3, a + 3, a + 1, a + 2 });
                }
                if (t.Count > 0) Piece("Ground " + mat, v, t, mat, false, true);
            }
        }

        void Road(Track road)
        {
            const float Half = 3f;
            int n = road.P.Length, last = road.Loop ? n : n - 1;
            float up = road == _road ? 0.07f : 0.06f;
            for (int from = 0; from < last; from += 24)
            {
                int many = Mathf.Min(24, last - from);
                var v = new List<Vector3>(); var t = new List<int>();
                for (int k = 0; k <= many; k++)
                {
                    int i = road.Wrap(from + k);
                    Vector3 r = road.Right(i);
                    for (int s = -1; s <= 1; s++) { Vector3 p = road.P[i] + r * Half * s; p.y = High(p.x, p.z) + up; v.Add(p); }
                    if (k == many) break;
                    int a = k * 3;
                    for (int j = 0; j < 2; j++) t.AddRange(new[] { a + j, a + j + 3, a + j + 4, a + j, a + j + 4, a + j + 1 });
                }
                Piece("Road", v, t, "Tarmac", true, true);
            }
            var m = new Mason(Geo, "Lines", Vector3.zero, 0f) { Grime = 0f };
            for (int i = road.Loop ? 0 : 2; i < last - (road.Loop ? 0 : 2); i += 3)
            {
                int j = road.Wrap(i + 1);
                Vector3 a = road.P[i], b = road.P[j], ra = road.Right(i) * 0.08f, rb = road.Right(j) * 0.08f;
                a.y = High(a.x, a.z) + 0.085f; b.y = High(b.x, b.z) + 0.085f;
                m.Quad("LineWhite", a - ra, b - rb, b + rb, a + ra, false);
            }
            m.Done();
        }

        static bool OnRoad(Vector3 p, float d) { foreach (var road in _roads) foreach (var q in road.P) { float x = q.x - p.x, z = q.z - p.z; if (x * x + z * z < d * d) return true; } return false; }

        static readonly List<Vector3> _built = new List<Vector3>();
        static void Built(float x, float z, float r) => _built.Add(V(x, r, z));

        static readonly Color[] Fronts = { new Color(0.93f, 0.85f, 0.55f), new Color(0.86f, 0.62f, 0.58f), new Color(0.62f, 0.76f, 0.86f), new Color(0.68f, 0.78f, 0.62f), new Color(0.9f, 0.89f, 0.85f), new Color(0.91f, 0.74f, 0.58f) };

        /// <summary>Somebody's house, with everything in it. It stands on level ground (Pads).</summary>
        void Home(bool tall, float x, float z, float yaw, int seed)
        {
            Vector3 o = G(x, z, 0.01f);
            Prop(tall ? "Townhouse" : "Cottage", o, yaw, true, null, "HouseA", Fronts[seed % Fronts.Length]);
            Rooms((a, y, deep) => o + Quaternion.Euler(0, yaw, 0) * V(a, y, -deep), yaw, 0f, tall, seed);
            Built(x, z, 8.5f);
        }

        void TownStreet()
        {
            // Two rows with the road between them, and a square with a fountain
            Home(true, -33, -34, 180, 0); Home(false, -22, -34, 180, 1); Shopfront("PIZZA", Goods.Food, -11, -34, 180, "HatChef", "FaceMoustache", "", V(-11, 0, -44f));
            Home(true, 0, -34, 180, 4); Shopfront("HATS", Goods.Rest, 11, -34, 180, "HatTop", "FaceMonocle", "SuitGrey", V(11, 0, -44f)); Home(false, 22, -34, 180, 3); Home(true, 33, -34, 180, 6);
            Shopfront("TOY SHOP", Goods.Rest, -35, -67, 0, "HatPropeller", "Face3D", "HawaiiTeal", V(-35, 0, -59)); Home(false, -24, -67, 0, 5); Shopfront("TAXI", Goods.Rides, -13, -67, 0, "HatCap", "", "HawaiiRed", V(-13, 0, -58.4f));
            Shopfront("FISH", Goods.Food, 22, -67, 0, "HatCaptain", "FaceBeard", "Dungarees", V(22, 0, -59)); Home(false, 33, -67, 0, 2);
            Round("Square", G(4.5f, -66f, -0.35f), 8.5f, 0.8f, "Concrete", true, true);
            Prop("Fountain", G(4.5f, -66f, 0.05f), 0f); Built(4.5f, -66f, 9f);
            for (int i = 0; i < 6; i++) { Vector3 p = G(4.5f, -66f, 0.05f) + Quaternion.Euler(0, 30f + i * 60f, 0) * V(0, 0, 6.8f); Prop(i % 2 == 0 ? "Bench" : "Palm", p, 30f + i * 60f + 180f); }
            for (int i = 0; i < 8; i++) Prop("LampPost", G(-34f + i * 10f, -46.6f + (i % 2) * -9.4f), i % 2 == 0 ? 180f : 0f);
            Halt(0, 14f, -45.6f); Halt(1, 53f, 14f); Halt(2, 62f, 62f); Halt(3, -41f, 40f); Halt(4, -41f, -28f); Leave(SpawnItem.Bus, G(22f, -51.2f, 0.1f), 93f); Prop("Mailbox", G(-16.5f, -41.6f), 180f); Prop("Hydrant", G(-29f, -58.4f), 0f); Prop("Dumpster", G(16.4f, -30f), 0f);
            Leave(SpawnItem.Car, G(-6f, -45f, 0.1f), 90f); Leave(SpawnItem.Escooter, G(9f, -46f, 0.1f), 0f); Leave(SpawnItem.Ebike, G(-5f, -58.4f, 0.1f), 90f); Leave(SpawnItem.Skateboard, G(2f, -46f, 0.1f), 0f);
        }

        void Harbour()
        {
            var m = new Mason(Geo, "Pier", V(0, 0, 0), 0f);
            m.Box("Plank", -3f, -0.25f, -128f, 3f, 0.02f, -88f); m.Box("Plank", -16f, -0.25f, -118f, -3f, 0.02f, -112f); m.Box("Plank", 3f, -0.25f, -118f, 16f, 0.02f, -112f);
            for (float z = -127f; z < -88f; z += 5f) foreach (int s in new[] { -1, 1 }) m.Beam("Bark", V(s * 2.8f, -5f, z), V(s * 2.8f, 0.7f, z), 0.34f);
            for (float x = -15f; x <= 15f; x += 6f) foreach (int s in new[] { -1, 1 }) m.Beam("Bark", V(x, -5f, -115f + s * 2.8f), V(x, 0.7f, -115f + s * 2.8f), 0.34f);
            m.Hexa("Plank", V(-3f, -0.6f, -88f), V(3f, -0.6f, -88f), V(3f, -0.6f, -80f), V(-3f, -0.6f, -80f), V(-3f, 0.02f, -88f), V(3f, 0.02f, -88f), V(3f, 0.05f + High(3f, -80f), -80f), V(-3f, 0.05f + High(-3f, -80f), -80f));
            m.Done();
            // Tied up at the jetty: yours to take
            Moor(SpawnItem.Speedboat, 17.8f, -116f, 180f); Moor(SpawnItem.Jetski, -17.4f, -114.5f, 180f); Moor(SpawnItem.Dinghy, 13.2f, -120.2f, 90f); Moor(SpawnItem.Swan, -13f, -120.2f, 270f);
            NoNav(Prop("FishingBoat", V(-12f, -0.9f, -108.6f), 180f)); NoNav(Prop("FishingBoat", V(9f, -0.9f, -108.6f), 176f)); NoNav(Prop("FishingBoat", V(-5.2f, -0.9f, -122.6f), 4f));
            for (int i = 0; i < 5; i++) Prop(i % 2 == 0 ? "Crate" : "Barrel", V(-13f + i * 0.9f, 0.02f, -116.6f), i * 40f);
            Prop("RopeCoil", V(12f, 0.02f, -116.4f), 0f); Prop("PirateAnchor", G(8f, -84f), 30f);
        }

        void Lighthouse()
        {
            Prop("Lighthouse", G(Light.x, Light.z, 0f), 0f); Built(Light.x, Light.z, 7f);
            Lamp(G(Light.x, Light.z, 17.5f), new Color(1f, 0.9f, 0.6f), 26f, 1.2f);
        }

        void FarmYard()
        {
            Prop("Barn", G(66f, 22f), 180f); Built(66, 22, 9f); Sign("FARM", G(66f, 16.96f, 4.3f), 180f, 0.9f, Color.white);
            Home(false, 80f, 6f, 270f, 7); Prop("Silo", G(76f, 24f), 0f); Built(76, 24, 4f); Prop("Windmill", G(86f, 22f), 200f); Built(86, 22, 7f);
            var m = new Mason(Geo, "Farm", V(0, 0, 0), 0f);
            for (int r = 0; r < 7; r++) { if (OnRoad(G(69f + r * 1.9f, -8f), 5f) || OnRoad(G(69f + r * 1.9f, -3f), 5f)) continue; Vector3 a = G(69f + r * 1.9f, -8f, 0.02f), b = G(69f + r * 1.9f, r > 1 ? -0.4f : 3f, 0.02f); m.Beam("Dirt", a, b, 0.7f, false, 0.3f); for (int k = 0; k < 7; k++) Small(Prop(r % 2 == 0 ? "Fern" : "SmallPlant", Vector3.Lerp(a, b, (k + 0.5f) / 7f) + Vector3.up * 0.14f, k * 60f + r * 31f, false)); }
            m.Done();
            for (int i = 0; i < 10; i++) { Vector3 p = G(66f + i * 2f, -9.6f); if (!OnRoad(p, 5f)) Prop("PicketFence", p, 0f); }
            for (int i = 0; i < 6; i++) { Vector3 p = G(55.5f + i % 3 * 2f, 13f + i / 3 * 2.2f); Prop("HayBale", p, i * 31f); }
            Prop("Wagon", G(70f, 11f), 60f);
            Leave(SpawnItem.Horse, G(61f, 10f, 0.1f), 200f); Leave(SpawnItem.Car, G(54f, 9f, 0.1f), 180f);
        }

        void Airstrip()
        {
            float x = Strip.x, z = Strip.z;
            var m = new Mason(Geo, "Runway", V(0, 0, 0), 0f) { Grime = 0.1f };
            m.Box("Tarmac", x - 5.5f, -0.4f, z - 34f, x + 5.5f, 0.09f, z + 34f);
            m.Box("Concrete", x + 5.5f, -0.4f, z - 16f, x + 19f, 0.09f, z + 16f); m.Box("Concrete", x - 20f, -0.4f, z - 4f, x - 5.5f, 0.085f, z + 14f);
            for (int i = 0; i < 9; i++) m.Quad("LineWhite", V(x - 0.2f, 0.1f, z - 28f + i * 6.4f), V(x - 0.2f, 0.1f, z - 25f + i * 6.4f), V(x + 0.2f, 0.1f, z - 25f + i * 6.4f), V(x + 0.2f, 0.1f, z - 28f + i * 6.4f), false);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float a = x - 4.2f + i * 1.6f, b = z + e * 32f; m.Quad("LineWhite", V(a, 0.1f, b - 1.6f), V(a, 0.1f, b + 1.6f), V(a + 0.8f, 0.1f, b + 1.6f), V(a + 0.8f, 0.1f, b - 1.6f), false); }
            // A round hangar, open at both ends
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= 10; i++) { float t = Mathf.PI * i / 10f; Vector3 p = V(x + 13.5f + Mathf.Cos(t) * 4.8f, 0.05f + Mathf.Sin(t) * 5f, 0); if (i > 0) { m.Hexa("Zinc", last + V(0, 0, z - 11f), p + V(0, 0, z - 11f), p + V(0, 0, z - 1f), last + V(0, 0, z - 1f), last * 1f + V(0, 0.18f, z - 11f), p + V(0, 0.18f, z - 11f), p + V(0, 0.18f, z - 1f), last + V(0, 0.18f, z - 1f)); } last = p; }
            m.Done();
            Sign("BANANA AIR", V(x + 13.5f, 5.65f, z - 0.92f), 0f, 1.2f, new Color(1f, 0.85f, 0.2f));
            foreach (float e in new[] { z - 11f, z - 1f }) Box("HangarSign", V(x + 9.9f, 5f, e - 0.06f), V(x + 17.1f, 6.3f, e + 0.06f), "Gunmetal");
            Sign("BANANA AIR", V(x + 13.5f, 5.65f, z - 11.08f), 180f, 1.2f, new Color(1f, 0.85f, 0.2f));
            Prop("AirTerminal", G(x - 24f, z), 90f); Built(x - 24f, z, 9f); Prop("ControlTower", V(x + 14f, 0.05f, z + 15f), 200f);
            Leave(SpawnItem.Plane, V(x - 11.5f, 0.2f, z + 9f), 90f); Leave(SpawnItem.Plane, V(x + 13.5f, 0.2f, z - 6f), 270f); Leave(SpawnItem.GoKart, V(x + 16f, 0.2f, z + 3f), 180f);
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
            for (int i = 0; i < 4; i++) { Prop("BeachHut", G(-76f + i * 6.5f, -62f + i % 2 * 3f), 200f + i * 14f); Built(-76f + i * 6.5f, -62f + i % 2 * 3f, 4f); }
            for (int i = 0; i < 9; i++) { Vector3 p = G(-86f + i * 4.6f, -78f + i % 3 * 3.4f, 0.02f); if (Shore(p.x, p.z) > 3f) Prop("Parasol", p, i * 40f); }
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
            foreach (var b in new[] { V(Volcano.x, 25, Volcano.z), V(Camp.x, 9, Camp.z), V(Beach.x, 17, Beach.z), V(66, 9, 10), V(76, 9, -4) }) _built.Add(b);
            Grow(300, 0, 0, 108f, 31);
            if (Whole) { Grow(150, 150f, 4f, 84f, 32); Grow(170, 0, 330f, 94f, 33); Grow(130, 148f, -128f, 86f, 34); Grow(170, -170f, 10f, 100f, 35); Grow(230, 118f, 358f, 94f, 36); Grow(60, -230f, 325f, 78f, 37); }
        }

        void Grow(int many, float cx, float cz, float far, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < many; i++)
            {
                float a = i * 2.39996f + seed, r = Mathf.Sqrt((i + 0.5f) / many) * far, x = cx + Mathf.Cos(a) * r, z = cz + Mathf.Sin(a) * r, shore = Shore(x, z);
                float size = 0.85f + (float)rng.NextDouble() * 0.6f;
                if (shore < 3f || cx > 0f && cz < 50f && x * x + z * z < 108f * 108f || cz > 340f && x * x + (z - 330f) * (z - 330f) < 94f * 94f || cx < -160f && cz < 50f && x * x + z * z < 104f * 104f || RoadAway(x, z) < 5.5f || Mathf.Abs(x - Strip.x) < 21f && Mathf.Abs(z - Strip.z) < 38f || Mathf.Abs(x) < 5f && z < -60f && z > -140f) continue;
                bool free = true;
                foreach (var b in _built) free &= (b.x - x) * (b.x - x) + (b.z - z) * (b.z - z) > b.y * b.y;
                foreach (var g in Garage) free &= (g.At.position.x - x) * (g.At.position.x - x) + (g.At.position.z - z) * (g.At.position.z - z) > 9f;
                if (!free) continue;
                string what = shore < 16f ? "Palm" : i % 5 == 0 ? "Boulder" : i % 5 == 1 ? "Bush" : i % 7 == 0 ? "Palm" : "Tree";
                Prop(what, G(x, z, -0.08f), i * 53f).transform.localScale = Vector3.one * size;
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
            job("BANK JOB", "A barrel of gold for the lighthouse keeper", JobKind.Carry, SpawnItem.Barrel, G(9, -42.5f, 0.1f), G(76, -56, 0.1f), 240, 40);
            job("COLD FEET", "The snowman wants to see the sea", JobKind.Carry, SpawnItem.Snowman, G(27, -42.5f, 0.1f), G(-1.5f, -79, 0.1f), 150, 40);
            job("BIG DUCK", "One duck, to the farm. It's growing.", JobKind.Carry, SpawnItem.BigDuck, G(-31, -60, 0.1f), G(58, 6, 0.1f), 280, 45);
            job("TOILET EMERGENCY", "The campsite needs one. Quickly.", JobKind.Carry, SpawnItem.Toilet, G(38.5f, -58.6f, 0.1f), G(64, 66, 0.1f), 200, 45);
            job("COOL BOX", "A fridge for the beach bar", JobKind.Carry, SpawnItem.Fridge, G(50, -36, 0.1f), G(-70, -66, 0.1f), 300, 50);
            job("WOBBLY", "Take the jelly to the airstrip in one piece", JobKind.Carry, SpawnItem.JellyCube, G(60, 13, 0.1f), G(-57, 18, 0.1f), 300, 50);
            job("HARVEST", "A big boulder of a pumpkin for the fish shop", JobKind.Carry, SpawnItem.Boulder, G(72, -4, 0.1f), G(20, -60, 0.1f), 260, 40);
            var r = job("ROAD TRIP", "Once round the island, through every ring", JobKind.Rings, SpawnItem.Car, G(5, -46.5f, 0.1f), Vector3.zero, 150, 60); r.Way = Along(4, 14, _road.P.Length / 14);
            r = job("SHORT CUT", "To the farm before the milk goes off", JobKind.Rings, SpawnItem.Car, G(37, -47, 0.1f), Vector3.zero, 45, 35); r.Way = Along(14, 7, 5);
            r = job("SKY MAIL", "Fly the plane through the rings", JobKind.Rings, SpawnItem.Plane, G(-62.4f, 14, 0.1f), Vector3.zero, 150, 70);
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
            if (Whole) FarWork(job);
        }
    }
}
