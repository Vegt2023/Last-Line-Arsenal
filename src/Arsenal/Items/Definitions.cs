using System.Collections.Generic;
using System.Linq;
using Arsenal.Tech;
using Gameplay.GameResources;

namespace Arsenal.Items
{
    /// <summary>The Arsenal roster: items, weapons and research.</summary>
    internal static class Definitions
    {
        public static readonly List<ResearchDef> Researches = new List<ResearchDef>
        {
            new ResearchDef
            {
                Key = "Suppressors",
                Icon = "Suppressor",
                IdName = ArsenalIds.SuppressorsResearch,
                Name = "Suppressors",
                Description = "Machined baffle suppressors that screw onto a gun's muzzle. Unlocks the Suppressor and " +
                              "suppressed versions of the pistol, SMG, shotgun, assault rifle and sniper rifle. " +
                              "Suppressed hits don't give the squad away or provoke the target's group.",
                ParentUnlocksContent = "prod_assault_riffle", // follows the research that unlocks the assault rifle
            },
            new ResearchDef
            {
                Key = "Optics",
                Icon = "Scope",
                IdName = ArsenalIds.OpticsResearch,
                Name = "Optics",
                Description = "Ground lenses, reticles and reflex sights. Unlocks the Red Dot Sight and the Scope (made at the " +
                              "arms factory), the Marksman Revolver (a Magnum with a Scope), the Marksman Shotgun, and fitting a " +
                              "Scope to a Bolt Rifle to make a sniper rifle.",
                // beside Suppressors, after the research that unlocks the assault rifle: the tree view has only four levels,
                // so Optics -> Gunsmithing -> the third tier has to start there
                ParentUnlocksContent = "prod_assault_riffle,research:" + ArsenalIds.SuppressorsResearch,
                Time = 0.8f,   // relative to the assault rifle research
                Cost = 0.8f,
            },
            new ResearchDef
            {
                Key = "Gunsmithing",
                Icon = "TacticalGrip",
                IdName = ArsenalIds.GunsmithingResearch,
                Name = "Gunsmithing",
                Description = "Rails, grips, bipods and bayonets. Unlocks the Tactical Grip with laser, the Bayonet and the " +
                              "Bipod (made at the arms factory), the Operator Rifle, the CQB builds of the squad's guns, the " +
                              "Marksman builds that need a bipod or a grip, and the Marksman Heavy MG. Fitting kits takes skilled " +
                              "work at the arms factory, and any built gun can be taken apart there again. Needs Suppressors too.",
                // after Optics (after Suppressors if the tree has no room there), and needs Suppressors too
                ParentUnlocksContent = "research:" + ArsenalIds.OpticsResearch + ",research:" + ArsenalIds.SuppressorsResearch + ",prod_assault_riffle",
                AlsoNeeds = ArsenalIds.SuppressorsResearch,
                Time = 1.25f,  // relative to Optics
                Cost = 1.25f,
            },
            new ResearchDef
            {
                Key = "AutomatedDefences",
                Icon = "SentryGun",
                IdName = ArsenalIds.AutomatedDefencesResearch,
                Name = "Automated Defences",
                Description = "Motor-driven rotary guns and camera-guided gun mounts. Unlocks the Minigun and the Sentry Gun: a " +
                              "heavy MG on an automated mount that defends a tower or gate on its own. The Minigun is also what " +
                              "the GAU-8 Sentry (Launchers) is built from. Needs Gunsmithing too.",
                // The third tier hangs off the vanilla research it builds on, one level below Gunsmithing: the tree view has
                // four levels and Gunsmithing is on the last. Gunsmithing is still required (AlsoNeeds).
                ParentUnlocksContent = "prod_hcal,research:" + ArsenalIds.GunsmithingResearch,
                AlsoNeeds = ArsenalIds.GunsmithingResearch,
                Time = 1.3f,
                Cost = 1.3f,
            },
            new ResearchDef
            {
                Key = "NightOptics",
                Icon = "OperatorArmor",
                IdName = ArsenalIds.NightOpticsResearch,
                Name = "Night Optics",
                Description = "Night-vision and thermal optics, IR aiming lasers and a lightweight plate carrier. Unlocks " +
                              "Operator Armour: top-tier ballistic protection. Wearers don't need flashlights and clear " +
                              "buildings faster: they hit harder inside and strike before the enemies can see them. Also " +
                              "unlocks Heavy Gunner armour: plates, a weapon harness and the same night optics, for standing " +
                              "in the open with the heaviest guns, and the Recon Ghillie: a ghillie suit with night vision " +
                              "and a plate carrier. Needs Polymers too.",
                // In Electricity (night-vision optics and IR lasers), with the Exoskeleton after it: the Chemistry tree has no
                // room for both. Riot gear's research (Polymers) is still required. Without an electricity research, after
                // the one that unlocks riot gear (or plate armour, or the gear factory).
                ParentUnlocksContent = "bld_electric_pole,bld_solarfarm,bld_wind_turbine_large,prod_wear_riot_gear,prod_wear_plate,bld_gear_factory",
                AlsoNeeds = "tech_polymers",
                Time = 1.2f,
                Cost = 1.2f,
            },
            new ResearchDef
            {
                Key = "Archery",
                Icon = "CompoundBow",
                IdName = ArsenalIds.ArcheryResearch,
                Name = "Archery",
                Description = "Cams, cables and laminated limbs. Unlocks the Compound Bow: a silent hunting bow that hits " +
                              "twice as hard as a plain bow, reaches further and never needs ammunition.",
                // after the research that unlocks the polearm (or the tool factory, or the pistol)
                ParentUnlocksContent = "prod_polearm,bld_tool_factory,prod_pistol",
                Time = 0.5f,   // a short one
                Cost = 0.5f,
            },
            new ResearchDef
            {
                Key = "AntiMateriel",
                Icon = "AntiMaterielRifle",
                IdName = ArsenalIds.AntiMaterielResearch,
                Name = "Anti-Materiel Rifles",
                Description = "Semi-automatic .50 calibre rifles built to stop vehicles and punch through cover. Unlocks the " +
                              "Anti-Materiel Rifle and its short-barrelled carbine: they go straight through body armour and " +
                              "wreck walls and barricades. Both are built with a Scope and a Bipod, so it needs Gunsmithing too.",
                // after the sniper rifle's research; Gunsmithing is still required (the rifles need its Bipod)
                ParentUnlocksContent = "prod_sniper_rifle,research:" + ArsenalIds.GunsmithingResearch + ",prod_hcal,prod_assault_riffle",
                AlsoNeeds = ArsenalIds.GunsmithingResearch,
                Time = 1.3f,
                Cost = 1.3f,
            },
            new ResearchDef
            {
                Key = "Launchers",
                Icon = "Rpg",
                IdName = ArsenalIds.LaunchersResearch,
                Name = "Launchers",
                Description = "Shoulder-fired rockets and 40 mm grenades for breaking up hordes, vehicles and barricades. Unlocks " +
                              "the RPG, the single-use LAW, and the single-shot and revolver grenade launchers. They fire tank " +
                              "shells' worth of explosive, and their blasts hurt everything around the target. Needs Gunsmithing too.",
                // after the mortar's research; Gunsmithing is still required (the launchers are built with its Tactical Grip)
                ParentUnlocksContent = "prod_mortar,research:" + ArsenalIds.GunsmithingResearch + ",prod_hcal,prod_sniper_rifle",
                AlsoNeeds = ArsenalIds.GunsmithingResearch,
                Time = 1.3f,
                Cost = 1.3f,
            },
            new ResearchDef
            {
                Key = "Exoskeleton",
                Icon = "PoweredExoskeleton",
                IdName = ArsenalIds.ExoskeletonResearch,
                Name = "Powered Exoskeleton",
                Description = "A powered frame worn over Heavy Gunner armour: servo-driven legs carry half the weight of the " +
                              "wearer's weapon, and powered arms put real force behind a swing. Loud, power-hungry and " +
                              "expensive in electronics. Upgrades a Heavy Gunner set into a Heavy Gunner Exoskeleton, and an EOD suit into an " +
                              "EOD Exoskeleton. Needs Night Optics too.",
                // After Night Optics (in Electricity); if that tree has no room, under another electricity research, else Arms.
                // Night Optics is still required (AlsoNeeds).
                ParentUnlocksContent = "research:" + ArsenalIds.NightOpticsResearch +
                                       ",bld_electric_pole,bld_solarfarm,bld_wind_turbine_large,prod_hcal,prod_assault_riffle",
                AlsoNeeds = ArsenalIds.NightOpticsResearch,
                Time = 1.6f,
                Cost = 1.6f,
            },
        };

        public static readonly List<MaterialDef> Materials = new List<MaterialDef>
        {
            new MaterialDef
            {
                // The game has an Electronics id (and text) but nothing makes it: Arsenal adds the item and a recipe.
                Key = "Electronics",
                IdName = nameof(ResourceID.res_electronics),
                Template = ResourceID.res_adv_tool,
                Name = "Electronics",
                Description = "Circuit boards, wiring and salvaged chips, soldered into working parts. Made at the Tool " +
                              "Factory. Used for sights, lasers, powered armour and the automated sentry guns.",
                RecipeTemplate = ResourceID.eq_polearm, // crafted at the tool factory (polearm: wood 2, metal 1, time 1500)
                RecipeCost = "res_metal:1,res_fuel:1",  // metal for the parts, fuel for the plastics and solder
                RecipeTime = 1.2f,     // polearm recipe × 1.2
                Research = nameof(Gameplay.Research.ResearchID.tech_tool_factory),
            },
            new MaterialDef
            {
                Key = "RepairKit",
                IdName = ArsenalIds.RepairKit,
                Template = ResourceID.res_adv_tool,
                Name = "Armour Repair Kit",
                Description = "Spare plates, straps, rivets and fabric patches. Mends worn armour: a squad carrying kits " +
                              "patches its armour up once it's out of a fight, and soldiers fix theirs with the kits at a " +
                              "stockroom. Each kit restores 100 durability, so heavier armour takes more kits.",
                RecipeTemplate = ResourceID.eq_wear_protectors, // crafted at the gear factory
                RecipeCost = "res_metal:3,res_fuel:1",
                RecipeTime = 0.6f,     // protectors recipe × 0.6
            },
            new MaterialDef
            {
                Key = "Suppressor",
                IdName = ArsenalIds.Suppressor,
                Template = ResourceID.res_adv_tool,
                Name = "Suppressor",
                Description = "A machined steel baffle suppressor. Fitted to a pistol, SMG, shotgun, assault rifle, bolt rifle or " +
                              "sniper rifle at the arms factory to make a suppressed version.",
                RecipeTemplate = ResourceID.eq_pistol, // crafted at the arms factory
                RecipeCost = "res_metal:2",
                RecipeTime = 0.5f,     // pistol recipe × 0.5
                Research = ArsenalIds.SuppressorsResearch,
            },
            new MaterialDef
            {
                Key = "RedDot",
                IdName = ArsenalIds.RedDot,
                Template = ResourceID.res_adv_tool,
                Name = "Red Dot Sight",
                Description = "A small reflex sight for fast shooting up close. Part of a CQB build (with a Tactical Grip, " +
                              "and a Bayonet on long guns): every shot hits at a longer range up close.",
                RecipeTemplate = ResourceID.eq_pistol, // crafted at the arms factory
                RecipeCost = "res_metal:1,res_electronics:1",
                RecipeTime = 0.4f,
                Research = ArsenalIds.OpticsResearch,
            },
            new MaterialDef
            {
                Key = "TacticalGrip",
                IdName = ArsenalIds.TacticalGrip,
                Template = ResourceID.res_adv_tool,
                Name = "Tactical Grip",
                Description = "A foregrip with a built-in aiming laser (an under-barrel laser module on a pistol). Part of a CQB " +
                              "build: faster, steadier fire, an aiming laser, and better accuracy at night.",
                RecipeTemplate = ResourceID.eq_pistol,
                RecipeCost = "res_metal:1,res_planks:1,res_electronics:1",
                RecipeTime = 0.5f,
                Research = ArsenalIds.GunsmithingResearch,
            },
            new MaterialDef
            {
                Key = "Bayonet",
                IdName = ArsenalIds.Bayonet,
                Template = ResourceID.res_adv_tool,
                Name = "Bayonet",
                Description = "A blade that locks under the muzzle. Part of the CQB build of the shotgun, assault rifle, " +
                              "Operator Rifle and bolt rifle: when the infected get close, the soldier stabs instead of using fists or a club.",
                RecipeTemplate = ResourceID.eq_pistol,
                RecipeCost = "res_metal:1",
                RecipeTime = 0.3f,
                Research = ArsenalIds.GunsmithingResearch,
            },
            new MaterialDef
            {
                Key = "Scope",
                IdName = ArsenalIds.Scope,
                Template = ResourceID.res_adv_tool,
                Name = "Scope",
                Description = "A long magnified rifle scope. Part of every Marksman build (shotgun with slugs, assault rifle, " +
                              "sniper rifle, Operator Rifle, magnum revolver, 20 mm rifle): much longer reach, slightly slower, " +
                              "deliberate fire. Fitted to a bolt rifle, it makes a sniper rifle. The anti-materiel rifles and the " +
                              "90 mm are built with one.",
                RecipeTemplate = ResourceID.eq_pistol,
                RecipeCost = "res_metal:1,res_electronics:1",
                RecipeTime = 0.4f,
                Research = ArsenalIds.OpticsResearch,
            },
            new MaterialDef
            {
                Key = "Bipod",
                IdName = ArsenalIds.Bipod,
                Template = ResourceID.res_adv_tool,
                Name = "Bipod",
                Description = "A folding bipod that clamps under the barrel. Fitted with a Scope to the Marksman assault rifle, " +
                              "sniper rifle and Operator Rifle, and built into the anti-materiel rifles and the 90 mm: once the " +
                              "gunner has settled into a position, every shot hits harder.",
                RecipeTemplate = ResourceID.eq_pistol,
                RecipeCost = "res_metal:1",
                RecipeTime = 0.3f,
                Research = ArsenalIds.GunsmithingResearch,
            },
        };

        //   gear factory: riot gear = metal 2, fuel 4, time 5000; plate = metal 10, wood 1, time 13500
        public static readonly List<GearDef> Gears = new List<GearDef>
        {
            new GearDef
            {
                Key = "OperatorArmor",
                IdName = ArsenalIds.OperatorArmor,
                SquadCarry = 1,           // extra crate slots for the squad
                AmmoCapacity = 0.25f,     // magazine pouches on the plate carrier: +25% ammo
                Template = ResourceID.eq_wear_riot_gear,
                Name = "Operator Armour",
                Description = "A lightweight plate carrier with a ballistic helmet, night-vision goggles, thermal sights and " +
                              "IR aiming lasers. The best protection against gunfire and still good against blades and teeth, " +
                              "without slowing the squad much. Owns the night: the squad sees as far as by day, wearers need " +
                              "no flashlight, can't be picked out from a distance in the dark and hit harder with guns. " +
                              "Trained to breach and clear: they hit harder inside buildings, and the enemies in there react later. " +
                              "Magazine pouches: a quarter more ammo, and room for an extra crate for the squad.",
                RangedProtection = 0.95f, // riot 0.9
                MeleeProtection = 0.75f,  // riot 0.6, plate 0.9
                Durability = 150f,        // riot 110, plate 170
                SpeedPenalty = 0.05f,     // riot 0, plate 0.2
                RecipeCost = "res_metal:6,res_fuel:4,res_electronics:3",
                RecipeTime = 1.8f,        // riot gear recipe × 1.8
                Research = ArsenalIds.NightOpticsResearch,
                LookClothes = 7,
                LookChest = 2,
                LookHead = 3,
                NightOps = true,
                NightVision = 1f,         // the squad sees as far at night as by day
                NightDamage = 0.2f,       // thermal sights: +20% ranged damage at night
                Camouflage = 25f,         // in the dark, enemies beyond 25 m can't target the wearer
                CamouflageReveal = 5f,
                CamouflageNightOnly = true,
            },
            new GearDef
            {
                Key = "SniperSmock",
                IdName = ArsenalIds.SniperSmock,
                Template = ResourceID.eq_wear_protectors,
                Name = "Sniper Smock",
                Description = "A padded marksman's smock with a light ballistic insert, a laser rangefinder and a wind meter. " +
                              "Its wearer reaches further with any gun, and once settled into a position puts every shot " +
                              "where it hurts most. A spotter's scope helps the squad see a little further, and the " +
                              "rangefinder's laser marks the target.",
                RangedProtection = 0.5f,  // riot 0.9, protectors (vanilla) are weak
                MeleeProtection = 0.3f,
                Durability = 90f,
                ReachBonus = 0.15f,       // +15% ranged reach, stacks with Sharpshooter
                SteadyAimDamage = 0.3f,   // +30% ranged damage after holding still
                SteadyAimDelay = 3f,
                VisionBonus = 0.15f,      // half the ghillie's
                Laser = true,             // the rangefinder's beam: an aiming laser on the target
                RecipeCost = "res_metal:2,res_fuel:3,res_electronics:1",
                RecipeTime = 1.3f,
                Research = ArsenalIds.AntiMaterielResearch,
                LookClothes = 2,
                LookChest = 1,
                LookHead = 5,
            },
            new GearDef
            {
                Key = "GhillieSuit",
                IdName = ArsenalIds.GhillieSuit,
                Template = ResourceID.eq_wear_protectors,
                Name = "Ghillie Suit",
                Description = "A shaggy camouflage suit of netting and burlap. Barely stops anything, but it weighs nothing: " +
                              "a squad that all wear one moves faster on foot. Wearers see further, and enemies can't pick " +
                              "them out as targets from a distance until they open fire with a loud weapon.",
                RangedProtection = 0.3f,
                MeleeProtection = 0.2f,
                Durability = 80f,
                SpeedBonus = 0.1f,        // +10% walking speed when the whole squad has a speed bonus
                VisionBonus = 0.3f,       // +30% view range
                Camouflage = 30f,         // enemies beyond 30 m can't target the wearer (pistol reach 50, rifle 75)
                CamouflageReveal = 5f,
                RecipeCost = "res_metal:1,res_fuel:2,res_planks:1", // protectors: metal 1, fuel 2
                RecipeTime = 1.2f,
                LookClothes = 0,
                LookChest = 1,
                LookHead = 5,
            },
            // The ghillie upgraded for night work: night vision and a plate carrier under the netting. The plates cost the
            // ghillie's speed bonus but don't slow the squad either.
            new GearDef
            {
                Key = "ReconGhillie",
                IdName = ArsenalIds.ReconGhillie,
                SquadCarry = 1,           // extra crate slots for the squad
                AmmoCapacity = 0.25f,     // pouches on the plate carrier: +25% ammo
                Template = ResourceID.eq_wear_protectors,
                Name = "Recon Ghillie",
                Description = "A ghillie suit worn over a light plate carrier, with night-vision and thermal goggles under the hood. " +
                              "Still hard to pick out from a distance until its wearer fires something loud, and the squad " +
                              "still sees further, now as far at night as by day, without a flashlight, and its wearer hits " +
                              "harder with guns at night. The plates stop far " +
                              "more than netting does; their weight costs the plain ghillie's speed bonus, but they don't slow " +
                              "the squad either. Pouches on the carrier: a quarter more ammo, and room for an extra crate for the squad.",
                RangedProtection = 0.6f,  // ghillie 0.3, plate 0.6
                MeleeProtection = 0.4f,   // ghillie 0.2
                Durability = 120f,        // ghillie 80, operator 150
                SpeedPenalty = 0f,        // neutral: no slowdown, no speed bonus
                VisionBonus = 0.3f,       // ghillie's
                Camouflage = 30f,         // ghillie's, day and night
                CamouflageReveal = 5f,
                NightOps = true,          // night vision instead of a flashlight
                NoLaser = true,           // a laser would give the wearer away (can be switched on in the config)
                NightVision = 1f,         // the squad sees as far at night as by day
                NightDamage = 0.2f,       // operator's thermals: +20% ranged damage at night
                IndoorDamage = 0f,        // none of the operator's building-clearing kit
                IndoorEnemyDelay = 0f,
                RecipeCost = ArsenalIds.GhillieSuit + ":1,res_metal:4,res_electronics:3",
                RecipeTime = 1.6f,        // protectors recipe × 1.6
                Research = ArsenalIds.NightOpticsResearch,
                LookClothes = 0,          // the ghillie's look
                LookChest = 1,
                LookHead = 5,
            },
            new GearDef
            {
                Key = "MedicVest",
                IdName = ArsenalIds.MedicVest,
                AmmoCapacity = 0.2f,      // pouches between the trauma kits: +20%
                SquadCarry = 2,           // extra crate slots for the squad
                Template = ResourceID.eq_wear_riot_gear,
                Name = "Medic Vest",
                Description = "A light ballistic vest stuffed with trauma kits. Decent protection, and the medic patches " +
                              "the whole squad up whenever it isn't fighting. Its pouches carry a fifth more ammo and two extra crates for the squad.",
                RangedProtection = 0.75f, // riot 0.9
                MeleeProtection = 0.5f,   // riot 0.6
                Durability = 100f,
                SquadHeal = 1.0f,         // the game's night-rest healing rate, any time out of combat
                RecipeCost = "res_metal:2,res_fuel:3,res_drugs:2",
                RecipeTime = 1.1f,
                LookClothes = 10,
                LookChest = 2,
                LookHead = 4,
            },
            new GearDef
            {
                Key = "HazmatSuit",
                IdName = ArsenalIds.HazmatSuit,
                Template = ResourceID.eq_wear_protectors,
                Name = "Hazmat Suit",
                Description = "A sealed chemical suit with a respirator. Little use in a fight, but its wearer can't catch " +
                              "the colony's sickness and is shielded from most of the burning daytime sun.",
                RangedProtection = 0.2f,
                MeleeProtection = 0.35f,
                Durability = 90f,
                SpeedPenalty = 0.05f,
                SicknessImmune = true,
                SunProtection = 0.75f,
                RecipeCost = "res_metal:1,res_fuel:4,res_electronics:1",
                RecipeTime = 1.2f,
                LookClothes = 9,
                LookChest = 1,
                LookHead = 3,
            },
            new GearDef
            {
                Key = "EodSuit",
                IdName = ArsenalIds.EodSuit,
                SquadCarry = 1,           // extra crate slots for the squad
                Template = ResourceID.eq_wear_plate,
                Name = "EOD Suit",
                Description = "A bomb-disposal suit: layered blast plates and a sealed helmet. The heaviest armour there is. " +
                              "It turns almost any blade or bite and most bullets, and its wearer walks out of explosions " +
                              "that would kill anyone else. Slows the squad badly, and its bulk leaves room for only one extra crate for the squad.",
                RangedProtection = 0.85f, // plate 0.6
                MeleeProtection = 0.95f,  // plate 0.9
                Durability = 260f,        // plate 170
                SpeedPenalty = 0.35f,     // plate 0.2
                BlastProtection = 0.75f,
                RecipeCost = "res_metal:14,res_wood:1,res_fuel:2",
                RecipeTime = 1.3f,        // plate recipe × 1.3
                LookClothes = 2,
                LookChest = 5,
                LookHead = 3,
            },

            // Heavy gunner: the ghillie's opposite. Built to stand in the open with the heaviest guns: plates for protection,
            // a weapon harness and hearing protection for the gun. Slow, loud, clumsy indoors. Night optics like the operator's.
            new GearDef
            {
                Key = "HeavyGunnerArmor",
                IdName = ArsenalIds.HeavyGunnerArmor,
                SquadCarry = 2,           // extra crate slots for the squad
                AmmoCapacity = 0.5f,      // ammo pack on the harness: +50% ammo
                Template = ResourceID.eq_wear_plate,
                Name = "Heavy Gunner Armour",
                Description = "Full ballistic plates, a weapon harness with a support arm, electronic hearing protection and " +
                              "night-vision optics, for standing in the open with the heaviest guns. The plates stop almost any " +
                              "bullet and most blades and teeth. The harness carries the gun's weight and soaks up its recoil: " +
                              "the minigun stays on target, and heavy weapons (anti-materiel rifles, 20 mm, " +
                              "launchers) land their shots closer and fire again sooner. Hearing protection lets the wearer keep " +
                              "firing through the noise. Slow and loud: enemies go for the wearer first. Too bulky for close " +
                              "quarters: hits less hard inside buildings. Sees in the dark, needs no flashlight and has an aiming laser. " +
                              "An ammo pack on the harness: half as much ammo again. Carries two extra crates for the squad.",
                RangedProtection = 0.95f, // operator 0.95, plate 0.6
                MeleeProtection = 0.75f,  // operator 0.75
                Durability = 220f,        // operator 150, plate 170, EOD 260
                SpeedPenalty = 0.2f,      // plate 0.2
                RecipeCost = "res_metal:12,res_fuel:3,res_electronics:3",
                RecipeTime = 1.4f,        // plate recipe × 1.4
                Research = ArsenalIds.NightOpticsResearch,
                LookClothes = 2,
                LookChest = 5,
                LookHead = 2,
                NightOps = true,          // no flashlight, aiming laser
                NightVision = 1f,         // operator's: the squad sees as far at night as by day
                NightDamage = 0.2f,       // operator's thermals: +20% ranged damage at night
                IndoorDamage = -0.25f,    // clumsy indoors: -25% damage in building fights
                IndoorEnemyDelay = 0f,
                RotaryDamage = 0.15f,     // minigun: +15% damage, more of each burst on target
                HeavyScatterCut = 0.5f,   // heavy weapons: half the blast scatter
                HeavyCooldownCut = 0.15f, // heavy weapons: 15% less time between shots
                DrawFire = 15f,           // loud: counts as 15 m closer when enemies pick a target
            },
            new GearDef
            {
                Key = "PoweredExoskeleton",
                IdName = ArsenalIds.PoweredExoskeleton,
                SquadCarry = 3,           // extra crate slots for the squad
                AmmoCapacity = 0.75f,     // the heavy gunner's ammo pack, with the frame carrying more
                Template = ResourceID.eq_wear_plate,
                Name = "Heavy Gunner Exoskeleton",
                Description = "Heavy Gunner armour built into a powered exoskeleton. Servo-driven legs carry half the weight of " +
                              "the wearer's weapon, so a squad with a minigun or a 20 mm rifle moves much faster than before, " +
                              "though still slower than anyone else. Powered arms make every melee blow land far harder. Keeps " +
                              "the plates, harness, hearing protection and night optics. The servos whine: even louder, so it " +
                              "draws more fire. Still bulky in close quarters, though the frame helps a little. " +
                              "An ammo pack the frame carries: three quarters as much ammo again, and three extra crates for the squad.",
                RangedProtection = 0.95f,
                MeleeProtection = 0.8f,   // the frame's arm guards
                Durability = 260f,
                SpeedPenalty = 0.2f,      // the frame carries its own weight; it only helps with the weapon's
                RecipeCost = ArsenalIds.HeavyGunnerArmor + ":1,res_metal:8,res_electronics:6,res_fuel:2",
                RecipeTime = 1.6f,
                Research = ArsenalIds.ExoskeletonResearch,
                LookClothes = 2,
                LookChest = 5,
                LookHead = 2,
                NightOps = true,
                NightVision = 1f,
                NightDamage = 0.2f,
                IndoorDamage = -0.1f,     // the servos help a little in close quarters (heavy gunner -25%)
                IndoorEnemyDelay = 0f,
                RotaryDamage = 0.15f,
                HeavyScatterCut = 0.5f,
                HeavyCooldownCut = 0.15f,
                WeaponLoadCut = 0.5f,     // half the weapon's movement penalty
                MeleeDamage = 0.5f,       // +50% melee damage
                DrawFire = 20f,           // louder than the heavy gunner (15)
            },
            new GearDef
            {
                Key = "EodExoskeleton",
                IdName = ArsenalIds.EodExoskeleton,
                AmmoCapacity = 0.5f,      // the frame carries ammo too: +50%
                SquadCarry = 2,           // extra crate slots for the squad
                Template = ResourceID.eq_wear_plate,
                Name = "EOD Exoskeleton",
                Description = "An EOD suit built into a powered exoskeleton. The frame carries the suit's weight, so its wearer " +
                              "moves at half the EOD suit's slowdown, and it keeps the blast plates: explosions still barely " +
                              "hurt. Night-vision optics in the sealed helmet (the squad sees as far at night as by day, no " +
                              "flashlight) and an aiming laser. Powered arms make every melee blow land far harder. The " +
                              "servos whine, so it draws fire, and it's still bulky in close quarters. " +
                              "The frame carries half as much ammo again and two extra crates for the squad.",
                RangedProtection = 0.85f, // EOD 0.85
                MeleeProtection = 0.95f,  // EOD 0.95
                Durability = 280f,        // EOD 260
                SpeedPenalty = 0.175f,    // half the EOD suit's 0.35: the frame carries the suit
                BlastProtection = 0.75f,  // EOD 0.75
                RecipeCost = ArsenalIds.EodSuit + ":1,res_metal:8,res_electronics:6,res_fuel:2",
                RecipeTime = 1.6f,
                Research = ArsenalIds.ExoskeletonResearch,
                LookClothes = 2,
                LookChest = 5,
                LookHead = 3,
                NightOps = true,          // night vision instead of a flashlight, aiming laser
                NightVision = 1f,
                IndoorDamage = -0.1f,     // the frame: like the heavy gunner exoskeleton
                IndoorEnemyDelay = 0f,
                MeleeDamage = 0.5f,       // powered arms
                DrawFire = 20f,           // servos
            },
        };

        /// <summary>Recipes that make a vanilla item from Arsenal parts (id, cost, what it makes, time relative to its recipe, research).</summary>
        public static readonly List<(string Id, string Cost, ResourceID Output, float Time, string Research)> VanillaRecipes =
            new List<(string, string, ResourceID, float, string)>
            {
                // fit a Scope to a Bolt Rifle: the game's sniper rifle
                ("arsenal_prod_scope_bolt_rifle", $"{ArsenalIds.BoltRifle}:1,{ArsenalIds.Scope}:1", ResourceID.eq_sniper_rifle, 0.3f,
                 ArsenalIds.OpticsResearch),
            };

        public static IEnumerable<ItemDef> AllItems => Materials.Cast<ItemDef>().Concat(Weapons).Concat(Gears);

        public static readonly List<WeaponDef> Weapons = new List<WeaponDef>
        {
            new WeaponDef
            {
                Key = "FireAxe",
                IdName = ArsenalIds.FireAxe,
                Template = ResourceID.eq_polearm,
                LooksLike = ResourceID.eq_basic_melee_weapon,
                Name = "Fire Axe",
                Description = "A heavy-headed fire axe. Hits harder than a polearm, but the wielder has to get close.",
                Damage = 1.3f,
                Reach = 0.7f,
                AttackSpeed = 1.0f,
                PriorityBonus = 2,
                RecipeCost = "res_wood:2,res_metal:2", // polearm: wood 2, metal 1
                RecipeTime = 1.1f,
            },
            new WeaponDef
            {
                Key = "Sledgehammer",
                IdName = ArsenalIds.Sledgehammer,
                Template = ResourceID.eq_polearm,
                LooksLike = ResourceID.eq_basic_melee_weapon,
                Name = "Sledgehammer",
                Description = "Slow, exhausting and devastating. Crushes anything it connects with, but slows the squad down.",
                Damage = 1.9f,
                Reach = 0.7f,
                AttackSpeed = 0.65f,
                Initiative = 0.8f,
                SpeedPenalty = 0.1f,
                PriorityBonus = 3,
                RecipeCost = "res_wood:2,res_metal:3",
                RecipeTime = 1.3f,
            },
            new WeaponDef
            {
                Key = "RiotBaton",
                IdName = ArsenalIds.RiotBaton,
                Template = ResourceID.eq_polearm,
                LooksLike = ResourceID.eq_basic_melee_weapon,
                Name = "Riot Baton",
                Description = "A reinforced police baton. Light and quick, built for many fast strikes rather than one big one.",
                Damage = 0.75f,
                Reach = 0.65f,
                AttackSpeed = 1.5f,
                Initiative = 1.2f,
                PriorityBonus = 0,
                RecipeCost = "res_wood:1,res_metal:1",
                RecipeTime = 0.7f,
            },
            new WeaponDef
            {
                Key = "Pike",
                IdName = ArsenalIds.Pike,
                Template = ResourceID.eq_polearm,
                LooksLike = ResourceID.eq_polearm,
                Name = "Pike",
                Description = "A long steel-tipped pike. Keeps the infected at a distance and strikes before they can.",
                Damage = 1.0f,
                Reach = 1.25f,
                AttackSpeed = 0.9f,
                Initiative = 1.3f,
                PriorityBonus = 1,
                RecipeCost = "res_wood:3,res_metal:1", // a long shaft, a small head
            },

            // ------------------------------------------------------------ guns
            // Vanilla reference (from Arsenal_dump.txt):
            //   shotgun:        dmg 140 close / 20 far, reach 50, hit 0.9, cooldown 1.8, priority 5
            //   assault rifle:  dmg 45 close / 15 far,  reach 75, hit 0.3, cooldown 1.0, priority 6
            //   polearm:        dmg 80 / 60, reach 7, cooldown 1.1

            new WeaponDef
            {
                Key = "GunHalberd",
                IdName = ArsenalIds.GunHalberd,
                Template = ResourceID.eq_shotgun,
                LooksLike = ResourceID.eq_shotgun, // fires with the rifle pose...
                ModelLike = ResourceID.eq_polearm, // ...while holding the halberd model
                Name = "Gun-Halberd",
                Description = "A short scattergun barrel welded under a halberd head. It blasts anything that comes close " +
                              "with a point-blank charge, then hacks at whatever is left. Out of shells, it's still a halberd.",
                Damage = 1.15f,        // 161 close / 23 far: hits harder than the shotgun...
                Reach = 0.6f,          // ...but only out to 30
                AttackSpeed = 0.8f,    // single barrel, slow to reload
                SpeedPenalty = 0.05f,
                PriorityBonus = 1,     // 6: preferred over the shotgun, loses ties to the assault rifle
                RecipeTime = 1.4f,
                RecipeCost = "eq_polearm:1,res_wood:1,res_metal:5", // a polearm, plus the shotgun's materials (wood 1, metal 5) for the barrel
                MeleeTemplate = ResourceID.eq_polearm,
                MeleeDamage = 1.2f,    // 96 per swing
                MeleeReach = 1.0f,     // 7: the blade takes over once infected are this close
                MeleeAttackSpeed = 0.9f,
                RoundsPerReload = 2,   // two-shot breech...
                ReloadTime = 12f,      // ...that takes ages to reload: ~5 shotgun shots' worth of blade-only fighting
                UsableInVehicle = false, // too long to swing or fire from a vehicle
            },
            new WeaponDef
            {
                Key = "OperatorRifle",
                IdName = ArsenalIds.OperatorRifle,
                Template = ResourceID.eq_assault_rifle,
                LooksLike = ResourceID.eq_assault_rifle,
                Name = "Operator Rifle",
                Description = "A barebones AR-15 pattern carbine with a free-float rail, built to take kits: scope, tactical " +
                              "grip and suppressor. Lighter rounds than the assault rifle, but it handles faster and reaches " +
                              "further. Fully kitted, it's the best rifle a squad can carry.",
                Damage = 0.75f,        // 34 close / 11 far per shot
                Reach = 1.1f,          // 82.5
                AttackSpeed = 1.25f,   // damage per second = 0.75 × 1.25 = 94% of the assault rifle
                HitChanceBonus = 0.05f, // 0.3 -> 0.35
                Magazine = 1.25f,
                PriorityBonus = 2,     // 8
                RecipeTime = 1.3f,
                RecipeCost = "res_wood:1,res_metal:6,res_electronics:1",
                Research = ArsenalIds.GunsmithingResearch,
            },

            //   pistol:         dmg 35 close / 12 far, reach 50, hit 0.4, cooldown 1.7, ammo 1/shot, priority 4
            new WeaponDef
            {
                Key = "Smg",
                IdName = ArsenalIds.Smg,
                Template = ResourceID.eq_pistol,
                LooksLike = ResourceID.eq_assault_rifle, // held and fired two-handed
                SoundLike = ResourceID.eq_pistol,        // rapid pistol-calibre reports
                FlashLike = ResourceID.eq_hcal,          // the machine gun's triple flash and tracers read as a burst
                SoundFiles = "Shared/smg_burst.mp3",     // one 9-round burst over 0.65 s per attack
                Name = "Submachine Gun",
                Description = "A compact pistol-calibre submachine gun. Fires controlled 8-round bursts: deadly up close and " +
                              "at medium range, but it eats ammo.",
                // Matches the recording: a 0.65 s burst, then a short pause before the next one.
                Damage = 1.4f,         // 49 close / 17 far per burst
                Reach = 1.2f,          // 60 (pistol 50, assault rifle 75)
                AttackSpeed = 1.42f,   // a burst every 1.2 s: ~41 damage/s up close (pistol ~21, assault rifle 45)
                HitChanceBonus = 0.15f, // 0.4 -> 0.55: a burst is hard to miss with
                AmmoPerShot = 3f,      // 3 ammo per burst, like the assault rifle
                PriorityBonus = 1,     // 5: above the pistol
                RecipeTime = 1.4f,
                RecipeCost = "res_wood:1,res_metal:4", // pistol: wood 1, metal 3; assault rifle: wood 1, metal 5
            },

            // Launchers: explode where they hit (the tank cannon's mechanism), see Kit.Launchers. Always hit the target
            // they aim at; the blast scatters instead. Ammo is tank shells (res_ammotank), like the mortar. Low choice
            // priority, like the mortar (1), so squads don't swap their rifles for them on their own.
            //   tank cannon: dmg 2000, reach 500, hit 1, cooldown 6, 1 shell/shot, mag 10
            new WeaponDef
            {
                Key = "Rpg",
                IdName = ArsenalIds.Rpg,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle, // aimed from the shoulder
                ModelLike = ResourceID.eq_mortar,       // the mortar's tube is the nearest thing to a launcher
                SoundLike = ResourceID.eq_sniper_rifle,
                SoundFiles = "Shared/launch_0*.mp3",   // three launches, each with its motor burn: one at random per shot
                Name = "RPG",
                Description = "A reloadable rocket-propelled grenade launcher with a red dot sight and a foregrip. Slow to reload " +
                              "and heavy, but each rocket blows " +
                              "apart a pack of infected, wrecks vehicles and walls, and goes through armour. Fires tank shells' " +
                              "worth of explosive; can't be fired from inside a vehicle.",
                Damage = 1.5f,         // 180 direct hit
                Reach = 1f,            // 110
                AttackSpeed = 0.55f,   // a rocket every 8.2 s
                HitChanceBonus = 0.6f, // 0.4 -> 1: the blast scatters instead
                ExplosionRadius = 10f,
                ExplosionDamage = 1200f,
                BlastScatter = 0.06f,  // up to 6.6 m off at 110 m
                ProjectileSpeed = 120f, // a visible rocket: ~0.9 s to 110 m
                Arc = true,            // flies its own round (the mortar's), almost flat
                LaunchAngle = 2f,
                SmokeTrail = true,
                AmmoType = ResourceID.res_ammotank,
                MagazineSize = 6,
                AmmoUsed = 1,
                SpeedPenalty = 0.15f,
                UsableInVehicle = false,
                ArmourPiercing = true,
                StructureDamage = 3f,
                Suppressible = false,
                Heavy = true,
                PriorityBonus = -5,    // 2
                RecipeCost = "res_wood:1,res_metal:6," + ArsenalIds.RedDot + ":1," + ArsenalIds.TacticalGrip + ":1", // red dot, handle
                RecipeTime = 1.5f,
                Research = ArsenalIds.LaunchersResearch,
            },
            new WeaponDef
            {
                Key = "Law",
                IdName = ArsenalIds.Law,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle,
                ModelLike = ResourceID.eq_mortar,
                SoundLike = ResourceID.eq_sniper_rifle,
                SoundFiles = "Shared/launch_and_explosion.mp3",
                SoundSlices = "1.4@0.1",               // the launch only: the blast plays where it lands
                Name = "LAW",
                Description = "A light, disposable anti-tank rocket in a telescoping tube. Carried in the squad's hold like " +
                              "grenades: the squad panel gets a Fire LAW button, and one soldier fires a tube at the spot you " +
                              "click. Each shot uses up one LAW. Cheap enough to hand a few to every squad for the moment it " +
                              "meets something big.",
                Damage = 1.25f,        // 150 direct hit
                Reach = 0.9f,          // 99
                HitChanceBonus = 0.6f,
                ExplosionRadius = 8f,
                ExplosionDamage = 900f,
                BlastScatter = 0.05f,
                ProjectileSpeed = 100f, // a visible rocket: ~1 s to 99 m
                Arc = true,
                LaunchAngle = 2f,
                SmokeTrail = true,
                SingleUse = true,
                Heavy = true,
                MagazineSize = 0,      // no ammo, like the bow
                AmmoUsed = 0,
                SpeedPenalty = 0.05f,
                UsableInVehicle = false,
                ArmourPiercing = true,
                StructureDamage = 3f,
                Suppressible = false,
                PriorityBonus = -5,
                RecipeCost = "res_metal:3,res_fuel:2",
                RecipeTime = 0.6f,
                Research = ArsenalIds.LaunchersResearch,
            },
            // 90 mm recoilless rifle: the big hitter a team sets up for. The RPG is the mobile, reloadable launcher; this one is
            // heavier, slower to reload, reaches further, and lands its shells wide unless the gunner has set up first.
            new WeaponDef
            {
                Key = "RecoillessRifle90mm",
                IdName = ArsenalIds.RecoillessRifle90mm,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle, // aimed from the shoulder
                ModelLike = ResourceID.eq_mortar,       // the mortar's tube, as for the RPG
                SoundLike = ResourceID.eq_sniper_rifle,
                SoundFiles = "Shared/cannon.mp3",      // a cannon shot
                Name = "90 mm Recoilless Rifle",
                Description = "A 90 mm recoilless rifle with a long scope and a heavy bipod: a long, heavy tube that throws a " +
                              "shell further and harder than any rocket, through armour, vehicles and walls. Slow to reload and " +
                              "slows the squad badly. It needs setting up: a gunner who has held position on the bipod for a few " +
                              "seconds puts the shell where it's aimed, one who has just moved lands it wide. Can't be fired " +
                              "from a vehicle. Its targeting laser marks what it's aimed at for a few seconds before every shot, day " +
                              "or night.",
                Damage = 2.0f,         // 240 direct hit (RPG 180)
                Reach = 1.35f,         // 149 (RPG 110)
                AttackSpeed = 0.35f,   // a shell every 12.9 s (RPG 8.2 s)
                HitChanceBonus = 0.6f,
                ExplosionRadius = 12f, // RPG 10
                ExplosionDamage = 1600f, // RPG 1200
                BlastScatter = 0.04f,  // set up: up to 6 m off at 149 m (RPG 0.06)
                SetUpTime = 3f,        // seconds held in position before it's set up
                AimTime = 2.5f,        // aims before every shot, laser on the target: time to cancel
                Laser = true,          // targeting laser
                LaserInDaylight = true,
                LaserColor = "FF2A2A",  // red: stands out from the squad's green aiming lasers
                UnsetScatter = 3f,     // not set up: three times the scatter
                ProjectileSpeed = 250f, // a shell, not a rocket (RPG 120): ~0.6 s to 149 m
                Arc = true,            // a visible shell, almost flat
                LaunchAngle = 1.5f,
                AmmoType = ResourceID.res_ammotank,
                MagazineSize = 4,      // RPG 6
                AmmoUsed = 1,
                SpeedPenalty = 0.3f,   // RPG 0.15, 20 mm 0.3
                UsableInVehicle = false,
                ArmourPiercing = true,
                StructureDamage = 4f,  // RPG 3
                Suppressible = false,
                Heavy = true,
                PriorityBonus = -5,
                RecipeCost = "res_wood:1,res_metal:14,res_electronics:1," + ArsenalIds.Scope + ":1," + ArsenalIds.Bipod + ":1",
                RecipeTime = 2.0f,
                Research = ArsenalIds.LaunchersResearch,
            },
            //   shotgun: dmg 140 close / 20 far, reach 50, hit 0.9, cooldown 1.8, priority 5
            new WeaponDef
            {
                Key = "GrenadeLauncher",
                IdName = ArsenalIds.GrenadeLauncher,
                Template = ResourceID.eq_shotgun,
                LooksLike = ResourceID.eq_shotgun,     // break-action, held like a shotgun
                SoundLike = ResourceID.eq_shotgun,
                SoundFiles = "Shared/grenade_thump.mp3",
                Name = "Grenade Launcher",
                Description = "A single-shot, break-action 40 mm grenade launcher with a red dot sight and a foregrip. Lobs a " +
                              "grenade that bursts among the target's group, reloading after every shot.",
                Damage = 0.4f,         // 56 direct hit
                FarDamage = 2.5f,      // 20 at the end of the reach (a grenade doesn't slow down like buckshot)
                Reach = 1.7f,          // 85
                AttackSpeed = 0.6f,    // a grenade every 3 s
                HitChanceBonus = 0.1f, // 0.9 -> 1
                ExplosionRadius = 6f,
                ExplosionDamage = 400f,
                BlastScatter = 0.04f,  // red dot: lands up to 3.4 m off
                Arc = true,            // the mortar's round, lobbed at 20°: ~2.5 s to 85 m
                LaunchAngle = 20f,
                AmmoType = ResourceID.res_ammotank,
                MagazineSize = 12,
                AmmoUsed = 1,
                ArmourPiercing = true,
                UsableInVehicle = false, // the game never fires arcing rounds from vehicles
                Suppressible = false,
                Heavy = true,
                PriorityBonus = -3,    // 2
                RecipeCost = "res_wood:1,res_metal:3," + ArsenalIds.RedDot + ":1," + ArsenalIds.TacticalGrip + ":1", // red dot, handle
                RecipeTime = 1.2f,
                Research = ArsenalIds.LaunchersResearch,
            },
            new WeaponDef
            {
                Key = "RevolverGrenadeLauncher",
                IdName = ArsenalIds.RevolverGrenadeLauncher,
                Template = ResourceID.eq_shotgun,
                LooksLike = ResourceID.eq_shotgun,
                SoundLike = ResourceID.eq_shotgun,
                SoundFiles = "Shared/grenade_thump.mp3",
                Name = "Revolver Grenade Launcher",
                Description = "A six-shot revolving 40 mm grenade launcher with a red dot sight and a foregrip. " +
                              "Fires grenade after grenade into a horde, but it's heavy and gets through ammo fast.",
                Damage = 0.4f,
                FarDamage = 2.5f,
                Reach = 1.7f,
                AttackSpeed = 1.2f,    // a grenade every 1.5 s
                HitChanceBonus = 0.1f,
                ExplosionRadius = 6f,
                ExplosionDamage = 400f,
                BlastScatter = 0.05f,  // harder to hold steady while firing fast
                Arc = true,            // the mortar's round, lobbed at 20°: ~2.5 s to 85 m
                LaunchAngle = 20f,
                AmmoType = ResourceID.res_ammotank,
                MagazineSize = 24,
                AmmoUsed = 1,
                SpeedPenalty = 0.1f,
                ArmourPiercing = true,
                UsableInVehicle = false,
                Suppressible = false,
                Heavy = true,
                PriorityBonus = -2,    // 3
                RecipeCost = "res_wood:1,res_metal:7," + ArsenalIds.RedDot + ":1," + ArsenalIds.TacticalGrip + ":1", // red dot, handle
                RecipeTime = 1.6f,
                Research = ArsenalIds.LaunchersResearch,
            },

            // 20 mm anti-materiel rifle: a step above the .50s. Fires small high-explosive rounds (a tiny blast at the
            // target, see Kit.Launchers), so it uses tank shells like the launchers and has their low choice priority.
            //   sniper: dmg 120 close / 40 far, reach 110, hit 0.4, cooldown 4.5, priority 7
            new WeaponDef
            {
                Key = "Rifle20mm",
                IdName = ArsenalIds.Rifle20mm,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle,
                SoundLike = ResourceID.eq_sniper_rifle,
                SoundFiles = "Shared/20mm.mp3",
                SoundSlices = "0.8@0,0.8",           // two shots in the recording
                Name = "20 mm Rifle",
                Description = "A 20 mm anti-materiel rifle with its own bipod: a cannon a soldier can (barely) carry, and steady " +
                              "for its size. Its high-explosive rounds go through any armour, burst among whatever they hit, and " +
                              "tear up vehicles, walls and barricades. Enormously heavy, slow to fire, and it eats tank shells.",
                Damage = 2.5f,         // 300 close / 100 far direct hit
                Reach = 1.45f,         // 160 (.50 rifle 154)
                AttackSpeed = 0.75f,   // a round every 6 s
                HitChanceBonus = 0.15f, // 0.4 -> 0.55: fired from its bipod
                ExplosionRadius = 3f,
                ExplosionDamage = 250f,
                BlastScatter = 0.02f,
                ProjectileSpeed = 720f, // muzzle velocity: near instant
                Arc = true,            // a visible round (a tracer streak), flat
                LaunchAngle = 0.5f,
                QuietBlast = true,
                SetUpTime = 2f,        // its own bipod
                SetUpDamage = 0.15f,
                AmmoType = ResourceID.res_ammotank,
                MagazineSize = 9,
                AmmoUsed = 1,
                SpeedPenalty = 0.3f,
                UsableInVehicle = false,
                ArmourPiercing = true,
                StructureDamage = 4f,
                Suppressible = false,
                Heavy = true,
                PriorityBonus = -5,    // 2, like the launchers
                RecipeCost = "res_wood:1,res_metal:13,res_electronics:1," + ArsenalIds.Bipod + ":1", // its bipod
                RecipeTime = 1.8f,
                Research = ArsenalIds.AntiMaterielResearch,
            },

            // Revolvers: six-shot cylinders, slower than the pistol but heavier rounds. Can't take a suppressor.
            new WeaponDef
            {
                Key = "SnubRevolver",
                IdName = ArsenalIds.SnubRevolver,
                Template = ResourceID.eq_pistol,
                LooksLike = ResourceID.eq_pistol,
                SoundLike = ResourceID.eq_pistol,
                SoundFiles = "Shared/handgun_shot.mp3",
                Name = "Snub Revolver",
                Description = "A short-barrelled .38 revolver. Cheap and simple to make, and it hits harder than a pistol, " +
                              "but only up close: the stubby barrel throws its rounds wide at range.",
                Damage = 1.3f,         // 45 close / 16 far
                Reach = 0.8f,          // 40 (pistol 50)
                AttackSpeed = 0.85f,   // cooldown 2.0 s: ~23 damage/s up close (pistol ~21)
                PriorityBonus = 0,     // 4, like the pistol
                RecipeTime = 0.8f,
                RecipeCost = "res_metal:2", // pistol: wood 1, metal 3
            },
            new WeaponDef
            {
                Key = "MagnumRevolver",
                IdName = ArsenalIds.MagnumRevolver,
                Template = ResourceID.eq_pistol,
                LooksLike = ResourceID.eq_pistol,
                SoundLike = ResourceID.eq_pistol,
                SoundFiles = "Shared/heavier_handgun_shot.mp3",
                Name = "Magnum Revolver",
                Description = "A heavy .357 Magnum revolver with a long ventilated barrel. Slow to fire and reload, but every " +
                              "round lands like a rifle shot, and it reaches further than a pistol. Takes a scope.",
                Damage = 1.9f,         // 66 close / 23 far
                Reach = 1.1f,          // 55
                AttackSpeed = 0.7f,    // cooldown 2.4 s: ~27 damage/s up close
                HitChanceBonus = 0.05f, // 0.4 -> 0.45
                PriorityBonus = 1,     // 5: above the pistol
                RecipeTime = 1.2f,
                RecipeCost = "res_wood:1,res_metal:4",
                // no Research: unlocks with the pistol, as its recipe template
            },

            //   heavy MG (hcal): dmg 200 close / 150 far, reach 90, hit 0.4, cooldown 1.0, 10 ammo/shot, mag 200,
            //                    priority 8, movement penalty 0.3
            new WeaponDef
            {
                Key = "Minigun",
                IdName = ArsenalIds.Minigun,
                Template = ResourceID.eq_hcal,
                LooksLike = ResourceID.eq_hcal,
                Name = "Minigun",
                Description = "A six-barrel rotary gun torn from a gunship, fed from a backpack, with a red dot sight. It shreds anything in front " +
                              "of it and burns through ammo. Very heavy: slows the whole squad badly, can't be fired from a " +
                              "vehicle, and is far too loud to ever be suppressed.",
                Damage = 0.85f,        // 170 close / 128 far per burst...
                Reach = 0.85f,         // ...out to 76 (rotary spread)
                AttackSpeed = 1.6f,    // damage per second = 0.85 × 1.6 = 136% of the heavy MG
                HitChanceBonus = 0.1f, // 0.4 -> 0.5: a wall of lead
                AmmoPerShot = 1.5f,    // 15 ammo per burst: 2.4× the heavy MG's ammo use per second
                Magazine = 1.5f,
                SpeedPenalty = 0.45f,  // heavy MG is 0.3
                PriorityBonus = 2,     // 10: the squad's first choice when in stock
                RecipeTime = 1.5f,
                RecipeCost = "res_metal:13,res_electronics:2," + ArsenalIds.RedDot + ":1", // red dot
                Research = ArsenalIds.AutomatedDefencesResearch,
                UsableInVehicle = false,
                Suppressible = false,
                SoundFiles = "Shared/gatling_burst.mp3",
                SoundLoopStart = 0.7f, // gatling_burst: 0-0.5 s spin-up, then firing to ~2.6 s;
                SoundLoopEnd = 2.5f,   // 0.7-2.5 s is 18 whole 100 ms firing cycles, so it loops seamlessly
                SpinUp = 0.5f,
                SpinOutSound = "Shared/gatling_spin_out.mp3", // out of ammo mid-burst: the barrels whir down
            },

            // Marksman Heavy MG: the game's heavy MG with a scope, on a tripod (as drawn). Built from it like the other Marksman builds.
            new WeaponDef
            {
                Key = "MarksmanHeavyMG",
                IdName = ArsenalIds.MarksmanHeavyMG,
                Template = ResourceID.eq_hcal,
                LooksLike = ResourceID.eq_hcal,
                Name = "Marksman Heavy MG",
                Description = "The heavy machine gun with a scope, on a tripod. Reaches well past the plain heavy MG and hits more " +
                              "often, but fires a little slower; once the gunner has set the tripod down, every burst hits harder. " +
                              "Even heavier to carry.",
                Reach = 1.25f,         // 112 (heavy MG 90): the scope
                HitChanceBonus = 0.1f, // 0.4 -> 0.5: the scope, and the tripod holds it steady
                AttackSpeed = 0.9f,    // deliberate fire, like the other Marksman builds
                SetUpTime = 2.5f,      // the tripod: settling it takes longer than a bipod (2 s)...
                SetUpDamage = 0.2f,    // ...and holds steadier (bipod +15%)
                SpeedPenalty = 0.4f,   // heavy MG 0.3
                PriorityBonus = 1,     // 9: preferred over the plain heavy MG
                RecipeTime = 0.4f,
                RecipeCost = "eq_hcal:1," + ArsenalIds.Scope + ":1," + ArsenalIds.Bipod + ":1,res_metal:2", // the bipod's legs, plus a third
                Research = ArsenalIds.GunsmithingResearch,
                Suppressible = false,
            },

            // Sentry Gun: a heavy MG on an automated mount, for towers and gates only. Each one installed fires like one
            // guard on a heavy MG, with no guard. Kit.Sentries drives it; soldiers never take it (Patches.SentryPatches).
            new WeaponDef
            {
                Key = "SentryGun",
                IdName = ArsenalIds.SentryGun,
                Template = ResourceID.eq_hcal,
                LooksLike = ResourceID.eq_hcal,
                Name = "Sentry Gun",
                Description = "A heavy machine gun on a motorised mount with a camera and a targeting laser. Select it in a " +
                              "watchtower or gate and it's installed from the stockrooms, then fires on its own, day and night: " +
                              "no guards needed. Each sentry fires about as fast as one guard on a heavy MG, as many as the " +
                              "structure has guard posts, and draws ammo straight from the stockrooms. Too heavy for soldiers.",
                Damage = 0.8f,         // 160 close / 120 far per burst: a steady mount, but no gunner's judgement
                Reach = 1f,            // 90, like the heavy MG
                AttackSpeed = 1f,      // one burst a second per sentry
                HitChanceBonus = 0f,
                PriorityBonus = -100,  // squads never choose it (it can't be carried anyway)
                RecipeTime = 1.5f,
                // as drawn: a heavy MG, its camera box (a Scope) and tripod (a Bipod), on a powered head
                RecipeCost = "eq_hcal:1," + ArsenalIds.Scope + ":1," + ArsenalIds.Bipod + ":1,res_metal:4,res_electronics:3",
                Research = ArsenalIds.AutomatedDefencesResearch,
                UsableInVehicle = false,
                Suppressible = false,
                TowerOnly = true,
                PowerDraw = 1f,        // placeholder: one searchlight per sentry (camera, traverse motors)
                Laser = true,          // the beam shows what it's engaging
                LaserColor = "FF8A00", // orange (the GAU-8's is red)
                LaserInDaylight = true,
            },

            // GAU-8 Sentry: a seven-barrel 30 mm rotary cannon on a tower mount. Each burst lobs a spread of explosive
            // shells (the mortar's round, scaled down) on the target's group. Takes two guard posts, eats tank shells.
            new WeaponDef
            {
                Key = "GauSentry",
                IdName = ArsenalIds.GauSentry,
                Template = ResourceID.eq_hcal,
                LooksLike = ResourceID.eq_hcal,
                SoundLike = ResourceID.eq_hcal,
                SoundFiles = "Shared/gau-8.mp3",       // one brrrt per burst
                Name = "GAU-8 Sentry",
                Description = "A seven-barrel 30 mm rotary cannon on an automated tower mount, with a targeting laser. It " +
                              "spins up, then each burst rains a hundred explosive shells on the target's group. Like the Sentry Gun it fires " +
                              "on its own from a watchtower or gate, but it fills two guard posts and feeds on tank shells " +
                              "from the stockrooms. Too heavy for soldiers.",
                Reach = 1.3f,          // 117: out-ranges the heavy MG (90)
                AttackSpeed = 0.3f,    // a burst every 3.3 s: 1.8 s of fire (its sound is 2 s), then the barrels spin
                ExplosionRadius = 2.5f, // per shell
                SafeDistance = 20f,    // safe zone: shells land up to 6 + 2.5 m from the aim point; this keeps them off the walls below
                ExplosionDamage = 2700f, // the whole burst's, shared among its shells: 27 each; ~820 a second
                BurstRounds = 100,
                BurstSpread = 6f,
                Arc = true,            // the mortar's round (shrunk, see Sentries)...
                Straight = true,       // ...fired along the line to the target...
                LaunchAngle = 0.5f,    // ...bending above it by only this much...
                ProjectileSpeed = 150f, // ...and fast: under a second to 117 m
                QuietBlast = true,     // the brrrt carries it; six explosion sounds a burst would drown everything
                AmmoType = ResourceID.res_ammotank,
                AmmoUsed = 2,          // tank shells per burst
                PriorityBonus = -100,
                RecipeTime = 2f,
                // as drawn: a rotary gun scaled up, its camera box (a Scope), on a powered mount with tripod legs (a Bipod)
                RecipeCost = ArsenalIds.Minigun + ":1," + ArsenalIds.Scope + ":1," + ArsenalIds.Bipod + ":1,res_metal:13,res_electronics:5",
                Research = ArsenalIds.LaunchersResearch,
                UsableInVehicle = false,
                Suppressible = false,
                TowerOnly = true,
                PostsPerSentry = 2,
                PowerDraw = 3f,        // placeholder: three searchlights (seven-barrel drive, feed motor)
                Laser = true,
                LaserColor = "FF2A2A", // red (the Sentry Gun's is orange)
                LaserInDaylight = true,
            },
        };

        static Definitions()
        {
            //   sniper rifle: dmg 120 close / 40 far, reach 110, hit 0.4, cooldown 4.5, 2 ammo/shot, priority 7
            Weapons.Add(new WeaponDef
            {
                Key = "AntiMaterielRifle",
                IdName = ArsenalIds.AntiMaterielRifle,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle,
                Name = "Anti-Materiel Rifle",
                Description = "A long-barrelled semi-automatic .50 calibre rifle with a long scope and a bipod, loaded with " +
                              "armour-piercing high-explosive rounds. Out-ranges everything a squad can carry: each round goes " +
                              "straight through body armour, then bursts in a small blast at the target. Hits harder once settled " +
                              "on the bipod. Wrecks walls and barricades. Heavy, hungry for ammo, and too long to fire from a vehicle.",
                Damage = 2.0f,         // 240 close / 80 far
                Reach = 1.4f,          // 154
                AttackSpeed = 0.9f,    // every 5 s: ~48 damage/s up close (sniper ~27)
                HitChanceBonus = 0.1f, // 0.4 -> 0.5
                AmmoPerShot = 2.5f,    // 5 ammo per shot
                SpeedPenalty = 0.2f,   // like plate armour
                PriorityBonus = 2,     // 9
                RecipeCost = "res_wood:1,res_metal:10," + ArsenalIds.Scope + ":1," + ArsenalIds.Bipod + ":1", // sniper: wood 1, metal 7
                RecipeTime = 1.6f,
                Research = ArsenalIds.AntiMaterielResearch,
                Suppressible = false,
                UsableInVehicle = false,
                ArmourPiercing = true,
                StructureDamage = 3f,  // the penetrating hit only: blasts are the game's area damage, never multiplied
                ExplosionRadius = 1.5f, // APHE: after going through, a very small burst at the target
                ExplosionDamage = 120f, // shared by everything in the burst (the target included); half the direct hit
                BlastScatter = 0f,     // the burst is where the round hit
                ProjectileSpeed = 850f,
                QuietBlast = true,     // the shot's crack carries it
                SetUpTime = 2f,        // bipod
                SetUpDamage = 0.15f,
                Heavy = true,
                SoundFiles = "Shared/50cal_shot.mp3",
            });
            Weapons.Add(new WeaponDef
            {
                Key = "AntiMaterielCarbine",
                IdName = ArsenalIds.AntiMaterielCarbine,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle,
                Name = "Anti-Materiel Carbine",
                Description = "The .50 calibre rifle with its barrel cut short, still with a long scope and a bipod. Less reach " +
                              "and a little less punch, but it handles faster, weighs less and works from a vehicle. Same " +
                              "armour-piercing high-explosive rounds: through body armour, then a small blast. Hits harder once " +
                              "settled on the bipod. Wrecks walls and barricades.",
                Damage = 1.7f,         // 204 close / 68 far
                Reach = 1.05f,         // 115
                AttackSpeed = 1.05f,   // every 4.3 s: ~48 damage/s up close
                HitChanceBonus = 0.05f, // 0.4 -> 0.45
                AmmoPerShot = 2.5f,    // 5 ammo per shot
                SpeedPenalty = 0.1f,
                PriorityBonus = 1,     // 8: the long rifle is preferred when both are in stock
                RecipeCost = "res_wood:1,res_metal:9," + ArsenalIds.Scope + ":1," + ArsenalIds.Bipod + ":1",
                RecipeTime = 1.5f,
                Research = ArsenalIds.AntiMaterielResearch,
                Suppressible = false,
                ArmourPiercing = true,
                StructureDamage = 3f,
                ExplosionRadius = 1.5f, // APHE, like the long rifle
                ExplosionDamage = 100f, // half the direct hit
                BlastScatter = 0f,
                ProjectileSpeed = 800f, // shorter barrel, a little slower
                QuietBlast = true,
                SetUpTime = 2f,
                SetUpDamage = 0.15f,
                Heavy = true,
                SoundFiles = "Shared/50cal_shot.mp3",
                SoundPitch = 1.06f,    // shorter barrel, sharper crack
            });

            //   bow: dmg 20 close / 8 far, reach 45, hit 0.4, cooldown 1.7, no ammo, priority 0
            Weapons.Add(new WeaponDef
            {
                Key = "CompoundBow",
                IdName = ArsenalIds.CompoundBow,
                Template = ResourceID.eq_bow,
                LooksLike = ResourceID.eq_bow,
                Name = "Compound Bow",
                Description = "A modern compound hunting bow with a red dot sight and a quiver of broadheads. Twice the punch of a " +
                              "plain bow, longer reach, and it never needs ammunition. Silent: hits don't give the squad " +
                              "away or provoke the target's group.",
                Damage = 2.0f,         // 40 close / 16 far
                Reach = 1.33f,         // 60 (pistol 50)
                HitChanceBonus = 0.15f, // 0.4 -> 0.55
                PriorityBonus = 4,     // 4: level with the pistol
                RecipeTemplate = ResourceID.eq_polearm, // crafted at the tool factory
                RecipeCost = "res_wood:3,res_metal:2," + ArsenalIds.RedDot + ":1", // red dot; never needs ammo, so not cheap
                RecipeTime = 1.3f,
                Research = ArsenalIds.ArcheryResearch,
                Silenced = true,
                MuzzleFlash = false,
            });

            // Bolt Rifle: the sniper rifle without its scope. The base of the bolt-action family: a Scope makes it the
            // game's sniper rifle, and the Marksman and CQB builds start from it.
            //   sniper rifle: dmg 120 close / 40 far, reach 110, cooldown 4.5, 2 ammo/shot; recipe wood 1, metal 7
            Weapons.Add(new WeaponDef
            {
                Key = "BoltRifle",
                IdName = ArsenalIds.BoltRifle,
                Template = ResourceID.eq_sniper_rifle,
                LooksLike = ResourceID.eq_sniper_rifle,
                SoundLike = ResourceID.eq_sniper_rifle,
                Name = "Bolt Rifle",
                Description = "A plain bolt-action rifle with iron sights. Hits as hard as the sniper rifle but doesn't reach as " +
                              "far without a scope. Fit a Scope at the arms factory to make it a sniper rifle, or build it " +
                              "into a Marksman or CQB rifle.",
                Reach = 0.75f,         // 82.5 (sniper 110, assault rifle 75)
                PriorityBonus = 0,
                RecipeCost = "res_wood:1,res_metal:6", // sniper rifle minus its scope
                RecipeTime = 0.9f,
            });

            // Suppressed versions: the base gun + a Suppressor, fitted in 30% of the time it takes to make the gun.
            // Subsonic rounds: slightly less damage and range. Order matters: a base must come before its variant.
            Weapons.Add(Suppressed("SuppressedPistol", ArsenalIds.SuppressedPistol, ResourceID.eq_pistol, ResourceID.eq_pistol,
                "Suppressed Pistol", "Suppressed/silenced_shot.mp3"));
            WeaponDef smg = Suppressed("SuppressedSmg", ArsenalIds.SuppressedSmg, Find(ArsenalIds.Smg), ResourceID.eq_assault_rifle,
                "Suppressed SMG", "Suppressed/supressed_smg_0*.mp3");
            // Three ~1.1 s suppressed bursts, one picked at random per attack (a burst every 1.2 s).
            smg.Description = "An SMG rebuilt around an integrally suppressed barrel and loaded with subsonic rounds: slightly " +
                              "less damage and range. Suppressed: hits don't give the squad away, don't make the target's group " +
                              "fight back, and don't turn neutral groups hostile.";
            Weapons.Add(smg);
            Weapons.Add(Suppressed("SuppressedShotgun", ArsenalIds.SuppressedShotgun, ResourceID.eq_shotgun, ResourceID.eq_shotgun,
                "Suppressed Shotgun", "Suppressed/supressed_shotgun.mp3"));
            Weapons.Add(Suppressed("SuppressedAssaultRifle", ArsenalIds.SuppressedAssaultRifle, ResourceID.eq_assault_rifle, ResourceID.eq_assault_rifle,
                "Suppressed Assault Rifle", "Suppressed/silenced_3round*")); // 3-round bursts: the rifle uses 3 rounds per attack
            Weapons.Add(Suppressed("SuppressedBoltRifle", ArsenalIds.SuppressedBoltRifle, Find(ArsenalIds.BoltRifle), ResourceID.eq_sniper_rifle,
                "Suppressed Bolt Rifle", "Suppressed/silenced_rifle_sniper.mp3"));
            WeaponDef suppressedSniper = Suppressed("SuppressedSniperRifle", ArsenalIds.SuppressedSniperRifle, ResourceID.eq_sniper_rifle,
                ResourceID.eq_sniper_rifle, "Suppressed Sniper Rifle", "Suppressed/silenced_rifle_sniper.mp3");
            suppressedSniper.AltRecipeCost = $"{ArsenalIds.SuppressedBoltRifle}:1,{ArsenalIds.Scope}:1"; // or scope a suppressed bolt rifle
            Weapons.Add(suppressedSniper);
            WeaponDef suppressedOperator = Suppressed("SuppressedOperatorRifle", ArsenalIds.SuppressedOperatorRifle, Find(ArsenalIds.OperatorRifle),
                ResourceID.eq_assault_rifle, "Suppressed Operator Rifle", "Suppressed/silenced_rifle_light.mp3");
            suppressedOperator.Research = ArsenalIds.GunsmithingResearch; // the rifle itself needs Gunsmithing
            Weapons.Add(suppressedOperator);

            // Weapon kits, two builds: CQB (red dot + tactical grip, + bayonet on long guns) and Marksman (scope, + bipod on
            // rifles, + tactical grip on the assault rifle). Which kits each build gets follows its icon.
            // Each build also comes suppressed, made either way round: build + suppressor, or suppressed gun + kits.
            // (The CQB builds and the Marksman sniper keep the ids of 0.9.0's "tactical" versions, which saves store by name.)
            AddBuild(Build.Cqb, "Pistol", ResourceID.eq_pistol, ArsenalIds.SuppressedPistol,
                ArsenalIds.TacticalPistol, ArsenalIds.SuppressedTacticalPistol, "Pistol", ResourceID.eq_pistol, bayonet: false);
            AddBuild(Build.Cqb, "Smg", Find(ArsenalIds.Smg), ArsenalIds.SuppressedSmg,
                ArsenalIds.TacticalSmg, ArsenalIds.SuppressedTacticalSmg, "SMG", ResourceID.eq_assault_rifle, bayonet: false);
            AddBuild(Build.Cqb, "Shotgun", ResourceID.eq_shotgun, ArsenalIds.SuppressedShotgun,
                ArsenalIds.TacticalShotgun, ArsenalIds.SuppressedTacticalShotgun, "Shotgun", ResourceID.eq_shotgun, bayonet: true);
            AddBuild(Build.Cqb, "AssaultRifle", ResourceID.eq_assault_rifle, ArsenalIds.SuppressedAssaultRifle,
                ArsenalIds.TacticalAssaultRifle, ArsenalIds.SuppressedTacticalAssaultRifle, "Assault Rifle", ResourceID.eq_assault_rifle, bayonet: true);
            AddBuild(Build.Marksman, "Shotgun", ResourceID.eq_shotgun, ArsenalIds.SuppressedShotgun,
                ArsenalIds.MarksmanShotgun, ArsenalIds.SuppressedMarksmanShotgun, "Shotgun", ResourceID.eq_shotgun, bipod: false);
            SlugShotgun(Weapons.First(w => w.IdName == ArsenalIds.MarksmanShotgun),
                        Weapons.First(w => w.IdName == ArsenalIds.SuppressedMarksmanShotgun));
            AddBuild(Build.Marksman, "AssaultRifle", ResourceID.eq_assault_rifle, ArsenalIds.SuppressedAssaultRifle,
                ArsenalIds.MarksmanAssaultRifle, ArsenalIds.SuppressedMarksmanAssaultRifle, "Assault Rifle", ResourceID.eq_assault_rifle,
                grip: true);
            AddBuild(Build.Marksman, "SniperRifle", ResourceID.eq_sniper_rifle, ArsenalIds.SuppressedSniperRifle,
                ArsenalIds.TacticalSniperRifle, ArsenalIds.SuppressedTacticalSniperRifle, "Sniper Rifle", ResourceID.eq_sniper_rifle);
            BoltRifleBuilds();
            AddBuild(Build.Cqb, "OperatorRifle", Find(ArsenalIds.OperatorRifle), ArsenalIds.SuppressedOperatorRifle,
                ArsenalIds.TacticalOperatorRifle, ArsenalIds.SuppressedTacticalOperatorRifle, "Operator Rifle", ResourceID.eq_assault_rifle, bayonet: true);
            AddBuild(Build.Marksman, "OperatorRifle", Find(ArsenalIds.OperatorRifle), ArsenalIds.SuppressedOperatorRifle,
                ArsenalIds.MarksmanOperatorRifle, ArsenalIds.SuppressedMarksmanOperatorRifle, "Operator Rifle", ResourceID.eq_assault_rifle);
            BullpupRifles();
            Usas12();

            // The 20 mm rifle with a scope: the Marksman build, made from it like the revolver's.
            Weapons.Add(new WeaponDef
            {
                Key = "MarksmanRifle20mm",
                IdName = ArsenalIds.MarksmanRifle20mm,
                Template = Find(ArsenalIds.Rifle20mm),
                LooksLike = ResourceID.eq_sniper_rifle,
                SoundLike = ResourceID.eq_sniper_rifle,
                SoundFiles = "Shared/20mm.mp3",
                SoundSlices = "0.8@0,0.8",
                Name = "Marksman 20 mm Rifle",
                Description = "The 20 mm rifle with a long scope over its own bipod. Built for range: reaches further than " +
                              "anything else a squad carries, but fires a little slower. Hits harder once settled on the bipod.",
                Reach = 1.2f,          // 192
                AttackSpeed = 0.9f,
                HitChanceBonus = 0.1f, // the scope only: 0.55 -> 0.65 (the bipod is already in the plain rifle's)
                ExplosionRadius = 3f,  // the explosive settings live on the definition: repeat them
                ExplosionDamage = 250f,
                BlastScatter = 0.02f,
                ProjectileSpeed = 720f,
                Arc = true,
                LaunchAngle = 0.5f,
                QuietBlast = true,
                SetUpTime = 2f,        // the plain rifle's bipod (set per item, not copied)
                SetUpDamage = 0.15f,
                SpeedPenalty = 0.3f,   // set per item, not copied from the template
                ArmourPiercing = true,
                StructureDamage = 4f,
                UsableInVehicle = false,
                Suppressible = false,
                Heavy = true,
                PriorityBonus = 0,
                RecipeCost = $"{ArsenalIds.Rifle20mm}:1,{ArsenalIds.Scope}:1",
                RecipeTime = 0.3f,
                Research = ArsenalIds.AntiMaterielResearch,
            });

            // The magnum takes a scope too (a hunting revolver), but no suppressor: a revolver leaks gas at the cylinder.
            Weapons.Add(new WeaponDef
            {
                Key = "MarksmanRevolver",
                IdName = ArsenalIds.MarksmanRevolver,
                Template = Find(ArsenalIds.MagnumRevolver),
                LooksLike = ResourceID.eq_pistol,
                SoundLike = ResourceID.eq_pistol,
                SoundFiles = "Shared/heavier_handgun_shot.mp3",
                Name = "Marksman Revolver",
                Description = "A magnum revolver fitted with a long-eye-relief hunting scope. Built for range: reaches as far " +
                              "as an assault rifle and hits more often, but fires a little slower.",
                Reach = 1.3f,          // 71.5 (magnum 55, assault rifle 75)
                AttackSpeed = 0.9f,
                HitChanceBonus = 0.15f,
                PriorityBonus = 1,
                RecipeCost = $"{ArsenalIds.MagnumRevolver}:1,{ArsenalIds.Scope}:1",
                RecipeTime = 0.3f,
                Research = ArsenalIds.OpticsResearch,
            });
        }

        /// <summary>Our own weapon ids are only known at runtime; parse them for use as a template.</summary>
        private static ResourceID Find(string idName) =>
            System.Enum.TryParse(idName, out ResourceID id) ? id : ResourceID.None;

        private enum Build { Cqb, Marksman }

        /// <summary>
        /// Adds a build of a gun and its suppressed version.
        /// CQB: red dot (+0.05 hit chance, 25% longer always-hit range up close) + tactical grip (+15% fire rate,
        ///      +0.05 hit chance, aiming laser, +0.10 hit chance at night) + bayonet on long guns (stabs in melee),
        ///      and enemies in a building fight react 2 s later.
        /// Marksman: scope (+20% reach, +0.15 hit chance, 10% slower fire) + bipod on rifles (+15% damage after 2 s in
        ///           position) + tactical grip where the icon shows one (aiming laser, back to full fire rate).
        /// </summary>
        private static void AddBuild(Build build, string gunKey, ResourceID baseGun, string suppressedId, string buildId, string suppressedBuildId,
                                     string name, ResourceID looksLike, bool bayonet = false, bool bipod = true, bool grip = false)
        {
            bipod &= build == Build.Marksman;
            grip &= build == Build.Marksman;
            bool cqb = build == Build.Cqb;
            string label = cqb ? "CQB" : "Marksman";
            // A Marksman build with only a Scope needs Optics; anything with a grip, bipod or bayonet needs Gunsmithing.
            string research = !cqb && !bipod && !grip ? ArsenalIds.OpticsResearch : ArsenalIds.GunsmithingResearch;
            WeaponDef baseDef = Weapons.FirstOrDefault(w => w.IdName == baseGun.ToString());
            WeaponDef suppressedDef = Weapons.First(w => w.IdName == suppressedId);
            string kits = cqb
                ? $",{ArsenalIds.RedDot}:1,{ArsenalIds.TacticalGrip}:1" + (bayonet ? $",{ArsenalIds.Bayonet}:1" : "")
                : $",{ArsenalIds.Scope}:1" + (bipod ? $",{ArsenalIds.Bipod}:1" : "") + (grip ? $",{ArsenalIds.TacticalGrip}:1" : "");
            string laserKit = gunKey == "Pistol" ? "an under-barrel laser and light" : "a tactical grip with an aiming laser";
            string fitted = cqb
                ? $"a red dot sight, {laserKit}" + (bayonet ? " and a bayonet" : "")
                : "a long scope" + (bipod && grip ? ", a bipod and a tactical grip with an aiming laser" : bipod ? " and a bipod"
                    : grip ? " and a tactical grip with an aiming laser" : "");
            string effects = cqb
                ? "Built for close quarters: fires faster, never misses up close, shows an aiming laser and hits more often at night" +
                  (bayonet ? ", stabs with the bayonet in melee" : "") + ", and enemies in a building react later to it. "
                : "Built for range: reaches much further" + (grip ? ", and the grip keeps its rate of fire up" : ", but fires a little slower") +
                  (bipod ? ". Hits harder once settled on the bipod" : "") + (grip ? ". Shows an aiming laser" : "") + ". ";

            var def = new WeaponDef
            {
                Key = label + gunKey,
                IdName = buildId,
                Template = baseGun,
                LooksLike = looksLike,
                ModelLike = baseDef?.ModelLike ?? ResourceID.None,
                SoundLike = baseDef?.SoundLike ?? ResourceID.None,
                FlashLike = baseDef?.FlashLike ?? ResourceID.None,
                SoundFiles = baseDef?.SoundFiles,
                SoundSlices = baseDef?.SoundSlices ?? "",
                Name = $"{label} {name}",
                Description = $"A {name.ToLowerInvariant()} fitted with {fitted}. {effects}",
                Reach = cqb ? 1f : 1.2f,
                AttackSpeed = cqb ? 1.15f : grip ? 1f : 0.9f,
                HitChanceBonus = cqb ? 0.1f : 0.15f,
                PriorityBonus = 1,
                RecipeCost = $"{baseGun}:1" + kits,
                RecipeTime = 0.3f,
                Research = research,
            };
            ApplyBuildTraits(def, cqb, bayonet, bipod, grip);
            Weapons.Add(def);

            WeaponDef full = Suppressed($"Suppressed{label}{gunKey}", suppressedBuildId, Find(buildId), looksLike,
                $"Suppressed {label} {name}", suppressedDef.SoundFiles);
            full.SoundSlices = suppressedDef.SoundSlices;
            full.Description = $"A {name.ToLowerInvariant()} fitted with {fitted}, and a suppressor. {effects}" +
                               "Suppressed: hits don't give the squad away or provoke the target's group.";
            full.AltRecipeCost = $"{suppressedId}:1" + kits; // or fit the kits to the suppressed gun
            full.Research = research;
            ApplyBuildTraits(full, cqb, bayonet, bipod, grip);
            full.CloseRange = 1f; // already in the build it's made from
            Weapons.Add(full);
        }

        /// <summary>
        /// The Marksman shotgun fires rifled slugs instead of buckshot: less damage up close, far more at range,
        /// and it reaches like a rifle, but a single slug has to actually hit.
        /// (The suppressed version is made from this one, so it inherits the stats.)
        /// </summary>
        private static void SlugShotgun(WeaponDef def, WeaponDef suppressed)
        {
            def.Damage = 0.75f;        // 105 close (buckshot 140)
            def.FarDamage = 3.5f;      // 52 at the end of the reach (buckshot 20 at 50)
            def.Reach = 1.5f;          // 75, like the assault rifle (shotgun 50)
            def.AttackSpeed = 0.9f;
            def.HitChanceBonus = -0.15f; // 0.9 -> 0.75: no spread of pellets to make up for a bad aim
            const string what = "A pump shotgun loaded with rifled slugs, fitted with a long scope. " +
                                "Built for range: one heavy slug instead of buckshot hits less hard up close, but keeps its " +
                                "punch out to assault-rifle range. It has to hit, though: no spread of pellets.";
            def.Description = what;
            suppressed.Description = what + " Suppressed: hits don't give the squad away or provoke the target's group.";
        }

        /// <summary>
        /// The bolt-action family follows its artwork: every gun is the plain Bolt Rifle plus the kits it shows, and the
        /// game's sniper rifle is the Bolt Rifle with a Scope.
        ///  - Marksman: Scope + Bipod, plus an extended magazine (+10% fire rate) and a polymer chassis (settles on the
        ///    bipod in 1.5 s instead of 2). Neither needs a kit. Made from the Bolt Rifle, or from a sniper rifle (+ Bipod).
        ///  - CQB: Red Dot + Tactical Grip + Bayonet, plus the extended magazine. Its suppressed version is integrally suppressed.
        /// </summary>
        private static void BoltRifleBuilds()
        {
            const float extendedMag = 1.1f;
            const float chassisSetUp = 1.5f;
            const string magText = " An extended magazine means fewer pauses to reload.";
            const string chassisText = " Its polymer chassis settles on the bipod faster.";

            WeaponDef marksman = Weapons.First(w => w.IdName == ArsenalIds.TacticalSniperRifle);
            WeaponDef suppressedMarksman = Weapons.First(w => w.IdName == ArsenalIds.SuppressedTacticalSniperRifle);
            marksman.RecipeCost = $"{ArsenalIds.BoltRifle}:1,{ArsenalIds.Scope}:1,{ArsenalIds.Bipod}:1";
            marksman.AltRecipeCost = $"{ResourceID.eq_sniper_rifle}:1,{ArsenalIds.Bipod}:1"; // the sniper rifle has its scope already
            marksman.AttackSpeed = 0.9f * extendedMag; // the scope's deliberate fire, made up by the magazine
            suppressedMarksman.AltRecipeCost = $"{ArsenalIds.SuppressedSniperRifle}:1,{ArsenalIds.Bipod}:1";
            foreach (WeaponDef def in new[] { marksman, suppressedMarksman })
            {
                def.SetUpTime = chassisSetUp;
                def.Description = def.Description.Replace("fitted with a long scope and a bipod.",
                    "on a polymer chassis, fitted with a long scope and a bipod.") + magText + chassisText;
            }

            AddBuild(Build.Cqb, "BoltRifle", Find(ArsenalIds.BoltRifle), ArsenalIds.SuppressedBoltRifle,
                ArsenalIds.CqbBoltRifle, ArsenalIds.SuppressedCqbBoltRifle, "Bolt Rifle", ResourceID.eq_sniper_rifle, bayonet: true);
            WeaponDef cqb = Weapons.First(w => w.IdName == ArsenalIds.CqbBoltRifle);
            WeaponDef suppressedCqb = Weapons.First(w => w.IdName == ArsenalIds.SuppressedCqbBoltRifle);
            cqb.AttackSpeed *= extendedMag; // 1.15 x 1.1
            cqb.Description += magText;
            suppressedCqb.Description = suppressedCqb.Description.Replace(", and a suppressor.", ", and an integrally suppressed barrel.") + magText;
        }

        /// <summary>
        /// The Bullpup Rifle: an assault rifle's action rebuilt into a bullpup stock, the ultimate CQB gun. It is a CQB build
        /// from the start (red dot + tactical grip, a bullpup chassis instead of a bayonet), and its Marksman version adds
        /// a low-power variable scope and a bipod grip, keeping all the CQB traits. Each comes suppressed too.
        /// </summary>
        private static void BullpupRifles()
        {
            const float indoorDelay = 3f; // the CQB builds' 2 s, plus a little: short enough to swing round corners
            ResourceID bullpupId = Find(ArsenalIds.BullpupRifle);
            ResourceID marksmanId = Find(ArsenalIds.MarksmanBullpupRifle);
            string cqbKits = $",{ArsenalIds.RedDot}:1,{ArsenalIds.TacticalGrip}:1";
            string marksmanKits = $",{ArsenalIds.Scope}:1,{ArsenalIds.Bipod}:1";
            const string suppressedText = " Suppressed: hits don't give the squad away or provoke the target's group.";

            var bullpup = new WeaponDef
            {
                Key = "BullpupRifle",
                IdName = ArsenalIds.BullpupRifle,
                Template = ResourceID.eq_assault_rifle,
                LooksLike = ResourceID.eq_assault_rifle,
                Name = "Bullpup Rifle",
                Description = "An assault rifle rebuilt into a bullpup stock: the action sits behind the grip, so it keeps its " +
                              "full-length barrel in a gun short enough to swing round any corner. Fitted with a red dot sight " +
                              "and a tactical grip with an aiming laser. The best gun for clearing buildings: full rifle " +
                              "rounds, fired faster than any other squad gun, never misses up close, hits more often at night, " +
                              "and enemies in a building react later to it. No bayonet.",
                Damage = 1f,           // 45: full rifle rounds
                Reach = 1f,            // 75
                AttackSpeed = 1.25f,   // cooldown 0.8 s: 56 damage/s (CQB assault rifle 52, CQB Operator Rifle 48)
                HitChanceBonus = 0.15f,
                PriorityBonus = 4,     // 10: picked over every other squad gun
                RecipeCost = "eq_assault_rifle:1" + cqbKits + ",res_metal:2", // the bullpup chassis
                RecipeTime = 0.5f,     // assault rifle recipe × 0.5: more work than fitting kits
                Research = ArsenalIds.GunsmithingResearch,
            };
            ApplyBuildTraits(bullpup, cqb: true, bayonet: false, bipod: false, grip: true);
            bullpup.IndoorEnemyDelay = indoorDelay;
            Weapons.Add(bullpup);

            WeaponDef suppressedAr = Weapons.First(w => w.IdName == ArsenalIds.SuppressedAssaultRifle);
            WeaponDef suppressed = Suppressed("SuppressedBullpupRifle", ArsenalIds.SuppressedBullpupRifle, bullpupId,
                ResourceID.eq_assault_rifle, "Suppressed Bullpup Rifle", suppressedAr.SoundFiles);
            suppressed.Description = bullpup.Description + suppressedText;
            suppressed.AltRecipeCost = ArsenalIds.SuppressedAssaultRifle + ":1" + cqbKits + ",res_metal:2"; // or rebuild a suppressed rifle
            suppressed.Research = ArsenalIds.GunsmithingResearch;
            ApplyBuildTraits(suppressed, cqb: true, bayonet: false, bipod: false, grip: true);
            suppressed.CloseRange = 1f; // already in the rifle it's made from
            suppressed.IndoorEnemyDelay = indoorDelay;
            Weapons.Add(suppressed);

            var marksman = new WeaponDef
            {
                Key = "MarksmanBullpupRifle",
                IdName = ArsenalIds.MarksmanBullpupRifle,
                Template = bullpupId,
                LooksLike = ResourceID.eq_assault_rifle,
                Name = "Marksman Bullpup Rifle",
                Description = "A Bullpup Rifle with a low-power variable scope and a bipod grip. It keeps everything the Bullpup " +
                              "does up close, and reaches like a Marksman rifle: the low-power scope doesn't slow its fire, " +
                              "and it hits harder once settled on the bipod.",
                Reach = 1.2f,          // 90
                HitChanceBonus = 0.1f,
                PriorityBonus = 1,     // 11: above the plain Bullpup
                RecipeCost = ArsenalIds.BullpupRifle + ":1" + marksmanKits,
                RecipeTime = 0.3f,
                Research = ArsenalIds.GunsmithingResearch,
            };
            ApplyBuildTraits(marksman, cqb: true, bayonet: false, bipod: false, grip: true);
            marksman.CloseRange = 1f;  // the Bullpup's already
            marksman.IndoorEnemyDelay = indoorDelay;
            marksman.SetUpTime = 2f;   // the Marksman bipod
            marksman.SetUpDamage = 0.15f;
            Weapons.Add(marksman);

            WeaponDef suppressedMarksman = Suppressed("SuppressedMarksmanBullpupRifle", ArsenalIds.SuppressedMarksmanBullpupRifle, marksmanId,
                ResourceID.eq_assault_rifle, "Suppressed Marksman Bullpup Rifle", suppressedAr.SoundFiles);
            suppressedMarksman.Description = marksman.Description + suppressedText;
            suppressedMarksman.AltRecipeCost = ArsenalIds.SuppressedBullpupRifle + ":1" + marksmanKits; // or scope a suppressed Bullpup
            suppressedMarksman.Research = ArsenalIds.GunsmithingResearch;
            ApplyBuildTraits(suppressedMarksman, cqb: true, bayonet: false, bipod: false, grip: true);
            suppressedMarksman.CloseRange = 1f;
            suppressedMarksman.IndoorEnemyDelay = indoorDelay;
            suppressedMarksman.SetUpTime = 2f;
            suppressedMarksman.SetUpDamage = 0.15f;
            Weapons.Add(suppressedMarksman);
        }

        /// <summary>
        /// The USAS-12 automatic shotgun: each attack is a 5-shell burst at its real 360 rounds a minute, so a 10-round
        /// magazine is two bursts, then a change that holds every attack back. The CQB build adds a red dot, a tactical
        /// grip, a bayonet and a 20-round drum (four bursts).
        ///   shotgun: dmg 140 close / 20 far, reach 50, hit 0.9, cooldown 1.8, 3 ammo/shot, priority 5; recipe wood 1, metal 5
        /// </summary>
        private static void Usas12()
        {
            var usas = new WeaponDef
            {
                Key = "Usas12",
                IdName = ArsenalIds.Usas12,
                Template = ResourceID.eq_shotgun,
                LooksLike = ResourceID.eq_shotgun,
                SoundFiles = "Shared/usas12_0*.mp3", // one shot per shell, picked at random
                Name = "USAS-12",
                Description = "A fully automatic 12-gauge combat shotgun fed from a 10-round box magazine. It fires five-shell " +
                              "bursts that shred anything up close, and empties the magazine in two of them, then has to stop " +
                              "to change it. Eats ammo. Heavy.",
                Damage = 2.2f,         // 308 close / 44 far per 5-shell burst (lighter loads, and not every pellet lands)
                AttackSpeed = 1.5f,    // a burst every 1.2 s
                AmmoPerShot = 5f,      // 15 ammo per burst: 5 shotgun shells
                RoundsPerAttack = 5,   // 5 shells per burst...
                CyclicRate = 360f,     // ...at the USAS-12's 360 rounds a minute: 0.83 s of fire
                SpeedPenalty = 0.05f,
                PriorityBonus = 1,     // 6: over the shotgun
                RoundsPerReload = 10,  // the box magazine: two bursts...
                ReloadTime = 5f,       // ...then 5 s: 616 damage per 7.4 s cycle, ~83 damage/s (shotgun 78), ~250 while firing
                RecipeCost = "res_wood:1,res_metal:7", // shotgun + 2 metal for the automatic action
                RecipeTime = 1.4f,
                Research = ArsenalIds.GunsmithingResearch,
            };
            Weapons.Add(usas);

            var cqb = new WeaponDef
            {
                Key = "CqbUsas12",
                IdName = ArsenalIds.CqbUsas12,
                Template = Find(ArsenalIds.Usas12),
                LooksLike = ResourceID.eq_shotgun,
                SoundFiles = "Shared/usas12_0*.mp3", // one shot per shell, picked at random
                Name = "CQB USAS-12",
                Description = "A USAS-12 fitted with a red dot sight, a tactical grip with an aiming laser, a bayonet and a " +
                              "20-round drum: four bursts between reloads, though the drum takes longer to change. Built " +
                              "for close quarters: fires faster, never misses up close, shows an aiming laser and hits more " +
                              "often at night, stabs with the bayonet in melee, and enemies in a building react later to it.",
                AttackSpeed = 1.15f,   // a burst every 1.04 s
                HitChanceBonus = 0.1f, // 0.9 -> 1.0
                PriorityBonus = 1,     // 7
                RoundsPerAttack = 5,   // set per item, not copied
                CyclicRate = 360f,
                RoundsPerReload = 20,  // the drum: four bursts...
                ReloadTime = 6f,       // ...and slower to change: 1232 damage per 10.2 s cycle, ~121 damage/s
                BladeWhileReloading = false, // a drum change, not a breech: no stabbing mid-reload either
                RecipeCost = $"{ArsenalIds.Usas12}:1,{ArsenalIds.RedDot}:1,{ArsenalIds.TacticalGrip}:1,{ArsenalIds.Bayonet}:1,res_metal:2", // + the drum
                RecipeTime = 0.4f,
                Research = ArsenalIds.GunsmithingResearch,
            };
            ApplyBuildTraits(cqb, cqb: true, bayonet: true, bipod: false, grip: true);
            cqb.SpeedPenalty = 0.05f;  // set per item, not copied
            Weapons.Add(cqb);
        }

        /// <summary>Build traits that live on the definition rather than in the copied stats.</summary>
        private static void ApplyBuildTraits(WeaponDef def, bool cqb, bool bayonet, bool bipod, bool grip)
        {
            if (!cqb)
            {
                if (bipod)
                {
                    def.SetUpTime = 2f;      // settled on the bipod...
                    def.SetUpDamage = 0.15f; // ...every shot hits harder
                }
                if (grip)
                {
                    def.Laser = true;
                }
                return;
            }
            def.CloseRange = 1.25f;
            def.Laser = true;
            def.NightHitChanceBonus = 0.1f;
            def.IndoorEnemyDelay = 2f;
            if (bayonet)
            {
                def.MeleeTemplate = ResourceID.eq_polearm; // stabbing: 64 per thrust (polearm 80), polearm reach
                def.MeleeDamage = 0.8f;
                def.MeleeReach = 1f;
                def.MeleeAttackSpeed = 1f;
            }
        }

        private static WeaponDef Suppressed(string key, string idName, ResourceID baseGun, ResourceID looksLike, string name, string soundFiles)
        {
            WeaponDef baseDef = Weapons.FirstOrDefault(w => w.IdName == baseGun.ToString());
            return new WeaponDef
            {
                Key = key,
                IdName = idName,
                Template = baseGun,
                LooksLike = looksLike,
                ModelLike = looksLike,
                FlashLike = baseDef?.FlashLike ?? ResourceID.None,
                SoundFiles = soundFiles,
                Name = name,
                Description = "Fitted with a suppressor and loaded with subsonic rounds: slightly less damage and range. " +
                              "Suppressed: hits don't give the squad away, don't make the target's group fight back, " +
                              "and don't turn neutral groups hostile.",
                Damage = 0.9f,
                Reach = 0.95f,
                PriorityBonus = 0,
                RecipeCost = $"{baseGun}:1,{ArsenalIds.Suppressor}:1",
                RecipeTime = 0.3f,
                Research = ArsenalIds.SuppressorsResearch,
                Silenced = true,
                MuzzleFlash = false,
            };
        }
    }
}
