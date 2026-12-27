using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The lobby in the lab. One big screen: in your own room (or alone) pick any mode and any map, with a picture of each, and press
    /// START; in a public room vote for one of four maps, then one of four modes. Next to it the settings for the round (bots,
    /// flashlights). Your monster, ability, quests and settings are on your wrist (WristMenu); the shop is in Shop.cs.
    /// Also in here: the keypad and the secret room with the mods and the two things in glass tubes.
    /// </summary>
    public class HubBoards : MonoBehaviour
    {
        static GameMode _mode = GameMode.BotIsMonster; // remembered between rounds
        static string _map = "";                       // "" = surprise me
        WorldBoard _lobby, _rules, _mods, _keypadBoard;
        TextMesh _status, _keypadDisplay, _clock;
        Keypad _keypad;
        Transform _labDoor;
        Vector3 _doorClosed;
        static bool _doorOpen;
        string _vote = "", _shown = "", _rulesShown = "", _vatShown = "";
        float _refresh;
        readonly List<Vat> _vats = new List<Vat>();
        static readonly Color Soft = new Color(0.85f, 0.9f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static Game G => Game.Instance;

        public static HubBoards Build(GameMap map)
        {
            var go = new GameObject("HubBoards");
            go.transform.SetParent(map.transform, false);
            var h = go.AddComponent<HubBoards>();
            h.Setup((HubMap)map);
            return h;
        }

        void Setup(HubMap map)
        {
            var s = map.BoardSpots;
            Computer.Build(s["computer"], transform);
            _lobby = WorldBoard.Create(s["lobby"], new Vector2(10.4f, 3.8f), "", true, transform);
            _rules = WorldBoard.Create(s["rules"], new Vector2(4.2f, 2.7f), "NEXT ROUND", true, transform);
            Shop.Build(map, transform);
            _mods = WorldBoard.Create(s["mods"], new Vector2(3.4f, 2.6f), "THE GOOD STUFF", true, transform);
            _keypadBoard = WorldBoard.Create(s["keypad"], new Vector2(0.9f, 1.35f), "STAFF", true, transform);
            _keypadBoard.Title.characterSize *= 0.7f;
            BuildLobby();
            BuildRules();
            BuildLab(map);
        }

        bool Public => G.Net.InRoom && G.Net.Public;
        bool Boss => G.IsHost;

        // ------------------------------------------------------------ the big screen

        /// <summary>Name on top, picture under it. Press anywhere on it.</summary>
        void Card(Vector2 at, Vector2 size, string name, Texture pic, string style, string below, System.Action press)
        {
            _lobby.AddButton("", at, size, press).SetStyle(style);
            float bar = size.y * 0.17f, foot = below == null ? 0f : size.y * 0.13f, tall = size.y - bar - foot - 0.05f;
            var t = _lobby.ContentLabel(name, at + new Vector2(0, size.y * 0.5f - bar * 0.55f), 1f, Color.white);
            t.characterSize = Mathf.Min(bar * 0.62f, size.x * 0.92f / (Mathf.Max(6, name.Length) * 0.56f)) / 6.4f * 1.12f;
            t.transform.localPosition += Vector3.forward * 0.05f;
            if (below != null)
            {
                var v = _lobby.ContentLabel(below, at + new Vector2(0, -size.y * 0.5f + foot * 0.6f), foot * 0.5f, Gold);
                v.transform.localPosition += Vector3.forward * 0.05f;
            }
            _lobby.AddPicture(pic, at + new Vector2(0, (foot - bar) * 0.5f), new Vector2(size.x - 0.07f, tall));
        }

        void BuildLobby()
        {
            _lobby.Clear();
            _clock = null;
            if (Public && G.Round.Stage > 0) { BuildVote(); BuildFoot(); return; }
            if (Public)
            {
                _lobby.ContentLabel("PUBLIC ROOM", new Vector2(0, 1.0f), 0.3f, Gold);
                _clock = _lobby.ContentLabel("", new Vector2(0, 0.35f), 0.2f, Color.white);
                _lobby.ContentLabel("First everybody votes for a map: 20 seconds.\nThen for a mode: 20 seconds. Then it starts.\n\nBots or no bots, flashlights or not:\nvote on the board next to this one.", new Vector2(0, -0.5f), 0.13f, Soft);
                BuildFoot();
                return;
            }
            // Tabs, a wheel of modes, a wheel of maps, and what you're about to do to yourself.
            _group = ModeCatalog.Get(_mode).Group;
            var groups = (ModeGroup[])System.Enum.GetValues(typeof(ModeGroup));
            for (int i = 0; i < groups.Length; i++)
            {
                var g = groups[i];
                _lobby.AddButton(g.ToString().ToUpperInvariant(), new Vector2(-4.3f, 1.44f - i * 0.42f), new Vector2(1.5f, 0.36f), () =>
                {
                    if (g == _group) return;
                    _mode = ModeCatalog.In(g)[0].Mode;
                    if (_map != "" && !MapCatalog.Get(_map).Fits(_mode)) _map = "";
                    BuildLobby();
                }).SetStyle(g == _group ? "ButtonOn" : "Button");
            }
            var modes = ModeCatalog.In(_group);
            Flow.Create(_lobby, new Vector2(-0.35f, 0.92f), new Vector2(1.95f, 1.36f), modes.Select(m => new Flow.Card { Name = m.Name, Picture = ModePictures.Of(m.Mode) }).ToList(), modes.FindIndex(m => m.Mode == _mode), i =>
            {
                _mode = modes[i].Mode;
                if (_map != "" && !MapCatalog.Get(_map).Fits(_mode)) _map = "";
                _later = 0.35f;
            });
            var maps = MapCatalog.AllFor(_mode);
            var cards = maps.Select(m => new Flow.Card { Name = m.Name, Picture = ModePictures.OfMap(m.Id) }).ToList();
            if (maps.Count > 1) cards.Insert(0, new Flow.Card { Name = "Surprise me", Picture = Resources.Load<Texture2D>("Loading/surprise") });
            int extra = maps.Count > 1 ? 1 : 0;
            if (extra == 0) _map = maps[0].Id;
            Flow.Create(_lobby, new Vector2(-0.35f, -0.52f), new Vector2(1.95f, 1.36f), cards, _map == "" ? 0 : maps.FindIndex(m => m.Id == _map) + extra, i =>
            {
                _map = i < extra ? "" : maps[i - extra].Id;
                Tell();
            });
            _what = _lobby.ContentLabel("", new Vector2(4.05f, 1.42f), 0.17f, Gold);
            _tells = _lobby.ContentLabel("", new Vector2(4.05f, 0.86f), 0.085f, Color.white);
            _where = _lobby.ContentLabel("", new Vector2(4.05f, 0.02f), 0.13f, Holo.Cyan);
            Tell();
            BuildFoot();
        }

        ModeGroup _group;
        TextMesh _what, _tells, _where;
        float _later;

        /// <summary>In words what you picked, and its place big behind it all.</summary>
        void Tell()
        {
            var info = ModeCatalog.Get(_mode);
            _what.text = info.Name.ToUpperInvariant();
            _what.characterSize = Mathf.Min(0.17f, 2.15f / (info.Name.Length * 0.6f)) / 6.4f * WorldBoard.TextScale;
            _tells.text = Fold(info.Blurb, 24);
            _where.text = _map == "" ? "anywhere" : MapCatalog.Get(_map).Name;
            _lobby.Backdrop(_map == "" ? ModePictures.OfMap(MapCatalog.AllFor(_mode)[0].Id) : ModePictures.OfMap(_map));
        }

        static string Fold(string text, int wide)
        {
            string all = "", line = "";
            foreach (var w in text.Split(' '))
            {
                if (line.Length + w.Length > wide) { all += line.TrimEnd() + "\n"; line = ""; }
                line += w + " ";
            }
            return all + line.TrimEnd();
        }


        void BuildFoot()
        {
            _status = _lobby.ContentLabel("", new Vector2(-3.2f, -1.58f), 0.075f, Soft);
            if (!Public) _lobby.AddButton("START", new Vector2(-0.35f, -1.56f), new Vector2(2.6f, 0.46f), StartPressed).SetStyle("ButtonOn");
            _lobby.AddButton(Public ? "LEAVE" : "PLAY WITH ANYONE", new Vector2(2.3f, -1.6f), new Vector2(1.9f, 0.34f), () => { if (Public) G.Net.Leave(); else G.Net.JoinPublic(); }).SetStyle(Public ? "ButtonRed" : "Yellow");
            if (!Public && G.Net.InRoom) _lobby.AddButton("LEAVE ROOM", new Vector2(4.2f, -1.6f), new Vector2(1.5f, 0.34f), () => G.Net.Leave()).SetStyle("ButtonRed");
            else _lobby.ContentLabel("Monster, ability, settings:\non your wrist " + (G.Player.InVR ? "(look at your watch)" : "(press M)"), new Vector2(4.25f, -1.58f), 0.062f, Gold);
        }

        void BuildVote()
        {
            var r = G.Round;
            bool maps = r.Stage == 1;
            _clock = _lobby.ContentLabel("", new Vector2(0, 1.62f), 0.17f, Gold);
            int most = -1;
            for (int i = 0; i < r.Options.Count && i < 4; i++)
            {
                var p = r.Options[i].Split('=');
                if (p.Length < 2) continue;
                string id = p[0], votes = p[1] + (p[1] == "1" ? " vote" : " votes");
                GameMode m = GameMode.PvP;
                if (maps ? !MapCatalog.Exists(id) : !System.Enum.TryParse(id, out m)) continue;
                int n;
                if (maps && int.TryParse(p[1], out n) && n > most) { most = n; _lobby.Backdrop(ModePictures.OfMap(id)); }
                Card(new Vector2((i - (r.Options.Count - 1) * 0.5f) * 2.52f, 0.12f), new Vector2(2.4f, 2.4f), maps ? MapCatalog.Get(id).Name : ModeCatalog.Get(m).Name, maps ? ModePictures.OfMap(id) : ModePictures.Of(m),
                    _vote == id ? "ButtonOn" : "Button", votes, () => { _vote = id; G.Do(new NetAct { Kind = ActKind.Vote, S = id }); BuildLobby(); });
            }
        }

        void StartPressed()
        {
            if (!Boss) { G.ShowHud("Only the host can start it in this room", 2f); return; }
            G.Do(new NetAct { Kind = ActKind.StartGame, A = (int)_mode, S = _map });
        }

        // ------------------------------------------------------------ bots, flashlights

        void BuildRules()
        {
            _rules.Clear();
            string[] names = { "BOTS", "FLASHLIGHTS", "BOTS FIGHT BACK", "PVP IN THE LOBBY", "SANDBOX: BLOW UP BUILDINGS", "MOON GRAVITY",
                "VHS CAMERA", "LIGHTS OUT", "THICK FOG", "ONE LIFE", "TWO MONSTERS", "FLOOD" };
            int[] order = { 0, 1, 2, 3, 4, 11, 5, 6, 7, 8, 9, 10 };
            for (int n = 0; n < order.Length; n++)
            {
                int i = order[n], rule = i;
                float y = 0.86f - n % 6 * 0.315f, mid = n < 6 ? -1.02f : 1.02f;
                bool on = (G.Round.Rules & (ushort)RuleVote.Rules[i]) != 0;
                _rules.ContentLabel(names[n], new Vector2(mid, y), 0.07f, n < 6 ? Color.white : new Color(1f, 0.62f, 0.55f));
                foreach (bool yes in new[] { true, false })
                {
                    bool want = yes;
                    string label = (yes ? "ON" : "OFF") + (Public ? "   " + RuleVote.Read(G.Round.Votes, i, yes) : "");
                    _rules.AddButton(label, new Vector2(mid + (yes ? -0.44f : 0.44f), y - 0.145f), new Vector2(0.82f, 0.145f), () => G.Do(new NetAct { Kind = ActKind.Rule, A = rule, B = want ? 1 : 0 }))
                        .SetStyle(on == yes ? yes ? "ButtonOn" : "ButtonRed" : "ButtonOff");
                }
            }
            // Pipe Dreams never ends by itself: how long do you want it?
            _rules.ContentLabel("PIPE DREAMS", new Vector2(-1.45f, -1.07f), 0.07f, Color.white);
            int chosen = (G.Round.Rules & (ushort)LobbyRules.OneMinute) != 0 ? 1 : (G.Round.Rules & (ushort)LobbyRules.TwoMinutes) != 0 ? 2 : 3;
            for (int m = 1; m <= 3; m++)
            {
                int minutes = m;
                _rules.AddButton(m == 1 ? "1 MIN" : m + " MINS", new Vector2(-1.35f + m * 0.78f, -1.07f), new Vector2(0.7f, 0.15f), () =>
                {
                    G.Do(new NetAct { Kind = ActKind.Rule, A = RuleVote.Minutes, B = minutes == 1 ? 1 : 0 });
                    G.Do(new NetAct { Kind = ActKind.Rule, A = RuleVote.Minutes + 1, B = minutes == 2 ? 1 : 0 });
                }).SetStyle(m == chosen ? "ButtonOn" : "ButtonOff");
            }
            _rules.ContentLabel(Public ? "Most votes win" : Boss ? "Your room, your rules" : "The host decides", new Vector2(0, -1.24f), 0.055f, Gold);
        }

        // ------------------------------------------------------------ keypad door, mods, the two tubes

        void BuildLab(HubMap map)
        {
            var doorSpot = map.BoardSpots["labdoor"];
            _keypad = new Keypad(Save.LabCode);
            if (_doorOpen) foreach (char c in Save.LabCode) _keypad.Press(c); // stays open once you've cracked it
            _keypadDisplay = _keypadBoard.ContentLabel("", new Vector2(0, 0.38f), 0.09f, new Color(0.5f, 1f, 0.6f));
            for (int d = 1; d <= 10; d++)
            {
                int digit = d % 10;
                int idx = d - 1;
                float x = idx == 9 ? 0f : -0.25f + (idx % 3) * 0.25f;
                float y = idx == 9 ? -0.5f : 0.12f - (idx / 3) * 0.21f;
                _keypadBoard.AddButton(digit.ToString(), new Vector2(x, y), new Vector2(0.2f, 0.18f), () => KeypadPress((char)('0' + digit)));
            }
            _keypadBoard.AddButton("CLR", new Vector2(-0.25f, -0.5f), new Vector2(0.2f, 0.18f), () => { _keypad.Clear(); KeypadShow(); }).SetStyle("ButtonRed");
            KeypadShow();

            // The door: a sliding metal slab that blocks the doorway until the code is right.
            var door = Make.Box(transform, "LabDoor", doorSpot.position, new Vector3(0.2f, 2.5f, 2.2f), "HullDark");
            door.transform.rotation = Quaternion.identity;
            _labDoor = door.transform;
            _doorClosed = door.transform.position;
            if (_doorOpen) door.transform.position += Vector3.up * 2.6f;

            BuildMods();
            _vats.Add(Vat.Build(transform, map.VatSpot, "MonsterUmbra", "UMBRA", "It isn't in the dark. It is the dark.\nTorches go out near it, and where it's been\nstays black.", 1.45f, 3.7f));
            _vats.Add(Vat.Build(transform, map.SuitSpot, "AbilityIron", "IRON BOSCIS", "Suit up for 30 seconds: fly, and shoot\nlasers out of your hand. A monster you hit\nis stunned for 5 seconds.", 0.95f, 2.9f));
        }

        void KeypadPress(char c)
        {
            if (_keypad.Press(c))
            {
                _doorOpen = true;
                Sfx.Play(Sfx.Door, _doorClosed);
            }
            KeypadShow();
        }

        void KeypadShow() { if (_keypadDisplay != null) _keypadDisplay.text = _keypad.Unlocked ? "OPEN" : _keypad.Display.Length == 0 ? "CODE?" : _keypad.Display; }

        void BuildMods()
        {
            _mods.Clear();
            bool on = Save.Data.ModMenu;
            _mods.AddButton("MOD MENU ON YOUR WRIST: " + (on ? "ON" : "OFF"), new Vector2(0, 0.7f), new Vector2(3.0f, 0.46f), () =>
            {
                Save.Data.ModMenu = !Save.Data.ModMenu;
                if (!Save.Data.ModMenu) { Mods.Reset(); Save.Data.LongArms = false; }
                Save.Profile.Touch();
                G.Wrist.Close();
                BuildMods();
                Sfx.Play(Sfx.Power, _mods.transform.position);
                if (Save.Data.ModMenu) G.ShowHud("There's a MODS page on your wrist now:\nfly, long arms, low gravity, platforms...", 3f);
            }).SetStyle(on ? "ButtonOn" : "ButtonOff");
            _mods.AddButton("UNLOCK EVERYTHING", new Vector2(0, 0.2f), new Vector2(3.0f, 0.36f), WristMenu.UnlockAll).SetStyle("Yellow");
            _mods.AddButton("+1000 COINS", new Vector2(-0.77f, -0.24f), new Vector2(1.46f, 0.32f), () => { Save.Profile.AddBananas(1000); Sfx.Play(Sfx.Coin, _mods.transform.position); G.ShowHud("+1000 coins", 1.5f); }).SetStyle("Yellow");
            _mods.AddButton(Save.Data.Vip ? "YOU'RE VIP" : "TAKE THE VIP BADGE", new Vector2(0.77f, -0.24f), new Vector2(1.46f, 0.32f), () =>
            {
                if (Save.Data.Vip) return;
                Save.Profile.SetVip(true);
                Sfx.Play(Sfx.Coin, _mods.transform.position);
                G.ShowHud("You're VIP now! Gold badge + Gold Crown in the shop", 3f);
                BuildMods();
            }).SetStyle(Save.Data.Vip ? "ButtonOn" : "Button");
            _mods.AddButton("LET A BRUTE OUT", new Vector2(0, -0.66f), new Vector2(3.0f, 0.32f), () =>
            {
                if (!G.IsHost) { G.ShowHud("Only the host can do that", 1.5f); return; }
                G.Do(new NetAct { Kind = ActKind.Spawn, A = (int)MonsterKind.Brute, P = Num.N(new Vector3(0, 0, 8f)) });
            }).SetStyle("ButtonRed");
        }

        void Update()
        {
            if (_labDoor != null)
            {
                Vector3 target = _doorClosed + (_doorOpen ? Vector3.up * 2.6f : Vector3.zero);
                _labDoor.position = Vector3.MoveTowards(_labDoor.position, target, Time.deltaTime * 2f);
            }
            if (_later > 0f && (_later -= Time.deltaTime) <= 0f) BuildLobby(); // the wheel has come to a stop: other maps for this mode
            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.2f;
            var r = G.Round;
            if (r.Stage == 0) _vote = "";
            string now = Public + "|" + G.Net.InRoom + "|" + (Public ? r.Stage + string.Join("|", r.Options.ToArray()) : "") + G.Player.InVR;
            if (now != _shown) { _shown = now; BuildLobby(); }
            string rules = Public + "|" + Boss + r.Rules + r.Votes;
            if (rules != _rulesShown) { _rulesShown = rules; BuildRules(); }
            string vat = Save.Data.Owned.Count + "|" + Save.Data.Ability + "|" + Save.Data.Monster + Save.Data.Vip;
            if (vat != _vatShown) { _vatShown = vat; foreach (var v in _vats) v.Refresh(); BuildMods(); }
            if (_clock != null) _clock.text = r.Stage == 0 ? $"The vote starts in {Mathf.CeilToInt(r.Time)}" : $"VOTE FOR A {(r.Stage == 1 ? "MAP" : "MODE")}     {Mathf.CeilToInt(r.Time)}";
            if (_status == null) return;
            var net = G.Net;
            string where = net.InRoom ? net.Status : net.Busy ? net.Status : "Playing alone." + (net.Status.StartsWith("Not in") ? "\nFriends: type the same code on the computer." : "\n" + net.Status);
            _status.text = Public ? where : $"{ModeCatalog.Get(_mode).Name} - {(_map == "" ? "any map" : MapCatalog.Get(_map).Name)}\n{where}" + (net.InRoom && !Boss ? "\nThe host picks and presses START." : "");
        }
    }

    /// <summary>A big glass tube full of glowing liquid, straight out of a film, with something in it you can only get here.</summary>
    public class Vat : MonoBehaviour
    {
        string _id, _name;
        WorldBoard _board;
        Transform _inside;
        MonsterVisual _alive;
        readonly List<Transform> _bubbles = new List<Transform>();
        float _radius, _high, _t;
        string _tell;
        static Game G => Game.Instance;

        public static Vat Build(Transform parent, Pose at, string id, string name, string tell, float radius, float high)
        {
            var go = new GameObject("Vat_" + name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at.position, at.rotation);
            var v = go.AddComponent<Vat>();
            v._id = id; v._name = name; v._radius = radius; v._high = high; v._tell = tell;
            var t = go.transform;
            float glass = high - 0.9f, mid = 0.5f + glass * 0.5f;
            v.Round("Foot", 0.25f, radius + 0.18f, 0.5f, "HullDark", true);
            v.Round("FootRing", 0.5f, radius + 0.1f, 0.08f, "Yellow", false);
            v.Round("Light", 0.53f, radius * 0.92f, 0.03f, "NeonGreen", false);
            v.Round("Liquid", mid - 0.06f, radius * 0.93f, glass - 0.12f, "VatLiquid", false);
            v.Round("Glass", mid, radius, glass, "VatGlass", true);
            v.Round("Cap", high - 0.2f, radius + 0.18f, 0.4f, "HullDark", true);
            v.Round("CapRing", high - 0.42f, radius + 0.1f, 0.08f, "Yellow", false);
            v.Round("CapLight", high - 0.41f, radius * 0.9f, 0.03f, "NeonGreen", false);
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0, 45f + i * 90f, 0) * Vector3.forward;
                Make.Shape(PrimitiveType.Cylinder, t, "Strut", d * (radius + 0.07f) + Vector3.up * mid, new Vector3(0.07f, glass * 0.5f, 0.07f), "Metal");
                Make.Shape(PrimitiveType.Cylinder, t, "Hose", d * radius * 0.7f + Vector3.up * (high + 0.35f), new Vector3(0.12f, 0.4f, 0.12f), "Rubber");
            }
            v._inside = new GameObject("Inside").transform;
            v._inside.SetParent(t, false);
            v._inside.localPosition = Vector3.up * mid;
            float size = Mathf.Min(glass * 0.8f, radius * 1.75f);
            var item = ShopCatalog.Get(id);
            var look = item.Slot == Slot.Monster ? Looks.Monster((MonsterKind)item.Index, size) : Looks.Skill((Ability)item.Index, size);
            if (look != null) { look.transform.SetParent(v._inside, false); v._alive = look.GetComponentInChildren<MonsterVisual>(); }
            for (int i = 0; i < 12; i++) v._bubbles.Add(Make.Shape(PrimitiveType.Sphere, t, "Bubble", Vector3.zero, Vector3.one * (0.03f + i % 4 * 0.018f), "VatGlass").transform);
            v._board = WorldBoard.Create(new Pose(t.TransformPoint(new Vector3(0, 0.95f, radius + 0.55f)), at.rotation * Quaternion.Euler(-28f, 0, 0)), new Vector2(1.7f, 1.05f), name, true, t);
            Make.Box(t, "Stand", new Vector3(0, 0.35f, radius + 0.45f), new Vector3(0.25f, 0.7f, 0.2f), "HullDark");
            Looks.Lit(v._inside.gameObject, 0.25f);
            v.Refresh();
            v.Update();
            return v;
        }

        void Round(string name, float y, float radius, float high, string mat, bool solid)
        {
            var go = Make.Shape(PrimitiveType.Cylinder, transform, name, Vector3.up * y, new Vector3(radius * 2f, high * 0.5f, radius * 2f), mat, solid);
            if (solid) go.layer = Layers.World;
        }

        public void Refresh()
        {
            _board.Clear();
            var p = Save.Profile;
            var item = ShopCatalog.Get(_id);
            bool has = p.Owns(_id), used = has && p.Using(item);
            _board.ContentLabel(_tell, new Vector2(0, 0.07f), 0.05f, new Color(0.85f, 0.95f, 0.9f));
            _board.AddButton(used ? "YOURS" : has ? "USE IT" : "TAKE IT", new Vector2(0, -0.33f), new Vector2(1.3f, 0.26f), () =>
            {
                bool first = p.Find(_id);
                if (!p.Using(item)) p.ToggleEquip(_id);
                G.SendPicks();
                Sfx.Play(first ? Sfx.Win : Sfx.Power, transform.position);
                G.ShowHud(first ? _name + " is yours.\nYou won't find it anywhere else" : _name + " it is", 3f);
                Refresh();
            }).SetStyle(used ? "ButtonOn" : "Yellow");
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_inside == null) return;
            _inside.localPosition = new Vector3(0, 0.5f + (_high - 0.9f) * 0.5f + Mathf.Sin(_t * 0.6f) * 0.06f, 0);
            _inside.localRotation = Quaternion.Euler(Mathf.Sin(_t * 0.4f) * 4f, Mathf.Sin(_t * 0.23f) * 35f, Mathf.Cos(_t * 0.37f) * 4f);
            if (_alive != null) _alive.Animate(0f, false);
            float tall = _high - 1.1f;
            for (int i = 0; i < _bubbles.Count; i++)
            {
                float k = Mathf.Repeat(_t * (0.1f + i % 5 * 0.025f) + i * 0.37f, 1f), a = i * 2.4f + _t * 0.5f, r = _radius * (0.3f + (i * 0.17f) % 0.55f);
                _bubbles[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.58f + k * tall, Mathf.Sin(a) * r);
            }
        }
    }
}
