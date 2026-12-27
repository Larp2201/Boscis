using System.Collections.Generic;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// What it's like to be a monster: how high your eyes are, how far you reach, and what your own arms and hands look like.
    /// They all have three fingers a hand, so the buttons work the same; how those look: tools/blender/make_paws.py.
    /// </summary>
    public sealed class MonsterBody
    {
        /// <summary>PC and phone: eyes this far above the floor.</summary>
        public float Eye;
        /// <summary>VR: how much bigger (or smaller) than a monkey you are; your reach and your height both grow with it.</summary>
        public float Size;
        public string Arm, Hand, Nail;
        /// <summary>Compared to a monkey's.</summary>
        public float Thick, HandSize;
        /// <summary>VR: its hands go this much further from its head than its size alone would take them.</summary>
        public float Reach = 1f;
        /// <summary>Its hand and its arm (one piece, used twice) as only you see them: Paw&lt;Paw&gt; and Arm&lt;Paw&gt;. Null = a monkey's.</summary>
        public string Paw;

        static MonsterBody B(float eye, float size, string arm, string hand, string nail, float thick, float handSize)
            => new MonsterBody { Eye = eye, Size = size, Arm = arm, Hand = hand, Nail = nail, Thick = thick, HandSize = handSize };

        static readonly Dictionary<MonsterKind, MonsterBody> All = new Dictionary<MonsterKind, MonsterBody>
        {
            { MonsterKind.Brute, B(1.85f, 1.85f, "Brute", "BruteSkin", "Claw", 3.1f, 2.9f) },
            { MonsterKind.Crawler, B(0.52f, 0.85f, "Crawler", "Crawler", "Claw", 0.75f, 0.95f) },
            { MonsterKind.Statue, B(1.6f, 1.45f, "Statue", "Statue", "Statue", 1.3f, 1.5f) },
            { MonsterKind.Mimic, B(0.95f, 1f, "Fur", "Limb", "Eye", 1f, 1f) },
            { MonsterKind.Wilt, B(1.5f, 1.4f, "Vine", "Vine", "Petal", 1.0f, 1.4f) },
            { MonsterKind.OreGolem, B(1.75f, 1.7f, "Rock", "Rock", "Gold", 2.9f, 2.6f) },
            { MonsterKind.Swarm, B(1.05f, 1f, "Crawler", "Crawler", "MonsterEye", 0.55f, 0.75f) },
            { MonsterKind.BunBun, B(0.42f, 0.62f, "White", "White", "Pink", 0.62f, 0.6f) },
            { MonsterKind.Hollow, B(1.95f, 1.9f, "Hollow", "Hollow", "Claw", 1.0f, 2.0f) },
            { MonsterKind.Gnash, B(1.3f, 1.35f, "Gnash", "Gnash", "Claw", 1.25f, 1.7f) },
            { MonsterKind.Sporeback, B(1.45f, 1.6f, "Sporeback", "Sporeback", "Claw", 2.3f, 2.4f) },
            { MonsterKind.Shard, B(1.8f, 1.6f, "Shard", "Shard", "ShardGlow", 1.0f, 1.8f) },
            { MonsterKind.Cinder, B(1.85f, 1.8f, "Cinder", "Cinder", "Lava", 2.4f, 2.6f) },
            { MonsterKind.Stitches, B(1.7f, 1.6f, "Stitches", "Stitches", "Claw", 1.9f, 2.2f) },
            { MonsterKind.Longneck, B(2.3f, 1.9f, "Longneck", "Longneck", "Claw", 1.0f, 1.9f) },
            { MonsterKind.Clown, B(1.75f, 1.65f, "ClownSuit", "White", "Claw", 2.1f, 2.2f) },
            { MonsterKind.Diver, B(1.7f, 1.65f, "DiverSuit", "Rubber", "Brass", 2.1f, 2.2f) },
            { MonsterKind.Conductor, B(1.95f, 1.8f, "Uniform", "White", "White", 1.4f, 1.9f) },
            { MonsterKind.Bacteria, B(2.1f, 1.9f, "Wire", "Wire", "Wire", 0.8f, 1.9f) },
            { MonsterKind.Partygoer, B(1.85f, 1.8f, "Partygoer", "Partygoer", "Partygoer", 1.9f, 2.2f) },
            { MonsterKind.Wyrm, B(1.75f, 1.7f, "Wyrm", "Wyrm", "Teeth", 1.0f, 1.5f) },
            { MonsterKind.Lurch, B(1.8f, 1.75f, "Lurch", "Lurch", "Claw", 1.5f, 2.2f) },
            { MonsterKind.Krampus, B(1.95f, 1.85f, "Krampus", "BruteSkin", "Claw", 1.9f, 2.2f) },
            { MonsterKind.Wendigo, B(2.1f, 2.0f, "Wendigo", "Wendigo", "Claw", 1.2f, 2.2f) },
            { MonsterKind.Warden, B(2.4f, 2.2f, "WardenStone", "WardenStone", "Gold", 2.4f, 2.9f) },
            { MonsterKind.Umbra, B(1.55f, 1.5f, "Shadow", "Shadow", "FogEye", 1.1f, 1.7f) },
        };
        static MonsterBody()
        {
            foreach (var kv in All) if (kv.Key != MonsterKind.Mimic) kv.Value.Paw = kv.Key.ToString();
            All[MonsterKind.Bacteria].Reach = 1.3f;
            All[MonsterKind.Wendigo].Reach = All[MonsterKind.Hollow].Reach = All[MonsterKind.Longneck].Reach = 1.12f;
        }
        public static MonsterBody Of(MonsterKind k) { MonsterBody b; return All.TryGetValue(k, out b) ? b : All[MonsterKind.Mimic]; }
    }
}
