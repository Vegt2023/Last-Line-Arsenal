using System.Collections.Generic;
using System.Linq;
using Arsenal.Items;
using BepInEx.Configuration;
using Data.Resorces;
using Gameplay.Buildings;
using Gameplay.GameResources;
using Gameplay.ObjectOnMap.POI;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Equipment;
using UI.MapIcons;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// Arsenal items out in the world, not only from the workshop:
    ///  - Buildings: gun stores and houses can hold one Arsenal gun or weapon kit, drawn when the building is first
    ///    scavenged. Armour is never found: it stays behind its research.
    ///  - The RPG is a very rare find in houses and on raiders.
    ///  - Electronics (which the game lists but never hands out) turn up in buildings: a lot in electronics stores,
    ///    some in labs, workshops, warehouses and garages, a little in houses and other shops.
    ///  - Army soldiers can wear the Medic Vest, Sniper Smock or Heavy Gunner armour and carry the LAW, 20 mm rifle or
    ///    90 mm recoilless. Like any NPC, they may drop what they carry when killed: that's the only way to get those
    ///    launchers outside the workshop.
    /// Only newly spawned NPCs and newly drawn building loot are touched; saves are never re-rolled.
    /// </summary>
    internal static class WorldLoot
    {
        public static ConfigEntry<bool> CfgEnabled;
        public static ConfigEntry<float> CfgGunStore, CfgHouse, CfgHouseRpg, CfgRaiderRpg;
        public static ConfigEntry<float> CfgArmyArmour, CfgArmyLaw, CfgArmy20mm, CfgArmy90mm;
        public static ConfigEntry<float> CfgElecStore, CfgElecTech, CfgElecOther, CfgElecHouse;

        public static void Bind(ConfigFile config)
        {
            CfgEnabled = config.Bind("Loot", "Enabled", true,
                "Arsenal guns and weapon kits can be found in buildings, and raiders and army soldiers can carry Arsenal gear.");
            CfgGunStore = config.Bind("Loot", "GunStoreChance", 0.3f,
                new ConfigDescription("Chance that a gun store (the map's gun icon) holds one Arsenal gun or weapon kit.", Range));
            CfgHouse = config.Bind("Loot", "HouseChance", 0.03f,
                new ConfigDescription("Chance that a building with no map icon (houses, flats) holds one Arsenal gun or weapon kit.", Range));
            CfgHouseRpg = config.Bind("Loot", "HouseRpgChance", 0.003f,
                new ConfigDescription("Chance that a building with no map icon holds an RPG.", Range));
            CfgRaiderRpg = config.Bind("Loot", "RaiderRpgChance", 0.005f,
                new ConfigDescription("Chance that a raider spawns with an RPG instead of their gun.", Range));
            CfgArmyArmour = config.Bind("Loot", "ArmyArmourChance", 0.3f,
                new ConfigDescription("Chance that an army soldier wears Arsenal armour: Medic Vest, Sniper Smock or Heavy Gunner, equally likely.", Range));
            CfgArmyLaw = config.Bind("Loot", "ArmyLawChance", 0.05f,
                new ConfigDescription("Chance that an army soldier carries a LAW instead of their gun.", Range));
            CfgArmy20mm = config.Bind("Loot", "Army20mmChance", 0.02f,
                new ConfigDescription("Chance that an army soldier carries a 20 mm rifle instead of their gun.", Range));
            CfgArmy90mm = config.Bind("Loot", "Army90mmChance", 0.01f,
                new ConfigDescription("Chance that an army soldier carries a 90 mm recoilless instead of their gun.", Range));
            CfgElecStore = config.Bind("Loot", "ElectronicsStoreChance", 0.8f,
                new ConfigDescription("Chance that an electronics, computer or phone store holds Electronics (1 to 3).", Range));
            CfgElecTech = config.Bind("Loot", "ElectronicsTechChance", 0.35f,
                new ConfigDescription("Chance that a lab, tool shop, warehouse or garage (research, tools, warehouse and parking " +
                                      "map icons) holds Electronics (1 or 2).", Range));
            CfgElecOther = config.Bind("Loot", "ElectronicsOtherChance", 0.1f,
                new ConfigDescription("Chance that any other building with a map icon holds 1 Electronics.", Range));
            CfgElecHouse = config.Bind("Loot", "ElectronicsHouseChance", 0.12f,
                new ConfigDescription("Chance that a building with no map icon (houses, flats) holds 1 Electronics.", Range));
        }

        private static AcceptableValueRange<float> Range => new AcceptableValueRange<float>(0f, 1f);

        // ------------------------------------------------------------ what can be found

        // Relative odds within the building pool. Weapons not listed here: the built guns (suppressed, CQB and
        // Marksman versions) get BuiltWeight. Armour and the repair kit are never found.
        private const float BuiltWeight = 1f;
        private static readonly Dictionary<string, float> Weights = new Dictionary<string, float>
        {
            // common: melee, small arms
            { "FireAxe", 4f }, { "Sledgehammer", 4f }, { "RiotBaton", 4f }, { "Pike", 4f },
            { "SnubRevolver", 4f }, { "Smg", 4f },
            // weapon kits
            { "Suppressor", 3f }, { "RedDot", 3f }, { "TacticalGrip", 3f }, { "Bayonet", 3f }, { "Scope", 3f }, { "Bipod", 3f },
            // uncommon
            { "MagnumRevolver", 2f }, { "BoltRifle", 2f }, { "OperatorRifle", 2f }, { "GunHalberd", 2f }, { "CompoundBow", 2f }, { "GrenadeLauncher", 2f },
            // rare
            { "BullpupRifle", 0.3f }, { "SuppressedBullpupRifle", 0.2f }, { "MarksmanBullpupRifle", 0.2f }, { "SuppressedMarksmanBullpupRifle", 0.1f },
            { "Usas12", 1f }, { "CqbUsas12", 0.15f },
            { "Minigun", 0.5f }, { "AntiMaterielRifle", 0.5f }, { "AntiMaterielCarbine", 0.5f }, { "RevolverGrenadeLauncher", 0.5f },
            // never in buildings: the RPG has its own roll, the rest only come from army soldiers
            { "Rpg", 0f }, { "Law", 0f }, { "Rifle20mm", 0f }, { "MarksmanRifle20mm", 0f }, { "RecoillessRifle90mm", 0f },
            { "RepairKit", 0f }, { "SentryGun", 0f }, { "GauSentry", 0f },
        };

        private static List<KeyValuePair<ResourceID, float>> _pool;
        private static float _poolTotal;

        private static void BuildPool()
        {
            _pool = new List<KeyValuePair<ResourceID, float>>();
            foreach (ItemDef def in ItemRegistry.ActiveItems)
            {
                if (def is GearDef)
                {
                    continue;
                }
                float weight = Weights.TryGetValue(def.Key, out float w) ? w : def is WeaponDef ? BuiltWeight : 0f;
                if (weight > 0f)
                {
                    _pool.Add(new KeyValuePair<ResourceID, float>(def.Id, weight));
                }
            }
            _poolTotal = _pool.Sum(p => p.Value);
            Plugin.Log.LogInfo($"World loot: {_pool.Count} Arsenal items can be found in buildings.");
        }

        private static ResourceID DrawFromPool()
        {
            if (_pool == null)
            {
                BuildPool();
            }
            float roll = Random.Range(0f, _poolTotal);
            foreach (KeyValuePair<ResourceID, float> entry in _pool)
            {
                roll -= entry.Value;
                if (roll < 0f)
                {
                    return entry.Key;
                }
            }
            return _pool.Count > 0 ? _pool[_pool.Count - 1].Key : ResourceID.None;
        }

        private static ResourceID IdOf(string key) =>
            Definitions.AllItems.FirstOrDefault(d => d.Key == key && d.Available)?.Id ?? ResourceID.None;

        // ------------------------------------------------------------ buildings

        /// <summary>The game drew what a building holds: maybe add an Arsenal item to it.</summary>
        public static void AddToBuilding(Building building, List<ResourceCrate> loot)
        {
            if (!CfgEnabled.Value || building == null || building.IsHq || loot == null)
            {
                return;
            }
            bool hasPoi = building.PoisIconsCount > 0 && building.GetFirstPoi != null && !building.GetFirstPoi.IsDefault;
            AddElectronics(building, loot, hasPoi);
            if (hasPoi)
            {
                if (IsGunStore(building) && Random.value < CfgGunStore.Value)
                {
                    Add(loot, DrawFromPool(), building);
                }
                return;
            }
            if (Random.value < CfgHouse.Value)
            {
                Add(loot, DrawFromPool(), building);
            }
            if (Random.value < CfgHouseRpg.Value)
            {
                Add(loot, IdOf("Rpg"), building);
            }
        }

        // Map icons for shops that sell electronics: matched against the icon group's name and its map tags.
        private static readonly string[] ElectronicsWords = { "electronic", "computer", "mobile_phone", "hifi", "appliance", "camera" };
        private const PoiArchetype TechPlaces = PoiArchetype.Research | PoiArchetype.Tools | PoiArchetype.Warehouse | PoiArchetype.Parking;

        private static void AddElectronics(Building building, List<ResourceCrate> loot, bool hasPoi)
        {
            ResourceID id = IdOf("Electronics");
            if (id == ResourceID.None)
            {
                return;
            }
            int amount = 0;
            if (!hasPoi)
            {
                amount = Random.value < CfgElecHouse.Value ? 1 : 0;
            }
            else if (HasIcon(building, IsElectronicsStore))
            {
                amount = Random.value < CfgElecStore.Value ? Random.Range(1, 4) : 0;
            }
            else if (HasIcon(building, g => (g.Archetype & TechPlaces) != 0))
            {
                amount = Random.value < CfgElecTech.Value ? Random.Range(1, 3) : 0;
            }
            else
            {
                amount = Random.value < CfgElecOther.Value ? 1 : 0;
            }
            for (int i = 0; i < amount; i++)
            {
                Add(loot, id, building);
            }
        }

        private static bool HasIcon(Building building, System.Func<ScriptableObjectScripts.Containers.GameplayPoiGroup, bool> test)
        {
            foreach (PoiMapIcon icon in building.PoiMapIcons)
            {
                if (icon?.GameplayGroup != null && test(icon.GameplayGroup))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsElectronicsStore(ScriptableObjectScripts.Containers.GameplayPoiGroup group)
        {
            if (Mentions(group.Name) || Mentions(group.BannerName))
            {
                return true;
            }
            if (group.Tags != null)
            {
                foreach (var tag in group.Tags)
                {
                    if (Mentions(tag.Value))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Mentions(string text) =>
            !string.IsNullOrEmpty(text) && ElectronicsWords.Any(w => text.IndexOf(w, System.StringComparison.OrdinalIgnoreCase) >= 0);

        private static bool IsGunStore(Building building)
        {
            foreach (PoiMapIcon icon in building.PoiMapIcons)
            {
                if (icon?.GameplayGroup != null && (icon.GameplayGroup.Archetype & PoiArchetype.Gun) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Add(List<ResourceCrate> loot, ResourceID id, Building building)
        {
            if (id == ResourceID.None)
            {
                return;
            }
            loot.Add(new ResourceCrate(id, 1f));
            if (Arsenal.Debug.TestSpawner.Debug)
            {
                Plugin.Log.LogInfo($"World loot: {id} in building {building.ID}.");
            }
        }

        // ------------------------------------------------------------ NPCs

        /// <summary>A new NPC group was just created: arm some raiders and army soldiers with Arsenal gear.</summary>
        public static void EquipNewMembers(Group group, Fraction fraction, int created)
        {
            if (!CfgEnabled.Value || group == null || created <= 0)
            {
                return;
            }
            bool army = fraction == Fraction.Army;
            bool raiders = fraction == Fraction.Bandits || fraction == Fraction.Bandits_ransom;
            if (!army && !raiders)
            {
                return;
            }
            IReadOnlyList<Character> members = group.Characters;
            for (int i = Mathf.Max(0, members.Count - created); i < members.Count; i++)
            {
                Character member = members[i];
                if (member == null || member.ItemsContainer == null)
                {
                    continue;
                }
                if (raiders)
                {
                    if (Random.value < CfgRaiderRpg.Value)
                    {
                        GiveWeapon(member, IdOf("Rpg"));
                    }
                    continue;
                }
                float roll = Random.value;
                if (roll < CfgArmyLaw.Value)
                {
                    GiveWeapon(member, IdOf("Law"));
                }
                else if (roll < CfgArmyLaw.Value + CfgArmy20mm.Value)
                {
                    GiveWeapon(member, IdOf("Rifle20mm"));
                }
                else if (roll < CfgArmyLaw.Value + CfgArmy20mm.Value + CfgArmy90mm.Value)
                {
                    GiveWeapon(member, IdOf("RecoillessRifle90mm"));
                }
                if (Random.value < CfgArmyArmour.Value)
                {
                    string[] armours = { "MedicVest", "SniperSmock", "HeavyGunnerArmor" };
                    GiveArmour(member, IdOf(armours[Random.Range(0, armours.Length)]));
                }
            }
        }

        private static void GiveWeapon(Character member, ResourceID id)
        {
            Weapon weapon = id != ResourceID.None ? ResourcesDataContainer.Instance.GetWeaponById(id) : null;
            if (weapon == null)
            {
                return;
            }
            member.ItemsContainer.WeaponHandler.AssignWeapon(weapon, dropPreviousWeapon: false);
            if (weapon.UsesAmmunition())
            {
                member.ItemsContainer.AmmunitionHandler.SetMaxAmmo();
            }
            if (Arsenal.Debug.TestSpawner.Debug)
            {
                Plugin.Log.LogInfo($"World loot: an NPC spawned with {id}.");
            }
        }

        private static void GiveArmour(Character member, ResourceID id)
        {
            if (id == ResourceID.None || ResourcesDataContainer.Instance.GetGearById(id) == null)
            {
                return;
            }
            member.ItemsContainer.GearHandler.AssignGear(id, 1f, dropPreviousGear: false);
            if (Arsenal.Debug.TestSpawner.Debug)
            {
                Plugin.Log.LogInfo($"World loot: an NPC spawned wearing {id}.");
            }
        }
    }
}
