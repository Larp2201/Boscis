using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Everything interactive in the Hub: mode/map/play boards, story, settings/about, shop, lab.</summary>
    public class HubBoards : MonoBehaviour
    {
        GameMode _mode = GameMode.BotIsMonster;
        MapVote _vote;
        WorldBoard _modes, _maps, _play, _story, _settings, _shop, _mods, _vip, _keypadBoard;
        TextMesh _playStatus, _shopBananas, _keypadDisplay;
        Keypad _keypad;
        Transform _labDoor;
        Vector3 _doorClosed;
        bool _doorOpen;
        readonly System.Random _rng = new System.Random();
        static readonly Color Soft = new Color(0.85f, 0.9f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);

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
            _modes = WorldBoard.Create(s["modes"], new Vector2(3.8f, 3.0f), "MODES", true, transform);
            _maps = WorldBoard.Create(s["maps"], new Vector2(3.6f, 3.0f), "MAP VOTE", true, transform);
            _play = WorldBoard.Create(s["play"], new Vector2(3.6f, 3.0f), "PLAY", true, transform);
            _story = WorldBoard.Create(s["story"], new Vector2(4.2f, 3.0f), "STORY", true, transform);
            _settings = WorldBoard.Create(s["settings"], new Vector2(4.6f, 2.8f), "SETTINGS + ABOUT", true, transform);
            _shop = WorldBoard.Create(s["shop"], new Vector2(4.6f, 3.4f), "SHOP", true, transform);
            _mods = WorldBoard.Create(s["mods"], new Vector2(3.6f, 3.0f), "MOD MENU", true, transform);
            _vip = WorldBoard.Create(s["vip"], new Vector2(2.6f, 1.6f), "VIP", true, transform);
            _keypadBoard = WorldBoard.Create(s["keypad"], new Vector2(0.9f, 1.35f), "LAB", true, transform);
            _keypadBoard.Title.characterSize *= 0.7f;

            BuildModes();
            BuildMaps();
            BuildPlay();
            BuildStory();
            BuildSettings();
            BuildShop();
            BuildLab(s["labdoor"]);
        }

        // ------------------------------------------------------------ modes / maps / play

        void BuildModes()
        {
            _modes.Clear();
            var modes = ModeCatalog.All.Where(m => m.Mode != GameMode.Story).ToList();
            for (int i = 0; i < modes.Count; i++)
            {
                var info = modes[i];
                int col = i % 2, row = i / 2;
                var b = _modes.AddButton(info.Playable ? info.Name : info.Name + " (soon)", new Vector2(col == 0 ? -0.9f : 0.9f, 0.95f - row * 0.4f),
                                         new Vector2(1.7f, 0.32f), () => PickMode(info));
                b.SetStyle(!info.Playable ? "ButtonOff" : info.Mode == _mode ? "ButtonOn" : "Button");
            }
        }

        void PickMode(ModeInfo info)
        {
            if (!info.Playable) { Game.Instance.ShowHud(info.Name + " is coming soon!", 2f); return; }
            _mode = info.Mode;
            BuildModes();
            BuildMaps();
        }

        void BuildMaps()
        {
            _maps.Clear();
            var maps = MapCatalog.CandidatesFor(_mode, _rng);
            _vote = new MapVote(maps.Select(m => m.Id).ToList(), _rng);
            for (int i = 0; i < maps.Count; i++)
            {
                string id = maps[i].Id;
                var b = _maps.AddButton(maps[i].Name, new Vector2(0, 0.75f - i * 0.5f), new Vector2(2.6f, 0.4f), null);
                b.OnPress = () =>
                {
                    _vote.Cast("you", id);
                    BuildMapsKeepVote(id);
                };
            }
            _maps.ContentLabel("Poke a map to vote\nMore maps coming soon", new Vector2(0, -1.0f), 0.065f, Soft);
        }

        void BuildMapsKeepVote(string voted)
        {
            _maps.Clear();
            for (int i = 0; i < _vote.Candidates.Count; i++)
            {
                string id = _vote.Candidates[i];
                string mapId = id;
                var b = _maps.AddButton(MapCatalog.Get(id).Name + (id == voted ? "  (your vote)" : ""), new Vector2(0, 0.75f - i * 0.5f), new Vector2(2.6f, 0.4f), null);
                b.SetStyle(id == voted ? "ButtonOn" : "Button");
                b.OnPress = () => { _vote.Cast("you", mapId); BuildMapsKeepVote(mapId); };
            }
            _maps.ContentLabel("Poke a map to vote\nMore maps coming soon", new Vector2(0, -1.0f), 0.065f, Soft);
        }

        void BuildPlay()
        {
            _play.Clear();
            _play.AddButton("START", new Vector2(0, 0.55f), new Vector2(2.4f, 0.8f), StartPressed).SetStyle("ButtonOn");
            _playStatus = _play.ContentLabel("", new Vector2(0, -0.35f), 0.075f, Soft);
            _play.ContentLabel("PC: H = back to the Hub", new Vector2(0, -1.05f), 0.06f, Gold);
        }

        void StartPressed()
        {
            for (int i = 0; i < 5; i++) _vote.Cast("bot" + i, _vote.Candidates[_rng.Next(_vote.Candidates.Count)]);
            string map = _vote.Winner();
            Game.Instance.StartMode(_mode, map);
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
                    if (Save.Data.StoryUnlocked < level) { Game.Instance.ShowHud("Finish the level before it first!", 2f); return; }
                    Game.Instance.StartStory(level);
                });
                b.SetStyle(!unlocked ? "ButtonOff" : done ? "ButtonOn" : "Button");
            }
            _story.ContentLabel("Do every objective, then escape.\nDon't get caught.", new Vector2(0, -1.0f), 0.07f, Soft);
        }

        // ------------------------------------------------------------ settings / about

        void BuildSettings()
        {
            _settings.Clear();
            var gore = _settings.AddButton(GoreLabel(), new Vector2(-1.15f, 0.8f), new Vector2(2.0f, 0.38f), null);
            gore.SetStyle(Save.Gore ? "ButtonOn" : "ButtonOff");
            gore.OnPress = () => { Save.Gore = !Save.Gore; gore.SetLabel(GoreLabel()); gore.SetStyle(Save.Gore ? "ButtonOn" : "ButtonOff"); };
            var mimic = _settings.AddButton("Mimic voice: soon", new Vector2(1.15f, 0.8f), new Vector2(2.0f, 0.38f), null);
            mimic.SetStyle("ButtonOff");
            _settings.ContentLabel("ABOUT\nBoscis v" + Application.version + "   " + Save.Credits, new Vector2(0, 0.25f), 0.075f, Gold);
            _settings.ContentLabel("Play in your browser (PC or Quest, no install):\n" + Save.WebUrl, new Vector2(0, -0.25f), 0.065f, Soft);
            _settings.AddButton("OPEN BROWSER VERSION", new Vector2(0, -0.68f), new Vector2(3.4f, 0.32f), () => Application.OpenURL(Save.WebUrl)).SetStyle("Button");
            _settings.ContentLabel("PC: WASD move, mouse look, Space jump, Shift run, click use, right-click grab,\n1 hands 2 pickaxe 3 spawn gun, Q spawn menu, H hub, Esc frees the mouse",
                                   new Vector2(0, -1.12f), 0.05f, Soft);
        }

        static string GoreLabel() => "Gore: " + (Save.Gore ? "ON" : "OFF");

        // ------------------------------------------------------------ shop

        void BuildShop()
        {
            _shop.Clear();
            _shopBananas = _shop.ContentLabel("", new Vector2(0, 1.25f - 0.32f), 0.09f, Gold);
            var items = ShopCatalog.All;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                float y = 0.62f - i * 0.36f;
                _shop.ContentLabel($"{item.Name}{(item.VipOnly ? " (VIP)" : "")}", new Vector2(-1.3f, y), 0.07f, Color.white);
                bool owned = Save.Profile.Owns(item.Id);
                bool equipped = Save.Data.Hat == item.Id || Save.Data.Face == item.Id;
                string label = owned ? (equipped ? "TAKE OFF" : "WEAR") : $"BUY {item.Price}";
                var b = _shop.AddButton(label, new Vector2(1.2f, y), new Vector2(1.5f, 0.3f), () => ShopPress(item));
                b.SetStyle(owned ? (equipped ? "ButtonOn" : "Button") : Save.Data.Bananas >= item.Price ? "Yellow" : "ButtonOff");
            }
            _shop.ContentLabel("Earn bananas: story levels and the mine", new Vector2(0, -1.5f), 0.06f, Soft);
            UpdateBananas();
        }

        void ShopPress(ShopItem item)
        {
            if (Save.Profile.Owns(item.Id)) Save.Profile.ToggleEquip(item.Id);
            else
            {
                var r = Save.Profile.Buy(item.Id);
                switch (r)
                {
                    case BuyResult.Bought: Sfx.Play(Sfx.Coin, transform.position); Save.Profile.ToggleEquip(item.Id); Game.Instance.ShowHud("Bought " + item.Name + "!", 2f); break;
                    case BuyResult.NotEnoughBananas: Game.Instance.ShowHud("Not enough bananas", 1.5f); break;
                    case BuyResult.VipOnly: Game.Instance.ShowHud("VIP only - find the lab...", 2f); break;
                }
            }
            BuildShop();
        }

        void UpdateBananas() { if (_shopBananas != null) _shopBananas.text = "Bananas: " + Save.Data.Bananas; }

        // ------------------------------------------------------------ lab: keypad door, mods, VIP

        void BuildLab(Pose doorSpot)
        {
            _keypad = new Keypad(Save.LabCode);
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
            var door = Make.Box(transform, "LabDoor", doorSpot.position, new Vector3(0.2f, 2.5f, 2.5f), "Metal");
            door.transform.rotation = Quaternion.identity;
            _labDoor = door.transform;
            _doorClosed = door.transform.position;

            BuildMods();
            _vip.Clear();
            _vip.AddButton("TAKE THE VIP BADGE", new Vector2(0, 0.1f), new Vector2(2.2f, 0.45f), () =>
            {
                if (Save.Data.Vip) { Game.Instance.ShowHud("You're already VIP", 1.5f); return; }
                Save.Profile.SetVip(true);
                Sfx.Play(Sfx.Coin, transform.position);
                Game.Instance.ShowHud("You're VIP now! Gold badge + Gold Crown in the shop", 3f);
                BuildShop();
            }).SetStyle("Yellow");
            _vip.ContentLabel("Anyone who gets in here can take it", new Vector2(0, -0.45f), 0.06f, Soft);
            var badge = Make.Model("VipBadge", transform);
            if (badge != null)
            {
                badge.transform.position = new Vector3(20f, 1.3f, 15f);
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
                Game.Instance.ShowHud("Lab unlocked!", 2f);
            }
            KeypadShow();
        }

        void KeypadShow() { if (_keypadDisplay != null) _keypadDisplay.text = _keypad.Unlocked ? "OPEN" : _keypad.Display.Length == 0 ? "CODE?" : _keypad.Display; }

        void BuildMods()
        {
            _mods.Clear();
            Toggle("FLY", -0.85f, 0.85f, () => Mods.Fly, v => Mods.Fly = v);
            Toggle("SPEED", 0.85f, 0.85f, () => Mods.Speed, v => Mods.Speed = v);
            Toggle("LOW GRAVITY", -0.85f, 0.4f, () => Mods.LowGravity, v => Mods.LowGravity = v);
            Toggle("CAN'T BE CAUGHT", 0.85f, 0.4f, () => Mods.Invincible, v => Mods.Invincible = v);
            _mods.AddButton("+1000 BANANAS", new Vector2(-0.85f, -0.05f), new Vector2(1.6f, 0.34f), () => { Save.Profile.AddBananas(1000); BuildShop(); Game.Instance.ShowHud("+1000 bananas", 1.5f); }).SetStyle("Yellow");
            _mods.AddButton("UNLOCK STORY", new Vector2(0.85f, -0.05f), new Vector2(1.6f, 0.34f), () => { Save.Profile.UnlockAllStory(); BuildStory(); Game.Instance.ShowHud("All story levels unlocked", 1.5f); });
            _mods.AddButton("SPAWN BRUTE", new Vector2(-0.85f, -0.5f), new Vector2(1.6f, 0.34f), () =>
            {
                var m = MonsterBot.Spawn(MonsterKind.Brute, new Vector3(0, 0, 8f));
                m.transform.SetParent(Game.Instance.Map.transform, true);
                Game.Instance.ShowHud("A Brute appeared in the plaza!", 2f);
            }).SetStyle("ButtonRed");
            _mods.AddButton("ALL MODS OFF", new Vector2(0.85f, -0.5f), new Vector2(1.6f, 0.34f), () => { Mods.Reset(); BuildMods(); }).SetStyle("ButtonOff");
            _mods.ContentLabel("Mods stay on until you turn them off", new Vector2(0, -1.05f), 0.06f, Soft);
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
            UpdateBananas();
            if (_playStatus != null)
            {
                string net = Game.Instance.Net.InRoom ? $"\nRoom {Game.Instance.Net.Code}: {Game.Instance.Net.PlayerCount} players" : "";
                _playStatus.text = $"Mode: {ModeCatalog.Get(_mode).Name}{net}";
            }
        }
    }
}
