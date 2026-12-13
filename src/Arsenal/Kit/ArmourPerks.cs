using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using Arsenal.Items;
using Controllers.Time;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Movements;
using Gameplay.Units.Virtual;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// The perks of Arsenal armour sets: speed, vision, night vision, camouflage, reach, damage, squad healing, sickness,
    /// sun and blast protection, and the heavy gunner's harness (rotary and heavy weapons, weapon load, drawing fire).
    /// </summary>
    internal static class ArmourPerks
    {
        public static bool TryGetArmour(ICharacter character, out GearDef def)
        {
            def = null;
            Gear gear = character?.Gear;
            return gear != null && ItemRegistry.TryGetGear(gear.ResourceType, out def);
        }

        // ------------------------------------------------------------ per-squad summary

        /// <summary>What a squad's armour adds up to, worked out at most once a frame.</summary>
        private sealed class SquadPerks
        {
            public int Frame = -1;
            public float SpeedBonus;
            public float VisionBonus;
            public float NightVision;
            public float Heal;
            public bool InCombat;
        }

        private static readonly ConditionalWeakTable<Group, SquadPerks> Squads = new ConditionalWeakTable<Group, SquadPerks>();

        private const float OutOfCombatDelay = 10f; // game seconds without attacking or being attacked

        /// <summary>True while any member has attacked or been attacked in the last 10 game seconds.</summary>
        public static bool InCombat(Group group) => group != null && Of(group).InCombat;

        private static SquadPerks Of(Group group)
        {
            SquadPerks perks = Squads.GetOrCreateValue(group);
            if (perks.Frame == Time.frameCount)
            {
                return perks;
            }
            perks.Frame = Time.frameCount;
            perks.SpeedBonus = float.MaxValue;
            perks.VisionBonus = 0f;
            perks.NightVision = 0f;
            perks.Heal = 0f;
            perks.InCombat = false;
            int count = 0;
            float now = TimeController.GameplayTime;
            // By index, not foreach: the members can change while the game's movement update runs (it's seen
            // "collection was modified" here, and the game's own speed code fails on the same list).
            var members = group.Characters;
            for (int i = 0; members != null && i < members.Count; i++)
            {
                Character member;
                try
                {
                    member = members[i];
                }
                catch (ArgumentOutOfRangeException)
                {
                    break; // shrank under us
                }
                if (member == null)
                {
                    continue;
                }
                count++;
                if (now - member.LastAttackedTime < OutOfCombatDelay || (member.FightModule != null && member.FightModule.TimeSinceLastHit() < OutOfCombatDelay))
                {
                    perks.InCombat = true;
                }
                if (!TryGetArmour(member, out GearDef def))
                {
                    perks.SpeedBonus = 0f;
                    continue;
                }
                perks.SpeedBonus = Mathf.Min(perks.SpeedBonus, def.Perk(def.CfgSpeedBonus));
                perks.VisionBonus = Mathf.Max(perks.VisionBonus, def.Perk(def.CfgVision));
                perks.NightVision = Mathf.Max(perks.NightVision, def.Perk(def.CfgNightVision));
                if (!member.IsDead())
                {
                    perks.Heal = Mathf.Max(perks.Heal, def.Perk(def.CfgSquadHeal));
                }
            }
            if (count == 0 || perks.SpeedBonus == float.MaxValue)
            {
                perks.SpeedBonus = 0f;
            }
            return perks;
        }

        // ------------------------------------------------------------ speed (ghillie)

        private static readonly AccessTools.FieldRef<Movement, Character> MovementCharacter =
            AccessTools.FieldRefAccess<Movement, Character>("_character");

        /// <summary>Walking-speed bonus for this character: only when its whole squad wears armour with a speed bonus.</summary>
        public static float SpeedBonus(Movement movement)
        {
            Character character = MovementCharacter(movement);
            Group group = character != null ? character.Group : null;
            if (group == null || group.VehicleHandler == null || !group.VehicleHandler.IsWalkingGroup)
            {
                return 0f;
            }
            return Of(group).SpeedBonus;
        }

        // ------------------------------------------------------------ vision (ghillie, sniper), night vision (operator)

        public static float ViewRange(Group group, float range)
        {
            if (group == null || range <= 0f || group.ViewRangeOverride > 0f)
            {
                return range;
            }
            SquadPerks perks = Of(group);
            if (perks.NightVision > 0f && TimeController.IsNight() && group.Characters.Count > 0)
            {
                // The game swaps the day view range for a shorter night one; night vision takes the squad back towards the day range.
                CharacterStats stats = group.Characters[0]?.Stats;
                if (stats != null && stats.NightViewRange > 0f && stats.DayViewRange > stats.NightViewRange)
                {
                    range *= Mathf.Lerp(1f, stats.DayViewRange / stats.NightViewRange, Mathf.Clamp01(perks.NightVision));
                }
            }
            return range * (1f + perks.VisionBonus);
        }

        // ------------------------------------------------------------ camouflage (ghillie)

        private static readonly ConditionalWeakTable<Character, StrongBox<float>> LoudShots = new ConditionalWeakTable<Character, StrongBox<float>>();

        public static void OnShot(Character shooter, Weapon weapon)
        {
            if (shooter == null || !TryGetArmour(shooter, out GearDef def) || def.Perk(def.CfgCamouflage) <= 0f)
            {
                return;
            }
            if (IsQuiet(weapon))
            {
                return;
            }
            LoudShots.GetOrCreateValue(shooter).Value = TimeController.GameplayTime;
        }

        private static bool IsQuiet(Weapon weapon) =>
            weapon == null || weapon.IsMelee || ItemRegistry.IsSilenced(weapon)
            || weapon.ResourceType == Gameplay.GameResources.ResourceID.eq_bow
            || weapon.ResourceType == Gameplay.GameResources.ResourceID.eq_crossbow;

        /// <summary>False when the target is camouflaged from this attacker.</summary>
        public static bool CanSee(Character attacker, ICharacter target)
        {
            if (!(target is Character wearer) || attacker == null || !TryGetArmour(wearer, out GearDef def))
            {
                return true;
            }
            float range = def.Perk(def.CfgCamouflage);
            if (range > 0f && def.CfgCamouflageNightOnly != null && def.CfgCamouflageNightOnly.Value && !OperatorKit.IsNight)
            {
                return true;
            }
            if (range <= 0f || (attacker.Position - wearer.Position).sqrMagnitude <= range * range)
            {
                return true;
            }
            return LoudShots.TryGetValue(wearer, out StrongBox<float> lastLoud)
                   && TimeController.GameplayTime - lastLoud.Value < def.Perk(def.CfgCamouflageReveal);
        }

        // ------------------------------------------------------------ reach (sniper)

        /// <summary>Extra reach for the wearer's ranged weapons, on top of the Sharpshooter skill.</summary>
        public static float ReachBonus(Character character) =>
            TryGetArmour(character, out GearDef def) ? def.Perk(def.CfgReachBonus) : 0f;

        // ------------------------------------------------------------ ranged damage: steady aim (sniper), thermals (operator)

        private sealed class Stance
        {
            public Vector3 Position;
            public float StillSince;
        }

        private static readonly ConditionalWeakTable<Character, Stance> Stances = new ConditionalWeakTable<Character, Stance>();

        private const float StillTolerance = 2f; // metres a wearer may shuffle and still count as holding its position

        public static float ModifyDamage(ICharacter fighter, Weapon weapon, float damage)
        {
            if (!(fighter is Character character) || weapon == null || !TryGetArmour(character, out GearDef def))
            {
                return damage;
            }
            if (weapon.IsMelee)
            {
                return damage * (1f + def.Perk(def.CfgMeleeDamage)); // exoskeleton: powered swings
            }
            float bonus = 0f;
            float rotary = def.Perk(def.CfgRotaryDamage);
            if (rotary > 0f && ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef gun) && gun.IsRotary)
            {
                bonus += rotary;
            }
            float night = def.Perk(def.CfgNightDamage);
            if (night > 0f && OperatorKit.IsNight)
            {
                bonus += night;
            }
            float steady = def.Perk(def.CfgSteadyAimDamage);
            if (steady > 0f && HeldStill(character, def.Perk(def.CfgSteadyAimDelay)))
            {
                bonus += steady;
            }
            return damage * (1f + bonus);
        }

        /// <summary>
        /// Whether the wearer has held its position for the given time. Checked as it shoots: a wearer that has
        /// walked more than a couple of metres since its last shot starts the clock again.
        /// </summary>
        public static bool HeldStill(Character character, float delay)
        {
            float now = TimeController.GameplayTime;
            Vector3 position = character.Position;
            Stance stance = Stances.GetOrCreateValue(character);
            bool moving = (character.Movement != null && character.Movement.IsMoving())
                          || (stance.Position - position).sqrMagnitude > StillTolerance * StillTolerance
                          || stance.StillSince <= 0f;
            if (moving)
            {
                stance.Position = position;
                stance.StillSince = now;
                return delay <= 0f;
            }
            return now - stance.StillSince >= delay;
        }

        // ------------------------------------------------------------ heavy gunner: harness, frame, noise

        private static bool HeavyPerk(ICharacter character, Weapon weapon, Func<GearDef, ConfigEntry<float>> select, out float value)
        {
            value = 0f;
            if (weapon == null || weapon.IsMelee || !TryGetArmour(character, out GearDef def)
                || !ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef gun) || !gun.IsHeavy)
            {
                return false;
            }
            value = def.Perk(select(def));
            return value > 0f;
        }

        /// <summary>Multiplier on a heavy weapon's blast scatter: the harness holds it steady.</summary>
        public static float HeavyScatter(ICharacter character, Weapon weapon) =>
            HeavyPerk(character, weapon, d => d.CfgHeavyScatterCut, out float cut) ? 1f - Mathf.Clamp01(cut) : 1f;

        /// <summary>Multiplier on the time to the next shot with a heavy weapon: less recoil and sway to recover from.</summary>
        public static float HeavyCooldown(ICharacter character, Weapon weapon) =>
            HeavyPerk(character, weapon, d => d.CfgHeavyCooldownCut, out float cut) ? 1f - Mathf.Clamp(cut, 0f, 0.9f) : 1f;

        /// <summary>The share of a character's weapon weight its armour carries for it (exoskeleton).</summary>
        public static float WeaponLoadCut(Character character) =>
            TryGetArmour(character, out GearDef def) ? Mathf.Clamp01(def.Perk(def.CfgWeaponLoadCut)) : 0f;

        /// <summary>Metres closer than it really is the character seems, to enemies picking a target (loud armour).</summary>
        public static float DrawFire(ICharacter character) =>
            TryGetArmour(character, out GearDef def) ? def.Perk(def.CfgDrawFire) : 0f;

        // ------------------------------------------------------------ healing (medic), sun (hazmat)

        private static readonly AccessTools.FieldRef<Character, float> SunResistance =
            AccessTools.FieldRefAccess<Character, float>("_sunResistance");

        private static readonly ConditionalWeakTable<Character, StrongBox<float>> PendingHeal = new ConditionalWeakTable<Character, StrongBox<float>>();
        private static bool _loggedRates;

        /// <summary>Before the game's per-frame health update: less sun damage for protected wearers. Returns the value to restore, or -1.</summary>
        public static float BeforeHealthUpdate(Character character)
        {
            if (!TryGetArmour(character, out GearDef def))
            {
                return -1f;
            }
            float protection = def.Perk(def.CfgSunProtection);
            if (protection <= 0f)
            {
                return -1f;
            }
            float original = SunResistance(character);
            SunResistance(character) = original * (1f - Mathf.Clamp01(protection));
            return original;
        }

        public static void AfterHealthUpdate(Character character, float sunResistance)
        {
            if (sunResistance >= 0f)
            {
                SunResistance(character) = sunResistance;
            }
            Heal(character);
        }

        /// <summary>A medic heals the whole squad while it isn't fighting, at a multiple of the game's night-rest healing.</summary>
        private static void Heal(Character character)
        {
            Group group = character.Group;
            if (group == null || character.Health == null || character.IsDead() || TimeController.SpeedMultiplier <= 0f || character.Health.IsMax)
            {
                return;
            }
            SquadPerks perks = Of(group);
            if (perks.Heal <= 0f || perks.InCombat)
            {
                return;
            }
            float perHour = character.Health.GetPercentageValue(character.Draft.NightRecoveryPercentagePerGth) * perks.Heal;
            StrongBox<float> pending = PendingHeal.GetOrCreateValue(character);
            pending.Value += TimeController.ConvertGtsToGth(perHour) * TimeController.GameplayDeltaTime;
            if (pending.Value < 0.5f)
            {
                return;
            }
            if (!_loggedRates)
            {
                _loggedRates = true;
                Plugin.Log.LogInfo($"Medic healing: {perHour:0.#} HP per game hour (night rest {perHour / perks.Heal:0.#}, " +
                                   $"sun damage {character.Draft.SunDamagePerGth:0.#} × resistance per game hour).");
            }
            character.Health.AddHp(pending.Value);
            pending.Value = 0f;
        }

        // ------------------------------------------------------------ sickness (hazmat)

        /// <summary>True while the game picks who falls sick.</summary>
        public static bool PickingSick;

        public static bool IsSicknessImmune(Character character) =>
            TryGetArmour(character, out GearDef def) && def.CfgSicknessImmune != null && def.CfgSicknessImmune.Value;

        // ------------------------------------------------------------ explosions (EOD)

        /// <summary>Depth of explosion damage being dealt to squads right now.</summary>
        public static int InBlast;

        public static float BlastDamage(Character character, float damage)
        {
            if (InBlast <= 0 || !TryGetArmour(character, out GearDef def))
            {
                return damage;
            }
            return damage * (1f - Mathf.Clamp01(def.Perk(def.CfgBlastProtection)));
        }
    }
}
