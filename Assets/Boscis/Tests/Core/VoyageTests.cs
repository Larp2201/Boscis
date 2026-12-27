using System;
using System.Collections.Generic;
using Boscis.Core;
using NUnit.Framework;

namespace Boscis.Tests
{
    public class VoyageTests
    {
        [Test]
        public void YouSailThenSomethingHappensThenYouSail()
        {
            var v = new Voyage(new Random(3)) { Port = Sea.Raiders, Starboard = Sea.Island };
            v.Steer(-1);
            Assert.IsFalse(v.Tick(5f, 4));
            Assert.IsTrue(v.Tick(8f, 4));
            Assert.AreEqual(Sea.Raiders, v.Now);
            Assert.IsTrue(v.Tick(Voyage.For(Sea.Raiders) + 0.1f, 4));
            Assert.AreEqual(Sea.Sailing, v.Now);
        }

        [Test]
        public void ThereIsAlwaysAHarbourSoonerOrLaterAndAlwaysAChoice()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var v = new Voyage(new Random(seed));
                int since = 0;
                for (int i = 0; i < 40; i++)
                {
                    v.Food = 100f;
                    v.Tick(v.Left + 0.01f, 1);
                    if (v.Now != Sea.Sailing) continue;
                    Assert.AreNotEqual(v.Port, v.Starboard);
                    since = v.Port == Sea.Harbour || v.Starboard == Sea.Harbour ? 0 : since + 1;
                    Assert.Less(since, 5);
                }
            }
        }

        [Test]
        public void HungryCrewsAlwaysGetAChanceToEat()
        {
            var food = new HashSet<Sea> { Sea.Island, Sea.Harbour, Sea.Flotsam, Sea.Whale };
            for (int seed = 0; seed < 60; seed++)
            {
                var v = new Voyage(new Random(seed)) { Food = 20f };
                v.Tick(v.Left + 0.01f, 1);
                v.Food = 20f;
                v.Tick(v.Left + 0.01f, 1);
                Assert.IsTrue(food.Contains(v.Port) || food.Contains(v.Starboard));
            }
        }

        [Test]
        public void LongerIsWorthMoreAndSinkingCostsMost()
        {
            var v = new Voyage(new Random(1));
            v.Stow("chest"); v.Stow("chest");
            Assert.AreEqual(90, v.Pay(true));
            Assert.AreEqual(30, v.Pay(false));
            for (int i = 0; i < 240; i++) v.Tick(1f, 1);
            Assert.AreEqual(2f, v.Multi, 0.001f);
            Assert.AreEqual(180, v.Pay(true));
            for (int i = 0; i < 4000; i++) v.Tick(1f, 1);
            Assert.AreEqual(6f, v.Multi, 0.001f);
        }

        [Test]
        public void HolesSinkYouAndBarrelsFeedYou()
        {
            var v = new Voyage(new Random(1)) { Holes = 4 };
            for (int i = 0; i < 60; i++) v.Tick(1f, 1);
            Assert.IsTrue(v.Sunk);
            v.Food = 10f;
            v.Stow("food");
            Assert.AreEqual(10f + Voyage.PerBarrel, v.Food, 0.001f);
        }
    }
}
