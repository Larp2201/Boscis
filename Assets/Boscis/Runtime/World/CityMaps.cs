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

}
