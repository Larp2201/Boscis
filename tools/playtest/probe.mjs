// TEMPORARY: which free service really passes messages between two strangers?
import { chromium } from 'playwright';
import http from 'node:http';
import fs from 'node:fs';
import mqtt from 'mqtt';
const wait = (ms) => new Promise((ok) => setTimeout(ok, ms)), rnd = () => Math.random().toString(36).slice(2, 10);
const lib = fs.readFileSync('node_modules/peerjs/dist/peerjs.min.js', 'utf8');
const srv = http.createServer((q, r) => { r.writeHead(200, { 'Content-Type': 'text/html' }); r.end('<title>x</title>'); });
await new Promise((ok) => srv.listen(0, '127.0.0.1', ok));
const url = `http://127.0.0.1:${srv.address().port}/`;

async function official() {
  const b = await chromium.launch(), pages = [];
  for (const n of ['A', 'B']) {
    const p = await (await b.newContext()).newPage();
    p.on('console', (m) => console.log('official', n, m.text().slice(0, 330)));
    await p.addInitScript(() => { const R = WebSocket; window.WebSocket = class extends R { constructor(u) { super(u); console.log('dial', u); this.addEventListener('message', (e) => console.log('<-', e.data)); this.addEventListener('close', (e) => console.log('closed', e.code, e.reason)); } send(t) { console.log('->', t); super.send(t); } }; });
    await p.goto(url); await p.addScriptTag({ content: lib }); pages.push(p);
  }
  const id = 'bprobe' + rnd();
  await pages[0].evaluate((id) => { window.p = new Peer(id); p.on('connection', (c) => c.on('data', (d) => console.log('GOT', d))); p.on('error', (e) => console.log('ERR', e.type)); }, id);
  await wait(3000);
  await pages[1].evaluate((id) => { window.p = new Peer(); p.on('error', (e) => console.log('ERR', e.type)); p.on('open', () => { const c = p.connect(id); c.on('open', () => { console.log('CONNECTED'); c.send('hello'); }); }); }, id);
  await wait(14000);
  await b.close();
}
async function raw(tag, base, extra) {
  const sock = (id) => new Promise((ok) => { const got = [], w = new WebSocket(`${base}?key=peerjs&id=${id}&token=${rnd()}&version=1.5.5`); w.onmessage = (e) => { got.push(e.data.slice(0, 120)); ok({ id, w, got }); }; w.onclose = (e) => { got.push('closed ' + e.code); ok({ id, w, got }); }; w.onerror = () => { }; setTimeout(() => ok({ id, w, got }), 8000); });
  const a = await sock('bp' + rnd()), b = await sock('bp' + rnd());
  for (let i = 0; i < 3; i++) { if (b.w.readyState === 1) b.w.send(JSON.stringify({ type: 'OFFER', payload: { sdp: { type: 'offer', sdp: 'x' + i }, type: 'data', connectionId: 'dc_' + rnd() }, dst: a.id, ...extra(b) })); await wait(1000); }
  await wait(7000);
  console.log('raw', tag, 'A', JSON.stringify(a.got), 'B', JSON.stringify(b.got)); a.w.close(); b.w.close();
}
async function broker(u) {
  const t0 = Date.now(), topic = 'boscis5/' + rnd(), log = [];
  const mk = (n, o) => new Promise((ok) => { const c = mqtt.connect(u, { reconnectPeriod: 0, connectTimeout: 8000, ...o }); c.on('connect', () => { log.push(n + ' in ' + (Date.now() - t0)); ok(c); }); c.on('error', (e) => { log.push(n + ' ' + e.message); ok(null); }); c.on('close', () => log.push(n + ' closed')); });
  const a = await mk('A', { will: { topic: topic + '/room', payload: 'gone', retain: false } }); if (!a) return console.log('mqtt', u, log.join('; '));
  await new Promise((ok) => a.subscribe(topic + '/#', { qos: 1 }, ok)); a.publish(topic + '/room', 'host is a', { retain: true, qos: 1 });
  const b = await mk('B', {}); if (!b) return console.log('mqtt', u, log.join('; '));
  let sent = 0; a.on('message', (t, m) => { if (t.endsWith('/x')) log.push(`A got ${m.length} after ${Date.now() - sent}`); });
  b.on('message', (t, m, p) => log.push(`B got ${String(m).slice(0, 20)} retained ${p.retain} after ${Date.now() - sent}`));
  sent = Date.now(); b.subscribe(topic + '/room'); await wait(1500);
  for (let i = 0; i < 3; i++) { sent = Date.now(); b.publish(topic + '/x', 'y'.repeat(3000)); await wait(900); }
  a.publish(topic + '/room', '', { retain: true }); await wait(500); a.stream.destroy(); await wait(2500);
  console.log('mqtt', u, log.join('; ')); b.end(true);
}
const safe = (p) => p.catch((e) => console.log('FAILED', e.message));
await Promise.all([safe(official()),
  safe(raw('no src', 'wss://0.peerjs.com/peerjs', () => ({}))), safe(raw('src', 'wss://0.peerjs.com/peerjs', (b) => ({ src: b.id }))), safe(raw('port', 'wss://0.peerjs.com:443/peerjs', () => ({}))),
  ...['wss://broker.hivemq.com:8884/mqtt', 'wss://broker.emqx.io:8084/mqtt', 'wss://test.mosquitto.org:8081/mqtt', 'wss://mqtt.eclipseprojects.io:443/mqtt', 'wss://public.mqtthq.com:8084/mqtt'].map((u) => safe(broker(u)))]);
process.exit(0);
