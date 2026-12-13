using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Controllers.Weather;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Electricity;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>
    /// Wind turbines make power from the wind, day and night. The game zeroes every provider whose data says "Sun" at
    /// sunset and gives it 0% efficiency until sunrise; a turbine set up that way (the big one reads 0 every night)
    /// sits idle all night whatever the wind. Here any wind turbine takes the game's own wind formula instead.
    /// </summary>
    [HarmonyPatch]
    internal static class WindTurbinePatches
    {
        private static ConfigEntry<bool> _enabled;
        private static readonly HashSet<string> Logged = new HashSet<string>();

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Electricity", "WindTurbinesAtNight", true,
                "Wind turbines (small and large) run on the wind at night too, as the game's wind formula gives it. " +
                "Off: the game's rule, under which a turbine set up as a sun-powered provider stops at sunset.");
        }

        private static bool IsWindTurbine(PlaceableObject structure) =>
            structure is WindTurbine
            || (structure.Draft != null && structure.Draft.Id != null && structure.Draft.Id.IndexOf("wind_turbine", StringComparison.OrdinalIgnoreCase) >= 0);

        [HarmonyPatch(typeof(PlaceableObject), nameof(PlaceableObject.GetProviderEfficiencyBasedOnWeather))]
        [HarmonyPostfix]
        private static void WindAtNight(PlaceableObject __instance, WeatherState __0, WeatherConfig __1, ref float __result)
        {
            if (_enabled != null && !_enabled.Value || __instance == null || __0 == null || __1 == null
                || __instance.Draft == null || !__instance.Draft.HasCleanElectricityModule || !IsWindTurbine(__instance))
            {
                return;
            }
            string id = __instance.Draft.Id ?? "?";
            if (Logged.Add(id))
            {
                Plugin.Log.LogInfo($"Wind turbine '{id}': the game's data calls it {__instance.Draft.WeatherProfitType}-powered" +
                                   (__instance.Draft.WeatherProfitType == WeatherProfitType.Wind ? "." : "; Arsenal runs it on the wind instead, night included."));
            }
            if (__instance.Draft.WeatherProfitType == WeatherProfitType.Wind)
            {
                return; // already on the wind
            }
            float full = Mathf.Max(0.01f, __1.WindPowerAtMaxTurbineEfficiency);
            __result = Mathf.Min(__0.windStrength, full) / full * 100f; // the game's own wind formula
        }
    }
}
