using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Three pyramids you can climb, a sphinx with a very long nose, tunnels to a burial chamber full of gold, an oasis and a camp in the dunes.</summary>
    public class EgyptMap : CityMap
    {
        const float Big = 27f, Step = 1.15f;

        protected override void BuildGeometry()
        {
            Id = "egypt";
            Sky = new Color(0.25f, 0.5f, 0.85f);
            Horizon = new Color(0.98f, 0.86f, 0.64f);
            Ambient = new Color(0.66f, 0.6f, 0.52f);
            SunColor = new Color(1f, 0.91f, 0.72f);
            SunIntensity = 1.2f;
            SunAngles = new Vector3(40f, 35f, 0);
            Clouds = 0.12f;
            Fog = true; FogColor = new Color(0.94f, 0.83f, 0.64f); FogStart = 80f; FogEnd = 290f;
            High = 60f;

            Land((x, z) => Dunes(x, z), -150, 150, -150, 150, 3f, "Sand", (x, z) => 0.84f + 0.16f * Mathf.PerlinNoise(x * 0.05f + 3f, z * 0.05f));
            Great();
            Pyramid(V(47f, 0, 40f), 17f, 1.0f, 31);
            Pyramid(V(-46f, 0, 44f), 12f, 0.9f, 32);
            Sphinx();
            Temple();
            Oasis();
            Camp();
            Village();
            Market();
            Giant();
            Rubble();

            Spawn = new Pose(V(0, 0.1f, -46f), Quaternion.identity);
            foreach (float x in new[] { -24f, -14f, -6f, 6f, 14f, 24f }) RunnerSpawns.Add(V(x, 0.1f, -40f));
            RunnerSpawns.Add(V(38f, 0.1f, 10f)); RunnerSpawns.Add(V(-38f, 0.1f, 12f));
            MonsterSpawns.Add(V(0, 0.1f, 52f)); MonsterSpawns.Add(V(-4f, 0.15f, 12f)); MonsterSpawns.Add(V(62f, 0.1f, -10f));
            HillSpots.Add(V(0, 0.1f, -20f)); HillSpots.Add(V(3f, 0.15f, 12.5f)); HillSpots.Add(V(-42f, 0.4f, -24f));
            foreach (var p in new[] { V(3f, 0.15f, 17f), V(-4f, 0.15f, 12f), V(0, 27.5f, 12f), V(47f, 0.2f, 20f), V(-46f, 0.2f, 29f), V(40f, 0.1f, -30f), V(-52f, 0.3f, -30f), V(0, 0.1f, 46f), V(24f, 0.1f, -14f), V(-20f, 0.1f, -14f) }) ItemSpots.Add(p);
            Fence(-88, 88, -72, 82, -4, 90);
            Centre = V(0, 0, 4f);
            PlaneRoom = 50f;
            Leave(SpawnItem.Ebike, V(8f, 0.1f, -44f), 0f);
            Leave(SpawnItem.GoKart, V(-9f, 0.1f, -45f), 0f);
        }

        static float Dunes(float x, float z)
        {
            // Flat where things stand, high sand outside
            float far = Mathf.Max(Mathf.Abs(x) - 66f, Mathf.Max(-z - 52f, z - 62f)), w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 34f, far));
            float wave = Mathf.Sin(x * 0.075f + Mathf.Sin(z * 0.04f) * 1.6f) * 0.5f + 0.5f;
            float low = 0.35f * Mathf.PerlinNoise(x * 0.06f + 20f, z * 0.06f + 7f) - 0.2f;
            float pool = Mathf.Exp(-((x + 46f) * (x + 46f) + (z + 24f) * (z + 24f) * 1.7f) / 46f) * 1.5f;
            return Mathf.Min(low, 0f) - pool + w * (3f + 9f * wave + 5f * Mathf.PerlinNoise(x * 0.03f, z * 0.03f));
        }

        /// <summary>Steps all the way up, a few stones missing here and there. With a door: the passage is left open.</summary>
        void Pyramid(Vector3 at, float half, float step, int seed)
        {
            var rng = new System.Random(seed);
            int n = Mathf.FloorToInt(half / (step * 1.02f)) - 1;
            for (int part = 0; part < n; part += 9)
            {
                var m = new Mason(Geo, "Pyramid", at, 0f) { Grime = 2.5f };
                for (int i = part; i < Mathf.Min(n, part + 9); i++) Layer(m, half - i * step * 1.02f, i * step - (i == 0 ? 1f : 0f), (i + 1) * step, rng);
                m.Done();
            }
            var top = new Mason(Geo, "Capstone", at + Vector3.up * n * step, 45f);
            top.Round("Gold", Vector3.zero, step * 1.7f, 0f, step * 1.9f, 4);
            NoNav(top.Done());
        }

        static void Layer(Mason m, float h, float y0, float y1, System.Random rng)
        {
            // Every layer: four rows of big stones, each a little lighter or darker than the next
            float w = Mathf.Max(2.2f, h / 5f);
            for (int side = 0; side < 4; side++)
            {
                m.Turn = Quaternion.Euler(0, side * 90f, 0);
                int k = Mathf.Max(1, Mathf.RoundToInt(h * 2f / w));
                for (int i = 0; i < k; i++)
                {
                    float a = -h + h * 2f * i / k, b = -h + h * 2f * (i + 1) / k, push = (float)rng.NextDouble() * 0.12f;
                    m.Tone = 0.8f + (float)rng.NextDouble() * 0.2f;
                    m.Quad("PyramidStone", V(a, y0, -h + push), V(a, y1, -h + push), V(b, y1, -h + push), V(b, y0, -h + push));
                    float inner = Mathf.Max(0f, h - 1.8f);
                    m.Quad("PyramidStone", V(a, y1, -h + push), V(a * inner / h, y1, -inner), V(b * inner / h, y1, -inner), V(b, y1, -h + push));
                }
            }
            m.Turn = Quaternion.identity;
        }

        // The great one: hollow, with passages from three sides that meet in the burial chamber, and a shaft up to a second one.
        void Great()
        {
            Vector3 c = V(0, 0, 14f);
            var rng = new System.Random(30);
            const float P = 1.5f, PH = 2.9f; // the passage: half its width, and how high
            int n = Mathf.FloorToInt(Big / (Step * 1.02f)) - 1;
            for (int part = 0; part < n; part += 6)
            {
                var m = new Mason(Geo, "Great pyramid", c, 0f) { Grime = 2.5f };
                for (int i = part; i < Mathf.Min(n, part + 6); i++)
                {
                    float h = Big - i * Step * 1.02f, y0 = i * Step - (i == 0 ? 0.6f : 0f), y1 = (i + 1) * Step, w = Mathf.Max(2.2f, h / 6f);
                    bool cut = y0 < PH;
                    for (int side = 0; side < 4; side++)
                    {
                        m.Turn = Quaternion.Euler(0, side * 90f, 0);
                        bool door = cut && side != 2;
                        var spans = door ? new[] { new Vector2(-h, -P - 0.5f), new Vector2(P + 0.5f, h) } : new[] { new Vector2(-h, h) };
                        float inner = h - 1.8f;
                        foreach (var sp in spans)
                        {
                            int k = Mathf.Max(1, Mathf.RoundToInt((sp.y - sp.x) / w));
                            for (int j = 0; j < k; j++)
                            {
                                float a = Mathf.Lerp(sp.x, sp.y, (float)j / k), b = Mathf.Lerp(sp.x, sp.y, (j + 1f) / k), push = (float)rng.NextDouble() * 0.14f;
                                m.Tone = 0.8f + (float)rng.NextDouble() * 0.2f;
                                m.Quad("PyramidStone", V(a, y0, -h + push), V(a, y1, -h + push), V(b, y1, -h + push), V(b, y0, -h + push));
                                m.Quad("PyramidStone", V(a, y1, -h + push), V(Mathf.Clamp(a, -inner, inner), y1, -inner), V(Mathf.Clamp(b, -inner, inner), y1, -inner), V(b, y1, -h + push));
                            }
                        }
                    }
                }
                m.Turn = Quaternion.identity; m.Tone = 1f;
                m.Done();
            }
            var top = new Mason(Geo, "Capstone", c + Vector3.up * n * Step, 45f);
            top.Round("Gold", Vector3.zero, Step * 1.75f, 0f, Step * 2f, 4);
            NoNav(top.Done());

            // Inside: walls you see from within
            const float R = 8f, RH = 5.4f, E = Big + 0.4f;
            var g = new Mason(Geo, "Inside the pyramid", c, 0f) { Grime = 0f, Tone = 0.8f };
            g.Box("BlondSandstone", -E, -0.5f, -E, E, 0.06f, R, true, Mason.Side.Bottom);
            for (int side = 0; side < 4; side++)
            {
                g.Turn = Quaternion.Euler(0, side * 90f, 0);
                bool door = side != 2;
                if (door)
                {
                    // Passage walls, its ceiling and a frame round the way in
                    foreach (int s in new[] { -1, 1 }) g.Box("BlondSandstone", s < 0 ? -P - 0.6f : P, -0.3f, -Big - 0.5f, s < 0 ? -P : P + 0.6f, PH, -R, true, Mason.Side.None);
                    g.Box("BlondSandstone", -P - 0.6f, PH, -Big - 0.5f, P + 0.6f, PH + 0.6f, -R, true, Mason.Side.None);
                    g.Box("Limestone", -P - 1.1f, PH + 0.3f, -Big - 0.9f, P + 1.1f, PH + 1.1f, -Big + 0.4f, true, Mason.Side.None);
                    foreach (int s in new[] { -1, 1 }) g.Box("Limestone", s * (P + 0.75f) - 0.45f, -0.3f, -Big - 0.9f, s * (P + 0.75f) + 0.45f, PH + 0.4f, -Big + 0.4f, true, Mason.Side.None);
                    foreach (int s in new[] { -1, 1 }) g.Box("BlondSandstone", s < 0 ? -R : P, 0, -R - 0.4f, s < 0 ? -P : R, RH, -R, true, Mason.Side.None);
                    g.Box("BlondSandstone", -P, PH, -R - 0.4f, P, RH, -R, true, Mason.Side.None);
                }
                else g.Box("BlondSandstone", -R, 0, -R - 0.4f, R, RH, -R, true, Mason.Side.None);
                // Pictures on the walls
                for (int i = 0; i < 8; i++) { float x = i < 4 ? -7.2f + i * 1.5f : 1.9f + (i - 4) * 1.5f; Glyph(g, x + 0.35f, 1.5f, -R + 0.03f, i * 3 + side); Glyph(g, x + 0.35f, 3.2f, -R + 0.03f, i * 5 + side + 2); }
            }
            g.Turn = Quaternion.identity;
            // The ceiling leans in, with a hole and a ladder up to the king's room
            g.Box("BlondSandstone", -R, RH, -R, -1.2f, RH + 0.4f, R, true, Mason.Side.None); g.Box("BlondSandstone", 1.2f, RH, -R, R, RH + 0.4f, R, true, Mason.Side.None);
            g.Box("BlondSandstone", -1.2f, RH, -R, 1.2f, RH + 0.4f, 4.6f, true, Mason.Side.None); g.Box("BlondSandstone", -1.2f, RH, 7f, 1.2f, RH + 0.4f, R, true, Mason.Side.None);
            foreach (int e in new[] { -1, 1 }) g.Beam("Wood", V(e * 0.45f, 0, 6.9f), V(e * 0.45f, RH + 1.6f, 6.9f), 0.12f);
            for (float y = 0.4f; y < RH + 1.4f; y += 0.42f) g.Beam("Wood", V(-0.45f, y, 6.9f), V(0.45f, y, 6.9f), 0.08f);
            foreach (int e in new[] { -1, 1 }) { g.Box("BlondSandstone", e < 0 ? -5.4f : 5f, RH + 0.4f, -5f, e < 0 ? -5f : 5.4f, RH + 4f, R, true, Mason.Side.None); }
            g.Box("BlondSandstone", -5f, RH + 0.4f, -5.4f, 5f, RH + 4f, -5f, true, Mason.Side.None); g.Box("BlondSandstone", -5f, RH + 0.4f, 7.6f, 5f, RH + 4f, 8f, true, Mason.Side.None); g.Box("BlondSandstone", -5.4f, RH + 4f, -5.4f, 5.4f, RH + 4.4f, 8f, true, Mason.Side.None);
            // Coffin, gold, pillars
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { g.Box("Limestone", a * 4.6f - 0.6f, 0, b * 4.6f - 0.6f, a * 4.6f + 0.6f, 0.4f, b * 4.6f + 0.6f); g.Round("Limestone", V(a * 4.6f, 0.4f, b * 4.6f), 0.46f, 0.4f, RH - 1f, 12); g.Round("Gold", V(a * 4.6f, RH - 0.7f, b * 4.6f), 0.42f, 0.75f, 0.7f, 12); }
            g.Box("Limestone", -1.3f, 0, -2.2f, 1.3f, 0.35f, 2.2f); g.Box("Gold", -0.85f, 0.35f, -1.8f, 0.85f, 1.15f, 1.8f);
            g.Hexa("Gold", V(-0.85f, 1.15f, -1.8f), V(0.85f, 1.15f, -1.8f), V(0.45f, 1.55f, -1.6f), V(-0.45f, 1.55f, -1.6f), V(-0.85f, 1.15f, 1.8f), V(0.85f, 1.15f, 1.8f), V(0.45f, 1.55f, 1.6f), V(-0.45f, 1.55f, 1.6f));
            for (int i = 0; i < 5; i++) g.Box("Blue", -0.86f, 0.45f + i * 0.14f, -1.81f, 0.86f, 0.5f + i * 0.14f, 1.81f, false, Mason.Side.None);
            for (int i = 0; i < 9; i++) { float a = i * 0.7f, d = 6.3f + i % 3 * 0.4f; Vector3 p = V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); if (Mathf.Abs(p.x) < 2f || Mathf.Abs(p.z) < 2f) continue; g.Round("Gold", p, 0.8f, 0.05f, 0.5f, 9); g.Round("Planter", p + V(0.7f, 0, 0.5f), 0.18f, 0.3f, 0.6f, 9); }
            g.Box("Gold", -1.1f, RH + 0.4f, -4.4f, 1.1f, RH + 0.9f, -3.2f); g.Box("Gold", -1.1f, RH + 0.9f, -4.4f, 1.1f, RH + 2.9f, -4.1f); g.Box("RoyalRed", -0.8f, RH + 0.9f, -4.1f, 0.8f, RH + 1f, -3.3f);
            g.Done();
            foreach (int s in new[] { -1, 1 }) { Torch(c + V(s * 1.45f, 1.9f, -12f)); Torch(c + V(s * 1.45f, 1.9f, -20f)); Torch(c + V(s * 14f, 1.9f, -1.45f)); Torch(c + V(s * 21f, 1.9f, 1.45f)); Torch(c + V(s * 4.6f, 2.4f, -4.05f)); Torch(c + V(s * 4.6f, 2.4f, 4.05f)); }
            Lamp(c + V(0, 4.2f, 0), new Color(1f, 0.72f, 0.36f), 14f, 1.6f); Lamp(c + V(0, RH + 3f, 0), new Color(1f, 0.75f, 0.4f), 11f, 1.5f);
        }

        static void Glyph(Mason m, float x, float y, float z, int k)
        {
            // Bananas, eyes, monkeys: cut into the wall and painted
            string[][] all = { new[] { "..yy", ".yy.", "yy..", "yyy.", ".yyy" }, new[] { ".uuu.", "uwkwu", ".uuu.", "..u..", ".uu.." }, new[] { ".bb..", "bbbb.", ".bbnn", ".bb.n", ".bb..", "bb.b." }, new[] { "r...r", ".r.r.", "..r..", ".r.r.", "r...r" }, new[] { "ggg", ".g.", "ggg", ".g.", ".g." } };
            var a = all[k % all.Length];
            for (int r = 0; r < a.Length; r++)
                for (int c = 0; c < a[r].Length; c++)
                {
                    char ch = a[r][c];
                    if (ch == '.') continue;
                    string mat = ch == 'y' ? "Gold" : ch == 'u' ? "Blue" : ch == 'w' ? "White" : ch == 'k' ? "Black" : ch == 'b' ? "Leather" : ch == 'n' ? "Pink" : ch == 'r' ? "RoyalRed" : "Green";
                    float s = 0.2f, px = x + c * s, py = y + (a.Length - 1 - r) * s;
                    // seen from inside, so looking the other way
                    m.Quad(mat, V(px + s, py, z), V(px + s, py + s, z), V(px, py + s, z), V(px, py, z), false);
                }
        }

        void Torch(Vector3 p)
        {
            var m = new Mason(Geo, "Torch", p, 0f) { Grime = 0f };
            m.Round("Wood", V(0, -0.3f, 0), 0.03f, 0.05f, 0.4f, 6); m.Round("Gold", V(0, 0.08f, 0), 0.07f, 0.1f, 0.12f, 8); m.Round("Flame", V(0, 0.18f, 0), 0.08f, 0f, 0.3f, 6, false); m.Round("BlastCore", V(0, 0.18f, 0), 0.04f, 0f, 0.18f, 5, false);
            m.Done();
            Lamp(p + V(0, 0.5f, 0), new Color(1f, 0.62f, 0.25f), 8f, 1.3f);
        }

        void Sphinx()
        {
            // Lying down, looking at you. The nose hasn't fallen off: there's just too much of it.
            var m = new Mason(Geo, "Sphinx", V(30f, 0, -24f), 0f) { Grime = 2f };
            const string S = "PyramidStone";
            m.Box("BlondSandstone", -5.5f, -0.5f, -9f, 5.5f, 0.5f, 13f);
            m.Hexa(S, V(-3.1f, 0.5f, -2f), V(3.1f, 0.5f, -2f), V(2.4f, 5f, -1f), V(-2.4f, 5f, -1f), V(-3.4f, 0.5f, 12f), V(3.4f, 0.5f, 12f), V(2.3f, 4.3f, 11f), V(-2.3f, 4.3f, 11f));
            foreach (int s in new[] { -1, 1 })
            {
                m.Hexa(S, V(s * 2.6f - 0.9f, 0.5f, -8.2f), V(s * 2.6f + 0.9f, 0.5f, -8.2f), V(s * 2.6f + 0.8f, 1.7f, -7.9f), V(s * 2.6f - 0.8f, 1.7f, -7.9f), V(s * 2.6f - 1f, 0.5f, 0), V(s * 2.6f + 1f, 0.5f, 0), V(s * 2.6f + 0.9f, 2.4f, 0), V(s * 2.6f - 0.9f, 2.4f, 0));
                for (int i = 0; i < 3; i++) m.Box("Soot", s * 2.6f - 0.5f + i * 0.45f, 0.5f, -8.25f, s * 2.6f - 0.42f + i * 0.45f, 1.2f, -8.1f, false);
                m.Hexa(S, V(s * 3.6f - 1.2f, 0.5f, 6f), V(s * 3.6f + 1.2f, 0.5f, 6f), V(s * 3.3f + 0.8f, 3.4f, 7f), V(s * 3.3f - 0.8f, 3.4f, 7f), V(s * 3.6f - 1.2f, 0.5f, 12f), V(s * 3.6f + 1.2f, 0.5f, 12f), V(s * 3.3f + 0.8f, 3.2f, 11.4f), V(s * 3.3f - 0.8f, 3.2f, 11.4f));
                // The cloth on its head, with stripes
                for (int i = 0; i < 7; i++) { float y = 4.3f + i * 0.62f, o = 2.75f - i * 0.17f; m.Tone = i % 2 == 0 ? 1f : 0.86f; m.Hexa(i % 2 == 0 ? "Gold" : "Blue", V(s * 1.5f, y, -2.6f), V(s * o, y, -2f), V(s * (o - 0.17f), y + 0.62f, -2f), V(s * 1.5f, y + 0.62f, -2.6f), V(s * 1.5f, y, 0.6f), V(s * o, y, 0.6f), V(s * (o - 0.17f), y + 0.62f, 0.6f), V(s * 1.5f, y + 0.62f, 0.6f)); }
                m.Tone = 1f;
                m.Round("White", V(s * 0.72f, 6.95f, -3.0f), 0.3f, 0.3f, 0.34f, 12, false); m.Box("Black", s * 0.72f - 0.13f, 7f, -3.36f, s * 0.72f + 0.13f, 7.24f, -3.2f, false, Mason.Side.None); m.Box("Black", s * 0.72f - 0.42f, 7.36f, -3.2f, s * 0.72f + 0.42f, 7.46f, -2.9f, false, Mason.Side.None);
            }
            m.Box(S, -1.55f, 4.6f, -2.95f, 1.55f, 8.7f, 0.8f, true, Mason.Side.None); m.Hexa("Gold", V(-1.7f, 8.1f, -3.05f), V(1.7f, 8.1f, -3.05f), V(1.2f, 9.2f, -2.4f), V(-1.2f, 9.2f, -2.4f), V(-1.7f, 8.1f, 0.9f), V(1.7f, 8.1f, 0.9f), V(1.2f, 9.2f, 0.4f), V(-1.2f, 9.2f, 0.4f));
            // A real proboscis
            m.Hexa(S, V(-0.62f, 5.0f, -4.5f), V(0.62f, 5.0f, -4.5f), V(0.55f, 6.0f, -4.6f), V(-0.55f, 6.0f, -4.6f), V(-0.5f, 5.9f, -2.9f), V(0.5f, 5.9f, -2.9f), V(0.36f, 7.3f, -2.9f), V(-0.36f, 7.3f, -2.9f));
            m.Hexa(S, V(-0.45f, 4.5f, -4.3f), V(0.45f, 4.5f, -4.3f), V(0.62f, 5.0f, -4.5f), V(-0.62f, 5.0f, -4.5f), V(-0.4f, 4.6f, -3.6f), V(0.4f, 4.6f, -3.6f), V(0.55f, 5.6f, -3.3f), V(-0.55f, 5.6f, -3.3f));
            m.Box("Soot", -0.8f, 5.15f, -2.97f, 0.8f, 5.24f, -2.9f, false, Mason.Side.None);
            m.Box("Gold", -0.2f, 3.1f, -3.2f, 0.2f, 4.7f, -2.8f, true, Mason.Side.None);
            m.Done();
        }

        void Temple()
        {
            // What's left of a temple: two rows of columns, some of them broken, in front of the great pyramid
            for (int i = 0; i < 5; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = -34f + i * 4.6f; bool broken = (i * 3 + s) % 4 == 0;
                    var m = new Mason(Geo, "Column", V(s * 6f, 0, z), i * 31f) { Grime = 2f };
                    m.Box("Limestone", -0.95f, -0.3f, -0.95f, 0.95f, 0.4f, 0.95f);
                    m.Round("BlondSandstone", V(0, 0.4f, 0), 0.68f, 0.58f, broken ? 2.2f + i * 0.4f : 5.2f, 14);
                    if (!broken) { m.Round("BlondSandstone", V(0, 5.6f, 0), 0.6f, 1.05f, 0.9f, 14); foreach (float y in new[] { 1.4f, 3.2f, 4.9f }) m.Round(y < 2f ? "Blue" : y < 4f ? "RoyalRed" : "Gold", V(0, y, 0), 0.675f, 0.665f, 0.3f, 14, false); }
                    m.Done();
                }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) if ((i * 3 + s) % 4 != 0 && ((i + 1) * 3 + s) % 4 != 0) Box("Beam", V(s * 6f - 0.8f, 6.5f, -34f + i * 4.6f - 0.8f), V(s * 6f + 0.8f, 7.5f, -34f + (i + 1) * 4.6f + 0.8f), "BlondSandstone");
            Box("Way", V(-3f, -0.4f, -40f), V(3f, 0.05f, -12.6f), "Limestone");
            foreach (int s in new[] { -1, 1 })
            {
                // Two needles by the door
                var m = new Mason(Geo, "Obelisk", V(s * 9.5f, 0, -15.5f), 0f) { Grime = 2f };
                m.Box("Limestone", -1f, -0.3f, -1f, 1f, 0.7f, 1f); m.Hexa("RedSandstone", V(-0.7f, 0.7f, -0.7f), V(0.7f, 0.7f, -0.7f), V(0.42f, 10f, -0.42f), V(-0.42f, 10f, -0.42f), V(-0.7f, 0.7f, 0.7f), V(0.7f, 0.7f, 0.7f), V(0.42f, 10f, 0.42f), V(-0.42f, 10f, 0.42f));
                m.Turn = Quaternion.Euler(0, 45f, 0); m.Round("Gold", V(0, 10f, 0), 0.6f, 0f, 1.1f, 4); m.Turn = Quaternion.identity;
                m.Done();
            }
        }

        void Oasis()
        {
            Vector3 c = V(-46f, 0, -24f);
            Box("Water", c + V(-8f, -0.62f, -6f), c + V(8f, -0.5f, 6f), "Water", false, false);
            for (int i = 0; i < 11; i++) { float a = i * 0.571f; Vector3 p = c + V(Mathf.Cos(a) * (10.5f + i % 3), 0, Mathf.Sin(a) * (7.8f + i % 2)); p.y = Dunes(p.x, p.z) - 0.05f; Prop("Palm", p, i * 70f).transform.localScale = Vector3.one * (1.1f + i % 3 * 0.18f); }
            for (int i = 0; i < 12; i++) { float a = i * 0.52f + 0.2f; Vector3 p = c + V(Mathf.Cos(a) * 9f, 0, Mathf.Sin(a) * 6.6f); p.y = Dunes(p.x, p.z); Prop(i % 2 == 0 ? "Fern" : "Bush", p, i * 50f, false); }
            Leave(SpawnItem.Banana, c + V(0, 0.4f, -10f), 0f);
        }

        void Camp()
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = V(-26f - i % 2 * 9f, 0.02f, -46f + i / 2 * 9f - 4f);
                var m = new Mason(Geo, "Tent", p, 20f + i * 70f) { Grime = 0f };
                string a = i % 2 == 0 ? "Sail" : "Banner", b = i % 2 == 0 ? "RoyalRed" : "Sail";
                for (int k = 0; k < 6; k++)
                {
                    float x0 = -2.4f + k * 0.8f, x1 = x0 + 0.8f; string t = k % 2 == 0 ? a : b;
                    m.Hexa(t, V(x0, 0, -2.2f), V(x1, 0, -2.2f), V(x1, 0.05f, -2.24f), V(x0, 0.05f, -2.24f), V(x0, 2.7f, 0), V(x1, 2.7f, 0), V(x1, 2.76f, 0), V(x0, 2.76f, 0));
                    m.Hexa(t, V(x1, 0, 2.2f), V(x0, 0, 2.2f), V(x0, 0.05f, 2.24f), V(x1, 0.05f, 2.24f), V(x1, 2.7f, 0), V(x0, 2.7f, 0), V(x0, 2.76f, 0), V(x1, 2.76f, 0));
                }
                foreach (int s in new[] { -1, 1 }) m.Beam("Wood", V(s * 2.3f, 0, 0), V(s * 2.3f, 2.9f, 0), 0.09f);
                m.Box("Banner", -2.2f, 0, -1.6f, 2.2f, 0.03f, 1.6f, false);
                m.Done();
                Prop("Crate", p + V(3.4f, 0, 1f), i * 30f); Prop("Barrel", p + V(3.2f, 0, 2.1f), 0f);
            }
            var f = new Mason(Geo, "Fire", V(-30f, 0, -43f), 0f) { Grime = 0f };
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; f.Round("CaveRock", V(Mathf.Cos(a) * 0.7f, -0.05f, Mathf.Sin(a) * 0.7f), 0.2f, 0.12f, 0.24f, 6); }
            for (int i = 0; i < 3; i++) f.Beam("Bark", V(Mathf.Cos(i * 2.1f) * 0.5f, 0.05f, Mathf.Sin(i * 2.1f) * 0.5f), V(0, 0.45f, 0), 0.1f);
            f.Round("Flame", V(0, 0.1f, 0), 0.26f, 0f, 0.8f, 7, false); f.Round("BlastCore", V(0, 0.1f, 0), 0.14f, 0f, 0.5f, 6, false);
            f.Done();
            Lamp(V(-30f, 1f, -43f), new Color(1f, 0.6f, 0.25f), 8f, 1.2f);
            // The diggers left their things: planks up the side of the second pyramid
            var d = new Mason(Geo, "Diggers", V(47f, 0, 40f), 0f) { Grime = 0f };
            for (int i = 0; i < 5; i++) { float x = i % 2 == 0 ? -3f : 3f; Vector3 a = V(-x, 1f + i * 2.04f, -16.6f + i * 2.04f), b = V(x, 3.04f + i * 2.04f, -14.6f + i * 2.04f); d.Beam("Plank", a, b, 0.9f, true, 0.1f); }
            d.Done();
            Prop("MineCart", V(38f, 0.05f, 16f), 30f); Prop("Pickaxe", V(40.5f, 0.3f, 16f), 70f, false);
        }

        /// <summary>Houses of mud bricks: a room inside, stairs up the side, roofs near enough to jump between.</summary>
        void Village()
        {
            House(V(47f, 0, -44f), 0f, 6f, 5.4f, 3.3f, 0); House(V(55.5f, 0, -45f), 0f, 5.4f, 6f, 5.2f, 1); House(V(46.5f, 0, -23f), 180f, 5.6f, 5.6f, 3.1f, 2);
            House(V(62f, 0, -35f), -90f, 6f, 5.4f, 3.4f, 3); House(V(55.5f, 0, -21.5f), 180f, 6f, 5.4f, 4.4f, 4); House(V(63f, 0, -26f), -90f, 5f, 5f, 3f, 5);
            // The well in the middle
            var m = new Mason(Geo, "Well", V(53f, 0, -33f), 0f) { Grime = 0.6f };
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5f; m.Turn = Quaternion.Euler(0, i * 36f, 0); m.Tone = 0.86f + i % 3 * 0.07f; m.Box("Limestone", -0.42f, -0.3f, -1.35f, 0.42f, 0.8f, -1.0f); }
            m.Turn = Quaternion.identity; m.Tone = 1f;
            m.Round("Water", V(0, -0.3f, 0), 1.05f, 1.05f, 0.55f, 10);
            foreach (int s in new[] { -1, 1 }) m.Beam("Bark", V(s * 1.3f, 0, 0), V(s * 1.3f, 2.4f, 0), 0.16f);
            m.Beam("Bark", V(-1.5f, 2.4f, 0), V(1.5f, 2.4f, 0), 0.14f); m.Beam("Rope", V(0.2f, 2.4f, 0), V(0.2f, 1.1f, 0), 0.04f, false); m.Round("Wood", V(0.2f, 0.8f, 0), 0.16f, 0.2f, 0.32f, 9, false);
            m.Done(false);
            foreach (var p in new[] { V(58f, 0, -39f), V(49f, 0, -28.5f), V(66f, 0, -43f), V(41.5f, 0, -47.5f) }) Prop("Palm", V(p.x, Dunes(p.x, p.z) - 0.05f, p.z), p.x * 40f).transform.localScale = Vector3.one * (1f + p.x % 3f * 0.1f);
        }

        /// <summary>Its door looks at +Z before it's turned.</summary>
        void House(Vector3 at, float yaw, float wide, float deep, float high, int seed)
        {
            string clay = seed % 3 == 0 ? "HouseA" : seed % 3 == 1 ? "BlondSandstone" : "Limestone", cloth = new[] { "Blue", "RoyalRed", "Green" }[seed % 3];
            var m = new Mason(Geo, "Mud house", at, yaw) { Grime = 1.6f };
            float w = wide / 2, d = deep / 2; const float T = 0.32f, DW = 0.75f, DH = 2.25f;
            m.Box(clay, -w, -0.4f, -d, w, high, -d + T);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(clay, s < 0 ? -w : w - T, -0.4f, -d + T, s < 0 ? -w + T : w, high, d - T);
                m.Box(clay, s < 0 ? -w : DW, -0.4f, d - T, s < 0 ? -DW : w, high, d);
                // Windows with shutters, painted on: they're too small to climb through anyway
                m.Box("Curtain", s * (w * 0.62f) - 0.3f, 1.3f, d, s * (w * 0.62f) + 0.3f, 2.0f, d + 0.01f, false, Mason.Side.None);
                foreach (int k in new[] { -1, 1 }) m.Box(cloth, s * (w * 0.62f) + k * 0.46f - 0.15f, 1.25f, d, s * (w * 0.62f) + k * 0.46f + 0.15f, 2.05f, d + 0.06f, false, Mason.Side.None);
            }
            m.Box(clay, -DW, DH, d - T, DW, high, d, true, Mason.Side.None);
            m.Box("Plank", -DW - 0.16f, DH, d, DW + 0.16f, DH + 0.16f, d + 0.1f, false, Mason.Side.None);
            m.Box("Plank", -w, high, -d, w, high + 0.2f, d, true, Mason.Side.None);
            // The ends of the roof beams stick out, and a low wall runs round the roof (open where the stairs come up)
            for (float x = -w + 0.5f; x < w; x += 0.85f) m.Beam("Bark", V(x, high - 0.12f, d - 0.1f), V(x, high - 0.12f, d + 0.42f), 0.15f, false);
            const float P = 0.55f; float r = high + 0.2f;
            m.Box(clay, -w, r, d - 0.25f, w, r + P, d); m.Box(clay, -w, r, -d, w, r + P, -d + 0.25f); m.Box(clay, -w, r, -d + 0.25f, -w + 0.25f, r + P, d - 0.25f); m.Box(clay, w - 0.25f, r, -d + 1.5f, w, r + P, d - 0.25f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) if (a < 0 || b > 0) m.Box(clay, a * (w - 0.2f) - 0.22f, r + P, b * (d - 0.2f) - 0.22f, a * (w - 0.2f) + 0.22f, r + P + 0.3f, b * (d - 0.2f) + 0.22f);
            // Stairs along the right side, up to the back corner
            int steps = Mathf.RoundToInt(r / 0.27f); float run = Mathf.Min(deep + 1.6f, steps * 0.3f), z0 = -d + 1.4f + run - 1.4f;
            for (int i = 0; i < steps; i++) { float za = z0 - run * i / steps + 0.0f, zb = z0 - run * (i + 1) / steps; m.Box(clay, w, -0.4f, zb, w + 1.1f, r * (i + 1) / steps, za); }
            m.Box(clay, w, -0.4f, -d - 0.02f - 0f, w + 1.1f, r, Mathf.Min(-d + 0.02f, z0 - run + 0.02f));
            // Inside: a rug, a bench along the wall, pots
            m.Box(cloth, -1.2f, 0.0f, -0.9f, 1.2f, 0.04f, 0.9f, false); m.Box("Gold", -1.0f, 0.041f, -0.7f, 1.0f, 0.046f, 0.7f, false); m.Box(cloth, -0.8f, 0.047f, -0.5f, 0.8f, 0.052f, 0.5f, false);
            m.Box(clay, -w + T, 0, -d + T, w - T, 0.45f, -d + T + 0.6f); m.Box("Sail", -w + T + 0.2f, 0.45f, -d + T + 0.05f, w - T - 0.2f, 0.52f, -d + T + 0.58f);
            Pot(m, V(w - 0.85f, 0, d - 0.9f), 1f); Pot(m, V(-w + 0.8f, 0, d - 0.8f), 0.75f); Pot(m, V(-DW - 0.75f, 0, d + 0.5f), 1.1f); Pot(m, V(-w + 0.7f, r, -d + 0.7f), 0.9f);
            // Washing, or a sunshade, on the roof
            if (seed % 2 == 0)
            {
                foreach (int a in new[] { -1, 1 }) m.Beam("Bark", V(a * (w - 0.5f), r, 0), V(a * (w - 0.5f), r + 1.9f, 0), 0.08f);
                m.Beam("Rope", V(-w + 0.5f, r + 1.85f, 0), V(w - 0.5f, r + 1.85f, 0), 0.025f, false);
                for (int i = 0; i < 4; i++) { float x = -w + 0.9f + i * (wide - 2.2f) / 4f; string c = i % 2 == 0 ? "Sail" : cloth; m.Quad(c, V(x, r + 0.75f, 0.05f), V(x, r + 1.84f, 0), V(x + 0.75f, r + 1.84f, 0), V(x + 0.75f, r + 0.75f, 0.05f), false); m.Quad(c, V(x + 0.75f, r + 0.75f, 0.05f), V(x + 0.75f, r + 1.84f, 0), V(x, r + 1.84f, 0), V(x, r + 0.75f, 0.05f), false); }
            }
            else Shade(m, 0, r, 0, w - 0.4f, d - 0.6f, 2f, cloth);
            m.Done();
            Lamp(at + Vector3.up * (high - 0.6f), new Color(1f, 0.78f, 0.5f), 8f, 1.3f);
        }

        static void Pot(Mason m, Vector3 at, float s)
        {
            m.Round("Planter", at, 0.16f * s, 0.32f * s, 0.34f * s, 10); m.Round("Planter", at + V(0, 0.34f * s, 0), 0.32f * s, 0.15f * s, 0.26f * s, 10); m.Round("Planter", at + V(0, 0.6f * s, 0), 0.14f * s, 0.2f * s, 0.1f * s, 10, false);
            m.Round("Sail", at + V(0, 0.29f * s, 0), 0.325f * s, 0.325f * s, 0.07f * s, 10, false, false);
        }

        /// <summary>Four poles with a striped cloth that sags in the middle.</summary>
        static void Shade(Mason m, float x, float y, float z, float w, float d, float high, string cloth)
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("Bark", V(x + a * w, y, z + b * d), V(x + a * w, y + high + (b < 0 ? 0.35f : 0f), z + b * d), 0.08f);
            const int N = 6;
            for (int i = 0; i < N; i++) for (int k = 0; k < 3; k++)
            {
                float x0 = x - w - 0.1f + (w * 2 + 0.2f) * i / N, x1 = x - w - 0.1f + (w * 2 + 0.2f) * (i + 1) / N, t0 = k / 3f, t1 = (k + 1) / 3f;
                float h0 = y + high + 0.35f * (1 - t0) - 0.7f * t0 * (1 - t0), h1 = y + high + 0.35f * (1 - t1) - 0.7f * t1 * (1 - t1), z0 = z - d + d * 2 * t0, z1 = z - d + d * 2 * t1;
                string c = i % 2 == 0 ? cloth : "Sail";
                m.Quad(c, V(x0, h0, z0), V(x0, h1, z1), V(x1, h1, z1), V(x1, h0, z0)); m.Quad(c, V(x1, h0 - 0.02f, z0), V(x1, h1 - 0.02f, z1), V(x0, h1 - 0.02f, z1), V(x0, h0 - 0.02f, z0));
            }
        }

        /// <summary>Stalls along the way in: rugs, pots, fruit and gold that isn't gold.</summary>
        void Market()
        {
            for (int i = 0; i < 6; i++)
            {
                bool left = i % 2 == 0;
                Vector3 p = V(left ? 13.5f : 20.5f, 0, -45f + i / 2 * 6.2f);
                var m = new Mason(Geo, "Stall", p, left ? 90f : -90f) { Grime = 0f };
                string cloth = new[] { "RoyalRed", "Blue", "Gold", "Green", "Orange", "Purple" }[i];
                Shade(m, 0, 0, 0, 1.9f, 1.25f, 2.15f, cloth);
                m.Box("Plank", -1.7f, 0, 0.35f, 1.7f, 0.85f, 1.05f); m.Box(cloth, -1.75f, 0.85f, 0.3f, 1.75f, 0.9f, 1.1f, false); m.Box(cloth, -1.75f, 0.45f, 1.06f, 1.75f, 0.9f, 1.1f, false, Mason.Side.None);
                for (int k = 0; k < 5; k++)
                {
                    float x = -1.4f + k * 0.7f;
                    if (i % 3 == 0) { m.Round("Rope", V(x, 0.9f, 0.7f), 0.2f, 0.26f, 0.16f, 9, false); m.Round(k % 2 == 0 ? "Orange" : "Banana", V(x, 1.0f, 0.7f), 0.23f, 0.05f, 0.2f, 8, false); }
                    else if (i % 3 == 1) Pot(m, V(x, 0.9f, 0.7f), 0.55f);
                    else { m.Turn = Quaternion.Euler(0, 90f, 0); m.Turn = Quaternion.identity; m.Round(new[] { "Blue", "RoyalRed", "Gold" }[k % 3], V(x, 0.9f, 0.7f), 0.13f, 0.13f, 0.75f, 9, false); }
                }
                Pot(m, V(-2.2f, 0, -0.6f), 1.15f); Pot(m, V(-2.0f, 0, 0.15f), 0.8f);
                m.Done(false);
                Prop("Crate", p + Quaternion.Euler(0, left ? 90f : -90f, 0) * V(1.1f, 0, -0.7f), i * 37f);
            }
        }

        /// <summary>A giant that fell over a long time ago: a face half in the sand, a hand, and its feet still standing.</summary>
        void Giant()
        {
            const string S = "RedSandstone";
            var m = new Mason(Geo, "Giant's head", V(-18f, -0.75f, -22.5f), -37f) { Grime = 2.5f };
            m.At = V(0, 0.4f, 0); m.Turn = Quaternion.Euler(-24f, 0, 17f);
            m.Hexa(S, V(-1.35f, 0, -1.3f), V(1.35f, 0, -1.3f), V(1.6f, 3.4f, -1.4f), V(-1.6f, 3.4f, -1.4f), V(-1.4f, 0, 1.6f), V(1.4f, 0, 1.6f), V(1.6f, 3.4f, 1.6f), V(-1.6f, 3.4f, 1.6f));
            m.Hexa(S, V(-1.9f, 3.3f, -1.6f), V(1.9f, 3.3f, -1.6f), V(1.35f, 4.7f, -0.9f), V(-1.35f, 4.7f, -0.9f), V(-1.9f, 3.3f, 1.8f), V(1.9f, 3.3f, 1.8f), V(1.35f, 4.7f, 1.4f), V(-1.35f, 4.7f, 1.4f));
            foreach (int s in new[] { -1, 1 })
            {
                m.Hexa("BlondSandstone", V(s * 1.95f - 0.45f, -0.4f, -0.7f), V(s * 1.95f + 0.45f, -0.4f, -0.7f), V(s * 1.8f + 0.35f, 3.6f, -0.9f), V(s * 1.8f - 0.35f, 3.6f, -0.9f), V(s * 1.95f - 0.45f, -0.4f, 1.6f), V(s * 1.95f + 0.45f, -0.4f, 1.6f), V(s * 1.8f + 0.35f, 3.6f, 1.6f), V(s * 1.8f - 0.35f, 3.6f, 1.6f));
                m.Hexa(S, V(s * 0.72f - 0.55f, 2.72f, -1.75f), V(s * 0.72f + 0.55f, 2.72f, -1.75f), V(s * 0.72f + 0.55f, 2.95f, -1.7f), V(s * 0.72f - 0.55f, 2.95f, -1.7f), V(s * 0.72f - 0.55f, 2.7f, -1.3f), V(s * 0.72f + 0.55f, 2.7f, -1.3f), V(s * 0.72f + 0.55f, 3f, -1.3f), V(s * 0.72f - 0.55f, 3f, -1.3f));
                m.Box("Soot", s * 0.72f - 0.42f, 2.28f, -1.46f, s * 0.72f + 0.42f, 2.6f, -1.3f, false, Mason.Side.None); m.Box("Limestone", s * 0.72f - 0.16f, 2.32f, -1.5f, s * 0.72f + 0.16f, 2.56f, -1.4f, false, Mason.Side.None);
            }
            m.Hexa(S, V(-0.5f, 0.75f, -2.5f), V(0.5f, 0.75f, -2.5f), V(0.42f, 1.5f, -2.55f), V(-0.42f, 1.5f, -2.55f), V(-0.45f, 1.2f, -1.3f), V(0.45f, 1.2f, -1.3f), V(0.26f, 2.7f, -1.35f), V(-0.26f, 2.7f, -1.35f));
            m.Box("Soot", -0.75f, 0.62f, -1.4f, 0.75f, 0.74f, -1.25f, false, Mason.Side.None);
            m.Turn = Quaternion.identity; m.At = Vector3.zero;
            m.Done();
            // The hand, reaching out of the sand
            var h = new Mason(Geo, "Giant's hand", V(-23.5f, -0.4f, -19f), 35f) { Grime = 2.5f };
            h.Turn = Quaternion.Euler(-18f, 0, 0);
            h.Hexa(S, V(-0.75f, -0.4f, -0.4f), V(0.75f, -0.4f, -0.4f), V(1f, 1.6f, -0.45f), V(-1f, 1.6f, -0.45f), V(-0.75f, -0.4f, 0.4f), V(0.75f, -0.4f, 0.4f), V(1f, 1.6f, 0.4f), V(-1f, 1.6f, 0.4f));
            for (int i = 0; i < 4; i++) { float x = -0.76f + i * 0.51f, l = i == 0 || i == 3 ? 1.1f : 1.5f; if (i == 3) l = 0.5f; h.Beam(S, V(x, 1.5f, 0), V(x * 1.1f, 1.5f + l * 0.6f, -0.1f), 0.44f); if (i < 3) h.Beam(S, V(x * 1.1f, 1.5f + l * 0.55f, -0.1f), V(x * 1.12f, 1.5f + l, -0.5f), 0.4f); }
            h.Beam(S, V(0.9f, 0.5f, 0), V(1.7f, 1.35f, -0.25f), 0.46f);
            h.Turn = Quaternion.identity; h.Done();
            // The feet are where he stood
            var f = new Mason(Geo, "Giant's feet", V(-25f, 0, -30f), -90f) { Grime = 2f };
            f.Box("Limestone", -2.4f, -0.4f, -2.4f, 2.4f, 0.8f, 2.2f);
            foreach (int s in new[] { -1, 1 })
            {
                f.Hexa(S, V(s * 1.1f - 0.65f, 0.8f, -2.1f), V(s * 1.1f + 0.65f, 0.8f, -2.1f), V(s * 1.1f + 0.6f, 1.25f, -1.9f), V(s * 1.1f - 0.6f, 1.25f, -1.9f), V(s * 1.1f - 0.6f, 0.8f, 1.3f), V(s * 1.1f + 0.6f, 0.8f, 1.3f), V(s * 1.1f + 0.5f, 1.9f, 1.2f), V(s * 1.1f - 0.5f, 1.9f, 1.2f));
                f.Round(S, V(s * 1.1f, 1.4f, 0.6f), 0.62f, 0.7f, s < 0 ? 2.6f : 1.5f, 10);
                for (int k = 0; k < 4; k++) f.Box("Soot", s * 1.1f - 0.39f + k * 0.26f - 0.02f, 0.8f, -2.12f, s * 1.1f - 0.39f + k * 0.26f + 0.02f, 1.2f, -1.7f, false);
            }
            f.Done();
        }

        void Rubble()
        {
            var rng = new System.Random(4);
            for (int i = 0; i < 34; i++)
            {
                float x = -60f + (float)rng.NextDouble() * 120f, z = -48f + (float)rng.NextDouble() * 104f;
                if (Mathf.Abs(x) < 31f && z > -16f && z < 45f || Mathf.Abs(x - 47f) < 19f && z > 20f || Mathf.Abs(x + 46f) < 14f && (z > 30f || z < -8f) || Mathf.Abs(x) < 9f || x > 11f && z < -8f || x > 40f && z < 8f || x < -9f && x > -27f && z < -16f) continue;
                float s = 0.5f + (float)rng.NextDouble() * 0.9f;
                var m = new Mason(Geo, "Fallen stone", V(x, Dunes(x, z) - 0.15f, z), rng.Next(360)) { Tone = 0.8f + (float)rng.NextDouble() * 0.2f };
                m.Turn = Quaternion.Euler(rng.Next(-14, 14), 0, rng.Next(-14, 14));
                m.Box("PyramidStone", -s, -0.3f, -s * 0.7f, s, s * 1.1f, s * 0.7f);
                m.Done();
            }
        }
    }
}
