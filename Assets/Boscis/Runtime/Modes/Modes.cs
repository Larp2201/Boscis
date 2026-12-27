using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Bot is Monster: the map's monster hunts everybody for two minutes.</summary>
    public class MonsterMode : ModeController
    {
        protected override bool JoinMidRound => false;

        protected override void Setup()
        {
            var kind = Core.Monsters.DefaultFor(World.Map, Rng);
            var first = SpawnMonster(kind, Map.MonsterSpawns[Rng.Next(Map.MonsterSpawns.Count)], (m, a) => Caught(m, a));
            first.Frozen = true;
            first.Undying = true;
            Second(first, Caught);
            // Nobody comes to a party alone.
            if (World.Map == "backrooms_party" && kind == MonsterKind.Partygoer)
                for (int i = 1; i < 4 && i < Map.MonsterSpawns.Count; i++) { var more = SpawnMonster(kind, Map.MonsterSpawns[i], (m, a) => Caught(m, a)); more.Frozen = more.Undying = true; }
            foreach (var a in People) a.Give(WeaponId.None, true);
            var info = Core.Monsters.Get(kind);
            Info.Goal = $"{info.Name.ToUpperInvariant()}: {info.Tip}";
            foreach (var a in People) a.Hud($"Something is waking up...\n{info.Name}: {info.Tip}", 5f);
        }

        void Caught(MonsterBot m, Actor a) { if (!Playing) return; Scare(a, m.Kind); Maul(m, a); }

        protected override void OnStart()
        {
            foreach (var m in Monsters) m.Frozen = false;
            foreach (var a in People) a.Hud("RUN!", 1.5f);
        }

        protected override void Think()
        {
            foreach (var b in Bots)
            {
                MonsterBot near = null;
                foreach (var m in Monsters) if (near == null || (m.transform.position - b.transform.position).sqrMagnitude < (near.transform.position - b.transform.position).sqrMagnitude) near = m;
                // Bots fall for the Mimic and the bunny, just like everyone else.
                bool fooled = near != null && (near.Kind == MonsterKind.BunBun || near.Kind == MonsterKind.Mimic && (near.transform.position - b.transform.position).magnitude > 4f);
                b.Threat = near != null && !fooled ? near.transform.position : (Vector3?)null;
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            int left = AliveCount;
            if (left == 0) Finish("The monster got everyone!", null);
        }

        protected override void TimeUp()
        {
            foreach (var p in People) if (p.Alive) p.Quest(QuestKind.SurviveMonster);
            Finish($"MONKEYS WIN! {AliveCount} got away.", a => a.Alive, 45);
        }
    }

    /// <summary>Be the Monster: one player is the monster they picked in the hub, everyone else runs.</summary>
    public class BeMonsterMode : ModeController
    {
        protected override bool JoinMidRound => false;
        protected override int Fill => 8;
        protected override int Needs => 2;
        protected override float Length => 150f;
        protected Actor _hunter;
        protected MonsterKind _kind;
        BunBunTimer _bun;
        bool _held;
        float _unseen, _pace;
        int _caught;

        protected override void Setup()
        {
            var people = People.ToList();
            _hunter = people[Rng.Next(people.Count)];
            _kind = Core.Monsters.Lair(World.Map) ?? _hunter.Monster;
            _hunter.Set(ActorFlags.Monster, true);
            Put(_hunter, Map.MonsterSpawns[0]);
            _hunter.Freeze(true);
            Become(_kind);
            if (_kind == MonsterKind.BunBun) _bun = new BunBunTimer(Rng, 40f, 60f);
            Info.Goal = "Grab them and tear them apart before time runs out";
            foreach (var a in People) if (a != _hunter) a.Give(WeaponId.None, true);
            string tip = $"\n{Core.Monsters.Get(_kind).Perk}: {Core.Monsters.Get(_kind).PerkTip}";
            string how = _kind == MonsterKind.BunBun ? "" : "\nGrab them with one hand, tear with the other";
            foreach (var a in People) a.Hud(a == _hunter ? $"You are THE MONSTER: {Core.Monsters.Get(_kind).Name}!{tip}{how}" : $"{_hunter.Name} is a monster. RUN AND HIDE!", 5.5f);
        }

        void Become(MonsterKind k)
        {
            _kind = k;
            _hunter.Look = (byte)(1 + (int)k);
            _hunter.PerkAt = Time.time + 1f;
            _hunter.Speed(PaceOf(k));
            _hunter.Fly(k == MonsterKind.Swarm);
            Dirty();
        }

        protected override void OnStart() => _hunter.Freeze(false);

        protected override void Think()
        {
            if (_hunter == null || _hunter.Gone) return;
            foreach (var b in Bots)
            {
                float d = (_hunter.Body - b.transform.position).magnitude;
                bool fooled = _kind == MonsterKind.BunBun || _kind == MonsterKind.Mimic && d > 3.5f;
                b.Threat = fooled ? (Vector3?)null : _hunter.Body;
            }
        }

        protected override void Tick(float dt)
        {
            if (_hunter == null || _hunter.Gone) { Finish("The monster ran away!", a => true, 15); return; }
            if (_bun != null && _bun.Tick(dt)) Hatch(_hunter);
            if (_kind == MonsterKind.Statue)
            {
                bool seen = Actors.Any(a => a != _hunter && a.Alive && Sees(a, _hunter));
                if (seen != _held) { _held = seen; _hunter.Freeze(seen); }
                // The longer nobody looks, the faster it comes.
                _unseen = seen ? 0f : _unseen + dt;
                float pace = PaceOf(MonsterKind.Statue) * 0.72f * StatueRules.Speed(_unseen);
                if (Mathf.Abs(pace - _pace) > 0.08f) { _pace = pace; _hunter.Speed(pace); }
            }
            // Catching somebody: take them in your hand, and tear (ModeController.Seize and Rip).
        }

        /// <summary>The Statue can't close its hand while somebody's looking.</summary>
        public override void Seize(Actor by, Actor target, bool left, Vector3 at)
        {
            if (_kind == MonsterKind.Statue && _held && target != null && !target.IsBot) { by.Hud("Somebody's looking at you", 1f); return; }
            base.Seize(by, target, left, at);
        }

        protected override void Hatch(Actor who)
        {
            if (_kind != MonsterKind.BunBun) return;
            if (Playing && Info.Time > Length - 8f) { who.Hud("Not yet. Hide somewhere good first!", 1.5f); return; }
            _bun = null;
            Burst(_hunter);
            Become(MonsterKind.Hollow);
            _hunter.Hud("THE HOLLOW IS OUT!\nHold the ability button to be a bunny again", 3.5f);
        }

        protected override bool FoldUp(Actor who)
        {
            if (_kind != MonsterKind.Hollow) return false;
            Burst(_hunter);
            Become(MonsterKind.BunBun);
            _hunter.PerkAt = Time.time + 4f;
            _hunter.Hud("Just a bunny. Nobody's scared of a bunny.", 2.5f);
            return true;
        }

        static bool Sees(Actor a, Actor b)
        {
            Vector3 d = b.Body - a.Head;
            return d.magnitude < (a.IsBot ? 9f : 40f) && Vector3.Dot(a.Forward, d.normalized) > 0.65f && !Physics.Linecast(a.Head, b.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Perk && who == _hunter && Playing) UsePerk(who, _kind, Num.U(a.Q), a.A == 1);
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (by == _hunter) { _caught++; _hunter.Quest(QuestKind.CatchMonkeys); }
            if (!Actors.Any(a => a != _hunter && a.Alive)) Finish($"{_hunter.Name} CAUGHT EVERYONE!", a => a == _hunter, 60);
        }

        protected override void OnLeave(Actor a) { if (a == _hunter) Finish("The monster ran away!", x => true, 15); }
        protected override void TimeUp()
        {
            int left = Actors.Count(a => a != _hunter && a.Alive);
            Finish($"TIME'S UP! {left} monkeys got away, {_caught} didn't.", a => a != _hunter && a.Alive, 40, 10 + _caught * 4);
        }
    }

    /// <summary>Infection: touch spreads it. The last clean monkey wins, or everyone still clean when time runs out.</summary>
    public class InfectionMode : ModeController
    {
        protected override int Needs => 2;
        protected override int Fill => 8;
        protected override bool JoinMidRound => false;
        InfectionRound _round;

        protected override void Setup()
        {
            Info.Goal = "Someone is about to turn green. Don't let them touch you!";
            foreach (var a in People) a.Hud("INFECTION\nSomeone's about to turn green...", 4f);
        }

        protected override void OnStart()
        {
            var first = Actors[Rng.Next(Actors.Count)];
            _round = new InfectionRound(Actors.Select(a => a.Id), first.Id, Length);
            Turn(first, true);
        }

        void Turn(Actor a, bool first)
        {
            a.Set(ActorFlags.Infected, true);
            a.Speed(1.12f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 3, P = Num.N(a.Body) });
            a.Hud(first ? "YOU'RE INFECTED!\nTouch the others!" : "You've been infected!\nGet the rest!", 2.5f);
            Dirty();
        }

        protected override void Tick(float dt)
        {
            _round.Tick(dt);
            foreach (var sick in Actors.Where(a => a.Has(ActorFlags.Infected)).ToList())
                foreach (var a in Actors.ToList())
                {
                    if (a.Has(ActorFlags.Infected) || !a.Alive || !Touches(sick, a)) continue;
                    if (Mods.Invincible && a is LocalActor || !_round.Infect(a.Id)) continue;
                    Turn(a, false);
                    if (_round.Over) { Finish($"EVERYONE'S INFECTED! {a.Name} lasted longest.", x => x.Id == _round.LastClean, 50, 12); return; }
                }
            foreach (var b in Bots)
            {
                bool sick = b.Actor.Has(ActorFlags.Infected);
                var other = Nearest(b.transform.position, a => a.Has(ActorFlags.Infected) != sick);
                b.Prey = sick ? other : null;
                b.Threat = !sick && other != null ? other.Body : (Vector3?)null;
            }
            Info.Goal = $"Clean monkeys left: {_round.Clean.Count}";
        }

        protected override void OnLeave(Actor a) { if (_round != null) { _round.Remove(a.Id); if (_round.Infected.Count == 0 && Playing) Finish("The infection is gone!", x => true, 20); } }
        protected override void TimeUp() => Finish($"{_round.Clean.Count} MONKEYS STAYED CLEAN!", a => !a.Has(ActorFlags.Infected), 45);
    }

    /// <summary>Hide & Seek: hiders get half a minute, and can turn into a prop. Seekers catch by touching or hitting.</summary>
    public class HideMode : ModeController
    {
        protected override int Needs => 2;
        protected override int Fill => 7;
        protected override bool JoinMidRound => false;
        protected override float CountdownTime => 25f;
        protected override float Length => 150f;
        readonly Dictionary<Actor, Vector3> _was = new Dictionary<Actor, Vector3>();
        readonly Dictionary<Actor, float> _speed = new Dictionary<Actor, float>();
        float _think;

        protected override void Setup()
        {
            int seekers = Mathf.Max(1, Actors.Count / 5);
            foreach (var a in Shuffled(Actors).Take(seekers))
            {
                a.Set(ActorFlags.Seeker, true);
                a.Freeze(true);
                Put(a, Map.MonsterSpawns[0]);
            }
            foreach (var a in Actors)
            {
                bool seek = a.Has(ActorFlags.Seeker);
                if (a.IsBot && !seek)
                {
                    var bot = ((BotActor)a).Bot;
                    var spots = Map.ItemSpots.Concat(Map.RunnerSpawns).ToList();
                    bot.Goal = spots[Rng.Next(spots.Count)] + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
                }
                a.Hud(seek ? "You SEEK! Count to 25...\nTouch or hit them to catch them." : "HIDE!\n" + "Ability button (Q / A) turns you into a crate, barrel...", 6f);
            }
            Info.Goal = "Hide! The seeker is counting.";
        }

        protected override void OnStart()
        {
            foreach (var a in Actors)
            {
                if (a.Has(ActorFlags.Seeker)) { a.Freeze(false); a.Speed(1.15f); a.Hud("Ready or not, here you come!", 2f); continue; }
                a.Hud("They're coming!", 2f);
                if (!a.IsBot) continue;
                ((BotActor)a).Bot.Goal = null;
                a.Freeze(true);
                if (Rng.Next(3) > 0) a.Look = (byte)(50 + Rng.Next(MonkeyAvatar.Disguises.Length));
            }
        }

        protected override void Tick(float dt)
        {
            foreach (var a in Actors)
            {
                Vector3 was;
                if (!_was.TryGetValue(a, out was)) was = a.Body;
                float v;
                _speed.TryGetValue(a, out v);
                _speed[a] = Mathf.Lerp(v, (a.Body - was).magnitude / Mathf.Max(dt, 1e-4f), 0.08f);
                _was[a] = a.Body;
            }
            var seekers = Actors.Where(a => a.Has(ActorFlags.Seeker) && a.Alive).ToList();
            foreach (var s in seekers)
                foreach (var h in Actors.ToList())
                    if (!h.Has(ActorFlags.Seeker) && h.Alive && Touches(s, h, 0.35f)) Found(s, h);
            int left = Actors.Count(a => !a.Has(ActorFlags.Seeker) && a.Alive);
            Info.Goal = $"Hiding: {left}";
            _think -= dt;
            if (_think > 0f) return;
            _think = 0.4f;
            foreach (var s in seekers.Where(x => x.IsBot))
            {
                var bot = ((BotActor)s).Bot;
                bot.Prey = Nearest(s.Body, h => !h.Has(ActorFlags.Seeker) && Notices(s, h));
                if (bot.Prey != null) { bot.Goal = null; continue; }
                if (!bot.Goal.HasValue || (bot.Goal.Value - bot.transform.position).sqrMagnitude < 9f || Rng.Next(30) == 0)
                    bot.Goal = Map.RunnerSpawns.Concat(Map.ItemSpots).OrderBy(_ => Rng.Next()).First();
            }
        }

        /// <summary>A crate that stands still is just a crate... unless the seeker gets suspicious.</summary>
        bool Notices(Actor s, Actor h)
        {
            Vector3 d = h.Body - s.Head;
            float v;
            _speed.TryGetValue(h, out v);
            if (d.magnitude > 11f || Physics.Linecast(s.Head, h.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            bool prop = h.Look >= 50;
            if (prop && v < 0.5f) return d.magnitude < 2.5f && Rng.Next(12) == 0;
            return Vector3.Dot(s.Forward, d.normalized) > 0.2f || v > 1.5f && d.magnitude < 6f;
        }

        void Found(Actor by, Actor h)
        {
            h.Look = 0;
            by.Score++;
            Kill(by, h);
            if (!h.IsBot) h.Hud($"{by.Name} found you!", 3f);
            by.Hud($"Found {h.Name}!", 1.5f);
        }

        protected override void OnPunch(Actor by, Actor target)
        {
            if (Playing && by.Has(ActorFlags.Seeker) && !target.Has(ActorFlags.Seeker) && target.Alive) Found(by, target);
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Disguise || who.Has(ActorFlags.Seeker) || !who.Alive) return;
            int now = who.Look >= 50 ? who.Look - 50 : -1;
            now++;
            who.Look = now >= MonkeyAvatar.Disguises.Length ? (byte)0 : (byte)(50 + now);
            who.Hud(who.Look == 0 ? "You're a monkey again" : "You're a " + MonkeyAvatar.Disguises[now].ToLowerInvariant() + ". Don't move!", 1.5f);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(who.Body) });
            Dirty();
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (!Actors.Any(a => !a.Has(ActorFlags.Seeker) && a.Alive)) Finish("EVERYONE WAS FOUND! Seekers win.", a => a.Has(ActorFlags.Seeker), 50);
        }
        protected override void OnLeave(Actor a) { if (Playing && !Actors.Any(x => x.Has(ActorFlags.Seeker))) Finish("The seeker went home!", x => true, 15); }
        protected override void TimeUp() => Finish("HIDERS WIN! Nobody found them all.", a => !a.Has(ActorFlags.Seeker) && a.Alive, 45);
    }

    /// <summary>King of the Hill: whoever is closest to the middle of the glowing hill scores. It moves. Punch people off it.</summary>
    public class HillMode : ModeController
    {
        protected override int Needs => 2;
        protected override float Length => 180f;
        const int Goal = 60;
        public const float Radius = 3f;
        const float Stay = 45f;
        List<Vector3> _spots;
        int _at;
        float _move, _tick;

        protected override void Setup()
        {
            _spots = Shuffled(Map.HillSpots.Count > 0 ? Map.HillSpots : Map.RunnerSpawns);
            Next();
            Info.Goal = $"Stand on the glowing hill. First to {Goal}!";
            foreach (var a in People) { a.Give(WeaponId.None, true); a.Hud("KING OF THE HILL\nPunch them off it! Abilities are on.", 4f); }
        }

        void Next()
        {
            Info.Spot = Num.N(_spots[_at++ % _spots.Count]);
            _move = Stay;
            Dirty();
        }

        protected override void Tick(float dt)
        {
            _move -= dt;
            if (_move <= 0f) { Next(); G.Emit(new NetAct { Kind = ActKind.HudAll, S = "The hill moved!", F = 1.5f }); }
            Vector3 spot = Num.U(Info.Spot);
            var king = Nearest(spot + Vector3.up * 0.4f, a => On(a, spot));
            _tick -= dt;
            if (_tick <= 0f && king != null)
            {
                _tick = 1f;
                king.Score++;
                Info.Extra = king.Id;
                Dirty();
                if (king.Score >= Goal) { Finish($"{king.Name} IS THE KING!", a => a == king, 60); return; }
            }
            if (king == null) Info.Extra = -1;
            foreach (var b in Bots)
            {
                b.Goal = spot;
                var rival = Nearest(b.transform.position, a => a != b.Actor && On(a, spot));
                b.Foe = rival != null && (rival.Body - b.transform.position).sqrMagnitude < 9f ? rival : null;
            }
        }

        static bool On(Actor a, Vector3 spot)
        {
            Vector3 d = a.Body - spot;
            return d.y > -1f && d.y < 3.5f && d.x * d.x + d.z * d.z < Radius * Radius;
        }

        protected override void OnJoin(Actor a) => a.Give(WeaponId.None, true);
        protected override void TimeUp()
        {
            var best = Actors.OrderByDescending(a => a.Score).First();
            Finish($"{best.Name} WINS with {best.Score}!", a => a == best, 50);
        }
    }

    /// <summary>Don't Splash: the water rises, you climb.</summary>
    public class SplashMode : ModeController
    {
        protected override int Fill => 7;
        protected override bool JoinMidRound => false;
        protected override float CountdownTime => 8f;
        protected override float Length => 140f;
        sealed class Climber { public RunnerBot Bot; public Vector3[] Path; public int At; public float Nerve; }
        readonly List<Climber> _climbers = new List<Climber>();
        Actor _last;

        protected override void Setup()
        {
            Info.Hazard = Map.WaterFrom;
            Info.Goal = "The water's coming. CLIMB!";
            foreach (var a in People) a.Hud("DON'T SPLASH!\nGet as high as you can.", 5f);
            int i = 0;
            foreach (var b in Bots)
            {
                if (Map.ClimbPaths.Count == 0) break;
                var path = Map.ClimbPaths[i++ % Map.ClimbPaths.Count];
                var c = new Climber { Bot = b, Path = path, Nerve = Random.Range(0.3f, 2.6f) };
                b.Goal = path[0];
                _climbers.Add(c);
            }
        }

        protected override void Tick(float dt)
        {
            float t = Mathf.Clamp01(1f - (Info.Time - 12f) / (Length - 12f)); // holds at the top for the last few seconds
            Info.Hazard = Mathf.Lerp(Map.WaterFrom, Map.WaterTo, t);
            foreach (var c in _climbers)
            {
                if (c.Bot == null || !c.Bot.Actor.Alive || c.Bot.Hopping || c.At >= c.Path.Length) continue;
                float feet = c.Bot.transform.position.y;
                bool near = c.At > 0 || (c.Path[0] - c.Bot.transform.position).magnitude < 5f;
                if (!near || feet - Info.Hazard > c.Nerve) continue;
                if (Rng.Next(100) < 3) { c.Nerve = -1f; continue; } // froze up. Oh no.
                Vector3 to = c.Path[c.At++] + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
                c.Bot.HopTo(to, 0.55f + Vector3.Distance(c.Bot.transform.position, to) * 0.09f);
            }
            foreach (var a in Actors.ToList())
            {
                float y = a.IsBot ? a.Head.y - 0.45f : a.Head.y - 0.12f;
                if (!a.Alive || y > Info.Hazard || Mods.Invincible && a is LocalActor) continue;
                _last = a;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 4, P = Num.N(new Vector3(a.Body.x, Info.Hazard, a.Body.z)) });
                a.Die();
                a.Hud("SPLASH!", 2f);
                Dirty();
            }
            int left = AliveCount;
            Info.Goal = $"Still dry: {left}";
            if (left == 0) Finish($"EVERYONE SPLASHED! {_last.Name} lasted longest.", a => a == _last, 45);
            else if (left == 1 && Actors.Count > 1) { var w = Actors.First(a => a.Alive); Finish($"{w.Name} STAYED DRY!", a => a == w, 60); }
        }
        protected override void TimeUp() => Finish($"{AliveCount} MONKEYS STAYED DRY!", a => a.Alive, 50);
    }
}
