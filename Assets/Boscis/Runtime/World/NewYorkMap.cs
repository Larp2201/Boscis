using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Times Square at night: towers covered in adverts for things that don't exist, red steps to sit on, yellow cabs, a hot-dog cart,
    /// fire escapes up to the roofs and a subway station under your feet.
    /// </summary>
    public class NewYorkMap : CityMap
    {
        public override bool Planes => false;
        public override bool Stands => true;
        const float Road = 17f, Front0 = 23f, End = 65f, Deep = -5f;

        protected override void BuildGeometry()
        {
            Id = "newyork";
            Sky = new Color(0.03f, 0.03f, 0.08f);
            Horizon = new Color(0.2f, 0.12f, 0.26f);
            Ambient = new Color(0.44f, 0.41f, 0.52f);
            SunColor = new Color(0.6f, 0.65f, 1f);
            SunIntensity = 0.3f;
            SunAngles = new Vector3(60f, 30f, 0);
            Clouds = 0.35f; Stars = 0.25f; SunSize = 0.9995f;
            Fog = true; FogColor = new Color(0.12f, 0.09f, 0.18f); FogStart = 40f; FogEnd = 190f;

            Ground();
            Station();
            Blocks();
            Ends();
            Middle1();
            Traffic();
            Street();

            Spawn = new Pose(V(0, 0.2f, 34f), Quaternion.Euler(0, 180f, 0));
            foreach (float z in new[] { -40f, -12f, 12f, 40f }) foreach (int s in new[] { -1, 1 }) RunnerSpawns.Add(V(s * 20f, 0.2f, z));
            MonsterSpawns.Add(V(0, Deep + 0.1f, -36f)); MonsterSpawns.Add(V(-50f, 0.1f, 0)); MonsterSpawns.Add(V(50f, 0.1f, 0));
            HillSpots.Add(V(0, 0.2f, 36f)); HillSpots.Add(V(0, 0.1f, 0)); HillSpots.Add(V(6f, Deep + 0.1f, -40f));
            foreach (var p in new[] { V(-6f, Deep, -58f), V(8f, Deep, -33f), V(0, 3.4f, 48f), V(31f, 0.2f, 37f), V(-31f, 0.2f, 18f), V(-31f, 0.2f, -37f), V(-54f, 0.1f, 3f), V(54f, 0.1f, -3f), V(20f, 0.2f, 60f), V(-3.5f, 0.2f, -45f) }) ItemSpots.Add(p);
            Fence(-61, 61, -66, 66, -8, 90);
            Leave(SpawnItem.Skateboard, V(3f, 0.2f, 32f), 40f);
            Leave(SpawnItem.Escooter, V(-19.5f, 0.2f, 14f), 0f);
            Leave(SpawnItem.Ebike, V(19.5f, 0.2f, -14f), 180f);
        }

        void Ground()
        {
            foreach (int s in new[] { -1, 1 })
            {
                Box("Road", V(s < 0 ? -Road : 5f, -0.4f, -End), V(s < 0 ? -5f : Road, 0f, End), "Tarmac");
                foreach (int k in new[] { -1, 1 })
                {
                    Box("Walk", V(s < 0 ? -Front0 - 2f : Road, -0.4f, k < 0 ? -End : 9f), V(s < 0 ? -Road : Front0 + 2f, 0.15f, k < 0 ? -9f : End), "Sidewalk");
                    Box("Yard", V(s < 0 ? -61f : Front0 + 2f, -0.4f, k < 0 ? -End - 6f : 11f), V(s < 0 ? -Front0 - 2f : 61f, 0.12f, k < 0 ? -11f : End + 6f), "Concrete");
                    Box("SideWalk", V(s < 0 ? -61f : Front0, -0.4f, k < 0 ? -11f : 6f), V(s < 0 ? -Front0 : 61f, 0.15f, k < 0 ? -6f : 11f), "Sidewalk");
                }
                Box("SideRoad", V(s < 0 ? -61f : Road, -0.4f, -9f), V(s < 0 ? -Road : 61f, 0f, 9f), "Tarmac");
                Zebra(V(s * 11f, 0.012f, 10.5f), 2.8f, 11f, true); Zebra(V(s * 11f, 0.012f, -10.5f), 2.8f, 11f, true); Zebra(V(s * 18.5f, 0.012f, 0), 2.4f, 11f, false);
            }
            Box("Road", V(-5f, -0.4f, -14f), V(5f, 0f, 14f), "Tarmac");
            // The islands in the middle; the southern one has the stairs to the subway in it
            Box("Island", V(-5f, -0.4f, 14f), V(5f, 0.15f, End), "Sidewalk");
            Box("Island", V(-5f, -0.4f, -End), V(-1.6f, 0.15f, -14f), "Sidewalk"); Box("Island", V(1.6f, -0.4f, -End), V(5f, 0.15f, -14f), "Sidewalk");
            Box("Island", V(-1.6f, -0.4f, -20f), V(1.6f, 0.15f, -14f), "Sidewalk"); Box("Island", V(-1.6f, -0.4f, -48f), V(1.6f, 0.15f, -30f), "Sidewalk"); Box("Island", V(-1.6f, -0.4f, -End), V(1.6f, 0.15f, -58f), "Sidewalk");
            var m = new Mason(Geo, "Lane lines", V(0, 0.012f, 0), 0f) { Grime = 0f };
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 22; i++) { float z = -62f + i * 5.9f; if (Mathf.Abs(z) > 12f) m.Quad("LineWhite", V(s * 11f - 0.07f, 0, z), V(s * 11f - 0.07f, 0, z + 2.4f), V(s * 11f + 0.07f, 0, z + 2.4f), V(s * 11f + 0.07f, 0, z), false); }
            m.Done();
        }

        void Station()
        {
            var m = new Mason(Geo, "Subway", Vector3.zero, 0f) { Grime = 0f };
            const float X = 15f, Z0 = -63f, Z1 = -30f, T = -0.41f;
            // Platform, the pit with the rails, white tiles all round
            m.Box("HubTile", -7.5f, Deep - 1.6f, Z0, X, Deep, Z1, true, Mason.Side.Bottom);
            m.Box("Concrete", -X, Deep - 1.8f, Z0 - 8f, -7.5f, Deep - 1.25f, Z1 + 8f, true, Mason.Side.Bottom);
            m.Box("LineYellow", -7.5f, Deep, Z0, -7f, Deep + 0.015f, Z1, false);
            m.Box("HubFloor", X, Deep - 1.6f, Z0, X + 0.3f, T, Z1); m.Box("HubFloor", -7.5f, Deep, Z0 - 0.3f, X, T, Z0);
            m.Box("HubFloor", -X - 0.3f, Deep - 1.8f, Z0 - 8f, -X, T, Z1 + 8f);
            m.Box("HubFloor", 1.6f, Deep, Z1, X, T, Z1 + 0.3f); m.Box("HubFloor", -7.5f, Deep, Z1, -1.6f, T, Z1 + 0.3f);
            m.Box("Darkness", -X, Deep - 1.8f, Z0 - 8.2f, -7.5f, T, Z0 - 8f); m.Box("Darkness", -X, Deep - 1.8f, Z1 + 8f, -7.5f, T, Z1 + 8.2f);
            m.Box("Concrete", -7.5f, Deep - 1.8f, Z0 - 8f, -7.2f, T, Z0); m.Box("Concrete", -7.5f, Deep - 1.8f, Z1, -7.2f, T, Z1 + 8f);
            m.Box("Dado", X - 0.02f, Deep + 1.7f, Z0, X, Deep + 2.1f, Z1, false); m.Box("Dado", -X, Deep + 1.7f, Z0, -X + 0.02f, Deep + 2.1f, Z1, false);
            foreach (int s in new[] { -1, 1 }) m.Box("Rail", -11.2f + s * 0.75f - 0.05f, Deep - 1.25f, Z0 - 8f, -11.2f + s * 0.75f + 0.05f, Deep - 1.1f, Z1 + 8f);
            for (int i = 0; i < 5; i++) foreach (float x in new[] { -5.2f, 6f }) { float z = Z0 + 3.5f + i * 6.6f; m.Box("Iron", x - 0.18f, Deep, z - 0.18f, x + 0.18f, T, z + 0.18f); m.Box("Iron", x - 0.32f, Deep, z - 0.32f, x + 0.32f, Deep + 0.2f, z + 0.32f); }
            m.Box("Concrete", -X, T, Z0 - 8f, -7.4f, T + 0.2f, -End, true, Mason.Side.None);
            // Two stairs up to the street, with walls beside them where they go through the ground
            for (int i = 0; i < 20; i++)
            {
                float y0 = Deep - 0.3f, y1 = Deep + 5.15f * (i + 1) / 20f, d = 0.5f;
                m.Box("Concrete", -1.6f, Mathf.Max(y0, y1 - 0.9f), -30f + d * i, 1.6f, y1, -30f + d * (i + 1), true, Mason.Side.None);
                m.Box("Concrete", -1.6f, Mathf.Max(y0, y1 - 0.9f), -48f - d * (i + 1), 1.6f, y1, -48f - d * i, true, Mason.Side.None);
            }
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("HubFloor", s * 1.75f - 0.15f, Deep, -30f, s * 1.75f + 0.15f, -0.4f, -20f, true, Mason.Side.None);
                Railing(m, "Green", V(s * 1.7f, 0.15f, -30.2f), V(s * 1.7f, 0.15f, -20f), 1.05f, 0.5f, 0.06f); Railing(m, "Green", V(s * 1.7f, 0.15f, -58f), V(s * 1.7f, 0.15f, -47.8f), 1.05f, 0.5f, 0.06f);
                foreach (float z in new[] { -20f, -58f }) { m.Round("Green", V(s * 1.7f, 0.15f, z), 0.09f, 0.07f, 1.9f, 8); m.Round("NeonGreen", V(s * 1.7f, 2.05f, z), 0.2f, 0.2f, 0.36f, 10); }
            }
            m.Box("Concrete", -1.6f, Deep, -20.1f, 1.6f, 0.15f, -19.9f);
            Railing(m, "Green", V(-1.7f, 0.15f, -30.2f), V(1.7f, 0.15f, -30.2f), 1.05f, 0.5f, 0.06f); Railing(m, "Green", V(-1.7f, 0.15f, -47.8f), V(1.7f, 0.15f, -47.8f), 1.05f, 0.5f, 0.06f);
            m.Done();
            Sign("SUBWAY", V(0, 1.0f, -30.32f), 180f, 0.6f, new Color(0.75f, 1f, 0.8f)); Sign("SUBWAY", V(0, 1.0f, -47.7f), 0f, 0.6f, new Color(0.75f, 1f, 0.8f));
            Sign("BANANA SQUARE", V(X - 0.05f, Deep + 1.9f, -40f), -90f, 0.5f, Color.white); Sign("BANANA SQUARE", V(X - 0.05f, Deep + 1.9f, -54f), -90f, 0.5f, Color.white);
            // The train, waiting with its doors open
            var t = new Mason(Geo, "Train", V(-11.2f, Deep, -46.5f), 0f) { Grime = 0f };
            const float L = 12f, W = 2.55f, H = 3.4f;
            t.Box("Metal", -W, -0.75f, -L, W, 0f, L, true, Mason.Side.None); t.Box("LabFloor", -W + 0.1f, 0f, -L, W - 0.1f, 0.03f, L, false);
            t.Box("Metal", -W, H, -L, W, H + 0.25f, L, true, Mason.Side.None); t.Box("Light", -0.35f, H - 0.04f, -L + 1f, 0.35f, H - 0.01f, L - 1f, false, Mason.Side.Top);
            foreach (int e in new[] { -1, 1 }) { t.Box("Metal", -W, 0, e < 0 ? -L : L - 0.12f, W, H, e < 0 ? -L + 0.12f : L); }
            foreach (int s in new[] { -1, 1 })
            {
                var parts = s < 0 ? new[] { V(-L, L, 0) } : new[] { V(-L, -8.2f, 0), V(-6.4f, -0.9f, 0), V(0.9f, 6.4f, 0), V(8.2f, L, 0) };
                foreach (var p in parts)
                {
                    float a = s < 0 ? -W : W - 0.12f, b = s < 0 ? -W + 0.12f : W;
                    t.Box("Metal", a, 0, p.x, b, 1.2f, p.y); t.Box("Glass", a, 1.2f, p.x, b, 2.5f, p.y, true, Mason.Side.None); t.Box("Metal", a, 2.5f, p.x, b, H, p.y);
                    t.Box("Blue", s * W - 0.13f, 0.55f, p.x, s * W + 0.01f, 0.8f, p.y, false);
                    if (p.y - p.x > 4f) t.Box("Orange", s < 0 ? -W + 0.12f : W - 0.62f, 0.42f, p.x + 0.4f, s < 0 ? -W + 0.62f : W - 0.12f, 0.5f, p.y - 0.4f, true, Mason.Side.None);
                }
                if (s > 0) foreach (float z in new[] { -7.3f, 0f, 7.3f }) t.Box("Metal", W - 0.12f, 2.35f, z - 0.95f, W, H, z + 0.95f, true, Mason.Side.None);
            }
            for (int i = 0; i < 5; i++) t.Round("Metal", V(0, 0, -8f + i * 4f), 0.035f, 0.035f, H, 6);
            t.Done();
            foreach (float z in new[] { -57f, -46f, -36f }) { LightPanel(V(3f, T - 0.05f, z), V(0.4f, 0.08f, 5f), Color.white); Lamp(V(3f, Deep + 3.7f, z), new Color(0.92f, 1f, 0.94f), 13f, 1.35f); Lamp(V(-11.2f, Deep + 2.6f, z), new Color(1f, 0.95f, 0.85f), 8f, 1.1f); }
            Prop("Bench", V(14f, Deep, -44f), -90f); Prop("Bench", V(14f, Deep, -52f), -90f); Prop("Vending", V(14.2f, Deep, -34f), -90f); Prop("Vending", V(14.2f, Deep, -35.4f), -90f); Prop("Barrel", V(9f, Deep, -61.8f), 0f);
        }

        // -------------------------------------------------------------- the towers

        static readonly string[] Walls = { "NightWall", "Brick", "Concrete", "NightWallB", "BlondSandstone", "Curtain" };

        Mason Tower(Vector3 pos, float yaw, float wide, float deep, float high, string wall, int seed)
        {
            var m = new Mason(Geo, "Tower", pos, yaw);
            float w = wide * 0.5f;
            m.Box(wall, -w, 4.6f, 0, w, high, deep, true, Mason.Side.Bottom);
            if (wall == "Curtain")
            {
                // Glass all over: floors as thin lines
                for (float y = 5.6f; y < high - 1f; y += 3.4f) { m.Flat("PaneBlue", -w + 0.3f, y, w - 0.3f, y + 2.5f, -0.02f); int k = Mathf.RoundToInt(wide / 2.6f); for (int i = 0; i < k; i++) if ((i * 7 + (int)y * 3 + seed) % 5 < 2) { float x = -w + 0.3f + (wide - 0.6f) * i / k; m.Flat("NightGlow", x + 0.12f, y + 0.12f, x + (wide - 0.6f) / k - 0.12f, y + 2.38f, -0.035f); } }
            }
            else m.Windows(-w + 0.8f, w - 0.8f, 5.4f, 3.4f, Mathf.RoundToInt(wide / 2.7f), Mathf.FloorToInt((high - 6.4f) / 3.4f), 0f, new Mason.Win { Wide = 1.3f, High = 1.9f, Sill = 0.7f, Stone = wall == "Brick" ? "Limestone" : null, Frame = null, Lit = 46 }, seed);
            m.Box(wall == "Curtain" ? "Gunmetal" : "Limestone", -w - 0.15f, high, -0.3f, w + 0.15f, high + 0.5f, 0.3f, true, Mason.Side.None);
            m.Box(wall, -w, high, 0.3f, -w + 0.3f, high + 0.9f, deep); m.Box(wall, w - 0.3f, high, 0.3f, w, high + 0.9f, deep);
            // Things on the roof
            if (seed % 3 == 0)
            {
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("Iron", V(a * 1.4f, high, deep * 0.5f + b * 1.4f), V(a * 1.2f, high + 2.6f, deep * 0.5f + b * 1.2f), 0.2f);
                m.Round("Plank", V(0, high + 2.5f, deep * 0.5f), 2f, 2f, 3.2f, 12); m.Round("Zinc", V(0, high + 5.7f, deep * 0.5f), 2.2f, 0f, 1.3f, 12);
            }
            else { m.Box("Zinc", -2.5f, high, deep * 0.4f, 1f, high + 1.6f, deep * 0.4f + 2.4f); m.Round("Zinc", V(2.6f, high, deep * 0.6f), 0.6f, 0.6f, 1.9f, 9); }
            return m;
        }

        void FireEscape(Mason m, float x, float from, float floor, int n)
        {
            // Landings with a hole and a ladder through it, zigzag up the front
            for (int i = 0; i < n; i++)
            {
                float y = from + i * floor, s = i % 2 == 0 ? 1f : -1f;
                m.Box("Iron", x - 2.4f, y - 0.08f, -1.35f, x + 2.4f, y, -0.75f, true, Mason.Side.None);
                m.Box("Iron", s > 0 ? x - 2.4f : x - 1.3f, y - 0.08f, -0.75f, s > 0 ? x + 1.3f : x + 2.4f, y, 0f, true, Mason.Side.None);
                Railing(m, "Iron", V(x - 2.4f, y, -1.32f), V(x + 2.4f, y, -1.32f), 0.95f, 0.6f, 0.045f);
                Railing(m, "Iron", V(x - 2.38f, y, -1.3f), V(x - 2.38f, y, 0), 0.95f, 0.65f, 0.045f); Railing(m, "Iron", V(x + 2.38f, y, -1.3f), V(x + 2.38f, y, 0), 0.95f, 0.65f, 0.045f);
                float lx = x + s * 1.85f, bottom = i == 0 ? 1.0f : y - floor;
                foreach (int e in new[] { -1, 1 }) m.Beam("Iron", V(lx + e * 0.3f, bottom, -0.32f), V(lx + e * 0.3f, y + 0.9f, -0.32f), 0.06f);
                for (float r = bottom + 0.3f; r < y + 0.6f; r += 0.38f) m.Beam("Iron", V(lx - 0.3f, r, -0.32f), V(lx + 0.3f, r, -0.32f), 0.05f);
            }
        }

        void Blocks()
        {
            string[] shops = { "PIZZA PEEL", "I LOVE NOSE", "TOY JUNGLE", "DELI 24H", "BIG APE BURGER", "HATS", "SNOUT DONUTS", "GRIP SHOES", "RECORDS", "BAGELS", "TRUNKS & CO", "THEATRE" };
            string[] signs = { "NeonRed", "NeonPink", "NeonBlue", "Orange", "NeonGreen", "LineYellow", "NeonPurple" };
            float[] highs = { 34f, 24f, 44f, 27f, 52f, 31f, 40f, 22f, 47f, 29f, 37f, 24f };
            int n = 0;
            foreach (int s in new[] { -1, 1 })
                foreach (int k in new[] { -1, 1 })
                    for (int i = 0; i < 3; i++)
                    {
                        float z = k * (18f + i * 18f);
                        bool open = i == 1 && n % 2 == 1 || n == 6;
                        string wall = Walls[(n * 5 + 1) % 6];
                        var m = Tower(V(s * Front0, 0.15f, z), s > 0 ? 90f : -90f, 18f, 14f, highs[n], wall, n);
                        if (open) Room(m, -9f, 9f, 0, 11f, 0, 4.6f, "Wall", "ShopTile", "WhiteWall"); else m.Box(wall, -9f, 0, 0.05f, 9f, 4.6f, 14f);
                        Front(m, -8.7f, 8.7f, 0, 4.5f, n % 2 == 0 ? "Curtain" : "Gunmetal", shops[n], Ink("#FFE9A0"), true, open, open ? 2.4f : 1.6f);
                        if (n % 3 == 0) Awning(m, -8f, 8f, 3.7f, 1.4f, "Red", "White");
                        Adverts(m, n, highs[n]);
                        if (wall == "Brick" || wall == "NightWallB") FireEscape(m, n % 2 == 0 ? 5.8f : -5.8f, 6.1f, 3.4f, Mathf.FloorToInt((highs[n] - 6f) / 3.4f) + 1);
                        if (i == 0)
                        {
                            // The side that looks at the crossing
                            float e = k > 0 == s > 0 ? 1f : -1f;
                            m.At = V(e * 9f, 0, 7f); m.Turn = Quaternion.Euler(0, -90f * e, 0);
                            m.Windows(-6.4f, 6.4f, 5.4f, 3.4f, 5, Mathf.FloorToInt((highs[n] - 6.4f) / 3.4f), 0f, new Mason.Win { Wide = 1.3f, High = 1.9f, Sill = 0.7f, Lit = 46 }, n + 50);
                            Front(m, -6.6f, 6.6f, 0, 4.4f, "Black", k > 0 ? "COFFEE" : "TICKETS", Ink("#9FE8FF"), true);
                            Screen(m, -5.6f, 8f, 5.6f, 17f, -0.7f, signs[n % 7], new[] { "NOSE\nWAY OUT", "MONKEY\nBUSINESS", "TREES R US", "CLIMB\nEVERYTHING" }[n / 3], Color.white);
                            m.At = Vector3.zero; m.Turn = Quaternion.identity;
                        }
                        m.Done();
                        if (open) Inside(m, n);
                        Lamp(On(m, V(0, 4.2f, -3f)), n % 3 == 0 ? new Color(1f, 0.55f, 0.8f) : n % 3 == 1 ? new Color(0.55f, 0.75f, 1f) : new Color(1f, 0.85f, 0.5f), 15f, 1.6f);
                        n++;
                    }
            // Both side streets end in a wall of windows
            foreach (int s in new[] { -1, 1 })
            {
                var m = Tower(V(s * 61f, 0.05f, 0), s > 0 ? 90f : -90f, 24f, 8f, 36f, s < 0 ? "Brick" : "NightWall", 20 + s);
                m.Box("Curtain", -12f, 0, 0.05f, 12f, 4.6f, 8f); Front(m, -11f, 11f, 0, 4.5f, "RoyalRed", s < 0 ? "MONKEY PALACE THEATRE" : "GRAND NOSE HOTEL", Ink("#FFD870"), true);
                Screen(m, -5f, 9f, 5f, 17f, -0.7f, s < 0 ? "Purple" : "Blue", s < 0 ? "OOH AH" : "SLEEP TIGHT", Color.white, s < 0 ? Monkey : Heart);
                m.Done();
                Lamp(V(s * 54f, 5f, 0), new Color(1f, 0.6f, 0.5f), 18f, 1.6f); Lamp(V(s * 36f, 5f, 0), new Color(0.6f, 0.7f, 1f), 16f, 1.3f);
                // The sides of the corner blocks along the side street
                foreach (int k in new[] { -1, 1 })
                {
                    var w = Tower(V(s * 49f, 0.15f, k * 11f), k > 0 ? 0f : 180f, 24f, 3f, 20f + 6f * (s + k), Walls[(3 + s + k) % 6], 30 + s * 2 + k);
                    w.Box("NightWall", -12f, 0, 0.05f, 12f, 4.6f, 3f); Front(w, -11.5f, -0.3f, 0, 4.4f, "Curtain", k > 0 ? "NAILS" : "COMEDY", Ink("#FF9AC8"), true); Front(w, 0.3f, 11.5f, 0, 4.4f, "Olive", k > 0 ? "GUITARS" : "DINER", Ink("#A8E8FF"), s + k == 0);
                    w.Done();
                    Prop("Hydrant", V(s * 29f, 0.15f, k * 7f), 0f); Prop("Barrel", V(s * 41f, 0.15f, k * 10f), 0f); Prop("Crate", V(s * 46f, 0.15f, k * 9.9f), 20f);
                }
            }
        }

        void Adverts(Mason m, int n, float high)
        {
            switch (n)
            {
                case 0: Screen(m, -7.5f, 7f, 7.5f, 19f, -0.8f, "LineYellow", "BANANA COLA", Ink("#7A3A12"), Banana); Screen(m, -4f, 21f, 4f, 31f, -0.6f, "NeonBlue", "PEEL\nPHONE 9", Color.white); break;
                case 1: Screen(m, -8f, 8f, 2.6f, 14f, -0.7f, "White", "NOSE\nTOO SMALL?", Ink("#D02030")); break;
                case 2: Screen(m, -8f, 8f, 8f, 22f, -0.9f, "Purple", "MONKE\nTHE MUSICAL", Ink("#FFE070"), Monkey); Screen(m, -8f, 24f, 8f, 28f, -0.6f, "NeonRed", "LIVE EVERY NIGHT", Color.white); Screen(m, -5f, 30f, 5f, 40f, -0.6f, "Green", null, Color.white, Banana); break;
                case 3: Screen(m, -2.6f, 8f, 8f, 14.5f, -0.7f, "Red", "HANDS OFF\nMY FRIES", Color.white); break;
                case 4: Screen(m, -8f, 7f, 8f, 21f, -0.8f, "Blue", "BIG APE BURGER", Ink("#FFE070"), Burger); Screen(m, -7f, 24f, 7f, 33f, -0.6f, "NeonPink", "OOH OOH\nAH AH", Color.white); break;
                case 5: Screen(m, -7f, 7.5f, 7f, 17f, -0.7f, "Curtain", "LOVE HURTS\nIN CINEMAS", Ink("#FF8A9A"), Heart); break;
                case 6: Screen(m, -7.5f, 8f, 7.5f, 20f, -0.8f, "NeonGreen", "GRIP+\nHOLD ON TIGHT", Ink("#073018")); Screen(m, -4f, 23f, 4f, 34f, -0.6f, "Purple", null, Color.white, Monkey); break;
                case 7: Screen(m, -8f, 8f, 2.6f, 13.5f, -0.7f, "Orange", "VINE AIR\nSWING HOME", Color.white); break;
                case 8: Screen(m, -8f, 7f, 8f, 20f, -0.8f, "RoyalRed", "MONKE KONG LIVES", Ink("#FFD35A"), Monkey); Screen(m, -6f, 23f, 6f, 29f, -0.6f, "LineWhite", "JUNGLE\nBANK", Ink("#1D6B2C")); break;
                case 9: Screen(m, -2.6f, 8f, 8f, 14f, -0.7f, "NeonBlue", "RENT A\nBANANA", Color.white); break;
                case 10: Screen(m, -7.5f, 8f, 7.5f, 21f, -0.8f, "LineYellow", "SO RIPE", Ink("#5A2A10"), Banana); break;
                default: Screen(m, -8f, 8f, 8f, 15f, -0.7f, "NeonPurple", "TONIGHT:\nNOSE JOB", Color.white); break;
            }
        }

        void Inside(Mason m, int n)
        {
            var c = new Mason(Geo, "Counter", m.Root.localPosition, m.Root.localEulerAngles.y);
            c.Box("Red", -7f, 0, 7.6f, 3.5f, 1.05f, 8.4f); c.Box("White", -7.1f, 1.05f, 7.5f, 3.6f, 1.13f, 8.5f, true, Mason.Side.None);
            for (int i = 0; i < 3; i++) { c.Flat("NightGlow", -6.6f + i * 3.5f, 2.4f, -3.6f + i * 3.5f, 3.9f, 10.75f); }
            c.Done();
            for (int i = 0; i < 4; i++) { Vector3 t = On(m, V(-6f + i % 2 * 11f, 0.03f, 2.4f + i / 2 * 2.8f)); Prop("Table", t, i * 35f); Prop("Stool", t + V(0.9f, 0, 0.3f), 0f); Prop("Stool", t + V(-0.8f, 0, -0.5f), 80f); }
            for (int i = 0; i < 4; i++) Prop("BarStool", On(m, V(-5.6f + i * 2.4f, 0.03f, 6.9f)), 0f);
            Prop("Vending", On(m, V(6.8f, 0.03f, 10.2f)), Faces(m));
            Lamp(On(m, V(-3f, 3.9f, 5f)), new Color(1f, 0.9f, 0.75f), 9f, 1.4f); Lamp(On(m, V(4f, 3.9f, 5f)), new Color(1f, 0.9f, 0.75f), 9f, 1.4f);
            LightPanel(On(m, V(0, 4.5f, 5f)), V(1.2f, 0.06f, 5f), Color.white);
        }

        void Ends()
        {
            // A thin tower at both ends, covered from top to bottom
            foreach (int s in new[] { -1, 1 })
            {
                var m = new Mason(Geo, "Screen tower", V(0, 0.1f, s * End), s > 0 ? 0f : 180f);
                m.Box("Curtain", -8f, 0, 0, 8f, 58f, 8f);
                Front(m, -7.6f, 7.6f, 0, 4.5f, "Gunmetal", s > 0 ? "NEWS NEWS NEWS" : "SOUVENIRS", Ink("#FFE9A0"), true);
                m.Box("Gunmetal", -8.6f, 6f, -0.6f, 8.6f, 7.9f, 0f, true, Mason.Side.None);
                Screen(m, -6.6f, 9f, 6.6f, 19f, -0.6f, s > 0 ? "LineYellow" : "NeonRed", s > 0 ? "GO BANANAS" : "HOT HOT HOT", s > 0 ? Ink("#7A3A12") : Color.white, s > 0 ? Banana : Burger);
                Screen(m, -6.6f, 33f, 6.6f, 39f, -0.6f, "NeonBlue", "SNOUTBOOK", Color.white);
                Screen(m, -6.6f, 41f, 6.6f, 52f, -0.6f, "Purple", null, Color.white, Monkey);
                m.Round("Metal", V(0, 58f, 4f), 0.3f, 0.12f, 14f, 8);
                if (s > 0) m.Round("NeonPink", V(0, 66f, 4f), 1.3f, 1.3f, 1.8f, 12);
                m.Done();
                Changing.Create(transform, m.Root.localPosition + m.Root.localRotation * V(0, 26f, -0.6f), m.Root.localEulerAngles.y, 13.2f, 11f, s > 0 ? 0 : 1);
                Ticker.Create(transform, m.Root.localPosition + m.Root.localRotation * V(0, 6.95f, -0.66f), Faces(m), s > 0
                    ? "BREAKING: LOCAL MONKEY RIPS OWN ARM OFF, GROWS NEW ONE   ***   BANANA PRICES SLIP AGAIN   ***   HAVE YOU SEEN MIMIC? CALL NOBODY   ***   "
                    : "WELCOME TO BANANA SQUARE   ***   PLEASE DO NOT THROW THE LOCALS   ***   SUBWAY RUNNING LATE, DRIVER HAS NO ARMS   ***   ");
                foreach (int k in new[] { -1, 1 })
                {
                    var w = Tower(V(k * 19.5f, 0.15f, s * End), s > 0 ? 0f : 180f, 23f, 6f, 26f + 5f * (k + s), Walls[(k + s + 5) % 6], 40 + k + 3 * s);
                    w.Box("Concrete", -11.5f, 0, 0.05f, 11.5f, 4.6f, 6f); Screen(w, -8f, 7.5f, 8f, 16f, -0.7f, k > 0 ? "NeonGreen" : "NeonPink", k > 0 ? "EAT\nMORE LEAVES" : "SMELLS\nLIKE ME", k > 0 ? Ink("#073018") : Color.white);
                    w.Done();
                }
                foreach (float x in new[] { -11f, 11f }) Lamp(V(x, 6f, s * 56f), s > 0 ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.4f, 0.4f), 20f, 1.7f);
            }
        }

        void Middle1()
        {
            // The red steps, lit from inside
            var m = new Mason(Geo, "Red steps", V(0, 0.15f, 41f), 0f) { Grime = 0f };
            for (int i = 0; i < 14; i++) m.Box(i % 2 == 0 ? "Red" : "NeonRed", -4.6f, 0, i * 0.62f, 4.6f, 0.36f * (i + 1), 14 * 0.62f, true, Mason.Side.Bottom | (i < 13 ? Mason.Side.Back : Mason.Side.None));
            foreach (int s in new[] { -1, 1 }) m.Beam("Metal", V(s * 4.6f, 1.1f, 0.2f), V(s * 4.6f, 6f, 8.6f), 0.07f);
            m.Done();
            Lamp(V(0, 2.4f, 39f), new Color(1f, 0.3f, 0.25f), 14f, 1.6f);
            // A statue of somebody important
            Box("Plinth", V(-1.2f, 0.15f, 21.8f), V(1.2f, 1.5f, 24.2f), "Limestone"); Prop("Statue", V(0, 1.5f, 23f), 180f);
            // Tables out on the street, a hot-dog cart, a news stand
            for (int i = 0; i < 4; i++) { Vector3 t = V(i % 2 == 0 ? -3f : 3f, 0.15f, 28f + i * 3f); Prop("Table", t, i * 30f); Prop("Stool", t + V(0.9f, 0, 0.3f), 20f); Prop("Stool", t + V(-0.9f, 0, -0.2f), 160f); }
            foreach (int s in new[] { -1, 1 })
            {
                var c = new Mason(Geo, "Hot dog cart", V(s * 19.4f, 0.15f, s * 26f), s > 0 ? 90f : -90f) { Grime = 0f };
                c.Box("Metal", -1.1f, 0.45f, 0, 1.1f, 1.05f, 0.9f, true, Mason.Side.None); c.Box("Red", -1.12f, 0.6f, -0.02f, 1.12f, 0.8f, 0.92f, false, Mason.Side.None);
                foreach (int k in new[] { -1, 1 }) { c.Turn = Quaternion.Euler(0, 0, 90f); c.Round("Rubber", V(0.35f, -k * 0.75f - 0.06f, 0.1f), 0.33f, 0.33f, 0.1f, 12, false); c.Turn = Quaternion.identity; }
                c.Beam("Metal", V(0, 1.05f, 0.45f), V(0, 2.5f, 0.45f), 0.06f);
                for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f, b = a + Mathf.PI / 4f; Vector3 p = V(Mathf.Cos(a) * 1.5f, 2.15f, 0.45f + Mathf.Sin(a) * 1.5f), q = V(Mathf.Cos(b) * 1.5f, 2.15f, 0.45f + Mathf.Sin(b) * 1.5f), o = V(0, 2.7f, 0.45f); c.Tri(i % 2 == 0 ? "Yellow" : "Red", p, o, q); c.Tri(i % 2 == 0 ? "Yellow" : "Red", q, o - Vector3.up * 0.04f, p); }
                SignOn(c, "HOT DOGS", V(0, 0.92f, -0.03f), 0.26f, Color.white);
                c.Done();
            }
            for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) { float z = -56f + i * 22.4f; if (Mathf.Abs(z) > 9f) { Prop("LampPost", V(s * 17.8f, 0.15f, z), s > 0 ? -90f : 90f); Lamp(V(s * 17.8f, 3.6f, z), new Color(1f, 0.86f, 0.62f), 10f, 1f); } }
            foreach (int s in new[] { -1, 1 }) { Prop("Hydrant", V(s * 18.2f, 0.15f, 30f), 0f); Prop("Mailbox", V(s * 18.4f, 0.15f, -33f), s * 90f); Prop("Bench", V(s * 4.2f, 0.15f, -36f), s * -90f); Prop("Bench", V(s * 4.2f, 0.15f, -42f), s * -90f); Prop("Barrel", V(s * 18.3f, 0.15f, 47f), 0f); Prop("Cone", V(s * 4.3f, 0.15f, 15f), 0f); }
        }

        /// <summary>What makes a pavement a New York pavement: a shed of scaffolding, paper boxes, bin bags, planters, street names, manholes.</summary>
        void Street()
        {
            var m = new Mason(Geo, "Street bits", Vector3.zero, 0f) { Grime = 0f };
            // Manholes and patches in the road
            foreach (var p in new[] { V(-11.8f, 0, 28f), V(8.4f, 0, 37f), V(12.6f, 0, -21f), V(-7.6f, 0, -31f), V(2.5f, 0, 3f), V(-3f, 0, -6f), V(30f, 0, 1.5f), V(-34f, 0, -2f) })
            {
                m.Round("Iron", p + V(0, 0.002f, 0), 0.52f, 0.52f, 0.012f, 14, false); m.Round("Gunmetal", p + V(0, 0.01f, 0), 0.4f, 0.4f, 0.01f, 14, false);
                for (int k = -1; k <= 1; k++) m.Box("Iron", p.x - 0.28f, 0.02f, p.z + k * 0.17f - 0.03f, p.x + 0.28f, 0.025f, p.z + k * 0.17f + 0.03f, false);
            }
            // Kerbs along every pavement
            foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 })
            {
                float a = Mathf.Min(s * Road, s * (Road + 0.3f)), b = Mathf.Max(s * Road, s * (Road + 0.3f));
                m.Box("Kerb", a, 0f, k < 0 ? -End : 6f, b, 0.165f, k < 0 ? -6f : End, false);
                m.Box("Kerb", s < 0 ? -5.02f : 4.72f, 0f, k < 0 ? -End : 14f, s < 0 ? -4.72f : 5.02f, 0.165f, k < 0 ? -14f : End, false);
            }
            foreach (int s in new[] { -1, 1 })
            {
                // Paper boxes in a row by the kerb
                foreach (float z in new[] { s * 24.4f, s * -27.6f, s * 49.2f })
                    for (int i = 0; i < 3; i++)
                    {
                        m.At = V(s * 17.9f, 0.15f, z + i * 0.62f); m.Turn = Quaternion.Euler(0, s * 90f, 0);
                        string c = new[] { "Red", "Blue", "Yellow", "Green", "Orange" }[(i * 2 + (int)Mathf.Abs(z)) % 5];
                        m.Box("Gunmetal", -0.2f, 0, -0.16f, 0.2f, 0.3f, 0.16f); m.Hexa(c, V(-0.27f, 0.3f, -0.22f), V(0.27f, 0.3f, -0.22f), V(0.27f, 1.02f, -0.22f), V(-0.27f, 1.02f, -0.22f), V(-0.27f, 0.3f, 0.22f), V(0.27f, 0.3f, 0.22f), V(0.27f, 1.18f, 0.22f), V(-0.27f, 1.18f, 0.22f));
                        m.Flat("White", -0.2f, 0.6f, 0.2f, 0.96f, -0.226f); m.Flat("Black", -0.16f, 0.84f, 0.16f, 0.91f, -0.23f); m.Flat("Metal", -0.16f, 0.66f, 0.02f, 0.8f, -0.23f);
                    }
                // Bin bags against the walls, waiting for a van that never comes
                foreach (float z in new[] { s * 29.6f, s * -44.6f, s * -13.4f })
                    for (int i = 0; i < 5; i++)
                    {
                        float r = 0.3f + i % 3 * 0.06f; Vector3 p = V(s * (22.1f - i % 2 * 0.55f), 0.15f + (i == 4 ? 0.42f : 0f), z + (i == 4 ? 0.45f : i * 0.42f));
                        m.At = p; m.Turn = Quaternion.Euler(0, i * 50f, 0);
                        m.Round(i % 4 == 3 ? "White" : "Black", Vector3.zero, r * 0.85f, r, r * 0.5f, 7); m.Round(i % 4 == 3 ? "White" : "Black", V(0, r * 0.5f, 0), r, r * 0.3f, r * 0.75f, 7); m.Round("Black", V(0, r * 1.25f, 0), r * 0.12f, r * 0.28f, 0.1f, 6, false);
                    }
                m.At = Vector3.zero; m.Turn = Quaternion.identity;
                // Planters round the islands, with bollards between them
                for (int i = 0; i < 5; i++)
                {
                    float x = -3.6f + i * 1.8f;
                    if (Mathf.Abs(x) < 0.1f && s < 0) continue;
                    m.Round("Metal", V(x, 0.15f, s * 14.5f), 0.1f, 0.1f, 0.85f, 10); m.Round("Yellow", V(x, 0.82f, s * 14.5f), 0.105f, 0.105f, 0.08f, 10, false);
                }
                foreach (float z in new[] { 20f, 33f }) foreach (int e in new[] { -1, 1 })
                {
                    if (s < 0 && z < 30f) continue;
                    Vector3 p = V(e * 4.1f, 0.15f, s * z + (s < 0 ? -28f : 0f));
                    if (Mathf.Abs(p.z) > 62f) continue;
                    m.Box("Concrete", p.x - 0.5f, 0.15f, p.z - 1f, p.x + 0.5f, 0.75f, p.z + 1f); m.Box("Dirt", p.x - 0.42f, 0.7f, p.z - 0.92f, p.x + 0.42f, 0.78f, p.z + 0.92f, false);
                    Prop("Bush", p + V(0, 0.55f, -0.45f), z * 9f).transform.localScale = Vector3.one * 0.55f; Prop("Bush", p + V(0, 0.55f, 0.5f), z * 5f).transform.localScale = Vector3.one * 0.6f;
                }
                // Street names on green plates at the crossing
                foreach (int k in new[] { -1, 1 })
                {
                    Vector3 c = V(s * 17.7f, 0.15f, k * 13.4f);
                    m.Round("Gunmetal", c, 0.06f, 0.05f, 3.5f, 8);
                    m.Box("Green", c.x - 1.1f, 3.3f, c.z - 0.02f, c.x + 1.1f, 3.62f, c.z + 0.02f, false, Mason.Side.None); m.Box("Green", c.x - 0.02f, 2.92f, c.z - 1.1f, c.x + 0.02f, 3.24f, c.z + 1.1f, false, Mason.Side.None);
                    foreach (int f in new[] { -1, 1 }) { Sign("BANANA ST", V(c.x, 3.46f, c.z + f * 0.03f), f > 0 ? 0f : 180f, 0.24f, Color.white); Sign("NOSE AVE", V(c.x + f * 0.03f, 3.08f, c.z), f > 0 ? 90f : -90f, 0.24f, Color.white); }
                }
            }
            // The shed: planks on steel legs over the pavement. Walk under it or on it.
            foreach (int s in new[] { -1, 1 })
            {
                float z0 = s > 0 ? 28.5f : -62f, z1 = z0 + 15f, xa = s * 17.5f, xb = s * 22.6f, lo = Mathf.Min(xa, xb), hi = Mathf.Max(xa, xb);
                for (int i = 0; i <= 5; i++)
                {
                    float z = z0 + i * 3f;
                    foreach (float x in new[] { xa, xb }) { m.Beam("Iron", V(x, 0.15f, z), V(x, 3.1f, z), 0.09f); m.Box("Plank", x - 0.16f, 0.15f, z - 0.16f, x + 0.16f, 0.22f, z + 0.16f, false); }
                    m.Beam("Iron", V(lo, 3.02f, z), V(hi, 3.02f, z), 0.12f);
                    if (i < 5) { m.Beam("Iron", V(xa, 1.1f, z), V(xa, 3f, z + 3f), 0.05f, false); m.Beam("Iron", V(xa, 3f, z), V(xa, 1.1f, z + 3f), 0.05f, false); }
                }
                m.Box("Plank", lo - 0.15f, 3.1f, z0 - 0.2f, hi + 0.15f, 3.22f, z1 + 0.2f, true, Mason.Side.None);
                m.Box("Jungle", xa - 0.05f, 3.22f, z0 - 0.2f, xa + 0.05f, 4.2f, z1 + 0.2f, true, Mason.Side.None);
                foreach (float z in new[] { z0 - 0.2f, z1 + 0.2f }) m.Box("Jungle", lo, 3.22f, z - 0.05f, hi, 4.2f, z + 0.05f, true, Mason.Side.None);
                for (int i = 0; i < 4; i++) { m.Box("White", xa - s * 0.06f - 0.005f, 3.35f, z0 + 1f + i * 3.6f, xa - s * 0.06f + 0.005f, 4.05f, z0 + 3.2f + i * 3.6f, false, Mason.Side.None); m.Box(Goods1[i], xa - s * 0.07f - 0.005f, 3.42f, z0 + 1.07f + i * 3.6f, xa - s * 0.07f + 0.005f, 3.98f, z0 + 3.13f + i * 3.6f, false, Mason.Side.None); }
                for (int i = 0; i < 3; i++) m.Round("NightGlow", V((lo + hi) / 2, 2.8f, z0 + 2.5f + i * 5f), 0.09f, 0.09f, 0.18f, 8, false);
                Lamp(V((lo + hi) / 2, 2.6f, z0 + 7.5f), new Color(1f, 0.85f, 0.6f), 10f, 1.1f);
            }
            m.Done();
            // A red bus full of tourists, stuck here since this morning
            Decker(V(14.2f, 0, -46f), 0f);
            BusStop(V(Road + 2f, 0.15f, -58f), -90f); BusStop(V(Road + 2f, 0.15f, 34f), -90f); BusStop(V(-Road - 2f, 0.15f, 52f), 90f); BusStop(V(-Road - 2f, 0.15f, -36f), 90f);
        }
        static readonly string[] Goods1 = { "NeonPink", "Blue", "LineYellow", "RoyalRed" };

        void Traffic()
        {
            int i = 0;
            foreach (var p in new[] { V(-14f, 0, 34f), V(-8f, 0, 22f), V(-14f, 0, -24f), V(-8f, 0, -40f), V(14f, 0, -30f), V(8f, 0, 19f), V(14f, 0, 45f), V(8f, 0, -52f), V(38f, 0, 3f), V(-40f, 0, -3f) })
            {
                float yaw = Mathf.Abs(p.x) > 20f ? (p.x > 0 ? 90f : -90f) : p.x < 0 ? 180f : 0f;
                bool cab = i++ % 3 != 2;
                ParkedCar(p, yaw, cab ? new Color(0.98f, 0.72f, 0.05f) : new Color(0.12f, 0.13f, 0.17f));
            }
            // Traffic lights over the crossing
            foreach (int s in new[] { -1, 1 })
            {
                var m = new Mason(Geo, "Traffic light", V(s * 17.6f, 0.15f, s * -9.6f), s > 0 ? 180f : 0f) { Grime = 0f };
                m.Round("Gunmetal", Vector3.zero, 0.12f, 0.09f, 5.6f, 8); m.Beam("Gunmetal", V(0, 5.4f, 0), V(6.6f, 5.7f, 0), 0.12f);
                foreach (float x in new[] { 3.6f, 6.2f }) { m.Box("Yellow", x - 0.2f, 4.5f, -0.2f, x + 0.2f, 5.6f, 0.2f, true, Mason.Side.None); for (int k = 0; k < 3; k++) m.Flat(k == 0 ? "NeonRed" : "Darkness", x - 0.12f, 5.24f - k * 0.34f, x + 0.12f, 5.48f - k * 0.34f, -0.22f); }
                m.Done();
            }
        }
    }

    /// <summary>A line of news running along a building.</summary>
    public class Ticker : MonoBehaviour
    {
        const int Letters = 30;
        string _all;
        TextMesh _t;
        float _wait;
        int _at;
        public static void Create(Transform parent, Vector3 pos, float yaw, string text)
        {
            var t = Make.Text(parent, "", pos, 1.15f, new Color(1f, 0.62f, 0.12f));
            t.transform.localRotation = Quaternion.Euler(0, yaw + 180f, 0);
            var k = t.gameObject.AddComponent<Ticker>();
            k._t = t; k._all = text;
        }
        void Update()
        {
            if ((_wait -= Time.deltaTime) > 0f) return;
            _wait = 0.16f;
            _at = (_at + 1) % _all.Length;
            _t.text = (_all + _all).Substring(_at, Letters);
        }
    }

    /// <summary>A big screen that shows something else every few seconds.</summary>
    public class Changing : MonoBehaviour
    {
        readonly List<GameObject> _shows = new List<GameObject>();
        float _t;
        int _now;
        public static void Create(Transform parent, Vector3 mid, float yaw, float wide, float high, int first)
        {
            var c = new GameObject("Changing screen").AddComponent<Changing>();
            c.transform.SetParent(parent, false);
            c.transform.localPosition = mid;
            c.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            string[] back = { "NeonPink", "Blue", "LineYellow", "Curtain" }, text = { "I LOVE NOSE", "SWING BY", "BANANA COLA", "WATCH YOUR ARMS" };
            string[][] art = { CityMap.Heart, CityMap.Monkey, CityMap.Banana, CityMap.Burger };
            Color[] ink = { Color.white, Color.white, new Color(0.45f, 0.2f, 0.05f), new Color(1f, 0.4f, 0.35f) };
            for (int i = 0; i < 4; i++)
            {
                var m = new Mason(c.transform, "Show", Vector3.zero, 0f) { Grime = 0f };
                m.Flat(back[i], -wide / 2, -high / 2, wide / 2, high / 2, 0f);
                float s = Mathf.Min((wide - 1f) / art[i][0].Length, (high * 0.72f - 0.6f) / art[i].Length);
                CityMap.Draw(m, art[i], -s * art[i][0].Length / 2f, -high / 2 + high * 0.27f, -0.04f, s);
                m.Done();
                var t = Make.Text(m.Root, text[i], new Vector3(0, -high / 2 + high * 0.14f, -0.08f), Mathf.Min(1.9f, wide / text[i].Length * 1.45f), ink[i]);
                t.transform.localRotation = Quaternion.identity;
                m.Root.gameObject.SetActive(false);
                c._shows.Add(m.Root.gameObject);
            }
            c._now = first;
            c._shows[first].SetActive(true);
        }
        void Update()
        {
            if ((_t += Time.deltaTime) < 4f) return;
            _t = 0f;
            _shows[_now].SetActive(false);
            _now = (_now + 1) % _shows.Count;
            _shows[_now].SetActive(true);
        }
    }
}
