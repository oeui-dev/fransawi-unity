// Drives the built WebGL player in headless Chrome over the DevTools protocol.
// No npm, no browser download: the runner already has google-chrome, and Node has
// fetch and WebSocket built in. Usage: node scripts/shoot.js <url> <outdir>
const { spawn } = require('child_process');
const fs = require('fs');
const path = require('path');

const url = process.argv[2] || 'http://127.0.0.1:8080/index.html';
const out = process.argv[3] || 'shots';
const PORT = 9333;

const sleep = (ms) => new Promise(r => setTimeout(r, ms));

function findChrome() {
  const candidates = ['/usr/bin/google-chrome', '/usr/bin/google-chrome-stable', '/usr/bin/chromium', '/usr/bin/chromium-browser'];
  for (const c of candidates) { try { if (fs.existsSync(c)) return c; } catch (e) {} }
  return 'google-chrome';
}

async function main() {
  fs.mkdirSync(out, { recursive: true });
  const chrome = findChrome();
  console.log('chrome: ' + chrome);
  const args = [
    '--headless=new', '--remote-debugging-port=' + PORT,
    '--window-size=1280,720', '--hide-scrollbars', '--mute-audio',
    '--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader',
    '--no-sandbox', '--disable-gpu-sandbox', '--disable-dev-shm-usage',
    '--user-data-dir=/tmp/chrome-shot-profile', 'about:blank'
  ];
  const proc = spawn(chrome, args, { stdio: ['ignore', 'pipe', 'pipe'] });
  let chromeErr = '';
  proc.stderr.on('data', d => { chromeErr += d.toString(); });
  proc.stdout.on('data', d => { chromeErr += d.toString(); });

  let target = null;
  for (let i = 0; i < 60; i++) {
    await sleep(500);
    try {
      const r = await fetch('http://127.0.0.1:' + PORT + '/json/list');
      const list = await r.json();
      target = list.find(t => t.type === 'page');
      if (target) break;
    } catch (e) { /* not up yet */ }
  }
  if (!target) { console.error('no devtools target. chrome output:\n' + chromeErr.slice(-2000)); process.exit(1); }
  console.log('target: ' + target.url);

  const gameLog = [];
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  let nextId = 1;
  const pending = new Map();
  ws.addEventListener('message', (ev) => {
    let msg; try { msg = JSON.parse(ev.data); } catch (e) { return; }
    if (msg.method === 'Runtime.consoleAPICalled') {
      const args = (msg.params && msg.params.args) || [];
      const text = args.map(x => (x.value !== undefined ? String(x.value) : (x.description || ''))).join(' ');
      if (text.indexOf('[L7it]') >= 0) {
        console.log('game: ' + text);
        gameLog.push(text);
        try { fs.writeFileSync(path.join(out, 'console.txt'), gameLog.join('\n')); } catch (e) { }
      }
      return;
    }
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); }
  });
  await new Promise((res, rej) => { ws.addEventListener('open', res); ws.addEventListener('error', rej); });

  function send(method, params) {
    const id = nextId++;
    return new Promise((res, rej) => {
      const timer = setTimeout(() => { pending.delete(id); rej(new Error('timeout ' + method)); }, 60000);
      pending.set(id, (m) => { clearTimeout(timer); if (m.error) rej(new Error(method + ': ' + JSON.stringify(m.error))); else res(m.result); });
      ws.send(JSON.stringify({ id, method, params: params || {} }));
    });
  }

  await send('Page.enable');
  await send('Runtime.enable');

  const shot = async (name) => {
    const r = await send('Page.captureScreenshot', { format: 'jpeg', quality: 88 });
    fs.writeFileSync(path.join(out, name + '.jpg'), Buffer.from(r.data, 'base64'));
    console.log('shot ' + name);
  };

  const KEYCODES = { w: 87, a: 65, s: 83, d: 68, f: 70, e: 69, '1': 49, '2': 50, '3': 51, '9': 57, Escape: 27, Shift: 16 };
  const keyDown = async (k) => send('Input.dispatchKeyEvent', { type: 'keyDown', key: k, code: codeOf(k), windowsVirtualKeyCode: KEYCODES[k] || 0, nativeVirtualKeyCode: KEYCODES[k] || 0 });
  const keyUp = async (k) => send('Input.dispatchKeyEvent', { type: 'keyUp', key: k, code: codeOf(k), windowsVirtualKeyCode: KEYCODES[k] || 0, nativeVirtualKeyCode: KEYCODES[k] || 0 });
  function codeOf(k) {
    if (k.length === 1) { const c = k.toUpperCase(); return (c >= '0' && c <= '9') ? 'Digit' + c : 'Key' + c; }
    return k;
  }
  const press = async (k) => { await keyDown(k); await sleep(80); await keyUp(k); await sleep(400); };
  const clickCentre = async () => {
    await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: 640, y: 360, button: 'left', clickCount: 1 });
    await sleep(80);
    await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: 640, y: 360, button: 'left', clickCount: 1 });
  };

  console.log('navigating ' + url);
  await send('Page.navigate', { url });
  await sleep(2000);
  const doc = await send('Runtime.evaluate', { expression: 'document.title + " | " + (document.querySelector("canvas") ? "canvas" : "no canvas")', returnByValue: true });
  console.log('page: ' + JSON.stringify(doc.result && doc.result.value));
  await sleep(25000);
  await clickCentre();
  await sleep(1500);

  // 1. the cast sheet, first
  await press('9');
  await sleep(4500);
  await shot('00-cast-sheet');

  // 2. reload for the street and day 1
  await send('Page.reload');
  await sleep(25000);
  await clickCentre();
  await sleep(1500);
  await shot('01-spawn');

  await keyDown('w'); await sleep(3500); await shot('02-walk'); await keyUp('w'); await sleep(600);
  await keyDown('Shift'); await keyDown('w'); await sleep(3200); await shot('03-run'); await keyUp('w'); await keyUp('Shift'); await sleep(900);

  await press('f'); await sleep(1800); await shot('04-photo-mode');
  await press('f'); await sleep(1000);

  await press('1'); await sleep(2500); await shot('10-beat-matin');
  await press('e'); await sleep(1600); await shot('11-beat-matin-dialogue'); await press('Escape'); await sleep(800);

  await press('2'); await sleep(2500); await shot('12-beat-omar');
  await press('e'); await sleep(1600); await shot('13-beat-omar-dialogue'); await press('Escape'); await sleep(800);

  await press('3'); await sleep(2500); await shot('14-beat-salma');
  await press('e'); await sleep(1600); await shot('15-beat-salma-dialogue'); await press('Escape'); await sleep(600);
  await shot('16-day-hud');

  // env art: the set pieces, camera parked by ?env=
  for (const env of ['derb-mouth', 'derb-inside', 'derb-stairs']) {
    await send('Page.navigate', { url: url + '?env=' + env });
    await sleep(26000);
    await shot('env-' + env);
  }

  // 3. the phone pass
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
  await send('Page.reload');
  await sleep(25000);
  await clickCentre();
  await sleep(1200);
  await shot('20-phone-spawn');
  await press('1'); await sleep(2500); await shot('21-phone-matin');
  await press('f'); await sleep(1800); await shot('22-phone-photo');

  try { fs.writeFileSync(path.join(out, 'console.txt'), gameLog.join('\n')); console.log('wrote console.txt lines=' + gameLog.length); } catch (e) { console.error('console.txt: ' + e.message); }
  console.log('done');
  try { ws.close(); } catch (e) {}
  proc.kill('SIGKILL');
}

main().catch(e => { console.error('CAPTURE FAILED: ' + (e && e.stack ? e.stack : e)); process.exit(1); });
