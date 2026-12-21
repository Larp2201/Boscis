using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using UnityEngine;

namespace Boscis
{
    public enum LinkEvent { None, Connected, Data, Gone }

    /// <summary>Carries bytes between the host and everyone in the room. Peer 0 is the host (for clients); the host sees 1, 2, 3...</summary>
    public abstract class NetLink : IDisposable
    {
        public bool IsHost { get; protected set; }
        /// <summary>The next thing that happened, or None.</summary>
        public abstract LinkEvent Next(out int peer, out byte[] data);
        public abstract void Send(int peer, byte[] data, bool reliable);
        public virtual void Tick() { }
        public abstract void Kick(int peer);
        public abstract void Dispose();
    }

    /// <summary>The real thing: Unity Relay. Works between the Quest app and the browser.</summary>
    public sealed class RelayLink : NetLink
    {
        NetworkDriver _driver;
        readonly NetworkPipeline _sure;
        readonly Dictionary<int, NetworkConnection> _peers = new Dictionary<int, NetworkConnection>();
        readonly Dictionary<int, Queue<byte[]>> _waiting = new Dictionary<int, Queue<byte[]>>();
        readonly Queue<int> _fresh = new Queue<int>();
        int _next = 1;

        public RelayLink(RelayServerData data, bool host)
        {
            IsHost = host;
            var settings = new NetworkSettings();
            settings.WithRelayParameters(ref data);
#if UNITY_WEBGL
            _driver = NetworkDriver.Create(new WebSocketNetworkInterface(), settings);
#else
            _driver = NetworkDriver.Create(settings);
#endif
            _sure = _driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            if (_driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new Exception("couldn't open a connection");
            if (host) { if (_driver.Listen() != 0) throw new Exception("couldn't start hosting"); }
            else { _peers[0] = _driver.Connect(data.Endpoint); _waiting[0] = new Queue<byte[]>(); }
        }

        public override void Tick()
        {
            if (!_driver.IsCreated) return;
            _driver.ScheduleUpdate().Complete();
            if (IsHost)
            {
                NetworkConnection c;
                while ((c = _driver.Accept()) != default(NetworkConnection))
                {
                    int id = _next++;
                    _peers[id] = c;
                    _waiting[id] = new Queue<byte[]>();
                    _fresh.Enqueue(id);
                }
            }
            // Messages that must arrive wait here while the line is full.
            foreach (var kv in _waiting)
                while (kv.Value.Count > 0 && Push(kv.Key, kv.Value.Peek(), true)) kv.Value.Dequeue();
        }

        public override LinkEvent Next(out int peer, out byte[] data)
        {
            data = null;
            if (_fresh.Count > 0) { peer = _fresh.Dequeue(); return LinkEvent.Connected; }
            foreach (var kv in _peers)
            {
                DataStreamReader reader;
                var ev = _driver.PopEventForConnection(kv.Value, out reader);
                peer = kv.Key;
                if (ev == NetworkEvent.Type.Connect) return LinkEvent.Connected;
                if (ev == NetworkEvent.Type.Data)
                {
                    using (var na = new NativeArray<byte>(reader.Length, Allocator.Temp))
                    {
                        reader.ReadBytes(na);
                        data = na.ToArray();
                    }
                    return LinkEvent.Data;
                }
                if (ev == NetworkEvent.Type.Disconnect) { _peers.Remove(peer); _waiting.Remove(peer); return LinkEvent.Gone; }
            }
            peer = -1;
            return LinkEvent.None;
        }

        public override void Send(int peer, byte[] data, bool reliable)
        {
            Queue<byte[]> q;
            if (!_waiting.TryGetValue(peer, out q)) return;
            if (!reliable) { Push(peer, data, false); return; }
            if (q.Count > 0 || !Push(peer, data, true)) { if (q.Count < 2000) q.Enqueue(data); }
        }

        bool Push(int peer, byte[] data, bool reliable)
        {
            NetworkConnection c;
            if (!_peers.TryGetValue(peer, out c) || !c.IsCreated) return true; // nobody to send to
            DataStreamWriter w;
            if (_driver.BeginSend(reliable ? _sure : NetworkPipeline.Null, c, out w) != 0) return false;
            using (var na = new NativeArray<byte>(data, Allocator.Temp)) w.WriteBytes(na);
            return _driver.EndSend(w) >= 0;
        }

        public override void Kick(int peer)
        {
            NetworkConnection c;
            if (_peers.TryGetValue(peer, out c)) _driver.Disconnect(c);
            _peers.Remove(peer);
            _waiting.Remove(peer);
        }

        public override void Dispose()
        {
            if (!_driver.IsCreated) return;
            foreach (var c in _peers.Values) if (c.IsCreated) _driver.Disconnect(c);
            _driver.ScheduleUpdate().Complete();
            _driver.Dispose();
            _peers.Clear();
        }
    }

    /// <summary>Talks to the page's jslib. Does nothing outside the browser.</summary>
    public static class Page
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int BoscisChannelOpen(string name);
        [DllImport("__Internal")] static extern void BoscisChannelClose();
        [DllImport("__Internal")] static extern void BoscisChannelSend(byte[] data, int len);
        [DllImport("__Internal")] static extern int BoscisChannelRead(byte[] into, int max);
        [DllImport("__Internal")] static extern void BoscisMicStart();
        [DllImport("__Internal")] static extern void BoscisMicStop();
        [DllImport("__Internal")] static extern int BoscisMicRead(float[] into, int count);
        [DllImport("__Internal")] static extern void BoscisVoicePlay(int who, float[] data, int count, float volume, float pan, float pitch);
        [DllImport("__Internal")] static extern void BoscisReady();
        public const bool Here = true;
        /// <summary>Tell the page that the buttons may work now.</summary>
        public static void Ready() => BoscisReady();
        public static bool Open(string name) => BoscisChannelOpen(name) != 0;
        public static void Close() => BoscisChannelClose();
        public static void Send(byte[] d) => BoscisChannelSend(d, d.Length);
        public static int Read(byte[] into) => BoscisChannelRead(into, into.Length);
        public static void MicStart() => BoscisMicStart();
        public static void MicStop() => BoscisMicStop();
        public static int MicRead(float[] into) => BoscisMicRead(into, into.Length);
        public static void Play(int who, float[] d, int count, float volume, float pan, float pitch) => BoscisVoicePlay(who, d, count, volume, pan, pitch);
#else
        public const bool Here = false;
        public static void Ready() { }
        public static bool Open(string name) => false;
        public static void Close() { }
        public static void Send(byte[] d) { }
        public static int Read(byte[] into) => 0;
        public static void MicStart() { }
        public static void MicStop() { }
        public static int MicRead(float[] into) => 0;
        public static void Play(int who, float[] d, int count, float volume, float pan, float pitch) { }
#endif
    }

    /// <summary>
    /// A room between tabs of the same browser. Only for testing: the game uses it when the online service isn't set up
    /// yet, so multiplayer can still be tried (and checked automatically) without any accounts.
    /// Packet: to (4 bytes), from (4), kind (1), then the message.
    /// </summary>
    public sealed class TabLink : NetLink
    {
        const byte Hello = 0, Accept = 1, Message = 2, Bye = 3, Ping = 4;
        readonly int _me = UnityEngine.Random.Range(1, int.MaxValue);
        readonly Dictionary<int, int> _peerOf = new Dictionary<int, int>(); // tab -> peer
        readonly Dictionary<int, int> _tabOf = new Dictionary<int, int>();
        readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
        readonly Queue<KeyValuePair<LinkEvent, KeyValuePair<int, byte[]>>> _events = new Queue<KeyValuePair<LinkEvent, KeyValuePair<int, byte[]>>>();
        static readonly byte[] Buffer = new byte[16384];
        int _next = 1;
        float _ping;

        TabLink() { }

        /// <summary>Joins the tab that hosts this code, or becomes the host when nobody answers.</summary>
        public static async System.Threading.Tasks.Task<TabLink> Join(string code)
        {
            var l = new TabLink();
            if (!Page.Open("boscis-room-" + code)) throw new Exception("this browser can't do test rooms");
            for (int i = 0; i < 6 && !l._tabOf.ContainsKey(0); i++)
            {
                l.Out(0, Hello, null);
                float until = Time.realtimeSinceStartup + 0.25f;
                while (Time.realtimeSinceStartup < until && !l._tabOf.ContainsKey(0)) { await Awaitable.NextFrameAsync(); l.Tick(); }
            }
            l.IsHost = !l._tabOf.ContainsKey(0);
            return l;
        }

        void Out(int to, byte kind, byte[] data)
        {
            var d = new byte[9 + (data != null ? data.Length : 0)];
            BitConverter.GetBytes(to).CopyTo(d, 0);
            BitConverter.GetBytes(_me).CopyTo(d, 4);
            d[8] = kind;
            if (data != null) data.CopyTo(d, 9);
            Page.Send(d);
        }

        void Put(LinkEvent e, int peer, byte[] data = null) => _events.Enqueue(new KeyValuePair<LinkEvent, KeyValuePair<int, byte[]>>(e, new KeyValuePair<int, byte[]>(peer, data)));

        void Add(int tab, int peer)
        {
            _peerOf[tab] = peer;
            _tabOf[peer] = tab;
            _seen[peer] = Time.realtimeSinceStartup;
            Put(LinkEvent.Connected, peer);
        }

        void Remove(int peer)
        {
            int tab;
            if (!_tabOf.TryGetValue(peer, out tab)) return;
            _tabOf.Remove(peer);
            _peerOf.Remove(tab);
            _seen.Remove(peer);
            Put(LinkEvent.Gone, peer);
        }

        public override void Tick()
        {
            int n;
            while ((n = Page.Read(Buffer)) > 0)
            {
                if (n < 9) continue;
                int to = BitConverter.ToInt32(Buffer, 0), from = BitConverter.ToInt32(Buffer, 4);
                if (to != 0 && to != _me) continue;
                byte kind = Buffer[8];
                int peer;
                bool known = _peerOf.TryGetValue(from, out peer);
                if (known) _seen[peer] = Time.realtimeSinceStartup;
                if (kind == Hello && IsHost && !known) { Add(from, _next++); Out(from, Accept, null); }
                else if (kind == Accept && !IsHost && !_tabOf.ContainsKey(0)) Add(from, 0);
                else if (kind == Bye && known) Remove(peer);
                else if (kind == Message && known)
                {
                    var data = new byte[n - 9];
                    System.Buffer.BlockCopy(Buffer, 9, data, 0, data.Length);
                    Put(LinkEvent.Data, peer, data);
                }
            }
            float now = Time.realtimeSinceStartup;
            if (now < _ping) return;
            _ping = now + 1f;
            foreach (var t in _tabOf.Values) Out(t, Ping, null);
            foreach (var p in new List<int>(_seen.Keys)) if (now - _seen[p] > 12f) Remove(p);
        }

        public override LinkEvent Next(out int peer, out byte[] data)
        {
            peer = -1;
            data = null;
            if (_events.Count == 0) return LinkEvent.None;
            var e = _events.Dequeue();
            peer = e.Value.Key;
            data = e.Value.Value;
            return e.Key;
        }

        public override void Send(int peer, byte[] data, bool reliable) { int t; if (_tabOf.TryGetValue(peer, out t)) Out(t, Message, data); }
        public override void Kick(int peer) { int t; if (_tabOf.TryGetValue(peer, out t)) Out(t, Bye, null); Remove(peer); }
        public override void Dispose()
        {
            foreach (var t in _tabOf.Values) Out(t, Bye, null);
            _tabOf.Clear();
            Page.Close();
        }
    }
}
