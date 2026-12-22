using System.Linq;
using NUnit.Framework;
using Boscis.Core;

namespace Boscis.Tests
{
    public class LevelTests
    {
        [Test]
        public void EachLevelNeedsMoreXp()
        {
            Assert.AreEqual(1, Levels.Of(0));
            Assert.AreEqual(1, Levels.Of(99));
            Assert.AreEqual(2, Levels.Of(100));
            Assert.AreEqual(2, Levels.Of(299));
            Assert.AreEqual(3, Levels.Of(300));
            Assert.AreEqual(Levels.Max, Levels.Of(99999999));
        }

        [Test]
        public void QuestsGiveXpAndCoins()
        {
            var p = new Profile(new SaveData { Bananas = 0 });
            var q = p.TodaysQuests(3)[0];
            p.QuestEvent(3, q.Kind, q.Goal);
            Assert.AreEqual(q.Reward, p.ClaimQuest(3, 0));
            Assert.AreEqual(Levels.QuestXp, p.Data.Xp);
            Assert.AreEqual(2, p.Level);
            Assert.AreEqual(0, p.ClaimQuest(3, 0));
            Assert.AreEqual(Levels.QuestXp, p.Data.Xp);
        }

        [Test]
        public void LevelsCanBeBoughtAndHalfALevelCostsHalf()
        {
            var p = new Profile(new SaveData { Bananas = 500 });
            int full = p.NextLevelPrice;
            Assert.AreEqual(Levels.Price(1), full);
            p.AddXp(50);
            Assert.AreEqual((full + 1) / 2, p.NextLevelPrice);
            Assert.AreEqual(BuyResult.Bought, p.BuyLevel());
            Assert.AreEqual(2, p.Level);
            p.Data.Bananas = 1;
            Assert.AreEqual(BuyResult.NotEnoughBananas, p.BuyLevel());
            Assert.AreEqual(2, p.Level);
        }
    }

    public class UnlockTests
    {
        [Test]
        public void MostAbilitiesAndMonstersStartLocked()
        {
            var p = new Profile(new SaveData());
            Assert.AreEqual(1, Abilities.All.Count(a => p.Has(a)));
            Assert.AreEqual(1, Monsters.Pickable.Count(m => p.Has(m)));
            Assert.IsFalse(p.Has(MonsterKind.Hollow));
        }

        [Test]
        public void EverythingYouCanPickIsInTheShop()
        {
            foreach (var a in Abilities.All) Assert.IsNotNull(ShopCatalog.For(a));
            foreach (var m in Monsters.Pickable) Assert.IsNotNull(ShopCatalog.For(m));
            Assert.AreEqual(ShopCatalog.All.Count, ShopCatalog.All.Select(i => i.Id).Distinct().Count());
            foreach (var i in ShopCatalog.All) Assert.LessOrEqual(i.Id.Length, 16); // names travel in 16 letters
        }

        [Test]
        public void LockedThingsNeedCoinsAndALevel()
        {
            var p = new Profile(new SaveData { Bananas = 1000 });
            Assert.AreEqual(BuyResult.LevelTooLow, p.Buy("AbilityParry"));
            Assert.AreEqual(1000, p.Data.Bananas);
            Assert.IsFalse(p.ToggleEquip("AbilityParry"));
            p.AddXp(100);
            Assert.AreEqual(BuyResult.Bought, p.Buy("AbilityParry"));
            Assert.IsTrue(p.ToggleEquip("AbilityParry"));
            Assert.AreEqual((int)Ability.Parry, p.Data.Ability);
            Assert.IsTrue(p.Using(ShopCatalog.For(Ability.Parry)));
        }

        [Test]
        public void OldSavesKeepWhatTheyHad()
        {
            var p = new Profile(new SaveData { MiningXp = 350, Ability = (int)Ability.SuperSpeed, Monster = (int)MonsterKind.Wilt, Owned = { "HatParty" } });
            Assert.AreEqual(3, p.Level);
            Assert.IsTrue(p.Has(Ability.SuperSpeed));
            Assert.IsFalse(p.Has(Ability.SuperStrength));
            Assert.AreEqual((int)Ability.SuperSpeed, p.Data.Ability);
            Assert.AreEqual((int)MonsterKind.Brute, p.Data.Monster);
            Assert.IsTrue(p.Owns("HatParty"));
            var again = new Profile(p.Data);
            Assert.AreEqual(350, again.Data.Xp);
        }

        [Test]
        public void UnlockAllReallyUnlocksEverything()
        {
            var p = new Profile(new SaveData { Bananas = 0 });
            p.UnlockAll();
            foreach (var i in ShopCatalog.All) Assert.IsTrue(p.Owns(i.Id), i.Id);
            Assert.AreEqual(3, p.Data.StoryUnlocked);
            Assert.AreEqual(Levels.Max, p.Level);
            Assert.AreEqual(BuyResult.AlreadyOwned, p.BuyLevel());
        }

        [Test]
        public void BetterPickaxesHitHarder()
        {
            var p = new Profile(new SaveData { Bananas = 5000 });
            Assert.AreEqual(1, p.PickPower);
            p.Buy("PickIron");
            p.ToggleEquip("PickIron");
            Assert.AreEqual(2, p.PickPower);
            p.ToggleEquip("PickIron"); // there's no walking around without one
            Assert.AreEqual(2, p.PickPower);
        }
    }

    public class OreBagTests
    {
        [Test]
        public void HoldsOnlySoMuch()
        {
            var b = new OreBag(2);
            Assert.IsTrue(b.Add("Gold"));
            Assert.IsFalse(b.Add("Banana"));
            Assert.IsTrue(b.Add("Copper"));
            Assert.IsFalse(b.Add("Copper"));
            Assert.AreEqual(Mining.Value("Gold") + Mining.Value("Copper"), b.Worth);
            CollectionAssert.AreEqual(new[] { "Gold" }, b.Take(1));
            Assert.AreEqual(1, b.Count);
            b.Take(99);
            Assert.AreEqual(0, b.Count);
        }
    }

    public class InventoryTests
    {
        static Pocket Gun(WeaponId w) => new Pocket(PocketKind.Gun, (int)w);

        [Test]
        public void SlotsPerMode()
        {
            Assert.AreEqual(4, Inventory.SlotsFor(GameMode.Sandbox));
            Assert.AreEqual(2, Inventory.SlotsFor(GameMode.PvP));
            Assert.AreEqual(1, Inventory.SlotsFor(GameMode.PvE));
            Assert.AreEqual(1, Inventory.SlotsFor(GameMode.Story));
            Assert.AreEqual(0, Inventory.SlotsFor(GameMode.RussianRoulette));
        }

        [Test]
        public void GunsKeepTheirSlotAndLooseThingsLeaveIt()
        {
            var i = new Inventory();
            i.Reset(2);
            Assert.AreEqual(0, i.Put(Gun(WeaponId.Pistol)));
            Assert.AreEqual(0, i.Put(Gun(WeaponId.Pistol))); // no second one of the same
            Assert.AreEqual(1, i.Put(new Pocket(PocketKind.Prop, 3)));
            Assert.AreEqual(-1, i.Put(Gun(WeaponId.Sniper)));
            Assert.IsTrue(i.Draw(0));
            Assert.IsFalse(i.Draw(1));
            Assert.AreEqual(Gun(WeaponId.Pistol), i.Held);
            Assert.AreEqual(0, i.Put(Gun(WeaponId.Sniper), true)); // swaps with the one in your hand
            Assert.AreEqual(-1, i.Out);
            Assert.AreEqual(new Pocket(PocketKind.Prop, 3), i.TakeOut(1));
            Assert.AreEqual(1, i.FirstFree);
        }

        [Test]
        public void NextGoesRoundThroughEmptyHands()
        {
            var i = new Inventory();
            i.Reset(4);
            i.Put(Gun(WeaponId.Pistol));
            i.Put(new Pocket(PocketKind.Prop, 1));
            i.Put(new Pocket(PocketKind.SpawnGun));
            Assert.AreEqual(0, i.NextTool());
            i.Draw(0);
            Assert.AreEqual(2, i.NextTool());
            i.Draw(2);
            Assert.AreEqual(-1, i.NextTool());
            var guns = new Inventory();
            guns.Reset(3);
            guns.Put(new Pocket(PocketKind.SpawnGun));
            guns.Draw(guns.Put(new Pocket(PocketKind.Gun, 2)));
            guns.ClearGuns();
            Assert.AreEqual(-1, guns.Out);
            Assert.AreEqual(PocketKind.SpawnGun, guns[0].Kind);
            Assert.IsTrue(guns[1].Empty);
            i.ClearTools();
            Assert.AreEqual(PocketKind.Prop, i[1].Kind);
            Assert.IsTrue(i[0].Empty);
        }
    }
}
