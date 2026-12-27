using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Blackout: not a single light on, and something is in here with you. First everybody votes: is it one of you, or a bot?
    /// (Which one of you, it doesn't say.) Then find all the fuses with the tiny light on your forehead, that only you can see.
    /// </summary>
    public class BlackoutMode : ModeController
    {
        /// <summary>RoundInfo.Extra: people are voting. 1 = the lights are back on.</summary>
        public const int Voting = 10;
        /// <summary>Time to vote, and then to get away from each other.</summary>
        const float Vote = 9f, Head = 6f;
        protected override bool JoinMidRound => false;
        protected override int Fill => 5;
        protected override int Needs => 2;
        protected override float CountdownTime => Vote + Head;
        protected override float Length => 270f;
        readonly List<NetThing> _fuses = new List<NetThing>();
        readonly MonsterVote _votes = new MonsterVote();
        int _need, _got;
        float _think, _ping = PingEvery;
        /// <summary>Every now and then everybody shows up in blue for a moment, right through the walls. Not the monster: count the dots!</summary>
        const float PingEvery = 30f, PingLasts = 3.5f;
        bool _decided;
        /// <summary>The player who's the monster. Nobody: it's a bot.</summary>
        Actor _beast;
        MonsterKind _kind;
        /// <summary>The bot that's hunting right now: when it dies, another one comes.</summary>
        MonsterBot Hunter => Monsters.FirstOrDefault(m => m != null && !m.Dead);

        protected override void Setup()
        {
            var spots = Shuffled(Map.ItemSpots.Count >= 4 ? Map.ItemSpots : Map.ItemSpots.Concat(Map.RunnerSpawns));
            _need = Mathf.Min(spots.Count, 4 + People.Count() / 2);
            for (int i = 0; i < _need; i++)
            {
                var go = StoryItem.Model(StoryItem.Fuse);
                go.transform.position = spots[i] + Vector3.up * 0.35f;
                go.transform.SetParent(GameMap.Loose, true);
                _fuses.Add(NetThing.Host(go, NetThing.Item, StoryItem.Fuse));
            }
            foreach (var a in People) a.Give(WeaponId.None, true);
            Info.Extra = Voting;
            Info.Votes = _votes.Text;
            Info.Goal = "Who's the monster?";
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind == ActKind.Vote && !_decided) { _votes.Cast(who.Id.ToString(), a.S == "player"); Info.Votes = _votes.Text; Dirty(); }
            else if (a.Kind == ActKind.Perk && who == _beast && Playing) UsePerk(who, _kind, Num.U(a.Q));
        }

        protected override void Think()
        {
            if (_decided || Info.Phase != RoundPhase.Countdown) return;
            // Everybody's voted: no need to wait.
            if (_votes.Count(true) + _votes.Count(false) >= People.Count() && Info.Time > Head + 1f) Info.Time = Head + 1f;
            if (Info.Time <= Head) Decide();
        }

        void Decide()
        {
            _decided = true;
            Info.Extra = 0;
            var people = People.ToList();
            var from = Map.MonsterSpawns[Rng.Next(Map.MonsterSpawns.Count)];
            if (_votes.Player(Rng) && Actors.Count > 1 && people.Count > 0)
            {
                _beast = people[Rng.Next(people.Count)];
                _kind = Core.Monsters.Lair(World.Map) ?? (_beast.Monster == MonsterKind.BunBun ? MonsterKind.Hollow : _beast.Monster);
                _beast.Set(ActorFlags.Monster, true);
                _beast.Look = (byte)(1 + (int)_kind);
                _beast.PerkAt = Time.time + Head;
                Put(_beast, from);
                _beast.Speed(PaceOf(_kind));
                _beast.Fly(_kind == MonsterKind.Swarm);
                _beast.Freeze(true);
            }
            else
            {
                var first = SpawnMonster(Core.Monsters.ForBlackout(Rng), from, (m, a) => { if (!Playing) return; Scare(a, m.Kind); Maul(m, a); }, knowsAll: false);
                first.Frozen = true;
                first.Undying = true;
                first.Sight = 9f;
                Second(first, (m, a) => { if (!Playing) return; Scare(a, m.Kind); Maul(m, a); }, false);
            }
            foreach (var a in people)
                a.Hud(a == _beast ? $"YOU'RE THE MONSTER\nGet them all before they find {_need} fuses" : (_beast != null ? "IT'S ONE OF YOU" : "IT'S A BOT") + $"\nFind {_need} fuses", 5f);
            Goal();
        }

        void Goal() { Info.Goal = $"Fuses: {_got}/{_need}"; Dirty(); }

        protected override void OnStart()
        {
            if (!_decided) Decide();
            foreach (var m in Monsters) m.Frozen = false;
            if (_beast != null) _beast.Freeze(false);
            Vector3? growl = Hunter != null ? Hunter.transform.position : _beast != null ? _beast.Body : (Vector3?)null;
            if (growl.HasValue) G.Emit(new NetAct { Kind = ActKind.Sound, A = 19, P = Num.N(growl.Value + Vector3.up) });
        }

        protected override void Tick(float dt)
        {
            foreach (var a in Actors)
            {
                // Bots only help when somebody has to beat a player.
                if (!a.Alive || a == _beast || a.IsBot && _beast == null) continue;
                foreach (var f in _fuses.ToList())
                {
                    if (f == null) { _fuses.Remove(f); continue; }
                    Vector3 p = f.transform.position;
                    if ((p - a.Body).sqrMagnitude > 1.1f && (p - a.LeftHand).sqrMagnitude > 0.2f && (p - a.RightHand).sqrMagnitude > 0.2f) continue;
                    _fuses.Remove(f);
                    Destroy(f.gameObject);
                    _got++;
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 8, P = Num.N(p) });
                    G.Emit(new NetAct { Kind = ActKind.HudAll, S = $"{a.Name} found a fuse! {_got}/{_need}", F = 2f });
                    a.Quest(QuestKind.CollectStoryItem);
                    if (Hunter != null) Hunter.Investigate(p); // that made a noise
                    Goal();
                    if (_got < _need) continue;
                    Info.Extra = 1; // lights on, for everybody
                    foreach (var x in People) if (x.Alive && x != _beast) x.Quest(QuestKind.SurviveMonster);
                    Finish("THE LIGHTS ARE BACK! Monkeys win.", x => x.Alive && x != _beast, 60, 15);
                    return;
                }
            }
            _ping -= dt;
            if (_ping <= 0f)
            {
                _ping = PingEvery;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 13, F = PingLasts, S = string.Join(",", Actors.Where(a => a.Alive && a != _beast).Select(a => a.Id.ToString()).ToArray()) });
            }
            _think -= dt;
            if (_think > 0f) return;
            _think = 0.4f;
            Vector3? danger = Hunter != null ? Hunter.transform.position : _beast != null && _beast.Alive ? _beast.Body : (Vector3?)null;
            foreach (var b in Bots)
            {
                // It's as dark for them as it is for you.
                b.Threat = danger.HasValue && (danger.Value - b.transform.position).sqrMagnitude < (_beast != null ? 25f : 100f) ? danger : null;
                if (b.Goal.HasValue && (b.Goal.Value - b.transform.position).sqrMagnitude >= 4f && Rng.Next(60) != 0) continue;
                bool fuse = _beast != null && _fuses.Count > 0 && Rng.Next(4) == 0;
                b.Goal = fuse ? _fuses[Rng.Next(_fuses.Count)].transform.position : Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)];
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (_beast != null)
            {
                if (by == _beast) { Scare(target, _kind); _beast.Quest(QuestKind.CatchMonkeys); }
                if (!Actors.Any(a => a != _beast && a.Alive)) Finish($"IT WAS {_beast.Name}! Nobody got away.", a => a == _beast, 60, 10 + _got * 4);
            }
            else if (!People.Any(p => p.Alive)) Finish($"IT GOT EVERYONE. {_got} of {_need} fuses found.", null, 0, 10 + _got * 4);
        }

        protected override void OnLeave(Actor a)
        {
            _votes.Forget(a.Id.ToString());
            if (a == _beast) Finish($"IT WAS {a.Name}, and they ran away!", x => true, 15);
        }

        protected override void TimeUp() => Finish(_beast != null ? $"OUT OF TIME. IT WAS {_beast.Name}!" : "OUT OF TIME. The lights never came back.", _beast != null ? (System.Predicate<Actor>)(a => a == _beast) : null, _beast != null ? 50 : 0, 10 + _got * 4);
    }
}
