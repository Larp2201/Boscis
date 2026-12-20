using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The School: entrance hall (the lobby) at the south, a long locker hallway with four classrooms,
    /// and a tall gym at the north with bleachers, ropes and rafters to swing around on.
    /// </summary>
    public class SchoolMap : GameMap
    {
        // Layout (metres). x: west -14 .. east 14. z: lobby -30..-20, hall/classrooms -20..20, gym 20..42.
        const float W = 14f, Lobby0 = -30f, Hall0 = -20f, Hall1 = 20f, Gym1 = 42f;
        const float RoomH = 4f, LobbyH = 5f, GymH = 10f, HallHalf = 3f;

        protected override void BuildGeometry()
        {
            Id = "school";
            Shell();
            Lobby();
            Hallway();
            Classroom(-W, -HallHalf, Hall0, 0f, 0f);
            Classroom(-W, -HallHalf, 0f, Hall1, 1f);
            Classroom(HallHalf, W, Hall0, 0f, 2f);
            Classroom(HallHalf, W, 0f, Hall1, 3f);
            Gym();

            LobbySpawn = new Pose(new Vector3(0, 0, -24f), Quaternion.Euler(0, 180f, 0));
            foreach (var p in new[]
                     {
                         new Vector3(0, 0, -15), new Vector3(0, 0, 5), new Vector3(-8, 0, -6), new Vector3(8, 0, -14),
                         new Vector3(-9, 0, 12), new Vector3(9, 0, 7), new Vector3(-6, 0, 30), new Vector3(6, 0, 34),
                         new Vector3(0, 0, 15), new Vector3(-10, 0, -16),
                     })
                RunnerSpawns.Add(p);
            MonsterSpawns.Add(new Vector3(0, 0, 38));
            MonsterSpawns.Add(new Vector3(0, 0, -2));
        }

        void Shell()
        {
            // Big lawn outside and the floor inside.
            Box("Lawn", new Vector3(-80, -0.4f, -90), new Vector3(80, -0.2f, 110), "Grass");
            Box("Floor", new Vector3(-W, -0.2f, Lobby0), new Vector3(W, 0f, Hall1), "Floor");
            Box("GymFloor", new Vector3(-W, -0.2f, Hall1), new Vector3(W, 0f, Gym1), "GymFloor");

            // Outer walls (tall all round, roof on top seals the building).
            WallZ("OuterWest", -W, Lobby0, Gym1, GymH, "Wall");
            WallZ("OuterEast", W, Lobby0, Gym1, GymH, "Wall");
            WallX("OuterSouth", Lobby0, -W, W, GymH, "Wall");
            WallX("OuterNorth", Gym1, -W, W, GymH, "Wall");
            var roof = Box("Roof", new Vector3(-W, GymH, Lobby0), new Vector3(W, GymH + 0.3f, Gym1), "Ceiling");
            NoNav(roof);
            NoNav(Box("LobbyCeiling", new Vector3(-W, LobbyH, Lobby0), new Vector3(W, LobbyH + 0.2f, Hall0), "Ceiling"));
            NoNav(Box("RoomCeiling", new Vector3(-W, RoomH, Hall0), new Vector3(W, RoomH + 0.2f, Hall1), "Ceiling"));

            // Windows (glowing panels) on the outside walls.
            for (float z = Hall0 + 3; z < Hall1; z += 5f)
            {
                Deco("WindowW", new Vector3(-W + 0.16f, 2.2f, z), new Vector3(0.02f, 1.4f, 2.2f), "Window");
                Deco("WindowE", new Vector3(W - 0.16f, 2.2f, z), new Vector3(0.02f, 1.4f, 2.2f), "Window");
            }
            for (float z = Hall1 + 4; z < Gym1 - 2; z += 6f)
            {
                Deco("GymWindowW", new Vector3(-W + 0.16f, 7.5f, z), new Vector3(0.02f, 1.6f, 3f), "Window");
                Deco("GymWindowE", new Vector3(W - 0.16f, 7.5f, z), new Vector3(0.02f, 1.6f, 3f), "Window");
            }
            // Trim strip round the walls.
            Deco("TrimW", new Vector3(-W + 0.16f, 1.1f, 0), new Vector3(0.03f, 0.12f, 2 * (Gym1 - Lobby0)), "Trim");
            Deco("TrimE", new Vector3(W - 0.16f, 1.1f, 0), new Vector3(0.03f, 0.12f, 2 * (Gym1 - Lobby0)), "Trim");
        }

        void Lobby()
        {
            // Wall between lobby and hallway/classrooms, open in the middle into the hallway.
            WallX("LobbyNorth", Hall0, -W, W, GymH, "Wall", new Vector3(0, 2 * HallHalf, 3.2f));
            // Benches and a trophy case to hop on.
            Box("BenchW", new Vector3(-12.5f, 0, -27), new Vector3(-11.5f, 0.45f, -22), "Desk");
            Box("BenchE", new Vector3(11.5f, 0, -27), new Vector3(12.5f, 0.45f, -22), "Desk");
            Box("TrophyCase", new Vector3(-13.8f, 0, -21.5f), new Vector3(-12.6f, 2.2f, -20.2f), "Door");
            Deco("Rug", new Vector3(0, 0.01f, -25), new Vector3(8, 0.02f, 5), "Trim");

            // Board spots on the south wall, facing north into the room.
            var faceNorth = Quaternion.identity;
            BoardSpots["mode"] = new Pose(new Vector3(-6.5f, 2.3f, Lobby0 + 0.2f), faceNorth);
            BoardSpots["map"] = new Pose(new Vector3(0f, 2.3f, Lobby0 + 0.2f), faceNorth);
            BoardSpots["start"] = new Pose(new Vector3(5.5f, 2.3f, Lobby0 + 0.2f), faceNorth);
            BoardSpots["settings"] = new Pose(new Vector3(-W + 0.2f, 2.3f, -25f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["score"] = new Pose(new Vector3(0, 4.2f, Hall0 - 0.2f), Quaternion.Euler(0, 180f, 0));
        }

        void Hallway()
        {
            var doorW = new[] { new Vector3(-10, 2, 2.6f), new Vector3(10, 2, 2.6f) };
            WallZ("HallWestWall", -HallHalf, Hall0, Hall1, RoomH, "Wall", doorW);
            WallZ("HallEastWall", HallHalf, Hall0, Hall1, RoomH, "Wall", doorW);

            // Lockers: climbable blocks between the doors, with stripes so they read as lockers.
            float[][] runs = { new[] { -19.5f, -12f }, new[] { -8f, 8f }, new[] { 12f, 19.5f } };
            foreach (var r in runs)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float x0 = side < 0 ? -HallHalf + 0.15f : HallHalf - 0.6f;
                    float x1 = x0 + 0.45f;
                    Box("Lockers", new Vector3(x0, 0, r[0]), new Vector3(x1, 2f, r[1]), "Locker");
                    float face = side < 0 ? x1 + 0.005f : x0 - 0.005f;
                    for (float z = r[0] + 0.5f; z < r[1]; z += 0.5f)
                        Deco("LockerLine", new Vector3(face, 1f, z), new Vector3(0.01f, 1.9f, 0.03f), "Metal");
                }
            }
            // Ceiling lights.
            for (float z = Hall0 + 4; z < Hall1; z += 8f)
                Deco("Light", new Vector3(0, RoomH - 0.05f, z), new Vector3(1.2f, 0.05f, 0.4f), "Window");
        }

        void Classroom(float x0, float x1, float z0, float z1, float seed)
        {
            bool west = x0 < 0;
            // Divider between the two rooms on each side.
            if (z1 == 0f)
                WallX("RoomDivider", 0f, west ? -W : HallHalf, west ? -HallHalf : W, RoomH, "Wall");

            float cx = (x0 + x1) / 2f;
            bool boardSouth = z1 == 0f;
            float boardZ = boardSouth ? z0 + 0.17f : z1 - 0.17f;
            Deco("Chalkboard", new Vector3(cx, 1.9f, boardZ), new Vector3(6f, 1.6f, 0.04f), "Chalkboard");
            Deco("ChalkTray", new Vector3(cx, 1.08f, boardZ + (boardSouth ? 0.05f : -0.05f)), new Vector3(6f, 0.04f, 0.1f), "Metal");

            // Teacher's desk near the board.
            float tz = boardSouth ? z0 + 2.2f : z1 - 2.2f;
            Box("TeacherDesk", new Vector3(cx - 1.2f, 0, tz - 0.45f), new Vector3(cx + 1.2f, 0.85f, tz + 0.45f), "Desk");

            // Rows of student desks (top + two side panels) and chairs.
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 3; col++)
            {
                float dx = cx - 3.2f + col * 3.2f;
                float dz = boardSouth ? z0 + 5f + row * 3.3f : z1 - 5f - row * 3.3f;
                Box("DeskTop", new Vector3(dx - 0.6f, 0.72f, dz - 0.35f), new Vector3(dx + 0.6f, 0.78f, dz + 0.35f), "Desk");
                Box("DeskLeg", new Vector3(dx - 0.6f, 0, dz - 0.3f), new Vector3(dx - 0.54f, 0.72f, dz + 0.3f), "Metal");
                Box("DeskLeg", new Vector3(dx + 0.54f, 0, dz - 0.3f), new Vector3(dx + 0.6f, 0.72f, dz + 0.3f), "Metal");
                float cz = dz + (boardSouth ? 0.75f : -0.75f);
                Box("Chair", new Vector3(dx - 0.25f, 0, cz - 0.25f), new Vector3(dx + 0.25f, 0.45f, cz + 0.25f), "Trim");
            }
            // Bookshelf at the back.
            float bz = boardSouth ? z1 - 0.6f : z0 + 0.6f;
            Box("Bookshelf", new Vector3(cx - 2f, 0, bz - 0.3f), new Vector3(cx + 2f, 1.8f, bz + 0.3f), "Door");
        }

        void Gym()
        {
            // Wall between hallway/classrooms and the gym with double doors from the hallway.
            WallX("GymSouth", Hall1, -W, W, GymH, "Wall", new Vector3(0, 2 * HallHalf, 3.2f));

            // Bleachers along the west wall.
            for (int i = 0; i < 5; i++)
                Box("Bleacher", new Vector3(-W, 0, 23f), new Vector3(-W + 4f - i * 0.8f, 0.5f * (i + 1), 39f), i % 2 == 0 ? "Desk" : "Door");

            // Hoops at both ends.
            Hoop(new Vector3(4f, 0, Gym1 - 0.3f), -1f);
            Hoop(new Vector3(4f, 0, Hall1 + 0.3f), 1f);

            // Mats.
            Box("Mat", new Vector3(5f, 0, 26f), new Vector3(10f, 0.15f, 30f), "Mat");
            Box("Mat", new Vector3(5f, 0, 32f), new Vector3(10f, 0.15f, 36f), "Mat");

            // Rafters to swing on, and ropes hanging down.
            for (float z = Hall1 + 3f; z < Gym1; z += 4f)
                NoNav(Box("Rafter", new Vector3(-W, 8.4f, z - 0.15f), new Vector3(W, 8.7f, z + 0.15f), "Metal"));
            for (float x = -2f; x <= 10f; x += 3f)
                Box("Rope", new Vector3(x - 0.05f, 1.2f, 30.95f), new Vector3(x + 0.05f, 8.4f, 31.05f), "Desk", false);

            // Climbing wall panel on the east wall.
            for (int i = 0; i < 18; i++)
            {
                float y = 0.6f + (i % 6) * 1.1f, z = 24f + (i / 6) * 3.5f + (i % 2) * 0.8f;
                Box("Hold", new Vector3(W - 0.45f, y, z), new Vector3(W - 0.15f, y + 0.2f, z + 0.3f), i % 3 == 0 ? "Mat" : "Brick", false);
            }
        }

        void Hoop(Vector3 basePos, float facing)
        {
            float z = basePos.z;
            Box("HoopBoard", new Vector3(basePos.x - 0.9f, 3.0f, z - 0.05f), new Vector3(basePos.x + 0.9f, 4.1f, z + 0.05f), "Ceiling", false);
            float rz = z + facing * 0.45f;
            Deco("Rim", new Vector3(basePos.x, 3.05f, rz), new Vector3(0.46f, 0.03f, 0.03f), "MonsterEye");
            Deco("Rim", new Vector3(basePos.x, 3.05f, rz + facing * 0.45f), new Vector3(0.46f, 0.03f, 0.03f), "MonsterEye");
            Deco("Rim", new Vector3(basePos.x - 0.23f, 3.05f, rz + facing * 0.225f), new Vector3(0.03f, 0.03f, 0.46f), "MonsterEye");
            Deco("Rim", new Vector3(basePos.x + 0.23f, 3.05f, rz + facing * 0.225f), new Vector3(0.03f, 0.03f, 0.46f), "MonsterEye");
        }
    }
}
