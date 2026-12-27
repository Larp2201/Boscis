using System;
using System.Collections.Generic;

namespace Boscis.Core
{
    /// <summary>Something on a price list on the islands: a gun, a ride or something to eat.</summary>
    public sealed class Ware { public string Name; public int Cost, Item; public string Say; }

    /// <summary>Money, loot and trouble in the Open World: what things cost, what the fence pays and how angry the police are.</summary>
    public static class Underworld
    {
        /// <summary>How many things go into a duffel bag.</summary>
        public const int BagHolds = 10;
        public const int MaxStars = 3;
        /// <summary>What you start with, the first time.</summary>
        public const int Pocket = 150;
        public const int MostCash = 9999999;

        public static readonly Ware[] Guns =
        {
            W("Knife", 35, WeaponId.Knife), W("Pistol", 90, WeaponId.Pistol), W("Revolver", 130, WeaponId.Revolver), W("Shotgun", 250, WeaponId.Shotgun), W("SMG", 290, WeaponId.Smg), W("Rifle", 420, WeaponId.Rifle),
            W("Cleaver", 70, WeaponId.Cleaver), W("Drum Gun", 330, WeaponId.DrumGun), W("Lever Rifle", 280, WeaponId.LeverGun), W("Hand Cannon", 400, WeaponId.HandCannon), W("Crossbow", 155, WeaponId.Crossbow), W("Sniper", 570, WeaponId.Sniper), W("Katana", 230, WeaponId.Katana), W("Banana Launcher", 1440, WeaponId.Launcher),
        };
        static Ware W(string name, int cost, WeaponId id) => new Ware { Name = name, Cost = cost, Item = (int)id };

        /// <summary>To eat and drink; Item: how much better you feel. "beer" and "fizz" do something else as well.</summary>
        public static readonly Ware[] Snacks =
        {
            new Ware { Name = "Banana", Cost = 4, Item = 25 }, new Ware { Name = "Fish supper", Cost = 14, Item = 100 }, new Ware { Name = "Hot dog", Cost = 9, Item = 60 },
            new Ware { Name = "Pint", Cost = 8, Item = 10, Say = "beer" }, new Ware { Name = "Monkerex", Cost = 18, Item = 20, Say = "fizz" }, new Ware { Name = "Vape", Cost = 7, Item = 1 }, new Ware { Name = "Mystery pie", Cost = 6, Item = 40, Say = "pie" },
        };

        /// <summary>What the fence gives you for it. Gold guns: only the fence buys those.</summary>
        public static int Worth(string what)
        {
            if (what == "gold") return 140;
            if (what == "blue") return 85;
            if (what == "cash") return 110;
            return 0;
        }
        public static int Worth(WeaponId gun) => gun == WeaponId.GoldPistol ? 600 : gun == WeaponId.GoldSmg ? 900 : gun == WeaponId.GoldRifle ? 1300 : 0;

        /// <summary>What a job pays in cash, next to the coins.</summary>
        public static int Wages(int coins) => Math.Max(20, coins * 3);

        /// <summary>What's in a till. Every shop has its own idea of a good day; a bank's is better.</summary>
        public static int Till(int shop, bool bank, int dice) => bank ? 450 + dice % 5 * 50 : 160 + (shop * 53 + dice * 37) % 240;

        /// <summary>How many police come for this many stars, and what they bring.</summary>
        public static int Police(int stars) => stars <= 0 ? 0 : stars * 2;
        public static WeaponId Issue(int stars, int nr) => stars <= 1 ? WeaponId.Bat : stars == 2 ? nr % 3 == 0 ? WeaponId.Shotgun : WeaponId.Pistol : nr % 2 == 0 ? WeaponId.Smg : WeaponId.Rifle;

        /// <summary>How long nobody may have seen you before one star goes away.</summary>
        public static float Forget(int stars) => 14f + stars * 7f;

        /// <summary>You died: this much stays in the hospital's till.</summary>
        public static int Bill(int cash) => Math.Min(500, cash / 10);
    }

    /// <summary>What's in somebody's duffel bag.</summary>
    public sealed class Swag
    {
        public bool On { get; private set; }
        public int Count { get; private set; }
        public int Value { get; private set; }
        public bool Full => Count >= Underworld.BagHolds;
        public void Wear(bool on) { if (on || Count == 0) On = on; }
        public bool Add(string what) { int w = Underworld.Worth(what); if (!On || Full || w <= 0) return false; Count++; Value += w; return true; }
        /// <summary>All of it is somebody else's now.</summary>
        public int Empty() { int v = Value; Count = 0; Value = 0; return v; }
        public void Lose() { Empty(); On = false; }
    }

    /// <summary>How much trouble you're in.</summary>
    public sealed class Heat
    {
        public int Stars { get; private set; }
        float _unseen;
        /// <summary>From 1 (they see you) to 0 (a star's about to go).</summary>
        public float Hot => Stars == 0 ? 0f : Math.Max(0f, 1f - _unseen / Underworld.Forget(Stars));
        /// <returns>True if it got worse.</returns>
        public bool Raise(int to) { _unseen = 0f; to = Math.Min(Underworld.MaxStars, to); if (to <= Stars) return false; Stars = to; return true; }
        /// <returns>True when a star went away.</returns>
        public bool Tick(float dt, bool seen)
        {
            if (Stars == 0) return false;
            _unseen = seen ? 0f : _unseen + dt;
            if (_unseen < Underworld.Forget(Stars)) return false;
            _unseen = 0f;
            Stars--;
            return true;
        }
        public void Clear() { Stars = 0; _unseen = 0f; }
    }
}
