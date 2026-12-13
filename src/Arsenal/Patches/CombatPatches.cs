using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Arsenal.Sounds;
using Arsenal.Items;
using Audio;
using Controllers.Time;
using Gameplay.GameResources;
using Gameplay.Rebuilding;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Interfaces;
using Gameplay.Units.Views;
using Gameplay.Units.Virtual;
using Gameplay.Vehicles;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>
    /// Hybrid weapons (gun-halberd): for every attack the game asks which weapon to use given the
    /// target's position. Answer with the hidden melee profile when the target is within its reach
    /// or the gun is out of ammo, otherwise with the gun.
    /// </summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "SelectWeaponToUseByReach")]
    internal static class HybridWeaponPatch
    {
        private static readonly FieldInfo CharacterField = AccessTools.Field(typeof(CharacterFightHandler), "_character");

        private static void Postfix(CharacterFightHandler __instance, Vector3 __0, ref Weapon __result)
        {
            if (ItemRegistry.HybridMelee.Count == 0 || !(CharacterField.GetValue(__instance) is ICharacter character))
            {
                return;
            }
            ItemsContainer items = character.ItemsContainer;
            WeaponHandler handler = items?.WeaponHandler;
            if (handler == null || handler.UseVehicleModificationWeapon)
            {
                return;
            }
            if (character is Character onFoot && onFoot.VehicleModule != null && onFoot.VehicleModule.InVehicle)
            {
                return; // vehicles: the vehicle-use patch decides whether it can fight at all
            }
            Weapon carried = handler.Weapon;
            if (carried == null || !ItemRegistry.HybridMelee.TryGetValue(carried.ResourceType, out Weapon melee))
            {
                return;
            }

            Vector3 offset = character.Position - __0;
            offset.y = 0f;
            bool targetInBladeReach = offset.magnitude <= melee.Stats.GetReach(character is VirtualCharacter, 0f);
            // A magazine change (Reload.ReloadPausesAttacks) holds every attack back through the cooldown instead.
            bool bladeWhileReloading = !ItemRegistry.TryGetDef(carried.ResourceType, out WeaponDef carriedDef) || !carriedDef.ReloadPausesAttacks;
            bool gunReady = items.HasAmmo() && !(bladeWhileReloading && Reload.IsReloading(__instance));
            __result = targetInBladeReach || !gunReady ? melee : carried;
        }
    }

    /// <summary>
    /// Safety rule for everything that explodes (launchers, 20 mm, APHE rifles, 90 mm): never fired point blank.
    /// When the target is inside the weapon's safe distance, the soldier uses their melee weapon instead.
    /// </summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "SelectWeaponToUseByReach")]
    [HarmonyPriority(Priority.Low)] // after the hybrid weapons have had their say
    internal static class SafeDistancePatch
    {
        private static readonly FieldInfo CharacterField = AccessTools.Field(typeof(CharacterFightHandler), "_character");

        private static void Postfix(CharacterFightHandler __instance, Vector3 __0, ref Weapon __result)
        {
            if (__result == null || __result.IsMelee || !ItemRegistry.HasWeapons
                || !ItemRegistry.TryGetDef(__result.ResourceType, out WeaponDef def))
            {
                return;
            }
            float safe = def.SafeDistanceValue;
            if (safe <= 0f || !(CharacterField.GetValue(__instance) is ICharacter character))
            {
                return;
            }
            Vector3 offset = character.Position - __0;
            offset.y = 0f;
            Weapon melee = character.ItemsContainer?.WeaponHandler?.DefaultWeapon;
            if (offset.sqrMagnitude < safe * safe && melee != null)
            {
                __result = melee;
            }
        }
    }

    /// <summary>
    /// Weapons marked not usable in vehicles (gun-halberd, minigun) can't fight from inside one, the same
    /// way vanilla melee weapons and the mortar can't: the soldier has to dismount. A vehicle's mounted
    /// gun still works.
    /// </summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "CanFightFromVehicle")]
    internal static class VehicleUsePatch
    {
        private static void Postfix(Character __0, ref bool __result)
        {
            if (!__result || __0 == null)
            {
                return;
            }
            WeaponHandler handler = __0.ItemsContainer?.WeaponHandler;
            if (handler == null || handler.UseVehicleModificationWeapon)
            {
                return;
            }
            Weapon carried = handler.Weapon;
            if (carried != null && ItemRegistry.TryGetDef(carried.ResourceType, out WeaponDef def) && !def.IsUsableInVehicle)
            {
                __result = false;
            }
        }
    }

    /// <summary>
    /// Spin-up (minigun): the first attack after the barrels have stopped is held back while they spin up,
    /// and the spin-up sound plays meanwhile. Attacks within the spin-down time of the last one fire at once.
    /// Aim time (90 mm): every shot is held back the same way, giving the player time to cancel it.
    /// </summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "OnAttackedEnemy")]
    internal static class SpinUpPatch
    {
        private sealed class State
        {
            public float ReadyAt;
            public float SpinningUntil = float.MinValue;
        }

        private const float AimGrace = 1f; // game seconds after the aim in which the shot goes off

        private static readonly ConditionalWeakTable<CharacterFightHandler, State> States = new ConditionalWeakTable<CharacterFightHandler, State>();
        private static readonly FieldInfo CharacterField = AccessTools.Field(typeof(CharacterFightHandler), "_character");
        private static readonly FieldInfo NextAttackField = AccessTools.Field(typeof(CharacterFightHandler), "_nextAttackTime");
        private static readonly MethodInfo SelectWeapon = AccessTools.Method(typeof(CharacterFightHandler), "SelectWeaponToUseByReach");

        private static bool Prefix(CharacterFightHandler __instance, IAttackable __0)
        {
            if (__0 == null || !(CharacterField.GetValue(__instance) is ICharacter character))
            {
                return true;
            }
            WeaponHandler handler = character.ItemsContainer?.WeaponHandler;
            Weapon carried = handler?.Weapon;
            if (carried == null || handler.UseVehicleModificationWeapon
                || !ItemRegistry.TryGetDef(carried.ResourceType, out WeaponDef def)
                || def.WindUp <= 0f
                || !character.ItemsContainer.HasAmmo())
            {
                return true;
            }
            if (!ReferenceEquals(SelectWeapon.Invoke(__instance, new object[] { __0.Position, null }), carried))
            {
                return true; // swinging the sidearm/fists at something close: no spin-up
            }

            State state = States.GetOrCreateValue(__instance);
            float now = TimeController.GameplayTime;
            if (now < state.ReadyAt)
            {
                return false; // still spinning up
            }
            // Aiming: a short window to take the aimed shot; heavy weapons reload for far longer than that, so every shot is aimed.
            float spinDown = def.CfgSpinUp != null ? Mathf.Max(0f, def.CfgSpinDown?.Value ?? 1.5f) : AimGrace;
            if (now <= state.SpinningUntil)
            {
                state.SpinningUntil = now + spinDown;
                return true;
            }

            float spinUp = def.WindUp;
            state.ReadyAt = now + spinUp;
            state.SpinningUntil = now + spinUp + spinDown;
            NextAttackField.SetValue(__instance, now + spinUp);
            if (def.CfgSpinUp != null && character is Character onFoot && onFoot.Group != null)
            {
                CustomSounds.StartSpinUp(onFoot.Group.AudioChatter, carried.ResourceType, spinUp);
            }
            return false;
        }
    }

    /// <summary>
    /// A rotary gun that runs out of ammo mid-burst: its barrels whir down (the spin-down sound) instead of the
    /// firing sound just stopping.
    /// </summary>
    [HarmonyPatch(typeof(CharacterFightHandler), "TryRemoveAmmo")]
    internal static class RanDryPatch
    {
        private static readonly FieldInfo CharacterField = AccessTools.Field(typeof(CharacterFightHandler), "_character");

        private static void Prefix(CharacterFightHandler __instance, out bool __state)
        {
            __state = ItemRegistry.HasWeapons && CharacterField.GetValue(__instance) is Character character
                      && character.ItemsContainer != null && character.ItemsContainer.HasAmmo();
        }

        private static void Postfix(CharacterFightHandler __instance, Weapon __0, bool __state)
        {
            if (!__state || __0 == null || !(CharacterField.GetValue(__instance) is Character character) || character.ItemsContainer.HasAmmo())
            {
                return; // only the shot that used the last round
            }
            if (ItemRegistry.TryGetDef(__0.ResourceType, out WeaponDef def) && def.CfgSpinOutFiles != null && character.Group != null)
            {
                CustomSounds.RanDry(character.Group.AudioChatter, __0.ResourceType);
            }
        }
    }

    /// <summary>
    /// The game hard-codes the heavy machine gun's triple tracer and muzzle position to its own item id.
    /// Give them to Arsenal weapons that use its flash (tracers) or its firing animation (muzzle position).
    /// </summary>
    [HarmonyPatch]
    internal static class HeavyGunFeedbackPatch
    {
        private static readonly FieldInfo CharacterField = AccessTools.Field(typeof(CharacterAttackFeedback), "_character");
        private static readonly FieldInfo FirePointField = AccessTools.Field(typeof(CharacterAttackFeedback), "fireEffectPoint");
        private static readonly FieldInfo TracerField = AccessTools.Field(typeof(CharacterAttackFeedback), "_bulletTracerController");
        private static readonly FieldInfo HcalPosField = AccessTools.Field(typeof(CharacterAttackFeedback), "hcalPosGunFireEff");
        private static readonly MethodInfo SetFirePos = AccessTools.Method(typeof(CharacterAttackFeedback), "TrySetGunFireEffectPos");

        [HarmonyPatch(typeof(CharacterAttackFeedback), "PlayBulletTrace")]
        [HarmonyPrefix]
        private static bool TripleTrace(CharacterAttackFeedback __instance, IAttackable __0, Weapon __2)
        {
            if (__2 == null || __2.IsMelee || !ItemRegistry.FlashLike.TryGetValue(__2.ResourceType, out ResourceID like) || like != ResourceID.eq_hcal)
            {
                return true;
            }
            if (!(CharacterField.GetValue(__instance) is Character character) || !character.ItemsContainer.HasAmmo()
                || !(TracerField.GetValue(__instance) is Controllers.BulletTracerController tracer))
            {
                return true;
            }
            var firePoint = FirePointField.GetValue(__instance) as Transform;
            Vector3 start = firePoint != null ? firePoint.position : character.Group.Position;
            if (character.IsInsideBuilding())
            {
                start = character.ShotRaycaster.CachedTransform.position;
            }
            tracer.ShowTripleTrace(start, __0, isDefaultWeapon: false);
            return false;
        }

        [HarmonyPatch(typeof(CharacterAttackFeedback), "PlayGunfireAnimation")]
        [HarmonyPostfix]
        private static void MuzzlePosition(CharacterAttackFeedback __instance, Weapon __0)
        {
            if (__0 == null || __0.IsMelee || !ItemRegistry.LooksLike.TryGetValue(__0.ResourceType, out ResourceID like) || like != ResourceID.eq_hcal)
            {
                return;
            }
            SetFirePos.Invoke(__instance, new object[] { HcalPosField.GetValue(__instance) });
        }
    }

    /// <summary>
    /// Limited rounds: count gun shots per soldier; after the last round the gun is unusable for the reload time.
    /// A hybrid's blade fights on meanwhile (the hybrid patch hands it out); a magazine change
    /// (<see cref="WeaponDef.ReloadPausesAttacks"/>) holds every attack back until the reload is done.
    /// </summary>
    internal static class Reload
    {
        private sealed class State
        {
            public int Fired;
            public float ReadyAt;
        }

        private static readonly ConditionalWeakTable<CharacterFightHandler, State> States =
            new ConditionalWeakTable<CharacterFightHandler, State>();

        private static readonly AccessTools.FieldRef<CharacterFightHandler, float> NextAttackTime =
            AccessTools.FieldRefAccess<CharacterFightHandler, float>("_nextAttackTime");

        /// <summary>After the cooldown is set: a magazine change pushes the next attack back to the end of the reload.</summary>
        public static void AfterCooldown(CharacterFightHandler fighter, Weapon weapon)
        {
            if (weapon == null || !ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef def) || !def.ReloadPausesAttacks
                || !States.TryGetValue(fighter, out State state) || TimeController.GameplayTime >= state.ReadyAt)
            {
                return;
            }
            if (NextAttackTime(fighter) < state.ReadyAt)
            {
                NextAttackTime(fighter) = state.ReadyAt;
            }
        }

        public static bool IsReloading(CharacterFightHandler fighter) =>
            States.TryGetValue(fighter, out State state) && TimeController.GameplayTime < state.ReadyAt;

        public static void OnAttack(CharacterFightHandler fighter, Weapon weapon)
        {
            if (weapon == null || !ItemRegistry.TryGetDef(weapon.ResourceType, out WeaponDef def) || def.CfgRoundsPerReload == null)
            {
                return; // not one of our reloading guns (the hybrid's blade keeps the polearm's id, so it never counts)
            }
            int rounds = def.CfgRoundsPerReload.Value;
            if (rounds <= 0)
            {
                return;
            }
            State state = States.GetOrCreateValue(fighter);
            state.Fired += def.RoundsEachAttack; // an automatic burst empties several rounds at once
            if (state.Fired >= rounds)
            {
                state.Fired = 0;
                state.ReadyAt = TimeController.GameplayTime + Mathf.Max(0f, def.CfgReloadTime.Value);
            }
        }
    }

    [HarmonyPatch(typeof(CharacterFightHandler), "ResetAttackCooldown")]
    internal static class ReloadCountPatch
    {
        private static void Prefix(CharacterFightHandler __instance, Weapon __0) => Reload.OnAttack(__instance, __0);

        private static void Postfix(CharacterFightHandler __instance, Weapon __0) => Reload.AfterCooldown(__instance, __0);
    }

    /// <summary>
    /// Silenced weapons: every hit tells the target "you were attacked by X". A silent notice skips
    /// revealing the shooter, adding them to the target group's enemies, and turning neutral
    /// groups hostile. Make hits from silenced weapons silent.
    /// </summary>
    [HarmonyPatch]
    internal static class SilencerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            System.Type[] args = { typeof(ICharacter), typeof(bool) };
            yield return AccessTools.Method(typeof(Character), nameof(Character.OnAttackedByEnemy), args);
            yield return AccessTools.Method(typeof(VirtualCharacter), nameof(VirtualCharacter.OnAttackedByEnemy), args);
            yield return AccessTools.Method(typeof(Structure), nameof(Structure.OnAttackedByEnemy), args);
            yield return AccessTools.Method(typeof(Vehicle), nameof(Vehicle.OnAttackedByEnemy), args);
        }

        private static void Prefix(ICharacter __0, ref bool __1)
        {
            if (!__1 && __0 != null && ItemRegistry.IsSilenced(__0.Weapon))
            {
                __1 = true;
            }
        }
    }

    /// <summary>
    /// Weapon sounds are FMOD events named after the item id. Play the weapon's custom sound files
    /// if it has any, otherwise borrow a vanilla weapon's sounds.
    /// </summary>
    [HarmonyPatch]
    internal static class WeaponSoundPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(GroupAudioChatter), nameof(GroupAudioChatter.PlayShootingRangeClip), new[] { typeof(ResourceID) });
            yield return AccessTools.Method(typeof(GroupAudioChatter), nameof(GroupAudioChatter.PlayShotFiredClip), new[] { typeof(ResourceID), typeof(bool) });
        }

        private static bool Prefix(GroupAudioChatter __instance, ref ResourceID __0, MethodBase __originalMethod, object[] __args)
        {
            if (__originalMethod.Name == nameof(GroupAudioChatter.PlayShotFiredClip))
            {
                ResourceID fired = __0;
                GroupAudioChatter chatter = __instance;
                bool attenuated = __args.Length > 1 && __args[1] is bool b && b; // a tower's guards
                ShotEchoes.Queue(fired, chatter, () => chatter.PlayShotFiredClip(fired, attenuated)); // the rest of a burst
            }
            if (CustomSounds.TryPlay(__0, __instance))
            {
                return false;
            }
            if (ItemRegistry.SoundLike.TryGetValue(__0, out ResourceID vanilla))
            {
                __0 = vanilla;
                if (CustomSounds.TryPlay(vanilla, __instance)) // a custom sound set for the borrowed vanilla weapon
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>Muzzle flash: none for suppressed weapons, otherwise the look-alike's flash.</summary>
    [HarmonyPatch(typeof(GunFireEffect), nameof(GunFireEffect.StartAnimation), typeof(ResourceID))]
    internal static class MuzzleFlashPatch
    {
        private static bool Prefix(GunFireEffect __instance, ref ResourceID __0)
        {
            ResourceID fired = __0;
            GunFireEffect effect = __instance;
            ShotEchoes.Queue(fired, effect, () => effect.StartAnimation(fired)); // the rest of a burst
            if (ItemRegistry.NoMuzzleFlash.Contains(__0))
            {
                return false;
            }
            if (ItemRegistry.FlashLike.TryGetValue(__0, out ResourceID vanilla))
            {
                __0 = vanilla;
            }
            return true;
        }
    }
}

namespace Arsenal.Patches
{
    /// <summary>Armour-piercing weapons: the target's armour never stops the hit.</summary>
    [HarmonyLib.HarmonyPatch(typeof(Gameplay.Units.Characters.Character), nameof(Gameplay.Units.Characters.Character.CanProtectFrom))]
    internal static class ArmourPiercingPatch
    {
        private static void Postfix(Gameplay.Units.Equipment.Weapon __0, ref bool __result)
        {
            if (__result && __0 != null && Items.ItemRegistry.TryGetDef(__0.ResourceType, out Items.WeaponDef def) && def.IsArmourPiercing)
            {
                __result = false;
            }
        }
    }

    /// <summary>Anti-materiel weapons: extra damage against structures.</summary>
    [HarmonyLib.HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "GetDamage")]
    internal static class StructureDamagePatch
    {
        private static void Postfix(Gameplay.Units.Equipment.Weapon __0, Gameplay.Units.Interfaces.IAttackable __1, ref float __result)
        {
            if (__1 is Gameplay.Rebuilding.Structure && __0 != null
                && Items.ItemRegistry.TryGetDef(__0.ResourceType, out Items.WeaponDef def))
            {
                __result *= def.StructureDamageMultiplier;
            }
        }
    }
}

namespace Arsenal.Patches
{
    /// <summary>Bipods: extra damage once the gunner has held its position long enough to set up.</summary>
    [HarmonyLib.HarmonyPatch(typeof(Gameplay.Units.Characters.CharacterFightHandler), "GetDamage")]
    internal static class SetUpDamagePatch
    {
        private static void Postfix(Gameplay.Units.Characters.CharacterFightHandler __instance, Gameplay.Units.Equipment.Weapon __0, ref float __result)
        {
            if (__0 == null || __0.IsMelee || !Items.ItemRegistry.TryGetDef(__0.ResourceType, out Items.WeaponDef def)
                || def.CfgSetUpDamage == null || def.CfgSetUpDamage.Value <= 0f)
            {
                return;
            }
            if (Kit.OperatorKit.Fighter(__instance) is Gameplay.Units.Characters.Character gunner
                && Kit.ArmourPerks.HeldStill(gunner, def.CfgSetUpTime?.Value ?? 0f))
            {
                __result *= 1f + def.CfgSetUpDamage.Value;
            }
        }
    }

    /// <summary>Tactical grip laser: extra hit chance at night.</summary>
    [HarmonyLib.HarmonyPatch(typeof(Gameplay.Units.Combat.CombatStats), nameof(Gameplay.Units.Combat.CombatStats.GetChanceToHit))]
    internal static class NightHitChancePatch
    {
        private static void Postfix(Gameplay.Units.Combat.CombatStats __instance, ref float __result)
        {
            if (__result < 1f && Items.ItemRegistry.TryGetDef(__instance, out Items.WeaponDef def))
            {
                float bonus = def.NightHitChance;
                if (bonus > 0f && Kit.OperatorKit.IsNight)
                {
                    __result = UnityEngine.Mathf.Clamp01(__result + bonus);
                }
            }
        }
    }
}
