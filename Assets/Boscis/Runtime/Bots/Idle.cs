using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Somewhere to hang around: where to stand, what to climb onto (a sofa), which way to look, and what to do there.</summary>
    public sealed class Pastime
    {
        public Vector3 Stand, Face;
        public Vector3? Seat;
        public Gesture[] Does;
        /// <summary>Whose spot it is now.</summary>
        public RunnerBot By;
        public bool Free => By == null || By.Limp;
    }

    /// <summary>
    /// What a bot does when nothing's going on: it wanders, stops to scratch itself or eat a banana, sits on the sofa, plays the drums,
    /// talks to another one, and waves when you come by.
    /// </summary>
    public partial class RunnerBot
    {
        enum Bit { None, Going, Up, Busy, Down }
        static readonly Gesture[] Alone = { Gesture.Scratch, Gesture.Scratch, Gesture.Nose, Gesture.Eat, Gesture.Eat, Gesture.Sit, Gesture.Sit, Gesture.Dance, Gesture.Juggle, Gesture.ChestBeat, Gesture.Pushup, Gesture.Pushup, Gesture.Flip, Gesture.Flip, Gesture.Trip, Gesture.Think, Gesture.Think };
        static readonly Gesture[] Talk = { Gesture.Clap, Gesture.Cheer, Gesture.ChestBeat, Gesture.Nose, Gesture.Scratch, Gesture.Laugh, Gesture.Laugh, Gesture.Think, Gesture.Sit, Gesture.Dance };

        Bit _bit;
        Gesture _own;
        float _ownLeft, _bored = 3f;
        Pastime _spot;
        Vector3? _face;
        Vector3 _floor;
        readonly Dictionary<int, float> _met = new Dictionary<int, float>();

        bool Lazy
        {
            get
            {
                var g = Game.Instance;
                if (Upset || Act != Gesture.None || Foe != null || Prey != null || Goal.HasValue || Weapon != WeaponId.None || _panic > 0f || _knock > 0f || Frozen) return false;
                if (Threat.HasValue && (Threat.Value - transform.position).sqrMagnitude < 144f) return false;
                return !g.Playing.HasValue || g.Playing == GameMode.Sandbox || g.Playing == GameMode.Agent;
            }
        }

        /// <summary>True while it's busy with something of its own.</summary>
        bool Idle(float dt)
        {
            if (!Lazy) { if (_bit != Bit.None) { if (_bit != Bit.Going && _spot != null && _spot.Seat.HasValue) Land(); Quit(); } return false; }
            _ownLeft -= dt;
            switch (_bit)
            {
                case Bit.Going:
                    if (_ownLeft <= 0f) { Quit(); return false; }
                    if ((transform.position - _spot.Stand).sqrMagnitude > 0.5f) return true;
                    if (!_spot.Seat.HasValue) { Do(_spot.Does[Random.Range(0, _spot.Does.Length)], Random.Range(9f, 20f), _spot.Face); return true; }
                    _floor = transform.position;
                    HopTo(_spot.Seat.Value, 0.55f);
                    _bit = Bit.Up;
                    return true;
                case Bit.Up:
                    if (!Hopping) Do(_spot.Does[Random.Range(0, _spot.Does.Length)], Random.Range(12f, 26f), _spot.Face);
                    return true;
                case Bit.Busy:
                    if (_ownLeft > 0f) return true;
                    _own = Gesture.None;
                    if (_spot != null && _spot.Seat.HasValue) { HopTo(_floor, 0.5f); _bit = Bit.Down; return true; }
                    Quit();
                    return false;
                case Bit.Down:
                    if (Hopping) return true;
                    Land();
                    Quit();
                    return false;
            }
            if (Greet()) return true;
            _bored -= dt;
            if (_bored > 0f) return false;
            _bored = Random.Range(3f, 7f);
            float r = Random.value;
            var other = Game.Instance.Mode.BotsHere.FirstOrDefault(b => b != this && b._bit == Bit.None && b.Lazy && !b.Limp && !b.Hopping && (b.transform.position - transform.position).sqrMagnitude < 14f);
            if (other != null && r < 0.75f)
            {
                float t = Random.Range(4f, 8f);
                Do(Talk[Random.Range(0, Talk.Length)], t, other.transform.position);
                other.Do(Talk[Random.Range(0, Talk.Length)], t + 0.7f, transform.position);
                if (Random.value < 0.4f && (Game.Instance.Player.HeadPosition - transform.position).sqrMagnitude < 100f) Say(Line.Chat);
                return true;
            }
            if (r < 0.45f)
            {
                var free = Game.Instance.Map.Pastimes.Where(p => p.Free && (p.Stand - transform.position).sqrMagnitude < 90f * 90f).ToList();
                if (free.Count > 0)
                {
                    _spot = free[Random.Range(0, free.Count)];
                    _spot.By = this;
                    _bit = Bit.Going;
                    _ownLeft = 16f;
                    Vector3 to;
                    if (Ready && GameMap.NavPoint(_spot.Stand, 1.5f, out to)) { _spot.Stand = to; _agent.SetDestination(to); return true; }
                    Quit();
                    return false;
                }
            }
            if (r < 0.8f) { var what = Alone[Random.Range(0, Alone.Length)]; Do(what, what == Gesture.Trip ? 2.9f : Random.Range(3f, 7.5f), null); if (what == Gesture.Trip) Say(Line.Ouch); return true; }
            return false;
        }

        /// <summary>Somebody comes by: hello!</summary>
        bool Greet()
        {
            foreach (var p in Game.Instance.People)
            {
                if (!p.Alive || p.Unseen) continue;
                float last;
                if ((p.Head - Actor.Head).sqrMagnitude > 10f || _met.TryGetValue(p.Id, out last) && Time.time - last < 28f) continue;
                _met[p.Id] = Time.time;
                Do(Random.value < 0.8f ? Gesture.Wave : Gesture.Cheer, 2.4f, p.Head);
                if (Random.value < 0.7f) Say(Random.value < 0.6f ? Line.Hello : Random.value < 0.6f ? Line.Nice : Line.Wary);
                return true;
            }
            return false;
        }

        void Do(Gesture what, float seconds, Vector3? face)
        {
            _bit = Bit.Busy;
            _own = what;
            _ownLeft = seconds;
            _face = face;
            if (Ready) _agent.ResetPath();
        }

        void Quit()
        {
            if (_spot != null && _spot.By == this) _spot.By = null;
            _spot = null;
            _face = null;
            _bit = Bit.None;
            _own = Gesture.None;
            _repath = 0f;
        }

        /// <summary>Off the sofa and back to walking.</summary>
        void Land()
        {
            _hop = -1f;
            Vector3 p;
            if (_agent.enabled || !GameMap.NavPoint(_floor, 3f, out p)) return;
            transform.position = p;
            _agent.enabled = true;
        }

        void OnDestroy() { if (_spot != null && _spot.By == this) _spot.By = null; }
    }
}
