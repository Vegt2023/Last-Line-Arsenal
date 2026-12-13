"""
Builds Arsenal's item icons in the game's style: a pure white silhouette on transparency,
cropped tight, long side about 240 px (like the vanilla icons).

  python tools/make_icons.py [--preview]

Inputs
  art/icons_src/*.png      white-on-black silhouettes (e.g. from an image generator), see SOURCES
  the game's own icons     read from Infection Free Zone_Data/resources.assets (needs UnityPy),
                           for the suppressed vanilla guns, see SUPPRESSED

Output
  assets/icons/<Key>.png   deployed to BepInEx/plugins/Arsenal/icons/ by the build
  assets/icons/banner/<Key>.png
                           a copy for the squad banner and map pointer, where the icon is ~40 px: cut out of
                           the full-size art without the stock (so the gun shows bigger), fine inner lines
                           filled in and thin parts thickened, like the game's solid icons
  art/icons_preview.png    all icons on the game's green tile (with --preview)

Needs: pip install pillow numpy scipy UnityPy
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "art", "icons_src")
OUT = os.path.join(ROOT, "assets", "icons")
GAME_DATA = r"C:\Program Files (x86)\Steam\steamapps\common\Infection Free Zone\Infection Free Zone_Data"
LONG_SIDE = 240  # vanilla icons are 190-250 px on the long side

# Thin parts vanish at in-game icon size: thicken these (pixels, at the source's resolution).
BOLDER = {"Pike": 15, "GunHalberd": 7, "CompoundBow": 11}

# Turn these (degrees, counter-clockwise) to sit diagonally like the vanilla items.
ROTATE = {"Suppressor": 35, "SuppressedPistol": 15, "SuppressedCQBPistol": 15,
          "Rifle20mm": 38, "MarksmanRifle20mm": 38,  # the 20 mm art is drawn level
          "Usas12": 33, "CqbUsas12": 33,  # the USAS-12 art is drawn level
          "HeavyMG": 35}  # drawn level; sits diagonally like the game's other gun icons
# Drawn icons are drawn level; generated sources already come diagonal.
ROTATE_DRAWN = {"AntiMaterielRifle": 38, "AntiMaterielCarbine": 38}

# Banner copies (pixels at 2x the icon): close = inner lines up to this thick are filled,
# hole = enclosed gaps smaller than this area are filled, grow = outline thickened by this much.
BANNER_DEFAULT = dict(close=3, hole=250, grow=2)
BANNER = {"Minigun": dict(close=2, hole=100, grow=2)}  # keep the barrel bundle apart
# The banner cut-out drops this share of the art's width on the left (the stock) and of its height at the bottom.
BANNER_CROP = (0.2, 0.07)
# Handguns and the bow have their grip on the left: shown whole.
NO_CROP = {"CQBPistol", "SuppressedCQBPistol", "SuppressedPistol", "SnubRevolver", "MagnumRevolver",
           "MarksmanRevolver", "CompoundBow"}
# Gear and kits never show on the banner.
NO_BANNER = {"EodExoskeleton", "EodSuit", "GhillieSuit", "HazmatSuit", "HeavyGunnerArmor", "MedicVest",
             "OperatorArmor", "PoweredExoskeleton", "ReconGhillie", "SniperSmock", "RepairKit",
             "Bayonet", "Bipod", "RedDot", "Scope", "Suppressor", "TacticalGrip",
             "SentryGun", "GauSentry",  # tower-only: never carried
             "Electronics"}

# Arsenal key -> source silhouette in art/icons_src
SOURCES = {
    "FireAxe": "axe.png",
    "Sledgehammer": "hammer.png",
    "RiotBaton": "tonfa.png",
    "Pike": "spear.png",
    "GunHalberd": "gun-halberd.png",
    "OperatorRifle": "operator_rifle.jpg",                # barebones AR-15
    "SuppressedMarksmanOperatorRifle": "ar-15.jpg",       # scope and suppressor
    "Suppressor": "silencer.png",
    "Smg": "smg.jpg",
    "Pistol": "pistol.jpg",                               # the game's pistol research (ResearchRegistry.WeaponResearchArt)
    "SuppressedSmg": "supressed_smg.jpg",
    "SuppressedShotgun": "suppressed_shotgun.jpg",
    "SuppressedAssaultRifle": "suppressed_assault_rifle.jpg",
    "SuppressedSniperRifle": "suppressed_scoped_bolt_rifle.jpg",
    "Minigun": "minigun.jpg",
    # "HeavyMG" replaces the game's own heavy MG icon (eq_hcal).
    "HeavyMG": "hmg.jpg",
    "MarksmanHeavyMG": "hmg_scoped_bipod.jpg",
    "SentryGun": "sentry_hmg.jpg",
    "GauSentry": "sentry_gau8.jpg",
    "AntiMaterielRifle": "anti_materiel_rifle.jpg",
    "AntiMaterielCarbine": "anti_materiel_carbine.jpg",
    "SuppressedOperatorRifle": "suppressed_operator_rifle.jpg",
    # The bolt-action family. "SniperRifle" replaces the game's own sniper rifle icon (the Bolt Rifle with a scope).
    "BoltRifle": "bolt_rifle.jpg",
    "SuppressedBoltRifle": "suppressed_bolt_rifle.jpg",
    "SniperRifle": "scoped_bolt_rifle.jpg",
    "CQBBoltRifle": "cqb_bolt_rifle.jpg",
    "SuppressedCQBBoltRifle": "suppressed_cqb_bolt_rifle.jpg",
    # Weapon kit builds: CQB = red dot + foregrip (+ bayonet), Marksman = scope + bipod.
    "Rifle20mm": "20mm_rifle_horizontal.jpg",
    "MarksmanRifle20mm": "scoped_20mm_horizontal.jpg",
    "Rpg": "rpg.jpg",
    "Law": "law.jpg",
    "GrenadeLauncher": "grenade_launcher.jpg",
    "RevolverGrenadeLauncher": "revolver_grenade_launcher.jpg",
    "SnubRevolver": "snub_revolver.jpg",
    "MagnumRevolver": "colt_python.jpg",
    "MarksmanRevolver": "marksman_colt.jpg",
    "CQBPistol": "cqb_pistol.jpg",
    "CQBSmg": "cqb_smg.jpg",
    "SuppressedCQBSmg": "suppressed_cqb_smg.jpg",
    "CQBShotgun": "cqb_shotgun.jpg",
    "SuppressedCQBShotgun": "suppressed_cqb_shotgun.jpg",
    "CQBAssaultRifle": "cqb_assault_rifle.jpg",
    "SuppressedCQBAssaultRifle": "suppressed_cqb_assault_rifle.jpg",
    "CQBOperatorRifle": "cqb_operator_rifle.jpg",
    "SuppressedCQBOperatorRifle": "suppressed_cqb_operator_rifle.jpg",
    "MarksmanShotgun": "marksman_shotgun.jpg",
    "SuppressedMarksmanShotgun": "suppressed_marksman_shotgun.jpg",
    "MarksmanAssaultRifle": "marksman_assault_rifle.jpg",
    "SuppressedMarksmanAssaultRifle": "suppressed_marksman_assault_rifle.jpg",
    "MarksmanSniperRifle": "marksman_bolt_rifle.jpg",
    "SuppressedMarksmanSniperRifle": "suppressed_marksman_bolt_rifle.jpg",
    "MarksmanOperatorRifle": "marksman_operator_rifle.jpg",
    # Until a source exists, the game shows the template item's icon.
    "Electronics": "electronics.jpg",                     # user-supplied art
    "BullpupRifle": "bullpup.jpg",                        # red dot + tactical grip
    "SuppressedBullpupRifle": "suppressed_bullpup.jpg",
    "MarksmanBullpupRifle": "marksman_bullpup.jpg",       # LPVO + bipod grip
    "SuppressedMarksmanBullpupRifle": "suppressed_marksman_bullpup.jpg",
    "Usas12": "usas12.jpg",
    "CqbUsas12": "cqb_usas12.jpg",
    "OperatorArmor": "operator_armor.png",
    "GhillieSuit": "ghillie_suit.png",
    "ReconGhillie": "recon_ghillie.png",
    "MedicVest": "medic_vest.png",
    "HazmatSuit": "hazmat_suit.png",
    "EodSuit": "eod_suit.png",
    "SniperSmock": "sniper_gear.png",
    "HeavyGunnerArmor": "heavy_gunner.png",
    "PoweredExoskeleton": "exoskeleton.png",
    "EodExoskeleton": "exo_eod.png",
    "RecoillessRifle90mm": "90mm_rifle.jpg",
    "CompoundBow": "compound_bow.png",
    "Scope": "scope.jpg",
    "Bipod": "bipod.jpg",
    "TacticalGrip": "grip_laser.jpg",
    "RedDot": "red_dot.jpg",
    "Bayonet": "bayonet.jpg",
    "RepairKit": "armour_repair_kit.png",
}

# Arsenal key -> icon drawn here from shapes (when no generated source exists), see draw_anti_materiel.
DRAWN = {
    "AntiMaterielRifle": lambda: draw_anti_materiel(long_barrel=True),
    "AntiMaterielCarbine": lambda: draw_anti_materiel(long_barrel=False),
}

# Arsenal key -> vanilla sprite (sprite=) or generated source (source=, fitted to SOURCE_SIZE px first)
# + suppressor placement, in that image's pixels:
# muzzle = centre of the barrel's end, angle = barrel direction (degrees, up-right positive),
# thickness/length of the suppressor tube.
SOURCE_SIZE = 400
SUPPRESSED = {
    # The image generator keeps leaving the suppressor off pistols, so it's added here.
    "SuppressedPistol": dict(source="pistol.jpg", muzzle=(386, 40), angle=15.7, thickness=54, length=230,
                             collar=10, rings=(0.2, 0.86)),
    "SuppressedCQBPistol": dict(source="cqb_pistol.jpg", muzzle=(382, 46), angle=12.3, thickness=54, length=230,
                                collar=10, rings=(0.2, 0.86)),
    "SuppressedShotgun": dict(sprite="eq_shotgun", muzzle=(242, 9), angle=37.0, thickness=26, length=85),
    "SuppressedAssaultRifle": dict(sprite="eq_assalut_riffle", muzzle=(227, 22), angle=38.6, thickness=24, length=80),
}


def silhouette_from_black(path):
    """White-on-black image -> white RGBA with alpha from brightness (keeps antialiasing)."""
    grey = np.asarray(Image.open(path).convert("L"), dtype=np.float32)
    alpha = np.clip((grey - 40.0) / (215.0 - 40.0), 0.0, 1.0)
    return to_white_rgba(alpha)


def to_white_rgba(alpha):
    h, w = alpha.shape
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = np.round(alpha * 255).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def trim(img, threshold=8):
    a = np.asarray(img)[..., 3]
    ys, xs = np.nonzero(a > threshold)
    return img.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))


def fit(img, long_side=LONG_SIDE):
    img = trim(img)
    scale = long_side / max(img.size)
    size = (max(1, round(img.width * scale)), max(1, round(img.height * scale)))
    return img.resize(size, Image.LANCZOS)


def rotate_smooth(img, degrees, ss=4):
    """Rotates at 4x size, then scales back, so edges stay clean."""
    big = img.resize((img.width * ss, img.height * ss), Image.LANCZOS)
    big = big.rotate(degrees, resample=Image.BICUBIC, expand=True)
    return big.resize((max(1, big.width // ss), max(1, big.height // ss)), Image.LANCZOS)


def vanilla_sprites(names):
    if not names:
        return {}
    import UnityPy

    env = UnityPy.load(os.path.join(GAME_DATA, "resources.assets"))
    found = {}
    for obj in env.objects:
        if obj.type.name != "Sprite":
            continue
        sprite = obj.read()
        if sprite.m_Name in names and sprite.m_Name not in found:
            found[sprite.m_Name] = sprite.image.convert("RGBA")
    missing = set(names) - set(found)
    if missing:
        sys.exit(f"Vanilla sprites not found: {', '.join(sorted(missing))}")
    return found


def add_suppressor(gun, muzzle, angle, thickness, length, collar=0, rings=None, ss=4):
    """Draws a suppressor tube from the muzzle along the barrel, in the flat vanilla style:
    a rounded tube with thin cut lines (by default one near the gun end, where it screws on).
    collar: length of a narrower neck between the muzzle and the tube.
    rings: positions of the cut lines along the tube, as fractions of its length."""
    pad = length + thickness
    w, h = gun.width + 2 * pad, gun.height + 2 * pad
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.alpha_composite(gun, (pad, pad))

    # Draw supersampled, as a mask, then merge.
    mask = Image.new("L", (w * ss, h * ss), 0)
    draw = ImageDraw.Draw(mask)
    rad = math.radians(angle)
    d = (math.cos(rad), -math.sin(rad))      # along the barrel (screen y points down)
    n = (-d[1], d[0])                        # across the barrel
    mx, my = muzzle[0] + pad, muzzle[1] + pad
    back = 3                                 # overlap into the muzzle so there's no seam
    half = thickness / 2

    def quad(start, end, half_width):
        pts = []
        for s, t in ((start, -half_width), (end, -half_width), (end, half_width), (start, half_width)):
            pts.append(((mx + d[0] * s + n[0] * t) * ss, (my + d[1] * s + n[1] * t) * ss))
        return pts

    # A tube with rounded corners at the front end.
    r = half * 0.45
    if collar > 0:
        draw.polygon(quad(-back, collar + 1, half * 0.62), fill=255)
    draw.polygon(quad(max(-back, collar), length - r, half), fill=255)
    draw.polygon(quad(length - r, length, half - r), fill=255)
    for side in (-1, 1):
        cx = mx + d[0] * (length - r) + n[0] * side * (half - r)
        cy = my + d[1] * (length - r) + n[1] * side * (half - r)
        draw.ellipse(((cx - r) * ss, (cy - r) * ss, (cx + r) * ss, (cy + r) * ss), fill=255)
    tube_length = length - collar
    if rings is None:
        cuts = [thickness * 0.55]  # one line near the gun end, measured from the muzzle
    else:
        cuts = [collar + tube_length * f for f in rings]
    line = max(2.0, thickness * 0.09)

    mask = mask.resize((w, h), Image.LANCZOS)
    tube = to_white_rgba(np.asarray(mask, dtype=np.float32) / 255.0)

    # The cut line must also cut through the gun underneath, so combine alphas: union, then the cut.
    base = np.asarray(canvas, dtype=np.float32)[..., 3] / 255.0
    t = np.asarray(tube, dtype=np.float32)[..., 3] / 255.0
    cut_mask = Image.new("L", (w * ss, h * ss), 0)
    cut_draw = ImageDraw.Draw(cut_mask)
    for cut in cuts:
        cut_draw.polygon(quad(cut, cut + line, half + 1), fill=255)
    cut_a = np.asarray(cut_mask.resize((w, h), Image.LANCZOS), dtype=np.float32) / 255.0
    alpha = np.maximum(base, t) * (1.0 - cut_a)
    return to_white_rgba(alpha)


def draw_anti_materiel(long_barrel):
    """A semi-automatic .50 calibre anti-materiel rifle, side view, muzzle to the right, as a flat silhouette:
    skeleton stock, boxy upper receiver with cooling slots, scope, carry handle, pistol grip, box magazine,
    chevron muzzle brake. The long version adds a full barrel and a deployed bipod."""
    w, h = 1400, 520
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    on, off = 255, 0

    def rounded(box, r, fill):
        d.rounded_rectangle(box, radius=r, fill=fill)

    # Stock: butt pad, then a body that rises to the receiver, with a cut-out under the cheek rest.
    d.polygon([(40, 196), (110, 190), (300, 208), (300, 300), (170, 318), (110, 372), (40, 376)], fill=on)
    rounded((28, 186, 64, 384), 10, on)                     # butt pad
    d.polygon([(118, 262), (236, 252), (236, 286), (150, 300), (118, 330)], fill=off)  # skeleton cut-out

    # Upper receiver, its front sloping down into the barrel shroud.
    front = 830
    d.polygon([(280, 186), (front, 186), (front + 40, 212), (front + 40, 266), (280, 266)], fill=on)
    for x in (610, 680, 750):                               # cooling slots
        rounded((x, 210, x + 44, 240), 12, off)

    # Lower receiver, pistol grip, trigger guard, magazine.
    d.rectangle((300, 266, 600, 304), fill=on)
    d.polygon([(392, 296), (452, 296), (424, 418), (360, 418)], fill=on)       # grip, raked back
    rounded((452, 286, 552, 352), 26, on)                                        # trigger guard...
    rounded((470, 300, 536, 336), 16, off)                                       # ...and its opening
    d.polygon([(566, 268), (652, 268), (664, 392), (578, 392)], fill=on)       # box magazine
    d.rectangle((566, 300, 664, 306), fill=off)                                  # magazine seam

    # Scope on two mounts, with eyepiece and objective bells.
    d.rectangle((352, 150, 378, 190), fill=on)
    d.rectangle((520, 150, 546, 190), fill=on)
    rounded((320, 128, 610, 164), 14, on)
    rounded((296, 120, 344, 172), 10, on)
    d.polygon([(590, 128), (650, 112), (650, 180), (590, 164)], fill=on)

    # Carry handle over the receiver's front.
    d.polygon([(700, 188), (722, 140), (806, 140), (826, 188)], fill=on)
    d.polygon([(732, 188), (744, 162), (786, 162), (796, 188)], fill=off)

    # Barrel and muzzle brake (chevron with two side ports).
    end = 1300 if long_barrel else 930
    d.rectangle((front + 40, 222, end, 256), fill=on)
    b = end - 10
    d.polygon([(b, 200), (b + 74, 192), (b + 110, 214), (b + 110, 264), (b + 74, 286), (b, 278)], fill=on)
    d.rectangle((b + 22, 216, b + 38, 262), fill=off)
    d.rectangle((b + 60, 216, b + 76, 262), fill=off)

    if long_barrel:
        # Deployed bipod, hinged under the front of the receiver.
        hinge = (front + 30, 262)
        for foot in ((front + 170, 480), (front + 80, 486)):
            d.line([hinge, foot], fill=on, width=26)
            rounded((foot[0] - 28, foot[1] - 8, foot[0] + 28, foot[1] + 12), 8, on)
        d.ellipse((hinge[0] - 24, hinge[1] - 24, hinge[0] + 24, hinge[1] + 24), fill=on)

    return to_white_rgba(np.asarray(mask, dtype=np.float32) / 255.0)


def bannerize(icon, close, hole, grow, ss=2):
    """Solid, bolder copy of an icon that still reads at ~40 px."""
    from scipy import ndimage

    def disk(r):
        y, x = np.ogrid[-r:r + 1, -r:r + 1]
        return x * x + y * y <= r * r

    icon = trim(icon)
    big = icon.resize((icon.width * ss, icon.height * ss), Image.LANCZOS)
    pad = close + grow + 4
    solid = np.pad(np.asarray(big)[..., 3] / 255.0, pad) > 0.45
    if close:
        solid = ndimage.binary_closing(solid, structure=disk(close))
    gaps, count = ndimage.label(~solid)
    sizes = ndimage.sum(np.ones_like(gaps), gaps, range(count + 1))
    outside = set(np.unique(np.concatenate([gaps[0], gaps[-1], gaps[:, 0], gaps[:, -1]])))
    for i in range(1, count + 1):
        if i not in outside and sizes[i] < hole:
            solid[gaps == i] = True
    if grow:
        solid = ndimage.binary_dilation(solid, structure=disk(grow))
    soft = ndimage.gaussian_filter(solid.astype(np.float32), 1.0)
    return fit(to_white_rgba(np.clip((soft - 0.5) * 2.5 + 0.5, 0.0, 1.0)))


def banner_cutout(art):
    art = trim(art)
    left, bottom = BANNER_CROP
    return art.crop((round(art.width * left), 0, art.width, round(art.height * (1 - bottom))))


def write_banners(made, full_size):
    """full_size: key -> the art before it was shrunk to an icon, where there is one (sharper cut-outs)."""
    folder = os.path.join(OUT, "banner")
    os.makedirs(folder, exist_ok=True)
    for key, icon in made:
        if key in NO_BANNER:
            continue
        art = full_size.get(key, icon)
        if key not in NO_CROP:
            art = banner_cutout(art)
        bannerize(fit(art), **BANNER.get(key, BANNER_DEFAULT)).save(os.path.join(folder, key + ".png"))


def preview(icons, path):
    tile = 280
    cols = 5
    rows = math.ceil(len(icons) / cols)
    sheet = Image.new("RGBA", (tile * cols, tile * rows), (20, 40, 30, 255))
    for i, (key, img) in enumerate(icons):
        bg = Image.new("RGBA", (tile - 10, tile - 10), (32, 80, 56, 255))
        tinted = Image.new("RGBA", img.size, (64, 224, 144, 255))
        tinted.putalpha(img.getchannel("A"))
        bg.alpha_composite(tinted, ((bg.width - img.width) // 2, (bg.height - img.height) // 2))
        sheet.alpha_composite(bg, ((i % cols) * tile + 5, (i // cols) * tile + 5))
    sheet.save(path)


def main():
    os.makedirs(OUT, exist_ok=True)
    made = []
    full_size = {}
    for key, name in SOURCES.items():
        path = os.path.join(SRC, name)
        if not os.path.exists(path):
            print(f"skip {key}: {path} not found")
            continue
        icon = silhouette_from_black(path)
        if key in BOLDER:
            alpha = icon.getchannel("A").filter(ImageFilter.MaxFilter(BOLDER[key] | 1))
            icon = to_white_rgba(np.asarray(alpha, dtype=np.float32) / 255.0)
        if key in ROTATE:
            icon = rotate_smooth(icon, ROTATE[key])
        full_size[key] = icon
        icon = fit(icon)
        icon.save(os.path.join(OUT, key + ".png"))
        made.append((key, icon))
        print(f"{key}: {icon.size}")

    for key, draw in DRAWN.items():
        if os.path.exists(os.path.join(SRC, SOURCES.get(key, "-"))):
            continue  # a generated source wins
        icon = draw()
        if key in ROTATE_DRAWN:
            icon = rotate_smooth(trim(icon), ROTATE_DRAWN[key])
        icon = fit(icon)
        icon.save(os.path.join(OUT, key + ".png"))
        made.append((key, icon))
        print(f"{key}: {icon.size} (drawn)")

    composites = {key: spec for key, spec in SUPPRESSED.items()
                  if not os.path.exists(os.path.join(SRC, SOURCES.get(key, "-")))}  # a generated source wins
    sprites = vanilla_sprites({spec["sprite"] for spec in composites.values() if "sprite" in spec})
    for key, spec in composites.items():
        if "source" in spec:
            gun = fit(silhouette_from_black(os.path.join(SRC, spec["source"])), SOURCE_SIZE)
        else:
            gun = sprites[spec["sprite"]]
        icon = add_suppressor(gun, **{k: v for k, v in spec.items() if k not in ("sprite", "source")})
        if key in ROTATE:
            icon = rotate_smooth(trim(icon), ROTATE[key])
        icon = fit(icon)
        icon.save(os.path.join(OUT, key + ".png"))
        made.append((key, icon))
        print(f"{key}: {icon.size}")

    write_banners(made, full_size)

    if "--preview" in sys.argv:
        preview(made, os.path.join(ROOT, "art", "icons_preview.png"))
        print("preview: art/icons_preview.png")


if __name__ == "__main__":
    main()
