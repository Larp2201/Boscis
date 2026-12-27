using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The plane you jump out of, the crates on their parachutes, and a line on the ground where the circle will stop.</summary>
    public class RoyaleView : MonoBehaviour
    {
        static Game G => Game.Instance;
        sealed class Drop { public Transform Root; public Vector3 At; public float Y, Smoke; public bool Seen; }
        readonly Dictionary<int, Drop> _drops = new Dictionary<int, Drop>();
        Transform _plane;
        LineRenderer _line;
        Vector3 _from;
        float _yaw, _t = -1f, _r, _shown;
        Vector2 _mid;
        AudioSource _hum;
        public static bool Plane { get; private set; }

        static float N(string[] p, int i) { float f; return i < p.Length && float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : 0f; }

        public void Hear(RoundInfo r)
        {
            foreach (var d in _drops.Values) d.Seen = false;
            bool plane = false;
            foreach (var o in r.Options)
            {
                if (o.StartsWith("stat-plane")) { var p = o.Split(' '); _from = new Vector3(N(p, 1), N(p, 2), N(p, 3)); _yaw = N(p, 4); float t = N(p, 5); if (Mathf.Abs(t - _t) > 0.6f) _t = t; plane = true; }
                else if (o.StartsWith("stat-ring")) { var p = o.Split(' '); _mid = new Vector2(N(p, 1), N(p, 2)); _r = N(p, 3); }
                else if (o.StartsWith("stat-drop"))
                {
                    var p = o.Split(' ');
                    int id = (int)N(p, 1);
                    Drop d;
                    if (!_drops.TryGetValue(id, out d))
                    {
                        d = new Drop { Root = new GameObject("Drop").transform, At = new Vector3(N(p, 2), N(p, 3), N(p, 4)), Y = N(p, 5) };
                        d.Root.SetParent(transform, false);
                        Make.Model("SupplyCrate", d.Root);
                        var c = Make.Model("Parachute", d.Root);
                        if (c != null) { c.transform.localPosition = Vector3.up * 0.4f; c.transform.localScale *= 1.6f; }
                        Layers.SetRecursive(d.Root.gameObject, Layers.Actor);
                        _drops[id] = d;
                    }
                    d.Seen = true;
                    d.Y = N(p, 5);
                }
            }
            if (!plane) _t = -1f;
            List<int> gone = null;
            foreach (var d in _drops) if (!d.Value.Seen) (gone ?? (gone = new List<int>())).Add(d.Key);
            if (gone != null) foreach (int i in gone) { Destroy(_drops[i].Root.gameObject); _drops.Remove(i); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Plane = _t >= 0f;
            if (Plane)
            {
                _t += dt;
                if (_plane == null) { _plane = new GameObject("RoyalePlane").transform; _plane.SetParent(transform, false); Make.Model("Airliner", _plane); Layers.SetRecursive(_plane.gameObject, Layers.Actor); Sfx.Play(Sfx.Whirr, _from, 1f); }
                var turn = Quaternion.Euler(0, _yaw, 0);
                _plane.SetPositionAndRotation(_from + turn * Vector3.forward * (_t * 24f + 45f) + Vector3.up * _t * 0.8f, turn * Quaternion.Euler(-3f, 0, Mathf.Sin(_t * 0.7f) * 3f));
            }
            else if (_plane != null) { Destroy(_plane.gameObject); _plane = null; }
            foreach (var d in _drops.Values)
            {
                Vector3 to = d.At + Vector3.up * Mathf.Max(0f, d.Y);
                d.Root.position = d.Root.position.sqrMagnitude < 0.01f ? to : Vector3.Lerp(d.Root.position, to, 1f - Mathf.Exp(-6f * dt));
                d.Root.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 6f, Time.time * 14f, Mathf.Cos(Time.time * 0.9f) * 6f);
                d.Smoke -= dt;
                if (d.Smoke < 0f) { d.Smoke = 0.22f; Gore.Dust(d.At + Vector3.up * 0.3f, Vector3.up * 2.4f, 5); }
            }
            Line();
        }

        /// <summary>Where the circle will stop next: white, on the ground.</summary>
        void Line()
        {
            if (_r <= 0f) return;
            if (_line == null)
            {
                var go = new GameObject("NextRing") { layer = Layers.Actor };
                go.transform.SetParent(transform, false);
                _line = go.AddComponent<LineRenderer>();
                _line.sharedMaterial = Palette.Tinted("Zone", new Color(1f, 1f, 1f, 0.7f));
                _line.loop = true; _line.positionCount = 72; _line.widthMultiplier = 0.35f;
                _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _line.alignment = LineAlignment.View;
            }
            float sum = _r + _mid.x * 3f + _mid.y * 7f;
            if (Mathf.Approximately(sum, _shown)) return;
            _shown = sum;
            float y = G.Map.Spawn.position.y;
            for (int i = 0; i < 72; i++)
            {
                float a = i / 72f * Mathf.PI * 2f;
                Vector3 p = new Vector3(_mid.x + Mathf.Cos(a) * _r, y + 25f, _mid.y + Mathf.Sin(a) * _r);
                RaycastHit hit;
                p.y = Physics.Raycast(p, Vector3.down, out hit, 60f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point.y + 0.35f : y + 0.35f;
                _line.SetPosition(i, p);
            }
        }
    }
}
