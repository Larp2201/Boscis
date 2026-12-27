using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// War: fifteen against fifteen, bots for everybody who isn't there. Three flags; whoever holds more of them wins slowly, and every monkey
    /// that falls costs its side a ticket. You pick what you are, and may pick again every time you come back. (Numbers: Core/War.cs.)
    /// </summary>
    public class WarMode : ModeController
    {
        readonly Battle _battle = new Battle();
        readonly Dictionary<int, int> _want = new Dictionary<int, int>();   // what each player wants to be
        readonly Dictionary<int, Car> _horses = new Dictionary<int, Car>();
        float _count, _heal, _score;
        int _turn;

        /// <summary>This battle was sent here by the general's table (GeneralMode): with those armies, and it counts there.</summary>
        Realm _realm;
        Realm Table { get { if (_realm == null && World.Level > 0) { _realm = Realm.Read(Save.Profile.Data.Realm); if (_realm == null || !_realm.Fighting) _realm = null; } return _realm; } }
        /// <summary>The land whose army this side is.</summary>
        int Land(int side) => Table.Owner[Table.From] == side ? Table.From : Table.To;
        readonly float[] _had = new float[2];
        int Class(int side, int n) => Table != null ? Table.ClassFor(Land(side), M, n) : War.BotClass(M, n + side * 3);
        protected override void Afterwards() { if (World.Level > 0) G.ToTable(); else base.Afterwards(); }

        protected override int Fill => Table != null ? Realm.Field(Table.Size(Land(0))) + Realm.Field(Table.Size(Land(1))) : War.Side * 2;
        protected override bool Combat => true;
        protected override float CountdownTime => 16f;
        protected override float Length => 480f;
        protected override bool AskEnd => false;
        protected override bool CanHurt(Actor by, Actor target) => base.CanHurt(by, target) && War.SideOf(by.Team) != War.SideOf(target.Team);
        protected override bool CanShove(Actor by, Actor target) => War.SideOf(by.Team) != War.SideOf(target.Team);

        string M => World.Map;
        WarClass Of(Actor a) => War.Get(M, War.ClassOf(a.Team));
        /// <summary>For the playtest.</summary>
        public Battle Fight => _battle;
        public string Dev
        {
            get
            {
                var me = People.FirstOrDefault();
                return string.Join(",", new[] { _battle.Score, _battle.Held(0), _battle.Held(1), me != null ? War.ClassOf(me.Team) : -1, me != null && _horses.ContainsKey(me.Id) ? 1 : 0, Actors.Count(a => a.Alive), Horde.Count }.Select(n => n.ToString()).ToArray());
            }
        }
        Vector3 Camp(int side) => Map.Camps.Count > side ? Map.Camps[side] : Map.Spawn.position;

        protected override void Setup()
        {
            // Players go left, right, left, right; bots fill up what's missing.
            int[] n = new int[2], bots = new int[2];
            int[] want = { War.Side, War.Side };
            if (Table != null) for (int s = 0; s < 2; s++) { want[s] = Realm.Field(Table.Size(Land(s))); _battle.Left[s] = _had[s] = Realm.Tickets(Table.Size(Land(s))); }
            foreach (var p in People) { int s = Table != null || n[0] <= n[1] ? 0 : 1; n[s]++; p.Team = War.Pack(s, 0); }
            foreach (var b in Actors) if (b.IsBot) { int s = Table != null ? n[0] * want[1] <= n[1] * want[0] ? 0 : 1 : n[0] <= n[1] ? 0 : 1; n[s]++; b.Team = War.Pack(s, Class(s, bots[s]++)); }
            foreach (var a in Actors) Ready(a);
            Info.Goal = "Pick what you want to be";
            Info.Votes = _battle.Text;
            Info.Extra = _battle.Score;
        }

        protected override void OnStart()
        {
            Info.Goal = "Take the flags!";
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 33, P = Num.N(G.Player.HeadPosition) });
            foreach (var a in Actors) if (!a.IsBot) a.Freeze(false);
        }

        /// <summary>Back to the camp, whole, in uniform.</summary>
        void Ready(Actor a)
        {
            int side = War.SideOf(a.Team), cls;
            if (!a.IsBot && _want.TryGetValue(a.Id, out cls)) a.Team = War.Pack(side, cls);
            var c = Of(a);
            a.MaxHp = a.Hp = c.Hp;
            Vector3 at, camp = Camp(side);
            for (int k = 0; ; k++)
            {
                Vector2 off = Random.insideUnitCircle * 7f;
                if (!GameMap.NavPoint(camp + new Vector3(off.x, 0, off.y), 3f, out at)) at = camp;
                if (k > 5 || !Actors.Any(o => o != a && o.Alive && (o.Body - at).sqrMagnitude < 1.4f)) break;
            }
            Put(a, at, Map.HillSpots.Count > 1 ? Map.HillSpots[1] : Map.Centre);
            Arm(a);
        }

        void Arm(Actor a)
        {
            var c = Of(a);
            a.MaxHp = c.Hp;
            a.Hp = Mathf.Min(a.Hp, a.MaxHp);
            a.Speed(c.Speed * (a.IsBot && c.Horse ? 2.1f : 1f));
            a.Give(c.First);
            if (c.Second != WeaponId.None) a.Also(c.Second);
            var bot = a as BotActor;
            if (bot != null) { bot.Bot.Horse = c.Horse; bot.Bot.Skill = Mathf.Max(bot.Bot.Skill, 0.7f); return; }
            Unsaddle(a);
            if (c.Horse) StartCoroutine(Later(0.4f, () => Mount(a)));
        }

        /// <summary>A horse, and you on it.</summary>
        void Mount(Actor a)
        {
            if (a.Gone || !a.Alive || !Of(a).Horse) return;
            Unsaddle(a);
            Vector3 at;
            if (!GameMap.NavPoint(a.Feet + Vector3.up * 0.2f, 3f, out at)) at = a.Feet;
            var go = Props.Build(SpawnItem.Horse, at + Vector3.up * 0.1f, a.HeadRot.eulerAngles.y);
            go.transform.SetParent(GameMap.Loose, true);
            NetThing.Host(go, NetThing.Prop, (byte)SpawnItem.Horse).Body = go.GetComponent<Rigidbody>();
            var car = go.GetComponent<Car>();
            _horses[a.Id] = car;
            car.Sit(a, true, a.Body);
        }

        void Unsaddle(Actor a)
        {
            Car car;
            if (!_horses.TryGetValue(a.Id, out car)) return;
            _horses.Remove(a.Id);
            if (car == null) return;
            car.Empty();
            StartCoroutine(Later(0.2f, () => { if (car != null) Destroy(car.gameObject); }));
        }

        bool AtHome(Actor a) => Flat(a.Body - Camp(War.SideOf(a.Team))) < 16f;
        static float Flat(Vector3 d) { d.y = 0; return d.magnitude; }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Disguise || a.A < 0 || a.A >= War.Of(M).Count) return;
            _want[who.Id] = a.A;
            if (!who.Alive || !AtHome(who) && Playing) { who.Hud($"You'll come back as {War.Get(M, a.A).Name.ToUpperInvariant()}", 1.6f); return; }
            who.Team = War.Pack(War.SideOf(who.Team), a.A);
            who.Hp = War.Get(M, a.A).Hp;
            Arm(who);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 26, P = Num.N(who.Body) });
            Dirty();
        }

        protected override void OnJoin(Actor a)
        {
            int red = Actors.Count(x => x != a && !x.IsBot && War.SideOf(x.Team) == 0), blue = Actors.Count(x => x != a && !x.IsBot && War.SideOf(x.Team) == 1), side = Table != null || red <= blue ? 0 : 1;
            a.Team = War.Pack(side, 0);
            // One of the bots makes room.
            var out_ = Actors.FirstOrDefault(x => x.IsBot && War.SideOf(x.Team) == side) as BotActor;
            if (out_ != null) { Actors.Remove(out_); if (out_.Bot != null) Destroy(out_.Bot.gameObject); }
            Ready(a);
        }

        protected override void OnLeave(Actor a)
        {
            Unsaddle(a);
            _want.Remove(a.Id);
            if (!WithBots) return;
            int side = War.SideOf(a.Team);
            var b = SpawnBot(Camp(side));
            b.Team = War.Pack(side, Class(side, Rng.Next(15)));
            Ready(b);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (!Playing) return;
            int side = War.SideOf(target.Team);
            _battle.Lose(side, 1f);
            if (by != null && by != target)
            {
                by.Score++;
                if (!by.IsBot) { by.Hud("+1", 0.7f); by.Quest(QuestKind.KillInPvP); by.Reward(2); }
            }
            StartCoroutine(Later(target.IsBot ? War.Back + Random.Range(0f, 4f) : War.Back, () =>
            {
                if (target.Gone || target.Alive || Info.Phase == RoundPhase.Over) return;
                target.Revive();
                Ready(target);
                Dirty();
            }));
        }

        // ---------------------------------------------------------------- shields, healers

        protected override bool Blocks(Actor target, Vector3 at, Vector3 way, WeaponId with)
        {
            if (!Of(target).Shield || target.Avatar == null || !target.Avatar.Has(BodyPart.LeftHand)) return false;
            // From behind it doesn't help. A player has to hold it in the way; a bot does that most of the time.
            Vector3 flat = new Vector3(way.x, 0, way.z).normalized;
            if (target.IsBot) return Vector3.Dot(flat, target.Forward) < -0.45f && Random.value < 0.62f;
            Vector3 mid = target.LeftHand, off = Vector3.ProjectOnPlane(at - mid, way.normalized);
            return Vector3.Dot(way, mid - target.Body) < 0.1f && off.magnitude < 0.46f;
        }

        void Heal()
        {
            foreach (var h in Actors)
            {
                if (!h.Alive || !Of(h).Heals) continue;
                foreach (var a in Actors)
                    if (a.Alive && a.Hp < a.MaxHp && War.SideOf(a.Team) == War.SideOf(h.Team) && (a.Body - h.Body).sqrMagnitude < War.Aura * War.Aura) a.Hp = Mathf.Min(a.MaxHp, a.Hp + 5);
            }
        }

        // ---------------------------------------------------------------- the round

        protected override void Tick(float dt)
        {
            if (!Playing) return;
            _battle.Tick(dt);
            _count -= dt;
            if (_count <= 0f)
            {
                for (int i = 0; i < War.Flags && i < Map.HillSpots.Count; i++)
                {
                    int red = 0, blue = 0;
                    foreach (var a in Actors)
                        if (a.Alive && Flat(a.Body - Map.HillSpots[i]) < War.FlagSize && Mathf.Abs(a.Body.y - Map.HillSpots[i].y) < 7f) { if (War.SideOf(a.Team) == 0) red++; else blue++; }
                    int took = _battle.Stand(i, red, blue, 0.25f);
                    if (took < 0) continue;
                    foreach (var p in People)
                    {
                        bool ours = War.SideOf(p.Team) == took;
                        p.Hud($"{(ours ? "WE TOOK" : "THEY TOOK")} {"ABC"[i]}", 2f);
                        if (ours && p.Alive && Flat(p.Body - Map.HillSpots[i]) < War.FlagSize) { p.Score += 3; p.Reward(5); }
                    }
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 33, P = Num.N(Map.HillSpots[i] + Vector3.up * 2f) });
                }
                _count = 0.25f;
                Info.Votes = _battle.Text;
                if (Info.Extra != _battle.Score) { Info.Extra = _battle.Score; Dirty(); }
            }
            _heal -= dt;
            if (_heal <= 0f) { _heal = 0.5f; Heal(); }
            int won = _battle.Winner(false);
            if (won >= 0) End(won);
        }

        protected override void TimeUp() => End(_battle.Winner(true));
        void End(int side)
        {
            if (Info.Phase == RoundPhase.Over) return;
            if (Table != null)
            {
                _realm.Fought(_realm.Owner[_realm.From] == side, _battle.Left[side] / Mathf.Max(1f, _had[side]));
                Save.Profile.Data.Realm = _realm.ToString();
                Save.Flush();
            }
            Finish($"{War.SideName(side)} WINS THE WAR", a => War.SideOf(a.Team) == side, 90, 35);
        }

        // ---------------------------------------------------------------- what the bots do

        sealed class Order { public int Flag = -1; public float Until, Lost; public Vector3 Off; }
        readonly Dictionary<int, Order> _orders = new Dictionary<int, Order>();

        protected override void Think()
        {
            bool go = Playing;
            int n = Actors.Count;
            for (int k = 0; k < 5 && k < n; k++)
            {
                _turn = (_turn + 1) % n;
                var b = Actors[_turn] as BotActor;
                if (b == null || b.Gone || !b.Alive) continue;
                if (!go) { b.Bot.Goal = null; b.Bot.Frozen = true; b.Bot.Watch = Map.HillSpots.Count > 1 ? Map.HillSpots[1] : (Vector3?)null; continue; }
                b.Bot.Frozen = false;
                b.Bot.Watch = null;
                Decide(b);
            }
        }

        void Decide(BotActor b)
        {
            Order o;
            if (!_orders.TryGetValue(b.Id, out o)) _orders[b.Id] = o = new Order();
            int side = War.SideOf(b.Team);
            var w = Weapons.Get(b.Bot.Weapon);
            float sees = w == null || w.Melee ? 15f : w.Id == WeaponId.Shuriken ? 18f : Mathf.Min(48f, w.Range);
            // Who can it see? Only the two closest ones are looked at properly: that's what costs.
            Actor a1 = null, a2 = null;
            float d1 = sees * sees, d2 = d1;
            foreach (var a in Actors)
            {
                if (!a.Alive || a.InFilm || War.SideOf(a.Team) == side) continue;
                float d = (a.Body - b.Body).sqrMagnitude;
                if (d < d1) { a2 = a1; d2 = d1; a1 = a; d1 = d; } else if (d < d2) { a2 = a; d2 = d; }
            }
            Actor foe = a1 != null && See(b, a1) ? a1 : a2 != null && See(b, a2) ? a2 : null;
            if (foe != null) { b.Bot.Foe = foe; o.Lost = 0f; }
            else if (b.Bot.Foe != null)
            {
                o.Lost += Time.deltaTime * Mathf.Max(1f, Actors.Count / 5f);
                if (!b.Bot.Foe.Alive || o.Lost > 2.2f || (b.Bot.Foe.Body - b.Body).sqrMagnitude > sees * sees * 1.6f) b.Bot.Foe = null;
            }
            // Where to? Somewhere close that isn't ours, mostly; and somebody has to stay.
            if (o.Flag < 0 || Time.time > o.Until || _battle.Owner(o.Flag) == side && Time.time > o.Until - 8f && b.Id % 4 != 0)
            {
                float best = float.MaxValue;
                for (int i = 0; i < Map.HillSpots.Count && i < War.Flags; i++)
                {
                    int own = _battle.Owner(i);
                    float s = Flat(Map.HillSpots[i] - b.Body) + (own == side ? 55f : 0f) + Random.value * 45f;
                    if (s < best) { best = s; o.Flag = i; }
                }
                o.Until = Time.time + Random.Range(14f, 26f);
                Vector2 r = Random.insideUnitCircle * (War.FlagSize - 2f);
                o.Off = new Vector3(r.x, 0, r.y);
            }
            Vector3 goal = Map.HillSpots[o.Flag] + o.Off;
            if (Of(b).Heals && b.Bot.Foe == null)
            {
                // Stay with the others.
                Actor friend = null;
                float near = 900f;
                foreach (var a in Actors) if (a != b && a.Alive && War.SideOf(a.Team) == side && !Of(a).Heals) { float d = (a.Body - b.Body).sqrMagnitude; if (d < near && d > 4f) { near = d; friend = a; } }
                if (friend != null && Flat(b.Body - goal) > War.FlagSize) goal = friend.Feet;
            }
            b.Bot.Goal = goal;
        }

        static bool See(Actor a, Actor b) => !b.Unseen && !Physics.Linecast(a.Head, b.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        /// <summary>For the playtest: 'flag 1' (you hold it), 'die', 'end'.</summary>
        public void DevWar(string what)
        {
            var me = People.FirstOrDefault();
            if (me == null) return;
            var p = what.Split(' ');
            if (p[0] == "flag") { int i = int.Parse(p[1]); _battle.Flags[i] = War.SideOf(me.Team) == 0 ? -100f : 100f; }
            else if (p[0] == "die") Kill(null, me);
            else if (p[0] == "end") _battle.Lose(1 - War.SideOf(me.Team), 999f);
            else if (p[0] == "class") Request(me, new NetAct { Kind = ActKind.Disguise, A = int.Parse(p[1]) });
            else if (p[0] == "calm") foreach (var b in Bots) { b.Foe = null; b.Goal = null; b.Frozen = true; }
        }
    }
}
