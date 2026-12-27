using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;
using Random = UnityEngine.Random;

namespace Boscis
{
    /// <summary>
    /// What nobody tells you about. Everything here is yours alone (it isn't sent to anybody): a gnome on every map that moves when you don't look,
    /// a duck that grows, toasters with a faith, a button you shouldn't press, a moon that comes down when you stare at it, and what your own hands can do.
    /// </summary>
    public class Eggs : MonoBehaviour
    {
        static Game G => Game.Instance;
        public static Eggs Now { get; private set; }
        /// <summary>For the playtest.</summary>
        public static string Report => Now == null ? "-" : $"{string.Join(",", Save.Data.Eggs)};{(Now._gnome != null ? Num.S(Now._gnome.position.x) + "," + Num.S(Now._gnome.position.y) + "," + Num.S(Now._gnome.position.z) : "-")} {Num.S(Now._size)} {Now._presses} {Now._moonAt:0.00}";
        static readonly string[] OneTime = { "duck", "cult", "button", "fish", "moon", "clap", "sun", "boop", "five", "praise", "three", "flush", "fridge", "guilty", "spin", "statue", "legs", "wall", "same", "nose", "nod", "shake", "high", "midnight", "birthday", "gifts" };
        public static int All => OneTime.Length + MapCatalog.All.Count(m => m.Built);

        GameMap _map;
        Transform _gnome, _duck, _button, _knob, _fish, _fishHead, _fishTail, _moon, _door, _toilet, _fridge, _back, _out;
        readonly List<Transform> _jury = new List<Transform>();
        readonly List<Transform> _toasters = new List<Transform>();
        readonly Vector3[] _was = new Vector3[2];
        float _size = 1f, _rest, _song = -1f, _moonAt, _stare, _chant, _nod, _clapped, _praise, _flat, _flush = -1f, _look, _boop;
        int _presses, _claps, _note;
        Vector3 _moonWay, _duckAt;
        bool _wasNear;

        public static void Hide(GameMap map)
        {
            if (map == null || G == null) return;
            var e = new GameObject("Eggs").AddComponent<Eggs>();
            e.transform.SetParent(map.Dynamic, false);
            e._map = map;
        }

        void OnDestroy() { if (Now == this) Now = null; if (_flush >= 0f && G != null && G.Player != null) G.Player.Frozen = false; }

        Transform Put(string model, Vector3 at, float yaw, float size = 1f)
        {
            var t = new GameObject("Egg " + model).transform;
            t.SetParent(transform, false);
            t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            t.localScale = Vector3.one * size;
            Make.Model(model, t);
            Layers.SetRecursive(t.gameObject, Layers.Actor);
            return t;
        }

        void Start()
        {
            Now = this;
            var r = new System.Random(Hash(_map.Id));
            // Somewhere you can get to, but not where everybody comes past.
            var spots = _map.HillSpots.Concat(_map.ItemSpots).Concat(_map.MonsterSpawns).ToList();
            Vector3 p = _map.Spawn.position + Vector3.right * 6f, at;
            for (int i = 0; i < 24; i++)
            {
                Vector3 from = spots.Count > 0 ? spots[r.Next(spots.Count)] : p;
                float a = (float)r.NextDouble() * 6.283f, d = 4f + (float)r.NextDouble() * 7f;
                if (!GameMap.NavPoint(from + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), 3f, out at) || (at - _map.Spawn.position).sqrMagnitude < 81f || !Walkable.Joined(_map.Spawn.position, at)) continue;
                p = at;
                break;
            }
            if (GameMap.NavPoint(p, 4f, out at)) p = at;
            _gnome = Put("Gnome", p, r.Next(360));
            if (_map is HubMap) Lab();
            if (_map.Id == "town" || _map.Id == "island" || _map.Id == "wilds" || _map.Id == "moonbase" || _map.Id == "cabin" || _map.Id == "highseas")
            {
                _moonWay = Quaternion.Euler(-32f, r.Next(360), 0) * Vector3.forward;
                _moon = Put("BananaMoon", Vector3.zero, 0, 7f);
            }
        }

        void Lab()
        {
            Vector3 p;
            if (GameMap.NavPoint(new Vector3(8.6f, 0, -9.4f), 4f, out p)) { _duckAt = p; _duck = Put("Duck", p, 210f, 1.2f); }
            if (GameMap.NavPoint(new Vector3(-26.5f, 0, 9f), 5f, out p)) { _button = Put("BigButton", p, 90f); _knob = Make.Find(_button, "Red_Knob"); }
            if (GameMap.NavPoint(new Vector3(-34f, 0, -3f), 6f, out p))
                for (int i = 0; i < 5; i++) { float a = i / 5f * 6.283f; var t = Put("Toaster", p + new Vector3(Mathf.Cos(a) * 0.75f, 0, Mathf.Sin(a) * 0.75f), 0); t.rotation = Quaternion.LookRotation(p - t.position); _toasters.Add(t); }
            if (GameMap.NavPoint(new Vector3(24f, 0, -4f), 7f, out p)) _toilet = Put("Toilet", p, 0);
            if (GameMap.NavPoint(new Vector3(12f, 0, 8f), 5f, out p)) _fridge = Put("Fridge", p, 200f);
            _back = Put("Doorway", HubMap.MarketDoor + Vector3.forward * 0.08f, 0f);
            _out = Put("Doorway", HubMap.CourtDoor + Vector3.forward * 0.08f, 0f);
            for (int i = 0; i < 12; i++) _jury.Add(Put(i % 6 == 4 ? "Gnome" : "Duck", HubMap.JuryAt + Quaternion.Euler(0, 90f, 0) * new Vector3(-1.35f + i % 6 * 0.54f, i < 6 ? 0.80f : 0.48f, i < 6 ? -0.62f : 0.35f), 90f, i % 6 == 4 ? 0.9f : 1f));
            _jury.Add(Put("Gnome", HubMap.Judge, 180f, 1.9f));
            // On whatever wall is closest
            if (GameMap.NavPoint(new Vector3(-12f, 0, -6f), 5f, out p))
            {
                RaycastHit best = new RaycastHit(), hit;
                float near = 9f;
                for (int i = 0; i < 8; i++) if (Physics.Raycast(p + Vector3.up * 1.3f, Quaternion.Euler(0, i * 45f, 0) * Vector3.forward, out hit, near, Layers.WorldMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.1f) { best = hit; near = hit.distance; }
                if (best.collider != null) { _fish = Put("SingingFish", best.point + best.normal * 0.03f - Vector3.up * 0.1f, Quaternion.LookRotation(best.normal).eulerAngles.y, 1.15f); _fishHead = Make.Find(_fish, "Turtle_Head"); _fishTail = Make.Find(_fish, "Turtle_Tail"); }
            }
        }

        static int Hash(string s) { int h = 17; foreach (char c in s ?? "") h = h * 31 + c & 0xFFFFFF; return h; }

        /// <summary>Found one: only the first time counts.</summary>
        public static void Found(string id, string what)
        {
            var mine = Save.Data.Eggs;
            if (mine.Contains(id)) return;
            mine.Add(id);
            Save.Profile.AddBananas(mine.Count == All ? 5000 : 40);
            Save.Flush();
            G.ShowHud($"{what}\nEaster egg {mine.Count} of {All}   +40 coins", 3.5f);
            Sfx.Play(Sfx.Win, G.Player.HeadPosition, 0.6f);
        }

        bool Touch(PlayerRig me, Vector3 at, float far, out bool left)
        {
            left = false;
            if (!me.InVR) return Controls.Use && (me.HeadPosition - at).sqrMagnitude < 2.6f * 2.6f && Vector3.Dot(me.Camera.transform.forward, (at - me.HeadPosition).normalized) > 0.8f;
            for (int i = 0; i < 2; i++)
            {
                left = i == 0;
                if (((left ? me.LeftHandVisual : me.RightHandVisual).position - at).sqrMagnitude < far * far) return true;
            }
            return false;
        }

        void Update()
        {
            var me = G != null ? G.Player : null;
            if (me == null || G.Map != _map || me.Watching) return;
            float dt = Time.deltaTime;
            _rest -= dt;
            Vector3 head = me.HeadPosition, look = me.Camera.transform.forward;
            bool left;
            if (_gnome != null) Gnome(me, head, look, dt);
            if (_duck != null && (head - _duck.position).sqrMagnitude < 144f) Duck(me, dt);
            if (_button != null && _rest <= 0f && Touch(me, _button.position + Vector3.up * 0.96f, 0.28f, out left)) { _rest = 0.8f; if (me.InVR) XRInputs.Buzz(Digits.Node(left), 1f, 0.12f); Press(me); }
            if (_knob != null) _knob.localPosition = Vector3.MoveTowards(_knob.localPosition, new Vector3(0, 0.90f, 0), dt * 0.12f);
            if (_toasters.Count > 0) Cult(me, head, dt);
            if (_fish != null) Fish(head, dt);
            if (_toilet != null) Toilet(me, dt);
            if (_fridge != null) Rooms(me, head, look, dt);
            if (_moon != null) Moon(head, look, dt);
            Alone(me, head, look, dt);
            if (_map is HubMap) Three(me, head, dt);
            Hands(me, head, look, dt);
        }

        // Nobody has ever seen it walk.
        void Gnome(PlayerRig me, Vector3 head, Vector3 look, float dt)
        {
            Vector3 to = head - _gnome.position, flat = new Vector3(to.x, 0, to.z);
            float d = flat.magnitude;
            bool seen = Vector3.Dot(look, -to.normalized) > (d < 5f ? 0.35f : 0.62f);
            if (!seen && d < 34f)
            {
                _gnome.rotation = Quaternion.Slerp(_gnome.rotation, Quaternion.LookRotation(flat.sqrMagnitude < 0.01f ? Vector3.forward : flat), 1f - Mathf.Exp(-6f * dt));
                _look += dt;
                Vector3 p;
                if (d > 1.7f && _look > 1.2f && GameMap.NavPoint(_gnome.position + flat.normalized * Mathf.Min(1.4f, d - 1.5f), 1f, out p)) { _look = 0f; _gnome.position = p; if (d < 9f) Sfx.Play(Sfx.Click, p, 0.25f); }
            }
            else _look = 0f;
            bool left;
            if (_rest <= 0f && d < 3f && Touch(me, _gnome.position + Vector3.up * 0.42f, 0.27f, out left)) { _rest = 0.6f; Sfx.Note(Sfx.Squeak, _gnome.position, 0.8f, 0.55f); if (me.InVR) XRInputs.Buzz(Digits.Node(left), 0.5f, 0.08f); Found("gnome-" + _map.Id, "The gnome of " + MapName()); }
        }
        string MapName() { var m = MapCatalog.Get(_map.Id); return m != null ? m.Name : "the lab"; }

        // It gets a bit bigger every time.
        void Duck(PlayerRig me, float dt)
        {
            bool left;
            float want = 1.2f * _size;
            _duck.localScale = Vector3.one * Mathf.Lerp(_duck.localScale.x, want * (1f + _nod * 0.12f), 1f - Mathf.Exp(-9f * dt));
            _nod = Mathf.MoveTowards(_nod, 0f, dt * 3f);
            if (_rest > 0f || !Touch(me, _duck.position + Vector3.up * 0.14f * want, Mathf.Max(0.32f, 0.22f * want), out left)) return;
            _rest = 0.4f;
            _nod = 1f;
            Sfx.Note(Sfx.Squeak, _duck.position, 0.9f, Mathf.Clamp(1.5f / _size, 0.25f, 1.5f));
            if (me.InVR) XRInputs.Buzz(Digits.Node(left), 0.4f, 0.06f);
            _size *= 1.22f;
            if (_size < 12f) return;
            _size = 1f;
            _duck.localScale = Vector3.one * 0.2f;
            Sfx.Play(Sfx.Boom, _duck.position, 0.8f);
            Gore.Dust(_duck.position + Vector3.up, Vector3.up, 40);
            for (int i = 0; i < 14; i++) Tumble.Throw("Duck", _duck.position + Vector3.up * 1.2f, Random.onUnitSphere * 3f + Vector3.up * 5f, 1f);
            Found("duck", "The duck had enough");
        }

        static readonly string[] Words = { "Please don't.", "I said don't.", "Why would you?", "It isn't even connected to anything.", "Fine. Have a duck.", "That was the light.", "Everybody is watching you.", "Stop it.", "There's nothing left to press.", "LAST WARNING", "...", "OK. You win." };
        void Press(PlayerRig me)
        {
            int n = _presses++ % Words.Length;
            Vector3 at = _button.position + Vector3.up * 1.4f;
            Sfx.Play(Sfx.Click, at, 1f);
            if (_knob != null) _knob.localPosition = new Vector3(0, 0.865f, 0);
            G.ShowHud(Words[n], 2.2f);
            if (n == 4) Tumble.Throw("Duck", at + Vector3.up * 2f, Vector3.zero, 6f);
            else if (n == 5) _map.Lights.Flicker(3f);
            else if (n == 6) Sfx.Play(Sfx.Whisper, me.HeadPosition - me.Camera.transform.forward, 0.8f);
            else if (n == 9) { Sfx.Play(Sfx.Horn, at, 1f); _map.Lights.Flicker(1.5f); }
            else if (n == 11) { for (int i = 0; i < 30; i++) Tumble.Throw(i % 3 == 0 ? "Duck" : "Banana", me.HeadPosition + new Vector3(Random.Range(-3f, 3f), Random.Range(2.5f, 5f), Random.Range(-3f, 3f)), Vector3.zero, 9f); Found("button", "You couldn't help it"); }
        }

        // Five toasters in a ring. Step into the middle and they begin.
        void Cult(PlayerRig me, Vector3 head, float dt)
        {
            Vector3 mid = Vector3.zero;
            foreach (var t in _toasters) mid += t.position / _toasters.Count;
            Vector3 d = head - mid; d.y = 0;
            bool near = d.sqrMagnitude < 0.6f * 0.6f;
            _chant = near ? _chant + dt : 0f;
            for (int i = 0; i < _toasters.Count; i++)
            {
                var toast = Make.Find(_toasters[i], "Bread_Toast");
                float up = near ? Mathf.Abs(Mathf.Sin(_chant * 2.4f + i * 0.4f)) * Mathf.Min(1f, _chant * 0.3f) : 0f;
                if (toast != null) toast.localPosition = new Vector3(toast.localPosition.x, 0.16f + up * 0.07f, toast.localPosition.z);
            }
            if (!near) { _note = 0; return; }
            if (_chant > _note * 0.65f) { Sfx.Note(Sfx.Bong, _toasters[_note % 5].position, 0.35f, new[] { 0.5f, 0.5f, 0.6f, 0.5f, 0.45f }[_note % 5]); _note++; }
            if (_chant < 9f) return;
            _chant = -4f; _note = 0;
            Sfx.Play(Sfx.Bell, mid, 0.9f);
            foreach (var t in _toasters) Tumble.Throw("HatToast", t.position + Vector3.up * 0.3f, Vector3.up * 6f + Random.insideUnitSphere, 4f);
            Found("cult", "You are one of us now");
        }

        static readonly float[] Tune = { 1f, 1.122f, 1.26f, 1f, 1.26f, 1.335f, 1.498f, 0f, 1.498f, 1.335f, 1.26f, 1.122f, 1f, 0.75f, 1f };
        void Fish(Vector3 head, float dt)
        {
            bool near = (head - _fish.position).sqrMagnitude < 2.4f * 2.4f;
            if (near && !_wasNear && _song < 0f) { _song = 0f; _note = 0; }
            _wasNear = near;
            if (_song < 0f) return;
            _song += dt;
            int n = (int)(_song / 0.27f);
            if (n >= _note && n < Tune.Length) { if (Tune[n] > 0f) Sfx.Note(Sfx.BongoHigh, _fish.position, 0.8f, Tune[n] * 0.9f); _note = n + 1; }
            float flap = Mathf.Abs(Mathf.Sin(_song * 11.6f));
            if (_fishHead != null) _fishHead.localRotation = Quaternion.Euler(0, 42f * Mathf.Clamp01(_song * 2f), flap * 14f);
            if (_fishTail != null) _fishTail.localRotation = Quaternion.Euler(0, -flap * 38f, 0);
            if (n <= Tune.Length + 2) return;
            _song = -1f;
            foreach (var t in new[] { _fishHead, _fishTail }) if (t != null) t.localRotation = Quaternion.identity;
            Found("fish", "It only knows that one");
        }

        // Pull the chain and it takes you with it.
        void Toilet(PlayerRig me, float dt)
        {
            bool left;
            if (_flush < 0f)
            {
                if (_rest > 0f || !Touch(me, _toilet.position + Vector3.up * 0.55f, 0.33f, out left)) return;
                _flush = 0f;
                Sfx.Play(Sfx.Splash, _toilet.position, 1f);
                me.Frozen = true;
                return;
            }
            _flush += dt;
            me.transform.RotateAround(_toilet.position, Vector3.up, dt * (120f + _flush * 500f));
            if (_flush < 1.5f) return;
            _flush = -1f;
            _rest = 2f;
            me.Frozen = false;
            me.Teleport(HubMap.InCourt.position + Vector3.up * 0.05f, 0f);
            _trial = 0f; _line = 0;
            Sfx.Play(Sfx.Splash, me.HeadPosition, 0.8f);
            Found("flush", "So that's where it goes");
        }

        float _trial = -1f;
        int _line;
        static readonly string[] Court = { "All rise for the honourable Gnome", "You are accused of eating a banana", "It was the judge's banana", "The jury has thought about it", "Quack", "GUILTY", "Fine: 1 coin. Take the door" };
        // The way in and out of the two rooms nobody built.
        void Rooms(PlayerRig me, Vector3 head, Vector3 look, float dt)
        {
            bool left;
            if (_rest <= 0f && Touch(me, _fridge.position + Vector3.up * 0.95f, 0.45f, out left))
            {
                _rest = 1.5f;
                Sfx.Play(Sfx.Door, _fridge.position, 0.8f);
                me.Teleport(HubMap.InMarket.position + Vector3.up * 0.05f, 0f);
                Found("fridge", "There's a shop in the fridge");
                return;
            }
            head = me.HeadPosition; // the toilet may have moved you just now
            if (head.y < HubMap.InMarket.position.y - 2f || head.y > HubMap.InMarket.position.y + 6f) { _trial = -1f; return; }
            foreach (var door in new[] { _back, _out })
            {
                Vector3 d = head - door.position; d.y = 0;
                if (_rest > 0f || d.sqrMagnitude > 0.75f * 0.75f && !Touch(me, door.position + Vector3.up, 0.5f, out left)) continue;
                _rest = 1.5f;
                Sfx.Play(Sfx.Door, head, 0.8f);
                Vector3 to = (door == _back ? _fridge : _toilet != null ? _toilet : _fridge).position, p;
                if (GameMap.NavPoint(to + _fridge.forward * 0.9f, 2f, out p)) me.Teleport(p + Vector3.up * 0.05f, 0f); else G.Respawn();
                return;
            }
            if (_trial < 0f) return;
            _trial += dt;
            for (int i = 0; i < _jury.Count; i++) { bool judge = i == _jury.Count - 1; float up = Mathf.Max(0f, Mathf.Sin(_trial * 7f + i * 1.3f)) * (_line == 5 && !judge || judge && _line == 6 ? 0.12f : 0f); _jury[i].localScale = Vector3.one * (judge ? 1.9f : i % 6 == 4 ? 0.9f : 1f) * (1f + up); _jury[i].rotation = Quaternion.Slerp(_jury[i].rotation, Quaternion.LookRotation(new Vector3(head.x - _jury[i].position.x, 0, head.z - _jury[i].position.z)), 1f - Mathf.Exp(-3f * dt)); }
            if (_line >= Court.Length || _trial < 1f + _line * 2.6f) return;
            G.ShowHud(Court[_line], 2.4f);
            if (_line == 4) for (int i = 0; i < 12; i += 2) Sfx.Note(Sfx.Squeak, _jury[i].position, 0.5f, 0.7f + i * 0.05f);
            else Sfx.Play(_line == 5 ? Sfx.Bang : Sfx.Knock, HubMap.Judge, 0.8f);
            if (++_line == Court.Length) Found("guilty", "You have a criminal record");
        }

        float _turned, _yaw, _turnLeft, _still, _down, _wall, _palm, _pick, _tilt, _side;
        int _nods, _shakes;
        float _nodLeft, _shakeLeft;
        Vector3 _head0;
        // What you do when you think nobody sees it.
        void Alone(PlayerRig me, Vector3 head, Vector3 look, float dt)
        {
            if (me.Dead || me.Frozen) return;
            var e = me.Camera.transform.eulerAngles;
            float yaw = Mathf.DeltaAngle(_yaw, e.y), pitch = Mathf.DeltaAngle(0f, e.x);
            _yaw = e.y;
            if (Mathf.Abs(yaw) > 40f) yaw = 0f; // a snap turn isn't spinning
            _turnLeft -= dt;
            if (_turnLeft <= 0f || yaw * _turned < 0f && Mathf.Abs(yaw) > 2f) { _turned = 0f; _turnLeft = 12f; }
            _turned += yaw;
            if (Mathf.Abs(_turned) > 1800f) { _turned = 0f; Found("spin", "The room is still going round"); }
            // Not a muscle
            if ((head - _head0).sqrMagnitude > 0.05f * 0.05f) { _head0 = head; _still = 0f; } else _still += dt;
            if (_still > 75f && me.InVR) { _still = 0f; Found("statue", "Nice statue"); }
            _down = look.y < -0.93f ? _down + dt : 0f;
            if (_down > 7f) { _down = 0f; Found("legs", "No. You don't have legs"); }
            _wall = Physics.Raycast(head, look, 0.32f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(look.y) < 0.4f ? _wall + dt : 0f;
            if (_wall > 9f) { _wall = 0f; Found("wall", "It's a very nice wall"); }
            if (head.y > _map.Spawn.position.y + 110f && !(_map is HubMap)) Found("high", "You can see your house from here");
            // Yes and no
            _nodLeft -= dt; _shakeLeft -= dt;
            if (_nodLeft < 0f) _nods = 0;
            if (_shakeLeft < 0f) _shakes = 0;
            if (Mathf.Abs(pitch - _tilt) > 14f) { if (_nods % 2 == 0 == pitch > _tilt) { _nods++; _nodLeft = 1.1f; } _tilt = pitch; }
            if (Mathf.Abs(Mathf.DeltaAngle(_side, e.y)) > 20f) { if (_shakes % 2 == 0 == Mathf.DeltaAngle(_side, e.y) > 0f) { _shakes++; _shakeLeft = 0.9f; } _side = e.y; }
            if (_nods >= 9 && me.InVR) { _nods = 0; Found("nod", "Yes"); }
            if (_shakes >= 9 && me.InVR) { _shakes = 0; Found("shake", "No"); }
            var now = DateTime.Now;
            if (_map is HubMap && Time.timeSinceLevelLoad > 20f)
            {
                if (now.Hour == 0 && now.Minute < 10) Found("midnight", "It's past midnight");
                if (now.Month == 12 && now.Day == 24) Found("birthday", "Boscis was born today");
                if (now.Month == 12 && now.Day >= 25 && now.Day <= 26) { if (!Save.Data.Eggs.Contains("gifts")) for (int i = 0; i < 12; i++) Tumble.Throw("Banana", head + new Vector3(Random.Range(-2f, 2f), 3f, Random.Range(-2f, 2f)), Vector3.zero, 9f); Found("gifts", "Merry Christmas"); }
            }
            if (!me.InVR) return;
            // Your own face
            Vector3 face = head + look * 0.09f - me.Camera.transform.up * 0.04f;
            bool palm = false, pick = false;
            for (int i = 0; i < 2; i++)
            {
                var node = i == 0 ? XRNode.LeftHand : XRNode.RightHand;
                float d = ((i == 0 ? me.LeftHandVisual : me.RightHandVisual).position - face).magnitude;
                bool grip = XRInputs.Grip(node) > 0.6f, trigger = XRInputs.Trigger(node) > 0.4f;
                if (d < 0.17f && !grip) palm = true;
                if (d < 0.22f && grip && !trigger) pick = true;
            }
            _palm = palm ? _palm + dt : 0f;
            _pick = pick ? _pick + dt : 0f;
            if (_palm > 2.5f) { _palm = 0f; Found("same", "Same"); }
            if (_pick > 2f) { _pick = 0f; Found("nose", "We all saw that"); }
        }

        // Look at it for long enough and it looks back.
        void Moon(Vector3 head, Vector3 look, float dt)
        {
            bool dark = _map.Lights.Day < 0.6f || _map.Id == "moonbase";
            if (_moon.gameObject.activeSelf != dark) _moon.gameObject.SetActive(dark);
            if (!dark) { _stare = 0f; _moonAt = 0f; return; }
            bool on = Vector3.Dot(look, _moonWay) > 0.985f && !WildsMap.InAether(head);
            _stare = on ? _stare + dt : 0f;
            _moonAt = Mathf.Clamp01(_moonAt + (on && _stare > 2.5f ? dt * 0.09f : -dt * 0.4f));
            _moon.position = head + _moonWay * Mathf.Lerp(105f, 13f, _moonAt * _moonAt);
            _moon.rotation = Quaternion.LookRotation(-_moonWay) * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 0.6f) * 6f * _moonAt);
            if (_moonAt < 1f) return;
            Sfx.Note(Sfx.Whisper, head + _moonWay * 2f, 1f, 0.6f);
            _moonAt = 0.98f; _stare = -6f;
            Found("moon", "It was watching you too");
        }

        // Between three and four in the morning there's a door in the lab that isn't there at any other time.
        void Three(PlayerRig me, Vector3 head, float dt)
        {
            bool now = Night3 || DateTime.Now.Hour == 3;
            if (now && _door == null)
            {
                Vector3 p;
                if (GameMap.NavPoint(new Vector3(0, 0, 4f), 4f, out p)) _door = Put("RoomDoor", p, 180f);
            }
            if (!now && _door != null) { Destroy(_door.gameObject); _door = null; }
            if (_door == null) return;
            bool left;
            if (_rest > 0f || !Touch(me, _door.position + Vector3.up * 1f, 0.45f, out left)) return;
            _rest = 4f;
            Sfx.Play(Sfx.Knock, _door.position + Vector3.up, 1f);
            _map.Lights.Flicker(3.5f);
            G.ShowHud("Something knocks back", 2.5f);
            Found("three", "You should be asleep");
        }
        /// <summary>For the playtest: it's three in the morning.</summary>
        public static bool Night3;

        void Hands(PlayerRig me, Vector3 head, Vector3 look, float dt)
        {
            // Into the sun
            if (_map.Lights.Day > 0.8f && !_map.Indoors && Vector3.Dot(look, _map.ToSun) > 0.992f && !Physics.Raycast(head, _map.ToSun, 90f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) { _flat += dt; if (_flat > 7f) Found("sun", "Don't look into the sun"); }
            else _flat = 0f;
            if (!me.InVR || me.Dead) return;
            Vector3 l = me.LeftHandVisual.position, r = me.RightHandVisual.position, lv = (l - _was[0]) / Mathf.Max(0.002f, dt), rv = (r - _was[1]) / Mathf.Max(0.002f, dt);
            _was[0] = l; _was[1] = r;
            // Clapping
            _clapped -= dt;
            if ((l - r).sqrMagnitude < 0.14f * 0.14f && (lv - rv).sqrMagnitude > 1.2f && _clapped < 2.8f)
            {
                _claps = _clapped > 0f ? _claps + 1 : 1;
                _clapped = 3f;
                Sfx.Play(Sfx.Slap, (l + r) * 0.5f, 0.6f);
                if (_claps >= 10) { _claps = 0; Found("clap", "Thank you, thank you"); }
            }
            // Arms up, for a while
            _praise = l.y > head.y + 0.25f && r.y > head.y + 0.25f && look.y > 0.3f ? _praise + dt : 0f;
            if (_praise > 6f) { _praise = 0f; Sfx.Play(Sfx.Bell, head, 0.7f); Found("praise", "Praise the banana"); }
            // Noses and hands of others
            _boop -= dt;
            if (_boop > 0f) return;
            foreach (var av in Everybody())
            {
                if (av == null || av == me.Avatar || av.Body == null || (av.Body.position - head).sqrMagnitude > 4f) continue;
                Vector3 nose = av.Body.TransformPoint(new Vector3(0, -0.06f, 0.17f));
                for (int i = 0; i < 2; i++)
                {
                    Vector3 h = i == 0 ? l : r, v = i == 0 ? lv : rv;
                    if ((h - nose).sqrMagnitude < 0.1f * 0.1f && v.sqrMagnitude < 1.5f) { _boop = 1.2f; Sfx.Note(Sfx.Squeak, nose, 0.8f, 1.2f); XRInputs.Buzz(Digits.Node(i == 0), 0.3f, 0.05f); Found("boop", "Boop"); return; }
                    if (v.sqrMagnitude < 2f) continue;
                    foreach (var other in new[] { av.LeftHand, av.RightHand })
                        if (other != null && (other.position - h).sqrMagnitude < 0.17f * 0.17f) { _boop = 0.8f; Sfx.Play(Sfx.Slap, h, 0.8f); XRInputs.Buzz(Digits.Node(i == 0), 0.9f, 0.08f); Found("five", "High five!"); return; }
                }
            }
        }

        static IEnumerable<MonkeyAvatar> Everybody()
        {
            foreach (var r in G.Net.Remotes) if (r != null) yield return r.Avatar;
            foreach (var t in NetThing.All.Values) if (t != null) yield return t.Avatar != null ? t.Avatar : t.Look != null ? t.Look.Monkey : null;
        }

        /// <summary>For the playtest.</summary>
        public static void Dev(string what)
        {
            if (Now == null) return;
            if (what == "three") Night3 = !Night3;
            else if (what == "press" && Now._button != null) Now.Press(G.Player);
            else if (what == "duck") Now._size = 11f;
            else if (what == "cult" && Now._toasters.Count > 0) { Vector3 mid = Vector3.zero; foreach (var t in Now._toasters) mid += t.position / Now._toasters.Count; G.Player.Teleport(mid + Vector3.up * 0.05f, 0f); }
            else if (what == "moon") { Now._moonAt = 0.93f; Now._stare = 3f; }
        }
        public static Vector3? Where(string what)
        {
            if (Now == null) return null;
            var t = what == "duck" ? Now._duck : what == "button" ? Now._button : what == "gnome" ? Now._gnome : what == "fish" ? Now._fish : what == "toilet" ? Now._toilet : what == "cult" && Now._toasters.Count > 0 ? Now._toasters[0] : what == "door" ? Now._door : what == "fridge" ? Now._fridge : null;
            return t != null ? t.position : (Vector3?)null;
        }
    }

    /// <summary>A thing that flies, bounces and is gone after a while. Only for show.</summary>
    public class Tumble : MonoBehaviour
    {
        Vector3 _v, _spin;
        float _left;
        public static void Throw(string model, Vector3 at, Vector3 way, float seconds)
        {
            var go = new GameObject("Tumble");
            go.transform.SetPositionAndRotation(at, Random.rotation);
            if (Make.Model(model, go.transform) == null) { Destroy(go); return; }
            Layers.SetRecursive(go, Layers.Actor);
            var t = go.AddComponent<Tumble>();
            t._v = way; t._left = seconds; t._spin = Random.onUnitSphere * 240f;
        }
        void Update()
        {
            float dt = Time.deltaTime;
            _left -= dt;
            if (_left <= 0f) { Destroy(gameObject); return; }
            _v += Vector3.down * 9.8f * dt;
            RaycastHit hit;
            if (Physics.Raycast(transform.position, _v.normalized, out hit, _v.magnitude * dt + 0.1f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                if (_v.sqrMagnitude > 2f) Sfx.Note(Sfx.Squeak, hit.point, 0.15f, Random.Range(0.9f, 1.5f));
                _v = Vector3.Reflect(_v, hit.normal) * 0.42f; _spin *= 0.5f;
                if (_v.sqrMagnitude < 0.4f) { _v = Vector3.zero; _spin = Vector3.zero; return; }
            }
            transform.position += _v * dt;
            transform.Rotate(_spin * dt, Space.World);
        }
    }
}
