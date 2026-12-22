// The page around the game: loads it, lets you choose headset / PC / phone, and turns touches into game controls.
(function () {
  var $ = function (id) { return document.getElementById(id); };
  var canvas = $('unity-canvas'), menu = $('menu'), note = $('note'), bar = $('bar'), pad = $('pad');
  var touch = window.matchMedia('(pointer: coarse)').matches && navigator.maxTouchPoints > 0;
  var headset = /OculusBrowser|Quest|Pico/i.test(navigator.userAgent);
  var game = null, vrOk = false, vrOn = false;
  window.unityInstance = null;

  function tell(method, arg) { if (game) game.SendMessage('Boscis', method, arg); }
  function best(id) { ['vr', 'pc', 'phone'].forEach(function (b) { $(b).classList.toggle('best', b === id); }); }
  function suggest() { best(vrOk && (headset || !touch) ? (headset ? 'vr' : 'pc') : touch && !headset ? 'phone' : headset ? 'vr' : 'pc'); }
  suggest();

  // ---- headset
  document.addEventListener('onVRSupportedCheck', function (e) { vrOk = !!e.detail.supported; headsetNote(); });
  function headsetNote() {
    $('vr').disabled = !(game && vrOk);
    $('vrnote').textContent = vrOk ? 'Push the ground with your hands' : window.isSecureContext ? 'Open this page in your Quest browser' : 'VR needs an https:// address';
    suggest();
  }
  if (navigator.xr && navigator.xr.isSessionSupported) {
    navigator.xr.isSessionSupported('immersive-vr').then(function (ok) { vrOk = ok; headsetNote(); }, headsetNote);
  } else headsetNote();

  // Headsets: less detail at the edge of your view, where the lenses blur it anyway.
  function lighten(s) {
    var update = s.updateRenderState && s.updateRenderState.bind(s);
    if (!update) return;
    s.updateRenderState = function (state) {
      try { if (state && state.baseLayer && 'fixedFoveation' in state.baseLayer) state.baseLayer.fixedFoveation = 0.8; } catch (e) { }
      return update(state);
    };
  }

  // We hear about the headset session here, so the menu can come back when you take it off.
  function watchSessions() {
    if (!navigator.xr || !navigator.xr.requestSession || navigator.xr.boscis) return;
    var ask = navigator.xr.requestSession.bind(navigator.xr);
    navigator.xr.boscis = true;
    navigator.xr.requestSession = function (mode, opts) {
      return ask(mode, opts).then(function (s) {
        vrOn = window.boscisInVR = true;
        menu.hidden = true;
        lighten(s);
        s.addEventListener('end', function () { vrOn = window.boscisInVR = false; note.textContent = 'You left VR. Keep playing?'; menu.hidden = false; });
        return s;
      }, function (err) {
        note.textContent = "The headset didn't start VR (" + (err && err.message || err) + '). Try again.';
        menu.hidden = false;
        throw err;
      });
    };
  }

  $('vr').onclick = function () {
    pad.hidden = true;
    tell('PadMode', 'pc');
    if (!vrOn) game.Module.WebXR.toggleVR();
  };
  $('pc').onclick = function () {
    tell('PadMode', 'pc');
    pad.hidden = true;
    menu.hidden = true;
    canvas.focus();
  };
  $('phone').onclick = function () {
    tell('PadMode', 'phone');
    pad.hidden = false;
    menu.hidden = true;
    var el = document.documentElement, full = el.requestFullscreen || el.webkitRequestFullscreen;
    if (touch && full) {
      try {
        var p = full.call(el);
        if (p && p.then) p.then(function () { if (screen.orientation && screen.orientation.lock) return screen.orientation.lock('landscape'); }).catch(function () { });
      } catch (e) { }
    }
  };

  // ---- phone controls: left stick walks, dragging anywhere else looks, a quick tap presses what you tapped
  var stick = $('stick'), knob = $('knob'), look = $('look'), stickId = null, looks = {};
  function moveStick(e) {
    var r = stick.getBoundingClientRect(), R = r.width / 2, x = (e.clientX - r.left - R) / (R * 0.8), y = -(e.clientY - r.top - R) / (R * 0.8), m = Math.hypot(x, y);
    if (m > 1) { x /= m; y /= m; }
    knob.style.transform = 'translate(' + x * 42 + 'px,' + -y * 42 + 'px)';
    tell('PadMove', x.toFixed(3) + ',' + y.toFixed(3));
  }
  function stopStick(e) {
    if (e && e.pointerId !== stickId) return;
    stickId = null;
    knob.style.transform = '';
    tell('PadMove', '0,0');
  }
  stick.addEventListener('pointerdown', function (e) { if (stickId !== null) return; stickId = e.pointerId; stick.setPointerCapture(e.pointerId); moveStick(e); });
  stick.addEventListener('pointermove', function (e) { if (e.pointerId === stickId) moveStick(e); });
  stick.addEventListener('pointerup', stopStick);
  stick.addEventListener('pointercancel', stopStick);

  look.addEventListener('pointerdown', function (e) { looks[e.pointerId] = { x: e.clientX, y: e.clientY, far: 0, t: e.timeStamp }; look.setPointerCapture(e.pointerId); });
  look.addEventListener('pointermove', function (e) {
    var l = looks[e.pointerId];
    if (!l) return;
    var dx = e.clientX - l.x, dy = e.clientY - l.y;
    l.x = e.clientX; l.y = e.clientY; l.far += Math.abs(dx) + Math.abs(dy);
    tell('PadLook', (dx * 0.28).toFixed(3) + ',' + (-dy * 0.28).toFixed(3));
  });
  function endLook(e) {
    var l = looks[e.pointerId];
    delete looks[e.pointerId];
    if (l && e.type === 'pointerup' && l.far < 12 && e.timeStamp - l.t < 350)
      tell('PadTap', (e.clientX / window.innerWidth).toFixed(4) + ',' + (1 - e.clientY / window.innerHeight).toFixed(4));
  }
  look.addEventListener('pointerup', endLook);
  look.addEventListener('pointercancel', endLook);

  Array.prototype.forEach.call(pad.querySelectorAll('button'), function (b) {
    var name = b.getAttribute('data-b');
    b.addEventListener('pointerdown', function (e) { e.preventDefault(); b.setPointerCapture(e.pointerId); b.classList.add('on'); tell('PadDown', name); });
    var up = function () { if (!b.classList.contains('on')) return; b.classList.remove('on'); tell('PadUp', name); };
    b.addEventListener('pointerup', up);
    b.addEventListener('pointercancel', up);
  });
  document.addEventListener('contextmenu', function (e) { e.preventDefault(); });
  window.addEventListener('blur', function () { if (!pad.hidden) stopStick(); });

  // ---- the game itself
  config.devicePixelRatio = Math.min(window.devicePixelRatio || 1, touch && !headset ? 1.4 : 1.5);
  config.showBanner = function (msg, type) { console[type === 'error' ? 'error' : 'warn']('[page] ' + msg); if (type === 'error') { note.textContent = msg; menu.hidden = false; } };
  watchSessions();
  var s = document.createElement('script');
  s.src = loaderUrl;
  s.onerror = function () { note.textContent = "Couldn't download the game. Check your internet and reload the page."; };
  s.onload = function () {
    createUnityInstance(canvas, config, function (p) { bar.style.width = Math.round(p * 100) + '%'; }).then(function (g) {
      window.unityInstance = g;
      if (window.boscisReady) open(g); else { note.textContent = 'Waking up the monkeys...'; document.addEventListener('boscisReady', function () { open(g); }, { once: true }); }
    }).catch(function (m) { note.textContent = 'The game could not start: ' + m; });
  };
  function open(g) {
      game = g;
      bar.parentNode.style.visibility = 'hidden';
      note.textContent = 'How do you want to play?';
      $('pc').disabled = $('phone').disabled = false;
      headsetNote();
  }
  document.body.appendChild(s);
})();
