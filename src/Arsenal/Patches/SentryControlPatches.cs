using System;
using System.Linq;
using System.Reflection;
using Arsenal.Kit;
using Controllers.Time;
using Controllers.Weather;
using Gameplay.Units.Workers;
using Gameplay.Rebuilding;
using Gameplay.Units.Characters;
using Gameplay.Units.Player.Workers.WorkSystem;
using Gameplay.Weather;
using HarmonyLib;
using Language;
using TMPro;
using UI.InfoPanels;
using UI.InfoPanels.NestedUIElements;
using UI.MapIcons;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>
    /// Sentry Control runs the weather station's work (Kit.SentryControl). For that building only: its staff don't
    /// forecast or count as meteorologists, and its panel and map icon show the operators instead of the forecast.
    /// </summary>
    [HarmonyPatch]
    internal static class SentryControlPatches
    {
        private static readonly AccessTools.FieldRef<ForecastWork, WeatherController> Weather =
            AccessTools.FieldRefAccess<ForecastWork, WeatherController>("_weatherController");

        // ------------------------------------------------------------ the work

        [HarmonyPatch]
        private static class Created
        {
            private static MethodBase TargetMethod() => AccessTools.GetDeclaredConstructors(typeof(ForecastWork)).First(c => !c.IsStatic);

            private static void Postfix(ForecastWork __instance) => SentryControl.Register(__instance);
        }

        [HarmonyPatch(typeof(ForecastWork), nameof(ForecastWork.DeleteWork))]
        [HarmonyPostfix]
        private static void Deleted(ForecastWork __instance) => SentryControl.Unregister(__instance);

        /// <summary>An operator is no meteorologist: undo the count the work just added.</summary>
        [HarmonyPatch(typeof(ForecastWork), nameof(ForecastWork.AddWorker))]
        [HarmonyPostfix]
        private static void WorkerAdded(ForecastWork __instance, bool __result)
        {
            if (__result && SentryControl.IsOurs(__instance.Structure))
            {
                Weather(__instance)?.RemoveScientist();
            }
        }

        [HarmonyPatch(typeof(ForecastWork), "RemoveWorker")]
        [HarmonyPostfix]
        private static void WorkerRemoved(ForecastWork __instance)
        {
            if (SentryControl.IsOurs(__instance.Structure))
            {
                Weather(__instance)?.AddScientist();
            }
        }

        /// <summary>Operators stand watch day and night, like guards and searchlight crews (the game's other works keep day hours).</summary>
        [HarmonyPatch(typeof(Work), nameof(Work.IsWorkHour))]
        [HarmonyPostfix]
        private static void AroundTheClock(Work __instance, ref bool __result)
        {
            if (!__result && SentryControl.Active && __instance is ForecastWork work && SentryControl.IsOurs(work.Structure))
            {
                __result = true;
            }
        }

        /// <summary>A Sentry Control takes at least MinOperators operators, even in a small building.</summary>
        [HarmonyPatch(typeof(ProductionsData), nameof(ProductionsData.GetMaxWorkers), typeof(Structure))]
        [HarmonyPostfix]
        private static void Operators(Structure __0, ref int __result)
        {
            if (SentryControl.Active && SentryControl.IsOurs(__0) && __result < SentryControl.MinOperators)
            {
                __result = SentryControl.MinOperators;
            }
        }

                        /// <summary>
        /// Operators work at their screens: no forecast progress, and no fatigue. The game sends any tired worker home
        /// to rest except guards, and any fatigue at all counts as tired, so an operator who tired like a guard walked
        /// home and back again all the time. Guards keep watch however tired they are; operators simply don't tire.
        /// </summary>
        [HarmonyPatch(typeof(ForecastWork), nameof(ForecastWork.Execute))]
        [HarmonyPrefix]
        private static bool Operate(ForecastWork __instance, Character __0, ref WorkStatus __result)
        {
            if (!SentryControl.IsOurs(__instance.Structure))
            {
                return true;
            }
            __0.AnimationController.SetWorkAnimation(__instance.EmploymentType());
            __result = WorkStatus.InProgress;
            return false;
        }

        /// <summary>The colony's forecast progress isn't this building's.</summary>
        [HarmonyPatch(typeof(ForecastWork), "UpdateProgress")]
        [HarmonyPrefix]
        private static bool NoForecastProgress(ForecastWork __instance) => !SentryControl.IsOurs(__instance.Structure);

        // ------------------------------------------------------------ its panel

        private static ForecastPanel _open;
        private static float _nextRefresh;

        [HarmonyPatch(typeof(ForecastPanel), nameof(ForecastPanel.ShowModuleWithStructure))]
        [HarmonyPostfix]
        private static void PanelShown(ForecastPanel __instance, Structure __0, TextMeshProUGUI ___panelLabel, ForecastCycle ___forecastCycle)
        {
            try
            {
                bool ours = SentryControl.IsOurs(__0);
                _open = ours ? __instance : null;
                if (___forecastCycle != null)
                {
                    ___forecastCycle.gameObject.SetActive(!ours); // its forecast ring and tooltip
                }
                if (___panelLabel != null)
                {
                    ___panelLabel.text = ours ? SentryControl.PanelLabel : LEManager.Get("Code.WeatherPanel.CurrentForecast") + ":";
                }
                _nextRefresh = 0f;
                Refresh();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Sentry Control panel: " + e.Message);
            }
        }

        [HarmonyPatch(typeof(ForecastPanel), nameof(ForecastPanel.OnPanelClose))]
        [HarmonyPostfix]
        private static void PanelClosed(ForecastPanel __instance)
        {
            if (__instance == _open)
            {
                _open = null;
            }
        }

        [HarmonyPatch(typeof(ForecastPanel), "UpdateCurrentForecast")]
        [HarmonyPrefix]
        private static bool NoForecastText(ForecastPanel __instance) => __instance != _open;

        [HarmonyPatch(typeof(ForecastPanel), "UpdateProgress")]
        [HarmonyPrefix]
        private static bool NoForecastRing(ForecastPanel __instance) => __instance != _open;

        private static readonly AccessTools.FieldRef<ForecastPanel, TextMeshProUGUI> ValueLabel =
            AccessTools.FieldRefAccess<ForecastPanel, TextMeshProUGUI>("currentForecastLabel");

        /// <summary>Keeps the open panel's operator count current (from Plugin.Update).</summary>
        public static void Refresh()
        {
            if (_open == null)
            {
                _open = null;
                return;
            }
            if (Time.unscaledTime < _nextRefresh)
            {
                return;
            }
            _nextRefresh = Time.unscaledTime + 0.5f;
            TextMeshProUGUI label = ValueLabel(_open);
            if (label != null)
            {
                label.text = SentryControl.PanelText();
            }
        }

        // ------------------------------------------------------------ its map icon

        /// <summary>The map icon shows its own sprite and the share of operators busy, not the forecast's.</summary>
        [HarmonyPatch(typeof(StructureIcon), "SetGeneratingSpriteWithProgress")]
        [HarmonyPrefix]
        private static void MapIcon(Structure ____structure, ref Sprite __0, ref float __1)
        {
            if (SentryControl.IsOurs(____structure) && SentryControl.Draft != null)
            {
                if (SentryControl.Draft.PoiSprite != null)
                {
                    __0 = SentryControl.Draft.PoiSprite;
                }
                __1 = SentryControl.Load();
            }
        }
    }
}
