// Browser-only bits: microphone and voice playback, and a "test room" between tabs of the same browser
// (BroadcastChannel), used when the real online service isn't set up.
var BoscisLib = {
  $Bos: { ch: null, inbox: [], mic: null, micOn: false, micLeft: [], micAcc: 0, micN: 0, ctx: null, voices: {} },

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

  // ---- rooms between tabs
  BoscisChannelOpen: function (namePtr) {
    if (typeof BroadcastChannel === 'undefined') return 0;
    if (Bos.ch) Bos.ch.close();
    Bos.inbox = [];
    Bos.ch = new BroadcastChannel(UTF8ToString(namePtr));
    Bos.ch.onmessage = function (e) { if (Bos.inbox.length < 5000) Bos.inbox.push(e.data); };
    return 1;
  },
  BoscisChannelClose: function () { if (Bos.ch) Bos.ch.close(); Bos.ch = null; Bos.inbox = []; },
  BoscisChannelSend: function (ptr, len) { if (Bos.ch) Bos.ch.postMessage(HEAPU8.slice(ptr, ptr + len)); },
  BoscisChannelRead: function (ptr, max) {
    while (Bos.inbox.length) {
      var m = Bos.inbox.shift();
      if (!m || !m.length || m.length > max) continue;
      HEAPU8.set(m, ptr);
      return m.length;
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
  }
};
BoscisLib.$BosCtx__deps = ['$Bos'];
autoAddDeps(BoscisLib, '$Bos');
autoAddDeps(BoscisLib, '$BosCtx');
mergeInto(LibraryManager.library, BoscisLib);
