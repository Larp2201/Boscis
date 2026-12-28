using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What both airports have: airliners you can walk through, a runway, a tower.</summary>
    public abstract class AirMap : GameMap
    {
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A piece of tube along z: panels with an inside and an outside. Leave: which panels are a hole.</summary>
        protected static void Tube(Mason m, string mat, Vector3 a, float ra, Vector3 b, float rb, float thick, System.Func<int, string> look = null, int sides = 16)
        {
            for (int k = 0; k < sides; k++)
            {
                string what = look != null ? look(k) : mat;
                if (what == null) continue;
                float t0 = k * Mathf.PI * 2f / sides, t1 = (k + 1) * Mathf.PI * 2f / sides;
                Vector3 d0 = V(Mathf.Cos(t0), Mathf.Sin(t0), 0), d1 = V(Mathf.Cos(t1), Mathf.Sin(t1), 0);
                m.Hexa(what, a + d0 * (ra - thick), b + d0 * (rb - thick), b + d1 * (rb - thick), a + d1 * (ra - thick), a + d0 * ra, b + d0 * rb, b + d1 * rb, a + d1 * ra);
            }
        }

        /// <summary>An airliner, 44 metres. Nose towards +z, doors on the +x side at z 10 and z -11, floor 2.85 up.</summary>
        protected void Airliner(Vector3 at, float yaw, string model, Color? paint = null)
        {
            Prop(model, at, yaw, true, null, paint.HasValue ? "Paint" : null, paint);
            bool wreck = model == "JetWreck", old = wreck || model == "JetOld";
            var q = Quaternion.Euler(0, yaw, 0);
            for (int i = 0; i < 17; i++)
            {
                float z = i < 15 ? -8.4f + i * 1.15f : 12.3f + (i - 15) * 1.2f;
                if (wreck && z < 0.5f) continue;
                for (int s = -1; s < 2; s += 2)
                {
                    // Somebody took a few of the old ones home
                    if (old && (i * 5 + s) % 7 < 2) continue;
                    Small(Prop("JetSeats", at + q * V(s * 1.2f, 2.85f, z), yaw));
                }
            }
            if (!old) foreach (float z in new[] { 12f, 5f, -2f, -8.6f }) Lamp(at + q * V(0, 5f, z), new Color(1f, 0.96f, 0.88f), 7f, 1.1f);
        }

        /// <summary>A control tower: a stair winds up to the deck 14.4 m up.</summary>
        protected void Tower(Vector3 at, bool old)
        {
            Prop(old ? "OldAirTower" : "AirTower", at, 0f);
            if (!old) Lamp(at + V(0, 16.8f, 0), new Color(0.6f, 0.9f, 1f), 9f, 1.2f);
        }

        protected void Runway(float z, float half, string mat, bool old)
        {
            Box("Runway", V(-half, -0.3f, z - 9f), V(half, 0.04f, z + 9f), mat);
            var m = new Mason(Geo, "Lines", Vector3.zero, 0f) { Grime = 0f };
            System.Action<float, float, float, float> line = (x0, z0, x1, z1) => m.Quad("LineWhite", V(x0, 0.055f, z0), V(x0, 0.055f, z1), V(x1, 0.055f, z1), V(x1, 0.055f, z0), false);
            for (float x = -half + 16f; x < half - 16f; x += 9f) if (!old || Mathf.Abs(Mathf.Sin(x)) > 0.3f) line(x, z - 0.2f, x + 5f, z + 0.2f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) if (!old || i % 3 != 1) line(e * (half - 6f) - 4f, z - 7.6f + i * 2f, e * (half - 6f) + 4f, z - 6.6f + i * 2f);
            m.Done(false);
        }
    }

    /// <summary>Banana International: a terminal, two airliners you can board, a tower, a hangar, a runway.</summary>
    public class AirportMap : AirMap
    {
        protected override void BuildGeometry()
        {
            Id = "airport";
            Sky = new Color(0.3f, 0.58f, 0.92f); Horizon = new Color(0.82f, 0.92f, 0.98f); Below = new Color(0.35f, 0.5f, 0.3f);
            SunAngles = new Vector3(46f, 24f, 0f); SunColor = new Color(1f, 0.95f, 0.85f); Clouds = 0.55f;
            Roam = new Bounds(V(0, 4f, 32f), V(204f, 22f, 124f)); RoamDetail = 0.25f; PlaneRoom = 70f; FallY = -12f;
            Box("Field", V(-160, -1f, -80), V(160, -0.02f, 150), "Grass");
            Box("Apron", V(-74, -0.3f, 0), V(74, 0.02f, 52), "Concrete"); Box("Taxiway", V(-60, -0.3f, 52), V(-46, 0.03f, 64), "Tarmac"); Box("Taxiway", V(46, -0.3f, 52), V(60, 0.03f, 64), "Tarmac");
            Box("Street", V(-100, -0.3f, -34), V(100, 0.02f, -24), "Tarmac"); Box("Pavement", V(-50, -0.3f, -24), V(50, 0.05f, -18), "Sidewalk");
            Fence(-102, 102, -36, 94, -4, 80);
            Runway(73f, 98f, "Tarmac", false);
            Terminal();
            foreach (int s in new[] { -1, 1 })
            {
                Airliner(V(s * 24f - 6f, 0, 21f), 90f, "JetLiner", s < 0 ? new Color(0.96f, 0.68f, 0.03f) : new Color(0.05f, 0.42f, 0.55f));
                Prop("JetBridge", V(s * 24f + 4f, 0, 0), 0f);
            }
            Tower(V(56f, 0, -8f), false);
            Prop("Hangar", V(-62f, 0, 6f), 0f);
            Yard();
            Spawn = new Pose(V(0, 0.1f, -12f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-14f + i * 4f, 0.1f, -11f));
            RunnerSpawns.Add(V(-62f, 0.1f, 0)); RunnerSpawns.Add(V(56f, 0.1f, 6f)); RunnerSpawns.Add(V(0, 0.1f, 40f)); RunnerSpawns.Add(V(38f, 0.1f, 46f));
            MonsterSpawns.Add(V(0, 0.1f, 46f)); HillSpots.Add(V(8f, 0.1f, -9f)); HillSpots.Add(V(0, 0.1f, 34f));
            foreach (float x in new[] { -28f, -12f, 12f, 28f }) ItemSpots.Add(V(x > 20f ? 33.5f : x, 0.1f, -5.6f)); ItemSpots.Add(V(-62f, 0.1f, -4f)); ItemSpots.Add(V(44f, 0.1f, 40f)); ItemSpots.Add(V(-40f, 0.1f, 46f));
            Centre = V(0, 0, 10f);
        }

        void Terminal()
        {
            const float X = 38f, Z0 = -18f;
            Box("HallFloor", V(-X, -0.3f, Z0), V(X, 0.06f, 0), "Tile");
            // Nineteen bays of glass under a roof like a gull's wings
            for (int i = 0; i < 19; i++)
            {
                float x = -36f + i * 4f;
                Prop("HallRoof", V(x, 0, 0), 0f);
                Prop(i == 4 || i == 9 || i == 14 ? "HallDoor" : "HallGlass", V(x, 0, Z0), 180f);
                Prop(i == 4 || i == 16 ? "HallGate" : i == 1 || i == 9 || i == 17 ? "HallDoor" : "HallGlass", V(x, 0, 0), 0f);
            }
            Prop("HallEnd", V(X, 0, -9f), 90f); Prop("HallEnd", V(-X, 0, -9f), 270f);
            foreach (float x in new[] { -31.5f, -22.5f, -13.5f, -4.5f, 4.5f, 13.5f, 21.8f, 32.6f }) Prop("HallColumn", V(x, 0.06f, -9f), 0f);
            for (int i = 0; i < 6; i++) Lamp(V(-31f + i * 12.4f, 5.4f, -9f), new Color(1f, 0.95f, 0.85f), 13f, 0.7f);
            Prop("HallName", V(0, 10.7f, -21.7f), 180f);
            foreach (int g in new[] { 1, 2 }) Sign(g == 1 ? "GATE 1   PARIS" : "GATE 2   GLASGOW", V(g == 1 ? -20f : 28f, 3.2f, -0.27f), 180f, 0.3f, new Color(1f, 0.82f, 0.2f));
            // Check-in: six desks, each with its belt and a screen over it
            for (int i = 0; i < 6; i++) { Prop("CheckIn", V(-31.5f + i * 3f, 0.06f, -14.5f), 0f); Prop("DeskGantry", V(-31.5f + i * 3f, 0.06f, -14.5f), 0f); Sign("CHECK-IN " + (i + 1), V(-31.5f + i * 3f, 2.78f, -14.39f), 0f, 0.26f, Color.white); }
            for (int i = 0; i < 5; i++) { Prop("RopePost", V(-32f + i * 3.2f, 0.06f, -11.4f), 0f); if (i < 4) Prop("RopePost", V(-30.4f + i * 3.2f, 0.06f, -9.9f), 0f); }
            // Security: arches and a scanner
            for (int i = 0; i < 3; i++) { Prop("SecurityGate", V(-4f + i * 4f, 0.06f, -6.6f), 180f); Prop("BagScanner", V(-2f + i * 4f, 0.06f, -6.6f), 180f); }
            // Baggage claim: the plates turn and the suitcases with them
            Vector3 c = V(27f, 0, -9f);
            Prop("BagBelt", c + V(0, 0.06f, 0), 0f);
            var ring = new GameObject("Baggage"); ring.transform.SetParent(Dynamic, false); ring.transform.localPosition = c + V(0, 0.06f, 0); ring.AddComponent<BigTurn>().Speed = -9f;
            Prop("BagPlates", Vector3.zero, 0f, false, ring.transform);
            string[] bag = { "SuitcaseRed", "SuitcaseOld", "SuitcaseBlue", "SuitcaseGreen", "Duffel", "SuitcaseOld", "SuitcaseBlue" };
            for (int i = 0; i < 7; i++) { float a = i * 51f + i % 2 * 9f; Prop(bag[i], Quaternion.Euler(0, a, 0) * V(0, 0.52f, 2.95f), a + 80f + i * 7f, false, ring.transform); }
            Sign("BAGGAGE", V(27f, 2.78f, -9.17f), 180f, 0.32f, Color.white); Sign("BAGGAGE", V(27f, 2.78f, -9.03f), 0f, 0.32f, Color.white);
            Prop("FlightBoard", V(0, 4.9f, -1f), 0f);
            Sign("DEPARTURES\nPARIS          GATE 1   ON TIME\nGLASGOW     GATE 2   RAINING\nTHE MOON    GATE 9   DELAYED\nNOWHERE     GATE 0   BOARDING", V(0, 4.95f, -1.17f), 180f, 0.42f, new Color(1f, 0.8f, 0.2f));
            for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) Prop("GateSeats", V(s * (10f + i % 3 * 2.7f), 0.06f, i < 3 ? -2.6f : -3.6f), i < 3 ? 0f : 180f);
            Prop("MallKiosk", V(-29f, 0.06f, -4.4f), 0f); foreach (float x in new[] { -34.4f, -33.2f }) Prop("Vending", V(x, 0.06f, -1f), 180f);
            // What people left standing about
            Prop("SuitcaseRed", V(-11.2f, 0.06f, -1.7f), 25f); Prop("SuitcaseOld", V(12.9f, 0.06f, -1.5f), 8f); Prop("SuitcaseBlue", V(15.1f, 0.06f, -4.7f), 200f); Prop("SuitcaseGreen", V(-27.6f, 0.06f, -12.7f), 170f); Prop("SuitcaseBlue", V(-27f, 0.06f, -12.5f), 190f);
            Prop("HousePlant", V(-7.4f, 0.06f, -1.2f), 0f); Prop("HousePlant", V(7.4f, 0.06f, -1.2f), 0f); Prop("KitBin", V(18.4f, 0.06f, -3.1f), 0f); Prop("KitBin", V(-18.4f, 0.06f, -3.1f), 0f);
            Prop("Vending", V(14f, 0.06f, -17.2f), 0f); Prop("Vending", V(12.4f, 0.06f, -17.2f), 0f); Prop("HousePlant", V(-36.8f, 0.06f, -1.4f), 0f); Prop("HousePlant", V(36.8f, 0.06f, -1.4f), 0f); Prop("Statue", V(0, 0.06f, -14.5f), 180f); Prop("ArcadeCab", V(17f, 0.06f, -17f), 0f);
        }

        void Yard()
        {
            for (int k = 0; k < 3; k++) for (int i = 0; i < 3; i++) Prop("BagCart", V(new[] { -2.7f, 41.3f, -42.7f }[k] + i * 3.15f, 0.02f, new[] { 34.7f, 8.7f, 30.7f }[k]), 180f);
            var m = new Mason(Geo, "TaxiLamps", Vector3.zero, 0f);
            for (int i = 0; i < 14; i++) { float x = -92f + i * 14.2f; m.Box(i % 2 == 0 ? "NeonBlue" : "NeonGreen", x, 0, 63.4f, x + 0.24f, 0.22f, 63.64f, false); m.Box("NeonOrange", x, 0, 82.4f, x + 0.24f, 0.22f, 82.64f, false); }
            m.Done();
            for (int i = 0; i < 12; i++) Prop("LampPost", V(-93f + i * 17f, 0, -22.6f), 180f);
            for (int i = 0; i < 8; i++) Prop("KitCone", V(-13f + i * 3.4f, 0.02f, 44f + i % 2), 0f);
            BusStop(V(-20f, 0.05f, -21.5f), 180f); BusStop(V(38f, 0.05f, -21.5f), 180f); Decker(V(-18f, 0.02f, -27f), 90f); foreach (float x in new[] { 6f, 13f, 20f }) Prop("Car", V(x, 0.02f, -26.6f), 90f, true, null, "Paint", new Color(1f, 0.8f, 0.1f));
            for (int i = 0; i < 10; i++) Prop("Tree", V(-96f + i * 21f, 0, -35f + i % 2), i * 50f);
            Prop("PushTug", V(39.1f, 0.02f, 21f), 90f); Prop("PushTug", V(-44f, 0.02f, 9.5f), 200f); Prop("FuelTruck", V(-26f, 0.02f, 32f), 90f); Prop("StairTruck", V(7f, 0.02f, 14.5f), 0f); Prop("StairTruck", V(47f, 0.02f, 34f), 160f); Prop("WindSock", V(72f, 0, 60f), 120f); Prop("WindSock", V(-88f, 0, 61f), 120f);
            Leave(SpawnItem.Plane, V(-62f, 0.2f, -6f), 0f); Leave(SpawnItem.Plane, V(-86f, 0.2f, 73f), 90f); Leave(SpawnItem.Jeep, V(4f, 0.2f, 40f), 90f); Leave(SpawnItem.Car, V(34f, 0.2f, 46f), 270f); Leave(SpawnItem.Escooter, V(-13f, 0.2f, -8.6f), 90f);
        }
    }

    /// <summary>Dead Airfield: nobody has landed here for thirty years. Something still lives in the hangar.</summary>
    public class AirfieldMap : AirMap
    {
        protected override void BuildGeometry()
        {
            Id = "airfield";
            Sky = new Color(0.16f, 0.13f, 0.17f); Horizon = new Color(0.5f, 0.3f, 0.2f); Below = new Color(0.14f, 0.11f, 0.09f);
            SunAngles = new Vector3(9f, 70f, 0f); SunColor = new Color(1f, 0.55f, 0.3f); Clouds = 0.8f;
            Fog = true; FogColor = new Color(0.36f, 0.24f, 0.18f); FogStart = 16f; FogEnd = 115f;
            Roam = new Bounds(V(0, 4f, 22f), V(150f, 22f, 104f)); RoamDetail = 0.25f; FallY = -12f;
            Box("Field", V(-140, -1f, -90), V(140, -0.02f, 140), "Dirt");
            Box("Apron", V(-50, -0.3f, -2), V(50, 0.02f, 44), "Concrete");
            Fence(-75, 75, -30, 74, -4, 60);
            Runway(57f, 74f, "Asphalt", true);
            Prop("OldHangar", V(-28f, 0, 6f), 0f); Prop("OldHangar2", V(6f, 0, 4f), 0f);
            Tower(V(40f, 0, -4f), true);
            // The front half of one airliner on its belly, and one that never left
            Airliner(V(4f, -2.35f, 38f), 122f, "JetWreck");
            Airliner(V(-44f, 0, 34f), 24f, "JetOld");
            Prop("StairTruck", V(-44f, 0, 34f) + Quaternion.Euler(0, 24f, 0) * V(6.55f, 0.02f, 10f), 294f, true, null, "PaintBlue", new Color(0.42f, 0.2f, 0.1f)); Prop("WindSock", V(50f, 0, 46f), 150f); Prop("FuelTruck", V(19f, 0.02f, -7f), 8f, true, null, "PaintWhite", new Color(0.5f, 0.42f, 0.33f));
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 20f + i * 2f; Vector3 p = V(Mathf.Cos(a) * r, 0, 20f + Mathf.Sin(a) * r * 0.7f);
                if (p.z > 46f || p.z < -28f || Mathf.Abs(p.x) < 52f && p.z > -22f) continue;
                Prop(i % 3 == 0 ? "DeadTree" : i % 3 == 1 ? "Bush" : "Boulder", p, i * 41f);
            }
            string[] junk = { "KitBarrel", "Crate", "Dumpster", "Tumbler", "BoxPile", "KitBarrel", "OfficeChair", "Sandbags" };
            for (int i = 0; i < 22; i++) { Vector3 p = V(-38f + i * 3.6f, 0.03f, -11f + (i * 7 % 5) * 2.4f); if (p.x > 34f || p.x > -15f && p.x < -4f) continue; Prop(junk[i % 8], p, i * 67f); }
            foreach (float x in new[] { -68f, -46f, 24f, 60f }) Prop("TinFence", V(x, 0, -26f), 0f);
            // The big hangar was a workshop: beams with lamps, an engine nobody finished, what was left on the pallets
            var w = new Mason(Geo, "Beams", V(-28f, 0, 0), 0f) { Grime = 0.6f };
            foreach (float z in new[] { -13f, -4f }) w.Beam("Rust", V(-9.4f, 7.5f, z), V(9.4f, 7.5f, z), 0.28f);
            Tube(w, "Zinc", V(5.6f, 1.45f, -16.4f), 0.75f, V(5.6f, 1.45f, -13.4f), 0.95f, 0.1f, null, 14); w.Round("Gunmetal", V(5.6f, 1.45f, -14.6f), 0.2f, 0.2f, 0.2f, 8);
            foreach (float z in new[] { -16f, -13.9f }) { w.Beam("Wood", V(4.5f, 0.05f, z), V(5.1f, 0.85f, z), 0.16f); w.Beam("Wood", V(6.7f, 0.05f, z), V(6.1f, 0.85f, z), 0.16f); w.Beam("Wood", V(4.6f, 0.5f, z), V(6.6f, 0.5f, z), 0.14f); }
            w.Done();
            foreach (float z in new[] { -13f, -4f }) foreach (float x in new[] { -33f, -23f }) Prop("KitLamp", V(x, 7.4f, z), x * 7f + z * 30f);
            Lamp(V(-23f, 5.4f, -13f), new Color(1f, 0.85f, 0.6f), 12f, 1.6f);
            foreach (float x in new[] { -37.6f, -36.1f }) { Prop("KitPallet", V(x, 0.05f, -15f), x * 5f); Prop("KitCrate", V(x, 0.2f, -15f), x * 8f); }
            Prop("KitShelf", V(-31.5f, 0.05f, -19.2f), 0f); Prop("KitShelf", V(-29.8f, 0.05f, -19.2f), 0f); Prop("KitDesk", V(-26.8f, 0.05f, -19f), 180f); Prop("KitChair", V(-26.6f, 0.05f, -17.9f), 200f); Prop("KitFan", V(-25.4f, 0.05f, -18.8f), 20f);
            for (int i = 0; i < 4; i++) Prop("KitTyre", V(-18.4f + i % 2 * 0.1f, 0.05f + i * 0.24f, -17.6f), i * 40f); Prop("KitTyre", V(-19.6f, 0.05f, -16.9f), 0f);
            for (int i = 0; i < 5; i++) Prop("KitBarrel", V(-39f + i % 2 * 0.75f, 0.05f, -9.6f + i * 0.72f), i * 70f);
            // The small one: a luggage train that never left, and where somebody slept
            for (int i = 0; i < 2; i++) Prop("BagCart", V(2.6f + i * 3.15f, 0.05f, -12.6f), 180f);
            Prop("SuitcaseOld", V(9.6f, 0.05f, -10.8f), 40f); Prop("SuitcaseGreen", V(10.4f, 0.05f, -11.6f), 120f); Prop("KitBed", V(12.6f, 0.05f, -7.5f), 90f); Prop("KitBoombox", V(12.4f, 0.05f, -5.4f), 250f);
            Prop("RadarDish", V(52f, 0, -14f), 200f); Prop("Barracks", V(-62f, 0, 26f), 90f);
            Prop("Brazier", V(-28f, 0.05f, -4f), 0f); Lamp(V(-28f, 1.6f, -4f), new Color(1f, 0.5f, 0.2f), 13f, 2.2f); Prop("Skeleton", V(-30.6f, 0.05f, -5f), 60f);
            Lamp(V(6f, 6f, -6f), new Color(0.7f, 0.85f, 1f), 14f, 1.1f); Lamp(V(40f, 17.4f, -4f), new Color(1f, 0.25f, 0.15f), 10f, 1.4f); Lamp(V(4f, 2.4f, 38f), new Color(1f, 0.3f, 0.2f), 8f, 1f);
            Box("NameBoard", V(-3f, 2f, -24.1f), V(15f, 4.4f, -23.9f), "Rust"); foreach (float x in new[] { -2f, 14f }) Box("Post", V(x - 0.15f, 0, -24.1f), V(x + 0.15f, 2f, -23.9f), "Rust");
            Sign("AIRFIELD", V(6f, 3.2f, -23.88f), 0f, 0.8f, new Color(0.92f, 0.85f, 0.7f));
            Spawn = new Pose(V(12f, 0.1f, 20f), Quaternion.Euler(0, 200f, 0));
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-6f + i * 4f, 0.1f, 14f));
            RunnerSpawns.Add(V(-60f, 0.1f, 10f)); RunnerSpawns.Add(V(60f, 0.1f, 20f)); RunnerSpawns.Add(V(-20f, 0.1f, 57f)); RunnerSpawns.Add(V(50f, 0.1f, 57f));
            MonsterSpawns.Add(V(-24f, 0.1f, -12f)); HillSpots.Add(V(6f, 0.1f, -4f)); HillSpots.Add(V(-24f, 0.1f, 14f));
            foreach (Vector3 p in new[] { V(-24f, 0.1f, 0), V(8f, 0.1f, 0), V(30f, 0.1f, 8f), V(-58f, 0.1f, -4f), V(58f, 0.1f, 36f), V(-20f, 0.1f, 46f), V(28f, 0.1f, 46f) }) ItemSpots.Add(p);
            Leave(SpawnItem.Plane, V(-60f, 0.2f, 57f), 90f); Leave(SpawnItem.Jeep, V(30f, 0.2f, 20f), 200f); Leave(SpawnItem.Jeep, V(24f, 0.2f, 57f), 90f);
            Centre = V(0, 0, 18f);
        }
    }
}
