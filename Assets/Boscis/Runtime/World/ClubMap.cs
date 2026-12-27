using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The Basement Club: a low brick cellar with a stage, a red curtain with a gap in it, little tables with candles, a bar, and no way out.
    /// The band mode plays here (Modes/BandMode.cs). The stage is at the north end (+Z), the people sit south of it.
    /// </summary>
    public class ClubMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public const float High = 0.7f, StageZ = 3f, Curtain = 9.2f;
        /// <summary>Where the band stands, and the gap in the curtain.</summary>
        public static readonly Vector3[] Seats = { V(0, High, 5.2f), V(-2.5f, High, 5.4f), V(2.5f, High, 5.4f), V(-4.9f, High, 6f), V(4.9f, High, 6f), V(0, High, 7.4f) };
        public static readonly Vector3 Gap = V(3.4f, High, Curtain);
        /// <summary>Who sits in the audience, and who works at the bar.</summary>
        public readonly List<Pose> Crowd = new List<Pose>();

        protected override void BuildGeometry()
        {
            Id = "club";
            Sky = new Color(0.02f, 0.012f, 0.016f); Horizon = Sky; Below = Sky;
            Ambient = new Color(0.50f, 0.38f, 0.36f); SunIntensity = 0f; Indoors = true;
            Fog = true; FogColor = new Color(0.05f, 0.025f, 0.03f); FogStart = 8f; FogEnd = 40f;
            const float W = 8f, S = -12f, N = 12.5f, H = 4.3f;
            Box("Floor", V(-W, -0.3f, S), V(W, 0, N), "Deck");
            Box("Ceiling", V(-W, H, S), V(W, H + 0.3f, N), "Soot");
            WallX("Wall", S, -W, W, H, "Brick"); WallX("Wall", N, -W, W, H, "Brick");
            WallZ("Wall", -W, S, N, H, "Brick"); WallZ("Wall", W, S, N, H, "Brick");
            Box("Stage", V(-W, 0, StageZ), V(W, High, N), "Deck"); Box("StageLip", V(-W, 0, StageZ - 0.06f), V(W, High - 0.02f, StageZ), "Black", true, false); // (only to look at: it would cut the stage off from the stairs)
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Box("Step", V(e * 6.5f - 0.9f, 0, StageZ - 1.6f + i * 0.4f), V(e * 6.5f + 0.9f, 0.15f * (i + 1), StageZ), "Wood");
            // The curtain, in folds, with a gap you'd rather not look at
            var m = new Mason(Geo, "Curtain", Vector3.zero, 0f) { Grime = 0.4f };
            for (float x = -W; x < W - 0.05f; x += 0.1f)
            {
                if (Mathf.Abs(x + 0.05f - Gap.x) < 0.42f) continue;
                float a = Curtain + Mathf.Sin(x * 11f) * 0.1f, b = Curtain + Mathf.Sin((x + 0.1f) * 11f) * 0.1f;
                m.Quad("StageCurtain", V(x, High, a), V(x, H, a), V(x + 0.1f, H, b), V(x + 0.1f, High, b)); m.Quad("StageCurtain", V(x + 0.1f, High, b + 0.02f), V(x + 0.1f, H, b + 0.02f), V(x, H, a + 0.02f), V(x, High, a + 0.02f), false);
            }
            for (int i = 0; i < 20; i++) { float x = -W + 0.4f + i * 0.8f; m.Tri("StageCurtain", V(x - 0.4f, H, Curtain - 0.2f), V(x + 0.4f, H, Curtain - 0.2f), V(x, H - 0.75f, Curtain - 0.22f), false); }
            m.Box("Gold", -W, H - 0.14f, Curtain - 0.26f, W, H - 0.06f, Curtain - 0.18f, false, Mason.Side.None);
            // Lights over the stage, on a pipe
            m.Beam("Iron", V(-W, H - 0.35f, 4f), V(W, H - 0.35f, 4f), 0.08f);
            string[] glow = { "NeonRed", "NeonPink", "Light", "NeonPurple", "NeonOrange" };
            for (int i = 0; i < 5; i++) { float x = -5.6f + i * 2.8f; m.Round("Black", V(x, H - 0.85f, 4.05f), 0.15f, 0.2f, 0.36f, 10); m.Round(glow[i], V(x, H - 0.87f, 4.05f), 0.13f, 0.13f, 0.03f, 10, false); }
            // Speakers, and the exit sign over a door that's been bricked up
            foreach (int e in new[] { -1, 1 }) { m.Box("Black", e * 7.2f - 0.55f, High, 3.4f, e * 7.2f + 0.55f, High + 2f, 4.3f); foreach (float y in new[] { 0.5f, 1.35f }) { m.Round("Rubber", V(e * 7.2f, High + y, 3.38f), 0.02f, 0.02f, 0.01f, 6, false); m.Flat("Iron", e * 7.2f - 0.4f, High + y - 0.32f, e * 7.2f + 0.4f, High + y + 0.32f, 3.385f); } }
            m.Box("Plank", -6.9f, 0, S + 0.02f, -5.5f, 2.2f, S + 0.12f); for (int i = 0; i < 4; i++) m.Beam("Wood", V(-7.2f, 0.4f + i * 0.5f, S + 0.18f), V(-5.2f, 0.65f + i * 0.5f - i % 2 * 0.4f, S + 0.18f), 0.14f);
            // The bar along the west wall
            m.Box("Wood", -7.9f, 0, -9.5f, -6.9f, 0.05f, -2.5f); m.Box("Leather", -6.3f, 0, -9f, -5.8f, 1f, -3f); m.Box("Wood", -6.4f, 1f, -9.1f, -5.7f, 1.08f, -2.9f, true, Mason.Side.None);
            for (int r = 0; r < 3; r++) { m.Box("Wood", -7.95f, 1.1f + r * 0.5f, -9f, -7.65f, 1.15f + r * 0.5f, -3f, true, Mason.Side.None); for (int i = 0; i < 18; i++) m.Round(new[] { "Amber", "Green", "Leather", "White", "Red" }[(i * 3 + r) % 5], V(-7.8f, 1.15f + r * 0.5f, -8.8f + i * 0.33f), 0.045f, 0.02f, 0.3f, 6); }
            m.Done();
            foreach (float x in new[] { -2f, 3f }) NoNav(Prop("KitFan", V(x, H, -3.4f), x * 9f, false)); Prop("KitBench", V(6.9f, 0, -8f), 270f);
            Sign("THE BASEMENT", V(0, 3.35f, S + 0.16f), 0f, 0.6f, new Color(1f, 0.25f, 0.2f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 t = V(-3.2f + i % 3 * 3.7f, 0, -1.2f - i / 3 * 4.3f);
                Prop("Table", t, i * 25f); foreach (int e in new[] { -1, 1 }) Prop("Stool", t + V(e * 1f, 0, -0.35f), 0f);
                Round("Candle", t + V(0, 0.75f, 0), 0.035f, 0.14f, "White", false); Make.Shape(PrimitiveType.Sphere, Geo, "Flame", t + V(0, 0.93f, 0), V(0.035f, 0.07f, 0.035f), "Flame");
                Lamp(t + V(0, 1.05f, 0), new Color(1f, 0.62f, 0.3f), 3.6f, 0.9f);
                if (i != 4) Crowd.Add(new Pose(t + V(i % 2 == 0 ? 1.9f : -1.9f, 0, -0.9f), Quaternion.identity));
            }
            Crowd.Add(new Pose(V(-7.1f, 0.05f, -5f), Quaternion.Euler(0, 90f, 0)));
            Lamp(V(-3f, 3.2f, 5f), new Color(1f, 0.36f, 0.42f), 9f, 2.3f); Lamp(V(3f, 3.2f, 5f), new Color(0.72f, 0.42f, 1f), 9f, 2.3f); Lamp(V(0, 3.2f, 7f), new Color(1f, 0.85f, 0.65f), 9f, 2.2f);
            Lamp(V(-6.8f, 2.8f, -6f), new Color(1f, 0.7f, 0.4f), 6f, 1.2f); Lamp(V(3.4f, 2.7f, 11f), new Color(0.5f, 0.55f, 0.8f), 3.5f, 0.5f);
            Prop("DrumKit", V(0, High, 8.3f), 180f, false); Prop("Crate", V(6.6f, High, 11.3f), 20f); Prop("Barrel", V(-6.8f, High, 11.4f), 0f);
            Spawn = new Pose(V(0, High + 0.1f, 5.2f), Quaternion.Euler(0, 180f, 0));
            foreach (var s in Seats) RunnerSpawns.Add(s + V(0, 0.1f, 0));
            MonsterSpawns.Add(V(0, 0.1f, -9.5f)); HillSpots.Add(V(0.2f, 0.1f, 1.2f)); ItemSpots.Add(V(5f, 0.1f, -9f)); ItemSpots.Add(V(-3f, 0.1f, 1.4f)); ItemSpots.Add(V(6.2f, 0.1f, -4f)); ItemSpots.Add(V(-4.4f, High + 0.1f, 11f));
        }
    }
}
