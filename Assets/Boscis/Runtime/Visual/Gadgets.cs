using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What the stranger weapons look like, for everybody. What they do to people: Modes/Arsenal.cs; how you use them: Player/Arsenal.cs.</summary>
    public static class Gadgets
    {
        static float _hiss;

        /// <summary>Where somebody (or something) is right now; false if it's gone.</summary>
        public static bool Where(int id, out Vector3 at)
        {
            var g = Game.Instance;
            at = Vector3.zero;
            if (id == g.MyId && g.Player != null) { at = g.Player.BodyPosition; return true; }
            var t = NetThing.Get(id);
            if (t == null) return false;
            at = t.Centre;
            return true;
        }

        /// <summary>Somebody's mouth, and which way they look.</summary>
        public static bool Mouth(int id, out Vector3 at, out Vector3 way)
        {
            var g = Game.Instance;
            at = Vector3.zero;
            way = Vector3.forward;
            Transform head = null;
            if (id == g.MyId && g.Player != null) head = g.Player.Camera.transform;
            else { var t = NetThing.Get(id); if (t != null && t.Avatar != null) head = t.Avatar.Body; }
            if (head == null) return false;
            way = head.forward;
            at = head.position + head.forward * (id == g.MyId ? 0.13f : 0.2f) - head.up * 0.09f;
            return true;
        }

        public static void Fire(Vector3 from, Vector3 way)
        {
            way = way.normalized;
            for (int i = 0; i < 7; i++) Gore.Flame(from + way * Random.Range(0f, 0.25f), (way + Random.insideUnitSphere * 0.11f) * Random.Range(10f, 15f), Random.Range(0.35f, 0.62f), Random.Range(0.14f, 0.34f));
            if (Time.time < _hiss) return;
            _hiss = Time.time + 0.7f;
            Sfx.Play(Sfx.Hiss, from, 0.6f);
        }

        public static void Frost(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            int n = Mathf.Clamp(Mathf.RoundToInt(d.magnitude * 3f), 6, 40);
            for (int i = 0; i < n; i++) Gore.Flake(from + d * (i + Random.value) / n, Random.insideUnitSphere * 0.5f, 0.8f);
            for (int i = 0; i < 14; i++) Gore.Flake(to, Random.onUnitSphere * 1.6f, 0.9f);
            Beam.Show(from, to, "NeonBlue", 0.02f, 0.14f, false);
        }

        public static void Sparks(Vector3 at, Vector3 way)
        {
            for (int i = 0; i < 6; i++) Gore.Flame(at, (way + Random.insideUnitSphere * 0.8f) * Random.Range(1.5f, 4f), Random.Range(0.12f, 0.3f), Random.Range(0.02f, 0.05f));
        }

        internal static GameObject New(string name, Vector3 at)
        {
            var go = new GameObject(name) { layer = Layers.Actor };
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at;
            return go;
        }

        internal static Transform Bit(PrimitiveType shape, Transform on, Vector3 at, Vector3 size, string mat)
        {
            var s = Make.Shape(shape, on, "Bit", at, size, mat);
            s.layer = Layers.Actor;
            s.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return s.transform;
        }
    }

    /// <summary>A straight line of light that's gone at once.</summary>
    public class Beam : MonoBehaviour
    {
        float _t, _life, _wide;
        Transform _core, _rings;
        public static void Show(Vector3 a, Vector3 b) { Sfx.Play(Sfx.Zap, a); Flash.Show(a, 0.3f); Flash.Show(b, 0.5f); Fx.Shake(a, 9f); Show(a, b, "NeonBlue", 0.055f, 0.55f, true); }
        public static void Show(Vector3 a, Vector3 b, string mat, float wide, float life, bool rings)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 0.01f || GameMap.Loose == null) return;
            var go = Gadgets.New("Beam", (a + b) * 0.5f);
            go.transform.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(90f, 0, 0);
            var s = go.AddComponent<Beam>();
            s._life = life; s._wide = wide;
            s._core = Gadgets.Bit(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(wide, d.magnitude * 0.5f, wide), mat);
            if (!rings) return;
            s._rings = new GameObject("Rings").transform;
            s._rings.SetParent(go.transform, false);
            int n = Mathf.Min(12, 1 + (int)(d.magnitude / 1.5f));
            for (int i = 0; i < n; i++) Gadgets.Bit(PrimitiveType.Cylinder, s._rings, new Vector3(0, -d.magnitude * 0.5f + 0.6f + i * 1.5f, 0), new Vector3(0.2f, 0.004f, 0.2f), "NeonPurple");
        }
        void Update()
        {
            _t += Time.deltaTime / _life;
            if (_t >= 1f) { Destroy(gameObject); return; }
            var c = _core.localScale;
            float w = _wide * (1f - _t) * (1f - _t);
            _core.localScale = new Vector3(w, c.y, w);
            if (_rings != null) foreach (Transform r in _rings) r.localScale = new Vector3(0.12f + _t * 0.55f, 0.004f * (1f - _t), 0.12f + _t * 0.55f);
        }
    }

    /// <summary>The harpoon and its rope, there and back.</summary>
    public class HarpoonLine : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t;
        LineRenderer _rope;
        Transform _bolt;
        public static void Show(Vector3 a, Vector3 b)
        {
            var go = Gadgets.New("Harpoon", a);
            var h = go.AddComponent<HarpoonLine>();
            h._a = a; h._b = b;
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Palette.Mat("Rope");
            l.widthMultiplier = 0.014f;
            l.positionCount = 9;
            l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            h._rope = l;
            h._bolt = Gadgets.Bit(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(0.016f, 0.13f, 0.016f), "Metal");
            if ((b - a).sqrMagnitude > 0.001f) h._bolt.rotation = Quaternion.LookRotation(b - a) * Quaternion.Euler(90f, 0, 0);
            h.Update();
        }
        void Update()
        {
            _t += Time.deltaTime;
            float go = Mathf.Max(0.05f, Vector3.Distance(_a, _b) / 60f), k = _t < go ? _t / go : 1f - Mathf.Clamp01((_t - go - 0.35f) / 0.4f);
            if (_t > go + 0.75f) { Destroy(gameObject); return; }
            if (_t >= go && _t - Time.deltaTime < go) Sfx.Play(Sfx.Stuck, _b, 0.8f);
            Vector3 end = Vector3.Lerp(_a, _b, k);
            _bolt.position = end;
            float slack = _t < go ? 0.25f * (1f - k) : _t > go + 0.35f ? 0.3f : 0.02f;
            for (int i = 0; i < 9; i++) { float u = i / 8f; _rope.SetPosition(i, Vector3.Lerp(_a, end, u) + Vector3.down * Mathf.Sin(u * Mathf.PI) * slack); }
        }
    }

    /// <summary>
    /// Something somebody threw: a grenade that bounces, a bomb that sticks, a banana that comes back, or a small black hole on its way.
    /// Everybody sees it fly; what it does is worked out by whoever threw it.
    /// </summary>
    public class Lob : MonoBehaviour
    {
        Weapon _w;
        Vector3 _v, _from, _way, _side;
        bool _mine, _stuck, _back;
        int _who;
        float _t, _fuse, _beep, _acc;
        Transform _look;
        readonly HashSet<int> _hit = new HashSet<int>();
        static readonly Collider[] Near = new Collider[12];
        const float Round = 1.5f;

        public static void Fly(Weapon w, Vector3 from, Vector3 way, float speed, bool mine, int who)
        {
            if (way.sqrMagnitude < 1e-4f || GameMap.Loose == null) return;
            var go = Gadgets.New("Lob", from);
            var l = go.AddComponent<Lob>();
            l._w = w; l._mine = mine; l._who = who; l._from = from;
            l._way = way.normalized;
            l._v = l._way * (speed > 0f ? Mathf.Clamp(speed, 1f, 26f) : w.Flies);
            l._side = Vector3.Cross(Vector3.up, l._way).normalized;
            l._fuse = w.Id == WeaponId.Grenade ? 2.3f : w.Id == WeaponId.StickyBomb ? 9f : w.Id == WeaponId.BlackHole ? 1.2f : Round;
            l._look = new GameObject("Look").transform;
            l._look.SetParent(go.transform, false);
            if (w.Id == WeaponId.BlackHole)
            {
                Gadgets.Bit(PrimitiveType.Sphere, l._look, Vector3.zero, Vector3.one * 0.13f, "Darkness");
                Gadgets.Bit(PrimitiveType.Cylinder, l._look, Vector3.zero, new Vector3(0.26f, 0.006f, 0.26f), "NeonPurple");
                Sfx.Play(Sfx.Zap, from, 0.6f);
            }
            else { Make.Model(w.Model, l._look); Sfx.Play(Sfx.Swish, from, 0.6f); }
            Layers.SetRecursive(go, Layers.Actor);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            _acc = Mathf.Min(_acc + Time.deltaTime, 0.15f);
            // The same small steps for everybody, so that it bounces the same way.
            while (_acc >= 1f / 60f) { _acc -= 1f / 60f; if (!Step(1f / 60f)) { Destroy(gameObject); return; } }
        }

        bool Step(float dt)
        {
            _t += dt;
            if (_w.Id == WeaponId.Boomerang) return Returns(dt);
            if (_t >= _fuse) { Ends(); return false; }
            if (_w.Id == WeaponId.StickyBomb) Beeps();
            if (_stuck) return true;
            Vector3 from = transform.position, step = _v * dt;
            if (_w.Id != WeaponId.BlackHole) _v += Vector3.down * (_w.Falls * dt);
            RaycastHit hit;
            bool any = _mine ? ToolBelt.Trace(from, step.normalized, step.magnitude + 0.04f, out hit) : Physics.Raycast(from, step.normalized, out hit, step.magnitude + 0.04f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (!any)
            {
                transform.position = from + step;
                _look.Rotate(new Vector3(320f, 90f, 0) * dt, Space.Self);
                return transform.position.y > -60f;
            }
            if (_w.Id == WeaponId.BlackHole) { transform.position = hit.point + hit.normal * 0.5f; Ends(); return false; }
            if (_w.Id == WeaponId.StickyBomb)
            {
                _stuck = true;
                _fuse = _t + 2.4f;
                transform.position = hit.point + hit.normal * 0.02f;
                if (ToolBelt.TargetOf(hit.collider) >= 0 || hit.rigidbody != null) transform.SetParent(hit.collider.transform, true);
                Sfx.Play(Sfx.Plunge, hit.point, 0.8f);
                return true;
            }
            transform.position = hit.point + hit.normal * 0.045f;
            _v = Vector3.Reflect(_v, hit.normal) * 0.42f;
            if (_v.magnitude > 0.8f) Sfx.Play(Sfx.Clink, hit.point, Mathf.Clamp01(_v.magnitude * 0.12f)); else if (hit.normal.y > 0.6f) { _v = Vector3.zero; _stuck = true; }
            return true;
        }

        void Beeps()
        {
            _beep -= 1f / 60f;
            if (_beep > 0f || !_stuck) return;
            float left = _fuse - _t;
            _beep = Mathf.Clamp(left * 0.16f, 0.06f, 0.4f);
            Sfx.Note(Sfx.Click, transform.position, 0.8f, 2.2f - left * 0.35f);
            Flash.Show(transform.position, 0.09f);
        }

        void Ends()
        {
            if (!_mine) return;
            if (_w.Id == WeaponId.BlackHole) Game.Instance.Do(new NetAct { Kind = ActKind.Gadget, A = (int)_w.Id, P = Num.N(transform.position) });
            else Game.Instance.Do(new NetAct { Kind = ActKind.Explode, A = (int)_w.Id, P = Num.N(transform.position + Vector3.up * 0.05f) });
        }

        /// <summary>Out in a bend, and back into the hand it came from.</summary>
        bool Returns(float dt)
        {
            float k = _t / Round, was = _t - dt;
            Vector3 home = _from, way;
            if (_mine) home = Game.Instance.Player.Tools.PalmPoint;
            else { Vector3 mouth; if (Gadgets.Mouth(_who, out mouth, out way)) home = mouth + Vector3.down * 0.25f; }
            if (k >= 1f) { Sfx.Play(Sfx.Slap, home, 0.4f); if (_mine) Game.Instance.Player.Tools.Caught(); return false; }
            float far = Mathf.Clamp(_v.magnitude * 0.95f, 5f, 15f);
            Vector3 start = Vector3.Lerp(_from, home, Mathf.Clamp01(k * 1.6f - 0.6f));
            Vector3 next = start + _way * (Mathf.Sin(k * Mathf.PI) * far) + _side * (Mathf.Sin(k * Mathf.PI * 2f) * far * 0.28f);
            Vector3 step = next - transform.position;
            RaycastHit hit;
            if (!_back && k < 0.5f && step.sqrMagnitude > 1e-6f && Physics.Raycast(transform.position, step.normalized, out hit, step.magnitude + 0.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                // Something's in the way: it turns round there.
                Sfx.Play(Sfx.Knock, hit.point, 0.7f);
                _back = true;
                _hit.Clear();
                _t = Round * (1f - k);
                return true;
            }
            if (k > 0.5f && !_back) { _back = true; _hit.Clear(); }
            transform.position = next;
            _look.localRotation = Quaternion.Euler(0, _t * 1500f, 0);
            if ((int)(_t / 0.22f) != (int)(was / 0.22f)) Sfx.Play(Sfx.Swish, next, 0.25f);
            if (!_mine) return true;
            int n = Physics.OverlapSphereNonAlloc(next, 0.3f, Near, Layers.ActorMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                int id = ToolBelt.TargetOf(Near[i]);
                if (id < 0 || id == Game.Instance.MyId || !_hit.Add(id)) continue;
                var h = Near[i].GetComponent<Hitbox>();
                Game.Instance.Emit(new NetAct { Kind = ActKind.Sound, A = 1, P = Num.N(next) });
                Game.Instance.Do(new NetAct { Kind = ActKind.Hit, A = id, B = _w.Damage, P = Num.N(next), Q = new System.Numerics.Vector3(h != null ? h.Limb + 1 : 0, 0, 0), F = (int)_w.Id });
            }
            return true;
        }
    }

    /// <summary>On fire, for a while.</summary>
    public class Ablaze : MonoBehaviour
    {
        static readonly Dictionary<int, Ablaze> On_ = new Dictionary<int, Ablaze>();
        int _id;
        float _left, _next;
        public static void On(int id, float seconds)
        {
            Ablaze b;
            if (!On_.TryGetValue(id, out b) || b == null) { On_[id] = b = Gadgets.New("Ablaze", Vector3.zero).AddComponent<Ablaze>(); b._id = id; if (id == Game.Instance.MyId) Game.Instance.ShowHud("YOU'RE ON FIRE!", 1.2f); }
            b._left = Mathf.Min(8f, Mathf.Max(b._left, seconds));
        }
        void Update()
        {
            _left -= Time.deltaTime;
            Vector3 at;
            if (_left <= 0f || !Gadgets.Where(_id, out at)) { Destroy(gameObject); return; }
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = 0.045f;
            // Yourself: only low down, or you'd see nothing but fire.
            bool me = _id == Game.Instance.MyId;
            for (int i = 0; i < 2; i++) Gore.Flame(at + Random.insideUnitSphere * 0.28f + Vector3.down * (me ? 0.35f : 0f), Vector3.up * Random.Range(0.6f, 1.6f), Random.Range(0.3f, 0.6f), Random.Range(0.1f, me ? 0.16f : 0.26f));
        }
        void OnDestroy() { Ablaze b; if (On_.TryGetValue(_id, out b) && b == this) On_.Remove(_id); }
    }

    /// <summary>In a block of ice. It cracks when the time's up.</summary>
    public class Iced : MonoBehaviour
    {
        int _id;
        float _left;
        public static void On(int id, float seconds)
        {
            Vector3 at;
            if (!Gadgets.Where(id, out at)) return;
            Sfx.Play(Sfx.Ice, at);
            if (id == Game.Instance.MyId) { Game.Instance.ShowHud("FROZEN!", Mathf.Min(2f, seconds)); Portal_(at); return; }
            var go = Gadgets.New("Iced", at);
            var b = go.AddComponent<Iced>();
            b._id = id;
            b._left = seconds;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 90f), 0);
            Gadgets.Bit(PrimitiveType.Cube, go.transform, Vector3.zero, new Vector3(0.78f, 1.08f, 0.74f), "ClearIce").localRotation = Quaternion.Euler(3f, 0, -4f);
            Gadgets.Bit(PrimitiveType.Cube, go.transform, new Vector3(0.12f, 0.2f, -0.08f), new Vector3(0.6f, 0.92f, 0.62f), "ClearIce").localRotation = Quaternion.Euler(-9f, 38f, 8f);
            Gadgets.Bit(PrimitiveType.Cube, go.transform, new Vector3(-0.2f, -0.35f, 0.16f), new Vector3(0.6f, 0.42f, 0.66f), "ClearIce").localRotation = Quaternion.Euler(6f, 22f, 15f);
        }
        static void Portal_(Vector3 at) { for (int i = 0; i < 26; i++) Gore.Flake(at + Random.insideUnitSphere * 0.7f, Random.insideUnitSphere * 0.4f, 2f); }
        void Update()
        {
            _left -= Time.deltaTime;
            Vector3 at;
            bool here = Gadgets.Where(_id, out at);
            if (here) transform.position = at;
            if (_left > 0f && here) return;
            Sfx.Play(Sfx.Ice, transform.position, 0.8f);
            for (int i = 0; i < 40; i++) Gore.Flake(transform.position + Random.insideUnitSphere * 0.45f, Random.onUnitSphere * 2.4f, 1.1f);
            Destroy(gameObject);
        }
    }

    /// <summary>A hole in everything: it turns, it hums, and whatever's loose goes towards it (Modes/Arsenal.cs does the pulling).</summary>
    public class Hole : MonoBehaviour
    {
        float _t, _long, _next;
        Transform _core;
        readonly Transform[] _rings = new Transform[4];
        public static void Open(Vector3 at, float seconds)
        {
            var go = Gadgets.New("Hole", at);
            var h = go.AddComponent<Hole>();
            h._long = Mathf.Clamp(seconds, 0.5f, 10f);
            h._core = Gadgets.Bit(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one, "Darkness");
            for (int i = 0; i < 4; i++) h._rings[i] = Gadgets.Bit(PrimitiveType.Cylinder, go.transform, Vector3.zero, Vector3.one, i % 2 == 0 ? "NeonPurple" : "NeonPink");
            var hum = Sfx.Looped(go, Sfx.Drone, 1f, false);
            if (hum != null) hum.pitch = 1.6f;
            Sfx.Play(Sfx.Zap, at);
            h.Update();
        }
        void Update()
        {
            _t += Time.deltaTime;
            if (_t >= _long) { Flash.Show(transform.position, 1.4f); Destroy(gameObject); return; }
            float s = Mathf.Clamp01(_t * 3f) * Mathf.Clamp01((_long - _t) * 4f);
            _core.localScale = Vector3.one * (0.75f + 0.05f * Mathf.Sin(_t * 23f)) * s;
            for (int i = 0; i < 4; i++)
            {
                float k = Mathf.Repeat(_t * 0.55f + i * 0.25f, 1f), wide = Mathf.Lerp(3.2f, 0.7f, k) * s;
                _rings[i].localScale = new Vector3(wide, 0.012f * s, wide);
                _rings[i].localRotation = Quaternion.Euler(16f + i * 4f, _t * 200f, 10f);
            }
            _next -= Time.deltaTime;
            if (_next > 0f) return;
            _next = 0.04f;
            Vector3 d = Random.onUnitSphere * Random.Range(1.5f, 4f);
            Gore.Dust(transform.position + d, -d * 0.8f, 1);
        }
    }

    /// <summary>A bang with colours in it: a firework, or a lot of gold.</summary>
    public class Sparkle : MonoBehaviour
    {
        static readonly string[] Colours = { "NeonPink", "NeonBlue", "NeonGreen", "NeonOrange", "NeonPurple", "NeonRed" };
        Transform[] _bits;
        Vector3[] _v;
        float _t;
        public static void Show(Vector3 at, bool gold)
        {
            var go = Gadgets.New("Sparkle", at);
            var s = go.AddComponent<Sparkle>();
            int n = gold ? 18 : 28, one = Random.Range(0, 6);
            s._bits = new Transform[n];
            s._v = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                s._bits[i] = Gadgets.Bit(gold ? PrimitiveType.Cylinder : PrimitiveType.Cube, go.transform, Vector3.zero, gold ? new Vector3(0.09f, 0.008f, 0.09f) : Vector3.one * 0.06f, gold ? "Gold" : Colours[(one + i % 2 * 2) % 6]);
                s._v[i] = Random.onUnitSphere * (gold ? Random.Range(3f, 6f) : i % 2 == 0 ? 7f : 4.2f) + Vector3.up * (gold ? 3f : 0.6f);
                s._bits[i].localRotation = Random.rotation;
            }
            Sfx.Play(gold ? Sfx.Coin : Sfx.Pop, at);
            if (!gold) Sfx.Play(Sfx.Whirr, at, 0.6f);
        }
        void Update()
        {
            float dt = Time.deltaTime;
            _t += dt / 1.3f;
            if (_t >= 1f) { Destroy(gameObject); return; }
            for (int i = 0; i < _bits.Length; i++)
            {
                _v[i] = _v[i] * Mathf.Exp(-1.6f * dt) + Vector3.down * 4f * dt;
                _bits[i].localPosition += _v[i] * dt;
                _bits[i].Rotate(500f * dt, 300f * dt, 0);
                if (_t > 0.55f) _bits[i].localScale *= Mathf.Exp(-4.5f * dt);
            }
        }
    }

    /// <summary>A big cloud out of somebody's mouth. Or rings, if they know how.</summary>
    public class Vapour : MonoBehaviour
    {
        struct Puff { public Transform T; public Renderer R; public Vector3 V; public float Born, Life, Size; public int Look; public bool Ring; }
        Puff[] _puffs;
        int _who, _out;
        float _t, _every;
        static Mesh _ring;
        /// <summary>For the automatic playtest.</summary>
        public static int Count;

        public static void Blow(int who, Vector3 at, Vector3 way, float drawn, bool rings)
        {
            var go = Gadgets.New("Vapour", Vector3.zero);
            var v = go.AddComponent<Vapour>();
            drawn = Mathf.Clamp(drawn, 0.2f, 4f);
            Count++;
            v._who = who;
            v._puffs = new Puff[rings ? 4 : Mathf.RoundToInt(6 + drawn * 4f)];
            v._every = rings ? 0.42f : 0.075f;
            for (int i = 0; i < v._puffs.Length; i++)
            {
                Transform t;
                if (rings)
                {
                    t = new GameObject("Ring") { layer = Layers.Actor }.transform;
                    t.SetParent(go.transform, false);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = Ring();
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Palette.Mat("Vapour0");
                }
                else t = Gadgets.Bit(PrimitiveType.Sphere, go.transform, at, Vector3.one * 0.01f, "Vapour0");
                t.gameObject.SetActive(false);
                v._puffs[i] = new Puff { T = t, R = t.GetComponent<Renderer>(), Ring = rings, Life = rings ? 2.6f : Random.Range(1.5f, 2.7f), Size = rings ? 0.5f : Random.Range(0.3f, 0.6f) * (0.7f + drawn * 0.18f) };
            }
            Sfx.Note(Sfx.Hiss, at, 0.35f, 0.7f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            Vector3 mouth, way;
            while (_out < _puffs.Length && _t >= _out * _every)
            {
                if (!Gadgets.Mouth(_who, out mouth, out way)) { Destroy(gameObject); return; }
                var p = _puffs[_out];
                p.Born = _t;
                p.T.position = mouth;
                p.T.rotation = Quaternion.LookRotation(way);
                p.V = way * (p.Ring ? 1.1f : Random.Range(0.9f, 1.7f)) + (p.Ring ? Vector3.zero : Random.insideUnitSphere * 0.22f);
                p.T.gameObject.SetActive(true);
                _puffs[_out++] = p;
            }
            bool any = _out < _puffs.Length;
            for (int i = 0; i < _out; i++)
            {
                var p = _puffs[i];
                float k = (_t - p.Born) / p.Life;
                if (k >= 1f) { if (p.T.gameObject.activeSelf) p.T.gameObject.SetActive(false); continue; }
                any = true;
                p.V = p.V * Mathf.Exp(-(p.Ring ? 0.5f : 1.7f) * Time.deltaTime) + Vector3.up * (p.Ring ? 0.02f : 0.12f) * Time.deltaTime;
                p.T.position += p.V * Time.deltaTime;
                p.T.localScale = Vector3.one * Mathf.Lerp(p.Ring ? 0.07f : 0.05f, p.Size, 1f - (1f - k) * (1f - k));
                int look = Mathf.Min(3, (int)(k * 4f));
                if (look != p.Look) { p.Look = look; p.R.sharedMaterial = Palette.Mat("Vapour" + look); }
                _puffs[i] = p;
            }
            if (!any) Destroy(gameObject);
        }

        static Mesh Ring()
        {
            if (_ring != null) return _ring;
            const int n = 22, m = 7;
            var v = new Vector3[n * m];
            var up = new Vector3[n * m];
            var t = new int[n * m * 6];
            for (int i = 0; i < n; i++)
                for (int k = 0; k < m; k++)
                {
                    float a = i * Mathf.PI * 2f / n, b = k * Mathf.PI * 2f / m;
                    Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    int x = i * m + k, y = (i + 1) % n * m + k, x2 = i * m + (k + 1) % m, y2 = (i + 1) % n * m + (k + 1) % m, q = x * 6;
                    up[x] = o * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    v[x] = o * 0.5f + up[x] * 0.12f;
                    t[q] = x; t[q + 1] = y; t[q + 2] = y2; t[q + 3] = x; t[q + 4] = y2; t[q + 5] = x2;
                }
            _ring = new Mesh { name = "SmokeRing", vertices = v, normals = up, triangles = t };
            var white = new Color32[v.Length];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            _ring.colors32 = white;
            _ring.RecalculateBounds();
            return _ring;
        }
    }
}
