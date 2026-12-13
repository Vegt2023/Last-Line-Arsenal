using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using Mono.Cecil;

namespace Arsenal.Patcher
{
    /// <summary>
    /// BepInEx preloader patcher: adds Arsenal's IDs as real members of the game's enums
    /// (ResourceID for items, ResearchID for research) before Ifz.dll is loaded. Real members
    /// (rather than casted numbers) are needed because the game fills dictionaries from
    /// Enum.GetValues and saves these values by name.
    /// </summary>
    public static class ArsenalPatcher
    {
        private static readonly ManualLogSource Log = Logger.CreateLogSource("Arsenal.Patcher");

        public static IEnumerable<string> TargetDLLs { get; } = new[] { "Ifz.dll" };

        public static void Patch(AssemblyDefinition assembly)
        {
            foreach (IGrouping<string, IdEntry> group in ArsenalIds.All.GroupBy(e => e.EnumType))
            {
                AddMembers(assembly, group.Key, group.ToList());
            }
        }

        private static void AddMembers(AssemblyDefinition assembly, string enumTypeName, List<IdEntry> entries)
        {
            TypeDefinition enumType = assembly.MainModule.GetType(enumTypeName);
            if (enumType == null || !enumType.IsEnum)
            {
                Log.LogError($"Could not find enum {enumTypeName}; Arsenal content that needs it will not work.");
                return;
            }

            var usedNames = new HashSet<string>(enumType.Fields.Select(f => f.Name));
            var usedValues = new HashSet<int>(enumType.Fields
                .Where(f => f.HasConstant && f.Constant is int)
                .Select(f => (int)f.Constant));

            int added = 0;
            foreach (IdEntry entry in entries)
            {
                if (usedNames.Contains(entry.Name))
                {
                    continue;
                }
                if (usedValues.Contains(entry.Value))
                {
                    Log.LogError($"{enumTypeName} value {entry.Value} is already taken; skipping {entry.Name}.");
                    continue;
                }

                var field = new FieldDefinition(
                    entry.Name,
                    FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault,
                    enumType)
                {
                    Constant = entry.Value
                };
                enumType.Fields.Add(field);
                usedNames.Add(entry.Name);
                usedValues.Add(entry.Value);
                added++;
            }

            Log.LogInfo($"Added {added} IDs to {enumTypeName}.");
        }
    }
}
