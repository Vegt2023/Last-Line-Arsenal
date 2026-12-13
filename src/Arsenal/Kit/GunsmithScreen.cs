using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Data.Resorces;
using Gameplay.GameResources;
using Gameplay.Production;
using Gameplay.Rebuilding;
using HarmonyLib;
using TMPro;
using UI.InfoPanels.NestedUIElements;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Arsenal.Kit
{
    /// <summary>
    /// The Gunsmith's garage screen. Above the game's own recipe list sits a row of base guns (plus Kits): pick one and
    /// the list shows only the builds of that gun (its kitted versions and their strip recipes). Every row is still the
    /// game's own recipe bar, so clicking, Shift-clicking, locked recipes and the progress bar work as anywhere else.
    /// Two tabs split fitting kits (builds, and making the kits) from taking them off again (strip recipes).
    /// </summary>
    internal static class GunsmithScreen
    {
        private const string PickerName = "ArsenalGunsmithPicker";
        private const string KitsKey = "kits";

        // Layout (placeholders, in the panel's pixels): 8 buttons of 40 to a row, 4 apart, 6 from the edge.
        private const int Columns = 8;
        private const float Cell = 40f;
        private const float Gap = 4f;
        private const int Pad = 6;
        private const float NameHeight = 18f;
        private const float TabHeight = 24f;
        private const string FitTabText = "Fit kits";
        private const string StripTabText = "Remove kits";
        private const float PanelWidth = 380f; // the production panel's width

        private static ConfigEntry<bool> _enabled;

        /// <summary>The group each Gunsmith last showed, by building.</summary>
        private static readonly Dictionary<int, string> Chosen = new Dictionary<int, string>();

        /// <summary>Whether each Gunsmith last showed the Remove kits tab, by building.</summary>
        private static readonly Dictionary<int, bool> Stripping = new Dictionary<int, bool>();

        private static readonly AccessTools.FieldRef<ProductionBar, Image> ActiveFrame =
            AccessTools.FieldRefAccess<ProductionBar, Image>("activeFrame");

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Gunsmith", "GarageScreen", true,
                "The Gunsmith's panel shows a row of base guns above its recipes: pick a gun to see only its builds. " +
                "Off: one long list, like any production building.");
        }

        private sealed class Group
        {
            public string Key;
            public string Name;
            public Sprite Icon;
            public int Recipes;
            public bool Unlocked;
            public int Strips;
            public bool StripsUnlocked;

            public int Count(bool strip) => strip ? Strips : Recipes;
            public bool IsUnlocked(bool strip) => strip ? StripsUnlocked : Unlocked;
        }

        private sealed class Picker
        {
            public GameObject Root;
            public TextMeshProUGUI Name;
            public RectTransform Grid;
            public LayoutElement GridLayout;
            public Tab FitTab;
            public Tab StripTab;
        }

        private sealed class Tab
        {
            public Button Button;
            public Image Back;
            public TextMeshProUGUI Text;
        }

        private static readonly Dictionary<ProductionPanel, Picker> Pickers = new Dictionary<ProductionPanel, Picker>();

        // ------------------------------------------------------------ which group a recipe belongs to

        private static bool IsGun(ResourceID id) => id.ToString().StartsWith("eq_", StringComparison.Ordinal);

        private static bool IsKit(ResourceID id) => id.ToString().StartsWith("res_arsenal_", StringComparison.Ordinal);

        private static bool IsStrip(ProductionData p) => p.Id != null && p.Id.EndsWith("_strip", StringComparison.Ordinal);

        private static ResourceID FirstGun(List<ProductionDataPart> parts)
        {
            ProductionDataPart gun = parts?.FirstOrDefault(p => IsGun(p.type));
            return gun?.type ?? ResourceID.None;
        }

        /// <summary>The plain gun a build starts from: follows "made from" through the Gunsmith's own recipes.</summary>
        private static ResourceID Root(ResourceID gun, List<ProductionData> all)
        {
            var seen = new HashSet<ResourceID>();
            while (seen.Add(gun))
            {
                ProductionData maker = all.FirstOrDefault(p => !IsStrip(p) && p.profit != null && p.profit.Any(x => x.type == gun)
                                                               && FirstGun(p.cost) != ResourceID.None);
                if (maker == null)
                {
                    break;
                }
                gun = FirstGun(maker.cost);
            }
            return gun;
        }

        /// <summary>The group a recipe shows under: a base gun's id, Kits, or null for "make nothing" (always shown).</summary>
        private static string KeyOf(ProductionData p, List<ProductionData> all)
        {
            if (p.profit == null || p.profit.Count == 0)
            {
                return null;
            }
            ResourceID made = IsStrip(p) ? FirstGun(p.cost) : FirstGun(p.profit);
            if (made != ResourceID.None)
            {
                return Root(made, all).ToString();
            }
            if (p.profit.Any(x => IsKit(x.type)))
            {
                return KitsKey;
            }
            ResourceID used = FirstGun(p.cost);
            return used != ResourceID.None ? Root(used, all).ToString() : KitsKey;
        }

        private static List<Group> GroupsOf(List<ProductionData> all)
        {
            var groups = new List<Group>();
            foreach (ProductionData p in all)
            {
                string key = KeyOf(p, all);
                if (key == null)
                {
                    continue;
                }
                Group group = groups.FirstOrDefault(g => g.Key == key);
                if (group == null)
                {
                    group = new Group { Key = key };
                    if (key == KitsKey)
                    {
                        group.Name = "Kits";
                        group.Icon = Data(p.profit.FirstOrDefault(x => IsKit(x.type))?.type ?? ResourceID.None)?.SpriteUI;
                    }
                    else
                    {
                        ResourceData gun = Enum.TryParse(key, out ResourceID id) ? Data(id) : null;
                        group.Name = gun != null ? gun.GetName() : key;
                        group.Icon = gun?.SpriteUI;
                    }
                    groups.Add(group);
                }
                bool unlocked = SaveHandler.SaveData.ContentStateController.IsContentUnlocked(p.Id);
                if (IsStrip(p))
                {
                    group.Strips++;
                    group.StripsUnlocked |= unlocked;
                }
                else
                {
                    group.Recipes++;
                    group.Unlocked |= unlocked;
                }
            }
            // Kits first: they are what the rest is built from.
            return groups.OrderBy(g => g.Key == KitsKey ? 0 : 1).ToList();
        }

        private static ResourceData Data(ResourceID id) =>
            id == ResourceID.None ? null : ResourcesDataContainer.Instance.GetResourceDataByType(id);

        // ------------------------------------------------------------ the screen

        /// <summary>After the production panel filled its list (Patches.GunsmithScreenPatches).</summary>
        public static void Shown(ProductionPanel panel, Structure structure, List<ProductionBar> bars, ScrollRect scroll, TextMeshProUGUI label)
        {
            Pickers.TryGetValue(panel, out Picker picker);
            bool ours = _enabled != null && _enabled.Value && structure?.Draft != null && structure.Draft.Id == Gunsmith.Id
                        && structure.ProductionWork != null && bars != null && scroll != null;
            if (!ours)
            {
                if (picker?.Root != null)
                {
                    picker.Root.SetActive(false); // the panel is shared by every production building
                }
                return;
            }

            List<ProductionData> all = structure.ProductionWork.Data.productions;
            List<Group> groups = GroupsOf(all);
            if (groups.Count < 2)
            {
                Plugin.Log.LogInfo($"Gunsmith screen: only {groups.Count} gun group(s) among {all.Count} recipes, so no gun row.");
                if (picker?.Root != null)
                {
                    picker.Root.SetActive(false);
                }
                return;
            }
            if (picker?.Root == null)
            {
                picker = Build(panel, scroll, label, bars);
                Pickers[panel] = picker;
            }
            picker.Root.SetActive(true);
            picker.Root.transform.SetSiblingIndex(scroll.transform.GetSiblingIndex());

            int building = structure.GetInstanceID();
            ProductionData current = structure.ProductionWork.ProductionData;
            string chosen = Chosen.TryGetValue(building, out string last) ? last : current != null ? KeyOf(current, all) : null;
            bool strip = Stripping.TryGetValue(building, out bool wasStripping) ? wasStripping : current != null && IsStrip(current);

            Color accent = bars.Count > 0 && ActiveFrame(bars[0]) != null ? ActiveFrame(bars[0]).color : new Color(0.96f, 0.62f, 0.18f);
            accent.a = 1f;
            Fill(panel, picker, groups, chosen, strip, building, all, bars, scroll, accent);
        }

        /// <summary>Draws the tabs and gun buttons and shows only the chosen group's recipes of the chosen tab.</summary>
        private static void Fill(ProductionPanel panel, Picker picker, List<Group> groups, string chosen, bool strip, int building,
                                 List<ProductionData> all, List<ProductionBar> bars, ScrollRect scroll, Color accent)
        {
            if (!groups.Any(g => g.Strips > 0))
            {
                strip = false; // nothing to take apart
            }
            List<Group> visible = groups.Where(g => g.Count(strip) > 0).ToList();
            if (chosen == null || visible.All(g => g.Key != chosen))
            {
                chosen = (visible.FirstOrDefault(g => g.IsUnlocked(strip) && g.Key != KitsKey) ?? visible[0]).Key;
            }
            Chosen[building] = chosen;
            Stripping[building] = strip;
            string picked = chosen;

            StyleTab(picker.FitTab, !strip, accent, () => Fill(panel, picker, groups, picked, false, building, all, bars, scroll, accent));
            StyleTab(picker.StripTab, strip, accent, () => Fill(panel, picker, groups, picked, true, building, all, bars, scroll, accent));
            picker.StripTab.Button.gameObject.SetActive(groups.Any(g => g.Strips > 0));

            for (int i = picker.Grid.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(picker.Grid.GetChild(i).gameObject);
            }
            Group selected = visible.First(g => g.Key == chosen);
            foreach (Group group in visible)
            {
                Group g = group;
                AddButton(picker, g, strip, g.Key == chosen, accent,
                          () => Fill(panel, picker, groups, g.Key, strip, building, all, bars, scroll, accent));
            }
            int rows = (visible.Count + Columns - 1) / Columns;
            float gridHeight = rows * Cell + (rows - 1) * Gap;
            picker.GridLayout.preferredHeight = gridHeight;
            picker.GridLayout.minHeight = gridHeight;
            // The panel's layout may not size its children: give the row its height outright, or it stays 0 tall
            // and the recipe list is drawn over it.
            float height = Pad * 2 + TabHeight + Gap + NameHeight + Gap + gridHeight;
            var rootRect = (RectTransform)picker.Root.transform;
            rootRect.sizeDelta = new Vector2(PanelWidth, height);
            LayoutElement rootSize = picker.Root.GetComponent<LayoutElement>();
            rootSize.minHeight = height;
            rootSize.preferredHeight = height;
            picker.Name.text = Caption(selected, strip);

            int shown = 0, currentAt = -1;
            foreach (ProductionBar bar in bars)
            {
                if (bar == null)
                {
                    continue;
                }
                string key = bar.ProductionData != null ? KeyOf(bar.ProductionData, all) : null;
                bool show = key == null || key == chosen && IsStrip(bar.ProductionData) == strip;
                bar.gameObject.SetActive(show);
                if (show)
                {
                    if (IsCurrent(bar))
                    {
                        currentAt = shown;
                    }
                    shown++;
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)scroll.content);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)panel.transform);
            if (!_reported)
            {
                _reported = true;
                Rect r = rootRect.rect;
                Plugin.Log.LogInfo($"Gunsmith screen: {visible.Count} of {groups.Count} gun groups, row {r.width:0}x{r.height:0} at {rootRect.anchoredPosition}, " +
                                   $"place {picker.Root.transform.GetSiblingIndex()} in the panel, {shown} of {bars.Count} recipes shown.");
            }
            float position = currentAt < 0 || shown == 0 ? 1f : 1f - (currentAt + 1f) / shown;
            scroll.verticalNormalizedPosition = position;
            if (panel.gameObject.activeInHierarchy)
            {
                panel.StartCoroutine(ScrollAfterLayout(scroll, position)); // after the game's own scroll fix
            }
        }

        private static bool _reported;

        private static Func<ProductionBar, bool> _isCurrent;

        private static bool IsCurrent(ProductionBar bar)
        {
            if (_isCurrent == null)
            {
                AccessTools.FieldRef<ProductionBar, bool> active = AccessTools.FieldRefAccess<ProductionBar, bool>("_isActive");
                _isCurrent = b => active(b);
            }
            return _isCurrent(bar);
        }

        private static IEnumerator ScrollAfterLayout(ScrollRect scroll, float position)
        {
            yield return new WaitForEndOfFrame();
            yield return null;
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = position;
            }
        }

        private static string Caption(Group g, bool strip)
        {
            int n = g.Count(strip);
            string count = strip ? (n == 1 ? "1 recipe to remove kits" : n + " recipes to remove kits")
                                 : (n == 1 ? "1 recipe" : n + " recipes");
            return g.IsUnlocked(strip) ? $"{g.Name}: {count}" : $"{g.Name}: {count}, not researched yet";
        }

        private static void StyleTab(Tab tab, bool selected, Color accent, Action onClick)
        {
            tab.Back.color = selected ? new Color(accent.r, accent.g, accent.b, 0.45f) : new Color(1f, 1f, 1f, 0.08f);
            tab.Text.color = selected ? Color.white : new Color(1f, 1f, 1f, 0.6f);
            tab.Button.onClick.RemoveAllListeners();
            if (!selected)
            {
                tab.Button.onClick.AddListener(() => onClick());
            }
        }

        // ------------------------------------------------------------ building the widgets

        private static Picker Build(ProductionPanel panel, ScrollRect scroll, TextMeshProUGUI label, List<ProductionBar> bars)
        {
            var root = new GameObject(PickerName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                                      typeof(VerticalLayoutGroup), typeof(LayoutElement));
            var rect = (RectTransform)root.transform;
            rect.SetParent(panel.transform, false);
            rect.sizeDelta = new Vector2(PanelWidth, 0f);

            // Dark, so the white caption and icons read on it (the recipe list's own backdrop came out light grey).
            Image backdrop = root.GetComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.35f);

            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(Pad, Pad, Pad, Pad);
            layout.spacing = Gap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            LayoutElement rootSize = root.GetComponent<LayoutElement>();
            rootSize.minWidth = PanelWidth;
            rootSize.preferredWidth = PanelWidth;

            var tabsObject = new GameObject("Tabs", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            tabsObject.transform.SetParent(rect, false);
            var tabs = tabsObject.GetComponent<HorizontalLayoutGroup>();
            tabs.spacing = Gap;
            tabs.childControlWidth = true;
            tabs.childControlHeight = true;
            tabs.childForceExpandWidth = true;
            tabs.childForceExpandHeight = true;
            LayoutElement tabsSize = tabsObject.GetComponent<LayoutElement>();
            tabsSize.minHeight = TabHeight;
            tabsSize.preferredHeight = TabHeight;
            Tab fitTab = AddTab(tabsObject.transform, FitTabText, label);
            Tab stripTab = AddTab(tabsObject.transform, StripTabText, label);

            var nameObject = new GameObject("Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            nameObject.transform.SetParent(rect, false);
            TextMeshProUGUI name = nameObject.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                name.font = label.font;
                name.fontSharedMaterial = label.fontSharedMaterial;
                name.color = label.color;
            }
            name.fontSize = 14f;
            name.alignment = TextAlignmentOptions.MidlineLeft;
            name.enableWordWrapping = false;
            name.overflowMode = TextOverflowModes.Ellipsis;
            name.raycastTarget = false;
            nameObject.GetComponent<LayoutElement>().preferredHeight = NameHeight;

            var gridObject = new GameObject("Guns", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
            gridObject.transform.SetParent(rect, false);
            var grid = gridObject.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(Cell, Cell);
            grid.spacing = new Vector2(Gap, Gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Columns;
            grid.childAlignment = TextAnchor.UpperLeft;

            return new Picker
            {
                Root = root,
                Name = name,
                Grid = (RectTransform)gridObject.transform,
                GridLayout = gridObject.GetComponent<LayoutElement>(),
                FitTab = fitTab,
                StripTab = stripTab,
            };
        }

        private static Tab AddTab(Transform parent, string text, TextMeshProUGUI label)
        {
            var tabObject = new GameObject(text, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            tabObject.transform.SetParent(parent, false);
            Image back = tabObject.GetComponent<Image>();
            Button button = tabObject.GetComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;

            var textObject = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var textRect = (RectTransform)textObject.transform;
            textRect.SetParent(tabObject.transform, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            TextMeshProUGUI tmp = textObject.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                tmp.font = label.font;
                tmp.fontSharedMaterial = label.fontSharedMaterial;
            }
            tmp.text = text.ToUpperInvariant(); // like the panel's own headings
            tmp.fontSize = 13f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.raycastTarget = false;
            return new Tab { Button = button, Back = back, Text = tmp };
        }

        private static void AddButton(Picker picker, Group group, bool strip, bool selected, Color accent, Action onClick)
        {
            var buttonObject = new GameObject(group.Key, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(EventTrigger));
            buttonObject.transform.SetParent(picker.Grid, false);
            Image back = buttonObject.GetComponent<Image>();
            back.color = selected ? new Color(accent.r, accent.g, accent.b, 0.45f) : new Color(1f, 1f, 1f, 0.08f);

            Color idle = back.color;
            Color hover = selected ? new Color(accent.r, accent.g, accent.b, 0.6f) : new Color(1f, 1f, 1f, 0.2f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None; // hover is drawn below, in the panel's colours
            button.onClick.AddListener(() => onClick());

            if (selected)
            {
                // A frame in the colour of the game's "current recipe" frame.
                AddEdge(buttonObject.transform, accent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f));
                AddEdge(buttonObject.transform, accent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 2f));
                AddEdge(buttonObject.transform, accent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(2f, 0f));
                AddEdge(buttonObject.transform, accent, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(2f, 0f));
            }

            var iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var iconRect = (RectTransform)iconObject.transform;
            iconRect.SetParent(buttonObject.transform, false);
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(3f, 3f);
            iconRect.offsetMax = new Vector2(-3f, -3f);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = group.Icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.color = group.Icon == null ? Color.clear : group.IsUnlocked(strip) ? Color.white : new Color(1f, 1f, 1f, 0.35f);

            // Hovering names the gun in the caption line; leaving shows the chosen one again.
            EventTrigger trigger = buttonObject.GetComponent<EventTrigger>();
            string chosenCaption = null;
            AddTrigger(trigger, EventTriggerType.PointerEnter, () =>
            {
                back.color = hover;
                chosenCaption = picker.Name.text;
                picker.Name.text = Caption(group, strip);
            });
            AddTrigger(trigger, EventTriggerType.PointerExit, () =>
            {
                if (back != null)
                {
                    back.color = idle;
                }
                if (chosenCaption != null && picker.Name != null)
                {
                    picker.Name.text = chosenCaption;
                }
            });
        }

        private static void AddEdge(Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            var edge = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)edge.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            Image image = edge.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }
    }
}
