using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Data.Resorces;
using HarmonyLib;
using UI.MapIcons;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using Object = UnityEngine.Object;

namespace Arsenal.Kit
{
    /// <summary>
    /// Icons of items lying on the ground (ResourceIcon) aren't drawn from the item's sprite: the shader picks a layer of a
    /// texture array by index, and the index comes from a fixed list of the game's own icons. Arsenal's icons (and the
    /// game's heavy MG and sniper rifle, which Arsenal redraws) aren't in it, so they showed another item's icon. The
    /// first time a ground icon is set up, Arsenal builds a copy of the array with its icons added at the end, and adds
    /// its sprites to the list at the matching indices.
    /// </summary>
    internal static class GroundIcons
    {
        private static readonly AccessTools.FieldRef<ResourceIcon, Renderer> IconRenderer =
            AccessTools.FieldRefAccess<ResourceIcon, Renderer>("iconRenderer");
        private static readonly AccessTools.FieldRef<ResourceIcon, Texture2DListScriptableObject> IconList =
            AccessTools.FieldRefAccess<ResourceIcon, Texture2DListScriptableObject>("texture2DListScriptableObject");
        private static readonly AccessTools.FieldRef<Texture2DListScriptableObject, List<Sprite>> ListSprites =
            AccessTools.FieldRefAccess<Texture2DListScriptableObject, List<Sprite>>("sprites");
        private static readonly AccessTools.FieldRef<Texture2DListScriptableObject, Dictionary<string, int>> ListLookup =
            AccessTools.FieldRefAccess<Texture2DListScriptableObject, Dictionary<string, int>>("_spritesDictionary");
        private static readonly AccessTools.FieldRef<ResourcesDataContainer, ResourceData[]> AllResources =
            AccessTools.FieldRefAccess<ResourcesDataContainer, ResourceData[]>("resources");

        /// <summary>Share of an array layer an Arsenal icon fills (its longer side).</summary>
        private const float Fill = 0.9f;

        private static readonly HashSet<Texture2DListScriptableObject> Done = new HashSet<Texture2DListScriptableObject>();
        private static readonly Dictionary<Texture2DListScriptableObject, RenderTexture> Built =
            new Dictionary<Texture2DListScriptableObject, RenderTexture>();
        private static bool _failed;
        private static ConfigEntry<bool> _enabled;

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Interface", "ArsenalGroundIcons", true,
                "Show Arsenal's own icons on items lying on the ground (the game draws those from a fixed set of its own " +
                "icons, so without this they show another item's icon).");
        }

        /// <summary>Before a ground icon picks its layer: make sure Arsenal's icons are in its list and array.</summary>
        public static void BeforeSetIcon(ResourceIcon icon, Sprite sprite)
        {
            if (_failed || icon == null || sprite == null || (_enabled != null && !_enabled.Value))
            {
                return;
            }
            Texture2DListScriptableObject list = IconList(icon);
            if (list == null)
            {
                return;
            }
            if (Built.TryGetValue(list, out RenderTexture built) && built != null && !built.IsCreated())
            {
                Done.Remove(list); // the GPU copy was lost (a display reset): build it again
            }
            if (Done.Contains(list))
            {
                return;
            }
            Done.Add(list);
            try
            {
                Extend(icon, list);
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Log.LogWarning("Ground icons: couldn't add Arsenal's icons, items on the ground keep showing another icon: " + e);
            }
        }

        private static void Extend(ResourceIcon icon, Texture2DListScriptableObject list)
        {
            Renderer renderer = IconRenderer(icon);
            Material material = renderer != null ? renderer.sharedMaterial : null;
            List<Sprite> sprites = ListSprites(list);
            if (material == null || sprites == null)
            {
                return;
            }

            // The array the shader reads: the material's texture array with a layer per listed sprite (kept from the
            // first time, since the material then holds Arsenal's copy).
            int originalCount = OriginalCount(list, sprites);
            if (!Originals.TryGetValue(list, out (string Property, Texture2DArray Array) kept))
            {
                foreach (string name in material.GetTexturePropertyNames())
                {
                    if (material.GetTexture(name) is Texture2DArray array && (kept.Array == null || array.depth == originalCount))
                    {
                        kept = (name, array);
                    }
                }
                if (kept.Array == null)
                {
                    Plugin.Log.LogWarning("Ground icons: no texture array on the icon material; left as it is.");
                    return;
                }
                if (kept.Array.depth != originalCount)
                {
                    Plugin.Log.LogWarning($"Ground icons: the icon array has {kept.Array.depth} layers for {originalCount} icons; left as it is.");
                    return;
                }
                Originals[list] = kept;
            }
            string property = kept.Property;
            Texture2DArray original = kept.Array;
            List<Sprite> ours = ArsenalSprites().Where(s => !sprites.Contains(s)).ToList();
            if (ours.Count == 0 && !Built.ContainsKey(list))
            {
                return;
            }
            // Rebuilding after a reset: our sprites are already listed after the game's.
            List<Sprite> added = sprites.Skip(originalCount).Concat(ours).ToList();

            int size = original.width;
            bool srgb = GraphicsFormatUtility.IsSRGBFormat(original.graphicsFormat);
            var descriptor = new RenderTextureDescriptor(original.width, original.height)
            {
                dimension = UnityEngine.Rendering.TextureDimension.Tex2DArray,
                volumeDepth = originalCount + added.Count,
                graphicsFormat = srgb ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm,
                useMipMap = original.mipmapCount > 1,
                autoGenerateMips = false,
                msaaSamples = 1,
                depthBufferBits = 0,
            };
            var combined = new RenderTexture(descriptor)
            {
                name = "Arsenal_GroundIcons",
                filterMode = original.filterMode,
                wrapMode = original.wrapMode,
                anisoLevel = original.anisoLevel,
                hideFlags = HideFlags.DontSave,
            };
            combined.Create();
            for (int i = 0; i < originalCount; i++)
            {
                Graphics.Blit(original, combined, i, i);
            }
            for (int i = 0; i < added.Count; i++)
            {
                Texture2D layer = Layer(added[i], size, original.height, srgb);
                if (layer != null)
                {
                    Graphics.Blit(layer, combined, 0, originalCount + i);
                    Object.Destroy(layer);
                }
            }
            if (descriptor.useMipMap)
            {
                combined.GenerateMips();
            }
            if (!LooksCopied(combined, original.width, original.height, originalCount, srgb))
            {
                combined.Release();
                Object.Destroy(combined);
                _failed = true;
                Plugin.Log.LogWarning("Ground icons: copying the game's icon array didn't work on this system; left as it is " +
                                      "(Arsenal items on the ground show another item's icon).");
                return;
            }

            if (Built.TryGetValue(list, out RenderTexture old) && old != null && old != combined)
            {
                old.Release();
            }
            Built[list] = combined;
            material.SetTexture(property, combined);
            sprites.AddRange(ours);
            ListLookup(list) = null; // rebuilt on next use
            Plugin.Log.LogInfo($"Ground icons: added {added.Count} Arsenal icons to the {original.width}x{original.height} icon array " +
                               $"({originalCount} of the game's, {original.graphicsFormat}).");
        }

        private static readonly Dictionary<Texture2DListScriptableObject, int> Counts = new Dictionary<Texture2DListScriptableObject, int>();
        private static readonly Dictionary<Texture2DListScriptableObject, (string Property, Texture2DArray Array)> Originals =
            new Dictionary<Texture2DListScriptableObject, (string, Texture2DArray)>();

        /// <summary>How many sprites the game's own list had (before Arsenal added any).</summary>
        private static int OriginalCount(Texture2DListScriptableObject list, List<Sprite> sprites)
        {
            if (!Counts.TryGetValue(list, out int count))
            {
                Counts[list] = count = sprites.Count;
            }
            return count;
        }

        /// <summary>Every sprite Arsenal made: its items' icons and the vanilla icons it redraws.</summary>
        private static IEnumerable<Sprite> ArsenalSprites()
        {
            ResourceData[] resources = ResourcesDataContainer.Instance != null ? AllResources(ResourcesDataContainer.Instance) : null;
            if (resources == null)
            {
                yield break;
            }
            var seen = new HashSet<Sprite>();
            foreach (ResourceData data in resources)
            {
                Sprite sprite = data != null ? data.SpriteUI : null;
                if (sprite != null && sprite.texture != null && sprite.texture.name.StartsWith("Arsenal_", StringComparison.Ordinal) && seen.Add(sprite))
                {
                    yield return sprite;
                }
            }
        }

        /// <summary>
        /// A check before swapping the array in: the first two of the game's layers came through (not empty, not the
        /// same picture). Otherwise every ground icon would break, not just Arsenal's.
        /// </summary>
        private static bool LooksCopied(RenderTexture combined, int width, int height, int count, bool srgb)
        {
            if (count < 2)
            {
                return true;
            }
            Color32[] first = ReadLayer(combined, 0, width, height, srgb);
            Color32[] second = ReadLayer(combined, 1, width, height, srgb);
            bool anyInk = false, differ = false;
            for (int i = 0; i < first.Length; i++)
            {
                anyInk |= first[i].a > 0 || second[i].a > 0;
                differ |= first[i].a != second[i].a || first[i].r != second[i].r;
            }
            return anyInk && differ;
        }

        private static Color32[] ReadLayer(RenderTexture array, int layer, int width, int height, bool srgb)
        {
            RenderTexture flat = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32,
                srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(array, flat, layer, 0);
                RenderTexture.active = flat;
                var copy = new Texture2D(width, height, TextureFormat.RGBA32, false, !srgb);
                copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                copy.Apply();
                Color32[] pixels = copy.GetPixels32();
                Object.Destroy(copy);
                return pixels;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(flat);
            }
        }

        [HarmonyPatch(typeof(ResourceIcon), nameof(ResourceIcon.SetIcon))]
        private static class SetIconPatch
        {
            private static void Prefix(ResourceIcon __instance, Sprite __0) => BeforeSetIcon(__instance, __0);
        }

        /// <summary>A sprite fitted, centred and shrunk into one array layer (box-filtered on the CPU, for clean edges).</summary>
        private static Texture2D Layer(Sprite sprite, int width, int height, bool srgb)
        {
            Texture texture = sprite.texture;
            int w = texture.width, h = texture.height;
            RenderTexture readback = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32,
                srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
            RenderTexture previous = RenderTexture.active;
            Color32[] pixels;
            try
            {
                Graphics.Blit(texture, readback);
                RenderTexture.active = readback;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                copy.Apply();
                pixels = copy.GetPixels32();
                Object.Destroy(copy);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(readback);
            }

            float scale = Fill * Mathf.Min(width, height) / Mathf.Max(w, h); // layer pixels per source pixel
            float drawnW = w * scale, drawnH = h * scale;
            float left = (width - drawnW) * 0.5f, bottom = (height - drawnH) * 0.5f;
            var output = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // The source box under this layer pixel.
                    float sx0 = (x - left) / scale, sx1 = (x + 1 - left) / scale;
                    float sy0 = (y - bottom) / scale, sy1 = (y + 1 - bottom) / scale;
                    int ix0 = Mathf.Max(0, Mathf.FloorToInt(sx0)), ix1 = Mathf.Min(w, Mathf.CeilToInt(sx1));
                    int iy0 = Mathf.Max(0, Mathf.FloorToInt(sy0)), iy1 = Mathf.Min(h, Mathf.CeilToInt(sy1));
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    float area = (sx1 - sx0) * (sy1 - sy0);
                    for (int sy = iy0; sy < iy1; sy++)
                    {
                        for (int sx = ix0; sx < ix1; sx++)
                        {
                            Color32 p = pixels[sy * w + sx];
                            float weight = p.a / 255f; // premultiplied, so transparent pixels don't darken the edges
                            r += p.r * weight;
                            g += p.g * weight;
                            b += p.b * weight;
                            a += weight;
                        }
                    }
                    if (a <= 0f)
                    {
                        continue;
                    }
                    output[y * width + x] = new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(255f * a / Mathf.Max(area, 1f)), 0, 255));
                }
            }
            var layer = new Texture2D(width, height, TextureFormat.RGBA32, false, !srgb);
            layer.SetPixels32(output);
            layer.Apply();
            return layer;
        }
    }
}
