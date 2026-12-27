using System;
using System.Collections.Generic;
using System.Linq;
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
        /// <summary>They're building a map now and can't answer: don't take the silence for goodbye.</summary>
        public virtual void Wait(float seconds) { }
        public abstract void Dispose();
    }

    /// <summary>
    /// Players connect straight to each other (WebRTC), so there's no game server, no account and nothing to pay for.
    /// Two computers can't find each other out of nowhere, though: for that we use the free public PeerJS matchmaker. The host
    /// takes the name "boscis5-CODE" there, a guest leaves a note for that name, and from then on they talk directly.
    /// Works between the Quest app and the browser. The bare connections are in Wires.cs.
    /// The matchmaker silently throws away notes that don't look exactly like the PeerJS library's own: don't add fields to them.
    /// </summary>
    public sealed class PeerLink : NetLink
    {
        const string Matchmaker = "wss://0.peerjs.com/peerjs?key=peerjs&version=1.5.4";
        const string Prefix = "boscis5-";
        const int PublicRooms = 6;
        /// <summary>The matchmaker keeps a crashed host's name for up to a minute and a half.</summary>
        const float Patience = 100f;

        // Notes for the matchmaker, one class per kind, because it refuses fields that don't belong.
        [Serializable] class Sdp { public string type, sdp; }
        [Serializable] class Ice { public string candidate, sdpMid, usernameFragment; public int sdpMLineIndex; }
        [Serializable] class OfferNote { public string type = "OFFER"; public OfferPayload payload; public string dst; }
        [Serializable] class OfferPayload { public Sdp sdp; public string type = "data", connectionId, label, serialization = "raw"; public bool reliable = true; }
        [Serializable] class AnswerNote { public string type = "ANSWER"; public AnswerPayload payload; public string dst; }
        [Serializable] class AnswerPayload { public Sdp sdp; public string type = "data", connectionId; }
        [Serializable] class IceNote { public string type = "CANDIDATE"; public IcePayload payload; public string dst; }
        [Serializable] class IcePayload { public Ice candidate; public string type = "data", connectionId; }
        // What comes in: any of them.
        [Serializable] class Note { public string type, src; public Payload payload; }
        [Serializable] class Payload { public Sdp sdp; public Ice candidate; public string connectionId; }

        /// <summary>First byte of a word between links themselves (the game's own messages never start with it): "sorry, full".</summary>
        const byte FullByte = 255;

        enum Named { Waiting, Mine, Taken, Failed }
        enum Call { Waiting, Connected, Full, NoAnswer, Blocked }

        readonly IWires _wires;
        readonly Dictionary<int, string> _nameOf = new Dictionary<int, string>();
        readonly Dictionary<string, int> _peerOf = new Dictionary<string, int>();
        readonly Dictionary<int, float> _seen = new Dictionary<int, float>();    // open peers
        readonly Dictionary<int, float> _started = new Dictionary<int, float>(); // still connecting
        readonly Dictionary<int, List<byte[]>> _early = new Dictionary<int, List<byte[]>>();
        readonly Dictionary<int, string> _call = new Dictionary<int, string>();      // the matchmaker's name for each connection
        readonly Dictionary<int, float> _turnedAway = new Dictionary<int, float>();  // told "full", hang up at this time
        readonly Queue<LinkEvent> _what = new Queue<LinkEvent>();
        readonly Queue<int> _who = new Queue<int>();
        readonly Queue<byte[]> _data = new Queue<byte[]>();
        readonly string _token = Guid.NewGuid().ToString("N");
        readonly int _max;
        string _name;
        int _socket, _next = 1;
        Named _named;
        bool _socketUp, _answered, _full, _lost;
        float _beat, _reopen, _lastTick, _openedAt;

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
                float end = Time.realtimeSinceStartup + Patience;
                int offline = 0, blocked = 0, room = 1;
                while (true)
                {
                    if (stop()) throw new OperationCanceledException();
                    // Nobody has this name? Then it's our room. Public rooms fill up one after the other, so you always meet people.
                    string name = Prefix + (open ? "public-" + room : code);
                    if (await l.TakeName(name, stop)) { l.IsHost = true; return l; }
                    if (l._named == Named.Failed) { if (++offline >= 3) throw new Exception("offline"); await l.Wait(1.5f, stop); continue; }
                    offline = 0;
                    // Somebody does: call them.
                    if (!await l.TakeName(null, stop)) continue;
                    var got = await l.Ring(name, stop);
                    if (got == Call.Connected) { l.CloseSocket(); return l; }
                    if (open) { if (++room > PublicRooms) throw new Exception(got == Call.Full ? "full" : "silent"); continue; }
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

        async Task<Call> Ring(string room, Func<bool> stop)
        {
            _answered = _full = false;
            _nameOf[0] = room;
            _peerOf[room] = 0;
            _call[0] = "dc_" + Guid.NewGuid().ToString("N").Substring(0, 11);
            _started[0] = Time.realtimeSinceStartup;
            _wires.Start(0, true);
            float until = Time.realtimeSinceStartup + 9f;
            bool more = false;
            var got = Call.Waiting;
            while (got == Call.Waiting && !stop())
            {
                await Awaitable.NextFrameAsync();
                Tick();
                // Connected is only the start: the host's first word is either "full" or the game's welcome.
                if (_full) got = Call.Full;
                else if (_seen.ContainsKey(0) && (_data.Any(d => d != null) || Time.realtimeSinceStartup - _openedAt > 4f)) return Call.Connected;
                else if (_seen.ContainsKey(0)) continue;
                else if (_answered && !more) { more = true; until = Time.realtimeSinceStartup + 18f; } // they're there, now it's up to the internet
                else if (Time.realtimeSinceStartup > until || !_peerOf.ContainsKey(room)) got = _answered ? Call.Blocked : Call.NoAnswer;
            }
            Forget(0);
            _what.Clear(); _who.Clear(); _data.Clear();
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

        void Post(object note) => _wires.SendSocket(JsonUtility.ToJson(note));

        void Read(string text)
        {
            Note n;
            try { n = JsonUtility.FromJson<Note>(text); } catch (Exception) { return; }
            if (n == null || string.IsNullOrEmpty(n.type)) return;
            var p = n.payload ?? new Payload();
            string call = p.connectionId ?? "", mine;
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
                case "OFFER":
                    if (!IsHost || string.IsNullOrEmpty(n.src) || p.sdp == null || _peerOf.Count >= _max + 5) return;
                    if (known) Forget(peer);
                    peer = _next++;
                    _nameOf[peer] = n.src;
                    _peerOf[n.src] = peer;
                    _call[peer] = call;
                    _started[peer] = Time.realtimeSinceStartup;
                    _wires.Start(peer, false);
                    _wires.Remote(peer, true, p.sdp.sdp);
                    return;
                case "ANSWER":
                    if (IsHost || !known || p.sdp == null || !_call.TryGetValue(peer, out mine) || mine != call) return;
                    _answered = true;
                    _wires.Remote(peer, false, p.sdp.sdp);
                    return;
                case "CANDIDATE":
                    if (known && p.candidate != null && !string.IsNullOrEmpty(p.candidate.candidate) && _call.TryGetValue(peer, out mine) && mine == call)
                        _wires.Candidate(peer, p.candidate.candidate, p.candidate.sdpMid, p.candidate.sdpMLineIndex);
                    return;
            }
        }

        static string Ufrag(string candidate)
        {
            int at = candidate.IndexOf(" ufrag ", StringComparison.Ordinal);
            if (at < 0) return "";
            at += 7;
            int end = candidate.IndexOf(' ', at);
            return end < 0 ? candidate.Substring(at) : candidate.Substring(at, end - at);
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
            _call.Remove(peer);
            _turnedAway.Remove(peer);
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
                        if (_nameOf.TryGetValue(from, out to)) 
                        {
                            string sdp = Encoding.UTF8.GetString(data);
                            if (IsHost) Post(new AnswerNote { dst = to, payload = new AnswerPayload { sdp = new Sdp { type = "answer", sdp = sdp }, connectionId = _call[from] } });
                            else Post(new OfferNote { dst = to, payload = new OfferPayload { sdp = new Sdp { type = "offer", sdp = sdp }, connectionId = _call[from], label = _call[from] } });
                        }
                        break;
                    case WireEvent.Candidate:
                        var c = Encoding.UTF8.GetString(data).Split(new[] { '\n' }, 3);
                        int line;
                        if (c.Length == 3 && int.TryParse(c[1], out line) && _nameOf.TryGetValue(from, out to))
                            Post(new IceNote { dst = to, payload = new IcePayload { connectionId = _call[from], candidate = new Ice { candidate = c[2], sdpMid = c[0], sdpMLineIndex = line, usernameFragment = Ufrag(c[2]) } } });
                        break;
                    case WireEvent.Open:
                        if (!_nameOf.ContainsKey(from) || _seen.ContainsKey(from)) break;
                        if (_turnedAway.ContainsKey(from)) break;
                        _started.Remove(from);
                        if (IsHost && _seen.Count >= _max - 1)
                        {
                            _wires.Send(from, new[] { FullByte }, true);
                            _turnedAway[from] = Time.realtimeSinceStartup + 3f;
                            break;
                        }
                        _seen[from] = _openedAt = Time.realtimeSinceStartup;
                        Put(LinkEvent.Connected, from);
                        List<byte[]> early;
                        if (_early.TryGetValue(from, out early)) foreach (var d in early) Put(LinkEvent.Data, from, d);
                        _early.Remove(from);
                        break;
                    case WireEvent.Data:
                        if (_turnedAway.ContainsKey(from)) break;
                        if (!IsHost && data.Length == 1 && data[0] == FullByte) { _full = true; break; }
                        if (_seen.ContainsKey(from)) { _seen[from] = Mathf.Max(_seen[from], Time.realtimeSinceStartup); Put(LinkEvent.Data, from, data); }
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
                foreach (var p in new List<int>(_seen.Keys)) _seen[p] = Mathf.Max(now, _seen[p]);
                foreach (var p in new List<int>(_started.Keys)) _started[p] = now;
            }
            _lastTick = now;
            foreach (var p in new List<int>(_seen.Keys)) if (now - _seen[p] > 20f) Forget(p);
            foreach (var p in new List<int>(_turnedAway.Keys)) if (now > _turnedAway[p]) Forget(p);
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
        public override void Wait(float seconds)
        {
            float till = Time.realtimeSinceStartup + seconds;
            foreach (var p in new List<int>(_seen.Keys)) _seen[p] = till;
        }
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
        public static void MicStart() => BoscisMicStart();
        public static void MicStop() => BoscisMicStop();
        public static int MicRead(float[] into) => BoscisMicRead(into, into.Length);
        public static void Play(int who, float[] d, int count, float volume, float pan, float pitch) => BoscisVoicePlay(who, d, count, volume, pan, pitch);
#else
        public const bool Here = false;
        public static void Ready() { }
        public static void MicStart() { }
        public static void MicStop() { }
        public static int MicRead(float[] into) => 0;
        public static void Play(int who, float[] d, int count, float volume, float pan, float pitch) { }
#endif
    }
}
