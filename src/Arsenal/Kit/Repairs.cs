using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Arsenal.Items;
using BepInEx.Configuration;
using Controllers.Time;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Player;
using HarmonyLib;
using Data.Resorces;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// Armour upkeep.
    ///  - Repair kits: each restores a set amount of durability to worn armour. A squad uses the kits in its hold (or its
    ///    vehicle's trunk) once it's out of a fight; soldiers also use kits at a stockroom when they refill there.
    ///  - No merging Arsenal armour: the game tops a worn set up by eating part of a spare set of the same armour dragged
    ///    onto the soldier. For Arsenal's (expensive) armour the soldier swaps sets instead, and the worn one comes back.
    ///  - Strip recipes: every gun built from another gun plus kits can be taken apart again at the arms factory.
    /// </summary>
    internal static class Repairs
    {
        public static ConfigEntry<float> CfgHpPerKit;
        public static ConfigEntry<bool> CfgFieldRepair, CfgNoMerging, CfgStripRecipes;
        public static ConfigEntry<float> CfgStripTime;

        private static ResourceID _kit = ResourceID.None;

        public static void Bind(ConfigFile config)
        {
            CfgHpPerKit = config.Bind("Repair", "DurabilityPerKit", 100f,
                new ConfigDescription("Durability one Armour Repair Kit restores (protectors have 100, Heavy Gunner armour 220, " +
                                      "the EOD Exoskeleton 280). Part of a kit is used when less is missing.",
                    new AcceptableValueRange<float>(10f, 1000f)));
            CfgFieldRepair = config.Bind("Repair", "FieldRepair", true,
                "Squads use the repair kits they carry (or their vehicle carries) once they're out of a fight. Off: kits are only used at a stockroom.");
            CfgNoMerging = config.Bind("Repair", "NoMergingArsenalArmour", true,
                "Dragging a spare set of the same Arsenal armour onto a soldier swaps the sets instead of using up the spare to top up the worn one.");
            CfgStripRecipes = config.Bind("Recipes", "StripRecipes", true,
                "Add an arms factory recipe for each gun built from another gun plus kits, that takes it apart again: the gun and its kits back. Applies after a restart.");
            CfgStripTime = config.Bind("Recipes", "StripTime", 0.5f,
                new ConfigDescription("Time to strip a gun, as a share of the time to build it. Only used with KitTimes off (KitRemoveHoursPerKit otherwise). Applies after a restart.",
                    new AcceptableValueRange<float>(0.05f, 2f)));
        }

        private static ResourceID Kit
        {
            get
            {
                if (_kit == ResourceID.None && System.Enum.TryParse(ArsenalIds.RepairKit, out ResourceID id))
                {
                    _kit = id;
                }
                return _kit;
            }
        }

        // ------------------------------------------------------------ repair kits

        /// <summary>Mends the character's worn armour with kits from the container. True if any kit was used.</summary>
        public static bool TryRepair(Character character, ResourcesContainer source)
        {
            GearHandler gear = character?.ItemsContainer?.GearHandler;
            if (gear == null || source == null || Kit == ResourceID.None || gear.Gear == null || gear.IsCurrentGearDefault)
            {
                return false;
            }
            float missing = gear.MaxGearHp - gear.CurrentGearHp;
            float perKit = Mathf.Max(1f, CfgHpPerKit.Value);
            if (missing < 1f)
            {
                return false;
            }
            float available = source.GetResourceQuantity(Kit);
            float kits = Mathf.Min(available, missing / perKit);
            if (kits <= 0.001f || !source.TryRemoveResource(Kit, kits))
            {
                return false;
            }
            gear.IncreaseGearHp(kits * perKit);
            return true;
        }

        private static readonly ConditionalWeakTable<Character, StrongBox<float>> NextCheck = new ConditionalWeakTable<Character, StrongBox<float>>();

        /// <summary>Every couple of seconds out of a fight: mend worn armour with the kits the squad carries.</summary>
        public static void FieldRepair(Character character)
        {
            if (!CfgFieldRepair.Value || character == null || character.IsDead())
            {
                return;
            }
            StrongBox<float> next = NextCheck.GetOrCreateValue(character);
            float now = TimeController.GameplayTime;
            if (now < next.Value)
            {
                return;
            }
            next.Value = now + 2f;
            Group group = character.Group;
            GearHandler gear = character.ItemsContainer?.GearHandler;
            if (group == null || gear == null || gear.IsCurrentGearDefault || gear.CurrentGearHp >= gear.MaxGearHp - 1f
                || ArmourPerks.InCombat(group))
            {
                return;
            }
            ResourcesContainer hold = group.VehicleHandler != null && group.VehicleHandler.HaveVehicle()
                ? group.VehicleHandler.Vehicle.Trunk
                : group.ResourcesContainer;
            TryRepair(character, hold);
        }

        // ------------------------------------------------------------ no merging Arsenal armour

        /// <summary>
        /// Before the game hands dragged items to a soldier: a spare set of the Arsenal armour they already wear replaces
        /// the worn one (which goes back) instead of topping it up.
        /// </summary>
        public static void BeforeDrag(ItemsContainer items, Dictionary<ResourceID, float> added, Dictionary<ResourceID, float> toResolve)
        {
            if (!CfgNoMerging.Value || items?.GearHandler?.Gear == null || added == null || toResolve == null)
            {
                return;
            }
            GearHandler gear = items.GearHandler;
            ResourceID worn = gear.Gear.ResourceType;
            if (gear.IsCurrentGearDefault || !added.TryGetValue(worn, out float spare) || !ItemRegistry.TryGetGear(worn, out GearDef _))
            {
                return;
            }
            toResolve.TryGetValue(worn, out float already);
            toResolve[worn] = already + gear.CurrentGearQuantity; // the worn set goes back
            gear.AssignGear(worn, spare, dropPreviousGear: false);
            added.Remove(worn);
        }

        // ------------------------------------------------------------ strip recipes

        /// <summary>
        /// True if a gun is built from another gun plus Arsenal kits only (no raw materials), so stripping it gives back
        /// exactly what went into it.
        /// </summary>
        public static bool CanStrip(ItemDef def, IEnumerable<ResourceID> parts)
        {
            if (CfgStripRecipes == null || !CfgStripRecipes.Value || !(def is WeaponDef) || parts == null)
            {
                return false;
            }
            bool gun = false;
            foreach (ResourceID part in parts)
            {
                bool kit = Definitions.Materials.Exists(m => m.IdName == part.ToString() && m.Key != "Electronics"); // electronics are a raw material
                bool weapon = Definitions.Weapons.Exists(w => w.IdName == part.ToString())
                              || (ResourcesDataContainer.Instance != null && ResourcesDataContainer.Instance.IsWeapon(part));
                if (!kit && !weapon)
                {
                    return false; // raw materials go into it: nothing to strip
                }
                gun |= weapon;
            }
            return gun;
        }
    }
}
