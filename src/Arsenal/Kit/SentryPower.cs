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
    /// On standby (no enemy in sight for a while) sentries draw only part of that; the first sight of an enemy wakes them.
    /// What they draw shows in a sentry's tooltip, beside a tower's weapon list, and on Sentry Control's panel.
    /// </summary>
    internal static class SentryPower
    {
        public static ConfigEntry<bool> CfgEnabled;
        public static ConfigEntry<float> CfgStandby;
        public static ConfigEntry<float> CfgStandbyAfter;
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
            CfgStandby ??= config.Bind("Weapon.SentryGun", "StandbyPower", 0.25f,
                new ConfigDescription("Share of their power sentries draw on standby, with no enemy in sight (1 = no standby). " +
                                      "Some is always drawn: the camera watches for the next enemy.",
                    new AcceptableValueRange<float>(0.05f, 1f)));
            CfgStandbyAfter ??= config.Bind("Weapon.SentryGun", "StandbyAfterSeconds", 10f,
                new ConfigDescription("Game seconds after their last sight of an enemy that sentries go back on standby " +
                                      "(30 = one in-game hour).", new AcceptableValueRange<float>(0f, 300f)));
            Draw[def] = config.Bind(def.Section, "PowerDraw", def.PowerDraw,
                new ConfigDescription("Electricity each installed sentry draws, in searchlights (1 = the game's searchlight tower).",
                    new AcceptableValueRange<float>(0f, 20f)));
        }

        public static bool Active => CfgEnabled != null && CfgEnabled.Value;

        /// <summary>A tower or gate set to a sentry: it may join a power grid.</summary>
        public static bool IsConsumer(Structure structure) =>
            Active && structure is IDefensible defensible && Sentries.IsSentryTower(defensible.DefenceModule);

        /// <summary>Game seconds sentries stay on full power after their last sight of an enemy.</summary>
        public static float StandbyAfter => CfgStandbyAfter != null ? CfgStandbyAfter.Value : 10f;

        private static float StandbyShare => CfgStandby != null ? CfgStandby.Value : 1f;

        /// <summary>What the structure's installed sentries draw now (game units): less on standby.</summary>
        public static float Demand(Structure structure)
        {
            float full = FullDemand(structure);
            return full > 0f && Sentries.OnStandby(((IDefensible)structure).DefenceModule) ? full * StandbyShare : full;
        }

        /// <summary>What one sentry of this kind draws fighting (game units).</summary>
        public static float PerSentry(WeaponDef def) =>
            Draw.TryGetValue(def, out ConfigEntry<float> draw) ? draw.Value * Searchlight() : 0f;

        /// <summary>What the structure's installed sentries draw when fighting (game units).</summary>
        public static float FullDemand(Structure structure)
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

        // ------------------------------------------------------------ what the player sees

        private const string Green = "4AFC9E", Red = "FF5A4A", Grey = "B8B8B8";

        private static string Num(float value) => value.ToString(value < 1f ? "0.##" : "0.#");

        private static string Paint(string text, string colour) => $"<color=#{colour}>{text}</color>";

        /// <summary>A sentry's tooltip line: what one draws fighting and on standby, against a searchlight tower.</summary>
        public static string InfoLine(WeaponDef def)
        {
            if (!Active)
            {
                return null;
            }
            float each = PerSentry(def);
            string text = $"Power: {Paint(Num(each), Green)} each";
            if (StandbyShare < 1f)
            {
                text += $", {Paint(Num(each * StandbyShare), Green)} on standby";
            }
            return text + $" (a searchlight tower: {Num(Searchlight())}). Its tower or gate must reach an electric pole.";
        }

        /// <summary>
        /// A tower's line beside its weapon list: what its sentries get and need now, and whether they're on standby.
        /// Null when it has no sentries installed (or they need no power).
        /// </summary>
        public static string TowerLine(Structure structure)
        {
            float full = Active ? FullDemand(structure) : 0f;
            if (full <= 0f)
            {
                return null;
            }
            StructureDefenceModule module = ((IDefensible)structure).DefenceModule;
            float need = Demand(structure);
            bool standby = need < full;
            if (!structure.AssignedToPowerGrid)
            {
                return Paint($"Power: none, needs {Num(full)}", Red) + Paint(" (no electric pole in reach)", Grey);
            }
            float got = need * Sentries.PowerShare(module);
            string amount = got >= need * 0.99f ? Paint(Num(need), Green)
                : Paint(Num(got), got <= 0f ? Red : "FFC34A") + " of " + Paint(Num(need), Green);
            return "Power: " + amount + Paint(standby ? $" standby, {Num(full)} fighting" : " fighting", Grey);
        }

        /// <summary>Sentry Control's line: what all sentries draw now and fighting. Null when none draw any.</summary>
        public static string TotalLine()
        {
            if (!Active)
            {
                return null;
            }
            Sentries.TotalPower(out float now, out float fighting);
            if (fighting <= 0f)
            {
                return null;
            }
            return Mathf.Approximately(now, fighting) ? $"Sentry power: {Num(now)}" : $"Sentry power: {Num(now)} now, {Num(fighting)} with all fighting";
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
