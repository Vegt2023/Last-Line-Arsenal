using System;
using System.Collections.Generic;
using System.Linq;
using Arsenal.Items;
using Arsenal.Sounds;
using BepInEx.Configuration;
using Controllers;
using Controllers.Time;
using Data.Resorces;
using Gameplay.Buildings;
using Gameplay.Explosives.Explosions;
using Gameplay.GameResources;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Towers;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Combat.Projectiles;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using Gameplay.Units.Virtual;
using Gameplay.Units.Workers.WorkSystem.Works;
using Gameplay.Vehicles;
using HarmonyLib;
using UnityEngine;
using Utilities;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Arsenal.Kit
{
    /// <summary>
    /// Sentries: tower-only weapons (WeaponDef.TowerOnly) that fire with no crew.
    /// A tower or gate normally fires only through the guards inside it (DefenseWork calls TryToAttack with one of them,
    /// and the fire rate is the weapon's cooldown split among the guards). With a sentry selected, Arsenal fires it
    /// instead, once per installed sentry, whether guards are there or not. Sentries are installed straight from the
    /// stockrooms when selected (as many as the structure's guard posts allow, PostsPerSentry each) and go back when
    /// another weapon is chosen. Ammo comes from the stockrooms, as for any tower.
    ///  - Sentry Gun: a heavy MG; each burst hits like a guard's.
    ///  - GAU-8 Sentry: spins up, then each burst lobs a stream of the mortar's rounds (BurstRounds) over the burst's
    ///    sound, sharing the burst's damage; only some show the explosion effect, the rest deal their damage quietly.
    ///    Between bursts the barrels keep spinning (a cooling whirr); with nothing left to shoot they spin down.
    /// A targeting laser shows what each sentry tower is engaging.
    /// </summary>
    internal static class Sentries
    {
        public static ConfigEntry<int> CfgMaxPerStructure;
        public static ConfigEntry<bool> CfgCraters;
        public static ConfigEntry<float> CfgFriendlyDamage;

        /// <summary>Settings of a sentry that fires bursts of shells (the GAU-8).</summary>
        private sealed class BurstSettings
        {
            public ConfigEntry<int> Rounds, Effects;
            public ConfigEntry<float> Spread, BurstSeconds, SpinUpSeconds, CoolingPitch, RoundScale, ImpactInterval, BlastScale, ImpactPitch, ImpactVolume;
            public ConfigEntry<string> SpinFiles, SpinOutFiles, ImpactFiles;
        }

        private static readonly Dictionary<WeaponDef, BurstSettings> Bursts = new Dictionary<WeaponDef, BurstSettings>();

        private static Dictionary<ResourceID, WeaponDef> _defs;

        internal enum Spin { Idle, SpinningUp, Firing, Cooling }

        internal sealed class TowerState
        {
            public float Timer;
            public float NextInstall;
            public ICharacter Target;
            public float TargetUntil; // game time the beam stays on the last target without a new shot
            public readonly List<TowerLaser> Lasers = new List<TowerLaser>();
            public int LaserCount;    // lasers to draw: one per installed sentry, or per guard with a laser gun
            public bool Guards;       // lasers of guards (a laser gun, no sentries), not of sentries
            public float CombatUntil; // Time.time the lasers stay on without a fresh sign of a fight
            public Spin Spin;
            public float BurstEnd;
            public CustomSounds.SoundLoop Loop;
            public Vector3 Position;
            public float NextImpactSound;
            public float PowerDemand;  // the draw last reported to the power grid
            public float NextGridTry;  // Time.unscaledTime of the next try to join a power grid
            public Status Status;      // what it's doing, or why it's silent
            public float Power = 1f;   // its last power share
            public float AlertUntil = float.MinValue; // game time it stays on full power after its last sight of an enemy
        }

        /// <summary>What a sentry tower is doing, or why it's silent (logged when it changes, summed up on Sentry Control's panel).</summary>
        internal enum Status
        {
            Idle,        // nothing to shoot at
            Firing,
            NoPower,     // no share of the grid's power, or not on a grid
            NoOperators, // no operator at work at any Sentry Control
            NoAmmo,      // the stockrooms have none of its ammunition
            Busy,        // every operator is manning other towers
            NoShot,      // enemies in sight, but none it may shoot (no clear shot, or inside its safe zone)
        }

        private static string Describe(Status status, TowerState state, WeaponDef def, Weapon weapon)
        {
            switch (status)
            {
                case Status.NoPower: return $"silent: no power (share {state.Power:0.##}, its sentries draw {state.PowerDemand:0.##}; is it on a powered grid?)";
                case Status.NoOperators: return "silent: no operator at work at a Sentry Control";
                case Status.NoAmmo: return $"silent: no {weapon.AmmoResourceType} in the stockrooms";
                case Status.Busy: return "silent: every operator is manning other towers";
                case Status.NoShot: return $"holding fire: enemies in sight, but no clear shot outside its {def.SafeDistanceValue:0} m safe zone";
                case Status.Firing: return "firing";
                default: return "idle";
            }
        }

        private static void SetStatus(TowerState state, Status status, Structure structure, WeaponDef def, Weapon weapon)
        {
            if (state.Status == status)
            {
                return;
            }
            state.Status = status;
            if (status != Status.Idle)
            {
                Plugin.Log.LogInfo($"Sentries at {structure.name} ({def.Name}): {Describe(status, state, def, weapon)}.");
            }
        }

        /// <summary>No enemy seen lately (or not yet updated): its sentries draw only their standby power.</summary>
        public static bool OnStandby(StructureDefenceModule module) =>
            module == null || !States.TryGetValue(module, out TowerState state) || TimeController.GameplayTime >= state.AlertUntil;

        /// <summary>The power share the tower last had (1 until it has been updated) and its status.</summary>
        public static float PowerShare(StructureDefenceModule module) =>
            module != null && States.TryGetValue(module, out TowerState state) ? state.Power : 1f;

        /// <summary>What all sentries draw now, and would draw with every tower fighting (game units).</summary>
        public static void TotalPower(out float now, out float fighting)
        {
            now = fighting = 0f;
            foreach (StructureDefenceModule module in States.Keys)
            {
                Structure structure = module != null && IsSentryTower(module) ? ModuleStructure(module) : null;
                if (structure != null)
                {
                    now += SentryPower.Demand(structure);
                    fighting += SentryPower.FullDemand(structure);
                }
            }
        }

        /// <summary>The structure of a tower or gate's defence module.</summary>
        public static Structure StructureOf(StructureDefenceModule module) => module != null ? ModuleStructure(module) : null;

        /// <summary>What a sentry tower is doing now (Idle until it has been updated).</summary>
        public static Status StatusOf(StructureDefenceModule module) =>
            module != null && States.TryGetValue(module, out TowerState state) ? state.Status : Status.Idle;

        /// <summary>Sentry towers by status, for Sentry Control's panel: only the silent ones that need the player.</summary>
        public static string Problems()
        {
            int power = 0, ammo = 0, busy = 0, shot = 0;
            foreach (KeyValuePair<StructureDefenceModule, TowerState> pair in States)
            {
                if (pair.Key == null || !IsSentryTower(pair.Key))
                {
                    continue;
                }
                switch (pair.Value.Status)
                {
                    case Status.NoPower: power++; break;
                    case Status.NoAmmo: ammo++; break;
                    case Status.Busy: busy++; break;
                    case Status.NoShot: shot++; break;
                }
            }
            var parts = new List<string>();
            if (power > 0) parts.Add($"{power} without power");
            if (ammo > 0) parts.Add($"{ammo} out of ammo");
            if (busy > 0) parts.Add($"{busy} waiting for an operator");
            if (shot > 0) parts.Add($"{shot} with no clear shot");
            return parts.Count == 0 ? null : "Towers silent: " + string.Join(", ", parts);
        }

        internal sealed class TowerLaser
        {
            public LineRenderer Beam, Dot;
            public readonly OperatorKit.LaserAim Aim = new OperatorKit.LaserAim();
        }

        /// <summary>A sentry's resting laser lands this far out from its structure (metres).</summary>
        private const float RestDistance = 30f;

        private static readonly Dictionary<StructureDefenceModule, TowerState> States = new Dictionary<StructureDefenceModule, TowerState>();
        private static readonly List<StructureDefenceModule> Gone = new List<StructureDefenceModule>();

        private static readonly AccessTools.FieldRef<StructureAttackPerformer, StockroomsController> Stockrooms =
            AccessTools.FieldRefAccess<StructureAttackPerformer, StockroomsController>("_stockroomsController");
        private static readonly AccessTools.FieldRef<StructureAttackPerformer, ProjectilesController> Projectiles =
            AccessTools.FieldRefAccess<StructureAttackPerformer, ProjectilesController>("_projectilesController");
        private static readonly AccessTools.FieldRef<StructureDefenceModule, Structure> ModuleStructure =
            AccessTools.FieldRefAccess<StructureDefenceModule, Structure>("structure");
        private static readonly AccessTools.FieldRef<StructureDefenceModule, Transform[]> ShotPoints =
            AccessTools.FieldRefAccess<StructureDefenceModule, Transform[]>("shotPoints");
        private static readonly Func<StructureDefenceModule, Building> IgnoredForShots =
            AccessTools.Method(typeof(StructureDefenceModule), "GetBuildingToIgnoreForShotRaycast") is System.Reflection.MethodInfo ignored
                ? AccessTools.MethodDelegate<Func<StructureDefenceModule, Building>>(ignored) : null;
        private static readonly Action<StructureAttackPerformer, Weapon> RemoveAmmunition =
            AccessTools.MethodDelegate<Action<StructureAttackPerformer, Weapon>>(AccessTools.Method(typeof(StructureAttackPerformer), "RemoveAmmunition"));
        private static readonly Action<StructureDefenceModule, Weapon> ShowTracer =
            AccessTools.MethodDelegate<Action<StructureDefenceModule, Weapon>>(AccessTools.Method(typeof(StructureDefenceModule), "OnAttacked"));
        private static readonly System.Reflection.MethodInfo FindEnemy =
            AccessTools.Method(typeof(StructureDefenceModule), "GetRandomEnemyInNearestGroup");

        /// <summary>Game seconds between looks for a new target when there's none (the search isn't free).</summary>
        private const float IdleSearchInterval = 0.25f;

        /// <param name="newSoundDefaults">Arsenal's default sounds changed since this config was saved: apply them.</param>
        /// <param name="newBalance">Arsenal's balance defaults changed since this config was saved: apply them.</param>
        public static void Bind(ConfigFile config, bool newSoundDefaults, bool newBalance)
        {
            CfgMaxPerStructure = config.Bind("Weapon.SentryGun", "MaxPerStructure", 0,
                new ConfigDescription("Most sentries (of either kind) one tower or gate takes. 0 = as many as its guard posts allow.",
                    new AcceptableValueRange<int>(0, 10)));
            foreach (WeaponDef def in Definitions.Weapons.Where(d => d.TowerOnly))
            {
                SentryPower.Bind(config, def);
            }
            foreach (WeaponDef def in Definitions.Weapons.Where(d => d.TowerOnly && d.BurstRounds > 0))
            {
                string section = def.Section;
                Bursts[def] = new BurstSettings
                {
                    Rounds = config.Bind(section, "RoundsPerBurst", def.BurstRounds,
                        new ConfigDescription("Visible shells per burst. They share the burst's damage (ExplosionDamage), so " +
                                              "fewer shells hit harder each. Fewer = lighter on the frame rate.",
                            new AcceptableValueRange<int>(1, 150))),
                    Effects = config.Bind(section, "ExplosionEffectsPerBurst", 10,
                        new ConfigDescription("How many of a burst's shells show the explosion effect; the rest deal their damage " +
                                              "without it. Explosion effects are the heavy part for the frame rate.",
                            new AcceptableValueRange<int>(0, 150))),
                    Spread = config.Bind(section, "BurstSpread", def.BurstSpread,
                        new ConfigDescription("How far around the target the shells land, in metres.", new AcceptableValueRange<float>(0f, 20f))),
                    BurstSeconds = config.Bind(section, "BurstSeconds", 1.8f,
                        new ConfigDescription("Seconds over which a burst's shells leave the barrel (matches the firing sound).",
                            new AcceptableValueRange<float>(0.1f, 5f))),
                    SpinUpSeconds = config.Bind(section, "SpinUpSeconds", 0.8f,
                        new ConfigDescription("Seconds the barrels spin up before the first burst, from idle.", new AcceptableValueRange<float>(0f, 5f))),
                    CoolingPitch = config.Bind(section, "CoolingSpinPitch", 0.9f,
                        new ConfigDescription("Pitch of the spin sound between bursts (lower = winding down a little).",
                            new AcceptableValueRange<float>(0.5f, 1.5f))),
                    SpinFiles = config.Bind(section, "SpinSoundFiles", "Shared/gau8_spin.ogg",
                        "Looped while the barrels spin up and between bursts (files under BepInEx/plugins/Arsenal/sounds/). Empty = none."),
                    SpinOutFiles = config.Bind(section, "SpinOutSoundFiles", "Shared/gatling_spin_out.mp3",
                        "Played when it stops with nothing left to shoot. Empty = none."),
                    ImpactFiles = config.Bind(section, "ImpactSoundFiles", "Shared/gau8_impact.mp3",
                        "Shell impacts, one picked at random each time. The default is a rain of impacts about 1.4 s long " +
                        "with a fading tail; for a pop per shell try Shared/small_explosion_0*.mp3 with a short ImpactSoundInterval. " +
                        "Empty = silent impacts."),
                    ImpactInterval = config.Bind(section, "ImpactSoundInterval", 1f,
                        new ConfigDescription("While its shells keep landing, a new impact sound every this many seconds (from one tower). " +
                                              "Shorter than the sound itself, so each starts before the last fades and long firing " +
                                              "sounds like one unbroken rain. Short gaps (0.02) suit short sounds.",
                            new AcceptableValueRange<float>(0f, 3f))),
                    ImpactPitch = config.Bind(section, "ImpactPitchVariation", 0.12f,
                        new ConfigDescription("Each impact sound's pitch is off by up to this share either way (0.12 = ±12 %), so the " +
                                              "overlapping repeats don't sound the same.", new AcceptableValueRange<float>(0f, 0.5f))),
                    ImpactVolume = config.Bind(section, "ImpactVolumeVariation", 0.3f,
                        new ConfigDescription("Each impact sound is quieter by up to this share (0.3 = 70-100 % volume), at random.",
                            new AcceptableValueRange<float>(0f, 0.9f))),
                    RoundScale = config.Bind(section, "RoundSize", 0.3f,
                        new ConfigDescription("Size of its shells in flight, relative to the mortar's (trail included).",
                            new AcceptableValueRange<float>(0.05f, 1f))),
                    BlastScale = config.Bind(section, "ExplosionEffectSize", 0.35f,
                        new ConfigDescription("Size of each shell's explosion effect, relative to the game's usual explosion. " +
                                              "Looks only: the damage radius is ExplosionRadius.",
                            new AcceptableValueRange<float>(0.05f, 1f))),
                };
                CfgCraters ??= config.Bind(section, "Craters", false, "Whether its shells leave craters (many small decals per burst).");
                // A dumb clanker: its shells follow the game's friendly fire rules like any other explosion, but each one
                // only does a share of the game's blast damage to your own things, so a burst doesn't flatten its own tower.
                CfgFriendlyDamage ??= config.Bind(section, "FriendlyDamage", 0.2f,
                    new ConfigDescription("Share of the game's blast damage each shell does to things of yours it's allowed to hit " +
                                          "(the game decides that: towers and walls outside the zone, everything with friendly fire " +
                                          "on). 1 = full damage, like a mortar shell; 0 = none.", new AcceptableValueRange<float>(0f, 1f)));
                if (newSoundDefaults)
                {
                    BurstSettings burst = Bursts[def];
                    foreach (ConfigEntry<string> files in new[] { burst.SpinFiles, burst.SpinOutFiles, burst.ImpactFiles })
                    {
                        files.Value = (string)files.DefaultValue;
                    }
                    foreach (ConfigEntry<float> number in new[] { burst.ImpactInterval, burst.ImpactPitch, burst.ImpactVolume })
                    {
                        number.Value = (float)number.DefaultValue;
                    }
                }
            }
        }

        private static Dictionary<ResourceID, WeaponDef> Defs
        {
            get
            {
                if (_defs == null && ItemRegistry.HasWeapons)
                {
                    _defs = Definitions.Weapons.Where(d => d.TowerOnly && d.Available).ToDictionary(d => d.Id);
                }
                return _defs;
            }
        }

        public static bool IsSentry(ResourceID id) => id != ResourceID.None && Defs != null && Defs.ContainsKey(id);

        public static bool IsSentry(Weapon weapon) => weapon != null && IsSentry(weapon.ResourceType);

        public static bool IsSentryTower(StructureDefenceModule module) => module != null && IsSentry(module.SelectedWeapon);

        /// <summary>Sentries installed in all towers and gates.</summary>
        public static int InstalledCount()
        {
            int count = 0;
            foreach (StructureDefenceModule module in States.Keys)
            {
                if (module != null && IsSentryTower(module))
                {
                    Structure structure = ModuleStructure(module);
                    if (structure != null)
                    {
                        count += structure.ResourcesContainer.GetCratesCount(module.SelectedWeapon.ResourceType);
                    }
                }
            }
            return count;
        }

        /// <summary>A sentry tower with at least one sentry installed (without one, guards fire its basic weapon as usual).</summary>
        public static bool HasSentries(StructureDefenceModule module)
        {
            if (!IsSentryTower(module))
            {
                return false;
            }
            Structure structure = ModuleStructure(module);
            return structure != null && structure.ResourcesContainer.GetCratesCount(module.SelectedWeapon.ResourceType) > 0;
        }

        // ------------------------------------------------------------ every frame, per tower or gate

        public static void Tick(DefenseWork work)
        {
            IDefensible defensible = work.Defensible;
            StructureDefenceModule module = defensible?.DefenceModule;
            if (!IsSentryTower(module))
            {
                TrackGuards(defensible, module, work.Structure);
                return;
            }
            Structure structure = work.Structure;
            StructureAttackPerformer performer = module.StructureAttackPerformer;
            StockroomsController stockrooms = performer != null ? Stockrooms(performer) : null;
            if (structure == null || stockrooms == null || structure.Health == null || structure.Health.Hp <= 0f)
            {
                return;
            }
            Weapon weapon = module.SelectedWeapon;
            WeaponDef def = Defs[weapon.ResourceType];
            ResourcesContainer container = defensible.ResContainer;
            if (!States.TryGetValue(module, out TowerState state))
            {
                States[module] = state = new TowerState();
            }
            state.Position = structure.Position;

            Install(state, def, defensible, container, stockrooms);
            int sentries = container.GetCratesCount(def.Id);
            state.Guards = false;
            state.LaserCount = sentries;
            if (sentries <= 0)
            {
                state.Status = Status.Idle;
                SpinDown(state, def, quiet: true);
                return;
            }
            float power = SentryPower.Share(state, structure);
            state.Power = power;
            if (power <= 0f || (SentryControl.Active && SentryControl.Capacity <= 0))
            {
                SetStatus(state, power <= 0f ? Status.NoPower : Status.NoOperators, structure, def, weapon);
                // No electricity, or no operator at work anywhere:
                // the sentries are dead, their lasers off. The guards still hold fire (GuardsHoldFire).
                state.LaserCount = 0;
                state.Target = null;
                SpinDown(state, def, quiet: true);
                return;
            }
            Bursts.TryGetValue(def, out BurstSettings burst);
            float now = TimeController.GameplayTime;

            if (burst != null && state.Spin == Spin.Firing && now >= state.BurstEnd)
            {
                StartSpin(state, def, burst, burst.CoolingPitch.Value); // the barrels keep turning while it picks its next target
                state.Spin = Spin.Cooling;
            }

            state.Timer -= Time.deltaTime * TimeController.SpeedMultiplier * power; // short of power, it all runs slower
            for (int shot = 0; state.Timer <= 0f && shot < 4; shot++)
            {
                if (!stockrooms.Container.HasResource(weapon.AmmoResourceType) || !TryFindEnemy(module, structure, def, out ICharacter enemy))
                {
                    bool hostiles = HostilesInSight(module);
                    if (hostiles)
                    {
                        state.AlertUntil = now + SentryPower.StandbyAfter; // tracking them: off standby
                    }
                    SetStatus(state, !stockrooms.Container.HasResource(weapon.AmmoResourceType) ? (hostiles ? Status.NoAmmo : Status.Idle)
                                     : hostiles ? Status.NoShot : Status.Idle, structure, def, weapon);
                    state.Timer = IdleSearchInterval;
                    SpinDown(state, def, quiet: false); // nothing left to shoot
                    break;
                }
                int manned = SentryControl.Claim(module, sentries); // operators at Sentry Control
                if (manned <= 0)
                {
                    SetStatus(state, Status.Busy, structure, def, weapon);
                    state.Timer = IdleSearchInterval; // every operator is busy at other towers
                    SpinDown(state, def, quiet: false);
                    break;
                }
                state.Target = enemy;
                state.AlertUntil = now + SentryPower.StandbyAfter; // an enemy in its sights: full power
                SetStatus(state, Status.Firing, structure, def, weapon);
                if (burst != null && state.Spin == Spin.Idle && burst.SpinUpSeconds.Value > 0f)
                {
                    StartSpin(state, def, burst, 1f);
                    state.Spin = Spin.SpinningUp;
                    state.Timer = burst.SpinUpSeconds.Value;
                    state.TargetUntil = now + state.Timer + 1f;
                    break;
                }
                float cooldown = weapon.Stats.AttackCooldownGts / manned;
                if (burst != null)
                {
                    StopSpin(state);
                    FireBurst(state, burst, module, performer, structure, weapon, def, enemy);
                    state.Spin = Spin.Firing;
                    state.BurstEnd = now + Mathf.Min(burst.BurstSeconds.Value, cooldown);
                }
                else
                {
                    Fire(module, performer, structure, weapon, enemy);
                }
                state.Timer += cooldown;
                state.TargetUntil = now + cooldown + 1f;
            }
        }

        /// <summary>Tops the structure up with sentries from the stockrooms, about once a second.</summary>
        private static void Install(TowerState state, WeaponDef def, IDefensible defensible, ResourcesContainer container, StockroomsController stockrooms)
        {
            float now = Time.unscaledTime;
            if (now < state.NextInstall)
            {
                return;
            }
            state.NextInstall = now + 1f;
            int posts = defensible.CountMaxDefenceWorkersFromDraft();
            int max = posts / Mathf.Max(1, def.PostsPerSentry);
            if (CfgMaxPerStructure != null && CfgMaxPerStructure.Value > 0)
            {
                max = Mathf.Min(max, CfgMaxPerStructure.Value);
            }
            if (container.GetCratesCount(def.Id) >= max || !stockrooms.Container.HasResource(def.Id))
            {
                return;
            }
            if (!stockrooms.Container.TryRemoveResource(def.Id, 1f))
            {
                return;
            }
            if (!container.AddCrates(def.Id, 1, ResourceAddReason.None))
            {
                ReturnToStockrooms(stockrooms, def.Id, 1); // no room in the structure
            }
        }

        /// <summary>
        /// The tower's target, as the game picks it (a member of the nearest hostile group it can shoot), skipping anything
        /// inside the weapon's safe zone (SafeDistance from the structure).
        /// </summary>
        private static bool TryFindEnemy(StructureDefenceModule module, Structure structure, WeaponDef def, out ICharacter enemy)
        {
            enemy = null;
            float safe = def.SafeDistanceValue;
            if (safe > 0f && module.CollisionDetector != null && module.StructureAttackPerformer != null)
            {
                Vector3 centre = structure.Position;
                List<Vector3> muzzles = Muzzles(module, structure);
                Building under = IgnoredForShots != null ? IgnoredForShots(module) : null;   // a rooftop tower's own building
                module.CollisionDetector.SortGroupsByDistance(structure.transform.position);
                IReadOnlyList<IGroup> groups = module.CollisionDetector.Groups;
                for (int i = 0; i < groups.Count; i++)
                {
                    IGroup group = groups[i];
                    if (group == null || (group is Object unityGroup && unityGroup == null)
                        || group.AffiliationProvider.Get(Fraction.Player) != Affiliation.Hostile || group.IsInsideEnterable() || !group.CanBeAttacked())
                    {
                        continue;
                    }
                    foreach (ICharacter character in group.ICharacters)
                    {
                        if (DistanceToStructure(character.Position, centre, muzzles) >= safe
                            && module.StructureAttackPerformer.CanShot(centre, character.Position, module.SelectedWeapon, under, group))
                        {
                            enemy = character;
                            return true;
                        }
                    }
                }
                return false;
            }
            if (FindEnemy == null)
            {
                return false;
            }
            var args = new object[] { null };
            if (!(bool)FindEnemy.Invoke(module, args))
            {
                return false;
            }
            enemy = args[0] as ICharacter;
            return enemy != null;
        }

        /// <summary>A hostile group the tower can see and could attack (whether or not it has a clear shot).</summary>
        private static bool HostilesInSight(StructureDefenceModule module)
        {
            IReadOnlyList<IGroup> groups = module.CollisionDetector?.Groups;
            if (groups == null)
            {
                return false;
            }
            for (int i = 0; i < groups.Count; i++)
            {
                IGroup group = groups[i];
                if (group != null && !(group is Object unityGroup && unityGroup == null)
                    && group.AffiliationProvider.Get(Fraction.Player) == Affiliation.Hostile && !group.IsInsideEnterable() && group.CanBeAttacked())
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>One burst, as StructureAttackPerformer fires a guard's shot, without the guard.</summary>
        private static void Fire(StructureDefenceModule module, StructureAttackPerformer performer, Structure structure, Weapon weapon, ICharacter target)
        {
            float distance = Vector3.Distance(structure.Position, target.Position);
            float damage = weapon.Stats.GetDamageForDistance(distance, expedition: false, hasSharpshooter: false, 0f);
            Vehicle vehicle = null;
            if (target is Character character && character.Group != null && character.Group.VehicleHandler.Vehicle != null)
            {
                bool hitsPassenger = weapon.canHitFortifiedTarget
                                     && Random.value < character.Group.VehicleHandler.Vehicle.Data.PassengerHitProbability;
                if (!hitsPassenger)
                {
                    vehicle = character.Group.VehicleHandler.Vehicle;
                }
            }
            if (vehicle != null)
            {
                vehicle.Health.SubtractHp(damage, SubtractionHpReason.Enemy);
            }
            else
            {
                target.ReceiveDamage(null, damage, SubtractionHpReason.Enemy);
            }
            AfterShot(module, performer, weapon, target);
        }

        // ------------------------------------------------------------ spin sounds (the GAU-8)

        private static void StartSpin(TowerState state, WeaponDef def, BurstSettings burst, float pitch)
        {
            StopSpin(state);
            state.Loop = CustomSounds.StartLoop(burst.SpinFiles.Value, state.Position, def.CfgSoundVolume, pitch);
        }

        private static void StopSpin(TowerState state)
        {
            if (state.Loop != null)
            {
                CustomSounds.StopLoop(state.Loop);
                state.Loop = null;
            }
        }

        /// <summary>Nothing left to shoot: the barrels wind down (with the spin-out sound unless quiet).</summary>
        private static void SpinDown(TowerState state, WeaponDef def, bool quiet)
        {
            if (state.Spin == Spin.Idle)
            {
                return;
            }
            bool wasSpinning = state.Loop != null || state.Spin == Spin.Firing;
            StopSpin(state);
            state.Spin = Spin.Idle;
            if (!quiet && wasSpinning && def != null && Bursts.TryGetValue(def, out BurstSettings burst))
            {
                CustomSounds.PlayAt(burst.SpinOutFiles.Value, state.Position, def.CfgSoundVolume);
            }
        }

        // ------------------------------------------------------------ the GAU-8's shells

        /// <summary>Who fired a sentry's shell: the player's side (so its blasts spare the colony), with no soldier behind it.</summary>
        internal sealed class SentryRound : IAreaDamageApplier
        {
            public readonly WeaponDef Def;
            public readonly float DamageScale;
            internal readonly TowerState Tower;

            internal SentryRound(WeaponDef def, Weapon weapon, float damageScale, TowerState tower)
            {
                Def = def;
                Weapon = weapon;
                DamageScale = damageScale;
                Tower = tower;
            }

            public Fraction Fraction => Fraction.Player;

            public Weapon Weapon { get; }

            public string Id => "arsenal_sentry";
        }

        private sealed class QueuedRound
        {
            public float Due; // game time
            public ProjectilesController Projectiles;
            public ProjectileDraft Draft;
            public Vector3 From;
            public Vector3 To;
            public SentryRound Owner;
        }

        private static readonly List<QueuedRound> Queue = new List<QueuedRound>();
        private static readonly Dictionary<ProjectileDraft, ProjectileDraft> QuietDrafts = new Dictionary<ProjectileDraft, ProjectileDraft>();
        private static readonly AccessTools.FieldRef<ProjectileDraft, bool> ExplodeOnCollision =
            AccessTools.FieldRefAccess<ProjectileDraft, bool>("explodeOnCollision");

        /// <summary>The same round, minus its explosion effect: it lands and deals its damage in <see cref="OnRoundLanded"/>.</summary>
        private static ProjectileDraft QuietDraft(ProjectileDraft draft, WeaponDef def)
        {
            if (!QuietDrafts.TryGetValue(draft, out ProjectileDraft quiet))
            {
                quiet = Object.Instantiate(draft);
                quiet.name = draft.name + "_quiet";
                quiet.hideFlags = HideFlags.DontUnloadUnusedAsset;
                ExplodeOnCollision(quiet) = false;
                Launchers.RegisterRound(quiet, def);
                QuietDrafts[draft] = quiet;
            }
            return quiet;
        }

        /// <summary>A burst: its shells leave over the burst's sound and land spread around where the target will be.</summary>
        private static void FireBurst(TowerState state, BurstSettings burst, StructureDefenceModule module, StructureAttackPerformer performer,
            Structure structure, Weapon weapon, WeaponDef def, ICharacter target)
        {
            ProjectilesController projectiles = Projectiles(performer);
            ProjectileDraft draft = weapon.ProjectileDraft;
            if (projectiles == null || draft == null)
            {
                return;
            }
            List<Vector3> muzzles = Muzzles(module, structure);
            Vector3 from = Nearest(muzzles, target.Position);
            float safe = def.SafeDistanceValue;
            Vector3 aim = weapon.UseToHitPrediction ? TrajectoryUtils.PredictProjectileHitPosition(target, weapon, from) : target.Position;
            int rounds = Mathf.Max(1, burst.Rounds.Value);
            int effects = Mathf.Clamp(burst.Effects.Value, 0, rounds);
            float spread = burst.Spread.Value;
            float seconds = burst.BurstSeconds.Value;
            ProjectileDraft quiet = effects < rounds ? QuietDraft(draft, def) : draft;
            var owner = new SentryRound(def, weapon, 1f / rounds, state);
            float now = TimeController.GameplayTime;
            for (int i = 0; i < rounds; i++)
            {
                // Spread the explosion effects evenly through the burst.
                bool effect = effects > 0 && (i * effects) / rounds != ((i + 1) * effects) / rounds;
                Vector2 off = i == 0 ? Vector2.zero : Random.insideUnitCircle * spread; // the first shell goes where it's aimed
                Queue.Add(new QueuedRound
                {
                    Due = now + seconds * i / rounds,
                    Projectiles = projectiles,
                    Draft = effect ? draft : quiet,
                    From = muzzles[i % muzzles.Count], // a gate's towers take turns
                    To = KeepOut(aim + new Vector3(off.x, 0f, off.y), structure.Position, muzzles, safe),
                    Owner = owner,
                });
            }
            AfterShot(module, performer, weapon, target);
        }

        /// <summary>A landing point pushed out of the safe zone: at least `safe` metres (level) from the structure and its guns.</summary>
        private static Vector3 KeepOut(Vector3 point, Vector3 centre, List<Vector3> muzzles, float safe)
        {
            if (safe <= 0f)
            {
                return point;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = -1; i < muzzles.Count; i++)
                {
                    Vector3 from = i < 0 ? centre : muzzles[i];
                    Vector3 level = Level(point - from);
                    if (level.magnitude >= safe)
                    {
                        continue;
                    }
                    Vector3 away = level.sqrMagnitude > 0.01f ? level.normalized : Level(point - centre).normalized;
                    if (away.sqrMagnitude < 0.01f)
                    {
                        away = Vector3.forward;
                    }
                    Vector3 pushed = from + away * safe;
                    point = new Vector3(pushed.x, point.y, pushed.z);
                }
            }
            return point;
        }

        /// <summary>Level distance from a point to the nearest of the structure's centre and its guns.</summary>
        private static float DistanceToStructure(Vector3 point, Vector3 centre, List<Vector3> muzzles)
        {
            float best = Level(point - centre).magnitude;
            foreach (Vector3 muzzle in muzzles)
            {
                best = Mathf.Min(best, Level(point - muzzle).magnitude);
            }
            return best;
        }

        /// <summary>Damage multiplier for one of a burst's shells (their blasts share the burst's damage).</summary>
        public static float RoundDamageScale(IAreaDamageApplier applier) => applier is SentryRound round ? round.DamageScale : 1f;

        /// <summary>
        /// A sentry's shell has landed (before the game sets off its blast, if it has one): an impact sound now and
        /// then, and for a shell without the explosion effect, its share of the damage.
        /// </summary>
        public static void OnRoundLanded(Projectile round, SentryRound owner)
        {
            Vector3 position = round.Position;
            TowerState tower = owner.Tower;
            if (tower != null && Bursts.TryGetValue(owner.Def, out BurstSettings burst) && Time.unscaledTime >= tower.NextImpactSound)
            {
                // Each impact sound is a rain of hits; a new one starts before the last has faded, for as long as shells land.
                float interval = burst.ImpactInterval.Value;
                tower.NextImpactSound = Time.unscaledTime + interval;
                CustomSounds.PlayAt(burst.ImpactFiles.Value, position, owner.Def.CfgSoundVolume, priority: interval < 0.2f ? 220 : -1,
                    pitchVariation: burst.ImpactPitch.Value, volumeVariation: burst.ImpactVolume.Value);
            }
            ProjectileDraft draft = round.Draft;
            if (draft == null || ExplodeOnCollision(draft))
            {
                return; // the game's explosion deals it (Launchers.BeforeExplosion scales it)
            }
            ExplosionSettings blast = draft.ExplosionSettings;
            AreaDamageUtilities.ApplyAreaDamage(
                new AreaDamageUtilities.AreaDamageInfo(position, blast.damage * owner.DamageScale, blast.radius, blast.mask, round.LaunchedOutside),
                owner);
        }

        // ------------------------------------------------------------ where a sentry fires from

        /// <summary>Shot points closer together than this (metres, level) belong to the same tower.</summary>
        private const float SameTower = 5f;

        private static readonly HashSet<string> LoggedMuzzles = new HashSet<string>();

        /// <summary>
        /// Where a structure's sentries fire from: the centre of each of its towers, at the top. The game's shot points sit
        /// around a tower's platform, so a tower is the middle of a cluster of them; a gate has a cluster on each of its
        /// towers. Without shot points: above the structure's middle.
        /// </summary>
        /// <summary>
        /// Where a power cable from <paramref name="from"/> meets a sentry tower or gate: the roof of its nearest tower
        /// (the game aims at the middle of the structure's top, which on a gate is over its doors).
        /// </summary>
        public static bool TryCableEnd(Structure structure, Vector3 from, out Vector3 end)
        {
            end = default;
            if (!(structure is IDefensible defensible) || !IsSentryTower(defensible.DefenceModule) || structure.Collider == null)
            {
                return false;
            }
            List<Vector3> muzzles = Muzzles(defensible.DefenceModule, structure);
            if (muzzles.Count < 2)
            {
                return false; // one tower: the game's own point is already on it
            }
            Vector3 nearest = muzzles.OrderBy(m => Level(m - from).sqrMagnitude).First();
            end = new Vector3(nearest.x, Mathf.Max(nearest.y, structure.Collider.bounds.max.y), nearest.z);
            return true;
        }

                        private static List<Vector3> Muzzles(StructureDefenceModule module, Structure structure)
        {
            var towers = new List<List<Vector3>>();
            Transform[] points = ShotPoints(module);
            if (points != null)
            {
                foreach (Transform point in points)
                {
                    if (point == null)
                    {
                        continue;
                    }
                    Vector3 p = point.position;
                    List<Vector3> tower = towers.FirstOrDefault(t => Level(t[0] - p).magnitude < SameTower);
                    if (tower == null)
                    {
                        towers.Add(tower = new List<Vector3>());
                    }
                    tower.Add(p);
                }
            }
            var muzzles = new List<Vector3>();
            foreach (List<Vector3> tower in towers)
            {
                Vector3 sum = Vector3.zero;
                float top = float.MinValue;
                foreach (Vector3 p in tower)
                {
                    sum += p;
                    top = Mathf.Max(top, p.y);
                }
                Vector3 centre = sum / tower.Count;
                muzzles.Add(new Vector3(centre.x, top, centre.z));
            }
            if (muzzles.Count == 0)
            {
                muzzles.Add((structure != null ? structure.Position : module.transform.position) + Vector3.up * 6f);
            }
            if (Arsenal.Debug.TestSpawner.Debug && structure != null && LoggedMuzzles.Add(structure.name))
            {
                Plugin.Log.LogInfo($"Sentry muzzles on {structure.name}: {points?.Length ?? 0} shot point(s) -> {muzzles.Count} tower(s) " +
                                   $"at {string.Join(", ", muzzles.Select(m => (m - structure.Position).ToString("F1")))} from its centre.");
            }
            return muzzles;
        }

        private static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 Nearest(List<Vector3> muzzles, Vector3 to)
        {
            Vector3 best = muzzles[0];
            for (int i = 1; i < muzzles.Count; i++)
            {
                if (Level(muzzles[i] - to).sqrMagnitude < Level(best - to).sqrMagnitude)
                {
                    best = muzzles[i];
                }
            }
            return best;
        }

        // ------------------------------------------------------------ small, fast rounds

        private sealed class Look
        {
            public Vector3 Scale;
            public float TrailWidth;
        }

        private static readonly Dictionary<Projectile, Look> Shrunk = new Dictionary<Projectile, Look>();
        private static readonly AccessTools.FieldRef<Projectile, TrailRenderer> TrailOf =
            AccessTools.FieldRefAccess<Projectile, TrailRenderer>("_trailRenderer");

        /// <summary>
        /// A round is about to fly. A sentry's shell is shrunk (it's a 30 mm round, not a mortar bomb); the game reuses rounds
        /// from one pool, so any other round that was shrunk before gets its size back.
        /// </summary>
        public static void StyleRound(Projectile round)
        {
            BurstSettings burst = null;
            bool sentry = round.Owner is SentryRound owner && Bursts.TryGetValue(owner.Def, out burst);
            bool shrunk = Shrunk.TryGetValue(round, out Look plain);
            TrailRenderer trail = TrailOf(round);
            if (sentry)
            {
                float scale = burst.RoundScale.Value;
                if (!shrunk)
                {
                    Shrunk[round] = plain = new Look { Scale = round.transform.localScale, TrailWidth = trail != null ? trail.widthMultiplier : 1f };
                }
                round.transform.localScale = plain.Scale * scale;
                if (trail != null)
                {
                    trail.widthMultiplier = plain.TrailWidth * scale;
                }
            }
            else if (shrunk)
            {
                round.transform.localScale = plain.Scale;
                if (trail != null)
                {
                    trail.widthMultiplier = plain.TrailWidth;
                }
                Shrunk.Remove(round);
            }
        }

        // ------------------------------------------------------------ sparing the colony

        /// <summary>Multiplier on the game's blast damage while one target takes it (set around its ApplyAreaDamage).</summary>
        public static float DamageScaleNow = 1f;

        /// <summary>
        /// A sentry shell's blast reaching something: the share of the game's blast damage it takes. Each shell does the
        /// game's full blast damage to whatever it's allowed to hit (its share of the burst only limits how many things),
        /// so a hundred shells landing near your own tower would flatten it; your things take FriendlyDamage of it.
        /// </summary>
        public static float FriendlyScale(IAreaDamageAttackable target, IAreaDamageApplier applier) =>
            applier is SentryRound && CfgFriendlyDamage != null && IsColony(target) ? CfgFriendlyDamage.Value : 1f;

        private static bool IsColony(IAreaDamageAttackable target)
        {
            switch (target)
            {
                case Gameplay.Buildings.Building building:
                    return building.IsClaimedByPlayer || building.IsPlayerInside();
                case Structure _:
                    return true; // towers, walls, gates, anything rebuilt: only the player builds these
                case Gameplay.Units.Group group:
                    return group.Fraction == Fraction.Player;
                case Vehicle vehicle:
                    return vehicle.HasOwner && vehicle.Owner.Fraction == Fraction.Player;
                case ICharacter character:
                    return character.IsWorker || character.Fraction == Fraction.Player;
                default:
                    return false;
            }
        }

        // ------------------------------------------------------------ small explosions

        private sealed class BlastLook
        {
            public Vector3 Scale;
            public ParticleSystem[] Systems;
            public ParticleSystemScalingMode[] Modes;
            public float[] Speeds;
        }

        private static readonly Dictionary<Explosion, BlastLook> SmallBlasts = new Dictionary<Explosion, BlastLook>();

        /// <summary>
        /// An explosion is being set up. A sentry shell's is shrunk; the game reuses explosions from one pool, so any other
        /// that was shrunk before gets its size back.
        /// </summary>
        public static void StyleExplosion(Explosion explosion, IAreaDamageApplier applier)
        {
            BurstSettings burst = null;
            bool sentry = applier is SentryRound owner && Bursts.TryGetValue(owner.Def, out burst);
            bool shrunk = SmallBlasts.TryGetValue(explosion, out BlastLook plain);
            if (!sentry && !shrunk)
            {
                return;
            }
            if (plain == null)
            {
                ParticleSystem[] systems = explosion.GetComponentsInChildren<ParticleSystem>(true);
                plain = new BlastLook
                {
                    Scale = explosion.transform.localScale,
                    Systems = systems,
                    Modes = systems.Select(s => s.main.scalingMode).ToArray(),
                    Speeds = systems.Select(s => s.main.startSpeedMultiplier).ToArray(),
                };
            }
            float scale = sentry ? burst.BlastScale.Value : 1f;
            explosion.transform.localScale = plain.Scale * scale;
            for (int i = 0; i < plain.Systems.Length; i++)
            {
                if (plain.Systems[i] == null)
                {
                    continue;
                }
                ParticleSystem.MainModule main = plain.Systems[i].main;
                main.scalingMode = sentry ? ParticleSystemScalingMode.Hierarchy : plain.Modes[i]; // follow the scaled transform
                main.startSpeedMultiplier = plain.Speeds[i] * scale; // and spread no wider than it
            }
            if (sentry)
            {
                SmallBlasts[explosion] = plain;
            }
            else
            {
                SmallBlasts.Remove(explosion);
            }
        }

        // ------------------------------------------------------------ after each shot

        private static void AfterShot(StructureDefenceModule module, StructureAttackPerformer performer, Weapon weapon, ICharacter target)
        {
            RemoveAmmunition?.Invoke(performer, weapon);

            // What the game records after a shot: enemies treat the structure as shooting, and the tracer, flash and sound play.
            float now = TimeController.GameplayTime;
            Traverse moduleState = Traverse.Create(module);
            moduleState.Property("LastTimeAttacked").SetValue(now);
            moduleState.Property("LastAttackedGroup").SetValue(target.IGroup);
            moduleState.Property("LastAttackedCharacter").SetValue(target);
            Traverse performerState = Traverse.Create(performer);
            performerState.Property("LastTimeAttacked").SetValue(now);
            performerState.Property("LastAttackedGroup").SetValue(target.IGroup);
            performer.OnAttacked?.Invoke(weapon, false);
            ShowTracer?.Invoke(module, weapon);
        }

        // ------------------------------------------------------------ every frame: queued shells, spin sounds, lasers

        public static void Update()
        {
            if (Queue.Count > 0)
            {
                LaunchDue();
            }
            if (States.Count > 0)
            {
                bool paused = TimeController.SpeedMultiplier <= 0f;
                foreach (TowerState state in States.Values)
                {
                    if (state.Loop == null)
                    {
                        continue;
                    }
                    if (paused)
                    {
                        StopSpin(state);
                        state.Spin = Spin.Idle; // spins up again when the game goes on
                    }
                    else
                    {
                        CustomSounds.FollowLoop(state.Loop, state.Position);
                    }
                }
                DrawLasers();
            }
        }

        private static void LaunchDue()
        {
            float now = TimeController.GameplayTime;
            for (int i = 0; i < Queue.Count; i++)
            {
                QueuedRound round = Queue[i];
                if (now < round.Due)
                {
                    continue;
                }
                Queue[i] = Queue[Queue.Count - 1];
                Queue.RemoveAt(Queue.Count - 1);
                i--;
                if (round.Projectiles == null)
                {
                    continue;
                }
                round.Projectiles.LaunchProjectile(round.Draft, round.From, round.To, round.Owner);
            }
        }

        /// <summary>
        /// A tower or gate without sentries whose guards use a gun with a laser (a tactical grip...): one laser per guard
        /// inside, drawn with the sentries' (Kit.Sentries.DrawLasers).
        /// </summary>
        private static void TrackGuards(IDefensible defensible, StructureDefenceModule module, Structure structure)
        {
            if (module == null || structure == null)
            {
                return;
            }
            Weapon weapon = module.SelectedWeapon;
            bool laser = weapon != null && ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef def) && def.HasLaser;
            States.TryGetValue(module, out TowerState state);
            if (!laser)
            {
                if (state != null && state.Guards)
                {
                    state.LaserCount = 0;
                }
                return;
            }
            if (state == null)
            {
                States[module] = state = new TowerState();
            }
            state.Guards = true;
            state.Position = structure.Position;
            state.LaserCount = Mathf.Min(defensible.CharactersInside?.Count ?? 0, Mathf.Max(1, defensible.CountMaxDefenceWorkersFromDraft()));
        }

        private static readonly List<ICharacter> GroupMembers = new List<ICharacter>();

        private static bool Alive(ICharacter character) =>
            character != null && !(character is Object unity && unity == null) && !character.IsDead();

        private static void DrawLasers()
        {
            float now = TimeController.GameplayTime;
            foreach (KeyValuePair<StructureDefenceModule, TowerState> pair in States)
            {
                StructureDefenceModule module = pair.Key;
                TowerState state = pair.Value;
                if (module == null)
                {
                    Hide(state, destroy: true);
                    StopSpin(state);
                    Gone.Add(module);
                    continue;
                }
                Weapon weapon = module.SelectedWeapon;
                WeaponDef def = null;
                ICharacter target = null;
                bool fighting;
                if (state.Guards)
                {
                    if (weapon != null)
                    {
                        ItemRegistry.TryGetDef(weapon.ResourceType, out def);
                    }
                    if (now - module.LastTimeAttacked < 1.5f && Alive(module.LastAttackedCharacter))
                    {
                        target = module.LastAttackedCharacter; // what the guards shot at last
                    }
                    fighting = target != null;
                }
                else
                {
                    def = IsSentry(weapon) ? Defs[weapon.ResourceType] : null;
                    if (Alive(state.Target) && now < state.TargetUntil)
                    {
                        target = state.Target;
                    }
                    fighting = target != null || state.Spin != Spin.Idle;
                }
                if (fighting)
                {
                    state.CombatUntil = Time.time + OperatorKit.LaserStayOn;
                }
                int count = state.LaserCount;
                bool show = def != null && def.HasLaser && count > 0 && (target != null || Time.time < state.CombatUntil)
                            && (def.LaserShowsByDay || !OperatorKit.LaserNightOnly || OperatorKit.IsNight);
                if (!show)
                {
                    Hide(state, destroy: false);
                    continue;
                }
                Material material = OperatorKit.LaserMaterial();
                if (material == null)
                {
                    continue;
                }
                while (state.Lasers.Count < count)
                {
                    state.Lasers.Add(new TowerLaser
                    {
                        Beam = OperatorKit.NewLine("Arsenal_SentryLaser", material, 2),
                        Dot = OperatorKit.NewLine("Arsenal_SentryLaserDot", material, 6),
                    });
                }

                // The other lasers pick out other members of the target's group.
                GroupMembers.Clear();
                if (target != null)
                {
                    GroupMembers.Add(target);
                    IGroup group = target.IGroup;
                    if (group != null && !(group is Object unityGroup && unityGroup == null))
                    {
                        foreach (ICharacter member in group.ICharacters)
                        {
                            if (!ReferenceEquals(member, target) && Alive(member))
                            {
                                GroupMembers.Add(member);
                            }
                        }
                    }
                }

                Structure structure = ModuleStructure(module);
                Vector3 centre = structure != null ? structure.Position : module.transform.position;
                List<Vector3> muzzles = Muzzles(module, structure);
                int perMuzzle = (count + muzzles.Count - 1) / muzzles.Count;
                Color color = OperatorKit.LaserColorOf(def);
                float width = OperatorKit.LaserWidth;
                int layer = module.gameObject.layer;
                for (int i = 0; i < state.Lasers.Count; i++)
                {
                    TowerLaser laser = state.Lasers[i];
                    if (i >= count)
                    {
                        laser.Beam.enabled = laser.Dot.enabled = false;
                        continue;
                    }
                    OperatorKit.LaserAim aim = laser.Aim;
                    Vector3 muzzle = muzzles[i % muzzles.Count]; // a gate's towers take turns
                    int slot = i / muzzles.Count;                 // lasers sharing a tower sit side by side
                    if (aim.Facing.sqrMagnitude < 0.01f)
                    {
                        aim.Facing = OperatorKit.LevelDirection(Quaternion.Euler(0f, i * 25f, 0f) * module.transform.forward);
                    }
                    Vector3 side = Vector3.Cross(Vector3.up, aim.Facing).normalized;
                    Vector3 from = muzzle + side * ((slot - (perMuzzle - 1) * 0.5f) * 0.6f);
                    if (!laser.Beam.enabled)
                    {
                        aim.Aimed = false; // back on: start where it rests or aims
                    }
                    Vector3 to;
                    if (GroupMembers.Count > 0)
                    {
                        to = GroupMembers[i % GroupMembers.Count].Position + Vector3.up * 1f;
                        Vector3 level = OperatorKit.LevelDirection(to - muzzle);
                        if (level != Vector3.zero)
                        {
                            aim.Facing = level; // rests toward the last target
                        }
                    }
                    else
                    {
                        to = OperatorKit.RestPoint(aim, new Vector3(muzzle.x, centre.y, muzzle.z), RestDistance);
                    }
                    to = OperatorKit.Steer(aim, from, to);

                    laser.Beam.gameObject.layer = layer;
                    laser.Beam.SetPosition(0, from);
                    laser.Beam.SetPosition(1, to);
                    laser.Beam.startColor = new Color(color.r, color.g, color.b, 0.9f);
                    laser.Beam.endColor = new Color(color.r, color.g, color.b, 0.6f);
                    laser.Beam.startWidth = width * 0.6f;
                    laser.Beam.endWidth = width;

                    Vector3 toward = (to - from).normalized;
                    laser.Dot.gameObject.layer = layer;
                    laser.Dot.SetPosition(0, to - toward * 0.05f);
                    laser.Dot.SetPosition(1, to);
                    laser.Dot.startColor = laser.Dot.endColor = new Color(color.r, color.g, color.b, 1f);
                    laser.Dot.startWidth = laser.Dot.endWidth = width * 3f;
                    laser.Beam.enabled = laser.Dot.enabled = true;
                }
            }
            foreach (StructureDefenceModule module in Gone)
            {
                States.Remove(module);
            }
            Gone.Clear();
        }

        private static void Hide(TowerState state, bool destroy)
        {
            foreach (TowerLaser laser in state.Lasers)
            {
                if (laser.Beam == null)
                {
                    continue;
                }
                if (destroy)
                {
                    Object.Destroy(laser.Beam.gameObject);
                    Object.Destroy(laser.Dot.gameObject);
                }
                else if (laser.Beam.enabled)
                {
                    laser.Beam.enabled = laser.Dot.enabled = false;
                }
            }
            if (destroy)
            {
                state.Lasers.Clear();
            }
        }

        // ------------------------------------------------------------ weapon changed

        /// <summary>A weapon was chosen: sentries of any other kind go back to the stockrooms.</summary>
        public static void OnWeaponChanged(StructureDefenceModule module)
        {
            if (module == null || Defs == null || Defs.Count == 0)
            {
                return;
            }
            ResourceID keep = IsSentryTower(module) ? module.SelectedWeapon.ResourceType : ResourceID.None;
            if (States.TryGetValue(module, out TowerState state))
            {
                state.Timer = 0f;
                state.Target = null;
                StopSpin(state);
                state.Spin = Spin.Idle;
            }
            Structure structure = ModuleStructure(module);
            StockroomsController stockrooms = module.StructureAttackPerformer != null ? Stockrooms(module.StructureAttackPerformer) : null;
            if (structure == null || stockrooms == null)
            {
                return;
            }
            foreach (ResourceID id in Defs.Keys)
            {
                int count = id == keep ? 0 : structure.ResourcesContainer.GetCratesCount(id);
                if (count > 0 && structure.ResourcesContainer.RemoveCrates(id, count))
                {
                    ReturnToStockrooms(stockrooms, id, count);
                }
            }
        }

        private static void ReturnToStockrooms(StockroomsController stockrooms, ResourceID id, int count)
        {
            if (!stockrooms.Container.AddCrates(id, count, ResourceAddReason.None))
            {
                stockrooms.Container.ForceAddResource(id, count, ResourceAddReason.None);
            }
        }

        // ------------------------------------------------------------ soldiers

        /// <summary>The best weapon in a container for a soldier, never a sentry (the game's rule otherwise).</summary>
        public static Weapon BestWeaponWithoutSentry(ResourcesContainer container)
        {
            Weapon best = null;
            foreach (KeyValuePair<ResourceID, float> resource in container.Resources)
            {
                if (resource.Value < 1f || IsSentry(resource.Key)
                    || !(ResourcesDataContainer.Instance.GetResourceDataByType(resource.Key) is Weapon weapon))
                {
                    continue;
                }
                if (best == null
                    || (best.IsMelee && !weapon.IsMelee)
                    || (best.IsMelee == weapon.IsMelee && best.Stats.ChoiceWeaponPriority < weapon.Stats.ChoiceWeaponPriority))
                {
                    best = weapon;
                }
            }
            return best;
        }
    }
}
