using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The string of a bow: two halves, from the ends to wherever it's being held, and the arrow on it.</summary>
    public class BowString : MonoBehaviour
    {
        const float Tip = 0.6f, Rest = -0.075f;
        Transform _up, _down, _arrow;

        public static BowString On(Transform bow)
        {
            var s = bow.gameObject.AddComponent<BowString>();
            s._up = Make.Shape(PrimitiveType.Cube, bow, "String", Vector3.zero, Vector3.one, "Bone", false).transform;
            s._down = Make.Shape(PrimitiveType.Cube, bow, "String", Vector3.zero, Vector3.one, "Bone", false).transform;
            s.Lay(new Vector3(0, 0, Rest));
            return s;
        }

        /// <summary><paramref name="hand"/>: where the fingers on the string are.</summary>
        public void Pull(float k, Vector3? hand)
        {
            Vector3 at = new Vector3(0, 0.02f, Rest);
            if (hand.HasValue) { at = transform.InverseTransformPoint(hand.Value); at = new Vector3(at.x * 0.3f, Mathf.Clamp(at.y, -0.15f, 0.2f), Mathf.Clamp(at.z, -0.72f, Rest)); }
            else at.z -= 0.45f * k;
            Lay(at);
            bool on = hand.HasValue || k > 0.02f;
            if (on && _arrow == null) { _arrow = new GameObject("Arrow").transform; _arrow.SetParent(transform, false); Make.Model("Arrow", _arrow); Layers.SetRecursive(_arrow.gameObject, gameObject.layer); }
            if (_arrow == null) return;
            if (_arrow.gameObject.activeSelf != on) _arrow.gameObject.SetActive(on);
            if (!on) return;
            _arrow.localPosition = at;
            _arrow.localRotation = Quaternion.LookRotation(new Vector3(0, 0.035f, 0.06f) - at);
        }

        void Lay(Vector3 at) { Half(_up, new Vector3(0, Tip, Rest), at); Half(_down, new Vector3(0, -Tip, Rest), at); }
        static void Half(Transform t, Vector3 a, Vector3 b)
        {
            t.localPosition = (a + b) * 0.5f;
            t.localRotation = Quaternion.LookRotation(b - a, Vector3.forward);
            t.localScale = new Vector3(0.004f, 0.004f, (b - a).magnitude);
        }
    }

    public partial class ToolBelt
    {
        BowString _bow;
        bool _drawing;       // the other hand has hold of the string
        float _pull, _ticked, _nocked;
        /// <summary>For the automatic playtest: how far the string is back, 0 to 1.</summary>
        public float Pulled => _pull;

        /// <summary>VR: the free hand squeezes at the string.</summary>
        bool Nock(bool left)
        {
            if (_bow == null || Shooting != WeaponId.Bow || left == Left || !_rig.InVR || _wait > 0f || _rig.Watching) return false;
            Vector3 p = _model.transform.InverseTransformPoint(_rig.RealHand(left));
            if (Mathf.Abs(p.x) > 0.16f || p.y < -0.22f || p.y > 0.26f || p.z < -0.34f || p.z > 0.14f) return false;
            _drawing = true;
            _nocked = Time.time;
            _pull = 0f;
            XRInputs.Buzz(left ? XRNode.LeftHand : XRNode.RightHand, 0.4f, 0.04f);
            Sfx.Play(Sfx.Click, _model.transform.position, 0.25f);
            return true;
        }

        /// <summary>Which way a drawn bow points: from the hand on the string to the hand on the bow.</summary>
        Quaternion Drawn(Transform hand, Quaternion loose)
        {
            Vector3 d = hand.position - _rig.RealHand(!Left);
            if (d.sqrMagnitude < 0.015f) return loose;
            return Quaternion.Slerp(loose, Quaternion.LookRotation(d, loose * Vector3.up), Mathf.Clamp01((d.magnitude - 0.12f) / 0.12f));
        }

        /// <summary>Pull the string back with your other hand and let go. Or hold the trigger: that does it for you.</summary>
        void Draws(Weapon w, bool held)
        {
            var other = Left ? XRNode.RightHand : XRNode.LeftHand;
            if (_rig.Frozen && !Game.Instance.CanShootFrozen || _rig.Watching || _wait > 0f) { _drawing = false; _pull = 0f; return; }
            if (_drawing)
            {
                bool still = _rig.InVR && XRInputs.Grip(other) > 0.35f && !_rig.Dead;
                float was = _pull;
                if (still)
                {
                    _pull = Mathf.Clamp01(((_rig.RealHand(!Left) - _rig.RealHand(Left)).magnitude - 0.16f) / 0.42f);
                    if (Mathf.Abs(_pull - _ticked) > 0.12f) { _ticked = _pull; XRInputs.Buzz(other, 0.15f + _pull * 0.45f, 0.025f); XRInputs.Buzz(Node, 0.1f + _pull * 0.2f, 0.02f); if (_pull > was) Sfx.Play(Sfx.String, _model.transform.position, 0.3f); }
                    return;
                }
                _drawing = false;
                if (_pull > 0.18f) Loose(w, _pull);
                _pull = 0f;
                return;
            }
            if (held)
            {
                if (_pull <= 0f) Sfx.Play(Sfx.String, _model != null ? _model.transform.position : _rig.HeadPosition, 0.4f);
                _pull = Mathf.MoveTowards(_pull, 1f, Time.deltaTime / 0.55f);
                return;
            }
            if (_pull > 0.25f) Loose(w, _pull);
            _pull = 0f;
        }

        void Loose(Weapon w, float k)
        {
            _wait = w.Delay;
            Kick = Mathf.Min(1f, Kick + 0.3f);
            XRInputs.Buzz(Node, 0.8f, 0.07f);
            Vector3 way = _rig.InVR && _model != null ? _model.transform.forward : _rig.AimRay.direction, from = _model != null ? _model.transform.TransformPoint(Muzzle(w.Id)) : _rig.AimRay.origin;
            if (!_rig.InVR) from = _rig.AimRay.origin + way * 0.3f;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(from), Q = Num.N(from + way), F = w.Flies * Mathf.Lerp(0.35f, 1f, k) });
        }
    }

    /// <summary>
    /// An arrow or a throwing star on its way: it falls a little, sticks in what it hits and stays there for a while. Whoever shot it works out
    /// what it hits; for everybody else it only looks that way.
    /// </summary>
    public class Dart : MonoBehaviour
    {
        Weapon _w;
        Vector3 _v;
        bool _mine, _stuck, _star;
        float _t;
        static readonly Queue<Dart> Old = new Queue<Dart>();

        /// <summary><paramref name="speed"/> 0: a bot's, and <paramref name="way"/> is all the way to where it ends up.</summary>
        public static void Fly(Weapon w, Vector3 from, Vector3 way, float speed, bool mine)
        {
            if (way.sqrMagnitude < 1e-4f || GameMap.Loose == null) return;
            var go = new GameObject("Dart") { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            var d = go.AddComponent<Dart>();
            d._w = w;
            d._mine = mine;
            d._star = w.Id == WeaponId.Shuriken;
            if (speed > 0f) d._v = way.normalized * speed;
            else
            {
                // Up a bit, so that it comes down where it should.
                float t = way.magnitude / w.Flies;
                d._v = way / t + Vector3.up * (0.5f * w.Falls * t);
            }
            Make.Model(w.Id == WeaponId.Bow ? "Arrow" : w.Id == WeaponId.PlungerGun ? "Plunger" : "Shuriken", go.transform);
            Layers.SetRecursive(go, Layers.Actor);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(d._v));
            Sfx.Play(w.Id == WeaponId.Bow ? Sfx.Twang : w.Id == WeaponId.PlungerGun ? Sfx.Pop : Sfx.Swish, from, 0.7f);
            Old.Enqueue(d);
            while (Old.Count > 46) { var o = Old.Dequeue(); if (o != null) Destroy(o.gameObject); }
        }

        void Update()
        {
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            _t += dt;
            if (_stuck) { if (_t > 14f) Destroy(gameObject); return; }
            if (_t > 5f) { Destroy(gameObject); return; }
            Vector3 from = transform.position, step = _v * dt;
            _v += Vector3.down * (_w.Falls * dt);
            RaycastHit hit;
            bool any = _mine ? ToolBelt.Trace(from, step.normalized, step.magnitude, out hit) : Physics.Raycast(from, step.normalized, out hit, step.magnitude, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (!any && !_mine)
            {
                // Somebody else's: it stops in the first monkey it meets, except whoever shot it.
                RaycastHit body;
                if (_t > 0.06f && Physics.Raycast(from, step.normalized, out body, step.magnitude, Layers.ActorMask, QueryTriggerInteraction.Collide) && ToolBelt.TargetOf(body.collider) >= 0) { any = true; hit = body; }
            }
            if (!any)
            {
                transform.position = from + step;
                transform.rotation = _star ? Quaternion.LookRotation(_v) * Quaternion.Euler(0, _t * 1900f, 0) : Quaternion.LookRotation(_v);
                return;
            }
            int id = ToolBelt.TargetOf(hit.collider);
            transform.position = hit.point - step.normalized * (_star ? 0.02f : _w.Id == WeaponId.PlungerGun ? 0.05f : 0.6f);
            if (!_star) transform.rotation = Quaternion.LookRotation(_v);
            _stuck = true;
            _t = 0f;
            if (id >= 0)
            {
                // It stays in them.
                var on = hit.collider.transform;
                transform.SetParent(on, true);
                Sfx.Play(_w.Id == WeaponId.PlungerGun ? Sfx.Plunge : Sfx.Splat, hit.point, 0.5f);
                if (id == Game.Instance.MyId) Destroy(gameObject);
                _t = 6f;
            }
            else { Sfx.Play(_star ? Sfx.Clink : _w.Id == WeaponId.PlungerGun ? Sfx.Plunge : Sfx.Stuck, hit.point, 0.7f); Gore.Dust(hit.point, hit.normal, 3); }
            if (!_mine) return;
            if (id >= 0)
            {
                var h = hit.collider.GetComponent<Hitbox>();
                float hard = Mathf.Clamp01(_v.magnitude / _w.Flies);
                Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = id, B = Mathf.Max(4, Mathf.RoundToInt(_w.Damage * hard)), P = Num.N(hit.point), Q = new System.Numerics.Vector3(h != null ? h.Limb + 1 : 0, 0, 0), F = (int)_w.Id });
            }
            else if (WoodWall.All.Count > 0 && hit.collider.GetComponentInParent<WoodWall>() != null) Game.Instance.Do(new NetAct { Kind = ActKind.Smash, A = (int)_w.Id, B = 1, P = Num.N(hit.point), Q = Num.N(_v.normalized) });
            else if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(_v.normalized * _w.Damage * 0.1f, hit.point, ForceMode.Impulse);
        }
    }
}
