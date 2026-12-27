using System;
using System.Collections.Generic;
using UnityEngine;
using Boscis.Core;

namespace Boscis
{
    /// <summary>
    /// Multiplayer rooms. Private: everybody types the same code (first one in makes the room). Public: one button, you land
    /// in any room with space. Everybody connects straight to the host (PeerLink in Links.cs), so it needs no accounts or servers
    /// of our own and works between Quest and browser.
    /// Everyone sends where their head and hands are 20 times a second; the host passes it on and runs the game.
    /// If the host leaves, everyone else finds each other again in a new room with the same code.
    /// </summary>
    public class NetSession : MonoBehaviour
    {
        public const int MaxPlayers = 10;

        public string Status { get; private set; } = "Not in a room";
        public bool InRoom => _link != null && _ready;
        public bool IsHost => _link != null && _link.IsHost;
        public bool Busy { get; private set; }
        public int MyId { get; private set; }
        public string Code { get; private set; } = "";
        public bool Public { get; private set; }
        public int PlayerCount => InRoom ? _remotes.Count + 1 : 1;

        PeerLink _link;
        bool _ready;
        readonly Dictionary<int, RemotePlayer> _remotes = new Dictionary<int, RemotePlayer>();
        readonly Dictionary<int, int> _idOf = new Dictionary<int, int>(); // host: peer -> player id
        float _sendTimer, _thingTimer, _joinStarted;
        int _attempt; // goes up when you ask for another room, so an old answer can't land in the new one
        readonly List<ThingState> _things = new List<ThingState>();

        // ---------------------------------------------------------------- joining and leaving

        /// <summary>Make or join the room with this code.</summary>
        public void Join(string code)
        {
            code = RoomCodes.Normalize(code);
            if (code == null || (Busy && !Public && code == Code)) return; // asking for another room while still connecting is fine
            if (InRoom && code == Code) { Status = "You're already in " + code; return; }
            Connect(code, false);
        }

        public void JoinPublic()
        {
            if (Public && (Busy || InRoom)) return;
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
                var wires = Wires.Create();
                if (wires == null) throw new Exception("This version can't play online");
                var link = await PeerLink.Join(wires, code, open, MaxPlayers, () => attempt != _attempt || this == null, t => { if (attempt == _attempt) Status = t; });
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
                if (attempt != _attempt || this == null) return; // you already asked for something else
                Debug.LogWarning("[Boscis] multiplayer: " + e.Message);
                Shutdown();
                Code = "";
                Public = false;
                Status = Friendly(e);
                Game.Instance.ShowHud(Status, 4f);
            }
            finally { if (attempt == _attempt) Busy = false; }
        }

        static string Friendly(Exception e)
        {
            switch (e.Message)
            {
                case "offline": return "Can't reach the matchmaker.\nCheck your internet and try again";
                case "full": return "That room is full";
                case "blocked": return "Your internet and theirs won't connect.\nTry another wifi, or a phone hotspot";
                case "silent": return "That room doesn't answer.\nTry again, or use another code";
                default: return "Couldn't join: " + (e.Message.Length > 60 ? e.Message.Substring(0, 60) : e.Message);
            }
        }

        void SayRoom()
        {
            string where = Public ? "a public room" : "room " + Code;
            Status = !_ready ? "Joining " + where + "..." : $"In {where}, {PlayerCount} player{(PlayerCount == 1 ? "" : "s")}{(IsHost ? " (you're the host)" : "")}";
        }

        /// <summary>You chose to leave.</summary>
        public void Leave()
        {
            bool was = InRoom;
            _attempt++;
            Busy = false;
            Shutdown();
            Status = "Not in a room";
            Code = "";
            Public = false;
            if (was && Game.Instance != null) { Game.Instance.RoomChanged(); Game.Instance.ShowHud("Left the room", 1.5f); }
        }

        void Shutdown()
        {
            if (_link != null) _link.Dispose();
            _link = null;
            _ready = false;
            MyId = 0;
            _idOf.Clear();
            foreach (var r in _remotes.Values) if (r != null) Destroy(r.gameObject);
            _remotes.Clear();
        }

        void OnDestroy() { _attempt++; Shutdown(); }

#if !UNITY_WEBGL || UNITY_EDITOR
        bool _slept;
        /// <summary>Headset off: the game stops. Hang up right away so the others don't wait for us, and come back when you do.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused && InRoom) { _slept = true; _link.Dispose(); }
            else if (!paused && _slept) { _slept = false; if (_link != null) HostGone(); }
        }
#endif

        /// <summary>The host went away: meet everyone else in a fresh room with the same code.</summary>
        async void HostGone()
        {
            string code = Code;
            bool open = Public;
            Shutdown();
            Game.Instance.RoomChanged();
            Game.Instance.ShowHud("Finding everyone again...", 3f);
            Status = "Reconnecting...";
            int attempt = _attempt;
            Busy = true;
            await Awaitable.WaitForSecondsAsync(UnityEngine.Random.Range(1.5f, 3.5f));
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
            if (link.Lost) { HostGone(); return; }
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
                    _link.Wait(90f);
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
                    else if (a.Kind >= ActKind.Shot && ClientMayShow(a.Kind)) { Fx.Show(a); Game.Instance.Overhear(a); Others(peer, NetProtocol.Encode(a), Sure(a.Kind)); }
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
        static bool ClientMayShow(ActKind k) => k == ActKind.Shot || k == ActKind.Sound || k == ActKind.Fx || k == ActKind.LaserShow;
        static bool Sure(ActKind k) => !ClientMayShow(k);

        void Others(int not, byte[] data, bool reliable) { foreach (var p in _idOf.Keys) if (p != not) _link.Send(p, data, reliable); }
        void Everyone(byte[] data, bool reliable) { if (InRoom && IsHost) foreach (var p in _idOf.Keys) _link.Send(p, data, reliable); }

        public void SendWorld(WorldInfo w) { Everyone(NetProtocol.Encode(w), true); if (_link != null) _link.Wait(90f); }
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
                    if (NetProtocol.TryDecode(data, out w) && MapCatalog.Exists(w.Map)) { _link.Wait(90f); g.LoadWorld(w); g.SendPicks(); }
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
        /// <summary>Flood: are they holding their breath?</summary>
        public bool Hushed(int id) { RemotePlayer p; return _remotes.TryGetValue(id, out p) && p != null && ((Doing)p.State.Doing & Doing.Hush) != 0; }

        void Drop(int id)
        {
            RemotePlayer r;
            if (_remotes.TryGetValue(id, out r) && r != null) Destroy(r.gameObject);
            _remotes.Remove(id);
            SayRoom();
        }

        /// <summary>For the automatic playtest: how many of the others have boots or skis instead of hands.</summary>
        /// <summary>What another one holds, as you see it: only if its cloth hangs or its smoke comes out.</summary>
        public string Holds { get { foreach (var r in _remotes.Values) if (r != null && r.Holding != "") return r.Holding; return ""; } }
        public int Shod { get { int n = 0; foreach (var r in _remotes.Values) if (r != null && r.Avatar.Shoes != Footwear.None) n++; return n; } }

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
            var at = p.Shown;
            return new PlayerState
            {
                Id = (byte)MyId, World = Game.Instance.World.Serial,
                Head = Num.N(at.Head), HeadRot = Num.N(at.HeadRot),
                Left = Num.N(at.Left), LeftRot = Num.N(at.LeftRot),
                Right = Num.N(at.Right), RightRot = Num.N(at.RightRot),
                Flags = (byte)LocalActor.FlagsOf(p), Doing = (ushort)p.Doing,
                Fingers = (byte)(Curl.Bits(p.LeftCurl, p.RightCurl) | (p.Tools.Left && p.Tools.Current != ToolKind.Hands ? (byte)Fingers.ToolInLeft : (byte)0)),
                Weapon = p.Tools.Current == ToolKind.Weapon ? (byte)p.Tools.Shooting : p.Tools.Current == ToolKind.Hands ? (byte)0 : (byte)(100 + (int)p.Tools.Current),
                R = (byte)d.R, G = (byte)d.G, B = (byte)d.B,
                Vip = d.Vip, Name = d.Name, Hat = d.Hat, Face = d.Face, Jacket = d.Jacket,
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
            Avatar.Undress(); // no skis, boots or uniform from the last round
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
            Avatar.SetLook(new Color(Mathf.Lerp(0.08f, 1f, r), Mathf.Lerp(0.08f, 1f, g), Mathf.Lerp(0.08f, 1f, b)), s.Hat, s.Face, s.Vip, s.Jacket);
            Avatar.SetName(PlayerName, s.Vip ? new Color(1f, 0.85f, 0.3f) : Color.white);
            ShowTool(s.Weapon, (s.Fingers & (byte)Fingers.ToolInLeft) != 0);
        }

        /// <summary>They hold a flashlight: this is it.</summary>
        public Transform Lamp => _held != null && _tool == (int)WeaponId.Flashlight ? _held.transform : null;
        /// <summary>For the automatic playtest: what's in their hand here, and only if it's all there.</summary>
        public string Holding
        {
            get
            {
                if (_held == null || !_held.activeInHierarchy || _tool >= 100) return "";
                var w = Weapons.Get((WeaponId)_tool);
                return w == null || w.Show && _held.GetComponentInChildren<Pyro>() == null && _held.GetComponentInChildren<Cloth2>() == null ? "" : w.Id.ToString();
            }
        }

        bool _toolLeft;
        void ShowTool(int tool, bool left)
        {
            if (tool == _tool && left == _toolLeft && (_held != null || tool == 0)) return; // (a lost hand takes what it held along: a new one gets it again)
            _tool = tool;
            _toolLeft = left;
            if (_held != null) Destroy(_held);
            _held = null;
            var w = tool < 100 ? Weapons.Get((WeaponId)tool) : null;
            var kind = w != null ? ToolKind.Weapon : tool == 100 + (int)ToolKind.Pickaxe ? ToolKind.Pickaxe : tool == 100 + (int)ToolKind.SpawnGun ? ToolKind.SpawnGun : ToolKind.Hands;
            var hand = left ? Avatar.LeftHand : Avatar.RightHand;
            if (kind == ToolKind.Hands || hand == null) return;
            // The same thing they see themselves: cloth on a flag, smoke from a flare, a string on a bow.
            _held = ToolBelt.BuildTool(kind, w != null ? w.Id : WeaponId.None, null);
            if (_held == null) return;
            _held.transform.SetParent(hand, false);
            _held.transform.localRotation = kind == ToolKind.Pickaxe || w != null && ToolBelt.Stick(w) ? Fist.Stick(Quaternion.identity, left) : Fist.Gun(Quaternion.identity, left);
            _held.transform.localPosition = Fist.Palm;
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
            // In your fist: right where your hand is, not where it was when their machine last heard from yours.
            var me = Game.Instance.Player;
            var fist = me.LeftGrab.Grips(Id) ? me.LeftHandVisual : me.RightGrab.Grips(Id) ? me.RightHandVisual : null;
            if (fist != null)
            {
                Vector3 shift = fist.position + Grabber.ChestToEyes - _head;
                Avatar.Pose(_head + shift, _headRot, _l + shift, _lRot, _r + shift, _rRot, Fingers3(true), Fingers3(false));
                return;
            }
            var f = (PlayerFlags)State.Flags;
            var doing = (Doing)State.Doing;
            Avatar.Effects.Show(doing);
            if ((doing & (Doing.Jet | Doing.Iron)) != 0) f |= PlayerFlags.InVR; // in the air: nobody's walking on their knuckles
            bool lf = (f & PlayerFlags.LeftFist) != 0, rf = (f & PlayerFlags.RightFist) != 0;
            if ((f & PlayerFlags.InVR) == 0) { WalkOnKnuckles(lf, rf); return; }
            Avatar.Pose(_head, _headRot, _l, _lRot, _r, _rRot, Fingers3(true), Fingers3(false));
        }

        Curl Fingers3(bool left)
        {
            var c = Curl.From(State.Fingers, left);
            return _held != null && left == _toolLeft && _tool != 100 + (int)ToolKind.Pickaxe ? Curl.OnGun(c.Index > 0.5f ? 1f : 0f) : c;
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
            bool gun = _held != null && _tool != 100 + (int)ToolKind.Pickaxe;
            Avatar.Pose(head, _headRot, l, lr, r, rr, gun && _toolLeft ? Fingers3(true) : leftBusy || still, gun && !_toolLeft ? Fingers3(false) : rightBusy || still);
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
