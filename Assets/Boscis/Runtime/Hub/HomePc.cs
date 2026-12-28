using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The computer in a hideout of the gang (models: tools/blender/make_desk.py). It has a mouse: squeeze your hand by it, push it over its pad, trigger = click.
    /// Programs: colour.exe (what colour you are), mission-replay.exe (missions you've done) and cs2.exe, which is broken.
    /// The wallpaper and the icon of cs2.exe are drawings by the owner (tools/textures/desktop, packed into Resources/Desktop.bytes).
    /// </summary>
    public class HomePc : MonoBehaviour
    {
        public enum Kind { Office, Black, Dirty, Gaming }
        enum Open { Nothing, Colour, Replay, Broken, Bin }

        static readonly List<HomePc> All = new List<HomePc>();
        /// <summary>What happened last, for the automatic playtest.</summary>
        public static string Last = "";

        static readonly Vector3 PadAt = new Vector3(-0.37f, 0f, 0.235f);
        const float PadSize = 0.8f, Reach = 0.10f, Deep = 0.066f, Near = 0.17f;
        const int H = Crt.H, Bar = 16;

        Crt _crt;
        Transform _mouse;
        Kind _kind;
        int _w, _x, _y, _page;
        Open _open;
        bool _held, _left, _was, _dirty = true, _touched;
        Vector3 _grab;
        float _next, _wait, _bootsAt = -1f;
        static Game G => Game.Instance;

        /// <summary>At = the middle of the desk's top; forward = where you sit.</summary>
        public static HomePc Create(Transform parent, Pose at, Kind kind)
        {
            var go = new GameObject("HomePc " + kind);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at.position, at.rotation);
            var pc = go.AddComponent<HomePc>();
            var t = go.transform;
            pc._kind = kind;
            pc._w = kind == Kind.Gaming ? 520 : Crt.W;
            switch (kind)
            {
                case Kind.Office: Put(t, "OfficePc", Vector3.zero, 0f, 1f); pc._crt = Crt.Create(t, new Vector3(0, 0.335f, -0.112f), new Vector2(0.38f, 0.285f), pc._w, 0f); break;
                case Kind.Black: Put(t, "BlackPc", Vector3.zero, 0f, 1f); pc._crt = Crt.Create(t, new Vector3(0, 0.36f, -0.129f), new Vector2(0.44f, 0.33f), pc._w, 0f); break;
                case Kind.Dirty: Put(t, "DirtyPc", Vector3.zero, 0f, 1f); pc._crt = Crt.Create(t, new Vector3(0, 0.245f, 0.007f), new Vector2(0.33f, 0.25f), pc._w, 0.03f); break;
                default:
                    // The tower lies along the wall under the desk, its glass to the room. It shines on the floor, the wall and the desk's leg.
                    Put(t, "CurvedMonitor", new Vector3(-0.06f, 0, -0.1f), 0f, 1f); Put(t, "GlowKeyboard", new Vector3(0.1f, 0.004f, 0.17f), 0f, 1f); Put(t, "PcTower", new Vector3(0.17f, -0.73f, -0.28f), 4f, 1f);
                    pc._crt = Crt.Create(t, new Vector3(-0.06f, 0.33f, -0.1435f), new Vector2(0.88f, 0.372f), pc._w, -0.107f);
                    RgbGlow.On(t, new[] { t.TransformPoint(0.12f, -0.728f, 0.32f), t.TransformPoint(-0.3f, -0.727f, -0.1f), t.TransformPoint(-0.24f, -0.44f, -0.348f) }, new[] { Vector3.up, Vector3.up, t.forward }, new[] { 0.62f, 0.4f, 0.42f });
                    break;
            }
            Put(t, "MousePad", PadAt, 0f, PadSize);
            pc._mouse = Put(t, "DeskMouse", PadAt + Vector3.up * 0.004f, 0f, 1f);
            pc._x = pc._w / 2; pc._y = H / 2;
            All.RemoveAll(p => p == null);
            All.Add(pc);
            pc.Draw();
            return pc;
        }

        static Transform Put(Transform t, string model, Vector3 at, float yaw, float size)
        {
            var m = Make.Model(model, t);
            if (m == null) return new GameObject(model).transform;
            m.transform.localPosition = at;
            m.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            m.transform.localScale = Vector3.one * size;
            Layers.SetRecursive(m, Layers.Small);
            return m.transform;
        }

        void OnDestroy() { All.Remove(this); }

        // ---------------------------------------------------------------- the mouse

        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Player.Tools == null) return;
            var rig = G.Player;
            float far = (rig.HeadPosition - transform.position).sqrMagnitude;
            if (far > 36f) { _held = false; return; }
            if (_bootsAt < 0f && far < 9f) { _bootsAt = Time.time; Sfx.Play(Sfx.Key, transform.position, 0.5f); }
            if (far < 6f && rig.InVR && !rig.Dead && !rig.Driving && !rig.Captive) Hold(rig); else _held = false;
            Vector3 to = PadAt + new Vector3((0.5f - _x / (float)_w) * 2f * Reach, 0.004f, (_y / (float)H - 0.5f) * 2f * Deep);
            _mouse.localPosition = to;
            if (_wait > 0f && (_wait -= Time.deltaTime) <= 0f) _dirty = true;
            if (Time.time < _next || !_dirty && Time.time - _bootsAt > 2.4f || !_crt.Seen) return;
            _next = Time.time + 1f / 30f;
            _dirty = false;
            Draw();
        }

        void Hold(PlayerRig rig)
        {
            foreach (bool left in new[] { false, true })
            {
                var node = Digits.Node(left);
                var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                if (hand == null || rig.Tools.HandBusy(node) || _held && left != _left) continue;
                Vector3 p = transform.InverseTransformPoint(hand.position);
                float d = (p - _mouse.localPosition).sqrMagnitude;
                if (_held ? XRInputs.Grip(node) < 0.35f || d > 0.25f : false) { _held = false; continue; }
                // By the mouse your hand doesn't push you off the desk.
                if (_held || d < Near * Near) rig.Mover.LetBe(left);
                if (!_held)
                {
                    if (XRInputs.Grip(node) < 0.55f || d > Near * Near) continue;
                    _held = true; _left = left; _was = true;
                    _grab = p - _mouse.localPosition;
                    XRInputs.Buzz(node, 0.3f, 0.04f);
                }
                XRInputs.Lend(node);
                Vector3 m = p - _grab - PadAt;
                Move(Mathf.RoundToInt((0.5f - m.x / (2f * Reach)) * _w), Mathf.RoundToInt((m.z / (2f * Deep) + 0.5f) * H));
                bool down = XRInputs.Trigger(node) > 0.5f;
                if (down && !_was) { XRInputs.Buzz(node, 0.25f, 0.02f); Click(); }
                _was = down;
                return;
            }
        }

        void Move(int x, int y)
        {
            x = Mathf.Clamp(x, 0, _w - 1); y = Mathf.Clamp(y, 0, H - 1);
            if (x == _x && y == _y) return;
            _x = x; _y = y; _dirty = true;
        }

        /// <summary>For the automatic playtest: 'x y' clicks there on the nearest one.</summary>
        public static void Dev(string what)
        {
            HomePc best = null;
            foreach (var p in All) if (p != null && (best == null || (p.transform.position - G.Player.HeadPosition).sqrMagnitude < (best.transform.position - G.Player.HeadPosition).sqrMagnitude)) best = p;
            var w = what.Split(' ');
            int x, y;
            if (best == null || w.Length < 2 || !int.TryParse(w[0], out x) || !int.TryParse(w[1], out y)) return;
            best.Move(x, y);
            best._bootsAt = 0f;
            best.Click();
        }
        /// <summary>For the automatic playtest: the nearest one's mouse, its cursor and what's open.</summary>
        public static string State
        {
            get
            {
                foreach (var p in All) if (p != null && (p.transform.position - G.Player.HeadPosition).sqrMagnitude < 9f) { Vector3 m = p._mouse.position; return m.x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " " + m.y.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " " + m.z.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " " + p._x + " " + p._y + " " + (p._held ? 1 : 0) + " " + p._open + " " + p._kind; }
                return "";
            }
        }

        // ---------------------------------------------------------------- the programs

        // Icons down the left side, as wide as their names.
        static readonly string[] Names = { "colour.exe", "mission-replay.exe", "cs2.exe", "bin" };
        static readonly int[] IconY = { 8, 62, 116, 170 };
        const int IconX = 6, IconW = 112, IconH = 48;
        // The window: where it is and how big.
        const int WinW = 204, WinH = 176;
        int WinX => (_w - WinW) / 2 + 48;
        const int WinY = 24, Rows = 8;

        bool In(int x, int y, int w, int h) => _x >= x && _y >= y && _x < x + w && _y < y + h;

        void Click()
        {
            _dirty = true; _touched = true;
            Sfx.Play(Sfx.Click, _mouse.position, 0.5f);
            if (_open != Open.Nothing)
            {
                int x = WinX, y = WinY;
                if (In(x + WinW - 16, y + 2, 14, 13)) { _open = Open.Nothing; Last = "closed"; return; }
                if (In(x, y, WinW, _open == Open.Broken ? 80 : WinH)) { Inside(x, y + 16); return; }
            }
            for (int i = 0; i < Names.Length; i++)
                if (In(IconX, IconY[i], IconW, IconH))
                {
                    _open = (Open)(i + 1); _page = 0; Last = Names[i];
                    if (_open == Open.Broken) { _wait = 0.9f; Sfx.Play(Sfx.Key, transform.position, 0.6f); }
                    return;
                }
        }

        void Inside(int x, int y)
        {
            if (_open == Open.Broken) { if (_wait <= 0f && In(x + 76, y + 42, 52, 16)) { _open = Open.Nothing; Last = "closed"; } return; }
            if (_open == Open.Colour)
            {
                for (int c = 0; c < 3; c++)
                    for (int i = 0; i < 10; i++)
                        if (In(x + 30 + i * 16, y + 20 + c * 28, 16, 20)) { Save.Profile.SetColorLevel(c, i + 1); Last = "colour " + c + " " + (i + 1); return; }
                return;
            }
            if (_open != Open.Replay) return;
            if (TaleView.Now == null) return;
            if (TaleView.Now.Playing) { if (In(x + 52, y + 80, 100, 18)) { Ask(0); _open = Open.Nothing; } return; }
            int done = Done;
            if (In(x + 8, y + 138, 40, 16) && _page > 0) { _page--; return; }
            if (In(x + WinW - 48, y + 138, 40, 16) && (_page + 1) * Rows < done) { _page++; return; }
            for (int i = 0; i < Rows; i++)
            {
                int n = _page * Rows + i + 1;
                if (n <= done && In(x + 6, y + 6 + i * 16, WinW - 12, 15)) { Ask(n); _open = Open.Nothing; return; }
            }
        }

        static int Done => Mathf.Clamp(Save.Data.Tale, 0, Tale.Gold);

        /// <summary>0 = stop the one that's running.</summary>
        void Ask(int mission)
        {
            Last = "replay " + mission;
            G.Do(new NetAct { Kind = ActKind.Deal, A = IslandMode.Replay, B = mission });
        }

        // ---------------------------------------------------------------- drawing

        static Color32[] _wall, _wide, _shot;
        static void Load()
        {
            if (_wall != null) return;
            var raw = Resources.Load<TextAsset>("Desktop");
            byte[] b = raw != null ? raw.bytes : new byte[0];
            int at = 0;
            _wall = Read(b, ref at, Crt.W * H); _wide = Read(b, ref at, 520 * H); _shot = Read(b, ref at, 900);
        }
        static Color32[] Read(byte[] b, ref int at, int many)
        {
            var c = new Color32[many];
            if (b.Length >= at + 192 + many) for (int i = 0; i < many; i++) { int k = at + b[at + 192 + i] * 3; c[i] = new Color32(b[k], b[k + 1], b[k + 2], 255); }
            at += 192 + many;
            return c;
        }

        static readonly Color32 Shade = new Color32(18, 18, 22, 255), Line = new Color32(70, 72, 82, 255), Face = new Color32(38, 40, 48, 255), Soft = new Color32(170, 174, 186, 255), Hot = new Color32(255, 176, 40, 255),
            Red = new Color32(214, 52, 44, 255), Green = new Color32(70, 200, 96, 255), Blue = new Color32(72, 128, 240, 255);

        static readonly string[] Brush =
        {
            "...............rr...", "..............rrrr..", ".............rrwrr..", "............rrwrr...", "...........rrwrr....", "..........rrrrr.....", ".........rrrrr......", "........sssrr.......", ".......sssss........", "......kssss.........",
            ".....kkkss..........", "....bbkkk...........", "...bbbbkk...........", "..bbgbbbk...........", ".bbggbbb............", ".bggybbb............", "bbgyybb.............", "bbyyybb.............", "bbbbbb..............", ".bbbb...............",
        };
        static readonly Dictionary<char, Color32> BrushInk = new Dictionary<char, Color32>
        {
            { 'r', new Color32(200, 40, 40, 255) }, { 'w', new Color32(255, 150, 140, 255) }, { 's', new Color32(210, 214, 222, 255) }, { 'k', new Color32(60, 44, 34, 255) },
            { 'b', new Color32(70, 130, 255, 255) }, { 'g', new Color32(80, 220, 120, 255) }, { 'y', new Color32(255, 214, 60, 255) },
        };

        static readonly string[] Arrow = { "k..........", "kk.........", "kwk........", "kwwk.......", "kwwwk......", "kwwwwk.....", "kwwwwwk....", "kwwwwwwk...", "kwwwwwwwk..", "kwwwwwwwwk.", "kwwwwwkkkkk", "kwwkwwk....", "kwk.kwwk...", "kk..kwwk...", "k....kwwk..", ".....kwwk..", "......kk..." };
        static readonly Dictionary<char, Color32> ArrowInk = new Dictionary<char, Color32> { { 'k', new Color32(0, 0, 0, 255) }, { 'w', new Color32(255, 255, 255, 255) } };

        void Middle(int x, int w, int y, string s, Color32 c, bool bold = false) => _crt.Text(x + (w - Crt.Wide(s)) / 2, y, s, c, 1, bold);

        void Draw()
        {
            Load();
            float up = _bootsAt < 0f ? -1f : Time.time - _bootsAt;
            if (up < 2f)
            {
                _crt.Fill(0, 0, _w, H, Crt.Black);
                if (up >= 0f)
                {
                    Middle(0, _w, 96, "starting", Soft);
                    _crt.Fill(_w / 2 - 50, 116, 100, 6, Face); _crt.Fill(_w / 2 - 50, 116, Mathf.RoundToInt(Mathf.Clamp01(up / 1.8f) * 100f), 6, _kind == Kind.Dirty ? Green : Hot);
                }
                _crt.Show();
                return;
            }
            var wall = _w == Crt.W ? _wall : _wide;
            for (int y = 0; y < H; y++) for (int x = 0; x < _w; x++) _crt.Dot(x, y, wall[y * _w + x]);
            for (int i = 0; i < Names.Length; i++) IconAt(i);
            _crt.Fill(0, H - Bar, _w, Bar, Shade); _crt.Fill(0, H - Bar, _w, 1, Line);
            _crt.Fill(4, H - Bar + 4, 9, 9, Hot); _crt.Text(18, H - Bar + 5, _open == Open.Nothing ? "" : Names[(int)_open - 1], Crt.White);
            string clock = System.DateTime.Now.ToString("HH:mm"); _crt.Text(_w - Crt.Wide(clock) - 5, H - Bar + 5, clock, Soft);
            switch (_open)
            {
                case Open.Colour: Colour(); break;
                case Open.Replay: Replay(); break;
                case Open.Broken: Broken(); break;
                case Open.Bin: Bin(); break;
            }
            // Until you've used it once it says how.
            if (!_touched) { string how = "HOLD THE MOUSE  -  TRIGGER = CLICK"; int hw = Crt.Wide(how) + 12; _crt.Fill(_w - hw - 6, H - Bar - 18, hw, 13, Shade); _crt.Text(_w - hw, H - Bar - 15, how, Hot); }
            _crt.Icon(_x, _y, Arrow, ArrowInk);
            _crt.Show();
        }

        void IconAt(int i)
        {
            int x = IconX, y = IconY[i], px = x + (IconW - 30) / 2;
            bool over = In(x, y, IconW, IconH);
            int nameW = Crt.Wide(Names[i]);
            if (over) { _crt.Fill(x + (IconW - nameW) / 2 - 3, y - 2, nameW + 6, IconH - 1, Line); }
            switch (i)
            {
                case 0: _crt.Fill(px, y, 30, 30, Crt.White); _crt.Icon(px + 5, y + 5, Brush, BrushInk); break;
                case 1:
                    _crt.Fill(px, y, 30, 30, new Color32(96, 40, 160, 255));
                    for (int k = 0; k < 15; k++) { int h = 15 - k; _crt.Fill(px + 9 + k, y + 15 - h * 2 / 3, 1, h * 4 / 3 + 1, Crt.White); }
                    break;
                case 2: for (int v = 0; v < 30; v++) for (int u = 0; u < 30; u++) _crt.Dot(px + u, y + v, _shot[v * 30 + u]); break;
                default:
                    _crt.Fill(px + 6, y + 4, 18, 2, Soft); _crt.Fill(px + 12, y + 1, 6, 3, Soft);
                    _crt.Fill(px + 8, y + 8, 14, 20, Soft); for (int k = 0; k < 3; k++) _crt.Fill(px + 10 + k * 4, y + 10, 2, 16, Face);
                    break;
            }
            int nx = x + (IconW - nameW) / 2;
            _crt.Text(nx + 1, y + 36, Names[i], Crt.Black); _crt.Text(nx, y + 35, Names[i], Crt.White);
        }

        void Window(string title, int high)
        {
            int x = WinX, y = WinY;
            _crt.Fill(x + 3, y + 3, WinW, high, Crt.Black);
            _crt.Fill(x, y, WinW, high, Line); _crt.Fill(x + 1, y + 16, WinW - 2, high - 17, Face); _crt.Fill(x + 1, y + 1, WinW - 2, 14, Shade);
            _crt.Text(x + 6, y + 5, title, Crt.White, 1, true);
            _crt.Fill(x + WinW - 16, y + 2, 14, 12, In(x + WinW - 16, y + 2, 14, 13) ? Hot : Red); _crt.Text(x + WinW - 11, y + 5, "x", Crt.White, 1, true);
        }

        void Button(int x, int y, int w, int h, string text)
        {
            bool over = In(x, y, w, h);
            _crt.Fill(x, y, w, h, over ? Hot : Line);
            Middle(x, w, y + (h - 7) / 2, text, over ? Crt.Black : Crt.White, true);
        }

        void Colour()
        {
            Window("colour.exe", WinH);
            int x = WinX, y = WinY + 16;
            var ink = new[] { Red, Green, Blue };
            for (int c = 0; c < 3; c++)
            {
                int now = Save.Profile.ColorLevel(c), by = y + 20 + c * 28;
                _crt.Text(x + 12, by + 6, "RGB".Substring(c, 1), ink[c], 1, true);
                for (int i = 0; i < 10; i++)
                {
                    int bx = x + 30 + i * 16;
                    if (i + 1 == now) _crt.Fill(bx - 1, by - 2, 16, 22, Crt.White);
                    _crt.Fill(bx, by - 1, 14, 20, Color32.Lerp(Crt.Black, ink[c], 0.12f + i / 9f * 0.88f));
                    if (In(bx, by, 16, 20)) _crt.Fill(bx + 5, by + 7, 4, 4, Crt.White);
                }
            }
            Color32 you = Save.PlayerColor;
            _crt.Fill(x + 30, y + 110, 160, 34, Line); _crt.Fill(x + 32, y + 112, 156, 30, you);
        }

        void Replay()
        {
            Window("mission-replay.exe", WinH);
            int x = WinX, y = WinY + 16, done = Done;
            if (TaleView.Now == null) { Middle(x, WinW, y + 60, "Only in the open world", Soft); return; }
            if (TaleView.Now.Playing)
            {
                Middle(x, WinW, y + 44, "One's running already:", Soft);
                Middle(x, WinW, y + 58, TaleView.Now.Title, Crt.White, true);
                if (TaleView.Now.Again) Button(x + 52, y + 80, 100, 18, "STOP IT");
                return;
            }
            if (done == 0) { Middle(x, WinW, y + 60, "Nothing here yet", Soft); return; }
            for (int i = 0; i < Rows; i++)
            {
                int n = _page * Rows + i + 1, by = y + 6 + i * 16;
                if (n > done) break;
                bool over = In(x + 6, by, WinW - 12, 15);
                if (over) _crt.Fill(x + 6, by, WinW - 12, 15, Hot);
                _crt.Text(x + 12, by + 4, n.ToString(), over ? Crt.Black : Hot, 1, true);
                _crt.Text(x + 30, by + 4, Tale.Get(n).Name, over ? Crt.Black : Crt.White);
            }
            if (_page > 0) Button(x + 8, y + 138, 40, 16, "<");
            if ((_page + 1) * Rows < done) Button(x + WinW - 48, y + 138, 40, 16, ">");
            Middle(x, WinW, y + 142, _page + 1 + "/" + ((done - 1) / Rows + 1), Soft);
        }

        void Broken()
        {
            Window("cs2.exe", 80);
            int x = WinX, y = WinY + 16;
            if (_wait > 0f) { Middle(x, WinW, y + 26, "Opening...", Soft); return; }
            for (int k = 0; k < 18; k++) _crt.Fill(x + 21 - k / 2, y + 10 + k, k + 1, 1, Hot);
            _crt.Fill(x + 20, y + 16, 2, 6, Crt.Black); _crt.Fill(x + 20, y + 24, 2, 2, Crt.Black);
            _crt.Text(x + 40, y + 12, "Can't open cs2.exe.", Crt.White, 1, true); _crt.Text(x + 40, y + 24, "The file is corrupted.", Crt.White);
            Button(x + 76, y + 42, 52, 16, "OK");
        }

        void Bin()
        {
            Window("bin", WinH);
            int x = WinX, y = WinY + 16;
            string[] what = { "legs.zip", "tail.zip", "homework.doc", "honour-system.dll", "singing-contest.mp4" }, size = { "2 legs", "1 tail", "0 kB", "0 kB", "9 GB" };
            for (int i = 0; i < what.Length; i++)
            {
                _crt.Fill(x + 12, y + 14 + i * 22, 9, 12, Soft); _crt.Fill(x + 14, y + 17 + i * 22, 5, 1, Face); _crt.Fill(x + 14, y + 20 + i * 22, 5, 1, Face);
                _crt.Text(x + 28, y + 17 + i * 22, what[i], Crt.White); _crt.Text(x + WinW - 10 - Crt.Wide(size[i]), y + 17 + i * 22, size[i], Soft);
            }
        }
    }
}
