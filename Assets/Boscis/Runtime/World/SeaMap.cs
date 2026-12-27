using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The high seas. The ship never moves: the sea does, and whatever you meet comes to you. Five islands take turns at the pier on the right,
    /// the ship with the black sails comes up on the left.
    /// </summary>
    public class SeaMap : PirateShipMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public const int Isles = 5, Harbour = 4;
        public const float Away = 260f, FoeX = -23f;
        public static readonly string[] Names = { "BANANA COVE", "SKULL ISLAND", "SMUGGLERS' ROCK", "THE OLD TEMPLE", "PORT PROBOSCIS" };

        /// <summary>Where the chests and barrels lie on an island, where whoever guards it waits, and where the pier starts.</summary>
        public static readonly Vector3[] Spots = { V(33f, 0, -10f), V(44f, 0, -15f), V(50f, 0, 2f), V(43f, 0, 14f), V(31f, 0, 15f), V(37f, 0, 21f), V(30f, 0, -17f), V(39f, 0, 5f), V(48f, 0, -7f) };
        public static readonly Vector3[] Guards = { V(43f, 0, -4.5f), V(40f, 0, 16.5f), V(34.5f, 0, 0), V(48f, 0, -12f) }; // two metres clear of what stands on any of the islands
        public static readonly Vector3 Wheel = V(0, 7.2f, -8.2f), Hold = V(0, 3.05f, 0.9f), PierEnd = V(27.5f, 0, 0);
        public static readonly Vector3[] Cannons = { V(-4f, 3f, 3.4f), V(4f, 3f, 3.4f), V(-4f, 3f, 9f), V(4f, 3f, 9f) };
        /// <summary>Where a cannonball can come through the deck.</summary>
        public static readonly Vector3[] Weak = { V(-2.3f, 3.03f, -4.9f), V(2.3f, 3.03f, -1.4f), V(-2.5f, 3.03f, 3.6f), V(2.2f, 3.03f, 5.6f), V(-1.6f, 3.03f, 10.8f), V(1.7f, 3.03f, 9.6f), V(0.2f, 3.03f, 13.4f), V(-2.9f, 3.03f, 0.4f) };

        readonly Transform[] _isle = new Transform[Isles];
        Transform _land, _foe;
        public Transform Foe => _foe;
        public static SeaMap Now { get; private set; }

        /// <summary>How high an island is here (the sea is 0).</summary>
        public static float High(float x, float z)
        {
            float a = (x - 39f) / 20f, b = (z - 1f) / 26f, r = Mathf.Sqrt(a * a + b * b) + 0.05f * Mathf.Sin(Mathf.Atan2(b, a) * 5f + 1f);
            float s = Mathf.Clamp01((1f - r) / 0.42f);
            s = s * s * (3f - 2f * s);
            float hill = Mathf.Exp(-((x - 50f) * (x - 50f) + (z + 5f) * (z + 5f)) / 60f) * 3.4f;
            return -2.2f + 5.2f * s + (0.16f * Mathf.Sin(x * 0.45f) * Mathf.Cos(z * 0.37f) + hill) * s;
        }
        public static Vector3 On(Vector3 p) => new Vector3(p.x, High(p.x, p.z) + 0.03f, p.z);

        /// <summary>The waves, the same sum as in the shader.</summary>
        public static float Wave(float x, float z, Vector4 sea)
        {
            float t = Time.timeSinceLevelLoad;
            x += sea.x; z += sea.y;
            return (Mathf.Sin(x * 0.11f + z * 0.17f + t * 0.9f) + 0.6f * Mathf.Sin(x * 0.23f - z * 0.13f + t * 1.3f) + 0.3f * Mathf.Sin(z * 0.41f + t * 1.9f)) * sea.z;
        }

        protected override void BuildGeometry()
        {
            Id = "highseas";
            Sky = new Color(0.20f, 0.47f, 0.82f); Horizon = new Color(0.84f, 0.91f, 0.95f); Below = new Color(0.08f, 0.30f, 0.44f);
            Ambient = new Color(0.60f, 0.63f, 0.70f); SunAngles = V(38f, -62f, 0);
            Centre = V(0, 3, 0);
            Fence(-13f, 62f, -34f, 40f, -4f, 45f);
            NoNav(Box("SeaFloor", V(-60, -5f, -70), V(80, -4.5f, 70), "Sand"));
            Ship(false);
            var ship = Geo;

            _land = Holder("Land");
            Land(High, 17f, 61f, -27f, 29f, 1.1f, "Sand", (x, z) => 0.90f + 0.10f * Mathf.Sin(x * 0.9f + z * 0.6f));
            Land((x, z) => High(x, z) + Mathf.Clamp((0.62f - Mathf.Sqrt((x - 41f) * (x - 41f) / 380f + (z - 1f) * (z - 1f) / 520f) + 0.06f * Mathf.Sin(x * 1.1f) * Mathf.Sin(z * 0.8f)) * 1.4f, -0.4f, 0.07f), 23f, 59f, -21f, 23f, 1.1f, "Grass", (x, z) => 0.82f + 0.14f * Mathf.Sin(x * 0.5f - z * 0.7f));
            // The pier, on tarred piles
            for (int i = 0; i < 25; i++) Box("Pier", V(5.15f + i * 0.88f, 2.86f, -1.15f - (i * 7 % 3) * 0.04f), V(5.98f + i * 0.88f, 3f, 1.15f + (i * 5 % 3) * 0.05f), "Plank");
            foreach (int s in new[] { -1, 1 }) { NoNav(Box("PierBeam", V(5.1f, 2.62f, s * 0.85f - 0.09f), V(27f, 2.86f, s * 0.85f + 0.09f), "Bark")); for (int i = 0; i < 6; i++) NoNav(Round("Pile", V(7f + i * 3.6f, 0.4f, s * 1.0f), 0.14f, 5.8f, "Bark")); }
            Prop("ShipLamp", V(7f, 3.3f, 1.0f), 0, false); Prop("ShipLamp", V(21.4f, 3.3f, -1.0f), 0, false);
            foreach (var p in new[] { V(26f, 0, 9f), V(28f, 0, -9f), V(33f, 0, 19f), V(52f, 0, 14f), V(37f, 0, -19f), V(55f, 0, 4f) }) Tree("Palm", p, 1.5f);

            for (int k = 0; k < Isles; k++) { _isle[k] = Holder(Names[k]); Dress(k); }

            // Black sails
            _foe = Holder("Foe");
            NoNav(Prop("ShipBody", Vector3.zero, 0)); Prop("Rigging", V(0, 3f, 6.5f), 0, false);
            foreach (float z in new[] { 6.5f, -3f }) { NoNav(Prop("Mast", V(0, 3f, z), 0, false)); Prop("TornSails", V(0, 3f, z), 0, false, null, "Sail", new Color(0.10f, 0.09f, 0.10f)); Prop("JollyRoger", V(0.08f, 22.35f, z), 18f, false); }
            foreach (float z in new[] { -4.6f, 3.4f, 9f }) Prop("ShipCannon", V(4f, 3f, z), 90f, false);
            NoNav(Box("FoeDeck", V(-4.9f, 2.6f, -14f), V(4.9f, 3f, 13f), "Deck")).GetComponent<Renderer>().enabled = false;
            Prop("ShipWheel", V(0, 6.25f, -8.2f), 0, false); NoNav(Box("FoeAft", V(-5f, 3f, -14f), V(5f, 6.25f, -7f), "ShipHull"));
            _foe.gameObject.SetActive(false); // it's built where our own ship lies: out of the way while they work out where you can walk

            Geo = ship;
            Spawn = new Pose(V(0, 3.02f, 1.8f), Quaternion.identity);
            foreach (var p in new[] { V(-2.4f, 3.02f, 1.5f), V(2.4f, 3.02f, 3f), V(-2.4f, 3.02f, 8f), V(2f, 3.02f, 10f), V(0, 6.27f, -10f), V(2.6f, 3.02f, -2.4f), V(-2.6f, 3.02f, -3.4f), V(0, 3.02f, 11.6f) }) RunnerSpawns.Add(p);
            foreach (var g in Guards) MonsterSpawns.Add(On(g));
            HillSpots.AddRange(new[] { V(0, 3.02f, 2f), V(0, 6.27f, -10.5f), On(V(39f, 0, 0)) });
            foreach (var s in Spots) ItemSpots.Add(On(s));
        }

        Transform Holder(string name)
        {
            var h = new GameObject(name).transform;
            h.SetParent(transform, false);
            var b = h.gameObject.AddComponent<Rigidbody>();
            b.isKinematic = true;
            Geo = new GameObject("Things").transform;
            Geo.SetParent(h, false);
            return h;
        }

        void Tree(string what, Vector3 at, float scale)
        {
            at = On(at) + Vector3.down * 0.08f;
            Prop(what, at, at.x * 31f + at.z * 17f, false).transform.localScale = Vector3.one * scale;
            Round("Trunk", at + Vector3.up * 1.1f, 0.2f, 2.2f, "Bark").GetComponent<Renderer>().enabled = false;
        }
        GameObject Stand(string what, float x, float z, float yaw, bool solid = true) => NoNav(Prop(what, On(V(x, 0, z)), yaw, solid));

        /// <summary>What makes an island that island. Big things always stand in the same four places, so everybody can walk round them everywhere.</summary>
        void Dress(int k)
        {
            Vector3 a = V(37f, 0, -13.5f), b = V(47f, 0, 10f), c = V(35.5f, 0, 11.5f), top = V(52f, 0, -5f);
            switch (k)
            {
                case 0:
                    Stand("BeachHut", a.x, a.z, 10f); Stand("BeachHut", c.x, c.z, 200f); Stand("FishingBoat", b.x, b.z, 70f);
                    foreach (var p in new[] { V(29f, 0, 6f), V(30.5f, 0, -6f), V(43f, 0, 3f) }) Stand("Parasol", p.x, p.z, p.x * 40f);
                    for (int i = 0; i < 5; i++) Tree(i % 2 == 0 ? "Palm" : "JungleTree", top + V(Mathf.Sin(i * 1.3f) * 3f, 0, Mathf.Cos(i * 1.3f) * 3f), i % 2 == 0 ? 1.7f : 0.7f);
                    for (int i = 0; i < 14; i++) Prop("Fern", On(V(36f + i * 7 % 15, 0, -16f + i * 11 % 29)), i * 50f, false);
                    break;
                case 1:
                    NoNav(Prop("SkullRock", On(top) + Vector3.up * 2.4f, -90f));
                    Stand("GibbetCage", a.x, a.z, 0); Stand("SubWreck", b.x, b.z, 30f); Stand("DeadTree", c.x, c.z, 60f);
                    for (int i = 0; i < 9; i++) Prop(i % 3 == 0 ? "DeadTree" : "Skeleton", On(V(29f + i * 5 % 19, 0, -15f + i * 13 % 31)), i * 77f, false);
                    foreach (var p in new[] { V(31f, 0, 2.6f), V(31f, 0, -2.6f), V(45f, 0, -8f) }) { Stand("Brazier", p.x, p.z, 0); Lamp(On(p) + Vector3.up * 1.4f, new Color(1f, 0.55f, 0.2f), 9f, 1.6f); }
                    break;
                case 2:
                    Stand("GangShed", a.x, a.z, 20f); Stand("WatchTower", top.x - 1f, top.z, 0); Stand("Tent", b.x, b.z, 230f); Stand("Tent", c.x, c.z, 160f);
                    for (int i = 0; i < 10; i++) Stand(i % 3 == 0 ? "RumBarrel" : "Crate", 34f + i * 3 % 14, -4f + i * 7 % 17 * 1.1f - 1f, i * 33f);
                    Stand("GunRack", a.x + 4.2f, a.z + 1f, 200f); Stand("Brazier", 41f, 1f, 0); Lamp(On(V(41f, 0, 1f)) + Vector3.up * 1.4f, new Color(1f, 0.6f, 0.25f), 9f, 1.4f);
                    break;
                case 3:
                    NoNav(Prop("Statue", On(top) + Vector3.down * 0.1f, -90f)).transform.localScale = Vector3.one * 3.2f;
                    foreach (var p in new[] { a, b, c }) Stand("CastleTower", p.x, p.z, 0).transform.localScale = Vector3.one * 0.32f;
                    for (int i = 0; i < 6; i++) { float q = -0.9f + i * 0.36f; Stand("MallColumn", 44f + Mathf.Cos(q + 3.14f) * 7f, -2f + Mathf.Sin(q + 3.14f) * 9f, i * 20f); }
                    for (int i = 0; i < 6; i++) Tree("JungleTree", V(32f + i * 9 % 22, 0, i % 2 == 0 ? -18f + i : 17f + i * 0.5f), 0.7f);
                    foreach (var p in new[] { V(48f, 0, -1f), V(48f, 0, -9f) }) { Stand("Brazier", p.x, p.z, 0); Lamp(On(p) + Vector3.up * 1.4f, new Color(0.4f, 1f, 0.6f), 9f, 1.4f); }
                    break;
                default:
                    Stand("Lighthouse", top.x, top.z, -90f); Stand("Cottage", a.x, a.z, 0); Stand("Cottage", b.x, b.z, 235f); Stand("Booth", c.x, c.z, 200f);
                    Stand("Booth", 33f, -4.4f, 20f); Stand("FishingBoat", 25f, 12f, 100f);
                    foreach (var p in new[] { V(30f, 0, 3f), V(38f, 0, -5f), V(42f, 0, 5f) }) { Stand("LampPost", p.x, p.z, 0); Lamp(On(p) + Vector3.up * 3f, new Color(1f, 0.85f, 0.55f), 11f, 1.2f); }
                    for (int i = 0; i < 8; i++) Prop(i % 2 == 0 ? "RumBarrel" : "Crate", On(V(29f + i % 4 * 0.9f, 0, i < 4 ? 5.6f : -5.4f)), i * 40f, false);
                    break;
            }
        }

        protected override void AfterBuild()
        {
            Now = this;
            _foe.gameObject.SetActive(true);
            var lamps = Lights.Painted();
            foreach (var h in _isle) Pour(h, lamps);
            Pour(_land, lamps);
            Pour(_foe, lamps);
            bool voyage = Game.Instance != null && Game.Instance.World.Mode == (int)Boscis.Core.GameMode.Pirates;
            Sail(voyage ? -1 : 0, 0f); // building in the Sandbox? Then there's always an island
            Shader.SetGlobalVector("_BoscisSea", new Vector4(0, 0, 0.16f, 0));
            Raid(false, 0f, 0f);
            Waves();
        }
        void OnDestroy() { if (Now == this) Now = null; Shader.SetGlobalVector("_BoscisSea", Vector4.zero); }

        /// <summary>Everything of one island in a few big pieces, that travel with it.</summary>
        static void Pour(Transform holder, List<Stills.Lamp> lamps) => Stills.Merge(holder.GetChild(0), lamps, true);

        /// <summary>Which island is at the pier (-1: none), and how far off it still is.</summary>
        public void Sail(int isle, float off)
        {
            bool any = isle >= 0;
            if (_land.gameObject.activeSelf != any) _land.gameObject.SetActive(any);
            if (any) _land.localPosition = V(0, 0, off);
            for (int i = 0; i < Isles; i++)
            {
                bool on = i == isle;
                if (_isle[i].gameObject.activeSelf != on) _isle[i].gameObject.SetActive(on);
                if (on) _isle[i].localPosition = V(0, 0, off);
            }
        }

        public void Raid(bool on, float off, float sink)
        {
            if (_foe.gameObject.activeSelf != on) _foe.gameObject.SetActive(on);
            if (!on) return;
            float t = Time.time;
            _foe.localPosition = V(FoeX - sink * 3f, Mathf.Sin(t * 0.7f) * 0.22f - sink * 16f, off);
            _foe.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.6f) * 1.2f + sink * 24f, 0, Mathf.Sin(t * 0.8f) * 2f + sink * 30f);
        }

        /// <summary>A net of points for the shader to lift, finer near the ship.</summary>
        void Waves()
        {
            const int N = 84;
            var v = new Vector3[N * N];
            var n = new Vector3[N * N];
            var t = new int[(N - 1) * (N - 1) * 6];
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float a = i / (N - 1f) * 2f - 1f, b = j / (N - 1f) * 2f - 1f;
                    v[j * N + i] = V(Mathf.Sign(a) * Mathf.Pow(Mathf.Abs(a), 1.9f) * 330f, 0, Mathf.Sign(b) * Mathf.Pow(Mathf.Abs(b), 1.9f) * 330f);
                    n[j * N + i] = Vector3.up;
                }
            int k = 0;
            for (int j = 0; j < N - 1; j++)
                for (int i = 0; i < N - 1; i++) { int a = j * N + i; t[k++] = a; t[k++] = a + N; t[k++] = a + N + 1; t[k++] = a; t[k++] = a + N + 1; t[k++] = a + 1; }
            var m = new Mesh { name = "Sea", vertices = v, normals = n, triangles = t };
            var white = new Color32[v.Length];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            m.colors32 = white;
            m.bounds = new Bounds(Vector3.zero, V(700f, 12f, 700f));
            var go = new GameObject("Sea");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("Water");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
