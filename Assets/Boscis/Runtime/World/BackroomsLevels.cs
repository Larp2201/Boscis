using System.Collections.Generic;
using UnityEngine;
using Rng = System.Random;

namespace Boscis
{
    /// <summary>Level 1, the Habitable Zone: a warehouse nobody filled and nobody emptied. Racks, pillars, puddles, mist along the floor, and lights that give up now and then.</summary>
    public class ZoneMap : LevelMap
    {
        const float X = 38f, Z = 27f, H = 6.4f;

        protected override void BuildGeometry()
        {
            Air("backrooms_zone", new Color(0.30f, 0.33f, 0.36f), new Color(0.40f, 0.43f, 0.46f), new Color(0.34f, 0.37f, 0.40f), 6f, 46f, 0.16f);
            var rng = new Rng(101);
            Box("Floor", V(-X, -0.3f, -Z), V(X, 0, Z), "Concrete");
            NoNav(Box("Ceiling", V(-X, H, -Z), V(X, H + 0.3f, Z), "PipeWall"));
            foreach (int s in new[] { -1, 1 }) { WallX("Outer", s * Z, -X, X, H, "Concrete"); WallZ("Outer", s * X, -Z, Z, H, "Concrete"); }
            // Beams, pipes and pillars.
            for (float x = -30f; x <= 30f; x += 12f)
            {
                NoNav(Box("Beam", V(x - 0.2f, H - 0.55f, -Z), V(x + 0.2f, H, Z), "PipeSteel", false, false));
                for (float z = -18f; z <= 18f; z += 12f)
                {
                    Box("Pillar", V(x - 0.35f, 0, z - 0.35f), V(x + 0.35f, H, z + 0.35f), "Concrete", false);
                    Deco("Band", V(x, 0.62f, z), V(0.73f, 0.22f, 0.73f), "LineYellow"); Deco("Band", V(x, 0.36f, z), V(0.73f, 0.16f, 0.73f), "Black");
                }
            }
            foreach (float z in new[] { -24.6f, -9f, 9f, 24.6f }) { Tube(V(-X, H - 0.8f, z), V(X, H - 0.8f, z), 0.13f, "PipeSteel"); Tube(V(-X, H - 1.1f, z + 0.35f), V(X, H - 1.1f, z + 0.35f), 0.07f, "PipeRed"); }
            // Walls in the middle of nowhere, so you never see all of it.
            WallZ("Wall", -12f, -Z, -5f, H, "Concrete", V(-21f, 3f, 2.6f), V(-9f, 2f, 2.6f)); WallZ("Wall", 12f, 5f, Z, H, "Concrete", V(21f, 3f, 2.6f), V(9f, 2f, 2.6f));
            WallX("Wall", 3f, -X, -20f, H, "Concrete", V(-33f, 2f, 2.6f)); WallX("Wall", -3f, 20f, X, H, "Concrete", V(33f, 2f, 2.6f));
            // Racks in rows, with gaps to slip through.
            foreach (float z in new[] { -22f, -14.5f, -7.5f, 7.5f, 14.5f, 22f })
                for (float x = -34f; x <= 34f; x += 2.85f)
                {
                    if (Mathf.Abs(x + 12f) < 2.2f || Mathf.Abs(x - 12f) < 2.2f || Mathf.Repeat(x + 30f, 12f) < 1.9f || Mathf.Repeat(x + 30f, 12f) > 10.1f) continue;
                    if (rng.NextDouble() < 0.36 || x > 26f && z > 18f || x < -26f && z < -18f) continue;
                    NoNav(Prop("PalletRack", V(x, 0, z), rng.Next(2) * 180f));
                }
            // What was never picked up.
            string[] left = { "KitCrate", "SupplyCrate", "KitPallet", "KitBarrel", "KitCone", "KitPallet", "SupplyCrate", "KitBarrel" };
            for (int i = 0; i < 30; i++)
            {
                Vector3 p = V((float)rng.NextDouble() * 66f - 33f, 0, (rng.Next(5) - 2) * 9f + (float)rng.NextDouble() * 3f - 1.5f);
                if (Mathf.Repeat(p.x + 30f, 12f) < 1.6f || Mathf.Repeat(p.x + 30f, 12f) > 10.4f || (p - V(-34, 0, -24)).magnitude < 6f || (p - V(34, 0, 24)).magnitude < 5f || Mathf.Abs(p.z) < 4f && Mathf.Abs(p.x) > 20f) continue;
                string m = left[i % left.Length];
                float yaw = rng.Next(360);
                NoNav(Prop(m, p, yaw));
                if (m == "KitPallet") for (int k = 1; k < 2 + i % 4; k++) NoNav(Prop(m, p + V(0, k * 0.142f, 0), yaw + k * 3f));
            }
            NoNav(Prop("WorkBench", V(-37f, 0, -12f), 90f)); NoNav(Prop("PowerCabinet", V(-37.2f, 0, -7f), 90f)); NoNav(Prop("PowerCabinet", V(37.2f, 0, 10f), -90f)); NoNav(Prop("WorkBench", V(37f, 0, 14f), -90f));
            NoNav(Prop("KitExtinguisher", V(-11.6f, 0.9f, -14f), 90f, false)); NoNav(Prop("KitMedBox", V(11.6f, 1.2f, 15f), -90f, false));
            for (int i = 0; i < 16; i++) Puddle(V((float)rng.NextDouble() * 68f - 34f, 0, (float)rng.NextDouble() * 48f - 24f), 0.7f + (float)rng.NextDouble() * 1.4f, rng);
            // The lights hang on wires; a third of them is dead.
            for (float x = -30f; x <= 30f; x += 6f)
                for (float z = -22.5f; z <= 22.5f; z += 7.5f)
                {
                    bool on = rng.Next(3) != 0;
                    foreach (int s in new[] { -1, 1 }) Tube(V(x + s * 0.7f, 4.6f, z), V(x + s * 0.7f, H, z), 0.008f, "Black");
                    Deco("Shade", V(x, 4.62f, z), V(1.7f, 0.06f, 0.34f), "PipeSteel"); Deco("LightPanel", V(x, 4.57f, z), V(1.6f, 0.05f, 0.24f), on ? "Light" : "HullDark");
                }
            foreach (var l in new[] { V(-30, 4f, -20), V(-24, 4f, 9), V(-6, 4f, -9), V(0, 4f, 15), V(12, 4f, -16), V(18, 4f, 7), V(30, 4f, 21), V(30, 4f, -12) }) Lamp(l, new Color(0.88f, 0.96f, 1f), 14f, 1.1f);

            Spawn = new Pose(V(-34f, 0, -24f), Quaternion.Euler(0, 45f, 0));
            Exit = new Pose(V(34.5f, 0, 26.6f), Quaternion.Euler(0, 180f, 0));
            foreach (var p in new[] { V(-33, 0, -24), V(-30, 0, -25), V(-35, 0, -20), V(-27, 0, -25), V(-18, 0, -11), V(-6, 0, -18), V(6, 0, -25), V(18, 0, -18), V(30, 0, -11), V(-30, 0, 11), V(-18, 0, 18), V(0, 0, 0) }) RunnerSpawns.Add(p);
            foreach (var p in new[] { V(24, 0, 18), V(24, 0, -11), V(-18, 0, 11), V(0, 0, 18) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { V(0, 0, 0), V(-24, 0, 11), V(24, 0, -11), V(0, 0, 18), V(-6, 0, -18) }) HillSpots.Add(p);
            foreach (var p in new[] { V(-35, 0.05f, 25), V(-24, 0.05f, 11), V(-6, 0.05f, 25), V(-4, 0.05f, 11), V(6, 0.05f, -11), V(18, 0.05f, -25), V(35, 0.05f, -25), V(33, 0.05f, -7), V(18, 0.05f, 11), V(-6, 0.05f, -25), V(24, 0.05f, 0) }) ItemSpots.Add(p);
        }

        void Puddle(Vector3 at, float r, Rng rng)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = (float)rng.NextDouble() * 6.28f;
                Make.Shape(PrimitiveType.Cylinder, Geo, "Puddle", at + V(Mathf.Cos(a) * r * 0.5f, 0.004f + k * 0.0015f, Mathf.Sin(a) * r * 0.5f), V(r * (1.2f + k * 0.25f), 0.002f, r * (0.8f + k * 0.2f)), "WaterStill").transform.localRotation = Quaternion.Euler(0, a * 57f, 0);
            }
        }
    }

    /// <summary>Level 3, the Electrical Station: brick corridors, halls full of humming transformers, and four big switches somebody turned off.</summary>
    public class PowerMap : LevelMap
    {
        const int N = 15;
        const float C = 4.4f, H = 3.7f, Half = N * C * 0.5f;
        static Vector3 At(int i, int j) => V((i + 0.5f) * C - Half, 0, (j + 0.5f) * C - Half);

        protected override void BuildGeometry()
        {
            Air("backrooms_power", new Color(0.10f, 0.09f, 0.08f), new Color(0.38f, 0.34f, 0.30f), new Color(0.11f, 0.10f, 0.09f), 4f, 30f, 0.12f);
            Far = 60f;
            var rng = new Rng(33);
            var open = Maze(N, rng, 16);
            int[][] halls = { new[] { 5, 5, 9, 9 }, new[] { 1, 10, 4, 13 }, new[] { 10, 1, 13, 4 } };
            foreach (var h in halls) for (int i = h[0]; i <= h[2]; i++) for (int j = h[1]; j <= h[3]; j++) open[i, j] = true;
            System.Func<int, int, bool> hall = (i, j) => { foreach (var h in halls) if (i >= h[0] && i <= h[2] && j >= h[1] && j <= h[3]) return true; return false; };
            Box("Floor", V(-Half, -0.3f, -Half), V(Half, 0, Half), "PipeFloor");
            NoNav(Box("Ceiling", V(-Half, H, -Half), V(Half, H + 0.3f, Half), "PipeWall"));
            Rock(open, C, H, (i, j) => (i + j) / 6 % 2 == 0 ? "PipeBrick" : "PipeWall");
            for (int i = 1; i < N - 1; i++)
                for (int j = 1; j < N - 1; j++)
                {
                    if (!open[i, j]) continue;
                    Vector3 c = At(i, j);
                    // Cables and pipes run along under the ceiling from room to room.
                    if (open[i + 1, j]) for (int k = 0; k < 3; k++) Tube(c + V(0, H - 0.2f - k * 0.13f, 1.7f - k * 0.05f), c + V(C, H - 0.2f - k * 0.13f, 1.7f - k * 0.05f), 0.035f + k * 0.012f, k == 0 ? "Rubber" : k == 1 ? "PipeRed" : "PipeSteel");
                    if (open[i, j + 1]) for (int k = 0; k < 3; k++) Tube(c + V(1.7f - k * 0.05f, H - 0.23f - k * 0.13f, 0), c + V(1.7f - k * 0.05f, H - 0.23f - k * 0.13f, C), 0.035f + k * 0.012f, k == 0 ? "Rubber" : k == 1 ? "PipeGreen" : "PipeSteel");
                    bool big = hall(i, j);
                    if (big ? (i + j) % 2 == 0 : rng.Next(100) < 42 || i + j == 2 || i + j == 2 * N - 4)
                    {
                        Prop("WarnLight", c + V(0, H, 0), 0f, false);
                        Lamp(c + V(0, H - 0.7f, 0), new Color(1f, 0.74f, 0.42f), big ? 11f : 9f, big ? 1.5f : 1.8f);
                    }
                    if (big || rng.Next(100) > 34) continue;
                    // Something against a wall.
                    foreach (int d in new[] { 0, 1, 2, 3 })
                    {
                        Vector3 way = Quaternion.Euler(0, d * 90f, 0) * Vector3.forward;
                        if (open[i + Mathf.RoundToInt(way.x), j + Mathf.RoundToInt(way.z)]) continue;
                        NoNav(Prop(new[] { "PowerCabinet", "KitBarrel", "ServerRack", "PowerCabinet", "KitCrate" }[rng.Next(5)], c + way * (C * 0.5f - 0.55f), d * 90f + 180f));
                        break;
                    }
                }
            // The halls: transformers in rows, cages of cabinets round them.
            foreach (var h in halls)
            {
                Vector3 a = At(h[0], h[1]), b = At(h[2], h[3]), m = (a + b) * 0.5f;
                int n = h == halls[0] ? 2 : 1;
                for (int x = -n; x <= n; x++) for (int z = -1; z <= 1; z += 2) if (n == 2 || x != 0) NoNav(Prop("Transformer", m + V(x * 4.6f, 0, z * 3.4f), z > 0 ? 180f : 0f));
                foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 3; k++) NoNav(Prop("ServerRack", V(s > 0 ? b.x + 1.65f : a.x - 1.65f, 0, m.z + (k - 1) * 0.85f), s > 0 ? -90f : 90f));
                Deco("Line", m + V(0, 0.006f, 0), V(b.x - a.x, 0.008f, 0.12f), "LineYellow");
            }
            NoNav(Prop("ControlDesk", At(7, 5) + V(0, 0, -1.2f), 0f));
            // The switches: far from each other, on a wall.
            foreach (var w in new[] { new Vector2Int(1, 7), new Vector2Int(13, 11), new Vector2Int(5, 1), new Vector2Int(9, 13) }) Lever(open, w);
            Spawn = new Pose(At(1, 1), Quaternion.Euler(0, open[2, 1] ? 90f : 0f, 0));
            Exit = new Pose(At(13, 13), Quaternion.Euler(0, open[12, 13] ? -90f : 180f, 0));
            var free = new List<Vector3>();
            for (int i = 1; i < N - 1; i += 2) for (int j = 1; j < N - 1; j += 2) if (!hall(i, j) && i + j > 2 && i + j < 26) free.Add(At(i, j));
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(free[k * 7 % free.Count]);
            foreach (var p in new[] { At(7, 7), At(12, 2) + V(0, 0, 0), At(2, 12), At(11, 7) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { At(7, 7), At(2, 12), At(12, 2), At(7, 13), At(13, 7) }) HillSpots.Add(p);
            for (int k = 0; k < 9; k++) ItemSpots.Add(free[(k * 5 + 2) % free.Count] + V(0.9f, 0.05f, 0.9f));
        }

        void Lever(bool[,] open, Vector2Int near)
        {
            for (int ring = 0; ring < 5; ring++)
                for (int i = near.x - ring; i <= near.x + ring; i++)
                    for (int j = near.y - ring; j <= near.y + ring; j++)
                    {
                        if (i < 1 || j < 1 || i > N - 2 || j > N - 2 || !open[i, j]) continue;
                        for (int d = 0; d < 4; d++)
                        {
                            Vector3 way = Quaternion.Euler(0, d * 90f, 0) * Vector3.forward;
                            if (open[i + Mathf.RoundToInt(way.x), j + Mathf.RoundToInt(way.z)]) continue;
                            Vector3 p = At(i, j) + way * (C * 0.5f - 0.02f);
                            bool taken = false;
                            foreach (var l in Levers) if ((l.position - p).magnitude < 6f) taken = true;
                            if (taken) continue;
                            // Whatever stood there makes room.
                            foreach (Transform t in Geo) if ((t.name == "PowerCabinet" || t.name == "KitBarrel" || t.name == "ServerRack" || t.name == "KitCrate") && (V(t.localPosition.x, 0, t.localPosition.z) - V(p.x, 0, p.z)).magnitude < 1.4f) t.localPosition += Vector3.down * 40f;
                            Levers.Add(new Pose(p + V(0, 1.3f, 0), Quaternion.Euler(0, d * 90f + 180f, 0)));
                            return;
                        }
                    }
        }
    }

    /// <summary>Level 4, the Abandoned Office: forty desks, forty screens, nobody. Quiet enough to hear the lights.</summary>
    public class OfficeMap : LevelMap
    {
        const float X = 27f, Z = 20f, H = 3.1f;

        protected override void BuildGeometry()
        {
            Air("backrooms_office", new Color(0.72f, 0.76f, 0.78f), new Color(0.66f, 0.68f, 0.68f), new Color(0.70f, 0.74f, 0.76f), 9f, 52f, 0.24f);
            var rng = new Rng(4);
            Box("Floor", V(-X, -0.3f, -Z), V(X, 0, Z), "OfficeCarpet");
            NoNav(Box("Ceiling", V(-X, H, -Z), V(X, H + 0.3f, Z), "Ceiling"));
            WallX("Outer", Z, -X, X, H, "Wall"); WallX("Outer", -Z, -X, X, H, "Wall"); WallZ("Outer", X, -Z, Z, H, "Wall"); WallZ("Outer", -X, -Z, Z, H, "Wall");
            // Windows, and behind them only white.
            for (float x = -24f; x <= 7f; x += 3.1f) Pane(V(x, 1.65f, -Z + 0.16f), true);
            for (float z = -16f; z <= 6f; z += 3.1f) Pane(V(-X + 0.16f, 1.65f, z), false);
            // The rooms along the back and on the right.
            WallX("Wall", 9f, -X, 12f, H, "Wall", V(-23f, 1.2f, 2.15f), V(-12f, 1.2f, 2.15f), V(-1f, 1.2f, 2.15f), V(8f, 1.6f, 2.3f));
            foreach (float x in new[] { -18f, -7f, 4f }) WallZ("Wall", x, 9f, Z, H, "Wall", x == -7f ? V(17f, 1.1f, 2.15f) : V(0, 0, 0));
            WallZ("Wall", 12f, -Z, 9f, H, "Wall", V(-15f, 1.2f, 2.15f), V(-2f, 1.6f, 2.3f), V(5f, 1.2f, 2.15f));
            WallX("Wall", -9f, 12f, X, H, "Wall", V(24f, 1.1f, 2.15f)); WallX("Wall", 2f, 12f, X, H, "Wall", V(15f, 1.1f, 2.15f));
            WallX("Wall", 9f, 12f, X, H, "Wall", V(19f, 1.6f, 2.3f));
            // The desks: back to back in blocks, walls of cloth between them.
            foreach (float bx in new[] { -18.5f, -4.5f })
                foreach (float bz in new[] { -13.5f, -6.8f, 0f })
                    for (int k = 0; k < 6; k++)
                    {
                        float x = bx + (k - 2.5f) * 1.66f;
                        NoNav(Prop("Partition", V(x, 0, bz), 0f));
                        foreach (int s in new[] { -1, 1 })
                        {
                            if (k < 6) NoNav(Prop("Partition", V(x - 0.83f, 0, bz + s * 0.85f), 90f));
                            if (k == 5) NoNav(Prop("Partition", V(x + 0.83f, 0, bz + s * 0.85f), 90f));
                            NoNav(Prop("OfficeDesk", V(x, 0, bz + s * 0.06f), s > 0 ? 0f : 180f));
                            if (rng.Next(6) != 0) NoNav(Prop("OfficeChair", V(x + (float)rng.NextDouble() * 0.3f - 0.15f, 0, bz + s * (1.15f + (float)rng.NextDouble() * 0.5f)), (s > 0 ? 180f : 0f) + rng.Next(80) - 40f));
                        }
                    }
            foreach (float z in new[] { -17.6f, -10.2f, -3.4f, 3.6f }) NoNav(Prop("HousePlant", V(-11.5f, 0, z), z * 40f));
            for (int k = 0; k < 6; k++) NoNav(Prop("FilingCabinet", V(4.2f + k * 0.48f, 0, 8.82f), 180f));
            NoNav(Prop("WaterCooler", V(11.78f, 0, -6f), -90f)); NoNav(Prop("WaterCooler", V(-26.8f, 0, 7.6f), 90f));
            // A meeting room, two offices, the kitchen, the copies, the servers.
            NoNav(Prop("LunchTable", V(-22.5f, 0, 14.5f), 90f)); for (int k = 0; k < 6; k++) NoNav(Prop("OfficeChair", V(-22.5f + (k % 2 == 0 ? -1.4f : 1.4f), 0, 13.2f + k / 2 * 1.2f), k % 2 == 0 ? 90f : -90f));
            Deco("Board", V(-22.5f, 1.6f, Z - 0.18f), V(2.6f, 1.2f, 0.04f), "White"); Deco("BoardFrame", V(-22.5f, 1.6f, Z - 0.165f), V(2.7f, 1.3f, 0.03f), "Metal");
            foreach (float x in new[] { -12.5f, -1.5f })
            {
                NoNav(Prop("KitDesk", V(x, 0, 16.6f), 180f)); NoNav(Prop("OfficeChair", V(x, 0, 18f), 170f)); NoNav(Prop("KitBookshelf", V(x + 4f, 0, 19.6f), 180f)); NoNav(Prop("KitArmchair", V(x - 3.6f, 0, 12f), 60f));
                NoNav(Prop("HousePlant", V(x + 4.6f, 0, 10f), 0f)); Prop("WallPicture", V(x - 1.5f, 1.6f, 19.83f), 180f, false);
            }
            NoNav(Prop("KitchenUnits", V(26.75f, 0, -4f), -90f)); NoNav(Prop("Vending", V(13f, 0, -8.4f), 0f)); NoNav(Prop("LunchTable", V(18.5f, 0, -4.5f), 0f)); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) NoNav(Prop("KitchenChair", V(18f + k * 1.2f, 0, -4.5f + s * 1.15f), s > 0 ? 180f : 0f));
            for (int k = 0; k < 5; k++) NoNav(Prop("ServerRack", V(17f + k * 1.8f, 0, 4.2f + k % 2 * 2.4f), 180f));
            NoNav(Prop("PantryShelf", V(20f, 0, -19.6f), 0f)); NoNav(Prop("PantryShelf", V(18.4f, 0, -19.6f), 0f)); NoNav(Prop("KitShelf", V(26.6f, 0, -15f), -90f)); NoNav(Prop("KitCrate", V(23.5f, 0, -18.8f), 20f)); NoNav(Prop("OldTower", V(15f, 0, -18.6f), 40f)); NoNav(Prop("OldMonitor", V(15.8f, 0, -18.4f), 10f));
            NoNav(Prop("HomeSofa", V(22.5f, 0, 19.2f), 180f)); NoNav(Prop("KitDesk", V(8f, 0, 15.2f), 0f)); NoNav(Prop("OfficeChair", V(8.1f, 0, 14f), 10f)); NoNav(Prop("KitTallClock", V(14f, 0, 19.2f), 180f)); NoNav(Prop("HousePlant", V(26f, 0, 10.2f), 0f));
            for (float x = -24.8f; x <= 25f; x += 3.1f)
                for (float z = -17.6f; z <= 18f; z += 3.55f)
                    Deco("LightPanel", V(x, H - 0.02f, z), V(1.2f, 0.04f, 0.6f), rng.Next(7) == 0 ? "HullDark" : "Light");
            foreach (var l in new[] { V(-20, 2.6f, -12), V(-4, 2.6f, -12), V(-12, 2.6f, 0), V(5, 2.6f, 2), V(19, 2.6f, -5), V(-12, 2.6f, 15), V(16, 2.6f, 14), V(20, 2.6f, -14) }) Lamp(l, new Color(0.94f, 1f, 0.98f), 11f, 0.8f);

            Spawn = new Pose(V(8f, 0, 18.5f), Quaternion.Euler(0, 180f, 0));
            Exit = new Pose(V(26.4f, 0, -11f), Quaternion.Euler(0, -90f, 0));
            foreach (var p in new[] { V(6.5f, 0, 18), V(9.5f, 0, 18), V(6, 0, 12), V(10, 0, 12), V(20, 0, 16), V(-11.5f, 0, -8), V(3, 0, -17), V(9, 0, -10), V(-25, 0, -10.2f), V(-25, 0, 4), V(9, 0, 4), V(15, 0, 12) }) RunnerSpawns.Add(p);
            foreach (var p in new[] { V(-25, 0, -17), V(14, 0, -15), V(-11.5f, 0, 6), V(-25, 0, 11) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { V(-11.5f, 0, -5), V(8, 0, -14), V(18, 0, 14), V(-24, 0, 6), V(8, 0, 3) }) HillSpots.Add(p);
            foreach (var p in new[] { V(-25.5f, 0.05f, 18.5f), V(-9f, 0.05f, 18.5f), V(2.5f, 0.05f, 18.5f), V(15f, 0.05f, -4f), V(-25.5f, 0.05f, -18.6f), V(10.5f, 0.05f, -18.6f), V(25f, 0.05f, 4f), V(-11.6f, 0.05f, -17f), V(-25.8f, 0.05f, 2.6f) }) ItemSpots.Add(p);
        }

        void Pane(Vector3 at, bool x)
        {
            Deco("Pane", at, x ? V(2.3f, 1.5f, 0.03f) : V(0.03f, 1.5f, 2.3f), "Light");
            foreach (int s in new[] { -1, 1 })
            {
                Deco("Frame", at + V(0, s * 0.78f, 0), x ? V(2.46f, 0.08f, 0.1f) : V(0.1f, 0.08f, 2.46f), "Metal");
                Deco("Frame", at + (x ? V(s * 1.19f, 0, 0) : V(0, 0, s * 1.19f)), x ? V(0.08f, 1.6f, 0.1f) : V(0.1f, 1.6f, 0.08f), "Metal");
            }
            Deco("Frame", at, x ? V(0.05f, 1.5f, 0.08f) : V(0.08f, 1.5f, 0.05f), "Metal");
        }
    }

    /// <summary>Level 5, the Terror Hotel: green wallpaper, a red carpet, rooms on both sides. Most doors are locked, some aren't.</summary>
    public class HotelMap : LevelMap
    {
        const float H = 3.2f, W = 1.6f, Rx = 6f, Rz = 6.6f; // half a corridor; a room is Rx wide and Rz deep
        static readonly float[] Rows = { -16.4f, 0f, 16.4f };
        const float X0 = -31f, X1 = 31f;

        protected override void BuildGeometry()
        {
            Air("backrooms_hotel", new Color(0.16f, 0.10f, 0.07f), new Color(0.50f, 0.40f, 0.32f), new Color(0.17f, 0.11f, 0.08f), 5f, 36f, 0.14f);
            var rng = new Rng(55);
            float z1 = Rows[2] + W + Rz + 0.3f;
            Box("Floor", V(X0 - 13f, -0.3f, -z1), V(X1 + 0.3f, 0, z1), "Carpet");
            NoNav(Box("Ceiling", V(X0 - 13f, H, -z1), V(X1 + 0.3f, H + 0.3f, z1), "MallWall"));
            foreach (float z in Rows) Deco("Runner", V((X0 + X1) * 0.5f, 0.008f, z), V(X1 - X0, 0.012f, W * 1.6f), "RedCarpet");
            // The cross corridors at both ends and in the middle.
            float[] cross = { X0 + W, 0f, X1 - W };
            foreach (float x in cross) Deco("Runner", V(x, 0.006f, 0), V(W * 1.6f, 0.012f, Rows[2] * 2f), "RedCarpet");
            WallZ("Hall", X1, -z1, z1, H, "HotelWall"); WallZ("Hall", X0, -z1, z1, H, "HotelWall", V(0f, 5f, 2.7f)); Wainscot(false, X1 - 0.16f, Rows[0] - W, Rows[2] + W, null); Wainscot(false, X0 + 0.16f, Rows[0] - W, Rows[2] + W, V(0, 5.2f, 0));
            int number = 1;
            for (int row = 0; row < 3; row++)
                foreach (int side in new[] { -1, 1 })
                {
                    float wall = Rows[row] + side * W, back = wall + side * Rz;
                    bool outer = row == 0 && side < 0 || row == 2 && side > 0;
                    for (int half = 0; half < 2; half++)
                    {
                        float a = outer && half == 0 ? X0 : half == 0 ? cross[0] + W : W, b = outer && half == 1 ? X1 : half == 0 ? -W : cross[2] - W;
                        if (outer) { a = half == 0 ? X0 : 0f; b = half == 0 ? 0f : X1; }
                        int n = Mathf.FloorToInt((b - a) / Rx);
                        float w = (b - a) / n;
                        var doors = new List<Vector3>();
                        for (int k = 0; k < n; k++)
                        {
                            float x = a + (k + 0.5f) * w;
                            bool open = rng.Next(100) < 42;
                            float dx = x + (k % 2 == 0 ? -1.4f : 1.4f);
                            if (open) doors.Add(V(dx, 1.0f, 2.1f));
                            Room(x, w, wall, side, dx, open, number++, rng);
                            if (k > 0) WallBetween(a + k * w, wall, back);
                        }
                        WallX("Hall", wall, a, b, H, "HotelWall", doors.ToArray());
                        Wainscot(true, wall - side * 0.16f, a, b, doors);
                        if (!outer) { WallBetween(a, wall, back); WallBetween(b, wall, back); foreach (int e in new[] { 0, 1 }) Wainscot(false, (e == 0 ? a - 0.16f : b + 0.16f), Mathf.Min(wall, back), Mathf.Max(wall, back), null); }
                    }
                    if (outer) WallX("Back", back, X0, X1, H, "HotelWall"); else if (side > 0) { WallX("Back", back + 0.05f, cross[0] + W, -W, H, "HotelWall"); WallX("Back", back + 0.05f, W, cross[2] - W, H, "HotelWall"); }
                }
            for (float x = X0 + 3f; x < X1; x += 5.6f) foreach (float z in Rows) { Deco("Shade", V(x, H - 0.08f, z), V(0.42f, 0.10f, 0.42f), "LampLight"); }
            int lamp = 0;
            foreach (float z in Rows) for (float x = -25f; x < 30f; x += 12.4f) if (lamp++ % 5 != 3) Lamp(V(x, 2.6f, z), new Color(1f, 0.74f, 0.44f), 9.5f, 1.5f);
            Lobby();

            Spawn = new Pose(V(X0 - 7f, 0, -4.5f), Quaternion.Euler(0, 60f, 0));
            Exit = new Pose(V(X1 - W, 0, Rows[2] + W - 0.3f), Quaternion.Euler(0, 180f, 0));
            foreach (var p in new[] { V(X0 - 7, 0, -3), V(X0 - 5, 0, -5), V(X0 - 4, 0, 4), V(X0 - 9, 0, 5), V(X0 + 1.6f, 0, -9), V(X0 + 1.6f, 0, 9), V(-10, 0, 0), V(-15, 0, Rows[0]), V(-15, 0, Rows[2]), V(0, 0, 8), V(0, 0, -8), V(12, 0, Rows[0]) }) RunnerSpawns.Add(p);
            foreach (var p in new[] { V(20, 0, 0), V(24, 0, Rows[2]), V(26, 0, Rows[0]), V(0, 0, Rows[2]) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { V(0, 0, 0), V(-16, 0, Rows[2]), V(16, 0, Rows[0]), V(X0 - 6, 0, 0), V(X1 - W, 0, 0) }) HillSpots.Add(p);
            // The rooms that are open; Room() filled the list.
            for (int i = ItemSpots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = ItemSpots[i]; ItemSpots[i] = ItemSpots[j]; ItemSpots[j] = t; }
        }

        void WallBetween(float x, float a, float b) => Box("Wall", V(x - 0.1f, 0, Mathf.Min(a, b)), V(x + 0.1f, H, Mathf.Max(a, b)), "HotelWall", false);

        /// <summary>Dark wood up to your waist, with a gap at every door.</summary>
        void Wainscot(bool alongX, float at, float from, float to, List<Vector3> gaps)
        {
            float cur = from;
            var g = new List<Vector3>(gaps ?? new List<Vector3>());
            g.Sort((p, q) => p.x.CompareTo(q.x));
            g.Add(V(to + 0.5f, 1f, 0));
            foreach (var d in g)
            {
                float end = Mathf.Min(to, d.x - d.y * 0.5f - 0.08f);
                if (end - cur > 0.1f)
                    foreach (var part in new[] { V(0.45f, 0.90f, 0.05f), V(0.93f, 0.07f, 0.10f), V(0.08f, 0.16f, 0.08f) })
                        Deco("Panel", alongX ? V((cur + end) * 0.5f, part.x, at) : V(at, part.x, (cur + end) * 0.5f), alongX ? V(end - cur, part.y, part.z) : V(part.z, part.y, end - cur), "DarkWood");
                cur = d.x + d.y * 0.5f + 0.08f;
            }
        }
        void Wainscot(bool alongX, float at, float from, float to, Vector3 gap) => Wainscot(alongX, at, from, to, new List<Vector3> { gap });

        void Room(float x, float w, float wall, int side, float dx, bool open, int number, Rng rng)
        {
            float face = side > 0 ? 180f : 0f; // which way the door looks: into the corridor
            Vector3 front = V(dx, 0, wall - side * 0.17f);
            // The door: shut and locked, or standing open into the room.
            if (!open) Prop("RoomDoor", front + V(side > 0 ? -0.455f : 0.455f, 0, 0), face, false);
            else Prop("RoomDoor", V(dx + (side > 0 ? -0.5f : 0.5f), 0, wall + side * 0.16f), side * 83f, false);
            Deco("Plate", front + V(side > 0 ? 0.72f : -0.72f, 1.55f, side * 0.0f), V(0.17f, 0.11f, 0.02f), "Brass");
            Sign(number.ToString(), front + V(side > 0 ? 0.72f : -0.72f, 1.55f, -side * 0.015f), face, 0.07f, new Color(0.12f, 0.07f, 0.03f));
            Prop("WallLamp", V(dx + (dx > x ? -1.75f : 1.75f), 1.85f, wall - side * 0.15f), face, false);
            if (!open) return;
            Vector3 c = V(x, 0, wall + side * Rz * 0.5f), back = V(0, 0, side);
            float bed = dx > x ? -1f : 1f;
            NoNav(Prop("KitBed", c + V(bed * (w * 0.5f - 1.0f), 0, side * 1.9f), side > 0 ? 180f : 0f)); NoNav(Prop("Nightstand", c + V(bed * (w * 0.5f - 1.85f), 0, side * 3.0f), side > 0 ? 180f : 0f)); Prop("TableLamp", c + V(bed * (w * 0.5f - 1.85f), 0.51f, side * 2.8f), 0f, false);
            Deco("Rug", c + V(0, 0.007f, side * 0.4f), V(2.2f, 0.012f, 1.6f), "Oxblood");
            NoNav(Prop("Wardrobe", c + V(-bed * (w * 0.5f - 0.15f), 0, side * 1.6f), bed > 0 ? 90f : -90f));
            switch (number % 4)
            {
                case 0: NoNav(Prop("KitWingChair", c + V(-bed * 1.6f, 0, side * 2.6f), side > 0 ? 200f : 20f)); break;
                case 1: NoNav(Prop("Dresser", c + V(-bed * 0.3f, 0, side * (Rz * 0.5f - 0.1f)), side > 0 ? 180f : 0f)); break;
                case 2: NoNav(Prop("KitSmallTelly", c + V(-bed * 0.3f, 0, side * (Rz * 0.5f - 0.5f)), side > 0 ? 180f : 0f)); break;
                default: NoNav(Prop("KitWheelchair", c + V(-bed * 1.5f, 0, side * 2.3f), side > 0 ? 200f : 20f)); break;
            }
            Prop("WallPicture", c + V(bed * (w * 0.5f - 1f), 1.75f, side * (Rz * 0.5f - 0.02f)), side > 0 ? 180f : 0f, false);
            if (number % 2 == 0) Lamp(c + V(0, 1.6f, side * 1.5f), new Color(1f, 0.62f, 0.32f), 6f, 1.2f);
            ItemSpots.Add(c + V(0, 0.05f, side * 1.2f));
        }

        void Lobby()
        {
            float x0 = X0 - 12.7f, x1 = X0 - 0.15f, z = 8f;
            WallZ("Lobby", x0, -z, z, H, "HotelWall"); WallX("Lobby", z, x0, x1, H, "HotelWall"); WallX("Lobby", -z, x0, x1, H, "HotelWall");
            Wainscot(false, x0 + 0.16f, -z, z, null); Wainscot(true, z - 0.16f, x0, x1, null); Wainscot(true, -z + 0.16f, x0, x1, null);
            Deco("Rug", V(X0 - 6f, 0.007f, 0), V(9f, 0.012f, 10f), "RoyalRed");
            NoNav(Prop("ShopDesk", V(x0 + 2.4f, 0, 2.2f), 90f)); NoNav(Prop("ShopDesk", V(x0 + 2.4f, 0, -0.9f), 90f)); Prop("RoomKey", V(x0 + 2.4f, 1.55f, 1.4f), 30f, false);
            // The board with the keys. Every hook is empty but a few.
            Deco("KeyBoard", V(x0 + 0.18f, 1.75f, 0.6f), V(0.05f, 1.1f, 2.6f), "DarkWood");
            for (int k = 0; k < 24; k++) { Vector3 p = V(x0 + 0.23f, 2.15f - k / 8 * 0.34f, -0.5f + k % 8 * 0.31f); Deco("Hook", p, V(0.04f, 0.025f, 0.025f), "Brass"); if (k % 7 == 2) Prop("RoomKey", p + V(0.02f, -0.2f, 0), 90f, false); }
            NoNav(Prop("KitSofa", V(X0 - 5f, 0, 7.2f), 180f)); NoNav(Prop("KitWingChair", V(X0 - 7.6f, 0, 6.2f), 120f)); NoNav(Prop("KitTallClock", V(X0 - 9.5f, 0, 7.2f), 180f)); NoNav(Prop("KitSofa", V(X0 - 4.6f, 0, -7.2f), 0f)); NoNav(Prop("HousePlant", V(X0 - 1.2f, 0, 7f), 0f)); NoNav(Prop("HousePlant", V(X0 - 1.2f, 0, -7f), 0f));
            foreach (string s in new[] { "SuitcaseOld", "SuitcaseRed" }) NoNav(Prop(s, V(X0 - (s == "SuitcaseOld" ? 9f : 8.3f), 0, -6.6f), 20f));
            foreach (int k in new[] { -1, 1 }) Prop("KitChandelier", V(X0 - 6f, H, k * 3.6f), 0f, false).transform.localScale = Vector3.one * 1.25f;
            Lamp(V(X0 - 6f, 2.2f, 3f), new Color(1f, 0.78f, 0.48f), 11f, 1.9f); Lamp(V(X0 - 6f, 2.2f, -4f), new Color(1f, 0.78f, 0.48f), 9f, 1.4f);
        }
    }

    /// <summary>Level 6, Lights Out: concrete, corridors, and no light at all but your own.</summary>
    public class LightsOutMap : LevelMap
    {
        const int N = 17;
        const float C = 3.5f, H = 3f, Half = N * C * 0.5f;
        static Vector3 At(int i, int j) => V((i + 0.5f) * C - Half, 0, (j + 0.5f) * C - Half);

        protected override void BuildGeometry()
        {
            Air("backrooms_dark", new Color(0.006f, 0.006f, 0.008f), new Color(0.050f, 0.050f, 0.058f), new Color(0.004f, 0.004f, 0.006f), 2f, 22f, 0.015f);
            Far = 45f;
            var rng = new Rng(606);
            var open = Maze(N, rng, 26);
            foreach (var h in new[] { new[] { 7, 7, 9, 9 }, new[] { 1, 12, 3, 15 }, new[] { 12, 1, 15, 3 } }) for (int i = h[0]; i <= h[2]; i++) for (int j = h[1]; j <= h[3]; j++) open[i, j] = true;
            Box("Floor", V(-Half, -0.3f, -Half), V(Half, 0, Half), "Concrete");
            NoNav(Box("Ceiling", V(-Half, H, -Half), V(Half, H + 0.3f, Half), "Concrete"));
            Rock(open, C, H, (i, j) => (i * 3 + j) % 7 < 5 ? "Concrete" : "PipeWall");
            string[] left = { "KitWheelchair", "Gurney", "KitCrate", "OfficeChair", "KitBarrel", "Mannequin", "LockersOpen", "KitShelf" };
            int n = 0;
            for (int i = 1; i < N - 1; i++)
                for (int j = 1; j < N - 1; j++)
                {
                    if (!open[i, j]) continue;
                    Deco("DeadPanel", At(i, j) + V(0, H - 0.03f, 0), V(1.1f, 0.05f, 0.3f), "HullDark");
                    if (open[i + 1, j]) Tube(At(i, j) + V(0, H - 0.22f, 1.35f), At(i + 1, j) + V(0, H - 0.22f, 1.35f), 0.07f, "PipeSteel");
                    if (rng.Next(100) > 20 || i + j < 4 || i + j > 2 * N - 6) continue;
                    foreach (int d in new[] { 0, 1, 2, 3 })
                    {
                        Vector3 way = Quaternion.Euler(0, d * 90f, 0) * Vector3.forward;
                        if (open[i + Mathf.RoundToInt(way.x), j + Mathf.RoundToInt(way.z)]) continue;
                        NoNav(Prop(left[n++ % left.Length], At(i, j) + way * (C * 0.5f - 0.65f), d * 90f + 180f + rng.Next(30) - 15f));
                        break;
                    }
                }
            foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) Box("Pillar", At(8, 8) + V(s * 2.4f - 0.3f, 0, t * 2.4f - 0.3f), At(8, 8) + V(s * 2.4f + 0.3f, H, t * 2.4f + 0.3f), "Concrete", false);
            Spawn = new Pose(At(1, 1), Quaternion.Euler(0, open[2, 1] ? 90f : 0f, 0));
            Exit = new Pose(At(N - 2, N - 2), Quaternion.Euler(0, open[N - 3, N - 2] ? -90f : 180f, 0));
            var free = new List<Vector3>();
            for (int i = 1; i < N - 1; i += 2) for (int j = 1; j < N - 1; j += 2) if (i + j > 3 && i + j < 2 * N - 5) free.Add(At(i, j));
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(free[k * 11 % free.Count]);
            foreach (var p in new[] { At(8, 8), At(14, 2), At(2, 14), At(15, 9) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { At(8, 8), At(2, 14), At(14, 2), At(9, 15), At(15, 9) }) HillSpots.Add(p);
            for (int k = 0; k < 10; k++) ItemSpots.Add(free[(k * 7 + 3) % free.Count] + V(0, 0.05f, 0));
        }
    }

    /// <summary>Level 7, Thalassophobia: a wet little room, and behind it an ocean in the dark. Buoys show the way from one bit of dry to the next. Don't stay in the water.</summary>
    public class DarkSeaMap : LevelMap
    {
        /// <summary>Where you can stand, one after the other; the last one is the lighthouse.</summary>
        public static readonly List<Vector3> Stones = new List<Vector3>();
        const float Bed = -17f;
        protected override bool Swum => true;

        protected override void BuildGeometry()
        {
            Air("backrooms_ocean", new Color(0.012f, 0.022f, 0.034f), new Color(0.26f, 0.34f, 0.40f), new Color(0.016f, 0.030f, 0.044f), 7f, 62f, 0.10f);
            Indoors = false; Blades = 0f; Horizon = new Color(0.03f, 0.055f, 0.075f); Below = new Color(0.008f, 0.015f, 0.022f);
            SunAngles = new Vector3(38f, 150f, 0); SunColor = new Color(0.55f, 0.72f, 0.9f); SunIntensity = 0.22f; SunSize = 1f;
            OpenSea = 0f; FallY = -40f; Far = 220f;
            Stones.Clear();
            Box("Sea", V(-260, -0.05f, -120), V(260, 0, 320), "DarkSea", false, false);
            Land((x, z) => Bed + Mathf.PerlinNoise(x * 0.03f + 7f, z * 0.03f + 3f) * 6f, -70, 70, -20, 190, 7f, "Sand", (x, z) => 0.45f);
            // The room: a doorway straight into the sea.
            const float h = 3.4f, f = 0.45f;
            Box("Floor", V(-5, -2.5f, -9), V(5, f, 0), "PoolTile"); NoNav(Box("Ceiling", V(-5.3f, h, -9.3f), V(5.3f, h + 0.3f, 0.3f), "Concrete"));
            Box("Wall", V(-5.3f, -2.5f, -9.3f), V(5.3f, h, -9), "PoolTile", false); foreach (int s in new[] { -1, 1 }) Box("Wall", V(s > 0 ? 5 : -5.3f, -2.5f, -9), V(s > 0 ? 5.3f : -5, h, 0.3f), "PoolTile", false);
            WallAt(-5f, -1.7f, f, h); WallAt(1.7f, 5f, f, h); Box("Lintel", V(-1.7f, 2.7f, 0), V(1.7f, h, 0.3f), "PoolTile", false);
            for (int k = 0; k < 5; k++) Box("Step", V(-1.7f, -2.5f, 0.3f + k * 0.4f), V(1.7f, f - 0.18f * (k + 1), 0.7f + k * 0.4f), "PoolAqua");
            Deco("LightPanel", V(0, h - 0.03f, -5), V(1.4f, 0.05f, 0.5f), "Light"); Lamp(V(0, 2.7f, -5), new Color(0.75f, 0.95f, 1f), 12f, 1.6f);
            NoNav(Prop("LunchTable", V(-3.2f, f, -7.2f), 90f)); NoNav(Prop("KitchenChair", V(-1.4f, f, -7f), -80f)); NoNav(Prop("LockersOpen", V(4.6f, f, -6f), -90f)); NoNav(Prop("KitShelf", V(4.4f, f, -3f), -90f)); Prop("FaceSnorkel", V(-3.1f, f + 0.80f, -7f), 20f, false);
            // From one dry place to the next. Thirteen to nineteen metres of black water between them.
            Raft(V(3f, 0, 15f), 24f); Wreck(V(-9f, 0, 28f), 130f); Rocks(V(4f, 0, 43f), 60f, 1.0f); Tower(V(-10f, 0, 56f)); Raft(V(5f, 0, 68f), -30f);
            Boat(V(-6f, 0, 82f), 70f); Rocks(V(10f, 0, 94f), 200f, 1.15f); Pier(V(-3f, 0, 109f)); Rocks(V(9f, 0, 124f), 330f, 0.9f);
            // The lighthouse.
            Vector3 l = V(-2f, 0, 142f);
            Solid("SeaRocks", l + V(-8f, 0, -2f), 40f, 1.6f, true); Solid("SeaRocks", l + V(8.5f, 0, 1f), 210f, 1.7f, true);
            NoNav(Prop("Lighthouse", l + V(0, 1.1f, 5f), 180f)); Round("Quay", l + V(0, -1.6f, 0), 8.5f, 4.6f, "Rock", true, true);
            Make.Shape(PrimitiveType.Cylinder, Geo, "Edge", l + V(0, 0.68f, 0), V(17.4f, 0.10f, 17.4f), "Concrete");
            for (int k = 0; k < 4; k++) Box("Step", l + V(-1.6f, -2f, -8.3f - k * 0.45f), l + V(1.6f, 0.55f - k * 0.28f, -7.9f - k * 0.45f), "Concrete");
            Lamp(l + V(0, 3f, -2f), new Color(1f, 0.75f, 0.45f), 15f, 2f);
            Stones.Add(l + V(0, 0.75f, 0));
            Fence(-60f, 60f, -9.4f, 170f, -25f, 30f);

            Spawn = new Pose(V(0, f, -5f), Quaternion.identity);
            Exit = new Pose(l + V(0, 0.72f, -1.2f), Quaternion.Euler(0, 180f, 0));
            for (int k = 0; k < 10; k++) RunnerSpawns.Add(V(-1.8f + k % 5 * 0.9f, f, -6.5f + k / 5 * 2.4f));
            MonsterSpawns.Add(V(0, Bed + 6f, 60f)); MonsterSpawns.Add(V(-20f, Bed + 6f, 90f));
            foreach (var s in Stones) ItemSpots.Add(s + V(0.4f, 0.05f, 0.3f)); // (nobody walks here: you swim, so no spots for bots to walk to)
            Roam = new Bounds(V(0, 1.4f, 66f), V(60f, 6f, 172f)); RoamDetail = 0.2f;
        }

        void WallAt(float a, float b, float f, float h) => Box("Wall", V(a, -2.5f, 0), V(b, h, 0.3f), "PoolTile", false);

        /// <summary>A light that bobs up and down... it stands still, but it blinks at you from far away.</summary>
        void Buoy(Vector3 at, bool red)
        {
            Make.Shape(PrimitiveType.Sphere, Geo, "Buoy", at + V(0, 0.05f, 0), V(0.8f, 0.7f, 0.8f), red ? "Red" : "Yellow", false);
            Tube(at + V(0, 0.3f, 0), at + V(0, 1.5f, 0), 0.03f, "Metal"); Make.Shape(PrimitiveType.Sphere, Geo, "BuoyLamp", at + V(0, 1.58f, 0), Vector3.one * 0.2f, red ? "NeonRed" : "Glow", false);
        }

        void Dry(Vector3 at, float high)
        {
            Vector3 from = Stones.Count == 0 ? V(0, 0, 1f) : Stones[Stones.Count - 1];
            Stones.Add(at + V(0, high, 0));
            Buoy((V(from.x, 0, from.z) + at) * 0.5f + V(2.2f * (Stones.Count % 2 * 2 - 1), 0, 0), Stones.Count % 2 == 0);
            Lamp(at + V(0, 2.2f, 0), Stones.Count % 2 == 0 ? new Color(1f, 0.35f, 0.25f) : new Color(0.55f, 0.9f, 1f), 10f, 1.3f);
        }

        void Raft(Vector3 at, float yaw)
        {
            for (int k = 0; k < 3; k++) for (int s = 0; s < 2; s++) Prop("KitPallet", at + Quaternion.Euler(0, yaw, 0) * V(k * 0.82f - 0.82f, 0.10f, s * 1.22f - 0.61f), yaw);
            foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) { var b = Prop("KitBarrel", at + Quaternion.Euler(0, yaw, 0) * V(s * 1.0f, -0.22f, t * 0.5f), yaw, false); b.transform.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90f, 0, 0); }
            BoxAt("Deck", at + V(0, 0.16f, 0), V(2.5f, 0.16f, 2.45f), yaw, "Plank");
            NoNav(Prop("ShipLamp", at + Quaternion.Euler(0, yaw, 0) * V(0.9f, 0.24f, 0.8f), 0f, false));
            Dry(at, 0.24f);
        }
        void Rocks(Vector3 at, float yaw, float k) { Solid("SeaRocks", at + V(0, -0.9f, 0), yaw, k, true); BoxAt("Ledge", at + V(0, -0.55f, 0), V(3.4f, 1.6f, 3.4f), yaw, "Rock"); Dry(at, 0.25f); }
        void Boat(Vector3 at, float yaw) { Prop("FishingBoat", at, yaw); BoxAt("Deck", at + Quaternion.Euler(0, yaw, 0) * V(0, 0.12f, 1.2f), V(1.8f, 0.16f, 2.6f), yaw, "Deck"); Dry(at + Quaternion.Euler(0, yaw, 0) * V(0, 0, 1.3f), 0.2f); }
        void Tower(Vector3 at) { Prop("LifeTower", at + V(0, -1.4f, 0), 160f); BoxAt("Deck", at + V(0, 0.1f, 2.2f), V(2.6f, 0.2f, 2.0f), 0f, "Plank"); Dry(at + V(0, 0, 2.2f), 0.2f); }
        void Pier(Vector3 at) { Prop("PierBit", at + V(0, -0.35f, 0), 90f); Dry(at, 0.05f); Stones[Stones.Count - 1] = at + V(0, 0f, 0); }
        void Wreck(Vector3 at, float yaw)
        {
            // The back of a ship that went down with its nose first.
            var s = Prop("SubWreck", at + V(0, -2.4f, 0), yaw); s.transform.localScale = Vector3.one * 2.4f; NoNav(s);
            BoxAt("Plate", at + V(0, 0.05f, 2.6f), V(3f, 0.3f, 2.2f), 8f, "Rust"); Dry(at + V(0, 0, 2.6f), 0.2f);
        }
    }

    /// <summary>Level 9, the Suburbs: the same house, over and over, in a night that never ends. One of them has its door open.</summary>
    public class SuburbsMap : LevelMap
    {
        const float Step = 16f;
        const int Row = 7;

        protected override void BuildGeometry()
        {
            Air("backrooms_suburbs", new Color(0.018f, 0.026f, 0.050f), new Color(0.20f, 0.24f, 0.34f), new Color(0.030f, 0.040f, 0.070f), 8f, 70f, 0.24f);
            Indoors = false; Horizon = new Color(0.05f, 0.07f, 0.12f); Stars = 0.25f; SunSize = 0.9975f; SunAngles = new Vector3(42f, 40f, 0); SunColor = new Color(0.6f, 0.72f, 1f);
            Far = 160f; Blades = 0.8f;
            float x1 = Row * Step * 0.5f + 5f, z1 = 47f;
            var rng = new Rng(9);
            Box("Lawn", V(-x1 - 40, -0.4f, -z1 - 40), V(x1 + 40, 0, z1 + 40), "Grass");
            foreach (float z in new[] { -21f, 21f })
            {
                Box("Street", V(-x1, -0.2f, z - 3.6f), V(x1, 0.02f, z + 3.6f), "Tarmac");
                foreach (int s in new[] { -1, 1 }) Box("Pavement", V(-x1, -0.2f, z + s * 4.6f - 0.95f), V(x1, 0.10f, z + s * 4.6f + 0.95f), "Sidewalk");
                for (float x = -x1 + 3f; x < x1; x += 6f) Deco("Line", V(x, 0.026f, z), V(2.4f, 0.008f, 0.14f), "LineWhite");
                for (int k = 0; k < 8; k++)
                {
                    float x = -x1 + 8f + k * 15.2f;
                    int s = k % 2 * 2 - 1;
                    bool on = (k * 5 + (z > 0 ? 2 : 0)) % 7 != 3;
                    NoNav(Prop("LampPost", V(x, 0.1f, z + s * 4.0f), s > 0 ? 180f : 0f));
                    if (on) Lamp(V(x, 3.8f, z + s * 3.2f), new Color(1f, 0.72f, 0.38f), 12f, 1.7f);
                }
            }
            foreach (int e in new[] { -1, 1 }) { Box("Street", V(e * (x1 - 3f) - 3.2f, -0.2f, -17.4f), V(e * (x1 - 3f) + 3.2f, 0.015f, 17.4f), "Tarmac"); }
            int nr = 0;
            foreach (float z in new[] { -21f, 21f })
                foreach (int s in new[] { -1, 1 })
                    for (int k = 0; k < Row; k++, nr++)
                    {
                        float x = (k - (Row - 1) * 0.5f) * Step, yaw = s > 0 ? 180f : 0f;
                        Vector3 at = V(x, 0, z + s * 14.2f);
                        System.Func<float, float, Vector3> p = (u, w) => at + Quaternion.Euler(0, yaw, 0) * V(u, 0, w);
                        if (s * z < 0 && (k == 0 || k == Row - 1)) { Garden(at, yaw); continue; } // the street comes through here
                        NoNav(Prop("SuburbHouse", at, yaw));
                        bool home = nr == Home;
                        if (home) { Exit = new Pose(p(0.85f, 4.35f) + V(0, 0.27f, 0), Quaternion.Euler(0, yaw, 0)); Lamp(p(0.85f, 6f) + V(0, 2.2f, 0), new Color(0.45f, 1f, 0.6f), 9f, 2.2f); }
                        // The path, the drive, a hedge or a fence, a letterbox. All exactly the same.
                        foreach (float w in new[] { 6.5f, 7.45f, 8.4f }) BoxAt("Slab", p(0.85f, w) + V(0, 0.015f, 0), V(1.1f, 0.06f, 0.85f), yaw, "Sidewalk");
                        BoxAt("Drive", p(-5.3f, 6.4f) + V(0, 0.0f, 0), V(3.0f, 0.06f, 5.6f), yaw, "Concrete");
                        NoNav(Prop("Mailbox", p(2.2f, 8.1f), yaw)); if (nr % 3 != 1) NoNav(Prop("WheelieBin", p(-7.1f, 3.6f), yaw + 8f));
                        foreach (float u in new[] { 6.4f, 4.0f }) NoNav(Prop("PicketFence", p(u, 8.4f), yaw));
                        if (nr % 4 == 2) NoNav(Prop("Car", p(-5.3f, 6.5f), yaw + 180f, true, null, "Paint", new Color(0.32f, 0.36f, 0.42f)));
                        NoNav(Prop("Tree", p(6.4f, 2.2f + nr % 3), nr * 77f)); if (nr % 2 == 0) NoNav(Prop("Bush", p(3.1f, 5.0f), nr * 50f));
                        if (nr % 5 == 0) NoNav(Prop(nr % 2 == 0 ? "TyreSwing" : "Gnome", p(6.2f, -5.5f), yaw));
                    }
            // The back gardens: wooden fences with gaps to squeeze through.
            for (float x = -x1; x < x1; x += 2.4f) foreach (float z in new[] { 0f }) if (rng.Next(100) < 72) NoNav(Prop("PicketFence", V(x + 1.2f, 0, z), 0f));
            foreach (float z in new[] { -z1 + 1f, z1 - 1f }) for (float x = -x1; x < x1; x += 7.5f) NoNav(Prop("Tree", V(x + 2f, 0, z), x * 31f));
            for (float x = -x1; x < x1; x += 21f) foreach (float z in new[] { -26.7f, 26.7f }) NoNav(Prop("TelegraphPole", V(x + 10f, 0, z), 0f));
            Fence(-x1 - 2f, x1 + 2f, -z1, z1, -1f, 30f);

            Spawn = new Pose(V(-x1 + 6f, 0.05f, -21f), Quaternion.Euler(0, 90f, 0));
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(V(-x1 + 5f + k / 2 * 2.2f, 0.05f, -21f + (k % 2 * 2 - 1) * 1.6f));
            foreach (var p in new[] { V(20, 0, 21), V(-30, 0, 21), V(40, 0, -21), V(4, 0, 3) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { V(0, 0, -21), V(0, 0, 21), V(-x1 + 3f, 0, 0), V(x1 - 3f, 0, 0), V(8, 0, 4) }) HillSpots.Add(p);
            foreach (var p in new[] { V(-40, 0.05f, 3), V(-24, 0.05f, -3), V(-8, 0.05f, 3), V(24, 0.05f, 3), V(40, 0.05f, -4), V(-40, 0.05f, 43), V(8, 0.05f, 43), V(40, 0.05f, 43), V(-8, 0.05f, -43), V(24, 0.05f, -43) }) ItemSpots.Add(p);
            Roam = new Bounds(V(0, 2f, 0), V(x1 * 2f + 4f, 8f, z1 * 2f)); RoamDetail = 0.25f;
        }
        /// <summary>The house with somebody home: far from where you start.</summary>
        const int Home = 25;

        void Garden(Vector3 at, float yaw)
        {
            foreach (int s in new[] { -1, 1 }) { NoNav(Prop("Tree", at + V(s * 6.5f, 0, 0), s * 50f)); NoNav(Prop("Bush", at + V(s * 6f, 0, 3.2f), s * 20f)); }
        }
    }

    /// <summary>Level 10, the Field of Wheat: a warm evening, wheat up to your eyes, a barn far away. Some of the scarecrows aren't.</summary>
    public class WheatMap : LevelMap
    {
        const float X = 52f, Z = 62f;

        protected override void BuildGeometry()
        {
            Air("backrooms_wheat", new Color(0.86f, 0.66f, 0.42f), new Color(0.66f, 0.56f, 0.44f), new Color(0.90f, 0.74f, 0.50f), 12f, 82f, 0.9f);
            Indoors = false; Horizon = new Color(0.98f, 0.82f, 0.56f); Below = new Color(0.72f, 0.56f, 0.34f); Clouds = 0.5f; SunAngles = new Vector3(14f, 200f, 0); SunColor = new Color(1f, 0.76f, 0.46f);
            Far = 240f; Crop = "Wheat"; Blades = 1f;
            Box("Field", V(-X - 60, -0.4f, -Z - 60), V(X + 60, 0, Z + 60), "WheatField");
            // Tracks where the wheat is flat.
            int nr = 0;
            System.Action<float, float, float, float> track = (x0, z0, x1, z1) =>
            {
                Vector3 a = V(x0, 0, z0), b = V(x1, 0, z1);
                BoxAt("Track", (a + b) * 0.5f, V(2.5f, 0.05f + 0.006f * nr++, (b - a).magnitude + 1.6f), Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, "Dirt");
            };
            track(0, -58, 0, -34); track(0, -34, -24, -18); track(-24, -18, -24, 10); track(0, -34, 26, -22); track(26, -22, 30, 14); track(-24, 10, 6, 22); track(30, 14, 6, 22); track(6, 22, 2, 40); track(-24, -18, 30, 14);
            NoNav(Prop("Barn", V(0, 0, 49f), 180f)); NoNav(Prop("Silo", V(11f, 0, 51f), 0f)); NoNav(Prop("Windmill", V(-34f, 0, 38f), 150f));
            Box("Yard", V(-9, -0.3f, 36f), V(9, 0.03f, 43.8f), "Dirt");
            NoNav(Prop("Wagon", V(6.8f, 0, 40f), 60f)); NoNav(Prop("KitBarrel", V(-7.2f, 0, 42.8f), 0f)); NoNav(Prop("KitCrate", V(-7f, 0, 41.4f), 80f)); NoNav(Prop("Well", V(-11.5f, 0, 37f), 0f));
            var rng = new Rng(10);
            for (int k = 0; k < 26; k++)
            {
                Vector3 p = V((float)rng.NextDouble() * 92f - 46f, 0, (float)rng.NextDouble() * 88f - 50f);
                if (Mathf.Abs(p.x) < 5f && p.z < -30f) continue;
                NoNav(Prop("HayBale", p, rng.Next(360)));
            }
            Scares.Clear();
            foreach (var p in new[] { V(-5, 0, -40), V(8, 0, -28), V(-15, 0, -26), V(-30, 0, -8), V(-18, 0, 2), V(18, 0, -30), V(33, 0, -8), V(21, 0, 4), V(0, 0, -4), V(-8, 0, 12), V(14, 0, 30), V(-34, 0, 18), V(38, 0, 26), V(-3, 0, 30) }) { Scares.Add(p); NoNav(Prop("Scarecrow", p, rng.Next(360))); }
            foreach (int s in new[] { -1, 1 })
            {
                for (float z = -Z; z < Z; z += 4f) NoNav(Prop("WireFence", V(s * X, 0, z + 2f), s > 0 ? -90f : 90f));
                for (float x = -X; x < X; x += 4f) NoNav(Prop("WireFence", V(x + 2f, 0, s * Z), s > 0 ? 180f : 0f));
                for (int k = 0; k < 5; k++) NoNav(Prop("DeadTree", V(s * (X + 6f), 0, -40f + k * 21f), k * 80f));
            }
            for (int k = 0; k < 6; k++) NoNav(Prop("TelegraphPole", V(-X + 9f, 0, -Z + 8f + k * 22f), 90f));
            Lamp(V(0, 2.6f, 42.4f), new Color(1f, 0.75f, 0.4f), 9f, 1.6f);
            Fence(-X + 0.4f, X - 0.4f, -Z + 0.4f, Z - 0.4f, -1f, 30f);

            Spawn = new Pose(V(0, 0.03f, -57f), Quaternion.identity);
            Exit = new Pose(V(0, 0.03f, 43.4f), Quaternion.Euler(0, 180f, 0));
            for (int k = 0; k < 12; k++) RunnerSpawns.Add(V((k % 3 - 1) * 0.8f, 0.03f, -57f + k / 3 * 2.4f));
            foreach (var p in new[] { V(-30, 0, -5), V(20, 0, 6), V(0, 0, 14), V(33, 0, 20) }) MonsterSpawns.Add(p);
            foreach (var p in new[] { V(-24, 0, -4), V(28, 0, -4), V(6, 0, 22), V(3, 0, -2), V(0, 0, 38) }) HillSpots.Add(p);
            foreach (var p in new[] { V(-24, 0.05f, -17), V(26, 0.05f, -21), V(30, 0.05f, 13), V(-24, 0.05f, 9), V(6, 0.05f, 21), V(-40, 0.05f, 30), V(42, 0.05f, -30), V(-8, 0.05f, 40), V(3, 0.05f, -2) }) ItemSpots.Add(p);
            Roam = new Bounds(V(0, 1.5f, 0), V(X * 2f, 6f, Z * 2f)); RoamDetail = 0.25f;
        }
        public static readonly List<Vector3> Scares = new List<Vector3>();
    }
}
