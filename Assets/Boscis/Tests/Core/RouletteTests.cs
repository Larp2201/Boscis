using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace Boscis.Core.Tests
{
    public class RouletteTests
    {
        static RouletteGame Game(int seed, int players = 4) => new RouletteGame(new Random(seed), Enumerable.Range(1, players));

        [Test]
        public void AnybodyCanStart()
        {
            var g = Game(1);
            g.Begin(3);
            Assert.AreEqual(3, g.Turn);
            g.Begin(99);
            Assert.AreEqual(3, g.Turn, "somebody who isn't at the table can't");
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, g.Alive);
        }

        [Test]
        public void ABlankOnYourselfMeansYouGoAgain()
        {
            for (int s = 0; s < 50; s++)
            {
                var g = Game(s);
                int me = g.Turn;
                if (g.Shoot(me)) Assert.AreNotEqual(me, g.Turn);
                else { Assert.AreEqual(me, g.Turn); Assert.AreEqual(1, g.Streak); Assert.AreEqual(5, g.Left); }
            }
        }

        [Test]
        public void ShootingSomebodyElseEndsYourTurnEitherWay()
        {
            for (int s = 0; s < 50; s++)
            {
                var g = Game(s);
                int me = g.Turn, other = g.Alive.First(p => p != me);
                bool bang = g.Shoot(other);
                Assert.AreNotEqual(me, g.Turn);
                Assert.AreEqual(!bang, g.Alive.Contains(other));
                Assert.AreEqual(0, g.Streak);
            }
        }

        [Test]
        public void SomewhereInSixThereIsAlwaysOneBullet()
        {
            for (int s = 0; s < 200; s++)
            {
                var g = Game(s, 2);
                int me = g.Turn, clicks = 0;
                while (!g.Shoot(me)) clicks++;
                Assert.Less(clicks, 6);
                Assert.AreEqual(6, g.Left, "loaded again and spun");
                Assert.AreNotEqual(me, g.Winner);
                Assert.AreNotEqual(-1, g.Winner);
            }
        }

        [Test]
        public void TurnsGoRoundTheTableAndSkipTheDead()
        {
            var g = Game(3, 3);
            int a = g.Turn;
            Assert.IsFalse(g.Shoot(99), "nobody there: nothing happens");
            Assert.AreEqual(a, g.Turn);
            g.Leave(a);
            Assert.AreNotEqual(a, g.Turn);
            Assert.AreEqual(2, g.Alive.Count);
            Assert.AreEqual(-1, g.Winner);
            g.Leave(g.Turn);
            Assert.AreEqual(g.Turn, g.Winner);
        }

        [Test]
        public void BotsShootThemselvesWhileItIsSafeAndSomebodyElseWhenItIsNot()
        {
            var rng = new Random(5);
            int self = 0, late = 0;
            for (int i = 0; i < 400; i++)
            {
                if (RouletteGame.BotPicks(rng, 1, new[] { 1, 2, 3 }, 6) == 1) self++;
                if (RouletteGame.BotPicks(rng, 1, new[] { 1, 2, 3 }, 2) == 1) late++;
                Assert.AreNotEqual(1, RouletteGame.BotPicks(rng, 1, new[] { 1, 2, 3 }, 1), "the last chamber is always the bullet");
            }
            Assert.Greater(self, 240);
            Assert.Less(late, 120);
        }

        // ---- who the gun points at. You sit at the origin looking along +Z; your head is one metre up.

        static readonly Vector3 Head = new Vector3(0, 1f, 0);
        static readonly int[] Ids = { 2, 3, 4 };
        static readonly Vector3[] Heads = { new Vector3(-1.8f, 1f, 1f), new Vector3(0, 1f, 4.1f), new Vector3(1.8f, 1f, 1f) };
        static int Aim(Vector3 muzzle, Vector3 dir) => RouletteGame.AimedAt(muzzle, dir, Head, 1, Ids, Heads);

        [Test]
        public void AgainstYourOwnHeadIsYourself()
        {
            Assert.AreEqual(1, Aim(Head + new Vector3(0.14f, 0, 0), new Vector3(-1, 0, 0)), "at the temple");
            Assert.AreEqual(1, Aim(Head + new Vector3(-0.2f, 0.05f, 0.02f), new Vector3(1, -0.1f, 0.1f)), "the other temple");
            Assert.AreEqual(1, Aim(Head + new Vector3(0, -0.2f, 0.05f), new Vector3(0, 1, -0.1f)), "under the chin");
            Assert.AreEqual(1, Aim(Head + new Vector3(0, 0, 0.35f), new Vector3(0, 0.02f, -1)), "looking down the barrel");
            Assert.AreEqual(1, Aim(Head + new Vector3(0.04f, 0.02f, 0.03f), new Vector3(0, 0, 1)), "pressed so hard that it's inside your head");
            Assert.AreEqual(1, Aim(Head + new Vector3(0.1f, -0.35f, 0.4f), new Vector3(-0.1f, 0, -1)), "at your own chest");
        }

        [Test]
        public void PointedAcrossTheTableIsWhoeverSitsThere()
        {
            Vector3 gun = Head + new Vector3(0.18f, -0.15f, 0.55f);
            for (int i = 0; i < 3; i++) Assert.AreEqual(Ids[i], Aim(gun, Heads[i] - gun), "seat " + i);
            Assert.AreEqual(3, Aim(gun, new Vector3(0.1f, -0.12f, 1f)), "a bit off, at the chest");
            Assert.AreEqual(2, Aim(gun, Vector3.Normalize(Heads[0] - gun) + new Vector3(0.05f, 0.08f, 0.1f)));
            Vector3 cheek = Head + new Vector3(0.1f, 0, 0.3f);
            Assert.AreEqual(3, Aim(cheek, new Vector3(-0.02f, 0, 1f)), "aiming along the barrel next to your eye isn't shooting yourself");
        }

        [Test]
        public void WithTenRoundTheTableEveryoneCanBePickedOut()
        {
            Func<int, float, Vector3> seat = (i, r) => new Vector3((float)Math.Sin(i * Math.PI / 5) * r, 0.95f, (float)Math.Cos(i * Math.PI / 5) * r);
            var ids = Enumerable.Range(0, 10).ToArray();
            var heads = ids.Select(i => seat(i, 1.98f)).ToArray();
            for (int me = 0; me < 10; me++)
                for (int at = 0; at < 10; at++)
                {
                    if (at == me) continue;
                    Vector3 gun = seat(me, 1.6f) - Vector3.UnitY * 0.12f;
                    Assert.AreEqual(at, RouletteGame.AimedAt(gun, heads[at] - gun, heads[me], me, ids, heads), me + " at " + at);
                    Assert.AreEqual(at, RouletteGame.AimedAt(gun, heads[at] - Vector3.UnitY * 0.3f - gun, heads[me], me, ids, heads), me + " at the chest of " + at);
                }
        }

        [Test]
        public void PointedAtNobodyIsNobody()
        {
            Vector3 gun = Head + new Vector3(0.18f, -0.15f, 0.5f);
            Assert.AreEqual(-1, Aim(gun, new Vector3(0, 1, 0.1f)), "the ceiling");
            Assert.AreEqual(-1, Aim(gun, new Vector3(0.1f, -1, 0.2f)), "the table");
            Assert.AreEqual(-1, Aim(gun, new Vector3(0.3f, 0, -1f)), "behind you");
            Assert.AreEqual(-1, Aim(gun, Vector3.Zero));
        }
    }
}
