using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>A bay in summer: a promenade with a row of houses, sand, water you can wade in, and a pier. There's an ice cream van. What it sells sticks to people.</summary>
    public class BeachMap : GameMap
    {
        const float Up = 1.8f, Sea = -0.38f, Pier = 24f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        readonly List<Vector3> _cones = new List<Vector3>();

        /// <summary>The sand: flat by the wall, down to the water, and a sandbank further out. It never gets deeper than your chest.</summary>
        static float Sand(float x, float z)
        {
            float shore = 13f + Mathf.Sin(x * 0.09f) * 3f, k = Mathf.Clamp01((z - shore + 9f) / 18f);
            float h = Mathf.Lerp(0.06f, -0.98f, k * k * (3f - 2f * k)) + (Mathf.PerlinNoise(x * 0.16f + 9f, z * 0.16f + 4f) - 0.5f) * 0.24f * (1f - k * 0.6f);
            float bank = Mathf.Max(0f, 1f - new Vector2((x + 14f) / 15f, (z - 44f) / 7f).magnitude);
            h += bank * bank * (3f - 2f * bank) * 0.95f;
            // Both ends of the bay go up into rocks and grass.
            float side = Mathf.Max(0f, Mathf.Abs(x) - 45f);
            float t = Mathf.Clamp01(side / 24f);
            return h + t * t * (3f - 2f * t) * (7f + 5f * Mathf.PerlinNoise(x * 0.05f, z * 0.05f + 3f)) + (side > 0f ? Mathf.PerlinNoise(x * 0.2f, z * 0.2f) * Mathf.Min(1.6f, side * 0.2f) : 0f);
        }
        static Vector3 On(float x, float z, float up = 0f) => V(x, Sand(x, z) + up, z);

        protected override void BuildGeometry()
        {
            Id = "beach";
            Sky = new Color(0.20f, 0.55f, 0.96f); Horizon = new Color(0.80f, 0.93f, 1f); Below = new Color(0.26f, 0.55f, 0.72f);
            SunAngles = new Vector3(48f, 208f, 0f); SunColor = new Color(1f, 0.96f, 0.86f); SunIntensity = 1.15f; Clouds = 0.35f;
            Fog = true; FogColor = new Color(0.78f, 0.90f, 0.97f); FogStart = 90f; FogEnd = 420f;
            FallY = -9f; OpenSea = Sea; WaterFrom = Sea; WaterTo = 40f; High = 30f; PlaneRoom = 70f;
            Roam = new Bounds(V(0, 8f, 16f), V(104f, 22f, 110f)); RoamDetail = 0.25f; Centre = V(0, 0, 0);

            Land(Sand, -90, 90, -17.5f, 92, 2.6f, "Sand", (x, z) => (Sand(x, z) < Sea + 0.12f ? 0.72f : 0.95f) + Mathf.PerlinNoise(x * 0.07f, z * 0.07f) * 0.12f);
            Box("Sea", V(-420, Sea - 0.05f, -6), V(420, Sea, 640), "Water", false, false);
            Front();
            ThePier();
            Sands();
            Ends();
            Fence(-50.5f, 50.5f, -34.4f, 72f, -3f, 40f);

            Spawn = new Pose(V(2f, Up + 0.1f, -20f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-24f + i * 5.4f, Up + 0.1f, -21f));
            foreach (var p in new[] { new Vector2(-36, 2), new Vector2(-12, 6), new Vector2(8, 2), new Vector2(38, 8) }) RunnerSpawns.Add(On(p.x, p.y, 0.1f));
            RunnerSpawns.Add(V(Pier, Up + 0.1f, 30f));
            MonsterSpawns.Add(V(Pier - 7f, Up + 0.1f, 61f)); MonsterSpawns.Add(On(-14f, 44f, 0.1f));
            HillSpots.Add(V(Pier, Up + 0.1f, 44f)); HillSpots.Add(On(-14f, 44f, 0.1f)); HillSpots.Add(On(-4f, -4f, 0.1f));
            foreach (var p in new[] { new Vector2(-42, 6), new Vector2(-26, -4), new Vector2(0, 10), new Vector2(14, -8), new Vector2(40, 0), new Vector2(-20, 24) }) ItemSpots.Add(On(p.x, p.y, 0.1f));
            ItemSpots.Add(V(Pier + 8f, Up + 0.1f, 52f)); ItemSpots.Add(V(-44f, Up + 0.1f, -20f));
        }

        /// <summary>The promenade: the sea wall with its steps, the road, and the houses behind it.</summary>
        void Front()
        {
            Box("Prom", V(-90, -2, -27), V(90, Up, -16.99f), "Sidewalk");
            Box("Road", V(-90, -2, -33.2f), V(90, Up - 0.12f, -27), "Asphalt"); Box("Kerb", V(-90, -2, -46), V(90, Up, -33.2f), "Sidewalk");
            Deco("Kerbstone", V(0, Up - 0.03f, -27.1f), V(180, 0.1f, 0.2f), "Kerb");
            for (int i = -14; i < 14; i++) Deco("Line", V(i * 6f + 3f, Up - 0.115f, -30.1f), V(2.4f, 0.01f, 0.12f), "White");
            for (int i = -13; i <= 12; i++)
            {
                float x = i * 4f + 2f;
                if (Mathf.Abs(x - Pier) < 4f) continue;
                Prop(i == -6 || i == 0 || i == 8 ? "SeaSteps" : "SeaWall", V(x, Up, -16.5f), 0f);
            }
            Box("PierFoot", V(Pier - 4f, -2.4f, -17f), V(Pier + 4f, Up, -15.98f), "Concrete");
            Color[] paint = { new Color(0.98f, 0.80f, 0.82f), new Color(0.78f, 0.90f, 0.98f), new Color(0.99f, 0.95f, 0.78f), new Color(0.80f, 0.95f, 0.86f), new Color(0.95f, 0.93f, 0.90f), new Color(0.90f, 0.84f, 0.97f) };
            for (int i = 0; i < 12; i++) Prop("Townhouse", V(-53f + i * 9.6f, Up, -42.6f), 0f, false, null, "HouseA", paint[i * 5 % 6]);
            for (int i = 0; i < 7; i++) { float x = -42f + i * 14f; Prop("LampPost", V(x, Up, -26f), 0f); if (i % 2 == 0) Prop("Palm", V(x + 6f, Up, -25.4f), i * 70f); }
            foreach (float x in new[] { -30f, -8f, 12f, 38f }) Prop("Bench", V(x, Up, -18.6f), 0f);
            Prop("Car", V(-36f, Up - 0.1f, -28.6f), 90f, false); Prop("SnubVan", V(16f, Up - 0.1f, -31.8f), 270f, false); Prop("Car", V(43f, Up - 0.1f, -28.6f), 90f, false);
            Prop("Mailbox", V(-20f, Up, -26.2f), 180f); Prop("WheelieBin", V(29.5f, Up, -18.2f), 20f); Prop("Hydrant", V(5f, Up, -26.2f), 0f);
            Van(V(-13f, Up, -22f), 90f, true);
        }

        /// <summary>The van, and cones in the racks: some on its counter, some on a crate where you can get at them.</summary>
        void Van(Vector3 at, float yaw, bool sea)
        {
            Prop("IceCreamVan", at, yaw);
            var q = Quaternion.Euler(0, yaw, 0);
            // Both windows are at the side; the one that looks at the sea has the racks.
            float s = (q * Vector3.right).z > 0f == sea ? 1f : -1f;
            Rack(at + q * V(s * 1.08f, 1.405f, -0.55f), yaw + 90f);
            Vector3 low = at + q * V(s * 2.05f, 0f, 0.9f);
            Prop("Crate", low, yaw + 4f); Rack(low + Vector3.up * 0.72f, yaw + 90f);
            Lamp(at + q * V(s * 1.5f, 2.3f, -0.55f), new Color(1f, 0.85f, 0.65f), 6f, 0.7f);
        }
        void Rack(Vector3 at, float yaw)
        {
            Small(Prop("IceTray", at, yaw, false));
            for (int i = 0; i < 3; i++) _cones.Add(at + Quaternion.Euler(0, yaw, 0) * V(-0.25f + i * 0.2f, 0.036f, 0f));
        }

        void ThePier()
        {
            for (int i = 0; i < 11; i++)
            {
                Prop("PierBit", V(Pier, Up, -13f + i * 6f), 0f);
                if (i % 3 == 1) foreach (int s in new[] { -1, 1 }) Prop("LampPost", V(Pier + s * 2.95f, Up, -13f + i * 6f), s > 0 ? 270f : 90f);
                if (i % 3 == 2) foreach (int s in new[] { -1, 1 }) Prop("Bench", V(Pier + s * 2.7f, Up, -13f + i * 6f), s > 0 ? 270f : 90f);
            }
            float end = -16f + 66f; // where the wide part starts
            Vector3 c = V(Pier, Up, end + 11f);
            Prop("PierHead", c, 0f);
            Prop("Carousel", c + V(0, 0, 1.6f), 0f);
            var ring = new GameObject("Horses"); ring.transform.SetParent(Dynamic, false); ring.transform.position = c + V(0, 0, 1.6f); ring.AddComponent<BigTurn>().Speed = 16f;
            for (int i = 0; i < 8; i++) { var h = Prop("Horse", Quaternion.Euler(0, i * 45f, 0) * V(0, 0.42f, 3.5f), i * 45f + 90f, false, ring.transform); h.transform.localScale = Vector3.one * 0.62f; }
            Prop("Booth", c + V(-8.4f, 0, -7.6f), 45f); Prop("Booth", c + V(8.4f, 0, -7.6f), 315f); Prop("WhackBox", c + V(-8.8f, 0, 7.6f), 120f);
            Rack(c + V(8.3f, 0.72f, 6.4f), 0f); Prop("Crate", c + V(8.3f, 0, 6.4f), 0f);
            Lamp(c + V(0, 4.6f, 1.6f), new Color(1f, 0.82f, 0.6f), 14f, 1f);
            Moor(SpawnItem.Swan, Pier - 8.5f, 26f, 30f); Moor(SpawnItem.Swan, Pier - 9.5f, 31f, 350f); Moor(SpawnItem.Swan, Pier + 9f, 36f, 160f);
            Moor(SpawnItem.Jetski, Pier - 7f, 46f, 300f); Moor(SpawnItem.Speedboat, Pier + 8f, 48f, 20f);
        }

        void Sands()
        {
            Color[] hut = { new Color(0.85f, 0.18f, 0.16f), new Color(0.12f, 0.36f, 0.78f), new Color(0.98f, 0.74f, 0.12f), new Color(0.15f, 0.60f, 0.38f), new Color(0.93f, 0.45f, 0.62f) };
            for (int i = 0; i < 9; i++) Prop("BathingHut", On(-46.6f + i * 2.55f, -13.4f, 0.12f), 0f, true, null, "PaintBlue", hut[i * 2 % 5]);
            Van(On(8f, -7f), 90f, true);
            Prop("LifeTower", On(-6f, 5f), 0f);
            Prop("VolleyNet", On(-28f, 3f), 90f);
            foreach (int a in new[] { -1, 1 }) { float z = 3f + a * 4.2f; Deco("Court", On(-28f, z, 0.03f), V(14f, 0.02f, 0.06f), "Rope"); Deco("Court", V(-28f + a * 7f, Sand(-28f + a * 7f, 3f) + 0.04f, 3f), V(0.06f, 0.02f, 8.4f), "Rope"); }
            Color[] shade = { new Color(0.86f, 0.16f, 0.14f), new Color(0.98f, 0.76f, 0.1f), new Color(0.12f, 0.45f, 0.85f), new Color(0.94f, 0.42f, 0.6f) };
            var spots = new[] { new Vector2(-40, 2), new Vector2(-39, -5), new Vector2(-16, -2), new Vector2(-15, -8), new Vector2(-1, -2), new Vector2(3, 5), new Vector2(15, 1), new Vector2(34, 5), new Vector2(42, -2) };
            for (int i = 0; i < spots.Length; i++) Prop("Parasol", On(spots[i].x, spots[i].y), i * 47f % 360f, true, null, "Red", shade[i % 4]);
            foreach (var p in new[] { new Vector3(-19, -5, 20), new Vector3(-20.3f, -5.4f, 350), new Vector3(-3.4f, -7, 15), new Vector3(-4.9f, -7.2f, 5), new Vector3(14, -5, 330), new Vector3(32, -6, 10), new Vector3(33.4f, -6.2f, 20) }) Prop("DeckChair", On(p.x, p.y), p.z);
            Prop("SandCastle", On(-12f, 7.5f), 20f); Prop("SandCastle", On(33f, 11f), 200f); Prop("Surfboards", On(38f, -9f, 0f), 340f);
            Prop("BeachHut", On(39f, -2f, 0.05f), 0f); Rack(On(38.6f, -3.72f, 1.15f) + V(0, 0, 3.4f), 0f);
            Prop("FishingBoat", V(-36f, -0.1f, 14f), 150f); Prop("RopeCoil", On(-33.6f, 12f), 0f); Prop("Barrel", On(-39f, 10.5f), 30f); Prop("Crate", On(-37f, 8f), 25f);
            Prop("Palm", On(-24f, -9f), 40f); Prop("Palm", On(-44f, -7f), 170f); Prop("Palm", On(18f, -9f), 260f); Prop("Palm", On(46f, -10f), 80f); Prop("Palm", On(-14f, 45f), 10f); Prop("Palm", On(-16.6f, 43.4f), 200f);
            Prop("Treasure", On(-12.6f, 43.4f, -0.1f), 200f);
            for (int i = 0; i < 6; i++) Prop("SwimBuoys", V(-44f + i * 10f, Sea + 0.02f, 60f), 0f, false);
        }

        /// <summary>The rocks at both ends, the lighthouse, and what's out at sea.</summary>
        void Ends()
        {
            Prop("SeaRocks", On(-47f, 24f, -0.2f), 60f); Prop("SeaRocks", On(-46f, 40f, -0.3f), 200f); Prop("SeaRocks", On(-49f, 56f, -0.2f), 120f); Prop("SeaRocks", On(48f, 22f, -0.2f), 250f); Prop("SeaRocks", On(47f, 6f, -0.4f), 20f);
            Prop("Boulder", On(-43f, 18f), 40f); Prop("Boulder", On(44f, 15f), 100f); Prop("SkullRock", On(-49f, 9f, -0.2f), 110f, false);
            Prop("Lighthouse", On(66f, 40f, -0.6f), 200f, false);
            for (int i = 0; i < 14; i++) { float x = (i % 2 == 0 ? -1f : 1f) * (56f + i * 2.1f), z = -10f + i * 6.5f; Prop(i % 3 == 0 ? "Palm" : "Bush", On(x, z, -0.1f), i * 77f, false); }
            Prop("FishingBoat", V(-60f, Sea, 130f), 80f, false); Prop("ShipBody", V(150f, Sea - 0.4f, 260f), 60f, false); Prop("PirateSails", V(150f, Sea - 0.4f, 260f), 60f, false);
        }

        protected override void AfterBuild() { foreach (var p in _cones) Pint.Put(Dynamic, Geo.TransformPoint(p), WeaponId.IceCream); }
    }
}
