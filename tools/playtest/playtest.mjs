// Plays the browser build like a person would: PC, phone, a pretend Quest 3 headset, and two players in one room.
//   node tools/playtest/playtest.mjs <folder with the built site> [pc,sandbox,mine,maps,modes,phone,vr,online,live, or a share like maps:0]
// Pictures land in tools/.out/playtest. With PRINT_SHOTS=1 they're also printed into the log as text (IMG lines), so they
// can be looked at from places that can only read the log: see tools/playtest/shots.py.
import { chromium, devices } from 'playwright';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';

const root = path.resolve(process.argv[2] || 'site');
const parts = (process.argv[3] || 'pc,sandbox,mine,maps,modes,phone,vr,online').split(',');
// "maps:1" is every map of the second share, so several machines can split the work.
const share = (name, of) => { const p = parts.find((x) => x.startsWith(name + ':')); return (list) => p ? list.filter((_, i) => i % of === +p.split(':')[1]) : list; };
const out = path.resolve('tools/.out/playtest');
fs.mkdirSync(out, { recursive: true });
const iwerDir = path.dirname(createRequire(import.meta.url).resolve('iwer/package.json'));

const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json' };
const server = http.createServer((q, r) => {
  let f = path.join(root, decodeURIComponent(q.url.split('?')[0]));
  if (f.endsWith('/')) f += 'index.html';
  if (!f.startsWith(root) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); }
  r.writeHead(200, { 'Content-Type': types[path.extname(f)] || 'application/octet-stream' });
  fs.createReadStream(f).pipe(r);
});
await new Promise((ok) => server.listen(0, '127.0.0.1', ok));
const url = `http://127.0.0.1:${server.address().port}/`;

const failures = [], problems = new Map();
const check = (name, ok, extra = '') => { console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}  ${extra}`); if (!ok) failures.push(name); return ok; };
const wait = (ms) => new Promise((ok) => setTimeout(ok, ms));
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--disable-background-timer-throttling', '--disable-renderer-backgrounding', '--disable-backgrounding-occluded-windows', '--autoplay-policy=no-user-gesture-required', '--disable-features=WebRtcHideLocalIpsWithMdns'] });

class Player {
  constructor(page, tag) {
    this.page = page; this.tag = tag; this.reports = []; this.n = 0;
    page.on('console', (m) => {
      const t = m.text();
      const at = t.indexOf('[Boscis-report] ');
      if (at >= 0) { try { this.reports.push(JSON.parse(t.slice(at + 16).split('\n')[0])); } catch (e) { console.log('bad report', t.slice(0, 300)); } return; }
      if (t.startsWith('[Boscis]')) console.log(`      ${tag}: ${t.split('\n')[0]}`);
      if (m.type() === 'error' || /Exception|NullReference|\[Boscis\].*(missing|failed|no material|no model)/i.test(t)) this.problem(t);
    });
    page.on('pageerror', (e) => this.problem('page error: ' + e.message));
  }
  problem(t) {
    if (/favicon|AudioContext|GL Driver Message|GPU stall|pointer ?lock/i.test(t)) return;
    const k = t.slice(0, 1800);
    if (!problems.has(k)) console.log(`ERROR ${this.tag}: ${k}`);
    problems.set(k, (problems.get(k) || 0) + 1);
  }
  send(method, arg = '') { return this.page.evaluate(([m, a]) => window.unityInstance.SendMessage('Boscis', m, a), [method, String(arg)]); }
  async report() {
    const tag = `r${++this.n}`;
    await this.send('DevReport', tag);
    for (let i = 0; i < 200; i++) { const r = this.reports.find((x) => x.tag === tag); if (r) return r; await wait(50); }
    throw new Error(this.tag + ': no report');
  }
  async until(what, test, ms = 40000) {
    const end = Date.now() + ms;
    let r;
    do { r = await this.report(); if (test(r)) { return r; } await wait(400); } while (Date.now() < end);
    check(what, false, JSON.stringify(r));
    return r;
  }
  async open(button) {
    await this.page.goto(url);
    await this.page.waitForFunction((b) => window.unityInstance && !document.getElementById(b).disabled, button, { timeout: 240000 });
    if (this.shotMenu) await this.shot('menu');
    await this.page.click('#' + button);
    await wait(1500);
  }
  async shot(name) {
    const file = path.join(out, `${this.tag}-${name}.jpg`);
    await this.page.screenshot({ path: file, type: 'jpeg', quality: 60, scale: 'css', timeout: 120000 });
    if (process.env.PRINT_SHOTS) {
      const b = fs.readFileSync(file).toString('base64');
      for (let i = 0; i < b.length; i += 6000) console.log(`IMG ${this.tag}-${name} ${i / 6000} ${b.slice(i, i + 6000)}`);
    }
  }
}

async function part(name, run) {
  if (!parts.some((x) => x.split(':')[0] === name)) return;
  console.log(`\n==== ${name}`);
  try { await run(); } catch (e) { check(name + ' ran to the end', false, String(e && e.stack || e).slice(0, 600)); }
}

const pcPage = async (tag, ctx) => new Player(await (ctx || await browser.newContext({ viewport: { width: 800, height: 450 } })).newPage(), tag);

let pc = null;
async function getPc() { if (!pc) { pc = await pcPage('pc'); pc.shotMenu = true; await pc.open('pc'); } return pc; }

await part('pc', async () => {
  const p = await getPc();
  let r = await p.report();
  check('starts in the hub', r.map === 'hub' && !r.vr, JSON.stringify(r));
  await p.shot('hub');
  for (const [n, at] of [['modes', '-4.5,0,11.5,0'], ['play', '3,0,10.5,0'], ['quests', '-11,0,10.5,270'], ['settings', '-11.5,0,-10,270'], ['computer', '-12.2,0,2,270'], ['monkey', '0,0,-7,180']]) {
    await p.send('DevTeleport', at); await wait(1200); await p.shot('hub-' + n);
  }
  await p.send('DevTeleport', '0,0,-4,0'); await wait(800);
  const a = await p.report();
  await p.page.keyboard.down('KeyW'); await wait(2500); await p.page.keyboard.up('KeyW');
  const b = await p.report();
  check('W walks forward', b.head[2] - a.head[2] > 1.5, `${a.head} -> ${b.head}`);
  await p.page.keyboard.press('KeyH'); await wait(500);
});

await part('sandbox', async () => {
  const p = await getPc();
  await p.send('DevMode', 'Sandbox,town'); // it has no rounds, so it gets its own part
  await p.until('sandbox starts', (x) => x.map === 'town' && x.mode >= 0);
  await wait(1500);
  await p.send('DevMenu', 3); await wait(900); await p.shot('guns-menu');
  await p.send('DevGun', 3); await wait(700);
  let r = await p.report();
  check('sandbox gives you a gun', r.tool === 'Weapon' && r.gun !== 'None', `${r.tool} ${r.gun}`);
  await p.shot('gun');
  await p.send('DevGun', 0); await wait(400);
  await p.page.keyboard.press('KeyX'); await wait(900);
  r = await p.report();
  check('you keep your arms while the setting is off', r.arms === 2, String(r.arms));
  await p.send('DevSelfRip', 1);
  await p.page.keyboard.press('KeyX');
  r = await p.until('X rips your left arm off', (x) => x.arms === 1);
  check('X rips your left arm off', r.arms === 1);
  await wait(900); await p.shot('own-arm');
  await wait(1200); await p.page.keyboard.press('KeyX');
  r = await p.until('X again rips the other one off', (x) => x.arms === 0);
  check('X again rips the other one off', r.arms === 0);
  await wait(600); await p.shot('no-arms');
  await p.send('DevHub'); await p.until('back to the hub', (x) => x.map === 'hub');
  await p.send('DevTeleport', '-11.5,0,-10,270'); await wait(1200); await p.shot('settings-on');
  await p.send('DevSelfRip', 0);
});

// The whole mining job, with mouse and keyboard: break a rock, pick up a chunk, put it in the cart, push, get paid.
await part('mine', async () => {
  const p = await getPc();
  await p.page.mouse.move(400, 225);
  await p.send('DevTeleport', '5,0,-33.3,180'); await p.send('DevLook', 20); await wait(900);
  await p.page.keyboard.press('Digit2'); await wait(900);
  let r = await p.report();
  const before = r;
  check('2 gives you the pickaxe', r.tool === 'Pickaxe', r.tool);
  await p.shot('pickaxe');
  await p.page.keyboard.down('KeyE');
  r = await p.until('the rock breaks', (x) => x.xp > before.xp, 30000);
  await p.page.keyboard.up('KeyE');
  check('the rock breaks into chunks', r.xp > before.xp && r.chunks.length >= 2, `xp ${before.xp} -> ${r.xp}, ${r.chunks.length} chunks`);
  await wait(3500); await p.shot('chunks');
  for (let i = 0; i < 6 && !r.holding; i++) { // stand next to a chunk, look at it, grab it
    r = await p.report();
    const c = r.chunks[i % r.chunks.length];
    await p.send('DevTeleport', `${c[0]},0,${c[2] + 1.1},180`);
    await p.send('DevLook', Math.atan2(0.95 - c[1], 1.1) * 180 / Math.PI); await wait(900);
    await p.page.keyboard.press('KeyF'); await wait(900);
    r = await p.report();
  }
  check('you can pick up a chunk', r.holding && r.tool === 'Hands', `${r.holding} ${r.tool}`);
  await p.shot('holding-chunk');
  // Teleporting lets go of things, so walk to the cart from here: the chunk gets carried like a player would.
  await p.send('DevCarry', '-7.3,0,-31,270'); await p.send('DevLook', 14); await wait(900);
  await p.page.keyboard.press('KeyF'); await wait(2500);
  await p.shot('in-the-cart');
  await p.page.keyboard.press('KeyE');
  r = await p.until('the cart pays bananas', (x) => x.bananas > before.bananas, 90000);
  check('the cart pays bananas', r.bananas > before.bananas, `${before.bananas} -> ${r.bananas}`);
  await p.shot('paid');
});

await part('maps', async () => {
  const p = await getPc();
  const views = {
    school: ['', '0,0,4,0'], parkinglot: ['', '0,0,-6,20'], backrooms: ['', ''], town: ['', '0,0,-12,30'],
    mineshaft: ['', '-19,4,8,110'], mall: ['', '0,4.5,-1.5,70'], moonbase: ['14,0,-22,320', ''], treehouse: ['', '17,6.4,3,300'],
    rooftops: ['', '22,4,20,220'], pirateship: ['', '20,0.6,-9,300'], chessboard: ['', '-14,0,-14,45'], saloon: ['', '4,0,-5,320'],
  };
  for (const [map, at] of share('maps', 2)(Object.entries(views))) {
    await p.send('DevMap', map);
    const r = await p.until(`${map} loads`, (x) => x.map === map);
    await wait(1500);
    if (r.map === map) check(`${map} loads`, true, `fps ${r.fps}`);
    for (let i = 0; i < at.length; i++) { if (at[i]) { await p.send('DevTeleport', at[i]); await wait(1000); } else if (i) continue; await p.shot(`map-${map}-${i}`); }
    const e = await p.report();
    check(`${map}: standing on the ground`, Math.abs(e.head[1]) < 30 && e.map === map, String(e.head));
  }
});

await part('modes', async () => {
  const p = await getPc();
  const list = ['BotIsMonster,school', 'BeTheMonster,mall', 'Infection,treehouse', 'HideAndSeek,moonbase', 'KingOfTheHill,rooftops', 'DontSplash,treehouse', 'DontSplash,pirateship', 'DontSplash,rooftops', 'PvP,mineshaft', 'PvE,pirateship', 'ChessBattle,chessboard', 'RussianRoulette,saloon', 'Story'];
  for (const m of share('modes', 3)(list)) {
    if (m === 'Story') await p.send('DevStory', 1); else await p.send('DevMode', m);
    const [mode, map] = m.split(',');
    let r = await p.until(`${m} starts`, (x) => (x.phase === 'Countdown' || x.phase === 'Playing') && x.mode >= 0 && (!map || x.map === map));
    if (mode === 'ChessBattle') { await wait(1500); await p.shot('mode-ChessBattle-pick'); }
    await p.send('DevSkip');
    r = await p.until(`${m} plays`, (x) => x.phase === 'Playing' || x.phase === 'Over');
    await wait(5000);
    r = await p.report();
    check(`${m} runs`, r.phase === 'Playing' || r.phase === 'Over', `${r.phase}, ${r.actors} actors, ${r.things} things, fps ${r.fps}, dead ${r.dead}`);
    await p.shot(`mode-${mode}-${map || ''}`);
    if (mode === 'PvP' || mode === 'Infection' || mode === 'RussianRoulette') { await wait(14000); await p.shot(`mode-${mode}-later`); }
  }
  await p.send('DevHub');
  await p.until('back to the hub', (x) => x.map === 'hub');
});
if (pc) { await pc.page.context().close(); pc = null; }

await part('phone', async () => {
  const ctx = await browser.newContext({ ...devices['Pixel 7 landscape'] });
  const p = new Player(await ctx.newPage(), 'phone');
  p.shotMenu = true;
  await p.open('phone');
  const cdp = await ctx.newCDPSession(p.page);
  const touch = (type, pts) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: pts.map(([x, y, id]) => ({ x, y, id })) });
  await p.send('DevTeleport', '-3,0,-9,0'); await wait(1000);
  const a = await p.report();
  const s = await p.page.locator('#stick').boundingBox(), cx = s.x + s.width / 2, cy = s.y + s.height / 2;
  await touch('touchStart', [[cx, cy, 1]]); await touch('touchMove', [[cx, cy - 55, 1]]); await wait(2500);
  await p.shot('walking');
  await touch('touchEnd', []);
  const b = await p.report();
  check('the thumb stick walks', b.head[2] - a.head[2] > 1.5, `${a.head} -> ${b.head}`);
  await touch('touchStart', [[500, 200, 2]]);
  for (let i = 1; i <= 8; i++) await touch('touchMove', [[500 + i * 20, 200, 2]]);
  await touch('touchEnd', []); await wait(700);
  const c = await p.report();
  check('dragging looks around', dist(b.aim, c.aim) > 0.3, `${b.aim} -> ${c.aim}`);
  const j = await p.page.locator('.jump').boundingBox();
  await touch('touchStart', [[j.x + 30, j.y + 30, 3]]); await wait(250);
  let top = -9;
  for (let i = 0; i < 40 && top - c.head[1] < 0.2; i++) { top = Math.max(top, (await p.report()).head[1]); await wait(100); } // slow machine: give it a few frames
  await touch('touchEnd', []);
  check('JUMP jumps', top - c.head[1] > 0.15, `${c.head[1]} -> ${top}`);
  await ctx.close();
});

await part('vr', async () => {
  const ctx = await browser.newContext({ viewport: { width: 1000, height: 500 } });
  await ctx.addInitScript({ path: [path.join(iwerDir, 'build/iwer.js'), path.join(iwerDir, 'build/iwer.min.js')].find(fs.existsSync) });
  await ctx.addInitScript(() => {
    const d = new IWER.XRDevice(IWER.metaQuest3);
    d.installRuntime({ forceInstall: true });
    d.stereoEnabled = true;
    window.xr = d;
    window.hand = (which, x, y, z, q) => { const c = d.controllers[which]; c.position.set(x, y, z); if (q) c.quaternion.set(q[0], q[1], q[2], q[3]); };
    d.position.set(0, 1.5, 0);
    hand('left', -0.22, 1.1, -0.35, [0, 0, 0, 1]);
    hand('right', 0.22, 1.1, -0.35, [0, 0, 0, 1]);
  });
  const p = new Player(await ctx.newPage(), 'vr');
  p.shotMenu = true;
  await p.open('vr');
  const r = await p.until('VR starts', (x) => x.vr, 30000);
  if (!check('PLAY IN VR starts VR', r.vr)) return;
  await wait(1500);
  let a = await p.report();
  console.log('      hands straight ahead:', JSON.stringify(a));
  // World space: the headset looks along +Z in the hub, right is +X.
  const rel = (r2, k) => r2[k].map((v, i) => +(v - r2.head[i]).toFixed(3));
  check('left hand is on the left, right on the right', rel(a, 'left')[0] < -0.12 && rel(a, 'right')[0] > 0.12, `${rel(a, 'left')} ${rel(a, 'right')}`);
  check('hands are where the controllers are', Math.abs(rel(a, 'right')[1] + 0.4) < 0.14 && Math.abs(rel(a, 'right')[2] - 0.35) < 0.14, `${rel(a, 'right')}`);
  check('fingers point forward', a.rightFingers[2] > 0.5 && a.leftFingers[2] > 0.5, `${a.leftFingers} ${a.rightFingers}`);
  check('backs of the hands face outward/up', a.leftBack[0] < 0.2 && a.rightBack[0] > -0.2, `${a.leftBack} ${a.rightBack}`);
  await p.shot('hands');
  await p.page.evaluate(() => { hand('left', -0.22, 1.35, -0.4, [0, 0, 0, 1]); hand('right', 0.22, 1.35, -0.4, [0, 0, 0, 1]); });
  await wait(900);
  const b = await p.report();
  check('hands follow 1:1', Math.abs((rel(b, 'right')[1] - rel(a, 'right')[1]) - 0.25) < 0.04, `${rel(a, 'right')} -> ${rel(b, 'right')}`);
  await p.shot('hands-up');
  await p.page.evaluate(() => { xr.controllers.right.updateButtonValue('squeeze', 1); xr.controllers.right.updateButtonValue('trigger', 1); });
  await wait(700); await p.shot('fist');
  await p.page.evaluate(() => { xr.controllers.right.updateButtonValue('squeeze', 0); xr.controllers.right.updateButtonValue('trigger', 0); });
  // Grab your own left arm with the right hand.
  await p.send('DevSelfRip', 1);
  await p.page.evaluate(() => { hand('left', -0.05, 1.25, -0.4, [0, 0, 0, 1]); hand('right', -0.02, 1.25, -0.36, [0, 0, 0, 1]); });
  await wait(600);
  await p.page.evaluate(() => xr.controllers.right.updateButtonValue('squeeze', 1));
  const ripped = await p.until('squeezing your other arm rips it off', (x) => x.arms === 1, 8000);
  check('squeezing your other arm rips it off', ripped.arms === 1);
  await wait(500); await p.shot('own-arm');
  await p.page.evaluate(() => xr.controllers.right.updateButtonValue('squeeze', 0));
  await p.send('DevSelfRip', 0);
  await p.until('the arm grows back', (x) => x.arms === 2, 45000);
  // Gorilla walk: both hands down in front, pull back, lift, reach forward. A monkey has no legs, so with the headset at 1.5 the
  // ground is at about 1.18. Slowly: this machine only draws a few frames a second.
  await p.page.evaluate(() => { hand('left', -0.25, 1.25, -0.45, [0, 0, 0, 1]); hand('right', 0.25, 1.25, -0.45, [0, 0, 0, 1]); });
  await wait(1500);
  const s = await p.report();
  await p.page.evaluate(async () => {
    const at = async (y, z) => { hand('left', -0.25, y, z); hand('right', 0.25, y, z); await new Promise((ok) => setTimeout(ok, 420)); };
    for (let k = 0; k < 4; k++) {
      await at(1.1, -0.45); await at(0.98, -0.45);
      for (let i = 1; i <= 4; i++) await at(0.98, -0.45 + i * 0.13);
      await at(1.4, 0.07); await at(1.4, -0.2); await at(1.4, -0.45);
    }
  });
  await wait(600);
  const e = await p.report();
  check('pushing the ground moves you forward', e.head[2] - s.head[2] > 0.5, `${s.head} -> ${e.head}`);
  await p.shot('walked');
  await p.send('DevMode', 'PvP,town'); await p.until('PvP in VR', (x) => x.mode >= 0); await p.send('DevSkip'); await wait(3000);
  await p.page.evaluate(() => { hand('right', 0.2, 1.3, -0.45, [0, 0, 0, 1]); });
  await wait(700); await p.shot('gun');
  await ctx.close();
});

// Two players with nothing in common but the internet: separate browser profiles, meeting through a matchmaker.
const twoPlayers = async (code, matchmaker) => {
  const made = [];
  for (const tag of ['host', 'guest']) {
    const ctx = await browser.newContext({ viewport: { width: 640, height: 360 } });
    if (matchmaker) await ctx.addInitScript((m) => { window.boscisMatchmaker = m; }, matchmaker);
    else await ctx.addInitScript(() => { // write down what's said to the real one
      const Real = window.WebSocket, say = (d, t) => { if (!/HEARTBEAT/.test(t)) console.log('[Boscis] matchmaker ' + d + ' ' + String(t).replace(/\\[rn]/g, ' ').slice(0, 230)); };
      window.WebSocket = class extends Real {
        constructor(u) { super(u); say('dial', new URL(u).searchParams.get('id')); this.addEventListener('message', (e) => say('<-', e.data)); this.addEventListener('close', (e) => say('closed', e.code)); }
        send(t) { say('->', t); super.send(t); }
      };
    });
    made.push(await pcPage(tag, ctx));
  }
  const [a, b] = made;
  await Promise.all([a.open('pc'), b.open('pc')]);
  await a.send('DevJoin', code); await a.until('host makes the room', (x) => x.room === code && x.host);
  await b.send('DevJoin', code); const r = await b.until('guest joins', (x) => x.room === code && x.players === 2 && !x.host, 60000);
  check('two players in one room', r.players === 2, JSON.stringify(r));
  await a.until('host sees the guest', (x) => x.players === 2 && x.host);
  return [a, b, async () => { for (const p of made) await p.page.context().close(); }];
};

await part('online', async () => {
  const { PeerServer } = await import('peer');
  const port = 20000 + Math.floor(Math.random() * 20000);
  PeerServer({ port, host: '127.0.0.1' });
  for (let i = 0; i < 50; i++) { try { await fetch(`http://127.0.0.1:${port}/`); break; } catch { await wait(100); } }
  const [a, b, done] = await twoPlayers('APES', `ws://127.0.0.1:${port}/peerjs`);
  await a.send('DevTeleport', '0,0,-3,180'); await b.send('DevTeleport', '0,0,-6,0'); await wait(2500);
  await a.shot('sees-guest'); await b.shot('sees-host');
  await a.send('DevMode', 'Infection,school');
  let r = await b.until('guest follows into the game', (x) => x.map === 'school' && x.mode >= 0 && x.actors > 1);
  check('guest is in the same round', r.map === 'school', JSON.stringify(r));
  await a.send('DevSkip'); await wait(6000); await b.shot('playing');
  await a.page.close();
  r = await b.until('guest becomes host when the host leaves', (x) => x.host && x.room === 'APES' && /the host/.test(x.status), 60000);
  check('room survives the host leaving', r.host, JSON.stringify(r));
  await b.send('DevPublic');
  r = await b.until('public room', (x) => x.host && x.room !== 'APES' && /public/.test(x.status));
  check('the public button finds a room', /public/.test(r.status), r.status);
  await done();
});

// The same through the real matchmaker on the internet. Not needed for publishing: somebody else runs that server.
// TEMPORARY: where does the body go in VR, step by step?
await part('trace', async () => {
  for (const [w, h] of [[1000, 500], [320, 160]]) {
    const ctx = await browser.newContext({ viewport: { width: w, height: h } });
    await ctx.addInitScript({ path: [path.join(iwerDir, 'build/iwer.js'), path.join(iwerDir, 'build/iwer.min.js')].find(fs.existsSync) });
    await ctx.addInitScript(() => {
      const d = new IWER.XRDevice(IWER.metaQuest3);
      d.installRuntime({ forceInstall: true }); d.stereoEnabled = true; window.xr = d;
      window.both = (y, z) => { for (const [n, x] of [['left', -0.25], ['right', 0.25]]) { d.controllers[n].position.set(x, y, z); d.controllers[n].quaternion.set(0, 0, 0, 1); } };
      d.position.set(0, 1.5, 0); both(1.6, -0.4);
    });
    const p = new Player(await ctx.newPage(), 'vr' + w);
    await p.open('vr');
    const say = async (what, n = 1) => { for (let i = 0; i < n; i++) { const r = await p.report(); console.log(`TRACE ${w} ${what} head ${r.head} left ${r.left} right ${r.right} fps ${r.fps}`); if (n > 1) await wait(120); } };
    await p.until('VR starts', (x) => x.vr, 30000);
    await say('hands high', 14);
    const go = async (y, z, what) => { await p.page.evaluate(([y, z]) => both(y, z), [y, z]); await wait(500); await say(`${what} hand ${y},${z}`); };
    await go(1.2, -0.45, 'lower'); await go(1.0, -0.45, 'lower'); await go(0.9, -0.45, 'lower'); await go(0.8, -0.45, 'lower');
    for (let i = 1; i <= 5; i++) await go(0.8, -0.45 + i * 0.1, 'pull');
    await go(1.5, 0.05, 'lift'); await go(1.6, -0.4, 'forward');
    await say('rest', 5);
    await ctx.close();
  }
});

await part('live', async () => {
  const [, , done] = await twoPlayers('T' + Math.random().toString(36).slice(2, 9).toUpperCase());
  await done();
});

await browser.close();
server.close();
console.log(`\n${failures.length} failed checks, ${problems.size} different errors in the game's log`);
for (const f of failures) console.log('  FAILED: ' + f);
for (const [k, n] of problems) console.log(`  ERROR x${n}: ${k.split('\n').slice(0, 6).join(' | ')}`);
process.exit(failures.length || problems.size ? 1 : 0);
