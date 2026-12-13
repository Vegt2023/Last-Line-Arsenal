using System;
using System.Collections.Generic;
using Arsenal.Items;
using Controllers;
using Data.Resorces;
using Gameplay.GameResources;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Towers;
using Gameplay.Units.Equipment;
using HarmonyLib;
using UI.InfoPanels.NestedUIElements;
using UnityEngine;
using UnityEngine.UI;

namespace Arsenal.Patches
{
    /// <summary>
    /// The weapon list of a tower or gate is fixed by the game. Add the Arsenal guns the colony has in its stockrooms (or that
    /// this structure already holds or uses). Workers then bring the chosen gun like any vanilla one, and it's saved by ID.
    /// Left out: melee weapons, guns with no ammo (the bow), and single-use launchers (the LAW), which a tower would never use up.
    /// From a tower, guns fire with their plain stats: Arsenal's soldier perks and launcher direct hits don't apply.
    /// </summary>
    [HarmonyPatch]
    internal static class TowerPatches
    {
        private static bool _failed;

        private static readonly Action<SelectWeaponPanel, Weapon, bool> AddItem =
            AccessTools.MethodDelegate<Action<SelectWeaponPanel, Weapon, bool>>(AccessTools.Method(typeof(SelectWeaponPanel), "AddItem"));
        private static readonly Action<SelectWeaponPanel, ResourcesContainer> RefreshUI =
            AccessTools.MethodDelegate<Action<SelectWeaponPanel, ResourcesContainer>>(AccessTools.Method(typeof(SelectWeaponPanel), "RefreshUI"));
        private static readonly AccessTools.FieldRef<SelectWeaponPanel, List<WeaponItem>> Items =
            AccessTools.FieldRefAccess<SelectWeaponPanel, List<WeaponItem>>("_createdItems");
        private static readonly AccessTools.FieldRef<SelectWeaponPanel, Transform> ItemsParent =
            AccessTools.FieldRefAccess<SelectWeaponPanel, Transform>("_itemsParent");
        private static readonly AccessTools.FieldRef<StructureAttackPerformer, StockroomsController> Stockrooms =
            AccessTools.FieldRefAccess<StructureAttackPerformer, StockroomsController>("_stockroomsController");

        [HarmonyPatch(typeof(SelectWeaponPanel), nameof(SelectWeaponPanel.ShowModuleWithStructure))]
        [HarmonyPostfix]
        private static void AddArsenalGuns(SelectWeaponPanel __instance, Structure __0)
        {
            if (!ItemRegistry.HasWeapons || AddItem == null || !(__0 is IDefensible defensible) || defensible.DefenceModule == null)
            {
                return;
            }
            try
            {
                List<WeaponItem> items = Items(__instance);
                var listed = new HashSet<Weapon>();
                foreach (WeaponItem item in items)
                {
                    listed.Add(item.WeaponData);
                }
                StockroomsController stockrooms = Stockrooms(defensible.DefenceModule.StructureAttackPerformer);
                Weapon selected = defensible.DefenceModule.SelectedWeapon;
                int before = items.Count;
                foreach (WeaponDef def in ItemRegistry.ActiveWeapons)
                {
                    Weapon weapon = ResourcesDataContainer.Instance.GetWeaponById(def.Id);
                    if (weapon == null || listed.Contains(weapon) || weapon.IsMelee || !weapon.UsesAmmunition() || def.IsSingleUse)
                    {
                        continue;
                    }
                    bool owned = weapon == selected
                                 || __0.ResourcesContainer.HasResource(def.Id)
                                 || (stockrooms != null && stockrooms.Container.HasResource(def.Id));
                    if (owned)
                    {
                        AddItem(__instance, weapon, false);
                    }
                }
                for (int i = before; i < items.Count; i++)
                {
                    if (items[i].WeaponData == selected)
                    {
                        items[i].Select();
                    }
                }
                if (items.Count > before)
                {
                    RefreshUI?.Invoke(__instance, __0.ResourcesContainer);
                }
                Scrolling(__instance, before);
            }
            catch (Exception e)
            {
                if (!_failed)
                {
                    _failed = true;
                    Plugin.Log.LogWarning("Tower weapon list failed: " + e);
                }
            }
        }

        // ------------------------------------------------------------ a scrolling list

        private const string ContentName = "ArsenalWeaponList";
        private static bool _scrollFailed;

        /// <summary>
        /// The game's weapon grid has room for its own guns only; with Arsenal's added, the rest spilled out of the panel.
        /// The grid becomes a window of its usual height (as many rows as the game's own guns fill) that scrolls with the
        /// mouse wheel or by dragging, with a thin scrollbar when there's more below.
        /// </summary>
        private static void Scrolling(SelectWeaponPanel panel, int vanillaCount)
        {
            try
            {
                Transform parent = ItemsParent(panel);
                if (parent == null)
                {
                    return;
                }
                RectTransform content = parent as RectTransform;
                RectTransform window = parent.name == ContentName ? parent.parent as RectTransform : null;
                if (window == null)
                {
                    window = parent as RectTransform;
                    content = MakeScrolling(panel, window);
                    if (content == null)
                    {
                        return;
                    }
                }
                GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
                float row = grid.cellSize.y + grid.spacing.y;
                int columns = grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount
                    ? grid.constraintCount
                    : Mathf.Max(1, Mathf.FloorToInt((window.rect.width - grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
                int rows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(vanillaCount, 1) / (float)columns));
                float height = grid.padding.vertical + rows * row - grid.spacing.y;

                LayoutElement layout = window.GetComponent<LayoutElement>();
                if (layout == null)
                {
                    layout = window.gameObject.AddComponent<LayoutElement>();
                }
                layout.minHeight = height;
                layout.preferredHeight = height;
                layout.flexibleHeight = 0f;
                if (Mathf.Approximately(window.anchorMin.y, window.anchorMax.y))
                {
                    window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                }
                ScrollRect scroll = window.GetComponent<ScrollRect>();
                scroll.scrollSensitivity = row * 0.5f;
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                scroll.verticalNormalizedPosition = 1f; // back to the top for each structure
            }
            catch (Exception e)
            {
                if (!_scrollFailed)
                {
                    _scrollFailed = true;
                    Plugin.Log.LogWarning("Tower weapon list: no scrolling: " + e);
                }
            }
        }

        /// <summary>The grid's own object becomes the scrolling window; its items move into a new grid inside it.</summary>
        private static RectTransform MakeScrolling(SelectWeaponPanel panel, RectTransform window)
        {
            GridLayoutGroup old = window != null ? window.GetComponent<GridLayoutGroup>() : null;
            if (old == null)
            {
                if (!_scrollFailed)
                {
                    _scrollFailed = true;
                    Plugin.Log.LogWarning($"Tower weapon list: no grid on {window?.name}, left as it is.");
                }
                return null;
            }
            if (Arsenal.Debug.TestSpawner.Debug)
            {
                Plugin.Log.LogInfo($"Tower weapon list: grid '{window.name}' {window.rect.size}, cell {old.cellSize}, spacing {old.spacing}, " +
                                   $"constraint {old.constraint} {old.constraintCount}, fitter {window.GetComponent<ContentSizeFitter>() != null}, " +
                                   $"parent '{window.parent?.name}' ({window.parent?.GetComponent<LayoutGroup>()?.GetType().Name ?? "no layout"}).");
            }

            var content = new GameObject(ContentName, typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(window, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = old.cellSize;
            grid.spacing = old.spacing;
            grid.padding = new RectOffset(old.padding.left, old.padding.right, old.padding.top, old.padding.bottom);
            grid.startCorner = old.startCorner;
            grid.startAxis = old.startAxis;
            grid.childAlignment = old.childAlignment;
            grid.constraint = old.constraint;
            grid.constraintCount = old.constraintCount;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            foreach (WeaponItem item in Items(panel))
            {
                if (item != null)
                {
                    item.transform.SetParent(content, false);
                }
            }
            old.enabled = false;
            ContentSizeFitter fitter = window.GetComponent<ContentSizeFitter>();
            if (fitter != null)
            {
                fitter.enabled = false; // the window keeps a fixed height
            }
            if (window.GetComponent<Graphic>() == null)
            {
                window.gameObject.AddComponent<Image>().color = Color.clear; // so the wheel and drags work between items too
            }
            window.gameObject.AddComponent<RectMask2D>();

            ScrollRect scroll = window.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = window;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.verticalScrollbar = MakeScrollbar(window);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            ItemsParent(panel) = content; // the game adds its items here from now on
            return content;
        }

        private static Scrollbar MakeScrollbar(RectTransform window)
        {
            var bar = new GameObject("ArsenalWeaponScrollbar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            bar.SetParent(window, false);
            bar.anchorMin = new Vector2(1f, 0f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(1f, 0.5f);
            bar.sizeDelta = new Vector2(4f, 0f);
            bar.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            handle.SetParent(bar, false);
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            Image look = handle.GetComponent<Image>();
            look.color = new Color(1f, 1f, 1f, 0.45f);

            Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = look;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            return scrollbar;
        }
    }
}
