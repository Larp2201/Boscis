using UnityEngine;

namespace Boscis
{
    /// <summary>Two old water towers over the edge of a town, on a summer evening. You start on the roof of the tall one (36 m); a stair winds down round it to a gallery,
    /// and from there a bridge goes over to the low one's roof (20 m). Whoever falls off is dead.</summary>
    public class WaterTowersMap : GameMap
    {
        const float High_ = 36f, Low_ = 20f, X = 31f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>A place on a roof, seen from its middle. The roofs are a little higher in the middle, so rain runs off.</summary>
        static Vector3 Up(bool tall, float x, float z) => V((tall ? -X : X) + x, (tall ? High_ : Low_) + 0.23f - 0.013f * Mathf.Sqrt(x * x + z * z), z);

        protected override void BuildGeometry()
        {
            Id = "watertowers";
            Sky = new Color(0.36f, 0.56f, 0.86f); Horizon = new Color(1f, 0.72f, 0.44f); Below = new Color(0.4f, 0.44f, 0.34f);
            SunAngles = new Vector3(19f, 118f, 0f); SunColor = new Color(1f, 0.76f, 0.48f); SunIntensity = 1.2f; Ambient = new Color(0.62f, 0.58f, 0.62f);
            Clouds = 0.5f; Fog = true; FogColor = new Color(0.86f, 0.7f, 0.58f); FogStart = 70f; FogEnd = 330f;
            Deadly = true; FallY = 1.5f; High = 40f; Centre = V(0, Low_, 0);
            Roam = new Bounds(V(0, 28f, 0), V(100f, 26f, 40f));

            Prop("WaterTowerBig", V(-X, 0, 0), 180f); Prop("WaterTowerLow", V(X, 0, 0), 180f);
            for (int i = 0; i < 5; i++) Prop("TowerBridge", V(-11.2f + i * 6f, Low_ + 0.2f, 0), 0f);
            Roofs();
            Ground();

            Spawn = new Pose(Up(true, 2f, -9f), Quaternion.identity);
            foreach (var p in new[] { new Vector2(-9, -7), new Vector2(9, -6), new Vector2(-10, 5), new Vector2(3, 10), new Vector2(11, 3), new Vector2(-2, -12) }) RunnerSpawns.Add(Up(true, p.x, p.y));
            foreach (var p in new[] { new Vector2(-8, -8), new Vector2(8, 9), new Vector2(10, -5), new Vector2(-3, 11) }) RunnerSpawns.Add(Up(false, p.x, p.y));
            MonsterSpawns.Add(Up(false, 2f, -10f)); MonsterSpawns.Add(Up(false, 11f, 2f));
            HillSpots.Add(Up(true, 0.5f, -5f)); HillSpots.Add(V(0, Low_ + 0.25f, 0)); HillSpots.Add(Up(false, -2f, -5f));
            foreach (var p in new[] { new Vector2(-12, 1), new Vector2(6, 11), new Vector2(12, -4), new Vector2(-5, 9) }) { ItemSpots.Add(Up(true, p.x, p.y)); ItemSpots.Add(Up(false, -p.x, -p.y)); }
            ItemSpots.Add(V(-X, Low_ + 0.25f, 16.7f)); ItemSpots.Add(V(-X, Low_ + 0.25f, -16.7f)); ItemSpots.Add(V(-X - 16.7f, Low_ + 0.25f, 0));
        }


        void Roofs()
        {
            // The tall one
            Prop("RoofHut", Up(true, -4f, 4f) + Vector3.down * 0.06f, 180f);
            Prop("RadioMast", Up(true, 5.5f, 4.5f) + Vector3.down * 0.05f, 20f);
            Prop("RoofPipes", Up(true, -6.4f, -3.4f) + Vector3.down * 0.05f, 60f);
            Prop("TankHatch", Up(true, 6.6f, -4.2f) + Vector3.down * 0.04f, 200f); Prop("TankHatch", Up(true, -10.6f, 8f) + Vector3.down * 0.04f, 60f);
            foreach (var p in new[] { new Vector2(1.5f, 0.5f), new Vector2(-1f, 12.4f), new Vector2(12.4f, 0.4f), new Vector2(-12.6f, -4f) }) Prop("TankVent", Up(true, p.x, p.y) + Vector3.down * 0.04f, p.x * 40f);
            Prop("Crate", Up(true, -6.6f, 5.4f), 14f); Prop("Crate", Up(true, -6.7f, 4.2f), 80f); Prop("RopeCoil", Up(true, -1.4f, 5.6f), 30f); Prop("Barrel", Up(true, 9f, 8.4f), 0f); Prop("Barrel", Up(true, 9.8f, 7.8f), 50f);
            Prop("Tent", Up(true, 0.4f, -10.6f + 21f) + V(-7f, 0, 0), 200f); Prop("Beer", Up(true, 2.6f, 7.4f), 40f, false);
            Prop("Parasol", Up(true, 8.6f, -9f), 0f); Prop("Crate", Up(true, 10.2f, -8.2f), 33f); Prop("Radio", Up(true, 10.2f, -8.2f) + Vector3.up * 0.72f, 200f, false);
            // The low one
            Prop("RoofHut", Up(false, 3.5f, 3.6f) + Vector3.down * 0.06f, 200f);
            for (int i = 0; i < 6; i++) Prop("SolarPanel", Up(false, -9f + i % 3 * 3.4f, 7.6f - i / 3 * 3.4f) + Vector3.down * 0.03f, 180f);
            Prop("RoofPipes", Up(false, 6.4f, -4.4f) + Vector3.down * 0.05f, 100f); Prop("RoofPipes", Up(false, -4.4f, -8.8f) + Vector3.down * 0.05f, 10f);
            Prop("RoofUnit", Up(false, 9.6f, 6.6f), 30f); Prop("RoofUnit", Up(false, 9.4f, -9f), 120f);
            foreach (var p in new[] { new Vector2(0, -1f), new Vector2(12.4f, -2f), new Vector2(-1f, 12.4f), new Vector2(-9f, -4f) }) Prop("TankVent", Up(false, p.x, p.y) + Vector3.down * 0.04f, p.y * 40f);
            Prop("TankHatch", Up(false, 3.4f, -10.4f) + Vector3.down * 0.04f, 10f); Prop("Dumpster", Up(false, 6f, 10.6f), 210f); Prop("Barrel", Up(false, 12.2f, 3.2f), 0f); Prop("Crate", Up(false, -12f, 3.4f), 24f);
            // Lamps for later on
            Lamp(Up(true, -4f, 0.6f) + Vector3.up * 2.4f, new Color(1f, 0.8f, 0.55f), 12f, 1.1f); Lamp(Up(false, 3.5f, 0.4f) + Vector3.up * 2.4f, new Color(1f, 0.8f, 0.55f), 12f, 1.1f);
        }

        static float Hills(float x, float z)
        {
            float far = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - 95f, Mathf.Abs(z) - 88f));
            return -0.02f + far * 0.09f + Mathf.PerlinNoise(x * 0.02f + 7f, z * 0.02f + 3f) * Mathf.Min(14f, far * 0.22f);
        }

        void Ground()
        {
            Land(Hills, -260, 260, -260, 260, 13f, "Grass", (x, z) => 0.8f + Mathf.PerlinNoise(x * 0.05f + 20f, z * 0.05f) * 0.3f);
            foreach (Transform t in Geo) if (t.name == "Land") NoNav(t.gameObject); // nobody gets down here alive
            NoNav(Box("Yard", V(-52, -0.3f, -21), V(52, 0.02f, 21), "Gravel"));
            // The fence, with its gate open
            for (int i = 0; i < 29; i++) { float x = -56f + i * 4f; Prop("Palisade", V(x, 0, 25f), 0f, false); if (i < 13 || i > 15) Prop("Palisade", V(x, 0, -25f), 180f, false); }
            for (int i = 0; i < 12; i++) { Prop("Palisade", V(58f, 0, -23f + i * 4.18f), 90f, false); Prop("Palisade", V(-58f, 0, -23f + i * 4.18f), 270f, false); }
            // The road, and the way in
            NoNav(Box("Road", V(-255, -0.3f, -41), V(255, 0.04f, -33), "Asphalt")); NoNav(Box("Drive", V(-4, -0.3f, -34), V(4, 0.035f, -20), "Asphalt"));
            foreach (float z in new[] { -43.4f, -32.8f }) { NoNav(Box("Path", V(-255, -0.3f, z), V(z < -40f ? 255 : -4, 0.14f, z + 2.4f), "Concrete")); if (z > -40f) NoNav(Box("Path", V(4, -0.3f, z), V(255, 0.14f, z + 2.4f), "Concrete")); }
            for (int i = -30; i < 30; i++) Deco("Line", V(i * 8f + 4f, 0.045f, -37f), V(3f, 0.01f, 0.14f), "White");
            for (int i = -6; i <= 6; i++) Prop("LampPost", V(i * 26f + 9f, 0.1f, i % 2 == 0 ? -32.4f : -42f), i % 2 == 0 ? 180f : 0f, false);
            Prop("SnubVan", V(9f, 0.02f, -14f), 80f, false); Prop("Car", V(-34f, 0.05f, -39f), 90f, false); Prop("Car", V(52f, 0.05f, -35f), 270f, false);
            // The flats
            Prop("LongFlats", V(-30, 0, -62), 180f, false); Prop("LongFlats", V(32, 0, -62), 180f, false); Prop("LongFlats", V(-96, 0, -62), 180f, false); Prop("LongFlats", V(100, 0, -62), 180f, false);
            Prop("LongFlats", V(-88, 0, 8), 90f, false); Prop("LongFlats", V(12, 0, 60), 0f, false); Prop("LongFlats", V(-52, 0, 66), 8f, false); Prop("LongFlats", V(90, 0, 40), 270f, false);
            var rng = new System.Random(12);
            for (int i = 0; i < 90; i++)
            {
                float a = i * 2.39996f, r = 66f + i * 1.75f;
                float x = Mathf.Cos(a) * r * 1.15f, z = Mathf.Sin(a) * r;
                if (Mathf.Abs(z + 38f) < 9f || Mathf.Abs(z + 62f) < 10f && Mathf.Abs(x) < 128f || Mathf.Abs(x + 88f) < 10f && Mathf.Abs(z - 8f) < 28f || Mathf.Abs(z - 63f) < 11f && x > -80f && x < 40f || Mathf.Abs(x - 90f) < 10f && Mathf.Abs(z - 40f) < 28f || Mathf.Abs(x) < 62f && Mathf.Abs(z) < 28f) continue;
                Prop("Tree", V(x, Hills(x, z) - 0.1f, z), (float)rng.NextDouble() * 360f, false).transform.localScale = Vector3.one * (1.1f + (float)rng.NextDouble() * 0.7f);
            }
            for (int i = 0; i < 26; i++) { float x = -54f + i * 4.3f + (float)rng.NextDouble() * 2f; Prop("Bush", V(x, 0, 27.6f + (float)rng.NextDouble() * 3f), i * 70f, false); }
        }
    }
}
