using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>Base for what's running on the current map. Destroyed when the map changes.</summary>
    public abstract class ModeController : MonoBehaviour
    {
        protected Game G => Game.Instance;
        protected PlayerRig Player => Game.Instance.Player;
        public virtual string Name => "";
        public virtual void Begin() { }

        protected bool PlayerCaughtBy(MonsterBot m)
        {
            if (Mods.Invincible || m == null) return false;
            float r = m.ReachRadius;
            return (Player.BodyPosition - m.ReachPoint).sqrMagnitude < r * r || (Player.HeadPosition - m.ReachPoint).sqrMagnitude < r * r * 0.8f;
        }

        protected void Gotcha(MonsterBot m)
        {
            Gore.Burst(Player.BodyPosition, Vector3.up + (Player.BodyPosition - m.transform.position).normalized, 70);
            Sfx.Play(Sfx.Splat, Player.HeadPosition);
            XRInputs.Buzz(XRNode.LeftHand, 1f, 0.4f);
            XRInputs.Buzz(XRNode.RightHand, 1f, 0.4f);
        }
    }

    /// <summary>Free roam (Hub, or following the host's map online).</summary>
    public class FreeRoam : ModeController { }

    /// <summary>
    /// Bot is Monster: you + 5 bots survive 2 minutes against the Brute or the Crawler (the Statue in the Backrooms).
    /// Be the Monster: you hunt 7 bots in 2.5 minutes with your hands.
    /// </summary>
    public class MonsterMode : ModeController
    {
        public enum Phase { Countdown, Playing, Over }
        public Phase State { get; private set; } = Phase.Countdown;
        public GameMode Mode;

        const string You = "you";
        readonly List<RunnerBot> _runners = new List<RunnerBot>();
        MonsterBot _monster;
        MonsterRound _round;
        float _timer = 5f;
        bool _playerAlive;

        public override string Name => ModeCatalog.Get(Mode).Name;

        public override void Begin()
        {
            var map = G.Map;
            var spawns = map.RunnerSpawns.OrderBy(_ => Random.value).ToList();
            bool botMonster = Mode == GameMode.BotIsMonster;
            int bots = botMonster ? 5 : 7;
            for (int i = 0; i < bots; i++)
            {
                var b = RunnerBot.Spawn(spawns[i % spawns.Count], i);
                b.transform.SetParent(transform, true);
                _runners.Add(b);
            }
            var ids = _runners.Select(r => r.Id).ToList();
            if (botMonster)
            {
                var kind = map.Id == "backrooms" ? MonsterKind.Statue : Random.value < 0.5f ? MonsterKind.Brute : MonsterKind.Crawler;
                _monster = MonsterBot.Spawn(kind, map.MonsterSpawns[Random.Range(0, map.MonsterSpawns.Count)]);
                _monster.transform.SetParent(transform, true);
                _monster.Frozen = true;
                ids.Add(You);
                _playerAlive = true;
                Player.Teleport(spawns[bots % spawns.Count], Random.Range(0f, 360f));
            }
            else
            {
                Player.SetMonster(true);
                Player.Teleport(map.MonsterSpawns[0], 180f);
                Player.Mover.Frozen = true;
            }
            _round = new MonsterRound();
            _round.Ended += OnEnded;
            _round.Start(ids, botMonster ? 120f : 150f);
        }

        void OnDestroy()
        {
            if (Player != null) { Player.SetMonster(false); Player.Mover.Frozen = false; }
        }

        void Update()
        {
            switch (State)
            {
                case Phase.Countdown:
                    _timer -= Time.deltaTime;
                    G.SetObjective(Mode == GameMode.BeTheMonster
                        ? $"You're the MONSTER! Hunting in {Mathf.CeilToInt(_timer)}..."
                        : $"The {_monster.Kind.ToString().ToUpper()} wakes up in {Mathf.CeilToInt(_timer)}... RUN!");
                    Steer();
                    if (_timer <= 0f)
                    {
                        State = Phase.Playing;
                        if (_monster != null) _monster.Frozen = false;
                        Player.Mover.Frozen = false;
                    }
                    break;
                case Phase.Playing:
                    Steer();
                    Catches();
                    if (State != Phase.Playing) break;
                    _round.Tick(Time.deltaTime);
                    G.SetObjective($"{Mathf.CeilToInt(_round.TimeLeft)}s   Monkeys left: {_round.Alive.Count}" +
                                   (Mode == GameMode.BotIsMonster && !_playerAlive ? "   (you got caught)" : ""));
                    break;
                case Phase.Over:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) G.GoHub();
                    break;
            }
        }

        void Steer()
        {
            if (Mode == GameMode.BotIsMonster && _monster != null)
            {
                foreach (var r in _runners) if (r != null && r.Alive) r.SetThreat(_monster.transform.position);
                Vector3? best = null;
                float bestD = float.MaxValue;
                foreach (var r in _runners)
                {
                    if (r == null || !r.Alive) continue;
                    float d = (r.BodyCenter - _monster.transform.position).sqrMagnitude;
                    if (d < bestD) { bestD = d; best = r.BodyCenter; }
                }
                if (_playerAlive && !Mods.Invincible && (Player.BodyPosition - _monster.transform.position).sqrMagnitude < bestD) best = Player.BodyPosition;
                _monster.Chase(best);
            }
            else if (Mode == GameMode.BeTheMonster)
                foreach (var r in _runners) if (r != null && r.Alive) r.SetThreat(Player.BodyPosition);
        }

        void Catches()
        {
            if (Mode == GameMode.BotIsMonster && _monster != null)
            {
                Vector3 reach = _monster.ReachPoint;
                float r2 = _monster.ReachRadius * _monster.ReachRadius;
                foreach (var r in _runners)
                    if (r != null && r.Alive && (r.BodyCenter - reach).sqrMagnitude < r2) { r.Caught(reach); _round.Catch(r.Id); }
                if (_playerAlive && State == Phase.Playing && PlayerCaughtBy(_monster))
                {
                    _playerAlive = false;
                    Gotcha(_monster);
                    G.ShowHud("You got caught!", 3f);
                    _round.Catch(You);
                    if (State == Phase.Playing) Player.Teleport(G.Map.Spawn.position, G.Map.Spawn.rotation.eulerAngles.y);
                }
            }
            else if (Mode == GameMode.BeTheMonster)
            {
                foreach (var r in _runners)
                {
                    if (r == null || !r.Alive) continue;
                    bool touched = (r.BodyCenter - Player.LeftHandVisual.position).sqrMagnitude < 0.55f * 0.55f
                                   || (r.BodyCenter - Player.RightHandVisual.position).sqrMagnitude < 0.55f * 0.55f
                                   || (r.BodyCenter - Player.BodyPosition).sqrMagnitude < 0.7f * 0.7f;
                    if (!touched) continue;
                    r.Caught(Player.BodyPosition);
                    XRInputs.Buzz(XRNode.RightHand, 0.7f, 0.15f);
                    _round.Catch(r.Id);
                }
            }
        }

        void OnEnded(RoundResult result)
        {
            State = Phase.Over;
            _timer = 7f;
            if (_monster != null) _monster.Frozen = true;
            bool monsterWon = result.Winner == RoundWinner.Monster;
            string msg;
            int reward = 0;
            if (Mode == GameMode.BeTheMonster)
            {
                msg = monsterWon ? "You caught every monkey! MONSTER WINS!" : $"Time's up! {result.Survivors.Count} monkeys got away.";
                reward = 10 + (7 - result.Survivors.Count) * 5;
            }
            else
            {
                bool survived = result.Survivors.Contains(You);
                msg = monsterWon ? "The monster got everyone!" : survived ? "You survived! MONKEYS WIN!" : $"Monkeys win! ({result.Survivors.Count} survived)";
                reward = survived ? 40 : 10;
            }
            Save.Profile.AddBananas(reward);
            G.ShowHud($"{msg}\n+{reward} bananas", 6f);
            G.SetObjective(msg);
        }
    }

    /// <summary>
    /// Story: level 1 School, 2 Parking Lot, 3 Backrooms. Collect the objective items, then reach the exit.
    /// A monster hunts you; get caught and the level restarts.
    /// </summary>
    public class StoryMode : ModeController
    {
        public int Level;
        Objectives _objectives;
        readonly List<MonsterBot> _monsters = new List<MonsterBot>();
        readonly List<StoryItem> _items = new List<StoryItem>();
        readonly Dictionary<string, int> _need = new Dictionary<string, int>();
        readonly Dictionary<string, int> _got = new Dictionary<string, int>();
        string _exitObjective;
        GameObject _exitMarker;
        float _restartTimer = -1f, _winTimer = -1f;
        readonly List<Vector3> _targets = new List<Vector3>(1);

        public override string Name => "Story " + Level;

        public override void Begin()
        {
            var map = G.Map;
            var spots = map.ItemSpots.OrderBy(_ => Random.value).ToList();
            int s = 0;
            System.Action<string, string, int> collect = (objective, kind, count) =>
            {
                _need[objective] = count;
                _got[objective] = 0;
                for (int i = 0; i < count && s < spots.Count; i++, s++)
                {
                    var item = StoryItem.Spawn(kind, spots[s], transform);
                    item.Objective = objective;
                    _items.Add(item);
                }
            };
            switch (Level)
            {
                case 1:
                    collect("Find 3 homework pages", "Page", 3);
                    collect("Find the office key", "Key", 1);
                    _exitObjective = "Escape through the front doors";
                    Monster(MonsterKind.Brute, map.MonsterSpawns[0]);
                    break;
                case 2:
                    collect("Find the car keys", "Key", 1);
                    collect("Find the gas can", "GasCan", 1);
                    collect("Find the car battery", "Battery", 1);
                    _exitObjective = "Get to the red getaway car";
                    Monster(MonsterKind.Crawler, map.MonsterSpawns[0]);
                    break;
                default:
                    collect("Find 4 bottles of almond water", "Bottle", 4);
                    _exitObjective = "Find the EXIT";
                    Monster(MonsterKind.Statue, map.MonsterSpawns[0]);
                    Monster(MonsterKind.Crawler, map.MonsterSpawns[1]);
                    break;
            }
            var names = _need.Keys.ToList();
            names.Add(_exitObjective);
            _objectives = new Objectives(names);
            Player.Teleport(map.Spawn.position, map.Spawn.rotation.eulerAngles.y);
            ShowObjective();
            G.ShowHud($"STORY {Level}: {(Level == 1 ? "THE SCHOOL" : Level == 2 ? "THE PARKING LOT" : "THE BACKROOMS")}\nDon't get caught!", 4f);
        }

        void Monster(MonsterKind kind, Vector3 at)
        {
            var m = MonsterBot.Spawn(kind, at);
            m.transform.SetParent(transform, true);
            _monsters.Add(m);
        }

        public void Collected(StoryItem item)
        {
            string o = item.Objective;
            _items.Remove(item);
            _got[o]++;
            Sfx.Play(Sfx.Coin, Player.HeadPosition, 0.8f);
            if (_got[o] >= _need[o]) _objectives.Complete(o);
            if (_objectives.DoneCount == _need.Count && _exitMarker == null)
            {
                // Everything collected: the exit lights up.
                _exitMarker = new GameObject("ExitMarker");
                _exitMarker.transform.SetParent(transform, false);
                _exitMarker.transform.position = G.Map.Exit.position;
                var ring = Make.Shape(PrimitiveType.Cylinder, _exitMarker.transform, "Ring", Vector3.up * 0.02f, new Vector3(2.2f, 0.02f, 2.2f), "ButtonOn");
                var beam = Make.Shape(PrimitiveType.Cylinder, _exitMarker.transform, "Beam", Vector3.up * 3f, new Vector3(0.15f, 3f, 0.15f), "Highlight");
                G.ShowHud("Everything found! " + _exitObjective + "!", 3f);
                foreach (var m in _monsters) if (m != null) m.Chase(Player.BodyPosition); // they know where you are now...
                Invoke(nameof(ReleaseMonsters), 4f);
            }
            ShowObjective();
        }

        void ReleaseMonsters() { foreach (var m in _monsters) if (m != null) m.Chase(null); }

        void ShowObjective()
        {
            var lines = new List<string>();
            foreach (var n in _objectives.Names)
            {
                bool done = _objectives.IsDone(n);
                string count = _need.ContainsKey(n) && _need[n] > 1 ? $" ({_got[n]}/{_need[n]})" : "";
                if (n == _exitObjective && _objectives.DoneCount < _need.Count) continue;
                lines.Add((done ? "[x] " : "[ ] ") + n + count);
            }
            G.SetObjective(string.Join("\n", lines));
        }

        void Update()
        {
            if (_winTimer >= 0f)
            {
                _winTimer -= Time.deltaTime;
                if (_winTimer < 0f) G.GoHub();
                return;
            }
            if (_restartTimer >= 0f)
            {
                _restartTimer -= Time.deltaTime;
                if (_restartTimer < 0f) G.StartStory(Level);
                return;
            }
            _targets.Clear();
            _targets.Add(Player.BodyPosition);
            foreach (var m in _monsters)
            {
                if (m == null) continue;
                m.Hunt(_targets);
                if (PlayerCaughtBy(m))
                {
                    Gotcha(m);
                    G.ShowHud("You got caught!\nTrying again...", 3f);
                    foreach (var mm in _monsters) if (mm != null) mm.Frozen = true;
                    _restartTimer = 3f;
                    return;
                }
            }
            // Items: walk into them or grab them.
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var it = _items[i];
                if (it == null) { _items.RemoveAt(i); continue; }
                Vector3 p = it.transform.position;
                if ((p - Player.BodyPosition).sqrMagnitude < 1.1f * 1.1f || (p - Player.LeftHandVisual.position).sqrMagnitude < 0.3f
                    || (p - Player.RightHandVisual.position).sqrMagnitude < 0.3f)
                {
                    Collected(it);
                    Destroy(it.gameObject);
                }
            }
            if (_exitMarker != null)
            {
                Vector3 e = G.Map.Exit.position;
                Vector3 d = Player.BodyPosition - e;
                d.y = 0;
                if (d.magnitude < 1.8f) Win();
            }
        }

        void Win()
        {
            _objectives.Complete(_exitObjective);
            int reward = Level == 1 ? 50 : Level == 2 ? 75 : 150;
            Save.Profile.CompleteStory(Level);
            Save.Profile.AddBananas(reward);
            foreach (var m in _monsters) if (m != null) m.Frozen = true;
            Sfx.Play(Sfx.Coin, Player.HeadPosition);
            G.ShowHud($"LEVEL {Level} COMPLETE!\n+{reward} bananas" + (Level < 3 ? $"\nLevel {Level + 1} unlocked" : "\nYou beat the story!"), 6f);
            G.SetObjective("Level complete!");
            _winTimer = 6f;
        }
    }

    /// <summary>A glowing story item you collect by walking into it.</summary>
    public class StoryItem : MonoBehaviour
    {
        public string Objective;
        Vector3 _base;

        public static StoryItem Spawn(string kind, Vector3 at, Transform parent)
        {
            var go = new GameObject("Item_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = at + Vector3.up * 0.35f;
            switch (kind)
            {
                case "Page": Make.Shape(PrimitiveType.Cube, go.transform, "Page", Vector3.zero, new Vector3(0.21f, 0.3f, 0.01f), "PaintWhite"); break;
                case "Key":
                    Make.Shape(PrimitiveType.Cylinder, go.transform, "Ring", new Vector3(0, 0.06f, 0), new Vector3(0.08f, 0.01f, 0.08f), "Gold").transform.localRotation = Quaternion.Euler(90, 0, 0);
                    Make.Shape(PrimitiveType.Cube, go.transform, "Blade", new Vector3(0, -0.05f, 0), new Vector3(0.025f, 0.16f, 0.01f), "Gold");
                    break;
                case "GasCan": Make.Shape(PrimitiveType.Cube, go.transform, "Can", Vector3.zero, new Vector3(0.25f, 0.3f, 0.15f), "Red"); break;
                case "Battery": Make.Shape(PrimitiveType.Cube, go.transform, "Battery", Vector3.zero, new Vector3(0.3f, 0.2f, 0.2f), "Black"); break;
                default:
                    Make.Shape(PrimitiveType.Cylinder, go.transform, "Bottle", Vector3.zero, new Vector3(0.09f, 0.12f, 0.09f), "PaintWhite");
                    Make.Shape(PrimitiveType.Cylinder, go.transform, "Cap", new Vector3(0, 0.14f, 0), new Vector3(0.05f, 0.02f, 0.05f), "Blue");
                    break;
            }
            // Glow ring so it's easy to spot
            Make.Shape(PrimitiveType.Cylinder, go.transform, "Glow", new Vector3(0, -0.3f, 0), new Vector3(0.45f, 0.005f, 0.45f), "Highlight");
            var item = go.AddComponent<StoryItem>();
            item._base = go.transform.position;
            return item;
        }

        void Update()
        {
            transform.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
            transform.position = _base + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.06f;
        }
    }

    /// <summary>Sandbox: the town, the spawn gun, a few monkeys wandering about.</summary>
    public class SandboxMode : ModeController
    {
        public override string Name => "Sandbox";
        public override void Begin()
        {
            Player.Teleport(G.Map.Spawn.position, 0f);
            for (int i = 0; i < 4; i++)
            {
                var b = RunnerBot.Spawn(G.Map.RunnerSpawns[i % G.Map.RunnerSpawns.Count], i, wander: true);
                b.transform.SetParent(transform, true);
            }
            Player.Tools.Equip(ToolKind.SpawnGun);
            G.SetObjective("SANDBOX: " + (Player.InVR ? "Y = spawn menu, trigger = shoot, B = switch tool" : "Q = spawn menu, click = shoot, 1/2/3 = tools"));
        }

        void OnDestroy()
        {
            foreach (var go in SpawnGun.Spawned) if (go != null) Destroy(go);
            SpawnGun.Spawned.Clear();
        }
    }
}
