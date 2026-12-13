using System;
using System.Collections.Generic;
using Gameplay.Production;
using Gameplay.Rebuilding;
using HarmonyLib;
using TMPro;
using UI.InfoPanels.NestedUIElements;
using UnityEngine.UI;

namespace Arsenal.Patches
{
    /// <summary>The Gunsmith (Kit.Gunsmith): what changes for buildings already in a save.</summary>
    [HarmonyPatch]
    internal static class GunsmithPatches
    {
        /// <summary>
        /// An arms factory saved while making a recipe that moved to the Gunsmith would otherwise start on its first
        /// recipe (ammunition). It makes the plain gun that build starts from instead (a CQB SMG: the SMG), when it
        /// makes that gun. The arms factory's list has no "nothing" entry to fall back to.
        /// </summary>
        [HarmonyPatch(typeof(ProductionWork), nameof(ProductionWork.SetProductionData))]
        [HarmonyPostfix]
        private static void MovedRecipe(ProductionWork __instance, string __0, bool __1)
        {
            if (__1 || string.IsNullOrEmpty(__0) || !Kit.Gunsmith.Moved.Contains(__0))
            {
                return;
            }
            if (__instance.ProductionData != null && __instance.ProductionData.Id == __0)
            {
                return; // a Gunsmith: it has the recipe
            }
            ProductionData plain = Kit.Gunsmith.PlainGunFor(__0, __instance.Data?.productions);
            if (plain != null)
            {
                __instance.ChangeProduction(plain);
            }
            Plugin.Log.LogInfo($"Gunsmith: an arms factory was making {__0}, which the Gunsmith makes now; " +
                               $"it makes {(plain != null ? plain.Id : __instance.ProductionData?.Id ?? "nothing")} instead.");
        }

        private static bool _screenFailed;

        /// <summary>The Gunsmith's garage screen (Kit.GunsmithScreen): runs once the panel listed the building's recipes.</summary>
        [HarmonyPatch(typeof(ProductionPanel), nameof(ProductionPanel.ShowModuleWithStructure))]
        [HarmonyPostfix]
        private static void Screen(ProductionPanel __instance, Structure __0, List<ProductionBar> ____productionBars,
                                   ScrollRect ___storageScrollRect, TextMeshProUGUI ___panelLabel)
        {
            if (_screenFailed)
            {
                return;
            }
            try
            {
                Kit.GunsmithScreen.Shown(__instance, __0, ____productionBars, ___storageScrollRect, ___panelLabel);
            }
            catch (Exception e)
            {
                _screenFailed = true; // the plain list still works
                Plugin.Log.LogWarning("Gunsmith screen failed, the Gunsmith shows its plain recipe list: " + e);
            }
        }
    }
}
