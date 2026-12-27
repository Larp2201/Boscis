using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The west wing of the lab, through the two arches in the hall's west wall: an arcade, a sea with a glass tunnel through it,
    /// a room for the band, and at the far end what you've done so far (Hub/Arcade, SeaLife, Band and Trophies make it all work).
    /// </summary>
    public partial class HubMap
    {
        const float West = -37f, WH = 4.6f, SeaS = -5.7f, SeaN = 6f, TunX = -27f, TunZ = 0.2f, Half = 1.75f, FarW = -50f;
        /// <summary>The games in the arcade: where they stand, and which one it is (3 = the one that doesn't work, in the south row).</summary>
        readonly List<KeyValuePair<Pose, int>> _cabs = new List<KeyValuePair<Pose, int>>();
        const float CabSize = 0.72f;
        static readonly Vector3 Whack = new Vector3(-19.4f, 0, -6.75f), Claw = new Vector3(-22.7f, 0, -6.6f), Cage = new Vector3(-32.6f, 0, -7.4f);
        const float StageTop = 0.36f;
        static readonly Vector3 Kit = new Vector3(-34.3f, StageTop, 11f), Axe = new Vector3(-32.2f, StageTop, 13.6f), Low = new Vector3(-32.2f, StageTop, 14.7f), Horn = new Vector3(-31.4f, StageTop, 12.6f), SynthAt = new Vector3(-31.6f, StageTop, 8.1f), Mic = new Vector3(-31.2f, StageTop, 9.6f);
        static readonly Vector3 TinyLab = new Vector3(-43.5f, 0.6f, TunZ);
        /// <summary>How small the lab in the lab is.</summary>
        public const float Tiny = 1f / 36f;

        void Wing()
        {
            var a = new Vector3(TunX, 3.4f, 3.2f);
            WallX("WingS", Z0, West, -X, WH, "LabWall");
            WallX("WingN", Z1, West, -X, WH, "LabWall");
            WallX("SeaWallS", SeaS, West, -X, WH, "LabWall", a);
            WallX("SeaWallN", SeaN, West, -X, WH, "LabWall", a);
            WallZ("WingW", West, Z0, Z1, WH, "LabWall", new Vector3(TunZ, 3.4f, 3.2f));
            NoNav(Box("WingRoof", new Vector3(West - 0.3f, WH, Z0 - 0.3f), new Vector3(-X - 0.15f, WH + 0.3f, Z1 + 0.3f), "Ceiling"));
            foreach (float z in new[] { DoorA, DoorB }) Arch(new Vector3(-X, 0, z), 90f);
            Sign("ARCADE", new Vector3(-15.5f, 4.5f, DoorA), 90f, 0.62f, new Color(1f, 0.45f, 0.8f));
            Sign("MUSIC", new Vector3(-15.5f, 4.5f, DoorB), 90f, 0.62f, new Color(1f, 0.75f, 0.25f));
            ArcadeRoom();
            Sea();
            MusicRoom();
            TrophyRoom();
        }

        // ---------------------------------------------------------------- the arcade

        void ArcadeRoom()
        {
            const float n = SeaS - 0.15f, s = Z0 + 0.15f, w = West + 0.15f, e = -X - 0.15f;
            Box("ArcadeFloor", new Vector3(West, -0.2f, Z0), new Vector3(-X, 0f, SeaS), "ArcadeFloor");
            // Dark walls in front of the white ones, glowing lines on them.
            NoNav(Box("ArcadeWall", new Vector3(w, 0, s), new Vector3(e, WH, s + 0.08f), "ArcadeWall"));
            NoNav(Box("ArcadeWall", new Vector3(w, 0, s), new Vector3(w + 0.08f, WH, n), "ArcadeWall"));
            foreach (var p in new[] { new Vector2(w, TunX - 2.12f), new Vector2(TunX + 2.12f, e) }) NoNav(Box("ArcadeWall", new Vector3(p.x, 0, n - 0.08f), new Vector3(p.y, WH, n), "ArcadeWall"));
            foreach (var p in new[] { new Vector2(s, DoorA - 2.12f), new Vector2(DoorA + 2.12f, n) }) NoNav(Box("ArcadeWall", new Vector3(e - 0.08f, 0, p.x), new Vector3(e, WH, p.y), "ArcadeWall"));
            NoNav(Box("ArcadeRoof", new Vector3(w, WH - 0.12f, s), new Vector3(e, WH, n), "Shadow"));
            var neon = new[] { "NeonPink", "NeonBlue", "NeonGreen", "NeonOrange", "NeonPurple" };
            for (int i = 0; i < 3; i++)
            {
                float y = 2.3f + i * 0.26f;
                Deco("Neon", new Vector3((w + e) * 0.5f, y, s + 0.1f), new Vector3(e - w - 0.2f, 0.05f, 0.04f), neon[i]);
                Deco("Neon", new Vector3(w + 0.1f, y, (s + n) * 0.5f), new Vector3(0.04f, 0.05f, n - s - 0.2f), neon[i]);
            }
            // A carpet like they all have.
            var rng = new System.Random(8);
            for (int i = 0; i < 84; i++)
            {
                float x = Mathf.Lerp(w + 0.5f, e - 0.5f, (float)rng.NextDouble()), z = Mathf.Lerp(s + 0.5f, n - 0.5f, (float)rng.NextDouble());
                string mat = neon[i % 5];
                if (i % 3 == 0) Make.Shape(PrimitiveType.Cylinder, Geo, "Spot", new Vector3(x, 0.003f, z), new Vector3(0.16f, 0.003f, 0.16f), mat);
                else Deco("Dash", new Vector3(x, 0.003f, z), i % 3 == 1 ? new Vector3(0.42f, 0.006f, 0.05f) : new Vector3(0.2f, 0.006f, 0.2f), mat, i * 37f);
            }
            // Rings of light under the roof.
            foreach (var c in new[] { new Vector3(-31.5f, 0, -13.5f), new Vector3(-22f, 0, -13f) })
                for (int i = 0; i < 24; i++)
                {
                    float b = i * 15f;
                    Deco("RoofRing", c + Quaternion.Euler(0, b, 0) * new Vector3(0, WH - 0.16f, 2.3f), new Vector3(0.62f, 0.06f, 0.07f), neon[i / 8 % 3], b);
                    Deco("RoofRing", c + Quaternion.Euler(0, b, 0) * new Vector3(0, WH - 0.16f, 1.5f), new Vector3(0.41f, 0.06f, 0.07f), neon[(i / 8 + 1) % 3], b);
                }
            for (int i = 0; i < 4; i++) _cabs.Add(new KeyValuePair<Pose, int>(new Pose(new Vector3(-20.2f - i * 1.7f, 0, s + 0.42f), Quaternion.identity), i == 3 ? 5 : i));
            for (int i = 0; i < 4; i++) _cabs.Add(new KeyValuePair<Pose, int>(new Pose(new Vector3(w + 0.42f, 0, -18.2f + i * 1.7f), Quaternion.Euler(0, 90f, 0)), i == 0 ? 3 : i == 1 ? 6 : i - 1));
            foreach (var c in _cabs)
            {
                float yaw = c.Key.rotation.eulerAngles.y;
                NoNav(Prop("ArcadeCab", c.Key.position, yaw)).transform.localScale = Vector3.one * CabSize;
                Spot(c.Key.position + c.Key.rotation * new Vector3(0, 0, 0.85f), c.Key.position, Gesture.Reach, Gesture.Reach, Gesture.Cheer, Gesture.ChestBeat);
            }
            NoNav(Prop("WhackBox", Whack, 180f));
            NoNav(Prop("ClawBox", Claw, 180f)).transform.localScale = Vector3.one * ClawSize;
            HoopMachine();
            Prop("Jukebox", new Vector3(-16.75f, 0, -17.6f), -90f);
            NoNav(Prop("Vending", new Vector3(-16.7f, 0, -7.6f), -90f)).transform.localScale = Vector3.one * 0.85f;
            Sofa(new Vector3(-26.4f, 0, -12.2f), 180f, 2.6f);
            Sofa(new Vector3(-26.4f, 0, -13.6f), 0f, 2.6f);
            foreach (float x in new[] { -0.6f, 0.6f }) { Seat(new Vector3(-26.4f, 0, -12.2f), 180f, x, new[] { Gesture.Sit, Gesture.Eat }); Seat(new Vector3(-26.4f, 0, -13.6f), 0f, x, new[] { Gesture.Sit, Gesture.Laugh }); }
            Lamp(new Vector3(-31.5f, 3.4f, -13.5f), new Color(0.75f, 0.45f, 1f), 12f, 1.1f);
            Lamp(new Vector3(-22f, 3.4f, -13f), new Color(1f, 0.5f, 0.85f), 12f, 1.1f);
            Lamp(new Vector3(-27f, 3f, -7.5f), new Color(0.4f, 0.75f, 1f), 7f, 0.8f);
        }

        const float ClawSize = 0.88f, CageSize = 1.35f;
        static Vector3 CageRim => Cage + Quaternion.Euler(0, 180f, 0) * new Vector3(0, 1.75f, -0.72f) * CageSize;

        void HoopMachine()
        {
            const float k = CageSize;
            var turn = Quaternion.Euler(0, 180f, 0);
            Prop("HoopCage", Cage, 180f, false).transform.localScale = Vector3.one * k;
            // The ball rolls back to you by itself.
            var ramp = new GameObject("CageRamp");
            ramp.transform.SetParent(Geo, false);
            ramp.transform.localPosition = Cage + turn * new Vector3(0, 0.52f, 0.12f) * k;
            ramp.transform.localRotation = turn * Quaternion.Euler(7f, 0, 0);
            ramp.AddComponent<BoxCollider>().size = new Vector3(1.26f, 0.05f, 2.4f) * k;
            NoNav(ramp);
            foreach (int s in new[] { -1, 1 }) Barrier(Cage + new Vector3((s * 0.65f - 0.03f) * k, 0, -1.28f * k), Cage + new Vector3((s * 0.65f + 0.03f) * k, 0.72f * k, 1.06f * k));
            Barrier(Cage + new Vector3(-0.65f * k, 0, -1.31f * k), Cage + new Vector3(0.65f * k, 0.70f * k, -1.24f * k));
            Barrier(Cage + new Vector3(-0.58f * k, 1.59f * k, 0.95f * k), Cage + new Vector3(0.58f * k, 2.37f * k, 1.01f * k));
            // Nets at the sides and the back, or it's gone.
            foreach (int s in new[] { -1, 1 }) Barrier(Cage + new Vector3((s * 0.66f - 0.02f) * k, 0.7f * k, -0.2f * k), Cage + new Vector3((s * 0.66f + 0.02f) * k, 2.45f * k, 1.0f * k));
            RimRing(CageRim);
            Lamp(CageRim + new Vector3(0, 1f, -1.2f), new Color(1f, 0.8f, 0.55f), 5f, 0.9f);
        }

        // ---------------------------------------------------------------- the sea

        void Sea()
        {
            const float e = -X - 0.15f, w = West + 0.15f, n = SeaN - 0.15f, s = SeaS + 0.15f;
            Box("SeaFloor", new Vector3(West, -0.25f, SeaS), new Vector3(-X, -0.02f, SeaN), "Sand");
            Box("TunnelFloor", new Vector3(TunX - Half, -0.1f, SeaS), new Vector3(TunX + Half, 0f, SeaN), "HullDark");
            Box("TunnelFloor", new Vector3(West - 0.15f, -0.1f, TunZ - Half), new Vector3(TunX - Half, 0f, TunZ + Half), "HullDark");
            System.Func<float, float, float> dune = (x, z) => 0.10f + 0.30f * Mathf.PerlinNoise(x * 0.35f + 9f, z * 0.35f + 4f) * Mathf.Clamp01(Mathf.Min(Mathf.Abs(x - TunX) - Half, 1.2f) + 0.1f);
            System.Func<float, float, float> dune2 = (x, z) => 0.10f + 0.30f * Mathf.PerlinNoise(x * 0.35f + 9f, z * 0.35f + 4f) * Mathf.Clamp01(Mathf.Abs(z - TunZ) - Half + 0.1f);
            System.Func<float, float, float> shade = (x, z) => 0.6f + 0.4f * Mathf.PerlinNoise(x * 0.8f, z * 0.8f);
            Land(dune, TunX + Half, e, s, n, 0.45f, "Sand", shade);
            Land(dune2, w, TunX - Half, s, TunZ - Half, 0.45f, "Sand", shade);
            Land(dune2, w, TunX - Half, TunZ + Half, n, 0.45f, "Sand", shade);
            // Blue as far as you can see. The wall to the hall has a window in it.
            System.Action<Vector3, Vector3> blue = (a, b) => NoNav(Box("SeaBlue", a, b, "TankBack", false, false));
            foreach (var p in new[] { new Vector2(w, TunX - Half), new Vector2(TunX + Half, e) })
            {
                blue(new Vector3(p.x, 0, n - 0.03f), new Vector3(p.y, WH, n));
                blue(new Vector3(p.x, 0, s), new Vector3(p.y, WH, s + 0.03f));
            }
            foreach (var p in new[] { new Vector2(s, TunZ - Half), new Vector2(TunZ + Half, n) }) blue(new Vector3(w, 0, p.x), new Vector3(w + 0.03f, WH, p.y));
            foreach (var p in new[] { new Vector2(s, Window - 2.9f), new Vector2(Window + 2.9f, n) }) if (p.y > p.x) blue(new Vector3(e - 0.03f, 0, p.x), new Vector3(e, WH, p.y));
            blue(new Vector3(e - 0.03f, 3.8f, Window - 2.9f), new Vector3(e, WH, Window + 2.9f));
            blue(new Vector3(w, WH - 0.04f, s), new Vector3(e, WH, n));
            foreach (var p in new[] { new Vector3(-20.6f, 0, -3.2f), new Vector3(-20.6f, 0, 2.6f), new Vector3(-32.8f, 0, -3.7f), new Vector3(-32.8f, 0, 4f), new Vector3(-24f, 0, 0) })
                Make.Shape(PrimitiveType.Cylinder, Geo, "SeaLamp", new Vector3(p.x, WH - 0.05f, p.z), new Vector3(1.2f, 0.01f, 1.2f), "Light");

            // The tunnel: glass on both sides and over your head.
            System.Action<Vector3, Vector3> pane = (a, b) => NoNav(Box("SeaPane", a, b, "SeaGlass", false));
            pane(new Vector3(TunX + Half, 0, SeaS), new Vector3(TunX + Half + 0.06f, 3.3f, SeaN));
            pane(new Vector3(TunX - Half - 0.06f, 0, SeaS), new Vector3(TunX - Half, 3.3f, TunZ - Half));
            pane(new Vector3(TunX - Half - 0.06f, 0, TunZ + Half), new Vector3(TunX - Half, 3.3f, SeaN));
            pane(new Vector3(TunX - Half, 3.27f, SeaS), new Vector3(TunX + Half, 3.33f, SeaN));
            pane(new Vector3(West, 0, TunZ - Half - 0.06f), new Vector3(TunX - Half, 3.3f, TunZ - Half));
            pane(new Vector3(West, 0, TunZ + Half), new Vector3(TunX - Half, 3.3f, TunZ + Half + 0.06f));
            pane(new Vector3(West, 3.27f, TunZ - Half), new Vector3(TunX - Half, 3.33f, TunZ + Half));
            foreach (float z in new[] { SeaS, SeaN }) Arch(new Vector3(TunX, 0, z), 0f);
            foreach (float z in new[] { -3.4f, TunZ - Half, TunZ + Half, 4f }) Arch(new Vector3(TunX, 0, z), 0f, 0.3f);
            Arch(new Vector3(West, 0, TunZ), 90f);
            foreach (float x in new[] { TunX - Half, -32.9f }) Arch(new Vector3(x, 0, TunZ), 90f, 0.3f);
            foreach (int k in new[] { -1, 1 })
            {
                Deco("TunnelLine", new Vector3(TunX + k * 1.5f, 0.004f, k > 0 ? 0.15f : -3.6f), new Vector3(0.06f, 0.01f, k > 0 ? 11f : 4f), "LabGlow");
                Deco("TunnelLine", new Vector3(-33f, 0.004f, TunZ + k * 1.5f), new Vector3(7.8f, 0.01f, 0.06f), "LabGlow");
            }

            // What grows and lies there.
            var rng = new System.Random(5);
            var paints = new[] { "#FF7A6B", "#FFB23E", "#C86BFF", "#FF5FA8", "#6BE0C8", "#F4E36B" };
            System.Func<float, float, bool> wet = (x, z) => x > w + 0.6f && x < e - 0.7f && z > s + 0.6f && z < n - 0.6f && Mathf.Abs(x - TunX) > Half + 0.95f && (x > TunX || Mathf.Abs(z - TunZ) > Half + 0.95f);
            for (int i = 0, tries = 0; i < 64 && tries < 900; tries++)
            {
                float x = Mathf.Lerp(w, e, (float)rng.NextDouble()), z = Mathf.Lerp(s, n, (float)rng.NextDouble());
                if (!wet(x, z) || (new Vector2(x, z) - new Vector2(-19.9f, 3.1f)).sqrMagnitude < 4f || (new Vector2(x, z) - new Vector2(-22.6f, -3.6f)).sqrMagnitude < 1.7f) continue;
                string what = new[] { "CoralFan", "CoralTubes", "CoralBrain", "Kelp", "CoralFan", "Boulder" }[i % 6];
                Color c;
                ColorUtility.TryParseHtmlString(paints[rng.Next(paints.Length)], out c);
                var g = Prop(what, new Vector3(x, (x > TunX ? dune(x, z) : dune2(x, z)) - 0.04f, z), rng.Next(360), false, null, what.StartsWith("Coral") ? "Coral" : null, what.StartsWith("Coral") ? c : (Color?)null);
                g.transform.localScale = Vector3.one * (what == "Kelp" ? 0.9f + (float)rng.NextDouble() * 0.6f : what == "Boulder" ? 0.3f + (float)rng.NextDouble() * 0.4f : 0.75f + (float)rng.NextDouble() * 0.65f);
                i++;
            }
            Prop("SubWreck", new Vector3(-19.9f, 0.12f, 3.1f), 205f, false).transform.localScale = Vector3.one * 0.95f;
            Prop("Treasure", new Vector3(-22.6f, 0.2f, -3.6f), 60f, false).transform.localScale = Vector3.one * 0.6f;
            Prop("PirateAnchor", new Vector3(-34f, 0.3f, 4.3f), 40f, false).transform.localScale = Vector3.one * 0.55f;
            // Somebody took his diving a bit too seriously.
            Prop("Skeleton", new Vector3(-31.6f, 0.25f, -4.2f), 20f, false).transform.localScale = Vector3.one * 0.7f;
            foreach (var p in new[] { new Vector3(-20.4f, 3f, 0), new Vector3(TunX, 2.6f, -2.6f), new Vector3(TunX, 2.6f, 3f), new Vector3(-33f, 2.8f, TunZ) }) Lamp(p, new Color(0.4f, 0.8f, 1f), 8f, 1.1f);
        }

        // ---------------------------------------------------------------- the band

        void MusicRoom()
        {
            const float n = Z1 - 0.15f, s = SeaN + 0.15f, w = West + 0.15f, e = -X - 0.15f, edge = -29.6f;
            Box("MusicFloor", new Vector3(West, -0.2f, SeaN), new Vector3(-X, 0f, Z1), "Wood");
            // Wood half way up, dark red above it.
            System.Action<Vector3, Vector3, string> skin = (a, b, m) => NoNav(Box("MusicWall", a, b, m, false));
            foreach (var z in new[] { new Vector2(n - 0.08f, n), new Vector2(s, s + 0.08f) })
                foreach (var p in z.x > 12f ? new[] { new Vector2(w, e) } : new[] { new Vector2(w, TunX - 2.12f), new Vector2(TunX + 2.12f, e) })
                {
                    skin(new Vector3(p.x, 0, z.x), new Vector3(p.y, 1.5f, z.y), "PieceDark");
                    skin(new Vector3(p.x, 1.5f, z.x), new Vector3(p.y, WH, z.y), "RoyalRed");
                    skin(new Vector3(p.x, 1.46f, z.x > 12f ? z.x - 0.05f : z.x), new Vector3(p.y, 1.56f, z.x > 12f ? z.y : z.y + 0.05f), "OldGold");
                }
            foreach (var p in new[] { new Vector2(s, DoorB - 2.12f) })
            {
                skin(new Vector3(e - 0.08f, 0, p.x), new Vector3(e, 1.5f, p.y), "PieceDark");
                skin(new Vector3(e - 0.08f, 1.5f, p.x), new Vector3(e, WH, p.y), "RoyalRed");
            }
            // The stage, a curtain behind it, lamps over it.
            Box("Stage", new Vector3(w, 0, s), new Vector3(edge, StageTop, n), "Plank");
            Deco("StageEdge", new Vector3(edge + 0.01f, StageTop - 0.05f, (s + n) * 0.5f), new Vector3(0.03f, 0.1f, n - s), "OldGold");
            for (int i = 0; i < 9; i++) Make.Shape(PrimitiveType.Sphere, Geo, "FootLight", new Vector3(edge - 0.1f, StageTop + 0.02f, s + 0.7f + i * 1.05f), Vector3.one * 0.12f, "Light");
            for (int i = 0; i < 30; i++) Deco("Curtain", new Vector3(w + 0.16f + (i % 2) * 0.09f, StageTop + 2f, s + 0.2f + i * (n - s - 0.4f) / 29f), new Vector3(0.12f, 4.1f, 0.36f), i % 2 == 0 ? "RoyalRed" : "Red");
            var truss = Prop("LabTruss", new Vector3(-30.6f, WH - 0.05f, 11f), 90f, false);
            truss.transform.localScale = new Vector3(1.15f, 1f, 1f);
            foreach (float z in new[] { 7.4f, 9.2f, 12.8f, 14.6f }) Prop("StageLight", new Vector3(-30.6f, WH - 0.55f, z), z < 11f ? -70f : -110f, false);
            foreach (float z in new[] { 7.2f, 14.8f }) NoNav(Prop("SpeakerStack", new Vector3(-35.6f, StageTop, z), z < 11f ? 80f : 100f)).transform.localScale = Vector3.one * 0.9f;
            foreach (float z in new[] { 8.7f, 13.5f }) NoNav(Prop("Amp", new Vector3(-35.5f, StageTop, z), 90f));
            Deco("KitRug", Kit + new Vector3(-0.2f, 0.01f, 0), new Vector3(2.4f, 0.02f, 2.2f), "Trim");
            NoNav(Prop("DrumKit", Kit, 90f));
            Prop("GuitarStand", Axe, 90f, false);
            Prop("GuitarStand", Low, 90f, false);
            NoNav(Prop("Synth", SynthAt, 90f));
            Prop("MicStand", Mic, 90f, false);
            // Down here: a piano, sofas to listen from, an old drum on the wall side.
            Prop("Piano", new Vector3(-19.6f, 0, n - 0.5f), 180f);
            Sofa(new Vector3(-23.6f, 0, 9.2f), -90f, 3.2f);
            Sofa(new Vector3(-23.6f, 0, 12.9f), -90f, 3.2f);
            foreach (float z in new[] { 9.2f, 12.9f }) foreach (float k in new[] { -0.8f, 0.8f }) Seat(new Vector3(-23.6f, 0, z), -90f, k, new[] { Gesture.Sit, Gesture.Clap, Gesture.Cheer, Gesture.Sit });
            Pastimes.Add(new Pastime { Stand = Kit + new Vector3(-1.35f, 0, 0), Seat = Kit + new Vector3(-0.8f, 0.43f, 0), Face = Kit, Does = new[] { Gesture.Drum } });
            Spot(Mic + new Vector3(-0.5f, 0, 0), Mic + Vector3.right * 4f, Gesture.Dance, Gesture.Laugh, Gesture.ChestBeat);
            Spot(new Vector3(-27.6f, 0, 10f), Mic, Gesture.Dance, Gesture.Clap, Gesture.Cheer);
            Spot(new Vector3(-27.2f, 0, 12.4f), Mic, Gesture.Dance, Gesture.Clap, Gesture.Cheer);
            Prop("Fern", new Vector3(-16.9f, 0, 7f), 0f, false);
            for (int i = 0; i < 3; i++) NoNav(Prop("LabLamp", new Vector3(-26f + i * 3.6f, WH, 11f), 90f, false));
            Lamp(new Vector3(-32.6f, 3.6f, 11f), new Color(1f, 0.72f, 0.45f), 9f, 1.3f);
            Lamp(new Vector3(-22f, 3.6f, 11f), new Color(1f, 0.85f, 0.65f), 12f, 1f);
        }

        /// <summary>The ring of a hoop is something the ball can hit. The net isn't.</summary>
        void RimRing(Vector3 at)
        {
            const float size = 1.35f;
            var ring = new GameObject("Rim");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = at;
            for (int i = 0; i < 14; i++)
            {
                var part = new GameObject("RimPart");
                part.transform.SetParent(ring.transform, false);
                part.transform.localRotation = Quaternion.Euler(0, i * 360f / 14f, 0);
                part.transform.localPosition = part.transform.localRotation * Vector3.forward * 0.225f * size;
                part.AddComponent<BoxCollider>().size = new Vector3(0.14f, 0.035f, 0.035f);
            }
            NoNav(ring);
        }

        // ---------------------------------------------------------------- what you've done

        /// <summary>Where the cups stand: one for everything the game counts.</summary>
        public static readonly List<Pose> Cups = new List<Pose>();

        void TrophyRoom()
        {
            const float s = -6.4f, n = 6.8f, w = FarW, h = 4.6f;
            Box("TrophyFloor", new Vector3(w, -0.2f, s), new Vector3(West, 0f, n), "PieceDark");
            for (float x = w + 0.8f; x < West - 0.2f; x += 1.6f) for (float z = s + 0.7f; z < n; z += 1.6f)
                if ((Mathf.RoundToInt((x - w) / 1.6f) + Mathf.RoundToInt((z - s) / 1.6f)) % 2 == 0) Deco("Tile", new Vector3(x, 0.004f, z), new Vector3(1.58f, 0.008f, 1.58f), "Limestone");
            WallX("TrophyS", s, w, West, h, "RoyalRed");
            WallX("TrophyN", n, w, West, h, "RoyalRed");
            WallZ("TrophyW", w, s, n, h, "RoyalRed");
            NoNav(Box("TrophyRoof", new Vector3(w - 0.3f, h, s - 0.3f), new Vector3(West - 0.3f, h + 0.3f, n + 0.3f), "Ceiling"));
            foreach (float z in new[] { s + 0.17f, n - 0.17f })
            {
                Deco("Wains", new Vector3((w + West) * 0.5f, 0.5f, z), new Vector3(West - w - 0.3f, 1f, 0.05f), "PieceDark");
                Deco("Rail", new Vector3((w + West) * 0.5f, 1.02f, z), new Vector3(West - w - 0.3f, 0.07f, 0.09f), "OldGold");
                Deco("Rail", new Vector3((w + West) * 0.5f, 3.9f, z), new Vector3(West - w - 0.3f, 0.09f, 0.09f), "OldGold");
            }
            Deco("Wains", new Vector3(w + 0.17f, 0.5f, TunZ), new Vector3(0.05f, 1f, n - s - 0.3f), "PieceDark");
            Deco("Rail", new Vector3(w + 0.17f, 1.02f, TunZ), new Vector3(0.09f, 0.07f, n - s - 0.3f), "OldGold");
            Cups.Clear();
            for (int i = 0; i < 10; i++)
            {
                bool north = i >= 5;
                var at = new Vector3(-39.4f - i % 5 * 2.1f, 0, north ? n - 0.75f : s + 0.75f);
                NoNav(Prop("Plinth", at, north ? 180f : 0f)).transform.localScale = new Vector3(0.95f, 0.7f, 0.95f);
                Cups.Add(new Pose(at + Vector3.up * 0.7f, Quaternion.Euler(0, north ? 180f : 0f, 0)));
            }
            // At the end: you, in gold. On both sides what the caves gave back.
            Box("StatueBase", new Vector3(w + 0.5f, 0, TunZ - 1f), new Vector3(w + 2.3f, 0.4f, TunZ + 1f), "PieceDark");
            Deco("StatueRim", new Vector3(w + 1.4f, 0.41f, TunZ), new Vector3(1.86f, 0.05f, 2.06f), "OldGold");
            Barrier(new Vector3(w + 0.9f, 0.4f, TunZ - 0.45f), new Vector3(w + 1.8f, 2.4f, TunZ + 0.45f)); // (the statue: Hub/Trophies.cs)
            foreach (int k in new[] { -1, 1 })
            {
                float z = TunZ + k * 3.4f;
                NoNav(Prop("TrophyCase", new Vector3(w + 0.45f, 0, z), 90f)).transform.localScale = new Vector3(1f, 0.85f, 1f);
                var what = k < 0 ? new[] { "Geode", "Football", "Kabuto", "MaskSkull", "LegionHelmet", "HatCrown" } : new[] { "MaskTiki", "FieldHelmet", "Banana", "MaskHockey", "HatViking", "GoggleBeanie" };
                for (int i = 0; i < 6; i++)
                {
                    float y = new[] { 0.47f, 0.9f, 1.32f }[i / 2] + (what[i].StartsWith("Mask") ? 0.16f : 0.05f);
                    Prop(what[i], new Vector3(w + 0.45f, y, z + (i % 2 == 0 ? -0.58f : 0.58f)), 90f, false).transform.localScale = Vector3.one * (what[i] == "Geode" ? 0.28f : what[i] == "Football" ? 0.8f : 1f);
                }
            }
            foreach (float z in new[] { -4f, 4.4f }) for (int i = 0; i < 2; i++) NoNav(Prop("LabLamp", new Vector3(-41.5f - i * 4.4f, h, z), 0f, false));
            // The lab in the lab stands in the middle (Hub/Trophies.cs).
            Box("TinyTable", TinyLab + new Vector3(-1.05f, -0.1f, -0.62f), TinyLab + new Vector3(1.05f, 0f, 0.62f), "PieceDark", false);
            Box("TinyFoot", new Vector3(TinyLab.x - 0.75f, 0, TinyLab.z - 0.35f), new Vector3(TinyLab.x + 0.75f, TinyLab.y - 0.1f, TinyLab.z + 0.35f), "HullDark", false);
            Lamp(new Vector3(-43.5f, 3.4f, TunZ), new Color(1f, 0.9f, 0.7f), 13f, 1.4f);
            Lamp(new Vector3(-48f, 2.6f, TunZ), new Color(1f, 0.75f, 0.35f), 6f, 1f);
            Spot(new Vector3(-43.5f, 0, TunZ - 1.3f), TinyLab, Gesture.Nose, Gesture.Laugh, Gesture.Reach);
            Spot(new Vector3(-46.6f, 0, TunZ), new Vector3(w, 0, TunZ), Gesture.Clap, Gesture.Cheer, Gesture.ChestBeat);
        }
    }
}
