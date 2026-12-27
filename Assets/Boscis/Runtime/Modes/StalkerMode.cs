using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What bots do in Pipe Dreams when it says HIDE.</summary>
    public static class PipeBots
    {
        /// <summary>Every one of them runs for a room of its own.</summary>
        public static void Run(PipesMap map, IEnumerable<RunnerBot> bots, Dictionary<int, int> spot)
        {
            spot.Clear();
            var taken = new HashSet<int>();
            foreach (var b in bots)
            {
                PipesMap.Leaf? to = null;
                float best = float.MaxValue;
                foreach (var l in map.Leaves)
                {
                    float d = (l.At - b.transform.position).sqrMagnitude;
                    if (d >= best || taken.Contains(l.Id) || map.DoorOf(l.Id, l.At).State == DoorState.Locked) continue;
                    best = d; to = l;
                }
                if (!to.HasValue) continue;
                taken.Add(to.Value.Id);
                spot[b.Actor.Id] = to.Value.Id;
                b.Goal = to.Value.At + to.Value.In * 2f;
                b.SpeedScale = 1.35f;
            }
        }

        /// <summary>Whoever is in turns the wheel.</summary>
        public static void Lock(PipesMap map, IEnumerable<RunnerBot> bots, Dictionary<int, int> spot)
        {
            foreach (var b in bots)
            {
                int id;
                if (!b.Actor.Alive || !spot.TryGetValue(b.Actor.Id, out id) || map.PlaceAt(b.transform.position) != id) continue;
                var d = map.DoorOf(id, b.transform.position);
                if (d.State != DoorState.Locked && Vector3.Dot(b.transform.position - d.Middle, d.In) > 0.9f) PipeDoor.Ask(id, DoorState.Locked);
            }
        }

        public static void Out(IEnumerable<RunnerBot> bots, Dictionary<int, int> spot)
        {
            foreach (var b in bots) { b.SpeedScale = 1f; b.Goal = null; }
            foreach (var pair in spot) PipeDoor.Ask(pair.Value, DoorState.Open);
            spot.Clear();
        }
    }

    /// <summary>
    /// Be the Monster in the pipes: there you're the Stalker, whatever you picked. Follow them without being seen: the closer you are, the hungrier you get.
    /// Somebody looks at you? Get round a corner. Full? The ability button says HIDE to everybody, and for a while you're fast and you can take them.
    /// </summary>
    public class StalkerMode : BeMonsterMode
    {
        protected override int Fill => 5;
        protected override float Length => G.Voted(LobbyRules.OneMinute) ? 60f : G.Voted(LobbyRules.TwoMinutes) ? 120f : 180f;
        const float Warning = 4f, Hunt = 26f, Bust = 10f;
        /// <summary>0 to 1: how much it wants it. Under 0: it isn't hunting.</summary>
        float _hunger, _hunt = -1f, _seen, _steps, _bang, _at;
        PipeDoor _door;
        readonly Dictionary<int, Vector3> _walked = new Dictionary<int, Vector3>();
        readonly Dictionary<int, float> _fidget = new Dictionary<int, float>();
        int _said;
        bool _slow;
        Vector3 _was;
        PipesMap _map;
        readonly Dictionary<int, int> _spot = new Dictionary<int, int>();
        public float Hunger => _hunger;
        public bool Hunts => _hunt >= Warning;

        protected override void Setup()
        {
            _map = (PipesMap)Map;
            base.Setup();
            Info.Goal = "Don't look back";
            foreach (var a in People) a.Hud(a == _hunter ? "You are THE STALKER\nFollow them. Don't let them see you.\nWhen you're hungry: ability button" : "When he comes dont make a sound", 7f);
            _hunter.Eyes(Sonar.Snow);
        }

        protected override void Think()
        {
            if (_hunter == null || _hunter.Gone) return;
            foreach (var b in Bots)
            {
                bool sees = _hunt < 0f && Spots(b.Actor);
                b.Threat = _hunt >= 0f && !_map.Safe(b.transform.position) && !_spot.ContainsKey(b.Actor.Id) || sees ? _hunter.Body : (Vector3?)null;
                if (_hunt >= 0f || b.Goal.HasValue && Random.value > 0.2f) continue;
                var with = Actors.FirstOrDefault(p => p.Alive && p != _hunter && p != b.Actor);
                b.Goal = with != null && Random.value < 0.6f ? Round(with.Feet, 6f) : (Vector3?)null;
            }
        }

        bool Spots(Actor a)
        {
            Vector3 d = _hunter.Body - a.Head;
            return a.Alive && a != _hunter && d.magnitude < 15f && Vector3.Dot(a.Forward, d.normalized) > (a.IsBot ? 0.8f : 0.72f) && !Physics.Linecast(a.Head, _hunter.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        protected override void Tick(float dt)
        {
            if (_hunter == null || _hunter.Gone) { Finish("The monster ran away!", a => true, 15); return; }
            Steps(dt);
            if (_hunt >= 0f) { Hunting(dt); return; }
            float near = float.MaxValue;
            bool seen = false;
            foreach (var a in Actors)
            {
                if (a == _hunter || !a.Alive) continue;
                near = Mathf.Min(near, (_map.Nearest(_hunter.Body, a.Body) - _hunter.Body).magnitude);
                seen |= Spots(a);
            }
            _seen = seen ? _seen + dt : Mathf.Max(0f, _seen - dt * 2f);
            if (seen)
            {
                _hunger = Mathf.Max(0f, _hunger - dt * 0.22f);
                if (_seen > 0.25f && _seen - dt <= 0.25f) _hunter.Hud("THEY SEE YOU. HIDE", 1f);
            }
            else if (near < 13f) _hunger = Mathf.Min(1f, _hunger + dt * Mathf.Lerp(0.11f, 0.028f, Mathf.InverseLerp(3f, 13f, near)));
            if (seen != _slow) { _slow = seen; _hunter.Speed(PaceOf(_kind) * (seen ? 0.62f : 0.85f)); }
            int quarter = (int)(_hunger * 4f);
            if (quarter > _said) _hunter.Hud(quarter == 4 ? "HUNGRY\nAbility button: HUNT" : quarter * 25 + "%", quarter == 4 ? 2.5f : 1f);
            _said = quarter;
        }

        /// <summary>They hear you walk. Not where from, unless they listen.</summary>
        void Steps(float dt)
        {
            Vector3 feet = _hunter.Feet, go = feet - _was;
            go.y = 0f;
            _was = feet;
            if (go.magnitude > 3f) return; // round the back of the map
            _steps += go.magnitude;
            if (_steps < (Hunts ? 1.15f : 0.95f)) return;
            _steps = 0f;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 53, P = Num.N(feet + Vector3.up * 0.1f), F = Hunts ? 2.2f : 0.7f });
        }

        void Hunting(float dt)
        {
            bool before = Hunts;
            _hunt += dt;
            if (Hunts && !before) { _hunter.Eyes(Sonar.Hunt); _hunter.Speed(PaceOf(_kind) * 1.45f); _hunter.Hud("TAKE THEM", 1.2f); }
            PipeBots.Lock(_map, Bots, _spot);
            Listen(dt);
            if (Hunts) Break(dt);
            // Never called off with the door halfway in.
            if (_hunt < Warning + Hunt || _at > 0f && _hunt < Warning + Hunt + Bust) return;
            _hunt = -1f;
            _hunger = 0f;
            _said = 0;
            _slow = false;
            _hunter.Speed(PaceOf(_kind) * 0.85f);
            _hunter.Hud("You had your chance. Back into the dark", 2f);
            _hunter.Eyes(Sonar.Snow);
            _at = 0f; _door = null;
            PipeBots.Out(Bots, _spot);
            Info.Goal = "It's gone. Isn't it?";
            foreach (var p in People) if (p.Alive && p != _hunter) { p.Score++; p.Reward(8); }
            Dirty();
        }

        /// <summary>Stay at a locked door: it shakes, and after ten seconds it gives way.</summary>
        void Break(float dt)
        {
            PipeDoor near = null;
            foreach (var d in _map.Doors)
                if (d.State == DoorState.Locked && (_map.Nearest(d.Middle, _hunter.Body) - d.Middle).sqrMagnitude < 2.6f) { near = d; break; }
            if (near == null || near != _door) { if (near != null || (_at -= dt * 2f) <= 0f) { _door = near; _at = 0f; } if (near == null) return; }
            float was = _at;
            _at += dt;
            _bang -= dt;
            if (_bang <= 0f)
            {
                _bang = Mathf.Lerp(1.3f, 0.55f, _at / Bust);
                PipeDoor.Ask(near.Id, DoorState.Shake);
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 57, B = -1, P = Num.N(near.Middle), F = 1.3f });
            }
            if (Mathf.CeilToInt(Bust - _at) != Mathf.CeilToInt(Bust - was) && _at < Bust) _hunter.Hud(Mathf.CeilToInt(Bust - _at).ToString(), 0.9f);
            if (_at < Bust) return;
            _at = 0f; _door = null;
            foreach (var k in _spot.Where(p => p.Value == near.Id).Select(p => p.Key).ToList()) _spot.Remove(k); // run!
            PipeDoor.Ask(near.Id, DoorState.Burst);
        }

        /// <summary>Bots aren't as quiet as they think: they run, and in a room one of them always touches something.</summary>
        void Listen(float dt)
        {
            foreach (var b in Bots)
            {
                if (!b.Actor.Alive || b.Actor == _hunter) continue;
                Vector3 was, at = b.Actor.Feet;
                if (!_walked.TryGetValue(b.Actor.Id, out was) || (was - at).sqrMagnitude > 16f) { _walked[b.Actor.Id] = at; continue; }
                float wait;
                if (!_fidget.TryGetValue(b.Actor.Id, out wait)) wait = Random.Range(3f, 7f);
                wait -= dt;
                bool step = (was - at).sqrMagnitude > 1.7f, tap = wait <= 0f;
                if (tap) wait = Random.Range(4f, 9f);
                _fidget[b.Actor.Id] = wait;
                if (!step && !tap) continue;
                _walked[b.Actor.Id] = at;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 57, B = b.Actor.Id, P = Num.N(at + Vector3.up * (tap ? 0.8f : 0.1f)), F = tap ? 1f : 0.75f });
                if (tap && Hunts && (_map.Nearest(at, _hunter.Body) - at).sqrMagnitude < 100f) G.Emit(new NetAct { Kind = ActKind.Fx, A = 60, P = Num.N(at) });
            }
        }

        public override void Request(Actor who, NetAct a)
        {
            if (a.Kind != ActKind.Perk || who != _hunter || !Playing || _hunt >= 0f) return;
            if (_hunger < 1f) { who.Hud(Mathf.FloorToInt(_hunger * 100f) + "%\nGet close. Don't be seen", 1.2f); return; }
            Go();
        }

        /// <summary>Also for the playtest (DevHide).</summary>
        public void Go()
        {
            if (!Playing || _hunt >= 0f) return;
            _hunt = 0f;
            Info.Goal = "HIDE";
            foreach (var p in People) if (p != _hunter) p.Hud("HIDE", 3f);
            _hunter.Hud("You can't see. Listen", 2.5f);
            _hunter.Eyes(Sonar.Dusk, Warning);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 59, P = Num.N(_hunter.Head) });
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 55, P = Num.N(Vector3.zero), F = Warning });
            PipeBots.Run(_map, Bots, _spot);
            Dirty();
        }

        /// <summary>It only takes people while it hunts.</summary>
        public override void Seize(Actor by, Actor target, bool left, Vector3 at)
        {
            if (by == _hunter && !Hunts) { by.Hud("Not yet. They mustn't even know you're there", 1.2f); return; }
            if (by == _hunter && target != null && _map.Safe(target.Body)) return; // not through a locked door
            base.Seize(by, target, left, at);
        }
    }
}
