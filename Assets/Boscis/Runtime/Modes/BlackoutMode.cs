using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Blackout: the power's out, it's pitch dark and something is in here with you. Find all the fuses to get the lights back on.
    /// Your flashlight helps you see, and helps it see you.
    /// </summary>
    public class BlackoutMode : ModeController
    {
        protected override bool JoinMidRound => false;
        protected override int Fill => 5;
        protected override float CountdownTime => 8f;
        protected override float Length => 270f;
        readonly List<NetThing> _fuses = new List<NetThing>();
        int _need, _got;
        float _think, _warn;
        /// <summary>The one that's hunting right now: when it dies, another one comes.</summary>
        MonsterBot Hunter => Monsters.FirstOrDefault(m => m != null && !m.Dead);

        protected override void Setup()
        {
            var kind = Core.Monsters.ForBlackout(Rng);
            var first = SpawnMonster(kind, Map.MonsterSpawns[Rng.Next(Map.MonsterSpawns.Count)], (m, a) => { if (!Playing) return; Scare(a, m.Kind); Kill(null, a); }, knowsAll: false);
            first.Frozen = true;
            first.Undying = true;
            first.SeesTorches = true;
            var spots = Shuffled(Map.ItemSpots.Count >= 4 ? Map.ItemSpots : Map.ItemSpots.Concat(Map.RunnerSpawns));
            _need = Mathf.Min(spots.Count, 4 + People.Count() / 2);
            for (int i = 0; i < _need; i++)
            {
                var go = StoryItem.Model(StoryItem.Fuse);
                go.transform.position = spots[i] + Vector3.up * 0.35f;
                go.transform.SetParent(GameMap.Loose, true);
                _fuses.Add(NetThing.Host(go, NetThing.Item, StoryItem.Fuse));
            }
            bool torches = (World.Rules & (byte)LobbyRules.Torches) != 0;
            foreach (var a in People)
            {
                a.Give(WeaponId.None, true);
                a.Hud($"BLACKOUT\nFind {_need} fuses to get the lights back.\n" + (torches ? "Flashlight: T (PC), LIGHT (phone), press the left stick (VR)" : "No flashlights this round. Good luck."), 7f);
            }
            Goal();
        }

        void Goal() { Info.Goal = $"Fuses: {_got}/{_need}"; Dirty(); }

        protected override void OnStart()
        {
            foreach (var m in Monsters) m.Frozen = false;
            if (Hunter != null) G.Emit(new NetAct { Kind = ActKind.Sound, A = 19, P = Num.N(Hunter.transform.position + Vector3.up) });
            foreach (var a in People) a.Hud("It's awake.", 1.8f);
        }

        protected override void Tick(float dt)
        {
            foreach (var a in Actors)
            {
                if (!a.Alive || a.IsBot) continue;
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
                    foreach (var x in People) if (x.Alive) x.Quest(QuestKind.SurviveMonster);
                    Finish("THE LIGHTS ARE BACK! Monkeys win.", x => x.Alive, 60, 15);
                    return;
                }
            }
            _think -= dt;
            if (_think > 0f) return;
            _think = 0.4f;
            var hunter = Hunter;
            foreach (var b in Bots)
            {
                bool near = hunter != null && (hunter.transform.position - b.transform.position).sqrMagnitude < 100f;
                b.Threat = near ? hunter.transform.position : (Vector3?)null;
                if (!b.Goal.HasValue || (b.Goal.Value - b.transform.position).sqrMagnitude < 9f || Rng.Next(60) == 0) b.Goal = Map.RunnerSpawns[Rng.Next(Map.RunnerSpawns.Count)];
            }
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (!target.IsBot) target.Hud("The dark got you.\nFloat around and watch.", 3f);
            if (!People.Any(p => p.Alive)) Finish($"IT GOT EVERYONE. {_got} of {_need} fuses found.", null, 0, 10 + _got * 4);
        }

        protected override void TimeUp() => Finish("OUT OF TIME. The lights never came back.", null, 0, 10 + _got * 4);
    }
}
