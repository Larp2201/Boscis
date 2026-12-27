using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>How you use the stranger weapons: saws and fire you hold, things you throw, a gun you charge, a rope you hang on, and the "Weapon".</summary>
    public partial class ToolBelt
    {
        bool _away, _ready, _sawing;
        float _awayUntil, _charge, _drawn, _coughAt;
        int _shells;
        AudioSource _loop;
        AudioClip _looping;
        WeaponId _was;

        /// <summary>Where a boomerang comes back to.</summary>
        public Vector3 PalmPoint { get { var h = Left ? _rig.LeftHandVisual : _rig.RightHandVisual; return h.position + h.rotation * Fist.Palm; } }
        /// <summary>For the automatic playtest: how much is in your lungs.</summary>
        public float Drawn_ => _drawn;
        public void Caught() { _away = false; XRInputs.Buzz(Node, 0.7f, 0.08f); }

        bool Can => _wait <= 0f && !(_rig.Frozen && !Game.Instance.CanShootFrozen) && !_rig.Watching && !_away;

        static int SoundOf(Weapon w)
        {
            switch (w.Id)
            {
                case WeaponId.FryingPan: return 35;
                case WeaponId.RubberChicken: return 36;
                case WeaponId.BigFish: return 37;
                case WeaponId.WarHammer: return 17;
                default: return w.Sharp ? 21 : 1;
            }
        }

        /// <summary>Every frame: things that go on by themselves, and that stop when you put the thing away.</summary>
        void Strange()
        {
            if (_away && Time.time > _awayUntil) _away = false;
            if (_was != Shooting || Current != ToolKind.Weapon)
            {
                _was = Shooting;
                _ready = _sawing = false;
                _charge = 0f;
                _shells = 0;
                if (Shooting != WeaponId.Boomerang) _away = false;
                if (_drawn > 0f) Exhale();
            }
            AudioClip want = _rig.Dead || Current != ToolKind.Weapon || !(_model != null && _model.activeSelf) ? null
                : Shooting == WeaponId.Chainsaw ? _sawing ? Sfx.Chain : Sfx.ChainIdle : Shooting == WeaponId.Flamer && _sawing ? Sfx.FireLoop : null;
            _sawing = false;
            if (want == _looping && (want == null || _loop != null)) return;
            _looping = want;
            if (_loop != null) Destroy(_loop.gameObject);
            _loop = null;
            if (want == null) return;
            var go = new GameObject("GunLoop");
            go.transform.SetParent(_model.transform, false);
            _loop = Sfx.Looped(go, want, want == Sfx.ChainIdle ? 0.25f : 0.6f, false);
        }

        /// <summary>The ones that don't just shoot. True: this was one of them.</summary>
        bool Odd(Weapon w, bool pressed, bool held)
        {
            switch (w.Id)
            {
                case WeaponId.Chainsaw: Saw(w, held); return true;
                case WeaponId.Flamer: Spray(w, held); return true;
                case WeaponId.Railgun: Charging(w, held); return true;
                case WeaponId.Harpoon: if (pressed && Can) Spear(w); return true;
                case WeaponId.BlackHole: if (pressed && Can) { Fired(w, 1f); Throw(w, _model.transform.TransformPoint(Muzzle(w.Id)), _rig.AimRay.direction, w.Flies); } return true;
                case WeaponId.Grenade: case WeaponId.StickyBomb: case WeaponId.Boomerang: case WeaponId.IceCream: case WeaponId.Snowball: Hurl(w, pressed, held); return true;
                default: return false;
            }
        }

        void Fired(Weapon w, float kick)
        {
            _wait = w.Delay;
            Kick = Mathf.Min(1f, Kick + kick);
            XRInputs.Buzz(Node, 0.8f, 0.07f);
        }

        void Throw(Weapon w, Vector3 from, Vector3 way, float speed) => Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(from), Q = Num.N(from + way.normalized), F = speed });

        void Hits(Weapon w, int id, Collider c, Vector3 at, int damage) => Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = id, B = damage, P = Num.N(at), Q = Limb(LimbAt(c)), F = (int)w.Id });

        // ---------------------------------------------------------------- what you hold down

        void Saw(Weapon w, bool held)
        {
            if (!held || _model == null || _rig.Watching || _rig.Frozen) return;
            _sawing = true;
            XRInputs.Buzz(Node, 0.25f, 0.03f);
            if (_wait > 0f) return;
            Vector3 root = _model.transform.TransformPoint(new Vector3(0, 0.011f, 0.17f)), tip = _model.transform.TransformPoint(new Vector3(0, 0.011f, 0.54f));
            if (!_rig.InVR) { root = _rig.AimRay.origin; tip = _rig.AimRay.GetPoint(w.Range); }
            int n = Physics.OverlapCapsuleNonAlloc(root, tip, 0.07f, Near, Layers.ActorMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                int id = TargetOf(Near[i]);
                if (id < 0 || id == Game.Instance.MyId) continue;
                _wait = w.Delay;
                XRInputs.Buzz(Node, 1f, 0.12f);
                Vector3 at = Near[i].ClosestPoint((root + tip * 2f) / 3f);
                Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 21, P = Num.N(at) });
                Hits(w, id, Near[i], at, w.Damage);
                return;
            }
            RaycastHit hit;
            if (!Physics.Linecast(root, tip, out hit, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            _wait = w.Delay;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(root), Q = Num.N(hit.point) });
            if (WoodWall.All.Count > 0 && hit.collider.GetComponentInParent<WoodWall>() != null) Game.Instance.Do(new NetAct { Kind = ActKind.Smash, A = (int)w.Id, B = 1, P = Num.N(hit.point), Q = Num.N((tip - root).normalized) });
            XRInputs.Buzz(Node, 0.8f, 0.08f);
        }

        void Spray(Weapon w, bool held)
        {
            if (!held || _model == null || _rig.Watching || _rig.Frozen && !Game.Instance.CanShootFrozen) return;
            _sawing = true;
            if (_wait > 0f) return;
            _wait = w.Delay;
            XRInputs.Buzz(Node, 0.3f, 0.05f);
            Vector3 from = _model.transform.TransformPoint(Muzzle(w.Id)), way = _rig.AimRay.direction;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(from), Q = Num.N(from + way * w.Range) });
            var done = new HashSet<int>();
            for (int i = 0; i < 5; i++)
            {
                Vector2 c = i == 0 ? Vector2.zero : Random.insideUnitCircle * w.Spread;
                RaycastHit hit;
                if (!Trace(_rig.AimRay.origin, Quaternion.LookRotation(way) * Quaternion.Euler(c.x, c.y, 0) * Vector3.forward, w.Range, out hit)) continue;
                int id = TargetOf(hit.collider);
                if (id >= 0 && done.Add(id)) Hits(w, id, hit.collider, hit.point, w.Damage);
            }
        }

        /// <summary>Hold it until it whines, and it goes by itself: straight through everybody, and through a wall or two.</summary>
        void Charging(Weapon w, bool held)
        {
            if (!held || !Can && _charge <= 0f || _rig.Watching) { _charge = 0f; return; }
            if (_charge <= 0f) Sfx.Play(Sfx.Charge, _model.transform.position, 0.7f);
            _charge += Time.deltaTime;
            XRInputs.Buzz(Node, _charge * 0.7f, 0.03f);
            if (_charge < 0.9f) return;
            _charge = 0f;
            Fired(w, 1f);
            Ray ray = _rig.AimRay;
            Vector3 muzzle = _model.transform.TransformPoint(Muzzle(w.Id)), end = ray.GetPoint(w.Range);
            var all = Physics.RaycastAll(ray, w.Range, Layers.AllButPlayer, QueryTriggerInteraction.Collide);
            System.Array.Sort(all, (a, b) => a.distance.CompareTo(b.distance));
            var done = new HashSet<int>();
            int walls = 0;
            foreach (var hit in all)
            {
                int id = TargetOf(hit.collider);
                if (id == Game.Instance.MyId) continue;
                if (id >= 0) { if (done.Add(id)) Hits(w, id, hit.collider, hit.point, w.Damage); continue; }
                if (hit.collider.isTrigger) continue;
                if (hit.rigidbody != null && !hit.rigidbody.isKinematic) { hit.rigidbody.AddForceAtPosition(ray.direction * 14f, hit.point, ForceMode.Impulse); continue; }
                if (walls == 0 && Wrecks.Now != null) Game.Instance.Do(new NetAct { Kind = ActKind.Smash, A = (int)w.Id, P = Num.N(hit.point), Q = Num.N(ray.direction) });
                if (WoodWall.All.Count > 0 && hit.collider.GetComponentInParent<WoodWall>() != null) Game.Instance.Do(new NetAct { Kind = ActKind.Smash, A = (int)w.Id, B = 1, P = Num.N(hit.point), Q = Num.N(ray.direction) });
                if (++walls > 2) { end = hit.point; break; }
            }
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(muzzle), Q = Num.N(end) });
            _rig.Push(-ray.direction * 3f);
        }

        // ---------------------------------------------------------------- one at a time

        void Spear(Weapon w)
        {
            Fired(w, 1f);
            Ray ray = _rig.AimRay;
            RaycastHit hit;
            bool any = Trace(ray.origin, ray.direction, w.Range, out hit);
            Vector3 end = any ? hit.point : ray.GetPoint(w.Range), muzzle = _model.transform.TransformPoint(Muzzle(w.Id));
            Game.Instance.Emit(new NetAct { Kind = ActKind.Shot, A = (int)w.Id, B = Game.Instance.MyId, P = Num.N(muzzle), Q = Num.N(end) });
            if (!any) return;
            int id = TargetOf(hit.collider);
            if (id >= 0)
            {
                Game.Instance.Do(new NetAct { Kind = ActKind.Gadget, A = (int)w.Id, B = id, P = Num.N(hit.point) });
                Hits(w, id, hit.collider, hit.point, w.Damage);
            }
            else if (hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForce(-ray.direction * Mathf.Min(12f, 3f + hit.distance * 0.5f), ForceMode.VelocityChange);
            else _rig.Push(ray.direction * Mathf.Min(17f, 4f + hit.distance * 0.75f) + Vector3.up * 3f); // it's in the wall: that pulls you over there
        }

        /// <summary>Trigger down: the pin's out. Let go while your arm moves and it goes that way.</summary>
        void Hurl(Weapon w, bool pressed, bool held)
        {
            if (!_ready)
            {
                if (!pressed || !Can) return;
                _ready = true;
                Sfx.Play(w.Id == WeaponId.Boomerang ? Sfx.Swish : w.Messy ? Sfx.Step : Sfx.Cock, PalmPoint, 0.5f);
                XRInputs.Buzz(Node, 0.4f, 0.05f);
                if (_rig.InVR) return;
            }
            if (_rig.InVR && held) return;
            _ready = false;
            Vector3 v = _rig.InVR ? _rig.HandVelocity(Left) * 1.7f : _rig.AimRay.direction * w.Flies + Vector3.up * 2f;
            // Hardly moved: a little toss, the way you're pointing.
            if (_rig.InVR && (v - _rig.Mover.Velocity).magnitude < 3f) v = _rig.AimRay.direction * 6f + Vector3.up * 1.5f;
            if (w.Id == WeaponId.Boomerang) { if (v.magnitude < 9f) v = v.normalized * 9f; v = Quaternion.FromToRotation(v.normalized, Vector3.Lerp(v.normalized, _rig.AimRay.direction, 0.5f).normalized) * v; }
            Fired(w, 0f);
            Throw(w, PalmPoint + v.normalized * 0.12f, v, v.magnitude);
            _away = true;
            _awayUntil = Time.time + (w.Id == WeaponId.Boomerang ? 2.2f : w.Delay);
        }

        int _licks;
        float _lickAt;
        /// <summary>For the automatic playtest.</summary>
        public static int Licks, Lobs;

        /// <summary>Ice cream in your hand: put it on somebody and it stays there; put it to your mouth and you eat it. True: it's gone.</summary>
        bool Creamy(Weapon w)
        {
            if (w.Id != WeaponId.IceCream || _away || _model == null || _rig.Watching) return false;
            Vector3 tip = _model.transform.TransformPoint(new Vector3(0, 0.12f, 0)), mouth, way;
            if (_rig.InVR && Gadgets.Mouth(Game.Instance.MyId, out mouth, out way) && (tip - mouth).sqrMagnitude < 0.12f * 0.12f)
            {
                if (Time.time < _lickAt) return false;
                _lickAt = Time.time + 0.65f;
                Licks++;
                Sfx.Note(Sfx.Plunge, mouth, 0.35f, 1.5f);
                XRInputs.Buzz(Node, 0.2f, 0.06f);
                for (int i = 0; i < 3; i++) Gore.Melt(tip + Random.insideUnitSphere * 0.02f, Random.insideUnitSphere * 0.3f);
                if (++_licks < 6) return false;
                _licks = 0;
                Eaten(w, 1.6f);
                return true;
            }
            if (!_rig.InVR || !Can) return false;
            int n = Physics.OverlapSphereNonAlloc(tip, 0.055f, Near, Layers.ActorMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                int id = TargetOf(Near[i]);
                if (id < 0 || id == Game.Instance.MyId) continue;
                Hits(w, id, Near[i], tip, w.Damage);
                XRInputs.Buzz(Node, 0.8f, 0.1f);
                Eaten(w, 0.7f);
                return true;
            }
            return false;
        }

        void Eaten(Weapon w, float pause)
        {
            if (Loan == w.Id) { Lend(WeaponId.None, false); return; }
            _ready = false;
            _away = true;
            _awayUntil = Time.time + pause;
        }

        /// <summary>You let go of something you only borrowed: a cone, or snow off the ground. It flies the way your hand went.</summary>
        void LetFly()
        {
            var w = Weapons.Get(Loan);
            Vector3 v = _rig.InVR ? _rig.HandVelocity(Left) * 1.7f : _rig.AimRay.direction * w.Flies + Vector3.up * 1.5f;
            bool moved = !_rig.InVR || (v - _rig.Mover.Velocity).magnitude > 2.4f;
            // A cone you just let go of is back where you got it.
            if (moved || w.Id == WeaponId.Snowball)
            {
                Lobs++;
                Throw(w, PalmPoint + v.normalized * 0.12f, v + Vector3.up * 0.01f, Mathf.Max(0.5f, v.magnitude));
                XRInputs.Buzz(Node, 0.5f, 0.05f);
            }
            Lend(WeaponId.None, false);
        }

        /// <summary>A hand that closes on snow has a snowball in it.</summary>
        public bool Scoop(bool left, Vector3 hand)
        {
            var map = Game.Instance.Map;
            RaycastHit hit;
            if (map == null || !map.Snowy || !_rig.InVR || Loan != WeaponId.None || Current == ToolKind.Weapon || _rig.Stunned || _rig.Watching || _rig.Frozen) return false;
            if (!Physics.Raycast(hand + Vector3.up * 0.25f, Vector3.down, out hit, 0.45f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.5f) return false;
            Lend(WeaponId.Snowball, left);
            Sfx.Play(Sfx.Step, hand, 0.6f);
            Smear.Puff(hit.point + Vector3.up * 0.03f, Vector3.up, 5);
            return true;
        }

        /// <summary>The double barrel: two shells, then it takes a while. It throws you back.</summary>
        void Shell()
        {
            _rig.Push(-_rig.AimRay.direction * 5.5f);
            if (++_shells < 2) return;
            _shells = 0;
            _wait = 1.7f;
            StartCoroutine(Reload());
        }

        System.Collections.IEnumerator Reload()
        {
            yield return new WaitForSeconds(0.55f);
            Sfx.Play(Sfx.Unfold, PalmPoint, 0.6f);
            yield return new WaitForSeconds(0.6f);
            Sfx.Play(Sfx.Cock, PalmPoint, 0.8f);
        }

        /// <summary>The hammer comes down on the ground.</summary>
        bool Pounds(Vector3 tip, Vector3 vel)
        {
            if (_wait > 0f || vel.y > -5f) return false;
            RaycastHit hit;
            if (!Physics.Raycast(tip - vel.normalized * 0.3f, vel.normalized, out hit, 0.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.5f) return false;
            _wait = 0.8f;
            XRInputs.Buzz(Node, 1f, 0.2f);
            Game.Instance.Do(new NetAct { Kind = ActKind.Gadget, A = (int)WeaponId.WarHammer, P = Num.N(hit.point) });
            return true;
        }

        // ---------------------------------------------------------------- the "Weapon" (not weapon)

        /// <summary>Put it to your mouth. Take it away again and out it comes; keep the trigger down for rings.</summary>
        void Puff(bool held)
        {
            if (_model == null) return;
            Vector3 mouth, way;
            bool there = _rig.InVR ? Gadgets.Mouth(Game.Instance.MyId, out mouth, out way) && (_model.transform.TransformPoint(new Vector3(0, 0.087f, 0)) - mouth).magnitude < 0.12f : held;
            _rings = held && _rig.InVR;
            if (there)
            {
                if (_drawn <= 0f) Sfx.Note(Sfx.Hiss, _rig.HeadPosition, 0.16f, 1.5f);
                _drawn = Mathf.Min(4f, _drawn + Time.deltaTime);
                XRInputs.Buzz(Node, 0.12f, 0.03f);
                if (_drawn < 4f || Time.time < _coughAt) return;
                _coughAt = Time.time + 3f; // too much
                Exhale();
                Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 38, P = Num.N(_rig.HeadPosition) });
                return;
            }
            if (_drawn > 0f) Exhale();
        }
        bool _rings;

        float _pint = 1f, _gulp;
        Transform _beer, _foam;
        Vector3 _beerAt;
        /// <summary>A pint: hold it to your mouth and it goes down. Empty? Give it a moment and it's full again.</summary>
        void Sip(bool held)
        {
            if (_model == null) return;
            if (_beer == null || !_beer.IsChildOf(_model.transform))
            {
                _beer = Make.Find(_model.transform, "Amber_Beer");
                _foam = Make.Find(_model.transform, "Foam_Head");
                if (_beer == null || _foam == null) return;
                _beerAt = _beer.localScale;
            }
            Vector3 mouth, way;
            bool there = _rig.InVR ? Gadgets.Mouth(Game.Instance.MyId, out mouth, out way) && (_model.transform.TransformPoint(new Vector3(0, 0.095f, 0)) - mouth).magnitude < 0.15f : held;
            _gulp -= Time.deltaTime;
            if (there && _pint > 0f)
            {
                _pint -= Time.deltaTime / 7f;
                if (_gulp <= 0f)
                {
                    _gulp = 0.75f;
                    XRInputs.Buzz(Node, 0.2f, 0.05f);
                    Woozy.Drink(0.28f);
                    Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 61, B = Game.Instance.MyId, P = Num.N(_rig.HeadPosition), F = _pint });
                }
                if (_pint <= 0f) _pint = -0.6f; // the last drop: a while with an empty glass
            }
            else if (!there && _pint < 1f) _pint = Mathf.Min(1f, _pint + Time.deltaTime * (_pint <= 0f ? 0.06f : 0.02f));
            float full = Mathf.Clamp01(_pint);
            // Whichever way round the model came in: along the glass.
            Vector3 along = _beer.InverseTransformDirection(_model.transform.up), k = _beerAt;
            int axis = Mathf.Abs(along.x) > 0.7f ? 0 : Mathf.Abs(along.y) > 0.7f ? 1 : 2;
            k[axis] *= Mathf.Max(0.02f, full);
            _beer.localScale = k;

            _foam.position = _model.transform.TransformPoint(0, -0.0615f + 0.145f * full, 0);
            if (_foam.gameObject.activeSelf != full > 0.03f) _foam.gameObject.SetActive(full > 0.03f);
        }

        void Exhale()
        {
            float much = _drawn;
            _drawn = 0f;
            Vector3 mouth, way;
            if (much < 0.2f || !Gadgets.Mouth(Game.Instance.MyId, out mouth, out way)) return;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 32, B = Game.Instance.MyId, P = Num.N(mouth), Q = Num.N(way), F = much, S = _rings ? "o" : "" });
        }
    }
}
