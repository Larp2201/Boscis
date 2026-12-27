using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// A go-kart track: a long straight past the grandstand and the pits, a hairpin, a bridge over itself, a chicane and a last fast corner.
    /// Made for the Race mode, and in the Sandbox the garages are full of karts.
    /// </summary>
    public class RacewayMap : GameMap
    {
        public static Track Road { get; private set; }
        public const float Half = 4.6f;
        const float StartX = -6f, StraightZ = -44f;
        /// <summary>Where the karts line up: the first one is right behind the line.</summary>
        public static Pose Grid(int i) => new Pose(new Vector3(StartX - 2.5f - i * 2.6f, 0.12f, StraightZ + (i % 2 == 0 ? 1.7f : -1.7f)), Quaternion.Euler(0, 90f, 0));

        /// <summary>Where the road goes. Every track starts on the same straight past the pits.</summary>
        protected virtual Vector3[] Way => Line;
        protected virtual string Name1 => "BOSCIS RACEWAY";
        protected virtual string RoadStuff => "Tarmac";
        protected virtual string GroundStuff => "Grass";
        protected virtual string Edge(int i) => i % 2 == 0 ? "Red" : "White";
        static readonly Vector3[] Line =
        {
            new Vector3(-34, 0, -44), new Vector3(8, 0, -44), new Vector3(46, 0, -44), new Vector3(70, 0, -33), new Vector3(66, 0.2f, -14), new Vector3(44, 1.6f, -5),
            new Vector3(22, 3.7f, 3), new Vector3(2, 4.4f, 9), new Vector3(-18, 3.6f, 15), new Vector3(-40, 1.2f, 20), new Vector3(-62, 0, 30), new Vector3(-60, 0, 50),
            new Vector3(-36, 0, 56), new Vector3(-18, 0, 46), new Vector3(0, 0, 54), new Vector3(20, 0, 54), new Vector3(24, 0, 38), new Vector3(8, 0, 24),
            new Vector3(0, 0, 6), new Vector3(-8, 0, -14), new Vector3(-30, 0, -20), new Vector3(-52, 0, -14), new Vector3(-70, 0, -24), new Vector3(-62, 0, -42),
        };

        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected override void BuildGeometry()
        {
            Look();
            Road = new Track(Way, true, 2f);

            Land((x, z) => High(x, z), -170, 170, -170, 170, 5f, GroundStuff, (x, z) => 0.86f + 0.14f * Mathf.PerlinNoise(x * 0.06f + 9f, z * 0.06f + 4f));
            Fence(-112, 112, -96, 96, -2, 70);
            Tarmac();
            Kerbs();
            Barriers();
            Paddock();
            Stand(V(16f, 0, -56.5f), 180f, 44f);
            Stand(V(44f, 0, 50f), -45f, 18f);
            Start();
            Around();

            Spawn = new Pose(V(-2f, 0.1f, -31.5f), Quaternion.Euler(0, 180f, 0));
            for (int i = 0; i < 10; i++) RunnerSpawns.Add(V(-22f + i * 4.4f, 0.1f, -33f));
            MonsterSpawns.Add(V(60, 0, 30));
            HillSpots.Add(V(0, 0, -32));
            ItemSpots.Add(V(20, 0, -32));
            Centre = V(0, 0, 0);
            PlaneRoom = 50f;
        }

        protected virtual void Look()
        {
            Id = "raceway";
            Sky = new Color(0.36f, 0.62f, 0.95f);
            Horizon = new Color(0.86f, 0.9f, 0.92f);
            SunAngles = new Vector3(38f, -58f, 0f);
            SunColor = new Color(1f, 0.93f, 0.8f);
            Fog = true; FogColor = new Color(0.8f, 0.87f, 0.92f); FogStart = 90f; FogEnd = 300f;
        }

        protected virtual float High(float x, float z) => Hills(x, z);
        protected static float Hills(float x, float z)
        {
            float far = Mathf.Max(Mathf.Abs(x) - 92f, Mathf.Abs(z) - 78f);
            float h = -0.12f;
            if (far > 0f) h += far * far * 0.006f + Mathf.PerlinNoise(x * 0.03f + 5f, z * 0.03f) * Mathf.Min(14f, far * 0.5f);
            return h;
        }

        // ---------------------------------------------------------------- the road

        /// <summary>Road, sand on the outside of the corners, and concrete under the bridge.</summary>
        void Tarmac()
        {
            int n = Road.P.Length;
            const int Piece1 = 20;
            for (int from = 0; from < n; from += Piece1)
            {
                int many = Mathf.Min(Piece1, n - from);
                var v = new List<Vector3>(); var t = new List<int>();
                var bv = new List<Vector3>(); var bt = new List<int>();
                for (int k = 0; k <= many; k++)
                {
                    int i = Road.Wrap(from + k);
                    Vector3 p = Road.P[i] + Vector3.up * 0.02f, r = Road.Right(i);
                    foreach (float s in new[] { -1f, -0.33f, 0.33f, 1f }) v.Add(p + r * Half * s);
                    float drop = p.y > 0.5f ? 0.55f : 0.3f;
                    bv.Add(p - r * (Half + 0.35f)); bv.Add(p - r * (Half + 0.35f) - Vector3.up * drop); bv.Add(p + r * (Half + 0.35f) - Vector3.up * drop); bv.Add(p + r * (Half + 0.35f));
                    bv[bv.Count - 4] -= Vector3.up * 0.015f; bv[bv.Count - 1] -= Vector3.up * 0.015f;
                    if (k == many) break;
                    int a = k * 4;
                    for (int j = 0; j < 3; j++) t.AddRange(new[] { a + j, a + j + 4, a + j + 5, a + j, a + j + 5, a + j + 1 });
                    // sides, underneath, and a strip of concrete along the edge
                    bt.AddRange(new[] { a, a + 1, a + 5, a, a + 5, a + 4 });
                    bt.AddRange(new[] { a + 1, a + 2, a + 6, a + 1, a + 6, a + 5 });
                    bt.AddRange(new[] { a + 2, a + 3, a + 7, a + 2, a + 7, a + 6 });
                    bt.AddRange(new[] { a, a + 4, a + 7, a, a + 7, a + 3 });
                }
                Piece("Road", v, t, RoadStuff, true, true);
                Piece("RoadSide", bv, bt, "Concrete", true, false);
            }
            // White lines along the edges, and dashes down the straight.
            var line = new Mason(Geo, "Lines", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Road.P[i] + Vector3.up * 0.032f, b = Road.P[Road.Wrap(i + 1)] + Vector3.up * 0.032f, ra = Road.Right(i), rb = Road.Right(i + 1);
                foreach (int s in new[] { -1, 1 })
                {
                    float o = s * (Half - 0.32f), w = 0.07f;
                    line.Quad("LineWhite", a + ra * (o - w), b + rb * (o - w), b + rb * (o + w), a + ra * (o + w), false);
                }
            }
            line.Done();
            // Pillars where it's a bridge
            for (int i = 0; i < n; i += 5)
            {
                Vector3 p = Road.P[i];
                if (p.y < 1.4f) continue;
                Vector3 r = Road.Right(i);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 at = p + r * s * (Half - 0.5f);
                    if (Under(at, p.y)) continue;
                    Round("Pillar", new Vector3(at.x, (p.y - 0.5f) * 0.5f, at.z), 0.35f, p.y - 0.5f, "Concrete");
                }
            }
        }

        /// <summary>Is the lower road there?</summary>
        static bool Under(Vector3 at, float y)
        {
            for (int i = 0; i < Road.P.Length; i++) { Vector3 o = Road.P[i] - at; if (Road.P[i].y < y - 2f && o.x * o.x + o.z * o.z < (Half + 1.4f) * (Half + 1.4f)) return true; }
            return false;
        }

        /// <summary>Red and white on the inside and the outside of every real corner.</summary>
        void Kerbs()
        {
            var m = new Mason(Geo, "Kerbs", Vector3.zero, 0f) { Grime = 0f };
            int n = Road.P.Length;
            for (int i = 0; i < n; i++)
            {
                float bend = 0f;
                for (int k = -3; k <= 3; k++) if (Mathf.Abs(Road.Bend(i + k)) > Mathf.Abs(bend)) bend = Road.Bend(i + k);
                if (Mathf.Abs(bend) < 1.5f) continue;
                Vector3 a = Road.P[i], b = Road.P[Road.Wrap(i + 1)], ra = Road.Right(i), rb = Road.Right(i + 1);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a0 = a + ra * s * (Half - 0.1f) + Vector3.up * 0.03f, a1 = a + ra * s * (Half + 0.75f) + Vector3.up * 0.1f, b0 = b + rb * s * (Half - 0.1f) + Vector3.up * 0.03f, b1 = b + rb * s * (Half + 0.75f) + Vector3.up * 0.1f;
                    string mat = Edge(i);
                    if (s > 0) m.Quad(mat, a0, b0, b1, a1); else m.Quad(mat, a1, b1, b0, a0);
                    Vector3 d = Vector3.down * 0.25f;
                    if (s > 0) m.Quad(mat, a1, b1, b1 + d, a1 + d); else m.Quad(mat, b1, a1, a1 + d, b1 + d);
                }
            }
            m.Done();
        }

        /// <summary>Steel rails and, where you'd fly off, walls of tyres. On the bridge they're right at the edge.</summary>
        void Barriers()
        {
            int n = Road.P.Length;
            foreach (int s in new[] { -1, 1 })
            {
                var m = new Mason(Geo, "Barrier rails", Vector3.zero, 0f) { Grime = 0f };
                for (int i = 0; i < n; i += 2)
                {
                    float y = Road.P[i].y, wide = y > 0.8f ? Half + 0.25f : 7.2f;
                    int j = Road.Wrap(i + 2);
                    float yb = Road.P[j].y, wideB = yb > 0.8f ? Half + 0.25f : 7.2f;
                    Vector3 a = Road.P[i] + Road.Right(i) * s * wide, b = Road.P[j] + Road.Right(j) * s * wideB;
                    if (Crowded(a, i, y) || Crowded(b, j, yb)) continue;
                    // The pits: a gap to drive in and out.
                    if (s < 0 && y < 0.5f && a.z > -40f && a.z < -34f && a.x > -30f && a.x < 34f && (a.x < -20f || a.x > 24f)) continue;
                    Vector3 up = Vector3.up;
                    foreach (float h in new[] { 0.34f, 0.72f }) m.Beam("Zinc", a + up * h, b + up * h, 0.07f, true, 0.26f);
                    m.Beam("Zinc", a, a + up * 0.86f, 0.12f);
                    if (y > 0.8f) m.Beam(i % 4 == 0 ? "Red" : "White", a + up * 1.05f, b + up * 1.05f, 0.1f);
                    float bend = Road.Bend(i) * s;
                    if (y < 0.5f && bend < -1.6f)
                        for (int k = 0; k < 3; k++)
                        {
                            Vector3 p = Vector3.Lerp(a, b, k / 3f) - Road.Right(i) * s * 0.45f;
                            m.Round((i / 2 + k) % 4 < 2 ? "Rubber" : (i / 2) % 2 == 0 ? "Red" : "White", p, 0.34f, 0.34f, 0.78f, 8);
                        }
                }
                NoNav(m.Done());
            }
        }

        /// <summary>Too near another part of the road at the same height for something to stand there?</summary>
        protected static bool Crowded(Vector3 at, int i, float y)
        {
            int n = Road.P.Length;
            for (int k = 0; k < n; k++)
            {
                int apart = Mathf.Min(Mathf.Abs(k - i), n - Mathf.Abs(k - i));
                if (apart < 9 || Mathf.Abs(Road.P[k].y - y) > 2.2f) continue;
                Vector3 o = Road.P[k] - at;
                if (o.x * o.x + o.z * o.z < (Half + 1f) * (Half + 1f)) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- what stands along it

        void Paddock()
        {
            Box("Apron", V(-34f, -0.3f, -38.6f), V(36f, 0.04f, -22f), "Concrete");
            var m = new Mason(Geo, "Pits", V(1f, 0.04f, -26f), 0f);
            const float W = 24f, D = 7f;
            // Six garages under one roof with a terrace, open towards the track
            m.Box("White", -W, 0, D - 0.25f, W, 3.4f, D);
            for (int i = 0; i <= 6; i++) { float x = -W + i * 8f; m.Box("White", x - 0.15f, 0, 0, x + 0.15f, 3.4f, D); }
            m.Box("Concrete", -W - 0.6f, 3.4f, -1.6f, W + 0.6f, 3.75f, D + 0.4f, true, Mason.Side.None);
            for (int i = 0; i < 6; i++)
            {
                float x = -W + i * 8f;
                string c = new[] { "Red", "Yellow", "Blue", "Green", "Orange", "Purple" }[i];
                m.Box(c, x + 0.15f, 2.75f, 0.0f, x + 7.85f, 3.4f, 0.2f, true, Mason.Side.None);
                m.Box("Gunmetal", x + 0.5f, 0, D - 1.0f, x + 3.4f, 0.95f, D - 0.3f);
                m.Box(c, x + 4.4f, 0, D - 0.85f, x + 5.6f, 1.2f, D - 0.3f);
                m.Flat("LineWhite", x + 0.6f, 1.6f, x + 3.2f, 2.3f, D - 0.27f);
                m.Quad("LineYellow", V(x + 0.6f, 0.012f, -6f), V(x + 0.6f, 0.012f, -0.5f), V(x + 0.7f, 0.012f, -0.5f), V(x + 0.7f, 0.012f, -6f), false);
                Lamp(m.Root.TransformPoint(V(x + 4f, 3.1f, 3f)), new Color(1f, 0.95f, 0.85f), 9f, 1.2f);
                Small(Deco("GarageLight", V(1f + x + 4f, 3.4f, -23f), V(2.4f, 0.06f, 0.3f), "Light"));
                Sign((i + 1).ToString(), V(1f + x + 4f, 3.12f, -26.03f), 180f, 0.5f, Color.white);
                Leave(SpawnItem.GoKart, V(1f + x + 4f, 0.08f, -28.2f), 180f);
                if (i % 2 == 0) for (int k = 0; k < 4; k++) m.Round("Rubber", V(x + 7.1f, k * 0.17f, D - 1f), 0.24f, 0.24f, 0.16f, 10);
            }
            for (int s = -1; s <= 1; s += 2) m.Beam("Metal", V(s * W, 4.75f, -1.5f), V(s * W, 4.75f, D), 0.06f);
            m.Beam("Metal", V(-W, 4.75f, -1.5f), V(W, 4.75f, -1.5f), 0.06f);
            for (int i = 0; i <= 12; i++) m.Beam("Metal", V(-W + i * 4f, 3.75f, -1.5f), V(-W + i * 4f, 4.75f, -1.5f), 0.05f);
            m.Stairs("Concrete", W + 0.7f, W + 2.5f, V(0, 0, -1.6f), 8f, 3.75f, 15);
            m.Done();
            Leave(SpawnItem.Ebike, V(30f, 0.08f, -27f), 200f);
            Leave(SpawnItem.Skateboard, V(-27f, 0.08f, -28f), 90f);
            Sign(Name1, V(1f, 5.6f, -27.4f), 180f, 1.5f, new Color(1f, 0.85f, 0.2f));
            Box("Board", V(-9.5f, 4.75f, -27.3f), V(11.5f, 6.5f, -27.1f), "Curtain", false);
            // A traffic island of tyres to practise round
            foreach (float x in new[] { -30f, 33f }) for (int k = 0; k < 3; k++) Prop("Cone", V(x, 0.04f, -36.6f + k * 5f), 0f);
        }

        /// <summary>Rows of seats under a roof; the front looks at -Z before it's turned.</summary>
        void Stand(Vector3 pos, float yaw, float wide)
        {
            var m = new Mason(Geo, "Grandstand", pos, yaw);
            float w = wide * 0.5f;
            const int Rows = 7;
            string[] seat = { "Red", "White", "Blue" };
            for (int r = 0; r < Rows; r++)
            {
                m.Box("Concrete", -w, 0, r * 0.95f, w, 0.55f + r * 0.5f, (r + 1) * 0.95f);
                for (int k = 0; k < 6; k++) m.Box(seat[(k / 2 + r) % 3], -w + 0.3f + k * wide / 6f, 0.55f + r * 0.5f, r * 0.95f + 0.42f, -w + (k + 1) * wide / 6f - 0.3f, 0.88f + r * 0.5f, r * 0.95f + 0.8f);
            }
            float back = Rows * 0.95f, top = 0.55f + Rows * 0.5f;
            m.Box("Zinc", -w, 0, back, w, top + 2.6f, back + 0.2f);
            for (int i = 0; i <= 4; i++) { float x = -w + i * wide / 4f; m.Beam("White", V(x, 0, back), V(x, top + 3.6f, back - 0.2f), 0.22f); m.Beam("White", V(x, top + 3.6f, back - 0.2f), V(x, top + 3.1f, -0.6f), 0.18f); }
            m.Hexa("Red", V(-w - 0.5f, top + 3.1f, -1f), V(w + 0.5f, top + 3.1f, -1f), V(w + 0.5f, top + 3.24f, -1f), V(-w - 0.5f, top + 3.24f, -1f), V(-w - 0.5f, top + 3.7f, back + 0.4f), V(w + 0.5f, top + 3.7f, back + 0.4f), V(w + 0.5f, top + 3.84f, back + 0.4f), V(-w - 0.5f, top + 3.84f, back + 0.4f));
            // Flags along the roof
            string[] flag = { "Yellow", "Red", "Blue", "Green" };
            for (int i = 0; i * 6f <= wide; i++)
            {
                float x = -w + i * 6f;
                m.Beam("White", V(x, top + 3.8f, back), V(x, top + 6.6f, back), 0.07f, false);
                m.Quad(flag[i % 4], V(x, top + 5.6f, back), V(x, top + 6.5f, back), V(x + 1.5f, top + 6.35f, back - 0.25f), V(x + 1.5f, top + 5.5f, back - 0.25f), false);
                m.Quad(flag[i % 4], V(x + 1.5f, top + 5.5f, back - 0.25f), V(x + 1.5f, top + 6.35f, back - 0.25f), V(x, top + 6.5f, back), V(x, top + 5.6f, back), false);
            }
            m.Done();
            for (int half = 0; half < 2; half++)
            {
                var c = new GameObject("Crowd").AddComponent<Crowd>();
                c.transform.SetParent(Dynamic, false);
                c.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                c.Team = -1;
                c.Fill(w - 0.6f, Rows, 0.95f, 0.5f, 0.58f, half, 20 + half + (int)wide);
            }
        }

        /// <summary>The people who came to watch: a camp on the grass, flags along the straight, and an arch made of tyres over the road.</summary>
        void Fans()
        {
            string[] paint = { "Red", "Yellow", "Blue", "Green", "Orange", "Purple" };
            // Feather flags between the rail and the grandstand
            var f = new Mason(Geo, "Flags", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 0; i < 10; i++)
            {
                float x = -9f + i * 5.6f; const float z = -53.2f;
                f.Beam("Metal", V(x, 0, z), V(x, 4.2f, z), 0.06f);
                Vector3 a = V(x, 1.1f, z), b = V(x, 4.2f, z), c = V(x + 0.55f, 4.0f, z), d = V(x + 0.8f, 3.2f, z), e = V(x + 0.7f, 1.3f, z);
                string p = paint[i % 6];
                Vector3 o = V(0, 0, 0.03f);
                f.Quad(p, a, b, c, d, false); f.Tri(p, a, d, e, false); f.Quad(p, d + o, c + o, b + o, a + o, false); f.Tri(p, e + o, d + o, a + o, false);
            }
            // The camp: striped tents, tables, a van that sells bananas
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = V(17f + i * 7.4f, -0.12f, -14.6f + (i % 2) * 1.8f);
                if (Near(p, 8.4f)) continue;
                Tent(p, i * 24f, paint[(i * 2 + 1) % 6]);
            }
            foreach (var p in new[] { V(16f, -0.1f, -19f), V(24f, -0.1f, -19.6f), V(32f, -0.1f, -19f) }) Prop("LunchTable", p, p.x * 9f);
            Prop("SnubVan", V(43f, -0.1f, -17.5f), 78f);
            // Stacks of spare tyres and bales of hay by the corners
            int n = Road.P.Length, bales = 0;
            for (int i = 4; i < n && bales < 26; i += 3)
            {
                if (Road.P[i].y > 0.4f || Mathf.Abs(Road.Bend(i)) < 1.6f) continue;
                Vector3 p = Road.P[i] + Road.Right(i) * (Road.Bend(i) > 0 ? -8.6f : 8.6f);
                if (Near(p, 7.9f) || Mathf.Abs(p.x) < 38f && p.z > -40f && p.z < -20f) continue;
                f.At = p; f.Turn = Quaternion.LookRotation(Road.Way(i));
                f.Tone = 0.88f + bales % 3 * 0.06f;
                f.Box("Sand", -0.45f, -0.2f, -0.85f, 0.45f, 0.62f, 0.85f);
                if (bales % 3 == 0) f.Box("Sand", -0.4f, 0.62f, -0.5f, 0.42f, 1.36f, 0.95f);
                foreach (float z in new[] { -0.4f, 0.4f }) f.Box("Rope", -0.47f, -0.2f, z - 0.03f, 0.47f, 0.64f, z + 0.03f, false);
                f.Tone = 1f;
                bales++;
            }
            f.At = Vector3.zero; f.Turn = Quaternion.identity;
            // The arch: drive through a row of giant tyres
            int at = Road.Wrap(Mathf.RoundToInt(0.53f * n));
            f.At = Road.P[at]; f.Turn = Quaternion.LookRotation(Road.Way(at));
            const int Parts = 22; const float R0 = 6.9f, R1 = 8.3f;
            for (int k = 0; k < Parts; k++)
            {
                float a0 = Mathf.PI * k / Parts, a1 = Mathf.PI * (k + 1) / Parts;
                Vector3 u = V(Mathf.Cos(a0), Mathf.Sin(a0), 0), w = V(Mathf.Cos(a1), Mathf.Sin(a1), 0), z = V(0, 0, 0.9f), dz = V(0, 0, 0.12f);
                f.Quad("Rubber", u * R1 - z, u * R1 + z, w * R1 + z, w * R1 - z); // tread
                f.Quad("Rubber", w * R0 - z, w * R0 + z, u * R0 + z, u * R0 - z);
                f.Quad("Rubber", u * R0 - z, u * R1 - z, w * R1 - z, w * R0 - z);
                f.Quad("Rubber", w * R0 + z, w * R1 + z, u * R1 + z, u * R0 + z);
                string ring = k % 2 == 0 ? "Yellow" : "White";
                f.Quad(ring, u * 7.25f - z - dz * 0.2f, u * 7.6f - z - dz * 0.2f, w * 7.6f - z - dz * 0.2f, w * 7.25f - z - dz * 0.2f, false);
                f.Quad(ring, w * 7.25f + z + dz * 0.2f, w * 7.6f + z + dz * 0.2f, u * 7.6f + z + dz * 0.2f, u * 7.25f + z + dz * 0.2f, false);
                if (k % 2 == 0) f.Hexa("Gunmetal", u * R1 - z, w * R1 - z, w * (R1 + 0.16f) - z, u * (R1 + 0.16f) - z, u * R1 + z, w * R1 + z, w * (R1 + 0.16f) + z, u * (R1 + 0.16f) + z);
            }
            f.At = Vector3.zero; f.Turn = Quaternion.identity;
            f.Done(false);
        }

        void Tent(Vector3 at, float yaw, string paint)
        {
            var m = new Mason(Geo, "Tent", at, yaw) { Grime = 0f };
            const float W = 2.3f, H = 2.3f;
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("White", V(a * W, 0, b * W), V(a * W, H, b * W), 0.08f);
            for (int side = 0; side < 4; side++)
            {
                m.Turn = Quaternion.Euler(0, side * 90f, 0);
                for (int k = 0; k < 6; k++)
                {
                    float x0 = -W - 0.15f + k * (W * 2 + 0.3f) / 6f, x1 = x0 + (W * 2 + 0.3f) / 6f, z = -W - 0.15f;
                    string p = k % 2 == 0 ? paint : "White";
                    m.Tri(p, V(x0, H, z), V(0, H + 1.5f, 0), V(x1, H, z)); m.Tri(p, V(x1, H - 0.02f, z), V(0, H + 1.48f, 0), V(x0, H - 0.02f, z));
                    m.Tri(p, V(x0, H, z), V(x1, H, z), V((x0 + x1) / 2, H - 0.38f, z), false); m.Tri(p, V(x1, H, z + 0.03f), V(x0, H, z + 0.03f), V((x0 + x1) / 2, H - 0.38f, z + 0.03f), false);
                }
            }
            m.Turn = Quaternion.identity;
            m.Beam("White", V(0, H + 1.4f, 0), V(0, H + 2.4f, 0), 0.05f, false);
            m.Box("Plank", -1.6f, 0, 0.9f, 1.6f, 0.95f, 1.5f); m.Box(paint, -1.7f, 0.95f, 0.85f, 1.7f, 1.02f, 1.55f);
            m.Done(false);
            Prop("Crate", at + Quaternion.Euler(0, yaw, 0) * V(-1.4f, 0, -1.2f), yaw + 20f);
        }

        void Start()
        {
            // Chequered line, grid boxes, and a gantry over the road with the lights
            var m = new Mason(Geo, "Gantry", V(StartX, 0.03f, StraightZ), 0f) { Grime = 0f };
            for (int i = 0; i < 12; i++) for (int k = 0; k < 3; k++) m.Quad((i + k) % 2 == 0 ? "White" : "Black", V(k * 0.4f - 0.6f, 0.012f, -Half + i * 0.766f), V(k * 0.4f - 0.6f, 0.012f, -Half + (i + 1) * 0.766f), V(k * 0.4f - 0.2f, 0.012f, -Half + (i + 1) * 0.766f), V(k * 0.4f - 0.2f, 0.012f, -Half + i * 0.766f), false);
            foreach (int s in new[] { -1, 1 })
                foreach (float x in new[] { -0.4f, 0.4f }) m.Beam("Metal", V(x, 0, s * 6.2f), V(x, 5.6f, s * 6.2f), 0.14f);
            foreach (float y in new[] { 4.7f, 5.6f }) foreach (float x in new[] { -0.4f, 0.4f }) m.Beam("Metal", V(x, y, -6.2f), V(x, y, 6.2f), 0.1f);
            for (int i = -6; i < 6; i++) { m.Beam("Metal", V(-0.4f, 4.7f, i * 1.03f), V(-0.4f, 5.6f, (i + 1) * 1.03f), 0.05f, false); m.Beam("Metal", V(0.4f, 5.6f, i * 1.03f), V(0.4f, 4.7f, (i + 1) * 1.03f), 0.05f, false); }
            m.Box("Curtain", -0.55f, 4.75f, -3.6f, -0.42f, 5.55f, 3.6f, true, Mason.Side.None);
            for (int i = 0; i < 8; i++) m.Box(i % 2 == 0 ? "White" : "Black", -0.57f, 5.62f, -6.2f + i * 1.55f, -0.4f, 5.9f, -4.65f + i * 1.55f, false, Mason.Side.None);
            m.Done(false);
            Sign("START", V(StartX - 0.57f, 5.18f, StraightZ), -90f, 0.7f, Color.white);
            var g = new Mason(Geo, "Grid", Vector3.up * 0.045f, 0f) { Grime = 0f };
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = Grid(i).position;
                g.Quad("LineWhite", V(p.x + 1.05f, 0, p.z - 0.8f), V(p.x + 1.05f, 0, p.z + 0.8f), V(p.x + 1.17f, 0, p.z + 0.8f), V(p.x + 1.17f, 0, p.z - 0.8f), false);
                foreach (int s in new[] { -1, 1 }) g.Quad("LineWhite", V(p.x + 0.4f, 0, p.z + s * 0.8f - 0.05f), V(p.x + 0.4f, 0, p.z + s * 0.8f + 0.05f), V(p.x + 1.1f, 0, p.z + s * 0.8f + 0.05f), V(p.x + 1.1f, 0, p.z + s * 0.8f - 0.05f), false);
            }
            g.Done();
            // Glowing arrows on the road: drive over them.
            foreach (float at in new[] { 0.115f, 0.385f, 0.62f, 0.865f })
            {
                int i = Road.Wrap(Mathf.RoundToInt(at * Road.P.Length));
                Vector3 p = Road.P[i], w = Road.Way(i);
                var pad = new GameObject("Boost").AddComponent<BoostPad>();
                pad.transform.SetParent(transform, false);
                pad.transform.localPosition = p + Road.Right(i) * (at < 0.5f ? 1.8f : -1.8f);
                pad.transform.localRotation = Quaternion.LookRotation(w);
                var a = new Mason(Geo, "Arrows", pad.transform.localPosition + Vector3.up * 0.04f, 0f) { Grime = 0f, Turn = pad.transform.localRotation };
                a.Quad("Curtain", V(-1.5f, 0, -2.3f), V(-1.5f, 0, 2.3f), V(1.5f, 0, 2.3f), V(1.5f, 0, -2.3f), false);
                for (int k = 0; k < 3; k++) foreach (int s in new[] { -1, 1 })
                {
                    float z = -1.9f + k * 1.35f;
                    if (s > 0) a.Quad("NeonGreen", V(0, 0.01f, z + 0.9f), V(0, 0.01f, z + 1.35f), V(1.2f, 0.01f, z + 0.45f), V(1.2f, 0.01f, z), false);
                    else a.Quad("NeonGreen", V(-1.2f, 0.01f, z), V(-1.2f, 0.01f, z + 0.45f), V(0, 0.01f, z + 1.35f), V(0, 0.01f, z + 0.9f), false);
                }
                a.Done();
            }
        }

        /// <summary>What stands along it.</summary>
        protected virtual void Around()
        {
            Fans();
            // Boards with adverts for things that don't exist
            string[] ads = { "NOSE OIL", "BANANA FUEL", "GRIP TAPE CO", "BIG SNIFF TYRES", "MONKEY MOTORS", "PEEL OUT", "HOOT & SONS" };
            string[] back = { "Red", "Blue", "Yellow", "Green", "Purple", "Orange", "Curtain" };
            int n = Road.P.Length, put = 0;
            for (int i = 14; i < n && put < 16; i += 13)
            {
                int s = put % 2 == 0 ? 1 : -1;
                Vector3 p = Road.P[i] + Road.Right(i) * s * 9f;
                if (Road.P[i].y > 0.6f || Crowded(p, i, 0f) || Mathf.Abs(p.x) < 38f && p.z > -40f && p.z < -20f || p.z < -50f && p.x > -10f && p.x < 42f) continue;
                float yaw = Quaternion.LookRotation(Road.Right(i) * s).eulerAngles.y;
                BoxAt("Advert", p + Vector3.up * 0.75f, V(6.2f, 1.2f, 0.12f), yaw, back[put % 7], false);
                Sign(ads[put % 7], p + Vector3.up * 0.75f - Road.Right(i) * s * 0.08f, yaw + 180f, 0.62f, put % 7 == 2 ? Color.black : Color.white);
                put++;
            }
            var rng = new System.Random(12);
            for (int i = 0; i < 90; i++)
            {
                float a = i * 2.39996f, r = 40f + (float)rng.NextDouble() * 75f;
                Vector3 p = V(Mathf.Cos(a) * r * 1.15f, 0, Mathf.Sin(a) * r);
                if (Crowded(p, 9999, 0f) || Near(p, 11f) || Mathf.Abs(p.x) < 44f && p.z > -66f && p.z < -18f) continue;
                p.y = Hills(p.x, p.z) - 0.05f;
                Prop(i % 5 == 4 ? "Bush" : "Tree", p, i * 41f, Mathf.Abs(p.x) < 100f).transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.8f);
            }
            // Lights for a race in the evening
            for (int i = 0; i < n; i += n / 9)
            {
                Vector3 p = Road.P[i] - Road.Right(i) * 10f;
                if (Near(p, 7f)) continue;
                Make.Shape(PrimitiveType.Cylinder, Geo, "Mast", p + Vector3.up * 5f, V(0.24f, 5f, 0.24f), "Metal", true);
                BoxAt("Floodlight", p + Vector3.up * 10f, V(2f, 0.9f, 0.3f), Quaternion.LookRotation(Road.Right(i)).eulerAngles.y, "White", false);
            }
            // Infield: a pond and a small hill with a wooden lookout
            Round("Pond", V(-34f, -0.1f, 0.5f), 7f, 0.05f, "Water", false);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; Prop("Boulder", V(-34f + Mathf.Cos(a) * 7.2f, -0.15f, 0.5f + Mathf.Sin(a) * 7.2f), i * 71f).transform.localScale = Vector3.one * (0.3f + i % 3 * 0.1f); }
        }

        protected static bool Near(Vector3 p, float d)
        {
            foreach (var q in Road.P) { Vector3 o = q - p; if (o.x * o.x + o.z * o.z < d * d) return true; }
            return false;
        }
    }
}
