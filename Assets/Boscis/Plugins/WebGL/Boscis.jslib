// Browser-only bits: direct connections between players (WebRTC), microphone and voice playback.
var BoscisLib = {
  $Bos: { ws: null, lines: {}, events: [], watching: false, hidden: 0, mic: null, micOn: false, micLeft: [], micAcc: 0, micN: 0, ctx: null, voices: {} },

  $BosCtx: function () {
    if (!Bos.ctx) {
      var C = window.AudioContext || window.webkitAudioContext;
      if (C) Bos.ctx = new C();
    }
    if (Bos.ctx && Bos.ctx.state === 'suspended') Bos.ctx.resume();
    return Bos.ctx;
  },

  // The first frame is done: the page may let people in now.
  BoscisReady: function () { window.boscisReady = true; document.dispatchEvent(new CustomEvent('boscisReady')); },

  // ---- multiplayer: one web socket to the matchmaker, and a direct WebRTC line to every player (see Wires.cs)
  $BosPut: function (kind, id, data) {
    if (typeof data === 'string') data = new TextEncoder().encode(data);
    Bos.events.push([kind, id, data || new Uint8Array(0)]);
  },
  $BosStop: function (peer) {
    var l = Bos.lines[peer];
    if (!l) return;
    delete Bos.lines[peer];
    l.dead = true;
    try { l.sure.close(); l.fast.close(); l.pc.close(); } catch (e) { }
  },
  $BosHangUp: function () {
    var s = Bos.ws;
    Bos.ws = null;
    if (s) { s.boscisOld = true; s.close(); }
    for (var p in Bos.lines) BosStop(p);
  },
  BoscisWireSocket: function (id, urlPtr) {
    var url = UTF8ToString(urlPtr), s;
    if (window.boscisMatchmaker) url = window.boscisMatchmaker + url.slice(url.indexOf('?')); // the automatic test brings its own
    if (Bos.ws) { Bos.ws.boscisOld = true; Bos.ws.close(); }
    try { s = Bos.ws = new WebSocket(url); } catch (e) { BosPut(3, id); return; }
    s.boscisId = id;
    s.onopen = function () { if (!s.boscisOld) BosPut(1, id); };
    s.onmessage = function (e) { if (!s.boscisOld && typeof e.data === 'string') BosPut(2, id, e.data); };
    s.onclose = function () { if (!s.boscisOld) { Bos.ws = null; BosPut(3, id); } };
    if (Bos.watching) return;
    Bos.watching = true;
    window.addEventListener('pagehide', BosHangUp);
    // A hidden tab stops running the game. Hang up after a while, so the others can go on without us; we rejoin when we're back.
    document.addEventListener('visibilitychange', function () {
      clearTimeout(Bos.hidden);
      if (document.hidden && !window.boscisInVR) Bos.hidden = setTimeout(function () {
        var had = Bos.ws ? Bos.ws.boscisId : 0, ws = Bos.ws, lines = Object.keys(Bos.lines);
        BosHangUp();
        if (ws) BosPut(3, had);
        lines.forEach(function (p) { BosPut(8, +p); });
      }, 12000);
    });
  },
  BoscisWireSocketSend: function (ptr) { if (Bos.ws && Bos.ws.readyState === 1) Bos.ws.send(UTF8ToString(ptr)); },
  BoscisWireSocketClose: function () { var s = Bos.ws; Bos.ws = null; if (s) { s.boscisOld = true; s.close(); } },
  $BosDescribe: function (peer, l, how) {
    l.pc[how]().then(function (d) { return l.pc.setLocalDescription(d); })
      .then(function () { if (!l.dead) BosPut(4, peer, l.pc.localDescription.sdp); })
      .catch(function (e) { console.warn('[Boscis] connection: ' + e); BosDie(peer, l); });
  },
  $BosDie: function (peer, l) { if (l.dead) return; l.dead = true; BosPut(8, peer); },
  BoscisWireStart: function (peer, call) {
    BosStop(peer);
    var l = { early: [], open: false, dead: false, heard: false }, pc;
    try {
      pc = l.pc = new RTCPeerConnection({ iceServers: [{ urls: 'stun:stun.l.google.com:19302' },
        { urls: ['turn:eu-0.turn.peerjs.com:3478', 'turn:us-0.turn.peerjs.com:3478'], username: 'peerjs', credential: 'peerjsp' }] });
      l.sure = pc.createDataChannel('sure', { negotiated: true, id: 0, ordered: true });
      l.fast = pc.createDataChannel('fast', { negotiated: true, id: 1, ordered: false, maxRetransmits: 0 });
    } catch (e) { console.warn('[Boscis] connection: ' + e); BosPut(8, peer); return; }
    Bos.lines[peer] = l;
    pc.onicecandidate = function (e) { if (e.candidate && e.candidate.candidate && !l.dead) BosPut(5, peer, (e.candidate.sdpMid || '0') + '\n' + (e.candidate.sdpMLineIndex || 0) + '\n' + e.candidate.candidate); };
    pc.onconnectionstatechange = function () { if (pc.connectionState === 'failed' || pc.connectionState === 'closed') BosDie(peer, l); };
    [l.sure, l.fast].forEach(function (c) {
      c.binaryType = 'arraybuffer';
      c.onopen = function () { if (l.open || l.dead || l.sure.readyState !== 'open' || l.fast.readyState !== 'open') return; l.open = true; BosPut(6, peer); };
      c.onmessage = function (e) { if (!l.dead) BosPut(7, peer, new Uint8Array(e.data)); };
      c.onclose = function () { BosDie(peer, l); };
    });
    if (call) BosDescribe(peer, l, 'createOffer');
  },
  BoscisWireRemote: function (peer, offer, ptr) {
    var l = Bos.lines[peer];
    if (!l) return;
    l.pc.setRemoteDescription({ type: offer ? 'offer' : 'answer', sdp: UTF8ToString(ptr) }).then(function () {
      if (l.dead) return;
      l.heard = true;
      l.early.forEach(function (c) { l.pc.addIceCandidate(c).catch(function () { }); });
      l.early = [];
      if (offer) BosDescribe(peer, l, 'createAnswer');
    }).catch(function (e) { console.warn('[Boscis] connection: ' + e); BosDie(peer, l); });
  },
  BoscisWireCandidate: function (peer, ptr, midPtr, line) {
    var l = Bos.lines[peer], c = { candidate: UTF8ToString(ptr), sdpMid: UTF8ToString(midPtr), sdpMLineIndex: line };
    if (!l || l.dead) return;
    if (l.heard) l.pc.addIceCandidate(c).catch(function () { }); else l.early.push(c);
  },
  BoscisWireSend: function (peer, ptr, len, sure) {
    var l = Bos.lines[peer], c = l && (sure ? l.sure : l.fast);
    if (!c || c.readyState !== 'open' || (!sure && c.bufferedAmount > 200000)) return;
    try { c.send(HEAPU8.slice(ptr, ptr + len)); } catch (e) { }
  },
  BoscisWireStop: function (peer) { BosStop(peer); },
  BoscisWireStopAll: function () { BosHangUp(); Bos.events = []; },
  BoscisWireNext: function (ptr, max) {
    while (Bos.events.length) {
      var e = Bos.events.shift(), d = e[2];
      if (d.length + 5 > max) continue;
      HEAPU8[ptr] = e[0];
      HEAPU8[ptr + 1] = e[1] & 255; HEAPU8[ptr + 2] = (e[1] >> 8) & 255; HEAPU8[ptr + 3] = (e[1] >> 16) & 255; HEAPU8[ptr + 4] = (e[1] >> 24) & 255;
      HEAPU8.set(d, ptr + 5);
      return d.length + 5;
    }
    return 0;
  },

  // ---- microphone, 8 kHz mono
  BoscisMicStart: function () {
    if (Bos.micOn) return;
    Bos.micOn = true;
    var ctx = BosCtx();
    if (!ctx || !navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) { Bos.micOn = false; return; }
    navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true } }).then(function (stream) {
      if (!Bos.micOn) { stream.getTracks().forEach(function (t) { t.stop(); }); return; }
      var src = ctx.createMediaStreamSource(stream), node = ctx.createScriptProcessor(2048, 1, 1), step = ctx.sampleRate / 8000, at = 0;
      node.onaudioprocess = function (e) {
        var d = e.inputBuffer.getChannelData(0);
        for (var i = 0; i < d.length; i++) {
          Bos.micAcc += d[i]; Bos.micN++; at++;
          if (at >= step) { at -= step; Bos.micLeft.push(Bos.micAcc / Bos.micN); Bos.micAcc = 0; Bos.micN = 0; }
        }
        if (Bos.micLeft.length > 16000) Bos.micLeft.splice(0, Bos.micLeft.length - 8000);
      };
      src.connect(node); node.connect(ctx.destination);
      Bos.mic = { stream: stream, src: src, node: node };
    }).catch(function () { Bos.micOn = false; });
  },
  BoscisMicStop: function () {
    Bos.micOn = false; Bos.micLeft = [];
    if (!Bos.mic) return;
    Bos.mic.node.disconnect(); Bos.mic.src.disconnect();
    Bos.mic.stream.getTracks().forEach(function (t) { t.stop(); });
    Bos.mic = null;
  },
  BoscisMicRead: function (ptr, count) {
    if (Bos.micLeft.length < count) return 0;
    HEAPF32.set(Bos.micLeft.splice(0, count), ptr >> 2);
    return count;
  },

  // ---- somebody talking; samples are 8 kHz floats
  BoscisVoicePlay: function (who, ptr, count, volume, pan, pitch) {
    var ctx = BosCtx();
    if (!ctx || ctx.state !== 'running' || volume <= 0.001) return;
    var buf = ctx.createBuffer(1, count, 8000);
    buf.getChannelData(0).set(HEAPF32.subarray(ptr >> 2, (ptr >> 2) + count));
    var src = ctx.createBufferSource(); src.buffer = buf; src.playbackRate.value = pitch;
    var g = ctx.createGain(); g.gain.value = volume;
    src.connect(g);
    if (ctx.createStereoPanner) { var p = ctx.createStereoPanner(); p.pan.value = pan; g.connect(p); p.connect(ctx.destination); } else g.connect(ctx.destination);
    var t = Bos.voices[who] || 0, now = ctx.currentTime;
    if (t < now || t > now + 1) t = now + 0.08;
    src.start(t);
    Bos.voices[who] = t + count / 8000 / pitch;
  },

  // ---- the lab's camera: a picture or a video, straight into the downloads (window.boscisSaved: what the automatic test looks at)
  $BosSave: function (blob, name) {
    var a = document.createElement('a');
    a.href = URL.createObjectURL(blob); a.download = name; a.style.display = 'none';
    document.body.appendChild(a); a.click(); a.remove();
    setTimeout(function () { URL.revokeObjectURL(a.href); }, 60000);
    (window.boscisSaved = window.boscisSaved || []).push({ name: name, size: blob.size });
  },
  BoscisSnap: function (ptr, len, name) { BosSave(new Blob([HEAPU8.slice(ptr, ptr + len)], { type: 'image/jpeg' }), UTF8ToString(name)); },
  BoscisFilmStart: function (w, h, fps, name) {
    try {
      var c = document.createElement('canvas'); c.width = w; c.height = h;
      var g = c.getContext('2d', { alpha: false }), s = c.captureStream(fps), kind = ['video/webm;codecs=vp9', 'video/webm;codecs=vp8', 'video/webm', 'video/mp4'].filter(function (k) { return MediaRecorder.isTypeSupported(k); })[0];
      var f = Bos.film = { c: c, g: g, w: w, h: h, bits: [], name: UTF8ToString(name), pic: g.createImageData(w, h) };
      f.rec = new MediaRecorder(s, { mimeType: kind, videoBitsPerSecond: h > 800 ? 16000000 : 8000000 });
      f.rec.ondataavailable = function (e) { if (e.data.size) f.bits.push(e.data); };
      f.rec.onstop = function () { BosSave(new Blob(f.bits, { type: kind }), kind.indexOf('mp4') > 0 ? f.name.replace('.webm', '.mp4') : f.name); };
      f.rec.start(1000);
      return 1;
    } catch (e) { console.log('[Boscis] film: ' + e); Bos.film = null; return 0; }
  },
  BoscisFilmFrame: function (ptr, len) {
    var f = Bos.film;
    if (!f || len !== f.w * f.h * 4) return;
    f.pic.data.set(HEAPU8.subarray(ptr, ptr + len));
    f.g.putImageData(f.pic, 0, 0);
  },
  BoscisFilmStop: function () { var f = Bos.film; Bos.film = null; if (f) setTimeout(function () { f.rec.stop(); }, 150); }
};
BoscisLib.$BosCtx__deps = ['$Bos'];
BoscisLib.$BosPut__deps = ['$Bos'];
BoscisLib.$BosStop__deps = ['$Bos'];
BoscisLib.$BosHangUp__deps = ['$Bos', '$BosStop'];
BoscisLib.$BosDie__deps = ['$BosPut'];
BoscisLib.$BosDescribe__deps = ['$BosPut', '$BosDie'];
autoAddDeps(BoscisLib, '$Bos');
['$BosCtx', '$BosPut', '$BosStop', '$BosHangUp', '$BosDie', '$BosDescribe', '$BosSave'].forEach(function (d) { autoAddDeps(BoscisLib, d); });
mergeInto(LibraryManager.library, BoscisLib);
