using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class MapVoteTests
    {
        [Test]
        public void MostVotesWins()
        {
            var vote = new MapVote(new[] { "school", "backrooms", "mineshaft" }, new Random(1));
            vote.Cast("a", "backrooms");
            vote.Cast("b", "backrooms");
            vote.Cast("c", "school");
            Assert.AreEqual("backrooms", vote.Winner());
        }

        [Test]
        public void RevotingReplacesYourOldVote()
        {
            var vote = new MapVote(new[] { "school", "backrooms" }, new Random(1));
            vote.Cast("a", "school");
            vote.Cast("a", "backrooms");
            Assert.AreEqual(0, vote.Count("school"));
            Assert.AreEqual(1, vote.Count("backrooms"));
        }

        [Test]
        public void VoteForMapNotOnBoardIsIgnored()
        {
            var vote = new MapVote(new[] { "school" }, new Random(1));
            Assert.IsFalse(vote.Cast("a", "moon"));
            Assert.AreEqual(0, vote.Count("moon"));
        }

        [Test]
        public void NoVotesStillPicksACandidate()
        {
            var candidates = new[] { "school", "backrooms", "mineshaft" };
            var vote = new MapVote(candidates, new Random(3));
            CollectionAssert.Contains(candidates, vote.Winner());
        }

        [Test]
        public void TiePicksOneOfTheTiedMaps()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var vote = new MapVote(new[] { "school", "backrooms", "mineshaft" }, new Random(seed));
                vote.Cast("a", "school");
                vote.Cast("b", "backrooms");
                var w = vote.Winner();
                Assert.IsTrue(w == "school" || w == "backrooms", w);
            }
        }
    }

    public class MapCatalogTests
    {
        [Test]
        public void CandidatesAreBuiltMapsThatFitTheMode()
        {
            var maps = MapCatalog.CandidatesFor(GameMode.BotIsMonster, new Random(1));
            Assert.IsTrue(maps.Count >= 1 && maps.Count <= 3);
            Assert.IsTrue(maps.All(m => m.Built && m.Fits(GameMode.BotIsMonster)));
            Assert.AreEqual(maps.Count, maps.Select(m => m.Id).Distinct().Count());
        }

        [Test]
        public void SchoolIsBuilt()
        {
            Assert.IsTrue(MapCatalog.Get("school").Built);
        }
    }

    public class ModeCatalogTests
    {
        [Test]
        public void SandboxIsNeverPublic()
        {
            Assert.IsFalse(ModeCatalog.Get(GameMode.Sandbox).AllowedInPublic);
        }

        [Test]
        public void MonsterModesArePlayable()
        {
            Assert.IsTrue(ModeCatalog.Get(GameMode.BotIsMonster).Playable);
            Assert.IsTrue(ModeCatalog.Get(GameMode.BeTheMonster).Playable);
        }

        [Test]
        public void EveryModeHasAName()
        {
            foreach (GameMode m in Enum.GetValues(typeof(GameMode)))
                Assert.IsFalse(string.IsNullOrEmpty(ModeCatalog.Get(m).Name), m.ToString());
        }
    }

    public class MonsterRoundTests
    {
        [Test]
        public void CatchingEveryoneEndsRoundOnceWithMonsterWin()
        {
            var round = new MonsterRound();
            int ended = 0;
            RoundResult result = null;
            round.Ended += r => { ended++; result = r; };
            round.Start(new[] { "a", "b" }, 60f);
            Assert.IsTrue(round.Catch("a"));
            Assert.IsTrue(round.Catch("b"));
            Assert.IsFalse(round.Catch("b"));
            round.Tick(1f);
            round.Tick(100f);
            Assert.AreEqual(1, ended);
            Assert.AreEqual(RoundWinner.Monster, result.Winner);
            Assert.AreEqual(RoundState.Ended, round.State);
        }

        [Test]
        public void TimeRunningOutMeansRunnersWin()
        {
            var round = new MonsterRound();
            RoundResult result = null;
            round.Ended += r => result = r;
            round.Start(new[] { "a", "b" }, 10f);
            round.Catch("a");
            round.Tick(4f);
            Assert.IsNull(result);
            Assert.AreEqual(6f, round.TimeLeft, 0.001f);
            round.Tick(7f);
            Assert.AreEqual(RoundWinner.Runners, result.Winner);
            CollectionAssert.AreEquivalent(new[] { "b" }, result.Survivors.ToArray());
            Assert.AreEqual(0f, round.TimeLeft);
        }

        [Test]
        public void CatchBeforeStartOrUnknownRunnerDoesNothing()
        {
            var round = new MonsterRound();
            Assert.IsFalse(round.Catch("a"));
            round.Start(new[] { "a" }, 10f);
            Assert.IsFalse(round.Catch("zzz"));
            Assert.AreEqual(RoundState.Playing, round.State);
        }

        [Test]
        public void StartWithNoRunnersThrows()
        {
            Assert.Throws<ArgumentException>(() => new MonsterRound().Start(new string[0], 10f));
        }
    }

    public class VelocityHistoryTests
    {
        [Test]
        public void AveragesTheLastSamplesOnly()
        {
            var h = new VelocityHistory(2);
            h.Add(new Vector3(100, 0, 0));
            h.Add(new Vector3(2, 0, 0));
            h.Add(new Vector3(4, 0, 0));
            Assert.AreEqual(3f, h.Average.X, 0.0001f);
        }

        [Test]
        public void EmptyIsZero()
        {
            Assert.AreEqual(Vector3.Zero, new VelocityHistory(5).Average);
        }
    }

    public class LocomotionMathTests
    {
        [Test]
        public void SlowReleaseIsNotBoosted()
        {
            var v = LocomotionMath.ReleaseVelocity(new Vector3(0, 0.5f, 0), 1.3f, 6.5f, 1.2f);
            Assert.AreEqual(0.5f, v.Y, 0.0001f);
        }

        [Test]
        public void FastReleaseIsBoostedAndCapped()
        {
            var boosted = LocomotionMath.ReleaseVelocity(new Vector3(0, 2f, 0), 1.3f, 6.5f, 1.2f);
            Assert.AreEqual(2.6f, boosted.Y, 0.0001f);
            var capped = LocomotionMath.ReleaseVelocity(new Vector3(0, 20f, 0), 1.3f, 6.5f, 1.2f);
            Assert.AreEqual(6.5f, capped.Length(), 0.0001f);
        }

        [Test]
        public void TheBiggerTheMonsterTheFasterItGoes()
        {
            float last = 0f;
            foreach (var size in new[] { 0.62f, 0.85f, 1f, 1.35f, 1.4f, 1.5f, 1.7f, 1.85f, 1.9f })
            {
                float pace = LocomotionMath.Pace(size);
                Assert.Greater(pace, last, "size " + size);
                last = pace;
            }
            Assert.Greater(LocomotionMath.Pace(1f), 1f, "a monster your size catches you");
            Assert.Greater(LocomotionMath.Pace(1.85f), 1.7f, "Brute");
            Assert.Less(LocomotionMath.Pace(1.9f), 2f, "still something you can steer");
        }
    }

    public class BunBunTimerTests
    {
        [Test]
        public void HatchesExactlyOnceInsideTheWindow()
        {
            var t = new BunBunTimer(new Random(7), 20f, 60f);
            Assert.IsTrue(t.HatchAt >= 20f && t.HatchAt <= 60f);
            int hatches = 0;
            for (int i = 0; i < 1000; i++) if (t.Tick(0.1f)) hatches++;
            Assert.AreEqual(1, hatches);
            Assert.IsTrue(t.Hatched);
        }
    }
}
