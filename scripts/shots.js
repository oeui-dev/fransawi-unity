// Deterministic screenshots of the WebGL build, taken in CI so the game can be
// seen without publishing it. The build serves on 127.0.0.1:8080; the bootstrap
// reads ?shot=<state> and jumps straight to that Prologue objective.
const { chromium } = require('playwright');

const BASE = 'http://127.0.0.1:8080/index.html';
const STATES = ['wake', 'letter', 'key', 'desk', 'tableau', 'exit', 'bonjour'];

(async () => {
  const browser = await chromium.launch({
    args: ['--no-sandbox', '--use-gl=angle', '--use-angle=swiftshader',
           '--enable-unsafe-swiftshader', '--disable-dev-shm-usage'],
  });

  for (const state of STATES) {
    const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
    page.on('pageerror', e => console.log('[pageerror]', String(e).slice(0, 300)));
    page.on('console', m => {
      const text = m.text();
      if (text.includes('fransawi') || m.type() === 'error') console.log('[page]', text.slice(0, 300));
    });

    await page.goto(`${BASE}?shot=${state}`, { waitUntil: 'load', timeout: 180000 });
    await page.waitForSelector('canvas', { timeout: 180000 });
    await page.waitForFunction(() => {
      const c = document.querySelector('canvas');
      return c && c.width > 8 && c.height > 8;
    }, { timeout: 180000 });

    // Unity needs a few seconds after the canvas appears before the first frame is drawn.
    await page.waitForTimeout(22000);
    await page.screenshot({ path: `shots/${state}.png` });
    console.log('shot', state);
    await page.close();
  }

  await browser.close();
})().catch(e => { console.error('SHOTS FAILED', e); process.exit(1); });
