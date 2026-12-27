using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Things in the hall to mess around with: a marimba and bongos, a punch bag, a tyre on a rope, a hoop, a radio, and a little
    /// robot that cleans the floor. They answer to every hand in the room, yours, other people's and the bots', on each machine by itself
    /// (only the ball is a real thing that's the same for everybody: FreeRoam puts it there).
    /// </summary>
    public sealed class Toys : MonoBehaviour
    {
        /// <summary>Somebody's hand: where it was a moment ago, where it is, and for your own the fingertip.</summary>
        struct Paw { public int Id, Finger, Key; public bool Left, Bot, Mine, Tap; public Vector3 Was, At, WasTip, Tip, V; }
        struct Seen { public Vector3 At, Tip; public int Frame; }

        sealed class Pad
        {
            public Transform On;
            public Vector3 At;                   // the middle of its top, in the space of On
            public Vector2 Half;                 // how far it goes; round when y is 0
            public System.Func<AudioClip> Clip;
            public float Pitch = 1f, Volume = 1f, Flash, Rest;
            /// <summary>Whoever hit it and hasn't come up again: a hand that lies there, or shakes a little, doesn't go on playing.</summary>
            public readonly HashSet<int> Down = new HashSet<int>();
            public Transform Glow;
            public bool Wide;                    // a drum of the kit: with a stick, or the whole hand
        }

        sealed class Swinger
        {
            public Transform Hang;
            public float Length, Radius, Drag, Mass, Yaw;
            public Vector2 Lean, Speed;          // radians, along x and z
            public System.Action<Paw, float> Hit;
            public float Rest;
        }

        static Game G => Game.Instance;
        /// <summary>What was touched last (the playtest looks at this).</summary>
        public static string Last = "";
        readonly List<Paw> _paws = new List<Paw>();
        readonly Dictionary<int, Seen> _seen = new Dictionary<int, Seen>();
        readonly List<Pad> _pads = new List<Pad>();
        readonly List<Swinger> _swings = new List<Swinger>();
        static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16 }; // C D E G A C D E: whatever you hit, it sounds all right

        /// <summary>Fills the hall. Fixed things (the tree, stands, tables) are the map's own.</summary>
        public static Toys Create(Transform parent)
        {
            var go = new GameObject("Toys");
            go.transform.SetParent(parent, false);
            return go.AddComponent<Toys>();
        }

        // ---------------------------------------------------------------- putting them there

        /// <summary>The bars of a marimba that stands here.</summary>
        public void Marimba(Vector3 at, float yaw, float scale)
        {
            var on = Spot("Marimba", at, yaw, scale);
            for (int k = 0; k < 8; k++)
            {
                float x = -(k - 3.5f) * 0.115f, length = 0.46f - k * 0.026f;
                _pads.Add(new Pad { On = on, At = new Vector3(x, 0.64f, 0), Half = new Vector2(0.055f, length * 0.5f), Clip = () => Sfx.Marimba, Pitch = Mathf.Pow(2f, Scale[k] / 12f), Volume = 0.75f,
                    Glow = Lit(on, PrimitiveType.Cube, new Vector3(x, 0.642f, 0), new Vector3(0.09f, 0.004f, length * 0.96f)) });
            }
        }

        /// <summary>The old synth on the stage: fifteen white keys from C to C and on, one finger each.</summary>
        public void Synth(Vector3 at, float yaw)
        {
            var on = Spot("Synth", at, yaw, 1f);
            int[] major = { 0, 2, 4, 5, 7, 9, 11 };
            for (int k = 0; k < 15; k++)
            {
                float x = -0.33f + k * 0.0471f;
                _pads.Add(new Pad { On = on, At = new Vector3(x, 0.648f, -0.05f), Half = new Vector2(0.0225f, 0.06f), Clip = () => Sfx.Keys, Pitch = Mathf.Pow(2f, (major[k % 7] + k / 7 * 12 - 12) / 12f), Volume = 0.8f,
                    Glow = Lit(on, PrimitiveType.Cube, new Vector3(x, 0.650f, -0.05f), new Vector3(0.042f, 0.003f, 0.11f)) });
            }
        }

        public void Bongos(Vector3 at, float yaw, float scale)
        {
            var on = Spot("Bongos", at, yaw, scale);
            _pads.Add(new Pad { On = on, At = new Vector3(0.185f, 0.622f, 0), Half = new Vector2(0.16f, 0), Clip = () => Sfx.BongoLow, Glow = Lit(on, PrimitiveType.Cylinder, new Vector3(0.185f, 0.624f, 0), new Vector3(0.27f, 0.002f, 0.27f)) });
            _pads.Add(new Pad { On = on, At = new Vector3(-0.165f, 0.622f, 0), Half = new Vector2(0.135f, 0), Clip = () => Sfx.BongoHigh, Glow = Lit(on, PrimitiveType.Cylinder, new Vector3(-0.165f, 0.624f, 0), new Vector3(0.22f, 0.002f, 0.22f)) });
        }

        /// <summary>Drums and cymbals: where they are in the model (tools/blender/make_lab.py, DrumKit). Sit behind it, grip = sticks, trigger = the big one.</summary>
        public void DrumKit(Vector3 at, float yaw)
        {
            var on = _kit = Spot("DrumKit", at, yaw, 1f);
            System.Action<Vector3, float, System.Func<AudioClip>, float, float> pad = (p, r, clip, pitch, loud) =>
                _pads.Add(new Pad { On = on, At = p, Half = new Vector2(r, 0), Clip = clip, Pitch = pitch, Volume = loud, Wide = true, Glow = Lit(on, PrimitiveType.Cylinder, p + Vector3.up * 0.008f, new Vector3(r * 1.9f, 0.002f, r * 1.9f)) });
            pad(new Vector3(-0.30f, 0.52f, -0.22f), 0.165f, () => Sfx.Snare, 1f, 1f);
            pad(new Vector3(0.36f, 0.50f, -0.24f), 0.20f, () => Sfx.Tom, 0.72f, 1f);
            pad(new Vector3(-0.16f, 0.72f, 0.16f), 0.135f, () => Sfx.Tom, 1.35f, 1f);
            pad(new Vector3(0.16f, 0.72f, 0.16f), 0.145f, () => Sfx.Tom, 1.05f, 1f);
            pad(new Vector3(-0.52f, 0.78f, -0.02f), 0.165f, () => Sfx.Hat, 1f, 0.8f);
            pad(new Vector3(-0.46f, 0.98f, 0.36f), 0.20f, () => Sfx.Crash, 1f, 0.9f);
            pad(new Vector3(0.50f, 0.92f, 0.22f), 0.235f, () => Sfx.Ride, 1f, 0.8f);
            for (int i = 0; i < 2; i++)
            {
                var s = _sticks[i] = Make.Shape(PrimitiveType.Cylinder, transform, "Stick", Vector3.zero, new Vector3(0.016f, StickLong * 0.5f, 0.016f), "Plank").transform;
                s.gameObject.layer = Layers.Actor;
                s.gameObject.SetActive(false);
            }
        }

        Transform _kit;
        readonly Transform[] _sticks = new Transform[2];
        readonly bool[] _foot = new bool[2];
        const float StickLong = 0.34f;

        /// <summary>You're at the drums: the hands that squeeze hold sticks. True: this one does, and here's where its tip is.</summary>
        public static int Kicks;
        bool Stick(PlayerRig rig, bool left, Transform hand, out Vector3 tip)
        {
            tip = Vector3.zero;
            var s = _sticks[left ? 0 : 1];
            if (s == null) return false;
            var node = Digits.Node(left);
            bool near = rig.InVR && !rig.Dead && hand != null && (rig.HeadPosition - _kit.TransformPoint(0, 0.95f, -0.75f)).sqrMagnitude < 1.1f * 1.1f && !rig.Tools.HandBusy(node);
            bool foot = near && XRInputs.Trigger(node) > 0.5f;
            if (foot && !_foot[left ? 0 : 1])
            {
                Sfx.Play(Sfx.Kick, _kit.position + Vector3.up * 0.3f, 1f);
                XRInputs.Buzz(node, 0.5f, 0.05f);
                Last = "DrumKit kick"; Kicks++;
            }
            _foot[left ? 0 : 1] = foot;
            bool held = near && XRInputs.Grip(node) > 0.5f;
            if (s.gameObject.activeSelf != held) s.gameObject.SetActive(held);
            if (!held) return false;
            // Out of the thumb's side of your fist, forward.
            Vector3 way = (hand.right * (left ? 0.62f : -0.62f) + hand.forward).normalized, from = hand.position + hand.forward * 0.03f - hand.up * 0.02f - way * 0.05f;
            tip = from + way * StickLong;
            s.position = from + way * StickLong * 0.5f;
            s.rotation = Quaternion.FromToRotation(Vector3.up, way);
            return true;
        }

        /// <summary>A bag to punch. How hard is on the sign: the last one, and the best one yet.</summary>
        public void Bag(Vector3 hook, Vector3 sign, float signYaw)
        {
            var hang = Hang("PunchBag", hook, 0f);
            var said = Make.Text(transform, "", sign, 0.34f, new Color(1f, 0.75f, 0.2f));
            var top = Make.Text(transform, "", sign + Vector3.down * 0.26f, 0.13f, new Color(1f, 0.9f, 0.7f));
            said.transform.localRotation = top.transform.localRotation = Quaternion.Euler(0, signYaw + 180f, 0);
            int best = 0;
            _swings.Add(new Swinger { Hang = hang, Length = 1.0f, Radius = 0.185f, Drag = 0.9f, Mass = 1.5f, Hit = (p, speed) =>
            {
                Sfx.Play(speed > 4.5f ? Sfx.Slam : Sfx.Hit, p.At, Mathf.Clamp(speed / 5f, 0.4f, 1f));
                int score = Mathf.RoundToInt(Mathf.Min(speed * 13f, 999f));
                if (score > best) best = score;
                said.text = score.ToString();
                top.text = "BEST " + best;
            } });
        }

        public void Tyre(Vector3 hook, float yaw)
        {
            _swings.Add(_tyre = new Swinger { Hang = Hang("TyreSwing", hook, yaw), Length = 2.05f, Radius = 0.4f, Drag = 0.22f, Mass = 1.2f, Yaw = yaw, Hit = (p, speed) => Sfx.Play(Sfx.Creak, hook, 0.35f) });
        }

        Transform _radio;
        AudioSource _tune;
        float _slap;
        public void Radio(Vector3 at, float yaw)
        {
            _radio = Spot("Radio", at, yaw, 1f);
            Make.Model("Radio", _radio);
            Relayer(_radio.gameObject);
            _tune = Sfx.Looped(_radio.gameObject, Sfx.Radio, 0.16f, false);
            _tune.minDistance = 1.2f;
            _tune.maxDistance = 11f;
            _tune.rolloffMode = AudioRolloffMode.Linear;
        }

        Transform _robo;
        Vector3 _roboGoal;
        float _roboThink, _roboSpin, _roboHello;
        public void Robo(Vector3 at)
        {
            _robo = Spot("Robo", at, 0f, 1f);
            _roboGoal = at;
            Make.Model("Robo", _robo);
            Relayer(_robo.gameObject);
        }

        sealed class Basket { public Vector3 Rim; public int Points; public TextMesh Score; }
        readonly List<Basket> _hoops = new List<Basket>();
        readonly Dictionary<int, float> _ballWas = new Dictionary<int, float>();
        /// <summary>The middle of the rim, and where the count is.</summary>
        public void Hoop(Vector3 rim, Vector3 sign, float signYaw)
        {
            var score = Make.Text(transform, "0", sign, 0.4f, new Color(1f, 0.55f, 0.15f));
            score.transform.localRotation = Quaternion.Euler(0, signYaw + 180f, 0);
            _hoops.Add(new Basket { Rim = rim, Score = score });
        }

        Transform Spot(string name, Vector3 at, float yaw, float scale)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            t.localScale = Vector3.one * scale;
            return t;
        }

        Transform Hang(string model, Vector3 hook, float yaw)
        {
            var t = Spot(model, hook, yaw, 1f);
            Make.Model(model, t);
            Relayer(t.gameObject);
            return t;
        }

        static void Relayer(GameObject go) => Layers.SetRecursive(go, Layers.Actor);

        /// <summary>The bit that lights up when you hit it.</summary>
        static Transform Lit(Transform on, PrimitiveType shape, Vector3 at, Vector3 size)
        {
            var go = Make.Shape(shape, on, "Lit", at, size, "Glow");
            go.layer = Layers.Actor;
            go.SetActive(false);
            return go.transform;
        }

        // ---------------------------------------------------------------- every frame

        // Late: the rig has put your hands where they belong by then. In between they've moved along with your body,
        // and with your other hand on the floor a clean hit looked like a slow slide that never counted.
        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Map == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            // Nobody in the hall? (You're in the mine.)
            Vector3 me = G.Player.HeadPosition;
            bool here = me.z > -26f;
            if (_tune != null) { float loud = here && _on ? 0.16f : 0f; _tune.volume = Mathf.MoveTowards(_tune.volume, loud, dt * 0.5f); }
            if (!here) return;
            Look(Mathf.Max(Time.deltaTime, 1e-4f));
            foreach (var p in _pads) Play(p, dt);
            if (_tyre != null) Ride(dt);
            foreach (var s in _swings) Swing(s, dt);
            if (_radio != null) Listen(dt);
            if (_robo != null) Clean(me, dt);
            Watch();
            if (_bubbles != null) Rise();
        }

        readonly bool[] _over = new bool[2];
        /// <summary>Every hand in the room.</summary>
        void Look(float dt)
        {
            _paws.Clear();
            var rig = G.Player;
            if (!rig.Dead)
            {
                // Your own hands: every finger by itself.
                foreach (bool left in new[] { true, false })
                {
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    Vector3 end;
                    if (_kit != null && Stick(rig, left, hand, out end)) { See(G.MyId, left, false, hand, end, dt); continue; }
                    if (!rig.Dabs(left)) { See(G.MyId, left, false, hand, PokeButton.Tip(hand, left ? rig.LeftFist : rig.RightFist), dt); continue; }
                    bool small = false;
                    for (int f = 0; f < 3; f++)
                    {
                        Vector3 tip = rig.Fingertip(left, f);
                        foreach (var p in _pads) if (Over(p, tip, _over[left ? 0 : 1] ? 0.24f : 0.17f)) small = true;
                        See(G.MyId, left, false, hand, tip, dt, f, true);
                    }
                    // (once over it, it takes more to get away: or your fingers open and close all the time at the edge)
                    _over[left ? 0 : 1] = small;
                    if (small) rig.Delicate(left);
                }
            }
            foreach (var r in G.Net.Remotes) if (r != null && r.Avatar != null) Both(r.Id, false, r.Avatar, dt);
            foreach (var t in NetThing.All.Values) if (t != null && t.Kind == NetThing.Runner && t.Avatar != null && !t.Limp) Both(t.Id, true, t.Avatar, dt);
        }

        void Both(int id, bool bot, MonkeyAvatar a, float dt)
        {
            if (a.Arms == 0) return;
            See(id, true, bot, a.LeftHand, a.LeftHand.position + a.LeftHand.forward * 0.08f, dt);
            See(id, false, bot, a.RightHand, a.RightHand.position + a.RightHand.forward * 0.08f, dt);
        }

        void See(int id, bool left, bool bot, Transform hand, Vector3 tip, float dt, int finger = 0, bool mine = false)
        {
            if (hand == null) return;
            int key = id * 8 + finger * 2 + (left ? 0 : 1);
            Seen was;
            Vector3 at = hand.position;
            bool known = _seen.TryGetValue(key, out was) && Time.frameCount - was.Frame < 4 && (was.At - at).sqrMagnitude < 1f;
            _seen[key] = new Seen { At = at, Tip = tip, Frame = Time.frameCount };
            if (!known) return;
            _paws.Add(new Paw { Id = id, Key = key, Finger = finger, Mine = mine, Tap = mine && Digits.Tap(left, finger), Left = left, Bot = bot, Was = was.At, At = at, WasTip = was.Tip, Tip = tip, V = (at - was.At) / dt });
        }

        void Feel(Paw p, float strength) { if (p.Id == G.MyId) XRInputs.Buzz(p.Left ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand, Mathf.Clamp01(strength), 0.05f); }

        void Play(Pad pad, float dt)
        {
            pad.Rest -= dt;
            if (pad.Flash > 0f)
            {
                pad.Flash -= dt * 5f;
                if (pad.Flash <= 0f) pad.Glow.gameObject.SetActive(false);
            }
            float top = pad.On.TransformPoint(pad.At).y;
            foreach (var p in _paws) if (pad.Down.Count > 0 && Mathf.Min(p.Tip.y, p.WasTip.y) > top + 0.085f) pad.Down.Remove(p.Key);
            if (pad.Rest > 0f) return;
            foreach (var p in _paws)
            {
                if ((p.At - pad.On.position).sqrMagnitude > 2.2f) continue;
                if (!p.Tap && (pad.Down.Contains(p.Key) || p.V.y > -0.12f)) continue;
                // A finger of yours comes down on it, or taps while it's over it. The flat hand only counts on a drum.
                bool tapped = p.Tap && Over(pad, p.Tip, 0.17f);
                if (!tapped && !(p.Mine && p.Finger == 2) && !Struck(pad, p.WasTip, p.Tip, p.Mine ? Skin : 0.04f) && !(p.Finger == 0 && (!p.Mine || pad.Half.y <= 0f) && Struck(pad, p.Was, p.At, 0.04f))) continue;
                var on = pad;
                // A bot hits about the same spot every time. It means well: give it a tune.
                if (p.Bot && pad.Wide) { var kit = _pads.FindAll(x => x.Wide); on = kit[Random.Range(0, kit.Count)]; if (on.Rest > 0f) on = pad; }
                else if (p.Bot && pad.Half.y > 0f) { on = _pads[Random.Range(0, 8)]; if (on.Rest > 0f || on.Half.y <= 0f) on = pad; }
                on.Rest = pad.Rest = p.Bot ? 0.3f : 0.09f;
                if (!p.Mine || !tapped) for (int f = 0; f < 3; f++) pad.Down.Add(p.Mine ? p.Id * 8 + f * 2 + (p.Left ? 0 : 1) : p.Key);
                float hard = tapped ? 0.7f : Mathf.Clamp(-p.V.y / 2.2f, 0.35f, 1f);
                Sfx.Note(on.Clip(), on.On.TransformPoint(on.At), on.Volume * hard * (p.Bot ? 0.45f : 1f), on.Pitch);
                on.Flash = 1f;
                on.Glow.gameObject.SetActive(true);
                Feel(p, 0.25f + hard * 0.5f);
                if (!p.Bot) Last = on.On.name + " " + on.Pitch.ToString("0.00");
                return;
            }
        }

        /// <summary>Your hand stops a few centimetres over whatever it lies on: with less than this, a flat slap never got down to the drum.</summary>
        const float Skin = 0.052f;

        /// <summary>From above to on it, in this frame.</summary>
        static bool Struck(Pad pad, Vector3 was, Vector3 now, float lift)
        {
            float top = pad.On.TransformPoint(pad.At).y + lift;
            if (was.y <= top || now.y > top || was.y - now.y < 0.0005f) return false;
            Vector3 p = pad.On.InverseTransformPoint(Vector3.Lerp(was, now, (was.y - top) / (was.y - now.y))) - pad.At;
            return pad.Half.y > 0f ? Mathf.Abs(p.x) <= pad.Half.x && Mathf.Abs(p.z) <= pad.Half.y : p.x * p.x + p.z * p.z <= pad.Half.x * pad.Half.x;
        }

        /// <summary>Is this right above it, no higher than that?</summary>
        static bool Over(Pad pad, Vector3 at, float high)
        {
            float up = at.y - pad.On.TransformPoint(pad.At).y;
            if (up < -0.06f || up > high) return false;
            Vector3 p = pad.On.InverseTransformPoint(at) - pad.At;
            return pad.Half.y > 0f ? Mathf.Abs(p.x) <= pad.Half.x && Mathf.Abs(p.z) <= pad.Half.y : p.x * p.x + p.z * p.z <= pad.Half.x * pad.Half.x;
        }

        void Swing(Swinger s, float dt)
        {
            s.Rest -= dt;
            Vector3 hook = s.Hang.position, down = s.Hang.rotation * Vector3.down;
            foreach (var p in _paws)
            {
                if (p.Finger > 0 || _riding && s == _tyre && p.Id == G.MyId) continue;
                Vector3 d = p.At - hook;
                float along = Vector3.Dot(d, down);
                if (along < s.Length - 0.62f || along > s.Length + 0.62f) continue;
                Vector3 off = d - down * along;
                off.y = 0;
                float r = s.Radius + 0.05f, dist = off.magnitude;
                if (dist > r || dist < 0.001f) continue;
                Vector3 away = -off / dist;
                float speed = Vector3.Dot(p.V, away);
                // It gives way to your hand, and takes some of its speed along.
                float push = (r - dist) / along;
                s.Lean += new Vector2(away.x, away.z) * push;
                float have = Vector2.Dot(s.Speed, new Vector2(away.x, away.z)) * along, more = Mathf.Max(0f, speed - have) / (along * s.Mass);
                s.Speed += new Vector2(away.x, away.z) * more;
                if (s.Rest > 0f || speed - have < 1.1f) continue;
                s.Rest = 0.22f;
                s.Hit(p, speed - have);
                if (!p.Bot) Last = s.Hang.name;
                Feel(p, speed / 5f);
            }
            s.Lean = Vector2.ClampMagnitude(s.Lean, 1.05f);
            s.Speed -= s.Lean * (9.81f / s.Length) * dt;
            s.Speed *= Mathf.Exp(-s.Drag * dt);
            s.Speed = Vector2.ClampMagnitude(s.Speed, 7f);
            s.Lean += s.Speed * dt;
            if (s.Lean.sqrMagnitude < 1e-7f && s.Speed.sqrMagnitude < 1e-6f) return;
            Vector3 way = new Vector3(Mathf.Sin(s.Lean.x), 0, Mathf.Sin(s.Lean.y));
            way.y = -Mathf.Sqrt(Mathf.Max(0.05f, 1f - way.x * way.x - way.z * way.z));
            s.Hang.rotation = Quaternion.FromToRotation(Vector3.down, way) * Quaternion.Euler(0, s.Yaw, 0);
        }

        // ---------------------------------------------------------------- sitting in the tyre

        Swinger _tyre;
        bool _riding;
        float _out;
        const float Seat = 1.78f;            // where your eyes are, down the rope

        /// <summary>Grab the tyre with your body right next to it and you're in. Lean back and forth (or push the stick) to go higher; B or A lets go.</summary>
        void Ride(float dt)
        {
            var rig = G.Player;
            _out -= dt;
            Vector3 hook = _tyre.Hang.position, down = _tyre.Hang.rotation * Vector3.down;
            if (!_riding)
            {
                if (_out > 0f || !rig.InVR || rig.Dead || rig.Driving || rig.Captive || rig.AsMonster.HasValue) return;
                Vector3 near = rig.HeadPosition - (hook + down * Seat);
                // Your hand pushes the tyre away from you as it reaches in: up to 40 cm further than where it hung.
                if (near.y < -0.9f || near.y > 0.9f || new Vector2(near.x, near.z).sqrMagnitude > 1.35f * 1.35f) return;
                bool got = false;
                foreach (bool left in new[] { true, false })
                    if (XRInputs.Grip(Digits.Node(left)) > 0.55f && !rig.Tools.HandBusy(Digits.Node(left)) && ((left ? rig.LeftHandVisual : rig.RightHandVisual).position - (hook + down * _tyre.Length)).sqrMagnitude < 0.68f * 0.68f) got = true;
                if (!got) return;
                _riding = true;
                Last = "TyreSwing seat";
                rig.Perch(hook + down * Seat);
                G.ShowHud("Lean, or push the left stick, to swing\nB: jump off", 4f);
                Sfx.Play(Sfx.Creak, hook, 0.5f);
                return;
            }
            Vector2 lean;
            bool off = XRInputs.Secondary(UnityEngine.XR.XRNode.RightHand) || XRInputs.Primary(UnityEngine.XR.XRNode.RightHand);
            if (!rig.Perched(hook + down * Seat, out lean) || off)
            {
                _riding = false;
                _out = 0.9f;
                // You go the way the tyre was going.
                Vector3 v = new Vector3(_tyre.Speed.x * Mathf.Cos(_tyre.Lean.x), Mathf.Abs(_tyre.Speed.x * Mathf.Sin(_tyre.Lean.x)) + Mathf.Abs(_tyre.Speed.y * Mathf.Sin(_tyre.Lean.y)), _tyre.Speed.y * Mathf.Cos(_tyre.Lean.y)) * Seat;
                rig.Unperch(v * 1.25f + Vector3.up * 1.6f);
                return;
            }
            // Leaning along with it makes it go higher, like on any swing; against it slows it down.
            _tyre.Speed += lean * (3.4f * dt);
            if (Mathf.Abs(_tyre.Speed.x) + Mathf.Abs(_tyre.Speed.y) > 1.2f && _tyre.Rest <= 0f && _tyre.Lean.sqrMagnitude < 0.004f) { _tyre.Rest = 0.6f; Sfx.Play(Sfx.Creak, hook, 0.25f); }
        }

        // ---------------------------------------------------------------- the radio

        bool _on = true;
        void Listen(float dt)
        {
            _slap -= dt;
            float beat = Time.time * 108f / 60f % 1f, bump = _on ? Mathf.Exp(-beat * 6f) * 0.05f : 0f;
            _radio.localScale = new Vector3(1f + bump * 0.5f, 1f + bump, 1f + bump * 0.5f);
            if (_slap > 0f) return;
            foreach (var p in _paws)
            {
                if (p.Bot || p.Finger > 0 || (p.At - _radio.position - Vector3.up * 0.12f).sqrMagnitude > 0.05f || p.V.sqrMagnitude < 0.5f) continue;
                _slap = 0.9f;
                _on = !_on;
                Sfx.Play(Sfx.Click, _radio.position, 0.8f);
                Last = _on ? "Radio on" : "Radio off";
                Feel(p, 0.6f);
                return;
            }
        }

        // ---------------------------------------------------------------- the robot

        /// <summary>Straight lines over the floor. Come close and it stops to look up at you; slap it and it gets dizzy.</summary>
        void Clean(Vector3 me, float dt)
        {
            Vector3 at = _robo.position, to = _roboGoal - at, you = me - at;
            to.y = you.y = 0;
            _roboHello -= dt;
            if (_roboSpin <= 0f)
                foreach (var p in _paws)
                {
                    if (p.Bot || p.Finger > 0 || (p.At - at - Vector3.up * 0.1f).sqrMagnitude > 0.09f || p.V.sqrMagnitude < 1f) continue;
                    _roboSpin = 1.6f;
                    Last = "Robo";
                    Sfx.Play(Sfx.Bleep, at, 1f);
                    Feel(p, 0.5f);
                    break;
                }
            if (_roboSpin > 0f)
            {
                _roboSpin -= dt;
                _robo.Rotate(0, 900f * Mathf.Clamp01(_roboSpin) * dt, 0);
                _roboGoal = at;
                return;
            }
            if (you.sqrMagnitude < 2.2f)
            {
                if (_roboHello <= 0f) { _roboHello = Random.Range(5f, 9f); Sfx.Play(Sfx.Bleep, at, 0.7f); }
                Turn(you, dt);
                return;
            }
            if (to.sqrMagnitude > 0.01f)
            {
                if (Turn(to, dt) < 12f) _robo.position = Vector3.MoveTowards(at, _roboGoal, 0.55f * dt);
                return;
            }
            _roboThink -= dt;
            if (_roboThink > 0f) return;
            _roboThink = Random.Range(0.3f, 1.5f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p;
                NavMeshHit hit;
                if (!GameMap.NavPoint(at + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(2f, 6f), 1f, out p) || p.y > 0.3f || p.z < -15f || Mathf.Abs(p.x) > 15f || NavMesh.Raycast(at, p, out hit, NavMesh.AllAreas)) continue;
                _roboGoal = p;
                return;
            }
        }

        float Turn(Vector3 to, float dt)
        {
            var want = Quaternion.LookRotation(to);
            _robo.rotation = Quaternion.RotateTowards(_robo.rotation, want, 200f * dt);
            return Quaternion.Angle(_robo.rotation, want);
        }

        // ---------------------------------------------------------------- bubbles

        Transform[] _bubbles;
        Bounds _tank;
        public void Bubbles(Bounds tank)
        {
            _tank = tank;
            _bubbles = new Transform[8];
            for (int i = 0; i < _bubbles.Length; i++)
            {
                var b = Make.Shape(PrimitiveType.Sphere, transform, "Bubble", tank.center, Vector3.one * (0.018f + i % 3 * 0.008f), "Glass");
                b.layer = Layers.Actor;
                _bubbles[i] = b.transform;
            }
        }

        /// <summary>Two strings of them, from the same two spots in the sand.</summary>
        void Rise()
        {
            for (int i = 0; i < _bubbles.Length; i++)
            {
                float k = Mathf.Repeat(Time.time * 0.32f + i * 0.27f, 1f);
                _bubbles[i].localPosition = new Vector3(_tank.center.x + Mathf.Sin(Time.time * 5f + i * 2f) * 0.02f, _tank.min.y + 0.1f + k * (_tank.size.y - 0.14f), _tank.center.z + (i % 2 == 0 ? -1.9f : 1.35f) + Mathf.Cos(Time.time * 4f + i) * 0.02f);
            }
        }

        // ---------------------------------------------------------------- the hoop

        void Watch()
        {
            foreach (var t in NetThing.All.Values)
            {
                if (t == null || t.Kind != NetThing.Prop || t.Variant != (ushort)SpawnItem.Ball) continue;
                Vector3 at = t.transform.TransformPoint(0, 0.25f, 0);
                float was;
                bool known = _ballWas.TryGetValue(t.Id, out was);
                _ballWas[t.Id] = at.y;
                foreach (var h in _hoops)
                {
                    Vector3 c = at - h.Rim;
                    float before = was - h.Rim.y;
                    if (!known || before <= 0f || c.y > 0f || before - c.y > 1.2f || new Vector2(c.x, c.z).sqrMagnitude > 0.11f) continue;
                    h.Score.text = (++h.Points).ToString();
                    Last = "Hoop " + h.Points;
                    Sfx.Play(Sfx.Bell, h.Rim, 0.8f);
                    Sfx.Play(Sfx.Monkey, h.Rim, 1f);
                    Gore.Dust(h.Rim + Vector3.down * 0.2f, Vector3.down, 24);
                }
            }
        }
    }
}
