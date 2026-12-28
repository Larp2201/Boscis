using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Two castles that look at each other over a river, a bridge, a village and a tower nobody owns.</summary>
    public class TwoCastlesMap : WarMap
    {
        protected override float Up(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 66f, Mathf.Abs(z) - 82f), wall = Smooth(0f, 46f, edge);
            float h = Bumps(x, z, 0.04f) * 3f - 0.8f + wall * (14f + 18f * Bumps(x, z, 0.025f));
            foreach (int s in Both) h = Mathf.Lerp(h, 2.2f, 1f - Smooth(20f, 32f, Mathf.Max(Mathf.Abs(x) * 0.82f, Mathf.Abs(z - s * 62f) * 1.05f)));
            h = Mathf.Lerp(h, 1.2f, 1f - Smooth(12f, 20f, Away(x, z, -40f, 6f))); h = Mathf.Lerp(h, 3.4f, 1f - Smooth(7f, 18f, Away(x, z, 40f, -4f)));
            // The river. You can wade through it.
            float r = Mathf.Abs(z - Bed(x));
            return Mathf.Lerp(h, -0.9f, (1f - Smooth(3.2f, 8.5f, r)) * (1f - 0.6f * (1f - Smooth(6f, 13f, Away(x, 0, -40f, 0))) * 0f));
        }
        static float Bed(float x) => Mathf.Abs(x) < 26f ? 3f * Mathf.Sin(x * 0.05f) : (x > 0 ? 1f : -1f) * 2.9f + (x < 0 ? -1f : 1f) * (Mathf.Abs(x) - 26f) * 0.42f;

        protected override void BuildGeometry()
        {
            Id = "war_castle";
            Sky = new Color(0.32f, 0.50f, 0.80f); Horizon = new Color(0.84f, 0.86f, 0.86f); Ambient = new Color(0.60f, 0.62f, 0.62f);
            SunColor = new Color(1f, 0.93f, 0.78f); SunIntensity = 1.15f; SunAngles = new Vector3(36f, 70f, 0); Clouds = 0.6f;
            Fog = true; FogColor = new Color(0.78f, 0.84f, 0.88f); FogStart = 60f; FogEnd = 230f; High = 50f;
            Land(Up, -124, 124, -136, 136, 2f, "Grass", (x, z) => 0.74f + 0.26f * Bumps(x, z, 0.08f));
            var water = Box("River", V(-124, -0.62f, -40), V(124, -0.5f, 40), "Water", false, false); NoNav(water);
            // The bridge.
            var m = new Mason(Geo, "Bridge", V(0, 0, 0), 0f) { Grime = 1.6f };
            for (int i = 0; i < 8; i++) { float a = -10f + i * 2.5f, b = a + 2.5f, ya = 1.7f - a * a * 0.011f, yb = 1.7f - b * b * 0.011f; m.Hexa("Limestone", V(-2.6f, -1.4f, a), V(2.6f, -1.4f, a), V(2.6f, -1.4f, b), V(-2.6f, -1.4f, b), V(-2.6f, ya, a), V(2.6f, ya, a), V(2.6f, yb, b), V(-2.6f, yb, b)); foreach (int s in Both) m.Box("Limestone", s * 2.4f - 0.2f, Mathf.Min(ya, yb) - 0.1f, a, s * 2.4f + 0.2f, Mathf.Max(ya, yb) + 0.75f, b); }
            m.Done();
            foreach (int s in Both) Castle(s);
            // The village.
            foreach (var h in new[] { V(-48, 12, 100), V(-34, 14, 200), V(-50, 0, 60), V(-33, -1, 320) }) Hut(h.x, h.y, h.z);
            Set("Well", -41f, 7.5f, 0); Set("Wagon", -36f, 6f, 60f); Set("Barrel", -45f, 9f, 0); Set("Crate", -46f, 4.4f, 20f);
            // The tower.
            NoNav(Set("CastleTower", 47f, -6f, 30f, true, 0.3f)); foreach (var p in new[] { V(34, -9, 60), V(35.5f, 3, 110), V(42, 4.5f, 170) }) Set("Sandbags", p.x, p.y, p.z);
            foreach (int s in Both) { Set("SiegeTower", s * 13f, s * 31f, s < 0 ? 0f : 180f); Set("Trebuchet", s * -21f, s * 30f, s < 0 ? 0f : 180f); }
            var rng = new System.Random(5);
            for (int i = 0; i < 90; i++)
            {
                float x = -110f + (float)rng.NextDouble() * 220f, z = -122f + (float)rng.NextDouble() * 244f;
                if (Mathf.Abs(x) < 58f && Mathf.Abs(z) < 84f && (Mathf.Abs(x) < 20f || Mathf.Abs(z) < 14f || Mathf.Abs(z) > 38f || Away(x, z, -40, 6) < 19f || Away(x, z, 40, -4) < 17f)) continue;
                if (Mathf.Abs(z - Bed(x)) < 8f) continue;
                if (i % 5 == 0) Rock(x, z, 0.7f + (float)rng.NextDouble(), i); else Fir(x, z, 1.1f + (float)rng.NextDouble() * 0.9f, i);
            }
            Greenery();
            Army(64f);
            HillSpots.Add(On(-41f, 4.5f, 0.1f)); HillSpots.Add(V(0, 1.75f, 0)); HillSpots.Add(On(38f, -4f, 0.1f));
            foreach (var p in new[] { On(-38f, 12f, 0.2f), On(41f, 0.5f, 0.2f), On(0, 24f, 0.1f), On(0, -24f, 0.1f), On(22f, 14f, 0.1f), On(-22f, -14f, 0.1f) }) ItemSpots.Add(p);
            Fence(-60, 60, -80, 80, -5, 60);
            Centre = On(0, 0); PlaneRoom = 50f; Roam = new Bounds(V(0, 6f, 0), V(124f, 40f, 164f)); RoamDetail = 0.25f;
            foreach (int s in Both) foreach (int t in Both) Leave(SpawnItem.Horse, On(t * 15f, s * 58f, 0.15f), s < 0 ? 0f : 180f);
        }

        void Castle(int s)
        {
            float front = s * 45f, back = s * 78f, yaw = s < 0 ? 0f : 180f;
            NoNav(Set("CastleGate", 0, front, yaw, true, 0.1f));
            foreach (int t in Both)
            {
                // Next to the first tower the wall came down: there's always another way in.
                NoNav(Set("CastleWall", t * 10.2f, front, yaw, true, 0.1f)); NoNav(Set("CastleTower", t * 27f, front, yaw, true, 0.2f));
                Set("Sandbags", t * 20f, front - s * 1.2f, 0);
                for (int k = 0; k < 3; k++) NoNav(Set("CastleWall", t * 27f, s * (53.5f + k * 11f), t * 90f, true, 0.1f));
                NoNav(Set("CastleTower", t * 27f, back + s * 4f, yaw, true, 0.2f)); for (int k = 0; k < 2; k++) NoNav(Set("CastleWall", t * (5.6f + k * 11f), back + s * 4f, yaw + 180f, true, 0.1f));
                Set("Tent", t * 13f, s * 73f, yaw, true, 0, Dye(s)); Set("Crate", t * 8f, s * 73f, 20f); Set("Barrel", t * 9.4f, s * 72.4f, 0); Set("Brazier", t * 7f, s * 52f, 0); Lamp(On(t * 7f, s * 52f, 2f), new Color(1f, 0.6f, 0.3f), 8f, 1.4f);
                Standard(t * 7.5f, front - s * 5f, yaw, s, 5.4f);
            }
        }

        void Hut(float x, float z, float yaw)
        {
            var m = new Mason(Geo, "Hut", On(x, z), yaw) { Grime = 1.6f };
            m.Box("Limestone", -2.6f, -0.8f, -2.2f, 2.6f, 0.5f, 2.2f);
            m.Box("HouseA", -2.5f, 0.5f, -2.1f, 2.5f, 2.6f, 2.1f);
            foreach (float bx in new[] { -2.5f, -0.9f, 0.9f, 2.5f }) foreach (int s in Both) m.Beam("Bark", V(bx, 0.5f, s * 2.12f), V(bx, 2.6f, s * 2.12f), 0.16f, false);
            foreach (int s in Both) m.Beam("Bark", V(-2.6f, 2.55f, s * 2.12f), V(2.6f, 2.55f, s * 2.12f), 0.18f);
            m.Hexa("Plank", V(-3f, 2.5f, -2.8f), V(3f, 2.5f, -2.8f), V(3f, 2.5f, 2.8f), V(-3f, 2.5f, 2.8f), V(-3f, 4.6f, -0.1f), V(3f, 4.6f, -0.1f), V(3f, 4.6f, 0.1f), V(-3f, 4.6f, 0.1f));
            NoNav(m.Done());
            NoNav(Prop("RoomDoor", On(x, z) + Quaternion.Euler(0, yaw, 0) * V(-0.45f, 0.5f, 2.14f), yaw, false));
        }
    }

    /// <summary>Boats on the sand, wire and steel, three bunkers on the dune, and a camp behind it.</summary>
    public class LandingMap : WarMap
    {
        static readonly Vector2[] Nests = { new Vector2(-34, 12), new Vector2(0, 14), new Vector2(34, 12) };
        protected override float Up(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 62f, z - 66f), wall = Smooth(0f, 44f, edge) * Smooth(-52f, -20f, z);
            float h = Bumps(x, z, 0.09f) * 0.7f - 0.2f - Smooth(-52f, -92f, z) * 0f;
            if (z < -50f) h -= (-50f - z) * 0.09f;
            // The dune, with three ways up.
            float way = 1f; foreach (float g in new[] { -50f, -17f, 17f, 50f }) way = Mathf.Min(way, Mathf.Abs(x - g) / 5f);
            float dune = 5.2f * Smooth(Mathf.Lerp(-16f, -6f, Mathf.Clamp01(way)), Mathf.Lerp(12f, 3f, Mathf.Clamp01(way)), z);
            h += dune;
            foreach (var n in Nests) h = Mathf.Lerp(h, 5.4f, 1f - Smooth(6.5f, 11f, Away(x, z, n.x, n.y)));
            foreach (int s in Both) h = Mathf.Lerp(h, s < 0 ? 0.35f : 5.2f, 1f - Smooth(9f, 17f, Away(x * 0.8f, z, 0, s * 52f)));
            foreach (var c in Holes) { float d = Away(x, z, c.x, c.y) / c.z; if (d < 1.6f) h += d < 1f ? -c.z * 0.32f * (1f - d * d) : 0.2f * (1f - Smooth(1f, 1.6f, d)); }
            return h + wall * (9f + 12f * Bumps(x, z, 0.03f));
        }
        static readonly Vector3[] Holes = { new Vector3(-24, -28, 3.4f), new Vector3(8, -24, 3.8f), new Vector3(27, -33, 3f), new Vector3(-8, -36, 2.8f), new Vector3(-43, -20, 3.2f), new Vector3(44, -20, 3.6f), new Vector3(-20, 28, 3.2f), new Vector3(22, 30, 3.6f), new Vector3(16, -14, 2.4f) };

        protected override void BuildGeometry()
        {
            Id = "war_beach";
            Sky = new Color(0.44f, 0.50f, 0.58f); Horizon = new Color(0.74f, 0.77f, 0.78f); Ambient = new Color(0.58f, 0.60f, 0.62f);
            SunColor = new Color(0.94f, 0.94f, 0.90f); SunIntensity = 0.8f; SunAngles = new Vector3(38f, 40f, 0); Clouds = 0.95f;
            Fog = true; FogColor = new Color(0.68f, 0.72f, 0.74f); FogStart = 35f; FogEnd = 170f; High = 48f;
            Land(Up, -112, 112, -76, 112, 1f, "Sand", (x, z) => 0.72f + 0.2f * Bumps(x, z, 0.12f) + 0.08f * Smooth(-58f, -40f, z));
            NoNav(Box("Sea", V(-260, -1.0f, -260), V(260, -0.72f, -40), "DarkSea", false, false));
            foreach (float x in new[] { -38f, -19f, 0f, 19f, 38f }) NoNav(Prop("LandingCraft", V(x, -0.5f, -65f + Mathf.Sin(x) * 1.5f), Mathf.Sin(x * 3f) * 6f));
            foreach (var p in new[] { V(-60, -120, 12), V(20, -150, -8), V(90, -130, 20) }) NoNav(Prop("LandingCraft", V(p.x, -0.6f, p.y), p.z, false));
            var rng = new System.Random(6);
            for (int i = 0; i < 44; i++)
            {
                float x = -54f + i % 15 * 7.6f + (float)rng.NextDouble() * 3f, z = -42f + i / 15 * 9f + (float)rng.NextDouble() * 4f;
                Set("TankTrap", x, z, rng.Next(360), true, 0.12f);
            }
            for (int i = 0; i < 24; i++) { float x = -53f + i * 4.6f; if (i % 4 != 3) Set("BarbedWire", x, -13.5f + Mathf.Sin(i) * 1.2f, rng.Next(20) - 10); }
            foreach (var n in Nests)
            {
                NoNav(Set("Bunker", n.x, n.y, 180f, true, 0.05f));
                foreach (int s in Both) { Set("Sandbags", n.x + s * 5.6f, n.y - 1.4f, 0); Set("Sandbags", n.x + s * 6.8f, n.y + 0.8f, 90f); }
                Lamp(On(n.x, n.y, 2.1f), new Color(1f, 0.75f, 0.45f), 6f, 1.2f);
            }
            for (int i = 0; i < 9; i++) { float x = -26f + i * 6.5f; if (i % 3 == 1) Set("Tent", x, 60f, 180f, true, 0, new Color(0.36f, 0.37f, 0.26f)); else Set(i % 2 == 0 ? "Crate" : "Barrel", x, 58f, i * 30f); }
            NoNav(Set("TankWreck", -30f, 34f, 40f)); NoNav(Set("WatchTower", 30f, 40f, 180f)); Set("Jeep", 10f, 40f, 250f); foreach (float x in new[] { -14f, 14f }) { Standard(x, 50f, 180f, 1); Standard(x, -50f, 0f, -1); }
            for (int i = 0; i < 40; i++)
            {
                float x = -100f + (float)rng.NextDouble() * 200f, z = 20f + (float)rng.NextDouble() * 85f;
                if (Mathf.Abs(x) < 57f && z < 64f) continue;
                Fir(x, z, 1.1f + (float)rng.NextDouble() * 0.8f, i);
            }
            for (int i = 0; i < 26; i++) { float x = -56f + (float)rng.NextDouble() * 112f; Rock(x, i % 2 == 0 ? -5f + (float)rng.NextDouble() * 4f : 26f + (float)rng.NextDouble() * 22f, 0.4f + (float)rng.NextDouble() * 0.6f, i); }
            Greenery();
            Army(52f);
            foreach (var n in Nests) HillSpots.Add(On(n.x, n.y + 6f, 0.1f));
            foreach (var p in new[] { On(-10f, 26f, 0.2f), On(12f, 28f, 0.2f), On(-24f, -22f, 0.1f), On(24f, -22f, 0.1f), On(44f, 24f, 0.1f), On(-44f, 24f, 0.1f) }) ItemSpots.Add(p);
            Fence(-57, 57, -60, 64, -6, 55);
            Centre = On(0, 0); PlaneRoom = 45f; Roam = new Bounds(V(0, 5f, 2f), V(118f, 34f, 128f)); RoamDetail = 0.25f;
        }
        protected override void AfterBuild()
        {
            var s = Dynamic.gameObject.AddComponent<Weather>();
            s.What = Weather.Kind.Rain; s.Much = 60f; s.Shells = true; s.Fires = new[] { On(-30f, 34f, 1.7f) };
        }
    }

    /// <summary>A clay town in the desert. You can go into the houses, and up on their roofs.</summary>
    public class DustTownMap : WarMap
    {
        protected override float Up(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 58f, Mathf.Abs(z) - 66f), wall = Smooth(0f, 50f, edge);
            float town = 1f - Smooth(34f, 50f, Mathf.Max(Mathf.Abs(x) * 0.8f, Mathf.Abs(z) * 1.15f));
            float h = Bumps(x, z, 0.035f) * 3.6f - 1f + wall * (10f + 16f * Bumps(x, z, 0.026f));
            h = Mathf.Lerp(h, 0.3f, town);
            foreach (int s in Both) h = Mathf.Lerp(h, 0.5f, 1f - Smooth(10f, 18f, Away(x * 0.8f, z, 0, s * 57f)));
            return h;
        }
        protected override void BuildGeometry()
        {
            Id = "war_desert";
            Sky = new Color(0.36f, 0.56f, 0.84f); Horizon = new Color(0.94f, 0.82f, 0.62f); Ambient = new Color(0.68f, 0.62f, 0.54f);
            SunColor = new Color(1f, 0.90f, 0.70f); SunIntensity = 1.35f; SunAngles = new Vector3(48f, 130f, 0); Clouds = 0.15f;
            Fog = true; FogColor = new Color(0.90f, 0.78f, 0.60f); FogStart = 40f; FogEnd = 180f; High = 45f;
            Land(Up, -112, 112, -120, 120, 2f, "Sand", (x, z) => 0.78f + 0.2f * Bumps(x, z, 0.1f));
            Color[] cloth = { new Color(0.62f, 0.16f, 0.12f), new Color(0.14f, 0.36f, 0.42f), new Color(0.76f, 0.56f, 0.18f), new Color(0.32f, 0.38f, 0.18f) };
            int n = 0;
            foreach (var h in new[] { V(-21, 13, 180), V(-21, -13, 0), V(21, 13, 180), V(21, -13, 0), V(-9.5f, 25, 90), V(9.5f, -25, 270), V(-46, 14, 90), V(-46, -14, 90), V(46, 14, 270), V(46, -14, 270), V(-32, 27, 180), V(32, -27, 0), V(32, 28, 180), V(-32, -28, 0), V(9.5f, 27, 270), V(-9.5f, -27, 90) })
                Set("DustHouse", h.x, h.y, h.z, true, 0.02f, cloth[n++ % 4]);
            Set("Well", 0, 5.6f, 0); NoNav(Set("TankWreck", 40f, 5f, 200f)); Set("Jeep", 12f, 3f, 30f); Set("Wagon", -33f, 7f, 20f);
            for (int i = 0; i < 9; i++) Set(new[] { "Crate", "Barrel", "KitCrate" }[i % 3], -38f + i % 3 * 3.6f + i / 3 * 0.7f, -6f + i / 3 * 5.4f, i * 37f);
            foreach (var p in new[] { V(-6, -7, 20), V(6, 8, 200), V(-28, -3, 90), V(29, 3, 90), V(0, -15, 0), V(0, 16, 0), V(36, -5, 40), V(-14, 1, 80), V(15, -2, 100) }) Set("Sandbags", p.x, p.y, p.z);
            foreach (var p in new[] { V(-12, 8, 0), V(13, -9, 70), V(-27, -20, 130), V(27, 21, 10), V(-39, 21, 50), V(39, -21, 80), V(-54, 0, 20), V(54, 1, 200), V(-22, 40, 40), V(23, -42, 90), V(-70, 30, 0), V(66, -40, 60), V(60, 58, 30), V(-64, -52, 10) }) NoNav(Set("Palm", p.x, p.y, p.z));
            foreach (int s in Both)
            {
                foreach (int t in Both) { Set("Tent", t * 11f, s * 61.5f, s < 0 ? 0f : 180f, true, 0, new Color(0.72f, 0.62f, 0.42f)); Standard(t * 16f, s * 52f, s < 0 ? 0f : 180f, s); Set("Sandbags", t * 9f, s * 48f, 0); }
                Set("SupplyCrate", 5f, s * 62f, 15f); Set("Barrel", -5f, s * 62f, 0);
            }
            var rng = new System.Random(8);
            for (int i = 0; i < 50; i++) { float a = (float)rng.NextDouble() * 6.28f, r = 62f + (float)rng.NextDouble() * 40f; Rock(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.8f + (float)rng.NextDouble() * 1.6f, i); }
            Greenery();
            Army(57f);
            HillSpots.Add(On(-36f, 0, 0.1f)); HillSpots.Add(On(0, 0, 0.1f)); HillSpots.Add(On(36f, 0, 0.1f));
            foreach (var p in new[] { On(-21f, 13f, 0.3f), On(21f, -13f, 0.3f), On(-46f, -14f, 0.3f), On(46f, 14f, 0.3f), On(0, 22f, 0.1f), On(0, -22f, 0.1f) }) ItemSpots.Add(p);
            Fence(-56, 56, -66, 66, -5, 50);
            Centre = On(0, 0); PlaneRoom = 42f; Roam = new Bounds(V(0, 5f, 0), V(116f, 32f, 136f)); RoamDetail = 0.22f;
        }
    }

    /// <summary>Where the general stands: a stone hall, banners, a fire, and the table (GeneralView puts the lands and the armies on it).</summary>
    public class WarRoomMap : CityMap
    {
        public static readonly Pose Board = new Pose(new Vector3(0, 1.75f, 3.5f), Quaternion.Euler(0, 180f, 0));
        protected override void BuildGeometry()
        {
            Id = "warroom"; Indoors = true;
            Sky = new Color(0.10f, 0.09f, 0.09f); Horizon = Sky; Ambient = new Color(0.86f, 0.76f, 0.66f); SunIntensity = 0.1f; SunAngles = new Vector3(60f, 20f, 0); Clouds = 0f;
            Fog = true; FogColor = Sky; FogStart = 20f; FogEnd = 70f;
            Box("Floor", V(-9, -0.3f, -7), V(9, 0, 7), "Plank"); NoNav(Box("Roof", V(-9, 5.2f, -7), V(9, 5.5f, 7), "DarkWood"));
            foreach (int s in new[] { -1, 1 })
            {
                Box("Wall", V(-9.3f, 0, s * 7.15f - 0.15f), V(9.3f, 5.2f, s * 7.15f + 0.15f), "Limestone", false); Box("Wall", V(s * 9.15f - 0.15f, 0, -7), V(s * 9.15f + 0.15f, 5.2f, 7), "Limestone", false);
                foreach (float z in new[] { -4.4f, 0f, 4.4f }) NoNav(Prop("CastleBanner", V(s * 8.95f, 4.4f, z), -s * 90f, false, null, "Paint", WarMap.Dye(s)));
                NoNav(Prop("Bookcase", V(s * 5.6f, 0, 6.6f), 180f)); NoNav(Prop("Brazier", V(s * 7.9f, 0, -5.9f), 0f)); Lamp(V(s * 7.9f, 2f, -5.9f), new Color(1f, 0.6f, 0.3f), 9f, 2.6f);
                Prop("KitArmchair", V(s * 7.6f, 0, 2f), -s * 90f); Prop("WarDrum", V(s * 8.0f, 0, 5.4f), -s * 120f);
                Lamp(V(s * 2.6f, 3.2f, 0), new Color(1f, 0.86f, 0.62f), 11f, 3.4f);
            }
            for (float x = -7.5f; x <= 7.5f; x += 3f) NoNav(Box("Beam", V(x - 0.14f, 4.9f, -7), V(x + 0.14f, 5.2f, 7), "Bark", false));
            foreach (int s in new[] { -1, 1 }) NoNav(Prop("KitChandelier", V(s * 2.6f, 4.9f, 0), 0f, false));
            NoNav(Prop("RealmTable", V(0, -0.3f, 0), 0f)); // low: a monkey has to look down on the map
            Spawn = new Pose(V(0, 0.05f, -3.9f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-3.5f + i % 8, 0.05f, -4.2f - i % 2));
            MonsterSpawns.Add(V(0, 0.05f, 5f)); HillSpots.Add(V(0, 0.05f, -5f)); ItemSpots.Add(V(7f, 0.05f, 0));
            Roam = new Bounds(V(0, 2f, 0), V(18f, 6f, 14f)); RoamDetail = 0.2f; Centre = V(0, 0.6f, 0);
        }
    }
}
