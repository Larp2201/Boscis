using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What stands, hangs, grows and burns in the four deep caves. The rock itself: <see cref="DeepCaves"/>.</summary>
    public partial class HubMap
    {
        System.Random _dice;
        float R(float a, float b) => a + (float)_dice.NextDouble() * (b - a);

        /// <summary>Everything in one cave that isn't rock, under <paramref name="under"/>.</summary>
        protected void Dress(CaveZone z, Transform under)
        {
            var was = Geo;
            Geo = under;
            _dice = new System.Random(300 + z.Depth);
            Gate(z);
            Rails(z.Rail);
            // Where the cart goes nobody follows.
            Vector3 end = z.Rail[z.Rail.Length - 1], last = (end - z.Rail[z.Rail.Length - 2]).normalized;
            float yaw = Quaternion.LookRotation(last).eulerAngles.y;
            Deco("Black", end + Vector3.up * 1.7f - last * 1.2f, new Vector3(5.2f, 4.8f, 3f), "Darkness", yaw);
            Stop(end + Vector3.up * 1.7f - last * 3f, new Vector3(5f, 5f, 0.4f), yaw);
            foreach (var l in z.Lanterns) Lantern(z.Plan, l);
            // Real lamps only for what moves: the rock and everything on it has its light painted on.
            int n = 0;
            z.Plan.Shine((at, color, range) => { if (n++ % (z.Depth == 1 ? 1 : 3) == 0) Lamp(at, color, Mathf.Min(range + 2f, 13f), 1.1f); });
            if (z.Depth == 1) Rusty(z); else if (z.Depth == 2) Jungly(z); else if (z.Depth == 3) Icy(z); else Fiery(z);
            Geo = was;
        }

        /// <summary>Solid, and you can't see it.</summary>
        void Stop(Vector3 at, Vector3 size, float yaw)
        {
            var go = new GameObject("Barrier");
            go.transform.SetParent(Geo, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.AddComponent<BoxCollider>().size = size;
            NoNav(go);
        }

        /// <summary>The way in: a frame, the name over it, and planks across it until the cave behind it is dug.</summary>
        void Gate(CaveZone z)
        {
            string post = z.Depth == 1 ? "RustMetal" : z.Depth == 2 ? "Bark" : z.Depth == 3 ? "Shard" : "Basalt";
            var q = Quaternion.Euler(0, z.GateYaw, 0);
            foreach (int s in new[] { -1, 1 })
            {
                BoxAt("Post", z.Gate + q * new Vector3(s * z.GateHalf, 1.6f, 0), new Vector3(0.42f, 3.5f, 0.42f), z.GateYaw + s * 4f, post, false);
                if (z.Depth == 1) for (int i = 0; i < 4; i++) Deco("Stripe", z.Gate + q * new Vector3(s * z.GateHalf, 0.5f + i * 0.8f, -0.215f), new Vector3(0.43f, 0.34f, 0.02f), "Yellow", z.GateYaw + s * 4f);
            }
            BoxAt("Lintel", z.Gate + q * new Vector3(0, 3.1f, 0), new Vector3(z.GateHalf * 2f + 0.8f, 0.45f, 0.5f), z.GateYaw + 1f, post, false);
            Sign(z.Name, z.Gate + q * new Vector3(0, 2.62f, -0.34f), z.GateYaw + 180f, 0.34f, Color.Lerp(z.Glow, Color.white, 0.25f));
            Prop("MineLamp", z.GateLamp, z.GateYaw, false).transform.localScale = Vector3.one * 1.3f;
        }

        /// <summary>One of these on a free spot of floor in this hall. Null if there's no room left.</summary>
        GameObject Stand(CaveZone z, CaveZone.Hall h, string model, float from, float to, float wide, float scale = 1f, float sink = 0f, bool solid = true)
        {
            Vector3 at;
            if (!z.Spot(_dice, h, from, to, wide, out at)) return null;
            var go = Prop(model, at + Vector3.down * sink, R(0f, 360f), solid);
            go.transform.localScale = Vector3.one * scale;
            if (solid) NoNav(go);
            return go;
        }

        // ---------------------------------------------------------------- 1

        void Rusty(CaveZone z)
        {
            // Props all along the tunnels, some of them given up.
            foreach (var w in z.Ways)
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    Vector3 d = w[i + 1] - w[i];
                    for (float t = 0.5f; t < d.magnitude - 1f; t += 6.5f)
                    {
                        Vector3 at = w[i] + d.normalized * (t + 1.5f);
                        if (z.Plan.Distance(at + Quaternion.LookRotation(new Vector3(d.x, 0, d.z)) * new Vector3(2.6f, 1f, 0)) < 0f) continue; // that's a hall already
                        Timber(at, Quaternion.LookRotation(new Vector3(d.x, 0, d.z)).eulerAngles.y + R(-4f, 4f), 1.72f, 2.9f);
                    }
                }
            var first = z.Halls[0];
            var big = z.Halls[1];
            var pit = z.Halls[3];
            // The machine that dug all this, still in the wall.
            var drill = Prop("Drill", big.At + new Vector3(-9.6f, 0, 1.4f), -90f);
            NoNav(drill);
            Vector3 way = drill.transform.localRotation * Vector3.forward;
            Mark(z, big.At + new Vector3(-9.6f, 0, 1.4f), 3f);
            Mark(z, big.At + new Vector3(-6.6f, 0, 1.4f), 3f);
            NoNav(Prop("MiniDigger", big.At + new Vector3(7.6f, 0, 5.6f), 205f));
            Mark(z, big.At + new Vector3(7.6f, 0, 5.6f), 3.4f);
            foreach (var h in z.Halls)
            {
                if (h.X < 6f) continue;
                for (int i = 0; i < 2; i++) Stand(z, h, "Barrel", 0.7f, 0.85f, 1.2f);
                Stand(z, h, "Crate", 0.66f, 0.84f, 1.2f, 1.5f);
                Stand(z, h, "Boiler", 0.72f, 0.78f, 2.2f);
                Stand(z, h, "RockBreak", 0.6f, 0.8f, 1.6f, 0.8f, -0.3f, false);
            }
            // Pipes that go nowhere any more, high along the walls.
            foreach (var h in new[] { first, big, pit })
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.7f + 0.3f, b = a + 0.68f;
                    Vector3 p = h.At + new Vector3(Mathf.Cos(a) * h.X * 0.93f, 3.1f, Mathf.Sin(a) * h.Z * 0.93f), q = h.At + new Vector3(Mathf.Cos(b) * h.X * 0.93f, 3.1f, Mathf.Sin(b) * h.Z * 0.93f);
                    if (z.Plan.Distance(p) > 0.6f || z.Plan.Distance(q) > 0.6f || i % 5 == 4) continue;
                    var pipe = Make.Shape(PrimitiveType.Cylinder, Geo, "Pipe", (p + q) * 0.5f, new Vector3(0.26f, (q - p).magnitude * 0.5f + 0.05f, 0.26f), i % 3 == 0 ? "RustPaint" : "RustMetal");
                    pipe.transform.localRotation = Quaternion.FromToRotation(Vector3.up, q - p);
                    Make.Shape(PrimitiveType.Sphere, Geo, "Joint", p, Vector3.one * 0.38f, "RustMetal");
                }
            foreach (var l in z.Lit) Fungus(l, 3);
            // Whoever worked here, and what they left behind.
            Bones(z, z.Halls[4], "HatMiner");
            Bones(z, pit, "HatMiner");
            Bones(z, z.Halls[6], null);
            var chest = Stand(z, z.Halls[6], "Treasure", 0.2f, 0.6f, 1.2f, 0.6f);
            if (chest != null) chest.name = "SecretChest";
            Puddle(1, "Water");
            NestOf(z, 24);
        }

        void Mark(CaveZone z, Vector3 at, float wide) { for (int i = 0; i < 6; i++) z.Taken.Add(at + Quaternion.Euler(0, i * 60f, 0) * Vector3.forward * wide * 0.6f); z.Taken.Add(at); }

        /// <summary>A few small ones close together.</summary>
        void Fungus(Vector4 l, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.1f + l.x;
                var s = Prop("ShroomSmall", new Vector3(l.x + Mathf.Cos(a) * 0.42f * l.w, l.y, l.z + Mathf.Sin(a) * 0.42f * l.w), a * 57f, false);
                s.transform.localScale = Vector3.one * l.w * (i == 0 ? 1.5f : R(0.6f, 1.1f));
            }
        }

        void Bones(CaveZone z, CaveZone.Hall h, string hat)
        {
            Vector3 at;
            if (!z.Spot(_dice, h, 0.7f, 0.86f, 1.4f, out at)) return;
            float yaw = Quaternion.LookRotation(new Vector3(h.At.x - at.x, 0, h.At.z - at.z)).eulerAngles.y;
            var s = Prop("Skeleton", at + Vector3.up * 0.12f, yaw, false);
            s.transform.localRotation = Quaternion.Euler(-82f, yaw, 0);
            if (hat != null) Prop(hat, at + Quaternion.Euler(0, yaw, 0) * new Vector3(0.7f, 0.07f, -0.3f), yaw + 40f, false).transform.localScale = Vector3.one * 1.8f;
            var pick = Prop("Pickaxe", at + Quaternion.Euler(0, yaw, 0) * new Vector3(-0.7f, 0.06f, 0.2f), yaw, false);
            pick.transform.localRotation = Quaternion.Euler(0, yaw + 70f, 90f);
        }

        /// <summary>Where it sleeps: gnawed bones all over.</summary>
        void NestOf(CaveZone z, int bones)
        {
            for (int i = 0; i < bones; i++)
            {
                Vector3 at = z.Nest + Quaternion.Euler(0, R(0, 360f), 0) * new Vector3(0, 0.07f, R(1.4f, 6f));
                if (z.Plan.Distance(at + Vector3.up * 0.6f) > -0.3f) continue;
                var bone = Make.Shape(PrimitiveType.Capsule, Geo, "Bone", at, new Vector3(0.07f, R(0.16f, 0.34f), 0.07f), "Teeth");
                bone.transform.localRotation = Quaternion.Euler(R(76f, 98f), R(0, 360f), 0);
                if (i % 6 == 0) Make.Shape(PrimitiveType.Sphere, Geo, "Skull", at + new Vector3(0.4f, 0.06f, 0.1f), new Vector3(0.24f, 0.25f, 0.27f), "Teeth");
            }
        }

        void Puddle(int depth, string mat)
        {
            var p = CaveZone.Pools[depth == 1 ? 3 : depth - 2];
            float wide = depth == 1 ? p.w * 2f : p.w * 2.1f;
            Make.Shape(PrimitiveType.Cylinder, Geo, "Pool", new Vector3(p.x, p.y, p.z), new Vector3(wide, 0.01f, wide), mat);
        }

        // ---------------------------------------------------------------- 2

        void Jungly(CaveZone z)
        {
            foreach (var l in z.Lit)
            {
                var at = new Vector3(l.x, l.y, l.z);
                if (l.w > 1.02f) { var t = Prop("ShroomTall", at, l.x * 77f); t.transform.localScale = Vector3.one * (l.w * 1.05f); NoNav(t); }
                else if (l.w > 0.8f)
                {
                    var b = new GameObject("Bouncer");
                    b.transform.SetParent(Dynamic, false);
                    b.transform.localPosition = at;
                    var m = Make.Model("ShroomWide", b.transform);
                    float s = l.w * 1.1f;
                    b.transform.localScale = Vector3.one * s;
                    var shell = Shapes.Shell("ShroomWide", b.transform);
                    if (shell != null) b.AddComponent<MeshCollider>().sharedMesh = shell;
                    NoNav(b);
                    Bounce(b, 1.85f * s, 1.25f * s);
                }
                else Fungus(l, 5);
            }
            foreach (var h in z.Halls)
            {
                int n = Mathf.RoundToInt(h.X * h.Z / 26f);
                for (int i = 0; i < n; i++) { var f = Stand(z, h, i % 4 == 3 ? "Bush" : "Fern", 0.3f, 0.9f, 1.3f, R(0.9f, 1.7f), i % 4 == 3 ? 0f : -0.36f, false); if (f != null) Small(f); }
                for (int i = 0; i < n * 2; i++) Hang(z, h, "HangVine", R(0.9f, 1.9f));
                if (h.X > 12f) Stand(z, h, "Stump", 0.4f, 0.75f, 2.4f, 0.8f, 0f);
            }
            foreach (var w in z.Ways)
                for (int i = 0; i + 1 < w.Length; i++)
                {
                    Vector3 at = Vector3.Lerp(w[i], w[i + 1], 0.5f);
                    Vector3 side = Vector3.Cross(Vector3.up, (w[i + 1] - w[i]).normalized);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vector3 p = at + side * s * 1.65f;
                        Fungus(new Vector4(p.x, at.y, p.z, R(0.5f, 0.9f)), 3);
                    }
                }
            // Flowers and leaves on the pond.
            var pond = CaveZone.Pools[0];
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, far = R(1.6f, pond.w * 0.8f), wide = R(0.5f, 1f);
                Vector3 p = new Vector3(pond.x + Mathf.Cos(a) * far, pond.y + 0.02f, pond.z + Mathf.Sin(a) * far);
                Make.Shape(PrimitiveType.Cylinder, Geo, "Lily", p, new Vector3(wide, 0.012f, wide), "Leaf");
                if (i % 3 == 0) { Make.Shape(PrimitiveType.Sphere, Geo, "Flower", p + Vector3.up * 0.09f, new Vector3(0.2f, 0.18f, 0.2f), "SporeGlow"); }
            }
            Puddle(2, "Water");
            Bones(z, z.Halls[4], null);
            var chest = Stand(z, z.Halls[5], "Treasure", 0.2f, 0.6f, 1.2f, 0.6f);
            if (chest != null) chest.name = "SecretChest";
            NestOf(z, 14);
        }

        protected virtual void Bounce(GameObject go, float high, float wide) => Bouncy.Add(go, high, wide);

        /// <summary>From the roof of a hall, anywhere.</summary>
        void Hang(CaveZone z, CaveZone.Hall h, string model, float scale)
        {
            float a = R(0, 6.283f), k = Mathf.Sqrt(R(0.02f, 0.8f));
            var from = new Vector3(h.At.x + Mathf.Cos(a) * h.X * k, h.At.y + 1.5f, h.At.z + Mathf.Sin(a) * h.Z * k);
            if (z.Plan.Distance(from) > -0.3f) return;
            float roof = z.Plan.Ceiling(from);
            if (roof - from.y > 30f) return;
            // Never lower than you can walk under.
            float room = roof - h.At.y - 2.2f;
            if (room < 0.8f) return;
            var go = Prop(model, new Vector3(from.x, roof + 0.12f, from.z), R(0, 360f), false);
            float tall = model == "HangVine" ? 2.9f : 1.25f;
            go.transform.localScale = Vector3.one * Mathf.Min(scale, room / tall);
        }

        // ---------------------------------------------------------------- 3

        void Icy(CaveZone z)
        {
            foreach (var l in z.Lit) { var c = Prop("IceCluster", new Vector3(l.x, l.y, l.z), l.z * 91f); c.transform.localScale = Vector3.one * l.w * 1.15f; NoNav(c); }
            foreach (var h in z.Halls) { int n = Mathf.RoundToInt(h.X * h.Z / 9f); for (int i = 0; i < n; i++) Hang(z, h, "Icicles", R(1f, 2.6f)); }
            foreach (var w in z.Ways)
                for (int i = 0; i + 1 < w.Length; i++)
                    for (float t = 0.2f; t < 1f; t += 0.3f)
                    {
                        Vector3 at = Vector3.Lerp(w[i], w[i + 1], t) + new Vector3(R(-1f, 1f), 1.4f, R(-1f, 1f));
                        if (z.Plan.Distance(at) > -0.2f) continue;
                        float roof = z.Plan.Ceiling(at);
                        if (roof - at.y < 8f) Prop("Icicles", new Vector3(at.x, roof + 0.1f, at.z), R(0, 360f), false).transform.localScale = Vector3.one * R(0.5f, 0.8f);
                    }
            // The lake: thick ice, and really slippery.
            var p = CaveZone.Pools[1];
            var lake = new GameObject("IceLake");
            lake.transform.SetParent(Geo, false);
            lake.transform.localPosition = new Vector3(p.x, p.y, p.z);
            for (int i = 0; i < 6; i++)
            {
                var bar = new GameObject("Bar");
                bar.transform.SetParent(lake.transform, false);
                bar.transform.localRotation = Quaternion.Euler(0, i * 30f, 0);
                bar.transform.localPosition = Vector3.down * 0.15f;
                var c = bar.AddComponent<BoxCollider>();
                c.size = new Vector3(p.w * 2f, 0.3f, p.w * 0.54f);
                Slick(c);
            }
            Make.Shape(PrimitiveType.Cylinder, Geo, "Ice", new Vector3(p.x, p.y - 0.005f, p.z), new Vector3(p.w * 2.1f, 0.005f, p.w * 2.1f), "LakeIce");
            for (int i = 0; i < 16; i++)
            {
                // Cracks.
                float a = i * 1.7f, far = R(1f, p.w * 0.7f);
                Deco("Crack", new Vector3(p.x + Mathf.Cos(a) * far, p.y + 0.004f, p.z + Mathf.Sin(a) * far), new Vector3(0.035f, 0.006f, R(1f, 3.6f)), "White", R(0, 180f));
            }
            // Somebody was in here before the ice was.
            Vector3 b;
            if (z.Spot(_dice, z.Halls[1], 0.45f, 0.75f, 2f, out b)) Frozen(b, "HatMiner");
            if (z.Spot(_dice, z.Halls[3], 0.5f, 0.75f, 2f, out b)) Frozen(b, "HatViking");
            var chest = Stand(z, z.Halls[2], "Treasure", 0.7f, 0.85f, 1.2f, 0.6f);
            if (chest != null) chest.name = "SecretChest";
            NestOf(z, 12);
        }

        protected virtual void Slick(Collider c) => c.sharedMaterial = GorillaMover.Ice;

        /// <summary>A block of ice with a monkey in it. Its eyes are open.</summary>
        void Frozen(Vector3 at, string hat)
        {
            float yaw = R(0, 360f);
            var q = Quaternion.Euler(0, yaw, 0);
            Prop("ProboscisMonkey", at + Vector3.up * 0.72f, yaw, false);
            Prop(hat, at + Vector3.up * 0.93f, yaw, false);
            BoxAt("IceBlock", at + Vector3.up * 0.85f, new Vector3(1.3f, 1.8f, 1.1f), yaw, "ClearIce", false);
            Prop("IceCluster", at + q * new Vector3(0.7f, -0.05f, 0.35f), yaw + 30f, false).transform.localScale = Vector3.one * 0.5f;
            Prop("IceCluster", at + q * new Vector3(-0.65f, -0.05f, -0.3f), yaw + 130f, false).transform.localScale = Vector3.one * 0.42f;
        }

        // ---------------------------------------------------------------- 4

        void Fiery(CaveZone z)
        {
            int n = 0;
            foreach (var l in z.Lit)
            {
                var at = new Vector3(l.x, l.y, l.z);
                var b = Prop(n % 4 == 3 ? "Geode" : "Basalt", at, l.x * 53f);
                b.transform.localScale = Vector3.one * l.w * 1.1f;
                NoNav(b);
                // A crack full of fire at its foot.
                if (n++ % 4 != 3) for (int i = 0; i < 3; i++) Deco("Glow", at + Quaternion.Euler(0, i * 120f + l.x * 53f, 0) * new Vector3(0, 0.02f, 1.35f * l.w), new Vector3(0.13f, 0.03f, R(0.7f, 1.5f)), "Lava", i * 120f + l.x * 53f + R(50f, 130f));
            }
            var p = CaveZone.Pools[2];
            var lake = new Vector3(p.x, p.y, p.z);
            NoNav(Make.Shape(PrimitiveType.Cylinder, Geo, "LavaLake", lake, new Vector3(p.w * 2.1f, 0.01f, p.w * 2.1f), "Lava"));
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.39996f, far = Mathf.Sqrt((i + 0.5f) / 46f) * p.w * 0.98f;
                if (i % 5 == 2) continue;
                var c = Make.Shape(PrimitiveType.Cylinder, Geo, "Crust", lake + new Vector3(Mathf.Cos(a) * far, 0.02f, Mathf.Sin(a) * far), new Vector3(R(0.9f, 2.3f), 0.03f, R(0.8f, 1.7f)), "LavaCrust");
                c.transform.localRotation = Quaternion.Euler(R(-1.5f, 1.5f), R(0, 360f), R(-1.5f, 1.5f));
            }
            // Stepping stones across, both ways round the pillar.
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 9; i++)
                {
                    float t = (i + 0.5f) / 9f * 2f - 1f;
                    var at = lake + new Vector3(t * p.w * 1.02f, 0, s * (4.6f * (1f - t * t) + 0.4f) + Mathf.Sin(i * 2.2f) * 0.5f);
                    var stone = Make.Shape(PrimitiveType.Cylinder, Geo, "Stone", at + Vector3.up * -0.35f, new Vector3(R(1.5f, 2f), 0.65f, R(1.5f, 2f)), "Basalt", true);
                    stone.transform.localRotation = Quaternion.Euler(0, R(0, 360f), 0);
                }
            // It runs down the walls here and there.
            for (int k = 0; k < 7; k++)
            {
                var h = z.Halls[k % z.Halls.Count];
                float a = R(0, 6.283f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), at = h.At + Vector3.up * 1.6f;
                for (int i = 0; i < 80 && z.Plan.Distance(at) < -0.05f; i++) at += dir * 0.35f;
                if ((at - h.At).magnitude > Mathf.Max(h.X, h.Z) * 1.1f) continue; // a tunnel
                float high = Mathf.Min(h.High * 0.62f, 7f), yaw = Quaternion.LookRotation(dir).eulerAngles.y, wide = R(0.7f, 1.5f);
                for (int i = 0; i < 6; i++)
                {
                    float y = high * (i + 0.5f) / 6f;
                    var q = h.At + Vector3.up * y;
                    for (int m = 0; m < 90 && z.Plan.Distance(q) < -0.02f; m++) q += dir * 0.3f;
                    Deco("LavaFall", q - dir * 0.02f, new Vector3(wide * R(0.7f, 1.1f), high / 6f + 0.35f, 0.3f), "Lava", yaw);
                }
                Make.Shape(PrimitiveType.Cylinder, Geo, "LavaPuddle", new Vector3(at.x, h.At.y + 0.02f, at.z) - dir * 0.7f, new Vector3(wide * 2.1f, 0.012f, wide * 1.6f), "Lava");
            }
            foreach (var h in z.Halls) for (int i = 0; i < 2; i++) Stand(z, h, "Boulder", 0.6f, 0.86f, 1.6f, R(0.8f, 1.5f), 0.1f);
            // A forge: somebody knew how to use this place.
            var f = z.Halls[1];
            Vector3 g;
            if (z.Spot(_dice, f, 0.4f, 0.7f, 3f, out g))
            {
                NoNav(Prop("Brazier", g, 0f));
                BoxAt("Anvil", g + new Vector3(1.3f, 0.3f, 0.2f), new Vector3(0.4f, 0.6f, 0.4f), 20f, "Iron", false);
                BoxAt("Anvil", g + new Vector3(1.3f, 0.68f, 0.2f), new Vector3(0.95f, 0.2f, 0.36f), 20f, "Iron", false);
                Prop("Katana", g + new Vector3(1.25f, 0.8f, 0.2f), 110f, false).transform.localRotation = Quaternion.Euler(0, 110f, 90f);
                Prop("Barrel", g + new Vector3(-1.3f, 0, 0.7f), 0f);
                Prop("Crate", g + new Vector3(-1.2f, 0, -0.8f), 30f).transform.localScale = Vector3.one * 1.4f;
            }
            Bones(z, z.Halls[2], "HatMiner");
            Bones(z, f, "HatViking");
            var chest = Stand(z, z.Halls[3], "Treasure", 0.7f, 0.85f, 1.2f, 0.6f);
            if (chest != null) chest.name = "SecretChest";
            NestOf(z, 14);
        }
    }
}
