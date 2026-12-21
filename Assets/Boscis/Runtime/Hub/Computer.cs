using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The hub computer, Gorilla Tag style: pick a page (ROOM / NAME / COLOR), type on the keyboard.
    /// ROOM: type any code and JOIN - if nobody's in it you make it, otherwise you join your friends.
    /// NAME: your name over your head. COLOR: red/green/blue codes 0-9.
    /// </summary>
    public class Computer : MonoBehaviour
    {
        /// <summary>Reserved for typing with a real keyboard on PC (on-screen keys are used for now).</summary>
        public static bool Typing => false;

        enum Page { Room, Name, Color }
        Page _page = Page.Room;
        string _roomText = "", _nameText = "";
        WorldBoard _board;
        TextMesh _screen;

        public static Computer Build(Pose spot, Transform parent)
        {
            var go = new GameObject("Computer");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(spot.position, spot.rotation);
            // A standing terminal: the screen board on a dark stand (the old desk model sat right through the board).
            Make.Box(go.transform, "TerminalBase", new Vector3(0, 0.2f, -0.05f), new Vector3(3.0f, 0.4f, 0.55f), "Black", 0f, true);
            Make.Box(go.transform, "TerminalLegL", new Vector3(-1.1f, 0.6f, 0.08f), new Vector3(0.14f, 0.5f, 0.14f), "Metal", 0f, false);
            Make.Box(go.transform, "TerminalLegR", new Vector3(1.1f, 0.6f, 0.08f), new Vector3(0.14f, 0.5f, 0.14f), "Metal", 0f, false);
            Make.Box(go.transform, "TerminalBack", new Vector3(0, 1.55f, 0.05f), new Vector3(2.95f, 2.45f, 0.14f), "Black", 0f, true);
            var c = go.AddComponent<Computer>();
            c._nameText = Save.Data.Name;
            // The screen and keyboard live on one board in front of the stand.
            c._board = WorldBoard.Create(new Pose(spot.position + spot.rotation * new Vector3(0, 1.55f, 0.2f), spot.rotation),
                                         new Vector2(2.8f, 2.3f), "COMPUTER", true, go.transform);
            c._screen = c._board.Label("", new Vector2(0, 0.62f), 0.085f, new Color(0.5f, 1f, 0.6f));
            c.Rebuild();
            return c;
        }

        void Rebuild()
        {
            _board.Clear();
            string[] pages = { "ROOM", "NAME", "COLOR" };
            for (int i = 0; i < 3; i++)
            {
                var p = (Page)i;
                var b = _board.AddButton(pages[i], new Vector2(-0.9f + i * 0.9f, 0.98f - 0.13f - 0.08f), new Vector2(0.8f, 0.2f), () => { _page = p; Rebuild(); });
                b.SetStyle(p == _page ? "ButtonOn" : "ButtonOff");
            }
            if (_page == Page.Color) ColorKeys();
            else Keyboard();
            UpdateScreen();
        }

        void Keyboard()
        {
            string rows = "1234567890QWERTYUIOPASDFGHJKLZXCVBNM";
            for (int i = 0; i < rows.Length; i++)
            {
                char ch = rows[i];
                int row = i < 10 ? 0 : i < 20 ? 1 : i < 29 ? 2 : 3;
                int col = i < 10 ? i : i < 20 ? i - 10 : i < 29 ? i - 20 : i - 29;
                float x = -1.22f + col * 0.255f + row * 0.1f;
                float y = 0.2f - row * 0.27f;
                _board.AddButton(ch.ToString(), new Vector2(x, y), new Vector2(0.22f, 0.22f), () => Type(ch));
            }
            _board.AddButton("DEL", new Vector2(0.75f, -0.61f), new Vector2(0.42f, 0.22f), Backspace).SetStyle("ButtonRed");
            if (_page == Page.Room)
            {
                _board.AddButton("JOIN", new Vector2(-0.88f, -0.92f), new Vector2(0.8f, 0.26f), Join).SetStyle("ButtonOn");
                _board.AddButton("PUBLIC", new Vector2(0f, -0.92f), new Vector2(0.8f, 0.26f), () => Game.Instance.Net.JoinPublic()).SetStyle("Yellow");
                _board.AddButton("LEAVE", new Vector2(0.88f, -0.92f), new Vector2(0.8f, 0.26f), () => Game.Instance.Net.Leave()).SetStyle("ButtonRed");
            }
            else
            {
                _board.AddButton("SAVE NAME", new Vector2(0f, -0.92f), new Vector2(1.4f, 0.26f), () =>
                {
                    Save.Profile.SetName(_nameText);
                    _nameText = Save.Data.Name;
                    UpdateScreen();
                }).SetStyle("ButtonOn");
            }
        }

        void ColorKeys()
        {
            string[] ch = { "RED", "GREEN", "BLUE" };
            string[] mats = { "Red", "Green", "Blue" };
            for (int c = 0; c < 3; c++)
            {
                _board.ContentLabel(ch[c], new Vector2(-1.2f, 0.25f - c * 0.4f), 0.07f, Color.white);
                for (int d = 0; d <= 9; d++)
                {
                    int channel = c, digit = d;
                    var b = _board.AddButton(d.ToString(), new Vector2(-0.82f + d * 0.22f, 0.25f - c * 0.4f), new Vector2(0.19f, 0.3f), () =>
                    {
                        Save.Profile.SetColorDigit(channel, digit);
                        Rebuild();
                    });
                    int current = c == 0 ? Save.Data.R : c == 1 ? Save.Data.G : Save.Data.B;
                    b.SetStyle(d == current ? mats[c] : "ButtonOff");
                }
            }
        }

        void Type(char c)
        {
            if (_page == Page.Room)
            {
                if (_roomText.Length < RoomCodes.MaxLength) _roomText += c;
            }
            else if (_nameText.Length < Names.MaxLength) _nameText += c;
            UpdateScreen();
        }

        void Backspace()
        {
            if (_page == Page.Room) { if (_roomText.Length > 0) _roomText = _roomText.Substring(0, _roomText.Length - 1); }
            else if (_nameText.Length > 0) _nameText = _nameText.Substring(0, _nameText.Length - 1);
            UpdateScreen();
        }

        void Join()
        {
            var code = RoomCodes.Normalize(_roomText);
            if (code == null) { Game.Instance.ShowHud("Type a room code first", 1.5f); return; }
            Game.Instance.Net.Join(code);
        }

        void UpdateScreen()
        {
            if (_screen == null) return;
            var net = Game.Instance != null ? Game.Instance.Net : null;
            switch (_page)
            {
                case Page.Room:
                    _screen.text = $"ROOM CODE: {_roomText}_\n{(net != null ? net.Status : "")}";
                    break;
                case Page.Name:
                    _screen.text = $"NAME: {_nameText}_\n(now: {Save.Data.Name})";
                    break;
                default:
                    _screen.text = $"COLOR CODE  R{Save.Data.R} G{Save.Data.G} B{Save.Data.B}";
                    _screen.color = Save.PlayerColor;
                    return;
            }
            _screen.color = new Color(0.5f, 1f, 0.6f);
        }

        float _refresh;
        void Update()
        {
            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.5f;
            if (_page == Page.Room) UpdateScreen();
        }
    }
}
