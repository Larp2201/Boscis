using System;
using NUnit.Framework;
using Boscis.Core;

public class WinterTests
{
    static void Run(Winter w, float s) { for (float t = 0; t < s; t += 0.5f) w.Tick(0.5f); }

    [Test] public void FirstEveningNightDay()
    {
        var w = new Winter();
        Run(w, Winter.Dusk); Assert.AreEqual(Hour.Night, w.Now); Assert.AreEqual(1, w.Night); Assert.IsTrue(w.Burns);
        Run(w, Winter.NightLong); Assert.AreEqual(Hour.Day, w.Now); Assert.AreEqual(2, w.Night);
    }
    [Test] public void TheyTakeTurns()
    {
        var w = new Winter(); bool first = w.KrampusAtHome;
        Run(w, Winter.Dusk + Winter.NightLong); Assert.AreNotEqual(first, w.KrampusAtHome);
    }
    [Test] public void NoWoodNoFire()
    {
        var w = new Winter { Wood = 0 };
        Run(w, Winter.Dusk); Assert.IsFalse(w.Burns);
        bool hurts = false; for (int i = 0; i < 20; i++) hurts |= w.Freezes(0.5f);
        Assert.IsTrue(hurts);
    }
    [Test] public void WhatYouStartWithLastsTheFirstNight() { var w = new Winter(); Run(w, Winter.Dusk + Winter.NightLong - 1f); Assert.IsTrue(w.Burns); }
    [Test] public void BreakfastAndRobbery()
    {
        var w = new Winter { Food = 3, Water = 1 };
        Assert.AreEqual(1, w.Breakfast(2)); Assert.AreEqual(1, w.Food); Assert.AreEqual(0, w.Water);
        w.Food = 4; w.Water = 4; w.Wood = 4; Assert.AreEqual(6, w.Robbed()); Assert.AreEqual(2, w.Food);
        w.Stow("meat"); Assert.AreEqual(4, w.Food); Assert.IsFalse(w.Stow("chest"));
    }
    [Test] public void FiveNightsAndYouMadeIt()
    {
        var w = new Winter { Wood = 99 };
        Run(w, Winter.Dusk + 5 * Winter.NightLong + 4 * Winter.DayLong + 2f);
        Assert.IsTrue(w.Won); Assert.Greater(w.Pay(true), w.Pay(false));
    }
    [Test] public void PoliceGetNervousAndCalmDown()
    {
        var h = new Hunch(); h.Tick(5f, 1, 0); float n = h.Nerves; Assert.Greater(n, 20f); h.Tick(5f, 0, 0); Assert.Less(h.Nerves, n);
        h.Tick(30f, 3, 3); Assert.IsTrue(h.Snaps()); Assert.IsFalse(h.Snaps());
    }
    [Test] public void MostlyTheWrongBoxFirst()
    {
        var h = new Hunch(); var r = new Random(4); int hit = 0;
        for (int i = 0; i < 1000; i++) if (h.Next(r, 9, b => b == 3, b => true, 1) == 3) hit++;
        Assert.Greater(hit, 120); Assert.Less(hit, 320);
        Assert.AreEqual(-1, h.Next(r, 0, b => true, b => true, 1)); Assert.AreEqual(-1, h.Next(r, 4, b => true, b => false, 1));
    }
}
