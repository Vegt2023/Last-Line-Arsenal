using BepInEx.Configuration;
using Gameplay.GameResources;
using UnityEngine;

namespace Arsenal.Items
{
    /// <summary>
    /// A new weapon, defined as a copy of a vanilla template weapon with its stats scaled.
    /// Scaling (rather than absolute numbers) keeps the item sensible across game balance updates.
    /// </summary>
    internal sealed class WeaponDef : ItemDef
    {
        // Presentation
        public ResourceID LooksLike;                    // vanilla weapon whose attack animations are used
        public ResourceID ModelLike = ResourceID.None;  // vanilla weapon whose model is shown; None = LooksLike
        public ResourceID SoundLike = ResourceID.None;  // vanilla weapon whose sounds are used; None = LooksLike
        public ResourceID FlashLike = ResourceID.None;  // vanilla weapon whose muzzle flash is used; None = LooksLike
        public string SoundFiles;                       // custom sound files under sounds/ ("Shared/a.mp3,Suppressed/b_*"); null = "<Key>/*"
        public float SoundPitch = 1f;                   // pitch of custom sounds
        public float SoundLoopStart, SoundLoopEnd;      // seconds; LoopEnd > 0 = one sustained sound per squad, looped while firing, cut when it stops
        public string SoundSlices = "";                 // "length@start,start,...": each attack plays one random slice of a long recording
        public float SliceLength;                       // parsed from SoundSlices
        public float[] SliceStarts = new float[0];
        public float SpinUp;                            // seconds before the first shot after idling (audio plays meanwhile)
        public float SpinDown = 1.5f;                   // game seconds the barrels keep turning after the last shot
        public string SpinOutSound;                     // sustained guns: the wind-down tail played when the ammo runs out mid-burst

        // Default balance (all relative to Template)
        public float Damage = 1f;
        public float Reach = 1f;
        public float AttackSpeed = 1f;   // >1 = attacks more often
        public float Initiative = 1f;
        public float HitChanceBonus;     // added to the template's minimum hit chance (0.1 = +10 points)
        public float Magazine = 1f;
        public float AmmoPerShot = 1f;   // ammo used per attack, relative to the template
        public float SpeedPenalty;       // absolute, 0.1 = squad moves 10% slower on foot
        public int PriorityBonus = 1;    // higher = squads pick it over the template

        // Special behaviour
        public bool Silenced;            // hits don't reveal the shooter or provoke the target's group
        public bool Suppressible = true; // false = no "Silenced" setting at all (too loud to suppress)
        public bool MuzzleFlash = true;
        public bool UsableInVehicle = true; // false = the squad can't fight with it from a vehicle (like melee and the mortar)
        public bool ArmourPiercing;      // the target's armour never stops its hits
        public bool Laser;               // tactical grip: aiming laser while firing (see [Lasers])
        public bool LaserInDaylight;     // the laser shows by day too, whatever [Lasers] NightOnly says (a targeting laser)
        public string LaserColor;        // own laser colour (hex RGB); null = [Lasers] Color
        public float AimTime;            // game seconds the gunner aims before each shot (the laser shows the target): time to cancel
        public float NightHitChanceBonus; // tactical grip: extra hit chance at night
        public float CloseRange = 1f;    // red dot: the always-hit range up close, relative to the template
        public float IndoorEnemyDelay;   // CQB build: seconds before enemies in a building fight can strike back
        public float StructureDamage = 1f; // damage multiplier against structures (walls, barricades, buildings)
        public float FarDamage = 1f;       // extra multiplier on the damage at the end of the reach (slugs carry their punch)
        public float SetUpTime;            // bipod: seconds the shooter must hold its position to be set up (0 = no set-up)
        public float SetUpDamage;          // bipod: extra damage once set up (0.15 = +15%)
        public float UnsetScatter = 1f;    // explosive: blast scatter multiplier when fired without being set up (90 mm)
        public bool Heavy;                 // a heavy weapon: the Heavy Gunner's harness steadies it (see GearDef)
        public bool TowerOnly;             // fires from towers and gates by itself, no guards needed; soldiers can't use it (Kit.Sentries)
        public int PostsPerSentry = 1;     // tower-only: guard posts each one takes up
        public float PowerDraw = 1f;       // tower-only: electricity each installed one draws, in searchlights (Kit.SentryPower)
        public int BurstRounds;            // tower-only arcing gun: visible rounds per burst, sharing ExplosionDamage (Kit.Sentries)
        public float BurstSpread;          // ...landing up to this many metres around the target

        // Launchers: explode where they hit (see Kit.Launchers)
        public float ExplosionRadius;      // metres; 0 = not explosive
        public float ExplosionDamage;      // the blast's damage pool, shared out among everything inside it
        public float BlastScatter;         // how far off a blast can land, as a share of the distance (0.05 = up to 5 m at 100 m)
        public float SafeDistance = -1f;   // never fired at anything closer (metres); -1 = 1.5 × the blast radius, at least 10 m
        public float ProjectileSpeed;      // metres per second, for the delay before the blast (0 = instant)
        public bool SingleUse;             // thrown away after one shot (the LAW)
        public bool QuietBlast;            // no explosion sound: the shot's own sound carries it (20 mm)
        public bool Arc;                   // fires a visible arcing round (the mortar's projectile) instead of a straight hit
        public float LaunchAngle = 20f;    // degrees above level for the arc
        public bool Straight;              // LaunchAngle is above the line to the target, not above level: no visible arc
                                           // an arcing weapon with a ProjectileSpeed fires flat at that speed and hits what it lands on
        public bool SmokeTrail;            // the round leaves a smoke trail (rockets)
        public ResourceID AmmoType = ResourceID.None; // own ammo instead of the template's
        public int MagazineSize = -1;      // set outright (-1 = the template's), before MagazineMultiplier
        public int AmmoUsed = -1;          // rounds per attack, set outright (-1 = the template's)

        // Hybrid weapons: a second, melee profile used when enemies are within its reach (or out of ammo)
        public ResourceID MeleeTemplate = ResourceID.None;
        public float MeleeDamage = 1f;
        public float MeleeReach = 1f;
        public float MeleeAttackSpeed = 1f;
        public int RoundsPerReload;      // shots before the gun must reload (0 = no reload): a hybrid's breech, a gun's magazine
        public float ReloadTime;         // game seconds the gun is unusable while reloading
        public int RoundsPerAttack = 1;  // automatic fire: rounds per attack, counted against RoundsPerReload
        public float CyclicRate;         // rounds per minute: the burst's shots and flashes are spread at this rate
        public bool BladeWhileReloading = true; // hybrids: the blade fights on during the reload; false = a magazine change pauses everything

        // Runtime
        public bool HasMeleeMode => MeleeTemplate != ResourceID.None;
        /// <summary>The reload stops the soldier attacking at all (a magazine change), rather than handing out the blade.</summary>
        public bool ReloadPausesAttacks => CfgRoundsPerReload != null && CfgRoundsPerReload.Value > 0 && !(HasMeleeMode && BladeWhileReloading);
        public bool IsGun => Template != ResourceID.eq_polearm && Template != ResourceID.eq_basic_melee_weapon;
        public ResourceID EffectiveSoundLike => SoundLike == ResourceID.None ? LooksLike : SoundLike;
        public ResourceID EffectiveModelLike => ModelLike == ResourceID.None ? LooksLike : ModelLike;
        public ResourceID EffectiveFlashLike => FlashLike == ResourceID.None ? LooksLike : FlashLike;
        public string DefaultSoundFiles => string.IsNullOrEmpty(SoundFiles) ? Key + "/*" : SoundFiles;
        public bool IsSustainedSound => SoundLoopEnd > SoundLoopStart && SoundLoopEnd > 0f;
        public bool IsSilenced => CfgSilenced != null && CfgSilenced.Value;
        public bool IsUsableInVehicle => CfgUsableInVehicle == null || CfgUsableInVehicle.Value;

        public ConfigEntry<float> CfgDamage, CfgReach, CfgAttackSpeed, CfgInitiative, CfgHitChance, CfgMagazine, CfgAmmoPerShot, CfgSpeedPenalty;
        public ConfigEntry<float> CfgMeleeDamage, CfgMeleeReach, CfgMeleeAttackSpeed, CfgReloadTime, CfgSoundVolume, CfgSoundPitch;
        public ConfigEntry<float> CfgSpinUp, CfgSpinDown;
        public ConfigEntry<string> CfgSoundFiles, CfgSoundLoop, CfgSoundSlices;
        public ConfigEntry<int> CfgPriorityBonus, CfgRoundsPerReload, CfgRoundsPerAttack;
        public ConfigEntry<float> CfgCyclicRate;
        /// <summary>Rounds each attack fires (1 for anything that isn't an automatic burst).</summary>
        public int RoundsEachAttack => CfgRoundsPerAttack != null ? Mathf.Max(1, CfgRoundsPerAttack.Value) : 1;
        public ConfigEntry<string> CfgModel, CfgAnimation;
        public ConfigEntry<bool> CfgSilenced, CfgUsableInVehicle, CfgArmourPiercing;
        public ConfigEntry<float> CfgStructureDamage, CfgFarDamage, CfgNightHitChance, CfgCloseRange, CfgIndoorEnemyDelay;
        public float IndoorDelay => CfgIndoorEnemyDelay?.Value ?? 0f;
        public ConfigEntry<bool> CfgLaser, CfgSingleUse, CfgHeavy, CfgLaserInDaylight;
        public ConfigEntry<float> CfgAimTime;
        public ConfigEntry<string> CfgLaserColor;
        public bool LaserShowsByDay => CfgLaserInDaylight != null && CfgLaserInDaylight.Value;
        /// <summary>The delay before a shot: the spin-up of a rotary gun, or the aim of a slow heavy weapon.</summary>
        public float WindUp => CfgSpinUp?.Value ?? CfgAimTime?.Value ?? 0f;
        public ConfigEntry<string> CfgSpinOutFiles;
        public bool IsHeavy => CfgHeavy != null && CfgHeavy.Value;
        public bool IsRotary => CfgSpinUp != null;
        public ConfigEntry<float> CfgExplosionRadius, CfgExplosionDamage, CfgBlastScatter, CfgProjectileSpeed, CfgLaunchAngle;
        public ConfigEntry<float> CfgSetUpTime, CfgUnsetScatter, CfgSetUpDamage, CfgSafeDistance;
        public float SafeDistanceValue => IsExplosive ? CfgSafeDistance?.Value ?? 0f : 0f;
        public bool IsArcing => Arc && CfgLaunchAngle != null;
        /// <summary>A visible round fired flat at a set speed (rockets, shells): it hits what it lands on, then explodes.</summary>
        public bool IsDirectFire => IsArcing && ProjectileSpeedValue > 0f;
        public ConfigEntry<bool> CfgSmokeTrail;
        public bool HasSmokeTrail => CfgSmokeTrail != null && CfgSmokeTrail.Value;
        public float ProjectileSpeedValue => CfgProjectileSpeed?.Value ?? ProjectileSpeed;
        public bool IsExplosive => CfgExplosionRadius != null && CfgExplosionRadius.Value > 0f;
        public bool IsSingleUse => CfgSingleUse != null && CfgSingleUse.Value;
        public float BlastScatterValue => CfgBlastScatter?.Value ?? 0f;
        public bool HasLaser => CfgLaser != null && CfgLaser.Value;
        public float NightHitChance => CfgNightHitChance?.Value ?? 0f;
        public bool IsArmourPiercing => CfgArmourPiercing != null && CfgArmourPiercing.Value;
        public float StructureDamageMultiplier => CfgStructureDamage?.Value ?? 1f;

        protected override string SectionPrefix => "Weapon.";

        public override void Bind(ConfigFile config)
        {
            string section = Section;
            CfgDamage = config.Bind(section, "DamageMultiplier", Damage,
                $"Damage per hit, relative to {Template}.");
            CfgReach = config.Bind(section, "ReachMultiplier", Reach,
                $"Attack range, relative to {Template}. For guns this also raises hit chance at every distance.");
            CfgAttackSpeed = config.Bind(section, "AttackSpeedMultiplier", AttackSpeed,
                $"Attacks per second, relative to {Template}. 1.5 = 50% faster.");
            CfgInitiative = config.Bind(section, "InitiativeMultiplier", Initiative,
                $"Who strikes first, relative to {Template}.");
            CfgSpeedPenalty = config.Bind(section, "MovementPenalty", SpeedPenalty,
                "How much slower the squad moves on foot while carrying it. 0.1 = 10% slower.");
            CfgPriorityBonus = config.Bind(section, "ChoicePriorityBonus", PriorityBonus,
                $"Added to {Template}'s weapon priority. Squads equip the highest-priority weapon in stock.");
            base.Bind(config);
            CfgModel = config.Bind(section, "ModelLooksLike", EffectiveModelLike.ToString(),
                "Which vanilla weapon's model the soldier holds. Models available: eq_basic_melee_weapon, eq_pistol, " +
                "eq_assault_rifle (also used by shotgun/sniper), eq_polearm, eq_mortar. Applies after a restart.");
            CfgAnimation = config.Bind(section, "AnimationLooksLike", LooksLike.ToString(),
                "Which vanilla weapon's attack animation plays when this weapon attacks. eq_assault_rifle/eq_shotgun = " +
                "rifle firing pose, eq_pistol = pistol, eq_polearm/eq_basic_melee_weapon = melee swing. Applies after a restart.");

            // Only guns get the gun-specific settings, to keep the melee sections short.
            if (IsGun)
            {
                CfgHitChance = config.Bind(section, "HitChanceBonus", HitChanceBonus,
                    $"Added to {Template}'s minimum hit chance. 0.1 = +10 percentage points at every range.");
                CfgMagazine = config.Bind(section, "MagazineMultiplier", Magazine,
                    $"Magazine size, relative to {Template}.");
                CfgAmmoPerShot = config.Bind(section, "AmmoPerShotMultiplier", AmmoPerShot,
                    $"Ammo used per attack, relative to {Template}.");
                if (Suppressible)
                {
                    CfgSilenced = config.Bind(section, "Silenced", Silenced,
                        "Hits don't reveal the shooter's squad, don't make the target's group fight back, and don't turn neutral groups hostile.");
                }
                CfgUsableInVehicle = config.Bind(section, "UsableInVehicle", UsableInVehicle,
                    "Whether soldiers can fight with it from inside a vehicle. If false they must dismount to use it " +
                    "(a vehicle's mounted gun still works).");
                if (ArmourPiercing)
                {
                    CfgArmourPiercing = config.Bind(section, "ArmourPiercing", true,
                        "The target's armour (riot gear, plate...) never stops its hits.");
                }
                if (Laser)
                {
                    CfgLaser = config.Bind(section, "AimingLaser", true,
                        "Shows an aiming laser on the target while firing (colour, width and night-only in [Lasers]).");
                    if (LaserColor != null)
                    {
                        CfgLaserColor = config.Bind(section, "AimingLaserColor", LaserColor,
                            "This weapon's laser colour as a hex RGB value (FF2A2A red, 39FF5A green). Empty = [Lasers] Color.");
                    }
                    if (LaserInDaylight)
                    {
                        CfgLaserInDaylight = config.Bind(section, "AimingLaserInDaylight", true,
                            "Shows the laser by day too, whatever [Lasers] NightOnly says, so you can see what it's aimed at.");
                    }
                }
                if (NightHitChanceBonus > 0f)
                {
                    CfgNightHitChance = config.Bind(section, "NightHitChanceBonus", NightHitChanceBonus,
                        new ConfigDescription("Extra hit chance at night (0.1 = +10 percentage points), from the laser.",
                            new AcceptableValueRange<float>(0f, 1f)));
                }
                if (CloseRange != 1f)
                {
                    CfgCloseRange = config.Bind(section, "CloseRangeMultiplier", CloseRange,
                        $"The range up close where every shot hits, relative to {Template} (never more than 80% of the reach).");
                }
                if (IndoorEnemyDelay > 0f)
                {
                    CfgIndoorEnemyDelay = config.Bind(section, "BuildingClearingEnemyDelay", IndoorEnemyDelay,
                        new ConfigDescription("Seconds of a building fight before the enemies inside can strike back, when someone " +
                                              "carrying this is in there (fights inside last up to 20 s).", new AcceptableValueRange<float>(0f, 20f)));
                }
                if (ExplosionRadius > 0f)
                {
                    CfgExplosionRadius = config.Bind(section, "ExplosionRadius", ExplosionRadius,
                        new ConfigDescription("Blast radius in metres. Applies after a restart.", new AcceptableValueRange<float>(0.5f, 50f)));
                    CfgExplosionDamage = config.Bind(section, "ExplosionDamage", ExplosionDamage,
                        "The blast's damage, shared out among everything inside it, nearest first. Applies after a restart.");
                    CfgSafeDistance = config.Bind(section, "SafeDistance", SafeDistance >= 0f ? SafeDistance : Mathf.Max(10f, ExplosionRadius * 1.5f),
                        new ConfigDescription(TowerOnly
                                ? "Safe zone: the sentry never targets anything closer to its tower or gate than this (metres). 0 = no rule."
                                : "Safety rule: never fired at anything closer than this (metres). Inside it the soldier " +
                                  "uses their melee weapon instead. 0 = no rule.", new AcceptableValueRange<float>(0f, 100f)));
                    CfgBlastScatter = config.Bind(section, "BlastScatter", BlastScatter,
                        new ConfigDescription(Arc && ProjectileSpeed <= 0f
                                ? "How far off target a round can land, as a share of the reach (0.04 = up to 3.4 m at 85 reach). Applies after a restart."
                                : "How far off target a blast can land, as a share of the distance (0.05 = up to 5 m at 100 m).",
                            new AcceptableValueRange<float>(0f, 0.5f)));
                    if (Arc)
                    {
                        CfgLaunchAngle = config.Bind(section, "LaunchAngle", LaunchAngle,
                            new ConfigDescription(Straight
                                    ? "The round flies along the line to its target, launched this many degrees above that line " +
                                      "(0.5 = practically straight; higher = a visible arc)."
                                    : ProjectileSpeed > 0f
                                    ? "The round is launched this many degrees above level: the higher, the more it climbs and drops " +
                                      "on its way (its speed stays ProjectileSpeed). Applies after a restart."
                                    : "The round flies in an arc, launched this many degrees above level: higher = a slower, " +
                                      "steeper lob. 20° takes about 2.5 s to reach 85 m. Applies after a restart.",
                                new AcceptableValueRange<float>(0.5f, 80f)));
                        if (ProjectileSpeed > 0f)
                        {
                            CfgProjectileSpeed = config.Bind(section, "ProjectileSpeed", ProjectileSpeed,
                                new ConfigDescription("Speed of the visible round in metres per second, whatever the distance. " +
                                                      "0 = a lob like the grenade launcher's.", new AcceptableValueRange<float>(0f, 1000f)));
                        }
                        if (SmokeTrail)
                        {
                            CfgSmokeTrail = config.Bind(section, "SmokeTrail", true, "The round leaves a smoke trail behind it.");
                        }
                    }
                    else
                    {
                        CfgProjectileSpeed = config.Bind(section, "ProjectileSpeed", ProjectileSpeed,
                            new ConfigDescription("Average speed of the round to the target, in metres per second: the blast goes off after " +
                                                  "distance ÷ speed seconds. 0 = straight away.", new AcceptableValueRange<float>(0f, 1000f)));
                    }
                }
                if (Heavy)
                {
                    CfgHeavy = config.Bind(section, "HeavyWeapon", true,
                        "Counts as a heavy weapon: Heavy Gunner armour steadies it (less blast scatter, faster follow-up shots).");
                }
                if (SingleUse)
                {
                    CfgSingleUse = config.Bind(section, "SingleUse", true,
                        "Thrown away after one shot: the soldier goes back to their melee weapon.");
                }
                if (AimTime > 0f)
                {
                    CfgAimTime = config.Bind(section, "AimTime", AimTime,
                        new ConfigDescription("Game seconds the gunner aims before each shot, with the laser on the target: time to " +
                                              "move the squad or pick another target and cancel the shot. 0 = fires at once.",
                            new AcceptableValueRange<float>(0f, 20f)));
                }
                if (SetUpTime > 0f)
                {
                    CfgSetUpTime = config.Bind(section, "SetUpTime", SetUpTime,
                        new ConfigDescription("Bipod: seconds the gunner must hold its position (within 2 m) before the weapon is set up. " +
                                              "0 = never needs setting up.", new AcceptableValueRange<float>(0f, 30f)));
                    if (SetUpDamage > 0f)
                    {
                        CfgSetUpDamage = config.Bind(section, "SetUpDamageBonus", SetUpDamage,
                            new ConfigDescription("Bipod: extra damage (0.15 = +15%) once set up.", new AcceptableValueRange<float>(0f, 3f)));
                    }
                    if (ExplosionRadius > 0f && UnsetScatter != 1f)
                    {
                        CfgUnsetScatter = config.Bind(section, "UnsetScatterMultiplier", UnsetScatter,
                            new ConfigDescription("Blast scatter when fired without being set up, as a multiple of BlastScatter.",
                                new AcceptableValueRange<float>(1f, 10f)));
                    }
                }
                if (FarDamage != 1f)
                {
                    CfgFarDamage = config.Bind(section, "FarDamageMultiplier", FarDamage,
                        "Extra multiplier on the damage at the far end of the reach (on top of DamageMultiplier); " +
                        "damage drops off from close range to there.");
                }
                if (StructureDamage != 1f)
                {
                    CfgStructureDamage = config.Bind(section, "StructureDamageMultiplier", StructureDamage,
                        "Damage multiplier against structures: walls, barricades, gates, buildings.");
                }
            }

            if (HasMeleeMode)
            {
                CfgMeleeDamage = config.Bind(section, "MeleeDamageMultiplier", MeleeDamage,
                    $"Melee mode damage, relative to {MeleeTemplate}.");
                CfgMeleeReach = config.Bind(section, "MeleeReachMultiplier", MeleeReach,
                    $"Melee mode reach, relative to {MeleeTemplate}. Enemies inside this range get the blade instead of the gun.");
                CfgMeleeAttackSpeed = config.Bind(section, "MeleeAttackSpeedMultiplier", MeleeAttackSpeed,
                    $"Melee mode attacks per second, relative to {MeleeTemplate}.");
            }

            if (HasMeleeMode || RoundsPerReload > 0)
            {
                CfgRoundsPerReload = config.Bind(section, "GunRoundsPerReload", RoundsPerReload,
                    "Shots the gun can fire before it has to reload. 0 = never reloads.");
                CfgReloadTime = config.Bind(section, "GunReloadTime", ReloadTime,
                    (HasMeleeMode && BladeWhileReloading
                        ? "Game seconds the gun can't fire while reloading. The blade still works during the reload. "
                        : "Game seconds the soldier can't attack while changing the magazine. ") +
                    "For scale: the vanilla shotgun fires every 1.8 s.");
            }

            if (RoundsPerAttack > 1)
            {
                CfgRoundsPerAttack = config.Bind(section, "RoundsPerAttack", RoundsPerAttack,
                    "Rounds fired in each attack (an automatic burst). They count against GunRoundsPerReload; the damage and " +
                    "ammo settings are for the whole burst. Each round plays its own shot and flash.");
                CfgCyclicRate = config.Bind(section, "CyclicRate", CyclicRate,
                    new ConfigDescription("Rounds per minute within a burst: how quickly its shots and flashes follow each other.",
                        new AcceptableValueRange<float>(60f, 1200f)));
            }

            if (SpinUp > 0f)
            {
                CfgSpinUp = config.Bind(section, "SpinUpTime", SpinUp,
                    "Game seconds the barrels spin up before the first shot after the gun has stopped. 0 = fires at once.");
                CfgSpinDown = config.Bind(section, "SpinDownTime", SpinDown,
                    "Game seconds the barrels keep turning after the last shot; firing again within this time needs no spin-up.");
                CfgSpinOutFiles = config.Bind(section, "CustomSpinDownSoundFiles", SpinOutSound ?? "",
                    "Sound played when the gun runs out of ammo mid-burst: the barrels whirring down instead of the sound just " +
                    "stopping. Files under BepInEx/plugins/Arsenal/sounds/, comma-separated. Empty = just cut the sound. Applies after a restart.");
            }

            CfgSoundFiles = config.Bind(section, "CustomSoundFiles", DefaultSoundFiles,
                "Custom firing sounds: files under BepInEx/plugins/Arsenal/sounds/, comma-separated, * wildcards allowed " +
                "(e.g. 'Shared/handgun_shot.mp3' or 'Suppressed/supressed_smg_*'). One is picked at random per shot. " +
                "If none of the files exist, the game's own sound is used. Applies after a restart.");
            CfgSoundLoop = config.Bind(section, "CustomSoundLoop",
                IsSustainedSound ? $"{SoundLoopStart:0.###}-{SoundLoopEnd:0.###}" : "",
                "For a long recording of continuous fire: 'start-end' in seconds of the part to loop while the squad keeps " +
                "firing (one sound per squad, cut off when they stop). Empty = each attack plays its own sound. Applies after a restart.");
            ParseLoop(CfgSoundLoop.Value);
            CfgSoundSlices = config.Bind(section, "CustomSoundSlices", SoundSlices,
                "For a long recording of continuous fire, played as separate bursts: 'length@start,start,...' in seconds. " +
                "Each attack plays a slice of that length from one of the starts, picked at random, then cuts off. " +
                "Put the starts just before a shot. Empty = the whole file. Applies after a restart.");
            ParseSlices(CfgSoundSlices.Value);
            CfgSoundVolume = config.Bind(section, "CustomSoundVolume", 1f,
                new ConfigDescription("Volume of the custom sounds.", new AcceptableValueRange<float>(0f, 2f)));
            CfgSoundPitch = config.Bind(section, "CustomSoundPitch", SoundPitch,
                new ConfigDescription("Pitch of the custom sounds. 1 = as recorded.", new AcceptableValueRange<float>(0.5f, 2f)));
        }

        public override void ResetBalance()
        {
            base.ResetBalance();
            foreach (ConfigEntryBase entry in new ConfigEntryBase[]
                     {
                         CfgDamage, CfgReach, CfgAttackSpeed, CfgInitiative, CfgHitChance, CfgMagazine, CfgAmmoPerShot, CfgSpeedPenalty,
                         CfgPriorityBonus, CfgStructureDamage, CfgFarDamage, CfgExplosionRadius, CfgExplosionDamage, CfgBlastScatter, CfgProjectileSpeed, CfgLaunchAngle, CfgSetUpTime, CfgUnsetScatter, CfgSetUpDamage, CfgSafeDistance, CfgNightHitChance, CfgLaserColor, CfgCloseRange, CfgIndoorEnemyDelay, CfgSilenced, CfgUsableInVehicle, CfgMeleeDamage, CfgMeleeReach, CfgMeleeAttackSpeed, CfgReloadTime, CfgRoundsPerReload,
                     })
            {
                Reset(entry);
            }
        }

        /// <summary>Puts the sound settings back to Arsenal's defaults (used when those defaults change).</summary>
        public void ResetSoundSettings()
        {
            CfgSoundFiles.Value = (string)CfgSoundFiles.DefaultValue;
            CfgSoundPitch.Value = (float)CfgSoundPitch.DefaultValue;
            CfgSoundLoop.Value = (string)CfgSoundLoop.DefaultValue;
            ParseLoop(CfgSoundLoop.Value);
            CfgSoundSlices.Value = (string)CfgSoundSlices.DefaultValue;
            ParseSlices(CfgSoundSlices.Value);
            if (CfgSpinOutFiles != null)
            {
                CfgSpinOutFiles.Value = (string)CfgSpinOutFiles.DefaultValue;
            }
        }

        private void ParseSlices(string text)
        {
            SliceLength = 0f;
            SliceStarts = new float[0];
            string[] parts = (text ?? "").Split('@');
            if (parts.Length != 2 || !TryParse(parts[0], out float length) || length <= 0f)
            {
                return;
            }
            var starts = new System.Collections.Generic.List<float>();
            foreach (string start in parts[1].Split(','))
            {
                if (TryParse(start, out float value) && value >= 0f)
                {
                    starts.Add(value);
                }
            }
            if (starts.Count > 0)
            {
                SliceLength = length;
                SliceStarts = starts.ToArray();
            }
        }

        private static bool TryParse(string text, out float value) =>
            float.TryParse(text.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);

        private void ParseLoop(string text)
        {
            SoundLoopStart = SoundLoopEnd = 0f;
            string[] parts = (text ?? "").Split('-');
            if (parts.Length == 2
                && float.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float start)
                && float.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float end)
                && end > start && start >= 0f)
            {
                SoundLoopStart = start;
                SoundLoopEnd = end;
            }
        }
    }
}
