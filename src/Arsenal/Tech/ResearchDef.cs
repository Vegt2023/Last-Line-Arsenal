using BepInEx.Configuration;
using Gameplay.Research;

namespace Arsenal.Tech
{
    /// <summary>
    /// A new research node, copied from the vanilla research that unlocks <see cref="ParentUnlocksContent"/>
    /// and attached to the tree as that research's child.
    /// </summary>
    internal sealed class ResearchDef
    {
        public string Key;
        public string IdName;                 // ResearchID enum member added by the patcher
        public string Name;
        public string Description;
        public string ParentUnlocksContent;   // vanilla content id (e.g. a recipe id) whose research becomes the parent; comma-separated = fallbacks in order
        public string AlsoNeeds;              // research ID names (Arsenal or vanilla), comma-separated, that must be completed too: the tree shows one parent only
        public string Icon;                   // icons/<Icon>.png replaces the icon copied from the parent research (tree, top bar, tooltips)
        public float Time = 1f;               // relative to the parent research
        public float Cost = 1f;               // scientific materials, relative to the parent research

        public ResearchID Id;
        public bool Available;
        public string NameKey => "Arsenal.Research." + Key;
        public string DescriptionKey => NameKey + "_description";

        public ConfigEntry<float> CfgTime, CfgCost;

        public void Bind(ConfigFile config)
        {
            string section = "Research." + Key;
            CfgTime = config.Bind(section, "ResearchTimeMultiplier", Time, "Research time, relative to the research it follows.");
            CfgCost = config.Bind(section, "ResearchCostMultiplier", Cost, "Scientific materials needed, relative to the research it follows.");
        }
    }
}
