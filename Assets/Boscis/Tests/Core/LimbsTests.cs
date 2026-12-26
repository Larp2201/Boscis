using System;
using System.Linq;
using NUnit.Framework;

namespace Boscis.Core.Tests
{
    public class LimbsTests
    {
        static readonly MonsterKind[] Kinds = (MonsterKind[])Enum.GetValues(typeof(MonsterKind));

        [TestCase(MonsterKind.Gnash, "Gnash_Body", Limb.Body)]
        [TestCase(MonsterKind.Gnash, "Gnash_Head", Limb.Head)]
        [TestCase(MonsterKind.Gnash, "GnashMouth_HeadTongue", Limb.Head)]
        [TestCase(MonsterKind.Gnash, "Claw_ArmL", Limb.ArmL)]
        [TestCase(MonsterKind.Gnash, "Claw_LegR", Limb.LegR)]
        [TestCase(MonsterKind.Brute, "BruteSkin_Chest", Limb.Body)]
        [TestCase(MonsterKind.Brute, "BruteSkin_Jaw", Limb.Head)]
        [TestCase(MonsterKind.Brute, "Black_Mouth", Limb.Head)]
        [TestCase(MonsterKind.Brute, "Teeth_ArmClawsR", Limb.ArmR)]
        [TestCase(MonsterKind.Crawler, "Crawler_Body", Limb.Body)]
        [TestCase(MonsterKind.Crawler, "Crawler_Head", Limb.Head)]
        [TestCase(MonsterKind.Crawler, "BruteSkin_Jaws", Limb.Head)]
        [TestCase(MonsterKind.Crawler, "Teeth_Body", Limb.Head)]
        [TestCase(MonsterKind.Crawler, "MonsterEye_Body", Limb.Head)]
        [TestCase(MonsterKind.Crawler, "Crawler_LegL0", Limb.LegL)]
        [TestCase(MonsterKind.Crawler, "Crawler_LegR1", Limb.LegR1)]
        [TestCase(MonsterKind.Crawler, "Crawler_LegL2", Limb.LegL2)]
        [TestCase(MonsterKind.Wilt, "Petal_Head", Limb.Head)]
        [TestCase(MonsterKind.Wilt, "Flesh_Maw", Limb.Head)]
        [TestCase(MonsterKind.Wilt, "Vine_ArmLeafL", Limb.Body)]
        [TestCase(MonsterKind.Wilt, "Vine_ArmL", Limb.ArmL)]
        [TestCase(MonsterKind.Wilt, "Vine_Body", Limb.Body)]
        [TestCase(MonsterKind.OreGolem, "Crystal_HeadEyes", Limb.Head)]
        [TestCase(MonsterKind.OreGolem, "Crystal_Body", Limb.Body)]
        [TestCase(MonsterKind.Hollow, "Black_HeadHoles", Limb.Head)]
        [TestCase(MonsterKind.Hollow, "White_Rags", Limb.Body)]
        public void EveryPartOfAModelKnowsWhichLimbItGoesWith(MonsterKind kind, string part, Limb limb) => Assert.AreEqual(limb, Limbs.Of(kind, part));

        [Test]
        public void MissingLimbsTravelWithTheMonster()
        {
            foreach (var k in Kinds)
            {
                Assert.AreEqual((ushort)k, Limbs.Pack(k, 0), "a whole one is still just its number");
                for (int lost = 0; lost < 1024; lost += 7)
                {
                    ushort v = Limbs.Pack(k, lost);
                    Assert.AreEqual(k, Limbs.KindOf(v));
                    Assert.AreEqual(lost, Limbs.LostOf(v));
                }
            }
        }

        [Test]
        public void EveryLimbHasItsOwnBit()
        {
            var bits = ((Limb[])Enum.GetValues(typeof(Limb))).Select(Limbs.Bit).ToList();
            Assert.AreEqual(bits.Count, bits.Distinct().Count());
            foreach (int b in bits) Assert.AreEqual(b, Limbs.LostOf(Limbs.Pack(MonsterKind.Umbra, b)));
            foreach (MonsterKind k in Enum.GetValues(typeof(MonsterKind))) Assert.AreEqual(k, Limbs.KindOf(Limbs.Pack(k, 5)));
        }

        [Test]
        public void LoosePiecesKnowWhereTheyCameFrom()
        {
            foreach (var k in Kinds)
                foreach (Limb l in Enum.GetValues(typeof(Limb)))
                {
                    ushort v = Limbs.Piece(k, l);
                    Assert.IsTrue(Limbs.IsPiece(v));
                    Assert.AreEqual(k, Limbs.PieceKind(v));
                    Assert.AreEqual(l, Limbs.PieceLimb(v));
                }
            Assert.IsFalse(Limbs.IsPiece(1 | 5 << 3));
            Assert.IsFalse(Limbs.IsPiece((ushort)(7 | 5 << 3 | Limbs.HalfMonkey))); // a monkey torn from top to bottom
        }

        [Test]
        public void TheHeadIsDeadlyAndEverythingElseCosts()
        {
            foreach (var k in Kinds)
                foreach (var l in Limbs.Has(k))
                {
                    if (l == Limb.Head) Assert.IsTrue(Limbs.Deadly(k, l));
                    Assert.Greater(Limbs.Share(k, l), 0f);
                    Assert.LessOrEqual(Limbs.Share(k, l), 1f);
                }
            Assert.IsFalse(Limbs.Deadly(MonsterKind.Brute, Limb.ArmL));
        }

        [Test]
        public void LegsMatter()
        {
            int one = Limbs.Bit(Limb.LegL), two = one | Limbs.Bit(Limb.LegR), arms = Limbs.Bit(Limb.ArmL) | Limbs.Bit(Limb.ArmR);
            foreach (var k in new[] { MonsterKind.Brute, MonsterKind.Gnash, MonsterKind.Hollow, MonsterKind.OreGolem })
            {
                Assert.AreEqual(1f, Limbs.Speed(k, 0));
                Assert.Less(Limbs.Speed(k, one), 1f);
                Assert.Less(Limbs.Speed(k, two), Limbs.Speed(k, one));
                Assert.Greater(Limbs.Speed(k, two), 0f, "it drags itself along by its arms");
                Assert.AreEqual(0f, Limbs.Speed(k, two | arms));
                Assert.Less(Limbs.Reach(k, arms), Limbs.Reach(k, Limbs.Bit(Limb.ArmL)));
            }
            Assert.Greater(Limbs.Speed(MonsterKind.Crawler, one), 0.7f, "it has five more");
            Assert.AreEqual(0f, Limbs.Speed(MonsterKind.Mimic, arms), "monkeys walk on their hands");
        }

        [Test]
        public void TheSwarmGetsSmaller()
        {
            Assert.AreEqual(0, Limbs.DeadBugs(60, 60));
            Assert.AreEqual(12, Limbs.DeadBugs(0, 60));
            Assert.AreEqual(6, Limbs.DeadBugs(30, 60));
            Assert.AreEqual(11, Limbs.DeadBugs(1, 60), "while it lives there's always one left");
        }
    }
}
