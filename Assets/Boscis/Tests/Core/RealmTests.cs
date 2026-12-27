using System;
using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Core.Tests
{
    public class RealmTests
    {
        [Test]
        public void TheMapMakesSense()
        {
            for (int i = 0; i < Realm.Count; i++)
            {
                Assert.IsTrue(War.Has(Realm.Lands[i].Map), Realm.Lands[i].Map);
                foreach (int n in Realm.Lands[i].Next) { Assert.AreNotEqual(i, n); Assert.IsTrue(Realm.Borders(n, i), $"{i} knows {n}, but not the other way round"); }
                for (int j = 0; j < i; j++) Assert.Greater(Math.Abs(Realm.Lands[i].X - Realm.Lands[j].X) + Math.Abs(Realm.Lands[i].Z - Realm.Lands[j].Z), 0.9f);
            }
            foreach (var m in War.Maps)
            {
                Assert.IsTrue(MapCatalog.Exists(m), m);
                Assert.AreEqual(5, War.Of(m).Count);
                foreach (Troop t in Enum.GetValues(typeof(Troop))) Assert.IsTrue(War.Of(m).Any(c => War.KindOf(c) == t), $"{m} has no {t}");
            }
        }

        [Test]
        public void ArmiesMarchOnceAndOnlyNextDoor()
        {
            var r = Realm.Fresh();
            Assert.AreEqual(MoveIs.No, r.Move(0, 13));
            Assert.AreEqual(MoveIs.No, r.Move(13, 12), "that isn't your army");
            int all = r.Size(1) + r.Size(0);
            Assert.AreEqual(MoveIs.Moved, r.Move(1, 0));
            Assert.AreEqual(all, r.Size(0));
            Assert.AreEqual(0, r.Size(1));
            Assert.AreEqual(MoveIs.No, r.Move(0, 3), "they already marched");
            Assert.AreEqual(MoveIs.Battle, r.Move(2, 3));
            Assert.IsTrue(r.Fighting);
            Assert.AreEqual(MoveIs.No, r.Move(2, 5));
            r.Fought(true, 0.5f);
            Assert.AreEqual(Realm.Red, r.Owner[3]);
            Assert.AreEqual(4, r.Size(3));
            Assert.AreEqual(0, r.Size(2));
        }

        [Test]
        public void GoldBuysSoldiers()
        {
            var r = Realm.Fresh();
            int before = r.Size(0), gold = r.Gold[0];
            Assert.IsTrue(r.Recruit(0, Troop.Horse));
            Assert.AreEqual(before + Realm.Batch, r.Size(0));
            Assert.AreEqual(gold - Realm.Price(Troop.Horse), r.Gold[0]);
            Assert.IsFalse(r.Recruit(13, Troop.Foot));
            r.Gold[0] = 10;
            Assert.IsFalse(r.Recruit(0, Troop.Foot));
            r.EndTurn(); r.EndTurn();
            Assert.AreEqual(10 + r.Income(0), r.Gold[0]);
            Assert.AreEqual(2, r.Turn);
        }

        [Test]
        public void BiggerArmiesWinMoreOften()
        {
            var r = Realm.Fresh();
            Assert.Greater(r.Odds(0, 3), 0.6);
            Assert.Less(r.Odds(3, 0), 0.3);
        }

        [Test]
        public void ItCanBeSavedAndReadAgain()
        {
            var r = Realm.Fresh();
            r.Move(2, 3);
            Assert.AreEqual(r.ToString(), Realm.Read(r.ToString()).ToString());
            Assert.IsNull(Realm.Read("nonsense"));
            Assert.IsNull(Realm.Read(""));
        }

        [Test]
        public void TwoGeneralsPlayUntilSomebodyWins()
        {
            int red = 0, over = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var rng = new Random(seed);
                var r = Realm.Fresh();
                for (int turn = 0; turn < 160 && r.Winner < 0; turn++)
                {
                    int a, b, steps = 0;
                    while (r.Think(rng, out a, out b))
                    {
                        if (r.Fighting) r.Auto(rng);
                        Assert.Less(steps++, 200, "it never stops thinking");
                        if (r.Winner >= 0) break;
                    }
                    for (int i = 0; i < Realm.Count; i++) { Assert.LessOrEqual(r.Size(i), Realm.Most); for (int k = 0; k < 3; k++) Assert.GreaterOrEqual(r.Men[i, k], 0); }
                    r.EndTurn();
                }
                if (r.Winner >= 0) over++;
                if (r.Winner == 0) red++;
            }
            Assert.Greater(over, 34, "wars end");
            Assert.Greater(red, 8); Assert.Less(red, 32);
        }

        [Test]
        public void TheFieldIsFullButNotTooFull()
        {
            var r = Realm.Fresh();
            Assert.AreEqual(War.Side, Realm.Field(60));
            Assert.AreEqual(5, Realm.Field(2));
            Assert.Greater(Realm.Tickets(40), Realm.Tickets(10));
            foreach (var m in War.Maps) for (int n = 0; n < 15; n++) { int c = r.ClassFor(0, m, n); Assert.IsTrue(c >= 0 && c < 5); }
        }
    }
}
