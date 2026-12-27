using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    /// <summary>What a room agreed on before a round. In a public room everybody votes; in your own room the host decides.</summary>
    [Flags]
    public enum LobbyRules : ushort
    {
        None = 0, Bots = 1, Torches = 2,
        /// <summary>Hit a bot and it hits back (or worse). Otherwise it only begs you to stop.</summary>
        FightBack = 4,
        /// <summary>Players can tear each other apart in the lobby.</summary>
        Pvp = 8,
        /// <summary>Sandbox: buildings break.</summary>
        Destroy = 16,
        /// <summary>You see everything through an old video camera.</summary>
        Vhs = 32,
        /// <summary>Not a light on anywhere: your flashlight is all there is.</summary>
        Dark = 64,
        /// <summary>You can't see further than a few steps.</summary>
        Fog = 128,
        /// <summary>Dead is dead, also in modes where you'd come back.</summary>
        OneLife = 256,
        /// <summary>Two monsters instead of one.</summary>
        Double = 512,
        /// <summary>The map is under water.</summary>
        Flood = 1024,
        /// <summary>Everybody jumps like on the moon.</summary>
        Moon = 2048,
        /// <summary>How long Pipe Dreams goes on: one minute, two minutes, or three when it's neither.</summary>
        OneMinute = 4096,
        TwoMinutes = 8192,
        /// <summary>How it is until somebody votes.</summary>
        Usual = Bots | Torches | Pvp,
        All = Bots | Torches | FightBack | Pvp | Destroy | Vhs | Dark | Fog | OneLife | Double | Flood | Moon | OneMinute | TwoMinutes,
    }

    /// <summary>
    /// The yes/no votes on the settings board. The most votes win, and until somebody votes (or when it's a tie) it's as usual.
    /// </summary>
    public sealed class RuleVote
    {
        public static readonly LobbyRules[] Rules = { LobbyRules.Bots, LobbyRules.Torches, LobbyRules.FightBack, LobbyRules.Pvp, LobbyRules.Destroy,
            LobbyRules.Vhs, LobbyRules.Dark, LobbyRules.Fog, LobbyRules.OneLife, LobbyRules.Double, LobbyRules.Flood, LobbyRules.Moon,
            LobbyRules.OneMinute, LobbyRules.TwoMinutes };
        /// <summary>From here on it's not on or off, but how long.</summary>
        public const int Minutes = 12;
        readonly Dictionary<string, bool>[] _votes = Rules.Select(_ => new Dictionary<string, bool>()).ToArray();

        public bool Cast(string voter, int rule, bool yes)
        {
            if (rule < 0 || rule >= _votes.Length) return false;
            _votes[rule][voter] = yes;
            return true;
        }

        public void Forget(string voter) { foreach (var v in _votes) v.Remove(voter); }
        public int Count(int rule, bool yes) => _votes[rule].Values.Count(v => v == yes);

        public LobbyRules Result
        {
            get
            {
                var r = LobbyRules.None;
                for (int i = 0; i < Rules.Length; i++)
                {
                    int yes = Count(i, true), no = Count(i, false);
                    if (yes == no ? (LobbyRules.Usual & Rules[i]) != 0 : yes > no) r |= Rules[i];
                }
                return r;
            }
        }

        /// <summary>For everybody's board: "bots yes,bots no,torch yes,...".</summary>
        public string Text => string.Join(",", Enumerable.Range(0, Rules.Length).SelectMany(i => new[] { Count(i, true).ToString(), Count(i, false).ToString() }).ToArray());

        /// <summary>One number out of <see cref="Text"/>.</summary>
        public static int Read(string text, int rule, bool yes)
        {
            var p = (text ?? "").Split(',');
            int i = rule * 2 + (yes ? 0 : 1), n;
            return i < p.Length && int.TryParse(p[i], out n) ? n : 0;
        }
    }

    /// <summary>Blackout: is one of you the monster, or a bot? The most votes win. A tie is anybody's guess, and if nobody cares it's a bot.</summary>
    public sealed class MonsterVote
    {
        readonly Dictionary<string, bool> _votes = new Dictionary<string, bool>();
        public void Cast(string voter, bool player) => _votes[voter] = player;
        public void Forget(string voter) => _votes.Remove(voter);
        public int Count(bool player) => _votes.Values.Count(v => v == player);
        public bool Player(Random rng) => _votes.Count > 0 && (Count(true) == Count(false) ? rng.Next(2) == 0 : Count(true) > Count(false));
        /// <summary>For everybody's board: "a player,a bot".</summary>
        public string Text => Count(true) + "," + Count(false);
    }

    /// <summary>Everybody who's playing is out and only bots are left: shall we stop? More than half of them have to say so.</summary>
    public sealed class EndVote
    {
        readonly Dictionary<string, bool> _votes = new Dictionary<string, bool>();
        public void Cast(string voter, bool end) => _votes[voter] = end;
        public void Forget(string voter) => _votes.Remove(voter);
        public void Clear() => _votes.Clear();
        public int Count(bool end) => _votes.Values.Count(v => v == end);
        public bool Passed(int people) => Count(true) * 2 > people;
        public string Text => Count(true) + "," + Count(false);
    }

    /// <summary>
    /// A public room between rounds: twenty seconds to vote for one of four maps, then twenty for one of four modes that suit it.
    /// </summary>
    public sealed class LobbyVote
    {
        public const float Seconds = 20f;
        readonly Random _rng;
        public MapVote Vote { get; private set; }
        /// <summary>1 = voting for a map, 2 = for a mode, 3 = decided.</summary>
        public int Stage { get; private set; }
        public float Left { get; private set; }
        public string Map { get; private set; }
        public GameMode Mode { get; private set; }

        public LobbyVote(Random rng)
        {
            _rng = rng;
            Stage = 1;
            Left = Seconds;
            Vote = new MapVote(MapCatalog.VoteMaps(rng).Select(m => m.Id).ToList(), rng);
        }

        public bool Cast(string voter, string choice) => Stage < 3 && Vote.Cast(voter, choice);

        /// <summary>Returns true when it moved on to the next vote, or is done.</summary>
        public bool Tick(float dt)
        {
            if (Stage >= 3) return false;
            Left -= dt;
            if (Left > 0f) return false;
            if (Stage == 1)
            {
                Map = Vote.Winner();
                var modes = ModeCatalog.CandidatesFor(Map, _rng);
                if (modes.Count == 1) { Mode = modes[0].Mode; Stage = 3; return true; } // the chess board only plays chess
                Vote = new MapVote(modes.Select(m => m.Mode.ToString()).ToList(), _rng);
                Stage = 2;
                Left = Seconds;
                return true;
            }
            Mode = (GameMode)Enum.Parse(typeof(GameMode), Vote.Winner());
            Stage = 3;
            return true;
        }
    }

    /// <summary>A flashlight battery: it runs down while it's on and slowly comes back while it's off.</summary>
    public sealed class TorchBattery
    {
        public const float Lasts = 90f, Charge = 0.4f;
        public float Left { get; private set; } = 1f;
        public bool On { get; private set; }
        public bool Toggle() { On = !On && Left > 0.04f; return On; }
        public void Off() => On = false;
        public void Refill() => Left = 1f;
        /// <summary>1 = bright; flickers and fades near the end. <paramref name="drain"/>: how fast it runs down (0 = never).</summary>
        public void Tick(float dt, float drain = 1f)
        {
            Left = Math.Max(0f, Math.Min(1f, Left + (On ? -drain : Charge) * dt / Lasts));
            if (Left <= 0f) On = false;
        }
        public float Brightness => !On ? 0f : Left > 0.2f ? 1f : 0.35f + 0.65f * Left / 0.2f;
    }

    /// <summary>The Statue: faster and faster while nobody looks.</summary>
    public static class StatueRules
    {
        public static float Speed(float unseenSeconds) => 1f + Math.Min(1f, Math.Max(0f, unseenSeconds) / 6f) * 0.8f;
    }
}
