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
// Proves in the log that this file reached the build at all: if this line never appears, the
// framework was compiled without the jslib and every bridge call is a stub returning zero.
console.log('[L7it] jslib loaded');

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
    // Said once, the moment the flag is first seen from inside the library. Silence here while the
    // page reads back 1 means the game and the harness are not looking at the same window.
    if (v !== 0 && !L7itPlayGet._said) { L7itPlayGet._said = 1; console.log('[L7it] jslib sees play=' + v); }
    return v;
  }
});
