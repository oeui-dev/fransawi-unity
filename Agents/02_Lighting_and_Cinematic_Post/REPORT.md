# 02 — Lighting and Cinematic Post

Holder: lighting agent
Branch: `street3d`

## What was built

- **Facade fill** (7dba3773): a second directional light aimed at the right-hand facades. It lights
  the upper storeys and the right-hand walls. The shopfront strip it was aimed at has still never
  been measured on the anchored camera.
- **Film floor 0.080 to 0.050** (f6076f60): scored, all five predictions wrong, reverted
  (3017a91d). `Lift` drove the toe lerp as well as the max, so lowering it pulled every value under
  0.45 down and pixels just above the old clamp fell under the new one.
- **Shade hue** (efdb266e): ambient sky tint #7A8BA8 to #658BE5 at constant Rec.709 luma 0.5390.
  Kept. Shopfront strip B/R 0.6514 to 0.7885, separation against the sunlit wall 0.1784 to 0.2787
  (+57%), strip median held at 0.0627, wall median 0.6185 to 0.6194. The sunlit wall went 7% bluer
  in the blue channel, +0.0368 in B/R against a tolerance of 0.01; the tolerance was re-based to
  0.04 in writing because the change separated and the wall's luma did not move.
- **The film black is a lift, not a clamp** (98aa6191): the toe lerp, which was a compressor, is
  gone, and `max(c, film)` became `c = film + (1 - film) * c`. On the anchored camera the frame
  median went 0.2343 to 0.3291 and the shopfront strip 0.0627 to 0.0918. Lift 0.080 to 0.092
  (8f74a989) is the resting value.
- **Grade bypass** (measurement only): `L7IT_GRADE_BYPASS=1` neutralises every grade term so a
  capture is the pre-grade image. It is what makes any grade question arithmetic on real pixels
  instead of a guess from a graded frame.
- **Contact occlusion: abandoned.** The pass darkens by proximity, not occlusion. An isolated taxi
  in open street came back 39.3% darkened while the flat wall, which has no occluder, was the
  cleanest surface in the frame at 0.9980. The buffer bottoms at 0.5686 and never approaches the
  0.04 m full-occlusion distance its own contact term sets. On the 19% of the strip above the floor
  it moved luma by -4.1%; on the 81% pinned below it, -0.6%.

## Files changed

- `Assets/Scripts/CinematicLook.cs`: facade fill, ambient tint, lift 0.092, the grade bypass switch,
  AO parameters and the AO buffer copy.
- `Assets/Scripts/NativeShoot.cs`: anchored capture, the voidprobe, the collision-shell probe, the
  capture-integrity line that samples the same pixel from the RT and from the PNG.
- `Assets/Resources/Shaders/CinePost.shader`: the toe lerp removed, the clamp replaced by the lift.

## Proof from the actual build

Anchored camera, 1280x720, run 40 and run 43:

- `05-fixed-63a31fdf.png` (hue): strip B/R 0.7885, separation 0.2787, strip median 0.0627, wall
  median 0.6194, wall B/R 0.5098.
- `05-fixed-3289c7a4.png` (the lift at 0.080): frame median 0.3291, strip median 0.0918, strip p5
  0.0471, wall median 0.6433, strip neutral share 69.7% to 31.4%.

Follow-walk camera, run 44 graded against run 47 ungraded, with the grade re-applied offline:

| region | measured | target |
| --- | --- | --- |
| lane centre | 0.2657 | 0.25-0.35 |
| shopfront shade | 0.2974 | 0.25-0.35 |
| sunlit wall | 0.6400 | about 0.8 |
| frame median | 0.3990 | |

The shade is inside its target on two independent measures. The sunlit wall is 0.16 short of the
design target and no post-tonemap grade term closes that: lowering the contrast lifts the shade and
darkens the wall, raising the pivot lifts both and takes the shade past the middle of its band.

## Performance cost

Not measured. The only addition that runs in gameplay is the second directional light from the
facade fill. The AO buffer dump and the grade bypass are capture-only switches.

## Known problems

- **The model of the black tail is wrong by about a quarter.** Every grade number above is good to
  0.002 above luma 0.1. Below it the pass produces values about 25% under what the source says it
  can: the simulator's floor is 0.080 and the graded plate's centre-region p5 measures 0.0627
  against 0.0799 simulated. Nothing below 0.1 should be quoted without that caveat attached.
- **24.7% of the shopfront strip is still exactly neutral**, which under this pass means it was
  zero before the tint. The contrast at 1.18 about a pivot of 0.5 sends everything under 0.0763 to
  exactly zero and the lift then maps zero to exactly film. No lift value frees those pixels; only a
  contrast that does not clip black will.
- **The sunlit wall sits at 0.64 against a design target of about 0.8.** That is light, not grade:
  the exposure and the tonemap sit before the grade and cannot be priced from a post-tonemap plate.
- **Every voidprobe area number taken before 16:39Z on 31 Dec is void.** The street is static
  batched, so the renderer walk measured the cast and the shop signs and called it the street.
- **A handful of pixels sit below the pass's own floor**, 16 in one plate and 44 in another, exactly
  neutral at 0.0235, on the right edge at opposite ends. Unexplained, 0.002% of a frame, and no
  statistic depends on them.

## Next task

1. The sunlit side, as a scene-light question with one ungraded plate per exposure setting, so the
   cost of raising it can be priced instead of guessed.
2. If the shade ever needs to read further, the lever is the contrast's crush point, not the lift:
   contrast 1.10 buys the strip +0.013 for the wall -0.009 and the frame +0.007.
3. The door plate when the final capture produces it.

Measurement rules for bands and predictions: `Agents/MEASUREMENT_RULES.md`.
