using System.Linq;
using NUnit.Framework;
using Boscis.Core;

public class WildsTests
{
    static void Get(Wilds w, Growth g, int n) { for (int i = 0; i < n; i++) { Assert.Greater(w.Bite(g), 0, g.ToString()); w.Take(g); } }
    [Test] public void AllTheWayToTheHeart()
    {
        var w = new Wilds();
        Assert.AreEqual(0, w.Bite(Growth.Rock)); Assert.AreEqual(0, w.Bite(Growth.StarOre));
        Get(w, Growth.Tree, 12); Assert.IsTrue(w.Make(Wilds.Get("pick1"))); Assert.IsFalse(w.Make(Wilds.Get("pick1")));
        Get(w, Growth.Rock, 10); Get(w, Growth.Coal, 8); Assert.AreEqual(0, w.Bite(Growth.Iron)); Assert.IsTrue(w.Make(Wilds.Get("pick2")));
        Get(w, Growth.Iron, 10); Assert.AreEqual(0, w.Bite(Growth.Gold)); Assert.IsTrue(w.Make(Wilds.Get("pick3")));
        Get(w, Growth.Gold, 3); Assert.IsTrue(w.Make(Wilds.Get("gate")));
        Get(w, Growth.AetherOre, 3); Assert.AreEqual(0, w.Bite(Growth.StarOre)); Assert.IsTrue(w.Make(Wilds.Get("pick4")));
        Get(w, Growth.StarOre, 2); Assert.IsTrue(w.Make(Wilds.Get("star"))); Assert.Greater(w.Bite(Growth.Heart), 0);
        Assert.IsTrue(w.Have.All(n => n >= 0)); StringAssert.Contains("heart", w.Next);
    }
    [Test] public void DayAndNight()
    {
        var w = new Wilds();
        Assert.AreEqual(0, w.Beasts(4)); Assert.IsTrue(w.Tick(Wilds.DayLong + 1)); Assert.IsTrue(w.Night); Assert.Greater(w.Beasts(1), 0);
        Assert.IsTrue(w.Tick(Wilds.NightLong + 1)); Assert.IsFalse(w.Night); Assert.AreEqual(2, w.Day);
    }
    [Test] public void BuildingTakesWood() { var w = new Wilds(); Assert.IsFalse(w.Build(0)); w.Take(Growth.Tree); Assert.IsTrue(w.Build(0)); Assert.AreEqual(0, w.Have[0]); Assert.IsFalse(w.Build(99)); }
}
