using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The Hub where you start: a research facility. The big hall with the reactor has the computer (name, colour, room codes) and the
    /// boards; follow the yellow line to the lift down to the shopping centre (CentreMap.cs), the blue one to PLAY, the orange one to the mine. Behind a locked door marked
    /// STAFF ONLY (keypad 888213) is the secret admin room. North (+Z) is the wall with the PLAY boards.
    /// </summary>
    public partial class HubMap : GameMap
    {
        const float X = 16f, Z0 = -20f, Z1 = 16f, H = 6.4f;
        /// <summary>Where the pickaxe hangs: in the tunnel to the mine.</summary>
        public Pose RackSpot { get; private set; }

        protected override void BuildGeometry()
        {
            Id = "hub";
            AllowPickaxe = true;
            Indoors = true;
            Sky = new Color(0.36f, 0.62f, 0.9f);
            Ambient = new Color(0.56f, 0.6f, 0.68f);
            SunColor = new Color(0.9f, 0.96f, 1f);
            SunIntensity = 0.5f;
            SunAngles = new Vector3(62f, -28f, 0f);

            Hall();
            Boards();
            Reactor();
            LiftLobby();
            ShoppingCentre();
            Far = 140f;
            AdminRoom();
            MineTunnel();
            FallY = -58f;
        }

        // ---------------------------------------------------------------- the big hall

        void Hall()
        {
            Box("Floor", new Vector3(-X, -0.2f, Z0), new Vector3(X, 0f, Z1), "HubTile");
            WallZ("WallW", -X, Z0, Z1, H, "LabWall");
            WallZ("WallE", X, Z0, Z1, H, "LabWall", new Vector3(-5f, 8.4f, 3.7f), new Vector3(11.5f, 2.2f, 2.5f));
            WallX("WallN", Z1, -X, X, H, "LabWall");
            WallX("WallS", Z0, -X, X, H, "LabWall", new Vector3(0f, 4.6f, 3.7f));

            // The roof has a big skylight in the middle.
            const float s = 5.5f;
            NoNav(Box("Roof", new Vector3(-X - 0.3f, H, Z0 - 0.3f), new Vector3(X + 0.3f, H + 0.3f, -s), "Ceiling"));
            NoNav(Box("Roof", new Vector3(-X - 0.3f, H, s), new Vector3(X + 0.3f, H + 0.3f, Z1 + 0.3f), "Ceiling"));
            NoNav(Box("Roof", new Vector3(-X - 0.3f, H, -s), new Vector3(-s, H + 0.3f, s), "Ceiling"));
            NoNav(Box("Roof", new Vector3(s, H, -s), new Vector3(X + 0.3f, H + 0.3f, s), "Ceiling"));
            Barrier(new Vector3(-s, H + 0.1f, -s), new Vector3(s, H + 0.4f, s));
            Deco("Skylight", new Vector3(0, H + 0.2f, 0), new Vector3(s * 2, 0.04f, s * 2), "Glass");
            for (int i = -1; i <= 1; i++)
            {
                Deco("SkyBeam", new Vector3(i * s, H + 0.05f, 0), new Vector3(0.22f, 0.36f, s * 2 + 0.2f), "HullDark");
                Deco("SkyBeam", new Vector3(0, H + 0.05f, i * s), new Vector3(s * 2 + 0.2f, 0.36f, 0.22f), "HullDark");
            }

            // Dark skirting, a coloured band at eye height for people, ribs up the walls, light strips along the ceiling.
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (X - 0.17f);
                foreach (var part in side < 0 ? new[] { new Vector2(Z0, Z1) } : new[] { new Vector2(Z0, -9.3f), new Vector2(-0.7f, 10.3f), new Vector2(12.7f, Z1) })
                {
                    float mid = (part.x + part.y) * 0.5f, len = part.y - part.x;
                    Deco("Skirting", new Vector3(x, 0.14f, mid), new Vector3(0.08f, 0.28f, len), "HullDark");
                    Deco("Band", new Vector3(x, 4.35f, mid), new Vector3(0.05f, 0.16f, len), side < 0 ? "Glow" : "Yellow");
                }
                for (float z = Z0 + 0.4f; z <= Z1; z += 7.1f) if (side < 0 ? z < -4f || z > 15f : Mathf.Abs(z + 5f) > 4.6f && Mathf.Abs(z - 11.5f) > 1.7f) Box("Rib", new Vector3(x - 0.16f, 0, z - 0.22f), new Vector3(x + 0.16f, H, z + 0.22f), "Hull", false);
                for (int i = 0; i < 4; i++) Deco("CeilingLight", new Vector3(side * 10.6f, H - 0.04f, -15.4f + i * 9f), new Vector3(0.5f, 0.07f, 4.6f), "Light");
                // Pipes along the ceiling: high, but a monkey gets there.
                for (int i = 0; i < 2; i++)
                {
                    float px = side * (13.6f + i * 0.45f), py = 5.3f - i * 0.25f;
                    string mat = i == 0 ? "Metal" : "Copper";
                    if (side < 0) { Pipe(new Vector3(px, py, Z0 + 0.2f), new Vector3(px, py, Z1 - 0.2f), 0.13f, mat); continue; }
                    // Not in front of the shop's sign: there they go up through the roof.
                    foreach (var part in new[] { new Vector2(Z0 + 0.2f, -10f), new Vector2(Z1 - 0.2f, 0f) })
                    {
                        Pipe(new Vector3(px, py, part.x), new Vector3(px, py, part.y), 0.13f, mat);
                        Pipe(new Vector3(px, py - 0.13f, part.y), new Vector3(px, H, part.y), 0.13f, mat);
                    }
                }
            }
            foreach (float z in new[] { Z0 + 0.17f, Z1 - 0.17f })
                foreach (var part in z < 0 ? new[] { new Vector2(-X, -2.5f), new Vector2(2.5f, X) } : new[] { new Vector2(-X, X) })
                    Deco("Skirting", new Vector3((part.x + part.y) * 0.5f, 0.14f, z), new Vector3(part.y - part.x, 0.28f, 0.08f), "HullDark");

            // Lines on the floor show the way.
            Line(new Vector3(0, 0, 3.1f), new Vector3(0, 0, 14.2f), "NeonBlue");
            Line(new Vector3(3.1f, 0, -5f), new Vector3(20.7f, 0, -5f), "Yellow");
            Line(new Vector3(0, 0, -5f), new Vector3(3.1f, 0, -5f), "Yellow");
            Line(new Vector3(0, 0, -3.1f), new Vector3(0, 0, -23f), "NeonOrange");
            Line(new Vector3(0, 0, 11.4f), new Vector3(-8.1f, 0, 11.4f), "NeonGreen");
            Line(new Vector3(-8.1f, 0, 11.4f), new Vector3(-8.1f, 0, 13.2f), "NeonGreen");

            Lamp(new Vector3(-9f, 5.4f, -8f), new Color(0.92f, 0.97f, 1f), 17f, 1.1f);
            Lamp(new Vector3(0f, 5.2f, 11f), new Color(0.92f, 0.97f, 1f), 17f, 1.1f);

            // Lab furniture
            Table(new Vector3(-9.5f, 0, -14.6f), 3.4f);
            Table(new Vector3(9.5f, 0, -14.6f), 3.4f);
            foreach (var p in new[] { new Vector3(-14.6f, 0, -10.4f), new Vector3(14.6f, 0, 2.4f), new Vector3(14.6f, 0, 14.6f) }) Server(p, p.x < 0 ? 90f : -90f);
            Prop("Crate", new Vector3(13.7f, 0, -17.8f), 12);
            Prop("Crate", new Vector3(12.9f, 0, -18.7f), 40);
            Prop("Crate", new Vector3(13.6f, 0.5f, -18.1f), 65);
            Prop("Barrel", new Vector3(-15f, 0, -14.2f), 0);
            Prop("Barrel", new Vector3(-14.9f, 0, -13.2f), 0);
            Prop("Bench", new Vector3(-6.4f, 0, -8.6f), 90, true);
            Prop("Bench", new Vector3(6.4f, 0, -11f), -90, true);

            // Things to climb: it's a monkey facility. A tree that grew too big for its pot, and a tightrope from it to the reactor.
            Round("Planter", new Vector3(Tree.x, 0.14f, Tree.z), 1.35f, 0.3f, "Planter");
            Round("Soil", new Vector3(Tree.x, 0.27f, Tree.z), 1.24f, 0.08f, "Dirt", false);
            Solid("PlayTree", Tree + Vector3.up * 0.2f, 0f, 1f);
            Pipe(new Vector3(7.3f, 3.35f, 5.2f), new Vector3(3.95f, 3.3f, 2.7f), 0.045f, "Rope");
            Pipe(new Vector3(3.95f, 3.3f, 2.7f), new Vector3(0.95f, 3.95f, 0.45f), 0.045f, "Rope");
            // Drums, a punch bag, a hoop (Hub/Toys.cs makes them do something).
            Solid("Marimba", Keys, 90f, Small8);
            Solid("Bongos", Drums, 90f, Small8);
            Solid("PunchStand", Bag, 150f, 1f);
            Hoop();

            Spawn = new Pose(new Vector3(0, 0, 6.2f), Quaternion.identity);
            RunnerSpawns.AddRange(new[] { new Vector3(-5, 0, 2.5f), new Vector3(5.5f, 0, 2), new Vector3(-8.5f, 0, -9), new Vector3(9, 0, -7), new Vector3(4f, 0, 9), new Vector3(-4, 0, -15) });
            MonsterSpawns.Add(new Vector3(0, 0, 10));
        }

        void Pipe(Vector3 a, Vector3 b, float radius, string mat)
        {
            var go = Make.Shape(PrimitiveType.Cylinder, Geo, "Pipe", (a + b) * 0.5f, new Vector3(radius * 2, (b - a).magnitude * 0.5f, radius * 2), mat, true);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            NoNav(go);
        }

        void Line(Vector3 a, Vector3 b, string mat)
        {
            Vector3 d = b - a;
            Deco("Line", (a + b) * 0.5f + Vector3.up * 0.006f, new Vector3(Mathf.Abs(d.x) + 0.16f, 0.012f, Mathf.Abs(d.z) + 0.16f), mat);
        }

        void Table(Vector3 at, float wide)
        {
            Box("LabTable", at + new Vector3(-wide / 2, 0.72f, -0.45f), at + new Vector3(wide / 2, 0.8f, 0.45f), "Hull");
            foreach (float x in new[] { -wide / 2 + 0.2f, wide / 2 - 0.2f }) Box("LabLeg", at + new Vector3(x - 0.08f, 0, -0.38f), at + new Vector3(x + 0.08f, 0.72f, 0.38f), "HullDark", false);
            var mats = new[] { "NeonGreen", "NeonPink", "NeonBlue", "Yellow" };
            for (int i = 0; i < 5; i++)
            {
                float x = -wide / 2 + 0.45f + i * 0.34f, h = 0.16f + i % 3 * 0.05f;
                Make.Shape(PrimitiveType.Cylinder, Geo, "Juice", at + new Vector3(x, 0.8f + h * 0.32f, 0.08f - i % 2 * 0.2f), new Vector3(0.1f, h * 0.32f, 0.1f), mats[i % 4]);
                Make.Shape(PrimitiveType.Cylinder, Geo, "Beaker", at + new Vector3(x, 0.8f + h * 0.6f, 0.08f - i % 2 * 0.2f), new Vector3(0.13f, h * 0.6f, 0.13f), "Glass");
            }
            Deco("Monitor", at + new Vector3(wide / 2 - 0.7f, 1.1f, 0.2f), new Vector3(0.7f, 0.44f, 0.05f), "HullDark");
            Deco("MonitorGlow", at + new Vector3(wide / 2 - 0.7f, 1.1f, 0.17f), new Vector3(0.62f, 0.36f, 0.02f), "Screen");
            for (int i = 0; i < 4; i++) Deco("MonitorLine", at + new Vector3(wide / 2 - 0.86f + i % 2 * 0.08f, 1.22f - i * 0.075f, 0.158f), new Vector3(0.24f + i % 3 * 0.08f, 0.02f, 0.006f), "NeonGreen");
            Deco("MonitorFoot", at + new Vector3(wide / 2 - 0.7f, 0.85f, 0.22f), new Vector3(0.1f, 0.14f, 0.05f), "HullDark");
        }

        /// <summary>A cabinet full of blinking lights, its front towards +Z of the yaw.</summary>
        void Server(Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            for (int k = -1; k <= 1; k += 2)
            {
                BoxAt("Server", at + q * new Vector3(k * 0.62f, 1.15f, 0), new Vector3(1.12f, 2.3f, 0.8f), yaw, "HullDark", false);
                for (int i = 0; i < 6; i++)
                {
                    Deco("ServerRow", at + q * new Vector3(k * 0.62f, 0.4f + i * 0.31f, 0.405f), new Vector3(0.92f, 0.2f, 0.02f), "Black", yaw);
                    for (int j = 0; j < 3; j++) Deco("Led", at + q * new Vector3(k * 0.62f - 0.3f + j * 0.14f + (i * j % 2) * 0.3f, 0.4f + i * 0.31f, 0.42f), new Vector3(0.05f, 0.05f, 0.02f), (i + j + k) % 3 == 0 ? "NeonPink" : "NeonGreen", yaw);
                }
            }
        }

        void Boards()
        {
            // Board spots (front = +Z of the pose). Only what you really need: the big screen, the round's settings, the computer.
            var south = Quaternion.Euler(0, 180f, 0);
            BoardSpots["lobby"] = new Pose(new Vector3(0, 2.4f, 15.7f), south);
            BoardSpots["rules"] = new Pose(new Vector3(7.7f, 1.75f, 15.7f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["computer"] = new Pose(new Vector3(-8.1f, 0, 14.6f), Quaternion.Euler(0, 162f, 0));
            Sign("PLAY", new Vector3(0, 5.0f, 15.8f), 180f, 1.0f, new Color(0.45f, 0.75f, 1f));
            // A mirror to check yourself out in, where the wall of boards used to be.
            Mirror.Create(Dynamic, new Vector3(-15.75f, 1.75f, 8f), new Vector2(4.6f, 3.1f), 90f);
            foreach (float y in new[] { 0.12f, 3.38f }) Box("MirrorFrame", new Vector3(-15.85f, y - 0.07f, 5.6f), new Vector3(-15.65f, y + 0.07f, 10.4f), "Hull", false);
            foreach (float z in new[] { 5.6f, 10.4f }) Box("MirrorFrame", new Vector3(-15.85f, 0.05f, z - 0.07f), new Vector3(-15.65f, 3.45f, z + 0.07f), "Hull", false);
            Lounge();
            TestTrack();
        }

        /// <summary>Somewhere to hang around, on the west side: sofas round a table under a big window.</summary>
        void Lounge()
        {
            Deco("Rug", new Vector3(-11.6f, 0.012f, -2.5f), new Vector3(6.6f, 0.02f, 7.4f), "Trim");
            Sofa(new Vector3(-14.7f, 0, -2.5f), 90f, 4.2f);
            Sofa(new Vector3(-11.6f, 0, -5.9f), 0f, 3.4f);
            Sofa(new Vector3(-11.6f, 0, 0.9f), 180f, 3.4f);
            Round("LoungeTable", new Vector3(-11.6f, 0.36f, -2.5f), 0.85f, 0.08f, "Desk", true, true);
            Round("LoungeFoot", new Vector3(-11.6f, 0.16f, -2.5f), 0.16f, 0.34f, "HullDark");
            Prop("Banana", new Vector3(-11.75f, 0.41f, -2.4f), 30f, false);
            Prop("Fern", new Vector3(-14.9f, 0, 1.9f), 0f, false);
            Prop("Fern", new Vector3(-14.9f, 0, -6.6f), 60f, false);
            FishTank();
            // What the locals do all day.
            var lazy = new[] { Gesture.Sit, Gesture.Sit, Gesture.Eat, Gesture.Nose, Gesture.Scratch, Gesture.Sleep };
            foreach (float s in new[] { -1.2f, 0.9f }) Seat(new Vector3(-14.7f, 0, -2.5f), 90f, s, lazy);
            foreach (float s in new[] { -0.8f, 0.8f }) { Seat(new Vector3(-11.6f, 0, -5.9f), 0f, s, lazy); Seat(new Vector3(-11.6f, 0, 0.9f), 180f, s, lazy); }
            Spot(new Vector3(-9.9f, 0, -2.7f), new Vector3(-11.4f, 0, -2.7f), Gesture.Dance, Gesture.Dance, Gesture.Clap);
            Spot(new Vector3(-13.9f, 0, 7.6f), new Vector3(-16f, 0, 7.8f), Gesture.Dance, Gesture.ChestBeat, Gesture.Nose, Gesture.Scratch, Gesture.Wave);
            Spot(new Vector3(-9.2f, 0, -13.6f), new Vector3(-9.2f, 0, -15f), Gesture.Reach, Gesture.Scratch, Gesture.Nose);
            Spot(new Vector3(9.2f, 0, -13.6f), new Vector3(9.2f, 0, -15f), Gesture.Reach, Gesture.Scratch, Gesture.Eat);
            // Right behind the drums: they hop up to exactly there.
            foreach (var at in new[] { Keys, Drums })
                Pastimes.Add(new Pastime { Stand = at + new Vector3(0.95f, 0, 0), Seat = at + new Vector3(0.38f, 0, 0), Face = at + Vector3.left, Does = new[] { Gesture.Drum } });
        }

        void Seat(Vector3 sofa, float yaw, float along, Gesture[] does)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Pastimes.Add(new Pastime { Stand = sofa + q * new Vector3(along, 0, 0.95f), Seat = sofa + q * new Vector3(along, 0.39f, 0.12f), Face = sofa + q * new Vector3(along * 0.5f, 0, 4f), Does = does });
        }

        void Spot(Vector3 at, Vector3 face, params Gesture[] does) => Pastimes.Add(new Pastime { Stand = at, Face = face, Does = does });

        static readonly Vector3 Tree = new Vector3(7.4f, 0, 5.4f), Keys = new Vector3(-8.6f, 0, 6.9f), Drums = new Vector3(-8.5f, 0, 4.7f), Bag = new Vector3(-13.2f, 0, 13.4f), Rim = new Vector3(14.6f, 2.35f, 6.6f);
        const float Small8 = 0.8f;
        static readonly Bounds Water = new Bounds(new Vector3(-15.46f, 2.2f, -2.5f), new Vector3(0.62f, 1.8f, 5.7f));

        /// <summary>A fish tank as long as the wall, over the sofa.</summary>
        void FishTank()
        {
            Vector3 lo = Water.min, hi = Water.max;
            Deco("TankBack", new Vector3(lo.x - 0.01f, Water.center.y, Water.center.z), new Vector3(0.03f, Water.size.y, Water.size.z), "TankBack");
            Box("TankBase", new Vector3(-16f, lo.y - 0.16f, lo.z - 0.06f), new Vector3(hi.x + 0.05f, lo.y, hi.z + 0.06f), "HullDark", false);
            Box("TankLid", new Vector3(-16f, hi.y, lo.z - 0.06f), new Vector3(hi.x + 0.05f, hi.y + 0.2f, hi.z + 0.06f), "HullDark", false);
            foreach (float z in new[] { lo.z, hi.z }) Box("TankEnd", new Vector3(-16f, lo.y, z - 0.05f), new Vector3(hi.x + 0.03f, hi.y, z + 0.05f), "HullDark", false);
            NoNav(Box("TankGlass", new Vector3(hi.x - 0.02f, lo.y, lo.z), new Vector3(hi.x + 0.01f, hi.y, hi.z), "Glass"));
            Deco("TankSand", new Vector3(Water.center.x, lo.y + 0.05f, Water.center.z), new Vector3(Water.size.x - 0.04f, 0.1f, Water.size.z - 0.1f), "Sand");
            Deco("TankLight", new Vector3(Water.center.x, hi.y - 0.02f, Water.center.z), new Vector3(0.12f, 0.03f, Water.size.z - 0.5f), "Light");
            for (int i = 0; i < 6; i++)
            {
                float z = lo.z + 0.45f + i * 0.95f;
                if (i % 3 != 1) Prop("Fern", new Vector3(-15.55f, lo.y + 0.08f, z), i * 70f, false).transform.localScale = new Vector3(0.38f, 0.75f + i % 2 * 0.4f, 0.38f);
                else Prop("Boulder", new Vector3(-15.5f, lo.y + 0.06f, z), i * 50f, false).transform.localScale = Vector3.one * 0.3f;
            }
            Lamp(new Vector3(-14.7f, 2.4f, -2.5f), new Color(0.35f, 0.8f, 1f), 5.5f, 0.9f);
        }

        /// <summary>A bit bigger than a real one, for a ball that's half as big as you. The net is only to look at: the ball goes through.</summary>
        void Hoop()
        {
            const float size = 1.35f;
            Prop("Hoop", Rim, -90f, false).transform.localScale = Vector3.one * size;
            var ring = new GameObject("Rim");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Rim;
            for (int i = 0; i < 14; i++)
            {
                var part = new GameObject("RimPart");
                part.transform.SetParent(ring.transform, false);
                part.transform.localRotation = Quaternion.Euler(0, i * 360f / 14f, 0);
                part.transform.localPosition = part.transform.localRotation * Vector3.forward * 0.225f * size;
                part.AddComponent<BoxCollider>().size = new Vector3(0.14f, 0.035f, 0.035f);
            }
            NoNav(ring);
            Barrier(Rim + new Vector3(0.4f * size, -0.21f * size, -0.9f * size), Rim + new Vector3(0.44f * size, 0.85f * size, 0.9f * size));
            Barrier(Rim + new Vector3(0.22f * size, -0.02f, -0.06f * size), Rim + new Vector3(0.42f * size, 0.02f, 0.06f * size));
        }

        void Sofa(Vector3 at, float yaw, float wide)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            BoxAt("SofaSeat", at + q * new Vector3(0, 0.21f, 0.05f), new Vector3(wide, 0.36f, 0.95f), yaw, "Blue");
            BoxAt("SofaBack", at + q * new Vector3(0, 0.55f, -0.38f), new Vector3(wide, 0.62f, 0.24f), yaw, "Blue");
            foreach (int s in new[] { -1, 1 }) BoxAt("SofaArm", at + q * new Vector3(s * (wide * 0.5f + 0.02f), 0.36f, 0.05f), new Vector3(0.24f, 0.5f, 0.98f), yaw, "Mat");
        }

        /// <summary>What a facility full of monkeys is for: things to swing from, all along the south side of the hall.</summary>
        void TestTrack()
        {
            Sign("TEST TRACK", new Vector3(-9.6f, 4.9f, Z0 + 0.2f), 0f, 0.6f, new Color(1f, 0.85f, 0.3f));
            var steps = new[] { new Vector3(-14.2f, 1.0f, -17.6f), new Vector3(-12.2f, 1.9f, -18.2f), new Vector3(-10f, 2.7f, -17.4f), new Vector3(-7.6f, 2.3f, -18.2f), new Vector3(-5.2f, 1.4f, -17.6f) };
            for (int i = 0; i < steps.Length; i++)
            {
                Box("TrackPillar", new Vector3(steps[i].x - 0.18f, 0, steps[i].z - 0.18f), new Vector3(steps[i].x + 0.18f, steps[i].y, steps[i].z + 0.18f), "HullDark");
                Round("TrackPad", steps[i], 0.72f, 0.16f, i % 2 == 0 ? "Yellow" : "Orange", true);
            }
            // Bars across the ceiling on the other side of the way to the mine.
            for (int i = 0; i < 6; i++)
            {
                float x = 5.2f + i * 1.45f;
                Pipe(new Vector3(x, 3.1f + Mathf.Sin(i * 1.1f) * 0.35f, -19.4f), new Vector3(x, 3.1f + Mathf.Sin(i * 1.1f) * 0.35f, -16.4f), 0.07f, i % 2 == 0 ? "Yellow" : "Orange");
            }
            foreach (float z in new[] { -19.4f, -16.4f })
                for (int i = 0; i < 6; i += 5) Pipe(new Vector3(5.2f + i * 1.45f, 0, z), new Vector3(5.2f + i * 1.45f, H, z), 0.1f, "HullDark");
            foreach (float z in new[] { -19.4f, -16.4f }) Pipe(new Vector3(5.2f, 3.55f, z), new Vector3(5.2f + 5 * 1.45f, 3.55f, z), 0.07f, "HullDark");
        }

        /// <summary>The thing in the middle, humming away. Climb it.</summary>
        void Reactor()
        {
            Round("ReactorBase", new Vector3(0, 0.22f, 0), 1.9f, 0.44f, "HullDark", true, true);
            Round("ReactorStep", new Vector3(0, 0.55f, 0), 1.45f, 0.24f, "Hull");
            Round("ReactorGlass", new Vector3(0, 2.2f, 0), 0.95f, 3.1f, "Glass");
            Round("ReactorCore", new Vector3(0, 2.2f, 0), 0.32f, 3.1f, "Glow", false);
            for (int i = 0; i < 4; i++) Round("ReactorRing", new Vector3(0, 1.05f + i * 0.78f, 0), 0.5f, 0.09f, "NeonBlue", false);
            Round("ReactorTop", new Vector3(0, 3.95f, 0), 1.25f, 0.45f, "Hull");
            Round("ReactorNeck", new Vector3(0, 5.4f, 0), 0.4f, 2.5f, "HullDark");
            for (int i = 0; i < 4; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 0.5f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Pipe(d * 1.2f + Vector3.up * 0.6f, d * 1.2f + Vector3.up * 3.9f, 0.07f, "Yellow");
                Deco("Hazard", d * 1.72f + Vector3.up * 0.3f, new Vector3(0.5f, 0.2f, 0.06f), "Yellow", 90f - a * Mathf.Rad2Deg);
            }
            Lamp(new Vector3(0, 2.4f, 0), new Color(0.4f, 0.85f, 1f), 8f, 1.2f);
        }

        // ---------------------------------------------------------------- the secret admin room

        void AdminRoom()
        {
            const float x0 = X, x1 = 26f, z0 = 5.5f, z1 = Z1 + 1f, h = 4.2f;
            Box("AdminFloor", new Vector3(x0, -0.2f, z0), new Vector3(x1, 0f, z1), "LabFloor");
            WallZ("AdminE", x1, z0, z1, h, "HullDark");
            WallX("AdminS", z0, x0, x1, h, "HullDark");
            WallX("AdminN", z1, x0, x1, h, "HullDark");
            WallZ("AdminW", x0, Z1, z1, h, "HullDark");
            NoNav(Box("AdminRoof", new Vector3(x0, h, z0 - 0.2f), new Vector3(x1 + 0.2f, h + 0.3f, z1 + 0.2f), "HullDark"));
            Sign("STAFF ONLY", new Vector3(x0 - 0.2f, 2.9f, 11.5f), -90f, 0.3f, new Color(1f, 0.35f, 0.3f));
            LightPanel(new Vector3(21f, h - 0.05f, 11.2f), new Vector3(4f, 0.06f, 0.4f), new Color(1f, 0.6f, 0.55f), true, 11f, 1.3f);
            foreach (float z in new[] { z0 + 0.18f, z1 - 0.18f }) Deco("AdminStripe", new Vector3(21f, 3.85f, z), new Vector3(9.6f, 0.08f, 0.05f), "NeonPink");
            Server(new Vector3(18.6f, 0, 6.2f), 0f);
            Server(new Vector3(19.2f, 0, 16.4f), 180f);
            // Two glass tubes: what's in there you can't get anywhere else (HubBoards fills them).
            VatSpot = new Pose(new Vector3(23.9f, 0, 14.9f), Quaternion.Euler(0, 205f, 0));
            SuitSpot = new Pose(new Vector3(24.3f, 0, 7.2f), Quaternion.Euler(0, -45f, 0));
            FirstPlayers(new Vector3(21.3f, 2.05f, z0 + 0.19f));
            BoardSpots["mods"] = new Pose(new Vector3(25.72f, 1.6f, 10.7f), Quaternion.Euler(0, -90f, 0));
            BoardSpots["keypad"] = new Pose(new Vector3(x0 - 0.18f, 1.25f, 13.4f), Quaternion.Euler(0, -90f, 0));
            BoardSpots["labdoor"] = new Pose(new Vector3(x0, 1.25f, 11.5f), Quaternion.Euler(0, -90f, 0));
        }

        /// <summary>The first players, side by side in gold, on the south wall of the secret room.</summary>
        void FirstPlayers(Vector3 at)
        {
            var one = Resources.Load<Texture2D>("Photos/first-1");
            var two = Resources.Load<Texture2D>("Photos/first-2");
            if (one == null || two == null) return;
            const float w = 1.14f, h = 1.52f, gap = 0.16f;
            float W = w * 2f + gap, x = W * 0.5f, y = h * 0.5f;
            Deco("FrameBack", at + new Vector3(0, 0, -0.02f), new Vector3(W + 0.3f, h + 0.3f, 0.06f), "RoyalRed");
            // Three steps of gold, each one further out and further back.
            for (int i = 0; i < 3; i++)
            {
                float o = 0.07f + i * 0.085f, d = 0.15f - i * 0.035f;
                foreach (int s in new[] { -1, 1 })
                {
                    Deco("Frame", at + new Vector3(0, s * (y + o), d * 0.5f), new Vector3(W + o * 2f + 0.09f, 0.09f, d), i == 1 ? "OldGold" : "Gold");
                    Deco("Frame", at + new Vector3(s * (x + o), 0, d * 0.5f), new Vector3(0.09f, h + o * 2f - 0.09f, d), i == 1 ? "OldGold" : "Gold");
                }
            }
            Deco("FrameMiddle", at + new Vector3(0, 0, 0.05f), new Vector3(gap - 0.04f, h, 0.1f), "Gold");
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    // Curls on the corners.
                    Vector3 c = at + new Vector3(sx * (x + 0.17f), sy * (y + 0.17f), 0.1f);
                    Make.Shape(PrimitiveType.Sphere, Geo, "Curl", c, new Vector3(0.36f, 0.36f, 0.16f), "Gold");
                    Make.Shape(PrimitiveType.Sphere, Geo, "Curl", c + new Vector3(0, 0, 0.07f), new Vector3(0.18f, 0.18f, 0.12f), "RoyalRed");
                    Make.Shape(PrimitiveType.Sphere, Geo, "Curl", c - new Vector3(sx * 0.25f, -sy * 0.03f, 0.01f), new Vector3(0.22f, 0.16f, 0.12f), "OldGold");
                    Make.Shape(PrimitiveType.Sphere, Geo, "Curl", c - new Vector3(-sx * 0.03f, sy * 0.25f, 0.01f), new Vector3(0.16f, 0.22f, 0.12f), "OldGold");
                }
            // A crown on top.
            Vector3 top = at + new Vector3(0, y + 0.3f, 0.08f);
            Deco("Crown", top + Vector3.up * 0.05f, new Vector3(0.72f, 0.12f, 0.12f), "Gold");
            for (int i = -2; i <= 2; i++)
            {
                float high = i == 0 ? 0.36f : i == 1 || i == -1 ? 0.27f : 0.21f;
                Deco("Crown", top + new Vector3(i * 0.15f, 0.1f + high * 0.5f, 0), new Vector3(0.07f, high, 0.07f), "Gold");
                Make.Shape(PrimitiveType.Sphere, Geo, "Jewel", top + new Vector3(i * 0.15f, 0.12f + high, 0), Vector3.one * (i == 0 ? 0.13f : 0.1f), i % 2 == 0 ? "RoyalRed" : "Gold");
            }
            // What it says, on a plate underneath.
            Vector3 plate = at + new Vector3(0, -y - 0.47f, 0.03f);
            Deco("PlateRim", plate, new Vector3(2.5f, 0.42f, 0.05f), "Gold");
            Deco("Plate", plate + new Vector3(0, 0, 0.02f), new Vector3(2.42f, 0.34f, 0.05f), "RoyalRed");
            Sign("First players of Boscis", plate + new Vector3(0, 0.07f, 0.055f), 0f, 0.15f, new Color(1f, 0.86f, 0.42f));
            Sign("Braid the 2nd and Porter the 3rd", plate + new Vector3(0, -0.085f, 0.055f), 0f, 0.105f, new Color(1f, 0.95f, 0.8f));
            Photo(one, at + new Vector3((w + gap) * 0.5f, 0, 0.03f), w, h);
            Photo(two, at + new Vector3(-(w + gap) * 0.5f, 0, 0.03f), w, h);
            LightPanel(at + new Vector3(0, 1.75f, 1.1f), new Vector3(1.2f, 0.05f, 0.12f), new Color(1f, 0.85f, 0.55f), true, 5f, 1.1f);
        }

        void Photo(Texture2D pic, Vector3 at, float w, float h)
        {
            // Not in Geo: that gets melted together, and this has its own picture. You look at it from +Z, so left is +X.
            var q = Make.Shape(PrimitiveType.Quad, transform, "Photo", new Vector3(at.x, at.y, at.z), new Vector3(w, h, 1f), "Screen");
            q.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            var m = new Material(Palette.Mat("Screen"));
            m.SetTexture("_BaseMap", pic);
            m.SetColor("_BaseColor", Color.white);
            q.GetComponent<Renderer>().sharedMaterial = m;
        }

        public Pose VatSpot { get; private set; }
        public Pose SuitSpot { get; private set; }

        // ---------------------------------------------------------------- the mine

        void MineTunnel()
        {
            const float x = 2.6f, z0 = -23.65f, h = 3.9f;
            // The rock begins inside the end wall, and a doorstep covers where the two floors meet: nothing to fall through.
            Box("TunnelFloor", new Vector3(-x, -0.2f, z0 - 0.1f), new Vector3(x, 0f, Z0), "Concrete");
            Box("Doorstep", new Vector3(-1.6f, -0.3f, z0 - 0.45f), new Vector3(1.6f, 0.025f, z0 + 0.35f), "HullDark");
            WallZ("TunnelW", -x, z0, Z0, h, "Concrete");
            WallZ("TunnelE", x, z0, Z0, h, "Concrete");
            NoNav(Box("TunnelRoof", new Vector3(-x, h, z0 - 0.2f), new Vector3(x, h + 0.3f, Z0), "Concrete"));
            WallX("TunnelEnd", z0, -x, x, h, "Concrete", new Vector3(0, 3f, 3.15f));
            LightPanel(new Vector3(0, h - 0.04f, -21.8f), new Vector3(1.4f, 0.07f, 0.4f), new Color(1f, 0.92f, 0.8f), true, 9f, 1.1f);
            // Door frame with black and yellow stripes, and the sign.
            foreach (int s in new[] { -1, 1 })
            {
                Box("MineFrame", new Vector3(s * 2.45f - 0.2f, 0, Z0 - 0.25f), new Vector3(s * 2.45f + 0.2f, 3.9f, Z0 + 0.3f), "Yellow", false);
                for (int i = 0; i < 5; i++) Deco("Stripe", new Vector3(s * 2.45f, 0.4f + i * 0.76f, Z0 + 0.31f), new Vector3(0.41f, 0.32f, 0.02f), "Black");
            }
            Box("MineFrameTop", new Vector3(-2.65f, 3.6f, Z0 - 0.25f), new Vector3(2.65f, 4f, Z0 + 0.3f), "Yellow", false);
            for (int i = 0; i < 6; i++) Deco("Stripe", new Vector3(-2.1f + i * 0.84f, 3.8f, Z0 + 0.31f), new Vector3(0.4f, 0.41f, 0.02f), "Black");
            Sign("THE MINE", new Vector3(0, 4.85f, Z0 + 0.22f), 0f, 0.9f, new Color(1f, 0.6f, 0.2f));
            RackSpot = new Pose(new Vector3(-2.35f, 0, -21.9f), Quaternion.Euler(0, 90f, 0));
            BoardSpots["minestats"] = new Pose(new Vector3(2.4f, 1.6f, -21.9f), Quaternion.Euler(0, -90f, 0));

            var cave = _cave = MineCave.Plan();
            cave.Build(Geo, MineCave.Min, MineCave.Max, MineCave.Cell, "CaveWall", "CaveGround");
            // Timber where the rock starts, and props every now and then.
            Timber(new Vector3(0, 0, -24.4f), 0f, 1.75f, 3.1f);
            Timber(new Vector3(0, 0, -29f), 0f, 1.95f, 3.2f);
            Timber(new Vector3(2.4f, 0, -60f), -10f, 1.6f, 2.8f);
            Timber(new Vector3(0.2f, 0, -81f), 14f, 1.6f, 2.8f);
            Timber(new Vector3(-1.6f, 0, -88.4f), 14f, 1.6f, 2.8f);
            Timber(new Vector3(-16.4f, 0, -49.4f), 80f, 1.6f, 2.6f);
            Timber(new Vector3(-22.6f, 0, -50f), 90f, 1.6f, 2.6f);
            Timber(new Vector3(14f, 0, -53.6f), 45f, 1.5f, 2.6f);
            Timber(new Vector3(-12f, -0.45f, -57f), 40f, 1.35f, 2.3f);
            foreach (var l in MineCave.Lanterns) Lantern(cave, l);
            // The rock has its light painted on; these are for everybody walking around in there.
            var warm = new Color(1f, 0.72f, 0.4f);
            Lamp(new Vector3(-1f, 4.6f, -40f), warm, 13f, 1.3f);
            Lamp(new Vector3(8f, 4.2f, -50f), warm, 9f, 1.1f);
            Lamp(new Vector3(4.6f, 2.6f, -70f), warm, 7f, 1.0f);
            Lamp(new Vector3(-3f, 3.8f, -100f), warm, 9f, 1.0f);
            Lamp(MineCave.Pool + Vector3.up * 2f, new Color(0.4f, 0.8f, 1f), 10f, 1.1f);

            var rng = new System.Random(4);
            foreach (var c in MineCave.Crystals) Crystals(c, rng);
            Make.Shape(PrimitiveType.Cylinder, Geo, "Pool", MineCave.Pool, new Vector3(8.2f, 0.01f, 7f), "Water");

            Rails(MineCave.Rail);
            // Where the cart goes nobody follows.
            Deco("Black", new Vector3(-31f, 1.6f, -50f), new Vector3(5.6f, 4.6f, 4.8f), "Darkness");
            Barrier(new Vector3(-28.9f, -0.5f, -52.8f), new Vector3(-28.5f, 4f, -47.2f));
            Prop("Barrel", new Vector3(5.6f, 0, -35.6f), 0);
            Prop("Crate", new Vector3(-3.4f, 0, -36f), 25);
            Prop("Crate", new Vector3(-11f, 0, -42f), 60);
            Camp();
            Nest();
        }

        /// <summary>Bedrolls, a table, a dead fire. They left in a hurry.</summary>
        void Camp()
        {
            var p = MineCave.Camp;
            for (int i = 0; i < 3; i++)
            {
                float a = 20f + i * 62f;
                var at = p + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 2.5f);
                Deco("Bedroll", at + Vector3.up * 0.06f, new Vector3(0.62f, 0.1f, 1.5f), i % 2 == 0 ? "Olive" : "Blue", a + 70f);
                Deco("Pillow", at + Quaternion.Euler(0, a + 70f, 0) * new Vector3(0, 0.13f, 0.58f), new Vector3(0.5f, 0.1f, 0.3f), "Belly", a + 70f);
            }
            for (int i = 0; i < 7; i++) Make.Shape(PrimitiveType.Sphere, Geo, "FireStone", p + Quaternion.Euler(0, i * 51f, 0) * new Vector3(0, 0.05f, 0.42f), new Vector3(0.2f, 0.14f, 0.17f), "Rock");
            for (int i = 0; i < 3; i++) { var log = Make.Shape(PrimitiveType.Cylinder, Geo, "Log", p + Vector3.up * 0.07f, new Vector3(0.08f, 0.26f, 0.08f), "Bark"); log.transform.localRotation = Quaternion.Euler(84f, i * 60f, 0); }
            Prop("Crate", p + new Vector3(-2.6f, 0, -1.4f), 15);
            Prop("Barrel", p + new Vector3(-2.9f, 0, 0.2f), 0);
            // Something dragged one of them off.
            for (int i = 0; i < 9; i++) Deco("Blood", p + new Vector3(-0.6f - i * 0.42f, 0.03f, -0.8f - i * 0.36f), new Vector3(0.34f - i * 0.018f, 0.012f, 0.24f), "GnashMouth", 40f + i * 13f);
            Sign("GO BACK", new Vector3(2.2f, 1.3f, -63.6f), 0f, 0.3f, new Color(0.7f, 0.1f, 0.08f));
        }

        /// <summary>Where it lives: bones, everywhere.</summary>
        void Nest()
        {
            var rng = new System.Random(9);
            System.Func<float, float, float> r = (a, b) => a + (float)rng.NextDouble() * (b - a);
            var p = MineCave.Nest;
            for (int i = 0; i < 26; i++)
            {
                float a = r(0, 360f), far = r(0.8f, 6.4f);
                var at = p + Quaternion.Euler(0, a, 0) * new Vector3(0, 0.07f, far);
                var bone = Make.Shape(PrimitiveType.Capsule, Geo, "Bone", at, new Vector3(0.07f, r(0.16f, 0.34f), 0.07f), "Teeth");
                bone.transform.localRotation = Quaternion.Euler(r(76f, 98f), r(0, 360f), 0);
            }
            for (int i = 0; i < 5; i++)
            {
                var at = p + Quaternion.Euler(0, i * 73f, 0) * new Vector3(0, 0.13f, 1.6f + i * 0.7f);
                Make.Shape(PrimitiveType.Sphere, Geo, "Skull", at, new Vector3(0.24f, 0.25f, 0.27f), "Teeth");
                foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Sphere, Geo, "Socket", at + Quaternion.Euler(0, i * 73f + 180f, 0) * new Vector3(s * 0.055f, 0.02f, 0.115f), Vector3.one * 0.075f, "Black");
            }
            // The bed: a ring of rubble and old clothes.
            for (int i = 0; i < 16; i++) Make.Shape(PrimitiveType.Sphere, Geo, "NestRing", p + Quaternion.Euler(0, i * 22.5f, 0) * new Vector3(0, 0.12f, 1.5f + i % 3 * 0.12f), new Vector3(r(0.4f, 0.75f), 0.3f, r(0.35f, 0.6f)), i % 5 == 0 ? "Olive" : i % 4 == 0 ? "Leather" : "CaveGround");
        }

        public override bool InCave(Vector3 at) => at.z < -24.6f;
        CaveMesh _cave;
        public override CaveZone CaveAt(Vector3 at) => CaveZone.At(at);
        public override bool InRock(Vector3 at)
        {
            if (at.z >= -25f || _cave == null) return false;
            float rock = at.z > -119f ? _cave.Distance(at) : 99f;
            if (at.z < -114f) rock = Mathf.Min(rock, CaveZone.Rocky(at));
            return at.x < -28.6f && at.z > -56f && at.z < -44f || rock > 0.45f;
        }

        /// <summary>The four caves under the mine, and the lift that goes to all of them.</summary>
        public DeepCaves Under { get; private set; }

        IEnumerable<float> Below()
        {
            Under = DeepCaves.Create(transform);
            var stops = new List<KeyValuePair<string, Pose>> { new KeyValuePair<string, Pose>("MINE", Door(new Vector3(9.6f, 0, -41.4f), new Vector3(0, 0, -45.5f), 0f)) };
            var names = new[] { "RUST", "JUNGLE", "ICE", "EMBER" };
            var roots = new List<Transform>();
            foreach (var z in CaveZone.All)
            {
                var root = new GameObject("Cave " + z.Name).transform;
                root.SetParent(transform, false);
                roots.Add(root);
                stops.Add(new KeyValuePair<string, Pose>(names[z.Depth - 1], Door(z.Station, z.Faces, z.Depth == 1 || z.Depth == 4 ? 0.4f : 0f)));
            }
            var hall = new GameObject("LiftHall").transform;
            hall.SetParent(transform, false);
            var down = Lift.Create(Dynamic, i => i == 0 ? hall : roots[i - 1], stops.ToArray(), true);
            down.Ready = i => { if (!Under.Ready(i)) { Under.Hurry(i); return false; } return true; };
            // Nobody in the mine tries to walk through it.
            var block = new GameObject("Block").AddComponent<UnityEngine.AI.NavMeshObstacle>();
            block.transform.SetParent(hall, false);
            block.transform.localPosition = stops[0].Value.position + Vector3.up * 1.3f;
            block.transform.localRotation = stops[0].Value.rotation;
            block.size = new Vector3(3.5f, 2.6f, 3.5f);
            block.carving = true;
            Stills.Merge(hall, Lights.Painted(), true);
            foreach (var z in CaveZone.All)
            {
                yield return z.Depth * 0.18f;
                var root = roots[z.Depth - 1];
                Dress(z, root);
                var lamps = new List<Stills.Lamp>();
                z.Plan.Shine((at, color, range) => { Color c = color.linear * 1.25f; lamps.Add(new Stills.Lamp { At = at, Light = new Vector3(c.r, c.g, c.b), Range = range }); });
                var cabin = stops[z.Depth].Value;
                lamps.Add(new Stills.Lamp { At = cabin.position + Vector3.up * 2.3f, Light = new Vector3(1.4f, 1.25f, 1f), Range = 5f });
                // Its big pieces go under the root as well.
                var geo = new GameObject("Geo").transform;
                geo.SetParent(root, false);
                for (int i = root.childCount - 1; i >= 0; i--) if (root.GetChild(i) != geo) root.GetChild(i).SetParent(geo, true);
                Stills.Merge(geo, lamps, true);
                // Until it's dug there's nothing behind the gate.
                var shut = new GameObject("Shut");
                shut.transform.SetParent(transform, false);
                shut.transform.localPosition = z.Gate + Vector3.up * 1.8f;
                shut.transform.localRotation = Quaternion.Euler(0, z.GateYaw, 0);
                shut.AddComponent<BoxCollider>().size = new Vector3(5.4f, 5f, 0.5f);
                Make.Box(shut.transform, "Black", Vector3.zero, new Vector3(5f, 4.6f, 0.3f), "Darkness", 0f, false);
                for (int i = 0; i < 4; i++) { var plank = Make.Box(shut.transform, "Plank", new Vector3(0, -1.2f + i * 0.75f, -0.22f), new Vector3(3.6f, 0.24f, 0.07f), "Plank", 0f, false); plank.transform.localRotation = Quaternion.Euler(0, 0, (i % 2 * 2 - 1) * (4f + i * 3f)); }
                Under.Add(z, root, shut);
            }
            var fire = CaveZone.All[3];
            var pool = CaveZone.Pools[2];
            LavaPool.Create(Dynamic, new Vector3(pool.x, pool.y, pool.z), pool.w * 1.05f, () => Before(fire));
        }

        /// <summary>A lift stands here and its door looks over there.</summary>
        static Pose Door(Vector3 at, Vector3 faces, float forward)
        {
            Vector3 d = faces - at;
            d.y = 0f;
            return new Pose(at + d.normalized * forward, Quaternion.LookRotation(-d));
        }

        /// <summary>In front of the lift of a cave, looking into it.</summary>
        public static Pose Before(CaveZone z)
        {
            Vector3 d = z.Faces - z.Station;
            d.y = 0f;
            return new Pose(z.Station + d.normalized * 3.2f, Quaternion.LookRotation(d));
        }


        protected override IEnumerable<float> Finish()
        {
            foreach (float k in Below()) yield return k;
            yield return 0.9f;
            AfterBuild();
            yield return 1f;
        }

        protected override void AfterBuild()
        {
            Dynamic.gameObject.AddComponent<Mine>().Init(this);
            var toys = Toys.Create(Dynamic);
            toys.Marimba(Keys, 90f, Small8);
            toys.Bongos(Drums, 90f, Small8);
            var turn = Quaternion.Euler(0, 150f, 0);
            toys.Bag(Bag + Vector3.up * 2.05f, Bag + turn * new Vector3(0, 2.75f, -0.1f), 150f);
            toys.Tyre(Tree + new Vector3(0.96f, 3.12f, 1.62f), 25f);
            toys.Hoop(Rim, Rim + new Vector3(0.53f, 1.42f, 0), -90f);
            toys.Radio(new Vector3(-11.4f, 0.4f, -2.75f), 70f);
            toys.Robo(new Vector3(-3f, 0, -8f));
            toys.Bubbles(Water);
            var swim = new Bounds(Water.center + Vector3.up * 0.05f, Water.size - new Vector3(0.3f, 0.45f, 0.7f));
            Life.Fishes(swim, "#FF7A1A", "#FFD23A", "#4FB3FF");
        }
    }
}
