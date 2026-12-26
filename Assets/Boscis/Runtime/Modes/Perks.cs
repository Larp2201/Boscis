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
            }
            return false;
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
