using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>A cabin in a snowy wood, a frozen lake, and half a kilometre down the road a little town where nobody lives any more.</summary>
    public class CabinMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>The floor of the cabin.</summary>
        public const float Floor = 0.16f;
        public struct Opening { public Vector3 In, Out, At; public float Yaw; public bool Door; }
        /// <summary>The door and the four windows: where the boards go (on the inside), where something stands to break them, and where it lands.</summary>
        public static readonly Opening[] Openings =
        {
            new Opening { At = V(0, 1.24f, 3.32f), In = V(0, Floor, 1.7f), Out = V(0, Floor, 4.7f), Yaw = 180f, Door = true },
            new Opening { At = V(2.7f, 1.61f, 3.32f), In = V(2.7f, Floor, 1.9f), Out = V(2.7f, 0, 4.8f), Yaw = 180f },
            new Opening { At = V(-1.6f, 1.61f, -3.32f), In = V(-1.6f, Floor, -1.9f), Out = V(-1.6f, 0, -4.8f), Yaw = 0f },
            new Opening { At = V(4.32f, 1.61f, -0.3f), In = V(2.9f, Floor, -0.3f), Out = V(5.8f, 0, -0.3f), Yaw = 270f },
            new Opening { At = V(-4.32f, 1.61f, -0.3f), In = V(-2.9f, Floor, -0.3f), Out = V(-5.8f, 0, -0.3f), Yaw = 90f },
        };
        public static readonly Vector3 Stove = V(-2.9f, Floor, -1.5f), Pantry = V(3.4f, Floor, -3.05f), Well = V(11f, 0, 8f), Town = V(0, 0, 66f);
        static readonly Vector3[] Houses = { V(-14f, 0, 56f), V(14f, 0, 55f), V(-14.5f, 0, 76f), V(14f, 0, 77f) };
        /// <summary>Where tins turn up (in the houses and round them), where there's dead wood, and where the stags stand.</summary>
        public static readonly Vector3[] Tins = { V(-14f, 0, 55f), V(-15.6f, 0, 57.4f), V(14f, 0, 54f), V(15.6f, 0, 56.4f), V(-14.5f, 0, 75f), V(-16f, 0, 77f), V(14f, 0, 76f), V(12.6f, 0, 78.2f), V(4.4f, 0, 66f), V(-5f, 0, 84f) };
        public static readonly Vector3[] Woods = { V(-16f, 0, 6f), V(16f, 0, -12f), V(-12f, 0, -17f), V(24f, 0, 12f), V(-23f, 0, 18f), V(20f, 0, 30f), V(-9f, 0, 30f), V(30f, 0, -4f) };
        public static readonly Vector3[] Stags = { V(-38f, 0, 12f), V(37f, 0, 24f), V(-30f, 0, -18f), V(36f, 0, 44f), V(-40f, 0, 62f), V(30f, 0, -22f) };
        public static bool Home(Vector3 p) => Mathf.Abs(p.x) < 4.45f && Mathf.Abs(p.z) < 3.45f && p.y > -0.5f && p.y < 5f;
        public static bool InTown(Vector3 p) => p.z > 42f;

        static float Flat(float x, float z, float cx, float cz, float r) => Mathf.Clamp01((new Vector2(x - cx, z - cz).magnitude - r) / 7f);
        /// <summary>How deep the snow lies.</summary>
        public static float High(float x, float z)
        {
            float h = 1.5f * Mathf.PerlinNoise(x * 0.045f + 7f, z * 0.045f + 3f) + 0.5f * Mathf.PerlinNoise(x * 0.13f + 1f, z * 0.13f + 9f) - 0.25f;
            float k = Flat(x, z, 0, 0, 9f) * Flat(x, z, Well.x, Well.z, 3f) * Flat(x, z, -36f, 38f, 13.5f);
            foreach (var p in Houses) k *= Flat(x, z, p.x, p.z, 7.5f);
            k *= Mathf.Clamp01((Mathf.Abs(x) - 3.6f) / 6f); // the road
            float edge = Mathf.Max(Mathf.Abs(x) - 44f, Mathf.Max(-25f - z, z - 88f)); // and hills all round
            return h * k + (edge > 0f ? edge * edge * 0.045f : 0f);
        }
        public static Vector3 On(Vector3 p) => new Vector3(p.x, High(p.x, p.z), p.z);

        readonly List<GameObject> _logs = new List<GameObject>(), _tins = new List<GameObject>(), _cans = new List<GameObject>();
        GameObject _fire, _flames;
        public static CabinMap Now { get; private set; }

        protected override void BuildGeometry()
        {
            Id = "cabin"; Snowy = true;
            Sky = new Color(0.55f, 0.66f, 0.80f); Horizon = new Color(0.88f, 0.90f, 0.95f);
            Ambient = new Color(0.64f, 0.69f, 0.80f); SunColor = new Color(1f, 0.90f, 0.80f); SunIntensity = 0.95f; SunAngles = V(22f, 148f, 0);
            Fog = true; FogColor = new Color(0.80f, 0.84f, 0.91f); FogStart = 24f; FogEnd = 105f;
            Centre = V(0, 0, 30f);
            Fence(-54f, 54f, -34f, 98f, -3f, 45f);
            Land(High, -56f, 56f, -36f, 100f, 1.6f, "Snow", (x, z) => 0.86f + 0.14f * Mathf.PerlinNoise(x * 0.09f + 2f, z * 0.09f));
            // The road, half blown over: two ruts in the snow
            foreach (int e in new[] { -1, 1 })
                Land((x, z) => High(x, z) + 0.035f, e * 0.85f - 0.34f, e * 0.85f + 0.34f, 7f, 90f, 0.34f, "Snow", (x, z) => 0.40f + 0.34f * Mathf.PerlinNoise(x * 0.8f, z * 0.35f + 4f));
            NoNav(Round("Lake", V(-36f, 0.03f, 38f), 13f, 0.06f, "LakeIce"));

            Prop("LogCabin", Vector3.zero, 0);
            // At home
            Prop("WoodStove", Stove, 90f); Prop("PantryShelf", Pantry, 0f);
            Prop("Bed", V(-3.2f, Floor, 2.2f), 90f); Prop("BedSingle", V(3.5f, Floor, 2.35f), 180f);
            Prop("KitchenTable", V(0.9f, Floor, -1.3f), 0); foreach (int s in new[] { -1, 1 }) Prop("KitchenChair", V(0.9f + s * 1.15f, Floor, -1.3f), -s * 90f, false);
            Prop("Wardrobe", V(-3.9f, Floor, 0.75f), 90f); Prop("GunRack", V(1.55f, 1.5f, -3.28f), 0, false);
            Prop("TableLamp", V(0.9f, Floor + 0.78f, -1.3f), 0, false); Prop("WallPicture", V(-3.3f, 1.8f, -3.3f), 0, false);
            Lamp(V(0.9f, 1.7f, -1.3f), new Color(1f, 0.72f, 0.42f), 7f, 1.5f); Lamp(V(-2.9f, 1.1f, -0.7f), new Color(1f, 0.46f, 0.16f), 5f, 1.6f); Lamp(V(0, 2.2f, 5.0f), new Color(1f, 0.75f, 0.45f), 6f, 1.0f);
            Prop("ShipLamp", V(1.5f, 1.9f, 4.95f), 0, false);
            Prop("LogPile", V(-2.5f, 0.02f, 4.3f), 10f, false); Prop("LogPile", V(-3.2f, 0.02f, 4.3f), -6f, false); Prop("LogPile", V(-2.85f, 0.28f, 4.3f), 3f, false);
            Prop("Snowman", V(-7.6f, 0, 7.4f), 150f); Prop("Well", Well, 25f);
            foreach (var p in Woods) { Prop("Stump", On(p) + V(1.1f, 0, 0.4f), p.x * 9f, false); }

            // Where nobody lives any more
            string[] what = { "Cottage", "Townhouse", "Townhouse", "Cottage" };
            float[] yaw = { 90f, -90f, 90f, -90f };
            for (int i = 0; i < 4; i++)
            {
                var h = Houses[i];
                Prop(what[i], h, yaw[i], true, null, "Roof", Color.white);
                Vector3 f = Quaternion.Euler(0, yaw[i], 0) * Vector3.forward, s = Vector3.Cross(Vector3.up, f);
                float fl = 0.07f;
                Prop("KitchenTable", h + s * 2.2f - f * 1.6f + V(0, fl, 0), yaw[i]);
                Prop("Bed", h - s * 2.6f - f * 1.2f + V(0, fl, 0), yaw[i] + 90f);
                Prop(i % 2 == 0 ? "HomeSofa" : "Armchair", h + s * 2.4f + f * 1.6f + V(0, fl, 0), yaw[i] + 180f, false);
                Prop("Bookcase", h + s * 0.15f - f * 3.45f + V(0, fl, 0), yaw[i], false);
                Lamp(h + V(0, 2f, 0), new Color(0.45f, 0.60f, 0.85f), 8f, 0.7f);
            }
            Prop("ChurchTower", V(0, 0, 92f), 180f); Prop("SnubVan", V(2.4f, 0, 47f), 24f); Prop("Car", V(-3.6f, 0, 70f), 160f);
            Prop("GasPump", V(5.2f, 0, 65f), -90f); Prop("Mailbox", V(-5.6f, 0, 61f), 90f, false); Prop("Fountain", V(0, 0, 66f), 0); Prop("Skeleton", V(-6.2f, 0.1f, 82.6f), 40f, false);
            for (int i = 0; i < 6; i++) Prop("LampPost", V(i % 2 == 0 ? -3.9f : 3.9f, 0, 18f + i * 12f), i % 2 == 0 ? 90f : -90f, false);
            foreach (var p in new[] { V(-7f, 0, 14f), V(8f, 0, 17f), V(-7.5f, 0, 66.5f), V(7.6f, 0, 85f) }) Prop("PicketFence", On(p), p.x * 11f, false);
            Prop("FishingBoat", V(-30f, 0.35f, 31f), 60f); Prop("Tent", On(V(27f, 0, 30f)), 210f); Prop("Brazier", On(V(24f, 0, 27f)), 0, false);

            // The wood
            var r = new System.Random(77);
            var stand = new List<Vector3>();
            for (int i = 0; i < 1500 && stand.Count < 125; i++)
            {
                float x = (float)r.NextDouble() * 104f - 52f, z = (float)r.NextDouble() * 126f - 31f;
                if (Mathf.Abs(x) < 6f && z > 4f || new Vector2(x, z).magnitude < 11f || new Vector2(x + 36f, z - 38f).magnitude < 14.5f || (V(x, 0, z) - Well).magnitude < 4.5f || (V(x, 0, z) - V(27f, 0, 30f)).magnitude < 5f || Mathf.Abs(x) < 24f && z > 46f && z < 88f) continue;
                var p = V(x, 0, z);
                bool near = false;
                foreach (var q in stand) if ((q - p).sqrMagnitude < 13f) near = true;
                foreach (var q in Woods) if ((q - p).sqrMagnitude < 9f) near = true;
                foreach (var q in Stags) if ((q - p).sqrMagnitude < 6f) near = true;
                if (near) continue;
                stand.Add(p);
                float k = 0.72f + (float)r.NextDouble() * 0.6f;
                Tree("SnowPine", p, k, (float)r.NextDouble() * 360f);
                if (stand.Count % 4 == 0) Prop(stand.Count % 8 == 0 ? "DeadTree" : "Boulder", On(p + V(1.9f, 0, 1.2f)), x * 40f, stand.Count % 8 != 0);
            }

            foreach (var p in new[] { V(0, 0, 0.4f), V(1.3f, 0, 0.8f), V(-1.2f, 0, 0.2f), V(-1f, 0, 1.8f), V(1.2f, 0, 2.2f), V(-0.4f, 0, -1.2f) }) RunnerSpawns.Add(p + V(0, Floor + 0.02f, 0));
            MonsterSpawns.Add(On(V(-6f, 0, 88f))); MonsterSpawns.Add(On(V(26f, 0, -20f)));
            foreach (var p in new[] { V(8f, 0, 12f), V(-26f, 0, 26f), V(0, 0, 73f), V(20f, 0, 40f), V(-18f, 0, -10f) }) HillSpots.Add(On(p));
            foreach (var p in Tins) ItemSpots.Add(p.x * p.x > 100f ? p + V(0, 0.1f, 0) : On(p));
            Exit = new Pose(V(0, 0, 26f), Quaternion.Euler(0, 180f, 0));
        }

        /// <summary>A pine: only the trunk is in your way.</summary>
        void Tree(string model, Vector3 p, float k, float yaw)
        {
            var t = Prop(model, On(p), yaw, false);
            t.transform.localScale = Vector3.one * k;
            var c = new GameObject("Trunk") { layer = Layers.World };
            c.transform.SetParent(Geo, false);
            c.transform.localPosition = On(p) + Vector3.up * 2.4f * k;
            var cap = c.AddComponent<CapsuleCollider>();
            cap.radius = 0.24f * k; cap.height = 5f * k;
        }

        protected override void AfterBuild()
        {
            Now = this;
            var s = Dynamic.gameObject.AddComponent<Weather>();
            s.What = Weather.Kind.Snow; s.Much = 70f;
            // What's in the house you can see
            for (int i = 0; i < 8; i++) { var g = Make.Model("LogPile", Dynamic); g.transform.position = Stove + V(0.15f, 0.0f + (i / 2) * 0.27f, 1.05f + (i % 2) * 0.62f) + V(-0.6f, 0, -0.35f); g.transform.rotation = Quaternion.Euler(0, 90f + i * 5f, 0); g.SetActive(false); _logs.Add(g); }
            for (int i = 0; i < 9; i++) { var g = Make.Model("FoodTin", Dynamic); g.transform.position = Pantry + V(-1.25f - (i % 3) * 0.48f, (i / 3) * 0.17f, 0.02f); g.transform.rotation = Quaternion.Euler(0, i * 7f - 20f, 0); g.SetActive(false); _tins.Add(g); }
            for (int i = 0; i < 6; i++) { var g = Make.Model("WaterCan", Dynamic); g.transform.position = Pantry + V(0.35f, 0, 0.55f + (i % 3) * 0.42f) + V(0, i / 3 * 0.47f, 0); g.transform.rotation = Quaternion.Euler(0, 80f + i * 9f, 0); g.SetActive(false); _cans.Add(g); }
        }
        void OnDestroy() { if (Now == this) Now = null; }

        static void Some(List<GameObject> all, int n) { for (int i = 0; i < all.Count; i++) if (all[i].activeSelf != i < n) all[i].SetActive(i < n); }
        public void Stock(int food, int water, int wood) { Some(_tins, food); Some(_cans, water); Some(_logs, wood); }
    }
}
