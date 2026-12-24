using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Town after dark: the roadmen come out. A few of them hang around in a group and walk from corner to corner, two more ride round
    /// the blocks on an e-bike and a scooter, on the left like it should be. Leave them alone and all you get is a comment. (Host only:
    /// they're ordinary bots that aren't part of the round.)
    /// </summary>
    public class Nightlife : MonoBehaviour
    {
        /// <summary>From this number on a bot is dressed like one of them.</summary>
        public const int Looks = 600;
        public static bool IsRoadman(int look) => look >= Looks && look < Looks + 100;

        /// <summary>Who's out there now.</summary>
        public static List<RunnerBot> Out => FindObjectsByType<RunnerBot>(FindObjectsSortMode.InstanceID).Where(b => b.Street).ToList();

        sealed class Rider { public RunnerBot Bot; public Car Bike; public Vector2Int From, To; public float Stuck, Trick, Off; }
        readonly List<RunnerBot> _gang = new List<RunnerBot>();
        readonly List<Rider> _riders = new List<Rider>();
        readonly System.Random _rng = new System.Random();
        Vector3[] _corners;
        System.Func<Vector2Int, Vector3> _cross;
        int _side;
        float _move, _talk, _check, _bored;
        Actor _mark;
        bool _out;
        static Game G => Game.Instance;

        /// <summary><paramref name="corners"/>: where they hang around. <paramref name="cross"/>: the crossroads, 0..side-1 both ways.</summary>
        public void Init(Vector3[] corners, System.Func<Vector2Int, Vector3> cross, int side) { _corners = corners; _cross = cross; _side = side; }

        /// <summary>Modes where strangers in the street don't get in the way of the game.</summary>
        static bool Welcome => G.Mode != null && !G.Mode.AtWar && (!G.Playing.HasValue || G.Playing == GameMode.Sandbox || G.Playing == GameMode.KingOfTheHill);

        void Update()
        {
            if (G == null || G.Map == null || !G.IsHost) return;
            var l = G.Map.Lights;
            bool night = l.Cycle && l.Night > 0.75f && Welcome;
            if (night && !_out) ComeOut();
            else if (!night && _out && l.Night < 0.3f) GoHome(!l.Cycle || !Welcome);
            if (!_out) return;
            Gang(Time.deltaTime);
            foreach (var r in _riders) Ride(r, Time.deltaTime);
        }

        void ComeOut()
        {
            _out = true;
            var at = _corners[_rng.Next(_corners.Length)];
            for (int i = 0; i < 3; i++) _gang.Add(One(at + Quaternion.Euler(0, i * 120f, 0) * Vector3.forward * 1.1f, i));
            for (int i = 0; i < 2; i++)
            {
                var from = new Vector2Int(_rng.Next(1, _side - 1), i == 0 ? 0 : _side - 1);
                var r = new Rider { From = from, To = from + new Vector2Int(0, i == 0 ? 1 : -1), Trick = 6f + i * 4f };
                Vector3 p = Lane(r, 0.3f);
                r.Bot = One(p + Vector3.up * 0.1f, 3 + i);
                var item = i == 0 ? SpawnItem.Ebike : SpawnItem.Escooter;
                var go = Props.Build(item, p + Vector3.up * 0.1f, Quaternion.LookRotation(_cross(r.To) - _cross(r.From)).eulerAngles.y);
                go.transform.SetParent(GameMap.Loose, true);
                NetThing.Host(go, NetThing.Prop, (byte)item).Body = go.GetComponent<Rigidbody>();
                r.Bike = go.GetComponent<Car>();
                _riders.Add(r);
            }
        }

        RunnerBot One(Vector3 at, int i)
        {
            var b = RunnerBot.Spawn(at, Looks + (_rng.Next(20) * 5 + i) % 100);
            b.Street = true;
            b.SpeedScale = 0.72f;
            return b;
        }

        /// <summary>Morning: they're gone as soon as nobody's looking.</summary>
        void GoHome(bool now)
        {
            bool left = false;
            foreach (var b in _gang.Concat(_riders.Select(r => r.Bot)).ToList())
            {
                if (b == null) continue;
                if (!now && G.People.Any(p => (p.Body - b.transform.position).sqrMagnitude < 18f * 18f)) { left = true; continue; }
                Destroy(b.gameObject);
            }
            foreach (var r in _riders) if (r.Bot == null && r.Bike != null) Destroy(r.Bike.gameObject);
            if (left) return;
            _gang.Clear();
            _riders.Clear();
            _out = false;
        }

        // ---------------------------------------------------------------- on foot

        void Gang(float dt)
        {
            _gang.RemoveAll(b => b == null);
            var up = _gang.Where(b => b.Actor.Alive && !b.Limp && !b.Raging).ToList();
            if (up.Count == 0) return;
            var boss = up[0];
            _move -= dt;
            _talk -= dt;
            _check -= dt;
            _bored -= dt;
            if (_check <= 0f)
            {
                _check = 0.4f;
                // Somebody walks past. They'll have a look at you, and maybe come along for a bit.
                var near = G.People.Where(p => p.Alive && !p.Unseen).OrderBy(p => (p.Body - boss.transform.position).sqrMagnitude).FirstOrDefault();
                bool close = near != null && (near.Body - boss.transform.position).sqrMagnitude < 49f;
                if (close && _mark == null && _bored <= 0f) { _mark = near; _move = Random.Range(8f, 14f); }
                if (_mark != null && (_mark.Gone || !_mark.Alive || (_mark.Body - boss.transform.position).sqrMagnitude > 14f * 14f || _move <= 0f)) { _mark = null; _bored = Random.Range(18f, 30f); _move = 0f; }
                for (int i = 0; i < up.Count; i++)
                {
                    bool there = _mark != null && (_mark.Body - up[i].transform.position).sqrMagnitude < 12f;
                    up[i].Watch = there ? _mark.Head : (Vector3?)null;
                    if (_mark != null) up[i].Goal = there ? up[i].transform.position : _mark.Feet + Quaternion.Euler(0, i * 70f - 70f, 0) * (boss.transform.position - _mark.Feet).normalized * 2.2f;
                    else if (i > 0) up[i].Goal = boss.transform.position + Quaternion.Euler(0, i * 120f, 0) * Vector3.forward * 1.3f;
                }
            }
            if (_mark == null && _move <= 0f) { _move = Random.Range(18f, 30f); boss.Goal = _corners[_rng.Next(_corners.Length)]; }
            if (_talk > 0f) return;
            bool heard = G.People.Any(p => (p.Body - boss.transform.position).sqrMagnitude < 100f);
            _talk = Random.Range(5f, 10f);
            if (heard) up[_rng.Next(up.Count)].Say(Line.Road);
        }

        // ---------------------------------------------------------------- on wheels

        Vector3 Lane(Rider r, float along)
        {
            Vector3 a = _cross(r.From), b = _cross(r.To), d = (b - a).normalized;
            return Vector3.Lerp(a, b, along) - Vector3.Cross(Vector3.up, d) * 1.5f;
        }

        void Ride(Rider r, float dt)
        {
            if (r.Bot == null || r.Bike == null || !r.Bot.Actor.Alive || r.Bot.Limp) return;
            if (!r.Bike.Carries(r.Bot.Actor))
            {
                r.Off += dt;
                if (r.Off < 3.5f || r.Bot.Raging) return;
                // Back on it.
                r.Off = 0f;
                if ((r.Bot.transform.position - r.Bike.transform.position).sqrMagnitude > 9f) { r.Bot.Goal = r.Bike.transform.position; return; }
                r.Bot.Goal = null;
                r.Bike.Sit(r.Bot.Actor, true, r.Bike.transform.position);
                return;
            }
            r.Off = 0f;
            Transform k = r.Bike.transform;
            Vector3 a = _cross(r.From), b = _cross(r.To), way = (b - a).normalized;
            float done = Vector3.Dot(k.position - a, way), whole = (b - a).magnitude;
            if (done > whole - 5f) { Turn(r); return; }
            Vector3 aim = Lane(r, Mathf.Clamp01((done + 6f) / whole));
            Vector3 local = Quaternion.Euler(0, -r.Bike.Yaw, 0) * (aim - k.position);
            float turn = Mathf.Atan2(local.x, Mathf.Max(0.4f, local.z)) * Mathf.Rad2Deg, speed = r.Bike.Thing.Speed;
            float fast = Mathf.Abs(turn) > 25f || done > whole - 11f ? 4.5f : 8.5f;
            // Somebody in the road.
            if (G.People.Any(p => { Vector3 q = Quaternion.Euler(0, -r.Bike.Yaw, 0) * (p.Body - k.position); return q.z > 0f && q.z < 6f && Mathf.Abs(q.x) < 1f; })) fast = 0f;
            r.Trick -= dt;
            if (r.Trick < -2.5f) r.Trick = Random.Range(7f, 16f);
            bool wheelie = r.Trick < 0f && Mathf.Abs(turn) < 8f && done < whole - 14f && speed > 4f;
            r.Bike.Control(r.Bot.Actor, Mathf.Clamp(turn / 22f, -1f, 1f), speed < fast ? 1f : 0f, speed > fast + 2f ? 0.7f : 0f, wheelie ? 1f : 0f, 0);
            r.Stuck = speed < 0.5f && fast > 0f || k.up.y < 0.3f ? r.Stuck + dt : 0f;
            if (r.Stuck < 4f) return;
            r.Stuck = 0f;
            r.Bike.Place(Lane(r, 0.3f) + Vector3.up * 0.3f, Quaternion.LookRotation(way).eulerAngles.y);
        }

        /// <summary>At the crossroads: any way but back.</summary>
        void Turn(Rider r)
        {
            var d = r.To - r.From;
            var ways = new[] { d, new Vector2Int(d.y, -d.x), new Vector2Int(-d.y, d.x) }.Where(w => { var t = r.To + w; return t.x >= 0 && t.y >= 0 && t.x < _side && t.y < _side; }).ToList();
            r.From = r.To;
            r.To = r.From + ways[_rng.Next(ways.Count)];
        }
    }
}
