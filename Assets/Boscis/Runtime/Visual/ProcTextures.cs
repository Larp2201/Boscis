using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Textures painted in code at startup (tiles, wood, brick, carpet, wallpaper, asphalt...).</summary>
    public static class ProcTextures
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string name)
        {
            Texture2D t;
            if (Cache.TryGetValue(name, out t) && t != null) return t;
            t = Build(name);
            if (t != null) Cache[name] = t;
            return t;
        }

        static Texture2D Build(string name)
        {
            switch (name)
            {
                case "tiles": return Paint(128, (x, y) => Tile(x, y, 64, 3, 0.93f, 0.82f, Noise(x, y, 0.15f, 1) * 0.06f));
                case "wood": return Paint(128, (x, y) => Wood(x, y));
                case "brick": return Paint(128, (x, y) => Brick(x, y));
                case "carpet": return Paint(64, (x, y) => 0.85f + Noise(x, y, 0.9f, 3) * 0.15f);
                case "wallpaper": return Paint(128, (x, y) => Wallpaper(x, y));
                case "asphalt": return Paint(128, (x, y) => 0.82f + Noise(x, y, 0.6f, 5) * 0.2f + (Hash(x, y, 9) > 0.97f ? 0.2f : 0f));
                case "grass": return Paint(64, (x, y) => 0.87f + Noise(x, y, 0.12f, 6) * 0.12f + Noise(x, y, 0.5f, 7) * 0.2f + (Hash(x, y, 2) > 0.9f ? 0.1f : 0f));
                case "concrete": return Paint(128, (x, y) => 0.85f + Noise(x, y, 0.12f, 11) * 0.1f + Noise(x, y, 0.8f, 12) * 0.05f);
                case "metal": return Paint(64, (x, y) => 0.85f + Noise(x * 0.05f, y * 2f, 1f, 13) * 0.12f);
                case "rock": return Paint(128, (x, y) => Rock(x, y));
                case "ceiling": return Paint(128, (x, y) => Tile(x, y, 64, 2, 0.97f, 0.85f, Noise(x, y, 0.9f, 19) * 0.05f));
                case "dirt": return Paint(64, (x, y) => 0.88f + Noise(x, y, 0.12f, 22) * 0.14f + Noise(x, y, 0.4f, 23) * 0.18f);
                default: return null;
            }
        }

        delegate float Shade(int x, int y);

        /// <summary>Greyscale texture (the material colour tints it).</summary>
        static Texture2D Paint(int size, Shade f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 2 };
            _size = size;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte v = (byte)Mathf.Clamp(f(x, y) * 255f, 0, 255);
                px[y * size + x] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        static float Tile(int x, int y, int cell, int grout, float face, float groutShade, float noise)
        {
            bool line = x % cell < grout || y % cell < grout;
            return (line ? groutShade : face) + noise;
        }

        static float Wood(int x, int y)
        {
            int plank = 32;
            int row = y / plank;
            float grain = Mathf.Sin((x + row * 37) * 0.15f + Noise(x, y, 0.05f, row) * 6f) * 0.06f;
            if (y % plank == 0) return 0.6f;                      // between boards
            if ((x + row * 53) % 128 == 0 && row % 2 == 0) return 0.76f; // where a board ends, barely visible: long planks, not bricks
            return 0.9f + grain + (Hash(row, 0, 5) - 0.5f) * 0.12f;
        }

        static float Brick(int x, int y)
        {
            int bh = 16, bw = 32;
            int row = y / bh;
            int off = row % 2 == 0 ? 0 : bw / 2;
            bool mortar = y % bh < 2 || (x + off) % bw < 2;
            if (mortar) return 0.98f;
            int bx = (x + off) / bw;
            return 0.86f + (Hash(bx, row, 3) - 0.5f) * 0.18f + Noise(x, y, 0.5f, 4) * 0.06f;
        }

        /// <summary>Lumps, layers and thin cracks.</summary>
        static float Rock(int x, int y)
        {
            float lump = Noise(x, y, 0.047f, 17), crack = Mathf.Abs(Noise(x, y, 0.0625f, 19) + Noise(x, y, 0.19f, 20) * 0.35f);
            float v = 0.9f + lump * 0.16f + Noise(x, y, 0.16f, 18) * 0.12f + Noise(x, y, 0.5f, 21) * 0.08f;
            return v - Mathf.Clamp01(1f - crack / 0.035f) * 0.22f;
        }

        static float Wallpaper(int x, int y)
        {
            // Faint vertical stripes and a little diamond pattern, like the Backrooms.
            float stripe = (x / 8) % 2 == 0 ? 0.02f : 0f;
            int dx = Mathf.Abs((x % 32) - 16), dy = Mathf.Abs((y % 32) - 16);
            float diamond = dx + dy == 8 ? -0.06f : 0f;
            return 0.9f + stripe + diamond + Noise(x, y, 0.1f, 8) * 0.04f;
        }

        static int _size = 128;

        // ---- tiny value noise that repeats exactly at the edge of the texture, so tiled walls have no seams
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static float Noise(float x, float y, float freq, int seed)
        {
            int period = Mathf.Max(1, Mathf.RoundToInt(freq * _size));
            freq = period / (float)_size;
            x *= freq; y *= freq;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            int jx = (ix + 1) % period, jy = (iy + 1) % period;
            ix %= period; iy %= period;
            float a = Hash(ix, iy, seed), b = Hash(jx, iy, seed), c = Hash(ix, jy, seed), d = Hash(jx, jy, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy) - 0.5f;
        }
    }
}
