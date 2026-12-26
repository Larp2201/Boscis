using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What something is made of on the inside. Stuffing = gore is switched off.</summary>
    public enum Inside : byte { Flesh, Plant, Crystal, Stone, Stuffing }

    /// <summary>
    /// Where monsters come apart: for every limb the joint it turns on, where it tears and which way the torn end looks.
    /// In metres, seen from the model's own origin, facing +Z. All of it was measured on the models.
    /// </summary>
    public static class Anatomy
    {
        public sealed class Cut
        {
            /// <summary>What it turns on, and its far end: a hand, a foot, the top of the head.</summary>
            public Vector3 Joint, Tip;
            /// <summary>The torn end on the body: its middle, which way it looks, half as wide and half as high as it is.</summary>
            public Vector3 At, Out;
            public Vector2 Wide;
            /// <summary>The same for the loose piece; the torn end on that one looks the other way.</summary>
            public Vector3 PieceAt, PieceOut;
            public Vector2 PieceWide;
            /// <summary>These parts of the limb are cut through there. The far side goes with the piece...</summary>
            public string[] Through = new string[0];
            /// <summary>...and of this one the near side stays on the body.</summary>
            public string Stub;
            /// <summary>The part of the body that's cut through too (a neck).</summary>
            public string Neck;
        }

        static readonly Dictionary<int, Cut> All = new Dictionary<int, Cut>();
        static int Key(MonsterKind k, Limb l) => (int)k << 4 | (int)l;

        /// <summary>Null: that doesn't come off.</summary>
        public static Cut Of(MonsterKind kind, Limb limb)
        {
            if (All.Count == 0) Fill();
            Cut c;
            return All.TryGetValue(Key(kind, limb), out c) ? c : null;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Cut Add(MonsterKind k, Limb l, Vector3 joint, Vector3 tip, Vector3 at, Vector3 outward, float wide, float high)
        {
            var c = new Cut { Joint = joint, Tip = tip, At = at, Out = outward.normalized, Wide = new Vector2(wide, high) };
            c.PieceAt = at;
            c.PieceOut = c.Out;
            c.PieceWide = c.Wide;
            return All[Key(k, l)] = c;
        }

        static void Head(MonsterKind k, Vector3 joint, Vector3 tip, Vector3 at, Vector3 outward, float wide, float high, Vector3 pieceAt, Vector3 pieceOut, float pieceWide, float pieceHigh, string neck, params string[] through)
        {
            var c = Add(k, Limb.Head, joint, tip, at, outward, wide, high);
            c.PieceAt = pieceAt;
            c.PieceOut = pieceOut.normalized;
            c.PieceWide = new Vector2(pieceWide, pieceHigh);
            c.Neck = neck;
            c.Through = through;
        }

        /// <summary>Given for the left one; the right one is its mirror image.</summary>
        static void Pair(MonsterKind k, Limb left, string part, Vector3 joint, Vector3 tip, Vector3 at, Vector3 outward, float wide, float high)
        {
            for (int side = 0; side < 2; side++)
            {
                var m = V(side == 0 ? 1f : -1f, 1f, 1f);
                var c = Add(k, (Limb)((int)left + side), Vector3.Scale(joint, m), Vector3.Scale(tip, m), Vector3.Scale(at, m), Vector3.Scale(outward, m), wide, high);
                if (part == null) continue;
                c.Stub = part + (side == 0 ? "L" : "R");
                c.Through = new[] { c.Stub };
            }
        }

        static void Fill()
        {
            var k = MonsterKind.Brute;
            Head(k, V(0, 1.95f, 0.2f), V(0, 2.4f, 0.45f), V(0, 1.966f, 0.27f), V(0, 0.3f, 0.95f), 0.158f, 0.166f, V(0, 2.03f, 0.26f), V(0, 0.3f, 0.95f), 0.205f, 0.185f, "Brute_Body", "Brute_Head");
            Pair(k, Limb.ArmL, "Brute_Arm", V(-0.52f, 1.74f, -0.03f), V(-0.85f, 0.1f, 0.25f), V(-0.613f, 1.563f, -0.03f), V(-0.49f, -0.87f, 0), 0.189f, 0.188f);
            Pair(k, Limb.LegL, "Brute_Leg", V(-0.2f, 0.88f, -0.05f), V(-0.25f, 0.03f, 0.12f), V(-0.238f, 0.706f, 0.018f), V(-0.17f, -0.918f, 0.356f), 0.164f, 0.165f);

            k = MonsterKind.Gnash;
            Head(k, V(0, 1.64f, 0.06f), V(0, 1.8f, 0.55f), V(0, 1.634f, 0.15f), V(0, 0.35f, 0.94f), 0.122f, 0.125f, V(0, 1.655f, 0.15f), V(0, 0.35f, 0.94f), 0.155f, 0.158f, "Gnash_Body", "Gnash_Head", "GnashMouth_Head");
            Pair(k, Limb.ArmL, "Gnash_Arm", V(-0.3f, 1.48f, 0.02f), V(-0.45f, 0.12f, 0.33f), V(-0.329f, 1.405f, -0.01f), V(-0.335f, -0.88f, -0.333f), 0.077f, 0.076f);
            Pair(k, Limb.LegL, "Gnash_Leg", V(-0.12f, 0.84f, -0.12f), V(-0.18f, 0.03f, 0.1f), V(-0.144f, 0.758f, -0.05f), V(-0.204f, -0.76f, 0.617f), 0.097f, 0.098f);

            k = MonsterKind.Hollow;
            Head(k, V(0, 2.6f, 0.08f), V(0, 3.2f, 0.15f), V(0, 2.602f, 0.087f), V(0, 0.854f, 0.52f), 0.072f, 0.071f, V(0, 2.68f, 0.10f), V(0, 0.6f, 0.8f), 0.135f, 0.15f, "Hollow_Body", "Hollow_Head");
            Pair(k, Limb.ArmL, "Hollow_Arm", V(-0.27f, 2.28f, -0.02f), V(-0.48f, 0.22f, 0.28f), V(-0.324f, 2.224f, -0.031f), V(-0.273f, -0.95f, -0.155f), 0.081f, 0.081f);
            Pair(k, Limb.LegL, "Hollow_Leg", V(-0.09f, 1.3f, -0.05f), V(-0.13f, 0.03f, 0.06f), V(-0.126f, 1.225f, -0.005f), V(-0.13f, -0.922f, 0.363f), 0.098f, 0.102f);

            // Its rocks only lean on each other: the break on the body sits on the body's own outside.
            k = MonsterKind.OreGolem;
            Head(k, V(0, 1.8f, 0.1f), V(0, 2.0f, 0.42f), V(0, 1.735f, 0.0f), V(0, 0.95f, 0.3f), 0.14f, 0.14f, V(0, 1.74f, 0.13f), V(0, 0.3f, 0.95f), 0.12f, 0.12f, null);
            Pair(k, Limb.ArmL, null, V(-0.55f, 1.6f, 0), V(-0.74f, 0.27f, 0.12f), V(-0.67f, 1.49f, -0.05f), V(-0.155f, -0.98f, 0.11f), 0.195f, 0.15f);
            Pair(k, Limb.LegL, null, V(-0.22f, 0.82f, -0.03f), V(-0.28f, 0.0f, 0.05f), V(-0.253f, 0.724f, -0.006f), V(-0.06f, -0.99f, 0.11f), 0.125f, 0.125f);
            foreach (var l in new[] { Limb.ArmL, Limb.ArmR, Limb.LegL, Limb.LegR })
            {
                var c = Of(k, l);
                float x = l == Limb.ArmL || l == Limb.LegL ? -1f : 1f;
                bool arm = l == Limb.ArmL || l == Limb.ArmR;
                c.At = arm ? V(0.575f * x, 1.59f, 0) : V(0.228f * x, 0.745f, -0.02f);
                c.Out = (arm ? V(0.75f * x, -0.62f, 0.2f) : V(0.35f * x, -0.9f, 0.2f)).normalized;
            }

            k = MonsterKind.Sporeback;
            Head(k, V(0, 1.40f, 0.22f), V(0, 1.5f, 0.6f), V(0, 1.392f, 0.223f), V(0, 0.35f, 0.94f), 0.3f, 0.168f, V(0, 1.411f, 0.273f), V(0, 0.35f, 0.94f), 0.173f, 0.149f, "Sporeback_Body", "Sporeback_Head");
            Pair(k, Limb.ArmL, "Sporeback_Arm", V(-0.46f, 1.40f, -0.02f), V(-0.8f, 0.1f, 0.25f), V(-0.55f, 1.32f, -0.039f), V(-0.65f, -0.75f, -0.1f), 0.154f, 0.156f);
            Pair(k, Limb.LegL, "Sporeback_Leg", V(-0.24f, 0.84f, -0.06f), V(-0.27f, 0.03f, 0.1f), V(-0.275f, 0.683f, 0.026f), V(-0.2f, -0.93f, 0.3f), 0.156f, 0.157f);

            // Ice and burnt stone: these snap where they're thin.
            k = MonsterKind.Shard;
            Head(k, V(0, 1.86f, 0), V(0, 2.4f, 0.2f), V(-0.02f, 1.83f, -0.04f), V(0, 0.95f, 0.3f), 0.097f, 0.12f, V(0, 1.864f, 0.06f), V(0, 0.9f, 0.4f), 0.099f, 0.12f, null);
            Pair(k, Limb.ArmL, null, V(-0.38f, 1.72f, -0.02f), V(-0.6f, 0.3f, 0.2f), V(-0.448f, 1.632f, -0.062f), V(-0.35f, -0.93f, -0.1f), 0.076f, 0.084f);
            Pair(k, Limb.LegL, null, V(-0.13f, 1.06f, -0.05f), V(-0.17f, 0.0f, 0.08f), V(-0.168f, 0.927f, 0.064f), V(-0.1f, -0.93f, 0.35f), 0.069f, 0.079f);

            k = MonsterKind.Cinder;
            Head(k, V(0, 1.94f, 0.10f), V(0, 2.2f, 0.5f), V(0, 1.896f, 0.136f), V(0, 0.8f, 0.6f), 0.24f, 0.2f, V(0, 1.98f, 0.169f), V(0, 0.35f, 0.94f), 0.187f, 0.2f, null);
            Pair(k, Limb.ArmL, null, V(-0.56f, 1.80f, -0.02f), V(-0.95f, 0.12f, 0.2f), V(-0.668f, 1.655f, -0.034f), V(-0.55f, -0.83f, -0.05f), 0.132f, 0.137f);
            Pair(k, Limb.LegL, null, V(-0.22f, 0.92f, -0.03f), V(-0.28f, 0.0f, 0.1f), V(-0.278f, 0.747f, 0.048f), V(-0.2f, -0.93f, 0.3f), 0.145f, 0.147f);

            k = MonsterKind.Wilt;
            Head(k, V(0, 1.95f, 0.2f), V(0, 2.3f, 0.5f), V(0, 1.978f, 0.225f), V(0, 0.35f, 0.94f), 0.073f, 0.079f, V(0, 1.965f, 0.225f), V(0, 0.35f, 0.94f), 0.105f, 0.105f, "Vine_Body", "Flesh_Maw");
            Pair(k, Limb.ArmL, "Vine_Arm", V(-0.05f, 1.45f, -0.05f), V(-0.58f, 0.66f, 0.82f), V(-0.103f, 1.476f, -0.039f), V(-0.91f, 0.368f, 0.19f), 0.057f, 0.058f);

            k = MonsterKind.Crawler;
            Head(k, V(0, 0.62f, 0.47f), V(0, 0.62f, 0.98f), V(0, 0.67f, 0.51f), V(0, 0.1f, 1f), 0.095f, 0.103f, V(0, 0.655f, 0.51f), V(0, 0.1f, 1f), 0.097f, 0.075f, "Crawler_Body", "Crawler_Head");
            for (int i = 0; i < 3; i++)
            {
                float z = i == 0 ? 0.24f : i == 1 ? -0.02f : -0.28f, lean = i == 0 ? 0.283f : i == 1 ? 0f : -0.281f;
                Pair(k, (Limb)((int)Limb.LegL + i * 2), null, V(-0.17f, 0.64f, z), V(-0.94f, 0.02f, i == 0 ? 0.63f : i == 1 ? -0.02f : -0.66f), V(-0.17f, 0.64f, z), V(-0.56f, 0.78f, lean), 0.053f, 0.053f);
            }

            // One solid lump each: these two break straight across.
            All[Key(MonsterKind.Statue, Limb.Head)] = new Cut { At = V(0, 1.87f, 0.02f), Out = Vector3.up, Wide = new Vector2(0.15f, 0.17f) };
            All[Key(MonsterKind.Statue, Limb.LegL)] = new Cut { At = V(0, 1.0f, 0), Out = Vector3.down, Wide = new Vector2(0.205f, 0.18f) };
            All[Key(MonsterKind.BunBun, Limb.Head)] = new Cut { At = V(0, 0.235f, 0.033f), Out = Vector3.up, Wide = new Vector2(0.085f, 0.13f) };
        }

        /// <summary>Where its belly opens up.</summary>
        public static void Belly(MonsterKind k, out Vector3 at, out Vector3 outward, out float size)
        {
            outward = Vector3.forward;
            switch (k)
            {
                case MonsterKind.Brute: at = V(0, 1.12f, 0.285f); size = 0.17f; return;
                case MonsterKind.Gnash: at = V(0, 1.1f, -0.115f); size = 0.085f; return;
                case MonsterKind.Hollow: at = V(0, 1.62f, -0.06f); size = 0.07f; return;
                case MonsterKind.OreGolem: at = V(0, 1.22f, 0.36f); size = 0.17f; return;
                case MonsterKind.Sporeback: at = V(0, 1.05f, 0.40f); size = 0.17f; return;
                case MonsterKind.Shard: at = V(0, 1.3f, 0.05f); size = 0.07f; return;
                case MonsterKind.Cinder: at = V(0, 1.2f, 0.28f); size = 0.15f; return;
                case MonsterKind.Crawler: at = V(0, 0.52f, -0.05f); outward = V(0, -1f, 0.1f).normalized; size = 0.1f; return;
                default: at = V(0, 1.2f, 0.1f); size = 0.07f; return;
            }
        }

        public static Inside Of(MonsterKind k) => !Save.Gore && !Limbs.Stony(k) ? Inside.Stuffing : k == MonsterKind.Wilt || k == MonsterKind.Sporeback ? Inside.Plant : k == MonsterKind.OreGolem || k == MonsterKind.Shard ? Inside.Crystal : k == MonsterKind.Statue || k == MonsterKind.Cinder ? Inside.Stone : Inside.Flesh;

        /// <summary>What it's covered in.</summary>
        public static Material Skin(MonsterKind k)
        {
            switch (k)
            {
                case MonsterKind.OreGolem: return Palette.ModelMat("Rock");
                case MonsterKind.Wilt: return Palette.ModelMat("Vine");
                case MonsterKind.Sporeback: return Palette.ModelMat("Sporeback");
                case MonsterKind.Shard: return Palette.ModelMat("Shard");
                case MonsterKind.Cinder: return Palette.ModelMat("Cinder");
                case MonsterKind.BunBun: return Palette.ModelMat("White");
                case MonsterKind.Umbra: return Palette.ModelMat("Shadow");
                case MonsterKind.Swarm: return Palette.ModelMat("Crawler");
                case MonsterKind.Mimic: return Palette.ModelMat("Fur");
                default: return Palette.ModelMat(k.ToString());
            }
        }

        /// <summary>Looking along something, the right way up for how the widths were measured.</summary>
        public static Quaternion Facing(Vector3 way) => Quaternion.LookRotation(way, Mathf.Abs(way.normalized.y) > 0.98f ? Vector3.back : Vector3.up);
    }
}
