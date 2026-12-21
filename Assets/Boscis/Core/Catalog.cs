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
        public bool Playable { get; }
        public bool AllowedInPublic { get; }

        public ModeInfo(GameMode mode, string name, bool playable, bool allowedInPublic = true)
        {
            Mode = mode; Name = name; Playable = playable; AllowedInPublic = allowedInPublic;
        }
    }

    public static class ModeCatalog
    {
        public static readonly IReadOnlyList<ModeInfo> All = new[]
        {
            new ModeInfo(GameMode.Story, "Story", true),
            new ModeInfo(GameMode.BotIsMonster, "Bot is Monster", true),
            new ModeInfo(GameMode.BeTheMonster, "Be the Monster", true),
            new ModeInfo(GameMode.Infection, "Infection", false),
            new ModeInfo(GameMode.PvP, "PvP", false),
            new ModeInfo(GameMode.PvE, "PvE", false),
            new ModeInfo(GameMode.ChessBattle, "Chess Battle", false),
            new ModeInfo(GameMode.DontSplash, "Don't Splash", false),
            new ModeInfo(GameMode.RussianRoulette, "Russian Roulette", false),
            new ModeInfo(GameMode.HideAndSeek, "Hide & Seek", false),
            new ModeInfo(GameMode.KingOfTheHill, "King of the Hill", false),
            new ModeInfo(GameMode.Sandbox, "Sandbox", true, allowedInPublic: false),
        };

        public static ModeInfo Get(GameMode mode) => All.First(m => m.Mode == mode);
    }

    public sealed class MapInfo
    {
        public string Id { get; }
        public string Name { get; }
        public bool Built { get; }
        readonly GameMode[] _only;

        /// <param name="only">Modes this map suits. Empty = every mode except Chess Battle.</param>
        public MapInfo(string id, string name, bool built, params GameMode[] only)
        {
            Id = id; Name = name; Built = built; _only = only ?? new GameMode[0];
        }

        /// <summary>Empty list = every mode except Chess Battle, Sandbox and Story (they have their own maps).</summary>
        public bool Fits(GameMode mode) =>
            _only.Length == 0
                ? mode != GameMode.ChessBattle && mode != GameMode.Sandbox && mode != GameMode.Story
                : Array.IndexOf(_only, mode) >= 0;
    }

    public static class MapCatalog
    {
        public static readonly IReadOnlyList<MapInfo> All = new[]
        {
            new MapInfo("hub", "Hub", true, GameMode.Story), // never offered in votes: Story has a fixed order
            new MapInfo("school", "School", true),
            new MapInfo("parkinglot", "Parking Lot", true),
            new MapInfo("backrooms", "Backrooms", true),
            new MapInfo("town", "Town", true, GameMode.Sandbox),
            new MapInfo("treehouse", "Jungle Treehouse", false),
            new MapInfo("rooftops", "Night Rooftops", false),
            new MapInfo("mall", "Abandoned Mall", false),
            new MapInfo("moonbase", "Moon Base", false),
            new MapInfo("pirateship", "Pirate Ship", false),
            new MapInfo("chessboard", "Chess Board", false, GameMode.ChessBattle),
        };

        public static MapInfo Get(string id) => All.First(m => m.Id == id);

        /// <summary>Story levels in order: 1 School, 2 Parking Lot, 3 Backrooms.</summary>
        public static readonly string[] StoryLevels = { "school", "parkinglot", "backrooms" };

        /// <summary>Up to <paramref name="count"/> random built maps that suit the mode.</summary>
        public static List<MapInfo> CandidatesFor(GameMode mode, Random rng, int count = 3)
        {
            var pool = All.Where(m => m.Built && m.Id != "hub" && m.Fits(mode)).ToList();
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            return pool.Take(count).ToList();
        }
    }
}
