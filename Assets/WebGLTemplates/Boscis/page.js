// The page around the game: loads it and starts VR. With ?test at the end of the address it also shows a button that starts the game
// without a headset: only the automatic tests use that.
(function () {
  var $ = function (id) { return document.getElementById(id); };
  var canvas = $('unity-canvas'), menu = $('menu'), note = $('note'), bar = $('bar'), name = $('vrname');
  var test = /[?&]test\b/.test(location.search);
  var game = null, vrOk = false, vrOn = false;
  window.unityInstance = null;
  $('pc').hidden = !test;

  // ---- headset
  document.addEventListener('onVRSupportedCheck', function (e) { vrOk = !!e.detail.supported; show(); });
  function show() {
    if (!game) return;
    $('vr').disabled = !vrOk;
    name.textContent = 'Play in VR';
    note.textContent = vrOk ? 'Push the ground with your hands' : window.isSecureContext ? "Open this page in your Quest's browser" : 'VR needs an https:// address';
  }
  if (navigator.xr && navigator.xr.isSessionSupported) navigator.xr.isSessionSupported('immersive-vr').then(function (ok) { vrOk = ok; show(); }, show);

  // Less detail at the edge of your view, where the lenses blur it anyway.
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
        s.addEventListener('end', function () { vrOn = window.boscisInVR = false; name.textContent = 'Back into VR'; note.textContent = 'You left VR. Keep playing?'; menu.hidden = false; });
        return s;
      }, function (err) {
        note.textContent = "The headset didn't start VR (" + (err && err.message || err) + '). Try again.';
        menu.hidden = false;
        throw err;
      });
    };
  }

  $('vr').onclick = function () { if (game && !vrOn) game.Module.WebXR.toggleVR(); };
  $('pc').onclick = function () { menu.hidden = true; canvas.focus(); };
  document.addEventListener('contextmenu', function (e) { e.preventDefault(); });

  // ---- the game itself
  function stuck(why) { name.textContent = 'Something broke'; note.textContent = why; bar.style.width = 0; menu.hidden = false; }
  config.devicePixelRatio = Math.min(window.devicePixelRatio || 1, 1.5);
  config.showBanner = function (msg, type) { console[type === 'error' ? 'error' : 'warn']('[page] ' + msg); if (type === 'error') stuck(msg); };
  watchSessions();
  var s = document.createElement('script');
  s.src = loaderUrl;
  s.onerror = function () { stuck('Check your internet and reload the page'); };
  s.onload = function () {
    createUnityInstance(canvas, config, function (p) {
      var n = Math.round(p * 100);
      bar.style.width = n + '%'; name.textContent = 'Loading ' + n + '%'; Look.progress(p);
    }).then(function (g) {
      window.unityInstance = g;
      if (window.boscisReady) open(g); else { note.textContent = 'Building the lab'; document.addEventListener('boscisReady', function () { open(g); }, { once: true }); }
    }).catch(function (m) { stuck('The game could not start: ' + m); });
  };
  function open(g) {
    game = g;
    bar.hidden = true;
    $('pc').disabled = false;
    Look.ready();
    show();
  }
  document.body.appendChild(s);
})();
