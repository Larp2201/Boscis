using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The one special thing every monster can do (what they are: Monsters in Core/Catalog.cs). Runs on the host, and is the same
    /// whether a player or a bot is the monster. The Statue's is always on (faster while nobody looks) and Bun-Bun's is hatching;
    /// those two live with the modes and MonsterBot.
    /// </summary>
    public static class Perks
    {
        static Game G => Game.Instance;

        /// <summary>Who's using it: a player playing a monster, or a monster bot.</summary>
        public struct User
        {
            public int Id;
            public Actor Actor;
            public MonsterBot Bot;
            public Vector3 Eye, Body, Feet;
            public static User Of(Actor a) => new User { Id = a.Id, Actor = a, Eye = a.Head, Body = a.Body, Feet = a.Feet };
            public static User Of(MonsterBot b) => new User { Id = b.Thing.Id, Bot = b, Eye = b.transform.position + Vector3.up * 1.5f, Body = b.transform.position + Vector3.up, Feet = b.transform.position };
        }

        static void Sound(int which, Vector3 at) => G.Emit(new NetAct { Kind = ActKind.Sound, A = which, P = Num.N(at) });
        static IEnumerable<Actor> Others(ModeController m, User u, float reach)
            => m.Actors.Where(a => a != u.Actor && a.Alive && (a.Body - u.Body).sqrMagnitude < reach * reach).ToList();
        static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, Layers.WorldMask, QueryTriggerInteraction.Ignore);

        /// <summary>Do it. False = there was nobody to do it to, so it doesn't cost anything.</summary>
        public static bool Use(ModeController m, User u, MonsterKind kind, Vector3 aim)
        {
            aim = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector3.forward;
            switch (kind)
            {
                case MonsterKind.Brute:
                    Slam(m, u, u.Feet, 5.5f, 8f, 0);
                    foreach (var a in Others(m, u, 5.5f)) a.Boost(0.45f, 2.5f);
                    return true;

                case MonsterKind.Crawler:
                    Sound(3, u.Body);
                    Vector3 jump = new Vector3(aim.x, 0, aim.z).normalized * 10f + Vector3.up * (4.2f + Mathf.Max(0f, aim.y) * 3f);
                    if (u.Actor != null) u.Actor.Push(jump); else u.Bot.Leap(jump);
                    return true;

                case MonsterKind.Mimic:
                {
                    var face = Others(m, u, 30f).OrderBy(a => (a.Body - u.Body).sqrMagnitude).FirstOrDefault();
                    if (face == null) { if (u.Actor != null) u.Actor.Hud("Nobody near enough to copy", 1f); return false; }
                    G.Emit(new NetAct { Kind = ActKind.Copy, A = u.Id, B = face.Id });
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 5, P = Num.N(u.Body) });
                    if (u.Actor != null) u.Actor.Hud($"You look just like {face.Name}", 2f);
                    return true;
                }

                case MonsterKind.Wilt:
                {
                    var victim = Others(m, u, 12f).Where(a => Vector3.Dot(aim, (a.Body - u.Eye).normalized) > 0.85f && Clear(u.Eye, a.Body))
                        .OrderBy(a => (a.Body - u.Body).sqrMagnitude).FirstOrDefault();
                    if (victim == null) { if (u.Actor != null) u.Actor.Hud("Aim your vine at a monkey", 1f); return false; }
                    MonsterBot.Vine(u.Id, u.Feet, victim);
                    return true;
                }

                case MonsterKind.OreGolem:
                {
                    // A rock flies where it was aimed; whoever's near where it lands goes flying too.
                    RaycastHit hit;
                    Vector3 from = u.Eye + aim * 0.7f + Vector3.up * 0.3f;
                    Vector3 to = Physics.Raycast(u.Eye, aim, out hit, 26f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : u.Eye + aim * 26f;
                    foreach (var a in Others(m, u, 26f).OrderBy(a => (a.Body - u.Body).sqrMagnitude))
                        if (Vector3.Dot(aim, (a.Body - u.Eye).normalized) > 0.985f && Clear(u.Eye, a.Body)) { to = a.Body; break; }
                    float time = Vector3.Distance(from, to) / 20f;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 7, P = Num.N(from), Q = Num.N(to), F = time });
                    m.StartCoroutine(Land(m, u, to, time));
                    return true;
                }

                case MonsterKind.Swarm:
                    Sound(11, u.Body);
                    if (u.Actor != null) { u.Actor.Boost(2f, 3f); } else u.Bot.Boost(1.8f, 3f);
                    return true;

                case MonsterKind.Hollow:
                    Sound(12, u.Eye);
                    G.Emit(new NetAct { Kind = ActKind.LightsOut, P = Num.N(u.Body), F = 16f, A = 5 });
                    foreach (var a in Others(m, u, 16f)) { a.Boost(0.5f, 4f); }
                    return true;

                case MonsterKind.Gnash:
                    Sound(18, u.Eye);
                    if (u.Actor != null) u.Actor.Echo(4f); // only for people: the one in the cave just hunts
                    return true;

                case MonsterKind.Sporeback:
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 23, P = Num.N(u.Body), F = 4.5f });
                    m.StartCoroutine(Choke(m, u, u.Body));
                    return true;

                case MonsterKind.Shard:
                {
                    RaycastHit hit;
                    Vector3 to = Physics.Raycast(u.Eye, aim, out hit, 16f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point - aim * 0.2f : u.Eye + aim * 16f;
                    foreach (var a in Others(m, u, 16f).OrderBy(a => (a.Body - u.Body).sqrMagnitude))
                        if (Vector3.Dot(aim, (a.Body - u.Eye).normalized) > 0.96f && Clear(u.Eye, a.Body)) { to = a.Feet + Vector3.up * 0.3f; break; }
                    if (Physics.Raycast(to + Vector3.up * 0.2f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) to = hit.point;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 24, P = Num.N(u.Feet), Q = Num.N(to) });
                    m.StartCoroutine(Spike(m, u, to, 0.25f + Vector3.Distance(u.Feet, to) / 18f));
                    return true;
                }

                case MonsterKind.Cinder:
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 25, B = u.Id, P = Num.N(u.Eye + aim * 0.4f), Q = Num.N(aim), F = 1.4f });
                    m.StartCoroutine(Burn(m, u, aim));
                    return true;

                case MonsterKind.Umbra:
                    Sound(20, u.Body);
                    G.Emit(new NetAct { Kind = ActKind.LightsOut, P = Num.N(u.Body), F = 60f, A = 7 });
                    return true;

                case MonsterKind.Stitches:
                {
                    var victim = Aimed(m, u, aim, 14f);
                    if (victim == null) { if (u.Actor != null) u.Actor.Hud("Aim your needle at a monkey", 1f); return false; }
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 44, B = u.Id, P = Num.N(u.Eye + aim * 0.6f), Q = Num.N(victim.Body), F = 2.4f });
                    victim.Boost(0.04f, 2.3f);
                    victim.Ouch();
                    m.Hit(u.Actor, victim.Id, 10, victim.Body, WeaponId.None);
                    return true;
                }

                case MonsterKind.Longneck:
                {
                    var victim = Aimed(m, u, aim, 8.5f);
                    if (victim == null) { if (u.Actor != null) u.Actor.Hud("Aim at a monkey", 1f); return false; }
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 45, B = u.Id, P = Num.N(victim.Body), F = 0.75f });
                    m.StartCoroutine(Snap(m, u, victim));
                    return true;
                }

                case MonsterKind.Clown:
                {
                    RaycastHit hit;
                    Vector3 from = u.Eye + aim * 0.7f, to = Physics.Raycast(u.Eye, aim, out hit, 20f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point - aim * 0.2f : u.Eye + aim * 20f;
                    var near = Aimed(m, u, aim, 20f);
                    if (near != null) to = near.Body;
                    float time = 0.25f + Vector3.Distance(from, to) / 13f;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 46, B = Random.Range(0, 5), P = Num.N(from), Q = Num.N(to), F = time });
                    m.StartCoroutine(Burst(m, u, to, time));
                    return true;
                }

                case MonsterKind.Diver:
                {
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 47, P = Num.N(u.Feet), F = 10f });
                    foreach (var a in Others(m, u, 10f))
                    {
                        Vector3 d = u.Feet - a.Feet;
                        if (d.magnitude < 1.2f) continue;
                        d.y = 0;
                        a.Push(d.normalized * Mathf.Clamp(d.magnitude * 1.25f, 3f, 10f) + Vector3.up * 2.2f);
                    }
                    return true;
                }

                case MonsterKind.Conductor:
                {
                    var flat = new Vector3(aim.x, 0, aim.z);
                    flat = flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.forward;
                    Vector3 from = u.Feet - flat * 7f, to = u.Feet + flat * 21f;
                    const float time = 1.5f;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 48, P = Num.N(from), Q = Num.N(to), F = time });
                    m.StartCoroutine(Train(m, u, from, to, time));
                    return true;
                }

                case MonsterKind.Bacteria:
                {
                    RaycastHit hit;
                    Vector3 to = Physics.Raycast(u.Eye, aim, out hit, 14f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point - aim * 0.2f : u.Eye + aim * 14f;
                    var near = Aimed(m, u, aim, 14f);
                    if (near != null) to = near.Feet + Vector3.up * 0.3f;
                    if (Physics.Raycast(to + Vector3.up * 0.2f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) to = hit.point;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 49, P = Num.N(to), F = 2.4f });
                    m.StartCoroutine(Roots(m, u, to));
                    return true;
                }

                case MonsterKind.Partygoer:
                {
                    Sound(25, u.Eye); // it laughs
                    // The nearest ones each get a balloon of their own, the rest go wherever they like.
                    var guests = Others(m, u, 15f).OrderBy(a => (a.Body - u.Body).sqrMagnitude).Take(4).ToList();
                    float turn = Random.Range(0f, 360f);
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 from = u.Eye + Quaternion.Euler(0, turn + i * 51f, 0) * Vector3.forward * 0.6f, way = Quaternion.Euler(0, turn + i * 51f, 0) * Vector3.forward, to = i < guests.Count ? guests[i].Body : u.Body + way * Random.Range(4f, 9f);
                        RaycastHit hit;
                        Vector3 d = to - from;
                        if (Physics.Raycast(from, d.normalized, out hit, d.magnitude, Layers.WorldMask, QueryTriggerInteraction.Ignore)) to = hit.point - d.normalized * 0.4f;
                        float time = Mathf.Clamp(Vector3.Distance(from, to) / 2.4f, 1f, 6f);
                        int id = ++_balloons;
                        G.Emit(new NetAct { Kind = ActKind.Fx, A = 66, B = id, P = Num.N(from), Q = Num.N(to), F = time });
                        m.StartCoroutine(Party(m, u, id, from, to, time));
                    }
                    return true;
                }

                case MonsterKind.Wyrm:
                    Sound(20, u.Body);
                    G.Emit(new NetAct { Kind = ActKind.LightsOut, P = Num.N(u.Body), F = 24f, A = 6 });
                    foreach (var a in Others(m, u, 24f)) { a.Boost(0.6f, 3f); Sound(20, a.Head + Random.onUnitSphere * 0.5f); }
                    return true;

                case MonsterKind.Lurch:
                    Sound(12, u.Eye);
                    if (u.Actor != null) u.Actor.Boost(1.8f, 4f); else u.Bot.Boost(1.5f, 4f);
                    return true;

                case MonsterKind.Krampus:
                {
                    Sound(3, u.Eye);
                    var who = Others(m, u, 11f).Where(a => Vector3.Dot((a.Body - u.Eye).normalized, aim) > 0.75f && !Physics.Linecast(u.Eye, a.Body, Layers.WorldMask, QueryTriggerInteraction.Ignore)).OrderBy(a => (a.Body - u.Body).sqrMagnitude).FirstOrDefault();
                    if (who == null) return false;
                    G.Emit(new NetAct { Kind = ActKind.Fx, A = 64, P = Num.N(u.Eye), Q = Num.N(who.Body), F = 0.7f });
                    Vector3 pull = u.Body - who.Body;
                    who.Push(pull.normalized * Mathf.Clamp(pull.magnitude * 1.2f, 3f, 9f) + Vector3.up * 2.5f);
                    return true;
                }

                case MonsterKind.Wendigo:
                    Sound(12, u.Eye);
                    foreach (var a in Others(m, u, 20f)) { a.Boost(0.35f, 1.6f); G.Emit(new NetAct { Kind = ActKind.Fx, A = 51, P = Num.N(a.Feet), F = 1.6f }); }
                    return true;

                case MonsterKind.Warden:
                {
                    Sound(17, u.Body);
                    var spots = Others(m, u, 24f).OrderBy(a => (a.Body - u.Body).sqrMagnitude).Take(3).Select(a => a.Feet).ToList();
                    while (spots.Count < 3) { Vector2 r = Random.insideUnitCircle.normalized * Random.Range(4f, 10f); spots.Add(u.Feet + new Vector3(r.x, 0, r.y)); }
                    foreach (var s in spots)
                    {
                        RaycastHit hit;
                        Vector3 at = Physics.Raycast(s + Vector3.up * 1.2f, Vector3.down, out hit, 8f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : s;
                        G.Emit(new NetAct { Kind = ActKind.Fx, A = 51, P = Num.N(at), F = 1.1f });
                        m.StartCoroutine(Strike(m, u, at, 1.1f));
                    }
                    return true;
                }
            }
            return false;
        }

        /// <summary>The nearest one you're looking at.</summary>
        static Actor Aimed(ModeController m, User u, Vector3 aim, float reach)
            => Others(m, u, reach).Where(a => Vector3.Dot(aim, (a.Body - u.Eye).normalized) > 0.87f && Clear(u.Eye, a.Body)).OrderBy(a => (a.Body - u.Body).sqrMagnitude).FirstOrDefault();

        /// <summary>Whoever is this near gets hurt and thrown.</summary>
        static void Blow(ModeController m, User u, Vector3 at, float reach, float push, float up, int hurt)
        {
            foreach (var a in m.Actors.ToList())
            {
                Vector3 d = a.Body - at;
                if (a == u.Actor || !a.Alive || d.magnitude > reach) continue;
                a.Push(new Vector3(d.x, 0, d.z).normalized * push + Vector3.up * up);
                a.Ouch();
                m.Hit(u.Actor, a.Id, hurt, a.Body, WeaponId.None);
            }
        }

        static System.Collections.IEnumerator Snap(ModeController m, User u, Actor victim)
        {
            yield return new WaitForSeconds(0.33f);
            if (!victim.Alive || (victim.Body - u.Body).magnitude > 11f) yield break;
            Vector3 d = u.Feet - victim.Feet;
            victim.Push(d.normalized * Mathf.Clamp(d.magnitude, 2f, 7f) + Vector3.up * 2f);
            victim.Ouch();
            m.Hit(u.Actor, victim.Id, 24, victim.Body, WeaponId.None);
        }

        static System.Collections.IEnumerator Burst(ModeController m, User u, Vector3 at, float after)
        {
            yield return new WaitForSeconds(after);
            Blow(m, u, at, 3.4f, 9f, 6.5f, 22);
        }

        static int _balloons;
        /// <summary>A balloon on its way: whoever it touches has to dance. Under a table you're fine.</summary>
        static System.Collections.IEnumerator Party(ModeController m, User u, int id, Vector3 from, Vector3 to, float time)
        {
            for (float t = 0f; t < time; t += 0.1f)
            {
                yield return new WaitForSeconds(0.1f);
                if (t > 0.3f && Others(m, u, 30f).Any(a => (a.Body - PartyBalloon.At(from, to, t / time)).sqrMagnitude < 0.8f * 0.8f)) { to = PartyBalloon.At(from, to, t / time); break; }
            }
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 67, B = id, P = Num.N(to) });
            foreach (var a in Others(m, u, 30f))
                if ((a.Body - to).sqrMagnitude < 2.2f * 2.2f && !MonsterBot.UnderSomething(a)) { a.Boost(0.3f, 3.5f); a.Push(Vector3.up * 3.2f + Random.insideUnitSphere * 1.5f); }
        }

        static System.Collections.IEnumerator Strike(ModeController m, User u, Vector3 at, float after)
        {
            yield return new WaitForSeconds(after);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 38, P = Num.N(at + Vector3.up * 14f), Q = Num.N(at) });
            Blow(m, u, at + Vector3.up * 0.5f, 1.9f, 5f, 5f, 34);
        }

        static System.Collections.IEnumerator Train(ModeController m, User u, Vector3 from, Vector3 to, float time)
        {
            var hit = new HashSet<Actor>();
            for (float t = 0f; t < time; t += 0.05f)
            {
                Vector3 at = Vector3.Lerp(from, to, t / time) + Vector3.up, way = (to - from).normalized;
                foreach (var a in m.Actors.ToList())
                {
                    if (a == u.Actor || !a.Alive || hit.Contains(a) || (a.Body - at).magnitude > 2.1f) continue;
                    hit.Add(a);
                    a.Push(way * 11f + Vector3.up * 5f);
                    a.Ouch();
                    m.Hit(u.Actor, a.Id, 38, a.Body, WeaponId.None);
                }
                yield return new WaitForSeconds(0.05f);
            }
        }

        static System.Collections.IEnumerator Roots(ModeController m, User u, Vector3 at)
        {
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(0.7f);
                foreach (var a in m.Actors.ToList())
                    if (a != u.Actor && a.Alive && (a.Feet - at).sqrMagnitude < 2.6f * 2.6f) { a.Boost(0.2f, 1f); a.Ouch(); m.Hit(u.Actor, a.Id, 8, a.Body, WeaponId.None); }
            }
        }

        /// <summary>The cloud stays a while: whoever is in it gets slow.</summary>
        static System.Collections.IEnumerator Choke(ModeController m, User u, Vector3 at)
        {
            for (int i = 0; i < 4; i++)
            {
                foreach (var a in m.Actors.ToList())
                    if (a != u.Actor && a.Alive && (a.Body - at).sqrMagnitude < 4.5f * 4.5f) { a.Boost(0.5f, 1.6f); if (i % 2 == 0) { a.Ouch(); m.Hit(u.Actor, a.Id, 6, a.Body, WeaponId.None); } }
                yield return new WaitForSeconds(0.8f);
            }
        }

        static System.Collections.IEnumerator Spike(ModeController m, User u, Vector3 at, float after)
        {
            yield return new WaitForSeconds(after);
            foreach (var a in m.Actors.ToList())
            {
                Vector3 d = a.Feet - at;
                if (a == u.Actor || !a.Alive || Mathf.Abs(d.y) > 1.8f || new Vector2(d.x, d.z).magnitude > 1.5f) continue;
                a.Push(new Vector3(d.x, 0, d.z).normalized * 3f + Vector3.up * 6f);
                a.Ouch();
                m.Hit(u.Actor, a.Id, 30, a.Body, WeaponId.None);
            }
        }

        static System.Collections.IEnumerator Burn(ModeController m, User u, Vector3 aim)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 eye = u.Actor != null ? u.Actor.Head : u.Bot != null ? u.Bot.transform.position + Vector3.up * 1.7f : u.Eye;
                foreach (var a in m.Actors.ToList())
                {
                    Vector3 d = a.Body - eye;
                    if (a == u.Actor || !a.Alive || d.magnitude > 5.5f || Vector3.Dot(aim, d.normalized) < 0.86f || !Clear(eye, a.Body)) continue;
                    a.Push(new Vector3(aim.x, 0.15f, aim.z) * 2.2f);
                    a.Ouch();
                    m.Hit(u.Actor, a.Id, 11, a.Body, WeaponId.None);
                }
                yield return new WaitForSeconds(0.35f);
            }
        }

        static System.Collections.IEnumerator Land(ModeController m, User u, Vector3 at, float after)
        {
            yield return new WaitForSeconds(after);
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 8, P = Num.N(at) });
            foreach (var a in m.Actors.ToList())
            {
                if (a == u.Actor || !a.Alive || (a.Body - at).magnitude > 2.4f) continue;
                Vector3 d = a.Body - at;
                a.Push(new Vector3(d.x, 0, d.z).normalized * 6f + Vector3.up * 4.5f);
                a.Ouch();
                m.Hit(u.Actor, a.Id, 35, a.Body, WeaponId.None);
            }
        }

        /// <summary>A shockwave along the ground: everybody near it is thrown back. Monsters (if it's a monkey's) are stunned.</summary>
        public static void Slam(ModeController m, User u, Vector3 at, float reach, float power, int damage, float stun = 0f)
        {
            G.Emit(new NetAct { Kind = ActKind.Fx, A = 6, P = Num.N(at), F = reach });
            foreach (var a in m.Actors.ToList())
            {
                Vector3 d = a.Body - at;
                if (a == u.Actor || !a.Alive || d.magnitude > reach + 0.6f) continue;
                float k = Mathf.Lerp(1f, 0.45f, d.magnitude / reach);
                a.Push(new Vector3(d.x, 0, d.z).normalized * power * k + Vector3.up * (2f + power * 0.35f * k));
                if (damage > 0) m.Hit(u.Actor, a.Id, Mathf.RoundToInt(damage * k), a.Body, WeaponId.None);
                if (stun > 0f && IsMonster(a)) StunActor(a, stun);
            }
            foreach (var b in m.Monsters.ToList())
            {
                if (b == null || b == u.Bot || (b.transform.position + Vector3.up * 0.8f - at).magnitude > reach + 1f) continue;
                if (stun > 0f) b.Stun(stun);
                if (damage > 0) b.Hurt(damage, u.Actor);
            }
            foreach (var t in NetThing.All.Values)
                if (t != null && t.Body != null && !t.Body.isKinematic && (t.transform.position - at).magnitude < reach) t.Body.AddExplosionForce(power * 0.9f, at, reach * 1.3f, 0.5f, ForceMode.VelocityChange);
        }

        public static bool IsMonster(Actor a) => a.Look >= 1 && a.Look < 50;

        /// <summary>Somebody playing a monster got zapped. They can't be zapped again right away.</summary>
        public static void StunActor(Actor a, float seconds)
        {
            if (Time.time < a.StunAt) return;
            a.StunAt = Time.time + seconds + 2.5f;
            a.Stun(seconds);
            Shaking(a.Id, seconds);
        }

        /// <summary>Everybody sees it twitching.</summary>
        public static void Shaking(int id, float seconds) => G.Emit(new NetAct { Kind = ActKind.Scare, A = 1, B = id, F = seconds });
    }
}
