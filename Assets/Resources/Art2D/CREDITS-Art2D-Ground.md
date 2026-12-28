# Art2D credits - ground surfaces

Eight files: four albedo maps at 2048 and four normal maps at 1024.

## Sourcing, stated plainly

**None of these four surfaces is cut from the film.** The three film frames in hand
(`acc_5.0`, `acc_2.0`, `fes-ete-55 s0300`) are eye-level shots of an alley: walls, a crowd,
faces, and a burned-in subtitle band. There is no ground in frame - no road, no pavement,
no cobbles - so there is nothing to cut. The one film ground crop that exists,
`paving_stone_derb` (Fes 55, `sf_fes_500`, +2 s, 700x240), mirror-tiles into a
kaleidoscope and is not used here either.

These are real CC0 materials from ambientCG, which is what texture pack 02 designates for
"the surfaces the films never hold still for". Attribution is not required; it is given
anyway.

## ambientCG - CC0 1.0

| file | ambientCG asset | licence |
|---|---|---|
| `Art2D/Surfaces/film_asphalt.jpg` | Asphalt031 | CC0 1.0 |
| `Art2D/Surfaces/film_paving.jpg` | PavingStones128 | CC0 1.0 |
| `Art2D/Surfaces/film_cobble.jpg` | PavingStones046 | CC0 1.0 |
| `Art2D/Surfaces/film_concrete.jpg` | Concrete016 | CC0 1.0 |
| `Textures/Slots/env_paving_n.png` | PavingStones128 normal | CC0 1.0 |
| `Textures/Slots/env_cobble_n.png` | PavingStones046 normal (GL) | CC0 1.0 |
| `Textures/Slots/env_concrete_n.png` | Concrete016 normal (GL) | CC0 1.0 |
| `Textures/Slots/env_asphalt_n.png` | derived from the graded Asphalt031 albedo | CC0 1.0 |

Asset pages: https://ambientcg.com/view?id=Asphalt031 ,
https://ambientcg.com/view?id=PavingStones128 ,
https://ambientcg.com/view?id=PavingStones046 ,
https://ambientcg.com/view?id=Concrete016
Licence: https://ambientcg.com/license

## What was done to them

Each albedo had its shot's low-frequency lighting flattened, was graded toward the quarter's
dust, and had film-weight grain put back. The asphalt also carries a wrapping crack network
and darker tar repairs; the concrete carries fine cracks and dust blotches and had its slab
joints blurred out so it reads plain; the cobble was warmed off its blue cast toward ochre.
The normal maps are the materials' own, reduced to 1024.
