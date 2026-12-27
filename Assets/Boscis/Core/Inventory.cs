using System;
using System.Collections.Generic;

namespace Boscis.Core
{
    public enum PocketKind : byte { Empty, Gun, SpawnGun, Pickaxe, Prop, Part }

    /// <summary>What one body slot holds: a gun or tool, or something you picked up off the floor.</summary>
    public struct Pocket : IEquatable<Pocket>
    {
        public PocketKind Kind;
        public ushort Variant;    // WeaponId, prop number or body part
        public Pocket(PocketKind kind, int variant = 0) { Kind = kind; Variant = (ushort)variant; }
        public bool Empty => Kind == PocketKind.Empty;
        /// <summary>Guns and tools belong to their slot: let go and they jump back in. Loose things really leave it.</summary>
        public bool Tool => Kind == PocketKind.Gun || Kind == PocketKind.SpawnGun || Kind == PocketKind.Pickaxe;
        public bool Equals(Pocket o) => Kind == o.Kind && Variant == o.Variant;
        public override bool Equals(object o) => o is Pocket && Equals((Pocket)o);
        public override int GetHashCode() => (int)Kind * 65536 + Variant;
    }

    /// <summary>
    /// The slots on your body (hips first, then over the shoulders). Most modes give you one, PvP two and Sandbox four.
    /// <see cref="Out"/> is the slot whose gun or tool is in your hand right now.
    /// </summary>
    public sealed class Inventory
    {
        public const int Most = 4;
        Pocket[] _slots = new Pocket[0];
        public int Count => _slots.Length;
        public int Out { get; private set; } = -1;
        public Pocket this[int i] => i >= 0 && i < _slots.Length ? _slots[i] : default(Pocket);
        public Pocket Held => this[Out];

        /// <summary>null = walking around the lab: the guns you bought and a pickaxe.</summary>
        public static int SlotsFor(GameMode? mode)
        {
            if (!mode.HasValue) return Most;
            switch (mode.Value)
            {
                case GameMode.OpenWorld:
                case GameMode.Sandbox: return 4;
                case GameMode.PvP:
                case GameMode.War:
                case GameMode.Siege:
                case GameMode.Duel:
                case GameMode.Ultras:            // the flag and a flare
                case GameMode.LastMonkey:
                case GameMode.Wilds: case GameMode.Royale: case GameMode.Cabin: case GameMode.Pirates:           // a sword and a gun
                case GameMode.Agent: return 2;
                case GameMode.HideAndSeek:       // you're a crate, or looking for one
                case GameMode.Sumo:
                case GameMode.Cheated:
                case GameMode.PipeDreams:
                case GameMode.Backrooms:
                case GameMode.General:
                case GameMode.Band:
                case GameMode.Talent:
                case GameMode.Parkour:
                case GameMode.Derby:
                case GameMode.HotPotato:
                case GameMode.RussianRoulette:   // you're sitting at a table
                    return 0;
                default: return 1;
            }
        }

        public void Reset(int slots)
        {
            _slots = new Pocket[Math.Max(0, Math.Min(Most, slots))];
            Out = -1;
        }

        public int FirstFree { get { for (int i = 0; i < _slots.Length; i++) if (_slots[i].Empty) return i; return -1; } }

        public int Find(Pocket p) { for (int i = 0; i < _slots.Length; i++) if (_slots[i].Equals(p)) return i; return -1; }

        /// <summary>Put something in a slot: a free one if there is one, otherwise it takes the place of a gun you're holding or the first tool.
        /// Returns the slot, or -1 if there's no room at all.</summary>
        public int Put(Pocket p, bool swap = false)
        {
            if (p.Empty) return -1;
            int i = p.Tool ? Find(p) : -1;
            if (i >= 0) return i;
            i = FirstFree;
            if (i < 0 && swap)
            {
                if (Out >= 0) i = Out;
                else for (int k = 0; k < _slots.Length && i < 0; k++) if (_slots[k].Tool) i = k;
            }
            if (i < 0) return -1;
            if (i == Out) Out = -1;
            _slots[i] = p;
            return i;
        }

        public bool PutIn(int slot, Pocket p)
        {
            if (slot < 0 || slot >= _slots.Length || !_slots[slot].Empty || p.Empty) return false;
            _slots[slot] = p;
            return true;
        }

        /// <summary>Take a gun or tool in your hand (it keeps its slot).</summary>
        public bool Draw(int slot)
        {
            if (!this[slot].Tool) return false;
            Out = slot;
            return true;
        }

        public void Holster() => Out = -1;

        /// <summary>Take a loose thing out for good.</summary>
        public Pocket TakeOut(int slot)
        {
            var p = this[slot];
            if (p.Empty) return p;
            _slots[slot] = default(Pocket);
            if (Out == slot) Out = -1;
            return p;
        }

        /// <summary>The next slot with a gun or tool after the one in your hand; -1 = empty hands.</summary>
        public int NextTool()
        {
            for (int i = Out + 1; i < _slots.Length; i++) if (_slots[i].Tool) return i;
            return -1;
        }

        /// <summary>Only the guns go: your spawn gun and pickaxe stay.</summary>
        public void ClearGuns()
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Kind == PocketKind.Gun) { _slots[i] = default(Pocket); if (Out == i) Out = -1; }
        }

        /// <summary>Everything that isn't a loose thing goes (a new round hands out new guns).</summary>
        public void ClearTools()
        {
            for (int i = 0; i < _slots.Length; i++) if (_slots[i].Tool) _slots[i] = default(Pocket);
            Out = -1;
        }
    }
}
