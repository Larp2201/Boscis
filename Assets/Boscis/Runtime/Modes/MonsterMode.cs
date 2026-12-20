using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Runs Bot is Monster (you + bots run from a bot monster) and Be the Monster (you hunt bots).
    /// </summary>
    public class MonsterMode : MonoBehaviour
    {
        public enum Phase { Idle, Countdown, Playing, Over }

        public Phase State { get; private set; } = Phase.Idle;
        public GameMode Mode { get; private set; }
        public string Status { get; private set; } = "";

        const string You = "you";
        const float CountdownSeconds = 5f, OverSeconds = 7f;

        readonly List<RunnerBot> _runners = new List<RunnerBot>();
        MonsterBot _monster;
        MonsterRound _round;
        float _timer;
        bool _playerAlive;
        Game _game;

        public void Init(Game game) => _game = game;

        public void StartRound(GameMode mode)
        {
            if (State != Phase.Idle) Cleanup();
            Mode = mode;
            var map = _game.Map;
            var player = _game.Player;
            var spawns = map.RunnerSpawns.OrderBy(_ => Random.value).ToList();

            bool botMonster = mode == GameMode.BotIsMonster;
            int bots = botMonster ? 5 : 7;
            for (int i = 0; i < bots; i++) _runners.Add(RunnerBot.Spawn(spawns[i % spawns.Count], i));

            var ids = _runners.Select(r => r.Id).ToList();
            if (botMonster)
            {
                var kind = Random.value < 0.5f ? MonsterKind.Brute : MonsterKind.Crawler;
                _monster = MonsterBot.Spawn(kind, map.MonsterSpawns[Random.Range(0, map.MonsterSpawns.Count)]);
                _monster.Frozen = true;
                ids.Add(You);
                _playerAlive = true;
                player.SetMonster(false);
                player.Teleport(spawns[bots % spawns.Count], Random.Range(0f, 360f));
            }
            else
            {
                _playerAlive = false;
                player.SetMonster(true);
                player.Teleport(map.MonsterSpawns[0], 180f);
                player.Mover.Frozen = true; // give the bots a head start
            }

            _round = new MonsterRound();
            _round.Ended += OnEnded;
            _round.Start(ids, botMonster ? 120f : 150f);
            State = Phase.Countdown;
            _timer = CountdownSeconds;
        }

        public void Leave()
        {
            if (State == Phase.Idle) return;
            Cleanup();
            Status = "You left the round.";
            _game.Player.Teleport(_game.Map.LobbySpawn.position, _game.Map.LobbySpawn.rotation.eulerAngles.y);
        }

        void Update()
        {
            switch (State)
            {
                case Phase.Countdown:
                    _timer -= Time.deltaTime;
                    Status = Mode == GameMode.BeTheMonster
                        ? $"You're the MONSTER! Hunting in {Mathf.CeilToInt(_timer)}..."
                        : $"{(_monster.Kind == MonsterKind.Brute ? "The BRUTE" : "The CRAWLER")} wakes up in {Mathf.CeilToInt(_timer)}... RUN!";
                    SteerBots();
                    if (_timer <= 0f)
                    {
                        State = Phase.Playing;
                        if (_monster != null) _monster.Frozen = false;
                        _game.Player.Mover.Frozen = false;
                    }
                    break;

                case Phase.Playing:
                    SteerBots();
                    CheckCatches();
                    if (State != Phase.Playing) break; // a catch may have ended it
                    _round.Tick(Time.deltaTime);
                    int left = _round.Alive.Count;
                    Status = $"{Mathf.CeilToInt(_round.TimeLeft)}s   Monkeys left: {left}" +
                             (Mode == GameMode.BotIsMonster && !_playerAlive ? "   (you got caught)" : "");
                    break;

                case Phase.Over:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        Cleanup();
                        _game.Player.Teleport(_game.Map.LobbySpawn.position, _game.Map.LobbySpawn.rotation.eulerAngles.y);
                    }
                    break;
            }
        }

        void SteerBots()
        {
            var player = _game.Player;
            if (Mode == GameMode.BotIsMonster && _monster != null)
            {
                foreach (var r in _runners) if (r != null && r.Alive) r.SetThreat(_monster.transform.position);
                // Monster goes for the closest living runner, you included.
                Vector3? best = null;
                float bestD = float.MaxValue;
                foreach (var r in _runners)
                {
                    if (r == null || !r.Alive) continue;
                    float d = (r.BodyCenter - _monster.transform.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = r.BodyCenter; }
                }
                if (_playerAlive)
                {
                    float d = (player.BodyPosition - _monster.transform.position).sqrMagnitude;
                    if (d < bestD) best = player.BodyPosition;
                }
                _monster.Chase(best);
            }
            else if (Mode == GameMode.BeTheMonster)
            {
                foreach (var r in _runners) if (r != null && r.Alive) r.SetThreat(player.BodyPosition);
            }
        }

        void CheckCatches()
        {
            var player = _game.Player;
            if (Mode == GameMode.BotIsMonster && _monster != null)
            {
                Vector3 reach = _monster.ReachPoint;
                float r2 = _monster.ReachRadius * _monster.ReachRadius;
                foreach (var r in _runners)
                    if (r != null && r.Alive && (r.BodyCenter - reach).sqrMagnitude < r2)
                    {
                        r.Caught(reach);
                        _round.Catch(r.Id);
                    }
                if (_playerAlive && State == Phase.Playing && (player.BodyPosition - reach).sqrMagnitude < r2)
                {
                    _playerAlive = false;
                    Gore.Splat(player.BodyPosition, Vector3.up, 50);
                    XRInputs.Buzz(UnityEngine.XR.XRNode.LeftHand, 1f, 0.4f);
                    XRInputs.Buzz(UnityEngine.XR.XRNode.RightHand, 1f, 0.4f);
                    _game.ShowHud("You got caught!", 3f);
                    _round.Catch(You);
                    if (State == Phase.Playing)
                        player.Teleport(_game.Map.LobbySpawn.position, _game.Map.LobbySpawn.rotation.eulerAngles.y);
                }
            }
            else if (Mode == GameMode.BeTheMonster)
            {
                foreach (var r in _runners)
                {
                    if (r == null || !r.Alive) continue;
                    bool touched = (r.BodyCenter - player.LeftHandVisual.position).sqrMagnitude < 0.5f * 0.5f
                                   || (r.BodyCenter - player.RightHandVisual.position).sqrMagnitude < 0.5f * 0.5f
                                   || (r.BodyCenter - player.BodyPosition).sqrMagnitude < 0.6f * 0.6f;
                    if (!touched) continue;
                    r.Caught(player.BodyPosition);
                    XRInputs.Buzz(UnityEngine.XR.XRNode.LeftHand, 0.7f, 0.15f);
                    XRInputs.Buzz(UnityEngine.XR.XRNode.RightHand, 0.7f, 0.15f);
                    _round.Catch(r.Id);
                }
            }
        }

        void OnEnded(RoundResult result)
        {
            State = Phase.Over;
            _timer = OverSeconds;
            if (_monster != null) _monster.Frozen = true;
            bool monsterWon = result.Winner == RoundWinner.Monster;
            if (Mode == GameMode.BeTheMonster)
                Status = monsterWon ? "You caught every monkey! MONSTER WINS!" : $"Time's up! {result.Survivors.Count} monkeys got away.";
            else
                Status = monsterWon ? "The monster got everyone!"
                    : result.Survivors.Contains(You) ? "You survived! MONKEYS WIN!" : $"Monkeys win! ({result.Survivors.Count} survived)";
            _game.ShowHud(Status, 5f);
        }

        void Cleanup()
        {
            foreach (var r in _runners) if (r != null) Destroy(r.gameObject);
            _runners.Clear();
            if (_monster != null) Destroy(_monster.gameObject);
            _monster = null;
            if (_round != null) _round.Ended -= OnEnded;
            _round = null;
            State = Phase.Idle;
            _game.Player.SetMonster(false);
            _game.Player.Mover.Frozen = false;
        }
    }
}
