# Art2D credits - surface pass (part 59)

Every file below ships inside `Assets/Resources/Art2D/`. The licence line is what the
file carries, not what the pack it came from carried: a crop of a CC BY-SA photograph is
a derivative and stays CC BY-SA. The game itself does not become BY-SA.

## CC BY-SA - attribution required, derivative stays BY-SA

| file | source | author | licence |
|---|---|---|---|
| `Signs/sign_boucherie.jpg` | "Zgh aznzi n uksum d" (butcher sign) - Wikimedia Commons | Lucyin | CC BY-SA 3.0 |
| `Signs/sign_boulangerie.jpg` | "Amz-galzu aghrum" (bakery sign) - Wikimedia Commons | Lucyin | CC BY-SA 3.0 |
| `Signs/sign_pharmacie.jpg` | "Pharmacy Bismi Lah at Tata Morocco" - Wikimedia Commons | Bernhard Holub | CC BY-SA 4.0 |
| `Signs/sign_painted_latin.jpg` | "Beautifully Old" - Wikimedia Commons | Ishaan.jain.id | CC BY-SA 4.0 |
| `Doors/door_teal_painted.jpg` | "Beautifully Old" - Wikimedia Commons | Ishaan.jain.id | CC BY-SA 4.0 |

Commons file pages:
- https://commons.wikimedia.org/wiki/File:Zgh_%E2%B4%B0%E2%B5%A3%E2%B5%8F%E2%B5%A3%E2%B5%89_%E2%B5%8F_%E2%B5%93%E2%B4%BD%E2%B5%99%E2%B5%93%E2%B5%8E_%E2%B4%B7.jpg
- https://commons.wikimedia.org/wiki/File:Amz-%E2%B4%B3%E2%B4%B0%E2%B5%8D%E2%B5%A3%E2%B5%93_%E2%B4%B0%E2%B5%96%E2%B5%94%E2%B5%93%E2%B5%8E.JPG
- https://commons.wikimedia.org/wiki/File:Pharmacy_Bismi_Lah_at_Tata_Morocco.jpg
- https://commons.wikimedia.org/wiki/File:Beautifully_Old.jpg

## CC0 - no attribution required, credited anyway

| file | source |
|---|---|
| `Shutters/metal_shutter_green_color.jpg`, `metal_shutter_green_normal.jpg` | ambientCG CorrugatedSteel006A (https://ambientcg.com/view?id=CorrugatedSteel006A) |
| `Shutters/metal_shutter_bare_color.jpg`, `metal_shutter_bare_normal.jpg` | ambientCG CorrugatedSteel005 (https://ambientcg.com/view?id=CorrugatedSteel005) |
| `Ground/derb_floor.jpg` | ambientCG Ground109 (https://ambientcg.com/view?id=Ground109) as the base; stone colour and grain from the owner's own film frame `paving_stone_derb` (Fes 55), which is not redistributed here |

ambientCG licence: https://ambientcg.com/license

## Original work - no third-party rights

| file | what it is |
|---|---|
| `Walls/wear_plaster_lime.png` | procedural lime-plaster wear, generated for this project |
| `Walls/wear_plaster_patchy.png` | procedural patchy plaster wear, generated for this project |
| `Walls/wear_earth_red.png` | procedural red-earth wall wear, generated for this project |

The three wear maps are greyscale and carry no colour of their own: they are meant to be
multiplied or lerped over a palette colour, not used as albedo.

Not in this part: the paint-peel decal. It needs multiply blending or a tint uniform from the
wall colour before it can ship, because the decal shader is alpha-blend and an absolute colour
reads as a pale stain on a dark wall.
