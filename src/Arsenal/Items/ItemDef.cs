using BepInEx.Configuration;
using Gameplay.GameResources;

namespace Arsenal.Items
{
    /// <summary>
    /// Anything Arsenal adds as an item: a copy of a vanilla template item, with its own name,
    /// crafting recipe (placed in the building that crafts <see cref="EffectiveRecipeTemplate"/>)
    /// and unlock (the template recipe's unlock, or an Arsenal research).
    /// </summary>
    internal abstract class ItemDef
    {
        public string Key;          // config section + icon/sound folder name, e.g. "FireAxe"
        public string IdName;       // ResourceID enum member added by the patcher
        public ResourceID Template; // vanilla item to copy
        public string Name;
        public string Description;

        // Recipe
        public ResourceID RecipeTemplate = ResourceID.None; // item whose recipe (building, unlock, output) is copied; None = Template
        public string RecipeCost = "";   // "" = same cost as the template recipe
        public float RecipeTime = 1f;    // relative to the template recipe (vanilla times are worker-hours, so it scales with workers)
        public string Research;          // ResearchID name that unlocks the recipe; null = template recipe's unlock
        public string AltRecipeCost;     // optional second recipe for the same item (same building, time and unlock)

        // Runtime
        public ResourceID Id;
        public bool Available;
        public ResourceID EffectiveRecipeTemplate => RecipeTemplate == ResourceID.None ? Template : RecipeTemplate;
        public string TranslationKey => "Arsenal." + Key;
        public string ProductionId => "arsenal_prod_" + Key.ToLowerInvariant();

        public ConfigEntry<float> CfgRecipeTime;
        public ConfigEntry<string> CfgRecipeCost, CfgAltRecipeCost;
        public string AltProductionId => ProductionId + "_alt";
        public string StripProductionId => ProductionId + "_strip";

        protected abstract string SectionPrefix { get; }

        /// <summary>Puts the recipe and stat settings back to Arsenal's defaults (used once when the balance changes).</summary>
        public virtual void ResetBalance()
        {
            Reset(CfgRecipeCost);
            Reset(CfgRecipeTime);
            Reset(CfgAltRecipeCost);
        }

        protected static void Reset(ConfigEntryBase entry)
        {
            if (entry != null)
            {
                entry.BoxedValue = entry.DefaultValue;
            }
        }
        public string Section => SectionPrefix + Key;

        public virtual void Bind(ConfigFile config)
        {
            ResourceID recipe = EffectiveRecipeTemplate;
            CfgRecipeCost = config.Bind(Section, "CraftCost", RecipeCost,
                $"Crafting cost as 'res_metal:2,res_planks:1'. Leave empty to use the {recipe} recipe cost.");
            CfgRecipeTime = config.Bind(Section, "CraftTimeMultiplier", RecipeTime,
                $"Crafting time, relative to the {recipe} recipe. Like vanilla, the real time also depends on the workers.");
            if (!string.IsNullOrEmpty(AltRecipeCost))
            {
                CfgAltRecipeCost = config.Bind(Section, "AltCraftCost", AltRecipeCost,
                    "A second way to craft it, in the same building. Same format as CraftCost. Empty = no second recipe.");
            }
        }
    }

    /// <summary>A plain item (crafting component etc.), copied from a vanilla item.</summary>
    internal sealed class MaterialDef : ItemDef
    {
        protected override string SectionPrefix => "Item.";

        /// <summary>
        /// The resource list it goes in (top bar, storage panel), instead of the one holding its template: every Arsenal
        /// material is listed, shown even at 0 and counted with the Materials. Null = next to its template, like other items.
        /// </summary>
        public ResourcePanelData.ResourcesGroupType? PanelGroup = ResourcePanelData.ResourcesGroupType.Materials;
    }
}
