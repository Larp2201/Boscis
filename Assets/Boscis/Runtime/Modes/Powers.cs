using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What the newer abilities do to everybody around you. Only the host runs this; how they feel: Player/Powers.cs, how they look: Visual/PowerShow.cs.</summary>
    public abstract partial class ModeController
    {
        readonly Dictionary<int, float> _powerAt = new Dictionary<int, float>();
        readonly Dictionary<int, bool> _throwNow = new Dictionary<int, bool>();
        /// <summary>For the automatic playtest: how many people (or things) a power got hold of.</summary>
        public static int Caught;

        public void Power(Actor who, int what, bool letGo, Vector3 at, Vector3 way)
        {
            if (!who.Alive || who.InFilm) return;
            if (letGo) { _throwNow[who.Id] = true; return; }
            float ready;
            if (_powerAt.TryGetValue(who.Id, out ready) && Time.time < ready) return;
            var a = Abilities.Clamp(what);
            if (way.sqrMagnitude < 0.01f) way = who.Forward;
            way.Normalize();
            switch (a)
            {
                case Ability.Clone:
                    who.DecoyUntil = Time.time + 5f;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 37, B = who.Id, F = 5f, P = Num.N(who.Feet), Q = Num.N(who.Forward) });
                    break;
                case Ability.ForceGrab: StartCoroutine(Lift(who, way)); break;
                case Ability.Lightning: Strike(who, way); break;
                case Ability.IceFloor:
                    if ((at - who.Body).sqrMagnitude > 26f * 26f) return;
                    StartCoroutine(Freeze(who, at));
                    break;
                case Ability.Magnet: StartCoroutine(Pull(who)); break;
                case Ability.Drone: Launch(who); break;
                default: return;
            }
            _powerAt[who.Id] = Time.time + 6f;
        }

        /// <summary>For the automatic playtest: drones that went off.</summary>
        public static int Drones;
        void Launch(Actor who)
        {
            Vector3 f = Vector3.ProjectOnPlane(who.HeadRot * Vector3.forward, Vector3.up);
            f = f.sqrMagnitude > 0.01f ? f.normalized : who.Forward;
            RaycastHit hit;
            // In front of you, or over you when there's a wall.
            bool wall = Physics.SphereCast(who.Head, 0.3f, f, out hit, 1.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            Vector3 at = wall ? who.Head + Vector3.up * 0.55f : who.Head + f * 1.1f;
            var go = Props.Build(SpawnItem.Drone, at, Quaternion.LookRotation(f).eulerAngles.y);
            go.transform.SetParent(GameMap.Loose, true);
            var thing = NetThing.Host(go, NetThing.Prop, (byte)SpawnItem.Drone);
            thing.Body = go.GetComponent<Rigidbody>();
            var car = go.GetComponent<Car>();
            car.Steered(who);
            who.Command(new NetAct { Kind = ActKind.Seat, A = thing.Id, B = -3 });
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(at) });
            StartCoroutine(Later(Abilities.Duration(Ability.Drone), () =>
            {
                if (car == null) return;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(car.transform.position) });
                Destroy(car.gameObject);
            }));
        }

        /// <summary>The red button on the remote. Where nobody can be hurt it only knocks people over.</summary>
        public void DroneBoom(Actor by, Vector3 at)
        {
            Drones++;
            if (Combat) { Boom(by, at, 90, 4.5f); return; }
            G.Emit(new NetAct { Kind = ActKind.Explosion, P = Num.N(at), F = 2.6f });
            if (by != null) Perks.Slam(this, Perks.User.Of(by), at, 4f, 9f, 0, 2f);
        }

        /// <summary>Whoever is closest to where you point, a bit of help included.</summary>
        void Pick(Actor who, Vector3 way, float reach, out Actor man, out MonsterBot beast, float wide = 13f)
        {
            man = null;
            beast = null;
            float best = wide;
            foreach (var a in Actors)
            {
                if (a == who || a.Gone || !a.Alive || a.InFilm || !CanShove(who, a)) continue;
                Vector3 d = a.Body - who.Head;
                float off = Vector3.Angle(d, way);
                if (d.magnitude > reach || off > best || Physics.Linecast(who.Head, a.Head, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                best = off;
                man = a;
            }
            foreach (var m in Monsters)
            {
                if (m == null || m.Dead) continue;
                Vector3 c = m.Thing.Centre, d = c - who.Head;
                float off = Vector3.Angle(d, way) * 0.7f;
                if (d.magnitude > reach || off > best || Physics.Linecast(who.Head, c, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                best = off;
                beast = m;
                man = null;
            }
        }

        /// <summary>Up you go. It hangs in front of whoever does this, until they throw it.</summary>
        IEnumerator Lift(Actor who, Vector3 way)
        {
            Actor man;
            MonsterBot beast;
            Pick(who, way, 16f, out man, out beast, 16f);
            Rigidbody thing = null;
            if (man == null)
            {
                float best = 16f;
                foreach (var t in NetThing.All.Values)
                {
                    if (t == null || t.Body == null || t.Body.isKinematic || t.Avatar != null) continue;
                    Vector3 d = t.Centre - who.Head;
                    float off = Vector3.Angle(d, way);
                    if (d.magnitude > 16f || off > best || Physics.Linecast(who.Head, t.Centre, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                    best = off;
                    thing = t.Body;
                }
            }
            if (man == null && thing == null) { who.Hud(beast != null ? "Too heavy" : "Nothing there to lift", 1f); yield break; }
            Caught++;
            _throwNow[who.Id] = false;
            float until = Time.time + Abilities.Duration(Ability.ForceGrab);
            float show = 0f;
            while (Time.time < until && who.Alive && !who.Gone && !_throwNow[who.Id])
            {
                if (man != null && (man.Gone || !man.Alive || man.InFilm) || man == null && thing == null) yield break;
                Vector3 want = who.Head + who.HeadRot * Vector3.forward * 3f + Vector3.up * 0.25f, now = man != null ? man.Body : thing.worldCenterOfMass;
                Vector3 v = Vector3.ClampMagnitude((want - now) * 5f, 13f);
                if (man != null) man.Push(v + Vector3.up * 1.2f);
                else { thing.linearVelocity = v; thing.angularVelocity = new Vector3(0.7f, 1.4f, 0.3f); }
                if (Time.time > show) { show = Time.time + 0.18f; G.Emit(new NetAct { Kind = ActKind.Fx, A = 34, B = who.Id, F = 0.3f, P = Num.N(now), S = "g" }); }
                yield return new WaitForSeconds(0.06f);
            }
            if (who.Gone) yield break;
            Vector3 off_ = who.HeadRot * Vector3.forward * 15f + Vector3.up * 3f;
            if (man != null && man.Alive && !man.Gone) man.Push(off_);
            else if (thing != null) thing.linearVelocity = off_ * 1.2f;
            G.Emit(new NetAct { Kind = ActKind.Sound, A = 29, P = Num.N(who.Head) });
        }

        /// <summary>Out of the sky, onto whoever you point at, and on to whoever stands next to them.</summary>
        void Strike(Actor who, Vector3 way)
        {
            Actor man;
            MonsterBot beast;
            Pick(who, way, 45f, out man, out beast, 15f);
            RaycastHit hit;
            Vector3 at = man != null ? man.Body : beast != null ? beast.Thing.Centre : Physics.Raycast(who.Head, way, out hit, 45f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : who.Head + way * 30f;
            Vector3 top = at + Vector3.up * 16f;
            if (Physics.Raycast(at + Vector3.up * 0.4f, Vector3.up, out hit, 16f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) top = hit.point;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 38, P = Num.N(top), Q = Num.N(at) });
            if (Wrecks.Now != null) Wrecks.Now.Hit(at, Vector3.down, 1f);
            var done = new HashSet<Actor> { who };
            if (beast != null) { beast.Stun(2f); beast.Hurt(45, who); Caught++; }
            for (int jump = 0; jump < 4; jump++)
            {
                if (man != null)
                {
                    done.Add(man);
                    Caught++;
                    Perks.StunActor(man, 1.4f);
                    if (CanHurt(who, man)) Hurt(who, man, jump == 0 ? 40 : 18);
                    at = man.Body;
                }
                var next = Actors.Where(a => !done.Contains(a) && a.Alive && !a.InFilm && CanShove(who, a) && (a.Body - at).magnitude < 5.5f).OrderBy(a => (a.Body - at).sqrMagnitude).FirstOrDefault();
                if (next == null) return;
                G.Emit(new NetAct { Kind = ActKind.Fx, A = 38, B = 1, P = Num.N(at), Q = Num.N(next.Body) });
                man = next;
            }
        }

        IEnumerator Freeze(Actor who, Vector3 at)
        {
            float seconds = Abilities.Duration(Ability.IceFloor) + 6f;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 39, B = who.Id, F = seconds, P = Num.N(at) });
            float until = Time.time + seconds;
            var slipped = new Dictionary<int, float>();
            while (Time.time < until)
            {
                foreach (var a in Actors.ToList())
                {
                    float wait;
                    // Players slide by themselves (Player/Powers.cs). Bots fall over.
                    if (a == who || !a.IsBot || a.Gone || !a.Alive || !IceRink.Under(a.Feet, at) || slipped.TryGetValue(a.Id, out wait) && Time.time < wait || !CanShove(who, a)) continue;
                    slipped[a.Id] = Time.time + 2.6f;
                    Caught++;
                    a.Push(a.Forward * 4f + Vector3.up * 1.6f);
                    a.Boost(0f, 1.1f);
                    G.Emit(new NetAct { Kind = ActKind.Sound, A = 29, P = Num.N(a.Feet) });
                }
                foreach (var m in Monsters.ToList()) if (m != null && !m.Dead && IceRink.Under(m.transform.position, at)) m.Boost(0.4f, 0.5f);
                yield return new WaitForSeconds(0.25f);
            }
        }

        /// <summary>Everything loose comes to you.</summary>
        IEnumerator Pull(Actor who)
        {
            const float Reach = 13f;
            float seconds = Abilities.Duration(Ability.Magnet), until = Time.time + seconds;
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 41, B = who.Id, F = seconds });
            var near = new Collider[64];
            while (Time.time < until && who.Alive && !who.Gone)
            {
                Vector3 to = who.Head + who.Forward * 1.1f;
                int n = Physics.OverlapSphereNonAlloc(to, Reach, near, Layers.AllButPlayer, QueryTriggerInteraction.Ignore);
                var done = new HashSet<Rigidbody>();
                for (int i = 0; i < n; i++)
                {
                    var body = near[i].attachedRigidbody;
                    if (body == null || body.isKinematic || !done.Add(body) || body.mass > 60f) continue;
                    Vector3 d = to - body.worldCenterOfMass;
                    Caught++;
                    // Close enough: it hangs around you instead of hitting you in the face.
                    body.linearVelocity = d.magnitude < 1.2f ? Vector3.Lerp(body.linearVelocity, Vector3.Cross(Vector3.up, d) * 2f, 0.5f) : Vector3.MoveTowards(body.linearVelocity, d.normalized * 9f + Vector3.up, 4f);
                }
                yield return new WaitForSeconds(0.1f);
            }
        }
    }
}
