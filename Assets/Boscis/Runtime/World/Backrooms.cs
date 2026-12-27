using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace Boscis
{
    /// <summary>What the levels of the Backrooms share: walls with round arches, mazes cut out of a grid, and lights that buzz.</summary>
    public abstract class LevelMap : GameMap
    {
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public override bool Stands => true;
        public override bool Loops => true;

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
            foreach (var c in new[] { V(3, 3.2f, 0), V(0, 0, 3), V(3, 0, 3), V(2, 0, 4), V(5, 0, 5) }) HillSpots.Add(Mid((int)c.x, (int)c.z) + V(0, 0, c.y)); // (there's a bench in the middle of the first one)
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

    /// <summary>
    /// Pipe Dreams: hot, tight, and it never stops humming. Corridors so narrow you can touch both walls, metal under your hands, pipes everywhere,
    /// and doors at the side to rooms nobody has been in for a long time.
    /// </summary>
    public partial class PipesMap : LevelMap
    {
        // It never ends: the same N x N crossings over and over. M more of them stand around it on every side, and whoever walks out of the middle
        // is back at the other side of it without noticing (Update). What you see there is exactly the same.
        const int N = 5, M = 2, L = N + 2 * M;
        const float P = 12.4f, W = 2.1f, H = 2.6f, Turn_ = N * P, Edge = Turn_ * 0.5f + 0.9f, End = (L - 1) * 0.5f * P + W * 0.5f;
        static readonly string[] Pipes = { "PipeSteel", "Rust", "PipeRed", "PipeSteel", "PipeGreen", "Rust" };
        readonly bool[,] _across = new bool[N, N], _along = new bool[N, N]; // the corridor from this crossing to the next one, in x and in z
        readonly List<Vector3> _rooms = new List<Vector3>();

        static float C(int i) => (i - (L - 1) * 0.5f) * P;
        static Vector3 Cross(int i, int j) => V(C(i), 0, C(j));
        static int R(int i) => (i - M + N * 4) % N;
        bool A(int i, int j) => _across[R(i), R(j)];
        bool B(int i, int j) => _along[R(i), R(j)];
        static bool Core(int i, int j) => i >= M && j >= M && i < M + N && j < M + N;
        static Rng Dice(int what, int i, int j) => new Rng(77 + what * 1009 + R(i) * 131 + R(j) * 17);

        protected override void BuildGeometry()
        {
            Air("backrooms_pipes", new Color(0.10f, 0.07f, 0.05f), new Color(0.44f, 0.36f, 0.29f), new Color(0.10f, 0.065f, 0.045f), 2f, 19f, 0.12f);
            Far = 30f;
            Dig(new Rng(77));
            Box("Floor", V(-End, -0.2f, -End), V(End, 0, End), "PipePlate");
            NoNav(Box("Ceiling", V(-End, H, -End), V(End, H + 0.2f, End), "PipeWall"));
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < L; i++)
            {
                float a = i == 0 ? -End : C(i - 1) + P * 0.5f, b = i == L - 1 ? End : C(i) + P * 0.5f;
                WallX("Outer", s * End, a, b, H, "PipeWall"); WallZ("Outer", s * End, a, b, H, "PipeWall");
            }
            for (int i = 0; i < L; i++)
                for (int j = 0; j < L; j++)
                {
                    // A corridor that isn't there is shut at both ends.
                    if (i < L - 1) { if (A(i, j)) Hall(true, i, j, Dice(1, i, j), R(i) * 2 + R(j) * 5); else foreach (float x in new[] { C(i) + W * 0.5f, C(i + 1) - W * 0.5f }) WallZ("Shut", x, C(j) - W * 0.5f, C(j) + W * 0.5f, H, "PipeWall"); }
                    if (j < L - 1) { if (B(i, j)) Hall(false, i, j, Dice(2, i, j), R(i) * 5 + R(j) * 2 + 1); else foreach (float z in new[] { C(j) + W * 0.5f, C(j + 1) - W * 0.5f }) WallX("Shut", z, C(i) - W * 0.5f, C(i) + W * 0.5f, H, "PipeWall"); }
                    if (i < L - 1 && j < L - 1) Block(i, j, Dice(3, i, j));
                    // A post in the corner of every crossing, with the pipes going up in it.
                    if ((R(i) + R(j)) % 2 == 0) Bulb(Cross(i, j), true);
                    Tube(Cross(i, j) + V(W * 0.5f - 0.24f, 0, W * 0.5f - 0.24f), Cross(i, j) + V(W * 0.5f - 0.24f, H, W * 0.5f - 0.24f), 0.07f, "PipeRed", true);
                }
            int c = M + N / 2;
            Spawn = new Pose(Cross(c, c), Quaternion.Euler(0, A(c, c) ? 90f : A(c - 1, c) ? 270f : B(c, c) ? 0f : 180f, 0));
            Exit = new Pose(Cross(M, M), Quaternion.identity);
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(Cross(M + k * 2 % N, M + (k * 3 + k / N) % N));
            for (int k = 0; k < _rooms.Count; k += 5) HillSpots.Add(_rooms[k]);
            MonsterSpawns.Add(Cross(M, M + 3)); MonsterSpawns.Add(Cross(M + 4, M + 1)); MonsterSpawns.Add(Cross(M + 1, M));
            for (int k = 0; k < _rooms.Count; k += 3) ItemSpots.Add(_rooms[k] + V(0.8f, 0.05f, 0.6f));
        }

        /// <summary>Which corridors there are: enough to get everywhere, and some more so you can go round.</summary>
        void Dig(Rng rng)
        {
            var seen = new bool[N, N];
            var stack = new Stack<Vector2Int>();
            stack.Push(new Vector2Int(0, 0));
            seen[0, 0] = true;
            var ways = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            while (stack.Count > 0)
            {
                var c = stack.Peek();
                int first = rng.Next(4);
                bool dug = false;
                for (int k = 0; k < 4 && !dug; k++)
                {
                    var n = c + ways[(first + k) % 4];
                    if (n.x < 0 || n.y < 0 || n.x >= N || n.y >= N || seen[n.x, n.y]) continue;
                    seen[n.x, n.y] = dug = true;
                    if (n.x != c.x) _across[Mathf.Min(n.x, c.x), c.y] = true; else _along[c.x, Mathf.Min(n.y, c.y)] = true;
                    stack.Push(n);
                }
                if (!dug) stack.Pop();
            }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    // Round the back (from the last one to the first) there are more of them, or it would look like an edge.
                    if (rng.Next(100) < (i == N - 1 ? 70 : 42)) _across[i, j] = true;
                    if (rng.Next(100) < (j == N - 1 ? 70 : 42)) _along[i, j] = true;
                }
        }

        void Bulb(Vector3 at, bool light)
        {
            Deco("Bulb", at + V(0, H - 0.13f, 0), V(0.15f, 0.12f, 0.15f), "BulbHot");
            Deco("BulbCage", at + V(0, H - 0.04f, 0), V(0.25f, 0.06f, 0.25f), "HullDark");
            if (light) Lamp(at + V(0, H - 0.55f, 0), new Color(1f, 0.66f, 0.34f), 8f, 2.0f);
        }

        /// <summary>One piece of corridor: gratings on the floor, pipes under the ceiling. (The ones on the walls: Side.)</summary>
        void Hall(bool x, int i, int j, Rng rng, int n)
        {
            float a = C(x ? i : j) - W * 0.5f, b = C((x ? i : j) + 1) + W * 0.5f, mid = C(x ? j : i);
            System.Func<float, float, float, Vector3> p = (u, y, side) => x ? V(u, y, mid + side) : V(mid + side, y, u);
            for (float u = a + W + 0.3f; u < b - W; u += 1.24f)
            {
                Deco("Rib", p(u, 0.012f, 0), x ? V(0.07f, 0.024f, W - 0.3f) : V(W - 0.3f, 0.024f, 0.07f), "HullDark");
                foreach (int s in new[] { -1, 1 }) Deco("Drain", p(u + 0.62f, 0.006f, s * 0.38f), x ? V(0.9f, 0.012f, 0.05f) : V(0.05f, 0.012f, 0.9f), "Black");
            }
            // The two directions run at different heights, so they pass each other at the crossings.
            float lift = x ? 0f : -0.17f;
            int many = 3 + rng.Next(2);
            for (int k = 0; k < many; k++)
            {
                float side = (k - (many - 1) * 0.5f) * 0.4f, r = 0.05f + (float)rng.NextDouble() * 0.045f;
                if (Mathf.Abs(side) < 0.14f) continue; // that's where the bulbs are
                Tube(p(a, H - 0.12f + lift, side), p(b, H - 0.12f + lift, side), r, Pipes[rng.Next(Pipes.Length)]);
            }
            for (float u = a + 1.9f; u < b - 1f; u += 3.1f) Deco("Bracket", p(u, H - 0.24f + lift, 0), x ? V(0.05f, 0.04f, W - 0.3f) : V(W - 0.3f, 0.04f, 0.05f), "HullDark");
            if (n % 3 != 1) Bulb(p((a + b) * 0.5f, 0, 0), n % 3 == 0);
        }

        /// <summary>What's between four corridors: two rooms, with a door to wherever there's a corridor.</summary>
        void Block(int i, int j, Rng rng)
        {
            float x0 = C(i) + W * 0.5f, x1 = C(i + 1) - W * 0.5f, z0 = C(j) + W * 0.5f, z1 = C(j + 1) - W * 0.5f;
            bool cut = rng.Next(2) == 0; // the wall in the middle runs along x
            float mx = (x0 + x1) * 0.5f + (float)rng.NextDouble() * 1.6f - 0.8f, mz = (z0 + z1) * 0.5f + (float)rng.NextDouble() * 1.6f - 0.8f;
            bool[] open = { A(i, j), A(i, j + 1), B(i, j), B(i + 1, j) }; // south, north, west, east
            var doors = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
            var way = new bool[2];
            var at = new[] { -1, -1 };
            const float dw = 1.2f, dh = 2.02f;
            for (int r = 0; r < 2; r++)
            {
                float rx0 = cut ? x0 : r == 0 ? x0 : mx, rx1 = cut ? x1 : r == 0 ? mx : x1, rz0 = !cut ? z0 : r == 0 ? z0 : mz, rz1 = !cut ? z1 : r == 0 ? mz : z1;
                var sides = new List<int>();
                for (int s = 0; s < 4; s++)
                    if (open[s] && (cut ? s >= 2 || s == r : s < 2 || s == r + 2)) sides.Add(s);
                if (sides.Count > 0)
                {
                    int s = sides[rng.Next(sides.Count)];
                    sides.Remove(s);
                    float a = s < 2 ? rx0 : rz0, b = s < 2 ? rx1 : rz1;
                    doors[s].Add(V(Mathf.Lerp(a + 1.1f, b - 1.1f, (float)rng.NextDouble()), dw, dh));
                    way[r] = true;
                    at[r] = s;
                }
            }
            if (!way[0] && !way[1]) { } // nobody will ever know
            bool inner = way[0] != way[1];
            int id = (R(i) * N + R(j)) * 2;
            var hole = inner ? new[] { V(cut ? Mathf.Lerp(x0 + 1.4f, x1 - 1.4f, (float)rng.NextDouble()) : Mathf.Lerp(z0 + 1.4f, z1 - 1.4f, (float)rng.NextDouble()), dw, dh) } : new Vector3[0];
            string wall = rng.Next(3) == 0 ? "PipeBrick" : "PipeWall";
            WallX("Wall", z0, x0, x1, H, wall, doors[0].ToArray()); WallX("Wall", z1, x0, x1, H, wall, doors[1].ToArray());
            WallZ("Wall", x0, z0, z1, H, wall, doors[2].ToArray()); WallZ("Wall", x1, z0, z1, H, wall, doors[3].ToArray());
            if (cut) WallX("Inside", mz, x0, x1, H, wall, hole); else WallZ("Inside", mx, z0, z1, H, wall, hole);
            if (open[0]) Side(true, z0 - 0.15f, -1, x0, x1, doors[0], rng); if (open[1]) Side(true, z1 + 0.15f, 1, x0, x1, doors[1], rng);
            if (open[2]) Side(false, x0 - 0.15f, -1, z0, z1, doors[2], rng); if (open[3]) Side(false, x1 + 0.15f, 1, z0, z1, doors[3], rng);
            if (!way[0] && !way[1]) return;
            for (int r = 0; r < 2; r++)
            {
                // Two rooms behind one door are one place to hide.
                int one = id + (way[r] ? r : 1 - r);
                _places.Add(new Place { Id = one, X0 = cut ? x0 : r == 0 ? x0 : mx, X1 = cut ? x1 : r == 0 ? mx : x1, Z0 = !cut ? z0 : r == 0 ? z0 : mz, Z1 = !cut ? z1 : r == 0 ? mz : z1 });
                if (at[r] < 0) continue;
                int s = at[r];
                Vector3 d = doors[s][0], n = s == 0 ? Vector3.forward : s == 1 ? Vector3.back : s == 2 ? Vector3.right : Vector3.left;
                Vector3 hole0 = s < 2 ? V(d.x, 0, s == 0 ? z0 : z1) : V(s == 2 ? x0 : x1, 0, d.x);
                Leaves.Add(new Leaf { Id = one, At = hole0, In = n, Wide = d.y });
            }
            // Corners somebody could stand behind: of this block, and of its doors.
            foreach (float cx in new[] { x0 - 0.15f, x1 + 0.15f }) foreach (float cz in new[] { z0 - 0.15f, z1 + 0.15f })
            {
                Vector3 nx = V(cx < x0 ? -1 : 1, 0, 0), nz = V(0, 0, cz < z0 ? -1 : 1);
                Corners.Add(new Corner { At = V(cx, 0, cz), Seen = nx, From = nz }); Corners.Add(new Corner { At = V(cx, 0, cz), Seen = nz, From = nx });
            }
            for (int r = 0; r < 2; r++)
                Room(cut ? x0 : r == 0 ? x0 : mx, cut ? x1 : r == 0 ? mx : x1, !cut ? z0 : r == 0 ? z0 : mz, !cut ? z1 : r == 0 ? mz : z1, R(i) * 11 + R(j) * 3 + r, rng, Core(i, j));
        }

        /// <summary>Pipes along a corridor's wall, from door to door. They go up into the ceiling where a door is in the way.</summary>
        void Side(bool x, float at, int o, float from, float to, List<Vector3> doors, Rng rng)
        {
            System.Func<float, float, float, Vector3> p = (u, y, d) => x ? V(u, y, at + o * d) : V(at + o * d, y, u);
            var cuts = new List<float> { from + 0.1f };
            doors.Sort((a, b) => a.x.CompareTo(b.x));
            foreach (var d in doors)
            {
                cuts.Add(d.x - d.y * 0.5f - 0.14f); cuts.Add(d.x + d.y * 0.5f + 0.14f);
                foreach (int s in new[] { -1, 1 }) Deco("Frame", p(d.x + s * (d.y * 0.5f + 0.03f), d.z * 0.5f, -0.13f), x ? V(0.07f, d.z, 0.36f) : V(0.36f, d.z, 0.07f), "PipeRust");
                Deco("Frame", p(d.x, d.z + 0.03f, -0.13f), x ? V(d.y + 0.13f, 0.07f, 0.36f) : V(0.36f, 0.07f, d.y + 0.13f), "PipeRust");
            }
            cuts.Add(to - 0.1f);
            float[] high = { 0.35f + (float)rng.NextDouble() * 0.25f, 0.85f + (float)rng.NextDouble() * 0.2f, 1.35f + (float)rng.NextDouble() * 0.2f, 1.72f + (float)rng.NextDouble() * 0.12f };
            for (int k = 0; k < high.Length; k++)
            {
                if (rng.Next(4) == 0) continue;
                float r = 0.035f + (float)rng.NextDouble() * 0.05f;
                string m = Pipes[rng.Next(Pipes.Length)];
                for (int c = 0; c + 1 < cuts.Count; c += 2)
                {
                    float a = cuts[c], b = cuts[c + 1];
                    if (b - a < 0.5f) continue;
                    Tube(p(a, high[k], r + 0.015f), p(b, high[k], r + 0.015f), r, m, r > 0.05f);
                    if (c > 0) Tube(p(a, high[k], r + 0.015f), p(a, H, r + 0.015f), r, m);
                    if (c + 2 < cuts.Count) Tube(p(b, high[k], r + 0.015f), p(b, H, r + 0.015f), r, m);
                    for (float u = a + 1.1f; u < b - 0.3f; u += 2.3f) Deco("Collar", p(u, high[k], r + 0.015f), x ? V(0.07f, r * 2.5f, r * 2.5f) : V(r * 2.5f, r * 2.5f, 0.07f), "HullDark");
                }
            }
            // A wheel, or a box with a gauge on it.
            float w0 = cuts[0], w1 = cuts[1];
            if (w1 - w0 > 2f)
            {
                float u = Mathf.Lerp(w0 + 0.6f, w1 - 0.6f, (float)rng.NextDouble());
                if (rng.Next(2) == 0) { Wheel(p(u, 1.12f, 0.2f), x, o); }
                else { Deco("Box", p(u, 1.15f, 0.07f), x ? V(0.42f, 0.55f, 0.14f) : V(0.14f, 0.55f, 0.42f), "PipeGreen"); Deco("Dial", p(u, 1.26f, 0.145f), x ? V(0.18f, 0.18f, 0.012f) : V(0.012f, 0.18f, 0.18f), "White"); Deco("Needle", p(u, 1.28f, 0.154f), x ? V(0.014f, 0.08f, 0.006f) : V(0.006f, 0.08f, 0.014f), "Red"); }
            }
        }

        void Wheel(Vector3 at, bool x, int o)
        {
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f;
                var b = Make.Box(Geo, "Wheel", at + (x ? V(Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, 0) : V(0, Mathf.Sin(a) * 0.17f, Mathf.Cos(a) * 0.17f)), V(0.10f, 0.035f, 0.035f), "Red", 0f, false);
                b.transform.localRotation = x ? Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f) : Quaternion.Euler(0, 90f, 0) * Quaternion.Euler(0, 0, 90f - a * Mathf.Rad2Deg);
            }
            for (int k = 0; k < 2; k++) Deco("Spoke", at, k == 0 ? V(x ? 0.32f : 0.025f, 0.03f, x ? 0.025f : 0.32f) : V(0.03f, 0.32f, 0.03f), "Red");
            Deco("Hub", at - (x ? V(0, 0, o * 0.09f) : V(o * 0.09f, 0, 0)), x ? V(0.06f, 0.06f, 0.2f) : V(0.2f, 0.06f, 0.06f), "Metal");
        }

        // ---------------------------------------------------------------- doors, hiding, and going round and round

        struct Place { public int Id; public float X0, X1, Z0, Z1; }
        public struct Leaf { public int Id; public Vector3 At, In; public float Wide; }
        public struct Corner { public Vector3 At, Seen, From; }
        readonly List<Place> _places = new List<Place>();
        public readonly List<Leaf> Leaves = new List<Leaf>();
        public readonly List<Corner> Corners = new List<Corner>();

        void Room(float x0, float x1, float z0, float z1, int k, Rng rng, bool core)
        {
            Vector3 c = V((x0 + x1) * 0.5f, 0, (z0 + z1) * 0.5f);
            float hx = (x1 - x0) * 0.5f - 0.2f, hz = (z1 - z0) * 0.5f - 0.2f;
            if (core) _rooms.Add(c);
            var hot = new Color(1f, 0.66f, 0.34f);
            bool wide = hx > hz;
            switch (k % 7)
            {
                case 0: // the boiler
                    NoNav(Prop("Boiler", c + (wide ? V(hx - 1.4f, 0, 0) : V(0, 0, hz - 1.4f)), wide ? -90f : 180f));
                    Lamp(c + V(0, 1.2f, 0), new Color(1f, 0.36f, 0.12f), 9f, 2.6f);
                    break;
                case 1: // somebody sat here
                    NoNav(Prop("Stool", c + V(0.4f, 0, 0), 30f)); NoNav(Prop("OldTv", c + (wide ? V(hx - 0.7f, 0, 0.4f) : V(0.4f, 0, hz - 0.7f)), wide ? -90f : 180f));
                    Lamp(c + (wide ? V(hx - 1.2f, 0.7f, 0.4f) : V(0.4f, 0.7f, hz - 1.2f)), new Color(0.6f, 0.8f, 1f), 6f, 1.9f);
                    break;
                case 2: // tanks
                    for (int n = 0; n < 3; n++)
                    {
                        Vector3 t = c + (wide ? V((n - 1) * 2.4f, 0, hz - 0.75f) : V(hx - 0.75f, 0, (n - 1) * 2.4f));
                        Round("Tank", t + V(0, 0.95f, 0), 0.62f, 1.9f, n == 1 ? "PipeRust" : "PipeGreen");
                        Tube(t + V(0, 1.9f, 0), t + V(0, H, 0), 0.08f, "PipeSteel");
                        for (int b = 0; b < 2; b++) Round("Band", t + V(0, 0.5f + b * 0.9f, 0), 0.65f, 0.07f, "HullDark", false);
                    }
                    Bulb(c, true);
                    break;
                case 3: // water on the floor, one green light
                    Box("Water", c + V(-hx, 0.02f, -hz), c + V(hx, 0.05f, hz), "Water", false, false);
                    NoNav(BoxAt("Crate", c + V(hx * 0.5f, 0.3f, -hz * 0.5f), V(0.6f, 0.6f, 0.6f), 20f, "Desk", false));
                    Deco("Exit", c + V(0, H - 0.2f, 0), V(0.5f, 0.16f, 0.1f), "ButtonOn"); Lamp(c + V(0, 1.8f, 0), new Color(0.4f, 1f, 0.55f), 8f, 1.5f);
                    break;
                case 4: // shelves
                    for (int n = 0; n < 2; n++) NoNav(Prop("Bookcase", c + (wide ? V((n * 2 - 1) * 1.6f, 0, hz - 0.35f) : V(hx - 0.35f, 0, (n * 2 - 1) * 1.6f)), wide ? 180f : -90f));
                    NoNav(Prop("Mannequin", c + V(-hx * 0.55f, 0, -hz * 0.5f), 40f)); Bulb(c, true);
                    break;
                case 5: // where the big ones come up through the floor
                    for (int n = 0; n < 5; n++) Tube(c + (wide ? V(-2.2f + n * 1.1f, 0, hz - 0.45f) : V(hx - 0.45f, 0, -2.2f + n * 1.1f)), c + (wide ? V(-2.2f + n * 1.1f, H, hz - 0.45f) : V(hx - 0.45f, H, -2.2f + n * 1.1f)), 0.26f, Pipes[(n + k) % Pipes.Length], true);
                    if (wide) Wheel(c + V(0, 1.1f, hz - 0.85f), true, -1); else Wheel(c + V(hx - 0.85f, 1.1f, 0), false, -1);
                    Bulb(c, true);
                    break;
                default: // a bed
                    NoNav(Prop("BedSingle", c + V(hx - 0.7f, 0, hz - 0.05f), 180f)); NoNav(BoxAt("Crate", c + V(-hx + 0.5f, 0.25f, hz - 0.5f), V(0.5f, 0.5f, 0.5f), 8f, "Desk", false));
                    Lamp(c + V(0, 1.7f, 0), hot, 7f, 1.1f); Deco("Bulb", c + V(0, H - 0.3f, 0), V(0.1f, 0.12f, 0.1f), "BulbHot"); Deco("Wire", c + V(0, H - 0.12f, 0), V(0.02f, 0.24f, 0.02f), "Black");
                    break;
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
