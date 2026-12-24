using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>The Eiffel Tower, a third of its size and every bar of it climbable, with a park in front, a river behind and houses round it.</summary>
    public class ParisMap : CityMap
    {
        static readonly Vector2[] Shape = { new Vector2(0, 20.5f), new Vector2(9.5f, 15.2f), new Vector2(19, 11f), new Vector2(28.5f, 8.3f), new Vector2(38, 6.3f), new Vector2(52, 4.5f), new Vector2(65, 3.3f), new Vector2(78, 2.6f), new Vector2(91, 1.7f) };
        static float Along(Vector2[] k, float y)
        {
            for (int i = 1; i < k.Length; i++) if (y <= k[i].x) return Mathf.Lerp(k[i - 1].y, k[i].y, (y - k[i - 1].x) / (k[i].x - k[i - 1].x));
            return k[k.Length - 1].y;
        }
        static float Out(float y) => Along(Shape, y);
        static readonly Vector2[] LegShape = { new Vector2(0, 8.2f), new Vector2(19, 5f), new Vector2(38, 3.4f) };
        const string Steel = "TowerIron";

        protected override void BuildGeometry()
        {
            Id = "paris";
            Sky = new Color(0.36f, 0.45f, 0.72f);
            Horizon = new Color(1f, 0.74f, 0.52f);
            Ambient = new Color(0.62f, 0.56f, 0.6f);
            SunColor = new Color(1f, 0.8f, 0.56f);
            SunAngles = new Vector3(20f, 62f, 0);
            Fog = true; FogColor = new Color(0.95f, 0.76f, 0.62f); FogStart = 80f; FogEnd = 260f;
            High = 112f;

            Ground();
            Legs();
            Shaft();
            Floors();
            River();
            Houses();
            Park();
            Square();

            Spawn = new Pose(V(0, 0.1f, -36f), Quaternion.identity);
            foreach (float x in new[] { -30f, -24f, -8f, 8f, 24f, 30f }) RunnerSpawns.Add(V(x, 0.1f, -32f));
            foreach (float x in new[] { -28f, 28f }) { RunnerSpawns.Add(V(x, 0.1f, 6f)); RunnerSpawns.Add(V(x, 0.1f, 34f)); }
            MonsterSpawns.Add(V(0, 0.1f, 38f)); MonsterSpawns.Add(V(-34, 0.1f, -60f)); MonsterSpawns.Add(V(34, 0.1f, -60f));
            HillSpots.Add(V(0, 0.1f, -14f)); HillSpots.Add(V(26f, 0.1f, 6f)); HillSpots.Add(V(0, 0.7f, 54f));
            foreach (var p in new[] { V(8f, 19.1f, -8f), V(-8f, 19.1f, 8f), V(5f, 38.1f, 5f), V(3.4f, 78.1f, 3.4f), V(-46f, 0.2f, -30f), V(0, 0.7f, 50f), V(30f, 0.1f, -70f), V(-20f, 0.1f, -52f), V(14f, 0.1f, 0f), V(0, 0.1f, -78f) }) ItemSpots.Add(p);
            foreach (int s in new[] { -1, 1 })
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 8; i++) { float y = i * 2.35f, w = Out(y) + 0.35f; path.Add(V(s * w, y, s * w)); }
                path.Add(V(s * 11.2f, 19.1f, s * 11.2f));
                ClimbPaths.Add(path.ToArray());
            }
            Centre = Vector3.zero;
            Leave(SpawnItem.Escooter, V(24f, 0.1f, -40f), 20f);
            Leave(SpawnItem.Ebike, V(-24f, 0.1f, -40f), -20f);
            Leave(SpawnItem.Skateboard, V(10f, 0.1f, -30f), 90f);
        }

        void Ground()
        {
            Box("Square", V(-46f, -0.4f, -26f), V(46f, 0f, 45f), "Gravel");
            Box("Lawn", V(-13f, -0.4f, -76f), V(13f, 0.06f, -30f), "Grass");
            foreach (int s in new[] { -1, 1 })
            {
                Box("Path", V(s < 0 ? -22f : 13f, -0.4f, -76f), V(s < 0 ? -13f : 22f, 0f, -26f), "Gravel");
                Box("Verge", V(s < 0 ? -36f : 22f, -0.4f, -76f), V(s < 0 ? -22f : 36f, 0.05f, -26f), "Grass");
                Box("Road", V(s < 0 ? -43f : 36f, -0.4f, -76f), V(s < 0 ? -36f : 43f, -0.02f, -26f), "Tarmac");
                Box("Walk", V(s < 0 ? -46f : 43f, -0.4f, -76f), V(s < 0 ? -43f : 46f, 0.12f, -26f), "Sidewalk");
            }
            Box("PathMid", V(-13f, -0.4f, -30f), V(13f, 0f, -26f), "Gravel");
            Box("SouthWalk", V(-46f, -0.4f, -84f), V(46f, 0.02f, -76f), "Sidewalk");
            Fence(-60, 60, -94, 86, -8, 130);
        }

        void Legs()
        {
            float[] ys = { 1.3f, 5.6f, 10f, 14.5f, 19f, 23.7f, 28.5f, 33.2f, 38f };
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                {
                    var foot = new Mason(Geo, "Foot", V(sx * 16.4f, 0, sz * 16.4f), 0f);
                    foot.Hexa("Limestone", V(-5.2f, 0, -5.2f), V(5.2f, 0, -5.2f), V(4.7f, 1.35f, -4.7f), V(-4.7f, 1.35f, -4.7f), V(-5.2f, 0, 5.2f), V(5.2f, 0, 5.2f), V(4.7f, 1.35f, 4.7f), V(-4.7f, 1.35f, 4.7f), true, Mason.Side.Bottom);
                    foot.Done();
                    var m = new Mason(Geo, "Leg", Vector3.zero, 0f) { Grime = 0f };
                    int[] ci = { 0, 1, 1, 0 }, cj = { 0, 0, 1, 1 };
                    for (int k = 0; k + 1 < ys.Length; k++)
                    {
                        m.Tone = 0.86f + 0.14f * k / 7f;
                        var a = new Vector3[4]; var b = new Vector3[4];
                        for (int i = 0; i < 4; i++)
                        {
                            float w0 = Out(ys[k]), l0 = Along(LegShape, ys[k]), w1 = Out(ys[k + 1]), l1 = Along(LegShape, ys[k + 1]);
                            a[i] = V(sx * (w0 - ci[i] * l0), ys[k], sz * (w0 - cj[i] * l0));
                            b[i] = V(sx * (w1 - ci[i] * l1), ys[k + 1], sz * (w1 - cj[i] * l1));
                        }
                        float thick = Mathf.Lerp(0.55f, 0.36f, k / 7f);
                        for (int i = 0; i < 4; i++)
                        {
                            int j = (i + 1) % 4;
                            m.Beam(Steel, a[i], b[i], thick);
                            m.Beam(Steel, b[i], b[j], thick * 0.62f);
                            m.Beam(Steel, a[i], b[j], thick * 0.4f);
                            m.Beam(Steel, a[j], b[i], thick * 0.4f);
                            if (k < 4) { m.Beam(Steel, (a[i] + b[i]) * 0.5f, (a[j] + b[j]) * 0.5f, thick * 0.3f); m.Beam(Steel, (a[i] + a[j]) * 0.5f, (b[i] + b[j]) * 0.5f, thick * 0.26f); }
                        }
                    }
                    NoNav(m.Done());
                }
            // The big arches between the legs
            for (int side = 0; side < 4; side++)
            {
                var m = new Mason(Geo, "Arch", Vector3.zero, side * 90f) { Grime = 0f };
                const int n = 18;
                Vector3 pi = Vector3.zero, po = Vector3.zero;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.PI * i / n, y0 = 3.6f + 12.2f * Mathf.Sin(a), y1 = 3.6f + 13.7f * Mathf.Sin(a);
                    Vector3 p = V(-12.0f * Mathf.Cos(a), y0, -Out(y0) + 0.25f), q = V(-13.2f * Mathf.Cos(a), y1, -Out(y1) + 0.25f);
                    if (i > 0) { m.Beam(Steel, pi, p, 0.34f); m.Beam(Steel, po, q, 0.3f); m.Beam(Steel, pi, q, 0.12f, false); m.Beam(Steel, po, p, 0.12f, false); }
                    m.Beam(Steel, p, q, 0.16f, false);
                    pi = p; po = q;
                }
                NoNav(m.Done());
            }
        }

        void Shaft()
        {
            float[] ys = { 38f, 43f, 48f, 53f, 58f, 63f, 68f, 73f, 78f, 82f, 86.5f, 91f };
            var m = new Mason(Geo, "Shaft", Vector3.zero, 0f) { Grime = 0f };
            int[] cx = { -1, 1, 1, -1 }, cz = { -1, -1, 1, 1 };
            for (int k = 0; k + 1 < ys.Length; k++)
            {
                if (k == 6) { NoNav(m.Done()); m = new Mason(Geo, "Shaft", Vector3.zero, 0f) { Grime = 0f }; }
                float a = Out(ys[k]), b = Out(ys[k + 1]), t = Mathf.Lerp(0.42f, 0.24f, k / 10f);
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    Vector3 p = V(cx[i] * a, ys[k], cz[i] * a), q = V(cx[i] * b, ys[k + 1], cz[i] * b), r = V(cx[j] * a, ys[k], cz[j] * a), s = V(cx[j] * b, ys[k + 1], cz[j] * b);
                    m.Beam(Steel, p, q, t);
                    m.Beam(Steel, q, s, t * 0.7f);
                    if (k == 0 || k == 8) continue; // the lift comes out here
                    m.Beam(Steel, p, s, t * 0.45f);
                    m.Beam(Steel, r, q, t * 0.45f);
                    m.Beam(Steel, (p + q) * 0.5f, (r + s) * 0.5f, t * 0.4f);
                }
            }
            // The cap, the aerial and a light on top
            m.Box(Steel, -2.1f, 91f, -2.1f, 2.1f, 91.4f, 2.1f, true, Mason.Side.None);
            m.Round(Steel, V(0, 91.4f, 0), 1.5f, 1.1f, 2.6f, 10);
            m.Round("Zinc", V(0, 94f, 0), 1.2f, 0.25f, 1.6f, 10);
            m.Round(Steel, V(0, 95.6f, 0), 0.24f, 0.1f, 11f, 6);
            m.Round("NeonRed", V(0, 106.6f, 0), 0.22f, 0.1f, 0.5f, 6, false);
            NoNav(m.Done());
        }

        void Floors()
        {
            // First floor: a wide ring round a hole with the stairs and the lift in it
            const float A = 13.2f, H = 4.3f, F1 = 19f, F2 = 38f, F3 = 78f;
            foreach (int s in new[] { -1, 1 })
            {
                Box("Floor1", V(-A, F1 - 0.4f, s < 0 ? -A : H), V(A, F1, s < 0 ? -H : A), "Deck");
                Box("Floor1", V(s < 0 ? -A : H, F1 - 0.4f, -H), V(s < 0 ? -H : A, F1, H), "Deck");
            }
            var m = new Mason(Geo, "Tower floors", Vector3.zero, 0f) { Grime = 0f };
            for (int side = 0; side < 4; side++)
            {
                m.Turn = Quaternion.Euler(0, side * 90f, 0);
                m.Box(Steel, -A - 0.1f, F1 - 1.9f, -A - 0.15f, A + 0.1f, F1 - 0.05f, -A, true, Mason.Side.None);
                for (int i = 0; i < 12; i++) { float x = -A + 1.1f + i * 2.2f; m.Flat("Gold", x - 0.5f, F1 - 1.35f, x + 0.5f, F1 - 1.15f, -A - 0.17f); }
                Railing(m, Steel, V(-A, F1, -A + 0.1f), V(A, F1, -A + 0.1f), 1.1f, 0.55f, 0.05f);
                m.Box(Steel, -8.1f, F2 - 1.3f, -8.15f, 8.1f, F2 - 0.05f, -8f, true, Mason.Side.None);
                Railing(m, Steel, V(-8f, F2, -7.9f), V(8f, F2, -7.9f), 1.1f, 0.55f, 0.05f);
                Railing(m, Steel, V(-4.4f, F3, -4.3f), V(4.4f, F3, -4.3f), 1.2f, 0.5f, 0.05f);
                m.Hexa(Steel, V(-2.8f, F3 - 2.2f, -2.8f), V(2.8f, F3 - 2.2f, -2.8f), V(4.4f, F3 - 0.4f, -4.4f), V(-4.4f, F3 - 0.4f, -4.4f), V(-2.6f, F3 - 2.2f, -2.6f), V(2.6f, F3 - 2.2f, -2.6f), V(4.2f, F3 - 0.4f, -4.2f), V(-4.2f, F3 - 0.4f, -4.2f));
                if (side > 0) Railing(m, Steel, V(-H, F1, -H), V(H, F1, -H), 1f, 0.6f, 0.05f);
                else { Railing(m, Steel, V(-H, F1, -H), V(-1.1f, F1, -H), 1f, 0.6f, 0.05f); Railing(m, Steel, V(1.1f, F1, -H), V(H, F1, -H), 1f, 0.6f, 0.05f); }
            }
            m.Done();
            Box("Floor2", V(-8.1f, F2 - 0.4f, -8.1f), V(8.1f, F2, 8.1f), "Deck");
            Box("Floor3", V(-4.4f, F3 - 0.4f, -4.4f), V(4.4f, F3, 4.4f), "Deck");
            Box("LiftBridge", V(-1.1f, F1 - 0.25f, -H - 0.05f), V(1.1f, F1, -1.6f), "Metal");

            // Stairs winding up round the lift
            var st = new Mason(Geo, "Tower stairs", Vector3.zero, 0f) { Grime = 0f };
            const float R = 3.3f, W = 0.85f, Rise = F1 / 8f;
            Vector3[] c = { V(-R, 0, R), V(-R, 0, -R), V(R, 0, -R), V(R, 0, R) };
            for (int k = 0; k < 8; k++)
            {
                Vector3 a = c[k % 4] + Vector3.up * Rise * k, b = c[(k + 1) % 4] + Vector3.up * Rise * (k + 1), d = (c[(k + 1) % 4] - c[k % 4]).normalized, side = Vector3.Cross(Vector3.up, d);
                Vector3 from = a + d * W, to = b - d * W;
                if (k > 0) st.Box("Metal", a.x - W, a.y - 0.12f, a.z - W, a.x + W, a.y, a.z + W, true, Mason.Side.None);
                Vector3 l = side * W, t = Vector3.down * 0.16f;
                st.Hexa("Metal", from + t - l, from + t + l, from + l, from - l, to + t - l, to + t + l, to + l, to - l);
                Vector3 inner = Vector3.Dot(side, a) < 0f ? side : -side;
                foreach (int s in new[] { -1, 1 }) { Vector3 o = inner * s * W; st.Beam(Steel, from + o + Vector3.up, to + o + Vector3.up, 0.06f); for (int i = 0; i <= 3; i++) { Vector3 p = Vector3.Lerp(from, to, i / 3f) + o; st.Beam(Steel, p, p + Vector3.up, 0.05f); } }
            }
            st.Box("Metal", -R - W, F1 - 0.12f, R - W, -R + W, F1, R + 1.1f, true, Mason.Side.None);
            st.Done();
            Lift.Create(transform, Geo, Floor("GROUND", 0.02f), Floor("FIRST FLOOR", F1), Floor("SECOND FLOOR", F2), Floor("THE TOP", F3));

            // Something to find up there
            foreach (var p in new[] { V(-9.5f, F1, -9.5f), V(9.5f, F1, 9.5f), V(-9.5f, F1, 6f) }) { Prop("Table", p, 0f); Prop("Stool", p + V(1.1f, 0, 0.2f), 40f); Prop("Stool", p + V(-1f, 0, -0.4f), 190f); }
            Prop("Vending", V(8.6f, F1, -12f), 180f); Prop("Bench", V(0, F2, 7f), 180f); Prop("Barrel", V(-6.6f, F2, -6.6f), 0f); Prop("Crate", V(6.4f, F2, -6.4f), 30f); Prop("Palm", V(-9.8f, F1, 10.4f), 0f).transform.localScale = Vector3.one * 0.5f;
            foreach (int s in new[] { -1, 1 }) { Lamp(V(s * 9f, F1 + 3f, 0), new Color(1f, 0.8f, 0.5f), 12f, 1.2f); Lamp(V(s * 14f, 4f, s * 14f), new Color(1f, 0.75f, 0.42f), 16f, 1.4f); Lamp(V(-s * 14f, 4f, s * 14f), new Color(1f, 0.75f, 0.42f), 16f, 1.4f); }
            Sign("SECOND FLOOR: TAKE THE LIFT\nOR JUST CLIMB", V(0, F1 + 2.95f, -1.76f), 180f, 0.16f, new Color(1f, 0.85f, 0.4f));
        }
        static KeyValuePair<string, Pose> Floor(string n, float y) => new KeyValuePair<string, Pose>(n, new Pose(V(0, y, 0), Quaternion.identity));

        void River()
        {
            Box("Bed", V(-60f, -4f, 45f), V(60f, -3f, 63f), "Sand");
            Box("Seine", V(-60f, -1.35f, 45.6f), V(60f, -1.2f, 62.4f), "Water", false, false);
            var m = new Mason(Geo, "Quay", Vector3.zero, 0f);
            m.Box("Limestone", -60f, -3.2f, 44.4f, 60f, 0.02f, 45.6f); m.Box("Limestone", -60f, -3.2f, 62.4f, 60f, 0.02f, 63.6f);
            // A low wall along the water, open at the bridge and at the steps
            foreach (float z in new[] { 45f, 63f }) foreach (var r in new[] { new Vector2(-60, -30), new Vector2(-26, -5.6f), new Vector2(5.6f, 26), new Vector2(30, 60) }) m.Box("Limestone", r.x, 0f, z - 0.25f, r.y, 0.85f, z + 0.25f);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 9; i++) m.Box("Limestone", s * 28f - 1.9f, -3f, 45.6f, s * 28f + 1.9f, -0.33f * (i + 1), 46.2f + i * 0.45f); }
            // The bridge
            const float B = 5.2f;
            for (int i = 0; i < 12; i++)
            {
                float z0 = 44f + i * 20f / 12f, z1 = z0 + 20f / 12f, y0 = 0.02f + 0.75f * Mathf.Sin(Mathf.PI * i / 12f), y1 = 0.02f + 0.75f * Mathf.Sin(Mathf.PI * (i + 1) / 12f);
                float u0 = i % 6 / 6f, u1 = u0 + 1f / 6f, a0 = -2.9f + 2.5f * Mathf.Sin(Mathf.PI * u0), a1 = -2.9f + 2.5f * Mathf.Sin(Mathf.PI * u1);
                m.Hexa("Limestone", V(-B, a0, z0), V(B, a0, z0), V(B, y0, z0), V(-B, y0, z0), V(-B, a1, z1), V(B, a1, z1), V(B, y1, z1), V(-B, y1, z1), true, Mason.Side.Front | Mason.Side.Back);
                foreach (int s in new[] { -1, 1 }) m.Hexa("Limestone", V(s * B - 0.2f, y0, z0), V(s * B + 0.2f, y0, z0), V(s * B + 0.2f, y0 + 0.9f, z0), V(s * B - 0.2f, y0 + 0.9f, z0), V(s * B - 0.2f, y1, z1), V(s * B + 0.2f, y1, z1), V(s * B + 0.2f, y1 + 0.9f, z1), V(s * B - 0.2f, y1 + 0.9f, z1));
            }
            m.Box("Limestone", -B - 0.6f, -3f, 52.9f, B + 0.6f, 0.4f, 55.1f, true, Mason.Side.Bottom);
            m.Done();
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 45f, 63f }) StreetLight(V(s * 6.4f, 0, z + (z < 50f ? -0.8f : 0.8f)), 0f, new Color(1f, 0.8f, 0.5f));
            // A boat for tourists
            var b = new Mason(Geo, "Boat", V(20f, -1.3f, 54f), 90f) { Grime = 0f };
            b.Hexa("White", V(-1.5f, -0.5f, -8f), V(1.5f, -0.5f, -8f), V(2.1f, 0.9f, -9f), V(-2.1f, 0.9f, -9f), V(-1.5f, -0.5f, 8f), V(1.5f, -0.5f, 8f), V(2.1f, 0.9f, 8f), V(-2.1f, 0.9f, 8f));
            b.Box("Blue", -2.15f, 0.55f, -8.9f, 2.15f, 0.75f, 8.05f, false, Mason.Side.None);
            for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) { b.Beam("White", V(s * 1.8f, 0.9f, -6f + i * 3f), V(s * 1.8f, 2.9f, -6f + i * 3f), 0.1f); b.Box("Red", s * 1.1f - 0.6f, 0.9f, -5f + i * 2.6f, s * 1.1f + 0.6f, 1.35f, -4.5f + i * 2.6f); }
            b.Box("Window", -2f, 2.9f, -6.3f, 2f, 3f, 6.4f, true, Mason.Side.None);
            b.Done();
            Box("NorthWalk", V(-60f, -0.4f, 63.6f), V(60f, 0f, 74f), "Sidewalk");
        }

        void Houses()
        {
            string[] shops = { "CAFE BANANE", "LE GROS NEZ", "BOULANGERIE", "FROMAGE & FILS", "LIVRES", "HOTEL DU SINGE", "PARFUMS NEZ", "TABAC", "CHAPEAUX", "PATISSERIE", "FLEURS", "MODE JUNGLE", "ANTIQUITES", "VINS ROUGES" };
            string[] paint = { "Banner", "Blue", "Olive", "Purple", "Black", "RoyalRed", "Green" };
            int n = 0;
            for (int i = 0; i < 4; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = -69.5f + i * 14f;
                    bool open = i == 2;
                    var m = Paris(V(s * 46f, 0.1f, z), s > 0 ? 90f : -90f, 14f, shops[n % 14], paint[n % 7], n, open);
                    if (open) Cafe(m);
                    n++;
                }
            for (int i = 0; i < 6; i++) Paris(V(-37.5f + i * 15f, 0f, -84f), 180f, 15f, shops[n % 14], paint[n % 7], n++);
            for (int i = 0; i < 8; i++) Paris(V(-52.5f + i * 15f, 0f, 74f), 0f, 15f, shops[n % 14], paint[n % 7], n++);
            // Both sides of the square: hedges and a wall
            foreach (int s in new[] { -1, 1 })
            {
                var w = new Mason(Geo, "Garden wall", V(s * 46f, 0, 8f), s > 0 ? 90f : -90f);
                w.Box("Limestone", -34.5f, 0, 0, 34.5f, 1f, 0.6f); w.Box("Limestone", -34.5f, 1f, -0.1f, 34.5f, 1.15f, 0.7f, true, Mason.Side.None);
                for (int i = 0; i <= 11; i++) { float x = -34.5f + i * 6.27f; w.Box("Limestone", x - 0.35f, 0, -0.1f, x + 0.35f, 2.9f, 0.7f); w.Box("Limestone", x - 0.45f, 2.9f, -0.2f, x + 0.45f, 3.05f, 0.8f, true, Mason.Side.None); }
                for (int i = 0; i < 11; i++) Railing(w, "Black", V(-34.15f + i * 6.27f, 1.15f, 0.3f), V(-34.15f + i * 6.27f + 5.57f, 1.15f, 0.3f), 1.6f, 0.45f, 0.05f);
                NoNav(w.Done());
                Box("Garden", V(s < 0 ? -60f : 46.6f, -0.4f, -26f), V(s < 0 ? -46.6f : 60f, 0f, 44.4f), "Grass");
                for (int i = 0; i < 9; i++) Prop("Tree", V(s * (51f + i % 2 * 4f), 0, -20f + i * 7.6f), i * 57f, false).transform.localScale = Vector3.one * 1.5f;
            }
        }

        void Cafe(Mason m)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 t = On(m, V(-4.2f + i % 2 * 8.2f, 0.03f, 3f + i / 2 * 3.4f));
                Prop("Table", t, i * 20f); Prop("Stool", t + V(0.9f, 0, 0.5f), 30f); Prop("Stool", t + V(-0.9f, 0, -0.4f), 210f);
                Vector3 o = On(m, V(-5f + i * 3.3f, 0f, -1.5f));
                if (i != 1 && i != 2) { Prop("Table", o, 0f); Prop("Stool", o + V(0, 0, 0.95f), 10f); Prop("Stool", o + V(0, 0, -0.95f), 170f); }
            }
            var c = new Mason(Geo, "Bar", m.Root.localPosition, m.Root.localEulerAngles.y);
            c.Box("Wood", -5f, 0, 8.2f, 5f, 1.05f, 8.9f); c.Box("PieceDark", -5.1f, 1.05f, 8.1f, 5.1f, 1.13f, 9f, true, Mason.Side.None);
            for (int r = 0; r < 3; r++) { c.Box("Wood", -5f, 1.5f + r * 0.6f, 9.45f, 5f, 1.56f + r * 0.6f, 9.8f, true, Mason.Side.None); for (int k = 0; k < 14; k++) c.Round(k % 3 == 0 ? "Green" : k % 3 == 1 ? "RoyalRed" : "Gold", V(-4.7f + k * 0.72f, 1.56f + r * 0.6f, 9.62f), 0.06f, 0.03f, 0.34f, 6, false); }
            c.Done();
            Lamp(On(m, V(-3f, 3.2f, 5f)), new Color(1f, 0.82f, 0.55f), 9f, 1.4f); Lamp(On(m, V(3f, 3.2f, 5f)), new Color(1f, 0.82f, 0.55f), 9f, 1.4f);
            for (int i = 0; i < 3; i++) Small(Deco("Lamp", On(m, V(-3.5f + i * 3.5f, 3.1f, 5f)), V(0.4f, 0.3f, 0.4f), "Light"));
        }

        /// <summary>Under the tower: pale paving, a carousel of bananas, ticket booths with a queue, souvenirs, and columns full of posters.</summary>
        void Square()
        {
            var m = new Mason(Geo, "Paving", Vector3.zero, 0f) { Grime = 0f };
            const float Y = 0.012f;
            // Two crossing walks, a ring in the middle, a border
            System.Action<string, float, float, float, float, float> flat = (mat, x0, z0, x1, z1, y) => m.Quad(mat, V(x0, y, z0), V(x0, y, z1), V(x1, y, z1), V(x1, y, z0), false);
            flat("Sidewalk", -4f, -26f, 4f, 44.3f, Y); flat("Sidewalk", -45.9f, -3.5f, -4f, 3.5f, Y); flat("Sidewalk", 4f, -3.5f, 45.9f, 3.5f, Y);
            foreach (int k in new[] { -1, 1 }) { flat("Limestone", k * 4f - 0.18f, -26f, k * 4f + 0.18f, 44.3f, Y + 0.004f); flat("Limestone", -45.9f, k * 3.5f - 0.18f, 45.9f, k * 3.5f + 0.18f, Y + 0.004f); }
            const int N = 40;
            for (int k = 0; k < N; k++)
            {
                float a = k * Mathf.PI * 2f / N, b = (k + 1) * Mathf.PI * 2f / N; Vector3 p = V(Mathf.Cos(a), 0, Mathf.Sin(a)), q = V(Mathf.Cos(b), 0, Mathf.Sin(b)), up = V(0, Y + 0.008f, 0);
                m.Tri("Sidewalk", up, q * 7.4f + up, p * 7.4f + up, false);
                foreach (var ring in new[] { new Vector2(7.4f, 8f), new Vector2(4.4f, 4.8f), new Vector2(1.6f, 1.9f) }) m.Quad("Limestone", p * ring.x + up * 1.3f, q * ring.x + up * 1.3f, q * ring.y + up * 1.3f, p * ring.y + up * 1.3f, false);
                if (k % 5 == 0) { Vector3 e = V(Mathf.Cos(a + 0.12f), 0, Mathf.Sin(a + 0.12f)), f = V(Mathf.Cos(a - 0.12f), 0, Mathf.Sin(a - 0.12f)); m.Tri(k % 10 == 0 ? "Copper" : "Zinc", f * 1.9f + up * 1.4f, e * 1.9f + up * 1.4f, p * 4.4f + up * 1.4f, false); }
            }
            m.Done();

            // The carousel
            var at = V(32f, 0, 23f);
            var c = new Mason(Geo, "Carousel", at, 0f) { Grime = 0f };
            c.Round("Wood", Vector3.zero, 4.9f, 4.9f, 0.32f, 24); c.Round("Gold", V(0, 0.1f, 0), 4.94f, 4.94f, 0.1f, 24, false);
            c.Round("White", V(0, 0.32f, 0), 1.1f, 1.1f, 3.5f, 12);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f, b = a + Mathf.PI / 6f; Vector3 p = V(Mathf.Sin(a), 0, Mathf.Cos(a)), q = V(Mathf.Sin(b), 0, Mathf.Cos(b)); string mat = k % 2 == 0 ? "RoyalRed" : "White";
                Vector3 top = V(0, 5.6f, 0), rim = V(0, 4.2f, 0), low = V(0, 3.55f, 0);
                c.Tri(mat, top, p * 5.2f + rim, q * 5.2f + rim); c.Tri("Plank", top - V(0, 0.08f, 0), q * 5.2f + rim, p * 5.2f + rim, false);
                c.Quad(k % 2 == 0 ? "Banana" : "Blue", q * 5.2f + low, q * 5.2f + rim, p * 5.2f + rim, p * 5.2f + low); c.Quad("White", p * 5.17f + low, p * 5.17f + rim, q * 5.17f + rim, q * 5.17f + low, false);
                c.Beam("Gold", p * 5.2f + low, q * 5.2f + low, 0.09f, false); c.Beam("Gold", p * 5.2f + rim, q * 5.2f + rim, 0.09f, false);
                c.Round("NightGlow", p * 5.25f + V(0, 3.8f, 0), 0.09f, 0.09f, 0.16f, 6, false);
                // Mirrors round the middle, and a pole for every other place
                Vector3 mid = (p + q).normalized * 1.12f, side = (q - p).normalized * 0.2f;
                c.Quad("Window", mid + side + V(0, 1f, 0), mid + side + V(0, 2.8f, 0), mid - side + V(0, 2.8f, 0), mid - side + V(0, 1f, 0), false);
                float reach = k % 2 == 0 ? 4f : 2.7f; c.Beam("Gold", p * reach + V(0, 0.32f, 0), p * reach + V(0, 4.3f, 0), 0.07f);
                float high = 1.15f + 0.3f * Mathf.Sin(k * 2.1f);
                var ride = Prop("Banana", at + p * reach + V(0, high, 0), a * Mathf.Rad2Deg + 90f); ride.transform.localScale = Vector3.one * Ride;
                if (k % 2 == 0) c.Box("Red", p.x * reach - 0.22f, high + 0.28f, p.z * reach - 0.22f, p.x * reach + 0.22f, high + 0.36f, p.z * reach + 0.22f, false, Mason.Side.None);
            }
            c.Round("Gold", V(0, 5.6f, 0), 0.26f, 0.05f, 0.7f, 10, false);
            NoNav(c.Done());
            Lamp(at + V(0, 3.2f, -2.6f), new Color(1f, 0.82f, 0.5f), 9f, 1.3f); Lamp(at + V(0, 3.2f, 2.6f), new Color(1f, 0.82f, 0.5f), 9f, 1.3f);
            for (int k = 0; k < 14; k++) { if (k == 7) continue; float a = k * Mathf.PI / 7f, b = a + Mathf.PI / 7f; var f = new Mason(Geo, "Little fence", at, 0f) { Grime = 0f }; Railing(f, "Gunmetal", V(Mathf.Sin(a) * 6.6f, 0, Mathf.Cos(a) * 6.6f), V(Mathf.Sin(b) * 6.6f, 0, Mathf.Cos(b) * 6.6f), 0.7f, 0.5f, 0.035f); f.Done(); }

            // Ticket booths by the southern legs, with ropes for a queue that isn't there
            foreach (int s in new[] { -1, 1 })
            {
                var b = new Mason(Geo, "Ticket booth", V(s * 8f, 0, -21f), 0f);
                b.Box("Green", -1.3f, 0, 0, 1.3f, 1f, 2f); foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { 0.08f, 1.92f }) b.Box("Green", a * 1.22f - 0.08f, 1f, z - 0.08f, a * 1.22f + 0.08f, 2.5f, z + 0.08f);
                b.Box("Window", -1.14f, 1f, 0.05f, 1.14f, 2.5f, 0.09f, true, Mason.Side.None); b.Box("Green", -1.3f, 1f, 1.9f, 1.3f, 2.5f, 2f);
                b.Box("Limestone", -1.4f, 1f, -0.25f, 1.4f, 1.06f, 0.1f, true, Mason.Side.None);
                b.Hexa("Zinc", V(-1.6f, 2.5f, -0.3f), V(1.6f, 2.5f, -0.3f), V(0.3f, 3.3f, 0.8f), V(-0.3f, 3.3f, 0.8f), V(-1.6f, 2.5f, 2.3f), V(1.6f, 2.5f, 2.3f), V(0.3f, 3.3f, 1.2f), V(-0.3f, 3.3f, 1.2f), true, Mason.Side.None);
                SignOn(b, "BILLETS", V(0, 2.28f, 0.03f), 0.3f, Color.white); SignOn(b, "1 BANANE", V(0, 0.55f, -0.02f), 0.26f, Ink("#FFE070"));
                b.Done();
                var q = new Mason(Geo, "Queue", V(s * 8f, 0, -22.2f), 0f) { Grime = 0f };
                for (int row = 0; row < 3; row++) for (int k = 0; k < 4; k++)
                {
                    Vector3 p = V(-1.6f + row * 1.1f, 0, -k * 1.1f); q.Round("Gold", p, 0.16f, 0.14f, 0.05f, 10, false); q.Beam("Gold", p, p + V(0, 0.95f, 0), 0.05f, false);
                    if (k < 3) for (int e = 0; e < 4; e++) { float u = e / 4f, v = (e + 1) / 4f; q.Beam("RoyalRed", p + V(0, 0.88f - 0.8f * u * (1 - u), -u * 1.1f), p + V(0, 0.88f - 0.8f * v * (1 - v), -v * 1.1f), 0.045f, false); }
                }
                q.Done();
            }
            // Blankets full of little towers, the way it should be
            foreach (var p in new[] { V(-22f, 0, 8f), V(14f, 0, 8.5f), V(-10f, 0, 27f) })
            {
                var t = new Mason(Geo, "Souvenirs", p, p.x * 9f) { Grime = 0f };
                t.Box("White", -1.4f, 0f, -0.9f, 1.4f, 0.025f, 0.9f, false);
                for (int i = 0; i < 24; i++)
                {
                    float x = -1.2f + i % 8 * 0.34f, z = -0.65f + i / 8 * 0.62f, h = 0.2f + i * 5 % 7 * 0.06f; string mat = i % 5 == 0 ? "Gold" : i % 5 == 2 ? "NeonPink" : Steel;
                    foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) t.Beam(mat, V(x + a * h * 0.3f, 0.02f, z + b * h * 0.3f), V(x + a * h * 0.07f, h * 0.5f, z + b * h * 0.07f), h * 0.09f, false);
                    t.Beam(mat, V(x, h * 0.42f, z), V(x, h * 1.15f, z), h * 0.12f, false); t.Box(mat, x - h * 0.16f, h * 0.3f, z - h * 0.16f, x + h * 0.16f, h * 0.34f, z + h * 0.16f, false, Mason.Side.None);
                }
                t.Done();
            }
            // Columns with posters
            string[] tint = { "RoyalRed", "Banana", "Blue", "Green", "Purple", "Orange" };
            int n = 0;
            foreach (var p in new[] { V(-30f, 0, 14f), V(-14f, 0, 36f), V(16f, 0, 36f), V(-30f, 0, -10f), V(34f, 0, -9f), V(17.6f, 0, -46f), V(-17.6f, 0, -60f) })
            {
                var t = new Mason(Geo, "Poster column", p, n * 40f) { Grime = 0f };
                t.Round("Green", Vector3.zero, 0.85f, 0.75f, 0.4f, 16); t.Round("Limestone", V(0, 0.4f, 0), 0.66f, 0.66f, 2.3f, 16); t.Round("Green", V(0, 2.7f, 0), 0.92f, 0.8f, 0.28f, 16); t.Round("Green", V(0, 2.98f, 0), 0.8f, 0.12f, 0.75f, 16); t.Round("Gold", V(0, 3.73f, 0), 0.09f, 0.03f, 0.3f, 8, false);
                for (int k = 0; k < 4; k++)
                {
                    t.Turn = Quaternion.Euler(0, k * 90f, 0); string back = tint[(n + k) % 6];
                    // A sheet bent round the column
                    for (int e = -2; e < 2; e++) { float a = e * 0.3f, b = (e + 1) * 0.3f; System.Func<float, float, float, Vector3> w = (g, y, o) => V(Mathf.Sin(g) * o, y, -Mathf.Cos(g) * o); t.Quad(back, w(a, 0.62f, 0.7f), w(a, 2.5f, 0.7f), w(b, 2.5f, 0.7f), w(b, 0.62f, 0.7f), false); t.Quad("White", w(a, 0.75f, 0.705f), w(a, 0.95f, 0.705f), w(b, 0.95f, 0.705f), w(b, 0.75f, 0.705f), false); }
                    Vector3 o2 = V(0, 1.7f, -0.74f);
                    for (int e = 0; e < 12; e++) { float a = e * Mathf.PI / 6f, b = a + Mathf.PI / 6f; t.Tri((n + k) % 2 == 0 ? "White" : "Black", o2, o2 + V(Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.42f, 0), o2 + V(Mathf.Sin(b) * 0.3f, Mathf.Cos(b) * 0.42f, 0), false); }
                    t.Flat("Nose", -0.07f, 1.4f, 0.07f, 1.8f, -0.75f); foreach (int e in new[] { -1, 1 }) t.Flat((n + k) % 2 == 0 ? "Black" : "White", e * 0.13f - 0.04f, 1.82f, e * 0.13f + 0.04f, 1.9f, -0.75f);
                }
                t.Turn = Quaternion.identity; t.Done(); n++;
            }
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -5.5f, 5.5f }) foreach (float x in new[] { 24f, 40f }) if (s < 0 || z < 0) Prop("Bench", V(s * x, 0, z), z > 0 ? 180f : 0f);
                foreach (float z in new[] { 12f, 32f }) StreetLight(V(s * 5.2f, 0, z), 0f, new Color(1f, 0.82f, 0.55f), 12f, 1.1f);
                foreach (float x in new[] { 22f, 40f }) StreetLight(V(s * x, 0, s > 0 ? -4.6f : 4.6f), 0f, new Color(1f, 0.82f, 0.55f), 12f, 1.1f);
                for (int i = 0; i < 3; i++) { Vector3 p = V(s * (24f + i * 7f), 0, 38f); if (s > 0 && i == 1) continue; Round("Planter", p + V(0, 0.3f, 0), 0.95f, 0.6f, "Planter", true, true); Prop("Tree", p + V(0, 0.55f, 0), i * 80f + s * 30f); }
            }
        }
        const float Ride = 9f;

        void Park()
        {
            for (int i = 0; i < 7; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = -72f + i * 7f;
                    Prop("Tree", V(s * 26f, 0.05f, z), i * 77f + s * 20f).transform.localScale = Vector3.one * (1.5f + i % 3 * 0.15f);
                    if (i % 2 == 0) Prop("Bench", V(s * 21f, 0, z + 3f), s > 0 ? -90f : 90f);
                    if (i % 3 == 1) StreetLight(V(s * 13.6f, 0, z), 0f, new Color(1f, 0.82f, 0.55f), 12f, 1f);
                    if (i % 2 == 1) ParkedCar(V(s * 37.4f, 0, z), 0f, i % 4 == 1 ? new Color(0.2f, 0.3f, 0.55f) : new Color(0.75f, 0.72f, 0.65f));
                }
            Prop("Fountain", V(0, 0.05f, -53f), 0f);
            Spring.Create(transform, V(0, 1.55f, -53f));
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; Prop("Bush", V(Mathf.Cos(a) * 5.4f, 0.05f, -53f + Mathf.Sin(a) * 5.4f), i * 50f).transform.localScale = Vector3.one * 0.8f; }
            foreach (int s in new[] { -1, 1 })
            {
                // A crepe stand and a merry little newspaper kiosk
                var k = new Mason(Geo, "Kiosk", V(s * 29f, 0, -21f), 0f);
                k.Box(s < 0 ? "Green" : "Banner", -1.5f, 0, 0, 1.5f, 1.05f, 2.4f); k.Box("White", -1.6f, 1.05f, -0.15f, 1.6f, 1.13f, 2.5f, true, Mason.Side.None);
                foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { 0.06f, 2.34f }) k.Beam("White", V(a * 1.42f, 1.1f, z), V(a * 1.42f, 2.6f, z), 0.1f);
                Awning(k, -1.8f, 1.8f, 2.9f, 0.9f, s < 0 ? "Green" : "Banner", "White");
                k.Hexa(s < 0 ? "Green" : "Banner", V(-1.8f, 2.85f, -0.1f), V(1.8f, 2.85f, -0.1f), V(1.8f, 2.93f, -0.1f), V(-1.8f, 2.93f, -0.1f), V(-1.8f, 2.55f, 2.7f), V(1.8f, 2.55f, 2.7f), V(1.8f, 2.63f, 2.7f), V(-1.8f, 2.63f, 2.7f));
                SignOn(k, s < 0 ? "CREPES" : "JOURNAUX", V(0, 0.6f, -0.02f), 0.42f, Color.white);
                k.Done();
            }
            for (int i = 0; i < 10; i++) Prop("Bush", V(-36f + i * 8f, 0, 42.6f), i * 33f);
            foreach (float x in new[] { -20f, 20f }) { Prop("Crate", V(x, 0, -28f), 12f); Prop("Barrel", V(x + 1.4f, 0, -28.4f), 0f); }
            Zebra(V(39.5f, 0.005f, -45f), 2.6f, 6.6f, true); Zebra(V(-39.5f, 0.005f, -45f), 2.6f, 6.6f, true);
        }
    }
}
