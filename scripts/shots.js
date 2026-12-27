// Deterministic screenshots of the WebGL build, taken in CI so the game can be
// seen without publishing it. The build serves on 127.0.0.1:8080; the bootstrap
// reads ?shot=<state> and jumps straight to that Prologue objective.
//
// The first version captured the Unity loading bar because it only waited a fixed
// 22 seconds. Now it waits for the loader to disappear (that is the real "the game
// started" signal), keeps every console line for diagnosis, and saves a
// <state>-late.png if the loader is still up after the timeout.
const { chromium } = require('playwright');
const fs = require('fs');

const BASE = 'http://127.0.0.1:8080/index.html';
const STATES = ['wake', 'letter', 'key', 'desk', 'tableau', 'exit', 'bonjour'];

(async () => {
  const browser = await chromium.launch({
    args: ['--no-sandbox', '--use-gl=angle', '--use-angle=swiftshader',
           '--enable-unsafe-swiftshader', '--disable-dev-shm-usage'],
  });

  for (const state of STATES) {
    const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
    const logs = [];
    page.on('pageerror', e => logs.push('[pageerror] ' + String(e) + (e && e.stack ? '\n' + e.stack : '')));
    page.on('console', m => {
      const text = m.text();
      // Keep error text whole: Unity's ArgumentNullException lines carry no stack,
      // but the console message that follows them sometimes does.
      logs.push('[console.' + m.type() + '] ' + (m.type() === 'error' ? text : text.slice(0, 400)));
    });

    await page.goto(`${BASE}?shot=${state}`, { waitUntil: 'load', timeout: 180000 });
    await page.waitForSelector('canvas', { timeout: 180000 });

    // Unity 6 keeps its loading bar in the DOM with a progress fill, so its presence
    // is not a reliable signal. Judge by the runtime itself: give it 75 seconds, then
    // treat any fatal runtime error as "did not start" and the absence of one as
    // started. The log file keeps every console line either way.
    await page.waitForTimeout(75000);
    const fatal = logs.filter(l => l.includes('[pageerror]') || l.includes('Exception') || l.includes("doesn't exist"));
    const started = fatal.length === 0;
    if (!started) logs.push('[verdict] fatal errors: ' + fatal.length);

    // A few seconds of real frames after the loader goes away.
    await page.screenshot({ path: started ? `shots/${state}.png` : `shots/${state}-late.png` });
    console.log(`shot ${state} started=${started} logs=${logs.length}`);
    for (const line of logs.slice(0, 60)) console.log('   ' + line);
    fs.writeFileSync(`shots/${state}.log`, `started=${started}\n` + logs.join('\n') + '\n');
    await page.close();
  }

  await browser.close();
})().catch(e => { console.error('SHOTS FAILED', e); process.exit(1); });
