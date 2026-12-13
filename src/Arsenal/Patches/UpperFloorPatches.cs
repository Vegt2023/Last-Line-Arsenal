using System;
using Arsenal.Kit;
using Gameplay.GameResources;
using Gameplay.Guns;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.LineOfSlight;
using Gameplay.Units.Views;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>Units inside a building shoot from its upper floors (Kit.UpperFloors).</summary>
    [HarmonyPatch]
    internal static class UpperFloorPatches
    {
        private static bool _failed;

        [HarmonyPatch(typeof(ShotRaycaster), nameof(ShotRaycaster.SetEnterable))]
        [HarmonyPostfix]
        private static void Entered(ShotRaycaster __instance, IShotEnterable __0)
        {
            if (_failed)
            {
                return;
            }
            try
            {
                UpperFloors.Entered(__instance, __0);
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Log.LogWarning("Shooting from upper floors failed, units shoot from ground level again: " + e);
            }
        }

        [HarmonyPatch(typeof(ShotRaycaster), nameof(ShotRaycaster.ExitEnterable))]
        [HarmonyPostfix]
        private static void Left(ShotRaycaster __instance) => UpperFloors.Left(__instance);

        /// <summary>Rockets and grenades leave from the same window the unit shoots from.</summary>
        [HarmonyPatch(typeof(CharacterAttackFeedback), nameof(CharacterAttackFeedback.GetWeaponFirePosition))]
        [HarmonyPostfix]
        private static void Launch(Character ____character, Weapon __0, ref Vector3 __result)
        {
            if (____character != null && __0 != null && __0.ResourceType != ResourceID.eq_mortar
                && UpperFloors.IsLifted(____character.ShotRaycaster) && ____character.IsInsideBuilding())
            {
                __result = ____character.ShotRaycaster.CachedTransform.position;
            }
        }
    }
}
