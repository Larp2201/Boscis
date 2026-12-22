import { createRequire } from 'node:module'; import http from 'node:http'; import fs from 'node:fs';
const require = createRequire(process.env.REAL ? import.meta.url : '/opt/node22/lib/node_modules/'); const { chromium } = require('playwright');
const lib = fs.readFileSync(process.argv[2], 'utf8');
const shim = `
var HEAPU8=new Uint8Array(4e6),HEAPF32=new Float32Array(HEAPU8.buffer),LibraryManager={library:{}},top_=1024;
function autoAddDeps(){} function mergeInto(a,b){Object.assign(a,b)}
function UTF8ToString(p){let e=p;while(HEAPU8[e])e++;return new TextDecoder().decode(HEAPU8.slice(p,e))}
function str(s){const b=new TextEncoder().encode(s),p=top_;HEAPU8.set(b,p);HEAPU8[p+b.length]=0;top_=(top_+b.length+1)%2e6+1024;return p}
${lib}
var L=LibraryManager.library;for(const k in L)if(k[0]==='$'&&!k.endsWith('__deps'))window[k.slice(1)]=L[k];
var log=[],open={},got=[],name,host;
var conn='dc_'+Math.random().toString(36).slice(2,13);function post(o){L.BoscisWireSocketSend(str(JSON.stringify(o)))}
function begin(n,h){name=n;host=h;L.BoscisWireSocket(7,str('wss://0.peerjs.com/peerjs?key=peerjs&version=1.5.4&id='+n+'&token=t'+Math.random()))}
setInterval(()=>{let n;while((n=L.BoscisWireNext(3e6,9e5))>0){const k=HEAPU8[3e6],id=HEAPU8[3e6+1]|HEAPU8[3e6+2]<<8,d=HEAPU8.slice(3e6+5,3e6+n),t=new TextDecoder().decode(d);log.push(k+':'+id);
 if(k===2){const m=JSON.parse(t);log.push(m.type);if(m.type==='OFFER'){L.BoscisWireStart(1,0);L.BoscisWireRemote(1,1,str(m.payload.sdp.sdp));window.other=m.src;conn=m.payload.connectionId}
  if(m.type==='ANSWER')L.BoscisWireRemote(0,0,str(m.payload.sdp.sdp));
  if(m.type==='CANDIDATE')L.BoscisWireCandidate(host?1:0,str(m.payload.candidate.candidate),str(m.payload.candidate.sdpMid),m.payload.candidate.sdpMLineIndex)}
 if(k===4)post(host?{type:'ANSWER',payload:{sdp:{type:'answer',sdp:t},type:'data',connectionId:conn},dst:window.other}:{type:'OFFER',payload:{sdp:{type:'offer',sdp:t},type:'data',connectionId:conn,label:conn,serialization:'raw',reliable:true},dst:window.hostid});
 if(k===5){const c=t.split('\\n');post({type:'CANDIDATE',payload:{candidate:{candidate:c[2],sdpMid:c[0],usernameFragment:(/ ufrag (\\S+)/.exec(c[2])||['',''])[1],sdpMLineIndex:+c[1]},type:'data',connectionId:conn},dst:host?window.other:window.hostid})}
 if(k===6)open[id]=1; if(k===7)got.push(d.length+':'+d[0]); if(k===8)log.push('closed')}},10);
function send(peer,len,v,sure){HEAPU8.fill(v,2.5e6,2.5e6+len);L.BoscisWireSend(peer,2.5e6,len,sure)}
`;
const s = http.createServer((q, r) => { r.writeHead(200, { 'Content-Type': 'text/html' }); r.end((process.env.REAL?'':'<script>window.boscisMatchmaker="ws://127.0.0.1:9123/peerjs"</script>')+'<script>' + shim + '</script>'); });
await new Promise(ok => s.listen(0, '127.0.0.1', ok));
const b = await chromium.launch({ args: ['--disable-features=WebRtcHideLocalIpsWithMdns'] }), pages = [];
for (let i = 0; i < 2; i++) { const p = await (await b.newContext()).newPage(); p.on('console', m => console.log(i, m.text())); p.on('pageerror', e => console.log(i, 'PAGEERR', e.message)); await p.goto('http://127.0.0.1:' + s.address().port); pages.push(p); }
const HOST='boscis5-'+Math.random().toString(36).slice(2,8).toUpperCase(), GUEST='boscis5-guest-'+Math.random().toString(16).slice(2).padEnd(32,'a');
const [h, g] = pages, wait = ms => new Promise(r => setTimeout(r, ms));
await h.evaluate((x) => begin(x, true), HOST); await wait(3000);
await g.evaluate((x) => begin(x, false), GUEST); await wait(400); await wait(3000); await g.evaluate((x) => { window.hostid = x; L.BoscisWireStart(0, 1); }, HOST); await wait(8000);
await h.evaluate(() => { send(1, 5000, 42, 1); send(1, 100, 9, 0); }); await g.evaluate(() => { for (let i = 0; i < 50; i++) send(0, 120, i, 1); send(0, 60000, 77, 1); }); await wait(800);
for (const p of pages) console.log(await p.evaluate(() => JSON.stringify({ open, n: got.length, first: got.slice(0, 3), last: got.at(-1), log: log.filter(x => /[A-Z]|closed|^[1346]:/.test(x)).slice(0, 14) })));
await h.close(); await wait(1500); console.log('after host left:', await g.evaluate(() => log.includes('closed')));
await b.close(); s.close();
