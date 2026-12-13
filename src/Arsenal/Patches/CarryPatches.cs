using System;
using Arsenal.Kit;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Player;
using HarmonyLib;
using UI.InfoPanels;
using UI.InfoPanels.SquadPanelScripts;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>Armour that carries more: ammo per soldier and crates per squad (see Kit.Carrying).</summary>
    [HarmonyPatch]
    internal static class CarryPatches
    {
        private static bool _failed;

        // The game sets a soldier's ammo maximum to their gun's magazine: raise it by their armour's ammo bonus.
        [HarmonyPatch(typeof(AmmunitionHandler), "FillMagazine")]
        [HarmonyPostfix]
        private static void FillMagazine(AmmunitionHandler __instance)
        {
            try
            {
                float more = Carrying.AmmoMultiplier(__instance);
                if (more > 1f && __instance.Ammunition != null)
                {
                    __instance.SetCapacity(__instance.Ammunition.MaxQuantity * more);
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        // ...and drops only the ammo beyond that raised maximum, not beyond the plain magazine.
        [HarmonyPatch(typeof(AmmunitionHandler), "DropOverflowAmmo")]
        [HarmonyPrefix]
        private static bool DropOverflowAmmo(AmmunitionHandler __instance, Weapon __0)
        {
            try
            {
                float more = Carrying.AmmoMultiplier(__instance);
                Weapon weapon = __0 ?? Carrying.CurrentWeapon(__instance);
                ResourceCrate ammo = __instance.Ammunition;
                if (more <= 1f || weapon == null || ammo == null)
                {
                    return true;
                }
                float carried = ResourceCrateExtensions.GetTrueQuantity(ammo);
                float room = weapon.magazineCapacity * more;
                if (carried > room)
                {
                    __instance.OnReadyToDropCrate?.Invoke(new ResourceCrate(ammo.ResourceID, (carried - room) / ammo.GetTrueQuantity(1f)));
                }
                return false;
            }
            catch (Exception e)
            {
                Warn(e);
                return true;
            }
        }

        // The soldier's weapon tooltip shows "Ammo carried / magazine" from the gun alone: show the raised maximum instead.
        [HarmonyPatch(typeof(ResourcePanel), nameof(ResourcePanel.ResetWeaponTooltipText))]
        [HarmonyPrefix]
        private static void AmmoTooltip(ResourcePanel __instance, ref float __1)
        {
            try
            {
                if (__1 >= 0f || !(__instance.ResourcePanelsHolder is SoldierPanel panel) || panel.Character == null)
                {
                    return;
                }
                AmmunitionHandler ammo = panel.Character.ItemsContainer?.AmmunitionHandler;
                Weapon weapon = ammo != null ? Carrying.CurrentWeapon(ammo) : null;
                float more = Carrying.AmmoMultiplier(panel.Character);
                if (weapon != null && !weapon.IsMelee && more > 1f)
                {
                    __1 = Mathf.Floor(weapon.magazineCapacity * more);
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        // The squad's hold: one slot per member in the game, plus the armour's extra slots.
        [HarmonyPatch(typeof(Group), "UpdateResourceContainerCapacity")]
        [HarmonyPrefix]
        private static bool UpdateHold(Group __instance, bool __0)
        {
            try
            {
                int extra = Carrying.ExtraSlots(__instance);
                if (extra <= 0)
                {
                    return true;
                }
                Carrying.ResizeHold(__instance, __0, __instance.Characters.Count + extra);
                return false;
            }
            catch (Exception e)
            {
                Warn(e);
                return true;
            }
        }

        [HarmonyPatch(typeof(Character), "OnGearChanged")]
        [HarmonyPostfix]
        private static void ArmourChanged(Character __instance)
        {
            if (!Items.ItemRegistry.HasGear)
            {
                return;
            }
            try
            {
                Carrying.OnArmourChanged(__instance);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        [HarmonyPatch(typeof(GroupBuilder), "LoadFromInfo")]
        [HarmonyPrefix]
        private static void LoadingSquad(Group __0)
        {
            try
            {
                Carrying.BeforeLoadingHold(__0);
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
                Plugin.Log.LogWarning("Armour carrying failed: " + e);
            }
        }
    }
}
