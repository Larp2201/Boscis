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
}
