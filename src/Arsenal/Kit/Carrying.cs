using System;
using Arsenal.Items;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using Gameplay.Units.Player;
using Gameplay.Units.Virtual;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// What armour lets a soldier carry.
    ///  - Ammo: the game gives each soldier as much ammo as their gun's magazine holds. Pouches and ammo packs
    ///    (AmmoCapacityBonus) raise that for the wearer.
    ///  - The squad's hold: the game gives a squad one crate slot per member, for loot from a scavenging run and spare
    ///    crates. Load-carrying frames (SquadCarrySlots) add slots for each wearer.
    /// Both are worked out again whenever a soldier changes armour.
    /// </summary>
    internal static class Carrying
    {
        // ------------------------------------------------------------ ammo

        private static readonly AccessTools.FieldRef<AmmunitionHandler, Character> AmmoOwner =
            AccessTools.FieldRefAccess<AmmunitionHandler, Character>("_character");
        private static readonly AccessTools.FieldRef<AmmunitionHandler, Weapon> AmmoWeapon =
            AccessTools.FieldRefAccess<AmmunitionHandler, Weapon>("_currentWeapon");
        private static readonly Action<AmmunitionHandler> UpdateMagazine =
            AccessTools.MethodDelegate<Action<AmmunitionHandler>>(AccessTools.Method(typeof(AmmunitionHandler), "UpdateMagazine"));

        /// <summary>How much ammo the character carries, as a multiple of their gun's magazine.</summary>
        public static float AmmoMultiplier(ICharacter character) =>
            ItemRegistry.HasGear && ArmourPerks.TryGetArmour(character, out GearDef def) ? 1f + Mathf.Max(0f, def.Perk(def.CfgAmmoCapacity)) : 1f;

        public static float AmmoMultiplier(AmmunitionHandler ammo) => AmmoMultiplier(AmmoOwner(ammo));

        public static Weapon CurrentWeapon(AmmunitionHandler ammo) => AmmoWeapon(ammo);

        // ------------------------------------------------------------ the squad's hold

        private static readonly Action<Group> DropResource =
            AccessTools.MethodDelegate<Action<Group>>(AccessTools.Method(typeof(Group), "DropResource"));
        private static readonly Action<Group, bool> UpdateHold =
            AccessTools.MethodDelegate<Action<Group, bool>>(AccessTools.Method(typeof(Group), "UpdateResourceContainerCapacity"));

        /// <summary>Extra crate slots the squad's armour adds.</summary>
        public static int ExtraSlots(Group group)
        {
            if (!ItemRegistry.HasGear || group == null)
            {
                return 0;
            }
            int extra = 0;
            foreach (Character member in group.Characters)
            {
                if (ArmourPerks.TryGetArmour(member, out GearDef def) && def.CfgSquadCarry != null)
                {
                    extra += Mathf.Max(0, def.CfgSquadCarry.Value);
                }
            }
            return extra;
        }

        /// <summary>
        /// The game's own resize of the squad's hold, to members + the armour's extra slots. Crates that no longer fit are
        /// dropped (or removed), locked spare crates first given up, as the game does.
        /// </summary>
        public static void ResizeHold(Group group, bool dropResources, int capacity)
        {
            ResourcesContainer hold = group.ResourcesContainer;
            int held = hold.GetCratesCount() + hold.GetLockedCratesCount();
            if (hold.LockedResources.Count > 0 && held > capacity)
            {
                for (int i = 0; i < held - capacity; i++)
                {
                    hold.UnlockLastLockedCrate();
                }
            }
            while (hold.GetCratesCount() + hold.GetLockedCratesCount() > capacity && hold.GetCratesCount() > 0)
            {
                int before = hold.GetCratesCount();
                if (dropResources && DropResource != null)
                {
                    DropResource(group);
                }
                else
                {
                    hold.RemoveCrate(out ResourceCrate _);
                }
                if (hold.GetCratesCount() >= before)
                {
                    break; // nothing came out: don't loop forever
                }
            }
            if (!hold.SetCapacity(capacity))
            {
                Plugin.Log.LogWarning("Squad hold: couldn't shrink, more crates than slots.");
            }
            hold.InvokeResourcesUpdated();
        }

        /// <summary>A soldier changed armour: their ammo and their squad's hold follow.</summary>
        public static void OnArmourChanged(Character character)
        {
            AmmunitionHandler ammo = character.ItemsContainer?.AmmunitionHandler;
            Weapon weapon = ammo != null ? AmmoWeapon(ammo) : null;
            if (weapon != null && ammo.Ammunition != null && weapon.UsesAmmunition())
            {
                float wanted = weapon.magazineCapacity / ammo.Ammunition.ResourceID.GetTrueQuantity(1f) * AmmoMultiplier(character);
                if (!Mathf.Approximately(ammo.Ammunition.MaxQuantity, wanted))
                {
                    UpdateMagazine?.Invoke(ammo); // drops what no longer fits, then sets the new maximum
                }
            }
            Group group = character.Group;
            if (group != null && UpdateHold != null && group.ResourcesContainer.Capacity != group.Characters.Count + ExtraSlots(group))
            {
                UpdateHold(group, true);
            }
        }

        /// <summary>A squad is being loaded from a save: size its hold for its armour before its crates go back in.</summary>
        public static void BeforeLoadingHold(Group group)
        {
            if (group != null && UpdateHold != null && ExtraSlots(group) > 0)
            {
                UpdateHold(group, false);
            }
        }
    }
}
