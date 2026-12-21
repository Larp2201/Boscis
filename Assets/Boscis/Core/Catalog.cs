using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    public enum GameMode
    {
        BotIsMonster, BeTheMonster, Sandbox, PvP, PvE, DontSplash,
        RussianRoulette, ChessBattle, Infection, HideAndSeek, KingOfTheHill, Story
    }

    public sealed class ModeInfo
    {
        public GameMode Mode { get; }
        public string Name { get; }
        public string Blurb { get; }
        public bool Playable { get; }
        public bool AllowedInPublic { get; }

        public ModeInfo(GameMode mode, string name, string blurb, bool playable = true, bool allowedInPublic = true)
        {
            Mode = mode; Name = name; Blurb = blurb; Playable = playable; AllowedInPublic = allowedInPublic;
        }
    }

    public static class ModeCatalog
    {
        public static readonly IReadOnlyList<ModeInfo> All = new[]
        {
            new ModeInfo(GameMode.Story, "Story", "Do every objective, then escape."),
            new ModeInfo(GameMode.BotIsMonster, "Bot is Monster", "A monster hunts everyone. Last 2 minutes to win."),
            new ModeInfo(GameMode.BeTheMonster, "Be the Monster", "One of you is the monster. Catch every monkey."),
            new ModeInfo(GameMode.Infection, "Infection", "Get touched and you turn. Last clean monkey wins."),
            new ModeInfo(GameMode.PvP, "PvP", "Guns, abilities and finishers. First to 10."),
            new ModeInfo(GameMode.PvE, "PvE Waves", "Everyone against 6 waves of monsters."),
            new ModeInfo(GameMode.ChessBattle, "Chess Battle", "Move like your piece, shoot like a maniac."),
            new ModeInfo(GameMode.DontSplash, "Don't Splash", "The water's rising. Climb or get splashed."),
            new ModeInfo(GameMode.RussianRoulette, "Russian Roulette", "Six chambers, one banana bomb. Pull or pass?"),
            new ModeInfo(GameMode.HideAndSeek, "Hide & Seek", "Hide, or turn into a crate. Don't move."),
            new ModeInfo(GameMode.KingOfTheHill, "King of the Hill", "Hold the glowing hill to score."),
            new ModeInfo(GameMode.Sandbox, "Sandbox", "Spawn, weld, spin, explode.", allowedInPublic: false),
        };

        public static ModeInfo Get(GameMode mode) => All.First(m => m.Mode == mode);
    }

    public sealed class MapInfo
    {
        public string Id { get; }
        public string Name { get; }
        public bool Built { get; }
        readonly GameMode[] _only;

        /// <param name="only">Modes this map suits. Empty = every ordinary mode.</param>
        public MapInfo(string id, string name, bool built, params GameMode[] only)
        {
            Id = id; Name = name; Built = built; _only = only ?? new GameMode[0];
        }

        /// <summary>Empty list = every mode except the ones that have their own maps.</summary>
        public bool Fits(GameMode mode)
        {
            if (_only.Length > 0) return Array.IndexOf(_only, mode) >= 0;
            switch (mode)
            {
                case GameMode.ChessBattle:
                case GameMode.Sandbox:
                case GameMode.Story:
                case GameMode.RussianRoulette:
                case GameMode.DontSplash: return false;
                default: return true;
            }
        }
    }

    public static class MapCatalog
    {
        // Tall maps with plenty to climb also suit Don't Splash.
        static readonly GameMode[] Tall =
        {
            GameMode.BotIsMonster, GameMode.BeTheMonster, GameMode.Infection, GameMode.PvP, GameMode.PvE,
            GameMode.HideAndSeek, GameMode.KingOfTheHill, GameMode.DontSplash,
        };

        public static readonly IReadOnlyList<MapInfo> All = new[]
        {
            new MapInfo("hub", "Hub", true, GameMode.Story), // never offered in votes: Story has a fixed order
            new MapInfo("school", "School", true),
            new MapInfo("parkinglot", "Parking Lot", true),
            new MapInfo("backrooms", "Backrooms", true),
            new MapInfo("mineshaft", "Mineshaft", true),
            new MapInfo("mall", "Abandoned Mall", true),
            new MapInfo("moonbase", "Moon Base", true),
            new MapInfo("treehouse", "Jungle Treehouse", true, Tall),
            new MapInfo("rooftops", "Night Rooftops", true, Tall),
            new MapInfo("pirateship", "Pirate Ship", true, Tall),
            new MapInfo("town", "Town", true, GameMode.Sandbox),
            new MapInfo("chessboard", "Chess Board", true, GameMode.ChessBattle),
            new MapInfo("saloon", "Banana Saloon", true, GameMode.RussianRoulette),
        };

        public static MapInfo Get(string id) => All.First(m => m.Id == id);
        public static bool Exists(string id) => All.Any(m => m.Id == id);

        /// <summary>Story levels in order: 1 School, 2 Parking Lot, 3 Backrooms.</summary>
        public static readonly string[] StoryLevels = { "school", "parkinglot", "backrooms" };

        /// <summary>Every built map that suits the mode.</summary>
        public static List<MapInfo> AllFor(GameMode mode) => All.Where(m => m.Built && m.Id != "hub" && m.Fits(mode)).ToList();

        /// <summary>Up to <paramref name="count"/> random built maps that suit the mode.</summary>
        public static List<MapInfo> CandidatesFor(GameMode mode, Random rng, int count = 3)
        {
            var pool = AllFor(mode);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            return pool.Take(count).ToList();
        }
    }

    public enum MonsterKind { Brute, Crawler, Statue, Mimic, Wilt, OreGolem, Swarm, BunBun, Hollow }

    public sealed class MonsterInfo
    {
        public MonsterKind Kind { get; }
        public string Name { get; }
        public string Tip { get; }
        public float Speed { get; }
        public float Reach { get; }
        public int Hp { get; }
        public MonsterInfo(MonsterKind kind, string name, float speed, float reach, int hp, string tip)
        { Kind = kind; Name = name; Speed = speed; Reach = reach; Hp = hp; Tip = tip; }
    }

    public static class Monsters
    {
        public static readonly IReadOnlyList<MonsterInfo> All = new[]
        {
            new MonsterInfo(MonsterKind.Brute, "Brute", 3.2f, 1.35f, 220, "Big arms, long reach."),
            new MonsterInfo(MonsterKind.Crawler, "Crawler", 4.6f, 1.05f, 120, "Fast and low."),
            new MonsterInfo(MonsterKind.Statue, "Statue", 7f, 1.1f, 260, "Only moves when nobody looks at it."),
            new MonsterInfo(MonsterKind.Mimic, "Mimic", 3.7f, 1.0f, 120, "Looks just like one of you."),
            new MonsterInfo(MonsterKind.Wilt, "Wilt", 2.6f, 1.2f, 160, "Pulls you in with a vine."),
            new MonsterInfo(MonsterKind.OreGolem, "Ore Golem", 2.8f, 1.5f, 320, "Slow. Wakes up when you mine near it."),
            new MonsterInfo(MonsterKind.Swarm, "Swarm", 4.2f, 0.9f, 60, "Flies. Can't be blocked by stairs or ledges."),
            new MonsterInfo(MonsterKind.BunBun, "Bun-Bun", 3.0f, 0f, 9999, "So cute! Nothing can go wrong."),
            new MonsterInfo(MonsterKind.Hollow, "The Hollow", 5.0f, 1.9f, 300, "It came out of the bunny."),
        };
        public static MonsterInfo Get(MonsterKind k) => All.First(m => m.Kind == k);
        /// <summary>Monsters you can pick in Be the Monster (The Hollow only comes out of Bun-Bun).</summary>
        public static readonly MonsterKind[] Pickable =
        {
            MonsterKind.Brute, MonsterKind.Crawler, MonsterKind.Statue, MonsterKind.Mimic,
            MonsterKind.Wilt, MonsterKind.OreGolem, MonsterKind.Swarm, MonsterKind.BunBun,
        };

        /// <summary>The bot monster a map uses when nobody picks one.</summary>
        public static MonsterKind DefaultFor(string map, Random rng)
        {
            switch (map)
            {
                case "backrooms": return MonsterKind.Statue;
                case "mineshaft": return MonsterKind.OreGolem;
                case "treehouse": return MonsterKind.Wilt;
                case "mall": return MonsterKind.BunBun;
                case "moonbase": return MonsterKind.Mimic;
                case "rooftops": return MonsterKind.Swarm;
                default: return rng.NextDouble() < 0.5 ? MonsterKind.Brute : MonsterKind.Crawler;
            }
        }
    }
}
