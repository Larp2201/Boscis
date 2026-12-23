using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Five giant jungle trees with platforms and rope bridges that climb from the forest floor to a lookout at eleven metres.</summary>
    public class TreehouseMap : GameMap
    {
        const float Half = 3.6f;

        protected override void BuildGeometry()
        {
            Id = "treehouse";
            Sky = new Color(0.36f, 0.66f, 0.86f);
            Horizon = new Color(0.78f, 0.9f, 0.72f);
            Ambient = new Color(0.56f, 0.64f, 0.54f);
            SunColor = new Color(1f, 0.94f, 0.76f);
            SunAngles = new Vector3(48f, 30f, 0);
            Fog = true;
            FogColor = new Color(0.62f, 0.78f, 0.6f);
            FogStart = 24f;
            FogEnd = 105f;
            WaterFrom = -0.5f;
            WaterTo = 11f;

            Box("Ground", new Vector3(-75, -0.5f, -75), new Vector3(75, 0f, 75), "Grass");
            Fence(-34, 34, -38, 32, -1, 45);
            Vector3 t0 = new Vector3(0, 4.5f, 0), t1 = new Vector3(17, 6.4f, 6), t2 = new Vector3(-14, 8.2f, 13), t3 = new Vector3(10, 3, -16), t4 = new Vector3(-16, 10f, -10), top = new Vector3(0, 11.5f, 0);
            foreach (var t in new[] { t0, t1, t2, t3, t4 }) Solid("JungleTree", new Vector3(t.x, 0, t.z), t.x * 40 + t.z * 7, 1f);
            foreach (var t in new[] { t0, t1, t2, t3, t4, top }) Deck(t);
            Bridge(t3, t0); Bridge(t0, t1); Bridge(t1, t2); Bridge(t2, t4); Bridge(t4, top);
            Vector3 foot = new Vector3(10, 0, -30f);
            Ramp(foot, new Vector3(10, 3, -16 - Half + 0.05f), 2.4f, "Plank");
            Hut(t1 + new Vector3(0, 0, 0));
            Hut(top);

            // Stumps that spiral up to the highest-but-one platforms, for whoever's in a hurry
            var up2 = new List<Vector3> { new Vector3(-24, 0, 22) };
            var up4 = new List<Vector3> { new Vector3(-26, 0, -20) };
            for (int i = 0; i < 5; i++)
            {
                float a = (150f - i * 38f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(t2.x + Mathf.Cos(a) * 6.1f, 1.35f + i * 1.4f, t2.z + Mathf.Sin(a) * 6.1f);
                Stump(p); up2.Add(p);
                a = (250f - i * 36f) * Mathf.Deg2Rad;
                p = new Vector3(t4.x + Mathf.Cos(a) * 6.1f, 1.5f + i * 1.7f, t4.z + Mathf.Sin(a) * 6.1f);
                Stump(p); up4.Add(p);
            }
            up2.Add(t2 + new Vector3(2f, 0, 2.4f)); up2.Add(Edge(t2, t4) + new Vector3(0, 0.2f, -2f)); up2.Add(t4 + new Vector3(2.4f, 0, 2f)); up2.Add(Mid(t4, top)); up2.Add(top + new Vector3(-2.4f, 0, -2.2f));
            up4.Add(t4 + new Vector3(-2.4f, 0, -2.2f)); up4.Add(t4 + new Vector3(2.4f, 0, 1.5f)); up4.Add(Mid(t4, top)); up4.Add(top + new Vector3(-2.3f, 0, 2.3f));
            ClimbPaths.Add(new[] { foot + Vector3.back, new Vector3(10, 1.4f, -25f), t3 + new Vector3(-2.4f, 0, -2f), t3 + new Vector3(-2.2f, 0, 2.4f), Mid(t3, t0), t0 + new Vector3(2.4f, 0, -2f), t0 + new Vector3(2.4f, 0, 2f), Mid(t0, t1), t1 + new Vector3(-2.4f, 0, 2.4f), Mid(t1, t2), t2 + new Vector3(2.5f, 0, -1f), Mid(t2, t4), t4 + new Vector3(2f, 0, 2.4f), Mid(t4, top), top + new Vector3(-2.4f, 0, -1f), top + new Vector3(2.3f, 0, 2.3f) });
            ClimbPaths.Add(up2.ToArray());
            ClimbPaths.Add(up4.ToArray());

            var rng = new System.Random(9);
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.4f, r = 41f + (i % 5) * 6f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r - 3f);
                Prop(i % 3 == 0 ? "JungleTree" : i % 3 == 1 ? "Tree" : "Palm", p, rng.Next(360), false).transform.localScale = Vector3.one * (i % 3 == 0 ? 0.9f : 1.6f);
            }
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = new Vector3(rng.Next(-32, 33), 0, rng.Next(-35, 30));
                if (Mathf.Abs(p.x - 10) < 2.5f && p.z < -16) continue;
                Prop("Fern", p + Vector3.up * 0.38f, rng.Next(360), false).transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble());
            }
            foreach (var b in new[] { new Vector4(-6, -20, 2f, 30), new Vector4(24, -8, 2.6f, 80), new Vector4(-27, 4, 3f, 150), new Vector4(6, 22, 2.2f, 210), new Vector4(27, 21, 2.8f, 10), new Vector4(-4, 9, 1.4f, 60) })
                Solid("Boulder", new Vector3(b.x, 0, b.y), b.w, b.z);
            Deco("Pond", new Vector3(22, 0.03f, -26), new Vector3(15, 0.04f, 13), "Water");

            Spawn = new Pose(new Vector3(4, 0, -33f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(4, 0, -26), new Vector3(16, 0, -30), new Vector3(-8, 0, -27), new Vector3(-20, 0, -26), new Vector3(20, 0, -14), new Vector3(-22, 0, 22), new Vector3(6, 0, 14), new Vector3(-8, 0, -8), new Vector3(24, 0, 12), t3 + new Vector3(2.4f, 0, 0) });
            MonsterSpawns.Add(new Vector3(-6, 0, 24));
            MonsterSpawns.Add(new Vector3(27, 0, 2));
            HillSpots.AddRange(new[] { t3 + new Vector3(0, 0, -2.3f), t1 + new Vector3(2.4f, 0, 0), t2 + new Vector3(0, 0, 2.4f), new Vector3(0, 0, 12), t0 + new Vector3(0, 0, 2.4f) });
            ItemSpots.AddRange(new[] { t0 + new Vector3(2.8f, 0, 2.8f), t1 + new Vector3(2.8f, 0, -2.8f), t2 + new Vector3(-2.8f, 0, 2.8f), t4 + new Vector3(-2.8f, 0, 2.8f), new Vector3(-28, 0, -10), new Vector3(28, 0, -20), new Vector3(12, 0, 26), top + new Vector3(2.8f, 0, 2.8f) });
        }

        void Deck(Vector3 c)
        {
            Platform(c, Half * 2, Half * 2, "Plank", 0.25f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
            {
                Box("Post", c + new Vector3(x * 3.45f - 0.09f, 0, z * 3.45f - 0.09f), c + new Vector3(x * 3.45f + 0.09f, 1f, z * 3.45f + 0.09f), "Bark", false);
                var brace = Make.Box(Geo, "Brace", c + new Vector3(x * 1.7f, -1.3f, z * 1.7f), new Vector3(0.22f, 0.22f, 4.2f), "Bark", 0f, false);
                brace.transform.localRotation = Quaternion.LookRotation(new Vector3(x, 0.85f, z));
            }
        }

        static Vector3 Edge(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            d.y = 0;
            return from + d * (Half - 0.1f) / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.z));
        }
        static Vector3 Mid(Vector3 a, Vector3 b) => (Edge(a, b) + Edge(b, a)) * 0.5f;

        void Bridge(Vector3 from, Vector3 to)
        {
            Vector3 a = Edge(from, to), b = Edge(to, from), d = b - a, side = Vector3.Cross(Vector3.up, d).normalized;
            Ramp(a, b, 2f, "Plank", 0.14f);
            foreach (int s in new[] { -1, 1 })
            {
                var rope = Make.Box(Geo, "Rope", (a + b) * 0.5f + side * s * 0.95f + Vector3.up * 0.85f, new Vector3(0.07f, 0.07f, d.magnitude), "Rope", 0f, true);
                rope.transform.localRotation = Quaternion.LookRotation(d);
                NoNav(rope);
                for (float t = 0.5f; t < d.magnitude; t += 2f) Deco("RopeTie", a + d.normalized * t + side * s * 0.95f + Vector3.up * 0.42f, new Vector3(0.05f, 0.85f, 0.05f), "Rope");
            }
        }

        void Hut(Vector3 c)
        {
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box("HutPost", c + new Vector3(x * 3.2f - 0.08f, 0, z * 3.2f - 0.08f), c + new Vector3(x * 3.2f + 0.08f, 2.5f, z * 3.2f + 0.08f), "Bark", false);
            foreach (int s in new[] { -1, 1 })
            {
                var r = Make.Box(Geo, "HutRoof", c + new Vector3(s * 1.9f, 3.05f, 0), new Vector3(4.4f, 0.16f, 7.8f), "Jungle", 0f, true);
                r.transform.localRotation = Quaternion.Euler(0, 0, -s * 24f);
                NoNav(r);
            }
        }

        void Stump(Vector3 top)
        {
            Round("Stump", new Vector3(top.x, top.y / 2, top.z), 0.75f, top.y, "Bark", true);
            Round("StumpTop", top, 0.78f, 0.06f, "Desk", false);
        }
    }

    /// <summary>A pirate ship moored at a treasure island. Two masts to climb, a captain's cabin, and the sea underneath.</summary>
    public class PirateShipMap : GameMap
    {
        protected override void BuildGeometry()
        {
            Id = "pirateship";
            Sky = new Color(0.22f, 0.5f, 0.85f);
            Horizon = new Color(0.86f, 0.92f, 0.96f);
            Below = new Color(0.16f, 0.42f, 0.56f);
            Ambient = new Color(0.62f, 0.64f, 0.7f);
            SunAngles = new Vector3(42f, -50f, 0f);
            WaterFrom = 0f;
            WaterTo = 11.6f;
            Centre = new Vector3(0, 3, 0);

            Box("SeaFloor", new Vector3(-120, -3f, -120), new Vector3(150, -2.5f, 120), "Sand");
            Deco("Sea", new Vector3(0, -0.02f, 0), new Vector3(400, 0.03f, 400), "Water");
            Fence(-44, 106, -46, 54, -3, 40);

            Ship("BOSCIS");
            // Another ship lies alongside, boarded a long time ago.
            var mine = Geo;
            Geo = new GameObject("OtherShip").transform;
            Geo.SetParent(mine, false);
            Geo.localPosition = _ship = new Vector3(-25f, 0, 3f);
            Ship("RUN");
            Geo = mine;
            _ship = Vector3.zero;
            Ramp(new Vector3(-4.7f, 3.02f, 0.6f), new Vector3(-20.3f, 3.02f, 2.6f), 1.8f, "Plank", 0.14f);
            Ramp(new Vector3(-5f, 6.27f, -10f), new Vector3(-20.2f, 6.27f, -7f), 1.1f, "Plank", 0.12f);
            foreach (float z in new[] { 5f, 9f }) { var rope = BoxAt("Rope", new Vector3(-12.5f, 8.6f, z), new Vector3(16f, 0.12f, 0.12f), -8f, "Rope"); NoNav(rope); }
            SkullIsland();

            // Treasure island
            Box("Island", new Vector3(15f, -2.5f, -14f), new Vector3(42f, 0.6f, 14f), "Sand");
            Ramp(new Vector3(8f, -2.5f, -8.5f), new Vector3(15.1f, 0.6f, -8.5f), 11f, "Sand", 1.5f);
            Ramp(new Vector3(8f, -2.5f, 8.5f), new Vector3(15.1f, 0.6f, 8.5f), 11f, "Sand", 1.5f);
            Ramp(new Vector3(28f, -2.5f, 21f), new Vector3(28f, 0.6f, 13.9f), 27f, "Sand", 1.5f);
            Ramp(new Vector3(28f, -2.5f, -21f), new Vector3(28f, 0.6f, -13.9f), 27f, "Sand", 1.5f);
            Ramp(new Vector3(17f, 0.6f, 0f), new Vector3(4.8f, 3f, 0f), 2.2f, "Plank", 0.14f);
            Box("Knoll", new Vector3(31f, 0.6f, -6f), new Vector3(40f, 3.4f, 5f), "Rock");
            Ramp(new Vector3(24f, 0.6f, 0f), new Vector3(31.1f, 3.4f, 0f), 3f, "Rock", 0.6f);
            Solid("Boulder", new Vector3(31f, 0.6f, 6f), 20, 2.4f); Solid("Boulder", new Vector3(40f, 0.6f, 6.5f), 120, 3f); Solid("Boulder", new Vector3(31.5f, 0.6f, -7.5f), 220, 2.4f); Solid("Boulder", new Vector3(20f, 0.6f, -11.5f), 300, 1.6f);
            foreach (var p in new[] { new Vector3(18, 0.6f, 5), new Vector3(23, 0.6f, 10), new Vector3(27, 0.6f, -10), new Vector3(36, 3.4f, 3.4f), new Vector3(39, 0.6f, -11), new Vector3(19, 0.6f, -5), new Vector3(38, 0.6f, 11.5f) })
            { var palm = Prop("Palm", p, p.x * 31 + p.z * 17, false); palm.transform.localScale = Vector3.one * 1.5f; Round("PalmTrunk", p + Vector3.up * 1.1f, 0.2f, 2.2f, "Bark").GetComponent<Renderer>().enabled = false; }
            // X marks the spot: a chest full of gold
            Box("Chest", new Vector3(35.2f, 3.4f, -1.2f), new Vector3(36.8f, 4f, -0.2f), "Wood");
            Deco("ChestGold", new Vector3(36f, 4.02f, -0.7f), new Vector3(1.35f, 0.12f, 0.75f), "Gold");
            var lid = Deco("ChestLid", new Vector3(36f, 4.4f, -1.35f), new Vector3(1.6f, 0.12f, 1f), "Wood");
            lid.transform.localRotation = Quaternion.Euler(-70f, 0, 0);

            Spawn = new Pose(new Vector3(0, 3.02f, 1.8f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(-2.4f, 3.02f, 1.5f), new Vector3(2.4f, 3.02f, 3f), new Vector3(-2.4f, 3.02f, 9f), new Vector3(2f, 3.02f, 10f), new Vector3(0, 6.27f, -11.5f), new Vector3(20, 0.62f, 1f), new Vector3(22, 0.62f, -6f), new Vector3(24, 0.62f, 6.5f), new Vector3(-2f, 3.02f, -5f), new Vector3(33, 3.42f, 2f) });
            MonsterSpawns.Add(new Vector3(29, 0.62f, -11.5f));
            MonsterSpawns.Add(new Vector3(0, 3.02f, 14f));
            HillSpots.AddRange(new[] { new Vector3(0, 6.27f, -10.5f), new Vector3(35, 3.42f, 1.5f), new Vector3(0, 3.02f, 2f), new Vector3(21, 0.62f, 3f) });
            ItemSpots.AddRange(new[] { new Vector3(-3.8f, 3.02f, -12.5f), new Vector3(38.5f, 3.42f, -4.5f), new Vector3(0, 3.02f, 16f), new Vector3(3.8f, 6.27f, -13f), new Vector3(40.5f, 0.62f, -8f), new Vector3(17, 0.62f, 12f), new Vector3(3.6f, 3.02f, -9f) });
        }

        Vector3 _ship; // where the ship that's being built lies
        void Ship(string flag)
        {
            // Hull: stepped boxes that narrow towards the bow
            Box("Hull", new Vector3(-5f, -2.5f, -14f), new Vector3(5f, 3f, 13f), "ShipHull");
            Box("Bow1", new Vector3(-3.8f, -2f, 13f), new Vector3(3.8f, 3f, 15.4f), "ShipHull");
            Box("Bow2", new Vector3(-2.3f, -1.4f, 15.4f), new Vector3(2.3f, 3f, 17.4f), "ShipHull");
            Box("Bow3", new Vector3(-0.9f, -0.6f, 17.4f), new Vector3(0.9f, 3.1f, 18.9f), "ShipHull");
            Deco("Deck", new Vector3(0, 3.005f, -0.5f), new Vector3(9.7f, 0.03f, 27f), "Deck");
            Deco("DeckBow", new Vector3(0, 3.005f, 14.2f), new Vector3(7.4f, 0.03f, 2.4f), "Deck");
            foreach (float y in new[] { 0.9f, 2.1f }) foreach (int s in new[] { -1, 1 }) Deco("Stripe", new Vector3(s * 5.02f, y, -0.5f), new Vector3(0.08f, 0.18f, 27f), y > 1f ? "Gold" : "Black");
            var sprit = Make.Box(Geo, "Bowsprit", new Vector3(0, 4.2f, 20.4f), new Vector3(0.3f, 0.3f, 5.6f), "Wood");
            sprit.transform.localRotation = Quaternion.Euler(-22f, 0, 0);
            NoNav(sprit);
            // Bulwarks, with a gap for the gangplank
            Side(-5f, 1.8f, 13f);
            Side(-5f, -7f, -1.4f);
            Side(5f, 1.6f, 13f);
            Side(5f, -7f, -1.6f);
            foreach (int s in new[] { -1, 1 }) Box("BowRail", new Vector3(Mathf.Min(s * 2.5f, s * 3.9f), 3f, 14f), new Vector3(Mathf.Max(s * 2.5f, s * 3.9f), 3.8f, 15.4f), "ShipHull", false);

            // Captain's cabin with the quarterdeck on top
            WallX("CabinFront", -7f, -5f, 5f, 6f, "ShipHull", new Vector3(0, 1.8f, 5.4f));
            WallX("CabinBack", -14f, -5f, 5f, 6f, "ShipHull");
            WallZ("CabinL", -5f, -14f, -7f, 6f, "ShipHull");
            WallZ("CabinR", 5f, -14f, -7f, 6f, "ShipHull");
            Box("QuarterDeck", new Vector3(-5.2f, 6f, -14.3f), new Vector3(5.2f, 6.25f, -6.8f), "Deck");
            for (int i = -2; i <= 2; i++) Deco("SternWindow", new Vector3(i * 1.8f, 4.6f, -14.2f), new Vector3(1.1f, 1.2f, 0.06f), "NightGlow");
            LightPanel(new Vector3(0, 5.8f, -10.5f), new Vector3(0.5f, 0.2f, 0.5f), new Color(1f, 0.8f, 0.5f), true, 9f, 1.4f);
            Prop("Table", new Vector3(0, 3f, -11.4f), 0);
            foreach (int s in new[] { -1, 1 })
            {
                Ramp(new Vector3(s * 3.9f, 3f, -0.4f), new Vector3(s * 3.9f, 6.25f, -6.9f), 1.8f, "Deck");
                Box("QuarterRail", new Vector3(s * 5.05f - 0.1f, 6.25f, -14.2f), new Vector3(s * 5.05f + 0.1f, 7.1f, -7f), "ShipHull", false);
            }
            Box("SternRail", new Vector3(-5f, 6.25f, -14.3f), new Vector3(5f, 7.1f, -14.1f), "ShipHull", false);
            // The wheel
            Box("WheelPost", new Vector3(-0.12f, 6.25f, -8.4f), new Vector3(0.12f, 7f, -8.2f), "Wood", false);
            for (int i = 0; i < 4; i++) { var sp = Deco("Spoke", new Vector3(0, 7.1f, -8.1f), new Vector3(1.3f, 0.07f, 0.07f), "Desk"); sp.transform.localRotation = Quaternion.Euler(0, 0, i * 45f); }

            Mast(new Vector3(0, 3f, 6.5f), 1, flag);
            Mast(new Vector3(0, 3f, -3f), -1, "");

            // Cargo and cannons
            Prop("Crate", new Vector3(-3.6f, 3f, 11.6f), 10); Prop("Crate", new Vector3(-3f, 3f, 11.9f), 40); Prop("Crate", new Vector3(-3.4f, 3.5f, 11.7f), 70);
            Prop("Barrel", new Vector3(3.8f, 3f, 11.8f), 0); Prop("Barrel", new Vector3(3.2f, 3f, 12.2f), 0); Prop("Barrel", new Vector3(3.9f, 3f, 11f), 0);
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 3.4f, 9f }) Cannon(new Vector3(s * 4f, 3f, z), s);
        }

        /// <summary>A second island: beach all round, a wreck, and a rock shaped like a skull with a cave through it.</summary>
        void SkullIsland()
        {
            System.Func<float, float, float, Vector3> v = (x, y, z) => new Vector3(x, y, z);
            Vector3 c = v(70f, 0, 16f);
            for (int i = 0; i < 7; i++) Round("Beach", c + Vector3.up * (0.6f - i * 0.36f - 1.5f), 23f + i * 1.7f, 3f, "Sand", true, true);
            Ramp(v(41f, 0.62f, 9f), v(48.6f, 0.62f, 11f), 2.4f, "Plank", 0.14f);
            foreach (float x in new[] { 42.5f, 45f, 47.5f }) foreach (int s in new[] { -1, 1 }) Round("Pile", v(x, -0.6f, 9.2f + (x - 41f) * 0.26f + s * 1.3f), 0.12f, 3.6f, "Bark");
            // The rock: a tunnel through the bottom, two terraces, the skull on top.
            foreach (int s in new[] { -1, 1 }) Box("Rock", c + v(s < 0 ? -10f : 2.2f, 0.4f, -8f), c + v(s < 0 ? -2.2f : 10f, 4.4f, 9f), "Rock");
            Box("Rock", c + v(-3f, 3.4f, -7.8f), c + v(3f, 4.38f, 8.8f), "Rock");
            Box("Rock", c + v(-6f, 4.4f, -3f), c + v(7f, 7.4f, 8f), "Rock");
            Ramp(c + v(-15.6f, 0.6f, 4f), c + v(-9.8f, 4.4f, 4f), 3f, "Rock", 0.6f);
            Ramp(c + v(-8.6f, 4.4f, -5.6f), c + v(-1f, 7.4f, -2.4f), 2.4f, "Rock", 0.6f);
            var rng = new System.Random(12);
            for (int i = 0; i < 17; i++)
            {
                float a = i * 21.2f;
                Vector3 p = c + Quaternion.Euler(0, a, 0) * v(0, 0, 11.6f);
                if (Mathf.Abs(p.x - c.x) < 4.6f || p.x < c.x - 7f && Mathf.Abs(p.z - c.z - 4f) < 4f) continue; // keep the cave and the way up free
                Solid("Boulder", p + Vector3.up * 0.2f, rng.Next(360), 2.8f + (float)rng.NextDouble() * 2.2f);
            }
            Vector3 k = c + v(0.6f, 11.1f, 3f);
            Make.Shape(PrimitiveType.Sphere, Geo, "Skull", k, v(8.4f, 7.6f, 8.6f), "Bone", true);
            Box("Jaw", k + v(-2.5f, -3.4f, -3.9f), k + v(2.5f, -1.6f, 1.6f), "Bone", false);
            foreach (int s in new[] { -1, 1 }) { Make.Shape(PrimitiveType.Sphere, Geo, "Socket", k + v(s * 1.6f, 0.3f, -3.4f), v(2f, 2.2f, 1.6f), "Black"); Make.Shape(PrimitiveType.Sphere, Geo, "SocketGlow", k + v(s * 1.6f, 0.3f, -4.05f), Vector3.one * 0.5f, "NeonOrange"); Make.Shape(PrimitiveType.Sphere, Geo, "Cheek", k + v(s * 2.5f, -1.3f, -2.4f), v(1.8f, 1.6f, 2f), "Bone"); }
            Make.Shape(PrimitiveType.Sphere, Geo, "NoseHole", k + v(0, -1.1f, -3.9f), v(0.9f, 1.2f, 0.8f), "Black");
            for (int i = 0; i < 6; i++) Deco("Tooth", k + v(-1.9f + i * 0.76f, -2.5f, -3.95f), v(0.6f, 1.2f, 0.3f), "Teeth");
            // In the cave: more gold than anybody can carry.
            for (int i = 0; i < 26; i++) Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Coin", c + v(1.2f + (float)rng.NextDouble() * 0.9f - 0.3f, 0.63f + (i % 6) * 0.05f, -1f + (float)rng.NextDouble() * 2.6f), v(0.26f, 0.02f, 0.26f), "Gold"));
            Box("Chest", c + v(1.1f, 0.6f, 2f), c + v(2.1f, 1.2f, 3.6f), "Wood"); Deco("ChestGold", c + v(1.6f, 1.22f, 2.8f), v(0.75f, 0.12f, 1.35f), "Gold");
            Prop("Skeleton", c + v(-1.5f, 0.6f, 3f), 60, false);
            Lamp(c + v(0, 2.8f, 0.5f), new Color(1f, 0.65f, 0.3f), 11f, 1.8f);
            Deco("Torch", c + v(-2.05f, 2f, -2f), v(0.1f, 0.5f, 0.1f), "Wood"); Deco("TorchFire", c + v(-2f, 2.36f, -2f), v(0.16f, 0.24f, 0.16f), "NeonOrange");
            // The wreck: ribs sticking out of the sand.
            for (int i = 0; i < 8; i++)
            {
                float z = -17f + i * 1.7f, w = 2.6f - Mathf.Abs(i - 4f) * 0.34f;
                foreach (int s in new[] { -1, 1 })
                {
                    if (i == 5 && s > 0) continue;
                    var low = BoxAt("Rib", v(50f, 0.9f, 16f) + v(z + 10f, 0, s * w - 14f), v(0.24f, 1.8f, 0.3f), 0, "ShipHull"); low.transform.localRotation = Quaternion.Euler(s * 34f, 0, 0); NoNav(low);
                    var high = BoxAt("Rib", v(50f, 2.4f, 16f) + v(z + 10f, 0, s * (w + 0.5f) - 14f), v(0.22f, 1.7f, 0.26f), 0, "ShipHull"); high.transform.localRotation = Quaternion.Euler(s * -4f, 0, 0); NoNav(high);
                }
            }
            Box("Keel", v(41f, 0.3f, 1.8f), v(56f, 0.75f, 2.2f), "ShipHull", false);
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = c + Quaternion.Euler(0, 20f + i * 41f, 0) * v(0, 0.6f, 17.5f + i % 3 * 1.6f);
                var palm = Prop("Palm", p, i * 77f, false);
                palm.transform.localScale = Vector3.one * (1.4f + i % 3 * 0.25f);
                Round("PalmTrunk", p + Vector3.up * 1.1f, 0.2f, 2.2f, "Bark").GetComponent<Renderer>().enabled = false;
            }
            Prop("Barrel", c + v(-16f, 0.6f, -6f), 0); Prop("Crate", c + v(-15f, 0.6f, -7f), 30); Prop("Crate", c + v(14f, 0.6f, -10f), 12);
            RunnerSpawns.AddRange(new[] { c + v(-16f, 0.7f, -2f), c + v(0, 0.7f, -14f), c + v(15f, 0.7f, 6f), c + v(-8f, 4.5f, 6f), v(-25f, 3.1f, 6f), v(-27f, 3.1f, 12f), v(-25f, 6.3f, -8f) });
            MonsterSpawns.Add(c + v(0, 0.7f, 14f));
            HillSpots.AddRange(new[] { c + v(0, 0.7f, 0), c + v(-7f, 4.5f, -5f), v(-25f, 3.1f, 4f), c + v(12f, 0.7f, -12f) });
            ItemSpots.AddRange(new[] { c + v(0, 0.7f, 6f), c + v(5f, 7.5f, 6.6f), c + v(17f, 0.7f, 8f), v(-28.6f, 3.1f, -9.6f), v(-25f, 3.1f, 19f), v(46f, 0.7f, 6f) });
        }

        void Side(float x, float z0, float z1) => Box("Bulwark", new Vector3(x - 0.12f, 3f, z0), new Vector3(x + 0.12f, 3.9f, z1), "ShipHull", false);

        void Mast(Vector3 at, int dir, string flag)
        {
            Solid("Mast", at, 0, 1f);
            var path = new List<Vector3> { at + new Vector3(-2.6f, 0.02f, dir * 2f), at + new Vector3(2.4f, 0.02f, 0) };
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * dir;
                Vector3 p = at + Quaternion.Euler(0, a, 0) * new Vector3(1.35f, 0, 0) + Vector3.up * (1.8f + i * 1.8f);
                Box("Step", p + new Vector3(-0.75f, -0.18f, -0.75f), p + new Vector3(0.75f, 0, 0.75f), "Plank");
                path.Add(p + new Vector3(0, 0.02f, 0));
            }
            Vector3 nest = at + Vector3.up * 9.2f;
            Platform(nest, 3.8f, 3.8f, "Plank", 0.2f);
            foreach (int s in new[] { -1, 1 }) { Box("NestRail", nest + new Vector3(s * 1.85f - 0.05f, 0, -1.9f), nest + new Vector3(s * 1.85f + 0.05f, 0.6f, 1.9f), "Wood", false); }
            path.Add(nest + new Vector3(1.1f, 0.02f, 1.1f));
            for (int i = 0; i < path.Count; i++) path[i] += _ship;
            ClimbPaths.Add(path.ToArray());
            // A flag at the very top
            Deco("Flag", at + new Vector3(1f, 12.6f, 0), new Vector3(1.9f, 1.1f, 0.04f), "Black");
            if (flag.Length > 0) { Sign(flag, at + new Vector3(1f, 12.6f, 0.05f), 0f, 0.3f, Color.white); Sign(flag, at + new Vector3(1f, 12.6f, -0.05f), 180f, 0.3f, Color.white); }
        }

        void Cannon(Vector3 at, int s)
        {
            Box("Carriage", at + new Vector3(-0.55f, 0, -0.35f), at + new Vector3(0.55f, 0.4f, 0.35f), "Wood");
            var b = Round("Barrel", at + new Vector3(s * 0.5f, 0.62f, 0), 0.2f, 1.7f, "Gunmetal");
            b.transform.localRotation = Quaternion.Euler(0, 0, 86f);
        }
    }

    /// <summary>A small base on the moon: a hub, three modules, a rocket, and gravity that lets you leap over all of it.</summary>
    public class MoonBaseMap : GameMap
    {
        protected override void BuildGeometry()
        {
            Id = "moonbase";
            Gravity = 0.32f;
            Sky = new Color(0.008f, 0.01f, 0.025f);
            Horizon = new Color(0.02f, 0.025f, 0.05f);
            Below = new Color(0.2f, 0.2f, 0.22f);
            Stars = 1f;
            Clouds = 0f;
            SunSize = 0.9975f;
            Ambient = new Color(0.4f, 0.42f, 0.5f);
            SunIntensity = 1.35f;
            SunColor = new Color(1f, 0.98f, 0.94f);
            SunAngles = new Vector3(32f, 140f, 0f);

            Box("Ground", new Vector3(-90, -0.6f, -90), new Vector3(90, 0f, 90), "Moon");
            Fence(-46, 46, -46, 46, -2, 60);
            Vector3[] craters = { new Vector3(-32, 0, -30), new Vector3(33, 0, 32), new Vector3(-33, 0, 32) };
            var rng = new System.Random(11);
            for (int i = 0; i < 34; i++)
            {
                float a = i / 34f * Mathf.PI * 2f, r = 48f + (i % 3) * 5f, big = 7f + (i % 4) * 2f;
                var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                foreach (var c in craters) while ((way * r - c).magnitude < big + 6f && r < 80f) r += 1f; // not on top of a crater
                Solid("Boulder", way * r + Vector3.down, rng.Next(360), big);
            }
            foreach (var c in craters)
            {
                Round("CraterFloor", c + Vector3.up * 0.01f, 5.2f, 0.04f, "Concrete", false);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 out6 = Quaternion.Euler(0, i * 30f, 0) * new Vector3(0, 0, 6f);
                    if (Vector3.Dot(out6.normalized, -c.normalized) > 0.9f) continue; // the way in, on the base's side
                    Solid("Boulder", c + out6 + Vector3.down * 0.2f, i * 77, 1.5f + (i % 3) * 0.35f);
                }
            }

            // Hub
            Room(0, 0, 8, 5f, true, true, true, true);
            Module(0, 22, 0);
            Module(22, 0, 90);
            Module(-22, 0, 270);
            LightPanel(new Vector3(0, 4.9f, 0), new Vector3(4, 0.08f, 4), new Color(0.75f, 0.9f, 1f), true, 16f, 1.6f);
            NoNav(Prop("MoonDesk", new Vector3(0, 0.05f, 0), 0));
            Sign("BASE BANANA", new Vector3(0, 3.7f, -8.2f), 180f, 0.55f, new Color(1f, 0.85f, 0.3f));

            // Outside: rocket on its pad, solar panels, dish
            Vector3 pad = new Vector3(24, 0, -26);
            Round("Pad", pad + Vector3.up * 0.2f, 6f, 0.4f, "HullDark", true, true);
            NoNav(Prop("MoonRocket", pad + Vector3.up * 0.4f, 20f));
            for (int i = 0; i < 4; i++) NoNav(Prop("SolarPanel", new Vector3(-26 + i * 5.4f, 0, -26), 180f));
            NoNav(Prop("MoonDish", new Vector3(30, 0, 14), 60f));
            NoNav(Prop("Rover", new Vector3(11, 0, -11.5f), 215f));
            Prop("MoonFlag", new Vector3(-3.4f, 0, -10.5f), 170f);
            for (int i = 0; i < 9; i++) Solid("Boulder", new Vector3(rng.Next(-38, 38), -0.1f, i % 2 == 0 ? rng.Next(-20, -12) : rng.Next(32, 40)), rng.Next(360), 1.2f + (float)rng.NextDouble() * 1.4f);
            // Home
            Make.Shape(PrimitiveType.Sphere, Geo, "Earth", new Vector3(-130, 120, 170), Vector3.one * 44f, "Blue");
            foreach (var e in new[] { new Vector3(-0.35f, 0.25f, -0.88f), new Vector3(0.3f, -0.1f, -0.93f), new Vector3(0.05f, 0.7f, -0.7f) }) Make.Shape(PrimitiveType.Sphere, Geo, "Land", new Vector3(-130, 120, 170) + e.normalized * 14f, Vector3.one * 18f, "Green");

            Spawn = new Pose(new Vector3(0, 0.05f, -5f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(5, 0.05f, 5), new Vector3(-5, 0.05f, 5), new Vector3(5, 0.05f, -5), new Vector3(0, 0, -16), new Vector3(-14, 0, -14), new Vector3(14, 0, 14), new Vector3(-14, 0, 14), new Vector3(20, 0.05f, 3), new Vector3(-20, 0.05f, -3), new Vector3(3, 0.05f, 21) });
            MonsterSpawns.Add(new Vector3(0, 0, 36));
            MonsterSpawns.Add(new Vector3(-36, 0, 0));
            HillSpots.AddRange(new[] { new Vector3(0, 0.05f, 4.5f), new Vector3(24, 0.4f, -21.8f), new Vector3(0, 0.05f, 22), new Vector3(-32, 0.03f, -30), new Vector3(0, 0, -20) });
            ItemSpots.AddRange(new[] { new Vector3(26, 0.05f, 4), new Vector3(-22, 0.05f, 4), new Vector3(4, 0.05f, 26), new Vector3(33, 0, 32), new Vector3(-33, 0, 32), new Vector3(-20, 0, -31), new Vector3(7, 0.05f, 7) });
        }

        void Room(float x, float z, float half, float h, bool n, bool e, bool s, bool w)
        {
            var door = new Vector3(0, 3f, 3f);
            Vector3[] none = new Vector3[0];
            Box("RoomFloor", new Vector3(x - half, 0, z - half), new Vector3(x + half, 0.05f, z + half), "LabFloor");
            WallX("Hull", z + half, x - half, x + half, h, "Hull", n ? new[] { door + Vector3.right * x } : none);
            WallX("Hull", z - half, x - half, x + half, h, "Hull", s ? new[] { door + Vector3.right * x } : none);
            WallZ("Hull", x + half, z - half, z + half, h, "Hull", e ? new[] { door + Vector3.right * z } : none);
            WallZ("Hull", x - half, z - half, z + half, h, "Hull", w ? new[] { door + Vector3.right * z } : none);
            NoNav(Box("RoomRoof", new Vector3(x - half - 0.3f, h, z - half - 0.3f), new Vector3(x + half + 0.3f, h + 0.3f, z + half + 0.3f), "HullDark"));
            NoNav(Prop(half > 7f ? "MoonRoofBig" : "MoonRoof", new Vector3(x, h + 0.28f, z), 0));
            foreach (int a in new[] { -1, 1 })
                foreach (int b in new[] { -1, 1 })
                {
                    Round("Corner", new Vector3(x + a * half, h * 0.5f + 0.2f, z + b * half), 0.55f, h + 0.4f, "HullDark");
                    Make.Shape(PrimitiveType.Sphere, Geo, "Cap", new Vector3(x + a * half, h + 0.4f, z + b * half), new Vector3(1.1f, 0.8f, 1.1f), "Hull", true);
                }
            // Doors, portholes, and a pipe along the foot of the walls.
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0, k * 90f, 0);
                bool open = k == 0 ? n : k == 1 ? e : k == 2 ? s : w;
                Vector3 mid = new Vector3(x, 0, z) + q * new Vector3(0, 0, half);
                if (open) Prop("MoonDoor", mid, k * 90f);
                foreach (int a in new[] { -1, 1 })
                {
                    float side = half * 0.5f + 0.95f;
                    Prop("MoonWindow", mid + q * new Vector3(a * side, h * 0.5f + 0.2f, 0), k * 90f);
                    var pipe = Round("Pipe", mid + q * new Vector3(a * (half + 2.1f) * 0.5f, 0.34f, 0.32f), 0.13f, half - 2.5f, "Metal");
                    pipe.transform.localRotation = q * Quaternion.Euler(0, 0, 90f);
                }
            }
        }

        /// <summary>A side module with its corridor. <paramref name="yaw"/>: which way it lies from the hub.</summary>
        void Module(float x, float z, float yaw)
        {
            bool alongZ = x == 0;
            Room(x, z, 6, 4.2f, true, true, true, true);
            float s = alongZ ? Mathf.Sign(z) : Mathf.Sign(x);
            if (alongZ)
            {
                float a = Mathf.Min(8 * s, 16 * s), b = Mathf.Max(8 * s, 16 * s);
                Box("CorridorFloor", new Vector3(-1.9f, 0, a), new Vector3(1.9f, 0.05f, b), "LabFloor");
                WallZ("Corridor", -1.9f, a, b, 3.4f, "Hull"); WallZ("Corridor", 1.9f, a, b, 3.4f, "Hull");
                NoNav(Box("CorridorRoof", new Vector3(-2.1f, 3.4f, a), new Vector3(2.1f, 3.6f, b), "HullDark"));
                NoNav(Prop("MoonTube", new Vector3(0, 3.5f, (a + b) * 0.5f), 90f));
            }
            else
            {
                float a = Mathf.Min(8 * s, 16 * s), b = Mathf.Max(8 * s, 16 * s);
                Box("CorridorFloor", new Vector3(a, 0, -1.9f), new Vector3(b, 0.05f, 1.9f), "LabFloor");
                WallX("Corridor", -1.9f, a, b, 3.4f, "Hull"); WallX("Corridor", 1.9f, a, b, 3.4f, "Hull");
                NoNav(Box("CorridorRoof", new Vector3(a, 3.4f, -2.1f), new Vector3(b, 3.6f, 2.1f), "HullDark"));
                NoNav(Prop("MoonTube", new Vector3((a + b) * 0.5f, 3.5f, 0), 0));
            }
            LightPanel(new Vector3(x, 4.1f, z), new Vector3(2.4f, 0.08f, 2.4f), yaw == 90 ? new Color(1f, 0.7f, 0.85f) : new Color(0.8f, 1f, 0.9f), true, 12f, 1.5f);
            var cloth = yaw == 0 ? new Color(0.2f, 0.55f, 0.25f) : yaw == 90 ? new Color(0.75f, 0.16f, 0.14f) : new Color(0.15f, 0.32f, 0.75f);
            NoNav(Prop("MoonBunk", new Vector3(x - 4.95f, 0.05f, z + 4.55f), 180f, true, null, "Green", cloth));
            NoNav(Prop("MoonBunk", new Vector3(x - 2.9f, 0.05f, z + 4.55f), 180f, true, null, "Green", cloth));
            Prop("Lockers", new Vector3(x + 4.4f, 0.05f, z + 5.45f), 180f);
            Prop("Crate", new Vector3(x + 4.6f, 0.05f, z - 4.6f), 20);
            Prop("Crate", new Vector3(x + 4f, 0.05f, z - 5f), 60);
            Prop("Barrel", new Vector3(x - 5f, 0.05f, z - 5f), 0);
        }
    }
}
