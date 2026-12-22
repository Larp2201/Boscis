using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
#if BOSCIS_WEBRTC && (UNITY_EDITOR || !UNITY_WEBGL)
using Unity.WebRTC;
#endif

namespace Boscis
{
    public enum WireEvent : byte { None, SocketOpen, SocketText, SocketClosed, Description, Candidate, Open, Data, Closed }

    /// <summary>
    /// The bare connections PeerLink is made of: one web socket to the matchmaker, and a direct WebRTC line to every player.
    /// The browser has these built in (Boscis.jslib); the Quest app uses Unity's WebRTC package.
    /// Every line has two lanes: "sure" (arrives, in order) and "fast" (newest matters, may get lost).
    /// </summary>
    public interface IWires : IDisposable
    {
        /// <summary>Events of this socket carry <paramref name="id"/>, so a late one from an old socket can be told apart.</summary>
        void OpenSocket(int id, string url);
        void SendSocket(string text);
        void CloseSocket();
        /// <summary>Get a line ready. The one who calls makes the offer (comes back as a Description).</summary>
        void Start(int peer, bool call);
        /// <summary>What the other side said. An offer is answered by itself (comes back as a Description).</summary>
        void Remote(int peer, bool offer, string sdp);
        void Candidate(int peer, string candidate, string mid, int line);
        void Send(int peer, byte[] data, bool reliable);
        void Stop(int peer);
        bool Next(out WireEvent ev, out int id, out byte[] data);
    }

    public static class Wires
    {
        /// <summary>
        /// Free servers of the PeerJS project (they come with its library). STUN: what's my address? TURN: passes everything on
        /// when two routers refuse to talk directly. The same list is in Boscis.jslib.
        /// </summary>
        public static readonly string[] Stun = { "stun:stun.l.google.com:19302" };
        public static readonly string[] Turn = { "turn:eu-0.turn.peerjs.com:3478", "turn:us-0.turn.peerjs.com:3478" };
        public const string TurnUser = "peerjs", TurnPass = "peerjsp";

        /// <summary>Null when this build can't do multiplayer.</summary>
        public static IWires Create()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new BrowserWires();
#elif BOSCIS_WEBRTC
            return new AppWires();
#else
            return null;
#endif
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    public sealed class BrowserWires : IWires
    {
        [DllImport("__Internal")] static extern void BoscisWireSocket(int id, string url);
        [DllImport("__Internal")] static extern void BoscisWireSocketSend(string text);
        [DllImport("__Internal")] static extern void BoscisWireSocketClose();
        [DllImport("__Internal")] static extern void BoscisWireStart(int peer, int call);
        [DllImport("__Internal")] static extern void BoscisWireRemote(int peer, int offer, string sdp);
        [DllImport("__Internal")] static extern void BoscisWireCandidate(int peer, string candidate, string mid, int line);
        [DllImport("__Internal")] static extern void BoscisWireSend(int peer, byte[] data, int len, int sure);
        [DllImport("__Internal")] static extern void BoscisWireStop(int peer);
        [DllImport("__Internal")] static extern void BoscisWireStopAll();
        [DllImport("__Internal")] static extern int BoscisWireNext(byte[] into, int max);
        static readonly byte[] Buffer = new byte[262144];

        /// <summary>The page has one set of lines. Ask for another room and the old attempt mustn't touch the new one's.</summary>
        static BrowserWires _now;
        bool Now => _now == this;

        public BrowserWires() { _now = this; BoscisWireStopAll(); }
        public void OpenSocket(int id, string url) { if (Now) BoscisWireSocket(id, url); }
        public void SendSocket(string text) { if (Now) BoscisWireSocketSend(text); }
        public void CloseSocket() { if (Now) BoscisWireSocketClose(); }
        public void Start(int peer, bool call) { if (Now) BoscisWireStart(peer, call ? 1 : 0); }
        public void Remote(int peer, bool offer, string sdp) { if (Now) BoscisWireRemote(peer, offer ? 1 : 0, sdp ?? ""); }
        public void Candidate(int peer, string candidate, string mid, int line) { if (Now) BoscisWireCandidate(peer, candidate, mid ?? "", line); }
        public void Send(int peer, byte[] data, bool reliable) { if (Now) BoscisWireSend(peer, data, data.Length, reliable ? 1 : 0); }
        public void Stop(int peer) { if (Now) BoscisWireStop(peer); }
        public void Dispose() { if (!Now) return; _now = null; BoscisWireStopAll(); }

        public bool Next(out WireEvent ev, out int id, out byte[] data)
        {
            ev = WireEvent.None; id = 0; data = null;
            if (!Now) return false;
            int n = BoscisWireNext(Buffer, Buffer.Length);
            if (n < 5) return false;
            ev = (WireEvent)Buffer[0];
            id = BitConverter.ToInt32(Buffer, 1);
            data = new byte[n - 5];
            System.Buffer.BlockCopy(Buffer, 5, data, 0, data.Length);
            return true;
        }
    }
#else
    /// <summary>A web socket outside the browser. The work happens on other threads; the events wait in a queue for the game.</summary>
    public sealed class AppSocket : IDisposable
    {
        readonly ClientWebSocket _ws = new ClientWebSocket();
        readonly CancellationTokenSource _stop = new CancellationTokenSource();
        readonly ConcurrentQueue<string> _out = new ConcurrentQueue<string>();
        readonly SemaphoreSlim _any = new SemaphoreSlim(0); // waits without keeping a thread busy

        public AppSocket(int id, string url, Action<WireEvent, int, byte[]> put)
        {
            Task.Run(async () =>
            {
                try
                {
                    await _ws.ConnectAsync(new Uri(url), _stop.Token);
                    put(WireEvent.SocketOpen, id, null);
                    _ = Task.Run(async () =>
                    {
                        while (true)
                        {
                            await _any.WaitAsync(_stop.Token);
                            string text;
                            if (_out.TryDequeue(out text)) await _ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, _stop.Token);
                        }
                    });
                    var part = new byte[8192];
                    var whole = new List<byte>();
                    while (_ws.State == WebSocketState.Open)
                    {
                        var r = await _ws.ReceiveAsync(new ArraySegment<byte>(part), _stop.Token);
                        if (r.MessageType == WebSocketMessageType.Close) break;
                        for (int i = 0; i < r.Count; i++) whole.Add(part[i]);
                        if (whole.Count > 200000) break;
                        if (!r.EndOfMessage) continue;
                        put(WireEvent.SocketText, id, whole.ToArray());
                        whole.Clear();
                    }
                }
                catch (Exception) { /* closed, or never got through: the same to us */ }
                put(WireEvent.SocketClosed, id, null);
                _stop.Cancel();
                _ws.Dispose();
            });
        }

        public void Send(string text) { if (_stop.IsCancellationRequested) return; _out.Enqueue(text); _any.Release(); }
        public void Dispose() => _stop.Cancel();
    }
#endif

#if BOSCIS_WEBRTC && (UNITY_EDITOR || !UNITY_WEBGL)
    public sealed class AppWires : IWires
    {
        sealed class Line
        {
            public RTCPeerConnection Pc;
            public RTCDataChannel Sure, Fast;
            public bool Heard, Open, Dead;
            public readonly List<RTCIceCandidateInit> Early = new List<RTCIceCandidateInit>();
        }
        struct Event { public WireEvent What; public int Id; public byte[] Data; }

        readonly ConcurrentQueue<Event> _events = new ConcurrentQueue<Event>();
        readonly Dictionary<int, Line> _lines = new Dictionary<int, Line>();
        AppSocket _socket;

        void Put(WireEvent e, int id, byte[] data) => _events.Enqueue(new Event { What = e, Id = id, Data = data });
        void Put(WireEvent e, int id, string text) => Put(e, id, Encoding.UTF8.GetBytes(text));

        public void OpenSocket(int id, string url) { CloseSocket(); _socket = new AppSocket(id, url, Put); }
        public void SendSocket(string text) { if (_socket != null) _socket.Send(text); }
        public void CloseSocket() { if (_socket != null) _socket.Dispose(); _socket = null; }

        public void Start(int peer, bool call)
        {
            Stop(peer);
            var config = new RTCConfiguration
            {
                iceServers = new[]
                {
                    new RTCIceServer { urls = Wires.Stun },
                    new RTCIceServer { urls = Wires.Turn, username = Wires.TurnUser, credential = Wires.TurnPass, credentialType = RTCIceCredentialType.Password },
                },
            };
            var l = new Line { Pc = new RTCPeerConnection(ref config) };
            _lines[peer] = l;
            l.Pc.OnIceCandidate = c => { if (c != null && !l.Dead && !string.IsNullOrEmpty(c.Candidate)) Put(WireEvent.Candidate, peer, c.SdpMid + "\n" + (c.SdpMLineIndex ?? 0) + "\n" + c.Candidate); };
            l.Pc.OnConnectionStateChange = s => { if (s == RTCPeerConnectionState.Failed || s == RTCPeerConnectionState.Closed) Die(peer, l); };
            // Both sides open the same two lanes by number, so nobody has to wait for the other's.
            l.Sure = l.Pc.CreateDataChannel("sure", new RTCDataChannelInit { negotiated = true, id = 0, ordered = true });
            l.Fast = l.Pc.CreateDataChannel("fast", new RTCDataChannelInit { negotiated = true, id = 1, ordered = false, maxRetransmits = 0 });
            foreach (var lane in new[] { l.Sure, l.Fast })
            {
                lane.OnOpen = () =>
                {
                    if (l.Open || l.Dead || l.Sure.ReadyState != RTCDataChannelState.Open || l.Fast.ReadyState != RTCDataChannelState.Open) return;
                    l.Open = true;
                    Put(WireEvent.Open, peer, (byte[])null);
                };
                lane.OnMessage = bytes => { if (!l.Dead) Put(WireEvent.Data, peer, bytes); };
                lane.OnClose = () => Die(peer, l);
            }
            if (call) Describe(peer, l, true);
        }

        void Die(int peer, Line l)
        {
            if (l.Dead) return;
            l.Dead = true;
            Put(WireEvent.Closed, peer, (byte[])null);
        }

        async void Describe(int peer, Line l, bool offer)
        {
            try
            {
                var make = offer ? l.Pc.CreateOffer() : l.Pc.CreateAnswer();
                while (!make.IsDone) await Awaitable.NextFrameAsync();
                if (l.Dead) return;
                if (make.IsError) throw new Exception(make.Error.message);
                var desc = make.Desc;
                var set = l.Pc.SetLocalDescription(ref desc);
                while (!set.IsDone) await Awaitable.NextFrameAsync();
                if (l.Dead) return;
                if (set.IsError) throw new Exception(set.Error.message);
                Put(WireEvent.Description, peer, desc.sdp);
            }
            catch (Exception e) { Debug.LogWarning("[Boscis] connection: " + e.Message); Die(peer, l); }
        }

        public async void Remote(int peer, bool offer, string sdp)
        {
            Line l;
            if (!_lines.TryGetValue(peer, out l)) return;
            try
            {
                var desc = new RTCSessionDescription { type = offer ? RTCSdpType.Offer : RTCSdpType.Answer, sdp = sdp };
                var set = l.Pc.SetRemoteDescription(ref desc);
                while (!set.IsDone) await Awaitable.NextFrameAsync();
                if (l.Dead) return;
                if (set.IsError) throw new Exception(set.Error.message);
                l.Heard = true;
                foreach (var c in l.Early) l.Pc.AddIceCandidate(new RTCIceCandidate(c));
                l.Early.Clear();
                if (offer) Describe(peer, l, false);
            }
            catch (Exception e) { Debug.LogWarning("[Boscis] connection: " + e.Message); Die(peer, l); }
        }

        public void Candidate(int peer, string candidate, string mid, int line)
        {
            Line l;
            if (!_lines.TryGetValue(peer, out l) || l.Dead) return;
            var c = new RTCIceCandidateInit { candidate = candidate, sdpMid = mid, sdpMLineIndex = line };
            try { if (l.Heard) l.Pc.AddIceCandidate(new RTCIceCandidate(c)); else l.Early.Add(c); }
            catch (Exception e) { Debug.LogWarning("[Boscis] address: " + e.Message); } // one odd address doesn't matter, there are more
        }

        public void Send(int peer, byte[] data, bool reliable)
        {
            Line l;
            if (!_lines.TryGetValue(peer, out l) || l.Dead || !l.Open) return;
            var lane = reliable ? l.Sure : l.Fast;
            if (lane.ReadyState != RTCDataChannelState.Open || !reliable && lane.BufferedAmount > 200000) return;
            lane.Send(data);
        }

        public void Stop(int peer)
        {
            Line l;
            if (!_lines.TryGetValue(peer, out l)) return;
            _lines.Remove(peer);
            l.Dead = true;
            l.Sure.Close();
            l.Fast.Close();
            l.Pc.Close();
            l.Pc.Dispose();
        }

        public bool Next(out WireEvent ev, out int id, out byte[] data)
        {
            Event e;
            bool got = _events.TryDequeue(out e);
            ev = e.What; id = e.Id; data = e.Data ?? new byte[0];
            return got;
        }

        public void Dispose()
        {
            CloseSocket();
            foreach (var p in new List<int>(_lines.Keys)) Stop(p);
        }
    }
#endif
}
