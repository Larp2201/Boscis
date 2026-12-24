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
                                           "BUNNY WORLD", "VINE & DINE", "SOFAS", "PHOTOS", "NO SHOES", "CINEMA", "BOOKS", "ICE CREAM", "GAMES", "SALE", "PETS (GONE)", "BIG SHOES", "TEETH", "CANDLES", "WIGS", "KEYS CUT", "DO NOT ENTER", "LAMPS", "MASKS", "CAKE", "SOCKS", "ROPE & CO", "MIRRORS", "KNIVES", "TEDDY BEARS", "CLOSED" };
        static readonly string[] Neon = { "NeonPink", "NeonBlue", "NeonGreen", "NightGlow" };

        protected override void BuildGeometry()
        {
            Id = "mall";
            Indoors = true;
            Sky = new Color(0.1f, 0.1f, 0.14f);
            Ambient = new Color(0.64f, 0.61f, 0.61f);
            SunIntensity = 0.3f;
            SunColor = new Color(0.8f, 0.86f, 1f);
            Fog = true;
            FogColor = new Color(0.2f, 0.18f, 0.22f);
            FogStart = 22f;
            FogEnd = 100f;

            // Shops along a hall 96 metres long; a food court with a play frame at one end, a cinema at the other.
            const float L = 48f, D = 22f, Far = 74f;
            Box("Floor", V(-Far, -0.3f, -D), V(Far, 0f, D), "MallFloor");
            foreach (int s in new[] { -1, 1 })
            {
                WallX("Back", s * D, -L, L, H, "MallWall");
                WallX("Back", s * 20f, L, Far, H, "MallWall");
                WallX("Back", s * 20f, -Far, -L, H, "MallWall");
                WallZ("End", s * Far, -20f, 20f, H, "MallWall");
                for (int k = -1; k <= 1; k += 2) Box("EndPiece", V(s * L - 0.15f, 0, k < 0 ? -D : 10f), V(s * L + 0.15f, H, k < 0 ? -10f : D), "MallWall", false);
            }
            NoNav(Box("Roof", V(-Far, H, -D), V(Far, H + 0.3f, D), "Ceiling"));
            for (int i = -5; i <= 5; i++) Deco("Skylight", V(i * 7.8f, H - 0.04f, 0), V(5.8f, 0.06f, 7.4f), "Window");
            for (int i = -5; i <= 5; i++) Prop("SkyFrame", V(i * 7.8f, H, 0), 0, false);
            Trim(L);
            foreach (float x in new[] { -38f, -19f, 0f, 19f, 38f }) Lamp(V(x, H - 1.6f, 0), new Color(1f, 0.93f, 0.84f), 26f, 2.1f);

            // Upper floor: shops and walkways, open in the middle
            foreach (int s in new[] { -1, 1 })
            {
                Box("Upper", V(-L, F2 - 0.3f, s < 0 ? -D : 5), V(L, F2, s < 0 ? -5 : D), "MallFloor");
                foreach (var r in new[] { V(-39.8f, -18.2f, 0), V(-13.8f, -2.2f, 0), V(2.2f, 13.8f, 0), V(18.2f, 39.8f, 0) }) Handrail(r.x, r.y, s * 5.05f);
                Box("UpperEnd", V(s < 0 ? -L : 40f, F2 - 0.3f, -5), V(s < 0 ? -40f : L, F2, 5), "MallFloor");
                Box("Bridge", V(s * 16f - 2f, F2 - 0.3f, -5), V(s * 16f + 2f, F2, 5), "MallFloor");
                foreach (int k in new[] { -1, 1 }) CrossRail(s * 16f + k * 2f);
                foreach (int k in new[] { -1, 1 })
                {
                    // Two escalators at each end, side by side
                    float z = k * 2.2f;
                    Ramp(V(s * 26.5f, 0, z), V(s * 40.1f, F2, z), 2.4f, "Metal", 0.35f).GetComponent<MeshRenderer>().enabled = false;
                    Prop("Escalator", V(s * 26.5f, -0.1f, z), -90f * s, false);
                    foreach (int e in new[] { -1, 1 })
                    {
                        var rail = Make.Box(Geo, "EscalatorRail", V(s * 33.3f, F2 / 2 + 0.55f, z + e * 1.3f), V(0.12f, 0.9f, 14.2f), "Black", 0f, true);
                        rail.GetComponent<MeshRenderer>().enabled = false;
                        rail.transform.localRotation = Quaternion.LookRotation(V(s * 13.6f, F2, 0));
                        NoNav(rail);
                    }
                    Box("Column", V(s * 40f - 0.4f, 0, k * 6.2f - 0.4f), V(s * 40f + 0.4f, F2 - 0.3f, k * 6.2f + 0.4f), "MallWall", false);
                    foreach (float x in new[] { 8f, 24f }) NoNav(Prop("MallColumn", V(s * x, 0, k * 5.5f), 0));
                }
            }
            Box("Bridge", V(-2, F2 - 0.3f, -5), V(2, F2, 5), "MallFloor");
            CrossRail(-2f); CrossRail(2f);

            int n = 0;
            for (int floor = 0; floor < 2; floor++)
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 9; i++) Shop(-40f + i * 10f, s, floor * F2, floor == 0 ? F2 - 0.3f : H, n++);

            // Fountain (dry), planters, benches
            foreach (float x in new[] { -8.5f, 8.5f })
            {
                Prop("MallFountain", V(x, 0, 0), 0);
                Prop("Fern", V(x, 2.15f, 0), 0, false);
                Prop("Fern", V(x + 1.4f, 0.55f, 0.6f), 40, false);
                Prop("Fern", V(x - 1.2f, 0.5f, -0.9f), 160, false).transform.localScale = Vector3.one * 0.7f;
            }
            foreach (float x in new[] { -44f, -21f, 21f, 44f })
            {
                Prop("PlanterBench", V(x, 0, 0), 0);
                Prop("Palm", V(x, 0.64f, 0), x * 3, false).transform.localScale = Vector3.one * 0.95f;
                Box("PlanterUp", V(x - 0.8f, F2, 6.4f), V(x + 0.8f, F2 + 0.55f, 7.6f), "Brick");
                Prop("Fern", V(x, F2 + 0.9f, 7f), 10, false);
            }
            foreach (float x in new[] { -14f, -3f, 3f, 14f }) { Prop("Bench", V(x, 0, 4.4f), 180); Prop("Bench", V(x, 0, -4.4f), 0); }
            // A kiosk, vending machines, one of those cars you can win.
            NoNav(Prop("MallKiosk", V(0, 0, 0), 180));
            Lamp(V(0, 2.2f, 0), new Color(1f, 0.85f, 0.55f), 7f, 1.1f);
            foreach (int k in new[] { -1, 1 })
            for (int i = 0; i < 3; i++) Prop("Vending", V(47.4f, 0, 11.4f + i * 1.15f), -90, true, null, "Red", i == 1 ? new Color(0.12f, 0.35f, 0.75f) : new Color(0.75f, 0.12f, 0.1f));
            for (int i = 0; i < 2; i++) Prop("Vending", V(-47.4f, F2, -11.4f - i * 1.15f), 90, true);
            Round("WinStand", V(-31f, 0.2f, 0), 0.8f, 0.4f, "Red");
            Prop("Mannequin", V(-31f, 0.4f, 0), 90, false, null, "Paint", new Color(0.5f, 0.16f, 0.6f));
            var rng = new System.Random(3);
            for (int i = 0; i < 44; i++) Small(Deco("Litter", V(rng.Next(-46, 47), 0.012f + (i % 2) * F2, (i % 2 == 0 ? rng.Next(-8, 9) : rng.Next(6, 9))), V(0.2f + (float)rng.NextDouble() * 0.4f, 0.01f, 0.25f), i % 3 == 0 ? "Belly" : i % 3 == 1 ? "Concrete" : "Leaf", rng.Next(90)));
            for (int i = 0; i < 18; i++) { var fern = Prop("Fern", V(-38f + i * 4.4f, F2 + 0.02f, (i % 2 == 0 ? 1 : -1) * 4.8f), i * 50, false); fern.transform.localScale = Vector3.one * (0.8f + (i % 3) * 0.3f); } // growing over the edge
            FoodCourt();
            Cinema();

            Spawn = new Pose(V(0, 0, -7f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { V(-5, 0, 7f), V(6, 0, 7f), V(-14, 0, -7f), V(14, 0, -7f), V(-24, 0, 7.4f), V(24, 0, -7.4f), V(-14, F2, 7.5f), V(14, F2, -7.5f), V(0, F2, 0), V(-43f, F2, 4f), V(-60f, 0, 0), V(56f, 0, -8f), V(43f, F2, -3f) });
            MonsterSpawns.AddRange(new[] { V(44f, 0, 6), V(-44f, 0, -6), V(66f, 0, 12f) });
            HillSpots.AddRange(new[] { V(0, F2, 0), V(-14f, 0, 0), V(43.5f, F2, 0), V(-43.5f, F2, -3), V(14f, 0, 0), V(-67f, 0, 8f), V(69f, 0, 0) });
            for (int i = 0; i < 6; i++) { ItemSpots.Add(V(-31.5f + i * 10f, i % 2 * F2, 16f)); ItemSpots.Add(V(-28.5f + i * 10f, (i + 1) % 2 * F2, -16f)); }
            ItemSpots.AddRange(new[] { V(-70f, 0.6f, -12f), V(71f, 1.1f, 6f), V(56f, 0.1f, -16f) });
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Tables under a dead banana sign, and a play frame that's a lot more fun with long arms.</summary>
        void FoodCourt()
        {
            Deco("Tiles", V(-61f, 0.01f, 0), V(25.6f, 0.02f, 39.6f), "HubTile");
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) if (i + k != 3 || k == 0) Prop("LunchTable", V(-54f - i * 4.4f, 0, 4f + k * 4.2f), 90 + (i * 5 + k * 3) % 7 * 5 - 15, true);
            string[] food = { "NOODLE NOSE", "BURGER BRUTE", "SOUP" };
            for (int i = 0; i < 3; i++)
            {
                float z = 14f - i * 7f;
                Box("Stall", V(-73.6f, 0, z - 3f), V(-70.6f, 1.05f, z + 3f), i % 2 == 0 ? "Red" : "Orange");
                Box("StallTop", V(-73.8f, 2.9f, z - 3.1f), V(-70.2f, 3.7f, z + 3.1f), "HullDark", false);
                Sign(food[i], V(-70.12f, 3.3f, z), 90f, 0.5f, i == 1 ? new Color(1f, 0.55f, 0.4f) : new Color(0.6f, 1f, 0.7f));
                Deco("NeonLine", V(-70.12f, 2.98f, z), V(0.05f, 0.06f, 5.6f), i == 1 ? "NeonOrange" : "NeonGreen");
                Small(Deco("Till", V(-71f, 1.2f, z - 1.6f), V(0.4f, 0.3f, 0.4f), "Gunmetal"));
                Deco("StallTopEdge", V(-72.05f, 1.07f, z), V(3.2f, 0.06f, 6.2f), "Stealth");
                for (int j = 0; j < 12; j++) Deco("Awning", V(-69.95f, 2.66f, z - 2.84f + j * 0.516f), V(0.05f, 0.42f, 0.5f), j % 2 == 0 ? "White" : i == 1 ? "Orange" : "Green");
                for (int j = 0; j < 3; j++) Deco("Menu", V(-73.75f, 2.2f, z - 1.9f + j * 1.9f), V(0.05f, 1f, 1.7f), "Light");
                for (int j = 0; j < 9; j++) Small(Deco("MenuLine", V(-73.71f, 2.5f - (j / 3) * 0.26f, z - 1.9f + (j % 3) * 1.9f), V(0.02f, 0.06f, 1.1f), "Black"));
                Lamp(V(-71.6f, 2.6f, z), new Color(1f, 0.84f, 0.6f), 7f, 1.1f);
            }
            // Play frame: three floors of padded boxes with holes, a net to climb, tubes and a slide.
            string[] pad = { "Red", "Blue", "Yellow", "Green" };
            const float X = -60f, Z = -11f;
            for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++)
                Round("PlayPost", V(X - 6f + i * 4f, 3.4f, Z - 4f + k * 4f), 0.14f, 6.8f, pad[(i + k) % 4]);
            for (int f = 0; f < 3; f++)
                for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++)
                {
                    if ((f + i * 2 + k) % 5 == 0) continue; // holes to climb through
                    Box("PlayFloor", V(X - 6f + i * 4f, 1.9f + f * 2f, Z - 4f + k * 4f), V(X - 2f + i * 4f, 2.05f + f * 2f, Z + k * 4f), pad[(f + i + k) % 4]);
                }
            for (int i = 0; i < 9; i++) Box("NetH", V(X - 6f, 0.5f + i * 0.7f, Z + 3.95f), V(X + 6f, 0.56f + i * 0.7f, Z + 4.05f), "Rope", false);
            for (int i = 0; i < 17; i++) Deco("NetV", V(X - 6f + i * 0.75f, 3.2f, Z + 4f), V(0.05f, 6f, 0.05f), "Rope");
            Ramp(V(X + 11.2f, 0.1f, Z - 2f), V(X + 5.9f, 4f, Z - 2f), 1.4f, "Yellow", 0.14f);
            foreach (int s in new[] { -1, 1 }) { var side = Ramp(V(X + 11.2f, 0.42f, Z - 2f + s * 0.75f), V(X + 5.9f, 4.32f, Z - 2f + s * 0.75f), 0.12f, "Red", 0.4f); NoNav(side); }
            var tube = Round("PlayTube", V(X - 9f, 4.6f, Z - 2f), 0.95f, 6f, "Blue"); tube.transform.localRotation = Quaternion.Euler(0, 0, 90f); NoNav(tube);
            Box("BallPit", V(X - 13.6f, 0, Z - 4.4f), V(X - 8f, 0.7f, Z - 4.2f), "Mat", false); Box("BallPit", V(X - 13.6f, 0, Z + 2f), V(X - 8f, 0.7f, Z + 2.2f), "Mat", false); Box("BallPit", V(X - 8.2f, 0, Z - 4.2f), V(X - 8f, 0.7f, Z + 2f), "Mat", false);
            var rng = new System.Random(6);
            for (int i = 0; i < 90; i++) Small(Make.Shape(PrimitiveType.Sphere, Geo, "Ball", V(X - 13.4f + (float)rng.NextDouble() * 5.4f, 0.12f + (float)rng.NextDouble() * 0.3f, Z - 4f + (float)rng.NextDouble() * 5.8f), Vector3.one * 0.3f, pad[i % 4]));
            Lamp(V(-61f, 6.6f, 7f), new Color(1f, 0.86f, 0.7f), 18f, 1.3f);
            Lamp(V(-60f, 7.6f, -11f), new Color(0.7f, 0.85f, 1f), 14f, 1.2f);
        }

        /// <summary>One screen, still running, nobody left in the seats. Nearly nobody.</summary>
        void Cinema()
        {
            const float X0 = 52f;
            Box("CinemaWall", V(X0 - 0.15f, 0, -19.8f), V(X0 + 0.15f, H, -11f), "Banner", false);
            Box("CinemaWall", V(X0 - 0.15f, 0, -7.6f), V(X0 + 0.15f, H, 7.6f), "Banner", false);
            Box("CinemaWall", V(X0 - 0.15f, 0, 11f), V(X0 + 0.15f, H, 19.8f), "Banner", false);
            foreach (int s in new[] { -1, 1 }) Box("CinemaLintel", V(X0 - 0.15f, 3.2f, s * 9.3f - 1.7f), V(X0 + 0.15f, H, s * 9.3f + 1.7f), "Banner", false);
            Sign("CINEMA", V(X0 - 0.2f, 6.2f, 0), 270f, 1.7f, new Color(1f, 0.45f, 0.75f));
            Deco("NeonLine", V(X0 - 0.2f, 5.2f, 0), V(0.05f, 0.07f, 9f), "NeonPink");
            Box("Popcorn", V(49.2f, 0, -3.5f), V(50.2f, 1.05f, 3.5f), "Red");
            Deco("Carpet", V(63f, 0.012f, 0), V(21.6f, 0.02f, 39.4f), "Banner");
            Deco("ScreenFrame", V(73.7f, 4.4f, 0), V(0.1f, 6.4f, 25f), "Black");
            Deco("BigScreen", V(73.62f, 4.4f, 0), V(0.06f, 5.8f, 24f), "Window");
            Deco("Shape", V(73.57f, 3.6f, 3f), V(0.04f, 3.4f, 1.3f), "Shadow");
            Small(Make.Shape(PrimitiveType.Sphere, Geo, "Shape", V(73.57f, 5.6f, 3f), V(0.05f, 1.1f, 0.9f), "Shadow"));
            foreach (int s in new[] { -1, 1 }) Small(Make.Shape(PrimitiveType.Sphere, Geo, "Shape", V(73.54f, 5.7f, 3f + s * 0.2f), V(0.04f, 0.14f, 0.2f), "MonsterEye"));
            Box("ScreenStage", V(71f, 0, -13f), V(73.8f, 1f, 13f), "Wood");
            // Rows of seats going up towards the back
            for (int r = 0; r < 5; r++)
            {
                float x = 66.5f - r * 2.3f, y = r * 0.45f;
                if (r > 0) Box("Tier", V(x - 1.15f, 0, -7f), V(x + 1.15f, y, 7f), "ShopTile");
                for (int i = 0; i < 12; i++)
                {
                    if ((i * 7 + r * 5) % 23 == 4) continue;
                    float z = -6.3f + i * 1.14f;
                    NoNav(Prop("CinemaSeat", V(x, y, z), 90f, true));
                }
            }
            Prop("Skeleton", V(62.2f, 0.9f, 3.96f), 90, false);
            Lamp(V(70f, 4.4f, 0), new Color(0.6f, 0.78f, 1f), 19f, 1.6f);
        }

        static readonly Color[] Cloth = { new Color(0.42f, 0.09f, 0.1f), new Color(0.1f, 0.28f, 0.34f), new Color(0.5f, 0.32f, 0.08f), new Color(0.2f, 0.24f, 0.13f), new Color(0.28f, 0.13f, 0.32f) };

        /// <summary>Dark lines in the marble, a lit edge along the floor above, flags for a sale that ended long ago.</summary>
        void Trim(float half)
        {
            for (int i = 0; i <= 9; i++) Deco("Band", V(-45f + i * 10f, 0.006f, 0), V(0.35f, 0.012f, 19.2f), "ShopTile");
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { 3.9f, 9.2f }) Deco("Band", V(0, 0.007f, s * z), V(half * 2f - 0.6f, 0.012f, 0.35f), "ShopTile");
                Deco("Edge", V(0, F2 - 0.15f, s * 4.97f), V(80f, 0.42f, 0.1f), "White");
                Deco("EdgeLight", V(0, F2 - 0.31f, s * 4.9f), V(80f, 0.03f, 0.03f), "NeonOrange");
                for (int i = 0; i < 4; i++)
                {
                    float x = s * (4f + i * 7.8f) + 3.9f * s;
                    if (Mathf.Abs(x) > 26f) continue;
                    var flag = Deco("Flag", V(x, 7.35f, 0), V(1.5f, 2.6f, 0.03f), i % 2 == 0 ? "Red" : "Banana");
                    Deco("FlagPole", V(x, 8.7f, 0), V(1.7f, 0.05f, 0.05f), "Metal");
                    foreach (int k in new[] { -1, 1 }) { Deco("FlagWire", V(x + k * 0.8f, 9.1f, 0), V(0.012f, 0.8f, 0.012f), "Black"); Sign(i % 2 == 0 ? "SALE" : "70% OFF", V(x, 7.5f, k * 0.03f), k > 0 ? 0f : 180f, 0.42f, i % 2 == 0 ? Color.white : new Color(0.25f, 0.05f, 0.05f)); }
                }
            }
        }

        /// <summary>Behind the glass: dummies in last year's shirts on a low stage.</summary>
        void Window(float x, float y, float front, int s, int n)
        {
            Box("Stage", new Vector3(x - 1.6f, y, Mathf.Min(front + s * 0.3f, front + s * 1.5f)), new Vector3(x + 1.6f, y + 0.24f, Mathf.Max(front + s * 0.3f, front + s * 1.5f)), "Wood", false);
            for (int i = 0; i < 2; i++) Prop("Mannequin", new Vector3(x - 0.75f + i * 1.5f, y + 0.24f, front + s * (0.8f + i * 0.2f)), (s > 0 ? 180f : 0f) + (n * 31 + i * 47) % 50 - 25, false, null, "Paint", Cloth[(n + i * 2) % Cloth.Length]);
        }

        void CrossRail(float x)
        {
            Box("GlassRail", V(x - 0.03f, F2, -5f), V(x + 0.03f, F2 + 0.85f, 5f), "Glass", false);
            Box("RailTop", V(x - 0.06f, F2 + 0.85f, -5f), V(x + 0.06f, F2 + 0.94f, 5f), "Metal", false);
        }

        void Handrail(float x0, float x1, float z)
        {
            Box("GlassRail", new Vector3(x0, F2, z - 0.03f), new Vector3(x1, F2 + 0.85f, z + 0.03f), "Glass", false);
            Box("RailTop", new Vector3(x0, F2 + 0.85f, z - 0.06f), new Vector3(x1, F2 + 0.94f, z + 0.06f), "Metal", false);
        }

        void Shop(float x, int s, float y, float top, int n)
        {
            float front = s * 10f, back = s * 21.85f, z0 = Mathf.Min(front, back), z1 = Mathf.Max(front, back);
            Box("ShopWall", new Vector3(x - 5.1f, y, z0), new Vector3(x - 4.9f, top, z1), "MallWall", false);
            if (x > 39f) Box("ShopWall", new Vector3(x + 4.9f, y, z0), new Vector3(x + 5.1f, top, z1), "MallWall", false);
            if (top - y > 4.3f) Box("OverShop", new Vector3(x - 5f, y + 4.2f, front - 0.12f), new Vector3(x + 5f, top, front + 0.12f), "MallWall", false);
            string name = Names[n % Names.Length];
            bool lit = n % 3 != 2;
            Color c = !lit ? new Color(0.45f, 0.45f, 0.5f) : n % 4 == 0 ? new Color(1f, 0.45f, 0.75f) : n % 4 == 1 ? new Color(0.5f, 0.78f, 1f) : new Color(0.5f, 1f, 0.65f);
            Sign(name, new Vector3(x, y + 3.6f, front - s * 0.2f), s > 0 ? 180f : 0f, 0.56f, c);
            if (lit) Deco("NeonLine", new Vector3(x, y + 3.17f, front - s * 0.19f), new Vector3(8.6f, 0.05f, 0.05f), Neon[n % 4]);

            if (n % 7 == 5) // closed: shutter half down, duck under it
            {
                NoNav(Prop("MallShutter", new Vector3(x, y, front), s > 0 ? 180f : 0f));
            }
            else // shop window on one side, open on the other
            {
                float k = n % 2 == 0 ? -1 : 1;
                NoNav(Prop(k * s < 0 ? "MallFrontA" : "MallFrontB", new Vector3(x, y, front), s > 0 ? 180f : 0f));
                if (n % 5 < 2 || n % 5 == 4) Window(x + k * 3f, y, front, s, n);
                Box("ShopWindow", new Vector3(Mathf.Min(x + k * 1.2f, x + k * 4.9f), y + 0.2f, front - 0.02f), new Vector3(Mathf.Max(x + k * 1.2f, x + k * 4.9f), y + 2.86f, front + 0.02f), "Glass", false);
            }
            if (lit)
            {
                var glow = n % 3 == 0 ? new Color(1f, 0.86f, 0.68f) : n % 4 == 0 ? new Color(1f, 0.6f, 0.85f) : n % 4 == 1 ? new Color(0.62f, 0.8f, 1f) : new Color(0.75f, 1f, 0.8f);
                Lamp(new Vector3(x, y + 2.9f, s * 13.4f), glow, 11f, 1.8f);
                for (int i = -1; i <= 1; i += 2) LightPanel(new Vector3(x + i * 2.4f, (top - y > 4.3f ? y + 4.4f : top) - 0.03f, s * 15f), new Vector3(1.8f, 0.05f, 0.4f), glow);
            }
            // Colour on the side walls, and pictures nobody took down
            string[] tint = { "HouseB", "Banner", "HouseC", "Olive", "RoyalRed", "Blue" };
            foreach (int e in new[] { -1, 1 })
            {
                float wall = x + e * 4.885f;
                Deco("Dado", new Vector3(wall, y + 0.55f, s * 15.8f), new Vector3(0.03f, 1.1f, 11.4f), "Wood"); Deco("DadoTop", new Vector3(wall - e * 0.02f, y + 1.13f, s * 15.8f), new Vector3(0.06f, 0.07f, 11.4f), lit ? Neon[n % 4] : "Gunmetal");
                for (int i = 0; i < 3; i++)
                {
                    if ((n + i * 2 + e) % 4 == 3) continue;
                    float pz = s * (12.6f + i * 3.1f), high = i % 2 == 0 ? 1.2f : 0.85f;
                    Deco("Frame", new Vector3(wall, y + 2.05f, pz), new Vector3(0.04f, high + 0.1f, 1f), "Black"); Deco("Poster", new Vector3(wall - e * 0.02f, y + 2.05f, pz), new Vector3(0.02f, high, 0.9f), i % 2 == 0 ? "White" : "Yellow");
                    Deco("PosterArt", new Vector3(wall - e * 0.03f, y + 2.05f + high * 0.12f, pz), new Vector3(0.02f, high * 0.55f, 0.7f), tint[(n + i) % 6]); Deco("PosterLine", new Vector3(wall - e * 0.03f, y + 2.05f - high * 0.34f, pz), new Vector3(0.02f, 0.07f, 0.6f), "Black");
                }
            }
            // What's left inside
            float mid = s * 15.5f, face = s > 0 ? 180f : 0f;
            string[] cloth = { "Red", "Blue", "Yellow", "Green", "Orange", "Purple" };
            switch (n % 5)
            {
                case 0:
                    Prop("ShopDesk", new Vector3(x - 2.1f, y, mid), face);
                    Prop("ClothesRack", new Vector3(x + 2.6f, y, mid - s * 0.6f), 80 + n * 7, true);
                    Prop("Crate", new Vector3(x + 3f, y, s * 20.6f), 10); Prop("Crate", new Vector3(x + 2.5f, y, s * 20.8f), 40); Prop("Crate", new Vector3(x + 2.8f, y + 0.5f, s * 20.7f), 65);
                    for (int i = 0; i < 2; i++) Prop("Bookcase", new Vector3(x - 3.6f + i * 2.1f, y, s * 21.45f), s > 0 ? 180 : 0, true);
                    break;
                case 1:
                    for (int i = 0; i < 2; i++)
                    {
                        Prop("Bookcase", new Vector3(x - 2f + i * 3f, y, s * 21.45f), s > 0 ? 180 : 0, true);
                        Box("Shelf", new Vector3(x - 3.5f + i * 3.8f, y, mid - 1.6f), new Vector3(x - 2.9f + i * 3.8f, y + 1.7f, mid + 1.6f), "Wood");
                        for (int j = 0; j < 6; j++) Deco("Goods", new Vector3(x - 3.2f + i * 3.8f, y + 1.82f, mid - 1.3f + j * 0.5f), new Vector3(0.36f, 0.25f, 0.34f), cloth[(n + j) % 6], j * 13);
                    }
                    break;
                case 2:
                    Prop("ShopDesk", new Vector3(x, y, s * 19.6f), face);
                    for (int i = 0; i < 3; i++) Prop("Table", new Vector3(x - 3f + i * 3f, y, mid + (i % 2) * s * 1.6f), i * 20).transform.localScale = Vector3.one * 0.8f;
                    break;
                case 3:
                    for (int i = 0; i < 4; i++) // arcade machines / display cases
                    {
                        float ax = x - 3.4f + i * 2.2f;
                        NoNav(Prop("ArcadeCab", new Vector3(ax, y, s * 21.2f), face + (i * 5 + n) % 3 * 4 - 4));
                    }
                    break;
                default:
                    Prop("Couch", new Vector3(x - 2.4f, y, mid), face, true, null, "Paint", Cloth[n % Cloth.Length]);
                    Prop("Couch", new Vector3(x + 2f, y, mid + s * 1.4f), face - 78, true, null, "Paint", Cloth[(n + 2) % Cloth.Length]);
                    Prop("Barrel", new Vector3(x + 3.4f, y, s * 20.4f), 0);
                    Prop("Bookcase", new Vector3(x + 0.6f, y, s * 21.45f), s > 0 ? 180 : 0, true);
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

            NoNav(Box("Street", new Vector3(-160, Street - 0.3f, -160), new Vector3(160, Street, 160), "Tarmac"));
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

            MoreRoofs();

            // Things on the roofs
            Shed(new Vector3(-5, 0, 5), 0); Shed(new Vector3(23, 1.5f, -7), 1); Shed(new Vector3(-24, 3f, -10), 2); Shed(new Vector3(7, -1f, -25), 3);
            Unit(new Vector3(4.5f, 0, 4.5f)); Unit(new Vector3(14.5f, 1.5f, 1)); Unit(new Vector3(25, 4, 19)); Unit(new Vector3(-4.5f, 5.5f, 23)); Unit(new Vector3(-15, 3, -10)); Unit(new Vector3(-3, -1, -25)); Unit(new Vector3(24.5f, 4, 11));
            foreach (var p in new[] { new Vector3(-6.5f, 0, -6.5f), new Vector3(25, 1.5f, 2.5f), new Vector3(14, 4, 20.5f), new Vector3(6.5f, 5.5f, 13.5f), new Vector3(-26, 7.5f, 9.5f), new Vector3(-14, 3, 2.5f) }) Round("Vent", p + Vector3.up * 0.5f, 0.35f, 1f, "Metal");
            Prop("Crate", new Vector3(18, 4, 20.5f), 12); Prop("Crate", new Vector3(18.7f, 4, 20.6f), 50); Prop("Barrel", new Vector3(0, 5.5f, 25), 0); Prop("Barrel", new Vector3(-5, -1, -14.5f), 0);

            // Billboard on D
            NoNav(Prop("Hoarding", new Vector3(0, 5.5f, 25.2f), 180f));
            foreach (var at in new[] { new Vector3(3.6f, 5.5f, 21f), new Vector3(27f, 4f, 9.4f), new Vector3(-25.6f, 3f, 2.6f), new Vector3(-13.4f, 7.5f, 22.6f), new Vector3(9f, -1f, -13.4f), new Vector3(33.4f, 6f, 20.6f), new Vector3(-46.6f, 5f, -14.6f), new Vector3(-33.6f, 9f, 34.6f) }) NoNav(Prop("RoofBits", at, at.x * 37f));
            Deco("BillGlow", new Vector3(0, 7.55f, 25.12f), new Vector3(10.6f, 0.1f, 0.06f), "NeonPink"); Deco("BillGlow", new Vector3(0, 10.45f, 25.12f), new Vector3(10.6f, 0.1f, 0.06f), "NeonPink");
            Sign("BOSCIS", new Vector3(0, 9.3f, 25.1f), 180f, 1.6f, new Color(1f, 0.85f, 0.3f));

            // Water tower on E, with crates to climb it
            Vector3 w = new Vector3(-20, 7.5f, 16);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box("TowerLeg", w + new Vector3(x * 1.6f - 0.1f, 0, z * 1.6f - 0.1f), w + new Vector3(x * 1.6f + 0.1f, 2f, z * 1.6f + 0.1f), "Metal", false).GetComponent<Renderer>().enabled = false;
            Round("Tank", w + Vector3.up * 3.35f, 2.6f, 2.7f, "Plank", true, true).GetComponent<Renderer>().enabled = false;
            Prop("RoofTank", w, 0, false);
            Vector3 s1 = w + new Vector3(4.2f, 1.5f, -1.4f), s2 = w + new Vector3(3.6f, 3.1f, 1.6f);
            Box("StepA", new Vector3(s1.x - 0.8f, 7.5f, s1.z - 0.8f), new Vector3(s1.x + 0.8f, s1.y, s1.z + 0.8f), "Brick");
            Box("StepB", new Vector3(s2.x - 0.8f, 7.5f, s2.z - 0.8f), new Vector3(s2.x + 0.8f, s2.y, s2.z + 0.8f), "Brick");
            Vector3 top = w + Vector3.up * 4.72f;

            Vector3 d = new Vector3(-2, 5.52f, 18), e = new Vector3(-14, 7.52f, 18), c = new Vector3(16, 4.02f, 16), b = new Vector3(17, 1.52f, -2);
            ClimbPaths.Add(new[] { new Vector3(5, 0, -3), b, new Vector3(19, 1.52f, 2), new Vector3(19, 4.02f, 10), c, new Vector3(5, 5.52f, 16), d, e, s1, s2, top + new Vector3(1f, 0, 0.6f) });
            ClimbPaths.Add(new[] { new Vector3(-4, 0, -4), new Vector3(-14, 3.02f, -4), new Vector3(-21, 3.02f, -4), new Vector3(-22, 7.52f, 10), new Vector3(-14.5f, 7.52f, 13f), s1, s2, top + new Vector3(-0.8f, 0, -0.8f) });

            // The rest of the city
            var rng = new System.Random(4);
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f, r = 82f + rng.Next(22), sx = 9 + rng.Next(9), sz = 9 + rng.Next(9), y = rng.Next(-4, 20);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                NoNav(Box("Tower", new Vector3(p.x - sx / 2, Street, p.z - sz / 2), new Vector3(p.x + sx / 2, y, p.z + sz / 2), i % 2 == 0 ? "NightWall" : "NightWallB"));
                if (i % 3 == 0) { var tank = new Vector3(p.x, y, p.z); Prop("RoofTank", tank, i * 40f, false); Prop("TankHat", tank + Vector3.up * 4.66f, 0, false); }
                else if (i % 3 == 1) { Deco("Mast", new Vector3(p.x, y + 3f, p.z), new Vector3(0.14f, 6f, 0.14f), "Gunmetal"); Deco("MastLight", new Vector3(p.x, y + 6.1f, p.z), Vector3.one * 0.4f, "NeonRed"); }
                Deco("TowerEdge", new Vector3(p.x, y, p.z), new Vector3(sx + 0.5f, 0.5f, sz + 0.5f), "HullDark");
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
            RunnerSpawns.AddRange(new[] { new Vector3(38, 6f, 14), new Vector3(36, 3f, -18), new Vector3(-46.4f, 5f, -8), new Vector3(-38, 9f, 26), new Vector3(4, 7f, 40), new Vector3(-14, -2f, -44) });
            MonsterSpawns.Add(new Vector3(40, 3f, -14));
            HillSpots.AddRange(new[] { new Vector3(38, 6f, 12), new Vector3(-40, 5f, -6), new Vector3(2, 7f, 42), new Vector3(10, -3f, -46) });
            ItemSpots.AddRange(new[] { new Vector3(45, 6f, 20), new Vector3(43, 3f, -26), new Vector3(-46, 5f, -13), new Vector3(-45, 9f, 34), new Vector3(8, 7f, 47), new Vector3(18, -3f, -52) });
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
                Deco("Window", new Vector3(Mathf.Lerp(x0, x1, t), top - 2.4f, z0 + 0.06f), new Vector3(1.4f, 1.6f, 0.05f), "NightGlow"); Prop("NightWindow", new Vector3(Mathf.Lerp(x0, x1, t), top - 2.4f, z0 + 0.05f), 180f, false);
                Deco("Window", new Vector3(x1 - 0.06f, top - 2.4f, Mathf.Lerp(z0, z1, t)), new Vector3(0.05f, 1.6f, 1.4f), "NightGlow"); Prop("NightWindow", new Vector3(x1 - 0.05f, top - 2.4f, Mathf.Lerp(z0, z1, t)), 90f, false);
                Deco("Window", new Vector3(x0 + 0.06f, top - 2.4f, Mathf.Lerp(z0, z1, t)), new Vector3(0.05f, 1.6f, 1.4f), "NightGlow"); Prop("NightWindow", new Vector3(x0 + 0.05f, top - 2.4f, Mathf.Lerp(z0, z1, t)), 270f, false);
            }
        }

        /// <summary>The second ring of roofs: a garden, a pool, a helipad, a building that isn't finished and the crane that was building it.</summary>
        void MoreRoofs()
        {
            System.Func<float, float, float, Vector3> v = (x, y, z) => new Vector3(x, y, z);
            Roof(32, 4, 48, 22, 6f, 7);       // H: garden
            Roof(30, -28, 46, -10, 3f, 8);    // I: helipad
            Roof(-48, -16, -32, 0, 5f, 9);    // J: pool
            Roof(-48, 14, -32, 36, 9f, 10);   // K: laundry
            Roof(-6, 32, 12, 50, 7f, 11);     // L: glass house
            Roof(-22, -52, -4, -34, -2f, 12); // M
            Plank(v(27.7f, 4f, 14f), v(32.3f, 6f, 14f));
            Plank(v(25.7f, 1.5f, -3.4f), v(30.3f, 3f, -11.4f));
            Plank(v(39f, 3f, -10.3f), v(39f, 6f, 4.3f));
            Plank(v(-26.7f, 3f, -7f), v(-32.3f, 5f, -7f));
            Plank(v(-27.7f, 7.5f, 19f), v(-32.3f, 9f, 19f));
            Plank(v(-40f, 5f, -0.3f), v(-40f, 9f, 14.3f));
            Plank(v(2f, 5.5f, 25.7f), v(2f, 7f, 32.3f));
            Plank(v(-5.7f, -1f, -24f), v(-10f, -2f, -34.3f));
            // H: trees in boxes, benches
            Deco("Lawn", v(40f, 6.02f, 13f), v(12f, 0.04f, 14f), "Grass");
            foreach (var p in new[] { v(36f, 6f, 8f), v(44.6f, 6f, 9f), v(36.4f, 6f, 18.6f) }) { Box("TreeBox", p - v(1f, 0, 1f), p + v(1f, 0.7f, 1f), "Wood"); Prop("Tree", p + Vector3.up * 0.7f, p.x * 40f, false).transform.localScale = Vector3.one * 0.6f; }
            Prop("Bench", v(40f, 6f, 20.4f), 180); Prop("Bench", v(46.4f, 6f, 15f), -90);
            // I: helipad
            Round("Pad", v(38f, 3.05f, -19f), 6.4f, 0.1f, "Tarmac", true, true);
            for (int i = 0; i < 20; i++) Deco("PadRing", v(38f, 3.11f, -19f) + Quaternion.Euler(0, i * 18f, 0) * v(0, 0, 5.8f), v(1.86f, 0.02f, 0.25f), "LineYellow", i * 18f);
            foreach (int s in new[] { -1, 1 }) Deco("PadH", v(38f + s * 1.4f, 3.11f, -19f), v(0.5f, 0.02f, 4f), "LineWhite");
            Deco("PadH", v(38f, 3.11f, -19f), v(2.8f, 0.02f, 0.5f), "LineWhite");
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Deco("PadLight", v(38f + a * 7f, 3.12f, -19f + b * 7f), v(0.3f, 0.2f, 0.3f), "NeonGreen");
            // J: pool
            foreach (var e in new[] { new Vector4(-45f, -34f, -13.4f, -12.8f), new Vector4(-45f, -34f, -4.2f, -3.6f) }) Box("PoolEdge", v(e.x, 5f, e.z), v(e.y, 5.7f, e.w), "PaintWhite");
            foreach (var e in new[] { new Vector4(-45f, -44.4f, -13f, -4f), new Vector4(-34.6f, -34f, -13f, -4f) }) Box("PoolEdge", v(e.x, 5f, e.z), v(e.y, 5.7f, e.w), "PaintWhite");
            Ramp(v(-32.2f, 5f, -8.5f), v(-34.1f, 5.7f, -8.5f), 2.4f, "PaintWhite", 0.12f); // steps in and out
            Ramp(v(-36.8f, 5f, -8.5f), v(-34.5f, 5.7f, -8.5f), 2.4f, "PaintWhite", 0.12f);
            Deco("PoolWater", v(-39.5f, 5.5f, -8.5f), v(10f, 0.03f, 8.8f), "Water");
            for (int i = 0; i < 3; i++) { var bed = BoxAt("Lounger", v(-44f + i * 3.4f, 5.35f, -1.8f), v(0.8f, 0.1f, 1.9f), 0, "Sail"); NoNav(bed); }
            // K: washing lines
            foreach (float x in new[] { -46f, -34f }) foreach (float z in new[] { 18f, 24f, 30f }) Box("LinePole", v(x - 0.08f, 9f, z - 0.08f), v(x + 0.08f, 11.4f, z + 0.08f), "Metal", false);
            string[] cloth = { "PaintWhite", "Red", "Blue", "Sail", "Yellow", "Purple" };
            foreach (float z in new[] { 18f, 24f, 30f })
            {
                Box("Line", v(-46f, 11.3f, z - 0.02f), v(-34f, 11.34f, z + 0.02f), "Rope", false);
                for (int i = 0; i < 6; i++) if ((i + (int)z) % 5 != 1) Deco("Washing", v(-45f + i * 1.95f, 10.5f - (i % 2) * 0.1f, z), v(1.3f, 1.5f - (i % 3) * 0.3f, 0.03f), cloth[(i + (int)z) % 6]);
            }
            // L: glass house
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Box("GlassFrame", v(-2f + i * 3.3f - 0.06f, 7f, 41f + s * 4f - 0.06f), v(-2f + i * 3.3f + 0.06f, 9.6f, 41f + s * 4f + 0.06f), "PaintWhite", false);
            foreach (int s in new[] { -1, 1 }) Box("GlassWall", v(-2f, 7f, 41f + s * 4f - 0.03f), v(7.9f, 9.6f, 41f + s * 4f + 0.03f), "Glass", false);
            Box("GlassRoof", v(-2.2f, 9.6f, 36.8f), v(8.1f, 9.7f, 45.2f), "Glass");
            for (int i = 0; i < 6; i++) Prop("Fern", v(-0.6f + i * 1.6f, 7.1f, 38.4f + (i % 2) * 5f), i * 60, false).transform.localScale = Vector3.one * 1.4f;
            // The unfinished one: floors, poles, no walls. And the crane.
            float[] floors = { -3f, 1f, 5f, 9f };
            NoNav(Box("Building", v(4.1f, Street, -57.9f), v(21.9f, -3.3f, -38.1f), "Concrete"));
            for (int f = 0; f < 4; f++)
            {
                float y = floors[f];
                Box("RawFloor", v(4f, y - 0.3f, -58f), v(22f, y, f == 0 ? -38f : -45f), "Concrete");
                if (f > 0 && f < 3) Box("RawFloor", v(4f, y - 0.3f, -45f), v(12f, y, -38f), "Concrete");
                if (f < 3) foreach (float x in new[] { 4.6f, 13f, 21.4f }) foreach (float z in new[] { -57.4f, -48f, -38.6f }) Box("RawPillar", v(x - 0.3f, y, z - 0.3f), v(x + 0.3f, y + (f == 2 && z > -40f ? 1.6f : 3.7f), z + 0.3f), "Concrete", false);
            }
            Ramp(v(19.4f, -3f, -38.8f), v(19.4f, 1f, -45.2f), 3f, "Plank");
            Ramp(v(14.4f, 1f, -53f), v(14.4f, 5f, -45.6f), 2f, "Plank");
            Ramp(v(20f, 5f, -46f), v(20f, 9f, -55f), 2.4f, "Plank");
            Plank(v(3f, -1f, -27.7f), v(5.6f, -3f, -38.3f));
            Plank(v(-4.3f, -2f, -44f), v(4.3f, -3f, -44f));
            Plank(v(21.7f, 1f, -48f), v(31f, 3f, -27.7f));
            for (float y = -3f; y < 21f; y += 2.4f) for (int i = 0; i < 4; i++) { var b = BoxAt("CraneBrace", v(6.4f, y + 1.2f, -56f) + Quaternion.Euler(0, i * 90f, 0) * v(0, 0, 0.8f), v(2.2f, 0.1f, 0.1f), i * 90f, "Yellow", false); b.transform.localRotation = Quaternion.Euler(0, i * 90f, 0) * Quaternion.Euler(0, 0, (i + (int)y) % 2 == 0 ? 50f : -50f); }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Box("CraneLeg", v(6.4f + a * 0.8f - 0.1f, -3f, -56f + b * 0.8f - 0.1f), v(6.4f + a * 0.8f + 0.1f, 21f, -56f + b * 0.8f + 0.1f), "Yellow", false);
            Box("CraneArm", v(5.7f, 20.6f, -66f), v(7.1f, 21.2f, -22f), "Yellow");
            Box("CraneWeight", v(5f, 18.8f, -66.4f), v(7.8f, 21.4f, -63.6f), "Concrete");
            Deco("CraneCable", v(6.4f, 13f, -30f), v(0.06f, 15.4f, 0.06f), "Black");
            Box("CraneLoad", v(4.8f, 4.6f, -31.6f), v(8f, 5.3f, -28.4f), "Rail");
            Deco("CraneLight", v(6.4f, 21.6f, -22.4f), Vector3.one * 0.5f, "ButtonRed");
            Unit(v(-19f, -2f, -49f)); Shed(v(-8f, -2f, -48f), 0); Unit(v(44f, 3f, -12.4f)); Shed(v(-36f, 9f, 34f), 1);
            Lamp(v(38f, 6.6f, -19f), new Color(0.6f, 1f, 0.7f), 15f, 1.4f);
            Lamp(v(40f, 9.4f, 13f), new Color(1f, 0.85f, 0.55f), 14f, 1.4f);
            Lamp(v(3f, 9f, 41f), new Color(0.7f, 1f, 0.75f), 12f, 1.5f);
            Lamp(v(13f, 3.6f, -48f), new Color(1f, 0.7f, 0.4f), 15f, 1.5f);
            Lamp(v(-40f, 8f, -8f), new Color(0.5f, 0.8f, 1f), 14f, 1.4f);
        }

        void Plank(Vector3 a, Vector3 b) => Ramp(a, b, 2f, "Plank", 0.12f);
        void Unit(Vector3 p)
        {
            NoNav(Prop("RoofUnit", p, Mathf.Abs(p.x * 90f) % 360f - Mathf.Abs(p.x * 90f) % 90f));
        }
        void Shed(Vector3 p, int n)
        {
            NoNav(Prop("RoofDoor", p, 180f));
            Lamp(p + new Vector3(0, 2.1f, -2.1f), new Color(1f, 0.78f, 0.45f), 6f, 1.5f);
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
            Fence(-68, 68, -68, 68, -1, 60);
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
            foreach (var far in new[] { new Vector4(-13f, 41f, 2.1f, 30f), new Vector4(9f, 46f, 2.7f, 0f), new Vector4(27f, 39f, 1.7f, 70f), new Vector4(-46f, 12f, 2.2f, 10f), new Vector4(47f, -14f, 2f, 50f) }) // the rest of the castle
                Prop("CastleTower", new Vector3(far.x, -0.3f, far.y), far.w, false).transform.localScale = Vector3.one * far.z;
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0, i * 90f, 0);
                BoxAt("CastleWall", q * new Vector3(0, 2.2f, 22f), new Vector3(44f, 5f, 1.2f), i * 90f, "Concrete", false).GetComponent<Renderer>().enabled = false;
                for (int k = 0; k < 4; k++) Prop("CastleWall", q * new Vector3(-16.5f + k * 11f, -0.05f, 22f), 180 + i * 90f, false);
                Round("Turret", q * new Vector3(22, 3.8f, 22), 2.4f, 8f, "Rock").GetComponent<Renderer>().enabled = false;
                Prop("CastleTower", q * new Vector3(22, -0.05f, 22), i * 90f, false);
                if (i % 2 == 0) NoNav(Prop("CastleGate", q * new Vector3(0, -0.05f, 21f), 180 + i * 90f));
                foreach (int k in i % 2 == 0 ? new[] { -14, -8, 8, 14 } : new[] { -14, -5, 5, 14 }) Prop("CastleBanner", q * new Vector3(k, 3.62f, 21.4f), 180 + i * 90f, false, null, "Paint", i % 2 == 0 ? new Color(0.45f, 0.05f, 0.07f) : new Color(0.08f, 0.14f, 0.42f));
                NoNav(Prop("Brazier", q * new Vector3(14.6f, -0.05f, 14.6f), 45 + i * 90f));
                Lamp(q * new Vector3(14.6f, 2.2f, 14.6f), new Color(1f, 0.62f, 0.3f), 11f, 1.6f);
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

    /// <summary>The Banana Saloon: ten stools round a card table (the gun on it is in RouletteTable), two floors, and the street outside.</summary>
    public class SaloonMap : GameMap
    {
        static readonly Color[] Drinks = { new Color(0.12f, 0.4f, 0.16f), new Color(0.8f, 0.36f, 0.08f), new Color(0.85f, 0.7f, 0.15f), new Color(0.12f, 0.25f, 0.6f), new Color(0.6f, 0.08f, 0.08f) };

        protected override void BuildGeometry()
        {
            Id = "saloon";
            Sky = new Color(0.9f, 0.62f, 0.4f);
            Horizon = new Color(1f, 0.82f, 0.6f);
            Ambient = new Color(0.78f, 0.68f, 0.6f);
            SunIntensity = 0.35f;
            SunColor = new Color(1f, 0.8f, 0.55f);

            // Two floors high, with a balcony all round, and a whole street outside.
            const float X = 15f, Z = 12f, H = 8.6f, Up = 4.4f;
            Box("Outside", V(-80, -0.5f, -90), V(80, -0.05f, 60), "Sand");
            Fence(-46, 46, -64, 22, -1, 60);
            Box("Floor", V(-X, -0.2f, -Z), V(X, 0, Z), "Plank");
            WallX("North", Z, -X, X, H, "Plank");
            WallX("South", -Z, -X, X, H, "Plank", new Vector3(0, 2.2f, 2.8f), new Vector3(-9f, 2.4f, 2.6f), new Vector3(9f, 2.4f, 2.6f));
            WallZ("West", -X, -Z, Z, H, "Plank", new Vector3(-6, 2, 2.4f), new Vector3(1, 2, 2.4f));
            WallZ("East", X, -Z, Z, H, "Plank", new Vector3(-7, 2, 2.6f));
            foreach (float z in new[] { -6f, 1f }) { Box("Sill", V(-X - 0.2f, 0, z - 1f), V(-X + 0.2f, 1f, z + 1f), "Wood"); Box("Pane", V(-X - 0.03f, 1f, z - 1f), V(-X + 0.03f, 2.4f, z + 1f), "Glass", false); }
            foreach (float x in new[] { -9f, 9f }) { Box("Sill", V(x - 1.2f, 0, -Z - 0.2f), V(x + 1.2f, 1f, -Z + 0.2f), "Wood"); Box("Pane", V(x - 1.2f, 1f, -Z - 0.03f), V(x + 1.2f, 2.6f, -Z + 0.03f), "Glass", false); }
            NoNav(Box("Ceiling", V(-X, H, -Z), V(X, H + 0.2f, Z), "Wood"));
            for (int i = -3; i <= 3; i++) Deco("Beam", V(i * 4.4f, H - 0.15f, 0), V(0.3f, 0.3f, Z * 2), "Wood");
            Prop("SaloonDoors", V(0, 0, -Z), 180, false);
            // Panelling along the walls, lamps, a rug under the table.
            for (int i = 0; i < 10; i++) if (i < 3 || i > 6) Panelling(V(-13.5f + i * 3f, 0, Z - 0.15f), 180f);
            for (int i = 0; i < 8; i++) foreach (int s in new[] { -1, 1 }) Panelling(V(s * (X - 0.15f), 0, -10.5f + i * 3f), s * -90f);
            foreach (float x in new[] { -13.4f, -6f, -2.8f, 2.8f, 6f, 13.4f }) Panelling(V(x, 0, -Z + 0.15f), 0f);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -2.6f, 6.8f }) { Prop("WallLamp", V(s * (X - 0.15f), 2.5f, z), s * -90f, false); Lamp(V(s * (X - 0.7f), 2.7f, z), new Color(1f, 0.7f, 0.4f), 7f, 1.3f); }
                Prop("WallLamp", V(s * 2.2f, 2.6f, -Z + 0.15f), 0f, false);
                Prop("WallLamp", V(s * 7.1f, Up + 1.9f, Z - 0.15f), 180f, false);
                Lamp(V(s * 7.1f, Up + 2f, Z - 0.8f), new Color(1f, 0.7f, 0.4f), 7f, 1.2f);
            }
            // Wallpaper that was dear once
            Deco("Paper", V(0, (0.98f + Up - 0.2f) / 2f, Z - 0.156f), V(X * 2 - 0.3f, Up - 0.2f - 0.98f, 0.012f), "Wallpaper");
            foreach (int s in new[] { -1, 1 })
            {
                Deco("Paper", V(0, (Up + H) / 2f, s * (Z - 0.156f)), V(X * 2 - 0.3f, H - Up, 0.012f), "Wallpaper");
                Deco("Paper", V(s * (X - 0.156f), (Up + H) / 2f, 0), V(0.012f, H - Up, Z * 2 - 0.3f), "Wallpaper");
                foreach (var r in s > 0 ? new[] { V(-5.6f, 11.8f, 0) } : new[] { V(-4.7f, -0.3f, 0), V(2.3f, 11.8f, 0) }) Deco("Paper", V(s * (X - 0.156f), (0.98f + Up - 0.2f) / 2f, (r.x + r.y) / 2f), V(0.012f, Up - 0.2f - 0.98f, r.y - r.x), "Wallpaper");
            }
            Round("Rug", V(0, 0.008f, 0), 3.5f, 0.012f, "Gold", false); Round("Rug", V(0, 0.012f, 0), 3.36f, 0.014f, "Banner", false);
            // Balcony: rooms to hide in, a rail to fall over.
            Box("Balcony", V(-X, Up - 0.2f, 8f), V(X, Up, Z), "Plank");
            Box("Balcony", V(-X, Up - 0.2f, -Z), V(-10.6f, Up, 8f), "Plank");
            // The stairs come up through a hole in this side.
            Box("Balcony", V(10.6f, Up - 0.2f, -Z), V(X, Up, -5.7f), "Plank");
            Box("Balcony", V(10.6f, Up - 0.2f, -5.7f), V(12.3f, Up, 3.4f), "Plank");
            Box("Balcony", V(10.6f, Up - 0.2f, 3.4f), V(X, Up, 8f), "Plank");
            Box("Balcony", V(-10.6f, Up - 0.2f, -Z), V(10.6f, Up, -9f), "Plank");
            Banister(V(-10.6f, Up, 8f), V(10.6f, Up, 8f)); Banister(V(-10.6f, Up, -9f), V(10.6f, Up, -9f)); Banister(V(-10.6f, Up, -9f), V(-10.6f, Up, 8f)); Banister(V(10.6f, Up, -9f), V(10.6f, Up, 8f)); Banister(V(12.3f, Up, -5.7f), V(12.3f, Up, 3.4f)); Banister(V(12.3f, Up, -5.7f), V(X - 0.1f, Up, -5.7f));
            foreach (float x in new[] { -10.5f, 0f, 10.5f }) foreach (float z in new[] { -8.9f, 7.9f }) if (x != 0f)
                {
                    Round("Pillar", V(x, H * 0.5f, z), 0.16f, H, "Wood").GetComponent<Renderer>().enabled = false;
                    Prop("SaloonPost", V(x, 0, z), 0, false);
                    Prop("SaloonPost", V(x, Up, z), 0, false);
                }
            Ramp(V(13.6f, 0, -5.4f), V(13.6f, Up, 3.5f), 2.4f, "Plank");
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++)
            {
                // Bedrooms at the back
                float x = s * (3.6f + i * 7f);
                Deco("RoomDoor", V(x, Up + 1.1f, Z - 0.18f), V(1.2f, 2.2f, 0.06f), "Door");
                Small(Deco("Knob", V(x + 0.42f, Up + 1.05f, Z - 0.24f), Vector3.one * 0.08f, "Gold"));
                Sign((i * 2 + (s > 0 ? 2 : 1)).ToString(), V(x, Up + 1.8f, Z - 0.22f), 180f, 0.3f, new Color(1f, 0.85f, 0.4f));
            }
            Street();

            // Bar
            Box("Bar", new Vector3(-6f, 0, 8.6f), new Vector3(6f, 1.1f, 9.45f), "Wood").GetComponent<Renderer>().enabled = false;
            Prop("BarFront", new Vector3(0, 0, 9f), 180, false);
            var back = Prop("BackBar", new Vector3(0, 0, Z - 0.15f), 180, true);
            back.transform.localScale = new Vector3(1f, 0.9f, 1f);
            NoNav(back);
            for (int r = 0; r < 3; r++)
            {
                for (int i = 0; i < 14; i++) Prop("Bottle", new Vector3(-4f + i * 0.61f, 1.178f + r * 0.675f, 11.65f), i * 50f, false, null, "Green", Drinks[(i * 3 + r) % Drinks.Length]).transform.localScale = Vector3.one * (1f + i % 3 * 0.12f);
            }
            Deco("Mirror", new Vector3(0, 5.2f, 7.86f), new Vector3(6.4f, 1.1f, 0.05f), "Gold");
            Sign("THE BANANA SALOON", new Vector3(0, 5.2f, 7.81f), 180f, 0.6f, new Color(0.35f, 0.12f, 0.05f));
            for (int i = 0; i < 5; i++) NoNav(Prop("BarStool", new Vector3(-4 + i * 2f, 0, 7.7f), i * 40f));
            // Piano, tables, barrels
            Prop("Piano", V(-13.9f, 0, 4.6f), 90);
            foreach (var p in new[] { V(-7.6f, 0, -6.4f), V(7.6f, 0, -6.4f), V(-7.8f, 0, 3.4f), V(8f, 0, 3.6f), V(-12.6f, 0, -9.6f) })
            {
                Prop("Table", p, p.x * 9f);
                for (int i = 0; i < 3; i++) { var st = Prop("Stool", p + Quaternion.Euler(0, i * 120f + p.z * 20f, 0) * V(0, 0, 1.7f), i * 50f); st.transform.localScale = V(0.8f, 1.5f, 0.8f); NoNav(st); }
                Small(Deco("Cards", p + V(0.2f, 0.93f, 0.1f), V(0.1f, 0.01f, 0.14f), "White", 30f)); Small(Deco("Cards", p + V(-0.25f, 0.93f, 0.2f), V(0.1f, 0.01f, 0.14f), "Red", 75f));
            }
            Prop("Barrel", V(-14.2f, 0, 10.8f), 0, true, null, "Red", new Color(0.3f, 0.17f, 0.08f)); Prop("Barrel", V(-13.3f, 0, 11.2f), 0, true, null, "Red", new Color(0.3f, 0.17f, 0.08f)); Prop("Barrel", V(-13.8f, 0.88f, 11f), 0, true, null, "Red", new Color(0.3f, 0.17f, 0.08f));
            Prop("Crate", V(14f, 0, 10.8f), 30); Prop("Crate", V(13.2f, 0, 11.2f), 8); Prop("Crate", V(13.8f, 0.5f, 11f), 50);
            Deco("Poster", new Vector3(14.82f, 2.6f, -3.4f), new Vector3(0.04f, 1.4f, 1f), "Belly");
            Sign("WANTED\n\nTHE HOLLOW\n\n500\nBANANAS", new Vector3(14.78f, 2.6f, -3.4f), 270f, 0.13f, new Color(0.25f, 0.12f, 0.06f));

            // The table
            var t = Prop("Table", Vector3.zero, 0, false);
            t.transform.localScale = new Vector3(1.75f, 0.72f, 1.75f);
            Round("TableSolid", new Vector3(0, 0.27f, 0), 1.6f, 0.54f, "Wood").GetComponent<Renderer>().enabled = false;
            Round("Felt", new Vector3(0, 0.557f, 0), 1.5f, 0.02f, "Felt", false);
            for (int i = 0; i < NetSession.MaxPlayers; i++)
            {
                // As close to the table as a belly allows: the gun on it has to be in reach.
                var q = Quaternion.Euler(0, (i + 0.5f) * 360f / NetSession.MaxPlayers, 0);
                Vector3 p = q * new Vector3(0, 0, -1.98f);
                Round("Stool", p + Vector3.up * 0.16f, 0.36f, 0.32f, "Leather", true, true).GetComponent<Renderer>().enabled = false;
                Prop("Stool", p, i * 36f, false);
                Seats.Add(new Pose(p + Vector3.up * 0.33f, q));
            }
            // Wagon-wheel lamp
            Prop("WheelLamp", new Vector3(0, H, 0), 0, false);
            Lamp(new Vector3(0, 3.8f, 0), new Color(1f, 0.84f, 0.6f), 18f, 3.4f);
            Lamp(new Vector3(0, 3.2f, 10f), new Color(1f, 0.75f, 0.5f), 10f, 2.2f);
            foreach (int s in new[] { -1, 1 }) Lamp(V(s * 12.4f, Up + 2.6f, -2f), new Color(1f, 0.75f, 0.5f), 11f, 1.3f);

            Spawn = new Pose(new Vector3(0, 0, -7.6f), Quaternion.identity);
            foreach (var s in Seats) RunnerSpawns.Add(s.position);
            RunnerSpawns.AddRange(new[] { V(0, 0, -20f), V(-6f, 0, -30f), V(6f, 0, -36f), V(-20f, 0, -26f), V(20f, 0, -26f), V(0, 0, -48f), V(-13f, 4.4f, 5f), V(12f, 4.4f, -7f), V(-34f, 0, -10f), V(-20f, 0, -39f) });
            MonsterSpawns.AddRange(new[] { V(0, 0.52f, -55f), V(30f, 0, -40f) });
            HillSpots.AddRange(new[] { V(4f, 0, -6f), V(0, 0, -30f), V(0, 0.5f, -55f), V(-13f, 4.4f, 0), V(-20f, 0, -38f) });
            ItemSpots.AddRange(new[] { V(-13f, 4.5f, -10.6f), V(8f, 4.5f, 10f), V(-24f, 0.1f, -28f), V(22f, 0.1f, -22f), V(-22f, 0.1f, -42f), V(24f, 0.1f, -40f), V(-24f, 0.1f, -53f), V(18f, 0.1f, -54f), V(6f, 0.6f, -54.6f), V(34f, 0.1f, 6f) });
            MonsterSpawns.Add(new Vector3(5, 0, 0));
        }

        static readonly Color[] Coats = { new Color(0.16f, 0.24f, 0.3f), new Color(0.34f, 0.12f, 0.08f), new Color(0.12f, 0.28f, 0.2f), new Color(0.12f, 0.1f, 0.12f), new Color(0.42f, 0.28f, 0.08f), new Color(0.3f, 0.1f, 0.14f) };
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Banister(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            BoxAt("Banister", (a + b) * 0.5f + Vector3.up * 0.9f, V(0.12f, 0.1f, d.magnitude), yaw, "Leather", false);
            int n = Mathf.RoundToInt(d.magnitude / 0.5f);
            for (int i = 0; i <= n; i++) Prop("Baluster", a + d * (i / (float)n), yaw, false);
        }

        void Panelling(Vector3 at, float yaw) { Prop("Wainscot", at, yaw, false).transform.localScale = V(1f, 0.86f, 1f); }

        /// <summary>A window with shutters. <paramref name="at"/>: on the wall's face, the hole starts a metre up. Blind ones have a dark pane.</summary>
        void WestWindow(Vector3 at, float yaw, Color shutters, float wide = 1f, bool blind = false)
        {
            Prop("WestWindow", at, yaw, false, null, "Paint", shutters).transform.localScale = V(wide, 1f, 1f);
            if (blind) Deco("Pane", at + V(0, 1.7f, 0) + Quaternion.Euler(0, yaw, 0) * V(0, 0, 0.012f), V(1.96f * wide, 1.42f, 0.012f), "NightGlow", yaw);
        }

        /// <summary>One street, two rows of houses that are mostly front, a water tower and a train that never came.</summary>
        void Street()
        {
            Box("Porch", V(-15f, -0.1f, -15f), V(15f, 0f, -12f), "Plank");
            Box("PorchRoof", V(-15.2f, 3.5f, -15.3f), V(15.2f, 3.7f, -12f), "Wood");
            for (int i = 0; i < 6; i++) Box("PorchPost", V(-14.8f + i * 5.92f - 0.1f, 0, -15.1f), V(-14.8f + i * 5.92f + 0.1f, 3.5f, -14.9f), "Wood", false);
            Box("Front", V(-9f, 8.6f, -12.2f), V(9f, 11f, -11.9f), "Plank", false);
            Sign("SALOON", V(0, 9.8f, -12.26f), 180f, 1.9f, new Color(0.45f, 0.12f, 0.06f));
            Sign("SALOON", V(0, 5.4f, -12.26f), 180f, 1.1f, new Color(1f, 0.85f, 0.4f));
            var green = new Color(0.1f, 0.25f, 0.17f);
            foreach (int s in new[] { -1, 1 }) { WestWindow(V(s * 9f, 0.04f, -12.16f), 180f, green, 1.2f); WestWindow(V(s * 6.4f, 3.9f, -12.16f), 180f, green, 1f, true); WestWindow(V(s * 11.8f, 3.9f, -12.16f), 180f, green, 1f, true); }
            Prop("WestTop", V(0, 8.6f, -12.22f), 180f, false, null, "Paint", green).transform.localScale = V(1.93f, 1f, 1f);
            Prop("Wagon", V(8.6f, -0.05f, -47.5f), 24f); Prop("Wagon", V(-9.4f, -0.05f, -21f), 168f);
            string[] names = { "BANK", "JAIL", "HATS", "UNDERTAKER", "STORE", "DENTIST" }, mats = { "HouseA", "Plank", "HouseC", "ShipHull", "HouseB", "Plank" };
            for (int i = 0; i < 6; i++)
            {
                float x = i % 2 == 0 ? -1f : 1f, z = -20f - (i / 2) * 13f, x0 = x * 14f, x1 = x * 27f, lo = Mathf.Min(x0, x1), hi = Mathf.Max(x0, x1), h = 4f + i % 3 * 0.6f;
                WallZ("HouseFront", x0, z - 10f, z, h, mats[i], new Vector3(z - 3f, 1.8f, 2.5f), new Vector3(z - 7f, 2f, 2.3f));
                Box("HouseSill", V(x0 - 0.2f, 0, z - 8f), V(x0 + 0.2f, 1f, z - 6f), "Wood");
                WallZ("HouseBack", x1, z - 10f, z, h, mats[i]);
                WallX("HouseSide", z, lo, hi, h, mats[i]);
                WallX("HouseSide", z - 10f, lo, hi, h, mats[i], new Vector3((lo + hi) * 0.5f, 1.8f, 2.5f));
                Box("HouseRoof", V(lo - 0.3f, h, z - 10.3f), V(hi + 0.3f, h + 0.2f, z + 0.3f), "Wood");
                Box("HouseFloor", V(lo, -0.06f, z - 10f), V(hi, 0.02f, z), "Plank");
                Box("FalseFront", V(x0 - 0.12f, h, z - 9.6f), V(x0 + 0.12f, h + 2f, z - 0.4f), mats[i], false);
                Sign(names[i], V(x0 - x * 0.16f, h + 1f, z - 5f), x > 0 ? 270f : 90f, 1f, new Color(0.3f, 0.1f, 0.05f));
                Color coat = Coats[i % Coats.Length];
                float turn = x > 0 ? 270f : 90f, face = x0 - x * 0.16f;
                Prop("WestTop", V(face, h, z - 5f), turn, false, null, "Paint", coat).transform.localScale = V(0.99f, 0.86f, 1f);
                WestWindow(V(face, 0, z - 7f), turn, coat);
                foreach (int k in new[] { -1, 1 }) Deco("DoorFrame", V(face, 1.28f, z - 3f + k * 0.98f), V(0.1f, 2.56f, 0.16f), "White");
                Deco("DoorFrame", V(face, 2.6f, z - 3f), V(0.14f, 0.2f, 2.3f), "White");
                Box("Walk", V(Mathf.Min(x0, x0 - x * 2.2f), -0.06f, z - 10f), V(Mathf.Max(x0, x0 - x * 2.2f), 0.03f, z), "Plank");
                Box("Awning", V(Mathf.Min(x0, x0 - x * 2.3f), h - 0.9f, z - 10f), V(Mathf.Max(x0, x0 - x * 2.3f), h - 0.75f, z), "Wood");
                foreach (float k in new[] { -9.6f, -0.4f }) Box("AwningPost", V(x0 - x * 2.1f - 0.08f, 0, z + k - 0.08f), V(x0 - x * 2.1f + 0.08f, h - 0.9f, z + k + 0.08f), "Wood", false);
                float mx = (lo + hi) * 0.5f, back = x1 - x * 1.4f;
                switch (i)
                {
                    case 0: Box("Safe", V(back - 0.8f, 0, z - 6f), V(back + 0.8f, 1.8f, z - 4.4f), "Gunmetal"); for (int k = 0; k < 7; k++) Small(Deco("GoldBar", V(mx + (k % 3) * 0.34f, 0.08f + k / 3 * 0.13f, z - 8.6f), V(0.3f, 0.12f, 0.14f), "Gold")); break;
                    case 1: for (int k = 0; k < 13; k++) Box("Bar", V(mx + 1f - 0.03f, 0, z - 9.8f + k * 0.45f), V(mx + 1f + 0.03f, h, z - 9.74f + k * 0.45f), "Gunmetal", false); Box("Cot", V(back - 0.6f, 0.4f, z - 9f), V(back + 0.6f, 0.55f, z - 6.8f), "Sail"); break;
                    case 2: for (int k = 0; k < 3; k++) Prop("Bookcase", V(mx - 3f + k * 2.4f, 0, z - 0.4f), 180); break;
                    case 3: for (int k = 0; k < 3; k++) { Box("Coffin", V(mx - 3f + k * 2.2f, 0, z - 4.6f), V(mx - 1.9f + k * 2.2f, 0.5f, z - 2.2f), "Door"); } Prop("Skeleton", V(mx - 0.2f, 0, z - 8f), 90); break;
                    case 4: for (int k = 0; k < 5; k++) Prop(k % 2 == 0 ? "Crate" : "Barrel", V(back, 0, z - 1.4f - k * 1.6f), k * 33, true, null, "Red", new Color(0.3f, 0.17f, 0.08f)); Box("Counter", V(mx - 0.4f, 0, z - 8f), V(mx + 0.4f, 1f, z - 2f), "Desk"); break;
                    default: BoxAt("Chair", V(mx, 0.6f, z - 5f), V(0.8f, 0.2f, 1.6f), 30f, "Leather"); Deco("Puddle", V(mx + 0.4f, 0.03f, z - 4.4f), V(1.2f, 0.012f, 0.9f), "Blood", 20f); break;
                }
            }
            // Water tower
            Vector3 w = V(33f, 0, -8f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Box("TowerLeg", w + V(a * 1.8f - 0.15f, 0, b * 1.8f - 0.15f), w + V(a * 1.8f + 0.15f, 5.4f, b * 1.8f + 0.15f), "Wood", false);
            Round("Tank", w + Vector3.up * 7f, 2.7f, 3.2f, "Plank", true, true);
            foreach (float y in new[] { 5.6f, 6.1f, 7.9f, 8.4f }) Round("TankBand", w + Vector3.up * y, 2.74f, 0.08f, "Gunmetal", false);
            Prop("TankHat", w + Vector3.up * 8.55f, 0, false);
            for (float y = 0.5f; y < 8.4f; y += 0.7f) Box("Rung", w + V(-3.2f, y, -0.5f), w + V(-2.6f, y + 0.12f, 0.5f), "Wood", false);
            // Rails with a mine cart that got away, cactuses, rocks, tumbleweed
            Rails(new[] { V(-46f, -0.05f, -58.5f), V(46f, -0.05f, -58.5f) });
            Box("Station", V(-8f, -0.05f, -56.6f), V(8f, 0.5f, -53.4f), "Plank");
            foreach (int s in new[] { -1, 1 }) Ramp(V(s * 10f, -0.05f, -55f), V(s * 7.9f, 0.5f, -55f), 3.2f, "Plank", 0.15f);
            Sign("BANANA GULCH", V(0, 2.6f, -56.2f), 0f, 0.7f, new Color(0.35f, 0.14f, 0.06f));
            Box("StationSign", V(-3.4f, 2.1f, -56.12f), V(3.4f, 3.1f, -56f), "PaintWhite", false);
            foreach (float x in new[] { -3f, 3f }) Box("StationPost", V(x - 0.08f, 0.5f, -56f), V(x + 0.08f, 3.1f, -55.85f), "Wood", false);
            var rng = new System.Random(17);
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = V((i % 2 == 0 ? -1 : 1) * (31f + rng.Next(12)), -0.05f, -60f + i * 5f);
                if ((p - w).magnitude < 6f) continue;
                if (i % 4 == 3) { Solid("Boulder", p, rng.Next(360), 1.6f + (float)rng.NextDouble() * 1.6f); continue; }
                float tall = 1.8f + (float)rng.NextDouble();
                Solid("Cactus", p, i * 67f, tall / 2.3f);
            }
            for (int i = 0; i < 9; i++) { float a = i * 40f; NoNav(Solid("Boulder", Quaternion.Euler(0, a, 0) * V(0, 0, 66f) + V(0, -2f, -20f), rng.Next(360), 9f + rng.Next(6))); }
            Prop("Barrel", V(-5f, 0, -14f), 0, true, null, "Red", new Color(0.3f, 0.17f, 0.08f)); Prop("Bench", V(5f, 0, -12.6f), 0);
            Prop("Crate", V(-11f, 0, -40f), 24); Prop("Barrel", V(10.4f, 0, -26f), 0, true, null, "Red", new Color(0.3f, 0.17f, 0.08f));
            Lamp(V(0, 3f, -13.6f), new Color(1f, 0.75f, 0.45f), 9f, 1.2f);
        }
    }
}
