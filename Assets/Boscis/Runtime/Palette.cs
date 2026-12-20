using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// Every colour in the game. The editor build script turns each entry into a material asset in
    /// Resources/Materials so the URP shaders get included in the build; at runtime Mat() loads them.
    /// </summary>
    public static class Palette
    {
        public enum Kind { Lit, Unlit, Particle }

        public struct Entry
        {
            public Color Color;
            public Kind Kind;
            public Entry(string hex, Kind kind = Kind.Lit)
            {
                ColorUtility.TryParseHtmlString(hex, out Color);
                Kind = kind;
            }
        }

        public static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            // Proboscis monkey
            { "Fur", new Entry("#C8743A") },
            { "Limb", new Entry("#A9A79F") },
            { "Belly", new Entry("#E6C79A") },
            { "Face", new Entry("#E9A27D") },
            { "Nose", new Entry("#E2836E") },
            { "Eye", new Entry("#141414", Kind.Unlit) },
            { "Tail", new Entry("#EFE8D8") },
            { "BotFur", new Entry("#A9612F") },

            // Monsters
            { "Brute", new Entry("#4E5C3B") },
            { "Crawler", new Entry("#2E2A36") },
            { "MonsterEye", new Entry("#FF2B2B", Kind.Unlit) },
            { "MonsterFur", new Entry("#7A1E1E") },

            // School
            { "Floor", new Entry("#B79E72") },
            { "Wall", new Entry("#E6DFCC") },
            { "Trim", new Entry("#4F77A3") },
            { "Locker", new Entry("#3C6BA6") },
            { "Desk", new Entry("#C99B5B") },
            { "Metal", new Entry("#7C8188") },
            { "Chalkboard", new Entry("#2E4A3A") },
            { "Ceiling", new Entry("#F1EEE4") },
            { "GymFloor", new Entry("#D9A85E") },
            { "Mat", new Entry("#2A6BC5") },
            { "Door", new Entry("#8A5A33") },
            { "Grass", new Entry("#5C9A3D") },
            { "Asphalt", new Entry("#4A4A4F") },
            { "Brick", new Entry("#A6533F") },
            { "Window", new Entry("#9FD3F2", Kind.Unlit) },

            // UI
            { "Board", new Entry("#1D2430") },
            { "Button", new Entry("#3B7DD8") },
            { "ButtonOn", new Entry("#3FCB6A") },
            { "ButtonOff", new Entry("#6E737B") },
            { "Highlight", new Entry("#FFD34D", Kind.Unlit) },

            // Effects
            { "Blood", new Entry("#B3121B", Kind.Particle) },
            { "Dust", new Entry("#D8CFC0", Kind.Particle) },
        };

        public const string ResourceFolder = "Materials";
        public const string LitShader = "Universal Render Pipeline/Simple Lit";
        public const string UnlitShader = "Universal Render Pipeline/Unlit";
        public const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";

        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static string ShaderFor(Kind kind)
        {
            switch (kind)
            {
                case Kind.Unlit: return UnlitShader;
                case Kind.Particle: return ParticleShader;
                default: return LitShader;
            }
        }

        public static Material Mat(string name)
        {
            if (Cache.TryGetValue(name, out var m) && m != null) return m;
            m = Resources.Load<Material>(ResourceFolder + "/" + name);
            if (m == null)
            {
                // Fallback so a missing asset shows up as magenta-free solid colour, not a crash.
                Entry e;
                if (!Entries.TryGetValue(name, out e)) e = new Entry("#FF00FF");
                var shader = Shader.Find(ShaderFor(e.Kind)) ?? Shader.Find(LitShader);
                m = new Material(shader) { name = name };
                m.SetColor("_BaseColor", e.Color);
            }
            Cache[name] = m;
            return m;
        }
    }
}
