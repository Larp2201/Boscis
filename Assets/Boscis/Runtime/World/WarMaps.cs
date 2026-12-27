using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The three battlefields. The reds start in the south (-Z), the blues in the north, and the three flags stand in a row between them,
    /// west to east. The ground is one height function; everything else asks it where the ground is.
    /// </summary>
    public abstract class WarMap : CityMap
    {
        protected readonly Bulk Trees = new Bulk(), Stones = new Bulk();
        protected static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        protected static float Away(float x, float z, float cx, float cz) => Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
        protected static float Bumps(float x, float z, float size) => Mathf.PerlinNoise(x * size + 31.7f, z * size + 12.3f);
        protected abstract float Up(float x, float z);
        protected Vector3 On(float x, float z, float up = 0f) => V(x, Up(x, z) + up, z);
        /// <summary>A mirror image for the other side: everything both armies have, twice.</summary>
        protected static readonly int[] Both = { -1, 1 };

        /// <summary>Stands on the ground here.</summary>
        protected GameObject Set(string model, float x, float z, float yaw, bool solid = true, float sink = 0f, Color? paint = null) =>
            Prop(model, On(x, z, -sink), yaw, solid, null, paint.HasValue ? "Paint" : null, paint);

        protected void Fir(float x, float z, float s, int seed)
        {
            Vector3 p = On(x, z);
            Trees.Fir(p, s, seed);
            Trunk(p, 0.3f * s, 3f * s);
        }
        protected void Rock(float x, float z, float s, int seed) { Vector3 p = On(x, z); Stones.Rock(p, s, seed); Bulk.Hit(Geo, p, s * 0.72f, s * 0.9f); }
        protected void Trunk(Vector3 p, float r, float high) => Bulk.Hit(Geo, p, r, high);

        protected void Army(float z)
        {
            foreach (int s in Both)
            {
                Camps.Add(On(0, s * z, 0.1f));
                foreach (float x in new[] { -9f, 0f, 9f }) RunnerSpawns.Add(On(x, s * z, 0.1f));
            }
            MonsterSpawns.AddRange(new[] { On(0, -z + 26f, 0.1f), On(0, z - 26f, 0.1f) });
            Spawn = new Pose(On(0, -z, 0.1f), Quaternion.identity);
        }

        protected static readonly Color[] Dyes = { new Color(0.62f, 0.05f, 0.05f), new Color(0.07f, 0.16f, 0.52f) };
        /// <summary>The colours of the two sides.</summary>
        public static Color Dye(int side) => Dyes[side < 0 ? 0 : 1];
        /// <summary>A long flag on a pole, in the colour of whose camp it is.</summary>
        protected void Standard(float x, float z, float yaw, int side, float high = 4.6f)
        {
            var m = new Mason(Geo, "Standard", On(x, z), yaw);
            m.Round("Bark", V(0, -0.4f, 0), 0.07f, 0.05f, high + 0.4f, 6);
            m.Beam("Bark", V(-0.1f, high - 0.15f, 0), V(1.0f, high - 0.15f, 0), 0.05f, false);
            string cloth = side < 0 ? "RoyalRed" : "PaintBlue";
            for (int i = 0; i < 4; i++)
            {
                float a = high - 0.2f - i * 0.7f, b = a - 0.7f, za = Mathf.Sin(i * 1.4f) * 0.09f, zb = Mathf.Sin((i + 1) * 1.4f) * 0.09f;
                m.Quad(cloth, V(0.08f, a, za), V(0.98f, a, za), V(0.94f, b, zb), V(0.1f, b, zb), false);
                m.Quad(cloth, V(0.98f, a, za), V(0.08f, a, za), V(0.1f, b, zb), V(0.94f, b, zb), false);
            }
            NoNav(m.Done(false));
        }

        /// <summary>Pointed logs in a row, on the ground whatever it does.</summary>
        protected void Palisade(Vector2 a, Vector2 b, float high = 2.3f)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.36f));
            Vector2 mid = (a + b) * 0.5f;
            var m = new Mason(Geo, "Palisade", On(mid.x, mid.y), 0f);
            Vector3 foot = On(mid.x, mid.y);
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)i / n);
                float h = high + 0.25f * Mathf.Sin(i * 2.7f);
                Vector3 at = On(p.x, p.y) - foot;
                m.Tone = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(i * 1.9f));
                m.Round("Bark", at + V(0, -0.4f, 0), 0.18f, 0.17f, h + 0.4f, 5, false, false);
                m.Round("Plank", at + V(0, h, 0), 0.17f, 0.01f, 0.34f, 5, false, false);
            }
            m.Tone = 1f;
            m.Done(false);
            // One smooth wall to bump into, instead of forty logs.
            int k = Mathf.Max(1, Mathf.RoundToInt(len / 4f));
            for (int i = 0; i < k; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)i / k), q = Vector2.Lerp(a, b, (i + 1f) / k), c = (p + q) * 0.5f;
                float lo = Mathf.Min(Up(p.x, p.y), Up(q.x, q.y));
                var w = BoxAt("Logs", V(c.x, lo + high * 0.5f, c.y), V((q - p).magnitude, high + 0.6f, 0.34f), -Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg, "Bark", false);
                w.GetComponent<Renderer>().enabled = false;
            }
        }

        protected void Greenery()
        {
            if (Trees.Count > 0) Trees.Done(Geo, "Trees");
            if (Stones.Count > 0) Stones.Done(Geo, "Stones");
        }
    }

    // ==================================================================== Japan

    /// <summary>A valley in the snow: a shrine on a hill, a frozen lake with red bridges, a village with a pagoda.</summary>
    public class ShrineMap : WarMap
    {
        const float Lake = 20f, Isle = 9.2f;

        protected override float Up(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 62f, Mathf.Abs(z) - 72f), wall = Smooth(0f, 46f, edge);
            float h = Bumps(x, z, 0.045f) * 1.5f - 0.5f + wall * (24f + 22f * Bumps(x, z, 0.028f)) + (wall > 0f ? 5f * wall * Bumps(x, z, 0.11f) : 0f);
            // The hill of the shrine, flat on top.
            float d = Away(x, z * 0.92f, -42f, 0);
            h = Mathf.Lerp(h, 7.4f, 1f - Smooth(14f, 33f, d));
            // The village stands on even ground.
            h = Mathf.Lerp(h, 0.5f, 1f - Smooth(15f, 24f, Away(x, z, 43f, 0)));
            // The lake, and the island in the middle.
            float l = Away(x, z, 2f, 0);
            h = Mathf.Lerp(h, -1.7f, 1f - Smooth(Lake - 3f, Lake + 2.5f, l));
            h = Mathf.Lerp(h, 0.55f, 1f - Smooth(Isle, Isle + 2.6f, l));
            // The camps are trodden flat.
            foreach (int s in Both) h = Mathf.Lerp(h, 0.4f, 1f - Smooth(11f, 20f, Away(x * 0.8f, z, 0, s * 60f)));
            return h;
        }

        protected override void BuildGeometry()
        {
            Id = "war_japan"; Snowy = true;
            Sky = new Color(0.52f, 0.60f, 0.74f);
            Horizon = new Color(0.90f, 0.86f, 0.86f);
            Ambient = new Color(0.62f, 0.66f, 0.76f);
            SunColor = new Color(1f, 0.86f, 0.74f);
            SunIntensity = 0.95f;
            SunAngles = new Vector3(24f, 62f, 0);
            Clouds = 0.75f;
            Fog = true; FogColor = new Color(0.78f, 0.81f, 0.88f); FogStart = 30f; FogEnd = 150f;
            High = 50f;

            Land(Up, -116, 116, -126, 126, 2f, "Snow", (x, z) => 0.86f + 0.14f * Bumps(x, z, 0.09f));
            Ice();
            foreach (int s in Both) Bridge(s);
            Shrine();
            Village();
            foreach (int s in Both) Camp(s);
            Woods();

            Army(60f);
            HillSpots.Add(On(-38f, 0, 0.1f)); HillSpots.Add(On(2f, 0, 0.1f)); HillSpots.Add(On(33f, 0, 0.1f));
            foreach (var p in new[] { On(-52f, 8f, 0.1f), On(-52f, -8f, 0.1f), On(20f, 18f, 0.1f), On(20f, -18f, 0.1f), On(50f, 12f, 0.1f), On(-20f, 40f, 0.1f), On(-20f, -40f, 0.1f), On(2f, 3f, 0.1f) }) ItemSpots.Add(p);
            Fence(-60, 60, -70, 70, -4, 60);
            Centre = On(2f, 0);
            PlaneRoom = 40f;
            Roam = new Bounds(V(0, 5f, 0), V(124f, 40f, 144f));
            RoamDetail = 0.25f;
        }

        protected override void AfterBuild() { var s = Dynamic.gameObject.AddComponent<Weather>(); s.What = Weather.Kind.Snow; s.Much = 95f; }

        void Ice()
        {
            var m = new Mason(Geo, "Ice", V(2f, 0, 0), 0f);
            m.Round("LakeIce", V(0, -0.75f, 0), Lake + 1f, Lake + 1f, 0.5f, 40);
            m.Done();
            var rng = new System.Random(4);
            for (int i = 0; i < 12; i++)
            {
                // Cracks and slabs that froze on their side.
                float a = i * 0.5236f + (float)rng.NextDouble() * 0.3f, r = 13.5f + (float)rng.NextDouble() * 4f;
                if (Mathf.Abs(Mathf.Cos(a)) < 0.35f) continue;
                BoxAt("Slab", V(2f + Mathf.Cos(a) * r, -0.15f, Mathf.Sin(a) * r), V(1.3f + (float)rng.NextDouble(), 0.3f, 0.8f), i * 53f, "Ice", false).transform.Rotate(12f - i % 5 * 6f, 0, 9f);
            }
        }

        /// <summary>A red bridge that goes up and down again.</summary>
        void Bridge(int side)
        {
            const int N = 12;
            const float W = 1.7f;
            float z0 = Isle - 1.2f, z1 = Lake + 4f;
            var m = new Mason(Geo, "Bridge", V(2f, 0, 0), side < 0 ? 180f : 0f);
            System.Func<float, float> high = t => Mathf.Lerp(0.55f, Up(2f, side * z1) + 0.05f, t) + Mathf.Sin(t * Mathf.PI) * 2.1f;
            for (int i = 0; i < N; i++)
            {
                float a = (float)i / N, b = (i + 1f) / N, za = Mathf.Lerp(z0, z1, a), zb = Mathf.Lerp(z0, z1, b), ya = high(a), yb = high(b);
                m.Tone = 0.85f + 0.15f * (i % 2);
                m.Hexa("Plank", V(-W, ya - 0.18f, za), V(W, ya - 0.18f, za), V(W, yb - 0.18f, zb), V(-W, yb - 0.18f, zb), V(-W, ya, za), V(W, ya, za), V(W, yb, zb), V(-W, yb, zb));
                m.Tone = 1f;
                foreach (int s in Both)
                {
                    m.Beam("Red", V(s * W, ya + 0.75f, za), V(s * W, yb + 0.75f, zb), 0.12f);
                    m.Beam("Red", V(s * W, ya + 0.38f, za), V(s * W, yb + 0.38f, zb), 0.07f, false);
                    if (i % 2 == 0) m.Box("Red", s * W - 0.08f, ya - 0.2f, za - 0.08f, s * W + 0.08f, ya + 0.95f, za + 0.08f);
                    if (i % 4 == 0) { m.Round("OldGold", V(s * W, ya + 0.95f, za), 0.1f, 0.02f, 0.2f, 6, false); m.Box("Bark", s * W - 0.13f, -1.6f, za - 0.13f, s * W + 0.13f, ya - 0.1f, za + 0.13f); }
                }
            }
            m.Done();
        }

        /// <summary>A roof the way they make them: it curves, the corners look up, snow on top.</summary>
        static void Roof(Mason m, float x, float z, float y, float over, float high, float top, bool snow = true)
        {
            const int N = 5;
            for (int side = 0; side < 4; side++)
            {
                m.Turn = Quaternion.Euler(0, side * 90f, 0);
                float wide = side % 2 == 0 ? x : z, deep = side % 2 == 0 ? z : x;
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < N; i++)
                    {
                        if (layer == 1 && (!snow || i == N - 1 && top <= 0f)) continue;
                        float a = (float)i / N, b = (i + 1f) / N;
                        System.Func<float, float> inn = t => Mathf.Lerp(over, top - Mathf.Min(x, z), t), rise = t => high * (0.35f * t + 0.65f * t * t);
                        float wa = wide + inn(a), wb = wide + inn(b), da = deep + inn(a), db = deep + inn(b), lift = layer == 0 ? 0f : 0.09f, ya = y + rise(a) + lift, yb = y + rise(b) + lift;
                        float ca = 0.5f * (1f - a) * (1f - a) * (over > 0.8f ? 1f : 0.6f), cb = 0.5f * (1f - b) * (1f - b) * (over > 0.8f ? 1f : 0.6f), t0 = wa * 0.55f, t1 = wb * 0.55f;
                        string mat = layer == 0 ? "Slate" : "Snow";
                        if (layer == 1) { wa *= 0.94f; wb *= 0.96f; da -= 0.18f; t0 *= 0.94f; t1 *= 0.96f; }
                        // The corners, and the straight part between them.
                        m.Quad(mat, V(-wa, ya + ca, -da), V(-wb, yb + cb, -db), V(-t1, yb, -db), V(-t0, ya, -da), layer == 0);
                        m.Quad(mat, V(-t0, ya, -da), V(-t1, yb, -db), V(t1, yb, -db), V(t0, ya, -da), layer == 0);
                        m.Quad(mat, V(t0, ya, -da), V(t1, yb, -db), V(wb, yb + cb, -db), V(wa, ya + ca, -da), layer == 0);
                        if (layer == 0 && i == 0)
                        {
                            m.Quad("Bark", V(-t0, ya - 0.16f, -da), V(-t0, ya, -da), V(t0, ya, -da), V(t0, ya - 0.16f, -da), false);
                            m.Quad("Bark", V(-wa, ya + ca - 0.16f, -da), V(-wa, ya + ca, -da), V(-t0, ya, -da), V(-t0, ya - 0.16f, -da), false);
                            m.Quad("Bark", V(t0, ya - 0.16f, -da), V(t0, ya, -da), V(wa, ya + ca, -da), V(wa, ya + ca - 0.16f, -da), false);
                            // Seen from underneath.
                            float ix = wide, iz = deep;
                            m.Quad("Plank", V(-ix, y + 0.1f, -iz), V(-wa, ya + ca - 0.16f, -da), V(-t0, ya - 0.16f, -da), V(-ix * 0.55f, y + 0.1f, -iz), false);
                            m.Quad("Plank", V(-ix * 0.55f, y + 0.1f, -iz), V(-t0, ya - 0.16f, -da), V(t0, ya - 0.16f, -da), V(ix * 0.55f, y + 0.1f, -iz), false);
                            m.Quad("Plank", V(ix * 0.55f, y + 0.1f, -iz), V(t0, ya - 0.16f, -da), V(wa, ya + ca - 0.16f, -da), V(ix, y + 0.1f, -iz), false);
                        }
                    }
            }
            m.Turn = Quaternion.identity;
            if (top > 0f) m.Box("Snow", -(x - Mathf.Min(x, z) + top), y + high - 0.05f, -(z - Mathf.Min(x, z) + top), x - Mathf.Min(x, z) + top, y + high + 0.08f, z - Mathf.Min(x, z) + top);
        }

        /// <summary>Posts with white walls between them; the doors (bits: S W N E) stay open.</summary>
        static void Walls(Mason m, float x, float z, float y, float high, int doors, string post = "Red")
        {
            for (int side = 0; side < 4; side++)
            {
                m.Turn = Quaternion.Euler(0, side * 90f, 0);
                float w = side % 2 == 0 ? x : z, d = side % 2 == 0 ? z : x, gap = (doors & (1 << side)) != 0 ? 1.15f : 0f;
                foreach (int s in Both)
                {
                    if (gap <= 0f && s > 0) break;
                    float a = gap <= 0f ? -w : s < 0 ? -w : gap, b = gap <= 0f ? w : s < 0 ? -gap : w;
                    m.Box("Wall", a, y, -d, b, y + high, -d + 0.14f);
                    m.Box("Bark", a, y, -d - 0.03f, b, y + 0.16f, -d + 0.17f);
                    // Paper windows, warm light behind them.
                    int n = Mathf.Max(1, Mathf.FloorToInt((b - a) / 1.7f));
                    for (int i = 0; i < n; i++)
                    {
                        float c = Mathf.Lerp(a, b, (i + 0.5f) / n);
                        if (high < 1.9f) continue;
                        m.Flat("NightGlow", c - 0.45f, y + 0.95f, c + 0.45f, y + 1.75f, -d - 0.015f);
                        for (int k = -1; k <= 1; k++) m.Flat("Bark", c + k * 0.3f - 0.02f, y + 0.95f, c + k * 0.3f + 0.02f, y + 1.75f, -d - 0.025f);
                        m.Flat("Bark", c - 0.5f, y + 1.33f, c + 0.5f, y + 1.37f, -d - 0.025f); m.Flat("Bark", c - 0.5f, y + 0.9f, c + 0.5f, y + 0.96f, -d - 0.025f); m.Flat("Bark", c - 0.5f, y + 1.74f, c + 0.5f, y + 1.8f, -d - 0.025f);
                    }
                }
                if (gap > 0f) m.Box("Wall", -gap, y + 2.15f, -d, gap, y + high, -d + 0.14f);
                m.Box(post, -w - 0.12f, y, -d - 0.12f, -w + 0.12f, y + high, -d + 0.12f);
                m.Box(post, -w - 0.12f, y + high - 0.2f, -d - 0.06f, w + 0.12f, y + high, -d + 0.2f);
                if (gap > 0f) foreach (int s in Both) m.Box(post, s * gap - 0.09f, y, -d - 0.06f, s * gap + 0.09f, y + high, -d + 0.18f);
            }
            m.Turn = Quaternion.identity;
        }

        void Shrine()
        {
            Vector3 at = V(-51f, 7.4f, 0);
            var m = new Mason(Geo, "Shrine", at, 0f) { Grime = 1.6f };
            m.Box("Limestone", -5.4f, -1f, -7f, 5.4f, 0.55f, 7f);
            m.Stairs("Limestone", -2.2f, 2.2f, V(0, 0, 0), 1.2f, 0.55f, 3);
            m.Done();
            m = new Mason(Geo, "Shrine steps", at + V(5.4f, 0, 0), -90f);
            m.Stairs("Limestone", -2.4f, 2.4f, V(0, -0.02f, -1.2f), 1.2f, 0.57f, 3);
            m.Done();
            m = new Mason(Geo, "Shrine hall", at + V(-1.2f, 0.55f, 0), 0f) { Grime = 1.6f };
            m.Box("Deck", -3.1f, 0, -4.6f, 3.1f, 0.06f, 4.6f);
            Walls(m, 3.1f, 4.6f, 0.05f, 2.9f, 1 << 3);
            Roof(m, 3.1f, 4.6f, 2.95f, 1.7f, 2.7f, 0.35f);
            foreach (int s in Both) m.Box("OldGold", -0.1f, 5.7f, s * 1.75f - 0.06f, 0.1f, 6.4f, s * 1.75f + 0.06f, false);
            // Inside: an altar with a golden monkey's worth of things on it.
            m.Box("RoyalRed", -2.7f, 0, -1.3f, -1.7f, 0.85f, 1.3f);
            m.Box("OldGold", -2.6f, 0.85f, -0.35f, -1.9f, 0.95f, 0.35f);
            m.Done();
            Prop("MonkeyFigure", at + V(-3.5f, 1.52f, 0), 90f, false);
            Prop("ShipBell", at + V(2.1f, 3.2f, 0), 90f);
            Lamp(at + V(-1.6f, 2.6f, 0), new Color(1f, 0.72f, 0.4f), 8f, 1.3f);
            foreach (int s in Both)
            {
                Prop("StoneLantern", at + V(6.6f, 0, s * 3.4f), 0f); Lamp(at + V(6.6f, 1.5f, s * 3.4f), new Color(1f, 0.66f, 0.32f), 5f, 1.1f);
                // The way up from each camp, through red gates.
                Vector2 low = new Vector2(-22f, s * 37f), top = new Vector2(-37f, s * 11f);
                float yaw = Mathf.Atan2(top.x - low.x, top.y - low.y) * Mathf.Rad2Deg;
                for (int i = 0; i < 5; i++) { Vector2 p = Vector2.Lerp(low, top, i / 4f); Set("Torii", p.x, p.y, yaw, true, 0.25f); }
                for (int i = 0; i < 4; i++)
                {
                    Vector2 p = Vector2.Lerp(low, top, (i + 0.5f) / 4f), q = new Vector2(top.y - low.y, low.x - top.x).normalized * (i % 2 == 0 ? 3.6f : -3.6f);
                    Set("StoneLantern", p.x + q.x, p.y + q.y, yaw);
                }
                Set("Torii", -30f, s * 3.2f, 90f, true, 0.2f).transform.localScale = Vector3.one * 0.72f;
            }
        }

        void Village()
        {
            // The pagoda: three floors, each a bit smaller, and a spire.
            Vector3 at = On(51f, 0);
            var m = new Mason(Geo, "Pagoda", at, 0f) { Grime = 1.6f };
            m.Box("Limestone", -4.9f, -0.8f, -4.9f, 4.9f, 0.3f, 4.9f);
            float y = 0.3f, w = 3.7f;
            for (int i = 0; i < 3; i++)
            {
                float h = i == 0 ? 3f : 2.1f;
                m.Box("Deck", -w - 0.4f, y, -w - 0.4f, w + 0.4f, y + 0.08f, w + 0.4f);
                Walls(m, w, w, y + 0.08f, h, i == 0 ? 15 : 0);
                Roof(m, w, w, y + h + 0.05f, 1.55f, 1.25f, w - 0.75f, true);
                y += h + 1.25f;
                w -= 0.75f;
            }
            Roof(m, w, w, y - 0.2f, 1.2f, 1.7f, 0.05f);
            m.Round("OldGold", V(0, y + 1.3f, 0), 0.12f, 0.04f, 2.6f, 6);
            for (int i = 0; i < 5; i++) m.Round("OldGold", V(0, y + 1.8f + i * 0.34f, 0), 0.34f - i * 0.05f, 0.34f - i * 0.05f, 0.07f, 10);
            m.Done();
            m = new Mason(Geo, "Pagoda steps", at, 0f);
            for (int side = 0; side < 4; side++) { m.Turn = Quaternion.Euler(0, side * 90f, 0); m.Stairs("Limestone", -1.6f, 1.6f, V(0, -0.02f, -5.7f), 0.8f, 0.32f, 2); }
            m.Done();
            Prop("WarDrum", at + V(0, 0.4f, 0), 90f);
            Lamp(at + V(0, 2.6f, 0), new Color(1f, 0.7f, 0.38f), 8f, 1.3f);
            House(On(37f, 15.5f), 190f, 1); House(On(37f, -15.5f), -10f, 2); House(On(25f, 23f), 160f, 3); House(On(25f, -23f), 20f, 4);
            foreach (int s in Both)
            {
                Set("StoneLantern", 45f, s * 5.6f, 0); Set("StoneLantern", 28f, s * 8f, 0);
                Set("Wagon", 30f, s * 12.5f, s * 70f, true);
                Set("Crate", 43.5f, s * 9.2f, 12f); Set("Barrel", 44.6f, s * 9.6f, 0);
                Lamp(On(45f, s * 5.6f, 1.5f), new Color(1f, 0.66f, 0.32f), 5f, 1.1f);
            }
            // Bamboo behind the pagoda.
            var rng = new System.Random(8);
            var bam = new Mason(Geo, "Bamboo", On(54f, 0), 0f);
            for (int i = 0; i < 70; i++)
            {
                float x = -4f + (float)rng.NextDouble() * 10f, z = (i % 2 == 0 ? 1f : -1f) * (8.5f + (float)rng.NextDouble() * 13f), h = 5f + (float)rng.NextDouble() * 3.5f;
                Vector3 foot = On(54f + x, z) - On(54f, 0), lean = V((float)rng.NextDouble() - 0.5f, h, (float)rng.NextDouble() - 0.5f);
                bam.Tone = 0.75f + 0.25f * (float)rng.NextDouble();
                bam.Beam("NeonGreen" == "" ? "Leaf" : "Moss", foot + V(0, -0.2f, 0), foot + lean, 0.1f, i % 3 == 0);
                for (int k = 0; k < 4; k++) { Vector3 c = foot + lean * (0.55f + k * 0.13f), d = Quaternion.Euler(0, k * 97f + i * 31f, 0) * V(0.9f, -0.12f, 0); bam.Tri("Leaf", c, c + d + V(0, 0.12f, 0), c + d * 0.8f + V(0, -0.14f, 0.1f), false); bam.Tri("Leaf", c, c + d * 0.8f + V(0, -0.14f, 0.1f), c + d + V(0, 0.12f, 0), false); }
            }
            NoNav(bam.Done(false));
        }

        /// <summary>A farmhouse with a steep roof. You can go in.</summary>
        void House(Vector3 at, float yaw, int seed)
        {
            var m = new Mason(Geo, "House", at, yaw) { Grime = 1.8f };
            m.Box("Deck", -3.4f, -0.8f, -2.6f, 3.4f, 0.14f, 2.6f);
            Walls(m, 3.4f, 2.6f, 0.14f, 2.3f, 1 | 4, "Bark");
            // Thatch, then snow.
            foreach (int layer in new[] { 0, 1 })
            {
                float o = layer == 0 ? 0f : 0.12f, over = 0.95f - o * 2f;
                m.Gable(layer == 0 ? "Rope" : "Snow", "Plank", -3.4f - over + o, 3.4f + over - o, -2.6f - over, 2.6f + over, 2.36f + o * 1.1f, 3.1f, 0.05f);
            }
            m.Box("Bark", -0.5f, 0.14f, 1.2f, 0.5f, 0.42f, 2.1f);
            m.Done();
            Vector3 fire = at + Quaternion.Euler(0, yaw, 0) * V(-1.9f, 0, 0.5f);
            Prop("LunchTable", at + Quaternion.Euler(0, yaw, 0) * V(-1.7f, 0.14f, 0.9f), yaw + 90f).transform.localScale = V(0.7f, 0.55f, 0.7f);
            if (seed % 2 == 0) Prop("Katana", at + Quaternion.Euler(0, yaw, 0) * V(2.9f, 1.3f, 2.38f), yaw, false).transform.localRotation = Quaternion.Euler(0, yaw, 78f);
            Lamp(fire + V(0, 1.9f, 0), new Color(1f, 0.64f, 0.34f), 6f, 1.2f);
        }

        void Camp(int s)
        {
            float z = s * 60f;
            Set("Tent", -10f, z + s * 4f, s < 0 ? 20f : 160f, true, 0, Dye(s)); Set("Tent", 10f, z + s * 4f, s < 0 ? -20f : 200f, true, 0, Dye(s)); Set("Tent", 0, z + s * 8f, s < 0 ? 0f : 180f, true, 0, Dye(s));
            Set("WarDrum", -5f, z + s * 3f, 30f); Set("Brazier", 5f, z + s * 2f, 0);
            foreach (float x in new[] { -14f, -5f, 5f, 14f }) Standard(x, z - s * 7f, s < 0 ? 0f : 180f, s);
            Palisade(new Vector2(-19f, z - s * 8f), new Vector2(-7f, z - s * 10f)); Palisade(new Vector2(7f, z - s * 10f), new Vector2(19f, z - s * 8f));
            Lamp(On(5f, z + s * 2f, 2.1f), new Color(1f, 0.6f, 0.3f), 9f, 1.4f);
            Set("Crate", 13f, z - s * 1f, 20f); Set("Barrel", 14f, z, 0); Set("CutlassRack", -14f, z - s * 1f, 60f);
        }

        void Woods()
        {
            var rng = new System.Random(77);
            int put = 0;
            for (int i = 0; i < 900 && put < 210; i++)
            {
                float x = -84f + (float)rng.NextDouble() * 168f, z = -96f + (float)rng.NextDouble() * 192f;
                bool outside = Mathf.Abs(x) > 60f || Mathf.Abs(z) > 70f;
                // Inside only here and there, never where people walk most.
                if (!outside && (rng.NextDouble() > 0.24 || Away(x, z, 2f, 0) < 27f || Away(x, z, 43f, 0) < 27f || Away(x, z, -44f, 0) < 17f || Mathf.Abs(z) > 48f && Mathf.Abs(x) < 23f || Mathf.Abs(x - 2f) < 6f)) continue;
                bool gate = false;
                foreach (int s in Both) for (int k = 0; k <= 8; k++) if (Away(x, z, Mathf.Lerp(-18f, -40f, k / 8f), s * Mathf.Lerp(42f, 8f, k / 8f)) < 5.5f) gate = true;
                if (gate) continue;
                Fir(x, z, 0.85f + (float)rng.NextDouble() * 0.75f, i);
                put++;
            }
            for (int i = 0; i < 34; i++)
            {
                float x = -56f + (float)rng.NextDouble() * 112f, z = (i % 2 == 0 ? 1f : -1f) * (25f + (float)rng.NextDouble() * 22f);
                if (Away(x, z, 43f, 0) < 26f || Mathf.Abs(x - 2f) < 4f) continue;
                Rock(x, z, 0.9f + (float)rng.NextDouble() * 1.5f, i + 50);
            }
            Greenery();
        }
    }

    // ==================================================================== the trenches

    /// <summary>Mud, wire and two trenches that look at each other; between them a farm, a dead tank and what's left of a church.</summary>
    public class TrenchMap : WarMap
    {
        struct Dig { public Vector2 A, B; public float From, To, Half; public bool Main; }
        readonly List<Dig> _digs = new List<Dig>();
        struct Hole { public float X, Z, R, Deep; }
        readonly List<Hole> _holes = new List<Hole>();

        static float Off(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 d = b - a;
            t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (p - a - d * t).magnitude;
        }

        protected override float Up(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 60f, Mathf.Abs(z) - 62f), wall = Smooth(0f, 40f, edge);
            float h = Bumps(x, z, 0.07f) * 0.9f + Bumps(x, z, 0.23f) * 0.32f - 0.6f + wall * (6f + 9f * Bumps(x, z, 0.04f));
            foreach (var c in _holes)
            {
                float d = Away(x, z, c.X, c.Z) / c.R;
                if (d > 1.7f) continue;
                h += d < 1f ? -c.Deep * (1f - d * d) + 0.28f * d * d : 0.28f * (1f - Smooth(1f, 1.7f, d));
            }
            float deep = 0f;
            var p = new Vector2(x, z);
            foreach (var g in _digs)
            {
                float t, d = Off(p, g.A, g.B, out t);
                if (d > g.Half + 1.1f) continue;
                deep = Mathf.Max(deep, Mathf.Lerp(g.From, g.To, t) * (1f - Smooth(g.Half, g.Half + 0.95f, d)));
            }
            // Trenches have an even floor, and an even edge.
            if (deep > 0f) h = Mathf.Lerp(h, -deep, Mathf.Clamp01(deep / 0.7f));
            return h;
        }

        /// <summary>Is there another trench here (then no boards)?</summary>
        bool Joins(Vector2 p, int but)
        {
            for (int i = 0; i < _digs.Count; i++) { float t; if (i != but && Off(p, _digs[i].A, _digs[i].B, out t) < _digs[i].Half + 0.35f && Mathf.Lerp(_digs[i].From, _digs[i].To, t) > 0.15f) return true; }
            return false;
        }

        const float Deep = 1.75f;
        static readonly Vector2[] Zig = { new Vector2(-52f, 31f), new Vector2(-40f, 27f), new Vector2(-28f, 32f), new Vector2(-15f, 27f), new Vector2(-3f, 32f), new Vector2(10f, 27f), new Vector2(23f, 32f), new Vector2(36f, 27f), new Vector2(50f, 31f) };

        protected override void BuildGeometry()
        {
            Id = "war_trench";
            Sky = new Color(0.40f, 0.42f, 0.45f);
            Horizon = new Color(0.66f, 0.60f, 0.52f);
            Ambient = new Color(0.52f, 0.51f, 0.50f);
            SunColor = new Color(1f, 0.84f, 0.64f);
            SunIntensity = 0.72f;
            SunAngles = new Vector3(28f, 118f, 0);
            Clouds = 0.95f;
            Fog = true; FogColor = new Color(0.55f, 0.52f, 0.48f); FogStart = 22f; FogEnd = 110f;
            High = 45f;

            foreach (int s in Both)
            {
                System.Func<Vector2, Vector2> v = p => new Vector2(p.x * s, p.y * s);
                for (int i = 0; i + 1 < Zig.Length; i++) _digs.Add(new Dig { A = v(Zig[i]), B = v(Zig[i + 1]), From = Deep, To = Deep, Half = 1.25f, Main = true });
                // Ways forward (up, out of it), and back to the camp.
                foreach (var w in new[] { new Vector4(-40f, 27f, -38f, 18.5f), new Vector4(-15f, 27f, -16f, 18.5f), new Vector4(10f, 27f, 9f, 18.5f), new Vector4(36f, 27f, 37f, 18.5f), new Vector4(-52f, 31f, -56f, 24f), new Vector4(50f, 31f, 55f, 24f) })
                    _digs.Add(new Dig { A = v(new Vector2(w.x, w.y)), B = v(new Vector2(w.z, w.w)), From = Deep, To = -0.2f, Half = 1.15f });
                foreach (var w in new[] { new Vector4(-28f, 32f, -14f, 46f), new Vector4(-3f, 32f, 0f, 45f), new Vector4(23f, 32f, 14f, 46f) })
                    _digs.Add(new Dig { A = v(new Vector2(w.x, w.y)), B = v(new Vector2(w.z, w.w)), From = Deep, To = -0.2f, Half = 1.15f });
            }
            var rng = new System.Random(14);
            _holes.Add(new Hole { X = 0, Z = 0, R = 9.5f, Deep = 1.5f });
            for (int i = 0; i < 400 && _holes.Count < 34; i++)
            {
                float x = -54f + (float)rng.NextDouble() * 108f, z = -20f + (float)rng.NextDouble() * 40f, r = 1.8f + (float)rng.NextDouble() * 2.8f;
                bool ok = Away(x, z, -36f, 0) > 12f + r && Away(x, z, 36f, 0) > 12f + r;
                foreach (var c in _holes) if (Away(x, z, c.X, c.Z) < c.R + r + 0.6f) ok = false;
                foreach (var g in _digs) { float t; if (Off(new Vector2(x, z), g.A, g.B, out t) < r + 2.6f) ok = false; }
                if (ok) _holes.Add(new Hole { X = x, Z = z, R = r, Deep = r * 0.36f });
            }

            Land(Up, -100, 100, -102, 102, 1f, "Dirt", (x, z) => 0.62f + 0.3f * Bumps(x, z, 0.16f));
            for (int i = 0; i < _digs.Count; i++) Line(i);
            Wire(rng);
            Tank();
            Farm();
            Church();
            foreach (int s in Both) Camp(s);
            Rest(rng);

            Army(54f);
            HillSpots.Add(On(-36f, 0, 0.1f)); HillSpots.Add(On(0, 0, 0.1f)); HillSpots.Add(On(36f, 0, 0.1f));
            foreach (var p in new[] { On(-41f, 3f, 0.2f), On(41f, 4f, 0.2f), On(3f, 32f, 0.1f), On(-3f, -32f, 0.1f), On(-28f, 32f, 0.1f), On(28f, -32f, 0.1f), On(0, 4f, 0.1f), On(20f, 12f, 0.1f) }) ItemSpots.Add(p);
            Fence(-58, 58, -60, 60, -5, 55);
            Centre = On(0, 0);
            PlaneRoom = 40f;
            Roam = new Bounds(V(0, 4f, 0), V(120f, 30f, 124f));
            RoamDetail = 0.22f;
        }

        protected override void AfterBuild()
        {
            var s = Dynamic.gameObject.AddComponent<Weather>();
            s.What = Weather.Kind.Rain; s.Much = 130f; s.Shells = true;
            s.Fires = new[] { On(2.2f, 1.2f, 1.9f), On(-41.5f, -4.4f, 0.5f), On(-14f, 53f, 1.75f), On(14f, -53f, 1.75f) };
        }

        /// <summary>Boards against the mud, planks to walk on, sandbags along the edge.</summary>
        void Line(int i)
        {
            var g = _digs[i];
            Vector2 d = (g.B - g.A).normalized, n = new Vector2(-d.y, d.x);
            float len = (g.B - g.A).magnitude;
            int k = Mathf.Max(1, Mathf.RoundToInt(len / 1.1f));
            Vector3 foot = V(g.A.x, 0, g.A.y);
            var m = new Mason(Geo, "Trench", foot, 0f) { Grime = 1.8f };
            System.Func<Vector2, float, Vector3> at = (p, y) => V(p.x, y, p.y) - foot;
            for (int j = 0; j < k; j++)
            {
                float a = (float)j / k, b = (j + 1f) / k, da = Mathf.Lerp(g.From, g.To, a), db = Mathf.Lerp(g.From, g.To, b);
                Vector2 pa = Vector2.Lerp(g.A, g.B, a), pb = Vector2.Lerp(g.A, g.B, b), mid = (pa + pb) * 0.5f;
                // Planks on the floor.
                if (da > 0.35f)
                    for (int q = 0; q < 3; q++)
                    {
                        Vector2 c = Vector2.Lerp(pa, pb, (q + 0.5f) / 3f), e = n * 0.8f, w = d * 0.12f;
                        float y = -Mathf.Lerp(da, db, (q + 0.5f) / 3f) + 0.05f;
                        m.Tone = 0.6f + 0.3f * Mathf.Abs(Mathf.Sin(j * 3.1f + q * 1.7f));
                        m.Quad("Plank", at(c - e - w, y), at(c - e + w, y), at(c + e + w, y), at(c + e - w, y), false);
                        m.Quad("Plank", at(c + e - w, y), at(c + e + w, y), at(c - e + w, y), at(c - e - w, y), false);
                    }
                m.Tone = 1f;
                foreach (int s in Both)
                {
                    Vector2 wall = mid + n * (s * (g.Half + 0.1f));
                    if (Joins(wall, i) || da < 0.5f || db < 0.5f) continue;
                    Vector2 wa = pa + n * (s * (g.Half + 0.02f)), wb = pb + n * (s * (g.Half + 0.02f)), ta = pa + n * (s * (g.Half + 0.1f)), tb = pb + n * (s * (g.Half + 0.1f)), oa = wa + n * (s * 0.09f), ob = wb + n * (s * 0.09f);
                    int rows = 5;
                    for (int r = 0; r < rows; r++)
                    {
                        float y0 = r / (float)rows, y1 = (r + 0.93f) / rows;
                        m.Tone = 0.55f + 0.4f * Mathf.Abs(Mathf.Sin(j * 2.3f + r * 4.1f + i));
                        Vector3 v0 = at(wa, -da + (da + 0.12f) * y0), v1 = at(wa, -da + (da + 0.12f) * y1), v2 = at(wb, -db + (db + 0.12f) * y1), v3 = at(wb, -db + (db + 0.12f) * y0);
                        if (s > 0) m.Quad("Plank", v0, v1, v2, v3); else m.Quad("Plank", v3, v2, v1, v0);
                    }
                    m.Tone = 0.8f;
                    m.Beam("Bark", at(wa, -da), at(wa - n * (s * 0.04f), 0.24f), 0.11f, false);
                    // The top edge, so that you can hold on to it.
                    Vector3 e0 = at(wa, 0.12f), e1 = at(wb, 0.12f), e2 = at(ob, 0.12f), e3 = at(oa, 0.12f);
                    if (s > 0) m.Quad("Plank", e0, e3, e2, e1); else m.Quad("Plank", e1, e2, e3, e0);
                    m.Tone = 1f;
                }
            }
            m.Done();
            if (!g.Main) return;
            // Sandbags on the side of the enemy; here and there a roof of beams and earth.
            float side = Mathf.Sign(-(g.A.y + g.B.y)) * Mathf.Sign(n.y);
            int bags = Mathf.FloorToInt(len / 2.12f);
            for (int j = 0; j < bags; j++)
            {
                Vector2 p = Vector2.Lerp(g.A, g.B, (j + 0.5f) / bags) + n * (side * (g.Half + 0.62f));
                if (Joins(p, i) || (j + i) % 5 == 4) continue;
                Prop("Sandbags", V(p.x, -0.12f, p.y), -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            if (i % 3 == 1)
            {
                Vector2 c = (g.A + g.B) * 0.5f;
                var r = new Mason(Geo, "Dugout", V(c.x, 0, c.y), -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg) { Grime = 2f };
                for (int j = -4; j <= 4; j++) { r.Tone = 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(j * 2f)); r.Box("Bark", j * 0.36f - 0.15f, 0.12f, -2.1f, j * 0.36f + 0.15f, 0.38f, 2.1f); }
                r.Tone = 0.75f;
                r.Hexa("Dirt", V(-1.7f, 0.38f, -2f), V(1.7f, 0.38f, -2f), V(1.7f, 0.38f, 2f), V(-1.7f, 0.38f, 2f), V(-1.2f, 0.8f, -1.3f), V(1.2f, 0.8f, -1.3f), V(1.2f, 0.8f, 1.3f), V(-1.2f, 0.8f, 1.3f));
                r.Done(false);
                Lamp(V(c.x, -0.35f, c.y), new Color(1f, 0.7f, 0.38f), 5f, 1.2f);
            }
        }

        void Wire(System.Random rng)
        {
            // In front of each trench, with gaps; you can throw yourself over it, bots walk round.
            foreach (int s in Both)
                for (int i = 0; i < 26; i++)
                {
                    float x = -50f + i * 4f, z = s * (15.2f + 1.6f * Mathf.Sin(i * 1.7f));
                    if (i % 4 == 3) continue;
                    bool ok = Away(x, z, -36f, 0) > 13f && Away(x, z, 36f, 0) > 13f;
                    foreach (var c in _holes) if (Away(x, z, c.X, c.Z) < c.R + 0.8f) ok = false;
                    foreach (var g in _digs) { float t; if (Off(new Vector2(x, z), g.A, g.B, out t) < 3.4f) ok = false; }
                    if (ok) Set("BarbedWire", x, z, (float)rng.NextDouble() * 24f - 12f);
                }
        }

        void Tank()
        {
            // Nose down in the biggest hole of all; the flag stands next to it.
            var t = Prop("TankWreck", On(4.6f, 2.4f, 0.12f), 118f, true);
            t.transform.localRotation = Quaternion.Euler(7f, 118f, -5f);
            Water(0, 0, 3.6f, -1.72f);
            Lamp(On(2.2f, 1.2f, 2.6f), new Color(1f, 0.5f, 0.2f), 9f, 1.6f);
            Set("Crate", -4.5f, 3f, 25f); Set("Sandbags", -5.6f, -1.2f, 80f); Set("Sandbags", 1.5f, -6.4f, 8f); Set("Sandbags", -2.2f, 6.6f, -12f);
        }

        void Water(float x, float z, float r, float y)
        {
            var m = new Mason(Geo, "Puddle", V(x, y, z), 0f);
            m.Round("MudWater", V(0, -0.02f, 0), r, r, 0.02f, 14, false);
            m.Done(false);
        }

        /// <summary>One wall with holes in it: up to the broken edge.</summary>
        static void Broken(Mason m, string mat, float x0, float x1, float z, float high, int seed, params Vector4[] gaps)
        {
            var rng = new System.Random(seed);
            const float C = 0.55f, T = 0.34f;
            int nx = Mathf.RoundToInt((x1 - x0) / C), ny = Mathf.RoundToInt(high / C);
            float line = 0.75f + 0.25f * (float)rng.NextDouble();
            for (int i = 0; i < nx; i++)
            {
                line = Mathf.Clamp(line + ((float)rng.NextDouble() - 0.5f) * 0.36f, 0.3f, 1f);
                float a = x0 + i * C, b = a + C, c = (a + b) * 0.5f;
                float from = -0.7f;
                int top = Mathf.Max(1, Mathf.RoundToInt(ny * line));
                for (int j = 0; j <= top; j++)
                {
                    float y = j * C;
                    bool open = j == top;
                    foreach (var g in gaps) if (c > g.x && c < g.y && y + C * 0.5f > g.z && y + C * 0.5f < g.w) open = true;
                    if (!open) continue;
                    if (y > from + 0.01f) { m.Tone = 0.75f + 0.25f * (float)rng.NextDouble(); m.Box(mat, a, from, z - T * 0.5f, b, y, z + T * 0.5f, true, Mason.Side.Bottom); }
                    from = y + C;
                }
            }
            m.Tone = 1f;
        }

        void Farm()
        {
            Vector3 at = V(-43f, Up(-43f, 0), 0);
            var m = new Mason(Geo, "Farm", at, 0f) { Grime = 2f };
            var door = new Vector4(-0.9f, 0.9f, -1f, 2.3f);
            m.Turn = Quaternion.identity; Broken(m, "Brick", -4.4f, 4.4f, -5f, 4.4f, 3, door, new Vector4(2f, 3.2f, 0.9f, 2.1f), new Vector4(-3.4f, -2.2f, 0.9f, 2.1f));
            Broken(m, "Brick", -4.4f, 4.4f, 5f, 5f, 4, door, new Vector4(2f, 3.2f, 0.9f, 2.1f));
            m.Turn = Quaternion.Euler(0, 90f, 0); Broken(m, "Brick", -5f, 5f, -4.4f, 5f, 5, new Vector4(-3f, -1.6f, 0.9f, 2.1f), new Vector4(1.6f, 3f, 0.9f, 2.1f));
            Broken(m, "Brick", -5f, 5f, 4.4f, 3.2f, 6, new Vector4(-1.4f, 1.4f, -1f, 9f));
            m.Turn = Quaternion.identity;
            m.Box("Deck", -4.3f, -0.6f, -4.9f, 4.3f, 0.06f, 4.9f);
            // What's left of the roof: beams.
            foreach (float z in new[] { -4.4f, -2.6f, 3.2f, 4.6f }) { m.Beam("Bark", V(-4.4f, 4.2f, z), V(-0.4f, 6.6f, z), 0.2f); if (z < 0) m.Beam("Bark", V(4.4f, 3.4f, z), V(-0.4f, 6.6f, z), 0.2f); }
            m.Beam("Bark", V(-0.4f, 6.6f, -4.8f), V(-0.4f, 6.5f, -1.6f), 0.22f);
            m.Beam("Bark", V(1.5f, 0.1f, 2f), V(-3f, 3.4f, 3.6f), 0.24f);
            m.Done();
            var r = new Mason(Geo, "Chimney", at + V(-4.2f, 0, 2.6f), 0f); r.Box("Brick", -0.7f, -0.5f, -0.6f, 0.4f, 7.4f, 0.6f); r.Done(false);
            Prop("MotelBed", at + V(-3f, 0.06f, -3.2f), 90f); Prop("Bookcase", at + V(2.6f, 0.06f, 4.4f), 180f); Prop("Table", at + V(1.2f, 0.06f, -2.4f), 20f);
            Set("Wagon", -33f, 9f, 40f); Set("PicketFence", -30f, -8f, 0); Set("PicketFence", -27.4f, -8.2f, 4f); Set("Sandbags", -31.5f, -3.8f, 90f); Set("Sandbags", -31.2f, 4f, 84f);
            Lamp(at + V(1.5f, 1.4f, -4.2f), new Color(1f, 0.5f, 0.2f), 7f, 1.4f);
            Dead(-46f, 9.5f, 1.3f, 20f); Dead(-29f, 12f, 1.1f, 130f);
        }

        void Church()
        {
            Vector3 at = V(44f, Up(44f, 0), 0);
            var m = new Mason(Geo, "Church", at, 0f) { Grime = 2f };
            m.Box("Slate", -5f, -0.7f, -6.4f, 5f, 0.08f, 6.4f);
            foreach (int s in Both) Broken(m, "Limestone", -5f, 5f, s * 6.4f, 6.4f, 20 + s, new Vector4(-3.6f, -2.4f, 1.2f, 4.2f), new Vector4(-0.6f, 0.6f, s > 0 ? -1f : 1.2f, s > 0 ? 2.6f : 4.2f), new Vector4(2.4f, 3.6f, 1.2f, 4.2f));
            m.Turn = Quaternion.Euler(0, 90f, 0);
            Broken(m, "Limestone", -6.4f, 6.4f, -5f, 7.4f, 31, new Vector4(-1.5f, 1.5f, -1f, 3f), new Vector4(-0.9f, 0.9f, 4.1f, 5.8f));
            m.Turn = Quaternion.identity;
            // The tower still stands, with its bell. Mostly.
            m.Box("Limestone", 5f, -0.7f, -2.6f, 5.5f, 9f, 2.6f); m.Box("Limestone", 5.5f, -0.7f, -2.6f, 9.4f, 9f, -2.1f); m.Box("Limestone", 5.5f, -0.7f, 2.1f, 9.4f, 9f, 2.6f); m.Box("Limestone", 9.4f, -0.7f, -2.6f, 9.9f, 9f, 2.6f);
            foreach (int a in Both) foreach (int b in Both) m.Box("Limestone", a < 0 ? 5f : 9.2f, 9f, b < 0 ? -2.6f : 1.9f, a < 0 ? 5.7f : 9.9f, a > 0 && b > 0 ? 10.4f : 12f, b < 0 ? -1.9f : 2.6f);
            m.Box("Deck", 5.2f, 8.8f, -2.4f, 9.7f, 9f, 2.4f);
            m.Beam("Bark", V(5.3f, 11.8f, 0), V(9.6f, 11.8f, 0), 0.2f, true);
            m.Done();
            Prop("ShipBell", at + V(7.4f, 11.6f, 0), 0f).transform.localScale = Vector3.one * 1.9f;
            for (int i = 0; i < 4; i++) foreach (int s in Both) if ((i + s) % 4 != 1) Prop("Bench", at + V(-2.8f + i * 1.7f, 0.08f, s * 3f), 90f + (i == 2 ? 24f : 0f));
            Set("Sandbags", 31.6f, -4.2f, 90f); Set("Sandbags", 31.4f, 4f, 96f); Set("Crate", 39.6f, 8.6f, 30f);
            Dead(30f, -13f, 1.2f, 60f); Dead(50f, 12f, 1.4f, 200f);
        }

        void Dead(float x, float z, float s, float yaw)
        {
            var t = Set("DeadTree", x, z, yaw);
            t.transform.localScale = Vector3.one * s;
        }

        void Camp(int s)
        {
            float z = s * 54f;
            Set("Tent", -9f, z + s * 3.6f, s < 0 ? 0f : 180f, true, 0, new Color(0.36f, 0.37f, 0.26f)); Set("Tent", -4f, z + s * 3.8f, s < 0 ? 0f : 180f, true, 0, new Color(0.36f, 0.37f, 0.26f)); Set("Tent", 9f, z + s * 3.6f, s < 0 ? 0f : 180f, true, 0, new Color(0.36f, 0.37f, 0.26f));
            Set("Crate", 4.6f, z + s * 3f, 12f); Set("Crate", 5.6f, z + s * 3.4f, 40f); Set("Barrel", 3.6f, z + s * 3.4f, 0); Set("Brazier", -14f * s * -1f * -1f, z - s * 1f, 0);
            foreach (float x in new[] { -18f, 18f }) Standard(x, z - s * 2f, s < 0 ? 0f : 180f, s);
            for (int i = 0; i < 5; i++) { float x = -22f + i * 11f; if (Mathf.Abs(x) > 3f && Mathf.Abs(Mathf.Abs(x) - 14f) > 3f) Set("Sandbags", x, z - s * 6f, 0); }
            Lamp(On(-14f * s * -1f * -1f, z - s * 1f, 2f), new Color(1f, 0.6f, 0.3f), 8f, 1.4f);
        }

        void Rest(System.Random rng)
        {
            foreach (var c in _holes) if (c.R > 3.2f && c.R < 9f) Water(c.X, c.Z, c.R * 0.5f, Up(c.X, c.Z) + c.Deep * 0.24f);
            for (int i = 0; i < 60; i++)
            {
                // Burnt trees all round, outside.
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 66f + (float)rng.NextDouble() * 22f;
                Dead(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 1f + (float)rng.NextDouble() * 1.2f, i * 47f);
            }
            for (int i = 0; i < 12; i++)
            {
                float x = -50f + (float)rng.NextDouble() * 100f, z = (i % 2 == 0 ? 1f : -1f) * (36f + (float)rng.NextDouble() * 5f);
                bool ok = true;
                foreach (var g in _digs) { float t; if (Off(new Vector2(x, z), g.A, g.B, out t) < 2.8f) ok = false; }
                if (ok) Dead(x, z, 0.9f + (float)rng.NextDouble() * 0.5f, i * 71f);
            }
        }
    }

    // ==================================================================== two thousand years ago

    /// <summary>Two camps with tents and wooden walls, golden fields between them, a temple in ruins, standing stones and a broken aqueduct.</summary>
    public class LegionMap : WarMap
    {
        protected override float Up(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x) - 74f, Mathf.Abs(z) - 74f), wall = Smooth(0f, 50f, edge);
            float h = Bumps(x, z, 0.035f) * 3.4f - 1.4f + wall * (12f + 20f * Bumps(x, z, 0.022f));
            h = Mathf.Lerp(h, 4.6f, 1f - Smooth(9f, 25f, Away(x, z, 0, 0)));       // the stones
            h = Mathf.Lerp(h, 1.6f, 1f - Smooth(15f, 25f, Away(x, z, -50f, 0)));    // the temple
            h = Mathf.Lerp(h, 0.2f, 1f - Smooth(9f, 20f, Away(x, z, 48f, 0)));      // the aqueduct
            foreach (int s in Both) h = Mathf.Lerp(h, 0.5f, 1f - Smooth(19f, 29f, Away(x * 0.8f, z, 0, s * 64f)));
            return h;
        }

        protected override void BuildGeometry()
        {
            Id = "war_ancient";
            Sky = new Color(0.36f, 0.50f, 0.74f);
            Horizon = new Color(1f, 0.74f, 0.48f);
            Ambient = new Color(0.62f, 0.56f, 0.52f);
            SunColor = new Color(1f, 0.80f, 0.54f);
            SunIntensity = 1.2f;
            SunAngles = new Vector3(21f, -58f, 0);
            Clouds = 0.42f;
            Fog = true; FogColor = new Color(0.94f, 0.74f, 0.54f); FogStart = 60f; FogEnd = 230f;
            High = 50f;

            Land(Up, -128, 128, -128, 128, 2.5f, "Grass", (x, z) => 0.74f + 0.26f * Bumps(x, z, 0.08f));
            Temple();
            Circle();
            Aqueduct();
            foreach (int s in Both) Camp(s);
            Fields();
            Trees_();

            Army(64f);
            HillSpots.Add(On(-46f, 0, 0.15f)); HillSpots.Add(On(0, 0, 0.1f)); HillSpots.Add(On(44f, 0, 0.1f));
            foreach (var p in new[] { On(-54f, 4f, 0.8f), On(-30f, 24f, 0.1f), On(-30f, -24f, 0.1f), On(30f, 26f, 0.1f), On(30f, -26f, 0.1f), On(56f, 10f, 0.1f), On(0, 6f, 0.1f), On(0, -40f, 0.1f) }) ItemSpots.Add(p);
            Fence(-72, 72, -73, 73, -5, 60);
            Centre = On(0, 0);
            PlaneRoom = 50f;
            Roam = new Bounds(V(0, 5f, 0), V(148f, 40f, 150f));
            RoamDetail = 0.25f;
            foreach (int s in Both) { Leave(SpawnItem.Horse, On(-17f, s * 58f, 0.15f), s < 0 ? 0f : 180f); Leave(SpawnItem.Horse, On(17f, s * 58f, 0.15f), s < 0 ? 0f : 180f); }
        }

        /// <summary>A column with grooves, whole or not.</summary>
        static void Column(Mason m, Vector3 at, float high, bool whole)
        {
            m.Box("Limestone", at.x - 0.72f, at.y, at.z - 0.72f, at.x + 0.72f, at.y + 0.3f, at.z + 0.72f);
            const int N = 12;
            float y0 = at.y + 0.3f, y1 = at.y + high;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N, c = (a + b) * 0.5f, cut = whole ? 0f : 0.5f * Mathf.Sin(a * 2f + at.x) + 0.2f * (i % 2), r0 = 0.55f, r1 = 0.46f;
                Vector3 pa = V(Mathf.Cos(a), 0, Mathf.Sin(a)), pb = V(Mathf.Cos(b), 0, Mathf.Sin(b)), pc = V(Mathf.Cos(c), 0, Mathf.Sin(c)) * 0.92f, o = V(at.x, 0, at.z);
                m.Tone = 0.94f + 0.06f * (i % 2);
                m.Quad("Limestone", o + pc * r0 + V(0, y0, 0), o + pc * r1 + V(0, y1 + cut, 0), o + pa * r1 + V(0, y1 + cut, 0), o + pa * r0 + V(0, y0, 0));
                m.Quad("Limestone", o + pb * r0 + V(0, y0, 0), o + pb * r1 + V(0, y1 + cut, 0), o + pc * r1 + V(0, y1 + cut, 0), o + pc * r0 + V(0, y0, 0));
                m.Tri("Limestone", o + pb * r1 + V(0, y1 + cut, 0), o + V(0, y1 + 0.15f, 0), o + pa * r1 + V(0, y1 + cut, 0));
            }
            m.Tone = 1f;
            if (whole) { m.Round("Limestone", V(at.x, y1, at.z), 0.46f, 0.74f, 0.32f, 12); m.Box("Limestone", at.x - 0.78f, y1 + 0.32f, at.z - 0.78f, at.x + 0.78f, y1 + 0.6f, at.z + 0.78f); }
        }

        void Temple()
        {
            Vector3 at = V(-56f, 1.6f, 0);
            var m = new Mason(Geo, "Temple floor", at, 0f) { Grime = 1.8f };
            for (int i = 0; i < 3; i++) m.Box("Limestone", -6.6f - (2 - i) * 0.55f, i == 0 ? -1f : i * 0.24f, -10f - (2 - i) * 0.55f, 6.6f + (2 - i) * 0.55f, (i + 1) * 0.24f, 10f + (2 - i) * 0.55f);
            m.Done();
            m = new Mason(Geo, "Temple", at + V(0, 0.72f, 0), 0f) { Grime = 1.8f };
            const float H = 5.4f;
            for (int i = 0; i < 6; i++) foreach (int s in Both)
            {
                bool whole = s < 0 ? i != 3 : i == 0 || i == 1 || i == 5;
                Column(m, V(s * 5.7f, 0, -9f + i * 3.6f), whole ? H : 1.6f + (i * 7 + s) % 3, whole);
            }
            foreach (float z in new[] { -9f, 9f }) foreach (float x in new[] { -1.9f, 1.9f }) Column(m, V(x, 0, z), z < 0 || x < 0 ? H : 2.4f, z < 0 || x < 0);
            // What the columns still carry.
            m.Box("Limestone", -6.4f, H + 0.6f, -9.8f, 6.4f, H + 1.5f, -8.2f); m.Box("Limestone", -6.5f, H + 0.6f, -8.2f, -4.9f, H + 1.5f, -1.6f); m.Box("Limestone", -6.5f, H + 0.6f, 4.6f, -4.9f, H + 1.5f, 9.8f); m.Box("Limestone", -4.9f, H + 0.6f, 8.2f, -1.2f, H + 1.5f, 9.8f);
            m.Hexa("Limestone", V(-6.4f, H + 1.5f, -9.6f), V(6.4f, H + 1.5f, -9.6f), V(6.4f, H + 1.5f, -8.6f), V(-6.4f, H + 1.5f, -8.6f), V(-0.2f, H + 3.4f, -9.6f), V(0.2f, H + 3.4f, -9.6f), V(0.2f, H + 3.4f, -8.6f), V(-0.2f, H + 3.4f, -8.6f));
            // A statue of somebody with a very fine nose.
            m.Box("Limestone", -1.3f, 0, -5.4f, 1.3f, 1.3f, -2.8f);
            m.Done();
            var god = Prop("MonkeyFigure", at + V(0, 2.02f, -4.1f), 0f, false);
            god.transform.localScale = Vector3.one * 7f;
            foreach (var r in god.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Palette.ModelMat("OldGold");
            foreach (int s in Both) { Prop("Brazier", at + V(3.4f, 0.72f, s * 4f), 0f); Lamp(at + V(3.4f, 2.9f, s * 4f), new Color(1f, 0.6f, 0.3f), 8f, 1.3f); }
            // Pieces that fell down.
            m = new Mason(Geo, "Rubble", On(-44f, 9f), 24f);
            m.Turn = Quaternion.Euler(0, 0, 90f);
            for (int i = 0; i < 3; i++) m.Round("Limestone", V(0.42f, i * 1.25f - 2f, i * 0.12f), 0.52f, 0.5f, 1.1f, 12);
            m.Done();
            m = new Mason(Geo, "Rubble", On(-43f, -9f), -30f); m.Turn = Quaternion.Euler(4f, 0, 8f); m.Box("Limestone", -1.6f, -0.3f, -0.6f, 1.6f, 0.75f, 0.6f, true, Mason.Side.None); m.Done();
        }

        void Circle()
        {
            var m = new Mason(Geo, "Standing stones", On(0, 0), 0f) { Grime = 2f };
            for (int i = 0; i < 10; i++)
            {
                m.Turn = Quaternion.Euler(0, i * 36f + 18f, 0);
                float h = 3.1f + 0.5f * Mathf.Sin(i * 2.2f);
                if (i == 3 || i == 7) h = 1.2f;
                m.Tone = 0.8f + 0.2f * Mathf.Abs(Mathf.Sin(i * 1.3f));
                m.Hexa("Rock", V(-0.75f, -0.8f, 10.2f), V(0.75f, -0.8f, 10.2f), V(0.75f, -0.8f, 11.1f), V(-0.75f, -0.8f, 11.1f), V(-0.55f, h, 10.3f), V(0.6f, h - 0.12f, 10.3f), V(0.55f, h + 0.1f, 10.95f), V(-0.6f, h, 10.95f));
            }
            // Two pairs still have their lintel.
            foreach (float a in new[] { 36f, 216f }) { m.Turn = Quaternion.Euler(0, a, 0); m.Tone = 0.86f; m.Box("Rock", -4.2f, 3.35f, 9.75f, 4.2f, 4.1f, 10.65f, true, Mason.Side.None); }
            m.Turn = Quaternion.identity; m.Tone = 1f;
            m.Done(false);
        }

        void Aqueduct()
        {
            // Arches from the hills in the north to the hills in the south, and a piece missing where the flag is.
            const float W = 7.2f, H = 9f, T = 1.1f;
            for (int k = 0; k < 24; k++)
            {
                float z = -86.4f + k * W + W * 0.5f;
                if (Mathf.Abs(z) < 9f) continue;
                bool brk = Mathf.Abs(z) < 14f;
                Vector3 at = V(54f, 0, z);
                var m = new Mason(Geo, "Aqueduct", at, 90f) { Grime = 2.4f };
                float g0 = Up(54f, z - W * 0.5f) - 1f, g1 = Up(54f, z + W * 0.5f) - 1f, low = Mathf.Min(g0, g1);
                const float R = W * 0.5f - 0.95f;
                m.Box("PyramidStone", -W * 0.5f, low, -T, -R, H - R, T); m.Box("PyramidStone", R, low, -T, W * 0.5f, H - R, T);
                const int N = 8;
                for (int i = 0; i < N; i++)
                {
                    float a = Mathf.PI * i / N, b = Mathf.PI * (i + 1) / N, xa = -Mathf.Cos(a) * R, xb = -Mathf.Cos(b) * R, ya = H - R + Mathf.Sin(a) * R, yb = H - R + Mathf.Sin(b) * R, top = brk ? Mathf.Lerp(H - R, H + 1.4f, Mathf.Clamp01(((z > 0 ? -1 : 1) * xa + R) / (2f * R) * 1.3f - 0.1f)) : H + 1.4f;
                    if (brk && top < Mathf.Max(ya, yb) + 0.2f) continue;
                    m.Tone = 0.84f + 0.16f * (i % 2);
                    m.Hexa("PyramidStone", V(xa, ya, -T), V(xb, yb, -T), V(xb, yb, T), V(xa, ya, T), V(xa, top, -T), V(xb, top, -T), V(xb, top, T), V(xa, top, T));
                }
                m.Tone = 0.9f;
                if (!brk)
                {
                    m.Box("PyramidStone", -W * 0.5f, H - R, -T, -R, H + 1.4f, T); m.Box("PyramidStone", R, H - R, -T, W * 0.5f, H + 1.4f, T);
                    // The channel the water ran through: you can walk in it, if you get up there.
                    foreach (int s in Both) m.Box("PyramidStone", -W * 0.5f, H + 1.4f, s < 0 ? -T : T - 0.3f, W * 0.5f, H + 2.1f, s < 0 ? -T + 0.3f : T);
                }
                m.Done(false);
            }
            var rng = new System.Random(6);
            for (int i = 0; i < 9; i++)
            {
                float x = 47f + (float)rng.NextDouble() * 12f, z = -8f + i * 2f;
                var b = BoxAt("Block", On(x, z, 0.3f), V(1f + (float)rng.NextDouble(), 0.9f, 0.9f), i * 41f, "PyramidStone", false);
                b.transform.Rotate((float)rng.NextDouble() * 30f - 15f, 0, (float)rng.NextDouble() * 30f - 15f);
            }
        }

        void Camp(int s)
        {
            float z = s * 64f, yaw = s < 0 ? 0f : 180f;
            foreach (float x in new[] { -21f, -13f, 13f, 21f }) Set("Tent", x, z + s * 4f, yaw + x * 0.6f * -s, true, 0, Dye(s));
            Set("Tent", 0, z + s * 7f, yaw, true, 0, Dye(s));
            foreach (float x in new[] { -11f, 11f }) Set("Ballista", x, z - s * 11.5f, yaw);
            Set("Brazier", -5f, z + s * 2f, 0); Set("Brazier", 5f, z + s * 2f, 0); Set("Wagon", 24f, z - s * 3f, 60f); Set("CutlassRack", -8f, z - s * 2f, 40f); Set("RumBarrel", -24f, z - s * 2f, 0); Set("Crate", -23f, z - s * 4f, 20f);
            foreach (float x in new[] { -5f, 5f }) Standard(x, z - s * 13.5f, yaw, s, 5.6f);
            Lamp(On(-5f, z + s * 2f, 2.1f), new Color(1f, 0.6f, 0.3f), 9f, 1.4f); Lamp(On(5f, z + s * 2f, 2.1f), new Color(1f, 0.6f, 0.3f), 9f, 1.4f);
            Palisade(new Vector2(-28f, z - s * 12f), new Vector2(-17f, z - s * 14f)); Palisade(new Vector2(-15f, z - s * 14.5f), new Vector2(-6f, z - s * 15f)); Palisade(new Vector2(6f, z - s * 15f), new Vector2(15f, z - s * 14.5f)); Palisade(new Vector2(17f, z - s * 14f), new Vector2(28f, z - s * 12f));
            // Two watchtowers by the gate.
            foreach (int k in Both)
            {
                var m = new Mason(Geo, "Watchtower", On(k * 28f, z - s * 10f), 0f);
                foreach (int a in Both) foreach (int b in Both) m.Beam("Bark", V(a * 1.3f, -0.5f, b * 1.3f), V(a * 1f, 4.6f, b * 1f), 0.22f);
                m.Box("Plank", -1.4f, 4.5f, -1.4f, 1.4f, 4.65f, 1.4f, true, Mason.Side.None);
                foreach (int a in Both) { m.Beam("Bark", V(a * 1.35f, 5.4f, -1.35f), V(a * 1.35f, 5.4f, 1.35f), 0.12f); m.Beam("Bark", V(-1.35f, 5.4f, a * 1.35f), V(1.35f, 5.4f, a * 1.35f), 0.12f); foreach (int b in Both) m.Beam("Bark", V(a * 1.3f, 4.6f, b * 1.3f), V(a * 1.3f, 6.6f, b * 1.3f), 0.14f); m.Beam("Bark", V(a * 1.25f, 0.4f, -1.2f), V(a * 1.05f, 4.2f, 1.05f), 0.12f); }
                m.Round("Rope", V(0, 6.5f, 0), 2.4f, 0.05f, 1.5f, 4);
                NoNav(m.Done(false));
            }
        }

        /// <summary>Wheat: rows of it, you wade right through.</summary>
        void Fields()
        {
            var rng = new System.Random(12);
            foreach (var f in new[] { new Vector4(-36f, 30f, 20f, 13f), new Vector4(-34f, -31f, 18f, 13f), new Vector4(27f, 33f, 17f, 12f), new Vector4(28f, -32f, 18f, 13f) })
            {
                var b = new Bulk();
                for (float x = -f.z * 0.5f; x < f.z * 0.5f; x += 0.95f)
                    for (float z = -f.w * 0.5f; z < f.w * 0.5f; z += 0.75f)
                    {
                        float px = f.x + x + (float)rng.NextDouble() * 0.5f, pz = f.y + z + (float)rng.NextDouble() * 0.4f, h = 0.55f + (float)rng.NextDouble() * 0.3f;
                        byte g = (byte)(150 + rng.Next(50));
                        b.Cone(On(px, pz, h * 0.98f), 0.27f, -h, 3, new Color32(236, 194, 96, 255), new Color32(g, (byte)(g * 0.74f), 60, 255), (float)rng.NextDouble());
                    }
                b.Done(Geo, "Wheat");
            }
        }

        void Trees_()
        {
            var rng = new System.Random(9);
            int put = 0;
            for (int i = 0; i < 700 && put < 70; i++)
            {
                float x = -92f + (float)rng.NextDouble() * 184f, z = -92f + (float)rng.NextDouble() * 184f;
                bool outside = Mathf.Abs(x) > 72f || Mathf.Abs(z) > 78f;
                if (!outside && (rng.NextDouble() > 0.3 || Away(x, z, 0, 0) < 16f || Away(x, z, -52f, 0) < 18f || Away(x, z, 48f, 0) < 13f || Mathf.Abs(x - 54f) < 4f || Mathf.Abs(z) > 46f && Mathf.Abs(x) < 34f || Mathf.Abs(Mathf.Abs(z) - 31f) < 9f && Mathf.Abs(x) > 14f && Mathf.Abs(x) < 48f)) continue;
                bool tall = i % 3 == 0;
                if (tall)
                {
                    // A cypress: a dark flame.
                    Vector3 p = On(x, z);
                    float h = 6f + (float)rng.NextDouble() * 4f;
                    Trees.Cone(p + V(0, -0.3f, 0), 0.2f, 2f, 4, new Color32(86, 62, 44, 255), new Color32(86, 62, 44, 255));
                    Trees.Cone(p + V(0, 2.2f, 0), 0.95f, -1.7f, 7, new Color32(38, 62, 38, 255), new Color32(30, 48, 32, 255));
                    Trees.Cone(p + V(0, 2.2f, 0), 0.95f, h, 7, new Color32(38, 62, 38, 255), new Color32(74, 98, 52, 255));
                    Trunk(p, 0.35f, 3f);
                }
                else Set("Tree", x, z, i * 57f, true).transform.localScale = Vector3.one * (1f + (float)rng.NextDouble() * 0.7f);
                put++;
            }
            for (int i = 0; i < 26; i++)
            {
                float x = -66f + (float)rng.NextDouble() * 132f, z = -45f + (float)rng.NextDouble() * 90f;
                if (Away(x, z, 0, 0) < 14f || Away(x, z, -52f, 0) < 17f || Away(x, z, 48f, 0) < 12f) continue;
                Prop("Boulder", On(x, z, -0.25f), i * 37f).transform.localScale = Vector3.one * (0.6f + (float)rng.NextDouble() * 0.8f);
            }
            Greenery();
        }
    }
}
