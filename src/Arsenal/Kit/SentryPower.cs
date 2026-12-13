using System.Collections.Generic;
using Arsenal.Items;
using BepInEx.Configuration;
using Data.Building;
using Gameplay.GameResources;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Towers;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// Sentries run on the colony's electricity, like the game's searchlight tower. A tower or gate with a sentry selected
    /// joins the power grid of a pole in range (the game draws the cable), and each installed sentry adds to its demand.
    /// The grid shares out what it has, so short of power every consumer gets the same share: the sentries then fire that
    /// much slower. With no power at all (no pole in range, or nothing generating) they don't fire, and the guards hold
    /// fire too, as with any sentry tower.
    /// Draw is set in searchlights: one = what the game's searchlight tower draws when staffed.
    /// </summary>
    internal static class SentryPower
    {
        public static ConfigEntry<bool> CfgEnabled;
        private static readonly Dictionary<WeaponDef, ConfigEntry<float>> Draw = new Dictionary<WeaponDef, ConfigEntry<float>>();

        /// <summary>Below this share of its power a sentry is off.</summary>
        private const float MinShare = 0.05f;

        /// <summary>Seconds between tries to join a grid while not on one (a pole may be built meanwhile).</summary>
        private const float GridRetrySeconds = 5f;

        private static readonly AccessTools.FieldRef<Structure, Zenject.SignalBus> Signals =
            AccessTools.FieldRefAccess<Structure, Zenject.SignalBus>("SignalBus");

        private static float _searchlight = -1f;

        public static void Bind(ConfigFile config, WeaponDef def)
        {
            CfgEnabled ??= config.Bind("Weapon.SentryGun", "NeedsElectricity", true,
                "Sentries (Sentry Gun, GAU-8) run on electricity: their tower or gate must be in reach of an electric pole of a " +
                "powered grid. Short of power they fire slower; with none they don't fire. Off = they need no power.");
            Draw[def] = config.Bind(def.Section, "PowerDraw", def.PowerDraw,
                new ConfigDescription("Electricity each installed sentry draws, in searchlights (1 = the game's searchlight tower).",
                    new AcceptableValueRange<float>(0f, 20f)));
        }

        public static bool Active => CfgEnabled != null && CfgEnabled.Value;

        /// <summary>A tower or gate set to a sentry: it may join a power grid.</summary>
        public static bool IsConsumer(Structure structure) =>
            Active && structure is IDefensible defensible && Sentries.IsSentryTower(defensible.DefenceModule);

        /// <summary>What the structure's installed sentries draw (game units).</summary>
        public static float Demand(Structure structure)
        {
            if (!Active || !(structure is IDefensible defensible) || !Sentries.IsSentryTower(defensible.DefenceModule))
            {
                return 0f;
            }
            ResourceID id = defensible.DefenceModule.SelectedWeapon.ResourceType;
            if (!ItemRegistry.TryGetDef(id, out WeaponDef def) || !Draw.TryGetValue(def, out ConfigEntry<float> draw))
            {
                return 0f;
            }
            int sentries = structure.ResourcesContainer.GetCratesCount(id);
            return sentries * draw.Value * Searchlight();
        }

        /// <summary>
        /// The share of its power the structure gets (0-1), 1 when sentries need none. Also keeps the grid up to date:
        /// asks to join one while off-grid, and reports a change of demand (a sentry installed or removed).
        /// </summary>
        public static float Share(Sentries.TowerState state, Structure structure)
        {
            if (!Active)
            {
                return 1f;
            }
            Zenject.SignalBus signals = Signals(structure);
            float demand = Demand(structure);
            if (!Mathf.Approximately(demand, state.PowerDemand))
            {
                state.PowerDemand = demand;
                signals?.TryFire(new PowerConsumptionChangedSignal(structure));
            }
            if (demand <= 0f)
            {
                return 1f;
            }
            if (!structure.AssignedToPowerGrid)
            {
                if (Time.unscaledTime >= state.NextGridTry)
                {
                    state.NextGridTry = Time.unscaledTime + GridRetrySeconds;
                    signals?.TryFire(new ElectricConsumerPlacingDoneSignal(structure));
                }
                return 0f;
            }
            float total = structure.GetElectricDemandConsumption();
            float share = total > 0f ? Mathf.Clamp01(structure.CurrentElectricConsumption / total) : 0f;
            return share < MinShare ? 0f : share;
        }

        /// <summary>The searchlight tower's draw when staffed, the unit of PowerDraw (1 if it can't be found).</summary>
        private static float Searchlight()
        {
            if (_searchlight > 0f)
            {
                return _searchlight;
            }
            List<PlaceableObjectDraft> all = BuildingsDatas.Instance != null
                ? Reflect.Get<List<PlaceableObjectDraft>>(BuildingsDatas.Instance, "allBuildingsDatas") : null;
            if (all == null)
            {
                return 1f;
            }
            foreach (PlaceableObjectDraft draft in all)
            {
                if (draft != null && draft.HasSearchLightModule && draft.HasElectricEnergySourceModule)
                {
                    _searchlight = draft.WorkerCostEfficiencyData.CostGTH * Mathf.Max(1, Mathf.FloorToInt(draft.MaxWorkers));
                    if (_searchlight > 0f)
                    {
                        Plugin.Log.LogInfo($"Sentry power: one searchlight ({draft.Id}) draws {_searchlight}.");
                        return _searchlight;
                    }
                }
            }
            _searchlight = 1f;
            Plugin.Log.LogWarning("Sentry power: no searchlight tower found, PowerDraw is in the game's own units.");
            return _searchlight;
        }
    }
}
