#!/usr/bin/env python3
"""Write ASSETS-MANIFEST.md: every vendored CC0 asset with its source, licence and sha256.

Run from the repo root after the asset set has been vendored:
    python3 scripts/make-assets-manifest.py
"""
import hashlib
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "ASSETS-MANIFEST.md")

MATERIAL_IDS = [
    "Plaster001", "Plaster007", "Tiles007", "Tiles143", "Asphalt033",
    "PavingStones152", "Bricks097", "Wood099", "CorrugatedSteel009",
    "Fabric087", "Concrete046", "Metal063",
]
SLOTS = [
    ("wall_plaster", "Plaster007"), ("wall_painted", "Plaster001"),
    ("door_wood", "Wood099"), ("shutter_metal", "Metal032"),
    ("kerb_paint", "Concrete046"), ("paving", "PavingStones152"),
    ("cobble", "PavingStones131"), ("zellige_tiles", "Tiles074"),
    ("road", "PavingStones138"), ("awning_cloth", "Fabric066"),
]
ENV_SLOTS = [
    ("plaster", "Plaster007"), ("tiles", "Tiles007"), ("asphalt", "Asphalt033"),
    ("roadstone", "PavingStones138"), ("paving", "PavingStones152"),
    ("cobble", "PavingStones131"), ("brick", "Bricks097"), ("wood", "Wood099"),
    ("steel", "CorrugatedSteel009"), ("cloth", "Fabric087"),
    ("concrete", "Concrete046"), ("metal", "Metal063"),
]
SKY_ASSET = "kloofendal_48d_partly_cloudy_puresky"

ACG = "https://ambientcg.com/get?file=%s_1K-JPG.zip"
ACG_LIC = "CC0 1.0 Universal (ambientCG)"


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def walk(d):
    for base, _dirs, files in os.walk(os.path.join(ROOT, d)):
        for n in sorted(files):
            p = os.path.join(base, n)
            yield os.path.relpath(p, ROOT).replace(os.sep, "/"), p


rows = []

# materials
for rel, p in walk("Assets/Art/Materials"):
    mid = rel.split("/")[3]
    rows.append((rel, ACG % mid, ACG_LIC, sha256(p), os.path.getsize(p)))

# slots: colour, normal and roughness maps all come out of the same CC0 set zip
slot_src = {}
for slot, mid in SLOTS:
    slot_src[slot] = mid
for slot, mid in ENV_SLOTS:
    slot_src["env_" + slot] = mid
for rel, p in walk("Assets/Resources/Textures/Slots"):
    base = os.path.basename(rel)
    stem = base.rsplit(".", 1)[0]
    for suffix in ("_n", "_r"):
        if stem.endswith(suffix):
            stem = stem[: -len(suffix)]
    mid = slot_src.get(stem)
    if mid is None:
        rows.append((rel, "in repo before vendoring", "see Assets/Art/CREDITS.txt", sha256(p), os.path.getsize(p)))
    else:
        rows.append((rel, ACG % mid, ACG_LIC, sha256(p), os.path.getsize(p)))

# sky
for rel, p in walk("Assets/Art/Sky"):
    rows.append((rel, "https://polyhaven.com/a/" + SKY_ASSET, "CC0 (Poly Haven)", sha256(p), os.path.getsize(p)))

# props
for rel, p in walk("Assets/Resources/Props"):
    pid = rel.split("/")[3]
    rows.append((rel, "https://polyhaven.com/a/" + pid, "CC0 (Poly Haven)", sha256(p), os.path.getsize(p)))

rows.sort()
total = sum(r[4] for r in rows)
lines = [
    "# Vendored CC0 assets",
    "",
    "Every file below is committed so the build never reaches the network for art.",
    "Source, licence and sha256 are recorded per file. All licences are CC0: attribution",
    "is not required, this manifest is kept so the provenance is never a mystery.",
    "",
    "- ambientCG surface sets: CC0 1.0 Universal, https://ambientcg.com (fetch URL is the 1K-JPG zip)",
    "- Poly Haven HDRI sky and props: CC0, https://polyhaven.com",
    "- Quaternius character, animation and car packs: CC0 (see Assets/Art/CREDITS.txt)",
    "",
    "Fetched by `scripts/fetch-assets.py`, which now short-circuits on a vendored tree.",
    "Regenerate this manifest with `python3 scripts/make-assets-manifest.py`.",
    "",
    "Total: %d files, %d bytes (%.1f MB)" % (len(rows), total, total / 1048576.0),
    "",
    "| file | bytes | sha256 | source | licence |",
    "| --- | ---: | --- | --- | --- |",
]
for rel, src, lic, h, size in rows:
    lines.append("| `%s` | %d | `%s` | %s | %s |" % (rel, size, h, src, lic))
lines.append("")
with open(OUT, "w", encoding="utf-8") as f:
    f.write("\n".join(lines))
print("wrote %s: %d files, %d bytes" % (OUT, len(rows), total))
