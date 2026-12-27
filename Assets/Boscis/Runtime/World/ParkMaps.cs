using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Splash Mountain it isn't: a water park with four slides you really slide down, a pool, a lazy river and a pirate wreck.</summary>
    public class WaterParkMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        const float Pool = -0.45f;

        protected override void BuildGeometry()
        {
            Id = "waterpark";
            Sky = new Color(0.22f, 0.58f, 0.98f); Horizon = new Color(0.78f, 0.93f, 1f); Below = new Color(0.3f, 0.6f, 0.7f);
            SunAngles = new Vector3(56f, -40f, 0f); SunColor = new Color(1f, 0.97f, 0.88f); Clouds = 0.3f;
            Roam = new Bounds(V(0, 7f, 0), V(94f, 18f, 80f)); RoamDetail = 0.2f; FallY = -9f; WaterFrom = Pool; WaterTo = 13f;
            // The ground is a frame round two pools; the pools are knee-deep
            var m = new Mason(Geo, "Park", Vector3.zero, 0f) { Grime = 0.05f };
            float[] xs = { -48f, -20f, 20f, 48f }, zs = { -41f, -30f, -8f, 41f };
            for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) if (!(i == 1 && k == 1)) m.Box("Sand", xs[i], -2f, zs[k], xs[i + 1], 0f, zs[k + 1]);
            m.Box("PaneBlue", -20f, -2f, -30f, 20f, -1.1f, -8f);
            foreach (int s in new[] { -1, 1 }) { m.Box("White", -20.6f, -0.02f, s < 0 ? -30.6f : -8f, 20.6f, 0.08f, s < 0 ? -30f : -7.4f); m.Box("White", s < 0 ? -20.6f : 20f, -0.02f, -30f, s < 0 ? -20f : 20.6f, 0.08f, -8f); }
            for (int i = 1; i < 6; i++) m.Box("Blue", -20f + i * 6.66f - 0.15f, -1.1f, -30f, -20f + i * 6.66f + 0.15f, -1.09f, -8f, false);
            m.Box("Tile", -14f, -0.01f, 0f, 14f, 0.05f, 30f);
            Tower(m);
            m.Done();
            Box("Water", V(-20f, Pool - 0.05f, -30f), V(20f, Pool, -8f), "Water", false, false);
            Slides();
            Fence(-48, 48, -41, 41, -3, 40);
            Wreck();
            Beach();
            Spawn = new Pose(V(0, 0.1f, -35f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(-14f + i * 4f, 0.1f, -35.5f));
            RunnerSpawns.Add(V(-34f, 0.1f, 20f)); RunnerSpawns.Add(V(34f, 0.1f, 20f)); RunnerSpawns.Add(V(-34f, 0.1f, -20f)); RunnerSpawns.Add(V(34f, 0.1f, -20f));
            MonsterSpawns.Add(V(0, 0.1f, 36f)); HillSpots.Add(V(0, 0.1f, 4f)); HillSpots.Add(V(0, Top + 0.1f, 14f)); ClimbPaths.Add(new[] { V(5.2f, 0.4f, 12f), V(5.2f, Top + 0.4f, 12f), V(3f, Top + 0.1f, 12f) });
            foreach (Vector3 p in new[] { V(-38f, 0.1f, 0), V(38f, 0.1f, 0), V(0, 0.1f, 34f), V(-30f, 0.1f, 30f), V(30f, 0.1f, 30f), V(0, 0.1f, -4f) }) ItemSpots.Add(p);
            Centre = V(0, 0, -10f);
        }

        const float Top = 12f;
        void Tower(Mason m)
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Beam("Yellow", V(a * 4.4f, 0, 14f + b * 4.4f), V(a * 4.4f, Top + 3.4f, 14f + b * 4.4f), 0.5f);
            foreach (float y in new[] { 4f, 8f, Top }) { m.Box("Plank", -4.6f, y - 0.25f, 9.4f, 1.8f, y, 18.6f); m.Box("Plank", 1.8f, y - 0.25f, 9.4f, 4.6f, y, 13f); foreach (int s in new[] { -1, 1 }) { m.Beam("Red", V(s * 4.4f, y - 3.6f, 9.6f), V(s * 4.4f, y - 0.4f, 18.4f), 0.16f); } }
            // Stairs that go round in the open corner, and a net of rungs outside
            for (int f = 0; f < 3; f++) for (int k = 0; k < 16; k++) m.Box("Blue", 1.8f, f * 4f + k * 0.25f - 0.1f, 13.1f + k * 0.325f, 4.2f, f * 4f + (k + 1) * 0.25f, 13.1f + (k + 1) * 0.325f, true, Mason.Side.None);
            for (int i = 0; i < 30; i++) m.Beam("Orange", V(4.7f, 0.5f + i * 0.4f, 10.4f), V(4.7f, 0.5f + i * 0.4f, 12.8f), 0.12f);
            for (int i = 0; i < 8; i++) { float a = i * 45f; Vector3 p = Quaternion.Euler(0, a, 0) * V(0, 0, 7f), q = Quaternion.Euler(0, a + 45f, 0) * V(0, 0, 7f); Vector3 c = V(0, 0, 14f); m.Tri(i % 2 == 0 ? "Red" : "White", c + p + V(0, Top + 3.3f, 0), c + q + V(0, Top + 3.3f, 0), c + V(0, Top + 7f, 0)); m.Tri(i % 2 == 0 ? "Red" : "White", c + q + V(0, Top + 3.3f, 0), c + p + V(0, Top + 3.3f, 0), c + V(0, Top + 7f, 0)); }
            foreach (int s in new[] { -1, 1 }) m.Beam("White", V(s * 4.4f, Top + 1f, 9.6f + 3f), V(s * 4.4f, Top + 1f, 18.4f), 0.1f);
        }

        void Slides()
        {
            var a = new List<Vector3>(); // the corkscrew
            for (int i = 0; i <= 60; i++) { float t = i / 60f, w = t * Mathf.PI * 5f; a.Add(V(-13f + Mathf.Sin(w + Mathf.PI * 0.5f) * 5.6f * 1f, Mathf.Lerp(Top - 0.6f, 0.4f, t), 12f + Mathf.Cos(w + Mathf.PI * 0.5f) * -5.6f)); }
            a.Insert(0, V(-4.2f, Top - 0.1f, 11.4f)); a.Add(V(-18.4f, 0.1f, 4f)); a.Add(V(-15f, -0.1f, -4f)); a.Add(V(-13f, -0.35f, -9f));
            Chute(Smooth(a), "Blue");
            Chute(Smooth(new List<Vector3> { V(-1.6f, Top - 0.1f, 9.6f), V(-1.6f, Top - 1f, 7f), V(-1.6f, 4f, 1f), V(-1.6f, 0.8f, -3.6f), V(-1.6f, 0f, -7f), V(-1.6f, -0.3f, -9.4f) }), "Red"); // straight down
            Chute(Smooth(new List<Vector3> { V(1.4f, 7.9f, 9.6f), V(2.4f, 6.4f, 6f), V(8f, 5.4f, 5f), V(12f, 4.4f, 9f), V(17f, 3.4f, 9f), V(18.6f, 2.4f, 4f), V(14f, 1.4f, 0f), V(9f, 0.7f, -3f), V(8f, 0f, -7f), V(8f, -0.3f, -9.4f) }), "Yellow");
            var w2 = new List<Vector3>(); for (int i = 0; i <= 9; i++) w2.Add(V(-4.4f - i * 2.8f, 3.9f - i * 0.42f + (i % 2 == 0 ? 0f : 0.16f), 17f + Mathf.Sin(i * 1.1f) * 2.4f)); w2.Add(V(-32f, 0.05f, 18f));
            Chute(Smooth(w2), "Green");
        }

        static List<Vector3> Smooth(List<Vector3> p)
        {
            var r = new List<Vector3>();
            for (int i = 0; i + 1 < p.Count; i++)
            {
                Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Count - 1, i + 2)];
                int n = Mathf.Clamp(Mathf.CeilToInt((c - b).magnitude / 0.9f), 1, 8);
                for (int k = 0; k < n; k++) { float t = k / (float)n, t2 = t * t, t3 = t2 * t; r.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3)); }
            }
            r.Add(p[p.Count - 1]);
            return r;
        }

        /// <summary>Half a pipe along a line of points. It's as slippery as ice.</summary>
        void Chute(List<Vector3> p, string paint)
        {
            var m = new Mason(Geo, "Slide", Vector3.zero, 0f) { Grime = 0f };
            var side = new Vector2[] { new Vector2(-1.15f, 0.95f), new Vector2(-1f, 0.35f), new Vector2(-0.5f, 0.04f), new Vector2(0.5f, 0.04f), new Vector2(1f, 0.35f), new Vector2(1.15f, 0.95f) };
            Vector3[] last = null;
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 way = p[Mathf.Min(p.Count - 1, i + 1)] - p[Mathf.Max(0, i - 1)]; way.y = 0;
                Vector3 r = Vector3.Cross(Vector3.up, way.normalized);
                var now = new Vector3[6];
                for (int k = 0; k < 6; k++) now[k] = p[i] + r * side[k].x + Vector3.up * side[k].y;
                if (last != null) for (int k = 0; k < 5; k++) { m.Quad(k == 2 ? "PaneBlue" : paint, last[k], now[k], now[k + 1], last[k + 1]); Vector3 d = Vector3.down * 0.07f; m.Quad(paint, last[k + 1] + d, now[k + 1] + d, now[k] + d, last[k] + d); }
                last = now;
                if (i % 9 == 4 && p[i].y > 1.2f) { Vector3 foot = p[i]; foot.y = foot.z < -7.4f && foot.z > -30f && Mathf.Abs(foot.x) < 20f ? -1.2f : 0f; Vector3 off = r * 1.25f; m.Beam("White", foot + off, p[i] + off + Vector3.up * 0.5f, 0.16f); m.Beam("White", p[i] + off, p[i] - off * 0.4f + Vector3.down * 0.1f, 0.12f); }
            }
            foreach (var c in m.Done(false).GetComponentsInChildren<Collider>()) c.sharedMaterial = GorillaMover.Ice;
        }

        void Wreck()
        {
            // In the pool: a little ship to play on
            var m = new Mason(Geo, "Ship", V(11f, -1.1f, -20f), 24f) { Grime = 0.3f };
            m.Hexa("Plank", V(-1.4f, 0, -4f), V(1.4f, 0, -4f), V(0.4f, 0, 4.4f), V(-0.4f, 0, 4.4f), V(-2f, 2f, -4.2f), V(2f, 2f, -4.2f), V(0.6f, 2.2f, 5.4f), V(-0.6f, 2.2f, 5.4f)); m.Box("Plank", -1.9f, 2f, -4.2f, 1.9f, 3.4f, -2f); m.Beam("Bark", V(0, 2f, 0.6f), V(0, 8f, 0.6f), 0.3f); m.Beam("Bark", V(-2f, 6.6f, 0.6f), V(2f, 6.6f, 0.6f), 0.18f); m.Hexa("Black", V(-1.8f, 4f, 0.5f), V(1.8f, 4f, 0.5f), V(1.8f, 4f, 0.6f), V(-1.8f, 4f, 0.6f), V(-1.8f, 6.5f, 0.5f), V(1.8f, 6.5f, 0.5f), V(1.8f, 6.5f, 0.6f), V(-1.8f, 6.5f, 0.6f));
            // A mushroom that rains, stepping stones, a diving tower
            m.Done();
            var n = new Mason(Geo, "Toys", V(0, 0, 0), 0f) { Grime = 0f };
            n.Round("White", V(-9f, -1.1f, -20f), 0.3f, 0.3f, 3.6f, 10); n.Round("Red", V(-9f, 2.4f, -20f), 2.6f, 0.4f, 1.1f, 18); for (int i = 0; i < 12; i++) { var p = V(-9f, 0, -20f) + Quaternion.Euler(0, i * 30f, 0) * V(0, 0, 2.4f); n.Beam("Pane", p + V(0, -0.5f, 0), p + V(0, 2.4f, 0), 0.05f, false); }
            string[] c = { "Orange", "Green", "Pink", "Yellow", "Purple" }; for (int i = 0; i < 9; i++) n.Round(c[i % 5], V(-17f + i * 4.2f, -1.2f, -26f + Mathf.Sin(i * 1.3f) * 1.4f), 0.9f, 0.9f, 1.1f, 12);
            foreach (int s in new[] { -1, 1 }) n.Beam("White", V(-21.2f, 0, -16f + s * 1f), V(-21.2f, 6f, -16f + s * 1f), 0.24f); for (int i = 0; i < 14; i++) n.Beam("Blue", V(-21.2f, 0.4f + i * 0.4f, -17f), V(-21.2f, 0.4f + i * 0.4f, -15f), 0.12f); n.Box("White", -22.6f, 5.8f, -17f, -17.4f, 6f, -15f, true, Mason.Side.None);
            n.Done();
        }

        void Beach()
        {
            string[] c = { "Red", "Yellow", "Blue", "Pink", "Green", "Orange" };
            var m = new Mason(Geo, "Parasols", Vector3.zero, 0f) { Grime = 0f };
            for (int i = 0; i < 18; i++) { float x = i < 9 ? -45f + i % 3 * 6f : 27f + i % 3 * 6f, z = -26f + i % 9 / 3 * 9f; m.Beam("White", V(x, 0, z), V(x, 2.4f, z), 0.08f); m.Round(c[i % 6], V(x, 2.1f, z), 1.7f, 0.06f, 0.6f, 12); m.Box("White", x + 0.6f, 0.3f, z - 1f, x + 1.3f, 0.38f, z + 0.9f); m.Hexa("White", V(x + 0.6f, 0.3f, z + 0.9f), V(x + 1.3f, 0.3f, z + 0.9f), V(x + 1.3f, 0.3f, z + 1f), V(x + 0.6f, 0.3f, z + 1f), V(x + 0.6f, 0.95f, z + 1.4f), V(x + 1.3f, 0.95f, z + 1.4f), V(x + 1.3f, 0.95f, z + 1.5f), V(x + 0.6f, 0.95f, z + 1.5f)); }
            // Changing rooms and the snack bar
            for (int i = 0; i < 6; i++) { float x = 26f + i * 2.4f; m.Box(i % 2 == 0 ? "Blue" : "White", x, 0, 36f, x + 0.12f, 2.6f, 38.4f); m.Box(i % 2 == 0 ? "Blue" : "White", x, 0, 38.4f, x + 2.4f, 2.6f, 38.55f); m.Box("Red", x, 2.6f, 35.6f, x + 2.4f, 2.75f, 38.7f); } m.Box("Blue", 40.4f, 0, 36f, 40.52f, 2.6f, 38.4f);
            m.Box("Wood", -40f, 0, 33f, -30f, 1.1f, 33.8f); m.Box("White", -40f, 0, 37.6f, -30f, 3f, 37.8f); foreach (float x in new[] { -40f, -30f }) m.Beam("Yellow", V(x, 0, 33.2f), V(x, 3f, 33.2f), 0.2f); m.Box("Yellow", -40.6f, 3f, 32.4f, -29.4f, 3.2f, 38f);
            m.Done();
            Sign("ICE CREAM\n& CHEWY FISH", V(-35f, 2.4f, 33.15f), 180f, 0.5f, new Color(0.9f, 0.15f, 0.2f)); Sign("SPLASH BANANA", V(0, Top + 1.9f, 9.2f), 180f, 1.4f, new Color(1f, 0.85f, 0.15f)); Sign("NO RUNNING\nNO LEGS ANYWAY", V(-20.9f, 1.6f, -18.2f), 90f, 0.3f, Color.black);
            for (int i = 0; i < 20; i++) { Vector3 p = i < 7 ? V(-45f + i * 14f, 0, -39f) : i < 14 ? V(-46f + (i - 7) * 15f, 0, 39.6f) : V(i % 2 == 0 ? -46f : 46f, 0, -10f + (i - 14) * 6f); if (Mathf.Abs(p.x) > 3f) Prop("Palm", p, i * 57f); }
            Prop("BeachBall", V(-26f, 0.02f, 4f), 0f); Prop("Fountain", V(30f, 0.02f, 12f), 0f); Prop("Vending", V(-28.6f, 0.02f, 37f), 180f); for (int i = 0; i < 4; i++) Prop("Bench", V(-8f + i * 5.4f, 0.05f, 27f), 180f);
        }
    }

    /// <summary>Peel Land: a fair at night with a big wheel, a coaster to climb, dodgems, a ghost house and stalls.</summary>
    public class ThemeParkMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        protected override void BuildGeometry()
        {
            Id = "themepark";
            Sky = new Color(0.07f, 0.06f, 0.2f); Horizon = new Color(0.45f, 0.2f, 0.4f); Below = new Color(0.08f, 0.07f, 0.1f);
            SunAngles = new Vector3(32f, 140f, 0f); SunColor = new Color(0.55f, 0.5f, 0.8f);
            Fog = true; FogColor = new Color(0.2f, 0.12f, 0.26f); FogStart = 40f; FogEnd = 150f;
            Roam = new Bounds(V(0, 6f, 0), V(94f, 16f, 90f)); RoamDetail = 0.2f; FallY = -9f; High = 40f;
            Box("Ground", V(-60, -1f, -56), V(60, -0.02f, 56), "Grass"); Box("Way", V(-5, -0.3f, -44), V(5, 0.03f, 30), "Asphalt"); Box("Square", V(-40, -0.3f, -8), V(40, 0.025f, 8), "Asphalt");
            Fence(-48, 48, -46, 46, -3, 44);
            Gate(); Wheel(V(-28f, 0, 26f)); Coaster(); Dodgems(); Ghosts(); Roundabout(V(0, 0, 18f)); Stalls();
            Spawn = new Pose(V(0, 0.1f, -36f), Quaternion.identity);
            for (int i = 0; i < 8; i++) RunnerSpawns.Add(V(i % 2 * 6f - 3f, 0.1f, -34f + i * 2.4f));
            RunnerSpawns.Add(V(-34f, 0.1f, 0)); RunnerSpawns.Add(V(34f, 0.1f, 0)); RunnerSpawns.Add(V(0, 0.1f, 32f));
            MonsterSpawns.Add(V(30f, 0.1f, -26f)); HillSpots.Add(V(0, 0.1f, -9f)); HillSpots.Add(V(-30f, 0.1f, -26f));
            foreach (Vector3 p in new[] { V(-20f, 0.1f, 4f), V(20f, 0.1f, -4f), V(30f, 0.1f, 28f), V(-28f, 0.1f, 14f), V(28f, 0.1f, -36f), V(-8f, 0.1f, 34f) }) ItemSpots.Add(p);
            Leave(SpawnItem.GoKart, V(-32f, 0.3f, -28f), 40f); Leave(SpawnItem.GoKart, V(-26f, 0.3f, -24f), 200f); Leave(SpawnItem.GoKart, V(-30f, 0.3f, -21f), 120f); Leave(SpawnItem.Horse, V(8f, 0.1f, 30f), 200f);
            Centre = Vector3.zero;
        }

        void Gate()
        {
            var m = new Mason(Geo, "Gate", V(0, 0, -41f), 0f);
            foreach (int s in new[] { -1, 1 }) { m.Round("RoyalRed", V(s * 7f, 0, 0), 1.5f, 1.4f, 6f, 14); m.Round("OldGold", V(s * 7f, 6f, 0), 1.7f, 1.7f, 0.3f, 14); m.Round("White", V(s * 7f, 6.3f, 0), 1.8f, 0.05f, 2.6f, 14); }
            m.Box("RoyalRed", -6f, 4.4f, -0.3f, 6f, 6.2f, 0.3f, true, Mason.Side.None);
            for (int i = 0; i < 24; i++) foreach (float y in new[] { 4.3f, 6.3f }) m.Box(i % 2 == 0 ? "NeonOrange" : "NeonPink", -5.8f + i * 0.5f, y - 0.08f, -0.4f, -5.65f + i * 0.5f, y + 0.08f, -0.25f, false);
            m.Done(); Sign("PEEL LAND", V(0, 5.3f, -41.34f), 180f, 1.5f, new Color(1f, 0.85f, 0.25f)); Sign("NO WAY OUT", V(0, 5.3f, -40.66f), 0f, 1.2f, new Color(1f, 0.85f, 0.25f)); Lamp(V(0, 4f, -38f), new Color(1f, 0.6f, 0.4f), 16f, 1.8f);
        }

        void Wheel(Vector3 at)
        {
            const float R = 11f, Y = 13.4f;
            var m = new Mason(Geo, "WheelLegs", at, 0f);
            foreach (int z in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) m.Beam("White", V(s * 5.5f, 0, z * 1.9f), V(0, Y, z * 1.5f), 0.45f);
            foreach (int z in new[] { -1, 1 }) for (int i = 1; i < 14; i++) { float y = i * 0.9f, w = 5.5f * (1f - y / Y); m.Beam("Blue", V(-w, y, z * (1.9f - 0.4f * y / Y)), V(w, y, z * (1.9f - 0.4f * y / Y)), 0.12f); }
            m.Beam("Gunmetal", V(0, Y, -2f), V(0, Y, 2f), 0.7f); m.Box("Plank", -3f, 0, -4.6f, 3f, 0.5f, -2.4f); m.Done();
            var hub = new GameObject("BigWheel"); hub.transform.SetParent(Dynamic, false); hub.transform.localPosition = at + V(0, Y, 0);
            var sp = hub.AddComponent<BigTurn>(); sp.Axis = Vector3.forward; sp.Speed = 9f; sp.Upright = true;
            string[] c = { "Red", "Yellow", "Blue", "Green", "Pink", "Orange" };
            for (int i = 0; i < 12; i++)
            {
                var q = Quaternion.Euler(0, 0, i * 30f); Vector3 p = q * V(0, R, 0), n = Quaternion.Euler(0, 0, i * 30f + 30f) * V(0, R, 0);
                foreach (int z in new[] { -1, 1 })
                {
                    var spoke = Make.Shape(PrimitiveType.Cube, hub.transform, "Spoke", p * 0.5f + V(0, 0, z * 1f), V(0.14f, R, 0.14f), "White"); spoke.transform.localRotation = q;
                    var rim = Make.Shape(PrimitiveType.Cube, hub.transform, "Rim", (p + n) * 0.5f + V(0, 0, z * 1f), V(0.2f, (n - p).magnitude, 0.2f), i % 2 == 0 ? "NeonPink" : "NeonBlue"); rim.transform.localRotation = Quaternion.Euler(0, 0, i * 30f + 105f);
                }
                var g = new GameObject("Gondola"); g.transform.SetParent(hub.transform, false); g.transform.localPosition = p;
                Make.Shape(PrimitiveType.Cube, g.transform, "Tub", V(0, -1.5f, 0), V(1.6f, 0.8f, 1.5f), c[i % 6]); Make.Shape(PrimitiveType.Cube, g.transform, "Lid", V(0, 0.1f, 0), V(1.8f, 0.14f, 1.7f), c[i % 6]);
                foreach (int s in new[] { -1, 1 }) Make.Shape(PrimitiveType.Cube, g.transform, "Post", V(s * 0.72f, -0.5f, 0), V(0.08f, 1.3f, 0.08f), "White");
            }
            foreach (var col in hub.GetComponentsInChildren<Collider>()) col.enabled = false;
            Lamp(at + V(0, 3f, -5f), new Color(1f, 0.5f, 0.8f), 16f, 1.8f);
        }

        void Coaster()
        {
            // A wooden coaster round the right half: you can run along it
            var m = new Mason(Geo, "Coaster", Vector3.zero, 0f) { Grime = 0.2f };
            Vector3[] k = { V(12f, 1f, 14f), V(12f, 2f, 28f), V(18f, 6f, 39f), V(32f, 12f, 40f), V(42f, 13f, 32f), V(42f, 3f, 20f), V(41f, 8f, 6f), V(42f, 2.4f, -6f), V(38f, 6.4f, -17f), V(28f, 7f, -14f), V(24f, 3f, 0f), V(21f, 5f, 12f), V(16f, 1f, 5f) };
            var p = new List<Vector3>();
            for (int i = 0; i < k.Length; i++) { Vector3 a = k[(i + k.Length - 1) % k.Length], b = k[i], c = k[(i + 1) % k.Length], d = k[(i + 2) % k.Length]; for (int j = 0; j < 9; j++) { float t = j / 9f; p.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t)); } }
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 a = p[i], b = p[(i + 1) % p.Count], w = b - a; w.y = 0; Vector3 r = Vector3.Cross(Vector3.up, w.normalized);
                foreach (int s in new[] { -1, 1 }) m.Beam("Red", a + r * s * 0.6f, b + r * s * 0.6f, 0.16f);
                m.Beam("Plank", a - r * 0.8f + Vector3.down * 0.12f, a + r * 0.8f + Vector3.down * 0.12f, 0.3f, true, 0.1f);
                if (i % 3 == 0) foreach (int s in new[] { -1, 1 }) { m.Beam("White", V(a.x, 0, a.z) + r * s * (0.8f + a.y * 0.12f), a + r * s * 0.7f + Vector3.down * 0.1f, 0.2f); }
                if (i % 3 == 0) for (float y = 2f; y < a.y - 0.6f; y += 2f) m.Beam("White", V(a.x, y, a.z) - r * 1.5f, V(a.x, y, a.z) + r * 1.5f, 0.13f);
            }
            for (int i = 0; i < 3; i++) { Vector3 a = p[1 + i], b = p[2 + i]; var q = Quaternion.LookRotation(b - a); System.Func<float, float, float, Vector3> at = (x, y, z) => a + q * V(x, y, z); m.Hexa(i == 0 ? "Yellow" : "Purple", at(-0.7f, 0.15f, -0.6f), at(0.7f, 0.15f, -0.6f), at(0.7f, 0.15f, 0.6f), at(-0.7f, 0.15f, 0.6f), at(-0.75f, 0.8f, -0.65f), at(0.75f, 0.8f, -0.65f), at(0.75f, 0.8f, 0.65f), at(-0.75f, 0.8f, 0.65f)); }
            m.Box("Plank", 9f, 0, 14f, 11.2f, 0.9f, 24f); m.Stairs("Plank", 9f, 11f, V(0, 0, 12.8f), 1.2f, 0.9f, 4); m.Done();
            Sign("THE PEELER", V(10f, 3.4f, 13.9f), 180f, 0.8f, new Color(1f, 0.4f, 0.3f)); Lamp(V(10f, 3f, 16f), new Color(1f, 0.55f, 0.3f), 13f, 1.7f); Lamp(V(33f, 4f, 24f), new Color(0.6f, 0.5f, 1f), 20f, 1.4f);
        }

        void Dodgems()
        {
            var m = new Mason(Geo, "Dodgems", V(-30f, 0, -26f), 0f) { Grime = 0.05f };
            m.Box("Gunmetal", -10f, -0.3f, -10f, 10f, 0.1f, 10f); foreach (int s in new[] { -1, 1 }) { m.Box("Rubber", -10f, 0, s * 9.8f - 0.25f, 10f, 0.6f, s * 9.8f + 0.25f); m.Box("Rubber", s * 9.8f - 0.25f, 0, s > 0 ? 2f : -10f, s * 9.8f + 0.25f, 0.6f, 10f); foreach (int b in new[] { -1, 1 }) m.Beam("Yellow", V(s * 9.8f, 0, b * 9.8f), V(s * 9.8f, 4.4f, b * 9.8f), 0.4f); }
            m.Box("Purple", -10.6f, 4.4f, -10.6f, 10.6f, 4.8f, 10.6f, true, Mason.Side.None); for (int i = 0; i < 30; i++) foreach (int s in new[] { -1, 1 }) { m.Box(i % 2 == 0 ? "NeonBlue" : "NeonPink", -10.4f + i * 0.72f, 4.5f, s * 10.66f - 0.05f, -10.2f + i * 0.72f, 4.7f, s * 10.66f + 0.05f, false); }
            m.Done(); Sign("DODGEMS", V(-19.3f, 5.6f, -26f), 90f, 1.4f, new Color(0.5f, 0.9f, 1f)); Lamp(V(-30f, 3.6f, -26f), new Color(0.6f, 0.7f, 1f), 16f, 1.9f);
        }

        void Ghosts()
        {
            var m = new Mason(Geo, "GhostHouse", V(28f, 0, -31f), 0f) { Grime = 0.5f };
            // A short maze in the dark: in at the left, out at the right
            string w = "Black"; m.Box("Plank", -10f, -0.3f, -8f, 10f, 0.05f, 8f); m.Box(w, -10f, 0, -8f, 10f, 4f, -7.8f); foreach (int s in new[] { -1, 1 }) m.Box(w, s * 9.9f - 0.1f, 0, -8f, s * 9.9f + 0.1f, 4f, 8f);
            m.Box("Purple", -10f, 0, 7.8f, -8.4f, 4f, 8f); m.Box("Purple", -6.4f, 0, 7.8f, 6.4f, 4f, 8f); m.Box("Purple", 8.4f, 0, 7.8f, 10f, 4f, 8f); foreach (float x in new[] { -8.4f, 6.4f }) m.Box("Purple", x, 2.4f, 7.8f, x + 2f, 4f, 8f);
            float[,] z = { { -6f, -5f, 8f }, { -2.4f, -8f, 5f }, { 1.6f, -5f, 8f }, { 5.6f, -8f, 5f } }; for (int i = 0; i < 4; i++) m.Box(w, z[i, 0] - 0.1f, 0, z[i, 1], z[i, 0] + 0.1f, 4f, z[i, 2]);
            m.Box(w, -10.3f, 4f, -8.3f, 10.3f, 4.3f, 8.3f); m.Gable("Slate", "Purple", -4f, 4f, 2f, 8.4f, 4.3f, 3.4f, 0.4f); foreach (int s in new[] { -1, 1 }) { m.Round("Purple", V(s * 8f, 4.3f, 6f), 1.6f, 1.5f, 3f, 8); m.Round("Slate", V(s * 8f, 7.3f, 6f), 2f, 0.05f, 3f, 8); m.Round("NeonGreen", V(s * 1.6f, 5f, 8.42f), 0.5f, 0.5f, 0.3f, 10, false); }
            m.Done(); Sign("GHOST TRAIN\n(NO TRAIN)", V(28f, 3.1f, -22.88f), 0f, 0.8f, new Color(0.5f, 1f, 0.5f));
            Prop("Skeleton", V(20f, 0.06f, -37.6f), 30f); Prop("Statue", V(27.6f, 0.06f, -24.6f), 200f); Prop("GibbetCage", V(31.6f, 0.06f, -37.4f), 10f); Prop("Mannequin", V(36.6f, 0.06f, -36.4f), 330f); Prop("Skeleton", V(23.4f, 0.06f, -25f), 180f);
            Lamp(V(22.4f, 2f, -36f), new Color(0.4f, 1f, 0.4f), 7f, 1.5f); Lamp(V(29.6f, 2f, -30f), new Color(1f, 0.2f, 0.2f), 8f, 1.6f); Lamp(V(28f, 3f, -20f), new Color(0.5f, 1f, 0.5f), 12f, 1.4f);
        }

        void Roundabout(Vector3 at)
        {
            var m = new Mason(Geo, "RoundaboutBase", at, 0f); m.Round("RoyalRed", V(0, 0, 0), 5.6f, 5.6f, 0.35f, 24); m.Round("OldGold", V(0, 0.35f, 0), 1f, 1f, 4f, 14); m.Round("White", V(0, 4.3f, 0), 6f, 6f, 0.4f, 24); m.Round("RoyalRed", V(0, 4.7f, 0), 6f, 0.2f, 2.2f, 24); for (int i = 0; i < 24; i++) { var p = Quaternion.Euler(0, i * 15f, 0) * V(0, 4.5f, 6.02f); m.Box(i % 2 == 0 ? "NeonOrange" : "LineWhite", p.x - 0.12f, p.y - 0.12f, p.z - 0.12f, p.x + 0.12f, p.y + 0.12f, p.z + 0.12f, false); } m.Done();
            var go = new GameObject("Horses"); go.transform.SetParent(Dynamic, false); go.transform.localPosition = at; go.AddComponent<BigTurn>().Speed = 16f;
            string[] c = { "White", "Brown", "Pink" };
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45f, 0); Vector3 p = q * V(0, 0.7f + i % 2 * 0.35f, 4f); var h = Prop("Horse", p, i * 45f + 90f, false, go.transform); h.transform.localScale = Vector3.one * 0.62f; Make.Shape(PrimitiveType.Cube, go.transform, "Pole", V(p.x, 2.4f, p.z), V(0.09f, 4f, 0.09f), "OldGold"); }
            Lamp(at + V(0, 3.4f, -4.5f), new Color(1f, 0.8f, 0.5f), 13f, 1.9f);
        }

        void Stalls()
        {
            string[] a = { "Red", "Blue", "Green", "Purple", "Orange", "Pink" }, n = { "HOOK A DUCK", "POPCORN", "BANANA SPLIT", "TOFFEE NOSE", "WIN A FISH", "FORTUNES" };
            for (int i = 0; i < 6; i++)
            {
                float x = i % 2 == 0 ? -9f : 9f, z = -30f + i / 2 * 9f, yaw = i % 2 == 0 ? 90f : 270f;
                var m = new Mason(Geo, "Stall", V(x, 0, z), yaw) { Grime = 0.05f };
                m.Box(a[i], -2f, 0, 0.9f, 2f, 1.05f, 1.2f); m.Box("White", -2.1f, 1.05f, 0.7f, 2.1f, 1.13f, 1.4f); m.Box(a[i], -2f, 0, -1.5f, 2f, 2.8f, -1.35f); foreach (int s in new[] { -1, 1 }) { m.Beam("White", V(s * 1.95f, 0, 1.1f), V(s * 1.95f, 2.8f, 1.1f), 0.14f); m.Box(a[i], s * 1.95f - 0.05f, 0, -1.4f, s * 1.95f + 0.05f, 2.8f, 0); }
                for (int k = 0; k < 8; k++) m.Hexa(k % 2 == 0 ? a[i] : "White", V(-2.2f + k * 0.55f, 2.75f, -1.6f), V(-1.65f + k * 0.55f, 2.75f, -1.6f), V(-1.65f + k * 0.55f, 2.5f, 2f), V(-2.2f + k * 0.55f, 2.5f, 2f), V(-2.2f + k * 0.55f, 3.3f, -1.6f), V(-1.65f + k * 0.55f, 3.3f, -1.6f), V(-1.65f + k * 0.55f, 2.62f, 2f), V(-2.2f + k * 0.55f, 2.62f, 2f));
                m.Done(); Sign(n[i], V(x, 0.6f, z) + Quaternion.Euler(0, yaw, 0) * V(0, 0, 1.24f), yaw, 0.42f, Color.white); if (i % 2 == 0) Lamp(V(0, 3f, z), new Color(1f, 0.75f, 0.45f), 13f, 1.7f);
            }
            Prop("PunchStand", V(-14f, 0.03f, 6f), 180f); Prop("WhackBox", V(-17f, 0.03f, 6f), 180f); Prop("ClawBox", V(-20f, 0.03f, 6f), 180f); Prop("HoopCage", V(-23f, 0.03f, 6f), 180f); Lamp(V(-18f, 3f, 3f), new Color(0.6f, 0.9f, 1f), 13f, 1.6f); Prop("Fountain", V(0, 0.03f, 0), 0f); Lamp(V(0, 3f, -3f), new Color(1f, 0.8f, 0.9f), 13f, 1.6f);
            for (int i = 0; i < 10; i++) Prop("LampPost", V(i % 2 == 0 ? -5.6f : 5.6f, 0, -38f + i * 6.4f), i % 2 == 0 ? 90f : 270f); for (int i = 0; i < 6; i++) Prop("Bench", V(-34f + i * 4f, 0.03f, -7f), 0f); for (int i = 0; i < 14; i++) Prop("Tree", V(i % 2 == 0 ? -46f : 46f, 0, -42f + i * 6f), i * 50f);
        }
    }

    /// <summary>Station Peel: a space station with hardly any gravity. Don't drift off.</summary>
    public class StationMap : AirMap
    {
        protected override void BuildGeometry()
        {
            Id = "station";
            Sky = new Color(0.005f, 0.005f, 0.015f); Horizon = new Color(0.01f, 0.015f, 0.03f); Below = new Color(0.005f, 0.005f, 0.015f);
            SunAngles = new Vector3(35f, 50f, 0f); SunColor = new Color(1f, 0.97f, 0.92f);
            Gravity = 0.26f; Roam = new Bounds(V(0, 3f, 0), V(70f, 14f, 70f)); FallY = -16f; High = 26f; PlaneRoom = 20f;
            var m = new Mason(Geo, "Hub", Vector3.zero, 0f) { Grime = 0f };
            m.Round("HullDark", V(0, -0.5f, 0), 8f, 8f, 0.5f, 24); m.Round("White", V(0, 5f, 0), 8.2f, 3f, 1.6f, 24); m.Round("HullDark", V(0, 0, 0), 0.9f, 0.9f, 1.1f, 12); m.Round("NeonBlue", V(0, 1.1f, 0), 1.1f, 1.1f, 0.08f, 16);
            for (int i = 0; i < 24; i++) { bool door = i % 6 == 0 || i % 6 == 5; Vector3 p = Quaternion.Euler(0, i * 15f, 0) * V(0, 0, 7.9f), q = Quaternion.Euler(0, i * 15f + 15f, 0) * V(0, 0, 7.9f), up = Vector3.up; if (door) { m.Hexa("White", p * 0.97f + up * 3.4f, q * 0.97f + up * 3.4f, q + up * 3.4f, p + up * 3.4f, p * 0.97f + up * 5f, q * 0.97f + up * 5f, q + up * 5f, p + up * 5f); continue; } m.Hexa("White", p * 0.97f, q * 0.97f, q, p, p * 0.97f + up * 1.1f, q * 0.97f + up * 1.1f, q + up * 1.1f, p + up * 1.1f); m.Hexa("SeaGlass", p * 0.97f + up * 1.1f, q * 0.97f + up * 1.1f, q + up * 1.1f, p + up * 1.1f, p * 0.97f + up * 3.4f, q * 0.97f + up * 3.4f, q + up * 3.4f, p + up * 3.4f); m.Hexa("White", p * 0.97f + up * 3.4f, q * 0.97f + up * 3.4f, q + up * 3.4f, p + up * 3.4f, p * 0.97f + up * 5f, q * 0.97f + up * 5f, q + up * 5f, p + up * 5f); }
            m.Done(); Lamp(V(0, 4.4f, 0), new Color(0.8f, 0.92f, 1f), 14f, 1.7f);
            string[] stripe = { "NeonBlue", "NeonGreen", "NeonOrange", "NeonPink" }, name = { "CARGO", "GREENHOUSE", "BEDS", "LAB" };
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f; var q = Quaternion.Euler(0, yaw, 0); int arm = i;
                var t = new Mason(Geo, "Arm", Vector3.zero, yaw) { Grime = 0f };
                for (int k = 0; k < 4; k++) { float z = 7.4f + k * 3f; Tube(t, "White", V(0, 1.5f, z), 2f, V(0, 1.5f, z + 3f), 2f, 0.12f, s => k == 1 && (s == 0 || s == 7) ? "SeaGlass" : k == 2 && s > 1 && s < 6 ? "SeaGlass" : "White"); t.Box(stripe[i], -0.9f, 3.22f, z + 0.1f, 0.9f, 3.3f, z + 0.3f, false, Mason.Side.None); }
                t.Box("HullDark", -1.5f, -0.1f, 7.4f, 1.5f, 0.05f, 19.6f);
                // The room at the end: nine by nine, one side glass
                float a = 19.4f, b = 28.4f, h = 4.4f; t.Box("HullDark", -4.5f, -0.4f, a, 4.5f, 0.05f, b); t.Box("White", -4.5f, h, a, 4.5f, h + 0.3f, b); foreach (int s in new[] { -1, 1 }) { t.Box("White", s * 4.4f - 0.1f, 0, a, s * 4.4f + 0.1f, 1f, b); t.Box(i % 2 == 0 ? "White" : "SeaGlass", s * 4.4f - 0.1f, 1f, a, s * 4.4f + 0.1f, 3.4f, b); t.Box("White", s * 4.4f - 0.1f, 3.4f, a, s * 4.4f + 0.1f, h, b); t.Box("White", s < 0 ? -4.5f : 1.3f, 0, a, s < 0 ? -1.3f : 4.5f, h, a + 0.2f); }
                t.Box("White", -1.3f, 2.9f, a, 1.3f, h, a + 0.2f); if (i > 0) t.Box("SeaGlass", -4.5f, 0, b - 0.2f, 4.5f, h, b); else { t.Box("LineYellow", -4.4f, 0.05f, b - 0.5f, 4.4f, 0.07f, b - 0.1f, false); t.Box("HullDark", -3f, -0.4f, b, 3f, 0.05f, b + 7f); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 5; k++) t.Box("NeonOrange", s * 2.8f - 0.08f, 0.05f, b + 0.6f + k * 1.4f, s * 2.8f + 0.08f, 0.16f, b + 0.8f + k * 1.4f, false); }
                // Trusses outside, between the arms: a way round for the brave
                Vector3 c0 = V(4.5f, 0.2f, 23f), c1 = V(23f, 0.2f, 4.5f); foreach (float o in new[] { 0f, 1.1f }) { t.Beam("Zinc", c0 + V(0, o, 0), c1 + V(0, o, 0), 0.2f); t.Beam("Zinc", c0 + V(0.9f, o, 0.9f), c1 + V(0.9f, o, 0.9f), 0.2f); } for (int k = 0; k <= 14; k++) { Vector3 p = Vector3.Lerp(c0, c1, k / 14f); t.Beam("Zinc", p, p + V(0.9f, 0, 0.9f), 0.12f); t.Beam("Zinc", p + V(0, 1.1f, 0), p + V(0.9f, 1.1f, 0.9f), 0.12f); t.Beam("Zinc", p + (k % 2 == 0 ? Vector3.zero : V(0.9f, 0, 0.9f)), p + V(0, 1.1f, 0) + (k % 2 == 0 ? Vector3.zero : V(0.9f, 0, 0.9f)), 0.12f); }
                t.Box("PaneBlue", 14f, 1.4f, 14.6f, 14.1f, 9f, 22f, true, Mason.Side.None); t.Beam("Metal", V(14f, 1.2f, 14.6f), V(14f, 9f, 14.6f), 0.2f); for (int k = 0; k < 5; k++) t.Beam("Metal", V(14.05f, 1.4f + k * 1.9f, 14.6f), V(14.05f, 1.4f + k * 1.9f, 22f), 0.16f);
                t.Done();
                System.Func<float, float, float, Vector3> at = (x, y, z) => q * V(x, y, z);
                Lamp(at(0, 3.7f, 24f), i == 1 ? new Color(0.8f, 1f, 0.75f) : i == 2 ? new Color(1f, 0.8f, 0.6f) : new Color(0.85f, 0.93f, 1f), 12f, 1.6f); Lamp(at(0, 2.9f, 13f), new Color(0.75f, 0.88f, 1f), 9f, 1.1f);
                Sign(name[i], at(0, 3.9f, 7.55f), yaw + 180f, 0.4f, Color.black);
                RunnerSpawns.Add(at(1f, 0.1f, 22f)); RunnerSpawns.Add(at(-1f, 0.1f, 5f)); ItemSpots.Add(at(-2.4f, 0.1f, 25f)); if (i > 0) HillSpots.Add(at(0, 0.1f, 24f));
                for (int k = 0; k < 5; k++) switch (arm) { case 0: Prop(k % 2 == 0 ? "Crate" : "Barrel", at(k < 3 ? -3.4f : 3.4f, 0.05f, 21f + k % 3 * 1.4f), k * 40f); break; case 1: Prop("PlanterBench", at(k % 2 == 0 ? -3.3f : 3.3f, 0.05f, 21.4f + k / 2 * 2.6f), yaw + 90f); Prop(k % 2 == 0 ? "Fern" : "HousePlant", at(k % 2 == 0 ? -3.3f : 3.3f, 0.5f, 21.4f + k / 2 * 2.6f), k * 70f); if (k < 3) Prop("Tree", at(-1.6f + k * 1.6f, 0.05f, 27.2f), k * 50f).transform.localScale = Vector3.one * 0.55f; break; case 2: if (k < 4) Prop("MoonBunk", at(k % 2 == 0 ? -3.5f : 3.5f, 0.05f, 21.4f + k / 2 * 3f), yaw); break; case 3: if (k < 4) Prop(k == 0 ? "Microscope" : k == 1 ? "LabBench" : k == 2 ? "MoonDesk" : "LabIsland", at(k % 2 == 0 ? -2.6f : 2.6f, 0.05f, 21.8f + k / 2 * 3.4f), yaw); break; }
            }
            Prop("SpaceSuit", V(5.4f, 0.02f, 2.4f), 250f); Prop("Rover", V(0, 0.06f, 32f), 160f); Prop("MoonRocket", V(-30f, -4f, 34f), 40f).transform.localRotation = Quaternion.Euler(28f, 40f, 14f);
            NoNav(Make.Shape(PrimitiveType.Sphere, Geo, "Earth", V(-90, -120, 150), Vector3.one * 190f, "Blue")); for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(-60f + i * 9f, i * 47f + 100f, 0) * V(0, 0, 1); NoNav(Make.Shape(PrimitiveType.Sphere, Geo, "Land", V(-90, -120, 150) + d * 74f, Vector3.one * (40f + i % 3 * 10f), "Green")); }
            Stars = 1f;
            Spawn = new Pose(V(0, 0.1f, -4f), Quaternion.identity); MonsterSpawns.Add(V(1.8f, 0.1f, 33f)); HillSpots.Add(V(0, 0.1f, 3f)); RunnerSpawns.Add(V(4f, 0.1f, 4f)); RunnerSpawns.Add(V(-4f, 0.1f, -4f));
            Centre = Vector3.zero;
        }
    }
}
