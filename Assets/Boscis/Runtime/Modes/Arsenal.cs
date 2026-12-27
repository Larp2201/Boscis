using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What the stranger weapons do to people. Only the host runs this.</summary>
    public abstract partial class ModeController
    {
        sealed class Burning { public Actor Who, By; public MonsterBot Beast; public float Until, Next; public int Id; }
        readonly List<Burning> _burning = new List<Burning>();
        /// <summary>For the automatic playtest: how often something burned, froze, was pulled or fell into a hole.</summary>
        public static int Burned, Frozen_, Pulled, Holed;

        /// <summary>Does this draw blood?</summary>
        static bool Wet(WeaponId w) => w != WeaponId.IceCream && w != WeaponId.Snowball && w != WeaponId.Flamer && w != WeaponId.FreezeGun && w != WeaponId.Vape && w != WeaponId.Beer && w != WeaponId.RubberChicken && w != WeaponId.PlungerGun && w != WeaponId.BigFish && w != WeaponId.BlackHole;

        /// <summary>Something else that happens when it hits.</summary>
        void After(WeaponId with, Actor by, MonsterBot beast, Actor target, Vector3 way)
        {
            var w = Weapons.Get(with);
            if (w == null) return;
            if (with == WeaponId.Flamer) Burn(by, beast, target);
            if (with == WeaponId.FreezeGun)
            {
                Frozen_++;
                if (beast != null) { beast.Stun(3f); G.Emit(new NetAct { Kind = ActKind.Fx, A = 31, B = beast.Thing.Id, F = 3f }); }
                else if (target != null && target.Alive && !target.InFilm && Time.time >= target.StunAt) { Perks.StunActor(target, 3f); G.Emit(new NetAct { Kind = ActKind.Fx, A = 31, B = target.Id, F = 3f }); }
            }
            if (w.Shove <= 0f || target == null || by == null) return;
            way.y = 0f;
            target.Push(way.normalized * w.Shove + Vector3.up * w.Shove * 0.38f);
        }

        void Burn(Actor by, MonsterBot beast, Actor target)
        {
            int id = beast != null ? beast.Thing.Id : target != null ? target.Id : -1;
            if (id < 0 || target != null && !target.Alive) return;
            var b = _burning.FirstOrDefault(x => x.Id == id);
            if (b == null) { _burning.Add(b = new Burning { Id = id, Who = target, Beast = beast, Next = Time.time + 0.6f }); Burned++; }
            b.By = by;
            if (b.Until < Time.time + 2f) { b.Until = Time.time + 3f; G.Emit(new NetAct { Kind = ActKind.Fx, A = 30, B = id, F = 3f }); }
        }

        void Fires()
        {
            for (int i = _burning.Count - 1; i >= 0; i--)
            {
                var b = _burning[i];
                bool gone = b.Who != null ? b.Who.Gone || !b.Who.Alive : b.Beast == null || b.Beast.Dead;
                if (gone || Time.time > b.Until) { _burning.RemoveAt(i); continue; }
                if (Time.time < b.Next) continue;
                b.Next = Time.time + 0.5f;
                if (b.Beast != null) b.Beast.Hurt(6, b.By);
                else if (b.By == null || CanHurt(b.By, b.Who)) Hurt(b.By, b.Who, 4);
            }
        }

        /// <summary>A gadget did something: the harpoon has somebody, the hammer hit the ground, or a black hole opens.</summary>
        public void Gadget(Actor who, int what, int targetId, Vector3 at, Vector3 way)
        {
            switch ((WeaponId)what)
            {
                case WeaponId.Harpoon:
                {
                    if (Time.time < who.PerkAt) return;
                    var t = G.FindActor(targetId);
                    if (t == null || !t.Alive || t == who || t.InFilm || !CanShove(who, t)) return;
                    Vector3 d = who.Body - t.Body;
                    if (d.sqrMagnitude > 45f * 45f) return;
                    Pulled++;
                    t.Push(d.normalized * Mathf.Min(16f, 4f + d.magnitude * 0.8f) + Vector3.up * 2.5f);
                    return;
                }
                case WeaponId.WarHammer:
                    if ((at - who.Body).sqrMagnitude > 16f || Time.time < _pound) return;
                    _pound = Time.time + 0.5f;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 6, F = 3.2f, P = Num.N(at) });
                    foreach (var a in Actors.ToList())
                    {
                        Vector3 d = a.Body - at;
                        if (a == who || !a.Alive || a.InFilm || d.magnitude > 3.4f || !CanShove(who, a)) continue;
                        a.Push(new Vector3(d.x, 0, d.z).normalized * 5f + Vector3.up * 4.5f);
                        if (CanHurt(who, a)) Hurt(who, a, 18);
                    }
                    foreach (var m in Monsters.ToList()) if (m != null && !m.Dead && (m.transform.position - at).magnitude < 3.4f) m.Hurt(25, who, -1, (m.transform.position - at).normalized * 3f);
                    if (Wrecks.Now != null) Wrecks.Now.Hit(at, Vector3.zero, 1.2f);
                    return;
                case WeaponId.BlackHole:
                    if (_holes >= 2) return;
                    StartCoroutine(Swallow(who, at));
                    return;
            }
        }
        float _pound;
        int _holes;

        IEnumerator Swallow(Actor by, Vector3 at)
        {
            const float Long = 3.6f, Reach = 9f;
            _holes++;
            Holed++;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 33, F = Long, P = Num.N(at) });
            float until = Time.time + Long;
            var near = new Collider[48];
            while (Time.time < until)
            {
                foreach (var a in Actors.ToList())
                {
                    if (a.Gone || !a.Alive || a.InFilm || Time.time < a.ClearUntil || a != by && !CanShove(by, a)) continue;
                    Vector3 d = at - a.Body;
                    float far = d.magnitude;
                    if (far > Reach || far > 1.5f && Physics.Linecast(at, a.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    a.Push(d.normalized * Mathf.Lerp(2.6f, 0.8f, far / Reach) + Vector3.up * 0.5f);
                    if (far < 1.1f && a != by && CanHurt(by, a)) Hurt(by, a, 9);
                }
                foreach (var m in Monsters.ToList()) if (m != null && !m.Dead && (m.transform.position + Vector3.up - at).magnitude < 3f) m.Hurt(8, by);
                int n = Physics.OverlapSphereNonAlloc(at, Reach, near, Layers.AllButPlayer, QueryTriggerInteraction.Ignore);
                var done = new HashSet<Rigidbody>();
                for (int i = 0; i < n; i++)
                {
                    var body = near[i].attachedRigidbody;
                    if (body == null || body.isKinematic || !done.Add(body)) continue;
                    Vector3 d = at - body.worldCenterOfMass;
                    body.AddForce(d.normalized * Mathf.Lerp(3f, 0.9f, d.magnitude / Reach) + Vector3.up * 0.7f, ForceMode.VelocityChange);
                }
                yield return new WaitForSeconds(0.14f);
            }
            _holes--;
            Boom(by, at, 45, 2.6f);
        }
    }
}
