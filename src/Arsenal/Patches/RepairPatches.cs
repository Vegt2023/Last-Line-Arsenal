using System;
using System.Collections.Generic;
using Arsenal.Items;
using Arsenal.Kit;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Characters;
using HarmonyLib;

namespace Arsenal.Patches
{
    /// <summary>Armour repair kits and no merging of Arsenal armour (see Kit.Repairs).</summary>
    [HarmonyPatch]
    internal static class RepairPatches
    {
        private static bool _failed;

        private static readonly AccessTools.FieldRef<ItemsContainer, Character> Owner =
            AccessTools.FieldRefAccess<ItemsContainer, Character>("_character");

        // A soldier refilling from a container (their squad's hold, a vehicle, a stockroom they visit) also mends their
        // armour with any repair kits in it.
        [HarmonyPatch(typeof(ItemsContainer), nameof(ItemsContainer.TryTakeFromResourceContainer))]
        [HarmonyPostfix]
        private static void Refill(ItemsContainer __instance, ResourcesContainer __0, bool __1)
        {
            if (__1 || !ItemRegistry.HasGear)
            {
                return;
            }
            try
            {
                Repairs.TryRepair(Owner(__instance), __0);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        // Out of a fight, squads use the kits they carry.
        [HarmonyPatch(typeof(Character), nameof(Character.HealthUpdate))]
        [HarmonyPostfix]
        private static void FieldRepair(Character __instance)
        {
            if (!ItemRegistry.HasGear)
            {
                return;
            }
            try
            {
                Repairs.FieldRepair(__instance);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        // A spare set of the same Arsenal armour dragged onto a soldier swaps with the worn one instead of topping it up.
        [HarmonyPatch(typeof(ItemsContainer), nameof(ItemsContainer.AddResourcesDuringDrag))]
        [HarmonyPrefix]
        private static void Drag(ItemsContainer __instance, Dictionary<ResourceID, float> __0, Dictionary<ResourceID, float> __1)
        {
            if (!ItemRegistry.HasGear)
            {
                return;
            }
            try
            {
                Repairs.BeforeDrag(__instance, __0, __1);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        private static void Warn(Exception e)
        {
            if (!_failed)
            {
                _failed = true;
                Plugin.Log.LogWarning("Armour repair failed: " + e);
            }
        }
    }
}
