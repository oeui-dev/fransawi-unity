# Art2D credits - three missing slots

The EnvArt surface pass reports "2 had no slot file" of 136 materials. SpecFor can ask for
twelve slots; these are the three that had no file anywhere on the branch: brick, metal,
woodh. Two of the three are in the scene, which is the two.

## ambientCG - CC0 1.0, no attribution required

| file | asset | licence |
|---|---|---|
| `Art2D/Surfaces/film_brick.jpg` | Bricks097 | CC0 1.0 |
| `Art2D/Surfaces/film_metal.jpg` | Metal063 | CC0 1.0 |
| `Art2D/Surfaces/film_woodh.jpg` | derived from the project's own `film_wood.jpg`, turned 90 degrees | CC0 1.0 |

https://ambientcg.com/view?id=Bricks097 , https://ambientcg.com/view?id=Metal063
https://ambientcg.com/license

`film_woodh` exists because the code asks for it: "crates, table tops and benches want planks
running the other way: a second slot rather than a rotation, because a rotated plank has the
grain across the board". It is `film_wood` rotated, which is exactly that.

No normal maps are shipped with these three: the pass tolerates a missing `env_<slot>_n` and
falls back to no bump, which is what those surfaces have today. Say the word and I will cut
them at 1024.

Each albedo had its lighting flattened and film-weight grain put back, the same treatment as
the ground set.
