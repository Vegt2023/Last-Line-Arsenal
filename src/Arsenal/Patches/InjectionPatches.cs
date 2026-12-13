using System;
using System.Collections.Generic;
using Arsenal.Items;
using Arsenal.Tech;
using Data.Building;
using Data.Resorces;
using Gameplay.Research;
using HarmonyLib;
using Installers;

namespace Arsenal.Patches
{
    /// <summary>
    /// Runs when a game scene starts, right after the game publishes its static data containers.
    /// This is before any save is loaded, so saved Arsenal items find their data.
    /// </summary>
    [HarmonyPatch(typeof(GameInstaller), "InitializeStaticScriptableObjects")]
    internal static class GameInstallerPatch
    {
        private static void Postfix()
        {
            try
            {
                ItemRegistry.InjectResources(ResourcesDataContainer.Instance);
                Kit.LawButton.Register(ResourcesDataContainer.Instance);
                ItemRegistry.InjectProductions(BuildingsDatas.Instance);
                Kit.Gunsmith.Create(BuildingsDatas.Instance);
                Kit.SentryControl.Create(BuildingsDatas.Instance);
                if (Debug.TestSpawner.Debug)
                {
                    ItemRegistry.DumpOnce(ResourcesDataContainer.Instance, BuildingsDatas.Instance);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Failed to register Arsenal items: " + e);
            }
        }
    }

    /// <summary>Adds our items to the UI resource groups the first time a panel config is read.</summary>
    [HarmonyPatch]
    internal static class ResourcePanelDataPatch
    {
        [HarmonyPatch(typeof(ResourcePanelData), nameof(ResourcePanelData.GetGroup))]
        [HarmonyPrefix]
        private static void BeforeGetGroup(ResourcePanelData __instance) => Inject(__instance);

        [HarmonyPatch(typeof(ResourcePanelData), nameof(ResourcePanelData.ResourceGroups), MethodType.Getter)]
        [HarmonyPrefix]
        private static void BeforeResourceGroups(ResourcePanelData __instance) => Inject(__instance);

        private static void Inject(ResourcePanelData panel)
        {
            try
            {
                ItemRegistry.InjectPanel(panel);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Failed to add Arsenal items to resource panels: " + e);
            }
        }
    }

    /// <summary>
    /// An Arsenal research with a second prerequisite (ResearchDef.AlsoNeeds) stays locked when its tree parent
    /// completes until that one is done too; this also covers loading a save.
    /// </summary>
    [HarmonyPatch(typeof(Research), nameof(Research.SetState))]
    internal static class ResearchGatePatch
    {
        private static void Prefix(Research __instance, ref ResearchStates newState)
        {
            if (newState == ResearchStates.unlocked && __instance.ResearchState == ResearchStates.locked
                && ResearchRegistry.HeldBack(__instance.GetID()))
            {
                newState = ResearchStates.locked;
            }
        }
    }

    /// <summary>A research was completed: unlock the Arsenal ones whose second prerequisite it was.</summary>
    [HarmonyPatch(typeof(ResearchController), nameof(ResearchController.SetResearchState))]
    internal static class ResearchGateCompletedPatch
    {
        private static void Postfix(ResearchController __instance, ResearchID researchId, ResearchStates newState)
        {
            if (newState != ResearchStates.completed)
            {
                return;
            }
            try
            {
                ResearchRegistry.OnCompleted(__instance, researchId);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Arsenal research unlock failed: " + e.Message);
            }
        }
    }

    /// <summary>Adds Arsenal's research nodes just before the controller builds its research list.</summary>
    [HarmonyPatch(typeof(ResearchController), "Start")]
    internal static class ResearchControllerPatch
    {
        private static void Prefix(ResearchController __instance)
        {
            try
            {
                ResearchRegistry.Inject(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Failed to add Arsenal research: " + e);
            }
        }
    }

    /// <summary>
    /// Our recipes aren't in the game's unlock list. A recipe gated by an Arsenal research is unlocked
    /// when that research is completed; any other takes the unlock state of the vanilla recipe it was
    /// copied from.
    /// </summary>
    [HarmonyPatch]
    internal static class ContentUnlockPatch
    {
        [HarmonyPatch(typeof(ContentStateController), nameof(ContentStateController.IsContentUnlocked))]
        [HarmonyPrefix]
        private static bool IsContentUnlocked(ref string __0, ref bool __result)
        {
            if (__0 != null && ItemRegistry.ExtraResearch.TryGetValue(__0, out string extra)
                && !ResearchRegistry.IsCompleted(extra, out bool extraKnown) && extraKnown)
            {
                __result = false; // a game recipe that also needs an Arsenal research (the sniper rifle needs Optics)
                return false;
            }
            if (__0 != null && ItemRegistry.UnlockResearch.TryGetValue(__0, out string research))
            {
                bool done = ResearchRegistry.IsCompleted(research, out bool known);
                if (known)
                {
                    __result = done;
                    return false;
                }
            }
            if (__0 != null && ItemRegistry.UnlockAlias.TryGetValue(__0, out string target))
            {
                if (string.IsNullOrEmpty(target))
                {
                    __result = true;
                    return false;
                }
                __0 = target;
            }
            return true;
        }

        [HarmonyPatch(typeof(ContentStateController), nameof(ContentStateController.IsContent))]
        [HarmonyPrefix]
        private static void IsContent(ref string __0) => Redirect(ref __0);

        [HarmonyPatch(typeof(ContentStateController), nameof(ContentStateController.GetContentIdx))]
        [HarmonyPrefix]
        private static void GetContentIdx(ref string __0) => Redirect(ref __0);

        /// <summary>Names the research to show on a locked Arsenal recipe.</summary>
        [HarmonyPatch(typeof(ResearchController), nameof(ResearchController.GetResearchUnlockingContent))]
        [HarmonyPrefix]
        private static bool GetResearchUnlockingContent(ref string __0, ref List<ResearchID> __result)
        {
            if (__0 != null && ItemRegistry.ExtraResearch.TryGetValue(__0, out string extra)
                && !ResearchRegistry.IsCompleted(extra, out bool extraKnown) && extraKnown
                && ResearchRegistry.TryGetResearchId(extra, out ResearchID extraId)
                && SaveHandler.SaveData?.ContentStateController != null)
            {
                // Name the Arsenal research when it's the one still missing.
                __result = new List<ResearchID> { extraId };
                return false;
            }
            if (__0 != null && ItemRegistry.UnlockResearch.TryGetValue(__0, out string research)
                && ResearchRegistry.TryGetResearchId(research, out ResearchID id))
            {
                __result = new List<ResearchID> { id };
                return false;
            }
            Redirect(ref __0);
            return true;
        }

        private static void Redirect(ref string contentId)
        {
            if (contentId != null && ItemRegistry.UnlockAlias.TryGetValue(contentId, out string target) && !string.IsNullOrEmpty(target))
            {
                contentId = target;
            }
        }
    }
}
