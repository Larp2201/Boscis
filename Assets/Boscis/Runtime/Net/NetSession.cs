using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Multiplayer rooms. Private: everybody types the same code (first one in makes the room). Public: one button, you land
    /// in any room with space. Unity Lobby finds the room, Unity Relay carries it, so it works between Quest and browser.
    /// Everyone sends where their head and hands are 20 times a second; the host passes it on and runs the game.
    /// If the host leaves, everyone else finds each other again in a new room with the same code.
    /// </summary>
    public class NetSession : MonoBehaviour
    {
        public const int MaxPlayers = 10;
        const string PublicName = "BOSCIS PUBLIC 3";

        public string Status { get; private set; } = "Not in a room";
        public bool InRoom => _link != null && _ready;
        public bool IsHost => _link != null && _link.IsHost;
        public bool Busy { get; private set; }
        public int MyId { get; private set; }
        public string Code { get; private set; } = "";
        public bool Public { get; private set; }
        /// <summary>No online service: rooms only work between tabs of this browser.</summary>
        public bool TestRoom => _link is TabLink;
        public int PlayerCount => InRoom ? _remotes.Count + 1 : 1;
        public static bool OnlineSetUp => !string.IsNullOrEmpty(Application.cloudProjectId);

        NetLink _link;
        bool _ready;
        string _lobbyId;
        readonly Dictionary<int, RemotePlayer> _remotes = new Dictionary<int, RemotePlayer>();
        readonly Dictionary<int, int> _idOf = new Dictionary<int, int>(); // host: peer -> player id
        float _sendTimer, _thingTimer, _heartbeat, _joinStarted;
        int _attempt; // goes up when you ask for another room, so an old answer can't land in the new one
        readonly List<ThingState> _things = new List<ThingState>();

        static string ConnectionType =>
#if UNITY_WEBGL
            "wss";
#else
            "dtls";
#endif

        // ---------------------------------------------------------------- joining and leaving

        /// <summary>Make or join the room with this code.</summary>
        public void Join(string code)
        {
            code = RoomCodes.Normalize(code);
            if (code == null || Busy) return;
            if (InRoom && code == Code) { Status = "You're already in " + code; return; }
            Connect(code, false);
        }

        public void JoinPublic()
        {
            if (Busy || (InRoom && Public)) return;
            Connect("PUBLIC", true);
        }

        async void Connect(string code, bool open)
        {
            Busy = true;
            bool was = InRoom;
            int attempt = ++_attempt;
            Shutdown();
            if (was) Game.Instance.RoomChanged();
            Code = code;
            Public = open;
            Status = open ? "Looking for a public room..." : "Connecting to " + code + "...";
            try
            {
                NetLink link;
                if (OnlineSetUp) link = await Online(code, open);
                else if (Page.Here) link = await TabLink.Join(code);
                else throw new Exception("project");
                if (attempt != _attempt || this == null) { link.Dispose(); return; }
                _link = link;
                _joinStarted = Time.realtimeSinceStartup;
                if (link.IsHost)
                {
                    MyId = 0;
                    _ready = true;
                    Game.Instance.RoomChanged();
                    Game.Instance.ShowHud(open ? "You're the first one here! Others will drop in." : $"Made room {code}!\nFriends type the same code to join.", 4f);
                }
                SayRoom();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Boscis] multiplayer: " + e);
                Shutdown();
                Code = "";
                Public = false;
                Status = Friendly(e);
                Game.Instance.ShowHud(Status, 4f);
            }
            finally { Busy = false; }
        }

        async Task<NetLink> Online(string code, bool open)
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
#if UNITY_WEBGL
                // Every tab is its own player; otherwise two tabs would be the same person twice.
                options.SetProfile("web" + UnityEngine.Random.Range(100000, 999999));
#endif
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            string me = AuthenticationService.Instance.PlayerId;

            // A room whose host crashed can hang around for a while: if it doesn't answer, use the next one with this code.
            for (int spare = 0; spare < 3; spare++)
            {
                Lobby lobby;
                if (open) lobby = await FindPublic();
                else lobby = await LobbyService.Instance.CreateOrJoinLobbyAsync("BOSCIS3" + code + (spare == 0 ? "" : "-" + spare), "Boscis " + code, MaxPlayers, new CreateLobbyOptions { IsPrivate = true });
                _lobbyId = lobby.Id;
                bool host = lobby.HostId == me;
                string relay = RelayOf(lobby);
                for (int i = 0; i < 8 && !host && relay == null; i++)
                {
                    // The host may still be setting up. (Task.Delay never finishes in a browser; Awaitable does.)
                    await Awaitable.WaitForSecondsAsync(1.2f);
                    lobby = await LobbyService.Instance.GetLobbyAsync(_lobbyId);
                    relay = RelayOf(lobby);
                    host = lobby.HostId == me;
                }
                if (host) return await Host();
                if (relay != null)
                {
                    var link = await TryRelay(relay);
                    if (link != null) return link;
                }
                await LeaveLobby(_lobbyId, me, false);
                _lobbyId = null;
            }
            throw new Exception("The room's host didn't answer. Try another code");
        }

        static async Task<Lobby> FindPublic()
        {
            try
            {
                return await LobbyService.Instance.QuickJoinLobbyAsync(new QuickJoinLobbyOptions
                { Filter = new List<QueryFilter> { new QueryFilter(QueryFilter.FieldOptions.Name, PublicName, QueryFilter.OpOptions.EQ) } });
            }
            catch (LobbyServiceException) // nobody has one open: open one
            {
                return await LobbyService.Instance.CreateLobbyAsync(PublicName, MaxPlayers, new CreateLobbyOptions { IsPrivate = false });
            }
        }

        /// <summary>The relay code, if it was put there by the room's current host.</summary>
        static string RelayOf(Lobby lobby)
        {
            DataObject d, h;
            if (lobby.Data == null || !lobby.Data.TryGetValue("relay", out d) || !lobby.Data.TryGetValue("host", out h)) return null;
            return h.Value == lobby.HostId && !string.IsNullOrEmpty(d.Value) ? d.Value : null;
        }

        async Task<NetLink> Host()
        {
            var alloc = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
            var link = new RelayLink(new RelayServerData(alloc, ConnectionType), true);
            await LobbyService.Instance.UpdateLobbyAsync(_lobbyId, new UpdateLobbyOptions
            {
                Data = new Dictionary<string, DataObject>
                {
                    { "relay", new DataObject(DataObject.VisibilityOptions.Member, joinCode) },
                    { "host", new DataObject(DataObject.VisibilityOptions.Member, AuthenticationService.Instance.PlayerId) },
                },
            });
            return link;
        }

        static async Task<NetLink> TryRelay(string relay)
        {
            RelayLink link = null;
            try
            {
                var join = await RelayService.Instance.JoinAllocationAsync(relay);
                link = new RelayLink(new RelayServerData(join, ConnectionType), false);
                float until = Time.realtimeSinceStartup + 9f;
                while (Time.realtimeSinceStartup < until)
                {
                    await Awaitable.NextFrameAsync();
                    link.Tick();
                    int peer;
                    byte[] data;
                    var ev = link.Next(out peer, out data);
                    if (ev == LinkEvent.Connected) return link;
                    if (ev == LinkEvent.Gone) break;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Boscis] relay: " + e.Message); }
            if (link != null) link.Dispose();
            return null;
        }

        static string Friendly(Exception e)
        {
            string m = e.Message ?? "";
            if (e is ServicesInitializationException || m.IndexOf("project", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Online play isn't switched on yet\n(the owner has to add the Unity project ID)";
            if (m.IndexOf("full", StringComparison.OrdinalIgnoreCase) >= 0) return "That room is full";
            return "Couldn't join: " + (m.Length > 60 ? m.Substring(0, 60) : m);
        }

        void SayRoom()
        {
            string where = Public ? "a public room" : "room " + Code;
            Status = !_ready ? "Joining " + where + "..." : $"In {where}, {PlayerCount} player{(PlayerCount == 1 ? "" : "s")}{(IsHost ? " (you're the host)" : "")}"
                + (TestRoom ? "\nTEST ROOM: only tabs of this browser" : "");
        }

        /// <summary>You chose to leave.</summary>
        public void Leave()
        {
            bool was = InRoom;
            _attempt++;
            Shutdown();
            Status = "Not in a room";
            Code = "";
            Public = false;
            if (was && Game.Instance != null) { Game.Instance.RoomChanged(); Game.Instance.ShowHud("Left the room", 1.5f); }
        }

        static async Task LeaveLobby(string lobby, string me, bool close)
        {
            try
            {
                if (close) await LobbyService.Instance.DeleteLobbyAsync(lobby);
                else await LobbyService.Instance.RemovePlayerAsync(lobby, me);
            }
            catch (Exception) { /* already gone */ }
        }

        void Shutdown()
        {
            if (!string.IsNullOrEmpty(_lobbyId) && AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn)
                _ = LeaveLobby(_lobbyId, AuthenticationService.Instance.PlayerId, IsHost); // a host takes the room down; the others remake it
            _lobbyId = null;
            if (_link != null) _link.Dispose();
            _link = null;
            _ready = false;
            MyId = 0;
            _idOf.Clear();
            foreach (var r in _remotes.Values) if (r != null) Destroy(r.gameObject);
            _remotes.Clear();
        }

        void OnDestroy() { _attempt++; Shutdown(); }

        /// <summary>The host went away: meet everyone else in a fresh room with the same code.</summary>
        async void HostGone()
        {
            string code = Code;
            bool open = Public;
            Shutdown();
            Game.Instance.RoomChanged();
            Game.Instance.ShowHud("The host left. Finding everyone again...", 3f);
            Status = "The host left. Reconnecting...";
            int attempt = _attempt;
            Busy = true;
            await Awaitable.WaitForSecondsAsync(UnityEngine.Random.Range(1.5f, 3.5f));
            Busy = false;
            if (attempt == _attempt && this != null) Connect(code, open);
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (_link == null) return;
            var link = _link;
            link.Tick();
            int peer;
            byte[] data;
            LinkEvent ev;
            while (_link == link && (ev = link.Next(out peer, out data)) != LinkEvent.None)
            {
                try
                {
                    if (link.IsHost) HostEvent(ev, peer, data);
                    else ClientEvent(ev, data);
                }
                catch (Exception e) { Debug.LogException(e); } // one bad message mustn't stop the rest
            }
            if (_link != link) return;
            if (!_ready)
            {
                if (Time.realtimeSinceStartup - _joinStarted > 15f) { Leave(); Status = "The room didn't answer"; }
                return;
            }

            _sendTimer -= Time.unscaledDeltaTime;
            if (_sendTimer <= 0f)
            {
                _sendTimer = 0.05f;
                var bytes = NetProtocol.Encode(MyState());
                if (IsHost) foreach (var p in _idOf.Keys) link.Send(p, bytes, false);
                else link.Send(0, bytes, false);
            }
            if (!IsHost) return;
            _thingTimer -= Time.unscaledDeltaTime;
            if (_thingTimer <= 0f && _idOf.Count > 0) { _thingTimer = 0.09f; SendThings(); }
            _heartbeat -= Time.unscaledDeltaTime;
            if (_heartbeat <= 0f && _lobbyId != null) { _heartbeat = 15f; _ = Heartbeat(_lobbyId); }
        }

        static async Task Heartbeat(string lobby)
        {
            try { await LobbyService.Instance.SendHeartbeatPingAsync(lobby); } catch (Exception) { }
        }

        void SendThings()
        {
            _things.Clear();
            foreach (var t in NetThing.All.Values) if (t != null && t.Due(Time.time)) _things.Add(t.State());
            for (int i = 0; i < _things.Count; i += NetProtocol.ThingsPerPacket)
            {
                var bytes = NetProtocol.EncodeThings(Game.Instance.World.Serial, _things, i, Mathf.Min(NetProtocol.ThingsPerPacket, _things.Count - i));
                foreach (var p in _idOf.Keys) _link.Send(p, bytes, false);
            }
        }

        // ---------------------------------------------------------------- host

        void HostEvent(LinkEvent ev, int peer, byte[] data)
        {
            int id;
            switch (ev)
            {
                case LinkEvent.Connected:
                    if (_idOf.Count >= MaxPlayers - 1) { _link.Kick(peer); return; }
                    id = 1;
                    while (_remotes.ContainsKey(id)) id++;
                    _idOf[peer] = id;
                    _link.Send(peer, NetProtocol.Welcome((byte)id), true);
                    _link.Send(peer, NetProtocol.Encode(Game.Instance.World), true);
                    _link.Send(peer, NetProtocol.Encode(Game.Instance.Round), true);
                    var r = RemotePlayer.Create(id);
                    _remotes[id] = r;
                    r.PutAt(Game.Instance.Map.Spawn.position + Vector3.up * 0.9f);
                    Game.Instance.PlayerJoined(r);
                    SayRoom();
                    return;
                case LinkEvent.Gone:
                    if (!_idOf.TryGetValue(peer, out id)) return;
                    _idOf.Remove(peer);
                    foreach (var p in _idOf.Keys) _link.Send(p, NetProtocol.Simple(NetProtocol.LeftMessage, (byte)id), true);
                    Game.Instance.PlayerLeft(id);
                    Drop(id);
                    return;
            }
            if (!_idOf.TryGetValue(peer, out id) || data.Length == 0) return;
            switch (data[0])
            {
                case NetProtocol.StateMessage:
                    PlayerState s;
                    if (!NetProtocol.TryDecode(data, out s)) return;
                    s.Id = (byte)id; // nobody gets to say they're someone else
                    _remotes[id].Apply(s);
                    Others(peer, NetProtocol.Encode(s), false);
                    return;
                case NetProtocol.ActMessage:
                    NetAct a;
                    if (!NetProtocol.TryDecode(data, out a)) return;
                    a.From = id;
                    if (a.Kind < ActKind.Teleport) Game.Instance.Request(a);
                    else if (a.Kind >= ActKind.Shot && ClientMayShow(a.Kind)) { Fx.Show(a); Others(peer, NetProtocol.Encode(a), Sure(a.Kind)); }
                    return;
                case NetProtocol.VoiceMessage:
                    if (data.Length < 3 || data.Length > 2000) return;
                    data[1] = (byte)id;
                    Voice.Hear(id, data);
                    Others(peer, data, false);
                    return;
            }
        }

        /// <summary>Players may show their own shots and noises; what happens to people is up to the host.</summary>
        static bool ClientMayShow(ActKind k) => k == ActKind.Shot || k == ActKind.Sound || k == ActKind.Fx;
        static bool Sure(ActKind k) => !(k == ActKind.Shot || k == ActKind.Sound || k == ActKind.Fx);

        void Others(int not, byte[] data, bool reliable) { foreach (var p in _idOf.Keys) if (p != not) _link.Send(p, data, reliable); }
        void Everyone(byte[] data, bool reliable) { if (InRoom && IsHost) foreach (var p in _idOf.Keys) _link.Send(p, data, reliable); }

        public void SendWorld(WorldInfo w) => Everyone(NetProtocol.Encode(w), true);
        public void SendRound(RoundInfo r) => Everyone(NetProtocol.Encode(r), true);
        public void ThingGone(int id) => Everyone(NetProtocol.Encode(new NetAct { Kind = ActKind.Despawn, A = id }), true);

        /// <summary>Something everybody should see. From a client it goes past the host.</summary>
        public void Broadcast(NetAct a)
        {
            if (!InRoom) return;
            var bytes = NetProtocol.Encode(a);
            if (IsHost) Everyone(bytes, Sure(a.Kind));
            else if (ClientMayShow(a.Kind)) _link.Send(0, bytes, Sure(a.Kind));
        }

        /// <summary>To one player, or from a client to the host (0).</summary>
        public void SendAct(int id, NetAct a)
        {
            if (!InRoom) return;
            var bytes = NetProtocol.Encode(a);
            if (!IsHost) { _link.Send(0, bytes, true); return; }
            foreach (var kv in _idOf) if (kv.Value == id) { _link.Send(kv.Key, bytes, true); return; }
        }

        public void SendVoice(byte[] mulaw)
        {
            if (!InRoom) return;
            var bytes = NetProtocol.EncodeVoice((byte)MyId, mulaw);
            if (IsHost) Everyone(bytes, false);
            else _link.Send(0, bytes, false);
        }

        // ---------------------------------------------------------------- client

        void ClientEvent(LinkEvent ev, byte[] data)
        {
            if (ev == LinkEvent.Gone) { HostGone(); return; }
            if (ev != LinkEvent.Data || data.Length == 0) return;
            var g = Game.Instance;
            if (data[0] == NetProtocol.WelcomeMessage)
            {
                if (data.Length < 3 || data[2] != NetProtocol.Version)
                {
                    Leave();
                    Status = "That room has a different version of Boscis.\nUpdate (or refresh the page) and try again";
                    g.ShowHud(Status, 5f);
                    return;
                }
                MyId = data[1];
                _ready = true;
                g.RoomChanged();
                SayRoom();
                g.ShowHud(Public ? "You're in a public room!" : $"Joined room {Code}!", 2.5f);
                return;
            }
            if (!_ready) return;
            switch (data[0])
            {
                case NetProtocol.WorldMessage:
                    WorldInfo w;
                    if (NetProtocol.TryDecode(data, out w) && MapCatalog.Exists(w.Map)) { g.LoadWorld(w); g.SendPicks(); }
                    return;
                case NetProtocol.RoundMessage:
                    RoundInfo r;
                    if (NetProtocol.TryDecode(data, out r)) g.HearRound(r);
                    return;
                case NetProtocol.StateMessage:
                    PlayerState s;
                    if (!NetProtocol.TryDecode(data, out s) || s.Id == MyId) return;
                    RemotePlayer p;
                    if (!_remotes.TryGetValue(s.Id, out p) || p == null) { p = _remotes[s.Id] = RemotePlayer.Create(s.Id); SayRoom(); }
                    p.Apply(s);
                    return;
                case NetProtocol.LeftMessage: if (data.Length > 1) Drop(data[1]); return;
                case NetProtocol.ThingsMessage:
                    byte serial;
                    List<ThingState> things;
                    if (NetProtocol.TryDecodeThings(data, out serial, out things) && serial == g.World.Serial) foreach (var t in things) NetThing.Hear(t);
                    return;
                case NetProtocol.ActMessage:
                    NetAct a;
                    if (!NetProtocol.TryDecode(data, out a)) return;
                    if (a.Kind == ActKind.Despawn) { var t = NetThing.Get(a.A); if (t != null && t.Puppet) Destroy(t.gameObject); }
                    else if (a.Kind >= ActKind.Shot) Fx.Show(a);
                    else if (a.Kind >= ActKind.Teleport) g.Obey(a);
                    return;
                case NetProtocol.VoiceMessage: if (data.Length > 2) Voice.Hear(data[1], data); return;
            }
        }

        // ---------------------------------------------------------------- players

        public RemotePlayer Remote(int id) { RemotePlayer p; return _remotes.TryGetValue(id, out p) ? p : null; }
        public IEnumerable<RemotePlayer> Remotes => _remotes.Values;

        void Drop(int id)
        {
            RemotePlayer r;
            if (_remotes.TryGetValue(id, out r) && r != null) Destroy(r.gameObject);
            _remotes.Remove(id);
            SayRoom();
        }

        /// <summary>A new map: everyone disappears until they've arrived too.</summary>
        public void WorldChanged()
        {
            Voice.Forget();
            foreach (var r in _remotes.Values) if (r != null) r.NewWorld();
        }

        PlayerState MyState()
        {
            var p = Game.Instance.Player;
            var d = Save.Data;
            return new PlayerState
            {
                Id = (byte)MyId, World = Game.Instance.World.Serial,
                Head = Num.N(p.HeadPosition), HeadRot = Num.N(p.Camera.transform.rotation),
                Left = Num.N(p.LeftHandVisual.position), LeftRot = Num.N(p.LeftHandVisual.rotation),
                Right = Num.N(p.RightHandVisual.position), RightRot = Num.N(p.RightHandVisual.rotation),
                Flags = (byte)LocalActor.FlagsOf(p),
                Weapon = p.Tools.Current == ToolKind.Weapon ? (byte)p.Tools.Shooting : p.Tools.Current == ToolKind.Hands ? (byte)0 : (byte)(100 + (int)p.Tools.Current),
                R = (byte)d.R, G = (byte)d.G, B = (byte)d.B,
                Vip = d.Vip, Name = d.Name, Hat = d.Hat, Face = d.Face,
            };
        }
    }

    /// <summary>Another player's monkey, smoothly following what the network says.</summary>
    public class RemotePlayer : MonoBehaviour
    {
        public int Id { get; private set; }
        public string PlayerName { get; private set; } = "MONKEY";
        public PlayerState State;
        public MonkeyAvatar Avatar { get; private set; }
        /// <summary>They've loaded the map you're on.</summary>
        public bool Here { get; private set; }

        Vector3 _head, _l, _r;
        Quaternion _headRot = Quaternion.identity, _lRot = Quaternion.identity, _rRot = Quaternion.identity;
        bool _snap = true;
        int _tool = -1;
        GameObject _held;

        public static RemotePlayer Create(int id)
        {
            var go = new GameObject("Player_" + id);
            DontDestroyOnLoad(go);
            var p = go.AddComponent<RemotePlayer>();
            p.Id = id;
            p.State = new PlayerState { HeadRot = System.Numerics.Quaternion.Identity, LeftRot = System.Numerics.Quaternion.Identity, RightRot = System.Numerics.Quaternion.Identity };
            p.Avatar = MonkeyAvatar.Create(go.transform, false, Layers.Actor);
            p.Avatar.MakeTarget(id);
            p.Avatar.gameObject.SetActive(false);
            return p;
        }

        public void NewWorld()
        {
            Here = false;
            _snap = true;
            Avatar.SetCostume(0, false);
            Avatar.SetTint(null);
            Avatar.Heal();
            Avatar.gameObject.SetActive(false);
        }

        /// <summary>The host just told them to go here: believe that until their own machine reports in.</summary>
        public void PutAt(Vector3 head)
        {
            State.Head = Num.N(head);
            State.Left = Num.N(head + new Vector3(-0.25f, -0.35f, 0.2f));
            State.Right = Num.N(head + new Vector3(0.25f, -0.35f, 0.2f));
            _snap = true;
        }

        public void Apply(PlayerState s)
        {
            if (s.World != Game.Instance.World.Serial) { s.Head = State.Head; s.Left = State.Left; s.Right = State.Right; State = s; return; }
            if (!Here) { Here = true; _snap = true; Avatar.gameObject.SetActive(true); }
            State = s;
            PlayerName = Names.Clean(s.Name, "MONKEY");
            float r, g, b;
            Profile.ColorFromCode(s.R, s.G, s.B, out r, out g, out b);
            Avatar.SetLook(new Color(Mathf.Lerp(0.08f, 1f, r), Mathf.Lerp(0.08f, 1f, g), Mathf.Lerp(0.08f, 1f, b)), s.Hat, s.Face, s.Vip);
            Avatar.SetName(PlayerName, s.Vip ? new Color(1f, 0.85f, 0.3f) : Color.white);
            ShowTool(s.Weapon);
        }

        void ShowTool(int tool)
        {
            if (tool == _tool) return;
            _tool = tool;
            if (_held != null) Destroy(_held);
            _held = null;
            var w = tool < 100 ? Weapons.Get((WeaponId)tool) : null;
            string model = w != null ? w.Model : tool == 100 + (int)ToolKind.Pickaxe ? "Pickaxe" : tool == 100 + (int)ToolKind.SpawnGun ? "SpawnGun" : null;
            if (model == null) return;
            _held = Make.Model(model, Avatar.RightHand);
            if (_held == null) return;
            _held.transform.localRotation = (model == "Pickaxe" ? Fist.Stick(Quaternion.identity, false) : Fist.Gun(Quaternion.identity, false)) * _held.transform.localRotation;
            Layers.SetRecursive(_held, Layers.Actor);
        }

        void LateUpdate()
        {
            if (!Here) return;
            Vector3 head = Num.U(State.Head);
            float k = _snap || (head - _head).sqrMagnitude > 16f ? 1f : 1f - Mathf.Exp(-18f * Time.deltaTime);
            _snap = false;
            _head = Vector3.Lerp(_head, head, k);
            _headRot = Quaternion.Slerp(_headRot, Num.U(State.HeadRot), k);
            _l = Vector3.Lerp(_l, Num.U(State.Left), k);
            _r = Vector3.Lerp(_r, Num.U(State.Right), k);
            _lRot = Quaternion.Slerp(_lRot, Num.U(State.LeftRot), k);
            _rRot = Quaternion.Slerp(_rRot, Num.U(State.RightRot), k);
            var f = (PlayerFlags)State.Flags;
            bool lf = (f & PlayerFlags.LeftFist) != 0, rf = (f & PlayerFlags.RightFist) != 0;
            if ((f & PlayerFlags.InVR) == 0) { WalkOnKnuckles(lf, rf); return; }
            Avatar.Pose(_head, _headRot, _l, _lRot, _r, _rRot, lf, rf);
        }

        float _phase, _onGround;
        Vector3 _walkedFrom;

        /// <summary>
        /// PC and phone players have no real hands to show. What they send is where they see their own hands, up in the air:
        /// from outside that looks like hovering. So put empty hands on the floor and let them walk.
        /// </summary>
        void WalkOnKnuckles(bool leftBusy, bool rightBusy)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 moved = _head - _walkedFrom;
            _walkedFrom = _head;
            moved.y = 0;
            float speed = Mathf.Min(8f, moved.magnitude / dt), amp = Mathf.Clamp01(speed / 3f);
            _phase += dt * speed * 2.6f;
            RaycastHit hit;
            bool ground = Physics.Raycast(_head, Vector3.down, out hit, 1.15f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            _onGround = Mathf.MoveTowards(_onGround, ground ? 1f : 0f, dt * 7f);
            Vector3 fwd = Vector3.ProjectOnPlane(_headRot * Vector3.forward, Vector3.up);
            if (fwd.sqrMagnitude < 1e-3f) fwd = Vector3.forward;
            var yaw = Quaternion.LookRotation(fwd);
            Vector3 floor = ground ? hit.point : _head + Vector3.down * 0.95f;
            Vector3 head = _head + Vector3.down * (0.13f - Mathf.Abs(Mathf.Sin(_phase)) * 0.08f * amp) * _onGround;
            Vector3 l = _l, r = _r;
            Quaternion lr = _lRot, rr = _rRot;
            if (!leftBusy) Plant(-1f, 0f, amp, floor, yaw, ref l, ref lr);
            if (!rightBusy) Plant(1f, Mathf.PI, amp, floor, yaw, ref r, ref rr);
            bool still = _onGround > 0.5f && amp < 0.05f;
            Avatar.Pose(head, _headRot, l, lr, r, rr, leftBusy || still, rightBusy || still);
        }

        void Plant(float side, float offset, float amp, Vector3 floor, Quaternion yaw, ref Vector3 hand, ref Quaternion rot)
        {
            float p = _phase + offset;
            Vector3 at = floor + yaw * new Vector3(side * 0.27f, 0.05f + Mathf.Max(0f, Mathf.Cos(p)) * 0.2f * amp, 0.16f + Mathf.Sin(p) * 0.32f * amp);
            hand = Vector3.Lerp(hand, at, _onGround);
            rot = Quaternion.Slerp(rot, yaw * Quaternion.Euler(0, side * -8f, 0), _onGround);
        }
    }
}
