// Plays the browser build like a person would: PC, phone, a pretend Quest 3 (vr) and Quest 2 (vr:quest2), and two players in one room.
//   node tools/playtest/playtest.mjs <folder with the built site> [pc,sandbox,mine,monsters,maps,modes,phone,vr,vrplay,vrbeasts,vrroulette,vrpeople,vrguns,shop,life,online,live, or a share like maps:0]
// Pictures land in tools/.out/playtest. With PRINT_SHOTS=1 they're also printed into the log as text (IMG lines), so they
// can be looked at from places that can only read the log: see tools/playtest/shots.py.
import { chromium } from 'playwright';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';

const root = path.resolve(process.argv[2] || 'site');
const parts = (process.argv[3] || 'pc,sandbox,mine,monsters,maps,modes,phone,vr,vrplay,vrbeasts,vrroulette,vrleap,vrpeople,vrguns,vrfilm,online').split(',');
// "maps:1" is every map of the second share, so several machines can split the work.
const share = (name, of) => { const p = parts.find((x) => x.startsWith(name + ':')); return (list) => p ? list.filter((_, i) => i % of === +p.split(':')[1]) : list; };
const out = path.resolve('tools/.out/playtest');
fs.mkdirSync(out, { recursive: true });
const iwerDir = path.dirname(createRequire(import.meta.url).resolve('iwer/package.json'));

const types = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.wasm': 'application/wasm', '.json': 'application/json' };
const server = http.createServer((q, r) => {
  let f = path.join(root, decodeURIComponent(q.url.split('?')[0]));
  if (f.endsWith('/')) f += 'index.html';
  // What's on the TV in the lab comes from outside: here it's made up.
  if (q.url.startsWith('/tv/feed.json')) {
    r.writeHead(200, { 'Content-Type': 'application/json' });
    return r.end(JSON.stringify({ userInfo: { nickname: 'Test', signature: 'Only a test', avatarThumbUrl: 'tv/town.jpg' }, videoList: ['town', 'mall', 'school', 'moonbase', 'saloon', 'pirateship', 'egypt'].map((m, i) => ({ id: '' + i, desc: 'Video ' + i + ' #test @nobody', coverUrl: `tv/${m}.jpg`, playAddr: '', width: 576, height: i % 2 ? 576 : 1024 })) }));
  }
  if (/^\/tv\/\w+\.jpg/.test(q.url)) f = path.join('Assets/Boscis/Resources/Previews', path.basename(f));
  else if (!f.startsWith(root)) { r.writeHead(404); return r.end(); }
  if (!fs.existsSync(f)) { r.writeHead(404); return r.end(); }
  r.writeHead(200, { 'Content-Type': types[path.extname(f)] || 'application/octet-stream' });
  fs.createReadStream(f).pipe(r);
});
await new Promise((ok) => server.listen(0, '127.0.0.1', ok));
const url = `http://127.0.0.1:${server.address().port}/`;

const failures = [], problems = new Map();
const check = (name, ok, extra = '') => { console.log(`${ok ? 'PASS' : 'FAIL'}  ${name}  ${extra}`); if (!ok) failures.push(name); return ok; };
const wait = (ms) => new Promise((ok) => setTimeout(ok, ms));
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

const browser = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--disable-background-timer-throttling', '--disable-renderer-backgrounding', '--disable-backgrounding-occluded-windows', '--autoplay-policy=no-user-gesture-required', '--disable-features=WebRtcHideLocalIpsWithMdns'] });

class Player {
  constructor(page, tag) {
    this.page = page; this.tag = tag; this.reports = []; this.n = 0;
    page.on('console', (m) => {
      const t = m.text();
      const part = /\[Boscis-part\] (\d+) (\d+) (.*)/.exec(t); // a long report comes in pieces
      if (part) { if (part[1] === '0') this.half = ''; this.half += part[3]; if (+part[1] === part[2] - 1) { try { this.reports.push(JSON.parse(this.half)); } catch (e) { console.log('bad report', e.message); } } return; }
      const at = t.indexOf('[Boscis-report] ');
      if (at >= 0) { try { this.reports.push(JSON.parse(t.slice(at + 16).split('\n')[0])); } catch (e) { console.log('bad report', t.slice(0, 300)); } return; }
      if (t.startsWith('[Boscis]')) console.log(`      ${tag}: ${t.split('\n')[0]}`);
      if (m.type() === 'error' || /Exception|NullReference|\[Boscis\].*(missing|failed|no material|no model|CUTOFF)/i.test(t)) this.problem(t);
    });
    page.on('pageerror', (e) => this.problem('page error: ' + e.message));
  }
  problem(t) {
    if (/favicon|AudioContext|GL Driver Message|GPU stall|pointer ?lock/i.test(t)) return;
    const k = t.slice(0, 1800);
    if (!problems.has(k)) console.log(`ERROR ${this.tag}: ${k}`);
    problems.set(k, (problems.get(k) || 0) + 1);
  }
  send(method, arg = '') { if (/^Dev(Mode|Map|Way|General|Tale|Hub|Skip)$/.test(method)) this.travels = true; return this.page.evaluate(([m, a]) => window.unityInstance.SendMessage('Boscis', m, a), [method, String(arg)]); }
  async report() {
    const tag = `r${++this.n}`;
    await this.send('DevReport', tag);
    for (let i = 0; i < 200; i++) { const r = this.reports.find((x) => x.tag === tag); if (r) return r; await wait(50); }
    throw new Error(this.tag + ': no report');
  }
  /** Wait this long, and at least until the game has really drawn a few frames: the test computer is slow. */
  async rest(ms, frames = 4) {
    const from = (await this.report()).frame;
    await wait(ms);
    for (let i = 0; i < 100 && (await this.report()).frame < from + frames; i++) await wait(60);
  }
  async key(k) { await this.page.keyboard.down(k); await this.rest(0, 2); await this.page.keyboard.up(k); await this.rest(0, 1); }
  async until(what, test, ms = 40000) {
    const end = Date.now() + ms;
    let r;
    do { r = await this.report(); if (test(r)) { return r; } await wait(400); } while (Date.now() < end);
    check(what, false, JSON.stringify(r));
    return r;
  }
  /** The same for things that take a while: nothing's drawn meanwhile, or this slow machine gets through five seconds of the game in a minute. */
  async wait(what, test, ms = 90000) {
    await this.send('DevBlind', 1);
    try { return await this.until(what, test, ms); } finally { await this.send('DevBlind', 0); }
  }
  /** Walk up to a spot ("x,y,z"), look at the button that says this, and press it. */
  async press(text, spot) {
    const [x, y, z] = spot.split(',').map(Number);
    await this.send('DevTeleport', `${x},${y},${z},0`); await this.rest(600);
    await this.send('DevFind', text);
    let r = await this.report();
    if (!r.found) { check(`there's a button that says ${text}`, false); return r; }
    const h = r.head, f = r.found;
    await this.send('DevTeleport', `${x},${y},${z},${Math.atan2(f[0] - x, f[2] - z) * 180 / Math.PI}`);
    await this.send('DevLook', Math.atan2(h[1] - f[1], Math.hypot(f[0] - x, f[2] - z)) * 180 / Math.PI); await this.rest(600);
    await this.key('KeyE'); await this.rest(800);
    return this.report();
  }
  async open(button) {
    await this.page.goto(button === 'pc' ? url + '?test' : url); // the way in without a headset is only for this test
    await this.page.waitForFunction((b) => window.unityInstance && !document.getElementById(b).disabled, button, { timeout: 240000 });
    if (this.shotMenu) await this.shot('menu');
    // This machine is far too slow for AUTO, which would turn everything down; the pictures should show the real thing.
    await this.send('DevGraphics', button === 'vr' ? 0 : 2);
    await this.page.click('#' + button);
    await wait(1500);
  }
  async shot(name) {
    // After going into a map: wait until its portal is out of the picture.
    if (this.travels && !name.startsWith('portal')) { this.travels = false; for (let i = 0; i < 12 && (await this.report()).portal; i++) await this.rest(500); }
    const file = path.join(out, `${this.tag}-${name}.jpg`);
    // A busy machine sometimes needs minutes for one picture: once more, then on without it (the checks are what counts).
    const take = () => this.page.screenshot({ path: file, type: 'jpeg', quality: 60, scale: 'css', timeout: 120000 });
    try { await take(); } catch (e) { try { await take(); } catch (e2) { console.log(`      no picture of ${name}: ${e2.message.split('\n')[0]}`); return; } }
    if (process.env.PRINT_SHOTS) {
      const b = fs.readFileSync(file).toString('base64');
      for (let i = 0; i < b.length; i += 6000) console.log(`IMG ${this.tag}-${name} ${i / 6000} ${b.slice(i, i + 6000)}`);
    }
  }
}

/** How light a piece of the screen is, 0 to 255 (x, y, width and height from 0 to 1). */
Player.prototype.light = async function (x, y, w, h) {
  const png = (await this.page.screenshot({ type: 'png', scale: 'css', timeout: 120000 })).toString('base64');
  return this.page.evaluate(async ([png, x, y, w, h]) => {
    const im = new Image(); im.src = 'data:image/png;base64,' + png; await im.decode();
    const c = document.createElement('canvas'); c.width = Math.round(im.width * w); c.height = Math.round(im.height * h);
    const g = c.getContext('2d'); g.drawImage(im, -im.width * x, -im.height * y);
    const d = g.getImageData(0, 0, c.width, c.height).data;
    let sum = 0; for (let i = 0; i < d.length; i += 4) sum += (d[i] + d[i + 1] + d[i + 2]) / 3;
    return Math.round(sum / (d.length / 4));
  }, [png, x, y, w, h]);
};

async function part(name, run) {
  if (!parts.some((x) => x.split(':')[0] === name)) return;
  console.log(`\n==== ${name}`);
  try { await run(); } catch (e) { check(name + ' ran to the end', false, String(e && e.stack || e).slice(0, 600)); }
}

const pcPage = async (tag, ctx) => new Player(await (ctx || await browser.newContext({ viewport: { width: 800, height: 450 } })).newPage(), tag);

let pc = null;
async function getPc() { if (!pc) { pc = await pcPage('pc'); pc.shotMenu = true; await pc.open('pc'); } return pc; }

/** The hands of a pretend headset, while you look along +Z: `reach` or `put` one somewhere in the world, press its `button`s, hold them up (`rest`) or let them `hang`. */
const handsOf = (p) => {
  const button = (which, b, v) => p.page.evaluate(([w, b, v]) => xr.controllers[w].updateButtonValue(b, v), [which, b, v]);
  // `p.yaw`: which way the last teleport turned you (0 unless a part says so). Your own room doesn't turn with you.
  const reach = async (which, r, at, q = [0, 0, 0, 1]) => {
    const a = (p.yaw || 0) * Math.PI / 180, dx = at[0] - r.head[0], dz = at[2] - r.head[2];
    return p.page.evaluate(([w, x, y, z, q]) => hand(w, x, y, z, q), [which, dx * Math.cos(a) - dz * Math.sin(a), at[1] - r.head[1] + 1.5, -(dx * Math.sin(a) + dz * Math.cos(a)), q]);
  };
  /** Hand to a place in the world, whatever size your arms are now: look where it ends up and put that right. */
  const put = async (which, at, q) => {
    // On a slow day the report is from before your hand moved, and correcting that sends it anywhere: then start again, slower.
    let r = await p.report(), aim = at;
    for (let go = 0; go < 3; go++) {
      let k = [1, 1, 1], was = null, off = null; aim = at;
      for (let i = 0; i < 6; i++) {
        const frame = r.frame;
        await reach(which, r, aim, q); await p.rest(250 + go * 250);
        r = await p.report();
        for (let w = 0; w < 10 && r.frame < frame + 3; w++) { await p.rest(150); r = await p.report(); }
        const now = r[which]; off = [0, 1, 2].map((c) => at[c] - now[c]);
        if (Math.hypot(...off) < 0.02) break;
        // A monster's arms are longer than yours: how far did the hand in the game go for every centimetre of yours?
        if (was) k = k.map((s, c) => Math.abs(aim[c] - was.aim[c]) > 0.02 ? Math.min(4, Math.max(0.5, (now[c] - was.now[c]) / (aim[c] - was.aim[c]))) : s);
        was = { aim, now };
        aim = aim.map((a, c) => a + off[c] / k[c]);
      }
      if (Math.hypot(...off) < 0.12) break;
    }
    r.aim = aim; // where your own hand had to go for that
    return r;
  };
  const rest = () => p.page.evaluate(() => { hand('left', -0.3, 1.3, -0.2, [0, 0, 0, 1]); hand('right', 0.3, 1.3, -0.2, [0, 0, 0, 1]); });
  // Arms hanging down like a real person's: 75 cm under your eyes. Your belly is only 60 above the floor.
  const hang = () => p.page.evaluate(() => { hand('left', -0.25, 0.75, -0.12, [0, 0, 0, 1]); hand('right', 0.25, 0.75, -0.12, [0, 0, 0, 1]); });
  return { button, reach, put, rest, hang };
};

await part('pc', async () => {
  const p = await getPc();
  let r = await p.report();
  check('starts in the hub', r.map === 'hub' && !r.vr, JSON.stringify(r));
  await p.shot('hub');
  for (const [n, at] of [['lobby', '0,0,8.6,0'], ['rules', '7.7,0,12.6,0'], ['computer', '-7.6,0,12.4,342'], ['monkey', '0,0,-7,180'], ['lounge', '-7,0,-1,255'], ['track', '-9,0,-11,180'], ['bars', '9,0,-11.5,180'], ['mirror', '-11,0,8,270'],
    ['overview', '-14,0,-12,50'], ['lift', '14,0,-5,90'],
    ['admin-door', '11.5,0,12,90'], ['admin', '17.4,0,10.5,90'], ['vat', '22.2,0,11.4,25'], ['suit', '21.4,0,10,135'], ['first-players', '21.3,0,8.4,180']]) {
    await p.send('DevTeleport', at); await p.rest(1200); await p.shot('hub-' + n);
  }
  await p.send('DevTeleport', '0,0,-4,0'); await p.rest(800);
  const a = await p.report();
  await p.page.keyboard.down('KeyW'); await p.rest(2500); await p.page.keyboard.up('KeyW');
  const b = await p.report();
  check('W walks forward', b.head[2] - a.head[2] > 1.5, `${a.head} -> ${b.head}`);
  await p.key('KeyH'); await p.rest(500);
  // The computer: name, colour, room code.
  await p.send('DevTeleport', '-7.82,0,13.35,342'); await p.send('DevLook', 0); await p.rest(6000, 40); await p.shot('computer-screen');
  const lit = await p.light(0.42, 0.2, 0.16, 0.3);
  check("the computer's screen is on", lit > 70, `${lit} of 255`);
  const desk = '-7.75,0,13.2', old = (await p.report()).color;
  let q;
  for (const k of ['Up', 'Up', '0']) q = await p.press('key ' + k, desk); // from the room code past your name to blue; 0 is ten
  check('the computer changes your colour', q.color[0] === old[0] && q.color[1] === old[1] && q.color[2] === 10, `${old} -> ${q.color}`);
  q = await p.press('key N4', desk);
  check('the arrows on the number pad work', q.color[2] === 9, `${q.color}`);
  await p.shot('computer-colour');
  for (const k of ['Down', 'Back', 'Back', 'A', 'P', 'E', 'Enter']) q = await p.press('key ' + k, desk);
  check('the computer changes your name', /APE$/.test(q.name), q.name);
  await p.shot('computer-name');
  // The wrist menu.
  await p.send('DevTeleport', '0,0,-8,180'); await p.rest(500);
  await p.key('KeyM'); await p.rest(900);
  q = await p.report();
  check('M opens the menu on your wrist', q.wrist);
  for (const [n, page] of [['monster', 0], ['ability', 1], ['quests', 2], ['settings', 3]]) { await p.send('DevWrist', page); await p.rest(900); await p.shot('wrist-' + n); }
  await p.send('DevWrist', 0); await p.send('DevPick', 'BunBun'); await p.rest(900); await p.shot('wrist-bunbun');
  await p.key('KeyM'); await p.rest(500);
  check('M closes it again', !(await p.report()).wrist);
  await p.key('KeyT'); await p.rest(500);
  check('T switches your flashlight on', (await p.report()).torch);
  await p.key('KeyT'); await p.rest(300);
  // The secret room.
  q = await p.press('UNLOCK EVERYTHING', '22.8,0,10.7');
  check('the secret room unlocks everything', q.level === 50, `level ${q.level}`);
  await p.shot('unlocked');
  await p.press('MOD MENU ON YOUR WRIST: OFF', '22.8,0,10.7');
  await p.send('DevTeleport', '0,0,-8,180'); await p.send('DevWrist', 5); await p.rest(900); await p.shot('wrist-mods');
  await p.press('FLY: OFF', '0,0,-8');
  const low = await p.report();
  await p.key('KeyM'); await p.rest(400);
  await p.page.keyboard.down('Space'); await p.rest(1500); await p.page.keyboard.up('Space');
  q = await p.report();
  check('the FLY mod flies', q.head[1] > low.head[1] + 0.8, `${low.head[1]} -> ${q.head[1]}`);
  await p.send('DevWrist', 4); await p.rest(500); await p.send('DevMods', 0); await p.send('DevNoMods'); await p.send('DevWrist', -1);
  // Pulling somebody apart, with F like a player would.
  for (const [part, side, y] of [['RightArm', -0.26, 0.38], ['Nose', 0, 0.62], ['Head', 0, 0.84], ['Half', 0, 0.2]]) {
    await p.send('DevTeleport', '10,0,-9,0'); await p.rest(300);
    await p.send('DevBot', '10,0,-7.9,180'); await p.rest(900);
    const h = (await p.report()).head;
    await p.send('DevTeleport', `10,0,-9,${Math.atan2(side, 1.1) * 180 / Math.PI}`);
    await p.send('DevLook', Math.atan2(h[1] - y, 1.05) * 180 / Math.PI); await p.rest(700);
    await p.shot('rip-' + part + '-before');
    // Let go once it's off: whoever keeps pulling at a half pulls that apart too.
    await p.page.keyboard.down('KeyF');
    let after;
    for (let i = 0; i < 60; i++) { await p.rest(50, 1); after = await p.report(); if (after.bot.split(' ').includes(part)) break; }
    await p.page.keyboard.up('KeyF');
    check(`F rips off what you point at (${part})`, after.bot.split(' ').includes(part), `${after.bot} (monkey at ${after.botAt})`);
    for (let i = 0; i < 5 && !after.holding && after.bot.split(' ').includes(part); i++) { await p.rest(150); after = await p.report(); }
    check(`it's in your hand (${part})`, after.holding, String(after.holding));
    await p.shot('rip-' + part);
    await p.key('KeyF'); await p.rest(900); // throw it
    check(`F throws it (${part})`, !(await p.report()).holding);
    await p.send('DevTeleport', '0,0,9,0'); await p.rest(400);
  }
  // Pick a mode and a map on the big screen, no bots, START.
  // Several switches say OFF: the bots' is the one nearest to the word BOTS.
  await p.send('DevTeleport', '7.7,0,13,0'); await p.rest(600); await p.send('DevFind', 'BOTS>ON');
  const off = (await p.report()).found;
  await p.send('DevTeleport', `7.7,0,13,${Math.atan2(off[0] - 7.7, off[2] - 13) * 180 / Math.PI}`); await p.rest(700);
  { const h = (await p.report()).head; await p.send('DevLook', Math.atan2(h[1] - off[1], Math.hypot(off[0] - h[0], off[2] - h[2])) * 180 / Math.PI); await p.rest(500); }
  await p.key('KeyE'); await p.rest(900);
  let g = await p.report();
  check('the board switches bots off', (g.rules & 1) === 0, String(g.rules));
  // A shelf of covers: first the mode, then its maps; what isn't in sight comes round with the arrow.
  const roll = async (name) => {
    for (let i = 0; i < 25; i++) {
      if ((await p.report()).front.replace('\n', ' ') === name) return;
      await p.press('>', '2.6,0,12.2'); await p.rest(300);
    }
  };
  const look = async (name) => { await p.send('DevTeleport', '0,0,10.4,0'); await p.rest(900); await p.shot(name); };
  await look('covers-all');
  await p.press('SPORT', '0,0,12.2'); await p.rest(900); await look('covers-sport');
  await roll('Race'); await p.rest(900);
  await p.press('2  MAP', '0,0,12.2'); await p.rest(1200); await look('covers-race');
  g = await p.report(); check('racing only shows the race tracks', g.covers > 2 && g.covers < 9 && !['Race', 'Sumo'].includes(g.front), `${g.covers} ${g.front}`);
  await p.press('1  MODE', '0,0,12.2'); await p.rest(900);
  await p.press('FIGHTS', '0,0,12.2'); await p.rest(900);
  await roll('King of the Hill'); await p.rest(1200); await look('covers-hill');
  await p.press('2  MAP', '0,0,12.2'); await p.rest(1200);
  await roll('Abandoned Mall'); await p.rest(1200); await look('lobby-picked');
  await p.press('START', '0,0,12.4');
  for (let i = 0; i < 6; i++) { await p.shot('portal-' + i); await p.rest(120, 1); }
  g = await p.until('START starts what you picked', (x) => x.map === 'mall' && x.mode >= 0);
  // King of the Hill needs somebody to fight for it: alone, you get one bot instead of a roomful.
  await p.shot('portal-out');
  check('START starts what you picked, without bots', g.map === 'mall' && g.actors === 2, `${g.map}, ${g.actors} actors`);
  await p.send('DevHub'); await p.until('back in the lab', (x) => x.map === 'hub');
  await p.send('DevRule', '0,1');
});

await part('sandbox', async () => {
  const p = await getPc();
  await p.send('DevMode', 'Sandbox,town'); // it has no rounds, so it gets its own part
  await p.until('sandbox starts', (x) => x.map === 'town' && x.mode >= 0);
  await p.rest(1500);
  for (const [i, n] of [[0, 'things'], [1, 'rides'], [2, 'alive'], [3, 'tools'], [4, 'guns'], [5, 'become']]) { await p.send('DevMenu', i); await p.rest(900); await p.shot(n + '-menu'); }
  await p.key('Tab'); await p.rest(500); await p.shot('spawn-gun');
  await p.send('DevGun', 3); await p.rest(700);
  let r = await p.report();
  check('sandbox gives you a gun', r.tool === 'Weapon' && r.gun !== 'None', `${r.tool} ${r.gun}`);
  await p.shot('gun');
  // A sword goes right through somebody.
  await p.send('DevGun', 'Katana'); await p.rest(500);
  for (let i = 0; i < 4 && r.cuts < 2; i++) {
    await p.send('DevTeleport', '20,0,-14,0'); await p.send('DevBot', '20,0,-12.9,180'); await p.rest(900); await p.send('DevLook', 12); await p.rest(300);
    await p.key('KeyE'); await p.rest(150, 2); await p.shot('sword-' + i); await p.rest(900); r = await p.report();
  }
  check('a sword cuts through people', r.cuts > 0, `${r.cuts} ${r.bot}`);
  await p.send('DevGun', 0); await p.rest(400);
  await p.key('KeyX'); await p.rest(900);
  r = await p.report();
  check('you keep your arms while the setting is off', r.arms === 2, String(r.arms));
  await p.send('DevSelfRip', 1);
  await p.key('KeyX');
  r = await p.until('X rips your left hand off', (x) => x.gone === 'LeftHand', 8000);
  check('X rips your left hand off', r.gone === 'LeftHand', r.gone);
  await p.rest(900); await p.shot('own-hand');
  check('your own hand is in your other hand', (await p.report()).holding);
  for (let i = 0; i < 30 && (await p.report()).arms > 0; i++) { await p.key('KeyX'); await p.rest(120, 1); } // (they grow back quickly)
  r = await p.until('X again and again: both arms gone', (x) => x.arms === 0, 8000);
  check('X again and again: both arms gone', r.arms === 0, r.gone);
  await p.shot('no-arms');
  // They grow back in ten seconds: only a try in which they stayed off counts.
  let stuck, still;
  for (let i = 0; i < 4; i++) {
    for (let k = 0; k < 30 && (await p.report()).arms > 0; k++) { await p.key('KeyX'); await p.rest(120, 1); }
    stuck = await p.report();
    await p.page.keyboard.down('KeyW'); await p.rest(1000); await p.page.keyboard.up('KeyW');
    still = await p.report();
    if (still.arms === 0) break;
  }
  check("without arms you can't move", dist(stuck.head, still.head) < 0.35, `${stuck.head} -> ${still.head}`);
  // Drive the nearest parked car.
  r = await p.until('both arms are back', (x) => x.arms === 2, 60000);
  check('there are cars', r.cars.length > 0, `${r.cars.length}`);
  if (r.cars.length) {
    for (let i = 0; i < 8 && !r.driving; i++) {
      const c = r.cars[0]; // (somebody else may have driven off in it)
      const [dx, dz] = [[2.2, 0], [-2.2, 0], [0, 3.2], [0, -3.2]][i % 4];
      await p.send('DevTeleport', `${c[0] + dx},${Math.max(0, c[1])},${c[2] + dz},${Math.atan2(-dx, -dz) * 180 / Math.PI}`); await p.send('DevLook', 14); await p.rest(900);
      await p.key('KeyF'); await p.rest(900);
      r = await p.report();
    }
    check('F gets you in the car', r.driving, JSON.stringify(r.cars[0]) + ` ${r.head}`);
    await p.shot('in-the-car');
    const start = r;
    await p.page.keyboard.down('KeyW'); await p.rest(1800); await p.page.keyboard.down('KeyD'); await p.rest(1500);
    await p.shot('driving');
    await p.page.keyboard.up('KeyD'); await p.page.keyboard.up('KeyW');
    r = await p.report();
    check('W drives', dist(r.head, start.head) > 2, `${start.head} -> ${r.head}`);
    await p.key('KeyF'); await p.rest(1200);
    r = await p.report();
    check('F gets you out again', !r.driving && r.head[1] > 0.2, `${r.head}`);
    await p.shot('got-out');
  }
  // Every gun in your hand.
  await p.send('DevTeleport', '0,0,14,0'); await p.rest(700);
  for (let g = 1; g <= 7; g++) { await p.send('DevGun', g); await p.rest(700); await p.shot('hold-' + g); }
  // Every ability.
  await p.send('DevSelfRip', 0);
  for (const [n, a] of [['Jet', 4], ['Ghost', 5], ['Shockwave', 6], ['Iron', 7]]) {
    await p.send('DevTeleport', '20,-0.2,-34,0'); await p.rest(700); // an empty street: the jet explodes on the first thing it hits
    const from = await p.report();
    await p.send('DevAbility', a); await p.rest(n === 'Jet' ? 700 : 1500);
    r = await p.report();
    if (n !== 'Shockwave') check(`${n} works`, r.doing.includes(n), r.doing);
    await p.shot('ability-' + n);
    if (n === 'Jet') { await p.rest(600); r = await p.report(); check('the jet shoots you where you look', dist(r.head, from.head) > 4, `${from.head} -> ${r.head}`); }
    if (n === 'Iron') { await p.page.keyboard.down('KeyE'); await p.rest(700); r = await p.report(); await p.shot('laser'); await p.page.keyboard.up('KeyE'); check('Iron Boscis shoots a laser', r.doing.includes('Laser'), r.doing); }
  }
  check('sandbox has four slots', r.slots.split('|').length === 4, r.slots);
  await p.send('DevHub'); await p.until('back to the hub', (x) => x.map === 'hub');
});

// The whole mining job, with mouse and keyboard: take the pickaxe, break a rock, bag the chunks, empty the bag, push, get paid.
await part('mine', async () => {
  const p = await getPc();
  await p.page.mouse.move(400, 225);
  await p.send('DevSafe', 1); // Gnash has to wait: first the job
  for (const [n, at] of [['entrance', '0,0,-15.5,180'], ['tunnel', '0,0,-21,180'], ['hall', '2,0,-36,195'], ['hall-back', '-5,0,-53,20'], ['grotto', '20.6,0,-65.4,170'], ['balcony', '14,4.2,-36.4,205'], ['camp', '3,0,-66.6,150'], ['gold', '-3,0,-94.6,190'], ['rails', '-7.4,0,-44,235'], ['crawl', '12,0,-81.6,60'], ['nest', '-21.4,-3,-73.6,185'], ['dark', '3,0,-60,180']]) {
    await p.send('DevTorch', n === 'nest' || n === 'dark' || n === 'gold' ? 1 : 0);
    await p.send('DevTeleport', at); await p.rest(1500); await p.shot('cave-' + n);
    const h = (await p.report()).head;
    check(`the cave is solid (${n})`, Math.abs(h[1] - (+at.split(',')[1])) < 1.7 && h[1] > +at.split(',')[1] + 0.2, `${h}`);
  }
  await p.until('there is music for the cave', (x) => x.music === 'cave', 30000);
  await p.send('DevTorch', 0);
  await p.send('DevTeleport', '-0.7,0,-21.9,270'); await p.send('DevLook', 14); await p.rest(900);
  await p.shot('rack');
  await p.key('KeyF'); await p.rest(900);
  let r = await p.report();
  const before = r;
  check('the rack gives you a pickaxe and a bag', r.tool === 'Pickaxe' && r.bag.startsWith('0/'), `${r.tool} ${r.bag}`);
  await p.send('DevTeleport', '6.4,0,-35.7,180'); await p.send('DevLook', 20); await p.rest(900);
  await p.shot('pickaxe');
  await p.page.keyboard.down('KeyE');
  r = await p.until('the rock breaks', (x) => x.chunks.length > 0, 180000);
  await p.page.keyboard.up('KeyE');
  check('the rock breaks into chunks', r.chunks.length >= 2, `${r.chunks.length} chunks`);
  await p.rest(3500); await p.shot('chunks');
  for (let i = 0; i < 10 && r.chunks.length; i++) { // stand next to a chunk, look at it, grab it; from another side when something's in the way
    const c = r.chunks[0], side = i * 2.2;
    await p.send('DevTeleport', `${c[0] + 1.1 * Math.sin(side)},0,${c[2] + 1.1 * Math.cos(side)},180`); await p.rest(500);
    r = await p.report();
    if (!r.chunks.length) break;
    const h = r.head, [x, y, z] = r.chunks[0], far = Math.hypot(x - h[0], z - h[2]);
    if (far > 2.4) continue;
    await p.send('DevTeleport', `${h[0]},0,${h[2]},${Math.atan2(x - h[0], z - h[2]) * 180 / Math.PI}`);
    await p.send('DevLook', Math.atan2(h[1] - y, far) * 180 / Math.PI); await p.rest(700);
    await p.key('KeyF'); await p.rest(900);
    r = await p.report();
  }
  check('the chunks go in your bag', +r.bag.split('/')[0] >= 2, r.bag);
  await p.shot('bag');
  await p.send('DevTeleport', '-3.2,0,-38.5,270'); await p.send('DevLook', 12);
  r = await p.until('the bag empties itself into the cart', (x) => x.bag.startsWith('0/'), 15000);
  check('the bag empties itself into the cart', r.bag.startsWith('0/'), r.bag);
  await p.rest(900); await p.shot('at-the-cart');
  await p.key('KeyE'); await p.rest(2500);
  await p.shot('cart-rolls');
  r = await p.until('the cart pays coins', (x) => x.bananas > before.bananas, 90000);
  check('the cart pays coins', r.bananas > before.bananas, `${before.bananas} -> ${r.bananas}`);
  await p.shot('paid');
  // And now the thing that lives here. Run around next to it.
  r = await p.report();
  const gnash = (x) => x.monsters.find((m) => m[0] === 'Gnash');
  if (!check('Gnash lives in the mine', !!gnash(r), JSON.stringify(r.monsters))) return;
  const g = gnash(r)[1];
  await p.send('DevTorch', 1);
  await p.send('DevTeleport', `${g[0]},${g[1]},${g[2] + 1.8},180`); await p.send('DevLook', 4); await p.rest(700); await p.shot('gnash');
  await p.send('DevSafe', 0);
  const frights = r.frights;
  for (let i = 0; i < 30 && r.head[2] < -30; i++) {
    const at = gnash(await p.report())[1];
    if (i % 6 === 5) await p.send('DevTeleport', `${at[0]},${at[1]},${at[2] + 2},180`);
    await p.page.keyboard.down('KeyW'); await p.rest(500); await p.page.keyboard.up('KeyW');
    r = await p.report();
  }
  await p.shot('gnash-got-you');
  check('Gnash hears you, catches you and throws you out', r.head[2] > -30 && r.frights > frights, `${r.head} frights ${r.frights}`);
  await p.send('DevTorch', 0);
});

// The four deep caves (caves:0-3): down with the lift, look at everything, meet what lives there.
await part('caves', async () => {
  const p = await getPc();
  await p.page.mouse.move(400, 225);
  await p.send('DevSafe', 1);
  const at = (a) => a.map((v) => v.toFixed(2)).join(',');
  const zones = [
    { name: 'RUST', depth: 1, beast: 'Gnash', station: [-3.9, -8, -145.2], nest: [-16, -12, -181], walk: [[-16, -12, -174, 180], [-10, -8, -140, 120], [-46, -8, -146, 200], [15, -8, -158, 0], [-52, -10, -184, 210], [14, -10, -195, 30], [-29, -8, -145, 270], [-4.8, -1, -113, 187]] },
    { name: 'JUNGLE', depth: 2, beast: 'Sporeback', station: [75, -16, -184.5], nest: [124, -20, -246], walk: [[118, -20, -240, 130], [70, -16, -196, 220], [112, -16, -178, 200], [108, -18, -212, 160], [74, -19, -238, 60], [100, -20, -250, 40], [84, -16, -204, 280], [51, -16, -196, 60]] },
    { name: 'ICE', depth: 3, beast: 'Shard', station: [-4.5, -26, -274.2], nest: [34, -28, -317], walk: [[30, -28, -312, 130], [12, -26, -275, 200], [-42, -26, -276, 250], [-55, -28, -304, 200], [-20, -28, -318, 60], [-10, -26, -272, 160], [8, -28, -330, 20], [18, -26, -293, 300]] },
    { name: 'EMBER', depth: 4, beast: 'Cinder', station: [-34.5, -38, -376.4], nest: [12, -41, -419], walk: [[8, -41, -414, 130], [-8, -38, -376, 240], [20, -38, -376, 90], [-47, -38, -384, 100], [-70, -38, -386, 200], [-62, -41, -416, 200], [-30, -41, -430, 60], [-14, -38, -407, 320]] },
  ];
  for (const z of share('caves', 4)(zones)) {
    // Down with the lift: into the cabin, look at the button, press.
    await p.send('DevTeleport', '6.2,0,-42.8,67'); await p.rest(1200); await p.shot('cave-lift');
    await p.send('DevTeleport', '9.4,0.05,-41.5,67'); await p.rest(900);
    await p.send('DevFind', z.name); let r = await p.report();
    if (check(`there is a button ${z.name}`, !!r.found)) {
      const [x, y, q] = r.found, h = r.head;
      await p.send('DevTeleport', `${h[0]},${h[1] - 0.6},${h[2]},${Math.atan2(x - h[0], q - h[2]) * 180 / Math.PI}`); await p.rest(700);
      const k = (await p.report()).head;
      await p.send('DevLook', Math.atan2(k[1] - y, Math.hypot(x - k[0], q - k[2])) * 180 / Math.PI); await p.rest(500);
      await p.key('KeyE');
    }
    r = await p.until(`the lift goes to ${z.name}`, (x) => x.cave === z.depth, 240000);
    check(`you are in ${z.name}, on its floor`, Math.abs(r.head[1] - z.station[1] - 0.8) < 1.2, `${r.head}`);
    await p.send('DevLook', 0); await p.rest(4500); await p.shot('cave-' + z.name + '-door');
    r = await p.until(`${z.beast} wakes up`, (x) => x.monsters.some((m) => m[0] === z.beast && Math.abs(m[1][1] - z.nest[1]) < 3), 20000);
    check(`${z.beast} lives in ${z.name}`, r.monsters.some((m) => m[0] === z.beast && Math.abs(m[1][1] - z.nest[1]) < 3), JSON.stringify(r.monsters));
    let n = 0;
    for (const w of z.walk) {
      await p.send('DevTeleport', w.join(',')); await p.rest(1600); await p.shot(`cave-${z.name}-${n++}`);
      const h = (await p.report()).head;
      // (some of it slopes: a slow machine gives you the time to slide a few metres down)
      const slid = Math.min(12, Math.hypot(h[0] - w[0], h[2] - w[2]));
      check(`${z.name} is solid at ${w.slice(0, 3)}`, h[1] > w[1] - 1 - slid * 0.3 && h[1] < w[1] + 2.6, `${h}`);
      if (n === 3) { await p.send('DevTorch', 1); await p.rest(500); await p.shot(`cave-${z.name}-torch`); await p.send('DevTorch', 0); }
    }
    if (z.depth === 2) {
      // On a mushroom: up you go.
      await p.send('DevTeleport', '62.01,-13.2,-213.35,0'); let top = -99;
      for (let i = 0; i < 14; i++) { await p.rest(120, 1); const h = (await p.report()).head; top = Math.max(top, h[1]); if (i === 6) await p.shot('cave-bounce'); }
      check('a big mushroom throws you up', top > -11.6, `${top}`);
    }
    if (z.depth === 4) {
      await p.send('DevTeleport', '-33,-37.6,-398,0');
      r = await p.until('lava sends you back to the lift', (x) => Math.hypot(x.head[0] - z.station[0], x.head[2] - z.station[2]) < 5, 15000);
      check('lava sends you back to the lift', Math.hypot(r.head[0] - z.station[0], r.head[2] - z.station[2]) < 5, `${r.head}`);
    }
    // Next to the beast.
    const beast = (x) => (x.monsters.find((m) => m[0] === z.beast && Math.abs(m[1][1] - z.nest[1]) < 6) || [])[1];
    for (let i = 0; i < 3; i++) {
      const b = beast(await p.report()); if (!b) break;
      const a = i * 2.1; await p.send('DevTorch', i > 0 ? 1 : 0);
      await p.send('DevTeleport', at([b[0] + Math.sin(a) * 3.4, b[1] + 0.1, b[2] + Math.cos(a) * 3.4, a * 180 / Math.PI + 180])); await p.rest(450); await p.shot(`cave-${z.beast}-${i}`);
    }
    await p.send('DevTorch', 0);
    await p.send('DevSafe', 0);
    r = await p.report(); const frights = r.frights;
    for (let i = 0; i < 40 && r.frights === frights; i++) {
      const b = beast(await p.report()); if (!b) break;
      // Some are slow (Cinder), and whoever keeps walking outruns them: stop in front of it now and then.
      if (i % 6 === 0) await p.send('DevTeleport', at([b[0], b[1] + 0.1, b[2] + 1.9, 180]));
      if (i % 6 < 3) { await p.page.keyboard.down('KeyW'); await p.rest(200); await p.page.keyboard.up('KeyW'); }
      await p.rest(400);
      r = await p.report();
    }
    await p.shot(`cave-${z.beast}-got-you`);
    if (r.frights > frights) r = await p.until('back at the lift', (x) => Math.hypot(x.head[0] - z.station[0], x.head[2] - z.station[2]) < 9, 15000); // the scare comes first
    check(`${z.beast} gets you and throws you out at the lift`, r.frights > frights && Math.hypot(r.head[0] - z.station[0], r.head[2] - z.station[2]) < 9, `${r.head} frights ${r.frights}`);
    await p.send('DevSafe', 1);
    console.log(`      ${z.name}: fps ${r.fps}`);
    await p.send('DevHub'); await p.rest(1500);
  }
});

// Being every monster: how tall you are, what your arms look like. And a blackout.
await part('monsters', async () => {
  const p = await getPc();
  await p.send('DevUnlock');
  const eyes = {};
  for (const [name, n] of [['Brute', 0], ['Crawler', 1], ['Statue', 2], ['OreGolem', 5], ['BunBun', 7], ['Gnash', 9], ['Umbra', 10], ['Sporeback', 11], ['Shard', 12], ['Cinder', 13]]) {
    await p.send('DevMonster', n);
    await p.send('DevMode', 'BeTheMonster,parkinglot'); // flat: nobody starts upstairs, so eye heights can be compared
    let r = await p.until(`you're the ${name}`, (x) => x.mode >= 0 && x.look === n, 30000);
    await p.send('DevSkip'); await p.rest(2500);
    r = await p.report();
    eyes[name] = r.head[1] - 0; await p.shot('as-' + name);
    check(`you're the ${name}`, r.look === n, `eyes at ${r.head[1]}`);
    if (['Brute', 'Umbra', 'Sporeback', 'Shard', 'Cinder'].includes(name)) { await p.key('KeyQ'); await p.rest(900); await p.shot('perk-' + name); }
    await p.send('DevHub'); await p.until('back', (x) => x.map === 'hub' && x.mode < 0);
  }
  check('the Brute is tall and Bun-Bun is tiny', eyes.Brute > eyes.BunBun + 0.8, JSON.stringify(eyes));
  await p.send('DevMonster', 0);
  for (const [map, who] of [['school', 'bot'], ['mall', 'bot'], ['school', 'player']]) {
    await p.send('DevMode', 'Blackout,' + map);
    await p.until('the blackout starts', (x) => x.mode >= 0 && x.map === map);
    await p.send('DevVote', who); // before the picture: that one waits for the portal, the vote doesn't
    await p.shot('blackout-vote-' + map);
    const v = await p.until('the vote is over', (x) => /Fuses/.test(x.goal), 40000);
    check(`the vote decides (${map}: ${who})`, !!v && (who === 'player') === (v.look >= 0), `look ${v && v.look}`);
    await p.send('DevSkip'); await p.rest(4000);
    if (who === 'player') {
      const r = await p.report(); await p.shot('blackout-monster-' + map);
      check(`you're the monster in the dark (${map})`, r.phase === 'Playing' && r.look >= 0 && !r.torch && !r.black, `${r.phase} look ${r.look} torch ${r.torch} black ${r.black}`);
      continue;
    }
    await p.send('DevSafe', 1); // or it's all over before a slow machine has taken the pictures
    await p.send('DevTorch', 0); await p.rest(900); await p.shot('blackout-dark-' + map);
    await p.send('DevTorch', 1); await p.rest(900); await p.shot('blackout-torch-' + map);
    const r = await p.report();
    check(`blackout runs (${map})`, r.phase === 'Playing' && r.torch && r.black, `${r.phase} ${r.goal} torch ${r.torch} black ${r.black} fps ${r.fps}`);
    await p.rest(25000); await p.shot('blackout-later-' + map);
  }
  await p.send('DevHub');
});

await part('maps', async () => {
  const p = await getPc();
  const views = {
    school: ['', '0,0,-20,0', '0,0,4,0'], parkinglot: ['', '30,0.1,0,60', '14,0,-24,140', '-47.6,0.1,-1.6,250'], backrooms: ['', ''], backrooms_pool: ['', '13,0.6,13,40'], backrooms_pipes: ['', '-12.4,0.2,0,90'], backrooms_party: ['', '8,0.2,6,220'], backrooms_run: ['', ''], town: ['', '-6,0.1,-12.6,30', '-20,0,-18,0', '-7.4,0,28,180', '7.4,0.1,33.5,215', '-32,0.1,-7,30'],
    mineshaft: ['', '-31,5,-5,90', '29,0,1,270'], mall: ['', '-20,0,0,90', '30,4.5,6,250'], moonbase: ['14,0,-22,320', ''], treehouse: ['', '17,6.4,3,300'],
    rooftops: ['', '-20,3,-20,40'], pirateship: ['', '20,0.6,-9,300', '70,0.7,2,0', '-25,6.3,-8,60'], chessboard: ['', '-14,0,-14,45'], saloon: ['', '4,0,-5,320', '0,0,-34,0'],
    paris: ['', '0,0.1,-72,0', '-14,0.1,-14,45', '9,19.1,-9,315', '0,78.1,-3,180', '-39,0.1,-60,20', '0,0.8,54,180'], newyork: ['', '0,0.2,-12,0', '-20,0.2,-30,30', '0,-5,-40,200', '14,0,0,270', '0,5.2,49,180'],
    glasgow: ['', '-30,0.1,1.5,82', '-74,0.1,0,75', '60,0.1,-1,262', '120,0.1,0,80', '-100,0.1,-4,130', '252,0.2,-16,180', '248.6,7.3,-15.4,278', '246.9,7.3,-13.2,20'], egypt: ['', '-34,0.1,-50,40', '0,0.1,-22,0', '0,0.15,9,0', '30,0.1,-40,0', '-34,0.1,-34,250', '0,27.4,4,160'],
    raceway: ['', '-30,0.1,-38,70', '40,0.1,-50,300', '0,0.1,24,20'], stadium: ['', '-22,0.1,-10,60', '0,0.1,14,180'], mountain: ['', '0,230.2,-396,0', '9,0.5,352,30', '-2,30,180,180', '0,3,346,0'],
    raceway_neon: ['-24,1.2,-44,90', '36,7.6,9,290', '0,0,-31,180'], raceway_jungle: ['-24,1.2,-44,90', '70,1,-28,20', '36,5.4,29,230'], raceway_ice: ['-24,1.2,-44,90', '80,1,-34,20', '-70,1,-10,80'],
    collider: ['', '-13,0.1,23,60', '24.04,0.1,24.04,135', '0,0.1,-18,180'], club: [''], wilds: [''], cabin: [''], highseas: [''], beach: ['', '-22,2,-18,40', '24,1.9,30,0', '-6,0.1,2,190'], snowforts: ['', '0,0,-22,0', '14,1,8,60'], watertowers: ['', '-13,20.3,0,90', '24,20.3,-9,300', '-47.6,20.3,0,20'],
    waterpark: ['0,0.2,-36,0', '-30,0.2,-4,45', '0,12.1,14,180'], themepark: ['0,0.2,-37,0', '2,0.2,4,305', '20,0.2,-14,175'], station: ['0,0.2,-5,0', '0,0.2,9,0', '22,0.2,0,90'], volcano: ['0,0.2,-13,0', '0,0.2,13,30'], hospital: ['0,0.2,-13,0', '-33,0.2,0,90', '10,0.2,4.4,0'], train: ['0,1.3,-28,0', '0,1.3,7,180'], airport: ['0,0.2,-13,0', '-28,3.1,21,90', '0,0.2,44,190'], airfield: ['12,0.2,20,200', '-24,0.2,14,185'], island: ['-30,0.3,-50,85', '0,0.3,-80,0'], arena_dojo: ['-9.5,0.1,-6.5,52', '0,0.1,0,0'], arena_pit: ['0,0.1,-11.5,8', '0,0.1,8,180'], arena_yard: ['-14.5,0.1,-9.5,50', '3,0.1,5,200'], sumo: ['-4,0.1,-3,50', ''], skycourse: ['0,0.1,-2,8', ''], derby: ['0,0.3,-18,0', '12,0.3,-6,300'],
    war_japan: ['', '0,9,-40,0'], war_trench: ['', '-36,2,-13,340'], war_ancient: ['', '-34,4,-14,310'], war_castle: ['', '-22,9,-34,25'], war_beach: ['', '-4,3,-38,6'], war_desert: ['', '-10,8,-42,14'], warroom: [''],
  };
  const photos = {
    school: [['0,0,-20,0', 0]], parkinglot: [['20,0,2,100', -6]], mineshaft: [['-10.4,0,-6,60', 0]], mall: [['-20,0,0,90', -6]], saloon: [['4,0,-5,320', -3]], rooftops: [['0,0.1,-14,0', -3]],
    pirateship: [['70,0.7,2,0', -12]], chessboard: [['0,3,-20,0', 8]], town: [['-6,0.1,-12.6,30', -3]], treehouse: [['-20,0,-20,45', -15]], moonbase: [['14,0,-22,320', -3]], backrooms: [['0,0,0,45', 0]], backrooms_pool: [['', -4]], backrooms_pipes: [['', 0]], backrooms_party: [['', -4]], backrooms_run: [['', 0]],
    paris: [['0,0.1,-70,0', -14]], newyork: [['0,0.2,-12,0', -10]], glasgow: [['-30,0.1,1.5,82', -6]], egypt: [['0,0.1,-46,15', -8]], raceway: [['-30,1,-46,40', -4]], stadium: [['-20,0.1,-9,62', -6]], mountain: [['-6,230.4,-388,8', 6]],
    raceway_neon: [['36,7.6,9,290', -2]], raceway_jungle: [['70,1,-28,20', -2]], raceway_ice: [['-70,1,-10,80', -2]], arena_dojo: [['-9.5,0.6,-6.5,52', -4]], arena_pit: [['0,0.6,-11.5,8', 2]], arena_yard: [['-14.5,1.2,-9.5,50', -2]],
    waterpark: [['34,14,-36,322', 14]], themepark: [['-6,9,-38,12', 6]], station: [['0,0.9,-5,0', 0]], volcano: [['0,1.2,-14,0', -8]], hospital: [['0,0.6,-13,0', 0]], train: [['1.2,4.6,-16,0', 6]], airport: [['-60,20,60,150', 16]], airfield: [['30,9,58,215', 10]], island: [['-30,3,-50,85', 2]], sumo: [['-4,0.9,-3.4,50', -8]], skycourse: [['0,0.6,-2,8', 4]], derby: [['0,1.4,-20,0', -2]],
    beach: [['-22,3.4,-18.5,38', 8]], collider: [['-13,1.2,22.8,58', -4]], snowforts: [['-37,3,-9,72', 6]], watertowers: [['36,20.3,-11,290', -6]], club: [['0,0.1,-4,0', -2]], wilds: [['', 0]], cabin: [['-4,1.2,-16,8', -2]], highseas: [['', -4]],
    war_japan: [['0,9,-40,0', 6]], war_trench: [['-36,2,-13,340', 0]], war_ancient: [['-34,4,-14,310', -4]],
  };
  for (const [map, at] of share('maps', 4)(Object.entries(views))) {
    await p.send('DevMap', map);
    const r = await p.until(`${map} loads`, (x) => x.map === map);
    await p.rest(1500);
    if (r.map === map) check(`${map} loads`, true, `fps ${r.fps}`);
    if (map === 'mineshaft' || map === 'mall') { const want = map === 'mall' ? 'calm' : 'cave'; let now = ''; for (let i = 0; i < 90 && now !== want; i++) { await p.rest(300, 2); now = (await p.report()).music; } check(`${want} music plays there`, now === want, now); }
    for (let i = 0; i < at.length; i++) { if (at[i]) { await p.send('DevTeleport', at[i]); await p.rest(1000); } else if (i) continue; await p.shot(`map-${map}-${i}`); }
    if (photos[map]) { // the picture on the lobby screen
      await p.send('DevPhoto', 1);
      for (const [i, [at, pitch]] of photos[map].entries()) { if (at) await p.send('DevTeleport', at); await p.send('DevLook', pitch); await p.rest(1300); await p.shot(`photo-${map}-${i}`); }
      await p.send('DevPhoto', 0);
    }
    const e = await p.report();
    check(`${map}: standing on the ground`, Math.abs(e.head[1]) < (map === 'mountain' ? 250 : 95) && e.map === map, String(e.head));
  }
});

await part('modes', async () => {
  const p = await getPc();
  const list = ['BotIsMonster,school', 'BeTheMonster,mall', 'Infection,treehouse', 'HideAndSeek,moonbase', 'KingOfTheHill,rooftops', 'DontSplash,treehouse', 'DontSplash,pirateship', 'DontSplash,rooftops', 'PvP,mineshaft', 'PvE,pirateship', 'ChessBattle,chessboard', 'RussianRoulette,saloon', 'Race,raceway', 'Football,stadium', 'Skiing,mountain', 'Siege,town', 'Siege,saloon', 'Agent,mall', 'Helper,backrooms', 'War,war_trench'];
  for (const m of share('modes', 3)(list)) {
    await p.send('DevMode', m);
    const [mode, map] = m.split(',');
    let r = await p.until(`${m} starts`, (x) => (x.phase === 'Countdown' || x.phase === 'Playing') && x.mode >= 0 && (!map || x.map === map));
    if (mode === 'ChessBattle') { await p.rest(1500); await p.shot('mode-ChessBattle-pick'); }
    await p.send('DevSkip');
    r = await p.until(`${m} plays`, (x) => x.phase === 'Playing' || x.phase === 'Over');
    await p.rest(5000);
    r = await p.report();
    check(`${m} runs`, r.phase === 'Playing' || r.phase === 'Over', `${r.phase}, ${r.actors} actors, ${r.things} things, fps ${r.fps}, dead ${r.dead}`);
    await p.shot(`mode-${mode}-${map || ''}`);
    if (mode === 'PvP' || mode === 'Infection' || mode === 'RussianRoulette') { await p.rest(14000); await p.shot(`mode-${mode}-later`); }
  }
  await p.send('DevHub');
  await p.until('back to the hub', (x) => x.map === 'hub');
});

if (pc) { await pc.page.context().close(); pc = null; }

// Is there life in it? What the bots do with nobody around, the toys in the hall, the animals on the maps.
// The shopping centre: down with the lift, a hat, a gun for the lab, a level, the free bundle, and the ride that comes with it.
await part('shop', async () => {
  const p = await getPc();
  // Look at a text (the one nearest to another one: 'Name>LABEL') and click it.
  const click = async (text, at) => {
    if (at) { await p.send('DevTeleport', at); await p.rest(900); }
    await p.send('DevFind', text);
    let r = await p.report();
    if (!check(`there is a button ${text}`, !!r.found)) return r;
    const [x, y, z] = r.found, h = r.head;
    await p.send('DevTeleport', `${h[0]},${h[1] - 0.6},${h[2]},${Math.atan2(x - h[0], z - h[2]) * 180 / Math.PI}`); await p.rest(700);
    const k = (await p.report()).head;
    await p.send('DevLook', Math.atan2(k[1] - y, Math.hypot(x - k[0], z - k[2])) * 180 / Math.PI); await p.rest(500);
    await p.key('KeyE'); await p.rest(900);
    return p.report();
  };
  await p.send('DevTeleport', '6,0,-5,90'); await p.rest(1200); await p.shot('lift-lobby');
  await click('THE SHOPS', '22.8,0.05,-5,90'); await p.shot('lift-inside');
  let r = await p.until('the lift takes you to the shops', (x) => x.head[0] > 200, 40000);
  if (!check('you are in the shopping centre', r.head[0] > 200, `${r.head}`)) await p.send('DevTeleport', '230,0,-13,0');
  await p.rest(2500);
  for (const [n, at, look] of [['mall', '230,0,-13,0', -4], ['mall-bundle', '230,0,-6.2,0', -2], ['mall-west', '234,0,-9,280', 0], ['mall-east', '226,0,-9,80', 0], ['mall-back', '230,0,12.6,180', -6], ['mall-upstairs', '224.5,4.3,-12,20', 8], ['mall-terrace', '230,4.3,20,180', 6],
    ['shop-hats', '219.5,0,-9,270', 0], ['shop-masks', '219.5,0,0.3,270', 0], ['shop-jackets', '219.5,0,9.6,270', 0], ['shop-finishers', '219.5,4.2,0.3,270', 0], ['shop-finishers-front', '226,4.2,0.3,270', 0], ['shop-guns', '240.5,0,-9,90', 0], ['shop-abilities', '240.5,0,0.3,90', 0], ['shop-monsters', '240.5,0,9.6,90', 0], ['shop-tools', '230,0,17,0', 0]]) {
    await p.send('DevTeleport', at); await p.send('DevLook', look); await p.rest(1300); await p.shot(n);
  }
  await p.send('DevCoins', 3000); await p.rest(400);
  const rich = await p.report();
  r = await click('Beanie>40 COINS', '218,0,-9,270');
  check('you can buy a hat', r.bananas === rich.bananas - 40, `${rich.bananas} -> ${r.bananas}`);
  const poor = r;
  await p.send('DevTeleport', '226.1,0,-11.4,0'); await p.rest(900); await p.shot('desk');
  r = await click(`BUY LEVEL ${poor.level + 1}*`);
  check('you can buy a level', r.level === poor.level + 1 && r.bananas < poor.bananas, `level ${poor.level} -> ${r.level}, coins ${poor.bananas} -> ${r.bananas}`);
  r = await click('Bat>80 COINS', '242,0,-7.4,0');
  check('a gun from the shop is on you in the lab', r.slots.includes('Bat'), r.slots);
  r = await click('GET IT ALL: FREE', '233.2,0,-6.6,20');
  check('a bundle does not put everything on you', !r.slots.includes('Knife'), r.slots);
  r = await click('PUT IT ON');
  check('the bundle is yours, knife and all', r.slots.includes('Knife'), r.slots);
  await p.shot('bundle-mine');
  await click('A SCOOTER'); await p.shot('bundle-scooter');
  // The barber: sit down, a haircut, the mirror, get up again
  r = await click('SIT DOWN', '218.5,4.3,7.4,270'); await p.rest(1500); await p.shot('barber-sit');
  r = await click('Afro 130'); await p.rest(2200); await p.shot('barber-cutting');
  r = await p.until('the haircut is done', (x) => x.barberCuts > 0, 60000); check('the barber cuts your hair', r.barberCuts > 0, `${r.barberCuts}`); await p.shot('barber-mirror');
  await click('GET UP'); await p.shot('barber-up');
  await click('THE LAB', '230,0.05,-16.1,180');
  r = await p.until('and the lift takes you back', (x) => x.head[0] < 60, 40000);
  // The ride that comes with it, and the town by night.
  await p.send('DevMode', 'Infection,glasgow'); await p.until('Infection in Duke Street', (x) => x.mode >= 0 && x.map === 'glasgow'); await p.send('DevSkip'); await p.rest(1500);
  await p.send('DevSafe', 1); await p.send('DevAbility', 8);
  r = await p.until('your ride comes', (x) => x.ride, 9000);
  check('it is the scooter you chose', r.ride && r.ride.name === 'E-scooter', JSON.stringify(r.ride)); await p.shot('getaway');
  r = await p.until('and it is gone after twenty seconds', (x) => !x.ride, 260000);
  await p.send('DevMode', 'Sandbox,town'); await p.until('the town by itself', (x) => x.mode >= 0 && x.map === 'town' && x.actors > 0); await p.send('DevSkip'); await p.rest(1500);
  for (const [n, clock] of [['dusk', 236], ['night', 300], ['midnight', 360], ['dawn', 478]]) { await p.send('DevClock', clock); await p.send('DevTeleport', '14,0.1,-14,30'); await p.send('DevLook', 0); await p.rest(1800); await p.shot('town-' + n); }
  await p.send('DevClock', 330); await p.rest(6000, 20);
  r = await p.report();
  check('roadmen go about at night', r.roadmen >= 3, `${r.roadmen}`);
  if (r.roadAt) { await p.send('DevTeleport', `${r.roadAt[0]},${r.roadAt[1] + 0.1},${r.roadAt[2] - 3},0`); await p.rest(1500); await p.shot('roadmen'); }
  await p.send('DevTeleport', '0,0.1,-98,0'); // they don't vanish while you look at them
  await p.send('DevClock', 60); await p.rest(4000, 15);
  r = await p.report();
  check('and they are gone in the morning', r.roadmen === 0, `${r.roadmen}`);
});

await part('life', async () => {
  const p = await getPc();
  await p.rest(1500);
  for (const [n, at] of [['tree', '2.5,0,2,57'], ['drums', '-4.6,0,5.6,272'], ['bag', '10.6,0,-9.2,135'], ['tank', '-9.2,0,-2.5,270'], ['hoop', '9.4,0,8.4,105'], ['lounge', '-6.4,0,-6.4,300'], ['hall', '-1.5,0,-13,10'], ['wall', '3,0,-6,285'], ['arcade', '-17.4,0,-10,255'], ['tunnel', '-18,0,0.2,270'], ['music', '-20,0,9,275'], ['trophies', '-39.5,0,0.2,270'], ['robo', '-3,0,-10,0']]) {
    await p.send('DevTeleport', at); await p.rest(1200); await p.shot('life-' + n);
  }
  // Give them a minute: they have to find something to do by themselves, not only run around.
  await p.send('DevTeleport', '-4,0,-2.5,285');
  const acts = new Set(); let sat = false;
  for (let i = 0; i < 90 && (acts.size < 4 || !sat); i++) {
    for (const [act, at] of (await p.report()).locals) { if (act !== 'None') acts.add(act); if (at[1] > 0.3 && at[1] < 0.5 && at[0] < -10) sat = true; }
    await wait(700); if (i % 30 === 29) await p.shot('life-locals' + i);
  }
  check('the locals find something to do', acts.size >= 3, [...acts].join(' '));
  check('somebody sits on a sofa', sat, [...acts].join(' '));
  await p.shot('life-locals');
  // A ball through the hoop.
  await p.send('DevTeleport', '14.5,0.1,6.6,90'); await p.rest(300);
  let r = await p.report();
  check('there is a ball by the hoop', r.things >= 5, `${r.things} things`);
  for (const [map, views] of [['town', ['', '-6,0.1,-12.6,30']], ['treehouse', ['', '17,6.4,3,300']], ['rooftops', ['', '-20,3,-20,40']], ['pirateship', ['', '20,0.6,-9,300']], ['mall', ['']], ['parkinglot', ['']], ['mineshaft', ['']], ['saloon', ['']], ['school', ['']], ['chessboard', ['']]]) {
    await p.send('DevMap', map); await p.until(map + ' loads', (x) => x.map === map); await p.rest(1500);
    for (const at of views) {
      if (at) { await p.send('DevTeleport', at); await p.rest(1200); }
      await p.send('DevLook', at ? -14 : 6); await p.rest(400);
      await p.shot(`life-${map}${at ? '-2' : ''}`);
    }
  }
  await p.page.context().close();
});

// What somebody without a headset sees: the page itself, and no way in.
await part('page', async () => {
  for (const [tag, size] of [['wide', { width: 1280, height: 720 }], ['phone', { width: 400, height: 800 }]]) {
    const ctx = await browser.newContext({ viewport: size }), page = await ctx.newPage(), p = new Player(page, 'page-' + tag);
    await page.goto(url);
    await wait(1500); await p.shot('loading');
    await page.waitForFunction(() => /Play in VR/.test(document.getElementById('vr').textContent), null, { timeout: 240000 });
    const s = await page.evaluate(() => ({ vr: document.getElementById('vr').disabled, pc: document.getElementById('pc').offsetWidth, text: document.getElementById('note').textContent, wide: document.documentElement.scrollWidth <= innerWidth,
      out: [...document.querySelectorAll('.glass')].filter((e) => e.offsetWidth).some((e) => { const r = e.getBoundingClientRect(); return r.left < 0 || r.right > innerWidth || r.bottom > innerHeight || r.top < 0; }) }));
    check(`the page says you need a headset (${tag})`, s.vr && /Quest/.test(s.text), JSON.stringify(s));
    check(`there's no other way in (${tag})`, s.pc === 0);
    check(`everything on the page fits (${tag})`, s.wide && !s.out, JSON.stringify(s));
    await wait(1200); await p.shot('ready');
    await ctx.close();
  }
});

/** Puts a pretend headset on. window.hand(which, x, y, z, quaternion) moves a controller; the headset starts at 1.5 m. */
const putOnHeadset = async (tag) => {
  const ctx = await browser.newContext({ viewport: { width: 1000, height: 500 } });
  await ctx.addInitScript({ path: [path.join(iwerDir, 'build/iwer.js'), path.join(iwerDir, 'build/iwer.min.js')].find(fs.existsSync) });
  const headset = parts.includes('vr:quest2') ? 'metaQuest2' : 'metaQuest3'; // Larp plays on a Quest 2
  console.log('      headset:', headset);
  await ctx.addInitScript((headset) => {
    const d = new IWER.XRDevice(IWER[headset]);
    d.installRuntime({ forceInstall: true });
    d.stereoEnabled = true;
    window.xr = d;
    window.hand = (which, x, y, z, q) => { const c = d.controllers[which]; c.position.set(x, y, z); if (q) c.quaternion.set(q[0], q[1], q[2], q[3]); };
    // One step of this list for every picture the headset draws: [y, z] for both hands.
    window.swing = [];
    const raf = window.XRSession.prototype.requestAnimationFrame;
    window.XRSession.prototype.requestAnimationFrame = function (draw) {
      return raf.call(this, (t, f) => { const s = window.swing.shift(); if (s) { hand('left', -0.25, s[0], s[1]); hand('right', 0.25, s[0], s[1]); } draw(t, f); });
    };
    d.position.set(0, 1.5, 0);
    hand('left', -0.22, 1.1, -0.35, [0, 0, 0, 1]);
    hand('right', 0.22, 1.1, -0.35, [0, 0, 0, 1]);
  }, headset);
  const p = new Player(await ctx.newPage(), tag);
  p.shotMenu = tag === 'vr';
  await p.open('vr');
  return [p, await p.until('VR starts', (x) => x.vr, 30000)];
};

await part('vr', async () => {
  const [p, r] = await putOnHeadset('vr');
  if (!check('PLAY IN VR starts VR', r.vr)) return;
  await p.rest(1500);
  let a = await p.report();
  console.log('      hands straight ahead:', JSON.stringify(a));
  // World space: the headset looks along +Z in the hub, right is +X.
  const rel = (r2, k) => r2[k].map((v, i) => +(v - r2.head[i]).toFixed(3));
  check('left hand is on the left, right on the right', rel(a, 'left')[0] < -0.12 && rel(a, 'right')[0] > 0.12, `${rel(a, 'left')} ${rel(a, 'right')}`);
  check('hands are where the controllers are', Math.abs(rel(a, 'right')[1] + 0.4) < 0.14 && Math.abs(rel(a, 'right')[2] - 0.35) < 0.14, `${rel(a, 'right')}`);
  check('fingers point forward', a.rightFingers[2] > 0.93 && a.leftFingers[2] > 0.93, `${a.leftFingers} ${a.rightFingers}`);
  check('backs of the hands face outward/up', a.leftBack[0] < 0.2 && a.rightBack[0] > -0.2, `${a.leftBack} ${a.rightBack}`);
  await p.shot('hands');
  await p.page.evaluate(() => { hand('left', -0.22, 1.35, -0.4, [0, 0, 0, 1]); hand('right', 0.22, 1.35, -0.4, [0, 0, 0, 1]); });
  await p.rest(900);
  const b = await p.report();
  check('hands follow 1:1', Math.abs((rel(b, 'right')[1] - rel(a, 'right')[1]) - 0.25) < 0.04, `${rel(a, 'right')} -> ${rel(b, 'right')}`);
  await p.shot('hands-up');
  await p.page.evaluate(() => { xr.controllers.right.updateButtonValue('squeeze', 1); xr.controllers.right.updateButtonValue('trigger', 1); });
  await p.rest(700); await p.shot('fist');
  await p.page.evaluate(() => { xr.controllers.right.updateButtonValue('squeeze', 0); xr.controllers.right.updateButtonValue('trigger', 0); });
  // Three fingers, three buttons.
  for (const [button, finger] of [['trigger', 0], ['squeeze', 1], ['a-button', 2]]) {
    await p.page.evaluate((b) => xr.controllers.right.updateButtonValue(b, 1), button); await p.rest(700);
    const f = (await p.report()).fingers[1];
    check(`${button} closes one finger`, f.every((v, i) => (v > 0.5) === (i === finger)), JSON.stringify(f));
    await p.shot('finger-' + button);
    await p.page.evaluate((b) => xr.controllers.right.updateButtonValue(b, 0), button); await p.rest(300);
  }
  // The watch: look at your left wrist and poke it with your right hand.
  await p.page.evaluate(() => { hand('left', -0.02, 1.4, -0.38, [0.5, 0.5, -0.5, 0.5]); hand('right', 0.25, 1.3, -0.1, [0, 0, 0, 1]); });
  await p.rest(900);
  await p.send('DevFind', 'MENU');
  let w = await p.report();
  await p.shot('watch');
  if (check('there is a watch on your wrist', !!w.found && dist(w.found, w.left) < 0.2, `${w.found} hand ${w.left} back ${w.leftBack}`)) {
    for (const back of [0.26, 0.2, 0.16, 0.14, 0.12, 0.1, 0.07, 0.04]) {
      // The end of your first finger isn't straight in front of the middle of your hand.
      const x = w.found[0] - w.head[0] - (w.rightTip[0] - w.right[0]), y = w.found[1] - w.head[1] + 1.5 - (w.rightTip[1] - w.right[1]), z = -(w.found[2] - w.head[2]) + back;
      await p.page.evaluate(([x, y, z]) => hand('right', x, y, z, [0, 0, 0, 1]), [x, y, z]); await p.rest(350);
      if ((await p.report()).wrist) break;
    }
    check('poking the watch opens the menu', (await p.report()).wrist);
    await p.page.evaluate(() => { hand('left', -0.3, 1.0, -0.3, [0, 0, 0, 1]); hand('right', 0.3, 1.0, -0.3, [0, 0, 0, 1]); });
    await p.rest(900); await p.shot('wrist-menu');
    await p.send('DevWrist', -1);
  }
  // Grab your own left arm with the right hand, and pull.
  await p.send('DevSelfRip', 1);
  await p.page.evaluate(() => { hand('left', -0.05, 1.25, -0.4, [0, 0, 0, 1]); hand('right', -0.02, 1.25, -0.36, [0, 0, 0, 1]); });
  await p.rest(600);
  await p.page.evaluate(() => xr.controllers.right.updateButtonValue('squeeze', 1)); await p.rest(700);
  check('holding it is not enough', !(await p.report()).gone, (await p.report()).gone);
  for (let i = 1; i <= 6; i++) { await p.page.evaluate((k) => hand('right', -0.02 + k * 0.1, 1.25, -0.36 + k * 0.02, [0, 0, 0, 1]), i); await p.rest(150); }
  const ripped = await p.until('pulling rips your own arm or hand off', (x) => x.gone !== '', 8000);
  check('pulling rips your own arm or hand off', ripped.gone !== '', ripped.gone);
  await p.rest(500); await p.shot('own-arm');
  check('and you hold it', (await p.report()).holding);
  await p.page.evaluate(() => xr.controllers.right.updateButtonValue('squeeze', 0));
  await p.send('DevSelfRip', 0);
  await p.until('it grows back', (x) => x.gone === '', 60000);
  // Hands in the air: you sit on your belly, eyes 60 cm up. This slow machine is also the test for falling through the floor.
  const pose = (y, z) => p.page.evaluate(([y, z]) => { hand('left', -0.25, y, z, [0, 0, 0, 1]); hand('right', 0.25, y, z, [0, 0, 0, 1]); }, [y, z]);
  await pose(1.4, -0.4); await p.rest(2500);
  const s = await p.report();
  check('the floor holds you up', Math.abs(s.head[1] - 0.6) < 0.06, `${s.head}`);
  // Gorilla walk: hands down in front, pull back, lift, reach forward. With the headset at 1.5 the ground is at 0.9.
  let low = 9;
  for (let k = 0; k < 4; k++) {
    for (const [y, z] of [[0.95, -0.45], [0.85, -0.45], [0.85, -0.32], [0.85, -0.19], [0.85, -0.06], [0.85, 0.07], [1.25, 0.07], [1.25, -0.45]]) { await pose(y, z); await p.rest(420); }
    low = Math.min(low, (await p.report()).head[1]);
  }
  await p.rest(600);
  const e = await p.report();
  check('walking never pulls you into the floor', low > 0.54, `${low}`);
  check('pushing the ground moves you forward', e.head[2] - s.head[2] > 1.2, `${s.head} -> ${e.head}`);
  await p.shot('walked');
  await p.send('DevMode', 'PvP,town'); await p.until('PvP in VR', (x) => x.mode >= 0); await p.send('DevSkip'); await p.rest(3000);
  await p.page.evaluate(() => { hand('right', 0.2, 1.3, -0.45, [0, 0, 0, 1]); });
  await p.rest(700); await p.shot('gun');
  const armed = await p.report();
  check('PvP gives you two guns', armed.slots.split('|').length === 2 && !armed.slots.includes('-'), armed.slots);
  // Driving with your hands: sit down, take the wheel with both hands and turn it, gas with the right trigger.
  await p.page.evaluate(() => { hand('left', -0.3, 1.0, -0.2, [0, 0, 0, 1]); hand('right', 0.3, 1.0, -0.2, [0, 0, 0, 1]); });
  await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox in VR', (x) => x.mode >= 0 && x.cars.length > 0); await p.send('DevSkip'); await p.rest(1500);
  await p.send('DevSit', '');
  let c = await p.until('you sit in the car', (x) => x.driving && x.wheelAt, 15000);
  if (check('you sit in the car', c.driving)) {
    await p.rest(800); c = await p.report();
    // The wheel's middle, seen from the headset (which looks where the car goes).
    const yaw = c.carYaw * Math.PI / 180, dx = c.wheelAt[0] - c.head[0], dz = c.wheelAt[2] - c.head[2];
    const at = [dx * Math.cos(yaw) - dz * Math.sin(yaw), c.wheelAt[1] - c.head[1] + 1.5, -(dx * Math.sin(yaw) + dz * Math.cos(yaw))];
    // Turn it like a real one: hands go round in the plane of the wheel. Positive = to the right.
    const grab = (deg) => p.page.evaluate(([m, deg]) => {
      const t = deg * Math.PI / 180, r = 0.17, up = [0, 0.883, -0.469];
      for (const [w, s] of [['left', -1], ['right', 1]]) { const x = s * r * Math.cos(t), u = -s * r * Math.sin(t); hand(w, m[0] + x, m[1] + u * up[1], m[2] + u * up[2], [0, 0, 0, 1]); }
    }, [at, deg]);
    await grab(0); await p.rest(500);
    await p.page.evaluate(() => { for (const h of ['left', 'right']) xr.controllers[h].updateButtonValue('squeeze', 1); });
    await p.rest(500);
    await p.shot('wheel');
    for (const d of [8, 16, 24, 32]) { await grab(d); await p.rest(250); }
    c = await p.report();
    check('the wheel turns with your hands', c.wheel > 24 && c.wheel < 40, `${c.wheel} degrees`);
    check('and the car hears about it', c.steer > 0.3, `${c.steer}`);
    const before = c.carYaw;
    await p.page.evaluate(() => xr.controllers.right.updateButtonValue('trigger', 0.7));
    let turned = 0, held = c.wheel;
    for (let i = 0; i < 14 && turned < 35; i++) { await p.rest(400); c = await p.report(); turned = ((c.carYaw - before + 540) % 360) - 180; held = Math.min(held, c.wheel); }
    check('the car goes round the corner to the right', turned > 35, `${before} -> ${c.carYaw}`);
    check('driving does not twist the wheel out of your hands', held > 20, `${held} degrees`);
    await p.shot('driving');
    await p.page.evaluate(() => { for (const h of ['left', 'right']) { xr.controllers[h].updateButtonValue('squeeze', 0); xr.controllers[h].updateButtonValue('trigger', 0); } });
  }
  await p.page.context().close();
});

// Everything you can ride, with your hands.
await part('vrrides', async () => {
  const [p, r0] = await putOnHeadset('vrd');
  if (!check('VR starts', r0.vr)) return;
  const button = (which, b, v) => p.page.evaluate(([w, b, v]) => xr.controllers[w].updateButtonValue(b, v), [which, b, v]);
  const stick = (which, x, y) => p.page.evaluate(([w, x, y]) => xr.controllers[w].updateAxes('thumbstick', x, y), [which, x, y]);
  const rest = async () => { for (const h of ['left', 'right']) { await button(h, 'trigger', 0); await button(h, 'squeeze', 0); await stick(h, 0, 0); } await button('right', 'a-button', 0); };
  const get = async (item, at) => {
    await rest();
    await p.send('DevFrames', 0);
    await p.send('DevTeleport', '0,0,-4,0'); await p.rest(700);
    await p.send('DevRide', `${item},${at}`);
    const r = await p.until(`you sit on the ${item}`, (x) => x.ride, 15000);
    check(`you get on the ${item}`, !!r.ride, JSON.stringify(r.ride));
    await p.rest(700);
    await p.send('DevFrames', 30); // every picture is 1/30 of a second, however slow this machine is
    return r;
  };
  // Until something is so, for that many pictures.
  const ride = async (n, ok) => { let r; const f0 = (await p.report()).frame; do { await p.rest(60, 1); r = await p.report(); } while (!ok(r) && r.frame - f0 < n); return r; };
  await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox in VR', (x) => x.mode >= 0 && x.map === 'town'); await p.send('DevSkip'); await p.rest(1500);
  await p.send('DevSafe', 1);
  const mine = share('vrrides', 6)(['GoKart', 'Ebike', 'Plane', 'Bomber', 'Skateboard', 'Escooter', 'Supercar', 'Jeep', 'Quad', 'MonsterTruck', 'Tank', 'Bus', 'Ufo']);
  for (const [item, at, fast] of [['GoKart', '-60,-0.3,-98,90', 9], ['Ebike', '-60,-0.3,-98,90', 9], ['Escooter', '-60,-0.3,-98,90', 7], ['Supercar', '-60,-0.3,-98,90', 8], ['Jeep', '-60,-0.3,-98,90', 7], ['Skateboard', '-60,-0.3,-98,90', 6], ['Quad', '-60,-0.3,-98,90', 9], ['MonsterTruck', '-60,-0.3,-98,90', 8], ['Tank', '-60,-0.3,-98,90', 5], ['Bus', '-60,-0.3,-98,90', 6]].filter((x) => mine.includes(x[0]))) {
    let r = await get(item, at);
    if (!r.ride) continue;
    r = await p.report();
    check(`${item} stands up straight`, r.ride.up > 0.95 && !r.ride.air, JSON.stringify(r.ride));
    await p.shot('ride-' + item);
    await button('right', 'trigger', 1);
    r = await ride(240, (x) => !x.ride || x.ride.speed > fast);
    check(`${item} goes`, r.ride && r.ride.speed > fast && r.ride.up > 0.9, JSON.stringify(r.ride));
    if (item === 'Ebike' || item === 'Escooter') {
      await button('right', 'a-button', 1);
      r = await ride(90, (x) => !x.ride || x.ride.nose > 25);
      await p.shot('wheelie-' + item);
      check(`${item} does a wheelie`, r.ride && r.ride.nose > 25, JSON.stringify(r.ride));
      await button('right', 'a-button', 0);
      r = await ride(90, (x) => !x.ride || Math.abs(x.ride.nose) < 6);
      check(`${item} comes down again and you're still on it`, r.ride && Math.abs(r.ride.nose) < 6 && r.ride.up > 0.9, JSON.stringify(r.ride));
      // The bars: lift them and the front comes up, push them down and it drops.
      { let d; const onBar = async (up) => { const c = await p.report(); if (!c.wheelAt) return; d = d || c.wheelAt.map((v, k) => v - c.head[k]); const y = c.carYaw * Math.PI / 180;
          await p.page.evaluate(([x, h, z]) => hand('right', x, h, z, [0, 0, 0, 1]), [d[0] * Math.cos(y) - d[2] * Math.sin(y), d[1] + 1.5 + up, -(d[0] * Math.sin(y) + d[2] * Math.cos(y))]); };
        await onBar(0); await p.rest(300, 3); await button('right', 'squeeze', 1); await p.rest(400, 4);
        await onBar(0.2); r = await ride(90, (x) => !x.ride || x.ride.nose > 25); await p.shot('bars-' + item);
        check(`${item}: lift the bars, wheelie`, r.ride && r.ride.nose > 25, JSON.stringify(r.ride));
        await onBar(0.02); r = await ride(60, (x) => !x.ride || Math.abs(x.ride.nose) < 6);
        check(`${item}: push them down, it stops`, r.ride && Math.abs(r.ride.nose) < 6, JSON.stringify(r.ride)); await button('right', 'squeeze', 0); }
    }
    if (item === 'Skateboard') {
      await button('right', 'a-button', 1); r = await ride(12, (x) => x.ride && x.ride.air); await button('right', 'a-button', 0);
      check('A jumps with the board', r.ride && r.ride.air, JSON.stringify(r.ride));
      await stick('left', -1, 0); r = await ride(8, (x) => x.ride && x.ride.trick === 'Kickflip'); await p.shot('kickflip'); await stick('left', 0, 0);
      check('the stick in the air is a kickflip', r.ride && r.ride.trick === 'Kickflip', JSON.stringify(r.ride));
      r = await ride(60, (x) => x.ride && !x.ride.air);
      check('and you land it', r.ride && !r.ride.air && r.ride.up > 0.9, JSON.stringify(r.ride));
    }
    const yaw = r.carYaw;
    await stick('left', 0.8, 0);
    r = await ride(90, (x) => !x.ride || Math.abs(((x.carYaw - yaw + 540) % 360) - 180) > 25);
    check(`${item} turns right`, r.ride && ((r.carYaw - yaw + 540) % 360) - 180 > 25, `${yaw} -> ${r.carYaw}`);
    await p.shot('turn-' + item);
    if (item === 'Tank') {
      await rest(); await ride(60, () => false);
      const was = await p.report();
      await stick('left', 0.9, 0); r = await ride(120, (x) => !x.ride || Math.abs(((x.carYaw - was.carYaw + 540) % 360) - 180) > 25); await stick('left', 0, 0);
      check('the tank turns where it stands', r.ride && Math.abs(((r.carYaw - was.carYaw + 540) % 360) - 180) > 25 && Math.hypot(r.ride.at[0] - was.ride.at[0], r.ride.at[2] - was.ride.at[2]) < 4, JSON.stringify(r.ride));
      await button('right', 'a-button', 1); await p.rest(200, 2); await button('right', 'a-button', 0); await p.shot('tank-fires');
      r = await ride(120, (x) => x.shells > was.shells && x.booms > was.booms);
      check('A fires the big gun and it lands', r.shells > was.shells && r.booms > was.booms && r.ride, `${was.shells} -> ${r.shells}, ${was.booms} -> ${r.booms}`);
      await p.shot('tank-hit');
    }
    if (item === 'Bus') {
      await p.send('DevType', '38E'); r = await ride(20, (x) => x.bus === '38E'); check('you type a number on the bus', r.bus === '38E', r.bus);
      await p.send('DevLook', '35'); await p.shot('bus-keyboard'); await p.send('DevLook', '0');
      await rest(); await ride(60, () => false);
    }
    await rest();
    await button('right', 'b-button', 1); r = await ride(40, (x) => !x.ride); await button('right', 'b-button', 0);
    check(`B gets off the ${item}`, !r.ride);
    if (item === 'Jeep') {
      // It has doors: grab it, the door opens and in you go. (The hands here only know how to look along +Z.)
      r = await get('Jeep', '-60,-0.3,-90,270');
      await button('right', 'b-button', 1); r = await ride(40, (x) => !x.ride); await button('right', 'b-button', 0);
      check('you step out through the door', !r.ride && r.door > 0, `${r.door} degrees`);
      await ride(400, (x) => x.door === 0);
      const { put } = handsOf(p); // the left one: there's a spawn gun in the other
      await p.page.evaluate(() => { hand('left', -0.2, 1.25, 0.05, [0, 0, 0, 1]); hand('right', 0.2, 1.25, 0.05, [0, 0, 0, 1]); }); // hands by your belly: stretched out they push you off the car
      await p.send('DevDoor'); await p.rest(400, 4);
      r = await p.report(); check('nobody there: the door falls shut', r.door === 0, `${r.door}`);
      await p.shot('jeep-door-shut');
      await put('left', [r.found[0], r.found[1], r.found[2] - 0.12]); /* touch it, don't push: that shoves you away from it */ await button('left', 'squeeze', 1); r = await ride(60, (x) => x.door > 40 || x.ride); await button('left', 'squeeze', 0);
      check('grab the door and it opens', r.door > 0 || !!r.ride, `${r.door} degrees, hand ${r.left} door ${r.found}`);
      await p.shot('jeep-door-open');
      r = await ride(80, (x) => x.ride);
      check('and in you go, without a second grab', !!r.ride, `${r.door} hand ${r.left}`);
      r = await ride(90, (x) => x.door === 0); check('and it shuts behind you', r.door === 0, `${r.door}`);
      await p.shot('jeep-inside');
      await button('right', 'b-button', 1); await ride(40, (x) => !x.ride); await button('right', 'b-button', 0);
    }
  }
  let r = mine.includes('Plane') ? await get('Plane', '-70,-0.3,-98,90') : {};
  if (r.ride) {
    await p.shot('ride-Plane');
    await button('right', 'trigger', 1);
    r = await ride(400, (x) => !x.ride || x.ride.speed > 14);
    check('the plane gets up to speed', r.ride && r.ride.speed > 14, JSON.stringify(r.ride));
    await stick('left', 0, 0.8);
    r = await ride(300, (x) => !x.ride || x.ride.at[1] > 12);
    check('pull back and it flies', r.ride && r.ride.at[1] > 12, JSON.stringify(r.ride));
    await p.shot('flying');
    await stick('left', 0, 0);
    r = await ride(90, () => false);
    check('it levels itself', r.ride && Math.abs(r.ride.nose) < 12 && r.ride.up > 0.85, JSON.stringify(r.ride));
    const yaw = r.carYaw;
    await stick('left', 0.9, 0);
    r = await ride(200, (x) => !x.ride || Math.abs(((x.carYaw - yaw + 540) % 360) - 180) > 60);
    check('it turns', r.ride && Math.abs(((r.carYaw - yaw + 540) % 360) - 180) > 60 && r.ride.at[1] > 3, `${yaw} -> ${r.carYaw} ${JSON.stringify(r.ride)}`);
    await p.shot('banking');
    await stick('left', 0, 0.5); await ride(90, () => false);
    await stick('left', 0, 0);
    // A whole minute by itself: it has to stay over the map and in the air.
    let far = 0, low = 99;
    for (let i = 0; i < 12; i++) { r = await ride(75, () => false); if (!r.ride) break; far = Math.max(far, Math.hypot(r.ride.at[0], r.ride.at[2])); low = Math.min(low, r.ride.at[1]); }
    check('it stays over the map and in the air by itself', r.ride && far < 146 && low > 4, `${far} away, ${low} high`);
    await stick('left', 0, -1);
    r = await ride(400, (x) => !x.ride);
    check('nose down: it crashes and you are out', !r.ride && !r.dead, JSON.stringify(r.ride));
    r = await ride(90, (x) => /Chute/.test(x.doing));
    await p.shot('parachute'); // (only seen when it wasn't a hill you flew into)
    check('you hang on a parachute', /Chute/.test(r.doing), `${r.doing} ${r.head}`);
    await rest();
    r = await ride(500, (x) => !/Chute/.test(x.doing));
    check('and land on your feet', !/Chute/.test(r.doing) && !r.dead, `${r.doing} ${r.head}`);
  }
  if (mine.includes('Ufo')) {
    await p.send('DevFrames', 0); await p.send('DevTeleport', '0,0,-4,0'); await p.rest(500); await p.send('DevClear', ''); await p.rest(500);
    await p.send('DevSpawn', 'Barrel,-60,1,-98,0');
    r = await get('Ufo', '-60,-0.3,-98,90');
    if (r.ride) {
      check('the saucer stands on its feet', r.ride.up > 0.95, JSON.stringify(r.ride)); await p.shot('ride-Ufo');
      await button('right', 'trigger', 1); r = await ride(200, (x) => !x.ride || x.ride.at[1] > 7); await button('right', 'trigger', 0);
      check('it goes straight up', r.ride && r.ride.at[1] > 7 && r.ride.up > 0.9, JSON.stringify(r.ride));
      await ride(40, () => false);
      await button('right', 'a-button', 1); await p.rest(200, 2); await button('right', 'a-button', 0);
      const was = r.lifted; await p.send('DevLook', '40'); r = await ride(150, (x) => x.lifted > was + 20); await p.shot('ufo-beam'); await p.send('DevLook', '0');
      check('the beam pulls things up', r.lifted > was + 20, `${was} -> ${r.lifted}`);
      const x0 = r.ride.at; await stick('left', 0, 1); r = await ride(120, (x) => !x.ride || Math.hypot(x.ride.at[0] - x0[0], x.ride.at[2] - x0[2]) > 15); await stick('left', 0, 0);
      check('and it flies', r.ride && Math.hypot(r.ride.at[0] - x0[0], r.ride.at[2] - x0[2]) > 15, JSON.stringify(r.ride)); await p.shot('ufo-flies');
      await rest(); await button('right', 'b-button', 1); r = await ride(40, (x) => !x.ride); await button('right', 'b-button', 0); await ride(200, (x) => !/Chute/.test(x.doing));
    }
  }
  if (mine.includes('Bomber')) {
    await p.send('DevFrames', 0); await p.send('DevTeleport', '0,0,-4,0'); await p.rest(500); await p.send('DevClear', ''); await p.rest(500); // what you drove before may stand on the runway
    r = await get('Bomber', '-70,-0.3,-98,90');
    if (r.ride) {
      await p.shot('ride-Bomber');
      for (let i = 0; i < 2; i++) {
        await button('right', 'a-button', 1); await p.rest(200, 2); await button('right', 'a-button', 0);
        await button('right', 'trigger', 1);
        r = await ride(400, (x) => !x.ride || x.ride.speed > 15);
        await stick('left', 0, 0.8);
        r = await ride(300, (x) => !x.ride || x.ride.at[1] > 16);
        if (r.ride) break;
        console.log('      the bomber crashed on its way up'); await rest(); r = await get('Bomber', '-70,-0.3,-98,90'); // (something drove onto the runway: one more go)
      }
      check('the bomber takes off', r.ride && r.ride.at[1] > 16, JSON.stringify(r.ride));
      await stick('left', 0, 0); await ride(40, () => false);
      const before = (await p.report()).booms;
      await button('right', 'a-button', 1); await p.rest(150, 2); await button('right', 'a-button', 0); await p.shot('bombing');
      r = await ride(200, (x) => x.booms > before);
      check('A drops a bomb and it goes off down there', r.booms > before && r.ride, `${before} -> ${r.booms} ${JSON.stringify(r.ride)}`);
      await p.shot('bombed');
    }
  }
  await p.send('DevFrames', 0);
  // The skate park and the airfield.
  for (const [name, at, look] of [['skatepark', '28,3,-14,60', 14], ['skatepark-2', '52,2.6,12,215', 12], ['airfield', '14,1.5,-108,-40', 0], ['plaza', '7,1,-8,-35', 8]]) { await p.send('DevTeleport', at); await p.send('DevLook', look); await p.rest(1200); await p.shot(name); }
  await p.page.context().close();
});


// What you do with your hands in VR: starting above the ground, the computer, the toys.
await part('vrplay', async () => {
  const [p, r0] = await putOnHeadset('vrp');
  if (!check('VR starts', r0.vr)) return;
  const { button, reach, hang } = handsOf(p);
  await hang();
  for (const [what, go] of [['in the hub', () => p.send('DevTeleport', '0,0,2,0')], ['on another map', () => p.send('DevMap', 'moonbase')], ['back in the hub', () => p.send('DevHub')]]) {
    await go(); await p.rest(2500);
    const r = await p.report();
    check(`your hands start above the ground (${what})`, r.left[1] > 0.015 && r.right[1] > 0.015 && /* the palm lies on the floor at 2 cm */ r.head[1] > 0.7, `head ${r.head} left ${r.left} right ${r.right}`);
  }
  await p.shot('hands-hanging');
  // Typing on the old computer with one finger: over the key, down, up. The other hand stays in the air: at three frames a second
  // you fall half a metre between two of them, and both hands would catch you.
  // Both up before they go over the desk: a hand that comes from below it pushes you away.
  await p.page.evaluate(() => { hand('left', -0.3, 1.2, -0.2, [0, 0, 0, 1]); hand('right', 0.25, 1.45, -0.25, [0, 0, 0, 1]); });
  await p.send('DevTeleport', '-7.8,0,13.5,0'); await p.rest(1500);
  await p.shot('computer');
  const down = [-0.35, 0, 0, 0.937], start = (await p.report()).color; // pointing at the desk
  for (const key of ['Up', 'Up', '0', 'N4']) {
    await p.send('DevFind', 'key ' + key);
    let r = await p.report();
    if (!check(`there's a key ${key}`, !!r.found)) break;
    const want = r.found; let at = [want[0], want[1] + 0.22, want[2] - 0.06];
    for (let i = 0; i < 3; i++) { // where's the finger, and where should it be? 5 cm over the key
      await reach('right', r, at, down); await p.rest(400); const b = await p.report();
      const tip = b.rightTip; at = at.map((v, k) => v + want[k] + (k === 1 ? 0.05 : 0) - tip[k]);
    }
    await reach('right', r, at, down); await p.rest(400);
    await reach('right', r, [at[0], at[1] - 0.09, at[2]], down); await p.rest(500);
    if (key === '0') await p.shot('computer-typing');
    await reach('right', r, at, down); await p.rest(400);
  }
  const mixed = (await p.report()).color;
  check('you can type on the computer with your finger', mixed[2] === 9, `${start} -> ${mixed}`);
  await p.shot('computer-typed');
  // The other way: your hand stays over the keys and the trigger taps with your first finger.
  await p.send('DevFind', 'key 5');
  { let r = await p.report(); const want = r.found; let at = [want[0], want[1] + 0.22, want[2] - 0.06];
    for (let i = 0; i < 3; i++) { await reach('right', r, at, down); await p.rest(400); const b = await p.report(); at = at.map((v, k) => v + want[k] + (k === 1 ? 0.06 : 0) - b.rightTip[k]); }
    await reach('right', r, at, down); await p.rest(400);
    await button('right', 'trigger', 1); await p.rest(500, 2); await p.shot('computer-tap'); await button('right', 'trigger', 0); await p.rest(400);
    const t = (await p.report()).color; check('the trigger taps with your finger', t[2] === 5, `${mixed} -> ${t}`);
    // Only the pointing finger types: the grip and A, right over another key, do nothing.
    await reach('right', r, [at[0] - 0.05, at[1], at[2]], down); await p.rest(400);
    for (const b of ['squeeze', 'a-button']) { await button('right', b, 1); await p.rest(400, 2); await button('right', b, 0); await p.rest(300); }
    const u = (await p.report()).color; check('the other fingers do not type', u.join() === t.join(), `${t} -> ${u}`); }
  await hang();
  // The toys: a finger on the drums and on the marimba, a fist in the punch bag.
  // A real hit goes on past the skin: your hand stops there by itself.
  const tap = async (at) => { const r = await p.report(); await reach('right', r, [at[0], at[1] + 0.34, at[2] - 0.45]); await p.rest(400, 2); await reach('right', r, [at[0], at[1] + 0.18, at[2] - 0.1]); await p.rest(400, 2); await reach('right', r, [at[0], at[1] - 0.06, at[2] - 0.1]); await p.rest(500, 2); const n = await p.report(); await reach('right', r, [at[0], at[1] + 0.18, at[2] - 0.1]); await p.rest(300, 2); return n; };
  await p.send('DevTeleport', '-8.5,0,4.05,0'); await p.rest(1500);
  let toy = await tap([-8.5, 0.498, 4.55]);
  check('a drum sounds when you hit it', toy.toy.startsWith('Bongos'), `${toy.toy} hand ${toy.right}`);
  await p.shot('toy-drums');
  await p.send('DevTeleport', '-8.6,0,6.05,0'); await p.rest(1500); await hang(); await p.rest(500);
  toy = await tap([-8.6, 0.512, 6.9]); // the middle of it
  check('a marimba bar sounds when you hit it', toy.toy.startsWith('Marimba'), `${toy.toy} hand ${toy.right}`);
  await p.shot('toy-marimba');
  await p.send('DevMap', 'saloon'); await p.until('the saloon', (x) => x.map === 'saloon'); await p.send('DevTeleport', '-13.0,0,4.6,270'); await p.rest(1500);
  await hang(); await p.shot('piano');
  await p.send('DevHub'); await p.until('back in the hub', (x) => x.map === 'hub');
  await p.send('DevTeleport', '13.1,0,-12.45,0'); await p.rest(1500);
  { const r = await p.report(); await reach('right', r, [13.1, 0.95, -12.05]); await p.rest(500, 2); await reach('right', r, [13.1, 0.95, -11.6]); await p.rest(600, 2); toy = await p.report(); }
  check('the punch bag feels your fist', toy.toy === 'PunchBag', `${toy.toy} hand ${toy.right}`);
  await p.shot('toy-bag');
  // The tyre: grab it with your body next to it and you sit in it; the stick swings you, B throws you off.
  await hang(); await p.send('DevTeleport', '8.36,0,6.42,0'); await p.rest(1500);
  { let r = await p.report(); await reach('right', r, [8.36, 1.07, 7.0]); await p.rest(500, 2); await button('right', 'squeeze', 1); await p.rest(900, 3); r = await p.report(); const sat = r.head;
    check('you can sit in the tyre', r.toy === 'TyreSwing seat' && sat[1] > 1.1, `${r.toy} ${sat}`); await button('right', 'squeeze', 0); await p.shot('tyre-seat');
    let far = 0; for (let i = 0; i < 14; i++) { await p.page.evaluate((y) => xr.controllers.left.updateAxes('thumbstick', 0, y), i % 2 ? 1 : -1); await p.rest(700, 6); const h = (await p.report()).head; far = Math.max(far, Math.hypot(h[0] - sat[0], h[2] - sat[2])); if (i === 9) await p.shot('tyre-swinging'); }
    await p.page.evaluate(() => xr.controllers.left.updateAxes('thumbstick', 0, 0)); check('it swings with you in it', far > 0.25, far.toFixed(2));
    await button('right', 'b-button', 1); await p.rest(300, 3); await button('right', 'b-button', 0); await p.rest(1500, 8); r = await p.report(); check('and you can jump off', r.head[1] < 1.15, String(r.head)); }
  await p.page.context().close();
});

// The west wing of the lab: arcade machines, the claw, the band, the tiny lab.
await part('vrlab', async () => {
  const [p, r0] = await putOnHeadset('vrn');
  if (!check('VR starts', r0.vr)) return;
  const { button, reach, put, hang } = handsOf(p);
  const find = async (what) => { await p.send('DevFind', 'obj ' + what); return (await p.report()).found; };
  const stand = async (x, y, z) => { await hang(); await p.send('DevTeleport', `${x},${y},${z},0`); await p.rest(1300, 3); };
  const wave = (q) => p.page.evaluate((q) => { window.swing = q; }, q);
  // A game: take the stick, press, play a bit.
  for (const [i, name, kind] of [[0, 'BANANA RUN', 0], [1, 'MONSTER ROW', 1], [3, 'CONGA', 5]]) {
    await stand(-20.2 - i * 1.7, 0, -18.05);
    const ball = await find(`Cabinet ${kind}/Lever/Ball`);
    if (!check(`machine ${i} has a stick`, !!ball)) continue;
    await stand(ball[0] - 0.12, 0, ball[2] + 0.42);
    // From above, like a person: coming up from under the panel your hand would push you off it.
    await put('right', [ball[0], ball[1] + 0.2, ball[2] + 0.06]); await put('right', ball); await button('right', 'squeeze', 1); await p.rest(400, 3);
    await button('right', 'trigger', 1); await p.rest(300, 3); await button('right', 'trigger', 0); await p.rest(900, 8);
    const r = await p.report();
    check(`machine ${i} plays when you take the stick`, r.toy.startsWith(name), r.toy);
    await p.send('DevTeleport', `${-20.2 - i * 1.7},0,-18.05,180`); await p.rest(500, 2); await p.shot('lab-machine' + i);
    await button('right', 'squeeze', 0);
  }
  // The drums: a finger on the snare, the trigger for the big one, sticks in your fists.
  const kit = await find('DrumKit');
  if (check('there are drums', !!kit)) {
    const at = (x, y, z) => [kit[0] + z, kit[1] + y, kit[2] - x]; // it's turned a quarter
    const seat = at(0, 0, -0.78);
    await stand(seat[0], seat[1], seat[2]);
    let r = await p.report();
    const over = at(-0.30, 0.86, -0.22), skin = at(-0.30, 0.44, -0.22);
    await reach('right', r, over); await p.rest(400, 2); await reach('right', r, skin); await p.rest(500, 2);
    r = await p.report(); check('the snare sounds', r.toy.startsWith('DrumKit'), `${r.toy} hand ${r.right}`);
    await reach('right', r, over); await p.rest(500, 3); await stand(seat[0], seat[1], seat[2]); // reaching pulls you along: sit down again
    await button('left', 'trigger', 1); await p.rest(500, 6);
    r = await p.report(); await button('left', 'trigger', 0); check('the trigger is the big drum', r.kicks > 0, `${r.toy} ${r.kicks}`);
    await p.send('DevTeleport', `${seat},90`); await hang(); await p.page.evaluate(() => { hand('left', -0.22, 1.2, -0.3, [0, 0, 0, 1]); hand('right', 0.22, 1.2, -0.3, [0, 0, 0, 1]); });
    for (const h of ['left', 'right']) await button(h, 'squeeze', 1);
    await p.rest(900, 3); await p.shot('lab-drums'); for (const h of ['left', 'right']) await button(h, 'squeeze', 0);
  }
  // The guitar: take it, left hand on the neck, right hand over the strings.
  { const g = await find('Guitar/Guitar'), g2 = g || await find('Guitar'); await stand(g2[0] - 0.1, 0.36, g2[2] - 0.45);
    await put('right', g2); await button('right', 'squeeze', 1); await p.rest(500, 3); await button('right', 'squeeze', 0);
    let r = await p.report(); check('you can take the guitar', r.toy === 'Guitar taken', `${r.toy} hand ${r.right} guitar ${g2}`);
    await p.page.evaluate(() => hand('left', -0.45, 1.25, -0.28, [0, 0, 0, 1])); await p.rest(600, 3);
    for (let i = 0; i < 8; i++) { await p.page.evaluate((y) => hand('right', 0.06, y, -0.34, [0, 0, 0, 1]), i % 2 ? 1.28 : 0.92); await p.rest(160, 1); }
    r = await p.report(); check('strumming plays a chord', /^Guitar \d/.test(r.toy), r.toy);
    await p.shot('lab-guitar'); await stand(-34, 0, 3); }
  // Hit a Gnash.
  { const w = await find('Whack'); await stand(w[0], 0, w[2] - 0.75); let r;
    for (let i = 0; i < 14; i++) { r = await p.report(); if (/^Whack \d/.test(r.toy)) break; const h = (await find('Whack/Gnash ' + (i % 6))) || [w[0] - 0.42 + (i % 3) * 0.42, 0.8, w[2] + (i % 2 ? 0.2 : -0.17)]; await reach('right', r, [h[0], h[1] + 0.6, h[2]]); await p.rest(250, 1); await reach('right', r, [h[0], h[1] - 0.1, h[2]]); await p.rest(250, 1); }
    check('Whack a Gnash feels your hand', /^Whack \d/.test(r.toy), r.toy); await p.send('DevTeleport', `${w[0]},0,${w[2] - 0.8},0`); await p.rest(500, 2); await p.shot('lab-whack'); }
  { const c = await find('ClawMachine'); await stand(c[0], 0, c[2] - 1); await p.shot('lab-claw'); }
  // The TV: A turns it on, A opens the channel, the stick picks, A plays, B goes back, B turns it off.
  { const s = await find('FlameStick'); if (check('there is a Flame Stick', !!s)) {
    await stand(s[0] - 0.1, 0, s[2] - 0.5); await put('right', [s[0], s[1] + 0.4, s[2]]); await put('right', s); await button('right', 'squeeze', 1); await p.rest(400, 3);
    let r = await p.report(); check('you can pick up the Flame Stick', / held/.test(r.tv), `${r.tv} hand ${r.right} stick ${s}`);
    const press = async (b) => { await button('right', b, 1); await p.rest(250, 3); await button('right', b, 0); await p.rest(250, 3); return (await p.report()).tv; };
    const look = async (name) => { await p.page.evaluate(() => hand('right', 0.22, 1.25, -0.35, [0, 0, 0, 1])); await p.send('DevTeleport', '-10.4,0,-2.5,90'); await p.rest(700, 3); await p.shot(name); };
    let tv = await press('a-button'); check('A turns the TV on', tv.startsWith('Channels'), tv); await p.rest(1500, 4); await look('lab-tv');
    tv = await press('a-button'); check('A opens the channel', /^Profile 0 held feed 7/.test(tv), tv); await p.rest(1500, 4);
    await p.page.evaluate(() => xr.controllers.right.updateAxes('thumbstick', 1, 0)); await p.rest(300, 3); await p.page.evaluate(() => xr.controllers.right.updateAxes('thumbstick', 0, 0)); await p.rest(300, 3);
    tv = (await p.report()).tv; check('the stick picks the next video', tv.startsWith('Profile 1'), tv); await look('lab-tv-page');
    tv = await press('a-button'); check('A opens a video', tv.startsWith('Video 1'), tv); await look('lab-tv-video');
    tv = await press('b-button'); check('B leaves the video', tv.startsWith('Profile 1'), tv);
    tv = await press('b-button'); check('B turns the TV off', tv.startsWith('Off'), tv);
    await button('right', 'squeeze', 0); } }
  // The camera on its pedestal: pictures, a video, and it floats.
  { await p.send('DevTeleport', '-9.0,0.1,12.3,-25'); await p.rest(1500); await p.shot('lab-camera-stand');
    await p.send('DevCam', 'here'); await p.rest(2500); await p.shot('lab-camera');
    await p.send('DevIsle', 'press VIDEO'); await p.rest(500); await p.send('DevIsle', 'press BACK'); await p.rest(1500); await p.shot('lab-camera-selfie');
    const saved = () => p.page.evaluate(() => (window.boscisSaved || []).map((x) => x.name.split('.').pop() + ' ' + x.size));
    await p.send('DevCam', 'shutter'); for (let i = 0; i < 20 && !(await saved()).length; i++) await p.rest(1000);
    let s = await saved(); check('the camera saves a picture', s.some((x) => x.startsWith('jpg') && +x.split(' ')[1] > 20000), s.join(', '));
    await p.send('DevIsle', 'press PHOTO'); await p.rest(500); await p.send('DevIsle', 'press MY EYES'); await p.rest(300); await p.send('DevCam', 'shutter'); await p.rest(6000); await p.shot('lab-camera-filming');
    const c = (await p.report()).cam; check('it films', /rec$/.test(c) && +c.split(' ')[1] > 2, c);
    await p.send('DevCam', 'shutter'); for (let i = 0; i < 20 && (await saved()).length < 2; i++) await p.rest(1000);
    s = await saved(); check('and saves the video', s.some((x) => /^(webm|mp4)/.test(x) && +x.split(' ')[1] > 5000), s.join(', '));
    await p.send('DevIsle', 'press PUT AWAY'); await p.rest(500);
    // Motion blur: turn on the spot
    await p.send('DevBlur', 2); let most = 0;
    for (let i = 0; i < 8; i++) { await p.page.evaluate((i) => { const a = i * 2.4; xr.quaternion.set(0, Math.sin(a / 2), 0, Math.cos(a / 2)); }, i); await p.rest(0, 1); if (i === 4) await p.shot('lab-blur'); most = Math.max(most, (await p.report()).blur); }
    check('turning your head smears the picture', most > 0, `${most}`); await p.send('DevBlur', 0); await p.page.evaluate(() => xr.quaternion.set(0, 0, 0, 1)); }
  // The stage: synth, bass, trumpet
  await p.send('DevTeleport', '-29.6,0.1,11.2,270'); await p.rest(1500); await p.shot('lab-stage');
  // The tiny lab with the tiny you in it.
  { await stand(-43.5, 0, -0.6); const t = (await find('Trophies/TinyLab')) || [-43.5, 0.6, 0.2]; await stand(t[0], 0, t[2] - 0.75); await p.page.evaluate(() => { hand('left', -0.4, 1.1, 0.1, [0, 0, 0, 1]); hand('right', 0.4, 1.1, 0.1, [0, 0, 0, 1]); }); await p.rest(1200, 4); await p.shot('lab-tiny');
    const me = await find('Trophies/TinyLab/Folk'); check('you are in the tiny lab too', !!me, `${me}`); }
  await p.page.context().close();
});

// A monster that stands still in the Sandbox. Take it apart with your hands. (vrbeasts:0 to :4 are one each)
await part('vrbeasts', async () => {
  const [p, r0] = await putOnHeadset('vrb');
  if (!check('VR starts', r0.vr)) return;
  const { button, reach } = handsOf(p);
  await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox in VR', (x) => x.mode >= 0 && x.map === 'town'); await p.send('DevSkip'); await p.rest(1200);
  await p.send('DevSafe', 1);
  const beast = (x) => x.monsters[0];
  const rip = async (limb, pull) => { // pull: which way, for every seventh of it
    await p.send('DevLimb', limb);
    let r = await p.report();
    if (!r.found) return r;
    const from = r.found, side = limb.endsWith('L') ? 1 : -1;
    await button('right', 'squeeze', 0);
    await reach('right', r, from); await p.rest(500);
    await button('right', 'squeeze', 1); await p.rest(500);
    for (let i = 1; i <= 7; i++) { const w = pull || [side * 0.05, 0, -0.09]; await reach('right', r, [from[0] + w[0] * i, from[1] + w[1] * i, from[2] + w[2] * i]); await p.rest(150, 1); }
    await p.rest(900);
    r = await p.report();
    return r;
  };
  for (const [name, kind, z] of share('vrbeasts', 5)([['Brute', 0, 14.9], ['Gnash', 9, 14.85], ['Sporeback', 11, 14.95], ['Shard', 12, 14.9], ['Cinder', 13, 14.9]])) {
    await p.page.evaluate(() => { hand('left', -0.3, 1.3, -0.2, [0, 0, 0, 1]); hand('right', 0.3, 1.3, -0.2, [0, 0, 0, 1]); });
    await p.send('DevTeleport', '0,0,14,0'); await p.send('DevBeast', `${kind},0,0,${z},180`); await p.rest(1800);
    let r = await p.report();
    if (!check(`a ${name} stands there`, r.monsters.length === 1 && beast(r)[0] === name, JSON.stringify(r.monsters))) return;
    await p.shot(`beast-${name}`);
    r = await rip('Head');
    check(`${name}: its head stays on while it's strong`, beast(r)[3] === 0 && !beast(r)[4], JSON.stringify(r.monsters));
    r = await rip('ArmL'); await p.shot(`beast-${name}-arm`);
    check(`${name}: an arm comes off, and it's in your hand`, beast(r)[3] !== 0 && !beast(r)[4] && r.parts === 1 && r.holding, `${JSON.stringify(r.monsters)} ${r.parts} parts`);
    r = await rip('ArmR'); if (r.parts < 2) r = await rip('ArmR'); // (it slipped out of your hand: once more)
    const both = beast(r)[3];
    check(`${name}: the other one too`, r.parts >= 2, `${both} ${r.parts} parts`);
    await p.rest(600); await p.shot(`beast-${name}-armless`);
    r = await rip('Head'); await p.rest(1500); await p.shot(`beast-${name}-headless`);
    if (name === 'Shard' || name === 'Cinder') { // stone and ice fall to pieces
      check(`${name}: now its head, and it falls to pieces`, r.monsters.length === 0 && r.parts >= 5, `${JSON.stringify(r.monsters)} ${r.parts} parts`);
      await button('right', 'squeeze', 0); continue;
    }
    check(`${name}: now its head, and that's the end of it`, beast(r)[3] !== both && beast(r)[4] === 1, JSON.stringify(r.monsters));
    await button('right', 'squeeze', 0); await p.rest(2500); await p.shot(`beast-${name}-down`);
    const lying = beast(await p.report());
    check(`${name}: the body stays on the ground`, lying && lying[1][1] > -0.5 && lying[1][1] < 2, JSON.stringify(lying));
    // Pulled across, a leg only bends at the hip: it has to go away from the body. How it lies is different every time, so like you would: one way, then another.
    for (const [leg, side, up, on] of [['LegL', 0.05, 0.08, 0], ['LegR', 0.05, 0.08, 0], ['LegL', 0.04, 0.05, -0.1], ['LegR', 0.04, 0.05, -0.1], ['LegL', 0.11, 0.05, 0], ['LegR', 0.11, 0.05, 0], ['LegL', 0.02, 0.06, 0.1], ['LegR', 0.02, 0.06, 0.1]]) {
      await button('right', 'squeeze', 0); await p.send('DevLimb', leg); let q = await p.report(); const at = q.found;
      // It fell over there, out of reach? Go to it, like you would.
      if (at) { const d = Math.hypot(at[0] - q.head[0], at[2] - q.head[2]);
        if (d > 1) { const k = (d - 0.7) / d; await p.send('DevTeleport', `${q.head[0] + (at[0] - q.head[0]) * k},0,${q.head[2] + (at[2] - q.head[2]) * k},0`); await p.rest(900, 3); } }
      const out = at ? Math.sign(at[0] - lying[1][0]) || 1 : 1;
      r = await rip(leg, [out * side, up, on]);
      if (beast(r)[3] !== lying[3]) { console.log(`      ${leg} came off, pulled ${[out * side, up, on]} from ${at}`); break; }
    }
    check(`${name}: a dead one still comes apart`, beast(r)[3] !== lying[3], JSON.stringify(r.monsters));
    check(`${name}: and its body stays where it was`, Math.hypot(beast(r)[1][0] - lying[1][0], beast(r)[1][2] - lying[1][2]) < 1.5, `${lying[1]} -> ${beast(r)[1]}`);
    await p.shot(`beast-${name}-leg`);
    await button('right', 'squeeze', 0);
    await p.send('DevMode', 'Sandbox,town'); await p.rest(1000); await p.until('again', (x) => x.mode >= 0 && x.monsters.length === 0); await p.send('DevSkip'); await p.rest(1000);
  }
  await p.page.context().close();
});

// Russian Roulette: pick the gun up, hold it to your own head, pull.
await part('vrroulette', async () => {
  const [p, r0] = await putOnHeadset('vrr');
  if (!check('VR starts', r0.vr)) return;
  const { button } = handsOf(p);
  await p.page.evaluate(() => { hand('left', -0.3, 1.2, -0.2, [0, 0, 0, 1]); hand('right', 0.3, 1.2, -0.2, [0, 0, 0, 1]); });
  await p.send('DevMode', 'RussianRoulette,saloon'); await p.until('roulette starts', (x) => x.mode >= 0 && x.map === 'saloon'); await p.send('DevSkip');
  let r = await p.until("it's your turn", (x) => x.myTurn && x.revolver || x.dead, 150000);
  if (r.myTurn) {
    await p.rest(1800); r = await p.report(); await p.shot('roulette-turn');
    // You sit facing the table, whichever way that is: turn the world into the headset's.
    const [hx, , hz] = r.head, [gx, , gz] = r.revolver, yaw = Math.atan2(-hx, -hz);
    const local = (at) => { const dx = at[0] - hx, dz = at[2] - hz; return [dx * Math.cos(yaw) - dz * Math.sin(yaw), at[1] - r.head[1] + 1.5, -(dx * Math.sin(yaw) + dz * Math.cos(yaw))]; };
    const g = local(r.revolver);
    await p.page.evaluate(([x, y, z]) => hand('right', x, y, z, [0, 0, 0, 1]), g); await p.rest(700);
    await button('right', 'squeeze', 1); await p.rest(900);
    r = await p.report(); await p.shot('roulette-gun');
    check('you pick the revolver up', r.gun === 'Revolver', `${r.tool} ${r.gun} gun at ${g} (${gx},${gz})`);
    // The barrel to your temple: hand right of your head, turned to the left.
    await p.page.evaluate(() => hand('right', 0.34, 1.5, 0.02, [0, 0.7071, 0, 0.7071])); await p.rest(900); await p.shot('roulette-own-head');
    await button('right', 'trigger', 1); await p.rest(700); await button('right', 'trigger', 0); await p.rest(1500);
    r = await p.report();
    check('you pull the trigger: a blank or the end', r.dead || r.gun === 'Revolver', `dead ${r.dead} gun ${r.gun}`);
    await p.shot('roulette-pulled');
  } else check("it's your turn at some point", r.dead, 'the gun never came');
  await p.page.context().close();
});

// War, with a headset on: pick what you are, thirty monkeys, a horse, a bow, the flags, and how it ends for you.
await part('vrwar', async () => {
  const [p, r0] = await putOnHeadset('vrw');
  if (!check('VR starts', r0.vr)) return;
  const { button } = handsOf(p);
  const pose = (ly, lz, ry, rz, lx = -0.25, rx = 0.25) => p.page.evaluate(([ly, lz, ry, rz, lx, rx]) => { hand('left', lx, ly, lz, [0, 0, 0, 1]); hand('right', rx, ry, rz, [0, 0, 0, 1]); }, [ly, lz, ry, rz, lx, rx]);
  const state = (r) => { const [score, red, blue, cls, horse, alive, far] = (r.job || '').split(',').map(Number); return { red: Math.floor(score / 1000), blue: score % 1000, flags: [red, blue], cls, horse, alive, far }; };
  for (const map of share('vrwar', 6)(['war_japan', 'war_trench', 'war_ancient', 'war_castle', 'war_beach', 'war_desert'])) {
    await pose(1.3, -0.35, 1.3, -0.35);
    await p.send('DevMode', 'War,' + map);
    let r = await p.until(`war on ${map}`, (x) => x.map === map && x.mode >= 0 && x.phase === 'Countdown', 120000);
    await p.rest(2500); await p.shot(`${map}-pick`);
    r = await p.report();
    check('fifteen against fifteen', r.actors === 30, `${r.actors} actors`);
    await p.send('DevWar', 'class 1'); await p.rest(1200);
    r = await p.report(); check('you are what you picked', state(r).cls === 1, r.job);
    await p.send('DevSkip'); r = await p.until('the war is on', (x) => x.phase === 'Playing', 60000);
    await p.send('DevSafe', 1); await p.rest(1500); await p.shot(`${map}-camp`);
    // The bow: hold it out, take the string with the other hand, pull, let go. (On the trench map class 1 has a machine gun: the same just shoots.)
    await pose(1.42, -0.5, 1.42, -0.45, 0.02, 0.05); await p.rest(400); await button('right', 'trigger', 1); await p.rest(400);
    await pose(1.42, -0.5, 1.42, -0.1, 0.02, 0.05); await p.rest(700, 3); await p.shot(`${map}-aim`); await button('right', 'trigger', 0); await p.rest(500, 2);
    if (map === 'war_ancient') {
      await p.send('DevWar', 'class 0'); r = await p.until('a horse under you', (x) => x.ride && state(x).horse === 1, 30000);
      check('you sit on your horse', !!r.ride, JSON.stringify(r.ride)); await p.rest(900); await p.shot(`${map}-horse`);
      const from = r.head; await button('right', 'trigger', 1); await p.rest(3500, 12); r = await p.report(); await p.shot(`${map}-gallop`); await button('right', 'trigger', 0);
      check('and it runs', Math.hypot(r.head[0] - from[0], r.head[2] - from[2]) > 6, `${from} -> ${r.head}`);
      await button('right', 'b-button', 1); await p.rest(300, 3); await button('right', 'b-button', 0); await p.rest(1200);
    }
    for (let i = 0; i < 6; i++) {
      await p.rest(9000, 6);
      const views = { war_castle: ['0,2,-12,0', '-34,3,-10,330', '30,4,-14,30'], war_beach: ['0,2,-40,0', '0,6,22,180', '34,6,24,190'], war_desert: ['0,1.5,-12,0', '-36,1.5,-10,350', '30,1.5,10,140'], war_japan: ['2,2,-9,0', '-30,3,-9,300', '30,3,9,190'], war_trench: ['0,1.5,-9,0', '-30,1.5,-9,300', '30,1.5,9,190'], war_ancient: ['0,1.5,-12,0', '-36,1.5,-10,310', '34,1.5,10,190'] };
      if (i % 2 === 0) { await p.send('DevTeleport', views[map][i / 2]); await p.rest(1200); }
      await p.shot(`${map}-battle-${i}`);
    }
    r = await p.report(); const s = state(r);
    check('monkeys fall, and that costs tickets', s.red < 200 || s.blue < 200, r.job);
    console.log(`      ${r.job}  fps ${r.fps}`);
    await p.send('DevWar', 'flag 1'); r = await p.until('the flag is yours', (x) => state(x).flags[0] + state(x).flags[1] > 0, 20000); await p.shot(`${map}-flag`);
    // How it ends for you: five seconds, in the snow.
    await p.send('DevSafe', 0); await p.send('DevWar', 'die');
    r = await p.until('the film of your end', (x) => x.film, 30000);
    for (let i = 0; i < 7 && (await p.report()).film; i++) { await p.shot(`${map}-fall-${i}`); await p.rest(150, 1); }
    r = await p.until("you're back at the camp", (x) => !x.film && !x.dead, 120000); check('back on your feet', !r.dead && !r.film, `dead ${r.dead}`); await p.rest(1200); await p.shot(`${map}-again`);
    await p.send('DevWar', 'end'); r = await p.until('it ends', (x) => x.phase === 'Over' || x.map === 'hub', 60000); await p.shot(`${map}-over`);
    check('the war can be won', r.phase === 'Over' || r.map === 'hub', r.phase);
    await p.send('DevHub'); await p.until('back', (x) => x.map === 'hub' && x.mode < 0, 60000);
  }
  await p.page.context().close();
});

// The new team modes, with your hands: a rope up a wall, boards that break (and walls that don't), the bombs, the hostage, an agent, the monster's helper.
await part('vrteams', async () => {
  const [p, r0] = await putOnHeadset('vrt');
  if (!check('VR starts', r0.vr)) return;
  const { button } = handsOf(p);
  const stick = (w, x, y) => p.page.evaluate(([w, x, y]) => xr.controllers[w].updateAxes('thumbstick', x, y), [w, x, y]);
  const pose = (ly, lz, ry, rz, rx = 0.22) => p.page.evaluate(([ly, lz, ry, rz, rx]) => { hand('left', -0.22, ly, lz, [0, 0, 0, 1]); hand('right', rx, ry, rz, [0, 0, 0, 1]); }, [ly, lz, ry, rz, rx]);
  const job = (r) => { const [kind, stage, round, won, lead, done] = (r.job || '0,0,0,0:0,0,0').split(','); return { kind: +kind, stage: +stage, round: +round, won, lead: +lead, done: +done }; };
  const which = share('vrteams', 3)(['bomb', 'hostage', 'agent']);
  await p.send('DevUnlock');
  for (const kind of ['bomb', 'hostage']) {
    if (!which.includes(kind)) continue;
    await pose(1.3, -0.35, 1.3, -0.35);
    await p.send('DevMode', kind === 'bomb' ? 'Siege,school' : 'Siege,town');
    await p.until('siege is there', (x) => x.mode >= 0 && x.phase === 'Countdown', 90000);
    await p.rest(1500); await p.shot('siege-vote');
    await p.send('DevVote', kind);
    let r = await p.until('the first round', (x) => x.phase === 'Playing' && job(x).stage >= 1, 60000);
    check(`you voted for ${kind}`, job(r).kind === (kind === 'bomb' ? 1 : 2), r.job);
    await p.send('DevSafe', 1);
    await p.rest(1500); await p.shot(`siege-${kind}-start`);
    const attack = r.team === 0;
    console.log(`      you ${attack ? 'attack' : 'defend'}, ${r.boards} boards up`);
    check('there are boards up, a lot of them', r.boards >= 8, String(r.boards));
    if (kind === 'hostage' && !attack) {
      await p.send('DevGo', 'siege'); await p.rest(900); await p.shot('siege-hostage');
    }
    r = await p.until('the attack', (x) => job(x).stage === 2, 600000); // half a minute in the game: a slow test machine takes many minutes for that
    if (attack && kind === 'bomb') {
      await p.send('DevGo', 'siege'); await p.rest(700); await p.shot(`siege-${kind}-there`);
      await pose(0.95, -0.45, 0.95, -0.45);
      let most = 0; for (let i = 0; i < 30 && most < 0.3; i++) { await p.send('DevGo', 'siege'); await p.rest(400, 1); r = await p.report(); most = Math.max(most, job(r).done); if (job(r).stage !== 2) break; }
      check('hands on a bomb switch it off, bit by bit', most > 0.1 || job(r).stage === 3, r.job); await p.shot('siege-bomb-off');
    }
    // Boards break, the wall next to them doesn't. (Both bombs off? Then a new round starts in a moment, with you somewhere else.)
    await p.send('DevGo', 'time'); await p.rest(300, 2); r = await p.report();
    if (job(r).stage > 2 || job(r).stage < 1) { await p.until('the next round', (x) => job(x).stage === 2, 600000); await p.send('DevGo', 'time'); await p.rest(1500); }
    await p.send('DevGo', 'wall'); await p.rest(1200); await p.shot(`siege-${kind}-boards`);
    const before = (await p.report()).broken;
    await pose(1.2, -0.3, 1.35, -0.45); await p.rest(500);
    for (let i = 0; i < 5; i++) { await button('right', 'trigger', 1); await p.rest(350, 2); await button('right', 'trigger', 0); await p.rest(250, 1); }
    r = await p.report(); await p.shot(`siege-${kind}-shot`);
    check('shooting breaks the boards', r.broken > before, `${before} -> ${r.broken}`);
    // Put your hands on the hole you made: a defender nails it up again, an attacker can't.
    if (!attack) { const m0 = r.mended; await p.send('DevGo', 'wall'); await p.rest(600);
      for (let i = 0; i < 10 && r.mended === m0; i++) { await pose(1.2, -0.3, 1.2 + (i % 3) * 0.12, -0.3); await p.rest(200, 1); await pose(1.2, -0.3, 1.2 + (i % 3) * 0.12, -0.75, 0.22 - (i % 4) * 0.12); await p.rest(250, 1); r = await p.report(); }
      check('a defender nails boards back up', r.mended > m0, `${m0} -> ${r.mended}`); await p.shot(`siege-${kind}-mended`); }
    check('and nothing else on the map', r.bites === 0 && r.downs === 0, `${r.bites} ${r.downs}`);
    if (attack || kind === 'bomb') {
      if (attack) {
        if (kind === 'hostage') { await p.send('DevGo', 'siege'); await p.rest(700); await p.shot(`siege-${kind}-there`); }
      }
      if (kind === 'hostage') {
        // (A round that just ended? Then it starts with hiding them again: wait until you're the one who looks for them.)
        // The match may well be over before it's your turn: then another one, until you are.
        for (let i = 0; i < 6; i++) {
          r = await p.wait('you look for them, or it is over', (x) => x.map === 'hub' || job(x).stage === 2 && x.team === 0, 900000);
          if (r.map !== 'hub') break;
          await p.send('DevMode', 'Siege,town'); await p.until('siege once more', (x) => x.mode >= 0 && x.phase === 'Countdown', 90000);
          await p.send('DevVote', kind); await p.until('the first round once more', (x) => x.phase === 'Playing' && job(x).stage >= 1, 60000); await p.send('DevSafe', 1);
        }
        check('you look for them', job(r).stage === 2 && r.team === 0, r.job);
        await p.send('DevGo', 'time'); await pose(1.15, -0.4, 1.15, -0.4);
        for (let i = 0; i < 12 && job(r).lead !== 1 && job(r).stage === 2; i++) { await p.send('DevGo', 'siege'); await p.rest(500, 1); r = await p.report(); }
        check('touch the hostage and they come along', job(r).lead === 1 || job(r).stage === 3, r.job); await p.shot('siege-hostage-follows');
      }
    }
    if (kind === 'bomb') {
      // A rope up a wall.
      r = await p.report();
      if (r.team === 0 && job(r).stage === 2) {
        await p.send('DevGo', 'start'); await p.rest(600);
        for (const spot of ['0,0,-19,0', '0,0,-19,180']) {
          await p.send('DevTeleport', spot); await p.rest(700); await button('right', 'a-button', 1); await p.rest(250, 2); await button('right', 'a-button', 0); await p.rest(400, 1);
          r = await p.report(); if (r.roping) break;
        }
        await p.shot('siege-rope');
      }
    }
    // The bots play it to the end by themselves.
    await p.send('DevHub'); await p.until('back in the hub', (x) => x.map === 'hub');
  }
  if (which.includes('agent')) {
    await pose(1.2, -0.3, 1.2, -0.3);
    await p.send('DevMode', 'Agent,town');
    await p.until('agent is there', (x) => x.mode >= 0 && x.phase === 'Countdown', 90000); await p.send('DevSkip');
    let r = await p.until('it starts', (x) => x.phase === 'Playing', 60000);
    await p.rest(2500); await p.shot('agent-start');
    r = await p.report();
    check('nothing in your hand yet, a crowd around you', r.tool === 'Hands' && r.actors >= 13, `${r.tool} ${r.actors}`);
    const of = (x) => (x.job || '0,0,0,-1').split(',').map(Number); // heat, team, score, mark
    check('you have a target', of(r)[3] >= 0, r.job);
    await p.send('DevGo', 'mark'); await p.rest(600); await p.shot('agent-target');
    await p.send('DevGun', 14); await p.rest(600);
    let high = 1.28; // the hand as high as the target's chest: they sit, stand and lie about
    for (let i = 0; i < 24 && of(r)[2] < 1; i++) {
      if (r.gun !== 'Silenced') await p.send('DevGun', 14); // (a guard got you: you start again with it on your hip)
      await p.send('DevGo', 'mark'); await p.rest(150, 1); r = await p.report();
      if (r.found && r.right) high = Math.max(0.85, Math.min(1.5, high + r.found[1] - r.right[1] - 0.04));
      await pose(1.2, -0.3, high, -0.4, 0); await p.rest(120, 1);
      await button('right', 'trigger', 1); await p.rest(200, 1); await button('right', 'trigger', 0); await p.rest(200, 1); r = await p.report();
    }
    await p.shot('agent-shot');
    check('you take your target out', of(r)[2] >= 1, r.job);
    let hot = 0; for (let i = 0; i < 16 && hot < 60; i++) { if (r.gun !== 'Silenced') await p.send('DevGun', 14); await p.send('DevGo', 'guard'); await p.rest(400, 1); r = await p.report(); hot = Math.max(hot, of(r)[0], of(r)[1]); }
    check('a gun in front of a guard is a bad idea', hot > 30, `${hot} ${r.job}`); await p.shot('agent-guard');
    await p.send('DevHub'); await p.until('back in the hub', (x) => x.map === 'hub');
    // The monster's helper: point at somebody, and taze them.
    await p.send('DevMode', 'Helper,school');
    await p.until('helper is there', (x) => x.mode >= 0 && x.phase === 'Countdown', 90000); await p.send('DevSkip');
    r = await p.until('it starts', (x) => x.phase === 'Playing', 60000); await p.send('DevSafe', 1);
    check('you have a taser', r.gun === 'Taser', `${r.tool} ${r.gun}`);
    await p.send('DevGo', 'prey'); await p.rest(500); await pose(1.2, -0.3, 1.28, -0.4); await p.rest(300);
    await button('right', 'a-button', 1); await p.rest(300, 2); await button('right', 'a-button', 0); await p.rest(300, 1); await p.shot('helper-ping');
    await p.send('DevGo', 'prey'); await p.rest(250, 1);
    await button('right', 'trigger', 1); await p.rest(200, 1); await p.shot('helper-taser'); await button('right', 'trigger', 0);
    r = await p.report(); check('the helper plays', r.phase === 'Playing' || r.phase === 'Over', r.phase);
  }
  await p.page.context().close();
});

// Sandbox with the vote on: every building breaks. Holes where you shoot, and whole houses come down.
await part('smash', async () => {
  const [p, r0] = await putOnHeadset('vrs');
  if (!check('VR starts', r0.vr)) return;
  const { button } = handsOf(p);
  await p.page.evaluate(() => { hand('left', -0.22, 1.3, -0.3, [0, 0, 0, 1]); hand('right', 0.22, 1.35, -0.45, [0, 0, 0, 1]); });
  await p.send('DevRule', '4,0'); await p.rest(500);
  await p.send('DevRule', '4,1'); await p.rest(500);
  await p.send('DevMode', 'Sandbox,glasgow'); await p.until('Duke Street', (x) => x.mode >= 0 && x.map === 'glasgow' && x.phase !== 'Over', 120000); await p.send('DevSkip'); await p.send('DevSafe', 1); await p.rest(2500);
  const spot = (await p.report()).head;
  console.log('      standing at ' + spot);
  // Straight across the street: whichever way there's a wall.
  await p.send('DevGun', 3); await p.rest(600);
  let r = await p.report();
  for (const yaw of [0, 180]) {
    await p.send('DevTeleport', `${spot[0]},${spot[1] - 0.6},${spot[2]},${yaw}`); await p.rest(700); await p.shot('smash-before-' + yaw);
    for (let i = 0; i < 3; i++) { await button('right', 'trigger', 1); await p.rest(400, 2); await button('right', 'trigger', 0); await p.rest(900, 2); }
    r = await p.report(); await p.shot('smash-holes-' + yaw);
  }
  check('a shotgun takes chunks out of a wall', r.bites > 0, `${r.bites} holes, slowest ${r.wreckMs} ms`);
  // A house: one bang after the other along its front.
  const downs = r.downs;
  for (const dz of [9, 11, 13, -9, -11, -13]) {
    for (const dx of [-3, 0, 3, 6]) { await p.send('DevSmash', `${spot[0] + dx},${spot[1] + 0.6},${spot[2] + dz},3.4`); await p.rest(150, 1); }
    r = await p.report(); if (r.downs > downs) break;
  }
  await p.rest(300, 1); await p.shot('smash-falling'); await p.rest(600, 2); await p.shot('smash-falling-2'); await p.rest(4000); await p.shot('smash-rubble');
  r = await p.report();
  check('a house comes down', r.downs > downs, `${r.downs} down, ${r.bites} holes, slowest ${r.wreckMs} ms, fps ${r.fps}`);
  // The bomber's bomb, on the roof of a house, and this time we look at it: one is enough for a normal house.
  await p.send('DevClock', 0); await p.send('DevMode', 'Sandbox,town'); await p.until('the town', (x) => x.mode >= 0 && x.map === 'town' && x.phase !== 'Over', 120000); await p.send('DevSkip'); await p.send('DevSafe', 1); await p.send('DevClock', 0); await p.rest(2000);
  await p.send('DevBomb', ''); r = await p.report();
  if (check('there is a house to bomb', !!r.found, JSON.stringify(r.found))) {
    const [hx, hy, hz] = r.found, [px, py, pz] = r.head, far = Math.hypot(px - hx, pz - hz) || 1, d = 17, ex = hx + (px - hx) / far * d, ez = hz + (pz - hz) / far * d;
    await p.send('DevTeleport', `${ex},0.1,${ez},${Math.atan2(hx - ex, hz - ez) * 180 / Math.PI}`); await p.send('DevLook', -6); await p.rest(1500); await p.shot('bomb-before');
    const before = r.downs, bang = r.booms;
    await p.send('DevBomb', `${hx},${hy + 6},${hz}`);
    for (let i = 0; i < 60 && r.downs === before; i++) { await p.rest(150, 1); r = await p.report(); }
    for (let i = 1; i <= 4; i++) { await p.shot('bomb-falling-' + i); await p.rest(250, 1); }
    await p.rest(3500, 2); await p.shot('bomb-rubble'); r = await p.report();
    check('one bomb on the roof brings the house down', r.booms > bang && r.downs > before, `booms ${bang} -> ${r.booms}, down ${before} -> ${r.downs}, slowest ${r.wreckMs} ms`);
  }
  // Everywhere else shooting at walls does nothing at all.
  await p.send('DevMode', 'PvP,glasgow'); await p.until('PvP', (x) => x.mode >= 0 && x.mode !== r.mode && x.map === 'glasgow', 120000); await p.send('DevSkip'); await p.send('DevSafe', 1); await p.rest(1500);
  await p.send('DevGun', 3); await p.rest(500); const b = (await p.report()).bites;
  for (let i = 0; i < 3; i++) { await button('right', 'trigger', 1); await p.rest(400, 2); await button('right', 'trigger', 0); await p.rest(700, 1); }
  check('not outside the Sandbox', (await p.report()).bites === b, `${b}`);
  await p.page.context().close();
});

// You against people in VR: tearing them apart as a monster, holes that go right through, the sniper's scope.
// The bigger you are, the faster and bouncier: one and the same leap as a monkey and as monsters of all sizes.
await part('vrleap', async () => {
  const [p, r0] = await putOnHeadset('vrl');
  if (!check('VR starts', r0.vr)) return;
  await p.send('DevUnlock');
  const pose = (y, z) => p.page.evaluate(([y, z]) => { hand('left', -0.25, y, z, [0, 0, 0, 1]); hand('right', 0.25, y, z, [0, 0, 0, 1]); }, [y, z]);
  const leaps = [];
  for (const [name, kind, size] of [['monkey', -1, 1], ['Crawler', 1, 0.85], ['Gnash', 9, 1.35], ['Brute', 0, 1.85]]) {
    if (kind >= 0) await p.send('DevMonster', kind);
    await pose(1.4, -0.4);
    // Somewhere flat, where nobody shoots you halfway.
    const [mode, map, spot, floor] = kind < 0 ? ['Sandbox', 'town', '20,-0.2,-14,0', -0.2] : ['BeTheMonster', 'parkinglot', '0,0,-10,0', 0];
    await p.send('DevMode', `${mode},${map}`);
    await p.until(`you're a ${name}`, (x) => x.mode >= 0 && x.map === map && x.look === kind, 60000);
    await p.send('DevSkip'); await p.send('DevSafe', 1); await p.send('DevTeleport', spot); await p.rest(1200);
    const from = await p.report();
    check(`${name}: your eyes are where they belong`, Math.abs(from.head[1] - floor - 0.6 * size) < 0.08, `${from.head}`);
    // Leaning on the ground: the palm lies on it, not in it.
    const palm = 0.02 * { monkey: 1, Crawler: 0.95, Gnash: 1.7, Brute: 2.9 }[name];
    await pose(0.8, -0.35); await p.rest(900);
    const lean = await p.report();
    check(`${name}: your palm lies on the ground, not in it`, Math.abs(lean.left[1] - floor - palm) < 0.02, `${(lean.left[1] - floor).toFixed(3)} (${palm.toFixed(3)})`);
    await p.shot('lean-' + name);
    await pose(1.4, -0.4); await p.rest(900);
    await p.send('DevFrames', 36);
    // Down and back in a quarter of a second, then let go.
    await pose(1.0, -0.5); await p.rest(1, 2);
    await p.page.evaluate(() => { const s = []; for (let i = 1; i <= 9; i++) s.push([1.0 - 0.055 * i, -0.5 + 0.055 * i]); s.push([1.4, -0.2]); window.swing = s; });
    let top = from.head[1], e = from;
    const start = (await p.report()).frame;
    for (let i = 0; i < 40; i++) {
      await p.rest(1, 1); e = await p.report(); top = Math.max(top, e.head[1]);
      if (i === 5) await p.shot('leap-' + name);
      if (e.frame > start + 14 && e.head[1] < from.head[1] + 0.05) break; // back on the ground
    }
    console.log(`      in the air for ${((e.frame - start - 10) / 36).toFixed(2)} s`);
    await p.send('DevFrames', 0);
    leaps.push({ name, up: top - from.head[1], far: e.head[2] - from.head[2], fast: e.topSpeed });
    console.log(`      ${name}: ${leaps[leaps.length - 1].up.toFixed(2)} m up, ${leaps[leaps.length - 1].far.toFixed(2)} m far, top speed ${e.topSpeed}`);
  }
  const [monkey, crawler, gnash, brute] = leaps;
  check('a monkey leaps', monkey.up > 0.2 && monkey.far > 0.8, JSON.stringify(monkey));
  check('the bigger, the bouncier', crawler.up < gnash.up && gnash.up < brute.up && brute.up > monkey.up * 1.6, leaps.map((l) => `${l.name} ${l.up.toFixed(2)}`).join(', '));
  check('the bigger, the faster', crawler.far < gnash.far && gnash.far < brute.far && brute.far > monkey.far * 2, leaps.map((l) => `${l.name} ${l.far.toFixed(2)}`).join(', '));
});

// Boots and skis instead of hands.
await part('vrsport', async () => {
  const [p, r0] = await putOnHeadset('vrs');
  if (!check('VR starts', r0.vr)) return;
  const which = share('vrsport', 2)(['football', 'skiing']);
  const button = (w, b, v) => p.page.evaluate(([w, b, v]) => xr.controllers[w].updateButtonValue(b, v), [w, b, v]);
  const stick = (w, x, y) => p.page.evaluate(([w, x, y]) => xr.controllers[w].updateAxes('thumbstick', x, y), [w, x, y]);
  const pose = (y, z, turn = 0) => p.page.evaluate(([y, z, a]) => { for (const [h, x] of [['left', -0.18], ['right', 0.18]]) hand(h, x, y, z, [0, Math.sin(-a / 2), 0, Math.cos(a / 2)]); }, [y, z, turn * Math.PI / 180]);
  const go = async (n, ok) => { let r; const f0 = (await p.report()).frame; do { await p.rest(40, 1); r = await p.report(); } while (!ok(r) && r.frame - f0 < n); return r; };
  await p.send('DevUnlock');
  if (which.includes('football')) {
    await pose(0.95, -0.25);
    await p.send('DevMode', 'Football,stadium');
    let r = await p.until('football starts', (x) => x.mode >= 0 && x.map === 'stadium' && x.ball, 90000);
    await p.rest(1500);
    r = await p.report();
    check('you wear boots', r.shoes === 'Boots', r.shoes);
    await pose(0.7, -0.25); await p.rest(800);
    r = await p.report();
    check('boots stand on the grass, not in it', Math.abs(r.left[1] - 0.052) < 0.03 && Math.abs(r.right[1] - 0.052) < 0.03, `${r.left} ${r.right}`);
    await p.shot('football-start');
    await pose(1.1, -0.45); await p.rest(600); await p.shot('football-boots');
    await p.send('DevSkip');
    await p.until('kick off', (x) => x.phase === 'Playing');
    r = await p.report();
    const from = r.head;
    await p.send('DevFrames', 30);
    for (let k = 0; k < 4; k++) {
      await pose(1.0, -0.4); await p.rest(1, 3); await pose(0.72, -0.4); await p.rest(1, 3);
      for (let i = 1; i <= 6; i++) { await pose(0.7, -0.4 + i * 0.1); await p.rest(1, 1); }
    }
    r = await p.report();
    check('pushing the grass with your boots runs', Math.hypot(r.head[0] - from[0], r.head[2] - from[2]) > 1.5, `${from} -> ${r.head}`);
    let hard = 0, moved = 0;
    for (let i = 0; i < 16 && !(hard > 4 && moved > 0.8); i++) { // the bots are after the same ball: they often get there first
      await pose(0.92, 0.1); await p.rest(1, 2);
      r = await p.report();
      if (!r.ball || Math.abs(r.ball[0]) > 24) { await p.rest(1, 60); continue; }
      const [x, , z] = r.ball;
      await p.send('DevTeleport', `${x - 0.75},0.05,${z + 0.18},90`); await p.rest(1, 1);
      await p.page.evaluate(() => { const s = []; for (let i = 0; i <= 9; i++) s.push([0.94, 0.1 - 0.09 * i]); window.swing = s; });
      await p.rest(1, 14);
      const e = await p.report();
      hard = e.kick; moved = e.ball ? Math.hypot(e.ball[0] - x, e.ball[2] - z) : 9;
      if (i === 0) await p.shot('football-kick');
    }
    check('swinging a boot kicks the ball', hard > 4 && moved > 0.8, `${hard} m/s, ${moved} m`);
    await p.send('DevTeleport', '-14,3.2,-19.3,45'); await p.rest(1, 40); await p.shot('football-match');
    // The bots play by themselves: somebody should get near a goal in a minute and a half.
    let far = 0, goals = 0; const places = new Set();
    for (let i = 0; i < 45; i++) { await p.rest(1, 60); r = await p.report(); if (r.ball) { far = Math.max(far, Math.abs(r.ball[0])); places.add(Math.round(r.ball[0] / 4)); } goals = r.extra; if (r.phase !== 'Playing') break; }
    console.log(`      score ${goals}, ball got to x ${far}, ${places.size} places`);
    check('the bots really play', far > 14 && places.size > 4, `${far} ${places.size}`);
    await p.send('DevFrames', 0);
    await p.send('DevTeleport', '-24,0.1,0,90'); await p.rest(1000); await p.shot('football-goal');
  }
  if (which.includes('skiing')) for (const way of ['mountain', 'endless']) {
    await pose(0.9, -0.2);
    await p.send('DevMode', 'Skiing,mountain');
    let r = await p.until('skiing starts', (x) => x.mode >= 0 && x.map === 'mountain' && x.extra === 10, 90000);
    await p.rest(1200); await p.shot('ski-vote-' + way);
    await p.send('DevVote', way);
    r = await p.until(`the vote says ${way}`, (x) => x.extra !== 10 && (way === 'endless' ? x.head[0] > 2000 : x.head[1] > 200), 60000);
    check(`you're put at the start (${way})`, way === 'endless' ? r.extra === 1 && r.head[0] > 2000 : r.head[1] > 200, `${r.extra} ${r.head}`);
    await p.rest(1500);
    r = await p.report();
    check('you wear skis', r.shoes === 'Skis', r.shoes);
    await p.shot('ski-top-' + way);
    await p.send('DevSkip');
    await p.until('go', (x) => x.phase === 'Playing');
    await p.send('DevFrames', 30);
    const from = (await p.report()).head;
    await button('right', 'trigger', 1);
    let top = 0;
    for (let i = 0; i < 9; i++) { r = await go(14, () => false); top = Math.max(top, r.ski); if (i === 3 || i === 7) await p.shot(`ski-${way}-${i}`); }
    check(`the trigger goes, unnecessarily fast (${way})`, top > 24, `${top} m/s, at ${r.head}`);
    // The endless run is different every time, and going straight on can take you up its side for a moment: that one is looked at after a while.
    check('and that is downhill', (way === 'endless' || from[1] - r.head[1] > 7) && r.head[2] - from[2] > 40, `${from} -> ${r.head}`);
    // Turn both skis: that's where you go.
    // (On the never-ending run there can be a tree or a steep side in the way, a different one every time: then once more when it goes again.)
    const yaw = (u, v) => Math.atan2(v.head[0] - u.head[0], v.head[2] - u.head[2]) * 180 / Math.PI;
    let was = 0, now = 0, d = null;
    for (let i = 0; i < 4 && now - was <= 14; i++) {
      await pose(0.9, -0.2); await go(60, (x) => x.ski > 18);
      const a = await p.report(); await go(5, () => false); const b = await p.report();
      await pose(0.9, -0.2, 40); was = yaw(a, b); now = was; let c = b;
      // The best moment counts: up the side of the never-ending run the hill turns you back again.
      for (let k = 0; k < 6 && now - was <= 14; k++) { await go(5, () => false); d = await p.report(); if (k > 0) now = yaw(c, d); c = d; }
    }
    check(`turning your skis turns you (${way})`, now - was > 14, `${was.toFixed(0)} -> ${now.toFixed(0)} degrees, ${d.ski} m/s`);
    await pose(0.9, -0.2);
    await button('right', 'a-button', 1); r = await go(20, (x) => x.air > 0.1); // (a jump waits up to 0.35 s for the snow: 11 pictures)
    await button('right', 'a-button', 0);
    check('A jumps', r.air > 0.05, `${r.air}`);
    // Straight at a rail: you grind it (the endless run may have none near you: then it's a bit further). And on the run that never ends an avalanche comes after you.
    const stunts = (await p.report()).stunts;
    for (let i = 0; i < 9; i++) { await p.send('DevSlope', 'rail'); await go(i === 0 ? 26 : 60, (x) => x.stunts > stunts); if (i === 0) await p.shot(`ski-rail-${way}`); r = await p.report(); if (r.stunts > stunts) break; }
    check(`you can grind a rail (${way})`, r.stunts > stunts, `${stunts} -> ${r.stunts}`);
    if (way === 'endless') {
      await p.send('DevSlope', 'slide'); await go(20, () => false); await p.shot('ski-avalanche');
      check('an avalanche comes', (await p.report()).slide > 0, String((await p.report()).slide));
      await button('right', 'trigger', 0); await pose(0.9, -0.2, 90); await go(50, () => false); await p.shot('ski-avalanche-close'); await pose(0.9, -0.2); await button('right', 'trigger', 1); await go(90, () => false);
    }
    // Let it run for a while: you never fall through, and never stand still for good.
    let low = 0;
    for (let i = 0; i < 14; i++) { r = await go(45, () => false); if (i % 5 === 2) await p.shot(`ski-${way}-later-${i}`); low += r.ski < 3 ? 1 : 0; }
    console.log(`      ${way}: at ${r.head}, ${r.score} points, slow ${low} of 14 times`);
    check(`you keep going (${way})`, way === 'endless' ? r.head[2] > 500 : r.head[2] > 100, `${r.head}`);
    if (way === 'endless') check('downhill all the way', from[1] - r.head[1] > 60, `${from} -> ${r.head}`);
    await button('right', 'trigger', 0);
    await button('right', 'b-button', 1); await go(4, () => false); await button('right', 'b-button', 0);
    r = await p.report();
    if (way === 'mountain') check('B: back to the top', r.head[1] > 200, `${r.head}`);
    check('points', r.score > 0, `${r.score}`);
    await p.send('DevFrames', 0);
  }
  await p.page.context().close();
});

// The small modes (Modes/Parties.cs), each on a map it was made for, played by bots while you look on.
await part('vrparty', async () => {
  const [p, r0] = await putOnHeadset('vrq');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  await p.send('DevUnlock'); await rest();
  const list = ['OpenWorld,island', 'Duel,arena_dojo', 'Duel,arena_yard', 'GunGame,arena_pit', 'Juggernaut,mall', 'CaptureBanana,school', 'HotPotato,arena_pit', 'Heist,mall', 'Cheated,backrooms_run', 'Sumo,sumo', 'Parkour,skycourse', 'BossFight,parkinglot', 'LastMonkey,school', 'Derby,derby', 'Race,raceway_neon', 'Race,raceway_jungle', 'Race,raceway_ice'];
  for (const what of share('vrparty', 3)(list)) {
    const [mode, map] = what.split(',');
    await p.send('DevHub'); await p.rest(500); await p.send('DevMode', what);
    let r = await p.until(`${mode} starts`, (x) => x.map === map && x.mode >= 0, 90000);
    if (r.map !== map) continue;
    await p.rest(1500); await p.send('DevSkip');
    r = await p.until(`${mode} is on`, (x) => x.phase === 'Playing', 60000);
    if (mode === 'Race' || mode === 'Derby') { r = await p.until('you sit in a car', (x) => x.driving, 40000); check(`${mode} (${map}): you sit in it`, !!r.driving, String(r.driving)); await button('right', 'trigger', 1); }
    const from = r.head;
    let most = 0;
    for (let i = 0; i < 5; i++) { await p.rest(5000); r = await p.report(); most = Math.max(most, r.marks); await p.shot(`party-${mode}-${map}-${i}`); if (r.phase !== 'Playing') break; }
    await button('right', 'trigger', 0);
    console.log(`      ${mode} (${map}): ${r.phase} "${r.goal}" score ${r.score}, ${r.actors} monkeys, marks ${most}, fps ${r.fps}, ${from} -> ${r.head}`);
    if (['Juggernaut', 'CaptureBanana', 'HotPotato', 'Heist', 'BossFight', 'LastMonkey'].includes(mode)) check(`${mode}: there's something to see in the world`, most > 0, `${most}`);
    if (mode === 'Race' || mode === 'Derby') check(`${mode} (${map}): you drive`, Math.hypot(r.head[0] - from[0], r.head[2] - from[2]) > 4 || r.phase !== 'Playing', `${from} -> ${r.head}`);
    if (mode === 'OpenWorld') {
      check('Banana Island: the job signs stand there', most >= 6, `${most}`);
      await p.send('DevTeleport', '-27,0.3,-42.5,0');
      r = await p.until('you take the pizza job', (x) => x.taken > 0, 30000);
      check('Banana Island: standing on a sign gives you the job', r.taken > 0, `${r.taken}`);
      await p.shot('party-island-job');
      await p.send('DevJob', '0');
      r = await p.until('the pizza is delivered', (x) => x.jobs > 0, 30000);
      check('Banana Island: the parcel at the right place finishes the job', r.jobs > 0, `${r.jobs}`);
    }
    if (mode === 'Sumo') check('Sumo: people get pushed off', (await p.report()).kills > 0, `${(await p.report()).kills}`);
  }
  await p.send('DevHub');
});

// The Open World: shops, a robbery, the police, a bag full of loot, the fence, the bank and the flight.
// Banana Island: everything with wheels that stands about there can be got into and driven.
await part('vrdrive', async () => {
  const [p, r0] = await putOnHeadset('vry');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  const stick = (which, x, y) => p.page.evaluate(([w, x, y]) => xr.controllers[w].updateAxes('thumbstick', x, y), [which, x, y]);
  await rest();
  await p.send('DevMode', 'OpenWorld,island');
  let r = await p.until('the Open World', (x) => x.map === 'island' && x.mode >= 0, 120000); if (!check('the Open World opens', r.map === 'island')) return;
  await p.send('DevSkip'); await p.until('it starts', (x) => x.phase === 'Playing' && x.isle, 60000); await p.send('DevSafe', 1);
  const ride = async (n, ok) => { let r; const f0 = (await p.report()).frame; do { await p.rest(60, 1); r = await p.report(); } while (!ok(r) && r.frame - f0 < n); return r; };
  // The car that stands in the town, with your own hand (you look along +Z, it stands across).
  await p.send('DevTeleport', '-6,0.1,-46.7,0'); await p.rest(1500); await p.shot('drive-parked');
  await put('right', [-6, 0.75, -45.9]); await button('right', 'squeeze', 1); r = await ride(40, (x) => x.ride); await button('right', 'squeeze', 0); await p.rest(300);
  check('you grab the parked car and sit in it', !!r.ride, `hand ${r.right} head ${r.head}`);
  for (const [item, at, fast] of share('vrdrive', 3)([['parked', '', 5], ['Speedboat', '40,-0.7,-124,90', 9], ['Ebike', '8,0.4,-47,90', 7], ['Car', '-10,0.4,-51,90', 6], ['Jetski', '40,-0.7,-124,90', 9], ['Horse', '8,0.4,-47,90', 4], ['MonsterTruck', '-10,0.6,-51,90', 6], ['Dinghy', '40,-0.7,-124,90', 6], ['Skateboard', '8,0.4,-47,90', 3], ['Swan', '40,-0.7,-124,90', 3]])) {
    if (item !== 'parked') { await rest(); await p.send('DevFrames', 0); await p.send('DevRide', `${item},${at}`); r = await p.until(`you sit on the ${item}`, (x) => x.ride, 15000); }
    if (!r.ride) continue;
    await rest(); await p.send('DevFrames', 30); await ride(30, () => false); r = await p.report(); const was = r.ride.at;
    check(`${item} stands up straight`, r.ride.up > 0.9, JSON.stringify(r.ride)); await p.shot('drive-' + item);
    await button('right', 'trigger', 1); r = await ride(200, (x) => !x.ride || x.ride.speed > fast);
    check(`${item} goes on the island`, r.ride && r.ride.speed > fast, `${was} ${JSON.stringify(r.ride)}`);
    const yaw = r.carYaw; await stick('left', 0.8, 0); r = await ride(80, (x) => !x.ride || Math.abs(((x.carYaw - yaw + 540) % 360) - 180) > 20); await stick('left', 0, 0);
    check(`${item} turns there`, r.ride && Math.abs(((r.carYaw - yaw + 540) % 360) - 180) > 20, `${yaw} -> ${r.carYaw}`); await p.shot('drove-' + item);
    await button('right', 'trigger', 0); await button('right', 'b-button', 1); r = await ride(40, (x) => !x.ride); await button('right', 'b-button', 0); check(`B gets off the ${item}`, !r.ride);
  }
});

// In the open world you have guns on your belt, right where the wheel is: driving has to go before drawing.
await part('vrbelt', async () => {
  const [p, r0] = await putOnHeadset('vrz');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  await rest();
  await p.send('DevMode', 'OpenWorld,island');
  let r = await p.until('the Open World', (x) => x.map === 'island' && x.mode >= 0, 120000); if (!check('the Open World opens', r.map === 'island')) return;
  await p.send('DevSkip'); await p.until('it starts', (x) => x.phase === 'Playing' && x.isle, 60000); await p.send('DevSafe', 1);
  const ride = async (n, ok) => { let r; const f0 = (await p.report()).frame; do { await p.rest(60, 1); r = await p.report(); } while (!ok(r) && r.frame - f0 < n); return r; };
  await p.send('DevGun', '1'); await p.send('DevGun', '2'); await p.rest(1000); await p.shot('belt-armed');
  // With a gun in your right hand you grab the parked car: it goes on your belt and you sit in it.
  await p.send('DevTeleport', '-6,0.1,-46.7,0'); await p.rest(1500); await put('right', [-6, 0.75, -45.9]); await button('right', 'squeeze', 1); r = await ride(60, (x) => x.ride); await button('right', 'squeeze', 0); await p.rest(300);
  if (!check('with a gun in your hand you can still get in', !!r.ride, `tool ${r.tool} hand ${r.right}`)) { await p.send('DevRide', 'Car,-10,0.4,-51,90'); r = await p.until('you sit in the car', (x) => x.ride, 15000); }
  await p.send('DevFrames', 30); await ride(20, () => false); r = await p.report();
  // Hands on your hips, closed: that's where the slots are, and about where a wheel is.
  const [hx, hy, hz] = r.head; await put('right', [hx + 0.07, hy - 0.40, hz - 0.21]); await put('left', [hx + 0.07, hy - 0.40, hz + 0.21]);
  await button('right', 'squeeze', 1); await button('left', 'squeeze', 1); await ride(10, () => false); await p.shot('belt-hands');
  await button('right', 'trigger', 1); r = await ride(200, (x) => !x.ride || x.ride.speed > 5); await p.shot('belt-drives');
  check('with guns on your belt the car still goes', r.ride && r.ride.speed > 5, `tool ${r.tool} ${JSON.stringify(r.ride)}`);
  await button('right', 'trigger', 0);
});

await part('vrisle', async () => {
  const [p, r0] = await putOnHeadset('vrc');
  if (!check('VR starts', r0.vr)) return;
  const { button, rest } = handsOf(p);
  await rest();
  await p.send('DevMode', 'OpenWorld,island');
  let r = await p.until('the Open World', (x) => x.map === 'island' && x.mode >= 0, 120000); if (!check('the Open World opens', r.map === 'island')) return;
  await p.send('DevSkip'); r = await p.until('it starts', (x) => x.phase === 'Playing' && x.isle, 60000);
  await p.send('DevSafe', 1); await p.rest(1500);
  const deg = (a, b) => Math.atan2(b[0] - a[0], b[2] - a[2]) * 180 / Math.PI;
  const isle = async () => (await p.report()).isle;
  const face = async (at, to) => { await p.send('DevTeleport', `${at[0]},${at[1]},${at[2]},${deg(at, to)}`); await p.rest(1500); };
  const inFront = (s, far) => { const a = s.yaw * Math.PI / 180; return [s.keeper[0] + Math.sin(a) * far, s.keeper[1] + 0.05, s.keeper[2] + Math.cos(a) * far]; };
  // The watch: the map comes first
  await p.send('DevWrist', 6); await p.rest(1500); await p.shot('isle-watch-map');
  await p.send('DevIsle', 'press '); await p.rest(1200); r = await p.report();
  check('touching the map sets a waypoint', !!r.isle.way, JSON.stringify(r.isle.way)); await p.shot('isle-watch-waypoint');
  await p.send('DevWrist', -1); await p.rest(1200); await p.shot('isle-waypoint');
  // Every shop, from the counter
  let i0 = r.isle;
  for (const s of i0.shops) { await face(inFront(s, 2.9), s.keeper); await p.shot('isle-shop-' + s.name.toLowerCase().replace(/[^a-z]+/g, '-')); }
  const guns = i0.shops.find((s) => /BANG/.test(s.name));
  await p.send('DevIsle', 'cash 5000');
  { const a = guns.yaw * Math.PI / 180; await face([guns.board[0] + Math.sin(a) * 2.4, guns.till[1] - 0.9, guns.board[2] + Math.cos(a) * 2.4], guns.board); }
  await p.shot('isle-pricelist');
  let before = (await isle()).cash;
  await p.send('DevIsle', 'press Pistol'); await p.rest(1500);
  let now = await isle(); check('a pistol costs money', now.cash === before - 90, `${before} -> ${now.cash}`);
  await p.shot('isle-bought');
  const cars = i0.shops.find((s) => /CARS/.test(s.name));
  { const a = cars.yaw * Math.PI / 180; await face([cars.board[0] + Math.sin(a) * 2.4, cars.till[1] - 0.9, cars.board[2] + Math.cos(a) * 2.4], cars.board); }
  const things = (await p.report()).things; await p.send('DevIsle', 'press Horse'); await p.rest(2500); await p.shot('isle-car-shop');
  r = await p.report(); check('what you buy stands outside', r.things > things, `${things} -> ${r.things}`);
  // Hands up
  await p.send('DevGun', '1'); await p.rest(800); await face(inFront(guns, 2.3), guns.keeper);
  before = (await isle()).cash;
  r = await p.until('the till is emptied', (x) => x.isle.robbed > 0, 60000);
  await p.shot('isle-robbery');
  check('robbing a shop pays', r.isle.robbed > 0 && r.isle.cash > before, `${before} -> ${r.isle.cash}`);
  check('and the police want you', r.isle.stars > 0, `${r.isle.stars}`);
  await face([guns.till[0], guns.till[1], guns.till[2] + 14], [guns.till[0] + 30, 1, guns.till[2] + 14]);
  r = await p.until('police come', (x) => x.isle.cops > 0, 40000); check('police come', r.isle.cops > 0, `${r.isle.cops}`); await p.rest(4000); await p.shot('isle-police');
  await p.send('DevIsle', 'star 0');
  // X: the bag
  await p.send('DevFrames', 30); await button('left', 'x-button', 1); await p.rest(100); await button('left', 'x-button', 0); await p.rest(100); await p.send('DevFrames', 0); // short: holding it takes you back to the lab
  r = await p.until('the duffel bag', (x) => x.isle && x.isle.bag >= 0, 30000); check('X gives you a duffel bag', r.isle.bag === 0, `${r.isle.bag}`);
  // A hideout: guards, and bananas that glow
  const blue = r.isle.loot.filter((l) => l.what === 'blue' && l.den >= 0 && l.den < 90);
  await face([blue[0].at[0] + 24, blue[0].at[1] + 1.5, blue[0].at[2]], blue[0].at); await p.rest(2500); await p.shot('isle-hideout');
  r = await p.until('guards', (x) => x.isle.guards > 0, 20000); check('somebody guards the hideout', r.isle.guards > 0, `${r.isle.guards}`);
  await p.send('DevTeleport', `${blue[0].at[0]},${blue[0].at[1] + 0.05},${blue[0].at[2]},90`); await p.rest(1200); await p.shot('isle-loot');
  r = await p.until('it is in the bag', (x) => x.isle.bag > 0, 20000); check('loot goes into the bag', r.isle.bag > 0, `${r.isle.bag}`);
  before = r.isle.cash;
  await p.send('DevTeleport', `${r.isle.fences[0][0]},${r.isle.fences[0][1] + 0.1},${r.isle.fences[0][2]},180`); await p.rest(500); await p.shot('isle-fence');
  r = await p.until('sold', (x) => x.isle.sold > 0, 20000); check('the fence buys it', r.isle.sold > 0 && r.isle.cash > before, `${before} -> ${r.isle.cash}`);
  // The bank
  await p.send('DevTeleport', `${r.isle.drill[0]},${r.isle.drill[1] + 0.05},${r.isle.drill[2]},180`); await p.rest(5000); await p.shot('isle-drilling');
  r = await p.wait('the vault opens', (x) => x.isle.vault, 300000); check('eighteen seconds of drilling open the vault', !!r.isle.vault); await p.rest(5000); await p.shot('isle-vault');
  await p.send('DevIsle', 'star 0');
  // Banana Air
  // (this machine draws three pictures a second, so the flight takes minutes here: don't draw while waiting)
  r = await p.wait('the plane stands at the first island', (x) => x.isle.plane === 0, 240000);
  await p.send('DevTeleport', '-58,0.4,-17,270'); await p.rest(1500); await p.shot('isle-airliner');
  // (it doesn't wait for this slow machine, so it's called back to the stand first)
  await p.send('DevIsle', 'home'); await p.rest(200, 2);
  await p.send('DevTeleport', '-70,1.1,-15,0'); await p.rest(300, 3); await p.send('DevIsle', 'fly');
  r = await p.until('it takes off', (x) => x.isle.plane === 1, 20000);
  await p.rest(8000); await p.shot('isle-flying');
  check('you fly in it', r.isle.flights > 0, `${r.isle.flights}`);
  r = await p.wait('you land on the other island', (x) => x.head[2] > 280 && x.isle.plane === 2, 300000); check('twenty seconds later you are on the other island', r.head[2] > 280, `${r.head}`);
  await p.rest(1500); await p.shot('isle-abroad');
  await p.send('DevWrist', 6); await p.rest(1200); await p.shot('isle-watch-map-2'); await p.send('DevWrist', -1);
  await p.send('DevTeleport', '34,0.4,297,0'); await p.rest(6000); await p.shot('isle-army'); await p.rest(5000); await p.shot('isle-army-2');
  await p.send('DevHub');
});

// ---------------------------------------------------------------- Banana Air: sit down, wait until it flies, hold A, and it's yours
await part('vrhijack', async () => {
  const [p, r0] = await putOnHeadset('vrh');
  if (!check('VR starts', r0.vr)) return;
  const { button, rest } = handsOf(p);
  const stick = (w, x, y) => p.page.evaluate(([w, x, y]) => xr.controllers[w].updateAxes("thumbstick", x, y), [w, x, y]);
  await rest();
  await p.send('DevMode', 'OpenWorld,island');
  let r = await p.until('the Open World', (x) => x.map === 'island' && x.mode >= 0, 120000); if (!check('the Open World opens', r.map === 'island')) return;
  await p.send('DevSafe', 1); await p.send('DevIsle', 'home'); await p.rest(200, 2);
  await p.send('DevTeleport', '-70,1.1,-15,0'); await p.rest(300, 3); await p.send('DevIsle', 'fly');
  r = await p.wait('it takes off with you in it', (x) => x.isle.plane === 1 && x.ride, 120000); await p.shot('hijack-seat');
  await p.send('DevFrames', 30);
  r = await p.wait('it is in the air', (x) => x.ride && x.ride.at[1] > 14, 120000);
  await button('right', 'a-button', 1);
  r = await p.wait('holding A hijacks it', (x) => x.isle.hijacked > 0, 60000); check('holding A hijacks it', r.isle.hijacked === 1, `${r.isle.hijacked}`);
  await button('right', 'a-button', 0);
  check('and the police want you', r.isle.stars > 0 || (await p.wait('stars', (x) => x.isle.stars > 0, 20000)).isle.stars > 0, '');
  await button('right', 'trigger', 1); await p.rest(1500); r = await p.report();
  check('you sit in the front', r.ride && Math.abs(r.head[1] - r.ride.at[1] - 2.1) < 1.6, `${r.head} ${JSON.stringify(r.ride)}`); await p.shot('hijack-front');
  const yaw = r.carYaw, x0 = r.ride ? r.ride.at : null;
  await stick('left', 0.9, 0.2);
  r = await p.wait('it turns where you want', (x) => !x.ride || Math.abs(((x.carYaw - yaw + 540) % 360) - 180) > 70, 120000);
  check('it turns where you want', r.ride && r.ride.at[1] > 4, `${yaw} -> ${r.carYaw}, ${x0} -> ${JSON.stringify(r.ride)}`); await p.shot('hijack-turn');
  await stick('left', 0, 0);
  await p.rest(12000); r = await p.report(); check('and keeps flying', r.ride && r.ride.at[1] > 4 && r.ride.speed > 14, JSON.stringify(r.ride)); await p.shot('hijack-fly');
  r = await p.wait('the airline sends another one', (x) => x.isle.plane === 0 && x.isle.next, 240000); check('the airline sends another one', !!r.isle.next, `${r.isle.plane}`);
  await button('right', 'b-button', 1); r = await p.until('you jump out', (x) => !x.ride, 30000); await button('right', 'b-button', 0); check('B: out you go', !r.ride && !r.dead, `${r.doing}`);
  await p.shot('hijack-jump'); await p.send('DevFrames', 0); await rest(); await p.send('DevHub');
});

// ---------------------------------------------------------------- The Drone: a remote in your hands, a screen that shows what it sees, and a red button
await part('vrdrone', async () => {
  const [p, r0] = await putOnHeadset('vrd');
  if (!check('VR starts', r0.vr)) return;
  const { button } = handsOf(p);
  const stick = (w, x, y) => p.page.evaluate(([w, x, y]) => xr.controllers[w].updateAxes('thumbstick', x, y), [w, x, y]);
  await p.send('DevMode', 'PvP,parkinglot'); await p.until('PvP', (x) => x.map === 'parkinglot' && x.mode >= 0, 60000); await p.send('DevSkip'); await p.send('DevSafe', 1);
  await p.send('DevTeleport', '-6,0.1,-12.6,30'); await p.rest(800);
  await p.page.evaluate(() => { hand('left', -0.12, 1.22, -0.32, [0, 0, 0, 1]); hand('right', 0.12, 1.22, -0.32, [0, 0, 0, 1]); });
  let r = await p.report(); const mine = r.firstPower + 11; // (after the Magnet)
  await p.send('DevAbility', mine);
  r = await p.until('a drone comes out', (x) => x.drone, 30000); check('a drone comes out', !!r.drone, `${r.drone}`); await p.rest(1500); await p.shot('drone-remote');
  await p.send('DevFrames', 30);
  r = await p.report(); const from = r.drone || [0, 0, 0], me = r.head;
  await button('right', 'trigger', 1); r = await p.wait('the right trigger takes it up', (x) => !x.drone || x.drone[1] > from[1] + 3, 120000); check('the right trigger takes it up', r.drone && r.drone[1] > from[1] + 3, `${from} -> ${r.drone}`);
  await button('right', 'trigger', 0); await stick('left', 0, 1);
  r = await p.wait('the stick flies it away', (x) => !x.drone || Math.hypot(x.drone[0] - from[0], x.drone[2] - from[2]) > 6, 120000); check('the stick flies it away', r.drone && Math.hypot(r.drone[0] - from[0], r.drone[2] - from[2]) > 6, `${from} -> ${r.drone}`);
  check('and you stay where you are', Math.hypot(r.head[0] - me[0], r.head[2] - me[2]) < 0.6, `${me} -> ${r.head}`);
  await stick('left', 0, 0); await p.send('DevFrames', 0); await p.rest(600); await p.shot('drone-away');
  await p.send('DevFrames', 30); await button('right', 'a-button', 1); r = await p.until('A: boom', (x) => x.drones > 0 && !x.drone, 30000); await button('right', 'a-button', 0);
  check('A: boom', r.drones > 0 && !r.drone, `${r.drones} ${r.drone}`); await p.send('DevFrames', 0); await p.rest(1200); await p.shot('drone-boom');
});

// ---------------------------------------------------------------- Pirates: a voyage, with your hands
await part('vrsea', async () => {
  const [p, r0] = await putOnHeadset('vrs');
  if (!check('VR starts', r0.vr)) return;
  const { button, rest } = handsOf(p);
  await rest();
  await p.send('DevMode', 'Pirates,highseas');
  let r = await p.until('Pirates', (x) => x.map === 'highseas' && x.mode >= 0, 120000); if (!check('Pirates opens', r.map === 'highseas')) return;
  await p.send('DevSkip'); r = await p.until('it starts', (x) => x.phase === 'Playing' && x.sea !== '-', 60000);
  await p.send('DevSafe', 1); await p.rest(1500);
  const sea = (x) => { const s = x.sea.split(' '); return { now: s[0], hull: +s[1], food: +s[2], loot: +s[3], isle: +s[4], sunk: s[5] === '1', arms: +s[6], helm: +s[7] }; };
  const go = async (what, ms = 2500) => { await p.send('DevSea', what); await p.rest(ms); };
  await p.send('DevTeleport', '0,6.3,-10.6,0'); await p.rest(1500); await p.shot('sea-wheel');
  // What you carry to the hatch is in the hold
  await go('load', 900);
  await p.send('DevTeleport', '1.2,3.1,3.5,0'); await p.rest(1200); await p.shot('sea-chest');
  const before = sea(await p.report()).loot;
  // It only stays in your hand while you hold on. (And be quick: the crew carries it off if you don't.)
  await button('right', 'squeeze', 1); await p.rest(400, 2);
  // (Both in one go: between two pictures one of the crew can get to it before you.)
  await p.page.evaluate(() => { for (const what of ['load', 'pick']) window.unityInstance.SendMessage('Boscis', 'DevSea', what); }); r = await p.until('a chest in your arms', (x) => x.loads[1] > 0, 15000); check('you can pick a chest up', r.loads[1] > 0, r.loads.join()); await p.shot('sea-carrying');
  await p.send('DevTeleport', '0,3.1,0.9,180'); r = await p.until('in the hold', (x) => sea(x).loot > before, 20000); check('a chest at the hatch is loot', sea(r).loot > before, `${before} -> ${sea(r).loot}`); await button('right', 'squeeze', 0);
  // A hole in the deck and a hammer
  await go('hole', 900); r = await p.report(); check('there is a hole in the deck', +r.sea.split(' ')[8] > 0, r.sea); 
  await p.send('DevTeleport', '0,3.1,6,0'); await p.rest(1200); await p.shot('sea-hole');
  // The black ship
  await p.send('DevTeleport', '-2.2,3.1,2.4,-90'); await go('Raiders', 9000); r = await p.report(); check('the black ship comes', sea(r).now === 'Raiders', r.sea); await p.shot('sea-raiders');
  const balls = r.balls;
  await p.send('DevSea', 'fire'); await p.rest(1500); await p.shot('sea-cannon'); r = await p.until('a cannon ball', (x) => x.balls > balls, 15000); check('the cannon fires', r.balls > balls, `${balls} -> ${r.balls}`);
  await p.send('DevTeleport', '0,6.3,-10,-40'); await p.rest(5000); await p.shot('sea-battle');
  await go('sinkfoe', 3500); await p.shot('sea-sinking'); r = await p.report(); check('she goes down', sea(r).sunk, r.sea);
  // Something long out of the water
  await p.send('DevTeleport', '0,3.1,0,0'); await go('Kraken', 6500); r = await p.report(); check('four arms', sea(r).arms > 0, r.sea); await p.shot('sea-kraken'); await p.rest(3000); await p.shot('sea-kraken-slam');
  await p.send('DevTeleport', '0,6.3,-10.6,0'); await go('Storm', 6000); await p.shot('sea-storm'); await p.rest(4000); await p.shot('sea-storm-2');
  await go('Whale', 4600); await p.send('DevTeleport', '2.5,3.1,3,80'); await p.rest(400); await p.shot('sea-whale'); await p.rest(9000); await p.shot('sea-whale-spat');
  await go('Ghost', 7500); await p.shot('sea-ghost');
  await go('Flotsam', 4000); await p.send('DevTeleport', '-3.4,3.1,6,-60'); await p.rest(1500); await p.shot('sea-flotsam');
  for (let i = 0; i < 5; i++) {
    await go('Island' + i, 9500);
    await p.send('DevTeleport', '9,4.2,-1,90'); await p.rest(1500); await p.shot('sea-isle-' + i);
    if (i === 0 || i === 4) { await p.send('DevTeleport', i === 4 ? '28,3.2,-3.6,70' : '26,3.2,0,80'); await p.rest(1500); await p.shot('sea-ashore-' + i); }
    r = await p.report(); check(`island ${i} is there`, sea(r).isle === i, r.sea);
    await p.send('DevTeleport', '0,3.1,4,0');
  }
  // Home, or the bottom
  await go('sink', 2500); r = await p.until('the end', (x) => x.phase !== 'Playing', 20000); check('a ship full of holes sinks', r.phase !== 'Playing', r.phase); await p.shot('sea-sunk');
});

// Last Winter (the cabin) and Nothing To See Here (the police).
await part('vrcabin', async () => {
  const [p, r0] = await putOnHeadset('vrk');
  if (!check('VR starts', r0.vr)) return;
  const { button, rest } = handsOf(p);
  await rest();
  const start = async (what) => { await p.send('DevMode', what); let r = await p.until(what, (x) => x.map === what.split(',')[1] && x.mode >= 0, 120000); await p.send('DevSkip'); r = await p.wait(what + ' starts', (x) => x.phase === 'Playing' && x.cabin !== '-', 60000); return r; };
  const cabin = (x) => { const s = x.cabin.split(' '); return { now: s[0], night: +s[1], food: +s[2], water: +s[3], wood: +s[4], inside: s[5] === '1', boards: +s[6], stags: +s[7] }; };
  const go = async (what, ms = 1200) => { await p.send('DevCabin', what); await p.rest(ms); };
  let r = await start('Cabin,cabin');
  check('nobody else is in the cabin', r.actors === 1, `${r.actors}`);
  await p.send('DevSafe', 1);
  for (const [n, at] of [['stove', '1.6,0.3,1.2,225'], ['pantry', '1.6,0.3,-0.6,140'], ['porch', '3,0.2,9,205'], ['well', '7,0.3,12,130'], ['road', '0,0.3,28,0'], ['town', '0,0.3,50,0'], ['house', '-10,0.4,56,270'], ['lake', '-22,0.6,28,315']]) { await p.send('DevTeleport', at); await p.rest(1500); await p.shot('cabin-' + n); }
  // Boards over a window
  await p.send('DevTeleport', '2.7,0.3,1.6,0'); await go('board', 1500); await p.shot('cabin-boards'); r = await p.report(); check('the windows are boarded up', cabin(r).boards >= 26, r.cabin);
  // What you bring home is on the shelf
  await p.send('DevTeleport', '0.4,0.3,6.2,180'); await go('load', 900); const food = cabin(await p.report()).food;
  await button('right', 'squeeze', 1); await p.rest(400, 2);
  await p.send('DevCabin', 'pick'); r = await p.until('a tin in your hands', (x) => x.loads[1] > 0 || cabin(x).food > food, 15000);
  await p.send('DevTeleport', '1,0.3,0,180'); r = await p.until('the tin is home', (x) => cabin(x).food > food, 20000); check('a tin you bring in is food', cabin(r).food > food, `${food} -> ${cabin(r).food}`); await button('right', 'squeeze', 0);
  // The night: it comes, tears the boards off, and gets in
  await go('next', 2500); r = await p.report(); check('it gets dark', cabin(r).now === 'Night' && r.monsters.length === 2, `${r.cabin} ${r.monsters.length}`);
  await p.send('DevTeleport', '-1.2,0.3,-1.4,40'); await p.rest(1500); await p.shot('cabin-night');
  await p.send('DevTeleport', '2.6,0.3,0.6,0'); const had = cabin(await p.report()).boards; await go('come', 1500); await p.shot('cabin-window');
  r = await p.wait('it tears a board off', (x) => cabin(x).boards < had, 90000); check('it tears the boards off', cabin(r).boards < had, `${had} -> ${cabin(r).boards}`); await p.shot('cabin-window-2');
  await go('open', 300); await go('come', 500); r = await p.wait('it comes in', (x) => cabin(x).inside, 90000); check('with no boards left it comes in', cabin(r).inside, r.cabin); await p.shot('cabin-inside'); await p.rest(1500); await p.shot('cabin-inside-2');
  // The morning
  await go('next', 2500); r = await p.report(); check('and then it is day again', cabin(r).now === 'Day' && cabin(r).night === 2 && r.monsters.length === 0 && cabin(r).stags === 4, r.cabin);
  await p.send('DevTeleport', '7,0.3,12,130'); await p.rest(1500); await p.shot('cabin-morning');

  // Nothing To See Here
  const law = (x) => { const s = x.cabin.split(' '); return { part: s[0], round: +s[1], boxes: +s[2], full: +s[3], cops: +s[4], nerves: +s[5], what: s[6], first: s[7].split(',').map(Number) }; };
  r = await start('Police,glasgow'); await p.send('DevSafe', 1);
  check('there are places to hide it', law(r).boxes >= 6, r.cabin); await p.shot('police-choose');
  await go('bananas', 1500); r = await p.report(); check('you brought bananas', law(r).part === 'Hide' && law(r).what === 'bananas' && r.loads[0] > 0, r.cabin); await p.shot('police-goods');
  await button('right', 'squeeze', 1); await p.rest(400, 2); await p.send('DevCabin', 'pick'); await p.rest(1200); await p.shot('police-carrying'); await button('right', 'squeeze', 0);
  await go('hide', 1000); r = await p.report(); check('all of it is hidden', law(r).full > 1 && r.loads[0] === 0, `${r.cabin} ${r.loads}`);
  { const f = law(r).first; await p.send('DevTeleport', `${f[0]},${f[1] + 0.2},${f[2] - 3},0`); await p.rest(1500); await p.shot('police-box'); }
  await go('next', 4000); r = await p.report(); check('the police are here', law(r).part === 'Search' && law(r).cops >= 2, r.cabin); await p.shot('police-here');
  await p.rest(6000); await p.shot('police-search');
  await go('next', 2000); r = await p.report(); check('they leave, or they found it', law(r).part === 'Hide' && law(r).round === 2 || r.phase !== 'Playing', `${r.cabin} ${r.phase}`);
  r = await start('Police,town'); await go('body', 1500); r = await p.report(); check('or a body', law(r).what === 'body', r.cabin); await p.shot('police-body');
});

// Banana Royale: out of the plane, a chest, the circle, the last one.
await part('vrroyale', async () => {
  const [p, r0] = await putOnHeadset('vry');
  if (!check('VR starts', r0.vr)) return;
  const { rest } = handsOf(p);
  await rest();
  const royale = (x) => { const s = x.cabin.split(' ').map(Number); return { left: s[0], loot: s[1], chests: s[2], drops: s[3], step: s[4], closing: s[5] === 1, wide: s[6], of: s[7] }; };
  const go = async (what, ms = 1500) => { await p.send('DevCabin', what); await p.rest(ms); };
  await p.send('DevMode', 'Royale,town');
  let r = await p.until('Royale,town', (x) => x.map === 'town' && x.mode >= 0, 120000);
  await p.send('DevSkip'); r = await p.until('out of the plane', (x) => x.phase === 'Playing' && x.head[1] > 35, 60000);
  check('you start high up in the air', r.head[1] > 35, `${r.head[1]}`); await p.shot('royale-sky');
  await p.rest(500, 5); await p.shot('royale-falling');
  check('a lot of monkeys, a lot of chests', royale(r).of >= 24 && royale(r).chests >= 12, r.cabin);
  await p.send('DevSafe', 1); // slow machine: somebody else's bullet on the way down isn't what this looks at
  r = await p.wait('the parachute', (x) => x.doing === 'Chute' || x.head[1] < 20, 60000); await p.shot('royale-chute');
  r = await p.wait('down on the ground', (x) => x.head[1] < 12, 180000); check('you land alive', r.head[1] < 12 && !r.dead, `${r.head[1]}`); await p.shot('royale-down');
  await p.send('DevSafe', 1);
  await go('chest'); await p.shot('royale-chest');
  await go('crate', 500); await p.shot('royale-crate'); r = await p.wait('the crate lands', (x) => royale(x).drops === 0, 60000); await p.shot('royale-crate-down');
  await go('close', 2500); r = await p.report(); check('the circle closes', royale(r).closing, r.cabin); await p.shot('royale-circle');
  await go('last', 1500); r = await p.until('the last one wins', (x) => x.phase !== 'Playing', 30000); check('the last one wins', r.phase !== 'Playing', `${r.phase} ${r.cabin}`); await p.shot('royale-won');
  await p.send('DevSafe', 0);
});

// What nobody tells you about: the things hidden in the lab.
await part('vregg', async () => {
  const [p, r0] = await putOnHeadset('vre');
  if (!check('VR starts', r0.vr)) return;
  const { reach, hang } = handsOf(p);
  const find = async (what) => { await p.send('DevFind', 'obj ' + what); return (await p.report()).found; };
  const got = (r) => r.eggs.split(';')[0].split(',');
  // In front of it, a hand on it, and away again.
  const touch = async (name, up, far, shot) => {
    const o = await find(name); if (!check(`${name} is there`, !!o)) return null;
    await hang(); await p.send('DevTeleport', `${o[0]},${o[1] + 0.02},${o[2] - far},0`); await p.rest(1300, 3);
    if (shot) await p.shot('egg-' + shot);
    const r = await p.report(); if (Math.hypot(r.head[0] - o[0], r.head[2] - o[2]) > far + 1.2) console.log(`${name}: stands ${Math.hypot(r.head[0] - o[0], r.head[2] - o[2]).toFixed(1)} m away`);
    await reach('right', r, [o[0], o[1] + up, o[2]]); await p.rest(500, 2);
    return o;
  };
  let r = await p.report(); console.log('eggs', r.eggs);
  await touch('Egg Gnome', 0.42, 0.55, 'gnome'); r = await p.until('gnome', (x) => got(x).some((e) => e.startsWith('gnome')), 8000); check('the gnome of the lab', got(r).some((e) => e.startsWith('gnome')), r.eggs);
  await touch('Egg Duck', 0.16, 0.55, 'duck'); r = await p.report(); check('the duck grows', +r.eggs.split(' ')[1] > 1, r.eggs);
  await hang(); await p.send('DevEgg', 'duck'); await p.rest(1500); await p.shot('egg-duck-big'); await touch('Egg Duck', 0.9, 1.6); r = await p.until('too big a duck', (x) => got(x).includes('duck'), 8000); check('a duck can only get so big', got(r).includes('duck'), r.eggs); await p.shot('egg-ducks');
  await touch('Egg BigButton', 0.93, 0.5, 'button'); r = await p.report(); check('the button that you should not press', +r.eggs.split(' ')[2] > 0, r.eggs);
  await hang(); for (let i = 0; i < 12; i++) { await p.send('DevEgg', 'press'); await p.rest(250); if (i === 3) await p.shot('egg-pressed'); } r = await p.report(); check('and it gives up', got(r).includes('button'), r.eggs); await p.shot('egg-rain');
  const t = await find('Egg Toaster'); if (check('toasters', !!t)) { await p.send('DevEgg', 'cult'); await p.rest(2500); await p.shot('egg-cult'); r = await p.until('the cult', (x) => got(x).includes('cult'), 40000); check('the cult of the toaster', got(r).includes('cult'), r.eggs); }
  const f = await find('Egg SingingFish'); if (check('a fish on the wall', !!f)) { for (const [dx, dz] of [[0, 1], [1, 0], [-1, 0], [0, -1]]) { await p.send('DevTeleport', `${f[0] + dx * 1.1},${f[1] - 1.2},${f[2] + dz * 1.1},${Math.atan2(-dx, -dz) * 180 / Math.PI}`); await p.rest(1200); r = await p.report(); if (Math.hypot(r.head[0] - f[0], r.head[2] - f[2]) < 1.6 && Math.abs(r.head[1] - f[1]) < 1) break; } await p.shot('egg-fish'); r = await p.until('its song', (x) => got(x).includes('fish'), 20000); check('it sings', got(r).includes('fish'), r.eggs); }
  await touch('Egg Fridge', 0.95, 0.7, 'fridge'); r = await p.until('into the fridge', (x) => x.head[1] > 50, 8000); check('a supermarket in the fridge', r.head[1] > 50, `${r.head}`); await hang(); await p.rest(2200); await p.shot('egg-market');
  await p.send('DevTeleport', '60,60.05,-7,180'); r = await p.until('back out', (x) => x.head[1] < 20, 10000); check('and back out of it', r.head[1] < 20, `${r.head}`);
  await touch('Egg Toilet', 0.55, 0.6, 'toilet'); await hang(); r = await p.until('down the toilet', (x) => x.head[1] > 50, 15000); check('down the toilet', r.head[1] > 50, `${r.head}`); await p.rest(2500); await p.shot('egg-court');
  r = await p.until('guilty', (x) => got(x).includes('guilty'), 60000); check('guilty', got(r).includes('guilty'), r.eggs); await p.shot('egg-guilty');
  await p.send('DevTeleport', '90,60.05,-7,180'); r = await p.until('out of the court', (x) => x.head[1] < 20, 10000); check('no appeal, but a way out', r.head[1] < 20, `${r.head}`);
  await p.send('DevEgg', 'three'); await p.rest(1200); if (await touch('Egg RoomDoor', 1, 0.6, 'three')) { r = await p.until('three o clock', (x) => got(x).includes('three'), 8000); check('the door that is only there at three', got(r).includes('three'), r.eggs); }
});

// The Wilds: a tree, a pickaxe, a house, the night, the gate, the Aether and what lives there.
await part('vrwilds', async () => {
  const [p, r0] = await putOnHeadset('vrw');
  if (!check('VR starts', r0.vr)) return;
  const { button, rest } = handsOf(p);
  await rest();
  const wild = (x) => { const s = x.cabin.split(' '); return { night: s[0] === '1', day: +s[1], best: +s[2], built: +s[3], gone: +s[4], gate: s[5] === '1', boss: s[6] === '1', lives: +s[7], won: s[8] === '1', have: (s[9] || '').split(',').map(Number), at: (s[10] || '').split(',').map(Number), heart: (s[11] || '').split(',').map(Number), view: (s[12] || '').split(',').map(Number) }; };
  const go = async (what, ms = 1200) => { await p.send('DevCabin', what); await p.rest(ms); };
  await p.send('DevMode', 'Wilds,wilds');
  let r = await p.until('Wilds,wilds', (x) => x.map === 'wilds' && x.mode >= 0, 120000);
  await p.send('DevSkip'); r = await p.until('it starts', (x) => x.phase === 'Playing', 60000); await p.send('DevSafe', 1);
  check('nobody else is on the island', r.actors === 1, `${r.actors}`);
  await p.shot('wilds-camp');
  const yard = r.head;
  for (const yaw of [90, 180, 270]) { await p.send('DevTeleport', `${yard[0]},${yard[1] - 0.9},${yard[2] - 1},${yaw}`); await p.rest(900); await p.shot('wilds-view' + yaw); }
  // Fists on a tree: the nearest one
  await p.send('DevCabin', 'tree'); await p.rest(1200); r = await p.report();
  for (let i = 0; i < 24 && wild(r).have[0] === 0; i++) { if (i % 4 === 3) { await p.send('DevCabin', 'tree'); await p.rest(300, 2); } /* a punch pushes you away from it */ await p.page.evaluate((i) => hand('right', 0.05, 1.3, i % 2 ? -0.62 : -0.15, [0, 0, 0, 1]), i); await p.rest(120, 1); if (i === 9) await p.shot('wilds-punch'); r = await p.report(); }
  check('punching a tree gives wood', wild(r).have[0] > 0, r.cabin); await p.shot('wilds-felled');
  // Make things
  await p.send('DevTeleport', `0,${yard[1] - 0.9},1.2,0`); await go('rich', 1500); await p.shot('wilds-bench');
  for (const what of ['pick1', 'pick2', 'pick3', 'vest', 'sword']) await go('make-' + what, 400);
  r = await p.report(); check('an iron pickaxe', wild(r).best === 3, r.cabin); await rest(); await p.shot('wilds-pickaxe');
  // Put a wall up yourself, then a hut
  await p.send('DevTeleport', `9,${yard[1] - 0.6},-9,180`); await go('piece0', 1500); await p.shot('wilds-ghost');
  await button('right', 'a-button', 1); await p.rest(300, 2); await button('right', 'a-button', 0); r = await p.until('A puts the wall down', (x) => wild(x).built > 0, 15000); check('A puts the wall down', wild(r).built > 0, r.cabin); await go('piece-1', 300);
  await p.send('DevTeleport', `6,${yard[1] - 0.6},1,0`); await p.rest(1200, 3); await go('hut', 1500); r = await p.report(); check('a hut', wild(r).built >= 6, r.cabin); await p.shot('wilds-hut');
  await go('night', 9000); r = await p.report(); check('it gets dark', wild(r).night, r.cabin); await p.shot('wilds-night');
  r = await p.wait('something comes at night', (x) => x.monsters.length > 0, 90000); check('something comes at night', r.monsters.length > 0, `${r.monsters.length}`);
  await go('night', 2500); r = await p.report(); check('day two', wild(r).day === 2 && r.monsters.length === 0, r.cabin);
  // The gate
  await go('make-gate', 2500); r = await p.report(); check('the gate is lit', wild(r).gate, r.cabin);
  { const [x, y, z, yaw] = wild(r).at, s = Math.sin(yaw * Math.PI / 180), c = Math.cos(yaw * Math.PI / 180);
    await p.send('DevTeleport', `${x + s * 5},${y + 0.3},${z + c * 5},${yaw + 180}`); await p.rest(2500); await p.shot('wilds-gate');
    await p.send('DevTeleport', `${x},${y + 0.5},${z},${yaw}`); r = await p.until('through the gate', (g) => g.head[0] > 300, 20000); check('through the gate you are in the Aether', r.head[0] > 300, `${r.head}`); }
  await p.rest(2000); await p.shot('wilds-aether');
  const [hx, hy, hz] = wild(r).heart;
  await p.send('DevTeleport', `${hx - 9},${hy + 0.4},${hz},90`); await p.rest(1800); await p.shot('wilds-heart');
  await go('make-pick4', 400); await go('make-star', 800);
  await go('wake', 1000); r = await p.until('the Warden wakes', (x) => wild(x).boss, 30000); check('the Warden wakes', wild(r).boss, r.cabin); await p.rest(1500); await p.shot('wilds-warden'); await p.rest(1500); await p.shot('wilds-warden2');
  await go('beat', 1500); r = await p.until('the Warden falls', (x) => x.phase !== 'Playing', 30000); check('and falls', wild(r).won || r.phase !== 'Playing', `${r.phase} ${r.cabin}`); await p.shot('wilds-won');
  await p.send('DevSafe', 0);
});

// What you can vote for: under water, through a camcorder, and the thing in the pipes.
await part('vrstreet', async () => {
  const [p, r0] = await putOnHeadset('vrd');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  await p.send('DevMode', 'Sandbox,glasgow'); await p.until('Duke Street', (x) => x.mode >= 0 && x.map === 'glasgow' && x.phase !== 'Over', 120000); await p.send('DevSkip'); await p.send('DevSafe', 1); await p.rest(2500);
  for (const [name, at] of [['tavern', '278,0.2,-3,180'], ['tavern-bar', '279,0.3,-14.6,180'], ['corner', '262,0.2,2,215'], ['tiffin', '246.5,0.2,-3,180'], ['fruit', '9,0.2,3,20'], ['whitehill', '60,0.2,-2,60'], ['pizza', '182,0.2,-3,150'], ['grocer', '146,0.3,-12.5,180'], ['snug', '141,0.2,-1,150'], ['dukebar', '186,0.2,1,40']]) {
    await p.send('DevTeleport', at); await p.rest(1600); await p.shot('duke-' + name);
  }
  // A pint from the bar
  await p.send('DevTeleport', '279.6,0.25,-16.2,180'); await p.rest(1200);
  let r = await p.until('a pint is within reach', (x) => x.pints > 0, 20000);
  check('there are pints on the bar', r.pints > 0, `${r.pints}`);
  // Passengers
  await p.send('DevBus', '1'); r = await p.until('at the wheel of the bus', (x) => !!x.ride, 40000);
  check('you drive the bus on Duke Street', !!r.ride);
  r = await p.until('monkeys wait at the bus stop', (x) => x.busWait > 0 || x.busOn > 0, 60000);
  check('monkeys wait at the bus stop', r.busWait > 0 || r.busOn > 0, `${r.busWait} waiting, ${r.busOn} on`);
  await p.shot('bus-stop-waiting');
  r = await p.wait('they get on', (x) => x.busOn > 0, 240000); check('they get on when you stop', r.busOn > 0, `${r.busOn}`);
  await p.shot('bus-stop-on');
  const coins = r.bananas;
  await p.send('DevBus', '2'); r = await p.wait('they get off at the next stop', (x) => x.busDone > 0, 90000);
  check('they get off at another stop and pay', r.busDone > 0 && r.bananas > coins, `${r.busDone} brought, ${coins} -> ${r.bananas} coins`);
  await p.shot('bus-stop-off');

  // Ultras Clash: flares, flags and fists
  await p.send('DevMode', 'Ultras,glasgow'); r = await p.until('Ultras Clash', (x) => x.mode >= 0 && x.map === 'glasgow' && x.phase === 'Playing', 120000);
  await p.send('DevSafe', 1); await p.rest(2500); await p.shot('ultras-start');
  r = await p.wait('they light up', (x) => x.pyros > 3 && x.flagBent > 0.05, 60000);
  check('twenty of you', r.actors >= 20, `${r.actors}`);
  check('flares burn', r.pyros > 3, `${r.pyros}`);
  check('the flag is cloth, not a board', r.flagBent > 0.05, `${r.flagBent}`);
  for (const [n, w] of [['flag', 'FlagBlue'], ['flag-green', 'FlagGreen'], ['pyro', 'PyroBlue'], ['pyro-red', 'PyroRed'], ['pyro-yellow', 'PyroYellow']]) { await p.send('DevGun', w); await p.rest(1800); await p.shot('ultras-' + n); }
  await p.rest(9000); await p.shot('ultras-fight'); await p.rest(6000); await p.shot('ultras-fight-2');
  r = await p.wait('somebody goes down', (x) => /[1-9]/.test(x.goal || ''), 90000);
  check('the sides knock each other out', /[1-9]/.test(r.goal || ''), r.goal);

  // Play Or Die: the band, and the one behind the curtain
  await p.send('DevMode', 'Band,club'); r = await p.until('the club', (x) => x.mode >= 0 && x.map === 'club' && x.phase === 'Playing', 120000);
  await p.shot('band-start');
  await p.send('DevBand', 25);
  r = await p.wait('notes come at you', (x) => x.bandNotes > 0, 60000); check('notes come at you', r.bandNotes > 0, `${r.bandNotes}`); await p.shot('band-notes');
  r = await p.wait('you play along', (x) => x.bandHits > 2, 60000); check('hitting a pad counts', r.bandHits > 2, `${r.bandHits} hit, ${r.bandMisses} missed`); await p.shot('band-playing');
  await p.send('DevTeleport', '0.6,0.75,6.9,25'); await p.rest(1500); await p.shot('band-curtain');
  r = await p.wait('stop playing and he shoots', (x) => x.dead || x.phase === 'Over', 90000); check('stop playing and he shoots', r.dead || r.phase === 'Over', `${r.phase} missed ${r.bandMisses}`); await p.shot('band-over');
});
await part('vrscary', async () => {
  const [p, r0] = await putOnHeadset('vry');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, reach, rest, hang } = handsOf(p);
  await p.send('DevUnlock'); await rest();
  const on = (i, yes) => p.send('DevRule', `${i},${yes ? 1 : 0}`);
  const start = async (what) => {
    await p.send('DevMode', what);
    const map = what.split(',')[1];
    const there = (x) => x.map === map && x.mode >= 0;
    for (let i = 0; i < 60 && !there(await p.report()); i++) { if (i === 40) await p.send('DevMode', what); await p.rest(1000, 1); } // (the last round was just ending? Ask again)
    await p.until(`${what} starts`, (x) => x.map === map && x.mode >= 0, 180000);
    await p.rest(1500); await p.send('DevSkip');
    return p.until(`${what} is on`, (x) => x.phase === 'Playing' || what.startsWith('Sandbox'), 60000);
  };
  const back = async () => { await p.send('DevHub'); await p.until('back in the lab', (x) => x.map === 'hub'); await p.rest(800); };
  await p.send('DevTeleport', '7.7,0,12.6,0'); await p.rest(1200); await p.shot('rules-board');

  // The flood.
  await on(10, true);
  let r = await start('BotIsMonster,school');
  check('the school is under water', r.flood, `${r.reefs} reefs`);
  check('things grow down there', r.reefs >= 6, `${r.reefs}`);
  await p.shot('flood-school');
  // Three breast strokes: hands out in front, then round and back.
  const arms = (x, y, z) => p.page.evaluate(([x, y, z]) => { hand('left', -x, y, z, [0, 0, 0, 1]); hand('right', x, y, z, [0, 0, 0, 1]); }, [x, y, z]);
  await p.send('DevSafe', 1);
  const before = r.head, bubbles = r.bubbles;
  let far = 0;
  for (let i = 0; i < 4; i++) {
    for (const z of [-0.25, -0.4, -0.6]) { await arms(0.14, 1.3, z); await p.rest(60, 1); }
    for (const [x, z] of [[0.3, -0.52], [0.42, -0.36], [0.46, -0.16], [0.4, 0.02], [0.3, 0.12]]) { await arms(x, 1.25, z); await p.rest(60, 1); }
    r = await p.report(); far = Math.max(far, dist(r.head, before));
    if (i === 1) await p.shot('flood-swim');
  }
  check('you swim with your arms', far > 1.2, `${far.toFixed(2)} m in four strokes`);
  await rest(); await p.rest(5000);
  r = await p.report();
  check('bubbles come out of your mouth', r.bubbles > bubbles, `${bubbles} -> ${r.bubbles}`);
  await p.shot('flood-bubbles');
  await p.page.evaluate(() => { hand('left', -0.05, 1.5, -0.1, [0, 0, 0, 1]); hand('right', 0.05, 1.5, -0.1, [0, 0, 0, 1]); });
  r = await p.until('hands on your mouth: no bubbles', (x) => x.hush, 15000);
  const quiet = r.bubbles; await p.rest(4500); r = await p.report();
  check('nothing comes out while you hold your breath', !r.hush || r.bubbles === quiet, `${quiet} -> ${r.bubbles}, breath ${r.breath}`);
  check('your breath runs out', r.breath < 19.5, `${r.breath}`);
  await rest(); await back();
  r = await start('Sandbox,town'); check('the town is under water', r.flood, `${r.reefs} reefs`); await p.rest(2500); await p.shot('flood-town'); await p.rest(4000); await p.shot('flood-town-later');
  await back();
  await on(10, false);

  // Through an old camera, in the fog, with the lights out.
  await on(5, true);
  r = await start('BotIsMonster,backrooms'); check('you see it through a camera', r.tape); await p.rest(2000); await p.shot('vhs-backrooms');
  await back(); await on(5, false); await on(7, true);
  r = await start('BotIsMonster,school'); check('the camera is off again', !r.tape); await p.rest(1500); await p.shot('fog-school');
  await back(); await on(7, false); await on(6, true); await on(9, true);
  r = await start('BotIsMonster,mall'); check('two monsters', r.monsters.length === 2, `${r.monsters.map((m) => m[0])}`); await p.rest(1500); await p.shot('dark-mall'); await p.send('DevTorch', 1); await p.rest(1500); await p.shot('dark-mall-torch');
  await back(); await on(6, false); await on(9, false);

  // Don't Look Back.
  r = await start('PipeDreams,backrooms_pipes');
  await p.shot('pipes-start');
  check('there is a door near', !!r.pipe);
  // Walk through the corridors: something walks behind you.
  await p.send('DevCarry', '30.5,0.2,0,90'); await p.rest(800);
  await p.send('DevTeleport', '32.5,0.2,0,90'); r = await p.until('round the back and you are at the other side', (x) => x.head[0] < 0, 15000);
  check('it goes on for ever', r.head[0] < 0, `${r.head}`);
  await p.send('DevSafe', 1);
  for (let i = 0; i < 40 && r.steps < 3; i++) { await p.send('DevCarry', `${(-12 + (i % 20) * 1.1).toFixed(2)},0.2,0,90`); await p.rest(350, 1); r = await p.report(); }
  check('footsteps behind you', r.steps > 0, `${r.steps}`);
  for (let i = 0; i < 30 && r.hands < 1; i++) { await p.send('DevTeleport', `${(i % 5 - 2) * 12.4 - 4},0.2,${(Math.floor(i / 5) % 5 - 2) * 12.4},${i % 2 ? 90 : 60}`); await p.rest(1500); r = await p.report(); }
  check('a hand round a corner', r.hands > 0, `${r.hands}`); await p.rest(900); await p.shot('pipes-hand');
  // HIDE: into the nearest room, hit the wheel.
  r = await p.until('a door you can hide behind', (x) => !!x.pipe, 20000);
  const d = r.pipe;
  const survived = r.score; await p.send('DevHide'); await p.rest(400); await p.shot('pipes-hide');
  await p.send('DevTeleport', `${d.at[0] + d.in[0] * 0.9},0.1,${d.at[2] + d.in[2] * 0.9},0`); await p.rest(900);
  for (let i = 0; i < 6 && !(r.pipe && r.pipe.safe); i++) {
    r = await p.report();
    await p.shot(`pipes-door-${i}`);
    await put('right', r.pipe.wheel, [0, 0, 0, 1]); await p.rest(500); await rest(); await p.rest(900);
    r = await p.report();
  }
  check('the wheel locks the door', r.pipe && r.pipe.safe, JSON.stringify(r.pipe));
  await p.shot('pipes-locked');
  await p.send('DevSafe', 0);
  await p.rest(12000); await p.shot('pipes-outside'); r = await p.report();
  check('it does not get in', !r.dead, `dead ${r.dead}, ${r.monsters.length} there`);
  r = await p.until('and then it is gone', (x) => x.score > survived, 150000);
  check('you hid from it', r.score > survived && !r.dead, `hunts ${r.hunts}, ${survived} -> ${r.score}`);
  // Be the Monster in here: you're the Stalker, whatever you picked.
  await back(); await p.send('DevMonster', 0);
  await start('BeTheMonster,backrooms_pipes'); r = await p.report();
  check('in the pipes you are the Stalker', r.look === 19 && r.hunger >= 0, `${r.look} ${r.hunger}`);
  for (let i = 0; i < 25 && r.hunger < 0.05; i++) { await p.send('DevBot', '0,0,8,0'); await p.send('DevTeleport', '0,0.1,0,0'); await p.rest(900); r = await p.report(); }
  check('behind somebody you get hungry', r.hunger > 0.02, `${r.hunger}`); await p.shot('stalker-behind');
  await p.send('DevHide'); r = await p.until('HIDE', (x) => x.goal === 'HIDE', 5000); check('they hear HIDE', r.goal === 'HIDE', r.goal);
  r = await p.report(); check('its eyes go dark and there are edges to hear', r.eyes === 2 && r.edges > 500, `eyes ${r.eyes}, ${r.edges} edges`); await p.shot('stalker-dusk');
  r = await p.until('it hunts blind', (x) => x.eyes === 3, 12000); const rings = r.rings;
  for (let i = 0; i < 4; i++) { await p.rest(1100); await p.shot('stalker-blind-' + i); }
  r = await p.report(); check('noises make rings', r.rings > rings, `${rings} -> ${r.rings}`);
  await p.send('DevHub');
});

// Every monster's own hands, the Bacteria's skewers and the Partygoer's balloons.
await part('vrpaws', async () => {
  const [p, r0] = await putOnHeadset('vrh');
  if (!check('VR starts', r0.vr)) return;
  const { put, reach, rest } = handsOf(p);
  await p.send('DevUnlock'); await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox', (x) => x.mode >= 0 && x.map === 'town'); await p.send('DevSkip'); await p.rest(1000);
  const kinds = ['Brute', 'Crawler', 'Statue', 'Mimic', 'Wilt', 'OreGolem', 'Swarm', 'BunBun', 'Hollow', 'Gnash', 'Umbra', 'Sporeback', 'Shard', 'Cinder', 'Stitches', 'Longneck', 'Clown', 'Diver', 'Conductor', 'Bacteria', 'Partygoer', 'Wyrm', 'Lurch', 'Warden', 'Krampus', 'Wendigo'];
  const be = async (n) => { await p.send('DevBe', n); return p.until(kinds[n], (x) => x.look === n, 15000); };
  await p.send('DevTeleport', '0,0,14,0'); await rest();
  let r;
  for (let n = 0; n < kinds.length; n++) {
    r = await be(n);
    check(`${kinds[n]} has hands of its own`, r.look === n && r.paws === (kinds[n] === 'Mimic' ? '' : kinds[n]), `look ${r.look}, hands "${r.paws}"`);
    await p.send('DevTeleport', '0,0,14,0'); await p.rest(500); await p.shot('paws-' + kinds[n]);
  }
  // Skewers: stand in front of somebody, pull your hand back and push.
  r = await be(kinds.indexOf('Bacteria')); await p.send('DevTeleport', '0,0,14,0'); let chest = null;
  // Until somebody really stands there: they may all be dead just then, and the nearest one left is streets away.
  const near = (c) => c && Math.hypot(c[0] - 0.2, c[2] - 16) < 1.5;
  const stand = async () => { for (let i = 0; i < 12; i++) { await p.send('DevBot', '0.2,0,16,180'); await p.rest(1200, 4); await p.send('DevPart', 'Chest'); await p.rest(200, 2); r = await p.report(); chest = r.found; if (near(chest)) return; } };
  await stand(); check('somebody to stab', near(chest), `${chest}`);
  check('nobody is on your fingers yet', r.botHeld < 0, `${r.botHeld}`);
  // From above: you're tall, they aren't, and a hand that touches the ground pushes you off it. Aim with the fingertip. And a push is a push
  // however slow this machine is: every picture counts as a thirtieth of a second.
  const down = [-0.383, 0, 0, 0.924];
  for (let i = 0; i < 4 && r.botHeld < 0; i++) {
    if (i > 0) await stand();
    r = await put('right', [chest[0], chest[1] + 0.95, chest[2] - 0.95], down);
    const way = [0, 1, 2].map((c) => r.rightTip[c] - r.right[c]), long = Math.hypot(...way);
    const { aim } = await put('right', [0, 1, 2].map((c) => chest[c] - way[c] / long * 1.3), down); await p.shot('paws-stab-before');
    const from = await p.report(); await p.send('DevFrames', 30);
    for (let k = 1; k <= 14 && r.botHeld < 0; k++) { await reach('right', from, aim.map((a, c) => a + way[c] / long * 0.08 * k), down); await p.rest(0, 1); r = await p.report(); }
    await p.rest(300, 8); r = await p.report(); await p.send('DevFrames', 0);
    console.log(`      try ${i}: head ${r.head}, hand ${r.right}, tip ${r.rightTip}, chest ${chest}, held ${r.botHeld}`);
  }
  await p.shot('paws-stab');
  check('stabbed: they are on your fingers without closing your hand', r.botHeld >= 0, `held by ${r.botHeld}, hand ${r.right}, tip ${r.rightTip}, chest ${chest}`);
  await p.rest(1500); r = await p.report(); check('and they stay on', r.botHeld >= 0, `${r.botHeld}`);
  // Balloons.
  r = await be(kinds.indexOf('Partygoer')); await rest(); await p.send('DevTeleport', '0,0,14,0'); await p.send('DevBot', '0,0,19,180'); await p.rest(1500);
  const popped = (await p.report()).party[1];
  await p.send('DevPerk'); r = await p.until('balloons', (x) => x.party[0] >= 5, 10000); check('seven balloons', r.party[0] >= 5, `${r.party}`);
  for (let i = 0; i < 3; i++) { await p.shot('paws-balloons-' + i); await p.rest(700, 2); }
  r = await p.until('they pop', (x) => x.party[1] >= popped + 7, 30000); check('and every one of them pops', r.party[1] === popped + 7 && r.party[0] === 0, `${popped} -> ${r.party}`);
  // A monkey again: monkey hands.
  await p.send('DevHub'); r = await p.until('back in the lab', (x) => x.map === 'hub', 60000); check('monkey hands again', r.paws === '' && r.look < 0, `"${r.paws}" ${r.look}`); await p.rest(800); await p.shot('paws-monkey');
});

// The water towers: you start on top, and falling off kills you, also where nobody normally dies.
await part('vrtowers', async () => {
  const [p, r0] = await putOnHeadset('vrwt');
  if (!check('VR starts', r0.vr)) return;
  for (const mode of ['PvP', 'HideAndSeek', 'Sandbox']) {
    await p.send('DevMode', `${mode},watertowers`); await p.until(mode, (x) => x.mode >= 0 && x.map === 'watertowers', 60000); if (mode !== 'HideAndSeek') await p.send('DevSkip'); await p.rest(1500); // (without time to hide everybody's found at once and it's over)
    let r = await p.report(); check(`${mode}: you start on a roof`, r.head[1] > 19 && !r.dead, `${r.head}`); await p.shot(`towers-${mode}`);
    await p.send('DevTeleport', '0,20.3,0,90'); await p.rest(1500); r = await p.report(); check(`${mode}: the bridge holds you`, r.head[1] > 20, `${r.head}`);
    await p.send('DevTeleport', '0,17,-6,0'); r = await p.until('down', (x) => x.dead, 30000); check(`${mode}: falling off kills you`, r.dead, `${r.head}`); await p.shot(`towers-${mode}-down`);
    if (mode === 'HideAndSeek') continue; // (caught is caught there)
    r = await p.until('back', (x) => !x.dead && x.head[1] > 19, 40000); check(`${mode}: and back on top`, !r.dead && r.head[1] > 19, `${r.head}`);
  }
});

// ---------------------------------------------------------------- The beach: a cone off the rack, onto somebody, and it melts off again
// ---- how it looks: EPIC and MY OWN with everything on, in a few places where it shows
await part('vrlook', async () => {
  const [p, r0] = await putOnHeadset('look');
  if (!check('VR starts', r0.vr)) return;
  const look = async (map, at, pitch, name, rain) => {
    await p.send('DevMap', map); await p.until('in ' + map, (r) => r.map === map, 90000);
    await p.send('DevTeleport', at); await p.send('DevRain', rain ? 1 : 0); await p.rest(4000, 12);
    await p.shot(name);
    return p.report();
  };
  await p.send('DevGraphics', 3);
  let r = await look('town', '0,1.4,0,20', 0, 'epic-town', false);
  // No film effects in the browser: on some machines they leave one eye black (Shine.Films); only the app has them.
  check('epic has real materials, and no film effects in the browser', /probe/.test(r.shine) && !/film/.test(r.shine) && !/mirror/.test(r.shine), r.shine);
  await p.send('DevGraphics', '4,1047396');
  r = await look('town', '0,1.4,0,20', 0, 'own-town-rain', true);
  await p.until('it rains', (x) => /rain/.test(x.shine), 40000);
  await p.rest(12000, 20); await p.shot('own-town-wet');
  r = await look('beach', '0,1.6,-6,180', 0, 'own-beach', false);
  check('MIRRORS mirrors the ground or the sea', /mirror/.test(r.shine), r.shine);
  await look('hub', '0,1.4,0,0', 0, 'own-hub', false);
  await look('newyork', '0,1.4,0,0', 0, 'own-newyork-rain', true);
  await p.rest(12000, 20); await p.shot('own-newyork-wet');
  await p.send('DevGraphics', 0); await p.send('DevRain', -1);
  r = await p.report();
  check('and off again on AUTO', r.shine === 'off', r.shine);
});

await part('vrbeach', async () => {
  const [p, r0] = await putOnHeadset('vrbe');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  await p.send('DevMode', 'PvP,beach'); let r = await p.until('Banana Bay', (x) => x.mode >= 0 && x.map === 'beach', 90000); if (!check('Banana Bay opens', r.map === 'beach')) return;
  await p.send('DevSkip'); await p.send('DevSafe', 1); await rest(); await p.rest(1500); await p.shot('beach-start');
  check('cones in the racks', r.pints >= 9, `${r.pints}`);
  /** Stand in front of the rack on the crate by the van on the sand and take one. */
  const take = async () => {
    p.yaw = 180; await p.send('DevTeleport', '9,0.2,-3.9,180'); await rest(); await p.rest(1500); r = await p.report();
    const c = r.mess.cone; await p.send('DevTeleport', `${c[0]},0.2,${c[2] + 0.45},180`); await p.rest(1200); r = await p.report();
    // (your gun is in your right hand: take it with the other one)
    // (from above: between the crate and the van's side there's no room for a fist)
    const over = r.mess.cone; await put('left', [over[0], over[1] + 0.3, over[2] + 0.12]); await put('left', [over[0], over[1] + 0.08, over[2] + 0.03]); r = await p.report();
    const off = Math.hypot(...[0, 1, 2].map((i) => r.left[i] - r.mess.cone[i]));
    await p.shot('beach-rack'); await button('left', 'squeeze', 1); r = await p.until('a cone in your hand', (x) => x.mess.has === 'IceCream', 20000);
    return check('you take a cone off the rack', r.mess.has === 'IceCream', `${r.mess.has}, hand ${off.toFixed(2)} m from it`);
  };
  if (!(await take())) return;
  await p.page.evaluate(() => hand('left', -0.14, 1.3, -0.4, [0, 0, 0, 1])); await p.rest(900); await p.shot('beach-cone');
  // Lick it
  const licks = r.mess.licks; await p.page.evaluate(() => hand('left', 0.0, 1.30, -0.09, [0, 0, 0, 1])); r = await p.until('a lick', (x) => x.mess.licks > licks, 15000);
  check('you can lick it', r.mess.licks > licks, `${licks} -> ${r.mess.licks}`);
  if (r.mess.has !== 'IceCream') { await button('left', 'squeeze', 0); await p.rest(600); if (!(await take())) return; }
  // Stick it on somebody
  await p.page.evaluate(() => hand('left', -0.3, 1.25, -0.2, [0, 0, 0, 1]));
  await p.send('DevTeleport', '0,0.3,2,0'); await p.send('DevBot', '0,0.2,2.7,180'); await p.rest(1500);
  const stuck = (await p.report()).mess.stuck;
  for (const [x, y, z] of [[0, 1.2, -0.45], [0, 1.3, -0.6], [0, 1.05, -0.7], [0.1, 1.2, -0.75]]) { await p.page.evaluate(([x, y, z]) => hand('left', x, y, z, [0, 0, 0, 1]), [x, y, z]); await p.rest(900); r = await p.report(); if (r.mess.stuck > stuck) break; }
  check('it sticks to them', r.mess.stuck > stuck && r.mess.on > 0, JSON.stringify(r.mess)); await p.page.evaluate(() => hand('left', -0.35, 1.2, -0.1, [0, 0, 0, 1])); await p.rest(500); await p.shot('beach-stuck');
  await button('left', 'squeeze', 0);
  r = await p.wait('it falls off again', (x) => x.mess.fell > 0 && x.mess.stayed > 9, 120000);
  check('and it melts off after ten seconds', r.mess.stayed > 9.5 && r.mess.stayed < 13, `${r.mess.stayed} s`); await p.shot('beach-melted');
});

// ---------------------------------------------------------------- The general's table: an order, a battle settled, a battle fought, and back
await part('vrgeneral', async () => {
  const [p, r0] = await putOnHeadset('vrge');
  if (!check('VR starts', r0.vr)) return;
  const at = (r) => { const [turn, side, picked, fight, red, blue, gold] = (r.job || '').split(',').map(Number); return { turn, side, picked, fight, red, blue, gold }; };
  await p.send('DevMode', 'General,warroom'); let r = await p.until('the war room', (x) => x.map === 'warroom' && x.phase === 'Playing', 90000); if (!check('the war room opens', r.map === 'warroom')) return;
  await p.send('DevGeneral', 'new'); await p.send('DevTeleport', '0,0.05,-3.3,0'); await p.rest(2500); await p.shot('general-table'); r = await p.report();
  check('three lands each', at(r).red === 3 && at(r).blue === 3, r.job);
  await p.send('DevGeneral', 'gold'); await p.send('DevGeneral', 'land 0'); r = await p.until('an army picked', (x) => at(x).picked === 0, 15000); check('you can pick an army', at(r).picked === 0, r.job); await p.rest(900); await p.shot('general-picked');
  const gold = at(r).gold; await p.send('DevGeneral', 'buy 2'); r = await p.until('horses bought', (x) => at(x).gold < gold, 15000); check('gold buys soldiers', at(r).gold === gold - 60, r.job);
  await p.send('DevGeneral', 'land 3'); r = await p.until('a battle', (x) => at(x).fight === 1, 15000); check('two armies meet: a battle', at(r).fight === 1, r.job); await p.rest(900); await p.shot('general-battle');
  await p.send('DevGeneral', 'fight'); r = await p.until('on the battlefield', (x) => x.map === 'war_trench' && x.phase === 'Countdown', 90000); check('you can fight it yourself', r.map === 'war_trench', r.map);
  check('with armies from the table', r.actors >= 10 && r.actors < 30, `${r.actors} actors`);
  await p.send('DevSkip'); await p.until('it starts', (x) => x.phase === 'Playing', 60000); await p.rest(4000); await p.shot('general-field'); await p.send('DevWar', 'end');
  r = await p.until('back at the table', (x) => x.map === 'warroom' && x.phase === 'Playing', 90000); check('and it counts on the table', at(r).red === 4 && at(r).fight === 0, r.job);
  await p.send('DevGeneral', 'end'); r = await p.wait('the blues are done', (x) => at(x).turn === 2 && at(x).side === 0 || at(x).fight === 1, 120000); check('the blues have a turn', at(r).turn === 2 || at(r).fight === 1, r.job); await p.shot('general-turn');
});

// ---------------------------------------------------------------- The open world's story: a mission from start to end, the bigger islands, the films
await part('vrtale', async () => { for (const which of share('vrtale', 2)(['a', 'b'])) {
  const [p, r0] = await putOnHeadset('vrta' + which);
  if (!check('VR starts', r0.vr)) return;
  const tale = (r) => { const t = (r.isle || {}).tale || []; return { done: t[0], at: t[1], step: t[2], end: t[3], crew: t[4], favours: t[5], respect: t[6] }; };
  await p.send('DevMode', 'OpenWorld,island'); let r = await p.until('the Open World', (x) => x.map === 'island', 120000); if (!check('the Open World opens', r.map === 'island')) return;
  await p.send('DevSkip'); await p.until('it starts', (x) => x.phase === 'Playing' && x.isle, 60000); await p.send('DevSafe', 1);
  if (which === 'a') {
    // The third island is private until the story is over.
    await p.send('DevTale', 'at 3'); await p.rest(800); await p.send('DevTeleport', '-230,1.5,350,180');
    r = await p.until('you are sent back', (x) => x.isle.turned > 0, 20000); await p.rest(900); r = await p.report(); check('the third island is private until the story is over', r.isle.turned > 0 && r.head[2] < 175, `${r.isle.turned} ${r.head}`); await p.shot('tale-private');
    await p.send('DevTale', 'at 34'); await p.rest(1200);
    // The PC in the warehouse: hold the mouse, push it, click.
    const { button, put, rest } = handsOf(p), pc = (x) => { const w = (x.isle.pc || '').split(' '); return { m: w.slice(0, 3).map(Number), x: +w[3], y: +w[4], held: w[5] === '1', open: w[6], kind: w[7] }; };
    await p.send('DevTeleport', '16.4,0.3,29.1,0'); await rest(); await p.rest(4500); r = await p.report(); check('there is a PC in the hideout', pc(r).kind === 'Office', r.isle.pc); await p.shot('pc-office');
    const m0 = pc(r).m; await put('right', [m0[0], m0[1] + 0.2, m0[2]]); await put('right', [m0[0], m0[1] + 0.05, m0[2]]); await button('right', 'squeeze', 1); r = await p.until('you hold the mouse', (x) => pc(x).held, 8000); check('squeeze and you hold the mouse', pc(r).held, r.isle.pc);
    const c0 = [pc(r).x, pc(r).y], h0 = r.right; await put('right', [h0[0] - 0.05, h0[1], h0[2] + 0.03]); r = await p.report(); check('the cursor goes where the mouse goes', Math.hypot(pc(r).x - c0[0], pc(r).y - c0[1]) > 25, `${c0} -> ${r.isle.pc}`); await p.shot('pc-mouse'); await button('right', 'squeeze', 0);
    for (const [what, at, open] of [['colour', '60 30', 'Colour'], ['cs2', '60 140', 'Broken'], ['bin', '60 190', 'Bin'], ['replay', '60 85', 'Replay']]) { await p.send('DevPc', at); await p.rest(1600); r = await p.report(); check(`${what} opens`, pc(r).open === open, r.isle.pc); await p.shot('pc-' + what); }
    await p.send('DevPc', '180 65'); r = await p.until('the mission runs again', (x) => x.isle.taleOn, 12000); check('mission-replay.exe starts a mission again', r.isle.taleOn, r.isle.pcLast); await p.rest(1500); await p.shot('pc-again');
    await p.send('DevTeleport', '16.4,0.3,29.1,0'); await p.rest(1500); await p.send('DevPc', '60 85'); await p.rest(500); await p.send('DevPc', '205 130'); r = await p.until('and stops', (x) => !x.isle.taleOn, 12000); check('and stops it', !r.isle.taleOn && tale(r).done >= 32, JSON.stringify(tale(r)));
    for (const [name, at] of [['pc-warehouse', '9,0.3,20.8,25'], ['pc-motel', '136,0.3,-140.8,180'], ['pc-camp', '159.8,0.5,307.9,90'], ['pc-villa', '-238.3,0.3,-0,0'], ['pc-flat', '12.1,0.3,265.2,180']].filter((x) => x[0] !== 'pc-villa')) { await p.send('DevTeleport', at); await p.rest(4200); await p.shot(name); }
    await p.send('DevTeleport', '-238.3,0.3,316.8,180'); await p.rest(4200); r = await p.report(); check('the gaming PC in the villa', pc(r).kind === 'Gaming', r.isle.pc); await p.shot('pc-villa');
    // Little things that do something when you touch them.
    await p.send('DevTeleport', '149.8,0.3,-189.7,180'); await rest(); await p.rest(1200); const bell = await (async () => { await p.send('DevFind', 'obj ShipBell'); return (await p.report()).found; })();
    if (check('there is a bell in the harbour', !!bell)) { await p.shot('touch-bell'); await put('right', [bell[0], bell[1] + 1.1, bell[2] + 0.25]); r = await p.until('it rings', (x) => x.isle.touched === 'Bell', 8000); check('touch the bell and it rings', r.isle.touched === 'Bell', r.isle.touched); }
    for (const n of [1, 2, 3, 4]) { await p.send('DevTale', 'film arc' + n); await p.rest(1800); await p.shot('film-arc' + n + '-1'); await p.rest(3200); await p.shot('film-arc' + n + '-2'); await p.rest(4500); }
    for (const [name, at] of [['south', '140,3,-170,0'], ['motel', '134,1.2,-152,20'], ['harbour', '152,2,-178,180'], ['bureau', '-172,1.5,52,180'], ['bureauin', '-172,1.2,26,180'], ['facility', '122,1.6,346,0'], ['facilityin', '122,1.2,368,0'], ['camp', '136,1.4,306,90'], ['villa', '-230,1.5,350,180'], ['villain', '-226,1.2,322,270'], ['bank3', '-276,1.5,352,20'], ['club', '-230,1.2,358,0']]) {
      await p.send('DevTeleport', at); await p.rest(1800); await p.shot('tale-' + name);
    }
    r = await p.report(); check('the islands run', r.fps > 0, `${r.fps} fps`); console.log('      fps on the rich island ' + r.fps);
    for (const film of ['caught', 'dial', 'gang', 'alone']) { await p.send('DevTale', 'film ' + film); await p.rest(1500); await p.shot('film-' + film + '-1'); await p.rest(4500); await p.shot('film-' + film + '-2'); await p.rest(film === 'alone' ? 3500 : 2000); await p.shot('film-' + film + '-3'); await p.rest(film === 'alone' ? 9000 : 5000); }
    continue;
  }
  await p.send('DevTale', 'at 3'); r = await p.until('mission 3 is next', (x) => tale(x).at === 3, 20000); check('the story knows where you are', tale(r).at === 3, JSON.stringify(tale(r)));
  await p.send('DevTale', 'spot'); await p.rest(1500); await p.shot('tale-crew'); r = await p.report(); check('the gang you have found stands there', tale(r).crew === 2, `${tale(r).crew}`);
  r = await p.until('standing with them starts it', (x) => (x.goal || '').length >= 0 && tale(x).step >= 0 && tale(x).at === 3 && x.isle.taleOn, 12000); check('the mission starts', !!r.isle.taleOn);
  await p.shot('tale-mission'); await p.send('DevTale', 'step'); r = await p.until('second step', (x) => tale(x).step === 1, 12000); check('one step after the other', tale(r).step === 1);
  await p.send('DevTale', 'spot'); await p.rest(1200); await p.shot('tale-take');
  await p.send('DevTale', 'step'); await p.until('third step', (x) => tale(x).step === 2, 12000);
  await p.send('DevTale', 'spot'); r = await p.until('it is finished', (x) => tale(x).done === 3, 25000); check('getting there finishes the mission', tale(r).done === 3, JSON.stringify(tale(r)));
  // One of every other kind: they all have to be startable, and to end when told to.
  for (const n of [1, 5, 8, 14, 16, 25, 31, 32, 33]) {
    await p.send('DevTale', 'at ' + n); await p.rest(600); await p.send('DevTale', 'start'); await p.until('mission ' + n, (x) => x.isle.taleOn, 12000); await p.rest(1500); await p.send('DevTale', 'spot'); await p.rest(2500); await p.shot('tale-m' + n);
    for (let k = 0; k < 9; k++) { r = await p.report(); if (!r.isle.taleOn) break; await p.send('DevTale', 'step'); await p.rest(700); }
    r = await p.report(); check(`mission ${n} can be finished`, tale(r).done >= n, JSON.stringify(tale(r))); if (n === 1 || n === 8 || n === 16) await p.rest(9000);
    if (n === 32) await p.rest(12000);
  }
} });

// ---------------------------------------------------------------- THE WAY OUT: through the levels of the Backrooms, one after the other
const WAYS = ['backrooms', 'backrooms_zone', 'backrooms_pipes', 'backrooms_power', 'backrooms_office', 'backrooms_hotel', 'backrooms_dark', 'backrooms_ocean', 'backrooms_suburbs', 'backrooms_wheat', 'backrooms_dream', 'backrooms_garage', 'backrooms_pool', 'backrooms_party', 'backrooms_run'];
await part('vrway', async () => { for (const half of share('vrway', 2)([0, 1])) {
  const [p, r0] = await putOnHeadset(`vrwy${half}`);
  if (!check('VR starts', r0.vr)) return;
  const { rest } = handsOf(p), from = half ? 7 : 0, to = half ? 14 : 6;
  if (half) await p.send('DevWay', from); else await p.send('DevMode', 'Backrooms,backrooms');
  for (let n = from; n <= to; n++) {
    let r = await p.until(`level ${n}`, (x) => x.map === WAYS[n] && x.mode >= 0 && x.way.startsWith(`way ${n} `), 120000);
    if (!check(`you're in ${WAYS[n]}`, r.map === WAYS[n], `${r.map} ${r.way}`)) return;
    await rest(); await p.send('DevSkip'); r = await p.until('it begins', (x) => x.phase === 'Playing', 30000); await p.send('DevWay', 'calm'); await p.rest(1200); await p.shot(`way-${n}`);
    check('you stand on something', r.head[1] > 0.4, `${r.head}`);
    if (n !== 0) check('there is a door', r.wayDoors === 1); if (n === 3) check('there are four switches', r.wayLevers === 4, r.wayLevers);
    if (n === 1 || n === 5) {
      await p.send('DevWay', 'item'); r = await p.until('you have one', (x) => /got [1-9]/.test(x.way), 20000); check('you pick up what you need', /got [1-9]/.test(r.way), r.way);
      await p.send('DevWay', 'drink'); r = await p.until('you have a bottle', (x) => /drinks [1-9]/.test(x.way), 20000); check('almond water', /drinks [1-9]/.test(r.way), r.way);
    }
    if (/open 0/.test(r.way)) { await p.send('DevWay', 'all'); r = await p.until('the door opens', (x) => /open [12]/.test(x.way), 15000); check('the door opens', /open [12]/.test(r.way), r.way); }
    if (n === 10) {
      check('a cellar with stairs, and nobody there by day', /monsters 0 day/.test(r.way), r.way);
      await p.send('DevWay', 'dusk'); r = await p.until('it gets dark', (x) => /night/.test(x.way), 15000); check('at night somebody comes', /monsters 1 night/.test(r.way), r.way); await p.rest(3000); await p.shot('way-dream-night');
      await p.send('DevWay', 'dusk'); r = await p.until('it gets light', (x) => /day/.test(x.way), 15000); check('and by day they are gone', /monsters 0 day/.test(r.way), r.way);
    }
    if (n === 14) break;
    await p.send('DevWay', 'out');
    r = await p.until('and out', (x) => x.wayOut > n, 60000); check('it remembers how far you got', r.wayOut === n + 1, r.wayOut);
  }
  if (!half) continue;
  await p.send('DevWay', 'out'); const r = await p.until("you're out", (x) => x.phase === 'Over', 30000); check("you're out", r.phase === 'Over'); await p.shot('way-out');
  check('next time it starts again', r.wayOut === 0, r.wayOut);
}});

// ---------------------------------------------------------------- The accelerator: in the tunnel when it fires, and too near the collision
await part('vrtube', async () => {
  const [p, r0] = await putOnHeadset('vrtu');
  if (!check('VR starts', r0.vr)) return;
  await p.send('DevMode', 'Sandbox,collider'); let r = await p.until('Particle Accelerator', (x) => x.mode >= 0 && x.map === 'collider', 90000); if (!check('the accelerator opens', r.map === 'collider')) return;
  await p.send('DevSkip'); await p.rest(1500); await p.shot('tube-lab');
  const seen = [];
  for (const [i, at] of ['24.04,0.2,24.04,135', '34,0.2,0,180'].entries()) {
    const was = (await p.report()).tube;
    await p.send('DevTeleport', at); await p.rest(900); await p.shot('tube-in-' + i); await p.send('DevZap'); await p.rest(2500); await p.shot('tube-charging-' + i);
    r = await p.wait('it fires', (x) => x.tube[0] > was[0], 60000); r = await p.until('you changed', (x) => x.tube[3] > 0, 15000);
    check('whoever is in the tunnel changes', r.tube[1] > was[1] && r.tube[3] > 0 && !r.dead, r.tube.join()); seen.push(r.tube[3]); await p.shot('tube-changed-' + i);
    check('and still stands in the tunnel', r.head[1] > 0.1 && r.head[1] < 4.6 && Math.abs(Math.hypot(r.head[0], r.head[2]) - 34) < 3, `${r.head}`);
    // Out of there, or the next one gets you too
    await p.send('DevTeleport', '0,0.2,-6,0'); r = await p.wait('it wears off', (x) => x.tube[3] === 0, 120000); check('it wears off', r.tube[3] === 0, r.tube.join());
  }
  check('not the same every time', seen[0] !== seen[1], seen.join());
  const was = (await p.report()).tube;
  await p.send('DevTeleport', '3,0.2,33.8,270'); await p.rest(900); await p.shot('tube-point'); await p.send('DevZap');
  r = await p.wait('it fires', (x) => x.tube[0] > was[0], 60000); check('too near: not at once', !r.dead, r.tube.join());
  r = await p.wait('you blow up', (x) => x.dead, 60000); check('too near the collision: you blow up', r.dead && r.tube[2] > was[2], r.tube.join()); await p.shot('tube-boom');
  r = await p.wait('back again', (x) => !x.dead, 60000); check('and you come back', !r.dead);
  const n = r.tube[0]; r = await p.wait('it fires by itself', (x) => x.tube[0] > n, 120000); check('it fires by itself every twenty seconds', r.tube[0] > n, r.tube.join());
});

// ---------------------------------------------------------------- Snowball Fight: snow off the ground, three hits
await part('vrsnow', async () => {
  const [p, r0] = await putOnHeadset('vrsb');
  if (!check('VR starts', r0.vr)) return;
  const { button, rest } = handsOf(p);
  await p.send('DevMode', 'Snowball,snowforts'); let r = await p.until('Snowball Fight', (x) => x.mode >= 0 && x.map === 'snowforts', 90000); if (!check('Snowball Fight opens', r.map === 'snowforts')) return;
  await p.send('DevSkip'); r = await p.until('it starts', (x) => x.phase === 'Playing', 60000); await rest(); await p.rest(1500); await p.shot('snow-start');
  check('two teams of five', r.actors >= 10, `${r.actors}`);
  // Snow off the ground
  await p.page.evaluate(() => hand('right', 0.25, 0.86, -0.3, [0, 0, 0, 1])); await p.rest(900); await button('right', 'squeeze', 1);
  r = await p.until('a snowball', (x) => x.mess.has === 'Snowball', 15000); check('you close your hand on snow: a snowball', r.mess.has === 'Snowball', JSON.stringify(r.mess));
  await p.page.evaluate(() => hand('right', 0.15, 1.35, -0.4, [0, 0, 0, 1])); await p.rest(700); await p.shot('snow-ball');
  const lobs = r.mess.lobs;
  await p.page.evaluate(() => hand('right', 0.2, 1.7, 0.1, [0, 0, 0, 1])); await p.rest(500); await p.page.evaluate(() => hand('right', 0.1, 1.55, -0.6, [0, 0, 0, 1])); await p.rest(120); await button('right', 'squeeze', 0);
  r = await p.until('it flies', (x) => x.mess.lobs > lobs, 15000); check('let go and it flies', r.mess.lobs > lobs, `${r.mess.lobs}`); await p.shot('snow-throw');
  // The others are at it as well
  r = await p.wait('somebody is a snowman', (x) => x.mess.men > 0, 240000); check('three hits and somebody is a snowman', r.mess.men > 0, JSON.stringify(r.mess)); await p.shot('snow-man');
  check('snow sticks to people', r.mess.stuck > 2, `${r.mess.stuck}`);
});

await part('vrpeople', async () => {
  const [p, r0] = await putOnHeadset('vrq');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);

  // You're the monster: take somebody in your fist and pull them apart. Only touching them does nothing.
  await p.send('DevUnlock'); await p.send('DevMonster', 0); await rest();
  await p.send('DevMode', 'BeTheMonster,parkinglot');
  let m = await p.until("you're the monster", (x) => x.mode >= 0 && x.look === 0, 60000);
  await p.send('DevSkip'); await p.rest(1000);
  await p.send('DevTeleport', '0,0,0,0'); await p.send('DevBot', '0,0,1,180'); await p.rest(2500);
  m = await p.report();
  check('a monster that only stands next to you does not kill you', m.botAlive && m.bot === '', `${m.botAlive} ${m.bot} ${m.botAt}`);
  await p.shot('monster-near');
  const tear = async (part) => {
    await button('right', 'squeeze', 0); await p.send('DevPart', part);
    const f = (await p.report()).found;
    await put('right', f); await button('right', 'squeeze', 1); await p.rest(400);
    // Look after every pull: what's torn off grows back in the end, and this machine is slow.
    let r;
    for (let i = 1; i <= 4; i++) {
      r = await put('right', [f[0] + (part === 'Head' ? 0.04 : 0.16) * i, f[1] + (part === 'Head' ? 0.16 : 0.03) * i, f[2] - 0.03 * i]);
      if (r.bot.includes(part) || !r.botAlive) break;
    }
    return r;
  };
  await p.send('DevPart', 'Chest');
  await put('left', (await p.report()).found); await button('left', 'squeeze', 1); await p.rest(1200);
  m = await p.report(); await p.shot('monster-grab');
  if (check('a monster takes a living monkey in its fist', m.botHeld >= 0 && m.botAlive, `held by ${m.botHeld} alive ${m.botAlive}`)) {
    const l = m.left;
    await put('left', [l[0], l[1] + 0.35, l[2]]); await p.rest(700); await p.shot('monster-lift');
    m = await p.report();
    check('and lifts it off the ground', m.botAt[1] > 0.15, `${m.botAt}`);
    m = await tear('LeftArm'); await p.shot('monster-arm');
    check('its other hand tears an arm off', m.bot.includes('LeftArm') && m.botAlive, `${m.bot} alive ${m.botAlive}`);
    check('and they scream', (await p.report()).said.includes('Scream'), (await p.report()).said);
    m = await tear('Head'); await p.shot('monster-head');
    check('and the head, and that is the end of it', m.bot.includes('Head') && !m.botAlive, `${m.bot} alive ${m.botAlive}`);
    await p.rest(1200); m = await p.report(); await p.shot('monster-body');
    check("what's left of them stays in your fist", m.botHeld >= 0 && m.botSeen > 3 && m.bot.includes('Head'), `held by ${m.botHeld}, ${m.botSeen} pieces to see, gone: ${m.bot}`);
    await button('left', 'squeeze', 0); await button('right', 'squeeze', 0); await p.rest(1500); await p.shot('monster-after');
  }

  // With your own finger and thumb: one finger off somebody's hand.
  await rest(); await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox for fingers', (x) => x.mode >= 0 && x.map === 'town' && x.look !== 0); await p.send('DevSkip'); await p.rest(1200);
  await p.send('DevTeleport', '0,0,14,0'); await p.send('DevBot', '0.1,0,14.75,180'); await p.rest(1500);
  await p.send('DevPart', '8'); // the first finger of its left hand
  let f = (await p.report()).found, r = await put('right', [f[0], f[1] + 0.2, f[2]]); // not into the ground: that pushes you away
  const off = [0, 1, 2].map((c) => r.pinch[c] - r.right[c]);
  await p.send('DevPart', '8'); f = (await p.report()).found;
  // Its hand lies on the ground, and yours can't go through that: a little higher, where the finger starts.
  await put('right', [0, 1, 2].map((c) => f[c] - off[c] + (c === 1 ? 0.06 : 0))); await p.shot('finger-near');
  await button('right', 'trigger', 1); await p.rest(500); await p.shot('finger-pinch');
  const h = (await p.report()).right;
  for (let i = 1; i <= 5; i++) { r = await put('right', [h[0] + 0.02 * i, h[1] + 0.05 * i, h[2] - 0.05 * i]); if (i === 2) await p.shot('finger-pull'); if (r.botFingers < 6) break; }
  check('a finger comes off, and only that', r.botFingers === 5 && r.botAlive, `${r.botFingers} fingers left, gone: ${r.bot}`);
  await p.rest(700); r = await p.report(); await p.shot('finger-off');
  check("and it's between your fingers", r.holding, `holding ${r.holding}`);
  await p.page.context().close();
});

// The finishers: twelve films you're in yourself. Slowed down, so there's time to take pictures of all the shots.
await part('vrfilm', async () => {
  const [p, r0] = await putOnHeadset('vrf');
  if (!check('VR starts', r0.vr)) return;
  const all = ['SpinePull', 'BananaSplit', 'Meteor', 'PianoDrop', 'BlackHole', 'HomeRun', 'Woodchipper', 'Shark', 'RocketRide', 'FreezeShatter', 'Train', 'ThousandPunches'];
  const mine = share('vrfilm', 4)(all), dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
  await p.send('DevUnlock'); await p.rest(400);
  await p.send('DevMode', 'PvP,parkinglot'); await p.until('PvP for the finishers', (x) => x.mode >= 0 && x.map === 'parkinglot' && x.look !== 0); await p.send('DevSkip'); await p.rest(1500);
  await p.page.evaluate(() => { hand('left', -0.24, 1.0, -0.2, [0, 0, 0, 1]); hand('right', 0.24, 1.0, -0.2, [0, 0, 0, 1]); });
  for (const name of mine) {
    const id = all.indexOf(name) + 1, first = name === mine[0];
    if (!first) { await p.send('DevMode', 'PvP,parkinglot'); await p.rest(1500); await p.until('a fresh round', (x) => x.mode >= 0 && x.phase === 'Countdown', 60000); await p.send('DevSkip'); await p.rest(1500); }
    await p.send('DevSafe', 1); await p.until('alive for the film', (x) => !x.dead && x.phase === 'Playing', 60000); // (somebody may have shot you already)
    await p.send('DevMods', 0); await p.send('DevTeleport', '0,0,0,0'); await p.send('DevBot', '0.1,0,2,180'); await p.rest(900); // safe: or a bot shoots you after the film, and that's the next film
    const before = await p.report();
    // The first one goes through the rules: a shot that would have killed. The others just start.
    await p.send('DevFrames', 80); // (slow enough for this machine to take its pictures)
    await p.send(first ? 'DevFinish' : 'DevFilm', id);
    let r = await p.until(`${name} starts`, (x) => x.film === name, 20000);
    check(`${name}: the film starts`, r.film === name, r.film);
    check(`${name}: you're somewhere else`, r.head[1] > 300, r.head);
    let shots = 0;
    for (; shots < 26 && r.film === name; shots++) { await p.shot(`film-${name}-${String(shots).padStart(2, '0')}`); r = await p.report(); }
    if (r.film === name) { await p.send('DevFrames', 0); r = await p.until(`${name} ends`, (x) => x.film !== name, 30000); }
    await p.send('DevFrames', 0);
    check(`${name}: enough to see`, shots > 5, `${shots} pictures`);
    r = await p.until('back on the ground', (x) => x.film === '' && x.head[1] < 100, 15000);
    check(`${name}: you're back where you were`, dist(r.head, before.head) < 1.3 || r.dead, // (somebody may stand in that very spot)
      `${before.head} -> ${r.head}`);
    if (first) { await p.rest(900); r = await p.report(); check(`${name}: and that was the end of them`, r.score > before.score, `${before.score} -> ${r.score}`); }
    await p.shot(`film-${name}-after`);
  }
  await p.page.context().close();
});

// Guns: a bullet leaves a hole you can look through, and the sniper has a scope that shows what it will hit.
await part('vrguns', async () => {
  const [p, r0] = await putOnHeadset('vrg');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  let m;
  await p.send('DevUnlock'); await rest();
  await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox for guns', (x) => x.mode >= 0 && x.map === 'town' && x.look !== 0); await p.send('DevSkip'); await p.rest(1200);
  await p.send('DevTeleport', '0,0,14,0'); await p.send('DevBot', '0.1,0,16,180'); await p.rest(1200);
  /** Pulls the trigger, and counts the holes that makes in anybody. */
  const fire = async () => {
    const had = (await p.report()).allHoles;
    await button('right', 'trigger', 1);
    let holes = 0;
    for (let i = 0; i < 5; i++) { holes = Math.max(holes, (await p.report()).allHoles - had); if (i === 2) await button('right', 'trigger', 0); await p.rest(120, 1); }
    return holes;
  };
  for (const [name, id] of [['Pistol', 1], ['Shotgun', 3], ['Sniper', 4]]) {
    await p.send('DevBot', name === 'Shotgun' ? '0.1,0,17.8,180' : '0.1,0,15.6,180'); await p.send('DevGun', id); await p.rest(900); // any closer and a shotgun leaves nobody to look at
    m = await p.report();
    await put('right', [m.botAt[0] + 0.01, 0.42, m.head[2] + 0.3]);
    if (name === 'Pistol') await p.shot('gun-aim');
    const holes = await fire();
    m = await p.report(); await p.shot(`hole-${name}`);
    check(`${name}: a hole right through`, holes > 0, `${holes} holes, alive ${m.botAlive}`);
    if (!m.botAlive) check(`${name}: the body stays there`, m.botSeen > 3, `${m.botSeen} pieces to see`);
    await rest(); await p.send('DevTeleport', '0.1,0,14.9,0'); await p.rest(900); await p.shot(`hole-${name}-close`);
    await p.send('DevTeleport', '0.1,0,16.35,180'); await p.rest(900); await p.shot(`hole-${name}-back`);
    await p.send('DevTeleport', '0,0,14,0'); await p.rest(500);
  }
  check('people you shoot at have something to say', (await p.report()).said !== '', (await p.report()).said);
  // Fifteen metres of free plaza: past the ramps, the rail and the fountain.
  await p.send('DevTeleport', '7,0.1,-12,0'); await p.send('DevBot', '7.1,0.1,2.5,180'); await p.send('DevGun', 4); await p.rest(1100);
  m = await p.report(); await p.shot('scope-down');
  check('the scope is off while you hold the gun down', !m.scope);
  // The eyepiece eight centimetres in front of the right eye.
  await put('right', [m.head[0] + 0.055, m.head[1] - 0.12, m.head[2] + 0.13]); await p.rest(1200);
  m = await p.report(); await p.shot('scope');
  check('bring it to your eye and the scope is on', m.scope, `head ${m.head} right ${m.right}`);
  // Alone in the cross: another bot or something left lying about could have pushed it aside.
  for (let i = 0; i < 4; i++) { await p.send('DevBot', `${m.right[0] - 0.02},0.1,-5,180`); await p.rest(700); const b = (await p.report()).botAt; if (Math.abs(b[0] - m.right[0]) < 0.12) break; }
  await p.send('DevClock', 0); await p.rest(400); // by day: the night comes round in this town
  await p.shot('scope-target');
  const through = await p.light(0.655, 0.34, 0.04, 0.08);
  check('you can see through the scope', through > 60, `${through} of 255`);
  const hit = await fire();
  m = await p.report(); await p.shot('scope-shot');
  check('what is in the cross gets hit', hit > 0, `${hit} holes, bot at ${m.botAt}`);
  await p.page.context().close();
});

// Abilities, mods, the sandbox's gadgets and what you can wear.
await part('vrpowers', async () => {
  const which = share('vrpowers', 2)(['0', '1']);
  const [p, r0] = await putOnHeadset('vpw');
  if (!check('VR starts', r0.vr)) return;
  const { put, rest } = handsOf(p);
  await p.send('DevUnlock'); await rest();
  await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox for powers', (x) => x.mode >= 0 && x.map === 'town' && x.look !== 0); await p.send('DevSkip'); await p.rest(1200);
  let m;
  const far = (a, b) => Math.hypot(a[0] - b[0], a[2] - b[2]);
  if (which.includes('0')) {
    const ABILITY = { Grapple: [0.9, 1500], Teleport: [0, 600], Clone: [0, 700], ForceGrab: [0.9, 900], Giant: [0, 1500], Tiny: [0, 1500], Wings: [0, 900], Bubble: [0, 700], Lightning: [0, 500], IceFloor: [0, 700], Magnet: [0, 900] };
    const names = Object.keys(ABILITY), first = (await p.report()).firstPower;
    for (const [i, name] of names.entries()) {
      await rest(); await p.send('DevTeleport', '0,0,14,0'); await p.rest(400); await p.send('DevBot', '0.1,0,18,180'); await p.rest(700);
      const was = await p.report();
      await put('right', [was.head[0] + 0.15, was.head[1] - 0.1, was.head[2] + 0.35]);
      await p.send('DevAbility', first + i); await p.rest(ABILITY[name][1]);
      m = await p.report(); await p.shot(`power-${name}`);
      console.log(`      ${name}: caught ${was.caught} -> ${m.caught}, size ${m.bulk}, doing ${m.doing}, moved ${far(m.head, was.head).toFixed(2)}`);
      if (name === 'Giant') check('Giant makes you big', m.bulk > 1.3, String(m.bulk));
      if (name === 'Tiny') check('Tiny makes you small', m.bulk < 0.75, String(m.bulk));
      if (name === 'Teleport') check('Teleport takes you somewhere', far(m.head, was.head) > 1.5, far(m.head, was.head).toFixed(2));
      if (['Lightning', 'ForceGrab'].includes(name)) check(`${name} gets somebody`, m.caught > was.caught, `${was.caught} -> ${m.caught}`);
      if (name === 'Wings' || name === 'Bubble') check(`${name} shows`, m.doing.includes(name), m.doing);
      await p.until(`${name} is over`, (x) => Math.abs(x.bulk - 1) < 0.03, 120000); // ten seconds in the game
    }
    for (const mod of ['BigHead', 'Tiny', 'Giant', 'Ghost', 'Disco', 'Rainbow', 'Trails', 'UpsideDown', 'SlowMotion', 'Spider', 'Sticky']) {
      await p.send('DevMod', mod); await p.rest(1100); await p.shot(`mod-${mod}`); m = await p.report();
      if (mod === 'Giant') check('the Giant mod works', m.bulk > 1.3, String(m.bulk));
      if (mod === 'Tiny') check('the Tiny mod works', m.bulk < 0.75, String(m.bulk));
      await p.send('DevMod', mod); await p.rest(500);
    }
    await p.until('normal again', (x) => Math.abs(x.bulk - 1) < 0.03, 15000);
  }
  if (which.includes('1')) {
    const clear = async () => { await p.send('DevClear'); await p.rest(500); };
    /** Something goes there; did it do anything while you wait? */
    const gadget = async (name, things, you, ms, pictures = 1) => {
      await clear(); await rest(); await p.send('DevTeleport', you); await p.rest(500);
      const was = (await p.report()).worked;
      for (const t of things) { await p.send('DevSpawn', t); await p.rest(120); }
      for (let i = 0; i < pictures; i++) { await p.rest(ms / pictures); await p.shot(`gadget-${name}${pictures > 1 ? '-' + i : ''}`); }
      m = await p.report();
      check(`${name} works`, m.worked > was, `${was} -> ${m.worked}`);
    };
    // The new things are all there, solid, and stay up on the floor.
    await clear(); await rest(); await p.send('DevTeleport', '0,0,12,0');
    { const had = (await p.report()).things, more = ['Tyre', 'Pallet', 'Wheelchair', 'OldTelly', 'TallClock', 'Cooker', 'Boombox', 'StrawberryCake', 'Plunger', 'Microwave', 'SchoolDesk', 'HospitalBed', 'PicnicTable', 'AngryGnome'];
      for (let i = 0; i < more.length; i++) { await p.send('DevSpawn', `${more[i]},${-6 + (i % 5) * 3},0.4,${16 + Math.floor(i / 5) * 2.6},${i * 25}`); await p.rest(150); }
      await p.rest(1500); await p.shot('new-things'); const now = (await p.report()).things;
      check('the new sandbox things are all there', now - had === more.length, `${had} -> ${now}`); await clear(); }
    await gadget('trampoline', ['Trampoline,0,0,17,0', 'Ball,0,3,17,0', 'Crate,0.2,5,17,0'], '0,0,14,0', 1800, 2);
    let r = await p.report(); await p.send('DevTeleport', '0,1.2,17,0');
    let top = 0; for (let i = 0; i < 14; i++) { await p.rest(110); r = await p.report(); top = Math.max(top, r.head[1]); }
    check('and throws you up', top > 2.4, top.toFixed(2));
    await gadget('speedpad', ['SpeedPad,0,0,17,90', 'Ball,0,1.2,17,0'], '0,0,14,0', 700);
    await gadget('portals', ['Doorway,-1.6,0,17,180', 'Doorway,1.6,0,17,180', 'Ball,-1.6,0.7,17,0'], '0,0,14,0', 2500); // in the middle of it: from above it only bounces off the frame
    await p.send('DevTeleport', '-1.6,0,17,0'); await p.rest(700); r = await p.report();
    check('walk in one portal, out of the other', r.head[0] > 0.6, r.head.map((x) => x.toFixed(2)).join(','));
    await gadget('booster', ['Booster,0,0,17,0'], '0,0,13,0', 4200, 3);
    await gadget('fan', ['BigFan,-1.5,0,17,90', 'BeachBall,0,0.3,17,0'], '0,0,14,0', 900);
    await gadget('magnet', ['MagnetBall,0,0,17,0', 'Crate,-2.5,0,17.5,0', 'Cone,2,0,17,0', 'BowlingBall,1.6,0,15.6,0'], '0,0,13.4,0', 1800, 2);
    await gadget('fireworks', ['Fireworks,0,0,19,0'], '0,0,13,0', 7600, 4);
    await gadget('disco', ['DiscoBall,0,0,17,0', 'SmokeMachine,-1.2,0,17,120'], '0,0,14,0', 2200, 2);
    await gadget('pins', ['Pin,0,0,18,0', 'Domino,1.8,0,16,0', 'BowlingBall,0.05,2.5,18.3,0'], '0,0,14,0', 1500);
    await gadget('glass', ['GlassPane,0,0,17,0', 'Boulder,0.1,6,17,0'], '0,0,14,0', 1800, 2);
    await gadget('duck', ['BigDuck,0,3.6,17,150', 'Snowman,1.6,0,17,180', 'Piano,-1.8,3.4,17.5,180', 'JellyCube,0,0,19,0'], '0,0,14,0', 1900);
    await clear();
    await p.send('DevSpawn', 'Dynamite,0,7,18,0'); await p.rest(1700); await p.shot('gadget-dynamite'); await p.rest(500);
    r = await p.report(); check('dynamite goes off when it lands hard', r.booms > 0, String(r.booms));
    // Every bundle on you, in a mirror of the world: a picture from outside.
    await p.send('DevHub'); await p.until('back in the lab', (x) => x.mode < 0, 60000); await p.rest(1500);
    for (const b of ['BundleSamurai', 'BundleOutlaw', 'BundleAstro', 'BundlePirate', 'BundleMafia']) {
      await p.send('DevWear', b); await p.rest(400); m = await p.report();
      check(`${b} is on you`, m.wears.split(',')[0] !== '' && m.wears.split(',')[2] !== '', m.wears);
      await p.send('DevWear', b); await p.rest(200);
    }
  }
});

// The odd shop upstairs: things you hold down, throw, charge, hang on or put to your mouth.
await part('vrodd', async () => {
  const [p, r0] = await putOnHeadset('vro');
  if (!check('VR starts', r0.vr)) return;
  const { button, put, rest } = handsOf(p);
  await p.send('DevUnlock'); await rest();
  await p.send('DevMode', 'Sandbox,town'); await p.until('Sandbox for odd things', (x) => x.mode >= 0 && x.map === 'town' && x.look !== 0); await p.send('DevSkip'); await p.rest(1200);
  let m;
  /** Somebody in front of you, this in your hand, pointed at their chest. */
  const ready = async (gun, away = 1.6, y = 0.42) => {
    await rest(); await button('right', 'trigger', 0);
    await p.send('DevTeleport', '0,0,14,0'); await p.rest(500);
    for (let i = 0; i < 4; i++) { await p.send('DevBot', `0.1,0,${14 + away},180`); await p.rest(500); m = await p.report(); if (m.botAlive && Math.hypot(m.botAt[0] - 0.1, m.botAt[2] - 14 - away) < 0.4) break; }
    await p.send('DevGun', gun); await p.rest(700);
    m = await p.report();
    await put('right', [m.botAt[0] + 0.01, y, m.head[2] + 0.3]);
    m = await p.report();
  };
  const pull = async (ms) => { await button('right', 'trigger', 1); await p.rest(ms); };
  const odd = async () => (await p.report()).odd;
  const half = share('vrodd', 2)([0, 1]);

  let was; if (half.includes(0)) {
  await ready('Flamer', 2.2); was = m.odd[0];
  await pull(900); await p.shot('odd-flamer'); await button('right', 'trigger', 0); await p.rest(500); await p.shot('odd-burning');
  check('fire sets people on fire', (await odd())[0] > was, `${was} -> ${await odd()}`);

  await ready('FreezeGun', 2.4); was = m.odd[1];
  await pull(250); await p.shot('odd-freeze'); await button('right', 'trigger', 0); await p.rest(300); await p.shot('odd-frozen');
  check('the freeze gun freezes', (await odd())[1] > was, `${was} -> ${await odd()}`);

  for (let i = 0; i < 6; i++) { // (somebody who walks off before it gets there isn't hit)
    await ready('Harpoon', 5); if (i === 0) was = m.odd[2];
    await pull(200); if (i === 0) await p.shot('odd-harpoon'); await button('right', 'trigger', 0); await p.rest(500);
    if ((await odd())[2] > was) break;
  }
  check('the harpoon pulls them over', (await odd())[2] > was, `${was} -> ${await odd()}`);

  for (let i = 0; i < 8; i++) { // it takes a second to charge: somebody who moves in that time isn't hit
    await ready('Railgun', 4);
    await pull(300); if (i === 0) await p.shot('odd-charge'); await p.rest(1100, 16); if (i === 0) await p.shot('odd-rail'); await button('right', 'trigger', 0); await p.rest(500);
    m = await p.report(); if (!m.botAlive || m.allHoles > 0) break;
  }
  m = await p.report(); check('the railgun goes through somebody', !m.botAlive || m.allHoles > 0, `alive ${m.botAlive}, ${m.allHoles} holes`);

  await ready('BlackHole', 6); was = m.odd[3];
  await pull(200); await button('right', 'trigger', 0); await p.rest(1100); await p.shot('odd-hole'); await p.rest(900); await p.shot('odd-hole-2');
  check('a black hole opens', (await odd())[3] > was, `${was} -> ${await odd()}`); await p.rest(3500);

  }
  if (half.includes(1)) {
  for (const [gun, ms] of [['Grenade', 3200], ['StickyBomb', 3600], ['Boomerang', 1700]]) {
    await ready(gun, 3); m = await p.report(); const h = m.right;
    await button('right', 'trigger', 1); await p.rest(250); await p.shot(`odd-${gun}`);
    await put('right', [h[0], h[1] + 0.12, h[2] + 0.15]); await button('right', 'trigger', 0); await p.rest(350); await p.shot(`odd-${gun}-flies`);
    await p.rest(ms); await p.shot(`odd-${gun}-after`);
  }
  for (const gun of ['PlungerGun', 'Firework', 'DoubleBarrel', 'GoldCannon', 'Chainsaw']) {
    await ready(gun, gun === 'Chainsaw' ? 0.9 : gun === 'GoldCannon' ? 9 : 4);
    await pull(180); await p.shot(`odd-${gun}`); await p.rest(gun === 'Chainsaw' ? 1500 : 200); await button('right', 'trigger', 0); await p.rest(400); await p.shot(`odd-${gun}-after`);
  }
  for (const gun of ['WarHammer', 'FryingPan', 'BigFish', 'RubberChicken']) { await ready(gun, 1.1, 0.7); await p.shot(`odd-${gun}`); await put('right', [m.botAt[0], 0.35, m.head[2] + 0.55]); await p.shot(`odd-${gun}-hit`); }

  // And the "Weapon" (not weapon): to your mouth, and away again.
  await ready('Vape'); was = m.puffs; await p.shot('odd-vape');
  let v; for (const y of [0.17, 0.2, 0.14]) { m = await p.report(); v = await put('right', [m.head[0], m.head[1] - y, m.head[2] + 0.13]); await p.rest(900); v = await p.report(); if (v.drawn > 0.2) break; }
  check('put it to your mouth and you breathe in', v.drawn > 0.2, `${v.drawn} s, head ${v.head} right ${v.right}`);
  await rest(); await p.rest(700); await p.shot('odd-vape-cloud'); m = await p.report();
  check('take it away and a cloud comes out', m.puffs > was, `${was} -> ${m.puffs}`);
  }
  await p.page.context().close();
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
  let rb = await b.until('the second one meets the first', (x) => x.room === code && x.players === 2, 180000);
  let ra = await a.until('the first one meets the second', (x) => x.room === code && x.players === 2, 90000);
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
  // Skis are only for skiing: nobody sees yours any more once you're back.
  await a.send('DevMode', 'Skiing,mountain');
  let r = await b.until('you see the other one on skis', (x) => x.map === 'mountain' && x.othersShod === 1, 120000);
  await a.send('DevHub');
  r = await b.until('both back in the lab', (x) => x.map === 'hub', 120000); await wait(3000); r = await b.report();
  check('and without skis back in the lab', r.map === 'hub' && r.othersShod === 0, `${r.map} ${r.othersShod}`);
  await a.send('DevMode', 'Infection,school');
  r = await b.until('guest follows into the game', (x) => x.map === 'school' && x.mode >= 0 && x.actors > 1);
  check('guest is in the same round', r.map === 'school', JSON.stringify(r));
  await a.send('DevSkip'); await a.send('DevTorch', 1); await wait(6000); await b.shot('playing');
  await a.page.close();
  r = await b.until('guest becomes host when the host leaves', (x) => x.host && x.room === 'APES' && /the host/.test(x.status), 60000);
  check('room survives the host leaving', r.host, JSON.stringify(r));
  await b.send('DevPublic');
  r = await b.until('public room', (x) => x.host && x.room !== 'APES' && /public/.test(x.status));
  check('the public button finds a room', /public/.test(r.status), r.status);
  r = await b.until('the vote for a map', (x) => x.stage === 1, 150000);
  await b.send('DevTeleport', '0,0,8.6,0'); await wait(900); await b.shot('vote-map');
  r = await b.until('then the vote for a mode', (x) => x.stage === 2 || x.map !== 'hub' && x.mode >= 0, 50000); // the raceway, the stadium... only have one mode: no vote
  await wait(900); await b.shot('vote-mode');
  r = await b.until('then it starts', (x) => x.mode >= 0 && x.map !== 'hub' && x.stage !== 2, 60000);
  check('a public room votes and then plays', r.map !== 'hub', `${r.map} ${r.goal}`);
  await done();
});

/** Two of you in the open world: the one who isn't the host drives, and sees what the other one holds. */
await part('friends', async () => {
  const { PeerServer } = await import('peer');
  const port = 20000 + Math.floor(Math.random() * 20000);
  PeerServer({ port, host: '127.0.0.1' });
  for (let i = 0; i < 50; i++) { try { await fetch(`http://127.0.0.1:${port}/`); break; } catch { await wait(100); } }
  const [a, b, done] = await twoPlayers('CARS', `ws://127.0.0.1:${port}/peerjs`);
  // Two islands on a machine without a graphics card: a picture can take so long that the other side thinks you're gone. Only draw what's looked at.
  await a.send('DevBlind', 1); await b.send('DevBlind', 1);
  const look = async (name) => { await b.send('DevBlind', 0); await b.shot(name); await b.send('DevBlind', 1); };
  await a.send('DevMode', 'OpenWorld,island');
  let r = await b.until('the guest is in the open world', (x) => x.map === 'island' && x.mode >= 0, 180000);
  await a.until('the host too', (x) => x.map === 'island' && x.mode >= 0, 120000);
  await a.send('DevSkip'); await a.send('DevSafe', 1); await b.send('DevSafe', 1); await b.until('it starts', (x) => x.phase === 'Playing', 60000); await wait(3000);
  // The parked car and the jeep, one after another.
  for (const [name, at] of [['car', '-6,0.1,-47,0'], ['jeep', '-55,0.1,-64.2,0']]) {
    await b.send('DevTeleport', at); await b.send('DevLook', 14); await b.rest(2500); await look('guest-at-' + name);
    await b.page.keyboard.press('f', { delay: 400 });
    r = await b.until(`the guest sits in the ${name}`, (x) => x.ride, 15000);
    if (!check(`a guest gets into the ${name}`, !!r.ride, JSON.stringify(r.ride))) continue;
    const was = r.ride.at; await b.page.keyboard.down('w');
    r = await b.until(`the guest drives the ${name}`, (x) => x.ride && Math.hypot(x.ride.at[0] - was[0], x.ride.at[2] - was[2]) > 4, 30000);
    await b.page.keyboard.up('w'); await look('guest-drives-' + name);
    check(`a guest drives the ${name}`, r.ride && Math.hypot(r.ride.at[0] - was[0], r.ride.at[2] - was[2]) > 4, `${was} -> ${r.ride && r.ride.at}`);
    await b.page.keyboard.press('f', { delay: 400 }); await b.until('and out again', (x) => !x.ride, 15000);
  }
  // Flags and flares: the other one sees the cloth and the smoke, not a bare stick.
  await a.send('DevTeleport', '-6,0.1,-40,180'); await b.send('DevTeleport', '-6,0.1,-43,0'); await b.send('DevLook', 0);
  for (const [name, gun] of [['flag', 'FlagBlue'], ['flare', 'PyroRed'], ['pint', 'Beer']]) { await a.send('DevGun', gun); await wait(4000); await b.rest(1500); r = await b.report(); check(`you see the other one's ${name}`, r.othersHold === gun, r.othersHold); await look('sees-' + name); }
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
