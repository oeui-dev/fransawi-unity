# How to get your own build and your own frames

Short version: push a zip to your own branch, and about thirteen minutes later there are
frames of your work rendered from the real build, at a URL anyone can open.

## The rules

- **Never push to `street3d`.** That is the integration branch and a push there cancels the
  build in flight. Your own branch is yours.
- **Do not edit** `.github/workflows/street3d.yml`, `Assets/Editor/BuildAnimator.cs` or
  `Assets/Scripts/IdlePose.cs`. The first is the pipeline; the other two are the animator
  wiring and the idle pose, which are being changed centrally.
- Branch from `street3d` so you inherit the workflow file.

## What the build actually reads

It does not read the repository tree. It reads **one zip at the root of your branch**, named so
that it sorts highest among the `project*.zip` files already there - use
`project-zzzzzzzzzzzzzz.zip` and you will always win. It unpacks that zip over the workspace,
then downloads the CC0 art.

So the zip must carry the whole project source, not just your files. Keep the same layout:

```
Assets/Scripts/*.cs
Assets/Editor/*.cs
Assets/Resources/...        <-- your own new assets go here
Packages/manifest.json
ProjectSettings/ProjectVersion.txt
design/*.md
scripts/*.js
```

**Anything you put under `Assets/Art/` will not appear in the build.** That folder is not in
the zip; it is fetched from the internet at build time. If you have a texture, a poster, a
sign, a news-loop frame, a hair or clothing mesh, put it under `Assets/Resources/` and load it
in code with `Resources.Load`. That is the one rule that will otherwise cost you an evening.

## What happens when you push

A run starts on your branch. It builds the APK and the WebGL build, then runs the headless
capture and publishes the frames to a branch called `shots-<your-branch>`.

Frames are public, no login, because the repo is public:

```
https://raw.githubusercontent.com/oeui-dev/fransawi-unity/shots-<your-branch>/shots/01-spawn.jpg
```

Cache-bust it with `?cb=<anything>` if you look twice, or you will see the old frame.

Only `street3d` publishes the playable site and the installable APK. Your branch never does,
so nothing half-finished reaches the phone.

## The frames you get

The capture is scripted (`scripts/shoot.js`) and always takes the same fifteen shots:

| File | What it shows |
|---|---|
| `00-cast-sheet` | every character on one plate, with a diagnostic overlay |
| `01-spawn` | the boulevard, player at spawn |
| `02-walk` | three and a half seconds of walking |
| `03-run` | three seconds of running |
| `04-photo-mode` | photo mode open, sliders visible |
| `10` / `11` | the morning beat, then its dialogue |
| `12` / `13` | Omar at the washbasin, then its dialogue |
| `14` / `15` | Salma at the wall, then its dialogue |
| `16` | the day HUD |
| `20` / `21` / `22` | the same three in the phone aspect |

If you need a different view - your set piece, a close-up of your texture, your character from
the front - edit `scripts/shoot.js` **in your own zip** and add a `shot('your-name')` line. Do
not change the shared one on `street3d`; I will take your shot list from your zip when I merge.

## If the build fails

Read the failing step's log. `error CS...` is a script error in your zip and it is yours to fix.
If the failure is in the workflow itself - a step that never starts, a checkout failure, a
runner that dies before unpacking - that is mine, and it is worth telling me immediately
because it will look like your work is broken when it is not.
