using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    /// <summary>What happens to somebody you beat in a fight: a short film that both of you are in (Runtime/Visual/Film.cs).</summary>
    public enum Finisher { None, SpinePull, BananaSplit, Meteor, PianoDrop, BlackHole, HomeRun, Woodchipper, Shark, RocketRide, FreezeShatter, Train, ThousandPunches }

    public sealed class FinisherInfo
    {
        public Finisher Id { get; }
        public string Name { get; }
        public string Tip { get; }
        public int Price { get; }
        public int Level { get; }
        /// <summary>How long the film runs, in seconds.</summary>
        public float Seconds { get; }
        public FinisherInfo(Finisher id, string name, string tip, int price, int level, float seconds)
        { Id = id; Name = name; Tip = tip; Price = price; Level = level; Seconds = seconds; }
    }

    public static class Finishers
    {
        /// <summary>After one film you have to win this many seconds the ordinary way before you get another.</summary>
        public const float Rest = 25f;
        /// <summary>Bots do it to you too, now and then.</summary>
        public const float BotChance = 0.22f;

        public static readonly IReadOnlyList<FinisherInfo> All = new[]
        {
            new FinisherInfo(Finisher.ThousandPunches, "Thousand Punches", "You won't count them", 250, 1, 8.1f),
            new FinisherInfo(Finisher.HomeRun, "Home Run", "Out of the park", 300, 1, 7.3f),
            new FinisherInfo(Finisher.BananaSplit, "Banana Split", "Right down the middle", 350, 2, 7.1f),
            new FinisherInfo(Finisher.PianoDrop, "Piano Drop", "Look up", 400, 2, 7.6f),
            new FinisherInfo(Finisher.Shark, "Shark", "On dry land", 450, 2, 7.5f),
            new FinisherInfo(Finisher.FreezeShatter, "Freeze + Shatter", "One tap is enough", 500, 3, 7.8f),
            new FinisherInfo(Finisher.Train, "Train", "It's never late", 550, 3, 7.1f),
            new FinisherInfo(Finisher.RocketRide, "Rocket Ride", "One way", 600, 3, 8.1f),
            new FinisherInfo(Finisher.Woodchipper, "Woodchipper", "Feet first. No feet", 700, 4, 7.0f),
            new FinisherInfo(Finisher.Meteor, "Meteor", "From very far away", 800, 4, 7.5f),
            new FinisherInfo(Finisher.SpinePull, "Spine Pull", "The old classic", 900, 5, 8.1f),
            new FinisherInfo(Finisher.BlackHole, "Black Hole", "Nothing left at all", 1200, 6, 8.3f),
        };

        public static FinisherInfo Get(Finisher f) => All.FirstOrDefault(i => i.Id == f);
        public static Finisher Clamp(int f) => Get((Finisher)f) != null ? (Finisher)f : Finisher.None;

        /// <summary>Does this kill get a film? Only one at a time for each of them, and not every kill, or nobody would get to play.</summary>
        public static bool Allowed(Finisher f, float now, float notBefore, bool byBusy, bool targetBusy)
            => f != Finisher.None && now >= notBefore && !byBusy && !targetBusy;
    }
}
