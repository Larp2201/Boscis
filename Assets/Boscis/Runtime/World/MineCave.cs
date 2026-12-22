using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>
    /// The mine under the hill: a big hall, a crystal grotto with a pool, a gold chamber, tunnels between them (one so low you have
    /// to crawl), and a path up to a balcony that looks out over the hall. North (+Z) is the way in.
    /// </summary>
    public static class MineCave
    {
        public static readonly Vector3 Min = new Vector3(-16f, -1.5f, -75.2f), Max = new Vector3(16f, 7.6f, -24f);
        public const float Cell = 0.72f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The cart waits in the hall and rolls away round a bend into the dark.</summary>
        public static readonly Vector3[] Rail = { V(-4.6f, 0, -37.5f), V(-5.6f, 0, -41.5f), V(-7.8f, 0, -45.5f), V(-10.3f, 0, -49.5f), V(-11.9f, 0, -54f), V(-12.5f, 0, -59f), V(-12.5f, 0, -72f) };

        public static readonly Vector3[] Lanterns =
        {
            V(1.7f, 2.5f, -29.5f), V(-3.2f, 4.2f, -36.5f), V(5.4f, 4.4f, -45.5f), V(-4.5f, 4.6f, -45f),
            V(11.5f, 5.7f, -31.8f), V(11.7f, 1.75f, -50f), V(0.9f, 2.2f, -54f), V(-11.6f, 2.3f, -52.5f), V(-12.2f, 1.95f, -34.6f), V(-3f, 4.1f, -66.5f),
        };
        public static readonly Vector3[] Crystals = { V(14.2f, 0, -59.5f), V(13.6f, 0, -65.2f), V(8.6f, 0, -66.3f), V(8.2f, 0, -59.4f), V(-13.2f, 0, -34f) };
        public static readonly Vector3 Pool = V(11.3f, -0.12f, -62.3f);

        /// <summary>Where ore grows, and how deep that counts as (deeper = rarer).</summary>
        public static readonly Vector4[] Ore =
        {
            new Vector4(5.2f, 0, -36f, 0f), new Vector4(-7.4f, 0, -36.2f, 0f), new Vector4(8.2f, 0, -41.5f, 0.15f), new Vector4(2.4f, 0, -47.4f, 0.2f), new Vector4(-1.8f, 0, -47f, 0.2f),
            new Vector4(-12.6f, 0, -35.8f, 0.45f), new Vector4(12.8f, 3.4f, -30.6f, 0.45f), new Vector4(12.9f, 0, -53.4f, 0.5f),
            new Vector4(12.6f, 0, -60.3f, 0.9f), new Vector4(7.4f, 0, -61.6f, 0.9f), new Vector4(10.2f, 0, -66.4f, 1f),
            new Vector4(-6.6f, 0, -65f, 1f), new Vector4(-4.2f, 0, -68.8f, 1f), new Vector4(0.6f, 0, -68.6f, 0.9f),
        };

        public static CaveMesh Plan()
        {
            var c = new CaveMesh { SmoothFromZ = -27.6f };
            c.Room(V(0, 0, -41f), 10.5f, 8.8f, 7f);
            c.Room(V(10.6f, 0, -62f), 5f, 5.6f, 4.7f);
            c.Room(V(11.3f, -0.75f, -62.3f), 2.7f, 2.3f, 2.6f);
            c.Room(V(-3f, 0, -66f), 5.8f, 5f, 5.4f);
            c.Room(V(11.6f, 3.4f, -31.8f), 3.4f, 2.8f, 3.1f);
            c.Tunnel(2.4f, 3.7f, V(0, 0, -20f), V(0, 0, -35.5f));
            c.Tunnel(1.55f, 2.8f, V(1f, 0, -30.6f), V(3.4f, 0.1f, -30.4f), V(8.4f, 2.6f, -30.6f), V(11.6f, 3.4f, -31.8f));
            c.Tunnel(1.7f, 2.7f, V(11.6f, 3.4f, -31.8f), V(8.6f, 3.4f, -36f), V(6.4f, 3.4f, -37.8f));
            c.Tunnel(1.8f, 3.1f, V(8.4f, 0, -45f), V(12.4f, 0, -50f), V(11.4f, 0, -58f));
            c.Tunnel(1.15f, 1.75f, V(7.4f, 0, -64f), V(4.2f, 0, -65.4f), V(1.2f, 0, -65.6f));
            c.Tunnel(1.8f, 3.1f, V(0, 0, -47.5f), V(1.4f, 0, -54.5f), V(-1.6f, 0, -62f));
            c.Tunnel(2f, 3.2f, V(-5.8f, 0, -42f), V(-10.3f, 0, -49.5f), V(-12.4f, 0, -57f), V(-12.5f, 0, -80f));
            c.Tunnel(1.9f, 2.9f, V(-7f, 0, -37.5f), V(-12.6f, 0, -34.4f));
            c.Pillar(3.4f, -42.8f, 0.8f).Pillar(-1.7f, -40.2f, 0.6f).Pillar(-1.2f, -66.4f, 0.5f);
            foreach (var s in new[] { V(1.6f, 1.5f, -37.2f), V(2.6f, 0.9f, -38f), V(-2.8f, 1.9f, -43.6f), V(-3.7f, 1f, -44.3f), V(6.6f, 1.6f, -40.4f), V(5.6f, 0.9f, -39.8f), V(0.8f, 1.2f, -45f), V(-6.4f, 1.3f, -38.8f), V(4.4f, 1.1f, -46f),
                                      V(11.8f, 1.2f, -59.6f), V(9.6f, 1f, -64.4f), V(12.9f, 0.9f, -63f), V(10.4f, 0.7f, -61.2f), V(-3.8f, 1.4f, -63.6f), V(-5.4f, 0.9f, -67.4f), V(-0.4f, 1.1f, -64.2f), V(-2.9f, 0.7f, -68.4f),
                                      V(1.6f, 0.5f, -56.6f), V(-0.9f, 0.6f, -59.4f), V(12.4f, 0.5f, -47.6f), V(-9.4f, 0.55f, -47f) }) c.Spike(s.x, s.z, s.y);
            foreach (var s in new[] { V(7.6f, 0.9f, -38.6f), V(8.2f, 0.5f, -39.3f), V(4.7f, 0.7f, -47.6f), V(5.3f, 1.1f, -47.9f), V(-8.2f, 0.6f, -41.6f), V(-3.2f, 0.8f, -47.6f), V(14.3f, 0.7f, -62f), V(8f, 0.6f, -65.2f), V(-7.4f, 0.8f, -67.4f), V(-0.6f, 0.6f, -70f), V(-6.4f, 0.5f, -62.8f) }) c.Spike(s.x, s.z, -s.y);
            var warm = new Color(1f, 0.68f, 0.36f);
            foreach (var l in Lanterns) c.Light(l, warm, 10.5f);
            foreach (var k in Crystals) c.Light(k + Vector3.up * 0.7f, new Color(0.35f, 0.85f, 1f) * 0.8f, 6.5f);
            c.Light(Pool + Vector3.up * 0.4f, new Color(0.2f, 0.6f, 0.95f) * 0.8f, 7f);
            c.Light(V(-3f, 1.2f, -68f), new Color(1f, 0.8f, 0.3f) * 0.6f, 6f);
            c.Light(V(0, 2f, -22f), new Color(0.75f, 0.85f, 1f), 11f); // daylight from outside
            return c;
        }
    }
}
