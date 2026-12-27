using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class LooksTests
    {
        [Test]
        public void MirrorsAndRainAreTooMuchForAQuest2()
        {
            Assert.IsFalse(Look.Strong(Headset.Quest2));
            Assert.IsTrue(Look.Strong(Headset.Quest3));
            for (int i = 0; i < Look.Headsets.Length; i++) { var l = Look.Of(Look.Best((Headset)i), (Headset)i); Assert.IsFalse(l.Mirrors || l.Air || l.Rain, Look.Headsets[i]); }
        }

        [Test]
        public void YourOwnSettingsSurviveTheSave()
        {
            var a = new Look { Sharp = 130, Grass = 3, Far = 2, Bumps = true, Bloom = true, Rain = true };
            Assert.AreEqual(a, Look.Open(a.Pack()));
            Assert.AreEqual(50, Look.Open(1).Sharp);
        }
    }
}
