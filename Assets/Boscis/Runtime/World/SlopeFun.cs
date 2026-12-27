using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Something on a ski run that does something to you: a rail to grind, arrows that shoot you forward, a banana to pick up.</summary>
    public class SlopeBit : MonoBehaviour
    {
        public enum Sort { Rail, Boost, Banana }
        public Sort Kind;
        /// <summary>A rail goes from A to B; the other two are at A.</summary>
        public Vector3 A, B;
        float _back;
        bool _start;
        Transform _look;

        static readonly List<SlopeBit> All = new List<SlopeBit>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        static SlopeBit Make_(Transform on, Sort kind, Vector3 a, Vector3 b)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(on, false);
            var s = go.AddComponent<SlopeBit>();
            s.Kind = kind; s.A = a; s.B = b;
            return s;
        }

        /// <summary>A steel rail that starts in the snow, so you can ski straight onto it.</summary>
        public static void Rail(Transform on, Mason m, Vector3 from, Vector3 to, System.Func<Vector3, float> snow, string colour)
        {
            const int Steps = 5;
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y = snow(p) + (i == 0 ? -0.05f : i == 1 ? 0.42f : 0.62f);
                if (i > 0)
                {
                    m.Beam(colour, last, p, 0.12f, false);
                    Make_(on, Sort.Rail, last, p)._start = i == 1;
                    m.Beam("Metal", p + Vector3.down * 1.1f, p, 0.08f, false);
                }
                last = p;
            }
        }

        public static void Boost(Transform on, Mason m, Vector3 at, Vector3 way, Vector3 up)
        {
            Vector3 r = Vector3.Cross(up, way).normalized;
            way = Vector3.Cross(r, up).normalized;
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = at + way * (i * 1.3f - 1.3f) + up * 0.07f, tip = c + way * 0.75f;
                m.Quad("NeonOrange", c - r * 1.5f - way * 0.45f, c - r * 1.5f + way * 0.05f, tip + way * 0.25f, tip - way * 0.25f, false);
                m.Quad("NeonOrange", tip - way * 0.25f, tip + way * 0.25f, c + r * 1.5f + way * 0.05f, c + r * 1.5f - way * 0.45f, false);
            }
            Make_(on, Sort.Boost, at, at + way);
        }

        public static void Banana(Transform on, Vector3 at)
        {
            var s = Make_(on, Sort.Banana, at + Vector3.up * 0.75f, at);
            s._look = new GameObject("Look").transform;
            s._look.SetParent(s.transform, false);
            s._look.position = s.A;
            var b = Make.Model("Banana", s._look);
            if (b != null) b.transform.localScale *= 2.6f;
        }

        void Update()
        {
            if (_look == null) return;
            bool here = Time.time >= _back;
            if (_look.gameObject.activeSelf != here) _look.gameObject.SetActive(here);
            if (here) _look.rotation = Quaternion.Euler(18f, Time.time * 130f + A.z * 9f, 0);
        }

        /// <summary>The banana or the arrows you just went through (feet), or null.</summary>
        public static SlopeBit Under(Vector3 was, Vector3 feet)
        {
            foreach (var s in All)
            {
                if (s.Kind == Sort.Rail || Time.time < s._back) continue;
                Vector3 way = feet - was, to = s.A - was;
                float t = way.sqrMagnitude < 1e-5f ? 1f : Mathf.Clamp01(Vector3.Dot(to, way) / way.sqrMagnitude);
                Vector3 d = s.A - (was + way * t);
                bool hit = s.Kind == Sort.Banana ? new Vector2(d.x, d.z).sqrMagnitude < 1.1f && Mathf.Abs(d.y) < 1.7f : new Vector2(d.x, d.z).sqrMagnitude < 3.4f && Mathf.Abs(d.y) < 0.9f;
                if (!hit) continue;
                s._back = Time.time + (s.Kind == Sort.Banana ? 45f : 0.8f);
                return s;
            }
            return null;
        }

        /// <summary>For the automatic playtest: the beginning of the nearest rail, on the same hill (the run that never ends is far away from the mountain).</summary>
        public static SlopeBit First(Vector3 from)
        {
            SlopeBit best = null;
            foreach (var s in All) if (s.Kind == Sort.Rail && s._start && s.B.y - s.A.y > -20f && s.A.x > Endless.X - 1200f == from.x > Endless.X - 1200f && (best == null || (s.A - from).sqrMagnitude < (best.A - from).sqrMagnitude)) best = s;
            return best;
        }

        /// <summary>The rail under your feet, where on it, and which way it goes.</summary>
        public static bool OnRail(Vector3 feet, float reach, out Vector3 at, out Vector3 way)
        {
            at = way = Vector3.zero;
            float best = reach * reach;
            foreach (var s in All)
            {
                if (s.Kind != Sort.Rail) continue;
                Vector3 ab = s.B - s.A;
                float t = Vector3.Dot(feet - s.A, ab) / ab.sqrMagnitude;
                if (t < 0f || t > 1f) continue;
                Vector3 p = s.A + ab * t, d = feet - p;
                if (d.y < -0.35f || d.y > 0.45f) continue;
                float off = d.x * d.x + d.z * d.z;
                if (off >= best) continue;
                best = off; at = p; way = ab.normalized;
            }
            return best < reach * reach;
        }
    }

    /// <summary>A wall of snow that comes down the run that never ends. Everybody runs their own, the same one, and looks after themselves.</summary>
    public class Avalanche : MonoBehaviour
    {
        public static Avalanche Now { get; private set; }
        const int Lumps = 34;
        const float Lasts = 16f;
        readonly Transform[] _lump = new Transform[Lumps];
        readonly float[] _u = new float[Lumps], _size = new float[Lumps], _jump = new float[Lumps];
        float _s, _speed, _t, _shake;
        bool _got, _raced;
        AudioSource _roar;

        /// <summary>How far down it is, in metres along the run.</summary>
        public float S => _s;

        public static void Come(float from, float speed)
        {
            if (Now != null) Destroy(Now.gameObject);
            if (MountainMap.Forever == null) return;
            Now = new GameObject("Avalanche").AddComponent<Avalanche>();
            Now._s = from; Now._speed = speed;
        }

        void Start()
        {
            for (int i = 0; i < Lumps; i++)
            {
                _u[i] = (i / (Lumps - 1f) * 2f - 1f) * 26f;
                _size[i] = 3.2f + (i * 37 % 11) * 0.42f;
                _jump[i] = i * 2.4f;
                _lump[i] = Make.Shape(PrimitiveType.Sphere, transform, "Snow", Vector3.zero, Vector3.one * _size[i], "Snow").transform;
            }
            _roar = Sfx.Looped(gameObject, Sfx.Wind, 0f, true);
            var rig = Game.Instance.Player;
            _raced = rig.Shoes == Footwear.Skis && !rig.Dead && rig.HeadPosition.x > Endless.X - 1200f && rig.HeadPosition.z > _s;
            if (_raced) { Game.Instance.ShowHud("AVALANCHE!\nDon't look back", 2.5f); rig.Buzz(1f, 0.6f); Sfx.Play(Sfx.Rumble, rig.HeadPosition, 1f); }
        }

        void Update()
        {
            var run = MountainMap.Forever;
            if (run == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            _t += dt;
            _s += _speed * dt * Mathf.Clamp01((Lasts - _t) / 2.5f + 0.1f);
            transform.position = run.Mid(Mathf.Max(0f, _s));
            float sink = Mathf.Clamp01((_t - Lasts + 2f) / 2f);
            for (int i = 0; i < Lumps; i++)
            {
                float hop = Mathf.Abs(Mathf.Sin(_t * 5f + _jump[i]));
                Vector3 p = run.At(Mathf.Max(0f, _s - (i % 3) * 2.6f - Mathf.Abs(_u[i]) * 0.12f), _u[i] + Mathf.Sin(_t * 3f + i) * 0.8f);
                _lump[i].position = p + Vector3.up * (hop * 1.5f + _size[i] * (0.15f - sink * 0.9f));
                _lump[i].Rotate(260f * dt, 40f * dt, 0f, Space.World);
            }
            var rig = Game.Instance.Player;
            Vector3 head = rig.HeadPosition;
            float gap = head.z - _s;
            bool there = head.x > Endless.X - 1200f;
            _roar.volume = there ? Mathf.Clamp01(1.15f - Mathf.Abs(gap) / 130f) : 0f;
            _roar.pitch = 0.55f;
            _shake -= dt;
            if (there && _shake <= 0f && gap > 0f && gap < 60f) { _shake = 0.12f; rig.Buzz(Mathf.Clamp01(0.7f - gap / 90f), 0.08f); }
            if (Random.value < 0.6f) Gore.Dust(run.At(Mathf.Max(0f, _s + 1.5f), Random.Range(-14f, 14f)) + Vector3.up, Vector3.up + Vector3.back * 0.4f, 7);
            if (_raced && !_got && there && gap < 0.5f && gap > -12f && !rig.Dead) { _got = true; rig.Buried(); }
            if (_t < Lasts) return;
            if (_raced && !_got && there && !rig.Dead) { Game.Instance.ShowHud("YOU OUTRAN IT!  +200", 2.5f); Sfx.Play(Sfx.Win, head, 0.7f); Game.Instance.Do(new NetAct { Kind = ActKind.Stunt, A = 4 }); }
            Destroy(gameObject);
        }

        void OnDestroy() { if (Now == this) Now = null; }
    }
}
