using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    public enum Stuff { Wood, Stone, Coal, Iron, Gold, Aether, Star, Food }
    public enum Growth { Tree, Rock, Coal, Iron, Gold, Bush, SkyTree, AetherOre, StarOre, Heart }
    public enum Pick { Fists, Wood, Stone, Iron, Aether }

    public sealed class Recipe
    {
        public string Id, Name; public int[] Cost = new int[8]; public Pick Pick; public bool Once = true;
        public string Price => string.Join("  ", Enumerable.Range(0, 8).Where(i => Cost[i] > 0).Select(i => Cost[i] + " " + ((Stuff)i).ToString().ToLowerInvariant()).ToArray());
    }

    /// <summary>The Wilds: everybody fills one bag, what you make is for everybody, and every pickaxe opens up the next stone.</summary>
    public sealed class Wilds
    {
        public const float DayLong = 170f, NightLong = 80f;
        public readonly int[] Have = new int[8];
        public Pick Best { get; private set; }
        public readonly HashSet<string> Made = new HashSet<string>();
        public int Day { get; private set; } = 1;
        public bool Night { get; private set; }
        public float Left = DayLong;

        static Recipe R(string id, string name, Pick pick, bool once, params int[] cost)
        {
            var r = new Recipe { Id = id, Name = name, Pick = pick, Once = once };
            for (int i = 0; i + 1 < cost.Length; i += 2) r.Cost[cost[i]] = cost[i + 1];
            return r;
        }
        public static readonly Recipe[] All =
        {
            R("pick1", "Wood pickaxe", Pick.Wood, true, 0, 6), R("pick2", "Stone pickaxe", Pick.Stone, true, 0, 4, 1, 8), R("pick3", "Iron pickaxe", Pick.Iron, true, 0, 4, 2, 4, 3, 6), R("pick4", "Aether pickaxe", Pick.Aether, true, 0, 4, 5, 6),
            R("spear", "Spears", 0, true, 0, 6, 1, 4), R("bow", "Bows", 0, true, 0, 10, 2, 2), R("sword", "Swords", 0, true, 0, 2, 3, 8), R("star", "Star cannons", 0, true, 3, 6, 6, 4),
            R("vest", "Armour", 0, true, 3, 10, 2, 4), R("stew", "Stew for all", 0, false, 7, 4, 0, 1), R("gate", "Light the gate", 0, true, 1, 12, 2, 6, 4, 6),
        };
        public static Recipe Get(string id) => All.FirstOrDefault(r => r.Id == id);

        /// <summary>What you can put up, and what it takes.</summary>
        public static readonly string[] Pieces = { "Wall", "Door", "Floor", "Roof", "Steps", "Torch" };
        static readonly int[] PieceCost = { 3, 3, 2, 3, 4, 1 };
        public static int Costs(int piece) => piece >= 0 && piece < PieceCost.Length ? PieceCost[piece] : 99;

        public static int Tough(Growth g) { switch (g) { case Growth.Bush: return 2; case Growth.Tree: return 5; case Growth.Rock: return 6; case Growth.Coal: return 7; case Growth.Iron: return 9; case Growth.Heart: return 12; default: return 10; } }
        public static Pick Needs(Growth g) { switch (g) { case Growth.Rock: case Growth.Coal: return Pick.Wood; case Growth.Iron: return Pick.Stone; case Growth.Gold: case Growth.AetherOre: case Growth.Heart: return Pick.Iron; case Growth.StarOre: return Pick.Aether; default: return Pick.Fists; } }
        public static Stuff Gives(Growth g) { switch (g) { case Growth.Tree: case Growth.SkyTree: return Stuff.Wood; case Growth.Rock: return Stuff.Stone; case Growth.Coal: return Stuff.Coal; case Growth.Iron: return Stuff.Iron; case Growth.Gold: return Stuff.Gold; case Growth.Bush: return Stuff.Food; case Growth.AetherOre: return Stuff.Aether; default: return Stuff.Star; } }
        /// <summary>How much one hit takes off: a better pickaxe goes through it quicker. 0 = it's too hard for you.</summary>
        public int Bite(Growth g) => Best < Needs(g) ? 0 : 1 + (int)Best;
        public static int Much(Growth g) => g == Growth.Tree || g == Growth.SkyTree || g == Growth.Rock ? 3 : 2;

        public void Take(Growth g) { if (g != Growth.Heart) Have[(int)Gives(g)] += Much(g); }
        public bool Can(Recipe r) { if (r == null || r.Once && Made.Contains(r.Id)) return false; for (int i = 0; i < 8; i++) if (Have[i] < r.Cost[i]) return false; return true; }
        public bool Make(Recipe r)
        {
            if (!Can(r)) return false;
            for (int i = 0; i < 8; i++) Have[i] -= r.Cost[i];
            Made.Add(r.Id);
            if (r.Pick > Best) Best = r.Pick;
            return true;
        }
        public bool Build(int piece) { int c = Costs(piece); if (Have[0] < c) return false; Have[0] -= c; return true; }

        /// <summary>True when it has just got dark or light.</summary>
        public bool Tick(float dt)
        {
            Left -= dt;
            if (Left > 0f) return false;
            Night = !Night;
            if (!Night) Day++;
            Left = Night ? NightLong : DayLong;
            return true;
        }
        public int Beasts(int people) => Night ? Math.Min(6, 1 + Day / 2 + people / 2) : 0;

        /// <summary>What to do next, in a few words.</summary>
        public string Next
        {
            get
            {
                if (Best == Pick.Fists) return Have[0] < 6 ? "Punch trees" : "Make a pickaxe at the bench";
                if (Best == Pick.Wood) return Have[1] < 8 ? "Break rocks" : "Make a stone pickaxe";
                if (Best == Pick.Stone) return Have[3] < 6 || Have[2] < 4 ? "Find iron and coal" : "Make an iron pickaxe";
                if (!Made.Contains("gate")) return Have[4] < 6 ? "Find gold up the mountain" : "Light the gate at the bench";
                if (Best == Pick.Iron) return Have[5] < 6 ? "Go through the gate" : "Make an Aether pickaxe";
                return Made.Contains("star") ? "Break the heart. It won't like that" : "Star cannons, then the heart";
            }
        }
    }
}
