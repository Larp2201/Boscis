using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Neon City: a street race at night. Up between the towers, round the back of them, and down again.</summary>
    public class NeonCityMap : RacewayMap
    {
        protected override string Name1 => "NEON CITY";
        protected override string GroundStuff => "Slate";
        protected override string Edge(int i) => i % 2 == 0 ? "NeonPink" : "NeonBlue";
        protected override Vector3[] Way => new[]
        {
            V(-34, 0, -44), V(8, 0, -44), V(46, 0, -44), V(78, 0, -40), V(92, 0.8f, -18), V(82, 3.2f, 6), V(54, 5.8f, 13), V(26, 7f, 5), V(2, 7f, -5), V(-20, 6.6f, 3),
            V(-30, 5.2f, 24), V(-16, 3f, 42), V(10, 1f, 46), V(36, 0, 40), V(64, 0, 44), V(80, 0, 62), V(62, 0, 80), V(24, 0, 76), V(-20, 0, 79), V(-58, 0, 72),
            V(-76, 0, 48), V(-62, 0, 24), V(-66, 0, 0), V(-84, 0, -18), V(-70, 0, -41),
        };
        protected override float High(float x, float z) => -0.12f;

        protected override void Look()
        {
            Id = "raceway_neon";
            Sky = new Color(0.03f, 0.02f, 0.1f);
            Horizon = new Color(0.34f, 0.1f, 0.42f);
            SunAngles = new Vector3(52f, -40f, 0f);
            SunColor = new Color(0.42f, 0.42f, 0.8f);
            Fog = true; FogColor = new Color(0.16f, 0.06f, 0.26f); FogStart = 50f; FogEnd = 230f;
        }

        static readonly string[] Glow = { "NeonPink", "NeonBlue", "NeonPurple", "NeonOrange", "NeonGreen" };

        protected override void Around()
        {
            var rng = new System.Random(77);
            // Towers everywhere the road isn't
            var spots = new List<Vector4>();
            for (int i = 0; i < 260 && spots.Count < 46; i++)
            {
                float x = -125f + (float)rng.NextDouble() * 250f, z = -105f + (float)rng.NextDouble() * 215f, w = 4.5f + (float)rng.NextDouble() * 4.5f;
                bool inside = Mathf.Abs(x) < 104f && Mathf.Abs(z) < 88f;
                if (Near(V(x, 0, z), w + 9.5f) || Mathf.Abs(x) < 46f + w && z > -76f - w && z < -14f + w) continue;
                bool free = true;
                foreach (var q in spots) if (Mathf.Abs(q.x - x) < q.z + w + 2f && Mathf.Abs(q.y - z) < q.z + w + 2f) free = false;
                if (free) spots.Add(new Vector4(x, z, w, (inside ? 14f : 26f) + (float)rng.NextDouble() * (inside ? 22f : 34f)));
            }
            int n = 0;
            foreach (var q in spots)
            {
                n++;
                var m = new Mason(Geo, "Tower", V(q.x, -0.2f, q.y), n % 4 * 90f) { Grime = 0f };
                float w = q.z, h = q.w;
                string glow = Glow[n % 5], glow2 = Glow[(n + 2) % 5];
                m.Box(n % 3 == 0 ? "Curtain" : "Gunmetal", -w, 0, -w, w, h, w);
                if (n % 2 == 0) m.Box("Curtain", -w * 0.65f, h, -w * 0.65f, w * 0.65f, h + 5f, w * 0.65f);
                // Light round the edges and lit windows in rows
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam(glow, V(a * w, 0.3f, b * w), V(a * w, h, b * w), 0.16f, false);
                foreach (float y in new[] { h, h * 0.5f })
                    for (int k = 0; k < 4; k++) { var t = Quaternion.Euler(0, k * 90f, 0); m.Beam(glow, t * V(-w, y, w), t * V(w, y, w), 0.16f, false); }
                for (int k = 0; k < 4; k++)
                {
                    var t = Quaternion.Euler(0, k * 90f, 0);
                    for (float y = 2.4f; y < h - 1.5f; y += 3.1f)
                    {
                        float from = -w + 0.8f;
                        while (from < w - 1.6f)
                        {
                            float to = Mathf.Min(w - 0.7f, from + 1.2f + (float)rng.NextDouble() * 3f);
                            if (rng.Next(5) < 3) m.Quad(rng.Next(7) == 0 ? glow2 : rng.Next(3) == 0 ? "LineYellow" : "Window", t * V(from, y, w + 0.03f), t * V(from, y + 1.3f, w + 0.03f), t * V(to, y + 1.3f, w + 0.03f), t * V(to, y, w + 0.03f), false);
                            from = to + 0.5f;
                        }
                    }
                }
                m.Done();
                if (n % 3 != 1 || Mathf.Abs(q.x) > 104f) continue;
                string[] what = { "RAMEN", "HOOT FM", "NOSE JOBS", "24H BANANA", "PEEL TV", "ARCADE", "MONKEREX" };
                Vector3 to0 = V(0, 0, 0) - V(q.x, 0, q.y);
                float yaw = Mathf.Round(Mathf.Atan2(to0.x, to0.z) * Mathf.Rad2Deg / 90f) * 90f;
                Color c = new[] { new Color(1f, 0.35f, 0.7f), new Color(0.4f, 0.75f, 1f), new Color(0.5f, 1f, 0.6f) }[n % 3];
                Sign(what[n % 7], V(q.x, h * 0.62f, q.y) + Quaternion.Euler(0, yaw, 0) * V(0, 0, w + 0.25f), yaw + 180f, 2.2f, c);
            }
            // Rings of light over the road
            int len = Road.P.Length;
            var ring = new Mason(Geo, "Rings", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 12, k = 0; i < len; i += 17, k++)
            {
                Vector3 p = Road.P[i], r = Road.Right(i);
                if (Mathf.Abs(p.z + 44f) < 3f && p.x > -34f && p.x < 46f) continue;
                Vector3 last = Vector3.zero;
                bool free = true;
                for (int j = 0; j < len; j++) if (Mathf.Abs(j - i) > 9 && (Road.P[j] - p).sqrMagnitude < 170f && Road.P[j].y > p.y + 1f) free = false;
                if (!free) continue;
                for (int j = 0; j <= 12; j++)
                {
                    float a = Mathf.PI * j / 12f;
                    Vector3 q = p + r * Mathf.Cos(a) * 6f + Vector3.up * (Mathf.Sin(a) * 6.4f - 0.1f);
                    if (j > 0) ring.Beam(Glow[k % 5], last, q, 0.24f, false);
                    last = q;
                }
            }
            // A glowing line along both edges of the road
            for (int i = 0; i < len; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a = Road.P[i] + Vector3.up * 0.06f, b = Road.P[Road.Wrap(i + 1)] + Vector3.up * 0.06f, ra = Road.Right(i) * s, rb = Road.Right(i + 1) * s;
                    string g = s < 0 ? "NeonPink" : "NeonBlue";
                    Vector3 a0 = a + ra * (Half - 0.28f), a1 = a + ra * (Half - 0.1f), b0 = b + rb * (Half - 0.28f), b1 = b + rb * (Half - 0.1f);
                    if (s > 0) ring.Quad(g, a0, b0, b1, a1, false); else ring.Quad(g, a1, b1, b0, a0, false);
                }
            ring.Done(false);
            // Adverts that hang in the air
            for (int k = 0; k < 6; k++)
            {
                int i = len * (k + 1) / 7;
                Vector3 p = Road.P[i] + Road.Right(i) * (k % 2 == 0 ? 10f : -10f) + Vector3.up * 5.5f;
                if (Near(p, 7.5f)) continue;
                float yaw = Quaternion.LookRotation(Road.Way(i)).eulerAngles.y;
                BoxAt("Screen", p, V(5f, 2.6f, 0.12f), yaw, "Screen", false);
                Sign(new[] { "DRIFT\nOR DIE", "GRIP TAPE CO", "FASTER", "NOSE OIL", "NO BRAKES", "BIG SNIFF" }[k], p - Road.Way(i) * 0.1f, yaw, 1.1f, k % 2 == 0 ? new Color(1f, 0.4f, 0.8f) : new Color(0.4f, 0.8f, 1f));
            }
        }
    }

    /// <summary>Jungle Run: a dirt track over a river, past a temple nobody remembers.</summary>
    public class JungleRunMap : RacewayMap
    {
        protected override string Name1 => "JUNGLE RUN";
        protected override string RoadStuff => "Dirt";
        protected override string GroundStuff => "Moss";
        protected override string Edge(int i) => i % 2 == 0 ? "Bark" : "Plank";
        protected override Vector3[] Way => new[]
        {
            V(-34, 0, -44), V(8, 0, -44), V(46, 0, -44), V(74, 0, -34), V(67, 0, -10), V(85, 0.8f, 12), V(72, 2.6f, 34), V(43, 4.6f, 30), V(18, 6f, 13), V(-7, 6f, 8),
            V(-28, 4.4f, 22), V(-20, 2.2f, 44), V(5, 0.7f, 57), V(36, 0, 60), V(56, 0, 76), V(20, 0, 86), V(-24, 0, 76), V(-52, 0, 58), V(-48, 0, 34), V(-66, 0, 16),
            V(-50, 0, -4), V(-66, 0, -20), V(-86, 0, -34), V(-68, 0, -46),
        };

        protected override void Look()
        {
            Id = "raceway_jungle";
            Sky = new Color(0.42f, 0.66f, 0.62f);
            Horizon = new Color(0.78f, 0.86f, 0.62f);
            SunAngles = new Vector3(46f, 32f, 0f);
            SunColor = new Color(1f, 0.92f, 0.68f);
            Fog = true; FogColor = new Color(0.56f, 0.7f, 0.52f); FogStart = 38f; FogEnd = 190f;
        }

        protected override void Around()
        {
            var rng = new System.Random(5);
            System.Func<Vector3, bool> pits = p => Mathf.Abs(p.x) < 42f && p.z > -72f && p.z < -17f;
            int big = 0;
            for (int i = 0; i < 420; i++)
            {
                float a = i * 2.39996f, r = 8f + Mathf.Sqrt(i / 420f) * 112f;
                Vector3 p = V(Mathf.Cos(a) * r * 1.05f, 0, Mathf.Sin(a) * r * 0.95f + 14f);
                if (pits(p) || Near(p, i % 3 == 0 ? 9.5f : 8f)) continue;
                p.y = High(p.x, p.z) - 0.05f;
                string what = i % 3 == 0 ? big++ % 4 == 3 ? "Palm" : "JungleTree" : i % 3 == 1 ? "Fern" : i % 2 == 0 ? "Bush" : "Fern";
                bool solid = i % 3 == 0 && r < 100f;
                Prop(what, p, i * 47f, solid).transform.localScale = Vector3.one * (i % 3 == 0 ? 0.9f + (float)rng.NextDouble() * 0.7f : 1.1f + (float)rng.NextDouble() * 1.1f);
            }
            // The river, under the high part of the road
            var m = new Mason(Geo, "River", Vector3.zero, 0f) { Grime = 0f };
            Vector3[] river = { V(-6f, -0.06f, 26f), V(2f, -0.06f, 16f), V(8f, -0.06f, 4f), V(10f, -0.06f, -6f), V(24f, -0.06f, -11f), V(40f, -0.06f, -9f), V(55f, -0.06f, -8f) };
            for (int i = 0; i + 1 < river.Length; i++)
            {
                Vector3 w = (river[i + 1] - river[i]).normalized, r = Vector3.Cross(Vector3.up, w) * 3.2f, w2 = i + 2 < river.Length ? (river[i + 2] - river[i + 1]).normalized : w, r2 = Vector3.Cross(Vector3.up, w2) * 3.2f;
                m.Quad("Water", river[i] - r, river[i + 1] - r2, river[i + 1] + r2, river[i] + r, false);
                foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 3; k++)
                    Prop("Boulder", Vector3.Lerp(river[i] + r * s, river[i + 1] + r2 * s, k / 3f) + Vector3.down * 0.15f, i * 50f + k * 77f).transform.localScale = Vector3.one * (0.35f + (i + k) % 3 * 0.16f);
            }
            m.Done(false);
            // The temple in the middle: steps, a face with a very big nose
            var t = new Mason(Geo, "Temple", V(38f, -0.2f, 10f), 200f);
            for (int i = 0; i < 5; i++) t.Box(i % 2 == 0 ? "Limestone" : "MossWall", -9f + i * 1.5f, i * 1.5f, -7f + i * 1.3f, 9f - i * 1.5f, (i + 1) * 1.5f, 7f - i * 1.3f);
            t.Box("MossWall", -2.4f, 7.5f, -1.8f, 2.4f, 11.2f, 1.8f);
            foreach (int s in new[] { -1, 1 }) { t.Box("NeonGreen", s * 1.1f - 0.38f, 9.9f, 1.78f, s * 1.1f + 0.38f, 10.3f, 1.86f, false); t.Box("Moss", s * 1.1f - 0.55f, 10.35f, 1.7f, s * 1.1f + 0.55f, 10.65f, 2.1f, false); }
            t.Box("Limestone", -0.45f, 8.2f, 1.8f, 0.45f, 9.9f, 2.5f); t.Box("Limestone", -0.55f, 7.9f, 1.8f, 0.55f, 8.7f, 3f);
            t.Done();
            // Old gates over the road, and vines
            int len = Road.P.Length;
            var g = new Mason(Geo, "Gates", Vector3.zero, 0f);
            for (int i = 22, k = 0; i < len; i += 29, k++)
            {
                Vector3 p = Road.P[i], r = Road.Right(i);
                if (p.y > 0.6f || Mathf.Abs(p.z + 44f) < 4f && Mathf.Abs(p.x) < 50f || Crowded(p + r * 7f, i, 0f) || Crowded(p - r * 7f, i, 0f)) continue;
                foreach (int s in new[] { -1, 1 }) g.Beam("MossWall", p + r * s * 6.4f + Vector3.down * 0.4f, p + r * s * 6.1f + Vector3.up * 6f, 1.3f);
                g.Beam("MossWall", p - r * 7.4f + Vector3.up * 6.4f, p + r * 7.4f + Vector3.up * 6.4f, 1.2f);
                g.Beam("Moss", p - r * 7f + Vector3.up * 7.1f, p + r * 6.6f + Vector3.up * 7.1f, 0.5f, false);
                for (int j = 0; j < 4; j++) Prop("HangVine", p + r * (j * 3.2f - 4.8f) + Vector3.up * 5.9f, k * 40f + j * 90f, false);
            }
            g.Done();
            // Torches along the dark part
            for (int i = 6; i < len; i += 11)
            {
                Vector3 p = Road.P[i] + Road.Right(i) * (i % 2 == 0 ? 7.9f : -7.9f);
                if (Road.P[i].y > 0.5f || pits(p) || Near(p, 7.4f)) continue;
                Prop("Brazier", p, i * 20f);
                Lamp(p + Vector3.up * 1.6f, new Color(1f, 0.6f, 0.25f), 9f, 1.3f);
            }
        }
    }

    /// <summary>Ice Ring: a frozen lake under the northern lights. Brake early. Earlier than that.</summary>
    public class IceRingMap : RacewayMap
    {
        protected override string Name1 => "ICE RING";
        protected override string RoadStuff => "Ice";
        protected override string GroundStuff => "Snow";
        protected override string Edge(int i) => i % 2 == 0 ? "NeonBlue" : "White";
        protected override Vector3[] Way => new[]
        {
            V(-34, 0, -44), V(8, 0, -44), V(46, 0, -44), V(80, 0, -38), V(92, 0, -8), V(72, 0, 16), V(40, 0, 6), V(14, 0, 6), V(12, 0, 30), V(40, 0.8f, 40),
            V(70, 1.6f, 48), V(74, 1.2f, 74), V(42, 0.3f, 84), V(4, 0, 74), V(-12, 0, 46), V(-34, 0, 26), V(-62, 0, 40), V(-90, 0, 24), V(-84, 0, -6), V(-66, 0, -18), V(-80, 0, -34), V(-62, 0, -46),
        };

        protected override void Look()
        {
            Id = "raceway_ice";
            Sky = new Color(0.03f, 0.08f, 0.2f);
            Horizon = new Color(0.2f, 0.42f, 0.55f);
            SunAngles = new Vector3(36f, 60f, 0f);
            SunColor = new Color(0.62f, 0.78f, 1f);
            Fog = true; FogColor = new Color(0.16f, 0.3f, 0.42f); FogStart = 60f; FogEnd = 260f;
            Slippery = 0.42f;
        }

        protected override void Around()
        {
            var rng = new System.Random(9);
            var wood = new Bulk();
            for (int i = 0; i < 240; i++)
            {
                float a = i * 2.39996f, r = 12f + Mathf.Sqrt(i / 240f) * 118f;
                Vector3 p = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.9f + 12f);
                if (Mathf.Abs(p.x) < 44f && p.z > -72f && p.z < -17f || Near(p, 9f)) continue;
                p.y = High(p.x, p.z) - 0.1f;
                float size = 0.8f + (float)rng.NextDouble() * 1.3f;
                if (i % 7 == 3) wood.Rock(p, size, i); else wood.Fir(p, size, i);
                if (r < 100f) Bulk.Hit(Geo, p, 0.4f * size, 4f * size);
            }
            wood.Done(Geo, "Wood");
            // Igloos, and big blue ice sticking out of the snow
            foreach (var p in new[] { V(-40f, -0.1f, 4f), V(-26f, -0.1f, 2f), V(40f, -0.1f, 24f), V(-40f, -0.1f, 62f), V(20f, -0.1f, 54f) })
            {
                if (Near(p, 8.5f)) continue;
                Round("Igloo", p + Vector3.up * 0.25f, 2.6f, 0.7f, "White");
                Make.Shape(PrimitiveType.Sphere, Geo, "Dome", p + Vector3.up * 0.5f, V(5.1f, 4.2f, 5.1f), "White", true);
                float yaw = p.x * 31f;
                BoxAt("Door", p + Quaternion.Euler(0, yaw, 0) * V(0, 0.65f, 2.6f), V(1.5f, 1.5f, 1.4f), yaw, "Ice");
                BoxAt("Dark", p + Quaternion.Euler(0, yaw, 0) * V(0, 0.6f, 3.31f), V(1f, 1.1f, 0.02f), yaw, "Black", false);
                Lamp(p + Vector3.up * 2.9f, new Color(1f, 0.75f, 0.4f), 8f, 1f);
            }
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = V(-100f + (float)rng.NextDouble() * 200f, -0.3f, -14f + (float)rng.NextDouble() * 108f);
                if (Near(p, 9f)) continue;
                Prop("IceCluster", p, i * 63f).transform.localScale = Vector3.one * (1f + (float)rng.NextDouble() * 1.6f);
            }
            // Arches of ice over the road, lit from inside
            int len = Road.P.Length;
            var m = new Mason(Geo, "Arches", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 30; i < len; i += 31)
            {
                Vector3 p = Road.P[i], r = Road.Right(i), last = Vector3.zero;
                if (Mathf.Abs(p.z + 44f) < 4f && Mathf.Abs(p.x) < 50f || Crowded(p + r * 7f, i, p.y) || Crowded(p - r * 7f, i, p.y)) continue;
                for (int j = 0; j <= 10; j++)
                {
                    float a = Mathf.PI * j / 10f;
                    Vector3 q = p + r * Mathf.Cos(a) * 6.7f + Vector3.up * (Mathf.Sin(a) * 6f - 0.5f);
                    if (j > 0) { m.Beam("Ice", last, q, 1.1f + 0.5f * Mathf.Abs(Mathf.Cos(a))); m.Beam("NeonBlue", Vector3.Lerp(p + Vector3.up, last, 0.9f), Vector3.Lerp(p + Vector3.up, q, 0.9f), 0.12f, false); }
                    last = q;
                }
            }
            // Lanterns
            for (int i = 4; i < len; i += 9)
            {
                Vector3 p = Road.P[i] + Road.Right(i) * (i % 2 == 0 ? 7.8f : -7.8f);
                if (Near(p, 7.3f) || Mathf.Abs(p.x) < 42f && p.z > -60f && p.z < -18f) continue;
                m.Beam("Bark", p, p + Vector3.up * 1.7f, 0.12f);
                m.Box("LineYellow", p.x - 0.16f, p.y + 1.7f, p.z - 0.16f, p.x + 0.16f, p.y + 2.1f, p.z + 0.16f, false, Mason.Side.None);
                Lamp(p + Vector3.up * 2.1f, new Color(1f, 0.8f, 0.45f), 8f, 1f);
            }
            m.Done();
            // The northern lights
            var sky = new Mason(Geo, "Aurora", Vector3.zero, 0f) { Grime = 0f };
            string[] col = { "Aurora1", "Aurora2", "Aurora1" };
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 26; i++)
                {
                    System.Func<int, Vector3> at = j => V(-170f + j * 13f, 62f + k * 9f + 5f * Mathf.Sin(j * 0.6f + k), 95f + k * 26f + 17f * Mathf.Sin(j * 0.45f + k * 2f));
                    Vector3 a = at(i), b = at(i + 1), up = V(0, 30f + 9f * Mathf.Sin(i * 0.8f + k), 8f), up2 = V(0, 30f + 9f * Mathf.Sin((i + 1) * 0.8f + k), 8f);
                    sky.Quad(col[k], a, a + up, b + up2, b, false);
                    sky.Quad(col[k], b, b + up2, a + up, a, false);
                }
            sky.Done(false);
        }
    }
}
