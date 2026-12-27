using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    public enum GameMode
    {
        BotIsMonster, BeTheMonster, Sandbox, PvP, PvE, DontSplash,
        RussianRoulette, ChessBattle, Infection, HideAndSeek, KingOfTheHill, Story, Blackout,
        Race, Football, Skiing, Siege, Agent, Helper,
        War,
        // The small ones (Modes/Parties.cs): all of them after Duel.
        Duel, GunGame, Juggernaut, CaptureBanana, HotPotato, Heist, Sumo, Parkour, BossFight, LastMonkey, Derby, OpenWorld, Cheated, PipeDreams, Ultras, Band, Pirates, Cabin, Police, Royale, Wilds, Snowball, Talent, Backrooms, General
    }

    /// <summary>The tabs on the lobby screen.</summary>
    public enum ModeGroup { Scary, Fights, Sport, Crazy }

    public sealed class ModeInfo
    {
        public ModeGroup Group { get; }
        public GameMode Mode { get; }
        public string Name { get; }
        public string Blurb { get; }
        public bool Playable { get; }
        public bool AllowedInPublic { get; }

        public ModeInfo(GameMode mode, string name, string blurb, ModeGroup group, bool playable = true, bool allowedInPublic = true)
        {
            Group = group;
            Mode = mode; Name = name; Blurb = blurb; Playable = playable; AllowedInPublic = allowedInPublic;
        }
    }

    public static class ModeCatalog
    {
        public static readonly IReadOnlyList<ModeInfo> All = new[]
        {
            new ModeInfo(GameMode.Story, "Story", "Do every objective, then escape.", ModeGroup.Scary),
            new ModeInfo(GameMode.BotIsMonster, "Bot is Monster", "A monster hunts everyone. Last 2 minutes to win.", ModeGroup.Scary),
            new ModeInfo(GameMode.BeTheMonster, "Be the Monster", "One of you is the monster. Catch every monkey.", ModeGroup.Scary),
            new ModeInfo(GameMode.Blackout, "Blackout", "Pitch black, and one of you might be the monster. Find the fuses.", ModeGroup.Scary),
            new ModeInfo(GameMode.Infection, "Infection", "Get touched and you turn. Last clean monkey wins.", ModeGroup.Scary),
            new ModeInfo(GameMode.PvP, "PvP", "Guns, abilities and headshots. First to 10.", ModeGroup.Fights),
            new ModeInfo(GameMode.PvE, "PvE Waves", "Everyone against 6 waves of monsters.", ModeGroup.Fights),
            new ModeInfo(GameMode.ChessBattle, "Chess Battle", "Move like your piece, shoot like a maniac.", ModeGroup.Fights),
            new ModeInfo(GameMode.DontSplash, "Don't Splash", "The water's rising. Climb or get splashed.", ModeGroup.Crazy),
            new ModeInfo(GameMode.RussianRoulette, "Russian Roulette", "One gun, one bullet. Your head or theirs?", ModeGroup.Crazy),
            new ModeInfo(GameMode.HideAndSeek, "Hide & Seek", "Hide, or turn into a crate. Don't move.", ModeGroup.Crazy),
            new ModeInfo(GameMode.KingOfTheHill, "King of the Hill", "Hold the glowing hill to score.", ModeGroup.Fights),
            new ModeInfo(GameMode.Siege, "Siege", "Attack or defend: two bombs, or a hostage.", ModeGroup.Fights),
            new ModeInfo(GameMode.War, "War", "Fifteen against fifteen. Take the flags, pick your class.", ModeGroup.Fights),
            new ModeInfo(GameMode.General, "The General", "A war on a table. Move your armies, then fight the battles yourself. It remembers.", ModeGroup.Fights),
            new ModeInfo(GameMode.Duel, "1v1", "Same gun for both. First to five.", ModeGroup.Fights),
            new ModeInfo(GameMode.GunGame, "Gun Game", "Every kill, a new gun. The last one's a frying pan.", ModeGroup.Fights),
            new ModeInfo(GameMode.Juggernaut, "Juggernaut", "One of you is huge. Bring it down and it's your turn.", ModeGroup.Fights),
            new ModeInfo(GameMode.Ultras, "Ultras Clash", "Blue side, green side, ten each. Fists, flares and flags.", ModeGroup.Fights),
            new ModeInfo(GameMode.CaptureBanana, "Capture the Banana", "Two teams, two golden bananas. Steal theirs.", ModeGroup.Fights),
            new ModeInfo(GameMode.LastMonkey, "Last Monkey Standing", "One life, guns on the ground, and the circle shrinks.", ModeGroup.Fights),
            new ModeInfo(GameMode.Agent, "Agent", "Blend in with the monkeys. Take out your targets, quietly.", ModeGroup.Scary),
            new ModeInfo(GameMode.Helper, "Monster's Helper", "One of the monkeys works for the monster.", ModeGroup.Scary),
            new ModeInfo(GameMode.BossFight, "Boss Fight", "Everybody against one monster. It's a big one.", ModeGroup.Scary),
            new ModeInfo(GameMode.Cheated, "You Cheated", "A red hallway without an end, and all of them behind you.", ModeGroup.Scary),
            new ModeInfo(GameMode.Backrooms, "The Way Out", "You wake up in Level 0. Find the way out. Then the next one. It remembers how far you got.", ModeGroup.Scary),
            new ModeInfo(GameMode.PipeDreams, "Don't Look Back", "Footsteps behind you. A hand round the corner. Then: HIDE.", ModeGroup.Scary),
            new ModeInfo(GameMode.Band, "Play Or Die", "You wake up on a stage. Somebody behind the curtain wants music.", ModeGroup.Scary),
            new ModeInfo(GameMode.OpenWorld, "Open World", "Two islands: jobs, shops, a bank to rob, gangs and a plane.", ModeGroup.Crazy),
            new ModeInfo(GameMode.Cabin, "Last Winter", "A cabin, five nights, no bots. Board up the windows. Krampus is coming", ModeGroup.Scary),
            new ModeInfo(GameMode.Police, "Nothing To See Here", "Hide it before the police come, and act normal", ModeGroup.Crazy),
            new ModeInfo(GameMode.Wilds, "The Wilds", "Punch a tree. Build a house. Light the gate. A new island every time", ModeGroup.Crazy),
            new ModeInfo(GameMode.Royale, "Banana Royale", "25 monkeys jump out of a plane. One walks home", ModeGroup.Fights),
            new ModeInfo(GameMode.Pirates, "Pirates", "Your own ship. Something new every minute. How long do you last?", ModeGroup.Crazy),
            new ModeInfo(GameMode.Snowball, "Snowball Fight", "Red against blue. Three hits and you're a snowman.", ModeGroup.Fights),
            new ModeInfo(GameMode.Talent, "Talent Show", "Your turn on the stage. Talk, sing, or see what's in the hat.", ModeGroup.Crazy),
            new ModeInfo(GameMode.HotPotato, "Hot Potato", "It's going to blow. Give it to somebody else.", ModeGroup.Crazy),
            new ModeInfo(GameMode.Heist, "Heist", "Crack the vault and fill the van.", ModeGroup.Crazy),
            new ModeInfo(GameMode.Derby, "Demolition Derby", "Ram them until only you still drive.", ModeGroup.Crazy),
            new ModeInfo(GameMode.Sumo, "Sumo", "No guns, one ring. Push them off.", ModeGroup.Sport),
            new ModeInfo(GameMode.Parkour, "Parkour Race", "Climb from block to block, high up in the sky.", ModeGroup.Sport),
            new ModeInfo(GameMode.Race, "Race", "Go-karts. Three laps, green arrows, no brakes.", ModeGroup.Sport),
            new ModeInfo(GameMode.Football, "Football", "Boots instead of hands. Five a side, first to 5.", ModeGroup.Sport),
            new ModeInfo(GameMode.Skiing, "Skiing", "Skis instead of hands, and far too fast.", ModeGroup.Sport),
            new ModeInfo(GameMode.Sandbox, "Sandbox", "Spawn, weld, spin, explode.", ModeGroup.Crazy, allowedInPublic: false),
        };

        public static ModeInfo Get(GameMode mode) => All.First(m => m.Mode == mode);
        public static List<ModeInfo> In(ModeGroup g) => All.Where(m => m.Group == g && m.Mode != GameMode.Story && m.Playable).ToList();

        /// <summary>Up to <paramref name="count"/> random modes a public room can play on this map.</summary>
        public static List<ModeInfo> CandidatesFor(string map, Random rng, int count = 4)
        {
            var info = MapCatalog.Get(map);
            return All.Where(m => m.Playable && m.AllowedInPublic && m.Mode != GameMode.Story && info.Fits(m.Mode)).OrderBy(_ => rng.Next()).Take(count).ToList();
        }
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

        static readonly string[] BigOnes = { "island", "town", "glasgow", "newyork", "paris", "egypt", "airfield", "war_trench", "war_japan", "volcano" };
        /// <summary>Made for one mode only.</summary>
        bool Own => Id == "club" || Id == "highseas" || Id == "cabin" || Id == "wilds" || Id == "backrooms_run" || Id == "sumo" || Id == "skycourse" || Id == "derby" || Id == "backrooms_ocean" || Id == "warroom";

        /// <summary>Empty list = every mode except the ones that have their own maps.</summary>
        public bool Fits(GameMode mode)
        {
            if (mode == GameMode.Sandbox) return Id != "hub"; // you can build anywhere
            if (mode == GameMode.Backrooms) return Id == "backrooms"; // it starts there and goes on by itself (WayOut)
            if (Id.StartsWith("arena_")) return mode == GameMode.Duel || mode == GameMode.PvP || mode == GameMode.GunGame || mode == GameMode.HotPotato || mode == GameMode.Juggernaut;
            if (mode == GameMode.Siege) return !Own && !War.Has(Id) && Id != "hub" && Id != "mountain" && Id != "chessboard" && Id != "island" && !Id.StartsWith("raceway_"); // any map with doors, walls or something like it
            if (mode == GameMode.Agent) return Id == "town" || Fits(GameMode.BotIsMonster);
            if (mode == GameMode.Helper) return Fits(GameMode.BotIsMonster);
            if (mode == GameMode.Ultras) return Id == "stadium" || !Own && !War.Has(Id) && Fits(GameMode.CaptureBanana);
            if (mode == GameMode.Police) return Id == "town" || Id == "glasgow" || Id == "newyork" || Id == "paris"; // somewhere with neighbours
            if (mode == GameMode.Royale) return Array.IndexOf(BigOnes, Id) >= 0; // it takes room
            if (mode == GameMode.Snowball) return Id == "snowforts" || Id == "war_japan"; // somewhere with snow
            if (mode == GameMode.PipeDreams) return Id == "backrooms_pipes"; // it needs the doors
            if (_only.Length > 0) return Array.IndexOf(_only, mode) >= 0;
            switch (mode)
            {
                case GameMode.ChessBattle:
                case GameMode.Story:
                case GameMode.RussianRoulette:
                case GameMode.DontSplash:
                case GameMode.OpenWorld:
                case GameMode.Cheated:
                case GameMode.Pirates:
                case GameMode.Wilds:
                case GameMode.Cabin:
                case GameMode.Duel:
                case GameMode.Sumo:
                case GameMode.Parkour:
                case GameMode.Derby:
                case GameMode.Race:
                case GameMode.Football:
                case GameMode.War:
                case GameMode.Skiing: return false;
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
            GameMode.HideAndSeek, GameMode.KingOfTheHill, GameMode.DontSplash, GameMode.Blackout, GameMode.GunGame, GameMode.Juggernaut,
            GameMode.CaptureBanana, GameMode.HotPotato, GameMode.Heist, GameMode.BossFight, GameMode.LastMonkey,
        };

        static readonly GameMode[] Battlefield = { GameMode.War, GameMode.CaptureBanana, GameMode.LastMonkey, GameMode.PvP, GameMode.PvE, GameMode.KingOfTheHill };

        public static readonly IReadOnlyList<MapInfo> All = new[]
        {
            new MapInfo("hub", "Hub", true, GameMode.Story), // never offered in votes: Story has a fixed order
            new MapInfo("school", "School", true),
            new MapInfo("parkinglot", "Parking Lot", true),
            new MapInfo("backrooms", "Backrooms", true),
            new MapInfo("backrooms_pool", "The Pools", true),
            new MapInfo("backrooms_pipes", "Pipe Dreams", true),
            new MapInfo("backrooms_party", "The Party", true),
            new MapInfo("backrooms_zone", "Level 1", true),
            new MapInfo("backrooms_power", "Electrical Station", true),
            new MapInfo("backrooms_office", "Abandoned Office", true),
            new MapInfo("backrooms_hotel", "Terror Hotel", true),
            new MapInfo("backrooms_dark", "Lights Out", true, GameMode.BotIsMonster, GameMode.BeTheMonster, GameMode.Infection, GameMode.HideAndSeek, GameMode.Blackout),
            new MapInfo("backrooms_ocean", "The Dark Sea", true, GameMode.Backrooms),
            new MapInfo("backrooms_suburbs", "The Suburbs", true),
            new MapInfo("backrooms_wheat", "Field of Wheat", true),
            new MapInfo("backrooms_dream", "Dream Core", true),
            new MapInfo("backrooms_garage", "The Car Park", true),
            new MapInfo("backrooms_run", "You Cheated", true, GameMode.Cheated),
            new MapInfo("mineshaft", "Mineshaft", true),
            new MapInfo("mall", "Abandoned Mall", true),
            new MapInfo("moonbase", "Moon Base", true),
            new MapInfo("treehouse", "Jungle Treehouse", true, Tall),
            new MapInfo("rooftops", "Night Rooftops", true, Tall),
            new MapInfo("pirateship", "Pirate Ship", true, Tall),
            new MapInfo("town", "Town", true, GameMode.Sandbox),
            new MapInfo("chessboard", "Chess Board", true, GameMode.ChessBattle),
            new MapInfo("watertowers", "Water Towers", true, Tall.Where(m => m != GameMode.DontSplash).ToArray()),
            new MapInfo("collider", "Particle Accelerator", true),
            new MapInfo("beach", "Banana Bay", true),
            new MapInfo("snowforts", "Snow Forts", true, GameMode.Snowball, GameMode.PvP, GameMode.PvE, GameMode.CaptureBanana, GameMode.KingOfTheHill, GameMode.HideAndSeek, GameMode.LastMonkey, GameMode.GunGame,
                GameMode.Juggernaut, GameMode.Infection, GameMode.BotIsMonster, GameMode.BeTheMonster, GameMode.HotPotato),
            new MapInfo("paris", "Eiffel Tower", true, Tall),
            new MapInfo("newyork", "New York", true, Tall),
            new MapInfo("glasgow", "Duke Street", true, Tall.Where(m => m != GameMode.DontSplash).ToArray()),
            new MapInfo("egypt", "Pyramids", true, Tall),
            new MapInfo("stadium", "Banana Stadium", true, GameMode.Football),
            new MapInfo("mountain", "Mount Nose", true, GameMode.Skiing),
            new MapInfo("raceway", "Raceway", true, GameMode.Race),
            new MapInfo("hospital", "St. Nose Hospital", true),
            new MapInfo("train", "Banana Express", true, GameMode.PvP, GameMode.GunGame, GameMode.HotPotato, GameMode.LastMonkey, GameMode.Duel, GameMode.Juggernaut),
            new MapInfo("volcano", "Volcano Temple", true),
            new MapInfo("waterpark", "Splash Banana", true),
            new MapInfo("themepark", "Peel Land", true),
            new MapInfo("station", "Station Peel", true),
            new MapInfo("airport", "Banana International", true),
            new MapInfo("airfield", "Dead Airfield", true),
            new MapInfo("island", "Banana Island", true, GameMode.OpenWorld, GameMode.PvP, GameMode.LastMonkey, GameMode.CaptureBanana, GameMode.HideAndSeek),
            new MapInfo("arena_dojo", "Moon Dojo", true),
            new MapInfo("arena_pit", "The Pit", true),
            new MapInfo("arena_yard", "Container Yard", true),
            new MapInfo("wilds", "The Wilds", true, GameMode.Wilds),
            new MapInfo("cabin", "The Cabin", true, GameMode.Cabin),
            new MapInfo("highseas", "The High Seas", true, GameMode.Pirates),
            new MapInfo("club", "The Basement Club", true, GameMode.Band),
            new MapInfo("theatre", "The Grand Theatre", true, GameMode.Talent),
            new MapInfo("sumo", "Sumo Lake", true, GameMode.Sumo),
            new MapInfo("skycourse", "Banana Climb", true, GameMode.Parkour),
            new MapInfo("derby", "The Bowl", true, GameMode.Derby),
            new MapInfo("raceway_neon", "Neon City", true, GameMode.Race),
            new MapInfo("raceway_jungle", "Jungle Run", true, GameMode.Race),
            new MapInfo("raceway_ice", "Ice Ring", true, GameMode.Race),
            new MapInfo("war_japan", "Frozen Shrine", true, Battlefield),
            new MapInfo("war_trench", "No Monkey's Land", true, Battlefield),
            new MapInfo("war_ancient", "Legion Fields", true, Battlefield),
            new MapInfo("war_castle", "Two Castles", true, Battlefield),
            new MapInfo("war_beach", "Landing Day", true, Battlefield),
            new MapInfo("war_desert", "Dust Town", true, Battlefield),
            new MapInfo("warroom", "The War Room", true, GameMode.General),
            new MapInfo("saloon", "Banana Saloon", true, GameMode.RussianRoulette, GameMode.BotIsMonster, GameMode.BeTheMonster, GameMode.Infection, GameMode.PvP, GameMode.PvE,
                GameMode.HideAndSeek, GameMode.KingOfTheHill, GameMode.Blackout),
        };

        public static MapInfo Get(string id) => All.First(m => m.Id == id);
        public static bool Exists(string id) => All.Any(m => m.Id == id);

        /// <summary>Story levels in order: 1 School, 2 Parking Lot, 3 Backrooms.</summary>
        public static readonly string[] StoryLevels = { "school", "parkinglot", "backrooms" };

        /// <summary>Every built map that suits the mode.</summary>
        /// <summary>Can you shoot holes in it? (Sandbox.) The pipes go on for ever: there's nothing behind their walls.</summary>
        public static bool Breaks(string map) => map != "backrooms_pipes" && map != "backrooms_run" && map != "hub";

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

        /// <summary>
        /// The maps a public room votes between. At most one of them only has a mode or two (the chess board, the stadium, the town),
        /// or the vote for a mode would often have nothing to choose.
        /// </summary>
        public static List<MapInfo> VoteMaps(Random rng, int count = 4)
        {
            Func<MapInfo, int> modes = m => ModeCatalog.All.Count(x => x.AllowedInPublic && x.Mode != GameMode.Story && m.Fits(x.Mode));
            var pool = All.Where(m => m.Built && m.Id != "hub" && modes(m) > 0).OrderBy(_ => rng.Next()).ToList();
            var special = pool.Where(m => modes(m) < 4).Take(1).ToList();
            var list = pool.Where(m => modes(m) >= 4).Take(count).ToList();
            if (special.Count > 0 && list.Count == count && rng.Next(2) == 0) list[rng.Next(count)] = special[0];
            return list;
        }
    }

    public enum MonsterKind { Brute, Crawler, Statue, Mimic, Wilt, OreGolem, Swarm, BunBun, Hollow, Gnash, Umbra, Sporeback, Shard, Cinder,
        Stitches, Longneck, Clown, Diver, Conductor, Bacteria, Partygoer, Wyrm, Lurch, Warden, Krampus, Wendigo }

    public sealed class MonsterInfo
    {
        public MonsterKind Kind { get; }
        public string Name { get; }
        public string Tip { get; }
        /// <summary>What only this one can do: its name, and how to use it when you play it.</summary>
        public string Perk { get; }
        public string PerkTip { get; }
        /// <summary>Seconds before a player can use it again; 0 = it just works all the time.</summary>
        public float PerkWait { get; }
        public float Speed { get; }
        public float Reach { get; }
        public int Hp { get; }
        public MonsterInfo(MonsterKind kind, string name, float speed, float reach, int hp, string tip, string perk, string perkTip, float perkWait = 0f)
        { Kind = kind; Name = name; Speed = speed; Reach = reach; Hp = hp; Tip = tip; Perk = perk; PerkTip = perkTip; PerkWait = perkWait; }
    }

    public static class Monsters
    {
        public static readonly IReadOnlyList<MonsterInfo> All = new[]
        {
            new MonsterInfo(MonsterKind.Brute, "Brute", 3.2f, 1.75f, 220, "Huge arms, long reach.", "Long arms", "Your arms reach twice as far. Smash the ground to knock everybody over", 8f),
            new MonsterInfo(MonsterKind.Crawler, "Crawler", 4.6f, 1.05f, 120, "Fast and low. It jumps at you.", "Pounce", "Leap where you're looking", 4f),
            new MonsterInfo(MonsterKind.Statue, "Statue", 7f, 1.1f, 260, "Only moves when nobody looks at it.", "Unseen", "The longer nobody looks at you, the faster you get"),
            new MonsterInfo(MonsterKind.Mimic, "Mimic", 3.7f, 1.0f, 120, "Looks just like one of you.", "Steal a face", "Turn into a copy of the nearest monkey", 6f),
            new MonsterInfo(MonsterKind.Wilt, "Wilt", 2.6f, 1.2f, 160, "Pulls you in with a vine.", "Vine", "Throw a vine at a monkey and pull it in", 5f),
            new MonsterInfo(MonsterKind.OreGolem, "Ore Golem", 2.8f, 1.5f, 480, "Slow, and hard as rock. Mining wakes it.", "Boulder", "Throw a boulder. Shots only half hurt you", 5f),
            new MonsterInfo(MonsterKind.Swarm, "Swarm", 4.2f, 0.9f, 60, "Flies. Can't be blocked by stairs or ledges.", "Frenzy", "You always fly. Go twice as fast for 3 seconds", 9f),
            new MonsterInfo(MonsterKind.BunBun, "Bun-Bun", 3.0f, 0f, 9999, "So cute! Nothing can go wrong.", "Hide, then hatch", "Small and harmless... until you let The Hollow out. Hold the button to turn back"),
            new MonsterInfo(MonsterKind.Hollow, "The Hollow", 5.0f, 1.9f, 300, "It came out of the bunny.", "Scream", "Everybody near you slows down and their lights go out", 12f),
            new MonsterInfo(MonsterKind.Gnash, "Gnash", 4.4f, 1.3f, 280, "It lives in the mine and it's always hungry. Don't stop running.", "Echo", "You hear where everybody is, right through walls", 7f),
            new MonsterInfo(MonsterKind.Umbra, "Umbra", 3.4f, 1.6f, 400, "Black fog full of hands. Light hardly works in it.", "Darkness", "You leave a trail of dark that never ends. Swallow the light around you", 10f),
            new MonsterInfo(MonsterKind.Sporeback, "Sporeback", 3.4f, 1.6f, 360, "A walking garden. Everything on its back is alive.", "Spores", "A cloud of spores: whoever breathes it in gets slow and sees funny", 8f),
            new MonsterInfo(MonsterKind.Shard, "Shard", 4.9f, 1.4f, 240, "Thin ice with a bad temper. You hear it before you see it.", "Ice spikes", "Spikes shoot out of the ground where you're looking", 6f),
            new MonsterInfo(MonsterKind.Cinder, "Cinder", 3.0f, 1.8f, 560, "It sleeps in fire. Don't let it breathe on you.", "Fire breath", "Breathe fire at whoever is in front of you", 7f),
            new MonsterInfo(MonsterKind.Stitches, "Stitches", 3.6f, 1.5f, 260, "Sewn together from whatever was left over. It kept the needle.", "Needle and thread", "Sew a monkey to the spot for a moment", 7f),
            new MonsterInfo(MonsterKind.Longneck, "Longneck", 4.1f, 1.3f, 200, "It looks over walls. The neck comes first, the rest follows.", "Stretch", "Your neck shoots out and bites from 8 metres away", 5f),
            new MonsterInfo(MonsterKind.Clown, "Giggles", 3.5f, 1.6f, 320, "Everybody's birthday. The smile isn't painted on.", "Balloon", "Throw a balloon that blows everybody off their hands", 6f),
            new MonsterInfo(MonsterKind.Diver, "The Diver", 2.9f, 1.6f, 420, "He went down a hundred years ago. Somebody pulled him back up.", "Undertow", "Everybody within 10 metres gets dragged to you", 9f),
            new MonsterInfo(MonsterKind.Conductor, "The Conductor", 3.8f, 1.6f, 300, "Tickets, please. Listen for the whistle.", "All aboard", "A ghost train drives through wherever you look", 9f),
            new MonsterInfo(MonsterKind.Bacteria, "Bacteria", 4.8f, 1.5f, 260, "What grows behind the wallpaper. It heard you.", "Skewers and roots", "Stab people with your fingers: they stay on. The button makes wires grow that hold people", 7f),
            new MonsterInfo(MonsterKind.Partygoer, "Partygoer", 4.0f, 1.4f, 240, "It's so happy you came. It can't see you under a table.", "Balloons", "Let go of seven balloons. Whoever one pops on has to dance", 9f),
            new MonsterInfo(MonsterKind.Wyrm, "Whispering Wyrm", 5.4f, 1.6f, 520, "Ten metres of it, and it never stops. It's blind: creep, and don't say a word.", "Whisper", "The lights go out all around you and everybody hears it", 12f),
            new MonsterInfo(MonsterKind.Lurch, "Lurch", 5.1f, 1.4f, 240, "Once it has seen you it keeps running. Get out of its sight and stay there.", "Sprint", "Run almost twice as fast for 4 seconds", 8f),
            new MonsterInfo(MonsterKind.Warden, "The Warden", 3.3f, 2.2f, 900, "It shuts the door behind you.", "Judgement", "Lightning strikes three spots around you. Everybody sees where", 9f),
            new MonsterInfo(MonsterKind.Krampus, "Krampus", 3.9f, 1.8f, 480, "You've been on the list all year. He's got a sack.", "Tongue", "Catch whoever you look at by the ankles and pull them in", 7f),
            new MonsterInfo(MonsterKind.Wendigo, "Wendigo", 5.2f, 1.6f, 320, "It was hungry before you were born. It smells people through walls.", "Howl", "See everybody near you through the walls, and freeze them for a moment", 11f),
        };
        public static MonsterInfo Get(MonsterKind k) => All.First(m => m.Kind == k);
        /// <summary>Monsters you can pick in Be the Monster (The Hollow only comes out of Bun-Bun, and the Ore Golem never leaves the mineshaft).</summary>
        public static readonly MonsterKind[] Pickable =
        {
            MonsterKind.Brute, MonsterKind.Crawler, MonsterKind.Statue, MonsterKind.Mimic,
            MonsterKind.Wilt, MonsterKind.Swarm, MonsterKind.BunBun, MonsterKind.Gnash, MonsterKind.Umbra,
            MonsterKind.Sporeback, MonsterKind.Shard, MonsterKind.Cinder,
            MonsterKind.Stitches, MonsterKind.Longneck, MonsterKind.Clown, MonsterKind.Diver, MonsterKind.Conductor,
            MonsterKind.Bacteria, MonsterKind.Partygoer, MonsterKind.Wyrm, MonsterKind.Lurch, MonsterKind.Warden, MonsterKind.Krampus, MonsterKind.Wendigo,
        };
        public static MonsterKind Clamp(int kind) => kind >= 0 && kind < All.Count ? (MonsterKind)kind : MonsterKind.Brute;

        /// <summary>Who comes out when the lights go off.</summary>
        public static MonsterKind ForBlackout(Random rng)
        {
            var list = new[] { MonsterKind.Gnash, MonsterKind.Brute, MonsterKind.Crawler, MonsterKind.Hollow, MonsterKind.Longneck, MonsterKind.Stitches, MonsterKind.Lurch, MonsterKind.Wendigo };
            return list[rng.Next(list.Length)];
        }

        /// <summary>Some places have a monster of their own: whoever is the monster there, is that one, whatever they picked.</summary>
        public static MonsterKind? Lair(string map)
        {
            switch (map)
            {
                case "backrooms_pipes": return MonsterKind.Bacteria; // and it stalks (StalkerMode)
                case "backrooms_party": return MonsterKind.Partygoer;
                case "backrooms_pool": return MonsterKind.Wyrm;
                case "hospital": return MonsterKind.Stitches;
                case "themepark": return MonsterKind.Clown;
                case "waterpark": return MonsterKind.Diver;
                case "train": return MonsterKind.Conductor;
                default: return null;
            }
        }

        /// <summary>The bot monster a map uses when nobody picks one.</summary>
        public static MonsterKind DefaultFor(string map, Random rng)
        {
            switch (map)
            {
                case "backrooms": return MonsterKind.Statue;
                case "backrooms_pool": return MonsterKind.Wyrm;
                case "backrooms_pipes": return MonsterKind.Bacteria;
                case "backrooms_party": return MonsterKind.Partygoer;
                case "backrooms_zone": return MonsterKind.Crawler;
                case "backrooms_power": case "backrooms_dark": return MonsterKind.Gnash;
                case "backrooms_office": return MonsterKind.Mimic;
                case "backrooms_hotel": return MonsterKind.Longneck;
                case "backrooms_suburbs": return MonsterKind.Wendigo;
                case "backrooms_dream": return MonsterKind.Clown;
                case "backrooms_garage": return MonsterKind.Lurch;
                case "backrooms_wheat": return MonsterKind.Stitches;
                case "mineshaft": return MonsterKind.OreGolem;
                case "treehouse": return MonsterKind.Wilt;
                case "mall": return MonsterKind.BunBun;
                case "moonbase": return MonsterKind.Mimic;
                case "rooftops": return MonsterKind.Swarm;
                case "hospital": return MonsterKind.Stitches;
                case "themepark": return MonsterKind.Clown;
                case "waterpark": return MonsterKind.Diver;
                case "train": case "station": return MonsterKind.Conductor;
                case "airport": return MonsterKind.Longneck;
                case "airfield": return MonsterKind.Lurch;
                case "cabin": return rng.NextDouble() < 0.5 ? MonsterKind.Krampus : MonsterKind.Wendigo;
                case "mountain": return MonsterKind.Krampus;
                default: return rng.NextDouble() < 0.5 ? MonsterKind.Brute : MonsterKind.Crawler;
            }
        }
    }
}
