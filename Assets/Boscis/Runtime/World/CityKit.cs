using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>What streets are made of: shop fronts, rooms you can go into, houses from Paris and Glasgow, screens with pictures of fat pixels.</summary>
    public abstract class CityMap : GameMap
    {
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        protected static Color Ink(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        /// <summary>The way a building's front looks (its front is towards -Z before it's turned).</summary>
        protected static float Faces(Mason m) => m.Root.localEulerAngles.y + m.Turn.eulerAngles.y + 180f;
        protected void SignOn(Mason m, string text, Vector3 at, float size, Color ink) => Sign(text, On(m, at), Faces(m), size, ink);
        protected Vector3 On(Mason m, Vector3 at) => m.Root.localPosition + m.Root.localRotation * (m.At + m.Turn * at);

        /// <summary>A shop front on the wall z = 0: glass, a door in the middle, its name above it.</summary>
        protected void Front(Mason m, float x0, float x1, float y, float high, string paint, string name, Color ink, bool lit, bool open = false, float door = 1.5f)
        {
            float mid = (x0 + x1) * 0.5f, d = door * 0.5f, top = y + high - 0.75f;
            string glass = lit ? "NightGlow" : "Pane";
            m.Box(paint, x0, y, -0.18f, x0 + 0.28f, y + high, 0.02f);
            m.Box(paint, x1 - 0.28f, y, -0.18f, x1, y + high, 0.02f);
            m.Box(paint, x0 - 0.05f, top, -0.3f, x1 + 0.05f, y + high - 0.08f, 0.02f, true, Mason.Side.None);
            m.Box("Limestone", x0 - 0.1f, y + high - 0.08f, -0.4f, x1 + 0.1f, y + high, 0.02f, true, Mason.Side.None);
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? x0 + 0.28f : mid + d, b = s < 0 ? mid - d : x1 - 0.28f;
                m.Box(paint, a, y, -0.12f, b, y + 0.55f, 0.02f);
                if (open) m.Box("Glass", a, y + 0.55f, -0.06f, b, top, -0.02f, true, Mason.Side.None); else m.Flat(glass, a, y + 0.55f, b, top, -0.03f, true);
                m.Box(paint, a, y + 0.55f, -0.1f, a + 0.07f, top, 0f, false); m.Box(paint, b - 0.07f, y + 0.55f, -0.1f, b, top, 0f, false);
                if (b - a > 2.4f) m.Box(paint, (a + b) * 0.5f - 0.04f, y + 0.55f, -0.1f, (a + b) * 0.5f + 0.04f, top, 0f, false);
            }
            if (!open)
            {
                m.Box(paint, mid - d, y, -0.03f, mid + d, top, 0.02f);
                m.Flat(glass, mid - d + 0.18f, y + 0.9f, mid + d - 0.18f, top - 0.2f, -0.045f);
                m.Box("Gold", mid + d - 0.22f, y + 0.95f, -0.1f, mid + d - 0.16f, y + 1.3f, -0.03f, false, Mason.Side.None);
            }
            if (!open && !string.IsNullOrEmpty(name))
            {
                int seed = name.Length * 7; foreach (char c in name) seed = seed * 31 + c;
                Display(m, x0 + 0.38f, mid - d - 0.1f, y + 0.55f, top, seed); Display(m, mid + d + 0.1f, x1 - 0.38f, y + 0.55f, top, seed / 3 + 1);
            }
            if (!string.IsNullOrEmpty(name)) SignOn(m, name, V(mid, top + 0.35f, -0.32f), Mathf.Min(0.62f, (x1 - x0 - 0.6f) / Mathf.Max(4, name.Length) * 1.55f), ink);
        }

        static readonly string[] Goods = { "Red", "Blue", "Yellow", "Green", "Orange", "Purple", "White", "Planter", "Copper", "Sail" };

        static void Blob(Mason m, string mat, Vector3 at, float wide, float high)
        {
            for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2f / 9f, b = (i + 1) * Mathf.PI * 2f / 9f; m.Tri(mat, at, at + V(Mathf.Sin(a) * wide, Mathf.Cos(a) * high, 0), at + V(Mathf.Sin(b) * wide, Mathf.Cos(b) * high, 0), false); }
        }

        /// <summary>What's in a shop window: flat, right behind the glass. Shelves, clothes on dummies, or lamps over a counter.</summary>
        static void Display(Mason m, float x0, float x1, float y0, float y1, int seed)
        {
            float w = x1 - x0, h = y1 - y0;
            if (w < 0.8f || h < 1.2f) return;
            var rng = new System.Random(seed & 0xffffff);
            float kept = m.Grime; m.Grime = 0f;
            const float Z = -0.045f, Z2 = -0.055f;
            // The back of the shop: darker at the bottom, a bright strip under the ceiling
            m.Flat("Plank", x0, y0, x1, y0 + 0.16f, Z2); m.Flat("Light", x0, y1 - 0.12f, x1, y1 - 0.05f, Z);
            int kind = (seed & 0x7fffffff) % 3;
            if (kind == 0)
                for (int r = 0; r < 3; r++)
                {
                    float y = y0 + 0.16f + r * (h - 0.4f) / 3f;
                    if (r > 0) m.Flat("Wood", x0, y - 0.06f, x1, y, Z2);
                    for (float x = x0 + 0.1f; x < x1 - 0.25f;)
                    {
                        float a = 0.14f + (float)rng.NextDouble() * 0.24f, b = Mathf.Min((h - 0.4f) / 3f - 0.16f, 0.2f + (float)rng.NextDouble() * 0.5f);
                        if (rng.Next(5) > 0) m.Flat(Goods[rng.Next(Goods.Length)], x, y, x + a, y + b, Z);
                        x += a + 0.04f + (float)rng.NextDouble() * 0.08f;
                    }
                }
            else if (kind == 1)
            {
                int n = Mathf.Max(1, Mathf.FloorToInt(w / 1.05f));
                for (int i = 0; i < n; i++)
                {
                    float x = x0 + (i + 0.5f) * w / n, y = y0 + 0.16f, k = Mathf.Min(1f, (h - 0.35f) / 1.75f);
                    string top = Goods[rng.Next(7)], legs = rng.Next(2) == 0 ? "NightWall" : "Leather";
                    foreach (int s in new[] { -1, 1 })
                    {
                        // Legs that taper, and an arm; each one drawn the way round that faces the street
                        Vector3 a = V(x + s * 0.02f, y, Z), b = V(x + s * 0.015f, y + 0.82f * k, Z), c = V(x + s * 0.2f, y + 0.82f * k, Z), d = V(x + s * 0.13f, y, Z);
                        if (s > 0) m.Quad(legs, a, b, c, d, false); else m.Quad(legs, d, c, b, a, false);
                        a = V(x + s * 0.29f, y + 0.8f * k, Z); b = V(x + s * 0.17f, y + 1.3f * k, Z); c = V(x + s * 0.21f, y + 1.42f * k, Z); d = V(x + s * 0.38f, y + 0.84f * k, Z);
                        if (s > 0) m.Quad(top, a, b, c, d, false); else m.Quad(top, d, c, b, a, false);
                    }
                    m.Quad(top, V(x - 0.19f, y + 0.76f * k, Z2), V(x - 0.17f, y + 1.1f * k, Z2), V(x + 0.17f, y + 1.1f * k, Z2), V(x + 0.19f, y + 0.76f * k, Z2), false);
                    m.Quad(top, V(x - 0.17f, y + 1.1f * k, Z2), V(x - 0.24f, y + 1.4f * k, Z2), V(x + 0.24f, y + 1.4f * k, Z2), V(x + 0.17f, y + 1.1f * k, Z2), false);
                    m.Quad(top, V(x - 0.24f, y + 1.4f * k, Z2), V(x - 0.08f, y + 1.47f * k, Z2), V(x + 0.08f, y + 1.47f * k, Z2), V(x + 0.24f, y + 1.4f * k, Z2), false);
                    Blob(m, "Belly", V(x, y + 1.62f * k, Z2), 0.105f, 0.14f); Blob(m, "Nose", V(x, y + 1.56f * k, Z2 - 0.006f), 0.04f, 0.09f);
                }
            }
            else
            {
                m.Flat("Wood", x0, y0 + 0.16f, x1, y0 + h * 0.36f, Z); m.Flat("Limestone", x0, y0 + h * 0.36f, x1, y0 + h * 0.36f + 0.06f, Z2);
                for (float x = x0 + 0.3f; x < x1 - 0.2f; x += 0.75f)
                {
                    m.Flat("Gunmetal", x - 0.012f, y1 - h * 0.3f, x + 0.012f, y1, Z); m.Quad("Copper", V(x - 0.17f, y1 - h * 0.36f, Z2), V(x - 0.05f, y1 - h * 0.28f, Z2), V(x + 0.05f, y1 - h * 0.28f, Z2), V(x + 0.17f, y1 - h * 0.36f, Z2), false);
                    m.Flat(Goods[rng.Next(Goods.Length)], x - 0.13f, y0 + h * 0.36f + 0.06f, x + 0.13f, y0 + h * 0.36f + 0.16f + (float)rng.NextDouble() * 0.22f, Z);
                }
            }
            // A poster stuck on the glass
            if (w > 2f) { float x = x0 + 0.15f + (float)rng.NextDouble() * (w - 0.9f); m.Flat("White", x, y0 + 0.5f, x + 0.5f, y0 + 1.15f, Z2 - 0.008f); m.Flat(Goods[rng.Next(6)], x + 0.05f, y0 + 0.72f, x + 0.45f, y0 + 1.1f, Z2 - 0.012f); }
            m.Grime = kept;
        }

        /// <summary>A striped awning over a shop front.</summary>
        protected static void Awning(Mason m, float x0, float x1, float y, float deep, string a, string b)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / 0.6f));
            for (int i = 0; i < n; i++)
            {
                float l = Mathf.Lerp(x0, x1, (float)i / n), r = Mathf.Lerp(x0, x1, (i + 1f) / n);
                string c = i % 2 == 0 ? a : b;
                m.Hexa(c, V(l, y - 0.7f, -deep), V(r, y - 0.7f, -deep), V(r, y - 0.64f, -deep), V(l, y - 0.64f, -deep), V(l, y, -0.05f), V(r, y, -0.05f), V(r, y + 0.06f, -0.05f), V(l, y + 0.06f, -0.05f));
                m.Quad(c, V(l, y - 0.95f, -deep), V(l, y - 0.66f, -deep), V(r, y - 0.66f, -deep), V(r, y - 0.95f, -deep), false);
                m.Quad(c, V(r, y - 0.95f, -deep), V(r, y - 0.66f, -deep), V(l, y - 0.66f, -deep), V(l, y - 0.95f, -deep), false);
            }
        }

        /// <summary>Four walls you can go into: floor, sides and back. The front stays open for a <see cref="Front"/>.</summary>
        protected static void Room(Mason m, float x0, float x1, float z0, float z1, float y, float high, string wall, string floor, string ceiling, bool back = true)
        {
            const float t = 0.2f;
            m.Box(floor, x0, y - 0.15f, z0, x1, y + 0.03f, z1, true, Mason.Side.Bottom);
            m.Box(wall, x0, y, z0, x0 + t, y + high, z1, true, Mason.Side.Bottom);
            m.Box(wall, x1 - t, y, z0, x1, y + high, z1, true, Mason.Side.Bottom);
            if (back) m.Box(wall, x0, y, z1 - t, x1, y + high, z1, true, Mason.Side.Bottom);
            m.Quad(ceiling, V(x0, y + high - 0.02f, z0), V(x1, y + high - 0.02f, z0), V(x1, y + high - 0.02f, z1), V(x0, y + high - 0.02f, z1));
        }

        /// <summary>A railing with thin bars.</summary>
        protected static void Railing(Mason m, string mat, Vector3 a, Vector3 b, float high = 1f, float every = 0.35f, float thick = 0.04f)
        {
            m.Beam(mat, a + Vector3.up * high, b + Vector3.up * high, thick * 1.5f);
            m.Beam(mat, a + Vector3.up * 0.12f, b + Vector3.up * 0.12f, thick);
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / every));
            for (int i = 0; i <= n; i++) { Vector3 p = Vector3.Lerp(a, b, (float)i / n); m.Beam(mat, p, p + Vector3.up * high, thick, i % 3 == 0); }
        }

        /// <summary>A house from Paris: a shop, four floors of cream stone with iron balconies, a zinc roof with little windows in it.</summary>
        protected Mason Paris(Vector3 pos, float yaw, float wide, string shop, string paint, int seed, bool open = false)
        {
            var m = new Mason(Geo, "Paris house", pos, yaw);
            float w = wide * 0.5f, g = 4f, f = 3.15f, top = g + f * 4f;
            const float D = 10f;
            var rng = new System.Random(seed);
            m.Tone = 0.9f + (float)rng.NextDouble() * 0.1f;
            if (open) { Room(m, -w, w, 0f, D, 0f, g, "Wallpaper", "BoardLight", "WhiteWall"); m.Box("Limestone", -w, g, 0, w, top, D); }
            else m.Box("Limestone", -w, 0, 0, w, top, D);
            Front(m, -w + 0.3f, w - 0.3f, 0, g - 0.1f, paint, shop, Color.white, false, open, open ? 2.2f : 1.5f);
            if (seed % 2 == 0) Awning(m, -w + 0.5f, w - 0.5f, g - 0.85f, 1.5f, paint, "White");
            int cols = Mathf.RoundToInt(wide / 2.6f);
            var win = new Mason.Win { Wide = 1.15f, High = 2.2f, Sill = 0.3f, Frame = "White", Stone = "Limestone", Lit = 18, Bars = true };
            m.Windows(-w + 0.4f, w - 0.4f, g, f, cols, 4, 0f, win, seed);
            for (int r = 0; r < 4; r++)
            {
                float y = g + r * f;
                m.Box("Limestone", -w - 0.08f, y - 0.1f, -0.14f, w + 0.08f, y + 0.1f, 0f, true, Mason.Side.Back);
                if (r == 1 || r == 3) { m.Box("Limestone", -w + 0.2f, y + 0.08f, -0.75f, w - 0.2f, y + 0.22f, 0f, true, Mason.Side.Back); Railing(m, "Black", V(-w + 0.25f, y + 0.22f, -0.7f), V(w - 0.25f, y + 0.22f, -0.7f), 0.9f, 0.3f, 0.03f); }
                else for (int c = 0; c < cols; c++) { float x = -w + 0.4f + (c + 0.5f) * (wide - 0.8f) / cols; Railing(m, "Black", V(x - 0.6f, y + 0.3f, -0.16f), V(x + 0.6f, y + 0.3f, -0.16f), 0.75f, 0.2f, 0.025f); }
            }
            // The roof: steep, then nearly flat.
            m.Box("Limestone", -w - 0.2f, top, -0.35f, w + 0.2f, top + 0.35f, D + 0.2f, true, Mason.Side.None);
            float r0 = top + 0.35f, r1 = r0 + 3f;
            m.Hexa("Zinc", V(-w, r0, 0), V(w, r0, 0), V(w, r1, 1.1f), V(-w, r1, 1.1f), V(-w, r0, D), V(w, r0, D), V(w, r1, D - 1.1f), V(-w, r1, D - 1.1f), true, Mason.Side.Bottom);
            for (int c = 0; c < cols; c++)
            {
                float x = -w + 0.4f + (c + 0.5f) * (wide - 0.8f) / cols;
                m.Box("Zinc", x - 0.65f, r0 + 0.35f, -0.02f, x + 0.65f, r0 + 2.35f, 1.1f, true, Mason.Side.Bottom);
                m.Flat("White", x - 0.52f, r0 + 0.5f, x + 0.52f, r0 + 2.15f, -0.03f); m.Flat(rng.Next(5) == 0 ? "NightGlow" : "Pane", x - 0.4f, r0 + 0.62f, x + 0.4f, r0 + 2.03f, -0.04f);
            }
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("Brick", s * (w - 0.45f) - 0.45f, r0, 2f, s * (w - 0.45f) + 0.45f, r1 + 1.3f, 5.5f, true, Mason.Side.Bottom);
                for (int k = 0; k < 5; k++) m.Round("Planter", V(s * (w - 0.45f), r1 + 1.3f, 2.4f + k * 0.68f), 0.16f, 0.12f, 0.6f, 7);
            }
            m.Done();
            return m;
        }

        public static readonly string[] Banana = { "........bb..", ".......byy..", ".......yyy..", "......yyyo..", ".....yyyyo..", "....yyyyoo..", "..yyyyyoo...", "byyyyyoo....", ".booooo....." };
        public static readonly string[] Monkey = { "...rrrrrr...", "..rrrrrrrr..", ".rrrssssrrr.", ".rswwsswwsr.", "trskwsskwsrt", "trssssssssrt", ".rssnnnnssr.", "..ssnnnnss..", "..ssnnnnss..", "...snnnns...", "....nnnn....", "....nnnn....", ".....nn....." };
        public static readonly string[] Burger = { "...oooooo...", "..oowoowoo..", ".oooowooooo.", ".oooooooooo.", ".gggggggggg.", ".yyrrrrrryy.", ".tttttttttt.", ".tttttttttt.", "..oooooooo.." };
        public static readonly string[] Heart = { ".rr..rr.", "rrrrrrrr", "rwrrrrrr", "rrrrrrrr", ".rrrrrr.", "..rrrr..", "...rr..." };
        static string Dot(char c)
        {
            switch (c)
            {
                case 'y': return "LineYellow"; case 'o': return "NeonOrange"; case 'b': return "NeonBrown"; case 'r': return "NeonRed"; case 's': return "NeonSkin"; case 'n': return "NeonPink";
                case 'w': return "LineWhite"; case 'k': return "Darkness"; case 'g': return "NeonGreen"; case 't': return "NeonBrown"; case 'u': return "NeonBlue"; case 'v': return "NeonPurple";
            }
            return null;
        }
        /// <summary>A picture of fat glowing pixels on the front, its bottom left corner here.</summary>
        public static void Draw(Mason m, string[] rows, float x, float y, float z, float size)
        {
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length;)
                {
                    int e = c;
                    while (e < rows[r].Length && rows[r][e] == rows[r][c]) e++;
                    string mat = Dot(rows[r][c]);
                    float yy = y + (rows.Length - 1 - r) * size;
                    if (mat != null) m.Flat(mat, x + c * size, yy, x + e * size, yy + size, z);
                    c = e;
                }
        }

        /// <summary>A flat box with something glowing on it, hung on a wall: an advert.</summary>
        protected void Screen(Mason m, float x0, float y0, float x1, float y1, float z, string back, string text, Color ink, string[] picture = null)
        {
            m.Box("Curtain", x0 - 0.2f, y0 - 0.2f, z, x1 + 0.2f, y1 + 0.2f, z + 0.5f, true, Mason.Side.None);
            m.Flat(back, x0, y0, x1, y1, z - 0.02f);
            float w = x1 - x0, h = y1 - y0, room = string.IsNullOrEmpty(text) ? 0f : h * (picture == null ? 1f : 0.28f);
            if (picture != null)
            {
                float s = Mathf.Min((w - 0.6f) / picture[0].Length, (h - room - 0.6f) / picture.Length);
                Draw(m, picture, (x0 + x1) * 0.5f - s * picture[0].Length * 0.5f, y0 + room + (h - room - s * picture.Length) * 0.5f, z - 0.05f, s);
            }
            if (room > 0f)
            {
                int longest = 1, lines = 1;
                foreach (var l in text.Split('\n')) longest = Mathf.Max(longest, l.Length);
                foreach (char c in text) if (c == '\n') lines++;
                SignOn(m, text, V((x0 + x1) * 0.5f, y0 + room * 0.5f, z - 0.08f), Mathf.Min(w / longest * 1.28f, room / lines * 0.72f), ink);
            }
        }

        /// <summary>A lamp post with a real light under it.</summary>
        protected void StreetLight(Vector3 pos, float yaw, Color c, float range = 11f, float bright = 1.3f)
        {
            Prop("LampPost", pos, yaw);
            Lamp(pos + V(0, 3.4f, 0), c, range, bright);
        }

        /// <summary>White stripes over a road. Along: the way people walk.</summary>
        protected void Zebra(Vector3 mid, float wide, float length, bool alongX)
        {
            var m = new Mason(Geo, "Zebra", mid, alongX ? 90f : 0f) { Grime = 0f };
            int n = Mathf.RoundToInt(length / 1.1f);
            for (int i = 0; i < n; i++) { float z = -length * 0.5f + (i + 0.25f) * length / n; m.Quad("LineWhite", V(-wide * 0.5f, 0, z), V(-wide * 0.5f, 0, z + 0.55f), V(wide * 0.5f, 0, z + 0.55f), V(wide * 0.5f, 0, z), false); }
            m.Done();
        }
    }
}
