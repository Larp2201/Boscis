using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Video;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The television in the lounge, and the Flame Stick that works it. Pick it up: A turns the TV on, there's one channel (Larptv), A opens it,
    /// the joystick picks a video, A plays it. B leaves the video; anywhere else B turns the TV off.
    /// The videos come straight from the page TikTok makes for showing a profile elsewhere, so they're always the newest ones.
    /// </summary>
    public sealed class Telly : MonoBehaviour
    {
        public const string Who = "larpfx_";
        const float W = 2.4f, H = 1.35f;
        const int Columns = 5, Most = 10;

        [Serializable] class Person { public string nickname = "", signature = "", avatarThumbUrl = ""; }
        [Serializable] class Clip { public string id = "", desc = "", coverUrl = "", playAddr = ""; public int width = 0, height = 0; }
        [Serializable] class Clips { public Clip[] all = new Clip[0]; }
        enum Page { Off, Channels, Profile, Video }

        static readonly Color Ink = new Color(0.96f, 0.96f, 0.98f), Quiet = new Color(0.62f, 0.64f, 0.70f), Flame = new Color(1f, 0.50f, 0.12f);

        public static Telly Here;
        /// <summary>What's on, for the playtest.</summary>
        public string State => _page + (_page == Page.Profile || _page == Page.Video ? " " + _on : "") + (_held ? " held" : "") + (_person != null ? " feed " + _clips.Length : "");

        Page _page;
        Transform _root, _show, _frame, _stick;
        Person _person;
        Clip[] _clips = new Clip[0];
        Texture2D _face;
        readonly Dictionary<string, Texture2D> _covers = new Dictionary<string, Texture2D>();
        readonly List<Material> _paints = new List<Material>();
        readonly List<Vector2> _spots = new List<Vector2>();
        float _fetched = -9999f, _drop, _gone;
        bool _fetching, _failed, _held, _left, _a, _b, _pushed;
        int _on;
        Pose _home;
        VideoPlayer _video;
        AudioSource _sound;
        RenderTexture _film;
        TextMesh _note;
        MeshRenderer _picture;

        static Game G => Game.Instance;

        /// <summary><paramref name="screen"/>: the middle of the screen, its front along +Z. <paramref name="stick"/>: where the Flame Stick lies.</summary>
        public static Telly Create(Transform parent, Pose screen, Pose stick)
        {
            var go = new GameObject("Telly");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(screen.position, screen.rotation);
            var t = go.AddComponent<Telly>();
            t._root = go.transform;
            t._home = stick;
            t._sound = go.AddComponent<AudioSource>();
            t._sound.spatialBlend = 1f;
            t._sound.volume = 0.22f; // like a TV in the corner, not like a cinema
            t._sound.minDistance = 1f;
            t._sound.maxDistance = 8f;
            t._sound.rolloffMode = AudioRolloffMode.Linear;
            t._sound.playOnAwake = false;
            t._stick = new GameObject("FlameStick").transform;
            t._stick.SetParent(parent, false);
            Make.Model("FlameStick", t._stick);
            var name = Make.Text(t._stick, "FLAME STICK", new Vector3(0, 0.0095f, -0.036f), 0.0062f, new Color(0.8f, 0.8f, 0.82f));
            name.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Layers.SetRecursive(t._stick.gameObject, Layers.Actor);
            t._stick.SetPositionAndRotation(stick.position, stick.rotation);
            t.Open(Page.Off);
            Here = t;
            return t;
        }

        void OnDestroy()
        {
            if (Here == this) Here = null;
            Wipe();
            foreach (var c in _covers.Values) if (c != null) Destroy(c);
            if (_face != null) Destroy(_face);
            if (_film != null) { _film.Release(); Destroy(_film); }
        }

        // ---------------------------------------------------------------- the stick in your hand

        void LateUpdate()
        {
            var rig = G != null ? G.Player : null;
            if (rig == null || rig.Tools == null) return;
            if (_video != null && _film != null && _video.isPlaying && _note != null && _note.text != "") _note.text = "";
            if (!rig.InVR || rig.Dead || rig.Driving || rig.Captive) { if (_held) LetGo(); Settle(); return; }
            if (!_held)
            {
                Settle();
                foreach (bool left in new[] { true, false })
                {
                    var node = Digits.Node(left);
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    if (hand == null || rig.Tools.HandBusy(node) || XRInputs.Grip(node) < 0.55f || (hand.position - _stick.position).sqrMagnitude > 0.3f * 0.3f) continue; // a small thing on a low table: you don't have to be exact
                    _held = true;
                    _left = left;
                    _a = _b = _pushed = true; // let go of the buttons first
                    Toys.Last = "FlameStick taken";
                    XRInputs.Buzz(node, 0.5f, 0.06f);
                    if (_page == Page.Off) G.ShowHud("A turns the TV on", 2.5f);
                    break;
                }
                if (!_held) return;
            }
            var mine = Digits.Node(_left);
            if (XRInputs.Grip(mine) < 0.35f || rig.Tools.HandBusy(mine)) { LetGo(); return; }
            var palm = _left ? rig.LeftHandVisual : rig.RightHandVisual;
            _stick.SetPositionAndRotation(palm.TransformPoint(Fist.Palm), Fist.Gun(palm.rotation, _left));
            XRInputs.Lend(mine);
            bool a = XRInputs.MyPrimary(mine), b = XRInputs.MySecondary(mine);
            Vector2 s = XRInputs.MyStick(mine);
            if (a && !_a) Press(true);
            if (b && !_b) Press(false);
            bool push = s.sqrMagnitude > 0.36f;
            if (push && !_pushed) Step(Mathf.Abs(s.x) >= Mathf.Abs(s.y) ? new Vector2Int(s.x > 0 ? 1 : -1, 0) : new Vector2Int(0, s.y > 0 ? -1 : 1));
            _pushed = push || _pushed && s.sqrMagnitude > 0.12f;
            _a = a;
            _b = b;
        }

        void LetGo() { _held = false; _drop = 0f; _gone = 0f; }

        /// <summary>It falls on whatever is under it. Left somewhere far away it's back on the table after a while.</summary>
        void Settle()
        {
            _gone += Time.deltaTime;
            bool far = (_stick.position - _home.position).sqrMagnitude > 36f || _stick.position.y < _home.position.y - 3f;
            if (_gone > (far ? 6f : 45f) && (_stick.position - _home.position).sqrMagnitude > 0.01f) { _stick.SetPositionAndRotation(_home.position, _home.rotation); _drop = -1f; }
            if (_drop < 0f) return;
            _drop += Time.deltaTime * 9.8f;
            float fall = Mathf.Min(0.4f, _drop * Time.deltaTime);
            RaycastHit hit;
            if (Physics.Raycast(_stick.position + Vector3.up * 0.05f, Vector3.down, out hit, fall + 0.065f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                _stick.SetPositionAndRotation(hit.point + Vector3.up * 0.012f, Quaternion.Euler(0, _stick.eulerAngles.y, 0));
                if (_drop > 1.5f) Sfx.Play(Sfx.Click, hit.point, 0.4f);
                _drop = -1f;
            }
            else _stick.position += Vector3.down * fall;
        }

        /// <summary>A (true) or B (false).</summary>
        public void Press(bool a)
        {
            if (_held) XRInputs.Buzz(Digits.Node(_left), 0.35f, 0.03f);
            Sfx.Play(Sfx.Click, _root.position, 0.35f);
            if (!a) { Open(_page == Page.Video ? Page.Profile : Page.Off); return; }
            switch (_page)
            {
                case Page.Off: _on = 0; Open(Page.Channels); break;
                case Page.Channels: _on = 0; Open(Page.Profile); break;
                case Page.Profile:
                    if (_clips.Length > 0) Open(Page.Video);
                    else if (_failed) { _fetched = -9999f; Open(Page.Profile); }
                    break;
                case Page.Video:
                    if (_video == null) break;
                    if (_video.isPlaying) _video.Pause(); else _video.Play();
                    break;
            }
        }

        public void Step(Vector2Int way)
        {
            int n = _clips.Length, to = _on;
            if (_page == Page.Video) to = _on + (way.x != 0 ? way.x : way.y); // on to the next one, like you're used to
            else if (_page == Page.Profile) to = _on + way.x + way.y * Columns;
            else return;
            if (to < 0 || to >= n || to == _on) return;
            _on = to;
            if (_held) XRInputs.Buzz(Digits.Node(_left), 0.2f, 0.02f);
            if (_page == Page.Video) Open(Page.Video); else Point();
        }

        // ---------------------------------------------------------------- what's on the screen. (0,0) is its middle, x goes right as you see it.

        static Vector3 At(float x, float y, float z) => new Vector3(-x, y, z);
        static readonly Quaternion Facing = Quaternion.Euler(0, 180f, 0);

        MeshRenderer Plate(float x, float y, float w, float h, float z, Color c, Texture pic = null, float shape = 0f)
        {
            var go = Make.Shape(PrimitiveType.Quad, _show, "Plate", At(x, y, z), new Vector3(w, h, 1f), "Screen");
            go.transform.localRotation = Facing;
            go.layer = Layers.Actor;
            var m = new Material(Palette.Mat("Screen"));
            m.SetColor("_BaseColor", c);
            if (pic != null)
            {
                m.SetTexture("_BaseMap", pic);
                if (shape > 0f) // cut the sides or the top and bottom off, so nothing gets squashed
                {
                    float have = pic.width / (float)pic.height, want = w / h;
                    Vector2 k = have > want ? new Vector2(want / have, 1f) : new Vector2(1f, have / want);
                    m.SetTextureScale("_BaseMap", k);
                    m.SetTextureOffset("_BaseMap", (Vector2.one - k) * 0.5f);
                }
            }
            _paints.Add(m);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }

        TextMesh Words(string s, float x, float y, float size, Color c, TextAnchor to = TextAnchor.MiddleLeft)
        {
            var t = Make.Text(_show, s, At(x, y, 0.012f), size, c, to);
            t.transform.localRotation = Facing;
            t.alignment = to == TextAnchor.MiddleCenter ? TextAlignment.Center : TextAlignment.Left;
            t.gameObject.layer = Layers.Actor;
            return t;
        }

        void Wipe()
        {
            if (_video != null) { _video.Stop(); Destroy(_video); _video = null; }
            if (_sound != null) _sound.Stop();
            if (_show != null) Destroy(_show.gameObject);
            foreach (var m in _paints) Destroy(m);
            _paints.Clear();
            _spots.Clear();
            _frame = null;
            _note = null;
            _picture = null;
        }

        void Open(Page p)
        {
            Wipe();
            _page = p;
            _show = new GameObject("Show").transform;
            _show.SetParent(_root, false);
            Plate(0, 0, W, H, 0.002f, p == Page.Off ? new Color(0.012f, 0.012f, 0.016f) : p == Page.Video ? Color.black : new Color(0.055f, 0.058f, 0.075f));
            if (p == Page.Off) return;
            if (Time.time - _fetched > 2400f && !_fetching) StartCoroutine(Fetch());
            switch (p)
            {
                case Page.Channels: Channels(); break;
                case Page.Profile: Profile(); break;
                case Page.Video: Watch(); break;
            }
        }

        void Channels()
        {
            Words("FLAME STICK", -1.08f, 0.52f, 0.085f, Flame);
            Words("Channels", -1.08f, 0.33f, 0.06f, Quiet);
            Plate(-0.56f, -0.03f, 1.06f, 0.42f, 0.004f, Color.white);
            Plate(-0.56f, -0.03f, 1.04f, 0.40f, 0.006f, new Color(0.14f, 0.15f, 0.19f));
            Plate(-0.88f, -0.03f, 0.30f, 0.30f, 0.008f, _face != null ? Color.white : Flame, _face, 1f);
            Words("Larptv", -0.68f, -0.03f, 0.115f, Ink);
        }

        void Profile()
        {
            Plate(-0.93f, 0.47f, 0.30f, 0.30f, 0.006f, _face != null ? Color.white : Flame, _face, 1f);
            Words(_person != null && TellyFeed.Plain(_person.nickname, 24) != "" ? TellyFeed.Plain(_person.nickname, 24) : "Larpfx", -0.73f, 0.53f, 0.105f, Ink);
            if (_person != null) Words(TellyFeed.Plain(_person.signature, 60), -0.73f, 0.41f, 0.058f, Quiet);
            if (_clips.Length == 0)
            {
                _note = Words(_failed ? "Can't reach the videos. A tries again." : "Getting the videos...", 0, -0.15f, 0.06f, Quiet, TextAnchor.MiddleCenter);
                return;
            }
            const float wide = 0.40f, high = 0.40f, dx = 0.445f, dy = 0.455f;
            var back = Plate(0, 0, wide + 0.03f, high + 0.03f, 0.005f, Color.white);
            _frame = back.transform;
            for (int i = 0; i < _clips.Length; i++)
            {
                var at = new Vector2((i % Columns - (Columns - 1) * 0.5f) * dx, 0.055f - i / Columns * dy);
                _spots.Add(at);
                Texture2D c;
                _covers.TryGetValue(_clips[i].id, out c);
                Plate(at.x, at.y, wide, high, 0.008f, c != null ? Color.white : new Color(0.17f, 0.18f, 0.23f), c, 1f);
            }
            _on = Mathf.Clamp(_on, 0, _clips.Length - 1);
            Point();
        }

        void Point() { if (_frame != null && _on < _spots.Count) _frame.localPosition = At(_spots[_on].x, _spots[_on].y, 0.005f); }

        void Watch()
        {
            var c = _clips[_on];
            Texture2D cover;
            _covers.TryGetValue(c.id, out cover);
            float shape = cover != null ? cover.width / (float)cover.height : 9f / 16f;
            if (c.width > 0 && c.height > 0) shape = c.width / (float)c.height;
            _picture = Frame(shape, cover);
            _note = Words(string.IsNullOrEmpty(c.playAddr) ? "Videos only play in the headset app" : "Loading...", 0, -0.58f, 0.05f, Ink, TextAnchor.MiddleCenter);
            string say = TellyFeed.Wrap(TellyFeed.Plain(c.desc, 130), 17, 7);
            if (shape < 1.05f) Words(say, H * 0.5f * Mathf.Max(shape, 0.55f) + 0.05f, 0f, 0.045f, Quiet);
            if (string.IsNullOrEmpty(c.playAddr)) return;
            _video = gameObject.AddComponent<VideoPlayer>();
            _video.playOnAwake = false;
            _video.source = VideoSource.Url;
            _video.url = c.playAddr;
            _video.isLooping = true;
            _video.renderMode = VideoRenderMode.RenderTexture;
            _video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _video.controlledAudioTrackCount = 1;
            _video.EnableAudioTrack(0, true);
            _video.SetTargetAudioSource(0, _sound);
            _video.prepareCompleted += Ready;
            _video.errorReceived += Broken;
            _video.Prepare();
        }

        MeshRenderer Frame(float shape, Texture pic)
        {
            float h = H, w = H * shape;
            if (w > W) { w = W; h = W / shape; }
            return Plate(0, 0, w, h, 0.004f, pic != null ? Color.white : new Color(0.1f, 0.1f, 0.12f), pic);
        }

        void Ready(VideoPlayer v)
        {
            if (v != _video || _picture == null) return;
            int w = Mathf.Clamp((int)v.width, 16, 1280), h = Mathf.Clamp((int)v.height, 16, 1280);
            if (_film == null || _film.width != w || _film.height != h)
            {
                if (_film != null) { _film.Release(); Destroy(_film); }
                _film = new RenderTexture(w, h, 0) { name = "Film" };
            }
            v.targetTexture = _film;
            Destroy(_picture.gameObject);
            _picture = Frame(w / (float)h, _film);
            v.Play();
        }

        void Broken(VideoPlayer v, string why)
        {
            Debug.Log("[Boscis] the TV can't play that: " + why);
            _fetched = -9999f; // their addresses only work for a while: get new ones
            if (_note != null) _note.text = "This one won't play. B goes back.";
        }

        // ---------------------------------------------------------------- where it comes from

        const string Site = "https://larp2201.github.io/Boscis/";

        /// <summary>Next to the page we're on, or on the website when this isn't a page.</summary>
        static string Beside(string file)
        {
            if (Application.platform != RuntimePlatform.WebGLPlayer) return Site + file;
            string page = Application.absoluteURL;
            int q = page.IndexOfAny(new[] { '?', '#' });
            if (q >= 0) page = page.Substring(0, q);
            return page.Substring(0, page.LastIndexOf('/') + 1) + file;
        }

        IEnumerator Fetch()
        {
            _fetching = true;
            _failed = false;
            string who = "", what = "";
            // The headset asks TikTok itself, a browser isn't allowed to. What the website saved when it was made (names and pictures) is second best.
            foreach (string from in Application.platform == RuntimePlatform.WebGLPlayer ? new[] { Beside("tv/feed.json") } : new[] { "https://www.tiktok.com/embed/@" + Who, Beside("tv/feed.json") })
            {
                using (var ask = UnityWebRequest.Get(from))
                {
                    ask.timeout = 15;
                    yield return ask.SendWebRequest();
                    if (ask.result != UnityWebRequest.Result.Success) continue;
                    who = TellyFeed.Slice(ask.downloadHandler.text, "userInfo");
                    what = TellyFeed.Slice(ask.downloadHandler.text, "videoList");
                }
                if (who != "" && what != "") break;
            }
            _fetching = false;
            _failed = who == "" || what == "";
            _fetched = _failed ? Time.time - 2370f : Time.time;
            if (!_failed)
            {
                try
                {
                    _person = JsonUtility.FromJson<Person>(who);
                    var all = JsonUtility.FromJson<Clips>("{\"all\":" + what + "}").all;
                    if (all.Length > Most) Array.Resize(ref all, Most);
                    _clips = all;
                }
                catch (Exception e) { Debug.Log("[Boscis] the TV doesn't understand the page: " + e.Message); _failed = true; }
            }
            if (_page != Page.Off && _page != Page.Video) Open(_page);
            if (_failed) yield break;
            if (_face == null) yield return Picture(_person.avatarThumbUrl, t => _face = t);
            if (_page == Page.Channels || _page == Page.Profile) Open(_page);
            int n = 0;
            foreach (var c in _clips)
            {
                if (_covers.ContainsKey(c.id)) continue;
                var one = c;
                yield return Picture(c.coverUrl, t => _covers[one.id] = t);
                if (++n % 5 == 0 && _page == Page.Profile) Open(_page);
            }
            if (n % 5 != 0 && _page == Page.Profile) Open(_page);
        }

        static IEnumerator Picture(string from, Action<Texture2D> done)
        {
            if (string.IsNullOrEmpty(from)) yield break;
            using (var ask = UnityWebRequest.Get(from.StartsWith("http") ? from : Beside(from)))
            {
                ask.timeout = 15;
                yield return ask.SendWebRequest();
                if (ask.result != UnityWebRequest.Result.Success) yield break;
                var t = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "TvPicture", wrapMode = TextureWrapMode.Clamp };
                if (t.LoadImage(ask.downloadHandler.data, true)) done(t); else Destroy(t);
            }
        }
    }
}
