using System.Collections.Generic;
using System.Reflection;
using Animations;
using Arsenal.Items;
using Gameplay.GameResources;
using Gameplay.Units.Characters;
using HarmonyLib;
using Language;

namespace Arsenal.Patches
{
    /// <summary>Supplies names and descriptions for Arsenal items.</summary>
    [HarmonyPatch(typeof(LEManager), nameof(LEManager.Get), typeof(string), typeof(bool))]
    internal static class TranslationPatch
    {
        private static bool Prefix(string __0, ref string __result)
        {
            if (__0 != null && ItemRegistry.Texts.TryGetValue(__0, out string text))
            {
                __result = text;
                return false;
            }
            return true;
        }
    }

    /// <summary>
    /// The held weapon is a shader index on the character mesh, chosen by a switch on the item id.
    /// Swap our ids for the vanilla item whose model they show.
    /// </summary>
    [HarmonyPatch]
    internal static class ModelPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CharacterTextureRandomizer), nameof(CharacterTextureRandomizer.SetWeaponAppearance), new[] { typeof(ResourceID) });
            yield return AccessTools.Method(typeof(CharacterTextureRandomizer), nameof(CharacterTextureRandomizer.ResetWeaponAppearance), new[] { typeof(ResourceID) });
            yield return AccessTools.Method(typeof(CharacterTextureRandomizer), nameof(CharacterTextureRandomizer.SetArmorAppearance), new[] { typeof(ResourceID) });
        }

        private static void Prefix(ref ResourceID __0)
        {
            if (ItemRegistry.ModelLike.TryGetValue(__0, out ResourceID vanilla))
            {
                __0 = vanilla;
            }
        }
    }

    /// <summary>
    /// Attack animations are chosen by a switch on the attacking weapon's id. Swap our ids for the
    /// vanilla item whose attack animation they use. (The model is left alone, so a weapon can hold
    /// one model while playing another weapon's animation.)
    /// </summary>
    [HarmonyPatch]
    internal static class AnimationPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CharacterAnimationController), "GetWeaponAnimationID", new[] { typeof(ResourceID) });
            yield return AccessTools.Method(typeof(MeshAnimationCharacterController), nameof(MeshAnimationCharacterController.Attack), new[] { typeof(ResourceID) });
            yield return AccessTools.Method(typeof(UnityAnimationCharacterController), nameof(UnityAnimationCharacterController.Attack), new[] { typeof(ResourceID) });
        }

        private static void Prefix(ref ResourceID __0)
        {
            if (ItemRegistry.LooksLike.TryGetValue(__0, out ResourceID vanilla))
            {
                __0 = vanilla;
            }
        }
    }
}
