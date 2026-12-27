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
        const float Warning = 4f, Hunt = 17f;
        /// <summary>0 to 1: how much it wants it. Under 0: it isn't hunting.</summary>
        float _hunger, _hunt = -1f, _seen, _steps, _bang;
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
            foreach (var a in People) a.Hud(a == _hunter ? "You are THE STALKER\nFollow them. Don't let them see you.\nWhen you're hungry: ability button" : "Something is following you\nWhen it says HIDE: into a room, turn the wheel", 6f);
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
            if (Hunts && !before) { _hunter.Speed(PaceOf(_kind) * 1.45f); _hunter.Hud("TAKE THEM", 1.2f); }
            PipeBots.Lock(_map, Bots, _spot);
            // Standing at a locked door: it shakes.
            _bang -= dt;
            if (Hunts && _bang <= 0f)
                foreach (var d in _map.Doors)
                    if (d.State == DoorState.Locked && (_map.Nearest(d.Middle, _hunter.Body) - d.Middle).sqrMagnitude < 2.4f) { _bang = 1.1f; PipeDoor.Ask(d.Id, DoorState.Shake); break; }
            if (_hunt < Warning + Hunt) return;
            _hunt = -1f;
            _hunger = 0f;
            _said = 0;
            _slow = false;
            _hunter.Speed(PaceOf(_kind) * 0.85f);
            _hunter.Hud("You had your chance. Back into the dark", 2f);
            PipeBots.Out(Bots, _spot);
            Info.Goal = "It's gone. Isn't it?";
            foreach (var p in People) if (p.Alive && p != _hunter) { p.Score++; p.Reward(8); }
            Dirty();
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
            _hunter.Hud("Wait... let them run", 2f);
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
