using System.Collections.Generic;
using UnityEngine;

namespace Boscis
{
    /// <summary>The big ones in the lab's sea: a shark going round and round over the tunnel, two turtles, jellyfish.</summary>
    public sealed class SeaLife : MonoBehaviour
    {
        sealed class Swimmer
        {
            public Transform Body, Tail;
            public Vector3[] Way;
            public float At, Speed, Wave, Flap;
            public readonly List<Transform> Fins = new List<Transform>();
            public readonly List<Quaternion> Rest = new List<Quaternion>();
        }
        sealed class Jelly { public Transform Body; public Vector3 At; public float Seed, Size; }

        readonly List<Swimmer> _all = new List<Swimmer>();
        readonly List<Jelly> _jellies = new List<Jelly>();
        Bounds _sea;

        public static SeaLife Create(Transform parent, Bounds sea)
        {
            var go = new GameObject("SeaLife");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<SeaLife>();
            s._sea = sea;
            return s;
        }

        /// <summary>Nose = which way the model's nose points when it isn't turned.</summary>
        public void Swim(string model, float size, float speed, float start, Quaternion nose, float flap, params Vector3[] way)
        {
            var t = new GameObject(model).transform;
            t.SetParent(transform, false);
            var turn = new GameObject("Turn").transform;
            turn.SetParent(t, false);
            turn.localRotation = nose;
            turn.localScale = Vector3.one * size;
            var m = Make.Model(model, turn);
            Layers.SetRecursive(t.gameObject, Layers.Actor);
            var s = new Swimmer { Body = t, Tail = turn, Way = way, Speed = speed, At = start, Wave = Random.value * 6f, Flap = flap };
            if (m != null) foreach (var x in m.GetComponentsInChildren<Transform>()) if (x.name.Contains("_Fin") && x.name.StartsWith("Turtle") || x.name.Contains("_Back")) { s.Fins.Add(x); s.Rest.Add(x.localRotation); }
            _all.Add(s);
        }

        public void Drift(params Vector3[] where)
        {
            for (int i = 0; i < where.Length; i++)
            {
                var t = new GameObject("Jelly").transform;
                t.SetParent(transform, false);
                Make.Model("Jelly", t);
                Layers.SetRecursive(t.gameObject, Layers.Actor);
                _jellies.Add(new Jelly { Body = t, At = where[i], Seed = i * 1.7f, Size = 0.9f + i % 3 * 0.3f });
            }
        }

        static Vector3 On(Vector3[] w, float at)
        {
            int n = w.Length, i = Mathf.FloorToInt(at);
            float t = at - i;
            Vector3 a = w[((i - 1) % n + n) % n], b = w[(i % n + n) % n], c = w[((i + 1) % n + n) % n], d = w[((i + 2) % n + n) % n];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        void Update()
        {
            var cam = Game.Instance != null && Game.Instance.Player != null ? Game.Instance.Player.HeadPosition : Vector3.zero;
            // From the shopping centre or the mine nobody sees them.
            if (_sea.SqrDistance(cam) > 34f * 34f) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            foreach (var s in _all)
            {
                Vector3 a = On(s.Way, s.At), b = On(s.Way, s.At + 0.05f);
                float step = (b - a).magnitude / 0.05f;
                s.At = Mathf.Repeat(s.At + s.Speed * dt / Mathf.Max(0.2f, step), s.Way.Length);
                Vector3 to = On(s.Way, s.At + 0.12f) - a;
                if (to.sqrMagnitude < 1e-6f) continue;
                var look = Quaternion.LookRotation(to);
                s.Body.localPosition = a;
                float bend = Mathf.DeltaAngle(s.Body.localEulerAngles.y, look.eulerAngles.y);
                s.Body.localRotation = Quaternion.Slerp(s.Body.localRotation, look * Quaternion.Euler(0, s.Flap <= 0f ? Mathf.Sin(Time.time * 3.1f + s.Wave) * 5f : 0f, Mathf.Clamp(-bend * 1.5f, -28f, 28f)), 1f - Mathf.Exp(-4f * dt));
                for (int i = 0; i < s.Fins.Count; i++)
                    s.Fins[i].localRotation = Quaternion.AngleAxis(Mathf.Sin(Time.time * 1.9f + s.Wave + (i % 2 == 1 ? 0.7f : 0f)) * s.Flap * (s.Fins[i].name.EndsWith("L") ? 1f : -1f), Vector3.forward) * s.Rest[i];
            }
            foreach (var j in _jellies)
            {
                float t = Time.time * 0.9f + j.Seed, push = Mathf.Max(0f, Mathf.Sin(t * 1.7f));
                j.Body.localPosition = j.At + new Vector3(Mathf.Sin(t * 0.21f) * 0.5f, Mathf.Sin(t * 0.37f) * 0.5f + push * 0.05f, Mathf.Cos(t * 0.17f) * 0.5f);
                j.Body.localScale = new Vector3(1f - push * 0.16f, 1f + push * 0.14f, 1f - push * 0.16f) * j.Size;
                j.Body.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.4f) * 9f, j.Seed * 60f, Mathf.Cos(t * 0.33f) * 9f);
            }
        }
    }
}
