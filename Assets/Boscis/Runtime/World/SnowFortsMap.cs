using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>A white valley with a frozen stream down the middle and two snow forts looking at each other. Close your hand on the ground and you have a snowball.</summary>
    public class SnowFortsMap : GameMap
    {
        const float Fort = 27f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        static float Bank(float z) => 3.1f + Mathf.Sin(z * 0.21f) * 0.7f + 5.2f * Mathf.Exp(-z * z / 60f);
        static float Mid(float z) => Mathf.Sin(z * 0.11f) * 2.2f;
        static float Up(float x, float z)
        {
            float h = (Mathf.PerlinNoise(x * 0.07f + 40f, z * 0.07f + 13f) - 0.5f) * 1.5f + (Mathf.PerlinNoise(x * 0.23f, z * 0.23f + 5f) - 0.5f) * 0.25f + 0.35f;
            // The forts stand on trodden ground, a little higher.
            foreach (int s in new[] { -1, 1 }) h = Mathf.Lerp(h, 0.9f, 1f - Smooth(9f, 16f, new Vector2(x - s * Fort, z).magnitude));
            // The stream
            float b = Bank(z), d = Mathf.Abs(x - Mid(z));
            h = Mathf.Lerp(h, -0.75f, 1f - Smooth(b - 1.4f, b + 2.6f, d));
            // Hills all round
            float edge = Mathf.Max(Mathf.Abs(x) - 42f, Mathf.Abs(z) - 31f), wall = Smooth(0f, 34f, edge);
            return h + wall * (17f + 15f * Mathf.PerlinNoise(x * 0.03f + 3f, z * 0.03f + 8f)) + (wall > 0f ? wall * 4f * Mathf.PerlinNoise(x * 0.12f, z * 0.12f) : 0f);
        }
        static Vector3 On(float x, float z, float up = 0f) => V(x, Up(x, z) + up, z);

        protected override void BuildGeometry()
        {
            Id = "snowforts"; Snowy = true;
            Sky = new Color(0.40f, 0.60f, 0.90f); Horizon = new Color(0.98f, 0.88f, 0.84f); Below = new Color(0.8f, 0.85f, 0.92f);
            SunAngles = new Vector3(27f, 38f, 0f); SunColor = new Color(1f, 0.90f, 0.76f); SunIntensity = 1.05f; Ambient = new Color(0.60f, 0.66f, 0.80f); Clouds = 0.55f;
            Fog = true; FogColor = new Color(0.86f, 0.88f, 0.95f); FogStart = 45f; FogEnd = 190f;
            High = 30f; PlaneRoom = 45f; Centre = V(0, 0, -8f);
            Roam = new Bounds(V(0, 5f, 0), V(88f, 18f, 66f)); RoamDetail = 0.25f;

            Land(Up, -100, 100, -90, 90, 2f, "Snow", (x, z) => 0.88f + 0.12f * Mathf.PerlinNoise(x * 0.09f + 2f, z * 0.09f));
            var ice = Box("Ice", V(-9.5f, -0.9f, -46f), V(9.5f, -0.34f, 46f), "LakeIce");
            foreach (var c in ice.GetComponentsInChildren<Collider>()) c.sharedMaterial = GorillaMover.Ice;
            foreach (float z in new[] { -15f, 15f }) Prop("SnowBridge", V(Mid(z), Up(Mid(z) + Bank(z) + 1f, z) - 0.28f, z), 0f);

            foreach (int s in new[] { -1, 1 }) Castle(s);
            Between();
            Woods();
            Fence(-43f, 43f, -32f, 32f, -3f, 40f);

            Spawn = new Pose(On(-Fort, 0, 0.1f), Quaternion.Euler(0, 90f, 0));
            foreach (int s in new[] { -1, 1 })
            {
                foreach (var p in new[] { new Vector2(1.5f, 0), new Vector2(-1f, 3.6f), new Vector2(-1f, -3.6f), new Vector2(3f, 5f), new Vector2(3f, -5f) }) RunnerSpawns.Add(On(s * (Fort + p.x), p.y, 0.1f));
                HillSpots.Add(On(s * 14f, s * 8f, 0.1f));
                foreach (var p in new[] { new Vector2(12f, 20f), new Vector2(20f, -22f), new Vector2(36f, 14f) }) ItemSpots.Add(On(s * p.x, s * p.y, 0.1f));
            }
            MonsterSpawns.Add(On(0.5f, 27f, 0.5f)); MonsterSpawns.Add(On(-1f, -27f, 0.5f)); HillSpots.Add(V(0, -0.3f, 0));
        }

        /// <summary>Half a ring of snow walls towards the others, with two gaps, and an open back.</summary>
        void Castle(int s)
        {
            Vector3 c = On(s * Fort, 0);
            float face = s > 0 ? 270f : 90f; // where the others are
            var paint = CaptureMode.Coats[s < 0 ? 0 : 1];
            for (int i = -4; i <= 4; i++)
            {
                if (i == -2 || i == 2) continue;
                float a = face + i * 23f;
                Vector3 p = c + Quaternion.Euler(0, a, 0) * V(0, 0, 7.8f); p.y = Up(p.x, p.z) - 0.06f;
                Prop("SnowWall", p, a);
            }
            // A second row a bit in front of the gaps, so nobody can throw straight in.
            foreach (int k in new[] { -1, 1 }) { float a = face + k * 46f; Vector3 p = c + Quaternion.Euler(0, a, 0) * V(0, 0, 10.6f); p.y = Up(p.x, p.z) - 0.06f; Prop("SnowWall", p, a); }
            Prop("Igloo", On(s * (Fort + 6.2f), -5.2f, -0.05f), face); Prop("Igloo", On(s * (Fort + 6.2f), 5.2f, -0.05f), face + (s > 0 ? -14f : 14f));
            Prop("TeamFlag", On(s * (Fort + 4.4f), 0f), face + 90f, true, null, "Banner", paint); Prop("TeamFlag", On(s * (Fort - 6.6f), 6.9f), face + 90f, true, null, "Banner", paint); Prop("TeamFlag", On(s * (Fort - 6.6f), -6.9f), face + 90f, true, null, "Banner", paint);
            Prop("SnowPile", On(s * (Fort - 5.2f), 2.6f), 20f); Prop("SnowPile", On(s * (Fort - 5.2f), -2.6f), 60f); Prop("SnowPile", On(s * (Fort - 0.6f), 6.4f), 0f);
            Prop("CampFire", On(s * (Fort + 1.4f), -2.2f + 0.8f), 0f); Prop("LogPile", On(s * (Fort + 2f), -7.4f), face); Prop("Sledge", On(s * (Fort - 1f), -6.2f, 0.02f), 70f + s * 40f);
            Prop("Snowman", On(s * (Fort + 0.4f), 3.4f), face); Prop("Stump", On(s * (Fort + 2.6f), -0.4f), 0f); Prop("Stump", On(s * (Fort + 0.2f), -2.4f), 60f);
            Lamp(On(s * (Fort + 1.4f), -1.4f, 1.1f), new Color(1f, 0.62f, 0.3f), 9f, 1.2f);
            _fires.Add(On(s * (Fort + 1.4f), -1.4f, 0.35f));
        }
        readonly List<Vector3> _fires = new List<Vector3>();

        void Between()
        {
            foreach (int s in new[] { -1, 1 })
            {
                // Something to hide behind on the way over; the same for both sides, turned round.
                foreach (var p in new[] { new Vector3(12.5f, 1.5f, 90), new Vector3(15f, -9f, 70), new Vector3(10.5f, 11f, 110), new Vector3(17.5f, 17f, 60), new Vector3(11.5f, -20f, 100) }) Prop("SnowWall", On(s * p.x, s * p.y, -0.06f), p.z + (s > 0 ? 180f : 0f));
                Prop("SnowPile", On(s * 14.4f, s * 1f), 30f); Prop("SnowPile", On(s * 13f, s * 18f), 70f); Prop("Snowman", On(s * 9.6f, s * -13f), s * 90f); Prop("Snowman", On(s * 20f, s * 9f), s * -60f); Prop("IceBlock", On(s * 13.2f, s * -4f), 20f); Prop("IceBlock", On(s * 13.6f, s * -4.8f), 70f);
                Prop("Boulder", On(s * 17f, s * -14f), s * 40f); Prop("Sledge", On(s * 19f, s * 21f, 0.02f), s * 120f); Prop("Bench", On(s * 9.8f, s * 5f), s * 270f); Prop("LampPost", On(s * 10.6f, s * 14.2f), s * 270f); Prop("Stump", On(s * 16f, s * 5f), 10f);
                Prop("LogCabin", On(s * 22f, s * 26.5f, 0.05f), s > 0 ? 180f : 0f);
            }
            Prop("RockBreak", V(0.6f, -0.5f, 3.2f), 40f); Prop("Boulder", V(-1.8f, -0.5f, -3.6f), 80f); Prop("Snowman", V(0f, -0.34f, 0f), 200f); Prop("FishingBoat", V(4.4f, -0.05f, -7.4f), 24f);
        }

        void Woods()
        {
            var rng = new System.Random(5);
            for (int i = 0; i < 150; i++)
            {
                float a = i * 2.39996f, r = 34f + i * 0.42f, x = Mathf.Cos(a) * r * 1.2f, z = Mathf.Sin(a) * r * 0.95f;
                bool inside = Mathf.Abs(x) < 43f && Mathf.Abs(z) < 32f;
                if (Mathf.Abs(x - Mid(z)) < Bank(z) + 2.4f || inside && Mathf.Abs(z) < 24f || inside && new Vector2(Mathf.Abs(x) - 22f, Mathf.Abs(z) - 26.5f).magnitude < 7.4f) continue;
                Prop("SnowPine", On(x, z, -0.15f), (float)rng.NextDouble() * 360f, inside).transform.localScale = Vector3.one * (0.75f + (float)rng.NextDouble() * 0.6f);
            }
            foreach (var p in new[] { new Vector2(-19f, -9f), new Vector2(19f, 13.5f), new Vector2(-34f, 20f), new Vector2(34f, -20f), new Vector2(-36f, -18f), new Vector2(36f, 19f), new Vector2(-12f, -26f), new Vector2(12f, 27f) }) Prop("SnowPine", On(p.x, p.y, -0.15f), p.x * 20f);
        }

        protected override void AfterBuild()
        {
            var s = Dynamic.gameObject.AddComponent<Weather>(); s.What = Weather.Kind.Snow; s.Much = 55f;
            s.Fires = new[] { Geo.TransformPoint(_fires[0]), Geo.TransformPoint(_fires[1]) };
        }
    }
}
