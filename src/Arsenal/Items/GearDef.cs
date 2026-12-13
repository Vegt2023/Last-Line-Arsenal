using BepInEx.Configuration;
using Gameplay.GameResources;
using UnityEngine;

namespace Arsenal.Items
{
    /// <summary>
    /// Armour: a copy of a vanilla gear item with its own protection, durability and weight, plus
    /// an optional look (shader indices on the character mesh) and optional night-ops kit.
    /// </summary>
    internal sealed class GearDef : ItemDef
    {
        // Protection (vanilla riot gear: ranged 0.9, melee 0.6, 110 hp per crate; plate: 0.6 / 0.9 / 170, 0.2 slow)
        public float RangedProtection;
        public float MeleeProtection;
        public float Durability;
        public float SpeedPenalty;

        // Look: the game draws clothes and armour by indices into the character's textures.
        // -1 = leave it to the game.
        public int LookClothes = -1;  // _TextureID: outfit texture, 0-10
        public int LookChest = -1;    // _ChestAccessoriesID: 0-3 civilian, 4 protectors, 5 riot gear, 6 plate
        public int LookHead = -1;     // _HeadAccessoriesID: 0 = bare, 1-7 hats/hair

        // Night-ops kit (night vision / thermals): no flashlight, aiming lasers, the building-clearing modifiers
        public bool NightOps;
        public float IndoorDamage = 0.25f;  // night-ops only: damage in fights inside buildings (0.25 = +25%, negative = a penalty)
        public float IndoorEnemyDelay = 3f; // night-ops only: seconds before the enemies inside can strike back
        public bool Laser;                  // aiming laser without the rest of the night-ops kit
        public bool NoLaser;                // night-ops kit whose aiming laser starts switched off (stealth)

        // Perks (0 / false = none; only perks an armour has get config entries)
        public float SpeedBonus;          // walking speed, when the whole squad wears armour with a bonus (the smallest counts)
        public float VisionBonus;         // squad view range (fog of war reveal and how far it spots enemies)
        public float Camouflage;          // metres: enemies further away than this can't pick the wearer as a target
        public float CamouflageReveal;    // seconds the camouflage is off after the wearer fires a loud weapon
        public bool CamouflageNightOnly;  // the camouflage only works in the dark
        public float SquadHeal;           // heals the squad out of combat, as a multiple of the game's night-rest healing
        public bool SicknessImmune;       // can't catch the colony's sickness (which pulls squad members off duty)
        public float SunProtection;       // share of sun damage blocked (0-1)
        public float BlastProtection;     // share of explosion damage blocked (0-1)
        public float NightVision;         // share (0-1) of the night view-range penalty the wearer's squad ignores
        public float NightDamage;         // extra ranged damage at night (thermal sights)
        public float ReachBonus;          // wearer's ranged reach (0.15 = +15%), stacks with the Sharpshooter skill
        public float SteadyAimDamage;     // extra ranged damage once the wearer has held still for SteadyAimDelay seconds
        public float SteadyAimDelay;
        public float RotaryDamage;        // extra damage with rotary guns: more of each burst on target (0.15 = +15%)
        public float HeavyScatterCut;     // heavy weapons: blasts and rounds land this much closer to the aim point (0.5 = half the scatter)
        public float HeavyCooldownCut;    // heavy weapons: this much less time between shots (0.15 = 15% less)
        public float WeaponLoadCut;       // share of the carried weapon's movement penalty taken off (0.5 = half)
        public float MeleeDamage;         // extra melee damage (0.5 = +50%)
        public float DrawFire;            // metres: enemies picking a target treat the wearer as this much closer (loud, draws fire)
        public float AmmoCapacity;        // extra ammo the wearer carries, as a share of the gun's magazine (0.5 = +50%)
        public int SquadCarry;            // extra crate slots the wearer adds to the squad's inventory (loot, spare crates)

        public ConfigEntry<float> CfgRanged, CfgMelee, CfgDurability, CfgSpeedPenalty;
        public ConfigEntry<int> CfgLookClothes, CfgLookChest, CfgLookHead;
        public ConfigEntry<bool> CfgHideFlashlight, CfgLasers, CfgIndoorNightOnly;
        public ConfigEntry<float> CfgIndoorDamage, CfgIndoorEnemyDelay;
        public ConfigEntry<float> CfgSpeedBonus, CfgVision, CfgCamouflage, CfgCamouflageReveal, CfgSquadHeal, CfgSunProtection, CfgBlastProtection;
        public ConfigEntry<bool> CfgSicknessImmune, CfgCamouflageNightOnly;
        public ConfigEntry<float> CfgNightVision, CfgNightDamage, CfgReachBonus, CfgSteadyAimDamage, CfgSteadyAimDelay;
        public ConfigEntry<float> CfgRotaryDamage, CfgHeavyScatterCut, CfgHeavyCooldownCut, CfgWeaponLoadCut, CfgMeleeDamage, CfgDrawFire;
        public ConfigEntry<float> CfgAmmoCapacity;
        public ConfigEntry<int> CfgSquadCarry;

        public bool HasLaser => CfgLasers != null && CfgLasers.Value;

        protected override string SectionPrefix => "Gear.";

        public override void Bind(ConfigFile config)
        {
            base.Bind(config);
            CfgRanged = config.Bind(Section, "RangedProtection", RangedProtection,
                new ConfigDescription("Chance (0-1) that the armour stops a ranged hit. Riot gear 0.9, plate 0.6.", new AcceptableValueRange<float>(0f, 1f)));
            CfgMelee = config.Bind(Section, "MeleeProtection", MeleeProtection,
                new ConfigDescription("Chance (0-1) that the armour stops a melee hit. Riot gear 0.6, plate 0.9.", new AcceptableValueRange<float>(0f, 1f)));
            CfgDurability = config.Bind(Section, "Durability", Durability,
                "Damage one piece absorbs before it's used up. Riot gear 110, plate 170.");
            CfgSpeedPenalty = config.Bind(Section, "MovementPenalty", SpeedPenalty,
                new ConfigDescription("How much it slows the squad (0-1). Riot gear 0, plate 0.2.", new AcceptableValueRange<float>(0f, 0.9f)));

            CfgLookClothes = config.Bind(Section, "LookOutfit", LookClothes,
                new ConfigDescription("Outfit texture worn with this armour (0-10). -1 keeps the character's own clothes. " +
                                      "Try outfits in the test spawner (Ctrl+F8).", new AcceptableValueRange<int>(-1, 10)));
            CfgLookChest = config.Bind(Section, "LookArmour", LookChest,
                new ConfigDescription($"Armour model: 4 protectors, 5 riot gear, 6 plate (0-3 are civilian chest items). -1 uses the {Template} model.",
                    new AcceptableValueRange<int>(-1, 6)));
            CfgLookHead = config.Bind(Section, "LookHead", LookHead,
                new ConfigDescription("Head variant (0 bare, 1-7 the game's hats/hair). -1 lets the game decide.", new AcceptableValueRange<int>(-1, 7)));

            BindPerks(config);
            if (NightOps || Laser)
            {
                CfgLasers = config.Bind(Section, "AimingLasers", !NoLaser,
                    "Wearers show an aiming laser on the target they're locked onto (colour, width and night-only in [Lasers]).");
            }
            if (!NightOps)
            {
                return;
            }
            CfgHideFlashlight = config.Bind(Section, "NoFlashlight", true,
                "Wearers use night vision instead of a flashlight: a squad whose point man wears this armour walks dark at night.");
            if (IndoorDamage > 0f)
            {
                CfgIndoorDamage = config.Bind(Section, "BuildingClearingDamageBonus", IndoorDamage,
                    new ConfigDescription("Breach & clear: extra damage (0.25 = +25%) wearers deal in fights inside buildings.",
                        new AcceptableValueRange<float>(0f, 3f)));
            }
            else if (IndoorDamage < 0f)
            {
                CfgIndoorDamage = config.Bind(Section, "IndoorDamagePenalty", -IndoorDamage,
                    new ConfigDescription("Clumsy in close quarters: wearers deal this much less damage (0.25 = -25%) in fights inside buildings.",
                        new AcceptableValueRange<float>(0f, 0.9f)));
            }
            if (IndoorEnemyDelay > 0f)
            {
                CfgIndoorEnemyDelay = config.Bind(Section, "BuildingClearingEnemyDelay", IndoorEnemyDelay,
                    new ConfigDescription("Breach & clear: seconds of a building fight before the enemies inside can strike back, " +
                                          "when a wearer is in there (the game's fights inside last up to 20 s).",
                        new AcceptableValueRange<float>(0f, 20f)));
            }
            if (IndoorDamage > 0f || IndoorEnemyDelay > 0f)
            {
                CfgIndoorNightOnly = config.Bind(Section, "BuildingClearingBonusNightOnly", false,
                    "Only give the building-clearing bonus at night. Off: buildings are dark inside, so it applies around the clock.");
            }
        }

        /// <summary>Damage modifier in fights inside buildings: positive = the breach &amp; clear bonus, negative = a penalty.</summary>
        public float IndoorDamageModifier =>
            CfgIndoorDamage == null ? 0f : IndoorDamage < 0f ? -CfgIndoorDamage.Value : CfgIndoorDamage.Value;

        public override void ResetBalance()
        {
            base.ResetBalance();
            foreach (ConfigEntryBase entry in new ConfigEntryBase[] { CfgRanged, CfgMelee, CfgDurability, CfgSpeedPenalty, CfgDrawFire, CfgIndoorDamage, CfgAmmoCapacity, CfgSquadCarry })
            {
                Reset(entry);
            }
        }

        /// <summary>Puts the look back to Arsenal's defaults (used once when those defaults change).</summary>
        public void ResetLook()
        {
            Reset(CfgLookClothes);
            Reset(CfgLookChest);
            Reset(CfgLookHead);
        }

        private void BindPerks(ConfigFile config)
        {
            if (SpeedBonus > 0f)
            {
                CfgSpeedBonus = config.Bind(Section, "SquadSpeedBonus", SpeedBonus,
                    new ConfigDescription("Walking speed bonus (0.1 = +10%). Only when every member of the squad wears armour with a speed bonus.",
                        new AcceptableValueRange<float>(0f, 1f)));
            }
            if (VisionBonus > 0f)
            {
                CfgVision = config.Bind(Section, "SquadViewRangeBonus", VisionBonus,
                    new ConfigDescription("View range bonus for the wearer's squad (0.3 = +30%): reveals more of the map and spots enemies sooner.",
                        new AcceptableValueRange<float>(0f, 3f)));
            }
            if (Camouflage > 0f)
            {
                CfgCamouflage = config.Bind(Section, "CamouflageRange", Camouflage,
                    new ConfigDescription("Enemies further away than this (metres) can't pick the wearer as a target. 0 turns it off. " +
                                          "For scale: pistol reach 50, assault rifle 75.", new AcceptableValueRange<float>(0f, 200f)));
                CfgCamouflageReveal = config.Bind(Section, "CamouflageRevealTime", CamouflageReveal,
                    new ConfigDescription("Seconds the camouflage stops working after the wearer fires an unsuppressed weapon.",
                        new AcceptableValueRange<float>(0f, 60f)));
                if (CamouflageNightOnly)
                {
                    CfgCamouflageNightOnly = config.Bind(Section, "CamouflageNightOnly", true,
                        "The camouflage only works at night (a wearer with no flashlight is hard to pick out in the dark).");
                }
            }
            if (NightVision > 0f)
            {
                CfgNightVision = config.Bind(Section, "SquadNightVision", NightVision,
                    new ConfigDescription("Night vision: share (0-1) of the game's night view-range penalty the wearer's squad ignores. " +
                                          "1 = the squad sees as far at night as by day.", new AcceptableValueRange<float>(0f, 1f)));
            }
            if (NightDamage > 0f)
            {
                CfgNightDamage = config.Bind(Section, "NightDamageBonus", NightDamage,
                    new ConfigDescription("Thermal sights: extra damage (0.2 = +20%) the wearer deals with ranged weapons at night.",
                        new AcceptableValueRange<float>(0f, 3f)));
            }
            if (ReachBonus > 0f)
            {
                CfgReachBonus = config.Bind(Section, "ReachBonus", ReachBonus,
                    new ConfigDescription("Rangefinder and wind meter: extra reach (0.15 = +15%) for the wearer's ranged weapons. " +
                                          "Adds to the Sharpshooter skill.", new AcceptableValueRange<float>(0f, 2f)));
            }
            if (SteadyAimDamage > 0f)
            {
                CfgSteadyAimDamage = config.Bind(Section, "SteadyAimDamageBonus", SteadyAimDamage,
                    new ConfigDescription("Steady aim: extra ranged damage (0.3 = +30%) once the wearer has held its position for a while.",
                        new AcceptableValueRange<float>(0f, 3f)));
                CfgSteadyAimDelay = config.Bind(Section, "SteadyAimDelay", SteadyAimDelay,
                    new ConfigDescription("Seconds the wearer must hold its position before steady aim kicks in.",
                        new AcceptableValueRange<float>(0f, 60f)));
            }
            if (RotaryDamage > 0f)
            {
                CfgRotaryDamage = config.Bind(Section, "RotaryDamageBonus", RotaryDamage,
                    new ConfigDescription("Support harness: extra damage with rotary guns (0.15 = +15%): the gun is held on target, " +
                                          "so more of each burst lands.", new AcceptableValueRange<float>(0f, 3f)));
            }
            if (HeavyScatterCut > 0f)
            {
                CfgHeavyScatterCut = config.Bind(Section, "HeavyWeaponScatterCut", HeavyScatterCut,
                    new ConfigDescription("Heavy weapons (launchers, 20 mm, anti-materiel rifles): their blasts land this much closer " +
                                          "to the aim point (0.5 = half the scatter).", new AcceptableValueRange<float>(0f, 1f)));
            }
            if (HeavyCooldownCut > 0f)
            {
                CfgHeavyCooldownCut = config.Bind(Section, "HeavyWeaponRecoveryBonus", HeavyCooldownCut,
                    new ConfigDescription("Heavy weapons: less recoil and sway, so this much less time between shots (0.15 = 15% less).",
                        new AcceptableValueRange<float>(0f, 0.9f)));
            }
            if (WeaponLoadCut > 0f)
            {
                CfgWeaponLoadCut = config.Bind(Section, "WeaponLoadCut", WeaponLoadCut,
                    new ConfigDescription("Share (0-1) of the carried weapon's movement penalty the frame takes off (0.5 = half). " +
                                          "The armour's own penalty still counts.", new AcceptableValueRange<float>(0f, 1f)));
            }
            if (MeleeDamage > 0f)
            {
                CfgMeleeDamage = config.Bind(Section, "MeleeDamageBonus", MeleeDamage,
                    new ConfigDescription("Extra melee damage (0.5 = +50%).", new AcceptableValueRange<float>(0f, 5f)));
            }
            if (DrawFire > 0f)
            {
                CfgDrawFire = config.Bind(Section, "DrawFire", DrawFire,
                    new ConfigDescription("Loud: enemies picking a target treat the wearer as this many metres closer than they are, " +
                                          "so they shoot at the wearer first. 0 = off.", new AcceptableValueRange<float>(0f, 100f)));
            }
            if (AmmoCapacity > 0f)
            {
                CfgAmmoCapacity = config.Bind(Section, "AmmoCapacityBonus", AmmoCapacity,
                    new ConfigDescription("Extra ammo the wearer carries for their gun (0.5 = +50% of its magazine): they fight longer " +
                                          "before they need resupplying.", new AcceptableValueRange<float>(0f, 3f)));
            }
            if (SquadCarry > 0)
            {
                CfgSquadCarry = config.Bind(Section, "SquadCarrySlots", SquadCarry,
                    new ConfigDescription("Extra crates the wearer's squad can carry (the game gives a squad one per member): more loot " +
                                          "from a scavenging run, or more spare crates.", new AcceptableValueRange<int>(0, 5)));
            }
            if (SquadHeal > 0f)
            {
                CfgSquadHeal = config.Bind(Section, "SquadHealing", SquadHeal,
                    new ConfigDescription("Heals the wearer's squad while it isn't fighting, as a multiple of the healing the game gives " +
                                          "squads resting at night or indoors. Several medics don't stack.", new AcceptableValueRange<float>(0f, 10f)));
            }
            if (SicknessImmune)
            {
                CfgSicknessImmune = config.Bind(Section, "SicknessImmunity", true,
                    "Wearers can't catch the colony's sickness, which otherwise pulls sick members out of their squad.");
            }
            if (SunProtection > 0f)
            {
                CfgSunProtection = config.Bind(Section, "SunProtection", SunProtection,
                    new ConfigDescription("Share of the daytime sun damage blocked (0-1).", new AcceptableValueRange<float>(0f, 1f)));
            }
            if (BlastProtection > 0f)
            {
                CfgBlastProtection = config.Bind(Section, "BlastProtection", BlastProtection,
                    new ConfigDescription("Share of explosion damage blocked (0-1): exploding infected, mortars, grenades and mines.",
                        new AcceptableValueRange<float>(0f, 1f)));
            }
        }

        /// <summary>The armour model the game draws for this armour's template.</summary>
        public int TemplateChestLook
        {
            get
            {
                switch (Template)
                {
                    case ResourceID.eq_wear_protectors: return 4;
                    case ResourceID.eq_wear_riot_gear: return 5;
                    case ResourceID.eq_wear_plate: return 6;
                    default: return 0;
                }
            }
        }

        public float Perk(ConfigEntry<float> entry) => entry?.Value ?? 0f;
    }
}
