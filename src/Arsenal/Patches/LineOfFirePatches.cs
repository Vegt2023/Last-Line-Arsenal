using System;
using Arsenal.Kit;
using Gameplay.Buildings;
using Gameplay.Core;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Towers;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using Gameplay.Units.LineOfSlight;
using Gameplay.Units.Virtual;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>
    /// The game checks for buildings in the way only for weapons that hit at once: anything firing a projectile (the mortar,
    /// and so Arsenal's launchers) may shoot through them. Arsenal's flat-firing ones (Launchers.NeedsClearShot) get the
    /// ordinary gun check back, for soldiers and for towers. Lobbing grenade launchers keep the game's rule.
    /// </summary>
    [HarmonyPatch]
    internal static class LineOfFirePatches
    {
        private static bool _failed;

        [HarmonyPatch(typeof(CharacterFightHandler), nameof(CharacterFightHandler.CanShot))]
        [HarmonyPostfix]
        private static void SoldierCanShot(ICharacter ____character, IPositionUser __0, Vector3? __1, Weapon __2, ref bool __result)
        {
            if (!__result || _failed)
            {
                return;
            }
            try
            {
                Weapon weapon = __2 != null ? __2 : ____character?.Weapon;
                if (weapon == null || !weapon.UseProjectile || !Launchers.NeedsClearShot(weapon)
                    || !(____character is Character character) || !character.ShotRaycaster || __0 == null)
                {
                    return;
                }
                // As the game does for guns: the target's own building or wall doesn't block the shot at it.
                Collider own = __0 is Building building ? building.ShotBlockingCollider : __0 is Structure structure ? structure.Collider : null;
                ShotRaycaster raycaster = character.ShotRaycaster;
                bool added = own != null && raycaster.IgnoredColliders.Add(own);
                try
                {
                    __result = raycaster.CanShot(__1 ?? __0.Position);
                }
                finally
                {
                    if (added)
                    {
                        raycaster.IgnoredColliders.Remove(own);
                    }
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        [HarmonyPatch(typeof(StructureAttackPerformer), nameof(StructureAttackPerformer.CanShot))]
        [HarmonyPostfix]
        private static void TowerCanShot(ShotRaycaster ___shotRaycaster, Vector3 __1, Weapon __2, Building __3, IGroup __4, ref bool __result)
        {
            if (!__result || _failed || __2 == null || !__2.UseProjectileAmmo || !___shotRaycaster)
            {
                return;
            }
            try
            {
                if (!Launchers.NeedsClearShot(__2))
                {
                    return;
                }
                // The game's own check for a tower's guns.
                bool onBuilding = __3 != null;
                bool targetInside = __4?.Enterable is Building;
                __result = ___shotRaycaster.CanShot(__1, onBuilding && !targetInside ? __3 : null, onBuilding && targetInside);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        private static void Warn(Exception e)
        {
            _failed = true;
            Plugin.Log.LogWarning($"Line-of-fire check for launchers failed; they fire through buildings again. {e}");
        }
    }
}
