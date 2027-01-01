using System;
using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Core.Tests
{
    public class SeaTests
    {
        [Test] public void DeeperAndBiggerIsWorthMore()
        {
            foreach (Packages.Size s in Enum.GetValues(typeof(Packages.Size))) Assert.Greater(Packages.Worth(s, 40f), Packages.Worth(s, 5f));
            Assert.Greater(Packages.Worth(Packages.Size.Big, 10f), Packages.Worth(Packages.Size.Small, 10f));
            Assert.Greater(Packages.Worth(Packages.Size.Black, 10f), Packages.Worth(Packages.Size.Big, 10f));
            var rng = new Random(4);
            Assert.AreEqual(0, Enumerable.Range(0, 400).Count(_ => Packages.Roll(rng, 5f) == Packages.Size.Black), "the black ones are never near");
            Assert.Greater(Enumerable.Range(0, 400).Count(_ => Packages.Roll(rng, 45f) == Packages.Size.Black), 20);
        }

        [Test] public void AFullNetIsSlowButYouStillMove()
        {
            Assert.AreEqual(1f, Packages.Drag(0));
            Assert.Less(Packages.Drag(4), Packages.Drag(1));
            Assert.GreaterOrEqual(Packages.Drag(99), 0.5f);
        }

        [Test] public void TheLockerMakesYouBetterAndCosts()
        {
            var p = new Profile(new SaveData());
            Assert.AreEqual(75f, p.Air);
            Assert.AreEqual(2, p.Room);
            Assert.AreEqual(BuyResult.NotEnoughCoins, p.Buy("Tank2"));
            p.AddCoins(1000);
            Assert.AreEqual(BuyResult.Bought, p.Buy("Tank2"));
            Assert.AreEqual(BuyResult.AlreadyOwned, p.Buy("Tank2"));
            Assert.AreEqual(BuyResult.Unknown, p.Buy("Jetpack"));
            Assert.AreEqual(120f, p.Air);
            Assert.AreEqual(700, p.Data.Coins);
            foreach (Slot s in new[] { Slot.Tank, Slot.Bag, Slot.Fins, Slot.Lamp })
            {
                var all = ShopCatalog.Of(s).ToList();
                Assert.IsTrue(all[0].Free, s.ToString());
                for (int i = 1; i < all.Count; i++) { Assert.Greater(all[i].Price, all[i - 1].Price); Assert.Greater(all[i].Index, all[i - 1].Index); }
            }
        }

        [Test] public void YouOnlyPickMonstersThatAreYours()
        {
            var p = new Profile(new SaveData());
            Assert.IsTrue(p.Has((MonsterKind)p.Data.Monster));
            var locked = ((MonsterKind[])Enum.GetValues(typeof(MonsterKind))).First(k => !p.Has(k) && ShopCatalog.For(k) != null);
            Assert.IsFalse(p.Pick(locked));
            p.UnlockAll();
            Assert.IsTrue(p.Pick(locked));
        }

        [Test] public void OnlyEightModesAreLeftAndEachHasAPlace()
        {
            Assert.AreEqual(8, ModeCatalog.All.Count);
            foreach (var m in ModeCatalog.All) Assert.IsNotEmpty(MapCatalog.AllFor(m.Mode), m.Name);
        }

        [Test] public void ColoursAndNamesAreCleaned()
        {
            var p = new Profile(new SaveData());
            p.SetColorLevel(0, 10); p.SetColorLevel(1, 99); p.SetColorLevel(2, -3);
            Assert.AreEqual(10, p.ColorLevel(0)); Assert.AreEqual(10, p.ColorLevel(1)); Assert.AreEqual(1, p.ColorLevel(2));
            p.SetName("ab-c!d this is far too long");
            Assert.IsTrue(p.Data.Name.StartsWith("ABCD") && p.Data.Name.Length <= Names.MaxLength);
        }
    }
}
