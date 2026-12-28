using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>A particle accelerator under the ground: a round lab in the middle, three halls round it, and a tunnel in a ring round everything, right through the detector.
    /// It fires every twenty seconds (Modes/Collider.cs).</summary>
    public class ColliderMap : GameMap
    {
        const float R = 34f, Mid = 1.9f, Pit = -6f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Round(float a, float r, float y = 0f) => Quaternion.Euler(0, a, 0) * V(0, y, r);
        readonly List<Vector3> _warn = new List<Vector3>();

        protected override void BuildGeometry()
        {
            Id = "collider";
            Sky = new Color(0.015f, 0.018f, 0.025f); Horizon = new Color(0.015f, 0.018f, 0.025f); Below = new Color(0.015f, 0.018f, 0.025f); Ambient = new Color(0.50f, 0.53f, 0.58f); SunIntensity = 0f; SunAngles = new Vector3(60f, 30f, 0f); SunColor = new Color(0f, 0f, 0f);
            High = 12f; PlaneRoom = 8f; FallY = -12f; Centre = V(0, 0, 0);
            Roam = new Bounds(V(0, 2f, 5f), V(78f, 18f, 90f)); RoamDetail = 0.25f;
            Tube = new TubeSpec { Middle = V(0, Mid, 0), Point = V(0, Mid, R), Ring = R, Wide = 2.75f };

            // The tunnel: 24 pieces; doors from the three halls and from both sides of the detector
            for (int i = 0; i < 24; i++)
            {
                string bit = i == 0 ? "TubeCore" : i % 6 == 0 || i == 1 || i == 23 ? "TubeDoor" : "TubeBit";
                Prop(bit, Vector3.zero, i * 15f);
                if (i % 2 == 0) Lamp(Round(i * 15f, R, 3.3f), i == 0 ? new Color(1f, 0.75f, 0.45f) : new Color(0.82f, 0.92f, 1f), 9f, 1.05f);
                if (i % 3 == 0) Warn(Round(i * 15f + 5f, R, Mid + 2.62f));
                if (i % 4 == 2) RunnerSpawns.Add(Round(i * 15f, R, 0.1f));
            }
            Lab();
            Hall(90f, 0); Hall(180f, 1); Hall(270f, 2);
            Cavern();

            Spawn = new Pose(V(0, 0.1f, -5f), Quaternion.identity);
            MonsterSpawns.Add(Round(150f, R, 0.1f)); MonsterSpawns.Add(V(9f, Pit + 0.1f, 43f));
            HillSpots.Add(V(0, 0.1f, 7f)); HillSpots.Add(V(-9f, Pit + 0.1f, 36f)); HillSpots.Add(Round(225f, R, 0.1f));
        }

        void Warn(Vector3 at) { Prop("WarnLight", at, 0f, false); _warn.Add(at); }

        /// <summary>A round wall with openings where the corridors come in, floor and ceiling.</summary>
        void Lab()
        {
            const float r = 13f, h = 6f;
            var m = new Mason(Geo, "Lab", Vector3.zero, 0f) { Grime = 0f };
            const int n = 48;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n, b = a + 360f / n, gap = Mathf.Abs(Mathf.DeltaAngle(a + 3.75f, Mathf.Round((a + 3.75f) / 90f) * 90f));
                bool door = gap < 9f;
                Vector3 p = Round(a, r), q = Round(b, r), p1 = Round(a, r + 0.3f), q1 = Round(b, r + 0.3f), up = Vector3.up;
                float from = door ? 3.0f : 0f;
                m.Hexa("LabWall", p + up * from, q + up * from, q1 + up * from, p1 + up * from, p + up * h, q + up * h, q1 + up * h, p1 + up * h);
                if (!door) { m.Quad("NeonBlue", Round(a, r - 0.02f, 3.1f), Round(a, r - 0.02f, 3.18f), Round(b, r - 0.02f, 3.18f), Round(b, r - 0.02f, 3.1f), false); m.Quad("Gunmetal", Round(a, r - 0.03f, 0f), Round(a, r - 0.03f, 0.22f), Round(b, r - 0.03f, 0.22f), Round(b, r - 0.03f, 0f), false); }
                // The ceiling climbs to a ring of light in the middle
                m.Quad("LabPanel", Round(a, 4f, h + 1.6f), Round(b, 4f, h + 1.6f), Round(b, r, h), Round(a, r, h)); m.Quad("LabGlow", Round(a, 3.4f, h + 1.62f), Round(b, 3.4f, h + 1.62f), Round(b, 4f, h + 1.6f), Round(a, 4f, h + 1.6f), false); m.Tri("LabPanel", V(0, h + 1.62f, 0), Round(b, 3.4f, h + 1.62f), Round(a, 3.4f, h + 1.62f));
            }
            m.Round("LabFloor", V(0, -0.4f, 0), r + 0.3f, r + 0.3f, 0.4f, 48);
            m.Done();
            Prop("RingTable", Vector3.zero, 0f); Lamp(V(0, 5.6f, 0), new Color(0.95f, 0.98f, 1f), 19f, 2.3f); Lamp(V(0, 1.7f, 0), new Color(0.4f, 0.8f, 1f), 5f, 0.8f);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                Lamp(Round(a, 8.5f, 4.6f), new Color(0.95f, 0.97f, 1f), 11f, 1.4f);
                Prop("LabArch", Round(i * 90f, 13.1f), i * 90f);
                RunnerSpawns.Add(Round(a, 7f, 0.1f));
            }
            Prop("LabSofa", Round(38f, 10.6f), 218f); Prop("LabSofa", Round(56f, 10.6f), 236f); Prop("HousePlant", Round(28f, 11.8f), 0f); Prop("HousePlant", Round(65f, 11.8f), 0f);
            Prop("LabIsland", Round(135f, 8.8f), 135f); Small(Prop("Microscope", Round(135f, 8.8f, 0.94f), 300f, false)); Prop("LabBench", Round(118f, 11.6f), 298f); Prop("LabBench", Round(152f, 11.6f), 332f);
            Prop("ScreenWall", Round(225f, 12.86f, 2.3f), 45f, false); Prop("ControlDesk", Round(225f, 9.4f), 225f); Prop("OfficeChair", Round(214f, 7.7f), 210f); Prop("OfficeChair", Round(236f, 7.7f), 250f);
            Prop("Lockers", Round(300f, 12f), 120f); Prop("Lockers", Round(309f, 12f), 129f); Prop("Bench", Round(318f, 10.6f), 138f); Prop("FilingCabinet", Round(328f, 12f), 148f); Prop("LabLamp", Round(336f, 11.6f), 0f);
            Warn(V(0, 7.6f, 0)); ItemSpots.Add(Round(315f, 9f, 0.1f)); ItemSpots.Add(Round(130f, 6.6f, 0.1f));
        }

        /// <summary>A corridor out of the lab, a hall, and a door into the tunnel.</summary>
        void Hall(float yaw, int what)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            System.Func<float, float, float, Vector3> at = (x, y, z) => q * V(x, y, z);
            const float a = 17f, b = 28f, w = 8f, h = 4.8f;
            var m = new Mason(Geo, "Hall", Vector3.zero, yaw) { Grime = 0f };
            Way(m, 12.6f, a, 2f, 3f); Way(m, b, R - 2.62f, 1.5f, 2.55f);
            m.Box("LabFloor", -w, -0.4f, a, w, 0f, b); m.Box("LabPanel", -w, h, a, w, h + 0.3f, b, true, Mason.Side.None);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("LabWall", s < 0 ? -w - 0.3f : w, 0, a, s < 0 ? -w : w + 0.3f, h, b);
                m.Box("LabWall", s < 0 ? -w : 2f, 0, a - 0.3f, s < 0 ? -2f : w, h, a); m.Box("LabWall", s < 0 ? -w : 1.5f, 0, b, s < 0 ? -1.5f : w, h, b + 0.3f);
                m.Box("Gunmetal", s < 0 ? -w : w - 0.03f, 0, a, s < 0 ? -w + 0.03f : w, 0.2f, b, false);
                m.Box("LineYellow", s < 0 ? -1.75f : 1.65f, 0.004f, a, s < 0 ? -1.65f : 1.75f, 0.012f, b, false);
                for (int k = 0; k < 3; k++) m.Box("LabGlow", s * 4.6f - 0.18f, h - 0.03f, a + 1.2f + k * 3.4f, s * 4.6f + 0.18f, h, a + 3.0f + k * 3.4f, false, Mason.Side.None);
            }
            m.Box("LabWall", -2f, 3f, a - 0.3f, 2f, h, a, true, Mason.Side.None); m.Box("LabWall", -1.5f, 2.55f, b, 1.5f, h, b + 0.3f, true, Mason.Side.None);
            m.Done();
            Lamp(at(-4.6f, h - 0.4f, 22.5f), new Color(0.9f, 0.96f, 1f), 12f, 1.7f); Lamp(at(4.6f, h - 0.4f, 22.5f), new Color(0.9f, 0.96f, 1f), 12f, 1.7f); Lamp(at(0, 2.7f, 14.8f), new Color(0.75f, 0.9f, 1f), 6f, 0.8f); Lamp(at(0, 2.3f, 29.6f), new Color(1f, 0.6f, 0.3f), 5f, 0.8f);
            Warn(at(0, h, b - 1.2f));
            RunnerSpawns.Add(at(1f, 0.1f, 19f)); ItemSpots.Add(at(0f, 0.1f, 24f)); if (what == 1) HillSpots.Add(at(0, 0.1f, 22f));
            switch (what)
            {
                case 0: // The control room: everybody looks at the big screens
                    Prop("ScreenWall", at(w - 0.03f, 2.5f, 22.5f), yaw - 90f, false); Prop("ScreenWall", at(-w + 0.03f, 2.5f, 22.5f), yaw + 90f, false);
                    foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 20.2f, 24.9f }) { Prop("ControlDesk", at(s * 5.3f, 0, z), yaw + s * 90f); Prop("OfficeChair", at(s * 3.7f, 0, z + 0.4f), yaw + s * 80f); }
                    Prop("FilingCabinet", at(-7.4f, 0, 17.5f), yaw); Prop("HousePlant", at(7.3f, 0, 17.7f), yaw); Prop("HousePlant", at(-7.3f, 0, 27.3f), yaw);
                    break;
                case 1: // Magnets waiting to be put in, and what keeps them cold
                    foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) Prop("BigMagnet", at(s * 4.7f, 0, 19f + k * 2.3f), yaw + s * 3f);
                    Prop("CryoTank", at(-6.2f, 0, 25.6f), yaw + 90f); Prop("CryoTank", at(6.2f, 0, 25.6f), yaw - 90f); Prop("Crate", at(-3.4f, 0, 26.8f), yaw + 20f); Prop("Crate", at(3.6f, 0, 27f), yaw + 50f); Prop("Barrel", at(3.2f, 0, 24.6f), 0f); Prop("Cone", at(-2.4f, 0, 24f), 0f); Prop("Cone", at(2.4f, 0, 18f), 0f); Prop("Trolley", at(-2.9f, 0, 23.2f), yaw + 70f);
                    break;
                default: // Servers and power
                    foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 7; k++) Prop("ServerRack", at(s * 5.9f, 0, 18.4f + k * 0.82f), yaw - s * 90f);
                    for (int k = 0; k < 3; k++) { Prop("PowerCabinet", at(-6.9f + k * 1.5f, 0, 27.5f), yaw + 180f); Prop("PowerCabinet", at(3.9f + k * 1.5f, 0, 27.5f), yaw + 180f); }
                    Prop("OfficeDesk", at(3.4f, 0, 25f), yaw + 200f); Prop("OfficeChair", at(3.2f, 0, 23.9f), yaw + 20f); Prop("FilingCabinet", at(-3.2f, 0, 17.5f), yaw);
                    break;
            }
        }

        /// <summary>A corridor along Z, w to both sides, with pipes under its ceiling.</summary>
        static void Way(Mason m, float z0, float z1, float w, float h)
        {
            m.Box("LabFloor", -w, -0.4f, z0, w, 0f, z1); m.Box("LabPanel", -w, h, z0, w, h + 0.25f, z1, true, Mason.Side.None);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box("LabWall", s < 0 ? -w - 0.25f : w, -0.1f, z0, s < 0 ? -w : w + 0.25f, h + 0.1f, z1);
                m.Box("NeonBlue", s < 0 ? -w : w - 0.02f, 1.1f, z0, s < 0 ? -w + 0.02f : w, 1.16f, z1, false);
                m.Beam("Silver", new Vector3(s * (w - 0.2f), h - 0.14f, z0), new Vector3(s * (w - 0.2f), h - 0.14f, z1), 0.12f, false); m.Beam("Red", new Vector3(s * (w - 0.38f), h - 0.09f, z0), new Vector3(s * (w - 0.38f), h - 0.09f, z1), 0.06f, false);
            }
        }

        /// <summary>The cavern: the detector stands in a pit and the tunnel goes right through it. A walkway in front, doors into the tunnel on both sides, a ramp down.</summary>
        void Cavern()
        {
            const float x = 15f, a = 21.5f, b = 47f, h = 11.5f;
            var m = new Mason(Geo, "Cavern", Vector3.zero, 0f) { Grime = 0f };
            Way(m, 12.6f, a, 2f, 3f);
            m.Box("Concrete", -x, Pit - 0.5f, a, x, Pit, b); m.Box("Concrete", -x, h, a, x, h + 0.5f, b, true, Mason.Side.None);
            m.Box("Concrete", -x, Pit, a - 0.4f, x, -0.4f, a); m.Box("Concrete", -x, 3f, a - 0.4f, x, h, a, true, Mason.Side.None); m.Box("Concrete", -x, -0.4f, a - 0.4f, -2f, 3f, a, true, Mason.Side.None); m.Box("Concrete", 2f, -0.4f, a - 0.4f, x, 3f, a, true, Mason.Side.None);
            m.Box("Concrete", -x, Pit, b, x, h, b + 0.4f);
            foreach (int s in new[] { -1, 1 })
            {
                // The side walls, round the tunnel's hole
                float w0 = s < 0 ? -x - 0.4f : x, w1 = s < 0 ? -x : x + 0.4f, z0 = 27.3f, z1 = 33.8f;
                m.Box("Concrete", w0, Pit, a, w1, h, z0); m.Box("Concrete", w0, Pit, z1, w1, h, b); m.Box("Concrete", w0, Pit, z0, w1, -0.9f, z1); m.Box("Concrete", w0, 4.7f, z0, w1, h, z1, true, Mason.Side.None);
                // Ribs
                for (int k = 0; k < 4; k++) { float z = a + 1.4f + k * 7.4f; if (z > z0 - 0.6f && z < z1 + 0.6f) continue; m.Box("Concrete", s < 0 ? -x : x - 0.45f, Pit, z - 0.4f, s < 0 ? -x + 0.45f : x, h, z + 0.4f); }
                // The bridge to the tunnel's door
                m.Hexa("Gunmetal", V(s * 5.2f, -0.18f, 24f), V(s * 12f, -0.18f, 24f), V(s * 11.6f, -0.18f, 29.6f), V(s * 6.2f, -0.18f, 31f), V(s * 5.2f, 0f, 24f), V(s * 12f, 0f, 24f), V(s * 11.6f, 0f, 29.6f), V(s * 6.2f, 0f, 31f));
                m.Beam("Steel", V(s * 6.3f, Pit, 27.6f), V(s * 6.3f, -0.18f, 27.6f), 0.2f); m.Beam("Steel", V(s * 11.2f, Pit, 27.6f), V(s * 11.2f, -0.18f, 27.6f), 0.2f);
            }
            for (int k = 0; k < 4; k++) m.Box("LabGlow", -12f + k * 7f, h - 0.05f, 30f, -9f + k * 7f, h, 30.5f, false, Mason.Side.None);
            m.Box("Gunmetal", -x, -0.18f, a, x, 0f, 24.05f, true, Mason.Side.None);
            // Down: along the front, under the left bridge
            const float t = 4.8f, e = -13.4f; m.Hexa("Gunmetal", V(e, Pit - 0.1f, 24.05f), V(t, -0.18f, 24.05f), V(t, -0.18f, 26.4f), V(e, Pit - 0.1f, 26.4f), V(e, Pit, 24.05f), V(t, 0f, 24.05f), V(t, 0f, 26.4f), V(e, Pit, 26.4f));
            m.Box("Gunmetal", t - 0.02f, -0.18f, 24.05f, 5.3f, 0f, 26.4f, true, Mason.Side.None);
            m.Done();

            Prop("Detector", V(0, Mid, R), 0f);
            for (int k = 0; k < 10; k++) { float p = -13.5f + k * 3f; if (Mathf.Abs(p) > 5f && Mathf.Abs(p) < 12.5f) continue; if (p > 4.4f && p < 6f) continue; Prop("GantryRail", V(p, 0, 23.95f), 0f); }
            foreach (int s in new[] { -1, 1 }) { Prop("GantryRail", V(s * 11.85f, 0, 25.6f), 94f * s + (s < 0 ? 180f : 0f)); Prop("GantryRail", V(s * 11.65f, 0, 28.4f), 94f * s + (s < 0 ? 180f : 0f)); }
            Prop("GantryRail", V(-5.4f, 0, 25.55f), 90f); Prop("GantryRail", V(-5.9f, 0, 28.5f), 80f); Prop("GantryRail", V(5.8f, 0, 28.3f), 100f);

            Prop("CryoTank", V(-12.6f, Pit, 44.4f), 150f); Prop("CryoTank", V(-9.8f, Pit, 45.2f), 180f); Prop("CryoTank", V(12.8f, Pit, 44.4f), 210f); for (int k = 0; k < 4; k++) Prop("PowerCabinet", V(3f + k * 1.5f, Pit, 46.4f), 180f); for (int k = 0; k < 5; k++) Prop("ServerRack", V(-6f + k * 0.82f, Pit, 46.4f), 180f);
            Prop("BigMagnet", V(11.6f, Pit, 26f), 86f); Prop("BigMagnet", V(9f, Pit, 24.6f), 4f); Prop("Crate", V(13.6f, Pit, 38f), 20f); Prop("Crate", V(12.4f, Pit, 38.4f), 60f); Prop("Crate", V(13.2f, Pit + 0.8f, 38.2f), 40f); Prop("Barrel", V(-13.4f, Pit, 39f), 0f); Prop("Barrel", V(-12.6f, Pit, 39.7f), 40f); Prop("Cone", V(-6f, Pit, 28f), 0f); Prop("Cone", V(6.6f, Pit, 40f), 0f); Prop("RopeCoil", V(7.6f, Pit, 28.4f), 0f);
            Prop("ControlDesk", V(-9f, 0, 22.2f), 0f); Prop("Bench", V(9f, 0, 22.1f), 0f);
            foreach (var p in new[] { V(-8f, 9f, 25f), V(8f, 9f, 25f), V(-9f, 8f, 41f), V(9f, 8f, 41f) }) Lamp(p, new Color(1f, 0.95f, 0.86f), 22f, 2.3f);
            foreach (int s in new[] { -1, 1 }) { Lamp(V(s * 6.4f, Mid + 2f, 30f), new Color(0.45f, 0.8f, 1f), 9f, 1.2f); Lamp(V(s * 10f, -3f, 33f), new Color(1f, 0.85f, 0.65f), 12f, 1.1f); Warn(V(s * 9f, h, 24f)); }
            foreach (var p in new[] { V(-10f, 0.1f, 22.6f), V(10f, 0.1f, 25f), V(-8f, Pit + 0.1f, 42f), V(8f, Pit + 0.1f, 42f) }) RunnerSpawns.Add(p);
            ItemSpots.Add(V(0, Pit + 0.1f, 44f)); ItemSpots.Add(V(-8.4f, 0.1f, 28f)); ItemSpots.Add(V(10f, Pit + 0.1f, 36f));
        }

        protected override void AfterBuild()
        {
            var s = new GameObject("Accelerator").AddComponent<TubeShow>();
            s.transform.SetParent(Dynamic, false);
            s.Tube = Tube; s.Lamps = _warn.ToArray();
        }
    }
}
