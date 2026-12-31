# 02 — Lighting and Cinematic Post

Holder: lighting agent
Branch: `street3d`

## What was built

- **Facade fill** (7dba3773): a second directional light aimed at the right-hand facades. It lights
  the upper storeys and the right-hand walls. The shopfront strip it was aimed at has never been
  measured, because the probe that would measure it sits behind a gate the run does not reach.
- **Film floor 0.080 to 0.050** (f6076f60): scored, all five predictions wrong, reverted
  (3017a91d). `Lift` drives the toe lerp as well as the max, so lowering it pulls every value under
  0.45 down and pixels just above the old clamp fall under the new one.
- **Shade hue** (efdb266e): ambient sky tint #7A8BA8 to #658BE5 at constant Rec.709 luma 0.5390.
  Kept.
- **Contact occlusion at shoe scale**: AO radius 0.30 to 0.12, bias 0.03 to 0.010, contact radius
  0.10 to 0.035, contact 0.85 to 1.0, plus a buffer dump that writes `<plate>_ao.png` so the AO
  pass can be looked at instead of guessed at. On the branch, not yet scored.

## Files changed

- `Assets/Scripts/CinematicLook.cs`: facade fill, ambient tint, AO parameters, AO buffer copy.
- `Assets/Scripts/NativeShoot.cs`: anchored capture, and the voidprobe with its area and normal
  measurements.
- `Assets/Resources/Shaders/CinePost.shader`: untouched this round. The floor lives here and is
  the open problem.

## Proof from the actual build

Two plates, same camera (pos 0, 2.268, -49.652; pitch 18; fov 55), 1280x720, runs 39 and 40:

- `05-fixed-38c7d690.png`: floor 0.080 and the facade fill. Shopfront strip B/R 0.6514,
  separation against the sunlit wall 0.1784, strip mean luma 0.0857, wall median 0.6185 and
  B/R 0.4730, paving B/R 0.3057.
- `05-fixed-63a31fdf.png`: the same plus the shade hue. Strip B/R 0.7885, separation 0.2787
  (+57%), strip mean luma 0.0858, wall median 0.6194 and B/R 0.5098, paving B/R 0.3497.

Rejected on its own numbers: `05-fixed-5785fe01.png` (floor 0.050).

What the plates show: the shade goes blue where the sun does not reach, the sunlit wall and the
paving keep their warmth in luma, and the frame stops reading as one orange panel.

## Performance cost

Not measured. The only addition that runs in gameplay is the second directional light from the
facade fill. The AO buffer dump is in the capture harness (`NativeShoot`), not the game.

## Known problems

- **69.5% of the shopfront strip is pinned at the neutral film floor.** The shade there cannot show
  hue or modelling; the floor is standing in for light that is not in the scene.
- **`max(c, film)` couples the black point to the gradient.** One constant drives both the toe lerp
  (`CinePost.shader` line 106) and the clamp (line 134), which is why the floor experiment darkened
  the frame instead of unclamping it.
- **The voidprobe measured nothing architectural.** `EnvArt.Run()` ends with
  `StaticBatchingUtility.Combine` (`EnvArt.cs:65`) and the probe reads `MeshFilter.sharedMesh` only,
  so the street comes back as 1,290 renderers with no mesh. Every area number it printed is a
  measurement of the cast and two signs.
- **The fill has never been measured on its target.** The shutter probe is gated behind a 2,600 s
  fill test that the run does not reach at 194 s per frame.

## Next task

1. Fix the probe: snapshot every `MeshFilter` under the EnvArt root before the Combine, and move the
   probes ahead of the fill gate. Then measure the fill on the strip it was aimed at.
2. Score the AO plate when it lands, and look at `<plate>_ao.png` before the numbers. A buffer that
   reads as a drawing of thin dark lines is a radius that is too tight, not an occlusion result.
3. The shade's problem is light, not grade. The parked part is the lift `c = film + (1 - film) * c`,
   which moves the black point without clamping anything, priced as the shadow ratio (about 9:1 down
   to 5:1 at film 0.065).

Bands, predictions and what to measure on a clamped region: `Agents/MEASUREMENT_RULES.md`.
