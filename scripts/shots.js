// Headless screenshots of the WebGL build, taken in CI so the game can be seen
// without publishing it anywhere. Serves build/WebGL on 127.0.0.1:8080.
const { chromium } = require('playwright');

const URL = 'http://127.0.0.1:8080/index.html';
const OUT = 'shots';

(async () => {
  const browser = await chromium.launch({
    args: ['--no-sandbox', '--use-gl=angle', '--use-angle=swiftshader',
           '--enable-unsafe-swiftshader', '--disable-dev-shm-usage'],
  });
  const page = await browser.newPage({ viewport: { width: 1280, height: 720 } });
  page.on('console', m => console.log('[page]', m.type(), m.text().slice(0, 300)));
  page.on('pageerror', e => console.log('[pageerror]', String(e).slice(0, 300)));

  await page.goto(URL, { waitUntil: 'load', timeout: 180000 });

  // Unity writes progress into #unity-progress-bar-full and then removes the
  // loading overlay; wait until the canvas is actually presenting frames.
  await page.waitForSelector('canvas', { timeout: 180000 });
  await page.waitForFunction(() => {
    const c = document.querySelector('canvas');
    return c && c.width > 8 && c.height > 8;
  }, { timeout: 180000 });

  const shot = async (name) => {
    await page.screenshot({ path: `${OUT}/${name}.png` });
    console.log('shot', name);
  };

  await page.waitForTimeout(20000);
  await shot('01-after-load');

  // Walk the Prologue states with clicks in the middle of the viewport: the
  // bootstrap places its interactables in front of the camera.
  for (let i = 2; i <= 6; i++) {
    await page.mouse.click(640, 360);
    await page.waitForTimeout(6000);
    await shot(`0${i}-click-${i - 1}`);
  }

  await browser.close();
})().catch(e => { console.error('SHOTS FAILED', e); process.exit(1); });
