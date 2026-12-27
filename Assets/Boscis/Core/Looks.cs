namespace Boscis.Core
{
    /// <summary>What you play on. Unknown: the game guesses.</summary>
    public enum Headset { Unknown, Quest2, Quest3S, Quest3, QuestPro, Pico4, Pc, PcStrong }
    /// <summary>The ways the game can look (what's saved: SaveData.Graphics).</summary>
    public enum Style { Auto, Performance, Pretty, Epic, RayTracing, Own }

    /// <summary>Everything the VIDEO page can change, as one set.</summary>
    public struct Look
    {
        public int Sharp;            // how many pixels, in percent of what the headset asks for
        public int Grass, Far;       // 0 none, 1 a bit, 2 normal, 3 everywhere; how far away things keep their detail: 0 near .. 2 far
        public bool Bumps, Shadows;  // bumpy textures, the sun's shadows
        public bool Shine, Bloom, Grade; // real materials, light that spills over, film colours: EPIC
        public bool Mirrors, Air, Rain;  // reflections in water and wet floors, light in the mist, rain: RAY TRACING

        public bool Rich => Shine || Mirrors || Air || Rain;

        public static readonly string[] Names = { "AUTO", "PERFORMANCE", "PRETTY", "EPIC", "RAY TRACING", "MY OWN" };
        public static readonly string[] Headsets = { "Don't know", "Quest 2", "Quest 3S", "Quest 3", "Quest Pro", "Pico 4", "PC headset", "PC headset, fast PC" };

        /// <summary>Is this one strong enough? The Quest 2 (and what has the same chip) can't do ray tracing.</summary>
        public static bool Can(Style s, Headset h)
        {
            bool weak = h == Headset.Quest2 || h == Headset.Pico4;
            return s != Style.RayTracing || !weak;
        }

        /// <summary>What suits this headset best.</summary>
        public static Style Best(Headset h)
        {
            switch (h)
            {
                case Headset.Quest2: case Headset.Pico4: return Style.Performance;
                case Headset.Pc: return Style.Pretty;
                case Headset.PcStrong: return Style.RayTracing;
                default: return Style.Auto;
            }
        }

        public static Look Of(Style s, Headset h)
        {
            bool pc = h == Headset.Pc || h == Headset.PcStrong;
            switch (s)
            {
                case Style.Performance: return new Look { Sharp = h == Headset.Quest2 ? 85 : 90, Grass = 1, Far = 0 };
                case Style.Pretty: return new Look { Sharp = pc ? 110 : 100, Grass = 3, Far = 2, Bumps = true, Shadows = true };
                case Style.Epic: return new Look { Sharp = pc ? 110 : 95, Grass = 3, Far = 2, Bumps = true, Shadows = true, Shine = true, Bloom = true, Grade = true };
                case Style.RayTracing: return new Look { Sharp = pc ? 120 : 90, Grass = 3, Far = 2, Bumps = true, Shadows = true, Shine = true, Bloom = true, Grade = true, Mirrors = true, Air = true, Rain = true };
                default: return new Look { Sharp = 100, Grass = 2, Far = 1 };
            }
        }

        /// <summary>As one number, for the save.</summary>
        public int Pack() => Sharp | Grass << 8 | Far << 10 | (Bumps ? 1 << 12 : 0) | (Shadows ? 1 << 13 : 0) | (Shine ? 1 << 14 : 0) | (Bloom ? 1 << 15 : 0) | (Grade ? 1 << 16 : 0) | (Mirrors ? 1 << 17 : 0) | (Air ? 1 << 18 : 0) | (Rain ? 1 << 19 : 0);
        public static Look Open(int n)
        {
            if (n == 0) return Of(Style.Pretty, Headset.Unknown);
            int sharp = n & 255;
            return new Look { Sharp = sharp < 50 ? 50 : sharp > 150 ? 150 : sharp, Grass = n >> 8 & 3, Far = System.Math.Min(2, n >> 10 & 3), Bumps = (n >> 12 & 1) > 0, Shadows = (n >> 13 & 1) > 0, Shine = (n >> 14 & 1) > 0,
                Bloom = (n >> 15 & 1) > 0, Grade = (n >> 16 & 1) > 0, Mirrors = (n >> 17 & 1) > 0, Air = (n >> 18 & 1) > 0, Rain = (n >> 19 & 1) > 0 };
        }
    }
}
