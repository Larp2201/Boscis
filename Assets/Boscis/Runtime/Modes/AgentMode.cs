using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Agent: a place full of monkeys minding their own business, three guards, and you with a silenced pistol and a knife on your hip.
    /// You get a name and a face; first to five wins. Guards get suspicious when they see a gun, somebody running like mad, or a body.
    /// Get spotted and they shoot, until they've lost you. Other players are agents too, and nobody has a name over their head.
    /// ActorInfo.Team = how suspicious you look, 0 to 100, and 200 when they're after you.
    /// </summary>
    public class AgentMode : ModeController
    {
        public const int Goal = 5;
        public const byte Blown = 200;
        const int Guards = 3, Crowd = 10;
        const float Sight = 13f, Hides = 6f;

        protected override int Fill => People.Count() + Guards + Crowd;
        protected override float Length => 300f;
        protected override bool Combat => true;
        protected override bool CanHurt(Actor by, Actor target) => Playing && by != target && !(IsGuard(by) && target.IsBot);
        protected override bool CanRip(Actor by, Actor target) => target.IsBot;

        sealed class Case { public float Heat, Unseen, Ping; public Vector3 Was; public Actor Mark; public bool Told; }
        readonly Dictionary<Actor, Case> _cases = new Dictionary<Actor, Case>();
        float _think;

        static bool IsGuard(Actor a) => a != null && a.IsBot && a.Has(ActorFlags.Turn);

        protected override void Setup()
        {
            Info.Goal = $"First to {Goal} targets. Keep your gun down and walk like a monkey.";
            int n = 0;
            foreach (var a in Actors.Where(x => x.IsBot))
            {
                if (n++ < Guards) { a.Set(ActorFlags.Turn, true); a.MaxHp = a.Hp = 120; a.Give(WeaponId.Smg); }
                else a.MaxHp = a.Hp = 30;
            }
            foreach (var a in People) Begin(a);
        }

        void Begin(Actor a)
        {
            _cases[a] = new Case { Was = a.Body };
            a.Give(WeaponId.None);
            a.Also(WeaponId.Silenced); // on your hip: nobody has to see it yet
            a.Also(WeaponId.Knife);
            a.Hud("AGENT\nYour gun's on your hip. Blend in", 5f);
        }

        protected override void OnStart() { foreach (var a in People.ToList()) Next(a); }

        /// <summary>A new name on the list.</summary>
        void Next(Actor a)
        {
            Case c;
            if (!Playing || a.Gone || !_cases.TryGetValue(a, out c)) return;
            var taken = _cases.Values.Where(x => x != c && x.Mark != null).Select(x => x.Mark).ToList();
            var able = Actors.Where(x => x.IsBot && x.Alive && !IsGuard(x) && !taken.Contains(x)).ToList();
            c.Mark = able.Count > 0 ? able[Rng.Next(able.Count)] : null;
            c.Ping = 0f;
            if (c.Mark == null) return;
            a.Hud("YOUR TARGET\n" + BotLook.Describe(((BotActor)c.Mark).Bot.Thing.Variant), 6f);
        }

        /// <summary>Can this one see that one: near enough, in front of it, and nothing in between?</summary>
        static bool Sees(Actor eye, Actor who, float far)
        {
            Vector3 d = who.Body - eye.Head;
            if (who.Unseen || d.sqrMagnitude > far * far || Vector3.Dot(eye.Forward, d.normalized) < 0.25f && d.sqrMagnitude > 4f) return false;
            return !Physics.Linecast(eye.Head, who.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        protected override void Tick(float dt)
        {
            _think -= dt;
            if (_think > 0f) return;
            const float Step = 0.25f;
            _think = Step;
            var guards = Actors.Where(a => IsGuard(a) && a.Alive).ToList();
            var bodies = Actors.Where(a => a.IsBot && !a.Alive).ToList();
            foreach (var g in guards) ((BotActor)g).Bot.Foe = null;
            foreach (var kv in _cases.ToList())
            {
                var a = kv.Key;
                var c = kv.Value;
                if (a.Gone) { _cases.Remove(a); continue; }
                if (!a.Alive) { c.Was = a.Body; continue; }
                if (c.Mark != null && !c.Mark.Alive) c.Mark = null;
                // Somebody on the phone saw your target: a glimpse every now and then.
                c.Ping -= Step;
                if (c.Mark != null && c.Ping <= 0f) { c.Ping = 16f; a.Spot(c.Mark.Id.ToString(), 3.5f); }
                float speed = Flat(a.Body - c.Was).magnitude / Step;
                c.Was = a.Body;
                bool seen = false;
                float heat = 0f;
                foreach (var g in guards)
                {
                    if (!Sees(g, a, a.Team == Blown ? 24f : Sight)) continue;
                    seen = true;
                    float near = Mathf.Lerp(1.6f, 0.6f, (g.Body - a.Body).magnitude / Sight);
                    if (a.Armed) heat = Mathf.Max(heat, 48f * near);
                    if (speed > 4.6f && speed < 30f) heat = Mathf.Max(heat, 16f * near);
                    if (bodies.Any(b => (b.Body - a.Body).sqrMagnitude < 12f)) heat = Mathf.Max(heat, 26f * near);
                }
                if (a.Team == Blown)
                {
                    c.Unseen = seen ? 0f : c.Unseen + Step;
                    if (c.Unseen > Hides) { a.Team = 0; c.Heat = 45f; a.Hud("They've lost you. Act normal.", 2f); }
                    else foreach (var g in guards.OrderBy(x => (x.Body - a.Body).sqrMagnitude).Take(2)) ((BotActor)g).Bot.Foe = a;
                }
                else
                {
                    c.Heat = Mathf.Clamp(c.Heat + (heat > 0f ? heat : -9f) * Step, 0f, 100f);
                    if (heat > 0f && !c.Told) { c.Told = true; a.Hud(a.Armed ? "They can see your gun!" : speed > 4.6f ? "Slow down, they're looking" : "Get away from that body", 1.6f); }
                    if (heat <= 0f && c.Heat < 5f) c.Told = false;
                    if (c.Heat >= 100f) Alarm(a, c);
                }
                byte was = a.Team;
                if (a.Team != Blown) a.Team = (byte)c.Heat;
                if (Mathf.Abs(was - a.Team) > 3) Dirty();
            }
        }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Alarm(Actor a, Case c)
        {
            a.Team = Blown;
            c.Unseen = 0f;
            a.Hud("THEY'VE SEEN YOU! Get out of sight", 2.5f);
            var g = Nearest(a.Body, IsGuard) as BotActor;
            if (g != null) g.Bot.Say(Line.Rage, true);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(a.Body) });
            Dirty();
        }

        protected override void OnKill(Actor by, Actor target)
        {
            Case c;
            if (by != null && by != target && _cases.TryGetValue(by, out c))
            {
                // Who saw that? Guards know what to do; everybody else runs.
                foreach (var a in Actors.ToList())
                {
                    if (!a.IsBot || !a.Alive || a == target || !Sees(a, by, 15f) && (a.Body - target.Body).sqrMagnitude > 16f) continue;
                    if (IsGuard(a)) { c.Heat = Mathf.Min(100f, c.Heat + 55f); continue; }
                    var b = ((BotActor)a).Bot;
                    b.Scare();
                    b.Threat = target.Body;
                    StartCoroutine(Later(9f, () => { if (b != null) b.Threat = null; }));
                    c.Heat = Mathf.Min(100f, c.Heat + 9f);
                }
                if (c.Heat >= 100f && by.Team != Blown) Alarm(by, c);
                if (target == c.Mark || !target.IsBot)
                {
                    by.Score++;
                    by.Quest(QuestKind.KillInPvP);
                    by.Hud(target.IsBot ? $"TARGET DOWN  {by.Score}/{Goal}" : $"You got agent {target.Name}!  {by.Score}/{Goal}", 2f);
                    c.Mark = target == c.Mark ? null : c.Mark;
                    if (by.Score >= Goal) { Finish($"{by.Name} finished the list!", a => a == by, 60, 15); return; }
                    if (c.Mark == null) { var who = by; StartCoroutine(Later(2.5f, () => Next(who))); }
                }
                else if (!IsGuard(target)) by.Hud("That wasn't your target!", 1.6f);
            }
            if (!target.IsBot)
            {
                target.Hud("Your cover's gone. New one in 5...", 3f);
                StartCoroutine(Later(5f, () =>
                {
                    if (target.Gone || target.Alive || !Playing) return;
                    target.Revive();
                    target.Team = 0;
                    Case mine;
                    if (_cases.TryGetValue(target, out mine)) mine.Heat = 0f;
                    Put(target, SafeSpot(target));
                    target.Give(WeaponId.None);
                    target.Also(WeaponId.Silenced);
                    target.Also(WeaponId.Knife);
                    Dirty();
                }));
                return;
            }
            // Somebody else comes for a walk after a while.
            StartCoroutine(Later(Random.Range(16f, 26f), () =>
            {
                if (target.Gone || target.Alive || !Playing) return;
                bool guard = IsGuard(target);
                target.Revive();
                target.Hp = target.MaxHp;
                Put(target, Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)]);
                if (guard) target.Give(WeaponId.Smg);
                foreach (var p in People.ToList()) { Case x; if (_cases.TryGetValue(p, out x) && x.Mark == null) Next(p); }
            }));
        }

        protected override void OnJoin(Actor a) { Put(a, SafeSpot(a)); Begin(a); Next(a); }
        protected override void OnLeave(Actor a) => _cases.Remove(a);
        protected override void TimeUp()
        {
            var best = People.OrderByDescending(a => a.Score).FirstOrDefault();
            if (best == null || best.Score == 0) { Finish("Out of time", null); return; }
            Finish($"{best.Name} got {best.Score}", a => a == best && (best.Score >= 3 || People.Count() > 1), 45, 15);
        }

        /// <summary>For the automatic playtest: where the first player's target is, and who the guards are.</summary>
        public Actor DevMark => _cases.Values.Select(c => c.Mark).FirstOrDefault(m => m != null);
        public string Dev { get { var c = _cases.Values.FirstOrDefault(); var p = People.FirstOrDefault(); return c == null || p == null ? "" : $"{(int)c.Heat},{p.Team},{p.Score},{(c.Mark != null ? c.Mark.Id : -1)}"; } }
        public Actor DevGuard => Actors.FirstOrDefault(a => IsGuard(a) && a.Alive);
    }

    /// <summary>
    /// The Monster's Helper: Be the Monster, with a traitor. One of the monkeys has a taser and works for the monster: point at somebody and press
    /// the ability button to show the monster where they are. Nobody's told who it is. On your own you're the helper, and a bot is the monster.
    /// </summary>
    public class HelperMode : BeMonsterMode
    {
        Actor _helper;
        MonsterBot _beast;
        const float PingWait = 6f;
        float _next;

        protected override void Setup()
        {
            if (People.Count() > 1) base.Setup();
            else
            {
                var kinds = new[] { MonsterKind.Brute, MonsterKind.Crawler, MonsterKind.Wilt, MonsterKind.Gnash };
                _kind = kinds[Rng.Next(kinds.Length)];
                _beast = SpawnMonster(_kind, Map.MonsterSpawns[Rng.Next(Map.MonsterSpawns.Count)], (m, a) => { if (Playing && a != _helper) { Scare(a, m.Kind); Maul(m, a); } }, false);
                _beast.Frozen = true;
                _beast.Undying = true;
                _beast.Sight = 11f; // it needs you
            }
            var able = People.Where(a => a != _hunter).ToList();
            _helper = able[Rng.Next(able.Count)];
            _helper.Give(WeaponId.None);
            _helper.Give(WeaponId.Taser);
            Info.Goal = _hunter != null ? "One of you works for the monster. But who?" : "Help the monster catch them all";
            _helper.Hud("YOU WORK FOR THE MONSTER\nA: show it who you're pointing at\nTaser: stop them running" + (_hunter != null ? "\nDon't let the others find out" : ""), 7f);
            if (_hunter != null) StartCoroutine(Later(1f, () => { if (!_hunter.Gone) _hunter.Hud($"{_helper.Name} is on your side.\nBlue means: they've found somebody for you", 5f); }));
            if (_beast != null) _beast.Targets = Actors.Where(a => a != _helper).ToList();
        }

        protected override void OnStart()
        {
            if (_beast != null) _beast.Frozen = false; else base.OnStart();
        }

        protected override void Think()
        {
            if (_beast == null) { base.Think(); return; }
            foreach (var b in Bots) b.Threat = _beast.transform.position;
        }

        protected override void Tick(float dt)
        {
            if (_beast == null) base.Tick(dt);
        }

        protected override bool CanZap(Actor by, Actor target) => by == _helper && Playing && !Perks.IsMonster(target);
        /// <summary>Your own helper can't be eaten.</summary>
        public override void Seize(Actor by, Actor target, bool left, Vector3 at)
        {
            if (target == _helper && by == _hunter) { by.Hud("That's your helper!", 1.2f); return; }
            base.Seize(by, target, left, at);
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Perk && who == _helper && Playing && who.Alive) { Point(who, Num.U(a.Q)); return; }
            base.Request(who, a);
        }

        void Point(Actor who, Vector3 way)
        {
            if (Time.time < _next) { who.Hud($"Ready in {Mathf.CeilToInt(_next - Time.time)}s", 1f); return; }
            Actor best = null;
            float most = 0.88f; // about 28 degrees
            foreach (var a in Actors)
            {
                if (a == who || a == _hunter || !a.Alive) continue;
                float d = Vector3.Dot(way.normalized, (a.Body - who.Head).normalized);
                if (d > most) { most = d; best = a; }
            }
            if (best == null) { who.Hud("Point at a monkey", 1.2f); return; }
            _next = Time.time + PingWait;
            Mark(best, 6f);
            who.Hud($"The monster knows where {best.Name} is", 1.5f);
        }

        void Mark(Actor prey, float seconds)
        {
            _helper.Spot(prey.Id.ToString(), seconds);
            if (_hunter != null && !_hunter.Gone) _hunter.Spot(prey.Id.ToString(), seconds);
            if (_beast == null) return;
            for (float t = 0f; t < seconds; t += 1.5f)
                StartCoroutine(Later(t, () => { if (_beast != null && !_beast.Dead && prey.Alive) _beast.Investigate(prey.Body); }));
        }

        protected override void Zapped(Actor by, Actor target) { by.Hud($"{target.Name} can't move!", 1.2f); Mark(target, 3.5f); }

        protected override void OnKill(Actor by, Actor target)
        {
            if (_helper != null && target != _helper) _helper.Score++;
            if (_beast == null && target == _helper) { }
            if (Actors.Any(a => a != _hunter && a != _helper && a.Alive)) return;
            Finish("THE MONSTER GOT EVERYBODY!", a => a == _hunter || a == _helper, 60);
        }

        protected override void OnLeave(Actor a)
        {
            if (a == _helper) _helper = null;
            base.OnLeave(a);
        }

        protected override void TimeUp()
        {
            int left = Actors.Count(a => a != _hunter && a != _helper && a.Alive);
            Finish($"TIME'S UP! {left} monkeys got away." + (_hunter != null && _helper != null ? $"\nThe helper was {_helper.Name}" : ""), a => a != _hunter && a != _helper && a.Alive, 40, 20);
        }

        public Actor DevPrey => Actors.FirstOrDefault(a => a.IsBot && a.Alive);
    }
}
