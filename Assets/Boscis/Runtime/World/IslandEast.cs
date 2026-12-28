using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What a shop sells (Rest: nothing you can take home, but it has a till).</summary>
    public enum Goods : byte { Guns, Rides, Food, Rest, Bank }

    /// <summary>The other half of Banana Island (carnival, bank, shops, the docks), the second island with the army, and who lives where.</summary>
    public partial class IslandMap : GameMap
    {
        /// <summary>Somewhere with a till: who stands behind it, where the price list hangs and where what you buy comes out.</summary>
        public sealed class Shop { public string Name, Hat, Face, Coat; public Goods Sells; public Pose Keeper, Board; public Vector3 Till, Door, Drop; public float DropYaw; }
        /// <summary>Something on the map in your watch.</summary>
        public sealed class Place { public string Icon, Name; public Vector3 At; }
        /// <summary>Something worth stealing: "gold", "blue" (bananas that glow), "cash" or "gun" and its number.</summary>
        public sealed class Loot { public string What; public Vector3 At; public int Den = -1; }
        /// <summary>Where somebody lives who shoots first: a gang, or the army.</summary>
        public sealed class Den { public string Name; public Vector3 At; public float Reach = 24f; public int Kind; public Vector3[] Posts; }

        public static readonly List<Shop> Shops = new List<Shop>();
        public static readonly List<Place> Places = new List<Place>();
        public static readonly List<Loot> Riches = new List<Loot>();
        public static readonly List<Den> Hideouts = new List<Den>();
        /// <summary>The monkeys who buy what you stole, no questions asked.</summary>
        public static readonly List<Pose> Fences = new List<Pose>();
        /// <summary>The airliner waits here, facing this way: one end on each island.</summary>
        public static readonly Pose[] Stands = { new Pose(new Vector3(-70f, 0.1f, -15f), Quaternion.identity), new Pose(new Vector3(-50f, 0.1f, 366f), Quaternion.Euler(0, 180f, 0)) };
        /// <summary>The bank's strong room: its door (moved by the view) and where you stand to drill.</summary>
        public static Transform Vault { get; private set; }
        public static Vector3 Drill { get; private set; }
        public static bool Abroad(Vector3 p) => p.z > 175f;

        static readonly Vector3[] EastRoad =
        {
            new Vector3(74, 0, -20), new Vector3(100, 0, -32), new Vector3(134, 0, -40), new Vector3(168, 0, -36), new Vector3(192, 0, -14), new Vector3(196, 0, 14),
            new Vector3(182, 0, 42), new Vector3(152, 0, 56), new Vector3(120, 0, 50), new Vector3(96, 0, 38), new Vector3(72, 0, 36), new Vector3(50, 0, 34),
        };
        static readonly Vector3[] FortRoad = { new Vector3(-28, 0, 342), new Vector3(-20, 0, 322), new Vector3(-17, 0, 300), new Vector3(-4, 0, 287), new Vector3(14, 0, 284), new Vector3(28, 0, 288), new Vector3(33, 0, 298), new Vector3(33, 0, 312) };

        static void Forget() { Shops.Clear(); Places.Clear(); Riches.Clear(); Hideouts.Clear(); Fences.Clear(); _built.Clear(); Vault = null; }
        static void Pin(string icon, string name, float x, float z) => Places.Add(new Place { Icon = icon, Name = name, At = G(x, z) });

        /// <summary>A shop you walk into: a counter with somebody behind it, a price list on the wall and what it's about round it.</summary>
        void Shopfront(string name, Goods sells, float x, float z, float yaw, string hat, string face, string coat, Vector3 drop, float dropYaw = 90f)
        {
            Vector3 o = G(x, z, 0.01f);
            var q = Quaternion.Euler(0, yaw, 0);
            System.Func<float, float, float, Vector3> at = (a, y, b) => o + q * V(a, y, b);
            Prop("Store", o, yaw);
            Sign(name, at(0, 3.72f, 4.63f), yaw, name.Length > 12 ? 0.5f : 0.62f, new Color(0.55f, 0.08f, 0.06f));
            Hang(at(2.4f, 3.8f, -0.4f)); Hang(at(-2.4f, 3.8f, 0.6f));
            Prop("ShopDesk", at(2f, 0.03f, -1.7f), yaw);
            Shops.Add(new Shop
            {
                Name = name, Sells = sells, Hat = hat, Face = face, Coat = coat, Till = at(2f, 1f, -0.9f), Door = at(0, 0.1f, 5.4f), Drop = G(drop.x, drop.z, 0.15f), DropYaw = dropYaw,
                Keeper = new Pose(at(2f, 0.04f, -2.9f), q), Board = new Pose(at(-2.1f, 1.72f, -4.1f), q),
            });
            Built(x, z, 7.5f);
            BoxAt("Forecourt", at(0, -0.12f, 7f), V(9f, 0.3f, 5f), yaw, "Concrete");
            float side = yaw + 90f;
            if (sells == Goods.Guns)
            {
                for (int i = 0; i < 3; i++) Prop("GunRack", at(-4.4f, 0.03f, -2f + i * 1.8f), side);
                Prop("Crate", at(4.2f, 0.03f, 2.8f), yaw + 12f); Prop("Sandbags", at(3.4f, 0.03f, 6f), yaw);
            }
            else if (sells == Goods.Food)
            {
                Prop("Vending", at(-4.35f, 0.03f, 2.6f), side); Prop("Fridge", at(-4.7f, 0.03f, 0.9f), side); Prop("Fridge", at(-4.7f, 0.03f, 0.1f), side);
                foreach (int s in new[] { -1, 1 }) { Prop("Stool", at(s * 0.9f + 2f, 0.03f, -0.7f), yaw); Prop("Barrel", at(s * 3.6f, 0f, 5.4f), yaw); }
                Prop("Table", at(-3.4f, 0f, 6.8f), yaw + 20f);
            }
            else if (sells == Goods.Rides) { Prop("MountainBike", at(-4.2f, 0.03f, 1.2f), side + 90f); Prop("Barrel", at(4.3f, 0.03f, 2.9f), yaw); Prop("Barrel", at(4.3f, 0.03f, 2.1f), yaw); Prop("Dresser", at(-4.5f, 0.03f, -1.6f), side); }
            else { Prop("ClothesRack", at(-3.6f, 0.03f, 1.4f), side); Prop("Mannequin", at(4f, 0.03f, 2.8f), yaw); Prop("CubeShelf", at(-4.6f, 0.03f, -1.5f), side); }
        }

        void East()
        {
            Bank();
            Shopfront("BANG BANG BANANA", Goods.Guns, 110f, -51f, 0f, "FedoraGrey", "FacePatch", "Dungarees", V(110f, 0, -44f)); Pin("gun", "Gun shop", 110f, -45f);
            Shopfront("HONEST DAVE'S CARS", Goods.Rides, 160f, -55f, 0f, "HatCowboy", "FaceMoustache", "SuitWhite", V(166.4f, 0, -46f), 60f); Pin("car", "Honest Dave's Cars", 160f, -48f);
            Shopfront("PEEL MEAL", Goods.Food, 178f, -4f, 90f, "HatChef", "", "HiVis", V(186f, 0, -4f)); Pin("food", "Peel Meal", 185f, -4f);
            Pin("food", "Pizza", -11f, -42f); Pin("food", "Fish shop", 22f, -59f); Pin("car", "Taxi office", -13f, -59f); Pin("gang", "Junkyard gang", -16f, 26f); Pin("fence", "A suspicious monkey", 30f, -80f);
            Pin("plane", "Banana Air", -86f, 12f); Pin("home", "Banana Town", 4f, -52f); Pin("farm", "Farm", 66f, 14f); Pin("light", "Lighthouse", 84f, -62f); Pin("beach", "Beach", -66f, -66f); Pin("fire", "Volcano", 6f, 66f); Pin("camp", "Campsite", 60f, 74f);
            Leave(SpawnItem.Supercar, G(152f, -46f, 0.1f), 60f); Leave(SpawnItem.Quad, G(148f, -46.4f, 0.1f), 60f);
            Leave(SpawnItem.Car, G(128f, -44.6f, 0.1f), 95f);
            foreach (float s in new[] { 0f, 2.6f }) NoNav(Prop("GasPump", G(171f + s, -47f, 0.02f), 0f, true, null, "Paint", new Color(0.6f, 0.07f, 0.06f)));
            Carnival();
            // Four houses on the north side of the road, with their backs to the sea
            Home(false, 104f, 57f, 180f, 8); Home(true, 128f, 70f, 180f, 9); Home(false, 152f, 74f, 180f, 10); Home(true, 178f, 63f, 200f, 11);
            for (int i = 0; i < 12; i++)
            {
                int k = 8 + i * 9;
                var r = _roads[1];
                if (k >= r.P.Length - 6) break;
                Vector3 p = r.P[k] + r.Right(k) * (i % 2 == 0 ? 4.4f : -4.4f);
                Prop("LampPost", G(p.x, p.z), Mathf.Atan2(r.P[k].x - p.x, r.P[k].z - p.z) * Mathf.Rad2Deg);
            }
            Leave(SpawnItem.Jeep, G(140f, 63f, 0.1f), 100f); Leave(SpawnItem.Ebike, G(112f, 42.5f, 0.1f), 60f);
        }

        void Bank()
        {
            Vector3 o = G(134f, -56f, 0.01f);
            Prop("IsleBank", o, 0f); Built(134f, -54f, 11f);
            Sign("BANK OF BANANAS", o + V(0, 4.42f, 8.26f), 0f, 0.62f, new Color(1f, 0.85f, 0.3f));
            Shops.Add(new Shop { Name = "BANK OF BANANAS", Sells = Goods.Bank, Hat = "HatTop", Face = "FaceMonocle", Coat = "SuitGrey", Till = o + V(0.4f, 1.4f, 0.6f), Door = o + V(0, 0.4f, 8.6f), Drop = o, Keeper = new Pose(o + V(0.4f, 0.37f, -1.3f), Quaternion.identity) });
            Pin("bank", "Bank of Bananas", 134f, -46f);
            // The strong room: its door is a thing of its own, it swings open when you've drilled long enough
            var door = NoNav(Prop("VaultDoor", o + V(1.3f, 0.36f, -2.78f), 0f, true, Dynamic));
            Vault = door.transform;
            Drill = o + V(0, 0.4f, -1.5f);
            for (int i = 0; i < 4; i++) Riches.Add(new Loot { What = "gold", At = o + V(-1.8f + i % 2 * 3.6f, 0.38f, -3.6f - i / 2 * 0.9f), Den = 99 });
            Riches.Add(new Loot { What = "cash", At = o + V(0, 0.38f, -4.6f), Den = 99 });
            Lamp(o + V(0, 3f, 2f), new Color(1f, 0.9f, 0.7f), 13f, 1.5f); Lamp(o + V(0, 2.6f, -4f), new Color(1f, 0.85f, 0.5f), 7f, 1.4f);
        }

        void Carnival()
        {
            Pin("carnival", "Carnival", 150f, 6f);
            Cover("Gravel", 108, 188, -36, 48, (x, z) => 30f - Mathf.Max(Mathf.Abs(x - 147f) * 0.86f, Vector2.Distance(new Vector2(x, z), new Vector2(147f, 9f))));
            Prop("BigTop", G(124f, 4f, 0.01f), 90f); Built(124f, 4f, 13f); Lamp(G(124f, 4f, 5f), new Color(1f, 0.8f, 0.55f), 18f, 1.7f);
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45f + 22f, 0); Vector3 p = G(124f, 4f) + q * V(0, 0, 6.6f); if (Mathf.Abs(p.z - 4f) > 2.4f) Prop("Bench", p, i * 45f + 202f); }
            Prop("Trampoline", G(124f, 4f, 0.02f), 0f);
            // The big wheel: its cabins hang from it, and you can hang from them
            Vector3 w = G(165f, 24f, 0.01f);
            var frame = Prop("FerrisWheel", w, 200f); Built(165f, 24f, 9f);
            var hub = new GameObject("BigWheel"); hub.transform.SetParent(Dynamic, false); hub.transform.SetPositionAndRotation(w + V(0, 13.4f, 0), Quaternion.Euler(0, 200f, 0));
            foreach (var r in frame.GetComponentsInChildren<MeshRenderer>()) if (r.name.EndsWith("_Wheel")) r.transform.SetParent(hub.transform, true);
            var turn = hub.AddComponent<BigTurn>(); turn.Axis = Vector3.forward; turn.Speed = 6f; turn.Upright = true;
            for (int i = 0; i < 12; i++)
            {
                var g = NoNav(Prop("FerrisGondola", Quaternion.Euler(0, 0, i * 30f + 15f) * V(0, 11f, 0), 0f, true, hub.transform));
                g.name = "Gondola";
            }
            Lamp(w + V(0, 3f, 4f), new Color(1f, 0.5f, 0.8f), 18f, 1.7f);
            // The merry-go-round
            Vector3 c = G(150f, -13f, 0.01f);
            Prop("Carousel", c, 0f); Built(150f, -13f, 7f);
            var ring = new GameObject("Horses"); ring.transform.SetParent(Dynamic, false); ring.transform.position = c; ring.AddComponent<BigTurn>().Speed = 14f;
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45f, 0); Prop("Horse", q * V(0, 0.55f + i % 2 * 0.3f, 3.4f), i * 45f + 90f, false, ring.transform).transform.localScale = Vector3.one * 0.7f; }
            Lamp(c + V(0, 3.4f, 5.4f), new Color(1f, 0.8f, 0.5f), 14f, 1.8f);
            string[] booth = { "CANDY FLOSS", "HOOPLA", "WIN A FISH", "HOT DOGS", "FORTUNES" };
            for (int i = 0; i < 5; i++) { Vector3 p = G(128f + i * 6.2f, 34f + (i == 0 || i == 4 ? -1.4f : 0f)); Prop("Booth", p, 180f); Built(p.x, p.z, 3f); Sign(booth[i], p + V(0, 2.62f, -1.94f), 180f, 0.34f, Color.white); }
            for (int i = 0; i < 4; i++) Lamp(G(131f + i * 6.2f, 30.5f, 3f), i % 2 == 0 ? new Color(1f, 0.75f, 0.4f) : new Color(0.7f, 0.6f, 1f), 9f, 1.5f);
            Prop("GhostTrain", G(178f, 14f, 0.02f), 250f); Prop("ArcadeCab", G(141f, 6f), 200f); Prop("WhackBox", G(144f, 6.4f), 180f); Prop("StageLight", G(114f, -8f), 40f);
            for (int i = 0; i < 6; i++) { Prop("LampPost", G(138f + i % 3 * 9f, i < 3 ? -2f : 16f), i < 3 ? 0f : 180f); Prop("Bench", G(142f + i % 3 * 7f, i < 3 ? 1f : 13f), i < 3 ? 0f : 180f); }
            foreach (int s in new[] { -1, 1 }) { Prop("FlagPole", G(140f + s * 3.4f, -28f), 0f); Prop("SweetTub", G(150f + s * 2.4f, 27f), 0f); }
            Leave(SpawnItem.GoKart, G(140f, 20f, 0.1f), 40f); Leave(SpawnItem.GoKart, G(143f, 22f, 0.1f), 60f); Leave(SpawnItem.Trampoline, G(150f, 20f, 0.05f), 0f); Leave(SpawnItem.Trampoline, G(154f, 20f, 0.05f), 0f);
            Leave(SpawnItem.BeachBall, G(146f, 24f, 0.3f), 0f); Leave(SpawnItem.BigDuck, G(134.2f, 30f, 0.1f), 180f); Leave(SpawnItem.Fireworks, G(134f, 18f, 0.05f), 0f); Leave(SpawnItem.Horse, G(158f, 4f, 0.1f), 250f);
        }

        /// <summary>The second island: a runway, a village, and the army behind its fence.</summary>
        void Fort()
        {
            var m = new Mason(Geo, "FarRunway", V(0, 0, 0), 0f) { Grime = 0.1f };
            m.Box("Tarmac", -55.5f, -0.4f, 288f, -44.5f, 0.09f, 374f); m.Box("Concrete", -44.5f, -0.4f, 340f, -33.4f, 0.085f, 362f);
            for (int i = 0; i < 12; i++) m.Quad("LineWhite", V(-50.2f, 0.1f, 294f + i * 6.4f), V(-50.2f, 0.1f, 297f + i * 6.4f), V(-49.8f, 0.1f, 297f + i * 6.4f), V(-49.8f, 0.1f, 294f + i * 6.4f), false);
            m.Done();
            _built.Add(V(-50f, 13f, 300f)); _built.Add(V(-50f, 13f, 320f)); _built.Add(V(-50f, 13f, 340f)); _built.Add(V(-50f, 13f, 362f));
            Prop("AirTerminal", G(-28f, 351f), 270f); Built(-28f, 351f, 9f); Prop("ControlTower", G(-30f, 334f), 90f); Built(-30f, 334f, 4f);
            Leave(SpawnItem.Plane, V(-38f, 0.2f, 345f), 270f);
            // The village
            Home(false, -14f, 268f, 0f, 12); Shopfront("GUNS & GROCERIES", Goods.Guns, -2f, 269f, 0f, "HatCaptain", "FaceBeard", "HiVis", V(-2f, 0, 278f));
            _pc = HomePc.Kind.Black; Home(true, 10f, 268f, 0f, 13); Shopfront("COCONUT CAFE", Goods.Food, 22f, 270f, 0f, "HatSombrero", "", "HawaiiRed", V(22f, 0, 279f)); Home(false, 34f, 268f, 0f, 14);
            Shopfront("WINGS & WHEELS", Goods.Rides, -34f, 306f, 270f, "HatAntenna", "FaceGoggles", "", V(-41f, 0, 299f), 180f);
            Pin("gun", "Guns & Groceries", -2f, 276f); Pin("food", "Coconut Cafe", 22f, 277f); Pin("car", "Wings & Wheels", -41f, 306f); Pin("plane", "Coconut Airport", -36f, 351f); Pin("home", "Coconut Village", 10f, 282f);
            Pin("army", "Army base. KEEP OUT", 33f, 318f); Pin("gang", "Smugglers", 58f, 283f); Pin("fence", "Another suspicious monkey", -28f, 268f);
            Halt(5, 6f, 280f); Halt(6, -14f, 312f); Leave(SpawnItem.Jeep, G(17f, 279.4f, 0.1f), 95f); Leave(SpawnItem.Ebike, G(3.4f, 278.6f, 0.1f), 80f); Leave(SpawnItem.Car, G(-24f, 340f, 0.1f), 180f);
            for (int i = 0; i < 6; i++) Prop("LampPost", G(-14f + i * 9f, 279.6f), 0f);
            for (int i = 0; i < 3; i++) { float x = -26f + i * 12f; Vector3 p = G(x, 409f - i % 2 * 3f); Prop("BeachHut", p, 180f + i * 20f); Built(x, p.z, 4f); for (int k = 0; k < 2; k++) { Vector3 s = G(x + 4f + k * 3f, 415f); if (Shore(s.x, s.z) > 3f) Prop("Parasol", s, k * 60f); } }
            NoNav(Prop("FishingBoat", V(6f, -0.9f, 436f), 80f)); NoNav(Prop("FishingBoat", V(-108f, -0.9f, 330f), 190f)); Prop("SkullRock", G(-78f, 352f, -0.2f), 90f); Built(-78f, 352f, 8f); Prop("Treasure", G(-72f, 340f, 0.02f), 120f);

            // The base: 60 by 60 behind a wire fence, one gate
            const float X0 = 4f, X1 = 64f, Z0 = 310f, Z1 = 370f;
            Box("Yard", V(X0 + 1f, -0.3f, Z0 + 1f), V(X1 - 1f, 0.06f, Z1 - 1f), "Gravel");
            for (int i = 0; i < 15; i++)
            {
                float a = 2f + i * 4f;
                if (i != 6 && i != 7) Prop("WireFence", G(X0 + a, Z0), 180f);
                Prop("WireFence", G(X0 + a, Z1), 0f); Prop("WireFence", G(X0, Z0 + a), 270f); Prop("WireFence", G(X1, Z0 + a), 90f);
            }
            NoNav(Prop("FortGate", G(32f, Z0 + 0.4f), 180f));
            foreach (float x in new[] { X0 + 3.4f, X1 - 3.4f }) foreach (float z in new[] { Z0 + 3.4f, Z1 - 3.4f }) Prop("WatchTower", G(x, z, 0.05f), z < 340f ? 180f : 0f);
            foreach (float x in new[] { 14f, 23f, 44f, 53f }) Prop("Barracks", G(x, 354f, 0.06f), 180f);
            Prop("RadarDish", G(12f, 326f, 0.05f), 160f); Prop("MissileTruck", G(20f, 334f, 0.06f), 90f); Prop("MissileTruck", G(20f, 329f, 0.06f), 90f);
            Prop("GangShed", G(53f, 326f, 0.06f), 270f); Sign("ARMOURY", G(46.7f, 326f, 4.6f), 270f, 0.7f, new Color(1f, 0.85f, 0.3f));
            for (int i = 0; i < 3; i++) Prop("GunRack", G(57.6f, 322.6f + i * 1.9f, 0.1f), 270f);
            for (int i = 0; i < 6; i++) Prop("Sandbags", G(28f + i % 2 * 9f, 316f + i / 2 * 11f, 0.05f), i % 2 == 0 ? 90f : 270f);
            Prop("Crate", G(40f, 345f, 0.06f), 20f); Prop("Barrel", G(41.6f, 345.4f, 0.06f), 0f); Prop("FlagPole", G(33.5f, 346f, 0.05f), 180f);
            Leave(SpawnItem.Tank, G(38f, 335f, 0.15f), 180f); Leave(SpawnItem.Tank, G(43f, 338f, 0.15f), 200f); Leave(SpawnItem.Jeep, G(27f, 341f, 0.15f), 180f);
            // What nobody's supposed to know about
            Leave(SpawnItem.Ufo, G(33.5f, 361f, 0.12f), 0f);
            _built.Add(V(34f, 46f, 340f)); _built.Add(V(34f, 9f, 312f));
        }

        void Dens()
        {
            Hideout("JUNKYARD GANG", 0, -16f, 12f, 0f);
            Hideout("DOCK RATS", 1, 210f, 10f, 270f);
            Hideout("SMUGGLERS", 2, 62f, 283f, 270f);
            // Something round each of them
            for (int i = 0; i < 14; i++) { float a = i * 24f + 24f; if (a > 348f) continue; Vector3 p = V(-16f, 0, 14f) + Quaternion.Euler(0, a, 0) * V(0, 0, 13.4f); if (RoadAway(p.x, p.z) > 5f) Prop("TinFence", G(p.x, p.z), a); }
            Prop("SnubVan", G(-24f, 21f), 140f); Prop("Dumpster", G(-6f, 20f), 90f); Prop("Brazier", G(-16f, 21f), 0f); Built(-16f, 14f, 15f);
            for (int i = 0; i < 5; i++) Prop(i % 2 == 0 ? "BoxPile" : "Crate", G(201f + i % 2 * 1.6f, -2f + i * 0.4f + (i > 2 ? 21f : 0f)), i * 40f); NoNav(Prop("FishingBoat", V(236f, -0.9f, 14f), 0f)); Built(210f, 10f, 12f);
            Prop("SnubVan", G(50f, 276f), 60f); Built(62f, 283f, 11f);
            Hideouts.Add(new Den { Name = "ARMY BASE", Kind = 3, At = G(34f, 338f), Reach = 36f, Posts = new[] { G(30f, 318f, 0.1f), G(38f, 318f, 0.1f), G(46f, 326f, 0.1f), G(26f, 336f, 0.1f), G(34f, 350f, 0.1f), G(50f, 334f, 0.1f) } });
            int army = Hideouts.Count - 1;
            for (int i = 0; i < 3; i++) Riches.Add(new Loot { What = "gold", At = G(55.6f, 319f, 0.12f) + V(-i * 1.1f, 0, 0), Den = army });
            Riches.Add(new Loot { What = "gun" + (int)WeaponId.GoldRifle, At = G(54f, 326f, 0.12f), Den = army }); Riches.Add(new Loot { What = "gun" + (int)WeaponId.Launcher, At = G(52f, 331f, 0.12f), Den = army });
            Riches.Add(new Loot { What = "gun" + (int)WeaponId.Minigun, At = G(49.6f, 331f, 0.12f), Den = army }); Riches.Add(new Loot { What = "cash", At = G(33.5f, 356.4f, 0.12f), Den = army });

            // Two who buy anything, each at the end of an alley
            Alley(30f, -84f, 0f); Alley(-28f, 263f, 0f);
        }

        void Alley(float x, float z, float yaw)
        {
            Prop("SnubVan", G(x - 3.2f, z - 1f), 200f); Prop("Dumpster", G(x + 3.4f, z), 90f);
            for (int i = 0; i < 3; i++) Prop("TinFence", G(x - 4f + i * 4f, z - 4.2f), 0f);
            Prop("BoxPile", G(x + 0.4f, z - 3.2f), 20f); Lamp(G(x, z - 1f, 2.6f), new Color(1f, 0.55f, 0.25f), 8f, 1.3f);
            Fences.Add(new Pose(G(x, z - 1.4f, 0.03f), Quaternion.Euler(0, yaw, 0))); Built(x, z, 7f);
        }

        /// <summary>A gang's shed: they stand round it, and what they stole is inside.</summary>
        void Hideout(string name, int kind, float x, float z, float yaw)
        {
            Vector3 o = G(x, z, 0.01f);
            var q = Quaternion.Euler(0, yaw, 0);
            System.Func<float, float, float, Vector3> at = (a, y, b) => o + q * V(a, y, b);
            Prop("GangShed", o, yaw);
            Lamp(at(0, 4.6f, 0), kind == 0 ? new Color(1f, 0.6f, 0.3f) : kind == 1 ? new Color(0.4f, 0.9f, 1f) : new Color(1f, 0.35f, 0.5f), 13f, 1.6f);
            Prop("Table", at(2.6f, 0.06f, 0.6f), yaw + 15f); Prop("Barrel", at(6f, 0.06f, 3.6f), yaw); Prop("GunRack", at(-6.4f, 0.06f, 1.4f), yaw + 90f); Prop("HomeSofa", at(-5.6f, 0.06f, 4f), yaw + 135f);
            Hideouts.Add(new Den { Name = name, Kind = kind, At = o, Reach = 20f, Posts = new[] { at(-3.4f, 0.1f, 7.4f), at(3.4f, 0.1f, 7.6f), at(0.4f, 0.1f, 2.4f), at(-3f, 0.1f, -1f) } });
            int n = Hideouts.Count - 1;
            for (int i = 0; i < 3; i++) Riches.Add(new Loot { What = "blue", At = at(-4.6f + i * 1.7f, 0.08f, -3.4f), Den = n });
            Riches.Add(new Loot { What = "gun" + (int)(kind == 1 ? WeaponId.GoldSmg : WeaponId.GoldPistol), At = at(-1.4f, 2.7f, -4.2f), Den = n });
            Riches.Add(new Loot { What = "cash", At = at(-3.6f, 2.7f, -4.2f), Den = n });
        }

        static void FarWork(System.Func<string, string, JobKind, SpawnItem, Vector3, Vector3, float, int, Job> job)
        {
            job("FIRST CLASS", "Take the plane to the other island. It leaves by itself.", JobKind.Reach, SpawnItem.Plane, G(-82f, 6f, 0.1f), G(-37f, 351f, 0.4f), 300, 60);
            job("BIG WHEEL", "Somebody lost a hat at the very top", JobKind.Reach, SpawnItem.Lamp, G(158f, 14f, 0.1f), G(165f, 24f, 13.4f), 150, 55);
            var r = job("CIRCUS ACT", "Eight golden bananas fell out of the big top", JobKind.Gather, SpawnItem.Banana, G(138f, 9f, 0.1f), Vector3.zero, 90, 45);
            r.Way = new Vector3[8]; for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45f, 0); Vector3 p = G(124f, 4f) + q * new Vector3(0, 0, i % 2 == 0 ? 3.6f : 12.6f); r.Way[i] = G(p.x, p.z, 0.9f); }
            job("CLOWN CAR", "The clown is late for his party in town", JobKind.Taxi, SpawnItem.Car, G(146f, -31f, 0.1f), G(-2f, -48f, 0.1f), 200, 55);
            job("NIGHT SHIFT", "The guard at the bank left his sandwich at the carnival. It's a barrel now.", JobKind.Carry, SpawnItem.Barrel, G(140f, 30f, 0.1f), G(141.5f, -46f, 0.1f), 220, 50);
            job("LOST CARGO", "One crate for the smugglers. Don't look inside.", JobKind.Carry, SpawnItem.Crate, G(-20f, 283f, 0.1f), G(48.5f, 283f, 0.1f), 240, 80);
            job("ISLAND HOPPER", "Through the rings, over the sea and back", JobKind.Rings, SpawnItem.Plane, G(-39f, 338f, 0.1f), Vector3.zero, 200, 90).Way = new[] { V(-50f, 14f, 282f), V(-46f, 26f, 230f), V(-20f, 30f, 180f), V(40f, 30f, 170f), V(70f, 26f, 230f), V(40f, 30f, 280f), V(-20f, 26f, 380f), V(-50f, 14f, 392f) };
        }
    }
}
