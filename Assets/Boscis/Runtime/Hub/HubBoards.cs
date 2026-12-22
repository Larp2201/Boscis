using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Everything you can press in the Hub: pick a mode and a map and START, story, your monster and ability, daily quests,
    /// settings and the secret admin room (the shop is in Shop.cs). In a public room the map board becomes the vote.
    /// </summary>
    public class HubBoards : MonoBehaviour
    {
        static GameMode _mode = GameMode.BotIsMonster; // remembered between rounds
        static string _map = "";                       // "" = surprise me
        WorldBoard _modes, _maps, _play, _story, _settings, _mods, _vip, _keypadBoard, _quests, _abilities, _monsters;
        TextMesh _playStatus, _keypadDisplay;
        Keypad _keypad;
        Transform _labDoor;
        Vector3 _doorClosed;
        static bool _doorOpen;
        string _vote = "", _voteShown = "", _questsShown = "", _picksShown = "";
        bool _wasPublic;
        float _refresh;
        static readonly Color Soft = new Color(0.85f, 0.9f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static Game G => Game.Instance;

        public static HubBoards Build(GameMap map)
        {
            var go = new GameObject("HubBoards");
            go.transform.SetParent(map.transform, false);
            var h = go.AddComponent<HubBoards>();
            h.Setup(map);
            return h;
        }

        void Setup(GameMap map)
        {
            var s = map.BoardSpots;
            Computer.Build(s["computer"], transform);
            _modes = WorldBoard.Create(s["modes"], new Vector2(3.8f, 3.0f), "1. PICK A MODE", true, transform);
            _maps = WorldBoard.Create(s["maps"], new Vector2(3.6f, 3.0f), "2. PICK A MAP", true, transform);
            _play = WorldBoard.Create(s["play"], new Vector2(3.6f, 3.0f), "3. PLAY", true, transform);
            _story = WorldBoard.Create(s["story"], new Vector2(4.2f, 3.0f), "STORY", true, transform);
            _monsters = WorldBoard.Create(s["monsters"], new Vector2(3.6f, 3.0f), "YOUR MONSTER", true, transform);
            _abilities = WorldBoard.Create(s["abilities"], new Vector2(4.2f, 2.8f), "YOUR ABILITY", true, transform);
            _quests = WorldBoard.Create(s["quests"], new Vector2(4.2f, 2.8f), "DAILY QUESTS", true, transform);
            _settings = WorldBoard.Create(s["settings"], new Vector2(4.6f, 2.8f), "SETTINGS + ABOUT", true, transform);
            Shop.Build(map, transform);
            _mods = WorldBoard.Create(s["mods"], new Vector2(3.6f, 3.4f), "ADMIN", true, transform);
            _vip = WorldBoard.Create(s["vip"], new Vector2(2.6f, 1.6f), "VIP", true, transform);
            _keypadBoard = WorldBoard.Create(s["keypad"], new Vector2(0.9f, 1.35f), "STAFF", true, transform);
            _keypadBoard.Title.characterSize *= 0.7f;

            BuildModes();
            BuildMaps();
            BuildPlay();
            BuildStory();
            BuildMonsters();
            BuildAbilities();
            BuildQuests();
            BuildSettings();
            BuildLab(s["labdoor"], ((HubMap)map).BadgeSpot);
        }

        // ------------------------------------------------------------ modes / maps / play

        bool Public => G.Net.InRoom && G.Net.Public;

        void BuildModes()
        {
            _modes.Clear();
            var modes = ModeCatalog.All.Where(m => m.Mode != GameMode.Story).ToList();
            for (int i = 0; i < modes.Count; i++)
            {
                var info = modes[i];
                int col = i % 2, row = i / 2;
                var b = _modes.AddButton(info.Name, new Vector2(col == 0 ? -0.9f : 0.9f, 0.92f - row * 0.38f), new Vector2(1.7f, 0.31f), () => { _mode = info.Mode; _map = ""; BuildModes(); BuildMaps(); });
                b.SetStyle(info.Mode == _mode ? "ButtonOn" : "Button");
            }
            _modes.ContentLabel(ModeCatalog.Get(_mode).Blurb, new Vector2(0, -1.3f), 0.06f, Soft);
        }

        void BuildMaps()
        {
            _maps.Clear();
            _wasPublic = Public;
            if (Public) { BuildVote(); return; }
            var maps = MapCatalog.AllFor(_mode);
            if (maps.Count < 2) _map = "";
            bool pick = maps.Count > 1;
            if (pick) _maps.AddButton("SURPRISE ME", new Vector2(0, 0.88f), new Vector2(3.2f, 0.32f), () => { _map = ""; BuildMaps(); }).SetStyle(_map == "" ? "ButtonOn" : "Button");
            for (int i = 0; i < maps.Count; i++)
            {
                string id = maps[i].Id;
                var at = pick ? new Vector2(i % 2 == 0 ? -0.86f : 0.86f, 0.46f - (i / 2) * 0.39f) : new Vector2(0, 0.4f);
                _maps.AddButton(maps[i].Name, at, new Vector2(pick ? 1.62f : 2.6f, 0.32f), () => { _map = id; BuildMaps(); }).SetStyle(_map == id || !pick ? "ButtonOn" : "Button");
            }
        }

        /// <summary>Public rooms: everybody votes between three maps for ten seconds.</summary>
        void BuildVote()
        {
            var r = G.Round;
            if (r.Options.Count == 0)
            {
                _maps.ContentLabel("PUBLIC ROOM\n\nEvery round starts with a vote:\na random mode, three maps,\nten seconds.", new Vector2(0, 0.1f), 0.085f, Soft);
                return;
            }
            _maps.ContentLabel("VOTE: " + ModeCatalog.Get((GameMode)Mathf.Clamp(r.Extra, 0, 11)).Name, new Vector2(0, 0.88f), 0.1f, Gold);
            for (int i = 0; i < r.Options.Count; i++)
            {
                var p = r.Options[i].Split('=');
                if (p.Length < 2 || !MapCatalog.Exists(p[0])) continue;
                string id = p[0];
                _maps.AddButton(MapCatalog.Get(id).Name + "   " + p[1], new Vector2(0, 0.4f - i * 0.52f), new Vector2(3f, 0.42f), () => { _vote = id; G.Do(new NetAct { Kind = ActKind.Vote, S = id }); }).SetStyle(_vote == id ? "ButtonOn" : "Button");
            }
        }

        void BuildPlay()
        {
            _play.Clear();
            _play.AddButton("START", new Vector2(0, 0.62f), new Vector2(3f, 0.66f), StartPressed).SetStyle("ButtonOn");
            _playStatus = _play.ContentLabel("", new Vector2(0, -0.12f), 0.085f, Soft);
            _play.AddButton("PLAY WITH ANYONE", new Vector2(-0.68f, -0.82f), new Vector2(1.95f, 0.36f), () => G.Net.JoinPublic()).SetStyle("Yellow");
            _play.AddButton("LEAVE ROOM", new Vector2(1.08f, -0.82f), new Vector2(1.2f, 0.36f), () => G.Net.Leave()).SetStyle("ButtonRed");
            _play.ContentLabel("Playing with friends? Type the same code on the computer.", new Vector2(0, -1.2f), 0.07f, Gold);
        }

        void StartPressed()
        {
            if (Public) { G.ShowHud("Public rooms start by themselves: vote on the map board!", 2.5f); return; }
            G.Do(new NetAct { Kind = ActKind.StartGame, A = (int)_mode, S = _map });
        }

        // ------------------------------------------------------------ story

        void BuildStory()
        {
            _story.Clear();
            string[] names = { "1  THE SCHOOL", "2  THE PARKING LOT", "3  THE BACKROOMS" };
            for (int i = 0; i < 3; i++)
            {
                int level = i + 1;
                bool unlocked = Save.Data.StoryUnlocked >= level;
                bool done = Save.Data.StoryCompleted >= level;
                var b = _story.AddButton(names[i] + (done ? "  (done)" : unlocked ? "" : "  (locked)"), new Vector2(0, 0.75f - i * 0.55f), new Vector2(3.6f, 0.45f), () =>
                {
                    if (Save.Data.StoryUnlocked < level) { G.ShowHud("Finish the level before it first!", 2f); return; }
                    if (Public) { G.ShowHud("Story is for private rooms and playing alone", 2f); return; }
                    G.Do(new NetAct { Kind = ActKind.StartGame, A = (int)GameMode.Story, B = level });
                });
                b.SetStyle(!unlocked ? "ButtonOff" : done ? "ButtonOn" : "Button");
            }
            _story.ContentLabel("Find everything, then escape. Alone or with friends.\nDon't get caught.", new Vector2(0, -1.0f), 0.085f, Soft);
        }

        // ------------------------------------------------------------ your monster, your ability, quests

        void BuildMonsters()
        {
            _monsters.Clear();
            var p = Save.Profile;
            for (int i = 0; i < Monsters.Pickable.Length; i++)
            {
                var info = Monsters.Get(Monsters.Pickable[i]);
                bool has = p.Has(info.Kind);
                _monsters.AddButton(info.Name + (has ? "" : "  (shop)"), new Vector2(i % 2 == 0 ? -0.86f : 0.86f, 0.86f - (i / 2) * 0.42f), new Vector2(1.62f, 0.34f), () =>
                {
                    if (!p.Has(info.Kind)) { G.ShowHud($"Locked: {ShopCatalog.For(info.Kind).Price} coins in the shop.\nFollow the yellow line!", 2.5f); return; }
                    p.Data.Monster = (int)info.Kind;
                    p.Touch();
                    G.SendPicks();
                }).SetStyle(!has ? "ButtonOff" : p.Data.Monster == (int)info.Kind ? "ButtonOn" : "Button");
            }
            _monsters.ContentLabel(Monsters.Get((MonsterKind)p.Data.Monster).Tip + "\n(for Be the Monster and Sandbox)", new Vector2(0, -1.05f), 0.075f, Soft);
        }

        void BuildAbilities()
        {
            _abilities.Clear();
            var p = Save.Profile;
            string[] what = { "6 seconds of a gun that shoots bananas", "Sends the next hit straight back", "4 seconds of being way too fast", "4 seconds of punches that send people flying" };
            for (int i = 0; i < Abilities.All.Length; i++)
            {
                var a = Abilities.All[i];
                bool has = p.Has(a);
                var item = ShopCatalog.For(a);
                float y = 0.72f - i * 0.46f;
                _abilities.AddButton(Abilities.Name(a), new Vector2(-1.15f, y), new Vector2(1.6f, 0.36f), () =>
                {
                    if (!p.Has(a)) { G.ShowHud($"Locked: {item.Price} coins in the shop.\nFollow the yellow line!", 2.5f); return; }
                    p.Data.Ability = (int)a;
                    p.Touch();
                    G.SendPicks();
                }).SetStyle(!has ? "ButtonOff" : p.Data.Ability == (int)a ? "ButtonOn" : "Button");
                _abilities.ContentLabel(has ? what[i] : $"In the shop: {item.Price} coins", new Vector2(0.88f, y), 0.066f, has ? Color.white : new Color(0.6f, 0.62f, 0.68f));
            }
            _abilities.ContentLabel("Use it in PvP, Waves and King of the Hill.\nKill with it for a finisher!", new Vector2(0, -1.12f), 0.07f, Gold);
        }

        void BuildQuests()
        {
            _quests.Clear();
            var list = Save.Profile.TodaysQuests(Game.Today);
            for (int i = 0; i < list.Count; i++)
            {
                int index = i, got = Save.Data.QuestProgress[i];
                var q = list[i];
                bool done = got >= q.Goal, claimed = Save.Data.QuestClaimed[i];
                float y = 0.7f - i * 0.55f;
                _quests.ContentLabel(q.Text, new Vector2(-0.6f, y + 0.09f), 0.09f, Color.white);
                _quests.ContentLabel($"{got} / {q.Goal}     {q.Reward} coins + {Levels.QuestXp} XP", new Vector2(-0.6f, y - 0.11f), 0.07f, done ? new Color(0.5f, 1f, 0.6f) : Soft);
                _quests.AddButton(claimed ? "DONE" : done ? "CLAIM" : "NOT YET", new Vector2(1.45f, y), new Vector2(1f, 0.36f), () =>
                {
                    int before = Save.Profile.Level, n = Save.Profile.ClaimQuest(Game.Today, index);
                    if (n <= 0) return;
                    bool up = Save.Profile.Level > before;
                    Sfx.Play(up ? Sfx.Win : Sfx.Coin, _quests.transform.position);
                    G.ShowHud($"+{n} coins, +{Levels.QuestXp} XP" + (up ? $"\nLEVEL {Save.Profile.Level}!" : ""), 2.5f);
                }).SetStyle(claimed ? "ButtonOff" : done ? "Yellow" : "Button");
            }
            var p = Save.Profile;
            int from = Levels.XpFor(p.Level), to = Levels.XpFor(p.Level + 1);
            _quests.ContentLabel(p.Level >= Levels.Max ? $"LEVEL {p.Level}" : $"LEVEL {p.Level}     {p.Data.Xp - from} / {to - from} XP", new Vector2(0, -0.92f), 0.1f, Gold);
            _quests.ContentLabel("New quests every day. You can buy levels in the shop too.", new Vector2(0, -1.18f), 0.055f, Soft);
        }

        string QuestKey() => string.Join(",", Save.Profile.TodaysQuests(Game.Today).Select((q, i) => Save.Data.QuestProgress[i] + (Save.Data.QuestClaimed[i] ? "x" : "")).ToArray()) + "|" + Save.Data.Xp;

        // ------------------------------------------------------------ settings / about

        void BuildSettings()
        {
            _settings.Clear();
            var d = Save.Data;
            Option(0, "Gore", d.Gore, () => d.Gore = !d.Gore);
            Option(1, "Shadows", d.Shadows, () => d.Shadows = !d.Shadows);
            Option(2, "Voice chat", d.Voice, () => d.Voice = !d.Voice);
            Option(3, "Snap turning (VR)", d.SnapTurn, () => d.SnapTurn = !d.SnapTurn);
            Option(4, "Mimic can copy my voice", d.MimicVoice, () => d.MimicVoice = !d.MimicVoice);
            Option(5, "Rip my own limbs", d.SelfRip, () => d.SelfRip = !d.SelfRip);
            if (d.SelfRip)
                _settings.ContentLabel(G.Player.InVR ? "Grab your nose, hand or arm with your other hand and pull. It grows back." : Controls.Phone ? "Press RIP. It grows back." : "Press X. It grows back.", new Vector2(0, 0.08f), 0.06f, Soft);
            _settings.ContentLabel("Boscis v" + Application.version + "   " + Save.Credits, new Vector2(0, -0.3f), 0.07f, Gold);
            _settings.ContentLabel(
                G.Player.InVR ? "Push the ground with your hands. Grip grabs, trigger uses, A is your ability.\nHip and shoulders: your slots. Squeeze there to take something out, let go to put it back.\nPoint at a button and pull the trigger, or poke it. Y spawn menu, hold X for the hub.\nCars: grab the wheel, right trigger drives, left trigger brakes, B gets out."
                : Controls.Phone ? "Left thumb walks, right thumb looks. Tap a button to press it.\nUSE hits and shoots, GRAB picks up, throws, rips and gets in cars.\nTOOL switches what's in your hand."
                : "WASD move, mouse look, Space jump (against a wall: climb), Shift run\nClick or E use, right-click or F grab and throw, Q ability, Tab spawn menu\n1-4 take out or put away  R next, F at a car: get in or out\nF at somebody: rip that bit off. H hub, Esc frees the mouse",
                new Vector2(0, -0.82f), 0.08f, Soft);
        }

        void Option(int i, string name, bool on, System.Action flip)
        {
            _settings.AddButton(name + (on ? ": ON" : ": OFF"), new Vector2(-1.48f + (i % 3) * 1.48f, 0.82f - (i / 3) * 0.395f), new Vector2(1.4f, 0.33f), () =>
            {
                flip();
                Save.Profile.Touch();
                G.ApplyMood();
                BuildSettings();
            }).SetStyle(on ? "ButtonOn" : "ButtonOff");
        }

        // ------------------------------------------------------------ lab: keypad door, mods, VIP

        void BuildLab(Pose doorSpot, Vector3 badgeSpot)
        {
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
            _vip.Clear();
            _vip.AddButton("TAKE THE VIP BADGE", new Vector2(0, 0.1f), new Vector2(2.2f, 0.45f), () =>
            {
                if (Save.Data.Vip) { Game.Instance.ShowHud("You're already VIP", 1.5f); return; }
                Save.Profile.SetVip(true);
                Sfx.Play(Sfx.Coin, transform.position);
                Game.Instance.ShowHud("You're VIP now! Gold badge + Gold Crown in the shop", 3f);
            }).SetStyle("Yellow");
            _vip.ContentLabel("Anyone who gets in here can take it", new Vector2(0, -0.45f), 0.06f, Soft);
            var badge = Make.Model("VipBadge", transform);
            if (badge != null)
            {
                badge.transform.position = badgeSpot;
                badge.transform.localScale = Vector3.one * 4f;
                badge.AddComponent<Spinner>().Target = badge.transform;
            }
        }

        void KeypadPress(char c)
        {
            if (_keypad.Press(c))
            {
                _doorOpen = true;
                Sfx.Play(Sfx.Door, _doorClosed);
                Game.Instance.ShowHud("You're in the admin room now.\nDon't tell anybody", 3f);
            }
            KeypadShow();
        }

        void KeypadShow() { if (_keypadDisplay != null) _keypadDisplay.text = _keypad.Unlocked ? "OPEN" : _keypad.Display.Length == 0 ? "CODE?" : _keypad.Display; }

        void BuildMods()
        {
            _mods.Clear();
            _mods.AddButton("UNLOCK EVERYTHING", new Vector2(0, 1.08f), new Vector2(3.3f, 0.42f), () =>
            {
                Save.Profile.UnlockAll();
                BuildStory();
                Sfx.Play(Sfx.Win, _mods.transform.position);
                G.ShowHud("Everything is yours: the whole shop,\nevery story level, level 50, VIP", 3.5f);
            }).SetStyle("Yellow");
            Toggle("FLY", -0.85f, 0.62f, () => Mods.Fly, v => Mods.Fly = v);
            Toggle("SPEED", 0.85f, 0.62f, () => Mods.Speed, v => Mods.Speed = v);
            Toggle("LOW GRAVITY", -0.85f, 0.2f, () => Mods.LowGravity, v => Mods.LowGravity = v);
            Toggle("CAN'T BE CAUGHT", 0.85f, 0.2f, () => Mods.Invincible, v => Mods.Invincible = v);
            Toggle("LONG ARMS (VR)", -0.85f, -0.22f, () => Save.Data.LongArms, v => { Save.Data.LongArms = v; Save.Profile.Touch(); });
            _mods.AddButton("+1000 COINS", new Vector2(0.85f, -0.22f), new Vector2(1.6f, 0.34f), () => { Save.Profile.AddBananas(1000); Sfx.Play(Sfx.Coin, _mods.transform.position); G.ShowHud("+1000 coins", 1.5f); }).SetStyle("Yellow");
            _mods.AddButton("SPAWN BRUTE", new Vector2(-0.85f, -0.64f), new Vector2(1.6f, 0.34f), () =>
            {
                if (!G.IsHost) { G.ShowHud("Only the host can do that", 1.5f); return; }
                G.Do(new NetAct { Kind = ActKind.Spawn, A = (int)MonsterKind.Brute, P = Num.N(new Vector3(0, 0, 8f)) });
                G.ShowHud("A Brute is loose in the hall!", 2f);
            }).SetStyle("ButtonRed");
            _mods.AddButton("ALL MODS OFF", new Vector2(0.85f, -0.64f), new Vector2(1.6f, 0.34f), () => { Mods.Reset(); Save.Data.LongArms = false; Save.Profile.Touch(); BuildMods(); }).SetStyle("ButtonOff");
            _mods.ContentLabel("Mods stay on until you turn them off", new Vector2(0, -1.15f), 0.06f, Soft);
        }

        void Toggle(string name, float x, float y, System.Func<bool> get, System.Action<bool> set)
        {
            var b = _mods.AddButton(name + (get() ? ": ON" : ": OFF"), new Vector2(x, y), new Vector2(1.6f, 0.34f), null);
            b.SetStyle(get() ? "ButtonOn" : "ButtonOff");
            b.OnPress = () => { set(!get()); BuildMods(); };
        }

        void Update()
        {
            if (_labDoor != null)
            {
                Vector3 target = _doorClosed + (_doorOpen ? Vector3.up * 2.6f : Vector3.zero);
                _labDoor.position = Vector3.MoveTowards(_labDoor.position, target, Time.deltaTime * 2f);
            }
            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.25f;
            string votes = Public ? string.Join("|", G.Round.Options.ToArray()) + _vote : "";
            if (votes != _voteShown || _wasPublic != Public) { _voteShown = votes; BuildMaps(); }
            string picks = Save.Data.Owned.Count + "|" + Save.Data.Ability + "|" + Save.Data.Monster;
            if (picks != _picksShown) { _picksShown = picks; BuildMonsters(); BuildAbilities(); }
            string quests = QuestKey();
            if (quests != _questsShown) { _questsShown = quests; BuildQuests(); }
            if (_playStatus == null) return;
            var net = G.Net;
            string where = net.InRoom ? net.Status : net.Busy ? net.Status : "Playing alone, bots fill in." + (net.Status.StartsWith("Not in") ? "" : "\n" + net.Status);
            string host = net.InRoom && !net.IsHost && !Public ? "\nThe host picks and presses START." : "";
            _playStatus.text = $"{ModeCatalog.Get(_mode).Name} - {(_map == "" ? "any map" : MapCatalog.Get(_map).Name)}\n{where}{host}";
        }
    }
}
