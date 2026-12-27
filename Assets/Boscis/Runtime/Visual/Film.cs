using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// A short film with real cuts, played for the people who are in it: the finishers (FilmScenes.cs), and how you die in the war.
    /// The set hangs high over the map. In the headset your seat moves from camera to camera, your own head still looks around, and
    /// meanwhile your monkey stands where it was and nobody can touch it (ModeController.Filming).
    /// </summary>
    public partial class Film : MonoBehaviour
    {
        static Film _on;
        public static bool On => _on != null;
        /// <summary>Which one is running, for the playtest.</summary>
        public static string Now => _on == null ? "" : _on.name;
        static readonly Vector3 Place = new Vector3(0, 640f, 0);

        Transform _set;
        Star _a, _b;
        float _left, _t, _shake;
        Vector3 _eye, _aim;
        bool _cut;
        Color _air;
        readonly List<Light> _lights = new List<Light>();
        static Game G => Game.Instance;
        static float Dt => Mathf.Min(0.1f, Time.deltaTime);

        // ---------------------------------------------------------------- starting and stopping

        /// <summary>Somebody finished somebody. The two of them get the film, everybody else sees two monkeys that can't be touched.</summary>
        public static void Play(Finisher f, int by, int target)
        {
            var info = Finishers.Get(f);
            if (info == null || G == null || G.Player == null) return;
            var a = G.AvatarOf(by);
            var b = G.AvatarOf(target);
            if (a == null || b == null) return;
            if (by != G.MyId && target != G.MyId) { Hush.Over(a.transform, a.Body, info.Seconds); Hush.Over(b.transform, b.Body, info.Seconds); return; }
            var film = Roll(f.ToString(), info.Seconds);
            film.Cast(a, b);
            film.StartCoroutine(film.Scene(f));
        }

        static Film Roll(string name, float seconds)
        {
            Stop();
            _on = new GameObject(name).AddComponent<Film>();
            _on._left = seconds;
            _on._set = _on.transform;
            _on._set.position = Place;
            var ground = _on.gameObject.AddComponent<BoxCollider>(); // for what falls down
            ground.center = new Vector3(0, -0.5f, 0);
            ground.size = new Vector3(60f, 1f, 60f);
            G.Player.Watch(true);
            return _on;
        }

        /// <summary>Back to where you were.</summary>
        public static void Stop()
        {
            if (_on == null) return;
            var f = _on;
            _on = null;
            if (f._veil != null) Destroy(f._veil);
            f.gameObject.SetActive(false);
            Destroy(f.gameObject);
            if (G == null || G.Player == null) return;
            G.Player.Watch(false);
            G.Player.Camera.clearFlags = CameraClearFlags.Skybox;
            G.ApplyMood();
        }

        void OnDestroy()
        {
            if (_veil != null) Destroy(_veil);
            if (_on != this) return;
            _on = null;
            if (G != null && G.Player != null) { G.Player.Watch(false); G.Player.Camera.clearFlags = CameraClearFlags.Skybox; }
        }

        void LateUpdate()
        {
            if (_on != this) return;
            _t += Time.deltaTime;
            _left -= Time.deltaTime;
            if (_left <= 0f || G == null || G.Player == null) { Stop(); return; }
            if (_a != null) _a.Tick();
            if (_b != null) _b.Tick();
            foreach (var s in _extras) s.Tick();
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 2.6f);
            // Only a little: this is your own head.
            Vector3 jolt = new Vector3(Mathf.PerlinNoise(_t * 23f, 0f) - 0.5f, Mathf.PerlinNoise(0f, _t * 23f) - 0.5f, 0f) * (0.035f * Mathf.Min(1f, _shake));
            G.Player.Camera.backgroundColor = _air;
            G.Player.Seat(_set.TransformPoint(_eye) + jolt, _aim, _cut);
            _cut = false;
        }

        /// <summary>What stands on the shelf for it.</summary>
        public static GameObject Icon(Finisher f)
        {
            var go = new GameObject("Finisher");
            var t = go.transform;
            System.Func<string, Vector3, Quaternion, float, Transform> put = (model, at, turn, size) =>
            {
                var m = Make.Model(model, t);
                m.transform.localPosition = at;
                m.transform.localRotation = turn;
                m.transform.localScale = Vector3.one * size;
                return m.transform;
            };
            Quaternion no = Quaternion.identity;
            switch (f)
            {
                case Finisher.SpinePull: put("MaskSkull", new Vector3(0, 0.02f, 0), no, 1f); put("Spine", new Vector3(0, 0.02f, -0.02f), no, 1f); break;
                case Finisher.BananaSplit: put("Banana", new Vector3(0, 0.05f, 0), no, 9f); put("Cherry", new Vector3(0, 0.45f, 0), no, 0.8f); break;
                case Finisher.Meteor: put("Boulder", Vector3.zero, no, 0.8f); Make.Shape(PrimitiveType.Sphere, t, "Hot", new Vector3(0, 0.3f, 0), Vector3.one * 1.12f, "Lava", false); break;
                case Finisher.PianoDrop: put("Piano", Vector3.zero, Quaternion.Euler(0, 180f, 0), 1f); break;
                case Finisher.HomeRun: put("Bat", Vector3.zero, Quaternion.Euler(0, 0, -35f), 1f); Make.Shape(PrimitiveType.Sphere, t, "Ball", new Vector3(-0.05f, 0.5f, 0), Vector3.one * 0.13f, "White", false); break;
                case Finisher.Woodchipper: put("Chipper", Vector3.zero, no, 1f); break;
                case Finisher.Shark: put("Shark", Vector3.zero, Quaternion.Euler(0, 180f, 0), 1f); break;
                case Finisher.RocketRide: put("MoonRocket", Vector3.zero, no, 1f); break;
                case Finisher.FreezeShatter: put("IceBlock", Vector3.zero, Quaternion.Euler(0, 25f, 0), 1f); put("Hand", new Vector3(0, 0.45f, 0), Quaternion.Euler(-90f, 0, 0), 1.6f); break;
                case Finisher.Train: put("TrainCar", Vector3.zero, Quaternion.Euler(0, 205f, 0), 1f); break;
                case Finisher.BlackHole:
                    Make.Shape(PrimitiveType.Sphere, t, "Hole", Vector3.zero, Vector3.one * 0.5f, "Darkness", false);
                    foreach (float r in new[] { 0.95f, 0.72f }) Make.Shape(PrimitiveType.Cylinder, t, "Ring", Vector3.zero, new Vector3(r, 0.006f, r), r > 0.9f ? "NeonPurple" : "MuzzleHot", false).transform.localRotation = Quaternion.Euler(18f, 0, 14f);
                    break;
                default:
                    for (int i = 0; i < 5; i++) put("Hand", Quaternion.Euler(0, 0, i * 72f) * new Vector3(0, 0.16f, 0), Quaternion.Euler(0, 0, i * 72f) * Quaternion.Euler(-90f, 0, 0), 1f);
                    break;
            }
            return go;
        }

        // ---------------------------------------------------------------- the set

        /// <summary>One colour as far as you can see, a floor that runs into it, and two lamps.</summary>
        void Stage(Color air, string floor, Color key, Color rim, float bright = 0.6f)
        {
            _air = air;
            var cam = G.Player.Camera;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = air;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = air;
            RenderSettings.fogStartDistance = 5f;
            RenderSettings.fogEndDistance = 26f;
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            Color amb = (Color.Lerp(air, Color.white, 0.35f) * bright).linear;
            sh.AddAmbientLight(amb * 1.4f);
            sh.AddDirectionalLight(Vector3.down, amb * 0.7f, 1f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = amb;
            RenderSettings.ambientProbe = sh;
            if (G.Sun != null) { G.Sun.intensity = 0.55f * bright + 0.25f; G.Sun.color = Color.Lerp(key, Color.white, 0.4f); G.Sun.transform.rotation = Quaternion.Euler(48f, -28f, 0); }
            Make.Shape(PrimitiveType.Cylinder, _set, "Ground", new Vector3(0, -0.05f, 0), new Vector3(56f, 0.05f, 56f), floor, false);
            Lamp(new Vector3(-1.6f, 2.6f, -1.9f), key, 6.5f, 1.5f);
            Lamp(new Vector3(1.9f, 2.1f, 2.3f), rim, 6f, 1.9f);
        }

        Light Lamp(Vector3 at, Color c, float range, float bright)
        {
            var go = new GameObject("Lamp");
            go.transform.SetParent(_set, false);
            go.transform.localPosition = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = bright;
            l.shadows = LightShadows.None;
            _lights.Add(l);
            return l;
        }

        Transform Put(string model, Vector3 at, float yaw = 0f, float scale = 1f)
        {
            var hold = new GameObject(model).transform;
            hold.SetParent(_set, false);
            hold.localPosition = at;
            hold.localRotation = Quaternion.Euler(0, yaw, 0);
            hold.localScale = Vector3.one * scale;
            Make.Model(model, hold);
            return hold;
        }

        Transform Lump_(PrimitiveType shape, Vector3 at, Vector3 size, string mat)
        {
            var t = Make.Shape(shape, _set, "Thing", at, size, mat, false).transform;
            return t;
        }

        /// <summary>A ring of the same thing all the way round, half lost in the haze.</summary>
        void Around(string model, int n, float r, float scale, float turn = 0f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * 360f / n;
                Put(model, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, r + i % 3 * 0.8f), a + turn, scale * (0.85f + i % 4 * 0.1f));
            }
        }

        // ---------------------------------------------------------------- the actors

        /// <summary>One monkey on the set. It walks and gestures like the bots, or stands exactly like you say, or hangs there like a wet cloth.</summary>
        sealed class Star
        {
            public MonkeyAvatar M;
            public Transform At;             // its feet; limp: its head
            public Gesture Do;
            public float Speed;
            public Stance? Want;
            public float Rate = 13f;
            public bool Limp;
            public float Loose = 1f;         // how much the arms fly around when it's limp
            readonly Acting _act;
            Stance _now;
            bool _own;
            readonly float _seed;

            public Star(MonkeyAvatar m, Transform at, int seed) { M = m; At = at; _act = new Acting(seed); _seed = seed * 3.1f; }

            public Vector3 Feet { get => At.localPosition; set => At.localPosition = value; }
            public float Yaw { set => At.localRotation = Quaternion.Euler(0, value, 0); }
            public Vector3 Head => M.Body.position;

            float _sit;
            /// <summary>Without legs: with both hands in the air it sits on the ground, or it would float.</summary>
            void Sit(bool stands)
            {
                bool down = stands && At.InverseTransformPoint(M.LeftHand.position).y > 0.24f - _sit && At.InverseTransformPoint(M.RightHand.position).y > 0.24f - _sit;
                _sit = Mathf.MoveTowards(_sit, down ? 0.17f : 0f, Dt * 1.1f);
            }

            public void Tick()
            {
                if (M == null || !M.gameObject.activeSelf) return;
                if (Limp)
                {
                    float t = Time.time * 9f + _seed;
                    Vector3 swing = new Vector3(Mathf.Sin(t), Mathf.Sin(t * 0.7f) * 0.5f, Mathf.Cos(t * 0.9f)) * (0.13f * Loose);
                    Vector3 h = At.position;
                    Quaternion q = At.rotation;
                    float k = Mathf.Abs(At.lossyScale.y);
                    M.PoseLimp(h, q, h + (q * new Vector3(-0.3f, -0.52f, 0.12f) + swing) * k, h + (q * new Vector3(0.3f, -0.52f, 0.12f) - swing) * k);
                    _own = false;
                    return;
                }
                if (!Want.HasValue)
                {
                    Sit(Speed < 0.1f && Mathf.Abs(At.localPosition.y) < 0.02f);
                    _own = false;
                    Vector3 feet = At.localPosition;
                    At.localPosition = feet + Vector3.down * _sit;
                    _act.Animate(M, At, Speed, false, false, Do);
                    At.localPosition = feet;
                    return;
                }
                Sit(Want.Value.Head.y > 0.52f && Want.Value.Head.y < 0.85f && Mathf.Abs(At.localPosition.y) < 0.02f);
                if (!_own)
                {
                    _own = true;
                    Quaternion back = Quaternion.Inverse(At.rotation);
                    _now = new Stance { Head = At.InverseTransformPoint(M.Body.position), Look = Quaternion.identity, Left = At.InverseTransformPoint(M.LeftHand.position), Right = At.InverseTransformPoint(M.RightHand.position),
                        LeftRot = back * M.LeftHand.rotation, RightRot = back * M.RightHand.rotation, LeftCurl = Curl.Open, RightCurl = Curl.Open };
                }
                _now = Stance.Lerp(_now, Want.Value, 1f - Mathf.Exp(-Rate * Dt));
                Quaternion r = At.rotation;
                M.Pose(At.TransformPoint(_now.Head + Vector3.down * _sit), r * _now.Look, At.TransformPoint(_now.Left), r * _now.LeftRot, At.TransformPoint(_now.Right), r * _now.RightRot, _now.LeftCurl, _now.RightCurl);
            }

            /// <summary>Limp from now on, from exactly where it is.</summary>
            public void Drop()
            {
                if (Limp) return;
                Vector3 h = M.Body.position;
                Quaternion q = M.Body.rotation;
                Limp = true;
                At.SetPositionAndRotation(h, q);
            }
        }

        readonly List<Star> _extras = new List<Star>();

        void Cast(MonkeyAvatar by, MonkeyAvatar target)
        {
            _a = Hire(by, new Vector3(-0.85f, 0, 0), 90f, 1);
            _b = Hire(target, new Vector3(0.6f, 0, 0), -90f, 2);
            _a.M.Looks.Feel(Feeling.Angry);
            _b.M.Looks.Feel(Feeling.Scared);
        }

        Star Hire(MonkeyAvatar like, Vector3 feet, float yaw, int seed)
        {
            var at = new GameObject("Star").transform;
            at.SetParent(_set, false);
            at.localPosition = feet;
            at.localRotation = Quaternion.Euler(0, yaw, 0);
            var m = MonkeyAvatar.Create(_set, false, Layers.Actor);
            m.SetLook(Color.white, "", "", false);
            m.Copy(like);
            foreach (var t in m.GetComponentsInChildren<TextMesh>(true)) Destroy(t.gameObject);
            Looks.Stand(m, at.position, at.rotation);
            return new Star(m, at, seed);
        }

        /// <summary>A stance: where the head is and looks (up, sideways), where the hands are. Everything seen from the feet.</summary>
        static Stance St(Vector3 head, float up, float turn, Vector3 left, Vector3 right, bool fists = false, float roll = 0f)
        {
            var q = Quaternion.Euler(-up, turn, roll);
            return new Stance
            {
                Head = head, Look = q, Left = left, Right = right,
                LeftRot = HandFrom(head + new Vector3(-0.13f, -0.2f, 0), left, -1f), RightRot = HandFrom(head + new Vector3(0.13f, -0.2f, 0), right, 1f),
                LeftCurl = fists ? Curl.Fist : Curl.Open, RightCurl = fists ? Curl.Fist : Curl.Open,
            };
        }

        /// <summary>A hand goes on where the arm points.</summary>
        static Quaternion HandFrom(Vector3 shoulder, Vector3 hand, float side)
        {
            Vector3 d = hand - shoulder;
            if (d.sqrMagnitude < 1e-4f) d = Vector3.forward;
            Vector3 up = Mathf.Abs(d.normalized.y) > 0.8f ? new Vector3(side * 0.3f, 0, d.y > 0 ? -1f : 1f) : Vector3.up;
            return Quaternion.LookRotation(d, up);
        }

        // ---------------------------------------------------------------- the camera

        /// <summary>One take: the camera goes from here to there and looks at that; <paramref name="each"/> gets 0 to 1.</summary>
        IEnumerator Shot(float seconds, Vector3 from, Vector3 to, Vector3 look, System.Action<float> each = null) => Shot(seconds, from, to, look, look, each);

        IEnumerator Shot(float seconds, Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, System.Action<float> each = null)
        {
            _cut = true;
            _aim = (lookFrom + lookTo) - (from + to); // you don't get turned round during a shot, only moved
            float t = 0f;
            while (true)
            {
                float k = Mathf.Clamp01(t / seconds), s = k * k * (3f - 2f * k);
                _eye = Vector3.Lerp(from, to, s);
                if (each != null) each(k);
                if (t >= seconds) yield break;
                yield return null;
                t += Time.deltaTime;
            }
        }

        void Bump(float hard) { _shake = Mathf.Max(_shake, hard); if (G != null) G.Player.Buzz(Mathf.Clamp01(hard), 0.12f + hard * 0.12f); }

        Vector3 W(Vector3 local) => _set.TransformPoint(local);
        void Play(AudioClip c, Vector3 at, float volume = 1f) => Sfx.Play(c, Vector3.Lerp(W(at), G.Player.HeadPosition, 0.6f), volume);

        /// <summary>Big letters in the air, turned to the camera.</summary>
        TextMesh Words(string text, Vector3 at, Vector3 eye, float size, Color c)
        {
            Vector3 way = at - eye;
            way.y = 0;
            var q = Quaternion.LookRotation(way);
            var back = Make.Text(_set, text, at + q * new Vector3(0.012f, -0.014f, 0.02f), size, new Color(0.05f, 0f, 0.01f));
            back.transform.localRotation = q;
            var t = Make.Text(_set, text, at, size, c);
            t.transform.localRotation = q;
            Punch.On(t.transform);
            Punch.On(back.transform);
            return t;
        }

        void NoWords() { foreach (var t in _set.GetComponentsInChildren<TextMesh>(true)) t.gameObject.SetActive(false); }

        static readonly Color BloodRed = new Color(0.95f, 0.08f, 0.06f), Yellowish = new Color(1f, 0.85f, 0.25f);

        /// <summary>Letters that land instead of just being there.</summary>
        sealed class Punch : MonoBehaviour
        {
            float _t;
            Vector3 _size;
            public static void On(Transform t) { var p = t.gameObject.AddComponent<Punch>(); p._size = t.localScale; p.Update(); }
            void Update()
            {
                _t += Time.deltaTime;
                float k = Mathf.Clamp01(_t / 0.16f);
                transform.localScale = _size * (Mathf.Lerp(2.4f, 1f, k * k) + (k >= 1f ? Mathf.Sin(_t * 6f) * 0.015f : 0f));
            }
        }

        /// <summary>For everybody who isn't in the film: these two are somewhere else for a moment.</summary>
        sealed class Hush : MonoBehaviour
        {
            Transform _on, _wall, _band;
            float _left;
            public static void Over(Transform owner, Transform body, float seconds)
            {
                var h = new GameObject("Hush").AddComponent<Hush>();
                h._on = body;
                h._left = seconds;
                h._wall = Make.Shape(PrimitiveType.Cylinder, h.transform, "Wall", new Vector3(0, -0.2f, 0), new Vector3(1.15f, 0.75f, 1.15f), "Shock", false).transform;
                h._band = Make.Shape(PrimitiveType.Cylinder, h.transform, "Band", Vector3.zero, new Vector3(1.22f, 0.02f, 1.22f), "NeonRed", false).transform;
                Layers.SetRecursive(h.gameObject, Layers.Actor);
                h.Update();
            }
            void Update()
            {
                _left -= Time.deltaTime;
                if (_on == null || _left <= 0f) { Destroy(gameObject); return; }
                transform.position = _on.position;
                _band.localPosition = new Vector3(0, -0.2f + Mathf.Sin(Time.time * 4f) * 0.7f, 0);
            }
        }
    }
}
