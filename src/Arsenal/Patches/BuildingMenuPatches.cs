using System;
using System.Collections.Generic;
using Arsenal.Kit;
using HarmonyLib;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace Arsenal.Patches
{
    /// <summary>
    /// Arsenal's buildings (Gunsmith, Sentry Control) in the game's building menu. The menu only switches on the buttons of
    /// buildings in the game's own unlock list, so theirs stayed off for good (clicks did nothing) whatever was researched,
    /// and it loads each button's picture from the game's asset store by building id, where theirs has none (a white
    /// square). Set both from Arsenal's own data.
    /// </summary>
    [HarmonyPatch]
    internal static class BuildingMenuPatches
    {
        private static bool _failed;

        private static readonly AccessTools.FieldRef<BuildingMenuCanvas, BuildingMenuWindow> ActiveSection =
            AccessTools.FieldRefAccess<BuildingMenuCanvas, BuildingMenuWindow>("_activeWindowSection");
        private static readonly AccessTools.FieldRef<ButtonWithIcon, Image> Icon =
            AccessTools.FieldRefAccess<ButtonWithIcon, Image>("btnIcon");
        private static readonly AccessTools.FieldRef<ButtonWithIcon, Image> IconActive =
            AccessTools.FieldRefAccess<ButtonWithIcon, Image>("btnIconActive");

        private static PlaceableObjectDraft OwnBuilding(string id)
        {
            if (id == Gunsmith.Id)
            {
                return Gunsmith.Draft;
            }
            if (id == SentryControl.Id)
            {
                return SentryControl.Draft;
            }
            return null;
        }

        /// <summary>The menu sets each button's unlocked state here: Arsenal's buildings from their research.</summary>
        [HarmonyPatch(typeof(BuildingMenuCanvas), "UpdateContent")]
        [HarmonyPostfix]
        private static void Unlocked(BuildingMenuCanvas __instance)
        {
            if (_failed)
            {
                return;
            }
            try
            {
                List<ButtonWithIcon> buttons = ActiveSection(__instance)?.ViewButtons;
                var content = SaveHandler.SaveData?.ContentStateController;
                if (buttons == null || content == null)
                {
                    return;
                }
                foreach (ButtonWithIcon button in buttons)
                {
                    if (button != null && OwnBuilding(button.Id) != null)
                    {
                        button.SetInteractableState(content.IsContentUnlocked(button.Id));
                    }
                }
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>A button's picture: Arsenal's buildings use their map icon.</summary>
        [HarmonyPatch(typeof(ButtonWithIcon), nameof(ButtonWithIcon.LoadIcon))]
        [HarmonyPostfix]
        private static void Picture(ButtonWithIcon __instance)
        {
            if (_failed)
            {
                return;
            }
            try
            {
                Sprite sprite = OwnBuilding(__instance.Id)?.PoiSprite;
                Image icon = Icon(__instance), active = IconActive(__instance);
                if (sprite == null || icon == null)
                {
                    return;
                }
                icon.sprite = sprite;
                if (active != null)
                {
                    active.sprite = sprite;
                }
                // As the game does once a picture has loaded: show the bright or the dim one as the button turns on and off.
                var swap = AccessTools.MethodDelegate<Action<bool>>(AccessTools.Method(typeof(ButtonWithIcon), "SetIconActive"), __instance);
                __instance.OnInteractableStateChanged -= swap;
                __instance.OnInteractableStateChanged += swap;
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private static void Fail(Exception e)
        {
            _failed = true;
            Plugin.Log.LogWarning("Building menu buttons for Arsenal's buildings failed: " + e);
        }
    }
}
