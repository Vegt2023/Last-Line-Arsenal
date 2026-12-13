using System;
using System.Linq;
using Arsenal.Items;
using Arsenal.Kit;
using Controllers.Sickness;
using Controllers.Time;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using Gameplay.Units.FoodConsuming;
using Gameplay.Units.Movements;
using Gameplay.Units.Virtual;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>Ghillie: a squad that all wear it walks faster. The game caps speed modifiers at 100%, so raise the top speed instead.</summary>
    [HarmonyPatch(typeof(Movement), "CalculateSpeed")]
    internal static class SquadSpeedPatch
    {
        private static void Prefix(Movement __instance, out float __state)
        {
            __state = -1f;
            if (!ItemRegistry.HasGear)
            {
                return;
            }
            float bonus = ArmourPerks.SpeedBonus(__instance);
            if (bonus > 0f)
            {
                __state = __instance.MaxSpeed;
                __instance.MaxSpeed *= 1f + bonus;
            }
        }

        private static void Postfix(Movement __instance, float __state)
        {
            if (__state >= 0f)
            {
                __instance.MaxSpeed = __state;
            }
        }
    }

    /// <summary>Sniper: the wearer's guns reach further. The game asks this for the Sharpshooter skill's reach bonus, for ranged weapons only.</summary>
    [HarmonyPatch(typeof(Character), nameof(Character.GetSkillReachModificationValue))]
    internal static class ReachPatch
    {
        private static void Postfix(Character __instance, ref float __result)
        {
            if (ItemRegistry.HasGear)
            {
                __result += ArmourPerks.ReachBonus(__instance);
            }
        }
    }

    /// <summary>Ghillie, sniper: the wearer's squad sees further (fog of war and spotting enemies). Operator: night vision.</summary>
    [HarmonyPatch(typeof(Group), "GetCurrentViewRange")]
    internal static class ViewRangePatch
    {
        private static void Postfix(Group __instance, ref float __result)
        {
            if (ItemRegistry.HasGear)
            {
                __result = ArmourPerks.ViewRange(__instance, __result);
            }
        }
    }

    /// <summary>Ghillie: enemies can't pick a camouflaged wearer as a target from far away.</summary>
    [HarmonyPatch(typeof(OpponentSelector), "CanAttack")]
    internal static class CamouflagePatch
    {
        private static readonly AccessTools.FieldRef<OpponentSelector, Character> Attacker =
            AccessTools.FieldRefAccess<OpponentSelector, Character>("_character");

        private static void Postfix(OpponentSelector __instance, ICharacter __0, ref bool __result)
        {
            if (__result && ItemRegistry.HasGear && !ArmourPerks.CanSee(Attacker(__instance), __0))
            {
                __result = false;
            }
        }
    }

    /// <summary>Medic: squad healing. Hazmat: less sun damage. Both ride on the game's per-frame health update.</summary>
    [HarmonyPatch(typeof(Character), nameof(Character.HealthUpdate))]
    internal static class HealthUpdatePatch
    {
        private static void Prefix(Character __instance, out float __state)
        {
            __state = -1f;
            if (ItemRegistry.HasGear)
            {
                __state = ArmourPerks.BeforeHealthUpdate(__instance);
            }
        }

        private static void Postfix(Character __instance, float __state)
        {
            if (!ItemRegistry.HasGear)
            {
                return;
            }
            try
            {
                ArmourPerks.AfterHealthUpdate(__instance, __state);
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    _failed = true;
                    Plugin.Log.LogWarning("Armour healing/sun perk failed: " + e);
                }
            }
        }

        private static bool _failed;
    }

    /// <summary>
    /// Hazmat: wearers can't fall sick. The game skips vaccinated people when it picks who falls sick,
    /// so wearers count as vaccinated, but only while it's picking.
    /// </summary>
    [HarmonyPatch]
    internal static class SicknessPatch
    {
        private static readonly AccessTools.FieldRef<FoodConsumer, Character> Owner =
            AccessTools.FieldRefAccess<FoodConsumer, Character>("_owner");

        [HarmonyPatch(typeof(SicknessController), "MakeCitizensSick")]
        [HarmonyPrefix]
        private static void BeforePicking() => ArmourPerks.PickingSick = ItemRegistry.HasGear;

        [HarmonyPatch(typeof(SicknessController), "MakeCitizensSick")]
        [HarmonyFinalizer]
        private static void AfterPicking() => ArmourPerks.PickingSick = false;

        [HarmonyPatch(typeof(FoodConsumer), nameof(FoodConsumer.IsVaccinated), MethodType.Getter)]
        [HarmonyPostfix]
        private static void IsVaccinated(FoodConsumer __instance, ref bool __result)
        {
            if (ArmourPerks.PickingSick && !__result && ArmourPerks.IsSicknessImmune(Owner(__instance)))
            {
                __result = true;
            }
        }
    }

    /// <summary>Heavy gunner: the harness soaks up a heavy weapon's recoil, so the wearer is back on target sooner.</summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "ResetAttackCooldown")]
    internal static class HeavyRecoveryPatch
    {
        private static readonly AccessTools.FieldRef<CharacterFightHandler, float> NextAttack =
            AccessTools.FieldRefAccess<CharacterFightHandler, float>("_nextAttackTime");

        private static void Postfix(CharacterFightHandler __instance, Weapon __0)
        {
            if (!ItemRegistry.HasGear || !ItemRegistry.HasWeapons)
            {
                return;
            }
            float factor = ArmourPerks.HeavyCooldown(OperatorKit.Fighter(__instance), __0);
            if (factor < 1f)
            {
                float now = TimeController.GameplayTime;
                ref float next = ref NextAttack(__instance);
                next = now + (next - now) * factor;
            }
        }
    }

    /// <summary>
    /// Exoskeleton: the frame carries part of the wearer's weapon. The game slows a squad on foot to its slowest member:
    /// 1 - (armour penalty + weapon penalty). Work that out again with the weapon's share cut.
    /// The experimental build (Dec 2026) renamed the method to UpdateEqSkillSpeedModifer and made it additive: each member
    /// counts -(armour + weapon) + its Cardio bonus, the lowest wins, and 0 means "no modifier" instead of 1.
    /// </summary>
    [HarmonyPatch]
    internal static class WeaponLoadPatch
    {
        private static readonly AccessTools.FieldRef<GroupMovement, Group> GroupRef =
            AccessTools.FieldRefAccess<GroupMovement, Group>("_group");
        private static readonly AccessTools.FieldRef<GroupMovement, float> Modifier =
            AccessTools.FieldRefAccess<GroupMovement, float>("_currentEqSpeedModifer");

        private static bool _additive;

        private static System.Reflection.MethodBase TargetMethod()
        {
            System.Reflection.MethodInfo method = AccessTools.DeclaredMethod(typeof(GroupMovement), "UpdateEqSkillSpeedModifer");
            _additive = method != null;
            return method ?? AccessTools.DeclaredMethod(typeof(GroupMovement), "UpdateEqSpeedModifer");
        }

        private static void Postfix(GroupMovement __instance)
        {
            if (!ItemRegistry.HasGear)
            {
                return;
            }
            Group group = GroupRef(__instance);
            if (group == null || !group.Characters.Any(c => c != null && ArmourPerks.WeaponLoadCut(c) > 0f))
            {
                return;
            }
            Modifier(__instance) = _additive ? Additive(group) : Multiplied(group);
        }

        private static float Load(Character member)
        {
            ItemsContainer items = member.ItemsContainer;
            float gear = items.GearHandler?.Gear != null ? items.GearHandler.Gear.SpeedDecreaseValue : 0f;
            float weapon = items.WeaponHandler?.Weapon != null ? items.WeaponHandler.Weapon.SpeedDecreaseValue : 0f;
            weapon *= 1f - ArmourPerks.WeaponLoadCut(member);
            return Mathf.Clamp01(gear + weapon);
        }

        private static float Multiplied(Group group)
        {
            float modifier = 1f;
            foreach (Character member in group.Characters)
            {
                if (member?.ItemsContainer != null)
                {
                    modifier = Mathf.Min(modifier, 1f - Load(member));
                }
            }
            return modifier;
        }

        // Its own method: it names game members only the new build has, so on the old build it is never compiled.
        private static float Additive(Group group)
        {
            float lowest = 10f;
            foreach (Character member in group.Characters)
            {
                if (member?.ItemsContainer == null)
                {
                    continue;
                }
                Gameplay.Units.Skills.SkillsHandler skills = member.SkillsHandler;
                float cardio = skills != null && skills.HasActiveSkill(Gameplay.Units.Skills.SkillId.Cardio)
                    ? skills.GetSkillBonusValue(Gameplay.Units.Skills.SkillId.Cardio)
                    : 0f;
                lowest = Mathf.Min(lowest, cardio - Load(member));
            }
            return lowest != 0f && lowest < 10f ? 1f + lowest : 0f;
        }
    }

    /// <summary>
    /// Heavy gunner, exoskeleton: loud. Enemies pick the nearest target they can attack; to them, a loud wearer counts as
    /// closer than it is, so it draws their fire.
    /// </summary>
    [HarmonyPatch(typeof(OpponentSelector), nameof(OpponentSelector.Compare))]
    internal static class DrawFirePatch
    {
        private static readonly AccessTools.FieldRef<OpponentSelector, Vector3> From =
            AccessTools.FieldRefAccess<OpponentSelector, Vector3>("_comparePosition");

        private static bool Prefix(OpponentSelector __instance, ICharacter __0, ICharacter __1, ref int __result)
        {
            if (!ItemRegistry.HasGear || __0 == null || __1 == null)
            {
                return true;
            }
            float pullX = ArmourPerks.DrawFire(__0);
            float pullY = ArmourPerks.DrawFire(__1);
            if (pullX <= 0f && pullY <= 0f)
            {
                return true;
            }
            Vector3 from = From(__instance);
            float x = Vector3.Distance(from, __0.Position) - pullX;
            float y = Vector3.Distance(from, __1.Position) - pullY;
            __result = x < y ? -1 : x > y ? 1 : 0;
            return false;
        }
    }

    /// <summary>EOD: explosions hurt wearers far less.</summary>
    [HarmonyPatch]
    internal static class BlastPatch
    {
        [HarmonyPatch(typeof(Group), nameof(Group.ApplyAreaDamage))]
        [HarmonyPrefix]
        private static void BeforeBlast() => ArmourPerks.InBlast++;

        [HarmonyPatch(typeof(Group), nameof(Group.ApplyAreaDamage))]
        [HarmonyFinalizer]
        private static void AfterBlast() => ArmourPerks.InBlast = Math.Max(0, ArmourPerks.InBlast - 1);

        [HarmonyPatch(typeof(Character), nameof(Character.ReceiveDamage))]
        [HarmonyPrefix]
        private static void ReceiveDamage(Character __instance, ref float __1)
        {
            if (ArmourPerks.InBlast > 0 && ItemRegistry.HasGear)
            {
                __1 = ArmourPerks.BlastDamage(__instance, __1);
            }
        }
    }
}
