using System;
using NUnit.Framework;
using Boscis.Core;

public class RingTests
{
    [Test] public void WaitsThenCloses()
    {
        var r = new Ring(0, 0, 100, new Random(1));
        Assert.IsFalse(r.Tick(40)); Assert.AreEqual(100, r.R);
        Assert.IsTrue(r.Tick(6)); Assert.IsTrue(r.Closing);
        for (int i = 0; i < 400 && r.Closing; i++) r.Tick(0.1f);
        Assert.AreEqual(60, r.R, 0.5f); Assert.AreEqual(1, r.Step);
    }
    [Test] public void EachCircleLiesInTheLast()
    {
        for (int seed = 0; seed < 60; seed++)
        {
            var r = new Ring(5, -8, 120, new Random(seed));
            while (!r.Over)
            {
                double d = Math.Sqrt((r.NextX - r.X) * (r.NextX - r.X) + (r.NextZ - r.Z) * (r.NextZ - r.Z));
                if (!r.Closing) Assert.LessOrEqual(d + r.NextR, r.R + 0.01);
                r.Tick(0.5f);
            }
            Assert.Less(r.R, 2f);
        }
    }
    [Test] public void HurtsMoreEveryTime() { for (int i = 1; i < Ring.Stages.Length; i++) Assert.Greater(Ring.Stages[i].Sting, Ring.Stages[i - 1].Sting); }
}
