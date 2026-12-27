using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What's below the mine, one under the other: the Rust Tunnels, the Glow Jungle, the Frozen Deep and the Ember Core. Each is about twice
    /// as big as the mine itself, has its own ores and its own monster. Only the plans are here; <see cref="DeepCaves"/> digs them.
    /// </summary>
    public sealed class CaveZone
    {
        public struct Hall { public Vector3 At; public float X, Z, High; }

        public string Name, Rock, Ground;
        /// <summary>1 = the Rust Tunnels ... 4 = the Ember Core. (0 is the mine.)</summary>
        public int Depth;
        public Vector3 Min, Max;
        public Color Dark, Fog, Glow;
        public float See = 40f, Day = 0.075f;
        public MonsterKind Lives;
        public Vector3 Nest;
        public Vector3[] Walk, Rail;
        /// <summary>The lift stops here; this is what its door looks at.</summary>
        public Vector3 Station, Faces;
        /// <summary>The way in: where the rock changes, and which way you walk through it.</summary>
        public Vector3 Gate;
        public float GateYaw, GateHalf = 1.85f;
        public readonly List<Hall> Halls = new List<Hall>();
        public readonly List<Vector3> Lanterns = new List<Vector3>();
        /// <summary>Where things that glow by themselves grow: x, y, z and how big.</summary>
        public readonly List<Vector4> Lit = new List<Vector4>();
        public CaveMesh Plan;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        void Room(float x, float y, float z, float rx, float rz, float high) { Plan.Room(V(x, y, z), rx, rz, high); Halls.Add(new Hall { At = V(x, y, z), X = rx, Z = rz, High = high }); }
        /// <summary>The tunnels you can walk upright in.</summary>
        public readonly List<Vector3[]> Ways = new List<Vector3[]>();
        void Way(params Vector3[] floor) { Plan.Tunnel(2.1f, 3.4f, floor); Ways.Add(floor); }
        void Crawl(params Vector3[] floor) => Plan.Tunnel(1.4f, 2.2f, floor);
        void Lamp(float x, float y, float z) { Lanterns.Add(V(x, y, z)); }

        /// <summary>The ways down between them. They are in everybody's plan, so that the pieces of rock meet.</summary>
        static readonly Vector3[][] Through =
        {
            new[] { V(-4f, 0, -104f), V(-4.5f, 0, -109f), V(-5f, -2.2f, -116f), V(-6f, -4.2f, -122f), V(-9f, -8f, -133f) },
            new[] { V(14f, -10f, -198f), V(24f, -10.6f, -198f), V(33f, -12f, -198.4f), V(42f, -14.2f, -198.6f), V(50f, -16f, -198f) },
            new[] { V(66f, -19f, -242f), V(57f, -20f, -250f), V(50f, -21.4f, -257f), V(44f, -23f, -264f), V(35f, -25f, -271f), V(24f, -26f, -277f) },
            new[] { V(-20f, -28f, -328f), V(-20.6f, -29.4f, -340f), V(-21.4f, -31.6f, -350f), V(-23f, -35.6f, -362f), V(-24f, -38f, -373f) },
        };

        public static void Links(CaveMesh c)
        {
            foreach (var t in Through) c.Tunnel(2.3f, 3.6f, t);
            // A lamp by every gate, so that you find it.
            var warm = new Color(1f, 0.66f, 0.33f);
            c.Light(V(-3f, 2.2f, -110f), warm, 8f).Light(V(26f, -8.4f, -197f), warm, 9f).Light(V(52f, -18.6f, -253f), new Color(0.4f, 1f, 0.6f), 9f).Light(V(-20f, -27f, -340f), new Color(0.6f, 0.85f, 1f), 9f);
        }

        /// <summary>The lamp by the gate that you can see, too.</summary>
        static readonly Vector3[] GateLamps = { V(-3f, 2.2f, -110f), V(26f, -8.4f, -197f), V(52f, -18.6f, -253f), V(-20f, -27f, -340f) };
        public Vector3 GateLamp => GateLamps[Depth - 1];

        static CaveZone[] _all;
        public static CaveZone[] All { get { if (_all == null) _all = new[] { Rust(), Jungle(), Frozen(), Ember() }; return _all; } }

        /// <summary>Which one this spot is in, or null.</summary>
        public static CaveZone At(Vector3 p)
        {
            if (p.z > -117.2f) return null;
            foreach (var z in All) if (p.x > z.Min.x + 1.2f && p.x < z.Max.x - 1.2f && p.z > z.Min.z + 1.2f && p.z < z.Max.z - 1.2f && p.y < z.Max.y && p.y > z.Min.y) return z;
            return null;
        }

        static CaveZone Rust()
        {
            var z = new CaveZone
            {
                Name = "RUST TUNNELS", Depth = 1, Rock = "RustWall", Ground = "RustGround", Min = V(-80f, -16f, -214f), Max = V(34f, 8f, -116f),
                Dark = new Color(0.06f, 0.045f, 0.04f), Fog = new Color(0.03f, 0.016f, 0.008f), Glow = new Color(1f, 0.62f, 0.3f), Lives = MonsterKind.Gnash,
                Station = V(-3.9f, -8f, -145.2f), Faces = V(-10f, -8f, -140f), Gate = V(-5.1f, -2.6f, -117.2f), GateYaw = 187f,
                Rail = new[] { V(-13f, -8f, -136.5f), V(-18f, -8f, -132f), V(-25f, -8f, -130f), V(-33f, -8f, -130f), V(-40f, -8f, -130f) },
                Nest = V(-16f, -12f, -181f),
                Walk = new[] { V(-16f, -12f, -181f), V(-10f, -8f, -140f), V(-46f, -8f, -150f), V(15f, -8f, -158f), V(-52f, -10f, -186f), V(14f, -10f, -196f), V(3f, -11f, -191f), V(-29f, -8f, -145f) },
                Plan = new CaveMesh(),
            };
            var c = z.Plan;
            c.Dark = z.Dark;
            Links(c);
            z.Room(-10f, -8f, -140f, 12f, 10f, 9f);
            z.Room(-46f, -8f, -150f, 17f, 13f, 12f);
            z.Room(15f, -8f, -158f, 10f, 11f, 7.6f);
            z.Room(-16f, -12f, -181f, 15f, 13f, 15f);
            z.Room(-58f, -10f, -190f, 12f, 11f, 8.4f);
            z.Room(14f, -10f, -198f, 10f, 9f, 8f);
            z.Room(-71f, -8f, -128f, 5f, 5f, 4.2f);
            z.Way(V(-2f, -8f, -140f), V(6f, -8f, -148f), V(12f, -8f, -154f));
            z.Way(V(-20f, -8f, -142f), V(-30f, -8f, -145f), V(-40f, -8f, -148f));
            z.Way(V(-10f, -8f, -147f), V(-12f, -9.6f, -157f), V(-14f, -12f, -170f));
            z.Way(V(-54f, -8f, -160f), V(-59f, -9f, -171f), V(-58f, -10f, -182f));
            z.Way(V(-48f, -10f, -190f), V(-38f, -11f, -187f), V(-27f, -12f, -183f));
            z.Way(V(16f, -8f, -166f), V(19f, -9f, -179f), V(15f, -10f, -191f));
            z.Way(V(-4f, -12f, -184f), V(3f, -11f, -191f), V(8f, -10f, -196f));
            z.Way(V(-13f, -8f, -136.5f), V(-18f, -8f, -132f), V(-25f, -8f, -130f), V(-41f, -8f, -130f));
            z.Crawl(V(-38f, -8f, -159f), V(-29f, -9.8f, -167f), V(-22f, -12f, -174f));
            z.Crawl(V(-60f, -8f, -146f), V(-68f, -8f, -139f), V(-71f, -8f, -131f));
            c.Pillar(-52f, -146f, 0.9f, -8f).Pillar(-38f, -155f, 0.7f, -8f).Pillar(-22f, -187f, 1.2f, -12f).Pillar(-9f, -176f, 0.8f, -12f).Pillar(18f, -154f, 0.6f, -8f).Pillar(-63f, -186f, 0.7f, -10f);
            z.Lamp(-9f, -4.4f, -139f); z.Lamp(-44f, -2.6f, -152f); z.Lamp(16f, -4.6f, -160f); z.Lamp(-57f, -6.2f, -192f); z.Lamp(13f, -6.4f, -197f); z.Lamp(-30f, -5.4f, -145f); z.Lamp(5f, -8.4f, -192f); z.Lamp(-59f, -6.6f, -171f);
            c.Light(V(-14f, -9f, -183f), new Color(0.75f, 0.16f, 0.07f), 13f);
            return z.Finish(51);
        }

        static CaveZone Jungle()
        {
            var z = new CaveZone
            {
                Name = "GLOW JUNGLE", Depth = 2, Rock = "MossWall", Ground = "MossGround", Min = V(31.6f, -27f, -262f), Max = V(146f, 5f, -152f),
                Dark = new Color(0.03f, 0.06f, 0.055f), Fog = new Color(0.008f, 0.04f, 0.036f), Glow = new Color(0.35f, 1f, 0.75f), Lives = MonsterKind.Sporeback, See = 46f, Day = 0.11f,
                Station = V(75f, -16f, -184.5f), Faces = V(68f, -16f, -198f), Gate = V(35f, -12.5f, -198.4f), GateYaw = 90f,
                Rail = new[] { V(56f, -16f, -189f), V(51f, -16f, -182f), V(48f, -16f, -174f), V(47f, -16f, -166f), V(47f, -16f, -159f) },
                Nest = V(124f, -20f, -246f),
                Walk = new[] { V(124f, -20f, -246f), V(70f, -16f, -200f), V(112f, -16f, -178f), V(108f, -18f, -212f), V(74f, -19f, -238f), V(100f, -20f, -250f), V(60f, -16f, -195f), V(84f, -16f, -204f) },
                Plan = new CaveMesh(),
            };
            var c = z.Plan;
            c.Dark = z.Dark;
            Links(c);
            z.Room(68f, -16f, -198f, 22f, 19f, 16f);
            z.Room(112f, -16f, -176f, 13f, 12f, 10.5f);
            z.Room(110f, -18f, -214f, 15f, 13f, 9f);
            z.Room(74f, -19f, -238f, 13f, 10f, 10.5f);
            z.Room(124f, -20f, -246f, 11f, 10f, 8.6f);
            z.Room(136f, -16f, -164f, 5f, 5f, 4.4f);
            z.Way(V(84f, -16f, -192f), V(94f, -16f, -183f), V(103f, -16f, -178f));
            z.Way(V(86f, -16f, -204f), V(94f, -17.6f, -209f), V(101f, -18f, -212f));
            z.Way(V(114f, -16f, -184f), V(117f, -17f, -194f), V(112f, -18f, -206f));
            z.Way(V(114f, -18f, -223f), V(120f, -19.4f, -232f), V(123f, -20f, -240f));
            z.Way(V(116f, -20f, -246f), V(101f, -20f, -250f), V(84f, -19f, -241f));
            z.Way(V(68f, -16f, -212f), V(71f, -17.8f, -222f), V(73f, -19f, -232f));
            z.Way(V(56f, -16f, -189f), V(51f, -16f, -182f), V(48f, -16f, -174f), V(47f, -16f, -158f));
            z.Crawl(V(121f, -16f, -172f), V(129f, -16f, -168f), V(135f, -16f, -165f));
            // The pond.
            c.Room(V(62f, -17.1f, -205f), 6.4f, 4.6f, 3.4f);
            c.Pillar(80f, -196f, 1.5f, -16f).Pillar(57f, -190f, 0.9f, -16f).Pillar(106f, -218f, 0.9f, -18f).Pillar(116f, -210f, 0.8f, -18f).Pillar(103f, -208f, 0.6f, -18f).Pillar(117f, -178f, 0.8f, -16f).Pillar(127f, -250f, 0.7f, -20f);
            c.Light(V(62f, -15.6f, -205f), new Color(0.12f, 0.75f, 0.8f), 10f);
            return z.Finish(62);
        }

        static CaveZone Frozen()
        {
            var z = new CaveZone
            {
                Name = "FROZEN DEEP", Depth = 3, Rock = "IceWall", Ground = "IceGround", Min = V(-78f, -38f, -352f), Max = V(62f, -5f, -259.6f),
                Dark = new Color(0.07f, 0.095f, 0.13f), Fog = new Color(0.03f, 0.055f, 0.09f), Glow = new Color(0.45f, 0.75f, 1f), Lives = MonsterKind.Shard, See = 46f, Day = 0.13f,
                Station = V(-4.5f, -26f, -274.2f), Faces = V(4f, -26f, -288f), Gate = V(47f, -22.2f, -260.8f), GateYaw = 222f,
                Rail = new[] { V(18f, -26f, -286f), V(28f, -26f, -286f), V(38f, -26f, -287f), V(48f, -26f, -288f), V(55f, -26f, -288f) },
                Nest = V(34f, -28f, -317f),
                Walk = new[] { V(34f, -28f, -317f), V(12f, -26f, -275f), V(-42f, -26f, -276f), V(-55f, -28f, -306f), V(-20f, -28f, -318f), V(-10f, -26f, -285f), V(8f, -28f, -330f), V(18f, -26f, -293f) },
                Plan = new CaveMesh(),
            };
            var c = z.Plan;
            c.Dark = z.Dark;
            Links(c);
            z.Room(4f, -26f, -286f, 24f, 18f, 15f);
            z.Room(-42f, -26f, -276f, 15f, 11f, 11f);
            z.Room(-58f, -28f, -308f, 13f, 13f, 10f);
            z.Room(-20f, -28f, -318f, 14f, 13f, 17f);
            z.Room(34f, -28f, -317f, 12f, 11f, 9f);
            z.Way(V(-16f, -26f, -284f), V(-24f, -26f, -281f), V(-31f, -26f, -278f));
            z.Way(V(-49f, -26f, -283f), V(-55f, -27f, -291f), V(-57f, -28f, -299f));
            z.Way(V(-48f, -28f, -311f), V(-39f, -28f, -314f), V(-30f, -28f, -317f));
            z.Way(V(-6f, -26f, -299f), V(-11f, -27f, -305f), V(-15f, -28f, -311f));
            z.Way(V(19f, -26f, -295f), V(26f, -27f, -302f), V(31f, -28f, -309f));
            z.Way(V(25f, -28f, -321f), V(8f, -28f, -330f), V(-10f, -28f, -323f));
            z.Way(V(18f, -26f, -286f), V(28f, -26f, -286f), V(38f, -26f, -287f), V(48f, -26f, -288f), V(56f, -26f, -288f));
            // The lake lies in a hollow.
            c.Room(V(3f, -26.9f, -287f), 12f, 8.6f, 3.6f);
            c.Pillar(-46f, -272f, 1f, -26f).Pillar(-37f, -280f, 0.8f, -26f).Pillar(-50f, -279f, 0.6f, -26f).Pillar(-13f, -323f, 1.1f, -28f).Pillar(-28f, -314f, 0.8f, -28f).Pillar(38f, -313f, 0.8f, -28f).Pillar(19f, -278f, 1f, -26f);
            return z.Finish(73);
        }

        static CaveZone Ember()
        {
            var z = new CaveZone
            {
                Name = "EMBER CORE", Depth = 4, Rock = "EmberWall", Ground = "EmberGround", Min = V(-92f, -50f, -440f), Max = V(54f, -12f, -349.6f),
                Dark = new Color(0.075f, 0.035f, 0.03f), Fog = new Color(0.075f, 0.016f, 0.004f), Glow = new Color(1f, 0.36f, 0.08f), Lives = MonsterKind.Cinder, See = 50f, Day = 0.1f,
                Station = V(-34.5f, -38f, -376.4f), Faces = V(-26f, -38f, -392f), Gate = V(-21.6f, -31.9f, -351f), GateYaw = 187f,
                Rail = new[] { V(28f, -38f, -373f), V(34f, -38f, -374.4f), V(41f, -38f, -375f), V(48f, -38f, -375f) },
                Nest = V(12f, -41f, -419f),
                Walk = new[] { V(12f, -41f, -419f), V(-8f, -38f, -378f), V(20f, -38f, -376f), V(-44f, -38f, -386f), V(-70f, -38f, -386f), V(-62f, -41f, -418f), V(-30f, -41f, -430f), V(-14f, -38f, -405f) },
                Plan = new CaveMesh(),
            };
            var c = z.Plan;
            c.Dark = z.Dark;
            Links(c);
            z.Room(-24f, -38f, -390f, 25f, 20f, 18f);
            z.Room(22f, -38f, -374f, 13f, 11f, 9.6f);
            z.Room(-70f, -38f, -384f, 15f, 14f, 12f);
            z.Room(-62f, -41f, -419f, 14f, 13f, 16f);
            z.Room(12f, -41f, -418f, 14f, 13f, 11.5f);
            z.Way(V(-3f, -38f, -384f), V(5f, -38f, -380f), V(12f, -38f, -377f));
            z.Way(V(-46f, -38f, -388f), V(-53f, -38f, -387f), V(-59f, -38f, -386f));
            z.Way(V(-68f, -38f, -395f), V(-67f, -39.4f, -403f), V(-65f, -41f, -411f));
            z.Way(V(-51f, -41f, -423f), V(-30f, -41f, -430f), V(0f, -41f, -423f));
            z.Way(V(-12f, -38f, -404f), V(-6f, -39.6f, -411f), V(2f, -41f, -415f));
            z.Way(V(23f, -38f, -382f), V(21f, -39.6f, -396f), V(15f, -41f, -408f));
            z.Way(V(28f, -38f, -373f), V(34f, -38f, -374.4f), V(41f, -38f, -375f), V(49f, -38f, -375f));
            // The lake of fire, with a way across it.
            c.Room(V(-24f, -39.6f, -391f), 16f, 11f, 5.6f);
            c.Pillar(-24f, -391f, 2.2f, -39f).Pillar(-74f, -379f, 1f, -38f).Pillar(-64f, -389f, 0.8f, -38f).Pillar(18f, -422f, 1f, -41f).Pillar(6f, -412f, 0.8f, -41f).Pillar(26f, -371f, 0.8f, -38f);
            var fire = new Color(1f, 0.34f, 0.06f);
            foreach (var p in new[] { V(-34f, -37.6f, -388f), V(-15f, -37.6f, -394f), V(-25f, -37.6f, -397f), V(-23f, -37.6f, -385f) }) c.Light(p, fire * 0.9f, 15f);
            return z.Finish(84);
        }

        public static readonly Vector4[] Pools = { new Vector4(62f, -16.45f, -205f, 6.6f), new Vector4(3f, -26.12f, -287f, 12.2f), new Vector4(-24f, -38.62f, -391f, 16.4f), new Vector4(-60f, -10.12f, -193f, 5f) };

        /// <summary>Teeth on the roofs, light from everything that glows, and where the ore grows: all worked out from the halls.</summary>
        CaveZone Finish(int seed)
        {
            if (Depth == 1) Plan.Room(V(-60f, -10.7f, -193f), 5.2f, 4.4f, 3.2f); // an old flooded hole
            var rng = new System.Random(seed);
            System.Func<float, float, float> r = (a, b) => a + (float)rng.NextDouble() * (b - a);
            foreach (var h in Halls)
            {
                int n = Mathf.CeilToInt(h.X * h.Z * 0.11f);
                for (int i = 0; i < n; i++)
                {
                    float a = r(0, 6.283f), k = Mathf.Sqrt(r(0.02f, 0.72f));
                    Plan.Spike(h.At.x + Mathf.Cos(a) * h.X * k, h.At.z + Mathf.Sin(a) * h.Z * k, r(0.7f, Depth == 3 ? 3.4f : 2.2f), h.At.y + 1.4f);
                }
            }
            // Along the walls: what glows, then ore, then teeth out of the floor. Never two on one spot, never in a doorway.
            var taken = Taken;
            taken.Add(Station);
            foreach (var h in Halls)
            {
                float around = (h.X + h.Z) * 3.14f;
                int glow = Mathf.RoundToInt(around / (Depth == 1 ? 34f : Depth == 2 ? 7.5f : 9f)), ore = Mathf.Max(3, Mathf.RoundToInt(around / 10.5f));
                for (int kind = 0; kind < 3; kind++)
                {
                    int want = kind == 0 ? glow : kind == 1 ? ore : Mathf.RoundToInt(around / 9f);
                    for (int tries = 0; tries < want * 30 && want > 0; tries++)
                    {
                        float a = r(0, 6.283f), k = kind == 0 && Depth == 2 ? r(0.45f, 0.86f) : r(0.68f, 0.86f);
                        var at = V(h.At.x + Mathf.Cos(a) * h.X * k, h.At.y, h.At.z + Mathf.Sin(a) * h.Z * k);
                        if (!Free(at, kind == 2 ? 1.6f : 2.3f, taken)) continue;
                        want--;
                        taken.Add(at);
                        if (kind == 0) Lit.Add(new Vector4(at.x, at.y, at.z, r(0.7f, 1.35f)));
                        else if (kind == 1) Ore.Add(new Vector4(at.x, at.y, at.z, r(0f, 1f)));
                        else Plan.Spike(at.x, at.z, -r(0.5f, 1.7f), h.At.y + 1f);
                    }
                }
            }
            Color near = Depth == 1 ? new Color(0.6f, 0.85f, 0.35f) * 0.6f : Glow * (Depth == 2 ? 1.25f : 1f);
            foreach (var l in Lit) Plan.Light(V(l.x, l.y + 1.1f * l.w, l.z), near, 6.5f + 3f * l.w);
            foreach (var l in Lanterns) Plan.Light(l, Glow * 1.15f, 14f);
            return this;
        }

        /// <summary>Where ore grows, and how rare it is there (0 to 1).</summary>
        public readonly List<Vector4> Ore = new List<Vector4>();

        /// <summary>Everything that stands somewhere already.</summary>
        public readonly List<Vector3> Taken = new List<Vector3>();

        /// <summary>A free spot on the floor of a hall, between so and so far out (0 = the middle, 1 = the wall). It's yours then.</summary>
        public bool Spot(System.Random rng, Hall h, float from, float to, float wide, out Vector3 at)
        {
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * 6.283f, k = from + (float)rng.NextDouble() * (to - from);
                at = V(h.At.x + Mathf.Cos(a) * h.X * k, h.At.y, h.At.z + Mathf.Sin(a) * h.Z * k);
                if (!Free(at, wide, Taken) && !(to < 0.6f && Open(at, wide))) continue;
                Taken.Add(at);
                return true;
            }
            at = h.At;
            return false;
        }

        bool Open(Vector3 at, float wide)
        {
            foreach (var t in Taken) if (new Vector2(t.x - at.x, t.z - at.z).magnitude < wide) return false;
            foreach (var p in Pools) if (Mathf.Abs(p.y - at.y) < 3f && new Vector2(p.x - at.x, p.z - at.z).magnitude < p.w + 1.4f) return false;
            return Plan.Distance(at + Vector3.up * 0.9f) < -0.55f;
        }

        /// <summary>How much of this spot is rock, whichever plan it's in: below zero is air.</summary>
        public static float Rocky(Vector3 p)
        {
            float best = 99f;
            foreach (var z in All) if (p.x > z.Min.x && p.x < z.Max.x && p.z > z.Min.z && p.z < z.Max.z) best = Mathf.Min(best, z.Plan.Distance(p));
            return best;
        }

        /// <summary>How far it is to the line from a to b, seen from above; far away when it's another floor.</summary>
        static float Beside(Vector3 at, Vector3 a, Vector3 b)
        {
            Vector2 way = new Vector2(b.x - a.x, b.z - a.z), to = new Vector2(at.x - a.x, at.z - a.z);
            float t = way.sqrMagnitude < 0.01f ? 0f : Mathf.Clamp01(Vector2.Dot(to, way) / way.sqrMagnitude);
            return Mathf.Abs(Mathf.Lerp(a.y, b.y, t) - at.y) > 5f ? 99f : (to - way * t).magnitude;
        }

        bool Free(Vector3 at, float wide, List<Vector3> taken)
        {
            foreach (var t in taken) { float x = t.x - at.x, y = t.z - at.z; if (x * x + y * y < (t.x == Station.x ? 9f : wide * wide)) return false; }
            foreach (var p in Pools) { float x = p.x - at.x, y = p.z - at.z; if (Mathf.Abs(p.y - at.y) < 3f && x * x + y * y < (p.w + 1.4f) * (p.w + 1.4f)) return false; }
            for (int i = 0; i + 1 < Rail.Length; i++)
                for (float t = 0; t <= 1f; t += 0.25f) { Vector3 w = Vector3.Lerp(Rail[i], Rail[i + 1], t); float x = w.x - at.x, y = w.z - at.z; if (x * x + y * y < 2.2f * 2.2f) return false; }
            // Never in a doorway, and never where somebody has to be able to stand.
            foreach (var w in Ways) for (int i = 0; i + 1 < w.Length; i++) if (Beside(at, w[i], w[i + 1]) < 2.7f) return false;
            foreach (var w in Through) for (int i = 0; i + 1 < w.Length; i++) if (Beside(at, w[i], w[i + 1]) < 2.7f) return false;
            foreach (var w in Walk) if (Beside(at, w, w) < 2.2f) return false;
            // Standing room, and rock close by on one side only: a wall, not a tunnel.
            if (Plan.Distance(at + Vector3.up * 0.9f) > -0.55f) return false;
            int walls = 0;
            for (int i = 0; i < 8; i++) if (Plan.Distance(at + V(Mathf.Cos(i * 0.785f) * 3.2f, 1.1f, Mathf.Sin(i * 0.785f) * 3.2f)) > 0f) walls++;
            return wide < 2f || walls >= (Depth == 2 ? 0 : 1) && walls <= 4;
        }
    }
}
