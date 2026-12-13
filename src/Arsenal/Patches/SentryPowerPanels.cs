using System;
using Arsenal.Items;
using Arsenal.Kit;
using Gameplay.Rebuilding;
using Gameplay.Units.Equipment;
using HarmonyLib;
using TMPro;
using UI.InfoPanels.NestedUIElements;
using UnityEngine;

namespace Arsenal.Patches
{
    /// <summary>
    /// Shows what sentries draw (Kit.SentryPower): a line in a sentry's tooltip, and beside the weapon list of a tower or
    /// gate with sentries installed, what they get and need now (standby or fighting), kept current while the panel is open.
    /// </summary>
    [HarmonyPatch]
    internal static class SentryPowerPanels
    {
        private static bool _failed;

        [HarmonyPatch(typeof(WeaponTranslationContainer), nameof(WeaponTranslationContainer.GetWeaponInfoText))]
        [HarmonyPostfix]
        private static void Tooltip(Weapon __0, ref string __result)
        {
            if (__0 != null && Sentries.IsSentry(__0) && ItemRegistry.TryGetDef(__0.ResourceType, out WeaponDef def))
            {
                string line = SentryPower.InfoLine(def);
                if (line != null)
                {
                    __result += Environment.NewLine + line;
                }
            }
        }

        // ------------------------------------------------------------ beside a tower's weapon list

        private static readonly AccessTools.FieldRef<SelectWeaponPanel, TextMeshProUGUI> Label =
            AccessTools.FieldRefAccess<SelectWeaponPanel, TextMeshProUGUI>("panelLabel");

        private static SelectWeaponPanel _open;
        private static Structure _structure;
        private static string _baseText;
        private static float _nextRefresh;

        [HarmonyPatch(typeof(SelectWeaponPanel), nameof(SelectWeaponPanel.ShowModuleWithStructure))]
        [HarmonyPostfix]
        private static void Shown(SelectWeaponPanel __instance, Structure __0)
        {
            TextMeshProUGUI label = Label(__instance);
            if (label == null)
            {
                return;
            }
            _open = __instance;
            _structure = __0;
            _baseText = label.text;
            _nextRefresh = 0f;
            Refresh();
        }

        /// <summary>Keeps the open tower's power line current (from Plugin.Update).</summary>
        public static void Refresh()
        {
            if (_open == null || Time.unscaledTime < _nextRefresh)
            {
                return;
            }
            _nextRefresh = Time.unscaledTime + 0.5f;
            TextMeshProUGUI label = Label(_open);
            if (label == null || !_open.isActiveAndEnabled || _structure == null || !(_structure is Gameplay.Rebuilding.Towers.IDefensible))
            {
                _open = null;
                _structure = null;
                return;
            }
            try
            {
                string line = SentryPower.TowerLine(_structure);
                label.richText = true;
                label.text = line == null ? _baseText : _baseText + "  <size=85%>" + line + "</size>";
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    _failed = true;
                    Plugin.Log.LogWarning("Tower power line failed: " + e.Message);
                }
                _open = null;
            }
        }
    }
}
