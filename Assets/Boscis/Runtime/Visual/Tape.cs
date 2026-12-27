using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The VHS vote: you see everything through an old camcorder. Lines, noise, a tape that jumps when something is close, REC and the date in the corner.</summary>
    public sealed class Tape : MonoBehaviour
    {
        public static bool On { get; private set; }
        static Tape _now;
        Material _mat;
        TextMesh _rec, _time, _date;
        float _since, _jump, _next = 6f;
        static readonly int GlitchId = Shader.PropertyToID("_Glitch"), SeedId = Shader.PropertyToID("_Seed"), NoiseId = Shader.PropertyToID("_Noise");

        public static void Show(bool on)
        {
            if (on == On && (_now != null) == on) return;
            On = on;
            if (_now != null) { Destroy(_now.gameObject); _now = null; }
            var g = Game.Instance;
            if (!on || g == null || g.Player == null) return;
            _now = new GameObject("Tape").AddComponent<Tape>();
            _now.transform.SetParent(g.Player.Camera.transform, false);
            _now.Make_();
        }

        void Make_()
        {
            var shader = Resources.Load<Shader>("Shaders/Tape");
            if (shader != null && shader.isSupported)
            {
                _mat = new Material(shader) { name = "Tape" };
                var go = new GameObject("Glass") { layer = Layers.HudOnly };
                go.transform.SetParent(transform, false);
                var m = new Mesh { name = "Glass", vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _rec = Line("REC", new Vector3(-0.60f, 0.50f, 1.5f), new Color(1f, 0.16f, 0.12f), TextAnchor.UpperLeft);
            _time = Line("", new Vector3(-0.60f, -0.46f, 1.5f), Color.white, TextAnchor.LowerLeft);
            _date = Line("", new Vector3(0.60f, -0.46f, 1.5f), Color.white, TextAnchor.LowerRight);
        }

        TextMesh Line(string text, Vector3 at, Color c, TextAnchor anchor)
        {
            var t = Make.Text(transform, text, at, 0.075f, c);
            t.anchor = anchor;
            t.transform.localRotation = Quaternion.identity;
            t.gameObject.layer = Layers.HudOnly;
            return t;
        }

        void Update()
        {
            _since += Time.deltaTime;
            // It gets worse when something is near, and it jumps for no reason now and then.
            float near = 1f - Dread.Near;
            _next -= Time.deltaTime * (1f + near * 5f);
            if (_next <= 0f) { _next = Random.Range(4f, 15f); _jump = Random.Range(0.15f, 0.5f); }
            _jump -= Time.deltaTime;
            if (_mat != null)
            {
                _mat.SetFloat(GlitchId, _jump > 0f ? 1f : near * 0.6f);
                _mat.SetFloat(NoiseId, 0.16f + near * 0.3f);
                _mat.SetFloat(SeedId, Mathf.Floor(Time.time * 24f) % 97f);
            }
            _rec.text = Time.time % 1.2f < 0.75f ? "\u25CF REC" : "";
            int s = (int)_since;
            _time.text = $"SP  0:{s / 60:00}:{s % 60:00}";
            var d = System.DateTime.Now;
            _date.text = $"{d.ToString("MMM dd", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant()} 1996  {d:HH:mm}";
        }

        void OnDestroy() { if (_mat != null) Destroy(_mat); }
    }
}
