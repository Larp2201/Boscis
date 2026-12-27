using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What you see and hear of the accelerator: orange lamps and a hum that climbs, then two pulses that race round the tunnel, one each way, and meet.</summary>
    public class TubeShow : MonoBehaviour
    {
        /// <summary>From the first hum to the hit, and how much of that the pulses run.</summary>
        public const float Charge = 6f, Run = 2.2f;
        static TubeShow _now;
        public TubeSpec Tube;
        public Vector3[] Lamps;
        readonly Transform[] _pulse = new Transform[2];
        readonly List<Transform> _beams = new List<Transform>();
        float _t = -1f, _beep;
        Light _light;
        bool _hit;

        void Awake() => _now = this;
        void Start()
        {
            for (int i = 0; i < 2; i++)
            {
                string mat = i == 0 ? "NeonBlue" : "NeonOrange";
                _pulse[i] = new GameObject("Pulse").transform;
                _pulse[i].SetParent(transform, false);
                Make.Model("Pulse", _pulse[i]);
                foreach (var r in _pulse[i].GetComponentsInChildren<Renderer>()) { r.sharedMaterial = Palette.Mat(mat); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                var tr = _pulse[i].gameObject.AddComponent<TrailRenderer>();
                tr.sharedMaterial = Palette.Mat(mat); tr.time = 0.35f; tr.startWidth = 0.34f; tr.endWidth = 0.02f; tr.minVertexDistance = 0.4f;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _pulse[i].gameObject.SetActive(false);
            }
            foreach (var p in Lamps)
            {
                var b = new GameObject("Lamp").transform;
                b.SetParent(transform, false);
                b.position = p;
                Make.Model("WarnBeam", b);
                b.gameObject.SetActive(false);
                _beams.Add(b);
            }
            _light = new GameObject("Alarm").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            _light.type = LightType.Point; _light.range = 11f; _light.intensity = 0f; _light.color = new Color(1f, 0.5f, 0.15f); _light.shadows = LightShadows.None;
        }

        public static void Go() { if (_now != null) { _now._t = 0f; _now._beep = 0f; _now._hit = false; } }
        public static bool On => _now != null && _now._t >= 0f;

        Vector3 Ear => Game.Instance.Player.HeadPosition;
        /// <summary>A place in the tunnel, so many degrees round from where the beams meet.</summary>
        Vector3 At(float a) => Tube.Middle + Quaternion.Euler(0, a, 0) * ((Tube.Point - Tube.Middle).normalized * Tube.Ring);

        void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime;
            bool warn = _t < Charge + 0.6f;
            foreach (var b in _beams) { if (b.gameObject.activeSelf != warn) b.gameObject.SetActive(warn); if (warn) b.Rotate(0, 300f * Time.deltaTime, 0); }
            if ((_beep -= Time.deltaTime) <= 0f && _t < Charge)
            {
                // Quicker and higher the nearer it gets. In the tunnel it's all round you.
                float k = _t / Charge, loud = Tube.In(Ear) ? 0.8f : 0.4f;
                _beep = Mathf.Lerp(0.95f, 0.22f, k);
                Sfx.Note(Sfx.Bleep, Near(Ear), loud, Mathf.Lerp(0.6f, 1.6f, k));
                Sfx.Note(Sfx.Power, Near(Ear), loud * 0.6f, Mathf.Lerp(0.5f, 1.8f, k));
            }
            float run = (_t - (Charge - Run)) / Run;
            for (int i = 0; i < 2; i++)
            {
                bool on = run > 0f && run < 1f;
                if (on)
                {
                    // Once round and a half, faster and faster, one each way.
                    float a = (1f - run * run) * 540f * (i == 0 ? 1f : -1f);
                    _pulse[i].position = At(a) + Vector3.up * -0.35f;
                    _pulse[i].rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, _pulse[i].position - Tube.Middle));
                }
                if (_pulse[i].gameObject.activeSelf != on) { if (on) _pulse[i].GetComponent<TrailRenderer>().Clear(); _pulse[i].gameObject.SetActive(on); }
            }
            _light.transform.position = Near(Ear) + Vector3.up * 1.2f;
            _light.intensity = _t < Charge ? 1.6f * Mathf.Max(0f, Mathf.Sin(_t * 9f)) : Mathf.Max(0f, 5f - (_t - Charge) * 7f);
            _light.color = _t < Charge ? new Color(1f, 0.5f, 0.15f) : new Color(0.7f, 0.9f, 1f);
            if (_t >= Charge && !_hit) Hit();
            if (_t > Charge + 1.2f) { _t = -1f; _light.intensity = 0f; }
        }

        Vector3 Near(Vector3 p) { Vector3 d = p - Tube.Middle; d.y = 0; return Tube.Middle + (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward) * Tube.Ring; }

        void Hit()
        {
            _hit = true;
            Sfx.Play(Sfx.Zap, Near(Ear), 1f);
            Sfx.Play(Sfx.Boom, Tube.Point, 0.8f);
            Flash.Show(Tube.Point, 1.6f);
            Fx.Shake(Tube.Point, 26f);
            for (int i = 0; i < 26; i++) { Vector3 w = Random.onUnitSphere; Gadgets.Sparks(Tube.Point, w); if (i % 2 == 0) PowerShow.Bolt(Tube.Point, Tube.Point + new Vector3(w.x * 6f, w.y * 2f, w.z * 2f), true); }
        }

        /// <summary>Somebody who was too near: they glow and tick.</summary>
        public static void Tick(int id, float left)
        {
            Vector3 at;
            if (!Gadgets.Where(id, out at)) return;
            Sfx.Note(Sfx.Bleep, at, 1f, 2.2f - left * 0.22f);
            for (int i = 0; i < 4; i++) PowerShow.Bolt(at + Random.onUnitSphere * 0.15f, at + Random.onUnitSphere * 0.7f, true);
        }
    }

    /// <summary>A bot that came out of the tunnel different.</summary>
    public class Mutant : MonoBehaviour
    {
        MonkeyAvatar _av;
        float _until;

        public static void On(int id, Doing what, float seconds)
        {
            Vector3 at;
            var g = Game.Instance;
            if (Gadgets.Where(id, out at)) for (int i = 0; i < 6; i++) PowerShow.Bolt(at + Random.onUnitSphere * 0.2f, at + Random.onUnitSphere * 1.2f, true);
            Sfx.Play(Sfx.Zap, at, 0.8f);
            var av = id == g.MyId ? null : g.AvatarOf(id);
            if (av == null || NetThing.Get(id) == null) return; // players tell everybody themselves
            var m = av.GetComponent<Mutant>();
            if (m == null) m = av.gameObject.AddComponent<Mutant>();
            m._av = av;
            m._until = Time.time + seconds;
            av.Effects.Show(what);
        }
        void Update() { if (Time.time > _until) { _av.Effects.Show(Doing.None); Destroy(this); } }
    }
}
