using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>A football ground in the evening: a small pitch with boards round it, four full stands, floodlights and two big screens.</summary>
    public class StadiumMap : GameMap
    {
        public const float HalfLong = 26f, HalfWide = 16f, GoalHalf = 2.7f, GoalHigh = 2.15f, Ball = 0.22f;
        /// <summary>The screens (BootWork writes the score on them).</summary>
        public static readonly List<TextMesh> Score = new List<TextMesh>();
        static readonly List<Crowd> Fans = new List<Crowd>();
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static void Cheer(int team)
        {
            Fans.RemoveAll(f => f == null);
            foreach (var f in Fans) f.Cheer(f.Team == team ? 6f : f.Team < 0 ? 3f : 0f);
            if (Fans.Count > 0) Sfx.Play(Sfx.Roar, Fans[0].transform.position, 1f);
        }

        protected override void BuildGeometry()
        {
            Id = "stadium";
            Blades = 0.32f;
            Score.Clear(); Fans.Clear();
            Sky = new Color(0.16f, 0.24f, 0.5f);
            Horizon = new Color(0.86f, 0.52f, 0.36f);
            SunAngles = new Vector3(48f, -28f, 0f);
            SunColor = new Color(1f, 0.94f, 0.85f);
            Ambient = new Color(0.6f, 0.6f, 0.7f);
            Clouds = 0.35f;
            Fog = true; FogColor = new Color(0.55f, 0.45f, 0.5f); FogStart = 70f; FogEnd = 220f;

            Box("Ground", V(-75, -0.6f, -60), V(75, -0.02f, 60), "Concrete");
            Pitch();
            Goals();
            Boards();
            float[] yaw = { 180f, 0f, 90f, -90f };
            Vector3[] at = { V(0, 0, -HalfWide - 4.6f), V(0, 0, HalfWide + 4.6f), V(HalfLong + 6f, 0, 0), V(-HalfLong - 6f, 0, 0) };
            for (int i = 0; i < 4; i++) Stand(at[i], yaw[i], i < 2 ? 58f : 34f, i);
            Corners();
            Dugouts();
            Fence(-HalfLong - 5.8f, HalfLong + 5.8f, -HalfWide - 4.4f, HalfWide + 4.4f, 3f, 30f);

            Spawn = new Pose(V(0, 0.02f, -8f), Quaternion.identity);
            for (int i = 0; i < 12; i++) RunnerSpawns.Add(V(-20f + i % 6 * 8f, 0.02f, i < 6 ? -8f : 8f));
            MonsterSpawns.Add(V(0, 0, 12f));
            HillSpots.Add(V(0, 0, 0));
            ItemSpots.Add(V(-12, 0, 0)); ItemSpots.Add(V(12, 0, 0));
            Centre = V(0, 0, 0);
            Roam = new Bounds(V(0, 2f, 0), V(HalfLong * 2 + 12f, 8f, HalfWide * 2 + 10f));
        }

        void Pitch()
        {
            const int N = 13;
            float w = (HalfLong * 2 + 6f) / N;
            Box("Base", V(-HalfLong - 5.6f, -0.3f, -HalfWide - 4.2f), V(HalfLong + 5.6f, -0.005f, HalfWide + 4.2f), "Turf");
            var g = new Mason(Geo, "Grass", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 0; i < N; i++)
            {
                float x = -HalfLong - 3f + i * w;
                g.Quad(i % 2 == 0 ? "Turf" : "TurfLight", V(x, 0, -HalfWide - 1.6f), V(x, 0, HalfWide + 1.6f), V(x + w, 0, HalfWide + 1.6f), V(x + w, 0, -HalfWide - 1.6f));
            }
            g.Done();
            var m = new Mason(Geo, "Lines", V(0, 0.012f, 0), 0f) { Grime = 0f };
            Line(m, -HalfLong, -HalfWide, HalfLong, -HalfWide); Line(m, -HalfLong, HalfWide, HalfLong, HalfWide); Line(m, 0, -HalfWide, 0, HalfWide);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * HalfLong;
                Line(m, x, -HalfWide, x, HalfWide);
                Line(m, x, -7.5f, x - s * 7f, -7.5f); Line(m, x, 7.5f, x - s * 7f, 7.5f); Line(m, x - s * 7f, -7.5f, x - s * 7f, 7.5f);
                Line(m, x, -4.2f, x - s * 2.6f, -4.2f); Line(m, x, 4.2f, x - s * 2.6f, 4.2f); Line(m, x - s * 2.6f, -4.2f, x - s * 2.6f, 4.2f);
                Ring(m, V(x - s * 5f, 0, 0), 0, 0.14f, 0, 360);
                Ring(m, V(x - s * 5f, 0, 0), 3.4f, 3.52f, s > 0 ? 180f - 54f : -54f, s > 0 ? 180f + 54f : 54f);
                foreach (int k in new[] { -1, 1 }) Ring(m, V(x, 0, k * HalfWide), 0.9f, 1.0f, s > 0 ? (k > 0 ? 180f : 90f) : (k > 0 ? 270f : 0f), s > 0 ? (k > 0 ? 270f : 180f) : (k > 0 ? 360f : 90f));
            }
            Ring(m, Vector3.zero, 4.2f, 4.32f, 0, 360); Ring(m, Vector3.zero, 0, 0.16f, 0, 360);
            m.Done(false);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Pole", V(a * HalfLong, 0.6f, b * HalfWide), V(0.04f, 0.6f, 0.04f), "White"));
                Small(Deco("Flag", V(a * HalfLong - a * 0.16f, 1.08f, b * HalfWide), V(0.3f, 0.2f, 0.02f), a > 0 ? "Red" : "Blue"));
            }
        }

        static void Line(Mason m, float x0, float z0, float x1, float z1)
        {
            const float w = 0.055f;
            if (Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0)) m.Quad("LineWhite", V(Mathf.Min(x0, x1) - w, 0, z0 - w), V(Mathf.Min(x0, x1) - w, 0, z0 + w), V(Mathf.Max(x0, x1) + w, 0, z0 + w), V(Mathf.Max(x0, x1) + w, 0, z0 - w), false);
            else m.Quad("LineWhite", V(x0 - w, 0, Mathf.Min(z0, z1)), V(x0 - w, 0, Mathf.Max(z0, z1)), V(x0 + w, 0, Mathf.Max(z0, z1)), V(x0 + w, 0, Mathf.Min(z0, z1)), false);
        }

        /// <summary>Part of a ring: 0 = towards +X, 90 = towards +Z.</summary>
        static void Ring(Mason m, Vector3 c, float r0, float r1, float from, float to)
        {
            int n = Mathf.Max(5, Mathf.CeilToInt((to - from) / 11f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(from, to, i / (float)n), b = Mathf.Deg2Rad * Mathf.Lerp(from, to, (i + 1) / (float)n);
                Vector3 da = V(Mathf.Cos(a), 0, Mathf.Sin(a)), db = V(Mathf.Cos(b), 0, Mathf.Sin(b));
                if (r0 < 0.01f) m.Tri("LineWhite", c, c + db * r1, c + da * r1, false);
                else m.Quad("LineWhite", c + da * r0, c + db * r0, c + db * r1, c + da * r1, false);
            }
        }

        void Goals()
        {
            foreach (int s in new[] { -1, 1 })
            {
                var m = new Mason(Geo, "Goal", V(s * HalfLong, 0, 0), s > 0 ? 90f : -90f) { Grime = 0f };
                // From here on +Z goes into the net.
                const float w = GoalHalf + 0.06f, h = GoalHigh + 0.06f, d = 1.35f, r = 0.12f;
                foreach (int k in new[] { -1, 1 })
                {
                    m.Beam("White", V(k * w, 0, 0), V(k * w, h, 0), r);
                    m.Beam("Metal", V(k * w, h, 0), V(k * w, h * 0.94f, d * 0.55f), 0.045f, false);
                    m.Beam("Metal", V(k * w, h * 0.94f, d * 0.55f), V(k * w, 0, d), 0.045f, false);
                    m.Beam("Metal", V(k * w, 0.03f, 0), V(k * w, 0.03f, d), 0.045f, false);
                }
                m.Beam("White", V(-w - r / 2, h, 0), V(w + r / 2, h, 0), r);
                m.Beam("Metal", V(-w, 0.03f, d), V(w, 0.03f, d), 0.045f, false);
                // The net: thin strings, and flat walls that stop the ball
                const float q = 0.018f, e = 0.27f;
                for (float x = -w; x <= w + 0.01f; x += e) { m.Beam("White", V(x, h, 0), V(x, h * 0.94f, d * 0.55f), q, false); m.Beam("White", V(x, h * 0.94f, d * 0.55f), V(x, 0, d), q, false); }
                for (float t = 0; t <= 1.001f; t += 0.13f) { Vector3 p = Vector3.Lerp(V(0, h * 0.94f, d * 0.55f), V(0, 0, d), t); m.Beam("White", V(-w, p.y, p.z), V(w, p.y, p.z), q, false); foreach (int k in new[] { -1, 1 }) m.Beam("White", V(k * w, p.y, 0), V(k * w, p.y, p.z), q, false); }
                for (float t = 0.25f; t < 1f; t += 0.25f) foreach (int k in new[] { -1, 1 }) m.Beam("White", V(k * w, 0, d * t), V(k * w, h * (t < 0.55f ? 0.97f : 0.94f * (1f - (t - 0.55f) / 0.45f * 0.6f)), d * t), q, false);
                m.Done(false);
                float x0 = s * HalfLong, back = s * (HalfLong + d);
                Barrier(V(Mathf.Min(back, back + s * 0.3f), 0, -w), V(Mathf.Max(back, back + s * 0.3f), h, w));
                foreach (int k in new[] { -1, 1 }) Barrier(V(Mathf.Min(x0, back), 0, k * w - 0.05f), V(Mathf.Max(x0, back), h, k * w + 0.05f));
                Barrier(V(Mathf.Min(x0, back), h, -w), V(Mathf.Max(x0, back), h + 0.1f, w));
            }
        }

        void Boards()
        {
            string[] ads = { "NOSE OIL", "BANANA FUEL", "PEEL FC", "BIG SNIFF TV", "HOOT & SONS", "MONKEY MOTORS", "GRIP TAPE CO", "TREE BANK" };
            string[] back = { "Blue", "Yellow", "Curtain", "Red", "Green", "Purple", "White", "Orange" };
            float x = HalfLong + 3f, z = HalfWide + 1.6f;
            int n = 0;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 9; i++, n++)
                {
                    float w = x * 2 / 9f, c = -x + (i + 0.5f) * w;
                    Box("Board", V(c - w / 2, 0, s * z - 0.08f), V(c + w / 2, 0.95f, s * z + 0.08f), back[n % 8], false);
                    Sign(ads[n % 8], V(c, 0.5f, s * (z - 0.1f)), s > 0 ? 180f : 0f, 0.62f, n % 8 == 1 || n % 8 == 6 ? Color.black : Color.white);
                }
                for (int i = 0; i < 5; i++, n++)
                {
                    float w = z * 2 / 5f, c = -z + (i + 0.5f) * w;
                    Box("Board", V(s * x - 0.08f, 0, c - w / 2), V(s * x + 0.08f, 0.95f, c + w / 2), back[n % 8], false);
                    Sign(ads[n % 8], V(s * (x - 0.1f), 0.5f, c), s > 0 ? -90f : 90f, 0.62f, n % 8 == 1 || n % 8 == 6 ? Color.black : Color.white);
                }
            }
            // A net behind each goal and glass along the sides: the ball stays in most of the time, and so do you.
            foreach (int s in new[] { -1, 1 }) { Barrier(V(-x, 0.9f, s * z - 0.1f), V(x, 2.6f, s * z + 0.1f)); Barrier(V(s * x - 0.1f, 0.9f, -z), V(s * x + 0.1f, 6f, z)); }
        }

        /// <summary>Its front looks at -Z before it's turned.</summary>
        void Stand(Vector3 pos, float yaw, float wide, int side)
        {
            var m = new Mason(Geo, "Stand", pos, yaw);
            const int Rows = 11;
            const float Deep = 0.95f, High = 0.62f, Low = 1.5f;
            float w = wide / 2;
            string club = side == 0 ? "Red" : side == 1 ? "Blue" : "White";
            m.Box("Concrete", -w, 0, 0, w, Low - 0.2f, 0.25f);
            for (int r = 0; r < Rows; r++)
            {
                m.Box("Concrete", -w, Low + (r - 1) * High - 0.2f, r * Deep, w, Low + r * High, (r + 1) * Deep, true, Mason.Side.None);
                int blocks = Mathf.RoundToInt(wide / 9f);
                for (int k = 0; k < blocks; k++) m.Box(club, -w + 0.5f + k * wide / blocks, Low + r * High, r * Deep + 0.5f, -w + (k + 1) * wide / blocks - 0.5f, Low + r * High + 0.34f, r * Deep + 0.86f, false);
            }
            float back = Rows * Deep, top = Low + Rows * High;
            m.Box("Zinc", -w, 0, back, w, top + 4.2f, back + 0.25f);
            int beams = Mathf.RoundToInt(wide / 8f);
            for (int i = 0; i <= beams; i++)
            {
                float x = -w + 0.3f + i * (wide - 0.6f) / beams;
                m.Beam("White", V(x, 0, back + 0.4f), V(x, top + 5.6f, back - 0.2f), 0.3f);
                m.Beam("White", V(x, top + 5.5f, back - 0.2f), V(x, top + 4.4f, 1.6f), 0.22f, false);
                m.Beam("White", V(x, top + 3f, back + 0.3f), V(x, top + 4.7f, 5f), 0.14f, false);
            }
            m.Hexa("Zinc", V(-w - 0.4f, top + 4.45f, 1f), V(w + 0.4f, top + 4.45f, 1f), V(w + 0.4f, top + 4.6f, 1f), V(-w - 0.4f, top + 4.6f, 1f), V(-w - 0.4f, top + 5.6f, back + 0.6f), V(w + 0.4f, top + 5.6f, back + 0.6f), V(w + 0.4f, top + 5.75f, back + 0.6f), V(-w - 0.4f, top + 5.75f, back + 0.6f));
            m.Box(club, -w - 0.4f, top + 4.2f, 0.8f, w + 0.4f, top + 4.9f, 1f, false, Mason.Side.None);
            for (int i = 0; i < beams; i++) m.Box("Light", -w + (i + 0.5f) * wide / beams - 0.8f, top + 4.36f, 1.6f, -w + (i + 0.5f) * wide / beams + 0.8f, top + 4.44f, 2f, false, Mason.Side.None);
            m.Done(false);

            // The people. Two halves that don't jump at the same moment.
            var q = Quaternion.Euler(0, yaw, 0);
            for (int half = 0; half < 2; half++)
            {
                var c = new GameObject("Crowd").AddComponent<Crowd>();
                c.transform.SetParent(Dynamic, false);
                c.transform.SetPositionAndRotation(pos, q);
                c.Team = side < 2 ? side : -1;
                c.Fill(w - 0.7f, Rows, Deep, High, Low, half, side * 2 + half);
                Fans.Add(c);
            }
            if (side >= 2)
            {
                // The big screen over the roof
                Vector3 f = q * Vector3.back, at = pos + q * V(0, top + 7.6f, 3f);
                var b = new Mason(Geo, "Screen", at, yaw) { Grime = 0f };
                b.Box("Gunmetal", -5.2f, -2.3f, 0, 5.2f, 2.3f, 0.5f, false, Mason.Side.None);
                b.Box("Curtain", -4.9f, -2f, -0.04f, 4.9f, 2f, 0f, false, Mason.Side.None);
                b.Beam("Metal", V(-3.5f, -2.3f, 0.3f), V(-3.5f, -4.2f, 0.8f), 0.25f, false); b.Beam("Metal", V(3.5f, -2.3f, 0.3f), V(3.5f, -4.2f, 0.8f), 0.25f, false);
                b.Done(false);
                var t = Make.Text(Dynamic, "0 - 0", at + f * 0.1f, 1.5f, new Color(1f, 0.86f, 0.25f));
                t.transform.localRotation = Quaternion.LookRotation(-f);
                t.lineSpacing = 0.85f;
                Score.Add(t);
            }
        }

        void Corners()
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                Vector3 p = V(a * (HalfLong + 11f), 0, b * (HalfWide + 10f));
                var m = new Mason(Geo, "Tower", p, Quaternion.LookRotation(p).eulerAngles.y);
                foreach (int i in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) m.Beam("Metal", V(i * 1.2f, 0, k * 1.2f), V(i * 0.5f, 21f, k * 0.5f), 0.2f, false);
                for (int h = 0; h < 7; h++) foreach (int i in new[] { -1, 1 })
                {
                    float y0 = h * 3f, y1 = y0 + 3f, r0 = Mathf.Lerp(1.2f, 0.5f, y0 / 21f), r1 = Mathf.Lerp(1.2f, 0.5f, y1 / 21f);
                    m.Beam("Metal", V(-r0, y0, i * r0), V(r1, y1, i * r1), 0.09f, false); m.Beam("Metal", V(i * r0, y0, -r0), V(i * r1, y1, r1), 0.09f, false);
                }
                m.Box("Gunmetal", -2.6f, 20.6f, -0.9f, 2.6f, 24.2f, -0.6f, false, Mason.Side.None);
                for (int i = 0; i < 5; i++) for (int k = 0; k < 3; k++) m.Box("Light", -2.35f + i * 0.98f, 20.9f + k * 1.1f, -1.0f, -1.6f + i * 0.98f, 21.75f + k * 1.1f, -0.9f, false, Mason.Side.None);
                m.Done(false);
                // Walls between the stands, with a gate
                BoxAt("CornerWall", V(a * (HalfLong + 6.2f), 1.6f, b * (HalfWide + 5f)), V(9f, 3.2f, 0.3f), a * b > 0 ? 45f : -45f, "Brick", false);
            }
        }

        void Dugouts()
        {
            foreach (int s in new[] { -1, 1 })
            {
                var m = new Mason(Geo, "Dugout", V(s * 6f, 0, HalfWide + 3.9f), 0f);
                m.Box("Zinc", -2.4f, 0, 0.0f, 2.4f, 1.7f, 0.1f);
                m.Hexa(s > 0 ? "Red" : "Blue", V(-2.5f, 1.6f, -1.3f), V(2.5f, 1.6f, -1.3f), V(2.5f, 1.68f, -1.3f), V(-2.5f, 1.68f, -1.3f), V(-2.5f, 1.72f, 0.1f), V(2.5f, 1.72f, 0.1f), V(2.5f, 1.8f, 0.1f), V(-2.5f, 1.8f, 0.1f));
                foreach (int k in new[] { -1, 1 }) m.Box("Zinc", k * 2.4f - 0.04f, 0, -1.1f, k * 2.4f + 0.04f, 1.65f, 0.1f);
                for (int i = 0; i < 6; i++) m.Box("White", -2.2f + i * 0.75f, 0, -0.55f, -1.6f + i * 0.75f, 0.42f, -0.1f);
                m.Done();
            }
        }
    }

    /// <summary>A block of supporters in one mesh. They sway, and jump up and down when their team scores.</summary>
    public class Crowd : MonoBehaviour
    {
        public int Team;
        float _joy, _phase;
        Vector3 _home;
        AudioSource _hum;

        public void Cheer(float seconds) => _joy = Mathf.Max(_joy, seconds);

        public void Fill(float half, int rows, float deep, float high, float low, int which, int seed)
        {
            var rng = new System.Random(77 + seed);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
            Color[] mix = { new Color(0.86f, 0.13f, 0.11f), new Color(0.12f, 0.34f, 0.92f), new Color(0.95f, 0.95f, 0.95f), new Color(0.98f, 0.8f, 0.15f) };
            Color[] fur = { new Color(0.45f, 0.25f, 0.13f), new Color(0.62f, 0.38f, 0.2f), new Color(0.32f, 0.19f, 0.11f), new Color(0.72f, 0.5f, 0.3f) };
            Color skin = new Color(0.93f, 0.55f, 0.47f);
            for (int r = 0; r < rows; r++)
                for (float x = -half; x < half; x += 0.92f)
                {
                    if (rng.Next(2) != which || rng.NextDouble() < 0.12) continue;
                    Vector3 p = new Vector3(x + (float)rng.NextDouble() * 0.2f, low + r * high + 0.3f, r * deep + 0.55f);
                    Color shirt = Team >= 0 && rng.NextDouble() < 0.86 ? mix[Team] : mix[rng.Next(4)], f = fur[rng.Next(4)];
                    Lump(v, n, c, t, p + new Vector3(0, 0.24f, 0), new Vector3(0.36f, 0.5f, 0.3f), shirt);
                    Lump(v, n, c, t, p + new Vector3(0, 0.63f, -0.02f), new Vector3(0.28f, 0.28f, 0.27f), f);
                    Lump(v, n, c, t, p + new Vector3(0, 0.55f, -0.2f), new Vector3(0.09f, 0.18f, 0.11f), skin);
                    // Arms up, or a scarf
                    if (rng.Next(3) == 0) foreach (int s in new[] { -1, 1 }) Lump(v, n, c, t, p + new Vector3(s * 0.25f, 0.62f, -0.04f), new Vector3(0.09f, 0.5f, 0.09f), f);
                    else if (rng.Next(3) == 0) Lump(v, n, c, t, p + new Vector3(0, 0.98f, -0.06f), new Vector3(0.72f, 0.13f, 0.03f), Team >= 0 ? mix[Team] : mix[rng.Next(2)]);
                }
            var m = new Mesh { name = "Crowd", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            gameObject.layer = Layers.World;
            gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Palette.Mat("White");
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _home = transform.position;
            _phase = seed * 1.7f;
            if (which == 0) _hum = Sfx.Looped(gameObject, Sfx.CrowdHum, 0.16f, true);
        }

        /// <summary>A box without a bottom or a back: nobody ever sees those.</summary>
        static void Lump(List<Vector3> v, List<Vector3> n, List<Color32> c, List<int> t, Vector3 at, Vector3 size, Color col)
        {
            Vector3 h = size * 0.5f;
            Vector3[] way = { Vector3.back, Vector3.left, Vector3.right, Vector3.up };
            foreach (var w in way)
            {
                Vector3 up = w == Vector3.up ? Vector3.forward : Vector3.up, right = Vector3.Cross(up, w);
                Vector3 o = at + Vector3.Scale(w, h);
                int k = v.Count;
                Vector3 a = Vector3.Scale(right, h), b = Vector3.Scale(up, h);
                v.Add(o - a - b); v.Add(o - a + b); v.Add(o + a + b); v.Add(o + a - b);
                Color32 dim = Color.Lerp(col, Color.black, 0.28f), full = col;
                c.Add(w == Vector3.up ? full : dim); c.Add(full); c.Add(full); c.Add(w == Vector3.up ? full : dim);
                for (int i = 0; i < 4; i++) n.Add(w);
                bool flip = Vector3.Dot(Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]), w) < 0f;
                t.AddRange(flip ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
        }

        void Update()
        {
            _joy -= Time.deltaTime;
            float t = Time.time + _phase, y = _joy > 0f ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.34f * Mathf.Clamp01(_joy) : Mathf.Max(0f, Mathf.Sin(t * 0.9f)) * 0.03f;
            transform.position = _home + new Vector3(0, y, 0) + transform.right * Mathf.Sin(t * 1.1f) * 0.04f;
            if (_hum != null) _hum.volume = Mathf.MoveTowards(_hum.volume, _joy > 0f ? 0.6f : 0.16f, Time.deltaTime * 0.6f);
        }
    }

    /// <summary>Paper raining down after a goal or a win: one mesh, gone after a few seconds.</summary>
    public class Confetti : MonoBehaviour
    {
        const int Many = 90;
        readonly Vector3[] _p = new Vector3[Many], _v = new Vector3[Many], _corners = new Vector3[Many * 4];
        Mesh _mesh;
        float _age;

        public static void Throw(Vector3 at)
        {
            var c = new GameObject("Confetti").AddComponent<Confetti>();
            c.transform.position = at;
            c.Build();
        }

        void Build()
        {
            var col = new Color32[Many * 4]; var tri = new int[Many * 12];
            for (int i = 0; i < Many; i++)
            {
                _v[i] = Random.insideUnitSphere * 5f + Vector3.up * 7f;
                Color32 c = Color.HSVToRGB(Random.value, 0.8f, 1f);
                for (int k = 0; k < 4; k++) col[i * 4 + k] = c;
                int a = i * 4, b = i * 12;
                int[] q = { a, a + 1, a + 2, a, a + 2, a + 3, a, a + 2, a + 1, a, a + 3, a + 2 };
                for (int k = 0; k < 12; k++) tri[b + k] = q[k];
            }
            _mesh = new Mesh { name = "Confetti" };
            _mesh.vertices = _corners; _mesh.colors32 = col; _mesh.triangles = tri;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Palette.Mat("White");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > 5f) { Destroy(gameObject); return; }
            float size = 0.06f * Mathf.Clamp01((5f - _age) * 1.5f);
            for (int i = 0; i < Many; i++)
            {
                _v[i] = Vector3.Lerp(_v[i], new Vector3(Mathf.Sin(_age * 3f + i) * 0.7f, -1.5f, Mathf.Cos(_age * 2.6f + i * 2f) * 0.7f), 1f - Mathf.Exp(-1.9f * dt));
                _p[i] += _v[i] * dt;
                var q = Quaternion.Euler(_age * 300f + i * 40f, i * 77f, _age * 210f + i * 13f);
                Vector3 a = q * new Vector3(size, 0, 0), b = q * new Vector3(0, size * 0.6f, 0);
                _corners[i * 4] = _p[i] - a - b; _corners[i * 4 + 1] = _p[i] - a + b; _corners[i * 4 + 2] = _p[i] + a + b; _corners[i * 4 + 3] = _p[i] + a - b;
            }
            _mesh.vertices = _corners;
        }
        void OnDestroy() { if (_mesh != null) Destroy(_mesh); }
    }
}
