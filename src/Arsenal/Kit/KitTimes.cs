using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Data.Building;
using Gameplay.GameResources;

namespace Arsenal.Kit
{
    /// <summary>
    /// How long fitting and removing weapon kits takes. A recipe that turns a gun plus kits into another gun is kitting
    /// work, timed by how many kits go on: fitting a suppressor shouldn't take as long as making the gun. A recipe that
    /// also takes raw materials (the Bullpup's chassis, the CQB USAS-12's drum, the Marksman Heavy MG) is a conversion
    /// and takes longer. Strip recipes are timed by the kits that come off. Other recipes keep their own times.
    /// Times are for one worker at full efficiency; more workers, research and mood change them as for any recipe.
    /// </summary>
    internal static class KitTimes
    {
        /// <summary>Worker-seconds in an in-game hour with the game's standard 12-minute day (recipe times are fixed in these).</summary>
        private const float SecondsPerHour = 720f / 24f;

        private static ConfigEntry<bool> _enabled;
        private static ConfigEntry<float> _fitBase, _fitPerKit, _fitMax, _conversionExtra, _stripPerKit;

        public static void Bind(ConfigFile config)
        {
            const string section = "Recipes";
            _enabled = config.Bind(section, "KitTimes", true,
                "Time kit fitting and removing by the number of kits (the settings below) instead of by the gun's own recipe time. Applies after a restart.");
            _fitBase = config.Bind(section, "KitFitBaseHours", 0.5f,
                new ConfigDescription("In-game hours (one worker) to fit kits to a gun, before the time per kit.", new AcceptableValueRange<float>(0f, 24f)));
            _fitPerKit = config.Bind(section, "KitFitHoursPerKit", 0.5f,
                new ConfigDescription("In-game hours (one worker) added for each kit fitted.", new AcceptableValueRange<float>(0f, 24f)));
            _fitMax = config.Bind(section, "KitFitMaxHours", 2.5f,
                new ConfigDescription("Most in-game hours (one worker) any kit fitting takes, conversions aside.", new AcceptableValueRange<float>(0.1f, 48f)));
            _conversionExtra = config.Bind(section, "ConversionExtraHours", 2f,
                new ConfigDescription("In-game hours added when the build also takes raw materials (a new chassis, a drum magazine): " +
                                      "the Bullpup Rifles, the CQB USAS-12, the Marksman Heavy MG builds.", new AcceptableValueRange<float>(0f, 48f)));
            _stripPerKit = config.Bind(section, "KitRemoveHoursPerKit", 0.25f,
                new ConfigDescription("In-game hours (one worker) to take each kit off a gun (strip recipes).", new AcceptableValueRange<float>(0.02f, 24f)));
        }

        private static bool IsKit(ResourceID id)
        {
            string name = id.ToString();
            return name.StartsWith("res_arsenal_", StringComparison.Ordinal) && !name.Contains("repair");
        }

        private static bool IsGear(ResourceID id) => id.ToString().StartsWith("eq_", StringComparison.Ordinal);

        private static int Kits(List<ProductionDataPart> parts) => parts?.Where(p => IsKit(p.type)).Sum(p => Math.Max(1, p.amount)) ?? 0;

        /// <summary>Retimes every kit fitting and strip recipe in every building. Call once all recipes are in place.</summary>
        public static void Apply(BuildingsDatas buildings)
        {
            if (_enabled == null || !_enabled.Value || buildings == null)
            {
                return;
            }
            var done = new HashSet<ProductionData>();
            int fits = 0, conversions = 0, strips = 0;
            float shortest = float.MaxValue, longest = 0f;
            foreach (PlaceableObjectDraft draft in buildings.GetAllBuildings())
            {
                List<ProductionData> productions = draft?.ProductionsData?.productions;
                if (productions == null)
                {
                    continue;
                }
                foreach (ProductionData p in productions)
                {
                    if (p == null || p.cost == null || p.profit == null || !done.Add(p))
                    {
                        continue;
                    }
                    float hours;
                    if (p.Id != null && p.Id.EndsWith("_strip", StringComparison.Ordinal))
                    {
                        hours = Math.Max(1, Kits(p.profit)) * _stripPerKit.Value;
                        strips++;
                    }
                    else
                    {
                        int kits = Kits(p.cost);
                        bool fromGun = p.cost.Any(c => IsGear(c.type));
                        bool makesGun = p.profit.Any(c => IsGear(c.type));
                        if (kits == 0 || !fromGun || !makesGun)
                        {
                            continue; // not kitting: making a gun, a kit or armour keeps its time
                        }
                        hours = Math.Min(_fitBase.Value + kits * _fitPerKit.Value, _fitMax.Value);
                        if (p.cost.Any(c => !IsGear(c.type) && !IsKit(c.type)))
                        {
                            hours += _conversionExtra.Value;
                            conversions++;
                        }
                        else
                        {
                            fits++;
                        }
                    }
                    p.totalProductionTime = hours * SecondsPerHour;
                    shortest = Math.Min(shortest, hours);
                    longest = Math.Max(longest, hours);
                }
            }
            if (done.Count > 0 && fits + conversions + strips > 0)
            {
                Plugin.Log.LogInfo($"Kit times: {fits} fittings, {conversions} conversions and {strips} kit removals take {shortest:0.##}-{longest:0.##} h (one worker).");
            }
        }
    }
}
