using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Every material in the game. The editor build script turns each entry into a material asset in
    /// Resources/Materials so the URP shaders get included in the build; at runtime Mat() loads them and
    /// adds the procedural texture (tiled per metre).
    /// </summary>
    public static class Palette
    {
        public enum Kind { Lit, Unlit }

        public struct Entry
        {
            public Color Color;
            public Kind Kind;
            public string Texture;
            public float Tile;      // texture repeats every Tile metres
            public float Smooth;
            public Entry(string hex, Kind kind = Kind.Lit, string texture = null, float tile = 1f, float smooth = 0.15f)
            {
                ColorUtility.TryParseHtmlString(hex, out Color);
                Kind = kind;
                Texture = texture;
                Tile = tile;
                Smooth = smooth;
            }
        }

        public static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            // Monkeys (Fur is replaced by each player's own colour)
            { "Fur", new Entry("#B9652F", smooth: 0.05f) },
            { "Belly", new Entry("#E6C79A", smooth: 0.05f) },
            { "Face", new Entry("#E8A07C", smooth: 0.25f) },
            { "Nose", new Entry("#DC7D68", smooth: 0.35f) },
            { "Eye", new Entry("#0E0E10", smooth: 0.9f) },
            { "EyeWhite", new Entry("#F4F1EA", smooth: 0.7f) },
            { "Limb", new Entry("#A9A79F", smooth: 0.1f) },
            { "BotFur", new Entry("#9A5A2D", smooth: 0.05f) },

            // Monsters
            { "Brute", new Entry("#2B3127", smooth: 0.1f) },
            { "BruteSkin", new Entry("#6C4B45", smooth: 0.35f) },
            { "Crawler", new Entry("#18161E", smooth: 0.55f) },
            { "Statue", new Entry("#D9D6CE", smooth: 0.4f) },
            { "MonsterEye", new Entry("#FF2B12", Kind.Unlit) },
            { "Teeth", new Entry("#E8E2C8", smooth: 0.5f) },

            // Generic colours used by models (prefix of the part name)
            { "Wood", new Entry("#8A5A33", texture: "wood", tile: 1.2f) },
            { "Metal", new Entry("#8C9198", texture: "metal", smooth: 0.6f) },
            { "Gold", new Entry("#F2BE32", smooth: 0.8f) },
            { "Red", new Entry("#C8201E", smooth: 0.3f) },
            { "Blue", new Entry("#2B5FD9", smooth: 0.2f) },
            { "Green", new Entry("#2F9A3A", smooth: 0.2f) },
            { "Black", new Entry("#151517", smooth: 0.4f) },
            { "White", new Entry("#F2F2F2", smooth: 0.2f) },
            { "Yellow", new Entry("#F2D333", smooth: 0.3f) },
            { "Orange", new Entry("#FF7A12", smooth: 0.3f) },
            { "Glow", new Entry("#4FE6FF", Kind.Unlit) },
            { "Rock", new Entry("#857B72", texture: "rock", tile: 1.5f) },
            { "Leaf", new Entry("#3E8A2F", smooth: 0.05f) },
            { "Glass", new Entry("#9CC9E0", smooth: 0.95f) },
            { "Rubber", new Entry("#1A1A1A", smooth: 0.1f) },
            { "Paint", new Entry("#B3171D", smooth: 0.7f) },
            { "PaintBlue", new Entry("#1D4FB3", smooth: 0.7f) },
            { "PaintWhite", new Entry("#E9E9E9", smooth: 0.7f) },

            // School
            { "Floor", new Entry("#E2DCCB", texture: "tiles", tile: 1.2f, smooth: 0.45f) },
            { "Wall", new Entry("#EDE6D2", texture: "concrete", tile: 3f) },
            { "Trim", new Entry("#3F6EA3") },
            { "Locker", new Entry("#3768B0", texture: "metal", smooth: 0.5f) },
            { "Desk", new Entry("#C99B5B", texture: "wood", tile: 1f, smooth: 0.3f) },
            { "Chalkboard", new Entry("#29463A", smooth: 0.05f) },
            { "Ceiling", new Entry("#F3F0E8", texture: "ceiling", tile: 1.2f) },
            { "GymFloor", new Entry("#D9A65B", texture: "wood", tile: 1.5f, smooth: 0.55f) },
            { "Mat", new Entry("#2A6BC5", smooth: 0.1f) },
            { "Door", new Entry("#7E5432", texture: "wood", tile: 1f) },
            { "Brick", new Entry("#A6533F", texture: "brick", tile: 2f) },
            { "Window", new Entry("#A9DCF5", Kind.Unlit) },
            { "Light", new Entry("#FFF6DA", Kind.Unlit) },

            // Outside / town / parking
            { "Grass", new Entry("#5C9A3D", texture: "grass", tile: 2f, smooth: 0.02f) },
            { "Asphalt", new Entry("#4A4A50", texture: "asphalt", tile: 3f, smooth: 0.1f) },
            { "Concrete", new Entry("#9C9A95", texture: "concrete", tile: 3f) },
            { "Sidewalk", new Entry("#B9B6AE", texture: "tiles", tile: 1.5f) },
            { "LineWhite", new Entry("#ECECEC", Kind.Unlit) },
            { "LineYellow", new Entry("#F2C42B", Kind.Unlit) },
            { "Roof", new Entry("#5A3A2E", smooth: 0.1f) },
            { "HouseA", new Entry("#E8C9A0", texture: "concrete", tile: 3f) },
            { "HouseB", new Entry("#A8C6E0", texture: "concrete", tile: 3f) },
            { "HouseC", new Entry("#E2A6A6", texture: "concrete", tile: 3f) },
            { "Water", new Entry("#3D86C6", smooth: 0.9f) },

            // Backrooms
            { "Wallpaper", new Entry("#D8C77A", texture: "wallpaper", tile: 2f) },
            { "Carpet", new Entry("#B6A15A", texture: "carpet", tile: 1f, smooth: 0.02f) },
            { "BRCeiling", new Entry("#E4DDB8", texture: "ceiling", tile: 1.2f) },

            // Hub / lab / mine
            { "HubFloor", new Entry("#CFC7B5", texture: "tiles", tile: 2f, smooth: 0.4f) },
            { "LabWall", new Entry("#DCE4EA", texture: "metal", tile: 2f, smooth: 0.5f) },
            { "LabFloor", new Entry("#59636E", texture: "tiles", tile: 1f, smooth: 0.6f) },
            { "CaveRock", new Entry("#7A6E64", texture: "rock", tile: 2.5f, smooth: 0.1f) },
            { "Dirt", new Entry("#6B5139", texture: "dirt", tile: 2f, smooth: 0.02f) },
            { "Rail", new Entry("#6E6A66", smooth: 0.6f) },
            { "Copper", new Entry("#D07A3A", smooth: 0.6f) },
            { "Iron", new Entry("#9A9EA6", smooth: 0.6f) },
            { "Crystal", new Entry("#6FE7FF", Kind.Unlit) },
            { "Darkness", new Entry("#000000", Kind.Unlit) },

            // UI
            { "Board", new Entry("#1D2430", smooth: 0.3f) },
            { "Button", new Entry("#3B7DD8", smooth: 0.4f) },
            { "ButtonOn", new Entry("#3FCB6A", smooth: 0.4f) },
            { "ButtonOff", new Entry("#5E636B", smooth: 0.4f) },
            { "ButtonRed", new Entry("#D8443B", smooth: 0.4f) },
            { "Highlight", new Entry("#FFD34D", Kind.Unlit) },
            { "Screen", new Entry("#0E1A22", Kind.Unlit) },

            // Gore
            { "Blood", new Entry("#6E0508", smooth: 0.85f) },
            { "BloodFresh", new Entry("#9B0B10", smooth: 0.9f) },
            { "Flesh", new Entry("#B4474A", smooth: 0.5f) },
            { "Bone", new Entry("#EDE6D0", smooth: 0.3f) },
            { "Dust", new Entry("#D8CFC0", smooth: 0.05f) },
        };

        public const string ResourceFolder = "Materials";
        public const string LitShader = "Universal Render Pipeline/Simple Lit";
        public const string UnlitShader = "Universal Render Pipeline/Unlit";

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static string ShaderFor(Kind kind) => kind == Kind.Unlit ? UnlitShader : LitShader;

        public static Material Mat(string name)
        {
            Material m;
            if (Cache.TryGetValue(name, out m) && m != null) return m;
            Entry e;
            bool known = Entries.TryGetValue(name, out e);
            if (!known) { name = "White"; Entries.TryGetValue(name, out e); }
            if (Cache.TryGetValue(name, out m) && m != null) return m;

            m = Resources.Load<Material>(ResourceFolder + "/" + name);
            if (m == null)
            {
                var shader = Shader.Find(ShaderFor(e.Kind)) ?? Shader.Find(LitShader);
                m = new Material(shader) { name = name };
                m.SetColor("_BaseColor", e.Color);
            }
            if (!string.IsNullOrEmpty(e.Texture))
            {
                var tex = ProcTextures.Get(e.Texture);
                if (tex != null)
                {
                    m.SetTexture("_BaseMap", tex);
                    float s = 1f / Mathf.Max(0.05f, e.Tile);
                    m.SetTextureScale("_BaseMap", new Vector2(s, s));
                }
            }
            Cache[name] = m;
            return m;
        }

        /// <summary>A private copy of a material with a different colour (player fur, cars...).</summary>
        public static Material Tinted(string baseName, Color color)
        {
            var m = new Material(Mat(baseName));
            m.SetColor("_BaseColor", color);
            return m;
        }
    }
}
