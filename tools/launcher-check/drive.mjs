// node drive.mjs PORT STEPS.mjs OUTDIR : the launcher's real page driven through its debugging port
import { writeFileSync, mkdirSync } from 'node:fs';
import { pathToFileURL } from 'node:url';
const [port, file, out] = process.argv.slice(2);
mkdirSync(out, { recursive: true });
let list; for (let i = 0; i < 40; i++) { try { list = await (await fetch(`http://127.0.0.1:${port}/json`)).json(); if (list.find(p => p.type === 'page')) break; } catch (e) {} await new Promise(r => setTimeout(r, 300)); }
const ws = new WebSocket(list.find(p => p.type === 'page').webSocketDebuggerUrl);
let n = 0; const waits = {};
const send = (method, params = {}) => new Promise(res => { const id = ++n; waits[id] = res; ws.send(JSON.stringify({ id, method, params })); });
const errors = [];
ws.onmessage = e => { const m = JSON.parse(e.data); if (waits[m.id]) { waits[m.id](m); delete waits[m.id]; } else if (m.method === 'Runtime.exceptionThrown') errors.push((m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text) + ` (line ${m.params.exceptionDetails.lineNumber})`); };
const wait = ms => new Promise(r => setTimeout(r, ms));
const ev = async x => { const r = await send('Runtime.evaluate', { expression: x, returnByValue: true, awaitPromise: true }); return r.result?.exceptionDetails ? 'ERROR ' + (r.result.exceptionDetails.exception?.description || '') : r.result?.result?.value; };
const codes = { ArrowDown: 40, ArrowUp: 38, ArrowLeft: 37, ArrowRight: 39, Enter: 13, Escape: 27, Tab: 9, Home: 36, End: 35, PageDown: 34, PageUp: 33 };
const key = async (k, mod = 0) => { const vk = codes[k] ?? k.toUpperCase().charCodeAt(0), text = k.length === 1 ? k : k === 'Enter' ? '\r' : undefined; await send('Input.dispatchKeyEvent', { type: 'keyDown', key: k, code: k.length === 1 ? (/\d/.test(k) ? 'Digit' + k : 'Key' + k.toUpperCase()) : k, windowsVirtualKeyCode: vk, text, modifiers: mod }); await send('Input.dispatchKeyEvent', { type: 'keyUp', key: k, code: k, windowsVirtualKeyCode: vk, modifiers: mod }); await wait(60); };
const mouse = async (type, x, y, button = 'none', buttons = 0, extra = {}) => { await send('Input.dispatchMouseEvent', { type, x, y, button, buttons, clickCount: type === 'mouseMoved' || type === 'mouseWheel' ? 0 : 1, ...extra }); };
const at = async sel => JSON.parse(await ev(`(()=>{const e=${sel.startsWith('(') ? sel : `document.querySelector(${JSON.stringify(sel)})`};if(!e)return 'null';const b=e.getBoundingClientRect();return JSON.stringify({x:b.left+b.width/2,y:b.top+b.height/2,l:b.left,r:b.right,t:b.top,b:b.bottom})})()`));
const click = async sel => {   // (out of sight: scrolled to, as a player does)
  if (typeof sel === 'string') await ev(`(()=>{const e=${sel.startsWith('(') ? sel : `document.querySelector(${JSON.stringify(sel)})`};const b=e?.getBoundingClientRect();if(b&&(b.top<70||b.bottom>innerHeight))e.scrollIntoView({block:'center',behavior:'instant'})})()`);
  const b = typeof sel === 'string' ? await at(sel) : sel; if (!b) { console.log('NOT FOUND', sel); return; } await mouse('mouseMoved', b.x, b.y); await mouse('mousePressed', b.x, b.y, 'left', 1); await mouse('mouseReleased', b.x, b.y, 'left', 0); await wait(80); };
const shot = async name => { await send('Page.captureScreenshot', { format: 'jpeg', quality: 10 }); await wait(60); const s = await send('Page.captureScreenshot', { format: 'png' }); if (s.result?.data) writeFileSync(`${out}/${name}.png`, Buffer.from(s.result.data, 'base64')); };
let bad = 0; const say = (name, ok, more = '') => { if (!ok) bad++; console.log((ok ? 'OK   ' : 'FAIL ') + name + (more !== '' ? ' : ' + more : '')); };
await new Promise(r => { ws.onopen = r; });
await send('Runtime.enable');
for (let i = 0; i < 60; i++) { if (await ev(`!!(window.Bridge||1) && typeof S!=='undefined' && !!S.data && !document.getElementById('splash')`) === true) break; await wait(200); }
try { await (await import(pathToFileURL(file))).default({ ev, key, mouse, at, click, shot, wait, say, send }); } catch (e) { bad++; console.log('STOP ' + e.stack.split('\n').slice(0, 3).join(' ')); }
if (errors.length) { bad++; console.log('ERRORS IN THE PAGE\n' + [...new Set(errors)].slice(0, 5).join('\n')); }
console.log(bad ? `${bad} FAIL` : 'ALL OK');
process.exit(bad ? 1 : 0);
