using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Boscis.Core
{
    /// <summary>One piece of land on the general's table.</summary>
    public sealed class Land
    {
        public string Name { get; }
        /// <summary>Where it is on the table (metres from the middle; blue lives in the north-east).</summary>
        public float X { get; }
        public float Z { get; }
        /// <summary>The battlefield you fight on when somebody wants it.</summary>
        public string Map { get; }
        /// <summary>Gold per turn.</summary>
        public int Gold { get; }
        public int[] Next { get; }
        public Land(string name, float x, float z, string map, int gold, params int[] next) { Name = name; X = x; Z = z; Map = map; Gold = gold; Next = next; }
    }

    public enum Troop { Foot, Bows, Horse }

    /// <summary>What a move on the table came to.</summary>
    public enum MoveIs { No, Moved, Took, Battle }

    /// <summary>
    /// THE GENERAL: a war on a table. Two empires, fourteen lands, armies you pick up and put down. Every land pays gold, gold buys soldiers.
    /// When two armies meet there's a battle: you can fight it yourself (the War mode, with these armies) or let them get on with it.
    /// Red is the players, blue the game. Whoever takes the other's capital has won.
    /// </summary>
    public sealed class Realm
    {
        public const int Red = 0, Blue = 1, Nobody = 2, RedHome = 0, BlueHome = 13, Most = 60, Batch = 5;

        public static readonly Land[] Lands =
        {
            new Land("Nose Keep", -2.6f, -1.45f, "war_castle", 45, 1, 2, 3),
            new Land("Peel Harbour", -1.15f, -1.75f, "war_beach", 25, 0, 3, 4),
            new Land("Old Grove", -2.7f, -0.1f, "war_ancient", 20, 0, 3, 5, 7),
            new Land("The Mud", -1.35f, -0.45f, "war_trench", 15, 0, 1, 2, 4, 6, 7),
            new Land("Long Sands", 0.25f, -1.7f, "war_beach", 20, 1, 3, 6, 9),
            new Land("Frozen Shrine", -2.45f, 1.35f, "war_japan", 25, 2, 7, 8),
            new Land("Dust Town", 0.1f, -0.35f, "war_desert", 30, 3, 4, 7, 9, 10, 11),
            new Land("Middle Stones", -1.05f, 0.75f, "war_ancient", 20, 2, 3, 5, 6, 8, 11),
            new Land("Snow Pass", -0.75f, 1.8f, "war_japan", 15, 5, 7, 11),
            new Land("Red Gate", 1.55f, -1.3f, "war_castle", 25, 4, 6, 10, 12),
            new Land("Burnt Fields", 1.4f, 0.15f, "war_trench", 15, 6, 9, 11, 12, 13),
            new Land("Sand Sea", 0.65f, 1.3f, "war_desert", 20, 6, 7, 8, 10, 13),
            new Land("East Grove", 2.75f, -0.45f, "war_ancient", 20, 9, 10, 13),
            new Land("Cheek Keep", 2.55f, 1.3f, "war_castle", 45, 10, 11, 12),
        };
        public static int Count => Lands.Length;

        public readonly int[] Owner = new int[Lands.Length];
        /// <summary>[land, kind of soldier]</summary>
        public readonly int[,] Men = new int[Lands.Length, 3];
        /// <summary>Armies that already marched this turn.</summary>
        public readonly bool[] Tired = new bool[Lands.Length];
        public readonly int[] Gold = { 120, 120 };
        public int Turn = 1;
        /// <summary>Whose turn it is.</summary>
        public int Side = Red;
        /// <summary>A battle that waits for an answer: from this land to that one, or -1.</summary>
        public int From = -1, To = -1;
        public bool Fighting => From >= 0;

        public static Realm Fresh()
        {
            var r = new Realm();
            for (int i = 0; i < Count; i++) { r.Owner[i] = Nobody; r.Put(i, 4 + i % 3 * 2, i % 2 * 3, 0); }
            foreach (int i in new[] { 0, 1, 2 }) r.Owner[i] = Red;
            foreach (int i in new[] { 13, 12, 11 }) r.Owner[i] = Blue;
            r.Put(0, 12, 8, 5); r.Put(1, 6, 4, 0); r.Put(2, 6, 0, 2);
            r.Put(13, 12, 8, 5); r.Put(12, 6, 4, 0); r.Put(11, 6, 0, 2);
            return r;
        }
        void Put(int land, int foot, int bows, int horse) { Men[land, 0] = foot; Men[land, 1] = bows; Men[land, 2] = horse; }

        public int Size(int land) => Men[land, 0] + Men[land, 1] + Men[land, 2];
        public static bool Borders(int a, int b) => a >= 0 && a < Count && Array.IndexOf(Lands[a].Next, b) >= 0;
        public int Holds(int side) => Owner.Count(o => o == side);
        public int Income(int side) { int n = 0; for (int i = 0; i < Count; i++) if (Owner[i] == side) n += Lands[i].Gold; return n; }
        public static int Price(Troop t) => t == Troop.Foot ? 30 : t == Troop.Bows ? 40 : 60;

        /// <summary>Who has won: 0, 1, or -1 (still at it).</summary>
        public int Winner => Owner[BlueHome] == Red ? Red : Owner[RedHome] == Blue ? Blue : -1;

        // ---------------------------------------------------------------- marching

        /// <summary>The whole army of a land goes next door.</summary>
        public MoveIs Move(int from, int to)
        {
            if (Fighting || from < 0 || from >= Count || Owner[from] != Side || Tired[from] || Size(from) == 0 || !Borders(from, to)) return MoveIs.No;
            if (Owner[to] == Side)
            {
                if (Size(from) + Size(to) > Most) return MoveIs.No;
                for (int k = 0; k < 3; k++) { Men[to, k] += Men[from, k]; Men[from, k] = 0; }
                Tired[to] = true;
                return MoveIs.Moved;
            }
            if (Size(to) == 0) { March(from, to); return MoveIs.Took; }
            From = from; To = to;
            return MoveIs.Battle;
        }

        void March(int from, int to)
        {
            Owner[to] = Owner[from];
            for (int k = 0; k < 3; k++) { Men[to, k] = Men[from, k]; Men[from, k] = 0; }
            Tired[to] = true;
        }

        public bool Recruit(int land, Troop t)
        {
            if (Fighting || land < 0 || land >= Count || Owner[land] != Side || Gold[Side] < Price(t) || Size(land) + Batch > Most) return false;
            Gold[Side] -= Price(t);
            Men[land, (int)t] += Batch;
            return true;
        }

        // ---------------------------------------------------------------- battles

        /// <summary>How strong an army is against this other one: spears stop horses, horses ride down archers, archers shoot spears.</summary>
        public double Might(int land, int against)
        {
            double n = Math.Max(1, Size(against)), f = Men[against, 0] / n, b = Men[against, 1] / n, h = Men[against, 2] / n;
            return Men[land, 0] * (1 + 0.5 * h - 0.2 * b) + Men[land, 1] * (1.15 + 0.4 * f - 0.4 * h) + Men[land, 2] * (1.8 + 0.6 * b - 0.6 * f);
        }

        /// <summary>The chance that whoever attacks wins, if nobody of you goes along.</summary>
        public double Odds(int from, int to)
        {
            double a = Math.Pow(Might(from, to), 1.6), d = Math.Pow(Might(to, from) * (to == RedHome || to == BlueHome ? 1.35 : 1.12), 1.6);
            return a / Math.Max(0.001, a + d);
        }

        /// <summary>They got on with it. True: the attacker won.</summary>
        public bool Auto(Random rng)
        {
            double odds = Odds(From, To);
            bool won = rng.NextDouble() < odds;
            double close = 1 - Math.Abs(odds - 0.5) * 2; // a close fight costs the most
            Fought(won, (float)(0.85 - 0.55 * close - 0.1 * rng.NextDouble()));
            return won;
        }

        /// <summary>The battle's over. <paramref name="left"/>: how much of the winner's army is still standing, 0..1.</summary>
        public void Fought(bool attackerWon, float left)
        {
            if (!Fighting) return;
            int won = attackerWon ? From : To, lost = attackerWon ? To : From;
            int side = Owner[lost];
            left = Math.Max(0.15f, Math.Min(1f, left));
            for (int k = 0; k < 3; k++) Men[won, k] = (int)Math.Ceiling(Men[won, k] * left);
            // A quarter of the losers gets home, if there's a home next door.
            var run = new int[3];
            for (int k = 0; k < 3; k++) { run[k] = Men[lost, k] / 4; Men[lost, k] = 0; }
            int home = lost == From ? From : Lands[lost].Next.Where(i => i != From && Owner[i] == side).OrderByDescending(i => Lands[i].Gold).DefaultIfEmpty(-1).First();
            if (home >= 0 && side != Nobody && Size(home) + run.Sum() <= Most) for (int k = 0; k < 3; k++) Men[home, k] += run[k];
            if (attackerWon) March(From, To); else Tired[From] = true;
            From = To = -1;
        }

        /// <summary>Tickets and soldiers for the War mode: how many of each side stand on the field, and how much each side can take.</summary>
        public static int Field(int men) => Math.Max(5, Math.Min(War.Side, 4 + men / 3));
        public static float Tickets(int men) => Math.Max(20f, Math.Min(150f, 14f + men * 2.6f));
        /// <summary>The bot number n of an army: what it is (a class of that battlefield).</summary>
        public int ClassFor(int land, string map, int n)
        {
            int size = Math.Max(1, Size(land)), at = n * 37 % size;
            var all = War.Of(map);
            var kind = at < Men[land, 0] ? Troop.Foot : at < Men[land, 0] + Men[land, 1] ? Troop.Bows : Troop.Horse;
            for (int i = 0; i < all.Count; i++)
            {
                int c = (i + n) % all.Count;
                if (War.KindOf(all[c]) == kind) return c;
            }
            return n % all.Count;
        }

        // ---------------------------------------------------------------- turns

        /// <summary>The other side's turn. Everybody's rested, and whoever starts now gets paid.</summary>
        public void EndTurn()
        {
            if (Fighting) return;
            Side = 1 - Side;
            if (Side == Red) Turn++;
            for (int i = 0; i < Count; i++) Tired[i] = false;
            Gold[Side] += Income(Side);
        }

        /// <summary>One thing the other general does. False: it has nothing more to do. Afterwards look at Fighting: maybe it's coming for you.</summary>
        public bool Think(Random rng, out int from, out int to)
        {
            from = to = -1;
            if (Fighting) return false;
            // Soldiers first, where they're needed: next to somebody dangerous.
            int front = -1;
            double worst = -1;
            for (int i = 0; i < Count; i++)
            {
                if (Owner[i] != Side || Size(i) + Batch > Most) continue;
                double danger = Lands[i].Next.Where(n => Owner[n] != Side).Select(n => (double)Size(n) + (Owner[n] == 1 - Side ? 10 : 0)).DefaultIfEmpty(-1).Max();
                if (danger < 0) continue;
                danger += (i == RedHome || i == BlueHome ? 12 : 0) - Size(i) * 0.4 + rng.NextDouble() * 6;
                if (danger > worst || front < 0) { worst = danger; front = i; }
            }
            if (front >= 0 && Gold[Side] >= Price(Troop.Horse))
            {
                var t = (Troop)rng.Next(3);
                if (Recruit(front, t)) { from = to = front; return true; }
            }
            // Then the best attack.
            double best = 0.58;
            for (int i = 0; i < Count; i++)
            {
                if (Owner[i] != Side || Tired[i] || Size(i) < 4) continue;
                foreach (int n in Lands[i].Next)
                {
                    if (Owner[n] == Side) continue;
                    double odds = Size(n) == 0 ? 0.95 : Odds(i, n);
                    if (n == RedHome || n == BlueHome) odds += 0.12;
                    // Don't leave the capital alone when somebody's next door.
                    if ((i == RedHome || i == BlueHome) && Lands[i].Next.Any(x => Owner[x] == 1 - Side && Size(x) > 6)) odds -= 0.25;
                    odds += rng.NextDouble() * 0.06;
                    if (odds > best) { best = odds; from = i; to = n; }
                }
            }
            if (from >= 0) { Move(from, to); return true; }
            // The rest walks to where something's happening.
            for (int i = 0; i < Count; i++)
            {
                if (Owner[i] != Side || Tired[i] || Size(i) < 5 || i == RedHome || i == BlueHome || Lands[i].Next.Any(n => Owner[n] != Side)) continue;
                int step = Toward(i);
                if (step < 0 || Move(i, step) == MoveIs.No) continue;
                from = i; to = step;
                return true;
            }
            return false;
        }

        /// <summary>The first step on the shortest way to somebody else's land.</summary>
        int Toward(int start)
        {
            var came = new Dictionary<int, int> { { start, start } };
            var q = new Queue<int>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                int at = q.Dequeue();
                if (Owner[at] != Side) { while (came[at] != start) at = came[at]; return Owner[at] == Side ? at : -1; }
                foreach (int n in Lands[at].Next) if (!came.ContainsKey(n)) { came[n] = at; q.Enqueue(n); }
            }
            return -1;
        }

        // ---------------------------------------------------------------- remembering

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append(Turn).Append(',').Append(Side).Append(',').Append(Gold[0]).Append(',').Append(Gold[1]).Append(',').Append(From).Append(',').Append(To);
            for (int i = 0; i < Count; i++) sb.Append(';').Append(Owner[i]).Append(',').Append(Men[i, 0]).Append(',').Append(Men[i, 1]).Append(',').Append(Men[i, 2]).Append(',').Append(Tired[i] ? 1 : 0);
            return sb.ToString();
        }

        /// <summary>From a save, or over the net. Null when it's nonsense.</summary>
        public static Realm Read(string s)
        {
            var rows = (s ?? "").Split(';');
            if (rows.Length != Count + 1) return null;
            var r = new Realm();
            int[] a;
            if (!Row(rows[0], 6, out a) || a[1] < 0 || a[1] > 1 || a[4] >= Count || a[5] >= Count) return null;
            r.Turn = a[0]; r.Side = a[1]; r.Gold[0] = a[2]; r.Gold[1] = a[3]; r.From = a[4]; r.To = a[5];
            if (r.From < 0 || r.To < 0) r.From = r.To = -1;
            for (int i = 0; i < Count; i++)
            {
                if (!Row(rows[i + 1], 5, out a) || a[0] < 0 || a[0] > 2 || a[1] < 0 || a[2] < 0 || a[3] < 0) return null;
                r.Owner[i] = a[0]; r.Put(i, a[1], a[2], a[3]); r.Tired[i] = a[4] == 1;
            }
            return r;
        }
        static bool Row(string s, int n, out int[] a)
        {
            var p = s.Split(',');
            a = new int[n];
            if (p.Length != n) return false;
            for (int i = 0; i < n; i++) if (!int.TryParse(p[i], out a[i])) return false;
            return true;
        }
    }
}
