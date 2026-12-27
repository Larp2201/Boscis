using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The Grand Theatre: rows of red seats going up, a jury at their desk, and a stage with a gold arch round it.
    /// The talent show happens here (Modes/TalentMode.cs). The stage is at the north end (+Z).
    /// </summary>
    public class TheatreMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public const float High = 1f, Lip = 2.4f, Arch = 4.6f, Podium = 0.55f, JuryZ = -3.05f, Row0 = -6f, Row = 1.25f, Up = 0.34f;
        /// <summary>Where you do your thing, and the magician's table with the hat next to it.</summary>
        public static readonly Vector3 Mark = V(0, High, 5.9f), Table = V(0.44f, High, 5.44f);
        public const float TableSize = 0.55f;
        /// <summary>The opening of the hat.</summary>
        public static readonly Vector3 Hat = Table + V(0, 1.03f * TableSize, 0);
        public static readonly Vector3[] Jury = { V(-1.62f, Podium, JuryZ - 0.1f), V(0, Podium, JuryZ), V(1.62f, Podium, JuryZ - 0.1f) };
        /// <summary>The next ones wait here, in the front row.</summary>
        public static readonly Vector3[] Waiting = { V(-1.6f, 0, -4.7f), V(1.6f, 0, -4.7f), V(-2.9f, 0, -4.7f), V(2.9f, 0, -4.7f), V(-4.2f, 0, -4.7f), V(4.2f, 0, -4.7f), V(-5.5f, 0, -4.7f), V(5.5f, 0, -4.7f) };
        /// <summary>Who sits in the seats.</summary>
        public readonly List<Pose> Crowd = new List<Pose>();

        protected override void BuildGeometry()
        {
            Id = "theatre";
            Sky = new Color(0.03f, 0.012f, 0.014f); Horizon = Sky; Below = Sky;
            Ambient = new Color(0.62f, 0.50f, 0.47f); SunIntensity = 0f; Indoors = true;
            const float W = 8f, S = -16f, N = 12.6f, H = 10.6f; const int Rows = 6;
            Box("Floor", V(-W, -0.3f, S), V(W, 0, N), "RedCarpet");
            Box("Ceiling", V(-W, H, S), V(W, H + 0.3f, N), "Limestone");
            WallX("Wall", S, -W, W, H, "Oxblood"); WallX("Wall", N, -W, W, H, "Soot"); WallZ("Wall", -W, S, N, H, "Oxblood"); WallZ("Wall", W, S, N, H, "Oxblood");
            // The stage, a bit of it in front of the arch, and steps up on both sides
            Box("Stage", V(-W, 0, Lip), V(W, High, N), "Deck"); Box("StageLip", V(-W, 0, Lip - 0.06f), V(W, High - 0.03f, Lip), "DarkWood", false, false); Box("StageTrim", V(-W, High - 0.09f, Lip - 0.1f), V(W, High - 0.01f, Lip - 0.05f), "Gold", false, false);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 6; i++) Box("Step", V(e * 6.9f - 0.85f, 0, Lip - 2.1f + i * 0.35f), V(e * 6.9f + 0.85f, High / 6f * (i + 1) - 0.005f, Lip), "DarkWood");
            NoNav(Prop("StageArch", V(0, High, Arch), 180f));
            Box("ArchWall", V(-W, High, Arch - 0.1f), V(-6.95f, H, Arch + 0.1f), "Oxblood", false); Box("ArchWall", V(6.95f, High, Arch - 0.1f), V(W, H, Arch + 0.1f), "Oxblood", false); Box("ArchWall", V(-7f, High + 6.9f, Arch - 0.05f), V(7f, H, Arch + 0.05f), "Oxblood", false);
            Prop("Valance", V(0, High + 6.8f, Arch + 0.45f), 180f, false); Prop("DrapeSide", V(-6f, High, Arch + 0.75f), 180f, false); Prop("DrapeOther", V(6f, High, Arch + 0.75f), 180f, false);
            NoNav(Prop("DrapeBack", V(0, High, 10.2f), 180f)); foreach (int e in new[] { -1, 1 }) { NoNav(Prop("DrapeSide", V(e * 6.2f, High, 7.4f), 180f + e * 62f, false)); Box("Wing", V(e * 7f - 1f, High, 10.1f), V(e * 7f + 1f, H, 10.3f), "Soot", false); }
            // The microphone, and the magician's table
            Prop("MicStand", Mark + V(0, 0, -0.55f), 180f, false).transform.localScale = V(0.66f, 0.6f, 0.66f);
            NoNav(Prop("KitChandelier", V(0, H, -7f), 20f, false)).transform.localScale = Vector3.one * 3.4f; Lamp(V(0, H - 3f, -7f), new Color(1f, 0.82f, 0.55f), 12f, 1.1f);
            NoNav(Prop("MagicTable", Table, 160f, false)).transform.localScale = Vector3.one * TableSize;
            Prop("Piano", V(-4.3f, High, 7.9f), 150f); Prop("SpeakerStack", V(-7.35f, High, 3.5f), 170f); Prop("SpeakerStack", V(7.35f, High, 3.5f), 190f); Prop("DrumKit", V(4.2f, High, 8.2f), 200f, false); Prop("Crate", V(7.2f, High, 11.6f), 12f); Prop("Barrel", V(-7.2f, High, 11.7f), 0f);
            var m = new Mason(Geo, "Trim", Vector3.zero, 0f) { Grime = 0.15f };
            // Lights on a pipe over the front of the stage, and one over the seats
            m.Beam("Iron", V(-7f, 8.1f, 6.4f), V(7f, 8.1f, 6.4f), 0.09f); m.Beam("Iron", V(-W, 8.6f, -1.4f), V(W, 8.6f, -1.4f), 0.09f);
            for (int i = 0; i < 7; i++) { Prop("StageLight", V(-5.4f + i * 1.8f, 8.08f, 6.4f), 0f, false); Prop("StageLight", V(-6f + i * 2f, 8.58f, -1.4f), 0f, false); }
            // Pillars with gold on them, and panels in between
            foreach (int e in new[] { -1, 1 })
                for (int i = 0; i < 5; i++)
                {
                    float x = e * (W - 0.12f), z = S + 0.6f + i * 4.1f;
                    m.Round("Limestone", V(x, 0, z), 0.34f, 0.30f, 8.9f, 16); m.Round("Gold", V(x, 0, z), 0.42f, 0.38f, 0.35f, 16, false); m.Round("Gold", V(x, 8.9f, z), 0.34f, 0.5f, 0.4f, 16, false);
                    if (i == 4) continue;
                    float a = z + 0.75f, b = z + 3.35f, p = e * (W - 0.03f), q = e * (W - 0.1f);
                    foreach (float y in new[] { 3.2f, 6.9f }) m.Beam("Gold", V(q, y, a), V(q, y, b), 0.06f); foreach (float c in new[] { a, b }) m.Beam("Gold", V(q, 3.2f, c), V(q, 6.9f, c), 0.06f);
                    Prop("WallLamp", V(p, 5f, (a + b) * 0.5f), e * -90f, false); if (i % 2 == 0) Lamp(V(e * 7.2f, 5.2f, (a + b) * 0.5f), new Color(1f, 0.72f, 0.42f), 7f, 1.2f);
                }
            foreach (int e in new[] { -1, 1 }) { m.Box("Gold", e * (W - 0.18f) - 0.18f, 9.3f, S, e * (W - 0.18f) + 0.18f, 9.55f, Arch, false, Mason.Side.None); m.Box("Limestone", e * (W - 0.3f) - 0.3f, 9.55f, S, e * (W - 0.3f) + 0.3f, H, Arch, false, Mason.Side.None); }
            // A round thing in the ceiling with light in it
            m.Round("Gold", V(0, H - 0.22f, -6.5f), 3.1f, 3.3f, 0.2f, 40, false); m.Round("LampLight", V(0, H - 0.26f, -6.5f), 2.2f, 2.2f, 0.06f, 40, false); m.Round("Gold", V(0, H - 0.4f, -6.5f), 0.3f, 0.7f, 0.2f, 24, false);
            // The seats go up; the aisle in the middle has steps half as high
            for (int r = 1; r < Rows; r++)
            {
                float z = Row0 - r * Row, top = r * Up;
                Box("Rise", V(-W, 0, r == Rows - 1 ? S : z - Row * 0.5f), V(W, top, z + Row * 0.5f), "RedCarpet");
                Box("AisleStep", V(-0.8f, 0, z + Row * 0.5f), V(0.8f, top - Up * 0.5f, z + Row * 0.5f + 0.4f), "RedCarpet");
                m.Box("Gold", -W, top - 0.05f, z + Row * 0.5f, W, top - 0.01f, z + Row * 0.5f + 0.012f, false, Mason.Side.None);
            }
            m.Done();
            for (int r = 0; r < Rows; r++)
                for (int i = 0; i < 12; i++)
                {
                    float x = (i < 6 ? -6.75f : 1.3f) + i % 6 * 1.09f, z = Row0 - r * Row, y = r * Up;
                    NoNav(Prop("CinemaSeat", V(x, y, z - 0.12f), 0f));
                    if ((i * 7 + r * 5) % 9 < 5) Crowd.Add(new Pose(V(x, y + 0.42f, z), Quaternion.Euler(0, -x * 1.6f, 0)));
                }
            // The jury
            Box("Podium", V(-3f, 0, JuryZ - 0.75f), V(3f, Podium, JuryZ + 0.6f), "DarkWood", false); Box("PodiumTrim", V(-3.02f, Podium - 0.06f, JuryZ - 0.77f), V(3.02f, Podium - 0.02f, JuryZ + 0.62f), "Gold", false, false);
            NoNav(Prop("JuryDesk", V(0, 0, JuryZ + 1.35f), 0f));
            // The doors you came in by
            foreach (int e in new[] { -1, 1 }) Prop("RoomDoor", V(e * 0.5f, (Rows - 1) * Up, S + 0.1f), 0f, false);
            Lamp(V(0, 5.6f, 4.9f), new Color(1f, 0.93f, 0.8f), 11f, 4.4f); Lamp(V(-4.6f, 5f, 6.5f), new Color(1f, 0.62f, 0.6f), 11f, 3f); Lamp(V(4.6f, 5f, 6.5f), new Color(0.7f, 0.7f, 1f), 11f, 3f);
            Lamp(V(0, 3.6f, -1.6f), new Color(1f, 0.86f, 0.66f), 9f, 2.4f); Lamp(V(0, 8.6f, -6.5f), new Color(1f, 0.86f, 0.68f), 16f, 3.4f); Lamp(V(0, 6f, -12.5f), new Color(1f, 0.84f, 0.66f), 11f, 2.4f);
            Spawn = new Pose(V(0, 0.1f, -4.7f), Quaternion.identity);
            foreach (var w in Waiting) RunnerSpawns.Add(w + V(0, 0.1f, 0)); RunnerSpawns.Add(Mark + V(0, 0.1f, 0));
            MonsterSpawns.Add(V(0, High + 0.1f, 9f)); HillSpots.Add(Mark + V(0, 0.1f, 1.4f)); ItemSpots.Add(V(-5f, 0.1f, 0.4f)); ItemSpots.Add(V(5f, 0.1f, 0.4f)); ItemSpots.Add(V(0, High + 0.1f, 9f)); ItemSpots.Add(V(0, (Rows - 1) * Up + 0.1f, -14.6f));
        }
    }
}
