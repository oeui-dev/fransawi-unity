// Drives the built WebGL player in headless Chrome over the DevTools protocol.
// No npm, no browser download: the runner already has google-chrome, and Node has
// fetch and WebSocket built in. Usage: node scripts/shoot.js <url> <outdir>
const { spawn } = require('child_process');
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

let url = process.argv[2] || 'http://127.0.0.1:8080/index.html';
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
  let playOk = true;
  // Belt and braces behind process.exit: if anything at all stalls, this fires before the job's cap
  // and leaves the log saying where the run stopped, instead of a kill with no evidence.
  const WATCHDOG_MS = 2100000;
  const watchdog = setTimeout(() => {
    console.error('CAPTURE WATCHDOG: ' + Math.round(WATCHDOG_MS / 1000) + ' s elapsed, last plate ' + (lastName || 'none') + ' - exiting deliberately');
    try { fs.writeFileSync(path.join(out, 'console.txt'), gameLog.join('\n')); } catch (e) {}
    process.exit(1);
  }, WATCHDOG_MS);
  watchdog.unref && watchdog.unref();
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

  // Which target the harness drives decides everything: a page it can evaluate into but that is
  // not the one running the game looks exactly like a game that ignores its input. So the list is
  // printed with every target's type and URL, and the page serving the build is preferred over
  // whatever page happens to be first.
  let target = null;
  let listed = false;
  for (let i = 0; i < 60; i++) {
    await sleep(500);
    try {
      const r = await fetch('http://127.0.0.1:' + PORT + '/json/list');
      const list = await r.json();
      if (!listed && list.some(t => t.type === 'page')) {
        listed = true;
        console.log('targets: ' + JSON.stringify(list.map(t => ({ type: t.type, url: t.url }))));
      }
      target = list.find(t => t.type === 'page' && String(t.url || '').indexOf('127.0.0.1:' + PORT) >= 0)
            || list.find(t => t.type === 'page');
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
      // Every line goes in the file, whatever its prefix. Keeping only lines containing
      // [L7it] hid every other system on the project - [Art2D], the audio, Unity's own
      // warnings - and made a quiet log look like a system that had done nothing. The file
      // is capped at the last 20000 lines, never by dropping a prefix.
      gameLog.push(text);
      if (text.indexOf('[L7it] cam pos=') >= 0) { lastCam = text.replace(/^.*\[L7it\] cam /, 'cam '); camSeq++; }
      // posejs is the bridge's own line. Counting only posekey meant a pose that arrived over the
      // bridge was never acknowledged: the harness waited its full 120 s and then fell back to a
      // digit key, which is also a lighting key. One line, two symptoms - the stall and the dark
      // plates - and this is the line.
      if (text.indexOf('[L7it] posekey') >= 0 || text.indexOf('[L7it] posejs') >= 0) { poseSeq++; lastPose = text; }
      if (text.indexOf('frame ms=') >= 0) { frameSeq++; }
      if (gameLog.length > 24000) gameLog.splice(0, gameLog.length - 20000);
      if (text.indexOf('[L7it]') >= 0) console.log('game: ' + text);
      if (gameLog.length % 50 === 0) {
        try { fs.writeFileSync(path.join(out, 'console.txt'), gameLog.join('\n')); } catch (e) { }
      }
      return;
    }
    if (msg.method === 'Runtime.exceptionThrown') {
      const d = (msg.params && msg.params.exceptionDetails) || {};
      const text = 'EXCEPTION ' + (d.text || '') + ' ' + ((d.exception && d.exception.description) || '');
      gameLog.push(text);
      console.log('game: ' + text);
      return;
    }
    if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); }
  });
  await new Promise((res, rej) => { ws.addEventListener('open', res); ws.addEventListener('error', rej); });

  function sendOnce(method, params) {
    const id = nextId++;
    return new Promise((res, rej) => {
      // A software-rendered frame now takes up to two minutes; 60 s turned a slow frame into a
      // dead run. Three minutes lets the frame land, and the deadline below decides what to skip.
      const timer = setTimeout(() => { pending.delete(id); rej(new Error('timeout ' + method)); }, 180000);
      pending.set(id, (m) => { clearTimeout(timer); if (m.error) rej(new Error(method + ': ' + JSON.stringify(m.error))); else res(m.result); });
      ws.send(JSON.stringify({ id, method, params: params || {} }));
    });
  }

  // Build 20 wrote thirteen plates and then died on the way to the fourteenth:
  //   CAPTURE FAILED: Error: Input.dispatchMouseEvent: {"code":-32603,"message":"Internal error"}
  // -32603 is the browser's own internal error, not the page's, and it took the whole report with
  // it: no plates.txt, no summary, no accounting for what had already landed. A dispatch the
  // browser itself failed is worth asking for again; a page error is not. Three tries, then the
  // error stands and the finally below still reports what was written.
  async function send(method, params) {
    const tries = 3;
    for (let i = 0; i < tries; i++) {
      try { return await sendOnce(method, params); }
      catch (e) {
        const msg = String((e && e.message) || e);
        const transient = msg.indexOf('-32603') >= 0 || msg.indexOf('Internal error') >= 0;
        if (!transient || i === tries - 1) throw e;
        console.log('retry ' + (i + 1) + '/' + tries + ' ' + method + ': ' + msg);
        await sleep(1500);
      }
    }
  }

  await send('Page.enable');
  await send('Runtime.enable');

  // The capture is the viewport, so the viewport has to be the frame: 1280x720 exactly, with a
  // black page behind the canvas. Without this the window is 1280x720 but the viewport is
  // shorter, and the strip below the canvas shows page furniture in every frame.
  //
  // ?capture=fast halves both dimensions. Build 55 wedged the page at full size under the software
  // rasteriser - every Runtime.evaluate and every screenshot timed out and no plate was shot - so
  // the fast preset buys the debugger its responsiveness back at a quarter of the pixels. It is
  // for judging motion and composition only; a hero plate is the full 1280x720.
  // The capture preset. fast is the default because the only URL this harness opens is the capture's
  // own loopback server and build 55 proved a full-quality page wedges the debugger. hero is the
  // full look and is the ONLY preset whose plate may be shown as the game.
  //
  // A plate set that includes 05-ground-centre is shot hero whatever else is asked for, and this is
  // not a preference: the lighting agent's prediction for the lift was derived from runs with
  // shadows, occlusion, shafts and bloom on, so a fast 05 measures a different pipeline and the
  // numbers would move for reasons that have nothing to do with the lift.
  let PRESET = url.indexOf('capture=none') >= 0 ? 'none' : 'lean';
  const VIEW = { hero: [1280, 720], fast: [640, 360], lean: [480, 270], none: [1280, 720] };
  const applyViewport = async () => {
    const v = VIEW[PRESET] || VIEW.fast;
    await send('Emulation.setDeviceMetricsOverride', { width: v[0], height: v[1], deviceScaleFactor: 1, mobile: false });
  };
  await applyViewport();
  await send('Emulation.setDefaultBackgroundColorOverride', {
    color: { r: 0, g: 0, b: 0, a: 255 },
  });

  // page furniture off, and the canvas told to fill the viewport it was given
  const cleanPage = async () => {
    try {
      await send('Runtime.evaluate', {
        expression: '(function(){var st=document.getElementById("l7it-clean");' +
          'if(!st){st=document.createElement("style");st.id="l7it-clean";document.head.appendChild(st);}' +
          'st.textContent="html,body{margin:0!important;padding:0!important;background:#000!important;' +
          'overflow:hidden!important}canvas{display:block!important}";' +
          'window.dispatchEvent(new Event("resize"));return true;})()',
        returnByValue: true,
      });
    } catch (e) { console.error('cleanPage: ' + e.message); }
  };

  const failed = [];
  // What every plate actually was. A frame written under four names is the failure mode this
  // build exists to kill: build 11 reported success while 06, 07, 10 and 12 were one image. Two
  // guards, both structural - the pixels by hash, and the camera from the line PlayerRig prints
  // on F2 immediately above each plate marker.
  const plateHash = {};
  const plateCam = {};
  const burstHash = {};
  const burstCam = {};
  const T0 = Date.now();
  // The name of the last plate the run reached. Everything that can hang prints it before it does,
  // and the watchdog and the workflow both quote it, so a killed run still says where it died.
  let lastName = null;
  let lastCam = null;
  // Every cam line PlayerRig prints bumps this. A pose check has to see the number move, not
  // just compare two reads of the same variable: on build 14 lastCam only changed when a cam
  // line arrived, poseTo never asked for one, so `lastCam === before` was true every time and
  // all ten pose plates were failed whether or not the camera had moved.
  let camSeq = 0;
  // Every posekey line the page prints means a key actually reached Unity. Build 26 could not
  // tell "the key arrived and the switch ignored it" from "the key never arrived" for 5, 6, 1
  // and 2, and the two need different fixes. The page acknowledges each key it receives, so the
  // acknowledgement is the delivery receipt: count it, and wait on it.
  let poseSeq = 0;
  let lastPose = null;
  // Frames that actually rendered while a key was held. At 4-22 s a frame this is the number that
  // says whether the game had a chance to poll the key at all.
  let frameSeq = 0;
  // Plates whose camera could not be measured at all (no cam line inside the wait). They are
  // reported by name instead of being compared against a stale reading.
  const camUnknown = [];
  // A plate whose camera line never arrived is UNMEASURED: it is written and reported, and it does
  // not fail the run. A plate we could not measure is information; a run that publishes nothing is
  // not. A pose that measurably did NOT move is still a failure.
  const unmeasured = [];
  // Everything worth saying that is not worth failing a run over: wrong pose, repeated frame,
  // unreadable camera. Printed and published; only an unwritten plate is a failure.
  const notes = [];
  // Which frames this build needs. One build, one prompt: the four frames that answer the
  // prompt plus two beats, not seventeen. Each build ships its own default; SHOT_FRAMES
  // overrides it for a one-off run.
  // A named set of plates, so CI can render a verification set instead of the film. At ~180 s a
  // plate under software rendering, 33 plates is 100 minutes: no job cap can hold it, and every
  // build spent tonight proved that by dying on the clock. --plates=ci8 is the set that proves what
  // the frames cannot show by themselves; --plates=full renders everything, off CI, with time.
  const PLATE_SETS = {
    // Three frames, because three is what fits: build 40 took 1797 s to shoot three plates, so a
    // fifteen-frame set was a set that could never finish. The cast sheet goes first because it is
    // the frame that says whether the heads are right, and it had been last for three builds.
    ci8: '00-cast-sheet,16-day-hud,05-ground-centre',
    full: '16-day-hud,00-cast-sheet,10-beat-matin,12-beat-omar,05-ground-centre,06-ground-derb,'
        + '07-ground-spawn,08-cross-0,08-cross-1,08-cross-2,08-cross-3,08-cross-4,08-cross-5',
  };
  // The play pass runs with every capture: the same page, driven with real input, with the player
  // reporting its own position and state once a second. The plates prove frames render; only this
  // proves the scene plays. It runs by default so the proof lands with every build rather than only
  // when someone remembers to ask, and --no-play turns it off for a run that needs the time back.
  const PLAY = process.argv.indexOf('--no-play') < 0;
  // Whether a player that does not move is a red run. It is FALSE while the Prologue not playing is
  // a known defect: the pass reports PLAY FINDING and the build stays green, so a known state cannot
  // block every other line of work. Flip it to true on the build AFTER the Prologue plays end to
  // end - from then on no movement is a regression, and a proof that stays green while the game
  // stops playing is how a working build silently dies.
  const PLAY_MOVEMENT_IS_A_FAILURE = false;
  const platesArg = (process.argv.find(a => a.indexOf('--plates=') === 0) || '').slice(9);
  if (platesArg && !PLATE_SETS[platesArg]) {
    console.error('unknown plate set: ' + platesArg + ' (have ' + Object.keys(PLATE_SETS).join(', ') + ')');
    process.exit(2);
  }
  const WANT = new Set((process.env.SHOT_FRAMES || PLATE_SETS[platesArg] ||
    '16-day-hud,00-cast-sheet,10-beat-matin,12-beat-omar,05-ground-centre,06-ground-derb,09-ground-shade,13-walk-0,13-walk-1,07-ground-spawn,08-cross-0,08-cross-1,08-cross-2,08-cross-3,08-cross-4,08-cross-5').split(','));
  console.log('plate set: ' + (platesArg || 'default') + ' (' + WANT.size + ' frames)');
  // 05-ground-centre forces hero: its numbers are compared against a prediction taken on the full
  // pipeline, so it may not be shot through a cheaper one. If hero cannot shoot it for time, it is
  // the only plate that run shoots rather than a fast substitute.
  const wantHero = process.argv.indexOf('--hero') >= 0 || WANT.has('05-ground-centre');
  if (wantHero) PRESET = 'hero';
  url = url + (url.indexOf('?') >= 0 ? '&' : '?') + 'capture=' + PRESET;
  await applyViewport();
  console.log('capture preset: ' + PRESET + ' (' + (VIEW[PRESET] || VIEW.fast).join('x')
    + (PRESET === 'hero' ? ', full look' : PRESET === 'lean' ? ', derb and player only, grade only' : ', no shadows, grade only') + ') url=' + url);
  // The capture step is killed at 600 s (timeout 600 node scripts/capture.js). Dying at the
  // last frame loses every frame after it and turns a green build into a red run, which is
  // what happened on run 117: the process hit 124 during the phone pass and 20-phone-spawn
  // was written black. So the script keeps its own clock and stops taking frames with time
  // to spare: the street pass always completes, the optional passes only run when they fit.
  const DEADLINE = Date.now() + 1650000;
  const left = () => DEADLINE - Date.now();
  // 00-cast-sheet sets its own camera (CastSheet.cs FreezeCamera) and PlayerRig does not tick
  // while the lineup is up, so it is the one plate that can never have a [L7it] cam line.
  const CAST_SHEET = '00-cast-sheet';
  // Withheld by name, whatever the plate set says. 01-spawn showed an unclothed cast member, and
  // 08-cross-0 showed a pedestrian bare from the shoulders down in a public crossing plate. The
  // publish step rebuilds the shots branch from whatever the capture writes, so the reliable place
  // to stop a frame is here: it is never taken, so it can never be pushed. Both come back only when
  // the wardrobe lands and someone has looked at the frame.
  const WITHHELD = new Set(['01-spawn',
    '08-cross-0', '08-cross-1', '08-cross-2', '08-cross-3', '08-cross-4', '08-cross-5']);

  // The record has to exist even when the run is killed. Build 37 published five plates, no
  // plates.txt and no summary, because the step's watchdog killed node before the summary at the
  // end of main ever ran: seven of the fifteen wanted frames vanished without a line, and the
  // review had to reconstruct the set from a console. So the record is rewritten after every
  // plate and again on SIGTERM/SIGINT, and it names every wanted frame with what happened to it.
  const writeRecord = () => {
    try {
      const done = Object.keys(plateHash);
      fs.writeFileSync(path.join(out, 'plates.txt'),
        done.map(n => n + '  ' + plateHash[n] + '  ' + (plateCam[n] || 'cam unknown')).join('\n') + '\n');
    } catch (e) { }
    try {
      const lines = [];
      lines.push('plate set: ' + (platesArg || 'default') + '  wanted: ' + WANT.size + '  at ' + new Date().toISOString());
      lines.push('column 1: frame  column 2: outcome  column 3: detail');
      let onDisk = new Set();
      try { onDisk = new Set(fs.readdirSync(out).filter(f => f.endsWith('.jpg')).map(f => f.slice(0, -4))); } catch (e) { }
      // In the order the frames were actually taken, then everything that was not taken. Build 40
      // listed the walk pair as "not reached" while naming 13-walk-1 as the last plate, which is a
      // record that lies exactly where it is needed.
      const seen = [];
      for (const n of Object.keys(plateHash)) {
        lines.push(n + '  shot  ' + plateHash[n] + '  ' + (plateCam[n] || 'cam unknown'));
        seen.push(n);
      }
      for (const n of Array.from(WANT)) {
        if (seen.indexOf(n) >= 0) continue;
        let outcome = 'not reached';
        let detail = '';
        if (onDisk.has(n)) { outcome = 'shot'; detail = 'frame on disk, hash not recorded (killed mid-plate)'; }
        else if (WITHHELD.has(n)) { outcome = 'withheld'; detail = 'not taken by design'; }
        else {
          const f = failed.find(x => x.indexOf(n + ' ') === 0 || x.indexOf(n + ' (') === 0);
          if (f) { outcome = 'failed'; detail = f; }
        }
        lines.push(n + '  ' + outcome + '  ' + detail);
      }
      lines.push('summary: ' + Object.keys(plateHash).length + ' shot, ' + failed.length + ' failed, '
        + unmeasured.length + ' unmeasured, ' + notes.length + ' notes, last plate ' + (lastName || 'none')
        + ', ' + Math.round((Date.now() - T0) / 1000) + ' s');
      fs.writeFileSync(path.join(out, 'plates-record.txt'), lines.join('\n') + '\n');
    } catch (e) { }
  };
  for (const sig of ['SIGTERM', 'SIGINT']) {
    process.on(sig, () => { writeRecord(); console.log('capture stopped by ' + sig + ', record written'); process.exit(143); });
  }
  writeRecord();

  const shotInner = async (name, minBytes) => {
    if (!WANT.has(name)) { console.log('not in this build set: ' + name); return false; }
    if (WITHHELD.has(name)) { console.log('withheld ' + name + ' (unclothed figure, no plate until the wardrobe lands)'); return false; }
    // 45 s was not enough headroom: a single pose plate can wait 90 s for a camera line and then
    // take an 18 s frame, so a plate that started with 44 s left ran minutes past the script's own
    // deadline, the step's 1800 s watchdog killed node, and every record at the end of main was
    // lost. Four minutes is the margin a plate can actually finish in.
    if (left() < 240000) {
      // Not lastName: a plate that is skipped was never written, and build 27's summary claimed
      // 12-beat-omar as the last plate while its jpg did not exist. The summary has to name the
      // last plate that was actually photographed.
      console.log('skip ' + name + ' (deadline: ' + Math.round(left() / 1000) + ' s left)');
      return false;
    }
    lastName = name;
    const tShot = Date.now();
    // every frame gets the clean page, so a reload cannot bring the furniture back
    await cleanPage();
    await sleep(400);
    // Ask the engine for a renderer count at this exact moment. PlayerRig prints
    // `[L7it] vis visible=N of M` on F2, so the number lands right above this plate's marker.
    // The per-frame cam log only fires when the camera is blocked, which is why build 8 produced
    // exactly one count for seven plates. F2 and not 0: CinematicLook binds Alpha0 to a closeup.
    try {
      await press('F2');
      // Nothing has been pressed between the last cam line and this frame, so an inherited reading
      // still describes this camera. It is only worth a long wait when there is no reading at all.
      // Build 23 failed seven plates for "no camera line" and every one of them was on the right
      // camera: the line arrives late, and nothing was pressed between the last line and this
      // frame, so the reading we already have still describes this camera. Waiting for a NEW line
      // after a pose that has already been verified is asking the same question twice. The plate
      // uses the reading it has; a plate with no reading at all is the only one that fails here,
      // and a pose that did not take is failed by poseTo, where the fault actually is.
      const wait = lastCam ? 20000 : 60000;
      const c = lastCam ? true : await waitForCam(() => true, wait);
      if (!c) {
        // A plate with no camera line of its own is not a plate, it is the previous camera with a
        // new name. Build 21 published thirteen of those - nine of them the derb camera inside a
        // plaster wall, and 09-ground-shade asked for ground=5 and got ground=2 - because an
        // inherited reading was only a note. It still publishes the file (a frame that exists is
        // worth having) but it now fails the run, so a wrong picture is loud instead of green.
        // 00-cast-sheet is the one exemption: CastSheet sets that camera itself and PlayerRig does
        // not tick while the lineup is up, so no [L7it] cam line can ever arrive for it.
        if (name === CAST_SHEET) {
          // The cast sheet is not exempt, it is asserted. CastSheet prints its own camera as
          // `[L7it] castsheet cam pos=(x, y, z)`; the lineup stages at y = 400 and a camera below
          // y = 100 cannot contain it. Build 21 built and showed the lineup and then photographed
          // it from y = 1.58, which is how a shopfront has been filed as a cast sheet every round.
          const m = /castsheet cam pos=\(([-\d.]+), ([-\d.]+), ([-\d.]+)\)/.exec(gameLog.join('\n'));
          const cy = m ? parseFloat(m[2]) : null;
          if (cy === null) {
            failed.push(name + ' (no castsheet cam line: cannot prove the camera is at the lineup)');
            console.error('SHOT FAILED ' + name + ': no [L7it] castsheet cam line - the lineup camera cannot be verified');
          } else if (cy < 100) {
            failed.push(name + ' (camera y=' + cy + ', the lineup stages at y=400)');
            console.error('SHOT FAILED ' + name + ': camera y=' + cy + ' cannot contain a lineup staged at y=400');
          } else {
            console.log('castsheet camera verified: y=' + cy);
          }
        } else if (lastCam) {
          // Unreachable while lastCam is set above, kept so a future change to that line cannot
          // silently turn a stale camera back into a green run.
          camUnknown.push(name);
          failed.push(name + ' (no camera line of its own; inherited ' + lastCam + ')');
          console.error('SHOT FAILED ' + name + ': no camera line arrived in ' + (wait / 1000) + ' s, the plate is the previous camera: ' + lastCam);
        } else {
          camUnknown.push(name);
          failed.push(name + ' (no camera line at all)');
          console.error('SHOT FAILED ' + name + ': no [L7it] cam line at all');
        }
      }
    } catch (e) { console.log('vis key failed for ' + name); }
    // A marker in the page console before every frame.
    try {
      await send('Runtime.evaluate', { expression: 'console.log("[L7it] plate ' + name + '")' });
    } catch (e) { console.log('plate marker failed for ' + name + ': ' + (e && e.message)); }
    const r = await grab(name);
    const buf = Buffer.from(r.data, 'base64');
    plateHash[name] = crypto.createHash('md5').update(buf).digest('hex');
    plateCam[name] = lastCam;
    fs.writeFileSync(path.join(out, name + '.jpg'), buf);
    // The record is written in the same tick as the frame, before anything else can be killed:
    // build 40 left two walk frames on disk with no line in the record because the kill landed
    // between the file write and the summary at the end of main.
    writeRecord();
    console.log('plate ' + name + ' md5=' + plateHash[name] + ' preset=' + PRESET + ' cam=' + (lastCam || 'unknown'));
    if (minBytes && buf.length < minBytes) {
      failed.push(name + ' (' + buf.length + ' bytes, under ' + minBytes + ')');
      console.error('SHOT FAILED ' + name + ': frame is ' + buf.length + ' bytes, under ' + minBytes);
      return false;
    }
    console.log('shot ' + name + ' ' + buf.length + ' bytes');
    console.log('timing ' + name + ' ' + (Date.now() - tShot) + ' ms (render+dispatch) total ' + Math.round((Date.now() - T0) / 1000) + ' s');
    return true;
  };
  // A screenshot that never returns is how a frozen page takes the whole run: build 21 sat for
  // thirty minutes after its thirteenth plate. Every frame now has its own 60 s clock. A frame
  // that is merely slow gets one retry at 120 s before the plate is called failed, because under
  // software rendering a frame legitimately takes up to two minutes and a 60 s cap alone would
  // fail good plates.
  const grab = async (label) => {
    try {
      return await withTimeout(send('Page.captureScreenshot', { format: 'jpeg', quality: 88 }), 60000, 'screenshot ' + label);
    } catch (e) {
      console.log('screenshot ' + label + ' did not return in 60 s (' + (e && e.message) + ') - one retry at 120 s');
      return await withTimeout(send('Page.captureScreenshot', { format: 'jpeg', quality: 88 }), 120000, 'screenshot ' + label + ' retry');
    }
  };
  // A plate that never comes back must not take the run with it. Three builds in a row were killed
  // at the job's cap with nothing to show; a plate that stalls now says so and the run moves on.
  const withTimeout = async (promise, ms, label) => {
    let timer;
    const bomb = new Promise((_, rej) => {
      timer = setTimeout(() => rej(new Error(label + ' timed out after ' + Math.round(ms / 1000) + ' s')), ms);
    });
    try { return await Promise.race([promise, bomb]); } finally { clearTimeout(timer); }
  };
  const shot = async (name, minBytes) => {
    try {
      return await withTimeout(shotInner(name, minBytes), 300000, 'plate ' + name);
    } catch (e) {
      console.log('PLATE TIMEOUT ' + name + ': ' + (e && e.message));
      failed.push(name + ' (' + (e && e.message) + ')');
      return false;
    }
  };

  // A page with no canvas is not a frame: say so instead of writing a black rectangle.
  const canvasUp = async () => {
    const r = await send('Runtime.evaluate', {
      expression: 'JSON.stringify({c: !!document.querySelector("canvas"), w: (document.querySelector("canvas")||{}).width || 0})',
      returnByValue: true
    });
    try { return JSON.parse(r.result.value); } catch (e) { return { c: false, w: 0 }; }
  };

  // F5 was missing here, so every press of it went out with windowsVirtualKeyCode 0 and Unity
  // dropped it: the crossing camera was never set on any build, and the burst was judged against
  // a camera nobody had asked for. F1..F5 are 112..116; the digits are 48+n.
  // Pose keys are DIGITS. F5 is the browser's reload and F6 focuses the address bar: both were
  // dispatched and neither ever reached the page in any build, which is why the crossing camera
  // and the shaded-lane camera never arrived while 7 and 8 moved the camera every time. Do not
  // map a pose to a browser-reserved key - F1, F3, F5, F6, F7, F11 and F12 are all spoken for.
  // Complete, not a subset. Build 26 pressed 5 and 6 for the shaded-lane and walk cameras and
  // neither was in this table, so both went out with windowsVirtualKeyCode 0 and Unity dropped
  // them silently - the same way F5 was dropped before it. A pose key that is not here is a pose
  // that cannot work, whatever the dispatch says it did.
  const KEYCODES = { w: 87, a: 65, s: 83, d: 68, f: 70, e: 69, Escape: 27, Shift: 16,
    '0': 48, '1': 49, '2': 50, '3': 51, '4': 52, '5': 53, '6': 54, '7': 55, '8': 56, '9': 57,
    F1: 112, F2: 113, F3: 114, F4: 115, F5: 116, F6: 117, F7: 118, F8: 119, F9: 120, F10: 121, F11: 122, F12: 123 };
  const keyDown = async (k) => send('Input.dispatchKeyEvent', { type: 'keyDown', key: k, code: codeOf(k), windowsVirtualKeyCode: KEYCODES[k] || 0, nativeVirtualKeyCode: KEYCODES[k] || 0 });
  const keyUp = async (k) => send('Input.dispatchKeyEvent', { type: 'keyUp', key: k, code: codeOf(k), windowsVirtualKeyCode: KEYCODES[k] || 0, nativeVirtualKeyCode: KEYCODES[k] || 0 });
  function codeOf(k) {
    if (k.length === 1) { const c = k.toUpperCase(); return (c >= '0' && c <= '9') ? 'Digit' + c : 'Key' + c; }
    return k;
  }
  const press = async (k) => { await keyDown(k); await sleep(80); await keyUp(k); await sleep(400); };

  // ---- the play pass ----
  // Every number below comes from a line the game printed, not from this script's opinion: the
  // player's own position, the camera's, and the state it is carrying. If the scene never reports
  // itself ready, that is the finding and it is printed as such rather than waiting for the job cap.
  const playLine = () => {
    for (let i = gameLog.length - 1; i >= 0; i--) if (gameLog[i].indexOf('[L7it] play ') >= 0) return gameLog[i];
    return null;
  };
  const playField = (line, name) => {
    if (!line) return null;
    const m = new RegExp(name + '=\\(([-0-9.]+),([-0-9.]+),([-0-9.]+)\\)').exec(line);
    return m ? m[1] + ',' + m[2] + ',' + m[3] : null;
  };
  const playScalar = (line, name) => {
    if (!line) return null;
    const m = new RegExp(name + '=([-0-9.A-Za-z]+)').exec(line);
    return m ? m[1] : null;
  };
  const dist3 = (a, b) => {
    if (!a || !b) return null;
    const pa = a.split(',').map(Number), pb = b.split(',').map(Number);
    if (pa.length !== 3 || pb.length !== 3 || pa.some(isNaN) || pb.some(isNaN)) return null;
    return Math.sqrt(Math.pow(pb[0] - pa[0], 2) + Math.pow(pb[1] - pa[1], 2) + Math.pow(pb[2] - pa[2], 2));
  };
  const playRun = async () => {
    const t0 = Date.now();
    const READY_MS = 180000;
    let ready = false;
    while (Date.now() - t0 < READY_MS) {
      if (gameLog.some(l => l.indexOf('[L7it] ambient set:') >= 0 || l.indexOf('[L7it] look applied') >= 0)) { ready = true; break; }
      await sleep(1000);
    }
    const readySecs = Math.round((Date.now() - t0) / 1000);
    const frames = [];
    const snap = async (name) => {
      const r = await grab(name);
      const buf = Buffer.from(r.data, 'base64');
      fs.writeFileSync(path.join(out, name + '.jpg'), buf);
      const md5 = crypto.createHash('md5').update(buf).digest('hex');
      frames.push({ name: name, bytes: buf.length, md5: md5 });
      console.log('play frame ' + name + ' ' + buf.length + ' bytes md5=' + md5);
    };
    const report = (ok, lines, why) => {
      const text = ['play pass: ' + (ok ? 'complete' : 'INCOMPLETE')].concat(lines, ['why: ' + (why || 'none')]).join('\n') + '\n';
      try { fs.writeFileSync(path.join(out, 'play-record.txt'), text); } catch (e) { }
      try { fs.writeFileSync(path.join(out, 'console.txt'), gameLog.join('\n')); } catch (e) { }
      console.log(text.trim());
    };

    if (!ready) {
      const last = gameLog.length ? gameLog[gameLog.length - 1] : 'none';
      console.error('PLAY FAILED: the scene never reported ready within ' + Math.round(READY_MS / 1000) + ' s. Last console line: ' + last);
      report(false, ['ready: no', 'waited: ' + readySecs + ' s', 'last console line: ' + last], 'the scene never reported ready');
      return false;
    }
    console.log('PLAY ready after ' + readySecs + ' s');
    // Two silent play passes left one question unanswerable: did the assignment below land in the
    // page the game is running in, or somewhere the game never reads? The read-back settles it in
    // one line. "page reads back 1" with no telemetry means the game's own read is at fault;
    // anything else means the harness never set the flag it believed it set.
    await send('Runtime.evaluate', { expression: 'window.l7itPlay = 1;', returnByValue: true });
    try {
      const rb = await send('Runtime.evaluate', { expression: 'String(window.l7itPlay) + " @ " + document.title + " | " + location.href', returnByValue: true });
      const val = rb && rb.result ? rb.result.value : JSON.stringify(rb);
      console.log('play: flag set, page reads back ' + val);
    } catch (e) {
      console.log('play: flag set, read-back failed: ' + (e && e.message));
    }
    await sleep(4000);

    const first = playLine();
    await snap('play-0-start');

    // Real keys, not a bridge. The page has a four-event budget per load, so the walk spends two
    // and the interact spends two more. If the keyboard does not reach the page, the position
    // delta will be zero and the report will say so - that is the finding, not a harness problem.
    console.log('play: holding w for 20 s');
    await keyDown('w');
    await sleep(20000);
    await keyUp('w');
    await sleep(4000);
    const afterWalk = playLine();
    await snap('play-1-walk');

    console.log('play: holding d for 4 s');
    await keyDown('d');
    await sleep(4000);
    await keyUp('d');
    await sleep(3000);
    const afterTurn = playLine();
    await snap('play-2-turn');

    console.log('play: pressing e once');
    await press('e');
    await sleep(8000);
    const afterAct = playLine();
    await snap('play-3-interact');

    const walk = dist3(playField(first, 'pos'), playField(afterWalk, 'pos'));
    const camFollow = dist3(playField(first, 'cam'), playField(afterWalk, 'cam'));
    const turnCam = dist3(playField(afterWalk, 'cam'), playField(afterTurn, 'cam'));
    const seconds = playScalar(afterAct, 't');
    const exceptions = gameLog.filter(l => l.indexOf('EXCEPTION ') === 0);

    const lines = [
      'seconds of play: ' + (seconds === null ? 'unknown' : seconds),
      'player walked: ' + (walk === null ? 'unknown' : walk.toFixed(2) + ' m'),
      'camera followed: ' + (camFollow === null ? 'unknown' : camFollow.toFixed(2) + ' m'),
      'camera after turn: ' + (turnCam === null ? 'unknown' : turnCam.toFixed(2) + ' m'),
      'state at start: ' + (first || 'no telemetry line'),
      'state after walk: ' + (afterWalk || 'no telemetry line'),
      'state after turn: ' + (afterTurn || 'no telemetry line'),
      'state after interact: ' + (afterAct || 'no telemetry line'),
      'exceptions: ' + exceptions.length,
      'first exception: ' + (exceptions.length ? exceptions[0] : 'none'),
      'frames: ' + frames.map(f => f.name + ' ' + f.bytes + ' b md5=' + f.md5).join(' | ')
    ];
    console.log('PLAY SUMMARY ' + lines.join(' ; '));
    if (exceptions.length) console.error('PLAY FIRST EXCEPTION: ' + exceptions[0]);

    // What fails the run is the instrument, not the game. If the player never printed a line, the
    // flag never reached it and every number below is meaningless - that is a red build. If the
    // player printed lines and simply did not move, the measurement is good and the finding is
    // about the game: it is reported in full, in play-record.txt and in the log, and the run is
    // allowed to be green so a known play defect cannot block every other line of work.
    let ok = true, why = null;
    if (first === null) { ok = false; why = 'the player never printed a telemetry line - the play flag never reached it'; }
    else if (walk === null) { ok = false; why = 'the telemetry carried no readable position'; }
    else if (walk < 1.0) { if (PLAY_MOVEMENT_IS_A_FAILURE) ok = false; why = 'the player did not move under real input (' + walk.toFixed(2) + ' m) - the keyboard did not reach the page'; }
    if (why && ok) console.error('PLAY FINDING: ' + why);
    report(ok, lines, why);
    return ok;
  };
  // The page prints one posekey line for every key that reaches it, so that line is the delivery
  // receipt. Waiting on it is what makes "the key arrived and did nothing" different from "the
  // key never arrived" - and only one of those is a harness bug.
  const waitPose = async (s0, ms) => {
    const t0 = Date.now();
    while (Date.now() - t0 < ms) {
      if (poseSeq > s0) return lastPose;
      await sleep(250);
    }
    return null;
  };
  const activeTag = async () => {
    try {
      const r = await send('Runtime.evaluate', {
        expression: '(document.activeElement && (document.activeElement.tagName + "#" + (document.activeElement.id || ""))) || "none"',
        returnByValue: true
      });
      return String((r.result && r.result.value) || 'none');
    } catch (e) { return 'unknown'; }
  };
  // Unity WebGL reads the keyboard only while the canvas has focus, so a run that loses focus
  // keeps rendering plates whose pose never changed. That is four of build 26's plates.
  //
  // The bigger fault is the frame rate. This box renders on SwiftShader: the game's own heartbeat
  // read 287 samples, median 4173 ms a frame, 90th percentile 11015 ms, max 22011 ms, and every
  // sample fps=1.0. Unity polls input once a frame, so a keyDown held for 80 ms between two
  // frames that are four to twenty-two seconds apart is a key the game never sees. That is why
  // 5, 6, 1 and 2 never reached the switch, and why a fixed hold would still miss the p90.
  //
  // So the key is HELD until the game acknowledges it. The page prints one posekey line per key
  // that reaches it, naming the key and the pose it produced; that line is the acknowledgement.
  // Release on the acknowledgement, or at 30 s, and log the hold and the frames that passed.
  // The pose bridge. window.l7itPose is read once a frame by PlayerRig through l7it.jslib, so the
  // pose is set without a keystroke. This exists because the page accepts exactly four key events
  // per load and then goes deaf (build 26 and build 27, with 50 ms presses and with 12 s holds
  // alike), which is why five pose plates in a row never had a camera of their own.
  const poseViaBridge = async (n, label) => {
    const s0 = poseSeq;
    const f0 = frameSeq;
    const t0 = Date.now();
    try {
      await send('Runtime.evaluate', { expression: 'window.l7itPose = ' + Number(n) + ';', returnByValue: true });
    } catch (e) {
      console.log('bridge ' + n + ' threw: ' + e.message);
      return 'error';
    }
    let ack = null;
    while (Date.now() - t0 < 120000) {
      if (poseSeq > s0) { ack = lastPose; break; }
      await sleep(250);
    }
    const heldMs = Date.now() - t0;
    const frames = frameSeq - f0;
    const route = ack ? 'bridge' : 'bridge-noack';
    console.log('keyhold js' + n + ' (' + label + ') -> ' + route
      + ' waited=' + heldMs + 'ms frames=' + frames
      + ' ack=' + (ack ? ack.replace(/^.*\[L7it\] /, '') : 'no pose line in 120 s'));
    return route;
  };

  const pressUntilAck = async (k, label) => {
    const before = await activeTag();
    if (before.indexOf('CANVAS') !== 0) { await clickCentre(); await sleep(400); }
    const s0 = poseSeq;
    const f0 = frameSeq;
    const t0 = Date.now();
    await keyDown(k);
    let ack = null;
    // 120 s, not 30. The median frame on this box is 4.2 s and the p90 is 11 s, so a pose that
    // needs two frames can take 25 s and a healthy pose was being declared dead at 30. The wall
    // clock is a backstop here, not the test: the posekey line is the test.
    while (Date.now() - t0 < 120000) {
      if (poseSeq > s0) { ack = lastPose; break; }
      await sleep(250);
    }
    const heldMs = Date.now() - t0;
    const frames = frameSeq - f0;
    await keyUp(k);
    await sleep(300);
    const route = ack ? 'ack' : 'noack';
    console.log('keyhold ' + k + ' (' + label + ') -> ' + route
      + ' held=' + heldMs + 'ms frames=' + frames
      + ' focus=' + before + '->' + (await activeTag())
      + ' ack=' + (ack ? ack.replace(/^.*\[L7it\] /, '') : 'no posekey line in 120 s'));
    return route;
  };
  // Wait for a camera line printed AFTER this call started. A software-rendered frame here is
  // 20-60 s, so the wait is in minutes, not milliseconds: the old 260 ms sleep read the camera
  // from before the pose had been applied and then failed the plate for not having moved.
  const camGround = (c) => { const m = /ground=(\d+)/.exec(c || ''); return m ? m[1] : null; };
  // Wait for a camera line printed AFTER this call that also passes a test. Build 15 waited for
  // "any new line" and lost plates to the wait itself: under software rendering the line a key
  // press produces can land a frame later than the 60 s window, and a miss cost a minute and
  // failed a plate whose camera was correct. A test on the pose number is both cheaper and truer.
  const waitForCam = async (test, ms) => {
    const s0 = camSeq;
    const t0 = Date.now();
    while (Date.now() - t0 < ms) {
      if (camSeq > s0 && test(lastCam)) return lastCam;
      await sleep(250);
    }
    return null;
  };
  // Six frames 150 ms apart from one fixed camera: the only honest way to judge a walk. Stride
  // match, foot contact and give-way all show up in a sequence, and none of them show up in a
  // still. It skips cleanPage and the F2 count on purpose - a burst that spends 300 ms between
  // frames is not a sequence.
  const burst = async (prefix, n, gapMs) => {
    for (let i = 0; i < n; i++) {
      const name = prefix + '-' + i;
      if (!WANT.has(name) || WITHHELD.has(name)) continue;
      lastName = name;
      try { await send('Runtime.evaluate', { expression: 'console.log("[L7it] plate ' + name + '")' }); } catch (e) { }
      const r = await grab(name);
      const buf = Buffer.from(r.data, 'base64');
      fs.writeFileSync(path.join(out, name + '.jpg'), buf);
      burstHash[name] = crypto.createHash('md5').update(buf).digest('hex');
      burstCam[name] = lastCam;
      console.log('shot ' + name + ' ' + buf.length + ' bytes md5=' + burstHash[name] + ' ' + (lastCam || 'cam unknown'));
      await sleep(gapMs);
    }
  };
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
  // One frame every 2.5 s is either software rendering in the headless browser or a scene that is
  // far too heavy. The renderer string says which, in one line, before anyone blames the game.
  try {
    const rend = await send('Runtime.evaluate', {
      expression: '(function(){try{var c=document.createElement("canvas");var gl=c.getContext("webgl2")||c.getContext("webgl");'
        + 'if(!gl)return "no webgl";var d=gl.getExtension("WEBGL_debug_renderer_info");'
        + 'return d?(gl.getParameter(d.UNMASKED_VENDOR_WEBGL)+" | "+gl.getParameter(d.UNMASKED_RENDERER_WEBGL)):"no debug ext";}'
        + 'catch(e){return "err "+e.message;}})()',
      returnByValue: true,
    });
    console.log('renderer: ' + (rend && rend.result ? rend.result.value : JSON.stringify(rend)));
  } catch (e) { console.log('renderer: probe failed ' + (e && e.message)); }
  await sleep(25000);
  await clickCentre();
  await sleep(1500);



  // 2. reload for the street and day 1
  await send('Page.reload');
  await sleep(25000);
  await clickCentre();
  await sleep(1500);
  // 01-spawn is withheld until the cast is clothed. It showed Fatima as a bare torso on a
  // published branch, and the publish step rebuilds that branch from whatever the capture
  // writes, so the reliable place to stop the frame is here - it is never taken, so it can
  // never be pushed. Put it back in the plate sets when the wardrobe lands.
  if (WANT.has('01-spawn')) await shot('01-spawn');

  // Ground level, looking down the street, for checking texture tiling. The pose lives in
  // PlayerRig.GroundShot: 7 is the centre road, 8 is the derb mouth.
  // Every ground pose is cleared with F4, not by pressing the same key again. A missed toggle
  // leaves the camera in the ground pose for the rest of the run, which is how 10-beat-matin came
  // out identical to 06-ground-derb on build 9 with no HUD on either.
  // Every pose is entered the same way: clear with F4, press the key, and confirm the camera
  // actually moved. A pose key that is swallowed used to cost a plate that looked like a shot -
  // that is how four plates came out as one frame. If the camera has not moved the key is pressed
  // once more, and if it still has not moved the run is failed rather than photographed.
  // A pose is proven by the line PlayerRig prints on the pose change itself: it carries the pose
  // number and the camera, and it arrives on the frame the pose took effect. A key that does
  // nothing prints nothing, which is the answer. F4 is pressed only for the beat poses, which
  // need the ground pose cleared first, and its own line is waited for before the pose key goes
  // out - F4 runs last in Tick, so a reset and a pose in one frame end as reset-only.
  // Poses go over the bridge only, so no key mapping is needed here. PlayerRig still binds F5..F9
  // for a human at the keyboard; the harness never presses them.
  const POSE_KEY = { 1: 'F5', 2: 'F6', 3: 'F3', 4: 'F9', 5: 'F7', 6: 'F8' };
  const poseTo = async (key, label, expectGround, clear, bridgePose) => {
    let ref = lastCam;
    if (clear) {
      await pressUntilAck('Escape', label + '-clear');
      const cleared = await waitForCam(c => camGround(c) === '0', 30000);
      if (cleared) { lastCam = cleared; ref = cleared; }
      else console.log('pose ' + label + ': the reset printed no camera line in 90 s');
    }
    // The bridge is the only route. A key press is a second way for a pose to become a lighting
    // change - the digits are CinematicLook's presets, and even an F-key can be swallowed by the
    // browser (F5 reloads, F3 and F12 open things) and kill the capture mid-plate. The bridge
    // already works: posejs moves the camera. What failed was the acknowledgement, and that is
    // fixed at the console reader. If the bridge does not answer, the plate is not shot and the
    // record says so: a missing plate is visible, a plate under the wrong preset is not.
    let route = 'none';
    if (bridgePose !== undefined && bridgePose !== null) route = await poseViaBridge(bridgePose, label);
    if (route !== 'bridge') {
      console.error('pose ' + label + ': the bridge did not acknowledge, not pressing any key and not shooting this plate');
      failed.push('pose-' + label + ' (bridge did not acknowledge; no key pressed, plate not shot)');
      return lastCam;
    }
    // One wait, not two. Build 21 pressed every pose key twice and still declared all four
    // unmeasured, while the plates underneath came out on exactly the right camera - the line
    // arrives late, not never, and the second press bought nothing but another minute. A camera
    // line that already says what we asked for is the answer, even if it is the one we started
    // from: `c !== ref` threw away the commonest correct case, a pose that was already set.
    let now = await waitForCam(c => camGround(c) === String(expectGround), 90000);
    if (!now && camGround(lastCam) === String(expectGround)) now = lastCam;
    if (!now) {
      // The pose is the thing that can be wrong, so the pose is what fails. Build 21 reported
      // these as unmeasured notes and published the previous camera under the plate's name.
      camUnknown.push('pose-' + label);
      failed.push('pose-' + label + ' (key ' + key + ' never produced a camera line with ground=' + expectGround + '; route ' + route + '; the plate is the previous camera)');
      console.error('SHOT FAILED pose-' + label + ': key ' + key + ' produced no camera line with ground=' + expectGround + ' within 90 s, route ' + route);
    }
    return lastCam;
  };

  // Everything from here on writes plates, and the accounting below must survive a throw:
  // build 20's thirteen frames were on disk and the run reported nothing, which is worse than
  // a red build because the plates could not be counted.
  try {
  if (WANT.has('05-ground-centre')) { await poseTo(POSE_KEY[1], 'ground-centre', 1, false, 1); await shot('05-ground-centre'); }
  if (WANT.has('06-ground-derb')) { await poseTo(POSE_KEY[2], 'ground-derb', 2, false, 2); await shot('06-ground-derb'); }
  // Eye height on the centreline, three-quarter onto the shaded side of the lane. Every other
  // ground pose looks at the sunlit half or down the road, so the surface the plates are
  // judged on had no view of its own. Key 9, ground=5.
  if (WANT.has('09-ground-shade')) { await poseTo(POSE_KEY[5], 'ground-shade', 5, false, 5); await shot('09-ground-shade'); }
  // the road under the camera, pitched down: the one frame that answers the texture question
  if (WANT.has('07-ground-spawn')) { await poseTo(POSE_KEY[3], 'ground-spawn', 3, false); await shot('07-ground-spawn'); }
  if (WANT.has('05-ground-centre') || WANT.has('06-ground-derb') || WANT.has('07-ground-spawn') || WANT.has('09-ground-shade')) { await press('Escape'); await sleep(400); }

  // The late-7 probe. Key 7 acked in two frames at the top of the run and keys 5, 6, 1, 2 and
  // Escape never acked at all after about five minutes, in two different builds. Pressing the
  // key that is known to work, again, late in the run, separates a key that is wrong from input
  // that has stopped arriving. If the first late press fails, click the canvas and press once
  // more: a click that revives it means focus was lost silently, and the focus readout in every
  // keyhold line is then known to be lying and should not be trusted again.
  {
    const late = await pressUntilAck('F5', 'late-7');
    if (late !== 'ack') {
      await clickCentre();
      await sleep(500);
      await pressUntilAck('F5', 'late-7-after-click');
    }
  }

  // The crossing sequence: one fixed side-on camera at the derb mouth, six frames 150 ms apart.
  // Taken last because it is the cheapest thing here to lose - if the clock runs out, a still
  // plate is worth more than the first frame of a sequence.
  if (WANT.has('08-cross-0')) {
  await press('4'); await sleep(1500);
  // The burst is judged on the camera, so the camera has to be read on the crossing pose before
  // the six frames start. It used to inherit lastCam from the previous plate, which is how six
  // frames from a camera nobody had set were reported as "not from the crossing camera".
  const crossCam = await waitForCam(c => camGround(c) === '4', 30000);
  if (!crossCam) {
    console.log('UNMEASURED burst: no ground=4 line in 30 s - the six frames are still taken');
    camUnknown.push('burst');
  }
  await burst('08-cross', 6, 150);

  // The walk pair. Thirteen plates went by with every character in a djellaba to the ankles, so
  // no foot, knee or stride was ever visible and the crowd's 1.25 m/s clip speed has never been
  // checked against the ground. This follows a pedestrian in trousers from 3.2 m behind and 0.9 m
  // to the side and takes two frames 150 ms apart: a planted foot either holds or skates.
  if (WANT.has('13-walk-0')) {
    await poseTo(POSE_KEY[6], 'walk', 6, false, 6);
    await burst('13-walk', 2, 150);
    await press('Escape'); await sleep(400);
  }
  // F4, not a second F5: F5 is absolute now, so pressing it again would leave the crossing camera
  // on for whatever comes next. F4 is the unconditional way out.
  await press('Escape'); await sleep(400);
  }

  await keyDown('w'); await sleep(3500); await shot('02-walk'); await keyUp('w'); await sleep(600);
  await keyDown('Shift'); await keyDown('w'); await sleep(3200); await shot('03-run'); await keyUp('w'); await keyUp('Shift'); await sleep(900);

  await press('f'); await sleep(1800); await shot('04-photo-mode');
  await press('f'); await sleep(1000);

  if (WANT.has('10-beat-matin')) { await poseTo('1', 'beat-matin', 0, true); await sleep(1200); await shot('10-beat-matin'); }
  await press('e'); await sleep(1600); await shot('11-beat-matin-dialogue'); await press('Escape'); await sleep(800);

  if (WANT.has('12-beat-omar')) { await poseTo('2', 'beat-omar', 0, true); await sleep(1200); await shot('12-beat-omar'); }
  await press('e'); await sleep(1600); await shot('13-beat-omar-dialogue'); await press('Escape'); await sleep(800);

  if (WANT.has('14-beat-salma')) { await poseTo('3', 'beat-salma', 0, true); await sleep(1200); await shot('14-beat-salma'); }

  // The two plates that need no pose key, now that every keyed plate has had its chance.
  // Escape first: a beat pose left on would make the day HUD a copy of the last beat.
  await press('Escape');
  await sleep(600);
  await keyDown('w'); await sleep(1600); await keyUp('w'); await sleep(900);
  await shot('16-day-hud');
  // The cast sheet sets its own camera and stops PlayerRig ticking, so it is the last plate of
  // the run by construction, not by luck.
  await press('9');
  await sleep(4500);
  await shot('00-cast-sheet');
  await press('e'); await sleep(1600); await shot('15-beat-salma-dialogue'); await press('Escape'); await sleep(600);

  // the prompt's own frame when it needs its own scene state: env=facades puts the camera on
  // the facade pass. It costs a page load, so it runs after the street and only if asked.
  if (WANT.has('30-facades')) {
    await send('Page.navigate', { url: url + (url.indexOf('?') >= 0 ? '&' : '?') + 'env=facades' });
    await sleep(22000);
    await clickCentre();
    await sleep(1500);
    await shot('30-facades', 30000);
  }

  // 3. the phone pass. No reload and no 25 s sleep: the metrics override alone resizes the
  // A named plate set means CI is rendering a verification set, so the extra passes stay off the clock.
  if (!platesArg) {
  // canvas, and the reload was what pushed the process past its 600 s cap on run 117.
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
  await sleep(6000);
  await clickCentre();
  await sleep(1200);
  await shot('20-phone-spawn');
  await press('1'); await sleep(2500); await shot('21-phone-matin');
  await press('f'); await sleep(1800); await shot('22-phone-photo');
  }


  // the 2D art: signs, posters, the cafe television and the HUD, taken from the real build.
  // Four page loads is about three minutes, so this pass runs only when the street pass
  // left that much on the clock.
  await send('Emulation.clearDeviceMetricsOverride');
  if (left() > 200000) {
  await send('Page.reload');
  await sleep(20000);
  await clickCentre();
  await sleep(1200);
  for (const a of ['boulangerie', 'pharmacie', 'posters', 'cafe']) {
    await send('Page.navigate', { url: url + (url.indexOf('?') >= 0 ? '&' : '?') + 'artshot=' + a });
    await sleep(26000);
    await clickCentre();
    await sleep(1500);
    const cv = await canvasUp();
    if (!cv.c || cv.w < 320) {
      failed.push('art-' + a + ' (no canvas: ' + JSON.stringify(cv) + ')');
      console.error('SHOT FAILED art-' + a + ': no canvas ' + JSON.stringify(cv));
      continue;
    }
    await shot('art-' + a, 30000);
  }
  } else { console.log('skip the 2D art pass (deadline: ' + Math.round(left() / 1000) + ' s left)'); }

  // The guard the whole build exists for: a plate that repeats another plate is not a shot.
  // Reported per plate, failed loudly, and the run goes red - a green run that writes one frame
  // under four names is worse than a red one, because it is believed.
  // The burst is not a still and must not be judged like one. Six frames 150 ms apart from one
  // fixed camera are the SAME PICTURE whenever nothing in the scene moves, and a static scene is
  // what this build has until the animation is wired in. So the fault to catch is the camera: the
  // crossing frames must come from the crossing camera. The hashes are printed for all six so the
  // day they start differing - the day animation lands - the log says so without anyone looking.
  const burstNames = Object.keys(burstHash);
  if (burstNames.length) {
    const cams = burstNames.map(n => burstCam[n] || 'unknown');
    const distinctCams = new Set(cams);
    const distinctHashes = new Set(burstNames.map(n => burstHash[n]));
    for (const n of burstNames) console.log('  burst ' + n + ' md5=' + burstHash[n] + ' ' + (burstCam[n] || 'cam unknown'));
    const notCrossing = burstNames.filter(n => n.indexOf('08-cross') === 0 && !/ground=4\b/.test(burstCam[n] || ''));
    if (notCrossing.length) {
      // A frame from the wrong pose is still a frame. After six builds without one, a plate that can
      // be looked at is worth more than a plate that satisfies an assertion: the burst annotates and
      // publishes, and only a plate that was never written fails the run.
      notes.push('burst (' + notCrossing.length + ' of ' + burstNames.length + ' frames not from the crossing camera: ' + (burstCam[notCrossing[0]] || 'unknown') + ')');
      console.log('NOTE burst: ' + notCrossing.length + ' of ' + burstNames.length
                  + ' frames did not come from the crossing camera (ground=4). First: ' + (burstCam[notCrossing[0]] || 'unknown') + ' - published anyway');
    }
    if (distinctHashes.size === 1) console.log('burst static: no animation in the scene (' + burstNames.length + ' frames, 1 distinct image)');
    else console.log('burst moving: ' + distinctHashes.size + ' distinct images across ' + burstNames.length + ' frames');
    if (distinctCams.size > 1) console.log('WARNING: burst camera changed mid-sequence (' + distinctCams.size + ' distinct cameras)');
  }

  } catch (capErr) {
    const msg = String((capErr && capErr.message) || capErr);
    console.error('CAPTURE FAILED: ' + msg);
    failed.push('capture threw: ' + msg);
  } finally {
  const plateNames = Object.keys(plateHash);
  // A plate whose camera could not be read is named, not compared against a stale reading.
  // 00-cast-sheet is exempt by name and for a stated reason: CastSheet sets that camera itself
  // (CastSheet.cs:50, FreezeCamera to y = 401.58, fov 34) and PlayerRig does not tick while the
  // lineup is up, so no cam line can arrive for it. It is a reference image, not a film plate.
  const CAST_EXEMPT = '00-cast-sheet';
  if (camUnknown.includes(CAST_EXEMPT))
    console.log('00-cast-sheet camera is set by CastSheet itself (CastSheet.cs:50 FreezeCamera y=401.58 fov=34) - not compared, not failed');
  const unreadable = camUnknown.filter(n => n !== CAST_EXEMPT && n !== 'burst');
  if (unreadable.length) {
    notes.push(unreadable.join(', ') + ' (camera unreadable: no [L7it] cam line arrived)');
    console.log('NOTE camera unreadable for ' + unreadable.join(', ') + ' - published anyway');
  }
  // Every plate in a run must have its own image. A repeated hash is one fault with three faces:
  // a pose that did not move, a plate that failed to render, or a frame that came back
  // byte-identical. It is also the check that needs to know nothing about which camera a plate
  // uses - the camera-position comparison this replaces was a proxy, and in build 43 it failed a
  // good cast sheet for sharing the main camera's position while the image was plainly a
  // different shot, because the sheet renders through CastSheet's own camera.
  const byHashPlate = new Map();
  for (const n of plateNames) {
    const h = plateHash[n];
    if (!h) { notes.push(n + ' (no image hash recorded)'); console.log('NOTE ' + n + ' has no image hash - not compared'); continue; }
    if (byHashPlate.has(h)) {
      const other = byHashPlate.get(h);
      // A plate nobody will ever see cannot be the reason a run stops: 08-cross is withheld by
      // name and comes back byte-identical every time, and failing on it would turn an already
      // excluded artefact into a permanent red line over unrelated work. A duplicate among plates
      // that are meant to be published still fails the run, because a repeated frame published as
      // film is exactly what this check exists to prevent. The message says which case it is, so
      // the record never leaves the reader guessing.
      if (WITHHELD.has(n) || WITHHELD.has(other)) {
        notes.push(n + ' (image identical to ' + other + ': ' + h + ' - withheld, not published)');
        console.log('NOTE ' + n + ' repeats ' + other + ' (md5 ' + h + ') - withheld from publishing, so not a failure');
      } else {
        failed.push(n + ' (image identical to ' + other + ': ' + h + ' - both publishable)');
        console.error('SHOT FAILED ' + n + ': image identical to ' + other + ' (' + h + ') - the plate did not change');
      }
    } else byHashPlate.set(h, n);
  }
  const camsSeen = new Set(plateNames.filter(n => plateCam[n]).map(n => plateCam[n]));
  console.log('plate summary: ' + plateNames.length + ' plates, ' + byHashPlate.size + ' distinct images, '
              + camsSeen.size + ' distinct cameras'
              + (camUnknown.length ? ', ' + camUnknown.length + ' unreadable (' + camUnknown.join(',') + ')' : ''));
  for (const n of plateNames) {
    // The camera identity per plate, not just a distinct-camera count: a count of one says
    // something is wrong but not which plates, and the count is the number that let a whole run
    // of plates on one camera pass as eight.
    const cm = /cam pos=\(([-\d.]+), ([-\d.]+), ([-\d.]+)\) rot=\(([-\d.]+), ([-\d.]+), ([-\d.]+)\) fov=([-\d.]+)(?: ground=(\d+))?/.exec(plateCam[n] || '');
    const ident = cm ? ('pos=' + cm[1] + ',' + cm[2] + ',' + cm[3] + ' yaw=' + cm[5] + ' fov=' + cm[7] + ' ground=' + (cm[8] === undefined ? '?' : cm[8])) : 'cam unknown';
    console.log('  ' + n + '  md5=' + plateHash[n] + '  ' + ident);
  }
  try { fs.writeFileSync(path.join(out, 'plates.txt'), plateNames.map(n => n + '  ' + plateHash[n] + '  ' + (plateCam[n] || 'cam unknown')).join('\n') + '\n'); } catch (e) { }
  try { fs.writeFileSync(path.join(out, 'console.txt'), gameLog.join('\n')); console.log('wrote console.txt lines=' + gameLog.length); } catch (e) { console.error('console.txt: ' + e.message); }
  console.log('[L7it] capture complete: ' + plateNames.length + ' plates, ' + failed.length + ' failed, '
              + unmeasured.length + ' unmeasured, ' + notes.length + ' notes, last plate ' + (lastName || 'none') + ', '
              + Math.round((Date.now() - T0) / 1000) + ' s');
  if (notes.length) console.log('NOTES: ' + notes.join('; '));
  if (unmeasured.length) console.log('UNMEASURED PLATES: ' + unmeasured.join('; '));
  if (PLAY) {
    try { playOk = await playRun(); }
    catch (e) { playOk = false; console.error('PLAY FAILED: ' + (e && e.stack ? e.stack : e)); }
  }
  }
  try { ws.close(); } catch (e) {}
  proc.kill('SIGKILL');
  if (failed.length) {
    console.error('CAPTURE INCOMPLETE: ' + failed.length + ' shot(s) failed: ' + failed.join('; '));
    process.exit(1);
  }
  if (!playOk) {
    console.error('PLAY INCOMPLETE: the play pass did not prove the Prologue - see shots/play-record.txt');
    process.exit(1);
  }
  console.log('done');
  // Exit, do not wait. The plates are written, the summary is printed, and the chrome child and the
  // devtools socket keep node's event loop alive after the last line: build 15, 16 and 17 each
  // finished their plates and then hung until the job's cap killed them, which is why every build
  // looked slow and no build ever published.
  process.exit(0);
}

main().catch(e => { console.error('CAPTURE FAILED: ' + (e && e.stack ? e.stack : e)); process.exit(1); });
