using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>What everybody sees of the band: instruments, the notes that come at you, the audience, and the one behind the curtain.</summary>
    public class BandView : MonoBehaviour
    {
        sealed class Seat { public int Who = -1; public float Anger; public Transform Root; public readonly Transform[] Pads = new Transform[3]; public readonly float[] Lit = new float[3]; }
        static readonly string[] Neon = { "NeonPink", "NeonBlue", "NeonGreen" };
        static readonly string[] Models = { "MicStand", "Guitar", "Synth", "Bass", "Trumpet", "" };
        static BandView _now;
        /// <summary>For the automatic playtest.</summary>
        public static int Hits, Misses, Notes;
        readonly Seat[] _seats = new Seat[ClubMap.Seats.Length];
        readonly List<Transform> _dots = new List<Transform>();
        readonly Vector3[] _was = new Vector3[2];
        readonly List<MonkeyAvatar> _crowd = new List<MonkeyAvatar>();
        List<BandSongs.Note> _mine;
        int _my = -1, _next, _seed;
        float _t, _aim;
        bool _playing;
        MonkeyAvatar _man;
        Transform _gun, _line, _flash;
        Vector3 _look = new Vector3(0, 1.2f, 4f);
        static Game G => Game.Instance;

        void Start()
        {
            _now = this;
            Hits = Misses = Notes = 0;
            for (int i = 0; i < _seats.Length; i++) _seats[i] = Build(i);
            for (int i = 0; i < 14; i++) { var d = Make.Shape(PrimitiveType.Sphere, transform, "Note", Vector3.zero, Vector3.one * 0.075f, Neon[0]).transform; d.gameObject.SetActive(false); _dots.Add(d); }
            // Him
            var spot = new GameObject("Curtain man").transform;
            spot.SetParent(transform, false);
            spot.position = ClubMap.Gap + new Vector3(0, 0, 0.75f);
            _man = MonkeyAvatar.Create(spot, false, Layers.Actor);
            _man.SetLook(new Color(0.09f, 0.08f, 0.08f), "", "Balaclava", false, "PufferBlack");
            var gun = ToolBelt.BuildTool(ToolKind.Weapon, WeaponId.Pistol, null);
            if (gun != null) { _gun = gun.transform; _gun.SetParent(spot, false); }
            _line = Make.Shape(PrimitiveType.Cylinder, transform, "Laser", Vector3.zero, Vector3.one * 0.004f, "NeonRed").transform;
            _flash = Make.Shape(PrimitiveType.Sphere, transform, "Flash", Vector3.zero, Vector3.one * 0.18f, "Light").transform;
            _flash.gameObject.SetActive(false);
            var map = G.Map as ClubMap;
            if (map != null)
                for (int i = 0; i < map.Crowd.Count; i++)
                {
                    var p = map.Crowd[i];
                    var on = new GameObject("Guest").transform;
                    on.SetParent(transform, false);
                    on.SetPositionAndRotation(p.position, p.rotation);
                    var m = MonkeyAvatar.Create(on, false, Layers.Actor);
                    m.SetLook(Color.Lerp(new Color(0.22f, 0.13f, 0.08f), new Color(0.55f, 0.36f, 0.2f), i * 0.37f % 1f), i % 3 == 0 ? "HatCowboy" : "", i % 2 == 0 ? "Balaclava" : "", false, "");
                    Looks.Stand(m, on.position, on.rotation);
                    m.enabled = false;
                    _crowd.Add(m);
                }
        }

        void OnDestroy() { if (_now == this) _now = null; }

        Seat Build(int i)
        {
            var s = new Seat { Root = new GameObject("Seat").transform };
            s.Root.SetParent(transform, false);
            s.Root.position = ClubMap.Seats[i];
            // The players look south (-Z): their left is +X
            if (Models[i] != "") { var g = Make.Model(Models[i], s.Root, null); if (g != null) { g.transform.localPosition = Models[i] == "MicStand" ? new Vector3(0, 0, -0.75f) : new Vector3(0.74f, i == 1 || i == 3 ? 0.5f : 0f, -0.3f); g.transform.localRotation = Quaternion.Euler(i == 1 || i == 3 ? -12f : 0f, Models[i] == "MicStand" ? 0f : 165f, 0) * g.transform.localRotation; } }
            var stand = Make.Model("BandPads", s.Root, null);
            if (stand != null) stand.transform.localPosition = new Vector3(0, 0, -0.46f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = Pad(k) + new Vector3(0, 0.01f, 0); // on top of the skin and its hoop, not in it: they flickered through each other
                s.Pads[k] = Make.Shape(PrimitiveType.Cylinder, s.Root, "Pad", at, new Vector3(0.2f, 0.006f, 0.2f), Neon[k]).transform;
            }
            if (i == 1 || i == 3) { var st = Make.Model("GuitarStand", s.Root, null); if (st != null) { st.transform.localPosition = new Vector3(0.74f, 0, -0.3f); st.transform.localRotation = Quaternion.Euler(0, 165f, 0) * st.transform.localRotation; } }
            foreach (var c in s.Root.GetComponentsInChildren<Collider>()) Destroy(c);
            return s;
        }
        static Vector3 Pad(int k) => new Vector3(0.265f * (1 - k), PadHigh, -0.46f);
        const float PadHigh = 0.34f; // your belly, not your eyes

        public void Hear(RoundInfo r)
        {
            _playing = r.Phase == RoundPhase.Playing;
            float t = _playing ? BandSongs.Long - r.Time : 0f; // (the countdown has a clock of its own: every note used to be over before it began)
            if (t < _t - 1f) _next = 0;
            _t = Mathf.Abs(t - _t) > 0.25f ? t : Mathf.Lerp(_t, t, 0.2f);
            if (_seats[0] == null) return;
            foreach (var s in _seats) { s.Who = -1; s.Anger = 0f; }
            int mine = -1;
            foreach (var o in r.Options)
            {
                var p = o.Split(' ');
                int who, seat, anger;
                if (p.Length != 4 || p[0] != "seat" || !int.TryParse(p[1], out who) || !int.TryParse(p[2], out seat) || !int.TryParse(p[3], out anger) || seat < 0 || seat >= _seats.Length) continue;
                if (_seats[seat].Who < 0 || who == G.MyId) { _seats[seat].Who = who; _seats[seat].Anger = anger; }
                if (who == G.MyId) mine = seat;
            }
            if (mine == _my && r.Extra == _seed) return;
            _my = mine; _seed = r.Extra; _next = 0;
            _mine = mine >= 0 ? BandSongs.For(mine, _seed) : null;
            while (_mine != null && _next < _mine.Count && _mine[_next].At < _t - 0.2f) _next++;
        }

        /// <summary>Somebody played a note (pitch), or he fired (-1).</summary>
        public static void Heard(int who, float pitch, Vector3 at)
        {
            var v = _now;
            if (v == null) return;
            if (pitch < 0f)
            {
                Vector3 from = v._gun != null ? v._gun.position : ClubMap.Gap;
                Sfx.Play(Sfx.BigShot, from, 1f);
                v._look = at;
                v._flash.position = from + (at - from).normalized * 0.3f;
                v._flash.gameObject.SetActive(true);
                v.Invoke("Dark", 0.07f);
                return;
            }
            for (int i = 0; i < v._seats.Length; i++)
            {
                if (v._seats[i].Who != who || i == v._my) continue;
                v.Sound(i, Random.Range(0, 3), pitch, 0.55f);
            }
        }
        void Dark() { if (_flash != null) _flash.gameObject.SetActive(false); }

        void Sound(int seat, int pad, float pitch, float loud)
        {
            _seats[seat].Lit[pad] = 1f;
            Vector3 at = _seats[seat].Root.position + Vector3.up * 0.7f;
            if (seat == 5) { Sfx.Note(pad == 0 ? Sfx.Kick : pad == 1 ? Sfx.Snare : Sfx.Hat, at, loud, 1f); if (pad < 2) Sfx.Note(Sfx.Hat, at, loud * 0.4f, 1f); return; }
            // The guitar's an E, everything else is a C
            var clip = seat == 0 ? Sfx.Wah : seat == 1 ? Sfx.Guitar : seat == 2 ? Sfx.Keys : seat == 3 ? Sfx.BassNote : Sfx.BrassNote;
            Sfx.Note(clip, at, loud, seat == 0 ? pitch * 1.335f : seat == 1 ? pitch * 1.587f : pitch);
        }

        void Answer(bool hit, BandSongs.Note n)
        {
            if (hit) Hits++; else Misses++;
            G.Do(new NetAct { Kind = ActKind.Perk, A = hit ? 1 : 0, F = n.Pitch });
        }

        void Update()
        {
            if (_seats[0] == null || G == null || G.Player == null) return;
            float dt = Time.deltaTime;
            if (_playing) _t += dt;
            foreach (var s in _seats) for (int k = 0; k < 3; k++) { s.Lit[k] = Mathf.Max(0f, s.Lit[k] - dt * 5f); s.Pads[k].localScale = new Vector3(0.2f, 0.006f + s.Lit[k] * 0.03f, 0.2f) * (1f + s.Lit[k] * 0.12f); }
            Mine(dt);
            Him(dt);
        }

        void Mine(float dt)
        {
            var rig = G.Player;
            int shown = 0;
            if (_mine != null && _my >= 0 && !rig.Dead && _playing)
            {
                var root = _seats[_my].Root;
                const float Lead = 2.1f, Late = 0.24f;
                while (_next < _mine.Count && _mine[_next].At < _t - Late) Answer(false, _mine[_next++]);
                for (int i = _next; i < _mine.Count && shown < _dots.Count; i++)
                {
                    float left = _mine[i].At - _t;
                    if (left > Lead) break;
                    // Down a slope, out of the dark above the audience, onto the pad.
                    var d = _dots[shown++];
                    d.position = root.TransformPoint(Pad(_mine[i].Pad) + new Vector3(0, 0.03f + left * 0.32f, -left * 0.85f));
                    d.localScale = Vector3.one * (Mathf.Abs(left) < 0.12f ? 0.1f : 0.075f);
                    var r = d.GetComponent<Renderer>();
                    r.sharedMaterial = Palette.Mat(Neon[_mine[i].Pad]);
                    if (!d.gameObject.activeSelf) d.gameObject.SetActive(true);
                }
                Notes = shown;
                for (int h = 0; h < 2; h++)
                {
                    var hand = h == 0 ? rig.LeftHandVisual : rig.RightHandVisual;
                    if (hand == null) continue;
                    Vector3 now = root.InverseTransformPoint(hand.position), was = _was[h];
                    _was[h] = now;
                    if (dt <= 0f || (was.y - now.y) / dt < 0.35f) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 p = Pad(k);
                        float top = p.y + 0.09f;
                        if (was.y < top || now.y >= top || new Vector2(now.x - p.x, now.z - p.z).magnitude > 0.17f) continue;
                        Strike(k, h == 0);
                        break;
                    }
                }
            }
            for (int i = shown; i < _dots.Count; i++) if (_dots[i].gameObject.activeSelf) _dots[i].gameObject.SetActive(false);
        }

        void Strike(int pad, bool left)
        {
            XRInputs.Buzz(Digits.Node(left), 0.45f, 0.05f);
            for (int i = _next; i < _mine.Count && _mine[i].At < _t + 0.26f; i++)
            {
                if (_mine[i].Pad != pad) continue;
                var n = _mine[i];
                while (_next < i) Answer(false, _mine[_next++]);
                _next++;
                Sound(_my, pad, n.Pitch, 0.9f);
                Answer(true, n);
                return;
            }
            Sound(_my, pad, 0.94f, 0.35f); // nothing there: it sounds wrong, but he lets it go
        }

        /// <summary>For the automatic playtest: plays the next note as if you hit it (true: it was close enough).</summary>
        public static bool Cheat()
        {
            var v = _now;
            if (v == null || v._mine == null || v._next >= v._mine.Count || Mathf.Abs(v._mine[v._next].At - v._t) > 0.2f) return false;
            v.Strike(v._mine[v._next].Pad, true);
            return true;
        }

        void Him(float dt)
        {
            if (_man == null) return;
            // He watches whoever plays worst. When he's fed up you see the red line.
            Seat worst = null;
            foreach (var s in _seats) if (s.Who >= 0 && (worst == null || s.Anger > worst.Anger)) worst = s;
            var av = worst != null ? G.AvatarOf(worst.Who) : null;
            Vector3 want = worst != null && worst.Who == G.MyId ? G.Player.HeadPosition : av != null ? av.Body.position : new Vector3(0, 1.3f, 4f);
            _look = Vector3.Lerp(_look, want, 1f - Mathf.Exp(-3.5f * dt));
            bool cross = worst != null && worst.Anger > 55f && _playing;
            _aim = Mathf.MoveTowards(_aim, cross ? 1f : 0.25f, dt * 1.6f);
            var spot = _man.transform.parent != null ? _man.transform.parent : _man.transform;
            Vector3 h = ClubMap.Gap + new Vector3(Mathf.Sin(Time.time * 0.6f) * 0.05f, MonkeyAvatar.BodyLength, 0.62f), d = _look - h;
            var q = Quaternion.LookRotation(new Vector3(d.x, 0, d.z));
            Vector3 r = h + q * Vector3.Lerp(new Vector3(0.22f, -0.42f, 0.2f), new Vector3(0.12f, -0.1f, 0.5f), _aim);
            var hand = Fist.HandFor(q, false);
            _man.Pose(h, q, h + q * new Vector3(-0.26f, -0.5f, 0.12f), q * Quaternion.Euler(20f, 0, 0), r, hand, Curl.Fist, Curl.OnGun(0f));
            Vector3 way = (_look - r).normalized;
            if (_gun != null) _gun.SetPositionAndRotation(r + hand * Fist.Palm, Quaternion.LookRotation(Vector3.Lerp(q * new Vector3(0, -0.7f, 0.7f), way, _aim)));
            if (_line.gameObject.activeSelf != (cross && _aim > 0.9f)) _line.gameObject.SetActive(cross && _aim > 0.9f);
            if (!_line.gameObject.activeSelf) return;
            Vector3 a = r + way * 0.25f, b = _look - way * 0.12f;
            _line.position = (a + b) * 0.5f;
            _line.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
            _line.localScale = new Vector3(0.004f, (b - a).magnitude * 0.5f, 0.004f);
        }
    }
}
