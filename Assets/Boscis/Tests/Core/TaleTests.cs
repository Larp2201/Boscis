using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Core.Tests
{
    public class TaleTests
    {
        [Test]
        public void ThirtyTwoMissionsInThreeArcsAndOneMore()
        {
            Assert.AreEqual(33, Tale.All.Length);
            Assert.AreEqual(8, Tale.All.Count(c => c.Arc == 1)); Assert.AreEqual(8, Tale.All.Count(c => c.Arc == 2)); Assert.AreEqual(16, Tale.All.Count(c => c.Arc == 3));
            Assert.AreEqual(1, Tale.Next(0)); Assert.AreEqual(33, Tale.Next(32)); Assert.AreEqual(0, Tale.Next(33));
        }

        [Test]
        public void EveryStepCanBeFinished()
        {
            for (int n = 1; n <= Tale.Gold; n++)
                foreach (byte end in new[] { Tale.Gang, Tale.Alone })
                {
                    var steps = Tale.Of(n, end);
                    Assert.IsTrue(steps.Length > 0, n + " has steps");
                    foreach (var s in steps)
                    {
                        Assert.IsTrue(s.Say.Length > 0 && s.Say.Length < 75, n + ": " + s.Say);
                        Assert.IsTrue(s.Do == Deed.Lose || s.At != "", n + ": " + s.Say + " is somewhere");
                        Assert.IsTrue(s.Do != Deed.Hold || s.Seconds > 0f, n + ": holding takes time");
                        Assert.IsTrue(s.Do != Deed.Lose || s.Many >= 1 && s.Many <= 5);
                    }
                }
        }

        [Test]
        public void YouChooseOnceBeforeTheLastMission()
        {
            for (int n = 1; n <= Tale.Gold; n++) Assert.AreEqual(n == 31 ? 1 : 0, Tale.Of(n, Tale.Gang).Count(s => s.Do == Deed.Choose), "mission " + n);
            Assert.AreNotEqual(Tale.Of(32, Tale.Gang)[0].Say, Tale.Of(32, Tale.Alone)[0].Say);
        }

        [Test]
        public void TheGangComesAndGoes()
        {
            Assert.IsTrue(Tale.Here(Pal.Dial, 1, 0)); Assert.IsFalse(Tale.Here(Pal.Dial, 4, 0)); Assert.IsTrue(Tale.Here(Pal.Dial, 16, 0)); Assert.IsFalse(Tale.Here(Pal.Dial, 17, 0));
            Assert.IsFalse(Tale.Here(Pal.Wings, 8, 0)); Assert.IsTrue(Tale.Here(Pal.Wings, 9, 0));
            Assert.IsFalse(Tale.Here(Pal.Socket, 33, Tale.Alone)); Assert.IsTrue(Tale.Here(Pal.Socket, 33, Tale.Gang));
        }

        [Test]
        public void RespectMakesThingsCheaper()
        {
            Assert.AreEqual(100, Respect.Price(100, 0)); Assert.AreEqual(75, Respect.Price(100, 200)); Assert.AreEqual(1, Respect.Price(1, 400));
            Assert.AreEqual(0, Respect.After(3, Respect.Robbery)); Assert.AreEqual(400, Respect.After(399, 8));
        }
    }
}
