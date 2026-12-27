using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace Boscis
{
    /// <summary>What the levels of the Backrooms share: walls with round arches, mazes cut out of a grid, and lights that buzz.</summary>
    public abstract class LevelMap : GameMap
    {
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected void Air(string id, Color sky, Color ambient, Color fog, float from, float to, float sun = 0.22f)
        {
            Id = id;
            Indoors = true;
            Clouds = 0f;
            Sky = sky;
            Ambient = ambient;
            SunIntensity = sun;
            SunColor = Color.Lerp(ambient, Color.white, 0.5f);
            Fog = true;
            FogColor = fog;
            FogStart = from;
            FogEnd = to;
        }

        /// <summary>A thick wall with round arches in it: (where the middle is, how wide, how high up it starts to bend). Along X at a z, or along Z at an x.</summary>
        protected void ArchWall(bool alongX, float at, float from, float to, float low, float high, float thick, string mat, params Vector3[] arches)
        {
            var cuts = new List<Vector3>(arches);
            cuts.Sort((a, b) => a.x.CompareTo(b.x));
            System.Func<float, float, float, Vector3> p = (u, y, d) => alongX ? V(u, y, at + d) : V(at + d, y, u);
            float t = thick * 0.5f, cur = from;
            foreach (var c in cuts)
            {
                float r = c.y * 0.5f, a = c.x - r, b = c.x + r;
                if (a > cur + 0.01f) Box("Wall", p(cur, low, -t), p(a, high, t), mat, false);
                cur = b;
                const int n = 12;
                var v = new List<Vector3>();
                var k = new List<int>();
                System.Action<Vector3, Vector3, Vector3, Vector3> quad = (q0, q1, q2, q3) =>
                {
                    int i = v.Count;
                    v.Add(q0); v.Add(q1); v.Add(q2); v.Add(q3);
                    // Turning a wall round its corner turns it inside out.
                    k.AddRange(alongX ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
                };
                for (int i = 0; i < n; i++)
                {
                    float w0 = Mathf.PI * (1f - i / (float)n), w1 = Mathf.PI * (1f - (i + 1f) / n);
                    float x0 = c.x + Mathf.Cos(w0) * r, x1 = c.x + Mathf.Cos(w1) * r, y0 = c.z + Mathf.Sin(w0) * r, y1 = c.z + Mathf.Sin(w1) * r;
                    quad(p(x0, y0, -t), p(x0, high, -t), p(x1, high, -t), p(x1, y1, -t));
                    quad(p(x1, y1, t), p(x1, high, t), p(x0, high, t), p(x0, y0, t));
                    quad(p(x0, y0, t), p(x0, y0, -t), p(x1, y1, -t), p(x1, y1, t));
                }
                NoNav(Piece("Arch", v, k, mat));
            }
            if (to > cur + 0.01f) Box("Wall", p(cur, low, -t), p(to, high, t), mat, false);
        }

        /// <summary>Corridors cut out of solid rock: odd squares are rooms of the maze, everything can be reached, and a few extra holes make it go round.</summary>
        protected static bool[,] Maze(int n, Rng rng, int loops)
        {
            var open = new bool[n, n];
            var stack = new Stack<Vector2Int>();
            stack.Push(new Vector2Int(1, 1));
            open[1, 1] = true;
            var ways = new[] { new Vector2Int(2, 0), new Vector2Int(-2, 0), new Vector2Int(0, 2), new Vector2Int(0, -2) };
            while (stack.Count > 0)
            {
                var c = stack.Peek();
                int first = rng.Next(4);
                bool dug = false;
                for (int i = 0; i < 4 && !dug; i++)
                {
                    var w = ways[(first + i) % 4];
                    int x = c.x + w.x, y = c.y + w.y;
                    if (x < 1 || y < 1 || x >= n - 1 || y >= n - 1 || open[x, y]) continue;
                    open[x, y] = open[c.x + w.x / 2, c.y + w.y / 2] = true;
                    stack.Push(new Vector2Int(x, y));
                    dug = true;
                }
                if (!dug) stack.Pop();
            }
            for (int i = 0; i < loops; i++)
            {
                int x = 1 + rng.Next(n - 2), y = 1 + rng.Next(n - 2);
                if ((x + y) % 2 == 1) open[x, y] = true;
            }
            return open;
        }

        /// <summary>The rock between the corridors, in as few blocks as it takes.</summary>
        protected void Rock(bool[,] open, float cell, float high, System.Func<int, int, string> mat)
        {
            int n = open.GetLength(0);
            float half = n * cell * 0.5f;
            var used = new bool[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    if (open[i, j] || used[i, j]) continue;
                    string m = mat(i, j);
                    int w = 1, d = 1;
                    while (i + w < n && w < 6 && !open[i + w, j] && !used[i + w, j] && mat(i + w, j) == m) w++;
                    if (w == 1) while (j + d < n && d < 6 && !open[i, j + d] && !used[i, j + d] && mat(i, j + d) == m) d++;
                    for (int a = 0; a < w; a++) for (int b = 0; b < d; b++) used[i + a, j + b] = true;
                    Box("Rock", V(i * cell - half, 0, j * cell - half), V((i + w) * cell - half, high, (j + d) * cell - half), m, false);
                }
        }

        protected void Tube(Vector3 a, Vector3 b, float radius, string mat, bool hard = false)
        {
            var go = Make.Shape(PrimitiveType.Cylinder, Geo, "Pipe", (a + b) * 0.5f, new Vector3(radius * 2, (b - a).magnitude * 0.5f, radius * 2), mat, hard);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            if (hard) NoNav(go);
        }
    }

    /// <summary>
    /// Level 0. Yellow rooms for ever: a maze with a hall full of pillars in it, a corner where the lights are gone, a field of little walls that lead nowhere,
    /// and a wall that isn't there.
    /// </summary>
    public class BackroomsMap : LevelMap
    {
        const int Cells = 16;
        const float Cell = 6f, H = 3.2f, Half = Cells * Cell * 0.5f;

        static char Kind(int i, int j)
        {
            if (i >= 9 && i <= 13 && j >= 2 && j <= 5) return 'P';  // pillars
            if (i >= 1 && i <= 4 && j >= 10 && j <= 14) return 'D'; // dark
            if (i >= 9 && i <= 12 && j >= 10 && j <= 13) return 'N'; // little walls
            return '.';
        }

        protected override void BuildGeometry()
        {
            Air("backrooms", new Color(0.55f, 0.5f, 0.3f), new Color(0.60f, 0.56f, 0.36f), new Color(0.62f, 0.57f, 0.33f), 7f, 40f, 0.25f);
            SunColor = new Color(1f, 0.95f, 0.7f);
            Box("Carpet", V(-Half, -0.2f, -Half), V(Half, 0f, Half), "Carpet");
            NoNav(Box("Ceiling", V(-Half, H, -Half), V(Half, H + 0.2f, Half), "BRCeiling"));
            foreach (int s in new[] { -1, 1 })
            {
                WallX("Outer", s * Half, -Half, Half, H, "Wallpaper"); Skirting(true, s * Half, -Half, Half, 999f);
                WallZ("Outer", s * Half, -Half, Half, H, "Wallpaper"); Skirting(false, s * Half, -Half, Half, 999f);
            }
            var rng = new Rng(1337);
            var blocked = new HashSet<int>();
            for (int i = 0; i < Cells; i++)
            for (int j = 0; j < Cells; j++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                char k = Kind(i, j);
                bool dark = k == 'D';
                string wall = dark ? "WallpaperOld" : "Wallpaper";
                // A wall on the east and the north side of a cell, with a way through. Not inside the big rooms.
                if (i < Cells - 1 && rng.NextDouble() < 0.55 && !(k != '.' && k != 'D' && Kind(i + 1, j) == k))
                {
                    float door = z + Cell * (0.25f + (float)rng.NextDouble() * 0.5f), wide = rng.Next(4) == 0 ? 3f : 1.6f;
                    WallZ("Wall", x + Cell, z, z + Cell, H, wall, V(door, wide, 2.3f + (float)rng.NextDouble() * 0.5f));
                    Skirting(false, x + Cell, z, z + Cell, door, wide);
                }
                if (j < Cells - 1 && rng.NextDouble() < 0.55 && !(k != '.' && k != 'D' && Kind(i, j + 1) == k))
                {
                    float door = x + Cell * (0.25f + (float)rng.NextDouble() * 0.5f), wide = rng.Next(4) == 0 ? 3f : 1.6f;
                    WallX("Wall", z + Cell, x, x + Cell, H, wall, V(door, wide, 2.3f + (float)rng.NextDouble() * 0.5f));
                    Skirting(true, z + Cell, x, x + Cell, door, wide);
                }
                if (k == 'P')
                {
                    blocked.Add(i * Cells + j);
                    for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) Pillar(x + 1.5f + a * 3f, z + 1.5f + b * 3f, 0.32f, "Wallpaper");
                }
                else if (k == 'N')
                {
                    // Short walls that stop for no reason.
                    blocked.Add(i * Cells + j);
                    for (int a = 0; a < 3; a++)
                    {
                        float u = x + 0.9f + a * 2.1f, w = z + 1.2f + (float)rng.NextDouble() * 3.2f, l = 0.7f + (float)rng.NextDouble() * 0.9f, h = rng.Next(3) == 0 ? 1.5f : H;
                        if (rng.Next(2) == 0) Box("Stub", V(u - 0.12f, 0, w - l), V(u + 0.12f, h, w + l), "Wallpaper", false);
                        else Box("Stub", V(u - l * 0.6f, 0, w - 0.12f), V(u + l * 0.6f, h, w + 0.12f), "Wallpaper", false);
                    }
                }
                else if (rng.NextDouble() < 0.2 && i + j > 0 && blocked.Add(i * Cells + j)) Pillar(x + Cell / 2, z + Cell / 2, 0.35f, wall);
                double light = rng.NextDouble();
                if (!dark && light < 0.78) LightPanel(V(x + Cell / 2, H - 0.03f, z + Cell / 2), V(1.2f, 0.04f, 0.6f), new Color(1f, 0.97f, 0.8f));
                else if (dark || light < 0.9) Deco("DeadPanel", V(x + Cell / 2, H - 0.03f, z + Cell / 2), V(1.2f, 0.04f, 0.6f), "HullDark");
                if (dark) foreach (int s in new[] { 0, 1 }) Deco("Damp", V(x + 1.5f + s * 3f, 0.012f, z + 2f + s * 2f), V(2.2f, 0.01f, 1.7f), "Shadow");
                if (rng.NextDouble() < 0.10) Deco("Stain", V(x + (float)rng.NextDouble() * Cell, 0.012f, z + (float)rng.NextDouble() * Cell), V(1.2f, 0.01f, 0.8f), "Dirt");
            }
            Lamp(V(-Half + Cell / 2, H - 0.4f, -Half + Cell / 2), new Color(1f, 0.95f, 0.7f), 10f, 0.8f);
            for (int i = 0; i < 3; i++) Lamp(V(-Half + (10.5f + i * 1.5f) * Cell, H - 0.4f, -Half + (4f + i % 2) * Cell), new Color(1f, 0.95f, 0.7f), 11f, 0.6f);

            float ex = Half - Cell / 2, ez = Half - 0.17f;
            Deco("ExitDoor", V(ex, 1.1f, ez), V(1.2f, 2.2f, 0.06f), "Metal");
            Deco("ExitSign", V(ex, 2.55f, ez), V(0.8f, 0.28f, 0.05f), "ButtonOn");
            Exit = new Pose(V(ex, 0, ez - 0.6f), Quaternion.identity);
            Spawn = new Pose(V(-Half + Cell / 2, 0, -Half + Cell / 2), Quaternion.identity);
            blocked.Add(Cells - 1);
            NotThere();

            var free = new List<Vector3>();
            for (int i = 0; i < Cells; i++)
            for (int j = 0; j < Cells; j++)
                if (!blocked.Contains(i * Cells + j) && i + j > 1) free.Add(V(-Half + Cell / 2 + i * Cell, 0f, -Half + Cell / 2 + j * Cell));
            System.Func<int, Vector3> take = k => { var p = free[k % free.Count]; free.RemoveAt(k % free.Count); return p; };
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(take(k * 13 + 3));
            for (int k = 0; k < 5; k++) HillSpots.Add(take(k * 29 + 11));
            MonsterSpawns.Add(take(free.Count / 2));
            MonsterSpawns.Add(take(free.Count - 14));
            MonsterSpawns.Add(take(free.Count / 3));
            for (int k = 0; k < 10; k++) ItemSpots.Add(take(rng.Next(free.Count)) + Vector3.up * 0.05f);
            // Things somebody left. The dummies always look your way when you come in.
            string[] left = { "Mannequin", "OldTv", "Couch", "Mannequin", "Bookcase", "OldTv", "ClothesRack", "Mannequin", "Vending", "Couch", "Mannequin", "OldTv", "Bookcase", "Mannequin", "Couch", "OldTv" };
            for (int k = 0; k < left.Length && free.Count > 6; k++)
            {
                var p = take(k * 17 + 5) + V(k % 2 == 0 ? 1.1f : -1.1f, 0, k % 3 == 0 ? 1.2f : -1.2f);
                bool cloth = left[k] == "Mannequin" || left[k] == "Couch";
                NoNav(Prop(left[k], p, Mathf.Atan2(Spawn.position.x - p.x, Spawn.position.z - p.z) * Mathf.Rad2Deg + (k % 4) * 9f, true, null, cloth ? "Paint" : null, cloth ? new Color(0.36f, 0.3f, 0.14f) : (Color?)null));
                if (left[k] == "OldTv") Lamp(p + V(0, 0.5f, 0), new Color(0.6f, 0.8f, 1f), 4f, 1.2f);
            }
        }

        /// <summary>In the corner with the most wallpaper: a wall you can walk through. There's a chair behind it, facing the wall.</summary>
        void NotThere()
        {
            float x1 = Half - 0.15f, x0 = x1 - 3f, z0 = -Half + 0.15f, z1 = z0 + 2.6f;
            Box("Closet", V(x0 - 0.2f, 0, z0), V(x0, H, z1), "Wallpaper", false);
            Deco("NotThere", V((x0 + x1) * 0.5f, H * 0.5f, z1), V(x1 - x0 + 0.1f, H, 0.12f), "Wallpaper");
            Prop("Stool", V((x0 + x1) * 0.5f, 0, z0 + 0.7f), 0f);
            Prop("Banana", V((x0 + x1) * 0.5f, 0.52f, z0 + 0.7f), 40f, false);
            Sign("you can stay here", V((x0 + x1) * 0.5f, 1.5f, z0 + 0.02f), 0f, 0.11f, new Color(0.25f, 0.18f, 0.08f));
            Lamp(V((x0 + x1) * 0.5f, 2.2f, z0 + 1.2f), new Color(1f, 0.8f, 0.4f), 4f, 0.8f);
        }

        void Pillar(float x, float z, float r, string mat) => Box("Pillar", V(x - r, 0, z - r), V(x + r, H, z + r), mat, false);

        void Skirting(bool alongX, float at, float from, float to, float door, float wide = 1.6f)
        {
            float a = Mathf.Min(door - wide * 0.5f, to), b = door + wide * 0.5f;
            for (int part = 0; part < 2; part++)
            {
                float u = part == 0 ? from : b, w = part == 0 ? a : to;
                if (w - u < 0.05f || u > to) continue;
                Deco("Skirt", alongX ? V((u + w) / 2f, 0.07f, at) : V(at, 0.07f, (u + w) / 2f), alongX ? V(w - u, 0.14f, 0.34f) : V(0.34f, 0.14f, w - u), "Desk");
            }
        }
    }

    /// <summary>
    /// The pools: white tiles, warm water, round arches, and nobody. Every room is a bit different: a basin with steps, a dry floor with columns, water over your ankles.
    /// Quiet, so whatever lives here hears you.
    /// </summary>
    public class PoolroomsMap : LevelMap
    {
        const int N = 6;
        const float R = 13f, Half = N * R * 0.5f, T = 0.8f, Deep = -0.75f, Level = -0.22f;
        // B a basin, D dry with columns, S shallow all over, H high with a skylight and a basin, I an island in the water.
        static readonly string[] Plan =
        {
            "DBSDBD",
            "SHHBDS",
            "BHHDIB",
            "DSBDSD",
            "BIDBHD",
            "DBSDBD",
        };
        static char Room(int i, int j) => i < 0 || j < 0 || i >= N || j >= N ? '#' : Plan[j][i];
        static float High(char k) => k == 'H' ? 8.4f : k == 'I' ? 5.6f : 4.2f;

        protected override void BuildGeometry()
        {
            Air("backrooms_pool", new Color(0.72f, 0.90f, 0.92f), new Color(0.80f, 0.88f, 0.88f), new Color(0.74f, 0.88f, 0.88f), 14f, 62f, 0.3f);
            SunColor = new Color(0.95f, 1f, 1f);
            const float top = 8.4f;
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++) Pool(i, j, Room(i, j));
            // Walls. A big hall of four rooms has none inside.
            for (int j = 0; j < N; j++)
                for (int i = -1; i < N; i++)
                {
                    float at = -Half + (i + 1) * R, a = -Half + j * R;
                    char l = Room(i, j), r = Room(i + 1, j);
                    if (l == 'H' && r == 'H' && j < 4) continue;
                    if (l == '#' || r == '#') { ArchWall(false, at, a, a + R, Deep - 0.2f, top, T, "PoolTile"); continue; }
                    ArchWall(false, at, a, a + R, Deep - 0.2f, top, T, "PoolTile", Ways(i, j, a));
                    Sill(false, at, a, i, j);
                }
            for (int i = 0; i < N; i++)
                for (int j = -1; j < N; j++)
                {
                    float at = -Half + (j + 1) * R, a = -Half + i * R;
                    char l = Room(i, j), r = Room(i, j + 1);
                    if (l == 'H' && r == 'H' && i < 4) continue;
                    if (l == '#' || r == '#') { ArchWall(true, at, a, a + R, Deep - 0.2f, top, T, "PoolTile"); continue; }
                    ArchWall(true, at, a, a + R, Deep - 0.2f, top, T, "PoolTile", Ways(j + 7, i, a));
                    Sill(true, at, a, j + 7, i);
                }
            Spawn = new Pose(Mid(0, 0) + V(0, 0, -4.4f), Quaternion.identity);
            Exit = new Pose(Mid(N - 1, N - 1), Quaternion.identity);
            // By the wall next to a corner: always dry there.
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(Mid(k * 5 % N, k * 7 % 6) + V(k % 2 == 0 ? -4.9f : 4.9f, 0, k % 3 == 0 ? 4.9f : -4.9f));
            foreach (var c in new[] { V(3, 0, 0), V(0, 0, 3), V(3, 0, 3), V(2, 0, 4), V(5, 0, 5) }) HillSpots.Add(Mid((int)c.x, (int)c.z) + V(0, 0, 0));
            MonsterSpawns.Add(Mid(3, 3) + V(0, 0, 0)); MonsterSpawns.Add(Mid(5, 4)); MonsterSpawns.Add(Mid(0, 3));
            for (int k = 0; k < 9; k++) ItemSpots.Add(Mid(k * 2 % N, (k * 5 + 1) % N) + V(4.9f, 0.05f, 4.9f));
        }

        static Vector3 Mid(int i, int j) => V(-Half + (i + 0.5f) * R, 0, -Half + (j + 0.5f) * R);

        /// <summary>One wide arch, two narrow ones, or a big one that starts at the floor.</summary>
        static Vector3[] Ways(int i, int j, float a)
        {
            switch ((i * 5 + j * 3) % 4)
            {
                case 0: return new[] { V(a + R * 0.5f, 3.2f, 1.7f) };
                case 1: return new[] { V(a + R * 0.26f, 2f, 1.9f), V(a + R * 0.74f, 2f, 1.9f) };
                case 2: return new[] { V(a + R * 0.5f, 5f, 0.9f) };
                default: return new[] { V(a + R * 0.2f, 1.8f, 1.8f), V(a + R * 0.5f, 1.8f, 1.8f), V(a + R * 0.8f, 1.8f, 1.8f) };
            }
        }

        /// <summary>The floor in the doorways: the wall goes down to the bottom of the basins.</summary>
        void Sill(bool alongX, float at, float a, int i, int j)
        {
            foreach (var w in Ways(i, j, a))
                Box("Sill", alongX ? V(w.x - w.y * 0.5f, -0.4f, at - T * 0.5f) : V(at - T * 0.5f, -0.4f, w.x - w.y * 0.5f), alongX ? V(w.x + w.y * 0.5f, 0, at + T * 0.5f) : V(at + T * 0.5f, 0, w.x + w.y * 0.5f), "PoolTile");
        }

        void Pool(int i, int j, char k)
        {
            Vector3 c = Mid(i, j);
            float h = R * 0.5f - T * 0.5f, high = High(k), rim = k == 'I' ? 1.7f : 2.4f;
            string wet = (i + j) % 3 == 0 ? "PoolAqua" : "PoolTile";
            System.Action<float, float, float, float, float, string> floor = (x0, z0, x1, z1, y, mat) => Box("Floor", c + V(x0, y - 0.3f, z0), c + V(x1, y, z1), mat);
            switch (k)
            {
                case 'D':
                    floor(-h, -h, h, h, 0f, "PoolTile");
                    foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) Column(c + V(s * 2.9f, 0, t * 2.9f), 0f, high, 0.42f);
                    if ((i * 3 + j) % 4 == 1) { Box("Bench", c + V(-1.5f, 0, -0.5f), c + V(1.5f, 0.45f, 0.5f), "PoolAqua"); }
                    break;
                case 'S':
                    // Water over your ankles, wall to wall, with a step in every doorway.
                    floor(-h, -h, h, h, -0.32f, wet);
                    Water(c, h, h, -0.12f);
                    for (int n = 0; n < 5; n++) Column(c + Quaternion.Euler(0, n * 72f + i * 20f, 0) * V(0, -0.32f, 3.4f), -0.32f, high, 0.3f);
                    break;
                default:
                    // A rim to walk on, and steps down into the water on two sides.
                    floor(-h, -h, h, -h + rim, 0f, "PoolTile"); floor(-h, h - rim, h, h, 0f, "PoolTile");
                    floor(-h, -h + rim, -h + rim, h - rim, 0f, "PoolTile"); floor(h - rim, -h + rim, h, h - rim, 0f, "PoolTile");
                    float w = h - rim;
                    floor(-w - 0.05f, -w - 0.05f, w + 0.05f, w + 0.05f, Deep, wet);
                    // The sides of the basin.
                    foreach (int s in new[] { -1, 1 })
                    {
                        NoNav(Box("Side", c + V(s * (w + 0.06f) - 0.08f, Deep, -w), c + V(s * (w + 0.06f) + 0.08f, -0.01f, w), wet, false));
                        NoNav(Box("Side", c + V(-w, Deep, s * (w + 0.06f) - 0.08f), c + V(w, -0.01f, s * (w + 0.06f) + 0.08f), wet, false));
                        for (int n = 0; n < 4; n++) Box("Step", c + V(-1.4f, Deep, s * (w - n * 0.34f) - 0.17f), c + V(1.4f, -0.15f * (n + 1), s * (w - n * 0.34f) + 0.17f), "PoolTile");
                        // Down into the basin with your eyes shut: bots like a slope better than steps.
                        Tube(c + V(s * 1.5f, 0.75f, -w + 0.1f), c + V(s * 1.5f, 0.75f, -w - 0.9f), 0.025f, "Chrome");
                        Tube(c + V(s * 1.5f, 0.75f, -w - 0.9f), c + V(s * 1.5f, 0f, -w - 0.9f), 0.025f, "Chrome");
                        Tube(c + V(s * 1.5f, 0.75f, -w + 0.1f), c + V(s * 1.5f, -0.5f, -w + 1.1f), 0.025f, "Chrome");
                    }
                    Water(c, w, w, Level);
                    if (k == 'I') { Round("Island", c + V(0, (Deep + 0.05f) * 0.5f, 0), 1.7f, 0.05f - Deep, "PoolTile", true, true); Column(c + V(0, 0, 0), 0f, high, 0.5f); }
                    if (k == 'H') foreach (int s in new[] { -1, 1 }) Column(c + V(s * (h - 0.9f), 0, s * (h - 0.9f)), 0f, high, 0.55f);
                    break;
            }
            // The ceiling, and in the high rooms a round hole with daylight in it that isn't daylight.
            NoNav(Box("Ceiling", c + V(-R * 0.5f, high, -R * 0.5f), c + V(R * 0.5f, high + 0.3f, R * 0.5f), "PoolTile"));
            if (k == 'H') { Make.Shape(PrimitiveType.Cylinder, Geo, "Skylight", c + V(0, high - 0.01f, 0), V(5f, 0.02f, 5f), "Light"); Lamp(c + V(0, high - 2f, 0), new Color(0.9f, 1f, 1f), 17f, 2.2f); }
            else
            {
                foreach (int s in new[] { -1, 1 }) Deco("Panel", c + V(s * 2.6f, high - 0.02f, 0), V(0.5f, 0.04f, 3.4f), "Light");
                Lamp(c + V(0, high - 1.2f, 0), new Color(0.88f, 1f, 0.98f), 12.5f, 1.5f);
            }
        }

        void Water(Vector3 c, float x, float z, float y) => Box("Water", c + V(-x, y - 0.03f, -z), c + V(x, y, z), "WaterPool", false, false);

        void Column(Vector3 at, float from, float to, float r)
        {
            Vector3 p = V(at.x, 0, at.z);
            Round("Column", p + V(0, (from + to) * 0.5f, 0), r, to - from, "PoolTile");
            Round("Foot", p + V(0, from + 0.09f, 0), r + 0.12f, 0.18f, "PoolAqua");
        }
    }

    /// <summary>Pipe Dreams: hot, narrow, and it never stops humming. Concrete corridors full of pipes, with boiler rooms where they come together.</summary>
    public class PipesMap : LevelMap
    {
        const int N = 31;
        const float Cell = 2.9f, H = 2.7f, Half = N * Cell * 0.5f;
        static readonly Vector2Int[] Boilers = { new Vector2Int(7, 7), new Vector2Int(23, 7), new Vector2Int(15, 15), new Vector2Int(7, 23), new Vector2Int(23, 23) };

        protected override void BuildGeometry()
        {
            Air("backrooms_pipes", new Color(0.10f, 0.07f, 0.05f), new Color(0.42f, 0.35f, 0.28f), new Color(0.17f, 0.11f, 0.07f), 4f, 27f, 0.12f);
            var rng = new Rng(77);
            var open = Maze(N, rng, 90);
            foreach (var b in Boilers) for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) open[b.x + i, b.y + j] = true;
            Rock(open, Cell, H, (i, j) => (i / 7 + j / 7) % 3 == 1 ? "PipeBrick" : "PipeWall");
            Box("Floor", V(-Half, -0.2f, -Half), V(Half, 0, Half), "PipeFloor");
            NoNav(Box("Ceiling", V(-Half, H, -Half), V(Half, H + 0.2f, Half), "PipeWall"));

            // Along every long corridor: a few pipes under the ceiling, one low on the wall, brackets, now and then a wheel.
            for (int turn = 0; turn < 2; turn++)
                for (int j = 1; j < N - 1; j++)
                    for (int i = 1; i < N - 1; i++)
                    {
                        System.Func<int, bool> clear = k => turn == 0 ? open[k, j] : open[j, k];
                        if (!clear(i) || clear(i - 1)) continue;
                        int e = i;
                        while (e + 1 < N - 1 && clear(e + 1)) e++;
                        if (e - i >= 2) Run(turn == 0, i, e, j, rng);
                        i = e;
                    }
            int lamp = 0;
            for (int j = 1; j < N - 1; j++)
                for (int i = 1; i < N - 1; i++)
                {
                    if (!open[i, j] || (i * 7 + j * 11) % 9 != 0) continue;
                    Vector3 p = At(i, j);
                    Deco("Bulb", p + V(0, H - 0.12f, 0), V(0.16f, 0.12f, 0.16f), "BulbHot");
                    Deco("BulbCage", p + V(0, H - 0.04f, 0), V(0.26f, 0.06f, 0.26f), "HullDark");
                    if (lamp++ % 2 == 0) Lamp(p + V(0, H - 0.6f, 0), new Color(1f, 0.66f, 0.34f), 8f, 2.1f);
                }
            foreach (var b in Boilers)
            {
                Vector3 p = At(b.x, b.y);
                foreach (int s in new[] { -1, 1 })
                {
                    NoNav(Prop("Boiler", p + V(s * 3.4f, 0, 0), s > 0 ? -90f : 90f));
                    Tube(p + V(s * 3.4f, 1.5f, -6f), p + V(s * 3.4f, 1.5f, 6f), 0.17f, "PipeRed", true);
                }
                Lamp(p + V(0, 1.4f, 0), new Color(1f, 0.38f, 0.14f), 12f, 2.4f);
                Sign((System.Array.IndexOf(Boilers, b) + 1).ToString(), p + V(0, 2.2f, Cell * 2.5f - 0.03f), 180f, 0.5f, new Color(0.9f, 0.55f, 0.2f));
            }
            Spawn = new Pose(At(1, 1), Quaternion.identity);
            Exit = new Pose(At(N - 2, N - 2), Quaternion.identity);
            var free = new List<Vector3>();
            for (int j = 1; j < N - 1; j += 2) for (int i = 1; i < N - 1; i += 2) if (i + j > 4) free.Add(At(i, j));
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(free[(k * 19 + 4) % free.Count]);
            foreach (var b in Boilers) HillSpots.Add(At(b.x, b.y));
            MonsterSpawns.Add(At(15, 15)); MonsterSpawns.Add(At(23, 23)); MonsterSpawns.Add(At(7, 23));
            for (int k = 0; k < 10; k++) ItemSpots.Add(free[(k * 23 + 9) % free.Count] + Vector3.up * 0.05f);
        }

        /// <summary>Does this corridor run through a boiler room? Then there's no wall in the middle of it.</summary>
        static bool Hall(int from, int to, int row)
        {
            foreach (var b in Boilers) if (Mathf.Abs(b.x - row) <= 2 || Mathf.Abs(b.y - row) <= 2) return true;
            return false;
        }

        static Vector3 At(int i, int j) => V((i + 0.5f) * Cell - Half, 0, (j + 0.5f) * Cell - Half);

        void Run(bool alongX, int from, int to, int row, Rng rng)
        {
            float a = from * Cell - Half + 0.05f, b = (to + 1) * Cell - Half - 0.05f, mid = (row + 0.5f) * Cell - Half;
            System.Func<float, float, float, Vector3> p = (u, y, side) => alongX ? V(u, y, mid + side) : V(mid + side, y, u);
            string[] mats = { "PipeSteel", "Rust", "PipeRed", "PipeSteel", "PipeGreen", "Rust" };
            // The two directions run at different heights, so they pass each other.
            float lift = alongX ? 0f : -0.24f;
            int n = 2 + rng.Next(2);
            for (int k = 0; k < n; k++)
            {
                float side = (k - (n - 1) * 0.5f) * 0.42f + (rng.Next(3) - 1) * 0.22f, r = 0.06f + (float)rng.NextDouble() * 0.06f;
                Tube(p(a, H - 0.15f + lift, side), p(b, H - 0.15f + lift, side), r, mats[rng.Next(mats.Length)]);
            }
            for (float u = a + 1.2f; u < b; u += 4.2f) Deco("Bracket", p(u, H - 0.05f + lift * 0.5f, 0), alongX ? V(0.06f, 0.05f, 1.7f) : V(1.7f, 0.05f, 0.06f), "HullDark");
            if (rng.Next(2) == 0 && to - from > 3 && !Hall(from, to, row))
            {
                // Low on the wall, out of the way, but only where there is a wall: stop short of the corners.
                float wall = (rng.Next(2) * 2 - 1) * (Cell * 0.5f - 0.13f), u0 = Mathf.Lerp(a, b, 0.5f);
                Tube(p(u0, 0.02f, wall), p(u0, H - 0.3f, wall), 0.075f, "PipeRed");
                Deco("Wheel", p(u0, 1.15f, wall * 0.93f), alongX ? V(0.34f, 0.34f, 0.05f) : V(0.05f, 0.34f, 0.34f), "Red");
                Deco("Hub", p(u0, 1.15f, wall * 0.90f), V(0.09f, 0.09f, 0.09f), "Metal");
            }
        }
    }

    /// <summary>The party. Everybody's invited. Tables you can hide under, a ball pit, a dance floor, presents nobody opened, and it's always somebody's birthday.</summary>
    public class PartyLevelMap : LevelMap
    {
        const int N = 5;
        const float R = 14f, H = 4f, Half = N * R * 0.5f;
        // T tables, B ball pit, D dance floor, C the cake, G presents, S rows of chairs in front of a stage, M a maze of curtains.
        static readonly string[] Plan = { "GTBTG", "TDTMT", "MTCTB", "TBTDT", "GTSTG" };
        static readonly string[] Paper = { "PartyYellow", "PartyPink", "PartyBlue", "PartyMint" };
        static readonly string[] Bright = { "Red", "Yellow", "Blue", "Green", "PartyPink" };

        static Vector3 Mid(int i, int j) => V(-Half + (i + 0.5f) * R, 0, -Half + (j + 0.5f) * R);

        protected override void BuildGeometry()
        {
            Air("backrooms_party", new Color(0.62f, 0.50f, 0.40f), new Color(0.60f, 0.53f, 0.46f), new Color(0.58f, 0.44f, 0.34f), 9f, 44f, 0.22f);
            Box("Floor", V(-Half, -0.2f, -Half), V(Half, 0, Half), "PartyFloor");
            NoNav(Box("Ceiling", V(-Half, H, -Half), V(Half, H + 0.2f, Half), "BRCeiling"));
            var rng = new Rng(9);
            for (int k = 0; k <= N; k++)
                for (int m = 0; m < N; m++)
                {
                    float at = -Half + k * R, a = -Half + m * R;
                    bool edge = k == 0 || k == N;
                    var w1 = edge ? new Vector3[0] : new[] { V(a + R * (0.3f + 0.4f * (float)rng.NextDouble()), rng.Next(3) == 0 ? 4.6f : 1.9f, 2.6f) };
                    var w2 = edge ? new Vector3[0] : new[] { V(a + R * (0.3f + 0.4f * (float)rng.NextDouble()), rng.Next(3) == 0 ? 4.6f : 1.9f, 2.6f) };
                    WallZ("Wall", at, a, a + R, H, Paper[(k + m) % 4], w1);
                    WallX("Wall", at, a, a + R, H, Paper[(k * 3 + m + 1) % 4], w2);
                }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    Vector3 c = Mid(i, j);
                    Bunting(c, rng);
                    foreach (int s in new[] { -1, 1 }) Deco("Panel", c + V(s * 3.2f, H - 0.03f, 0), V(1.2f, 0.05f, 0.6f), "Light");
                    Lamp(c + V(0, H - 0.9f, 0), new Color(1f, 0.90f, 0.72f), 12.5f, 1.5f);
                    Fill(c, Plan[j][i], rng, i * 7 + j);
                    // Somebody drew a face on the wall. In every room.
                    float wall = R * 0.5f - 0.17f;
                    if ((i * 2 + j) % 3 != 1) Smile(c + V(-wall, 1.6f + 0.4f * (float)rng.NextDouble(), (float)rng.NextDouble() * 3f - 5.4f), 90f, 0.5f + (float)rng.NextDouble() * 0.5f);
                }
            Sign("HAPPY BIRTHDAY", Mid(2, 0) + V(0, 2.9f, -R * 0.5f + 0.18f), 0f, 0.5f, new Color(0.85f, 0.15f, 0.2f));
            Sign("everybody you know is here", Mid(2, 4) + V(0, 2.6f, R * 0.5f - 0.18f), 180f, 0.24f, new Color(0.25f, 0.12f, 0.1f));
            Spawn = new Pose(Mid(0, 0) + V(0, 0, -4f), Quaternion.identity);
            Exit = new Pose(Mid(4, 4), Quaternion.identity);
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(Mid(k * 3 % N, k * 2 % 5) + V(k % 2 == 0 ? -5.7f : 5.7f, 0, k % 3 == 0 ? -5.7f : 5.7f));
            foreach (var h in new[] { V(1, 0, 1), V(3, 0, 3), V(2, 0, 0), V(4, 0, 1), V(0, 0, 3) }) HillSpots.Add(Mid((int)h.x, (int)h.z) + V(0, 0, 5.4f));
            MonsterSpawns.Add(Mid(1, 1)); MonsterSpawns.Add(Mid(3, 3)); MonsterSpawns.Add(Mid(2, 4) + V(0, 0, 5.6f)); MonsterSpawns.Add(Mid(4, 2) + V(5.6f, 0, -5.6f));
            for (int k = 0; k < 9; k++) ItemSpots.Add(Mid(k * 2 % N, (k * 3 + 1) % N) + V(5.4f, 0.05f, -5.4f));
        }

        void Smile(Vector3 at, float yaw, float size)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            foreach (int s in new[] { -1, 1 }) Deco("Eye", at + q * V(s * 0.16f * size, 0.16f * size, 0), V(0.05f * size, 0.22f * size, 0.02f), "Black", yaw);
            for (int k = -4; k <= 4; k++) Deco("Grin", at + q * V(k * 0.075f * size, (-0.24f + k * k * 0.012f) * size, 0), V(0.085f * size, 0.045f * size, 0.02f), "Black", yaw);
        }

        /// <summary>Flags on a string from corner to corner, and balloons that got away.</summary>
        void Bunting(Vector3 c, Rng rng)
        {
            float w = R * 0.5f - 0.3f;
            for (int turn = 0; turn < 2; turn++)
                for (int k = 0; k < 16; k++)
                {
                    float t = (k + 0.5f) / 16f, u = Mathf.Lerp(-w, w, t), y = H - 0.35f - 0.7f * (1f - Mathf.Pow(2f * t - 1f, 2f));
                    Deco("Flag", c + V(u, y, turn == 0 ? u : -u), V(0.24f, 0.26f, 0.02f), Bright[(k + turn) % 5], turn == 0 ? -45f : 45f);
                }
            for (int k = 0; k < 6; k++)
            {
                var p = c + V((float)rng.NextDouble() * 11f - 5.5f, H - 0.26f, (float)rng.NextDouble() * 11f - 5.5f);
                Make.Shape(PrimitiveType.Sphere, Geo, "Balloon", p, V(0.36f, 0.44f, 0.36f), Bright[rng.Next(5)]);
                Deco("String", p + Vector3.down * 0.62f, V(0.012f, 0.8f, 0.012f), "White");
            }
        }

        /// <summary>A long table with a cloth on it. The cloth hangs down on the long sides, not all the way: there's room under there.</summary>
        void Table(Vector3 at, bool alongX, string cloth, Rng rng)
        {
            const float l = 1.9f, w = 0.7f, top = 1.08f;
            System.Func<float, float, float, Vector3> p = (u, y, v) => at + (alongX ? V(u, y, v) : V(v, y, u));
            System.Func<float, float, float, Vector3> s = (u, y, v) => alongX ? V(u, y, v) : V(v, y, u);
            BoxAt("Table", p(0, top - 0.03f, 0), s(l * 2, 0.06f, w * 2), 0f, cloth, false);
            foreach (int k in new[] { -1, 1 })
            {
                Deco("Cloth", p(0, top - 0.28f, k * (w + 0.012f)), s(l * 2 + 0.05f, 0.52f, 0.025f), cloth);
                foreach (int m in new[] { -1, 1 }) BoxAt("Leg", p(k * (l - 0.09f), top * 0.5f - 0.03f, m * (w - 0.08f)), V(0.07f, top - 0.06f, 0.07f), 0f, "HullDark", false);
            }
            for (int k = 0; k < 4; k++)
            {
                float u = -1.4f + k * 0.93f, v = (k % 2 * 2 - 1) * 0.36f;
                Make.Shape(PrimitiveType.Cylinder, Geo, "Plate", p(u, top + 0.01f, v), V(0.26f, 0.01f, 0.26f), "White");
                Make.Shape(PrimitiveType.Cylinder, Geo, "Cup", p(u + 0.24f, top + 0.05f, v * 0.7f), V(0.075f, 0.055f, 0.075f), Bright[rng.Next(5)]);
                if (rng.Next(2) == 0) Prop("HatParty", p(u - 0.22f, top + 0.05f, -v), rng.Next(360), false);
            }
        }

        void Cake(Vector3 at, float size, int tiers)
        {
            float y = at.y;
            for (int k = 0; k < tiers; k++)
            {
                float r = size * (1f - k * 0.27f), h = size * 0.5f;
                Round("Cake", V(at.x, y + h * 0.5f, at.z), r, h, k % 2 == 0 ? "PartyPink" : "White", size > 0.8f, true);
                Round("Icing", V(at.x, y + h, at.z), r * 1.04f, h * 0.18f, "White", false);
                y += h;
            }
            for (int k = 0; k < 7; k++)
            {
                Vector3 p = V(at.x, y, at.z) + Quaternion.Euler(0, k * 51.4f, 0) * V(0, 0, size * (1f - (tiers - 1) * 0.27f) * 0.7f);
                Deco("Candle", p + Vector3.up * size * 0.12f, V(size * 0.05f, size * 0.24f, size * 0.05f), Bright[k % 5]);
                Deco("Flame", p + Vector3.up * size * 0.28f, V(size * 0.045f, size * 0.08f, size * 0.045f), "BulbHot");
            }
        }

        void Present(Vector3 at, float s, float yaw, int k)
        {
            BoxAt("Present", at + Vector3.up * s * 0.5f, V(s, s, s), yaw, Bright[k % 5], false);
            Deco("Ribbon", at + Vector3.up * s * 0.5f, V(s * 1.02f, s * 1.02f, s * 0.16f), "White", yaw);
            Deco("Ribbon", at + Vector3.up * s * 0.5f, V(s * 0.16f, s * 1.02f, s * 1.02f), "White", yaw);
        }

        void Fill(Vector3 c, char kind, Rng rng, int seed)
        {
            switch (kind)
            {
                case 'T':
                    for (int k = 0; k < 4; k++) Table(c + V((k % 2 * 2 - 1) * 2.7f, 0, (k / 2 * 2 - 1) * 2.6f), seed % 2 == 0, Bright[(seed + k) % 5], rng);
                    Cake(c + V(2.7f, 1.08f, 2.6f), 0.24f, 2);
                    break;
                case 'B':
                    // A ball pit: a low wall, and more balls than anybody could count.
                    foreach (int s in new[] { -1, 1 })
                    {
                        Box("PitWall", c + V(s * 3.4f - 0.2f, 0, -3.6f), c + V(s * 3.4f + 0.2f, 0.5f, 3.6f), "PartyBlue", false);
                        Box("PitWall", c + V(-3.2f, 0, s * 3.4f - 0.2f), c + V(3.2f, 0.5f, s * 3.4f + 0.2f), "PartyPink", false);
                    }
                    for (int k = 0; k < 190; k++)
                    {
                        float a = k * 2.399f, r = 3.0f * Mathf.Sqrt((k + 0.5f) / 190f) * 1.06f;
                        Make.Shape(PrimitiveType.Sphere, Geo, "Ball", c + V(Mathf.Clamp(Mathf.Cos(a) * r, -3.1f, 3.1f), 0.12f + (float)rng.NextDouble() * 0.17f, Mathf.Clamp(Mathf.Sin(a) * r, -3.1f, 3.1f)), Vector3.one * 0.3f, Bright[k % 5]);
                    }
                    break;
                case 'D':
                    for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++)
                        Deco("Tile", c + V(-3.4f + i * 1.36f, 0.012f, -3.4f + j * 1.36f), V(1.3f, 0.02f, 1.3f), new[] { "NeonPink", "NeonBlue", "NeonGreen", "NeonPurple" }[(i * 3 + j * 5 + i * j) % 4]);
                    Make.Shape(PrimitiveType.Sphere, Geo, "Mirrorball", c + V(0, H - 0.8f, 0), Vector3.one * 0.8f, "Chrome");
                    foreach (int s in new[] { -1, 1 }) NoNav(BoxAt("Speaker", c + V(s * 4.8f, 0.9f, 4.8f), V(0.9f, 1.8f, 0.7f), s * -135f, "Black", false));
                    Lamp(c + V(0, 1.8f, 0), new Color(1f, 0.4f, 0.9f), 8f, 1.3f);
                    break;
                case 'C':
                    Cake(c, 2.3f, 3);
                    for (int k = 0; k < 8; k++) Prop("Stool", c + Quaternion.Euler(0, k * 45f, 0) * V(0, 0, 4.1f), k * 45f + 180f);
                    break;
                case 'G':
                    for (int k = 0; k < 11; k++)
                    {
                        float s = 0.45f + (float)rng.NextDouble() * 0.6f;
                        Present(c + V((float)rng.NextDouble() * 4.4f - 2.2f, 0, (float)rng.NextDouble() * 4.4f - 2.2f), s, rng.Next(90), k);
                    }
                    break;
                case 'S':
                    Box("Stage", c + V(-4.5f, 0, 2.2f), c + V(4.5f, 0.5f, 5.2f), "PartyFloor");
                    Deco("Curtain", c + V(0, 2f, 5.3f), V(9f, 4f, 0.08f), "Red");
                    for (int i = 0; i < 3; i++) for (int k = 0; k < 5; k++) Prop(i == 1 && k == 2 ? "Mannequin" : "Stool", c + V(-3f + k * 1.5f, 0, -0.4f - i * 1.4f), 0f);
                    break;
                default:
                    for (int k = 0; k < 7; k++)
                    {
                        bool x = k % 2 == 0;
                        Vector3 p = c + V(-3.9f + k * 1.3f, 1.35f, (k * 5 % 4 - 1.5f) * 1.6f);
                        NoNav(BoxAt("Streamers", p, x ? V(2.4f, 2.7f, 0.07f) : V(0.07f, 2.7f, 2.4f), 0f, Bright[(k + seed) % 5], false));
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// YOU CHEATED. One hallway, red, and it never ends (it goes round, but it's so long you'll never notice). Made for the mode of the same name (Modes/CheatedMode.cs).
    /// </summary>
    public class CheatedMap : LevelMap
    {
        public const float X = 105f, Z = 62f, Wide = 2.7f, H = 3.3f;
        /// <summary>How long one time round is.</summary>
        public const float Round_ = (X + Z) * 4f;

        /// <summary>The middle of the hallway after so many metres.</summary>
        public static Vector3 Along(float m)
        {
            m = Mathf.Repeat(m, Round_);
            if (m < 2 * X) return V(-X + m, 0, -Z);
            m -= 2 * X;
            if (m < 2 * Z) return V(X, 0, -Z + m);
            m -= 2 * Z;
            if (m < 2 * X) return V(X - m, 0, Z);
            return V(-X, 0, Z - (m - 2 * X));
        }

        /// <summary>How far along this place is.</summary>
        public static float Metres(Vector3 p)
        {
            float s = Mathf.Abs(p.z + Z), e = Mathf.Abs(p.x - X), n = Mathf.Abs(p.z - Z), w = Mathf.Abs(p.x + X), least = Mathf.Min(Mathf.Min(s, e), Mathf.Min(n, w));
            if (least == s) return Mathf.Clamp(p.x + X, 0, 2 * X);
            if (least == e) return 2 * X + Mathf.Clamp(p.z + Z, 0, 2 * Z);
            if (least == n) return 2 * X + 2 * Z + Mathf.Clamp(X - p.x, 0, 2 * X);
            return 4 * X + 2 * Z + Mathf.Clamp(Z - p.z, 0, 2 * Z - 0.01f);
        }

        protected override void BuildGeometry()
        {
            Air("backrooms_run", new Color(0.09f, 0.01f, 0.01f), new Color(0.30f, 0.10f, 0.09f), new Color(0.13f, 0.015f, 0.012f), 3f, 30f, 0.08f);
            foreach (int s in new[] { -1, 1 })
            {
                // Floor, ceiling, and the walls on both sides.
                Box("Floor", V(-X - Wide, -0.2f, s * Z - Wide), V(X + Wide, 0, s * Z + Wide), "RedCarpet");
                Box("Floor", V(s * X - Wide, -0.2f, -Z + Wide), V(s * X + Wide, 0, Z - Wide), "RedCarpet");
                NoNav(Box("Ceiling", V(-X - Wide, H, s * Z - Wide), V(X + Wide, H + 0.2f, s * Z + Wide), "RedCeiling"));
                NoNav(Box("Ceiling", V(s * X - Wide, H, -Z + Wide), V(s * X + Wide, H + 0.2f, Z - Wide), "RedCeiling"));
                for (int k = 0; k < 10; k++)
                {
                    float a = -1f + k * 0.2f, b = a + 0.2f;
                    WallX("Outer", s * (Z + Wide), a * (X + Wide), b * (X + Wide), H, "RedWall");
                    WallZ("Outer", s * (X + Wide), a * (Z + Wide), b * (Z + Wide), H, "RedWall");
                    WallX("Inner", s * (Z - Wide), a * (X - Wide), b * (X - Wide), H, "RedWall");
                    WallZ("Inner", s * (X - Wide), a * (Z - Wide), b * (Z - Wide), H, "RedWall");
                }
            }
            var rng = new Rng(666);
            string[] scrawl = { "YOU CHEATED", "WE SAW", "YOU CHEATED", "RUN", "THEY KNOW", "YOU CHEATED", "NO EXIT", "DON'T LOOK BACK" };
            int word = 0;
            for (int k = 0; k * 8f < Round_ - 4f; k++)
            {
                float m = k * 8f + 4f;
                Vector3 p = Along(m), way = (Along(m + 0.5f) - p).normalized;
                if (Corner(m, 5f)) { Lamp(p + V(0, H - 0.5f, 0), new Color(1f, 0.13f, 0.07f), 10f, 2.4f); continue; }
                Vector3 side = V(way.z, 0, -way.x); // right of the way you run (as seen from above: outside)
                float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                bool lit = k % 7 != 3;
                Deco("Panel", p + V(0, H - 0.03f, 0), V(0.5f, 0.05f, 1.3f), lit ? "RedGlow" : "HullDark", yaw);
                if (lit && k % 2 == 0) Lamp(p + V(0, H - 0.5f, 0), new Color(1f, 0.13f, 0.07f), 9.5f, 2.3f);
                // Doors that don't open, on both sides.
                foreach (int s in new[] { -1, 1 })
                {
                    if (rng.Next(5) == 0) continue;
                    Vector3 d = p + side * s * (Wide - 0.17f) + way * (s * 1.6f);
                    Deco("Door", d + V(0, 1.1f, 0), V(1.0f, 2.2f, 0.06f), "RedDoor", yaw + 90f);
                    Deco("Frame", d + V(0, 2.24f, 0), V(1.2f, 0.1f, 0.1f), "Black", yaw + 90f);
                    Deco("Knob", d + way * 0.36f + side * -s * 0.05f + V(0, 1.0f, 0), V(0.07f, 0.07f, 0.07f), "Metal", yaw);
                }
                if (k % 5 == 2)
                {
                    int s = k % 2 == 0 ? 1 : -1;
                    Sign(scrawl[word++ % scrawl.Length], p + side * s * (Wide - 0.18f) + V(0, 1.75f, 0) - way * 1.9f * s, Mathf.Atan2(-side.x * s, -side.z * s) * Mathf.Rad2Deg, 0.42f, new Color(0.03f, 0, 0));
                }
                if (m < 22f || k % 3 != 1) continue;
                // Things in the way. There's always room on one side, and all of them can be jumped.
                float off = (rng.Next(2) * 2 - 1) * 1.25f;
                Vector3 q = p + side * off + way * 2.4f;
                switch (rng.Next(5))
                {
                    case 0: NoNav(Prop("Bookcase", q, yaw + 90f)); break;
                    case 1: NoNav(BoxAt("Crash", q + V(0, 0.45f, 0), V(1.8f, 0.9f, 0.7f), yaw + 12f, "RedDoor", false)); break;
                    case 2: NoNav(Prop("Couch", q, yaw + 160f)); break;
                    case 3: foreach (int s in new[] { 0, 1 }) NoNav(BoxAt("Crash", q + way * s * 0.8f + V(0, 0.3f + s * 0.1f, 0), V(0.8f, 0.6f + s * 0.2f, 0.7f), yaw + s * 30f, "HullDark", false)); break;
                    default: NoNav(Prop("Vending", q, yaw + (off > 0 ? -90f : 90f))); break;
                }
            }
            Spawn = new Pose(Along(16f), Quaternion.Euler(0, 90f, 0));
            for (int k = 0; k < 10; k++) RunnerSpawns.Add(Along(17f + k / 2 * 1.5f) + V(0, 0, k % 2 == 0 ? -0.9f : 0.9f));
            for (int k = 0; k < 4; k++) HillSpots.Add(Along(Round_ * (0.2f + k * 0.2f)));
            // Round the corner behind you.
            for (int k = 0; k < 6; k++) MonsterSpawns.Add(Along(Round_ - 4f - k * 4f));
            Exit = new Pose(Along(Round_ * 0.5f), Quaternion.identity);
        }

        static bool Corner(float m, float near)
        {
            foreach (float c in new[] { 0f, 2 * X, 2 * X + 2 * Z, 4 * X + 2 * Z, Round_ }) if (Mathf.Abs(m - c) < near) return true;
            return false;
        }
    }
}
