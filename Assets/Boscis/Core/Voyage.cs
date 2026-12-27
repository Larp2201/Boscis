using System;

namespace Boscis.Core
{
    /// <summary>What can happen to a pirate ship.</summary>
    public enum Sea { Sailing, Island, Raiders, Storm, Kraken, Ghost, Flotsam, Whale, Harbour }

    /// <summary>One voyage: how the ship is doing, what's in the hold, what comes next. The longer you last, the more everything's worth.</summary>
    public sealed class Voyage
    {
        /// <summary>How long you sail between two things, and how many things until there's a harbour.</summary>
        public const float Sailing = 22f, HarbourEvery = 5;
        /// <summary>A full pantry lasts this long.</summary>
        public const float Lasts = 230f;
        public const int Chest = 45, PerBarrel = 35;

        public float Hull = 100f, Food = 100f, Time;
        public int Loot, Chests, Met, Holes;
        public Sea Now = Sea.Sailing;
        public float Left = 12f;
        /// <summary>What's on the left and on the right, while you can still choose.</summary>
        public Sea Port = Sea.Island, Starboard = Sea.Island;
        /// <summary>-1 left, 1 right.</summary>
        public int Helm = 1;
        Sea _last = Sea.Sailing;
        readonly Random _rng;

        public Voyage(Random rng) { _rng = rng; }

        public float Multi => Math.Min(6f, 1f + (int)(Time / 30f) * 0.125f);
        public int Worth => (int)(Loot * Multi);
        public bool Sunk => Hull <= 0f;
        public bool Starving => Food <= 0f;
        public Sea Ahead => Helm < 0 ? Port : Starboard;

        /// <summary>How long it lasts.</summary>
        public static float For(Sea s)
        {
            switch (s)
            {
                case Sea.Island: return 60f;
                case Sea.Harbour: return 40f;
                case Sea.Raiders: return 55f;
                case Sea.Storm: return 40f;
                case Sea.Kraken: return 45f;
                case Sea.Ghost: return 40f;
                case Sea.Flotsam: return 32f;
                case Sea.Whale: return 24f;
                default: return Sailing;
            }
        }

        public static string Name(Sea s)
        {
            switch (s)
            {
                case Sea.Island: return "ISLAND";
                case Sea.Harbour: return "HARBOUR";
                case Sea.Raiders: return "BLACK SAILS";
                case Sea.Storm: return "STORM";
                case Sea.Kraken: return "BUBBLES";
                case Sea.Ghost: return "FOG";
                case Sea.Flotsam: return "WRECKAGE";
                case Sea.Whale: return "SOMETHING BIG";
                default: return "OPEN SEA";
            }
        }

        /// <summary>Time goes by. True when what was going on is over and something else starts.</summary>
        public bool Tick(float dt, int crew)
        {
            Time += dt;
            Food = Math.Max(0f, Food - 100f / Lasts * dt * (0.8f + 0.1f * Math.Min(6, crew)));
            Hull = Math.Max(0f, Hull - Holes * 0.45f * dt);
            Left -= dt;
            if (Left > 0f) return false;
            Next();
            return true;
        }

        void Next()
        {
            if (Now == Sea.Sailing)
            {
                Now = Ahead;
                _last = Now;
                Met++;
            }
            else { Now = Sea.Sailing; Choose(); }
            Left = For(Now);
        }

        /// <summary>Straight to it (tests).</summary>
        public void Meet(Sea s) { Now = s; Left = For(s); _last = s; Met++; }

        /// <summary>Two different things on the horizon. Every fifth time one of them is a harbour, and when there's nothing left to eat, one has food.</summary>
        void Choose()
        {
            Port = Pick(_last, _last);
            Starboard = Pick(_last, Port);
            if ((Met + 1) % (int)HarbourEvery == 0) { if (_rng.Next(2) == 0) Port = Sea.Harbour; else Starboard = Sea.Harbour; }
            if (Food < 45f && !Feeds(Port) && !Feeds(Starboard)) { if (_rng.Next(2) == 0) Port = Sea.Island; else Starboard = Sea.Island; }
            Helm = _rng.Next(2) == 0 ? -1 : 1;
        }
        static bool Feeds(Sea s) => s == Sea.Island || s == Sea.Harbour || s == Sea.Flotsam || s == Sea.Whale;

        static readonly Sea[] Bag = { Sea.Island, Sea.Island, Sea.Island, Sea.Raiders, Sea.Raiders, Sea.Storm, Sea.Kraken, Sea.Ghost, Sea.Flotsam, Sea.Whale };
        Sea Pick(Sea not, Sea nor)
        {
            for (int i = 0; i < 40; i++) { var s = Bag[_rng.Next(Bag.Length)]; if (s != not && s != nor) return s; }
            return not == Sea.Island || nor == Sea.Island ? Sea.Raiders : Sea.Island;
        }

        public void Steer(int side) { if (Now == Sea.Sailing && side != 0) Helm = Math.Sign(side); }
        public void Stow(string what)
        {
            if (what == "food") Food = Math.Min(100f, Food + PerBarrel);
            else { Loot += what == "gold" ? Chest * 3 : Chest; Chests++; }
        }
        public void Damage(float much) => Hull = Math.Max(0f, Hull - much);
        public void Mend(float much) => Hull = Math.Min(100f, Hull + much);
        /// <summary>What everybody gets: all of it when you go home, a third when you go down with it.</summary>
        public int Pay(bool home) => home ? Worth : Worth / 3;
    }
}
