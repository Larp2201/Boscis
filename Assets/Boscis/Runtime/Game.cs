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
            // The browser has its own page with the head while it loads; the headset gets it here, before the submarine is built.
            float show = Page.Here ? 0.1f : 1.5f;
            Loading.Show(Player.Camera.transform, show);
            for (float t = 0f; t < show; t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;
            // The submarine, a piece per picture, so the bar moves.
            if (!Page.Here)
            {
                var lab = GameMap.CreateSlowly("hub", out _ready);
                while (lab.MoveNext()) { Loading.Bar(lab.Current); yield return null; }
                Loading.Bar(1f);
                yield return null;
            }
            GoHub();
            ShowHud("Push the ground with your hands to move.", 6f);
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
            if (_serial == from && IsHost) { if (mode == GameMode.Backrooms && level >= 0) StartBackrooms(level); else StartMode(mode, mapId); }
            else Portal.Arrive();
        }

        /// <summary>THE WAY OUT: everybody falls into this level.</summary>
        public void Deeper(int level) { if (!_leaving && IsHost) StartCoroutine(Leave(GameMode.Backrooms, WayOut.At(level).Map, level)); }
        public void StartBackrooms(int level) { level = WayOut.Clamp(level); StartWorld(WayOut.At(level).Map, (int)GameMode.Backrooms, level); }

        public void GoHub() => StartWorld("hub", -1, 0);

        public void StartMode(GameMode mode, string mapId)
        {
            if (mode == GameMode.Backrooms) { StartBackrooms(Save.Data.WayOut); return; }
            if (!MapCatalog.Exists(mapId) || !MapCatalog.Get(mapId).Fits(mode)) mapId = MapCatalog.CandidatesFor(mode, new System.Random())[0].Id;
            StartWorld(mapId, (int)mode, 0);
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
            // From one submarine to somebody else's (you joined a room, they left it): it's the same one, no need to build it again.
            bool same = Map != null && Map is SubMap && info.Map == "hub" && World.Map == "hub";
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
            if (same) { }
            else if (_ready != null && info.Map == "hub") Map = _ready;
            else { if (_ready != null) Destroy(_ready.gameObject); Map = GameMap.Create(info.Map); }
            _ready = null;
            if (!same) Pace.NewMap();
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
            Player.Avatar.SetCostume(0, false);
            Player.Avatar.SetTint(null);
            Player.Avatar.Heal();
            Player.Tools.NewWorld(Inventory.SlotsFor(Playing));
            Player.Teleport(Map.Spawn.position, Map.Spawn.rotation.eulerAngles.y);
            Net.WorldChanged();
            View = ModeView.Create(info);
            if (info.Map == "hub") HubBoards.Build((SubMap)Map);
            if (Portal.Up) Portal.Arrive();
            else Loading.Show(Player.Camera.transform, 0.45f); // while the new map settles
            Debug.Log($"[Boscis] world {info.Map} mode {info.Mode}");
        }

        public void ApplyMood() { if (Map != null) Map.ApplyMood(Player.Camera, _sun); }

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
            if (Player.Dead) return;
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
            Debug.Log($"[Boscis] fell out of {World.Map} at {me:F1}, back to {at:F1}");
            Player.Teleport(at + Vector3.up * 0.05f, Player.Camera.transform.eulerAngles.y);
        }
        float _fell = -99f;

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
            if (Mode == null || a.Kind != ActKind.Shot && a.Kind != ActKind.Explosion) return;
            foreach (var m in Mode.Monsters) if (m != null) m.Racket(Num.U(a.P), a.Kind == ActKind.Shot ? 40f : 60f);
        }

        /// <summary>Host: somebody asked for something.</summary>
        public void Request(NetAct a)
        {
            var who = FindActor(a.From);
            if (who == null || Mode == null) return;
            switch (a.Kind)
            {
                case ActKind.PickMonster: who.Monster = Monsters.Clamp(a.B); return;
                case ActKind.StartGame:
                    if (who == Me) { if ((GameMode)a.A == GameMode.Backrooms) Deeper(a.B); else Travel((GameMode)a.A, a.S); }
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
                    if (car != null) car.Sit(who, a.B >= 0); else who.Command(new NetAct { Kind = ActKind.Seat, B = -1 });
                    return;
                }
                case ActKind.Steer: { var car = Car.Of(NetThing.Get(a.A)); if (car != null) car.Control(who, a.P.X, a.P.Y, a.P.Z, a.F); return; }
                case ActKind.Rip: if (a.B >= 0 && a.B < FingerPart.End || a.B >= (int)LimbPart.Of(Limb.Body) && a.B <= (int)LimbPart.Of(Limb.LegR2)) Mode.Rip(who, a.A, (BodyPart)a.B, Num.U(a.P)); return;
                case ActKind.Hit:
                {
                    var w = Weapons.Get((WeaponId)(int)a.F);
                    if (w == null || !who.Alive) return;
                    Mode.Hit(who, a.A, Mathf.Clamp(a.B, 0, w.Damage * w.Pellets), Num.U(a.P), w.Id, (int)a.Q.X - 1, a.S, w.Slices ? Mathf.Clamp((int)a.Q.Y, 0, 2) : 0);
                    return;
                }
                case ActKind.Punch: if (who.Alive) Mode.Punch(who, a.A, Mathf.Clamp(a.F, 0f, 9f), (int)a.Q.X - 1); return;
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
                    Player.Tools.Give((WeaponId)a.A, (a.B & 2) != 0);
                    break;
                case ActKind.Stowed: Player.Tools.Stowed(a.A, new Pocket((PocketKind)a.B, (int)a.F)); break;
                case ActKind.Seat: if (a.B == -2) Player.Thrown(Num.U(a.P)); else Player.Ride(Car.Of(NetThing.Get(a.A)), a.B); break;
                case ActKind.Die: Player.SetDead(true); Player.Buzz(1f, 0.4f); break;
                case ActKind.Revive: Player.SetDead(false); break;
                case ActKind.Push: Player.Push(Num.U(a.P)); break;
                case ActKind.Buzz:
                    if (a.A == 1) Player.SpeedScale = a.F;
                    else if (a.A == 2) Player.Flying = a.F > 0f;
                    else if (a.A == 3) EchoMark.Show(a.F);
                    else if (a.A == 4) Player.Boost(a.F, a.P.X);
                    else if (a.A == 5) Player.Stun(a.F);
                    else if (a.A == 9) Sonar.Phase(a.B, a.F);
                    else if (a.A == 8) EchoMark.Ping(a.S, a.F);
                    else if (a.A == 7) Player.Seized(a.B, a.F > 0f, Num.U(a.P));
                    else { Player.Buzz(0.8f, 0.12f); Player.Avatar.Flash(); if (View != null) View.Hurt(); }
                    break;
                case ActKind.Reward:
                    Save.Profile.AddCoins(a.A);
                    Sfx.Play(Sfx.Coin, Player.HeadPosition, 0.8f);
                    ShowHud((string.IsNullOrEmpty(a.S) ? "" : a.S + "\n") + $"+{a.A} coins", 5f);
                    break;
                case ActKind.WayTo: Save.Profile.WayTo(a.A); break;
            }
        }

        public void SendPicks() => Do(new NetAct { Kind = ActKind.PickMonster, B = Save.Data.Monster });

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
        public void DevCoins(string n) => Save.Profile.AddCoins((int)Floats(n)[0]);
        static string F(float x) => x.ToString("0.000", CultureInfo.InvariantCulture);
        static string F(Curl c) => string.Format(CultureInfo.InvariantCulture, "[{0:0.00},{1:0.00},{2:0.00}]", c.Index, c.Middle, c.Thumb);
        public void DevClock(string seconds) { if (Map != null) Map.Lights.SetClock(Floats(seconds)[0]); }

        public void DevWay(string what) { int n; if (int.TryParse(what, out n)) StartBackrooms(n); else { var m = Mode as BackroomsMode; if (m != null) { m.DevWay(what); Debug.Log("[Boscis] " + m.DevState); } } }
        /// <summary>The camera: 'here', 'shutter', 'press SELFIE' goes through DevFind.</summary>
        public void DevCam(string what) { if (what == "here") PeelCam.Spawn(); else if (what == "shutter" && PeelCam.Here != null) PeelCam.Here.Shutter(); }
        public void DevBlur(string n) { Rush.Most = 0f; Save.Data.MotionBlur = (int)Floats(n)[0]; Rush.Refresh(Player); }

        /// <summary>1 it rains, 0 it doesn't, -1 as it comes.</summary>
        public void DevRain(string n) => Rain.Force = (int)Floats(n)[0];
        /// <summary>Core.Style: 0 = by itself, 1 = fast, 2 = pretty, 3 = epic, 4 = your own.</summary>
        public void DevGraphics(string how) { var f = Floats(how); Save.Data.Graphics = (int)f[0]; if (f.Length > 1) Save.Data.OwnLook = (int)f[1]; Pace.Restart(); }
        public void DevSelfRip(string on) { Save.Data.SelfRip = on == "1"; Save.Profile.Touch(); }
        public void DevWrist(string page) => Wrist.DevOpen((int)Floats(page)[0]);
        public void DevPick(string what) => Wrist.DevPick(what);
        /// <summary>A vote in the round: "player" or "bot" in a blackout.</summary>
        public void DevVote(string what) => Do(new NetAct { Kind = ActKind.Vote, S = what });
        public void DevTorch(string on) { if (Player.Torch.On != (on == "1")) Player.Torch.Toggle(); }
        public void DevMonster(string kind) { Save.Data.Monster = (int)Floats(kind)[0]; SendPicks(); }
        public void DevPerk(string _) => Do(new NetAct { Kind = ActKind.Perk, Q = Num.N(Player.Camera.transform.forward) });
        public void DevUnlock(string _) { Save.Profile.UnlockAll(); }
        /// <summary>War: 'flag 1', 'die', 'end', 'class 2', 'calm', 'fall war_japan' (only the film).</summary>
        public void DevWar(string what)
        {
            var war = Mode as WarMode;
            if (war != null) war.DevWar(what);
        }
        string DevRound => Mode is WarMode ? ((WarMode)Mode).Dev : "";

        public void DevRule(string s) { var f = Floats(s); Do(new NetAct { Kind = ActKind.Rule, A = (int)f[0], B = (int)f[1] }); }
        /// <summary>A photo for the lobby screen: hands and texts away.</summary>
        public void DevPhoto(string on) { Player.Photo = on == "1"; }
        public void DevSafe(string on) { ModeController.Invincible = on == "1"; }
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
                for (int up = 0; t.parent != null && up < 9; up++) { t = t.parent; if (t.GetComponent<NetThing>() != null || t.name == "Dynamic") { path = t.name + "/" + path.Split('_')[0]; break; } }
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
            Report("{\"tag\":\"" + tag + "\",\"frame\":" + Time.frameCount + ",\"found\":" + (_found.HasValue ? v(_found.Value) : "null") + ",\"torch\":" + (p.Torch.On ? "true" : "false") + ",\"black\":" + (Map.Lights.Black ? "true" : "false") + ",\"doing\":\"" + p.Doing + "\",\"frights\":" + Dread.Frights + ",\"score\":" + (InfoOf(MyId).HasValue ? InfoOf(MyId).Value.Score : 0) + ",\"extra\":" + Round.Extra + ",\"wrist\":" + (WristMenu.IsOpen ? "true" : "false")
                + ",\"rules\":" + Round.Rules + ",\"stage\":" + Round.Stage + ",\"goal\":\"" + (Round.Goal ?? "").Replace("\n", " ").Replace("\"", "'") + "\",\"color\":[" + Save.Profile.ColorLevel(0) + "," + Save.Profile.ColorLevel(1) + "," + Save.Profile.ColorLevel(2) + "],\"name\":\"" + Save.Data.Name + "\",\"monsters\":[" + DevMonsters(v) + "]"
                + ",\"booms\":" + ModeController.Booms + ",\"music\":\"" + Music.Now + "\",\"said\":\"" + string.Join(" ", Speech.Said.Select(x => x.ToString()).ToArray()) + "\",\"team\":" + (InfoOf(MyId).HasValue ? InfoOf(MyId).Value.Team : 0) + ",\"sea\":\"" + Sea.Dev + "\",\"locals\":[" + string.Join(",", NetThing.All.Values.Where(t => t != null && t.Kind == NetThing.Runner).Select(t => "[\"" + t.Act + "\"," + v(t.transform.position) + "]").ToArray()) + "]"
                + ",\"tape\":" + (Tape.On ? "true" : "false")
                + ",\"front\":\"" + Covers.Front + "\",\"steps\":" + PipeMode.Heard + ",\"hands\":" + PeekHand.Shown + ",\"hunts\":" + PipeMode.Hunts + ",\"cuts\":" + ModeController.Cuts + ",\"rings\":" + Sonar.Rings + ",\"edges\":" + Sonar.Edges + ",\"eyes\":" + Sonar.State + ",\"burst\":" + PipeDoor.Bursts + ",\"hunger\":" + F(Mode is StalkerMode ? ((StalkerMode)Mode).Hunger : -1f) + ",\"covers\":" + Covers.Shown + ",\"pipe\":" + DevPipe(v)
                + ",\"paws\":\"" + p.Avatar.PawsOf + "\",\"party\":[" + PartyBalloon.Up + "," + PartyBalloon.Popped + "]" + ",\"othersHold\":\"" + Net.Holds + "\"" + ",\"way\":\"" + (Mode is BackroomsMode ? ((BackroomsMode)Mode).DevState : "") + "\",\"wayDoors\":" + WayView.Doors + ",\"wayLevers\":" + WayView.Levers + ",\"wayOut\":" + Save.Data.WayOut + ",\"portal\":" + (Portal.Up ? "true" : "false") + ",\"cam\":\"" + PeelCam.Photos + " " + PeelCam.Frames + " " + (PeelCam.Recording ? "rec" : "-") + "\",\"blur\":" + F(Rush.Most) + ",\"kills\":" + ModeController.Kills + ",\"bulk\":" + p.Avatar.transform.localScale.x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + ",\"pinch\":" + v((p.Fingertip(false, 0) + p.Fingertip(false, 2)) * 0.5f) + ",\"botFingers\":" + (DevNearest == null ? 6 : Enumerable.Range(0, 6).Count(i => DevNearest.Actor.Avatar.Has(FingerPart.Of(i < 3, i % 3)))) + ",\"job\":\"" + DevRound + "\",\"map\":\"" + World.Map + "\",\"mode\":" + World.Mode + ",\"phase\":\"" + Round.Phase + "\",\"time\":" + Round.Time.ToString("0.0", CultureInfo.InvariantCulture)
                + ",\"shine\":\"" + Shine.Report + "\""
                + ",\"actors\":" + Round.Actors.Count + ",\"things\":" + NetThing.All.Count + ",\"room\":\"" + Net.Code + "\",\"players\":" + Net.PlayerCount + ",\"host\":" + (IsHost ? "true" : "false")
                + ",\"topSpeed\":" + p.Mover.maxJumpSpeed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ",\"vr\":" + (p.InVR ? "true" : "false") + ",\"dead\":" + (p.Dead ? "true" : "false") + ",\"head\":" + v(p.HeadPosition) + ",\"left\":" + v(p.LeftHandVisual.position) + ",\"right\":" + v(p.RightHandVisual.position)
                + ",\"leftFingers\":" + v(p.LeftHandVisual.forward) + ",\"rightFingers\":" + v(p.RightHandVisual.forward) + ",\"leftBack\":" + v(p.LeftHandVisual.up) + ",\"rightBack\":" + v(p.RightHandVisual.up)
                + ",\"rightTip\":" + v(p.InVR ? p.Fingertip(false, 0) : p.RightHandVisual.position) + ",\"aim\":" + v(p.AimRay.direction) + ",\"coins\":" + Save.Data.Coins + ",\"holding\":" + (p.RightGrab.Holding ? "true" : "false") + ",\"arms\":" + ((p.Avatar.Has(BodyPart.LeftArm) ? 1 : 0) + (p.Avatar.Has(BodyPart.RightArm) ? 1 : 0)) + ",\"gone\":\"" + string.Join(" ", Enum.GetValues(typeof(BodyPart)).Cast<BodyPart>().Where(x => !p.Avatar.Has(x)).Select(x => x.ToString()).ToArray()) + "\",\"fingers\":[" + F(p.LeftCurl) + "," + F(p.RightCurl) + "],\"slots\":\"" + string.Join("|", Enumerable.Range(0, p.Tools.Slots.Count).Select(i => (i == p.Tools.Slots.Out ? "*" : "") + Pockets.Label(p.Tools.Slots[i]).Replace("\"", "'")).ToArray()) + "\",\"driving\":" + (p.Driving ? "true" : "false") + ",\"wheelAt\":" + (p.Car != null ? v(p.Car.WheelCentre) : "null") + ",\"carYaw\":" + (p.Car != null ? F(p.Car.Yaw) : "0") + ",\"cars\":[" + string.Join(",", FindObjectsByType<Car>(FindObjectsSortMode.None).Select(c => v(c.transform.position)).ToArray()) + "],\"look\":" + (p.AsMonster.HasValue ? (int)p.AsMonster.Value : -1) + ",\"bot\":\"" + (DevNearest == null ? "" : string.Join(" ", Enum.GetValues(typeof(BodyPart)).Cast<BodyPart>().Where(x => !DevNearest.Actor.Avatar.Has(x)).Select(x => x.ToString()).ToArray())) + "\",\"botAt\":" + (DevNearest == null ? "null" : v(DevNearest.transform.position)) + ",\"botAlive\":" + (DevNearest != null && DevNearest.Actor.Alive ? "true" : "false") + ",\"botHeld\":" + (DevNearest != null ? DevNearest.Thing.HeldBy : -1) + ",\"holes\":" + (DevNearest != null ? DevNearest.Actor.Avatar.ShotThrough : 0) + ",\"botSeen\":" + (DevNearest != null ? DevNearest.GetComponentsInChildren<Renderer>().Count(x => x.enabled) : 0) + ",\"allHoles\":" + NetThing.All.Values.Where(t => t != null && t.Avatar != null).Sum(t => t.Avatar.ShotThrough) + ",\"scope\":" + (Scope.On ? "true" : "false") + ",\"tool\":\"" + p.Tools.Current + "\",\"gun\":\"" + p.Tools.Gun + "\",\"status\":\"" + Net.Status.Replace("\n", " ").Replace("\"", "'") + "\",\"parts\":" + NetThing.All.Values.Count(t => t != null && t.Kind == NetThing.Part) + ",\"corpses\":" + NetThing.All.Values.Count(t => t != null && t.Kind == NetThing.Corpse) + ",\"items\":[" + string.Join(",", NetThing.All.Values.Where(t => t != null && t.Kind == NetThing.Item).Select(t => v(t.transform.position)).ToArray()) + "],\"exit\":" + (Map != null ? v(Map.Exit.position) : "null") + ",\"pieces\":" + Stills.Meshes + ",\"triangles\":" + Stills.Triangles + ",\"pace\":" + Pace.Level + ",\"fps\":" + (1f / Mathf.Max(0.001f, Time.smoothDeltaTime)).ToString("0", CultureInfo.InvariantCulture) + "}");
        }

        void OnApplicationPause(bool paused) { if (paused) Save.Flush(); }
        void OnApplicationQuit() => Save.Flush();
    }
}
