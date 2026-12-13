using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Arsenal.Items;
using Controllers.Time;
using Gameplay.GameResources;
using Gameplay.Rebuilding;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using Gameplay.Units.Views;
using Gameplay.Units.Virtual;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arsenal.Kit
{
    /// <summary>
    /// What Arsenal armour does beyond protection: its look on the character, and the night-ops kit
    /// (no flashlight, aiming lasers, the building-clearing bonus).
    /// </summary>
    internal static class OperatorKit
    {
        // -------------------------------------------------------------- wearers

        public static bool TryGetKit(ICharacter character, out GearDef def)
        {
            def = null;
            Gear gear = character?.Gear;
            return gear != null && ItemRegistry.TryGetGear(gear.ResourceType, out def) && def.NightOps;
        }

        public static bool HidesFlashlight(Character character) =>
            TryGetKit(character, out GearDef def) && def.CfgHideFlashlight.Value;

        // -------------------------------------------------------------- night

        private static WeakReference<TimeController> _time;

        public static void Capture(TimeController controller) => _time = new WeakReference<TimeController>(controller);

        public static bool IsNight
        {
            get
            {
                if (_time != null && _time.TryGetTarget(out TimeController time) && time?.ActiveTimeOfDay != null)
                {
                    return time.ActiveTimeOfDay.TimeOfDayType == TimeOfDayType.Night;
                }
                return TimeController.IsNight();
            }
        }

        // -------------------------------------------------------------- laser settings (shared by armour and tactical grips)

        private static ConfigEntry<string> _laserColor;
        private static ConfigEntry<float> _laserWidth;
        private static ConfigEntry<bool> _laserNightOnly;
        private static ConfigEntry<float> _laserTurnSpeed, _laserSway, _laserStayOn;
        private static ConfigEntry<bool> _laserSpread;

        public static void BindLasers(ConfigFile config)
        {
            _laserNightOnly = config.Bind("Lasers", "NightOnly", true,
                "Only show aiming lasers (operator armour, tactical grips) at night.");
            _laserColor = config.Bind("Lasers", "Color", "39FF5A",
                "Laser colour as a hex RGB value, e.g. 39FF5A (green) or FF2A2A (red).");
            _laserWidth = config.Bind("Lasers", "BeamWidth", 0.3f,
                new ConfigDescription("Laser beam width, in metres. Thin beams vanish at normal camera zoom.", new AcceptableValueRange<float>(0.02f, 2f)));
            _laserStayOn = config.Bind("Lasers", "StayOnSeconds", 10f,
                new ConfigDescription("Lasers stay on this long after the last sign of a fight (a target, a shot, being attacked), " +
                                      "resting low ahead and swaying when there's nothing to aim at. 0 = only while aiming at a target.",
                    new AcceptableValueRange<float>(0f, 120f)));
            _laserSpread = config.Bind("Lasers", "SpreadOverGroup", true,
                "For looks only: a squad's lasers pick out different members of the group they're fighting instead of " +
                "all landing on the same one. Who the soldiers actually shoot at doesn't change.");
            _laserTurnSpeed = config.Bind("Lasers", "TurnSpeed", 200f,
                new ConfigDescription("How fast a laser swings onto a new target, in degrees per second.", new AcceptableValueRange<float>(20f, 2000f)));
            _laserSway = config.Bind("Lasers", "SwayDegrees", 10f,
                new ConfigDescription("How far a resting laser sways either side, in degrees. 0 = still.", new AcceptableValueRange<float>(0f, 45f)));
        }

        internal static float LaserWidth => _laserWidth?.Value ?? 0.3f;

        internal static float LaserStayOn => _laserStayOn?.Value ?? 10f;

        /// <summary>Where a laser points, carried from frame to frame so it can swing and sway rather than jump.</summary>
        internal sealed class LaserAim
        {
            public Vector3 Beam;          // from the muzzle to the beam's end
            public bool Aimed;
            public Vector3 Facing;        // level direction it rests toward with nothing to aim at
            public Vector3 LastPosition;
            public float Seed = UnityEngine.Random.value * 100f;
            public float CombatUntil;     // Time.time the laser stays on without a fresh sign of a fight
            public ICharacter Shown;      // the enemy the beam picks out (looks only), kept until it dies or its group changes
            public IAttackable Dropped;   // let go of on a new order: not shown again until the soldier fires or locks onto another
        }

        /// <summary>Where a resting laser lands: on the ground ahead of `ground`, drifting slowly side to side.</summary>
        internal static Vector3 RestPoint(LaserAim aim, Vector3 ground, float distance)
        {
            if (aim.Facing.sqrMagnitude < 0.01f)
            {
                aim.Facing = Vector3.forward;
            }
            float t = Time.time;
            float sway = _laserSway?.Value ?? 10f;
            float yaw = (Mathf.PerlinNoise(aim.Seed, t * 0.35f) * 2f - 1f) * sway;
            float reach = distance * (1f + (Mathf.PerlinNoise(aim.Seed + 37f, t * 0.25f) * 2f - 1f) * 0.15f);
            return ground + Quaternion.Euler(0f, yaw, 0f) * aim.Facing * reach;
        }

        /// <summary>Turn the beam toward `want` at the laser turn speed; returns where the beam ends now.</summary>
        internal static Vector3 Steer(LaserAim aim, Vector3 from, Vector3 want)
        {
            Vector3 desired = want - from;
            if (!aim.Aimed || aim.Beam.sqrMagnitude < 0.01f)
            {
                aim.Beam = desired;
                aim.Aimed = true;
            }
            else
            {
                float dt = Time.deltaTime;
                float turn = (_laserTurnSpeed?.Value ?? 200f) * Mathf.Deg2Rad * dt;
                float stretch = Mathf.Max(desired.magnitude, aim.Beam.magnitude) * 4f * dt;
                aim.Beam = Vector3.RotateTowards(aim.Beam, desired, turn, stretch);
            }
            return from + aim.Beam;
        }

        /// <summary>A level direction, or zero when there's none.</summary>
        internal static Vector3 LevelDirection(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.zero;
        }

        internal static bool LaserNightOnly => _laserNightOnly == null || _laserNightOnly.Value;

        /// <summary>A weapon's own laser colour, else the shared one.</summary>
        internal static Color LaserColorOf(WeaponDef gun)
        {
            string own = gun != null && gun.HasLaser ? gun.CfgLaserColor?.Value : null;
            return !string.IsNullOrWhiteSpace(own) && ColorUtility.TryParseHtmlString("#" + own.Trim().TrimStart('#'), out Color color)
                ? color : LaserColor;
        }

        private static Color LaserColor =>
            ColorUtility.TryParseHtmlString("#" + (_laserColor?.Value ?? "").Trim().TrimStart('#'), out Color color) ? color : new Color(0.22f, 1f, 0.35f);

        /// <summary>The colour of this character's laser: its weapon's own (the 90 mm's red), else the shared one.</summary>
        private static Color LaserColorFor(Character character)
        {
            Weapon weapon = character.Weapon;
            string own = weapon != null && ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef gun) && gun.HasLaser
                ? gun.CfgLaserColor?.Value : null;
            return !string.IsNullOrWhiteSpace(own) && ColorUtility.TryParseHtmlString("#" + own.Trim().TrimStart('#'), out Color color)
                ? color : LaserColor;
        }

        /// <summary>A targeting laser (the 90 mm's) shows by day as well.</summary>
        private static bool LaserByDay(Character character)
        {
            Weapon weapon = character.Weapon;
            return weapon != null && ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef gun) && gun.HasLaser && gun.LaserShowsByDay;
        }

        /// <summary>Whether this character's kit gives it a laser: armour with one (operator, heavy gunner, sniper...), or a gun with a tactical grip.</summary>
        private static bool WantsLaser(Character character)
        {
            if (ArmourPerks.TryGetArmour(character, out GearDef def) && def.HasLaser)
            {
                return true;
            }
            Weapon weapon = character.Weapon;
            return weapon != null && ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef gun) && gun.HasLaser;
        }

        // -------------------------------------------------------------- look

        private static readonly int ClothesProperty = Shader.PropertyToID("_TextureID");
        private static readonly int HeadProperty = Shader.PropertyToID("_HeadAccessoriesID");
        private static readonly int ChestProperty = Shader.PropertyToID("_ChestAccessoriesID");

        private static readonly AccessTools.FieldRef<CharacterTextureRandomizer, Renderer> RendererRef =
            AccessTools.FieldRefAccess<CharacterTextureRandomizer, Renderer>("meshRenderer");
        private static readonly AccessTools.FieldRef<CharacterTextureRandomizer, bool> InitializedRef =
            AccessTools.FieldRefAccess<CharacterTextureRandomizer, bool>("_initialized");
        private static readonly Action<CharacterTextureRandomizer, int> SetChestByIndex =
            AccessTools.MethodDelegate<Action<CharacterTextureRandomizer, int>>(AccessTools.Method(typeof(CharacterTextureRandomizer), "SetChestArmorByIdx"));

        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        /// <summary>The character's own look, kept while it wears Arsenal armour, to restore when it takes it off.</summary>
        private sealed class LookState
        {
            public GearDef Def;
            public int Clothes;
            public int Head;
        }

        private static readonly ConditionalWeakTable<CharacterTextureRandomizer, LookState> Looks =
            new ConditionalWeakTable<CharacterTextureRandomizer, LookState>();

        /// <summary>Called instead of the game's armour switch. True when it handled the armour (an Arsenal one).</summary>
        public static bool SetArmourLook(CharacterTextureRandomizer randomizer, ResourceID armour)
        {
            Renderer renderer = randomizer != null ? RendererRef(randomizer) : null;
            if (renderer == null)
            {
                return false;
            }
            Looks.TryGetValue(randomizer, out LookState state);
            if (ItemRegistry.TryGetGear(armour, out GearDef def))
            {
                if (state == null)
                {
                    state = new LookState { Clothes = GetInt(renderer, ClothesProperty), Head = GetInt(renderer, HeadProperty) };
                    Looks.Add(randomizer, state);
                }
                state.Def = def;
                ApplyLook(randomizer, renderer, def);
                return true;
            }
            if (state != null)
            {
                // Taking Arsenal armour off: give the character its own clothes back, then let the game draw the new armour.
                Looks.Remove(randomizer);
                SetInt(renderer, ClothesProperty, state.Clothes);
                SetInt(renderer, HeadProperty, state.Head);
            }
            return false;
        }

        public static bool WasInitialized(CharacterTextureRandomizer randomizer) => randomizer != null && InitializedRef(randomizer);

        /// <summary>The game picks a character's clothes when it first shows it, possibly after the armour was put on.</summary>
        public static void AfterInit(CharacterTextureRandomizer randomizer)
        {
            if (randomizer == null || !Looks.TryGetValue(randomizer, out LookState state))
            {
                return;
            }
            Renderer renderer = RendererRef(randomizer);
            if (renderer == null)
            {
                return;
            }
            state.Clothes = GetInt(renderer, ClothesProperty);
            state.Head = GetInt(renderer, HeadProperty);
            ApplyLook(randomizer, renderer, state.Def);
        }

        /// <summary>Redraws a wearer after the look settings changed.</summary>
        public static void RefreshLook(CharacterTextureRandomizer randomizer)
        {
            if (randomizer != null && Looks.TryGetValue(randomizer, out LookState state))
            {
                Renderer renderer = RendererRef(randomizer);
                if (renderer != null)
                {
                    SetInt(renderer, HeadProperty, state.Head);
                    ApplyLook(randomizer, renderer, state.Def);
                }
            }
        }

        private static void ApplyLook(CharacterTextureRandomizer randomizer, Renderer renderer, GearDef def)
        {
            int chest = def.CfgLookChest.Value >= 0 ? def.CfgLookChest.Value : def.TemplateChestLook;
            SetChestByIndex(randomizer, chest);
            if (def.CfgLookClothes.Value >= 0)
            {
                SetInt(renderer, ClothesProperty, def.CfgLookClothes.Value);
            }
            if (def.CfgLookHead.Value >= 0)
            {
                SetInt(renderer, HeadProperty, def.CfgLookHead.Value);
            }
            else if (chest >= 4 && GetInt(renderer, HeadProperty) > 0)
            {
                SetInt(renderer, HeadProperty, 0); // like the game: no hat under an armour helmet
            }
        }

        private static int GetInt(Renderer renderer, int property)
        {
            renderer.GetPropertyBlock(Block);
            return Block.GetInt(property);
        }

        private static void SetInt(Renderer renderer, int property, int value)
        {
            renderer.GetPropertyBlock(Block);
            Block.SetInt(property, value);
            renderer.SetPropertyBlock(Block);
        }

        // -------------------------------------------------------------- flashlights

        /// <summary>Puts the squad light out (or back on) when its point man changes armour.</summary>
        public static void AfterGearChanged(Character character)
        {
            if (character == null)
            {
                return;
            }
            Group group = character.Group;
            group?.UpdateViewRange(); // armour may change the squad's view range
            if (character.Flashlight == null)
            {
                return;
            }
            if (HidesFlashlight(character))
            {
                character.Flashlight.TurnOff();
            }
            else if (group != null && group.Characters.Count > 0 && group.Characters[0] == character
                     && group.VehicleHandler != null && group.VehicleHandler.IsWalkingGroup && group.LightsController != null)
            {
                group.LightsController.TurnOnFlashLightWithTimeOfDayCheck();
            }
        }

        // -------------------------------------------------------------- building clearing

        private static readonly AccessTools.FieldRef<CharacterFightHandler, ICharacter> FighterRef =
            AccessTools.FieldRefAccess<CharacterFightHandler, ICharacter>("_character");

        private sealed class RoomScan
        {
            public int Frame = -1;
            public bool HasWearer;
            public Fraction WearerFraction;
            public float Delay;
        }

        private static readonly ConditionalWeakTable<EnterableHandler, RoomScan> Rooms = new ConditionalWeakTable<EnterableHandler, RoomScan>();

        public static Character Fighter(CharacterFightHandler fight) => FighterRef(fight) as Character;

        private static EnterableHandler FightRoom(ICharacter character)
        {
            if (character == null || !character.IsInsideEnterable())
            {
                return null;
            }
            EnterableHandler handler = character.Enterable?.EnterableHandler;
            return handler != null && handler.IsFightInside ? handler : null;
        }

        private static bool BonusActive(GearDef def) => def.CfgIndoorNightOnly == null || !def.CfgIndoorNightOnly.Value || IsNight;

        /// <summary>Enemies fighting a wearer inside a building react later (night vision / thermals in the dark).</summary>
        public static float ModifyInitiative(CharacterFightHandler fight, float initiative)
        {
            ICharacter character = FighterRef(fight);
            EnterableHandler room = FightRoom(character);
            if (room == null || TryGetKit(character, out _))
            {
                return initiative;
            }
            RoomScan scan = Rooms.GetOrCreateValue(room);
            if (scan.Frame != Time.frameCount)
            {
                scan.Frame = Time.frameCount;
                scan.HasWearer = false;
                scan.Delay = 0f;
                IReadOnlyList<ICharacter> inside = room.CharactersInside;
                for (int i = 0; i < inside.Count; i++)
                {
                    ICharacter member = inside[i];
                    if (member.Health == null || member.Health.IsDead())
                    {
                        continue;
                    }
                    float delay = 0f;
                    if (TryGetKit(member, out GearDef def) && BonusActive(def))
                    {
                        delay = def.Perk(def.CfgIndoorEnemyDelay);
                    }
                    if (member.Weapon != null && ItemRegistry.TryGetDef(member.Weapon.ResourceType, out WeaponDef gun))
                    {
                        delay = Mathf.Max(delay, gun.IndoorDelay); // CQB build
                    }
                    if (delay > 0f)
                    {
                        scan.HasWearer = true;
                        scan.WearerFraction = member.Fraction;
                        scan.Delay = Mathf.Max(scan.Delay, delay);
                    }
                }
            }
            if (scan.HasWearer && character.Fraction != scan.WearerFraction)
            {
                return initiative + scan.Delay;
            }
            return initiative;
        }

        /// <summary>Wearers hit harder in fights inside buildings (operator), or worse (heavy gunner: too bulky for close quarters).</summary>
        public static float ModifyDamage(CharacterFightHandler fight, float damage)
        {
            ICharacter character = FighterRef(fight);
            if (FightRoom(character) == null || !TryGetKit(character, out GearDef def))
            {
                return damage;
            }
            float modifier = def.IndoorDamageModifier;
            if (modifier < 0f || (modifier > 0f && BonusActive(def))) // a penalty applies day and night
            {
                return damage * Mathf.Max(0.1f, 1f + modifier);
            }
            return damage;
        }

        // -------------------------------------------------------------- lasers

        private static readonly AccessTools.FieldRef<CharacterAttackFeedback, Transform> MuzzleRef =
            AccessTools.FieldRefAccess<CharacterAttackFeedback, Transform>("gunFireEffectTransform");

        private sealed class Laser
        {
            public LineRenderer Line;
            public LineRenderer Dot;
            public Transform Muzzle;
            public readonly LaserAim Aim = new LaserAim();
        }

        /// <summary>A soldier's resting laser lands this far ahead (metres).</summary>
        private const float RestDistance = 12f;

        private static readonly Dictionary<Character, Laser> Lasers = new Dictionary<Character, Laser>();
        private static readonly List<Character> Gone = new List<Character>();
        private static Material _laserMaterial;
        private static bool _noShader;
        private static float _nextScan;

        /// <summary>
        /// A soldier locks onto a target (or shoots at one): fit its laser if its kit has one. The laser then points at
        /// whatever the soldier is locked onto, swinging over at the turn speed; between targets it rests low ahead and
        /// sways, and goes out [Lasers] StayOnSeconds after the fight.
        /// </summary>
        public static void OnLocked(CharacterFightHandler fight)
        {
            if (!(FighterRef(fight) is Character character))
            {
                return;
            }
            if (Lasers.TryGetValue(character, out Laser fitted))
            {
                fitted.Aim.Dropped = null; // fighting again: the beam follows the target again
                return;
            }
            if (!WantsLaser(character))
            {
                return;
            }
            Laser laser = Create(character);
            if (laser == null)
            {
                return;
            }
            Lasers[character] = laser;
            if (Explained.Add("ready"))
            {
                Plugin.Log.LogInfo($"Aiming laser fitted to a wearer (muzzle point {(laser.Muzzle != null ? "found" : "missing, using body height")}).");
            }
        }

        /// <summary>
        /// The squad got a new order: its beams let go of the enemies they pick out. The game keeps a soldier locked onto
        /// its enemy after a move order, so the beam stayed on it while the squad walked away. An attack order lets the
        /// beams pick their target afresh instead.
        /// </summary>
        public static void OnOrder(Group group, Gameplay.Units.Orders.Order order)
        {
            if (group == null || group.Characters == null || Lasers.Count == 0)
            {
                return;
            }
            bool attack = order is Gameplay.Units.Orders.IAttackOrder;
            IReadOnlyList<Character> members = group.Characters;
            for (int i = 0; i < members.Count; i++)
            {
                Character member = members[i];
                if (member == null || !Lasers.TryGetValue(member, out Laser laser))
                {
                    continue;
                }
                laser.Aim.Shown = null;
                CharacterFightHandler fight = member.FightModule;
                laser.Aim.Dropped = attack || fight == null || !fight.HaveEnemy() ? null : fight.Enemy;
            }
        }

        /// <summary>Why a wearer's laser isn't drawn, logged once per reason, to make "no laser" reports answerable.</summary>
        private static readonly HashSet<string> Explained = new HashSet<string>();

        private static void Explain(string reason)
        {
            if (Explained.Add(reason))
            {
                Plugin.Log.LogInfo("Aiming laser hidden: " + reason);
            }
        }

        public static void Tick()
        {
            if (Lasers.Count == 0)
            {
                return;
            }
            bool scan = Time.unscaledTime >= _nextScan;
            if (scan)
            {
                _nextScan = Time.unscaledTime + 1f;
            }
            foreach (KeyValuePair<Character, Laser> pair in Lasers)
            {
                Character character = pair.Key;
                Laser laser = pair.Value;
                if (character == null || laser.Line == null || laser.Dot == null)
                {
                    Gone.Add(character);
                    continue;
                }
                if (!ShouldShow(character, laser.Aim, out IAttackable target))
                {
                    if (laser.Line.enabled)
                    {
                        laser.Line.enabled = false;
                        laser.Dot.enabled = false;
                    }
                    if (scan && (character.IsDead() || !WantsLaser(character)))
                    {
                        Gone.Add(character);
                    }
                    continue;
                }
                bool inside = character.IsInsideEnterable();
                Gameplay.Vehicles.Vehicle vehicle = character.IsInVehicle && character.VehicleModule != null ? character.VehicleModule.CurrentVehicle : null;
                Vector3 from = !inside && vehicle == null && laser.Muzzle != null ? laser.Muzzle.position : character.Position + Vector3.up * 1.2f;
                LaserAim aim = laser.Aim;
                Vector3 moved = LevelDirection(character.Position - aim.LastPosition);
                if (aim.LastPosition != Vector3.zero && moved != Vector3.zero && (character.Position - aim.LastPosition).sqrMagnitude > 0.0004f)
                {
                    aim.Facing = Vector3.Slerp(aim.Facing.sqrMagnitude > 0.01f ? aim.Facing : moved, moved, 5f * Time.deltaTime).normalized;
                }
                else if (aim.Facing.sqrMagnitude < 0.01f)
                {
                    aim.Facing = LevelDirection(character.transform.forward);
                }
                aim.LastPosition = character.Position;
                if (!laser.Line.enabled)
                {
                    aim.Aimed = false; // back on: start where it rests or aims, not where it was last time
                }
                Vector3 to;
                if (target != null)
                {
                    target = Spread(character, target, aim);
                    to = target.Position + Vector3.up * 1.0f;
                    Vector3 toward = LevelDirection(to - character.Position);
                    if (toward != Vector3.zero)
                    {
                        aim.Facing = toward; // when the target goes, the laser rests the way it was aiming
                    }
                }
                else
                {
                    to = RestPoint(aim, character.Position, RestDistance);
                }
                if (inside)
                {
                    from = WindowPoint(character, to);
                }
                else if (vehicle != null)
                {
                    from = VehiclePoint(character, vehicle, to);
                }
                to = Steer(aim, from, to);
                Color color = LaserColorFor(character);
                float width = _laserWidth?.Value ?? 0.3f;
                int layer = character.gameObject.layer;

                laser.Line.gameObject.layer = layer;
                laser.Line.SetPosition(0, from);
                laser.Line.SetPosition(1, to);
                laser.Line.startColor = new Color(color.r, color.g, color.b, 0.9f);
                laser.Line.endColor = new Color(color.r, color.g, color.b, 0.6f);
                laser.Line.startWidth = width * 0.6f;
                laser.Line.endWidth = width;

                // The dot where the beam lands: a very short, wide segment with round caps.
                Vector3 along = (to - from).normalized;
                laser.Dot.gameObject.layer = layer;
                laser.Dot.SetPosition(0, to - along * 0.05f);
                laser.Dot.SetPosition(1, to);
                laser.Dot.startColor = laser.Dot.endColor = new Color(color.r, color.g, color.b, 1f);
                laser.Dot.startWidth = laser.Dot.endWidth = width * 3f;

                if (!laser.Line.enabled)
                {
                    laser.Line.enabled = true;
                    laser.Dot.enabled = true;
                    if (Explained.Add("first"))
                    {
                        Plugin.Log.LogInfo($"Aiming laser on: {from} -> {to}, layer {LayerMask.LayerToName(layer)} ({layer}), width {width}.");
                    }
                }
            }
            foreach (Character character in Gone)
            {
                if (Lasers.TryGetValue(character, out Laser laser))
                {
                    if (laser.Line != null)
                    {
                        Object.Destroy(laser.Line.gameObject);
                    }
                    if (laser.Dot != null)
                    {
                        Object.Destroy(laser.Dot.gameObject);
                    }
                    Lasers.Remove(character);
                }
            }
            Gone.Clear();
        }

        /// <summary>
        /// Whether the laser is on, and the target it points at (null = resting): on while the soldier is fighting and for
        /// [Lasers] StayOnSeconds after; it points at whatever the soldier is locked onto.
        /// </summary>
        private static bool ShouldShow(Character character, LaserAim aim, out IAttackable target)
        {
            target = null;
            if (character.IsDead() || !WantsLaser(character))
            {
                return false;
            }
            CharacterFightHandler fight = character.FightModule;
            Group group = character.Group;
            if (fight != null && fight.HaveEnemy())
            {
                target = fight.Enemy;
                if ((target is Object unityTarget && unityTarget == null) || target.Health == null || target.Health.IsDead())
                {
                    target = null;
                }
                else if (aim.Dropped != null)
                {
                    if (ReferenceEquals(target, aim.Dropped))
                    {
                        target = null; // let go of on the last order
                    }
                    else
                    {
                        aim.Dropped = null; // locked onto someone new
                    }
                }
            }
            bool attacked = group != null && group.GetTimeSinceLastAttacked() < 1f;
            if (target != null || attacked)
            {
                aim.CombatUntil = Time.time + LaserStayOn;
            }
            if (target == null && Time.time >= aim.CombatUntil)
            {
                return false; // the fight is long over
            }
            if ((_laserNightOnly == null || _laserNightOnly.Value) && !LaserByDay(character) && !(group != null && group.LightsController != null ? group.LightsController.ShouldLightsBeOn : IsNight))
            {
                Explain("it's daytime and [Lasers] NightOnly is on.");
                return false;
            }
            Weapon weapon = character.Weapon;
            if (weapon == null || weapon.IsMelee)
            {
                Explain("the wearer is using a melee weapon.");
                return false;
            }
            if (character.IsInsideEnterable())
            {
                if (character.Enterable is Gameplay.Rebuilding.Towers.IDefensible)
                {
                    return false; // a tower or gate draws its guards' lasers itself (Kit.Sentries)
                }
                if (!weapon.CanUseInsideEnterable)
                {
                    Explain("the wearer is inside a building with a gun that can't fire from one.");
                    return false;
                }
                if (target is ICharacter enemy && enemy.IsInsideEnterable())
                {
                    target = null; // clearing a building: no beam through the walls
                    return false;
                }
            }
            if (group == null)
            {
                return false;
            }
            if (character.IsInVehicle)
            {
                // As the game's own CanFightFromVehicle: not a driver on the move, no launchers, no tank passengers.
                Gameplay.Vehicles.Vehicle vehicle = character.VehicleModule != null ? character.VehicleModule.CurrentVehicle : null;
                if (vehicle == null)
                {
                    return false;
                }
                if (character.VehicleModule.IsDriver && vehicle.Movement.IsMoving())
                {
                    Explain("the wearer is driving.");
                    return false;
                }
                bool mounted = character.ItemsContainer.WeaponHandler.UseVehicleModificationWeapon;
                if (!mounted && (weapon.UseProjectile || vehicle.Data.GetVehicleType().ToString() == "ve_tank"))
                {
                    Explain("the wearer's gun can't fire from its vehicle.");
                    return false;
                }
            }
            return true;
        }

        private static readonly List<ICharacter> Members = new List<ICharacter>();

        private static bool Alive(ICharacter c) => c != null && !(c is Object unity && unity == null) && !c.IsDead();

        /// <summary>
        /// For looks: the enemy this soldier's beam picks out. The squad's first laser stays on the real target; the
        /// others take the next members of the target's group, in squad order, so the beams fan out over the group. A
        /// pick is kept until it dies or leaves that group, so beams don't hop about. Shooting is untouched.
        /// </summary>
        private static IAttackable Spread(Character character, IAttackable target, LaserAim aim)
        {
            if (_laserSpread != null && !_laserSpread.Value || !(target is ICharacter enemy))
            {
                aim.Shown = null;
                return target;
            }
            IGroup theirs = enemy.IGroup;
            if (theirs == null || theirs is Object unityGroup && unityGroup == null)
            {
                aim.Shown = null;
                return target;
            }
            if (Alive(aim.Shown) && ReferenceEquals(aim.Shown.IGroup, theirs) && !aim.Shown.IsInsideEnterable())
            {
                return aim.Shown;
            }
            // This soldier's place among its squad's laser carriers.
            int slot = 0;
            IGroup ours = ((ICharacter)character).IGroup;
            if (ours != null && !(ours is Object unityOurs && unityOurs == null))
            {
                foreach (ICharacter mate in ours.ICharacters)
                {
                    if (ReferenceEquals(mate, character))
                    {
                        break;
                    }
                    if (mate is Character m && Lasers.ContainsKey(m))
                    {
                        slot++;
                    }
                }
            }
            Members.Clear();
            Members.Add(enemy);
            foreach (ICharacter member in theirs.ICharacters)
            {
                if (!ReferenceEquals(member, enemy) && Alive(member) && !member.IsInsideEnterable())
                {
                    Members.Add(member);
                }
            }
            ICharacter pick = Members[slot % Members.Count];
            aim.Shown = pick;
            Members.Clear();
            return pick;
        }

        /// <summary>
        /// Where the laser of a soldier inside a building leaves it: the wall facing what it aims at, a floor up
        /// (the soldier itself is hidden somewhere inside).
        /// </summary>
        private static Vector3 WindowPoint(Character character, Vector3 aimAt)
        {
            Vector3 body = character.Position + Vector3.up * 1.2f;
            Bounds bounds = default;
            bool found = false;
            if (character.Enterable is Gameplay.Guns.IShotEnterable shot && shot.ShotBlockingCollider != null)
            {
                bounds = shot.ShotBlockingCollider.bounds;
                found = bounds.size.sqrMagnitude > 0.01f;
            }
            if (!found && character.Enterable is Component component && component != null)
            {
                Renderer renderer = component.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    bounds = renderer.bounds;
                    found = bounds.size.sqrMagnitude > 0.01f;
                }
            }
            if (!found)
            {
                return body;
            }
            float height = Mathf.Min(bounds.min.y + 2.5f, bounds.max.y - 0.3f);
            float shotY = character.ShotRaycaster != null ? character.ShotRaycaster.CachedTransform.position.y : 0f;
            if (shotY > height)
            {
                height = Mathf.Min(shotY, bounds.max.y - 0.3f); // the floor it shoots from (raised by Arsenal or High Ground)
            }
            Vector3 start = new Vector3(body.x, height, body.z);
            if (!bounds.Contains(start))
            {
                start = new Vector3(bounds.center.x, height, bounds.center.z);
            }
            Vector3 toward = LevelDirection(aimAt - start);
            if (toward == Vector3.zero)
            {
                return start;
            }
            float reach = bounds.extents.magnitude * 2f + 1f;
            Vector3 outside = start + toward * reach;
            Ray inward = new Ray(outside, -toward);
            // The world box is axis-aligned: on a turned building its corners stand far off the walls. Hit the real
            // shape: the building's colliders, else its mesh's own (turned) box.
            float best = float.MaxValue;
            if (character.Enterable is Component owner && owner != null)
            {
                Collider shotCollider = (character.Enterable as Gameplay.Guns.IShotEnterable)?.ShotBlockingCollider;
                if (shotCollider != null && shotCollider.enabled && shotCollider.Raycast(inward, out RaycastHit hit, reach * 2f))
                {
                    best = hit.distance;
                }
                else
                {
                    foreach (Collider collider in owner.GetComponentsInChildren<Collider>())
                    {
                        if (collider.enabled && !collider.isTrigger && collider.Raycast(inward, out hit, reach * 2f) && hit.distance < best)
                        {
                            best = hit.distance;
                        }
                    }
                }
                if (best == float.MaxValue)
                {
                    foreach (Renderer renderer in owner.GetComponentsInChildren<Renderer>())
                    {
                        Transform t = renderer.transform;
                        Vector3 a = t.InverseTransformPoint(outside);
                        Vector3 b = t.InverseTransformPoint(start);
                        Vector3 dir = b - a;
                        if (dir.sqrMagnitude < 1e-6f || !renderer.localBounds.IntersectRay(new Ray(a, dir), out float local))
                        {
                            continue;
                        }
                        float world = Vector3.Distance(outside, t.TransformPoint(a + dir.normalized * local));
                        if (world < best)
                        {
                            best = world;
                        }
                    }
                }
            }
            if (best == float.MaxValue && bounds.IntersectRay(inward, out float distance))
            {
                best = distance;
            }
            if (best == float.MaxValue)
            {
                return start;
            }
            return outside - toward * (best - 0.2f); // just outside the wall
        }

        /// <summary>
        /// Where the laser of a soldier in a vehicle leaves it: out of the side facing what it aims at, at window
        /// height, each seat a little apart (the soldier itself is hidden at the vehicle's centre).
        /// </summary>
        private static Vector3 VehiclePoint(Character character, Gameplay.Vehicles.Vehicle vehicle, Vector3 aimAt)
        {
            Vector3 centre = vehicle.Position + Vector3.up * 1.6f;
            Vector3 toward = LevelDirection(aimAt - centre);
            if (toward == Vector3.zero)
            {
                return centre;
            }
            int seat = 0;
            if (character.Group != null)
            {
                IReadOnlyList<Character> crew = character.Group.Characters;
                for (int i = 0; i < crew.Count; i++)
                {
                    if (ReferenceEquals(crew[i], character))
                    {
                        seat = i;
                        break;
                    }
                }
            }
            Vector3 side = Vector3.Cross(Vector3.up, toward).normalized;
            return centre + toward * 1.2f + side * (((seat % 4) - 1.5f) * 0.45f);
        }

        private static Laser Create(Character character)
        {
            Material material = LaserMaterial();
            if (material == null)
            {
                return null;
            }
            CharacterAttackFeedback feedback = character.GetComponentInChildren<CharacterAttackFeedback>(true);
            return new Laser
            {
                Line = NewLine("Arsenal_Laser", material, 2),
                Dot = NewLine("Arsenal_LaserDot", material, 6),
                Muzzle = feedback != null ? MuzzleRef(feedback) : null,
            };
        }

        internal static LineRenderer NewLine(string name, Material material, int caps)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.numCapVertices = caps;
            line.alignment = LineAlignment.View;
            line.enabled = false;
            return line;
        }

        internal static Material LaserMaterial()
        {
            if (_laserMaterial != null || _noShader)
            {
                return _laserMaterial;
            }
            foreach (string name in new[] { "Mobile/Particles/Additive", "Legacy Shaders/Particles/Additive", "Sprites/Default", "Hidden/Internal-Colored" })
            {
                Shader shader = Shader.Find(name);
                if (shader == null)
                {
                    continue;
                }
                _laserMaterial = new Material(shader) { name = "Arsenal_Laser", hideFlags = HideFlags.DontSave };
                _laserMaterial.renderQueue = 3100;
                Plugin.Log.LogInfo("Aiming lasers use shader " + name);
                return _laserMaterial;
            }
            _noShader = true;
            Plugin.Log.LogWarning("No shader found for aiming lasers; they're off.");
            return null;
        }
    }
}
