using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>What the arenas share: everybody starts round the outside, two of them right opposite each other.</summary>
    public abstract class ArenaMap : GameMap
    {
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <summary>The first two are for a duel.</summary>
        protected void Starts(Vector3 a, Vector3 b, float rx, float rz, int more = 8)
        {
            RunnerSpawns.Add(a); RunnerSpawns.Add(b);
            for (int i = 0; i < more; i++) { float t = (i + 0.5f) * Mathf.PI * 2f / more; RunnerSpawns.Add(V(Mathf.Cos(t) * rx, 0.1f, Mathf.Sin(t) * rz)); }
            HillSpots.Add(V(0, 0.1f, 0));
        }
        /// <summary>A tree full of blossom.</summary>
        protected void Blossom(Vector3 at, float yaw, float size, bool solid = true) => Prop("Tree", at, yaw, solid, null, "Leaf", new Color(0.98f, 0.66f, 0.78f)).transform.localScale = Vector3.one * size;
    }

    /// <summary>A dojo at night: a wooden floor, screens you can shoot round, lanterns and a garden behind it.</summary>
    public class DojoMap : ArenaMap
    {
        protected override void BuildGeometry()
        {
            Id = "arena_dojo";
            Sky = new Color(0.05f, 0.06f, 0.16f); Horizon = new Color(0.4f, 0.22f, 0.34f);
            Ambient = new Color(0.52f, 0.46f, 0.5f); SunColor = new Color(0.6f, 0.65f, 1f); SunIntensity = 0.5f; SunAngles = new Vector3(40f, 30f, 0f);
            Stars = 0.8f; Clouds = 0.15f; Fog = true; FogColor = new Color(0.2f, 0.13f, 0.22f); FogStart = 24f; FogEnd = 85f;
            const float X = 12f, Z = 8.5f, H = 5f;
            Land((x, z) => { float far = Mathf.Max(0f, Mathf.Max(Mathf.Abs(x) - 24f, Mathf.Abs(z) - 20f)); return -0.75f + far * far * 0.02f + Mathf.PerlinNoise(x * 0.2f + 3f, z * 0.2f) * 0.15f; }, -48, 48, -44, 44, 3f, "Grass");
            Fence(-30, 30, -26, 26, -2, 40);
            var m = new Mason(Geo, "Dojo", Vector3.zero, 0f);
            m.Box("Wood", -X - 2f, -0.75f, -Z - 2f, X + 2f, -0.12f, Z + 2f);
            m.Box("Plank", -X, -0.13f, -Z, X, 0f, Z);
            // Mats in the middle, with a red edge
            m.Box("Red", -5.2f, 0, -4.2f, 5.2f, 0.03f, 4.2f);
            for (int i = 0; i < 5; i++) for (int k = 0; k < 4; k++) m.Box((i + k) % 2 == 0 ? "Straw" : "Moss", -5f + i * 2f, 0, -4f + k * 2f, -3.03f + i * 2f, 0.05f, -2.03f + k * 2f);
            // Posts, beams and a roof with a hole in the middle for the moon
            foreach (float x in new[] { -X, -4f, 4f, X }) foreach (float z in new[] { -Z, Z }) m.Box("Red", x - 0.18f, 0, z - 0.18f, x + 0.18f, H, z + 0.18f);
            foreach (float z in new[] { -Z, Z }) m.Box("Wood", -X - 0.6f, H, z - 0.2f, X + 0.6f, H + 0.35f, z + 0.2f);
            foreach (float x in new[] { -X, -4f, 4f, X }) m.Box("Wood", x - 0.15f, H + 0.3f, -Z - 0.6f, x + 0.15f, H + 0.6f, Z + 0.6f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Hexa("Slate", V(-X - 2.6f, H + 0.2f, s * (Z + 2.6f)), V(X + 2.6f, H + 0.2f, s * (Z + 2.6f)), V(X + 2.6f, H + 0.4f, s * (Z + 2.6f)), V(-X - 2.6f, H + 0.4f, s * (Z + 2.6f)), V(-X + 1f, H + 2.2f, s * 3.5f), V(X - 1f, H + 2.2f, s * 3.5f), V(X - 1f, H + 2.4f, s * 3.5f), V(-X + 1f, H + 2.4f, s * 3.5f));
                // Paper screens along the two short sides
                for (int i = 0; i < 5; i++)
                {
                    float z = -Z + 0.4f + i * 3.3f;
                    m.Box("White", s * X - 0.03f, 0.1f, z, s * X + 0.03f, 3.2f, z + 2.9f);
                    for (int k = 0; k <= 3; k++) m.Box("Wood", s * X - 0.06f, 0, z + k * 0.95f - 0.03f, s * X + 0.06f, 3.25f, z + k * 0.95f + 0.03f);
                    foreach (float y in new[] { 0.05f, 1.1f, 2.15f, 3.2f }) m.Box("Wood", s * X - 0.06f, y - 0.03f, z, s * X + 0.06f, y + 0.03f, z + 2.9f, false);
                }
                // Folding screens on the floor: something to hide behind
                foreach (float x in new[] { -6.6f, 6.6f }) for (int k = 0; k < 3; k++)
                    m.Hexa(k == 1 ? "Gold" : "White", V(x + (k % 2) * 0.35f, 0, s * 4f + k * 0.8f - 1.2f), V(x + ((k + 1) % 2) * 0.35f, 0, s * 4f + k * 0.8f - 0.4f), V(x + ((k + 1) % 2) * 0.35f + 0.06f, 0, s * 4f + k * 0.8f - 0.4f), V(x + (k % 2) * 0.35f + 0.06f, 0, s * 4f + k * 0.8f - 1.2f),
                        V(x + (k % 2) * 0.35f, 1.7f, s * 4f + k * 0.8f - 1.2f), V(x + ((k + 1) % 2) * 0.35f, 1.7f, s * 4f + k * 0.8f - 0.4f), V(x + ((k + 1) % 2) * 0.35f + 0.06f, 1.7f, s * 4f + k * 0.8f - 0.4f), V(x + (k % 2) * 0.35f + 0.06f, 1.7f, s * 4f + k * 0.8f - 1.2f));
                m.Box("Wood", -1.1f, 0, s * 6.4f - 0.35f, 1.1f, 0.9f, s * 6.4f + 0.35f);
                m.Stairs("Wood", -2f, 2f, V(0, -0.75f, s * (Z + 3.4f)), 1.4f, 0.63f, 3);
            }
            m.Done();
            foreach (int s in new[] { -1, 1 }) foreach (float x in new[] { -4f, 4f, 0f })
            {
                Vector3 p = V(x * 2f, 3.6f, s * (Z - 0.1f));
                Make.Shape(PrimitiveType.Sphere, Geo, "Lantern", p, V(0.55f, 0.7f, 0.55f), "NeonOrange");
                Lamp(p + Vector3.down * 0.4f, new Color(1f, 0.62f, 0.32f), 10f, 1.5f);
            }
            foreach (int s in new[] { -1, 1 }) { Prop("StoneLantern", V(s * 4.5f, -0.7f, 13f), 0f); Prop("StoneLantern", V(s * 4.5f, -0.7f, -13f), 0f); Prop("Torii", V(0, -0.7f, s * 19f), s > 0 ? 180f : 0f); }
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 17f + i * 0.7f;
                Vector3 p = V(Mathf.Cos(a) * r * 1.1f, -0.8f, Mathf.Sin(a) * r * 0.85f);
                if (Mathf.Abs(p.x) < 5f || Mathf.Abs(p.x) < 16f && Mathf.Abs(p.z) < 12.5f) continue;
                if (i % 3 == 2) Prop("Bush", p, i * 77f); else Blossom(p, i * 77f, 1f);
            }
            Spawn = new Pose(V(0, 0.1f, 0), Quaternion.identity);
            Starts(V(-9.5f, 0.1f, 0), V(9.5f, 0.1f, 0), 9f, 6.4f);
            MonsterSpawns.Add(V(0, 0.1f, 0));
        }
    }

    /// <summary>The pit: sand, broken pillars, and a crowd that wants to see something.</summary>
    public class PitMap : ArenaMap
    {
        protected override void BuildGeometry()
        {
            Id = "arena_pit";
            Sky = new Color(0.45f, 0.62f, 0.86f); Horizon = new Color(1f, 0.82f, 0.56f);
            SunAngles = new Vector3(42f, 40f, 0f); SunColor = new Color(1f, 0.86f, 0.62f);
            const float R = 14f;
            var m = new Mason(Geo, "Pit", Vector3.zero, 0f);
            m.Round("Sand", V(0, -0.4f, 0), R + 0.6f, R + 0.6f, 0.4f, 40);
            const int N = 28;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N;
                Vector3 p = V(Mathf.Cos(a), 0, Mathf.Sin(a)), q = V(Mathf.Cos(b), 0, Mathf.Sin(b));
                System.Action<string, float, float, float, float> wall = (mat, r0, r1, y0, y1) => m.Hexa(mat, q * r0 + Vector3.up * y0, p * r0 + Vector3.up * y0, p * r1 + Vector3.up * y0, q * r1 + Vector3.up * y0, q * r0 + Vector3.up * y1, p * r0 + Vector3.up * y1, p * r1 + Vector3.up * y1, q * r1 + Vector3.up * y1);
                wall(i % 7 == 3 ? "Gunmetal" : "Limestone", R, R + 1f, 0f, 3.2f);
                wall("Red", R - 0.1f, R + 1.1f, 3.2f, 3.42f);
                for (int k = 0; k < 6; k++) wall(k % 2 == 0 ? "Limestone" : "PyramidStone", R + 1f + k * 1.1f, R + 2.1f + k * 1.1f, 2f, 3f + k * 0.75f);
                wall("Limestone", R + 7.6f, R + 8.4f, 2f, 12f);
                if (i % 2 == 0) m.Beam("Red", p * (R + 7.5f) + Vector3.up * 11.6f, p * (R + 7.5f) + Vector3.up * 8.6f, 0.08f, false, 1.1f);
            }
            // Broken pillars and blocks
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.5f, h = new[] { 3.6f, 1.6f, 2.6f, 4f, 1.4f, 3f }[i];
                Vector3 p = V(Mathf.Cos(a) * 6.8f, 0, Mathf.Sin(a) * 6.8f);
                m.Round("Limestone", p, 0.95f, 0.95f, 0.3f, 12); m.Round("Limestone", p + Vector3.up * 0.3f, 0.68f, 0.6f, h, 12);
            }
            m.Box("Limestone", -1.5f, 0, -0.5f, 1.5f, 1.05f, 0.5f);
            m.Beam("Limestone", V(-9.4f, 0.5f, -2f), V(-7.4f, 0.5f, 1.2f), 1f); m.Beam("Limestone", V(9.4f, 0.5f, 2f), V(7.4f, 0.5f, -1.2f), 1f);
            m.Done();
            for (int s = 0; s < 6; s++)
            {
                var c = new GameObject("Crowd").AddComponent<Crowd>();
                c.transform.SetParent(Dynamic, false);
                float yaw = s * 60f;
                c.transform.SetPositionAndRotation(Quaternion.Euler(0, yaw, 0) * V(0, 2.75f, R + 1.7f), Quaternion.Euler(0, yaw, 0));
                c.Team = -1;
                c.Fill(5f, 5, 1.1f, 0.75f, 0.2f, 0, 30 + s);
            }
            for (int i = 0; i < 4; i++) { Vector3 p = Quaternion.Euler(0, 45f + i * 90f, 0) * V(0, 0, R - 0.9f); Prop("Brazier", p, i * 90f); }
            Fence(-26, 26, -26, 26, 11, 40);
            Spawn = new Pose(V(0, 0.1f, -4f), Quaternion.identity);
            Starts(V(0, 0.1f, -11.5f), V(0, 0.1f, 11.5f), 11f, 11f);
            MonsterSpawns.Add(V(3f, 0.1f, 3f)); HillSpots.Clear(); HillSpots.Add(V(0, 0.1f, 2.6f)); // a block of stone lies in the middle
        }
    }

    /// <summary>The yard: containers in the rain, two storeys of them, made to be climbed.</summary>
    public class YardMap : ArenaMap
    {
        protected override void BuildGeometry()
        {
            Id = "arena_yard";
            Sky = new Color(0.06f, 0.08f, 0.12f); Horizon = new Color(0.16f, 0.2f, 0.26f);
            Ambient = new Color(0.44f, 0.47f, 0.54f); SunIntensity = 0.35f; SunColor = new Color(0.6f, 0.7f, 0.9f);
            Fog = true; FogColor = new Color(0.12f, 0.15f, 0.19f); FogStart = 16f; FogEnd = 75f; Clouds = 0.9f;
            Box("Ground", V(-40, -0.5f, -36), V(40, 0, 36), "Tarmac");
            Fence(-17, 17, -13, 13, -1, 40);
            // The wall of the yard is made of them too.
            string[] paint = { "Red", "Blue", "Orange", "Green", "Yellow", "Zinc" };
            int n = 0;
            System.Action<Vector3, float> box = (p, yaw) =>
            {
                var m = new Mason(Geo, "Container", p, yaw);
                string c = paint[(n * 5 + n / 3) % 6];
                n++;
                m.Box(c, -3f, 0.02f, -1.2f, 3f, 2.5f, 1.2f);
                for (int i = 0; i < 14; i++) foreach (int s in new[] { -1, 1 }) m.Box(c, -2.85f + i * 0.42f, 0.2f, s * 1.2f - 0.05f, -2.65f + i * 0.42f, 2.4f, s * 1.2f + 0.05f, false, Mason.Side.None);
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) m.Box("Gunmetal", x * 3f - 0.09f, 0, z * 1.2f - 0.09f, x * 3f + 0.09f, 2.6f, z * 1.2f + 0.09f);
                foreach (float z in new[] { -0.7f, -0.25f, 0.25f, 0.7f }) m.Beam("Zinc", V(3.06f, 0.2f, z), V(3.06f, 2.4f, z), 0.05f, false);
                m.Done();
            };
            for (int k = 0; k < 2; k++) for (int i = 0; i < 6; i++) foreach (int s in new[] { -1, 1 }) box(V(-15.4f + i * 6.15f, k * 2.6f, s * 14.2f), i % 2 * 180f);
            for (int k = 0; k < 2; k++) for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) box(V(s * 18.2f, k * 2.6f, -12.3f + i * 6.15f), 90f);
            box(V(0, 0, 0), 0f); box(V(0, 2.6f, 0), 90f);
            box(V(-7f, 0, 5f), 90f); box(V(7f, 0, -5f), 90f); box(V(-6.6f, 0, -6.5f), 20f); box(V(6.6f, 0, 6.5f), 20f);
            box(V(-11f, 0, 0.5f), 0f); box(V(11f, 0, -0.5f), 0f); box(V(-11f, 2.6f, 0.5f), 0f);
            Ramp(V(2.15f, 0, 6.9f), V(2.15f, 2.52f, 1.1f), 1.4f, "Plank");
            foreach (var p in new[] { V(3.4f, 0, -2.4f), V(-3.4f, 0, 8f), V(10.5f, 0, 4.6f), V(-10.5f, 0, -4.4f) }) { Prop("Crate", p, p.x * 13f); Prop("Crate", p + V(0.9f, 0, 0.5f), p.z * 9f); }
            foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 })
            {
                Vector3 p = V(s * 15.6f, 0, t * 11.6f);
                Make.Shape(PrimitiveType.Cylinder, Geo, "Mast", p + Vector3.up * 4f, V(0.18f, 4f, 0.18f), "Metal", true);
                BoxAt("Flood", p + V(-s * 0.3f, 8f, -t * 0.3f), V(1.4f, 0.7f, 0.3f), Quaternion.LookRotation(V(-s, 0, -t)).eulerAngles.y, "White", false);
                Lamp(p + V(-s * 3f, 6f, -t * 3f), new Color(0.85f, 0.93f, 1f), 17f, 1.7f);
            }
            for (int i = 0; i < 9; i++) Round("Puddle", V(-13f + i * 37 % 27, 0.005f, -10f + i * 23 % 20), 0.5f + i % 3 * 0.35f, 0.012f, "Water", false);
            Spawn = new Pose(V(0, 0.1f, -4.5f), Quaternion.identity);
            Starts(V(-14.5f, 0.1f, -9.5f), V(14.5f, 0.1f, 9.5f), 13.2f, 9.8f);
            MonsterSpawns.Add(V(4.4f, 0.1f, 3f)); HillSpots.Clear(); HillSpots.Add(V(-3.2f, 0.1f, -3.6f));
        }
        protected override void AfterBuild() { var w = Dynamic.gameObject.AddComponent<Weather>(); w.What = Weather.Kind.Rain; w.Much = 120f; }
    }

    /// <summary>The sumo ring, on a platform in a lake full of water lilies.</summary>
    public class SumoMap : ArenaMap
    {
        public const float Radius = 6f;
        public static readonly Vector3 Centre0 = new Vector3(0, 0.1f, 0);

        protected override void BuildGeometry()
        {
            Id = "sumo";
            Drop = -1.2f;
            Sky = new Color(0.4f, 0.66f, 0.92f); Horizon = new Color(1f, 0.86f, 0.74f);
            SunAngles = new Vector3(36f, 25f, 0f); SunColor = new Color(1f, 0.92f, 0.78f);
            var m = new Mason(Geo, "Ring", Vector3.zero, 0f);
            m.Round("Dirt", V(0, -2.6f, 0), Radius + 1.3f, Radius + 0.15f, 2.6f, 40);
            const int N = 48;
            for (int i = 0; i < N; i++)
            {
                // The rope of straw round the edge
                float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N;
                Vector3 p = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (Radius - 0.5f), q = V(Mathf.Cos(b), 0, Mathf.Sin(b)) * (Radius - 0.5f);
                m.Beam(i % 4 == 0 ? "White" : "Straw", p + Vector3.up * 0.02f, q + Vector3.up * 0.02f, 0.13f, false);
            }
            foreach (int s in new[] { -1, 1 }) m.Box("White", s * 0.8f - 0.06f, 0, -0.6f, s * 0.8f + 0.06f, 0.012f, 0.6f, false);
            m.Done();
            // The roof that hangs over it all, without anything holding it up
            var r = new Mason(Geo, "Roof", V(0, 7f, 0), 0f);
            r.Box("Wood", -4.6f, 0, -4.6f, 4.6f, 0.3f, 4.6f, true, Mason.Side.None);
            for (int k = 0; k < 4; k++) { var t = Quaternion.Euler(0, k * 90f, 0); r.Quad("Slate", t * V(-6f, 0.1f, 6f), t * V(-1.6f, 2.4f, 1.2f), t * V(1.6f, 2.4f, 1.2f), t * V(6f, 0.1f, 6f)); r.Quad("Wood", t * V(6f, 0.1f, 6f), t * V(1.6f, 2.35f, 1.2f), t * V(-1.6f, 2.35f, 1.2f), t * V(-6f, 0.1f, 6f)); }
            r.Box("Slate", -1.7f, 2.3f, -1.3f, 1.7f, 2.8f, 1.3f);
            string[] tassel = { "Green", "Red", "White", "Black" };
            for (int k = 0; k < 4; k++) { Vector3 c = Quaternion.Euler(0, 45f + k * 90f, 0) * V(0, 0, 6.4f); r.Beam(tassel[k], c, c + Vector3.down * 1.4f, 0.28f, false); }
            NoNav(r.Done(false));
            Box("Lake bed", V(-60, -5f, -60), V(60, -4.4f, 60), "Moss", false);
            Box("Lake", V(-60, -2f, -60), V(60, -1.95f, 60), "Water", false, false);
            for (int i = 0; i < 60; i++)
            {
                float a = i * 2.39996f, d = 9.5f + i * 0.55f;
                Vector3 p = V(Mathf.Cos(a) * d, -1.93f, Mathf.Sin(a) * d);
                float w = 0.7f + i % 4 * 0.25f;
                Round("Lily", p, w, 0.03f, "Leaf", false);
                if (i % 4 == 0) Make.Shape(PrimitiveType.Sphere, Geo, "Flower", p + Vector3.up * 0.12f, V(0.4f, 0.26f, 0.4f), "Pink");
            }
            for (int i = 0; i < 30; i++) { float a = i * Mathf.PI / 15f; Vector3 p = V(Mathf.Cos(a) * (46f + i % 3 * 3f), -2f, Mathf.Sin(a) * (46f + i % 3 * 3f)); if (i % 3 != 0) Blossom(p, i * 50f, 1.7f, false); else Prop("Tree", p, i * 50f, false).transform.localScale = Vector3.one * 1.7f; }
            foreach (int s in new[] { -1, 1 }) Prop("Torii", V(s * 15f, -2f, 0), 90f, false);
            // A crowd in boats
            for (int s = 0; s < 4; s++)
            {
                float yaw = 45f + s * 90f;
                Vector3 p = Quaternion.Euler(0, yaw, 0) * V(0, -1.95f, 13f);
                var b = new Mason(Geo, "Boat", p, yaw);
                b.Hexa("Wood", V(-3.4f, 0, -0.9f), V(3.4f, 0, -0.9f), V(3.4f, 0, 2.6f), V(-3.4f, 0, 2.6f), V(-4f, 0.8f, -1.3f), V(4f, 0.8f, -1.3f), V(4f, 0.8f, 3f), V(-4f, 0.8f, 3f));
                b.Done(false);
                var c = new GameObject("Crowd").AddComponent<Crowd>();
                c.transform.SetParent(Dynamic, false);
                c.transform.SetPositionAndRotation(p + Vector3.up * 0.3f, Quaternion.Euler(0, yaw, 0));
                c.Team = -1;
                c.Fill(3.2f, 2, 1.1f, 0.4f, 0.4f, 0, 70 + s);
            }
            Spawn = new Pose(Centre0, Quaternion.identity);
            Starts(V(-3.4f, 0.1f, 0), V(3.4f, 0.1f, 0), 3.7f, 3.7f, 6);
            Calm();
        }
        void Calm() { Clouds = 0.35f; }
    }

    /// <summary>Banana Climb: blocks, beams, pipes and trunks in the sky, one after another, up to a golden banana.</summary>
    public class SkyCourseMap : ArenaMap
    {
        /// <summary>Where you can stand, in order. Gates are the ones where you come back.</summary>
        public static readonly List<Vector3> Steps = new List<Vector3>();
        public static readonly List<int> Gates = new List<int>();

        protected override void BuildGeometry()
        {
            Id = "skycourse";
            Drop = -14f;
            Sky = new Color(0.3f, 0.6f, 0.98f); Horizon = new Color(0.86f, 0.94f, 1f); Below = new Color(0.93f, 0.97f, 1f);
            SunAngles = new Vector3(48f, 20f, 0f); Clouds = 0.8f;
            Steps.Clear(); Gates.Clear();
            var rng = new System.Random(2201);
            string[] paint = { "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Pink" };
            var m = new Mason(Geo, "Course", Vector3.zero, 0f) { Grime = 0f };
            // Where it starts
            m.Round("Plank", V(0, -0.5f, 0), 4.6f, 5f, 0.5f, 24); m.Round("Dirt", V(0, -2.6f, 0), 1.4f, 4.6f, 2.1f, 24);
            Steps.Add(V(0, 0, 0)); Gates.Add(0);
            Vector3 at = V(0, 0, 3.2f);
            float yaw = 0f;
            const int Count = 64;
            for (int i = 1; i <= Count; i++)
            {
                yaw += 9f + ((float)rng.NextDouble() - 0.5f) * 38f;
                float far = 2.5f + (float)rng.NextDouble() * 0.8f + (i == 1 ? 0.9f : 0f), up = i % 8 == 0 ? 0.35f : 0.15f + (float)rng.NextDouble() * 0.6f;
                var q = Quaternion.Euler(0, yaw, 0);
                at += q * Vector3.forward * far + Vector3.up * up;
                string c = paint[i / 8 % 7];
                bool gate = i % 8 == 0;
                if (gate)
                {
                    m.Round("White", at + Vector3.down * 0.4f, 1.6f, 1.75f, 0.4f, 20); m.Round(c, at + Vector3.down * 0.55f, 1.5f, 1.9f, 0.16f, 20);
                    Gates.Add(i);
                }
                else switch ((i / 2 + rng.Next(3)) % 6)
                {
                    case 0: Slab(m, c, at, q, 0.75f, 0.5f, 0.75f); break;
                    case 1: Slab(m, "Plank", at, q, 0.4f, 0.2f, 1.5f); break;                      // a beam along the way
                    case 2: Slab(m, c, at, q, 1.5f, 0.35f, 0.4f); break;                          // a bar across it
                    case 3: m.Round("Bark", at + Vector3.down * 3f, 0.5f, 0.62f, 3f, 12); m.Round("Leaf", at + Vector3.down * 0.12f, 0.74f, 0.74f, 0.13f, 12); break;
                    case 4: Slab(m, c, at, q, 0.6f, 0.6f, 0.6f); Slab(m, "White", at + q * V(0.95f, 0.95f, 0), q, 0.3f, 1.5f, 0.6f); break; // with a wall to push off
                    default: Slab(m, "Glass", at, q, 0.8f, 0.14f, 0.8f); Slab(m, c, at + Vector3.down * 0.14f, q, 0.86f, 0.05f, 0.86f); break;
                }
                Steps.Add(at);
            }
            // The end: a big banana of gold
            Vector3 end = at;
            m.Round("Gold", end + Vector3.down * 0.3f, 2.8f, 3f, 0.3f, 28); m.Round("White", end + Vector3.down * 1.4f, 1f, 2.8f, 1.1f, 28);
            m.Done();
            var b = Prop("Banana", end + V(0, 0.9f, 2.1f), 0f, false, Dynamic);
            if (b != null) { b.transform.localScale = Vector3.one * 11f; foreach (var r in b.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Palette.Mat("Gold"); b.AddComponent<Turning>(); }
            // Clouds under it and beside it
            for (int i = 0; i < 70; i++)
            {
                Vector3 p = Steps[i * 7 % Steps.Count] + V(((float)rng.NextDouble() - 0.5f) * 70f, -9f - (float)rng.NextDouble() * 9f, ((float)rng.NextDouble() - 0.5f) * 70f);
                bool near = false;
                foreach (var s in Steps) if ((s - p).sqrMagnitude < 64f) near = true;
                if (near) continue;
                for (int k = 0; k < 3; k++) Make.Shape(PrimitiveType.Sphere, Geo, "Cloud", p + V(k * 2.6f - 2.6f, k % 2 * 0.7f, k * 0.9f), V(5.5f, 2.4f, 4.2f), "Cloud");
            }
            // Balloons to look at
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = Steps[4 + i * 7] + Quaternion.Euler(0, i * 97f, 0) * V(0, 2f + i % 3 * 3f, 15f + i % 4 * 4f);
                Make.Shape(PrimitiveType.Sphere, Geo, "Balloon", p + Vector3.up * 5f, V(6f, 7f, 6f), paint[i % 7]);
                var g = new Mason(Geo, "Basket", p, i * 30f) { Grime = 0f };
                g.Box("Plank", -0.8f, -0.7f, -0.8f, 0.8f, 0.4f, 0.8f, false, Mason.Side.None);
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) g.Beam("Rope", V(x * 0.75f, 0.4f, z * 0.75f), V(x * 1.5f, 2.2f, z * 1.5f), 0.05f, false);
                g.Done(false);
            }
            Spawn = new Pose(V(0, 0.1f, -1f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-2.6f + i % 4 * 1.75f, 0.1f, -2f + i / 4 * 1.6f));
            HillSpots.Add(V(0, 0.1f, 0)); MonsterSpawns.Add(V(0, 0.1f, 1f));
        }

        static void Slab(Mason m, string mat, Vector3 top, Quaternion q, float x, float high, float z)
        {
            System.Func<float, float, float, Vector3> p = (a, b, c) => top + q * new Vector3(a * x, b, c * z);
            m.Hexa(mat, p(-1, -high, -1), p(1, -high, -1), p(1, -high, 1), p(-1, -high, 1), p(-1, 0, -1), p(1, 0, -1), p(1, 0, 1), p(-1, 0, 1));
        }
    }

    /// <summary>The bowl: mud, tyres and a crowd for the demolition derby.</summary>
    public class DerbyMap : ArenaMap
    {
        public const float Radius = 26f;
        protected override void BuildGeometry()
        {
            Id = "derby";
            Sky = new Color(0.12f, 0.1f, 0.2f); Horizon = new Color(0.85f, 0.42f, 0.24f);
            SunAngles = new Vector3(18f, 70f, 0f); SunColor = new Color(1f, 0.66f, 0.42f); Ambient = new Color(0.56f, 0.5f, 0.54f);
            Fog = true; FogColor = new Color(0.5f, 0.3f, 0.26f); FogStart = 60f; FogEnd = 200f;
            // Flat in the middle, and it climbs towards the wall
            Land((x, z) => { float r = Mathf.Sqrt(x * x + z * z); return Mathf.Clamp(r - 20f, 0f, 9f) * Mathf.Clamp(r - 20f, 0f, 9f) * 0.045f - 0.02f + Mathf.PerlinNoise(x * 0.14f + 8f, z * 0.14f) * 0.12f; }, -34, 34, -34, 34, 2f, "Dirt");
            Box("Outside", V(-90, -1f, -90), V(90, -0.6f, 90), "Grass", false);
            var m = new Mason(Geo, "Wall", Vector3.zero, 0f);
            const int N = 40;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N, b = (i + 1) * Mathf.PI * 2f / N;
                Vector3 p = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (Radius + 1.5f), q = V(Mathf.Cos(b), 0, Mathf.Sin(b)) * (Radius + 1.5f);
                m.Beam("Concrete", p + Vector3.up * 1.6f, q + Vector3.up * 1.6f, 0.7f, true, 4f);
                m.Beam(i % 2 == 0 ? "Red" : "White", p * 0.985f + Vector3.up * 3.4f, q * 0.985f + Vector3.up * 3.4f, 0.75f, true, 0.4f);
                for (int k = 0; k < 2; k++) m.Round((i + k) % 3 == 0 ? "White" : "Rubber", Vector3.Lerp(p, q, k * 0.5f) * 0.95f + Vector3.up * 1f, 0.45f, 0.45f, 1.2f, 8);
                foreach (float y in new[] { 4.6f, 5.8f }) m.Beam("Metal", p + Vector3.up * y, q + Vector3.up * y, 0.05f, false);
                m.Beam("Metal", p + Vector3.up * 3.6f, p + Vector3.up * 6.4f, 0.09f);
            }
            // Something to crash into, or jump off
            foreach (int s in new[] { -1, 1 })
            {
                m.Hexa("Plank", V(s * 7f - 1.8f, 0, -2.5f), V(s * 7f + 1.8f, 0, -2.5f), V(s * 7f + 1.8f, 0, 2.5f), V(s * 7f - 1.8f, 0, 2.5f), V(s * 7f - 1.8f, 0.03f, -2.5f), V(s * 7f + 1.8f, 0.03f, -2.5f), V(s * 7f + 1.8f, 1.2f, 2.5f), V(s * 7f - 1.8f, 1.2f, 2.5f));
                for (int k = 0; k < 6; k++) m.Round(k % 2 == 0 ? "Rubber" : "Yellow", V(Mathf.Cos(k * 1.05f) * 1.1f, 0, s * 9f + Mathf.Sin(k * 1.05f) * 1.1f), 0.5f, 0.5f, 1.1f, 9);
            }
            NoNav(m.Done(false));
            for (int s = 0; s < 8; s++)
            {
                float yaw = s * 45f;
                Vector3 at = Quaternion.Euler(0, yaw, 0) * V(0, 0, Radius + 4f);
                var st = new Mason(Geo, "Stand", at, yaw);
                for (int r = 0; r < 6; r++) st.Box(r % 2 == 0 ? "Plank" : "Wood", -8.4f, -0.6f, r * 1f, 8.4f, 3.6f + r * 0.6f, (r + 1) * 1f);
                st.Box("Zinc", -8.4f, -0.6f, 6f, 8.4f, 9.5f, 6.2f);
                st.Done(false);
                var c = new GameObject("Crowd").AddComponent<Crowd>();
                c.transform.SetParent(Dynamic, false);
                c.transform.SetPositionAndRotation(at + Vector3.up * 3.05f, Quaternion.Euler(0, yaw, 0));
                c.Team = -1;
                c.Fill(7.8f, 6, 1f, 0.6f, 0.58f, 0, 90 + s);
                if (s % 2 != 0) continue;
                Vector3 l = Quaternion.Euler(0, yaw + 22.5f, 0) * V(0, 0, Radius + 5f);
                Make.Shape(PrimitiveType.Cylinder, Geo, "Mast", l + Vector3.up * 7f, V(0.3f, 7.5f, 0.3f), "Metal", true);
                BoxAt("Flood", l + Vector3.up * 14f, V(3.4f, 1.6f, 0.4f), yaw + 22.5f, "White", false);
                Lamp(l * 0.55f + Vector3.up * 8f, new Color(1f, 0.93f, 0.8f), 30f, 1.4f);
            }
            Sign("DEMOLITION DERBY", V(0, 11.5f, Radius + 9.8f), 180f, 2.6f, new Color(1f, 0.8f, 0.2f));
            Spawn = new Pose(V(0, 0.3f, -14f), Quaternion.identity);
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5f; RunnerSpawns.Add(V(Mathf.Cos(a) * 17f, 0.3f, Mathf.Sin(a) * 17f)); }
            HillSpots.Add(V(0, 0.3f, 0)); MonsterSpawns.Add(V(0, 0.3f, 4f));
            Leave(Boscis.SpawnItem.Car, V(-12f, 0.3f, 3f), 60f); Leave(Boscis.SpawnItem.Jeep, V(12f, 0.3f, -3f), 240f);
        }
    }
}
