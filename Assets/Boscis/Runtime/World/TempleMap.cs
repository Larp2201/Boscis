using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Temple of the Hot Nose: stone platforms, bridges and a stepped pyramid inside a volcano. Below is lava.</summary>
    public class TempleMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        const float Lava = -7f;

        protected override void BuildGeometry()
        {
            Id = "volcano";
            Sky = new Color(0.1f, 0.03f, 0.03f); Horizon = new Color(0.42f, 0.13f, 0.05f); Below = new Color(0.5f, 0.15f, 0.03f);
            SunAngles = new Vector3(58f, 30f, 0f); SunColor = new Color(1f, 0.62f, 0.4f);
            Fog = true; FogColor = new Color(0.3f, 0.09f, 0.04f); FogStart = 25f; FogEnd = 120f;
            Roam = new Bounds(V(0, 5f, 0), V(94f, 22f, 94f)); FallY = Lava + 0.3f; PlaneRoom = 5f; High = 28f;
            Box("Lava", V(-70, Lava - 0.4f, -70), V(70, Lava, 70), "Lava", false, false);
            Rocks();
            var m = new Mason(Geo, "Temple", Vector3.zero, 0f) { Grime = 0.5f };
            // The middle: a pyramid in four steps with stairs on every side and a room inside
            Isle(m, V(0, 0, 0), 17f, "Limestone");
            float[] half = { 10f, 7.6f, 5.2f, 3f };
            for (int i = 0; i < 4; i++)
            {
                float h = half[i], y0 = i * 1.7f, y1 = y0 + 1.7f;
                if (i < 2) { foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Box("PyramidStone", a < 0 ? -h : 1.3f, y0, b < 0 ? -h : 1.3f, a < 0 ? -1.3f : h, y1, b < 0 ? -1.3f : h); }
                else m.Box("PyramidStone", -h, y0, -h, h, y1, h, true, Mason.Side.None);
                m.Box("OldGold", -h - 0.06f, y1 - 0.18f, -h - 0.06f, h + 0.06f, y1 - 0.06f, h + 0.06f, false);
            }
            // Steps from each terrace to the next, front and back
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 10; k++)
            {
                float x0 = i < 2 ? (i == 0 ? 1.6f : 3f) + k * 0.256f : (i == 2 ? 4.3f : 1.4f) - (k + 1) * 0.256f, y0 = i * 1.7f, z = s * half[i];
                m.Box("Limestone", s > 0 ? x0 : -x0 - 0.256f, y0, Mathf.Min(z, z + s * 1.3f), s > 0 ? x0 + 0.256f : -x0, y0 + (k + 1) * 0.17f, Mathf.Max(z, z + s * 1.3f));
                if (k == 9 && i < 2) m.Box("Limestone", s > 0 ? x0 : -x0 - 1.5f, y0, Mathf.Min(z, z + s * 1.3f), s > 0 ? x0 + 1.5f : -x0, y0 + 1.7f, Mathf.Max(z, z + s * 1.3f));
                if (k == 9 && i >= 2) m.Box("Limestone", s > 0 ? x0 - (i == 2 ? 1.4f : 0.7f) : -x0, y0, Mathf.Min(z, z + s * 1.3f), s > 0 ? x0 : -x0 + (i == 2 ? 1.4f : 0.7f), y0 + 1.7f, Mathf.Max(z, z + s * 1.3f)); // somewhere to stand at the top
            }
            foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 })
            {
                // Climbing blocks on the outside corners
                for (int i = 0; i < 4; i++) m.Box("Limestone", s * (half[i] + 0.7f) - 0.7f, i * 1.7f, k * 2.2f - 0.7f, s * (half[i] + 0.7f) + 0.7f, i * 1.7f + 0.85f, k * 2.2f + 0.7f);
                m.Beam("OldGold", V(s * 2.4f, 6.8f, k * 2.4f), V(s * 2.4f, 10f, k * 2.4f), 0.4f);
            }
            m.Box("PyramidStone", -3f, 10f, -3f, 3f, 10.5f, 3f, true, Mason.Side.None); m.Box("OldGold", -1.6f, 10.5f, -1.6f, 1.6f, 11.2f, 1.6f);
            m.Round("OldGold", V(0, 6.8f, 0), 0.8f, 0.55f, 0.9f, 8); m.Round("Flame", V(0, 7.7f, 0), 0.12f, 0.42f, 0.5f, 8, false); m.Round("FlameCore", V(0, 8.2f, 0), 0.42f, 0.05f, 0.6f, 8, false);
            // Six islands round it, each with something else on it, joined by stone bridges with holes
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f; Vector3 c = Quaternion.Euler(0, a, 0) * V(0, (i % 3 - 1) * 1.6f, 34f);
                Isle(m, c, 7.5f, i % 2 == 0 ? "Basalt" : "Limestone");
                Bridge(m, Quaternion.Euler(0, a, 0) * V(0, 0, 16.4f), Quaternion.Euler(0, a, 0) * V(0, c.y, 27f), i);
                Vector3 n = Quaternion.Euler(0, a + 60f, 0) * V(0, ((i + 1) % 3 - 1) * 1.6f, 34f), d = (n - c); d.y = 0; d = d.normalized;
                Stones(m, c + d * 7.6f, n - d * 7.6f);
                Island(m, i, c, a);
                RunnerSpawns.Add(c + Quaternion.Euler(0, a, 0) * V(i == 1 ? 4.5f : 2f, 0.1f, i == 1 ? -3.6f : 4.5f)); ItemSpots.Add(c + Quaternion.Euler(0, a, 0) * V(-3f, 0.1f, -3f));
                Lamp(c + V(0, 3f, 0), new Color(1f, 0.5f, 0.2f), 14f, 1.7f);
            }
            m.Done();
            for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 45f + i * 90f, 0); Prop("Brazier", q * V(0, 0, 16.3f), 0f); Lamp(q * V(0, 1.6f, 16f), new Color(1f, 0.55f, 0.2f), 10f, 1.7f); Prop("Statue", q * V(2.4f, 0, 12.6f), 45f + i * 90f); }
            Lamp(V(0, 1.7f, 0), new Color(1f, 0.7f, 0.3f), 8f, 1.6f); Prop("Treasure", V(0.7f, 0.02f, 0.7f), 45f);
            Lamp(V(0, 8.6f, 0), new Color(1f, 0.6f, 0.25f), 12f, 2f); for (int i = 0; i < 4; i++) Lamp(Quaternion.Euler(0, i * 90f, 0) * V(0, Lava + 3f, 21f), new Color(1f, 0.35f, 0.08f), 18f, 2f);
            Spawn = new Pose(V(0, 0.1f, -12f), Quaternion.identity);
            for (int i = 0; i < 4; i++) RunnerSpawns.Add(Quaternion.Euler(0, i * 90f + 20f, 0) * V(0, 0.1f, 12.4f));
            MonsterSpawns.Add(V(0, 0.1f, 12f)); HillSpots.Add(V(0, 6.9f, 1.6f)); HillSpots.Add(V(0, 0.1f, -12f));
            Centre = Vector3.zero;
        }

        static void Isle(Mason m, Vector3 c, float r, string mat)
        {
            m.Round(mat, c - V(0, 1.2f, 0), r, r, 1.2f, 14);
            m.Round("Basalt", V(c.x, Lava - 1f, c.z), r * 0.55f, r * 0.94f, c.y - 1.2f - Lava + 1f, 14, true, false);
        }

        static void Bridge(Mason m, Vector3 a, Vector3 b, int seed)
        {
            Vector3 along = b - a; Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
            const int N = 9;
            for (int i = 0; i < N; i++)
            {
                Vector3 p = a + along * (i / (float)N), q = a + along * ((i + 0.94f) / N);
                float w0 = (i * 3 + seed) % 5 == 2 ? -0.7f : -1.5f, w1 = (i * 3 + seed) % 5 == 4 ? 0.7f : 1.5f; // a piece of a slab is missing here and there
                Vector3 d = Vector3.down * 0.5f;
                m.Hexa("PyramidStone", p + side * w0 + d, p + side * w1 + d, q + side * w1 + d, q + side * w0 + d, p + side * w0, p + side * w1, q + side * w1, q + side * w0);
            }
        }

        static void Stones(Mason m, Vector3 a, Vector3 b)
        {
            for (int i = 1; i < 8; i++) { Vector3 p = Vector3.Lerp(a, b, i / 8f) + V(Mathf.Sin(i * 2.1f) * 0.7f, 0, Mathf.Cos(i * 1.7f) * 0.7f); m.Round("Basalt", V(p.x, Lava - 1f, p.z), 0.75f, 1.15f, p.y - Lava + 0.9f, 8); }
        }

        void Island(Mason m, int i, Vector3 c, float a)
        {
            var q = Quaternion.Euler(0, a, 0);
            System.Func<float, float, float, Vector3> at = (x, y, z) => c + q * V(x, y, z);
            switch (i)
            {
                case 0: for (int k = 0; k < 8; k++) { var p = c + Quaternion.Euler(0, k * 45f + 22f, 0) * V(0, 0, 6.2f); float h = k % 3 == 1 ? 1.6f : 4.6f; m.Round("Limestone", p, 0.55f, 0.45f, h, 10); if (h > 4f) m.Box("Limestone", p.x - 0.7f, p.y + h, p.z - 0.7f, p.x + 0.7f, p.y + h + 0.4f, p.z + 0.7f); } break;
                case 1: Prop("SkullRock", at(0, 3.3f, 3f), a + 180f); break;
                case 2: for (int k = 0; k < 14; k++) { var p = c + Quaternion.Euler(0, k * 40f, 0) * V(0, 0, 3.4f - k * 0.1f); m.Round("PyramidStone", p, 0.95f, 0.9f, 0.7f + k * 0.62f, 7); } HillSpots.Add(at(-5.6f, 0.1f, 0)); break;
                case 3: Prop("GibbetCage", at(-3f, 0, 3f), a); Prop("GibbetCage", at(3f, 0, 3f), a + 40f); Prop("Skeleton", at(0, 0, 4f), a + 180f); m.Box("PyramidStone", at(0, 0, 0).x - 1.2f, c.y, at(0, 0, 0).z - 0.7f, at(0, 0, 0).x + 1.2f, c.y + 1f, at(0, 0, 0).z + 0.7f); break;
                case 4: Prop("HangVine", at(-3f, 0, 0), a); for (int k = 0; k < 6; k++) Prop(k % 2 == 0 ? "JungleTree" : "Fern", c + Quaternion.Euler(0, k * 60f, 0) * V(0, -0.1f, 4.8f), k * 70f).transform.localScale = Vector3.one * (k % 2 == 0 ? 0.55f : 1.2f); break;
                case 5: for (int k = 0; k < 5; k++) Prop("Geode", c + Quaternion.Euler(0, k * 72f, 0) * V(0, 0, 4.6f), k * 60f); m.Round("OldGold", c, 1.4f, 1.1f, 0.5f, 12); m.Round("OldGold", c + V(0, 0.5f, 0), 0.5f, 0.9f, 1.3f, 12); break;
            }
        }

        void Rocks()
        {
            // The inside of the volcano: a ring of walls, narrower at the top, so there's a round piece of sky
            const int N = 36;
            float[] r = { 58f, 52f, 53f, 46f, 40f, 31f }, y = { Lava - 2f, 1f, 9f, 18f, 27f, 36f };
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int k = 0; k < y.Length; k++) for (int i = 0; i <= N; i++) { float a = (i % N) * Mathf.PI * 2f / N, w = r[k] + Mathf.Sin(a * 5f + k * 1.9f) * 2.6f + Mathf.Sin(a * 11f + k) * 1.4f; v.Add(V(Mathf.Cos(a) * w, y[k], Mathf.Sin(a) * w)); }
            for (int k = 0; k + 1 < y.Length; k++) for (int i = 0; i < N; i++) { int a = k * (N + 1) + i, b = a + 1, c = a + N + 1, d = c + 1; t.AddRange(new[] { a, b, d, a, d, c }); }
            Piece("Walls", v, t, "Basalt", false, true);
            Fence(-56, 56, -56, 56, Lava, 50);
            for (int i = 0; i < 5; i++) { float a = i * 72f + 20f; var p = Quaternion.Euler(0, a, 0) * V(0, 0, 50f); BoxAt("LavaFall", p + V(0, 5f, 0), V(3.4f, 26f, 0.6f), a, "Lava", false, false); }
        }
    }
}
