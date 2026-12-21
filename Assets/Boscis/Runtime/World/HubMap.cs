using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The Hub where you start: a plaza with the computer (name, colour, room codes), the shop, the mode and
    /// story boards, settings/about, the lab (keypad door 888213: mod menu + VIP badge) and the mine cave.
    /// </summary>
    public class HubMap : GameMap
    {
        protected override void BuildGeometry()
        {
            Id = "hub";
            AllowPickaxe = true;
            Box("Grass", new Vector3(-80, -0.4f, -90), new Vector3(80, -0.2f, 80), "Grass");
            Box("Plaza", new Vector3(-20, -0.2f, -20), new Vector3(20, 0f, 20), "HubFloor");
            Deco("PlazaRing", new Vector3(0, 0.005f, 0), new Vector3(8f, 0.01f, 8f), "Trim");
            Deco("PlazaInner", new Vector3(0, 0.008f, 0), new Vector3(7.6f, 0.01f, 7.6f), "HubFloor");
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var at = new Vector3(Mathf.Cos(a) * 27f, -0.2f, Mathf.Sin(a) * 27f + 3f);
                if (at.z < -19f) continue; // no trees growing into the hill in front of the mine
                Prop("Tree", at, i * 47, true);
            }
            Prop("Bench", new Vector3(-5, 0, -12), 0, true);
            Prop("Bench", new Vector3(5, 0, -12), 0, true);
            Prop("LampPost", new Vector3(-8, 0, -8), 135, true);
            Prop("LampPost", new Vector3(8, 0, -8), -135, true);
            Prop("LampPost", new Vector3(-8, 0, 8), 45, true);
            Prop("LampPost", new Vector3(8, 0, 8), -45, true);
            // Climbing toys in the middle (it's a monkey game)
            Box("ClimbBlockA", new Vector3(-1.5f, 0, -1.5f), new Vector3(1.5f, 1.2f, 1.5f), "Wood");
            Box("ClimbBlockB", new Vector3(-0.8f, 1.2f, -0.8f), new Vector3(0.8f, 2.6f, 0.8f), "Wood");
            Box("Bar", new Vector3(-4f, 2.4f, 3.95f), new Vector3(4f, 2.5f, 4.05f), "Metal", false);
            Box("BarPostL", new Vector3(-4.05f, 0, 3.95f), new Vector3(-3.95f, 2.4f, 4.05f), "Metal", false);
            Box("BarPostR", new Vector3(3.95f, 0, 3.95f), new Vector3(4.05f, 2.4f, 4.05f), "Metal", false);

            Spawn = new Pose(new Vector3(0, 0, -7f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(-6, 0, 2), new Vector3(6, 0, 4), new Vector3(-10, 0, -4), new Vector3(9, 0, -6), new Vector3(0, 0, 9), new Vector3(-3, 0, -15) });
            MonsterSpawns.Add(new Vector3(0, 0, 10));

            // Board spots (front = +Z of the pose)
            BoardSpots["modes"] = new Pose(new Vector3(-4.6f, 2.2f, 15.5f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["maps"] = new Pose(new Vector3(-0.6f, 2.2f, 15.5f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["play"] = new Pose(new Vector3(3.2f, 2.2f, 15.5f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["story"] = new Pose(new Vector3(7.4f, 2.2f, 15.5f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["monsters"] = new Pose(new Vector3(-8.9f, 2.2f, 15.5f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["quests"] = new Pose(new Vector3(-15.5f, 2.1f, 8f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["abilities"] = new Pose(new Vector3(-15.5f, 2.1f, 12.6f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["settings"] = new Pose(new Vector3(-15.5f, 2.0f, -10f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["computer"] = new Pose(new Vector3(-15.2f, 0, 2f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["shop"] = new Pose(new Vector3(19.8f, 2.1f, -4f), Quaternion.Euler(0, -90f, 0));
            Box("BoardWall", new Vector3(-11f, 0, 15.6f), new Vector3(9.8f, 4f, 16.0f), "Brick", false);
            Box("BoardWallTop", new Vector3(-11.2f, 4f, 15.5f), new Vector3(10f, 4.25f, 16.1f), "Trim", false);
            Box("QuestWall", new Vector3(-16f, 0, 5.6f), new Vector3(-15.6f, 3.8f, 15f), "Brick", false);
            Box("QuestWallTop", new Vector3(-16.1f, 3.8f, 5.4f), new Vector3(-15.5f, 4.05f, 15.2f), "Trim", false);
            Box("SettingsWall", new Vector3(-16f, 0, -12.5f), new Vector3(-15.6f, 3.5f, -7.5f), "Brick", false);

            ShopBuilding();
            LabBuilding();
            MineCave();
        }

        void ShopBuilding()
        {
            // Open-fronted shop on the east side, facing the plaza.
            float x0 = 14f, x1 = 20f, z0 = -9f, z1 = 1f, h = 4f;
            Box("ShopFloor", new Vector3(x0, 0f, z0), new Vector3(x1, 0.06f, z1), "Wood");
            WallZ("ShopBack", x1, z0, z1, h, "HouseB");
            WallX("ShopSideS", z0, x0, x1, h, "HouseB");
            WallX("ShopSideN", z1, x0, x1, h, "HouseB");
            Box("ShopRoof", new Vector3(x0 - 1f, h, z0 - 0.5f), new Vector3(x1 + 0.3f, h + 0.3f, z1 + 0.5f), "Red");
            for (int i = 0; i < 6; i++)
                Deco("Awning", new Vector3(x0 - 0.6f, h - 0.15f, z0 + 0.8f + i * 1.7f), new Vector3(1.2f, 0.3f, 0.85f), i % 2 == 0 ? "Red" : "PaintWhite");
            Box("Counter", new Vector3(x0 + 0.5f, 0, -8f), new Vector3(x0 + 1.3f, 1.05f, 0f), "Wood");
            Deco("ShopSign", new Vector3(x0 - 0.2f, h + 0.7f, -4f), new Vector3(0.1f, 0.8f, 4f), "Yellow");
            // A mirror on the inside of the north wall, so you can see your monkey with its hat and glasses on.
            Mirror.Create(Dynamic, new Vector3(17.6f, 1.6f, z1 - 0.18f), new Vector2(2.4f, 2.6f), 180f);
        }

        void LabBuilding()
        {
            // Sealed lab in the north-east; its door (on the west wall, facing the plaza) needs the keypad code.
            float x0 = 14f, x1 = 26f, z0 = 8f, z1 = 22f, h = 4.2f;
            Box("LabFloor", new Vector3(x0, 0f, z0), new Vector3(x1, 0.06f, z1), "LabFloor");
            WallZ("LabWest", x0, z0, z1, h, "LabWall", new Vector3(15f, 1.6f, 2.5f));
            WallZ("LabEast", x1, z0, z1, h, "LabWall");
            WallX("LabSouth", z0, x0, x1, h, "LabWall");
            WallX("LabNorth", z1, x0, x1, h, "LabWall");
            NoNav(Box("LabRoof", new Vector3(x0 - 0.3f, h, z0 - 0.3f), new Vector3(x1 + 0.3f, h + 0.35f, z1 + 0.3f), "Metal"));
            Deco("LabStripe", new Vector3(x0 - 0.17f, 3.4f, 15f), new Vector3(0.04f, 0.25f, 14f), "Glow");
            Deco("LabSign", new Vector3(x0 - 0.18f, 3.0f, 15f), new Vector3(0.05f, 0.5f, 2.6f), "Black");
            for (int i = 0; i < 3; i++)
                LightPanel(new Vector3(20f, h - 0.05f, 10f + i * 5f), new Vector3(2f, 0.05f, 0.5f), new Color(0.8f, 0.95f, 1f), i == 1, 10f, 1.1f);
            // Lab furniture
            Box("LabBench", new Vector3(22f, 0, 9f), new Vector3(25.5f, 0.95f, 10.2f), "Metal");
            Box("LabBench2", new Vector3(22f, 0, 19.8f), new Vector3(25.5f, 0.95f, 21f), "Metal");
            Box("Tank", new Vector3(24.5f, 0, 13.5f), new Vector3(25.7f, 2.6f, 16.5f), "Glass");
            Deco("TankGlow", new Vector3(25.1f, 1.3f, 15f), new Vector3(0.9f, 2.3f, 2.6f), "Glow");
            Box("Pedestal", new Vector3(19.4f, 0, 14.4f), new Vector3(20.6f, 1.0f, 15.6f), "Gold");
            BoardSpots["mods"] = new Pose(new Vector3(25.8f, 2.2f, 11.5f), Quaternion.Euler(0, -90f, 0));
            BoardSpots["vip"] = new Pose(new Vector3(20f, 1.6f, 21.8f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["keypad"] = new Pose(new Vector3(x0 - 0.16f, 1.4f, 17.3f), Quaternion.Euler(0, -90f, 0));
            BoardSpots["labdoor"] = new Pose(new Vector3(x0, 1.25f, 15f), Quaternion.Euler(0, -90f, 0));
        }

        /// <summary>Rail points for the mine cart: station -> end of the cave -> into the dark tunnel.</summary>
        public Vector3[] Track { get; private set; }
        public readonly System.Collections.Generic.List<Vector3> OreSpots = new System.Collections.Generic.List<Vector3>();

        void MineCave()
        {
            // Hollow cave dug into a hill south of the plaza.
            // (Everything here is lit by its lanterns: the hill keeps the sun out.)
            float cx0 = -16f, cx1 = 16f, cz0 = -62f, cz1 = -28f, ch = 7f;
            Box("CaveFloor", new Vector3(cx0, -0.2f, cz0), new Vector3(cx1, 0f, -20f), "Dirt");
            NoNav(Box("CaveCeiling", new Vector3(cx0, ch, cz0), new Vector3(cx1, ch + 0.6f, cz1), "CaveRock"));
            WallZ("CaveWallW", cx0, cz0, cz1, ch, "CaveRock");
            WallZ("CaveWallE", cx1, cz0, cz1, ch, "CaveRock");
            WallX("CaveWallS", cz0, cx0, cx1, ch, "CaveRock", new Vector3(-9f, 2.6f, 2.8f));
            WallX("CaveWallN", cz1, cx0, cx1, ch, "CaveRock", new Vector3(0f, 4.4f, 3.6f));
            // Entrance tunnel
            Box("TunnelW", new Vector3(-2.5f, 0, -28f), new Vector3(-2.2f, 3.6f, -23.5f), "CaveRock", false);
            Box("TunnelE", new Vector3(2.2f, 0, -28f), new Vector3(2.5f, 3.6f, -23.5f), "CaveRock", false);
            NoNav(Box("TunnelRoof", new Vector3(-2.5f, 3.6f, -28f), new Vector3(2.5f, 4.0f, -23.5f), "CaveRock"));
            // The hill: rocky lumps sitting ON TOP of the cave roof (y >= 7.6) so nothing covers the entrance or pokes
            // into the cave. The front of the hill is two solid blocks either side of the entrance tunnel.
            float top = ch + 0.6f;
            Box("HillFrontW", new Vector3(-20.1f, 0f, -27.85f), new Vector3(-2.5f, top, -24.1f), "Rock", false);
            Box("HillFrontE", new Vector3(2.5f, 0f, -27.85f), new Vector3(20.1f, top, -24.1f), "Rock", false);
            Box("HillFrontTop", new Vector3(-2.5f, 4.0f, -27.85f), new Vector3(2.5f, top, -24.1f), "Rock", false);
            Box("HillTop", new Vector3(-20.1f, top, -63f), new Vector3(20.1f, top + 3.4f, -24.1f), "Rock", false);
            Box("HillB", new Vector3(-17f, top + 3.4f, -58f), new Vector3(-2f, top + 7f, -38f), "Rock", false);
            Box("HillC", new Vector3(3f, top + 3.4f, -50f), new Vector3(16f, top + 5.5f, -32f), "CaveRock", false);
            Deco("HillGrass", new Vector3(0, top + 3.42f, -43.5f), new Vector3(39.6f, 0.04f, 38.4f), "Grass");
            Deco("HillGrassB", new Vector3(-9.5f, top + 7.02f, -48f), new Vector3(14.6f, 0.04f, 19.6f), "Grass");
            // Boulders break up the straight edges, so it reads as a hill instead of a big box
            var lumps = new System.Random(8);
            for (int i = 0; i < 9; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (4.6f + i * 1.9f);
                    Solid("Boulder", new Vector3(x, -0.2f, -23.9f), lumps.Next(360), 1.7f + (float)lumps.NextDouble() * 1.8f);
                    Solid("Boulder", new Vector3(x - side * 1.2f, 3.2f + (float)lumps.NextDouble() * 2.5f, -24.6f), lumps.Next(360), 2f + (float)lumps.NextDouble() * 1.4f);
                }
            for (int i = 0; i < 12; i++) Solid("Boulder", new Vector3(-19.5f + i * 3.5f, top + 1.6f, -24.8f), lumps.Next(360), 2.6f + (float)lumps.NextDouble() * 1.6f);
            // Side walls of the hill, so the cave's sides look like hillside rather than thin walls
            Box("HillSideW", new Vector3(-20.1f, 0f, -63f), new Vector3(-16.15f, top, -27.85f), "Rock", false);
            Box("HillSideE", new Vector3(16.15f, 0f, -63f), new Vector3(20.1f, top, -27.85f), "Rock", false);
            // Entrance frame and sign
            Deco("Beam", new Vector3(-2.2f, 1.8f, -23.4f), new Vector3(0.35f, 3.6f, 0.35f), "Wood");
            Deco("Beam", new Vector3(2.2f, 1.8f, -23.4f), new Vector3(0.35f, 3.6f, 0.35f), "Wood");
            Deco("Beam", new Vector3(0, 3.7f, -23.4f), new Vector3(4.8f, 0.35f, 0.35f), "Wood");
            BoardSpots["minesign"] = new Pose(new Vector3(0, 5.0f, -23.2f), Quaternion.identity);
            BoardSpots["minestats"] = new Pose(new Vector3(-5f, 2.2f, -28.2f), Quaternion.Euler(0, 180f, 0));
            // Support beams inside
            for (float z = -32f; z > -60f; z -= 7f)
                foreach (float x in new[] { -15.5f, 15.5f })
                    Deco("CaveBeam", new Vector3(x, ch / 2, z), new Vector3(0.4f, ch, 0.4f), "Wood");
            // Rails (two steel lines and sleepers) along x = -9 and into the dark tunnel
            float rx = -9f;
            Deco("RailL", new Vector3(rx - 0.47f, 0.06f, -50f), new Vector3(0.08f, 0.12f, 42f), "Rail");
            Deco("RailR", new Vector3(rx + 0.47f, 0.06f, -50f), new Vector3(0.08f, 0.12f, 42f), "Rail");
            for (float z = -30f; z > -71f; z -= 1.2f)
                Deco("Sleeper", new Vector3(rx, 0.03f, z), new Vector3(1.5f, 0.06f, 0.25f), "Wood");
            // The dark tunnel the cart rolls into
            Box("DarkW", new Vector3(rx - 1.6f, 0, -73f), new Vector3(rx - 1.3f, 3f, -62f), "CaveRock", false);
            Box("DarkE", new Vector3(rx + 1.3f, 0, -73f), new Vector3(rx + 1.6f, 3f, -62f), "CaveRock", false);
            NoNav(Box("DarkRoof", new Vector3(rx - 1.6f, 3f, -73f), new Vector3(rx + 1.6f, 3.3f, -62f), "CaveRock"));
            Box("DarkEnd", new Vector3(rx - 1.6f, 0, -73.3f), new Vector3(rx + 1.6f, 3f, -73f), "CaveRock", false);
            Deco("Black1", new Vector3(rx, 1.5f, -67.5f), new Vector3(2.5f, 2.9f, 9.8f), "Darkness");
            Track = new[] { new Vector3(rx, 0f, -31f), new Vector3(rx, 0f, -58f), new Vector3(rx, 0f, -71f) };
            // Lanterns
            for (int i = 0; i < 3; i++)
                LightPanel(new Vector3(-15.3f + i * 15.3f, 4.5f, -45f + (i - 1) * 8f), new Vector3(0.3f, 0.4f, 0.3f), new Color(1f, 0.75f, 0.4f), i != 1, 16f, 1.4f);
            Deco("Lantern", new Vector3(0, 3.3f, -27.8f), new Vector3(0.3f, 0.4f, 0.3f), "Light");
            // Where ore rocks grow (avoid the rails at x = -9)
            float[,] spots = { { -13, -36 }, { -4, -33 }, { 5, -35 }, { 12, -33 }, { -13, -48 }, { -3, -44 }, { 6, -47 }, { 13, -45 },
                               { -12, -58 }, { -2, -55 }, { 7, -58 }, { 13, -56 } };
            for (int i = 0; i < spots.GetLength(0); i++) OreSpots.Add(new Vector3(spots[i, 0], 0f, spots[i, 1]));
        }

        protected override void AfterBuild()
        {
            var mine = Dynamic.gameObject.AddComponent<Mine>();
            mine.Init(this);
        }
    }
}
