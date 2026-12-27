using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Siege, on any map. One side attacks, the other defends, and after every round they swap; first to two rounds wins.
    /// Everybody votes for the job first. Bombs: the attackers have to switch off both of them. Hostage: the defenders get half a minute to
    /// hide somebody, then the attackers come looking and bring them back to where they started. Shot is out until the next round.
    /// Team 0 attacks (blue), team 1 defends (orange), team 2 is the hostage. Attackers climb walls on a rope (Player/Rappel).
    /// </summary>
    public class SiegeMode : ModeController
    {
        /// <summary>RoundInfo.Extra while people vote; after that it's the job.</summary>
        public const int Voting = 10, Bomb = 1, Hostage = 2;
        /// <summary>RoundInfo.Stage: hiding and getting ready, the attack, and catching your breath.</summary>
        public const byte Ready = 1, Attack = 2, Between = 3;
        public const byte Attackers = 0, Defenders = 1, Held = 2;
        public const float Zone = 2.6f;
        const float VoteTime = 10f, Disarm = 7f;
        const int Wins = 2;
        public static readonly Color[] Coats = { new Color(0.1f, 0.24f, 0.62f), new Color(0.9f, 0.42f, 0.06f) };
        static readonly WeaponId[] Storm = { WeaponId.Rifle, WeaponId.Smg, WeaponId.Rifle, WeaponId.Shotgun }, Keep = { WeaponId.Shotgun, WeaponId.Smg, WeaponId.Smg, WeaponId.Rifle };

        protected override int Fill => 8;
        protected override int Needs => 2;
        protected override bool Combat => true;
        protected override bool JoinMidRound => false;
        protected override bool AskEnd => false;
        protected override float CountdownTime => VoteTime;
        protected override float Length => 20f; // the first stage: after that the clock is set by hand

        sealed class Charge { public NetThing Thing; public Vector3 At; public float Done; public bool Off; public char Letter; }
        readonly List<Charge> _bombs = new List<Charge>();
        readonly MonsterVote _votes = new MonsterVote();
        readonly Dictionary<int, int> _squad = new Dictionary<int, int>();
        readonly int[] _won = new int[2];
        readonly List<Vector3> _hides = new List<Vector3>();
        readonly Dictionary<int, int> _search = new Dictionary<int, int>();
        readonly Dictionary<int, float> _saw = new Dictionary<int, float>();
        int _job, _round;
        float _think, _cry, _beep, _barge;
        BotActor _hostage;
        Actor _leader;
        Vector3 _start, _site;
        bool _found;

        bool Action => Playing && Info.Stage == Attack;
        protected override bool CanHurt(Actor by, Actor target) => Action && by != target && by.Team != target.Team && target.Team < Held;
        protected override bool CanRip(Actor by, Actor target) => CanHurt(by, target);
        protected override bool CanShove(Actor by, Actor target) => target.Team < Held;

        protected override void Setup()
        {
            Info.Extra = Voting;
            Info.Votes = _votes.Text;
            Info.Goal = "What's the job?";
            var all = Shuffled(People).Concat(Actors.Where(a => a.IsBot)).ToList();
            for (int i = 0; i < all.Count; i++) { _squad[all[i].Id] = i % 2; all[i].Team = (byte)(i % 2); }
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Vote || Info.Extra != Voting) return;
            _votes.Cast(who.Id.ToString(), a.S == "bomb");
            Info.Votes = _votes.Text;
            Dirty();
        }

        protected override void Think()
        {
            if (Info.Phase != RoundPhase.Countdown) return;
            if (_votes.Count(true) + _votes.Count(false) >= People.Count() && Info.Time > 1.5f) Info.Time = 1.5f;
        }

        protected override void OnStart()
        {
            _job = _votes.Count(true) + _votes.Count(false) == 0 ? Rng.Next(1, 3) : _votes.Player(Rng) ? Bomb : Hostage;
            Info.Votes = "";
            Info.Extra = _job;
            if (_job == Hostage)
            {
                _hostage = SpawnBot(Map.Spawn.position);
                _hostage.Team = Held;
                _hostage.MaxHp = _hostage.Hp = 9999;
            }
            NextRound();
        }

        // ---------------------------------------------------------------- where

        static readonly NavMeshPath Path = new NavMeshPath();
        /// <summary>How far it is on foot. Less than nothing: you can't get there.</summary>
        static float Walk(Vector3 a, Vector3 b)
        {
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, Path) || Path.status != NavMeshPathStatus.PathComplete) return -1f;
            float d = 0f;
            var c = Path.corners;
            for (int i = 1; i < c.Length; i++) d += (c[i] - c[i - 1]).magnitude;
            return d;
        }

        void Places()
        {
            var spots = new List<Vector3>();
            foreach (var s in Map.ItemSpots.Concat(Map.RunnerSpawns).Concat(Map.MonsterSpawns))
            {
                Vector3 p;
                if (GameMap.NavPoint(s, 2f, out p) && !spots.Any(o => (o - p).sqrMagnitude < 9f)) spots.Add(p);
            }
            if (spots.Count == 0) spots.Add(Map.Spawn.position);
            // Far enough apart to have a walk, near enough to not get lost.
            float best = float.MaxValue;
            _start = _site = spots[0];
            foreach (var from in Shuffled(spots).Take(6))
                foreach (var to in Shuffled(spots).Take(9))
                {
                    float d = from == to ? -1f : Walk(from, to);
                    if (d < 6f) continue;
                    float off = Mathf.Abs(d - 42f) + (float)Rng.NextDouble() * 8f + (Mathf.Abs(to.y - from.y) > 2f ? -4f : 0f);
                    if (off < best) { best = off; _start = from; _site = to; }
                }
            _hides.Clear();
            foreach (var s in spots)
                if ((s - _start).sqrMagnitude > 64f && Walk(_start, s) > 0f) _hides.Add(s);
            if (_hides.Count == 0) _hides.Add(_site);
        }

        Vector3 Beside(Vector3 at, int i)
        {
            Vector3 p = at + Quaternion.Euler(0, i * 77f, 0) * Vector3.forward * (1f + 0.45f * i), q;
            return GameMap.NavPoint(p, 1.5f, out q) && Mathf.Abs(q.y - at.y) < 1.2f ? q : at;
        }

        // ---------------------------------------------------------------- a round

        void NextRound()
        {
            _round++;
            foreach (var b in _bombs) if (b.Thing != null) Destroy(b.Thing.gameObject);
            _bombs.Clear();
            _leader = null;
            _found = false;
            _search.Clear();
            _saw.Clear();
            Places();
            int n0 = 0, n1 = 0;
            foreach (var a in Actors)
            {
                if (a.Team == Held && a == _hostage) continue;
                int s;
                if (!_squad.TryGetValue(a.Id, out s)) _squad[a.Id] = s = _squad.Values.Count(v => v == 0) > _squad.Values.Count(v => v == 1) ? 1 : 0;
                a.Team = (byte)(s ^ (_round - 1 & 1));
                a.MaxHp = a.Hp = 100;
                if (!a.Alive) a.Revive();
                a.Hp = 100;
                bool attack = a.Team == Attackers;
                Put(a, attack ? Beside(_start, n0++) : Beside(_site, n1++), attack ? _site : _start);
                a.Give(WeaponId.None);
                var gun = (attack ? Storm : Keep)[Rng.Next(4)];
                a.Give(gun);
                a.Also(WeaponId.Pistol);
                a.Freeze(attack);
                if (a.IsBot) { var b = ((BotActor)a).Bot; b.Foe = null; b.Goal = a.Feet; b.Watch = null; }
            }
            if (_job == Bomb) Plant();
            else
            {
                _hostage.Bot.Goal = null;
                _hostage.Bot.Thing.LetGo(Vector3.zero);
                Put(_hostage, Beside(_site, 2), _start);
                _hostage.Freeze(true);
                _hostage.Bot.Act = Gesture.Scared;
                // Nobody to do it by hand? Then it's somewhere already.
                if (!People.Any(p => p.Team == Defenders)) Put(_hostage, _hides[Rng.Next(_hides.Count)]);
            }
            Walls();
            Info.Stage = Ready;
            Info.Time = _job == Hostage ? 30f : 14f;
            Info.Spot = Num.N(_start);
            Info.Hazard = 0f;
            Info.Goal = _job == Bomb ? "Two bombs: A and B" : "One hostage";
            foreach (var a in People)
            {
                bool attack = a.Team == Attackers;
                a.Hud((attack ? "YOU ATTACK\n" : "YOU DEFEND\n") + (_job == Bomb
                    ? attack ? "Switch off both bombs: hold your hands on them" : "Keep them away from the bombs"
                    : attack ? "Find the hostage and bring them back here" : "Pick up the hostage and hide them. 30 seconds!")
                    + (attack ? "\nA at a wall: climb it on a rope" : "\nHit a gap in the boards to nail it up"), 6f);
            }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(G.Player.HeadPosition) });
            Dirty();
        }

        void Plant()
        {
            var near = _hides.Where(h => (h - _site).sqrMagnitude > 49f).OrderBy(h => Mathf.Abs((h - _site).magnitude - 16f)).ToList();
            Vector3 second = near.Count > 0 ? near[0] : Beside(_site, 5);
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = i == 0 ? _site : second;
                var go = StoryItem.Model((byte)(StoryItem.BombA + i));
                go.transform.position = at;
                go.transform.rotation = Quaternion.LookRotation(Flat(_start - at));
                go.transform.SetParent(GameMap.Loose, true);
                _bombs.Add(new Charge { Thing = NetThing.Host(go, NetThing.Item, (ushort)(StoryItem.BombA + i)), At = at, Letter = (char)('A' + i) });
            }
        }

        /// <summary>Boards across the doorways on the way in, and around what's being kept. They're the only walls here that break.</summary>
        void Walls()
        {
            WoodWall.Clear();
            WoodWall.Board(_start, _site, Rng);
            if (_job == Bomb) WoodWall.Board(_start, _bombs[1].At, Rng);
            WoodWall.Around(_start, _site, Rng);
            _nails.Clear();
        }

        // ---- nailing boards back up: defenders only, with your hands
        const int Boards = 40;
        readonly Dictionary<int, int> _nails = new Dictionary<int, int>();

        public void Nail(Actor who, int wall, int piece)
        {
            if (who.Team != Defenders || !who.Alive || !Playing || Info.Stage == Between) return;
            int n;
            _nails.TryGetValue(who.Id, out n);
            if (n >= Boards) { if (!who.IsBot) who.Hud("No boards left", 1.2f); return; }
            if (wall < 0 || wall >= WoodWall.All.Count || WoodWall.All[wall] == null || (WoodWall.All[wall].Middle - who.Body).sqrMagnitude > 16f || !WoodWall.Nail(wall, piece, Actors)) return;
            _nails[who.Id] = ++n;
            if (!who.IsBot && n % 10 == 0) who.Hud(Boards - n + " boards left", 1f);
        }

        float _mend;
        void BotsNail()
        {
            if ((_mend -= 0.12f) > 0f) return;
            _mend = 0.35f;
            foreach (var b in Bots)
            {
                int wall, piece;
                if (b.Actor.Team != Defenders || !b.Actor.Alive || Rng.Next(3) != 0) continue;
                Vector3 nose = b.transform.position + Vector3.up * (0.3f + (float)Rng.NextDouble() * 1.4f) + b.transform.forward * 0.6f;
                if (WoodWall.Gap(nose, 0.75f, out wall, out piece)) Nail(b.Actor, wall, piece);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.01f ? Vector3.forward : v; }

        protected override void TimeUp()
        {
            if (Info.Stage == Ready) { Go(); return; }
            if (Info.Stage == Attack)
            {
                // Out of time: that's what they were waiting for.
                foreach (var b in _bombs) if (!b.Off) Boom(null, b.At + Vector3.up * 0.4f, 0, 5f);
                Won(Defenders, _job == Bomb ? "The bombs went off" : "Nobody found the hostage in time");
                return;
            }
            if (_won.Max() >= Wins) { Over(); return; }
            NextRound();
        }

        void Go()
        {
            Info.Stage = Attack;
            Info.Time = _job == Bomb ? 150f : 170f;
            foreach (var a in Actors) if (a.Team == Attackers) a.Freeze(false);
            if (_job == Hostage)
            {
                var h = _hostage.Bot;
                if (h.Thing.HeldBy >= 0) h.Thing.LetGo(Vector3.zero);
                if (h.Limp) h.GetUp();
                Vector3 at = _hostage.Feet, p;
                // Somewhere nobody can walk to doesn't count, and right in front of the door is no fun either.
                if (!GameMap.NavPoint(at, 1.5f, out p) || Walk(_start, p) < 0f || (p - _start).magnitude < 9f) p = _hides[Rng.Next(_hides.Count)];
                _hostage.Teleport(p, Rng.Next(360));
                _hostage.Freeze(true);
                h.Act = Gesture.Scared;
            }
            foreach (var a in People) a.Hud(a.Team == Attackers ? "GO GO GO!" : "Here they come!", 1.8f);
            Dirty();
        }

        void Won(byte team, string why)
        {
            int squad = team ^ (_round - 1 & 1);
            _won[squad]++;
            Info.Stage = Between;
            Info.Time = 6f;
            foreach (var b in Bots) { b.Foe = null; b.Goal = null; }
            foreach (var a in People)
            {
                int mine;
                if (!_squad.TryGetValue(a.Id, out mine)) continue;
                a.Hud($"{why}.\n{(mine == squad ? "ROUND WON" : "ROUND LOST")}   {_won[mine]} : {_won[1 - mine]}", 5f);
            }
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 13, P = Num.N(G.Player.HeadPosition) });
            Dirty();
        }

        void Over()
        {
            int best = _won[0] > _won[1] ? 0 : 1;
            Finish($"{_won[best]} : {_won[1 - best]}", a => { int s; return _squad.TryGetValue(a.Id, out s) && s == best; }, 60, 15);
        }

        protected override void Tick(float dt)
        {
            if (Info.Stage == Ready && _job == Hostage) { Carrying(); return; }
            if (Info.Stage != Attack) return;
            if (!Actors.Any(a => a.Team == Attackers && a.Alive)) { Won(Defenders, "All attackers are down"); return; }
            if (!Actors.Any(a => a.Team == Defenders && a.Alive)) { Won(Attackers, "All defenders are down"); return; }
            // Nobody who's really here is still in it: don't keep them waiting.
            if (!People.Any(p => p.Alive) && Info.Time > 25f) Info.Time = 25f;
            if (_job == Bomb) Wires(dt); else Rescue(dt);
            _barge -= dt;
            if (_barge <= 0f)
            {
                _barge = 0.12f;
                foreach (var b in Bots) if (b.Actor.Alive && b.Thing.Speed > 0.5f) WoodWall.Barge(b.transform.position);
                BotsNail();
            }
            _think -= dt;
            if (_think > 0f || Info.Stage != Attack) return;
            _think = 0.35f;
            Brains();
        }

        /// <summary>The defenders are walking around with somebody under their arm: they only let go when they want to.</summary>
        void Carrying()
        {
            var t = _hostage.Bot.Thing;
            if (t.HeldBy < 0 || G.FindActor(t.HeldBy) == null) return;
            if (Info.Time < 5f && Info.Time > 4.9f) foreach (var a in People) if (a.Id == t.HeldBy) a.Hud("Put them down!", 1.5f);
        }

        /// <summary>The hostage is the only one you can pick up: defenders while they hide them, attackers after that.</summary>
        public override void Seize(Actor by, Actor target, bool left, Vector3 at)
        {
            if (_hostage == null || target != _hostage || by.IsBot || !by.Alive || !Playing) return;
            if (by.Team != (Info.Stage == Ready ? Defenders : Attackers) || Info.Stage == Between) return;
            var bot = _hostage.Bot;
            if (bot.Thing.HeldBy >= 0 || (at - by.Body).sqrMagnitude > 12f || (at - target.Body).sqrMagnitude > 9f) return;
            bot.Seized();
            bot.Thing.PickUp(by.Id, left, at, left ? by.LeftRot : by.RightRot);
            _found |= Info.Stage == Attack;
        }

        // ---------------------------------------------------------------- the bombs

        void Wires(float dt)
        {
            float most = 0f;
            _beep -= dt;
            foreach (var b in _bombs)
            {
                if (b.Off) continue;
                Actor who = null;
                foreach (var a in Actors) if (a.Team == Attackers && a.Alive && Busy(a, b)) who = a;
                b.Done = Mathf.Clamp01(b.Done + (who != null ? dt / Disarm : -dt / 5f));
                most = Mathf.Max(most, b.Done);
                if (who != null && _beep <= 0f) { _beep = Mathf.Lerp(0.6f, 0.18f, b.Done); G.Emit(new NetAct { Kind = ActKind.Sound, A = 30, P = Num.N(b.At + Vector3.up * 0.4f) }); }
                if (b.Done < 1f) continue;
                b.Off = true;
                b.Thing.Change(StoryItem.BombOff);
                who.Score++;
                foreach (var a in People) a.Hud($"BOMB {b.Letter} IS OFF", 2f);
                G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(b.At) });
                if (_bombs.All(x => x.Off)) { Won(Attackers, "Both bombs are off"); return; }
            }
            if (Mathf.Abs(Info.Hazard - most) > 0.04f || most == 0f && Info.Hazard > 0f) { Info.Hazard = most; Dirty(); }
        }

        static bool Busy(Actor a, Charge b)
        {
            Vector3 c = b.At + Vector3.up * 0.3f;
            if (a.IsBot) return (a.Body - c).sqrMagnitude < 1.9f && ((BotActor)a).Bot.Foe == null;
            return (a.LeftHand - c).sqrMagnitude < 0.5f || (a.RightHand - c).sqrMagnitude < 0.5f;
        }

        // ---------------------------------------------------------------- the hostage

        void Rescue(float dt)
        {
            var h = _hostage.Bot;
            bool carried = h.Thing.HeldBy >= 0;
            if (!carried && !h.Limp)
            {
                // Touch them and they come along; a defender's hand stops that again.
                foreach (var a in Actors)
                {
                    if (!a.Alive || a.Team == Held || (a.Body - _hostage.Body).sqrMagnitude > 9f || !Touches(a, _hostage, 0.5f)) continue;
                    if (a.Team == Attackers && _leader == null) { _leader = a; _found = true; h.Say(Line.Hello, true); a.Hud("They're following you. Back to the start!", 2.5f); Dirty(); }
                    else if (a.Team == Defenders && _leader != null && !Actors.Any(x => x.Alive && x.Team == Attackers && (x.Body - _hostage.Body).sqrMagnitude < 9f)) _leader = null;
                }
            }
            if (_leader != null && (!_leader.Alive || _leader.Team != Attackers)) _leader = null;
            _hostage.Freeze(_leader == null || carried);
            h.Goal = _leader != null ? _leader.Feet : (Vector3?)null;
            h.SpeedScale = 1.35f;
            h.Act = _leader == null ? Gesture.Scared : Gesture.None;
            if (Flat(_hostage.Body - _start).magnitude < Zone && Mathf.Abs(_hostage.Body.y - _start.y) < 2.5f && (_found || carried)) { Won(Attackers, "The hostage is safe"); return; }
            // Shouting for help: that's how you find them.
            _cry -= dt;
            if (_leader == null && !carried && _cry <= 0f) { _cry = 9f; h.Say(Line.Held, true); }
            bool known = _found || Info.Time < 60f;
            if (known != _hostage.Has(ActorFlags.Seeker)) { _hostage.Set(ActorFlags.Seeker, known); Dirty(); }
        }

        // ---------------------------------------------------------------- what the bots do

        void Brains()
        {
            foreach (var b in Bots)
            {
                var me = b.Actor;
                if (!me.Alive || me.Team == Held) continue;
                Actor foe = null;
                float best = float.MaxValue;
                foreach (var a in Actors)
                {
                    if (!a.Alive || a.Team == me.Team || a.Team == Held) continue;
                    float d = (a.Body - me.Body).magnitude;
                    if (d > 34f || a.Unseen) continue;
                    bool front = Vector3.Dot(b.transform.forward, (a.Body - me.Body).normalized) > 0.1f || d < 4f || a == me.LastHitBy;
                    if (!front || Physics.Linecast(me.Head, a.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    if (a == b.Foe) d -= 5f;
                    if (d < best) { best = d; foe = a; }
                }
                if (foe != null) { b.Foe = foe; _saw[me.Id] = Time.time; }
                else { float t; if (!_saw.TryGetValue(me.Id, out t) || Time.time > t + 2.5f) b.Foe = null; }
                if (b.Foe != null) continue;
                b.Act = Gesture.None;
                b.Watch = null;
                if (me.Team == Defenders) Guard(b); else Storming(b);
            }
        }

        void Guard(RunnerBot b)
        {
            Vector3 home = _job == Hostage ? _hostage.Feet : _bombs[b.Actor.Id % 2].Off ? _bombs[1 - b.Actor.Id % 2].At : _bombs[b.Actor.Id % 2].At;
            // Somebody's at a bomb: everybody there.
            if (_job == Bomb) foreach (var c in _bombs) if (!c.Off && c.Done > 0.15f) home = c.At;
            if (!b.Goal.HasValue || (b.Goal.Value - home).sqrMagnitude > 81f || Rng.Next(28) == 0)
            {
                Vector3 p;
                b.Goal = GameMap.NavPoint(home + Quaternion.Euler(0, Rng.Next(360), 0) * Vector3.forward * (2f + (float)Rng.NextDouble() * 5f), 2f, out p) && Mathf.Abs(p.y - home.y) < 2f ? p : home;
            }
        }

        void Storming(RunnerBot b)
        {
            var me = b.Actor;
            if (_job == Bomb)
            {
                var c = _bombs[me.Id % 2].Off ? _bombs[1 - me.Id % 2] : _bombs[me.Id % 2];
                b.Goal = c.At;
                if ((me.Body - c.At).sqrMagnitude < 2.6f) { b.Watch = c.At; b.Act = Gesture.Drum; }
                return;
            }
            if (_leader == me) { b.Goal = _start; return; }
            if (_leader != null) { b.Goal = _leader.Feet; return; }
            bool sees = (_hostage.Body - me.Body).sqrMagnitude < 13f * 13f && !Physics.Linecast(me.Head, _hostage.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (sees || _found || Info.Time < 60f) { b.Goal = _hostage.Feet; return; }
            // One hiding place after the other, everybody in their own order.
            int at;
            if (!_search.TryGetValue(me.Id, out at)) _search[me.Id] = at = Rng.Next(_hides.Count);
            Vector3 look = _hides[at % _hides.Count];
            if ((me.Feet - look).sqrMagnitude < 7f) _search[me.Id] = at + 1 + Rng.Next(2);
            b.Goal = look;
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (by == null || by == target) return;
            by.Score++;
            by.Quest(QuestKind.KillInPvP);
            by.Hud($"{target.Name} is out", 1.2f);
        }

        protected override void OnLeave(Actor a) { _votes.Forget(a.Id.ToString()); if (_leader == a) _leader = null; }

        /// <summary>For the automatic playtest (a slow machine): plenty of time left in the attack.</summary>
        public void DevTime() { if (Info.Stage == Attack) { Info.Time = 150f; Dirty(); } }
        /// <summary>For the automatic playtest: how things stand.</summary>
        public string Dev => $"{_job},{Info.Stage},{_round},{_won[0]}:{_won[1]},{(_leader != null ? 1 : 0)},{Info.Hazard:0.00}";
        public Vector3 DevSite => _job == Hostage && _hostage != null ? _hostage.Feet : _bombs.Count > 0 ? (_bombs[0].Off ? _bombs[1].At : _bombs[0].At) : _site;
        public Vector3 DevStart => _start;
    }
}
