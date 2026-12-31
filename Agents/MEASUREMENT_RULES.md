# Measurement rules

Two rules for writing a prediction, a kill band or a score against a frame. Both come from the
same mistake, made three times in the lighting role. Read them before committing a band.

## 1. Never judge a clamped region by its median

The film floor is `max(c, film)` in `CinePost.shader`, so every pixel below the floor comes out a
neutral grey: R = G = B. On a region where a large share of pixels sit on the floor, those pixels
hold their value whatever the change does, the median falls inside that pinned mass, and it cannot
move. A band written on the median of such a region measures the pixels that cannot change, not
the change.

On a region where a large share of pixels are pinned, measure:

- the clamped share: the fraction of pixels with R = G = B within 2/255
- the mean over the region
- the low percentiles (p5, p10) and the minimum
- for colour, the share of pixels above the floor, and the ratio measured on those alone

and never the median.

Three times, all on the same strip (x1000-1200, y200-500 of the 1280x720 anchored capture):

1. **Facade fill, 31 Dec.** The fill was aimed at the shopfront strip and the strip's median did
   not move, so the change was killed as a miss. 69.5% of that strip is exactly neutral. The fill
   was landing where it was aimed; the median could not have moved. The kill band was the error,
   not the change.
2. **Film floor 0.080 to 0.050, 31 Dec.** Five predictions, five wrong, every one of them written
   as a median or a share on that strip: the median went 0.0627 to 0.0314 against a predicted rise,
   and the clamped share was predicted to fall under 10% and rose from 30.2% to 38.2%.
3. **Shade hue, 31 Dec.** A separation band of 0.30-0.37 was committed against the same strip.
   Measured 0.2787. The strip's hue response is diluted about 3.3:1 by pinned pixels, so the band
   could not be reached by any amount of the dial it named.
4. **Contact occlusion, 31 Dec.** The integrator reported that the picture "did not move at all"
   between radius 0.30 and 0.12, on the strength of the strip median (0.0667 both times) and the
   wall (identical to four decimals). Both sit on the floor. Measured on the 19% of the strip that
   is above it, mean luma went 0.1978 to 0.1897 - a 4.1% darkening - and another 2% of the strip
   was pushed under the floor. The pass was landing; the median could not see it.

## Never call a change absent on a median

The reporting form that follows from the four cases above:

- quote the above-floor subset with its size, and the pinned share beside it
- never write "did not move", "no effect" or "identical" when the region is pinned; write what the
  subset did and how much of the region could not respond
- a change that is real but confined to a fifth of a region is a finding about where the effect
  lands, not an absence

The four cases share one shape: a dial moved a small share of a region, the median sat in the share
that could not move, and the report called the change absent. Three of the four then had the change
re-instated on the record. A number that is silent about a real effect costs a run, an experiment
and a day of somebody's confidence in the instrument.

## 2. Compute the ceiling before committing a band

A band is a claim about what a mechanism can do. A band that cannot be reached from the start is
worse than no band, because the only way to keep using it is to start overriding your own kills.

Before writing the band:

1. How many pixels in the region can respond to this change at all?
2. What is the response per unit of the dial, in the region that should move and in the region that
   pays for it?
3. Solve for the dial that reaches the target, then price the cost at that dial.
4. If the cost breaks its own tolerance, the pair is inconsistent on paper. Fix the band before the
   run, not after the number lands.

Worked case, shade hue: the tint moved the shopfront strip B/R by +0.1371 and the sunlit wall by
+0.0368, so separation gains 0.1003 per unit of tint while the wall pays 0.0368. Reaching
separation 0.30 needs 1.21x the tint and puts the wall at +0.0446 against a committed tolerance of
+-0.01. No amount of that dial satisfies both. The pair should have been rejected before the frame.

## Re-basing a tolerance

A tolerance can be wrong, and saying so afterwards is allowed once, in writing, with the measured
datum attached and the reason it was written the way it was. It is not allowed silently, and not
twice for the same band.

Shade hue, 31 Dec: the wall tolerance was +-0.01 and the measured move was +0.0368. Re-based to
+-0.04 with 0.0368 as the datum, on the ground that the tolerance existed to catch a global cast
that fails to separate, and this change separated by 57% (0.1784 to 0.2787) with the wall's luma
dead flat (median 0.6185 to 0.6194). The blue on the sunlit wall is 7% and is not visible in the
frame. Recorded here rather than in a chat.

## 3. Check that the instrument measures the thing it names

A pass can return a full-looking buffer with healthy numbers while the quantity it claims to
measure is absent. Ambient occlusion that darkens by proximity rather than by occlusion is the
case that cost us 31 Dec: buffer mean 0.9669, 25.3% of the frame below 0.95, and no contact in it
anywhere.

The test that settled it was not the mean. It was a surface whose answer is known in advance. The
taxi stands alone in the open street, so nothing can occlude it: 39.3% of it came back darkened
(mean 0.9479), while the flat pale wall, which has no occluder within metres, was the cleanest
surface in the frame at 0.9980. A convex panel cannot occlude itself. The buffer also bottomed at
0.5686, never approaching the full-occlusion distance its own contact term sets at 0.04 m, so no
surface in the frame was within a few centimetres of another.

Pick the object in the frame whose right answer you already know, and check the instrument against
it before you trust a distribution over everything else.

Two more things that run taught:

- The reported minimum was 0.631; the buffer file bottoms at 0.5686 (byte 145). When a number and
  the file disagree, the file wins and the disagreement is worth reporting.
- The pass was applied, landed, and was still invisible: on the 19% of the shopfront strip above
  the film floor it moved luma by -4.1%, on the 81% pinned below the floor by -0.6%. Measure a
  change on the pixels that can respond before concluding it did nothing, and remember that a
  clamped region can swallow a working effect as easily as it swallows a broken one.
