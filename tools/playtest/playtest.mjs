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
  for (const [n, at] of [['modes', '-4.5,0,11.5,0'], ['play', '3,0,10.5,0'], ['quests', '-11,0,10.5,270'], ['settings', '-11.5,0,-10,270'], ['computer', '-12.2,0,2,270'], ['monkey', '0,0,-7,180'],
    ['overview', '-14,0,-12,50'], ['tanks', '0,0,-11,205'], ['shop-front', '6,0,-5,90'], ['shop', '17.5,0,-5,90'], ['shop-hats', '25,0,-3,90'], ['shop-masks', '25.4,0,-10.2,90'], ['shop-tools', '24.6,0,-2.6,0'], ['shop-monsters', '22.5,0,-9.2,180'], ['admin-door', '11.5,0,12,90'], ['admin', '17.4,0,10.5,90']]) {
    await p.send('DevTeleport', at); await wait(1200); await p.shot('hub-' + n);
  }
  await p.send('DevTeleport', '0,0,-4,0'); await wait(800);
  const a = await p.report();
  await p.page.keyboard.down('KeyW'); await wait(2500); await p.page.keyboard.up('KeyW');
  const b = await p.report();
  check('W walks forward', b.head[2] - a.head[2] > 1.5, `${a.head} -> ${b.head}`);
  await p.page.keyboard.press('KeyH'); await wait(500);
  // Shopping: buy the second hat off its shelf with the mouse, then buy a level at the desk.
  const click = async (x, y, z, at) => {
    await p.send('DevTeleport', at); await wait(700);
    const h = (await p.report()).head;
    await p.send('DevLook', Math.atan2(h[1] - y, Math.hypot(x - h[0], z - h[2])) * 180 / Math.PI); await wait(600);
    await p.page.keyboard.press('KeyE'); await wait(900);
    return p.report();
  };
  await p.send('DevCoins', 1000); await wait(400);
  const rich = await p.report();
  let q = await click(28.7, 1.15, -2.64 + 3 * 0.98, `26.4,0,${-2.64 + 3 * 0.98},90`);
  check('you can buy a hat in the shop', q.bananas === rich.bananas - 40, `${rich.bananas} -> ${q.bananas}`);
  await p.shot('bought');
  const poor = q;
  q = await click(21.7, 1.6, -5, '19.6,0,-5,90');
  check('you can buy a level', q.level === poor.level + 1 && q.bananas < poor.bananas, `level ${poor.level} -> ${q.level}, coins ${poor.bananas} -> ${q.bananas}`);
  await p.shot('level');
  q = await click(25.7, 1.95 + 1.08, 11.3, '22.4,0,11.3,90');
  check('the admin room unlocks everything', q.level === 50, `level ${q.level}`);
  await p.shot('unlocked');
  // Pulling somebody apart, with F like a player would.
  for (const [part, side, y] of [['RightArm', -0.2, 0.36], ['Nose', 0, 0.62], ['Head', 0, 0.84], ['Half', 0, 0.2]]) {
    await p.send('DevTeleport', '10,0,-9,0'); await wait(300);
    await p.send('DevBot', '10,0,-7.9,180'); await wait(900);
    const h = (await p.report()).head;
    await p.send('DevTeleport', `10,0,-9,${Math.atan2(side, 1.1) * 180 / Math.PI}`);
    await p.send('DevLook', Math.atan2(h[1] - y, 1.05) * 180 / Math.PI); await wait(700);
    await p.shot('rip-' + part + '-before');
    await p.page.keyboard.down('KeyF'); await wait(2200); await p.page.keyboard.up('KeyF');
    const after = await p.report();
    check(`F rips off what you point at (${part})`, after.bot.split(' ').includes(part), `${after.bot} (monkey at ${after.botAt})`);
    check(`it's in your hand (${part})`, after.holding, String(after.holding));
    await p.shot('rip-' + part);
    await p.page.keyboard.press('KeyF'); await wait(900); // throw it
    check(`F throws it (${part})`, !(await p.report()).holding);
    await p.send('DevTeleport', '0,0,9,0'); await wait(400);
  }
});

await part('sandbox', async () => {
  const p = await getPc();
  await p.send('DevMode', 'Sandbox,town'); // it has no rounds, so it gets its own part
  await p.until('sandbox starts', (x) => x.map === 'town' && x.mode >= 0);
  await wait(1500);
  for (const [i, n] of [[0, 'things'], [1, 'alive'], [2, 'tools'], [3, 'guns'], [4, 'become']]) { await p.send('DevMenu', i); await wait(900); await p.shot(n + '-menu'); }
  await p.page.keyboard.press('Tab'); await wait(500); await p.shot('spawn-gun');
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
  r = await p.until('X rips your left hand off', (x) => x.gone === 'LeftHand', 8000);
  check('X rips your left hand off', r.gone === 'LeftHand', r.gone);
  await wait(900); await p.shot('own-hand');
  check('your own hand is in your other hand', (await p.report()).holding);
  for (let i = 0; i < 3; i++) { await wait(900); await p.page.keyboard.press('KeyX'); }
  r = await p.until('X again and again: both arms gone', (x) => x.arms === 0, 8000);
  check('X again and again: both arms gone', r.arms === 0, r.gone);
  await wait(600); await p.shot('no-arms');
  // Drive the nearest parked car.
  r = await p.until('both arms are back', (x) => x.arms === 2, 60000);
  check('there are cars', r.cars.length > 0, `${r.cars.length}`);
  if (r.cars.length) {
    const c = r.cars[0];
    for (let i = 0; i < 4 && !r.driving; i++) {
      const [dx, dz] = [[2.2, 0], [-2.2, 0], [0, 3.2], [0, -3.2]][i];
      await p.send('DevTeleport', `${c[0] + dx},${Math.max(0, c[1])},${c[2] + dz},${Math.atan2(-dx, -dz) * 180 / Math.PI}`); await p.send('DevLook', 14); await wait(900);
      await p.page.keyboard.press('KeyF'); await wait(900);
      r = await p.report();
    }
    check('F gets you in the car', r.driving, JSON.stringify(r.cars[0]) + ` ${r.head}`);
    await p.shot('in-the-car');
    const start = r;
    await p.page.keyboard.down('KeyW'); await wait(1800); await p.page.keyboard.down('KeyD'); await wait(1500);
    await p.shot('driving');
    await p.page.keyboard.up('KeyD'); await p.page.keyboard.up('KeyW');
    r = await p.report();
    check('W drives', dist(r.head, start.head) > 2, `${start.head} -> ${r.head}`);
    await p.page.keyboard.press('KeyF'); await wait(1200);
    r = await p.report();
    check('F gets you out again', !r.driving && r.head[1] > 0.2, `${r.head}`);
    await p.shot('got-out');
  }
  check('sandbox has four slots', r.slots.split('|').length === 4, r.slots);
  await p.send('DevHub'); await p.until('back to the hub', (x) => x.map === 'hub');
  await p.send('DevTeleport', '-11.5,0,-10,270'); await wait(1200); await p.shot('settings-on');
  await p.send('DevSelfRip', 0);
});

// The whole mining job, with mouse and keyboard: take the pickaxe, break a rock, bag the chunks, empty the bag, push, get paid.
await part('mine', async () => {
  const p = await getPc();
  await p.page.mouse.move(400, 225);
  for (const [n, at] of [['entrance', '0,0,-15.5,180'], ['tunnel', '0,0,-21,180'], ['hall', '2,0,-34,200'], ['hall-back', '-5,0,-46.5,25'], ['grotto', '10.6,0,-57.4,180'], ['balcony', '11.6,3.4,-31.8,231'], ['gold', '-1.6,0,-62.4,195'], ['rails', '-6.4,0,-42.6,205'], ['crawl', '6.4,0,-64.5,265']]) {
    await p.send('DevTeleport', at); await wait(1200); await p.shot('cave-' + n);
    const h = (await p.report()).head;
    check(`the cave is solid (${n})`, Math.abs(h[1] - (+at.split(',')[1])) < 1.7 && h[1] > 0.2, `${h}`);
  }
  await p.send('DevTeleport', '-0.7,0,-21.9,270'); await p.send('DevLook', 14); await wait(900);
  await p.shot('rack');
  await p.page.keyboard.press('KeyF'); await wait(900);
  let r = await p.report();
  const before = r;
  check('the rack gives you a pickaxe and a bag', r.tool === 'Pickaxe' && r.bag.startsWith('0/'), `${r.tool} ${r.bag}`);
  await p.send('DevTeleport', '5.2,0,-34.4,180'); await p.send('DevLook', 20); await wait(900);
  await p.shot('pickaxe');
  await p.page.keyboard.down('KeyE');
  r = await p.until('the rock breaks', (x) => x.chunks.length > 0, 40000);
  await p.page.keyboard.up('KeyE');
  check('the rock breaks into chunks', r.chunks.length >= 2, `${r.chunks.length} chunks`);
  await wait(3500); await p.shot('chunks');
  for (let i = 0; i < 8 && r.chunks.length; i++) { // stand next to a chunk, look at it, grab it
    const c = r.chunks[0];
    await p.send('DevTeleport', `${c[0]},0,${c[2] + 1.1},180`); await wait(500);
    r = await p.report();
    if (!r.chunks.length) break;
    const c2 = r.chunks[0];
    await p.send('DevLook', Math.atan2(r.head[1] - c2[1], r.head[2] - c2[2]) * 180 / Math.PI); await wait(700);
    await p.page.keyboard.press('KeyF'); await wait(900);
    r = await p.report();
  }
  check('the chunks go in your bag', +r.bag.split('/')[0] >= 2, r.bag);
  await p.shot('bag');
  await p.send('DevTeleport', '-3.2,0,-37,250'); await p.send('DevLook', 12);
  r = await p.until('the bag empties itself into the cart', (x) => x.bag.startsWith('0/'), 15000);
  check('the bag empties itself into the cart', r.bag.startsWith('0/'), r.bag);
  await wait(900); await p.shot('at-the-cart');
  await p.page.keyboard.press('KeyE'); await wait(2500);
  await p.shot('cart-rolls');
  r = await p.until('the cart pays coins', (x) => x.bananas > before.bananas, 90000);
  check('the cart pays coins', r.bananas > before.bananas, `${before.bananas} -> ${r.bananas}`);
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
  // Three fingers, three buttons.
  for (const [button, finger] of [['trigger', 0], ['squeeze', 1], ['a-button', 2]]) {
    await p.page.evaluate((b) => xr.controllers.right.updateButtonValue(b, 1), button); await wait(700);
    const f = (await p.report()).fingers[1];
    check(`${button} closes one finger`, f.every((v, i) => (v > 0.5) === (i === finger)), JSON.stringify(f));
    await p.shot('finger-' + button);
    await p.page.evaluate((b) => xr.controllers.right.updateButtonValue(b, 0), button); await wait(300);
  }
  // Grab your own left arm with the right hand, and pull.
  await p.send('DevSelfRip', 1);
  await p.page.evaluate(() => { hand('left', -0.05, 1.25, -0.4, [0, 0, 0, 1]); hand('right', -0.02, 1.25, -0.36, [0, 0, 0, 1]); });
  await wait(600);
  await p.page.evaluate(() => xr.controllers.right.updateButtonValue('squeeze', 1)); await wait(700);
  check('holding it is not enough', !(await p.report()).gone, (await p.report()).gone);
  for (let i = 1; i <= 6; i++) { await p.page.evaluate((k) => hand('right', -0.02 + k * 0.1, 1.25, -0.36 + k * 0.02, [0, 0, 0, 1]), i); await wait(150); }
  const ripped = await p.until('pulling rips your own arm or hand off', (x) => x.gone !== '', 8000);
  check('pulling rips your own arm or hand off', ripped.gone !== '', ripped.gone);
  await wait(500); await p.shot('own-arm');
  check('and you hold it', (await p.report()).holding);
  await p.page.evaluate(() => xr.controllers.right.updateButtonValue('squeeze', 0));
  await p.send('DevSelfRip', 0);
  await p.until('it grows back', (x) => x.gone === '', 60000);
  // Hands in the air: you sit on your belly, eyes 60 cm up. This slow machine is also the test for falling through the floor.
  const pose = (y, z) => p.page.evaluate(([y, z]) => { hand('left', -0.25, y, z, [0, 0, 0, 1]); hand('right', 0.25, y, z, [0, 0, 0, 1]); }, [y, z]);
  await pose(1.4, -0.4); await wait(2500);
  const s = await p.report();
  check('the floor holds you up', Math.abs(s.head[1] - 0.6) < 0.06, `${s.head}`);
  // Gorilla walk: hands down in front, pull back, lift, reach forward. With the headset at 1.5 the ground is at 0.9.
  let low = 9;
  for (let k = 0; k < 4; k++) {
    for (const [y, z] of [[0.95, -0.45], [0.85, -0.45], [0.85, -0.32], [0.85, -0.19], [0.85, -0.06], [0.85, 0.07], [1.25, 0.07], [1.25, -0.45]]) { await pose(y, z); await wait(420); }
    low = Math.min(low, (await p.report()).head[1]);
  }
  await wait(600);
  const e = await p.report();
  check('walking never pulls you into the floor', low > 0.54, `${low}`);
  check('pushing the ground moves you forward', e.head[2] - s.head[2] > 1.2, `${s.head} -> ${e.head}`);
  await p.shot('walked');
  await p.send('DevMode', 'PvP,town'); await p.until('PvP in VR', (x) => x.mode >= 0); await p.send('DevSkip'); await wait(3000);
  await p.page.evaluate(() => { hand('right', 0.2, 1.3, -0.45, [0, 0, 0, 1]); });
  await wait(700); await p.shot('gun');
  const armed = await p.report();
  check('PvP gives you two guns', armed.slots.split('|').length === 2 && !armed.slots.includes('-'), armed.slots);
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
  let [a, b] = made;
  await Promise.all([a.open('pc'), b.open('pc')]);
  await a.send('DevJoin', code); await a.until('the first one is in the room', (x) => x.room === code);
  await b.send('DevJoin', code);
  let rb = await b.until('the second one meets the first', (x) => x.room === code && x.players === 2, 60000);
  let ra = await a.until('the first one meets the second', (x) => x.room === code && x.players === 2);
  check('two players in one room', ra.players === 2 && rb.players === 2, `${ra.room} ${ra.players} / ${rb.room} ${rb.players}`);
  check('exactly one of them is the host', ra.host !== rb.host, `${ra.host} ${rb.host}`);
  if (rb.host) [a, b] = [b, a]; // whoever reached the matchmaker first made the room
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
