using System;
using System.Collections.Generic;
using System.Reflection;
using Arsenal.Items;
using Arsenal.Kit;
using Controllers.Time;
using Gameplay.GameResources;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>Draws Arsenal armour (the game's switch only knows its own armour) and restores the look when it comes off.</summary>
    [HarmonyPatch]
    internal static class ArmourLookPatch
    {
        [HarmonyPatch(typeof(CharacterTextureRandomizer), nameof(CharacterTextureRandomizer.SetArmorAppearance))]
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        private static bool SetArmorAppearance(CharacterTextureRandomizer __instance, ResourceID __0)
        {
            if (!ItemRegistry.HasGear)
            {
                return true;
            }
            try
            {
                return !OperatorKit.SetArmourLook(__instance, __0);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Armour look failed: " + e.Message);
                return true;
            }
        }

        [HarmonyPatch(typeof(CharacterTextureRandomizer), nameof(CharacterTextureRandomizer.Init))]
        [HarmonyPrefix]
        private static void BeforeInit(CharacterTextureRandomizer __instance, out bool __state) =>
            __state = ItemRegistry.HasGear && !OperatorKit.WasInitialized(__instance);

        [HarmonyPatch(typeof(CharacterTextureRandomizer), nameof(CharacterTextureRandomizer.Init))]
        [HarmonyPostfix]
        private static void AfterInit(CharacterTextureRandomizer __instance, bool __state)
        {
            if (__state)
            {
                OperatorKit.AfterInit(__instance);
            }
        }
    }

    /// <summary>Night-ops armour: no flashlight.</summary>
    [HarmonyPatch]
    internal static class FlashlightPatch
    {
        [HarmonyPatch(typeof(Flashlight), nameof(Flashlight.TurnOn))]
        [HarmonyPrefix]
        private static bool TurnOn(Flashlight __instance)
        {
            if (!ItemRegistry.HasGear)
            {
                return true;
            }
            Character character = __instance.GetComponentInParent<Character>();
            if (character != null && OperatorKit.HidesFlashlight(character))
            {
                __instance.TurnOff();
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(Character), "OnGearChanged")]
        [HarmonyPostfix]
        private static void OnGearChanged(Character __instance)
        {
            if (!ItemRegistry.HasGear)
            {
                return;
            }
            try
            {
                OperatorKit.AfterGearChanged(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Flashlight update failed: " + e.Message);
            }
        }
    }

    /// <summary>
    /// Night vision / thermals in building fights: the enemies inside react later and wearers hit harder.
    /// Fights inside buildings run on a clock; a character may only strike once it passes its initiative.
    /// </summary>
    [HarmonyPatch]
    internal static class BuildingClearingPatch
    {
        [HarmonyPatch(typeof(CharacterFightHandler), nameof(CharacterFightHandler.GetMaxInitiative))]
        [HarmonyPostfix]
        private static void GetMaxInitiative(CharacterFightHandler __instance, ref float __result)
        {
            if (ItemRegistry.HasGear)
            {
                __result = OperatorKit.ModifyInitiative(__instance, __result);
            }
        }

        [HarmonyPatch(typeof(CharacterFightHandler), "GetDamage")]
        [HarmonyPostfix]
        private static void GetDamage(CharacterFightHandler __instance, Weapon __0, ref float __result)
        {
            if (ItemRegistry.HasGear)
            {
                __result = OperatorKit.ModifyDamage(__instance, __result);
                __result = ArmourPerks.ModifyDamage(OperatorKit.Fighter(__instance), __0, __result); // steady aim, thermals
            }
        }
    }

    /// <summary>Aiming lasers: fitted when a soldier with one locks onto a target.</summary>
    [HarmonyPatch(typeof(CharacterFightHandler), nameof(CharacterFightHandler.MarkAsEnemy))]
    internal static class LaserLockPatch
    {
        private static void Postfix(CharacterFightHandler __instance)
        {
            if (!ItemRegistry.HasGear && !ItemRegistry.HasWeapons)
            {
                return;
            }
            try
            {
                OperatorKit.OnLocked(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Laser update failed: " + e.Message);
            }
        }
    }

    /// <summary>A squad's new order: its lasers let go of their targets (see OperatorKit.OnOrder).</summary>
    [HarmonyPatch(typeof(Gameplay.Units.Player.OrdersHandlers), nameof(Gameplay.Units.Player.OrdersHandlers.GiveOrder))]
    internal static class LaserOrderPatch
    {
        private static bool _failed;

        private static void Postfix(Gameplay.Units.Group ____group, Gameplay.Units.Orders.Order __0)
        {
            if (_failed || (!ItemRegistry.HasGear && !ItemRegistry.HasWeapons))
            {
                return;
            }
            try
            {
                OperatorKit.OnOrder(____group, __0);
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Log.LogWarning("Laser order reset failed: " + e.Message);
            }
        }
    }

    /// <summary>After each attack: lasers (in case the soldier never locked on), camouflage reveal, single-use launchers.</summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "OnAttackedEnemy")]
    internal static class LaserShotPatch
    {
        private static void Postfix(CharacterFightHandler __instance, IAttackable __0)
        {
            if (!ItemRegistry.HasGear && !ItemRegistry.HasWeapons)
            {
                return;
            }
            try
            {
                OperatorKit.OnLocked(__instance);
                ArmourPerks.OnShot(OperatorKit.Fighter(__instance), __instance.LastUsedWeapon);
                Launchers.AfterAttack(OperatorKit.Fighter(__instance), __instance.LastUsedWeapon);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Laser update failed: " + e.Message);
            }
        }
    }

    /// <summary>Keeps hold of the game's clock, to tell night from day.</summary>
    [HarmonyPatch]
    internal static class TimeControllerCapturePatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => AccessTools.GetDeclaredConstructors(typeof(TimeController));

        private static void Postfix(TimeController __instance) => OperatorKit.Capture(__instance);
    }
}
