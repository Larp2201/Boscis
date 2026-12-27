using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The camera that lies next to the lab's computer. Pick it up and it turns on; let go and it hangs in the air.
    /// Pictures and videos, looking away from you, at you, or out of your own eyes. On a Quest they land in the headset's gallery (Plugins/Android/PeelRecorder),
    /// in a browser they're downloaded.
    /// </summary>
    public sealed class PeelCam : MonoBehaviour
    {
        public static PeelCam Here { get; private set; }
        /// <summary>For the automatic playtest: pictures taken, frames of the last video, and how it went.</summary>
        public static int Photos, Frames;
        public static string Last = "";
        public static bool Recording => Here != null && Here._rec;

        const float Scale = 0.1f, Side = 0.18f, High = 0.135f;
        static readonly Vector2 Screen = new Vector2(2.42f, 1.361f), ScreenAt = new Vector2(-0.36f, 0.39f);

        static bool _video = true, _hd, _fast, _selfie, _pov;
        static Pose _home;

        Transform _lens;
        Camera _cam;
        RenderTexture _rt;
        Material _show, _cook;
        WorldBoard _board;
        TextMesh _note, _dot;
        Renderer _lamp;
        readonly List<GameObject> _glass = new List<GameObject>();
        bool _on, _rec, _held, _left, _spawned, _due, _wants, _shutter;
        float _idle, _next, _since, _noteFor, _flash, _busyFor;
        Vector3 _gripAt;
        Quaternion _gripTurn;
        Pose _eye;
        Recorder _file;
        Ears _ears;
        static Game G => Game.Instance;

        // ---------------------------------------------------------------- where it is

        /// <summary>In the lab: it lies in its place, unless it's busy somewhere.</summary>
        public static void Home(Pose at)
        {
            _home = at;
            if (Here == null) Make_();
            if (Here._rec && !_pov) return;
            Here._spawned = false;
            Here.gameObject.SetActive(true);
            Here.LetGo();
            Here.transform.SetPositionAndRotation(at.position, at.rotation);
        }

        /// <summary>Another map: it stays in the lab, unless it's filming or you asked for it.</summary>
        public static void Travel(bool hub)
        {
            if (Here == null) return;
            Here.LetGo();
            if (hub && !Here._spawned && !(Here._rec && !_pov)) return; // (Home puts it down)
            if (Here._spawned || Here._rec && !_pov) Here.Invoke("Front", 0.4f);
            else Here.gameObject.SetActive(false);
        }

        /// <summary>Settings: bring it here.</summary>
        public static void Spawn()
        {
            if (Here == null) Make_();
            Here._spawned = true;
            Here.gameObject.SetActive(true);
            Here.Front();
            Here.Turn(true);
        }
        public static void StopNow() { if (Here != null && Here._rec) Here.Stop(); }

        void Front()
        {
            var eye = G.Player.Camera.transform;
            Vector3 f = eye.forward; f.y = 0;
            f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            transform.SetPositionAndRotation(eye.position + f * 0.55f + Vector3.down * 0.12f, Quaternion.LookRotation(-f) * Quaternion.Euler(-12f, 0, 0));
        }

        static void Make_()
        {
            var go = new GameObject("PeelCam");
            go.transform.SetParent(G.transform, false);
            Here = go.AddComponent<PeelCam>();
            Here.Build();
        }

        void Build()
        {
            var body = Make.Model("PeelCam", transform);
            Layers.SetRecursive(body, Layers.Actor);
            foreach (var r in body.GetComponentsInChildren<Renderer>()) if (r.name.EndsWith("_Lamp")) _lamp = r;
            if (_lamp != null) _lamp.enabled = false;
            var pad = new GameObject("Pad").transform;
            pad.SetParent(transform, false);
            pad.localPosition = new Vector3(0, 0, 0.0105f);
            _board = WorldBoard.Create(new Pose(pad.position, pad.rotation), new Vector2(3.3f, 2.4f), "", false, pad, false);
            _board.transform.localScale = Vector3.one * Scale;
            _lens = new GameObject("PeelLens").transform;
            _lens.SetParent(G.transform, false);
        }

        void OnDestroy()
        {
            if (Here == this) Here = null;
            if (_file != null) _file.Drop();
            if (_ears != null) Destroy(_ears);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_show != null) Destroy(_show);
            if (_cook != null) Destroy(_cook);
            if (_lens != null) Destroy(_lens.gameObject);
        }

        // ---------------------------------------------------------------- the screen

        public void Turn(bool on)
        {
            if (_on == on) { return; }
            _on = on;
            _idle = 0f;
            Sfx.Play(on ? Sfx.Power : Sfx.Click, transform.position, 0.4f);
            if (on) Eye();
            else if (_cam != null) _cam.enabled = false;
            Fill();
        }

        void Eye()
        {
            if (_cam == null)
            {
                _cam = _lens.gameObject.AddComponent<Camera>();
                _cam.stereoTargetEye = StereoTargetEyeMask.None;
                _cam.clearFlags = CameraClearFlags.Skybox;
                _cam.allowHDR = false;
                _cam.nearClipPlane = 0.06f;
                _cam.farClipPlane = 260f;
                _cam.depth = -8;
                _cam.enabled = false;
                var far = new float[32];
                far[Layers.Small] = far[Layers.StillSmall] = 32f;
                _cam.layerCullDistances = far;
            }
            Size();
        }

        /// <summary>The picture is only as big as it has to be: small on the little screen, big while filming.</summary>
        void Size()
        {
            int h = _rec || _wants ? (_hd || _wants ? 1080 : 720) : 360, w = h * 16 / 9;
            if (_rt != null && _rt.height == h) return;
            var old = _rt;
            _rt = Make.Picture("PeelCam", w, h);
            _rt.filterMode = FilterMode.Bilinear;
            _cam.targetTexture = _rt;
            _cam.aspect = 16f / 9f;
            if (_show == null) _show = new Material(Palette.Mat("Screen")) { name = "PeelScreen" };
            _show.SetTexture("_BaseMap", _rt);
            _show.mainTexture = _rt;
            _show.SetColor("_BaseColor", Color.white);
            if (old != null) { old.Release(); Destroy(old); }
        }

        void Fill()
        {
            _board.Clear();
            _glass.Clear();
            _note = _dot = null;
            if (!_on) return;
            var q = _board.AddPicture(null, ScreenAt, Screen);
            q.transform.localPosition = new Vector3(-ScreenAt.x, ScreenAt.y, 0.07f);
            q.GetComponent<Renderer>().sharedMaterial = _show;
            // What's on the right looks at you the way a phone does.
            Vector2 b = new Vector2(0.62f, 0.27f);
            float x = 1.24f;
            Key(_video ? "VIDEO" : "PHOTO", new Vector2(x, 0.93f), b, "Button", () => { if (_rec) return; _video = !_video; Fill(); });
            Key(_selfie ? "SELFIE" : "BACK", new Vector2(x, 0.61f), b, _selfie ? "ButtonOn" : "Button", () => { _selfie = !_selfie; _pov = false; Fill(); });
            Key("MY EYES", new Vector2(x, 0.29f), b, _pov ? "ButtonOn" : "ButtonOff", () => { _pov = !_pov; _eye = new Pose(); Fill(); });
            Key(_rec ? "STOP" : _video ? "RECORD" : "SNAP", new Vector2(-0.36f, -0.80f), new Vector2(0.92f, 0.34f), _rec ? "Yellow" : "ButtonRed", Shutter);
            Key(_hd ? "1080p" : "720p", new Vector2(-1.24f, -0.80f), new Vector2(0.62f, 0.28f), "Button", () => { if (_rec) return; _hd = !_hd; Fill(); });
            Key(_fast ? "60 fps" : "30 fps", new Vector2(0.52f, -0.80f), new Vector2(0.62f, 0.28f), "Button", () => { if (_rec) return; _fast = !_fast; Fill(); });
            Key("PUT AWAY", new Vector2(x, -0.80f), b, "ButtonOff", Away);
            _note = _board.ContentLabel("", new Vector2(-0.36f, -0.44f), 0.085f, Color.white);
            _dot = _board.ContentLabel("", new Vector2(x, -0.10f), 0.085f, new Color(1f, 0.25f, 0.2f));
            Layers.SetRecursive(_board.gameObject, Layers.Actor);
        }

        void Key(string name, Vector2 at, Vector2 size, string style, Action press)
        {
            _board.AddButton(name, at, size, () => { _idle = 0f; press(); }).SetStyle(style);
        }

        void Note(string text, float secs) { if (_note != null) _note.text = text; _noteFor = secs; Last = text; }

        void Away()
        {
            if (_rec) Stop();
            LetGo();
            Turn(false);
            _spawned = false;
            if (G.Map is HubMap) transform.SetPositionAndRotation(_home.position, _home.rotation);
            else gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- pictures and videos

        public void Shutter()
        {
            if (!_on) Turn(true);
            if (_rec) { Stop(); return; }
            if (_video) Record();
            else if (!_wants) { _wants = true; Size(); _next = 0f; }
        }

        void Record()
        {
            if (_busyFor > 0f) return;
            _rec = true;
            _since = 0f;
            _next = 0f;
            Frames = 0;
            Size();
            var ears = FindFirstObjectByType<AudioListener>();
            #if !UNITY_WEBGL
            if (ears != null) _ears = ears.gameObject.AddComponent<Ears>();
            #endif
            _file = Recorder.Start(_rt.width, _rt.height, _fast ? 60 : 30, _ears != null ? AudioSettings.outputSampleRate : 0, _ears != null ? Ears.Channels : 0);
            Sfx.Play(Sfx.Click, transform.position, 0.6f);
            Fill();
            if (_file == null || _file.Broken) Note("It can't save videos here", 4f);
        }

        void Stop()
        {
            _rec = false;
            if (_ears != null) { Destroy(_ears); _ears = null; }
            if (_file != null) { _file.Finish(said => Note(said, 5f)); _busyFor = 1f; }
            _file = null;
            Sfx.Play(Sfx.Click, transform.position, 0.6f);
            Size();
            Fill();
            Note("Saving...", 5f);
            G.ShowHud("Video saved\n" + Recorder.Place(true), 2.5f);
        }

        /// <summary>What the camera saw last frame goes to the film.</summary>
        void Develop()
        {
            if (_cook == null) _cook = new Material(Resources.Load<Shader>("Shaders/Peel"));
            if (_wants)
            {
                _wants = false;
                _flash = 1f;
                Photos++;
                var flat = RenderTexture.GetTemporary(_rt.width, _rt.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(_rt, flat, _cook, 0);
                int w = _rt.width, h = _rt.height;
                AsyncGPUReadback.Request(flat, 0, TextureFormat.RGBA32, r =>
                {
                    RenderTexture.ReleaseTemporary(flat);
                    if (r.hasError) { Note("That didn't work", 3f); return; }
                    // Top row first came out of there; a texture starts at the bottom.
                    var px = r.GetData<Color32>();
                    var turned = new Color32[px.Length];
                    for (int y = 0; y < h; y++) Unity.Collections.NativeArray<Color32>.Copy(px, (h - 1 - y) * w, turned, y * w, w);
                    var t = new Texture2D(w, h, TextureFormat.RGB24, false);
                    t.SetPixels32(turned);
                    t.Apply(false);
                    string said = Recorder.Picture(t.EncodeToJPG(92));
                    Destroy(t);
                    Note(said == "" ? "Saved: " + Recorder.Place(false) : said, 4f);
                });
                Sfx.Play(Sfx.ClickEmpty, transform.position, 0.8f);
                if (!_rec) Size();
                return;
            }
            if (_rec && _file != null) { _file.Take(_rt, _cook, _since); Frames = _file.Count; }
        }

        // ---------------------------------------------------------------- every frame

        void LateUpdate()
        {
            var rig = G != null ? G.Player : null;
            if (rig == null || rig.Tools == null) return;
            float dt = Time.unscaledDeltaTime;
            Hands(rig);
            if (_due) { _due = false; Develop(); }
            _busyFor -= dt;
            if (!_on) return;
            _idle += dt;
            _since += dt;
            if (_rec && _ears != null && _file != null) _file.Hear(_ears);
            if (_noteFor > 0f) { _noteFor -= dt; if (_noteFor <= 0f && _note != null) _note.text = ""; }
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 3f);
            _show.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(4f, 4f, 4f), _flash));
            bool blink = _rec && _since % 1f < 0.6f;
            if (_lamp != null && _lamp.enabled != blink) _lamp.enabled = blink;
            if (_dot != null) _dot.text = _rec ? "\u25CF " + (int)_since / 60 + ":" + ((int)_since % 60).ToString("00") : "";
            if (_rec && _file != null && _file.Broken) { Stop(); return; }
            Aim(rig, dt);
            if (_idle > 240f && !_rec && !_held) { Turn(false); return; }
            // It draws the whole world again: only as often as it has to, and hardly ever when nobody's looking.
            Vector3 to = transform.position - rig.HeadPosition;
            bool looking = to.sqrMagnitude < 9f && Vector3.Dot(to.normalized, rig.Camera.transform.forward) > 0.5f;
            float every = _rec ? 1f / (_fast ? 60f : 30f) : _wants ? 0f : looking ? 1f / 18f : 1f;
            _next -= dt;
            bool now = _next <= 0.002f;
            if (now) { _next = Mathf.Max(_next + every, 0f); _due = _rec || _wants; }
            _cam.enabled = now;
        }

        void Aim(PlayerRig rig, float dt)
        {
            if (_pov)
            {
                // Your eyes, but calmer.
                var h = rig.Camera.transform;
                if (_eye.rotation.w == 0f && _eye.rotation.x == 0f && _eye.rotation.y == 0f && _eye.rotation.z == 0f || (_eye.position - h.position).sqrMagnitude > 4f) _eye = new Pose(h.position, h.rotation);
                Vector3 f = h.forward, up = Mathf.Abs(f.y) > 0.97f ? h.up : Vector3.Lerp(h.up, Vector3.up, 0.5f);
                _eye.rotation = Quaternion.Slerp(_eye.rotation, Quaternion.LookRotation(f, up), 1f - Mathf.Exp(-dt * 11f));
                _eye.position = h.position;
                _lens.SetPositionAndRotation(_eye.position, _eye.rotation);
                _cam.fieldOfView = 78f;
                _cam.cullingMask = ~((1 << Layers.HudOnly) | (1 << Layers.MirrorOnly));
            }
            else
            {
                Vector3 at = transform.TransformPoint(_selfie ? new Vector3(0, 0.115f, 0.03f) : new Vector3(-0.055f, 0.045f, -0.06f));
                var turn = transform.rotation * (_selfie ? Quaternion.identity : Quaternion.Euler(0, 180f, 0));
                _lens.SetPositionAndRotation(at, _held && (_lens.position - at).sqrMagnitude < 1f ? Quaternion.Slerp(_lens.rotation, turn, 1f - Mathf.Exp(-dt * 14f)) : turn);
                _cam.fieldOfView = _selfie ? 66f : 56f;
                _cam.cullingMask = ~((1 << Layers.HudOnly) | (1 << Layers.Player));
            }
            _cam.backgroundColor = rig.Camera.backgroundColor;
        }

        void Hands(PlayerRig rig)
        {
            if (!rig.InVR || rig.Dead || rig.Captive) { LetGo(); return; }
            if (!_held)
            {
                foreach (bool left in new[] { true, false })
                {
                    var node = Digits.Node(left);
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    if (hand == null || rig.Tools.HandBusy(node) || XRInputs.Grip(node) < 0.55f) continue;
                    // How far from the edge of the case?
                    Vector3 p = transform.InverseTransformPoint(hand.TransformPoint(Fist.Palm));
                    Vector3 off = p - new Vector3(Mathf.Clamp(p.x, -Side, Side), Mathf.Clamp(p.y, -High, High), Mathf.Clamp(p.z, -0.02f, 0.02f));
                    if (off.sqrMagnitude > 0.13f * 0.13f) continue;
                    _held = true;
                    _left = left;
                    _shutter = true;
                    _gripAt = Quaternion.Inverse(hand.rotation) * (transform.position - hand.position);
                    _gripTurn = Quaternion.Inverse(hand.rotation) * transform.rotation;
                    Toys.Last = "PeelCam taken";
                    XRInputs.Buzz(node, 0.5f, 0.06f);
                    _idle = 0f;
                    Turn(true);
                    break;
                }
                if (!_held) return;
            }
            var mine = Digits.Node(_left);
            if (XRInputs.Grip(mine) < 0.35f || rig.Tools.HandBusy(mine)) { LetGo(); return; }
            var palm = _left ? rig.LeftHandVisual : rig.RightHandVisual;
            transform.SetPositionAndRotation(palm.position + palm.rotation * _gripAt, palm.rotation * _gripTurn);
            _idle = 0f;
            XRInputs.Lend(mine);
            // The trigger of the hand that holds it is the shutter.
            bool pull = XRInputs.Trigger(mine) > 0.7f;
            if (pull && !_shutter) Shutter();
            _shutter = pull || _shutter && XRInputs.Trigger(mine) > 0.4f;
        }

        /// <summary>It stays where you leave it.</summary>
        void LetGo() { _held = false; }

        // ---------------------------------------------------------------- what's to hear

        /// <summary>Sits on your ears and writes down what they get.</summary>
        sealed class Ears : MonoBehaviour
        {
            public static int Channels => AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            readonly short[] _ring = new short[262144];
            int _in, _out;
            readonly object _lock = new object();

            void OnAudioFilterRead(float[] data, int channels)
            {
                lock (_lock)
                    for (int i = 0; i < data.Length; i++)
                    {
                        _ring[_in] = (short)(Mathf.Clamp(data[i], -1f, 1f) * 32767f);
                        _in = (_in + 1) % _ring.Length;
                        if (_in == _out) _out = (_out + channels) % _ring.Length;
                    }
            }

            public short[] Read()
            {
                lock (_lock)
                {
                    int n = (_in - _out + _ring.Length) % _ring.Length;
                    var s = new short[n];
                    for (int i = 0; i < n; i++) s[i] = _ring[(_out + i) % _ring.Length];
                    _out = _in;
                    return s;
                }
            }
        }

        // ---------------------------------------------------------------- saving

        /// <summary>Where the film goes: the headset's gallery, or a download.</summary>
        sealed class Recorder
        {
            public bool Broken { get; private set; }
            public int Count { get; private set; }
            int _w, _h, _rate, _ch;
            long _heard;
            #if UNITY_ANDROID && !UNITY_EDITOR
            AndroidJavaObject _java;
            static AndroidJavaObject Activity { get { using (var p = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) return p.GetStatic<AndroidJavaObject>("currentActivity"); } }
            #elif UNITY_WEBGL && !UNITY_EDITOR
            [DllImport("__Internal")] static extern void BoscisSnap(byte[] jpg, int len, string name);
            [DllImport("__Internal")] static extern int BoscisFilmStart(int w, int h, int fps, string name);
            [DllImport("__Internal")] static extern void BoscisFilmFrame(byte[] rgba, int len);
            [DllImport("__Internal")] static extern void BoscisFilmStop();
            #endif

            static string Name => "Boscis_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            public static string Place(bool video)
            {
                #if UNITY_ANDROID && !UNITY_EDITOR
                return video ? "Files > Movies > Boscis" : "Files > Pictures > Boscis";
                #else
                return "your downloads";
                #endif
            }

            public static string Picture(byte[] jpg)
            {
                #if UNITY_ANDROID && !UNITY_EDITOR
                try { using (var c = new AndroidJavaClass("com.boscis.rec.PeelRecorder")) return c.CallStatic<string>("picture", Activity, Name, (sbyte[])(Array)jpg); }
                catch (Exception e) { Debug.LogWarning("[Boscis] picture: " + e.Message); return "Couldn't save it"; }
                #elif UNITY_WEBGL && !UNITY_EDITOR
                BoscisSnap(jpg, jpg.Length, Name + ".jpg");
                return "";
                #else
                return "";
                #endif
            }

            public static Recorder Start(int w, int h, int fps, int rate, int channels)
            {
                var r = new Recorder { _w = w, _h = h, _rate = rate, _ch = channels };
                try
                {
                    int bits = (h > 800 ? 14000000 : 8000000) * (fps > 40 ? 3 : 2) / 2;
                    #if UNITY_ANDROID && !UNITY_EDITOR
                    r._java = new AndroidJavaObject("com.boscis.rec.PeelRecorder", Activity, Name, w, h, fps, bits, rate, channels);
                    #elif UNITY_WEBGL && !UNITY_EDITOR
                    if (BoscisFilmStart(w, h, fps, Name + ".webm") == 0) r.Broken = true;
                    #else
                    r.Broken = bits < 0;
                    #endif
                }
                catch (Exception e) { r.Broken = true; Debug.LogWarning("[Boscis] recording: " + e.Message); }
                return r;
            }

            byte[] _bytes;
            public void Take(RenderTexture from, Material cook, float at)
            {
                if (Broken) return;
                #if UNITY_ANDROID && !UNITY_EDITOR
                var flat = RenderTexture.GetTemporary(_w, _h * 3 / 2, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear);
                cook.SetVector("_Size", new Vector4(_w, _h, 0, 0));
                Graphics.Blit(from, flat, cook, 1);
                const TextureFormat f = TextureFormat.R8;
                #else
                var flat = RenderTexture.GetTemporary(_w, _h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                Graphics.Blit(from, flat, cook, 0);
                const TextureFormat f = TextureFormat.RGBA32;
                #endif
                long us = (long)(at * 1000000.0);
                AsyncGPUReadback.Request(flat, 0, f, r =>
                {
                    RenderTexture.ReleaseTemporary(flat);
                    if (r.hasError || Broken) return;
                    var d = r.GetData<byte>();
                    if (_bytes == null || _bytes.Length != d.Length) _bytes = new byte[d.Length];
                    d.CopyTo(_bytes);
                    Count++;
                    try { Put(us); } catch (Exception e) { Broken = true; Debug.LogWarning("[Boscis] recording: " + e.Message); }
                });
            }

            void Put(long us)
            {
                #if UNITY_ANDROID && !UNITY_EDITOR
                if (_java == null) return;
                _java.Call("frame", (sbyte[])(Array)_bytes, us);
                if (Count % 30 == 0 && _java.Call<string>("problem") != "") Broken = true;
                #elif UNITY_WEBGL && !UNITY_EDITOR
                BoscisFilmFrame(_bytes, _bytes.Length);
                #endif
            }

            public void Hear(Ears ears)
            {
                var s = ears.Read();
                if (s.Length == 0 || Broken || _rate == 0) return;
                #if UNITY_ANDROID && !UNITY_EDITOR
                try { if (_java != null) _java.Call("sound", s, _heard / _ch * 1000000L / _rate); } catch (Exception) { }
                #endif
                _heard += s.Length;
            }

            public void Finish(Action<string> say)
            {
                bool bad = Broken;
                #if UNITY_ANDROID && !UNITY_EDITOR
                if (_java != null) { _java.Call("stop"); G.StartCoroutine(Wait(_java, say)); _java = null; Broken = true; return; }
                #elif UNITY_WEBGL && !UNITY_EDITOR
                if (!bad) BoscisFilmStop();
                #endif
                Broken = true;
                say(bad ? "That didn't work" : "Saved: " + Place(true));
            }

            #if UNITY_ANDROID && !UNITY_EDITOR
            static System.Collections.IEnumerator Wait(AndroidJavaObject java, Action<string> say)
            {
                for (int i = 0; i < 100 && !java.Call<bool>("isDone"); i++) yield return new WaitForSecondsRealtime(0.1f);
                string wrong = java.Call<string>("problem");
                if (wrong != "") Debug.LogWarning("[Boscis] video: " + wrong);
                say(wrong == "" ? "Saved: " + Place(true) : "That didn't work");
                java.Dispose();
            }
            #endif

            public void Drop() { try { Finish(x => { }); } catch (Exception) { } }
        }
    }
}
