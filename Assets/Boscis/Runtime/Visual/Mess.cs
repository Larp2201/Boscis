using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>A snowball or an ice cream on its way. Whoever threw it works out who it hits; everybody sees it fly and burst.</summary>
    public class Mess : MonoBehaviour
    {
        Weapon _w;
        Vector3 _v, _spin;
        bool _mine;
        float _t, _acc;
        Transform _look;

        /// <summary><paramref name="speed"/> 0: a bot's, and <paramref name="way"/> goes all the way to where it ends up.</summary>
        public static void Fly(Weapon w, Vector3 from, Vector3 way, float speed, bool mine)
        {
            if (way.sqrMagnitude < 1e-4f || GameMap.Loose == null) return;
            var go = Gadgets.New("Mess", from);
            var m = go.AddComponent<Mess>();
            m._w = w; m._mine = mine;
            if (speed > 0f) m._v = way.normalized * Mathf.Clamp(speed, 0.5f, 24f);
            else
            {
                float t = way.magnitude / w.Flies;
                m._v = way / t + Vector3.up * (0.5f * w.Falls * t);
            }
            m._spin = w.Id == WeaponId.IceCream ? new Vector3(290f, 60f, 0) : new Vector3(170f, 90f, 40f);
            m._look = new GameObject("Look").transform;
            m._look.SetParent(go.transform, false);
            Make.Model(w.Model, m._look);
            if (w.Id == WeaponId.IceCream) m._look.localRotation = Quaternion.LookRotation(m._v) * Quaternion.Euler(70f, 0, 0);
            Layers.SetRecursive(go, Layers.Actor);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Sfx.Play(Sfx.Swish, from, 0.45f);
        }

        void Update()
        {
            _acc = Mathf.Min(_acc + Time.deltaTime, 0.15f);
            while (_acc >= 1f / 60f) { _acc -= 1f / 60f; if (!Step(1f / 60f)) { Destroy(gameObject); return; } }
        }

        bool Step(float dt)
        {
            _t += dt;
            Vector3 from = transform.position, step = _v * dt;
            _v += Vector3.down * (_w.Falls * dt);
            _look.Rotate(_spin * dt, Space.Self);
            RaycastHit hit;
            float far = step.magnitude + 0.05f;
            bool any = _mine ? ToolBelt.Trace(from, step.normalized, far, out hit) : Physics.Raycast(from, step.normalized, out hit, far, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            RaycastHit body;
            if (!any && !_mine && _t > 0.06f && Physics.Raycast(from, step.normalized, out body, far, Layers.ActorMask, QueryTriggerInteraction.Collide) && ToolBelt.TargetOf(body.collider) >= 0)
            {
                // Somebody else's: what it does to them comes from whoever threw it.
                if (_w.Id == WeaponId.Snowball) Smear.Puff(body.point, -_v.normalized, 9);
                return false;
            }
            if (!any) { transform.position = from + step; return _t < 6f && transform.position.y > -60f; }
            int id = ToolBelt.TargetOf(hit.collider);
            if (id >= 0)
            {
                var h = hit.collider.GetComponent<Hitbox>();
                Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = id, B = _w.Damage, P = Num.N(hit.point), Q = new System.Numerics.Vector3(h != null ? h.Limb + 1 : 0, 0, 0), F = (int)_w.Id });
                return false;
            }
            Smear.Wall(hit, _w.Id, _v.normalized);
            if (_mine && hit.rigidbody != null && !hit.rigidbody.isKinematic) hit.rigidbody.AddForceAtPosition(_v.normalized * 1.5f, hit.point, ForceMode.Impulse);
            return false;
        }
    }

    /// <summary>Ice cream or snow that's stuck to somebody (or to a wall). Ice cream slides down, drips and falls off after ten seconds; snow doesn't stay as long.</summary>
    public class Smear : MonoBehaviour
    {
        public const float Ice = 10f, Snow = 3.5f;
        static readonly List<Smear> All = new List<Smear>();
        /// <summary>For the automatic playtest: how much sticks to somebody now, how often it did, and how much has fallen off again.</summary>
        public static int OnThem { get { int n = 0; foreach (var s in All) if (s._id >= 0 && !s._falls) n++; return n; } }
        public static int Stuck, Fell;
        /// <summary>For the automatic playtest: how long the last one stayed.</summary>
        public static float Stayed;

        int _id = -1;
        bool _cream, _falls;
        float _t, _drip, _life, _size = 1f, _speed;
        Vector3 _home;
        Transform _look;

        static Smear New(Vector3 at, Quaternion turn, WeaponId what, Transform on)
        {
            var go = Gadgets.New("Smear", at);
            var s = go.AddComponent<Smear>();
            s._cream = what == WeaponId.IceCream;
            s._life = s._cream ? Ice : Snow;
            s._look = new GameObject("Look").transform;
            s._look.SetParent(go.transform, false);
            Make.Model(s._cream ? "IceSplat" : "SnowSplat", s._look);
            go.transform.rotation = turn;
            s._look.localScale = Vector3.one * 0.05f;
            if (on != null) go.transform.SetParent(on, true);
            Layers.SetRecursive(go, Layers.Actor);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s._home = go.transform.localPosition;
            while (All.Count >= 36) { var old = All[0]; All.RemoveAt(0); if (old != null) Destroy(old.gameObject); }
            All.Add(s);
            Sfx.Play(s._cream ? Sfx.Plunge : Sfx.Step, at, 0.8f);
            if (s._cream) for (int i = 0; i < 9; i++) Gore.Melt(at, turn * new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 1.2f), Random.Range(0.4f, 1.6f)));
            else Puff(at, turn * Vector3.forward, 14);
            return s;
        }

        /// <summary>Snow that flies about where one burst.</summary>
        public static void Puff(Vector3 at, Vector3 way, int n)
        {
            for (int i = 0; i < n; i++) Gore.Flake(at + Random.insideUnitSphere * 0.05f, way * Random.Range(0.3f, 1.8f) + Random.insideUnitSphere * 1.3f, 0.9f);
        }

        public static void Wall(RaycastHit hit, WeaponId what, Vector3 way)
        {
            // On the floor it lies the way it came; on a wall down is down.
            Vector3 n = hit.normal, up = Mathf.Abs(n.y) > 0.8f ? Vector3.ProjectOnPlane(-way + Vector3.forward * 0.01f, n) : Vector3.up;
            New(hit.point + n * 0.004f, Quaternion.LookRotation(n, up), what, hit.rigidbody != null ? hit.collider.transform : null);
        }

        /// <summary>On somebody, where it hit them.</summary>
        public static void On(int id, Vector3 at, Vector3 way, WeaponId what)
        {
            var g = Game.Instance;
            if (g == null || GameMap.Loose == null) return;
            Stuck++;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            if (id == g.MyId && g.Player != null)
            {
                var cam = g.Player.Camera.transform;
                g.Player.Buzz(0.8f, 0.12f);
                Smear mine;
                if ((at - g.Player.HeadPosition).magnitude < 0.34f && cam.InverseTransformPoint(at).z > -0.05f)
                {
                    // Full in the face: it hangs on your nose, right where you can see it.
                    Quaternion turn = cam.rotation * Quaternion.Euler(-24f, Random.Range(-14f, 14f), 0);
                    mine = New(cam.position + cam.rotation * new Vector3(Random.Range(-0.03f, 0.03f), -0.115f, 0.215f), turn, what, cam);
                    mine._size = 0.62f;
                }
                else mine = New(at - way * 0.02f, Quaternion.LookRotation(-way, Vector3.up), what, g.Player.Avatar.Body);
                mine._id = id;
                return;
            }
            var t = NetThing.Get(id);
            if (t == null) return;
            Collider best = null;
            Vector3 point = at;
            float near = float.MaxValue;
            foreach (var h in t.GetComponentsInChildren<Hitbox>())
            {
                var c = h.GetComponent<Collider>();
                if (c == null || !c.enabled) continue;
                var mesh = c as MeshCollider;
                Vector3 p = mesh != null && !mesh.convex ? c.bounds.ClosestPoint(at) : c.ClosestPoint(at);
                float d = (p - at).sqrMagnitude;
                if (d < near) { near = d; best = c; point = p; }
            }
            Vector3 off = best != null ? (point - best.bounds.center).normalized : Vector3.zero, n = (off * 0.7f - way).normalized;
            var s = New(point - n * 0.012f, Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up), what, best != null ? best.transform : t.transform);
            s._id = id;
        }

        void Update()
        {
            float dt = Mathf.Min(0.1f, Time.deltaTime);
            _t += Time.deltaTime;
            if (_falls)
            {
                _speed += 9.8f * dt;
                Vector3 step = Vector3.down * (_speed * dt);
                RaycastHit hit;
                if (Physics.Raycast(transform.position, Vector3.down, out hit, step.magnitude + 0.03f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    // What's left lies there for a moment.
                    if (_speed > 0f) { Sfx.Play(Sfx.Plunge, hit.point, 0.4f); for (int i = 0; i < 6; i++) Gore.Melt(hit.point + Vector3.up * 0.03f, Random.insideUnitSphere + Vector3.up); }
                    Destroy(gameObject);
                    return;
                }
                transform.position += step;
                if (_t > 5f) Destroy(gameObject);
                return;
            }
            float k = Mathf.Clamp01(_t / _life), pop = _t < 0.16f ? Mathf.Lerp(0.05f, 1.12f, _t / 0.16f) : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((_t - 0.16f) / 0.15f));
            // It gets thinner and longer while it melts.
            _look.localScale = new Vector3(1f - k * 0.28f, 1f + (_cream ? k * 0.35f : -k * 0.25f), Mathf.Lerp(1f, 0.4f, k * k)) * (pop * _size);
            if (_cream) _look.localPosition = Vector3.down * (k * k * 0.05f);
            _drip -= dt;
            if (_drip <= 0f && _t > 0.8f)
            {
                _drip = _cream ? Mathf.Lerp(0.5f, 0.16f, k) : 0.35f;
                Vector3 low = transform.position + transform.rotation * new Vector3(Random.Range(-0.05f, 0.05f), -0.10f, 0.02f) * _size;
                if (_cream) Gore.Melt(low, Vector3.down * 0.2f); else Gore.Flake(low, Vector3.down * 0.5f, 0.8f);
            }
            if (_t < _life) return;
            Stayed = _t;
            if (_id >= 0) Fell++;
            if (!_cream) { Puff(transform.position, transform.forward, 5); Destroy(gameObject); return; }
            transform.SetParent(GameMap.Loose, true);
            _falls = true;
            _t = 0f;
        }

        void OnDestroy() => All.Remove(this);
    }

    /// <summary>Hit too often: for a few seconds you're a snowman.</summary>
    public class SnowSuit : MonoBehaviour
    {
        public static int Now;
        int _id;
        float _left;
        Transform _look;

        public static void On(int id, float seconds)
        {
            Vector3 at;
            if (!Gadgets.Where(id, out at)) return;
            RaycastHit hit;
            if (Physics.Raycast(at + Vector3.up * 0.2f, Vector3.down, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) at = hit.point;
            Sfx.Play(Sfx.Ice, at);
            Smear.Puff(at + Vector3.up * 0.6f, Vector3.up, 26);
            var go = Gadgets.New("SnowSuit", at);
            var s = go.AddComponent<SnowSuit>();
            s._id = id;
            s._left = seconds;
            Now++;
            bool me = id == Game.Instance.MyId;
            var t = me ? null : NetThing.Get(id);
            Vector3 f = me ? Game.Instance.Player.Camera.transform.forward : t != null ? t.transform.forward : Vector3.forward;
            f.y = 0;
            go.transform.rotation = Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward);
            s._look = new GameObject("Look").transform;
            s._look.SetParent(go.transform, false);
            Make.Model("Snowman", s._look);
            // From inside you'd see nothing but snow: yours only shows in mirrors.
            Layers.SetRecursive(go, me ? Layers.MirrorOnly : Layers.Actor);
        }

        void Update()
        {
            _left -= Time.deltaTime;
            float shake = _left < 0.7f ? Mathf.Sin(Time.time * 60f) * 2.5f : 0f;
            _look.localRotation = Quaternion.Euler(0, 0, shake);
            _look.localScale = Vector3.one * Mathf.Min(1.12f, 0.4f + (4f - _left) * 5f);
            if (_left > 0f) return;
            Smear.Puff(transform.position + Vector3.up * 0.6f, Vector3.up, 30);
            Sfx.Play(Sfx.Pop, transform.position, 0.7f);
            Destroy(gameObject);
        }
        void OnDestroy() => Now--;
    }
}
