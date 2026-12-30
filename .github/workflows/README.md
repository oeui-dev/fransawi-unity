# How the workflows on this branch are triggered

Read this before pushing anything to `street3d`. Two workflows watch the same branch and only one
of them is the one you usually want.

## street3d.yml - triggered by PUSH

A push to `street3d` starts **Street3D**: materialize the project, Android APK, WebGL preview and
capture, publish the playable build. That is a long, expensive pipeline and it is not the native
frame capture.

## native-capture.yml - dispatch only

The Linux player, Xvfb and llvmpipe capture is `workflow_dispatch`. Nothing about a push starts it.
It takes a `timeout_seconds` input for the player's wall clock.

## The rule that follows

A code change meant to be tested by a native frame is committed **with `[skip ci]` in the commit
message**, and then `native-capture` is dispatched by hand on that exact head. A code push without
`[skip ci]` burns a whole WebGL build on a change nobody meant to publish that way.

Three runs were spent learning this. The commit message is the only switch there is.

## probe-frame.yml - dispatch only, read once, delete

Moves one finished run's `native-shots` artifact onto the short-lived `native-probe` branch so a
frame and its log can be read. It builds nothing.

- Inputs: `run_id`, and `artifact` (default `native-shots`).
- It copies the whole player log as `probe-full.log`, not a grep digest, because a digest decides
  what matters before anyone has read it.
- Delete `native-probe` as soon as the bytes are in hand, **by name, inside its own row**. Never
  delete a branch by position in a list; a list reorders and the wrong ref goes with it.

## The build guard

`native-capture.yml` carries a failure-only step, "Make sure a red build leaves something to read".
Unity can die before it opens `build/unity-build.log` - a script compile error does exactly that -
which leaves three separate steps reporting "failed, reason unknown". The guard writes a placeholder
log saying so, prints the last 120 lines into the step output, and the upload step carries the file.

If a build is red and there is still no log, the guard itself failed, and that is worth a run of its
own to find out why.
