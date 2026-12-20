using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>The lobby boards: pick a mode, vote on a map, start, settings, and the scoreboard.</summary>
    public class Lobby : MonoBehaviour
    {
        Game _game;
        WorldBoard _modeBoard, _mapBoard, _startBoard, _settingsBoard, _scoreBoard;
        GameMode _mode = GameMode.BotIsMonster;
        MapVote _vote;
        TextMesh _startStatus, _scoreText, _modeNote;
        PokeButton _startButton;
        readonly System.Random _rng = new System.Random();
        static readonly Color Soft = new Color(0.85f, 0.9f, 1f);

        public void Init(Game game)
        {
            _game = game;
            var spots = game.Map.BoardSpots;
            _modeBoard = WorldBoard.Create(spots["mode"], new Vector2(3.2f, 2.6f), "MODE");
            _mapBoard = WorldBoard.Create(spots["map"], new Vector2(2.4f, 2.6f), "MAP VOTE");
            _startBoard = WorldBoard.Create(spots["start"], new Vector2(2.6f, 2.6f), "PLAY");
            _settingsBoard = WorldBoard.Create(spots["settings"], new Vector2(2.4f, 2.2f), "SETTINGS");
            _scoreBoard = WorldBoard.Create(spots["score"], new Vector2(4f, 0.9f), "BOSCIS");
            _scoreText = _scoreBoard.ContentLabel("Welcome to Boscis!", new Vector2(0, -0.12f), 0.09f, Color.white);

            BuildModeBoard();
            BuildMapBoard();
            BuildStartBoard();
            BuildSettingsBoard();
        }

        void BuildModeBoard()
        {
            _modeBoard.Clear();
            var modes = ModeCatalog.All;
            for (int i = 0; i < modes.Count; i++)
            {
                var info = modes[i];
                int col = i % 2, row = i / 2;
                var pos = new Vector2(col == 0 ? -0.78f : 0.78f, 0.85f - row * 0.36f);
                string label = info.Playable ? info.Name : info.Name + " (soon)";
                var btn = _modeBoard.AddButton(label, pos, new Vector2(1.45f, 0.28f), () => PickMode(info));
                btn.SetStyle(!info.Playable ? "ButtonOff" : info.Mode == _mode ? "ButtonOn" : "Button");
            }
            _modeNote = _modeBoard.ContentLabel("", new Vector2(0, -1.18f), 0.06f, Soft);
        }

        void PickMode(ModeInfo info)
        {
            if (!info.Playable)
            {
                _modeNote.text = info.Name + " is coming soon!";
                return;
            }
            if (_game.Rounds.State != MonsterMode.Phase.Idle) return;
            _mode = info.Mode;
            BuildModeBoard();
            BuildMapBoard();
        }

        void BuildMapBoard()
        {
            _mapBoard.Clear();
            var maps = MapCatalog.CandidatesFor(_mode, _rng);
            _vote = new MapVote(maps.Select(m => m.Id).ToList(), _rng);
            for (int i = 0; i < maps.Count; i++)
            {
                var m = maps[i];
                var btn = _mapBoard.AddButton(m.Name, new Vector2(0, 0.7f - i * 0.45f), new Vector2(1.9f, 0.36f), null);
                btn.SetStyle("Button");
                string id = m.Id;
                PokeButton captured = btn;
                btn.OnPress = () =>
                {
                    _vote.Cast("you", id);
                    captured.SetStyle("ButtonOn");
                    captured.SetLabel(MapCatalog.Get(id).Name + "  (your vote)");
                };
            }
            int soon = MapCatalog.All.Count(m => !m.Built);
            _mapBoard.ContentLabel($"{soon} more maps coming soon:\nBackrooms, Parking Lot,\nMineshaft and more", new Vector2(0, -0.75f), 0.055f, Soft);
        }

        void BuildStartBoard()
        {
            _startBoard.Clear();
            _startButton = _startBoard.AddButton("START", new Vector2(0, 0.45f), new Vector2(1.8f, 0.7f), StartPressed);
            _startButton.SetStyle("ButtonOn");
            _startStatus = _startBoard.ContentLabel("", new Vector2(0, -0.45f), 0.065f, Soft);
            var leave = _startBoard.AddButton("LEAVE ROUND", new Vector2(0, -0.95f), new Vector2(1.6f, 0.3f), () => _game.Rounds.Leave());
            leave.SetStyle("ButtonOff");
        }

        void StartPressed()
        {
            if (_game.Rounds.State != MonsterMode.Phase.Idle) return;
            // Bots vote too.
            for (int i = 0; i < 5; i++)
                _vote.Cast("bot" + i, _vote.Candidates[_rng.Next(_vote.Candidates.Count)]);
            string map = _vote.Winner();
            _game.ShowHud($"{ModeCatalog.Get(_mode).Name} on {MapCatalog.Get(map).Name}!", 3f);
            _game.Rounds.StartRound(_mode);
            BuildMapBoard();
        }

        void BuildSettingsBoard()
        {
            _settingsBoard.Clear();
            var gore = _settingsBoard.AddButton(GoreLabel(), new Vector2(0, 0.55f), new Vector2(1.9f, 0.34f), null);
            gore.SetStyle(Settings.Gore ? "ButtonOn" : "ButtonOff");
            gore.OnPress = () =>
            {
                Settings.Gore = !Settings.Gore;
                gore.SetLabel(GoreLabel());
                gore.SetStyle(Settings.Gore ? "ButtonOn" : "ButtonOff");
            };
            var mimic = _settingsBoard.AddButton("Mimic uses my voice: soon", new Vector2(0, 0.1f), new Vector2(1.9f, 0.3f), null);
            mimic.SetStyle("ButtonOff");
            _settingsBoard.ContentLabel("Grip near a monkey's nose to rip it off.\nPoke buttons with your hand.", new Vector2(0, -0.38f), 0.05f, Soft);
            _settingsBoard.ContentLabel("Boscis v" + Application.version + "\n" + Settings.Credits, new Vector2(0, -0.8f), 0.055f, new Color(1f, 0.85f, 0.3f));
        }

        static string GoreLabel() => "Gore: " + (Settings.Gore ? "ON" : "OFF");

        void Update()
        {
            if (_game == null) return;
            var rounds = _game.Rounds;
            bool idle = rounds.State == MonsterMode.Phase.Idle;
            if (_startStatus != null)
                _startStatus.text = idle
                    ? $"Mode: {ModeCatalog.Get(_mode).Name}\nPoke START to play"
                    : rounds.Status;
            if (_scoreText != null)
                _scoreText.text = idle ? (string.IsNullOrEmpty(rounds.Status) ? "Welcome to Boscis!" : rounds.Status) : rounds.Status;
            if (_startButton != null) _startButton.Interactable = idle;
        }
    }
}
