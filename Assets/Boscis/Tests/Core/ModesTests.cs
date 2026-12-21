using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Core.Tests
{
    public class ChessTests
    {
        static readonly Square[] None = new Square[0];
        static List<Square> Moves(Piece p, int x, int y, Square[] own = null, Square[] enemy = null, bool white = true)
            => ChessRules.Moves(p, new Square(x, y), white, own ?? None, enemy ?? None);

        [Test] public void EmptyBoardMoveCounts()
        {
            Assert.AreEqual(8, Moves(Piece.Knight, 3, 3).Count);
            Assert.AreEqual(2, Moves(Piece.Knight, 0, 0).Count);
            Assert.AreEqual(14, Moves(Piece.Rook, 3, 3).Count);
            Assert.AreEqual(13, Moves(Piece.Bishop, 3, 3).Count);
            Assert.AreEqual(27, Moves(Piece.Queen, 3, 3).Count);
            Assert.AreEqual(8, Moves(Piece.King, 3, 3).Count);
            Assert.AreEqual(3, Moves(Piece.King, 0, 0).Count);
        }

        [Test] public void OwnPiecesBlockAndEnemiesCanBeTaken()
        {
            var m = Moves(Piece.Rook, 0, 0, new[] { new Square(0, 2) }, new[] { new Square(3, 0) });
            CollectionAssert.AreEquivalent(new[] { new Square(0, 1), new Square(1, 0), new Square(2, 0), new Square(3, 0) }, m);
        }

        [Test] public void PawnsGoForwardAndCaptureDiagonally()
        {
            CollectionAssert.AreEquivalent(new[] { new Square(4, 2), new Square(4, 3) }, Moves(Piece.Pawn, 4, 1));
            CollectionAssert.AreEquivalent(new[] { new Square(4, 5), new Square(4, 4) }, Moves(Piece.Pawn, 4, 6, white: false));
            CollectionAssert.AreEquivalent(new[] { new Square(5, 3) }, Moves(Piece.Pawn, 4, 2, enemy: new[] { new Square(4, 3), new Square(5, 3) }));
            Assert.IsNotEmpty(Moves(Piece.Pawn, 4, 7), "a pawn at the end isn't stuck");
        }

        [Test] public void TeamsRespectPieceLimits()
        {
            for (int n = 1; n <= 10; n++)
            {
                var team = ChessRules.Team(n);
                Assert.AreEqual(n, team.Count);
                Assert.AreEqual(Piece.King, team[0]);
                foreach (var g in team.GroupBy(p => p)) Assert.LessOrEqual(g.Count(), ChessRules.Limit(g.Key));
                // nobody starts on the same square
                var used = new Dictionary<Piece, int>();
                var squares = team.Select(p => { int i; used.TryGetValue(p, out i); used[p] = i + 1; return ChessRules.Home(p, i, true); }).ToList();
                Assert.AreEqual(n, squares.Distinct().Count());
            }
        }
    }

    public class CombatTests
    {
        [Test] public void EveryWeaponExists()
        {
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
                if (id != WeaponId.None) Assert.IsNotNull(Weapons.Get(id), id.ToString());
        }

        [Test] public void SplashFadesWithDistance()
        {
            var w = Weapons.Get(WeaponId.Launcher);
            Assert.AreEqual(w.Damage, Weapons.SplashDamage(w, 0));
            Assert.Greater(Weapons.SplashDamage(w, 0.5f), Weapons.SplashDamage(w, 2f));
            Assert.AreEqual(0, Weapons.SplashDamage(w, 3f));
        }

        [Test] public void AbilitiesRunThenCoolDown()
        {
            var c = new AbilityClock(Ability.Parry);
            Assert.IsTrue(c.Use());
            Assert.IsTrue(c.Active);
            Assert.IsFalse(c.Use());
            c.Tick(1f);
            Assert.IsFalse(c.Active);
            Assert.IsFalse(c.Use(), "still cooling down");
            c.Tick(10f);
            Assert.IsTrue(c.Use());
        }

        [Test] public void AbilitiesUnlockByMiningLevel()
        {
            Assert.IsTrue(Abilities.Unlocked(Ability.BananaGun, 1));
            Assert.IsFalse(Abilities.Unlocked(Ability.SuperStrength, 3));
            Assert.IsTrue(Abilities.Unlocked(Ability.SuperStrength, 4));
        }

        [Test] public void WavesAreNeverEmptyOrHuge()
        {
            for (int w = 1; w <= Waves.Count; w++)
                for (int p = 1; p <= 10; p++) Assert.That(Waves.For(w, p).Count, Is.InRange(1, 12));
        }

        [Test] public void ACannonAlwaysGoesOffWithinSixPulls()
        {
            for (int s = 0; s < 50; s++)
            {
                var c = new RouletteChamber(new Random(s));
                int n = 1;
                while (!c.Pull()) n++;
                Assert.LessOrEqual(n, 6);
                Assert.AreEqual(6, c.Left, "reloaded");
            }
        }

        [Test] public void InfectionEndsWhenEveryoneTurnsOrTimeRunsOut()
        {
            var r = new InfectionRound(new[] { 0, 1, 2 }, 1, 10f);
            Assert.IsTrue(r.IsInfected(1));
            Assert.IsFalse(r.Infect(1));
            r.Infect(0);
            Assert.IsFalse(r.Over);
            r.Infect(2);
            Assert.IsTrue(r.Over);
            Assert.AreEqual(2, r.LastClean);
            Assert.IsFalse(r.CleanWon);
            var q = new InfectionRound(new[] { 0, 1 }, 1, 5f);
            q.Tick(6f);
            Assert.IsTrue(q.CleanWon);
        }
    }

    public class QuestTests
    {
        [Test] public void SameThreeQuestsAllDay()
        {
            CollectionAssert.AreEqual(Quests.ForDay(5).Select(q => q.Kind), Quests.ForDay(5).Select(q => q.Kind));
            for (int d = 0; d < 40; d++) Assert.AreEqual(3, Quests.ForDay(d).Select(q => q.Kind).Distinct().Count());
        }

        [Test] public void ProgressFinishesAndPaysOnce()
        {
            var p = new Profile(new SaveData { Bananas = 0 });
            var q = p.TodaysQuests(9)[0];
            Assert.AreEqual(0, p.ClaimQuest(9, 0));
            Assert.AreEqual(1, p.QuestEvent(9, q.Kind, q.Goal + 5).Count);
            Assert.AreEqual(0, p.QuestEvent(9, q.Kind).Count);
            Assert.AreEqual(q.Reward, p.ClaimQuest(9, 0));
            Assert.AreEqual(0, p.ClaimQuest(9, 0));
            Assert.AreEqual(q.Reward, p.Data.Bananas);
            p.TodaysQuests(10);
            Assert.AreEqual(0, p.Data.QuestProgress[0], "new day, new quests");
        }
    }

    public class CatalogTests
    {
        [Test] public void EveryModeHasAMap()
        {
            foreach (var m in ModeCatalog.All)
                if (m.Mode != GameMode.Story) Assert.IsNotEmpty(MapCatalog.AllFor(m.Mode), m.Name);
            Assert.IsTrue(ModeCatalog.All.All(m => m.Playable));
        }

        [Test] public void EveryMonsterHasInfoAndMapsPickRealOnes()
        {
            foreach (MonsterKind k in Enum.GetValues(typeof(MonsterKind))) Assert.IsNotNull(Monsters.Get(k));
            foreach (var m in MapCatalog.All) CollectionAssert.Contains(Monsters.Pickable, Monsters.DefaultFor(m.Id, new Random(1)));
        }
    }

    public class MessageTests
    {
        [Test] public void ThingsRoundTripAndFitInAPacket()
        {
            var list = Enumerable.Range(0, 50).Select(i => new ThingState { Id = (ushort)(1000 + i), Kind = 2, Variant = 3, Anim = 1, Speed = 60, Pos = new Vector3(i, 1, 2), Rot = Quaternion.Identity }).ToList();
            var bytes = NetProtocol.EncodeThings(5, list, 10, NetProtocol.ThingsPerPacket);
            Assert.Less(bytes.Length, 1100);
            byte world; List<ThingState> back;
            Assert.IsTrue(NetProtocol.TryDecodeThings(bytes, out world, out back));
            Assert.AreEqual(5, world);
            Assert.AreEqual(1010, back[0].Id);
            Assert.AreEqual(10f, back[0].Pos.X);
        }

        [Test] public void RoundAndWorldAndActRoundTrip()
        {
            var i = new RoundInfo { Phase = RoundPhase.Playing, Time = 12.5f, Goal = "Run!", Hazard = 3f, Spot = new Vector3(1, 2, 3), Extra = 4 };
            i.Actors.Add(new ActorInfo { Id = 1001, Name = "BONGO", Team = 2, Flags = ActorFlags.Infected | ActorFlags.Bot, Hp = 50, MaxHp = 100, Score = 7, Look = 3 });
            i.Options.Add("school=2");
            RoundInfo r;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(i), out r));
            Assert.AreEqual("Run!", r.Goal);
            Assert.AreEqual(1001, r.Actors[0].Id);
            Assert.AreEqual(ActorFlags.Infected | ActorFlags.Bot, r.Actors[0].Flags);
            Assert.AreEqual("school=2", r.Options[0]);
            WorldInfo w;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(new WorldInfo { Serial = 9, Map = "mall", Mode = -1, Level = 2, Seed = 77 }), out w));
            Assert.AreEqual("mall", w.Map);
            Assert.AreEqual(-1, w.Mode);
            NetAct a;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(new NetAct { Kind = ActKind.Hit, From = 2, A = 1005, B = 20, F = 1.5f, P = new Vector3(1, 0, 0), S = "x" }), out a));
            Assert.AreEqual(ActKind.Hit, a.Kind);
            Assert.AreEqual(1005, a.A);
            Assert.IsFalse(NetProtocol.TryDecode(NetProtocol.Encode(new NetAct { P = new Vector3(float.NaN, 0, 0) }), out a), "bad numbers are thrown away");
        }

        [Test] public void VoiceSurvivesSqueezing()
        {
            foreach (float s in new[] { -1f, -0.3f, -0.01f, 0f, 0.02f, 0.5f, 1f })
                Assert.AreEqual(s, NetProtocol.FromMuLaw(NetProtocol.ToMuLaw(s)), 0.03f);
        }
    }
}
