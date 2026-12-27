using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>What the newer monsters' special things look like (who gets hurt by them: Modes/Perks.cs).</summary>
    public static class BeastFx
    {
        /// <summary>Somebody's costume, or a monster that walks by itself.</summary>
        public static MonsterVisual Look(int id)
        {
            var t = NetThing.Get(id);
            if (t != null) return t.Look;
            var a = Game.Instance.AvatarOf(id);
            return a != null ? a.Monster : null;
        }

        public static LineRenderer Line(Transform on, string mat, float wide, int points)
        {
            var go = new GameObject("Line") { layer = Layers.Actor };
            go.transform.SetParent(on, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = Palette.Mat(mat);
            l.widthMultiplier = wide;
            l.positionCount = points;
            l.numCapVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }

        public static T New<T>(Vector3 at) where T : MonoBehaviour
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(GameMap.Loose, false);
            go.transform.position = at;
            return go.AddComponent<T>();
        }

        /// <summary>Come and dance.</summary>
        public static void Invite(Vector3 at)
        {
            Confetti.Throw(at + Vector3.up * 0.8f);
            Sfx.Play(Sfx.Laugh, at, 1f);
            Sfx.Play(Sfx.Pop, at, 0.8f);
        }
    }

    /// <summary>Stitches: the needle goes in, and the thread goes round and round.</summary>
    public class Thread_ : MonoBehaviour
    {
        LineRenderer _line, _coil;
        Vector3 _from;
        float _t, _long;

        public static void Tie(int by, Vector3 from, Vector3 to, float seconds)
        {
            var t = BeastFx.New<Thread_>(to);
            t._from = from;
            t._long = Mathf.Clamp(seconds, 0.3f, 6f);
            t._line = BeastFx.Line(t.transform, "Red", 0.02f, 12);
            t._coil = BeastFx.Line(t.transform, "Red", 0.022f, 60);
            Sfx.Play(Sfx.Swish, from);
            Sfx.Play(Sfx.Squeak, to, 0.7f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t > _long) { Destroy(gameObject); return; }
            float shot = Mathf.Clamp01(_t / 0.18f), wound = Mathf.Clamp01((_t - 0.12f) / 0.4f), loose = Mathf.Clamp01((_t - _long + 0.3f) / 0.3f);
            Vector3 at = transform.position;
            for (int i = 0; i < 12; i++) { float k = i / 11f * shot; _line.SetPosition(i, Vector3.Lerp(_from, at, k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * (0.1f + loose * 0.8f)); }
            for (int i = 0; i < 60; i++)
            {
                float k = i / 59f * wound, a = k * 44f;
                _coil.SetPosition(i, at + new Vector3(Mathf.Cos(a) * (0.27f + loose * 0.3f), Mathf.Lerp(-0.3f, 0.32f, k) - loose * 0.4f, Mathf.Sin(a) * (0.27f + loose * 0.3f)));
            }
        }
    }

    /// <summary>The Clown's balloon. It isn't filled with air.</summary>
    public class ClownBalloon : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time;

        public static void Throw(Vector3 from, Vector3 to, float time, int colour)
        {
            var c = BeastFx.New<ClownBalloon>(from);
            c._a = from;
            c._b = to;
            c._time = Mathf.Clamp(time, 0.1f, 4f);
            PartyBalloon.Blow(c.transform, Mathf.Abs(colour));
            Sfx.Play(Sfx.Squeak, from);
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = _t / _time;
            transform.position = Vector3.Lerp(_a, _b, k) + Vector3.up * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * (_a - _b).magnitude * 0.16f;
            transform.localScale = Vector3.one * (1f + Mathf.Max(0f, k - 0.7f) * 1.4f * (1f + 0.2f * Mathf.Sin(_t * 60f)));
            if (k < 1f) return;
            Confetti.Throw(_b + Vector3.up * 0.4f);
            Gore.Dust(_b, Vector3.up, 16);
            Sfx.Play(Sfx.Pop, _b);
            Sfx.Play(Sfx.Boom, _b, 0.7f);
            Fx.Quake(_b, 2f);
            Destroy(gameObject);
        }
    }

    /// <summary>The Partygoer lets go of its balloons. They're all smiling.</summary>
    public class PartyBalloon : MonoBehaviour
    {
        static readonly string[] Colours = { "Red", "Blue", "Yellow", "Orange", "Pink", "Green" };
        static readonly Dictionary<int, PartyBalloon> All = new Dictionary<int, PartyBalloon>();
        Vector3 _a, _b;
        float _t, _time;
        int _id;

        /// <summary>For the playtest: how many are in the air, and how many went pop.</summary>
        public static int Up => All.Count;
        public static int Popped { get; private set; }

        /// <summary>The balloon itself: a face on it, a string under it.</summary>
        public static GameObject Blow(Transform on, int colour)
        {
            var go = Make.Model("PartyBalloon", on, new Dictionary<string, Material> { { "Red", Palette.ModelMat(Colours[colour % Colours.Length]) } });
            if (go != null) Layers.SetRecursive(go, Layers.Actor);
            return go;
        }

        /// <summary>Where it is on its way (0..1). The host works with the same path.</summary>
        public static Vector3 At(Vector3 from, Vector3 to, float k)
        {
            k = Mathf.Clamp01(k);
            return Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.7f;
        }

        public static void Let(int id, Vector3 from, Vector3 to, float time)
        {
            var b = BeastFx.New<PartyBalloon>(from);
            b._a = from;
            b._b = to;
            b._id = id;
            b._time = Mathf.Clamp(time, 0.5f, 8f);
            b.transform.localScale = Vector3.one * 0.05f;
            Blow(b.transform, id);
            All[id] = b;
            Sfx.Play(Sfx.Squeak, from, 0.5f);
        }

        public static void Burst(int id, Vector3 at)
        {
            PartyBalloon b;
            if (All.TryGetValue(id, out b) && b != null) { at = b.transform.position; Destroy(b.gameObject); }
            All.Remove(id);
            Popped++;
            Confetti.Throw(at);
            Sfx.Play(Sfx.Pop, at, 1f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            transform.position = At(_a, _b, _t / _time);
            transform.localScale = Vector3.one * Mathf.Clamp01(_t / 0.35f);
            var cam = Game.Instance.Player.HeadPosition - transform.position;
            cam.y = 0;
            if (cam.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(cam) * Quaternion.Euler(Mathf.Sin(_t * 2.3f + _id) * 9f, Mathf.Sin(_t * 1.1f + _id) * 25f, Mathf.Cos(_t * 1.9f + _id) * 9f);
            if (_t > _time + 1.5f) Destroy(gameObject); // the host never said a word
        }

        void OnDestroy() { PartyBalloon b; if (All.TryGetValue(_id, out b) && b == this) All.Remove(_id); }
    }

    /// <summary>The Diver: rings of water close in on him, and everybody comes along.</summary>
    public class Undertow : MonoBehaviour
    {
        readonly LineRenderer[] _rings = new LineRenderer[5];
        float _t, _reach;

        public static void Show(Vector3 at, float reach)
        {
            var u = BeastFx.New<Undertow>(at);
            u._reach = reach;
            for (int i = 0; i < u._rings.Length; i++) { u._rings[i] = BeastFx.Line(u.transform, "NeonBlue", 0.05f, 41); u._rings[i].loop = true; }
            Sfx.Play(Sfx.Splash, at);
            Sfx.Play(Sfx.Growl, at, 0.6f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t > 1.4f) { Destroy(gameObject); return; }
            for (int n = 0; n < _rings.Length; n++)
            {
                float k = Mathf.Clamp01(_t / 0.9f - n * 0.13f), r = _reach * (1f - k * k);
                _rings[n].enabled = k > 0f && k < 1f;
                _rings[n].widthMultiplier = 0.03f + 0.09f * k;
                for (int i = 0; i < 41; i++) { float a = i / 41f * Mathf.PI * 2f + _t * 3f; _rings[n].SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * r, 0.12f + 0.12f * Mathf.Sin(a * 6f + _t * 9f), Mathf.Sin(a) * r)); }
            }
        }
    }

    /// <summary>The Conductor whistled. It doesn't need rails, or an empty room.</summary>
    public class GhostTrain : MonoBehaviour
    {
        Vector3 _a, _b;
        float _t, _time, _puff;

        public static void Come(Vector3 from, Vector3 to, float seconds)
        {
            var g = BeastFx.New<GhostTrain>(from);
            g._a = from;
            g._b = to;
            g._time = Mathf.Clamp(seconds, 0.3f, 6f);
            Vector3 way = to - from;
            way.y = 0;
            if (way.sqrMagnitude < 0.01f) way = Vector3.forward;
            g.transform.rotation = Quaternion.LookRotation(way.normalized);
            Make.Model("GhostTrain", g.transform);
            g.transform.localScale = new Vector3(1f, 0f, 1f);
            Layers.SetRecursive(g.gameObject, Layers.Actor);
            Sfx.Play(Sfx.Horn, from);
            Sfx.Play(Sfx.Bell, from, 0.8f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = _t / _time;
            if (k >= 1f) { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(_a, _b, k) + Vector3.up * Mathf.Abs(Mathf.Sin(_t * 26f)) * 0.03f;
            transform.localScale = new Vector3(1f, Mathf.Clamp01(Mathf.Min(k, 1f - k) * 9f), 1f); // out of the floor, and back into it
            _puff -= Time.deltaTime;
            if (_puff > 0f) return;
            _puff = 0.07f;
            Gore.Dust(transform.position + transform.forward * 1.4f + Vector3.up * 2.3f, Vector3.up, 2);
            Fx.Quake(transform.position, 2f);
        }
    }

    /// <summary>The Bacteria: wires grow out of the floor and feel around for you.</summary>
    public class Tendrils : MonoBehaviour
    {
        const int Many = 14, Points = 9;
        readonly LineRenderer[] _all = new LineRenderer[Many];
        readonly Vector4[] _where = new Vector4[Many];
        float _t, _long;

        public static void Show(Vector3 at, float reach, float seconds)
        {
            var t = BeastFx.New<Tendrils>(at);
            t._long = Mathf.Clamp(seconds, 0.5f, 6f);
            for (int i = 0; i < Many; i++)
            {
                t._all[i] = BeastFx.Line(t.transform, "Wire", 0.05f, Points);
                t._all[i].widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.12f);
                var p = Random.insideUnitCircle * reach;
                t._where[i] = new Vector4(p.x, p.y, Random.Range(0.7f, 1.5f), Random.Range(0f, 6f));
            }
            Sfx.Play(Sfx.Creak, at);
            Sfx.Play(Sfx.Whisper, at);
            Gore.Dust(at, Vector3.up, 12);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t > _long) { Destroy(gameObject); return; }
            float up = Mathf.Clamp01(_t / 0.35f) * Mathf.Clamp01((_long - _t) / 0.4f);
            for (int i = 0; i < Many; i++)
            {
                var w = _where[i];
                for (int n = 0; n < Points; n++)
                {
                    float k = n / (Points - 1f), swing = k * k * 0.45f;
                    _all[i].SetPosition(n, transform.position + new Vector3(w.x + Mathf.Sin(_t * 3.1f + w.w + k * 3f) * swing - w.x * k * 0.35f, w.z * k * up - 0.02f, w.y + Mathf.Cos(_t * 2.6f + w.w * 2f + k * 3f) * swing - w.y * k * 0.35f));
                }
            }
        }
    }

    /// <summary>The Warden points at the ground: get off that spot.</summary>
    public class Doom : MonoBehaviour
    {
        LineRenderer _ring, _in;
        float _t, _wait, _reach;

        public static void Mark(Vector3 at, float reach, float wait)
        {
            var d = BeastFx.New<Doom>(at + Vector3.up * 0.06f);
            d._reach = reach;
            d._wait = Mathf.Clamp(wait, 0.1f, 5f);
            d._ring = BeastFx.Line(d.transform, "AetherGlow", 0.07f, 40);
            d._in = BeastFx.Line(d.transform, "AetherGlow", 0.04f, 40);
            d._ring.loop = d._in.loop = true;
            d.Update();
            Sfx.Play(Sfx.Hum, at, 0.5f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t > _wait) { Destroy(gameObject); return; }
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                _ring.SetPosition(i, transform.position + d * _reach);
                _in.SetPosition(i, transform.position + d * _reach * _t / _wait);
            }
        }
    }

    /// <summary>Krampus' tongue: out, round somebody's ankles, and back.</summary>
    public class TongueFx : MonoBehaviour
    {
        Vector3 _from, _to; float _t, _time; readonly Transform[] _bits = new Transform[14];
        public static void Show(Vector3 from, Vector3 to, float time)
        {
            var f = new GameObject("Tongue").AddComponent<TongueFx>();
            f._from = from; f._to = to; f._time = Mathf.Max(0.2f, time);
            for (int i = 0; i < f._bits.Length; i++)
            {
                var b = Make.Shape(PrimitiveType.Capsule, f.transform, "Bit", from, Vector3.one * 0.05f, "Oxblood");
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                f._bits[i] = b.transform;
            }
            Sfx.Play(Sfx.Splat, to, 0.7f);
            f.Update();
        }
        void Update()
        {
            _t += Time.deltaTime / _time;
            if (_t >= 1f) { Destroy(gameObject); return; }
            float k = Mathf.Sin(_t * Mathf.PI);
            Vector3 end = Vector3.Lerp(_from, _to, Mathf.Clamp01(k * 1.4f)), side = Vector3.Cross(Vector3.up, end - _from).normalized, was = _from;
            for (int i = 0; i < _bits.Length; i++)
            {
                float q = (i + 1f) / _bits.Length;
                Vector3 p = Vector3.Lerp(_from, end, q) + side * Mathf.Sin(q * 9f + _t * 22f) * 0.14f * q + Vector3.down * Mathf.Sin(q * Mathf.PI) * 0.25f, d = p - was;
                float wide = Mathf.Lerp(0.11f, 0.045f, q);
                _bits[i].position = (p + was) * 0.5f;
                if (d.sqrMagnitude > 0.0001f) _bits[i].rotation = Quaternion.FromToRotation(Vector3.up, d);
                _bits[i].localScale = new Vector3(wide, d.magnitude * 0.62f, wide * 0.6f);
                was = p;
            }
        }
    }
}
