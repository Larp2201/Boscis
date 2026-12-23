using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The School (story level 1): two floors and a cellar. Entrance hall with the big stairs, a long hallway crossed by another one,
    /// classrooms, a science lab, a library and a canteen you can look down into from upstairs, toilets, showers, a gym with a
    /// stage and a balcony, the principal, the nurse, the music room... and the boiler room under the library.
    /// South (-Z) is the front door. Numbers: F is a floor's height; the hallways are x -3.5..3.5 and z -3..4.
    /// </summary>
    public class SchoolMap : GameMap
    {
        const float F = 4.4f, Top = 8.8f, GymH = 11f, W = 30f, S = -24f, N = 24f, Gym1 = 52f, Front = -40f, Down = -4.4f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>A hole in a wall: middle, width, top, bottom (from the floor of that wall).</summary>
        static Vector4 H(float mid, float wide, float top, float bottom = 0f) => new Vector4(mid, wide, top, bottom);

        protected override void BuildGeometry()
        {
            Id = "school";
            Indoors = true;
            Ambient = new Color(0.58f, 0.57f, 0.6f);
            Centre = V(0, 0, 0);
            Shell();
            Entrance();
            Hallways();
            Classroom(3.5f, 17f, S, -13.5f, 0f, true, 0, "HISTORY");
            Classroom(3.5f, 17f, -13.5f, -3f, 0f, false, 1, "MATHS");
            Classroom(3.5f, 17f, 4f, 14f, 0f, true, 2, "MONKEY\nSTUDIES");
            Classroom(3.5f, 17f, 14f, N, 0f, false, 3, "HE STANDS\nIN THE CORNER");
            Classroom(3.5f, 17f, -13.5f, -3f, F, false, 4, "I MUST NOT TALK\nI MUST NOT TALK\nI MUST NOT TALK");
            Classroom(3.5f, 17f, 4f, 14f, F, true, 5, "GEOGRAPHY");
            Lab();
            Library();
            Canteen();
            Toilets();
            Showers();
            Principal();
            Music();
            Nurse();
            Barricade();
            Gym();
            EastStairs();
            Cellar();
            Outside();

            Spawn = new Pose(V(4.6f, 0, -37.4f), Quaternion.identity);
            Exit = new Pose(V(0, 0, Front + 0.6f), Quaternion.identity); // the front doors
            RunnerSpawns.AddRange(new[]
            {
                V(0, 0, -15), V(0, 0, 14), V(-14, 0, -12), V(10.25f, 0, -9), V(-12, 0, 12), V(10.25f, 0, 8), V(-6, 0, 34), V(8, 0, 40),
                V(-6, 0, -35), V(24, 0, -12), V(0, F, 10), V(10.25f, F, 9), V(-20, F, 0.5f), V(24, F, 14), V(24, 0, 8),
            });
            MonsterSpawns.AddRange(new[] { V(0, 0, 40), V(-12, Down, -8), V(24, F, 12) });
            HillSpots.AddRange(new[] { V(0, 0, 36), V(0, 0, 0.5f), V(-5, 0, -34), V(-15, 0, -13), V(-14, 0, 14), V(0, F, 0.5f) });
            // Homework, keys, fuses: every one in a different room.
            ItemSpots.AddRange(new[]
            {
                V(7.3f, 0.8f, -6.1f), V(13.6f, 0.8f, 16.9f), V(24f, 0.86f, -16.2f), V(-17.5f, 0.8f, -10f), V(-22f, 0.78f, 17.2f), V(28.6f, 0.05f, 10.6f),
                V(-15f, 1.05f, 49.4f), V(9f, F + 0.85f, -20.6f), V(28.3f, F + 0.05f, -21f), V(7f, F + 0.75f, 21f), V(-25f, Down + 0.05f, -21.5f), V(-8f, Down + 0.05f, -21.4f), V(-28.2f, F + 0.05f, -20f), V(25.5f, 0.05f, 21.6f),
            });
        }

        // ---------------------------------------------------------------- walls

        /// <summary>A wall from the floor at y0 up to y1, along X (at this z) or along Z (at this x), with holes in it.</summary>
        void Wall(bool alongX, float at, float a0, float a1, float y0, float y1, string mat, params Vector4[] holes)
        {
            const float t = 0.15f;
            System.Action<float, float, float, float> put = (a, b, lo, hi) =>
            {
                if (b - a < 0.02f || hi - lo < 0.02f) return;
                // Where a wall ends level with a floor, there can be a doorway on top of it: that has to stay walkable.
                bool sill = Mathf.Abs(hi) < 0.01f || Mathf.Abs(hi - F) < 0.01f || Mathf.Abs(hi - Down) < 0.01f;
                Box("Wall", alongX ? V(a, lo, at - t) : V(at - t, lo, a), alongX ? V(b, hi, at + t) : V(at + t, hi, b), mat, sill);
            };
            var list = new List<Vector4>(holes);
            list.Sort((p, q) => p.x.CompareTo(q.x));
            float cur = a0;
            foreach (var h in list)
            {
                float a = h.x - h.y * 0.5f, b = h.x + h.y * 0.5f;
                put(cur, a, y0, y1);
                if (mat == "Wall") Dado(alongX, at, cur, a, y0, y1);
                if (mat == "Wall" && h.w > 0.5f) Dado(alongX, at, a, b, y0, y0 + h.w);
                put(a, b, y0 + h.z, y1);
                put(a, b, y0, y0 + h.w);
                cur = b;
            }
            put(cur, a1, y0, y1);
            if (mat == "Wall") Dado(alongX, at, cur, a1, y0, y1);
        }

        /// <summary>The painted bottom part of a school wall, with a rail on top: green downstairs, brown upstairs.</summary>
        void Dado(bool alongX, float at, float a, float b, float y0, float y1)
        {
            if (b - a < 0.3f) return;
            foreach (float y in new[] { 0f, F })
            {
                if (y < y0 - 0.1f || y1 < y + 0.6f) continue;
                if (y > y0 + 0.1f && (Mathf.Abs(at) > 17.5f || Mathf.Abs(at) == 10f)) continue; // rooms two floors high
                float h = Mathf.Min(1.25f, y1 - y), m = (a + b) * 0.5f, len = b - a - 0.02f;
                Deco("Dado", alongX ? V(m, y + h * 0.5f, at) : V(at, y + h * 0.5f, m), alongX ? V(len, h, 0.33f) : V(0.33f, h, len), y > 0f ? "DadoB" : "Dado");
                if (h > 1.2f) Deco("DadoRail", alongX ? V(m, y + h, at) : V(at, y + h, m), alongX ? V(len, 0.07f, 0.37f) : V(0.37f, 0.07f, len), "Desk");
            }
        }

        /// <summary>A door frame; now and then with the door still in it, standing open. <paramref name="into"/>: which side it opens to.</summary>
        void DoorAt(bool alongX, float at, float mid, float wide, float high, float y, int into, bool leaf = true)
        {
            foreach (int s in new[] { -1, 1 })
            {
                float a = mid + s * (wide * 0.5f + 0.02f);
                Small(Deco("Frame", alongX ? V(a, y + high * 0.5f, at) : V(at, y + high * 0.5f, a), alongX ? V(0.12f, high, 0.38f) : V(0.38f, high, 0.12f), "Trim"));
            }
            Small(Deco("Frame", alongX ? V(mid, y + high + 0.05f, at) : V(at, y + high + 0.05f, mid), alongX ? V(wide + 0.16f, 0.12f, 0.38f) : V(0.38f, 0.12f, wide + 0.16f), "Trim"));
            if (!leaf) return;
            // Hinged at one side, open at an angle.
            float w = Mathf.Min(1.2f, wide * 0.5f), open = 68f;
            Vector3 hinge = alongX ? V(mid - wide * 0.5f, y, at) : V(at, y, mid - wide * 0.5f), along = alongX ? Vector3.right : Vector3.forward, side = (alongX ? Vector3.forward : Vector3.right) * into;
            Vector3 dir = along * Mathf.Cos(open * Mathf.Deg2Rad) + side * Mathf.Sin(open * Mathf.Deg2Rad);
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            BoxAt("DoorLeaf", hinge + dir * w * 0.5f + side * 0.12f + Vector3.up * (high * 0.5f), V(0.06f, high - 0.06f, w), yaw, "Door", false);
            Small(Deco("DoorPane", hinge + dir * w * 0.5f + side * 0.12f + Vector3.up * (high * 0.72f), V(0.075f, high * 0.26f, w * 0.4f), "Chalkboard", yaw));
        }

        /// <summary>A real window: glass you can look out of, a frame and a sill.</summary>
        void WindowAt(bool alongX, float at, float mid, float wide, float top, float bottom, float y, int inside)
        {
            float mh = (top + bottom) * 0.5f, h = top - bottom;
            System.Func<float, float, float, float, Vector3> p = (a, up, off, _) => alongX ? V(a, y + up, at + off * inside) : V(at + off * inside, y + up, a);
            System.Func<float, float, float, Vector3> z = (len, tall, deep) => alongX ? V(len, tall, deep) : V(deep, tall, len);
            Box("Pane", p(mid, mh, 0, 0) - z(wide, h, 0.05f) * 0.5f, p(mid, mh, 0, 0) + z(wide, h, 0.05f) * 0.5f, "Glass", false);
            foreach (float a in new[] { mid - wide * 0.5f + 0.04f, mid, mid + wide * 0.5f - 0.04f }) Small(Deco("WindowBar", p(a, mh, 0, 0), z(0.07f, h, 0.12f), "PaintWhite"));
            foreach (float u in new[] { bottom + 0.04f, top - 0.04f, bottom + h * 0.62f }) Small(Deco("WindowBar", p(mid, u, 0, 0), z(wide, 0.07f, 0.12f), "PaintWhite"));
            Deco("Sill", p(mid, bottom - 0.02f, 0.2f, 0), z(wide + 0.2f, 0.06f, 0.26f), "PaintWhite");
        }

        void WindowRow(bool alongX, float at, float a0, float a1, float y0, float y1, string mat, float y, float top, float bottom, float wide, int inside, float[] mids, params Vector4[] more)
        {
            var holes = new List<Vector4>(more);
            foreach (float m in mids) holes.Add(H(m, wide, top + y - y0, bottom + y - y0));
            Wall(alongX, at, a0, a1, y0, y1, mat, holes.ToArray());
            foreach (float m in mids) WindowAt(alongX, at, m, wide, top, bottom, y, inside);
        }

        /// <summary>Steps with a smooth slope under them, so hands and wheels don't catch.</summary>
        void Stairs(Vector3 from, Vector3 to, float wide, string mat)
        {
            Ramp(from, to, wide, "Concrete", 0.3f);
            Vector3 d = to - from;
            var flat = V(d.x, 0, d.z);
            float yaw = Quaternion.LookRotation(flat).eulerAngles.y, run = flat.magnitude;
            int n = Mathf.Max(3, Mathf.RoundToInt(Mathf.Abs(d.y) / 0.24f));
            for (int i = 0; i < n; i++)
            {
                Vector3 at = from + d * ((i + 0.5f) / n);
                Deco("Step", at + Vector3.down * 0.05f, V(wide, 0.13f, run / n + 0.02f), mat, yaw);
                Small(Deco("StepEdge", at + Vector3.up * 0.012f - flat.normalized * Mathf.Sign(d.y) * (run / n * 0.5f - 0.03f), V(wide - 0.1f, 0.012f, 0.05f), "Yellow", yaw));
            }
        }

        /// <summary>A railing you can look through and climb over.</summary>
        void Railing(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float yaw = Quaternion.LookRotation(V(d.x, 0, d.z)).eulerAngles.y, len = d.magnitude;
            var tilt = Quaternion.LookRotation(d);
            foreach (float h in new[] { 0.12f, 0.98f })
            {
                var bar = BoxAt("RailBar", (a + b) * 0.5f + Vector3.up * h, V(h > 0.5f ? 0.09f : 0.05f, 0.06f, len), yaw, h > 0.5f ? "Desk" : "Metal", false);
                bar.transform.localRotation = tilt;
            }
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.55f));
            for (int i = 0; i <= n; i++) Small(Deco("RailPost", a + d * (i / (float)n) + Vector3.up * 0.5f, V(0.035f, 0.96f, 0.035f), "Metal", yaw));
        }

        GameObject Slab(string name, float x0, float x1, float z0, float z1, float top, string mat, float thick = 0.25f) => Box(name, V(x0, top - thick, z0), V(x1, top, z1), mat);
        /// <summary>The bit of ceiling under an upstairs floor.</summary>
        void Under(float x0, float x1, float z0, float z1, float top) => Deco("Ceiling", V((x0 + x1) * 0.5f, top - 0.28f, (z0 + z1) * 0.5f), V(x1 - x0, 0.06f, z1 - z0), "Ceiling");
        void Tube(Vector3 at, float yaw = 0f, bool real = false, float range = 9f, float power = 0.8f) => LightPanel(at, Mathf.Abs(yaw) > 1f ? V(0.34f, 0.06f, 1.5f) : V(1.5f, 0.06f, 0.34f), new Color(0.95f, 0.98f, 1f), real, range, power);
        /// <summary>A drawing pinned to the wall: paper and some colour.</summary>
        void Poster(Vector3 at, float yaw, string mat, float w = 0.6f, float h = 0.85f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Small(Deco("Poster", at, V(w, h, 0.015f), "PaintWhite", yaw));
            Small(Deco("Poster", at + q * V(0, h * 0.09f, 0.01f), V(w * 0.84f, h * 0.62f, 0.012f), mat, yaw));
            Small(Deco("Poster", at + q * V(0, -h * 0.36f, 0.01f), V(w * 0.7f, h * 0.07f, 0.012f), "Black", yaw));
        }

        void Trail(Vector3 from, Vector3 to, float wide = 0.4f)
        {
            // Something bled a lot on the way.
            Vector3 d = to - from;
            int n = Mathf.CeilToInt(d.magnitude / 0.42f);
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Sin(i * 12.9f) * 0.5f + 0.5f;
                Small(Deco("Blood", from + d * (i / (float)n) + V((k - 0.5f) * 0.16f, 0.014f, 0), V(wide * (0.55f + k * 0.5f), 0.01f, 0.5f), "Blood", yaw + (k - 0.5f) * 24f));
            }
        }

        // ---------------------------------------------------------------- the building

        void Shell()
        {
            // Floors. The library's floor is the cellar's roof.
            Slab("Floor", -W, W, S, N, 0f, "Floor", 0.2f);
            Slab("Floor", -10f, 10f, Front, S, 0f, "Floor", 0.2f);
            Slab("GymFloor", -20f, 20f, N, Gym1, 0f, "GymFloor", 0.2f);
            Slab("Upstairs", -3.5f, W, S, N, F, "Floor");
            Slab("Bridge", -W, -3.5f, -3f, 4f, F, "Floor");
            Slab("Mezzanine", -W, -26.4f, S, -3f, F, "Floor");
            Under(-3.5f, W, S, N, F);
            Under(-W, -3.5f, -3f, 4f, F);
            Under(-W, -26.4f, S, -3f, F);
            NoNav(Box("Roof", V(-W, Top, S), V(W, Top + 0.3f, N), "Ceiling"));
            NoNav(Box("Roof", V(-10.2f, Top, Front - 0.2f), V(10.2f, Top + 0.3f, S), "Ceiling"));
            NoNav(Box("Roof", V(-20.2f, GymH, N), V(20.2f, GymH + 0.3f, Gym1 + 0.2f), "Roof"));

            // Outside walls. West: library, way to the cellar, canteen.
            WindowRow(false, -W, S, -3f, 0f, F, "Wall", 0f, 3.2f, 0.9f, 2.6f, 1, new[] { -21f, -17f });
            WindowRow(false, -W, S, -3f, F, Top, "Wall", F, 3.2f, 0.9f, 2.6f, 1, new[] { -21f, -17f, -11f, -7f });
            Wall(false, -W, -3f, 4f, 0f, Top, "Wall", H(1.8f, 3f, 2.9f));
            WindowRow(false, -W, 4f, N, 0f, Top, "Wall", 0f, 6.4f, 1.1f, 3f, 1, new[] { 8f, 12.5f, 17f, 21f });
            // East: lab, stairs, toilets; upstairs music, the barricaded room.
            WindowRow(false, W, S, -12f, 0f, F, "Wall", 0f, 3.2f, 0.9f, 2.6f, -1, new[] { -21f, -16.5f });
            Wall(false, W, -12f, 4f, 0f, F, "Wall", H(0.5f, 5f, 3.2f));
            WindowRow(false, W, 4f, N, 0f, F, "Wall", 0f, 3.6f, 2.5f, 2.2f, -1, new[] { 8f, 16f, 20.5f });
            WindowRow(false, W, S, -12f, F, Top, "Wall", F, 3.2f, 0.9f, 2.6f, -1, new[] { -21f, -16.5f });
            Wall(false, W, -12f, 4f, F, Top, "Wall", H(0.5f, 5f, 3.2f));
            WindowRow(false, W, 4f, N, F, Top, "Wall", F, 3.2f, 0.9f, 2.6f, -1, new[] { 8f, 13f, 18f });
            // South: library | entrance hall | classroom, lab.
            WindowRow(true, S, -W, -10f, 0f, Top, "Wall", 0f, 6.6f, 0.9f, 2.6f, 1, new[] { -26f, -21f, -16f });
            Wall(true, S, -10f, 10f, 0f, F, "Wall", H(0, 7f, 3.4f));
            Wall(true, S, -10f, 10f, F, Top, "Wall", H(0, 7f, 3.3f));
            WindowRow(true, S, 10f, W, 0f, F, "Wall", 0f, 3.2f, 0.9f, 2.6f, 1, new[] { 15.2f, 19.2f, 27.8f });
            WindowRow(true, S, 10f, W, F, Top, "Wall", F, 3.2f, 0.9f, 2.6f, 1, new[] { 15.2f, 20f, 27f });
            // North: canteen, gym, showers.
            WindowRow(true, N, -W, -20f, 0f, Top, "Wall", 0f, 6.4f, 1.1f, 3f, -1, new[] { -25f });
            Wall(true, N, -20f, 20f, 0f, F, "Wall", H(0, 6f, 3.2f), H(18.5f, 2f, 2.7f));
            Wall(true, N, -20f, 20f, F, Top, "Wall", H(0, 4f, 3f));
            Wall(true, N, -20f, 20f, Top, GymH, "Wall");
            Wall(true, N, 20f, W, 0f, F, "Wall");
            WindowRow(true, N, 20f, W, F, Top, "Wall", F, 3.2f, 0.9f, 2.6f, -1, new[] { 28f });

            // Inside, downstairs.
            Wall(false, -3.5f, S, -3f, 0f, F, "Wall", H(-13f, 3f, 2.9f));
            Wall(false, -3.5f, 4f, N, 0f, F, "Wall", H(9f, 4f, 3f), H(19f, 4f, 3f));
            Wall(false, 3.5f, S, -3f, 0f, F, "Wall", H(-16f, 1.9f, 2.6f), H(-6f, 1.9f, 2.6f));
            Wall(false, 3.5f, 4f, N, 0f, F, "Wall", H(7f, 1.9f, 2.6f), H(21f, 1.9f, 2.6f));
            Wall(true, -3f, -W, -3.5f, 0f, F, "Wall", H(-19f, 3f, 2.9f));
            Wall(true, -3f, 3.5f, W, 0f, F, "Wall", H(23f, 2.2f, 2.6f));
            Wall(true, 4f, -W, -3.5f, 0f, F, "Wall", H(-13f, 5f, 3f));
            Wall(true, 4f, 3.5f, W, 0f, F, "Wall", H(23.5f, 1.9f, 2.6f));
            Wall(false, 17f, S, -3f, 0f, Top, "Wall");
            Wall(false, 17f, 4f, N, 0f, Top, "Wall");
            Wall(true, -13.5f, 3.5f, 17f, 0f, Top, "Wall");
            Wall(true, 14f, 3.5f, 17f, 0f, Top, "Wall");
            Wall(true, 12f, 17f, W, 0f, F, "Wall", H(28f, 1.7f, 2.5f));
            // Upstairs.
            Wall(false, 3.5f, S, -3f, F, Top, "Wall", H(-16f, 1.9f, 2.6f), H(-6f, 1.9f, 2.6f));
            Wall(false, 3.5f, 4f, N, F, Top, "Wall", H(7f, 1.9f, 2.6f), H(21f, 1.9f, 2.6f));
            Wall(true, -3f, 3.5f, W, F, Top, "Wall", H(23f, 2.2f, 2.6f));
            Wall(true, 4f, 3.5f, W, F, Top, "Wall", H(23.5f, 1.9f, 2.6f));
            foreach (float y in new[] { 0f, F })
            {
                foreach (float z in new[] { -16f, -6f, 7f, 21f }) DoorAt(false, 3.5f, z, 1.9f, 2.6f, y, 1, z != 21f || y > 0f);
                DoorAt(true, -3f, 23f, 2.2f, 2.6f, y, -1);
                DoorAt(true, 4f, 23.5f, 1.9f, 2.6f, y, 1, y == 0f);
            }
            DoorAt(false, -3.5f, -13f, 3f, 2.9f, 0f, -1);
            DoorAt(true, -3f, -19f, 3f, 2.9f, 0f, -1);
            DoorAt(true, 12f, 28f, 1.7f, 2.5f, 0f, 1, false);
            // Looking down: rails where upstairs has no wall.
            Railing(V(-3.45f, F, S + 0.2f), V(-3.45f, F, -3.1f));
            Railing(V(-3.45f, F, 4.05f), V(-3.45f, F, N - 0.2f));
            Railing(V(-26.4f, F, -3f), V(-3.5f, F, -3f));
            Railing(V(-W + 0.2f, F, 4f), V(-3.5f, F, 4f));
            Railing(V(-26.4f, F, S + 0.2f), V(-26.4f, F, -3.1f));

            // Brick on the outside.
            foreach (var b in new[] { new Vector4(-W - 0.17f, 0, S, -14.2f), new Vector4(-W - 0.17f, 0, 4.2f, N), new Vector4(W + 0.17f, 0, S, -12.2f), new Vector4(W + 0.17f, 0, 4.2f, N) })
                foreach (float y in new[] { 0.35f, F, Top - 0.2f }) Deco("BrickBand", V(b.x, y, (b.z + b.w) * 0.5f), V(0.1f, 0.5f, b.w - b.z + 0.5f), "Brick");
        }

        // ---------------------------------------------------------------- entrance

        void Entrance()
        {
            Wall(false, -10f, Front, S, 0f, Top, "Wall");
            Wall(false, 10f, Front, S, 0f, Top, "Wall");
            WindowRow(true, Front, -10f, 10f, 0f, Top, "Wall", 0f, 7.6f, 3.4f, 2.4f, 1, new[] { -7f, -3.5f, 0f, 3.5f, 7f });
            foreach (int s in new[] { -1, 1 })
            {
                Deco("FrontDoor", V(s * 0.86f, 1.35f, Front + 0.18f), V(1.62f, 2.7f, 0.08f), "Door");
                Deco("FrontPane", V(s * 0.86f, 1.75f, Front + 0.225f), V(0.9f, 1.2f, 0.02f), "Chalkboard");
                Deco("PushBar", V(s * 0.86f, 1.0f, Front + 0.26f), V(1.2f, 0.07f, 0.06f), "Metal");
            }
            Deco("ExitSign", V(0, 3.0f, Front + 0.22f), V(1.1f, 0.34f, 0.06f), "ButtonOn");
            Sign("EXIT", V(0, 3.0f, Front + 0.27f), 0f, 0.26f, Color.white);
            // Chained shut, for now.
            for (int i = 0; i < 7; i++) Small(BoxAt("Chain", V(-0.36f + i * 0.12f, 1.02f + Mathf.Abs(i - 3) * 0.025f, Front + 0.31f), V(0.13f, 0.045f, 0.035f), i % 2 * 24f - 12f, "Gunmetal", false, false));

            // The big stairs, up to the gallery.
            Slab("Gallery", -10f, 10f, -27.6f, S, F, "Floor");
            Under(-10f, 10f, -27.6f, S, F);
            Stairs(V(0, 0, -36.4f), V(0, F, -27.5f), 4.6f, "Sidewalk");
            foreach (int s in new[] { -1, 1 })
            {
                Railing(V(s * 2.4f, 0, -36.4f), V(s * 2.4f, F, -27.6f));
                Railing(V(s * 2.45f, F, -27.6f), V(s * 9.8f, F, -27.6f));
                foreach (float x in new[] { 5.2f, 9.3f }) Round("Pillar", V(s * x, F * 0.5f, -27.3f), 0.24f, F - 0.25f, "PaintWhite");
                Prop("Bench", V(s * 9.2f, 0, -35.5f), s < 0 ? 90 : -90, true);
                Prop("Fern", V(s * 9.1f, 0, -38.7f), 0, false);
                Prop("Fern", V(s * 3.1f, 0, -36.8f), 90, false);
            }
            Deco("Mat", V(0, 0.012f, -38.6f), V(4.4f, 0.02f, 1.8f), "Rubber");
            // Reception, trophies, the school's name.
            Box("Reception", V(-9f, 0, -31.2f), V(-5f, 0.95f, -30.4f), "Desk");
            Box("ReceptionTop", V(-9.1f, 0.95f, -31.3f), V(-4.9f, 1.02f, -30.3f), "Door");
            Prop("Vending", V(9.4f, 0, -30.6f), -90, true);
            Prop("Vending", V(9.4f, 0, -29.4f), -90, true, null, "Red", new Color(0.12f, 0.35f, 0.75f));
            Sign("BOSCIS HIGH", V(0, 6.9f, S - 0.18f), 180f, 1.1f, new Color(0.75f, 0.1f, 0.08f));
            Sign("home of the long noses", V(0, 6.1f, S - 0.18f), 180f, 0.36f, new Color(0.25f, 0.3f, 0.45f));
            foreach (int s in new[] { -1, 1 }) { Deco("Banner", V(s * 7.2f, 6.2f, S - 0.2f), V(1.5f, 3.6f, 0.04f), s < 0 ? "Banner" : "Blue"); }
            Trophy(V(9.55f, 0, -33.4f), -90f);
            Lamp(V(0, 7.2f, -33f), new Color(1f, 0.95f, 0.85f), 17f, 1.0f);
            foreach (int s in new[] { -1, 1 }) Tube(V(s * 6f, F - 0.33f, -25.8f));
            Trail(V(1.4f, 0, -29f), V(2.6f, 0, -20f));
        }

        void Trophy(Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            BoxAt("TrophyCase", at + Vector3.up * 0.3f, V(2.4f, 0.6f, 0.5f), yaw, "Door");
            BoxAt("TrophyGlass", at + Vector3.up * 1.35f, V(2.4f, 1.5f, 0.5f), yaw, "Glass", false);
            BoxAt("TrophyTop", at + Vector3.up * 2.13f, V(2.46f, 0.08f, 0.56f), yaw, "Door", false);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = at + q * V(-0.95f + i * 0.47f, 0.62f + (i % 2) * 0.55f, 0);
                if (i % 2 == 1) Small(Deco("Shelf", p, V(0.44f, 0.02f, 0.4f), "Glass", yaw));
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Cup", p + Vector3.up * 0.1f, V(0.07f, 0.08f, 0.07f), "Gold"));
                Small(Make.Shape(PrimitiveType.Sphere, Geo, "Cup", p + Vector3.up * 0.26f, V(0.2f, 0.22f, 0.2f), "Gold"));
            }
        }

        // ---------------------------------------------------------------- hallways

        void Hallways()
        {
            // Lockers all the way, some of them open.
            foreach (float y in new[] { 0f, F })
                foreach (var run in new[] { V(3.5f, -23.4f, -17.6f), V(3.5f, -14.4f, -7.6f), V(3.5f, 8.6f, 19.4f), V(-3.5f, -23.4f, -15.2f), V(-3.5f, -10.8f, -3.6f), V(-3.5f, 12f, 16.4f) })
                {
                    if (y > 0f && run.x < 0f) continue; // that side is open upstairs
                    int n = Mathf.FloorToInt((run.z - run.y) / 1.62f), k = 0;
                    float gap = (run.z - run.y - n * 1.62f) * 0.5f;
                    for (int i = 0; i < n; i++, k++)
                        Prop((i * 7 + (int)Mathf.Abs(run.y) + (int)y) % 5 == 2 ? "LockersOpen" : "Lockers", V(run.x - Mathf.Sign(run.x) * 0.4f, y, run.y + gap + (i + 0.5f) * 1.62f), run.x > 0 ? -90 : 90, true, null, "Locker", y > 0f ? new Color(0.62f, 0.2f, 0.17f) : new Color(0.2f, 0.4f, 0.68f));
                }
            for (int i = 0; i < 6; i++)
            {
                float z = -20f + i * 8.2f;
                Tube(V(0, F - 0.33f, z), 90f, i % 2 == 1, 10f);
                Tube(V(0, Top - 0.05f, z), 90f, i % 3 == 1, 10f);
            }
            for (int i = 0; i < 3; i++) { Tube(V(-25f + i * 8f, F - 0.33f, 0.5f), 0f, i == 1, 10f); Tube(V(10f + i * 8f, F - 0.33f, 0.5f), 0f, i == 1, 10f); Tube(V(10f + i * 8f, Top - 0.05f, 0.5f), 0f, i == 1, 10f); }
            // A stripe along the walls, posters, clocks that stopped at the same minute.
            foreach (float x in new[] { -3.32f, 3.32f })
            {
                foreach (var r in new[] { V(S, -3f, 0), V(4f, N, 0) }) if (x > 0) { Deco("Stripe", V(x, 2.35f, (r.x + r.y) * 0.5f), V(0.03f, 0.12f, r.y - r.x), "Trim"); Deco("Stripe", V(x, F + 2.35f, (r.x + r.y) * 0.5f), V(0.03f, 0.12f, r.y - r.x), "Banner"); }
            }
            string[] col = { "Red", "Blue", "Green", "Orange", "Purple", "Yellow" };
            for (int i = 0; i < 6; i++) Poster(V(3.33f, 3.1f, -22f + i * 8.4f), -90f, col[i], 0.7f, 0.95f);
            for (int i = 0; i < 5; i++) { Poster(V(6.5f + i * 3.1f, 1.9f, -2.83f), 0f, col[(i + 2) % 6]); Poster(V(6.5f + i * 3.1f, F + 1.9f, 3.83f), 180f, col[(i + 4) % 6]); }
            Poster(V(-8f, 1.9f, -2.83f), 0f, "Black", 1.2f, 1.6f);
            Sign("MISSING", V(-8f, 2.5f, -2.80f), 0f, 0.18f, new Color(0.8f, 0.1f, 0.1f));
            Sign("have you seen him?", V(-8f, 1.36f, -2.80f), 0f, 0.085f, Color.white);
            foreach (var c in new[] { V(0, 3.75f, -3f), V(0, F + 3.6f, N - 0.2f) }) Clock(c, 180f);
            foreach (float z in new[] { -4.2f, 5.2f }) Prop("Sink", V(-3.12f, 0, z), 90, true);
            Prop("Bench", V(-9.5f, 0, 3.4f), 180, true);
            Prop("Vending", V(-24.6f, 0, 3.45f), 180, true, null, "Red", new Color(0.12f, 0.35f, 0.75f));
            Prop("Vending", V(-23.4f, 0, 3.45f), 180, true);
            Prop("Gurney", V(1.6f, F, 12.4f), 14f, true);
            Trail(V(1.3f, F, 13.6f), V(3f, F, 20.6f));
            Sign("RUN", V(-3.32f, 2.9f, 6f), 90f, 0.9f, new Color(0.5f, 0.03f, 0.03f));
            Sign("LIBRARY", V(-3.3f, 3.3f, -13f), 90f, 0.3f, new Color(0.2f, 0.25f, 0.4f));
            Sign("CANTEEN", V(-13f, 3.4f, 3.8f), 180f, 0.34f, new Color(0.2f, 0.25f, 0.4f));
            Sign("GYM", V(0, 3.65f, N - 0.18f), 180f, 0.42f, new Color(0.2f, 0.25f, 0.4f));
            Sign("BOILER ROOM\nstaff only", V(-W + 0.18f, 3.4f, 1.8f), 90f, 0.24f, new Color(0.6f, 0.1f, 0.08f));
            Sign("SCIENCE", V(23f, 2.95f, -2.82f), 0f, 0.24f, new Color(0.2f, 0.25f, 0.4f));
            Sign("TOILETS", V(23.5f, 2.95f, 3.82f), 180f, 0.24f, new Color(0.2f, 0.25f, 0.4f));
            Sign("MUSIC", V(23f, F + 2.95f, -2.82f), 0f, 0.24f, new Color(0.2f, 0.25f, 0.4f));
            Sign("PRINCIPAL", V(3.32f, F + 2.95f, -16f), -90f, 0.24f, new Color(0.2f, 0.25f, 0.4f));
            Sign("NURSE", V(3.32f, F + 2.95f, 21f), -90f, 0.24f, new Color(0.6f, 0.1f, 0.08f));
        }

        void Clock(Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var c = Make.Shape(PrimitiveType.Cylinder, Geo, "Clock", at, V(0.62f, 0.03f, 0.62f), "PaintWhite");
            c.transform.localRotation = q * Quaternion.Euler(90f, 0, 0);
            foreach (var h in new[] { V(0.05f, 0.2f, 98f), V(0.035f, 0.26f, -12f) }) // 3:33 at night
            {
                var hand = Deco("ClockHand", at + q * (Quaternion.Euler(0, 0, h.z) * V(0, h.y * 0.45f, 0) + V(0, 0, 0.04f)), V(h.x, h.y, 0.012f), "Black");
                hand.transform.localRotation = q * Quaternion.Euler(0, 0, h.z);
            }
        }

        // ---------------------------------------------------------------- rooms

        void DeskAt(Vector3 at, float yaw)
        {
            var d = Prop("SchoolDesk", at, yaw, false);
            Small(d);
            foreach (var b in new[] { new[] { V(0, 0.715f, 0), V(1.2f, 0.09f, 0.62f) }, new[] { V(0, 0.45f, -0.74f), V(0.42f, 0.06f, 0.42f) }, new[] { V(0, 0.77f, -0.98f), V(0.42f, 0.26f, 0.05f) } })
            {
                var c = d.AddComponent<BoxCollider>();
                c.center = b[0];
                c.size = b[1];
            }
            NoNav(d);
        }

        void Classroom(float x0, float x1, float z0, float z1, float y, bool boardSouth, int seed, string chalk)
        {
            float cx = (x0 + x1) * 0.5f, dir = boardSouth ? 1f : -1f, wall = boardSouth ? z0 + 0.17f : z1 - 0.17f, far = boardSouth ? z1 : z0, yaw = boardSouth ? 0f : 180f;
            Deco("BoardFrame", V(cx, y + 1.75f, wall), V(5.4f, 1.7f, 0.05f), "Desk");
            Deco("Chalkboard", V(cx, y + 1.75f, wall + dir * 0.02f), V(5.2f, 1.5f, 0.05f), "Chalkboard");
            Deco("ChalkTray", V(cx, y + 0.94f, wall + dir * 0.09f), V(5.2f, 0.04f, 0.13f), "Metal");
            for (int i = 0; i < 3; i++) Small(Deco("Chalk", V(cx - 1f + i * 0.7f, y + 0.97f, wall + dir * 0.1f), V(0.09f, 0.02f, 0.02f), i == 1 ? "Yellow" : "White", i * 25f));
            Sign(chalk, V(cx, y + 1.78f, wall + dir * 0.05f), yaw, chalk.Length > 20 ? 0.24f : 0.42f, new Color(0.88f, 0.92f, 0.88f));
            Box("TeacherDesk", V(cx - 1.1f, y, wall + dir * 1.9f - 0.4f), V(cx + 1.1f, y + 0.78f, wall + dir * 1.9f + 0.4f), "Door");
            Small(Deco("Papers", V(cx - 0.4f, y + 0.8f, wall + dir * 1.9f), V(0.3f, 0.03f, 0.4f), "White", 12f));
            Small(Make.Shape(PrimitiveType.Sphere, Geo, "Apple", V(cx + 0.6f, y + 0.84f, wall + dir * 1.8f), Vector3.one * 0.12f, "Red"));
            // Desks: neat rows once.
            int rows = Mathf.FloorToInt((Mathf.Abs(z1 - z0) - 5f) / 2.05f);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < 4; c++)
                {
                    int k = (r * 4 + c) * 37 + seed * 101;
                    if (k % 11 == 3) continue;
                    float wob = (k % 13 - 6) * (seed >= 3 ? 4.5f : 1.1f);
                    DeskAt(V(cx - 4.2f + c * 2.8f + (k % 5 - 2) * 0.07f, y, wall + dir * (3.9f + r * 2.05f)), yaw + 180f + wob);
                }
            Prop("Bookcase", V(cx + (seed % 2 == 0 ? 3.6f : -3.6f), y, far - dir * 0.38f), boardSouth ? 180f : 0f, true);
            string[] col = { "Red", "Blue", "Green", "Orange", "Purple", "Yellow" };
            for (int i = 0; i < 3; i++) Poster(V(x1 - 0.17f, y + 1.8f, Mathf.Lerp(z0, z1, 0.25f + i * 0.25f)), -90f, col[(i + seed) % 6], 0.9f, 0.65f);
            Clock(V(cx + 3.9f, y + 3.1f, wall + dir * 0.02f), yaw);
            foreach (int s in new[] { -1, 1 }) Tube(V(cx + s * 3f, y + F - (y > 0f ? 0.05f : 0.33f), (z0 + z1) * 0.5f), 90f, s > 0 && seed % 2 == 0, 9f);
            if (seed == 3)
            {
                // Nobody sits in this one any more: one chair, facing the corner.
                Trail(V(5.4f, y, 20.5f), V(15.4f, y, 22.6f));
                DeskAt(V(15.6f, y, 22.2f), 50f);
            }
        }

        void Lab()
        {
            for (int i = 0; i < 2; i++) for (int k = 0; k < 3; k++) Prop("LabBench", V(20.6f + i * 5.4f, 0, -18.8f + k * 4.9f), 90, true);
            Deco("Chalkboard", V(23.5f, 1.75f, S + 0.2f), V(5f, 1.6f, 0.05f), "Chalkboard");
            Sign("DO NOT FEED IT", V(23.5f, 1.8f, S + 0.25f), 0f, 0.36f, new Color(0.88f, 0.92f, 0.88f));
            Prop("Skeleton", V(18.2f, 0, -22.6f), 40, true);
            Prop("Bookcase", V(17.4f, 0, -7f), 90, true);
            // The periodic table, mostly.
            string[] col = { "Red", "Orange", "Yellow", "Green", "Blue", "Purple" };
            Deco("Chart", V(17.17f, 2.4f, -14f), V(0.03f, 1.7f, 4.2f), "PaintWhite");
            for (int i = 0; i < 12; i++) for (int k = 0; k < 6; k++) if (k > 1 || i < 1 || i > 10 || k == 1 && i > 8) Small(Deco("Element", V(17.19f, 3.02f - k * 0.25f, -12.2f - i * 0.33f), V(0.03f, 0.21f, 0.28f), col[(i + k) / 3 % 6]));
            for (int i = 0; i < 2; i++) Prop("Bookcase", V(17.4f, 0, -20.4f + i * 2.1f), 90, true);
            // Jars with things in them.
            Box("Counter", V(29.05f, 0, -11.6f), V(29.8f, 0.9f, -4f), "Desk");
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = V(29.4f, 1.1f, -11f + i * 1.25f);
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Jar", p, V(0.32f, 0.2f, 0.32f), "VatGlass"));
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "JarGoo", p + Vector3.down * 0.02f, V(0.28f, 0.16f, 0.28f), "VatLiquid"));
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "JarLid", p + Vector3.up * 0.21f, V(0.33f, 0.02f, 0.33f), "Gunmetal"));
                Small(Make.Shape(PrimitiveType.Sphere, Geo, "InTheJar", p, i % 3 == 0 ? V(0.13f, 0.13f, 0.13f) : V(0.1f, 0.2f, 0.12f), i % 3 == 0 ? "EyeWhite" : i % 3 == 1 ? "Flesh" : "Nose"));
                if (i % 3 == 0) Small(Make.Shape(PrimitiveType.Sphere, Geo, "InTheJar", p + V(-0.045f, 0, 0), Vector3.one * 0.06f, "Eye"));
            }
            Lamp(V(23.5f, 3.4f, -14f), new Color(0.8f, 1f, 0.9f), 12f, 0.9f);
            foreach (float z in new[] { -18f, -9f }) Tube(V(23.5f, F - 0.33f, z));
        }

        void Library()
        {
            // Two floors high, shelves like a maze.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4; i++)
                {
                    float x = -23.4f + i * 5.1f, z = -21.2f + row * 3.6f;
                    if (row == 1 && i == 1 || row == 2 && i == 3) continue;
                    foreach (int s in new[] { -1, 1 }) Prop("Bookcase", V(x, 0, z + s * 0.22f), s < 0 ? 180 : 0, true);
                }
            for (int i = 0; i < 6; i++) Prop("Bookcase", V(-29.6f, F, -22.6f + i * 2.3f), 90, true);
            for (int i = 0; i < 3; i++) Prop("Bookcase", V(-26.6f + i * 2.2f, 0, -3.42f), 180, true);
            foreach (float x in new[] { -17.5f, -9.5f })
            {
                Box("ReadingTable", V(x - 1.6f, 0.66f, -10.8f), V(x + 1.6f, 0.74f, -9.2f), "Desk");
                foreach (int a in new[] { -1, 1 }) Box("TableLeg", V(x + a * 1.3f - 0.06f, 0, -10.5f), V(x + a * 1.3f + 0.06f, 0.66f, -9.5f), "Door");
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "LampFoot", V(x, 0.86f, -10f), V(0.05f, 0.12f, 0.05f), "Gold"));
                Small(Make.Shape(PrimitiveType.Sphere, Geo, "LampShade", V(x, 1.02f, -10f), V(0.4f, 0.16f, 0.22f), "Green"));
            }
            Lamp(V(-17.5f, 1.7f, -10f), new Color(1f, 0.8f, 0.5f), 9f, 1.1f);
            Lamp(V(-9.5f, 5.5f, -15f), new Color(1f, 0.92f, 0.8f), 15f, 0.8f);
            for (int i = 0; i < 9; i++) Small(Deco("BookOnFloor", V(-8.4f + (i * 37 % 7) * 0.34f, 0.03f, -14.6f + (i * 53 % 9) * 0.26f), V(0.2f, 0.05f, 0.28f), i % 3 == 0 ? "Red" : i % 3 == 1 ? "Blue" : "Leather", i * 47f));
            Box("Counter", V(-7.6f, 0, -7.4f), V(-4.6f, 0.95f, -6.6f), "Door");
            for (int i = 0; i < 3; i++) Deco("LightPanel", V(-22f + i * 7f, Top - 0.05f, -13.5f), V(1.6f, 0.06f, 0.5f), "Light");
        }

        void Canteen()
        {
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 3; k++)
                {
                    float x = -21.4f + i * 6.1f, z = 8f + k * 4.7f;
                    bool over = i == 1 && k == 1; // this one's been thrown over
                    var t = Prop("LunchTable", over ? V(x, 0.42f, z) : V(x, 0, z), over ? 25f : 90f + (i * 3 + k) % 3 * 4f - 4f, false);
                    if (over) t.transform.localRotation = Quaternion.Euler(0, 25f, 97f);
                    foreach (var b in new[] { new[] { V(0, 0.7f, 0), V(2.6f, 0.09f, 0.76f) }, new[] { V(0, 0.43f, 0.72f), V(2.6f, 0.07f, 0.3f) }, new[] { V(0, 0.43f, -0.72f), V(2.6f, 0.07f, 0.3f) } })
                    {
                        var c = t.AddComponent<BoxCollider>();
                        c.center = b[0];
                        c.size = b[1];
                    }
                    NoNav(t);
                    if (!over) Small(Deco("Tray", V(x + 0.05f, 0.75f, z + 0.5f), V(0.42f, 0.025f, 0.3f), i % 2 == 0 ? "Orange" : "Blue", 80f));
                }
            // The counter and the kitchen behind it.
            Box("Servery", V(-29f, 0, 5.6f), V(-27.6f, 1.0f, 19.5f), "Metal");
            Box("ServeryGlass", V(-27.75f, 1.0f, 5.8f), V(-27.7f, 1.55f, 19.3f), "Glass", false);
            for (int i = 0; i < 6; i++) Small(Deco("Pan", V(-28.3f, 1.02f, 7f + i * 2.2f), V(0.8f, 0.06f, 1.5f), i % 3 == 0 ? "Flesh" : i % 3 == 1 ? "Green" : "Yellow"));
            Box("Fridge", V(-29.8f, 0, 20.4f), V(-28.4f, 2.2f, 22f), "PaintWhite");
            Deco("FridgeHandle", V(-28.35f, 1.2f, 20.7f), V(0.05f, 0.7f, 0.05f), "Metal");
            Sign("TODAY: SOUP", V(-W + 0.2f, 7.4f, 10.2f), 90f, 0.5f, new Color(0.2f, 0.25f, 0.4f));
            Trail(V(-27f, 0, 21.2f), V(-19f, 0, 13.5f));
            for (int i = 0; i < 4; i++) Deco("LightPanel", V(-23f + i * 5.4f, Top - 0.05f, 14f), V(0.5f, 0.06f, 2.4f), "Light");
            Lamp(V(-16f, 6f, 14f), new Color(0.95f, 0.98f, 1f), 17f, 0.95f);
        }

        void Toilets()
        {
            Deco("Tiles", V(23.5f, 0.008f, 8f), V(12.7f, 0.014f, 7.7f), "HubTile");
            for (int i = 0; i < 4; i++)
            {
                float x = 18.1f + i * 2.05f;
                Prop("Toilet", V(x, 0, 11.35f), 180, true);
                Box("Stall", V(x + 0.98f, 0.18f, 9.6f), V(x + 1.04f, 2.2f, 11.85f), "Locker", false);
                // One's still shut.
                var door = BoxAt("StallDoor", V(x - 0.02f, 1.19f, 9.6f), V(1.2f, 2f, 0.05f), 0f, "Locker", false);
                if (i != 2) { door.transform.localPosition = V(x - 0.62f + 0.3f, 1.19f, 9.6f + (i == 0 ? -0.5f : 0.5f)); door.transform.localRotation = Quaternion.Euler(0, i == 0 ? 60f : -58f, 0); }
                Small(Deco("StallTop", V(x, 2.2f, 9.6f), V(2.05f, 0.07f, 0.09f), "Metal"));
            }
            Trail(V(22.2f, 0, 9.4f), V(22.2f, 0, 6.6f), 0.55f);
            for (int i = 0; i < 4; i++)
            {
                float x = 18.3f + i * 1.15f;
                Prop("Sink", V(x, 0, 4.42f), 0, true);
                Deco("MirrorFrame", V(x, 1.6f, 4.17f), V(0.86f, 1.06f, 0.03f), "Metal");
                Deco("MirrorGlass", V(x, 1.6f, 4.19f), V(0.78f, 0.98f, 0.03f), i == 2 ? "Black" : "Window");
            }
            Sign("behind\nyou", V(20.6f, 1.62f, 4.23f), 0f, 0.2f, new Color(0.6f, 0.03f, 0.03f));
            Lamp(V(23.5f, 3.2f, 7.4f), new Color(0.8f, 0.95f, 1f), 9f, 0.9f);
            Tube(V(23.5f, F - 0.33f, 7.4f));
        }

        void Showers()
        {
            Deco("Tiles", V(23.5f, 0.008f, 18f), V(12.7f, 0.014f, 11.7f), "HubTile");
            for (int i = 0; i < 3; i++) Prop(i == 1 ? "LockersOpen" : "Lockers", V(17.42f, 0, 14f + i * 1.65f), 90, true, null, "Locker", new Color(0.25f, 0.5f, 0.42f));
            foreach (float z in new[] { 15f, 18f }) Prop("Bench", V(19.3f, 0, z), 90, true);
            // A row down the middle: no seeing who's under the shower.
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Prop((i + s) % 3 == 0 ? "LockersOpen" : "Lockers", V(23.6f + s * 0.24f, 0, 14.6f + i * 1.65f), s * 90, true, null, "Locker", new Color(0.25f, 0.5f, 0.42f));
            Trail(V(27.4f, 0, 17f), V(25.4f, 0, 22.4f), 0.5f);
            for (int i = 0; i < 4; i++)
            {
                float z = 13.6f + i * 2.4f;
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "ShowerPipe", V(29.72f, 1.5f, z), V(0.05f, 0.9f, 0.05f), "Metal"));
                var head = Make.Shape(PrimitiveType.Cylinder, Geo, "ShowerHead", V(29.45f, 2.4f, z), V(0.2f, 0.03f, 0.2f), "Metal");
                head.transform.localRotation = Quaternion.Euler(0, 0, -25f);
                Small(head);
                Box("ShowerWall", V(27.9f, 0, z + 1.15f), V(29.85f, 1.9f, z + 1.23f), "PaintWhite", false);
                Small(Deco("Drain", V(28.9f, 0.02f, z), V(0.3f, 0.01f, 0.3f), "Black"));
            }
            Lamp(V(23.5f, 3.2f, 18f), new Color(0.75f, 0.9f, 1f), 10f, 0.8f);
            Tube(V(23.5f, F - 0.33f, 18f));
        }

        void Principal()
        {
            Deco("Rug", V(10f, F + 0.012f, -19f), V(6f, 0.02f, 5f), "Banner");
            Box("BigDesk", V(7.6f, F, -21.2f), V(12.4f, F + 0.82f, -20f), "Door");
            Box("DeskTop", V(7.4f, F + 0.82f, -21.4f), V(12.6f, F + 0.88f, -19.8f), "ShipHull");
            BoxAt("Chair", V(10f, F + 0.45f, -22.3f), V(0.9f, 0.14f, 0.8f), 0, "Leather");
            BoxAt("ChairBack", V(10f, F + 1.05f, -22.7f), V(0.95f, 1.3f, 0.16f), 0, "Leather");
            foreach (float z in new[] { -22.6f, -20.2f, -14.5f }) Prop("Bookcase", V(16.55f, F, z), -90, true);
            Box("Cabinet", V(4f, F, -23.6f), V(4.9f, F + 1.5f, -22.9f), "Metal");
            // Portraits. The last one's been cut out.
            for (int i = 0; i < 4; i++)
            {
                Deco("Frame", V(5.6f + i * 2.6f, F + 2.3f, -13.72f), V(1.1f, 1.4f, 0.06f), "Gold");
                Deco("Portrait", V(5.6f + i * 2.6f, F + 2.3f, -13.76f), V(0.9f, 1.2f, 0.05f), i == 3 ? "Black" : "Door");
                if (i == 3) continue;
                Small(Make.Shape(PrimitiveType.Sphere, Geo, "Face", V(5.6f + i * 2.6f, F + 2.4f, -13.78f), V(0.44f, 0.5f, 0.06f), "Fur"));
                Small(Make.Shape(PrimitiveType.Sphere, Geo, "Face", V(5.6f + i * 2.6f, F + 2.28f, -13.8f), V(0.14f, 0.3f, 0.1f), "Nose"));
                foreach (int s in new[] { -1, 1 }) Small(Make.Shape(PrimitiveType.Sphere, Geo, "Face", V(5.6f + i * 2.6f + s * 0.1f, F + 2.48f, -13.81f), Vector3.one * 0.06f, "Eye"));
            }
            Lamp(V(10f, F + 2.6f, -19f), new Color(1f, 0.8f, 0.55f), 9f, 1f);
        }

        void Music()
        {
            Prop("Piano", V(28.9f, F, -8f), -90, true);
            Box("Riser", V(17.4f, F, -23.6f), V(29.6f, F + 0.3f, -19f), "GymFloor");
            Box("Riser", V(17.4f, F + 0.3f, -23.6f), V(29.6f, F + 0.6f, -21.4f), "GymFloor");
            // Chairs in a half circle, all turned to the same empty spot.
            for (int i = 0; i < 9; i++)
            {
                float a = -72f + i * 18f;
                Vector3 p = V(23.5f, F, -12f) + Quaternion.Euler(0, a + 180f, 0) * V(0, 0, 4.4f);
                var q = Quaternion.Euler(0, a, 0);
                BoxAt("Seat", p + Vector3.up * 0.45f, V(0.42f, 0.04f, 0.42f), a, "Trim", false);
                BoxAt("SeatBack", p + Vector3.up * 0.76f + q * V(0, 0, -0.2f), V(0.42f, 0.24f, 0.03f), a, "Trim", false);
                foreach (int s in new[] { -1, 1 }) Small(Deco("SeatLeg", p + q * V(s * 0.18f, 0.22f, 0), V(0.03f, 0.44f, 0.36f), "Metal", a));
            }
            foreach (float x in new[] { 18.6f, 20f })
            {
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Drum", V(x, F + 0.35f, -5f), V(0.8f, 0.3f, 0.8f), x < 19f ? "Red" : "Blue"));
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "DrumSkin", V(x, F + 0.66f, -5f), V(0.78f, 0.01f, 0.78f), "White"));
            }
            Lamp(V(23.5f, F + 3.2f, -13f), new Color(0.9f, 0.9f, 1f), 12f, 0.9f);
            foreach (float z in new[] { -18f, -8f }) Tube(V(23.5f, Top - 0.05f, z));
        }

        void Nurse()
        {
            Deco("Tiles", V(10.2f, F + 0.008f, 19f), V(13.2f, 0.014f, 9.7f), "HubTile");
            Prop("Gurney", V(7f, F, 22.4f), 90, true);
            Prop("Gurney", V(12f, F, 22.4f), 84, true);
            Prop("Gurney", V(15.2f, F, 17.4f), 8, true);
            for (int i = 0; i < 2; i++) { Deco("Curtain", V(9.5f + i * 4.6f, F + 1.5f, 22.3f), V(0.05f, 2.4f, 2.9f), "Sail"); Deco("CurtainRail", V(9.5f + i * 4.6f, F + 2.74f, 22.2f), V(0.05f, 0.05f, 3.2f), "Metal"); }
            Box("Cabinet", V(4.4f, F, 14.3f), V(8.4f, F + 0.9f, 15f), "PaintWhite");
            Deco("Cross", V(6.4f, F + 1.9f, 14.2f), V(0.9f, 0.26f, 0.04f), "Red");
            Deco("Cross", V(6.4f, F + 1.9f, 14.2f), V(0.26f, 0.9f, 0.04f), "Red");
            Prop("Skeleton", V(16.1f, F, 15f), -40, true);
            Trail(V(4.2f, F, 20.9f), V(11.6f, F, 21.6f), 0.6f);
            Lamp(V(10f, F + 3.2f, 19f), new Color(0.85f, 1f, 0.95f), 10f, 0.9f);
            Tube(V(10f, Top - 0.05f, 19f));
        }

        /// <summary>Somebody tried to keep something out of here. Or in.</summary>
        void Barricade()
        {
            for (int i = 0; i < 9; i++)
            {
                if (i == 2 || i == 7) continue; // the way through
                var d = Prop("SchoolDesk", V(20.4f + (i % 5) * 1.35f, F + (i / 5) * 0.8f, 6.2f + (i * 29 % 7) * 0.13f), i * 67f, true);
                d.transform.localRotation = Quaternion.Euler(i / 5 * 172f, i * 67f, (i % 3 - 1) * 14f);
                if (i / 5 == 1) d.transform.localPosition += Vector3.up * 0.8f;
            }
            for (int i = 0; i < 4; i++) Small(BoxAt("Plank", V(29.8f, F + 1.3f + i * 0.45f, 13f), V(0.05f, 0.2f, 3f), 0, "Plank", false, false)).transform.localRotation = Quaternion.Euler(i * 9f - 14f, 0, 0);
            Sign("don't let it in\ndon't let it in\ndon't let it in\nDON'T LET IT IN", V(23.5f, F + 2.1f, N - 0.2f), 180f, 0.44f, new Color(0.3f, 0.03f, 0.03f));
            // A bed of coats, tins, a circle of candles.
            Deco("Bed", V(27.6f, F + 0.08f, 20.6f), V(1.3f, 0.14f, 2.3f), "Olive", 8f);
            Deco("Bed", V(27.7f, F + 0.16f, 21.4f), V(0.7f, 0.12f, 0.5f), "Sail", 14f);
            for (int i = 0; i < 6; i++) Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Tin", V(26f + (i * 17 % 5) * 0.2f, F + 0.07f, 22.4f + (i * 31 % 4) * 0.2f), V(0.1f, 0.07f, 0.1f), i % 2 == 0 ? "Red" : "Metal"));
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = V(22.6f, F, 16f) + Quaternion.Euler(0, i * 45f, 0) * V(0, 0, 1.5f);
                Small(Make.Shape(PrimitiveType.Cylinder, Geo, "Candle", p + Vector3.up * 0.09f, V(0.07f, 0.09f, 0.07f), "Bone"));
                Small(Make.Shape(PrimitiveType.Sphere, Geo, "CandleFire", p + Vector3.up * 0.22f, V(0.04f, 0.09f, 0.04f), "NightGlow"));
                Small(Deco("Circle", V(22.6f, F + 0.01f, 16f) + Quaternion.Euler(0, i * 45f + 22.5f, 0) * V(0, 0, 1.4f), V(1.1f, 0.012f, 0.07f), "Blood", i * 45f + 22.5f));
            }
            Lamp(V(22.6f, F + 0.8f, 16f), new Color(1f, 0.55f, 0.25f), 8f, 1.3f);
        }

        // ---------------------------------------------------------------- gym

        void Gym()
        {
            Wall(false, -20f, N, Gym1, 0f, GymH, "Wall", H(30f, 3f, 9.4f, 7.2f), H(36f, 3f, 9.4f, 7.2f), H(42f, 3f, 9.4f, 7.2f));
            Wall(false, 20f, N, Gym1, 0f, GymH, "Wall", H(30f, 3f, 9.4f, 7.2f), H(36f, 3f, 9.4f, 7.2f), H(42f, 3f, 9.4f, 7.2f));
            foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 30f, 36f, 42f }) WindowAt(false, s * 20f, z, 3f, 9.4f, 7.2f, 0f, -s);
            Wall(true, Gym1, -20f, 20f, 0f, GymH, "Wall");
            // Balcony over the door, the same height as upstairs.
            Slab("Balcony", -20f, 20f, N, 28f, F, "GymFloor");
            Under(-20f, 20f, N, 28f, F);
            Railing(V(-19.8f, F, 28f), V(19.8f, F, 28f));
            foreach (float x in new[] { -13f, -6.5f, 6.5f, 13f }) Round("Pillar", V(x, F * 0.5f, 27.7f), 0.2f, F - 0.25f, "PaintWhite");
            // The court runs from side to side; benches rise up along the balcony's shadow.
            foreach (int s in new[] { -1, 1 })
            {
                Prop("Hoop", V(s * 14.6f, 3.05f, 37f), s < 0 ? 90 : -90, false);
                Box("HoopArm", V(s * 15.9f - 0.08f, 3.5f, 36.4f), V(s * 15.9f + 0.08f, 9.6f, 36.6f), "Metal", false);
                Box("HoopArm", V(s * 15.9f - 0.08f, 3.5f, 37.4f), V(s * 15.9f + 0.08f, 9.6f, 37.6f), "Metal", false);
                Box("HoopBoard", V(s * 15.05f - 0.04f, 2.85f, 36.1f), V(s * 15.05f + 0.04f, 3.9f, 37.9f), "PaintWhite", false);
                Deco("CourtLine", V(s * 12f, 0.012f, 37f), V(0.07f, 0.01f, 5f), "LineWhite");
                foreach (float z in new[] { 34.5f, 39.5f }) Deco("CourtLine", V(s * 14.2f, 0.012f, z), V(4.4f, 0.01f, 0.07f), "LineWhite");
                Deco("CourtLine", V(s * 16.4f, 0.012f, 37f), V(0.07f, 0.01f, 15f), "LineWhite");
                Deco("CourtLine", V(0, 0.012f, 37f + s * 7.5f), V(32.8f, 0.01f, 0.07f), "LineWhite");
            }
            Deco("CourtLine", V(0, 0.012f, 37f), V(0.07f, 0.01f, 15f), "LineWhite");
            for (int i = 0; i < 16; i++) Deco("CourtRing", V(0, 0.012f, 37f) + Quaternion.Euler(0, i * 22.5f, 0) * V(0, 0, 1.8f), V(0.74f, 0.01f, 0.07f), "LineWhite", i * 22.5f);
            for (int i = 0; i < 4; i++) foreach (var x in new[] { V(-19.8f, -4f, 0), V(4f, 16.8f, 0) }) Box("Bleacher", V(x.x, 0, 28.3f + i * 0.0f), V(x.y, 0.42f * (4 - i), 28.9f + i * 0.72f), i % 2 == 0 ? "Desk" : "Trim");
            // The stage, curtains half shut, a lone microphone.
            Box("Stage", V(-13f, 0, 46.4f), V(13f, 1.0f, Gym1), "GymFloor");
            Box("StageEdge", V(-13.1f, 0, 46.25f), V(13.1f, 0.94f, 46.4f), "Door");
            foreach (int s in new[] { -1, 1 })
            {
                Stairs(V(s * 15.6f, 0, 49f), V(s * 13f, 1f, 49f), 2.4f, "GymFloor");
                Box("StageWall", V(s < 0 ? -20f : 13f, 6f, 46.35f), V(s < 0 ? -13f : 20f, GymH, 46.65f), "Wall", false);
                for (int i = 0; i < 7; i++) Deco("Curtain", V(s * (12.4f - i * 0.86f), 3.6f, 47f + (i % 2) * 0.16f), V(0.9f, 5.2f, 0.16f), i % 2 == 0 ? "Banner" : "Red");
            }
            Box("StageTop", V(-13f, 6f, 46.35f), V(13f, GymH, 46.65f), "Wall", false);
            for (int i = 0; i < 15; i++) Deco("CurtainTop", V(-12.2f + i * 1.74f, 5.8f, 46.9f), V(1.7f, 0.9f, 0.2f), i % 2 == 0 ? "Banner" : "Red");
            Small(Make.Shape(PrimitiveType.Cylinder, Geo, "MicStand", V(0, 1.55f, 48.4f), V(0.035f, 0.55f, 0.035f), "Metal"));
            Small(Make.Shape(PrimitiveType.Sphere, Geo, "Mic", V(0, 2.14f, 48.4f), V(0.09f, 0.13f, 0.09f), "Gunmetal"));
            Prop("Piano", V(-9f, 1f, 50.4f), 160, true);
            Prop("Crate", V(11.6f, 1f, 51f), 15, true);
            Prop("Crate", V(10.9f, 1f, 50.6f), 48, true);
            Sign("WELCOME BACK", V(0, 7.6f, 46.3f), 180f, 1.2f, new Color(0.55f, 0.05f, 0.05f));
            // Things to climb.
            for (int i = 0; i < 6; i++) NoNav(Box("Rafter", V(-20f, 9.5f, 29f + i * 3.4f), V(20f, 9.8f, 29.3f + i * 3.4f), "Metal"));
            for (int i = 0; i < 4; i++) Box("Rope", V(-6.05f + i * 4f, 1.2f, 32.35f), V(-5.95f + i * 4f, 9.6f, 32.45f), "Rope", false);
            string[] col = { "Orange", "Blue", "Green", "Yellow" };
            for (int i = 0; i < 30; i++)
            {
                float y = 0.6f + (i % 10) * 0.78f, z = 40.4f + (i / 10) * 1.7f + (i % 2) * 0.7f;
                Box("Hold", V(19.55f, y, z), V(19.86f, y + 0.2f, z + 0.28f), col[i % 4], false);
            }
            foreach (float x in new[] { -5f, 1f }) Box("Mat", V(x, 0, 31.4f), V(x + 4f, 0.14f, 33.4f), "Mat");
            for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++) Deco("LightPanel", V(-11f + i * 11f, 9.4f, 33f + k * 8f), V(1.6f, 0.1f, 1.6f), "Light");
            Lamp(V(-9f, 7.6f, 38f), new Color(1f, 0.97f, 0.9f), 19f, 1f);
            Lamp(V(9f, 7.6f, 38f), new Color(1f, 0.97f, 0.9f), 19f, 1f);
            Lamp(V(0, 4.4f, 49f), new Color(1f, 0.4f, 0.3f), 9f, 1f);
        }

        // ---------------------------------------------------------------- stairs and cellar

        void EastStairs()
        {
            const float x1 = 36f, z0 = -12f;
            Slab("StairFloor", W, x1, z0, 4f, 0f, "Floor", 0.2f);
            Wall(false, x1, z0, 4f, 0f, Top, "Wall", H(-8f, 2.4f, 7.4f, 4.6f), H(0.5f, 2.4f, 7.4f, 4.6f));
            WindowAt(false, x1, -8f, 2.4f, 7.4f, 4.6f, 0f, -1);
            WindowAt(false, x1, 0.5f, 2.4f, 7.4f, 4.6f, 0f, -1);
            Wall(true, z0, W, x1, 0f, Top, "Wall");
            Wall(true, 4f, W, x1, 0f, Top, "Wall");
            NoNav(Box("Roof", V(W, Top, z0 - 0.2f), V(x1 + 0.2f, Top + 0.3f, 4.2f), "Ceiling"));
            Stairs(V(31.6f, 0, -0.8f), V(31.6f, F, -9.6f), 2.9f, "Sidewalk");
            Slab("Landing", W, x1, z0, -9.5f, F, "Floor");
            Slab("Gallery", 33.1f, x1, -9.5f, -3f, F, "Floor");
            Slab("Gallery", W, x1, -2.4f, 4f, F, "Floor");
            Slab("Gallery", 33.1f, x1, -3f, -2.4f, F, "Floor");
            Railing(V(33.1f, F, -9.4f), V(33.1f, F, -2.5f));
            Railing(V(W + 0.2f, F, -2.4f), V(33.1f, F, -2.4f));
            Lamp(V(33.6f, F + 2.6f, -4f), new Color(0.95f, 0.98f, 1f), 11f, 0.9f);
            Tube(V(33f, Top - 0.05f, -4f), 90f);
            Prop("Crate", V(35.3f, 0, 3.2f), 12, true);
            Prop("Barrel", V(35.2f, 0, -11.2f), 0, true);
        }

        void Cellar()
        {
            const float x0 = -34f, z0 = -14f, roof = -0.45f;
            // The way down: a narrow stairwell behind the wall at the end of the hallway.
            Slab("StairFloor", x0, -W, -0.6f, 4f, 0f, "Concrete", 0.2f);
            Stairs(V(-32f, 0, -0.6f), V(-32f, Down, -9.6f), 3.7f, "Concrete");
            Slab("CellarLanding", x0, -W, z0, -9.4f, Down, "Concrete");
            Wall(false, x0, z0, 4f, Down, 3.4f, "Concrete");
            Wall(true, 4f, x0, -W, -0.2f, 3.4f, "Concrete");
            Wall(true, z0, x0, -W, Down, 3.4f, "Concrete");
            NoNav(Box("StairRoof", V(x0 - 0.2f, 3.4f, z0 - 0.2f), V(-W, 3.7f, 4.2f), "Concrete"));
            Wall(false, -W, S, 4f, Down, -0.2f, "Concrete", H(-11.8f, 2.4f, 2.7f)); // all along the stairs too, or you fall in beside them
            Wall(false, -3.5f, S, -3f, Down, -0.2f, "Concrete");
            Wall(true, S, -W, -3.5f, Down, -0.2f, "Concrete");
            Wall(true, -3f, -W, -3.5f, Down, -0.2f, "Concrete");
            Slab("CellarFloor", -W, -3.5f, S, -3f, Down, "Concrete");
            Deco("CellarRoof", V(-16.75f, roof + 0.1f, -13.5f), V(26.5f, 0.2f, 21f), "Concrete");
            // Small rooms, so you never see what's coming.
            Wall(false, -20f, S, -3f, Down, roof, "Brick", H(-11.8f, 2.4f, 2.7f), H(-20.5f, 1.7f, 2.4f));
            Wall(true, -15.5f, -W, -20f, Down, roof, "Brick", H(-22.4f, 1.9f, 2.5f));
            Wall(true, -15.5f, -20f, -10.5f, Down, roof, "Brick", H(-13f, 2f, 2.5f));
            Wall(false, -10.5f, S, -8f, Down, roof, "Brick", H(-20f, 1.9f, 2.5f));
            Prop("Boiler", V(-14.6f, Down, -4.9f), 180, true);
            Prop("Boiler", V(-8f, Down, -4.9f), 180, true);
            Lamp(V(-11.2f, Down + 1.2f, -8.2f), new Color(1f, 0.42f, 0.14f), 10f, 1.7f);
            // Pipes under the ceiling everywhere.
            foreach (var p in new[] { new[] { V(-29.8f, roof - 0.35f, -10f), V(-3.7f, roof - 0.35f, -10f) }, new[] { V(-29.8f, roof - 0.6f, -13.4f), V(-3.7f, roof - 0.6f, -13.4f) }, new[] { V(-25f, roof - 0.3f, -23.8f), V(-25f, roof - 0.3f, -3.2f) }, new[] { V(-6f, roof - 0.5f, -23.8f), V(-6f, roof - 0.5f, -3.2f) } })
            {
                var d = p[1] - p[0];
                var pipe = Make.Shape(PrimitiveType.Cylinder, Geo, "Pipe", (p[0] + p[1]) * 0.5f, V(0.22f, d.magnitude * 0.5f, 0.22f), Mathf.Abs(d.x) > 1f ? "Copper" : "Rust", true);
                pipe.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d);
                NoNav(pipe);
            }
            // A cage. It's open.
            for (int i = 0; i < 17; i++) Box("Bar", V(-28.8f + i * 0.5f - 0.02f, Down, -18.52f), V(-28.8f + i * 0.5f + 0.02f, roof, -18.48f), "Gunmetal", false, i < 11 || i > 13).SetActive(i < 11 || i > 13);
            Deco("Mattress", V(-28.2f, Down + 0.09f, -22.4f), V(1.2f, 0.16f, 2.2f), "Sail", 4f);
            Deco("Stain", V(-28.1f, Down + 0.18f, -22.2f), V(0.6f, 0.012f, 0.9f), "Blood", 24f);
            for (int i = 0; i < 11; i++) for (int k = 0; k < 5; k++) Small(Deco("Tally", V(-29.83f, Down + 1.3f + i % 3 * 0.34f, -23.4f + i * 0.42f + k * 0.055f), V(0.012f, 0.22f, 0.014f), "PaintWhite")).transform.localRotation = Quaternion.Euler(k == 4 ? 62f : 0f, 0, 0);
            for (int i = 0; i < 5; i++) Prop(i % 2 == 0 ? "Crate" : "Barrel", V(-18.6f + i * 1.5f, Down, -22.9f + i % 2 * 0.7f), i * 31, true);
            Prop("Gurney", V(-6.6f, Down, -15.4f), 22, true);
            Prop("Skeleton", V(-4.6f, Down, -22.8f), -35, true);
            Trail(V(-9.6f, Down, -19.8f), V(-6.6f, Down, -14f), 0.6f);
            foreach (float z in new[] { -17f, -18.4f, -19.8f }) Prop("Bookcase", V(-11.1f, Down, z - 3f), -90, true);
            Sign("HE LIVES HERE", V(-15.5f, Down + 1.9f, -15.32f), 0f, 0.5f, new Color(0.45f, 0.03f, 0.03f));
            Lamp(V(-32f, 2.6f, 2f), new Color(1f, 0.85f, 0.6f), 8f, 0.9f);
            Lamp(V(-25f, Down + 3f, -11.5f), new Color(1f, 0.8f, 0.5f), 9f, 0.8f);
            Lamp(V(-15f, Down + 3f, -20f), new Color(1f, 0.8f, 0.5f), 8f, 0.7f);
            foreach (var p in new[] { V(-25f, roof - 0.5f, -11.5f), V(-15f, roof - 0.5f, -20f), V(-32f, 2.9f, 2f) }) Small(Make.Shape(PrimitiveType.Sphere, Geo, "Bulb", p, Vector3.one * 0.16f, "Light"));
        }

        void Outside()
        {
            // Grass, with a hole where the stairs to the cellar go down.
            foreach (var g in new[] { new Vector4(-90, -34.2f, -80, 100), new Vector4(-30, 90, -80, 100), new Vector4(-34.2f, -30, -80, -14.2f), new Vector4(-34.2f, -30, 4, 100) })
                NoNav(Box("Lawn", V(g.x, -0.42f, g.z), V(g.y, -0.21f, g.w), "Grass"));
            Fence(-88, 88, -78, 98, -1, 60);
            Box("Path", V(-2.4f, -0.21f, -62f), V(2.4f, -0.17f, Front - 0.2f), "Sidewalk");
            Box("Street", V(-90, -0.21f, -72f), V(90, -0.18f, -62f), "Asphalt");
            for (int i = 0; i < 12; i++) Deco("StreetLine", V(-60f + i * 11f, -0.17f, -67f), V(4f, 0.01f, 0.16f), "LineWhite");
            for (int i = 0; i < 18; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                Prop("Tree", V(side * (W + 14f + (i * 7 % 5) * 2.4f), -0.2f, -52f + i * 7f), i * 37, false);
            }
            foreach (float x in new[] { -17f, 17f, -24f, 24f }) Prop("Tree", V(x, -0.2f, -46f + Mathf.Abs(x) % 5), x * 9f, false);
            Prop("Car", V(-12f, -0.2f, -58f), 84, false, null, "Paint", new Color(0.9f, 0.7f, 0.1f));
            foreach (float x in new[] { -8f, 8f }) Prop("LampPost", V(x, -0.2f, -52f), x < 0 ? 90 : -90, false);
            Round("FlagPole", V(-6f, 4f, -48f), 0.06f, 8.6f, "Metal", false);
            Deco("Flag", V(-5.2f, 7.4f, -48f), V(1.5f, 0.9f, 0.02f), "Banner");
        }
    }
}
