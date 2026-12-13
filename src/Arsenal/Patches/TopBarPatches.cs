using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Arsenal.Items;
using BepInEx.Configuration;
using Controllers;
using Gameplay.GameResources;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Arsenal.Patches
{
    /// <summary>
    /// The resource counters at the top of the screen. Arsenal adds its items to the game's lists (weapons, armour, materials),
    /// which makes the weapons list far taller than the screen. So, when a list opens on hover:
    ///  - Arsenal items the colony has none of are left out (vanilla items always show, as in the game, and so do Arsenal's
    ///    materials, which are listed and counted with the Materials);
    ///  - a list longer than TopBarRows wraps into more columns, side by side.
    /// </summary>
    [HarmonyPatch]
    internal static class TopBarPatches
    {
        public static ConfigEntry<bool> CfgHideEmpty;
        public static ConfigEntry<int> CfgRows;

        public static void Bind(ConfigFile config)
        {
            CfgHideEmpty = config.Bind("Interface", "TopBarHideEmptyArsenalItems", true,
                "In the resource lists at the top of the screen, show only the Arsenal items you have in your stockrooms.");
            CfgRows = config.Bind("Interface", "TopBarRows", 12,
                new ConfigDescription("Rows per column in those lists; longer lists wrap into more columns. 0 = one column, as in the game.",
                    new AcceptableValueRange<int>(0, 40)));
        }

        private static bool _failed;
        private static HashSet<ResourceID> _arsenal;

        private static readonly AccessTools.FieldRef<ResourcePanelGroupController, List<ResourceUi>> Entries =
            AccessTools.FieldRefAccess<ResourcePanelGroupController, List<ResourceUi>>("_resourceUis");
        private static readonly AccessTools.FieldRef<ResourcePanelGroupController, Transform> EntriesParent =
            AccessTools.FieldRefAccess<ResourcePanelGroupController, Transform>("resourcesContainer");
        private static readonly AccessTools.FieldRef<ResourcePanelGroupController, StockroomsController> Stockrooms =
            AccessTools.FieldRefAccess<ResourcePanelGroupController, StockroomsController>("_stockroomsController");

        private static bool IsArsenal(ResourceID id)
        {
            if (_arsenal == null)
            {
                _arsenal = new HashSet<ResourceID>(ItemRegistry.ActiveItems.Where(d => !ItemRegistry.ShowsWhenEmpty(d)).Select(d => d.Id));
            }
            return _arsenal.Contains(id);
        }

        [HarmonyPatch(typeof(ResourcePanelGroupController), "ShowGroup")]
        [HarmonyPostfix]
        private static void ShowGroup(ResourcePanelGroupController __instance)
        {
            try
            {
                List<ResourceUi> entries = Entries(__instance);
                StockroomsController stockrooms = Stockrooms(__instance);
                if (entries == null || stockrooms == null || !ItemRegistry.HasWeapons && !ItemRegistry.HasGear)
                {
                    return;
                }
                if (CfgHideEmpty.Value)
                {
                    foreach (ResourceUi entry in entries)
                    {
                        if (entry != null && IsArsenal(entry.ResourceType) && stockrooms.GetAllResourceQuantity(entry.ResourceType) <= 0f)
                        {
                            entry.Hide();
                        }
                    }
                }
                Transform parent = EntriesParent(__instance);
                if (parent is RectTransform rect)
                {
                    Columns(rect, entries);
                }
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    _failed = true;
                    Plugin.Log.LogWarning("Top bar lists failed: " + e);
                }
            }
        }

        /// <summary>
        /// Swaps the list's vertical layout for a grid that fills column by column, the first time the list opens (the cell
        /// size is measured from the entries as the game laid them out).
        /// </summary>
        private static void Columns(RectTransform parent, List<ResourceUi> entries)
        {
            int rows = CfgRows.Value;
            GridLayoutGroup grid = parent.GetComponent<GridLayoutGroup>();
            if (grid == null)
            {
                if (rows <= 0 || entries.Count <= rows)
                {
                    return; // fits in one column: leave the game's layout alone
                }
                VerticalLayoutGroup vertical = parent.GetComponent<VerticalLayoutGroup>();
                if (vertical == null)
                {
                    LogLayout(parent, "no vertical layout to replace");
                    return;
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
                Vector2 cell = Vector2.zero;
                foreach (ResourceUi entry in entries)
                {
                    if (entry != null && entry.gameObject.activeSelf && entry.transform is RectTransform r)
                    {
                        cell = Vector2.Max(cell, r.rect.size);
                    }
                }
                if (cell.x < 1f || cell.y < 1f)
                {
                    LogLayout(parent, "entries have no size yet");
                    return;
                }
                // Copy the numbers: the padding object belongs to the old layout and dies with it (the top padding is what
                // keeps the list below the bar).
                RectOffset old = vertical.padding;
                var padding = new RectOffset(old.left, old.right, old.top, old.bottom);
                float spacing = vertical.spacing;
                TextAnchor alignment = vertical.childAlignment;
                UnityEngine.Object.DestroyImmediate(vertical);
                grid = parent.gameObject.AddComponent<GridLayoutGroup>();
                grid.padding = padding;
                grid.spacing = new Vector2(Mathf.Max(spacing, 6f), spacing);
                grid.childAlignment = alignment;
                grid.cellSize = cell;
                grid.startAxis = GridLayoutGroup.Axis.Vertical;
                grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
                grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
                if (Arsenal.Debug.TestSpawner.Debug)
                {
                    LogLayout(parent, $"columns of {rows}, cell {cell}, padding {padding.left}/{padding.right}/{padding.top}/{padding.bottom}, spacing {spacing}, aligned {alignment}");
                }
            }
            // Only as many rows as there are entries showing: the grid reserves the full height for its rows, and the list is
            // aligned on that height, so empty rows would push the entries up over the bar.
            int showing = 0;
            foreach (ResourceUi entry in entries)
            {
                if (entry != null && entry.gameObject.activeSelf)
                {
                    showing++;
                }
            }
            grid.constraintCount = Mathf.Clamp(showing, 1, rows <= 0 ? 999 : rows);
            // Hang the list down from its top edge (the game centres it, and a tall column then rises over the bar), and grow
            // the columns away from the nearer screen edge.
            bool rightSide = IsOnRightSide(parent);
            grid.childAlignment = rightSide ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            grid.startCorner = rightSide ? GridLayoutGroup.Corner.UpperRight : GridLayoutGroup.Corner.UpperLeft;
            LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            if (Arsenal.Debug.TestSpawner.Debug)
            {
                LogLayout(parent, $"showing {showing}, rect {parent.rect}, anchors {parent.anchorMin}-{parent.anchorMax}, pivot {parent.pivot}, " +
                                  $"right side {rightSide}");
            }
        }

        private static bool IsOnRightSide(RectTransform rect)
        {
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            RectTransform root = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            if (root == null)
            {
                return false;
            }
            Vector3 local = root.InverseTransformPoint(rect.position);
            return local.x > root.rect.center.x;
        }

        private static readonly HashSet<string> Logged = new HashSet<string>();

        private static void LogLayout(Transform parent, string why)
        {
            if (!Logged.Add(parent.name + why))
            {
                return;
            }
            var text = new StringBuilder($"Top bar list '{parent.name}': {why}. Components:");
            foreach (Component c in parent.GetComponents<Component>())
            {
                text.Append(' ').Append(c.GetType().Name);
            }
            text.Append(". Parent: ").Append(parent.parent != null ? parent.parent.name : "-");
            Plugin.Log.LogInfo(text.ToString());
        }
    }
}
