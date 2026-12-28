using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What the islands grew by: the south (a motel, the harbour, cliffs) and the west (the bureau) of Banana Island, the forest and the army's facility
    /// on the second island, and the third island where the rich live.
    /// </summary>
    public partial class IslandMap : GameMap
    {
        /// <summary>Places the story talks about (Core/Story.cs), by name.</summary>
        public static readonly Dictionary<string, Vector3> Spots = new Dictionary<string, Vector3>();
        /// <summary>Where you wake up if you were hurt somewhere out here.</summary>
        public static IEnumerable<Vector3> Beds { get { foreach (var n in new[] { "motel", "bureau", "camp", "villa", "village" }) { Vector3 p; if (Spots.TryGetValue(n, out p)) yield return p; } } }
        static void Spot(string name, float x, float z, float up = 0.1f) => Spots[name] = G(x, z, up);
        /// <summary>The island of the rich, on the far side of the second one.</summary>
        public static bool Paradise(Vector3 p) => p.z > 175f && p.x < -130f;

        static readonly Vector3[] SouthRoad =
        {
            new Vector3(192, 0, -14), new Vector3(203, 0, -34), new Vector3(201, 0, -62), new Vector3(192, 0, -92), new Vector3(197, 0, -125), new Vector3(184, 0, -158), new Vector3(152, 0, -176),
            new Vector3(114, 0, -168), new Vector3(92, 0, -140), new Vector3(94, 0, -108), new Vector3(98, 0, -84), new Vector3(97, 0, -60), new Vector3(100, 0, -32),
        };
        static readonly Vector3[] WestRoad =
        {
            new Vector3(-42, 0, 66), new Vector3(-75, 0, 74), new Vector3(-112, 0, 64), new Vector3(-150, 0, 58), new Vector3(-190, 0, 56), new Vector3(-226, 0, 30), new Vector3(-226, 0, -14),
            new Vector3(-196, 0, -46), new Vector3(-150, 0, -48), new Vector3(-112, 0, -38), new Vector3(-78, 0, -40), new Vector3(-44, 0, -46),
        };
        static readonly Vector3[] BaseRoad = { new Vector3(33, 0, 298), new Vector3(60, 0, 301), new Vector3(90, 0, 306), new Vector3(114, 0, 320), new Vector3(120, 0, 346) };
        static readonly Vector3[] RichRoad =
        {
            new Vector3(-230, 0, 352), new Vector3(-262, 0, 348), new Vector3(-278, 0, 326), new Vector3(-268, 0, 302), new Vector3(-230, 0, 298), new Vector3(-192, 0, 302), new Vector3(-182, 0, 326), new Vector3(-198, 0, 348),
        };

        /// <summary>The new land, melted onto the old: how far in from the sea.</summary>
        static float More(float x, float z, float shore)
        {
            if (z > 175f)
            {
                shore = Melt(shore, Round(x, z, 115f, 360f, 98f, 6f, 4f));
                return Mathf.Max(shore, Round(x, z, -230f, 325f, 82f, 5f, 3f));
            }
            shore = Melt(shore, Round(x, z, -170f, 10f, 104f, 6f, 4f));
            return Melt(shore, Round(x, z, 148f, -128f, 90f, 5f, 4f));
        }
        static float Melt(float a, float b) { float d = Mathf.Abs(a - b); return Mathf.Max(a, b) + (d < 30f ? (30f - d) * (30f - d) / 120f : 0f); }

        void MoreRoads()
        {
            _roads.Add(new Track(SouthRoad, false, 3f)); _roads.Add(new Track(WestRoad, false, 3f)); _roads.Add(new Track(BaseRoad, false, 3f)); _roads.Add(new Track(RichRoad, true, 3f));
        }

        void Lamps(int road, int from, int step)
        {
            var r = _roads[road];
            for (int i = 0, k = from; k < r.P.Length - 6; i++, k += step)
            {
                Vector3 p = r.P[k] + r.Right(k) * (i % 2 == 0 ? 4.4f : -4.4f);
                if (Shore(p.x, p.z) > 6f) Prop("LampPost", G(p.x, p.z), Mathf.Atan2(r.P[k].x - p.x, r.P[k].z - p.z) * Mathf.Rad2Deg);
            }
        }

        /// <summary>The south: Motel, harbour shops, fishing huts and a camp on the cliffs.</summary>
        void South()
        {
            Vector3 m = G(140f, -140f, 0.01f);
            Prop("Motel", m, 180f); Built(140f, -140f, 15f);
            Sign("MOTEL", m + V(9f, 4.2f, -4.9f), 180f, 1.6f, new Color(1f, 0.35f, 0.4f)); Pin("home", "Motel", 140f, -147f);
            for (int i = 0; i < 5; i++)
            {
                float x = 140f - 10.4f + i * 5.2f;
                Prop(i % 2 == 0 ? "BedSingle" : "MotelBed", G(x + 0.9f, -138.7f, 0.1f), 180f); Prop("Nightstand", G(x - 0.5f, -137.5f, 0.1f), 180f); Prop(i == 2 ? "KitTelly" : "KitSmallTelly", G(x - 1.9f, -139.2f, 0.1f), 90f);
                if (i % 2 == 0) Prop("KitArmchair", G(x - 1.6f, -140.8f, 0.1f), 40f);
                Lamp(G(x, -140f, 2.7f), new Color(1f, 0.82f, 0.6f), 7f, 1.3f);
            }
            WorkPlace(G(134.8f + 0.95f, -142.82f, 0.1f), 0f, HomePc.Kind.Black, new Color(0.24f, 0.22f, 0.22f)); // the gang's room
            BoxAt("Forecourt", G(140f, -151f, -0.12f), V(34f, 0.3f, 12f), 0f, "Tarmac"); Prop("Vending", G(155f, -141f, 0.05f), 180f); Prop("IceBlock", G(156.4f, -141f), 0f);
            Leave(SpawnItem.Car, G(132f, -151f, 0.12f), 0f); Leave(SpawnItem.Ebike, G(150f, -148f, 0.12f), 200f);
            Shopfront("SALTY'S", Goods.Food, 172f, -108f, 90f, "HatCaptain", "FaceBeard", "Dungarees", V(180f, 0, -104f)); Pin("food", "Salty's", 179f, -108f);
            Shopfront("LAST CHANCE GUNS", Goods.Guns, 116f, -118f, 270f, "HatCowboy", "FacePatch", "", V(108f, 0, -114f)); Pin("gun", "Last Chance Guns", 109f, -118f);
            Home(false, 128f, -96f, 0f, 20); Home(true, 146f, -94f, 0f, 21); Home(false, 164f, -84f, 90f, 22); Home(false, 218f, -128f, 270f, 23);
            // The harbour: a pier with boats at the south end
            for (int i = 0; i < 7; i++) NoNav(Prop("PierBit", V(152f, -0.55f, -202f - i * 4f), 0f));
            for (int i = 0; i < 3; i++) { NoNav(Prop("FishingBoat", V(140f + i * 26f, -0.9f, -226f - i % 2 * 5f), i * 50f)); Prop("BathingHut", G(128f + i * 9f, -190f), 180f); Prop("Barrel", G(133f + i * 9f, -189f), 0f); }
            Moor(SpawnItem.Speedboat, 158f, -224f, 180f); Moor(SpawnItem.Dinghy, 146f, -224f, 180f);
            Prop("LogCabin", G(214f, -92f), 270f); Built(214f, -92f, 8f); Prop("CampFire", G(206f, -100f), 0f); Pin("beach", "South harbour", 152f, -194f);
            Lamps(3, 10, 14);
            Prop("ShipBell", G(149.6f, -190.4f), 20f);
            Spot("motel", 140f, -147f); Spot("harbour", 152f, -193f); Spot("cliffs", 222f, -108f); Spot("southgun", 107f, -118f); Spot("southroad", 197f, -122f); Spot("oldcrane", 176f, -182f);
            Prop("GantryRail", G(180f, -186f), 0f); Prop("PalletRack", G(172f, -190f), 90f);
        }

        /// <summary>The west: the bureau behind its lawn, a street of houses, and woods.</summary>
        void West()
        {
            Vector3 o = G(-172f, 14f, 0.01f);
            Prop("Bureau", o, 0f); Built(-172f, 14f, 20f);
            Sign("P B I", o + V(0, 3.75f, 15.36f), 0f, 0.7f, new Color(1f, 1f, 1f)); Pin("army", "PBI. Visitors by appointment", -172f, 34f);
            BoxAt("Path", o + V(0, -0.1f, 22f), V(6f, 0.3f, 14f), 0f, "Concrete"); foreach (int s in new[] { -1, 1 }) { Prop("FlagPole", o + V(s * 5f, 0, 20f), 0f); Prop("PoliceCar", o + V(s * 10f, 0.05f, 19f), 90f); }
            // Desks on both sides, a counter by the door, the files and the money at the end
            Prop("ShopDesk", o + V(0.2f, 0.09f, 9.4f), 0f); Prop("SecurityGate", o + V(0, 0.09f, 12f), 0f);
            for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 })
            {
                Vector3 p = o + V(s * 7f, 0.09f, 11.5f - i * 7f);
                Prop("OfficeDesk", p, s * 90f); Prop("OfficeChair", p + V(s * 1.2f, 0, 0.1f), s * -80f); Prop("FilingCabinet", p + V(s * 3.8f, 0, 2.2f), s * -90f); Prop(i == 1 ? "WaterCooler" : "SmallPlant", p + V(s * -3.4f, 0, -2.6f), 0f);
                Lamp(p + V(0, 3.6f, 0), new Color(0.95f, 0.97f, 1f), 9f, 1.4f);
            }
            for (int i = 0; i < 4; i++) { Prop("ServerRack", o + V(-9.6f + i * 1.3f, 0.09f, -13.6f), 0f); Prop("PalletRack", o + V(9.6f, 0.09f, -7.5f - i * 2f), 270f); }
            Prop("DeskGantry", o + V(0, 0.09f, -10f), 0f); Prop("PcTower", o + V(3f, 0.09f, -13f), 0f);
            Lamp(o + V(0, 4f, -10f), new Color(0.85f, 0.92f, 1f), 14f, 1.6f); Lamp(o + V(0, 4f, 9f), new Color(0.95f, 0.97f, 1f), 11f, 1.4f);
            Hideouts.Add(new Den { Name = "PBI", Kind = 3, At = o, Reach = 24f, Posts = new[] { o + V(-3f, 0.1f, 17f), o + V(3f, 0.1f, 17f), o + V(0, 0.1f, 4f), o + V(0, 0.1f, -4f), o + V(-5f, 0.1f, -10f), o + V(5f, 0.1f, -10f) } });
            int den = Hideouts.Count - 1;
            for (int i = 0; i < 3; i++) Riches.Add(new Loot { What = "cash", At = o + V(7.6f, 0.12f, -8.4f - i * 1.8f), Den = den });
            Home(false, -120f, 48f, 0f, 24); Home(true, -140f, 42f, 0f, 25); Home(false, -206f, 40f, 30f, 26); Home(false, -150f, -62f, 0f, 27); Home(true, -176f, -64f, 0f, 28);
            Shopfront("CORNER BANANA", Goods.Food, -128f, -54f, 0f, "HatBeanie", "", "HiVis", V(-128f, 0, -46f)); Pin("food", "Corner Banana", -128f, -47f);
            Prop("Windmill", G(-238f, 52f), 200f); Built(-238f, 52f, 7f); Prop("WaterTowerLow", G(-250f, -20f), 0f); Built(-250f, -20f, 6f);
            Leave(SpawnItem.Jeep, G(-140f, 53f, 0.1f), 90f); Leave(SpawnItem.Quad, G(-206f, -40f, 0.1f), 30f);
            Lamps(4, 12, 16);
            Spot("bureau", -172f, 37f); Spot("bureauin", -172f, 5f, 0.15f); Spot("bureaufiles", -172f, 6f, 0.15f); Spot("westwoods", -240f, 14f);
        }

        /// <summary>East on the second island: the woods with the empty house, and what the army hides.</summary>
        void Woods()
        {
            Vector3 o = G(122f, 384f, 0.01f);
            Prop("Facility", o, 180f); Built(122f, 384f, 26f); Pin("army", "The facility. KEEP OUT", 122f, 356f);
            Sign("FACILITY 9", o + V(0, 3.9f, -20.36f), 180f, 0.7f, new Color(1f, 0.85f, 0.2f));
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 })
            {
                Vector3 p = o + V(s * 8f, 0.09f, -16.5f + i * 7f);
                Lamp(p + V(0, 4f, 0), i == 3 ? new Color(0.5f, 1f, 0.8f) : new Color(0.95f, 0.97f, 1f), 9f, 1.4f);
                if (i == 0) { for (int k = 0; k < 2; k++) Prop("BunkBed", p + V(s * 3.6f, 0, -1.6f + k * 2.6f), s * -90f); Prop("Lockers", p + V(0, 0, 3f), 180f); }
                else if (i == 1) { for (int k = 0; k < 3; k++) Prop("GunRack", p + V(s * 4.6f, 0, -2f + k * 1.9f), s * -90f); Prop("SupplyCrate", p, 15f); }
                else if (i == 2) { Prop("LabBench", p + V(s * 1f, 0, 0), 90f); Prop("CryoTank", p + V(s * 4f, 0, 2f), 0f); Prop("Microscope", p + V(s * 1f, 0.95f, 0.4f), 0f); }
                else { Prop("ServerRack", p + V(s * 3.6f, 0, 1.6f), s * -90f); Prop("ServerRack", p + V(s * 3.6f, 0, 0.3f), s * -90f); Prop("ControlDesk", p, s * 90f); }
            }
            for (int i = 0; i < 4; i++) Lamp(o + V(0, 3.6f, -16f + i * 7f), new Color(0.95f, 0.97f, 1f), 9f, 1.6f);
            Prop("Ufo", o + V(0, 0.4f, 14f), 0f, false).transform.localScale = Vector3.one * 0.8f; Lamp(o + V(0, 4.2f, 13f), new Color(0.4f, 1f, 0.7f), 16f, 1.9f);
            Prop("MissileTruck", G(104f, 352f, 0.06f), 90f); Leave(SpawnItem.Jeep, G(140f, 352f, 0.12f), 270f); Prop("WatchTower", G(98f, 356f), 180f); Prop("WatchTower", G(146f, 356f), 180f); Prop("RadarDish", G(152f, 372f), 200f);
            Hideouts.Add(new Den { Name = "FACILITY 9", Kind = 3, At = o + V(0, 0, -8f), Reach = 30f, Posts = new[] { o + V(-4f, 0.1f, -24f), o + V(4f, 0.1f, -24f), o + V(0, 0.1f, -10f), o + V(0, 0.1f, 2f), o + V(-6f, 0.1f, 11f), o + V(6f, 0.1f, 11f) } });
            int den = Hideouts.Count - 1;
            for (int i = 0; i < 4; i++) Riches.Add(new Loot { What = i < 2 ? "gold" : "cash", At = o + V(-9f + i * 6f, 0.12f, 17f), Den = den });
            // The empty house in the woods, and the camp round it
            Vector3 h = G(158f, 306f, 0.01f);
            Prop("LogCabin", h, 270f); Built(158f, 306f, 10f); Prop("CampFire", h + V(-9f, 0, 2f), 0f); Pin("fire", "Empty house in the woods", 149f, 306f);
            WorkPlace(h + Quaternion.Euler(0, 270f, 0) * V(1.9f, 0.16f, -3.28f), 270f, HomePc.Kind.Dirty, new Color(0.42f, 0.31f, 0.2f)); Prop("KitCrate", h + Quaternion.Euler(0, 270f, 0) * V(-3f, 0.16f, -2.6f), 250f); Prop("BedSingle", h + Quaternion.Euler(0, 270f, 0) * V(3.4f, 0.16f, 1.2f), 270f);
            foreach (int s in new[] { -1, 1 }) { Prop("Tent", G(150f, 306f + s * 10f), 270f - s * 30f); Prop("LogPile", G(146f, 306f + s * 5f), s * 20f); }
            Lamp(h + V(0, 2.4f, 0), new Color(1f, 0.7f, 0.4f), 8f, 1.3f); Lamp(h + V(-9f, 1f, 2f), new Color(1f, 0.55f, 0.25f), 9f, 1.5f);
            Shopfront("THE LAST SHOP", Goods.Food, 84f, 296f, 0f, "HatBucket", "", "Dungarees", V(84f, 0, 304f)); Pin("food", "The Last Shop", 84f, 303f);
            Spot("camp", 146f, 306f); Spot("woodhouse", 150f, 304f); Spot("facility", 122f, 356f); Spot("facilityin", 122f, 380f, 0.15f); Spot("facilitylab", 122f, 396f, 0.15f); Spot("washup", 205f, 352f); Spot("lastshop", 84f, 304f); Spot("fishing", 150f, 278f);
            Spot("lookout", 78f, 372f);
        }

        /// <summary>The third island: a villa, a bank, a club, supercars and a runway. Everything costs too much.</summary>
        void Rich()
        {
            Vector3 v = G(-230f, 321f, 0.01f);
            Prop("Villa", v, 0f); Built(-230f, 325f, 17f); Pin("home", "The villa", -230f, 344f);
            Prop("KitSofa", v + V(8f, 0.1f, 1f), 90f); Prop("CoffeeTable", v + V(6.4f, 0.1f, 1f), 90f); Prop("KitTelly", v + V(4.9f, 0.1f, 1f), 270f); Prop("PoolTable", v + V(-1f, 0.1f, 1.5f), 0f); Prop("Piano", v + V(-8f, 0.1f, 2f), 60f);
            Prop("BarFront", v + V(1.5f, 0.1f, -4.2f), 0f); Prop("KitPlant", v + V(10f, 0.1f, 5f), 0f); Prop("Bed", v + V(-6.6f, 3.92f, -3f), 90f); Prop("KitWingChair", v + V(2.4f, 3.92f, -0.4f), 200f); Prop("TrophyCase", v + V(4f, 3.92f, -4.4f), 0f);
            WorkPlace(v + V(-8.3f, 0.1f, -5.8f), 0f, HomePc.Kind.Gaming, new Color(0.47f, 0.28f, 0.17f)); Prop("OfficeChair", v + V(-9.3f, 0.1f, -4.2f), 30f);
            foreach (float x in new[] { -7f, 0f, 7f }) { Lamp(v + V(x, 3f, 0), new Color(1f, 0.88f, 0.7f), 11f, 1.5f); Lamp(v + V(x * 0.8f, 6.2f, -1f), new Color(1f, 0.88f, 0.7f), 9f, 1.3f); }
            for (int i = 0; i < 4; i++) { Prop("DeckChair", v + V(-6f + i * 4f, 0.08f, 17.6f), 180f); if (i % 2 == 0) Prop("Parasol", v + V(-4.6f + i * 4f, 0.08f, 17.6f), 0f); }
            Leave(SpawnItem.Supercar, G(-212f, 330f, 0.12f), 180f); Leave(SpawnItem.Supercar, G(-216f, 330f, 0.12f), 180f);
            Vector3 b = G(-272f, 368f, 0.01f);
            Prop("IsleBank", b, 200f); Built(-272f, 368f, 10f); Sign("PARADISE BANK", b + Quaternion.Euler(0, 200f, 0) * V(0, 4.42f, 8.26f), 200f, 0.62f, new Color(1f, 0.85f, 0.3f)); Pin("bank", "Paradise Bank", -275f, 356f);
            Lamp(b + V(0, 3f, 0), new Color(1f, 0.9f, 0.7f), 13f, 1.5f);
            Shopfront("GOLDEN WHEELS", Goods.Rides, -190f, 366f, 200f, "HatCrown", "FaceMonocle", "SuitWhite", V(-196f, 0, 354f), 20f); Pin("car", "Golden Wheels", -192f, 357f);
            Shopfront("CLUB BANANAS", Goods.Food, -230f, 366f, 180f, "HatHalo", "FaceStars", "SuitRed", V(-230f, 0, 356f)); Pin("music", "Club Bananas", -230f, 357f);
            Vector3 c = G(-230f, 366f, 0.03f);
            Prop("DiscoBall", c + V(-1f, 3.4f, 1f), 0f, false); Prop("SpeakerStack", c + V(3.6f, 0, 2.6f), 200f); Prop("SpeakerStack", c + V(-3.9f, 0, -3f), 90f); foreach (int s in new[] { -1, 1 }) Lamp(c + V(s * 2f, 2.6f, 1f), s < 0 ? new Color(1f, 0.2f, 0.7f) : new Color(0.2f, 0.7f, 1f), 9f, 2f);
            var m = new Mason(Geo, "RichRunway", V(0, 0, 0), 0f) { Grime = 0.1f };
            m.Box("Tarmac", -264f, -0.4f, 275f, -196f, 0.09f, 285f);
            for (int i = 0; i < 10; i++) m.Quad("LineWhite", V(-260f + i * 6.4f, 0.1f, 280.2f), V(-257f + i * 6.4f, 0.1f, 280.2f), V(-257f + i * 6.4f, 0.1f, 279.8f), V(-260f + i * 6.4f, 0.1f, 279.8f), false);
            m.Done();
            for (int i = 0; i < 4; i++) _built.Add(V(-258f + i * 18f, 11f, 280f));
            Leave(SpawnItem.Plane, V(-204f, 0.2f, 280f), 270f); Moor(SpawnItem.Speedboat, -146f, 336f, 90f); Pin("plane", "Private runway", -230f, 282f);
            Lamps(6, 6, 12);
            Spot("villa", -230f, 346f); Spot("bank3", -274f, 356f); Spot("bank3in", -272f, 367f, 0.42f); Spot("runway3", -230f, 281f); Spot("boat3", -166f, 334f);
        }

        /// <summary>The gang's first place, across from the junkyard: a warehouse with everything you'd steal first.</summary>
        void Warehouse()
        {
            Vector3 o = G(12f, 25f, 0.01f);
            var q = Quaternion.Euler(0, 180f, 0);
            System.Func<float, float, float, Vector3> at = (x, y, z) => o + q * V(x, y + 0.04f, z);
            Prop("Warehouse", o, 180f); Built(12f, 25f, 10f); Pin("home", "The warehouse", 12f, 25f);
            WorkPlace(at(-4.2f, 0f, -5.3f), 180f, HomePc.Kind.Office, new Color(0.55f, 0.42f, 0.28f)); Prop("OfficeChair", at(-5.5f, 0, -3.6f), 160f);
            Prop("FilingCabinet", at(-6.4f, 0, -5f), 180f); Prop("KitBoombox", at(-6.4f, 1.32f, -5f), 190f, false);
            Prop("HomeSofa", at(5.9f, 0, -1.6f), 90f); Prop("CoffeeTable", at(4.4f, 0, -1.6f), 90f); Prop("KitSmallTelly", at(2.6f, 0, -1.6f), 270f);
            for (int i = 0; i < 3; i++) Prop("PantryShelf", at(0.2f + i * 1.7f, 0, -5.1f), 180f);
            Prop("KitPallet", at(-5.4f, 0, 2.6f), 100f); Prop("SupplyCrate", at(-5.6f, 0, 4.2f), 20f); Prop("KitBarrel", at(-6.3f, 0, 1f), 0f); Prop("KitTyre", at(6.3f, 0, 2.6f), 0f); Prop("KitTyre", at(6.2f, 0.2f, 2.5f), 40f, false);
            foreach (float x in new[] { -3.6f, 3.6f }) Lamp(at(x, 3.7f, -1f), new Color(1f, 0.86f, 0.62f), 10f, 1.7f);
            Lamp(o + q * V(3.2f, 3.6f, 6.3f), new Color(1f, 0.8f, 0.5f), 7f, 1.2f);
        }

        void More()
        {
            Spots.Clear();
            South(); West(); Woods(); Rich(); Warehouse();
            Spot("town", 0f, -50f); Spot("hideout", 12f, 23.4f, 0.15f); Spot("junkyard", -16f, 26f); Spot("junkyardin", -16f, 13f, 0.15f); Spot("docks", 200f, 10f); Spot("docksin", 209f, 10f, 0.15f); Spot("gunshop", 110f, -44f); Spot("bank", 134f, -45f); Spot("bankin", 134f, -55f, 0.45f);
            Spot("carnival", 150f, 6f); Spot("bigtop", 124f, 4f); Spot("fence", 30f, -82f); Spot("camping", 56f, 70f); Spot("farm", 62f, 4f); Spot("dealer", 160f, -47f); Spot("lighthouse", 80f, -54f); Spot("airport", -86f, 10f);
            Spot("village", 10f, 278f); Spot("airport2", -37f, 351f); Spot("base", 32f, 306f); Spot("basein", 34f, 326f); Spot("cafe", 22f, 277f); Spot("flat", 10f, 275f); Spot("smugglers", 52f, 283f); Spot("guns2", -2f, 276f); Spot("fence2", -28f, 268f); Spot("beach2", -4f, 402f);
        }
    }
}
