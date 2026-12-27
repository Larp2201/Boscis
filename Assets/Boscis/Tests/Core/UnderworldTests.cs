using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class UnderworldTests
    {
        [Test] public void ABagHoldsTenThingsAndTheFenceEmptiesIt()
        {
            var b = new Swag();
            Assert.IsFalse(b.Add("gold"), "no bag, no loot");
            b.Wear(true);
            Assert.IsFalse(b.Add("sofa"), "nobody buys that");
            for (int i = 0; i < Underworld.BagHolds; i++) Assert.IsTrue(b.Add(i % 2 == 0 ? "gold" : "blue"));
            Assert.IsTrue(b.Full);
            Assert.IsFalse(b.Add("gold"));
            b.Wear(false);
            Assert.IsTrue(b.On, "you can't fold up a full bag");
            Assert.AreEqual(5 * Underworld.Worth("gold") + 5 * Underworld.Worth("blue"), b.Empty());
            Assert.AreEqual(0, b.Count);
            b.Wear(false);
            Assert.IsFalse(b.On);
        }

        [Test] public void ThePoliceForgetYouOneStarAtATime()
        {
            var h = new Heat();
            Assert.IsTrue(h.Raise(2));
            Assert.IsFalse(h.Raise(1), "it doesn't get better by doing something smaller");
            for (int i = 0; i < 100; i++) Assert.IsFalse(h.Tick(1f, true), "they see you");
            Assert.AreEqual(1f, h.Hot, 0.001f);
            float t = 0f;
            while (h.Stars > 0 && t < 500f) { h.Tick(0.5f, false); t += 0.5f; }
            Assert.AreEqual(0, h.Stars);
            Assert.AreEqual(Underworld.Forget(2) + Underworld.Forget(1), t, 1.5f);
            h.Raise(99);
            Assert.AreEqual(Underworld.MaxStars, h.Stars);
        }

        [Test] public void PricesMakeSense()
        {
            Assert.IsTrue(Underworld.Guns.All(w => w.Cost > 0 && Weapons.Get((WeaponId)w.Item) != null && !Weapons.Gold((WeaponId)w.Item)), "gold guns aren't for sale");
            Assert.AreEqual(Underworld.Guns.Length, Underworld.Guns.Select(w => w.Item).Distinct().Count());
            Assert.IsTrue(Underworld.Snacks.All(w => w.Cost > 0 && w.Cost < Underworld.Pocket));
            foreach (var g in new[] { WeaponId.GoldPistol, WeaponId.GoldSmg, WeaponId.GoldRifle }) Assert.Greater(Underworld.Worth(g), 0);
            Assert.AreEqual(0, Underworld.Worth(WeaponId.Pistol));
            for (int s = 0; s < 12; s++) for (int d = 0; d < 100; d += 7)
            {
                Assert.GreaterOrEqual(Underworld.Till(s, false, d), 160);
                Assert.Greater(Underworld.Till(s, true, d), 400);
            }
            Assert.AreEqual(0, Underworld.Police(0));
            Assert.Greater(Underworld.Police(3), Underworld.Police(1));
            Assert.LessOrEqual(Underworld.Bill(999999), 500);
            Assert.AreEqual(0, Underworld.Bill(5));
        }

        [Test] public void CashNeverGoesBelowNothing()
        {
            var p = new Profile(new SaveData());
            int had = p.Data.Cash;
            Assert.IsFalse(p.Cash(-had - 1));
            Assert.AreEqual(had, p.Data.Cash);
            Assert.IsTrue(p.Cash(-had));
            Assert.IsTrue(p.Cash(50));
            Assert.AreEqual(50, p.Data.Cash);
            for (int i = 0; i < 5; i++) p.Cash(Underworld.MostCash);
            Assert.AreEqual(Underworld.MostCash, p.Data.Cash);
        }
    }
}
