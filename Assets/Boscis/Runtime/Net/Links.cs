using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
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

    /// <summary>
    /// Players connect straight to each other (WebRTC), so there's no game server, no account and nothing to pay for.
    /// Two computers can't find each other out of nowhere, though: for that we use the free public PeerJS matchmaker. The host
    /// takes the name "boscis5-CODE" there, a guest leaves a note for that name, and from then on they talk directly.
    /// Works between the Quest app and the browser. The bare connections are in Wires.cs.
    /// </summary>
    public sealed class PeerLink : NetLink
    {
        const string Matchmaker = "wss://0.peerjs.com/peerjs?key=peerjs&version=1.5.4";
        const string Prefix = "boscis5-";
        const int PublicRooms = 6;
        /// <summary>The matchmaker keeps a crashed host's name for up to a minute and a half.</summary>
        const float Patience = 100f;

        // What goes through the matchmaker. It only looks at type, src and dst.
        [Serializable] class Note { public string type, src, dst; public Payload payload = new Payload(); }
        [Serializable] class Payload { public string sdp = "", candidate = "", mid = ""; public int line, ask, players; public bool full; }

        enum Named { Waiting, Mine, Taken, Failed }
        enum Call { Waiting, Connected, Full, NoAnswer, Blocked }

        readonly IWires _wires;
        readonly Dictionary<int, string> _nameOf = new Dictionary<int, string>();
        readonly Dictionary<string, int> _peerOf = new Dictionary<string, int>();
        readonly Dictionary<int, float> _seen = new Dictionary<int, float>();    // open peers
        readonly Dictionary<int, float> _started = new Dictionary<int, float>(); // still connecting
        readonly Dictionary<int, List<byte[]>> _early = new Dictionary<int, List<byte[]>>();
        readonly Dictionary<string, int> _publicRooms = new Dictionary<string, int>(); // answers: room -> players in it
        readonly Queue<LinkEvent> _what = new Queue<LinkEvent>();
        readonly Queue<int> _who = new Queue<int>();
        readonly Queue<byte[]> _data = new Queue<byte[]>();
        readonly string _token = Guid.NewGuid().ToString("N");
        readonly int _max;
        string _name;
        int _socket, _next = 1;
        Named _named;
        bool _socketUp, _answered, _full, _lost;
        float _beat, _reopen, _lastTick;

        PeerLink(IWires wires, int max) { _wires = wires; _max = max; _lastTick = Time.realtimeSinceStartup; }

        /// <summary>
        /// Joins the room with this code, or becomes its host when nobody's there. With <paramref name="open"/>: any public room
        /// with space. Throws with "offline", "full", "blocked" or "silent" in the message when it can't.
        /// </summary>
        public static async Task<PeerLink> Join(IWires wires, string code, bool open, int max, Func<bool> stop, Action<string> say)
        {
            var l = new PeerLink(wires, max);
            try
            {
                var skip = new HashSet<string>();
                float end = Time.realtimeSinceStartup + Patience;
                int offline = 0, blocked = 0;
                while (true)
                {
                    if (stop()) throw new OperationCanceledException();
                    string room = Prefix + code;
                    if (open)
                    {
                        if (!await l.TakeName(null, stop)) { if (++offline >= 3) throw new Exception("offline"); await l.Wait(1.5f, stop); continue; }
                        room = await l.PickPublic(skip, stop);
                    }
                    // Nobody has this name? Then it's our room.
                    bool mine = await l.TakeName(room, stop);
                    if (mine) { l.IsHost = true; return l; }
                    if (l._named == Named.Failed) { if (++offline >= 3) throw new Exception("offline"); await l.Wait(1.5f, stop); continue; }
                    offline = 0;
                    // Somebody does: call them.
                    if (!await l.TakeName(null, stop)) continue;
                    var got = await l.Ring(room, stop);
                    if (got == Call.Connected) { l.CloseSocket(); return l; }
                    if (open) { skip.Add(room); if (skip.Count >= PublicRooms) throw new Exception("silent"); continue; }
                    if (got == Call.Full) throw new Exception("full");
                    if (got == Call.Blocked && ++blocked >= 2) throw new Exception("blocked");
                    if (Time.realtimeSinceStartup > end) throw new Exception("silent");
                    say("Waiting for that room to answer...");
                    await l.Wait(2f, stop);
                }
            }
            catch (Exception) { l.Dispose(); throw; }
        }

        async Task Wait(float seconds, Func<bool> stop)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && !stop()) { await Awaitable.NextFrameAsync(); Tick(); }
        }

        /// <summary>Signs in at the matchmaker. Null = any name, just to be able to talk.</summary>
        async Task<bool> TakeName(string name, Func<bool> stop)
        {
            CloseSocket();
            _name = name ?? Prefix + "guest-" + Guid.NewGuid().ToString("N");
            _named = Named.Waiting;
            OpenSocket();
            float until = Time.realtimeSinceStartup + 9f;
            while (_named == Named.Waiting && Time.realtimeSinceStartup < until && !stop()) { await Awaitable.NextFrameAsync(); Tick(); }
            if (_named == Named.Waiting) _named = Named.Failed;
            if (_named != Named.Mine) CloseSocket();
            return _named == Named.Mine;
        }

        /// <summary>Asks all public rooms how many are in there; the fullest one with space is the most fun.</summary>
        async Task<string> PickPublic(HashSet<string> skip, Func<bool> stop)
        {
            _publicRooms.Clear();
            // A LEAVE note is thrown away when nobody has that name; other kinds would wait for the next one who does.
            for (int i = 1; i <= PublicRooms; i++) Post(new Note { type = "LEAVE", dst = PublicRoom(i), payload = new Payload { ask = 1 } });
            await Wait(1.8f, stop);
            string best = null, empty = null;
            for (int i = 1; i <= PublicRooms; i++)
            {
                string r = PublicRoom(i);
                int n;
                if (skip.Contains(r)) continue;
                if (!_publicRooms.TryGetValue(r, out n)) { if (empty == null) empty = r; }
                else if (n < _max && (best == null || n > _publicRooms[best])) best = r;
            }
            if (best == null && empty == null) throw new Exception("full");
            return best ?? empty;
        }

        /// <summary>Codes are capitals and numbers only, so no private room ever lands in here.</summary>
        static string PublicRoom(int i) => Prefix + "public-" + i;

        async Task<Call> Ring(string room, Func<bool> stop)
        {
            _answered = _full = false;
            _nameOf[0] = room;
            _peerOf[room] = 0;
            _started[0] = Time.realtimeSinceStartup;
            _wires.Start(0, true);
            float until = Time.realtimeSinceStartup + 9f;
            bool more = false;
            var got = Call.Waiting;
            while (got == Call.Waiting && !stop())
            {
                await Awaitable.NextFrameAsync();
                Tick();
                if (_seen.ContainsKey(0)) return Call.Connected;
                if (_full) got = Call.Full;
                else if (_answered && !more) { more = true; until = Time.realtimeSinceStartup + 18f; } // they're there, now it's up to the internet
                else if (Time.realtimeSinceStartup > until || !_peerOf.ContainsKey(room)) got = _answered ? Call.Blocked : Call.NoAnswer;
            }
            Forget(0);
            return got;
        }

        // ---------------------------------------------------------------- the matchmaker

        void OpenSocket()
        {
            _socketUp = false;
            _beat = Time.realtimeSinceStartup + 5f;
            _wires.OpenSocket(++_socket, Matchmaker + "&id=" + Uri.EscapeDataString(_name) + "&token=" + _token);
        }

        void CloseSocket() { _socketUp = false; _socket++; _wires.CloseSocket(); }

        void Post(Note n) { n.src = _name; _wires.SendSocket(JsonUtility.ToJson(n)); }

        void Read(string text)
        {
            Note n;
            try { n = JsonUtility.FromJson<Note>(text); } catch (Exception) { return; }
            if (n == null || string.IsNullOrEmpty(n.type)) return;
            var p = n.payload ?? new Payload();
            int peer;
            bool known = _peerOf.TryGetValue(n.src ?? "", out peer);
            switch (n.type)
            {
                case "OPEN": _named = Named.Mine; return;
                case "ID-TAKEN":
                    if (IsHost) { if (_seen.Count == 0) _lost = true; else _reopen = Time.realtimeSinceStartup + 15f; }
                    else _named = Named.Taken;
                    return;
                case "ERROR": if (!IsHost) _named = Named.Failed; return;
                case "LEAVE":
                    if (p.ask == 1 && IsHost) Post(new Note { type = "LEAVE", dst = n.src, payload = new Payload { ask = 2, players = _peerOf.Count + 1 } });
                    else if (p.ask == 2) _publicRooms[n.src] = p.players;
                    return;
                case "OFFER":
                    if (!IsHost || string.IsNullOrEmpty(n.src)) return;
                    if (known) Forget(peer);
                    if (_peerOf.Count >= _max - 1) { Post(new Note { type = "ANSWER", dst = n.src, payload = new Payload { full = true } }); return; }
                    peer = _next++;
                    _nameOf[peer] = n.src;
                    _peerOf[n.src] = peer;
                    _started[peer] = Time.realtimeSinceStartup;
                    _wires.Start(peer, false);
                    _wires.Remote(peer, true, p.sdp);
                    return;
                case "ANSWER":
                    if (IsHost || !known) return;
                    if (p.full) { _full = true; return; }
                    _answered = true;
                    _wires.Remote(peer, false, p.sdp);
                    return;
                case "CANDIDATE":
                    if (known && !string.IsNullOrEmpty(p.candidate)) _wires.Candidate(peer, p.candidate, p.mid, p.line);
                    return;
            }
        }

        // ---------------------------------------------------------------- every frame

        void Put(LinkEvent e, int peer, byte[] data = null) { _what.Enqueue(e); _who.Enqueue(peer); _data.Enqueue(data); }

        void Forget(int peer)
        {
            string name;
            if (!_nameOf.TryGetValue(peer, out name)) return;
            _nameOf.Remove(peer);
            _peerOf.Remove(name);
            _started.Remove(peer);
            _early.Remove(peer);
            _wires.Stop(peer);
            if (_seen.Remove(peer)) Put(LinkEvent.Gone, peer);
        }

        public override void Tick()
        {
            WireEvent ev;
            int from;
            byte[] data;
            while (_wires.Next(out ev, out from, out data))
            {
                string to;
                switch (ev)
                {
                    case WireEvent.SocketOpen: if (from == _socket) _socketUp = true; break;
                    case WireEvent.SocketText: if (from == _socket) Read(Encoding.UTF8.GetString(data)); break;
                    case WireEvent.SocketClosed:
                        if (from != _socket) break;
                        _socketUp = false;
                        if (_named == Named.Waiting) _named = Named.Failed;
                        if (IsHost) _reopen = Mathf.Max(_reopen, Time.realtimeSinceStartup + 3f); // so new friends can still find us
                        break;
                    case WireEvent.Description:
                        if (_nameOf.TryGetValue(from, out to)) Post(new Note { type = IsHost ? "ANSWER" : "OFFER", dst = to, payload = new Payload { sdp = Encoding.UTF8.GetString(data) } });
                        break;
                    case WireEvent.Candidate:
                        var c = Encoding.UTF8.GetString(data).Split(new[] { '\n' }, 3);
                        int line;
                        if (c.Length == 3 && int.TryParse(c[1], out line) && _nameOf.TryGetValue(from, out to))
                            Post(new Note { type = "CANDIDATE", dst = to, payload = new Payload { mid = c[0], line = line, candidate = c[2] } });
                        break;
                    case WireEvent.Open:
                        if (!_nameOf.ContainsKey(from) || _seen.ContainsKey(from)) break;
                        _started.Remove(from);
                        _seen[from] = Time.realtimeSinceStartup;
                        Put(LinkEvent.Connected, from);
                        List<byte[]> early;
                        if (_early.TryGetValue(from, out early)) foreach (var d in early) Put(LinkEvent.Data, from, d);
                        _early.Remove(from);
                        break;
                    case WireEvent.Data:
                        if (_seen.ContainsKey(from)) { _seen[from] = Time.realtimeSinceStartup; Put(LinkEvent.Data, from, data); }
                        else if (_nameOf.ContainsKey(from))
                        {
                            if (!_early.TryGetValue(from, out early)) _early[from] = early = new List<byte[]>();
                            if (early.Count < 200) early.Add(data);
                        }
                        break;
                    case WireEvent.Closed: Forget(from); break;
                }
            }

            float now = Time.realtimeSinceStartup;
            // We were asleep ourselves (headset off, tab hidden): that's not the others' fault.
            if (now - _lastTick > 4f)
            {
                foreach (var p in new List<int>(_seen.Keys)) _seen[p] = now;
                foreach (var p in new List<int>(_started.Keys)) _started[p] = now;
            }
            _lastTick = now;
            foreach (var p in new List<int>(_seen.Keys)) if (now - _seen[p] > 20f) Forget(p);
            if (IsHost) foreach (var p in new List<int>(_started.Keys)) if (now - _started[p] > 25f) Forget(p);
            if (_socketUp && now > _beat) { _beat = now + 5f; _wires.SendSocket("{\"type\":\"HEARTBEAT\"}"); }
            if (IsHost && _reopen > 0f && now > _reopen) { _reopen = 0f; OpenSocket(); }
        }

        /// <summary>Host with nobody left, and somebody else runs a room with this code by now: go join them.</summary>
        public bool Lost => _lost;

        public override LinkEvent Next(out int peer, out byte[] data)
        {
            peer = -1;
            data = null;
            if (_what.Count == 0) return LinkEvent.None;
            peer = _who.Dequeue();
            data = _data.Dequeue();
            return _what.Dequeue();
        }

        public override void Send(int peer, byte[] data, bool reliable) { if (_seen.ContainsKey(peer)) _wires.Send(peer, data, reliable); }
        public override void Kick(int peer) { _seen.Remove(peer); Forget(peer); }
        public override void Dispose() => _wires.Dispose();
    }

    /// <summary>Talks to the page's jslib. Does nothing outside the browser.</summary>
    public static class Page
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BoscisMicStart();
        [DllImport("__Internal")] static extern void BoscisMicStop();
        [DllImport("__Internal")] static extern int BoscisMicRead(float[] into, int count);
        [DllImport("__Internal")] static extern void BoscisVoicePlay(int who, float[] data, int count, float volume, float pan, float pitch);
        [DllImport("__Internal")] static extern void BoscisReady();
        public const bool Here = true;
        /// <summary>Tell the page that the buttons may work now.</summary>
        public static void Ready() => BoscisReady();
        [DllImport("__Internal")] static extern void BoscisPadButton(string id, int on);
        /// <summary>Show or hide one of the phone buttons.</summary>
        public static void PadButton(string id, bool on) => BoscisPadButton(id, on ? 1 : 0);
        public static void MicStart() => BoscisMicStart();
        public static void MicStop() => BoscisMicStop();
        public static int MicRead(float[] into) => BoscisMicRead(into, into.Length);
        public static void Play(int who, float[] d, int count, float volume, float pan, float pitch) => BoscisVoicePlay(who, d, count, volume, pan, pitch);
#else
        public const bool Here = false;
        public static void Ready() { }
        public static void PadButton(string id, bool on) { }
        public static void MicStart() { }
        public static void MicStop() { }
        public static int MicRead(float[] into) => 0;
        public static void Play(int who, float[] d, int count, float volume, float pan, float pitch) { }
#endif
    }
}
