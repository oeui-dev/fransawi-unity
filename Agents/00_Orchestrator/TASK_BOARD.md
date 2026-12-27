# L7it — Task board, sprint 1

Canon, as set by the owner: Morocco is not decoration. The game is in French and learning it is
the gameplay. Oued inherits his grandfather Hassan's house on one condition - learn French and
pass DELF B2 within the year. Salma, Joundy, Fatima, Bennis, Omar and Larbi stay, their stories
connected, every event leaving a trace that returns later. Tone: fun, dramatic, melancholic,
interlocking. Visual target: cinematic realism - no cartoon look, no clean generic European
city, no painted-on clothes, no floating props, no sliding feet.

**The rule that decides whether a task is done:** code existing is not done. It is done when it
looks, moves, sounds and plays right in a frame captured from the actual build.

## Sprint 1 priority, in the owner's integration order

level → environment → lighting → characters → animation → NPCs → dialogue → quests → UI →
audio → camera → optimization. QA reviews real frames and sends failures back to the owner of
the failing area.

## One line per role

| # | Role | Holder | Done | Next |
|---|---|---|---|---|
| 01 | Environment Artist — derb and medina | env-art | Street geometry, plot system, medina gate, tram, corniche strip, skyline | Surface swap to ambientCG scans; the eight set pieces; per-block theming |
| 02 | Lighting and Cinematic Post | lighting agent | One warm directional, skybox ambient, linear fog | HDRI ambient, soft shadows, post stack with bloom and a warm grade |
| 03 | Character Artist — faces and skin | char-art | Pack textures and normal maps identified but unused; bind-pose bug found | Faces, hair, eyes wired in; skin material replaced |
| 04 | Wardrobe and Cloth | char-art | Pack has no clothing meshes — confirmed | Clothing built or sourced; no painted clothes |
| 05 | Animation Director — locomotion | animation agent | Controller picks Idle_Loop / Walk_Loop / Jog_Fwd_Loop (fix in #54) | Stride matched to speed, no sliding feet, turn-in-place |
| 06 | Facial Animation and French Lip-Sync | animation agent | Nothing | Not started |
| 07 | NPC AI and Crowd Life | **me** | NPCs walk a straight line at a constant speed | Routines: stop at the cafe, the ferran, the wall; queue; sit |
| 08 | Narrative Designer | writing agent | Day 1 beats scripted in Scenes.cs | Arc for the year, traces and payoffs |
| 09 | French Pedagogy A1–B2 | writing agent | Dialogue exists in French | Progression mapped to DELF B2 |
| 10 | Dialogue Writer — French and Darija | writing agent | Day 1 written, owner's words verbatim | Continue per scene |
| 11 | Quest and Interaction | writing agent | Three interactables on day 1 | Quest graph with traces |
| 12 | Level Designer | **me + env-art** | One 156 m street, road 10.4 m, facades at 8.4 m | Per-block theming: Casa, Marrakesh, Rabat, Tangier in one quarter |
| 13 | Props and Set Dressing | env-art | Parked cars, basic props | Crates, bins, mopeds, three-wheelers, laundry, dishes, chairs |
| 14 | 2D Signage and Texture | art2d | Wave 1 live — painted BOULANGERIE | Arabic painted signs, zellij, graffiti decals, van lettering |
| 15 | UI, HUD and Golden Words | art2d | 20 MAD, COURIR, minimap, photo mode panel all working | Higher-resolution HUD, golden-words display |
| 16 | Audio Director | audio agent | Nothing — the build is silent | Ambience beds first, from the owner's film library, normalised |
| 17 | Camera and Cinematics | **me** | Follow camera, photo mode with distance / rotation / FOV and free camera | Intro and cutscene framing |
| 18 | Gameplay Programmer | **me** | Movement, interaction, photo mode, day HUD | Interaction graph, quest state, saves |
| 19 | Technical Artist and Optimization | **me** | IL2CPP, ARMv7+ARM64, GLES3, 4x MSAA, 90 m shadows, 53 MB APK | ASTC, mip streaming, the 500 MB content budget, frame time on a Mi 10T Lite |
| 20 | QA and Visual Continuity | qa agent | Every run publishes frames | Reject on sight: repeated textures, clean walls, generic faces, bad hands, floating objects, wrong signs, weak animation, broken French, flat light, feet off the ground |

## Build state, 27 Dec 18:45 UTC

- Last fully green run: #49 — APK and WebGL, both artifacts produced.
- #50 lost its Android job to a dropped asset download; the fetch now retries three times.
- #54 carries the crouch fix, the retry, and the split publish jobs.
- APK 53 MB, WebGL 37 MB, capture 1280×577, fifteen frames per run.
- Known wrong right now: the cast crouches (fixed in #54), clothes are invisible (bind poses,
  char-art), surfaces are flat colour, the build is silent, the street is one Casa street.

## Rules of the floor

- One integration branch, `street3d`. Nobody but the integrator pushes to it.
- Every branch builds itself; frames land on `shots-<branch>`.
- New assets go under `Assets/Resources` or they are not in the build. `Assets/Art` is fetched.
- Report a task as done only with a frame or a video from the actual build.

## How to read a failed step log (read this before blaming your own code)

The Actions page shows only the annotations: "Build failed with exit code 1", "no WEBROOT",
"no index.html". Those are the symptoms of the failure, never the cause. Do not guess from them
and do not spend a run on a hunch.

**What does not work.** `api.github.com/repos/<owner>/<repo>/actions/jobs/<job_id>/logs` returns
403 to our HTTP fetch. Do not retry it.

**What works, signed in, in the browser.** Take the job page
`https://github.com/<owner>/<repo>/actions/runs/<run_id>/job/<job_id>`, then follow the check-run
link on it: `https://github.com/<owner>/<repo>/commit/<sha>/checks/<job_id>/logs`. That redirects
to a signed blob URL serving the whole job log as plain text, thousands of lines. Search it.

- Unity compile failure: the line `Scripts have compiler errors.` is followed within a second by
  `Assets/....cs(<line>,<column>): error CSxxxx: <message>`. That one line is the whole answer.
- Runtime failure: the log carries the console output the game printed, `[L7it] ...` lines
  included, in order. A missing frame is usually a line above the error.

**Reading the run list without truncation.** `.../runs?per_page=5` comes back cut at 50 000
characters and will not parse. Ask for one run at a time: `?per_page=1&page=2`, `page=3`.

**Before you rebase.** Only a green sha is a base. Get it from
`.../actions/workflows/469769087/runs?branch=street3d&status=success&per_page=1`. A cancelled run
(#62, #63, #64) says nothing about the tree; it means someone pushed while it was building.
