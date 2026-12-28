using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The islands' other side (host): tills and a bank to rob, police, gangs and the army, things to steal and somebody who buys them,
    /// guns and cars for sale, the plane that goes back and forth, and people in the streets wherever you are.
    /// </summary>
    public partial class IslandMode
    {
        /// <summary>What a request (ActKind.Deal) is about.</summary>
        public const int Gun = 1, Ride = 2, Rob = 3, Bag = 4, Eat = 5, Gold = 6, Hijack = 7, Replay = 8;
        const float Drilling = 18f, VaultRest = 300f, TillRest = 180f, LootRest = 240f;

        protected override bool Combat => true;
        public override bool AtWar => false;
        /// <summary>Monkeys who live here and those who shoot at you are fair game. Each other: only if the lobby voted for that.</summary>
        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && (by.IsBot || target.IsBot || (World.Rules & (ushort)LobbyRules.Pvp) != 0);

        sealed class Crook
        {
            public readonly Heat Heat = new Heat();
            public readonly Swag Bag = new Swag();
            public float Deal, Drill, Told, Sent;
            public int Nr;
            public bool Seen;
        }
        readonly Dictionary<Actor, Crook> _crooks = new Dictionary<Actor, Crook>();
        Crook Of(Actor a) { Crook c; if (!_crooks.TryGetValue(a, out c)) _crooks[a] = c = new Crook(); return c; }

        sealed class Post { public IslandMap.Den Den; public readonly List<RunnerBot> Men = new List<RunnerBot>(); public float Rest; public bool Up, Alarm; }
        readonly List<Post> _posts = new List<Post>();
        sealed class Robbery { public Actor By; public int Shop; public float Left, Next; public int Money, Bits; }
        readonly List<Robbery> _robberies = new List<Robbery>();
        sealed class Cop { public RunnerBot Bot; public Actor After; public float Lost; }
        readonly List<Cop> _police = new List<Cop>();
        readonly List<RunnerBot> _folk = new List<RunnerBot>();
        readonly HashSet<RunnerBot> _scared = new HashSet<RunnerBot>();
        readonly List<NetThing> _bought = new List<NetThing>();
        float[] _till, _loot;
        float _vault, _think, _crowd, _busy;
        bool _open, _changed;
        Shuttle _plane;
        /// <summary>For the automatic playtest.</summary>
        public static int Robbed, Sold, Guards, Cops, Flights, Hijacked;

        /// <summary>Is the bank's vault open?</summary>
        public static bool Open;
        public void DevStars(int n) { foreach (var a in People) { if (n <= 0) { Of(a).Heat.Clear(); _changed = true; } else Wanted(a, n, "Test"); } }

        void Begins()
        {
            Open = false;
            Robbed = Sold = Guards = Cops = Flights = Hijacked = 0;
            _till = new float[IslandMap.Shops.Count];
            _loot = new float[IslandMap.Riches.Count];
            foreach (var d in IslandMap.Hideouts) _posts.Add(new Post { Den = d });
            foreach (var a in Actors) { var b = a as BotActor; if (b != null) _folk.Add(b.Bot); }
            if (WithBots) for (int i = _folk.Count; i < 15; i++) _folk.Add(Extra(Street(null)));
            _plane = new Shuttle(Bring(SpawnItem.Airliner, IslandMap.Stands[0].position, 0f));
        }

        // ---------------------------------------------------------------- what everybody sees

        void Life(List<string> to)
        {
            for (int i = 0; i < _loot.Length; i++)
            {
                var l = IslandMap.Riches[i];
                if (_loot[i] <= 0f && (l.Den != 99 || _open)) to.Add(Mark("loot" + l.What, -1, l.At));
            }
            foreach (var kv in _crooks)
            {
                var c = kv.Value;
                if (kv.Key.Gone) continue;
                if (c.Bag.On) to.Add(Mark("stat-bag", kv.Key.Id, new Vector3(c.Bag.Count, c.Bag.Value, 0)));
                if (c.Heat.Stars > 0) to.Add(Mark("stat-star", kv.Key.Id, new Vector3(c.Heat.Stars, Mathf.Round(c.Heat.Hot * 5f) / 5f, 0)));
                if (c.Drill > 0f && !_open) to.Add(Mark("stat-drill", kv.Key.Id, new Vector3(Mathf.Floor(c.Drill) / Drilling, 0, 0)));
            }
            foreach (var r in _robberies) to.Add(Mark("stat-rob", r.By.Id, new Vector3(r.Shop, 0, 0)));
            if (_open) to.Add(Mark("stat-vault", -1, Vector3.zero));
        }

        // ---------------------------------------------------------------- asking

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Deal || !who.Alive || !Playing) return;
            var c = Of(who);
            switch (a.A)
            {
                case Gun: { var w = Weapons.Get((WeaponId)a.B); if (w != null) who.Also(w.Id); return; }
                case Gold: Sold++; return;
                case Eat: if (Treat(who)) return; who.Hp = Mathf.Min(who.MaxHp, who.Hp + Mathf.Clamp(a.B, 0, 100)); Dirty(); return;
                case Bag:
                    c.Bag.Wear(a.B != 0);
                    _changed = true;
                    return;
                case Ride:
                {
                    if (!Rides.Is((SpawnItem)a.B)) return;
                    Vector3 at = Num.U(a.P);
                    // Somebody left something there: further along.
                    for (int i = 0; i < 6 && NetThing.All.Values.Any(t => t != null && Car.Of(t) != null && (t.transform.position - at).sqrMagnitude < 14f); i++) at += Quaternion.Euler(0, a.F + 90f, 0) * Vector3.forward * 4f;
                    _bought.RemoveAll(t => t == null);
                    if (_bought.Count > 9) { var old = _bought.FirstOrDefault(t => !Car.Of(t).Anybody); if (old != null) { _bought.Remove(old); Destroy(old.gameObject); } }
                    _bought.Add(Bring((SpawnItem)a.B, at, a.F));
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(at) });
                    return;
                }
                case Rob: Hold(who, c, a.B); return;
                case Replay: Rerun(who, a.B); return;
                case Hijack:
                {
                    var car = Car.Of(NetThing.Get(a.B));
                    if (car == null) return;
                    bool first = !car.Taken;
                    if (!car.Hijack(who)) return;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(who.Body) });
                    if (!first) return;
                    Hijacked++;
                    _bought.Add(car.Thing);
                    _next = 30f;
                    All($"{who.Name} HIJACKED BANANA AIR!", 3f);
                    Wanted(who, 3, "That plane isn't yours!");
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- robbing

        void Hold(Actor who, Crook c, int shop)
        {
            if (shop < 0 || shop >= _till.Length || _robberies.Any(r => r.Shop == shop) || (who.Body - IslandMap.Shops[shop].Till).sqrMagnitude > 64f) return;
            if (_till[shop] > 0f) { if (Time.time > c.Told) { c.Told = Time.time + 4f; who.Hud("The till's empty.\nSomebody was faster", 2f); } return; }
            _robberies.Add(new Robbery { By = who, Shop = shop, Left = 6f, Next = 1f, Bits = 5, Money = Underworld.Till(shop, IslandMap.Shops[shop].Sells == Goods.Bank, Rng.Next(100)) });
            who.Command(new NetAct { Kind = ActKind.Cash, B = Respect.Robbery });
            who.Hud("HANDS UP!\nStay there until the till's empty", 2.5f);
            _changed = true;
        }

        void Robberies(float dt)
        {
            foreach (var r in _robberies.ToList())
            {
                var s = IslandMap.Shops[r.Shop];
                bool there = !r.By.Gone && r.By.Alive && (r.By.Body - s.Till).sqrMagnitude < 81f;
                r.Left -= dt;
                r.Next -= dt;
                if (there && r.Next <= 0f && r.Bits > 0)
                {
                    r.Next = 1f;
                    r.By.Pay(r.Money / 5, r.Bits == 5 ? s.Name : "");
                    if (--r.Bits == 3) { Wanted(r.By, s.Sells == Goods.Bank ? 2 : 1, "Somebody pressed the alarm!"); }
                    if (r.Bits < 4) G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(s.Till + Vector3.up) });
                }
                if (there && r.Bits > 0 && r.Left > -2f) continue;
                if (r.Bits < 5) { _till[r.Shop] = TillRest; Robbed++; }
                _robberies.Remove(r);
                _changed = true;
            }
        }

        void Wanted(Actor a, int stars, string why)
        {
            if (a == null || a.IsBot || !a.Alive) return;
            var c = Of(a);
            if (!c.Heat.Raise(stars)) return;
            c.Sent = 2.5f;
            a.Hud($"{why}\nWANTED {new string('*', c.Heat.Stars)}", 3f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 33, P = Num.N(a.Body) });
            _changed = true;
        }

        // ---------------------------------------------------------------- the bank, loot, the fence

        void Stealing(float dt)
        {
            for (int i = 0; i < _till.Length; i++) if (_till[i] > 0f) _till[i] -= dt;
            for (int i = 0; i < _loot.Length; i++) if (_loot[i] > 0f) { _loot[i] -= dt; if (_loot[i] <= 0f) _changed = true; }
            if (_vault > 0f) { _vault -= dt; if (_vault <= 0f) { _open = false; _changed = true; for (int i = 0; i < _loot.Length; i++) if (IslandMap.Riches[i].Den == 99) _loot[i] = 0f; } }
            foreach (var a in People.ToList())
            {
                if (!a.Alive) continue;
                var c = Of(a);
                Vector3 b = a.Body;
                // The drill does its work while you stand next to it.
                Vector3 d = b - IslandMap.Drill;
                bool at = !_open && d.x * d.x + d.z * d.z < 3.2f && Mathf.Abs(d.y) < 2f;
                float was = c.Drill;
                c.Drill = at ? c.Drill + dt : 0f;
                if (Mathf.Floor(was) != Mathf.Floor(c.Drill) || at != was > 0f) _changed = true;
                if (at && was <= 1.5f && c.Drill > 1.5f) { a.Hud($"DRILLING\nStay at the door for {Drilling:0} seconds", 3f); Wanted(a, 2, "The bank called the police!"); }
                if (at && Mathf.Floor(was) != Mathf.Floor(c.Drill)) G.Emit(new NetAct { Kind = ActKind.Sound, A = 27, P = Num.N(IslandMap.Drill) });
                if (c.Drill >= Drilling)
                {
                    _open = true;
                    _vault = VaultRest;
                    _changed = true;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 17, P = Num.N(IslandMap.Drill) });
                    All($"{a.Name} OPENED THE BANK'S VAULT!", 3f);
                    Wanted(a, 3, "Everybody heard that!");
                }
                for (int i = 0; i < _loot.Length; i++)
                {
                    var l = IslandMap.Riches[i];
                    if (_loot[i] > 0f || l.Den == 99 && !_open || (b - l.At).sqrMagnitude > 9f) continue;
                    Vector3 p = l.At + Vector3.up * 0.15f, q = b - p;
                    if ((a.LeftHand - p).sqrMagnitude > 0.2f && (a.RightHand - p).sqrMagnitude > 0.2f && (q.x * q.x + q.z * q.z > 0.4f || Mathf.Abs(q.y) > 1.2f)) continue;
                    Take(a, c, i);
                }
                if (c.Bag.Count == 0) { c.Deal = 0f; continue; }
                bool by = false;
                foreach (var f in IslandMap.Fences) by |= (b - f.position).sqrMagnitude < 6.5f;
                c.Deal = by ? c.Deal + dt : 0f;
                if (c.Deal < 1.1f) continue;
                int n = c.Bag.Count, got = c.Bag.Value;
                c.Bag.Lose();
                c.Deal = 0f;
                Sold += n;
                _changed = true;
                a.Pay(got, $"\"Never seen you before in my life.\"\n{n} thing{(n == 1 ? "" : "s")} sold");
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 4, P = Num.N(b) });
            }
        }

        void Take(Actor a, Crook c, int i)
        {
            var l = IslandMap.Riches[i];
            if (l.What.StartsWith("gun"))
            {
                var w = Weapons.Get((WeaponId)int.Parse(l.What.Substring(3)));
                if (w == null) return;
                a.Also(w.Id);
                a.Hud(Weapons.Gold(w.Id) ? $"{w.Name.ToUpperInvariant()}\nKeep it, or sell it to a fence" : w.Name.ToUpperInvariant(), 2.5f);
            }
            else if (l.What == "cash") a.Pay(Underworld.Worth("cash") + Rng.Next(7) * 10, "");
            else if (!c.Bag.Add(l.What))
            {
                if (Time.time > c.Told) { c.Told = Time.time + 3f; a.Hud(c.Bag.On ? "Your bag's full.\nTake it to a fence!" : "You need a bag for that.\nPress X for a duffel bag", 2.5f); }
                return;
            }
            else a.Hud($"{(l.What == "gold" ? "Gold" : "Glowing blue bananas")}\nBag {c.Bag.Count} / {Underworld.BagHolds}", 1.3f);
            _loot[i] = l.Den == 99 ? VaultRest : LootRest;
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 4, P = Num.N(l.At) });
            if (l.Den >= 0 && l.Den < _posts.Count && _posts[l.Den].Den.Kind == 3) Wanted(a, 2, "That belongs to the army!");
            _changed = true;
        }

        // ---------------------------------------------------------------- police, gangs, soldiers

        static bool Sees(RunnerBot b, Actor a) => !a.Unseen && !Physics.Linecast(b.Actor.Head, a.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        /// <summary>Somewhere on a road that this one isn't looking at.</summary>
        Vector3 Street(Actor near, float from = 26f, float to = 58f)
        {
            var road = IslandMap.RoadPoints;
            Vector3 best = Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)];
            if (near == null) return road.Count > 0 ? road[Rng.Next(road.Count)] : best;
            float score = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                Vector3 p = road[Rng.Next(road.Count)], d = p - near.Body;
                d.y = 0;
                float far = d.magnitude, bad = far < from ? (from - far) * 4f : far > to ? far - to : 0f;
                if (far < 80f && Vector3.Dot(d.normalized, near.Forward) > 0.35f) bad += 8f;
                if (bad >= score) continue;
                score = bad;
                best = p;
            }
            return best;
        }

        void Police(float dt)
        {
            foreach (var c in _police.ToList())
            {
                bool gone = c.Bot == null, dead = !gone && !c.Bot.Actor.Alive;
                if (gone || dead) { _police.Remove(c); if (dead) Dismiss(c.Bot, 10f); continue; }
                var h = c.After != null && !c.After.Gone && c.After.Alive ? Of(c.After) : null;
                float far = h == null ? 999f : (c.After.Body - c.Bot.transform.position).magnitude;
                if (h == null || h.Heat.Stars == 0 || far > 120f)
                {
                    c.Bot.Foe = null;
                    c.Bot.Goal = null;
                    c.Lost += dt;
                    if (c.Lost > 6f || far > 120f) { _police.Remove(c); Dismiss(c.Bot, 0.1f); }
                    continue;
                }
                c.Lost = 0f;
                c.Bot.Foe = c.After;
            }
            foreach (var a in People.ToList())
            {
                var c = Of(a);
                if (c.Heat.Stars == 0) continue;
                bool seen = false;
                int n = 0;
                foreach (var k in _police) if (k.After == a) { n++; seen |= (k.Bot.transform.position - a.Body).sqrMagnitude < 45f * 45f && Sees(k.Bot, a); }
                if (c.Heat.Tick(dt, seen))
                {
                    a.Hud(c.Heat.Stars == 0 ? "They lost you" : "Keep hiding...", 2f);
                    _changed = true;
                }
                else if (seen != c.Seen) { c.Seen = seen; _changed = true; }
                c.Sent -= dt;
                if (c.Heat.Stars == 0 || !a.Alive || c.Sent > 0f || n >= Underworld.Police(c.Heat.Stars) || _police.Count >= 8) continue;
                c.Sent = 3.5f;
                var b = SpawnAs(Street(a), BotLook.Police + Rng.Next(20), Underworld.Issue(c.Heat.Stars, c.Nr++));
                b.Skill = 0.42f + 0.1f * c.Heat.Stars;
                b.SpeedScale = 1.2f;
                b.Foe = a;
                _police.Add(new Cop { Bot = b, After = a });
                Cops++;
            }
        }

        static bool Fort(Vector3 p) => p.x > 3f && p.x < 65f && p.z > 309f && p.z < 371f;

        void Gangs(float dt)
        {
            for (int k = 0; k < _posts.Count; k++)
            {
                var p = _posts[k];
                p.Rest -= dt;
                var near = Nearest(p.Den.At, x => !x.IsBot);
                float far = near == null ? 999f : (near.Body - p.Den.At).magnitude;
                if (!p.Up)
                {
                    if (p.Rest > 0f || far > 80f || far < 12f) continue;
                    p.Up = true;
                    p.Alarm = false;
                    for (int i = 0; i < p.Den.Posts.Length; i++)
                    {
                        WeaponId[] arms = p.Den.Kind == 3 ? new[] { WeaponId.Rifle, WeaponId.Rifle, WeaponId.Smg } : p.Den.Kind == 0 ? new[] { WeaponId.Knife, WeaponId.Pistol, WeaponId.Bat, WeaponId.Smg } : p.Den.Kind == 1 ? new[] { WeaponId.Pistol, WeaponId.Shotgun, WeaponId.Pistol, WeaponId.Bat } : new[] { WeaponId.Smg, WeaponId.Revolver, WeaponId.Smg, WeaponId.Revolver };
                        var b = SpawnAs(p.Den.Posts[i], p.Den.Kind == 0 ? Nightlife.Looks + Rng.Next(100) : BotLook.Police + (p.Den.Kind == 3 ? 20 : p.Den.Kind == 1 ? 40 : 60) + Rng.Next(20), arms[i % arms.Length]);
                        b.Skill = p.Den.Kind == 3 ? 0.62f : 0.45f;
                        b.Goal = p.Den.Posts[i];
                        p.Men.Add(b);
                        Guards++;
                    }
                    continue;
                }
                int alive = p.Men.Count(b => b != null && b.Actor.Alive);
                if (alive == 0)
                {
                    foreach (var b in p.Men) Dismiss(b, 12f);
                    p.Men.Clear();
                    p.Up = false;
                    p.Rest = LootRest;
                    foreach (var a in People) if (a.Alive && (a.Body - p.Den.At).sqrMagnitude < 60f * 60f) { a.Reward(p.Den.Kind == 3 ? 120 : 50, p.Den.Name + ": nobody left. Help yourself!"); }
                    continue;
                }
                if (far > 125f) { foreach (var b in p.Men) Dismiss(b, 0.1f); p.Men.Clear(); p.Up = false; continue; }
                bool alarm = false;
                foreach (var b in p.Men)
                {
                    if (b == null || !b.Actor.Alive) continue;
                    Actor foe = b.Foe != null && b.Foe.Alive && !b.Foe.Gone && (b.Foe.Body - p.Den.At).sqrMagnitude < p.Den.Reach * p.Den.Reach * 4f ? b.Foe : null;
                    if (foe == null)
                        foe = Nearest(b.transform.position, x => !x.IsBot && (p.Den.Kind == 3 ? Fort(x.Body) : (x.Body - p.Den.At).sqrMagnitude < p.Den.Reach * p.Den.Reach) && ((x.Body - b.transform.position).sqrMagnitude < 25f || Sees(b, x)));
                    b.Foe = foe;
                    alarm |= foe != null;
                }
                // One of them sees you, then all of them know.
                if (alarm) foreach (var b in p.Men) if (b != null && b.Actor.Alive && b.Foe == null) b.Foe = near;
                if (alarm && !p.Alarm && near != null) { near.Hud(p.Den.Name, 2f); if (p.Den.Kind == 3) { G.Emit(new NetAct { Kind = ActKind.Sound, A = 33, P = Num.N(p.Den.At + Vector3.up * 5f) }); } }
                p.Alarm = alarm;
            }
        }

        // ---------------------------------------------------------------- people in the streets

        void Crowd(float dt)
        {
            _folk.RemoveAll(b => b == null);
            foreach (var b in _folk)
            {
                // Away from anybody who's in trouble.
                Actor bad = null;
                foreach (var a in People) if (a.Alive && Of(a).Heat.Stars > 0 && (a.Body - b.transform.position).sqrMagnitude < 110f) bad = a;
                if (bad != null) { b.Threat = bad.Body; _scared.Add(b); }
                else if (_scared.Remove(b)) b.Threat = null;
            }
            _crowd -= dt;
            if (_crowd > 0f || _folk.Count == 0) return;
            _crowd = 0.7f;
            var who = People.Where(a => a.Alive).ToList();
            if (who.Count == 0) return;
            // Whoever's far from everybody turns up round the corner from somebody.
            var one = _folk[Rng.Next(_folk.Count)];
            if (!one.Actor.Alive || one.Riding != null || one.Limp || who.Min(a => (a.Body - one.transform.position).sqrMagnitude) < 85f * 85f || _now.Any(t => t.Folk.Contains(one))) return;
            Put(one.Actor, Street(who[Rng.Next(who.Count)], 30f, 65f));
        }

        float _next;
        /// <summary>Somebody took the plane: the airline sends another one, to whichever end is free.</summary>
        void Planes(float dt)
        {
            if (_plane.Here) { _plane.Tick(dt, People); return; }
            if ((_next -= dt) > 0f) return;
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = IslandMap.Stands[i].position;
                if (NetThing.All.Values.Any(t => t != null && Car.Of(t) != null && (t.transform.position - at).sqrMagnitude < 300f)) continue;
                _plane = new Shuttle(Bring(SpawnItem.Airliner, at, IslandMap.Stands[i].rotation.eulerAngles.y), i);
                return;
            }
            _next = 5f;
        }

        void Living(float dt)
        {
            Planes(dt);
            Robberies(dt);
            Stealing(dt);
            _think -= dt;
            if (_think <= 0f) { Police(0.3f); Gangs(0.3f); Crowd(0.3f); _think = 0.3f; }
            Open = _open;
            _busy -= dt;
            if (_changed && _busy <= 0f) { _changed = false; _busy = 0.25f; Show(); }
        }

        /// <summary>Somebody's down. True: this one doesn't come back.</summary>
        bool Fell(Actor by, Actor target)
        {
            var bot = target as BotActor;
            bool person = by != null && !by.IsBot && by != target;
            if (bot == null)
            {
                var c = Of(target);
                bool had = c.Bag.Count > 0;
                c.Bag.Lose(); c.Heat.Clear(); c.Drill = 0f;
                _changed = true;
                target.Command(new NetAct { Kind = ActKind.Cash, F = 1f, S = had ? "The bag's gone, and the hospital sent a bill" : "The hospital sent a bill" });
                return false;
            }
            if (_police.Any(c => c.Bot == bot.Bot)) { if (person) Wanted(by, Of(by).Heat.Stars + 1, "You shot a policeman!"); return true; }
            if (_posts.Any(p => p.Men.Contains(bot.Bot))) { if (person) by.Pay(20 + Rng.Next(5) * 5, ""); return true; }
            if (person) Wanted(by, Of(by).Heat.Stars + 1, "Somebody saw that!");
            return false;
        }

        /// <summary>You wake up at the nearest start point on your island that nobody's shooting at.</summary>
        Vector3 Hospital(Actor a)
        {
            Vector3 best = Map.Spawn.position;
            float score = float.MaxValue;
            foreach (var s in Map.RunnerSpawns.Concat(IslandMap.Beds))
            {
                float d = (s - a.Body).magnitude;
                if (IslandMap.Abroad(s) != IslandMap.Abroad(a.Body)) d += 1000f;
                if (d < 35f) d += 300f;
                if (d < score) { score = d; best = s; }
            }
            return best;
        }
    }

    /// <summary>Banana Air: waits at one island, flies to the other in twenty seconds, and back again. Nobody flies it.</summary>
    public sealed class Shuttle
    {
        const float Flight = 20f, Wait = 22f, Turn = 5f;
        readonly NetThing _thing;
        readonly Car _car;
        readonly Track[] _way =
        {
            new Track(new[] { V(-70, .1f, -15), V(-70, .1f, 12), V(-70, .4f, 42), V(-69, 12, 78), V(-64, 30, 130), V(-57, 34, 190), V(-51, 18, 248), V(-50, 2.4f, 284), V(-50, .1f, 300), V(-50, .1f, 335), V(-50, .1f, 366) }, false, 1.5f),
            new Track(new[] { V(-50, .1f, 366), V(-50, .1f, 338), V(-50, .4f, 308), V(-51, 12, 272), V(-56, 30, 220), V(-63, 34, 160), V(-69, 18, 100), V(-70, 2.4f, 64), V(-70, .1f, 48), V(-70, .1f, 15), V(-70, .1f, -15) }, false, 1.5f),
        };
        int _at;            // which end it's at, or left from
        float _t;           // seconds of waiting, flying or turning
        int _state;         // 0 waits, 1 flies, 2 turns round
        float _wait;
        bool _told, _go;
        bool Aisle(Actor a) { Vector3 p = _thing.transform.InverseTransformPoint(a.Body); return Mathf.Abs(p.x) < 1.4f && p.y > 0.7f && p.y < 3f && p.z > -4f && p.z < 5.2f; }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public Shuttle(NetThing thing, int at = 0) { _thing = thing; _car = Car.Of(thing); _at = at; if (thing.Body != null) thing.Body.isKinematic = true; Set(IslandMap.Stands[at].position, IslandMap.Stands[at].rotation); }
        /// <summary>Still the airline's? (Not hijacked, not in pieces.)</summary>
        public bool Here => _thing != null && _car != null && !_car.Taken;

        void Set(Vector3 p, Quaternion r)
        {
            var b = _thing.Body;
            if (b != null) { b.isKinematic = true; b.position = p; b.rotation = r; }
            _thing.transform.SetPositionAndRotation(p, r);
        }

        /// <summary>For the automatic playtest: off you go.</summary>
        public void Hurry() { if (_state == 0) { _go = true; _t = Wait; } }
        /// <summary>For the automatic playtest: back at the first stand, doors open.</summary>
        public void Home() { if (!Here) return; _car.Empty(); _at = 0; _state = 0; _t = 0f; _told = false; Set(IslandMap.Stands[0].position, IslandMap.Stands[0].rotation); }
        public static Shuttle Now;
        public int State => _state;

        public void Tick(float dt, IEnumerable<Actor> people)
        {
            Now = this;
            if (!Here) return;
            var end = IslandMap.Stands[_at];
            _t += dt;
            switch (_state)
            {
                case 0:
                {
                    // It never leaves without anybody. Somebody's in it: a moment more for whoever's still beside it. Nobody here, and somebody waits
                    // at the other end: it comes to fetch them.
                    bool aboard = _car.Anybody, beside = false, called = false;
                    foreach (var a in people)
                    {
                        if (!a.Alive) continue;
                        if (!_car.Carries(a)) { aboard |= Aisle(a); beside |= !Aisle(a) && (a.Body - _thing.transform.position).sqrMagnitude < 18f * 18f; }
                        called |= (a.Body - IslandMap.Stands[1 - _at].position).sqrMagnitude < 40f * 40f;
                    }
                    if (!_go && !aboard && (beside || !called)) { _t = 0f; _wait = 0f; _told = false; _car.Drift = 0f; return; }
                    if (!_go && aboard && beside && _wait < 20f) { _wait += dt; _t = Mathf.Min(_t, Wait - 6f); }
                    if (_t < Wait - 6f) { _t = Wait - 6f; Ding(); }
                    _car.Drift = _t > Wait - 5f ? 4f : 0f;
                    if (_t > Wait - 3f && !_told) { _told = true; Ding(); }
                    if (_t < Wait) return;
                    // Whoever stands in the aisle sits down now.
                    foreach (var a in people)
                    {
                        if (!a.Alive || _car.Carries(a)) continue;
                        if (Aisle(a)) _car.Sit(a, true, a.Body);
                    }
                    if (_car.Anybody) IslandMode.Flights++;
                    _state = 1; _t = _wait = 0f; _told = _go = false;
                    return;
                }
                case 1:
                {
                    // Slowly off, fast in the middle, slowly to a stop.
                    var w = _way[_at];
                    float k = Mathf.Clamp01(_t / Flight), e = 0.24f, s = k < e ? k * k / (2f * e) : k > 1f - e ? 1f - e - (1f - k) * (1f - k) / (2f * e) : k - e * 0.5f;
                    float along = s / (1f - e) * w.Length;
                    Vector3 p = On(w, along), way = On(w, along + 7f) - On(w, along - 7f);
                    float lean = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(way.normalized.y, -1f, 1f)) * Mathf.Rad2Deg, -13f, 16f);
                    if (p.y < 1.2f) lean = Mathf.Clamp(lean, 0f, 8f);
                    Vector3 flat = new Vector3(way.x, 0, way.z);
                    var was = _thing.transform.position;
                    Set(p, (flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : end.rotation) * Quaternion.Euler(-lean, 0, 0));
                    _car.Drift = Mathf.Max(3f, (p - was).magnitude / Mathf.Max(0.001f, dt));
                    if (_t < Flight) return;
                    _at = 1 - _at; _state = 2; _t = 0f;
                    _car.Empty();
                    Ding();
                    return;
                }
                default:
                {
                    // Everybody out, then it turns round on the spot.
                    _car.Drift = 2f;
                    if (_t < 2f) return;
                    float k = Mathf.SmoothStep(0f, 1f, (_t - 2f) / Turn);
                    Set(end.position, end.rotation * Quaternion.Euler(0, 180f * (1f - k), 0));
                    if (_t > Turn + 2f) { _state = 0; _t = 0f; }
                    return;
                }
            }
        }

        void Ding() => Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(_thing.transform.position + Vector3.up * 2f) });

        static Vector3 On(Track w, float along)
        {
            along = Mathf.Clamp(along, 0f, w.Length);
            int lo = 0, hi = w.P.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (w.Along[mid] <= along) lo = mid; else hi = mid; }
            return Vector3.Lerp(w.P[lo], w.P[hi], Mathf.InverseLerp(w.Along[lo], w.Along[hi], along));
        }
    }
}
