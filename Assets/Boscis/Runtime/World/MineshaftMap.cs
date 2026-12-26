using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The Mineshaft: a shaft you can't see the top of, with wooden rings round it and an old lift tower in the middle.
    /// Tunnels lead to five caverns on four heights (bunkhouse, station, crystal lake, gold chamber), and every one of them has two ways out.
    /// </summary>
    public class MineshaftMap : GameMap
    {
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        const float Bottom = -6f, Low = 0f, High = 5f;
        static readonly Vector3[] Track = { V(37f, 0, 9f), V(33.4f, 0, 5.4f), V(28f, 0, 3.4f), V(20f, 0, 1.6f), V(12.4f, 0, 0.4f) };
        static readonly Vector3[] Lanterns =
        {
            V(6.4f, -2.6f, -8f), V(-8f, -2.6f, 7.4f), V(12.6f, 2.7f, 5.6f), V(-10f, 2.9f, -8.6f), V(-12.4f, 7.6f, 3.6f), V(1.4f, 7.8f, -12f), V(-19.6f, 7.4f, -1.8f), V(-31f, 8f, -3f), V(20.4f, 2.5f, 2f), V(31f, 3.6f, 7f),
            V(2.8f, -3.6f, -20f), V(-6f, -5.8f, 21f), V(-10f, -7f, 33f), V(30.4f, 0.4f, -15f), V(-36.6f, 4.8f, 12f), V(24f, -1.4f, 24f),
        };
        static readonly Vector3[] Gems = { V(-4f, -6f, -37f), V(0f, -6f, -40f), V(12f, -6f, -30.4f), V(12.6f, -6f, -38f), V(-3f, -6f, -30f), V(-16.4f, -10f, 36f), V(-3.6f, -10f, 38f), V(37f, 0, -1.6f) };
        static readonly Vector4[] Ore =
        {
            new Vector4(-9f, -6, -6f, 0.4f), new Vector4(9.4f, -6, -6.6f, 0.4f), new Vector4(-10.4f, -6, 2f, 0.4f), new Vector4(3f, -6, 11f, 0.5f), new Vector4(10.6f, -6, 5f, 0.4f),
            new Vector4(-38f, 5, -6f, 0.6f), new Vector4(-29f, 5, -10f, 0.6f), new Vector4(-34f, 5, 1.6f, 0.6f), new Vector4(26f, 0, 11f, 0.6f), new Vector4(36.6f, 0, 2f, 0.6f), new Vector4(28f, 0, -3.4f, 0.6f),
            new Vector4(-3.6f, -6, -34f, 0.9f), new Vector4(4f, -6, -28f, 0.8f), new Vector4(4.6f, -6, -41f, 0.9f), new Vector4(-14f, -10, 30f, 1f), new Vector4(-16.6f, -10, 32.6f, 1f), new Vector4(-9f, -10, 39.4f, 1f), new Vector4(-4.4f, -10, 31f, 1f),
        };

        static CaveMesh Plan()
        {
            var c = new CaveMesh();
            c.Room(V(0, Bottom, 0), 15f, 15f, 19f);
            c.Room(V(-32f, High, -4f), 9.5f, 8.5f, 6.5f);       // bunkhouse
            c.Room(V(31f, Low, 4f), 10f, 11f, 7f);              // station
            c.Room(V(4f, Bottom, -34f), 11f, 9.5f, 9f);         // crystals
            c.Room(V(8.4f, Bottom - 1.2f, -35f), 4.6f, 3.8f, 3f);
            c.Room(V(-10f, -10f, 34f), 9f, 8f, 6.6f);           // gold
            c.Tunnel(2.1f, 3.4f, V(-11f, High, 0), V(-20f, High, -2f), V(-27f, High, -4f));
            c.Tunnel(2.2f, 3.4f, V(11f, Low, 0), V(20f, Low, 1.6f), V(26f, Low, 3f));
            c.Tunnel(2.1f, 3.5f, V(1f, Bottom, -10f), V(3f, Bottom, -22f), V(4f, Bottom, -30f));
            c.Tunnel(2.0f, 3.3f, V(-3f, Bottom, 10f), V(-6f, -8.2f, 21f), V(-9f, -10f, 29f));
            c.Tunnel(2.1f, 3.3f, V(-34f, High, 1f), V(-37f, 2f, 13f), V(-31f, -4f, 23f), V(-20f, -9f, 31f), V(-13f, -10f, 33.4f));
            c.Tunnel(2f, 3.2f, V(31f, Low, -4f), V(30f, -2f, -17f), V(21f, -5f, -27f), V(10f, Bottom, -31.6f));
            c.Tunnel(2f, 3.2f, V(29f, Low, 12f), V(24f, -4f, 25f), V(9f, -9f, 34f), V(-4f, -10f, 35f));
            c.Tunnel(1.6f, 2.4f, V(-30f, High, -8.4f), V(-24f, 1f, -23f), V(-12f, -4f, -31f), V(-2f, Bottom, -33.6f));
            c.Pillar(24.6f, 7f, 0.8f).Pillar(-37f, -1.4f, 0.7f, High).Pillar(-1.6f, -36f, 0.8f, Bottom).Pillar(-12.4f, 36.4f, 0.8f, -10f);
            var rng = new System.Random(31);
            System.Func<float, float, float> r = (a, b) => a + (float)rng.NextDouble() * (b - a);
            foreach (var room in new[] { new Vector4(31f, 0, 4f, 9f), new Vector4(4f, -6f, -34f, 9f), new Vector4(-10f, -10f, 34f, 7.6f), new Vector4(-32f, 5f, -4f, 8f), new Vector4(0, 3f, 0, 9f) })
                for (int i = 0; i < 12; i++) { float a = r(0, 6.28f), k = r(0.2f, 0.95f); c.Spike(room.x + Mathf.Cos(a) * room.w * k, room.z + Mathf.Sin(a) * room.w * k, r(0.6f, 2f), room.y + 1.2f); }
            var warm = new Color(1f, 0.68f, 0.36f);
            foreach (var l in Lanterns) c.Light(l, warm, 11f);
            foreach (var k in Gems) c.Light(k + Vector3.up * 0.7f, new Color(0.3f, 0.8f, 1f) * 0.8f, 6.5f);
            c.Light(V(8.4f, -5.6f, -35f), new Color(0.15f, 0.55f, 0.95f) * 0.8f, 8f);
            c.Light(V(-10f, -8.8f, 37f), new Color(1f, 0.78f, 0.28f) * 0.6f, 7f);
            c.Light(V(0, 11f, 0), new Color(0.75f, 0.85f, 1f) * 0.8f, 14f); // a bit of moon from the top
            return c;
        }

        protected override void BuildGeometry()
        {
            Id = "mineshaft";
            Indoors = true;
            AllowPickaxe = true;
            Sky = new Color(0.02f, 0.017f, 0.015f);
            Ambient = new Color(0.3f, 0.27f, 0.26f);
            SunIntensity = 0f;
            Clouds = 0f;
            Fog = true;
            FogColor = new Color(0.03f, 0.025f, 0.024f);
            FogStart = 12f;
            FogEnd = 60f;
            FallY = -30f;
            Centre = V(0, Low, 0);

            var cave = Plan();
            cave.Build(Geo, V(-45.4f, -12.2f, -47f), V(44.6f, 14.8f, 46f), 0.9f, "CaveWall", "CaveGround");
            foreach (var l in Lanterns) Lantern(cave, l);
            var rng = new System.Random(8);
            foreach (var g in Gems) Crystals(g, rng);
            Make.Shape(PrimitiveType.Cylinder, Geo, "Pool", V(8.4f, Bottom - 0.16f, -35f), V(8.6f, 0.01f, 7f), "Water");

            Rings();
            Tower();

            // The caverns
            Rails(Track);
            Timber(V(17f, 0, 1.1f), 80f, 1.8f, 2.9f);
            Timber(V(23.4f, 0, 2.3f), 78f, 1.8f, 2.9f);
            Timber(V(-16f, High, -1f), 78f, 1.7f, 2.9f);
            Timber(V(-23f, High, -2.9f), 75f, 1.7f, 2.9f);
            Timber(V(2f, Bottom, -16f), 10f, 1.7f, 3f);
            Timber(V(3.2f, Bottom, -24f), 6f, 1.7f, 3f);
            Timber(V(-4.6f, -7.2f, 16f), -15f, 1.6f, 2.8f);
            Timber(V(30.4f, -1.2f, -12f), 4f, 1.4f, 2.6f);
            Timber(V(26.8f, -1.7f, 18f), -20f, 1.4f, 2.6f);
            Timber(V(-35.8f, 3.2f, 8f), -14f, 1.4f, 2.6f);
            // Station: a platform to wait on, boxes to send.
            Box("Dock", V(29f, 0, 7.4f), V(35f, 0.7f, 11.6f), "Plank");
            Ramp(V(26f, 0, 9.5f), V(29.1f, 0.7f, 9.5f), 3f, "Plank");
            Prop("Crate", V(33.6f, 0.7f, 10.6f), 12); Prop("Crate", V(33f, 0.7f, 9.7f), 40); Prop("Crate", V(33.5f, 1.2f, 10.3f), 66); Prop("Barrel", V(30f, 0.7f, 11f), 0);
            Sign("STATION", V(32f, 2.6f, 11.4f), 180f, 0.5f, new Color(1f, 0.75f, 0.35f));
            Box("SignPlank", V(30.2f, 2.2f, 11.45f), V(33.8f, 3f, 11.55f), "Plank", false);
            foreach (float x in new[] { 30.4f, 33.6f }) Box("SignPost", V(x - 0.08f, 0.7f, 11.5f), V(x + 0.08f, 3f, 11.65f), "Wood", false);
            // Bunkhouse
            for (int i = 0; i < 3; i++)
            {
                Vector3 b = V(-37.4f + i * 3f, High, -9.2f + (i == 1 ? -0.6f : 0f));
                foreach (float y in new[] { 0.35f, 1.35f }) { Box("Bunk", b + V(-0.55f, y, -1f), b + V(0.55f, y + 0.1f, 1f), "Plank"); Deco("Blanket", b + V(0, y + 0.13f, 0.15f), V(0.95f, 0.08f, 1.6f), (i + (int)y) % 2 == 0 ? "Olive" : "Banner"); Deco("Pillow", b + V(0, y + 0.16f, -0.8f), V(0.6f, 0.12f, 0.32f), "Belly"); }
                foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Deco("BunkPost", b + V(sx * 0.55f, 0.95f, sz), V(0.09f, 1.9f, 0.09f), "Wood");
            }
            Prop("Table", V(-31f, High, -1.4f), 10); Prop("Barrel", V(-27.6f, High, 0.4f), 0); Prop("Crate", V(-32.6f, High, -1f), 25);

            var warm = new Color(1f, 0.72f, 0.4f);
            Lamp(V(0, -2.4f, 0), warm, 15f, 1.4f);
            Lamp(V(0, 7.6f, 0), new Color(1f, 0.8f, 0.55f), 16f, 1.6f);
            Lamp(V(12f, 2.4f, 4f), warm, 10f, 1.3f);
            Lamp(V(-32f, High + 3f, -4f), warm, 12f, 1.4f);
            Lamp(V(31f, 3.4f, 6f), warm, 13f, 1.4f);
            Lamp(V(4f, -3f, -34f), new Color(0.45f, 0.8f, 1f), 13f, 1.4f);
            Lamp(V(-10f, -7.2f, 34f), new Color(1f, 0.8f, 0.4f), 11f, 1.3f);

            Spawn = new Pose(V(4f, Bottom, -6f), Quaternion.identity);
            RunnerSpawns.AddRange(new[]
            {
                V(-6f, Bottom, -7f), V(7f, Bottom, 3f), V(-7f, Bottom, 5f), V(1f, Bottom, 8f), V(11.5f, Low, 3f), V(-11.5f, Low, -2f), V(-2f, Low, 11.5f), V(-11.4f, High, 2f), V(-31f, High, -5f), V(29f, Low, 1f),
                V(3f, Bottom, -31f), V(-9f, -10f, 33f), V(1.9f, High, 1.9f),
            });
            MonsterSpawns.AddRange(new[] { V(-10f, -10f, 35f), V(1f, Bottom, -36f), V(33f, Low, 6f) });
            HillSpots.AddRange(new[] { V(1.9f, High, -1.9f), V(-32f, High, -4f), V(30f, Low, 2f), V(1f, Bottom, -33f), V(-9f, -10f, 34f), V(-1f, Bottom, -7f) });
            ItemSpots.AddRange(new[] { V(-34.4f, High + 0.2f, -5f), V(32f, 0.8f, 9f), V(-1f, Bottom + 0.2f, -39f), V(-13f, -9.8f, 38f), V(-3f, Low + 0.1f, 12f), V(-11f, High + 0.1f, -4f), V(30f, -1.8f, -17f), V(-31f, -3.8f, 23f), V(-9f, Bottom + 0.2f, 0f) });
        }

        /// <summary>Two rings of planks round the shaft. Piece i lies at i x 45 degrees, clockwise from north.</summary>
        void Rings()
        {
            const float Mid = 12f, Wide = 5f, Long = 11.8f;
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0, i * 45f, 0);
                foreach (float y in new[] { Low, High })
                {
                    if (y == Low ? i == 1 : i < 4) continue;
                    float top = y - (i % 2) * 0.015f;
                    BoxAt("Ring", q * V(0, 0, Mid) + Vector3.up * (top - 0.1f), V(Long, 0.2f, Wide), i * 45f, "Plank");
                    BoxAt("RingBeam", q * V(0, 0, Mid - 2.3f) + Vector3.up * (top - 0.34f), V(8.2f, 0.28f, 0.28f), i * 45f, "Wood", false);
                    // Posts down to the floor, and a railing with a hole where the bridge starts.
                    var corner = Quaternion.Euler(0, i * 45f + 22.5f, 0) * V(0, 0, 10.3f);
                    float foot = y == Low ? Bottom - 0.4f : Low;
                    BoxAt("Post", corner + Vector3.up * ((foot + top) * 0.5f - 0.1f), V(0.3f, top - foot, 0.3f), i * 45f, "Wood", false);
                    bool bridge = y == Low ? i == 2 : i == 6;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float w = bridge ? 2.6f : 4f;
                        BoxAt("Railing", q * V(s * (bridge ? 2.7f : 2f), 0, Mid - 2.42f) + Vector3.up * (top + 0.85f), V(w, 0.1f, 0.1f), i * 45f, "Wood", false);
                        BoxAt("RailPost", q * V(s * 3.9f, 0, Mid - 2.42f) + Vector3.up * (top + 0.42f), V(0.1f, 0.85f, 0.1f), i * 45f, "Wood", false);
                        BoxAt("RailPost", q * V(s * 1.45f, 0, Mid - 2.42f) + Vector3.up * (top + 0.42f), V(0.1f, 0.85f, 0.1f), i * 45f, "Wood", false);
                    }
                }
            }
            // Up from the bottom where the low ring has its gap, and on to the high one along the rock.
            var ne = Quaternion.Euler(0, 45f, 0);
            Ramp(ne * V(-7.4f, 0, Mid - 0.6f) + Vector3.up * Bottom, ne * V(4.4f, 0, Mid - 0.6f) + Vector3.up * Low, 3f, "Plank");
            var se = Quaternion.Euler(0, 135f, 0);
            Ramp(se * V(-6f, 0, Mid + 0.4f) + Vector3.up * Low, se * V(3.4f, 0, Mid + 0.4f) + Vector3.up * High, 2.3f, "Plank");
            BoxAt("Ring", se * V(5f, 0, Mid) + Vector3.up * (High - 0.112f), V(3.4f, 0.2f, 3.2f), 135f, "Plank");
            // Planks from the rings into the tunnels, over the crack along the rock.
            Ramp(V(13.4f, Low + 0.012f, 0.42f), V(18.2f, Low + 0.03f, 1.28f), 3.2f, "Plank", 0.12f);
            Ramp(V(-13f, High + 0.012f, -0.44f), V(-18f, High + 0.03f, -1.55f), 3f, "Plank", 0.12f);
            ClimbPaths.Add(new[] { V(-3.6f, Bottom, -3f), V(-2.4f, -3f, -2.4f), V(-2.4f, Low, -2.4f), V(-2.4f, 2.6f, -2.4f), V(-1.4f, High + 0.02f, -1.4f) });
        }

        /// <summary>The lift: it hasn't gone anywhere for years.</summary>
        void Tower()
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box("TowerLeg", V(sx * 2.2f - 0.17f, Bottom - 0.4f, sz * 2.2f - 0.17f), V(sx * 2.2f + 0.17f, 10f, sz * 2.2f + 0.17f), "Wood", false);
            foreach (float y in new[] { Low, High })
                foreach (int s in new[] { -1, 1 })
                {
                    // A floor with a hole for the cage.
                    Box("TowerFloor", V(-2.6f, y - 0.2f, s < 0 ? -2.6f : 1.1f), V(2.6f, y, s < 0 ? -1.1f : 2.6f), "Plank");
                    Box("TowerFloor", V(s < 0 ? -2.6f : 1.1f, y - 0.2f, -1.1f), V(s < 0 ? -1.1f : 2.6f, y, 1.1f), "Plank");
                }
            for (float y = Bottom + 1.6f; y < 9.5f; y += 2.6f)
                for (int i = 0; i < 4; i++)
                {
                    // None across the way onto the bridges.
                    if (i == 1 && y > Low && y < Low + 2.4f || i == 3 && y > High && y < High + 2.4f) continue;
                    var b = BoxAt("Brace", Quaternion.Euler(0, i * 90f, 0) * V(0, 0, 2.2f) + Vector3.up * y, V(5f, 0.14f, 0.12f), i * 90f, "Wood", false);
                    b.transform.localRotation = Quaternion.Euler(0, i * 90f, 0) * Quaternion.Euler(0, 0, 24f);
                }
            for (float y = Bottom + 0.6f; y < High - 0.3f; y += 0.7f) Box("Rung", V(-2.95f, y, -2.7f), V(-1.95f, y + 0.12f, -2.45f), "Rail", false);
            Ramp(V(2.5f, Low, 0), V(9.8f, Low, 0), 2f, "Plank", 0.14f);
            Ramp(V(-2.5f, High, 0), V(-9.8f, High, 0), 2f, "Plank", 0.14f);
            // Cage, cable, wheel
            Box("CageFloor", V(-1f, -1.4f, -1f), V(1f, -1.25f, 1f), "Rail");
            Box("CageTop", V(-1f, 1.1f, -1f), V(1f, 1.2f, 1f), "Rail");
            foreach (int sx in new[] { -1, 1 }) for (int k = -2; k <= 2; k++) Box("CageBar", V(sx * 0.97f - 0.03f, -1.25f, k * 0.46f - 0.03f), V(sx * 0.97f + 0.03f, 1.1f, k * 0.46f + 0.03f), "Gunmetal", false);
            Deco("Cable", V(0, 5.4f, 0), V(0.05f, 8.5f, 0.05f), "Gunmetal");
            Box("Crown", V(-2.5f, 9.7f, -0.3f), V(2.5f, 10f, 0.3f), "Wood", false);
            var wheel = Round("Wheel", V(0, 10.5f, 0), 1.1f, 0.18f, "Rail", false);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        }

        protected override void AfterBuild()
        {
            var rng = new System.Random();
            foreach (var o in Ore) OreRock.Spawn(Dynamic, V(o.x, o.y, o.z), Mining.Roll(rng, o.w), o.w, 0);
            MineCart.Spawn(Dynamic, Track);
        }
    }
}
