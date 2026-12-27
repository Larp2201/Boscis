using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// How a bot takes it when somebody's nasty to it (host only). Usually it's hurt, puts its hands up and asks you to stop. If the lobby
    /// voted that they fight back, it comes after you: punches, now and then an arm of yours, and one in five has a gun on them.
    /// </summary>
    public partial class RunnerBot
    {
        const float GunChance = 0.2f, ArmChance = 0.35f;
        bool _rage, _pulled;
        float _rageLeft, _pleading, _saidAt = -9f;
        int _landed;
        Actor _bully;

        /// <summary>It has a go at somebody, or it's begging: nothing else matters now.</summary>
        public bool Upset => _rage || _pleading > 0f;
        public bool Raging => _rage;
        /// <summary>On duty (police, a gang, the army): doesn't beg, comes for whoever hurt it.</summary>
        public bool Tough;
        /// <summary>Doesn't beg. Has a knife, and friends.</summary>
        public bool Street;

        /// <summary>Somebody hurt it. <paramref name="hard"/>: shot, or lost something.</summary>
        public void Provoke(Actor by, bool hard)
        {
            var mode = Game.Instance.Mode;
            if (by == null || mode == null || !Actor.Alive || Limp || mode.AtWar) return;
            if (Tough) { if (Foe == null) Foe = by; return; }
            if (Frozen) { Say(Line.Ouch); return; }
            _bully = by;
            if (_rage) { _rageLeft = Mathf.Max(_rageLeft, 5f); return; }
            bool arms = Actor.Avatar != null && Actor.Avatar.Arms > 0;
            if (Street && arms)
            {
                foreach (var b in FindObjectsByType<RunnerBot>(FindObjectsSortMode.None))
                    if (b.Street && !b._rage && b.Actor.Alive && !b.Limp && b.Riding == null && (b.transform.position - transform.position).sqrMagnitude < 100f && b.Actor.Avatar.Arms > 0) { b._bully = by; b.Rage(by); }
                return;
            }
            if (mode.FightBack && arms) { Rage(by); return; }
            if (_pleading > 0f) { Say(Line.Ouch); return; }
            if (hard && Random.value < 0.5f) Agony();
            if (hard || Random.value < 0.45f) Plead(by, hard); else Say(Line.Ouch);
        }

        void Rage(Actor by)
        {
            if (_bit != Bit.None) { if (_spot != null && _spot.Seat.HasValue) Land(); Quit(); }
            _rage = true;
            _pleading = 0f;
            _panic = 0f;
            Threat = null;
            _landed = 0;
            _rageLeft = Random.Range(8f, 14f);
            Foe = by;
            _pulled = Random.value < GunChance && Actor.Avatar.Has(BodyPart.RightHand);
            if (Street) { _pulled = Actor.Avatar.Has(BodyPart.RightHand); Weapon = _pulled ? WeaponId.Knife : WeaponId.None; _shoot = 0.8f; Goal = null; Watch = null; Say(Line.Rage, true); return; }
            if (_pulled) { Weapon = WeaponId.Pistol; _shoot = 1.1f; _seen = -0.9f; }
            Say(_pulled ? Line.Gun : Line.Rage, true);
        }

        void Calm()
        {
            _rage = false;
            if (_pulled) Weapon = WeaponId.None;
            _pulled = false;
            Foe = null;
            if (_agent != null) _agent.updateRotation = true;
            _repath = 0f;
        }

        void Plead(Actor to, bool hard)
        {
            if (_bit != Bit.None && _spot != null && _spot.Seat.HasValue) Land();
            Quit();
            _pleading = hard ? Random.Range(2.6f, 3.6f) : 1.8f;
            _panic = 0f;
            if (Ready) _agent.ResetPath();
            Say(Random.value < 0.8f ? Line.Beg : Line.Ouch, true);
        }

        /// <summary>Every frame. True: it's begging and does nothing else.</summary>
        bool Temper(float dt)
        {
            if (_rage)
            {
                _rageLeft -= dt;
                if (_rageLeft <= 0f || _landed >= 3 || Foe == null || Foe.Gone || !Foe.Alive || !Actor.Alive || Actor.Avatar.Arms == 0) Calm();
                return false;
            }
            if (_pleading <= 0f) return false;
            _pleading -= dt;
            if (_bully != null && !_bully.Gone) _face = _bully.Head;
            _own = Gesture.Beg;
            if (_pleading > 0f) return true;
            _own = Gesture.None;
            _face = null;
            if (_bully != null) { Threat = _bully.Body; Scare(); if (Random.value < 0.5f) Say(Line.Flee, true); }
            return false;
        }

        /// <summary>Close enough to hit.</summary>
        void Fist()
        {
            var mode = Game.Instance.Mode;
            if (Foe == null || mode == null) return;
            Thing.Swing();
            if (_rage && !Foe.IsBot && Foe.Avatar != null && Random.value < ArmChance)
            {
                var part = Foe.Avatar.Has(BodyPart.LeftArm) && (Random.value < 0.5f || !Foe.Avatar.Has(BodyPart.RightArm)) ? BodyPart.LeftArm : BodyPart.RightArm;
                if (Foe.Avatar.Has(part)) { mode.Rip(Actor, Foe.Id, part, Foe.Avatar.PartPosition(part)); _landed += 2; return; }
            }
            mode.Punch(Actor, Foe.Id, 4f);
            _landed++;
        }

        /// <summary>In somebody's fist. If it's allowed to fight back it won't hang there for long.</summary>
        void Wriggle()
        {
            var mode = Game.Instance.Mode;
            var by = Game.Instance.FindActor(Thing.HeldBy);
            if (by == null || by.IsBot || Perks.IsMonster(by) || !mode.FightBack || Random.value > 0.4f) return;
            var part = Thing.HeldLeft ? BodyPart.LeftArm : BodyPart.RightArm; // the very arm that's holding it
            Thing.LetGo(Vector3.up * 2f);
            if (by.Avatar != null && by.Avatar.Has(part) && Random.value < 0.5f) mode.Rip(Actor, by.Id, part, by.Avatar.PartPosition(part)); else mode.Punch(Actor, by.Id, 4f);
        }

        /// <summary>It just lost an arm: it screams, and says nothing else until it's out of breath.</summary>
        public void Agony()
        {
            if (!Actor.Alive || Time.time < _saidAt) return;
            _saidAt = Time.time + 2.4f;
            Speech.Tell(Thing.Id, Line.Scream);
        }

        /// <summary>Says something everybody nearby hears. Never two things at once.</summary>
        public void Say(Line what, bool now = false)
        {
            if (!now && Time.time - _saidAt < 2.2f || Time.time - _saidAt < 0.8f) return;
            _saidAt = Time.time;
            Speech.Tell(Thing.Id, what);
        }
    }
}
