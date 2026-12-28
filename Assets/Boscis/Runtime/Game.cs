using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Builds and runs the whole game from code: you, the current map, the current mode, multiplayer and the HUD.
    ///
    /// How online play fits together: one player is the host. The host's machine runs the mode (<see cref="Mode"/>), the bots
    /// and the props. Everybody (host included, and you when you play alone) asks for things with <see cref="Do"/> and
    /// shows things to everyone with <see cref="Emit"/>. The host answers with orders (<see cref="Obey"/>), and tells
    /// everyone the state of the round (<see cref="Round"/>), which <see cref="View"/> draws.
    /// Playing alone is simply being the host of an empty room, so every mode is written once.
    /// </summary>
    public class Game : MonoBehaviour
    {
        /// <summary>Heartbeats, whispers, jump scares, and the sound of the place you're in.</summary>
        public Dread Dread { get; private set; }
        public static Game Instance { get; private set; }
        public GameMap Map { get; private set; }
        public PlayerRig Player { get; private set; }
        public NetSession Net { get; private set; }
        /// <summary>The rules of what's being played. Only the host has one.</summary>
        public ModeController Mode { get; private set; }
        /// <summary>Draws the round for you: water, hill, timers, costumes. Everybody has one.</summary>
        public ModeView View { get; private set; }
        public WorldInfo World { get; private set; }
        public RoundInfo Round { get; private set; } = new RoundInfo();
        /// <summary>Real players, you first. Only right on the host.</summary>
        public readonly List<Actor> People = new List<Actor>();
        public LocalActor Me { get; private set; }

        /// <summary>The menu on your wrist.</summary>
        public WristMenu Wrist { get; private set; }
        /// <summary>What the room (or you, in your own) decided about the next round: bots, flashlights.</summary>
        public LobbyRules Rules = LobbyRules.Usual;

        public bool IsHost => Net == null || !Net.InRoom || Net.IsHost;
        public int MyId => Net != null && Net.InRoom ? Net.MyId : 0;
        public GameMode? Playing => World.Mode < 0 ? (GameMode?)null : (GameMode)World.Mode;
        /// <summary>Did they vote for this, for the round that's on?</summary>
        public bool Voted(LobbyRules rule) => World.Mode >= 0 && ((LobbyRules)World.Rules & rule) != 0;
        /// <summary>Chess pieces shoot from their square while the others move.</summary>
        public bool CanShootFrozen => Playing == GameMode.ChessBattle && Round.Phase == RoundPhase.Playing;

        Light _sun;
        public Light Sun => _sun;
        TextMesh _hud, _objective;
        float _hudTimer, _hubHold, _leaveAsk;
        byte _serial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            new GameObject("Boscis").AddComponent<Game>();
        }

        void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Layers.Setup();
            Time.fixedDeltaTime = 1f / 72f;
            Application.targetFrameRate = Application.platform == RuntimePlatform.WebGLPlayer ? -1 : 120;
            Application.runInBackground = true; // so a friend's game doesn't freeze when the host looks at another tab
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.None;
            _sun.transform.SetParent(transform, false);
        }

        void Start()
        {
            Player = PlayerRig.Create(Vector3.zero, 0f);
            Player.transform.SetParent(transform, true);
            Net = gameObject.AddComponent<NetSession>();
            gameObject.AddComponent<Voice>();
            gameObject.AddComponent<Pace>();
            Horde.Begin(transform);
            Dread = gameObject.AddComponent<Dread>();
            gameObject.AddComponent<Music>();
            Wrist = gameObject.AddComponent<WristMenu>();
            Me = new LocalActor(Player, 0);
            People.Add(Me);
            _hud = Make.Text(Player.Camera.transform, "", new Vector3(0, -0.12f, 0.9f), 0.032f, Color.white);
            _objective = Make.Text(Player.Camera.transform, "", new Vector3(-0.42f, 0.27f, 0.95f), 0.022f, new Color(1f, 0.92f, 0.6f), TextAnchor.UpperLeft);
            _objective.alignment = TextAlignment.Left;
            _hud.gameObject.layer = _objective.gameObject.layer = Layers.HudOnly;
            Make.AlwaysOnTop(_hud);
            Make.AlwaysOnTop(_objective);
            StartCoroutine(Begin());
        }

        /// <summary>The web page keeps its buttons off until the first picture is on screen: before that nothing here (or in WebXR) can take orders.</summary>
        System.Collections.IEnumerator Begin()
        {
            // The browser has its own page with the head while it loads; the headset gets it here, before the lab is built.
            float show = Page.Here ? 0.1f : 1.5f;
            Loading.Show(Player.Camera.transform, show);
            for (float t = 0f; t < show; t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;
            // The lab, a piece per picture, so the bar moves.
            if (!Page.Here)
            {
                var lab = GameMap.CreateSlowly("hub", out _ready);
                while (lab.MoveNext()) { Loading.Bar(lab.Current); yield return null; }
                Loading.Bar(1f);
                yield return null;
            }
            GoHub();
            ShowHud("Welcome to Boscis!\nPush the ground with your hands to move.", 6f);
            yield return null;
            yield return null;
            Debug.Log("[Boscis] ready");
            Page.Ready();
        }

        // ------------------------------------------------------------ maps and modes (host)

        GameMap _ready;
        bool _leaving;

        /// <summary>Through a portal: everybody sees it open, and then the map is there.</summary>
        public void Travel(GameMode mode, string mapId)
        {
            if (_leaving || !IsHost) { if (!IsHost) StartMode(mode, mapId); return; }
            if (!MapCatalog.Exists(mapId) || !MapCatalog.Get(mapId).Fits(mode)) mapId = MapCatalog.CandidatesFor(mode, new System.Random())[0].Id;
            StartCoroutine(Leave(mode, mapId));
        }

        System.Collections.IEnumerator Leave(GameMode mode, string mapId, int level = -1)
        {
            _leaving = true;
            byte from = _serial;
            Emit(new NetAct { Kind = ActKind.Fx, A = 26, S = mapId });
            yield return new WaitForSeconds(Portal.Swallow);
            _leaving = false;
            if (_serial == from && IsHost) { if (mode == GameMode.Backrooms && level >= 0) StartBackrooms(level); else if (mode == GameMode.War && level > 0) StartWorld(mapId, (int)mode, level); else StartMode(mode, mapId); }
            else Portal.Arrive();
        }

        /// <summary>THE WAY OUT: everybody falls into this level.</summary>
        public void Deeper(int level) { if (!_leaving && IsHost) StartCoroutine(Leave(GameMode.Backrooms, WayOut.At(level).Map, level)); }
        /// <summary>From the general's table to the field, and back.</summary>
        public void ToBattle(string map) { if (!_leaving && IsHost) StartCoroutine(Leave(GameMode.War, map, 1)); }
        public void ToTable() => StartWorld("warroom", (int)GameMode.General, 0);
        public void StartBackrooms(int level) { level = WayOut.Clamp(level); StartWorld(WayOut.At(level).Map, (int)GameMode.Backrooms, level); }

        public void GoHub() => StartWorld("hub", -1, 0);

        public void StartMode(GameMode mode, string mapId)
        {
            if (mode == GameMode.Story) { StartStory(Mathf.Clamp(Save.Data.StoryUnlocked, 1, 3)); return; }
            if (mode == GameMode.Backrooms) { StartBackrooms(Save.Data.WayOut); return; }
            if (!MapCatalog.Exists(mapId) || !MapCatalog.Get(mapId).Fits(mode)) mapId = MapCatalog.CandidatesFor(mode, new System.Random())[0].Id;
            StartWorld(mapId, (int)mode, 0);
        }

        public void StartStory(int level)
        {
            level = Mathf.Clamp(level, 1, 3);
            StartWorld(MapCatalog.StoryLevels[level - 1], (int)GameMode.Story, level);
        }

        void StartWorld(string map, int mode, int level)
        {
            if (!IsHost) { ShowHud("Only the host can start a game in this room", 2f); return; }
            _serial++;
            if (_serial == 0) _serial = 1;
            var info = new WorldInfo { Serial = _serial, Map = map, Mode = mode, Level = level, Rules = (ushort)Rules, Seed = UnityEngine.Random.Range(1, 1 << 30) };
            Net.SendWorld(info);
            LoadWorld(info);
            foreach (var a in People) a.Arrive(Map.Spawn);
            Mode = ModeController.Create(info);
            Mode.Begin();
        }

        /// <summary>Everybody: tear down the old map and build the new one.</summary>
        public void LoadWorld(WorldInfo info)
        {
            // Switch the old map and mode off right away (Destroy only happens at the end of the frame),
            // so the new map's monsters can't latch onto the old map's walking grid.
            if (Mode != null) { Mode.gameObject.SetActive(false); Destroy(Mode.gameObject); }
            Mode = null;
            if (View != null) { View.gameObject.SetActive(false); Destroy(View.gameObject); }
            View = null;
            Player.RightGrab.Drop();
            Player.LeftGrab.Drop();
            NetThing.Clear();
            // From the lab to somebody else's lab (you joined a room, they left it): it's the same one, no need to build it again.
            bool same = Map != null && Map is HubMap && info.Map == "hub" && World.Map == "hub";
            if (same)
            {
                var boards = Map.GetComponentInChildren<HubBoards>(true);
                if (boards != null) { boards.gameObject.SetActive(false); Destroy(boards.gameObject); }
            }
            else
            {
                if (Map != null) { Map.gameObject.SetActive(false); Destroy(Map.gameObject); }
                Map = null;
            }
            SetObjective("");

            World = info;
            _serial = info.Serial;
            Round = new RoundInfo();
            GameMap.Garaged = info.Mode == (int)GameMode.Sandbox || info.Mode == (int)GameMode.OpenWorld;
            Stills.Keep = info.Mode == (int)GameMode.Sandbox && (info.Rules & (ushort)LobbyRules.Destroy) != 0 && MapCatalog.Breaks(info.Map);
            Flood.Expect(Voted(LobbyRules.Flood) && Flood.Suits(info.Mode));
            if (same) { }
            else if (_ready != null && info.Map == "hub") Map = _ready;
            else { if (_ready != null) Destroy(_ready.gameObject); Map = GameMap.Create(info.Map); }
            _ready = null;
            if (!same) Pace.NewMap();
            if (Voted(LobbyRules.Moon) && Map.Gravity >= 1f) Physics.gravity *= 0.3f;
            Map.Lights.ForMode(info.Mode < 0 ? (GameMode?)null : (GameMode)info.Mode, info.Map);
            ApplyMood();
            Dread.NewWorld();
            Tape.Show(Voted(LobbyRules.Vhs));
            Rush.Refresh(Player);
            PeelCam.Travel(info.Map == "hub");
            Wrist.Close();
            Player.SetDead(false);
            Player.FreshStart();
            Player.SpeedScale = 1f;
            Player.Flying = false;
            Player.AbilitiesOn = false;
            Player.Ability.Reset();
            Player.Avatar.SetCostume(0, false);
            Player.Avatar.SetTint(null);
            Player.Avatar.Heal();
            bool playing = info.Mode >= 0;
            // In the hub the pickaxe is on the rack at the mine; other maps with ore hand you yours.
            Player.Tools.NewWorld(Inventory.SlotsFor(Playing), Playing == GameMode.Sandbox, Map.AllowPickaxe && info.Map != "hub" && (!playing || Playing == GameMode.Sandbox));
            if (Player.Tools.HasPickaxe) OreSack.Wear();
            Player.Tools.LabGuns();
            Player.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);
            Net.WorldChanged();
            View = ModeView.Create(info);
            if (info.Map == "hub") HubBoards.Build(Map);
            if (Portal.Up) Portal.Arrive();
            else Loading.Show(Player.Camera.transform, 0.45f); // while the new map settles
            Debug.Log($"[Boscis] world {info.Map} mode {info.Mode}");
        }

        public void ApplyMood() { if (Film.On) return; Palette.Cook(Save.Cheese); if (Map != null) Map.ApplyMood(Player.Camera, _sun); }

        /// <summary>The host's round state, on every machine.</summary>
        public void HearRound(RoundInfo r)
        {
            Round = r;
            if (Map != null && Map.Lights.Cycle && !IsHost) Map.Lights.SetClock(r.Clock);
            if (View != null) View.Hear(r);
        }

        public void Respawn()
        {
            if (Map != null) Player.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);
        }

        /// <summary>Out of the map: back to where you last stood, or else to the nearest start point.</summary>
        public void Fell()
        {
            // Here the ground is the end of you: the host sees you lying there. (Should it not, then after a while it's as anywhere else.)
            if (Player.Dead) return;
            if (Map.Deadly && World.Mode >= 0)
            {
                if (Time.time - _below > 3f) _hit = Time.time;
                _below = Time.time;
                if (Time.time - _hit < 2f) return;
            }
            Vector3 at, me = Player.HeadPosition;
            bool again = Time.time - _fell < 4f; // straight down again: not there, then
            _fell = Time.time;
            if (again || !Player.LastStood(out at))
            {
                at = Map.Spawn.position;
                float best = again ? float.MinValue : (new Vector2(at.x - me.x, at.z - me.z)).sqrMagnitude;
                foreach (var s in Map.RunnerSpawns)
                {
                    float d = (new Vector2(s.x - me.x, s.z - me.z)).sqrMagnitude;
                    if (d < best) { best = d; at = s; }
                }
            }
            if (Map.Loops && Map.RunnerSpawns.Count > 0)
            {
                // Under the floor is the ceiling of another room.
                at = Map.RunnerSpawns[UnityEngine.Random.Range(0, Map.RunnerSpawns.Count)] + Vector3.up * 1.1f;
            }
            Debug.Log($"[Boscis] fell out of {World.Map} at {me:F1}, back to {at:F1}");
            Player.Teleport(at + Vector3.up * 0.05f, Player.Camera.transform.eulerAngles.y);
        }
        float _fell = -99f, _below = -99f, _hit;

        // ------------------------------------------------------------ who's who

        /// <summary>A player or bot by id (host only).</summary>
        public Actor FindActor(int id)
        {
            foreach (var p in People) if (p.Id == id) return p;
            var t = NetThing.Get(id);
            var bot = t != null ? t.GetComponent<RunnerBot>() : null;
            return bot != null ? bot.Actor : null;
        }

        /// <summary>Anybody's monkey by id, on any machine.</summary>
        public MonkeyAvatar AvatarOf(int id)
        {
            if (id == MyId) return Player.Avatar;
            if (id < 1000) { var p = Net.Remote(id); return p != null ? p.Avatar : null; }
            var t = NetThing.Get(id);
            return t == null ? null : t.Avatar != null ? t.Avatar : t.Look != null ? t.Look.Monkey : null;
        }

        public ActorInfo? InfoOf(int id)
        {
            foreach (var a in Round.Actors) if (a.Id == id) return a;
            return null;
        }

        /// <summary>The network tells us who's here; the host's mode hears about it too.</summary>
        public void PlayerJoined(RemotePlayer p)
        {
            var a = new RemoteActor(p);
            People.Add(a);
            if (Mode != null) Mode.Join(a);
            ShowHud("A monkey joined!", 1.5f);
        }

        public void PlayerLeft(int id)
        {
            var a = People.Find(x => x.Id == id && x != Me);
            if (a == null) return;
            People.Remove(a);
            if (Mode != null) Mode.Leave(a);
            ShowHud(a.Name + " left", 1.5f);
        }

        /// <summary>Entered or left a room: back to a fresh hub that we run ourselves, unless a host is about to tell us otherwise.</summary>
        public void RoomChanged()
        {
            People.RemoveAll(p => p != Me);
            Me = new LocalActor(Player, MyId);
            People.Clear();
            People.Add(Me);
            if (IsHost) GoHub();
        }

        // ------------------------------------------------------------ asking, telling, obeying

        /// <summary>Ask the host to do something (or do it right away if that's you).</summary>
        public void Do(NetAct a)
        {
            a.From = MyId;
            if (IsHost) Request(a);
            else Net.SendAct(0, a);
        }

        /// <summary>Show everybody something.</summary>
        public void Emit(NetAct a)
        {
            a.From = MyId;
            Fx.Show(a);
            Net.Broadcast(a);
            Overhear(a);
        }

        /// <summary>Host: things that make a racket bring whoever hunts by ear.</summary>
        public void Overhear(NetAct a)
        {
            if (Mode == null || a.Kind != ActKind.Shot && a.Kind != ActKind.Explosion && a.Kind != ActKind.Wreck) return;
            foreach (var m in Mode.Monsters) if (m != null) m.Racket(Num.U(a.P), a.Kind == ActKind.Shot ? 40f : 60f);
        }

        /// <summary>Host: somebody asked for something.</summary>
        public void Request(NetAct a)
        {
            var who = FindActor(a.From);
            if (who == null || Mode == null) return;
            switch (a.Kind)
            {
                case ActKind.UseAbility: // not using it, just saying which one (and which monster) they picked
                    who.Skill = Abilities.Clamp(a.A);
                    who.Monster = Monsters.Clamp(a.B);
                    who.Finisher = Finishers.Clamp((int)a.F);
                    return;
                case ActKind.StartGame:
                    if (who == Me) { if (a.A == (int)GameMode.Story) StartStory(a.B); else Travel((GameMode)a.A, a.S); }
                    else who.Hud("Only the host can start a game");
                    return;
                case ActKind.Grab:
                {
                    var t = NetThing.Get(a.A);
                    if (t == null ? a.A < 1000 : t.Kind == NetThing.Runner && !t.Limp) { Mode.Seize(who, FindActor(a.A), a.B == 1, Num.U(a.P)); return; }
                    if (t == null || !t.CanGrab || !who.Alive || (who.Body - t.transform.position).sqrMagnitude > 36f) return;
                    t.PickUp(who.Id, a.B == 1, Num.U(a.P), a.B == 1 ? who.LeftRot : who.RightRot);
                    return;
                }
                case ActKind.Release:
                {
                    var t = NetThing.Get(a.A);
                    if (t == null && a.A < 1000) { Mode.Free(who, FindActor(a.A), Num.U(a.P)); return; }
                    if (t == null || t.HeldBy != who.Id) return;
                    Vector3 q = Num.U(a.Q);
                    if ((q - t.transform.position).sqrMagnitude < 25f) { t.transform.position = q; if (t.Body != null) t.Body.position = q; }
                    t.LetGo(Num.U(a.P));
                    return;
                }
                case ActKind.Stow:
                {
                    var t = NetThing.Get(a.A);
                    if (t == null || t.HeldBy != who.Id || !Props.Fits(t) || t.GetComponent<Joint>() != null) return;
                    var kind = t.Kind == NetThing.Part ? PocketKind.Part : PocketKind.Prop;
                    int variant = t.Variant;
                    Destroy(t.gameObject);
                    who.Command(new NetAct { Kind = ActKind.Stowed, A = a.B, B = (int)kind, F = variant });
                    return;
                }
                case ActKind.Unstow: Mode.Unstow(who, (PocketKind)a.A, (ushort)Mathf.Clamp(a.B, 0, 65535), Num.U(a.P)); return;
                case ActKind.Sit:
                {
                    var car = Car.Of(NetThing.Get(a.A));
                    if (car != null && a.B >= 2) { if ((who.Body - car.transform.position).sqrMagnitude < 25f) car.Swing(a.B == 2 ? 0 : 1); }
                    else if (car != null) car.Sit(who, a.B >= 0, Num.U(a.P)); else who.Command(new NetAct { Kind = ActKind.Seat, B = -1 });
                    return;
                }
                case ActKind.Steer: { var car = Car.Of(NetThing.Get(a.A)); if (car != null) car.Control(who, a.P.X, a.P.Y, a.P.Z, a.F, a.B); return; }
                case ActKind.Rip: if (a.B >= 0 && a.B < FingerPart.End || a.B >= (int)LimbPart.Of(Limb.Body) && a.B <= (int)LimbPart.Of(Limb.LegR2)) Mode.Rip(who, a.A, (BodyPart)a.B, Num.U(a.P)); return;
                case ActKind.Hit:
                {
                    var w = Weapons.Get((WeaponId)(int)a.F);
                    if (w == null || !who.Alive) return;
                    Mode.Hit(who, a.A, Mathf.Clamp(a.B, 0, w.Damage * w.Pellets), Num.U(a.P), w.Id, (int)a.Q.X - 1, a.S, w.Slices ? Mathf.Clamp((int)a.Q.Y, 0, 2) : 0);
                    return;
                }
                case ActKind.Punch: if (who.Alive) Mode.Punch(who, a.A, Mathf.Clamp(a.F, 0f, 9f), (int)a.Q.X - 1); return;
                case ActKind.Explode: if (who.Alive) Mode.Explode(who, Num.U(a.P), Weapons.Get((WeaponId)a.A), Mathf.Clamp(a.F, 0f, 3f)); return;
                case ActKind.MinedNear: foreach (var m in Mode.Monsters) if (m != null && (m.Kind == MonsterKind.OreGolem || m.Kind == MonsterKind.Gnash || m.Kind >= MonsterKind.Sporeback && m.Kind <= MonsterKind.Cinder)) m.Wake(Num.U(a.P)); return;
                case ActKind.Laser: Mode.Laser(who, a.A, Num.U(a.P)); return;
                case ActKind.Getaway: Mode.Wheels(who, a.A == 1); return;
                case ActKind.Gadget: if (who.Alive) Mode.Gadget(who, a.A, a.B, Num.U(a.P), Num.U(a.Q)); return;
                case ActKind.Power: Mode.Power(who, a.A, a.B == 1, Num.U(a.P), Num.U(a.Q)); return;
                case ActKind.Slam: Mode.Slam(who, Num.U(a.P), a.A == 1); return;
                default: Mode.Ask(who, a); return;
            }
        }

        /// <summary>The host told you to do something.</summary>
        public void Obey(NetAct a)
        {
            switch (a.Kind)
            {
                case ActKind.Teleport: Player.Teleport(Num.U(a.P), a.F); break;
                case ActKind.Freeze: Player.Frozen = a.A != 0; break;
                case ActKind.Hud: ShowHud(a.S, a.F); break;
                case ActKind.Weapon:
                    if ((a.B & 2) == 0) Player.AbilitiesOn = a.B != 0; // a second gun changes nothing about that
                    Player.Tools.Give((WeaponId)a.A, (a.B & 2) != 0);
                    break;
                case ActKind.Stowed: Player.Tools.Stowed(a.A, new Pocket((PocketKind)a.B, (int)a.F)); break;
                case ActKind.Seat: if (a.B == -3) Player.Fly(a.A); else if (a.B == -2) Player.Thrown(Num.U(a.P)); else Player.Ride(Car.Of(NetThing.Get(a.A)), a.B); break;
                case ActKind.Die: Player.SetDead(true); Player.Buzz(1f, 0.4f); if (Playing == GameMode.War) Film.Fall(World.Map); break;
                case ActKind.Revive: Player.SetDead(false); break;
                case ActKind.Push: Player.Push(Num.U(a.P)); break;
                case ActKind.Buzz:
                    if (a.A == 1) Player.SpeedScale = a.F;
                    else if (a.A == 2) Player.Flying = a.F > 0f;
                    else if (a.A == 3) EchoMark.Show(a.F);
                    else if (a.A == 4) Player.Boost(a.F, a.P.X);
                    else if (a.A == 5) Player.Stun(a.F);
                    else if (a.A == 11) Player.Mutate((Doing)a.B, a.F);
                    else if (a.A == 6) OreSack.Lose(Monsters.Clamp(a.B));
                    else if (a.A == 9) Sonar.Phase(a.B, a.F);
                    else if (a.A == 8) EchoMark.Ping(a.S, a.F);
                    else if (a.A == 10) Player.Jump(Num.U(a.P), Num.U(a.Q));
                    else if (a.A == 7) Player.Seized(a.B, a.F > 0f, Num.U(a.P));
                    else { Player.Buzz(0.8f, 0.12f); Player.Avatar.Flash(); if (View != null) View.Hurt(); }
                    break;
                case ActKind.Reward:
                    Save.Profile.AddBananas(a.A);
                    Sfx.Play(Sfx.Coin, Player.HeadPosition, 0.8f);
                    ShowHud((string.IsNullOrEmpty(a.S) ? "" : a.S + "\n") + $"+{a.A} coins", 5f);
                    break;
                case ActKind.Cash:
                {
                    if (a.B != 0)
                    {
                        int had = Save.Data.Respect;
                        Save.Data.Respect = Respect.After(had, a.B); Save.Profile.Touch();
                        int up = Respect.Rank(Save.Data.Respect), rank = Respect.Rank(had);
                        if (a.B > 0) { Sfx.Play(Sfx.Coin, Player.HeadPosition, 0.7f); ShowHud((string.IsNullOrEmpty(a.S) ? "" : a.S + "\n") + "+" + a.B + " RESPECT" + (up > rank ? "\n" + Respect.Names[up].ToUpperInvariant() + ": cheaper shops" : ""), 3.5f); }
                        break;
                    }
                    int cash = a.F > 0f ? -Underworld.Bill(Save.Data.Cash) : a.A;
                    Save.Profile.Cash(Mathf.Max(cash, -Save.Data.Cash));
                    Sfx.Play(cash >= 0 ? Sfx.Coin : Sfx.Lose, Player.HeadPosition, 0.8f);
                    ShowHud((string.IsNullOrEmpty(a.S) ? "" : a.S + "\n") + (cash >= 0 ? "+$" : "-$") + Mathf.Abs(cash), 3.5f);
                    break;
                }
                case ActKind.QuestTick:
                    if (a.A >= 200) Save.Profile.WayTo(a.A - 200);
                    else if (a.A >= 100) Save.Profile.CompleteStory(a.A - 100);
                    else Quest((QuestKind)a.A, a.B);
                    break;
            }
        }

        public static int Today => Quests.DayNumber(DateTime.Now);

        /// <summary>Something a daily quest might count.</summary>
        public void Quest(QuestKind kind, int amount = 1)
        {
            foreach (var q in Save.Profile.QuestEvent(Today, kind, amount))
                ShowHud($"Daily quest done: {q.Text}!\nPick up {q.Reward} coins and {Levels.QuestXp} XP at the quest board", 4f);
        }

        public void SendPicks() => Do(new NetAct { Kind = ActKind.UseAbility, A = Save.Data.Ability, B = Save.Data.Monster, F = Save.Data.Finisher });

        // ------------------------------------------------------------ HUD

        public void ShowHud(string text, float seconds)
        {
            if (_hud == null) return;
            _hud.text = text;
            _hudTimer = seconds;
            Back();
        }

        Transform _hudBack;
        PixelText _dots;
        /// <summary>A dark plate behind the message, so you can read it in front of a board full of buttons.</summary>
        void Back()
        {
            if (_hudBack == null)
            {
                // Square letters on half a black plate; the plain ones only keep what it says.
                _hudBack = Make.HudPlate(_hud.transform, new Color(0, 0, 0, 0.5f));
                _dots = PixelText.On(_hud.transform, "Dots", 0.0026f, Color.white, true, Layers.HudOnly);
                _hud.GetComponent<MeshRenderer>().enabled = false;
            }
            _dots.Text = _hud.text;
            bool on = !string.IsNullOrEmpty(_hud.text);
            _hudBack.gameObject.SetActive(on);
            if (!on) return;
            _dots.transform.localScale = Vector3.one * Mathf.Min(1f, 0.74f / Mathf.Max(0.01f, _dots.Size.x)); // a long line gets smaller, not wider than you can see
            Vector2 b = _dots.Size * _dots.transform.localScale.x;
            _hudBack.localPosition = Vector3.forward * 0.002f;
            _hudBack.localScale = new Vector3(b.x + 0.024f, b.y + 0.02f, 1f);
        }

        public void SetObjective(string text) { if (_objective != null && _objective.text != text) _objective.text = text; }

        /// <summary>Round info: top left of the screen, or a bit further in for a headset, where corners are hard to read.</summary>
        void PlaceObjective()
        {
            if (_objective == null) return;
            _objective.GetComponent<MeshRenderer>().enabled = !ModeView.Asking; // never over a menu that's right in front of you
            if (Player.InVR) { _objective.transform.localPosition = new Vector3(-0.42f, 0.27f, 0.95f); return; }
            const float z = 0.95f;
            float h = Mathf.Tan(Player.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * z;
            _objective.transform.localPosition = new Vector3(-h * Player.Camera.aspect + 0.04f, h - 0.035f, z);
            _objective.transform.localScale = Vector3.one * (Player.Camera.aspect > 1f ? 1.45f : 1f);
        }

        void Update()
        {
            Save.Tick();
            PlaceObjective();
            if (_hudTimer > 0f)
            {
                _hudTimer -= Time.deltaTime;
                if (_hudTimer <= 0f && _hud != null) _hud.text = "";
                if (_hud != null) Back();
            }
            _leaveAsk -= Time.deltaTime;

            // Back to the hub: hold X for a second and a half in VR
            // (with the rest of that hand open: X also closes a finger, and a fist shouldn't send you home).
            bool hub = !Player.InVR && Controls.Hub;
            if (Player.InVR && XRInputs.Primary(XRNode.LeftHand) && XRInputs.Grip(XRNode.LeftHand) < 0.3f && XRInputs.Trigger(XRNode.LeftHand) < 0.3f)
            {
                _hubHold += Time.deltaTime;
                if (_hubHold > 1.5f) { _hubHold = -5f; hub = true; }
            }
            else _hubHold = 0f;
            if (hub) LeaveToHub();
        }

        /// <summary>H, the button in the menu: back to the hub. In somebody else's room: twice, and you leave.</summary>
        public void LeaveToHub()
        {
            if (!IsHost)
            {
                if (_leaveAsk > 0f) { _leaveAsk = 0f; Net.Leave(); }
                else { _leaveAsk = 3f; ShowHud("Do that again to leave the room", 3f); }
            }
            else if (World.Map != "hub") GoHub();
            else Respawn();
        }

        // ------------------------------------------------------------ testing helpers
        // Only reachable from the browser's developer console, e.g.
        //   unityInstance.SendMessage('Boscis', 'DevTeleport', '17,0,-3,0')
        // They let the test version jump straight to things instead of walking there.

        static float[] Floats(string s)
        {
            var p = (s ?? "").Split(',');
            var f = new float[p.Length];
            for (int i = 0; i < p.Length; i++) float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]);
            return f;
        }

        public void DevTeleport(string args)
        {
            var f = Floats(args);
            if (f.Length >= 3) Player.Teleport(new Vector3(f[0], f[1], f[2]), f.Length > 3 ? f[3] : 0f);
        }

        /// <summary>Like DevTeleport, but you keep holding what you hold.</summary>
        public void DevCarry(string args) { var f = Floats(args); if (f.Length > 3) Player.Teleport(new Vector3(f[0], f[1], f[2]), f[3], true); }
        public void DevLook(string pitch) => Player.DevPitch(Floats(pitch)[0]);
        public void DevStory(string level) => StartStory((int)Floats(level)[0]);
        public void DevHub(string _) => GoHub();
        public void DevMode(string modeAndMap)
        {
            var p = modeAndMap.Split(',');
            GameMode m;
            if (Enum.TryParse(p[0], out m)) StartMode(m, p.Length > 1 ? p[1] : "");
        }
        public void DevMap(string map) => StartWorld(map, -1, 0);
        public void DevJoin(string code) => Net.Join(code);
        public void DevPublic(string _) => Net.JoinPublic();
        public void DevGun(string id) { WeaponId w; Player.Tools.Give(Enum.TryParse(id, true, out w) ? w : (WeaponId)(int)Floats(id)[0]); }
        public void DevItem(string item) => Player.Tools.DevSpawn((int)Floats(item)[0]);
        RunnerBot DevNearest => FindObjectsByType<RunnerBot>(FindObjectsSortMode.None).OrderBy(b => (b.transform.position - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
        /// <summary>The nearest bot stands still there: "x,y,z,yaw".</summary>
        public void DevBot(string args)
        {
            var f = Floats(args);
            var b = FindObjectsByType<RunnerBot>(FindObjectsSortMode.None).Where(x => x.Actor.Alive).OrderBy(x => (x.transform.position - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            if (b == null || f.Length < 4) return;
            foreach (var x in FindObjectsByType<RunnerBot>(FindObjectsSortMode.None)) if (!x.Actor.Alive && x != b) x.transform.position += Vector3.right * 9f; // bodies out of the way
            b.GetUp();
            b.Actor.Teleport(new Vector3(f[0], f[1], f[2]), f[3]);
            b.Actor.Avatar.Heal();
            b.Frozen = true;
        }
        /// <summary>A monster that stands still there: "kind,x,y,z,yaw".</summary>
        public void DevBeast(string args)
        {
            var f = Floats(args);
            if (Mode != null && f.Length > 4) Mode.DevBeast((MonsterKind)(int)f[0], new Vector3(f[1], f[2], f[3]), f[4]);
        }
        /// <summary>Where do you take hold of that limb ("ArmL") of the nearest monster, dead or alive? Shows up in the report as "found".</summary>
        public void DevLimb(string limb)
        {
            _found = null;
            Limb l;
            var t = NetThing.All.Values.Where(x => x != null && x.Kind == NetThing.Monster).OrderBy(x => (x.transform.position - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            if (t == null || !Enum.TryParse(limb, out l)) return;
            var h = t.GetComponentsInChildren<Hitbox>().Where(x => x.Limb == (int)l).Select(x => x.GetComponent<Collider>()).FirstOrDefault(c => c != null && c.enabled);
            if (h != null) _found = h.bounds.center;
        }
        /// <summary>Where's that part ("LeftArm", or "Chest") of the nearest bot? Shows up in the report as "found".</summary>
        public void DevPart(string part)
        {
            var b = DevNearest;
            BodyPart p;
            _found = b == null ? (Vector3?)null : Enum.TryParse(part, out p) ? b.Actor.Avatar.PartPosition(p) : b.Actor.Avatar.Body.TransformPoint(new Vector3(0, -0.28f, 0.08f));
        }
        public void DevCoins(string n) => Save.Profile.AddBananas((int)Floats(n)[0]);
        static string F(float x) => x.ToString("0.000", CultureInfo.InvariantCulture);
        static string F(Curl c) => string.Format(CultureInfo.InvariantCulture, "[{0:0.00},{1:0.00},{2:0.00}]", c.Index, c.Middle, c.Thumb);
        /// <summary>Get behind the wheel of the nearest car, wherever it is.</summary>
        public void DevSit(string _)
        {
            var car = FindObjectsByType<Car>(FindObjectsSortMode.None).Where(c => c.Kind == RideKind.Car && c.Seats > 1).OrderBy(c => (c.transform.position - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            if (car == null) return;
            Player.Teleport(car.Beside(0), car.Yaw);
            car.Ask(Player.HeadPosition, true);
        }
        /// <summary>The nearest bus drives up to bus stop n, with you at the wheel.</summary>
        public void DevBus(string n)
        {
            var bus = FindObjectsByType<Car>(FindObjectsSortMode.None).Where(c => c.Seats >= 10).OrderBy(c => (c.transform.position - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            int i = (int)Floats(n)[0];
            if (bus == null || Map == null || Map.Stops.Count == 0) return;
            var s = Map.Stops[i % Map.Stops.Count];
            Quaternion way = Quaternion.LookRotation(s.Out);
            bus.Thing.Body.position = bus.transform.position = s.Wait + s.Out * 4.4f + Vector3.up * 0.1f;
            bus.Thing.Body.rotation = bus.transform.rotation = way * Quaternion.Euler(0, 90f, 0);
            bus.Thing.Body.linearVelocity = Vector3.zero;
            if (Player.Driving) return;
            Player.Teleport(bus.Beside(0), bus.Yaw);
            bus.Ask(Player.HeadPosition, true);
        }
        /// <summary>'Ebike,x,y,z,yaw': one of those appears there and you're on it.</summary>
        public void DevClock(string seconds) { if (Map != null) Map.Lights.SetClock(Floats(seconds)[0]); }

        public void DevSpawn(string what)
        {
            int cut = what.IndexOf(',');
            var at = Floats(what.Substring(cut + 1));
            Do(new NetAct { Kind = ActKind.Spawn, A = (int)(SpawnItem)Enum.Parse(typeof(SpawnItem), what.Substring(0, cut)), P = Num.N(new Vector3(at[0], at[1], at[2])), F = at[3] });
        }
        /// <summary>For the automatic playtest: 'rail' = in front of the nearest rail, 'slide' = an avalanche right behind you.</summary>
        public void DevSlope(string what)
        {
            if (what == "slide") { Emit(new NetAct { Kind = ActKind.Fx, A = 43, F = Mathf.Max(0f, Player.HeadPosition.z - 45f) }); return; }
            var s = SlopeBit.First(Player.HeadPosition);
            if (s == null) return;
            Vector3 way = (s.B - s.A).normalized;
            Player.Teleport(s.A - way * 5f + Vector3.up * 0.5f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }
        /// <summary>For the automatic playtest: finish the job you have (its number).</summary>
        /// <summary>For the automatic playtest: play along in the band for so many seconds.</summary>
        public void DevBand(string seconds) => StartCoroutine(Along(Floats(seconds)[0]));
        System.Collections.IEnumerator Along(float left) { while ((left -= Time.deltaTime) > 0f) { BandView.Cheat(); yield return null; } }
        /// <summary>THE WAY OUT: a number = that level; 'out', 'all', 'item', 'drink', 'calm'.</summary>
        public void DevGeneral(string what) { var m = Mode as GeneralMode; if (m != null) m.DevGeneral(what); }
        public void DevWay(string what) { int n; if (int.TryParse(what, out n)) StartBackrooms(n); else { var m = Mode as BackroomsMode; if (m != null) { m.DevWay(what); Debug.Log("[Boscis] " + m.DevState); } } }
        /// <summary>The open world's story: see IslandMode.DevTale.</summary>
        /// <summary>The computer in a hideout: 'x y' clicks there.</summary>
        public void DevPc(string what) => HomePc.Dev(what);
        public void DevTale(string what) { var m = Mode as IslandMode; if (m != null) m.DevTale(what); }
        public void DevJob(string n) { var m = Mode as IslandMode; if (m != null) m.DevJob((int)Floats(n)[0]); }
        /// <summary>The camera: 'here', 'shutter', 'press SELFIE' goes through DevIsle.</summary>
        public void DevCam(string what) { if (what == "here") PeelCam.Spawn(); else if (what == "shutter" && PeelCam.Here != null) PeelCam.Here.Shutter(); }
        public void DevBlur(string n) { Rush.Most = 0f; Save.Data.MotionBlur = (int)Floats(n)[0]; Rush.Refresh(Player); }
        /// <summary>Open World: 'fly' (the plane leaves), 'star 2', 'cash 5000', 'press Pistol' (a button that starts with that word).</summary>
        public void DevIsle(string what)
        {
            var w = what.Split(' ');
            if (w[0] == "fly" && Shuttle.Now != null) Shuttle.Now.Hurry();
            if (w[0] == "home" && Shuttle.Now != null) Shuttle.Now.Home();
            if (w[0] == "cash") Save.Profile.Cash(int.Parse(w[1]));
            var m = Mode as IslandMode;
            if (w[0] == "star" && m != null) m.DevStars(int.Parse(w[1]));
            if (w[0] != "press") return;
            string word = what.Substring(6);
            var b = FindObjectsByType<PokeButton>(FindObjectsSortMode.None).Where(x => x.Text != null && (word == "" ? x.Text.text == "" : x.Text.text.StartsWith(word))).OrderBy(x => word == "" ? x.GetComponent<BoxCollider>().size.x : (x.transform.position - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            if (b != null) b.Press(XRNode.RightHand); else Debug.Log("[Boscis] no button " + word);
        }
        string DevIsland(Func<Vector3, string> v)
        {
            if (IslandView.Now == null) return "null";
            Func<IEnumerable<string>, string> all = x => "[" + string.Join(",", x.ToArray()) + "]";
            return "{\"pc\":\"" + HomePc.State + "\",\"pcLast\":\"" + HomePc.Last + "\",\"touched\":\"" + Touchy.Last + "\",\"turned\":" + IslandMode.Turned + ",\"tale\":[" + IslandMode.TaleDone + "," + IslandMode.TaleAt + "," + IslandMode.TaleStep + "," + Save.Data.TaleEnd + "," + TaleView.Crew + "," + IslandMode.Favours + "," + Save.Data.Respect + "],\"taleOn\":" + (IslandMode.TaleOn ? "true" : "false") + ",\"cash\":" + Save.Data.Cash + ",\"stars\":" + IslandView.Stars + ",\"bag\":" + IslandView.Carried + ",\"robbed\":" + IslandMode.Robbed + ",\"sold\":" + IslandMode.Sold + ",\"guards\":" + IslandMode.Guards + ",\"cops\":" + IslandMode.Cops
                + ",\"flights\":" + IslandMode.Flights + ",\"hijacked\":" + IslandMode.Hijacked + ",\"next\":" + (IslandMode.Hijacked > 0 && Shuttle.Now != null && Shuttle.Now.Here ? "true" : "false") + ",\"plane\":" + (Shuttle.Now != null ? Shuttle.Now.State : -1) + ",\"way\":" + (IslandView.Way.HasValue ? v(IslandView.Way.Value) : "null") + ",\"vault\":" + (IslandMode.Open ? "true" : "false") + ",\"drill\":" + v(IslandMap.Drill)
                + ",\"shops\":" + all(IslandMap.Shops.Select(s => "{\"name\":\"" + s.Name.Replace("'", "") + "\",\"till\":" + v(s.Till) + ",\"keeper\":" + v(s.Keeper.position) + ",\"board\":" + v(s.Board.position) + ",\"yaw\":" + F(s.Keeper.rotation.eulerAngles.y) + "}"))
                + ",\"fences\":" + all(IslandMap.Fences.Select(p => v(p.position + p.rotation * Vector3.forward * 1.3f))) + ",\"loot\":" + all(IslandMap.Riches.Select(l => "{\"what\":\"" + l.What + "\",\"den\":" + l.Den + ",\"at\":" + v(l.At) + "}")) + "}";
        }
        public void DevClear(string _) => Do(new NetAct { Kind = ActKind.Tool, A = (int)SandTool.Clear, B = -1 });
        /// <summary>For the automatic playtest: a mod by its name, on or off again.</summary>
        public void DevMod(string name) { var f = typeof(Mods).GetField(name); if (f != null) f.SetValue(null, !(bool)f.GetValue(null)); }
        /// <summary>Put on (or take off) something from the shop.</summary>
        public void DevWear(string id) => Save.Profile.ToggleEquip(id);

        public void DevRide(string what)
        {
            int cut = what.IndexOf(',');
            var at = Floats(what.Substring(cut + 1));
            var item = (SpawnItem)Enum.Parse(typeof(SpawnItem), what.Substring(0, cut));
            var go = Props.Build(item, new Vector3(at[0], at[1], at[2]), at[3]);
            go.transform.SetParent(GameMap.Loose, true);
            NetThing.Host(go, NetThing.Prop, (byte)item).Body = go.GetComponent<Rigidbody>();
            var car = go.GetComponent<Car>();
            Player.Teleport(car.Beside(0), car.Yaw);
            _devRide = car;
            Invoke("DevMount", 0.3f);
        }
        Car _devRide;
        /// <summary>For the automatic playtest: stand next to the last one, in front of its driver's door.</summary>
        public void DevDoor(string _) { if (_devRide != null) { Player.Teleport(_devRide.transform.TransformPoint(new Vector3(-1.35f, 0.05f, 0.1f)), _devRide.Yaw + 90f); _found = _devRide.transform.TransformPoint(new Vector3(-0.8f, 1.07f, -0.3f)); } }
        void DevMount() { if (_devRide != null) _devRide.Ask(Player.HeadPosition, true); }
        string DevRiding(Func<Vector3, string> v)
        {
            var c = Player.Car;
            if (c == null) return "null";
            return "{\"name\":\"" + c.Spec.Name + "\",\"at\":" + v(c.transform.position) + ",\"speed\":" + F(c.Thing.Speed) + ",\"nose\":" + F(Mathf.Asin(c.transform.forward.y) * Mathf.Rad2Deg) + ",\"up\":" + F(c.transform.up.y) + ",\"air\":" + (c.InTheAir ? "true" : "false") + ",\"trick\":\"" + c.LastTrick + "\"}";
        }
        /// <summary>1 it rains, 0 it doesn't, -1 as it comes.</summary>
        public void DevRain(string n) => Rain.Force = (int)Floats(n)[0];
        /// <summary>Core.Style: 0 = by itself, 1 = fast, 2 = pretty, 3 = epic, 4 = your own.</summary>
        public void DevGraphics(string how) { var f = Floats(how); Save.Data.Graphics = (int)f[0]; if (f.Length > 1) Save.Data.OwnLook = (int)f[1]; Pace.Restart(); }
        public void DevSelfRip(string on) { Save.Data.SelfRip = on == "1"; Save.Profile.Touch(); }
        public void DevMenu(string page) => Player.Tools.DevMenu((int)Floats(page)[0]);
        public void DevWrist(string page) => Wrist.DevOpen((int)Floats(page)[0]);
        public void DevPick(string what) => Wrist.DevPick(what);
        /// <summary>A vote in the round: "player" or "bot" in a blackout.</summary>
        public void DevVote(string what) => Do(new NetAct { Kind = ActKind.Vote, S = what });
        public void DevTorch(string on) { if (Player.Torch.On != (on == "1")) Player.Torch.Toggle(); }
        public void DevMonster(string kind) { Save.Data.Monster = (int)Floats(kind)[0]; SendPicks(); }
        /// <summary>Be this monster (Sandbox), and use what only it can do.</summary>
        public void DevBe(string kind) => Do(new NetAct { Kind = ActKind.Tool, A = (int)SandTool.BeMonster, B = (int)Floats(kind)[0] });
        public void DevPerk(string _) => Do(new NetAct { Kind = ActKind.Perk, Q = Num.N(Player.Camera.transform.forward) });
        public void DevAbility(string a) { Save.Data.Ability = (int)Floats(a)[0]; SendPicks(); Player.DevUse(); }
        /// <summary>Which finisher (0 = whatever you picked): you do it to the nearest bot, right now. 'me 3': it does it to you.</summary>
        public void DevFilm(string which)
        {
            bool me = which.StartsWith("me");
            int n = (int)Floats(which.Replace("me", "").Trim())[0];
            var bot = Mode == null ? null : Mode.Actors.OfType<BotActor>().OrderBy(b => (b.Body - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            if (bot == null) { Debug.Log("[Boscis] no bot for a film"); return; }
            var f = n == 0 ? (Finisher)Save.Data.Finisher : (Finisher)n;
            Emit(new NetAct { Kind = ActKind.Fx, A = 27, B = (int)f, S = me ? bot.Id + "," + MyId : MyId + "," + bot.Id });
        }
        /// <summary>Hurts the nearest bot until it's nearly gone, then once more, the way a bullet does.</summary>
        public void DevFinish(string which)
        {
            Save.Data.Finisher = (int)Floats(which)[0];
            SendPicks();
            Request(new NetAct { Kind = ActKind.UseAbility, From = MyId, A = Save.Data.Ability, B = Save.Data.Monster, F = Save.Data.Finisher });
            var bot = Mode == null ? null : Mode.Actors.OfType<BotActor>().Where(b => b.Alive).OrderBy(b => (b.Body - Player.HeadPosition).sqrMagnitude).FirstOrDefault();
            if (bot != null) Mode.Hit(Me, bot.Id, 500, bot.Body, WeaponId.Pistol);
        }
        public void DevUnlock(string _) { Save.Profile.UnlockAll(); }
        public void DevMods(string on) { Save.Data.ModMenu = on == "1"; Save.Profile.Touch(); }
        /// <summary>'x,y,z,how big': breaks something there.</summary>
        /// <summary>For the automatic playtest, what the new modes are up to: siege = go where the job is; start = back to where the attackers began;
        /// wall = in front of the nearest boards; mark, guard, prey = near the target, a guard, somebody to point at.</summary>
        /// <summary>War: 'flag 1', 'die', 'end', 'class 2', 'calm', 'fall war_japan' (only the film).</summary>
        public void DevWar(string what)
        {
            if (what.StartsWith("fall ")) { Film.Fall(what.Substring(5)); return; }
            var war = Mode as WarMode;
            if (war != null) war.DevWar(what);
        }
        public void DevGo(string where)
        {
            var siege = Mode as SiegeMode;
            var agent = Mode as AgentMode;
            var help = Mode as HelperMode;
            Vector3? at = null, from = null;
            if (siege != null && where == "time") { siege.DevTime(); return; }
            if (siege != null && where == "siege") at = siege.DevSite;
            else if (siege != null && where == "start") { Player.Teleport(siege.DevStart, 0f); return; }
            else if (siege != null && where == "wall" && WoodWall.All.Count > 0 && WoodWall.All[0] != null) { var w = WoodWall.All[0]; at = w.Middle; from = w.transform.position + w.transform.forward * -1.6f; }
            var who = agent != null ? where == "mark" ? agent.DevMark : where == "guard" ? agent.DevGuard : null : help != null && where == "prey" ? help.DevPrey : null;
            if (who != null) { at = who.Body; from = who.Feet + who.HeadRot * Vector3.forward * 1.8f; }
            if (!at.HasValue) return;
            Vector3 feet, want = from ?? at.Value + new Vector3(0.5f, 0, 0.6f);
            GameMap.NavPoint(want, 2f, out feet);
            Vector3 d = at.Value - feet;
            Player.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            _found = at;
        }
        string DevRound => Mode is WarMode ? ((WarMode)Mode).Dev : Mode is GeneralMode ? ((GeneralMode)Mode).Dev : Mode is SiegeMode ? ((SiegeMode)Mode).Dev : Mode is AgentMode ? ((AgentMode)Mode).Dev : "";

        public void DevSmash(string s) { var f = Floats(s); if (Wrecks.Now != null) Wrecks.Now.Hit(new Vector3(f[0], f[1], f[2]), Vector3.zero, f[3]); }
        /// <summary>Without a place: where's the nearest house ("found": the middle of its roof)? With one: let a real bomb fall there.</summary>
        public void DevBomb(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                var house = Wrecks.Now == null ? null : Wrecks.Now.House(Player.HeadPosition);
                _found = house.HasValue ? new Vector3(house.Value.center.x, house.Value.max.y, house.Value.center.z) : (Vector3?)null;
                return;
            }
            var f = Floats(s);
            var go = Props.Build(SpawnItem.AirBomb, new Vector3(f[0], f[1], f[2]), 0f);
            go.transform.SetParent(GameMap.Loose, true);
            var t = NetThing.Host(go, NetThing.Prop, (byte)SpawnItem.AirBomb);
            t.Body = go.GetComponent<Rigidbody>();
            t.Body.linearVelocity = Vector3.down * 12f;
            go.AddComponent<Falling>().By = Mode == null ? null : Mode.Actors.FirstOrDefault(a => a.Id == MyId);
        }
        public void DevRule(string s) { var f = Floats(s); Do(new NetAct { Kind = ActKind.Rule, A = (int)f[0], B = (int)f[1] }); }
        /// <summary>A photo for the lobby screen: hands and texts away.</summary>
        public void DevPhoto(string on) { Player.Photo = on == "1"; }
        public void DevNoMods(string _) => Mods.Reset();
        public void DevSafe(string on) { Mods.Invincible = on == "1"; }
        /// <summary>Where's the nearest text that says this? Shows up in the report as "found".</summary>
        public void DevFind(string text)
        {
            // 'BOTS>OFF' = the OFF that belongs to the word BOTS.
            Vector3 near = Player.HeadPosition;
            int by = text.IndexOf('>');
            if (by > 0) { DevFind(text.Substring(0, by)); if (_found.HasValue) near = _found.Value; text = text.Substring(by + 1); }
            var t = FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Where(x => (text.EndsWith("*") ? x.text.StartsWith(text.Substring(0, text.Length - 1)) : x.text == text || x.text.Replace('\n', ' ') == text) && x.gameObject.activeInHierarchy).OrderBy(x => (x.transform.position - near).sqrMagnitude).FirstOrDefault();
            var knob = t != null ? t.GetComponentInParent<PokeButton>() : null; // the button itself: its words can sit right on the edge
            _found = t != null ? (knob != null ? knob.GetComponent<Collider>().bounds.center : t.GetComponent<Renderer>().bounds.center) : text.StartsWith("key ") && Keyboard.Here != null ? Keyboard.Here.Where(text.Substring(4)) : null;
            RaycastHit way;
            if (t != null && Physics.Linecast(Player.HeadPosition, _found.Value, out way, Layers.AllButPlayer, QueryTriggerInteraction.Collide) && (way.point - _found.Value).sqrMagnitude > 0.05f)
                Debug.Log($"[Boscis] {way.collider.name} is in front of the button {text}");
            if (text.StartsWith("obj ")) // 'obj Cabinet 0/Lever/Ball': the nearest one with that name
            {
                var names = text.Substring(4).Split('/');
                float best = float.MaxValue;
                foreach (var o in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    if (o.name != names[names.Length - 1]) continue;
                    var up = o;
                    for (int i = names.Length - 2; i >= 0 && up != null; i--) { up = up.parent; if (up != null && up.name != names[i]) up = null; }
                    float d = up == null ? float.MaxValue : (o.position - Player.HeadPosition).sqrMagnitude;
                    if (d < best) { best = d; _found = o.position; }
                }
            }
        }
        Vector3? _found;
        string DevMonsters(Func<Vector3, string> v) => string.Join(",", NetThing.All.Values.Where(t => t != null && t.Kind == NetThing.Monster).Select(t => "[\"" + t.Beast + "\"," + v(t.transform.position) + "," + (int)t.Anim + "," + t.Look.Lost + "," + (t.Limp ? 1 : 0) + "]").ToArray());
        /// <summary>Every picture counts as 1/n of a second, however long it really took: a swing is the same swing on a slow test machine. 0 = normal.</summary>
        /// <summary>1 = draw nothing (the test machine is slow; the game itself goes on as always), 0 = look again.</summary>
        public void DevBlind(string on)
        {
            bool blind = Floats(on)[0] > 0.5f;
            if (blind == _blind) return;
            _blind = blind;
            if (blind) { _saw = Player.Camera.cullingMask; Player.Camera.cullingMask = 0; } else Player.Camera.cullingMask = _saw;
        }
        bool _blind;
        int _saw;
        /// <summary>What's being drawn, and whose it is: the biggest first.</summary>
        public void DevDraws(string _)
        {
            var cam = Player.Camera;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var by = new Dictionary<string, int[]>();
            int all = 0, seen = 0, tris = 0;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                float d = Mathf.Sqrt(r.bounds.SqrDistance(cam.transform.position));
                if (d > cam.farClipPlane || (r.gameObject.layer == Layers.Small || r.gameObject.layer == Layers.StillSmall) && d > 28f) continue;
                all++;
                bool see = GeometryUtility.TestPlanesAABB(planes, r.bounds);
                var f = r.GetComponent<MeshFilter>();
                int n = f != null && f.sharedMesh != null && f.sharedMesh.subMeshCount > 0 ? (int)(f.sharedMesh.GetIndexCount(0) / 3) : 0;
                if (see) { seen++; tris += n; }
                var t = r.transform;
                string path = t.name.Split(' ')[0];
                for (int up = 0; t.parent != null && up < 9; up++) { t = t.parent; if (t.GetComponent<NetThing>() != null || t.GetComponent<Keeper>() != null || t.name == "Dynamic") { path = t.name + "/" + path.Split('_')[0]; break; } }
                int[] k;
                if (!by.TryGetValue(path, out k)) by[path] = k = new int[3];
                k[0]++; if (see) { k[1]++; k[2] += n; }
            }
            Debug.Log("[Boscis] DRAWS all " + all + " seen " + seen + " tris " + tris + " blocks " + string.Join("/", Afar.Seen) + " horde " + Horde.Count + ": "
                + string.Join(", ", by.OrderByDescending(x => x.Value[1]).Take(28).Select(x => x.Key + " " + x.Value[1] + "/" + x.Value[0] + " " + x.Value[2]).ToArray()));
        }
        public void DevFrames(string n) { Time.captureFramerate = (int)Floats(n)[0]; }
        public void DevSkip(string _) { if (Mode != null) Mode.SkipCountdown(); }
        /// <summary>Make one of the scares happen now (6 laugh, 7 writing on the wall, 8 something runs past, 9 somebody stands there).</summary>
        public void DevFright(string n) { var d = FindFirstObjectByType<Dread>(); if (d != null) d.Happen((int)Floats(n)[0], Player.HeadPosition); }
        /// <summary>In Pipe Dreams: the nearest door, which way is in, and whether you're safe.</summary>
        string DevPipe(Func<Vector3, string> v)
        {
            var m = Map as PipesMap;
            if (m == null) return "null";
            Vector3 me = Player.HeadPosition;
            PipeDoor best = null;
            foreach (var l in m.Leaves) { var d = m.DoorOf(l.Id, l.At); if (best == null || (d.Middle - me).sqrMagnitude < (best.Middle - me).sqrMagnitude) best = d; }
            return best == null ? "null" : "{\"at\":" + v(best.Middle) + ",\"in\":" + v(best.In) + ",\"wheel\":" + v(best.Wheel) + ",\"state\":" + best.State + ",\"safe\":" + (m.Safe(me) ? "true" : "false") + "}";
        }
        /// <summary>Pipe Dreams: it comes now.</summary>
        public void DevType(string word) { var s = Player.Car != null ? Player.Car.GetComponent<BusSign>() : null; if (s != null) s.TypeAll(word); }
        /// <summary>For the automatic playtest: 'Raiders', 'Island2', 'sink', 'over' ... at sea.</summary>
        public void DevZap(string _) { if (Mode != null) Mode.DevZap(); }
        public void DevSea(string what) { var m = Mode as PirateMode; if (m != null) m.DevSea(what); }
        public void DevEgg(string what) { Eggs.Dev(what); }
        public void DevCabin(string what) { var c = Mode as CabinMode; if (c != null) c.DevCabin(what); var m = Mode as PoliceMode; if (m != null) m.DevPolice(what); var r = Mode as RoyaleMode; if (r != null) r.DevRoyale(what); var w = Mode as WildsMode; if (w != null) { if (what.StartsWith("piece")) WildsView.DevBuild(int.Parse(what.Substring(5))); else w.DevWilds(what); } }
        public void DevHide(string _) { var m = Mode as PipeMode; if (m != null) m.DevHide(); var s = Mode as StalkerMode; if (s != null) s.Go(); }

        /// <summary>One line about everything, for the automatic playtest.</summary>
        /// <summary>The console cuts off lines after 8 kilobytes: a long report goes in pieces.</summary>
        static void Report(string text)
        {
            const int Most = 7000;
            if (text.Length <= Most) { Debug.Log("[Boscis-report] " + text); return; }
            int parts = (text.Length + Most - 1) / Most;
            for (int k = 0; k < parts; k++) Debug.Log("[Boscis-part] " + k + " " + parts + " " + text.Substring(k * Most, Mathf.Min(Most, text.Length - k * Most)));
        }

        public void DevReport(string tag)
        {
            var p = Player;
            Func<Vector3, string> v = x => string.Format(CultureInfo.InvariantCulture, "[{0:0.000},{1:0.000},{2:0.000}]", x.x, x.y, x.z);
            Report("{\"tag\":\"" + tag + "\",\"frame\":" + Time.frameCount + ",\"found\":" + (_found.HasValue ? v(_found.Value) : "null") + ",\"cave\":" + (Map.CaveAt(p.HeadPosition) != null ? Map.CaveAt(p.HeadPosition).Depth : 0) + ",\"torch\":" + (p.Torch.On ? "true" : "false") + ",\"black\":" + (Map.Lights.Black ? "true" : "false") + ",\"doing\":\"" + p.Doing + "\",\"frights\":" + Dread.Frights + ",\"ski\":" + F(p.SkiSpeed) + ",\"air\":" + F(p.Airborne) + ",\"shoes\":\"" + p.Shoes + "\",\"kick\":" + F(BootWork.LastKick) + ",\"score\":" + (InfoOf(MyId).HasValue ? InfoOf(MyId).Value.Score : 0) + ",\"extra\":" + Round.Extra + ",\"ball\":" + NetThing.All.Values.Where(t => t != null && t.Kind == NetThing.Prop && t.Variant == (ushort)SpawnItem.Football).Select(t => v(t.transform.position)).DefaultIfEmpty("null").First() + ",\"wrist\":" + (WristMenu.IsOpen ? "true" : "false")
                + ",\"rules\":" + Round.Rules + ",\"stage\":" + Round.Stage + ",\"goal\":\"" + (Round.Goal ?? "").Replace("\n", " ").Replace("\"", "'") + "\",\"color\":[" + Save.Profile.ColorLevel(0) + "," + Save.Profile.ColorLevel(1) + "," + Save.Profile.ColorLevel(2) + "],\"name\":\"" + Save.Data.Name + "\",\"monsters\":[" + DevMonsters(v) + "]"
                + ",\"booms\":" + ModeController.Booms + ",\"door\":" + (_devRide != null ? _devRide.Swung : 0f).ToString("0", CultureInfo.InvariantCulture) + ",\"tv\":\"" + (Telly.Here != null ? Telly.Here.State : "") + "\",\"music\":\"" + Music.Now + "\",\"said\":\"" + string.Join(" ", Speech.Said.Select(x => x.ToString()).ToArray()) + "\",\"boards\":" + WoodWall.All.Count + ",\"mended\":" + WoodWall.Mended + ",\"broken\":" + WoodWall.Broken + ",\"roping\":" + (p.Roping ? "true" : "false") + ",\"team\":" + (InfoOf(MyId).HasValue ? InfoOf(MyId).Value.Team : 0) + ",\"bites\":" + Wrecks.Bites + ",\"downs\":" + Wrecks.Downs + ",\"wreckMs\":" + (int)Wrecks.Worst + ",\"roadmen\":" + Nightlife.Out.Count + ",\"roadAt\":" + (Nightlife.Out.Count > 0 ? v(Nightlife.Out[0].transform.position) : "null") + ",\"ride\":" + DevRiding(v) + ",\"toy\":\"" + Toys.Last + "\",\"locals\":[" + string.Join(",", NetThing.All.Values.Where(t => t != null && t.Kind == NetThing.Runner).Select(t => "[\"" + t.Act + "\"," + v(t.transform.position) + "]").ToArray()) + "]"
                + ",\"flood\":" + (Flood.On ? "true" : "false") + ",\"bubbles\":" + Flood.Blown + ",\"breath\":" + F(Flood.Breath) + ",\"hush\":" + (Flood.Holding ? "true" : "false") + ",\"reefs\":" + Map.Reefs.Count + ",\"tape\":" + (Tape.On ? "true" : "false")
                + ",\"front\":\"" + Covers.Front + "\",\"steps\":" + PipeMode.Heard + ",\"hands\":" + PeekHand.Shown + ",\"hunts\":" + PipeMode.Hunts + ",\"cuts\":" + ModeController.Cuts + ",\"rings\":" + Sonar.Rings + ",\"edges\":" + Sonar.Edges + ",\"eyes\":" + Sonar.State + ",\"burst\":" + PipeDoor.Bursts + ",\"shells\":" + Car.Shells + ",\"lifted\":" + Car.Lifted + ",\"bus\":\"" + BusSign.Last + "\",\"hunger\":" + F(Mode is StalkerMode ? ((StalkerMode)Mode).Hunger : -1f) + ",\"covers\":" + Covers.Shown + ",\"pipe\":" + DevPipe(v)
                + ",\"paws\":\"" + p.Avatar.PawsOf + "\",\"party\":[" + PartyBalloon.Up + "," + PartyBalloon.Popped + "]" + ",\"othersShod\":" + Net.Shod + ",\"othersHold\":\"" + Net.Holds + "\"" + ",\"way\":\"" + (Mode is BackroomsMode ? ((BackroomsMode)Mode).DevState : "") + "\",\"wayDoors\":" + WayView.Doors + ",\"wayLevers\":" + WayView.Levers + ",\"wayOut\":" + Save.Data.WayOut + ",\"eggs\":\"" + Eggs.Report + "\"" + ",\"drone\":" + (p.Drone != null ? v(p.Drone.transform.position) : "null") + ",\"drones\":" + ModeController.Drones + ",\"sea\":\"" + (PirateView.Now != null ? PirateView.Now.Report : "-") + "\",\"balls\":" + PirateView.Shots + ",\"cabin\":\"" + (Mode is CabinMode ? ((CabinMode)Mode).State : Mode is PoliceMode ? ((PoliceMode)Mode).State : Mode is RoyaleMode ? ((RoyaleMode)Mode).State : Mode is WildsMode ? ((WildsMode)Mode).State : "-") + "\",\"loads\":[" + LoadsView.Count + "," + LoadsView.Mine + "," + LoadsView.Boards + "]"
                + ",\"tube\":[" + ModeController.Fired + "," + ModeController.Changed + "," + ModeController.Blown + "," + (int)p.Changed + "]"
                + ",\"mess\":{\"on\":" + Smear.OnThem + ",\"stuck\":" + Smear.Stuck + ",\"fell\":" + Smear.Fell + ",\"stayed\":" + F(Smear.Stayed) + ",\"lobs\":" + ToolBelt.Lobs + ",\"licks\":" + ToolBelt.Licks + ",\"men\":" + SnowballMode.Snowmen + ",\"suits\":" + SnowSuit.Now + ",\"has\":\"" + p.Tools.Loan + "\",\"cone\":" + (Pint.Nearest(p.HeadPosition).HasValue ? v(Pint.Nearest(p.HeadPosition).Value) : "null") + "}"
                + ",\"portal\":" + (Portal.Up ? "true" : "false") + ",\"pints\":" + Pint.Count + ",\"isle\":" + DevIsland(v) + ",\"cam\":\"" + PeelCam.Photos + " " + PeelCam.Frames + " " + (PeelCam.Recording ? "rec" : "-") + "\",\"blur\":" + F(Rush.Most) + ",\"pyros\":" + Pyro.Burning + ",\"flagBent\":" + Num.S(Cloth2.Bent) + ",\"kicks\":" + Toys.Kicks + ",\"barberCuts\":" + Barber.Cuts + ",\"bandNotes\":" + BandView.Notes + ",\"bandHits\":" + BandView.Hits + ",\"bandMisses\":" + BandView.Misses + ",\"busWait\":" + BusLine.Waiting + ",\"busOn\":" + BusLine.Aboard + ",\"busDone\":" + BusLine.Brung + ",\"jobs\":" + IslandMode.Finished + ",\"taken\":" + IslandMode.Taken + ",\"marks\":" + PartyView.Shown + ",\"kills\":" + ModeController.Kills + ",\"stunts\":" + PlayerRig.Stunts + ",\"farthest\":" + F(PlayerRig.Farthest) + ",\"slide\":" + (Avalanche.Now != null ? F(Avalanche.Now.S) : "-1") + ",\"worked\":" + Gizmo.Worked + ",\"firstPower\":" + (int)Ability.Grapple + ",\"wears\":\"" + Save.Data.Hat + "," + Save.Data.Face + "," + Save.Data.Jacket + "\"" + ",\"odd\":[" + ModeController.Burned + "," + ModeController.Frozen_ + "," + ModeController.Pulled + "," + ModeController.Holed + "],\"caught\":" + ModeController.Caught + ",\"bulk\":" + p.Avatar.transform.localScale.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ",\"puffs\":" + Vapour.Count + ",\"drawn\":" + p.Tools.Drawn_.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ",\"pinch\":" + v((p.Fingertip(false, 0) + p.Fingertip(false, 2)) * 0.5f) + ",\"botFingers\":" + (DevNearest == null ? 6 : Enumerable.Range(0, 6).Count(i => DevNearest.Actor.Avatar.Has(FingerPart.Of(i < 3, i % 3)))) + ",\"film\":\"" + Film.Now + "\",\"job\":\"" + DevRound + "\",\"map\":\"" + World.Map + "\",\"mode\":" + World.Mode + ",\"phase\":\"" + Round.Phase + "\",\"time\":" + Round.Time.ToString("0.0", CultureInfo.InvariantCulture)
                + ",\"shine\":\"" + Shine.Report + "\""
                + ",\"actors\":" + Round.Actors.Count + ",\"things\":" + NetThing.All.Count + ",\"room\":\"" + Net.Code + "\",\"players\":" + Net.PlayerCount + ",\"host\":" + (IsHost ? "true" : "false")
                + ",\"topSpeed\":" + p.Mover.maxJumpSpeed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ",\"vr\":" + (p.InVR ? "true" : "false") + ",\"dead\":" + (p.Dead ? "true" : "false") + ",\"head\":" + v(p.HeadPosition) + ",\"left\":" + v(p.LeftHandVisual.position) + ",\"right\":" + v(p.RightHandVisual.position)
                + ",\"leftFingers\":" + v(p.LeftHandVisual.forward) + ",\"rightFingers\":" + v(p.RightHandVisual.forward) + ",\"leftBack\":" + v(p.LeftHandVisual.up) + ",\"rightBack\":" + v(p.RightHandVisual.up)
                + ",\"rightTip\":" + v(p.InVR ? p.Fingertip(false, 0) : p.RightHandVisual.position) + ",\"aim\":" + v(p.AimRay.direction) + ",\"xp\":" + Save.Data.Xp + ",\"level\":" + Save.Profile.Level + ",\"bananas\":" + Save.Data.Bananas + ",\"holding\":" + (p.RightGrab.Holding ? "true" : "false") + ",\"chunks\":[" + string.Join(",", FindObjectsByType<OreChunk>(FindObjectsSortMode.None).Select(c => v(c.transform.position)).ToArray()) + "],\"arms\":" + ((p.Avatar.Has(BodyPart.LeftArm) ? 1 : 0) + (p.Avatar.Has(BodyPart.RightArm) ? 1 : 0)) + ",\"gone\":\"" + string.Join(" ", Enum.GetValues(typeof(BodyPart)).Cast<BodyPart>().Where(x => !p.Avatar.Has(x)).Select(x => x.ToString()).ToArray()) + "\",\"fingers\":[" + F(p.LeftCurl) + "," + F(p.RightCurl) + "],\"slots\":\"" + string.Join("|", Enumerable.Range(0, p.Tools.Slots.Count).Select(i => (i == p.Tools.Slots.Out ? "*" : "") + Pockets.Label(p.Tools.Slots[i]).Replace("\"", "'")).ToArray()) + "\",\"driving\":" + (p.Driving ? "true" : "false") + ",\"wheel\":" + F(p.Wheel) + ",\"wheelAt\":" + (p.Car != null ? v(p.Car.WheelCentre) : "null") + ",\"carYaw\":" + (p.Car != null ? F(p.Car.Yaw) : "0") + ",\"steer\":" + (p.Car != null ? F(p.Car.Steer) : "0") + ",\"cars\":[" + string.Join(",", FindObjectsByType<Car>(FindObjectsSortMode.None).Select(c => v(c.transform.position)).ToArray()) + "],\"look\":" + (p.AsMonster.HasValue ? (int)p.AsMonster.Value : -1) + ",\"bag\":\"" + (OreSack.Mine != null ? OreSack.Mine.Bag.Count + "/" + OreSack.Mine.Bag.Size + "/" + OreSack.Mine.Bag.Worth : "") + "\",\"bot\":\"" + (DevNearest == null ? "" : string.Join(" ", Enum.GetValues(typeof(BodyPart)).Cast<BodyPart>().Where(x => !DevNearest.Actor.Avatar.Has(x)).Select(x => x.ToString()).ToArray())) + "\",\"botAt\":" + (DevNearest == null ? "null" : v(DevNearest.transform.position)) + ",\"botAlive\":" + (DevNearest != null && DevNearest.Actor.Alive ? "true" : "false") + ",\"botHeld\":" + (DevNearest != null ? DevNearest.Thing.HeldBy : -1) + ",\"holes\":" + (DevNearest != null ? DevNearest.Actor.Avatar.ShotThrough : 0) + ",\"botSeen\":" + (DevNearest != null ? DevNearest.GetComponentsInChildren<Renderer>().Count(x => x.enabled) : 0) + ",\"allHoles\":" + NetThing.All.Values.Where(t => t != null && t.Avatar != null).Sum(t => t.Avatar.ShotThrough) + ",\"scope\":" + (Scope.On ? "true" : "false") + ",\"tool\":\"" + p.Tools.Current + "\",\"gun\":\"" + (p.Tools.Loan != WeaponId.None ? p.Tools.Loan : p.Tools.Gun) + "\",\"status\":\"" + Net.Status.Replace("\n", " ").Replace("\"", "'") + "\",\"parts\":" + NetThing.All.Values.Count(t => t != null && t.Kind == NetThing.Part) + ",\"corpses\":" + NetThing.All.Values.Count(t => t != null && t.Kind == NetThing.Corpse) + ",\"revolver\":" + (RouletteTable.Now != null ? v(RouletteTable.Now.GunAt) : "null") + ",\"myTurn\":" + (RouletteTable.Now != null && RouletteTable.Now.Mine ? "true" : "false") + ",\"items\":[" + string.Join(",", FindObjectsByType<StoryItem>(FindObjectsSortMode.None).Select(c => v(c.transform.position)).ToArray()) + "],\"exit\":" + (Map != null ? v(Map.Exit.position) : "null") + ",\"pieces\":" + Stills.Meshes + ",\"triangles\":" + Stills.Triangles + ",\"pace\":" + Pace.Level + ",\"fps\":" + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("0", CultureInfo.InvariantCulture) + "}");
        }

        void OnApplicationPause(bool paused) { if (paused) Save.Flush(); }
        void OnApplicationQuit() => Save.Flush();
    }
}
