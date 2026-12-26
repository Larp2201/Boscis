using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The mine under the hill. A hall you could park a plane in, with a path up to a balcony; from there tunnels lead to a crystal
    /// grotto with a lake, an old miners' camp, a gold chamber, and down into the Nest, where nobody hung up any lanterns.
    /// It's dark: bring your flashlight. North (+Z) is the way in, deeper is south.
    /// </summary>
    public static class MineCave
    {
        /// <summary>It ends inside the wall of the lab's corridor (z -23.8 to -23.5): no slot to fall through where rock and floor meet.</summary>
        public static readonly Vector3 Min = new Vector3(-34f, -5.6f, -118.4f), Max = new Vector3(34f, 11.2f, -23.25f);
        public const float Cell = 0.8f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The cart waits in the hall and rolls away round a bend into the dark.</summary>
        public static readonly Vector3[] Rail = { V(-4.6f, 0, -38.5f), V(-6.2f, 0, -42.5f), V(-9.4f, 0, -46.4f), V(-13.4f, 0, -48.8f), V(-18.5f, 0, -49.8f), V(-24f, 0, -50f), V(-32f, 0, -50f) };

        /// <summary>Few and far between, and none at all in the Nest.</summary>
        public static readonly Vector3[] Lanterns =
        {
            V(1.7f, 2.5f, -29.5f), V(-3.4f, 4.4f, -38f), V(8.5f, 4.6f, -50f), V(15.6f, 6.6f, -34.4f), V(-16.5f, 2.3f, -50.4f),
            V(17.2f, 2.2f, -56.4f), V(4.6f, 2.6f, -70.6f), V(-2.6f, 4.4f, -99.5f),
        };
        public static readonly Vector3[] Crystals =
        {
            V(28.6f, 0, -70f), V(26.8f, 0, -77.4f), V(21.4f, 0, -80f), V(15.8f, 0, -76.6f), V(16.6f, 0, -69f), V(-24.8f, -3f, -87.4f), V(-9.8f, 0, -104.6f), V(5.4f, 0, -88.4f),
        };
        public static readonly Vector3 Pool = V(23f, -0.16f, -73.4f);
        /// <summary>Where the thing that lives here sleeps, and where it walks around.</summary>
        public static readonly Vector3 Nest = V(-22f, -3f, -80f);
        public static readonly Vector3[] Walk = { V(-22f, -3f, -80f), V(-4f, 0, -99f), V(0.5f, 0, -80f), V(3.8f, 0, -68f), V(4f, 0, -50f), V(-6f, 0, -48f), V(19f, 0, -66f), V(20f, 0, -77f), V(9f, 0, -84f), V(-15f, -0.8f, -60f) };
        /// <summary>The old camp: where the miners slept, before.</summary>
        public static readonly Vector3 Camp = V(4.6f, 0, -70f);

        /// <summary>Where ore grows, and how deep that counts as (deeper = rarer).</summary>
        public static readonly Vector4[] Ore =
        {
            new Vector4(6.4f, 0, -37.6f, 0f), new Vector4(-8.2f, 0, -38.4f, 0f), new Vector4(11.6f, 0, -46f, 0.1f), new Vector4(-3f, 0, -54.6f, 0.15f), new Vector4(5.8f, 0, -53.2f, 0.2f), new Vector4(-10.6f, 0, -50.6f, 0.2f),
            new Vector4(16.8f, 4.2f, -32.6f, 0.45f), new Vector4(-25f, 0, -51.4f, 0.4f), new Vector4(14.4f, 0, -52.4f, 0.4f), new Vector4(2f, 0, -72.4f, 0.45f), new Vector4(7.6f, 0, -68f, 0.5f),
            new Vector4(18.4f, 0, -66f, 0.8f), new Vector4(26f, 0, -67.8f, 0.9f), new Vector4(26.2f, 0, -80f, 0.95f), new Vector4(17f, 0, -79f, 0.9f), new Vector4(6.4f, 0, -87f, 0.8f),
            new Vector4(-9.6f, 0, -98f, 1f), new Vector4(-6f, 0, -105.4f, 1f), new Vector4(1f, 0, -104.8f, 1f), new Vector4(2.8f, 0, -98.4f, 0.9f),
            new Vector4(-28f, -3f, -79f, 1f), new Vector4(-25f, -3f, -75f, 1f), new Vector4(-17.4f, -3f, -86f, 1f), new Vector4(-22.5f, -3f, -87.6f, 1f),
        };

        public static CaveMesh Plan()
        {
            var c = new CaveMesh { SmoothFromZ = -27.6f };
            // Rooms
            c.Room(V(0, 0, -45.5f), 14f, 12f, 10f);
            c.Room(V(15.4f, 4.2f, -34.6f), 4.4f, 3.7f, 3.7f);
            c.Room(V(22f, 0, -72.5f), 8.2f, 9.4f, 7.6f);
            c.Room(V(23f, -1.1f, -73.4f), 4.4f, 3.8f, 3f);
            c.Room(V(4.6f, 0, -70f), 4.6f, 3.9f, 4.2f);
            c.Room(V(-4f, 0, -100.5f), 9.4f, 7.6f, 7.4f);
            c.Room(V(-22f, -3f, -80f), 8.8f, 9.2f, 7f);
            // The way in, up to the balcony, and its window over the hall.
            c.Tunnel(2.4f, 3.7f, V(0, 0, -20f), V(0, 0, -37f));
            c.Tunnel(1.6f, 2.9f, V(1f, 0, -30.2f), V(5f, 0.4f, -29.4f), V(11.5f, 3.2f, -30.6f), V(15.4f, 4.2f, -34.6f));
            c.Tunnel(1.8f, 2.8f, V(15.4f, 4.2f, -34.6f), V(12.6f, 4.2f, -38.6f), V(10.4f, 4.2f, -41f));
            // Rails, west.
            c.Tunnel(2f, 3.2f, V(-9.4f, 0, -46.4f), V(-13.4f, 0, -48.8f), V(-18.5f, 0, -49.8f), V(-24f, 0, -50f), V(-42f, 0, -50f));
            // East: down to the lake.
            c.Tunnel(2f, 3.3f, V(10.5f, 0, -50f), V(17f, 0, -56.6f), V(20.4f, 0, -65f));
            // South: past the camp to the gold.
            c.Tunnel(2.1f, 3.4f, V(1.5f, 0, -55f), V(3.4f, 0, -66f), V(0.6f, 0, -79f), V(-3f, 0, -94.5f));
            // So low you have to crawl: from the lake to the gold.
            c.Tunnel(1.4f, 2.1f, V(16f, 0, -78f), V(9.4f, 0, -84f), V(5.6f, 0, -89f), V(2f, 0, -96f));
            // Down to the Nest, from both sides.
            c.Tunnel(2.2f, 3.4f, V(-8.6f, 0, -53f), V(-14.6f, -0.8f, -60f), V(-20f, -2.4f, -68f), V(-21.4f, -3f, -73f));
            c.Tunnel(2.1f, 3.2f, V(-9.5f, 0, -99.9f), V(-16.6f, -1.6f, -95f), V(-20.6f, -3f, -86f));
            CaveZone.Links(c); // and further down (DeepCave.cs)
            c.Pillar(5.2f, -44.6f, 1.1f).Pillar(-3.8f, -42.4f, 0.8f).Pillar(-1.6f, -51.4f, 0.7f).Pillar(18.4f, -73.6f, 0.7f).Pillar(-6.4f, -101.6f, 0.7f).Pillar(-18f, -78f, 0.8f, -3f).Pillar(-25.4f, -83.4f, 0.6f, -3f);

            var rng = new System.Random(12);
            System.Func<float, float, float> r = (a, b) => a + (float)rng.NextDouble() * (b - a);
            // Teeth: from the roofs, and up out of the floors along the walls.
            System.Action<float, float, float, float, float, int, int> teeth = (x, y, z, rx, rz, up, down) =>
            {
                for (int i = 0; i < up; i++) { float a = r(0, 6.28f), k = r(0.05f, 0.8f); c.Spike(x + Mathf.Cos(a) * rx * k, z + Mathf.Sin(a) * rz * k, r(0.6f, 2.3f), y + 1.2f); }
                for (int i = 0; i < down; i++) { float a = r(0, 6.28f); c.Spike(x + Mathf.Cos(a) * rx * 0.86f, z + Mathf.Sin(a) * rz * 0.86f, -r(0.4f, 1.3f), y + 1f); }
            };
            teeth(0, 0, -45.5f, 14f, 12f, 22, 9);
            teeth(22f, 0, -72.5f, 8.2f, 9.4f, 14, 5);
            teeth(-4f, 0, -100.5f, 9.4f, 7.6f, 12, 5);
            teeth(-22f, -3f, -80f, 8.8f, 9.2f, 16, 9);
            foreach (var s in new[] { V(3.2f, 0.5f, -62f), V(1.6f, 0.6f, -76f), V(-0.8f, 0.7f, -86f), V(-21f, 0.5f, -49.6f), V(18.6f, 0.6f, -60f), V(-12f, 0.5f, -57.2f) }) c.Spike(s.x, s.z, s.y);

            var warm = new Color(1f, 0.66f, 0.33f);
            foreach (var l in Lanterns) c.Light(l, warm, 9.5f);
            foreach (var k in Crystals) c.Light(k + Vector3.up * 0.7f, new Color(0.3f, 0.8f, 1f) * 0.75f, 6f);
            c.Light(Pool + Vector3.up * 0.4f, new Color(0.15f, 0.55f, 0.95f) * 0.75f, 8.5f);
            c.Light(V(-4f, 1.2f, -104f), new Color(1f, 0.78f, 0.28f) * 0.45f, 6.5f);
            c.Light(V(0, 2f, -22f), new Color(0.75f, 0.85f, 1f), 11f); // daylight from outside
            return c;
        }
    }
}
