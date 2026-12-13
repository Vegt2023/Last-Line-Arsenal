using System;
using Arsenal.Kit;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Equipment;
using HarmonyLib;
using ScriptableObjectScripts.ResorceData;
using UI.InfoPanels;

namespace Arsenal.Patches
{
    /// <summary>The LAW as a squad item with its own button (see Kit.LawButton).</summary>
    [HarmonyPatch]
    internal static class LawPatches
    {
        private static bool _failed;

        // LAWs in a squad's hold become a LAW accessory (the game only makes them for grenades and mortars).
        [HarmonyPatch(typeof(Gameplay.Units.Equipment.AccessoryResources.AccessoryResourceResolver),
            nameof(Gameplay.Units.Equipment.AccessoryResources.AccessoryResourceResolver.CreateAccessory))]
        [HarmonyPrefix]
        private static bool CreateAccessory(AccessoryHandler __0, AccessoryResourceData __1, Group __2, ref AccessoryResource __result)
        {
            try
            {
                if (LawButton.Active && __1 != null && __1.ResourceData != null && __1.ResourceType == LawButton.LawId)
                {
                    __result = new LawAccessoryResource(__2, __1, __0);
                    return false;
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
            return true;
        }

        // While the LAW is armed, the game's grenade targeting (cursor, flight preview, the order) asks for grenades: hand it the LAW.
        [HarmonyPatch(typeof(AccessoryHandler), nameof(AccessoryHandler.TryGetAccessoryResource))]
        [HarmonyPrefix]
        private static bool LendGrenadeCursor(AccessoryHandler __instance, ResourceID __0, ref AccessoryResource __1, ref bool __result)
        {
            if (__0 != ResourceID.res_grenades || !LawButton.Active)
            {
                return true;
            }
            LawAccessoryResource law = LawButton.GetLaw(__instance);
            if (law == null || !law.IsReadyToUse || !law.IsActive)
            {
                return true;
            }
            __1 = law;
            __result = true;
            return false;
        }

        // A LAW fired from the squad panel is a ground attack, and uses up a LAW from the hold. A LAW held as a gun (army
        // soldiers, or a soldier from an older save) is thrown away after its shot instead, so it mustn't also use one up.
        [ThreadStatic] private static bool _groundAttack;

        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), nameof(Gameplay.Units.Characters.CharacterFightHandler.AttackOnGround))]
        [HarmonyPrefix]
        private static void BeforeGroundAttack() => _groundAttack = true;

        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), nameof(Gameplay.Units.Characters.CharacterFightHandler.AttackOnGround))]
        [HarmonyFinalizer]
        private static Exception AfterGroundAttack(Exception __exception)
        {
            _groundAttack = false;
            return __exception;
        }

        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "TryRemoveAmmo")]
        [HarmonyPrefix]
        private static bool UseUpLaw(Weapon __0) => _groundAttack || __0 == null || !LawButton.Active || __0.ResourceType != LawButton.LawId;

        [HarmonyPatch(typeof(SquadPanelInfo), "Awake")]
        [HarmonyPostfix]
        private static void PanelBuilt(SquadPanelInfo __instance)
        {
            try
            {
                LawButton.AddButton(__instance);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        [HarmonyPatch(typeof(SquadPanelInfo), "Update")]
        [HarmonyPostfix]
        private static void PanelUpdate(SquadPanelInfo __instance)
        {
            try
            {
                LawButton.Refresh(__instance);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        [HarmonyPatch(typeof(SquadPanelInfo), "OnDestroy")]
        [HarmonyPostfix]
        private static void PanelGone(SquadPanelInfo __instance) => LawButton.RemoveButton(__instance);

        private static void Warn(Exception e)
        {
            if (!_failed)
            {
                _failed = true;
                Plugin.Log.LogWarning("LAW button failed: " + e);
            }
        }
    }
}
