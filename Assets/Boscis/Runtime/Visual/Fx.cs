using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Things everybody sees and hears: shots, booms, splats, ripped noses. Runs the same on every machine.</summary>
    public static class Fx
    {
        public static void Show(NetAct a)
        {
            Vector3 p = Num.U(a.P), q = Num.U(a.Q);
            var g = Game.Instance;
            switch (a.Kind)
            {
                case ActKind.Shot: Shot((WeaponId)a.A, p, q); break;
                case ActKind.Sound: Sfx.Play(Sfx.ByIndex(a.A), p, 0.9f); break;
                case ActKind.Explosion: Gore.Boom(p, Mathf.Clamp(a.F, 0.5f, 6f)); Shake(p, a.F * 3f); break;
                case ActKind.Fx:
                    if (a.A == 1) Gore.Burst(p, q.sqrMagnitude > 0.01f ? q : Vector3.up, 24);
                    else if (a.A == 2) { Gore.Burst(p, Vector3.up, 80); Gore.Dust(p, Vector3.up, 25); Sfx.Play(Sfx.Splat, p); }
                    else if (a.A == 3) { Gore.Burst(p, Vector3.up, 140); Sfx.Play(Sfx.Splat, p); Shake(p, 8f); }
                    else if (a.A == 4) { Gore.Splash(p); Sfx.Play(Sfx.Splash, p); }
                    else if (a.A == 5) { Gore.Dust(p, Vector3.up, 20); Sfx.Play(Sfx.Squeak, p, 0.6f); }
                    break;
                case ActKind.Ripped:
                {
                    var av = g.AvatarOf(a.A);
                    var part = (BodyPart)Mathf.Clamp(a.B, 0, 6);
                    if (av != null) av.LosePart(part);
                    if (a.A == g.MyId) { g.ShowHud(part == BodyPart.Half ? "YOU GOT RIPPED IN TWO!" : part == BodyPart.Head ? "MY HEAD!!" : part == BodyPart.Nose ? "MY NOSE!!" : part == BodyPart.LeftHand || part == BodyPart.RightHand ? "MY HAND!!" : "MY ARM!!", 2f); g.Player.Buzz(1f, 0.3f); }
                    break;
                }
                case ActKind.Finisher: FinisherStage.Play(a.A, a.B, (Ability)(int)a.F); break;
                case ActKind.HudAll: g.ShowHud(a.S, a.F); break;
                case ActKind.Attach:
                {
                    var t = NetThing.Get(a.A);
                    var look = t != null ? t.Look : g.AvatarOf(a.A) != null ? g.AvatarOf(a.A).Monster : null;
                    if (look != null) look.ThrowVine(p, a.F);
                    Sfx.Play(Sfx.Squeak, p);
                    break;
                }
                case ActKind.Kill:
                {
                    var av = g.AvatarOf(a.A);
                    Vector3 at = av != null ? av.Body.position + Vector3.down * 0.25f : p;
                    Gore.Burst(at, Vector3.up, 80);
                    Sfx.Play(Sfx.Splat, at);
                    break;
                }
                case ActKind.MimicSpeak: Voice.Mimic(a.A, p); break;
            }
        }

        static void Shake(Vector3 at, float reach)
        {
            var r = Game.Instance.Player;
            float d = Vector3.Distance(r.HeadPosition, at);
            if (d < reach) r.Buzz(1f - d / reach, 0.2f);
        }

        static void Shot(WeaponId w, Vector3 from, Vector3 to)
        {
            switch (w)
            {
                case WeaponId.None: Sfx.Play(Sfx.Pew, from, 0.6f); Tracer.Show(from, to, 0.02f, "Glow"); return;
                case WeaponId.Launcher: Sfx.Play(Sfx.BigShot, from); Rocket.Launch(from, to); return;
                case WeaponId.BananaGun:
                    Sfx.Play(Sfx.Pew, from, 0.8f);
                    Rocket.Banana(from, to);
                    return;
                case WeaponId.Shotgun:
                    Sfx.Play(Sfx.BigShot, from);
                    float len = Vector3.Distance(from, to);
                    for (int i = 0; i < 7; i++) Tracer.Show(from, to + Random.insideUnitSphere * len * 0.08f, 0.012f, "NightGlow");
                    break;
                case WeaponId.Sniper: Sfx.Play(Sfx.BigShot, from); Tracer.Show(from, to, 0.035f, "Light"); break;
                default: Sfx.Play(Sfx.Shot, from, w == WeaponId.Minigun ? 0.5f : 0.85f); Tracer.Show(from, to, 0.014f, "NightGlow"); break;
            }
            Flash.Show(from, 0.22f);
            Gore.Dust(to, (from - to).normalized, 4);
        }
    }

    /// <summary>A bullet's streak.</summary>
    public class Tracer : MonoBehaviour
    {
        float _t = 0.09f, _w;
        public static void Show(Vector3 a, Vector3 b, float width, string mat)
        {
            var go = Make.Shape(PrimitiveType.Cube, GameMap.Loose, "Tracer", Vector3.zero, Vector3.one, mat);
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.01f) d = Vector3.up * 0.1f;
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(d);
            go.transform.localScale = new Vector3(width, width, d.magnitude);
            go.layer = Layers.Actor;
            go.AddComponent<Tracer>()._w = width;
        }
        void Update()
        {
            _t -= Time.deltaTime;
            if (_t <= 0f) { Destroy(gameObject); return; }
            var s = transform.localScale;
            s.x = s.y = _w * _t / 0.09f;
            transform.localScale = s;
        }
    }

    /// <summary>Slow shots you can see coming (rockets and bananas). Only for show: the shooter's machine decides what they hit.</summary>
    public class Rocket : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time;
        bool _banana;
        public static void Launch(Vector3 a, Vector3 b) => Make(a, b, false, 38f);
        public static void Banana(Vector3 a, Vector3 b) => Make(a, b, true, 55f);
        static void Make(Vector3 a, Vector3 b, bool banana, float speed)
        {
            var go = new GameObject("Shot");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = a;
            if (banana) Boscis.Make.Model("Banana", go.transform);
            else { Boscis.Make.Shape(PrimitiveType.Sphere, go.transform, "Shell", Vector3.zero, new Vector3(0.12f, 0.12f, 0.24f), "Olive"); Boscis.Make.Shape(PrimitiveType.Sphere, go.transform, "Fire", new Vector3(0, 0, -0.16f), Vector3.one * 0.12f, "NightGlow"); }
            Layers.SetRecursive(go, Layers.Actor);
            var r = go.AddComponent<Rocket>();
            r._a = a; r._b = b; r._banana = banana;
            r._time = Mathf.Max(0.03f, Vector3.Distance(a, b) / speed);
            if ((b - a).sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(b - a);
        }
        void Update()
        {
            _t += Time.deltaTime / _time;
            transform.position = Vector3.Lerp(_a, _b, _t);
            if (_banana) transform.Rotate(900f * Time.deltaTime, 0, 0, Space.Self);
            if (_t < 1f) return;
            if (_banana) Gore.Dust(_b, (_a - _b).normalized, 5);
            Destroy(gameObject);
        }
    }
}
