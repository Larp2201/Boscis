using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A lift: the same cabin on every floor. Press a button inside, the doors close, it hums for a moment, and when they open you're
    /// somewhere else (everybody who stood in it goes along, at the same place in the other cabin).
    /// </summary>
    public class Lift : MonoBehaviour
    {
        public static readonly List<Lift> All = new List<Lift>();
        public const float Half = 1.6f, High = 2.7f;
        const float Ride = 3.2f, Close = 0.7f;

        sealed class Stop { public string Name; public Transform At; public Transform[] Doors; public float Open = 1f; public TextMesh Says; }
        readonly List<Stop> _stops = new List<Stop>();
        int _from = -1, _to;
        float _t;
        bool _moved;
        AudioSource _hum;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        public int Count => _stops.Count;
        public Vector3 Inside(int stop) => _stops[stop].At.position;
        public bool Busy => _from >= 0;
        /// <summary>Is that floor there yet? The ride takes until it is.</summary>
        public System.Func<int, bool> Ready;
        /// <summary>Where it's going, or -1.</summary>
        public int Heading => Busy ? _to : -1;

        /// <summary>Floors: a name, where the middle of the floor is, which way the door faces.</summary>
        public static Lift Create(Transform parent, Transform geo, params KeyValuePair<string, Pose>[] floors) => Create(parent, i => geo, floors);
        /// <summary>The same, and every floor's cabin belongs to its own place.</summary>
        public static Lift Create(Transform parent, System.Func<int, Transform> geo, KeyValuePair<string, Pose>[] floors)
        {
            var l = new GameObject("Lift").AddComponent<Lift>();
            l.transform.SetParent(parent, false);
            for (int i = 0; i < floors.Length; i++) l.Cabin(geo(i), floors[i].Key, floors[i].Value);
            for (int i = 0; i < l._stops.Count; i++) l.Buttons(i, floors);
            return l;
        }

        void Cabin(Transform geo, string name, Pose at)
        {
            var m = new Mason(geo, "LiftCabin", at.position, 0f) { Grime = 0f, Turn = at.rotation };
            const float h = Half, t = 0.12f;
            m.Box("LabFloor", -h, -0.1f, -h, h, 0.02f, h, true, Mason.Side.None);
            m.Box("Metal", -h - t, 0, -h, -h, High, h + t, true, Mason.Side.None);
            m.Box("Metal", h, 0, -h, h + t, High, h + t, true, Mason.Side.None);
            m.Box("Metal", -h, 0, h, h, High, h + t, true, Mason.Side.None);
            m.Box("Metal", -h - t, High, -h - t, h + t, High + t, h + t, true, Mason.Side.None);
            foreach (int s in new[] { -1, 1 }) m.Box("Gunmetal", s < 0 ? -h - t : 1.0f, 0, -h - t, s < 0 ? -1.0f : h + t, High, -h, true, Mason.Side.None);
            m.Box("Gunmetal", -1.0f, 2.25f, -h - t, 1.0f, High, -h, true, Mason.Side.None);
            foreach (float y in new[] { 0.55f, 0.95f }) { m.Beam("Gold", new Vector3(-h + 0.06f, y, -h + 0.4f), new Vector3(-h + 0.06f, y, h - 0.1f), 0.05f); m.Beam("Gold", new Vector3(-h + 0.1f, y, h - 0.06f), new Vector3(h - 0.1f, y, h - 0.06f), 0.05f); }
            m.Box("Light", -0.7f, High - 0.05f, -0.7f, 0.7f, High - 0.01f, 0.7f, false, Mason.Side.Top);
            m.Done();
            var s2 = new Stop { Name = name, At = new GameObject("Stop").transform, Doors = new Transform[2] };
            s2.At.SetParent(transform, false);
            s2.At.localPosition = at.position;
            s2.At.localRotation = at.rotation;
            for (int k = 0; k < 2; k++)
            {
                var d = Make.Box(s2.At, "Door", Vector3.zero, new Vector3(1.0f, 2.25f, 0.06f), "Iron", 0f, true);
                d.layer = Layers.World;
                Make.Box(d.transform, "Edge", new Vector3(k == 0 ? 0.47f : -0.47f, 0, -0.035f), new Vector3(0.04f, 2.2f, 0.02f), "Rubber", 0f, false);
                GameMap.NoNav(d);
                s2.Doors[k] = d.transform;
            }
            s2.Says = Make.Text(s2.At, name, new Vector3(0, 2.47f, -Half - 0.14f), 0.16f, new Color(1f, 0.75f, 0.3f));
            _stops.Add(s2);
            Set(s2);
        }

        static void Set(Stop s) { for (int k = 0; k < 2; k++) s.Doors[k].localPosition = new Vector3((k == 0 ? -1f : 1f) * (0.5f + s.Open * 0.96f), 1.125f, -Half - 0.03f - 0.045f * s.Open); }

        void Buttons(int here, KeyValuePair<string, Pose>[] floors)
        {
            var at = _stops[here].At;
            int n = floors.Length;
            var board = WorldBoard.Create(new Pose(at.TransformPoint(new Vector3(Half - 0.03f, 1.25f, -0.2f)), at.rotation * Quaternion.Euler(0, -90f, 0)), new Vector2(0.95f, 0.3f + n * 0.24f), "", true, at);
            for (int i = 0; i < n; i++)
            {
                int to = i;
                board.AddButton(floors[i].Key, new Vector2(0, (n - 1) * 0.12f - (n - 1 - i) * 0.24f), new Vector2(0.8f, 0.2f), () => Go(here, to)).SetStyle(i == here ? "ButtonOff" : "Button");
            }
        }

        public void Go(int from, int to)
        {
            if (Busy || from == to) return;
            Game.Instance.Emit(new NetAct { Kind = ActKind.Fx, A = 18, B = All.IndexOf(this), F = from * 16 + to, P = Num.N(_stops[from].At.position) });
        }

        /// <summary>On everybody's machine.</summary>
        public static void Move(int lift, int way)
        {
            if (lift < 0 || lift >= All.Count) return;
            var l = All[lift];
            int from = way / 16, to = way % 16;
            if (l.Busy || from < 0 || from >= l._stops.Count || to >= l._stops.Count) return;
            l._from = from;
            l._to = to;
            l._t = 0f;
            l._moved = false;
            Sfx.Play(Sfx.Bell, l._stops[from].At.position, 0.5f);
            l._hum = Sfx.Looped(l._stops[from].At.gameObject, Sfx.Motor, 0f, false);
        }

        bool Holds(Stop s, Vector3 p) { p = s.At.InverseTransformPoint(p); return Mathf.Abs(p.x) < Half + 0.1f && Mathf.Abs(p.z) < Half + 0.1f && p.y > -0.6f && p.y < High + 0.4f; }

        void Update()
        {
            for (int i = 0; i < _stops.Count; i++)
            {
                bool shut = Busy && (i == _from ? _t < Ride + 0.6f : i == _to && _t < Ride + 0.15f);
                float want = shut ? 0f : 1f;
                if (_stops[i].Open == want) continue;
                _stops[i].Open = Mathf.MoveTowards(_stops[i].Open, want, Time.deltaTime / Close);
                Set(_stops[i]);
            }
            if (!Busy) return;
            _t += Time.deltaTime;
            if (!_moved && _t > Ride - 0.3f && Ready != null && !Ready(_to)) _t = Ride - 0.3f;
            var a = _stops[_from];
            var b = _stops[_to];
            if (_hum != null) { _hum.volume = 0.35f * Mathf.Clamp01(_t - 0.4f) * Mathf.Clamp01((Ride - _t) * 2f); _hum.pitch = _to > _from ? 0.6f + _t * 0.08f : 0.85f - _t * 0.08f; }
            var g = Game.Instance;
            bool me = Holds(_moved ? b : a, g.Player.HeadPosition);
            if (me && _t > Close && _t < Ride && Time.frameCount % 6 == 0) g.Player.Buzz(0.08f, 0.03f);
            if (!_moved && _t >= Ride)
            {
                _moved = true;
                Quaternion turn = b.At.rotation * Quaternion.Inverse(a.At.rotation);
                if (me) g.Player.Shift(p => b.At.TransformPoint(a.At.InverseTransformPoint(p)), turn.eulerAngles.y);
                if (g.IsHost && g.Mode != null)
                    foreach (var bot in g.Mode.Bots)
                        if (bot != null && Holds(a, bot.transform.position + Vector3.up * 0.4f)) bot.Warp(b.At.TransformPoint(a.At.InverseTransformPoint(bot.transform.position)), bot.transform.eulerAngles.y + turn.eulerAngles.y);
                Sfx.Play(Sfx.Bell, b.At.position, 0.6f);
            }
            if (_t < Ride + 1.2f) return;
            if (_hum != null) Destroy(_hum);
            _from = -1;
        }
    }
}
