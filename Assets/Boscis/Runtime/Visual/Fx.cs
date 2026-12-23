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
                case ActKind.Shot:
                    Shot((WeaponId)a.A, p, q);
                    if (a.B == g.MyId && g.Player.Tools.Loan != WeaponId.None) g.Player.Tools.Kicks();
                    break;
                case ActKind.Sound: Sfx.Play(Sfx.ByIndex(a.A), p, 0.9f); break;
                case ActKind.Explosion: Gore.Boom(p, Mathf.Clamp(a.F, 0.5f, 6f)); Shake(p, a.F * 3f); break;
                case ActKind.Fx:
                    if (a.A == 1) Gore.Burst(p, q.sqrMagnitude > 0.01f ? q : Vector3.up, 24);
                    else if (a.A == 10 || a.A == 11) Holes.Show(a.B, (WeaponId)(int)a.F, a.S, a.A == 11);
                    else if (a.A == 9) Bleed(NetThing.Get(a.B), p, q.sqrMagnitude > 0.01f ? q : Vector3.up);
                    else if (a.A == 2) { Gore.Burst(p, Vector3.up, 40); Lump.Throw(p, Vector3.up * 2f, 4, Save.Gore ? Inside.Flesh : Inside.Stuffing); Sfx.Play(Sfx.Splat, p); }
                    else if (a.A == 3) { Gore.Burst(p, Vector3.up, 55); Lump.Throw(p, Vector3.up * 3.5f, 6, Save.Gore ? Inside.Flesh : Inside.Stuffing); Sfx.Play(Sfx.Splat, p); Sfx.Play(Sfx.Rip, p); Shake(p, 8f); }
                    else if (a.A == 4) { Gore.Splash(p); Sfx.Play(Sfx.Splash, p); }
                    else if (a.A == 6) { Shock.Show(p, Mathf.Clamp(a.F, 1f, 8f)); Sfx.Play(Sfx.Slam, p); Shake(p, a.F * 2f); }
                    else if (a.A == 7) { Sfx.Play(Sfx.Growl, p); Boulder.Throw(p, q, Mathf.Clamp(a.F, 0.05f, 4f)); }
                    else if (a.A == 8) { Gore.Dust(p, Vector3.up, 30); Sfx.Play(Sfx.RockBreak, p); Shake(p, 6f); }
                    else if (a.A == 12) Headshot(a.B, p, q, a.F > 0.5f);
                    else if (a.A == 13) EchoMark.Ping(a.S, a.F);
                    else if (a.A == 15) { var board = Car.Of(NetThing.Get(a.B)); if (board != null) board.Show((Trick)Mathf.Clamp((int)a.F, 0, 6)); }
                    else if (a.A == 16) { var plane = Car.Of(NetThing.Get(a.B)); if (plane != null) plane.Scatter(p, q); }
                    else if (a.A == 17) { Sfx.Play(Sfx.Whoosh2, p, 0.9f); var kart = Car.Of(NetThing.Get(a.B)); if (kart != null && Game.Instance.Player.Car == kart) Game.Instance.ShowHud("BOOST!", 0.8f); }
                    else if (a.A == 14) Smack(p, q, a.F);
                    else if (a.A == 5) { Gore.Dust(p, Vector3.up, 20); Sfx.Play(Sfx.Squeak, p, 0.6f); }
                    break;
                case ActKind.Ripped:
                {
                    var thing = NetThing.Get(a.A);
                    if (LimbPart.Is((BodyPart)a.B)) { if (thing != null && thing.Look != null) Tear(thing, LimbPart.LimbOf((BodyPart)a.B)); break; }
                    var av = g.AvatarOf(a.A);
                    var part = (BodyPart)Mathf.Clamp(a.B, 0, 7);
                    bool body = thing != null && thing.Kind == NetThing.Corpse;
                    if (body) thing.Missing |= (byte)(1 << (int)part);
                    if (av != null) av.LosePart(part, body ? 99999f : MonkeyAvatar.GrowsBack);
                    if (a.A == g.MyId) g.Player.Buzz(1f, 0.3f);
                    break;
                }
                case ActKind.Say: if (a.B >= 0 && a.B <= (int)Line.Pip) Speech.Show(a.A, (Line)a.B, (int)a.F); break;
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
                    Gore.Burst(at, Vector3.up, 8);
                    Speech.Hush(a.A);
                    break;
                }
                case ActKind.LaserShow:
                    Sfx.Play(Sfx.Laser, p, 0.5f);
                    Tracer.Show(p, q, 0.055f, "Laser");
                    Tracer.Show(p, q, 0.02f, "Light");
                    Flash.Show(q, 0.16f);
                    Gore.Dust(q, (p - q).normalized, 2);
                    break;
                case ActKind.LightsOut:
                    if (g.Map != null && (g.Player.HeadPosition - p).magnitude < a.F) { g.Map.Lights.Flicker(0.5f); g.Map.Lights.Dim(Mathf.Clamp(a.A, 1, 12)); Sfx.Play(Sfx.Bang, g.Player.HeadPosition, 0.5f); }
                    break;
                case ActKind.Copy:
                {
                    var from = g.AvatarOf(a.B);
                    var t = NetThing.Get(a.A);
                    var on = t != null && t.Look != null ? t.Look.Monkey : g.AvatarOf(a.A);
                    if (from != null && on != null && from != on) on.Copy(from);
                    break;
                }
                case ActKind.Scare:
                    if (a.A == 1)
                    {
                        var t = NetThing.Get(a.B);
                        var look = t != null && t.Look != null ? t.Look : g.AvatarOf(a.B) != null ? g.AvatarOf(a.B).Monster : null;
                        if (look != null) look.Stun(a.F);
                        Sfx.Play(Sfx.Laser, look != null ? look.transform.position : p, 0.8f);
                    }
                    else if (a.B == g.MyId) g.Dread.Jump(Monsters.Clamp((int)a.F));
                    break;
                case ActKind.MimicSpeak: Voice.Mimic(a.A, p); break;
            }
        }

        /// <summary>A limb comes off a monster: what's in there sprays out of the hole.</summary>
        static void Tear(NetThing t, Limb l)
        {
            Vector3 at, way;
            Quaternion turn;
            t.Look.Where(l, out at, out way, out turn);
            var inside = Anatomy.Of(t.Beast);
            t.TornAt = Time.time;
            t.Look.SetLost(t.Look.Lost | Limbs.Bit(l), true);
            if (inside == Inside.Crystal || inside == Inside.Stone)
            {
                Gore.Spray(at, way, 30, inside);
                Lump.Throw(at, way * 1.5f, 4, inside, Anatomy.Skin(t.Beast), 0.8f);
                Sfx.Play(Sfx.RockBreak, at);
                Shake(at, 5f);
                return;
            }
            bool big = l == Limb.Head || l == Limb.Body;
            if (t.Beast != MonsterKind.Mimic) // a Mimic bleeds like the monkey it looks like
            {
                Gore.Spray(at, way, big ? 90 : 55, inside);
                Lump.Throw(at, way * 1.8f, l == Limb.Body ? 5 : big ? 3 : 2, inside, null, l == Limb.Body ? 1.3f : 0.9f);
                Sfx.Play(Sfx.Splat, at);
            }
            Sfx.Play(Sfx.Rip, at);
            Taffy.Pull(t.transform, at, big ? 0.15f : 0.085f, inside);
            Shake(at, 4f);
        }

        /// <summary>One in the head. A big gun takes the whole thing off.</summary>
        static void Headshot(int id, Vector3 at, Vector3 way, bool big)
        {
            if (way.sqrMagnitude < 0.01f) way = Vector3.up;
            Gore.Burst(at, way, big ? 120 : 60);
            Gore.Burst(at, Vector3.up, big ? 70 : 20);
            Sfx.Play(Sfx.Splat, at);
            if (!big) return;
            var av = Game.Instance.AvatarOf(id);
            if (av != null && !av.HideHead) av.LosePart(BodyPart.Head);
            Lump.Throw(at, way.normalized * 3.5f, 6, Save.Gore ? Inside.Flesh : Inside.Stuffing, null, 0.7f);
            Shake(at, 5f);
        }

        /// <summary>Somebody meets a wall.</summary>
        static void Smack(Vector3 at, Vector3 normal, float speed)
        {
            float k = Mathf.Clamp01((speed - 3f) / 11f);
            Sfx.Play(Sfx.Slam, at, 0.4f + k * 0.6f);
            if (k < 0.1f) return;
            Sfx.Play(Sfx.Splat, at);
            Gore.Burst(at + normal * 0.05f, normal, Mathf.RoundToInt(30 + 110 * k));
            Gore.Splat(at, normal, 0.5f + 1.1f * k);
            for (int i = 0; i < 2 + k * 6; i++)
            {
                RaycastHit hit;
                Vector3 off = Vector3.ProjectOnPlane(Random.insideUnitSphere, normal) * (0.5f + k);
                if (Physics.Raycast(at + normal * 0.25f + off, -normal, out hit, 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) Gore.Splat(hit.point, hit.normal, Random.Range(0.12f, 0.45f));
            }
            Lump.Throw(at + normal * 0.1f, normal * 2f, Mathf.RoundToInt(2 + 5 * k), Save.Gore ? Inside.Flesh : Inside.Stuffing, null, 0.8f);
            Shake(at, 4f + 6f * k);
        }

        static void Bleed(NetThing t, Vector3 at, Vector3 dir)
        {
            var inside = t != null && t.Kind == NetThing.Monster ? Anatomy.Of(t.Beast) : Save.Gore ? Inside.Flesh : Inside.Stuffing;
            Gore.Spray(at, dir, 16, inside);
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
                case WeaponId.Launcher: Sfx.Play(Sfx.Launch, from); Rocket.Launch(from, to); return;
                case WeaponId.BananaGun:
                    Sfx.Play(Sfx.Pew, from, 0.8f);
                    Rocket.Banana(from, to);
                    return;
                case WeaponId.Shotgun:
                    Sfx.Play(Sfx.Buckshot, from);
                    float len = Vector3.Distance(from, to);
                    for (int i = 0; i < 7; i++) Tracer.Show(from, to + Random.insideUnitSphere * len * 0.08f, 0.012f, "NightGlow");
                    break;
                case WeaponId.Sniper: Sfx.Play(Sfx.BigShot, from); Tracer.Show(from, to, 0.035f, "Light"); break;
                default: Sfx.Play(w == WeaponId.Minigun ? Sfx.Rattle : w == WeaponId.Revolver ? Sfx.Revolver : Sfx.Shot, from, w == WeaponId.Minigun ? 0.55f : 0.9f); Tracer.Show(from, to, 0.014f, "NightGlow"); break;
            }
            Flash.Show(from, 0.22f);
            Gore.Dust(to, (from - to).normalized, 4);
        }
    }

    /// <summary>A ring racing out over the floor.</summary>
    public class Shock : MonoBehaviour
    {
        float _t, _reach;
        public static void Show(Vector3 at, float reach)
        {
            var go = Make.Shape(PrimitiveType.Cylinder, GameMap.Loose, "Shock", Vector3.zero, new Vector3(0.1f, 0.03f, 0.1f), "Zone");
            go.transform.position = at + Vector3.up * 0.06f;
            go.layer = Layers.Actor;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Shock>()._reach = reach;
            for (int i = 0; i < 14; i++) { Vector3 d = Quaternion.Euler(0, i * 360f / 14f, 0) * Vector3.forward; Gore.Dust(at + d * reach * 0.35f + Vector3.up * 0.1f, d + Vector3.up * 0.3f, 3); }
        }
        void Update()
        {
            _t += Time.deltaTime / 0.35f;
            if (_t >= 1f) { Destroy(gameObject); return; }
            float r = Mathf.Sqrt(_t) * _reach * 2f;
            transform.localScale = new Vector3(r, 0.09f * (1f - _t), r);
        }
    }

    /// <summary>The Ore Golem's rock on its way over. The host decides who it hits.</summary>
    public class Boulder : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time;
        public static void Throw(Vector3 a, Vector3 b, float time)
        {
            var go = new GameObject("Boulder");
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = a;
            var rock = Make.Model("Boulder", go.transform);
            if (rock != null)
            {
                var size = Make.RenderBounds(rock.transform);
                rock.transform.localScale *= 0.85f / Mathf.Max(0.1f, Mathf.Max(size.size.x, Mathf.Max(size.size.y, size.size.z)));
                rock.transform.position += go.transform.position - Make.RenderBounds(rock.transform).center;
            }
            Layers.SetRecursive(go, Layers.Actor);
            var r = go.AddComponent<Boulder>();
            r._a = a; r._b = b; r._time = time;
        }
        void Update()
        {
            _t += Time.deltaTime / _time;
            if (_t >= 1f) { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(_a, _b, _t) + Vector3.up * Mathf.Sin(_t * Mathf.PI) * Mathf.Min(2f, _time * 1.4f);
            transform.Rotate(420f * Time.deltaTime, 130f * Time.deltaTime, 0, Space.Self);
        }
    }

    /// <summary>Gnash's perk: where everybody is, right through the walls. Only the one who screamed sees it.</summary>
    public class EchoMark : MonoBehaviour
    {
        int _id;
        float _left;
        TextMesh _t;
        public static void Show(float seconds)
        {
            var g = Game.Instance;
            foreach (var a in g.Round.Actors)
            {
                if (a.Id == g.MyId || (a.Flags & ActorFlags.Dead) != 0) continue;
                var go = new GameObject("Echo");
                go.transform.SetParent(GameMap.Loose, false);
                var e = go.AddComponent<EchoMark>();
                e._id = a.Id;
                e._left = seconds;
                e._t = Make.Text(go.transform, "( o )", Vector3.zero, 0.3f, new Color(1f, 0.35f, 0.3f));
                Make.AlwaysOnTop(e._t);
                go.AddComponent<FaceCamera>();
                e.LateUpdate();
            }
        }
        static Material _blue;
        /// <summary>Blackout: every half a minute everybody can see where the others are, right through the walls.</summary>
        public static void Ping(string ids, float seconds)
        {
            var g = Game.Instance;
            Sfx.Play(Sfx.Echo, g.Player.HeadPosition, 0.8f);
            foreach (var one in (ids ?? "").Split(','))
            {
                int id;
                if (!int.TryParse(one, out id) || id == g.MyId || g.AvatarOf(id) == null) continue;
                var go = new GameObject("Ping");
                go.transform.SetParent(GameMap.Loose, false);
                var e = go.AddComponent<EchoMark>();
                e._id = id;
                e._left = seconds;
                e._body = Shape(go.transform);
                e.LateUpdate();
            }
        }

        Transform _body;

        /// <summary>A monkey made of blue light.</summary>
        static Transform Shape(Transform on)
        {
            if (_blue == null) _blue = new Material(Resources.Load<Shader>("Shaders/Ping")) { name = "Ping", renderQueue = 3900 };
            var body = new GameObject("Shape").transform;
            body.SetParent(on, false);
            var m = Make.Model("ProboscisMonkey", body);
            foreach (var r in m.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith("Fur") && r.name != "Nose") { Destroy(r.gameObject); continue; }
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = _blue;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (float x in new[] { -0.24f, 0.24f }) Make.Shape(PrimitiveType.Capsule, body, "Arm", new Vector3(x, -0.38f, 0.04f), new Vector3(0.1f, 0.24f, 0.1f), "White").GetComponent<Renderer>().sharedMaterial = _blue;
            Layers.SetRecursive(body.gameObject, Layers.Actor);
            return body;
        }

        void LateUpdate()
        {
            _left -= Time.deltaTime;
            var av = Game.Instance.AvatarOf(_id);
            if (_left <= 0f || av == null) { Destroy(gameObject); return; }
            float d = (av.Body.position - Game.Instance.Player.HeadPosition).magnitude;
            if (_body != null)
            {
                transform.SetPositionAndRotation(av.Body.position, av.Body.rotation);
                transform.localScale = Vector3.one * Mathf.Max(1f, d * 0.045f) * Mathf.Clamp01(_left * 4f); // far away is still easy to spot
                return;
            }
            transform.position = av.Body.position + Vector3.down * 0.2f;
            transform.localScale = Vector3.one * Mathf.Max(0.7f, d * 0.12f) * (1f + 0.15f * Mathf.Sin(_left * 14f));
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
