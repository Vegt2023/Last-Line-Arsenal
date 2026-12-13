# Arsenal: weapons and armour for Infection Free Zone

![Arsenal](promo/discord/00_arsenal.png)

Arsenal adds over 70 new items to Infection Free Zone:

- melee weapons and new guns, with suppressed and kitted versions of each
- rockets and .50 calibre rifles
- sentry guns that defend your towers and gates on their own
- armour with real perks

Everything is crafted at the arms factory or at two new buildings, the **Gunsmith** and **Sentry Control**. It's unlocked through 9 new research projects.

Every item has its own icon in the game's style, its own stats and its own recipe. Many also have mechanics of their own:

- silent kills
- bipods you set up before they pay off
- a minigun that spins up
- rockets you can watch fly, smoke trail and all
- aiming lasers and night vision
- armour that draws enemy fire or carries extra ammo
- field repairs
- squads that shoot from upper floors

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases), version 5.4.x for Windows x64. Start the game once so BepInEx sets itself up.
2. Download `Arsenal-<version>.zip` from the [Releases](../../releases) page.
3. Unzip it into the game folder, the one with `Infection Free Zone.exe`. It adds:
   - `BepInEx/patchers/Arsenal.Patcher.dll`
   - `BepInEx/plugins/Arsenal/`, with the mod, its icons and its sounds
4. Start the game. The new research shows up in the research tree.

**Settings:** `BepInEx/config/com.arsenal.ifz.cfg`. With [ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) installed, press F1 in game to change them there instead.

**Saves:** a save that contains Arsenal items or research needs Arsenal installed to load cleanly. Back up your saves before removing the mod.

**Removing it:** delete the two parts listed in step 3.

Built and tested on the Steam experimental branch (Unity 6) with BepInEx 5.4.23.

## What's in it

### Melee and new guns

![Melee](promo/discord/01_melee.png)

- **Fire Axe**: hits harder than a polearm, but you have to get close.
- **Sledgehammer**: slow and tiring. Crushes whatever it connects with, and slows the squad.
- **Riot Baton**: light and quick, lots of fast strikes.
- **Pike**: keeps the infected at a distance and strikes first.
- **Gun-Halberd**: a scattergun under a halberd head. It blasts anything that comes close, then hacks at what's left. It's built from a polearm.

![New guns](promo/discord/02_new_guns.png)

- **Operator Rifle**: an AR-15 carbine. Less punch per shot than the assault rifle, but faster and longer-reaching. Built to take kits.
- **Bolt Rifle**: the plain bolt-action the whole family is built on. The game's sniper rifle is now a Bolt Rifle with a Scope.
- **Submachine Gun**: 8-round bursts. Deadly up close and at medium range, and it eats ammo.
- **Snub Revolver**, **Magnum Revolver** and **Marksman Revolver**: a cheap .38, a slow magnum that lands like a rifle shot, and the magnum with a hunting scope.
- **Compound Bow**: silent, twice the punch of a plain bow, and never needs ammo.
- **Minigun**: spins up, then shreds everything in front of it. Very heavy, very loud, and it burns through ammo.
- **USAS-12**: a fully automatic shotgun. 5-shell bursts, two to a magazine, then a reload you'll feel.

### Suppressed guns

![Suppressed guns](promo/discord/03_suppressed.png)

There are suppressed versions of the pistol, SMG, shotgun, assault rifle, bolt rifle, sniper rifle and Operator Rifle. They do slightly less damage and have slightly less range. In return:

- hits don't give the squad away
- they don't make the target's group fight back
- they don't turn neutral groups hostile

### Weapon kits and the Gunsmith

![Weapon kits](promo/discord/08_weapon_kits.png)

Kits are made at the **Gunsmith** and fitted to guns there. Every gun is built from the kits you can see on its icon:

- **Suppressor**: makes the suppressed versions.
- **Red Dot Sight**: fast shooting up close.
- **Tactical Grip**: faster, steadier fire, and an aiming laser.
- **Bayonet**: the soldier stabs instead of punching when the infected get close.
- **Scope**: much longer reach.
- **Bipod**: hits harder once the shooter has settled into position.

The Gunsmith's panel has a row of guns above its recipes. Pick one to see only that gun's builds. Two tabs split the list:

- **Fit kits**: kitting a gun takes half an hour plus half an hour per kit, at most 2.5 hours (one worker).
- **Remove kits**: taking a kit off takes 15 minutes, and you get the gun and all its kits back.

Unique conversions take a little longer, because they need new parts. These are the Bullpup's chassis, the USAS drum and the scoped heavy MG.

Other new materials:

- **Electronics**: made at the Tool Factory and found when scavenging. Used in sights, lasers, powered armour and the sentries.
- **Armour Repair Kit**: squads carrying kits patch up their armour once they're out of a fight.

### CQB and Marksman builds

![CQB builds](promo/discord/04_cqb_builds.png)

**CQB builds** add a red dot and a tactical grip, plus a bayonet on long guns. They fire faster, show an aiming laser, and enemies inside a building react to them later. They're made for clearing houses.

- **Bullpup Rifle**: the ultimate CQB gun.
- **CQB USAS-12**: adds a 20-round drum.

![Marksman builds](promo/discord/05_marksman_builds.png)

**Marksman builds** add a long scope, often with a bipod. They have much longer reach, fire a little slower, and hit harder once settled. This group also includes:

- a slug-firing shotgun
- the **Marksman Bullpup**
- a scoped **Marksman Heavy MG** on a tripod

### Heavy weapons

![Heavy weapons](promo/discord/06_heavy_weapons.png)

- **Anti-Materiel Rifle / Carbine**: .50 cal rounds that go through body armour, then burst at the target.
- **20 mm Rifle**: a cannon a soldier can barely carry. Tears up vehicles and walls.
- **90 mm Recoilless Rifle**: set it up on its bipod first. A red laser marks the target for a few seconds before each shot, so you have time to cancel.
- **RPG**: a reloadable rocket launcher.
- **LAW**: a single-use rocket carried like grenades, with its own **Fire LAW** button on the squad panel.
- **Grenade Launcher** and **Revolver Grenade Launcher**: lob 40 mm grenades in an arc into a horde.

Soldiers never fire explosives at point-blank range. Rockets, 20 mm rounds and the GAU-8 need a clear line of fire, while grenades lob over buildings.

### Sentry guns

![Sentry guns](promo/discord/13_sentries.png)

Pick a sentry in a watchtower's or gate's weapon list. Sentries are installed from your stockrooms and fire on their own, day and night.

- **Sentry Gun**: a heavy MG on a motorised mount, with an orange targeting laser.
- **GAU-8 Sentry**: a 30 mm rotary cannon. Each burst rains a hundred small explosive shells on the target's group. It's a dumb clanker, though: friendly fire is on, at a fifth of the damage, so mind your walls.

Sentries need two things:

- **Power:** hook the tower or gate up to the grid with an electric pole. With no enemy in sight they sit on standby and draw a quarter of their power. In a brownout they fire slower. With no power they go quiet, and the tower's map icon turns into a lightning bolt. A sentry's tooltip says what it draws, and a tower's weapon list shows what its sentries get right now.
- **Operators:** they work at the new **Sentry Control** building, at least 2 per building. Each operator keeps 6 sentries firing, around the clock. The building's panel tells you which towers are silent and why.

### Armour

![Armour](promo/discord/07_armour.png)

- **Operator Armour**: the best protection against gunfire. Night vision, and harder hits when clearing buildings.
- **Sniper Smock**: longer reach and harder hits once settled.
- **Ghillie Suit** and **Recon Ghillie**: enemies can't pick the wearer out from a distance. The Recon version adds night vision and thermals.
- **Medic Vest**: patches the whole squad up whenever it isn't fighting.
- **Hazmat Suit**: protects against the colony's sickness and the burning sun.
- **EOD Suit**: the wearer walks out of explosions that would kill anyone else.
- **Heavy Gunner Armour** and the **exoskeletons**: heavy weapons fire sooner and land closer, and the exoskeletons add powered melee blows.

Armour also carries gear:

- pouches give the wearer up to +75% ammo
- many sets add crate slots to the squad's inventory for loot

### Out in the world

- Guns and kits turn up in gun stores, and sometimes in ordinary houses.
- Electronics turn up in stores, labs and garages.
- Army soldiers wear Arsenal armour, and a few carry a LAW, a 20 mm rifle or a 90 mm. Kill them, take it.
- Once in a long while a house hides an RPG.

## Help wanted: 3D models and animations

Every item borrows a vanilla model for now. For example, the launchers are the mortar tube held like a rifle. If you can help with low-poly weapon and armour models, animations, or getting custom meshes into IFZ (Unity 6, asset bundles), please get in touch.

## Licence

Arsenal © 2026 Vegt2023. You're free to play with it and change it for yourself, including on streams and in videos. Please share the link to this page rather than reuploading the files. The details are in [LICENSE.md](LICENSE.md). Arsenal is an unofficial fan mod, not affiliated with the makers of Infection Free Zone.

---

# Details

Everything below is the full reference: exact numbers, how each mechanic works, and the config setting for each.

## Operator Armour

Crafted at the gear factory after the **Night Optics** research, which is added after the research that unlocks riot gear. Settings are in `[Gear.OperatorArmor]`.

- Protection: ranged 0.95, melee 0.75, 150 durability, 5% slower. Riot gear is 0.9 / 0.6 / 110 / 0%; plate is 0.6 / 0.9 / 170 / 20%. Squads pick it over both automatically.
- Look: `LookOutfit` 7, `LookArmour` 2, `LookHead` 3. These are indices into the game's own character textures; it has no separate operator model.
- No flashlight (`NoFlashlight`): the game gives a walking squad one light, on its first member, and it stays off while they wear the armour.
- Aiming lasers (`AimingLasers`): a beam from the gun to the target, with a dot where it lands, while the wearer is fighting. It swings onto each target it locks onto (`[Lasers] TurnSpeed`, 200°/s); between targets it rests on the ground 12 m ahead and sways (`SwayDegrees`, 10°), and it stays on 10 s after the last target, shot or attack (`StayOnSeconds`). A squad's lasers fan out over the group it's fighting: the first stays on the real target, the others each pick out another member and keep it until it dies, for looks only (`SpreadOverGroup`). A new order makes the squad's beams let go of their targets: a move order puts them at rest until the soldier fires again or locks onto another enemy; an attack order lets them pick afresh. From inside a building the beam leaves the wall at the floor the soldier shoots from. Colour, width and night-only are shared with the tactical grip and the other armour with lasers (Heavy Gunner, Exoskeleton, Sniper Smock), in `[Lasers]`.
  - A squad garrisoned in a building keeps its lasers: each beam leaves the building's wall facing the target, a floor up. In a tower or gate the structure draws its guards' lasers instead, and there's no beam while clearing a building (the enemy is inside too).
  - Soldiers in a vehicle keep theirs too, whenever the game lets them fire from it: beams leave the side facing the target, a little apart per seat. A driver's goes out while the vehicle moves; launchers and tank passengers (who can't fire) show none.
  - The log says why a wearer's laser is hidden (daytime, melee weapon, a gun that can't fire from a building or vehicle, driving), once per reason.
- Owns the night:
  - Night vision (`SquadNightVision` 1.0): the wearer's squad sees as far at night as by day. 0.5 would win back half the night penalty.
  - Thermal sights (`NightDamageBonus` 0.2): +20% damage with ranged weapons at night.
  - Hidden in the dark (`CamouflageRange` 25, `CamouflageRevealTime` 5, `CamouflageNightOnly`): at night, enemies further than 25 m can't target the wearer, except for 5 s after it fires an unsuppressed gun. Suppressed guns keep it hidden.
- Breach & clear:
  - wearers deal +25% damage in fights inside buildings (`BuildingClearingDamageBonus`);
  - enemies in the building can't strike back for 3 s of the fight (`BuildingClearingEnemyDelay`). Fights inside last up to 20 s.
  - This applies day and night, because buildings are dark inside. `BuildingClearingBonusNightOnly` limits it to night.

## Armour sets

Settings for each set are in `[Gear.<Key>]`. Each is crafted at the gear factory next to its template armour and unlocks with that armour's recipe.

| Armour | Template | Ranged / melee / durability / slowdown | Perks |
|---|---|---|---|
| Ghillie Suit | protectors | 0.3 / 0.2 / 80 / 0% | +10% walking speed when the whole squad has a speed bonus; +30% squad view range; enemies further than 30 m can't target the wearer, except for 5 s after the wearer fires an unsuppressed gun |
| Recon Ghillie | protectors | 0.6 / 0.4 / 120 / 0% | the ghillie's 30 m camouflage and +30% view range, plus night vision and thermals: the squad sees as far at night as by day, no flashlight, and the wearer deals +20% ranged damage at night (`NightDamageBonus`). No speed bonus. Made from a Ghillie Suit + metal 4, electronics 3. Needs **Night Optics**. Its aiming laser starts switched off (`AimingLasers`); it has none of the Operator's building-clearing bonuses. |
| Medic Vest | riot gear | 0.75 / 0.5 / 100 / 0% | heals the squad when no member has attacked or been attacked for 10 s, at the game's night-rest healing rate; several medics don't stack |
| Hazmat Suit | protectors | 0.2 / 0.35 / 90 / 5% | can't catch the colony sickness, which otherwise pulls sick members out of their squad; blocks 75% of the daytime sun damage |
| EOD Suit | plate | 0.85 / 0.95 / 260 / 35% | blocks 75% of explosion damage |
| Sniper Smock | protectors | 0.5 / 0.3 / 90 / 0% | +15% reach with ranged weapons (`ReachBonus`, adds to the Sharpshooter skill); +30% ranged damage once the wearer has held its position for 3 s (`SteadyAimDamageBonus`, `SteadyAimDelay`); +15% squad view range. Needs the **Anti-materiel** research. |

- Looks use the game's own textures, picked in the test spawner's look editor:

  | Armour | Outfit | Armour model | Head |
  |---|---|---|---|
  | Operator | 7 | 2 | 3 |
  | Sniper Smock | 2 | 1 | 5 |
  | Ghillie, Recon Ghillie | 0 | 1 | 5 |
  | Medic | 10 | 2 | 4 |
  | Hazmat | 9 | 1 | 3 |
  | EOD, EOD Exoskeleton | 2 | 5 | 3 |
  | Heavy Gunner, Heavy Gunner Exoskeleton | 2 | 5 | 2 |

  When these defaults change, `[Internal] LookDefaultsVersion` resets every armour's look once.
- The Sniper Smock also has an aiming laser (`AimingLasers`): the rangefinder's beam.
- Steady aim is checked each time the wearer shoots: walking more than 2 m since its last shot starts the 3 s again.
- The game has no flinch or stagger in melee, so the EOD suit has no perk for that.

## Carrying

Some armour lets its wearer, or their squad, carry more. Both are recalculated whenever a soldier changes armour.

| Armour | Ammo (`AmmoCapacityBonus`) | Squad crate slots (`SquadCarrySlots`) |
|---|---|---|
| Operator Armour | +25% (magazine pouches) | +1 |
| Recon Ghillie | +25% (pouches) | +1 |
| Medic Vest | +20% | +2 |
| Heavy Gunner Armour | +50% (ammo pack) | +2 |
| Heavy Gunner Exoskeleton | +75% | +3 |
| EOD Suit | – | +1 (heavy enough itself) |
| EOD Exoskeleton | +50% | +2 |

- **Ammo:** the game gives a soldier as much ammo as their gun's magazine holds. The bonus raises that for the wearer, so they fight longer before resupplying. Taking the armour off drops the ammo that no longer fits.
- **Squad crate slots:** the game gives a squad one crate slot per member, for loot from a scavenging run and spare crates. Each wearer adds their slots. If the squad loses slots, it drops the crates that no longer fit, the same as when a member leaves.

## Research

Arsenal adds these researches to the game's tree. Each one goes after the research it follows, or higher up if the tree has no room there (the tree view shows only four levels, so a chain can't run deeper than that). Nor may a category get wider than the game's widest one, or the panel runs off the screen: a second child under a node adds a column, so such a research goes elsewhere. The log names the widest category ("Research tree: ...") and where each research went. A research with a second prerequisite stays locked until that one is done too; its description says so. Time and cost are relative to the research it follows, in `[Research.<name>]`.

Each shows Arsenal's own icon in the tree, the top bar and tooltips: Suppressors the Suppressor, Optics the Scope, Gunsmithing the Tactical Grip, Automated Defences the Sentry Gun, Night Optics the Operator Armour, Archery the Compound Bow, Anti-Materiel Rifles the Anti-Materiel Rifle, Launchers the RPG, Powered Exoskeleton the Powered Exoskeleton (`Icon` in Definitions.cs, a file in `icons/`). The game's own weapon researches show Arsenal's art for their gun too: the pistol's research the plain pistol, the sniper rifle's the scoped Bolt Rifle, the heavy MG's the new heavy MG (`[Interface] ArsenalArtForWeaponResearch`). Researches that also unlock a building keep their icon. The log lists every weapon research and what it unlocks ("Research '...' unlocks:"). The large picture in the research panel comes from `icons/research/<Key>.png` or `.jpg` (1024×512, the game's size; Key as in `[Research.<Key>]`), or, without one, from the research it follows.

| Research | After | Time / cost | Unlocks |
|---|---|---|---|
| Suppressors | assault rifle | ×1 | Suppressor, suppressed guns |
| Optics (new) | assault rifle (beside Suppressors) | ×0.8 | Red Dot, Scope, Marksman Revolver, Marksman Shotgun, the sniper rifle (now Bolt Rifle + Scope; it also still needs its own game research) |
| Gunsmithing | Optics, and needs Suppressors | ×1.25 | Tactical Grip, Bayonet, Bipod, Operator Rifle, CQB builds, Marksman builds with a bipod or grip, Bullpup Rifles, Marksman Heavy MG |
| Automated Defences (new) | heavy machine gun, and needs Gunsmithing | ×1.3 | Minigun, Sentry Gun |
| Anti-Materiel Rifles | sniper rifle, and needs Gunsmithing | ×1.3 | the .50 rifles, 20 mm rifles, Sniper Smock |
| Launchers | mortar, and needs Gunsmithing | ×1.3 | RPG, LAW, grenade launchers, 90 mm, GAU-8 Sentry (also needs a Minigun) |
| Archery | Tool Factory | ×0.5 | Compound Bow |
| Night Optics | an electricity research (pole, solar farm or wind turbine; else riot gear), and needs Polymers (riot gear) | ×1.2 | Operator Armour, Heavy Gunner, Recon Ghillie |
| Powered Exoskeleton | Night Optics (in Electricity); if that has no room, another electricity research, else the heavy MG; needs Night Optics either way | ×1.6 | both exoskeletons |

- No Arsenal research (they unlock with the game item they are based on): melee weapons, SMG, Snub Revolver, Bolt Rifle, Ghillie Suit, Medic Vest, Hazmat Suit, EOD Suit, Repair Kit. Electronics come with the Tool Factory.
- Saves from before Optics: if Gunsmithing is done, the Optics items stay unlocked.

## Repair and stripping

Settings are in `[Repair]` and `[Recipes]`.

- **Armour Repair Kit:** crafted at the gear factory (metal 3, fuel 1, 0.6 × the protectors recipe time), no research needed. Each kit restores 100 durability (`DurabilityPerKit`), so heavier armour takes more kits: a Heavy Gunner set (220) takes 2.2 kits from empty. Only part of a kit is used when less is missing.
  - **In the field:** a squad that has been out of a fight for 10 s uses the kits in its hold, or its vehicle's trunk (`FieldRepair`).
  - **At base:** soldiers use kits in a stockroom when they refill there.
  - Kits mend any armour, vanilla included.
- **No merging Arsenal armour:** the game tops up worn armour by using up part of a spare set of the same armour dragged onto the soldier. For Arsenal armour the soldier swaps sets instead, and the worn set goes back to the squad (`NoMergingArsenalArmour`). Worn sets stored in a stockroom still add up there, because the game stores armour as a total amount per type.
- **Strip recipes:** every gun built from another gun plus kits gets an arms factory recipe that takes it apart again, giving back exactly what went in. It takes 15 in-game minutes per kit removed (see Kit times below) and is unlocked with the build. Suppressed kitted guns strip one step at a time: first the suppressor comes off, then the kits. Guns built from raw materials as well (anti-materiel rifles, launchers, minigun, bow) have no strip recipe. The game's sniper rifle strips into a Bolt Rifle and a Scope.
- **Kit times:** fitting kits is quick work next to making a gun, so every recipe that turns a gun plus kits into another gun is timed by its kits: 0.5 h plus 0.5 h per kit, at most 2.5 h (a suppressor: 1 h; red dot, grip and bayonet: 2 h). A build that also takes raw materials is a conversion and takes 2 h more: the Bullpup Rifles' chassis, the CQB USAS-12's drum, the Marksman Heavy MG builds. Taking kits off takes 0.25 h per kit. Hours are for one worker at full efficiency; more workers, mood, power and research change them as for any recipe. They're set in `[Recipes]` (`KitTimes`, `KitFitBaseHours`, `KitFitHoursPerKit`, `KitFitMaxHours`, `ConversionExtraHours`, `KitRemoveHoursPerKit`) and replace these recipes' `CraftTimeMultiplier` and `StripTime`. Making guns, kits and armour keeps its own times.

## Found in the world

Guns and weapon kits can be found; armour can't, it stays behind its research. All chances are in the `[Loot]` config section (`Enabled` turns it all off). Only new loot and newly spawned NPCs are affected; saves aren't re-rolled.

| Where | Chance | What |
|---|---|---|
| Gun stores (the map's gun icon) | 30% per building | one Arsenal gun or weapon kit |
| Buildings with no map icon (houses, flats) | 3% per building | one Arsenal gun or weapon kit |
| Buildings with no map icon | 0.3% per building | an RPG |
| Raiders | 0.5% per raider | an RPG instead of their gun |
| Army soldiers | 30% per soldier | Medic Vest, Sniper Smock or Heavy Gunner armour (equally likely) |
| Army soldiers | 5% / 2% / 1% per soldier | LAW / 20 mm rifle / 90 mm recoilless instead of their gun |

NPCs drop what they carry when killed, by the game's usual odds. Army soldiers are the only source of the LAW, 20 mm and 90 mm outside the workshop.

Odds inside the building pool: melee, Snub Revolver and SMG 4; each weapon kit 3; Magnum Revolver, Operator Rifle, Gun-Halberd, Compound Bow, Grenade Launcher 2; suppressed, CQB and Marksman builds 1; Minigun, both anti-materiel rifles, Revolver Grenade Launcher 0.5. Never in buildings: armour, the repair kit, RPG (own roll), LAW, 20 mm rifles, 90 mm.

## Shooting from buildings

The game keeps a unit inside a building on the building's ground-floor path mesh, and shoots from there, so tracers and the line of fire came from ground level. Arsenal lifts the point a unit shoots from to a window on the building's **upper half**: the top floor of a two-floor house, floors 6 to 10 of a ten-floor block. Each unit gets its own floor, so a squad spreads over a few. The line of fire is checked from up there (a unit can now shoot over a car or a low wall), tracers start there, and rockets and grenades leave from there. This applies to every unit inside a building, bandits too. Leaving the building puts the point back.

Floors are counted from the building's height: 3 m each, shooting 1.5 m above the floor, at most 30 m up and always 1 m under the roof (placeholders). `[Buildings] ShootFromUpperFloors`, `FloorHeight`, `WindowHeight`, `MaxShootingHeight`. A lifted shot ignores the unit's own building walls on the way out (the game only does that on the way back).

**With the High Ground mod:** High Ground does the same (its ElevatedFiring: the second-from-top floor, plus a range bonus in tall buildings). Both together would stack the lifts and leave units shooting from mid-air after they walk out, so while High Ground's `[ElevatedFiring] Enabled` is on, Arsenal leaves the shooting height to it (the log says so once). Aiming lasers still leave the wall at whichever floor the unit shoots from. High Ground's range bonus is by gun type and treats every Arsenal gun as a plain one (×1).

## Wind turbines at night

A safety net, which changes nothing in the current game. At sunset the game switches off every power source whose data says it runs on the sun. Arsenal makes sure a wind turbine is never caught by that rule, and runs on the game's wind formula day and night (12 m/s of wind = 100%). Both turbines are in fact flagged as wind-powered (the log says so once per type), so the rule never applies to them.

A turbine reading 0 at night is the grid, not the turbine: the game produces only what the grid's buildings consume right now (there's no grid storage). With nothing drawing power at night, every provider sits at 0, and the panel's "Maximum Efficiency" is what it could deliver. `[Electricity] WindTurbinesAtNight = false` turns the safety net off.

## Towers and gates

A tower's or gate's weapon list also shows the Arsenal guns in your stockrooms (and any the structure already holds or uses). Workers bring the chosen gun like a vanilla one. Not listed: melee weapons, the Compound Bow (no ammo) and the LAW (a tower would never use it up). From a tower, guns fire with their plain stats: soldier perks, spin-up and launcher direct hits don't apply; launcher rounds still explode.

### Sentry Gun

A heavy machine gun on an automated mount, for towers and gates only, so you can defend with fewer guards. Built at the arms factory from a heavy MG, a Scope (its camera box), a Bipod (its tripod), 4 metal and 3 electronics, after **Automated Defences**.

- Choose it in a tower's or gate's weapon list. Sentries are installed straight from the stockrooms, one a second, up to the structure's number of guard posts (`[Weapon.SentryGun] MaxPerStructure` lowers that). Choosing another weapon sends them back.
- Each installed sentry fires on its own, day and night, about as fast as one guard on a heavy MG (160 damage up close, 90 reach), with ammo from the stockrooms. No guards needed.
- Guards in a sentry tower don't add fire; they only fire the tower's basic weapon until a sentry is installed.
- **Electricity:** sentries run on the colony's power, like the searchlight tower. A tower or gate set to a sentry joins the grid of an electric pole in reach (the game draws the cable; build a pole nearby if there's none). Each installed sentry draws `PowerDraw` searchlights (1 = the game's searchlight tower; Sentry Gun 1, GAU-8 3, both placeholders), shown in the grid's consumption.
  - Short of power, the grid gives every consumer the same share, and the sentries fire that much slower (at half the power, half as often; the GAU-8's spin-up too).
  - With no power (no pole in reach, nothing generating, or under 5 % of its draw), sentries don't fire and their lasers go dark. The guards hold fire as before, so an unpowered sentry tower is silent: power it or pick another weapon.
  - A tower off the grid looks for a pole every 5 s, so one built later connects it.
  - **Standby:** with no enemy in sight, sentries draw only `StandbyPower` of their power (0.25, a placeholder; at least 0.05, so the camera keeps watching). The first sight of an enemy wakes them to full power, and they go back on standby `StandbyAfterSeconds` after the last one (10 game seconds, about 20 in-game minutes; a placeholder).
  - **Where to see it:** a sentry's tooltip gives what one draws fighting and on standby, next to the searchlight tower's draw. A tower or gate with sentries shows a line beside its weapon list: what they get and need now, standby or fighting, in red with no power. Sentry Control's panel adds what all sentries draw now and with all fighting. All in the game's own power units, as on the grid's panels.
  - `[Weapon.SentryGun] NeedsElectricity = false` turns this off.
- Soldiers can't use it: it stays in a squad's hold as cargo, and is never found in the world.
- Raiders don't single out an unmanned tower for shooting them, though the infected go for any tower that's firing.
- Each installed sentry has its own orange targeting laser, shown by day and night: a gate's lasers come from both its towers, and extra lasers pick out other members of the target's group. Towers and gates without sentries whose guards use a gun with a laser (tactical grip) show one laser per guard, under the `[Lasers]` rules. A laser swings from target to target, and between them (and for 10 s after the fight) rests on the ground 30 m out, swaying (`[Weapon.SentryGun] AimingLaser`, `AimingLaserColor`; width from `[Lasers] BeamWidth`).

### GAU-8 Sentry

A seven-barrel 30 mm rotary cannon on the same kind of automated mount. Built from a Minigun, a Scope (its camera box), a Bipod (its tripod legs), 13 metal and 5 electronics, after the Launchers research (the Minigun itself needs Automated Defences). It works like the Sentry Gun, with these differences:

- It takes **two guard posts** per sentry, so a tower with one post can't mount it.
- It draws 3 searchlights of electricity per sentry (`[Weapon.GauSentry] PowerDraw`); see the Sentry Gun's electricity rules.
- From idle the barrels spin up (0.8 s), then each burst (`Shared/gau-8.mp3`) streams 100 small, fast shells (the mortar's round at 30 % size, 150 m/s) over 1.8 s from the middle of the tower top (on a gate, the two towers take turns), straight at the target (`LaunchAngle` = degrees of bend above the line, 0.5), landing up to 6 m around it. Their explosions are a third of the usual size (`ExplosionEffectSize`, looks only). The burst's 2700 damage is shared among its shells (27 each, 2.5 m blasts). One burst every 3.3 s; reach 117.
- Between bursts the barrels keep turning (`Shared/gau8_spin.ogg`, a little lower); with nothing left to shoot they spin down (`Shared/gatling_spin_out.mp3`). Impacts play `Shared/gau8_impact.mp3` (a ~1.4 s rain of hits with a fading tail; pitch ±12 %, volume 70-100 % each time), a new one every second (`ImpactSoundInterval`) for as long as shells land, so each starts before the last fades and long firing sounds unbroken. Shell size: `RoundSize`.
- It uses 2 tank shells (the mortar's ammo) per burst, from the stockrooms.
- It's a dumb machine: its shells follow the game's friendly fire rules like any explosion. Towers and walls outside the zone get hit, and with friendly fire on, so does everything else of yours. But each shell does only 20% of the game's blast damage to your things (`FriendlyDamage`): the game gives every shell its full blast damage against whatever it hits, so at 100% one burst would flatten its own tower. They leave no craters.
- Safe zone: it never targets anything within 20 m of its tower or gate, or of either tower of a gate (`SafeDistance`), and no shell lands inside that ring: one that would is moved out to its edge. It picks the nearest hostile group beyond the ring.
- Red targeting laser (the Sentry Gun's is orange).
- Frame rate: only 10 shells a burst show the explosion effect (`[Weapon.GauSentry] ExplosionEffectsPerBurst`); the rest deal their damage without it. `RoundsPerBurst` (1-150) cuts the number of shells in the air, keeping the burst's damage. `Craters` turns craters on. The sounds, spin-up time, burst length and the cooling spin's pitch are in the same section.

### Sentry Control

A building whose staff operate the sentries (Sentry Gun and GAU-8). It uses the game's repairman building model and is listed next to it in the build menu. It's unlocked by **Automated Defences** (`[SentryControl] UnlockedBy`).

- Each operator at work mans 6 sentries at a time (`SentriesPerOperator`). A Sentry Control takes at least 2 operators however small its building (`MinOperators`); a bigger building takes more, as the game sizes any workplace. An existing one gets the new room on loading; raise its workers with +. All Sentry Control buildings share one pool.
- Operators follow the fight: a sentry tower that opens fire takes operators for as many of its sentries as it can, up to what's free. It keeps them until 5 s after its last shot (`HoldSeconds`, placeholder), then they're free for another tower. A tower with fewer operators than sentries fires with only the manned ones.
- A sentry with no free operator doesn't fire. With no operator at work anywhere, every sentry is dead and its laser dark, just as without power. **An existing save's sentries go silent until a Sentry Control is built and staffed.**
- Its panel shows the count, for example "3 at work, manning 8 of 12 sentries (14 installed)". Its map icon shows the share of operators busy.
- It draws power for its staff the way the game's own buildings do, and its panel has the game's power-source picker.
- Operators work day and night, like guards and searchlight crews, and don't tire: they stay at their screens until reassigned (the game sends any tired worker but a guard home to rest, so tiring made them walk out and back all the time).
- Under the hood it runs the game's weather-station job with forecasting switched off. That way its staff, saving and power are handled by the game itself. Its staff don't count as meteorologists and don't advance the forecast. They show as scientists in the worker lists.
- Map warnings: a tower or gate with sentries installed doesn't show the "no guards" warning (its sentries hold the posts) unless no operator is at work; without power it shows a lightning bolt instead of its icon. Its power cable runs to the roof of the nearer tower.
- Its panel names silent towers and why (no power, out of ammo, waiting for an operator, no clear shot), and the log notes each tower's change ("Sentries at ...: silent: no power").
- `[SentryControl] NeedsOperators = false` lets sentries work on their own, and leaves the building out (after a restart).
- Art: `icons/SentryControl.png` (menu and map icon) and `icons/SentryControl_concept.png` (the building's picture, 1024×576). Until they exist, it shows the repairman building's art.

## Resource lists at the top

Arsenal items sit in the game's resource lists at the top of the screen, next to the item they're based on. Arsenal's materials (Electronics, the weapon kits and the Armour Repair Kit) are listed with the **Materials**, show even at 0 and count in its total. When a list opens on hover, other Arsenal items you have none of are left out (vanilla items show as in the game), and a list longer than 12 rows wraps into more columns. `[Interface] TopBarHideEmptyArsenalItems` and `TopBarRows` (0 = one column, as in the game) change this.

## Heavy Gunner and exoskeletons

The ghillie's opposite: armour for standing in the open with the heaviest guns. Heavy Gunner armour is crafted at the gear factory after **Night Optics**. The **Powered Exoskeleton** research comes after Night Optics. It unlocks two upgrades: the Heavy Gunner Exoskeleton, made from a Heavy Gunner set, and the EOD Exoskeleton, made from an EOD suit. Settings are in `[Gear.HeavyGunnerArmor]` and `[Gear.PoweredExoskeleton]`.

| | Heavy Gunner | Heavy Gunner Exoskeleton |
|---|---|---|
| Ranged / melee / durability / slowdown | 0.95 / 0.75 / 220 / 20% | 0.95 / 0.8 / 260 / 20% |
| Weapon's slowdown | full | half (`WeaponLoadCut` 0.5) |
| Melee damage | – | +50% (`MeleeDamageBonus`) |
| Draws fire (`DrawFire`) | 15 m | 20 m |
| Damage in building fights (`IndoorDamagePenalty`) | -25% | -10% |
| Cost | metal 12, fuel 3, electronics 3 | Heavy Gunner + metal 8, electronics 6, fuel 2 |

Both have:
- **Support harness:**
  - +15% minigun damage, because more of each burst lands (`RotaryDamageBonus`). The spin-up stays 0.5 s, timed to the sound;
  - heavy weapons (`HeavyWeapon` on a weapon: anti-materiel rifles, 20 mm rifles, RPG, LAW, grenade launchers): half the blast scatter (`HeavyWeaponScatterCut`) and 15% less time between shots (`HeavyWeaponRecoveryBonus`).
- **Loud:** enemies picking a target treat the wearer as that many metres closer than it is, so it draws their fire. No camouflage.
- **Night optics, as on the Operator:** squad night vision 1.0, +20% ranged damage at night, no flashlight, an aiming laser.
- **Clumsy indoors:** less damage in fights inside buildings (`IndoorDamagePenalty`, see the table), day and night.
- No ammo-capacity bonus: the minigun's ammo use is meant to limit it.

Slowdown with a minigun (45%): Heavy Gunner 1 - (0.2 + 0.45) = 35% speed; exoskeleton 1 - (0.2 + 0.225) = 57.5%.

The game never rolls to hit on a direct attack, so "accuracy" can't be a hit-chance bonus. The harness gives tighter blasts, faster follow-up shots and minigun damage instead. Older hit-chance settings (`HitChanceBonus`, `NightHitChanceBonus`) have no effect in this game version.

### EOD Exoskeleton

`[Gear.EodExoskeleton]`. An EOD suit in a powered frame. The frame carries the suit's weight, not the weapon's.
- Protection 0.85 / 0.95 / 280, blocks 75% of explosion damage (EOD 0.85 / 0.95 / 260 / 75%).
- Slowdown 17.5%, half the EOD suit's 35%.
- Night vision 1.0, no flashlight, an aiming laser. No night damage bonus and no harness perks.
- Like the Heavy Gunner Exoskeleton: +50% melee damage, draws fire 20 m, -10% damage in building fights.
- Cost: EOD Suit + metal 8, electronics 6, fuel 2.

## Compound Bow

Crafted at the tool factory after the short **Archery** research, which is added after the research that unlocks the polearm.
- 40 damage close up and 16 at range (the bow does 20 / 8), reach 60, hit chance 0.55.
- No ammunition, like the bow. Silent: hits don't give the squad away.

## Anti-materiel rifles (.50 calibre)

Crafted at the arms factory after the **Anti-Materiel Rifles** research, which comes after **Gunsmithing**: both rifles are built with a Scope and a Bipod. Once settled on the bipod (2 s in position) they do +15% damage. Both use `Shared/50cal_shot.mp3`, can't be suppressed, and have these special settings:
- `ArmourPiercing`: the target's armour never stops their hits;
- `StructureDamageMultiplier` (3×): extra damage against walls, barricades, gates and buildings;
- **APHE rounds** (`ExplosionRadius` 1.5 m, `ExplosionDamage` 120 long / 100 short, silent): after the penetrating hit, a very small blast at the target. It uses the launchers' mechanism and still uses ordinary ammo.

How the bonuses meet the blast:
- `StructureDamageMultiplier` and the game's own structure bonuses only multiply the penetrating hit.
- The blast is the game's area damage: each thing in it takes damage by distance from the centre, until the blast's damage (120) is used up. Nothing multiplies it, so there's no double-dip.
- The target is inside the blast, so it takes the hit and then part of the blast.
- Vehicles aren't structures, so they get neither multiplier: only the hit, and the blast.

| | Long (Anti-Materiel Rifle) | Short (Anti-Materiel Carbine) | Vanilla sniper |
|---|---|---|---|
| Damage close / far | 240 / 80 | 204 / 68 | 120 / 40 |
| Reach | 154 | 115 | 110 |
| Fires every | 5 s | 4.3 s | 4.5 s |
| Hit chance | 0.5 | 0.45 | 0.4 |
| Ammo per shot | 5 | 5 | 2 |
| Slows squad | 20% | 10% | 0% |
| From a vehicle | no | yes | yes |
| Cost | wood 1, metal 10, Scope, Bipod | wood 1, metal 9, Scope, Bipod | wood 1, metal 7 |

## 20 mm Rifle

Unlocked by the **Anti-Materiel Rifles** research and made at the arms factory. Its rounds are small high-explosive shells, fired as visible rounds like the launchers' (a flat streak at 720 m/s, `ProjectileSpeed`; launched at 0.5°, `LaunchAngle`). A round that lands within 2.5 m of its target hits it, then sets off a 3 m blast (damage 250). The blast plays no explosion sound of its own, because `Shared/20mm.mp3` already carries the bang. That recording holds two shots, and each attack plays one.

| | 20 mm Rifle | Marksman 20 mm Rifle |
|---|---|---|
| Direct hit | 300 close / 100 far | same |
| Reach | 160 | 192 |
| Fires every | 6 s | 6.7 s |
| Hit chance | 0.55 (its own bipod) | 0.65 (+ scope) |
| Ammo | tank shells, 9 carried | same |
| Slows squad | 30% | 30% |
| Cost | wood 1, metal 13, electronics 1, Bipod | 20 mm Rifle + Scope |

- **Armour and structures:** armour-piercing, and ×4 damage to walls, gates and buildings.
- **No vehicles:** it can't be fired from a vehicle.
- **Weapon choice:** low choice priority, like the launchers.

Hits and kills by Arsenal's explosive weapons now give the shooter experience and count as fighting: APHE rifles on the hit, and the 20 mm, RPG, LAW and 90 mm on the direct hit when their round lands. The game skips that for weapons that explode on hit. A blast on its own (a near miss, a grenade) still gives none.

## Launchers

Unlocked by the **Launchers** research, added after **Gunsmithing**, because the launchers are built with its kits. If Gunsmithing can't be found, it goes after the research that unlocks the mortar. All five are made at the arms factory. Each fires a visible round, the mortar's projectile re-tuned, that explodes where it lands.

| | RPG | LAW | 90 mm Recoilless | Grenade Launcher | Revolver Grenade Launcher |
|---|---|---|---|---|---|
| Direct hit | 180 | 150 | 240 | 56 | 56 |
| Blast radius / damage | 10 m / 1200 | 8 m / 900 | 12 m / 1600 | 6 m / 400 | 6 m / 400 |
| Reach | 110 | 99 | 149 | 85 | 85 |
| Fires every | 8.2 s | once | 12.9 s | 3 s | 1.5 s |
| Ammo | tank shells, 6 carried | none: thrown away after one shot | tank shells, 4 | tank shells, 12 | tank shells, 24 |
| Round | rocket, 120 m/s (`ProjectileSpeed`), launched at 2° (`LaunchAngle`), smoke trail | rocket, 100 m/s, 2°, smoke trail | shell, 250 m/s, 1.5° | grenade, lobbed at 20° | same |
| Slows squad | 15% | 5% | 30% | 0% | 10% |
| From a vehicle | no | no | no | no | no |
| Cost | wood 1, metal 6, Red Dot, Tactical Grip | metal 3, fuel 2 | wood 1, metal 14, electronics 1, Scope, Bipod | wood 1, metal 3, Red Dot, Tactical Grip | wood 1, metal 7, Red Dot, Tactical Grip |

- **LAW, a squad item:** LAWs ride in the squad's hold (or vehicle trunk), like grenades, not in a soldier's hands. While the squad has any, its panel shows a **Fire LAW** button next to Throw grenade. Click it, then click the ground: the squad moves into reach if needed, one soldier fires one LAW at that spot (blast only, there's no locked target), and that LAW is used up. Right-click cancels. A soldier waits 3 s of game time (`SquadCooldownSeconds`) before firing another, so the next one goes to someone else. Not on expeditions, and not from a vehicle. `[Weapon.Law] SquadItem = false` (then restart) makes it a gun again. Army soldiers still carry it as their gun; picked up, it goes in the hold. A soldier still holding a LAW from an older save fires it once as before.
- **90 mm set-up:** the 90 mm is the launcher you set up for; the RPG is the one you carry around.
  - It is set up once the gunner has held its position on its heavy bipod (within 2 m) for 3 s (`SetUpTime`). Then its blast scatter is 0.04 × distance.
  - Fired without being set up, the scatter is ×3 (`UnsetScatterMultiplier`).
  - Aim time (`AimTime` 2.5 s): before every shot the gunner aims first. That's time to move the squad or pick another target, which cancels the shot. It uses the minigun's spin-up code, but every shot is aimed again.
  - Targeting laser: it shows the target the gunner is locked onto, by day too (`AimingLaserInDaylight`), whatever `[Lasers] NightOnly` says. It's red (`AimingLaserColor` FF2A2A), so it stands out from the green aiming lasers.
  - It is checked as it fires, like the Sniper Smock's steady aim.

- **Hitting, rockets and shells:** the RPG, LAW and 90 mm (and the 20 mm rifles) fire their round almost flat, at their own speed whatever the distance.
  - The round flies to where the target will be (the game's own lead for moving targets), up to `BlastScatter` × distance off.
  - If the target is within 2.5 m of where it lands, it takes the direct hit; a building always does. Then the blast goes off.
  - They fire their round at any range past the safety distance. The game would only fire a round past the weapon's 30 m close range, and make a plain hit with no blast closer in.
- **Clear shot needed:** the game lets any weapon that fires a projectile (the mortar) shoot through buildings. Arsenal's flat-firing ones (RPG, LAW, 90 mm, both 20 mm rifles and the GAU-8 Sentry) get the ordinary gun check back: a building in the way blocks the shot, from a soldier or a tower, and the squad moves until it has a clear line, like riflemen do. The target's own building doesn't count, and a rooftop sentry ignores the building it stands on. The grenade launchers lob over buildings as before. `[Launchers] DirectFireNeedsClearShot = false` restores the game's rule.
- **Buildings in the flight path (`[Shells]`):** the game flies a round along a fixed curve to the point it aimed at and lets it pass through anything, so a shot led to where a moving target will be could sail through a corner the target ran behind.
  - Rounds from all five launchers, the 20 mm rifles and the GAU-8 Sentry now burst on the first building in their way. The blast goes off against the wall, with no crater, and the target only takes the direct hit if the round reaches it.
  - The building the shooter is in, and the one the round was aimed at or into, don't count.
  - Only buildings stop a round. The game fires rounds from the shooter's feet, so the ground and roads would catch every flat shot, and the player's own walls, gates and towers are left out on purpose.
  - Cost: the curve is fixed at launch, so it is traced once then (up to 20 raycasts, one per 5 m of flight) and never again in flight. A full GAU-8 burst costs a few raycasts a frame.
  - `HitBuildingsInFlight = false` restores the game's rule. `GameMortarHitsBuildings` (off) does the same for the game's own mortar, which it balances as indirect fire over cover.
- **Arming distance:** a round from a hand-held launcher (all five and the 20 mm rifles) arms after `ArmingDistance` = 10 m of flight. One that strikes anything closer, a wall or its target, is a dud: no blast and no crater, and only `DudDamage` = 25% of the direct hit to what it struck. The safety distance already keeps soldiers from firing at targets that close, so in practice this catches rounds that hit a wall next to the shooter. The GAU-8 Sentry is always armed. `ArmingDistance = 0` turns it off.
- **Smoke trail:** the RPG and LAW rockets leave a grey smoke trail with a bright exhaust at its head (`SmokeTrail`). It lingers for 1.5 s after the rocket lands, then fades. The 90 mm, 20 mm and grenades keep the mortar round's own trail.
- **Hitting, grenades:** the grenade launchers fire the mortar's projectile, re-tuned to a grenade.
  - It flies a visible arc: about 2.5 s to the end of the 85 m reach.
  - It explodes where it lands, up to `BlastScatter` × reach from the aim point.
  - Squads can be ordered to fire at a spot on the ground with the mortar's cursor.
  - Inside 10 m the safety rule applies (see below).
  - The game never fires arcing rounds from vehicles.
- **Blast damage:** the game shares a blast's damage out among everything inside it, nearest first, so a bigger number means more targets hurt.
- **Craters** appear when the blast goes off.
- **Safety rule, everything that explodes** (launchers, 20 mm, APHE anti-materiel rifles, 90 mm): never fired at a target closer than `SafeDistance`, which defaults to 1.5 × the blast radius and at least 10 m. Inside that, the soldier uses their melee weapon instead.

  | Weapon | Blast radius | Safe distance |
  |---|---|---|
  | APHE rifles, 20 mm rifles | 1.5 m, 3 m | 10 m |
  | Grenade launchers | 6 m | 10 m |
  | LAW | 8 m | 12 m |
  | RPG | 10 m | 15 m |
  | 90 mm | 12 m | 18 m |

  Because the game measures attack range from the weapon in use, a soldier inside the safe distance may step in to melee rather than wait. Vanilla gunners do the same, but only once an enemy is within their melee weapon's reach.
- **Guns with no ammo (LAW, Compound Bow):** the game gives a soldier with an empty magazine their melee weapon, even when the gun needs no ammo, and shows it red in the squad panel. Arsenal fixes both, for its own guns only.
- **Armour and structures:** all five are armour-piercing. The rockets also do ×3 damage to walls, gates and buildings, and the 90 mm ×4.
- **Sights:** the RPG and both grenade launchers have a built-in red dot and foregrip (no laser). The 90 mm has a long scope and a heavy bipod.
- **Weapon choice:** their low choice priority (like the mortar) means squads don't swap their rifles for them on their own.
- **Models:** the RPG, LAW and 90 mm are held in the rifle pose, with the mortar's tube as the model (`ModelLooksLike`).
- **Launch sounds:**
  - the RPG plays one of the three launches `Shared/launch_01-03.mp3`; the 90 mm plays a cannon shot, `Shared/cannon.mp3`;
  - the LAW plays the launch part of `Shared/launch_and_explosion.mp3`;
  - the grenade launchers play `Shared/grenade_thump.mp3`.
- **Blast sound:** `Shared/explosion.mp3` (`[Sound] LauncherExplosionFiles`).

## Revolvers

Six-shot revolvers, made next to the pistol. Pistol for scale: 35 damage up close, reach 50, a shot every 1.7 s.

| Revolver | Damage | Reach | Fire rate | Hit chance | Research | Recipe | Sound |
|---|---|---|---|---|---|---|---|
| Snub Revolver | ×1.3 | ×0.8 (40) | ×0.85 | — | none | metal 2 | `Shared/handgun_shot.mp3` |
| Magnum Revolver | ×1.9 | ×1.1 (55) | ×0.7 | +0.05 | pistol | wood 1, metal 4 | `Shared/heavier_handgun_shot.mp3` |
| Marksman Revolver | magnum | magnum ×1.3 (71.5) | magnum ×0.9 | magnum +0.15 | Optics | Magnum Revolver + Scope | as magnum |

- Revolvers take no suppressor: gas escapes at the cylinder, so real ones barely quieten.

## Electronics

The game has an Electronics item but nothing makes it, so Arsenal adds a recipe at the **Tool Factory** (unlocked with it): metal 1 + fuel 1, 1.2× the polearm's crafting time. Traders don't stock it, but scavenged buildings can hold some (`[Loot]` section): electronics, computer and phone stores 80% (1 to 3), labs, tool shops, warehouses and garages 35% (1 or 2), other shops 10% (1), houses 12% (1). Electronics go into sights, lasers, powered armour and the sentry guns. Change it in `[Item.Electronics]`. It's listed and counted with the **Materials** at the top of the screen (see Resource lists at the top).

## Gunsmith

The **Gunsmith** is a building of its own, listed next to the arms factory and unlocked with the **Suppressors** research. It's a copy of the arms factory: same size rules, workers and 3D model, with its own icon and picture. The arms factory keeps the guns made from raw materials, plus ammunition. Any recipe that uses a gun or a kit moves to the Gunsmith, along with the kits themselves and the strip recipes. That includes the Sniper Rifle, which is a Bolt Rifle plus a Scope.

- An arms factory saved while making a recipe that moved now makes nothing until you pick a recipe.
- `[Gunsmith] Enabled = false` keeps everything in the arms factory (takes effect on restart). `UnlockedBy` names the research.
- **Garage screen:** the Gunsmith's panel shows a row of buttons above its recipes: **Kits** first, then one per base gun (Pistol, Assault Rifle, Bolt Rifle...). Click a gun and the list shows only its builds. Two tabs above the guns split the work: **Fit kits** (the kitted versions, and the kits themselves under Kits) and **Remove kits** (the strip recipes; Kits and guns with nothing to strip are left out there). A kitted build counts under the gun it starts from, following "made from" back (a suppressed Marksman Rifle sits under the Bolt Rifle). The rows are the game's own, so click, Shift-click (all Gunsmiths), locked recipes and progress work as usual. "Make nothing" is listed under every gun. Hovering a button names it; a gun with nothing researched yet is dimmed. Each Gunsmith remembers the gun and tab it showed last (until the game restarts) and otherwise opens on the gun and tab of the recipe it's working on. `[Gunsmith] GarageScreen = false` gives back the one long list. Buttons are 40 px, 8 to a row. `DumpScreenLayout` (off) writes `BepInEx/Arsenal_ui_dump.txt`, for mod development only.
- **Art:** `icons/Gunsmith.png` (menu and map icon) and `icons/Gunsmith_concept.png` (the building's picture, 1024×576 like the game's) replace the arms factory's. Sources in `art/icons_src/`.

## Weapon kits

Kits are made at the **Gunsmith** (see above) and fitted there, in 30% of the gun's crafting time. The Suppressor needs **Suppressors**; the Red Dot and Scope need **Optics**; the Tactical Grip, Bayonet and Bipod need **Gunsmithing**. Each gun can be built one of two ways, and each build also comes suppressed.

| Kit | Cost | Part of |
|---|---|---|
| Red Dot Sight | metal 1, electronics 1 | CQB |
| Tactical Grip (laser) | metal 1, wood 1, electronics 1 | CQB |
| Bayonet | metal 1 | CQB build of the shotgun, assault rifle, Operator Rifle and Bolt Rifle |
| Scope | metal 1, electronics 1 | every Marksman build, Marksman Revolver, Marksman 20 mm, both anti-materiel rifles, 90 mm; Bolt Rifle → sniper rifle |
| Bipod | metal 1 | Marksman assault rifle, sniper and Operator Rifle; both anti-materiel rifles; 20 mm Rifle; 90 mm |
| Suppressor | metal 2 | the suppressed version of any build |

- **CQB** (pistol, SMG, shotgun, assault rifle, Operator Rifle, Bolt Rifle):
  - +15% fire rate and +0.10 hit chance;
  - the always-hit range up close is 25% longer, capped at 80% of the reach (`CloseRangeMultiplier`);
  - aiming laser, and +0.10 hit chance at night;
  - enemies in a building fight can't strike back for 2 s (`BuildingClearingEnemyDelay`);
  - with a bayonet, the soldier stabs in melee (64 damage, polearm reach) instead of using their basic melee weapon.
- **Marksman** (assault rifle, sniper, Operator Rifle): Scope + Bipod.
  - Scope: +20% reach, 10% slower fire.
  - Bipod: +15% damage once the soldier has held its position (within 2 m) for 2 s (`SetUpTime`, `SetUpDamageBonus`). Checked as it fires, like the Sniper Smock's steady aim.
  - The Marksman assault rifle also takes a Tactical Grip, as on its icon. It gets an aiming laser and keeps the plain rifle's fire rate.
- **Bipods elsewhere:** the anti-materiel rifles and both 20 mm rifles also get the bipod's +15% once set up. The 20 mm's bipod is built in; the AMRs are made with a Bipod kit. The 90 mm's heavy bipod is its set-up mechanic (see Launchers).
- **Kits in recipes follow the icons**, and the gun's own cost is lowered by the kit's raw cost:
  - RPG and both grenade launchers: Red Dot + Tactical Grip (the handle). The grip's laser isn't used on them.
  - Minigun and Compound Bow: Red Dot.
  - 20 mm Rifle: Bipod.
  - The Red Dot needs **Optics**, so the bow can't be made before it, even though its own recipe unlocks earlier.
- Kits on each build follow its icon. The Marksman shotgun, Marksman revolver and Marksman 20 mm take a Scope only.
- Hit-chance numbers have no effect: the game never rolls to hit on a direct attack.
- **Marksman Shotgun** (slugs, Scope only): its own numbers instead.
  - Damage: 105 up close (buckshot 140), 52 at the end of the reach (buckshot 20).
  - Reach 75, like the assault rifle (shotgun 50).
  - Hit chance 0.75 (buckshot 0.9), and 10% slower fire.
  - `FarDamageMultiplier` sets how much punch the slug keeps at range.
- A suppressed build has two recipes: build + Suppressor (`CraftCost`), or the suppressed gun + the kits (`AltCraftCost`).
- The CQB builds and the Marksman sniper keep the item IDs of 0.9.0's "Tactical" versions, so saves still load.

### The bolt-action family

Every gun in it is the plain **Bolt Rifle** plus the kits its art shows. The game's sniper rifle is the Bolt Rifle with a Scope, and it's drawn with the family's art (`[Interface] BoltRifleArtForSniperRifle`).

| Gun | Kits | Made from | Notes |
|---|---|---|---|
| Bolt Rifle (new) | none | wood 1, metal 6 | sniper damage (120 / 40), reach 82.5 (sniper 110). Unlocks with the sniper rifle |
| Suppressed Bolt Rifle (new) | Suppressor | Bolt Rifle + Suppressor | |
| Sniper Rifle (vanilla) | Scope | Bolt Rifle + Scope (Optics); `[Recipes] SniperRifleFromBoltRifle` off brings back the game's wood + metal recipe | |
| Suppressed Sniper Rifle | Scope, Suppressor | sniper + Suppressor, or Suppressed Bolt Rifle + Scope | |
| Marksman Sniper Rifle | Scope, Bipod | Bolt Rifle + Scope + Bipod, or sniper + Bipod | extended magazine: back to the sniper's fire rate (0.9 × 1.1); polymer chassis: set up on the bipod in 1.5 s (others 2 s) |
| Suppressed Marksman Sniper | Scope, Bipod, Suppressor | Marksman + Suppressor, or Suppressed Sniper + Bipod | same |
| CQB Bolt Rifle (new) | Red Dot, Tactical Grip, Bayonet | Bolt Rifle + kits | CQB traits; extended magazine: fire rate 1.15 × 1.1 |
| Suppressed CQB Bolt Rifle (new) | the same, integrally suppressed | CQB Bolt Rifle + Suppressor, or Suppressed Bolt Rifle + kits | same |

The extended magazine and polymer chassis are part of those builds: they need no kit of their own.

### Bullpup Rifle

The ultimate CQB gun: an assault rifle's action rebuilt into a bullpup stock, full-length barrel in a short gun. It's a CQB build from the start, made at the arms factory after **Gunsmithing**.

| | Bullpup Rifle | Marksman Bullpup Rifle |
|---|---|---|
| Made from | Assault Rifle + Red Dot + Tactical Grip + metal 2 (the chassis), 0.5 × the assault rifle's time | Bullpup Rifle + Scope (low-power variable) + Bipod (bipod grip), 30% of the Bullpup's time |
| Damage | 45 (×1) | 45 |
| Fire rate | ×1.25: every 0.8 s, 56 damage/s, the best squad gun up close | the same: the low-power scope doesn't slow it |
| Reach | 75 | 90 (×1.2) |
| Always-hit range up close | 60 (the CQB ×1.25) | 60 |
| CQB traits | aiming laser, +0.10 hit chance at night, enemies in a building react **3 s** later (other CQB builds: 2 s) | all of them |
| Marksman traits | – | +15% damage once settled on the bipod (2 s) |
| Priority | 10: soldiers pick it over every other gun | 11 |
| Bayonet | no | no |

- Each comes suppressed: the gun + a Suppressor, or the suppressed version one step down + the kits (the Suppressed Bullpup can also be rebuilt from a Suppressed Assault Rifle).
- The Bullpup has no strip recipe (metal goes into its chassis). The Marksman Bullpup strips back to the Bullpup, Scope and Bipod.
- Rare finds in gun stores and houses.
- Sounds: the assault rifle's, and the suppressed assault rifle's for the suppressed versions, until it gets its own (`sounds/BullpupRifle/`).

### USAS-12

A fully automatic 12-gauge shotgun on a magazine, made at the arms factory after **Gunsmithing**. Every attack is a **5-shell burst** at the USAS-12's real 360 rounds a minute (five shots and flashes over 0.83 s), so the 10-round magazine is two bursts. Then the soldier changes the magazine and doesn't attack at all meanwhile.

| | USAS-12 | CQB USAS-12 |
|---|---|---|
| Made from | wood 1, metal 7 (shotgun + 2 for the automatic action), 1.4 × the shotgun's time | USAS-12 + Red Dot + Tactical Grip + Bayonet + metal 2 (the drum), 40% of the USAS-12's time |
| Burst | 5 shells: 308 damage close / 44 far (×2.2 the shotgun's single shot), 15 ammo | the same |
| Bursts | every 1.2 s | every 1.04 s |
| Magazine | 10 shells (2 bursts), 5 s to change | 20-shell drum (4 bursts), 6 s to change |
| Damage per second | ~250 while firing, ~83 over a full cycle (shotgun 78) | ~121 over a full cycle |
| Hit chance (one roll per burst) | 0.9 | 1.0 |
| Reach | 50 | 50 |
| CQB traits | – | always-hit range ×1.25, aiming laser, +0.10 hit chance at night, enemies in a building react 2 s later, bayonet in melee (no stabbing mid-reload) |
| Slows the squad | 5% | 5% |
| Priority | 6 | 7 |

- Settings in `[Weapon.Usas12]` / `[Weapon.CqbUsas12]`: `RoundsPerAttack`, `CyclicRate`, `GunRoundsPerReload` (in rounds), `GunReloadTime`. Damage and ammo multipliers are for the whole burst. Each soldier counts their own shells.
- No suppressed versions and no strip recipe for the CQB build (metal goes into the drum).
- Found in gun stores and houses (the CQB build rarely).
- Sounds: `sounds/Shared/usas12_01.mp3` and `usas12_02.mp3`, one per shell, picked at random.

### Marksman Heavy MG

The game's heavy MG with a scope, on a tripod. Made from a heavy MG + Scope + Bipod + 2 metal (a third leg), after Gunsmithing. The game's heavy MG is drawn with Arsenal's art to match (`[Interface] NewArtForHeavyMG`).

| | Heavy MG | Marksman Heavy MG |
|---|---|---|
| Reach | 90 | 112 (×1.25) |
| Hit chance | 0.4 | 0.5 |
| Fire rate | 1 burst/s | ×0.9 |
| Set up on the tripod | — | +20% damage after 2.5 s in position |
| Squad slow-down | 0.3 | 0.4 |
| Squad priority | 8 | 9 |

The Operator Rifle is a barebones AR-15: 34 / 11 damage, 82.5 reach, 94% of the assault rifle's damage per second. It's unlocked by Gunsmithing.

A save that contains Arsenal items or research needs Arsenal installed to load cleanly.

---

# For developers

The mod is a BepInEx 5 mod in two parts:

| File | Installs to | Job |
|---|---|---|
| `Arsenal.Patcher.dll` | `BepInEx/patchers` | Adds Arsenal's IDs to the game's `ResourceID` (items) and `ResearchID` (research) enums before the game loads |
| `Arsenal.dll` | `BepInEx/plugins/Arsenal` | Creates the items, research, crafting recipes, names and visuals |

## Build

```
dotnet build src/Arsenal.Patcher -c Release
dotnet build src/Arsenal -c Release
```

Each build copies its DLL into the game's BepInEx folder. Set `GameDir` in `Directory.Build.props` if the game is installed somewhere else. Pass `-p:DeployToGame=false` to build without copying.

## Adding an item

1. Add its ID to `src/Shared/ArsenalIds.cs`. Never rename or renumber an existing ID, because saves store items by name.
2. Add a definition in `src/Arsenal/Items/Definitions.cs`: a `WeaponDef` for a weapon, a `GearDef` for armour, a `MaterialDef` for a plain item.
   - `Research` gates the recipe behind an Arsenal research (a `ResearchDef` in the same file).
   - Crafting time is relative to the copied recipe. Vanilla times are shared work that the factory's workers divide between them, so new recipes speed up with more workers in the same way.
3. Rebuild both projects.

## Testing

- Config: `BepInEx/config/com.arsenal.ifz.cfg`, or press F1 in game for ConfigurationManager. Stat changes apply the next time a save is loaded.
- `Ctrl+F8` in game opens the Arsenal window. By default it shows only the armour look editor. Tick **Debug: show testing tools** at the top (or set `[Debug] ShowTestingTools`, default off) to show the testing tools. Debug off also disables the `Ctrl+F9` hotkey and the `BepInEx/Arsenal_dump.txt` data dump. The window with Debug on:
  - spawn any group type (infected, bandits, army, survivors, animals, player) at the cursor, optionally armed with any weapon, including Arsenal ones;
  - kill everything you spawned;
  - give any weapon or armour to the selected squads, with nothing dropped and nothing crafted;
  - try armour looks (outfit, armour model, head) live on selected squads that wear the armour. The choice is saved to the config straight away.
  - check ammo, in the collapsible Ammo section:
    - each selected member's weapon, with rounds left out of the magazine;
    - Refill, 1 shot left and Empty buttons;
    - the game's infinite-ammo switch, which is saved with the game;
    - a button that adds 10 crates each of bullets, tank shells, fuel and grenades to a building.
- `Ctrl+F9` in game (Debug on), then click a building: adds 3 of every Arsenal item to it.
- `BepInEx/Arsenal_dump.txt`: vanilla weapon, armour and recipe stats, written at game start. Use it for balancing.
- Icons: `assets/icons/<Key>.png`, deployed to `BepInEx/plugins/Arsenal/icons/`. Build them with `python tools/make_icons.py --preview`, which needs `pip install pillow numpy scipy UnityPy`. It also writes a copy of each weapon to `assets/icons/banner/`, cut out of the full-size art without the stock (handguns and the bow stay whole) and drawn bolder. The squad banner and map pointer show that copy, because they draw the icon at about 40 px, where the fine inner lines blur. `[Interface] BoldBannerIcons` turns it off.
- Items lying on the ground: the game draws their icons from a fixed texture array of its own icons, picked by index, so Arsenal items (and the redrawn heavy MG and sniper rifle) showed another item's icon. The first time a ground icon is set up, `Kit/GroundIcons.cs` builds a copy of that array on the GPU with Arsenal's icons added as extra layers (fitted to 90% of a layer), adds the sprites to the game's list at the matching indices, and swaps the copy into the icon material. It checks that two of the game's layers came through before swapping, and logs the array size and format. `[Interface] ArsenalGroundIcons` turns it off.
  - The tool turns white-on-black silhouettes in `art/icons_src/` (listed in its `SOURCES`) into the game's icon style: pure white on transparent, cropped tight, about 240 px on the long side.
  - The suppressed pistol, shotgun and assault rifle are the game's own icons (read from `resources.assets`) with a suppressor drawn on (`SUPPRESSED`).
  - The two .50 calibre rifles are drawn from shapes in the tool itself (`DRAWN`, `draw_anti_materiel`). A source PNG under the same `SOURCES` name replaces the drawing.
  - `art/icons_preview.png` shows every icon on the game's green tile.
- Custom firing sounds: audio files (`.wav`/`.ogg`/`.mp3`/`.flac`) under `BepInEx/plugins/Arsenal/sounds/`.
  - Each weapon's `CustomSoundFiles` setting lists the files it uses, comma-separated, with `*` wildcards, for example `Suppressed/supressed_smg_*`. The default is `<Key>/*`. One file is picked at random per shot.
  - `[Sound.Vanilla]` can replace the vanilla pistol, shotgun, assault rifle, sniper rifle and heavy machine gun sounds the same way. They're empty by default.
  - Leading silence in a file is skipped automatically.
  - Volume follows the game's Master and SFX sliders and fades with camera distance.
  - Restart the game after adding files or changing these settings.
  - Put sources under `assets/` in this repo; builds copy everything in `assets/` into `plugins/Arsenal/`.
- Continuous-fire sounds (`CustomSoundLoop`, e.g. `0.7-2.5`): one sound per squad.
  - The part before the loop plays first. For the minigun that's the spin-up, timed with `SpinUpTime` in game.
  - The loop repeats while the squad keeps firing, and the sound is cut with a short fade (`[Sound] ContinuousFireCutFade`) as soon as they stop.
  - Used by the minigun (`Shared/gatling_burst.mp3`).
  - If the gun fires its last round mid-burst, the loop is cut and `CustomSpinDownSoundFiles` plays instead: the barrels whirring down (minigun: `Shared/gatling_spin_out.mp3`).
- When Arsenal's default sounds change, `[Internal] SoundDefaultsVersion` resets every weapon's sound settings once, so saved configs pick up the new files.
- Burst slices (`CustomSoundSlices`, e.g. `0.66@0.03,0.40,0.75,1.11`): each attack plays one slice of a long recording, of the given length, from a randomly picked start, then cuts it with a short fade. The suppressed SMG uses this on `Suppressed/silenced_smg_burst.mp3`.
- When item stats or recipes are rebalanced, `[Internal] BalanceVersion` resets every item's stat and recipe settings once, so saved configs pick up the new numbers. Changes you made to those settings are reset too.

## Packing a release

Build both projects in Release, then run `python tools/pack.py`. It writes `dist/Arsenal-<version>.zip`, laid out like the game folder.
