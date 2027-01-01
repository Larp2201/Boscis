using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// The control room of the submarine. One screen: in your own room (or alone) pick any mode and any map, with a picture of each, and press
    /// START; in a public room vote for one of four maps, then one of four modes. Next to it the settings for the round. In the bay: the locker,
    /// where the packages turn into better gear. Your monster and your settings are on your wrist (WristMenu).
    /// </summary>
    public class HubBoards : MonoBehaviour
    {
        static GameMode _mode = GameMode.BotIsMonster; // remembered between rounds
        static string _map = "";                       // "" = surprise me
        static int _level;                             // The Way Out: which level you start in
        WorldBoard _lobby, _rules, _locker;
        TextMesh _status, _clock;
        string _vote = "", _shown = "", _rulesShown = "", _lockerShown = "";
        float _refresh;
        static readonly Color Soft = new Color(0.8f, 0.82f, 0.85f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        static Game G => Game.Instance;

        public static HubBoards Build(SubMap map)
        {
            var go = new GameObject("HubBoards");
            go.transform.SetParent(map.transform, false);
            var h = go.AddComponent<HubBoards>();
            h.Setup(map);
            return h;
        }

        static WorldBoard Small(Pose at, Vector2 size, string title, Transform parent, float scale)
        {
            var b = WorldBoard.Create(at, size, title, true, parent);
            b.transform.localScale = Vector3.one * scale;
            return b;
        }

        void Setup(SubMap map)
        {
            var s = map.BoardSpots;
            Computer.Build(s["computer"], transform);
            PeelCam.Home(s["camera"]);
            _lobby = Small(s["lobby"], new Vector2(10.4f, 3.8f), "", transform, 0.52f);
            _rules = Small(s["rules"], new Vector2(4.2f, 2.7f), "SETTINGS", transform, 0.5f);
            _locker = Small(s["locker"], new Vector2(3.6f, 2.5f), "LOCKER", transform, 0.55f);
            BuildLobby();
            BuildRules();
            BuildLocker();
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

        bool WayOutPicked => _mode == GameMode.Backrooms;

        void BuildLobby()
        {
            _lobby.Clear();
            _clock = null;
            if (Public && G.Round.Stage > 0) { BuildVote(); BuildFoot(); return; }
            if (Public)
            {
                _lobby.ContentLabel("PUBLIC ROOM", new Vector2(0, 1.0f), 0.3f, Gold);
                _clock = _lobby.ContentLabel("", new Vector2(0, 0.35f), 0.2f, Color.white);
                _lobby.ContentLabel("First everybody votes for a map: 20 seconds.\nThen for a mode: 20 seconds. Then it starts.", new Vector2(0, -0.55f), 0.13f, Soft);
                BuildFoot();
                return;
            }
            // First a mode, then a map: one shelf at a time. The second one only has what goes with the first.
            _covers = null;
            var info = ModeCatalog.Get(_mode);
            foreach (bool second in new[] { false, true })
            {
                bool two = second;
                _lobby.AddButton(two ? WayOutPicked ? "2  LEVEL" : "2  MAP" : "1  MODE", new Vector2(two ? -3.15f : -4.4f, 1.63f), new Vector2(1.18f, 0.3f), () => { if (_step == two) return; _step = two; BuildLobby(); })
                    .Forward(0.86f).SetStyle(two == _step ? "ButtonOn" : "Button");
            }
            List<Covers.Card> cards;
            int now;
            System.Action<int> pick, take;
            if (!_step)
            {
                var modes = ((ModeGroup[])System.Enum.GetValues(typeof(ModeGroup))).SelectMany(g => ModeCatalog.In(g)).ToList();
                cards = modes.Select(m => new Covers.Card { Name = m.Name, Picture = ModePictures.Of(m.Mode) }).ToList();
                now = modes.FindIndex(m => m.Mode == _mode);
                pick = i => { Choose(modes[i].Mode); Tell(); };
                take = i => { _step = true; BuildLobby(); };
            }
            else if (WayOutPicked)
            {
                // Any level, whether you got there by yourself or not.
                cards = WayOut.Stops.Select(x => new Covers.Card { Name = x.Level, Picture = ModePictures.OfMap(x.Map) }).ToList();
                now = _level;
                pick = i => { _level = i; Tell(); };
                take = null;
            }
            else
            {
                var maps = MapCatalog.AllFor(_mode);
                cards = maps.Select(m => new Covers.Card { Name = m.Name, Picture = ModePictures.OfMap(m.Id) }).ToList();
                int extra = maps.Count > 1 ? 1 : 0;
                if (extra > 0) cards.Insert(0, new Covers.Card { Name = "Surprise me", Picture = Resources.Load<Texture2D>("Loading/surprise") });
                else _map = maps[0].Id; // there's only one it can be
                now = _map == "" ? 0 : maps.FindIndex(m => m.Id == _map) + extra;
                pick = i => { _map = i < extra ? "" : maps[i - extra].Id; Tell(); };
                take = null;
                _lobby.ContentLabel(info.Name.ToUpperInvariant() + (maps.Count == 1 ? "   only here" : "   " + maps.Count + " maps"), new Vector2(1.9f, 1.63f), 0.12f, Gold);
            }
            _covers = Covers.Create(_lobby, new Vector2(0, 0.28f), new Vector2(1.5f, 2.16f), cards, now, pick, take);
            _what = _lobby.ContentLabel("", new Vector2(0, -1.05f), 0.17f, Gold);
            _tells = _lobby.ContentLabel("", new Vector2(0, -1.3f), 0.085f, Color.white);
            foreach (var t in new[] { _what, _tells }) t.transform.localPosition += Vector3.forward * 0.86f;
            Tell();
            BuildFoot();
        }

        bool _step;           // false: picking a mode, true: picking its map
        Covers _covers;
        TextMesh _what, _tells;

        /// <summary>Another mode: a map it can't be played on goes back to "surprise me".</summary>
        void Choose(GameMode mode)
        {
            _mode = mode;
            var maps = MapCatalog.AllFor(mode);
            if (maps.Count == 1) _map = maps[0].Id;
            else if (_map != "" && !MapCatalog.Get(_map).Fits(mode)) _map = "";
        }

        /// <summary>In words what you picked, and its place big behind it all.</summary>
        void Tell()
        {
            var info = ModeCatalog.Get(_mode);
            var stop = WayOut.At(_level);
            bool level = _step && WayOutPicked;
            string big = level ? stop.Level + "   " + stop.Name : _step ? _map == "" ? "Surprise me" : MapCatalog.Get(_map).Name : info.Name;
            _what.text = big.ToUpperInvariant();
            _what.characterSize = 0.17f / 6.4f * WorldBoard.TextScale;
            _tells.text = level ? stop.Goal : info.Blurb;
            _lobby.Backdrop(ModePictures.OfMap(WayOutPicked ? stop.Map : _map == "" ? MapCatalog.AllFor(_mode)[0].Id : _map));
        }

        void BuildFoot()
        {
            _status = _lobby.ContentLabel("", new Vector2(-3.7f, -1.63f), 0.068f, Soft);
            if (!Public)
            {
                // Only one map it can be? Then there's nothing to choose any more.
                bool ready = _step || !WayOutPicked && MapCatalog.AllFor(_mode).Count == 1;
                if (!ready) _lobby.AddButton("NEXT", new Vector2(1.0f, -1.64f), new Vector2(1.5f, 0.38f), () => { _step = true; BuildLobby(); }).SetStyle("Button");
                _lobby.AddButton("START", new Vector2(ready ? 0f : -0.9f, -1.64f), new Vector2(ready ? 2.6f : 2.1f, 0.38f), StartPressed).SetStyle("ButtonOn");
            }
            _lobby.AddButton(Public ? "LEAVE" : "PLAY WITH ANYONE", new Vector2(2.85f, -1.64f), new Vector2(1.8f, 0.3f), () => { if (Public) G.Net.Leave(); else G.Net.JoinPublic(); }).SetStyle(Public ? "ButtonRed" : "Button");
            if (!Public && G.Net.InRoom) _lobby.AddButton("LEAVE ROOM", new Vector2(4.4f, -1.64f), new Vector2(1.5f, 0.34f), () => G.Net.Leave()).SetStyle("ButtonRed");
            else _lobby.ContentLabel("Monster and settings:\non your wrist " + (G.Player.InVR ? "(look at your watch)" : "(press M)"), new Vector2(4.42f, -1.63f), 0.05f, Gold);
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
                GameMode m = GameMode.BotIsMonster;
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
            G.Do(new NetAct { Kind = ActKind.StartGame, A = (int)_mode, B = WayOutPicked ? _level : 0, S = WayOutPicked ? WayOut.At(_level).Map : _map });
        }

        // ------------------------------------------------------------ the settings of a round

        static readonly string[] RuleNames = { "BOTS", "FLASHLIGHTS", "BOTS FIGHT BACK", "VHS CAMERA", "LIGHTS OUT", "THICK FOG", "ONE LIFE", "TWO MONSTERS" };

        void BuildRules()
        {
            _rules.Clear();
            for (int i = 0; i < RuleNames.Length; i++)
            {
                int rule = i;
                float y = 0.78f - i % 4 * 0.38f, mid = i < 4 ? -1.02f : 1.02f;
                bool on = (G.Round.Rules & (ushort)RuleVote.Rules[i]) != 0;
                var t = _rules.ContentLabel(RuleNames[i], new Vector2(mid - 0.92f, y), 0.07f, Color.white);
                t.anchor = TextAnchor.MiddleLeft;
                // One switch: press it and it's the other way round. In a public room that's your vote.
                string label = (on ? "ON" : "OFF") + (Public ? "  " + RuleVote.Read(G.Round.Votes, i, true) + ":" + RuleVote.Read(G.Round.Votes, i, false) : "");
                _rules.AddButton(label, new Vector2(mid + 0.68f, y), new Vector2(0.52f, 0.26f), () => G.Do(new NetAct { Kind = ActKind.Rule, A = rule, B = on ? 0 : 1 })).SetStyle(on ? "ButtonOn" : "ButtonOff");
            }
            // Pipe Dreams never ends by itself: how long do you want it?
            _rules.ContentLabel("PIPE DREAMS", new Vector2(-1.45f, -0.92f), 0.07f, Color.white);
            int chosen = (G.Round.Rules & (ushort)LobbyRules.OneMinute) != 0 ? 1 : (G.Round.Rules & (ushort)LobbyRules.TwoMinutes) != 0 ? 2 : 3;
            for (int m = 1; m <= 3; m++)
            {
                int minutes = m;
                _rules.AddButton(m == 1 ? "1 MIN" : m + " MINS", new Vector2(-1.35f + m * 0.78f, -0.92f), new Vector2(0.7f, 0.22f), () =>
                {
                    G.Do(new NetAct { Kind = ActKind.Rule, A = RuleVote.Minutes, B = minutes == 1 ? 1 : 0 });
                    G.Do(new NetAct { Kind = ActKind.Rule, A = RuleVote.Minutes + 1, B = minutes == 2 ? 1 : 0 });
                }).SetStyle(m == chosen ? "ButtonOn" : "ButtonOff");
            }
            _rules.ContentLabel(Public ? "Most votes win" : Boss ? "Your room, your rules" : "The host decides", new Vector2(0, -1.2f), 0.055f, Gold);
        }

        // ------------------------------------------------------------ the locker

        /// <summary>One row for each kind of gear: what you have now, and the next one up.</summary>
        void BuildLocker()
        {
            _locker.Clear();
            var p = Save.Profile;
            var kinds = new[] { Slot.Tank, Slot.Bag, Slot.Fins, Slot.Lamp };
            string[] names = { "AIR", "NET", "FINS", "LAMP" };
            for (int i = 0; i < kinds.Length; i++)
            {
                var all = ShopCatalog.Of(kinds[i]).ToList();
                float y = 0.72f - i * 0.45f;
                _locker.ContentLabel(names[i], new Vector2(-1.5f, y), 0.085f, Gold);
                float wide = 2.7f / all.Count;
                for (int k = 0; k < all.Count; k++)
                {
                    var item = all[k];
                    bool own = p.Owns(item.Id), next = k > 0 && !own && p.Owns(all[k - 1].Id);
                    _locker.AddButton(item.Name + "\n" + (own ? "yours" : item.Price + " coins"), new Vector2(-1.1f + wide * (k + 0.5f), y), new Vector2(wide - 0.06f, 0.4f), () =>
                    {
                        if (own) { G.ShowHud(item.Tip, 2f); return; }
                        if (!next) { G.ShowHud("First the one before it", 1.5f); return; }
                        if (p.Buy(item.Id) != BuyResult.Bought) { G.ShowHud("Not enough coins.\nBring in more packages", 2f); return; }
                        Sfx.Play(Sfx.Coin, _locker.transform.position);
                        G.ShowHud(item.Name + ":\n" + item.Tip, 2.5f);
                        BuildLocker();
                    }).SetStyle(own ? "ButtonOn" : next && p.Data.Coins >= item.Price ? "Yellow" : "ButtonOff");
                }
            }
            _locker.ContentLabel(p.Data.Coins + " COINS", new Vector2(0, -1.08f), 0.12f, Gold);
        }

        void Update()
        {
            _refresh -= Time.deltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.2f;
            var r = G.Round;
            if (r.Stage == 0) _vote = "";
            string now = Public + "|" + G.Net.InRoom + "|" + (Public ? r.Stage + string.Join("|", r.Options.ToArray()) : "") + G.Player.InVR;
            if (now != _shown) { _shown = now; BuildLobby(); }
            string rules = Public + "|" + Boss + r.Rules + r.Votes;
            if (rules != _rulesShown) { _rulesShown = rules; BuildRules(); }
            string mine = Save.Data.Owned.Count + "|" + Save.Data.Coins;
            if (mine != _lockerShown) { _lockerShown = mine; BuildLocker(); }
            if (_clock != null) _clock.text = r.Stage == 0 ? $"The vote starts in {Mathf.CeilToInt(r.Time)}" : $"VOTE FOR A {(r.Stage == 1 ? "MAP" : "MODE")}     {Mathf.CeilToInt(r.Time)}";
            if (_status == null) return;
            var net = G.Net;
            string where = net.InRoom ? net.Status : net.Busy ? net.Status : "Playing alone." + (net.Status.StartsWith("Not in") ? "\nFriends: type the same code on the computer." : "\n" + net.Status);
            _status.text = Public ? where : $"{ModeCatalog.Get(_mode).Name} - {(WayOutPicked ? WayOut.At(_level).Level : _map == "" ? "any map" : MapCatalog.Get(_map).Name)}\n{where}" + (net.InRoom && !Boss ? "\nThe host picks and starts." : "");
        }
    }
}
