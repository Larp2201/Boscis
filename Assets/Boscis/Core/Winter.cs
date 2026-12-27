using System;

namespace Boscis.Core
{
    public enum Hour { Dusk, Night, Day }
    public enum WinterNews { None, Nightfall, Dawn, FireOut }

    /// <summary>Last Winter: five nights in a cabin. By day you fetch food, water and wood, at night you burn and eat it, and something wants in.</summary>
    public sealed class Winter
    {
        public const int Nights = 5, Openings = 5;
        /// <summary>The first evening there's just enough time to board everything up.</summary>
        public const float Dusk = 120f, NightLong = 100f, DayLong = 150f, Log = 34f, Cold = 5f;
        public int Night { get; private set; } = 1;
        public Hour Now { get; private set; } = Hour.Dusk;
        public float Left = Dusk;
        public int Food = 2, Water = 2, Wood = 3;
        /// <summary>How much of the log that's burning is left. 0 = the fire's out.</summary>
        public float Fire { get; private set; }
        public bool Burns => Fire > 0f;
        /// <summary>They take turns: whoever was at the cabin last night is in the town tonight.</summary>
        public bool KrampusAtHome => Night % 2 == 1;
        public bool Won => Night > Nights;
        float _cold;

        public WinterNews Tick(float dt)
        {
            var news = WinterNews.None;
            Left -= dt;
            if (Now == Hour.Night)
            {
                bool burnt = Burns;
                Fire -= dt;
                if (Fire <= 0f) { Fire = 0f; if (Wood > 0) { Wood--; Fire = Log; } else if (burnt) news = WinterNews.FireOut; }
            }
            if (Left > 0f) return news;
            if (Now == Hour.Night) { Now = Hour.Day; Night++; Left = DayLong; return WinterNews.Dawn; }
            Now = Hour.Night;
            Left = NightLong;
            Fire = 0f;
            if (Wood > 0) { Wood--; Fire = Log; }
            return WinterNews.Nightfall;
        }

        /// <summary>True every few seconds while there's no fire at night: that hurts.</summary>
        public bool Freezes(float dt)
        {
            if (Now != Hour.Night || Burns) { _cold = 0f; return false; }
            _cold += dt;
            if (_cold < Cold) return false;
            _cold = 0f;
            return true;
        }

        /// <summary>In the morning everybody eats and drinks. Gives back how many didn't get anything.</summary>
        public int Breakfast(int people)
        {
            int fed = Math.Min(people, Math.Min(Food, Water));
            Food -= Math.Min(Food, people);
            Water -= Math.Min(Water, people);
            return people - fed;
        }

        /// <summary>It got into an empty cabin and helped itself. Gives back how much is gone.</summary>
        public int Robbed()
        {
            int f = (Food + 1) / 2, w = Water / 2, l = (Wood + 1) / 2;
            Food -= f; Water -= w; Wood -= l;
            return f + w + l;
        }

        public bool Stow(string what)
        {
            switch (what)
            {
                case "meat": Food += 2; return true;
                case "tin": Food++; return true;
                case "water": Water += 2; return true;
                case "wood": Wood += 2; return true;
                default: return false;
            }
        }

        public int Pay(bool made) => (Night - 1) * 60 + (made ? 250 : 0);
    }

    /// <summary>Nothing To See Here: how nervous you make the police, and which box they look into next.</summary>
    public sealed class Hunch
    {
        public const int Rounds = 5;
        public const float Hiding = 55f, Looking = 95f, Look = 4f, Warned = 14f;
        public float Nerves { get; private set; }
        public int Officers(int round) => Math.Min(6, 1 + round);
        public int Goods(int round, bool body) => body ? Math.Min(3, 1 + (round - 1) / 2) : Math.Min(7, 2 + round);

        /// <summary>Running past them, standing about next to it: they notice. Slowly it wears off.</summary>
        public void Tick(float dt, int running, int hanging)
        {
            float up = Math.Min(running, 3) * 11f + Math.Min(hanging, 3) * 7f;
            Nerves = Math.Max(0f, Math.Min(100f, Nerves + dt * (up > 0f ? up : -2.5f)));
        }
        public void Chat() => Nerves = Math.Min(100f, Nerves + 9f);
        /// <summary>They've had enough: straight to where it is.</summary>
        public bool Snaps() { if (Nerves < 100f) return false; Nerves = 55f; return true; }

        /// <summary>Which box next: mostly just any, and now and then the right one.</summary>
        public int Next(Random rng, int boxes, Func<int, bool> full, Func<int, bool> free, int round)
        {
            if (boxes <= 0) return -1;
            double right = 0.16 + 0.05 * round + Nerves * 0.003;
            bool want = rng.NextDouble() < right;
            int start = rng.Next(boxes), any = -1;
            for (int i = 0; i < boxes; i++)
            {
                int b = (start + i) % boxes;
                if (!free(b)) continue;
                if (any < 0) any = b;
                if (full(b) == want) return b;
            }
            return any;
        }
        public static int Pay(int round) => 40 + round * 30;
    }
}
