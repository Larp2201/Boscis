using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>How the newer abilities and mods feel when they're yours: swinging from a line, flapping, being the wrong size, sticking to walls.</summary>
    public partial class PlayerRig
    {
        sealed class Line { public bool On, Tried; public Vector3 At; public float Sent; }
        readonly Line[] _lines = { new Line(), new Line() };
        readonly Vector3[] _handWas = new Vector3[2];
        bool _flapping;
        float _bulk = 1f, _threw;
        static readonly float _step = Time.fixedDeltaTime;

        /// <summary>That trigger does something else now: whatever you were holding is put away.</summary>
        public bool PowerHands => Using(Core.Ability.IronBoscis) || Using(Core.Ability.Jet) || Using(Core.Ability.Grapple) || Using(Core.Ability.ForceGrab) || Using(Core.Ability.Drone);

        /// <summary>1 = as big as ever.</summary>
        float WantBulk => AsMonster.HasValue || Dead || Driving ? 1f : Using(Core.Ability.Giant) || Mods.Giant || Mutant_(Doing.Giant) ? 2.3f : Using(Core.Ability.Tiny) || Mods.Tiny || Mutant_(Doing.Tiny) ? 0.42f : 1f;

        Doing Looks_ => (_bulk > 1.1f ? Doing.Giant : _bulk < 0.9f ? Doing.Tiny : 0) | (Using(Core.Ability.Wings) ? Doing.Wings : 0) | (Using(Core.Ability.Bubble) ? Doing.Bubble : 0)
            | (Mods.Ghost ? Doing.Ghost : 0) | (Mods.BigHead ? Doing.BigHead : 0) | (Mods.Rainbow ? Doing.Rainbow : 0) | (Mods.Trails ? Doing.Trail : 0) | (Mods.Disco ? Doing.Disco : 0) | (Mods.UpsideDown ? Doing.UpsideDown : 0) | (Time.time < _changedUntil ? _changed & ~(Doing.Giant | Doing.Tiny) : 0);

        Doing _changed;
        float _changedUntil;
        bool Mutant_(Doing d) => Time.time < _changedUntil && (_changed & d) != 0;
        /// <summary>For the automatic playtest: what the accelerator made of you.</summary>
        public Doing Changed => Time.time < _changedUntil ? _changed : Doing.None;
        /// <summary>The accelerator got you.</summary>
        public void Mutate(Doing what, float seconds)
        {
            _changed = what;
            _changedUntil = Time.time + seconds;
            string say = (what & Doing.Giant) != 0 ? "YOU'RE HUGE" : (what & Doing.Tiny) != 0 ? "YOU'RE TINY" : (what & Doing.Wings) != 0 ? "YOU HAVE WINGS\nFlap your arms!" : (what & Doing.Trail) != 0 ? "YOU'RE FAST" : (what & Doing.Bubble) != 0 ? "YOU'RE IN A BUBBLE" : "YOUR HEAD!";
            Game.Instance.ShowHud(say, 2.5f);
            if ((what & Doing.Trail) != 0) Boost(1.6f, seconds);
            Buzz(1f, 0.4f);
            Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 106, B = Game.Instance.MyId, F = seconds });
        }

        /// <summary>You pressed the button: what has to happen right now.</summary>
        void PowerOn()
        {
            var a = Ability.Ability;
            switch (a)
            {
                case Core.Ability.Teleport: Blink(); break;
                case Core.Ability.Clone: case Core.Ability.ForceGrab: case Core.Ability.Lightning: case Core.Ability.Magnet: case Core.Ability.Drone:
                    if (a == Core.Ability.Drone) Game.Instance.ShowHud(InVR ? "Left stick: fly   Triggers: up and down\nA: BOOM" : "WASD, shift and ctrl. Q: BOOM", 4f);
                    Game.Instance.Do(new NetAct { Kind = ActKind.Power, A = (int)a, P = Num.N(HeadPosition), Q = Num.N(AimRay.direction) });
                    break;
                case Core.Ability.IceFloor:
                {
                    RaycastHit hit;
                    Vector3 at = AimRay.GetPoint(5f);
                    if (Physics.Raycast(AimRay, out hit, 16f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = hit.point + hit.normal * 0.1f;
                    if (!Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out hit, 20f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { Refuse("No floor there"); return; }
                    Game.Instance.Do(new NetAct { Kind = ActKind.Power, A = (int)a, P = Num.N(hit.point), Q = Num.N(AimRay.direction) });
                    break;
                }
                case Core.Ability.Giant: if (_bulk <= 1.1f && !Room(2.3f)) Refuse("No room to grow in here"); break;
                case Core.Ability.Grapple: Game.Instance.ShowHud(InVR ? "Triggers: shoot a line, hold on to it" : "Hold the mouse button", 2f); break;
                case Core.Ability.Wings: Game.Instance.ShowHud(InVR ? "Flap your arms!" : "Hold jump", 2f); break;
            }
            if (a == Core.Ability.ForceGrab) _threw = Time.time + 0.4f;
        }

        void Refuse(string why)
        {
            Ability.Reset();
            Sfx.Play(Sfx.ClickEmpty, HeadPosition);
            Game.Instance.ShowHud(why, 1.2f);
        }

        /// <summary>Gone, and there again: where you point, on something you can stand on.</summary>
        void Blink()
        {
            const float Far = 11f, Thick = 0.22f;
            Vector3 dir = AimRay.direction, from = HeadPosition;
            RaycastHit hit;
            float reach = Physics.SphereCast(from, Thick, dir, out hit, Far, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0f, hit.distance - 0.1f) : Far;
            for (float d = reach; d > 1.2f; d -= 0.6f)
            {
                Vector3 p = from + dir * d;
                if (!Physics.SphereCast(p, Thick * 0.8f, Vector3.down, out hit, 25f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f) continue;
                Vector3 feet = new Vector3(p.x, hit.point.y, p.z);
                // Room for your belly and your head?
                if (Physics.CheckCapsule(feet + Vector3.up * (Thick + 0.08f), feet + Vector3.up * (Belly + 0.12f), Thick * 0.85f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                if (Game.Instance.Map != null && feet.y < Game.Instance.Map.FallY + 1f) continue;
                Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 35, P = Num.N(BodyPosition), Q = Num.N(feet + Vector3.up * 0.5f) });
                Teleport(feet, _head.eulerAngles.y, true);
                Buzz(1f, 0.12f);
                return;
            }
            Refuse("Can't go there");
        }

        bool Room(float size)
        {
            RaycastHit hit;
            float more = (InVR ? VRBelly : DesktopEye) * (size - _bulk) + 0.25f * size;
            return !Physics.SphereCast(HeadPosition, 0.1f, Vector3.up, out hit, more, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Another size, with your feet where they were.</summary>
        void Grow(float want)
        {
            if (Mathf.Approximately(want, _bulk) || want > 1f && _bulk < want && !Room(want)) return;
            Vector3 was = _head.position;
            float belly = InVR ? Belly : 0f;
            _bulk = want;
            Resize();
            Vector3 off = was - _head.position;
            transform.position += InVR ? off + Vector3.up * (Belly - belly + 0.03f) : new Vector3(off.x, 0.02f, off.z);
            Physics.SyncTransforms();
            if (InVR) LiftHands();
            Mover.Snap();
            Sfx.Play(want > 1f ? Sfx.Power : Sfx.Squeak, HeadPosition, 0.7f);
        }

        /// <summary>Every frame, before anything moves.</summary>
        void Powers(float dt)
        {
            if (Dead) _changedUntil = 0f;
            Grow(WantBulk);
            // Everybody shares one clock, so only somebody who's alone can slow it down.
            float scale = Mods.SlowMotion && Game.Instance.Net != null && Game.Instance.Net.PlayerCount < 2 ? 0.35f : 1f;
            if (Time.timeScale != scale) { Time.timeScale = scale; Time.fixedDeltaTime = _step * scale; }
            GorillaMover.Slick = IceRink.Slippery(BodyPosition);
            Grapples();
            Piloting(dt);
            if (Using(Core.Ability.ForceGrab) && Time.time > _threw && !Dead && (InVR ? XRInputs.Trigger(XRNode.RightHand) > 0.5f : Controls.UseHeld))
            {
                Game.Instance.Do(new NetAct { Kind = ActKind.Power, A = (int)Core.Ability.ForceGrab, B = 1 });
                Ability.Stop();
            }
        }

        void Grapples()
        {
            bool can = Using(Core.Ability.Grapple) && !Dead && !Stunned && !Driving && !Captive;
            for (int i = 0; i < 2; i++)
            {
                var l = _lines[i];
                bool left = i == 0;
                var node = left ? XRNode.LeftHand : XRNode.RightHand;
                bool pull = can && Avatar.Has(left ? BodyPart.LeftArm : BodyPart.RightArm) && (InVR ? XRInputs.Trigger(node) > 0.5f : !left && Controls.UseHeld);
                if (!pull) { l.On = l.Tried = false; continue; }
                Vector3 hand = (left ? LeftHandVisual : RightHandVisual).position;
                if (!l.On)
                {
                    if (l.Tried) continue;
                    l.Tried = true;
                    RaycastHit hit;
                    Ray ray = InVR ? new Ray(hand, _tracking.rotation * XRInputs.AimRotation(node) * Vector3.forward) : AimRay;
                    if (!Physics.SphereCast(ray, 0.12f, out hit, 48f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { Sfx.Play(Sfx.ClickEmpty, hand, 0.5f); continue; }
                    l.On = true;
                    l.At = hit.point;
                    l.Sent = 0f;
                    Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 29, P = Num.N(hand) });
                    if (InVR) XRInputs.Buzz(node, 0.8f, 0.06f);
                }
                if (Time.time < l.Sent) continue;
                l.Sent = Time.time + 0.16f;
                Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 34, B = Game.Instance.MyId, F = 0.24f, P = Num.N(l.At), S = left ? "l" : "r" });
            }
        }

        /// <summary>In the physics step: the line pulls, wings carry, walls hold you. True = nothing else moves you.</summary>
        bool PowerStep()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 l = _left.localPosition, r = _right.localPosition;
            Vector3 vl = (l - _handWas[0]) / dt, vr = (r - _handWas[1]) / dt;
            _handWas[0] = l;
            _handWas[1] = r;
            if (Dead || Frozen || Captive) return false;
            Vector3 go = Vector3.zero;
            int lines = 0;
            foreach (var line in _lines)
            {
                if (!line.On) continue;
                Vector3 d = line.At - BodyPosition;
                go += d.normalized * Mathf.Min(17f, d.magnitude * 5f);
                lines++;
            }
            if (lines > 0)
            {
                Body.useGravity = false;
                Body.linearVelocity = Vector3.MoveTowards(Body.linearVelocity, go / lines, 46f * dt);
                return true;
            }
            if (Using(Core.Ability.Wings) || Mutant_(Doing.Wings))
            {
                Body.useGravity = true;
                bool air = !Grounded();
                float beat = 0f;
                if (InVR)
                {
                    // Tracking doesn't move in every physics step: smooth it over a few.
                    if (vl.sqrMagnitude + vr.sqrMagnitude > 1e-4f) _beat = Mathf.Lerp(_beat, Mathf.Clamp(-vl.y - 0.4f, 0f, 4f) + Mathf.Clamp(-vr.y - 0.4f, 0f, 4f), 0.5f); else _beat *= 0.9f;
                    beat = _beat;
                }
                else if (Controls.JumpHeld) beat = 3f;
                Vector3 f = _head.forward, v = Body.linearVelocity;
                Body.AddForce((Vector3.up * 7.5f + new Vector3(f.x, 0, f.z) * 3.4f) * beat, ForceMode.Acceleration);
                if (beat > 1f && !_flapping) { _flapping = true; Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 29, P = Num.N(BodyPosition) }); }
                else if (beat < 0.3f) _flapping = false;
                if (air)
                {
                    // Gliding: you sink slowly, and go where you look.
                    if (v.y < -1.6f) v.y = Mathf.MoveTowards(v.y, -1.6f, 26f * dt);
                    v.y = Mathf.Min(v.y, 7f);
                    Vector3 flat = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), new Vector3(f.x, 0, f.z).normalized * 6.5f, 7f * dt);
                    Body.linearVelocity = new Vector3(flat.x, v.y, flat.z);
                    return true;
                }
                return false;
            }
            if (InVR && (Mods.Sticky || Mods.Spider) && !Shod)
            {
                bool hold = Clings(true, Mover.LeftTouching, Mover.LeftNormal) || Clings(false, Mover.RightTouching, Mover.RightNormal);
                if (hold) _clung = Time.time;
                if (Time.time - _clung < (Mods.Spider ? 0.35f : 0.06f) && Body.linearVelocity.y < 1f)
                {
                    Body.useGravity = false;
                    Body.linearVelocity = Vector3.MoveTowards(Body.linearVelocity, Vector3.zero, 40f * dt);
                    return true;
                }
            }
            return false;
        }
        float _beat, _clung = -9f;

        /// <summary>Sticky hands hold on while you squeeze; a spider sticks to anything that isn't a floor, all by itself.</summary>
        bool Clings(bool left, bool touching, Vector3 normal)
        {
            if (!touching) return false;
            if (Mods.Spider && normal.y < 0.6f) return true;
            return Mods.Sticky && XRInputs.Grip(left ? XRNode.LeftHand : XRNode.RightHand) > 0.5f;
        }
    }
}
