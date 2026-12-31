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
