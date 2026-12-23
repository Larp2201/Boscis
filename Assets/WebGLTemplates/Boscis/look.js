// How the page looks: Boscis' head in fat pixels falling into place while the game loads, his name, and the glass of the buttons.
var Look = (function () {
  var N = 56, STYLES = 10, BIT = 4, FRAME = 70; // head.png: 10 styles of 56 x 56 (tools/textures/make_loading.py), all equally bright
  var calm = window.matchMedia('(prefers-reduced-motion: reduce)');
  var menu = document.getElementById('menu'), head = document.getElementById('head'), word = document.getElementById('word');
  var g = head.getContext('2d'), sheet = new Image(), done = 0, style = 0, burst = 0, rest = 0, bits = [], ox = 0, oy = 0;

  // Every bit of the head starts somewhere else and comes home at its own moment.
  for (var y = 0; y < N; y += BIT) for (var x = 0; x < N; x += BIT) {
    var a = Math.random() * 6.283, r = 4 + Math.random() * 16;
    bits.push({ x: x, y: y, dx: Math.cos(a) * r, dy: Math.sin(a) * r, at: Math.random() < 0.45 ? 0 : 0.12 + 0.85 * Math.random() });
  }

  function pick(n) { return Math.floor(Math.random() * n); }

  function draw() {
    if (menu.hidden || !sheet.complete || !sheet.naturalWidth) return;
    g.clearRect(0, 0, head.width, head.height);
    var slip = burst > 0 ? pick(3) - 1 : 0;
    bits.forEach(function (b) {
      var k = b.at > 0 ? Math.max(0, Math.min(1, (b.at - done) / 0.12)) : 0;
      g.drawImage(sheet, style * N + b.x, b.y, BIT, BIT, Math.round(ox + b.x + b.dx * k + slip), Math.round(oy + b.y + b.dy * k), BIT, BIT);
    });
  }

  // Loading: another style every 70 ms. Ready: he mostly holds still, so you can read the buttons, and glitches in bursts.
  function tick() {
    if (calm.matches) { style = 0; burst = 0; }
    else if (done < 1 || burst > 0) {
      var s = pick(STYLES - 1); style = s >= style ? s + 1 : s;
      if (done >= 1 && --burst <= 0) { style = 0; rest = 10 + pick(22); }
    } else if (--rest <= 0) burst = 5 + pick(9);
    else return;
    draw();
  }

  var FONT = { B: '11110 10001 10001 11110 10001 10001 11110', O: '01110 10001 10001 10001 10001 10001 01110', S: '01111 10000 10000 01110 00001 00001 11110', C: '01110 10001 10000 10000 10000 10001 01110', I: '111 010 010 010 010 010 111' };
  function letters(t, text, x, y, u) {
    text.split('').forEach(function (c) {
      var rows = FONT[c].split(' ');
      rows.forEach(function (row, j) { row.split('').forEach(function (p, i) { if (p === '1') t.fillRect(x + i * u, y + j * u, u, u); }); });
      x += (rows[0].length + 1) * u;
    });
  }

  function size() {
    var w = menu.clientWidth, h = menu.clientHeight, d = Math.min(window.devicePixelRatio || 1, 2);
    if (!w || !h) return;
    var tall = w < h * 1.15, cell = Math.max(3, Math.floor(Math.min(h * (tall ? 0.74 : 0.98) / N, w * 1.12 / N)));
    head.width = Math.ceil(w / cell); head.height = Math.ceil(h / cell);
    head.style.width = head.width * cell + 'px'; head.style.height = head.height * cell + 'px';
    ox = Math.round((w / cell - N) / 2);
    var mid = tall ? 0.53 : 0.46;
    oy = Math.round(h * mid / cell - N / 2);
    word.width = w * d; word.height = h * d;
    var t = word.getContext('2d');
    t.scale(d, d); t.fillStyle = '#fff';
    if (tall) {
      var u = Math.floor(Math.min((w - 32) / 33, h * 0.17 / 7));
      letters(t, 'BOSCIS', Math.round((w - 33 * u) / 2), Math.max(16, Math.round(h * 0.045)), u);
    } else {
      var side = w / 2 - 20 * cell, v = Math.floor(Math.min((side - 24) / 18.5, h * 0.36 / 7)), top = Math.round(h * 0.4 - 3.5 * v);
      letters(t, 'BOS', Math.round(side - 18 * v), top, v);
      letters(t, 'CIS', Math.round(w - side + v), top, v);
    }
    draw();
  }

  // The lens: a picture that tells the browser how far to push every pixel behind the button. Only Chrome-like browsers (the Quest's too)
  // can do that; others keep the plain blur from page.css.
  var bends = !!(window.chrome || navigator.userAgentData || /Chrome\//.test(navigator.userAgent)), made = 0;
  function lens(el) {
    var w = Math.round(el.offsetWidth), h = Math.round(el.offsetHeight);
    if (!bends || !w || !h || el.lens === w + 'x' + h) return;
    el.lens = w + 'x' + h;
    var c = document.createElement('canvas'), R = Math.min(h / 2, parseFloat(getComputedStyle(el).borderTopLeftRadius) || 0), rim = Math.min(26, h * 0.32);
    c.width = w; c.height = h;
    var t = c.getContext('2d'), im = t.createImageData(w, h), p = im.data;
    for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) {
      var qx = x + 0.5 - w / 2, qy = y + 0.5 - h / 2, ax = Math.abs(qx) - (w / 2 - R), ay = Math.abs(qy) - (h / 2 - R);
      var bx = Math.max(ax, 0), by = Math.max(ay, 0), far = Math.hypot(bx, by) + Math.min(Math.max(ax, ay), 0) - R; // below 0 = inside
      var len = Math.hypot(bx, by) || 1, nx = bx / len * Math.sign(qx), ny = by / len * Math.sign(qy);
      if (!bx && !by) { if (ax > ay) nx = Math.sign(qx); else ny = Math.sign(qy); }
      var k = Math.max(0, 1 + far / rim); k = k * k;
      var i = (y * w + x) * 4;
      p[i] = 128 - nx * k * 127; p[i + 1] = 128 - ny * k * 127; p[i + 2] = 128; p[i + 3] = 255;
    }
    t.putImageData(im, 0, 0);
    var id = 'lens' + made++, box = document.createElement('div');
    box.style.cssText = 'position:absolute;width:0;height:0;overflow:hidden';
    box.innerHTML = '<svg width="0" height="0"><filter id="' + id + '" x="0" y="0" width="' + w + '" height="' + h + '" filterUnits="userSpaceOnUse" primitiveUnits="userSpaceOnUse" color-interpolation-filters="sRGB">'
      + '<feImage href="' + c.toDataURL() + '" x="0" y="0" width="' + w + '" height="' + h + '" result="map"/>'
      + '<feGaussianBlur in="SourceGraphic" stdDeviation="1.6" result="soft"/>'
      + '<feDisplacementMap in="soft" in2="map" scale="' + Math.round(h * 0.75) + '" xChannelSelector="R" yChannelSelector="G"/></filter></svg>';
    document.body.appendChild(box);
    if (el.lensBox) el.lensBox.remove();
    el.lensBox = box;
    el.style.backdropFilter = 'url(#' + id + ') saturate(1.35) brightness(.82)';
  }
  function glass() { Array.prototype.forEach.call(document.querySelectorAll('.glass'), lens); }

  menu.addEventListener('pointermove', function (e) {
    Array.prototype.forEach.call(document.querySelectorAll('.glass'), function (el) {
      var r = el.getBoundingClientRect();
      el.style.setProperty('--x', e.clientX - r.left + 'px'); el.style.setProperty('--y', e.clientY - r.top + 'px');
    });
  });
  new ResizeObserver(function () { size(); glass(); }).observe(menu);
  sheet.onload = draw;
  sheet.src = 'head.png';
  setInterval(tick, FRAME);

  return {
    /** How much of the game is there, 0 to 1. */
    progress: function (p) { done = Math.max(done, Math.min(p, 0.99)); },
    ready: function () { done = 1; style = 0; burst = 10; draw(); }
  };
})();
