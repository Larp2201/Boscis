using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class ProfileTests
    {
        static Profile Fresh(int bananas = 100) => new Profile(new SaveData { Bananas = bananas });

        [Test]
        public void EveryWeaponInTheShopsUpstairsHasItsOwnPlace()
        {
            foreach (var w in ShopCatalog.Odd.Concat(ShopCatalog.Heavy)) { var i = ShopCatalog.For(w); Assert.IsNotNull(i, w.ToString()); Assert.Greater(i.Price, 0, w.ToString()); Assert.LessOrEqual(i.Id.Length, 16, i.Id); }
            Assert.AreEqual(ShopCatalog.All.Count, ShopCatalog.All.Select(i => i.Id).Distinct().Count());
            Assert.IsEmpty(ShopCatalog.Odd.Intersect(ShopCatalog.Heavy));
        }

        [Test]
        public void ABundleGivesYouEverythingInIt()
        {
            foreach (var b in ShopCatalog.Of(Slot.Bundle))
            {
                var p = Fresh(9999);
                p.Data.Xp = Levels.XpFor(10);
                Assert.GreaterOrEqual(b.Inside.Length, 4, b.Id);
                foreach (var id in b.Inside) Assert.IsNotNull(ShopCatalog.Get(id), b.Id + ": " + id);
                Assert.Less(b.Price, b.Inside.Sum(id => ShopCatalog.Get(id).Price) + 1200, b.Id);
                Assert.IsFalse(p.Owns(b.Id));
                Assert.AreEqual(BuyResult.Bought, p.Buy(b.Id));
                Assert.IsTrue(b.Inside.All(p.Owns));
                Assert.AreEqual(9999 - b.Price, p.Data.Bananas);
                Assert.IsTrue(p.ToggleEquip(b.Id));
                Assert.IsTrue(p.Using(b));
                Assert.AreNotEqual("", p.Data.Hat);
                Assert.IsTrue(p.ToggleEquip(b.Id));
                foreach (var id in b.Inside) Assert.IsFalse(p.Using(ShopCatalog.Get(id)), b.Id + " leaves " + id);
            }
        }

        [Test]
        public void EverythingYouCanWearHasAShortName()
        {
            foreach (var i in ShopCatalog.All) Assert.LessOrEqual(i.Id.Length, 16, i.Id);
            Assert.GreaterOrEqual(ShopCatalog.All.Count(i => i.Slot == Slot.Hat || i.Slot == Slot.Face || i.Slot == Slot.Jacket), 85);
        }

        [Test]
        public void TheWeaponThatIsntAWeaponDoesNothing()
        {
            var w = Weapons.Get(WeaponId.Vape);
            Assert.AreEqual(0, w.Damage);
            Assert.AreEqual("\"Weapon\" (not weapon)", ShopCatalog.For(WeaponId.Vape).Name);
            Assert.IsFalse(w.Bullet || w.Sharp || w.Melee);
        }

        [Test]
        public void BuyingTakesBananasAndOwnsTheItem()
        {
            var p = Fresh(100);
            Assert.AreEqual(BuyResult.Bought, p.Buy("HatParty"));
            Assert.AreEqual(75, p.Data.Bananas);
            Assert.IsTrue(p.Owns("HatParty"));
            Assert.AreEqual(BuyResult.AlreadyOwned, p.Buy("HatParty"));
            Assert.AreEqual(75, p.Data.Bananas);
        }

        [Test]
        public void CantBuyWithoutEnoughBananas()
        {
            var p = Fresh(10);
            Assert.AreEqual(BuyResult.NotEnoughBananas, p.Buy("HatCowboy"));
            Assert.AreEqual(10, p.Data.Bananas);
            Assert.IsFalse(p.Owns("HatCowboy"));
        }

        [Test]
        public void CrownIsVipOnly()
        {
            var p = Fresh(5000);
            Assert.AreEqual(BuyResult.VipOnly, p.Buy("HatCrown"));
            p.SetVip(true);
            Assert.AreEqual(BuyResult.Bought, p.Buy("HatCrown"));
        }

        [Test]
        public void EquipTogglesAndOnlyOwnedItems()
        {
            var p = Fresh(1000);
            Assert.IsFalse(p.ToggleEquip("HatBeanie"));
            p.Buy("HatBeanie");
            p.Buy("Glasses");
            Assert.IsTrue(p.ToggleEquip("HatBeanie"));
            Assert.IsTrue(p.ToggleEquip("Glasses"));
            Assert.AreEqual("HatBeanie", p.Data.Hat);
            Assert.AreEqual("Glasses", p.Data.Face);
            p.ToggleEquip("HatBeanie");
            Assert.AreEqual("", p.Data.Hat);
        }

        [Test]
        public void ColourCodeDigitsAreClampedAndMapTo0To1()
        {
            var p = Fresh();
            p.SetColorDigit(0, 12);
            p.SetColorDigit(1, -3);
            p.SetColorDigit(2, 9);
            Assert.AreEqual(9, p.Data.R);
            Assert.AreEqual(0, p.Data.G);
            float r, g, b;
            Profile.ColorFromCode(9, 0, 9, out r, out g, out b);
            Assert.AreEqual(1f, r, 1e-5f);
            Assert.AreEqual(0f, g, 1e-5f);
        }

        [Test]
        public void NamesAreCleanedAndCapped()
        {
            Assert.AreEqual("LARP", Names.Clean("  larp!! ", "X"));
            Assert.AreEqual("X", Names.Clean("$$$", "X"));
            Assert.AreEqual(Names.MaxLength, Names.Clean("ABCDEFGHIJKLMNOP", "X").Length);
        }

        [Test]
        public void StoryUnlocksNextLevelButNotPast3()
        {
            var p = Fresh();
            Assert.AreEqual(1, p.Data.StoryUnlocked);
            p.CompleteStory(1);
            Assert.AreEqual(2, p.Data.StoryUnlocked);
            p.CompleteStory(3);
            Assert.AreEqual(3, p.Data.StoryUnlocked);
            Assert.AreEqual(3, p.Data.StoryCompleted);
        }
    }

    public class RoomCodeTests
    {
        [Test]
        public void CodesAreUppercaseLettersAndDigits()
        {
            Assert.AreEqual("BANANA7", RoomCodes.Normalize("banana 7!"));
            Assert.IsNull(RoomCodes.Normalize(" !! "));
            Assert.AreEqual(RoomCodes.MaxLength, RoomCodes.Normalize("ABCDEFGHIJKLMNOP").Length);
        }
    }

    public class KeypadTests
    {
        [Test]
        public void RightCodeOpens()
        {
            var k = new Keypad("888213");
            bool opened = false;
            foreach (char c in "888213") opened = k.Press(c);
            Assert.IsTrue(opened);
            Assert.IsTrue(k.Unlocked);
            Assert.AreEqual("OPEN", k.Display);
        }

        [Test]
        public void WrongCodeResetsAndYouCanTryAgain()
        {
            var k = new Keypad("888213");
            foreach (char c in "123456") k.Press(c);
            Assert.IsFalse(k.Unlocked);
            Assert.AreEqual("", k.Display);
            foreach (char c in "888213") k.Press(c);
            Assert.IsTrue(k.Unlocked);
        }

        [Test]
        public void ShowsStarsWhileTyping()
        {
            var k = new Keypad("888213");
            k.Press('8'); k.Press('8');
            Assert.AreEqual("**", k.Display);
            k.Clear();
            Assert.AreEqual("", k.Display);
        }
    }

    public class MiningTests
    {
        [Test]
        public void RarerOreIsWorthMore()
        {
            Assert.Less(Mining.Value("Copper"), Mining.Value("Iron"));
            Assert.Less(Mining.Value("Iron"), Mining.Value("Gold"));
            Assert.Less(Mining.Value("Gold"), Mining.Value("Crystal"));
        }

        [Test]
        public void BetterPickaxeBreaksRocksFasterButNeverZeroHits()
        {
            Assert.Greater(Mining.HitsToBreak("Crystal", 1), Mining.HitsToBreak("Crystal", 9));
            Assert.AreEqual(1, Mining.HitsToBreak("Copper", 50));
        }

        [Test]
        public void RollAlwaysGivesAKnownOre()
        {
            var rng = new Random(3);
            for (int i = 0; i < 200; i++)
                CollectionAssert.Contains(Mining.Ores, Mining.Roll(rng, (float)rng.NextDouble()));
        }
    }

    public class ObjectivesTests
    {
        [Test]
        public void FinishingEveryObjectiveFiresAllDoneOnce()
        {
            var o = new Objectives(new[] { "a", "b" });
            int done = 0;
            o.AllDone += () => done++;
            Assert.AreEqual("a", o.Current);
            Assert.IsTrue(o.Complete("b"));
            Assert.IsFalse(o.Complete("b"));
            Assert.IsFalse(o.Complete("zzz"));
            Assert.AreEqual("a", o.Current);
            o.Complete("a");
            Assert.IsTrue(o.Finished);
            Assert.AreEqual(1, done);
            Assert.IsNull(o.Current);
        }
    }

    public class NetProtocolTests
    {
        [Test]
        public void StateSurvivesARoundTrip()
        {
            var s = new PlayerState
            {
                Id = 3, Head = new Vector3(1, 2, 3), HeadRot = new Quaternion(0, 0.7f, 0, 0.7f),
                Left = new Vector3(-1, 1, 0), Right = new Vector3(1, 1, 0), R = 9, G = 2, B = 0,
                Vip = true, Name = "LARP", Hat = "HatCrown", Face = "", World = 7, Weapon = 4, Flags = (byte)PlayerFlags.LeftFist, Fingers = (byte)(Fingers.LeftGrip | Fingers.RightButton),
                LeftRot = new Quaternion(0.7071f, 0, 0, 0.7071f),
            };
            PlayerState back;
            Assert.IsTrue(NetProtocol.TryDecode(NetProtocol.Encode(s), out back));
            Assert.AreEqual(3, back.Id);
            Assert.AreEqual(2f, back.Head.Y);
            Assert.AreEqual(0.7071f, back.HeadRot.Y, 1e-3f); // rotations arrive normalised
            Assert.AreEqual(0.7071f, back.LeftRot.X, 1e-3f);
            Assert.AreEqual(1f, back.RightRot.W, 1e-3f);
            Assert.AreEqual("LARP", back.Name);
            Assert.AreEqual("HatCrown", back.Hat);
            Assert.AreEqual(7, back.World);
            Assert.AreEqual(4, back.Weapon);
            Assert.AreEqual((byte)(Fingers.LeftGrip | Fingers.RightButton), back.Fingers);
            Assert.IsTrue(back.Vip);
        }

        [Test]
        public void LongNamesAreCutAndGarbageIsRejected()
        {
            var s = new PlayerState { Name = "ABCDEFGHIJKLMNOPQRST", Hat = "", Face = "" };
            PlayerState back;
            NetProtocol.TryDecode(NetProtocol.Encode(s), out back);
            Assert.AreEqual(12, back.Name.Length);
            Assert.IsFalse(NetProtocol.TryDecode(new byte[] { 1, 2 }, out back));
            Assert.IsFalse(NetProtocol.TryDecode(new byte[] { 9, 9, 9 }, out back));
        }
    }

    public class CatalogV2Tests
    {
        [Test]
        public void StoryHasThreeLevelsInOrder()
        {
            CollectionAssert.AreEqual(new[] { "school", "parkinglot", "backrooms" }, MapCatalog.StoryLevels);
        }

        [Test]
        public void SandboxFitsEveryMapButTheHub()
        {
            foreach (var m in MapCatalog.All) Assert.AreEqual(m.Id != "hub", m.Fits(GameMode.Sandbox), m.Id);
            for (int i = 0; i < 20; i++)
                Assert.IsFalse(MapCatalog.CandidatesFor(GameMode.BotIsMonster, new Random(i)).Any(m => m.Id == "hub"));
        }

        [Test]
        public void SandboxAndStoryArePlayable()
        {
            Assert.IsTrue(ModeCatalog.Get(GameMode.Sandbox).Playable);
            Assert.IsTrue(ModeCatalog.Get(GameMode.Story).Playable);
        }

        [Test]
        public void TheRoadmanBundleComesAllAtOnce()
        {
            var p = new Profile(new SaveData());
            Assert.IsFalse(p.Owns("Balaclava"));
            Assert.AreEqual(BuyResult.Unknown, p.Buy("Balaclava"));
            Assert.IsFalse(p.Has(Ability.Getaway));
            Assert.IsTrue(p.Claim(ShopCatalog.Roadman));
            Assert.IsFalse(p.Claim(ShopCatalog.Roadman));
            foreach (var i in ShopCatalog.InBundle(ShopCatalog.Roadman)) Assert.IsTrue(p.Owns(i.Id), i.Id);
            Assert.AreEqual(50, p.Data.Bananas);
            Assert.IsTrue(p.ToggleEquip("PufferBlack"));
            Assert.AreEqual("PufferBlack", p.Data.Jacket);
            p.ToggleEquip("PufferBlack");
            Assert.AreEqual("", p.Data.Jacket);
        }

        [Test]
        public void YouCarryThreeGunsAndTheOldestMakesRoom()
        {
            var d = new SaveData { Bananas = 99999, Xp = Levels.XpFor(20) };
            var p = new Profile(d);
            foreach (var g in new[] { "GunBat", "GunPistol", "GunRevolver", "GunSmg" }) { Assert.AreEqual(BuyResult.Bought, p.Buy(g)); p.ToggleEquip(g); }
            Assert.AreEqual(new[] { (int)WeaponId.Pistol, (int)WeaponId.Revolver, (int)WeaponId.Smg }, d.Guns.ToArray());
            p.ToggleEquip("GunPistol");
            Assert.AreEqual(2, d.Guns.Count);
            // Something that isn't yours never stays in your pocket.
            d.Guns.Add((int)WeaponId.Minigun);
            Assert.AreEqual(2, new Profile(d).Data.Guns.Count);
        }

        [Test]
        public void EveryClothingIdFitsInTheMessage()
        {
            foreach (var i in ShopCatalog.All) Assert.LessOrEqual(i.Id.Length, 16, i.Id);
        }
    }
}
