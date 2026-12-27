using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The Wilds: an island that's different every time (from the world's number), with a wood, ponds, a mountain and a gate of standing stones on a hill.
    /// Behind the gate, four hundred metres away and sixty up, the Aether: rocks that hang in the sky, one after the other, to the big one with the heart.
    /// </summary>
    public class WildsMap : GameMap
    {
        public sealed class Node { public int Id; public Growth What; public Vector3 At; public float Size = 1f, Yaw; public string Model; public Transform Go; }
        public struct Rock { public Vector3 At; public float Size; }
        public readonly List<Node> Nodes = new List<Node>();
        public readonly List<Rock> Rocks = new List<Rock>();
        public static WildsMap Now { get; private set; }
        public Vector3 Gate, FarGate, Heart, Bench;
        public float GateYaw, FarYaw;
        public Vector3 Peak;
        const float Half = 92f;
        public static readonly Vector3 Up = new Vector3(420f, 60f, 0);
        public static bool InAether(Vector3 p) => p.x > 250f;
        float _a, _b, _gateHigh;
        System.Random _r;
        bool _above;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Soft(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        float R(float a, float b) => a + (float)_r.NextDouble() * (b - a);

        float Raw(float x, float z)
        {
            float d = new Vector2(x, z).magnitude;
            float h = 3.0f + 7f * (Mathf.PerlinNoise(x * 0.017f + _a, z * 0.017f + _b) - 0.42f) + 2.2f * (Mathf.PerlinNoise(x * 0.05f + _b, z * 0.05f + _a) - 0.5f) + 0.5f * (Mathf.PerlinNoise(x * 0.16f + _a, z * 0.16f) - 0.5f);
            h += 19f * Soft(1f - new Vector2(x - Peak.x, z - Peak.z).magnitude / 38f);
            h = Mathf.Lerp(2.4f, h, Soft((d - 9f) / 11f));
            float coast = d - 72f + 9f * (Mathf.PerlinNoise(x * 0.03f + _b, z * 0.03f) - 0.5f);
            return Mathf.Lerp(h, -1.25f, Soft(coast / 15f));
        }
        public float High(float x, float z)
        {
            float h = Raw(x, z);
            h = Mathf.Lerp(_gateHigh, h, Soft((new Vector2(x - Gate.x, z - Gate.z).magnitude - 4.5f) / 8f));
            return Mathf.Max(-1.25f, h);
        }
        public Vector3 On(Vector3 p) => new Vector3(p.x, High(p.x, p.z), p.z);

        protected override void BuildGeometry()
        {
            Id = "wilds";
            Now = this;
            int seed = Game.Instance != null ? Game.Instance.World.Seed : 5;
            _r = new System.Random(seed * 31 + 7);
            _a = R(10f, 900f); _b = R(10f, 900f);
            Day();
            Clouds = 0.6f;
            float way = R(0f, 6.283f), side = way + (_r.Next(2) == 0 ? 1.9f : -1.9f) + R(-0.3f, 0.3f);
            Peak = V(Mathf.Cos(way) * 37f, 0, Mathf.Sin(way) * 37f);
            Gate = V(Mathf.Cos(side) * 44f, 0, Mathf.Sin(side) * 44f);
            _gateHigh = Mathf.Max(3.2f, Raw(Gate.x, Gate.z));
            Gate.y = _gateHigh;
            GateYaw = Quaternion.LookRotation(V(-Gate.x, 0, -Gate.z)).eulerAngles.y;
            Centre = Vector3.zero;
            RoamDetail = 0.3f;
            FallY = -30f; OpenSea = 0f;

            Fence(-Half, Half, -Half, Half, -3f, 60f);
            const float step = 2.3f;
            Land(High, -Half, Half, -Half, Half, step, "Grass", (x, z) => 0.82f + 0.18f * Mathf.PerlinNoise(x * 0.07f + _a, z * 0.07f));
            // Sand where it's low, rock and snow where it's high: the same ground again, a hand's breadth above or below the grass.
            Land((x, z) => { float h = High(x, z); return h + Mathf.Clamp((1.15f - h) * 0.25f, -0.5f, 0.05f); }, -Half, Half, -Half, Half, step, "Sand");
            Patch(p => (High(p.x, p.z) - 11.5f) * 0.2f, "Rock"); Patch(p => (High(p.x, p.z) - 15.5f) * 0.2f, "Snow");
            Box("Sea", V(-300f, -0.12f, -300f), V(300f, 0f, 300f), "Water", false, false);

            // Where you start
            Bench = On(V(0, 0, 3.4f));
            Prop("WorkBench", Bench, 180f); Prop("CampFire", On(V(-2.6f, 0, 1.4f)), 0); Prop("Tent", On(V(-4.6f, 0, -3.2f)), 40f); Prop("LogPile", On(V(2.8f, 0, 3.2f)), 80f, false);
            Lamp(On(V(-2.6f, 0, 1.4f)) + V(0, 0.9f, 0), new Color(1f, 0.6f, 0.25f), 11f, 1.8f);
            Prop("AetherGate", Gate, GateYaw);

            foreach (var p in new[] { V(0, 0, 0), V(1.6f, 0, -1.2f), V(-1.4f, 0, -1.6f), V(2.6f, 0, 0.6f), V(0.2f, 0, -3f), V(3.6f, 0, -2.6f), V(-6.6f, 0, 1.2f), V(5f, 0, 1.4f) }) RunnerSpawns.Add(On(p) + V(0, 0.03f, 0));
            Grow();
            Green();
            Sky_();
            Vector3 g = Quaternion.Euler(0, GateYaw, 0) * Vector3.forward;
            HillSpots.Add(On(Gate + g * 3f));
            MonsterSpawns.Add(On(Gate + g * 6f));
            Exit = new Pose(On(V(0, 0, -6f)), Quaternion.identity);
            Spawn = new Pose(On(Vector3.zero) + V(0, 0.03f, 0), Quaternion.identity);
            // Fence and floor are far apart: what can be walked on is looked at in two pieces.
            Roam = new Bounds(V(0, 12f, 0), V(Half * 2f, 34f, Half * 2f));
            Roam2 = new Bounds(Up + V(70f, 0, 0), V(260f, 26f, 150f));
        }

        void Patch(System.Func<Vector3, float> over, string mat)
        {
            float x0 = Mathf.Max(-Half, Peak.x - 36f), z0 = Mathf.Max(-Half, Peak.z - 36f);
            // On the same corners as the grass, or the two would cut through each other.
            x0 = -Half + Mathf.Floor((x0 + Half) / 2.3f) * 2.3f; z0 = -Half + Mathf.Floor((z0 + Half) / 2.3f) * 2.3f;
            Land((x, z) => High(x, z) + Mathf.Clamp(over(V(x, 0, z)), -0.6f, mat == "Snow" ? 0.12f : 0.06f), x0, Mathf.Min(Half, x0 + 71.3f), z0, Mathf.Min(Half, z0 + 71.3f), 2.3f, mat);
        }

        void Add(Growth what, string model, Vector3 at, float size, float yaw)
        {
            var n = new Node { Id = Nodes.Count, What = what, Model = model, At = at, Size = size, Yaw = yaw };
            bool tree = what == Growth.Tree || what == Growth.SkyTree;
            var go = Prop(model, at, yaw, !tree && what != Growth.Bush, Dynamic);
            go.transform.localScale = Vector3.one * size;
            if (tree)
            {
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = 0.24f; c.height = 4.4f; c.center = V(0, 2.0f, 0);
                go.layer = Layers.World;
            }
            else if (what != Growth.Heart) Small(go);
            n.Go = go.transform;
            Nodes.Add(n);
        }

        bool Free(Vector3 p, float far) { foreach (var n in Nodes) if ((n.At - p).sqrMagnitude < far * far) return false; return true; }

        void Grow()
        {
            var want = new Dictionary<Growth, int> { { Growth.Tree, 140 }, { Growth.Rock, 26 }, { Growth.Coal, 16 }, { Growth.Iron, 16 }, { Growth.Gold, 9 }, { Growth.Bush, 20 } };
            Vector3 g = Quaternion.Euler(0, GateYaw, 0) * Vector3.forward;
            for (int i = 0; i < 6000; i++)
            {
                float x = R(-82f, 82f), z = R(-82f, 82f), d = new Vector2(x, z).magnitude;
                if (d < 9f || (V(x, 0, z) - V(Gate.x, 0, Gate.z)).magnitude < 6.5f || (V(x, 0, z) - V(Gate.x, 0, Gate.z) - g * 6f).magnitude < 5f) continue;
                float h = High(x, z);
                if (h < 0.45f) continue;
                float steep = Mathf.Max(Mathf.Abs(High(x + 1f, z) - High(x - 1f, z)), Mathf.Abs(High(x, z + 1f) - High(x, z - 1f))) * 0.5f;
                var p = V(x, h - 0.05f - steep * 0.35f, z);
                float yaw = R(0f, 360f), wood = Mathf.PerlinNoise(x * 0.035f + _b, z * 0.035f + _a);
                Growth k;
                float dice = R(0f, 1f);
                if (h > 7.5f && dice < 0.16f) k = Growth.Gold;
                else if (h > 4.2f && dice < 0.34f) k = dice < 0.25f ? Growth.Iron : Growth.Coal;
                else if (dice < 0.42f) k = Growth.Rock;
                else if (dice < 0.50f) k = d < 40f ? Growth.Coal : Growth.Iron;
                else if (dice < 0.58f) k = Growth.Bush;
                else k = Growth.Tree;
                // The first things you need are never far.
                if (k == Growth.Tree && wood < 0.40f && d > 22f || want[k] <= 0 || steep > 0.75f || !Free(p, k == Growth.Tree ? 3.1f : 3.6f)) continue;
                want[k]--;
                if (k == Growth.Tree)
                {
                    string m = h > 13f ? "SnowPine" : h < 1.5f ? "Palm" : dice > 0.96f ? "DeadTree" : "Tree";
                    Add(k, m, p, m == "Tree" ? R(1.15f, 1.9f) : R(0.8f, 1.3f), yaw);
                }
                else Add(k, k == Growth.Rock ? "Boulder" : k == Growth.Bush ? "BerryBush" : "Ore" + k, p, k == Growth.Rock ? R(0.55f, 0.85f) : R(0.9f, 1.2f), yaw);
            }
        }

        /// <summary>What grows between it all and never gets in your way.</summary>
        void Green()
        {
            for (int i = 0, n = 0; i < 900 && n < 150; i++)
            {
                float x = R(-78f, 78f), z = R(-78f, 78f), h = High(x, z);
                if (h < 0.7f || h > 11f || new Vector2(x, z).magnitude < 6f || (V(x, 0, z) - V(Gate.x, 0, Gate.z)).magnitude < 5f) continue;
                float wood = Mathf.PerlinNoise(x * 0.035f + _b, z * 0.035f + _a);
                var go = Prop(wood > 0.5f ? "Fern" : n % 3 == 0 ? "Bush" : "Fern", V(x, h - 0.06f, z), R(0, 360f), false);
                go.transform.localScale = Vector3.one * R(0.5f, 1.1f);
                Small(go);
                n++;
            }
        }

        /// <summary>The Aether: rocks in a row with stepping stones between them, and trees that shine.</summary>
        void Sky_()
        {
            float turn = R(-0.35f, 0.35f);
            Vector3 at = Up;
            float size = 3.1f;
            for (int i = 0; i < 7; i++)
            {
                bool last = i == 6;
                float now = i == 0 ? 3.1f : last ? 6.6f : R(1.9f, 2.9f);
                if (i > 0)
                {
                    float gap = 5.4f, far = size * 2.75f + now * 2.75f + gap;
                    turn = Mathf.Clamp(turn + R(-0.8f, 0.8f), -0.95f, 0.95f);
                    Vector3 way = V(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                    float up = R(-0.9f, 1.3f);
                    Vector3 edge = at + way * size * 2.75f;
                    // Two little ones to leap on, and planks for those who'd rather walk
                    Quaternion q = Quaternion.LookRotation(way);
                    var a = edge - way * 0.9f; var b = edge + way * (gap + 0.9f) + Vector3.up * up;
                    Rocky(Vector3.Lerp(a, b, 0.5f) + q * V(R(2.2f, 2.9f), R(-0.3f, 0.5f), 0), 0.62f, R(0, 360f));
                    Bridge(a, b);
                    at = at + way * far + Vector3.up * up;
                }
                Rocky(at, now, R(0, 360f));
                size = now;
                if (i == 0) continue;
                if (last) { Heart = at; Add(Growth.Heart, "OreStar", at + V(0, -0.1f, 0), 2.3f, 30f); }
                int many = last ? 9 : 4;
                for (int k = 0, tries = 0; k < many && tries < 60; tries++)
                {
                    float w = R(0f, 6.283f), d = R(0.35f, last ? 0.84f : 0.72f) * now * 2.75f;
                    var p = at + V(Mathf.Cos(w) * d, -0.06f, Mathf.Sin(w) * d);
                    if (!Free(p, last ? 5f : 2.6f)) continue;
                    var what = last ? (k % 2 == 0 ? Growth.StarOre : Growth.SkyTree) : k == 0 || i > 1 && k == 1 ? Growth.AetherOre : i >= 3 && k == 2 ? Growth.StarOre : Growth.SkyTree;
                    Add(what, what == Growth.SkyTree ? "AetherTree" : what == Growth.AetherOre ? "OreAether" : "OreStar", p, what == Growth.SkyTree ? R(0.6f, 0.95f) : R(0.95f, 1.25f), R(0, 360f));
                    k++;
                }
            }
            // And a few nobody can reach
            for (int i = 0; i < 9; i++) Rocky(Up + V(R(-40f, 190f), R(-34f, 30f), (i % 2 == 0 ? 1f : -1f) * R(62f, 110f)), R(1.2f, 4.2f), R(0, 360f));
            FarGate = Up;
            var first = (Rocks[2].At - Rocks[0].At); // 0 the first, 1 a stepping stone, 2 the next
            FarYaw = Quaternion.LookRotation(V(first.x, 0, first.z)).eulerAngles.y;
            FarGate = Up - Quaternion.Euler(0, FarYaw, 0) * Vector3.forward * 3.5f;
            Prop("AetherGate", FarGate, FarYaw);
            Lamp(FarGate + V(0, 2.4f, 0), new Color(0.6f, 0.5f, 1f), 12f, 1.6f); Lamp(Heart + V(0, 3.4f, 0), new Color(1f, 0.85f, 0.5f), 18f, 2f);
        }

        void Rocky(Vector3 at, float size, float yaw)
        {
            Prop("SkyRock", at, yaw).transform.localScale = Vector3.one * size;
            Rocks.Add(new Rock { At = at, Size = size });
        }

        /// <summary>Ropes and planks: the planks are the model you build floors with.</summary>
        void Bridge(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            int n = Mathf.CeilToInt(d.magnitude / 1.9f);
            var q = Quaternion.LookRotation(d);
            for (int i = 0; i < n; i++)
            {
                var go = Prop("BuildFloor", Vector3.Lerp(a, b, (i + 0.5f) / n) + V(0, -0.16f, 0), 0, false);
                go.transform.localRotation = q * Quaternion.Euler(0, 90f, 0);
                go.transform.localScale = V(d.magnitude / n / 2f, 1f, 0.8f);
            }
            var c = new GameObject("Bridge") { layer = Layers.World };
            c.transform.SetParent(Geo, false);
            c.transform.localPosition = (a + b) * 0.5f + V(0, -0.08f, 0);
            c.transform.localRotation = q;
            c.AddComponent<BoxCollider>().size = V(1.6f, 0.16f, d.magnitude);
        }

        void Day()
        {
            Sky = new Color(0.34f, 0.62f, 0.93f); Horizon = new Color(0.80f, 0.90f, 0.96f);
            Ambient = new Color(0.62f, 0.67f, 0.72f); SunColor = new Color(1f, 0.95f, 0.84f); SunIntensity = 1.15f; SunAngles = V(44f, 35f, 0);
            Fog = true; FogColor = new Color(0.72f, 0.85f, 0.95f); FogStart = 45f; FogEnd = 150f; Stars = 0f;
        }
        void Above()
        {
            Sky = new Color(0.16f, 0.09f, 0.36f); Horizon = new Color(0.92f, 0.52f, 0.78f);
            Ambient = new Color(0.60f, 0.52f, 0.82f); SunColor = new Color(1f, 0.78f, 0.92f); SunIntensity = 0.9f; SunAngles = V(26f, 250f, 0);
            Fog = true; FogColor = new Color(0.62f, 0.38f, 0.72f); FogStart = 40f; FogEnd = 190f; Stars = 1f;
        }

        /// <summary>Which sky you see depends on which side of the gate you're on.</summary>
        void LateUpdate()
        {
            var g = Game.Instance;
            if (g == null || g.Player == null || g.Map != this) return;
            bool above = InAether(g.Player.HeadPosition);
            if (above == _above) return;
            _above = above;
            if (above) Above(); else Day();
            g.ApplyMood();
        }

        void OnDestroy() { if (Now == this) Now = null; }
    }
}
