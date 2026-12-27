using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class LooksTests
    {
        [Test]
        public void NoRayTracingOnAQuest2()
        {
            Assert.IsFalse(Look.Can(Style.RayTracing, Headset.Quest2));
            Assert.IsTrue(Look.Can(Style.Epic, Headset.Quest2));
            Assert.IsTrue(Look.Can(Style.RayTracing, Headset.Quest3));
        }

        [Test]
        public void EveryHeadsetGetsSomethingItCanDo()
        {
            for (int i = 0; i < Look.Headsets.Length; i++) Assert.IsTrue(Look.Can(Look.Best((Headset)i), (Headset)i), Look.Headsets[i]);
        }

        [Test]
        public void EpicIsAboutHalfOfRayTracing()
        {
            var e = Look.Of(Style.Epic, Headset.Quest3);
            var r = Look.Of(Style.RayTracing, Headset.Quest3);
            Assert.IsTrue(e.Shine && e.Bloom && e.Grade && !e.Mirrors && !e.Air && !e.Rain);
            Assert.IsTrue(r.Shine && r.Bloom && r.Grade && r.Mirrors && r.Air && r.Rain);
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
