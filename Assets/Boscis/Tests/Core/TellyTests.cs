using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class TellyTests
    {
        [Test]
        public void FindsTheRightBrackets()
        {
            const string page = "x{\"a\":1,\"userInfo\":{\"nickname\":\"A } \\\" ]\",\"n\":{\"b\":2}},\"videoList\":[{\"id\":\"1\"},{\"id\":\"2\"}]}y";
            Assert.AreEqual("{\"nickname\":\"A } \\\" ]\",\"n\":{\"b\":2}}", TellyFeed.Slice(page, "userInfo"));
            Assert.AreEqual("[{\"id\":\"1\"},{\"id\":\"2\"}]", TellyFeed.Slice(page, "videoList"));
            Assert.AreEqual("", TellyFeed.Slice(page, "nothing"));
            Assert.AreEqual("", TellyFeed.Slice(page, "a"));
            Assert.AreEqual("", TellyFeed.Slice("{\"userInfo\":{\"cut", "userInfo"));
            Assert.AreEqual("", TellyFeed.Slice(null, "userInfo"));
        }

        [Test]
        public void ShowsOnlyLettersItHas()
        {
            Assert.AreEqual("Larpfx", TellyFeed.Plain("Larpfx \u2316", 40));
            Assert.AreEqual("so sad", TellyFeed.Plain("so @somebody sad \ud83d\ude2d", 40));
            Assert.AreEqual("aaaaaaa...", TellyFeed.Plain("aaaaaaaaaaaaaaa", 10));
            Assert.AreEqual("", TellyFeed.Plain(null, 10));
            Assert.AreEqual("one two\nthree", TellyFeed.Wrap("one two three", 8, 3));
        }
    }
}
