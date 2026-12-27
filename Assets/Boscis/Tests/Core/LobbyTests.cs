using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class LobbyTests
    {
        [Test] public void MapsThenModesTwentySecondsEach()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var v = new LobbyVote(new Random(seed));
                Assert.AreEqual(1, v.Stage);
                Assert.AreEqual(4, v.Vote.Candidates.Count);
                Assert.IsFalse(v.Tick(19.9f));
                string want = v.Vote.Candidates[seed % 4];
                Assert.IsTrue(v.Cast("1", want));
                Assert.IsFalse(v.Cast("2", "nonsense"));
                Assert.IsTrue(v.Tick(0.2f));
                Assert.AreEqual(want, v.Map);
                if (v.Stage == 2)
                {
                    int able = ModeCatalog.All.Count(m => m.AllowedInPublic && m.Mode != GameMode.Story && MapCatalog.Get(want).Fits(m.Mode));
                    Assert.AreEqual(Math.Min(4, able), v.Vote.Candidates.Count, want);
                    string mode = v.Vote.Candidates[1];
                    v.Cast("1", mode);
                    Assert.IsTrue(v.Tick(21f));
                    Assert.AreEqual(mode, v.Mode.ToString());
                }
                Assert.AreEqual(3, v.Stage);
                Assert.IsTrue(MapCatalog.Get(v.Map).Fits(v.Mode));
                Assert.AreNotEqual(GameMode.Sandbox, v.Mode);
                Assert.IsFalse(v.Tick(5f));
            }
        }

        [Test] public void AtMostOneMapWithHardlyAnyModes()
        {
            bool sawSpecial = false;
            for (int i = 0; i < 100; i++)
            {
                var maps = MapCatalog.VoteMaps(new Random(i)).Select(m => m.Id).ToList();
                Assert.AreEqual(4, maps.Distinct().Count());
                CollectionAssert.DoesNotContain(maps, "hub");
                int special = maps.Count(m => ModeCatalog.CandidatesFor(m, new Random(i)).Count < 4);
                Assert.LessOrEqual(special, 1);
                sawSpecial |= special == 1;
            }
            Assert.IsTrue(sawSpecial);
        }

        [Test] public void TheNewModesFitWhereTheyShould()
        {
            Assert.IsTrue(MapCatalog.Get("town").Fits(GameMode.Siege));
            Assert.IsTrue(MapCatalog.Get("glasgow").Fits(GameMode.Siege));
            Assert.IsFalse(MapCatalog.Get("hub").Fits(GameMode.Siege));
            Assert.IsFalse(MapCatalog.Get("mountain").Fits(GameMode.Siege));
            Assert.IsTrue(MapCatalog.Get("town").Fits(GameMode.Agent));
            Assert.IsFalse(MapCatalog.Get("chessboard").Fits(GameMode.Helper));
            Assert.AreEqual(2, Inventory.SlotsFor(GameMode.Siege));
        }

        [Test] public void BlackoutMonsterIsWhoGetsTheMostVotes()
        {
            var v = new MonsterVote();
            var rng = new Random(3);
            Assert.IsFalse(v.Player(rng), "nobody voted: a bot");
            v.Cast("1", true);
            Assert.IsTrue(v.Player(rng));
            v.Cast("2", false);
            v.Cast("3", false);
            v.Cast("3", false);
            Assert.AreEqual("1,2", v.Text);
            Assert.IsFalse(v.Player(rng));
            v.Forget("3");
            bool player = false, bot = false;
            for (int i = 0; i < 60; i++) { if (v.Player(rng)) player = true; else bot = true; }
            Assert.IsTrue(player && bot, "a tie is anybody's guess");
        }

        [Test] public void RulesFollowTheMajorityAndStartAsUsual()
        {
            var v = new RuleVote();
            Assert.AreEqual(LobbyRules.Usual, v.Result);
            v.Cast("1", 0, false);
            Assert.AreEqual(LobbyRules.Usual & ~LobbyRules.Bots, v.Result);
            v.Cast("2", 0, true);
            Assert.AreEqual(LobbyRules.Usual, v.Result, "a tie leaves it on");
            v.Cast("3", 1, false);
            v.Cast("3", 1, false);
            Assert.AreEqual("1,1,0,1" + string.Concat(Enumerable.Repeat(",0,0", RuleVote.Rules.Length - 2).ToArray()), v.Text);
            Assert.AreEqual(1, RuleVote.Read(v.Text, 1, false));
            Assert.AreEqual(0, RuleVote.Read("", 1, false));
            Assert.AreEqual(LobbyRules.Usual & ~LobbyRules.Torches, v.Result);
            v.Forget("3");
            Assert.AreEqual(LobbyRules.Usual, v.Result);
            Assert.IsFalse(v.Cast("1", RuleVote.Rules.Length, true));
            v.Cast("1", 2, true);
            v.Cast("1", 3, false);
            Assert.AreEqual(LobbyRules.Bots | LobbyRules.Torches | LobbyRules.FightBack, v.Result, "bots only fight back when somebody wants that");
        }

        [Test] public void MoreThanHalfHaveToWantToStop()
        {
            var v = new EndVote();
            Assert.IsFalse(v.Passed(1));
            v.Cast("1", true);
            Assert.IsTrue(v.Passed(1));
            Assert.IsFalse(v.Passed(2));
            v.Cast("2", false);
            Assert.AreEqual("1,1", v.Text);
            v.Cast("2", true);
            Assert.IsTrue(v.Passed(3));
            v.Forget("2");
            Assert.IsFalse(v.Passed(3));
        }

        [Test] public void TorchRunsOutAndRecharges()
        {
            var t = new TorchBattery();
            Assert.IsTrue(t.Toggle());
            t.Tick(TorchBattery.Lasts * 0.5f);
            Assert.AreEqual(0.5f, t.Left, 0.01f);
            Assert.AreEqual(1f, t.Brightness);
            t.Tick(TorchBattery.Lasts);
            Assert.IsFalse(t.On);
            Assert.IsFalse(t.Toggle(), "it's empty");
            t.Tick(20f);
            Assert.IsTrue(t.Toggle());
            t.Tick(1f, 0f);
            Assert.IsTrue(t.On);
        }

        [Test] public void StatueGetsFasterWhileNobodyLooks()
        {
            Assert.AreEqual(1f, StatueRules.Speed(0f));
            Assert.Less(StatueRules.Speed(2f), StatueRules.Speed(4f));
            Assert.AreEqual(1.8f, StatueRules.Speed(60f), 0.001f);
        }
    }

    public class SecretTests
    {
        [Test] public void SecretThingsAreFoundNotBought()
        {
            var p = new Profile(new SaveData { Bananas = 99999 });
            Assert.IsFalse(p.Has(Ability.IronBoscis));
            Assert.IsFalse(p.Has(MonsterKind.Umbra));
            Assert.AreEqual(BuyResult.Unknown, p.Buy("AbilityIron"));
            Assert.IsFalse(p.Find("AbilityJet"), "that one costs money");
            Assert.IsTrue(p.Find("AbilityIron"));
            Assert.IsTrue(p.Has(Ability.IronBoscis));
            Assert.IsFalse(p.Find("AbilityIron"));
            p.UnlockAll();
            Assert.IsTrue(p.Has(MonsterKind.Umbra));
        }

        [Test] public void EveryMonsterHasAPerk()
        {
            foreach (var m in Monsters.All) { Assert.IsNotEmpty(m.Perk); Assert.IsNotEmpty(m.PerkTip); }
            Assert.AreEqual(Monsters.All.Count, Monsters.All.Select(m => m.Perk).Distinct().Count(), "each one its own");
        }

        [Test] public void ColourGoesFromOneToTen()
        {
            var p = new Profile(new SaveData());
            p.SetColorLevel(0, 10); p.SetColorLevel(1, 1); p.SetColorLevel(2, 99);
            Assert.AreEqual(9, p.Data.R); Assert.AreEqual(0, p.Data.G); Assert.AreEqual(9, p.Data.B);
            Assert.AreEqual(10, p.ColorLevel(0)); Assert.AreEqual(1, p.ColorLevel(1));
        }

        [Test] public void RulesAndDoingTravel()
        {
            WorldInfo w;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(new WorldInfo { Serial = 1, Map = "school", Mode = 12, Rules = (ushort)LobbyRules.TwoMinutes }), out w));
            Assert.AreEqual((ushort)LobbyRules.TwoMinutes, w.Rules);
            RoundInfo r;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(new RoundInfo { Rules = 3, Stage = 2, Votes = "1,0,0,2" }), out r));
            Assert.AreEqual("1,0,0,2", r.Votes); Assert.AreEqual(2, r.Stage); Assert.AreEqual(3, r.Rules);
            PlayerState s;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(new PlayerState { Doing = 5, Fingers = 3, Weapon = 7 }), out s));
            Assert.AreEqual(5, s.Doing); Assert.AreEqual(7, s.Weapon);
        }
    }
}
