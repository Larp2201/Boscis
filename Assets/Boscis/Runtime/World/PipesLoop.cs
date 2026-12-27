using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>Pipe Dreams, the part that moves: the doors, and that it never ends.</summary>
    public partial class PipesMap
    {
        readonly Dictionary<int, List<PipeDoor>> _doors = new Dictionary<int, List<PipeDoor>>();

        protected override void AfterBuild()
        {
            base.AfterBuild();
            foreach (var l in Leaves)
            {
                List<PipeDoor> all;
                if (!_doors.TryGetValue(l.Id, out all)) _doors[l.Id] = all = new List<PipeDoor>();
                all.Add(PipeDoor.Hang(Dynamic, l));
            }
        }

        /// <summary>Which hiding place is this, or -1 when you're out in a corridor.</summary>
        public int PlaceAt(Vector3 p)
        {
            foreach (var r in _places) if (p.x > r.X0 && p.x < r.X1 && p.z > r.Z0 && p.z < r.Z1) return r.Id;
            return -1;
        }

        public PipeDoor DoorOf(int place, Vector3 near)
        {
            List<PipeDoor> all;
            if (!_doors.TryGetValue(place, out all)) return null;
            PipeDoor best = null;
            foreach (var d in all) if (best == null || (d.Middle - near).sqrMagnitude < (best.Middle - near).sqrMagnitude) best = d;
            return best;
        }

        /// <summary>In a room with the door locked.</summary>
        public bool Safe(Vector3 p) { int at = PlaceAt(p); if (at < 0) return false; var d = DoorOf(at, p); return d != null && d.State == DoorState.Locked; }

        /// <summary>Every copy of a door does the same thing.</summary>
        public void SetDoor(int id, int state) { List<PipeDoor> all; if (_doors.TryGetValue(id, out all)) foreach (var d in all) d.Set(state); }
        public IEnumerable<PipeDoor> Doors { get { foreach (var l in _doors.Values) yield return l[0]; } }

        /// <summary>The same place, but the one that's nearest to where you are: it goes round.</summary>
        public override Vector3 Nearest(Vector3 from, Vector3 to)
        {
            for (int k = 0; k < 3; k += 2)
            {
                float d = to[k] - from[k];
                if (d > Turn_ * 0.5f && to[k] - Turn_ > -End + 1f) to[k] -= Turn_;
                else if (d < -Turn_ * 0.5f && to[k] + Turn_ < End - 1f) to[k] += Turn_;
            }
            return to;
        }

        static Vector3 Round_(Vector3 p) => V(p.x > Edge ? -Turn_ : p.x < -Edge ? Turn_ : 0f, 0, p.z > Edge ? -Turn_ : p.z < -Edge ? Turn_ : 0f);

        void Update()
        {
            var g = Game.Instance;
            if (g == null || g.Map != this || g.Player == null) return;
            Vector3 d = Round_(g.Player.HeadPosition);
            if (d != Vector3.zero) g.Player.Shift(p => p + d, 0f);
            if (!g.IsHost) return;
            foreach (var t in NetThing.All.Values)
            {
                if (t == null) continue;
                var agent = t.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent == null || !agent.enabled) continue;
                Vector3 by = Round_(t.transform.position);
                if (by == Vector3.zero) continue;
                Vector3 goal = agent.hasPath ? agent.destination : t.transform.position;
                agent.Warp(t.transform.position + by);
                agent.SetDestination(goal + by);
            }
            // Nobody without hands stays outside: they push a door open. Unless it's locked.
            _look -= Time.deltaTime;
            if (_look > 0f) return;
            _look = 0.25f;
            foreach (var door in Doors)
            {
                if (door.State == DoorState.Open) continue;
                foreach (var t in NetThing.All.Values)
                {
                    if (t == null || t.GetComponent<UnityEngine.AI.NavMeshAgent>() == null) continue;
                    var here = DoorOf(door.Id, t.transform.position);
                    if ((here.Middle - t.Centre).sqrMagnitude > 1.7f) continue;
                    here.Tried += 0.25f;
                    bool hides = g.Mode is PipeMode;
                    if (door.State == DoorState.Shut ? here.Tried > 0.5f : !hides && here.Tried > 5f) { PipeDoor.Ask(door.Id, DoorState.Open); here.Tried = 0f; break; }
                }
            }
        }

        float _look;
    }
}
