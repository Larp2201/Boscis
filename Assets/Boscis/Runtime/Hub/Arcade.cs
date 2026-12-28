using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>A picture made of 120 by 84 dots that a game draws. (0,0) is the top left dot.</summary>
    public sealed class Dots
    {
        public const int W = 120, H = 84;
        readonly Color32[] _d = new Color32[W * H];
        public readonly Texture2D Picture = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Dots", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        public static readonly Color32 Black = new Color32(8, 8, 20, 255), White = new Color32(245, 245, 255, 255), Yellow = new Color32(255, 214, 50, 255), Red = new Color32(255, 70, 70, 255),
            Green = new Color32(90, 230, 120, 255), Blue = new Color32(80, 160, 255, 255), Pink = new Color32(255, 110, 200, 255), Brown = new Color32(176, 104, 52, 255), Skin = new Color32(244, 184, 130, 255), Grey = new Color32(110, 116, 140, 255), Orange = new Color32(255, 150, 50, 255);

        public void Clear(Color32 c) { for (int i = 0; i < _d.Length; i++) _d[i] = c; }
        public void Box(int x, int y, int w, int h, Color32 c)
        {
            for (int j = Mathf.Max(0, y); j < Mathf.Min(H, y + h); j++)
                for (int i = Mathf.Max(0, x); i < Mathf.Min(W, x + w); i++) _d[(H - 1 - j) * W + i] = c;
        }
        public void Disc(float cx, float cy, float r, Color32 c)
        {
            for (int j = Mathf.Max(0, (int)(cy - r)); j <= Mathf.Min(H - 1, (int)(cy + r)); j++)
                for (int i = Mathf.Max(0, (int)(cx - r)); i <= Mathf.Min(W - 1, (int)(cx + r)); i++)
                    if ((i - cx) * (i - cx) + (j - cy) * (j - cy) <= r * r) _d[(H - 1 - j) * W + i] = c;
        }

        static Color32 Ink(char k)
        {
            switch (k)
            {
                case 'b': return Brown; case 's': return Skin; case 'w': return White; case 'y': return Yellow; case 'r': return Red; case 'g': return Green;
                case 'u': return Blue; case 'p': return Pink; case 'o': return Orange; case 'x': return Grey; default: return Black;
            }
        }
        /// <summary>A little picture: a letter is a dot, a full stop is nothing.</summary>
        public void Draw(int x, int y, string[] rows, bool flip = false)
        {
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++)
                {
                    char k = rows[j][flip ? rows[j].Length - 1 - i : i];
                    if (k != '.') Box(x + i, y + j, 1, 1, Ink(k));
                }
        }

        // 3 by 5 dots each, five rows of three bits.
        const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!-'.?";
        static readonly string[] Shapes =
        {
            "25755", "65656", "34443", "65556", "74647", "74644", "34553", "55755", "72227", "11152", "55655", "44447", "57755", "65555", "25552", "65644", "25563", "65655", "34216", "72222", "55557", "55552", "55775", "55255", "55222", "71247",
            "75557", "26227", "71747", "71717", "55711", "74717", "74757", "71122", "75757", "75717", "22202", "00700", "22000", "00002", "71202"
        };
        public static int Wide(string s, int big = 1) => (s.Length * 4 - 1) * big;
        public void Text(int x, int y, string s, Color32 c, int big = 1)
        {
            foreach (char k in s)
            {
                int n = Letters.IndexOf(k);
                if (n >= 0)
                    for (int j = 0; j < 5; j++)
                        for (int i = 0; i < 3; i++)
                            if ((Shapes[n][j] - '0' & 4 >> i) != 0) Box(x + i * big, y + j * big, big, big, c);
                x += 4 * big;
            }
        }
        public void Middle(int y, string s, Color32 c, int big = 1) => Text((W - Wide(s, big)) / 2, y, s, c, big);
        public void Show() { Picture.SetPixels32(_d); Picture.Apply(false); }
    }

    /// <summary>A game for a cabinet. Thirty steps a second.</summary>
    public abstract class Cartridge
    {
        public Vector2 Stick;
        /// <summary>The button went down just now; it's down.</summary>
        public bool Fire, Held;
        public int Score, Age;
        public bool Over;
        public abstract string Name { get; }
        public abstract string Tip { get; }
        public abstract void Begin();
        public abstract void Step();
        public abstract void Draw(Dots d);
        /// <summary>What it sounds like right now: 0 = nothing.</summary>
        public float Beep;
        protected static int R(int n) => Random.Range(0, n);
        public static readonly string[] Monkey = { "..bbbb..", ".bssssb.", ".swsswsb", ".skssksb", "..sbbs..", "..sbbs..", "..bbbb..", ".bbssbb.", ".b.ss.b." };
        public static readonly string[] Banana = { "....x", "...yy", "..yy.", "yyy..", ".y..." };

        public static Cartridge Of(int kind)
        {
            switch (kind) { case 0: return new BananaRun(); case 1: return new MonsterRow(); case 2: return new LongNose(); case 5: return new Conga(); case 6: return new NightBus(); default: return new Eyeball(); }
        }
    }

    /// <summary>Run, jump over the crates, duck under the bats.</summary>
    public sealed class BananaRun : Cartridge
    {
        struct Thing { public float X; public int Y, Kind; }
        readonly List<Thing> _things = new List<Thing>();
        float _y, _v, _go, _next, _far;
        const int Ground = 70;
        public override string Name => "BANANA RUN";
        public override string Tip => "BUTTON JUMPS";
        public override void Begin() { _things.Clear(); _y = 0; _v = 0; _go = 1.5f; _next = 60; _far = 0; Score = 0; Over = false; }
        public override void Step()
        {
            bool down = _y <= 0f, duck = Stick.y < -0.5f && down;
            if (down && (Fire || Stick.y > 0.6f)) { _v = 3.7f; Beep = 1.5f; }
            if (!down || _v > 0f) { _y += _v; _v -= Held || Stick.y > 0.6f ? 0.24f : 0.42f; if (Stick.y < -0.5f) _v -= 0.4f; if (_y <= 0f) { _y = 0f; _v = 0f; } }
            _go = Mathf.Min(3.6f, _go + 0.0011f);
            _far += _go;
            _next -= _go;
            if (_next <= 0f)
            {
                int k = R(5);
                _next = 46 + R(46) + _go * 9f;
                if (k < 2) _things.Add(new Thing { X = 124, Y = Ground - 8, Kind = 0 });
                else if (k == 2) _things.Add(new Thing { X = 124, Y = Ground - 15, Kind = 1 });
                else for (int i = 0; i < 3; i++) _things.Add(new Thing { X = 124 + i * 9, Y = Ground - 22 - (i == 1 ? 4 : 0), Kind = 2 });
            }
            float top = Ground - _y - (duck ? 5f : 9f), foot = Ground - _y;
            for (int i = _things.Count - 1; i >= 0; i--)
            {
                var t = _things[i];
                t.X -= t.Kind == 1 ? _go * 1.25f : _go;
                _things[i] = t;
                int w = t.Kind == 2 ? 5 : 8, h = t.Kind == 0 ? 8 : 5;
                bool hit = t.X < 26 && t.X + w > 19 && t.Y < foot - 1 && t.Y + h > top + 1;
                if (hit && t.Kind == 2) { Score += 5; Beep = 2f; _things.RemoveAt(i); continue; }
                if (hit) { Over = true; Beep = 0.4f; return; }
                if (t.X < -10) _things.RemoveAt(i);
            }
            if (Age % 15 == 0) Score++;
        }
        public override void Draw(Dots d)
        {
            d.Clear(new Color32(70, 150, 220, 255));
            for (int i = 0; i < 5; i++) d.Disc(140 - Mathf.Repeat(_far * 0.2f + i * 34, 160), 62, 17, new Color32(60, 170, 120, 255));
            for (int i = 0; i < 4; i++) { int x = (int)(150 - Mathf.Repeat(_far * 0.5f + i * 47, 180)); d.Box(x, 36, 4, 34, Dots.Brown); d.Disc(x + 2, 34, 9, new Color32(40, 130, 60, 255)); }
            d.Box(0, Ground, Dots.W, 14, new Color32(120, 80, 45, 255)); d.Box(0, Ground, Dots.W, 2, Dots.Green);
            for (int i = 0; i < 10; i++) d.Box((int)(130 - Mathf.Repeat(_far + i * 14, 140)), Ground + 5 + i % 3 * 2, 3, 1, Dots.Black);
            bool duck = Stick.y < -0.5f && _y <= 0f;
            d.Draw(19, (int)(Ground - _y) - (duck ? 6 : 9 + (_y <= 0f ? Age / 3 % 2 : 0)), Monkey);
            if (duck) d.Box(17, Ground, 12, 4, new Color32(120, 80, 45, 255));
            foreach (var t in _things)
                if (t.Kind == 0) { d.Box((int)t.X, t.Y, 8, 8, Dots.Brown); d.Box((int)t.X + 1, t.Y + 1, 6, 6, new Color32(210, 140, 80, 255)); d.Box((int)t.X + 1, t.Y + 3, 6, 1, Dots.Brown); }
                else if (t.Kind == 1) { int f = Age / 4 % 2; d.Box((int)t.X + 3, t.Y + 1, 3, 3, Dots.Black); d.Box((int)t.X, t.Y + f * 2, 3, 1, Dots.Black); d.Box((int)t.X + 6, t.Y + f * 2, 3, 1, Dots.Black); d.Box((int)t.X + 3, t.Y + 2, 1, 1, Dots.Red); }
                else d.Draw((int)t.X, t.Y, Banana);
            d.Text(3, 3, Score.ToString(), Dots.White, 2);
        }
    }

    /// <summary>They come down in rows. Shoot bananas at them.</summary>
    public sealed class MonsterRow : Cartridge
    {
        static readonly string[][] Beasts =
        {
            new[] { ".rrrrr.", "rwkrwkr", "rrrrrrr", "rwrwrwr", ".r...r." },
            new[] { ".ppppp.", "pppwkpp", "ppppppp", "p.p.p.p", "p.p.p.p" },
            new[] { "..ggg..", ".gwgwg.", "ggggggg", "gkwkwkg", ".ggggg." },
        };
        readonly bool[,] _on = new bool[8, 3];
        readonly List<Vector3> _shots = new List<Vector3>(); // x, y, which way
        float _x, _ax, _ay, _way, _rest;
        int _wave, _lives, _safe;
        public override string Name => "MONSTER ROW";
        public override string Tip => "BUTTON SHOOTS";
        public override void Begin() { Score = 0; Over = false; _wave = 0; _lives = 3; _x = 56; Wave(); }
        void Wave() { for (int i = 0; i < 8; i++) for (int k = 0; k < 3; k++) _on[i, k] = true; _ax = 8; _ay = 12 + Mathf.Min(_wave * 3, 18); _way = 1; _shots.Clear(); _wave++; }
        public override void Step()
        {
            _x = Mathf.Clamp(_x + Stick.x * 2f, 2, Dots.W - 10);
            _rest--; _safe--;
            if ((Fire || Held && _rest < -4) && _rest <= 0) { _shots.Add(new Vector3(_x + 4, 72, -3f)); _rest = 9; Beep = 1.8f; }
            int left = 0, lo = 9, hi = -1, low = 0;
            for (int i = 0; i < 8; i++) for (int k = 0; k < 3; k++) if (_on[i, k]) { left++; lo = Mathf.Min(lo, i); hi = Mathf.Max(hi, i); low = Mathf.Max(low, k); }
            if (left == 0) { Score += 20; Beep = 2.4f; Wave(); return; }
            _ax += _way * (0.18f + _wave * 0.05f + (24 - left) * 0.045f);
            if (_ax + hi * 11 + 7 > 118 && _way > 0 || _ax + lo * 11 < 2 && _way < 0) { _way = -_way; _ay += 3; }
            if (_ay + low * 9 + 5 > 70) { Over = true; Beep = 0.4f; return; }
            if (R(60) < 1 + _wave / 2) { int c = R(8); for (int k = 2; k >= 0; k--) if (_on[c, k]) { _shots.Add(new Vector3(_ax + c * 11 + 3, _ay + k * 9 + 5, 1.3f)); break; } }
            for (int s = _shots.Count - 1; s >= 0; s--)
            {
                var b = _shots[s]; b.y += b.z; _shots[s] = b;
                if (b.y < 0 || b.y > 84) { _shots.RemoveAt(s); continue; }
                if (b.z > 0)
                {
                    if (_safe > 0 || b.y < 73 || b.y > 82 || b.x < _x || b.x > _x + 8) continue;
                    _shots.RemoveAt(s); _safe = 45; Beep = 0.5f;
                    if (--_lives <= 0) { Over = true; return; }
                    continue;
                }
                int i = Mathf.FloorToInt((b.x - _ax) / 11f), k = Mathf.FloorToInt((b.y - _ay) / 9f);
                if (i < 0 || i > 7 || k < 0 || k > 2 || !_on[i, k] || b.x - _ax - i * 11 > 7) continue;
                _on[i, k] = false; _shots.RemoveAt(s); Score += 3 - k + 1; Beep = 1.1f;
            }
        }
        public override void Draw(Dots d)
        {
            d.Clear(Dots.Black);
            for (int i = 0; i < 26; i++) d.Box(i * 47 % 120, (i * 31 + Age / 3) % 84, 1, 1, Dots.Grey);
            for (int i = 0; i < 8; i++) for (int k = 0; k < 3; k++) if (_on[i, k]) d.Draw((int)_ax + i * 11, (int)_ay + k * 9 + (Age / 10 + i) % 2, Beasts[k]);
            foreach (var s in _shots) if (s.z < 0) d.Box((int)s.x, (int)s.y, 2, 4, Dots.Yellow); else d.Box((int)s.x, (int)s.y, 1, 3, Dots.Red);
            if (_safe <= 0 || Age % 6 < 3) d.Draw((int)_x, 74, Monkey);
            d.Text(3, 3, Score.ToString(), Dots.White);
            for (int i = 0; i < _lives; i++) d.Draw(112 - i * 7, 2, Banana);
        }
    }

    /// <summary>Your nose gets longer with every banana. Don't run into it.</summary>
    public sealed class LongNose : Cartridge
    {
        const int N = 6, Wide = 20, High = 12;
        readonly List<Vector2Int> _nose = new List<Vector2Int>();
        Vector2Int _way, _want, _food;
        int _grow;
        public override string Name => "LONG NOSE";
        public override string Tip => "STICK STEERS";
        public override void Begin()
        {
            Score = 0; Over = false; _nose.Clear(); _way = _want = new Vector2Int(1, 0); _grow = 0;
            for (int i = 0; i < 4; i++) _nose.Add(new Vector2Int(8 - i, 6));
            Feed();
        }
        void Feed() { for (int i = 0; i < 200; i++) { _food = new Vector2Int(R(Wide), R(High)); if (!_nose.Contains(_food)) return; } }
        public override void Step()
        {
            if (Stick.sqrMagnitude > 0.2f)
            {
                var w = Mathf.Abs(Stick.x) > Mathf.Abs(Stick.y) ? new Vector2Int(Stick.x > 0 ? 1 : -1, 0) : new Vector2Int(0, Stick.y > 0 ? -1 : 1);
                if (w + _way != Vector2Int.zero) _want = w;
            }
            int every = Mathf.Max(3, 7 - Score / 40);
            if (Age % every != 0) return;
            _way = _want;
            var to = _nose[0] + _way;
            if (to.x < 0 || to.y < 0 || to.x >= Wide || to.y >= High || _nose.IndexOf(to) >= 0 && _nose.IndexOf(to) < _nose.Count - 1) { Over = true; Beep = 0.4f; return; }
            _nose.Insert(0, to);
            if (to == _food) { Score += 10; _grow += 2; Beep = 1.6f + Score * 0.004f; Feed(); }
            if (_grow > 0) _grow--; else _nose.RemoveAt(_nose.Count - 1);
        }
        public override void Draw(Dots d)
        {
            d.Clear(new Color32(24, 70, 50, 255));
            for (int j = 0; j < High; j++) for (int i = 0; i < Wide; i++) if ((i + j) % 2 == 0) d.Box(i * N, 12 + j * N, N, N, new Color32(28, 80, 56, 255));
            d.Box(0, 0, Dots.W, 12, Dots.Black);
            for (int i = _nose.Count - 1; i >= 0; i--)
            {
                var p = _nose[i];
                int s = i == 0 ? 0 : 1;
                d.Box(p.x * N + s, 12 + p.y * N + s, N - s * 2, N - s * 2, i == _nose.Count - 1 ? Dots.Brown : Dots.Skin);
                if (i > 0) { var q = _nose[i - 1]; d.Box(Mathf.Min(p.x, q.x) * N + 1, 12 + Mathf.Min(p.y, q.y) * N + 1, N - 2 + Mathf.Abs(p.x - q.x) * N, N - 2 + Mathf.Abs(p.y - q.y) * N, i == _nose.Count - 1 ? Dots.Brown : Dots.Skin); }
            }
            var h = _nose[0];
            d.Box(h.x * N + 1, 13 + h.y * N, 1, 2, Dots.Black); d.Box(h.x * N + 4, 13 + h.y * N, 1, 2, Dots.Black);
            d.Draw(_food.x * N, 12 + _food.y * N, Banana);
            d.Text(3, 3, Score.ToString(), Dots.White);
        }
    }

    /// <summary>The game in the machine that's out of order. The ball looks at you.</summary>
    public sealed class Eyeball : Cartridge
    {
        readonly bool[,] _wall = new bool[10, 5];
        float _x, _bx, _by, _vx, _vy;
        int _lives;
        bool _stuck;
        /// <summary>Where the one who plays is, seen from the screen (-1 to 1).</summary>
        public Vector2 Look;
        public override string Name => "EYEBALL";
        public override string Tip => "BUTTON LETS GO";
        public override void Begin() { Score = 0; Over = false; _lives = 3; _x = 48; _stuck = true; Fill(); }
        void Fill() { for (int i = 0; i < 10; i++) for (int k = 0; k < 5; k++) _wall[i, k] = true; }
        public override void Step()
        {
            _x = Mathf.Clamp(_x + Stick.x * 3f, 1, Dots.W - 25);
            if (_stuck) { _bx = _x + 12; _by = 70; if (Fire) { _stuck = false; _vx = R(2) == 0 ? 0.9f : -0.9f; _vy = -1.5f; Beep = 1.4f; } return; }
            _bx += _vx; _by += _vy;
            if (_bx < 4 || _bx > Dots.W - 4) { _vx = -_vx; _bx = Mathf.Clamp(_bx, 4, Dots.W - 4); Beep = 0.9f; }
            if (_by < 14) { _vy = Mathf.Abs(_vy); Beep = 0.9f; }
            if (_vy > 0 && _by > 71 && _by < 77 && _bx > _x - 3 && _bx < _x + 27) { _vy = -Mathf.Min(2.6f, Mathf.Abs(_vy) + 0.03f); _vx = (_bx - _x - 12) / 12f * 1.7f; Beep = 1.2f; }
            if (_by > 88) { _stuck = true; Beep = 0.5f; if (--_lives <= 0) Over = true; return; }
            int c = (int)(_bx / 12), r = (int)((_by - 16) / 5);
            if (_by >= 16 && r < 5 && c >= 0 && c < 10 && _wall[c, r])
            {
                _wall[c, r] = false; _vy = -_vy; Score += 5 - r; Beep = 1.6f + (5 - r) * 0.1f;
                bool any = false; foreach (bool w in _wall) any |= w;
                if (!any) { Fill(); Score += 50; _vy = Mathf.Abs(_vy); _by = 45; }
            }
        }
        public override void Draw(Dots d)
        {
            d.Clear(new Color32(26, 4, 10, 255));
            var row = new[] { Dots.Red, Dots.Orange, Dots.Yellow, Dots.Pink, Dots.White };
            for (int i = 0; i < 10; i++) for (int k = 0; k < 5; k++) if (_wall[i, k]) d.Box(i * 12 + 1, 16 + k * 5, 10, 4, row[k]);
            d.Box((int)_x, 74, 24, 3, Dots.Skin); d.Box((int)_x + 9, 73, 6, 6, Dots.Brown);
            Eye(d, _bx, _by, 4, Look);
            d.Text(3, 3, Score.ToString(), Dots.White);
            for (int i = 0; i < _lives; i++) Eye(d, 114 - i * 8, 6, 3, Look);
        }
        public static void Eye(Dots d, float x, float y, float r, Vector2 look)
        {
            d.Disc(x, y, r, Dots.White);
            d.Disc(x + look.x * r * 0.45f, y + look.y * r * 0.45f, r * 0.55f, Dots.Red);
            d.Disc(x + look.x * r * 0.5f, y + look.y * r * 0.5f, r * 0.3f, Dots.Black);
        }
    }

    /// <summary>The monkey in front collects bananas, and everyone who gets one joins the line behind it.</summary>
    public sealed class Conga : Cartridge
    {
        const int Cell = 6, Wide = Dots.W / Cell, High = (Dots.H - 12) / Cell;
        readonly List<Vector2Int> _line = new List<Vector2Int>();
        Vector2Int _way, _next, _fruit;
        int _wait, _more;
        public override string Name => "CONGA";
        public override string Tip => "MIND YOUR TAIL";
        public override void Begin()
        {
            _line.Clear();
            for (int i = 0; i < 3; i++) _line.Add(new Vector2Int(8 - i, 6));
            _way = _next = Vector2Int.right;
            Score = 0; Over = false; _wait = 12; _more = 0;
            Drop();
        }
        void Drop() { int n = 0; do _fruit = new Vector2Int(R(Wide), R(High)); while (n++ < 200 && _line.Contains(_fruit)); }
        public override void Step()
        {
            if (Stick.magnitude > 0.4f)
            {
                var to = Mathf.Abs(Stick.x) > Mathf.Abs(Stick.y) ? new Vector2Int(Stick.x > 0f ? 1 : -1, 0) : new Vector2Int(0, Stick.y > 0f ? -1 : 1);
                if (to != -_way) _next = to;
            }
            if (--_wait > 0) return;
            _wait = Mathf.Max(3, 7 - Score / 6);
            _way = _next;
            // Out on one side, in on the other.
            var head = new Vector2Int((_line[0].x + _way.x + Wide) % Wide, (_line[0].y + _way.y + High) % High);
            if (_more > 0) _more--; else _line.RemoveAt(_line.Count - 1);
            if (_line.Contains(head)) { Over = true; Beep = 0.5f; return; }
            _line.Insert(0, head);
            if (head != _fruit) return;
            Score++; _more += 2; Beep = 1.3f + Score % 8 * 0.1f;
            Drop();
        }
        public override void Draw(Dots d)
        {
            d.Clear(new Color32(10, 38, 30, 255));
            for (int x = 0; x < Wide; x++) for (int y = 0; y < High; y++) if ((x + y) % 2 == 0) d.Box(x * Cell, 12 + y * Cell, Cell, Cell, new Color32(14, 48, 38, 255));
            d.Draw(_fruit.x * Cell + 1, 12 + _fruit.y * Cell, Banana);
            for (int i = _line.Count - 1; i >= 0; i--)
            {
                int x = _line[i].x * Cell, y = 12 + _line[i].y * Cell;
                d.Box(x, y, Cell, Cell, i == 0 ? Dots.Orange : Dots.Brown);
                d.Box(x + 1, y + 1, Cell - 2, Cell - 2, i % 2 == 0 ? Dots.Skin : new Color32(214, 150, 100, 255));
                d.Box(x + 1, y + 2, 1, 1, Dots.Black); d.Box(x + 4, y + 2, 1, 1, Dots.Black);
            }
            d.Box(0, 0, Dots.W, 11, Dots.Black);
            d.Text(3, 3, "LINE " + _line.Count, Dots.Yellow); d.Text(88, 3, Score.ToString(), Dots.White);
        }
    }

    /// <summary>The last bus home: three lanes, everybody else drives slower than you.</summary>
    public sealed class NightBus : Cartridge
    {
        struct Thing { public float Y; public int Lane, Kind; }
        readonly List<Thing> _things = new List<Thing>();
        float _x, _go, _next, _far, _hurt;
        int _lives;
        public override string Name => "NIGHT BUS";
        public override string Tip => "BUTTON HONKS";
        public override void Begin() { _things.Clear(); _x = 60; _go = 1.2f; _next = 30; _far = 0; _hurt = 0; _lives = 3; Score = 0; Over = false; }
        static int LaneX(int lane) => 38 + lane * 22;
        public override void Step()
        {
            _x = Mathf.Clamp(_x + Stick.x * 1.9f, 33, 87);
            _go = Mathf.Min(3.4f, _go + 0.0014f);
            _far += _go;
            _hurt--;
            if (Fire) { Beep = 0.7f; for (int i = 0; i < _things.Count; i++) { var t = _things[i]; if (t.Kind == 1 && t.Y > 10 && Mathf.Abs(LaneX(t.Lane) - _x) < 9f) { t.Lane += t.Lane == 0 ? 1 : t.Lane == 2 ? -1 : R(2) * 2 - 1; _things[i] = t; break; } } }
            if ((_next -= _go) <= 0f) { _next = 34 + R(30); _things.Add(new Thing { Y = -14, Lane = R(3), Kind = R(3) == 0 ? 0 : 1 }); }
            for (int i = _things.Count - 1; i >= 0; i--)
            {
                var t = _things[i];
                t.Y += t.Kind == 0 ? _go : _go * 0.62f;
                _things[i] = t;
                if (t.Y > 90) { _things.RemoveAt(i); if (t.Kind == 1) Score++; continue; }
                if (Mathf.Abs(LaneX(t.Lane) - _x) > 10f || t.Y < 50f || t.Y > 78f) continue;
                if (t.Kind == 0) { Score += 3; Beep = 1.7f; _things.RemoveAt(i); }
                else if (_hurt <= 0f) { _hurt = 40; Beep = 0.4f; _things.RemoveAt(i); _go = Mathf.Max(1.2f, _go * 0.7f); if (--_lives <= 0) Over = true; }
            }
        }
        public override void Draw(Dots d)
        {
            d.Clear(new Color32(12, 20, 34, 255));
            d.Box(26, 0, 68, 84, new Color32(46, 46, 56, 255)); d.Box(26, 0, 1, 84, Dots.White); d.Box(93, 0, 1, 84, Dots.White);
            for (int i = -1; i < 6; i++) { int y = i * 16 + (int)_far % 16; d.Box(48, y, 1, 8, Dots.White); d.Box(71, y, 1, 8, Dots.White); }
            for (int i = -1; i < 3; i++) { int y = i * 40 + (int)_far % 40; d.Box(18, y, 2, 12, Dots.Grey); d.Disc(19, y, 3, Dots.Yellow); d.Box(100, y + 20, 2, 12, Dots.Grey); d.Disc(101, y + 20, 3, Dots.Yellow); }
            foreach (var t in _things)
            {
                int x = LaneX(t.Lane), y = (int)t.Y;
                if (t.Kind == 0) { d.Draw(x - 2, y, Banana); continue; }
                d.Box(x - 5, y, 10, 15, t.Lane == 0 ? Dots.Blue : t.Lane == 1 ? Dots.Red : Dots.Green); d.Box(x - 4, y + 3, 8, 3, Dots.Black); d.Box(x - 4, y + 14, 2, 1, Dots.Red); d.Box(x + 2, y + 14, 2, 1, Dots.Red);
            }
            if (_hurt > 0f && (int)_hurt / 4 % 2 == 0) { }
            else
            {
                int x = (int)_x;
                d.Box(x - 6, 60, 12, 21, Dots.Orange); d.Box(x - 5, 62, 10, 4, Dots.Black); d.Box(x - 5, 60, 3, 1, Dots.Yellow); d.Box(x + 2, 60, 3, 1, Dots.Yellow);
                for (int k = 0; k < 3; k++) d.Box(x - 4, 68 + k * 4, 8, 1, new Color32(190, 100, 20, 255));
            }
            d.Text(2, 3, Score.ToString(), Dots.White); for (int i = 0; i < _lives; i++) d.Box(114 - i * 6, 3, 4, 6, Dots.Orange);
        }
    }

    /// <summary>A joystick to grab: squeeze your hand by it, move your hand (or push your own stick), trigger = the button.</summary>
    public sealed class Lever
    {
        static Game G => Game.Instance;
        public readonly Transform Stick;
        readonly Transform _on;
        readonly Vector3 _at;
        Vector3 _from;
        bool _left;
        public bool Held { get; private set; }
        public Vector2 Way;
        public bool Down, Pressed;
        bool _was = true;

        /// <summary>At = the ball on top, seen from the machine; who plays looks along its -Z.</summary>
        public Lever(Transform on, Vector3 at, float size, string mat = "NeonRed")
        {
            _on = on;
            _at = at;
            Stick = new GameObject("Lever").transform;
            Stick.SetParent(on, false);
            Stick.localPosition = at - Vector3.up * 0.075f * size;
            Make.Shape(PrimitiveType.Cylinder, Stick, "Rod", new Vector3(0, 0.035f * size, 0), new Vector3(0.016f, 0.04f, 0.016f) * size, "Metal");
            Make.Shape(PrimitiveType.Sphere, Stick, "Ball", new Vector3(0, 0.08f * size, 0), Vector3.one * 0.058f * size, mat);
            Layers.SetRecursive(Stick.gameObject, Layers.Actor);
        }

        /// <summary>Buttons = the middle of the panel with the buttons on it, how far it goes, both seen from the machine.</summary>
        public void Update(Vector3 buttons, Vector2 half)
        {
            var rig = G.Player;
            Way = Vector2.zero;
            Down = false;
            if (rig.Dead || rig.Driving || rig.Captive) { Held = false; }
            else if (rig.InVR)
            {
                if (Held)
                {
                    var node = Digits.Node(_left);
                    Vector3 d = _on.InverseTransformVector((_left ? rig.LeftHandVisual : rig.RightHandVisual).position - _from);
                    if (XRInputs.Grip(node) < 0.35f || d.sqrMagnitude > 0.2f) Held = false;
                    else
                    {
                        Way = new Vector2(-d.x, -d.z) / 0.055f;
                        // Your thumb plays the game now: it doesn't turn you round, and your hand doesn't push you off the machine.
                        XRInputs.Lend(node);
                        rig.Mover.LetBe(_left);
                        Vector2 s = XRInputs.MyStick(node);
                        if (s.sqrMagnitude > 0.1f) Way = s;
                        if (Way.magnitude < 0.28f) Way = Vector2.zero;
                        Way = Vector2.ClampMagnitude(Way, 1f);
                        Down |= XRInputs.Trigger(node) > 0.5f || XRInputs.MyPrimary(node);
                    }
                }
                foreach (bool left in new[] { true, false })
                {
                    var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                    var node = Digits.Node(left);
                    if (hand == null || rig.Tools.HandBusy(node)) continue;
                    // Close to it your hand goes where it wants: feeling for the stick doesn't push you off the machine.
                    if (!Held && (hand.position - _on.TransformPoint(_at)).sqrMagnitude < 0.26f * 0.26f) rig.Mover.LetBe(left);
                    if (!Held && XRInputs.Grip(node) > 0.55f && (hand.position - _on.TransformPoint(_at)).sqrMagnitude < 0.21f * 0.21f)
                    {
                        Held = true;
                        _left = left;
                        _from = hand.position;
                        XRInputs.Buzz(node, 0.3f, 0.04f);
                    }
                    if (Held && left == _left) continue;
                    // The other hand on the buttons: a finger, or the whole palm.
                    foreach (var at in new[] { rig.Dabs(left) ? rig.Fingertip(left, 0) : hand.position, hand.position })
                    {
                        Vector3 p = _on.InverseTransformPoint(at) - buttons;
                        if (Mathf.Abs(p.x) < half.x && Mathf.Abs(p.z) < half.y && p.y > -0.12f && p.y < (at == hand.position ? 0.075f : 0.03f)) Down = true;
                    }
                }
            }
            Pressed = Down && !_was;
            _was = Down;
            Stick.localRotation = Quaternion.Euler(-Way.y * 18f, 0, Way.x * 18f);
        }

        public void Buzz(float hard) { if (Held) XRInputs.Buzz(Digits.Node(_left), hard, 0.04f); }
    }

    /// <summary>One arcade machine you can play. Only drawn (and only thinking) when you're near.</summary>
    public sealed class Cabinet : MonoBehaviour
    {
        static Game G => Game.Instance;
        /// <summary>What the last one that was played is doing (the playtest reads this).</summary>
        public static string Last { get { return Toys.Last; } set { Toys.Last = value; } }
        Cartridge _game;
        readonly Dots _dots = new Dots();
        Lever _lever;
        Renderer _screen;
        float _tick, _idle, _over;
        bool _playing;
        int _kind;

        public static Cabinet Create(Transform parent, Pose at, float size, int kind)
        {
            var go = new GameObject("Cabinet " + kind);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at.position;
            go.transform.localRotation = at.rotation;
            go.transform.localScale = Vector3.one * size;
            var c = go.AddComponent<Cabinet>();
            c._kind = kind;
            c._game = Cartridge.Of(c._kind);
            c._game.Begin();
            var s = new GameObject("Screen") { layer = Layers.Actor };
            s.transform.SetParent(go.transform, false);
            // The glass leans back, 60 by 42 cm.
            s.transform.localPosition = new Vector3(0, 1.30f, 0.068f);
            s.transform.localRotation = Quaternion.Euler(-11.2f, 0, 0);
            s.AddComponent<MeshFilter>().sharedMesh = Pane();
            c._screen = s.AddComponent<MeshRenderer>();
            c._screen.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/Crt")) { name = "Cabinet", mainTexture = c._dots.Picture };
            c._screen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c._lever = new Lever(go.transform, new Vector3(0.18f, 1.085f, 0.215f), 1.05f);
            Color ink = new Color(0.12f, 0.1f, 0.25f);
            var name = Make.Text(go.transform, c._game.Name, new Vector3(0, 1.675f, 0.335f), 0.075f, ink);
            name.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            c.Picture();
            return c;
        }

        static Mesh _pane;
        static Mesh Pane()
        {
            if (_pane != null) return _pane;
            _pane = new Mesh { name = "Pane" };
            _pane.vertices = new[] { new Vector3(0.3f, -0.21f, 0), new Vector3(-0.3f, -0.21f, 0), new Vector3(-0.3f, 0.21f, 0), new Vector3(0.3f, 0.21f, 0) };
            _pane.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            _pane.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            _pane.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return _pane;
        }

        int Best => Save.Data.Arcade[_kind];

        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Player.Tools == null) return;
            float far = (G.Player.HeadPosition - transform.position).sqrMagnitude;
            if (far > 8f * 8f) return;
            if (far < 2.6f * 2.6f) _lever.Update(new Vector3(-0.09f, 1.045f, 0.2f), new Vector2(0.17f, 0.12f));
            _tick += Mathf.Min(0.1f, Time.deltaTime);
            float step = _playing ? 1f / 30f : 1f / 10f;
            if (_tick < step) return;
            int n = 0;
            while (_tick >= step && n++ < 3) { _tick -= step; Step(); }
            if (_tick > step) _tick = 0f;
            if (_screen.isVisible) Picture();
        }

        bool _press;
        void Update() { if (_lever != null && _lever.Pressed) _press = true; }

        void Step()
        {
            _game.Age++;
            bool press = _press;
            _press = false;
            if (!_playing)
            {
                _over -= 1f / 10f;
                if (_over > 0f || !press && !(_lever.Held && _over < -0.5f && _lever.Way.sqrMagnitude > 0.3f)) return;
                _game.Begin();
                _playing = true;
                _idle = 0f;
                Beep(1.5f);
                return;
            }
            // Walked off? Then somebody else can have a go.
            _idle = _lever.Held || press || _lever.Down ? 0f : _idle + 1f / 30f;
            if (_idle > 12f) { _playing = false; _over = 0f; return; }
            _game.Stick = _lever.Way;
            _game.Fire = press;
            _game.Held = _lever.Down;
            _game.Beep = 0f;
            var eye = _game as Eyeball;
            if (eye != null) eye.Look = LookAt();
            _game.Step();
            if (_game.Beep > 0f) Beep(_game.Beep);
            if (_idle < 0.5f) Last = _game.Name + " " + _game.Score; // (a game nobody's at any more keeps quiet)
            if (!_game.Over) return;
            _playing = false;
            _over = 1.2f;
            _lever.Buzz(0.8f);
            if (_game.Score > Best)
            {
                bool first = Best == 0;
                Save.Profile.HighScore(_kind, _game.Score);
                if (!first) { Save.Profile.AddBananas(5); Sfx.Play(Sfx.Coin, transform.position + transform.up, 0.8f); }
                G.ShowHud(first ? _game.Name + ": " + _game.Score : "NEW BEST: " + _game.Score + "\n+5 coins", 2.5f);
            }
        }

        void Beep(float pitch) => Sfx.Note(Sfx.Bleep, transform.position + transform.up * 0.9f, 0.35f, pitch);

        Vector2 LookAt()
        {
            Vector3 d = transform.InverseTransformPoint(G.Player.HeadPosition) - _screen.transform.localPosition;
            return Vector2.ClampMagnitude(new Vector2(-d.x, -d.y) / Mathf.Max(0.3f, d.z) * 1.6f, 1f);
        }

        void Picture()
        {
            _game.Draw(_dots);
            if (!_playing)
            {
                _dots.Box(0, 24, 120, 37, Dots.Black);
                _dots.Box(0, 24, 120, 1, Dots.Yellow); _dots.Box(0, 60, 120, 1, Dots.Yellow);
                _dots.Middle(28, _game.Over && _over > 0f ? "GAME OVER" : _game.Name, _game.Over && _over > 0f ? Dots.Red : Dots.Yellow, 2);
                if (_game.Age / 5 % 2 == 0) _dots.Middle(42, "GRAB THE STICK", Dots.White);
                _dots.Middle(50, "BEST " + Best + " - " + _game.Tip, Dots.Blue);
            }
            _dots.Show();
        }
    }

    public sealed class WhackGnash : MonoBehaviour
    {
        static Game G => Game.Instance;
        const float Top = 0.62f, Long = 30f;
        readonly Transform[] _heads = new Transform[6];
        readonly float[] _up = new float[6], _want = new float[6], _stay = new float[6], _flat = new float[6];
        readonly bool[] _gold = new bool[6];
        Transform _mallet;
        TextMesh _score, _small;
        float _left, _next, _rest;
        int _points;
        bool _held, _heldLeft;
        readonly Vector3[] _was = new Vector3[3];
        static readonly Pose Hook = new Pose(new Vector3(0.62f, 0.66f, 0.30f), Quaternion.Euler(0, 20f, 90f));

        public static WhackGnash Create(Transform parent, Vector3 at, float yaw)
        {
            var go = new GameObject("Whack");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var w = go.AddComponent<WhackGnash>();
            for (int i = 0; i < 6; i++)
            {
                var h = new GameObject("Gnash " + i).transform;
                h.SetParent(go.transform, false);
                Make.Shape(PrimitiveType.Capsule, h, "Skin", new Vector3(0, -0.06f, 0), new Vector3(0.25f, 0.2f, 0.25f), "Gnash");
                Make.Shape(PrimitiveType.Sphere, h, "Mouth", new Vector3(0, 0.0f, 0.075f), new Vector3(0.17f, 0.10f, 0.12f), "GnashMouth");
                for (int t = 0; t < 4; t++) Make.Shape(PrimitiveType.Sphere, h, "Tooth", new Vector3(-0.054f + t * 0.036f, 0.028f, 0.118f), new Vector3(0.022f, 0.045f, 0.022f), "Teeth");
                foreach (int s in new[] { -1, 1 }) { Make.Shape(PrimitiveType.Sphere, h, "Eye", new Vector3(s * 0.052f, 0.082f, 0.088f), Vector3.one * 0.052f, "EyeWhite"); Make.Shape(PrimitiveType.Sphere, h, "Pupil", new Vector3(s * 0.05f, 0.082f, 0.112f), Vector3.one * 0.022f, "Black"); }
                w._heads[i] = h;
            }
            w._mallet = new GameObject("Mallet").transform;
            w._mallet.SetParent(go.transform, false);
            Make.Model("Mallet", w._mallet);
            Layers.SetRecursive(go, Layers.Actor);
            w._score = Make.Text(go.transform, "WHACK\nA GNASH", new Vector3(0, 1.26f, -0.44f), 0.17f, new Color(1f, 0.9f, 0.3f));
            w._small = Make.Text(go.transform, "HIT ONE TO START", new Vector3(0, 1.02f, -0.44f), 0.075f, Color.white);
            w._score.transform.localRotation = w._small.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            w.Rest();
            return w;
        }

        static Vector3 Hole(int i) => new Vector3(-0.42f + i / 2 * 0.42f, Top, i % 2 == 0 ? 0.17f : -0.21f);
        void Rest() { _mallet.localPosition = Hook.position; _mallet.localRotation = Hook.rotation; }

        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Player.Tools == null) return;
            var rig = G.Player;
            if ((rig.HeadPosition - transform.position).sqrMagnitude > 9f * 9f) { if (_held) { _held = false; Rest(); } return; }
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (rig.InVR && !rig.Dead) Carry(rig);
            _rest -= dt;
            if (_left > 0f)
            {
                _left -= dt;
                _next -= dt;
                if (_next <= 0f)
                {
                    float hot = 1f - _left / Long;
                    _next = Mathf.Lerp(0.85f, 0.38f, hot);
                    int i = Random.Range(0, 6);
                    if (_want[i] <= 0f && _flat[i] <= 0f) { _want[i] = 1f; _stay[i] = Mathf.Lerp(1.5f, 0.7f, hot); Paint(i, Random.value < 0.12f); }
                }
                _score.text = _points.ToString();
                _small.text = Mathf.CeilToInt(_left) + " s";
                if (_left <= 0f) End();
            }
            else if (_rest <= 0f)
            {
                // Nobody's playing: one looks out to see where you are.
                _next -= dt;
                if (_next <= 0f) { _next = Random.Range(1.5f, 3f); int i = Random.Range(0, 6); _want[i] = 1f; _stay[i] = 1.6f; Paint(i, false); }
            }
            for (int i = 0; i < 6; i++)
            {
                _flat[i] -= dt;
                _stay[i] -= dt;
                if (_stay[i] <= 0f) _want[i] = 0f;
                _up[i] = Mathf.MoveTowards(_up[i], _want[i], dt * (_want[i] > 0f ? 9f : 6f));
                var h = _heads[i];
                bool show = _up[i] > 0.01f;
                if (h.gameObject.activeSelf != show) h.gameObject.SetActive(show);
                if (!show) continue;
                h.localPosition = Hole(i) + Vector3.up * Mathf.Lerp(-0.22f, 0.10f + Mathf.Sin(Time.time * 7f + i) * 0.008f, _up[i]);
                h.localScale = _flat[i] > 0f ? new Vector3(1.35f, 0.35f, 1.35f) : Vector3.one;
                Vector3 to = rig.HeadPosition - h.position;
                to.y = 0;
                h.rotation = Quaternion.LookRotation(to);
            }
            Hits(rig, dt);
        }

        void Paint(int i, bool gold)
        {
            if (_gold[i] == gold) return;
            _gold[i] = gold;
            _heads[i].Find("Skin").GetComponent<Renderer>().sharedMaterial = Palette.Mat(gold ? "Gold" : "Gnash");
        }

        void Carry(PlayerRig rig)
        {
            if (_held)
            {
                var node = Digits.Node(_heldLeft);
                if (XRInputs.Grip(node) < 0.35f || rig.Tools.HandBusy(node)) { _held = false; Rest(); return; }
                rig.Mover.LetBe(_heldLeft);
                var hand = _heldLeft ? rig.LeftHandVisual : rig.RightHandVisual;
                // The handle goes across your palm, the head on the thumb's side.
                Vector3 up = hand.right * (_heldLeft ? 1f : -1f);
                _mallet.position = hand.position + hand.forward * 0.03f - hand.up * 0.02f;
                _mallet.rotation = Quaternion.LookRotation(hand.forward, up);
                return;
            }
            foreach (bool left in new[] { true, false })
            {
                var node = Digits.Node(left);
                var hand = left ? rig.LeftHandVisual : rig.RightHandVisual;
                if (hand == null || rig.Tools.HandBusy(node) || XRInputs.Grip(node) < 0.55f || (hand.position - _mallet.TransformPoint(0, 0.15f, 0)).sqrMagnitude > 0.26f * 0.26f) continue;
                _held = true;
                _heldLeft = left;
                XRInputs.Buzz(node, 0.4f, 0.05f);
                return;
            }
        }

        void Hits(PlayerRig rig, float dt)
        {
            for (int k = 0; k < 3; k++)
            {
                if (k == 2 && !_held) { _was[2] = Vector3.zero; continue; }
                var hand = k == 0 ? rig.LeftHandVisual : rig.RightHandVisual;
                if (k < 2 && hand == null) continue;
                Vector3 now = transform.InverseTransformPoint(k == 2 ? _mallet.TransformPoint(0, 0.38f, 0) : hand.position), was = _was[k];
                _was[k] = now;
                if (was == Vector3.zero || (now - was).sqrMagnitude > 1.5f || (was.y - now.y) / Mathf.Max(0.002f, Time.deltaTime) < 0.35f) continue;
                float reach = k == 2 ? 0.21f : 0.17f, low = k == 2 ? 0.075f : 0.05f;
                for (int i = 0; i < 6; i++)
                {
                    if (_up[i] < 0.45f || _flat[i] > 0f || _want[i] <= 0f) continue;
                    Vector3 h = _heads[i].localPosition + Vector3.up * 0.14f;
                    // A quick hit can go right through between two pictures: look where it was when it came past the head.
                    Vector3 at = now;
                    if (was.y - low > h.y && now.y < h.y) at = Vector3.Lerp(was, now, (was.y - h.y) / Mathf.Max(0.001f, was.y - now.y));
                    if (at.y - low > h.y || at.y < h.y - 0.35f || new Vector2(at.x - h.x, at.z - h.z).sqrMagnitude > reach * reach) continue;
                    Bonk(i, k == 2 ? _heldLeft : k == 0);
                    return;
                }
            }
        }

        void Bonk(int i, bool left)
        {
            Vector3 at = _heads[i].position;
            _want[i] = 0f;
            _flat[i] = 0.28f;
            Sfx.Play(Sfx.Slam, at, 0.7f);
            Sfx.Note(Sfx.Squeak, at, 0.7f, Random.Range(0.8f, 1.3f));
            Gore.Dust(at, Vector3.up, 6);
            XRInputs.Buzz(Digits.Node(left), 0.7f, 0.06f);
            if (_left <= 0f)
            {
                if (_rest > 0f) return;
                _left = Long; _points = 0; _next = 0.6f;
                Sfx.Play(Sfx.Bell, transform.position + Vector3.up, 0.8f);
            }
            else _points += _gold[i] ? 5 : 1;
            Cabinet.Last = "Whack " + _points;
        }

        void End()
        {
            _left = 0f;
            _rest = 3f;
            for (int i = 0; i < 6; i++) _want[i] = 0f;
            Sfx.Play(Sfx.Bell, transform.position + Vector3.up, 1f);
            int best = Save.Data.Arcade[4];
            if (_points > best) { Save.Profile.HighScore(4, _points); if (best > 0) { Save.Profile.AddBananas(5); Sfx.Play(Sfx.Coin, transform.position, 0.8f); } }
            _score.text = _points.ToString();
            _small.text = _points > best ? "NEW BEST!" : "BEST " + best;
        }
    }

    /// <summary>The machine that takes your money and gives you nothing. This one doesn't take your money.</summary>
    public sealed class ClawMachine : MonoBehaviour
    {
        static Game G => Game.Instance;
        enum Doing { Steer, Drop, Close, Lift, Bring, Open }
        const float High = 1.80f, Floor = 0.80f;
        readonly List<Transform> _prizes = new List<Transform>();
        readonly Transform[] _fingers = new Transform[3];
        readonly Vector3[] _axes = new Vector3[3];
        Lever _lever;
        Transform _claw, _rope, _got;
        Doing _do;
        Vector3 _at = new Vector3(0, High, 0);
        float _shut, _t, _fall, _paid = -99f;
        bool _slips;
        // The chute is at the front on the player's left.
        static readonly Vector3 Chute = new Vector3(-0.33f, High, 0.33f);

        public static ClawMachine Create(Transform parent, Vector3 at, float yaw, float size)
        {
            var go = new GameObject("ClawMachine");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale = Vector3.one * size;
            var c = go.AddComponent<ClawMachine>();
            c._claw = new GameObject("Claw").transform;
            c._claw.SetParent(go.transform, false);
            var m = Make.Model("ClawHand", c._claw);
            if (m != null)
                foreach (var t in m.GetComponentsInChildren<Transform>())
                    for (int i = 0; i < 3; i++) if (t.name.StartsWith("Metal_Finger" + i)) { c._fingers[i] = t; c._axes[i] = Vector3.Cross(Vector3.up, t.position - c._claw.position).normalized; }
            c._rope = Make.Shape(PrimitiveType.Cylinder, go.transform, "Cable", Vector3.zero, Vector3.one * 0.01f, "Black").transform;
            var what = new[] { "MaskTiki", "Banana", "HatCrown", "MaskSkull", "HatPropeller", "Banana", "MaskRobot", "HatParty", "Bongos", "Robo", "Banana", "MaskHockey" };
            var rng = new System.Random(3);
            for (int i = 0; i < what.Length; i++)
            {
                var p = new GameObject("Prize " + what[i]).transform;
                p.SetParent(go.transform, false);
                Vector3 spot;
                int tries = 0;
                do spot = new Vector3(Mathf.Lerp(-0.42f, 0.42f, (float)rng.NextDouble()), Floor, Mathf.Lerp(-0.42f, 0.42f, (float)rng.NextDouble()));
                while (tries++ < 60 && (spot.x < -0.12f && spot.z > 0.12f || Near(c._prizes, spot, 0.17f)));
                p.localPosition = spot;
                p.localRotation = Quaternion.Euler(-60f * (float)rng.NextDouble(), rng.Next(360), rng.Next(40) - 20);
                Make.Model(what[i], p).transform.localScale *= what[i] == "Bongos" ? 0.3f : what[i] == "Robo" ? 0.5f : 0.72f;
                c._prizes.Add(p);
            }
            Layers.SetRecursive(go, Layers.Actor);
            c._lever = new Lever(go.transform, new Vector3(0.24f, 0.885f, 0.62f), 1.2f, "NeonBlue");
            var b = Make.Shape(PrimitiveType.Cylinder, go.transform, "Drop", new Vector3(-0.18f, 0.81f, 0.62f), new Vector3(0.12f, 0.02f, 0.12f), "NeonRed");
            b.layer = Layers.Actor;
            var t2 = Make.Text(go.transform, "LUCKY MONKEY", new Vector3(0, 1.98f, 0.572f), 0.11f, Color.white);
            t2.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            return c;
        }

        static bool Near(List<Transform> all, Vector3 p, float r) { foreach (var o in all) if ((o.localPosition - p).sqrMagnitude < r * r) return true; return false; }

        void LateUpdate()
        {
            if (G == null || G.Player == null || G.Player.Tools == null) return;
            if ((G.Player.HeadPosition - transform.position).sqrMagnitude > 8f * 8f) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _lever.Update(new Vector3(-0.18f, 0.84f, 0.62f), new Vector2(0.09f, 0.09f));
            float shut = 0f;
            switch (_do)
            {
                case Doing.Steer:
                    // Who plays looks along -Z: right is -X.
                    _at += new Vector3(-_lever.Way.x, 0, -_lever.Way.y) * (0.42f * dt);
                    _at.x = Mathf.Clamp(_at.x, -0.40f, 0.40f);
                    _at.z = Mathf.Clamp(_at.z, -0.40f, 0.40f);
                    if (_lever.Pressed) { _do = Doing.Drop; Sfx.Play(Sfx.Click, transform.position + Vector3.up, 0.7f); }
                    break;
                case Doing.Drop:
                    _at.y = Mathf.MoveTowards(_at.y, Floor + 0.27f, dt * 0.8f);
                    if (_at.y <= Floor + 0.271f) { _do = Doing.Close; _t = 0.5f; }
                    break;
                case Doing.Close:
                    shut = 1f;
                    _t -= dt;
                    if (_t > 0f) break;
                    float near = 0.15f;
                    foreach (var p in _prizes)
                    {
                        float d = new Vector2(p.localPosition.x - _at.x, p.localPosition.z - _at.z).magnitude;
                        if (d < near) { near = d; _got = p; }
                    }
                    // Right over it: it holds. A bit beside it: it lets you hope first.
                    _slips = _got != null && Random.value < Mathf.InverseLerp(0.03f, 0.15f, near) * 0.5f;
                    _t = Random.Range(0.35f, 0.8f);
                    _do = Doing.Lift;
                    break;
                case Doing.Lift:
                    shut = 1f;
                    _at.y = Mathf.MoveTowards(_at.y, High, dt * 0.6f);
                    if (_got != null && _slips && (_t -= dt) <= 0f) { Let(false); shut = 0.4f; }
                    if (_at.y >= High) _do = Doing.Bring;
                    break;
                case Doing.Bring:
                    shut = 1f;
                    _at = Vector3.MoveTowards(_at, Chute, dt * 0.5f);
                    if ((_at - Chute).sqrMagnitude < 1e-5f) { _do = Doing.Open; _t = 0.8f; if (_got != null) Let(true); }
                    break;
                case Doing.Open:
                    _t -= dt;
                    if (_t <= 0f) _do = Doing.Steer;
                    break;
            }
            _shut = Mathf.MoveTowards(_shut, shut, dt * 4f);
            _claw.localPosition = _at;
            _rope.localPosition = new Vector3(_at.x, (_at.y + 1.86f) * 0.5f, _at.z);
            _rope.localScale = new Vector3(0.012f, Mathf.Max(0.001f, (1.86f - _at.y) * 0.5f), 0.012f);
            for (int i = 0; i < 3; i++) if (_fingers[i] != null) _fingers[i].localRotation = Quaternion.identity;
            for (int i = 0; i < 3; i++) if (_fingers[i] != null) _fingers[i].rotation = Quaternion.AngleAxis(Mathf.Lerp(-24f, 14f, _shut), _claw.rotation * _axes[i]) * _fingers[i].rotation;
            if (_got != null) _got.localPosition = _at + Vector3.down * 0.27f;
            Falling(dt);
        }

        Transform _drops;
        bool _won;
        void Let(bool won)
        {
            _drops = _got;
            _got = null;
            _won = won;
            _fall = 0f;
            if (!won) Sfx.Play(Sfx.Lose, transform.position + Vector3.up, 0.6f);
        }

        void Falling(float dt)
        {
            if (_drops == null) return;
            _fall += 9.8f * dt;
            Vector3 p = _drops.localPosition + Vector3.down * _fall * dt;
            float floor = _won ? 0.35f : Floor;
            if (p.y > floor) { _drops.localPosition = p; return; }
            if (_won)
            {
                Cabinet.Last = "Claw won";
                Sfx.Play(Sfx.Bell, transform.position + Vector3.up, 1f);
                bool pays = Time.time - _paid > 60f;
                if (pays) { _paid = Time.time; Save.Profile.AddBananas(10); Sfx.Play(Sfx.Coin, transform.position + Vector3.up, 0.8f); }
                G.ShowHud(pays ? "YOU WON!\n+10 coins" : "YOU WON!", 2.5f);
                // Back in with it, somewhere else.
                p = new Vector3(Random.Range(0.05f, 0.4f), Floor, Random.Range(-0.4f, 0.4f));
            }
            else p.y = Floor;
            _drops.localPosition = p;
            _drops = null;
        }
    }
}
