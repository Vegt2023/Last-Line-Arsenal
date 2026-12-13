"""
Builds the Discord teaser images: a cover banner and one sheet per item group, in the game's
green icon style, with each item's name under its icon.

  python tools/make_teaser.py

Inputs   assets/icons/<Key>.png   (built by tools/make_icons.py)
Output   promo/discord/*.png

Needs: pip install pillow
"""
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ICONS = os.path.join(ROOT, "assets", "icons")
OUT = os.path.join(ROOT, "promo", "discord")

BG = (20, 40, 30, 255)
TILE_BG = (32, 80, 56, 255)
GREEN = (64, 224, 144, 255)
TEXT = (226, 240, 232, 255)
DIM = (140, 190, 165, 255)

FONTS = r"C:\Windows\Fonts"


def font(name, size):
    for candidate in (name, "arialbd.ttf" if "b" in name else "arial.ttf"):
        try:
            return ImageFont.truetype(os.path.join(FONTS, candidate), size)
        except OSError:
            continue
    return ImageFont.load_default()


TITLE = font("segoeuib.ttf", 46)
SUBTITLE = font("segoeui.ttf", 24)
LABEL = font("segoeuisb.ttf", 21)
BANNER = font("segoeuib.ttf", 120)

# (file, title, subtitle, columns, [(icon key, label)])
GROUPS = [
    ("01_melee.png", "Melee", "For when the infected get too close", 5, [
        ("FireAxe", "Fire Axe"),
        ("Sledgehammer", "Sledgehammer"),
        ("RiotBaton", "Riot Baton"),
        ("Pike", "Pike"),
        ("GunHalberd", "Gun-Halberd"),
    ]),
    ("02_new_guns.png", "New guns", "Rifles, revolvers, an auto shotgun, a bow and a minigun", 5, [
        ("OperatorRifle", "Operator Rifle"),
        ("BoltRifle", "Bolt Rifle"),
        ("Smg", "Submachine Gun"),
        ("SnubRevolver", "Snub Revolver"),
        ("MagnumRevolver", "Magnum Revolver"),
        ("MarksmanRevolver", "Marksman Revolver"),
        ("CompoundBow", "Compound Bow"),
        ("Minigun", "Minigun"),
        ("Usas12", "USAS-12"),
    ]),
    ("03_suppressed.png", "Suppressed guns", "Quiet kills: hits don't give the squad away", 4, [
        ("SuppressedPistol", "Suppressed Pistol"),
        ("SuppressedSmg", "Suppressed SMG"),
        ("SuppressedShotgun", "Suppressed Shotgun"),
        ("SuppressedAssaultRifle", "Suppressed Assault Rifle"),
        ("SuppressedBoltRifle", "Suppressed Bolt Rifle"),
        ("SuppressedSniperRifle", "Suppressed Sniper Rifle"),
        ("SuppressedOperatorRifle", "Suppressed Operator Rifle"),
    ]),
    ("04_cqb_builds.png", "CQB builds", "Red dot, tactical grip, bayonet: built for close quarters", 8, [
        ("CQBPistol", "CQB Pistol"),
        ("CQBSmg", "CQB SMG"),
        ("CQBShotgun", "CQB Shotgun"),
        ("CQBAssaultRifle", "CQB Assault Rifle"),
        ("CQBOperatorRifle", "CQB Operator Rifle"),
        ("CQBBoltRifle", "CQB Bolt Rifle"),
        ("BullpupRifle", "Bullpup Rifle"),
        ("CqbUsas12", "CQB USAS-12"),
        ("SuppressedCQBPistol", "Suppr. CQB Pistol"),
        ("SuppressedCQBSmg", "Suppr. CQB SMG"),
        ("SuppressedCQBShotgun", "Suppr. CQB Shotgun"),
        ("SuppressedCQBAssaultRifle", "Suppr. CQB Assault"),
        ("SuppressedCQBOperatorRifle", "Suppr. CQB Operator"),
        ("SuppressedCQBBoltRifle", "Suppr. CQB Bolt Rifle"),
        ("SuppressedBullpupRifle", "Suppr. Bullpup Rifle"),
    ]),
    ("05_marksman_builds.png", "Marksman builds", "Long scope and bipod (or tripod): built for range", 6, [
        ("MarksmanShotgun", "Marksman Shotgun"),
        ("MarksmanAssaultRifle", "Marksman Assault"),
        ("MarksmanSniperRifle", "Marksman Sniper"),
        ("MarksmanOperatorRifle", "Marksman Operator"),
        ("MarksmanBullpupRifle", "Marksman Bullpup"),
        ("MarksmanHeavyMG", "Marksman Heavy MG"),
        ("SuppressedMarksmanShotgun", "Suppr. Marksman Shotgun"),
        ("SuppressedMarksmanAssaultRifle", "Suppr. Marksman Assault"),
        ("SuppressedMarksmanSniperRifle", "Suppr. Marksman Sniper"),
        ("SuppressedMarksmanOperatorRifle", "Suppr. Marksman Operator"),
        ("SuppressedMarksmanBullpupRifle", "Suppr. Marksman Bullpup"),
    ]),
    ("06_heavy_weapons.png", "Heavy weapons", "Rockets, grenades, shells and .50 cal", 5, [
        ("AntiMaterielRifle", "Anti-Materiel Rifle"),
        ("AntiMaterielCarbine", "Anti-Materiel Carbine"),
        ("Rifle20mm", "20 mm Rifle"),
        ("MarksmanRifle20mm", "Marksman 20 mm"),
        ("RecoillessRifle90mm", "90 mm Recoilless"),
        ("Rpg", "RPG"),
        ("Law", "LAW"),
        ("GrenadeLauncher", "Grenade Launcher"),
        ("RevolverGrenadeLauncher", "Revolver GL"),
    ]),
    ("07_armour.png", "Armour", "Each with its own perks, not just protection", 5, [
        ("OperatorArmor", "Operator Armour"),
        ("SniperSmock", "Sniper Smock"),
        ("GhillieSuit", "Ghillie Suit"),
        ("ReconGhillie", "Recon Ghillie"),
        ("MedicVest", "Medic Vest"),
        ("HazmatSuit", "Hazmat Suit"),
        ("EodSuit", "EOD Suit"),
        ("HeavyGunnerArmor", "Heavy Gunner Armour"),
        ("PoweredExoskeleton", "Heavy Gunner Exo"),
        ("EodExoskeleton", "EOD Exoskeleton"),
    ]),
    ("08_weapon_kits.png", "Kits", "Weapon kits fitted at the arms factory, armour repair and electronics", 4, [
        ("Suppressor", "Suppressor"),
        ("RedDot", "Red Dot Sight"),
        ("TacticalGrip", "Tactical Grip"),
        ("Bayonet", "Bayonet"),
        ("Scope", "Scope"),
        ("Bipod", "Bipod"),
        ("RepairKit", "Armour Repair Kit"),
        ("Electronics", "Electronics"),
    ]),
    ("13_sentries.png", "Sentry guns", "Automated tower guns: no guards needed", 2, [
        ("SentryGun", "Sentry Gun"),
        ("GauSentry", "GAU-8 Sentry"),
    ]),
]

TILE = 220
LABEL_H = 40
GAP = 14
MARGIN = 36
HEADER_H = 136


def tinted_icon(key, box):
    icon = Image.open(os.path.join(ICONS, key + ".png")).convert("RGBA")
    scale = box / max(icon.size)
    icon = icon.resize((max(1, round(icon.width * scale)), max(1, round(icon.height * scale))), Image.LANCZOS)
    tinted = Image.new("RGBA", icon.size, GREEN)
    tinted.putalpha(icon.getchannel("A"))
    return tinted


def fit_label(draw, text, width):
    f = LABEL
    size = 21
    while draw.textlength(text, font=f) > width and size > 14:
        size -= 1
        f = font("segoeuisb.ttf", size)
    return f


def sheet(title, subtitle, cols, items):
    rows = (len(items) + cols - 1) // cols
    width = MARGIN * 2 + cols * TILE + (cols - 1) * GAP
    height = HEADER_H + MARGIN + rows * (TILE + LABEL_H) + (rows - 1) * GAP
    img = Image.new("RGBA", (width, height), BG)
    draw = ImageDraw.Draw(img)
    draw.text((MARGIN, 22), title.upper(), font=TITLE, fill=GREEN)
    draw.text((MARGIN, 76), subtitle, font=SUBTITLE, fill=DIM)
    draw.line((MARGIN, 118, width - MARGIN, 118), fill=(52, 110, 80, 255), width=2)

    for i, (key, label) in enumerate(items):
        row, col = divmod(i, cols)
        # centre a short last row
        in_row = min(cols, len(items) - row * cols)
        offset = (cols - in_row) * (TILE + GAP) // 2
        x = MARGIN + offset + col * (TILE + GAP)
        y = HEADER_H + row * (TILE + LABEL_H + GAP)
        draw.rounded_rectangle((x, y, x + TILE, y + TILE), radius=10, fill=TILE_BG)
        icon = tinted_icon(key, TILE - 36)
        img.alpha_composite(icon, (x + (TILE - icon.width) // 2, y + (TILE - icon.height) // 2))
        f = fit_label(draw, label, TILE)
        tw = draw.textlength(label, font=f)
        draw.text((x + (TILE - tw) / 2, y + TILE + 6), label, font=f, fill=TEXT)
    return img


def icon_wall(img, strength=22):
    """A faint diagonal wall of item icons behind a banner's text."""
    width, height = img.size
    wall = ["Minigun", "Rpg", "OperatorArmor", "GunHalberd", "AntiMaterielRifle", "CompoundBow", "HeavyGunnerArmor",
            "RecoillessRifle90mm", "CQBAssaultRifle", "Pike", "GrenadeLauncher", "EodExoskeleton", "MarksmanSniperRifle",
            "Sledgehammer", "SuppressedSmg", "Law", "GhillieSuit", "Rifle20mm", "MagnumRevolver", "FireAxe", "Scope",
            "GauSentry", "BoltRifle", "MarksmanHeavyMG", "SentryGun", "BullpupRifle", "MarksmanBullpupRifle", "Usas12", "CqbUsas12"]
    size, step = 150, 170
    layer = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    i = 0
    for row in range(4):
        for col in range(9):
            key = wall[i % len(wall)]
            i += 1
            icon = tinted_icon(key, size)
            x = col * step - (60 if row % 2 else 0) + (step - icon.width) // 2
            y = row * 140 + (140 - icon.height) // 2
            layer.alpha_composite(icon, (x, y))
    alpha = layer.getchannel("A").point(lambda a: a * strength // 100)
    layer.putalpha(alpha)
    img.alpha_composite(layer)


def centred(draw, text, y, f, fill, width):
    draw.text(((width - draw.textlength(text, font=f)) / 2, y), text, font=f, fill=fill)


def banner():
    width, height = 1400, 560
    img = Image.new("RGBA", (width, height), BG)
    draw = ImageDraw.Draw(img)
    icon_wall(img)

    title = "ARSENAL"
    tw = draw.textlength(title, font=BANNER)
    draw.text(((width - tw) / 2, 150), title, font=BANNER, fill=GREEN)
    sub = "Weapons and armour mod for Infection Free Zone"
    sw = draw.textlength(sub, font=SUBTITLE)
    draw.text(((width - sw) / 2, 300), sub, font=SUBTITLE, fill=TEXT)
    count = sum(len(g[4]) for g in GROUPS)
    line = f"{count} new items  ·  melee  ·  heavy weapons  ·  sentry guns  ·  armour with perks  ·  weapon kits"
    lw = draw.textlength(line, font=SUBTITLE)
    draw.text(((width - lw) / 2, 342), line, font=SUBTITLE, fill=DIM)
    return img


def coming_soon():
    width, height = 1400, 560
    img = Image.new("RGBA", (width, height), BG)
    draw = ImageDraw.Draw(img)
    icon_wall(img, strength=16)
    # darker band behind the text so it reads over the icons
    band = Image.new("RGBA", (width, 300), (14, 30, 22, 215))
    img.alpha_composite(band, (0, 120))
    draw.line((0, 120, width, 120), fill=(52, 110, 80, 255), width=2)
    draw.line((0, 420, width, 420), fill=(52, 110, 80, 255), width=2)

    centred(draw, "ARSENAL  ·  INFECTION FREE ZONE", 146, font("segoeuib.ttf", 30), DIM, width)
    centred(draw, "COMING LATER THIS WEEK", 186, font("segoeuib.ttf", 96), GREEN, width)
    centred(draw, "...or whenever I get my lazy ass moving and finish playtesting XD", 330, font("segoeuii.ttf", 40), TEXT, width)
    return img


def thumbnail(icon_key="Minigun", with_text=True):
    """Square thumbnail for Discord's small preview: one big icon and the name, nothing else."""
    size = 512
    img = Image.new("RGBA", (size, size), BG)
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((16, 16, size - 16, size - 16), radius=40, fill=TILE_BG)
    if with_text:
        icon = tinted_icon(icon_key, 330)
        img.alpha_composite(icon, ((size - icon.width) // 2, 40 + (300 - icon.height) // 2))
        f = font("segoeuib.ttf", 100)
        centred(draw, "ARSENAL", 352, f, TEXT, size)
    else:
        icon = tinted_icon(icon_key, 420)
        img.alpha_composite(icon, ((size - icon.width) // 2, (size - icon.height) // 2))
    return img


PROGRESS = [
    (["Law"], "LAW gets its own button",
     "Carried in the squad's hold like grenades. Hit Fire LAW on the squad panel, click the ground, one soldier fires a tube."),
    (["Smg", "Suppressor", "FireAxe"], "Found in the world",
     "Guns and weapon kits now turn up in gun stores and houses. Armour stays behind its research."),
    (["MedicVest", "SniperSmock", "HeavyGunnerArmor"], "Army soldiers gear up",
     "They can wear Medic, Sniper and Heavy Gunner armour and carry the LAW, 20 mm or 90 mm. Kill them, take it."),
    (["Rpg"], "Very rare RPGs",
     "Once in a long while a house hides an RPG... and once in a while a raider brings one to you."),
    (["Minigun", "AntiMaterielRifle"], "Towers and gates",
     "Arm towers and gates with Arsenal guns. Only the ones in your stockrooms show up in the list."),
    (["Scope", "RedDot", "Bipod"], "Cleaner top bar",
     "Resource lists show only the Arsenal items you own, and long lists wrap into columns."),
]

# Dev update 2 (12_progress.png)
PROGRESS_2 = [
    (["BoltRifle", "SuppressedBoltRifle"], "Bolt-action family",
     "A plain Bolt Rifle is the new base. Add a Scope and it's the sniper rifle, or a suppressor, or build it out."),
    (["CQBBoltRifle", "SuppressedCQBBoltRifle"], "CQB Bolt Rifle",
     "Red dot, grip, bayonet and an extended magazine for faster follow-ups. The suppressed one has an integral barrel."),
    (["MarksmanSniperRifle"], "Marksman sniper reworked",
     "Bolt Rifle, Scope and Bipod. The extended magazine fires faster, the polymer chassis sets up on the bipod quicker."),
    (["SniperRifle", "Rifle20mm"], "Fresh art",
     "The game's sniper rifle wears the bolt rifle art, the 20 mm rifles are redrawn, and squad banners show bolder icons."),
    (["CompoundBow"], "Bow squads fixed",
     "Squads with Compound Bows count as ranged: the right banner icon, the right fight range, no red 'no ammo' slot."),
    (["Rpg", "RecoillessRifle90mm"], "New sounds",
     "Three new RPG launch sounds, and the 90 mm recoilless now fires with a proper cannon boom."),
]

# Dev update 3 (14_progress.png)
PROGRESS_3 = [
    (["SentryGun"], "Sentry Gun",
     "A heavy MG on a motorised mount. Put it in a tower or gate and it fires on its own, day and night. No guards."),
    (["GauSentry"], "GAU-8 Sentry",
     "A 30 mm rotary cannon. Spins up, then rains a hundred explosive shells per burst. Takes two posts, eats tank shells."),
    (["MarksmanHeavyMG"], "Marksman Heavy MG",
     "The heavy MG with a scope, on a tripod. Out to 112 m, more accurate, and hits harder once it's set down."),
    (["HeavyMG", "Scope", "Bipod"], "Built from what you see",
     "The game's heavy MG is redrawn, and the sentries are built with the camera box (Scope) and tripod (Bipod) they show."),
    (["TacticalGrip", "OperatorArmor"], "Lasers that stay on",
     "In a fight, lasers rest low and sway between targets, then swing onto the next. Sentries mark theirs too."),
    (["Minigun", "MarksmanSniperRifle"], "Tower list scrolls",
     "With a full armoury in the stockrooms, a tower's weapon list now scrolls instead of spilling off the panel."),
]


PROGRESS_4 = [
    (["BullpupRifle"], "Bullpup Rifle",
     "The ultimate CQB gun: an assault rifle rebuilt as a bullpup. Full rifle rounds and the fastest fire of any squad gun."),
    (["MarksmanBullpupRifle"], "Marksman Bullpup",
     "Add a low-power scope and a bipod grip: reaches 90 m and hits harder once settled, and keeps every CQB trick."),
    (["Electronics"], "Electronics",
     "The game lists them but never hands them out. Now made at the Tool Factory and found in stores, labs and garages."),
    (["RedDot", "Scope", "Minigun"], "Smoother research",
     "New tiers: Optics (red dot, scope) before Gunsmithing, and Automated Defences (minigun, sentry gun)."),
    (["BoltRifle", "Scope"], "Sniper = Bolt + Scope",
     "The game's sniper rifle is now built from a Bolt Rifle and a Scope, and strips back apart. No wood-and-metal shortcut."),
    (["Usas12", "CqbUsas12"], "USAS-12",
     "An automatic shotgun: 5-shell bursts at its real cyclic rate, two per magazine. The CQB build takes a 20-round drum."),
    (["SentryGun", "OperatorArmor"], "Lasers everywhere",
     "One per sentry or guard in towers, and squads in houses and cars keep theirs, shining out the side facing the target."),
    (["Rpg", "Law"], "Icons on the ground",
     "Arsenal items lying on the ground show their own icon now, instead of borrowing an assault rifle's."),
    (["GauSentry"], "Gentler friendly fire",
     "GAU-8 shells still hit your own walls and people, but for a fifth of the damage, so one burst doesn't flatten the gate."),
]

# Dev update 5 (16_progress.png)
PROGRESS_5 = [
    (["Gunsmith"], "The Gunsmith",
     "A building of its own: kits, every kitted gun and the strip recipes move here. The arms factory keeps the plain guns."),
    (["Pistol", "Suppressor", "TacticalGrip"], "Garage screen",
     "Pick a base gun at the Gunsmith and see only its builds, instead of scrolling one long list of every variant."),
    (["SentryGun", "GauSentry"], "Sentries need power",
     "Sentry towers hook into the power grid like a searchlight. A brownout slows their fire, no power silences them."),
    (["SentryControl"], "Sentry Control",
     "A new building whose operators man the sentries, four each. They work in shifts around the clock, nights too."),
    (["Rpg", "Rifle20mm"], "No shooting through walls",
     "Rockets, 20 mm rounds and the GAU-8 now need a clear line of fire. Grenade launchers still lob over buildings."),
    (["OperatorRifle", "MarksmanSniperRifle"], "Upper floors",
     "Squads in a building shoot from its upper floors, not the basement, so they see over cars and low walls."),
    (["Pistol", "HeavyMG"], "Research art",
     "Arsenal research has its own icons and pictures, and the game's pistol, sniper and heavy MG research wear Arsenal art."),
    (["OperatorArmor", "PoweredExoskeleton"], "Tidier research tree",
     "Night Optics and the Exoskeleton moved under Electricity, so no research tree spills off the panel any more."),
]

# Experimental release (17_release.png): what changed since dev update 5
RELEASE = [
    (["Suppressor", "TacticalGrip"], "Fit & remove tabs",
     "The Gunsmith's gun row now has two tabs: Fit kits and Remove kits, so builds and strips no longer mix."),
    (["Pistol", "Suppressor"], "Kitting in minutes",
     "Fitting takes half an hour plus half an hour per kit (2.5 h at most), and a kit comes off in 15 minutes."),
    (["SentryControl"], "Sentry Control",
     "Each operator now mans six sentries, every building takes at least two, and they stay at their screens."),
    (["SentryGun", "GauSentry"], "No power, no secret",
     "Unpowered sentry towers show a lightning bolt on the map, and Sentry Control lists silent towers and why."),
    (["Rpg", "GrenadeLauncher"], "Shells hit walls",
     "Rockets, grenades and GAU-8 shells stop at buildings in their way, and rounds fired too close land as duds."),
    (["Gunsmith", "BoltRifle"], "Icons fixed",
     "The Gunsmith and Sentry Control show their own map icons, and squad banners use the bold weapon icons."),
    (["Electronics", "Scope"], "Materials counter",
     "Electronics and every Arsenal kit show in the top bar's Materials list and count towards its total."),
    (["OperatorRifle", "TacticalGrip"], "Lasers let go",
     "Give a squad a new order and its aiming lasers drop the old target instead of staying locked on it."),
    (["GunHalberd", "Pike"], "Gun-Halberd from a polearm",
     "The Gun-Halberd is now built at the Gunsmith from a polearm, plus the shotgun's wood and metal."),
]


def wrap(draw, text, f, width):
    lines, line = [], ""
    for word in text.split(" "):  # not split(): that also breaks at no-break spaces
        test = (line + " " + word).strip()
        if draw.textlength(test, font=f) <= width:
            line = test
        else:
            lines.append(line)
            line = word
    if line:
        lines.append(line)
    return lines


def progress(cards=PROGRESS, subtitle="What's new since the teaser. Still playtesting!", title="ARSENAL  ·  DEV UPDATE"):
    """Dev update: one card per new feature, with the items it's about."""
    cols, card_w, card_h, gap = 3, 428, 300, 20
    width = MARGIN * 2 + cols * card_w + (cols - 1) * gap
    rows = (len(cards) + cols - 1) // cols
    height = HEADER_H + rows * card_h + (rows - 1) * gap + MARGIN
    img = Image.new("RGBA", (width, height), BG)
    draw = ImageDraw.Draw(img)
    draw.text((MARGIN, 22), title, font=TITLE, fill=GREEN)
    draw.text((MARGIN, 76), subtitle, font=SUBTITLE, fill=DIM)
    draw.line((MARGIN, 118, width - MARGIN, 118), fill=(52, 110, 80, 255), width=2)
    head = font("segoeuib.ttf", 27)
    body = font("segoeui.ttf", 20)
    for i, (icons, title, text) in enumerate(cards):
        row, col = divmod(i, cols)
        x = MARGIN + col * (card_w + gap)
        y = HEADER_H + row * (card_h + gap)
        draw.rounded_rectangle((x, y, x + card_w, y + card_h), radius=12, fill=TILE_BG)
        size = 130 if len(icons) == 1 else 112
        step = size + 12
        total = len(icons) * step - 12
        for j, key in enumerate(icons):
            icon = tinted_icon(key, size)
            ix = x + (card_w - total) // 2 + j * step + (size - icon.width) // 2
            img.alpha_composite(icon, (ix, y + 18 + (130 - icon.height) // 2))
        draw.text((x + 22, y + 162), title, font=head, fill=TEXT)
        lines = wrap(draw, text, body, card_w - 44)
        if len(lines) > 3 or draw.textlength(title, font=head) > card_w - 44:
            print(f"warning: card '{title}' doesn't fit")
        for k, line in enumerate(lines):
            draw.text((x + 22, y + 204 + k * 27), line, font=body, fill=DIM)
    return img


def main():
    os.makedirs(OUT, exist_ok=True)
    banner().convert("RGB").save(os.path.join(OUT, "00_arsenal.png"), optimize=True)
    thumbnail().convert("RGB").save(os.path.join(OUT, "10_thumbnail.png"), optimize=True)
    thumbnail(with_text=False).convert("RGB").save(os.path.join(OUT, "10_thumbnail_icon_only.png"), optimize=True)
    coming_soon().convert("RGB").save(os.path.join(OUT, "09_coming_soon.png"), optimize=True)
    progress().convert("RGB").save(os.path.join(OUT, "11_progress.png"), optimize=True)
    progress(PROGRESS_2, "What's new since the last update. Still playtesting!").convert("RGB").save(
        os.path.join(OUT, "12_progress.png"), optimize=True)
    progress(PROGRESS_3, "What's new since the last update. Nearly there!").convert("RGB").save(
        os.path.join(OUT, "14_progress.png"), optimize=True)
    progress(PROGRESS_4, "What's new since the last update. Release is close!").convert("RGB").save(
        os.path.join(OUT, "15_progress.png"), optimize=True)
    progress(PROGRESS_5, "What's new since the last update. Polishing for release!").convert("RGB").save(
        os.path.join(OUT, "16_progress.png"), optimize=True)
    progress(RELEASE, "Out now on GitHub, for the game's experimental branch.", "ARSENAL  ·  EXPERIMENTAL RELEASE").convert("RGB").save(
        os.path.join(OUT, "17_release.png"), optimize=True)
    for name, title, subtitle, cols, items in GROUPS:
        sheet(title, subtitle, cols, items).convert("RGB").save(os.path.join(OUT, name), optimize=True)
        print(name, len(items))
    print("total", sum(len(g[4]) for g in GROUPS))


if __name__ == "__main__":
    main()
