using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Core.Tests
{
    public class WayOutTests
    {
        [Test]
        public void EveryLevelHasAMapAndSomethingToDo()
        {
            foreach (var s in WayOut.Stops)
            {
                Assert.IsTrue(MapCatalog.Exists(s.Map), s.Map);
                Assert.IsNotEmpty(s.Name);
                Assert.IsNotEmpty(s.Goal);
                Assert.AreEqual(s.Task == WayTask.Collect || s.Task == WayTask.Levers, s.Need > 0, s.Level);
                Assert.AreEqual(s.Task == WayTask.Collect, s.Item > 0, s.Level);
                if (s.Task != WayTask.Swim) Assert.IsNotEmpty(s.Hunters, s.Level);
            }
            Assert.AreEqual(WayOut.Stops.Count, WayOut.Stops.Select(s => s.Map).Distinct().Count(), "every level only once");
            Assert.AreEqual("backrooms", WayOut.At(0).Map);
            Assert.AreEqual("backrooms_run", WayOut.At(99).Map);
        }

        [Test]
        public void ItStartsInLevelZeroAndOnlyThere()
        {
            Assert.AreEqual(new[] { "backrooms" }, MapCatalog.All.Where(m => m.Built && m.Fits(GameMode.Backrooms)).Select(m => m.Id).ToArray());
            Assert.IsFalse(MapCatalog.Get("backrooms_ocean").Fits(GameMode.Infection));
            Assert.IsTrue(MapCatalog.Get("backrooms_hotel").Fits(GameMode.BotIsMonster));
        }

        [Test]
        public void ItRemembersHowFarYouGot()
        {
            var p = new Profile(new SaveData());
            p.WayTo(3);
            Assert.AreEqual(3, p.Data.WayOut);
            p.WayTo(1); // with a friend who's not as far
            Assert.AreEqual(3, p.Data.WayOut);
            p.WayTo(WayOut.Stops.Count);
            Assert.AreEqual(0, p.Data.WayOut);
            Assert.AreEqual(1, p.Data.WayOuts);
            Assert.AreEqual(1, WayOut.After(0));
            Assert.AreEqual(0, WayOut.After(WayOut.Stops.Count - 1));
        }

        [Test]
        public void TheDeepOnlyComesWhenYouStayInTheWater()
        {
            var d = new Depths();
            for (int i = 0; i < 30; i++) d.Tick(1, true, 0.1f);
            Assert.AreEqual(-1, d.Prey());
            Assert.AreEqual(Depths.Slow, d.Speed(-1));
            for (int i = 0; i < 20; i++) d.Tick(1, true, 0.1f);
            Assert.AreEqual(1, d.Prey());
            Assert.AreEqual(Depths.Fast, d.Speed(1));
            for (int i = 0; i < 80; i++) d.Tick(1, true, 0.1f);
            Assert.AreEqual(Depths.Fury, d.Speed(1));
            for (int i = 0; i < 40; i++) d.Tick(1, false, 0.1f);
            Assert.AreEqual(-1, d.Prey());
        }
    }
}
