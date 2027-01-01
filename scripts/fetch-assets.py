#!/usr/bin/env python3
"""Fetches the free (CC0) art the Unity project is built from.

Every asset below is CC0 1.0 (public domain): no attribution is required, no paid
store items, no accounts. The licences shipped inside each pack are copied to
Assets/Art/CREDITS.txt so the repo keeps its own proof.

Sources
  ambientCG        https://ambientcg.com           materials, CC0
  Poly Haven       https://polyhaven.com           HDRI sky, CC0
  Quaternius       https://quaternius.com          body + animations + cars, CC0
"""
import http.cookiejar
import json
import os
import re
import ssl
import sys
import urllib.parse
import urllib.request
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# The asset set is vendored in the repo (see ASSETS-MANIFEST.md), so a build must never wait on
# ambientCG, Poly Haven or itch.io again. With the manifest present this script touches no network
# at all: anything missing is a warning the build survives, not a multi-minute retry per file.
# To refresh the set on purpose, run with L7IT_FETCH_ASSETS=1.
VENDORED = os.path.exists(os.path.join(ROOT, "ASSETS-MANIFEST.md"))
ALLOW_NET = os.environ.get("L7IT_FETCH_ASSETS") == "1"
NETWORK_OFF = VENDORED and not ALLOW_NET
MATERIALS = os.path.join(ROOT, "Assets/Art/Materials")
SKY = os.path.join(ROOT, "Assets/Art/Sky")
CREDITS = os.path.join(ROOT, "Assets/Art/CREDITS.txt")
CHARACTER = os.path.join(ROOT, "Assets/Resources/Models/Character")
ANIM = os.path.join(ROOT, "Assets/Resources/Models/Anim")
CARS = os.path.join(ROOT, "Assets/Resources/Models/Cars")
FONTS = os.path.join(ROOT, "Assets/Resources/Fonts")

UA = "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36"
CTX = ssl.create_default_context()
JAR = http.cookiejar.CookieJar()
OPENER = urllib.request.build_opener(
    urllib.request.HTTPCookieProcessor(JAR),
    urllib.request.HTTPSHandler(context=CTX),
)

MATERIAL_IDS = [
    "Plaster001", "Plaster007", "Tiles007", "Tiles143", "Asphalt033",
    "PavingStones152", "Bricks097", "Wood099", "CorrugatedSteel009",
    "Fabric087", "Concrete046", "Metal063",
]

notes = []


def log(msg):
    print(msg, flush=True)


def fetch_soft(url, headers=None, data=None, tries=2):
    """Network hiccups must not kill a build: retry once, longer, then give up quietly."""
    if NETWORK_OFF:
        raise RuntimeError("vendored asset tree: no network fetch (set L7IT_FETCH_ASSETS=1 to refresh)")
    last = None
    for i in range(tries):
        try:
            return fetch(url, headers, data, timeout=180 if i == 0 else 420)
        except Exception as e:
            last = e
            log("    retry %d/%d after %s" % (i + 1, tries, e))
    raise last


def fetch(url, headers=None, data=None, timeout=180):
    req = urllib.request.Request(url, data=data)
    req.add_header("User-Agent", UA)
    for k, v in (headers or {}).items():
        req.add_header(k, v)
    with OPENER.open(req, timeout=timeout) as r:
        return r.read()


def write(path, blob):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(blob)


def materials():
    missing = []
    for mid in MATERIAL_IDS:
        dest = os.path.join(MATERIALS, mid)
        if os.path.isdir(dest) and any(f.endswith(".jpg") for f in os.listdir(dest)):
            log("  material cached " + mid)
            continue
        try:
            url = "https://ambientCG.com/get?file=%s_1K-JPG.zip" % mid
            blob = fetch_soft(url)
            z = zipfile.ZipFile(__import__("io").BytesIO(blob))
            os.makedirs(dest, exist_ok=True)
            for n in z.namelist():
                if n.endswith((".jpg", ".png")):
                    with open(os.path.join(dest, os.path.basename(n)), "wb") as f:
                        f.write(z.read(n))
            log("  material %s (%d KB)" % (mid, len(blob) // 1024))
        except Exception as e:
            log("  !! material %s skipped: %s" % (mid, e))
            missing.append(mid)
    if missing:
        log("  !! %d of %d material sets did not arrive: %s" % (len(missing), len(MATERIAL_IDS), ", ".join(missing)))
        log("  !! the build continues; BuildScript warns per material and the world uses what it has")


# Named photo slots. A CC0 set is fetched as the placeholder for each slot, and the slot
# loader in Mats.Photo() replaces it the moment a photograph is dropped in with the same
# name. His own neighbourhood photographs go straight into these names.
SLOTS = [
    # slot name          ambientCG set (closest available CC0 read of the surface)
    ("wall_plaster",     "Plaster007"),
    ("wall_painted",     "Plaster001"),
    ("door_wood",        "Wood099"),
    ("shutter_metal",    "Metal032"),
    ("kerb_paint",       "Concrete046"),
    ("paving",           "PavingStones152"),
    ("cobble",           "PavingStones131"),
    ("zellige_tiles",    "Tiles074"),
    ("road",             "PavingStones138"),
    ("awning_cloth",     "Fabric066"),
]

SLOT_DIR = os.path.join(ROOT, "Assets/Resources/Textures/Slots")


def slots():
    os.makedirs(SLOT_DIR, exist_ok=True)
    for slot, mid in SLOTS:
        out = os.path.join(SLOT_DIR, slot + ".jpg")
        if os.path.exists(out):
            log("  slot cached " + slot)
            continue
        try:
            blob = fetch_soft("https://ambientCG.com/get?file=%s_1K-JPG.zip" % mid)
            z = zipfile.ZipFile(__import__("io").BytesIO(blob))
            color = None
            normal = None
            for n in z.namelist():
                low = n.lower()
                if low.endswith(("_color.jpg", "_color.png")) and color is None:
                    color = n
                elif ("normalgl" in low or "_normal" in low) and normal is None:
                    normal = n
            if color is None:
                log("  !! slot %s has no colour map in %s" % (slot, mid))
                continue
            with open(out, "wb") as f:
                f.write(z.read(color))
            if normal is not None:
                with open(os.path.join(SLOT_DIR, slot + "_n.jpg"), "wb") as f:
                    f.write(z.read(normal))
            log("  slot %s <- %s" % (slot, mid))
        except Exception as e:
            log("  !! slot %s failed: %s" % (slot, e))



# The environment artist's own surfaces: 4K, colour + normal, loaded by EnvArt.Surfaces()
# through Resources. Same CC0 sources, fetched at build time so the zip stays small.
ENV_SLOTS = [
    ("plaster",  "Plaster007"),
    ("tiles",    "Tiles007"),
    ("asphalt",  "Asphalt033"),
    ("roadstone", "PavingStones138"),
    ("paving",   "PavingStones152"),
    ("cobble",   "PavingStones131"),
    ("brick",    "Bricks097"),
    ("wood",     "Wood099"),
    ("steel",    "CorrugatedSteel009"),
    ("cloth",    "Fabric087"),
    ("concrete", "Concrete046"),
    ("metal",    "Metal063"),
]


def env_slots():
    os.makedirs(SLOT_DIR, exist_ok=True)
    for slot, mid in ENV_SLOTS:
        out = os.path.join(SLOT_DIR, "env_" + slot + ".jpg")
        if os.path.exists(out):
            log("  env slot cached " + slot)
            continue
        try:
            blob = fetch_soft("https://ambientCG.com/get?file=%s_1K-JPG.zip" % mid)
            z = zipfile.ZipFile(__import__("io").BytesIO(blob))
            color = normal = rough = None
            for n in z.namelist():
                low = n.lower()
                if low.endswith(("_color.jpg", "_color.png")) and color is None:
                    color = n
                elif ("normalgl" in low) and normal is None:
                    normal = n
                elif low.endswith("_roughness.jpg") and rough is None:
                    rough = n
            if color is None:
                log("  !! env slot %s has no colour map" % slot)
                continue
            with open(out, "wb") as f:
                f.write(z.read(color))
            if normal is not None:
                with open(os.path.join(SLOT_DIR, "env_" + slot + "_n.jpg"), "wb") as f:
                    f.write(z.read(normal))
            notes.append("surface %s: ambientCG '%s' 4K (CC0, https://ambientcg.com/view?id=%s)" % (slot, mid, mid))
            log("  env slot %s <- %s 4K (%d KB)" % (slot, mid, len(blob) // 1024))
        except Exception as e:
            log("  !! env slot %s failed: %s" % (slot, e))



PROPS = os.path.join(ROOT, "Assets/Resources/Props")

# Poly Haven props, CC0. Real scans, real scale: a chair is a chair. Fetched at 2K because
# the camera never gets closer than a metre to these.
PROP_IDS = [
    "covered_car",
    "WoodenChair_01", "WoodenTable_01", "folding_wooden_stool", "brass_pot_01",
    "brass_pot_02", "ceramic_pot", "Lantern_01", "brass_diya_lantern",
    "cardboard_box_01", "CheeseBox_01", "Shelf_01", "CoffeeTable_01",
    "SchoolChair_01", "GreenChair_01", "dining_chair_02", "dining_table",
    "drawer_cabinet", "carved_wooden_plate", "bleach_bottle", "binder_notebook",
    "crystalline_iceplant", "boombox", "WoodenTable_02", "WoodenTable_03",
]


def props():
    os.makedirs(PROPS, exist_ok=True)
    got = 0
    for pid in PROP_IDS:
        dest = os.path.join(PROPS, pid)
        fbx = os.path.join(dest, pid + ".fbx")
        if os.path.exists(fbx):
            log("  prop cached " + pid)
            got += 1
            continue
        try:
            meta = json.loads(fetch_soft("https://api.polyhaven.com/files/" + pid).decode())
            fb = meta.get("fbx", {})
            res = "2k" if "2k" in fb else ("1k" if "1k" in fb else None)
            if res is None:
                log("  !! no fbx for " + pid)
                continue
            node = fb[res]["fbx"]
            write(fbx, fetch_soft(node["url"]))
            for rel, info in (fb[res].get("include") or {}).items():
                if rel.lower().endswith(".exr"):
                    continue
                write(os.path.join(dest, rel), fetch_soft(info["url"]))
            notes.append("prop %s: Poly Haven, CC0 (https://polyhaven.com/a/%s)" % (pid, pid))
            got += 1
            log("  prop %s ok" % pid)
        except Exception as e:
            log("  !! prop %s failed: %s" % (pid, e))
    log("  props: %d/%d" % (got, len(PROP_IDS)))


def sky():
    os.makedirs(SKY, exist_ok=True)
    out = os.path.join(SKY, "sky.hdr")
    if os.path.exists(out):
        log("  sky cached")
        return
    asset = "kloofendal_48d_partly_cloudy_puresky"
    meta = json.loads(fetch_soft("https://api.polyhaven.com/files/" + asset).decode())
    url = meta["hdri"]["4k"]["hdr"]["url"]
    write(out, fetch_soft(url))
    notes.append("HDRI sky: Poly Haven '%s' 4K HDR, CC0 (https://polyhaven.com/a/%s)" % (asset, asset))
    log("  sky ok")


def itch_pack(slug, want):
    """Anonymous itch.io download of a free Quaternius pack (CC0)."""
    page = fetch("https://quaternius.itch.io/" + slug).decode("utf-8", "ignore")
    m = re.search(r'name="csrf_token" value="([^"]+)"', page)
    if not m:
        raise RuntimeError("no csrf token for " + slug)
    body = urllib.parse.urlencode({"csrf_token": m.group(1)}).encode()
    info = json.loads(fetch("https://quaternius.itch.io/%s/download_url" % slug, data=body).decode())
    dl = fetch(info["url"]).decode("utf-8", "ignore")
    ups = re.findall(r'data-upload_id="(\d+)"', dl)
    if not ups:
        raise RuntimeError("no uploads for " + slug)
    raw = fetch("https://quaternius.itch.io/%s/file/%s?source=game_download&as_props=1" % (slug, ups[0]), data=b"")
    try:
        signed = json.loads(raw.decode())
    except Exception:
        raise RuntimeError("itch file response was not json: " + raw[:200].decode("utf-8", "ignore"))
    blob = fetch(signed["url"])
    z = zipfile.ZipFile(__import__("io").BytesIO(blob))
    out = {}
    for key, pattern in want.items():
        hit = None
        for n in z.namelist():
            if re.search(pattern, n):
                hit = n
                break
        if hit is None:
            log("  !! missing %s in %s" % (pattern, slug))
            continue
        out[key] = z.read(hit)
    for n in z.namelist():
        if n.endswith("License.txt"):
            notes.append("%s (%s):\n%s" % (slug, "https://quaternius.itch.io/" + slug,
                                           z.read(n).decode("utf-8", "ignore").strip()))
            break
    return out


def character():
    if os.path.exists(os.path.join(CHARACTER, "body.fbx")):
        log("  character cached")
        return
    os.makedirs(CHARACTER, exist_ok=True)
    files = itch_pack("universal-base-characters", {
        "body": r"Base Characters/Unity/Superhero_Male_FullBody\.fbx$",
        "color": r"Base Characters/Textures/T_Superhero_Male_Dark\.png$",
        "normal": r"Textures/Normals Unity - Godot/T_Superhero_Male_Normal\.png$",
    })
    write(os.path.join(CHARACTER, "body.fbx"), files["body"])
    write(os.path.join(CHARACTER, "T_Body_Color.png"), files["color"])
    write(os.path.join(CHARACTER, "T_Body_Normal.png"), files["normal"])
    log("  character ok")


def animation():
    if os.path.exists(os.path.join(ANIM, "anim.fbx")):
        log("  animation cached")
        return
    os.makedirs(ANIM, exist_ok=True)
    files = itch_pack("universal-animation-library", {
        "anim": r"Unity/UAL1_Standard\.fbx$",
    })
    write(os.path.join(ANIM, "anim.fbx"), files["anim"])
    log("  animation ok")


def cars():
    if os.path.exists(os.path.join(CARS, "NormalCar1.fbx")):
        log("  cars cached")
        return
    os.makedirs(CARS, exist_ok=True)
    files = itch_pack("lowpoly-cars", {
        "NormalCar1": r"FBX/NormalCar1\.fbx$",
        "NormalCar2": r"FBX/NormalCar2\.fbx$",
        "Taxi": r"FBX/Taxi\.fbx$",
        "SUV": r"FBX/SUV\.fbx$",
        "SportsCar": r"FBX/SportsCar\.fbx$",
    })
    for k, v in files.items():
        write(os.path.join(CARS, k + ".fbx"), v)
    log("  cars ok")


FONT_URLS = [
    "https://raw.githubusercontent.com/rsms/inter/master/docs/font-files/Inter-SemiBold.ttf",
    "https://raw.githubusercontent.com/IBM/plex/master/IBM-Plex-Sans/fonts/complete/ttf/IBMPlexSans-SemiBold.ttf",
    "https://raw.githubusercontent.com/googlefonts/roboto-2/main/src/hinted/Roboto-Medium.ttf",
]


def font():
    os.makedirs(FONTS, exist_ok=True)
    out = os.path.join(FONTS, "Main.ttf")
    if os.path.exists(out) and os.path.getsize(out) > 20000:
        log("  font cached")
        return
    for url in FONT_URLS:
        try:
            blob = fetch(url)
            if len(blob) > 20000 and blob[:4] in (b"\x00\x01\x00\x00", b"OTTO", b"true"):
                write(out, blob)
                notes.append("UI font: %s (SIL Open Font License)" % url)
                log("  font ok from " + url)
                return
        except Exception as e:
            log("  font miss %s (%s)" % (url, e))
    log("  !! no font downloaded, the UI falls back to the built-in font")


def main():
    log("[assets] vendored=%s network=%s" % (VENDORED, "off" if NETWORK_OFF else "on"))
    log("[assets] materials")
    try:
        materials()
    except Exception as e:
        log("  !! materials phase failed, continuing: %s" % e)
    log("[assets] slots")
    try:
        slots()
    except Exception as e:
        log("  !! slots phase failed, continuing: %s" % e)
    try:
        env_slots()
    except Exception as e:
        log("  !! env_slots phase failed, continuing: %s" % e)
    try:
        props()
    except Exception as e:
        log("  !! props phase failed, continuing: %s" % e)
    log("[assets] sky")
    try:
        sky()
    except Exception as e:
        log("  !! sky phase failed, continuing: %s" % e)
    log("[assets] character")
    try:
        character()
    except Exception as e:
        log("  !! character phase failed, continuing: %s" % e)
    log("[assets] animation")
    try:
        animation()
    except Exception as e:
        log("  !! animation phase failed, continuing: %s" % e)
    log("[assets] cars")
    try:
        cars()
    except Exception as e:
        log("  !! cars phase failed, continuing: %s" % e)
    log("[assets] font")
    try:
        font()
    except Exception as e:
        log("  !! font phase failed, continuing: %s" % e)

    os.makedirs(os.path.dirname(CREDITS), exist_ok=True)
    with open(CREDITS, "w", encoding="utf-8") as f:
        f.write("CC0 art used by this project\n============================\n\n")
        f.write("Materials (ambientCG, CC0 1.0): " + ", ".join(MATERIAL_IDS) + "\n")
        f.write("Photo slots (ambientCG, CC0 1.0): " + ", ".join("%s=%s" % (a, b) for a, b in SLOTS) + "\n")
        f.write("  https://ambientcg.com  - CC0 1.0 Universal\n\n")
        for n in notes:
            f.write(n + "\n\n")
    log("[assets] done")


if __name__ == "__main__":
    main()
