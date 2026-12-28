using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Duke Street in Glasgow, the main bit: from Lidel and the roadworks in the west, past the gardens of Annfield Place and the long rows of
    /// sandstone tenements with their shops, to the station, Dunia and the scrap yard in the east. Shorter than the real one and the names are a
    /// little different, but everything's in the right order. West is -X, north is +Z.
    /// </summary>
    public partial class GlasgowMap : CityMap
    {
        const float Road = 6.3f, Front0 = 10f, Deep = 10f, Floor = 3.3f, G = 3.8f, Cut = 2.6f, Rows = 34.5f, Back = 40.5f;
        const float West = -118f, East = 317f, Jn = 100f, St = 122f, Dn = 139f; // how far the big junction, the station and Dunia moved when the street got its true length

        // ------------------------------------------------------------ shops

        enum Look { Glass, Shut, Lit, Open, Pub, Awn }
        struct Shop { public string Name, Paint, Body; public char Font; public Color Ink; public Look Look; }
        static Shop S(string name, string paint, string ink = "#FFFFFF", Look look = Look.Glass, string body = null) => new Shop { Name = name, Paint = paint, Body = body ?? paint, Ink = Ink(ink), Look = look };

        protected override void BuildGeometry()
        {
            Id = "glasgow";
            Sky = new Color(0.5f, 0.66f, 0.84f);
            Horizon = new Color(0.83f, 0.86f, 0.89f);
            Ambient = new Color(0.72f, 0.73f, 0.76f);
            SunColor = new Color(1f, 0.97f, 0.92f);
            SunIntensity = 0.85f;
            SunAngles = new Vector3(44f, -28f, 0);
            Clouds = 0.95f;
            Fog = true; FogColor = new Color(0.79f, 0.83f, 0.87f); FogStart = 50f; FogEnd = 165f;
            Far = 172f;
            RoamDetail = 0.18f;

            Ground();
            Lines();
            North();
            South();
            LidelPark();
            Gardens();
            Station();
            Dunia();
            Roadworks();
            Traffic();
            Bits();

            Spawn = new Pose(V(38f, 0.2f, -8f), Quaternion.Euler(0, 285f, 0));
            foreach (float x in new[] { -28f, -4f, 14f, 50f, 72f, 96f, 118f }) RunnerSpawns.Add(V(x, 0.2f, x % 4 == 0 ? -8f : 8f));
            RunnerSpawns.Add(V(52f, 0.1f, 27f)); RunnerSpawns.Add(V(150f, 0.2f, 8f)); RunnerSpawns.Add(V(196f, 0.2f, -8f)); RunnerSpawns.Add(V(44f, 0.1f, -27f)); RunnerSpawns.Add(V(-66f, 0.2f, 8f));
            MonsterSpawns.Add(V(30f, 0.1f, 37f)); MonsterSpawns.Add(V(142f, 0.2f, -8f)); MonsterSpawns.Add(V(248f, 0.2f, 8f)); MonsterSpawns.Add(V(-76f, 0.1f, -30f)); MonsterSpawns.Add(V(62f, 0.1f, -37f));
            HillSpots.Add(V(62f, 0.1f, 0)); HillSpots.Add(V(-38f, 0.2f, 15f)); HillSpots.Add(V(-98f, 1.6f, 22f)); HillSpots.Add(V(129f + St, -3.9f, 40f));
            foreach (var p in new[] { V(129f + St, -3.9f, 46f), V(303f, 0.1f, -16f), V(-110f, 1.7f, 34f), V(52f, 0.1f, 30f), V(38f, 0.2f, 15f), V(8f, 0.1f, -28f), V(80f, 0.1f, 37f), V(-40f, 0.2f, 24f), V(158f, 0.2f, 13f), V(-58f, 0.1f, -28f) }) ItemSpots.Add(p);
            Fence(West, East, -46, 62, -9, 70);
            Centre = V(40f, 0, 0);
            Leave(SpawnItem.Escooter, V(43f, 0.2f, -8f), 90f);
            Leave(SpawnItem.Ebike, V(24.5f, 0.2f, 8f), 90f);
            Leave(SpawnItem.Skateboard, V(60f, 0.2f, 8.4f), 0f);
        }

        // ------------------------------------------------------------ the ground

        void Ground()
        {
            Box("Road", V(West - 40f, -0.4f, -Road), V(East + 40f, 0f, Road), "Asphalt");
            // Everything behind the houses is one big yard with the side streets in it; the station has its own hole.
            Box("Yard", V(West, -0.4f, -46f), V(East, 0f, -Road), "Asphalt");
            Box("Yard", V(West, -0.4f, Road), V(124f + St, 0f, 62f), "Asphalt");
            Box("Yard", V(150f + St, -0.4f, Road), V(East, 0f, 62f), "Asphalt");
            Box("Yard", V(124f + St, -0.4f, Road), V(150f + St, 0f, 12.5f), "Asphalt");
            float[] n = { West, -60f, -52f, -24f, -16f, -2f, 6f, 48f, 56f, 126f, 134f, 176f, 184f, 212f, 224f, 272f, 278f, East };
            float[] s = { West, -80f, -72f, -14f, -6f, 22f, 30f, 58f, 66f, 94f, 102f, 130f, 138f, 166f, 174f, 223f, 231f, 259f, 267f, 300f, 306f, East };
            for (int i = 0; i < n.Length; i += 2) Pavement(n[i], n[i + 1], 1, i > 0, i + 2 < n.Length);
            for (int i = 0; i < s.Length; i += 2) Pavement(s[i], s[i + 1], -1, i > 0, i + 2 < s.Length);
        }

        /// <summary>The pavement along a block, and round its corners into the side streets.</summary>
        void Pavement(float x0, float x1, int side, bool west, bool east)
        {
            float a = Road, b = Front0 + 0.4f, w = west ? 1.7f : 0f, e = east ? 1.7f : 0f, far = side > 0 && x0 > 215f ? 12.5f : Rows;
            Slab(x0 - w, x1 + e, a, b, side);
            if (far < 20f) return;
            if (west) Slab(x0 - w, x0 + 0.1f, b, far, side);
            if (east) Slab(x1 - 0.1f, x1 + e, b, far, side);
        }
        void Slab(float x0, float x1, float z0, float z1, int side)
        {
            float a = side > 0 ? z0 : -z1, b = side > 0 ? z1 : -z0;
            Box("Pavement", V(x0, -0.2f, a), V(x1, 0.13f, b), "Sidewalk");
            // The kerb stones
            if (z0 < 7f) Box("Kerb", V(x0, -0.2f, side > 0 ? z0 - 0.02f : -z0 - 0.18f), V(x1, 0.145f, side > 0 ? z0 + 0.18f : -z0 + 0.02f), "Kerb");
        }

        void Dash(Mason m, string mat, float x0, float x1, float z, float dash, float gap, float w = 0.07f)
        {
            for (float x = x0; x < x1; x += dash + gap) m.Quad(mat, V(x, 0, z - w), V(x, 0, z + w), V(Mathf.Min(x + dash, x1), 0, z + w), V(Mathf.Min(x + dash, x1), 0, z - w), false);
        }

        void Lines()
        {
            var m = new Mason(Geo, "Road lines", V(0, 0.012f, 0), 0f) { Grime = 0f };
            Dash(m, "LineWhite", -78f, 111f + Jn, 0f, 2f, 3f); Dash(m, "LineWhite", 126f + Jn, East + 30f, 0f, 2f, 3f);
            foreach (int s in new[] { -1, 1 })
            {
                Dash(m, "LineWhite", -50f, 110f + Jn, s * 3.9f, 0.5f, 5.2f, 0.05f);
                float[] gaps = s > 0 ? new[] { -88f, -61f, -50f, -25f, -15f, -3f, 7f, 47f, 57f, 125f, 135f, 175f, 185f, 211f, 226f, 270f } : new[] { -70f, -16f, -4f, 20f, 32f, 56f, 68f, 92f, 104f, 128f, 140f, 164f, 176f, 221f, 233f, 257f, 269f, 298f };
                for (int i = 0; i < gaps.Length; i += 2) foreach (float z in new[] { Road - 0.55f, Road - 0.3f }) { m.Quad("LineYellow", V(gaps[i], 0, s * z - 0.045f), V(gaps[i], 0, s * z + 0.045f), V(gaps[i + 1], 0, s * z + 0.045f), V(gaps[i + 1], 0, s * z - 0.045f), false); if (i == 2 || i == 6) break; }
            }
            // The yellow box at Cumbernauld Road
            float x0 = 111f + Jn, x1 = 125f + Jn, z0 = -5.6f, z1 = 5.6f;
            Strip(m, "LineYellow", V(x0, 0, z0), V(x1, 0, z0)); Strip(m, "LineYellow", V(x0, 0, z1), V(x1, 0, z1)); Strip(m, "LineYellow", V(x0, 0, z0), V(x0, 0, z1)); Strip(m, "LineYellow", V(x1, 0, z0), V(x1, 0, z1));
            for (int i = 1; i < 9; i++)
                foreach (int d in new[] { -1, 1 })
                {
                    float u = x0 + i * 2.8f, a = Mathf.Max(x0, u - 11.2f), b = Mathf.Min(x1, u);
                    float za = z0 + (u - a), zb = z0 + (u - b);
                    if (b > a) Strip(m, "LineYellow", V(a, 0, d * za), V(b, 0, d * zb));
                }
            // Zigzags before the crossing, the bus stops
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 8; i++) { if (i == 3 || i == 4) continue; float x = -15f + i * 2.4f; Strip(m, "LineWhite", V(x, 0, s * (i % 2 == 0 ? 5.6f : 4.9f)), V(x + 2.4f, 0, s * (i % 2 == 0 ? 4.9f : 5.6f))); Strip(m, "LineWhite", V(x, 0, i % 2 == 0 ? 0.35f : -0.35f), V(x + 2.4f, 0, i % 2 == 0 ? -0.35f : 0.35f)); }
                Strip(m, "LineWhite", V(-8.4f, 0, s * 0.3f), V(-8.4f, 0, s * 5.7f), 0.12f); Strip(m, "LineWhite", V(-4.6f, 0, s * 0.3f), V(-4.6f, 0, s * 5.7f), 0.12f);
            }
            foreach (var b in new[] { V(82f, 0, 3.7f), V(-38f, 0, -3.7f), V(72f, 0, -3.7f), V(144f, 0, -3.7f), V(188f, 0, 3.7f) })
            {
                float k = b.z > 0 ? 1f : -1f;
                Dash(m, "LineYellow", b.x, b.x + 13f, b.z, 1f, 0.8f, 0.08f); Strip(m, "Red", V(b.x, 0, b.z + k * 0.3f), V(b.x + 1.5f, 0, b.z + k * 0.3f), 0.2f); Strip(m, "LineYellow", V(b.x + 13f, 0, b.z), V(b.x + 13f, 0, k * 5.9f), 0.09f); Strip(m, "LineYellow", V(b.x, 0, b.z), V(b.x, 0, k * 5.9f), 0.09f);
                Written(m, "BUS", V(b.x + 5.2f, 0, b.z + k * 1.15f), k > 0 ? 180f : 0f); Written(m, "STOP", V(b.x + 8.8f, 0, b.z + k * 1.15f), k > 0 ? 180f : 0f);
            }
            // Where the side streets give way
            foreach (float x in new[] { -56f, -20f, 2f, 52f, 130f, 180f, 275f }) Dash(m, "LineWhite", x - 2.2f, x + 2.2f, Road + 0.15f, 0.6f, 0.3f, 0.1f);
            foreach (float x in new[] { -76f, -10f, 26f, 62f, 98f, 134f, 170f, 227f, 263f, 303f }) Dash(m, "LineWhite", x - 2.2f, x + 2.2f, -Road - 0.15f, 0.6f, 0.3f, 0.1f);
            m.Done();
        }

        static void Strip(Mason m, string mat, Vector3 a, Vector3 b, float w = 0.07f)
        {
            Vector3 r = Vector3.Cross(Vector3.up, (b - a).normalized) * w;
            m.Quad(mat, a - r, b - r, b + r, a + r, false);
        }

        // Letters on the road, five squares high.
        void Written(Mason m, string text, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            float x = -text.Length * 0.42f;
            foreach (char c in text)
            {
                string g = c == 'B' ? "##.|#.#|##.|#.#|##." : c == 'U' ? "#.#|#.#|#.#|#.#|###" : c == 'S' ? "###|#..|###|..#|###" : c == 'T' ? "###|.#.|.#.|.#.|.#." : c == 'O' ? "###|#.#|#.#|#.#|###" : "###|#.#|###|#..|#..";
                var rows = g.Split('|');
                for (int r = 0; r < 5; r++)
                    for (int k = 0; k < 3; k++)
                    {
                        if (rows[r][k] != '#') continue;
                        Vector3 p = V(x + k * 0.23f, 0, (2 - r) * 0.42f);
                        m.Quad("LineYellow", at + q * (p + V(-0.12f, 0, -0.21f)), at + q * (p + V(-0.12f, 0, 0.21f)), at + q * (p + V(0.12f, 0, 0.21f)), at + q * (p + V(0.12f, 0, -0.21f)), false);
                    }
                x += 0.86f;
            }
        }

        // ------------------------------------------------------------ tenements

        /// <summary>A shop front on the wall z = 0, a name over it, a door on one side.</summary>
        void ShopFront(Mason m, float x0, float x1, Shop s, int seed)
        {
            const float top = 2.72f, up = 3.52f;
            float w = x1 - x0;
            string b = s.Body;
            m.Box(b, x0, 0, -0.16f, x0 + 0.2f, top, 0.02f); m.Box(b, x1 - 0.2f, 0, -0.16f, x1, top, 0.02f);
            m.Hexa(s.Paint, V(x0, top, -0.2f), V(x1, top, -0.2f), V(x1, up, -0.34f), V(x0, up, -0.34f), V(x0, top, 0.02f), V(x1, top, 0.02f), V(x1, up, 0.02f), V(x0, up, 0.02f), true, Mason.Side.Back);
            m.Box("Soot", x0 - 0.02f, up, -0.46f, x1 + 0.02f, up + 0.2f, 0.02f, true, Mason.Side.Back);
            float dw = s.Look == Look.Open ? 1.7f : 1f, da = s.Look == Look.Open ? (x0 + x1 - dw) * 0.5f : seed % 2 == 0 ? x0 + 0.2f : x1 - 0.2f - dw, db = da + dw;
            string glass = s.Look == Look.Lit ? "NightGlow" : "Pane";
            if (s.Look == Look.Shut)
            {
                m.Box("Zinc", x0 + 0.2f, 0, -0.08f, x1 - 0.2f, top, 0.02f, true, Mason.Side.Back | Mason.Side.Bottom);
                for (int i = 1; i < 9; i++) m.Flat("Gunmetal", x0 + 0.2f, i * 0.3f, x1 - 0.2f, i * 0.3f + 0.035f, -0.09f);
            }
            else
            {
                foreach (int e in new[] { -1, 1 })
                {
                    float a = e < 0 ? x0 + 0.2f : db, c = e < 0 ? da : x1 - 0.2f;
                    if (c - a < 0.3f) continue;
                    float sill = s.Look == Look.Pub ? 0.95f : 0.45f;
                    m.Box(b, a, 0, -0.13f, c, sill, 0.02f, true, Mason.Side.Back | Mason.Side.Bottom);
                    if (s.Look == Look.Open) { m.Box("Glass", a, sill, -0.05f, c, top, -0.01f, true, Mason.Side.None); m.Box(b, a, sill, -0.09f, a + 0.07f, top, 0.03f, false); m.Box(b, c - 0.07f, sill, -0.09f, c, top, 0.03f, false); continue; }
                    m.Flat(glass, a, sill, c, top, -0.03f, true);
                    int panes = Mathf.Max(1, Mathf.RoundToInt((c - a) / (s.Look == Look.Pub ? 0.55f : 1.5f)));
                    for (int i = 0; i <= panes; i++) { float x = Mathf.Lerp(a + 0.03f, c - 0.03f, (float)i / panes); m.Flat(s.Look == Look.Pub ? "White" : b, x - 0.035f, sill, x + 0.035f, top, -0.06f); }
                    if (s.Look == Look.Pub) for (int i = 1; i < 4; i++) { float y = Mathf.Lerp(sill, top, i / 4f); m.Flat("White", a, y - 0.03f, c, y + 0.03f, -0.055f); }
                    else
                    {
                        // Things in the window
                        string[] bill = { "White", "Yellow", "Red", "PaneBlue", "Orange", "Pink", "Green" };
                        for (int i = 0; i < 3; i++) { int d = (seed * 7 + i * 5) % 11; if (d > 7) continue; float x = Mathf.Lerp(a + 0.1f, c - 0.75f, (d % 4) / 3f), y = sill + 0.1f + d % 3 * 0.42f; if (c - a > 0.95f) m.Flat(bill[(seed + i * 3) % 7], x, y, x + 0.42f + d % 2 * 0.2f, y + 0.45f + d % 3 * 0.12f, -0.04f); }
                    }
                }
                if (s.Look != Look.Open)
                {
                    m.Box(b, da, 0, -0.04f, db, top, 0.02f, true, Mason.Side.Back | Mason.Side.Bottom);
                    m.Flat(glass, da + 0.14f, s.Look == Look.Pub ? 1.2f : 0.3f, db - 0.14f, 2.1f, -0.055f); m.Flat(glass, da + 0.1f, 2.22f, db - 0.1f, top - 0.08f, -0.055f);
                }
            }
            if (s.Look == Look.Awn || s.Name == "COYA'S CAFE") Awning(m, x0 + 0.1f, x1 - 0.1f, top + 0.05f, 1.4f, s.Paint, s.Paint);
            if (string.IsNullOrEmpty(s.Name)) return;
            float size = Mathf.Min(0.62f, (w - 0.45f) / Mathf.Max(3, s.Name.Length) * 1.34f);
            if (s.Font != 0) { Letters(m, s, V((x0 + x1) * 0.5f, (top + up) * 0.5f, -0.355f), w - 0.35f, 0.6f); return; }
            SignOn(m, s.Name, V((x0 + x1) * 0.5f, (top + up) * 0.5f, -0.36f), size, s.Ink);
        }

        // ---- the pieces from Blender (tools/blender/make_glasgow.py): the wall itself, with real holes in it

        static readonly Dictionary<string, Dictionary<string, Material>> Stones = new Dictionary<string, Dictionary<string, Material>>();
        /// <summary>A piece of a house at a place on this Mason, in the stone of the house.</summary>
        GameObject Bit(Mason m, string model, Vector3 at, string stone, float wide = 1f, float high = 1f, float yaw = 0f)
        {
            Dictionary<string, Material> paint = null;
            if (stone != "BlondSandstone" && !Stones.TryGetValue(stone, out paint)) Stones[stone] = paint = new Dictionary<string, Material> { { "BlondSandstone", Palette.ModelMat(stone) } };
            var h = new GameObject(model);
            h.transform.SetParent(Geo, false);
            h.transform.localPosition = On(m, at); h.transform.localRotation = Quaternion.Euler(0, Faces(m) + yaw, 0);
            Make.Model(model, h.transform, paint);
            var shell = Shapes.Shell(model, h.transform);
            if (shell != null) h.AddComponent<MeshCollider>().sharedMesh = shell;
            h.transform.localScale = new Vector3(wide, high, 1f);
            NoNav(h);
            return h;
        }

        /// <summary>Three floors of wall over the shops. One letter for every row of windows: 1 = one, 2 = a pair, 0 = walled up, B = a bay that sticks out. The wall is at z = 0.</summary>
        void Upper(Mason m, string stone, float x0, float x1, string rows, int seed)
        {
            float w = x1 - x0, sum = 0f;
            foreach (char c in rows) sum += Wide(c);
            while (sum * 1.17f < w) { rows = rows.Insert(rows.Length / 2, "1"); sum += Wide('1'); }
            float k = w / sum, x = x0;
            for (int i = 0; i < rows.Length; i++)
            {
                float mine = Wide(rows[i]) * k;
                string model = rows[i] == '2' ? "TenTwo" : rows[i] == '0' ? "TenBlind" : rows[i] == 'B' ? "TenBay" : (seed + i) % 2 == 0 ? "TenOne" : "TenOneB";
                Bit(m, model, V(x + mine * 0.5f, G, 0), stone, k);
                // Here and there a blind that's half down
                for (int f = 0; f < 3 && rows[i] == '1'; f++) if ((seed * 5 + i * 3 + f * 7) % 4 == 0) { float mid = x + mine * 0.5f, y = G + f * Floor + 2.7f; m.Flat("Limestone", mid - 0.44f * k, y - 0.5f - (seed + f) % 3 * 0.3f, mid + 0.44f * k, y, 0.19f, true); }
                x += mine;
            }
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 7f));
            for (int i = 0; i < n; i++) Bit(m, "TenCornice", V(x0 + w * (i + 0.5f) / n, G + 10.25f, 0), stone, w / n / 7f);
        }
        static float Wide(char c) => c == '2' ? 3.2f : c == '0' ? 2f : c == 'B' ? 3.8f : 2.4f;

        /// <summary>A piece of wall from the ground up with its corner cut off: x from a to the corner on side s.</summary>
        static void Cornered(Mason m, string mat, float a, int s, float y0, float y1, float inside = 0f)
        {
            float k = s * (7f - Cut), e = s * 7f;
            if (Mathf.Abs(k - a) > 0.05f) m.Box(mat, Mathf.Min(a, k), y0, inside, Mathf.Max(a, k), y1, Deep, true, Mason.Side.Bottom);
            m.Box(mat, Mathf.Min(k, e - s * inside), y0, Cut, Mathf.Max(k, e - s * inside), y1, Deep, true, Mason.Side.Bottom);
            Vector3 p = V(k, y0, 0), q = V(e, y0, Cut), i = V(k, y1, Cut), h = Vector3.up * (y1 - y0);
            if (s > 0) { m.Quad(mat, p, p + h, q + h, q); m.Tri(mat, p + h, i, q + h); } else { m.Quad(mat, q, q + h, p + h, p); m.Tri(mat, p + h, q + h, i); }
        }

        /// <summary>
        /// Fourteen metres of tenement: shops left and right of a close (a tiled passage to the yard), three floors, a slate roof with rows of chimney pots.
        /// Left and right are the way you see it from the street. corner: -1 or 1 when that end is at a side street.
        /// </summary>
        Mason Tenement(float mid, int side, string stone, Shop[] left, Shop[] right, string rows, int seed, int corner = 0, bool cone = false, bool closeOpen = true, bool home = false)
        {
            var m = new Mason(Geo, "Tenement", V(mid, 0.13f, side * Front0), side > 0 ? 0f : 180f) { Tone = 0.86f + seed % 5 * 0.035f, Grime = 1.6f };
            const float C = 1f;
            float top = G + Floor * 3f + 0.35f;
            foreach (int s in new[] { -1, 1 })
            {
                var shops = s < 0 ? left : right;
                float a = s < 0 ? -7f : C, b = s < 0 ? -C : 7f, w = (b - a) / shops.Length;
                if (corner == s)
                {
                    // The shop on the corner goes round it.
                    float k = s * (7f - Cut);
                    int inner = shops.Length - 1;
                    var last = s < 0 ? shops[0] : shops[inner];
                    Cornered(m, stone, home ? -Shaft : s * C, s, 0, G);
                    float from = s * C;
                    if (inner > 0)
                    {
                        float to = s * (C + (7f - Cut - C) * inner / (inner + 0.6f));
                        float each = (to - from) / inner;
                        for (int i = 0; i < inner; i++) { var o = s < 0 ? shops[inner - i] : shops[i]; float u = from + each * i, v = u + each; ShopFront(m, Mathf.Min(u, v), Mathf.Max(u, v), o, seed + i); }
                        from = to;
                    }
                    var plain = last; if (plain.Look == Look.Open) plain.Look = Look.Glass;
                    if (Mathf.Abs(k - from) > 0.7f) { var wing = plain; if (Mathf.Abs(k - from) < 2.2f) wing.Name = ""; ShopFront(m, Mathf.Min(from, k), Mathf.Max(from, k), wing, s < 0 ? 0 : 1); }
                    m.At = V(s * (7f - Cut * 0.5f), 0, Cut * 0.5f); m.Turn = Quaternion.Euler(0, -45f * s, 0);
                    ShopFront(m, -1.84f, 1.84f, plain, seed);
                    m.At = V(s * 7f, 0, Cut + 2.3f); m.Turn = Quaternion.Euler(0, -90f * s, 0);
                    ShopFront(m, -2.3f, 2.3f, plain, s > 0 ? 0 : 1);
                    m.At = V(s * 7f, 0, 0); // the rest of the side: a plain wall with a plate that says which street this is
                    m.At = Vector3.zero; m.Turn = Quaternion.identity;
                    continue;
                }
                for (int i = 0; i < shops.Length; i++)
                {
                    float u = a + w * i, v = u + w;
                    if (shops[i].Look == Look.Open) { Room(m, u, v, 0f, Deep, 0f, G, "Wall", i % 2 == 0 ? "ShopTile" : "BoardLight", "WhiteWall"); Inside(m, u, v, shops[i], seed + i); }
                    else m.Box(stone, u, 0, 0, v, G, Deep, true, Mason.Side.Bottom);
                    ShopFront(m, u, v, shops[i], seed + i * 3);
                    Bit(m, "ShopCorbel", V(s < 0 ? u + 0.05f : v - 0.05f, 2.72f, -0.02f), stone);
                }
            }
            // The close: tiles up to your chest, a lamp in the ceiling
            m.Box(stone, -C, 2.9f, 0, C, G, home ? ShaftZ : Deep, true, Mason.Side.Left | Mason.Side.Right);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p0 = V(s * (C - 0.01f), 0.02f, 0.05f), p1 = V(s * (C - 0.01f), 0.02f, home && s < 0 ? ShaftZ : Deep - 0.05f), up = Vector3.up * 1.4f, up2 = Vector3.up * 1.5f;
                if (s > 0) { m.Quad("Dado", p0, p0 + up, p1 + up, p1, false); m.Quad("Black", p0 + up, p0 + up2, p1 + up2, p1 + up, false); } else { m.Quad("Dado", p1, p1 + up, p0 + up, p0, false); m.Quad("Black", p1 + up, p1 + up2, p0 + up2, p0 + up, false); }
            }
            // Three floors
            if (home) Hollow(m, stone, top); else if (corner == 0) m.Box(stone, -7f, G, 0.3f, 7f, top, Deep, true, Mason.Side.Bottom); else Cornered(m, stone, -corner * 7f, corner, G, top, 0.3f);
            foreach (int s in new[] { -1, 1 }) if (corner != s) m.Box(stone, s * 7f - 0.01f, G, 0.01f, s * 7f + 0.01f, top, 0.3f, false, Mason.Side.Front | Mason.Side.Back);
            Upper(m, stone, corner == -1 ? -7f + Cut : -7f, corner == 1 ? 7f - Cut : 7f, rows, seed);
            if (corner != 0)
            {
                m.At = V(corner * (7f - Cut * 0.5f), 0, Cut * 0.5f); m.Turn = Quaternion.Euler(0, -45f * corner, 0);
                Bit(m, "TenCorner", V(0, G, 0), stone);
                if (cone) Bit(m, stone == "PaintWhite" ? "TenDome" : "TenSpire", V(0, top + 0.35f, 0.9f), stone);
                m.At = V(corner * 7f, 0, (Cut + Deep) * 0.5f); m.Turn = Quaternion.Euler(0, -90f * corner, 0);
                float h = (Deep - Cut) * 0.5f;
                Upper(m, stone, -h, h, seed % 2 == 0 ? "121" : "111", seed + 7);
                m.At = Vector3.zero; m.Turn = Quaternion.identity;
            }
            // The back: plain, with its pipes
            m.At = V(0, 0, Deep); m.Turn = Quaternion.Euler(0, 180f, 0);
            m.Windows(-6.7f, 6.7f, G, Floor, 5, 3, 0f, new Mason.Win { Wide = 1f, High = 1.9f, Sill = 0.8f, Frame = "White", Lit = 0 }, seed + 21);
            m.Round("Iron", V(-4.05f, 0f, -0.12f), 0.07f, 0.07f, top - 0.2f, 5); m.Round("Iron", V(4.05f, 0f, -0.12f), 0.07f, 0.07f, top - 0.2f, 5);
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
            m.Round("Iron", V(corner == -1 ? 6.9f : -6.9f, 0f, -0.1f), 0.06f, 0.06f, top - 0.2f, 5);
            // The roof
            float r0 = corner == -1 ? -7f + Cut : -7f, r1 = corner == 1 ? 7f - Cut : 7f;
            m.Gable("Slate", stone, r0, r1, 0.35f, Deep, top + 0.05f, 2.1f, 0.05f);
            if (corner != 0) { float a = corner * (7f - Cut), b = corner * 6.9f; m.Hexa("Slate", V(Mathf.Min(a, b), top, Cut), V(Mathf.Max(a, b), top, Cut), V(Mathf.Max(a, a), top + 1.5f, 4.4f), V(Mathf.Min(a, a), top + 1.5f, 4.4f), V(Mathf.Min(a, b), top, Deep), V(Mathf.Max(a, b), top, Deep), V(a, top + 1.5f, 7f), V(a, top + 1.5f, 7f)); }
            foreach (int s in new[] { -1, 1 })
            {
                if (corner == s) continue;
                Bit(m, "TenStack", V(s * 6.55f, top + 1.55f, 5.1f), stone);
            }
            Bit(m, "TenStack", V(seed % 3 == 0 ? -2.2f : seed % 3 == 1 ? 2.4f : 0.2f, top + 0.6f, 0.75f), stone, 0.9f, 0.85f, 90f);
            Bit(m, "TenClose", Vector3.zero, stone);
            m.Done();
            if (home) Flats(m);
            CloseDoors(m, seed + side * 3 + 9);
            LightPanel(On(m, V(0, 2.87f, 5f)), V(0.3f, 0.05f, 0.9f), Color.white);
            Lamp(On(m, V(0, 2.4f, 5f)), new Color(1f, 0.92f, 0.75f), 6f, 1.1f);
            return m;
        }

        /// <summary>A chimney with a row of pots on it.</summary>
        static void Stack(Mason m, string stone, Vector3 at, float hx, float hz, float high, int pots)
        {
            m.Box(stone, at.x - hx, at.y - 0.2f, at.z - hz, at.x + hx, at.y + high, at.z + hz);
            m.Box(stone, at.x - hx - 0.1f, at.y + high, at.z - hz - 0.1f, at.x + hx + 0.1f, at.y + high + 0.2f, at.z + hz + 0.1f, true, Mason.Side.None);
            for (int i = 0; i < pots; i++)
            {
                float t = pots == 1 ? 0f : (i / (pots - 1f) * 2f - 1f) * 0.82f;
                m.Round(i % 3 == 1 ? "BlondSandstone" : "Planter", V(at.x + (hx > hz ? t * hx : 0f), at.y + high + 0.2f, at.z + (hx > hz ? 0f : t * hz)), 0.15f, 0.12f, 0.6f, 6);
            }
        }

        /// <summary>Counters, shelves and tables in a shop you can walk into.</summary>
        void Inside(Mason m, float x0, float x1, Shop s, int seed)
        {
            float mid = (x0 + x1) * 0.5f, w = x1 - x0;
            var c = new Mason(Geo, "Counter", m.Root.localPosition, m.Root.localEulerAngles.y) { Grime = 0f };
            bool eat = s.Name.Contains("CAFE") || s.Name.Contains("TIFFIN") || s.Name.Contains("PIZZ") || s.Name.Contains("CHIPS") || s.Name.Contains("THAI") || s.Name.Contains("WOK") || s.Name.Contains("GRIND") || s.Name.Contains("GREGS") || s.Name.Contains("BREAKFAST") || s.Name.Contains("PEPPE") || s.Name.Contains("BAR");
            string front = s.Paint == "White" ? "Desk" : s.Paint;
            c.Box(front, x0 + 0.4f, 0, 7f, x1 - 1.3f, 1f, 7.6f); c.Box("White", x0 + 0.35f, 1f, 6.9f, x1 - 1.25f, 1.07f, 7.7f, true, Mason.Side.None);
            c.Box("Black", x0 + 0.7f, 1.07f, 7.1f, x0 + 1.1f, 1.4f, 7.4f);
            string[] goods = { "Red", "Yellow", "Blue", "Green", "Orange", "White", "Purple" };
            for (int r = 0; r < 4; r++)
            {
                c.Box("Wood", x0 + 0.3f, 0.5f + r * 0.6f, 9.35f, x1 - 0.3f, 0.55f + r * 0.6f, 9.78f, true, Mason.Side.None);
                int n = Mathf.FloorToInt((w - 0.8f) / 0.46f);
                for (int k = 0; k < n; k++) if ((k * 7 + r * 3 + seed) % 5 != 0) c.Box(goods[(k + r * 2 + seed) % 7], x0 + 0.42f + k * 0.46f, 0.55f + r * 0.6f, 9.42f, x0 + 0.72f + k * 0.46f, 0.8f + r * 0.6f + (k + r) % 3 * 0.08f, 9.7f, false, Mason.Side.Bottom);
            }
            if (!eat)
                foreach (float z in new[] { 2.4f, 4.9f })
                    for (int r = 0; r < 3; r++)
                    {
                        c.Box("Metal", x0 + 0.9f, 0.12f + r * 0.5f, z - 0.35f, x1 - 1.6f, 0.17f + r * 0.5f, z + 0.35f, true, Mason.Side.None);
                        for (int k = 0; k < Mathf.FloorToInt((w - 2.6f) / 0.4f); k++) foreach (int e in new[] { -1, 1 }) c.Box(goods[(k / 2 + r + seed + (e > 0 ? 3 : 0)) % 7], x0 + 0.95f + k * 0.4f, 0.17f + r * 0.5f, z + e * 0.18f - 0.13f, x0 + 1.25f + k * 0.4f, 0.45f + r * 0.5f, z + e * 0.18f + 0.13f, false, Mason.Side.Bottom);
                    }
            c.Done();
            Staff.Add(new Pose(On(m, V((x0 + x1 - 0.9f) * 0.5f, 0.03f, 8.45f)), Quaternion.Euler(0, Faces(m) + 180f, 0)));
            if (eat) foreach (float z in new[] { 2.2f, 4.7f }) { Prop("Table", On(m, V(mid - 0.6f, 0.03f, z)), 0f); foreach (int e in new[] { -1, 1 }) Prop("Stool", On(m, V(mid - 0.6f + e * 0.95f, 0.03f, z + 0.1f)), 0f); }
            else Prop("Vending", On(m, V(x1 - 0.75f, 0.03f, 8.6f)), Faces(m));
            Lamp(On(m, V(mid, 3.2f, 4.5f)), new Color(1f, 0.92f, 0.78f), 9f, 1.7f);
            LightPanel(On(m, V(mid, G - 0.06f, 4.5f)), V(0.4f, 0.06f, 3.2f), Color.white);
        }

        /// <summary>The houses in a side street: four floors, no shops. The front is at x, looking that way (dir -1 = west, 1 = east).</summary>
        void Terrace(float x, int side, int dir, string stone, int seed)
        {
            float z0 = Front0 + Deep, w = (Rows - z0) * 0.5f, top = 4f * Floor + 0.5f;
            var m = new Mason(Geo, "Terrace", V(x, 0.05f, side * (z0 + w)), -90f * dir) { Tone = 0.8f + seed % 4 * 0.05f, Grime = 1.6f };
            m.Box(stone, -w, 0, 0, w, top, 8.5f);
            for (int f = 0; f < 4; f++) m.Box(stone, -w, 0.55f + f * Floor, -0.1f, w, 0.7f + f * Floor, 0f, false, Mason.Side.Back);
            m.Windows(-w + 0.3f, -1.2f, 0f, Floor, 3, 4, 0f, new Mason.Win { Wide = 1f, High = 1.95f, Sill = 0.75f, Frame = "White", Stone = stone, Lit = 0 }, seed);
            m.Windows(1.2f, w - 0.3f, 0f, Floor, 3, 4, 0f, new Mason.Win { Wide = 1f, High = 1.95f, Sill = 0.75f, Frame = "White", Stone = stone, Lit = 0 }, seed + 3);
            m.Windows(-0.8f, 0.8f, Floor, Floor, 1, 3, 0f, new Mason.Win { Wide = 0.9f, High = 1.95f, Sill = 0.75f, Frame = "White", Lit = 0 }, seed + 5);
            m.Box(stone, -0.85f, 0, -0.18f, 0.85f, 2.8f, 0f, true, Mason.Side.Back); m.Flat(new[] { "RoyalRed", "Green", "Trim", "Black" }[seed % 4], -0.55f, 0, 0.55f, 2.4f, -0.2f);
            m.At = V(0, 0, 8.5f); m.Turn = Quaternion.Euler(0, 180f, 0); m.Windows(-w + 0.3f, w - 0.3f, 0f, Floor, 4, 4, 0f, new Mason.Win { Wide = 1f, High = 1.8f, Sill = 0.85f, Frame = "White", Lit = 0 }, seed + 9); m.At = Vector3.zero; m.Turn = Quaternion.identity;
            m.Box(stone, -w, top - 0.1f, -0.3f, w, top + 0.2f, 0.02f, true, Mason.Side.Back);
            m.Gable("Slate", stone, -w, w, 0.3f, 8.5f, top + 0.05f, 2f, 0.05f);
            foreach (int s in new[] { -1, 1 }) Stack(m, stone, V(s * (w - 0.4f), top, 4.4f), 0.4f, 1.4f, 3.1f, 4);
            NoNav(m.Done());
        }

        /// <summary>Shops from west to east: "NAME|paint of the sign|colour of the letters|Look|paint below|kind of lettering".</summary>
        static Shop[] Row(string all)
        {
            var parts = all.Split(';');
            var row = new Shop[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var q = parts[i].Split('|');
                row[i] = S(q[0], q[1], q.Length > 2 && q[2] != "" ? q[2] : "#FFFFFF", q.Length > 3 && q[3] != "" ? (Look)System.Enum.Parse(typeof(Look), q[3]) : Look.Glass, q.Length > 4 && q[4] != "" ? q[4] : null);
                row[i].Font = q.Length > 5 && q[5] != "" ? q[5][0] : '\0';
            }
            return row;
        }

        /// <summary>A tenement with its shops told from west to east, on whichever side it stands. end: 'w' or 'e' when that end is at a side street.</summary>
        void T(float mid, int side, char end, string stone, string rows, int seed, string west, string east, bool cone = false, bool home = false)
        {
            Shop[] a = Row(west), b = Row(east);
            if (side < 0) { var c = a; a = b; b = c; System.Array.Reverse(a); System.Array.Reverse(b); }
            Tenement(mid, side, stone, a, b, rows, seed, end == '-' ? 0 : end == 'w' == side > 0 ? -1 : 1, cone, true, home);
        }

        const string Red = "RedSandstone", Blond = "BlondSandstone";

        void North()
        {
            // Lidel to Westercraigs
            T(-81f, 1, '-', Blond, "11211", 3, "LONDON EMBASSY|White|#222222|Glass|Curtain|S;MARMARIZ|RoyalRed|#FFFFFF|||C", "BASHOOR FOODS|Red|#FFFFFF|Open||F;BALCAN FOODS|White|#C02020|Shut||H");
            T(-67f, 1, 'e', Blond, "2112", 8, "NAILED IT|Pink|#FFFFFF|||C;DENNISTOWN|Gunmetal|#FFFFFF|||M", "CO-UP FUNERALS|Gunmetal|#FFFFFF|Glass|White|M");
            // Craigpark to Hillfoot Street
            T(-9f, 1, 'e', Red, "B112", 5, "DUKES OF IRON|PaintBlue|#FFFFFF|||S;SIMPLE SWAP|Green|#5CFF4A|||F", "TEBO|Black|#FFFFFF|Awn||T", true);
            // Hillfoot Street to Whitehill Street
            T(13f, 1, 'w', Red, "1B12", 4, "FLORISTA|Pink|#FFFFFF|Lit||C;CITY FRUITS|Black|#FF4A3A|Awn||H", "MIM THAIS|Red|#FFE04A|Open||N;MORRIS & SWEENEY|PaintBlue|#FFFFFF|||S");
            T(27f, 1, '-', Red, "2112", 9, "roberta's|Statue|#FFFFFF|||R;SPECS DIREKT|Yellow|#222222|||M", "FOODBANK SHOP|Black|#FFFFFF|||N;COYA'S DELI|Red|#FFFFFF|Awn|Trim|S");
            Bricks(41f, 1, Row("COYA'S CAFE|Trim|#FFFFFF|Open||S;ESTD 1928|Trim|#FFFFFF|||S"));
            // Whitehill Street to Armadale Street: bays and more bays
            T(63f, 1, 'w', Blond, "B21B", 6, "CASH PAWNERS|Blue|#FFE04A|||H;ANGLE NAILS & SPA|Pink|#FFFFFF|Lit|White|C", "ONE SHOP PROPERTY|Black|#E8C860|||S;SHAW MARKET|Red|#FFFFFF|Open|Black|H");
            T(77f, 1, '-', Blond, "1B21", 10, "WHITEHILL DENTALS|White|#2060C0|||M;ZARA'S NAILS|Pink|#203060|Lit||C", "SUNSET BEECH|Purple|#FFFFFF|||N;SUPER WOKS|Black|#FFFFFF|Open||H");
            T(91f, 1, '-', Blond, "B1B1", 2, "MEGA AMUSING|RoyalRed|#FFFFFF|Lit||S;BODYWORKZ|White|#222222|||M", "ASH STORES|Black|#FFD24A|||S;GLESGA CLINIC|White|#2080A0|||M");
            T(105f, 1, '-', Blond, "2112", 12, "LINDA'S|Black|#FFFFFF|||C;GREGS|PaintBlue|#FFFFFF|Open|Trim|F", "DUKES BARBER|Leather|#EEEEEE|||S;CAFFE EUROS|Leather|#F4E6C8|||C");
            T(119f, 1, 'e', Blond, "B2B1", 9, "GRAIN & GRINDS|Trim|#F4E6C8|Open||N;POUNDLUND|Purple|#5CFF4A|Lit|White|F", "SUBWEY|Green|#FFE04A|||F;LADBROOKS|Red|#FFFFFF|||M");
            // Armadale Street to Meadowpark Street
            T(141f, 1, 'w', Blond, "2112", 7, "QUALITY BUTCHERZ|Green|#FFFFFF|||S;SHAWARMA KINGS|Black|#FFE04A|Lit|Purple|H", "CHINESE T.A.|Statue|#C02020|||H;ALL DAY BREAKFASTS|White|#222222|Open||N");
            T(155f, 1, '-', Blond, "12021", 3, "JAMIE BROS SIGNS|Black|#FFFFFF|||S;THE LAUNDRY ROOMS|Black|#FFFFFF|||T", "HARRISONS LOCAL|Black|#FFFFFF|Open||H");
            T(169f, 1, 'e', Blond, "1221", 11, "NAILS & SPAS|White|#E03090|||C;INTERNATIONALS|Blue|#FFE04A|||F;HERMANA'S|Black|#FFFFFF|||C", "PEPPE'S|Red|#FFE04A|||R;PEKING INNS|Red|#FFE04A|Glass|White|N");
            // Meadowpark Street to Cumbernauld Road
            T(191f, 1, 'w', Blond, "1212", 5, "THE DUKES BAR|Black|#FFD24A|Pub|Gold|S", "CHAMPIONZ|Gunmetal|#FFFFFF|Open||H;BLUE ROOM|PaintBlue|#FFFFFF|||M");
            T(205f, 1, 'e', Blond, "2121", 8, "PERFECTED NAILS|Curtain|#C02040|Lit||C;PHONES 4 APES|Yellow|#222222|||F", "LEGACIES|Black|#EEEEEE|||S");
            // The last ones behind the station
            T(285f, 1, 'w', Blond, "12121", 12, "|White||Shut|White;PATON STORES|RoyalRed|#FFFFFF|||S", "|White||Glass|White;|White||Shut|White");
            T(299f, 1, '-', Blond, "1212", 4, "|White||Glass|White;|White||Glass|White", "|White||Shut|White;|White||Glass|White");
            float[] west = { -16f, 6f, 56f, 134f, 184f }, east = { -60f, -2f, 48f, 126f, 176f, 212f };
            foreach (float x in west) Terrace(x, 1, -1, x < 40f ? Red : Blond, (int)Mathf.Abs(x) % 9 + 3);
            foreach (float x in east) Terrace(x, 1, 1, x > -10f && x < 40f ? Red : Blond, (int)Mathf.Abs(x) % 7 + 1);
            Far_(1, -60f, 244f);
            // Past Cumbernauld Road: trees, a billboard and a car park
            Box("Lawn", V(226f, 0f, 11.4f), V(244f, 0.3f, 21f), "Grass");
            for (int i = 0; i < 3; i++) Bare(V(229f + i * 6f, 0.25f, 14.5f + i % 2 * 3f), i + 6);
            var bb = new Mason(Geo, "Big billboard", V(235f, 0.13f, 11.1f), 0f) { Grime = 0f };
            foreach (int e in new[] { -1, 1 }) bb.Beam("Gunmetal", V(e * 2.4f, 0, 0.1f), V(e * 2.4f, 2f, 0.1f), 0.16f);
            bb.Box("Gunmetal", -4f, 1.8f, 0, 4f, 5f, 0.2f, true, Mason.Side.None); bb.Flat("Yellow", -3.8f, 1.95f, 3.8f, 4.85f, -0.02f);
            SignOn(bb, "THE NOSE KNOWS", V(0, 3.4f, -0.05f), 0.8f, Ink("#222222")); NoNav(bb.Done());
        }

        void South()
        {
            // Bellgrove Street to Sword Street
            T(-65f, -1, 'w', Blond, "1121", 5, "BADBOY|Trim|#D8D8E0|Glass|PaintBlue|F;JADE GARDENS|Green|#FFFFFF|Glass|White|S", "LUCKY SEVENS|Yellow|#222222|||H;RED STAR NEWS|Red|#FFFFFF|||N");
            T(-51f, -1, '-', Blond, "11211", 8, "DIAMOND ANGLES|Black|#F0B8D0|||C;TARTAN TAN|Purple|#FFFFFF|||R", "RAYMOND'S BAR|White|#C8402A|Shut|White|H");
            Modern(-29f);
            // Sword Street to Thomson Street
            T(1f, -1, 'w', Blond, "1212", 4, "VIPS|Gunmetal|#FFFFFF|||F", "CONVENIENT|White|#18A048|Open|White|H");
            T(15f, -1, 'e', Blond, "2121", 9, "BARNARDOUGH'S|White|#222222|Glass|Green|S;FADEZ|Black|#E02020||White|C", "LOCALS|Black|#FF4A3A|Lit||H");
            // Thomson Street to Bellfield Street
            T(37f, -1, 'w', Blond, "1212", 6, "MENSCHY JEANS|PaneBlue|#FFFFFF|||F;DUKE VAPOUR|Black|#EEEEEE|||C", "BOATS OPTICIANS|Trim|#FFFFFF|||C;FRANKIE'S|White|#C02020|Open|Black|S");
            T(51f, -1, 'e', Blond, "1121", 3, "|Gunmetal||Shut;THE WEE CAFE|Leather|#F4A040|Open||R", "EAST END KIDZ|PaneBlue|#FFFFFF|||R");
            // Bellfield Street to Garfield Street
            T(73f, -1, 'w', Blond, "B112", 7, "LIQUOUR CITY|Yellow|#222222|Glass|Black|H;DENTAL COMMUNITY|Trim|#CDE6F5|||M", "THE HOSPICE SHOPS|PaneBlue|#FFFFFF|||M;THE SCOTTISH SON|Red|#FFFFFF|Glass|Blue|H");
            T(87f, -1, 'e', Blond, "2112", 11, "SALVAGE ARMY|Black|#FFFFFF|Open||S", "EASY GROCER|Red|#FFFFFF|||F");
            // Garfield Street to Bathgate Street
            T(109f, -1, 'w', Blond, "1221", 2, "BAR PALACE|Black|#F2E6B0|Pub||S;COOLCOUNTERS|Black|#5CFF4A|||N", "KODE|Black|#FFFFFF|Lit||M;WILLIAM HULL|Trim|#FFE04A|||M");
            T(123f, -1, 'e', Blond, "1212", 13, "WILLIAM HULL|Trim|#FFFFFF|Glass|White|M;MEMORIEZ|PaintBlue|#FFFFFF|Shut|Orange|C", "LIQUOUR CITY|Black|#FFE04A|||H");
            // Bathgate Street to Whitevale Street
            T(145f, -1, 'w', Blond, "1121", 10, "THE SNUGG|Black|#FFFFFF|Pub|White|S;HAIR STUDIO 74|Purple|#FFFFFF|Glass|Gunmetal|M", "J & J BARBERS|White|#E0306A|Lit|Pink|C;GROCERIES|Black|#FFE04A|Open||S");
            T(159f, -1, 'e', "PaintWhite", "1B21", 13, "SUNSET BEECH|Black|#C8C8D0|Lit|Purple|N;MARINO'S FISH & CHIPS|Orange|#2040A0|Open|PaintBlue|C", "GRASSO|PaintWhite|#8A6A2A|Pub|PaintWhite|S", true);
            // Whitevale Street to Bluevale Street, with the little white house in between
            T(181f, -1, 'w', Blond, "1B1B", 12, "BOATS CHEMIST|Trim|#FFFFFF|Glass|White|C;|Gunmetal||Shut", "HEIDI'S PIZZERIA|Black|#6CE04A|Open|Green|C;TURKISH BARBER|Black|#F2E64A|Lit||F", true);
            T(195f, -1, '-', Blond, "2121", 6, "CHILLI'S ADVERTS|Black|#E04030|Shut|Red|N;BLUE MONDAYS|PaintBlue|#FFFFFF|||R", "LOCALS|Red|#FFFFFF|||H;KURDI VAPES|Black|#FFFFFF|Lit|Orange|F");
            LowHouse(205.5f);
            T(216f, -1, 'e', Red, "2121", 7, "URBAN FUNKS|Black|#FF4A3A|Lit||N;RED CLOSE PRINTS|White|#C02020|||S", "THE ALEXANDER|PaintWhite|#8A1A1A|Pub|Red|S");
            // Bluevale Street to Millerston Street
            T(238f, -1, 'w', Blond, "1212", 9, "LITTLE DESSERTS|Trim|#FFFFFF|||C;CROWN|RoyalRed|#E8C860|Pub||S", "CREIGHTONS|RoyalRed|#E8C860|Pub||S;THE RED TIFFINS|Red|#FFFFFF|Open||N");
            T(252f, -1, 'e', Red, "2121", 7, "AFRIKAN STORE|Trim|#FFE04A|||H;COCO HAIR|Gunmetal|#FFFFFF|Glass|White|T", "EAST END CARPETZ|Yellow|#222222|Glass|PaintBlue|F;AESTHETIX|White|#222222|||C;ELECTRIC INKS|Black|#40D8D0|||F", false, true);
            float[] west = { -72f, -6f, 30f, 66f, 102f, 138f, 174f, 231f }, east = { -14f, 22f, 58f, 94f, 130f, 166f, 223f, 259f };
            foreach (float x in west) Terrace(x, -1, -1, Blond, (int)Mathf.Abs(x) % 9 + 3);
            foreach (float x in east) Terrace(x, -1, 1, x > 200f ? Red : Blond, (int)Mathf.Abs(x) % 7 + 2);
            Flats();
            Far_(-1, -80f, 268f);
            Tavern();
            Scaffold(V(13f, 0.05f, Front0 + Deep), 180f); Scaffold(V(105f, 0.05f, Front0 + Deep), 180f); Scaffold(V(37f, 0.05f, -Front0 - Deep), 0f);
        }

        /// <summary>The little blue bar next to Dunia: blue all over, flags on the wall, a white side, and beer inside.</summary>
        void Tavern()
        {
            const float W = 5.4f, D = 10.5f, H = 3.5f;
            var m = new Mason(Geo, "Blue bar", V(278f, 0.13f, -Front0 - 0.3f), 180f) { Grime = 0.6f };
            Room(m, -W, W, 0f, D, 0f, H, "Wallpaper", "BoardLight", "WhiteWall");
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -W : 0.95f, b = s < 0 ? -0.95f : W;
                m.Box("PaintBlue", a, 0, -0.16f, b, 1f, 0.02f); m.Box("Glass", a, 1f, -0.06f, b, 2.5f, -0.02f, true, Mason.Side.None);
                for (int i = 0; i <= 3; i++) { float x = Mathf.Lerp(a + 0.08f, b - 0.08f, i / 3f); m.Box("PaintBlue", x - 0.08f, 1f, -0.12f, x + 0.08f, 2.5f, 0.02f, false); }
                m.At = V(s * W, 0, D * 0.5f); m.Turn = Quaternion.Euler(0, -90f * s, 0); m.Box("PaintWhite", -D * 0.5f, 0, -0.06f, D * 0.5f, H + 0.3f, 0f, true, Mason.Side.Back | Mason.Side.Bottom); m.Box("PaintBlue", -D * 0.5f, 0, -0.09f, D * 0.5f, 0.7f, 0f, true, Mason.Side.Back | Mason.Side.Bottom);
                m.At = Vector3.zero; m.Turn = Quaternion.identity;
            }
            m.Box("PaintBlue", -W - 0.05f, 2.5f, -0.3f, W + 0.05f, H + 0.35f, 0.02f, true, Mason.Side.None); m.Box("White", -W - 0.1f, H + 0.35f, -0.36f, W + 0.1f, H + 0.45f, D, true, Mason.Side.None);
            m.Box("Slate", -W, H + 0.02f, 0.02f, W, H + 0.36f, D);
            Letters(m, Row("THE LOUDER TAVERN|PaintBlue|#FFFFFF|||S")[0], V(0, 3.33f, -0.32f), 7.6f, 0.62f);
            Letters(m, Row("WE ARE THE PEOPLE|PaintBlue|#FFFFFF|||H")[0], V(0, 2.78f, -0.32f), 6.2f, 0.34f);
            // Flags along the top, and a string of little ones over the pavement
            string[] cloth = { "Blue", "White", "Red" };
            for (int i = 0; i < 6; i++)
            {
                float x = -4.6f + i * 1.84f;
                m.Beam("Metal", V(x, H + 0.4f, -0.2f), V(x, H + 1.75f, -0.75f), 0.045f);
                Flag(m, V(x + 0.03f, H + 0.72f, -0.36f), V(1.35f, -0.06f, -0.14f), V(0, 0.86f, -0.35f));
            }
            for (int i = 0; i < 22; i++) { float x = -W + 0.25f + i * 0.5f, y = 2.42f - Mathf.Sin((i % 11) / 10f * Mathf.PI) * 0.22f; m.Tri(cloth[i % 3], V(x - 0.15f, y, -0.4f), V(x + 0.15f, y, -0.4f), V(x, y - 0.3f, -0.4f)); m.Tri(cloth[i % 3], V(x + 0.15f, y, -0.4f), V(x - 0.15f, y, -0.4f), V(x, y - 0.3f, -0.4f)); }
            // The bar along the back, with taps and a mirror full of bottles
            m.Box("Leather", -W + 0.5f, 0, 6.6f, 2.6f, 1.02f, 7.2f); m.Box("Wood", -W + 0.4f, 1.02f, 6.45f, 2.7f, 1.1f, 7.3f, true, Mason.Side.None); m.Beam("Gold", V(-W + 0.5f, 0.25f, 6.42f), V(2.6f, 0.25f, 6.42f), 0.05f);
            for (int i = 0; i < 4; i++) { float x = -3.6f + i * 0.55f; m.Box("Metal", x - 0.05f, 1.1f, 6.95f, x + 0.05f, 1.42f, 7.05f, true, Mason.Side.None); m.Beam("Metal", V(x, 1.38f, 7f), V(x, 1.34f, 6.82f), 0.035f); m.Box(new[] { "Red", "Gold", "Blue", "Green" }[i], x - 0.035f, 1.42f, 6.97f, x + 0.035f, 1.64f, 7.03f, true, Mason.Side.None); }
            for (int r = 0; r < 3; r++) { m.Box("Wood", -W + 0.6f, 1.1f + r * 0.5f, 9.9f, 2.6f, 1.15f + r * 0.5f, D - 0.1f, true, Mason.Side.None); for (int i = 0; i < 20; i++) { float x = -W + 0.8f + i * 0.36f; string g = new[] { "Amber", "Green", "Leather", "White", "Gold" }[(i * 3 + r) % 5]; m.Round(g, V(x, 1.15f + r * 0.5f, 10.15f), 0.045f, 0.045f, 0.2f, 6); m.Round(g, V(x, 1.35f + r * 0.5f, 10.15f), 0.045f, 0.016f, 0.11f, 6); } }
            // Banners on the walls and a television with the football on
            m.Quad("PaintBlue", V(-W + 0.03f, 1.6f, 5.4f), V(-W + 0.03f, 2.8f, 5.4f), V(-W + 0.03f, 2.8f, 2.6f), V(-W + 0.03f, 1.6f, 2.6f)); m.Quad("PaintBlue", V(W - 0.03f, 1.6f, 2.6f), V(W - 0.03f, 2.8f, 2.6f), V(W - 0.03f, 2.8f, 5.4f), V(W - 0.03f, 1.6f, 5.4f));
            m.Box("Black", 3.2f, 1.9f, 9.9f, 5f, 3f, 10f, true, Mason.Side.None); m.Flat("Grass", 3.28f, 1.98f, 4.92f, 2.92f, 9.88f); m.Flat("White", 4.09f, 1.98f, 4.11f, 2.92f, 9.87f);
            m.Done();
            foreach (var p in new[] { V(-3.4f, 0.03f, 2.2f), V(3.4f, 0.03f, 2.2f), V(3.6f, 0.03f, 5.2f) }) { Prop("Table", On(m, p), 0f); foreach (int e in new[] { -1, 1 }) Prop("Stool", On(m, p + V(e * 0.95f, 0, 0.1f)), 0f); }
            for (int i = 0; i < 4; i++) Prop("Stool", On(m, V(-3.9f + i * 1.5f, 0.03f, 5.8f)), 0f);
            for (int i = 0; i < 3; i++) Pints.Add(new Pose(On(m, V(-3.1f + i * 1.5f, 1.1f, 6.65f)), Quaternion.identity));
            Staff.Add(new Pose(On(m, V(-1f, 0.03f, 8.5f)), Quaternion.Euler(0, Faces(m) + 180f, 0)));
            Lamp(On(m, V(-1f, 2.7f, 8.6f)), new Color(1f, 0.85f, 0.6f), 7f, 1.8f);
            foreach (float x in new[] { -3f, 2.4f }) { Lamp(On(m, V(x, 2.9f, 5f)), new Color(1f, 0.82f, 0.56f), 8f, 1.7f); LightPanel(On(m, V(x, H - 0.05f, 5f)), V(0.5f, 0.05f, 0.5f), new Color(1f, 0.85f, 0.6f)); }
        }

        /// <summary>A Union flag: along and up are its two edges.</summary>
        static void Flag(Mason m, Vector3 at, Vector3 along, Vector3 up)
        {
            Vector3 n = Vector3.Cross(along, up).normalized;
            System.Action<string, float, float, float, float, float, float, float, float, float> bit = (mat, ax, ay, bx, by, cx, cy, dx, dy, off) =>
            {
                foreach (float o in new[] { off, -off })
                {
                    Vector3 a = at + along * ax + up * ay + n * o, b = at + along * bx + up * by + n * o, c = at + along * cx + up * cy + n * o, d = at + along * dx + up * dy + n * o;
                    m.Quad(mat, a, b, c, d);
                }
            };
            bit("Blue", 0, 0, 0, 1, 1, 1, 1, 0, 0.002f);
            bit("White", 0, 0, 0, 0.17f, 1, 1, 1, 0.83f, 0.005f); bit("White", 0, 0.83f, 0, 1, 1, 0.17f, 1, 0, 0.005f);
            bit("Red", 0, 0.05f, 0, 0.12f, 1, 0.95f, 1, 0.88f, 0.008f); bit("Red", 0, 0.88f, 0, 0.95f, 1, 0.12f, 1, 0.05f, 0.008f);
            bit("White", 0, 0.32f, 0, 0.68f, 1, 0.68f, 1, 0.32f, 0.011f); bit("White", 0.4f, 0, 0.4f, 1, 0.6f, 1, 0.6f, 0, 0.011f);
            bit("Red", 0, 0.4f, 0, 0.6f, 1, 0.6f, 1, 0.4f, 0.014f); bit("Red", 0.445f, 0, 0.445f, 1, 0.555f, 1, 0.555f, 0, 0.014f);
        }

        /// <summary>Who stands behind the counters, and the pints on the bar (GlasgowLife.cs brings them to life).</summary>
        public readonly List<Pose> Staff = new List<Pose>(), Pints = new List<Pose>();

        // ---- lettering drawn beforehand (tools/textures/make_signs.py), so every shop has its own kind

        void Letters(Mason m, Shop s, Vector3 at, float wide, float high)
        {
            bool done = false;
            Drawn(m, s, at, wide, high, ref done);
            if (!done) SignOn(m, s.Name, at, Mathf.Min(high, wide / Mathf.Max(3, s.Name.Length) * 1.34f), s.Ink);
        }
        partial void Drawn(Mason m, Shop s, Vector3 at, float wide, float high, ref bool done);

        /// <summary>What closes the view at the end of the side streets.</summary>
        void Far_(int side, float x0, float x1)
        {
            float w = (x1 - x0) * 0.5f, top = 4f * Floor + 0.4f;
            var m = new Mason(Geo, "Far side", V((x0 + x1) * 0.5f, 0, side * Back), side > 0 ? 0f : 180f) { Tone = 0.8f, Grime = 2f };
            int parts = Mathf.RoundToInt(w / 11f);
            for (int i = 0; i < parts; i++)
            {
                float a = -w + 2f * w * i / parts, b = -w + 2f * w * (i + 1) / parts;
                string stone = (i * 5 + (side > 0 ? 1 : 3)) % 4 == 0 ? "RedSandstone" : "BlondSandstone";
                m.Tone = 0.76f + (i * 7 % 5) * 0.04f;
                m.Box(stone, a, 0, 0, b, top, 5f, true, Mason.Side.Bottom | Mason.Side.Back);
                m.Windows(a + 0.4f, b - 0.4f, 0, Floor, Mathf.RoundToInt((b - a) / 2.7f), 4, 0f, new Mason.Win { Wide = 1.05f, High = 1.9f, Sill = 0.8f, Frame = "White", Lit = 0 }, i * 3 + side);
                m.Box(stone, a, top - 0.1f, -0.3f, b, top + 0.2f, 0.02f, true, Mason.Side.Back);
                m.Hexa("Slate", V(a, top, 0.2f), V(b, top, 0.2f), V(b, top + 2f, 4f), V(a, top + 2f, 4f), V(a, top, 5f), V(b, top, 5f), V(b, top + 2f, 5f), V(a, top + 2f, 5f), true, Mason.Side.Bottom | Mason.Side.Back);
                Stack(m, stone, V(b - 0.5f, top, 2.6f), 0.4f, 1.2f, 3f, 4);
                m.Flat("RoyalRed", (a + b) * 0.5f - 0.55f, 0, (a + b) * 0.5f + 0.55f, 2.3f, -0.03f);
            }
            NoNav(m.Done());
            // Back courts: washing, bins and walls you can climb over
            float[] mids = side > 0 ? new[] { 27f, 78f, 104f, 155f, 198f } : new[] { -58f, -44f, 8f, 44f, 80f, 116f, 152f, 198f, 245f };
            int j = 0;
            foreach (float x in mids)
            {
                float z = side * (25.5f + j % 2 * 4f);
                Box("Green", V(x - 4f, 0, side > 0 ? 21.5f : -33.5f), V(x + 4f, 0.05f, side > 0 ? 33.5f : -21.5f), "Grass");
                var l = new Mason(Geo, "Washing", V(x, 0.05f, z), 0f) { Grime = 0f };
                foreach (int e in new[] { -1, 1 }) l.Round("Iron", V(e * 3.2f, 0, 0), 0.07f, 0.06f, 2.3f, 6);
                l.Beam("White", V(-3.2f, 2.2f, 0), V(3.2f, 2.2f, 0), 0.03f);
                string[] cloth = { "White", "Banner", "PaintBlue", "Yellow", "Pink", "Green" };
                for (int k = 0; k < 6; k++) { float a = -2.8f + k * 0.95f, h = 0.6f + (k * 7 + j) % 3 * 0.3f; l.Box(cloth[(k + j) % 6], a, 2.2f - h, -0.015f, a + 0.7f, 2.2f, 0.015f, false, Mason.Side.None); }
                NoNav(l.Done());
                for (int k = 0; k < 3; k++) Bin(V(x + 1.8f + k * 0.8f, 0.05f, side * 20.7f), side > 0 ? 180f : 0f, new[] { "Green", "Blue", "Gunmetal" }[k], 1f);
                var w2 = new Mason(Geo, "Court wall", V(x - 4.3f, 0f, side * 30f), 90f); w2.Box("Brick", -3.6f, 0, -0.15f, 3.6f, 1.7f, 0.15f); w2.Box("Limestone", -3.7f, 1.7f, -0.22f, 3.7f, 1.82f, 0.22f, true, Mason.Side.None); w2.Done();
                Prop("Bush", V(x - 3f, 0.05f, side * 33f), j * 60f);
                if (j % 2 == 1) Prop("Bench", V(x + 1f, 0.05f, side * 33f), side > 0 ? 180f : 0f);
                j++;
            }
        }

        static void BinShape(Mason t, string col, float k)
        {
            t.Hexa(col, V(-0.24f * k, 0.08f, -0.24f), V(0.24f * k, 0.08f, -0.24f), V(0.31f * k, 1f, -0.33f), V(-0.31f * k, 1f, -0.33f), V(-0.24f * k, 0.08f, 0.24f), V(0.24f * k, 0.08f, 0.24f), V(0.31f * k, 1f, 0.33f), V(-0.31f * k, 1f, 0.33f));
            t.Box(col, -0.34f * k, 1f, -0.38f, 0.34f * k, 1.08f, 0.36f, true, Mason.Side.None);
        }
        void Bin(Vector3 at, float yaw, string col, float k) { var t = new Mason(Geo, "Bin", at, yaw) { Grime = 0f }; BinShape(t, col, k); NoNav(t.Done()); }

        /// <summary>The new flats on the corner of Whitehill Street: red brick, and Coya's under them.</summary>
        void Bricks(float mid, int side, Shop[] shops)
        {
            var m = new Mason(Geo, "Brick flats", V(mid, 0.13f, side * Front0), side > 0 ? 0f : 180f);
            float top = G + 4f * 2.95f + 0.3f;
            m.Box("Brick", -7f, G, 0, 7f, top, Deep, true, Mason.Side.None);
            m.Box("Brick", 2.6f, 0, 0, 7f, G, Deep);
            Room(m, -7f, 2.6f, 0, Deep, 0, G, "Wall", "BoardLight", "WhiteWall"); Inside(m, -7f, 2.6f, shops[0], 5);
            ShopFront(m, -7f, 2.6f, shops[0], 5); ShopFront(m, 2.6f, 7f, shops[1], 6);
            foreach (float x in new[] { -4.6f, 0f, 4.6f }) m.Windows(x - 1.3f, x + 1.3f, G, 2.95f, x == 0f ? 1 : 2, 4, 0f, new Mason.Win { Wide = x == 0f ? 1.9f : 0.95f, High = 1.7f, Sill = 0.7f, Frame = "White", Stone = "Limestone", Lit = 0 }, (int)x + 9);
            m.Box("White", -1.2f, G + 0.1f, -0.7f, 1.2f, G + 0.25f, 0f, true, Mason.Side.Back);
            m.At = V(7f, 0, Deep * 0.5f); m.Turn = Quaternion.Euler(0, -90f, 0); m.Windows(-4.6f, 4.6f, G, 2.95f, 4, 4, 0f, new Mason.Win { Wide = 1f, High = 1.7f, Sill = 0.7f, Frame = "White", Stone = "Limestone", Lit = 0 }, 4);
            m.At = V(0, 0, Deep); m.Turn = Quaternion.Euler(0, 180f, 0); m.Windows(-6.6f, 6.6f, G, 2.95f, 5, 4, 0f, new Mason.Win { Wide = 1f, High = 1.7f, Sill = 0.7f, Frame = "White", Lit = 0 }, 6);
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
            m.Box("Limestone", -7.15f, top, -0.25f, 7.15f, top + 0.35f, Deep, true, Mason.Side.None);
            m.Box("Zinc", -6.2f, top + 0.35f, 1.4f, 6.2f, top + 2.2f, Deep - 1.4f);
            m.Done();
        }

        /// <summary>The long yellow block of offices at Sword Street, with a glass roof over the pavement and the credit union.</summary>
        void Modern(float mid)
        {
            var m = new Mason(Geo, "Office block", V(mid, 0.13f, -Front0), 180f) { Tone = 0.95f };
            const float W = 15f; float top = G + 4f * 3.2f;
            m.Box("Beige", -W, 0, 0, W, top, 11f);
            for (int f = 0; f < 4; f++)
            {
                m.Box("Leather", -W - 0.05f, G - 0.2f + f * 3.2f, -0.12f, W + 0.05f, G + 0.1f + f * 3.2f, 0f, false, Mason.Side.Back);
                m.Windows(-W + 0.5f, W - 0.5f, G + f * 3.2f, 3.2f, 11, 1, 0f, new Mason.Win { Wide = 1.35f, High = 1.7f, Sill = 0.85f, Frame = "Trim", Lit = 0, Bars = true }, f * 5);
            }
            m.Box("Zinc", -W - 0.4f, top, -0.9f, W + 0.4f, top + 0.18f, 11f, true, Mason.Side.None);
            m.At = V(0, 0, 11f); m.Turn = Quaternion.Euler(0, 180f, 0); m.Windows(-W + 0.5f, W - 0.5f, 0, 3.6f, 10, 4, 0f, new Mason.Win { Wide = 1.3f, High = 1.6f, Sill = 0.9f, Frame = "White", Lit = 0 }, 8); m.At = Vector3.zero; m.Turn = Quaternion.identity;
            m.At = V(-W, 0, 5.5f); m.Turn = Quaternion.Euler(0, 90f, 0); m.Windows(-5f, 5f, G, 3.2f, 4, 4, 0f, new Mason.Win { Wide = 1.35f, High = 1.7f, Sill = 0.85f, Frame = "Trim", Lit = 0, Bars = true }, 9); m.At = Vector3.zero; m.Turn = Quaternion.identity;
            Shop[] s = Row("VAPES 4 APES|Purple|#FFFFFF|Lit||R;TONI'S BARBERS|White|#222222|Glass|White|C;BETS|Red|#FFFFFF|Shut||H;POST OFFICES|Red|#FFE04A|||M;HAGHILL & DENNISTOWN|PaneBlue|#FFFFFF|||M");
            for (int i = 0; i < 5; i++) ShopFront(m, -W + i * 6f + 0.15f, -W + i * 6f + 5.85f, s[i], i + 3);
            m.Box("Glass", -W, 3.75f, -2.1f, W, 3.8f, -0.1f, true, Mason.Side.None);
            for (int i = 0; i <= 10; i++) m.Beam("Zinc", V(-W + i * 3f, 3.72f, 0), V(-W + i * 3f, 3.72f, -2.1f), 0.08f);
            m.Beam("Zinc", V(-W, 3.72f, -2.1f), V(W, 3.72f, -2.1f), 0.1f);
            m.Done();
        }

        /// <summary>The little old white house between the big ones: HALO and the burgers.</summary>
        void LowHouse(float mid)
        {
            var m = new Mason(Geo, "Low house", V(mid, 0.13f, -Front0), 180f);
            const float W = 3.5f;
            m.Box("PaintWhite", -W, 0, 0, W, 6.2f, 8f);
            ShopFront(m, -W, 0f, Row("FORK N' KNIVES CAFE|Black|#F4E6C8|Glass|Gunmetal|S")[0], 2); ShopFront(m, 0f, W, Row("HALOS HAIR|Black|#D8B45A|Shut||C")[0], 5);
            foreach (float x in new[] { -1.8f, 1.8f }) { m.Flat("White", x - 0.55f, 4.2f, x + 0.55f, 5.8f, -0.03f); m.Flat("Pane", x - 0.45f, 4.3f, x + 0.45f, 5.7f, -0.045f); }
            m.Gable("Slate", "PaintWhite", -W, W, 0f, 8f, 6.2f, 2.2f, 0.12f);
            Stack(m, "Statue", V(2.9f, 7.2f, 4f), 0.4f, 0.8f, 1.8f, 3);
            m.Done();
        }

        /// <summary>The grey new flats behind the roadworks.</summary>
        void Flats()
        {
            var m = new Mason(Geo, "New flats", V(-99f, 0.13f, -Front0), 180f) { Tone = 0.92f, Grime = 2f };
            const float W = 19f; const int N = 6;
            for (int i = 0; i < 3; i++)
            {
                float a = -W + i * 2f * W / 3f, b = a + 2f * W / 3f, top = G + (N - i % 2) * 2.9f, z = i == 1 ? 0.6f : 0f;
                m.Box(i == 1 ? "Limestone" : "Statue", a, G, z, b, top, 11f, true, Mason.Side.None);
                m.Box("Gunmetal", a, 0, z + 0.4f, b, G, 11f);
                for (int k = 0; k < 4; k++) { float x = a + (k + 0.5f) * (b - a) / 4f; m.Flat(k % 2 == 0 ? "Plank" : "Pane", x - 1.3f, 0.1f, x + 1.3f, 3f, z + 0.38f); }
                m.Windows(a + 0.4f, b - 0.4f, G, 2.9f, 4, N - i % 2, z, new Mason.Win { Wide = 1.1f, High = 2.1f, Sill = 0.4f, Frame = "Gunmetal", Lit = 0 }, i * 7);
                for (int f = 0; f < N - i % 2; f++) { float x = b - 1.8f; m.Box("Zinc", x - 1.3f, G + 0.2f + f * 2.9f, z - 1.1f, x + 1.3f, G + 0.32f + f * 2.9f, z, true, Mason.Side.Back); Railing(m, "Gunmetal", V(x - 1.25f, G + 0.32f + f * 2.9f, z - 1.05f), V(x + 1.25f, G + 0.32f + f * 2.9f, z - 1.05f), 0.95f, 0.6f, 0.03f); }
                m.Box("Gunmetal", a - 0.1f, top, z - 0.15f, b + 0.1f, top + 0.3f, 11f, true, Mason.Side.None);
            }
            m.At = V(W * -1f, 0, 5.5f); m.Turn = Quaternion.Euler(0, 90f, 0); m.Windows(-4.8f, 4.8f, G, 2.9f, 3, 5, 0f, new Mason.Win { Wide = 1.8f, High = 1.9f, Sill = 0.4f, Frame = "Gunmetal", Lit = 0, Bars = true }, 4); m.At = Vector3.zero; m.Turn = Quaternion.identity;
            NoNav(m.Done());
        }

        // ------------------------------------------------------------ Lidel, the gardens

        static float Slope(float z) => 1.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11.5f, 16.5f, z));

        void LidelPark()
        {
            // A green bank along the street with the car park on top of it
            Land((x, z) => 0.1f + Slope(z), -108, -88, 10.4f, 17, 0.8f, "Grass", (x, z) => 0.85f + 0.12f * Mathf.PerlinNoise(x * 0.4f, z * 0.4f));
            Box("CarPark", V(-108f, -0.3f, 16.8f), V(-60f, 1.6f, 46f), "Asphalt"); // (goes on behind the houses as their yard's wall)
            Box("BankWall", V(-88.2f, 0f, 10.4f), V(-88f, 1.9f, 20f), "Brick");
            var st = new Mason(Geo, "Steps", V(-90f, 0.1f, 11f), 0f); st.Stairs("Concrete", -1.1f, 1.1f, Vector3.zero, 5.9f, 1.5f, 9); foreach (int e in new[] { -1, 1 }) st.Beam("Metal", V(e * 1.15f, 1f, 0), V(e * 1.15f, 2.5f, 5.9f), 0.06f); st.Done();
            Ramp(V(-88f + 46f, 0f, 38.5f), V(-88f + 27.8f, 1.6f, 38.5f), 6f, "Asphalt", 0.4f);
            // LIDEL: low, white and grey, a long row of blue windows under a roof that goes up to one side
            var m = new Mason(Geo, "Lidel", V(-101f, 1.6f, 27f), 0f) { Grime = 0.6f };
            Room(m, -7f, 9f, 0f, 16f, 0f, 4.6f, "Wall", "ShopTile", "WhiteWall");
            m.Hexa("Statue", V(-7.6f, 4.5f, -1.3f), V(9.6f, 4.5f, -1.3f), V(9.6f, 5.2f, -1.3f), V(-7.6f, 6.4f, -1.3f), V(-7.6f, 4.5f, 16.2f), V(9.6f, 4.5f, 16.2f), V(9.6f, 5.2f, 16.2f), V(-7.6f, 6.4f, 16.2f));
            for (int i = 0; i < 9; i++) { float x = -7f + i * 1.78f; if (i == 4) continue; m.Box("PaneBlue", x + 0.05f, 0.7f, -0.05f, x + 1.73f, 4.4f, 0f, true, Mason.Side.None); m.Box("Statue", x, 0, -0.12f, x + 1.78f, 0.7f, 0.05f); m.Box("White", x - 0.04f, 0.7f, -0.12f, x + 0.04f, 4.5f, 0.05f, false); }
            for (int a = 0; a < 3; a++) for (int r = 0; r < 4; r++) { float x = -4.2f + a * 4.2f; m.Box("Metal", x - 0.5f, 0.1f + r * 0.5f, 4f, x + 0.5f, 0.15f + r * 0.5f, 13f, true, Mason.Side.None); for (int k = 0; k < 14; k++) foreach (int e in new[] { -1, 1 }) m.Box(new[] { "Red", "Yellow", "Green", "Blue", "White", "Orange" }[(k / 2 + r + a * 2 + (e > 0 ? 1 : 0)) % 6], x + e * 0.27f - 0.18f, 0.15f + r * 0.5f, 4.15f + k * 0.62f, x + e * 0.27f + 0.18f, 0.48f + r * 0.5f, 4.6f + k * 0.62f, false, Mason.Side.Bottom); }
            for (int i = 0; i < 2; i++) { float x = 4f + i * 2.4f; m.Box("Desk", x - 0.4f, 0, 1.4f, x + 0.4f, 0.85f, 3.4f); m.Box("Rubber", x - 0.3f, 0.85f, 1.6f, x + 0.3f, 0.88f, 3.2f, false, Mason.Side.None); }
            m.Box("Blue", 5.6f, 5f, -1.5f, 8.6f, 7.6f, -1.3f, true, Mason.Side.None);
            m.Done();
            SignOn(m, "LIDEL", V(7.1f, 6.3f, -1.54f), 1.05f, Ink("#FFE22A"));
            Lamp(On(m, V(-3f, 3.8f, 6f)), Color.white, 12f, 1.6f); Lamp(On(m, V(5f, 3.8f, 8f)), Color.white, 12f, 1.6f);
            foreach (float x in new[] { -4f, 1f, 6f }) LightPanel(On(m, V(x, 4.54f, 8f)), V(0.35f, 0.06f, 9f), Color.white);
            // BEDS & the pizza place: green roof, red front
            var b = new Mason(Geo, "Beds", V(-80f, 1.6f, 30f), 0f);
            b.Box("Brick", -9f, 0, 0, 9f, 3.6f, 10f);
            b.Hexa("Slate", V(-9.8f, 3.4f, -1.6f), V(9.8f, 3.4f, -1.6f), V(5f, 6.8f, 5f), V(-5f, 6.8f, 5f), V(-9.8f, 3.4f, 10.6f), V(9.8f, 3.4f, 10.6f), V(5f, 6.8f, 5.1f), V(-5f, 6.8f, 5.1f));
            for (int i = 0; i < 6; i++) { b.Flat("Pane", -8.6f + i * 2.9f, 0.4f, -6.1f + i * 2.9f, 2.6f, -0.04f); b.Box("Red", -8.8f + i * 2.9f, 0, -0.12f, -8.55f + i * 2.9f, 2.7f, 0f); }
            b.Box("Red", -9f, 2.65f, -0.2f, 9f, 3.35f, 0f, true, Mason.Side.Back);
            SignOn(b, "BEDS & MATTRESSES TO GO", V(3.2f, 3f, -0.24f), 0.5f, Color.white); SignOn(b, "PAPA JIM'S", V(-5.6f, 3f, -0.24f), 0.55f, Color.white);
            foreach (int e in new[] { -1, 1 }) b.Beam("Green", V(-5.6f + e * 2f, 0, -1.4f), V(-5.6f + e * 2f, 3.4f, -1.4f), 0.16f);
            b.Done();
            // The tall blue sign by the way in
            var p = new Mason(Geo, "Pole sign", V(-107.5f, 0.1f, 11.2f), -60f) { Grime = 0f };
            p.Box("Blue", -1.2f, 0, -0.15f, 1.2f, 6f, 0.15f, true, Mason.Side.None); p.Box("Red", -1.05f, 3.6f, -0.2f, 1.05f, 5.7f, 0.2f, true, Mason.Side.None); p.Box("Yellow", -0.95f, 3.7f, -0.22f, 0.95f, 5.6f, 0.22f, true, Mason.Side.None);
            SignOn(p, "LIDEL", V(0, 4.65f, -0.25f), 0.7f, Ink("#1A3AA0")); SignOn(p, "MON TO SAT\n8 TILL 10", V(0, 2.3f, -0.18f), 0.27f, Color.white); p.Done();
            var bs = new Mason(Geo, "Beds sign", V(-93.5f, 0.9f, 13.6f), -20f) { Grime = 0f };
            bs.Box("Red", -1.6f, 1.6f, -0.08f, 1.6f, 2.8f, 0.08f, true, Mason.Side.None); foreach (int e in new[] { -1, 1 }) bs.Beam("White", V(e * 1.2f, 0, 0), V(e * 1.2f, 1.7f, 0), 0.1f); SignOn(bs, "< BEDS", V(0, 2.2f, -0.1f), 0.8f, Ink("#FFE22A")); bs.Done();
            // The old red hall at the end, with its steep roof and LIDEL on the wall
            var h = new Mason(Geo, "Old hall", V(-113f, 0.1f, Front0), 0f) { Tone = 0.9f };
            h.Box("RedSandstone", -5f, 0, 0.4f, 5f, 11f, 22f); h.Box("RedSandstone", -5f, 0, 0, 5f, 0.6f, 0.4f); h.Box("RedSandstone", -5.01f, 0.6f, 0, -4.99f, 11f, 0.4f, false); h.Box("RedSandstone", 4.99f, 0.6f, 0, 5.01f, 11f, 0.4f, false);
            for (int i = 0; i < 8; i++) Bit(h, "ArchWindow", V(-3.75f + i % 4 * 2.5f, 0.6f + i / 4 * 5.1f, 0), "RedSandstone", 1.07f, 1.1f);
            foreach (float y in new[] { 4.8f, 10.8f }) h.Box("RedSandstone", -5.2f, y, -0.25f, 5.2f, y + 0.3f, 22.2f, true, Mason.Side.None);
            h.At = V(5f, 0, 11f); h.Turn = Quaternion.Euler(0, -90f, 0); h.Windows(-1f, 10.6f, 0.8f, 5f, 4, 2, 0f, new Mason.Win { Wide = 1.7f, High = 3f, Sill = 0.6f, Frame = "White", Stone = "RedSandstone", Lit = 0, Bars = true }, 4);
            h.Box("Blue", -9.4f, 5.4f, -0.2f, -5f, 10.4f, 0f, true, Mason.Side.Back); h.Box("Red", -9f, 6.6f, -0.24f, -5.4f, 10.1f, 0f, true, Mason.Side.Back); h.Box("Yellow", -8.85f, 6.75f, -0.26f, -5.55f, 9.95f, 0f, true, Mason.Side.Back); SignOn(h, "LIDEL", V(-7.2f, 8.35f, -0.3f), 1.2f, Ink("#1A3AA0"));
            h.At = Vector3.zero; h.Turn = Quaternion.identity;
            h.Hexa("Slate", V(-5f, 11.1f, 0), V(5f, 11.1f, 0), V(3.2f, 14.6f, 2f), V(-3.2f, 14.6f, 2f), V(-5f, 11.1f, 22f), V(5f, 11.1f, 22f), V(3.2f, 14.6f, 20f), V(-3.2f, 14.6f, 20f));
            foreach (float z in new[] { 2.2f, 19.8f }) for (int i = 0; i < 6; i++) h.Beam("Black", V(-3f + i * 1.2f, 14.6f, z), V(-3f + i * 1.2f, 15.3f, z), 0.05f);
            NoNav(h.Done());
            // Car park: lines, trolleys, the hill with flats behind
            var l = new Mason(Geo, "Bays", V(0, 1.612f, 0), 0f) { Grime = 0f };
            for (int i = 0; i < 12; i++) Strip(l, "LineWhite", V(-104f + i * 2.7f, 0, 17.4f), V(-104f + i * 2.7f, 0, 21.8f), 0.05f);
            l.Done();
            var t = new Mason(Geo, "Trolley shelter", V(-90.5f, 1.6f, 25f), 0f) { Grime = 0f };
            foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) t.Beam("Metal", V(a * 1.1f, 0, c * 2f), V(a * 1.1f, 2.3f, c * 2f), 0.08f);
            t.Box("Glass", -1.3f, 2.3f, -2.2f, 1.3f, 2.36f, 2.2f, true, Mason.Side.None); t.Box("Glass", -1.12f, 0.2f, -2f, -1.08f, 2f, 2f, true, Mason.Side.None);
            for (int i = 0; i < 6; i++) { float z = -1.6f + i * 0.5f; t.Box("Zinc", -0.35f, 0.5f, z, 0.35f, 0.54f, z + 0.7f, false, Mason.Side.None); foreach (int a in new[] { -1, 1 }) { t.Beam("Zinc", V(a * 0.35f, 0.1f, z), V(a * 0.35f, 0.95f, z), 0.04f, false); t.Beam("Zinc", V(a * 0.35f, 0.95f, z), V(a * 0.35f, 0.8f, z + 0.75f), 0.04f, false); } t.Beam("Red", V(-0.35f, 0.97f, z), V(0.35f, 0.97f, z), 0.05f, false); }
            NoNav(t.Done());
            int n = 0;
            foreach (float x in new[] { -97.2f, -86.4f }) Wheels(V(x, 1.6f, 19.6f), n % 2 * 180f, n++);
        }

        void Gardens()
        {
            // Annfield Place: a low wall, a railing, grass with bare trees, and the old white houses behind it
            Box("Lawn", V(-52f, 0f, 11.4f), V(-24.2f, 0.32f, 22.5f), "Grass");
            var m = new Mason(Geo, "Garden wall", Vector3.zero, 0f) { Tone = 0.8f };
            m.Box("BlondSandstone", -52f, 0, 11f, -24f, 0.9f, 11.4f); m.Box("BlondSandstone", -52.05f, 0.9f, 10.95f, -24f, 1.02f, 11.45f, true, Mason.Side.None); Railing(m, "Black", V(-51.8f, 1.02f, 11.2f), V(-24.2f, 1.02f, 11.2f), 0.85f, 0.32f, 0.035f);
            m.Box("BlondSandstone", -52f, 0, 11.4f, -51.6f, 0.9f, 19f); Railing(m, "Black", V(-51.8f, 0.9f, 11.4f), V(-51.8f, 0.9f, 19f), 0.9f, 0.32f, 0.035f);
            foreach (float x in new[] { -51.7f, -24.4f }) { m.Box("BlondSandstone", x - 0.45f, 0, 10.8f, x + 0.45f, 2.3f, 11.6f); m.Box("BlondSandstone", x - 0.55f, 2.3f, 10.7f, x + 0.55f, 2.5f, 11.7f, true, Mason.Side.None); }
            NoNav(m.Done());
            for (int i = 0; i < 5; i++) Bare(V(-48.5f + i * 5.6f, 0.3f, 14.5f + i % 2 * 3.6f), i);
            Prop("Bench", V(-40f, 0.32f, 13f), 180f); Prop("Bench", V(-31f, 0.32f, 13f), 180f);
            var h = new Mason(Geo, "Annfield Place", V(-38f, 0.05f, 29f), 0f) { Tone = 0.95f };
            for (int i = 0; i < 3; i++)
            {
                float a = -14f + i * 9.33f, b = a + 9.33f; string s = i == 1 ? "BlondSandstone" : "PaintWhite";
                h.Box(s, a, 0, 0, b, 6.6f, 8f); h.Windows(a + 0.4f, b - 0.4f, 0.35f, 3.1f, 4, 2, 0f, new Mason.Win { Wide = 1f, High = 1.9f, Sill = 0.6f, Frame = "White", Stone = s, Lit = 0 }, i * 5);
                h.Box("Limestone", a - 0.02f, 6.5f, -0.3f, b + 0.02f, 6.85f, 0.02f, true, Mason.Side.Back); h.Gable("Slate", s, a, b, 0.2f, 8f, 6.7f, 2f, 0.03f); Stack(h, "BlondSandstone", V(b - 0.5f, 7.4f, 4.1f), 0.4f, 1.1f, 2.2f, 5);
                float d = (a + b) * 0.5f; h.Box("Limestone", d - 1f, 0, -0.7f, d + 1f, 0.35f, 0f); foreach (int e in new[] { -1, 1 }) h.Round("White", V(d + e * 0.8f, 0.35f, -0.5f), 0.13f, 0.11f, 2.4f, 8); h.Box("White", d - 1.05f, 2.75f, -0.75f, d + 1.05f, 3.1f, 0f, true, Mason.Side.Back); h.Flat(new[] { "RoyalRed", "Black", "Green" }[i], d - 0.5f, 0.35f, d + 0.5f, 2.6f, -0.05f);
            }
            NoNav(h.Done());
            // The church tower at the corner of Westercraigs
            NoNav(Prop("ChurchTower", V(-46f, 0.05f, 42.9f), 180f));
        }

        /// <summary>A tree in March: no leaves yet.</summary>
        void Bare(Vector3 at, int seed)
        {
            var m = new Mason(Geo, "Bare tree", at, seed * 77f) { Grime = 0f };
            var rng = new System.Random(seed * 31 + 5);
            Branch(m, rng, Vector3.zero, V(0.05f, 1f, 0.03f), 2.7f, 0.42f, 0);
            NoNav(m.Done());
        }
        static void Branch(Mason m, System.Random rng, Vector3 at, Vector3 way, float length, float thick, int deep)
        {
            Vector3 end = at + way.normalized * length;
            m.Beam("Bark", at, end, thick, deep < 2);
            if (deep >= 4) return;
            int n = deep == 0 ? 4 : 3;
            float a0 = (float)rng.NextDouble() * 6.3f;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i * 6.283f / n, open = 0.62f + (float)rng.NextDouble() * 0.35f;
                Vector3 side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(way.normalized, side);
                Branch(m, rng, end - way.normalized * thick * 0.3f, way.normalized + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * open + Vector3.up * 0.12f, length * (0.62f + (float)rng.NextDouble() * 0.16f), thick * 0.56f, deep + 1);
            }
        }

        // ------------------------------------------------------------ the station

        void Station()
        {
            // The line lies in a cutting, five metres down; you get there by the stairs or over the footbridge.
            const float X0 = 124f + St, X1 = 150f + St, Z0 = 12.5f, Z1 = 60f, Y = -5f, P = -4f;
            Box("TrackBed", V(X0, Y - 0.6f, 2f), V(X1, Y, 62f), "Gravel");
            Box("Cutting", V(X0 - 0.5f, Y, Z0 - 0.4f), V(X0, 0f, 62f), "Brick", false); Box("Cutting", V(X1, Y, Z0 - 0.4f), V(X1 + 0.5f, 0f, 62f), "Brick", false);
            Box("PlatformA", V(X0, Y, Z0), V(X0 + 9f, P, Z1), "Sidewalk"); Box("PlatformB", V(X0 + 17f, Y, Z0), V(X1, P, Z1), "Sidewalk");
            var m = new Mason(Geo, "Station", Vector3.zero, 0f) { Grime = 0f };
            foreach (float x in new[] { X0 + 8.6f, X0 + 17.1f }) m.Box("LineWhite", x, P, Z0, x + 0.3f, P + 0.015f, Z1, false);
            foreach (float x in new[] { X0 + 11f, X0 + 15f })
            {
                foreach (int e in new[] { -1, 1 }) m.Box("Rail", x + e * 0.72f - 0.05f, Y, 4f, x + e * 0.72f + 0.05f, Y + 0.22f, 61f);
                for (int i = 0; i < 46; i++) m.Box("Wood", x - 1.25f, Y, 5f + i * 1.22f, x + 1.25f, Y + 0.08f, 5.3f + i * 1.22f, false);
            }
            // Under the street: a dark mouth. And the other end.
            m.Box("Brick", X0 + 9f, -1.1f, Z0 - 0.6f, X0 + 17f, 0.95f, Z0, true, Mason.Side.None); m.Box("Brick", X0 + 3.35f, Y, Z0 - 0.6f, X0 + 9f, 0.95f, Z0, true, Mason.Side.None); m.Box("Brick", X0 + 17f, Y, Z0 - 0.6f, X1 - 3.35f, 0.95f, Z0, true, Mason.Side.None);
            // (open where the stairs come up)
            m.Box("Brick", X0, Y, Z0 - 0.6f, X0 + 3.35f, 0.13f, Z0, true, Mason.Side.None); m.Box("Brick", X1 - 3.35f, Y, Z0 - 0.6f, X1, 0.13f, Z0, true, Mason.Side.None);
            m.Quad("Darkness", V(X1, Y, 3f), V(X1, 0, 3f), V(X0, 0, 3f), V(X0, Y, 3f));
            foreach (float x in new[] { X0 + 9f, X0 + 17f }) m.Box("Soot", x - 0.2f, Y, 3f, x + 0.2f, -0.45f, Z0);
            m.Box("Brick", X0, 0f, Z1, X1, 1f, Z1 + 0.5f, true, Mason.Side.None); m.Box("Darkness", X0 + 9f, Y, Z1 + 0.3f, X0 + 17f, -0.4f, Z1 + 0.6f, true, Mason.Side.None); m.Box("Brick", X0, Y, Z1, X0 + 9f, 0f, Z1 + 0.5f, true, Mason.Side.None); m.Box("Brick", X0 + 17f, Y, Z1, X1, 0f, Z1 + 0.5f, true, Mason.Side.None);
            m.Box("Brick", X0 + 9f, -0.6f, Z1, X0 + 17f, 0f, Z1 + 0.5f, true, Mason.Side.None);
            // Stairs down from the pavement, both sides
            m.Turn = Quaternion.Euler(0, 180f, 0); m.At = V(X0 + 1.7f, P, Z0 + 9f); m.Stairs("Concrete", -1.5f, 1.5f, Vector3.zero, 9f, -P + 0.13f, 18);
            m.At = V(X1 - 1.7f, P, Z0 + 9f); m.Stairs("Concrete", -1.5f, 1.5f, Vector3.zero, 9f, -P + 0.13f, 18); m.At = Vector3.zero; m.Turn = Quaternion.identity;
            foreach (float x in new[] { X0 + 3.3f, X1 - 3.3f }) { m.Beam("Yellow", V(x, 1.1f, Z0), V(x, P + 1f, Z0 + 9f), 0.07f); for (int i = 0; i < 6; i++) m.Beam("Metal", V(x, -i * 0.82f, Z0 + i * 1.8f), V(x, 1.05f - i * 0.82f, Z0 + i * 1.8f), 0.05f); }
            // The way in is open where the stairs are
            m.Done();
            // Footbridge: green girders
            var f = new Mason(Geo, "Footbridge", V(X0 + 13f, P, 36f), 0f) { Grime = 0f };
            f.Box("Green", -7.8f, 5.6f, -1.2f, 7.8f, 5.8f, 1.2f, true, Mason.Side.None);
            foreach (int e in new[] { -1, 1 }) { f.Beam("Green", V(-7.8f, 6.9f, e * 1.2f), V(7.8f, 6.9f, e * 1.2f), 0.14f); for (int i = 0; i < 9; i++) f.Beam("Green", V(-7.8f + i * 1.95f, 5.7f, e * 1.2f), V(-7.8f + i * 1.95f, 6.9f, e * 1.2f), 0.08f); for (int i = 0; i < 8; i++) f.Beam("Green", V(-7.8f + i * 1.95f, i % 2 == 0 ? 5.8f : 6.85f, e * 1.2f), V(-5.85f + i * 1.95f, i % 2 == 0 ? 6.85f : 5.8f, e * 1.2f), 0.05f, false); }
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int d in new[] { -1, 1 }) f.Beam("Green", V(e * 7.4f, 0, d * 1f), V(e * 7.4f, 5.6f, d * 1f), 0.2f);
                f.At = V(e * 6.6f, 0, -10f); f.Stairs("Concrete", -1f, 1f, Vector3.zero, 8.8f, 5.75f, 24); f.At = Vector3.zero;
                foreach (int d in new[] { -1, 1 }) f.Beam("Green", V(e * 6.6f + d * 1.05f, 1.05f, -10f), V(e * 6.6f + d * 1.05f, 6.85f, -1.2f), 0.08f);
            }
            f.Done();
            // Wires over the line
            var w = new Mason(Geo, "Wires", V(X0 + 13f, Y, 0), 0f) { Grime = 0f };
            foreach (float z in new[] { 18f, 32f, 46f, 58f }) { foreach (int e in new[] { -1, 1 }) w.Beam("Zinc", V(e * 4.9f, 1f, z), V(e * 4.9f, 8.2f, z), 0.22f); w.Beam("Zinc", V(-4.9f, 8f, z), V(4.9f, 8f, z), 0.18f); foreach (float x in new[] { -2f, 2f }) w.Beam("Zinc", V(x, 8f, z), V(x, 6.9f, z), 0.06f); }
            foreach (float x in new[] { -2f, 2f }) { w.Beam("Black", V(x, 5.9f, 4f), V(x, 5.9f, 61f), 0.03f, false); w.Beam("Black", V(x, 6.9f, 4f), V(x, 6.9f, 61f), 0.03f, false); }
            NoNav(w.Done());
            // Signs, shelters, benches, lamps
            foreach (float z in new[] { 27f, 44f, 54f }) { NameBoard(V(X0 + 0.25f, P + 2f, z), 90f); NameBoard(V(X1 - 0.25f, P + 2f, z), -90f); }
            Shelter(V(X0 + 1.6f, P, 49f), 90f); Shelter(V(X1 - 1.6f, P, 49f), -90f);
            foreach (float z in new[] { 24f, 40f, 56f }) { StreetLight(V(X0 + 4.2f, P, z), 90f, new Color(1f, 0.9f, 0.7f), 9f, 0.8f); }
            Prop("Vending", V(X0 + 0.7f, P, 24f), 90f); Prop("Barrel", V(X1 - 1f, P, 26f), 0f);
            Train(V(X0 + 15f, Y + 0.25f, 44f));
            // Pale fence along the top, a billboard, bushes; the bakery's silos in the back
            var g = new Mason(Geo, "Palisade", Vector3.zero, 0f) { Grime = 0f };
            Railing(g, "Statue", V(X0 - 0.25f, 0.05f, 16f), V(X0 - 0.25f, 0.05f, 60f), 1.9f, 0.55f, 0.05f); Railing(g, "Statue", V(X1 + 0.25f, 0.05f, 16f), V(X1 + 0.25f, 0.05f, 60f), 1.9f, 0.55f, 0.05f);
            foreach (float x in new[] { X0 + 6f, X0 + 20f }) { g.Box("BlondSandstone", x - 2.6f, 0.13f, Z0 - 0.7f, x + 2.6f, 1.1f, Z0 - 0.4f); }
            NoNav(g.Done());
            var bb = new Mason(Geo, "Billboard", V(X0 + 13f, 0.95f, Z0 - 0.35f), 0f) { Grime = 0f };
            bb.Box("Gunmetal", -4f, 0.4f, 0, 4f, 4f, 0.25f, true, Mason.Side.None); bb.Flat("White", -3.8f, 0.55f, 3.8f, 3.85f, -0.02f); SignOn(bb, "NO SHORT-LIFE\nBANANAS.\nNO SUDDEN PEEL.", V(0, 2.2f, -0.05f), 0.72f, Ink("#222222")); bb.Done();
            Sign("DUKE STREET STATION", V(X0 + 1.7f, 2.65f, Z0 - 0.72f), 180f, 0.34f, Color.white); Deco("StationSign", V(X0 + 1.7f, 2.65f, Z0 - 0.6f), V(3.6f, 0.6f, 0.1f), "Trim"); foreach (int e in new[] { -1, 1 }) Box("SignPost", V(X0 + 1.7f + e * 1.7f - 0.05f, 0.1f, Z0 - 0.65f), V(X0 + 1.7f + e * 1.7f + 0.05f, 2.4f, Z0 - 0.55f), "Trim", false);
            for (int i = 0; i < 7; i++) Solid("Bush", V(X1 + 1.6f + i % 2 * 1.2f, 0f, 18f + i * 5.6f), i * 50f, 1.5f);
            var si = new Mason(Geo, "Silos", Vector3.zero, 0f);
            for (int i = 0; i < 4; i++) { float x = 160f + St + i * 4.2f; si.Round("Statue", V(x, 0, 52f), 1.9f, 1.9f, 15f, 14); si.Round("Zinc", V(x, 15f, 52f), 1.9f, 0.4f, 1.2f, 14); }
            si.Box("Brick", 157f + St, 0, 55f, 177f + St, 9f, 61f); si.Box("Zinc", 156.8f + St, 9f, 54.8f, 177.2f + St, 9.4f, 61f, true, Mason.Side.None); NoNav(si.Done());
        }

        void NameBoard(Vector3 at, float yaw)
        {
            var m = new Mason(Geo, "Station name", at, yaw - 180f) { Grime = 0f };
            m.Box("Trim", -1.5f, -0.3f, 0, 1.5f, 0.3f, 0.1f, true, Mason.Side.None); m.Done();
            SignOn(m, "Duke Street", V(0, 0, -0.03f), 0.42f, Color.white);
        }

        void Shelter(Vector3 at, float yaw) => NoNav(Prop("BusStop", at, yaw));

        /// <summary>A blue and white train at the platform: two halves, back to back.</summary>
        void Train(Vector3 at) { foreach (int e in new[] { -1, 1 }) NoNav(Prop("TrainCar", at + V(0, 0, e * 8.03f), e > 0 ? 0f : 180f)); }

        // ------------------------------------------------------------ Dunia and the scrap yard

        void Dunia()
        {
            // A low black corner house with a dark tiled roof; you can go in and sit down
            var m = new Mason(Geo, "Dunia", V(153.5f + Dn, 0.13f, -Front0 - 0.6f), 180f) { Grime = 0.8f };
            const float W = 7f, D = 11f, H = 3.3f;
            Room(m, -W, W, 0f, D, 0f, H, "Wallpaper", "BoardLight", "WhiteWall");
            ShopFrontWide(m, W);
            m.Hexa("Slate", V(-W - 0.6f, H, -0.8f), V(W + 0.6f, H, -0.8f), V(2.6f, H + 2.8f, D * 0.5f), V(-2.6f, H + 2.8f, D * 0.5f), V(-W - 0.6f, H, D + 0.6f), V(W + 0.6f, H, D + 0.6f), V(2.6f, H + 2.8f, D * 0.5f + 0.1f), V(-2.6f, H + 2.8f, D * 0.5f + 0.1f));
            foreach (int s in new[] { -1, 1 }) { m.At = V(s * W, 0, D * 0.5f); m.Turn = Quaternion.Euler(0, -90f * s, 0); m.Box("Black", -D * 0.5f, 0, -0.08f, D * 0.5f, H, 0f, true, Mason.Side.Back | Mason.Side.Bottom); for (int i = 0; i < 4; i++) m.Flat("NightGlow", -4.6f + i * 2.4f, 0.8f, -2.7f + i * 2.4f, 2.4f, -0.1f); m.At = Vector3.zero; m.Turn = Quaternion.identity; }
            m.Box("Leather", -6.4f, 0, 8.6f, 1.5f, 1.05f, 9.2f); m.Box("Gold", -6.5f, 1.05f, 8.5f, 1.6f, 1.12f, 9.3f, true, Mason.Side.None); m.Box("Rust", -5.6f, 1.12f, 9.8f, -4.4f, 2.6f, 10.6f); m.Flat("Flame", -5.4f, 1.3f, -4.6f, 1.9f, 9.78f);
            m.Done();
            foreach (var p in new[] { V(-4.4f, 0.03f, 2.4f), V(-4.4f, 0.03f, 5.6f), V(4.4f, 0.03f, 2.4f), V(4.4f, 0.03f, 5.6f), V(4.4f, 0.03f, 8.6f), V(0f, 0.03f, 5.6f) }) { Prop("Table", On(m, p), 0f); foreach (int e in new[] { -1, 1 }) Prop("Stool", On(m, p + V(e * 1f, 0, 0.1f)), 0f); }
            foreach (float x in new[] { -4.4f, 0f, 4.4f }) { Lamp(On(m, V(x, 2.6f, 4.6f)), new Color(1f, 0.8f, 0.52f), 7f, 1.6f); Make.Shape(PrimitiveType.Sphere, Geo, "Bulb", On(m, V(x, 2.75f, 4.6f)), new Vector3(0.36f, 0.3f, 0.36f), "Light"); }
            // White sheds and a car park around it, hedge towards the street
            var b = new Mason(Geo, "Sheds", V(150f + Dn, 0, -31f), 180f); b.Box("PaintWhite", -11f, 0, 0, 13f, 3.8f, 8f); b.Box("Zinc", -11.2f, 3.8f, -0.2f, 13.2f, 4f, 8f, true, Mason.Side.None); for (int i = 0; i < 5; i++) { b.Flat("Zinc", -10f + i * 4.6f, 0.1f, -7f + i * 4.6f, 2.8f, -0.03f); for (int k = 1; k < 8; k++) b.Flat("Gunmetal", -10f + i * 4.6f, k * 0.35f, -7f + i * 4.6f, k * 0.35f + 0.03f, -0.04f); } NoNav(b.Done());
            for (int i = 0; i < 4; i++) Solid("Bush", V(268f + i * 1.1f, 0.05f, -11.6f - i % 2 * 0.5f), i * 70f, 1.6f);
            Wheels(V(145f + Dn, 0, -25f), 20f, 4);
            // The scrap yard: a flaking corner house, a wall with old paint on it
            var c = new Mason(Geo, "Scrap yard", V(172f + Dn, 0.13f, -Front0), 180f) { Tone = 0.95f, Grime = 2.4f };
            c.Box("Beige", -1f, 0, 0, 5f, 6.8f, 9f); c.Box("Limestone", -1.05f, 3.2f, -0.12f, 5.1f, 3.6f, 9f, true, Mason.Side.None); c.Box("Soot", -1.1f, 6.7f, -0.12f, 5.1f, 6.95f, 9.1f, true, Mason.Side.None);
            foreach (float x in new[] { 0.6f, 3.4f }) { c.Flat("White", x - 0.75f, 4.5f, x + 0.75f, 5.9f, -0.02f); c.Flat("Pane", x - 0.65f, 4.6f, x + 0.65f, 5.8f, -0.035f); c.Flat("Black", x - 0.6f, 1.1f, x + 0.6f, 2.4f, -0.03f); for (int i = 0; i < 6; i++) c.Flat("Rust", x - 0.55f + i * 0.2f, 1.1f, x - 0.51f + i * 0.2f, 2.4f, -0.045f); }
            c.Box("White", 1.6f, 3.75f, -0.1f, 4.4f, 4.4f, 0f, true, Mason.Side.Back); SignOn(c, "KRISTIE FOR SCRAP", V(3f, 4.07f, -0.13f), 0.3f, Ink("#2A3AA0"));
            c.At = V(5f, 0, 4.5f); c.Turn = Quaternion.Euler(0, -90f, 0); c.Box("White", -2.6f, 3.8f, -0.08f, 1.6f, 5.6f, 0f, true, Mason.Side.Back); SignOn(c, "KRISTIE\nFOR\nSCRAP", V(-0.5f, 4.7f, -0.12f), 0.52f, Ink("#2A3AA0")); c.At = Vector3.zero; c.Turn = Quaternion.identity;
            c.Box("Rust", -6f, 0, 0, -1f, 3.1f, 0.5f); c.Box("Soot", -6.05f, 3.1f, -0.1f, -1f, 3.3f, 0.6f, true, Mason.Side.None); c.Flat("Red", -1.9f, 0, -1.1f, 2.2f, -0.03f); SignOn(c, "SCRAP", V(-4f, 1.9f, -0.05f), 0.95f, Ink("#FFD23A"));
            c.Box("Yellow", -5.6f, 3.6f, 0.1f, -2.6f, 5.2f, 0.25f, true, Mason.Side.None); SignOn(c, "SCRAP", V(-4.1f, 4.4f, 0.06f), 0.8f, Ink("#222222"));
            c.Done();
            Bin(V(171.2f + Dn, 0.13f, -9.2f), 180f, "Green", 2f);
            var rng = new System.Random(4);
            for (int i = 0; i < 9; i++) Prop(i % 3 == 0 ? "Barrel" : i % 3 == 1 ? "Crate" : "Bush", V(169f + Dn + (float)rng.NextDouble() * 7f, 0f, -21f - (float)rng.NextDouble() * 12f), i * 47f);
        }

        void ShopFrontWide(Mason m, float w)
        {
            m.Box("Black", -w, 2.4f, -0.3f, w, 3.3f, 0.02f, true, Mason.Side.None); SignOn(m, "DUNIA", V(0, 2.88f, -0.34f), 0.7f, Ink("#E8C46A"));
            foreach (int s in new[] { -1, 1 }) { float a = s < 0 ? -w : 0.9f, b = s < 0 ? -0.9f : w; m.Box("Black", a, 0, -0.15f, b, 0.55f, 0.02f); m.Box("Glass", a, 0.55f, -0.06f, b, 2.4f, -0.02f, true, Mason.Side.None); for (int i = 0; i <= 3; i++) { float x = Mathf.Lerp(a + 0.08f, b - 0.08f, i / 3f); m.Box("Black", x - 0.08f, 0.55f, -0.12f, x + 0.08f, 2.4f, 0.02f); } }
        }

        // ------------------------------------------------------------ roadworks, traffic, small things

        void Roadworks()
        {
            // Half the road is dug up in front of the new flats
            Box("Dug", V(West, 0f, -Road + 0.1f), V(-82f, 0.05f, -1.2f), "Dirt");
            var m = new Mason(Geo, "Barriers", Vector3.zero, 0f) { Grime = 0f };
            int n = 0;
            for (float x = West + 1f; x < -83f; x += 2.05f) { Plastic(m, V(x, 0, -0.8f + (n % 3 - 1) * 0.08f), 0f, n++ % 2 == 0); }
            for (float z = -5.6f; z < -1.4f; z += 2.05f) Plastic(m, V(-81.6f, 0, z), 90f, n++ % 2 == 0);
            for (int i = 0; i < 6; i++) { float x = West + 2f + i * 5.6f; m.Beam("Zinc", V(x, 0.1f, -5.9f), V(x, 2.1f, -5.9f), 0.05f); m.Beam("Zinc", V(x, 2.1f, -5.9f), V(x + 3.4f, 2.1f, -5.9f), 0.05f); m.Beam("Zinc", V(x + 3.4f, 0.1f, -5.9f), V(x + 3.4f, 2.1f, -5.9f), 0.05f); for (int k = 1; k < 11; k++) m.Beam("Zinc", V(x + k * 0.31f, 0.15f, -5.9f), V(x + k * 0.31f, 2.1f, -5.9f), 0.015f, false); }
            // Kerb stones in heaps
            var rng = new System.Random(3);
            for (int i = 0; i < 14; i++) { m.At = V(West + 3f + i * 2.4f, 0.05f, -2.6f - (float)rng.NextDouble() * 1.8f); m.Turn = Quaternion.Euler(0, (float)rng.NextDouble() * 60f - 30f, 0); m.Box("Limestone", -0.5f, 0, -0.16f, 0.5f, 0.24f, 0.16f); m.At = Vector3.zero; m.Turn = Quaternion.identity; }
            NoNav(m.Done());
            NoNav(Prop("MiniDigger", V(-92f, 0.05f, -4f), 70f));
            foreach (var c in new[] { V(-79.5f, 0, -1f), V(-79.8f, 0, -3.4f), V(-80f, 0, -5.4f), V(-76f, 0, 0.6f), V(-104f, 0, 0.4f), V(-90f, 0, 0.3f) }) Prop("Cone", c, 0f);
            Board(V(-79f, 0, -2.2f), 90f, "ROAD\nCLOSED"); Board(V(-73f, 0.13f, 8.6f), 90f, "ROAD CLOSED\nLOCAL MONKEYS\nONLY");
            // Both ends of the map: the street goes on, you don't
            foreach (int e in new[] { -1, 1 })
            {
                float x = e < 0 ? West + 0.6f : East - 0.8f;
                var b = new Mason(Geo, "End", Vector3.zero, 0f) { Grime = 0f };
                for (int i = 0; i < 5; i++) Plastic(b, V(x, 0, (e < 0 ? 0.9f : -5f) + i * 2.05f), 90f, i % 2 == 0);
                NoNav(b.Done()); Board(V(x - e * 0.8f, 0, 3f), -e * 90f, "ROAD\nCLOSED");
                var h = new Mason(Geo, "Beyond", V(e < 0 ? West - 21f : East + 21f, 0, 0), 0f) { Tone = 0.85f };
                foreach (int s in new[] { -1, 1 }) { string stone = s * e > 0 ? "RedSandstone" : "BlondSandstone"; h.At = V(0, 0, s * Front0); h.Turn = Quaternion.Euler(0, s > 0 ? 0f : 180f, 0); h.Box(stone, -20f, 0, 0, 20f, 13.6f, 10f); h.Windows(-19.5f, 19.5f, 0, Floor, 14, 4, 0f, new Mason.Win { Wide = 1.1f, High = 1.9f, Sill = 0.8f, Frame = "White", Lit = 0 }, s + 3); h.Gable("Slate", stone, -20f, 20f, 0, 10f, 13.6f, 2f, 0.05f); }
                h.At = Vector3.zero; h.Turn = Quaternion.identity; NoNav(h.Done());
            }
        }

        static void Plastic(Mason m, Vector3 at, float yaw, bool red)
        {
            m.At = at; m.Turn = Quaternion.Euler(0, yaw, 0);
            string c = red ? "Red" : "White";
            m.Hexa(c, V(-1f, 0.02f, -0.24f), V(1f, 0.02f, -0.24f), V(1f, 0.32f, -0.2f), V(-1f, 0.32f, -0.2f), V(-1f, 0.02f, 0.24f), V(1f, 0.02f, 0.24f), V(1f, 0.32f, 0.2f), V(-1f, 0.32f, 0.2f)); m.Hexa(c, V(-0.98f, 0.32f, -0.2f), V(0.98f, 0.32f, -0.2f), V(0.98f, 0.85f, -0.08f), V(-0.98f, 0.85f, -0.08f), V(-0.98f, 0.32f, 0.2f), V(0.98f, 0.32f, 0.2f), V(0.98f, 0.85f, 0.08f), V(-0.98f, 0.85f, 0.08f));
            m.At = Vector3.zero; m.Turn = Quaternion.identity;
        }

        void Board(Vector3 at, float yaw, string text)
        {
            var m = new Mason(Geo, "Road sign", at, yaw - 180f) { Grime = 0f };
            m.Box("Red", -0.6f, 0.35f, -0.03f, 0.6f, 1.25f, 0.03f, true, Mason.Side.None); m.Flat("White", -0.56f, 0.39f, 0.56f, 1.21f, -0.035f); m.Flat("Red", -0.53f, 0.42f, 0.53f, 1.18f, -0.04f); foreach (int s in new[] { -1, 1 }) { m.Beam("Gunmetal", V(s * 0.5f, 0, -0.25f), V(s * 0.5f, 1.2f, 0.02f), 0.05f); m.Beam("Gunmetal", V(s * 0.5f, 0, 0.35f), V(s * 0.5f, 1.2f, 0.04f), 0.05f); }
            NoNav(m.Done());
            SignOn(m, text, V(0, 0.8f, -0.07f), text.Length > 14 ? 0.15f : 0.27f, Color.white);
        }

        static readonly Color[] Paints = { new Color(0.09f, 0.09f, 0.1f), new Color(0.62f, 0.64f, 0.67f), new Color(0.55f, 0.05f, 0.07f), new Color(0.1f, 0.22f, 0.55f), new Color(0.88f, 0.88f, 0.86f), new Color(0.33f, 0.36f, 0.4f) };
        void Wheels(Vector3 at, float yaw, int n) => Prop("Car", at, yaw, true, null, "Paint", Paints[n % 6]);

        void Traffic()
        {
            // Not many: three you can drive in the Sandbox, a few parked ones, a van and a bus at its stop.
            int n = 0;
            foreach (var c in new[] { V(42f, 0, 5f), V(98.5f, 0, 5f), V(12f, 0, -5f) }) ParkedCar(c, c.z > 0 ? 90f : -90f, Paints[n++]);
            foreach (var c in new[] { V(-20f, 0, 5f), V(-42f, 0, 5f), V(108f, 0, -5f) }) Wheels(c, c.z > 0 ? 90f : -90f, n++);
            Wheels(V(54f, 0, 30f), 0f, 3); Wheels(V(168f, 0, 5f), 90f, 1); Wheels(V(214f, 0, -5f), -90f, 2); Wheels(V(232f, 0, 27f), 25f, 5); Wheels(V(238f, 0, 32f), 200f, 0); Wheels(V(-12f, 0, -24f), 0f, 4);
            NoNav(Prop("SnubVan", V(56f, 0, 5f), 90f));
            Bus(V(79f, 0, -3.9f), -90f, "41 EASTERHOOSE");
        }

        /// <summary>A double-decker, with where it's going over the window.</summary>
        void Bus(Vector3 at, float yaw, string to)
        {
            Decker(at, yaw);
            if (Garaged) return;
            var q = Quaternion.Euler(0, yaw, 0);
            Sign(to, at + q * V(0, 2.44f, 5.4f), yaw, 0.24f, Ink("#FFB020"));
        }

        void Lights_(Vector3 at, float yaw)
        {
            var m = new Mason(Geo, "Traffic light", at, yaw - 180f) { Grime = 0f };
            m.Round("Gunmetal", Vector3.zero, 0.07f, 0.06f, 3.4f, 8); m.Box("Black", -0.17f, 2.3f, -0.24f, 0.17f, 3.3f, 0f, true, Mason.Side.None);
            string[] c = { "NeonRed", "Curtain", "Curtain" }; for (int i = 0; i < 3; i++) m.Box(c[i], -0.1f, 3f - i * 0.3f, -0.27f, 0.1f, 3.2f - i * 0.3f, -0.23f, false, Mason.Side.None);
            NoNav(m.Done());
        }

        void Plate(string street, Vector3 at, float yaw)
        {
            var m = new Mason(Geo, "Street name", at, yaw - 180f) { Grime = 0f };
            float w = 0.28f + street.Length * 0.075f; m.Box("White", -w, -0.2f, 0, w, 0.2f, 0.04f, true, Mason.Side.None); m.Done();
            SignOn(m, street, V(0, 0, -0.03f), 0.2f, Ink("#222222"));
        }

        void Bits()
        {
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 20; i++)
                {
                    float x = -100f + i * 21f + (s > 0 ? 9f : 0f);
                    StreetLight(V(x, 0.13f, s * (Road + 0.55f)), s > 0 ? 180f : 0f, new Color(1f, 0.88f, 0.66f), 9f, 0.5f);
                }
            foreach (var t in new[] { V(-61.5f, 0.13f, 7f), V(-50.5f, 0.13f, -7f), V(46.4f, 0.13f, 7f), V(57.6f, 0.13f, -7f), V(110.4f + Jn, 0.13f, 7f), V(125.6f + Jn, 0.13f, 7f), V(-8.9f, 0.13f, -7f), V(-3.9f, 0.13f, 7f) }) Lights_(t, t.z > 0 ? 270f : 90f);
            BusStop(V(88.5f, 0.13f, 8.2f), 180f); BusStop(V(-32f, 0.13f, -8.2f), 0f); BusStop(V(78.5f, 0.13f, -8.2f), 0f); BusStop(V(150f, 0.13f, -8.2f), 0f); BusStop(V(194f, 0.13f, 8.2f), 180f);
            Prop("Mailbox", V(8f, 0.13f, 8.2f), 180f);
            // Bins, boxes for the telephone wires, the round bike shed with the rainbow
            foreach (var b in new[] { V(46f, 0.13f, 7.4f), V(20f, 0.13f, -7.4f), V(70.8f, 0.13f, -7.4f), V(103f, 0.13f, 7.4f), V(-24f, 0.13f, 7.4f), V(-46f, 0.13f, -7.4f) }) { var t = new Mason(Geo, "Litter bin", b, b.z > 0 ? 0f : 180f) { Grime = 0f }; t.Box("Black", -0.33f, 0, -0.33f, 0.33f, 1.1f, 0.33f); t.Box("Gunmetal", -0.38f, 1.25f, -0.38f, 0.38f, 1.36f, 0.38f, true, Mason.Side.None); foreach (int e in new[] { -1, 1 }) t.Box("Black", e * 0.3f - 0.04f, 1.1f, -0.33f, e * 0.3f + 0.04f, 1.25f, 0.33f); t.Flat("Pink", -0.2f, 0.35f, 0.2f, 0.85f, -0.335f); NoNav(t.Done()); }
            foreach (var b in new[] { V(125f, 0.13f, 9.2f), V(54.9f, 0.13f, 17f), V(-51f, 0.13f, 9.6f), V(97f, 0.13f, -17f) }) { var t = new Mason(Geo, "Green box", b, 0f) { Grime = 0f }; t.Box("Green", -0.6f, 0, -0.25f, 0.6f, 1.35f, 0.25f); t.Flat("Black", -0.01f, 0.05f, 0.01f, 1.3f, -0.26f); NoNav(t.Done()); }
            foreach (var b in new[] { V(0f, 0.05f, 24f), V(50.4f, 0.05f, 22f), V(131f, 0.05f, 30f), V(27.6f, 0.05f, -21f), V(-75f, 0.05f, -24f) }) Bin(b, 90f, "Green", 2f);
            var k = new Mason(Geo, "Bike shed", V(63.5f, 0f, -5f), 0f) { Grime = 0f };
            string[] bow = { "Gunmetal", "Green", "Yellow", "Red", "Blue", "Red", "Yellow", "Green", "Gunmetal" };
            for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 9f, b = Mathf.PI * (i + 1) / 9f; Vector3 p = V(-1.3f, Mathf.Sin(a) * 1.25f, -Mathf.Cos(a) * 0.95f), q = V(-1.3f, Mathf.Sin(b) * 1.25f, -Mathf.Cos(b) * 0.95f), l = V(2.6f, 0, 0); k.Quad(bow[i], p, q, q + l, p + l); k.Tri("Gunmetal", V(-1.3f, 0, 0), q, p); k.Tri("Gunmetal", V(1.3f, 0, 0), p + l, q + l); }
            NoNav(k.Done());
            // Street names on the corners
            foreach (float x in new[] { -63.4f, -5.4f, 9.4f, 44.6f, 59.4f, 122.6f, 137.4f, 172.6f, 208.6f }) Plate("DUKE STREET", V(x, 4.3f, Front0 - 0.12f), 180f);
            foreach (var p in new[] { new KeyValuePair_("WESTERCRAIGS", -59.88f), new KeyValuePair_("HILLFOOT STREET", -1.88f), new KeyValuePair_("WHITEHILL STREET", 48.12f), new KeyValuePair_("ARMADALE STREET", 126.12f), new KeyValuePair_("MEADOWPARK STREET", 176.12f), new KeyValuePair_("CUMBERNAULD ROAD", 212.12f) }) Plate(p.Name, V(p.X, 4.25f, Front0 + 5f), 90f);
            foreach (var p in new[] { new KeyValuePair_("BELLGROVE STREET", -72.12f), new KeyValuePair_("SWORD STREET", -6.12f), new KeyValuePair_("THOMSON STREET", 29.88f), new KeyValuePair_("BELLFIELD STREET", 65.88f), new KeyValuePair_("GARFIELD STREET", 101.88f), new KeyValuePair_("BATHGATE STREET", 137.88f), new KeyValuePair_("WHITEVALE STREET", 173.88f), new KeyValuePair_("BLUEVALE STREET", 230.88f) }) Plate(p.Name, V(p.X, 4.25f, -Front0 - 5f), -90f);
            Plate("MILLERSTON STREET", V(259.12f, 4.25f, -Front0 - 5f), 90f); Plate("CRAIGPARK", V(-16.12f, 4.25f, Front0 + 5f), -90f);
            // A few railings at the crossing
            var r = new Mason(Geo, "Railings", Vector3.zero, 0f) { Grime = 0f };
            foreach (int s in new[] { -1, 1 }) { Railing(r, "Zinc", V(-14f, 0.13f, s * 6.6f), V(-9.4f, 0.13f, s * 6.6f), 1f, 0.22f, 0.03f); }
            Railing(r, "Zinc", V(100f + Jn, 0.13f, 6.6f), V(109f + Jn, 0.13f, 6.6f), 1f, 0.22f, 0.03f); r.Done();
        }

        struct KeyValuePair_ { public string Name; public float X; public KeyValuePair_(string n, float x) { Name = n; X = x; } }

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
    }
}
