using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    /// <summary>What you can be in a battle: what's in your hands, how much you can take, what you wear.</summary>
    public sealed class WarClass
    {
        public string Name, Blurb;
        public WeaponId First, Second;
        public int Hp = 100;
        public float Speed = 1f;
        /// <summary>Models: what's on your head and over your fur ("Paint" in them gets the colour of your side).</summary>
        public string Hat = "", Coat = "";
        public bool Horse, Shield, Banner;
        /// <summary>Friends close by get better all the time.</summary>
        public bool Heals;
    }

    /// <summary>
    /// War: two armies, three flags. Hold more flags than they do and their tickets run out; every one of theirs that falls costs one too.
    /// Each map has its own army.
    /// </summary>
    public static class War
    {
        public const int Side = 15, Tickets = 120, Flags = 3;
        public const float FlagSize = 7.5f, Back = 5.5f, Aura = 7f;

        static readonly WarClass[] Japan =
        {
            new WarClass { Name = "Samurai", Blurb = "Katana, thick armour", First = WeaponId.Katana, Second = WeaponId.Knife, Hp = 150, Speed = 0.95f, Hat = "Kabuto", Coat = "SamuraiArmour" },
            new WarClass { Name = "Musketeer", Blurb = "One shot, then the blade", First = WeaponId.BoltRifle, Second = WeaponId.Knife, Hp = 90, Speed = 1.05f, Hat = "Jingasa", Coat = "SamuraiArmour" },
            new WarClass { Name = "Ronin", Blurb = "Sword and a revolver", First = WeaponId.Sword, Second = WeaponId.Revolver, Hp = 120, Speed = 1f, Hat = "Jingasa", Coat = "SamuraiArmour" },
            new WarClass { Name = "Ninja", Blurb = "Fast and quiet", First = WeaponId.Knife, Second = WeaponId.Katana, Hp = 75, Speed = 1.3f, Hat = "NinjaHood", Coat = "" },
            new WarClass { Name = "Banner Monk", Blurb = "Friends near your flag heal", First = WeaponId.Sword, Second = WeaponId.None, Hp = 120, Speed = 1f, Hat = "Jingasa", Coat = "SamuraiArmour", Banner = true, Heals = true },
        };
        static readonly WarClass[] Trench =
        {
            new WarClass { Name = "Rifleman", Blurb = "Slow, and it does not miss", First = WeaponId.BoltRifle, Second = WeaponId.Pistol, Hp = 100, Speed = 1f, Hat = "FieldHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Machine Gunner", Blurb = "Slow, loud, a lot of bullets", First = WeaponId.Minigun, Second = WeaponId.Knife, Hp = 130, Speed = 0.8f, Hat = "FieldHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Stormer", Blurb = "Shotgun, first over the top", First = WeaponId.Shotgun, Second = WeaponId.Knife, Hp = 120, Speed = 1.15f, Hat = "FieldHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Sharpshooter", Blurb = "One shot at a time", First = WeaponId.Sniper, Second = WeaponId.Revolver, Hp = 80, Speed = 1f, Hat = "FieldHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Medic", Blurb = "Friends near you heal", First = WeaponId.Smg, Second = WeaponId.None, Hp = 100, Speed = 1.1f, Hat = "FieldHelmet", Coat = "FieldVest", Heals = true },
        };
        static readonly WarClass[] Legion =
        {
            new WarClass { Name = "Horseman", Blurb = "A horse and a sword", First = WeaponId.Sword, Second = WeaponId.Knife, Hp = 120, Speed = 1f, Hat = "LegionHelmet", Coat = "LegionArmour", Horse = true },
            new WarClass { Name = "Legionary", Blurb = "Sword and a big shield", First = WeaponId.Sword, Second = WeaponId.None, Hp = 140, Speed = 0.95f, Hat = "LegionHelmet", Coat = "LegionArmour", Shield = true },
            new WarClass { Name = "Scout", Blurb = "Two knives and quick hands", First = WeaponId.Knife, Second = WeaponId.Sword, Hp = 85, Speed = 1.25f, Hat = "", Coat = "LegionArmour" },
            new WarClass { Name = "Veteran", Blurb = "A long blade, slow feet", First = WeaponId.Katana, Second = WeaponId.Knife, Hp = 130, Speed = 0.95f, Hat = "LegionHelmet", Coat = "LegionArmour" },
            new WarClass { Name = "Standard Bearer", Blurb = "Friends near your flag heal", First = WeaponId.Sword, Second = WeaponId.None, Hp = 130, Speed = 1f, Hat = "LegionHelmet", Coat = "LegionArmour", Banner = true, Heals = true },
        };
        static readonly WarClass[] Castle =
        {
            new WarClass { Name = "Knight", Blurb = "Sword, shield, a lot of iron", First = WeaponId.Sword, Second = WeaponId.None, Hp = 155, Speed = 0.9f, Hat = "GreatHelm", Coat = "Tabard", Shield = true },
            new WarClass { Name = "Scout", Blurb = "A knife, and gone again", First = WeaponId.Knife, Second = WeaponId.Sword, Hp = 90, Speed = 1.25f, Hat = "KettleHat", Coat = "Tabard" },
            new WarClass { Name = "Headsman", Blurb = "Slow. One hit is enough", First = WeaponId.Katana, Second = WeaponId.Cleaver, Hp = 140, Speed = 0.9f, Hat = "KettleHat", Coat = "Tabard" },
            new WarClass { Name = "Horseman", Blurb = "A horse and a sword", First = WeaponId.Sword, Second = WeaponId.Knife, Hp = 125, Speed = 1f, Hat = "GreatHelm", Coat = "Tabard", Horse = true },
            new WarClass { Name = "Banner Bearer", Blurb = "Friends near your flag heal", First = WeaponId.Sword, Second = WeaponId.None, Hp = 125, Speed = 1f, Hat = "KettleHat", Coat = "Tabard", Banner = true, Heals = true },
        };
        static readonly WarClass[] Desert =
        {
            new WarClass { Name = "Soldier", Blurb = "Rifle and a pistol", First = WeaponId.Rifle, Second = WeaponId.Pistol, Hp = 110, Speed = 1f, Hat = "DustHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Gunner", Blurb = "Slow, loud, a lot of bullets", First = WeaponId.Minigun, Second = WeaponId.Knife, Hp = 135, Speed = 0.8f, Hat = "DustHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Breacher", Blurb = "Shotgun, through the door first", First = WeaponId.Shotgun, Second = WeaponId.Pistol, Hp = 120, Speed = 1.1f, Hat = "DustHelmet", Coat = "FieldVest" },
            new WarClass { Name = "Sniper", Blurb = "One shot at a time", First = WeaponId.Sniper, Second = WeaponId.Silenced, Hp = 80, Speed = 1f, Hat = "DustScarf", Coat = "FieldVest" },
            new WarClass { Name = "Medic", Blurb = "Friends near you heal", First = WeaponId.Smg, Second = WeaponId.None, Hp = 100, Speed = 1.1f, Hat = "DustHelmet", Coat = "FieldVest", Heals = true },
        };

        public static readonly string[] Maps = { "war_japan", "war_trench", "war_ancient", "war_castle", "war_beach", "war_desert" };
        public static bool Has(string map) => Array.IndexOf(Maps, map) >= 0;
        public static IReadOnlyList<WarClass> Of(string map) => map == "war_trench" || map == "war_beach" ? Trench : map == "war_ancient" ? Legion : map == "war_castle" ? Castle : map == "war_desert" ? Desert : Japan;
        public static WarClass Get(string map, int i) { var all = Of(map); return all[i >= 0 && i < all.Count ? i : 0]; }
        /// <summary>The two sides, by the colour they wear.</summary>
        public static string SideName(int side) => side == 0 ? "RED" : "BLUE";

        // One byte says which side somebody's on and what they are.
        public static byte Pack(int side, int cls) => (byte)(side & 1 | (cls & 15) << 4);
        public static int SideOf(byte team) => team & 1;
        public static int ClassOf(byte team) => team >> 4;

        /// <summary>A bot's class: a bit of everything.</summary>
        public static int BotClass(string map, int n) { int[] mix = { 0, 1, 2, 0, 3, 1, 2, 4, 0, 1, 2, 3, 0, 2, 1 }; return mix[Math.Abs(n) % mix.Length]; }
    }

    /// <summary>The flags and the tickets.</summary>
    public sealed class Battle
    {
        /// <summary>-100 = all red, 100 = all blue.</summary>
        public readonly float[] Flags = new float[War.Flags];
        public readonly float[] Left = { War.Tickets, War.Tickets };
        const float Turn = 22f, Drain = 0.42f;

        /// <summary>0 red, 1 blue, -1 nobody's yet.</summary>
        public int Owner(int flag) => Flags[flag] <= -60f ? 0 : Flags[flag] >= 60f ? 1 : -1;
        public int Held(int side) => Enumerable.Range(0, War.Flags).Count(i => Owner(i) == side);

        /// <summary>So many reds and blues stand at this flag. Returns the side that just took it, or -1.</summary>
        public int Stand(int flag, int red, int blue, float dt)
        {
            int was = Owner(flag), more = blue - red;
            if (more == 0) return -1;
            float speed = Turn * Math.Min(3, Math.Abs(more)) * 0.5f;
            Flags[flag] = Math.Max(-100f, Math.Min(100f, Flags[flag] + Math.Sign(more) * speed * dt));
            int now = Owner(flag);
            return now != was && now >= 0 ? now : -1;
        }

        public void Tick(float dt)
        {
            int d = Held(1) - Held(0);
            if (d != 0) Lose(d > 0 ? 0 : 1, Math.Abs(d) * Drain * dt);
        }
        public void Lose(int side, float n) => Left[side] = Math.Max(0f, Left[side] - n);

        /// <summary>The side that has won, or -1. Out of time: whoever has more left.</summary>
        public int Winner(bool timeUp)
        {
            if (Left[0] <= 0f && Left[1] <= 0f) return Held(1) > Held(0) ? 1 : 0;
            if (Left[0] <= 0f) return 1;
            if (Left[1] <= 0f) return 0;
            return !timeUp ? -1 : Left[1] > Left[0] ? 1 : 0;
        }

        public string Text => string.Join(",", Flags.Select(f => ((int)Math.Round(f)).ToString()));
        public int Score => (int)Math.Ceiling(Left[0]) * 1000 + (int)Math.Ceiling(Left[1]);
        public static float[] Read(string text)
        {
            var f = new float[War.Flags];
            var p = (text ?? "").Split(',');
            for (int i = 0; i < f.Length && i < p.Length; i++) float.TryParse(p[i], out f[i]);
            return f;
        }
    }
}
