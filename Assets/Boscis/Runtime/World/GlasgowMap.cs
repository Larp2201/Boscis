using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Duke Street in Glasgow on a grey day: red and blond tenements with bay windows and shops under them, closes through to the back courts,
    /// a railway bridge over the road, a brewery at one end and the city of the dead on its hill at the other.
    /// </summary>
    public class GlasgowMap : CityMap
    {
        const float Front0 = 9.5f, Deep = 10f, Floor = 3.5f, Ground0 = 3.9f;

        protected override void BuildGeometry()
        {
            Id = "glasgow";
            Sky = new Color(0.55f, 0.6f, 0.66f);
            Horizon = new Color(0.78f, 0.8f, 0.82f);
            Ambient = new Color(0.63f, 0.65f, 0.69f);
            SunColor = new Color(0.9f, 0.93f, 1f);
            SunIntensity = 0.7f;
            SunAngles = new Vector3(42f, -40f, 0);
            Clouds = 1f;
            Fog = true; FogColor = new Color(0.7f, 0.73f, 0.76f); FogStart = 45f; FogEnd = 190f;

            Street();
            Rows();
            Courts();
            Bridge();
            Brewery();
            Necropolis();
            Bits();

            Spawn = new Pose(V(-14f, 0.2f, -7f), Quaternion.Euler(0, 60f, 0));
            foreach (float x in new[] { -44f, -26f, -8f, 8f, 34f, 48f }) RunnerSpawns.Add(V(x, 0.2f, x % 4 == 0 ? 7f : -7f));
            RunnerSpawns.Add(V(-20f, 0.1f, 27f)); RunnerSpawns.Add(V(8f, 0.1f, -27f));
            MonsterSpawns.Add(V(0, 0.1f, 28f)); MonsterSpawns.Add(V(62f, 0.1f, 6f)); MonsterSpawns.Add(V(-62f, 0.6f, 0));
            HillSpots.Add(V(0, 0.1f, 0)); HillSpots.Add(V(-80f, 9f, 0)); HillSpots.Add(V(66f, 0.1f, -14f));
            foreach (var p in new[] { V(-35f, 0.1f, 32f), V(20f, 7f, 14f), V(20f, 7f, -20f), V(-80f, 9f, 4f), V(70f, 0.1f, 14f), V(14f, 0.1f, -30f), V(-14f, 0.2f, 13f), V(35f, 0.2f, -13f), V(-50f, 0.1f, -28f), V(50f, 0.2f, 8f) }) ItemSpots.Add(p);
            Fence(-98, 82, -44, 44, -6, 70);
            Centre = V(-6f, 0, 0);
            Leave(SpawnItem.Escooter, V(-10f, 0.2f, -7f), 90f);
            Leave(SpawnItem.Ebike, V(-22f, 0.2f, 7f), 90f);
            Leave(SpawnItem.Skateboard, V(4f, 0.2f, 7.4f), 0f);
        }

        void Street()
        {
            Box("Road", V(-60f, -0.4f, -5.5f), V(82f, 0f, 5.5f), "Tarmac");
            foreach (int s in new[] { -1, 1 })
            {
                Box("Pavement", V(-60f, -0.4f, s < 0 ? -Front0 : 5.5f), V(58f, 0.15f, s < 0 ? -5.5f : Front0), "Sidewalk");
                Box("Court", V(-60f, -0.4f, s < 0 ? -44f : Front0), V(58f, 0.05f, s < 0 ? -Front0 : 44f), "Concrete");
            }
            var m = new Mason(Geo, "Road lines", V(0, 0.012f, 0), 0f) { Grime = 0f };
            for (int i = 0; i < 24; i++) m.Quad("LineWhite", V(-58f + i * 5f, 0, -0.07f), V(-58f + i * 5f, 0, 0.07f), V(-56f + i * 5f, 0, 0.07f), V(-56f + i * 5f, 0, -0.07f), false);
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 4.9f, 5.15f }) m.Quad("LineYellow", V(-58f, 0, s * z - 0.05f), V(-58f, 0, s * z + 0.05f), V(58f, 0, s * z + 0.05f), V(58f, 0, s * z - 0.05f), false);
            m.Done();
            Zebra(V(-3f, 0.014f, 0), 3f, 11f, false);
        }

        /// <summary>A tenement: two shops with a close (a passage) between them, three floors with bay windows, a slate roof and rows of chimney pots.</summary>
        Mason Tenement(Vector3 pos, float yaw, string stone, string left, string right, string paintL, string paintR, int seed, int open)
        {
            var m = new Mason(Geo, "Tenement", pos, yaw) { Tone = 0.88f + seed % 4 * 0.04f };
            const float W = 7f, C = 1.15f;
            float top = Ground0 + Floor * 3f + 0.5f;
            var none = Mason.Side.Bottom;
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -W : C, b = s < 0 ? -C : W;
                bool isOpen = open == s;
                if (isOpen) { Room(m, a, b, 0f, Deep, 0f, Ground0, "Wall", "ShopTile", "White"); }
                else m.Box(stone, a, 0, 0, b, Ground0, Deep, true, none);
                Front(m, a + 0.12f, b - 0.12f, 0, Ground0 - 0.05f, s < 0 ? paintL : paintR, s < 0 ? left : right, Color.white, seed % 3 == 0, isOpen, isOpen ? 1.8f : 1.3f);
            }
            // The close: half tiled, a lamp in the ceiling
            m.Box(stone, -C, 3f, 0, C, Ground0, Deep, true, Mason.Side.Left | Mason.Side.Right);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p0 = V(s * (C - 0.01f), 0.05f, 0.1f), p1 = V(s * (C - 0.01f), 0.05f, Deep - 0.1f), up = Vector3.up * 1.35f, up2 = Vector3.up * 1.45f;
                if (s > 0) { m.Quad("Dado", p0, p0 + up, p1 + up, p1, false); m.Quad("Black", p0 + up, p0 + up2, p1 + up2, p1 + up, false); } else { m.Quad("Dado", p1, p1 + up, p0 + up, p0, false); m.Quad("Black", p1 + up, p1 + up2, p0 + up2, p0 + up, false); }
            }
            m.Box(stone, -C - 0.25f, 0, -0.22f, -C, 3.1f, 0f); m.Box(stone, C, 0, -0.22f, C + 0.25f, 3.1f, 0f); m.Box(stone, -C - 0.35f, 3.1f, -0.3f, C + 0.35f, 3.5f, 0f, true, Mason.Side.Back);
            m.Box(stone, -W, Ground0, 0, W, top, Deep, true, Mason.Side.None);
            m.Box(stone, -W, Ground0 - 0.05f, -0.28f, W, Ground0 + 0.2f, 0f, true, Mason.Side.Back);
            // Bays: three sided, all the way up
            var win = new Mason.Win { Wide = 1.05f, High = 2.05f, Sill = 0.8f, Frame = "White", Stone = null, Lit = 14 };
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 4.1f; const float bo = 1.75f, bi = 1.0f, d = 0.95f;
                float y0 = Ground0 + 0.2f, y1 = top - 0.2f;
                m.Hexa(stone, V(x - bi, y0, -d), V(x + bi, y0, -d), V(x + bi, y1, -d), V(x - bi, y1, -d), V(x - bo, y0, 0), V(x + bo, y0, 0), V(x + bo, y1, 0), V(x - bo, y1, 0), true, Mason.Side.Back);
                m.Hexa("Slate", V(x - bi - 0.1f, y1, -d - 0.12f), V(x + bi + 0.1f, y1, -d - 0.12f), V(x + bi * 0.8f, y1 + 0.9f, -0.1f), V(x - bi * 0.8f, y1 + 0.9f, -0.1f), V(x - bo - 0.1f, y1, 0), V(x + bo + 0.1f, y1, 0), V(x + bi, y1 + 0.95f, 0), V(x - bi, y1 + 0.95f, 0));
                for (int f = 0; f < 3; f++) m.Box(stone, x - bi - 0.06f, Ground0 + 0.5f + f * Floor, -d - 0.12f, x + bi + 0.06f, Ground0 + 0.68f + f * Floor, -d, true, Mason.Side.Back);
                m.Windows(x - 0.95f, x + 0.95f, Ground0, Floor, 1, 3, -d, new Mason.Win { Wide = 1.3f, High = 2.05f, Sill = 0.8f, Frame = "White", Lit = 14 }, seed + s);
                foreach (int e in new[] { -1, 1 })
                {
                    // The slanting sides of the bay
                    Vector3 p = V(x + e * (bi + bo) * 0.5f, 0, -d * 0.5f);
                    float ang = Mathf.Atan2(d, bo - bi) * Mathf.Rad2Deg;
                    m.At = p; m.Turn = Quaternion.Euler(0, -e * ang, 0);
                    m.Windows(-0.5f, 0.5f, Ground0, Floor, 1, 3, 0f, new Mason.Win { Wide = 0.62f, High = 2.05f, Sill = 0.8f, Frame = "White", Lit = 10 }, seed * 3 + e);
                    m.At = Vector3.zero; m.Turn = Quaternion.identity;
                }
            }
            win.Stone = stone == "RedSandstone" ? "BlondSandstone" : "RedSandstone";
            win.Stone = stone;
            m.Windows(-1.9f, 1.9f, Ground0, Floor, 2, 3, 0f, win, seed + 9);
            // The back: plain, with its stair windows and pipes
            m.At = V(0, 0, Deep); m.Turn = Quaternion.Euler(0, 180f, 0);
            m.Windows(-W + 0.3f, W - 0.3f, Ground0, Floor, 5, 3, 0f, win, seed + 21);
            foreach (float x in new[] { -4.2f, 4.2f }) m.Round("Iron", V(x, 0.05f, -0.12f), 0.08f, 0.08f, top - 0.2f, 6);
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
            // Roof
            m.Box(stone, -W, top, -0.35f, W, top + 0.4f, 0.3f, true, Mason.Side.None);
            m.Gable("Slate", stone, -W, W, 0f, Deep, top + 0.25f, 3.4f, 0.12f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(stone, s * (W - 0.4f) - 0.4f, top, 3f, s * (W - 0.4f) + 0.4f, top + 5.1f, 7f, true, none);
                m.Box(stone, s * (W - 0.4f) - 0.5f, top + 5.1f, 2.9f, s * (W - 0.4f) + 0.5f, top + 5.3f, 7.1f, true, Mason.Side.None);
                for (int i = 0; i < 6; i++) m.Round(i % 3 == 1 ? "BlondSandstone" : "Planter", V(s * (W - 0.4f), top + 5.3f, 3.35f + i * 0.66f), 0.17f, 0.13f, 0.65f, 7);
            }
            m.Done();
            LightPanel(On(m, V(0, 2.97f, 5f)), V(0.3f, 0.05f, 0.9f), Color.white);
            Lamp(On(m, V(0, 2.5f, 5f)), new Color(1f, 0.92f, 0.75f), 6f, 1.1f);
            return m;
        }

        void Rows()
        {
            string[] shops = { "THE BIG NEB", "ROLLS & SQUARE", "SPUDS", "WEE GRIP BARBER", "CHIPPY", "BOOKIES", "THE LAUNDRY", "NAE BANANAS", "TARTAN TAT", "FIXED WHILE U WAIT", "THE CLIMBING MONKEY", "PIES", "DUKE ST CAFE", "TAXIS",
                               "FRUIT & VEG", "KEBABS", "CARPETS", "VINYL", "WOOL SHOP", "OFF SALES", "TATTOOS", "PET SHOP", "DENTIST", "BAKERY", "FLOOERS", "HARDWARE", "PHONES", "THE AULD NOSE" };
            string[] paint = { "RoyalRed", "Blue", "Green", "Black", "Orange", "Purple", "Trim", "Olive", "Red", "Banner" };
            int n = 0;
            foreach (int s in new[] { 1, -1 })
                for (int i = 0; i < 8; i++)
                {
                    float x = -52f + i * 14f;
                    if (i == 5) continue; // the railway goes through here
                    int open = n == 1 || n == 10 ? -1 : n == 4 || n == 12 ? 1 : 0;
                    var m = Tenement(V(x, 0.1f, s * Front0), s > 0 ? 0f : 180f, (i + (s > 0 ? 0 : 1)) % 3 == 1 ? "BlondSandstone" : "RedSandstone", shops[n * 2 % 28], shops[(n * 2 + 1) % 28], paint[n % 10], paint[(n * 3 + 4) % 10], n, open);
                    if (open != 0) Shop(m, open, n);
                    n++;
                }
        }

        void Shop(Mason m, int side, int n)
        {
            var c = new Mason(Geo, "Counter", m.Root.localPosition, m.Root.localEulerAngles.y);
            float x = side * 4.07f;
            c.Box("Desk", x - 2.2f, 0, 6.4f, x + 1.4f, 1f, 7.1f); c.Box("White", x - 2.3f, 1f, 6.3f, x + 1.5f, 1.08f, 7.2f, true, Mason.Side.None);
            for (int r = 0; r < 4; r++) { c.Box("Wood", x - 2.4f, 0.6f + r * 0.6f, 9.3f, x + 2.4f, 0.66f + r * 0.6f, 9.75f, true, Mason.Side.None); for (int k = 0; k < 9; k++) c.Box(new[] { "Red", "Yellow", "Blue", "Green", "Orange" }[(k + r * 2) % 5], x - 2.2f + k * 0.52f, 0.66f + r * 0.6f, 9.4f, x - 1.9f + k * 0.52f, 0.95f + r * 0.6f, 9.7f, false); }
            c.Done();
            Prop("Table", On(m, V(x - 1f, 0.03f, 3f)), 0f); Prop("Stool", On(m, V(x, 0.03f, 3.2f)), 0f); Prop("Stool", On(m, V(x - 1.9f, 0.03f, 2.7f)), 0f);
            Prop("Vending", On(m, V(x + 2.1f, 0.03f, 4.6f)), Faces(m) + 90f);
            Lamp(On(m, V(x, 3.4f, 4.5f)), new Color(1f, 0.9f, 0.72f), 9f, 1.7f); LightPanel(On(m, V(x, 3.84f, 4.5f)), V(0.5f, 0.06f, 3.2f), Color.white);
        }

        void Courts()
        {
            foreach (int s in new[] { -1, 1 })
            {
                // Walls between the back courts, low enough to climb over; a lane behind them
                foreach (float x in new[] { -45f, -17f, -3f, 34f, 48f }) { var w = new Mason(Geo, "Court wall", V(x, 0.05f, s * 28f), 90f); float g = 1.2f; w.Box("Brick", -8.4f, 0, -0.15f, -g, 1.9f, 0.15f); w.Box("Brick", g, 0, -0.15f, 8.4f, 1.9f, 0.15f); w.Box("Limestone", -8.5f, 1.9f, -0.22f, -g + 0.1f, 2.02f, 0.22f, true, Mason.Side.None); w.Box("Limestone", g - 0.1f, 1.9f, -0.22f, 8.5f, 2.02f, 0.22f, true, Mason.Side.None); NoNav(w.Done()); }
                // The lane's other side
                var b = new Mason(Geo, "Lane houses", V(-1f, 0.05f, s * 40f), s > 0 ? 0f : 180f) { Tone = 0.85f };
                b.Box("Brick", -59f, 0, 0, 59f, 7.4f, 4f); b.Windows(-58f, 58f, 3.6f, 3.4f, 26, 1, 0f, new Mason.Win { Wide = 1.2f, High = 1.6f, Sill = 0.7f, Stone = "BlondSandstone", Frame = "White", Lit = 20 }, s);
                b.Box("Zinc", -59f, 7.4f, -0.2f, 59f, 7.6f, 4f, true, Mason.Side.None);
                for (int i = 0; i < 13; i++) { float x = -55f + i * 9f; b.Box("Limestone", x - 1.55f, 0, -0.1f, x + 1.55f, 2.75f, 0f); b.Flat(new[] { "Green", "Blue", "Rust", "Banner" }[i % 4], x - 1.35f, 0, x + 1.35f, 2.55f, -0.12f); for (int k = 1; k < 6; k++) b.Flat("Black", x - 1.35f, k * 0.42f, x + 1.35f, k * 0.42f + 0.03f, -0.13f); }
                NoNav(b.Done());
                int j = 0;
                foreach (float x in new[] { -52f, -31f, -10f, 5f, 41f, 53f })
                {
                    float z = s * (24f + j % 2 * 6f);
                    // Washing on a line
                    var l = new Mason(Geo, "Washing", V(x, 0.05f, z), 0f) { Grime = 0f };
                    foreach (int e in new[] { -1, 1 }) l.Round("Iron", V(e * 3.2f, 0, 0), 0.07f, 0.06f, 2.3f, 7);
                    l.Beam("White", V(-3.2f, 2.2f, 0), V(3.2f, 2.2f, 0), 0.03f);
                    string[] cloth = { "White", "Banner", "PaintBlue", "Yellow", "Pink", "Green" };
                    for (int k = 0; k < 6; k++) { float a = -2.8f + k * 0.95f, h = 0.6f + (k * 7 + j) % 3 * 0.3f; l.Box(cloth[(k + j) % 6], a, 2.2f - h, -0.015f, a + 0.7f, 2.2f, 0.015f, false, Mason.Side.None); }
                    NoNav(l.Done());
                    // Bins and rubbish
                    for (int k = 0; k < 3; k++) { var t = new Mason(Geo, "Wheelie bin", V(x + 2.6f + k * 0.8f, 0.05f, s * 20.4f), s > 0 ? 180f : 0f); string col = new[] { "Green", "Blue", "Gunmetal" }[k]; t.Hexa(col, V(-0.24f, 0.08f, -0.24f), V(0.24f, 0.08f, -0.24f), V(0.31f, 1f, -0.33f), V(-0.31f, 1f, -0.33f), V(-0.24f, 0.08f, 0.24f), V(0.24f, 0.08f, 0.24f), V(0.31f, 1f, 0.33f), V(-0.31f, 1f, 0.33f)); t.Hexa(col, V(-0.34f, 1f, -0.36f), V(0.34f, 1f, -0.36f), V(0.32f, 1.05f, -0.34f), V(-0.32f, 1.05f, -0.34f), V(-0.34f, 1f, 0.38f), V(0.34f, 1f, 0.38f), V(0.32f, 1.12f, 0.36f), V(-0.32f, 1.12f, 0.36f)); t.Done(); }
                    Prop(j % 2 == 0 ? "Crate" : "Barrel", V(x - 2f, 0.05f, s * 21f), j * 40f); Prop("Bush", V(x - 4f, 0.05f, s * 35f), j * 60f);
                    if (j % 3 == 1) Prop("Bench", V(x, 0.05f, s * 34f), s > 0 ? 180f : 0f);
                    j++;
                }
            }
            // Scaffolding: the way up to the roofs, at the back and on the street
            Scaffold(V(-24f, 0.05f, Front0 + Deep), 180f); Scaffold(V(4f, 0.05f, -Front0 - Deep), 0f); Scaffold(V(46f, 0.15f, -Front0 + 1.0f), 180f);
        }

        /// <summary>Poles and planks up a wall that's at z = 0, front towards -Z. A ladder at every floor.</summary>
        void Scaffold(Vector3 pos, float yaw)
        {
            var m = new Mason(Geo, "Scaffolding", pos, yaw) { Grime = 0f };
            const float W = 5.4f, D = 1.5f, F = 2.6f; const int N = 6;
            float z0 = -1.15f, z1 = z0 - D;
            for (int i = 0; i <= 3; i++) foreach (float z in new[] { z0, z1 }) m.Round("Iron", V(-W + i * W * 2f / 3f, 0, z), 0.045f, 0.045f, N * F + 1f, 6);
            for (int f = 1; f <= N; f++)
            {
                float y = f * F, s = f % 2 == 0 ? 1f : -1f;
                m.Box("Plank", s > 0 ? -W : -W + 1.2f, y - 0.06f, z1, s > 0 ? W - 1.2f : W, y, z0, true, Mason.Side.None);
                foreach (float z in new[] { z0, z1 }) m.Beam("Iron", V(-W, y - 0.1f, z), V(W, y - 0.1f, z), 0.07f);
                m.Beam("Iron", V(-W, y + 0.95f, z1), V(W, y + 0.95f, z1), 0.06f); m.Beam("Iron", V(-W, y + 0.5f, z1), V(W, y + 0.5f, z1), 0.05f);
                m.Beam("Iron", V(-W, y - F, z1), V(-W / 3f, y, z1), 0.05f);
                float lx = s * (W - 0.6f), mid = (z0 + z1) * 0.5f;
                foreach (int e in new[] { -1, 1 }) m.Beam("Yellow", V(lx, y - F, mid + e * 0.28f), V(lx, y + 0.8f, mid + e * 0.28f), 0.06f);
                for (float r = 0.3f; r < F + 0.5f; r += 0.36f) m.Beam("Yellow", V(lx, y - F + r, mid - 0.28f), V(lx, y - F + r, mid + 0.28f), 0.05f);
            }
            m.Done();
        }

        void Bridge()
        {
            // The railway over the street: iron sides, stone feet, the line goes on along both back courts on a stone viaduct
            const float X = 18f, H = 6.6f, W = 3.6f;
            var m = new Mason(Geo, "Railway bridge", V(X, 0, 0), 0f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("Soot", -W - 0.5f, 0, s < 0 ? -44f : 6.6f, W + 0.5f, H - 0.9f, s < 0 ? -6.6f : 44f, true, Mason.Side.Bottom);
                m.Box("BlondSandstone", -W - 0.7f, H - 0.9f, s < 0 ? -44f : 6.5f, W + 0.7f, H, s < 0 ? -6.5f : 44f, true, Mason.Side.None);
                // (the wall is open where the steps arrive)
                foreach (int e in new[] { -1, 1 })
                    foreach (var r in s > 0 ? new[] { new Vector2(6.6f, 44f) } : new[] { new Vector2(6.6f, 23f), new Vector2(25f, 44f) })
                        m.Box("Soot", s * (W + 0.45f) - 0.25f, H, e < 0 ? -r.y : r.x, s * (W + 0.45f) + 0.25f, H + 0.95f, e < 0 ? -r.x : r.y);
                m.Box("Trim", s * (W + 0.4f) - 0.12f, H - 1.3f, -6.8f, s * (W + 0.4f) + 0.12f, H + 1.2f, 6.8f, true, Mason.Side.None);
                for (int i = 0; i < 12; i++) m.Box("Trim", s * (W + 0.55f) - 0.14f, H - 1.3f, -6.6f + i * 1.16f, s * (W + 0.55f) + 0.14f, H + 1.2f, -6.45f + i * 1.16f, true, Mason.Side.None);
                m.Box("Trim", s * (W + 0.45f) - 0.3f, H + 1.2f, -6.8f, s * (W + 0.45f) + 0.3f, H + 1.32f, 6.8f, true, Mason.Side.None);
                m.Box("Rail", s * 0.75f - 0.05f, H + 0.1f, -44f, s * 0.75f + 0.05f, H + 0.26f, 44f, true, Mason.Side.Bottom);
                // Steps up to the line from the back courts
                m.Turn = Quaternion.Euler(0, 90f, 0);
                m.At = V(-W - 0.7f - 8f, 0.05f, s * 24f); m.Stairs("Concrete", -0.9f, 0.9f, Vector3.zero, 8f, H - 0.05f, 24); m.At = Vector3.zero; m.Turn = Quaternion.identity;
            }
            m.Box("Trim", -W, H - 0.5f, -6.8f, W, H, 6.8f, true, Mason.Side.None);
            m.Box("Gravel", -W, H, -44f, W, H + 0.06f, 44f, true, Mason.Side.Bottom);
            for (int i = 0; i < 58; i++) m.Box("Wood", -1.35f, H + 0.05f, -43.6f + i * 1.52f, 1.35f, H + 0.13f, -43.3f + i * 1.52f, false);
            m.Done();
            Sign("PEOPLE MAKE A MESS", V(X - W - 0.75f, H - 0.1f, 0), -90f, 0.8f, Color.white);
            Sign("LOW BRIDGE  14'-6\"", V(X + W + 0.75f, H - 0.1f, 0), 90f, 0.7f, new Color(1f, 0.85f, 0.3f));
            Lamp(V(X, 4.4f, 0), new Color(1f, 0.85f, 0.6f), 9f, 0.9f);
        }

        void Brewery()
        {
            Box("Yard", V(58f, -0.4f, -44f), V(82f, 0.03f, 44f), "Concrete");
            var b = new Mason(Geo, "Brewery", V(82f, 0, 0), 90f);
            b.Box("Brick", -22f, 0, 0, 22f, 12f, 6f); b.Windows(-20f, 20f, 1.2f, 5.2f, 12, 2, 0f, new Mason.Win { Wide = 2f, High = 3.4f, Sill = 0.5f, Frame = "White", Stone = "BlondSandstone", Lit = 40, Bars = true }, 5);
            b.Box("BlondSandstone", -22.3f, 12f, -0.4f, 22.3f, 12.8f, 6f, true, Mason.Side.None);
            b.Round("Brick", V(12f, 0, 3f), 1.8f, 1.2f, 32f, 14); b.Round("BlondSandstone", V(12f, 32f, 3f), 1.5f, 1.4f, 0.8f, 14);
            SignOn(b, "BIG NOSE BREWERY", V(-4f, 13.9f, -0.35f), 2f, Ink("#E6C04A"));
            b.Box("Curtain", -15f, 12.8f, -0.25f, 7f, 15f, 0f, true, Mason.Side.None);
            b.Done();
            for (int i = 0; i < 6; i++)
            {
                var t = new Mason(Geo, "Tank", V(64f + i % 2 * 6.4f, 0, i < 2 ? 17f : i < 4 ? 24f : 31f), 0f);
                foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) t.Beam("Iron", V(a * 1.5f, 0, c * 1.5f), V(a * 1.5f, 2f, c * 1.5f), 0.24f);
                t.Round("Metal", V(0, 1.2f, 0), 0.4f, 2.2f, 0.9f, 14, true, false); t.Round("Metal", V(0, 2.1f, 0), 2.2f, 2.2f, 6.6f, 14); t.Round("Metal", V(0, 8.7f, 0), 2.2f, 0.5f, 0.8f, 14);
                foreach (float y in new[] { 3.6f, 6.6f }) t.Round("Iron", V(0, y, 0), 2.26f, 2.26f, 0.14f, 14);
                foreach (int e in new[] { -1, 1 }) t.Beam("Yellow", V(e * 0.26f, 0.2f, -2.42f), V(e * 0.26f, 9.4f, -2.42f), 0.07f);
                for (float y = 0.5f; y < 9.2f; y += 0.4f) t.Beam("Yellow", V(-0.26f, y, -2.42f), V(0.26f, y, -2.42f), 0.05f);
                t.Done();
            }
            Box("TankBridge", V(63.4f, 8.6f, 16.5f), V(64.6f, 8.75f, 31.5f), "Metal"); Box("TankBridge", V(64f, 8.6f, 23.4f), V(70.4f, 8.75f, 24.6f), "Metal");
            for (int i = 0; i < 14; i++) Prop("Barrel", V(61f + i % 5 * 0.95f, 0.03f + (i > 9 ? 0.92f : 0f), -9f - i / 5 % 2 * 0.95f), i * 25f);
            for (int i = 0; i < 5; i++) Prop("Crate", V(72f + i * 1.4f, 0.03f, -11.5f), i * 31f);
            ParkedCar(V(66f, 0.03f, 9f), 90f, new Color(0.85f, 0.85f, 0.82f));
        }

        static float Hill(float x, float z)
        {
            // The hill with the graves: steep where it meets the street, and a path winds up
            float d = Mathf.Sqrt((x + 82f) * (x + 82f) * 1.1f + z * z * 0.45f);
            float h = 9.2f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(3.5f, 24f, d));
            return h + 0.25f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f) * Mathf.InverseLerp(-60f, -64f, x);
        }

        void Necropolis()
        {
            Land((x, z) => Hill(x, z), -106, -60, -46, 46, 1.6f, "Grass", (x, z) => 0.72f + 0.2f * Mathf.PerlinNoise(x * 0.13f, z * 0.13f));
            var rng = new System.Random(8);
            for (int i = 0; i < 64; i++)
            {
                float x = -64f - (float)rng.NextDouble() * 32f, z = -38f + (float)rng.NextDouble() * 76f;
                if (Mathf.Abs(z) < 3f && x > -70f || (x + 82f) * (x + 82f) + z * z < 22f) continue;
                Grave(V(x, Hill(x, z) - 0.15f, z), rng.Next(360), rng.Next(5), i);
            }
            // The tall column on top
            var m = new Mason(Geo, "Monument", V(-82f, Hill(-82f, 0) - 0.1f, 0), 0f);
            for (int i = 0; i < 3; i++) m.Box("Soot", -2f + i * 0.4f, i * 0.4f, -2f + i * 0.4f, 2f - i * 0.4f, i * 0.4f + 0.4f, 2f - i * 0.4f);
            m.Box("BlondSandstone", -0.95f, 1.2f, -0.95f, 0.95f, 3.2f, 0.95f); m.Round("BlondSandstone", V(0, 3.2f, 0), 0.6f, 0.48f, 9f, 14); m.Box("BlondSandstone", -0.8f, 12.2f, -0.8f, 0.8f, 12.6f, 0.8f, true, Mason.Side.None);
            NoNav(m.Done());
            Prop("Statue", V(-82f, Hill(-82f, 0) + 12.5f, 0), 90f);
            // Gate and wall towards the street
            var g = new Mason(Geo, "Gate", V(-60.5f, 0, 0), -90f);
            foreach (int s in new[] { -1, 1 })
            {
                g.Box("Soot", s < 0 ? -44f : 3f, -0.5f, 0, s < 0 ? -3f : 44f, 1.3f, 0.5f, true, Mason.Side.None); Railing(g, "Black", V(s * 3.4f, 1.3f, 0.25f), V(s * 43.6f, 1.3f, 0.25f), 1.3f, 0.5f, 0.05f);
                g.Box("BlondSandstone", s * 2.9f - 0.5f, 0, -0.25f, s * 2.9f + 0.5f, 3.8f, 0.75f); g.Round("BlondSandstone", V(s * 2.9f, 3.8f, 0.25f), 0.62f, 0f, 0.9f, 8);
            }
            NoNav(g.Done());
            for (int i = 0; i < 14; i++) { float z = -40f + i * 6.1f, x = -95f + i % 3 * 3f; Prop("Tree", V(x, Hill(x, z) - 0.1f, z), i * 71f).transform.localScale = Vector3.one * 1.5f; }
        }

        void Grave(Vector3 at, float yaw, int kind, int seed)
        {
            var m = new Mason(Geo, "Grave", at, 60f + yaw % 60f) { Tone = 0.75f + seed % 5 * 0.06f };
            string s = seed % 3 == 0 ? "Soot" : seed % 3 == 1 ? "Limestone" : "BlondSandstone";
            m.Turn = Quaternion.Euler(seed % 7 - 3f, 0, seed % 5 - 2f);
            m.Box(s, -0.55f, 0, -0.25f, 0.55f, 0.35f, 0.25f);
            if (kind < 2) { m.Box(s, -0.4f, 0.3f, -0.1f, 0.4f, 1.3f, 0.1f); m.Hexa(s, V(-0.4f, 1.3f, -0.1f), V(0.4f, 1.3f, -0.1f), V(0.18f, 1.55f, -0.1f), V(-0.18f, 1.55f, -0.1f), V(-0.4f, 1.3f, 0.1f), V(0.4f, 1.3f, 0.1f), V(0.18f, 1.55f, 0.1f), V(-0.18f, 1.55f, 0.1f)); }
            else if (kind == 2) { m.Box(s, -0.11f, 0.3f, -0.1f, 0.11f, 2f, 0.1f); m.Box(s, -0.48f, 1.3f, -0.09f, 0.48f, 1.52f, 0.09f, true, Mason.Side.None); }
            else if (kind == 3) { m.Hexa(s, V(-0.3f, 0.35f, -0.3f), V(0.3f, 0.35f, -0.3f), V(0.16f, 2.9f, -0.16f), V(-0.16f, 2.9f, -0.16f), V(-0.3f, 0.35f, 0.3f), V(0.3f, 0.35f, 0.3f), V(0.16f, 2.9f, 0.16f), V(-0.16f, 2.9f, 0.16f)); m.Round(s, V(0, 2.9f, 0), 0.23f, 0f, 0.35f, 4); }
            else { m.Box(s, -0.8f, 0, -1.2f, 0.8f, 0.7f, 1.2f); m.Box(s, -0.9f, 0.7f, -1.3f, 0.9f, 0.85f, 1.3f, true, Mason.Side.None); }
            NoNav(m.Done());
        }

        void Bits()
        {
            // The duke himself on his horse... well, a monkey, with a traffic cone on his head as it should be
            var p = new Mason(Geo, "Plinth", V(-33f, 0.15f, 7.6f), 0f);
            p.Box("Soot", -0.9f, 0, -0.9f, 0.9f, 0.4f, 0.9f); p.Box("BlondSandstone", -0.7f, 0.4f, -0.7f, 0.7f, 2.2f, 0.7f); p.Box("Soot", -0.85f, 2.2f, -0.85f, 0.85f, 2.4f, 0.85f, true, Mason.Side.None);
            SignOn(p, "THE DUKE", V(0, 1.4f, -0.72f), 0.3f, Ink("#2A2320"));
            p.Done();
            var st = Prop("Statue", V(-33f, 2.55f, 7.6f), 180f);
            float hat = 0f;
            foreach (var r in st.GetComponentsInChildren<Renderer>()) hat = Mathf.Max(hat, r.bounds.max.y);
            Prop("Cone", V(-33f, hat - 0.12f, 7.6f), 0f);
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 6; i++)
                {
                    float x = -50f + i * 19f + (s > 0 ? 8f : 0f);
                    if (Mathf.Abs(x - 18f) < 6f) continue;
                    StreetLight(V(x, 0.15f, s * 6.1f), s > 0 ? 180f : 0f, new Color(1f, 0.85f, 0.6f), 9f, 0.6f);
                }
            // A bus stop, cars at the kerb, a phone box
            var u = new Mason(Geo, "Bus stop", V(6f, 0.15f, -7.4f), 180f) { Grime = 0f };
            u.Box("Gunmetal", -2.2f, 2.4f, -0.7f, 2.2f, 2.52f, 0.9f, true, Mason.Side.None); foreach (int s in new[] { -1, 1 }) u.Beam("Gunmetal", V(s * 2.1f, 0, 0.8f), V(s * 2.1f, 2.4f, 0.8f), 0.09f);
            u.Box("Glass", -2.1f, 0.3f, 0.78f, 2.1f, 2.3f, 0.82f, true, Mason.Side.None); u.Box("Red", -1.6f, 0.5f, 0.35f, 1.6f, 0.56f, 0.72f, true, Mason.Side.None); foreach (int s in new[] { -1, 1 }) u.Beam("Gunmetal", V(s * 1.3f, 0, 0.55f), V(s * 1.3f, 0.5f, 0.55f), 0.07f);
            SignOn(u, "BUS: NEVER", V(0, 2.46f, -0.72f), 0.2f, Color.white);
            u.Done();
            var h = new Mason(Geo, "Phone box", V(-19f, 0.15f, -6.4f), 0f) { Grime = 0f };
            h.Box("Red", -0.48f, 0, -0.48f, 0.48f, 0.12f, 0.48f); h.Box("Red", -0.5f, 2.2f, -0.5f, 0.5f, 2.5f, 0.5f, true, Mason.Side.None); h.Box("Red", -0.42f, 2.5f, -0.42f, 0.42f, 2.6f, 0.42f);
            foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) h.Box("Red", a * 0.43f - 0.05f, 0.1f, c * 0.43f - 0.05f, a * 0.43f + 0.05f, 2.2f, c * 0.43f + 0.05f);
            for (int k = 0; k < 3; k++) { h.Turn = Quaternion.Euler(0, k * 90f + 90f, 0); h.Box("Glass", -0.4f, 0.3f, -0.45f, 0.4f, 2.2f, -0.43f, true, Mason.Side.None); for (int r = 0; r < 6; r++) h.Box("Red", -0.4f, 0.3f + r * 0.34f, -0.46f, 0.4f, 0.34f + r * 0.34f, -0.42f, false, Mason.Side.None); }
            h.Turn = Quaternion.identity; h.Box("Black", -0.2f, 1.1f, 0.25f, 0.2f, 1.6f, 0.4f, true, Mason.Side.None);
            SignOn(h, "PHONE", V(0, 2.35f, -0.52f), 0.17f, Color.white);
            h.Done();
            Color[] cars = { new Color(0.1f, 0.1f, 0.12f), new Color(0.6f, 0.62f, 0.66f), new Color(0.45f, 0.06f, 0.08f), new Color(0.12f, 0.2f, 0.4f), new Color(0.85f, 0.85f, 0.83f) };
            int n = 0;
            foreach (var c in new[] { V(-46f, 0, 4.2f), V(-28f, 0, -4.2f), V(-12f, 0, 4.2f), V(28f, 0, 4.2f), V(38f, 0, -4.2f), V(10f, 0, -4.2f) }) ParkedCar(c, c.z > 0 ? 90f : -90f, cars[n++ % 5]);
            foreach (var c in new[] { V(-40f, 0.15f, 7f), V(12f, 0.15f, 7f), V(30f, 0.15f, -7f), V(52f, 0.15f, 7f) }) Prop("Barrel", c, 0f);
            Prop("Mailbox", V(-2f, 0.15f, 7.8f), 180f); foreach (var c in new[] { V(44f, 0, -2f), V(48f, 0, -2.4f), V(41.6f, 0, -2.8f) }) Prop("Cone", c, 0f);
        }
    }
}
