using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>St. Nose Hospital: closed for twenty years. Two floors, a morgue, an operating theatre and a helipad on the roof.</summary>
    public class HospitalMap : GameMap
    {
        const float X = 35f, Z = 14f, H = 3.6f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected override void BuildGeometry()
        {
            Id = "hospital";
            Sky = new Color(0.03f, 0.04f, 0.07f); Horizon = new Color(0.1f, 0.13f, 0.16f); Below = new Color(0.03f, 0.03f, 0.04f);
            SunAngles = new Vector3(38f, 215f, 0f); SunColor = new Color(0.3f, 0.4f, 0.55f);
            Fog = true; FogColor = new Color(0.05f, 0.07f, 0.08f); FogStart = 14f; FogEnd = 75f;
            Roam = new Bounds(V(0, 5.5f, -4f), V(88f, 13f, 56f)); FallY = -10f; PlaneRoom = 25f;
            Box("Ground", V(-60, -1f, -50), V(60, -0.02f, 40), "Grass"); Box("Drive", V(-44, -0.3f, -30), V(44, 0.02f, -20), "Asphalt"); Box("Path", V(-4, -0.3f, -20), V(4, 0.04f, -Z), "Concrete");
            Fence(-44, 44, -32, 24, -3, 40);
            Shell();
            for (int f = 0; f < 2; f++) Storey(f * H);
            Ground();
            Upstairs();
            Roof();
            Outside();
            Spawn = new Pose(V(0, 0.1f, -17f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-10.5f + i * 3f, 0.1f, -17.5f));
            RunnerSpawns.Add(V(-30f, 0.1f, 0)); RunnerSpawns.Add(V(20f, H + 0.1f, 0)); RunnerSpawns.Add(V(-20f, H + 0.1f, 0));
            MonsterSpawns.Add(V(30f, 0.1f, 8f)); HillSpots.Add(V(0, 0.1f, -7f)); HillSpots.Add(V(0, H + 0.1f, 0));
            foreach (Vector3 p in new[] { V(-30f, 0.1f, -8f), V(-20f, 0.1f, 9f), V(18f, 0.1f, -8f), V(-10f, H + 0.1f, 8f), V(10f, H + 0.1f, -8f), V(-30f, H + 0.1f, -8f), V(20f, H + 0.1f, 8f) }) ItemSpots.Add(p);
            Centre = V(0, 0, 0);
        }

        void Shell()
        {
            var m = new Mason(Geo, "Hospital", Vector3.zero, 0f) { Grime = 0.5f };
            m.Box("Tile", -X, -0.4f, -Z, X, 0.06f, Z);
            // Upstairs floor, with a hole that fell in over the corridor and the stairs at the end
            m.Box("Tile", -X, H - 0.2f, -Z, -4f, H + 0.06f, Z); m.Box("Tile", 0.5f, H - 0.2f, -Z, 29f, H + 0.06f, Z); m.Box("Tile", -4f, H - 0.2f, -Z, 0.5f, H + 0.06f, -1.4f); m.Box("Tile", -4f, H - 0.2f, 1f, 0.5f, H + 0.06f, Z); m.Box("Tile", 29f, H - 0.2f, -Z, X, H + 0.06f, -2f); m.Box("Tile", 29f, H - 0.2f, 2f, X, H + 0.06f, Z);
            m.Hexa("Concrete", V(-3.4f, 0.05f, -1f), V(0.2f, 0.05f, -1f), V(0.2f, 0.05f, 0.6f), V(-3.4f, 0.05f, 0.6f), V(-3f, 0.7f, -0.8f), V(-0.3f, 0.4f, -0.8f), V(-0.3f, 0.35f, 0.4f), V(-3f, 0.9f, 0.4f));
            m.Box("Concrete", -X, H * 2f, -Z, 29f, H * 2f + 0.3f, Z); m.Box("Concrete", 29f, H * 2f, -Z, X, H * 2f + 0.3f, -2f); m.Box("Concrete", 29f, H * 2f, 2f, X, H * 2f + 0.3f, Z);
            for (int f = 0; f < 2; f++) for (int i = 0; i < 14; i++)
            {
                float y = f * H, a = -X + i * 5f, b = a + 5f;
                foreach (int s in new[] { -1, 1 })
                {
                    float z0 = s < 0 ? -Z : Z - 0.25f, z1 = z0 + 0.25f;
                    if (f == 0 && s < 0 && (i == 6 || i == 7)) { m.Box("Brick", a, 2.7f, z0, b, H, z1); if (i == 6) m.Box("Brick", a, 0, z0, a + 2f, 2.7f, z1); else m.Box("Brick", b - 2f, 0, z0, b, 2.7f, z1); continue; }
                    bool broken = (i * 5 + f * 3 + (s > 0 ? 2 : 0)) % 7 == 0;
                    m.Box("Brick", a, y, z0, b, y + 1f, z1); m.Box("Brick", a, y + 2.5f, z0, b, y + H, z1); m.Box("Brick", a, y + 1f, z0, a + 1.2f, y + 2.5f, z1); m.Box("Brick", b - 1.2f, y + 1f, z0, b, y + 2.5f, z1);
                    m.Beam("White", V((a + b) / 2f, y + 1f, z0 + 0.12f), V((a + b) / 2f, y + 2.5f, z0 + 0.12f), 0.08f);
                    if (!broken) m.Box("Glass", a + 1.2f, y + 1f, z0 + 0.1f, b - 1.2f, y + 2.5f, z0 + 0.14f, true, Mason.Side.None);
                }
            }
            foreach (float x in new[] { -X, X - 0.25f }) m.Box("Brick", x, 0, -Z, x + 0.25f, H * 2f, Z);
            var st = new Mason(Geo, "Stairs", V(33.5f, 0.06f, 0), -90f) { Grime = 0.5f };
            st.Stairs("Concrete", -1.95f, 0.75f, Vector3.zero, 4.5f, H, 15); st.Done();
            // The steps to the roof, over the others
            m.Beam("Metal", V(34f, H, 1.7f), V(34f, H * 2f + 1.2f, 1.7f), 0.1f); m.Beam("Metal", V(33.2f, H, 1.7f), V(33.2f, H * 2f + 1.2f, 1.7f), 0.1f); for (int i = 0; i < 11; i++) m.Beam("Metal", V(33.2f, H + 0.4f + i * 0.4f, 1.7f), V(34f, H + 0.4f + i * 0.4f, 1.7f), 0.1f);
            m.Done();
        }

        /// <summary>Corridor down the middle, rooms of ten metres either side, a doorway to each.</summary>
        void Storey(float y)
        {
            var m = new Mason(Geo, "Rooms", V(0, y, 0), 0f) { Grime = 0.55f };
            string low = y > 1f ? "PaintBlue" : "HouseB", up = "LabWall";
            foreach (int s in new[] { -1, 1 })
            {
                float a = s * 2.4f - 0.1f, b = a + 0.2f;
                for (int i = 0; i < 7; i++)
                {
                    float x0 = -X + i * 10f, mid = x0 + 5f;
                    if (y < 1f && s < 0 && i == 3) continue; // reception is open
                    if (i == 6 && y > 1f) { m.Box(up, x0, 0, a, 29f, H - 0.2f, b); continue; }
                    foreach (var w in new[] { V(x0, mid - 0.9f, 0), V(mid + 0.9f, x0 + 10f, 0) }) { m.Box(low, w.x, 0, a, w.y, 1.3f, b); m.Box(up, w.x, 1.3f, a, w.y, H - 0.2f, b); }
                    m.Box(up, mid - 0.9f, 2.4f, a, mid + 0.9f, H - 0.2f, b);
                    m.Box("Metal", mid - 0.98f, 0, a - 0.04f, mid - 0.9f, 2.46f, b + 0.04f); m.Box("Metal", mid + 0.9f, 0, a - 0.04f, mid + 0.98f, 2.46f, b + 0.04f);
                }
                float z0 = s < 0 ? -Z + 0.2f : 2.4f, z1 = s < 0 ? -2.4f : Z - 0.2f;
                for (int i = 1; i < 7; i++)
                {
                    float x = -X + i * 10f;
                    if ((i + (y > 1f ? 1 : 0) + (s > 0 ? 1 : 0)) % 3 == 0) { float c = (z0 + z1) / 2f; m.Box(up, x - 0.1f, 0, z0, x + 0.1f, H - 0.2f, c - 1f); m.Box(up, x - 0.1f, 0, c + 1f, x + 0.1f, H - 0.2f, z1); m.Box(up, x - 0.1f, 2.4f, c - 1f, x + 0.1f, H - 0.2f, c + 1f); }
                    else m.Box(up, x - 0.1f, 0, z0, x + 0.1f, H - 0.2f, z1);
                }
            }
            for (int i = 0; i < 7; i++) m.Box(i % 3 == 1 ? "Light" : "LabWall", -31f + i * 10f, H - 0.28f, -0.3f, -29f + i * 10f, H - 0.21f, 0.3f, false, Mason.Side.None);
            m.Done();
            for (int i = 1; i < 7; i += 3) Lamp(V(-30f + i * 10f, y + H - 0.7f, 0), new Color(0.75f, 1f, 0.9f), 11f, 1.3f);
        }

        void Bed(Vector3 p, float yaw, bool drip)
        {
            if (!drip) { Prop("KitBed", p, yaw + 180f); return; }
            Prop("Gurney", p, yaw);
            var m = new Mason(Geo, "Drip", p + Quaternion.Euler(0, yaw, 0) * V(0.75f, 0, 0.7f), yaw) { Grime = 0f };
            m.Beam("Metal", V(0, 0, 0), V(0, 1.9f, 0), 0.05f); m.Beam("Metal", V(-0.2f, 1.9f, 0), V(0.2f, 1.9f, 0), 0.04f); m.Box("Blood", 0.1f, 1.45f, -0.04f, 0.26f, 1.85f, 0.04f, false, Mason.Side.None);
            m.Done(false);
        }

        void Ward(float x, float z, float y, int side)
        {
            var m = new Mason(Geo, "Curtains", V(x, y, z), 0f) { Grime = 0.3f };
            for (int i = 0; i < 3; i++)
            {
                Bed(V(x - 3.2f + i * 3.2f, y + 0.06f, z + side * 3.6f), side > 0 ? 0f : 180f, i != 1);
                if (i < 2) { m.Beam("Metal", V(-1.6f + i * 3.2f, 2.3f, side * 1.2f), V(-1.6f + i * 3.2f, 2.3f, side * 5.4f), 0.05f); m.Box("KitchenDoor", -1.64f + i * 3.2f, 0.5f, i == 0 ? side * 3.3f - 1.6f : side * 3.3f - 0.4f, -1.56f + i * 3.2f, 2.3f, side * 3.3f + 1.7f, false, Mason.Side.None); }
            }
            m.Done(false);
            Prop("Nightstand", V(x + 4.2f, y + 0.06f, z + side * 4.6f), side > 0 ? 180f : 0f);
        }

        void Ground()
        {
            // Reception
            var m = new Mason(Geo, "Reception", Vector3.zero, 0f) { Grime = 0.4f };
            m.Box("White", -3f, 0, -5.4f, 3f, 1.05f, -4.6f); m.Box("Wood", -3.1f, 1.05f, -5.6f, 3.1f, 1.14f, -4.5f); m.Box("Red", -0.4f, 1.9f, -2.75f, 0.4f, 3.1f, -2.65f, false, Mason.Side.None); m.Box("Red", -1f, 2.2f, -2.76f, 1f, 2.8f, -2.64f, false, Mason.Side.None); foreach (int s in new[] { -1, 1 }) m.Beam("Metal", V(s * 0.3f, 3.1f, -2.7f), V(s * 0.3f, H, -2.7f), 0.04f);
            // The morgue: drawers in the wall, one pulled out
            for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) { float a = 25.6f + i * 1.45f, b = 0.15f + r * 0.95f; m.Box("Zinc", a, b, 13.1f, a + 1.35f, b + 0.88f, 13.7f); m.Box("Gunmetal", a + 0.5f, b + 0.6f, 13.02f, a + 0.85f, b + 0.68f, 13.1f, false); if (r == 1 && i == 3 || r == 0 && i == 1) { m.Box("Zinc", a + 0.1f, b + 0.05f, 11f, a + 1.25f, b + 0.13f, 13.1f); m.Box("White", a + 0.35f, b + 0.13f, 11.2f, a + 1f, b + 0.42f, 13f); } }
            // Operating theatre
            m.Box("Zinc", 9f, 0, 7.4f, 11f, 0.95f, 8.3f); m.Box("Blood", 9.2f, 0.96f, 7.5f, 10.4f, 0.965f, 8.1f, false); m.Round("White", V(10f, 2.5f, 7.9f), 0.9f, 0.5f, 0.3f, 16); m.Beam("Metal", V(10f, 2.8f, 7.9f), V(10f, H, 7.9f), 0.1f); m.Round("Light", V(10f, 2.47f, 7.9f), 0.75f, 0.75f, 0.03f, 16, false);
            m.Done();
            Sign("ST. NOSE", V(0, 7.92f, -Z - 0.08f), 180f, 1.5f, new Color(0.75f, 0.12f, 0.1f));
            Sign("MORGUE", V(30f, 2.75f, 2.26f), 180f, 0.34f, new Color(0.7f, 0.1f, 0.08f)); Sign("THEATRE", V(10f, 2.75f, 2.26f), 180f, 0.34f, new Color(0.2f, 0.3f, 0.3f)); 
            Lamp(V(0, 2.8f, -8f), new Color(1f, 0.9f, 0.7f), 12f, 1.4f); Lamp(V(10f, 2.3f, 7.9f), new Color(0.9f, 1f, 1f), 7f, 1.6f); Lamp(V(30f, 2.6f, 9f), new Color(0.45f, 0.7f, 1f), 9f, 1.1f); Lamp(V(-20f, 2.6f, 8f), new Color(1f, 0.25f, 0.15f), 9f, 1.2f);
            for (int i = 0; i < 6; i++) Prop("Bench", V(-4.2f + i % 2 * 8.4f, 0.06f, -11.5f + i / 2 * 2f), i % 2 == 0 ? 90f : 270f);
            Ward(-30f, -8f, 0, -1); Ward(-20f, -8f, 0, -1); Ward(-20f, 8f, 0, 1); Ward(-10f, 8f, 0, 1); Ward(20f, -8f, 0, -1);
            for (int i = 0; i < 4; i++) { Prop("Toilet", V(-33.4f + i * 1.9f, 0.06f, 13f), 180f); if (i > 0) Box("Stall", V(-34.4f + i * 1.9f, 0.2f, 11.6f), V(-34.32f + i * 1.9f, 2.2f, 13.7f), "Laminate"); } Prop("Sink", V(-28f, 0.06f, 3f), 0f);
            for (int i = 0; i < 3; i++) Prop("LunchTable", V(-13f + i * 3.2f, 0.06f, -8f), 90f); Prop("Vending", V(-6f, 0.06f, -13.2f), 0f);
            for (int i = 0; i < 4; i++) Prop("KitCabinet", V(7f + i * 0.55f, 0.06f, -13.05f), 0f); Prop("OfficeDesk", V(10f, 0.06f, -8f), 20f); Prop("OfficeChair", V(10f, 0.06f, -9.4f), 200f); Prop("Skeleton", V(13.2f, 0.06f, -12.6f), 215f);
            Prop("Boiler", V(32.6f, 0.06f, -12f), 0f); Prop("Washer", V(27f, 0.06f, -13f), 0f); Prop("Washer", V(28f, 0.06f, -13f), 0f); Prop("ClothesRack", V(30f, 0.06f, -8f), 40f);
            Prop("Gurney", V(-16f, 0.06f, 1.1f), 84f); Prop("KitWheelchair", V(12f, 0.06f, -1.2f), 118f); Prop("KitWheelchair", V(-5.4f, 0.06f, -3.6f), 200f); Prop("KitWheelchair", V(-26f, 0.06f, 1.2f), 40f); Small(Prop("KitCrutches", V(-5.6f, 0.06f, -13.3f), 10f, false)); Small(Prop("KitMedBox", V(1.8f, 1.14f, -5.05f), 190f, false)); Small(Prop("KitPlant", V(-2.4f, 1.14f, -5f), 0f, false)); foreach (float x in new[] { -21.4f, -1.6f, 18.6f }) Small(Prop("KitExtinguisher", V(x, 0.06f, 2.1f), 180f)); foreach (float x in new[] { -11.4f, 8.6f }) Small(Prop("KitBin", V(x, 0.06f, 2f), 180f)); Prop("Gurney", V(25f, 0.06f, 1f), 70f); Prop("Bookcase", V(19.4f, 0.06f, 13.2f), 180f);
        }

        void Upstairs()
        {
            float y = H;
            Ward(-30f, 8f, y, 1); Ward(-20f, 8f, y, 1); Ward(10f, -8f, y, -1); Ward(20f, 8f, y, 1); Ward(-10f, -8f, y, -1);
            // The nursery: little beds and toys that shouldn't be there any more
            for (int i = 0; i < 5; i++) { var m = new Mason(Geo, "Cot", V(-33f + i * 1.7f, y + 0.06f, -11.6f), 0f) { Grime = 0.3f }; m.Box("White", -0.5f, 0.45f, -0.8f, 0.5f, 0.55f, 0.8f); for (int k = 0; k < 7; k++) foreach (int s in new[] { -1, 1 }) m.Beam("White", V(s * 0.5f, 0, -0.8f + k * 0.266f), V(s * 0.5f, 1f, -0.8f + k * 0.266f), 0.05f); foreach (int s in new[] { -1, 1 }) m.Beam("White", V(s * 0.5f, 1f, -0.8f), V(s * 0.5f, 1f, 0.8f), 0.06f); m.Done(false); }
            Prop("RubberChicken", V(-30f, y + 0.08f, -7f), 30f); Prop("MonkeyFigure", V(-28f, y + 0.08f, -6.4f), 200f); Prop("Bongos", V(-32f, y + 0.08f, -5.4f), 0f);
            Sign("NURSERY", V(-30f, y + 2.75f, -2.26f), 0f, 0.34f, new Color(0.9f, 0.5f, 0.6f)); Sign("DIRECTOR", V(20f, y + 2.75f, -2.26f), 0f, 0.34f, new Color(0.2f, 0.3f, 0.3f)); 
            Prop("OldDesk", V(20f, y + 0.06f, -10f), 0f); Prop("OfficeChair", V(20f, y + 0.06f, -11.6f), 10f); Prop("Bookcase", V(16f, y + 0.06f, -13.2f), 0f); Prop("TrophyCase", V(23.6f, y + 0.06f, -13.2f), 0f);
            Prop("KitArmchair", V(-2.6f, y + 0.06f, 8f), 10f); Prop("KitDayBed", V(-0.2f, y + 0.06f, 7.4f), 0f); Prop("KitWheelchair", V(-4.4f, y + 0.06f, 9.2f), 40f); Prop("KitWheelchair", V(13f, y + 0.06f, 0.9f), 250f); Small(Prop("KitCrutches", V(4.4f, y + 0.06f, 13.3f), 190f, false)); Small(Prop("KitExtinguisher", V(-1.6f, y + 0.06f, 2.1f), 180f)); Prop("OldTv", V(-2f, y + 0.06f, 12.8f), 180f); Prop("Gurney", V(9f, y + 0.06f, 1.2f), 100f); Prop("Gurney", V(-22f, y + 0.06f, -1f), 86f); Prop("LockersOpen", V(6f, y + 0.06f, 13.2f), 180f); Prop("Lockers", V(8f, y + 0.06f, 13.2f), 180f);
            Lamp(V(-30f, y + 2.6f, -8f), new Color(1f, 0.6f, 0.75f), 9f, 1.1f); Lamp(V(20f, y + 2.6f, -8f), new Color(1f, 0.8f, 0.5f), 9f, 1.2f); Lamp(V(0, y + 2.4f, 9f), new Color(0.6f, 0.75f, 1f), 9f, 1.1f);
        }

        void Roof()
        {
            float y = H * 2f + 0.3f;
            var m = new Mason(Geo, "Roof", V(0, y, 0), 0f) { Grime = 0.3f };
            foreach (int s in new[] { -1, 1 }) { m.Box("Brick", -X, 0, s * Z - (s > 0 ? 0.3f : 0), X, 0.9f, s * Z + (s > 0 ? 0 : 0.3f)); m.Box("Brick", s * X - (s > 0 ? 0.3f : 0), 0, -Z, s * X + (s > 0 ? 0 : 0.3f), 0.9f, Z); }
            m.Round("Asphalt", V(-14f, 0, 0), 8f, 8f, 0.25f, 28); foreach (int s in new[] { -1, 1 }) m.Box("LineWhite", -14f + s * 2f - 0.5f, 0.25f, -3f, -14f + s * 2f + 0.5f, 0.27f, 3f, false); m.Box("LineWhite", -15.5f, 0.25f, -0.5f, -12.5f, 0.27f, 0.5f, false);
            for (int i = 0; i < 10; i++) { var p = Quaternion.Euler(0, i * 36f, 0) * V(0, 0.25f, 7.6f); m.Box("NeonRed", p.x - 14.1f, 0.25f, p.z - 0.1f, p.x - 13.9f, 0.4f, p.z + 0.1f, false); }
            m.Done();
            Prop("RoofUnit", V(8f, y, 5f), 0f); Prop("RoofUnit", V(14f, y, -6f), 90f); Prop("RoofTank", V(22f, y, 7f), 0f);
            Lamp(V(-14f, y + 2f, 0), new Color(1f, 0.25f, 0.2f), 12f, 1.2f);
        }

        void Outside()
        {
            foreach (float x in new[] { -16f, 14f }) { Prop("SnubVan", V(x, 0.02f, -25f), 84f, true, null, "Paint", new Color(0.92f, 0.92f, 0.9f)); Box("Cross", V(x - 0.1f, 1.2f, -26.2f), V(x + 0.1f, 1.8f, -26.18f), "Red", false, false); }
            for (int i = 0; i < 7; i++) Prop("LampPost", V(-39f + i * 13f, 0, -19.4f), 180f);
            for (int i = 0; i < 16; i++) Prop(i % 3 == 0 ? "Bush" : "DeadTree", V(-42f + i * 5.6f, -0.05f, i % 2 == 0 ? 18f + i % 4 : -31f), i * 47f);
            Prop("Dumpster", V(38f, 0, 6f), 90f); Prop("GibbetCage", V(-40f, 0, 6f), 0f); Prop("Bench", V(-8f, 0.02f, -16f), 0f); Prop("Bench", V(8f, 0.02f, -16f), 0f);
            Lamp(V(0, 3f, -17f), new Color(0.8f, 0.9f, 1f), 13f, 1.4f);
        }
    }

    /// <summary>The Banana Express: a train that never stops, right through the desert. Don't fall off.</summary>
    public class TrainMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        const float Deck = 1.2f, Long = 13f, Step = 14.4f;
        Mason _m;

        protected override void BuildGeometry()
        {
            Id = "train";
            Sky = new Color(0.32f, 0.55f, 0.85f); Horizon = new Color(1f, 0.78f, 0.5f); Below = new Color(0.8f, 0.55f, 0.32f);
            SunAngles = new Vector3(24f, -62f, 0f); SunColor = new Color(1f, 0.85f, 0.62f); Clouds = 0.25f;
            Fog = true; FogColor = new Color(0.95f, 0.76f, 0.54f); FogStart = 70f; FogEnd = 190f;
            Roam = new Bounds(V(0, 4f, 0), V(9f, 9f, 122f)); FallY = -3.4f; PlaneRoom = 60f;
            _m = new Mason(Geo, "Train", Vector3.zero, 0f) { Grime = 0.35f };
            for (int i = 0; i < 8; i++) Carriage(i, -50.4f + i * Step);
            _m.Done();
            Desert();
            Spawn = new Pose(V(0, Deck + 0.1f, 0f), Quaternion.identity);
            foreach (float z in new[] { -50f, -46f, -34f, -21f, -9f, -5f, 5f, 9f, 21f, 35f, 38f }) RunnerSpawns.Add(V(z == -9f || z == -5f ? 1.15f : z == 38f ? -0.9f : 0.4f, Deck + 0.1f, z));
            MonsterSpawns.Add(V(0, Deck + 0.1f, -50f)); HillSpots.Add(V(0, Deck + 0.1f, 7f)); HillSpots.Add(V(0, Deck + 0.1f, -22f));
            foreach (float z in new[] { -48f, -32f, -19f, -4f, 10f, 24f, 38f }) ItemSpots.Add(V(z == -4f ? 1.1f : -0.4f, Deck + 0.1f, z));
            Centre = V(0, Deck, 0);
        }

        void Carriage(int i, float z)
        {
            var m = _m;
            float a = z - Long * 0.5f, b = z + Long * 0.5f;
            m.Box("Gunmetal", -1.9f, Deck - 0.45f, a, 1.9f, Deck - 0.12f, b, true, Mason.Side.None); m.Box("Plank", -2f, Deck - 0.12f, a, 2f, Deck, b);
            foreach (float w in new[] { a + 1.6f, a + 3f, b - 3f, b - 1.6f }) foreach (int s in new[] { -1, 1 }) Wheel(s * 1.35f, w);
            if (i < 7) { m.Box("Metal", -1.35f, Deck - 0.2f, b, 1.35f, Deck - 0.02f, b + Step - Long); foreach (int s in new[] { -1, 1 }) m.Beam("Metal", V(s * 1.35f, Deck + 0.9f, b - 0.1f), V(s * 1.35f, Deck + 0.9f, b + Step - Long + 0.1f), 0.06f); }
            switch (i)
            {
                case 0: // The last one: a balcony
                    Cabin(a + 3f, b, "Red", "RoyalRed", false);
                    foreach (int s in new[] { -1, 1 }) m.Beam("OldGold", V(s * 1.9f, Deck + 1f, a), V(s * 1.9f, Deck + 1f, a + 3f), 0.08f);
                    m.Beam("OldGold", V(-1.9f, Deck + 1f, a + 0.05f), V(1.9f, Deck + 1f, a + 0.05f), 0.08f); for (int k = 0; k < 9; k++) m.Beam("OldGold", V(-1.9f + k * 0.475f, Deck, a + 0.05f), V(-1.9f + k * 0.475f, Deck + 1f, a + 0.05f), 0.05f);
                    Prop("KitArmchair", V(0.9f, Deck, z + 3f), 200f); Prop("KitTallClock", V(1.35f, Deck, z + 0.6f), 270f, false).transform.localScale = Vector3.one * 0.85f; NoNav(Prop("KitChandelier", V(0, Deck + 2.8f, z + 2f), 0f, false)).transform.localScale = Vector3.one * 0.7f; Prop("Piano", V(-1.3f, Deck, z + 4f), 90f); Lamp(V(0, Deck + 2.3f, z + 2f), new Color(1f, 0.75f, 0.45f), 8f, 1.4f);
                    break;
                case 1: // Crates and barrels on a flat car
                    for (int k = 0; k < 12; k++) { float s = 0.7f + k % 3 * 0.25f; Prop(k % 4 == 3 ? "KitBarrel" : "Crate", V(k % 2 == 0 ? -1.35f : 1.35f, Deck, a + 1.3f + k * 0.92f), k * 33f).transform.localScale = Vector3.one * (k % 4 == 3 ? 1f : 0.8f + s); }
                    break;
                case 2: Cabin(a, b, "Green", "Wood", false); for (int k = 0; k < 7; k++) foreach (int s in new[] { -1, 1 }) Prop("CinemaSeat", V(s * 1.35f, Deck, a + 1.9f + k * 1.5f), k % 2 == 0 ? 0f : 180f); Lamp(V(0, Deck + 2.3f, z), new Color(1f, 0.8f, 0.5f), 9f, 1.3f); break;
                case 3: // A tank: along it, or over it
                    for (int k = 0; k < 14; k++) { float t0 = k * Mathf.PI * 2f / 14f, t1 = (k + 1) * Mathf.PI * 2f / 14f; Vector3 p = V(-0.85f + Mathf.Cos(t0) * 1.15f, Deck + 1.4f + Mathf.Sin(t0) * 1.15f, 0), q = V(-0.85f + Mathf.Cos(t1) * 1.15f, Deck + 1.4f + Mathf.Sin(t1) * 1.15f, 0), c = V(-0.85f, Deck + 1.4f, 0); m.Quad(k % 7 < 5 ? "Yellow" : "Black", q + V(0, 0, a + 1f), q + V(0, 0, b - 1f), p + V(0, 0, b - 1f), p + V(0, 0, a + 1f)); m.Tri("Yellow", c + V(0, 0, b - 1f), p + V(0, 0, b - 1f), q + V(0, 0, b - 1f)); m.Tri("Yellow", c + V(0, 0, a + 1f), q + V(0, 0, a + 1f), p + V(0, 0, a + 1f)); }
                    m.Round("Gunmetal", V(-0.85f, Deck + 2.45f, z), 0.6f, 0.6f, 0.45f, 12); foreach (float w in new[] { a + 2f, z, b - 2f }) m.Box("Gunmetal", -1.7f, Deck, w - 0.2f, 0.1f, Deck + 0.5f, w + 0.2f); foreach (int s in new[] { -1, 1 }) { m.Beam("Metal", V(s * 1.95f, Deck + 0.9f, a), V(s * 1.95f, Deck + 0.9f, b), 0.08f); Sign("BANANA OIL", V(-0.85f + s * 1.2f, Deck + 1.45f, z), s * 90f, 1f, Color.black); }
                    break;
                case 4: // An empty boxcar with its doors open: the ring of this place
                    m.Box("RustPaint", -2f, Deck, a, -1.85f, Deck + 2.9f, z - 2.2f); m.Box("RustPaint", -2f, Deck, z + 2.2f, -1.85f, Deck + 2.9f, b); m.Box("RustPaint", 1.85f, Deck, a, 2f, Deck + 2.9f, z - 2.2f); m.Box("RustPaint", 1.85f, Deck, z + 2.2f, 2f, Deck + 2.9f, b);
                    Ends(a, b, "RustPaint", 2.9f); m.Box("Rust", -2.1f, Deck + 2.9f, a, 2.1f, Deck + 3.05f, b); for (int k = 0; k < 5; k++) Prop("BoxPile", V(k % 2 == 0 ? -1.2f : 1.2f, Deck, a + 1f + k * 0.9f), k * 90f); Lamp(V(0, Deck + 2.3f, z), new Color(1f, 0.8f, 0.55f), 8f, 1.1f);
                    break;
                case 5: // Prisoners: a cage
                    for (int k = 0; k <= 16; k++) foreach (int s in new[] { -1, 1 }) if (k != 8 && k != 7) m.Beam("Gunmetal", V(s * 1.9f, Deck, a + 0.1f + k * (Long - 0.2f) / 16f), V(s * 1.9f, Deck + 2.6f, a + 0.1f + k * (Long - 0.2f) / 16f), 0.1f);
                    m.Box("Gunmetal", -2f, Deck + 2.6f, a, 2f, Deck + 2.75f, b); Prop("Skeleton", V(1f, Deck, a + 1.4f), 200f); Prop("Bench", V(-1.2f, Deck, z + 3f), 90f); Prop("Treasure", V(1f, Deck, b - 1.4f), 250f);
                    break;
                case 6: // Coal
                    m.Box("Black", -2f, Deck, a, -1.85f, Deck + 1.5f, b); m.Box("Black", 1.85f, Deck, a, 2f, Deck + 1.5f, b); Prop("Boulder", V(-0.6f, Deck - 0.1f, z - 2f), 0f, true, null, "Rock", new Color(0.1f, 0.1f, 0.11f)); Prop("Boulder", V(0.6f, Deck - 0.1f, z + 1.6f), 80f, true, null, "Rock", new Color(0.12f, 0.12f, 0.13f)); Prop("Boulder", V(-0.7f, Deck - 0.1f, z + 4.4f), 170f, true, null, "Rock", new Color(0.1f, 0.1f, 0.11f));
                    break;
                case 7: Engine(a, b); break;
            }
        }

        void Wheel(float x, float z)
        {
            var c = V(x, Deck - 0.85f, z);
            for (int k = 0; k < 12; k++) { Vector3 p = Quaternion.Euler(k * 30f, 0, 0) * V(0, 0.48f, 0), q = Quaternion.Euler(k * 30f + 30f, 0, 0) * V(0, 0.48f, 0); foreach (int s in new[] { -1, 1 }) { Vector3 o = V(s * 0.1f, 0, 0); if (s > 0) _m.Tri("Metal", c + o, c + p + o, c + q + o, false); else _m.Tri("Metal", c + o, c + q + o, c + p + o, false); } _m.Quad("Gunmetal", c + p - V(0.1f, 0, 0), c + q - V(0.1f, 0, 0), c + q + V(0.1f, 0, 0), c + p + V(0.1f, 0, 0), false); }
        }

        void Ends(float a, float b, string mat, float high)
        {
            foreach (float z in new[] { a, b - 0.15f }) { _m.Box(mat, -2f, Deck, z, -0.95f, Deck + high, z + 0.15f); _m.Box(mat, 0.95f, Deck, z, 2f, Deck + high, z + 0.15f); _m.Box(mat, -0.95f, Deck + 2.2f, z, 0.95f, Deck + high, z + 0.15f); }
        }

        /// <summary>A carriage with windows and a door at both ends.</summary>
        void Cabin(float a, float b, string paint, string inside, bool dark)
        {
            foreach (int s in new[] { -1, 1 })
            {
                float x0 = s < 0 ? -2f : 1.85f, x1 = x0 + 0.15f;
                _m.Box(paint, x0, Deck, a, x1, Deck + 1f, b); _m.Box(paint, x0, Deck + 2.1f, a, x1, Deck + 2.8f, b); _m.Box("OldGold", x0 - 0.02f, Deck + 0.94f, a, x1 + 0.02f, Deck + 1.02f, b, false, Mason.Side.None);
                int n = Mathf.RoundToInt((b - a) / 1.6f);
                for (int k = 0; k <= n; k++) { float z = Mathf.Lerp(a, b - 0.3f, k / (float)n); _m.Box(paint, x0, Deck + 1f, z, x1, Deck + 2.1f, z + 0.3f); }
            }
            Ends(a, b, paint, 2.8f);
            _m.Box(inside, -2.15f, Deck + 2.8f, a - 0.3f, 2.15f, Deck + 2.95f, b + 0.3f); _m.Box(paint, -1.1f, Deck + 2.95f, a, 1.1f, Deck + 3.3f, b);
        }

        void Engine(float a, float b)
        {
            Cabin(a, a + 4f, "Black", "Red", true);
            for (int k = 0; k < 16; k++) { float t0 = k * Mathf.PI / 8f, t1 = (k + 1) * Mathf.PI / 8f; Vector3 p = V(Mathf.Cos(t0) * 1.35f, Deck + 1.5f + Mathf.Sin(t0) * 1.35f, 0), q = V(Mathf.Cos(t1) * 1.35f, Deck + 1.5f + Mathf.Sin(t1) * 1.35f, 0); _m.Quad("Black", q + V(0, 0, a + 4f), q + V(0, 0, b - 0.6f), p + V(0, 0, b - 0.6f), p + V(0, 0, a + 4f)); _m.Tri("Red", V(0, Deck + 1.5f, b - 0.55f), p + V(0, 0, b - 0.6f), q + V(0, 0, b - 0.6f)); }
            _m.Round("Black", V(0, Deck + 2.7f, b - 2f), 0.4f, 0.75f, 1.6f, 14); _m.Round("OldGold", V(0, Deck + 2.7f, b - 5f), 0.55f, 0.35f, 0.8f, 14); _m.Round("Light", V(0, Deck + 2.85f, b - 0.9f), 0.3f, 0.3f, 0.4f, 12, false);
            _m.Hexa("Red", V(-1.8f, 0.15f, b), V(1.8f, 0.15f, b), V(0.2f, 0.15f, b + 2f), V(-0.2f, 0.15f, b + 2f), V(-1.6f, Deck, b), V(1.6f, Deck, b), V(0.2f, Deck - 0.4f, b + 0.6f), V(-0.2f, Deck - 0.4f, b + 0.6f));
            Lamp(V(0, Deck + 1.5f, a + 2f), new Color(1f, 0.5f, 0.2f), 7f, 1.8f); Sign("BANANA EXPRESS", V(1.42f, Deck + 1.6f, b - 4.6f), 90f, 0.7f, new Color(1f, 0.8f, 0.25f)); Sign("BANANA EXPRESS", V(-1.42f, Deck + 1.6f, b - 4.6f), 270f, 0.7f, new Color(1f, 0.8f, 0.25f));
        }

        void Desert()
        {
            // The ground is only there to look at: whoever falls off is gone.
            Box("Sand", V(-320, -1.2f, -320), V(320, -0.25f, 320), "Sand", false, false);
            foreach (int s in new[] { -1, 1 }) Box("Rail", V(s * 1.35f - 0.06f, -0.25f, -260), V(s * 1.35f + 0.06f, -0.12f, 260), "Metal", false, false);
            var go = new GameObject("Passing");
            go.transform.SetParent(Dynamic, false);
            var roll = go.AddComponent<Rolling>();
            roll.Speed = 15f; roll.Half = 150f;
            System.Func<string, Vector3, float, float, GameObject> pass = (model, p, yaw, size) => { var x = Prop(model, p, yaw, false, go.transform); x.transform.localScale = Vector3.one * size; return x; };
            for (int i = 0; i < 60; i++) { var t = Make.Shape(PrimitiveType.Cube, go.transform, "Sleeper", V(0, -0.24f, -150f + i * 5f), V(3.6f, 0.08f, 0.6f), "Bark"); }
            for (int i = 0; i < 84; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, far = 7f + (i * 37 % 100) * 0.7f, z = -150f + (i * 61 % 300);
                string what = i % 6 == 0 ? "Boulder" : i % 11 == 0 ? "DeadTree" : i % 13 == 0 ? "SkullRock" : "Cactus";
                pass(what, V(side * (what == "SkullRock" ? far + 30f : far), what == "SkullRock" ? 1.5f : -0.3f, z), i * 71f, what == "SkullRock" ? 2f : 0.9f + i % 5 * 0.2f);
            }
            for (int i = 0; i < 10; i++) pass("TelegraphPole", V(5.6f, -0.25f, -150f + i * 30f), 0f, 1f);
            for (int i = 0; i < 9; i++) pass("Mesa", V((i % 2 == 0 ? 1f : -1f) * (95f + i * 6f), -0.6f, -150f + i * 33f), i * 73f, 0.8f + i % 3 * 0.35f);
        }
    }
}
