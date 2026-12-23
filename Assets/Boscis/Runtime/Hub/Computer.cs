using System;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The computer in the lab: an off-white box from around 2000 with a fat monitor and a real keyboard, and nothing else to press.
    /// On the screen: your colour (how much red, green and blue, 1 to 10; the monkey on the desk shows it), your name, and the room code.
    /// Up and down choose, left and right change, letters type, ENTER saves or joins. The arrows on the number pad work too.
    /// </summary>
    public class Computer : MonoBehaviour
    {
        enum Line { Red, Green, Blue, Name, Code, Anyone, Leave }
        Line _line = Line.Code;
        string _roomText = "", _nameText = "", _note = "";
        Crt _crt;
        Keyboard _keys;
        Transform _doll;
        Renderer _numLight, _disk;
        Color _dollColor;
        bool _numbers;                 // num lock: off = the number pad is arrows
        float _refresh, _idle = 100f, _busy, _boot = -1f, _noteFor;
        string _drawn = "";
        static bool _booted;
        static Game G => Game.Instance;

        const float Desk = 0.54f, Big = 0.8f, Box = 0.68f, Loud = 0.82f; // how big the monitor and the keyboard are, the case, the speakers
        static readonly Vector3 DeskSize = new Vector3(0.66f, Desk / 0.56f, 0.72f);
        static readonly Vector3 MonitorAt = new Vector3(0.08f, Desk, 0.02f), TowerAt = new Vector3(-0.86f, Desk, 0f), KeysAt = new Vector3(0.08f, Desk + 0.046f, 0.31f), DollAt = new Vector3(0.93f, Desk, 0.08f);

        public static Computer Build(Pose spot, Transform parent)
        {
            var go = new GameObject("Computer");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(spot.position, spot.rotation);
            var t = go.transform;
            var c = go.AddComponent<Computer>();
            c._nameText = Save.Data.Name;
            Put(t, "OldDesk", Vector3.zero, Quaternion.identity, 1f).localScale = DeskSize;
            foreach (var b in new[] { new[] { new Vector3(0, 0.51f, 0), new Vector3(3.5f, 0.1f, 1.5f) }, new[] { new Vector3(-1.34f, 0.27f, 0), new Vector3(0.66f, 0.46f, 1.3f) },
                                      new[] { new Vector3(1.66f, 0.27f, 0), new Vector3(0.06f, 0.5f, 1.36f) }, new[] { new Vector3(0, 0.33f, -0.6f), new Vector3(3.3f, 0.36f, 0.05f) } })
                Block(t, Vector3.Scale(b[0], DeskSize), Vector3.Scale(b[1], DeskSize));
            Put(t, "OldMonitor", MonitorAt, Quaternion.identity, Big);
            Block(t, MonitorAt + new Vector3(0, 0.565f, -0.055f) * Big, new Vector3(1.06f, 0.9f, 0.21f) * Big);
            Block(t, MonitorAt + new Vector3(0, 0.555f, -0.48f) * Big, new Vector3(0.80f, 0.68f, 0.68f) * Big);
            Block(t, MonitorAt + new Vector3(0, 0.05f, 0) * Big, new Vector3(0.44f, 0.1f, 0.44f) * Big);
            Put(t, "OldTower", TowerAt, Quaternion.identity, Box);
            Block(t, TowerAt + new Vector3(0, 0.53f, 0.0f) * Box, new Vector3(0.425f, 1.03f, 0.86f) * Box);
            foreach (int s in new[] { -1, 1 })
            {
                var at = MonitorAt + new Vector3(s * 0.55f, 0, 0.02f);
                Put(t, "OldSpeaker", at, Quaternion.Euler(0, -s * 12f, 0), Loud);
                Block(t, at + new Vector3(0, 0.185f, 0) * Loud, new Vector3(0.156f, 0.356f, 0.17f) * Loud);
            }
            var tilt = Quaternion.Euler(9f, 0, 0);
            Put(t, "OldKeyboard", KeysAt, tilt, Big);
            // Lower than it looks: a hand stops when its palm lies on something, and the fingers have to get to the keys before that.
            Block(t, KeysAt + tilt * new Vector3(0, -0.055f, 0), new Vector3(0.95f, 0.05f, 0.33f), tilt);
            c._keys = Keyboard.Create(t, KeysAt, tilt * Quaternion.LookRotation(Vector3.up, Vector3.back), Big);
            c._keys.Pressed += c.Key;
            c._crt = Crt.Create(t, MonitorAt + new Vector3(0, 0.60f, -0.004f) * Big, new Vector2(0.905f, 0.685f) * Big);
            c._numLight = Light(t, KeysAt + tilt * (new Vector3(-0.44f, 0.006f, -0.142f) * Big), "NeonGreen");
            c._disk = Light(t, TowerAt + new Vector3(0.105f, 0.385f, 0.436f) * Box, "NeonOrange");
            // You, in the colour you picked, on a little turntable.
            Make.Shape(PrimitiveType.Cylinder, t, "Turntable", DollAt + Vector3.up * 0.015f, new Vector3(0.3f, 0.015f, 0.3f), "BeigeDark");
            Make.Shape(PrimitiveType.Cylinder, t, "TurntableLight", DollAt + Vector3.up * 0.034f, new Vector3(0.26f, 0.005f, 0.26f), "Glow");
            c._doll = new GameObject("Doll").transform;
            c._doll.SetParent(t, false);
            c._doll.localPosition = DollAt + Vector3.up * 0.22f;
            c.Draw();
            c.Doll();
            return c;
        }

        static Transform Put(Transform t, string model, Vector3 at, Quaternion turn, float scale)
        {
            var holder = new GameObject(model).transform; // models have a turn of their own
            holder.SetParent(t, false);
            holder.localPosition = at;
            holder.localRotation = turn;
            holder.localScale = Vector3.one * scale;
            Make.Model(model, holder);
            return holder;
        }

        static void Block(Transform t, Vector3 at, Vector3 size) => Block(t, at, size, Quaternion.identity);
        static void Block(Transform t, Vector3 at, Vector3 size, Quaternion turn)
        {
            var go = new GameObject("Solid") { layer = Layers.World };
            go.transform.SetParent(t, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turn;
            go.AddComponent<BoxCollider>().size = size;
        }

        static Renderer Light(Transform t, Vector3 at, string mat) => Make.Shape(PrimitiveType.Cube, t, "Light", at, new Vector3(0.012f, 0.006f, 0.008f), mat).GetComponent<Renderer>();

        void Doll()
        {
            var col = Save.PlayerColor;
            if (_doll.childCount > 0 && col == _dollColor) return;
            _dollColor = col;
            foreach (Transform old in _doll) Destroy(old.gameObject);
            var m = Looks.Monkey(col, 0.36f, Save.Data.Hat, Save.Data.Face, Save.Data.Jacket);
            if (m != null) { m.transform.SetParent(_doll, false); Layers.SetRecursive(m, Layers.Actor); }
        }

        // ------------------------------------------------------------ keys

        void Key(string key)
        {
            _busy = 0.5f;
            _boot = -1f;
            _booted = true;
            if (_idle > Sleepy) { _idle = 0f; Draw(); if (key.Length != 1) return; } // the first key wakes it up
            _idle = 0f;
            if (key == "Num") { _numbers = !_numbers; return; }
            if (key.Length == 2 && key[0] == 'N' && char.IsDigit(key[1]))
            {
                if (_numbers) key = key.Substring(1);
                else key = key == "N8" ? "Up" : key == "N2" ? "Down" : key == "N4" ? "Left" : key == "N6" ? "Right" : "";
            }
            switch (key)
            {
                case "Up": Move(-1); break;
                case "Down": case "Tab": Move(1); break;
                case "Left": Change(-1); break;
                case "Right": Change(1); break;
                case "Back": case "Del": Erase(); break;
                case "Enter": case "NEnter": Enter(); break;
                case "Esc": if (_line == Line.Name) _nameText = ""; else if (_line == Line.Code) _roomText = ""; break;
                case "Space": if (_line == Line.Name && _nameText.Length > 0 && _nameText.Length < Names.MaxLength) _nameText += " "; break;
                default: if (key.Length == 1) Type(key[0]); break;
            }
            Draw();
        }

        void Move(int by)
        {
            if (_line == Line.Name) SaveName();
            _line = (Line)(((int)_line + by + 7) % 7);
        }

        void Change(int by)
        {
            if (_line <= Line.Blue) { SetColor(Save.Profile.ColorLevel((int)_line) + by); return; }
            // The two buttons are next to each other.
            if (_line == Line.Anyone) _line = Line.Leave; else if (_line == Line.Leave) _line = Line.Anyone; else Ding();
        }

        void SetColor(int level)
        {
            int c = (int)_line, was = Save.Profile.ColorLevel(c);
            level = Mathf.Clamp(level, 1, 10);
            if (level == was) { Ding(); return; }
            Save.Profile.SetColorLevel(c, level);
            Doll();
        }

        void Type(char ch)
        {
            if (_line <= Line.Blue && char.IsDigit(ch)) { SetColor(ch == '0' ? 10 : ch - '0'); return; }
            if (_line == Line.Name && _nameText.Length < Names.MaxLength) _nameText += ch;
            else if (_line == Line.Code && _roomText.Length < RoomCodes.MaxLength) _roomText += ch;
            else { Ding(); if (_line != Line.Name && _line != Line.Code) Note("Go to NAME or ROOM CODE with the arrows"); }
        }

        void Erase()
        {
            if (_line == Line.Name && _nameText.Length > 0) _nameText = _nameText.Substring(0, _nameText.Length - 1);
            else if (_line == Line.Code && _roomText.Length > 0) _roomText = _roomText.Substring(0, _roomText.Length - 1);
            else Ding();
        }

        void SaveName()
        {
            if (_nameText == Save.Data.Name) return;
            Save.Profile.SetName(_nameText);
            _nameText = Save.Data.Name;
            Note("Your name is " + _nameText);
            Sfx.Play(Sfx.Coin, _crt.transform.position, 0.5f);
        }

        void Enter()
        {
            switch (_line)
            {
                case Line.Name: SaveName(); break;
                case Line.Code:
                    var code = RoomCodes.Normalize(_roomText);
                    if (code == null) { Ding(); Note("Type a code first"); } else G.Net.Join(code);
                    break;
                case Line.Anyone: G.Net.JoinPublic(); break;
                case Line.Leave: if (G.Net.InRoom) G.Net.Leave(); else Ding(); break;
                default: Move(1); break;
            }
        }

        void Ding() => Sfx.Play(Sfx.Bell, _crt.transform.position, 0.18f);
        void Note(string text) { _note = text; _noteFor = 3f; }

        // ------------------------------------------------------------ the screen

        const float Sleepy = 45f; // seconds without a key until the bananas come
        static readonly string[] Face = { "...ffffff...", "..ffffffff..", ".ffssffssff.", ".fswksskwsf.", "ffssssssssff", "ffsssnnsssff", ".fssnnnnssf.", ".fssnnnnssf.", "..fssnnssf..", "..fssmmssf..", "...ffssff...", "....ffff...." };
        static readonly string[] Banana = { ".........b..", ".........yb.", ".........yy.", "........yyy.", ".......yyyo.", "......yyyyo.", ".....yyyyo..", "b..yyyyyoo..", "byyyyyyoo...", ".yyyyyoo....", "..oooo......" };
        static readonly Dictionary<char, Color32> Fruit = new Dictionary<char, Color32> { { 'y', new Color32(255, 222, 60, 255) }, { 'o', new Color32(214, 158, 30, 255) }, { 'b', new Color32(96, 62, 24, 255) } };
        static readonly Color32[] Bars = { new Color32(226, 40, 40, 255), new Color32(30, 170, 60, 255), new Color32(50, 90, 235, 255) };

        void Label(int y, Line line, string text)
        {
            bool here = _line == line;
            if (here) { _crt.Fill(12, y - 3, 62, 13, Crt.Navy); }
            _crt.Text(16, y, text, here ? Crt.White : Crt.Black);
        }

        void Field(int y, Line line, string text, bool caret)
        {
            bool here = _line == line;
            _crt.Block(78, y - 9, 224, 26, false, Crt.White);
            _crt.Text(83, y - 6, text, Crt.Black, 3);
            if (here && caret) _crt.Fill(84 + text.Length * 18, y - 6, 3, 20, Crt.Black);
            if (here) Ring(76, y - 11, 228, 30);
        }

        /// <summary>The dotted line round the thing you're on.</summary>
        void Ring(int x, int y, int w, int h)
        {
            for (int i = 0; i < w; i += 2) { _crt.Dot(x + i, y, Crt.Navy); _crt.Dot(x + i, y + h - 1, Crt.Navy); }
            for (int i = 0; i < h; i += 2) { _crt.Dot(x, y + i, Crt.Navy); _crt.Dot(x + w - 1, y + i, Crt.Navy); }
        }

        void Button(int x, int y, int w, Line line, string text, bool can)
        {
            bool here = _line == line;
            _crt.Block(x, y, w, 20, true, here ? Crt.Navy : Crt.Grey);
            _crt.Text(x + (w - Crt.Wide(text)) / 2, y + 7, text, here ? Crt.White : can ? Crt.Black : Crt.Dark);
        }

        void Draw()
        {
            bool caret = Time.time % 1f < 0.55f;
            string status = _noteFor > 0f ? _note : G != null && G.Net != null ? G.Net.Status : "", clock = DateTime.Now.ToString("HH:mm");
            _crt.Fill(0, 0, Crt.W, Crt.H, Crt.Teal);
            // The window.
            _crt.Block(4, 4, 311, 212, true, Crt.Grey);
            _crt.Fade(7, 7, 305, 14, Crt.Navy, Crt.Sky);
            _crt.Icon(10, 8, Banana, Fruit);
            _crt.Text(26, 10, "My Boscis", Crt.White, 1, true);
            for (int i = 0; i < 3; i++) { _crt.Block(272 + i * 13, 9, 11, 9, true, Crt.Grey); }
            _crt.Fill(275, 15, 5, 1, Crt.Black); _crt.Fill(287, 11, 6, 1, Crt.Black); _crt.Fill(287, 11, 1, 5, Crt.Black); _crt.Fill(292, 11, 1, 5, Crt.Black); _crt.Fill(287, 15, 6, 1, Crt.Black);
            for (int i = 0; i < 5; i++) { _crt.Dot(301 + i, 11 + i, Crt.Black); _crt.Dot(305 - i, 11 + i, Crt.Black); }
            // Your colour.
            var p = Save.Profile;
            string[] names = { "RED", "GREEN", "BLUE" };
            for (int c = 0; c < 3; c++)
            {
                int y = 32 + c * 17, level = p.ColorLevel(c);
                Label(y, (Line)c, names[c]);
                _crt.Block(78, y - 4, 153, 14, false, Crt.White);
                for (int i = 0; i < level; i++) _crt.Fill(81 + i * 15, y - 1, 13, 8, Bars[c]);
                _crt.Text(236, y, level.ToString(), Crt.Black, 1, true);
                if ((int)_line == c) Ring(76, y - 6, 157, 18);
            }
            Color mine = Save.PlayerColor;
            _crt.Block(256, 27, 46, 46, false, new Color32(190, 214, 236, 255));
            _crt.Icon(261, 32, Face, new Dictionary<char, Color32> { { 'f', mine }, { 's', new Color32(236, 190, 150, 255) }, { 'n', new Color32(222, 130, 110, 255) }, { 'k', Crt.Black }, { 'w', Crt.White }, { 'm', new Color32(120, 50, 40, 255) } }, 3);
            // Your name and the code.
            Label(96, Line.Name, "NAME");
            Field(94, Line.Name, _nameText, caret);
            Label(128, Line.Code, "ROOM CODE");
            Field(126, Line.Code, _roomText, caret);
            Button(12, 152, 142, Line.Anyone, "PLAY WITH ANYONE", true);
            Button(162, 152, 142, Line.Leave, "LEAVE ROOM", G != null && G.Net != null && G.Net.InRoom);
            // What's going on.
            _crt.Block(12, 180, 292, 30, false, Crt.White);
            int row = 0;
            foreach (var s in Wrap(status, 47)) if (row < 2) _crt.Text(18, 185 + row++ * 12, s, Crt.Black);
            // The bar at the bottom.
            _crt.Block(0, 220, 320, 20, true, Crt.Grey);
            _crt.Block(3, 222, 52, 15, true, Crt.Grey);
            _crt.Icon(6, 224, Banana, Fruit);
            _crt.Text(20, 226, "Start", Crt.Black, 1, true);
            string help = _line <= Line.Blue ? "< > more or less   ^ v next" : _line == Line.Name ? "type it, ENTER saves" : _line == Line.Code ? "type it, ENTER joins" : "ENTER to press it";
            _crt.Text(66, 226, help, Crt.Navy);
            _crt.Block(276, 222, 41, 15, false, Crt.Grey);
            _crt.Text(282, 226, clock, Crt.Black);
            _crt.Show();
        }

        static IEnumerable<string> Wrap(string text, int most) => SidePanel.Wrap(text, most).Split('\n');

        // Nobody's here: bananas fly through space.
        void Bananas()
        {
            _crt.Fill(0, 0, Crt.W, Crt.H, new Color32(4, 5, 14, 255));
            float t = Time.time;
            for (int i = 0; i < 60; i++)
            {
                float z = 1f - Mathf.Repeat(i * 0.137f + t * 0.12f, 1f), a = i * 2.4f;
                byte g = (byte)(230 * (1f - z));
                int big = z < 0.35f ? 2 : 1;
                _crt.Fill(160 + (int)(Mathf.Cos(a) * (12 + i % 7 * 5) / Mathf.Max(0.12f, z)), 120 + (int)(Mathf.Sin(a) * (12 + i % 5 * 6) / Mathf.Max(0.12f, z)), big, big, new Color32(g, g, g, 255));
            }
            for (int i = 0; i < 5; i++)
            {
                float z = 1f - Mathf.Repeat(i * 0.2f + t * 0.1f, 1f), a = i * 2.1f + Mathf.Floor(i * 0.2f + t * 0.1f) * 1.3f;
                int big = Mathf.Clamp((int)(0.9f / Mathf.Max(0.12f, z)), 1, 6);
                _crt.Icon(160 + (int)(Mathf.Cos(a) * 26f / Mathf.Max(0.12f, z)) - 6 * big, 120 + (int)(Mathf.Sin(a) * 20f / Mathf.Max(0.12f, z)) - 5 * big, Banana, Fruit, big);
            }
            // The name bounces off the edges.
            int w = Crt.Wide("BOSCIS", 5), x = (int)Mathf.PingPong(t * 31f, Crt.W - w), y = (int)Mathf.PingPong(t * 23f, Crt.H - 35);
            _crt.Text(x + 2, y + 2, "BOSCIS", new Color32(120, 60, 10, 255), 5);
            _crt.Text(x, y, "BOSCIS", new Color32(255, 190, 60, 255), 5);
            _crt.Show();
        }

        static readonly string[] Lines = { "BOSCIS BIOS v2.00  (C) 2000 Larp Industries", "", "Monkey ............ found", "Memory test ....... 640 bananas OK", "Legs .............. not found", "Keyboard .......... found", "Mouse ............. eaten", "", "Starting Boscis 98..." };
        void Boot()
        {
            _crt.Fill(0, 0, Crt.W, Crt.H, Crt.Black);
            int letters = (int)(_boot * 150f);
            for (int i = 0; i < Lines.Length && letters > 0; i++)
            {
                _crt.Text(8, 10 + i * 13, Lines[i].Substring(0, Mathf.Min(letters, Lines[i].Length)), new Color32(200, 205, 200, 255));
                letters -= Lines[i].Length + 6;
            }
            _crt.Icon(262, 28, Banana, Fruit, 4);
            _crt.Show();
        }

        void Update()
        {
            _doll.Rotate(0, 40f * Time.deltaTime, 0, Space.Self);
            _numLight.enabled = _numbers;
            _busy -= Time.deltaTime;
            _noteFor -= Time.deltaTime;
            _disk.enabled = _busy > 0f ? Time.time * 17f % 1f < 0.5f : Time.time % 4f < 0.12f;
            float far = G != null && G.Player != null ? Vector3.Distance(G.Player.HeadPosition, _keys.transform.position) : 99f;
            if (far > 3.2f) _idle += Time.deltaTime;
            else if (_idle > Sleepy) { _idle = 0f; _refresh = 0f; if (!_booted) { _booted = true; _boot = 0f; _busy = 2.4f; Sfx.Play(Sfx.Power, _crt.transform.position, 0.2f); } }
            _refresh -= Time.deltaTime;
            if (_refresh > 0f || far > 22f || !_crt.Seen) return;
            if (_boot >= 0f)
            {
                _boot += Mathf.Max(0.05f, Time.deltaTime);
                _refresh = 0.05f;
                if (_boot < 2.2f) { Boot(); return; }
                _boot = -1f;
            }
            if (_idle > Sleepy) { _refresh = far < 9f ? 0.06f : 0.15f; Bananas(); return; }
            _refresh = 0.28f;
            Draw();
            Doll();
        }
    }
}
