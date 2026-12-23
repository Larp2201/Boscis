using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The computer in the lab: a desk with a big screen and a keyboard that works. Three pages.
    /// ROOM: type any code and JOIN; if nobody's in it you make it, otherwise you join your friends.
    /// NAME: your name over your head. COLOUR: how much red, green and blue you want, 1 to 10; the monkey on the desk shows it.
    /// </summary>
    public class Computer : MonoBehaviour
    {
        /// <summary>Reserved for typing with a real keyboard on PC (on-screen keys are used for now).</summary>
        public static bool Typing => false;

        enum Page { Room, Name, Color }
        Page _page = Page.Room;
        string _roomText = "", _nameText = "";
        WorldBoard _screenBoard, _board;
        TextMesh _head, _big, _small;
        Transform _doll;
        Color _dollColor;
        static readonly Color Lime = new Color(0.45f, 1f, 0.55f);

        public static Computer Build(Pose spot, Transform parent)
        {
            var go = new GameObject("Computer");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(spot.position, spot.rotation);
            var t = go.transform;
            // The desk.
            Make.Box(t, "DeskTop", new Vector3(0, 0.42f, 0.12f), new Vector3(3.5f, 0.09f, 1.25f), "Hull");
            foreach (int s in new[] { -1, 1 }) Make.Box(t, "DeskSide", new Vector3(s * 1.62f, 0.19f, 0.12f), new Vector3(0.12f, 0.38f, 1.1f), "HullDark");
            Make.Box(t, "DeskEdge", new Vector3(0, 0.42f, 0.755f), new Vector3(3.5f, 0.05f, 0.02f), "Glow", 0f, false);
            // The screen: a fat old monitor.
            Make.Box(t, "Neck", new Vector3(-0.3f, 0.66f, -0.22f), new Vector3(0.5f, 0.42f, 0.3f), "HullDark");
            Make.Box(t, "Case", new Vector3(-0.3f, 1.62f, -0.2f), new Vector3(2.5f, 1.56f, 0.5f), "Hull", 0f, true, 0.09f);
            Make.Box(t, "Hood", new Vector3(-0.3f, 1.62f, -0.42f), new Vector3(1.9f, 1.15f, 0.5f), "HullDark", 0f, false, 0.12f);
            Make.Shape(PrimitiveType.Sphere, t, "PowerLed", new Vector3(-1.38f, 0.92f, 0.06f), Vector3.one * 0.05f, "NeonGreen");
            var c = go.AddComponent<Computer>();
            c._nameText = Save.Data.Name;
            c._screenBoard = WorldBoard.Create(new Pose(t.TransformPoint(new Vector3(-0.3f, 1.64f, 0.045f)), t.rotation), new Vector2(2.24f, 1.28f), "", true, t, false);
            Make.Box(c._screenBoard.transform, "Glassy", new Vector3(0, 0, 0.058f), new Vector3(2.12f, 1.16f, 0.012f), "Screen", 0f, false, 0.004f);
            c._head = c._screenBoard.Label("", new Vector2(0, 0.42f), 0.1f, Color.white);
            c._big = c._screenBoard.Label("", new Vector2(0, 0.08f), 0.2f, Lime);
            c._small = c._screenBoard.Label("", new Vector2(0, -0.34f), 0.066f, new Color(0.7f, 0.95f, 0.8f));
            // The keyboard, tilted towards you.
            c._board = WorldBoard.Create(new Pose(t.TransformPoint(new Vector3(-0.3f, 0.79f, 0.46f)), t.rotation * Quaternion.Euler(-42f, 0, 0)), new Vector2(2.75f, 1.16f), "", true, t, false);
            // You, in the colour you picked, on a little turntable.
            Make.Shape(PrimitiveType.Cylinder, t, "Turntable", new Vector3(1.36f, 0.49f, 0.1f), new Vector3(0.58f, 0.03f, 0.58f), "HullDark");
            Make.Shape(PrimitiveType.Cylinder, t, "TurntableLight", new Vector3(1.36f, 0.525f, 0.1f), new Vector3(0.5f, 0.008f, 0.5f), "Glow");
            c._doll = new GameObject("Doll").transform;
            c._doll.SetParent(t, false);
            c._doll.localPosition = new Vector3(1.36f, 0.84f, 0.1f);
            c.Rebuild();
            return c;
        }

        void Doll()
        {
            var col = Save.PlayerColor;
            if (_doll.childCount > 0 && col == _dollColor) return;
            _dollColor = col;
            foreach (Transform old in _doll) Destroy(old.gameObject);
            var m = Looks.Monkey(col, 0.62f, Save.Data.Hat, Save.Data.Face);
            if (m != null) { m.transform.SetParent(_doll, false); Layers.SetRecursive(m, Layers.Actor); }
        }

        void Rebuild()
        {
            _board.Clear();
            string[] pages = { "ROOM CODE", "NAME", "COLOUR" };
            for (int i = 0; i < 3; i++)
            {
                var p = (Page)i;
                _board.AddButton(pages[i], new Vector2(-0.9f + i * 0.9f, 0.45f), new Vector2(0.86f, 0.18f), () => { _page = p; Rebuild(); }).SetStyle(p == _page ? "ButtonOn" : "ButtonOff");
            }
            if (_page == Page.Color) ColorKeys(); else Keyboard();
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
                _board.AddButton(ch.ToString(), new Vector2(-1.22f + col * 0.205f + row * 0.06f, 0.24f - row * 0.2f), new Vector2(0.18f, 0.17f), () => Type(ch));
            }
            _board.AddButton("DEL", new Vector2(0.46f, -0.36f), new Vector2(0.34f, 0.17f), Backspace).SetStyle("ButtonRed");
            if (_page == Page.Room)
            {
                _board.AddButton("JOIN", new Vector2(1.05f, 0.2f), new Vector2(0.5f, 0.24f), Join).SetStyle("ButtonOn");
                _board.AddButton("PUBLIC", new Vector2(1.05f, -0.07f), new Vector2(0.5f, 0.24f), () => Game.Instance.Net.JoinPublic()).SetStyle("Yellow");
                _board.AddButton("LEAVE", new Vector2(1.05f, -0.34f), new Vector2(0.5f, 0.24f), () => Game.Instance.Net.Leave()).SetStyle("ButtonRed");
            }
            else
                _board.AddButton("SAVE", new Vector2(1.05f, 0.06f), new Vector2(0.5f, 0.46f), () =>
                {
                    Save.Profile.SetName(_nameText);
                    _nameText = Save.Data.Name;
                    Sfx.Play(Sfx.Coin, _board.transform.position, 0.6f);
                    UpdateScreen();
                }).SetStyle("ButtonOn");
        }

        /// <summary>Three bars you fill up as far as you like.</summary>
        void ColorKeys()
        {
            string[] names = { "RED", "GREEN", "BLUE" }, mats = { "Red", "Green", "Blue" };
            for (int c = 0; c < 3; c++)
            {
                float y = 0.18f - c * 0.25f;
                _board.ContentLabel(names[c], new Vector2(-1.17f, y), 0.062f, Color.white);
                int now = Save.Profile.ColorLevel(c);
                for (int d = 1; d <= 10; d++)
                {
                    int channel = c, level = d;
                    _board.AddButton(d.ToString(), new Vector2(-0.84f + (d - 1) * 0.225f, y), new Vector2(0.205f, 0.21f), () => { Save.Profile.SetColorLevel(channel, level); Rebuild(); })
                        .SetStyle(d <= now ? mats[c] : "ButtonOff");
                }
            }
        }

        void Type(char c)
        {
            if (_page == Page.Room) { if (_roomText.Length < RoomCodes.MaxLength) _roomText += c; }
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
            var net = Game.Instance != null ? Game.Instance.Net : null;
            string cursor = Time.time % 1f < 0.5f ? "_" : " ";
            _big.color = Lime;
            switch (_page)
            {
                case Page.Room:
                    _head.text = "ROOM CODE";
                    _big.text = _roomText + cursor;
                    _small.text = (net != null ? net.Status : "") + "\nFriends type the same code. PUBLIC: play with anyone.";
                    break;
                case Page.Name:
                    _head.text = "YOUR NAME";
                    _big.text = _nameText + cursor;
                    _small.text = _nameText == Save.Data.Name ? "This is what everybody sees over your head." : "Press SAVE. Now it's: " + Save.Data.Name;
                    break;
                default:
                    _head.text = "YOUR COLOUR";
                    var p = Save.Profile;
                    _big.text = $"{p.ColorLevel(0)}  {p.ColorLevel(1)}  {p.ColorLevel(2)}";
                    _big.color = Color.Lerp(Save.PlayerColor, Color.white, 0.15f);
                    _small.text = "How much red, green and blue do you want?\n1 is almost nothing, 10 is all of it.";
                    break;
            }
        }

        float _refresh;
        void Update()
        {
            _doll.Rotate(0, 40f * Time.deltaTime, 0, Space.Self);
            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.5f;
            UpdateScreen();
            Doll();
        }
    }
}
