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
            foreach (var a in People) a.Give(WeaponId.None);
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
            if (left == 0) Finish("The monster got everyone!");
        }

        protected override void TimeUp()
        {
            Finish($"MONKEYS WIN! {AliveCount} got away.");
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
            foreach (var a in People) if (a != _hunter) a.Give(WeaponId.None);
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
            if (_hunter == null || _hunter.Gone) { Finish("The monster ran away!"); return; }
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
            if (by == _hunter) { _caught++; }
            if (!Actors.Any(a => a != _hunter && a.Alive)) Finish($"{_hunter.Name} CAUGHT EVERYONE!");
        }

        protected override void OnLeave(Actor a) { if (a == _hunter) Finish("The monster ran away!"); }
        protected override void TimeUp()
        {
            int left = Actors.Count(a => a != _hunter && a.Alive);
            Finish($"TIME'S UP! {left} monkeys got away, {_caught} didn't.");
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
                    if (Invincible && a is LocalActor || !_round.Infect(a.Id)) continue;
                    Turn(a, false);
                    if (_round.Over) { Finish($"EVERYONE'S INFECTED! {a.Name} lasted longest."); return; }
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

        protected override void OnLeave(Actor a) { if (_round != null) { _round.Remove(a.Id); if (_round.Infected.Count == 0 && Playing) Finish("The infection is gone!"); } }
        protected override void TimeUp() => Finish($"{_round.Clean.Count} MONKEYS STAYED CLEAN!");
    }

}
