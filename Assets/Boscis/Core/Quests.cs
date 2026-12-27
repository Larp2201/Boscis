using System;
using System.Collections.Generic;
using System.Linq;

namespace Boscis.Core
{
    public enum QuestKind { MineOre, SellCart, SurviveMonster, CatchMonkeys, WinAnyMode, KillInPvP, BeatWaves, CollectStoryItem, RipNoses, SpawnThings, PlayModes, DriveBus }

    public sealed class Quest
    {
        public QuestKind Kind { get; }
        public string Text { get; }
        public int Goal { get; }
        public int Reward { get; }
        public Quest(QuestKind kind, string text, int goal, int reward) { Kind = kind; Text = text; Goal = goal; Reward = reward; }
    }

    /// <summary>Three quests a day, the same for everybody on the same date.</summary>
    public static class Quests
    {
        static readonly Quest[] Pool =
        {
            new Quest(QuestKind.MineOre, "Break 8 ore rocks", 8, 60),
            new Quest(QuestKind.SellCart, "Send 2 full carts into the tunnel", 2, 50),
            new Quest(QuestKind.SurviveMonster, "Survive a monster round", 1, 60),
            new Quest(QuestKind.CatchMonkeys, "Catch 10 monkeys as the monster", 10, 70),
            new Quest(QuestKind.WinAnyMode, "Win 2 rounds of anything", 2, 80),
            new Quest(QuestKind.KillInPvP, "Splat 8 monkeys in PvP", 8, 70),
            new Quest(QuestKind.BeatWaves, "Beat 4 PvE waves", 4, 70),
            new Quest(QuestKind.CollectStoryItem, "Put back 5 fuses in Blackout", 5, 50),
            new Quest(QuestKind.RipNoses, "Rip off 3 noses", 3, 40),
            new Quest(QuestKind.SpawnThings, "Spawn 20 things in Sandbox", 20, 40),
            new Quest(QuestKind.PlayModes, "Play 4 rounds", 4, 60),
            new Quest(QuestKind.DriveBus, "Bring 3 monkeys to another bus stop", 3, 70),
        };

        public static int DayNumber(DateTime utc) => (int)(utc.Date - new DateTime(2026, 1, 1)).TotalDays;

        public static List<Quest> ForDay(int day)
        {
            var rng = new Random(day * 7919 + 17);
            return Pool.OrderBy(_ => rng.Next()).Take(3).ToList();
        }
    }
}
