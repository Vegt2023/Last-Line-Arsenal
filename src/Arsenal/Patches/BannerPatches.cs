using System.Collections.Generic;
using Arsenal.Items;
using BepInEx.Configuration;
using Gameplay.Units.Icons;
using HarmonyLib;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace Arsenal.Patches
{
    /// <summary>
    /// The squad banner and the squad's map pointer show the weapon icon at about 40 px. The game's icons are
    /// solid, chunky shapes that survive that; Arsenal's carry fine inner lines that blur into grey there.
    /// Show a copy cut out of the full-size art without the stock, so the gun shows bigger, and drawn bolder
    /// (icons/banner/Key.png, made by tools/make_icons.py) in those two places only.
    /// </summary>
    [HarmonyPatch]
    internal static class BannerPatches
    {
        public static ConfigEntry<bool> CfgBold;
        private static bool _logged;

        private static readonly AccessTools.FieldRef<SquadLabel, Image> LabelIcon =
            AccessTools.FieldRefAccess<SquadLabel, Image>("weaponIcon");
        private static readonly AccessTools.FieldRef<HumanPointer, SpriteRenderer> PointerIcon =
            AccessTools.FieldRefAccess<HumanPointer, SpriteRenderer>("weaponIcon");

        // Arsenal icon -> its banner copy (null when there is none).
        private static readonly Dictionary<Sprite, Sprite> Bold = new Dictionary<Sprite, Sprite>();

        public static void Bind(ConfigFile config)
        {
            CfgBold = config.Bind("Interface", "BoldBannerIcons", true,
                "On the squad banner and map pointer, draw Arsenal weapons with a bolder, solid icon that reads at small size.");
        }

        // The game's SetWeaponIcon is a one-line method that Mono's compiler copies into its callers, so a hook on it
        // alone mostly never runs. The banner is also checked each frame (one dictionary lookup) and the pointer on
        // every update, which can't be skipped that way.
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SquadLabel), "SetWeaponIcon")]
        private static void LabelSet(SquadLabel __instance) => Label(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SquadLabel), "Update")]
        private static void LabelEachFrame(SquadLabel __instance)
        {
            Image icon = LabelIcon(__instance);
            if (icon != null && icon.sprite != null && icon.sprite.texture != null && icon.sprite.texture.name.StartsWith("Arsenal_"))
            {
                Label(__instance);
            }
        }

        private static void Label(SquadLabel __instance)
        {
            Image icon = LabelIcon(__instance);
            if (icon != null)
            {
                icon.sprite = Swap(icon.sprite);
                icon.preserveAspect = true; // the cut-outs aren't square
                LogLayout(icon.rectTransform);
            }
        }

        /// <summary>Once per session: where the weapon icon sits on the banner, to tune its size.</summary>
        private static void LogLayout(RectTransform icon)
        {
            if (_logged || !Arsenal.Debug.TestSpawner.Debug)
            {
                return;
            }
            _logged = true;
            var lines = new List<string> { $"Banner weapon icon: {Describe(icon)}" };
            Transform parent = icon.parent;
            for (int up = 0; parent != null && up < 3; up++, parent = parent.parent)
            {
                lines.Add($"  parent {up}: {Describe(parent as RectTransform)}"
                          + (parent.GetComponent<LayoutGroup>() != null ? $" [{parent.GetComponent<LayoutGroup>().GetType().Name}]" : ""));
                foreach (RectTransform child in parent)
                {
                    lines.Add($"    child: {Describe(child)}");
                }
            }
            Plugin.Log.LogInfo(string.Join("\n", lines));
        }

        private static string Describe(RectTransform rect)
        {
            if (rect == null)
            {
                return "(none)";
            }
            return $"'{rect.name}' active={rect.gameObject.activeSelf} size={rect.rect.size} pos={rect.anchoredPosition} "
                   + $"anchors={rect.anchorMin}-{rect.anchorMax} pivot={rect.pivot} scale={rect.localScale}";
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(HumanPointer), nameof(HumanPointer.SetWeaponIcon))]
        private static void PointerSet(HumanPointer __instance) => Pointer(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(HumanPointer), nameof(HumanPointer.UpdateState))]
        private static void PointerUpdated(HumanPointer __instance) => Pointer(__instance);

        private static void Pointer(HumanPointer __instance)
        {
            SpriteRenderer icon = PointerIcon(__instance);
            if (icon != null)
            {
                icon.sprite = Swap(icon.sprite);
            }
        }

        private static Sprite Swap(Sprite sprite)
        {
            if (sprite == null || CfgBold == null || !CfgBold.Value)
            {
                return sprite;
            }
            if (Bold.TryGetValue(sprite, out Sprite bold))
            {
                return bold != null ? bold : sprite;
            }
            // Arsenal's own icons (and the game's sniper rifle, when it wears Arsenal art) load as "Arsenal_<Key>".
            string name = sprite.texture != null ? sprite.texture.name : null;
            if (name == null || !name.StartsWith("Arsenal_"))
            {
                return sprite;
            }
            bold = ItemRegistry.LoadIcon(name.Substring("Arsenal_".Length), "banner");
            if (bold != null)
            {
                bold.texture.name = "ArsenalBanner_" + name.Substring("Arsenal_".Length);
            }
            Bold[sprite] = bold;
            return bold != null ? bold : sprite;
        }
    }
}
