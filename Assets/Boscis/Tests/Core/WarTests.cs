using System;
using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class WarTests
    {
        [Test] public void EveryWarMapHasFiveClassesWithRealWeapons()
        {
            foreach (var m in War.Maps)
            {
                Assert.IsTrue(MapCatalog.Get(m).Fits(GameMode.War), m);
                Assert.IsFalse(MapCatalog.Get(m).Fits(GameMode.Siege), m);
                var all = War.Of(m);
                Assert.AreEqual(5, all.Count);
                Assert.AreEqual(5, all.Select(c => c.Name).Distinct().Count());
                foreach (var c in all)
                {
                    Assert.IsNotNull(Weapons.Get(c.First), c.Name);
                    Assert.IsTrue(c.Second == WeaponId.None || Weapons.Get(c.Second) != null && c.Second != c.First, c.Name);
                    Assert.IsTrue(c.Hp >= 70 && c.Hp <= 160 && c.Speed >= 0.7f && c.Speed <= 1.4f);
                }
                for (int i = 0; i < 40; i++) Assert.Less(War.BotClass(m, i), 5);
            }
            Assert.IsFalse(MapCatalog.Get("school").Fits(GameMode.War));
            Assert.IsTrue(War.Of("war_ancient").Any(c => c.Horse));
            Assert.AreEqual(2, Inventory.SlotsFor(GameMode.War));
        }

        [Test] public void SideAndClassFitInOneByte()
        {
            for (int s = 0; s < 2; s++) for (int c = 0; c < 5; c++) { byte b = War.Pack(s, c); Assert.AreEqual(s, War.SideOf(b)); Assert.AreEqual(c, War.ClassOf(b)); }
        }

        [Test] public void FlagsTurnAndTicketsRunOut()
        {
            var b = new Battle();
            Assert.AreEqual(-1, b.Owner(0));
            int taken = -1;
            for (int i = 0; i < 200 && taken < 0; i++) taken = b.Stand(0, 0, 3, 0.1f);
            Assert.AreEqual(1, taken);
            Assert.AreEqual(-1, b.Stand(0, 2, 2, 5f), "as many of both: nothing happens");
            Assert.AreEqual(1, b.Held(1));
            float was = b.Left[0];
            b.Tick(10f);
            Assert.Less(b.Left[0], was);
            Assert.AreEqual(War.Tickets, b.Left[1]);
            Assert.AreEqual(-1, b.Winner(false));
            Assert.AreEqual(1, b.Winner(true));
            b.Lose(0, 500);
            Assert.AreEqual(1, b.Winner(false));
            CollectionAssert.AreEqual(b.Flags.Select(f => (float)Math.Round(f)), Battle.Read(b.Text));
            Assert.AreEqual(War.Tickets, b.Score % 1000);
            Assert.AreEqual(3, Battle.Read("nonsense").Length);
        }
    }
}
