using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using UnityEngine;
using Boscis.Core;
using NVector3 = System.Numerics.Vector3;
using NQuat = System.Numerics.Quaternion;

namespace Boscis
{
    /// <summary>
    /// Multiplayer rooms by code (Gorilla Tag style). Typing a code creates the room if it doesn't exist or joins
    /// it if it does (Unity Lobby). The first player hosts through Unity Relay; everyone sends where their head
    /// and hands are ~15 times a second and the host passes it on. Works between the Quest app and the browser.
    /// </summary>
    public class NetSession : MonoBehaviour
    {
        public const int MaxPlayers = 10;

        public string Status { get; private set; } = "Not in a room";
        public bool InRoom => _driver.IsCreated && (_isHost || _server.IsCreated) && _connected;
        public bool IsHost => _isHost;
        public string Code { get; private set; }
        public int PlayerCount => _remotes.Count + (InRoom ? 1 : 0);
        /// <summary>The map the host is on (clients follow it).</summary>
        public string HostMap { get; private set; }

        NetworkDriver _driver;
        NetworkConnection _server;                    // client -> host
        readonly List<NetworkConnection> _clients = new List<NetworkConnection>();   // host -> clients
        readonly Dictionary<NetworkConnection, byte> _ids = new Dictionary<NetworkConnection, byte>();
        readonly Dictionary<byte, RemoteMonkey> _remotes = new Dictionary<byte, RemoteMonkey>();
        bool _isHost, _connected, _busy;
        byte _myId, _nextId = 1;
        string _lobbyId;
        float _sendTimer, _heartbeat;

        static string ConnectionType =>
#if UNITY_WEBGL
            "wss";
#else
            "dtls";
#endif

        public async void Join(string code)
        {
            if (_busy) return;
            code = RoomCodes.Normalize(code);
            if (code == null) return;
            if (InRoom && code == Code) { Status = $"Already in {code}"; return; }
            _busy = true;
            try
            {
                Leave();
                Status = "Connecting to " + code + "...";
                Code = code;
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();

                var lobby = await LobbyService.Instance.CreateOrJoinLobbyAsync("BOSCIS" + code, "Boscis " + code, MaxPlayers,
                    new CreateLobbyOptions { IsPrivate = true });
                _lobbyId = lobby.Id;
                bool host = lobby.HostId == AuthenticationService.Instance.PlayerId;
                string relayCode = Relay(lobby);
                if (!host && relayCode == null)
                {
                    // The room's host may still be setting up: wait a little for the relay code.
                    for (int i = 0; i < 12 && relayCode == null; i++)
                    {
                        await Task.Delay(1000);
                        lobby = await LobbyService.Instance.GetLobbyAsync(_lobbyId);
                        relayCode = Relay(lobby);
                        host = lobby.HostId == AuthenticationService.Instance.PlayerId;
                        if (host) break;
                    }
                }
                if (host) await StartHost();
                else if (relayCode != null) await StartClient(relayCode);
                else throw new Exception("The room's host didn't answer");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Boscis] multiplayer: " + e);
                Status = Friendly(e);
                Shutdown();
            }
            finally { _busy = false; }
        }

        static string Relay(Lobby lobby)
        {
            DataObject d;
            return lobby.Data != null && lobby.Data.TryGetValue("relay", out d) && !string.IsNullOrEmpty(d.Value) ? d.Value : null;
        }

        static string Friendly(Exception e)
        {
            string m = e.Message ?? "";
            if (e is ServicesInitializationException || m.Contains("project") || m.Contains("Project"))
                return "Multiplayer isn't set up yet\n(needs the Unity Cloud project ID)";
            if (m.Contains("full") || m.Contains("Full")) return "That room is full";
            return "Couldn't join: " + (m.Length > 60 ? m.Substring(0, 60) : m);
        }

        async Task StartHost()
        {
            var alloc = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
            await LobbyService.Instance.UpdateLobbyAsync(_lobbyId, new UpdateLobbyOptions
            {
                Data = new Dictionary<string, DataObject> { { "relay", new DataObject(DataObject.VisibilityOptions.Member, joinCode) } },
            });
            var data = new RelayServerData(alloc, ConnectionType);
            CreateDriver(ref data);
            if (_driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new Exception("couldn't start hosting");
            if (_driver.Listen() != 0) throw new Exception("couldn't listen");
            _isHost = true;
            _connected = true;
            _myId = 0;
            Status = $"In room {Code} (you're the host)";
            Game.Instance.ShowHud($"Made room {Code}! Friends type the same code to join.", 3f);
        }

        async Task StartClient(string relayCode)
        {
            var join = await RelayService.Instance.JoinAllocationAsync(relayCode);
            var data = new RelayServerData(join, ConnectionType);
            CreateDriver(ref data);
            _driver.Bind(NetworkEndpoint.AnyIpv4);
            _server = _driver.Connect(data.Endpoint);
            _isHost = false;
            Status = $"Joining {Code}...";
        }

        void CreateDriver(ref RelayServerData data)
        {
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref data);
#if UNITY_WEBGL
            _driver = NetworkDriver.Create(new WebSocketNetworkInterface(), settings);
#else
            _driver = NetworkDriver.Create(settings);
#endif
        }

        public void Leave()
        {
            if (!string.IsNullOrEmpty(_lobbyId) && AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn)
            {
                string lobby = _lobbyId, me = AuthenticationService.Instance.PlayerId;
                _ = LeaveLobby(lobby, me);
            }
            _lobbyId = null;
            Shutdown();
            Status = "Not in a room";
            Code = null;
        }

        static async Task LeaveLobby(string lobby, string me)
        {
            try { await LobbyService.Instance.RemovePlayerAsync(lobby, me); }
            catch (Exception) { /* already gone */ }
        }

        void Shutdown()
        {
            if (_driver.IsCreated)
            {
                foreach (var c in _clients) if (c.IsCreated) _driver.Disconnect(c);
                if (_server.IsCreated) _driver.Disconnect(_server);
                _driver.ScheduleUpdate().Complete();
                _driver.Dispose();
            }
            _driver = default;
            _server = default;
            _clients.Clear();
            _ids.Clear();
            foreach (var r in _remotes.Values) if (r != null) Destroy(r.gameObject);
            _remotes.Clear();
            _isHost = _connected = false;
            HostMap = null;
        }

        void OnDestroy() => Leave();

        void Update()
        {
            if (!_driver.IsCreated) return;
            _driver.ScheduleUpdate().Complete();
            if (_isHost) HostUpdate(); else ClientUpdate();

            _sendTimer -= Time.deltaTime;
            if (_connected && _sendTimer <= 0f)
            {
                _sendTimer = 1f / 15f;
                var bytes = NetProtocol.Encode(MyState());
                if (_isHost) foreach (var c in _clients) Send(c, bytes);
                else Send(_server, bytes);
            }
            if (_isHost)
            {
                _heartbeat -= Time.deltaTime;
                if (_heartbeat <= 0f && _lobbyId != null)
                {
                    _heartbeat = 15f;
                    _ = Heartbeat(_lobbyId);
                }
            }
        }

        static async Task Heartbeat(string lobby)
        {
            try { await LobbyService.Instance.SendHeartbeatPingAsync(lobby); } catch (Exception) { }
        }

        void HostUpdate()
        {
            NetworkConnection c;
            while ((c = _driver.Accept()) != default)
            {
                if (_clients.Count >= MaxPlayers - 1) { _driver.Disconnect(c); continue; }
                _clients.Add(c);
                byte id = _nextId++;
                if (_nextId == 0) _nextId = 1;
                _ids[c] = id;
                Send(c, NetProtocol.Simple(NetProtocol.WelcomeMessage, id));
                Status = $"In room {Code} (you're the host)";
            }
            for (int i = _clients.Count - 1; i >= 0; i--)
            {
                var conn = _clients[i];
                NetworkEvent.Type ev;
                DataStreamReader reader;
                while ((ev = _driver.PopEventForConnection(conn, out reader)) != NetworkEvent.Type.Empty)
                {
                    if (ev == NetworkEvent.Type.Data)
                    {
                        var bytes = Read(ref reader);
                        PlayerState s;
                        if (!NetProtocol.TryDecode(bytes, out s)) continue;
                        s.Id = _ids[conn];
                        Apply(s);
                        var fwd = NetProtocol.Encode(s);
                        foreach (var other in _clients) if (other != conn) Send(other, fwd);
                    }
                    else if (ev == NetworkEvent.Type.Disconnect)
                    {
                        byte id = _ids[conn];
                        Drop(id);
                        foreach (var other in _clients) if (other != conn) Send(other, NetProtocol.Simple(NetProtocol.LeftMessage, id));
                        _ids.Remove(conn);
                        _clients.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        void ClientUpdate()
        {
            NetworkEvent.Type ev;
            DataStreamReader reader;
            while ((ev = _server.PopEvent(_driver, out reader)) != NetworkEvent.Type.Empty)
            {
                switch (ev)
                {
                    case NetworkEvent.Type.Connect:
                        _connected = true;
                        Status = $"In room {Code}";
                        Game.Instance.ShowHud($"Joined room {Code}!", 2f);
                        break;
                    case NetworkEvent.Type.Data:
                        var bytes = Read(ref reader);
                        if (bytes.Length == 2 && bytes[0] == NetProtocol.WelcomeMessage) { _myId = bytes[1]; break; }
                        if (bytes.Length == 2 && bytes[0] == NetProtocol.LeftMessage) { Drop(bytes[1]); break; }
                        PlayerState s;
                        if (NetProtocol.TryDecode(bytes, out s))
                        {
                            Apply(s);
                            if (s.Id == 0 && !string.IsNullOrEmpty(s.Map)) HostMap = s.Map;
                        }
                        break;
                    case NetworkEvent.Type.Disconnect:
                        Game.Instance.ShowHud("Lost connection to the room", 2f);
                        Shutdown();
                        Status = "Disconnected";
                        return;
                }
            }
        }

        void Apply(PlayerState s)
        {
            if (!_isHost && s.Id == _myId) return;
            RemoteMonkey r;
            if (!_remotes.TryGetValue(s.Id, out r) || r == null)
            {
                r = RemoteMonkey.Create(s.Id);
                _remotes[s.Id] = r;
            }
            r.Apply(s, Game.Instance.Map != null ? Game.Instance.Map.Id : "");
        }

        void Drop(byte id)
        {
            RemoteMonkey r;
            if (_remotes.TryGetValue(id, out r) && r != null) Destroy(r.gameObject);
            _remotes.Remove(id);
        }

        PlayerState MyState()
        {
            var p = Game.Instance.Player;
            var d = Save.Data;
            return new PlayerState
            {
                Id = _myId,
                Head = N(p.HeadPosition),
                HeadRot = N(p.Camera.transform.rotation),
                Left = N(p.LeftHandVisual.position),
                Right = N(p.RightHandVisual.position),
                R = (byte)d.R, G = (byte)d.G, B = (byte)d.B,
                Vip = d.Vip,
                Name = d.Name,
                Hat = d.Hat,
                Face = d.Face,
                Map = Game.Instance.Map != null ? Game.Instance.Map.Id : "",
            };
        }

        void Send(NetworkConnection c, byte[] bytes)
        {
            if (!c.IsCreated) return;
            DataStreamWriter w;
            if (_driver.BeginSend(c, out w) != 0) return;
            using (var na = new NativeArray<byte>(bytes, Allocator.Temp)) w.WriteBytes(na);
            _driver.EndSend(w);
        }

        static byte[] Read(ref DataStreamReader reader)
        {
            using (var na = new NativeArray<byte>(reader.Length, Allocator.Temp))
            {
                reader.ReadBytes(na);
                return na.ToArray();
            }
        }

        static NVector3 N(Vector3 v) => new NVector3(v.x, v.y, v.z);
        static NQuat N(Quaternion q) => new NQuat(q.x, q.y, q.z, q.w);
    }

    /// <summary>Another player's monkey, smoothly following what the network says.</summary>
    public class RemoteMonkey : MonoBehaviour
    {
        MonkeyLook _look;
        Transform _body, _left, _right, _leftArm, _rightArm;
        TextMesh _name;
        Vector3 _head, _l, _r;
        Quaternion _rot = Quaternion.identity;
        bool _first = true;

        public static RemoteMonkey Create(byte id)
        {
            var go = new GameObject("Remote_" + id);
            var m = go.AddComponent<RemoteMonkey>();
            m._body = new GameObject("Body").transform;
            m._body.SetParent(go.transform, false);
            m._look = MonkeyLook.Build(m._body, false);
            m._left = MonkeyLook.BuildHand(go.transform, true).transform;
            m._right = MonkeyLook.BuildHand(go.transform, false).transform;
            m._leftArm = MonkeyLook.BuildArm(go.transform).transform;
            m._rightArm = MonkeyLook.BuildArm(go.transform).transform;
            m._name = Make.Text(m._body, "", new Vector3(0, 0.38f, 0), 0.09f, Color.white);
            m._name.gameObject.AddComponent<FaceCamera>();
            Layers.SetRecursive(go, Layers.Actor);
            return m;
        }

        public void Apply(PlayerState s, string myMap)
        {
            gameObject.SetActive(string.IsNullOrEmpty(s.Map) || s.Map == myMap);
            _head = new Vector3(s.Head.X, s.Head.Y, s.Head.Z);
            _rot = new Quaternion(s.HeadRot.X, s.HeadRot.Y, s.HeadRot.Z, s.HeadRot.W);
            _l = new Vector3(s.Left.X, s.Left.Y, s.Left.Z);
            _r = new Vector3(s.Right.X, s.Right.Y, s.Right.Z);
            float r, g, b;
            Profile.ColorFromCode(s.R, s.G, s.B, out r, out g, out b);
            _look.Apply(new Color(Mathf.Lerp(0.08f, 1f, r), Mathf.Lerp(0.08f, 1f, g), Mathf.Lerp(0.08f, 1f, b)), s.Hat, s.Face, s.Vip);
            _name.text = s.Vip ? "* " + s.Name + " *" : s.Name;
            _name.color = s.Vip ? new Color(1f, 0.85f, 0.3f) : Color.white;
            if (_first) { _first = false; Snap(); }
        }

        void Snap()
        {
            _body.position = _head;
            _left.position = _l;
            _right.position = _r;
        }

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-15f * Time.deltaTime);
            _body.position = Vector3.Lerp(_body.position, _head, k);
            float yaw = _rot.eulerAngles.y;
            _body.rotation = Quaternion.Slerp(_body.rotation, Quaternion.Euler(0, yaw, 0), k);
            _left.position = Vector3.Lerp(_left.position, _l, k);
            _right.position = Vector3.Lerp(_right.position, _r, k);
            _left.rotation = _right.rotation = _body.rotation;
            MonkeyLook.StretchArm(_leftArm, _body.TransformPoint(MonkeyLook.ShoulderLeft), _left.position);
            MonkeyLook.StretchArm(_rightArm, _body.TransformPoint(MonkeyLook.ShoulderRight), _right.position);
            var mat = _look.FurMaterial;
            foreach (var t in new[] { _leftArm, _rightArm, _left, _right })
                foreach (var rr in t.GetComponentsInChildren<Renderer>()) rr.sharedMaterial = mat;
        }
    }
}
