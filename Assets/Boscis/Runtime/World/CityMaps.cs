using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>An abandoned mall: two floors of empty shops around an atrium, dead escalators, plants taking over, a few signs still buzzing.</summary>
    public class MallMap : GameMap
    {
        const float F2 = 4.5f, H = 9.5f;
        static readonly string[] Names = { "BANANA DEPOT", "HATS HATS HATS", "NOSE CARE", "PLANET OF THE TAPES", "TOYS", "THE GRIP SHOP", "MONKEY BUSINESS", "PEEL GOOD SPA", "PIZZA", "ARCADE",
                                           "BUNNY WORLD", "VINE & DINE", "SOFAS", "PHOTOS", "NO SHOES", "CINEMA", "BOOKS", "ICE CREAM", "GAMES", "SALE" };
        static readonly string[] Neon = { "NeonPink", "NeonBlue", "NeonGreen", "NightGlow" };

        protected override void BuildGeometry()
        {
            Id = "mall";
            Indoors = true;
            Sky = new Color(0.1f, 0.1f, 0.14f);
            Ambient = new Color(0.46f, 0.46f, 0.53f);
            SunIntensity = 0.25f;
            SunColor = new Color(0.8f, 0.86f, 1f);
            Fog = true;
            FogColor = new Color(0.16f, 0.16f, 0.2f);
            FogStart = 16f;
            FogEnd = 80f;

            Box("Floor", new Vector3(-32, -0.3f, -14), new Vector3(32, 0f, 14), "MallFloor");
            WallX("Back", -14f, -32, 32, H, "MallWall");
            WallX("Back", 14f, -32, 32, H, "MallWall");
            WallZ("End", -32f, -14, 14, H, "MallWall");
            WallZ("End", 32f, -14, 14, H, "MallWall");
            NoNav(Box("Roof", new Vector3(-32, H, -14), new Vector3(32, H + 0.3f, 14), "Ceiling"));
            for (int i = -3; i <= 3; i++) Deco("Skylight", new Vector3(i * 7.4f, H - 0.04f, 0), new Vector3(5.6f, 0.06f, 4.4f), "Window");
            foreach (float x in new[] { -18f, 0f, 18f }) Lamp(new Vector3(x, H - 1f, 0), new Color(0.78f, 0.86f, 1f), 20f, 1.5f);

            // Upper floor: shops and walkways, open in the middle
            foreach (int s in new[] { -1, 1 })
            {
                Box("Upper", new Vector3(-32, F2 - 0.3f, s < 0 ? -14 : 3), new Vector3(32, F2, s < 0 ? -3 : 14), "MallFloor");
                Handrail(-24.8f, -2.2f, s * 3.05f);
                Handrail(2.2f, 24.8f, s * 3.05f);
            }
            Box("UpperEnd", new Vector3(-32, F2 - 0.3f, -3), new Vector3(-25, F2, 3), "MallFloor");
            Box("UpperEnd", new Vector3(25, F2 - 0.3f, -3), new Vector3(32, F2, 3), "MallFloor");
            Box("Bridge", new Vector3(-2, F2 - 0.3f, -3), new Vector3(2, F2, 3), "MallFloor");
            foreach (int s in new[] { -1, 1 })
            {
                Ramp(new Vector3(s * 11.5f, 0, 0), new Vector3(s * 25.1f, F2, 0), 2.6f, "Metal", 0.35f);
                foreach (int k in new[] { -1, 1 })
                {
                    var rail = Make.Box(Geo, "EscalatorRail", new Vector3(s * 18.3f, F2 / 2 + 0.55f, k * 1.4f), new Vector3(0.12f, 0.9f, 14.2f), "Black", 0f, true);
                    rail.transform.localRotation = Quaternion.LookRotation(new Vector3(s * 13.6f, F2, 0));
                    NoNav(rail);
                }
                for (int k = -1; k <= 1; k += 2) Box("Column", new Vector3(s * 25f - 0.4f, 0, k * 4.2f - 0.4f), new Vector3(s * 25f + 0.4f, F2 - 0.3f, k * 4.2f + 0.4f), "MallWall", false);
            }

            int n = 0;
            for (int floor = 0; floor < 2; floor++)
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 5; i++) Shop(-20f + i * 10f, s, floor * F2, floor == 0 ? F2 - 0.3f : H, n++);

            // Fountain (dry), planters, benches
            Round("Fountain", new Vector3(0, 0.3f, 0), 2.1f, 0.6f, "Concrete", true, true);
            Round("FountainDirt", new Vector3(0, 0.61f, 0), 1.8f, 0.04f, "Dirt", false);
            Round("FountainPost", new Vector3(0, 1.2f, 0), 0.35f, 1.4f, "Concrete");
            Prop("Fern", new Vector3(0, 2.2f, 0), 0, false);
            Prop("Fern", new Vector3(1f, 0.95f, 0.6f), 40, false);
            foreach (float x in new[] { -29f, 29f })
            {
                Box("Planter", new Vector3(x - 1f, 0, -1f), new Vector3(x + 1f, 0.6f, 1f), "Brick");
                Prop("Palm", new Vector3(x, 0.6f, 0), x * 3, false).transform.localScale = Vector3.one * 0.85f;
                Box("PlanterUp", new Vector3(x - 0.8f, F2, 5.2f), new Vector3(x + 0.8f, F2 + 0.55f, 6.8f), "Brick");
                Prop("Fern", new Vector3(x, F2 + 0.9f, 6f), 10, false);
            }
            foreach (float x in new[] { -7f, 7f }) { Prop("Bench", new Vector3(x, 0, 3.4f), 180); Prop("Bench", new Vector3(x, 0, -3.4f), 0); }
            var rng = new System.Random(3);
            for (int i = 0; i < 26; i++) Deco("Litter", new Vector3(rng.Next(-30, 31), 0.012f + (i % 2) * F2, (i % 2 == 0 ? rng.Next(-5, 6) : rng.Next(4, 6))), new Vector3(0.2f + (float)rng.NextDouble() * 0.4f, 0.01f, 0.25f), i % 3 == 0 ? "Belly" : i % 3 == 1 ? "Concrete" : "Leaf", rng.Next(90));
            for (int i = 0; i < 12; i++) { var fern = Prop("Fern", new Vector3(-24f + i * 4.4f, F2 + 0.02f, (i % 2 == 0 ? 1 : -1) * 2.8f), i * 50, false); fern.transform.localScale = Vector3.one * (0.8f + (i % 3) * 0.3f); } // growing over the edge

            Spawn = new Pose(new Vector3(0, 0, -4.6f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(-4, 0, 4.6f), new Vector3(5, 0, 4.6f), new Vector3(-10, 0, -4.6f), new Vector3(10, 0, -4.6f), new Vector3(-15, 0, 4.6f), new Vector3(15, 0, 4.6f), new Vector3(-10, F2, 4.5f), new Vector3(10, F2, -4.5f), new Vector3(0, F2, 0), new Vector3(-27.5f, F2, 4f) });
            MonsterSpawns.Add(new Vector3(27.5f, 0, 5));
            MonsterSpawns.Add(new Vector3(-27.5f, 0, -5));
            HillSpots.AddRange(new[] { new Vector3(0, F2, 0), new Vector3(-7f, 0, 0), new Vector3(28, F2, 0), new Vector3(-28, F2, -4), new Vector3(7f, 0, 0) });
            for (int i = 0; i < 5; i++) { ItemSpots.Add(new Vector3(-21.5f + i * 10f, i % 2 * F2, 10.5f)); ItemSpots.Add(new Vector3(-18.5f + i * 10f, (i + 1) % 2 * F2, -10.5f)); }
        }

        void Handrail(float x0, float x1, float z)
        {
            Box("GlassRail", new Vector3(x0, F2, z - 0.03f), new Vector3(x1, F2 + 0.85f, z + 0.03f), "Glass", false);
            Box("RailTop", new Vector3(x0, F2 + 0.85f, z - 0.06f), new Vector3(x1, F2 + 0.94f, z + 0.06f), "Metal", false);
        }

        void Shop(float x, int s, float y, float top, int n)
        {
            float front = s * 6f, back = s * 13.85f, z0 = Mathf.Min(front, back), z1 = Mathf.Max(front, back);
            Box("ShopWall", new Vector3(x - 5.1f, y, z0), new Vector3(x - 4.9f, top, z1), "MallWall", false);
            if (x > 19f) Box("ShopWall", new Vector3(x + 4.9f, y, z0), new Vector3(x + 5.1f, top, z1), "MallWall", false);
            Box("SignBand", new Vector3(x - 4.9f, y + 3f, front - 0.12f), new Vector3(x + 4.9f, top, front + 0.12f), n % 2 == 0 ? "HullDark" : "Wood", false);
            string name = Names[n % Names.Length];
            bool lit = n % 3 != 2;
            Color c = !lit ? new Color(0.45f, 0.45f, 0.5f) : n % 4 == 0 ? new Color(1f, 0.45f, 0.75f) : n % 4 == 1 ? new Color(0.5f, 0.78f, 1f) : new Color(0.5f, 1f, 0.65f);
            Sign(name, new Vector3(x, y + 3.55f, front - s * 0.16f), s > 0 ? 180f : 0f, 0.5f, c);
            if (lit) Deco("NeonLine", new Vector3(x, y + 3.12f, front - s * 0.15f), new Vector3(8f, 0.06f, 0.06f), Neon[n % 4]);

            if (n % 7 == 5) // closed: shutter half down, you can crawl under
            {
                Box("Shutter", new Vector3(x - 4.9f, y + 1.3f, front - 0.06f), new Vector3(x + 4.9f, y + 3f, front + 0.06f), "Metal", false);
                for (int i = 0; i < 6; i++) Deco("ShutterLine", new Vector3(x, y + 1.45f + i * 0.27f, front - s * 0.07f), new Vector3(9.7f, 0.03f, 0.03f), "Black");
            }
            else // shop window on one side, open on the other
            {
                float k = n % 2 == 0 ? -1 : 1;
                Box("ShopWindow", new Vector3(Mathf.Min(x + k * 1.2f, x + k * 4.9f), y, front - 0.05f), new Vector3(Mathf.Max(x + k * 1.2f, x + k * 4.9f), y + 3f, front + 0.05f), "Glass", false);
            }
            // What's left inside
            float mid = s * 10f;
            string[] cloth = { "Red", "Blue", "Yellow", "Green", "Orange", "Purple" };
            switch (n % 5)
            {
                case 0:
                    Box("Counter", new Vector3(x - 3.6f, y, mid - 0.4f), new Vector3(x - 0.6f, y + 1f, mid + 0.4f), "Desk");
                    Prop("Crate", new Vector3(x + 3f, y, s * 12.6f), 10); Prop("Crate", new Vector3(x + 2.5f, y, s * 12.8f), 40); Prop("Crate", new Vector3(x + 2.8f, y + 0.5f, s * 12.7f), 65);
                    break;
                case 1:
                    for (int i = 0; i < 2; i++)
                    {
                        Box("Shelf", new Vector3(x - 3.5f + i * 3.8f, y, mid - 1.6f), new Vector3(x - 2.9f + i * 3.8f, y + 1.7f, mid + 1.6f), "Wood");
                        for (int j = 0; j < 6; j++) Deco("Goods", new Vector3(x - 3.2f + i * 3.8f, y + 1.82f, mid - 1.3f + j * 0.5f), new Vector3(0.36f, 0.25f, 0.34f), cloth[(n + j) % 6], j * 13);
                    }
                    break;
                case 2:
                    for (int i = 0; i < 3; i++) Prop("Table", new Vector3(x - 3f + i * 3f, y, mid + (i % 2) * s * 1.6f), i * 20).transform.localScale = Vector3.one * 0.8f;
                    break;
                case 3:
                    for (int i = 0; i < 4; i++) // arcade machines / display cases
                    {
                        float ax = x - 3.4f + i * 2.2f;
                        Box("Cabinet", new Vector3(ax - 0.4f, y, s * 13f - 0.45f), new Vector3(ax + 0.4f, y + 1.8f, s * 13f + 0.45f), "Black", false);
                        Deco("CabinetScreen", new Vector3(ax, y + 1.3f, s * 13f - s * 0.47f), new Vector3(0.62f, 0.5f, 0.03f), Neon[(n + i) % 4]);
                    }
                    break;
                default:
                    Box("Sofa", new Vector3(x - 3.6f, y, mid - 0.5f), new Vector3(x - 1.2f, y + 0.45f, mid + 0.5f), cloth[n % 6]);
                    Box("SofaBack", new Vector3(x - 3.6f, y + 0.45f, mid + s * 0.3f - 0.15f), new Vector3(x - 1.2f, y + 1f, mid + s * 0.3f + 0.15f), cloth[n % 6], false);
                    Prop("Barrel", new Vector3(x + 3.4f, y, s * 12.4f), 0);
                    break;
            }
        }
    }

    /// <summary>City roofs at night, joined by planks, with a water tower to climb. The street is a long way down.</summary>
    public class RooftopsMap : GameMap
    {
        const float Street = -17f;

        protected override void BuildGeometry()
        {
            Id = "rooftops";
            Sky = new Color(0.03f, 0.04f, 0.12f);
            Horizon = new Color(0.32f, 0.2f, 0.34f);
            Below = new Color(0.1f, 0.08f, 0.14f);
            Stars = 0.8f;
            Clouds = 0.25f;
            Ambient = new Color(0.4f, 0.42f, 0.58f);
            SunIntensity = 0.55f;
            SunColor = new Color(0.62f, 0.72f, 1f);
            SunAngles = new Vector3(48f, 35f, 0f);
            SunSize = 0.998f;
            Fog = true;
            FogColor = new Color(0.17f, 0.12f, 0.22f);
            FogStart = 30f;
            FogEnd = 150f;
            FallY = -7f;
            WaterFrom = -4f;
            WaterTo = 11.7f;

            NoNav(Box("Street", new Vector3(-120, Street - 0.3f, -120), new Vector3(120, Street, 120), "Tarmac"));
            for (int i = -4; i <= 4; i++) Deco("StreetLight", new Vector3(i * 13f, Street + 0.05f, 10f - (i % 2) * 20f), new Vector3(0.6f, 0.1f, 6f), "NightGlow");

            Roof(-8, -8, 8, 8, 0f, 0);       // A
            Roof(12, -10, 26, 4, 1.5f, 1);   // B
            Roof(12, 8, 28, 22, 4f, 2);      // C
            Roof(-8, 12, 8, 26, 5.5f, 3);    // D
            Roof(-28, 8, -12, 24, 7.5f, 4);  // E
            Roof(-27, -13, -12, 4, 3f, 5);   // F
            Roof(-6, -28, 10, -12, -1f, 6);  // G
            Plank(new Vector3(7.6f, 0, -3), new Vector3(12.3f, 1.5f, -3));
            Plank(new Vector3(19, 1.5f, 3.4f), new Vector3(19, 4f, 8.3f));
            Plank(new Vector3(12.4f, 4f, 16), new Vector3(7.7f, 5.5f, 16));
            Plank(new Vector3(-7.6f, 5.5f, 18), new Vector3(-12.3f, 7.5f, 18));
            Plank(new Vector3(-22, 3f, -1.5f), new Vector3(-22, 7.5f, 8.3f));
            Plank(new Vector3(-6.4f, 0, -4), new Vector3(-12.3f, 3f, -4));
            Plank(new Vector3(2, -1f, -12.4f), new Vector3(2, 0f, -7.7f));

            // Things on the roofs
            Shed(new Vector3(-5, 0, 5), 0); Shed(new Vector3(23, 1.5f, -7), 1); Shed(new Vector3(-24, 3f, -10), 2); Shed(new Vector3(7, -1f, -25), 3);
            Unit(new Vector3(4.5f, 0, 4.5f)); Unit(new Vector3(14.5f, 1.5f, 1)); Unit(new Vector3(25, 4, 19)); Unit(new Vector3(-4.5f, 5.5f, 23)); Unit(new Vector3(-15, 3, -10)); Unit(new Vector3(-3, -1, -25)); Unit(new Vector3(24.5f, 4, 11));
            foreach (var p in new[] { new Vector3(-6.5f, 0, -6.5f), new Vector3(25, 1.5f, 2.5f), new Vector3(14, 4, 20.5f), new Vector3(6.5f, 5.5f, 13.5f), new Vector3(-26, 7.5f, 9.5f), new Vector3(-14, 3, 2.5f) }) Round("Vent", p + Vector3.up * 0.5f, 0.35f, 1f, "Metal");
            Prop("Crate", new Vector3(18, 4, 20.5f), 12); Prop("Crate", new Vector3(18.7f, 4, 20.6f), 50); Prop("Barrel", new Vector3(0, 5.5f, 25), 0); Prop("Barrel", new Vector3(-5, -1, -14.5f), 0);

            // Billboard on D
            foreach (float x in new[] { -4f, 4f }) Box("BillPost", new Vector3(x - 0.12f, 5.5f, 25.2f), new Vector3(x + 0.12f, 7.4f, 25.5f), "Metal", false);
            Box("Billboard", new Vector3(-5.5f, 7.4f, 25.2f), new Vector3(5.5f, 10.6f, 25.5f), "Black", false);
            Deco("BillGlow", new Vector3(0, 7.55f, 25.12f), new Vector3(10.6f, 0.1f, 0.06f), "NeonPink"); Deco("BillGlow", new Vector3(0, 10.45f, 25.12f), new Vector3(10.6f, 0.1f, 0.06f), "NeonPink");
            Sign("BOSCIS", new Vector3(0, 9.3f, 25.1f), 180f, 1.6f, new Color(1f, 0.85f, 0.3f));
            Sign("NOW WITH MORE NOSE", new Vector3(0, 8.05f, 25.1f), 180f, 0.45f, Color.white);

            // Water tower on E, with crates to climb it
            Vector3 w = new Vector3(-20, 7.5f, 16);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box("TowerLeg", w + new Vector3(x * 1.7f - 0.12f, 0, z * 1.7f - 0.12f), w + new Vector3(x * 1.7f + 0.12f, 2f, z * 1.7f + 0.12f), "Metal", false);
            Round("Tank", w + Vector3.up * 3.35f, 2.6f, 2.7f, "Plank", true, true);
            Round("TankBand", w + Vector3.up * 2.6f, 2.64f, 0.12f, "Metal", false); Round("TankBand", w + Vector3.up * 4.1f, 2.64f, 0.12f, "Metal", false);
            Vector3 s1 = w + new Vector3(4.2f, 1.5f, -1.4f), s2 = w + new Vector3(3.6f, 3.1f, 1.6f);
            Box("StepA", new Vector3(s1.x - 0.8f, 7.5f, s1.z - 0.8f), new Vector3(s1.x + 0.8f, s1.y, s1.z + 0.8f), "Brick");
            Box("StepB", new Vector3(s2.x - 0.8f, 7.5f, s2.z - 0.8f), new Vector3(s2.x + 0.8f, s2.y, s2.z + 0.8f), "Brick");
            Vector3 top = w + Vector3.up * 4.72f;

            Vector3 d = new Vector3(-2, 5.52f, 18), e = new Vector3(-14, 7.52f, 18), c = new Vector3(16, 4.02f, 16), b = new Vector3(17, 1.52f, -2);
            ClimbPaths.Add(new[] { new Vector3(5, 0, -3), b, new Vector3(19, 1.52f, 2), new Vector3(19, 4.02f, 10), c, new Vector3(5, 5.52f, 16), d, e, s1, s2, top + new Vector3(1f, 0, 0.6f) });
            ClimbPaths.Add(new[] { new Vector3(-4, 0, -4), new Vector3(-14, 3.02f, -4), new Vector3(-21, 3.02f, -4), new Vector3(-22, 7.52f, 10), new Vector3(-14.5f, 7.52f, 13f), s1, s2, top + new Vector3(-0.8f, 0, -0.8f) });

            // The rest of the city
            var rng = new System.Random(4);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f, r = 52f + rng.Next(22), sx = 9 + rng.Next(9), sz = 9 + rng.Next(9), y = rng.Next(-4, 20);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                NoNav(Box("Tower", new Vector3(p.x - sx / 2, Street, p.z - sz / 2), new Vector3(p.x + sx / 2, y, p.z + sz / 2), i % 2 == 0 ? "NightWall" : "NightWallB"));
                // Lit windows on the side that faces you
                bool alongX = Mathf.Abs(p.z) > Mathf.Abs(p.x);
                for (int k = 0; k < 9; k++)
                {
                    float u = (k % 3 - 1) * 0.3f, v = y - 2f - (k / 3) * 3.4f;
                    if (rng.Next(3) == 0) continue;
                    if (alongX) Deco("Window", new Vector3(p.x + u * sx, v, p.z - Mathf.Sign(p.z) * (sz / 2 + 0.03f)), new Vector3(1.5f, 1.7f, 0.05f), "NightGlow");
                    else Deco("Window", new Vector3(p.x - Mathf.Sign(p.x) * (sx / 2 + 0.03f), v, p.z + u * sz), new Vector3(0.05f, 1.7f, 1.5f), "NightGlow");
                }
            }
            Lamp(new Vector3(0, 3.4f, 0), new Color(1f, 0.8f, 0.55f), 14f, 1.4f);
            Lamp(new Vector3(0, 9.4f, 22), new Color(1f, 0.45f, 0.75f), 16f, 1.8f);
            Lamp(new Vector3(20, 5f, 0), new Color(0.5f, 0.75f, 1f), 15f, 1.4f);

            Spawn = new Pose(new Vector3(0, 0, -5), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(3, 0, -2), new Vector3(-3, 0, 0), new Vector3(0, 0, 3), new Vector3(16, 1.5f, -5), new Vector3(20, 1.5f, -1), new Vector3(21, 4, 14), new Vector3(2, -1, -18), new Vector3(-18, 3, -5), new Vector3(0, 5.5f, 20), new Vector3(-15, 7.5f, 21) });
            MonsterSpawns.Add(new Vector3(16, 4, 12));
            MonsterSpawns.Add(new Vector3(-25, 7.5f, 21));
            HillSpots.AddRange(new[] { new Vector3(0, 0, 0), new Vector3(20, 4, 15), new Vector3(0, 5.5f, 18), new Vector3(-19, 3, -5), new Vector3(2, -1, -20) });
            ItemSpots.AddRange(new[] { new Vector3(25, 1.5f, -9), new Vector3(27, 4, 21), new Vector3(-27, 7.5f, 23), new Vector3(-26, 3, 3), new Vector3(-5, -1, -27), new Vector3(7, 5.5f, 25), new Vector3(7, 0, -7) });
        }

        void Roof(float x0, float z0, float x1, float z1, float top, int n)
        {
            NoNav(Box("Building", new Vector3(x0 + 0.1f, Street, z0 + 0.1f), new Vector3(x1 - 0.1f, top - 0.25f, z1 - 0.1f), n % 2 == 0 ? "NightWall" : "NightWallB"));
            Box("RoofTop", new Vector3(x0, top - 0.25f, z0), new Vector3(x1, top, z1), n % 3 == 0 ? "Tarmac" : "Concrete");
            Deco("Ledge", new Vector3((x0 + x1) / 2, top - 0.3f, z0 - 0.02f), new Vector3(x1 - x0 + 0.3f, 0.35f, 0.3f), "HullDark"); Deco("Ledge", new Vector3((x0 + x1) / 2, top - 0.3f, z1 + 0.02f), new Vector3(x1 - x0 + 0.3f, 0.35f, 0.3f), "HullDark");
            Deco("Ledge", new Vector3(x0 - 0.02f, top - 0.3f, (z0 + z1) / 2), new Vector3(0.3f, 0.35f, z1 - z0 + 0.3f), "HullDark"); Deco("Ledge", new Vector3(x1 + 0.02f, top - 0.3f, (z0 + z1) / 2), new Vector3(0.3f, 0.35f, z1 - z0 + 0.3f), "HullDark");
            for (int i = 0; i < 4; i++)
            {
                float t = (i + 0.5f) / 4f;
                if ((i + n) % 3 == 0) continue;
                Deco("Window", new Vector3(Mathf.Lerp(x0, x1, t), top - 2.4f, z0 + 0.06f), new Vector3(1.4f, 1.6f, 0.05f), "NightGlow");
                Deco("Window", new Vector3(x1 - 0.06f, top - 2.4f, Mathf.Lerp(z0, z1, t)), new Vector3(0.05f, 1.6f, 1.4f), "NightGlow");
                Deco("Window", new Vector3(x0 + 0.06f, top - 2.4f, Mathf.Lerp(z0, z1, t)), new Vector3(0.05f, 1.6f, 1.4f), "NightGlow");
            }
        }

        void Plank(Vector3 a, Vector3 b) => Ramp(a, b, 2f, "Plank", 0.12f);
        void Unit(Vector3 p)
        {
            Box("AirCon", p + new Vector3(-0.8f, 0, -0.8f), p + new Vector3(0.8f, 1.1f, 0.8f), "Metal");
            Round("Fan", p + Vector3.up * 1.12f, 0.55f, 0.05f, "Black", false);
        }
        void Shed(Vector3 p, int n)
        {
            Box("Shed", p + new Vector3(-1.5f, 0, -1.5f), p + new Vector3(1.5f, 2.5f, 1.5f), n % 2 == 0 ? "Brick" : "NightWallB");
            Deco("ShedDoor", p + new Vector3(0, 1.05f, -1.53f), new Vector3(1.1f, 2.1f, 0.06f), "Door");
            Deco("ShedLight", p + new Vector3(0, 2.3f, -1.6f), new Vector3(0.5f, 0.12f, 0.16f), "NightGlow");
        }
    }

    /// <summary>A giant chess board in a castle courtyard at sunset.</summary>
    public class ChessBoardMap : GameMap
    {
        public const float Tile = 3f;
        public static Vector3 At(Square s) => new Vector3((s.X - 3.5f) * Tile, 0.02f, (s.Y - 3.5f) * Tile);
        /// <summary>Which square is this? False when it's off the board.</summary>
        public static bool Of(Vector3 p, out Square s)
        {
            s = new Square(Mathf.FloorToInt(p.x / Tile + 4f), Mathf.FloorToInt(p.z / Tile + 4f));
            return s.OnBoard;
        }

        protected override void BuildGeometry()
        {
            Id = "chessboard";
            Sky = new Color(0.25f, 0.32f, 0.62f);
            Horizon = new Color(1f, 0.66f, 0.42f);
            Ambient = new Color(0.6f, 0.55f, 0.58f);
            SunColor = new Color(1f, 0.82f, 0.6f);
            SunAngles = new Vector3(34f, -60f, 0);

            Box("Ground", new Vector3(-70, -0.5f, -70), new Vector3(70, -0.25f, 70), "Grass");
            Box("Court", new Vector3(-22, -0.3f, -22), new Vector3(22, -0.05f, 22), "Sidewalk");
            Box("Board", new Vector3(-12, -0.2f, -12), new Vector3(12, 0f, 12), "BoardLight");
            for (int x = 0; x < 8; x++) for (int y = 0; y < 8; y++)
            {
                var c = At(new Square(x, y));
                Make.Box(Geo, "Tile", new Vector3(c.x, 0.005f, c.z), new Vector3(Tile - 0.05f, 0.03f, Tile - 0.05f), (x + y) % 2 == 0 ? "BoardDark" : "BoardLight", 0f, false, 0.008f);
            }
            foreach (int s in new[] { -1, 1 })
            {
                Box("Border", new Vector3(-12.8f, -0.2f, s * 12.4f - 0.4f), new Vector3(12.8f, 0.18f, s * 12.4f + 0.4f), "Wood");
                Box("Border", new Vector3(s * 12.4f - 0.4f, -0.2f, -12f), new Vector3(s * 12.4f + 0.4f, 0.18f, 12f), "Wood");
                for (int i = 0; i < 8; i++)
                {
                    // Flat on the wooden edge, like a real board: standing letters are mirrored from behind.
                    var gold = new Color(1f, 0.85f, 0.3f);
                    Make.Text(transform, ((char)('A' + i)).ToString(), new Vector3(At(new Square(i, 0)).x, 0.2f, s * 12.4f), 0.55f, gold)
                        .transform.localRotation = Quaternion.Euler(90f, s > 0 ? 180f : 0f, 0);
                    Make.Text(transform, (i + 1).ToString(), new Vector3(s * 12.4f, 0.2f, At(new Square(0, i)).z), 0.55f, gold)
                        .transform.localRotation = Quaternion.Euler(90f, s > 0 ? 270f : 90f, 0);
                }
            }
            // Castle walls, towers and banners
            string[] mats = { "Banner", "PaintBlue" };
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90f, 0);
                BoxAt("CastleWall", q * new Vector3(0, 2.2f, 22f), new Vector3(44f, 5f, 1.2f), i * 90f, "Concrete", false);
                for (int k = -10; k <= 10; k++) if (k % 2 == 0) BoxAt("Merlon", q * new Vector3(k * 2f, 5.1f, 22f), new Vector3(1.3f, 0.9f, 1.2f), i * 90f, "Concrete", false);
                Round("Turret", q * new Vector3(22, 3.8f, 22), 2.4f, 8f, "Rock");
                Make.Shape(PrimitiveType.Sphere, Geo, "TurretRoof", q * new Vector3(22, 7.8f, 22), new Vector3(5.8f, 6f, 5.8f), "Purple");
                foreach (int k in new[] { -12, -4, 4, 12 }) Deco("Banner", q * new Vector3(k, 2.9f, 21.3f), new Vector3(1.6f, 3f, 0.06f), mats[i % 2], i * 90f);
                Prop("LampPost", q * new Vector3(15f, -0.05f, 15f), 45 + i * 90f);
                Prop("Tree", q * new Vector3(18.5f, -0.05f, 18.5f), i * 70f);
            }
            // Statues of the pieces, looking on
            string[] big = { "PieceKing", "PieceQueen", "PieceRook", "PieceKnight", "PieceBishop", "PieceRook" };
            for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 })
            {
                var g = Prop(big[i], new Vector3(s * 17f, -0.05f, -12.5f + i * 5f), s > 0 ? 270 : 90, false, null, "Piece", s > 0 ? Palette.Entries["PieceDark"].Color : Palette.Entries["PieceLight"].Color);
                g.transform.localScale = Vector3.one * 3.2f;
                Round("Plinth", new Vector3(s * 17f, 0.05f, -12.5f + i * 5f), 1f, 0.3f, "Concrete");
            }

            Spawn = new Pose(new Vector3(0, 0, -15), Quaternion.identity);
            for (int i = 0; i < 8; i++) { RunnerSpawns.Add(At(new Square(i, 0))); RunnerSpawns.Add(At(new Square(i, 7))); }
            MonsterSpawns.Add(new Vector3(0, 0, 15));
            ItemSpots.Add(Vector3.zero);
        }
    }

    /// <summary>The Banana Saloon: six stools around a table with a big gold cannon on it.</summary>
    public class SaloonMap : GameMap
    {
        /// <summary>Turns towards whoever's turn it is.</summary>
        public Transform Cannon { get; private set; }
        public Transform Drum { get; private set; }

        protected override void BuildGeometry()
        {
            Id = "saloon";
            Indoors = true;
            Sky = new Color(0.9f, 0.62f, 0.4f);
            Horizon = new Color(1f, 0.82f, 0.6f);
            Ambient = new Color(0.52f, 0.44f, 0.38f);
            SunIntensity = 0.35f;
            SunColor = new Color(1f, 0.8f, 0.55f);

            const float X = 9f, Z = 8f, H = 4.6f;
            Box("Outside", new Vector3(-40, -0.5f, -40), new Vector3(40, -0.05f, 40), "Sand");
            Box("Floor", new Vector3(-X, -0.2f, -Z), new Vector3(X, 0, Z), "Plank");
            WallX("North", Z, -X, X, H, "Plank");
            WallX("South", -Z, -X, X, H, "Plank", new Vector3(0, 1.8f, 2.6f));
            WallZ("West", -X, -Z, Z, H, "Plank", new Vector3(-4, 2, 2.4f), new Vector3(3, 2, 2.4f));
            WallZ("East", X, -Z, Z, H, "Plank");
            foreach (float z in new[] { -4f, 3f }) { Box("Sill", new Vector3(-X - 0.2f, 0, z - 1f), new Vector3(-X + 0.2f, 1f, z + 1f), "Wood"); Box("Pane", new Vector3(-X - 0.03f, 1f, z - 1f), new Vector3(-X + 0.03f, 2.4f, z + 1f), "Glass", false); }
            NoNav(Box("Ceiling", new Vector3(-X, H, -Z), new Vector3(X, H + 0.2f, Z), "Wood"));
            for (int i = -2; i <= 2; i++) Deco("Beam", new Vector3(i * 3.6f, H - 0.15f, 0), new Vector3(0.3f, 0.3f, Z * 2), "Wood");
            foreach (int s in new[] { -1, 1 }) Box("SwingDoor", new Vector3(s * 0.45f - 0.42f, 0.5f, -Z - 0.04f), new Vector3(s * 0.45f + 0.42f, 1.8f, -Z + 0.04f), "Red", false);

            // Bar
            Box("Bar", new Vector3(-5f, 0, 5f), new Vector3(5f, 1.05f, 5.8f), "Wood");
            Deco("BarTop", new Vector3(0, 1.09f, 5.4f), new Vector3(10.3f, 0.08f, 1.05f), "Leather");
            for (int r = 0; r < 3; r++)
            {
                Deco("Shelf", new Vector3(0, 1.3f + r * 0.75f, 7.65f), new Vector3(9f, 0.06f, 0.4f), "Wood");
                for (int i = 0; i < 14; i++) Round("Bottle", new Vector3(-4f + i * 0.61f, 1.5f + r * 0.75f, 7.65f), 0.07f + (i % 3) * 0.015f, 0.34f, new[] { "Green", "Orange", "Banana", "Blue", "Red" }[(i * 3 + r) % 5], false);
            }
            Deco("Mirror", new Vector3(0, 3.7f, 7.8f), new Vector3(4.5f, 1f, 0.05f), "Gold");
            Sign("THE BANANA SALOON", new Vector3(0, 3.7f, 7.75f), 180f, 0.42f, new Color(0.35f, 0.12f, 0.05f));
            for (int i = 0; i < 5; i++) Round("BarStool", new Vector3(-4 + i * 2f, 0.35f, 4.2f), 0.26f, 0.7f, "Leather");
            // Piano, tables, barrels
            Box("Piano", new Vector3(7.6f, 0, -3.4f), new Vector3(8.8f, 1.5f, -0.8f), "Black");
            Deco("Keys", new Vector3(7.45f, 0.85f, -2.1f), new Vector3(0.35f, 0.08f, 2.3f), "PaintWhite");
            foreach (var p in new[] { new Vector3(-6.8f, 0, -5.8f), new Vector3(6.6f, 0, -5.8f), new Vector3(7f, 0, 2.6f) }) Prop("Table", p, 0);
            Prop("Barrel", new Vector3(-8.2f, 0, 6.8f), 0); Prop("Barrel", new Vector3(-7.4f, 0, 7.2f), 0); Prop("Barrel", new Vector3(-7.9f, 0.88f, 7f), 0);
            Prop("Crate", new Vector3(8f, 0, 6.8f), 30);
            Deco("Poster", new Vector3(8.82f, 2.6f, 2.5f), new Vector3(0.04f, 1.4f, 1f), "Belly");
            Sign("WANTED\n\nTHE HOLLOW\n\n500\nBANANAS", new Vector3(8.78f, 2.6f, 2.5f), 270f, 0.13f, new Color(0.25f, 0.12f, 0.06f));

            // The table
            var t = Prop("Table", Vector3.zero, 0, false);
            t.transform.localScale = new Vector3(1.75f, 0.72f, 1.75f);
            Round("TableSolid", new Vector3(0, 0.27f, 0), 1.6f, 0.54f, "Wood").GetComponent<Renderer>().enabled = false;
            Round("Felt", new Vector3(0, 0.557f, 0), 1.5f, 0.02f, "Felt", false);
            for (int i = 0; i < 6; i++)
            {
                var q = Quaternion.Euler(0, i * 60f + 30f, 0);
                Vector3 p = q * new Vector3(0, 0, -2.35f);
                Round("Stool", p + Vector3.up * 0.16f, 0.42f, 0.32f, "Leather", true, true);
                Seats.Add(new Pose(p + Vector3.up * 0.33f, q));
            }
            // Wagon-wheel lamp
            Round("Wheel", new Vector3(0, 3.5f, 0), 1.3f, 0.08f, "Wood", false);
            for (int i = 0; i < 6; i++) Deco("Candle", Quaternion.Euler(0, i * 60f, 0) * new Vector3(1.15f, 0, 0) + Vector3.up * 3.65f, new Vector3(0.1f, 0.24f, 0.1f), "NightGlow");
            Deco("Chain", new Vector3(0, 4.1f, 0), new Vector3(0.05f, 1.1f, 0.05f), "Metal");
            Lamp(new Vector3(0, 3.1f, 0), new Color(1f, 0.8f, 0.5f), 12f, 2.4f);
            Lamp(new Vector3(0, 3.2f, 6.4f), new Color(1f, 0.65f, 0.4f), 8f, 1.4f);

            Spawn = new Pose(new Vector3(0, 0, -5.5f), Quaternion.identity);
            foreach (var s in Seats) RunnerSpawns.Add(s.position);
            MonsterSpawns.Add(new Vector3(5, 0, 0));
        }

        protected override void AfterBuild()
        {
            Cannon = new GameObject("Cannon").transform;
            Cannon.SetParent(Dynamic, false);
            Cannon.localPosition = new Vector3(0, 0.57f, 0);
            var m = Make.Model("RouletteCannon", Cannon);
            if (m == null) return;
            m.transform.localScale *= 0.7f;
            Drum = Make.Find(m.transform, "Gold_Drum");
        }
    }
}
