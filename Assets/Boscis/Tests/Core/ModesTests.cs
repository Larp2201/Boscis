using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Core.Tests
{
    public class CombatTests
    {
        [Test] public void EveryWeaponExists()
        {
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
                if (id != WeaponId.None) Assert.IsNotNull(Weapons.Get(id), id.ToString());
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

    public class CatalogTests
    {
        [Test] public void EveryModeHasAMap()
        {
            foreach (var m in ModeCatalog.All)
                Assert.IsNotEmpty(MapCatalog.AllFor(m.Mode), m.Name);
            Assert.IsTrue(ModeCatalog.All.All(m => m.Playable));
        }

        [Test] public void EveryMonsterHasInfoAndMapsPickRealOnes()
        {
            foreach (MonsterKind k in Enum.GetValues(typeof(MonsterKind))) Assert.IsNotNull(Monsters.Get(k));
            // The Ore Golem only lives in the mineshaft.
            foreach (var m in MapCatalog.All)
                if (m.Id == "mineshaft") Assert.AreEqual(MonsterKind.OreGolem, Monsters.DefaultFor(m.Id, new Random(1)));
                else CollectionAssert.Contains(Monsters.Pickable, Monsters.DefaultFor(m.Id, new Random(1)));
            CollectionAssert.DoesNotContain(Monsters.Pickable, MonsterKind.OreGolem);
        }
    }

    public class MessageTests
    {
        [Test] public void ThingsRoundTripAndFitInAPacket()
        {
            var list = Enumerable.Range(0, 50).Select(i => new ThingState { Id = (ushort)(1000 + i), Kind = 2, Variant = 3, Anim = 1, Speed = 60, More = 7, Gun = 145, Pos = new Vector3(i, 1, 2), Rot = Quaternion.Identity }).ToList();
            var bytes = NetProtocol.EncodeThings(5, list, 10, NetProtocol.ThingsPerPacket);
            Assert.Less(bytes.Length, 1100);
            byte world; List<ThingState> back;
            Assert.IsTrue(NetProtocol.TryDecodeThings(bytes, out world, out back));
            Assert.AreEqual(5, world);
            Assert.AreEqual(1010, back[0].Id);
            Assert.AreEqual(7, back[0].More);
            Assert.AreEqual(145, back[0].Gun);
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
