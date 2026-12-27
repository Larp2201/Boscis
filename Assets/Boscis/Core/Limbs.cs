using System;
using System.Collections.Generic;

namespace Boscis.Core
{
    /// <summary>What a monster comes apart into. The Crawler's six legs go from front to back: LegL, LegL1, LegL2 on its left.</summary>
    public enum Limb : byte { Body, Head, ArmL, ArmR, LegL, LegR, LegL1, LegR1, LegL2, LegR2 }

    /// <summary>
    /// Taking monsters apart: which limbs they have, what losing one does to them, and how it travels over the network.
    /// A monster's number (NetThing.Variant) is its kind in the lowest four bits and a bit for everything it has lost above that;
    /// for the Swarm that's how many of its bugs are dead.
    /// </summary>
    public static class Limbs
    {
        /// <summary>Which limb a part of the model goes with. tools/blender/make_hulls.py sorts them the same way.</summary>
        public static Limb Of(MonsterKind kind, string part)
        {
            if (kind == MonsterKind.Crawler && (part == "Crawler_Head" || part == "BruteSkin_Jaws" || part == "MonsterEye_Body" || part == "Teeth_Body")) return Limb.Head;
            int cut = part.IndexOf('_');
            string tail = part.Substring(cut + 1);
            char last = tail.Length > 0 ? tail[tail.Length - 1] : ' ';
            if (tail.StartsWith("ArmLeaf", StringComparison.Ordinal)) return Limb.Body; // the leaves the Wilt's arms grow out of
            if (tail.StartsWith("Arm", StringComparison.Ordinal)) return last == 'L' ? Limb.ArmL : Limb.ArmR;
            if (tail.StartsWith("Leg", StringComparison.Ordinal))
            {
                bool left = tail.Length > 3 && tail[3] == 'L';
                int row = last >= '0' && last <= '2' ? last - '0' : 0;
                return (Limb)((left ? (int)Limb.LegL : (int)Limb.LegR) + row * 2);
            }
            return tail.StartsWith("Head", StringComparison.Ordinal) || tail == "Jaw" || tail == "Mouth" || tail == "Maw" ? Limb.Head : Limb.Body;
        }

        static readonly Limb[] None = new Limb[0], Walker = { Limb.Head, Limb.ArmL, Limb.ArmR, Limb.LegL, Limb.LegR, Limb.Body },
            Spider = { Limb.Head, Limb.LegL, Limb.LegR, Limb.LegL1, Limb.LegR1, Limb.LegL2, Limb.LegR2, Limb.Body },
            Plant = { Limb.Head, Limb.ArmL, Limb.ArmR }, Stone = { Limb.Head, Limb.LegL }, Monkey = { Limb.Head, Limb.ArmL, Limb.ArmR, Limb.Body };

        /// <summary>Everything you can tear off it. Body = its belly: that one opens up.</summary>
        public static IReadOnlyList<Limb> Has(MonsterKind kind)
        {
            switch (kind)
            {
                case MonsterKind.Crawler: return Spider;
                case MonsterKind.Wilt: return Plant;
                case MonsterKind.Statue: return Stone;
                case MonsterKind.Mimic: return Monkey;
                case MonsterKind.Swarm:
                case MonsterKind.BunBun:
                case MonsterKind.Wyrm:
                case MonsterKind.Umbra: return None;
                default: return Walker;
            }
        }

        /// <summary>Rock, not flesh: no blood, and nothing inside.</summary>
        public static bool Stony(MonsterKind kind) => kind == MonsterKind.OreGolem || kind == MonsterKind.Statue || kind == MonsterKind.Shard || kind == MonsterKind.Cinder || kind == MonsterKind.Warden;

        public static int Bit(Limb l) => l == Limb.Body ? 1 << 9 : 1 << ((int)l - 1);
        public static ushort Pack(MonsterKind kind, int lost) => (ushort)((int)kind & 31 | (lost & 1023) << 5);
        public static MonsterKind KindOf(ushort variant) => (MonsterKind)(variant & 31);
        public static int LostOf(ushort variant) => variant >> 5 & 1023;

        // A loose piece of a monster: the lowest three bits are 7 (the others are pieces of monkey), then the kind, then the limb.
        public static ushort Piece(MonsterKind kind, Limb l) => (ushort)(7 | ((int)kind & 31) << 3 | (int)l << 8);
        /// <summary>The top bit marks half a monkey: that's a 7 as well, but not a monster's.</summary>
        public const int HalfMonkey = 1 << 15;
        public static bool IsPiece(ushort part) => (part & 7) == 7 && (part & HalfMonkey) == 0;
        public static MonsterKind PieceKind(ushort part) => (MonsterKind)(part >> 3 & 31);
        public static Limb PieceLimb(ushort part) => (Limb)(part >> 8 & 15);

        /// <summary>It can't live without this one.</summary>
        public static bool Deadly(MonsterKind kind, Limb l) => l == Limb.Head || l == Limb.Body || kind == MonsterKind.Statue;

        /// <summary>How much of its health is in this limb: losing it costs that, and shooting that much off it takes it off.</summary>
        public static float Share(MonsterKind kind, Limb l)
        {
            if (Deadly(kind, l)) return l == Limb.Head ? 0.6f : 1f;
            return kind == MonsterKind.Crawler ? 0.16f : 0.26f;
        }

        static bool Gone(int lost, Limb l) => (lost & Bit(l)) != 0;

        /// <summary>How fast it still is, compared to a whole one.</summary>
        public static float Speed(MonsterKind kind, int lost)
        {
            if (lost == 0) return 1f;
            int arms = (Gone(lost, Limb.ArmL) ? 0 : 1) + (Gone(lost, Limb.ArmR) ? 0 : 1);
            switch (kind)
            {
                case MonsterKind.Crawler:
                {
                    int legs = 6;
                    foreach (var l in Spider) if (l >= Limb.LegL && Gone(lost, l)) legs--;
                    return legs == 0 ? 0f : legs == 1 ? 0.08f : 0.16f + legs * 0.14f;
                }
                case MonsterKind.Mimic: return arms == 2 ? 1f : arms == 1 ? 0.5f : 0f;
                case MonsterKind.Sporeback:
                case MonsterKind.Shard:
                case MonsterKind.Cinder:
                case MonsterKind.Stitches:
                case MonsterKind.Longneck:
                case MonsterKind.Clown:
                case MonsterKind.Diver:
                case MonsterKind.Conductor:
                case MonsterKind.Bacteria:
                case MonsterKind.Partygoer:
                case MonsterKind.Lurch:
                case MonsterKind.Krampus:
                case MonsterKind.Wendigo:
                case MonsterKind.Warden:
                case MonsterKind.Brute:
                case MonsterKind.OreGolem:
                case MonsterKind.Hollow:
                case MonsterKind.Gnash:
                {
                    int legs = (Gone(lost, Limb.LegL) ? 0 : 1) + (Gone(lost, Limb.LegR) ? 0 : 1);
                    return legs == 2 ? 1f : legs == 1 ? 0.55f : arms == 2 ? 0.34f : arms == 1 ? 0.2f : 0f;
                }
                default: return 1f;
            }
        }

        /// <summary>How far it still reaches, compared to a whole one.</summary>
        public static float Reach(MonsterKind kind, int lost)
        {
            if (kind == MonsterKind.Crawler || kind == MonsterKind.Swarm || kind == MonsterKind.Wyrm) return 1f;
            int arms = (Gone(lost, Limb.ArmL) ? 0 : 1) + (Gone(lost, Limb.ArmR) ? 0 : 1);
            return arms == 2 ? 1f : arms == 1 ? 0.88f : 0.62f;
        }

        public const int Bugs = 12;
        /// <summary>How many of the Swarm's bugs are dead when it has this much health left.</summary>
        public static int DeadBugs(int hp, int full) => hp <= 0 ? Bugs : Math.Min(Bugs - 1, (int)((full - hp) * Bugs / (float)full));
    }
}
