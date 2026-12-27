using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Boscis.Core
{
    public enum Slot { Hat, Face, Pickaxe, Bag, Ability, Monster, Jacket, Gun, Finisher, Bundle }

    public sealed class ShopItem
    {
        public string Id { get; }
        public string Name { get; }
        public int Price { get; }
        public Slot Slot { get; }
        public bool VipOnly { get; }
        /// <summary>The player level you need before you can buy it.</summary>
        public int Level { get; }
        public string Tip { get; }
        /// <summary>Which ability or monster this unlocks.</summary>
        public int Index { get; }
        public ShopItem(string id, string name, int price, Slot slot, int level = 1, bool vipOnly = false, string tip = "", int index = 0)
        {
            Id = id; Name = name; Price = price; Slot = slot; VipOnly = vipOnly; Level = level; Tip = tip; Index = index;
        }
        /// <summary>Not for sale: you have to find it (the vat in the admin room).</summary>
        public bool Secret { get; private set; }
        public ShopItem Hidden() { Secret = true; return this; }
        /// <summary>Comes with a bundle: you get them all together, not one by one.</summary>
        public string Bundle { get; private set; }
        public ShopItem In(string bundle) { Bundle = bundle; return this; }
        /// <summary>A bundle: everything that's in it. You get the lot, also what you could buy on its own.</summary>
        public string[] Inside { get; private set; }
        public ShopItem Holds(params string[] ids) { Inside = ids; return this; }
        /// <summary>Which model it is, when that isn't its own name, and in which colour (rrggbb).</summary>
        public string Model { get; private set; }
        public string Paint { get; private set; }
        public ShopItem Made(string model, string paint) { Model = model; Paint = paint; return this; }
        /// <summary>From the barber: sits where a hat sits, so you wear one or the other.</summary>
        public bool Hair => Slot == Slot.Hat && Id.StartsWith("Hair");
        /// <summary>Everybody starts with the free things.</summary>
        public bool Free => Price == 0 && !Secret && Bundle == null;
    }

    /// <summary>Everything the shop sells. Price 0 = you start with it.</summary>
    public static class ShopCatalog
    {
        public const string Roadman = "ROADMAN", Samurai = "SAMURAI", Outlaw = "OUTLAW", Astronaut = "ASTRONAUT", PirateKing = "PIRATE KING", Mafia = "MAFIA";
        public static readonly IReadOnlyList<ShopItem> All = new[]
        {
            new ShopItem("HatParty", "Party Hat", 25, Slot.Hat),
            new ShopItem("HatSanta", "Christmas Hat", 25, Slot.Hat),
            new ShopItem("HatBeanie", "Beanie", 40, Slot.Hat),
            new ShopItem("HatCowboy", "Cowboy Hat", 75, Slot.Hat),
            new ShopItem("HatMiner", "Mining Helmet", 90, Slot.Hat),
            new ShopItem("HatPropeller", "Propeller Cap", 120, Slot.Hat),
            new ShopItem("HatTop", "Top Hat", 140, Slot.Hat),
            new ShopItem("HatWizard", "Wizard Hat", 180, Slot.Hat),
            new ShopItem("HatViking", "Viking Helmet", 220, Slot.Hat),
            new ShopItem("HatCrown", "Gold Crown", 500, Slot.Hat, vipOnly: true),
            new ShopItem("GoggleBlack", "Goggle Beanie", 0, Slot.Hat).Made("GoggleBeanie", "16171A").In(Roadman),
            new ShopItem("GoggleWhite", "Goggle Beanie", 0, Slot.Hat).Made("GoggleBeanie", "E9E8E4").In(Roadman),
            new ShopItem("GoggleGrey", "Goggle Beanie", 0, Slot.Hat).Made("GoggleBeanie", "74777C").In(Roadman),
            new ShopItem("MaskBandit", "Bandit Mask", 50, Slot.Face),
            new ShopItem("Glasses", "Sunglasses", 60, Slot.Face),
            new ShopItem("MaskHockey", "Hockey Mask", 120, Slot.Face),
            new ShopItem("MaskTiki", "Tiki Mask", 160, Slot.Face),
            new ShopItem("MaskSkull", "Skull Mask", 200, Slot.Face),
            new ShopItem("MaskRobot", "Robot Mask", 260, Slot.Face),
            new ShopItem("Balaclava", "Balaclava", 0, Slot.Face).In(Roadman),
            new ShopItem("PufferBlack", "MONKEREX Puffer", 0, Slot.Jacket).Made("Puffer", "").In(Roadman),
            new ShopItem("PufferRed", "Red Puffer", 180, Slot.Jacket).Made("Puffer", "8E1B1B"),
            new ShopItem("PufferBlue", "Blue Puffer", 180, Slot.Jacket).Made("Puffer", "1B3F86"),
            new ShopItem("PufferGreen", "Green Puffer", 180, Slot.Jacket).Made("Puffer", "33492C"),
            new ShopItem("PufferPink", "Pink Puffer", 240, Slot.Jacket).Made("Puffer", "D86A9C"),
            new ShopItem("PufferGold", "Gold Puffer", 600, Slot.Jacket, 4).Made("Puffer", "C9952B"),
            new ShopItem("ShirtRed", "Red Football Shirt", 90, Slot.Jacket).Made("Jersey", "C02A24"),
            new ShopItem("ShirtYellow", "Yellow Football Shirt", 90, Slot.Jacket).Made("Jersey", "E6B422"),
            new ShopItem("CapRed", "Red Cap", 60, Slot.Hat).Made("HatCap", "B3241F"),
            new ShopItem("CapBlue", "Blue Cap", 60, Slot.Hat).Made("HatCap", "2456A8"),
            new ShopItem("CapBlack", "Black Cap", 70, Slot.Hat).Made("HatCap", "1B1C1F"),
            new ShopItem("CapPink", "Pink Cap", 80, Slot.Hat).Made("HatCap", "E07BA8"),
            new ShopItem("BucketGreen", "Bucket Hat", 85, Slot.Hat).Made("HatBucket", "4C6B3C"),
            new ShopItem("BucketYellow", "Fishing Hat", 85, Slot.Hat).Made("HatBucket", "D9B23A"),
            new ShopItem("HairBowl", "Bowl Cut", 30, Slot.Hat, tip: "Mum did it").Made("HairBowl", "5A3A1E"),
            new ShopItem("HairCurtains", "Curtains", 45, Slot.Hat, tip: "It's 1996").Made("HairCurtains", "8A5A2C"),
            new ShopItem("HairSpikes", "Spikes", 55, Slot.Hat, tip: "A whole tub of gel").Made("HairSpikes", "E8D27A"),
            new ShopItem("HairScouse", "Scouse Trim", 0, Slot.Hat, tip: "Sound, that").Made("HairScouse", "4A3222").In(Roadman),
            new ShopItem("HairQuiff", "Quiff", 70, Slot.Hat, tip: "Don't touch it").Made("HairQuiff", "2A1A12"),
            new ShopItem("HairBun", "Man Bun", 75, Slot.Hat, tip: "He'll tell you about coffee").Made("HairBun", "7A4A26"),
            new ShopItem("HairMullet", "Mullet", 90, Slot.Hat, tip: "Business in front").Made("HairMullet", "A87A3A"),
            new ShopItem("HairFringe", "Emo Fringe", 95, Slot.Hat, tip: "It's not a phase").Made("HairFringe", "17151C"),
            new ShopItem("HairDreads", "Dreads", 120, Slot.Hat).Made("HairDreads", "2E2018"),
            new ShopItem("HairAfro", "Afro", 130, Slot.Hat, tip: "Bigger is better").Made("HairAfro", "1E1510"),
            new ShopItem("HairMohawk", "Mohawk", 150, Slot.Hat, tip: "Pink. Obviously").Made("HairMohawk", "D23A8C"),
            new ShopItem("HairMohawkGreen", "Green Mohawk", 150, Slot.Hat).Made("HairMohawk", "3AC84A"),
            new ShopItem("HairAfroBlue", "Blue Afro", 190, Slot.Hat, tip: "Clown school").Made("HairAfro", "2A5AE0"),
            new ShopItem("HairSpikesFire", "Fire Spikes", 220, Slot.Hat).Made("HairSpikes", "FF5A1E"),
            new ShopItem("HairMulletGold", "Golden Mullet", 400, Slot.Hat, tip: "The greatest haircut there is").Made("HairMullet", "F0C030"),
            new ShopItem("HatFez", "Fez", 95, Slot.Hat),
            new ShopItem("HatHorns", "Horns", 110, Slot.Hat),
            new ShopItem("HatBunnyEars", "Bunny Ears", 110, Slot.Hat),
            new ShopItem("HatCone", "Traffic Cone", 45, Slot.Hat),
            new ShopItem("HatBanana", "Banana Peel", 55, Slot.Hat),
            new ShopItem("HatToast", "Toast", 65, Slot.Hat),
            new ShopItem("HatChef", "Chef Hat", 90, Slot.Hat),
            new ShopItem("HatLamp", "Lampshade", 100, Slot.Hat),
            new ShopItem("HatPlant", "Pot Plant", 115, Slot.Hat),
            new ShopItem("HatAntenna", "Antennas", 120, Slot.Hat),
            new ShopItem("HatGrad", "Graduation Cap", 150, Slot.Hat),
            new ShopItem("HatCheese", "A Lot Of Cheese", 160, Slot.Hat),
            new ShopItem("HatCactus", "Cactus", 170, Slot.Hat),
            new ShopItem("HatMushroom", "Mushroom Cap", 190, Slot.Hat),
            new ShopItem("FedoraGrey", "Grey Fedora", 210, Slot.Hat, 2).Made("HatFedora", "6C6F74"),
            new ShopItem("HatSombrero", "Sombrero", 230, Slot.Hat, 2),
            new ShopItem("HatCaptain", "Captain Cap", 250, Slot.Hat, 2),
            new ShopItem("HatJester", "Jester Hat", 280, Slot.Hat, 2),
            new ShopItem("HatFin", "Shark Fin", 320, Slot.Hat, 3),
            new ShopItem("HatDuck", "Rubber Duck", 400, Slot.Hat, 3),
            new ShopItem("HatHalo", "Halo", 900, Slot.Hat, 3),
            new ShopItem("FaceMoustache", "Moustache", 55, Slot.Face),
            new ShopItem("FaceClown", "Clown Nose", 45, Slot.Face),
            new ShopItem("FacePatch", "Eyepatch", 70, Slot.Face),
            new ShopItem("FaceCucumber", "Spa Day", 75, Slot.Face),
            new ShopItem("FaceLolly", "Lolly", 80, Slot.Face),
            new ShopItem("Face3D", "3D Glasses", 90, Slot.Face),
            new ShopItem("HeartsPink", "Heart Glasses", 110, Slot.Face).Made("FaceHearts", "E0669C"),
            new ShopItem("HeartsRed", "Red Hearts", 110, Slot.Face).Made("FaceHearts", "B8201C"),
            new ShopItem("StarsGold", "Star Glasses", 130, Slot.Face).Made("FaceStars", "D7A52A"),
            new ShopItem("StarsBlue", "Blue Stars", 130, Slot.Face).Made("FaceStars", "2D62C4"),
            new ShopItem("FaceMonocle", "Monocle", 170, Slot.Face),
            new ShopItem("FaceBeard", "Old Beard", 180, Slot.Face),
            new ShopItem("FaceSnorkel", "Snorkel", 190, Slot.Face),
            new ShopItem("FaceGoggles", "Brass Goggles", 240, Slot.Face, 2),
            new ShopItem("FaceGas", "Gas Mask", 300, Slot.Face, 3),
            new ShopItem("FacePixel", "Pixel Shades", 420, Slot.Face, 3),
            new ShopItem("ShirtGreen", "Green Football Shirt", 90, Slot.Jacket).Made("Jersey", "1F7A3C"),
            new ShopItem("ShirtBlue", "Blue Football Shirt", 90, Slot.Jacket).Made("Jersey", "2250B0"),
            new ShopItem("HawaiiRed", "Holiday Shirt", 120, Slot.Jacket).Made("Hawaii", "C23B2E"),
            new ShopItem("HawaiiTeal", "Beach Shirt", 120, Slot.Jacket).Made("Hawaii", "178C8C"),
            new ShopItem("HiVis", "Hi-Vis Vest", 100, Slot.Jacket).Made("HiVis", ""),
            new ShopItem("Dungarees", "Dungarees", 140, Slot.Jacket).Made("Dungarees", ""),
            new ShopItem("CapeRed", "Red Cape", 220, Slot.Jacket, 2).Made("Cape", "A81818"),
            new ShopItem("CapeBlack", "Black Cape", 220, Slot.Jacket, 2).Made("Cape", "17171B"),
            new ShopItem("CapePurple", "Purple Cape", 260, Slot.Jacket, 2).Made("Cape", "5B2A8C"),
            new ShopItem("SuitGrey", "Grey Suit", 320, Slot.Jacket, 2).Made("Suit", "5B5F66"),
            new ShopItem("SuitWhite", "White Suit", 380, Slot.Jacket, 3).Made("Suit", "D9D7CF"),
            new ShopItem("SuitPink", "Pink Suit", 420, Slot.Jacket, 3).Made("Suit", "D9739F"),
            // what only comes with a bundle
            new ShopItem("Kabuto", "Kabuto", 0, Slot.Hat).Made("Kabuto", "8E1414").In(Samurai),
            new ShopItem("SamuraiArmour", "Samurai Armour", 0, Slot.Jacket).Made("SamuraiArmour", "8E1414").In(Samurai),
            new ShopItem("OutlawHat", "Outlaw Sombrero", 0, Slot.Hat).Made("HatSombrero", "").In(Outlaw),
            new ShopItem("OutlawPoncho", "Outlaw Poncho", 0, Slot.Jacket).Made("Poncho", "7A4A22").In(Outlaw),
            new ShopItem("SpaceHelmet", "Space Helmet", 0, Slot.Hat).Made("SpaceHelmet", "").In(Astronaut),
            new ShopItem("SpaceSuit", "Space Suit", 0, Slot.Jacket).Made("SpaceSuit", "").In(Astronaut),
            new ShopItem("HatPirate", "Pirate King Hat", 0, Slot.Hat).Made("HatPirate", "").In(PirateKing),
            new ShopItem("PirateCoat", "Pirate King Coat", 0, Slot.Jacket).Made("PirateCoat", "7E1420").In(PirateKing),
            new ShopItem("MafiaHat", "Boss Fedora", 0, Slot.Hat).Made("HatFedora", "15161A").In(Mafia),
            new ShopItem("MafiaSuit", "Boss Suit", 0, Slot.Jacket).Made("Suit", "1B1C22").In(Mafia),
            new ShopItem("BundleSamurai", "SAMURAI", 1400, Slot.Bundle, 3, tip: "Armour, helmet, katana, and Banana Split").Holds("Kabuto", "SamuraiArmour", "GunKatana", "Finish2"),
            new ShopItem("BundleOutlaw", "OUTLAW", 1300, Slot.Bundle, 3, tip: "Poncho, sombrero, revolver, and Train").Holds("OutlawHat", "OutlawPoncho", "GunRevolver", "Finish11"),
            new ShopItem("BundleAstro", "ASTRONAUT", 2300, Slot.Bundle, 5, tip: "Suit, helmet, railgun, and Meteor").Holds("SpaceHelmet", "SpaceSuit", "GunRailgun", "Finish3"),
            new ShopItem("BundlePirate", "PIRATE KING", 1500, Slot.Bundle, 3, tip: "Coat, hat, eyepatch, harpoon, and Shark").Holds("HatPirate", "PirateCoat", "FacePatch", "GunHarpoon", "Finish8"),
            new ShopItem("BundleMafia", "MAFIA", 1200, Slot.Bundle, 2, tip: "Suit, fedora, SMG, and Piano Drop").Holds("MafiaHat", "MafiaSuit", "GunSmg", "Finish4"),
            Gun(WeaponId.Knife, 0, 1, "Quick and quiet").In(Roadman),
            Gun(WeaponId.Bat, 80, 1, "Bonk"), Gun(WeaponId.Pistol, 120, 1, "Small, but it works"),
            Gun(WeaponId.Revolver, 260, 2, "Six big ones"), Gun(WeaponId.Smg, 340, 2, "Lots of small ones"),
            Gun(WeaponId.Shotgun, 380, 2, "Don't stand in front of it"), Gun(WeaponId.Crossbow, 420, 3, "One bolt, no noise"),
            Gun(WeaponId.Rifle, 520, 3, "Far and fast"), Gun(WeaponId.Katana, 600, 3, "Cuts right through"),
            Gun(WeaponId.Sniper, 700, 4, "From the other side of the map"), Gun(WeaponId.Launcher, 950, 5, "Boom"),
            Gun(WeaponId.Minigun, 1200, 6, "Brrrrrrrr"),
            Gun(WeaponId.DrumGun, 560, 3, "A hundred in the drum"), Gun(WeaponId.HandCannon, 680, 4, "Two hands. Seriously"), Gun(WeaponId.LeverGun, 430, 2, "Yeehaw"), Gun(WeaponId.Cleaver, 180, 1, "From the butcher's"),
            Gun(WeaponId.DoubleBarrel, 640, 4, "Two goes. It throws you back"), Gun(WeaponId.BoltRifle, 480, 3, "Old, slow, and it doesn't miss"),
            Gun(WeaponId.GoldCannon, 9000, 10, "Why? Because you can"),
            // what the odd shop upstairs sells
            Gun(WeaponId.Vape, 45, 1, "Zero damage. Put it to your mouth"), Gun(WeaponId.PlungerGun, 150, 1, "It sticks. To anything"),
            Gun(WeaponId.Boomerang, 300, 2, "Throw it. It comes back"), Gun(WeaponId.Grenade, 350, 2, "Pull, throw, look away"),
            Gun(WeaponId.StickyBomb, 460, 3, "It stays where you put it"), Gun(WeaponId.Harpoon, 520, 3, "Pulls them to you, or you to the wall"),
            Gun(WeaponId.Firework, 560, 3, "Every night is a party"), Gun(WeaponId.FreezeGun, 620, 4, "Three seconds of being an ice lolly"),
            Gun(WeaponId.Flamer, 780, 5, "Close, and very warm"), Gun(WeaponId.Chainsaw, 820, 5, "Hold the trigger. Lean in"),
            Gun(WeaponId.Railgun, 1300, 7, "Hold to charge. Goes through walls"), Gun(WeaponId.BlackHole, 1800, 8, "Everything goes to the middle"),
            Gun(WeaponId.Beer, 30, 1, "Twenty funny seconds a sip"), Gun(WeaponId.IceCream, 20, 1, "Eat it, or put it on somebody"),
            Gun(WeaponId.Flashlight, 15, 1, "Trigger: on and off. There's a free one at the mine"),
            Gun(WeaponId.PyroBlue, 25, 1, "Hold it up"), Gun(WeaponId.PyroGreen, 25, 1, "Hold it up"), Gun(WeaponId.PyroRed, 25, 1, "Hold it up"), Gun(WeaponId.PyroYellow, 25, 1, "Hold it up"),
            Gun(WeaponId.FlagBlue, 60, 1, "Wave it"), Gun(WeaponId.FlagGreen, 60, 1, "Wave it"),
            // and the one next to it
            Gun(WeaponId.RubberChicken, 60, 1, "One damage. They fly, though"), Gun(WeaponId.FryingPan, 110, 1, "Bong"),
            Gun(WeaponId.BigFish, 140, 1, "Slap somebody with a fish"), Gun(WeaponId.Shuriken, 240, 2, "A whole handful"), Gun(WeaponId.Snowball, 40, 1, "Winter in your pocket"),
            Gun(WeaponId.Spear, 280, 2, "Longer than their arms"), Gun(WeaponId.Bow, 380, 2, "Pull it back with your other hand"),
            Gun(WeaponId.Sword, 440, 3, "Two thousand years old, still sharp"), Gun(WeaponId.WarHammer, 760, 4, "Hit the ground with it"),
            new ShopItem("PickWood", "Old Pickaxe", 0, Slot.Pickaxe, tip: "Hits for 1", index: 1),
            new ShopItem("PickIron", "Iron Pickaxe", 150, Slot.Pickaxe, tip: "Hits for 2", index: 2),
            new ShopItem("PickGold", "Gold Pickaxe", 400, Slot.Pickaxe, 3, tip: "Hits for 3", index: 3),
            new ShopItem("PickCrystal", "Crystal Pickaxe", 900, Slot.Pickaxe, 5, tip: "Hits for 5", index: 5),
            new ShopItem("BagSmall", "Ore Bag", 0, Slot.Bag, tip: "Holds 10", index: 10),
            new ShopItem("BagBig", "Big Ore Bag", 250, Slot.Bag, 2, tip: "Holds 25", index: 25),
            new ShopItem("AbilityBananaGun", "Banana Gun", 0, Slot.Ability, tip: "6 seconds of a gun that shoots bananas", index: (int)Ability.BananaGun),
            new ShopItem("AbilityParry", "Parry", 120, Slot.Ability, 2, tip: "Sends the next hit straight back", index: (int)Ability.Parry),
            new ShopItem("AbilitySpeed", "Super Speed", 220, Slot.Ability, 3, tip: "4 seconds of being way too fast", index: (int)Ability.SuperSpeed),
            new ShopItem("AbilityStrength", "Super Strength", 350, Slot.Ability, 4, tip: "4 seconds of punches that send people flying", index: (int)Ability.SuperStrength),
            new ShopItem("AbilityShockwave", "Shockwave", 300, Slot.Ability, 3, tip: "Smash the ground: everybody near you flies", index: (int)Ability.Shockwave),
            new ShopItem("AbilityGhost", "Ghost", 450, Slot.Ability, 4, tip: "5 seconds of being almost invisible. Monsters lose you", index: (int)Ability.Ghost),
            new ShopItem("AbilityJet", "Jet", 600, Slot.Ability, 5, tip: "A thruster out of your behind. You go where you look", index: (int)Ability.Jet),
            new ShopItem("AbilityTiny", "Tiny", 180, Slot.Ability, 2, tip: "12 seconds of being hard to hit, and hard to find", index: (int)Ability.Tiny),
            new ShopItem("AbilityClone", "Clone", 260, Slot.Ability, 2, tip: "Another you runs off. Everybody forgets about you", index: (int)Ability.Clone),
            new ShopItem("AbilityBubble", "Bubble Shield", 340, Slot.Ability, 3, tip: "Nothing gets through for 5 seconds", index: (int)Ability.Bubble),
            new ShopItem("AbilityIceFloor", "Ice Floor", 320, Slot.Ability, 3, tip: "Freeze the floor. They fall over, you do not", index: (int)Ability.IceFloor),
            new ShopItem("AbilityTeleport", "Teleport", 420, Slot.Ability, 4, tip: "Point somewhere, and you are there", index: (int)Ability.Teleport),
            new ShopItem("AbilityMagnet", "Magnet", 300, Slot.Ability, 3, tip: "Everything loose flies to you", index: (int)Ability.Magnet),
            new ShopItem("AbilityGrapple", "Grapple", 480, Slot.Ability, 4, tip: "Triggers shoot a line: hang on and get pulled", index: (int)Ability.Grapple),
            new ShopItem("AbilityWings", "Wings", 650, Slot.Ability, 5, tip: "Flap your arms. It really works", index: (int)Ability.Wings),
            new ShopItem("AbilityDrone", "Drone", 690, Slot.Ability, 5, tip: "Fly it with a remote and see what it sees. A: BOOM", index: (int)Ability.Drone),
            new ShopItem("AbilityForceGrab", "Force Grab", 720, Slot.Ability, 6, tip: "Lift somebody up without touching them. Trigger throws", index: (int)Ability.ForceGrab),
            new ShopItem("AbilityGiant", "Giant", 850, Slot.Ability, 7, tip: "10 seconds of being more than twice as big", index: (int)Ability.Giant),
            new ShopItem("AbilityLightning", "Lightning", 980, Slot.Ability, 8, tip: "Out of the sky, and on to whoever stands next to them", index: (int)Ability.Lightning),
            new ShopItem("AbilityRide", "Getaway", 0, Slot.Ability, tip: "An e-bike or a scooter out of nowhere, for 20 seconds", index: (int)Ability.Getaway).In(Roadman),
            new ShopItem("AbilityIron", "Iron Boscis", 0, Slot.Ability, tip: "Suit up for 30 seconds: fly, and shoot lasers that stun monsters", index: (int)Ability.IronBoscis).Hidden(),
            Beast(MonsterKind.Brute, 0, 1), Beast(MonsterKind.Crawler, 120, 1), Beast(MonsterKind.Mimic, 200, 2), Beast(MonsterKind.BunBun, 250, 2),
            Beast(MonsterKind.Wilt, 320, 3), Beast(MonsterKind.Swarm, 400, 3), Beast(MonsterKind.Statue, 550, 4),
            Beast(MonsterKind.Gnash, 850, 6), Beast(MonsterKind.Sporeback, 1000, 7), Beast(MonsterKind.Shard, 1200, 8), Beast(MonsterKind.Cinder, 1500, 9),
            Beast(MonsterKind.Stitches, 700, 5), Beast(MonsterKind.Partygoer, 800, 5), Beast(MonsterKind.Longneck, 900, 6), Beast(MonsterKind.Clown, 1000, 7), Beast(MonsterKind.Diver, 1100, 7),
            Beast(MonsterKind.Conductor, 1300, 8), Beast(MonsterKind.Bacteria, 1400, 8), Beast(MonsterKind.Lurch, 1600, 9), Beast(MonsterKind.Wyrm, 2200, 11), Beast(MonsterKind.Krampus, 2500, 11), Beast(MonsterKind.Wendigo, 2800, 12), Beast(MonsterKind.Warden, 4000, 14),
            Beast(MonsterKind.Umbra, 0, 1).Hidden(),
        }.Concat(Finishers.All.Select(f => new ShopItem("Finish" + (int)f.Id, f.Name, f.Price, Slot.Finisher, f.Level, tip: f.Tip, index: (int)f.Id))).ToArray();
        public static ShopItem For(Finisher f) => All.FirstOrDefault(i => i.Slot == Slot.Finisher && i.Index == (int)f);

        /// <summary>Which shop has it: the one with proper guns, the odd one or the one for things you swing and throw.</summary>
        public static readonly WeaponId[] Odd = { WeaponId.Vape, WeaponId.PlungerGun, WeaponId.Boomerang, WeaponId.Grenade, WeaponId.StickyBomb, WeaponId.Harpoon, WeaponId.Firework, WeaponId.FreezeGun,
            WeaponId.Flamer, WeaponId.Chainsaw, WeaponId.Railgun, WeaponId.BlackHole, WeaponId.Beer, WeaponId.IceCream, WeaponId.Flashlight,
            WeaponId.PyroBlue, WeaponId.PyroGreen, WeaponId.PyroRed, WeaponId.PyroYellow, WeaponId.FlagBlue, WeaponId.FlagGreen };
        public static readonly WeaponId[] Heavy = { WeaponId.RubberChicken, WeaponId.FryingPan, WeaponId.Cleaver, WeaponId.BigFish, WeaponId.Shuriken, WeaponId.Snowball, WeaponId.Spear, WeaponId.Bow, WeaponId.Sword, WeaponId.WarHammer };
        static ShopItem Gun(WeaponId w, int price, int level, string tip) => new ShopItem("Gun" + w, Weapons.Get(w).Name, price, Slot.Gun, level, tip: tip, index: (int)w);
        public static ShopItem For(WeaponId w) => All.FirstOrDefault(i => i.Slot == Slot.Gun && i.Index == (int)w);
        public static IEnumerable<ShopItem> InBundle(string bundle) => All.Where(i => i.Bundle == bundle);

        static ShopItem Beast(MonsterKind k, int price, int level)
        {
            var m = Monsters.Get(k);
            return new ShopItem("Monster" + k, m.Name, price, Slot.Monster, level, tip: m.Tip, index: (int)k);
        }

        public static ShopItem Get(string id) => All.FirstOrDefault(i => i.Id == id);
        public static IEnumerable<ShopItem> Of(Slot s) => All.Where(i => i.Slot == s);
        public static ShopItem For(Ability a) => All.First(i => i.Slot == Slot.Ability && i.Index == (int)a);
        public static ShopItem For(MonsterKind k) => All.FirstOrDefault(i => i.Slot == Slot.Monster && i.Index == (int)k);
    }

    /// <summary>Player levels: quests give XP, and you can buy the next level with coins from the mine.</summary>
    public static class Levels
    {
        public const int Max = 50;
        public const int QuestXp = 100;

        /// <summary>XP needed to reach a level: 0, 100, 300, 600, 1000... (each one needs 100 more than the last).</summary>
        public static int XpFor(int level) => Math.Max(0, level - 1) * level * 50;

        public static int Of(int xp)
        {
            int level = 1;
            while (level < Max && xp >= XpFor(level + 1)) level++;
            return level;
        }

        /// <summary>What the next level costs in coins.</summary>
        public static int Price(int level) => 75 * level;
    }

    /// <summary>Everything that's saved between sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public string Name = "MONKEY";
        public int R = 7, G = 3, B = 1;           // colour code digits 0-9
        public int Bananas = 50;
        public List<string> Owned = new List<string>();
        /// <summary>The easter eggs you have found.</summary>
        public List<string> Eggs = new List<string>();
        public string Hat = "";
        public string Face = "";
        public string Jacket = "";
        public List<int> Guns = new List<int>();  // the guns you carry around in the lab (WeaponId)
        public bool RideScooter;                 // the Getaway ability: an e-scooter instead of the e-bike
        public int Cash = Underworld.Pocket;     // money on the islands (Open World)
        public bool Vip;
        public bool Gore = true;
        public bool Cheese;                      // everybody's made of cheese
        public bool BotVoices = true;
        public bool Music = true;
        public bool Comfort = true;              // darker edges when you go really fast
        public int Tale;                         // missions of the open world's story you've done (Core.Tale)
        public int TaleEnd;                      // what you chose: Tale.Gang or Tale.Alone
        public int Respect;                      // what people on the islands think of you (Core.Respect)
        public int WayOut;                       // THE WAY OUT: the level you wake up in (Core.WayOut)
        public string Realm = "";                // the general's table (Core.Realm)
        public int Realms;                       // how many wars you've won on it
        public int WayOuts;                      // how often you got all the way out
        public int StoryUnlocked = 1;            // highest story level you can play (1..3)
        public int StoryCompleted;               // highest finished
        public int MiningXp;                     // from before levels came from quests; counted once (see Profile)
        public int Xp;                           // player level: Levels.Of(Xp)
        public int Format;                       // which version of the game last looked at this save
        public string Pickaxe = "PickWood";
        public string Bag = "BagSmall";
        public int Finisher;                     // the film your last hit starts (Core.Finisher), 0 = none
        public int Ability;                      // which PvP ability you use
        public int Monster;                      // which monster you play in Be the Monster
        public bool Shadows = true;
        public bool SnapTurn = true;
        public bool ModMenu;                     // the MODS tab on your wrist menu
        public int FlySpeed = 6;                 // the fly mod, metres per second
        public float Volume = 1f;
        public int Graphics;                     // Core.Style: 0 = by itself, 1 = fast, 2 = pretty, 3 = epic, 4 = what you put together yourself
        public int Headset;                      // Core.Headset: what you said you play on
        public int OwnLook;                      // Look.Pack
        public bool AskedHeadset;
        public bool ShowFps;
        /// <summary>0 off, 1 a bit, 2 lots.</summary>
        public int MotionBlur;
        public int HandTilt, HandRoll;           // VR: turn the hands on your controllers, in steps of 15 degrees
        public bool LongArms;                    // hands reach further than your real ones
        public bool SelfRip;                     // may you tear off your own arms and nose?
        public bool Voice;                       // microphone on in rooms
        public bool MimicVoice = true;           // the Mimic may replay what you said this match
        public int QuestDay = -1;
        public int[] QuestProgress = new int[3];
        public bool[] QuestClaimed = new bool[3];
        public int[] Arcade = new int[8];        // the best score on every machine (Hub/Arcade.cs; 4 = Whack a Gnash)
        public int[] Tally = new int[16];        // how often you did what QuestKind says, ever: the cups in the trophy room
    }

    public enum BuyResult { Bought, AlreadyOwned, NotEnoughBananas, VipOnly, LevelTooLow, Unknown }

    /// <summary>Bananas, shop, equipping and the colour code: rules only, no Unity.</summary>
    public sealed class Profile
    {
        public SaveData Data { get; }
        public event Action Changed;

        public Profile(SaveData data) { Data = data ?? new SaveData(); Upgrade(); }

        /// <summary>Saves from before the shop sold abilities and monsters: keep everything they could already use.</summary>
        void Upgrade()
        {
            if (Data.Owned == null) Data.Owned = new List<string>();
            if (Data.Format < 1)
            {
                Data.Xp = Math.Max(Data.Xp, Data.MiningXp);
                int old = Levels.Of(Data.MiningXp);
                if (old >= 2) Give(ShopCatalog.For(Ability.Parry));
                if (old >= 3) Give(ShopCatalog.For(Ability.SuperSpeed));
                if (old >= 4) Give(ShopCatalog.For(Ability.SuperStrength));
                Data.Format = 1;
            }
            if (Data.Format < 2)
            {
                // The Ore Golem isn't for sale any more: here's your money back.
                if (Data.Owned.Remove("MonsterOreGolem")) Data.Bananas += 700;
                Data.Format = 2;
            }
            // Never point at something that isn't yours (or isn't there any more).
            if (!Has(Slot.Ability, Data.Ability)) Data.Ability = (int)Ability.BananaGun;
            if (!Has(Slot.Monster, Data.Monster)) Data.Monster = (int)MonsterKind.Brute;
            if (Data.Guns == null) Data.Guns = new List<int>();
            Data.Guns.RemoveAll(g => !Has(Slot.Gun, g));
            if (Data.Arcade == null || Data.Arcade.Length < 8) { var a = Data.Arcade ?? new int[0]; Array.Resize(ref a, 8); Data.Arcade = a; }
            if (Data.Tally == null || Data.Tally.Length < 16) { var a = Data.Tally ?? new int[0]; Array.Resize(ref a, 16); Data.Tally = a; }
            if (!Owns(Data.Pickaxe)) Data.Pickaxe = "PickWood";
            if (!Owns(Data.Bag)) Data.Bag = "BagSmall";
        }

        /// <summary>Something that isn't for sale: you found it.</summary>
        public bool Find(string id)
        {
            var i = ShopCatalog.Get(id);
            if (i == null || !i.Secret || Owns(id)) return false;
            Data.Owned.Add(id);
            Changed?.Invoke();
            return true;
        }

        /// <summary>How many guns fit on you in the lab (the last slot is for the pickaxe).</summary>
        public const int MostGuns = Inventory.Most - 1;

        /// <summary>Is there something in this bundle you don't have yet?</summary>
        public bool HasBundle(string bundle) => ShopCatalog.InBundle(bundle).All(i => Owns(i.Id));

        /// <summary>The whole bundle at once, for nothing.</summary>
        public bool Claim(string bundle)
        {
            if (HasBundle(bundle)) return false;
            foreach (var i in ShopCatalog.InBundle(bundle)) Give(i);
            Changed?.Invoke();
            return true;
        }

        void Give(ShopItem i) { if (i != null && !i.Free && !Data.Owned.Contains(i.Id)) Data.Owned.Add(i.Id); }
        bool Has(Slot slot, int index) => ShopCatalog.Of(slot).Any(i => i.Index == index && Owns(i.Id));

        public int Level => Levels.Of(Data.Xp);
        public bool Has(Ability a) => Has(Slot.Ability, (int)a);
        public bool Has(MonsterKind k) => Has(Slot.Monster, (int)k);
        /// <summary>How hard your pickaxe hits and how much ore your bag holds.</summary>
        public int PickPower => ShopCatalog.Get(Data.Pickaxe).Index;
        public int BagSize => ShopCatalog.Get(Data.Bag).Index;

        /// <summary>Returns true if that was enough for a new level.</summary>
        public bool AddXp(int xp)
        {
            if (xp <= 0) return false;
            int before = Level;
            Data.Xp = Math.Min(Levels.XpFor(Levels.Max), Data.Xp + xp);
            Changed?.Invoke();
            return Level > before;
        }

        /// <summary>Pay for the next level. What you already earned towards it isn't lost: you only pay for the part that's missing.</summary>
        public BuyResult BuyLevel()
        {
            if (Level >= Levels.Max) return BuyResult.AlreadyOwned;
            if (!Spend(NextLevelPrice)) return BuyResult.NotEnoughBananas;
            Data.Xp = Levels.XpFor(Level + 1);
            Changed?.Invoke();
            return BuyResult.Bought;
        }

        public int NextLevelPrice
        {
            get
            {
                int l = Level, from = Levels.XpFor(l), to = Levels.XpFor(l + 1);
                return Math.Max(1, (int)Math.Ceiling(Levels.Price(l) * (to - Data.Xp) / (double)(to - from)));
            }
        }

        /// <summary>The admin room's big button: everything in the shop, every story level and level 50.</summary>
        public void UnlockAll()
        {
            Data.Vip = true;
            foreach (var i in ShopCatalog.All) if (i.Inside == null) Give(i);
            Data.Xp = Levels.XpFor(Levels.Max);
            Data.StoryUnlocked = 3;
            Changed?.Invoke();
        }

        /// <summary>A score on an arcade machine. True if it's your best one there.</summary>
        public bool HighScore(int game, int score)
        {
            if (game < 0 || game >= Data.Arcade.Length || score <= Data.Arcade[game]) return false;
            Data.Arcade[game] = score;
            Changed?.Invoke();
            return true;
        }

        public void AddBananas(int amount)
        {
            if (amount <= 0) return;
            Data.Bananas = Math.Min(999999, Data.Bananas + amount);
            Changed?.Invoke();
        }

        public bool Spend(int amount)
        {
            if (amount < 0 || Data.Bananas < amount) return false;
            Data.Bananas -= amount;
            Changed?.Invoke();
            return true;
        }

        public bool Owns(string id)
        {
            var i = ShopCatalog.Get(id);
            if (i != null && i.Inside != null) return i.Inside.All(Owns);
            return i != null && (i.Free || Data.Owned.Contains(id));
        }

        public BuyResult Buy(string id)
        {
            var item = ShopCatalog.Get(id);
            if (item == null || item.Secret || item.Bundle != null) return BuyResult.Unknown;
            if (Owns(id)) return BuyResult.AlreadyOwned;
            if (item.VipOnly && !Data.Vip) return BuyResult.VipOnly;
            if (Level < item.Level) return BuyResult.LevelTooLow;
            if (!Spend(item.Price)) return BuyResult.NotEnoughBananas;
            if (item.Inside != null) foreach (var x in item.Inside) Give(ShopCatalog.Get(x));
            else Data.Owned.Add(id);
            Changed?.Invoke();
            return BuyResult.Bought;
        }

        /// <summary>Is this what you're wearing or using?</summary>
        public bool Using(ShopItem i)
        {
            switch (i.Slot)
            {
                case Slot.Hat: return Data.Hat == i.Id;
                case Slot.Face: return Data.Face == i.Id;
                case Slot.Jacket: return Data.Jacket == i.Id;
                case Slot.Gun: return Data.Guns.Contains(i.Index);
                case Slot.Pickaxe: return Data.Pickaxe == i.Id;
                case Slot.Bag: return Data.Bag == i.Id;
                case Slot.Ability: return Data.Ability == i.Index;
                case Slot.Finisher: return Data.Finisher == i.Index;
                case Slot.Bundle: return i.Inside.Select(ShopCatalog.Get).Where(x => x.Slot == Slot.Hat || x.Slot == Slot.Jacket).All(Using);
                default: return Data.Monster == i.Index;
            }
        }

        /// <summary>Use something you own. Clothes come off again if they're already on, guns go back in the shop.</summary>
        public bool ToggleEquip(string id)
        {
            var item = ShopCatalog.Get(id);
            if (item == null || !Owns(id)) return false;
            if (item.Inside != null)
            {
                // Everything on at once, or everything off again.
                bool off = Using(item);
                foreach (var x in item.Inside.Select(ShopCatalog.Get))
                    if (Using(x) == off) ToggleEquip(x.Id);
                return true;
            }
            switch (item.Slot)
            {
                case Slot.Hat: Data.Hat = Data.Hat == id ? "" : id; break;
                case Slot.Face: Data.Face = Data.Face == id ? "" : id; break;
                case Slot.Jacket: Data.Jacket = Data.Jacket == id ? "" : id; break;
                case Slot.Gun: // the oldest one makes room
                    if (Data.Guns.Remove(item.Index)) break;
                    while (Data.Guns.Count >= MostGuns) Data.Guns.RemoveAt(0);
                    Data.Guns.Add(item.Index);
                    break;
                case Slot.Pickaxe: Data.Pickaxe = id; break;
                case Slot.Bag: Data.Bag = id; break;
                case Slot.Ability: Data.Ability = item.Index; break;
                case Slot.Finisher: Data.Finisher = Data.Finisher == item.Index ? 0 : item.Index; break;
                default: Data.Monster = item.Index; break;
            }
            Changed?.Invoke();
            return true;
        }

        public void SetName(string name)
        {
            Data.Name = Names.Clean(name, "MONKEY");
            Changed?.Invoke();
        }

        /// <summary>How much red (0), green (1) or blue (2), from 1 to 10.</summary>
        public void SetColorLevel(int channel, int level) => SetColorDigit(channel, level - 1);
        public int ColorLevel(int channel) => (channel == 0 ? Data.R : channel == 1 ? Data.G : Data.B) + 1;

        public void SetColorDigit(int channel, int digit)
        {
            digit = Math.Max(0, Math.Min(9, digit));
            if (channel == 0) Data.R = digit;
            else if (channel == 1) Data.G = digit;
            else Data.B = digit;
            Changed?.Invoke();
        }

        /// <summary>Colour as 0..1 floats from the 0..9 code (like Gorilla Tag).</summary>
        public static void ColorFromCode(int r, int g, int b, out float fr, out float fg, out float fb)
        {
            fr = Math.Max(0, Math.Min(9, r)) / 9f;
            fg = Math.Max(0, Math.Min(9, g)) / 9f;
            fb = Math.Max(0, Math.Min(9, b)) / 9f;
        }

        public void SetVip(bool vip) { Data.Vip = vip; Changed?.Invoke(); }

        public void CompleteStory(int level)
        {
            Data.StoryCompleted = Math.Max(Data.StoryCompleted, level);
            Data.StoryUnlocked = Math.Max(Data.StoryUnlocked, Math.Min(3, level + 1));
            Changed?.Invoke();
        }

        /// <summary>You got out of a level of the Backrooms: this is where you wake up next time. Past the last one: out, and back to the start.</summary>
        public void WayTo(int level)
        {
            if (level >= WayOut.Stops.Count) { Data.WayOut = 0; Data.WayOuts++; }
            else Data.WayOut = Math.Max(WayOut.Clamp(Data.WayOut), WayOut.Clamp(level));
            Changed?.Invoke();
        }

        public void UnlockAllStory() { Data.StoryUnlocked = 3; Changed?.Invoke(); }

        /// <summary>For settings changed straight on Data.</summary>
        public void Touch() => Changed?.Invoke();

        /// <summary>Cash in or out. False (and nothing happens) if there isn't enough.</summary>
        public bool Cash(int by)
        {
            if (Data.Cash + by < 0) return false;
            Data.Cash = Math.Min(Underworld.MostCash, Data.Cash + by);
            Changed?.Invoke();
            return true;
        }

        // ---- daily quests

        /// <summary>Starts a fresh set of quests when the date changes.</summary>
        public List<Quest> TodaysQuests(int day)
        {
            if (Data.QuestDay != day || Data.QuestProgress == null || Data.QuestProgress.Length != 3 || Data.QuestClaimed == null || Data.QuestClaimed.Length != 3)
            {
                Data.QuestDay = day;
                Data.QuestProgress = new int[3];
                Data.QuestClaimed = new bool[3];
                Changed?.Invoke();
            }
            return Quests.ForDay(day);
        }

        /// <summary>Something happened that a quest might count. Returns quests finished by this.</summary>
        public List<Quest> QuestEvent(int day, QuestKind kind, int amount = 1)
        {
            var done = new List<Quest>();
            if (amount > 0) { Data.Tally[(int)kind] = Math.Min(999999, Data.Tally[(int)kind] + amount); Changed?.Invoke(); }
            var quests = TodaysQuests(day);
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i].Kind != kind || Data.QuestProgress[i] >= quests[i].Goal || amount <= 0) continue;
                Data.QuestProgress[i] = Math.Min(quests[i].Goal, Data.QuestProgress[i] + amount);
                if (Data.QuestProgress[i] >= quests[i].Goal) done.Add(quests[i]);
                Changed?.Invoke();
            }
            return done;
        }

        /// <summary>Collect the reward of a finished quest (once): coins and XP. Returns the coins.</summary>
        public int ClaimQuest(int day, int index)
        {
            var quests = TodaysQuests(day);
            if (index < 0 || index >= quests.Count || Data.QuestClaimed[index] || Data.QuestProgress[index] < quests[index].Goal) return 0;
            Data.QuestClaimed[index] = true;
            AddBananas(quests[index].Reward);
            AddXp(Levels.QuestXp);
            return quests[index].Reward;
        }
    }

    public static class Names
    {
        public const int MaxLength = 12;

        /// <summary>Uppercase letters, digits and spaces only, trimmed and length-capped.</summary>
        public static string Clean(string s, string fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            var sb = new StringBuilder();
            foreach (char c in s.ToUpperInvariant())
            {
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ') sb.Append(c);
                if (sb.Length >= MaxLength) break;
            }
            var r = sb.ToString().Trim();
            return r.Length == 0 ? fallback : r;
        }
    }

    public static class RoomCodes
    {
        public const int MaxLength = 10;

        /// <summary>A–Z and 0–9 only, 1–10 characters. Returns null when there's nothing usable.</summary>
        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            var sb = new StringBuilder();
            foreach (char c in code.ToUpperInvariant())
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                    if (sb.Length >= MaxLength) break;
                }
            return sb.Length == 0 ? null : sb.ToString();
        }
    }

    /// <summary>The lab door keypad.</summary>
    public sealed class Keypad
    {
        readonly string _code;
        readonly StringBuilder _typed = new StringBuilder();
        public bool Unlocked { get; private set; }
        public string Display => Unlocked ? "OPEN" : new string('*', _typed.Length);

        public Keypad(string code) { _code = code; }

        /// <summary>Type one digit. Returns true if this digit opened the door.</summary>
        public bool Press(char digit)
        {
            if (Unlocked || digit < '0' || digit > '9') return false;
            _typed.Append(digit);
            if (_typed.ToString() == _code) { Unlocked = true; return true; }
            if (_typed.Length >= _code.Length) _typed.Clear(); // wrong: start again
            return false;
        }

        public void Clear() { if (!Unlocked) _typed.Clear(); }
    }

    /// <summary>Mining: what each ore is worth and how hard the rocks are.</summary>
    public static class Mining
    {
        struct Kind { public string Name; public int Value, Hard; }
        static Kind K(string name, int value, int hard) => new Kind { Name = name, Value = value, Hard = hard };

        // The mine itself, and the four caves below it: the deeper, the better.
        static readonly Kind[][] Layers =
        {
            new[] { K("Copper", 4, 3), K("Iron", 8, 5), K("Gold", 18, 7), K("Crystal", 40, 10) },
            new[] { K("Copper", 4, 3), K("Tin", 7, 4), K("Iron", 8, 5) },
            new[] { K("Gold", 18, 7), K("Jade", 26, 8), K("Emerald", 55, 11) },
            new[] { K("Silver", 30, 8), K("Crystal", 40, 10), K("Sapphire", 75, 13) },
            new[] { K("Obsidian", 60, 12), K("Ruby", 110, 15), K("StarOre", 250, 20) },
        };
        static readonly Dictionary<string, Kind> All = Layers.SelectMany(l => l).GroupBy(k => k.Name).ToDictionary(g => g.Key, g => g.First());

        public static readonly string[] Ores = Layers.SelectMany(l => l).Select(k => k.Name).Distinct().ToArray();
        /// <summary>How many layers there are, the mine itself included.</summary>
        public static int Depths => Layers.Length;
        /// <summary>What grows in one layer (0 = the mine, 4 = the Ember Core).</summary>
        public static IEnumerable<string> In(int depth) => Layers[depth].Select(k => k.Name);
        public static string Name(string ore) => ore == "StarOre" ? "Star ore" : ore;

        /// <summary>Coins for one piece.</summary>
        public static int Value(string ore) { Kind k; return All.TryGetValue(ore, out k) ? k.Value : 0; }

        /// <summary>Hits to break a rock: a better pickaxe needs fewer, and never less than one.</summary>
        public static int HitsToBreak(string ore, int power)
        {
            Kind k;
            int hard = All.TryGetValue(ore, out k) ? k.Hard : 3;
            return Math.Max(1, (hard + Math.Max(1, power) - 1) / Math.Max(1, power));
        }

        /// <summary>Picks an ore for a rock; deeper rocks (0..1) are more likely to be rare.</summary>
        public static string Roll(Random rng, float depth)
        {
            double r = rng.NextDouble() - depth * 0.25;
            if (r < 0.05) return "Crystal";
            if (r < 0.2) return "Gold";
            if (r < 0.5) return "Iron";
            return "Copper";
        }

        /// <summary>What a rock in one of the caves holds. <paramref name="luck"/>: 0 to 1, the higher the rarer.</summary>
        public static string At(int depth, float luck)
        {
            var l = Layers[Math.Max(0, Math.Min(Layers.Length - 1, depth))];
            return luck > 0.86f ? l[l.Length - 1].Name : luck > 0.5f ? l[1].Name : l[0].Name;
        }
    }

    /// <summary>The bag on your back in the mine: ore goes in until it's full.</summary>
    public sealed class OreBag
    {
        readonly List<string> _ore = new List<string>();
        public int Size;
        public OreBag(int size) { Size = size; }
        public int Count => _ore.Count;
        public bool Full => _ore.Count >= Size;
        public int Worth => _ore.Sum(o => Mining.Value(o));
        public IReadOnlyList<string> Ore => _ore;
        public bool Add(string ore)
        {
            if (Full || Mining.Value(ore) == 0) return false;
            _ore.Add(ore);
            return true;
        }
        /// <summary>Tip up to this many pieces out.</summary>
        public List<string> Take(int most)
        {
            var l = _ore.Take(Math.Max(0, most)).ToList();
            _ore.RemoveRange(0, l.Count);
            return l;
        }
        public void Clear() => _ore.Clear();
    }

    /// <summary>A story level's checklist.</summary>
    public sealed class Objectives
    {
        readonly List<string> _names = new List<string>();
        readonly HashSet<string> _done = new HashSet<string>();
        public event Action<string> Completed;
        public event Action AllDone;

        public Objectives(IEnumerable<string> names) { _names.AddRange(names); }

        public IReadOnlyList<string> Names => _names;
        public bool IsDone(string name) => _done.Contains(name);
        public int DoneCount => _done.Count;
        public bool Finished => _names.Count > 0 && _done.Count == _names.Count;

        /// <summary>The first objective not done yet (objectives can be done in any order).</summary>
        public string Current => _names.FirstOrDefault(n => !_done.Contains(n));

        public bool Complete(string name)
        {
            if (!_names.Contains(name) || !_done.Add(name)) return false;
            Completed?.Invoke(name);
            if (Finished) AllDone?.Invoke();
            return true;
        }
    }
}
