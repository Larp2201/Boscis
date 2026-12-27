using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What the newer abilities look like, for everybody. What they do: Modes/Powers.cs and Player/Powers.cs.</summary>
    public static class PowerShow
    {
        static readonly Color Ice_ = new Color(0.75f, 0.93f, 1f);

        public static void Blink(Vector3 from, Vector3 to)
        {
            Sfx.Play(Sfx.Zap, from, 0.7f);
            Sfx.Play(Sfx.Pop, to);
            foreach (var p in new[] { from, to })
            {
                Flash.Show(p, 0.7f);
                for (int i = 0; i < 16; i++) Gore.Flake(p + Random.insideUnitSphere * 0.45f, Random.onUnitSphere * 1.6f, 0.7f);
            }
            Beam.Show(from, to, "NeonPurple", 0.05f, 0.35f, true);
        }

        /// <summary>Lightning: a line that can't make up its mind.</summary>
        public static void Bolt(Vector3 from, Vector3 to, bool small)
        {
            Vector3 d = to - from;
            int n = Mathf.Clamp((int)(d.magnitude * 1.4f), 3, 16);
            for (int k = 0; k < (small ? 1 : 2); k++)
            {
                Vector3 last = from;
                for (int i = 1; i <= n; i++)
                {
                    Vector3 p = i == n ? to : from + d * i / n + Random.insideUnitSphere * (small ? 0.25f : 0.7f);
                    Beam.Show(last, p, k == 0 ? "White" : "NeonBlue", small ? 0.035f : 0.09f - k * 0.04f, 0.3f + k * 0.15f, false);
                    last = p;
                }
            }
            Flash.Show(to, small ? 0.4f : 1.3f);
            Gadgets.Sparks(to, Vector3.up);
            Sfx.Play(small ? Sfx.Zap : Sfx.Bang, to, small ? 0.6f : 1f);
            if (!small) Fx.Shake(to, 14f);
        }
    }

    /// <summary>A line from somebody's hand to a wall (or to what they're lifting). It stays as long as somebody keeps saying it's there.</summary>
    public class GrappleLine : MonoBehaviour
    {
        static readonly Dictionary<string, GrappleLine> Now = new Dictionary<string, GrappleLine>();
        string _key;
        int _id;
        bool _left, _glow;
        float _until, _t;
        Vector3 _to, _want;
        LineRenderer _line;
        Transform _hook;

        public static void Show(int id, Vector3 to, float life, string kind)
        {
            string key = id + kind;
            GrappleLine g;
            if (!Now.TryGetValue(key, out g) || g == null)
            {
                var go = Gadgets.New("Grapple", to);
                Now[key] = g = go.AddComponent<GrappleLine>();
                g._key = key; g._id = id; g._left = kind == "l"; g._glow = kind == "g"; g._to = to;
                g._line = go.AddComponent<LineRenderer>();
                g._line.sharedMaterial = Palette.Mat(g._glow ? "NeonPurple" : "Rope");
                g._line.widthMultiplier = g._glow ? 0.03f : 0.016f;
                g._line.positionCount = 14;
                g._line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (!g._glow) g._hook = Gadgets.Bit(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * 0.09f, "Metal");
            }
            g._want = to;
            g._until = Time.time + Mathf.Clamp(life, 0.05f, 1f) + 0.1f;
        }

        void LateUpdate()
        {
            var g = Game.Instance;
            var av = g != null ? _id == g.MyId ? g.Player.Avatar : g.AvatarOf(_id) : null;
            if (Time.time > _until || av == null) { Destroy(gameObject); return; }
            _t += Time.deltaTime;
            _to = Vector3.Lerp(_to, _want, 1f - Mathf.Exp(-14f * Time.deltaTime));
            Vector3 from = (_left ? av.LeftHand : av.RightHand).position;
            // It shoots out, snakes a bit, and pulls tight.
            float shot = Mathf.Clamp01(_t / 0.13f), loose = _glow ? 0.05f : 0.35f * Mathf.Clamp01(1f - _t * 3.5f);
            Vector3 end = Vector3.Lerp(from, _to, shot), d = end - from;
            Vector3 side = Vector3.Cross(d, Vector3.up).normalized;
            for (int i = 0; i < 14; i++)
            {
                float k = i / 13f, wave = Mathf.Sin(k * Mathf.PI) * loose;
                _line.SetPosition(i, from + d * k + (side * Mathf.Sin(k * 17f + Time.time * 25f) + Vector3.up * Mathf.Cos(k * 13f + Time.time * 21f)) * wave);
            }
            if (_hook != null) _hook.position = end;
        }
        void OnDestroy() { GrappleLine g; if (_key != null && Now.TryGetValue(_key, out g) && g == this) Now.Remove(_key); }
    }

    /// <summary>Slow time: a ring runs out over the floor, and everything in it goes blue and thick.</summary>
    public class SlowBubble : MonoBehaviour
    {
        float _t, _long, _tick;
        Transform _ring, _ring2;
        public static void Open(Vector3 at, float seconds)
        {
            var b = Gadgets.New("SlowTime", at).AddComponent<SlowBubble>();
            b._long = Mathf.Clamp(seconds, 0.5f, 10f);
            b._ring = Gadgets.Bit(PrimitiveType.Cylinder, b.transform, Vector3.down * 0.25f, Vector3.zero, "ClearIce");
            b._ring2 = Gadgets.Bit(PrimitiveType.Cylinder, b.transform, Vector3.down * 0.2f, Vector3.zero, "ClearIce");
            Sfx.Play(Sfx.Charge, at);
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (_t > _long) { Destroy(gameObject); return; }
            float o = 1f - Mathf.Pow(1f - Mathf.Clamp01(_t / 0.6f), 3f), c = Mathf.Clamp01((_long - _t) * 3f), wide = 28f * o * c;
            _ring.localScale = new Vector3(wide, 0.01f, wide);
            float k = Mathf.Repeat(_t * 0.4f, 1f) * wide;
            _ring2.localScale = new Vector3(k, 0.012f, k);
            _tick -= Time.deltaTime;
            if (_tick > 0f) return;
            _tick = 0.5f;
            Sfx.Play(Sfx.Click, transform.position, 0.7f);
            for (int i = 0; i < 10; i++) { Vector2 r = Random.insideUnitCircle * 9f; Gore.Flake(transform.position + new Vector3(r.x, Random.Range(0f, 1.6f), r.y), Vector3.up * 0.05f, 1.4f); }
        }
    }

    /// <summary>Somebody who looks just like you, running the other way. Nobody can touch it, and then it goes pop.</summary>
    public class Decoy : MonoBehaviour
    {
        MonkeyAvatar _av;
        Vector3 _feet, _way;
        float _left, _t, _turn;
        public static void Send(int id, Vector3 feet, Vector3 way, float seconds)
        {
            var g = Game.Instance;
            var of = id == g.MyId ? g.Player.Avatar : g.AvatarOf(id);
            if (of == null) return;
            var go = Gadgets.New("Decoy", feet);
            var d = go.AddComponent<Decoy>();
            d._av = MonkeyAvatar.Create(go.transform, false, Layers.Actor);
            d._av.Copy(of);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            d._feet = feet;
            way.y = 0f;
            d._way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            d._left = Mathf.Clamp(seconds, 1f, 12f);
            Gore.Dust(feet + Vector3.up * 0.4f, Vector3.up, 14);
            Sfx.Play(Sfx.Pop, feet);
        }
        void Update()
        {
            float dt = Time.deltaTime;
            _left -= dt;
            _t += dt;
            if (_left <= 0f) { Gore.Dust(_feet + Vector3.up * 0.5f, Vector3.up, 24); Sfx.Play(Sfx.Pop, _feet); Destroy(gameObject); return; }
            RaycastHit hit;
            Vector3 chest = _feet + Vector3.up * 0.5f;
            // A wall: turn round and go on.
            if (Physics.SphereCast(chest, 0.18f, _way, out hit, 0.7f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || !Physics.Raycast(chest + _way * 0.6f, Vector3.down, 2.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                _way = Quaternion.Euler(0, Random.Range(80f, 200f), 0) * _way;
            else _feet += _way * 3.6f * dt;
            if (Physics.Raycast(_feet + Vector3.up * 0.7f, Vector3.down, out hit, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) _feet.y = Mathf.MoveTowards(_feet.y, hit.point.y, 6f * dt);
            var turn = Quaternion.LookRotation(_way);
            float s = Mathf.Sin(_t * 11f), hop = Mathf.Abs(Mathf.Sin(_t * 11f)) * 0.09f;
            Vector3 head = _feet + Vector3.up * (MonkeyAvatar.BodyLength + hop);
            _av.Pose(head, turn * Quaternion.Euler(8f, s * 6f, 0), head + turn * new Vector3(-0.27f, -0.5f - hop, 0.12f + s * 0.24f), turn * Quaternion.Euler(20f, 0, 0),
                head + turn * new Vector3(0.27f, -0.5f - hop, 0.12f - s * 0.24f), turn * Quaternion.Euler(20f, 0, 0), new Curl(1f, 1f, 1f), new Curl(1f, 1f, 1f));
        }
    }

    /// <summary>A patch of ice that wasn't there before.</summary>
    public class IceRink : MonoBehaviour
    {
        public const float Wide = 4.4f;
        static readonly List<IceRink> All = new List<IceRink>();
        float _t, _long;
        int _by;
        Transform _disc, _rim;

        public static bool Under(Vector3 feet, Vector3 at) => Mathf.Abs(feet.y - at.y) < 0.6f && new Vector2(feet.x - at.x, feet.z - at.z).sqrMagnitude < Wide * Wide;
        /// <summary>Is your belly over somebody else's ice?</summary>
        public static bool Slippery(Vector3 body)
        {
            foreach (var r in All)
            {
                if (r == null || r._by == Game.Instance.MyId) continue;
                Vector3 d = body - r.transform.position;
                if (d.y > -0.2f && d.y < 1.3f && new Vector2(d.x, d.z).sqrMagnitude < Wide * Wide) return true;
            }
            return false;
        }

        public static void Lay(Vector3 at, float seconds, int by)
        {
            var r = Gadgets.New("IceRink", at).AddComponent<IceRink>();
            r._long = Mathf.Clamp(seconds, 1f, 20f);
            r._by = by;
            r._disc = Gadgets.Bit(PrimitiveType.Cylinder, r.transform, Vector3.up * 0.012f, Vector3.zero, "ClearIce");
            r._rim = Gadgets.Bit(PrimitiveType.Cylinder, r.transform, Vector3.up * 0.006f, Vector3.zero, "White");
            Sfx.Play(Sfx.Ice, at);
            for (int i = 0; i < 40; i++) { Vector2 c = Random.insideUnitCircle * Wide; Gore.Flake(at + new Vector3(c.x, 0.1f, c.y), Vector3.up * Random.Range(0.5f, 2f), 1f); }
            All.Add(r);
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (_t > _long) { Sfx.Play(Sfx.Ice, transform.position, 0.5f); Destroy(gameObject); return; }
            float k = Mathf.SmoothStep(0f, 1f, _t / 0.5f) * Mathf.SmoothStep(0f, 1f, (_long - _t) / 1.2f) * Wide * 2f;
            _disc.localScale = new Vector3(k, 0.012f, k);
            _rim.localScale = new Vector3(k * 1.02f, 0.006f, k * 1.02f);
        }
        void OnDestroy() => All.Remove(this);
    }

    /// <summary>The magnet: rings that close in on somebody.</summary>
    public class MagnetField : MonoBehaviour
    {
        int _id;
        float _left;
        readonly Transform[] _rings = new Transform[4];
        public static void On(int id, float seconds)
        {
            Vector3 at;
            if (!Gadgets.Where(id, out at)) return;
            var f = Gadgets.New("Magnet", at).AddComponent<MagnetField>();
            f._id = id;
            f._left = Mathf.Clamp(seconds, 0.5f, 12f);
            for (int i = 0; i < 4; i++) f._rings[i] = Gadgets.Bit(PrimitiveType.Cylinder, f.transform, Vector3.zero, Vector3.zero, i % 2 == 0 ? "NeonRed" : "NeonBlue");
            var hum = Sfx.Looped(f.gameObject, Sfx.Drone, 0.7f, false);
            if (hum != null) hum.pitch = 2.2f;
        }
        void Update()
        {
            _left -= Time.deltaTime;
            Vector3 at;
            if (_left <= 0f || !Gadgets.Where(_id, out at)) { Destroy(gameObject); return; }
            transform.position = at + Vector3.down * 0.25f;
            for (int i = 0; i < 4; i++)
            {
                float k = Mathf.Repeat(Time.time * 0.8f + i * 0.25f, 1f), w = Mathf.Lerp(5f, 0.7f, k);
                _rings[i].localScale = new Vector3(w, 0.004f, w);
            }
        }
    }
}
