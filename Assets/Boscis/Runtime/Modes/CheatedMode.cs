using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// YOU CHEATED: a red hallway without an end, and every monster there is behind you. Run. Whoever they catch is out; how far you got is your score.
    /// Only a map and a mode like any other: nobody is ever sent here for using mods.
    /// </summary>
    public class CheatedMode : PartyMode
    {
        protected override int Fill => 5;
        protected override float Length => 240f;
        protected override bool JoinMidRound => false;

        static readonly MonsterKind[] Horde =
        {
            MonsterKind.Brute, MonsterKind.Bacteria, MonsterKind.Crawler, MonsterKind.Hollow, MonsterKind.Partygoer, MonsterKind.Gnash, MonsterKind.Wyrm, MonsterKind.Longneck,
            MonsterKind.Clown, MonsterKind.Stitches, MonsterKind.Lurch, MonsterKind.Wendigo, MonsterKind.Krampus, MonsterKind.Wilt, MonsterKind.Conductor, MonsterKind.Diver, MonsterKind.Mimic, MonsterKind.Shard, MonsterKind.Cinder,
        };
        const int Most = 9;
        readonly Dictionary<int, float> _at = new Dictionary<int, float>(), _run = new Dictionary<int, float>();
        readonly Dictionary<MonsterBot, float> _own = new Dictionary<MonsterBot, float>();
        List<MonsterKind> _bag;
        float _clock, _door = 38f;

        protected override void Setup()
        {
            Info.Goal = "RUN";
            _bag = Horde.OrderBy(_ => Rng.Next()).ToList();
            foreach (var a in Actors) { a.Give(WeaponId.None, true); _at[a.Id] = CheatedMap.Metres(a.Body); _run[a.Id] = 0f; }
            foreach (var a in People) a.Hud("YOU CHEATED", 3f);
            for (int i = 0; i < 6; i++) Add(Map.MonsterSpawns[i % Map.MonsterSpawns.Count]).Frozen = true;
        }

        MonsterBot Add(Vector3 at)
        {
            var kind = _bag[0];
            _bag.RemoveAt(0);
            var m = SpawnMonster(kind, at, (x, a) => { if (!Playing || !a.Alive) return; Scare(a, x.Kind); Maul(x, a); });
            m.Undying = true;
            // Each of them a bit faster or slower than the next, or they'd run on top of each other.
            _own[m] = Random.Range(0.93f, 1.07f);
            return m;
        }

        protected override void OnStart()
        {
            foreach (var m in Monsters) m.Frozen = false;
            foreach (var a in People) a.Hud("RUN", 1.5f);
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(Monsters[0].transform.position) });
        }

        /// <summary>How many metres of hallway from a to b, the short way round (minus = the other way).</summary>
        static float Way(float a, float b) => Mathf.Repeat(b - a + CheatedMap.Round_ * 0.5f, CheatedMap.Round_) - CheatedMap.Round_ * 0.5f;

        protected override void Tick(float dt)
        {
            Falling();
            _clock += dt;
            _door -= dt;
            foreach (var a in Actors)
            {
                if (!a.Alive || !_at.ContainsKey(a.Id)) continue;
                float now = CheatedMap.Metres(a.Body), step = Way(_at[a.Id], now);
                _at[a.Id] = now;
                if (Mathf.Abs(step) < 12f) _run[a.Id] += step; // more than that: somebody was put somewhere else
                a.Score = Mathf.Max(a.Score, Mathf.RoundToInt(_run[a.Id]));
            }
            // They get faster all the time. Far behind they hurry, so nobody ever really gets away.
            float last = float.MaxValue;
            foreach (var a in Actors) if (a.Alive && _run.ContainsKey(a.Id)) last = Mathf.Min(last, _run[a.Id]);
            float pack = 3.5f + 0.011f * _clock;
            foreach (var m in Monsters)
            {
                if (m == null || m.Dead) continue;
                float near = float.MaxValue, at = CheatedMap.Metres(m.transform.position);
                foreach (var a in Actors) if (a.Alive && _at.ContainsKey(a.Id)) near = Mathf.Min(near, Mathf.Abs(Way(at, _at[a.Id])));
                float want = pack * (near > 45f ? 2.6f : near > 24f ? 1.55f : near > 12f ? 1.15f : 1f) * _own[m];
                m.Pace = want / (Core.Monsters.Get(m.Kind).Speed * 1.2f);
            }
            if (_door <= 0f) Burst();
            if (!Now(dt)) return;
            foreach (var b in Bots)
            {
                if (!b.Actor.Alive || !_at.ContainsKey(b.Actor.Id)) continue;
                b.Threat = null; // it would run any way at all: there's only one way here
                b.Goal = CheatedMap.Along(_at[b.Actor.Id] + 15f) + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * 0.8f;
                b.SpeedScale = 1.16f + 0.0022f * _clock + (b.Actor.Id % 5) * 0.03f;
            }
        }

        /// <summary>One of the doors in front of you turns out not to be locked.</summary>
        void Burst()
        {
            _door = Random.Range(24f, 38f);
            if (_bag.Count == 0 || Monsters.Count >= Most) return;
            Actor first = Actors.Where(a => a.Alive && _run.ContainsKey(a.Id)).OrderByDescending(a => _run[a.Id]).FirstOrDefault();
            if (first == null) return;
            Vector3 at = CheatedMap.Along(_at[first.Id] + 34f);
            var m = Add(at + (Quaternion.Euler(0, 90f, 0) * (CheatedMap.Along(_at[first.Id] + 35f) - at).normalized) * 1.7f);
            // It takes a moment to see you: that's your chance to get past it.
            m.Rest(2.2f);
            _own[m] = 0.9f;
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 9, P = Num.N(at) });
            Dirty();
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (target is LocalActor || !target.IsBot) target.Hud($"{target.Score} METRES", 3f);
            if (People.Any(a => a.Alive)) { if (AliveCount == 1) foreach (var a in People) if (a.Alive) a.Hud("ONLY YOU LEFT", 2f); return; }
            if (AliveCount > 0 && People.Any()) { StartCoroutine(Later(5f, () => { if (Playing) End(); })); return; }
            End();
        }

        void End()
        {
            var best = First;
            Finish($"{best.Name}: {best.Score} METRES", a => a == best, 45, 15);
        }

        protected override void TimeUp()
        {
            foreach (var p in People) if (p.Alive) p.Quest(QuestKind.SurviveMonster);
            Finish($"{AliveCount} GOT AWAY WITH IT", a => a.Alive, 90, 20);
        }
    }
}
