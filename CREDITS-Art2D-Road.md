# Art2D credits - the road slot's own name

`EnvArt.SlotTexture(slot)` looks for `Art2D/Surfaces/film_<slot>` and the road's slot is named
**road**, not asphalt. So the asphalt I cut was sitting on the branch as `film_asphalt` where
nothing asks for it, and the road kept the build's 1024 `env_asphalt` placeholder.

- `Art2D/Surfaces/film_road.jpg` - the same 2048 asphalt, renamed to the slot's own name.
- `Textures/Slots/env_road_n.png` - its normal map, renamed to match (`env_<slot>_n`).

Both are ambientCG Asphalt031, CC0 1.0, https://ambientcg.com/view?id=Asphalt031
The original `film_asphalt.jpg` and `env_asphalt_n.png` are left in place and untouched.
