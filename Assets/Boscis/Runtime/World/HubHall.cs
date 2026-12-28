using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>The big hall of the lab: walls, benches, the lounge under the sea's window, the test track, the reactor.</summary>
    public partial class HubMap
    {
        // ---------------------------------------------------------------- the big hall

        void Hall()
        {
            Box("Floor", new Vector3(-X, -0.2f, Z0), new Vector3(X, 0f, Z1), "HubTile");
            WallZ("WallW", -X, Z0, Z1, H, "LabWall", new Vector3(DoorA, 3.4f, 3.2f), new Vector3(Window, 5.6f, 3.7f), new Vector3(DoorB, 3.4f, 3.2f));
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

            // Panels along the walls with posts between them, lamps under the roof.
            Panels(true, -X + 0.15f, 90f, new Vector2(Z0, DoorA - 2.15f), new Vector2(DoorA + 2.15f, Window - 2.95f), new Vector2(Window + 2.95f, DoorB - 2.15f), new Vector2(DoorB + 2.15f, Z1));
            Panels(true, X - 0.15f, -90f, new Vector2(Z0, -9.3f), new Vector2(-0.7f, 10.3f), new Vector2(12.7f, Z1));
            Panels(false, Z0 + 0.15f, 0f, new Vector2(-X, -2.45f), new Vector2(2.45f, X));
            Panels(false, Z1 - 0.15f, 180f, new Vector2(-X, X));
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) NoNav(Prop("LabLamp", new Vector3(side * (8.2f + k * 5f), H - 0.02f, -15.4f + i * 9f), 0f, false));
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
            // Trusses carry the roof.
            foreach (float z in new[] { -17.6f, -11.6f, -6.4f, 6.4f, 12.4f }) foreach (int s2 in new[] { -1, 1 })
            {
                var t = Prop("LabTruss", new Vector3(s2 * 8f, H, z), 0f, false);
                t.transform.localScale = new Vector3(2f, 1.2f, 1.2f);
            }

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
            Bench(new Vector3(-9.5f, 0, -14.2f), 0f, 0);
            Bench(new Vector3(9.5f, 0, -14.2f), 0f, 1);
            foreach (var a in new[] { new Vector3(-8.35f, 0.82f, -14.2f), new Vector3(10.7f, 0.82f, -14.1f) }) Arms.Add(a);
            foreach (var p in new[] { new Vector3(-14.7f, 0, -8.15f), new Vector3(14.6f, 0, 2.4f) }) Server(p, p.x < 0 ? 90f : -90f);
            Server(new Vector3(9.2f, 0, -19.2f), 0f); // not next to the staff door: the keypad hangs there
            Prop("Crate", new Vector3(13.7f, 0, -17.8f), 12);
            Prop("Crate", new Vector3(12.9f, 0, -18.7f), 40);
            Prop("Crate", new Vector3(13.6f, 0.5f, -18.1f), 65);
            Prop("Barrel", new Vector3(-15.1f, 0, -15.1f), 0);
            Prop("Barrel", new Vector3(-14.3f, 0, -15.5f), 0);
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
            Solid("PunchStand", Bag, BagYaw, 1f);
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

        /// <summary>Somewhere to do science: what's on it is different on every one.</summary>
        void Bench(Vector3 at, float yaw, int kind)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Prop("LabIsland", at, yaw);
            const float top = 0.82f;
            Prop("Glassware", at + q * new Vector3(kind == 0 ? 0.55f : -0.6f, top, 0.24f), yaw, false);
            Prop("Microscope", at + q * new Vector3(kind == 0 ? -0.35f : 0.35f, top, 0.28f), yaw + 14f, false);
            Prop("Microscope", at + q * new Vector3(kind == 0 ? -1.2f : 1.3f, top, -0.28f), yaw + 170f, false);
            Prop("Glassware", at + q * new Vector3(kind == 0 ? -0.3f : 0.3f, top, -0.3f), yaw + 180f, false).transform.localScale = Vector3.one * 0.85f;
            for (int i = 0; i < 7; i++)
            {
                string mat = new[] { "NeonGreen", "NeonPink", "NeonBlue", "Yellow" }[(i + kind) % 4];
                float x = -1.25f + i * 0.4f, h = 0.12f + i * 5 % 3 * 0.04f;
                Make.Shape(PrimitiveType.Cylinder, Geo, "Juice", at + q * new Vector3(x, 1.335f + h * 0.32f, 0), new Vector3(0.08f, h * 0.32f, 0.08f), mat);
                Make.Shape(PrimitiveType.Cylinder, Geo, "Beaker", at + q * new Vector3(x, 1.335f + h * 0.55f, 0), new Vector3(0.11f, h * 0.55f, 0.11f), "Glass");
            }
            foreach (int s in new[] { -1, 1 }) Prop("Stool", at + q * new Vector3(s * 0.5f, 0, 1.15f), yaw + s * 20f);
        }

        /// <summary>The wall between these places, covered in panels of about 4 m with a post where two of them meet. Its front looks along the yaw.</summary>
        void Panels(bool alongZ, float at, float yaw, params Vector2[] parts)
        {
            foreach (var p in parts)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt((p.y - p.x) / 4f));
                float wide = (p.y - p.x) / n;
                for (int i = 0; i <= n; i++)
                {
                    float a = p.x + i * wide;
                    if (i < n)
                    {
                        var wall = NoNav(Prop("LabWall", alongZ ? new Vector3(at, 0, a + wide * 0.5f) : new Vector3(a + wide * 0.5f, 0, at), yaw));
                        wall.transform.localScale = new Vector3(wide / 4f, H / 6.4f, 1f);
                    }
                    // Not in a corner, where the other wall's panels are.
                    float end = i == 0 ? 0.2f : i == n ? -0.2f : 0f;
                    if (i == 0 && Mathf.Abs(p.x - (alongZ ? Z0 : -X)) < 0.1f || i == n && Mathf.Abs(p.y - (alongZ ? Z1 : X)) < 0.1f) continue;
                    // Nor in front of the big screen and the settings next to it.
                    if (!alongZ && at > Z1 - 1f && a + end > -5.6f && a + end < 10.2f) continue;
                    if (alongZ && at < 0f && a + end > 5.0f && a + end < 10.8f) continue; // or in the big mirror
                    NoNav(Prop("LabPost", alongZ ? new Vector3(at, 0, a + end) : new Vector3(a + end, 0, at), yaw));
                }
            }
        }

        /// <summary>A frame round a doorway 3.4 m wide in a wall along Z (yaw 90) or X (yaw 0).</summary>
        GameObject Arch(Vector3 at, float yaw, float deep = 1f)
        {
            var a = NoNav(Prop("LabArch", at, yaw));
            a.transform.localScale = new Vector3(1f, 1f, deep);
            return a;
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

        /// <summary>Where the fish hangs: on a free bit of the south wall, right of the way out (Hub/Eggs.cs).</summary>
        public static readonly Vector3 FishAt = new Vector3(-4.7f, 1.5f, -19.67f);

        /// <summary>The top of the pedestal the camera stands on (Hub/PeelCam.cs).</summary>
        public static readonly Vector3 CamAt = new Vector3(-9.95f, 0.66f, 14.0f);

        void Boards()
        {
            // Board spots (front = +Z of the pose). Only what you really need: the big screen, the round's settings, the computer.
            var south = Quaternion.Euler(0, 180f, 0);
            BoardSpots["lobby"] = new Pose(new Vector3(0, 2.4f, 15.7f), south);
            BoardSpots["rules"] = new Pose(new Vector3(7.7f, 1.75f, 15.7f), Quaternion.Euler(0, 180f, 0));
            BoardSpots["computer"] = new Pose(new Vector3(-8.1f, 0, 14.6f), Quaternion.Euler(0, 162f, 0));
            var stand = Prop("Plinth", new Vector3(CamAt.x, 0, CamAt.z), 162f);
            stand.transform.localScale = new Vector3(0.82f, CamAt.y, 0.62f);
            Sign("PLAY", new Vector3(0, 5.0f, 15.8f), 180f, 1.0f, new Color(0.45f, 0.75f, 1f));
            // A mirror to check yourself out in, where the wall of boards used to be.
            Mirror.Create(Dynamic, new Vector3(-15.42f, 1.75f, 7.9f), new Vector2(4.6f, 3.1f), 90f, true);
            NoNav(Prop("HallMirror", new Vector3(-15.42f, 1.75f, 7.9f), 90f));
            Lounge();
            TestTrack();
        }

        /// <summary>Somewhere to hang around, on the west side: sofas round a table under a big window.</summary>
        static readonly Vector3 TvAt = new Vector3(-7.9f, 1.5f, -2.5f);
        const float TvSize = 1.3f;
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
            Prop("Fern", new Vector3(-9.2f, 0, -6.2f), 60f, false);
            // The TV, across the table from the big sofa (Hub/Telly.cs).
            var tv = Prop("Telly", TvAt, -90f, false);
            tv.transform.localScale = Vector3.one * TvSize;
            BoxAt("TellyBlock", TvAt + new Vector3(0.05f, 0, 0), new Vector3(3.2f, 1.86f, 0.12f), -90f, "Black", false).GetComponent<Renderer>().enabled = false;
            BoxAt("TellyCabinet", new Vector3(TvAt.x + 0.08f, 0.24f, TvAt.z), new Vector3(3.25f, 0.48f, 0.55f), -90f, "HullDark", false).GetComponent<Renderer>().enabled = false;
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

        static readonly Vector3 Tree = new Vector3(7.4f, 0, 5.4f), Keys = new Vector3(-8.6f, 0, 6.9f), Drums = new Vector3(-8.5f, 0, 4.7f), Bag = new Vector3(13.1f, 0, -11.6f), Rim = new Vector3(14.6f, 2.35f, 6.6f);
        const float Small8 = 0.8f;
        /// <summary>Where the wall is open: to the arcade, to the sea, to the music room.</summary>
        const float DoorA = -12f, Window = -2.5f, DoorB = 12.9f, BagYaw = -35f;
        /// <summary>The robot arms on the benches (HubWing gives them something to do).</summary>
        readonly List<Vector3> Arms = new List<Vector3>();
        /// <summary>Behind the big window over the sofa: where the bubbles go up.</summary>
        static readonly Bounds Water = new Bounds(new Vector3(-17.4f, 2.1f, Window), new Vector3(1.2f, 3.4f, 4.6f));

        /// <summary>A window as long as the wall, over the sofa: the sea is right behind it.</summary>
        void FishTank()
        {
            const float lo = 0.95f, hi = 3.7f, half = 2.8f;
            Box("SeaSill", new Vector3(-16.15f, 0, Window - half), new Vector3(-15.85f, lo, Window + half), "HullDark", false);
            foreach (float y in new[] { lo, hi }) Box("SeaFrame", new Vector3(-16.3f, y - 0.1f, Window - half - 0.2f), new Vector3(-15.62f, y + 0.1f, Window + half + 0.2f), "HullDark", false);
            foreach (int s in new[] { -1, 1 }) Box("SeaFrame", new Vector3(-16.3f, 0, Window + s * (half + 0.08f) - 0.12f), new Vector3(-15.62f, hi, Window + s * (half + 0.08f) + 0.12f), "HullDark", false);
            NoNav(Box("SeaPane", new Vector3(-16.04f, lo, Window - half), new Vector3(-15.98f, hi, Window + half), "SeaGlass"));
            foreach (int s in new[] { -1, 1 }) Deco("SeaGlow", new Vector3(-15.61f, (lo + hi) * 0.5f, Window + s * (half + 0.08f)), new Vector3(0.02f, hi - lo, 0.05f), "LabGlow");
            Lamp(new Vector3(-14.7f, 2.4f, Window), new Color(0.35f, 0.8f, 1f), 6.5f, 1f);
        }

        /// <summary>A bit bigger than a real one, for a ball that's half as big as you. The net is only to look at: the ball goes through.</summary>
        void Hoop()
        {
            const float size = 1.35f;
            Prop("Hoop", Rim, -90f, false).transform.localScale = Vector3.one * size;
            RimRing(Rim);
            Barrier(Rim + new Vector3(0.4f * size, -0.21f * size, -0.9f * size), Rim + new Vector3(0.44f * size, 0.85f * size, 0.9f * size));
            Barrier(Rim + new Vector3(0.22f * size, -0.02f, -0.06f * size), Rim + new Vector3(0.42f * size, 0.02f, 0.06f * size));
        }

        void Sofa(Vector3 at, float yaw, float wide) => Prop("LabSofa", at, yaw).transform.localScale = new Vector3(wide / 3.5f, 1f, 1f);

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
    }
}
