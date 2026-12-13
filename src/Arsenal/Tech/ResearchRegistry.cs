using System;
using System.Collections.Generic;
using System.Linq;
using Arsenal.Items;
using EventsSystem.Actions;
using Gameplay.Research;
using JutsuGamesConfig.Runtime;
using Object = UnityEngine.Object;

namespace Arsenal.Tech
{
    /// <summary>
    /// Adds Arsenal's research nodes to the game's research tree. Each node is a copy of the vanilla
    /// research that unlocks <see cref="ResearchDef.ParentUnlocksContent"/>, attached as its child,
    /// so it shows in the tree, saves with the game and unlocks when its parent is completed.
    /// </summary>
    internal static class ResearchRegistry
    {
        private static readonly Dictionary<ResearchID, ResearchData> Created = new Dictionary<ResearchID, ResearchData>();

        /// <summary>Arsenal nodes with prerequisites beyond their tree parent (<see cref="ResearchDef.AlsoNeeds"/>), and that parent.</summary>
        private static readonly Dictionary<ResearchID, ResearchDef> Gated = new Dictionary<ResearchID, ResearchDef>();
        private static readonly Dictionary<ResearchID, ResearchID> TreeParents = new Dictionary<ResearchID, ResearchID>();

        /// <summary>The live controller, captured when a game scene builds it.</summary>
        private static ResearchController _controller;

        public static void Init()
        {
            foreach (ResearchDef def in Definitions.Researches)
            {
                if (!Enum.TryParse(def.IdName, out ResearchID id) || !Enum.IsDefined(typeof(ResearchID), id))
                {
                    Plugin.Log.LogError($"Research ID '{def.IdName}' is missing from the game. Is Arsenal.Patcher.dll in BepInEx/patchers?");
                    continue;
                }
                def.Id = id;
                ItemRegistry.Texts[def.NameKey] = def.Name;
                ItemRegistry.Texts[def.DescriptionKey] = def.Description;
            }
        }

        /// <summary>
        /// Whether the named Arsenal research is completed. False (with <paramref name="known"/> false)
        /// when the research isn't in this game, e.g. its parent couldn't be found.
        /// </summary>
        public static bool IsCompleted(string idName, out bool known)
        {
            known = false;
            ResearchDef def = Definitions.Researches.FirstOrDefault(r => r.IdName == idName);
            ResearchID id;
            if (def != null && def.Available)
            {
                id = def.Id;
            }
            else if (def != null || !System.Enum.TryParse(idName, out id))   // or a vanilla research, e.g. tech_tool_factory
            {
                return false;
            }
            if (_controller == null)
            {
                return false;
            }
            Research research = _controller.Researches.FirstOrDefault(r => r.GetID() == id);
            if (research == null)
            {
                return false;
            }
            known = true;
            if (research.ResearchState != ResearchStates.completed && idName == ArsenalIds.OpticsResearch)
            {
                // Saves from before Optics existed: Gunsmithing covered its kits, so keep them unlocked.
                return IsCompleted(ArsenalIds.GunsmithingResearch, out _);
            }
            return research.ResearchState == ResearchStates.completed;
        }

        /// <summary>
        /// Whether a research has to stay locked although its tree parent is done: an Arsenal one still missing one of
        /// its other prerequisites. Prerequisites not in this game don't hold it back.
        /// </summary>
        public static bool HeldBack(ResearchID id)
        {
            if (!Gated.TryGetValue(id, out ResearchDef def))
            {
                return false;
            }
            foreach (string need in def.AlsoNeeds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!IsCompleted(need.Trim(), out bool known) && known)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A research was completed: unlock the Arsenal ones that were only waiting for it.</summary>
        public static void OnCompleted(ResearchController controller, ResearchID done)
        {
            if (Gated.Count == 0 || controller == null)
            {
                return;
            }
            string name = done.ToString();
            foreach (KeyValuePair<ResearchID, ResearchDef> pair in Gated)
            {
                if (!pair.Value.AlsoNeeds.Split(',').Any(n => n.Trim() == name))
                {
                    continue;
                }
                Research research = controller.Researches.FirstOrDefault(r => r.GetID() == pair.Key);
                if (research == null || research.ResearchState != ResearchStates.locked
                    || !TreeParents.TryGetValue(pair.Key, out ResearchID parent) || !controller.IsResearchCompleted(parent)
                    || HeldBack(pair.Key))
                {
                    continue;
                }
                controller.SetResearchState(pair.Key, ResearchStates.unlocked);
            }
        }

        public static bool TryGetResearchId(string idName, out ResearchID id)
        {
            ResearchDef def = Definitions.Researches.FirstOrDefault(r => r.IdName == idName && r.Available);
            id = def?.Id ?? ResearchID.none;
            return def != null;
        }

        /// <summary>Called before the controller builds its research list from the containers.</summary>
        public static void Inject(ResearchController controller)
        {
            _controller = controller;
            var container = Reflect.Get<ResearchDataContainer>(controller, "_researchDataContainer");
            var types = Reflect.Get<ResearchTypeDataContainer>(controller, "_researchTypeDataContainer");
            if (container == null || types == null)
            {
                return;
            }

            List<ResearchData> all = Reflect.Get<ResearchData[]>(container, "researchDatas").ToList();
            Dictionary<ResearchData, int> depths = Depths(types);
            var config = Configs.GetConfig<ResearchConfig>();
            if (_maxWidth <= 0)
            {
                // The widest category the game itself has: the panel fits that many columns, so a category made wider
                // than it by our nodes runs off the screen.
                _maxWidth = types.ResearchTypes.Where(t => t?.RootResearchData != null).Select(t => Width(t.RootResearchData)).DefaultIfEmpty(0).Max();
                Plugin.Log.LogInfo($"Research tree: the widest category is {_maxWidth} columns.");
            }
            int added = 0;

            foreach (ResearchDef def in Definitions.Researches)
            {
                if (def.Id == ResearchID.none)
                {
                    continue;
                }
                if (all.Any(r => r != null && r.Research == def.Id))
                {
                    def.Available = true;
                    continue;
                }

                ResearchData parent = FindParent(all, depths, config, def, _maxWidth);
                if (parent == null && _maxWidth > 0)
                {
                    parent = FindParent(all, depths, config, def, 0);
                    if (parent != null)
                    {
                        Plugin.Log.LogWarning($"{def.Key}: no place keeps its category within {_maxWidth} columns; it goes after " +
                                              $"'{parent.Research}' and that category may run off the panel.");
                    }
                }
                if (parent == null)
                {
                    Plugin.Log.LogWarning($"{def.Key}: no research unlocks '{def.ParentUnlocksContent}', so the research can't be added. " +
                                          "Its items follow their base recipe's unlock instead.");
                    continue;
                }

                if (!Created.TryGetValue(def.Id, out ResearchData data) || data == null)
                {
                    data = Create(def, parent);
                    Created[def.Id] = data;
                }
                if (!parent.ChildrenResearches.Contains(data))
                {
                    parent.ChildrenResearches.Add(data);
                }
                TreeParents[def.Id] = parent.Research;
                if (!string.IsNullOrEmpty(def.AlsoNeeds))
                {
                    Gated[def.Id] = def;
                }
                // Our own nodes count too: the tree view has a fixed number of levels, and a node below the last one
                // breaks the whole tree's drawing.
                if (depths.TryGetValue(parent, out int parentDepth))
                {
                    depths[data] = parentDepth + 1;
                }
                all.Add(data);
                def.Available = true;
                added++;
                Plugin.Log.LogInfo($"Research '{def.Name}' added after '{parent.Research}'.");
            }

            if (added > 0)
            {
                Reflect.Set(container, "researchDatas", all.ToArray());
            }
            ReplaceWeaponResearchIcons(all);
        }

        public static BepInEx.Configuration.ConfigEntry<bool> CfgWeaponResearchArt;

        /// <summary>Vanilla gun recipe -> Arsenal icon (icons/<key>.png) for the research that unlocks it.</summary>
        private static readonly Dictionary<string, string> WeaponResearchArt = new Dictionary<string, string>
        {
            { "prod_pistol", "Pistol" },
            { "prod_sniper_rifle", "SniperRifle" },
            { "prod_hcal", "HeavyMG" },
        };

        private static bool _loggedWeaponResearch;

        /// <summary>
        /// The game's own weapon researches show Arsenal's art for their gun, like Arsenal's researches do. Only researches
        /// that unlock no building (the arms factory's own research keeps its icon).
        /// </summary>
        private static void ReplaceWeaponResearchIcons(List<ResearchData> all)
        {
            if (CfgWeaponResearchArt != null && !CfgWeaponResearchArt.Value)
            {
                return;
            }
            foreach (ResearchData data in all)
            {
                List<string> unlocks = data?.ActionsOnComplete?
                    .Where(a => a != null && a.actionType == ActionType.UnlockContentId && !string.IsNullOrEmpty(a.contentIdToChange))
                    .Select(a => a.contentIdToChange).ToList();
                if (unlocks == null || unlocks.Count == 0 || unlocks.Any(u => u.StartsWith("bld_")))
                {
                    continue;
                }
                string key = unlocks.Select(u => WeaponResearchArt.TryGetValue(u, out string k) ? k : null).FirstOrDefault(k => k != null);
                UnityEngine.Sprite icon = key != null ? Icon(key, null, null) : null;
                if (icon != null && Reflect.Get<UnityEngine.Sprite>(data, "iconSprite") != icon)
                {
                    Reflect.Set(data, "iconSprite", icon);
                    Plugin.Log.LogInfo($"Research '{data.Research}' shows Arsenal's {key} icon.");
                }
            }
            if (!_loggedWeaponResearch)
            {
                // What else could get art: the game's weapon researches and what they unlock.
                _loggedWeaponResearch = true;
                foreach (ResearchData data in all.Where(r => r != null && r.Research.ToString().StartsWith("tech_") &&
                                                             r.ActionsOnComplete != null &&
                                                             r.ActionsOnComplete.Any(a => a != null && a.contentIdToChange != null &&
                                                                 (a.contentIdToChange.StartsWith("prod_") || a.contentIdToChange.StartsWith("eq_")))))
                {
                    string list = string.Join(", ", data.ActionsOnComplete.Where(a => a?.contentIdToChange != null).Select(a => a.contentIdToChange));
                    Plugin.Log.LogInfo($"Research '{data.Research}' unlocks: {list}");
                }
            }
        }

        private static ResearchData Create(ResearchDef def, ResearchData parent)
        {
            ResearchData data = Object.Instantiate(parent);
            data.name = def.IdName;
            data.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset;
            Reflect.Set(data, "research", def.Id);
            Reflect.Set(data, "nameTranslationKey", def.NameKey);
            Reflect.Set(data, "descriptionTranslationKey", def.DescriptionKey);
            Reflect.Set(data, "descriptionKeyToValues", null);
            Reflect.Set(data, "isLooped", false);
            Reflect.Set(data, "unlockedBonus", ResearchBonusID.none);
            Reflect.Set(data, "productionTimeModifierContentId", "");
            Reflect.Set(data, "productionModifierContentId", null);
            Reflect.Set(data, "initialState", ResearchStates.locked);
            Reflect.Set(data, "idEventOnComplete", "");
            Reflect.Set(data, "actionsOnComplete", new List<ActionDraft>());
            Reflect.Set(data, "childrenResearches", new List<ResearchData>());

            Reflect.Set(data, "advancedResearchTimes", false);
            Reflect.Set(data, "totalResearchTime", Reflect.Get<float>(parent, "totalResearchTime") * def.CfgTime.Value);
            Reflect.Set(data, "advancedScientificMaterialsCosts", false);
            int cost = Reflect.Get<int>(parent, "neededScientificMaterials");
            Reflect.Set(data, "neededScientificMaterials", (int)Math.Round(cost * def.CfgCost.Value));
            UnityEngine.Sprite icon = Icon(def.Icon, null, def);
            if (icon != null)
            {
                Reflect.Set(data, "iconSprite", icon);
            }
            // The research panel's picture (1024x512, like the game's): icons/research/<Key>.png, else the parent's.
            UnityEngine.Sprite picture = Icon(def.Key, "research", null);
            if (picture != null)
            {
                Reflect.Set(data, "pictureSprite", picture);
            }
            return data;
        }

        private static readonly Dictionary<string, UnityEngine.Sprite> Icons = new Dictionary<string, UnityEngine.Sprite>();

        /// <summary>
        /// icons/[folder/]key.png, loaded once and kept for later scenes; null keeps the parent research's.
        /// A missing file is reported only when <paramref name="warnFor"/> is given.
        /// </summary>
        private static UnityEngine.Sprite Icon(string key, string folder, ResearchDef warnFor)
        {
            if (string.IsNullOrEmpty(key))
            {
                return null;
            }
            string cacheKey = folder + "/" + key;
            if (!Icons.TryGetValue(cacheKey, out UnityEngine.Sprite sprite) || sprite == null)
            {
                sprite = Items.ItemRegistry.LoadIcon(key, folder);
                if (sprite != null)
                {
                    sprite.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset;
                    sprite.texture.hideFlags = UnityEngine.HideFlags.DontUnloadUnusedAsset;
                }
                else if (warnFor != null)
                {
                    Plugin.Log.LogWarning($"Research '{warnFor.Name}': icons/{key}.png not found, it keeps its parent's icon.");
                }
                Icons[cacheKey] = sprite;
            }
            return sprite;
        }

        /// <summary>
        /// The research that unlocks the parent content, or the nearest ancestor of it with room for
        /// another child (the tree view has a fixed number of slots per level).
        /// </summary>
        private static int _maxWidth;

        /// <summary>Columns a (sub)tree takes in the tree view: its number of leaves.</summary>
        private static int Width(ResearchData node, int guard = 0)
        {
            if (node == null || guard > 16 || node.ChildrenResearches == null || node.ChildrenResearches.Count == 0)
            {
                return 1;
            }
            return Math.Max(1, node.ChildrenResearches.Sum(c => Width(c, guard + 1)));
        }

        /// <summary>The category root above <paramref name="node"/>.</summary>
        private static ResearchData Root(List<ResearchData> all, ResearchData node)
        {
            for (int i = 0; i < 16; i++)
            {
                ResearchData up = all.FirstOrDefault(r => r != null && r.ChildrenResearches != null && r.ChildrenResearches.Contains(node));
                if (up == null)
                {
                    return node;
                }
                node = up;
            }
            return node;
        }

        private static ResearchData FindParent(List<ResearchData> all, Dictionary<ResearchData, int> depths, ResearchConfig config, ResearchDef def, int maxWidth)
        {
            foreach (string content in (def.ParentUnlocksContent ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string id = content.Trim();
                ResearchData unlocker;
                if (id.StartsWith("research:"))
                {
                    // "research:<ResearchID name>": directly after that research (e.g. another Arsenal one)
                    string name = id.Substring("research:".Length);
                    unlocker = all.FirstOrDefault(r => r != null && r.Research.ToString() == name);
                }
                else
                {
                    unlocker = all.FirstOrDefault(r => r != null && r.ActionsOnComplete != null && r.ActionsOnComplete.Any(a =>
                        a != null && a.actionType == ActionType.UnlockContentId && a.contentIdToChange == id));
                }

                for (ResearchData candidate = unlocker; candidate != null; candidate = all.FirstOrDefault(r => r != null && r.ChildrenResearches.Contains(candidate)))
                {
                    bool roomForChild = config == null || candidate.ChildrenResearches.Count < config.maxNumberOfChildren;
                    bool roomBelow = config == null || !depths.TryGetValue(candidate, out int depth) || depth + 1 < config.maxTreeDepth;
                    // A first child takes its parent's column; any further child adds one to the category's width.
                    bool roomBeside = maxWidth <= 0 || candidate.ChildrenResearches.Count == 0
                                      || Width(Root(all, candidate)) + 1 <= maxWidth;
                    if (roomForChild && roomBelow && roomBeside)
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }

        private static Dictionary<ResearchData, int> Depths(ResearchTypeDataContainer types)
        {
            var depths = new Dictionary<ResearchData, int>();
            foreach (ResearchTypeData type in types.ResearchTypes)
            {
                Walk(type?.RootResearchData, 0, depths);
            }
            return depths;
        }

        private static void Walk(ResearchData node, int depth, Dictionary<ResearchData, int> depths)
        {
            if (node == null || depths.ContainsKey(node))
            {
                return;
            }
            depths[node] = depth;
            foreach (ResearchData child in node.ChildrenResearches)
            {
                Walk(child, depth + 1, depths);
            }
        }
    }
}
