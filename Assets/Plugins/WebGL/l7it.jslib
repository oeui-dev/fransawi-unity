// The pose bridge for the capture harness.
//
// The WebGL player on the CI box renders on SwiftShader at 1-4 fps, and - the part that killed
// every pose plate - it stops accepting key events after exactly four events per page load.
// Build 26 counted Mouse0, W, F2, Alpha9 and then silence; build 27 counted Mouse0, Alpha7, F2,
// Alpha8 and then silence, with the key held for twelve seconds. Four events, then nothing, in
// two different harness versions.
//
// So the harness sets a number in the page and the game reads it once a frame: no keyboard, no
// focus, no CDP dispatch, no dependence on how long a frame takes. PlayerRig calls L7itPoseGet
// each Tick and treats a new value exactly like a pose key: it sets GroundShot, prints its camera
// line, and the plate is taken from the camera that line names.
// A top-level var is fine here; a top-level console.log is not, because emscripten runs this file
// through node to extract its symbols and reads the result as JSON.
var _l7itSaidAlive = 0;
var _l7itSaidPlay = 0;

mergeInto(LibraryManager.library, {
  L7itPoseGet: function () {
    return (typeof window.l7itPose === 'number') ? window.l7itPose : -1;
  },

  // The play flag. The harness sets window.l7itPlay = 1 when it wants the player to say where it
  // is once a second. It is a flag, not an input: nothing about the game's behaviour changes, and
  // the movement still has to come from the keyboard. A play proof that drove the body through a
  // bridge would prove the bridge, not the game.
  L7itPlayGet: function () {
    var v = (typeof window.l7itPlay === 'number') ? window.l7itPlay : 0;
    // Said once, on the first frame, from inside a function. A top-level console.log here looks
    // harmless and is not: emscripten runs the js library through node to extract its symbols and
    // reads the result as JSON, so anything that writes to stdout at load time corrupts that parse
    // and the whole WebGL link fails with a JSONDecodeError. Build 54 died exactly that way.
    if (!_l7itSaidAlive) { _l7itSaidAlive = 1; console.log('[L7it] jslib alive, play=' + v); }
    // Said once, the moment the flag is first seen from inside the library. Silence here while the
    // page reads back 1 means the game and the harness are not looking at the same window.
    if (v !== 0 && !_l7itSaidPlay) { _l7itSaidPlay = 1; console.log('[L7it] jslib sees play=' + v); }
    return v;
  }
});
