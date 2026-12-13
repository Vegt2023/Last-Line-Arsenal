using System;
using Arsenal.Items;
using Arsenal.Kit;
using Audio;
using Gameplay.Explosives.Explosions;
using Gameplay.Core;
using Gameplay.Units.Combat.Projectiles;
using Gameplay.Units.Interfaces;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>Launchers: scatter and flight time for their blasts, their crater when the blast lands, and their explosion sound.</summary>
    [HarmonyPatch]
    internal static class LauncherPatches
    {
        private static bool _failed;

        [HarmonyPatch(typeof(ExplosionsController), nameof(ExplosionsController.CreateExplosion))]
        [HarmonyPrefix]
        private static bool CreateExplosion(ExplosionsController __instance, ref Vector3 __0, ref ExplosionSettings __1, IAreaDamageApplier __2)
        {
            if (!ItemRegistry.HasWeapons)
            {
                return true;
            }
            try
            {
                if (ShellImpacts.SkipExplosion(__0))
                {
                    return false; // a dud
                }
                Launchers.BeforeExplosion(__instance, ref __0, ref __1, __2);
            }
            catch (Exception e)
            {
                Warn(e);
            }
            return true;
        }

        [HarmonyPatch(typeof(ExplosionsController), nameof(ExplosionsController.CreateExplosionCrater))]
        [HarmonyPrefix]
        private static bool CreateExplosionCrater(Vector3 __0) =>
            !ItemRegistry.HasWeapons || (!ShellImpacts.SkipCrater(__0) && Launchers.BeforeCrater(__0));

        [HarmonyPatch(typeof(SoundEffectsHandler), nameof(SoundEffectsHandler.PlayDefaultExplosion))]
        [HarmonyPrefix]
        private static bool PlayDefaultExplosion(Vector3 __0)
        {
            if (!ItemRegistry.HasWeapons)
            {
                return true;
            }
            try
            {
                return !Launchers.OnExplosionSound(__0);
            }
            catch (Exception e)
            {
                Warn(e);
                return true;
            }
        }

        /// <summary>Notes the attack being made, so an explosive hit can be credited to the shooter (see Launchers.CreditHit).</summary>
        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "OnAttackedEnemy")]
        [HarmonyPrefix]
        private static void BeforeAttack(Gameplay.Units.Characters.CharacterFightHandler __instance, IAttackable __0)
        {
            Launchers.AttackingFight = ItemRegistry.HasWeapons ? __instance : null;
            Launchers.AttackingTarget = __0;
        }

        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "OnAttackedEnemy")]
        [HarmonyFinalizer]
        private static void AfterAttack()
        {
            Launchers.AttackingFight = null;
            Launchers.AttackingTarget = null;
        }

        // Arcing launchers fire the mortar's round: the game scatters it by the weapon's hit offset. For one shot, that
        // offset is re-sized (put back straight after): a direct-fire round scatters by distance, like a blast does, and the
        // heavy gunner's harness tightens it while firing before set-up widens it.
        private static readonly AccessTools.FieldRef<Gameplay.Units.Equipment.Weapon, ProjectileResourceSettings> LobSettings =
            AccessTools.FieldRefAccess<Gameplay.Units.Equipment.Weapon, ProjectileResourceSettings>("projectileResourceSettings");
        private static readonly AccessTools.FieldRef<ProjectileResourceSettings, float> LobOffset =
            AccessTools.FieldRefAccess<ProjectileResourceSettings, float>("radiusOffsetToHitPrediction");

        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "AttackWithProjectile")]
        [HarmonyPrefix]
        private static void BeforeLob(Gameplay.Units.Characters.CharacterFightHandler __instance, IPositionUser __0,
                                      Gameplay.Units.Equipment.Weapon __1, out ProjectileResourceSettings __state)
        {
            __state = null;
            if (!ItemRegistry.HasWeapons || __1 == null)
            {
                return;
            }
            try
            {
                if (!Launchers.TryGetLauncher(__1, out WeaponDef def) || !def.IsArcing)
                {
                    return;
                }
                Launchers.Aiming(__instance, __0, __1, def);
                ProjectileResourceSettings settings = LobSettings(__1);
                if (settings == null)
                {
                    return;
                }
                Gameplay.Units.Characters.Character gunner = OperatorKit.Fighter(__instance);
                float offset = LobOffset(settings);
                float wanted = offset;
                if (def.IsDirectFire && gunner != null && __0 != null)
                {
                    Vector3 flat = __0.Position - gunner.Position;
                    flat.y = 0f;
                    wanted = def.BlastScatterValue * flat.magnitude;
                }
                wanted *= Launchers.Steadiness(gunner, __1, def);
                if (!Mathf.Approximately(wanted, offset))
                {
                    _lobOffset = offset;
                    LobOffset(settings) = wanted;
                    __state = settings;
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "AttackWithProjectile")]
        [HarmonyFinalizer]
        private static void AfterLob(ProjectileResourceSettings __state)
        {
            Launchers.DoneAiming();
            if (__state != null)
            {
                LobOffset(__state) = _lobOffset;
            }
        }

        // The game only fires a round at targets past the weapon's close range (30 m for the rockets and rifles) and makes
        // a plain hit, with no blast, closer in. Arsenal's round-firing weapons fire their round at any range: the safety
        // rule (SafeDistance) already keeps them from firing point blank.
        [HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), nameof(Gameplay.Units.Characters.CharacterFightHandler.IsInMinAttackRange))]
        [HarmonyPostfix]
        private static void FiresAtAnyRange(Gameplay.Units.Characters.CharacterFightHandler __instance, ref bool __result)
        {
            if (__result || !ItemRegistry.HasWeapons)
            {
                return;
            }
            Gameplay.Units.Characters.Character character = OperatorKit.Fighter(__instance);
            if (character != null && !character.VehicleModule.InVehicle
                && Launchers.TryGetLauncher(character.Weapon, out WeaponDef def) && def.IsArcing)
            {
                __result = true;
            }
        }

        // Direct-fire rounds fly at their own speed: before the game predicts where the target will be, and at launch.
        [HarmonyPatch(typeof(TrajectoryUtils), nameof(TrajectoryUtils.PredictProjectileHitPosition))]
        [HarmonyPrefix]
        private static void BeforePredict(IPositionUser __0, Gameplay.Units.Equipment.Weapon __1, Vector3 __2)
        {
            if (ItemRegistry.HasWeapons && __0 != null && __1 != null)
            {
                Launchers.SetFlightSpeed(__1.ProjectileDraft, __2, __0.Position);
            }
        }

        [HarmonyPatch(typeof(ProjectilesController), nameof(ProjectilesController.LaunchProjectile),
            new[] { typeof(ProjectileDraft), typeof(Vector3), typeof(Vector3), typeof(IAreaDamageApplier) })]
        [HarmonyPrefix]
        private static void BeforeLaunch(ProjectileDraft __0, Vector3 __1, Vector3 __2)
        {
            if (ItemRegistry.HasWeapons)
            {
                Launchers.SetFlightSpeed(__0, __1, __2);
            }
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Initialize))]
        [HarmonyPostfix]
        private static void RoundLaunched(Projectile __instance)
        {
            if (!ItemRegistry.HasWeapons)
            {
                return;
            }
            try
            {
                Launchers.OnRoundLaunched(__instance);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        // Rounds hit the buildings in their way, and arm only past their arming distance (see ShellImpacts).
        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Launch), new[] { typeof(CurveMovementData) })]
        [HarmonyPrefix]
        private static void BeforeFlight(Projectile __instance, ref CurveMovementData __0)
        {
            if (!ItemRegistry.HasWeapons || _flightFailed)
            {
                return;
            }
            try
            {
                ShellImpacts.BeforeFlight(__instance, ref __0);
            }
            catch (Exception e)
            {
                _flightFailed = true;
                Plugin.Log.LogWarning("Shell impacts failed, rounds fly through buildings again: " + e);
            }
        }

        private static bool _flightFailed;

        [HarmonyPatch(typeof(ProjectilesController), "OnProjectileDestroyed")]
        [HarmonyPrefix]
        private static void RoundLanded(Projectile __0)
        {
            if (!ItemRegistry.HasWeapons || __0 == null)
            {
                return;
            }
            try
            {
                Launchers.OnLanded(__0, ShellImpacts.Landed(__0));
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        private static float _lobOffset;

        private static void Warn(Exception e)
        {
            if (!_failed)
            {
                _failed = true;
                Plugin.Log.LogWarning("Launcher blast failed: " + e);
            }
        }
    }
}

namespace Arsenal.Patches
{
    using Gameplay.Units;
    using Gameplay.Units.Characters;
    using Gameplay.Units.Equipment;
    using UI.InfoPanels;
    using UI.InfoPanels.SquadPanelScripts;

    /// <summary>
    /// Guns that need no ammo (the LAW, the compound bow). The game hands a soldier their melee weapon whenever
    /// their ammo is at zero, whether or not the gun uses any, and its soldier panel shows the gun as out of ammo.
    /// </summary>
    [HarmonyPatch]
    internal static class AmmolessWeaponPatches
    {
        public static bool IsAmmoless(Weapon weapon) =>
            weapon != null && !weapon.IsMelee && !weapon.UsesAmmunition() && ItemRegistry.IsArsenalItem(weapon.ResourceType);

        [HarmonyPatch(typeof(Character), nameof(Character.Weapon), MethodType.Getter)]
        [HarmonyPostfix]
        private static void Weapon(Character __instance, ref Weapon __result)
        {
            WeaponHandler handler = __instance.ItemsContainer?.WeaponHandler;
            if (handler == null || __result != handler.DefaultWeapon || handler.UseVehicleModificationWeapon)
            {
                return;
            }
            Weapon own = handler.Weapon;
            if (own != __result && IsAmmoless(own) && !__instance.IsInWater())
            {
                __result = own;
            }
        }

        private static readonly AccessTools.FieldRef<SoldierPanel, ResourcePanel> WeaponSlot =
            AccessTools.FieldRefAccess<SoldierPanel, ResourcePanel>("_weapon");
        private static readonly AccessTools.FieldRef<SoldierPanel, Material> AmmoPresent =
            AccessTools.FieldRefAccess<SoldierPanel, Material>("ammoPresentMaterial");
        private static readonly AccessTools.FieldRef<SoldierPanel, ItemsContainer> Items =
            AccessTools.FieldRefAccess<SoldierPanel, ItemsContainer>("_itemsContainer");

        /// <summary>
        /// The squad's weapon (banner and map icon, fight range, view circle) is its longest-reaching gun among
        /// members with ammo, so a squad of bows counted as melee. Count ammo-free Arsenal guns as loaded.
        /// </summary>
        [HarmonyPatch(typeof(Gameplay.Units.Player.GroupWeaponsHandler), "GetBestGroupWeapon")]
        [HarmonyPostfix]
        private static void BestGroupWeapon(Gameplay.Units.Group ____group, ref Weapon __result)
        {
            if (____group?.Characters == null || __result == null)
            {
                return;
            }
            foreach (Gameplay.Units.Characters.Character character in ____group.Characters)
            {
                if (character == null || character.IsDead())
                {
                    continue;
                }
                Weapon own = character.ItemsContainer?.WeaponHandler?.Weapon;
                if (!IsAmmoless(own))
                {
                    continue;
                }
                float reachModifier = character.GetSkillReachModificationValue();
                if (__result.IsMelee || own.Stats.GetReach(expedition: false, reachModifier) > __result.Stats.GetReach(expedition: false, reachModifier))
                {
                    __result = own;
                }
            }
        }

        // RefreshItems also paints a weapon with no ammo red, and runs after RefreshAmmunition: fix both.
        [HarmonyPatch(typeof(SoldierPanel), "RefreshItems", new Type[0])]
        [HarmonyPostfix]
        private static void RefreshItems(SoldierPanel __instance) => RefreshAmmunition(__instance);

        [HarmonyPatch(typeof(SoldierPanel), "RefreshAmmunition")]
        [HarmonyPostfix]
        private static void RefreshAmmunition(SoldierPanel __instance)
        {
            try
            {
                ResourcePanel slot = WeaponSlot(__instance);
                Weapon weapon = Items(__instance)?.WeaponHandler?.Weapon;
                if (slot != null && IsAmmoless(weapon))
                {
                    slot.SetImageMaterial(AmmoPresent(__instance));
                    slot.SetDepletionFill(1f);
                }
            }
            catch (Exception)
            {
                // cosmetic only
            }
        }
    }
}
