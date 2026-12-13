using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using Data.Building;
using Gameplay.GameResources;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arsenal.Kit
{
    /// <summary>
    /// The Gunsmith: a building of its own (a copy of the arms factory) that fits kits to guns. The arms factory keeps
    /// the plain guns made from raw materials; every recipe that uses a gun or a kit, the kits themselves and the strip
    /// recipes move here. Under the hood it's a normal production building; its garage screen is Kit.GunsmithScreen.
    /// </summary>
    internal static class Gunsmith
    {
        public const string Id = "bld_arsenal_gunsmith";
        public const string SourceId = "bld_arms_factory";

        /// <summary>Recipes that left the arms factory: an arms factory saved while making one makes nothing now.</summary>
        public static readonly HashSet<string> Moved = new HashSet<string>();

        public static PlaceableObjectDraft Draft { get; private set; }

        private static ConfigEntry<bool> _enabled;
        private static ConfigEntry<string> _research;
        private static ConfigEntry<bool> _dumpUi;

        public static bool Enabled => _enabled == null || _enabled.Value;

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Gunsmith", "Enabled", true,
                "A Gunsmith building fits kits to guns. The arms factory keeps the plain guns; kits, every kit-built gun and " +
                "the strip recipes move to the Gunsmith. Off: everything stays in the arms factory. Takes effect on restart.");
            _research = config.Bind("Gunsmith", "UnlockedBy", "Suppressors",
                "The Arsenal research that unlocks the Gunsmith (its Key: Suppressors, Optics, Gunsmithing...).");
            _dumpUi = config.Bind("Gunsmith", "DumpScreenLayout", false,
                "Writes BepInEx/Arsenal_ui_dump.txt once per launch: the layout of the game's vehicle-modification and " +
                "production screens. For mod development only.");
        }

        /// <summary>Called once the game's building data is ready, after Arsenal's recipes are added.</summary>
        public static void Create(BuildingsDatas buildings)
        {
            if (!Enabled || buildings == null)
            {
                return;
            }
            List<PlaceableObjectDraft> all = Reflect.Get<List<PlaceableObjectDraft>>(buildings, "allBuildingsDatas");
            PlaceableObjectDraft source = all.FirstOrDefault(d => d != null && d.Id == SourceId);
            if (source?.ProductionsData?.productions == null)
            {
                Plugin.Log.LogWarning($"Gunsmith: no {SourceId}, so there's no Gunsmith and recipes stay where they are.");
                return;
            }
            PlaceableObjectDraft existing = all.FirstOrDefault(d => d != null && d.Id == Id);
            if (existing != null)
            {
                Draft = existing; // the building data outlives a scene: it's already set up
                MoveRecipes(source, existing);
                return;
            }

            PlaceableObjectDraft draft = Object.Instantiate(source);
            draft.name = Id;
            Reflect.Set(draft, "id", Id);
            ProductionsData productions = Reflect.ShallowClone(source.ProductionsData);
            productions.productions = new List<ProductionData>();
            Reflect.Set(draft, "productionsData", productions);
            Reflect.Set(draft, "_tooltipDescriptionTranslationKey", DescriptionKey);
            // Its own art if there is any (icons/Gunsmith.png: menu and map icon; icons/Gunsmith_concept.png: the picture),
            // else the arms factory's.
            Sprite icon = Items.ItemRegistry.LoadIcon("Gunsmith");
            if (icon != null)
            {
                Reflect.Set(draft, "poiSprite", icon);
            }
            Sprite concept = Items.ItemRegistry.LoadIcon("Gunsmith_concept");
            if (concept != null)
            {
                Reflect.Set(draft, "conceptSprite", concept);
            }

            int moved = MoveRecipes(source, draft);
            if (moved == 0)
            {
                Object.Destroy(draft);
                Plugin.Log.LogWarning("Gunsmith: no recipes to move, so there's no Gunsmith.");
                return;
            }

            all.Insert(all.IndexOf(source) + 1, draft);
            foreach (BuildingMenu.BuildingMenuSection section in buildings.BuildingMenuSections)
            {
                List<PlaceableObjectDraft> listed = Reflect.Get<List<PlaceableObjectDraft>>(section, "placeableObjects");
                int at = listed?.IndexOf(source) ?? -1;
                if (at >= 0 && !listed.Contains(draft))
                {
                    listed.Insert(at + 1, draft);
                }
            }

            Items.ItemRegistry.Texts["Code.buildings_" + Id + "_name"] = "Gunsmith";
            Items.ItemRegistry.Texts[DescriptionKey] =
                "Fits kits to guns: suppressors, red dots, grips, bayonets, scopes and bipods. Makes the kits too, and " +
                "strips guns back down. The arms factory keeps making the plain guns.";
            Items.ItemRegistry.Texts["Code.buildings_" + Id + "_description"] = Items.ItemRegistry.Texts[DescriptionKey]; // the building menu's tooltip
            Items.ItemRegistry.UnlockResearch[Id] = _research?.Value ?? "Suppressors";
            Items.ItemRegistry.UnlockAlias[Id] = SourceId; // with that research unknown, it opens with the arms factory
            AccessTools.Method(typeof(PlaceableObjectDraft), "MyInit")?.Invoke(draft, null); // reads its name
            Draft = draft;
            Plugin.Log.LogInfo($"Gunsmith: added, with {moved} recipes moved from the arms factory " +
                               $"({source.ProductionsData.productions.Count} stay there).");
        }

        private static string DescriptionKey => "Code.buildings_" + Id + "_tooltip";

        /// <summary>Moves every recipe that uses a gun or a kit, or makes a kit, from the arms factory to the Gunsmith.</summary>
        private static int MoveRecipes(PlaceableObjectDraft source, PlaceableObjectDraft gunsmith)
        {
            List<ProductionData> from = source.ProductionsData.productions;
            List<ProductionData> to = gunsmith.ProductionsData.productions;
            ProductionData nothing = from.Count > 0 && IsNothing(from[from.Count - 1]) ? from[from.Count - 1] : null;
            if (to.Count > 0 && IsNothing(to[to.Count - 1]))
            {
                to.RemoveAt(to.Count - 1);
            }
            int moved = 0;
            for (int i = 0; i < from.Count; i++)
            {
                ProductionData production = from[i];
                if (production == nothing || !BelongsToGunsmith(production))
                {
                    continue;
                }
                from.RemoveAt(i--);
                if (!to.Any(p => p.Id == production.Id))
                {
                    to.Add(production);
                }
                Moved.Add(production.Id);
                moved++;
            }
            if (nothing != null)
            {
                to.Add(Reflect.ShallowClone(nothing)); // "make nothing" is the last entry of a list
            }
            return moved;
        }

        /// <summary>The recipe in <paramref name="productions"/> that makes the gun the moved recipe starts from.</summary>
        public static ProductionData PlainGunFor(string movedId, List<ProductionData> productions)
        {
            ProductionData moved = Draft?.ProductionsData?.productions?.FirstOrDefault(p => p.Id == movedId);
            ProductionDataPart gun = moved?.cost?.FirstOrDefault(p => p.type.ToString().StartsWith("eq_", StringComparison.Ordinal));
            if (gun == null || productions == null)
            {
                return null;
            }
            return productions.FirstOrDefault(p => p.profit != null && p.profit.Any(x => x.type == gun.type)
                                                   && SaveHandler.SaveData.ContentStateController.IsContentUnlocked(p.Id));
        }

        private static bool IsNothing(ProductionData production) => production.profit == null || production.profit.Count == 0;

        private static bool BelongsToGunsmith(ProductionData production)
        {
            bool usesKitOrGun = production.cost != null && production.cost.Any(p => IsGunOrKit(p.type));
            bool makesKit = production.profit != null && production.profit.Any(p => IsKit(p.type));
            return usesKitOrGun || makesKit;
        }

        private static bool IsKit(ResourceID id) => id.ToString().StartsWith("res_arsenal_", StringComparison.Ordinal);

        private static bool IsGunOrKit(ResourceID id) => IsKit(id) || id.ToString().StartsWith("eq_", StringComparison.Ordinal);

        // ------------------------------------------------------------ screen layout dump (to build the Gunsmith screen)

        private static bool _dumped;

        public static void TryDumpUi()
        {
            if (_dumped || _dumpUi == null || !_dumpUi.Value)
            {
                return;
            }
            var targets = new List<Component>();
            targets.AddRange(Resources.FindObjectsOfTypeAll<UI.InfoPanels.CarModificationPanel>().Where(InScene));
            targets.AddRange(Resources.FindObjectsOfTypeAll<UI.InfoPanels.NestedUIElements.ProductionPanel>().Where(InScene));
            if (targets.Count == 0)
            {
                return; // the panels aren't loaded yet
            }
            _dumped = true;
            var text = new StringBuilder();
            foreach (Component target in targets)
            {
                text.AppendLine($"===== {target.GetType().FullName} on {Path(target.transform)}");
                Dump(target.transform, 0, text);
            }
            string file = System.IO.Path.Combine(Paths.BepInExRootPath, "Arsenal_ui_dump.txt");
            File.WriteAllText(file, text.ToString());
            Plugin.Log.LogInfo($"Gunsmith: wrote the screen layout of {targets.Count} panel(s) to {file}.");
        }

        private static bool InScene(Component c) => c != null && c.gameObject.scene.IsValid();

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

        private static void Dump(Transform t, int depth, StringBuilder text)
        {
            if (depth > 14)
            {
                return;
            }
            var line = new StringBuilder();
            line.Append(' ', depth * 2).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (off)");
            if (t is RectTransform rect)
            {
                line.Append($" [{rect.rect.width:0}x{rect.rect.height:0} anchor {rect.anchorMin.x:0.##},{rect.anchorMin.y:0.##}-{rect.anchorMax.x:0.##},{rect.anchorMax.y:0.##}]");
            }
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform)
                {
                    continue;
                }
                line.Append(' ').Append(c.GetType().Name);
                switch (c)
                {
                    case TMPro.TMP_Text tmp:
                        line.Append($"(\"{Short(tmp.text)}\" {tmp.fontSize:0})");
                        break;
                    case UnityEngine.UI.Image image when image.sprite != null:
                        line.Append($"({image.sprite.name})");
                        break;
                }
            }
            text.AppendLine(line.ToString());
            foreach (Transform child in t)
            {
                Dump(child, depth + 1, text);
            }
        }

        private static string Short(string s) => s == null ? "" : (s.Length > 40 ? s.Substring(0, 40) + "…" : s).Replace("\n", " ");
    }
}
