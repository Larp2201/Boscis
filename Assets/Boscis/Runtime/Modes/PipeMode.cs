using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// PIPE DREAMS. It follows you, and it hides from you: footsteps that stop just after yours, a hand round a corner in the corner of your eye.
    /// Then it says HIDE. You hear it running, and you'd better be in a room with the door locked. Up to three minutes; the settings board says how long.
    /// </summary>
    public class PipeMode : PartyMode
    {
        protected override int Fill => 3;
        protected override float Length => G.Voted(LobbyRules.OneMinute) ? 60f : G.Voted(LobbyRules.TwoMinutes) ? 120f : 180f;
        protected override bool JoinMidRound => false;

        /// <summary>What it knows about one of you: where you've been, and whether it's walking there now.</summary>
        sealed class Shadow
        {
            public readonly List<Vector3> Trail = new List<Vector3>();
            public float Walk, Pause = 4f, Step, Still, Hand = 7f;
            public int At;
        }

        const float Warning = 8.5f, Hunt = 13f;
        readonly Dictionary<int, Shadow> _shadows = new Dictionary<int, Shadow>();
        readonly Dictionary<int, int> _spot = new Dictionary<int, int>();
        PipesMap _map;
        MonsterBot _it;
        float _calm, _run, _bang, _stomp, _tell;
        int _times;

        protected override void Setup()
        {
            _map = (PipesMap)Map;
            _calm = Random.Range(17f, 24f);
            Info.Goal = "Don't look back";
            foreach (var a in Actors) a.Give(WeaponId.None, true);
        }

        protected override void Tick(float dt)
        {
            Falling();
            _tell -= dt;
            if (_tell <= 0f)
            {
                // Somebody might have missed a door.
                _tell = 8f;
                foreach (var d in _map.Doors) if (d.State != DoorState.Open) PipeDoor.Ask(d.Id, d.State);
            }
            if (_it == null) { Calm(dt); return; }
            Hunting(dt);
        }

        // ---------------------------------------------------------------- behind you

        void Calm(float dt)
        {
            foreach (var a in People) if (a.Alive) Follow(a, dt);
            if (Now(dt, 1.4f))
                foreach (var b in Bots)
                {
                    // They stay close to somebody. Would you walk around here alone?
                    var with = People.FirstOrDefault(p => p.Alive);
                    b.Goal = with != null && Random.value < 0.7f ? Round(with.Feet, 5f) : (Vector3?)null;
                }
            _calm -= dt;
            if (_calm > 0f || Info.Time < Hunt + 2f) return;
            Hide();
        }

        void Follow(Actor a, float dt)
        {
            Shadow s;
            if (!_shadows.TryGetValue(a.Id, out s)) _shadows[a.Id] = s = new Shadow { Pause = Random.Range(3f, 7f), Hand = Random.Range(6f, 11f) };
            Vector3 feet = a.Feet;
            var t = s.Trail;
            if (t.Count > 0 && (t[t.Count - 1] - feet).sqrMagnitude > 100f) t.Clear(); // went round the back of the map
            if (t.Count == 0 || (t[t.Count - 1] - feet).sqrMagnitude > 0.5f) { t.Add(feet); s.Still = 0f; } else s.Still += dt;
            if (t.Count > 60) { t.RemoveAt(0); s.At--; }
            Feet_(a, s, dt);
            Fingers_(a, s, dt);
        }

        /// <summary>It walks where you walked, a few metres back. It stops when you stop, only a bit later.</summary>
        void Feet_(Actor a, Shadow s, float dt)
        {
            if (s.Walk <= 0f)
            {
                s.Pause -= dt;
                if (s.Pause > 0f || s.Trail.Count < 9) return;
                s.Walk = Random.Range(4f, 8f);
                s.At = Mathf.Max(0, s.Trail.Count - Random.Range(9, 13));
            }
            s.Walk -= dt;
            Vector3 at = s.Trail[Mathf.Clamp(s.At, 0, s.Trail.Count - 1)], to = at + Vector3.up * 0.8f - a.Head;
            // You looked round. Nothing there.
            if (Vector3.Dot(a.Forward, to.normalized) > 0.35f || s.Still > 1.15f || s.At >= s.Trail.Count - 4) { s.Walk = 0f; s.Pause = Random.Range(3f, 9f); return; }
            s.Step -= dt;
            if (s.Step > 0f) return;
            s.Step = 0.43f;
            s.At++;
            Heard++;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 53, P = Num.N(at + Vector3.up * 0.1f), F = 0.75f });
        }

        /// <summary>For the playtest: how many steps, how many hands.</summary>
        public static int Heard, Hands, Hunts;

        /// <summary>A hand round a corner: near the edge of what you see, never in the middle.</summary>
        void Fingers_(Actor a, Shadow s, float dt)
        {
            s.Hand -= dt;
            if (s.Hand > 0f) return;
            s.Hand = 0.6f; // nothing good here? Look again soon
            Vector3 eye = a.Head, look = a.Forward;
            look.y = 0f;
            look.Normalize();
            var good = new List<PipesMap.Corner>();
            foreach (var c in _map.Corners)
            {
                Vector3 to = c.At - eye;
                to.y = 0f;
                float far = to.magnitude;
                if (far < 2.2f || far > 9f) continue;
                float side = Vector3.Angle(look, to);
                if (side < 27f || side > 62f || Vector3.Dot(to, c.Seen) > -0.35f * far) continue; // you have to see the side its fingers are on
                Vector3 there = c.At + Vector3.up * 1.35f + c.Seen * 0.12f - c.From * 0.12f;
                if (Physics.Linecast(eye, there, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                good.Add(c);
            }
            if (good.Count == 0) return;
            s.Hand = Random.Range(8f, 17f);
            var pick = good[Rng.Next(good.Count)];
            Hands++;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 54, P = Num.N(pick.At + Vector3.up * Random.Range(1.15f, 1.75f)), Q = Num.N(pick.Seen), S = Num.S(pick.From.x) + " " + Num.S(pick.From.z), F = Random.Range(4f, 7f) });
        }

        // ---------------------------------------------------------------- HIDE

        public void DevHide() { if (Playing && _it == null) Hide(); }

        void Hide()
        {
            _times++;
            Hunts++;
            _run = 0f;
            Info.Goal = "HIDE";
            All("HIDE", 3f);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 55, P = Num.N(Vector3.zero), F = Warning });
            // It starts far away from everybody.
            Vector3 at = Map.MonsterSpawns[0];
            float best = -1f;
            foreach (var p in Map.RunnerSpawns.Concat(Map.MonsterSpawns))
            {
                float d = 999f;
                foreach (var a in Actors) if (a.Alive) d = Mathf.Min(d, (_map.Nearest(p, a.Body) - p).magnitude);
                if (d > best) { best = d; at = p; }
            }
            _it = SpawnMonster(Core.Monsters.DefaultFor(World.Map, Rng), at, (m, a) => { if (!Playing || !a.Alive || _map.Safe(a.Body)) return; Scare(a, m.Kind); Maul(m, a); });
            _it.Undying = true;
            _it.Frozen = true;
            _it.Cares = a => !_map.Safe(a.Body);
            foreach (var s in _shadows.Values) { s.Trail.Clear(); s.Walk = 0f; }
            Rooms();
            Dirty();
        }

        /// <summary>Every bot runs for a room of its own.</summary>
        void Rooms()
        {
            _spot.Clear();
            var taken = new HashSet<int>();
            foreach (var b in Bots)
            {
                PipesMap.Leaf? to = null;
                float best = float.MaxValue;
                foreach (var l in _map.Leaves)
                {
                    float d = (l.At - b.transform.position).sqrMagnitude;
                    if (d >= best || taken.Contains(l.Id) || _map.DoorOf(l.Id, l.At).State == DoorState.Locked) continue;
                    best = d; to = l;
                }
                if (!to.HasValue) continue;
                taken.Add(to.Value.Id);
                _spot[b.Actor.Id] = to.Value.Id;
                b.Goal = to.Value.At + to.Value.In * 2f;
                b.SpeedScale = 1.35f;
            }
        }

        void Hunting(float dt)
        {
            _run += dt;
            _stomp -= dt;
            // The running, from far away and closer all the time.
            if (_run > 1.6f && _it.Frozen) { _it.Frozen = false; }
            _it.Pace = _run < Warning ? 1.15f : 1.35f;
            if (_run > 1.6f && _stomp <= 0f)
            {
                _stomp = 0.24f;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 53, P = Num.N(_it.transform.position), F = 2.2f });
            }
            foreach (var b in Bots)
            {
                int id;
                if (!b.Actor.Alive || !_spot.TryGetValue(b.Actor.Id, out id) || _map.PlaceAt(b.transform.position) != id) continue;
                var d = _map.DoorOf(id, b.transform.position);
                if (d.State != DoorState.Locked && Vector3.Dot(b.transform.position - d.Middle, d.In) > 0.9f) PipeDoor.Ask(id, DoorState.Locked);
            }
            // Everybody's locked in? Then it goes from door to door, and you hear which one it's at.
            var hidden = Actors.Where(a => a.Alive && _map.Safe(a.Body)).ToList();
            if (hidden.Count > 0 && _it.Prey == null)
            {
                var who = hidden[(int)(_run / 5f) % hidden.Count];
                var d = _map.DoorOf(_map.PlaceAt(who.Body), _map.Nearest(_it.transform.position, who.Body));
                Vector3 front = d.Middle - d.In * 0.95f;
                front.y = 0f;
                _it.Route = new[] { front };
                _bang -= dt;
                if (_bang <= 0f && (_it.transform.position - front).sqrMagnitude < 2.6f) { _bang = Random.Range(0.7f, 1.6f); PipeDoor.Ask(d.Id, DoorState.Shake); }
            }
            if (_run < Warning + Hunt && Info.Time > 0.5f) return;
            // As sudden as it came.
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 55, P = Num.N(_it.transform.position), F = 0.7f });
            Remove(_it);
            _it = null;
            foreach (var b in Bots) { b.SpeedScale = 1f; b.Goal = null; }
            foreach (var pair in _spot) PipeDoor.Ask(pair.Value, DoorState.Open);
            foreach (var p in People) if (p.Alive) { p.Score++; p.Reward(8); }
            _calm = Random.Range(14f, 26f) - Mathf.Min(8f, _times * 2f);
            Info.Goal = "It's gone. Isn't it?";
            Dirty();
        }

        protected override void OnKill(Actor by, Actor target)
        {
            if (People.All(p => !p.Alive)) Finish("IT FOUND YOU", null);
        }

        protected override void TimeUp()
        {
            foreach (var p in People) if (p.Alive) p.Quest(QuestKind.SurviveMonster);
            Finish("YOU GOT OUT", a => a.Alive, 50);
        }
    }
}
