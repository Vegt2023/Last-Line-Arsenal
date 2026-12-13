using System;
using System.Collections.Generic;
using Arsenal.Kit;
using Gameplay.Buildings;
using Gameplay.GameResources;
using Gameplay.Scavenge;
using Gameplay.Units;
using Gameplay.Units.Characters;
using HarmonyLib;
using Serialization.Data.Citizens;

namespace Arsenal.Patches
{
    /// <summary>Arsenal items in building loot and on raiders and army soldiers (see Kit.WorldLoot).</summary>
    [HarmonyPatch]
    internal static class LootPatches
    {
        private static bool _failed;

        private static readonly AccessTools.FieldRef<GroupBuilder, List<CharacterSerializedInfo>> LoadingInfos =
            AccessTools.FieldRefAccess<GroupBuilder, List<CharacterSerializedInfo>>("_characterInfos");

        // What a building holds is drawn once, when it is first scavenged.
        [HarmonyPatch(typeof(ResourcesToFindProvider), nameof(ResourcesToFindProvider.Get), typeof(Building))]
        [HarmonyPostfix]
        private static void BuildingLoot(Building __0, List<ResourceCrate> __result)
        {
            try
            {
                WorldLoot.AddToBuilding(__0, __result);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        // New members of a new group (not a group loaded from a save: those keep what they had).
        [HarmonyPatch(typeof(GroupBuilder), "CreateCharacters")]
        [HarmonyPostfix]
        private static void NewMembers(GroupBuilder __instance, int __0, Group __1, Fraction __3)
        {
            try
            {
                if (LoadingInfos(__instance) == null)
                {
                    WorldLoot.EquipNewMembers(__1, __3, __0);
                }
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
                Plugin.Log.LogWarning("World loot failed: " + e);
            }
        }
    }
}
