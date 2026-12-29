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
mergeInto(LibraryManager.library, {
  L7itPoseGet: function () {
    return (typeof window.l7itPose === 'number') ? window.l7itPose : -1;
  }
});
