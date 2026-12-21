using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The School (story level 1): entrance hall, a locker hallway with four classrooms, a principal's office,
    /// and a tall gym with bleachers, ropes, rafters and a climbing wall. Front yard with trees outside the windows.
    /// </summary>
    public class SchoolMap : GameMap
    {
        const float W = 14f, Lobby0 = -30f, Hall0 = -20f, Hall1 = 20f, Gym1 = 42f;
        const float RoomH = 4f, LobbyH = 5f, GymH = 10f, HallHalf = 3f;

        protected override void BuildGeometry()
        {
            Id = "school";
            Indoors = true;
            Centre = new Vector3(0, 0, 8f);
            HillSpots.AddRange(new[] { new Vector3(4f, 0, 31f), new Vector3(0, 0, 0), new Vector3(0, 0, -25f), new Vector3(-8.5f, 0, 3f), new Vector3(8.5f, 0, -3f) });
            Shell();
            Lobby();
            Hallway();
            Classroom(-W, -HallHalf, Hall0, 0f, 0);
            Classroom(-W, -HallHalf, 0f, Hall1, 1);
            Classroom(HallHalf, W, Hall0, 0f, 2);
            Classroom(HallHalf, W, 0f, Hall1, 3);
            Gym();
            Outside();

            Spawn = new Pose(new Vector3(0, 0, -26f), Quaternion.Euler(0, 0f, 0));
            Exit = new Pose(new Vector3(0, 0, Lobby0 + 0.6f), Quaternion.identity); // the front doors
            foreach (var p in new[]
                     {
                         new Vector3(0, 0, -15), new Vector3(0, 0, 5), new Vector3(-8, 0, -6), new Vector3(8, 0, -14),
                         new Vector3(-9, 0, 12), new Vector3(9, 0, 7), new Vector3(-6, 0, 30), new Vector3(6, 0, 34),
                         new Vector3(0, 0, 15), new Vector3(-10, 0, -16),
                     })
                RunnerSpawns.Add(p);
            MonsterSpawns.Add(new Vector3(0, 0, 36));
            MonsterSpawns.Add(new Vector3(8, 0, 10));
            // Homework pages and the key: classrooms, gym bleachers, principal's office.
            ItemSpots.AddRange(new[]
            {
                new Vector3(-8.5f, 0.85f, -2.5f), new Vector3(8.5f, 0.85f, 17.5f), new Vector3(-12f, 2.6f, 30f),
                new Vector3(10.5f, 0.15f, 33f), new Vector3(-9f, 0.85f, 17.5f), new Vector3(11f, 0.9f, -23.75f),
            });
        }

        void Shell()
        {
            Box("Floor", new Vector3(-W, -0.2f, Lobby0), new Vector3(W, 0f, Hall1), "Floor");
            Box("GymFloor", new Vector3(-W, -0.2f, Hall1), new Vector3(W, 0f, Gym1), "GymFloor");
            WallZ("OuterWest", -W, Lobby0, Gym1, GymH, "Wall");
            WallZ("OuterEast", W, Lobby0, Gym1, GymH, "Wall");
            WallX("OuterSouth", Lobby0, -W, W, GymH, "Wall");
            WallX("OuterNorth", Gym1, -W, W, GymH, "Wall");
            NoNav(Box("Roof", new Vector3(-W, GymH, Lobby0), new Vector3(W, GymH + 0.3f, Gym1), "Roof"));
            NoNav(Box("LobbyCeiling", new Vector3(-W, LobbyH, Lobby0), new Vector3(W, LobbyH + 0.2f, Hall0), "Ceiling"));
            NoNav(Box("RoomCeiling", new Vector3(-W, RoomH, Hall0), new Vector3(W, RoomH + 0.2f, Hall1), "Ceiling"));
            // Brick outside skin
            Deco("BrickW", new Vector3(-W - 0.2f, GymH / 2, (Lobby0 + Gym1) / 2), new Vector3(0.1f, GymH, Gym1 - Lobby0 + 0.6f), "Brick");
            Deco("BrickE", new Vector3(W + 0.2f, GymH / 2, (Lobby0 + Gym1) / 2), new Vector3(0.1f, GymH, Gym1 - Lobby0 + 0.6f), "Brick");
            Deco("BrickS", new Vector3(0, GymH / 2, Lobby0 - 0.2f), new Vector3(2 * W + 0.6f, GymH, 0.1f), "Brick");
            Deco("BrickN", new Vector3(0, GymH / 2, Gym1 + 0.2f), new Vector3(2 * W + 0.6f, GymH, 0.1f), "Brick");

            // Windows (bright panels with frames) and skirting/trim strips.
            for (float z = Hall0 + 3; z < Hall1; z += 5f)
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * (W - 0.16f);
                    Deco("Window", new Vector3(x, 2.2f, z), new Vector3(0.02f, 1.4f, 2.2f), "Window");
                    Deco("WindowFrame", new Vector3(x - side * 0.01f, 2.2f, z), new Vector3(0.03f, 1.5f, 0.08f), "PaintWhite");
                    Deco("WindowSill", new Vector3(x - side * 0.05f, 1.45f, z), new Vector3(0.12f, 0.05f, 2.3f), "PaintWhite");
                }
            for (float z = Hall1 + 4; z < Gym1 - 2; z += 6f)
                foreach (int side in new[] { -1, 1 })
                    Deco("GymWindow", new Vector3(side * (W - 0.16f), 7.5f, z), new Vector3(0.02f, 1.6f, 3f), "Window");
            foreach (int side in new[] { -1, 1 })
            {
                Deco("Skirting", new Vector3(side * (W - 0.17f), 0.06f, (Lobby0 + Gym1) / 2), new Vector3(0.04f, 0.12f, Gym1 - Lobby0), "Trim");
                Deco("Stripe", new Vector3(side * (W - 0.17f), 1.1f, (Lobby0 + Hall1) / 2), new Vector3(0.03f, 0.1f, Hall1 - Lobby0), "Trim");
            }
        }

        void Lobby()
        {
            WallX("LobbyNorth", Hall0, -W, W, GymH, "Wall", new Vector3(0, 2 * HallHalf, 3.2f));
            // Front doors (the story exit)
            Deco("FrontDoorL", new Vector3(-0.8f, 1.25f, Lobby0 + 0.17f), new Vector3(1.5f, 2.5f, 0.06f), "Door");
            Deco("FrontDoorR", new Vector3(0.8f, 1.25f, Lobby0 + 0.17f), new Vector3(1.5f, 2.5f, 0.06f), "Door");
            Deco("ExitSign", new Vector3(0, 2.9f, Lobby0 + 0.2f), new Vector3(0.9f, 0.3f, 0.05f), "ButtonOn");
            Box("BenchW", new Vector3(-12.5f, 0, -27), new Vector3(-11.5f, 0.45f, -22), "Desk");
            Box("BenchE", new Vector3(11.5f, 0, -27), new Vector3(12.5f, 0.45f, -22), "Desk");
            Box("TrophyCase", new Vector3(-13.8f, 0, -21.5f), new Vector3(-12.6f, 2.2f, -20.2f), "Door");
            Deco("TrophyGlass", new Vector3(-12.58f, 1.3f, -20.85f), new Vector3(0.02f, 1.4f, 1.1f), "Glass");
            for (int i = 0; i < 3; i++) Prop("HatCrown", new Vector3(-13.2f, 1.0f + i * 0.5f, -20.85f), 0, false);
            Deco("Rug", new Vector3(0, 0.01f, -25), new Vector3(8, 0.02f, 5), "Trim");
            Prop("Tree", new Vector3(-6f, 0, -28.5f), 0, true);
            Prop("Tree", new Vector3(6f, 0, -28.5f), 90, true);
            LightPanel(new Vector3(0, LobbyH - 0.05f, -25f), new Vector3(3f, 0.05f, 1f), Color.white, true, 12f, 0.8f);

            // Principal's office (key spot) in the south-east corner
            WallX("OfficeN", -21.5f, 8f, W, LobbyH, "Wall", new Vector3(9.5f, 1.2f, 2.4f));
            WallZ("OfficeW", 8f, Lobby0, -21.5f, LobbyH, "Wall");
            Box("OfficeDesk", new Vector3(9.5f, 0, -24.2f), new Vector3(12.5f, 0.85f, -23.3f), "Door");
            Deco("OfficeRug", new Vector3(11f, 0.01f, -26f), new Vector3(4f, 0.02f, 3f), "Red");
            Box("FilingCabinet", new Vector3(12.8f, 0, -29.5f), new Vector3(13.7f, 1.4f, -28.6f), "Metal");
        }

        void Hallway()
        {
            var doorW = new[] { new Vector3(-10, 2, 2.6f), new Vector3(10, 2, 2.6f) };
            WallZ("HallWestWall", -HallHalf, Hall0, Hall1, RoomH, "Wall", doorW);
            WallZ("HallEastWall", HallHalf, Hall0, Hall1, RoomH, "Wall", doorW);

            float[][] runs = { new[] { -19.5f, -12f }, new[] { -8f, 8f }, new[] { 12f, 19.5f } };
            foreach (var r in runs)
                foreach (int side in new[] { -1, 1 })
                {
                    float x0 = side < 0 ? -HallHalf + 0.15f : HallHalf - 0.6f;
                    float x1 = x0 + 0.45f;
                    Box("Lockers", new Vector3(x0, 0, r[0]), new Vector3(x1, 2f, r[1]), "Locker");
                    float face = side < 0 ? x1 + 0.006f : x0 - 0.006f;
                    for (float z = r[0] + 0.5f; z < r[1]; z += 0.5f)
                    {
                        Deco("LockerLine", new Vector3(face, 1f, z), new Vector3(0.012f, 1.9f, 0.025f), "Black");
                        Deco("LockerVent", new Vector3(face, 1.7f, z - 0.25f), new Vector3(0.012f, 0.12f, 0.25f), "Black");
                    }
                }
            for (float z = Hall0 + 4; z < Hall1; z += 8f)
                LightPanel(new Vector3(0, RoomH - 0.05f, z), new Vector3(1.2f, 0.05f, 0.4f), Color.white);
            // Posters and a water fountain
            string[] posters = { "Red", "Blue", "Green", "Yellow", "Orange" };
            for (int i = 0; i < 5; i++)
                Deco("Poster", new Vector3((i % 2 == 0 ? -1 : 1) * (HallHalf - 0.16f), 2.6f, -16f + i * 8f), new Vector3(0.02f, 0.9f, 0.65f), posters[i]);
            Box("Fountain", new Vector3(HallHalf - 0.55f, 0, -10.6f + 1.5f), new Vector3(HallHalf - 0.15f, 0.9f, -10.6f + 2.2f), "Metal");
            Deco("Clock", new Vector3(0, 3.4f, Hall1 - 0.17f), new Vector3(0.5f, 0.5f, 0.04f), "PaintWhite");
        }

        void Classroom(float x0, float x1, float z0, float z1, int seed)
        {
            bool west = x0 < 0;
            if (z1 == 0f)
                WallX("RoomDivider", 0f, west ? -W : HallHalf, west ? -HallHalf : W, RoomH, "Wall");

            float cx = (x0 + x1) / 2f;
            bool boardSouth = z1 == 0f;
            float boardZ = boardSouth ? z0 + 0.17f : z1 - 0.17f;
            Deco("Chalkboard", new Vector3(cx, 1.9f, boardZ), new Vector3(6f, 1.6f, 0.04f), "Chalkboard");
            Deco("BoardFrame", new Vector3(cx, 1.9f, boardZ + (boardSouth ? -0.01f : 0.01f)), new Vector3(6.15f, 1.75f, 0.03f), "Wood");
            Deco("ChalkTray", new Vector3(cx, 1.08f, boardZ + (boardSouth ? 0.05f : -0.05f)), new Vector3(6f, 0.04f, 0.1f), "Metal");
            float tz = boardSouth ? z0 + 2.2f : z1 - 2.2f;
            Box("TeacherDesk", new Vector3(cx - 1.2f, 0, tz - 0.45f), new Vector3(cx + 1.2f, 0.85f, tz + 0.45f), "Desk");
            Prop("Crate", new Vector3(cx + 1.6f, 0, tz), 20, true);

            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 3; col++)
            {
                float dx = cx - 3.2f + col * 3.2f;
                float dz = boardSouth ? z0 + 5f + row * 3.3f : z1 - 5f - row * 3.3f;
                Box("DeskTop", new Vector3(dx - 0.6f, 0.72f, dz - 0.35f), new Vector3(dx + 0.6f, 0.78f, dz + 0.35f), "Desk");
                Box("DeskLeg", new Vector3(dx - 0.6f, 0, dz - 0.3f), new Vector3(dx - 0.54f, 0.72f, dz + 0.3f), "Metal");
                Box("DeskLeg", new Vector3(dx + 0.54f, 0, dz - 0.3f), new Vector3(dx + 0.6f, 0.72f, dz + 0.3f), "Metal");
                float cz = dz + (boardSouth ? 0.75f : -0.75f);
                Box("ChairSeat", new Vector3(dx - 0.25f, 0.4f, cz - 0.25f), new Vector3(dx + 0.25f, 0.46f, cz + 0.25f), "Trim");
                Box("ChairBack", new Vector3(dx - 0.25f, 0.46f, cz + (boardSouth ? 0.2f : -0.25f)), new Vector3(dx + 0.25f, 0.9f, cz + (boardSouth ? 0.25f : -0.2f)), "Trim");
                Box("ChairLeg", new Vector3(dx - 0.05f, 0, cz - 0.05f), new Vector3(dx + 0.05f, 0.4f, cz + 0.05f), "Metal");
            }
            float bz = boardSouth ? z1 - 0.6f : z0 + 0.6f;
            Box("Bookshelf", new Vector3(cx - 2f, 0, bz - 0.3f), new Vector3(cx + 2f, 1.8f, bz + 0.3f), "Door");
            string[] books = { "Red", "Blue", "Green", "Yellow" };
            for (int i = 0; i < 8; i++)
                Deco("Books", new Vector3(cx - 1.75f + i * 0.5f, 0.6f + (i % 2) * 0.6f, bz + (boardSouth ? -0.3f : 0.3f)), new Vector3(0.42f, 0.32f, 0.05f), books[(i + seed) % 4]);
            LightPanel(new Vector3(cx, RoomH - 0.05f, (z0 + z1) / 2), new Vector3(1.6f, 0.05f, 0.5f), Color.white);
        }

        void Gym()
        {
            WallX("GymSouth", Hall1, -W, W, GymH, "Wall", new Vector3(0, 2 * HallHalf, 3.2f));
            for (int i = 0; i < 5; i++)
                Box("Bleacher", new Vector3(-W, 0, 23f), new Vector3(-W + 4f - i * 0.8f, 0.5f * (i + 1), 39f), i % 2 == 0 ? "Desk" : "Door");
            Hoop(new Vector3(4f, 0, Gym1 - 0.3f), -1f);
            Hoop(new Vector3(4f, 0, Hall1 + 0.3f), 1f);
            Deco("CourtLine", new Vector3(4f, 0.012f, (Hall1 + Gym1) / 2), new Vector3(0.08f, 0.01f, Gym1 - Hall1 - 2f), "PaintWhite");
            Deco("CourtLine", new Vector3(4f, 0.012f, (Hall1 + Gym1) / 2), new Vector3(16f, 0.01f, 0.08f), "PaintWhite");
            Box("Mat", new Vector3(5f, 0, 26f), new Vector3(10f, 0.15f, 30f), "Mat");
            Box("Mat", new Vector3(5f, 0, 32f), new Vector3(10f, 0.15f, 36f), "Mat");
            for (float z = Hall1 + 3f; z < Gym1; z += 4f)
                NoNav(Box("Rafter", new Vector3(-W, 8.4f, z - 0.15f), new Vector3(W, 8.7f, z + 0.15f), "Metal"));
            for (float x = -2f; x <= 10f; x += 3f)
                Box("Rope", new Vector3(x - 0.05f, 1.2f, 30.95f), new Vector3(x + 0.05f, 8.4f, 31.05f), "Desk", false);
            for (int i = 0; i < 18; i++)
            {
                float y = 0.6f + (i % 6) * 1.1f, z = 24f + (i / 6) * 3.5f + (i % 2) * 0.8f;
                Box("Hold", new Vector3(W - 0.45f, y, z), new Vector3(W - 0.15f, y + 0.2f, z + 0.3f), i % 3 == 0 ? "Mat" : "Orange", false);
            }
            for (float x = -8f; x <= 8f; x += 8f)
                LightPanel(new Vector3(x, GymH - 0.1f, 31f), new Vector3(1.5f, 0.1f, 1.5f), Color.white);
            Prop("Crate", new Vector3(12f, 0, 40.5f), 0, true);
            Prop("Crate", new Vector3(12.5f, 0.5f, 40.6f), 15, true);
            Prop("Barrel", new Vector3(11f, 0, 40.8f), 0, true);
        }

        void Hoop(Vector3 basePos, float facing)
        {
            float z = basePos.z;
            Box("HoopBoard", new Vector3(basePos.x - 0.9f, 3.0f, z - 0.05f), new Vector3(basePos.x + 0.9f, 4.1f, z + 0.05f), "PaintWhite", false);
            float rz = z + facing * 0.45f;
            Deco("Rim", new Vector3(basePos.x, 3.05f, rz), new Vector3(0.46f, 0.03f, 0.03f), "Orange");
            Deco("Rim", new Vector3(basePos.x, 3.05f, rz + facing * 0.45f), new Vector3(0.46f, 0.03f, 0.03f), "Orange");
            Deco("Rim", new Vector3(basePos.x - 0.23f, 3.05f, rz + facing * 0.225f), new Vector3(0.03f, 0.03f, 0.46f), "Orange");
            Deco("Rim", new Vector3(basePos.x + 0.23f, 3.05f, rz + facing * 0.225f), new Vector3(0.03f, 0.03f, 0.46f), "Orange");
        }

        void Outside()
        {
            Box("Lawn", new Vector3(-70, -0.4f, -70), new Vector3(70, -0.21f, 90), "Grass");
            Box("Path", new Vector3(-2, -0.2f, -45), new Vector3(2, -0.18f, Lobby0 - 0.3f), "Sidewalk");
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                Prop("Tree", new Vector3(side * (W + 6 + (i % 3) * 3), -0.2f, -40 + i * 9), i * 37, false);
            }
            Box("FlagPole", new Vector3(-6.05f, -0.2f, -38.05f), new Vector3(-5.95f, 8f, -37.95f), "Metal", false);
            Deco("Flag", new Vector3(-5.2f, 7.3f, -38f), new Vector3(1.5f, 0.9f, 0.02f), "Red");
        }
    }
}
