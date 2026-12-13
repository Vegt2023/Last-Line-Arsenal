using System;
using System.Collections.Generic;
using HarmonyLib;
using UI.MapIcons;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arsenal.Patches
{
    /// <summary>
    /// Map icons over structures (the Gunsmith's, Sentry Control's, a tower's weapon) with Arsenal's pictures. The game
    /// draws every structure icon with one shader from a single stack of its own pictures (a texture array), chosen by
    /// number: a picture outside the stack has no number, so the icon kept whatever it showed before (a radio mast over a
    /// Gunsmith being built) and the game logged "Can find index for". Arsenal's pictures get numbers of their own past the
    /// game's; an icon showing one is handed a one-picture stack of it, and the game's stack again when it moves on.
    /// </summary>
    [HarmonyPatch]
    internal static class MapIconPatches
    {
        private const int FirstOwn = 100000;

        private static bool _failed;
        private static readonly List<Sprite> Own = new List<Sprite>();
        private static readonly Dictionary<Sprite, Texture2DArray> Stacks = new Dictionary<Sprite, Texture2DArray>();
        private static readonly HashSet<Sprite> Unusable = new HashSet<Sprite>();
        private static readonly Dictionary<Shader, int> StackProperty = new Dictionary<Shader, int>();
        private static readonly HashSet<int> Swapped = new HashSet<int>();
        private static readonly int TextureId = Shader.PropertyToID("_TextureID");

        private static readonly AccessTools.FieldRef<StructureIcon, Renderer> Render =
            AccessTools.FieldRefAccess<StructureIcon, Renderer>("render");
        private static readonly AccessTools.FieldRef<StructureIcon, MaterialPropertyBlock> Block =
            AccessTools.FieldRefAccess<StructureIcon, MaterialPropertyBlock>("_rendererMpb");
        private static readonly Action<StructureIcon, int> SetCurrent =
            AccessTools.MethodDelegate<Action<StructureIcon, int>>(AccessTools.PropertySetter(typeof(StructureIcon), nameof(StructureIcon.CurrentTextureIdx)));

        private static bool IsOurs(Sprite sprite) =>
            sprite != null && sprite.texture != null && sprite.texture.name.StartsWith("Arsenal_", StringComparison.Ordinal);

        /// <summary>An Arsenal picture gets a number past the game's, so the icon's animation treats it as a change.</summary>
        [HarmonyPatch(typeof(StructureIcon), nameof(StructureIcon.GetTextureIndex))]
        [HarmonyPostfix]
        private static void Number(Sprite __0, ref int __result)
        {
            if (__result >= 0 || _failed || !IsOurs(__0) || Unusable.Contains(__0))
            {
                return;
            }
            int index = Own.IndexOf(__0);
            if (index < 0)
            {
                Own.Add(__0);
                index = Own.Count - 1;
            }
            __result = FirstOwn + index;
        }

        [HarmonyPatch(typeof(StructureIcon), nameof(StructureIcon.SetSprite))]
        [HarmonyPrefix]
        private static bool Show(StructureIcon __instance, Sprite __0)
        {
            if (_failed)
            {
                return true;
            }
            try
            {
                Renderer renderer = Render(__instance);
                MaterialPropertyBlock block = Block(__instance);
                if (renderer == null || block == null || renderer.sharedMaterial == null)
                {
                    return true;
                }
                int property = StackPropertyOf(renderer.sharedMaterial);
                if (property == 0)
                {
                    return true;
                }
                int index = __instance.GetTextureIndex(__0);
                int key = __instance.GetInstanceID();
                if (index >= FirstOwn)
                {
                    Texture2DArray stack = StackOf(__0);
                    if (stack == null)
                    {
                        return true; // the game's way: nothing changes
                    }
                    renderer.GetPropertyBlock(block);
                    block.SetTexture(property, stack);
                    block.SetInt(TextureId, 0);
                    renderer.SetPropertyBlock(block);
                    SetCurrent(__instance, index);
                    Swapped.Add(key);
                    return false;
                }
                if (Swapped.Remove(key))
                {
                    renderer.GetPropertyBlock(block);
                    block.SetTexture(property, renderer.sharedMaterial.GetTexture(property)); // the game's stack again
                    renderer.SetPropertyBlock(block);
                }
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Log.LogWarning("Map icons with Arsenal's pictures failed: " + e);
            }
            return true;
        }

        /// <summary>The icon shader's texture-array property (0 = none).</summary>
        private static int StackPropertyOf(Material material)
        {
            Shader shader = material.shader;
            if (StackProperty.TryGetValue(shader, out int found))
            {
                return found;
            }
            found = 0;
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                if (shader.GetPropertyType(i) == ShaderPropertyType.Texture && shader.GetPropertyTextureDimension(i) == TextureDimension.Tex2DArray
                    && material.GetTexture(shader.GetPropertyNameId(i)) != null)
                {
                    found = shader.GetPropertyNameId(i);
                    Plugin.Log.LogInfo($"Map icons: Arsenal's pictures go in '{shader.GetPropertyName(i)}' of the shader '{shader.name}'.");
                    break;
                }
            }
            if (found == 0)
            {
                Plugin.Log.LogWarning($"Map icons: the shader '{shader.name}' has no picture stack; Arsenal's map icons can't be shown.");
            }
            StackProperty[shader] = found;
            return found;
        }

        /// <summary>A one-picture stack of an Arsenal picture, copied on the graphics card (the picture isn't readable).</summary>
        private static Texture2DArray StackOf(Sprite sprite)
        {
            if (Stacks.TryGetValue(sprite, out Texture2DArray stack))
            {
                return stack;
            }
            Texture2D picture = sprite.texture;
            try
            {
                if (picture.format != TextureFormat.RGBA32 || SystemInfo.copyTextureSupport == CopyTextureSupport.None)
                {
                    throw new InvalidOperationException($"format {picture.format}, copy support {SystemInfo.copyTextureSupport}");
                }
                stack = new Texture2DArray(picture.width, picture.height, 1, TextureFormat.RGBA32, picture.mipmapCount > 1)
                {
                    name = picture.name + "_stack",
                    filterMode = picture.filterMode,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = picture.anisoLevel,
                };
                stack.Apply(updateMipmaps: false, makeNoLongerReadable: true);
                Graphics.CopyTexture(picture, 0, stack, 0);
                Stacks[sprite] = stack;
                return stack;
            }
            catch (Exception e)
            {
                Unusable.Add(sprite);
                Plugin.Log.LogWarning($"Map icons: can't use '{picture.name}' ({e.Message}).");
                return null;
            }
        }
    }
}
