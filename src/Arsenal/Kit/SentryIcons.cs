using System;
using Gameplay.Notifications;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Towers;
using HarmonyLib;
using UI.StructureIcon;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// Map warnings for sentry towers and gates. Their sentries hold the guard posts, so the game's "no guards" warning
    /// is shown only when no operator is at work to man them; when they have no power, the tower shows a lightning bolt
    /// instead (the game has no map warning for that). The bolt is drawn here, white like the game's map icons, and the
    /// map icon shader gets it through Patches.MapIconPatches (any picture named Arsenal_...).
    /// </summary>
    internal static class SentryIcons
    {
        private const int Size = 128;
        private const int Samples = 4; // per side, for smooth edges

        // A lightning bolt, in 0..1 with y up.
        private static readonly Vector2[] Bolt =
        {
            new Vector2(0.60f, 0.96f), new Vector2(0.27f, 0.50f), new Vector2(0.48f, 0.50f), new Vector2(0.35f, 0.04f),
            new Vector2(0.75f, 0.57f), new Vector2(0.53f, 0.57f), new Vector2(0.71f, 0.96f),
        };

        private static Sprite _bolt;
        private static bool _failed;

        private static readonly Action<IconAnimatorController, Sprite, float> PlayWarning =
            AccessTools.MethodDelegate<Action<IconAnimatorController, Sprite, float>>(AccessTools.Method(typeof(IconAnimatorController), "PlayWarningAnim"));
        private static readonly AccessTools.FieldRef<IconAnimatorController, NotificationContainer> Container =
            AccessTools.FieldRefAccess<IconAnimatorController, NotificationContainer>("notificationContainer");

        /// <summary>A tower or gate whose installed sentries man its posts: it needs no guards (unless no operator is at work).</summary>
        public static bool PostsManned(INotificationSource source) =>
            source is Structure structure && structure is IDefensible defensible && Sentries.HasSentries(defensible.DefenceModule)
            && Sentries.StatusOf(defensible.DefenceModule) != Sentries.Status.NoOperators;

        /// <summary>Shows the bolt over a sentry tower or gate without power; false if it has power (or the bolt can't be shown).</summary>
        public static bool ShowNoPower(INotificationSource source)
        {
            if (_failed || !(source is Structure structure) || !(structure is IDefensible defensible)
                || !Sentries.HasSentries(defensible.DefenceModule) || Sentries.StatusOf(defensible.DefenceModule) != Sentries.Status.NoPower)
            {
                return false;
            }
            try
            {
                StructureIconAnimatorController animator = structure.StructureIcon != null ? structure.StructureIcon.StructureIconAnimator : null;
                Sprite bolt = BoltSprite();
                if (animator == null || bolt == null)
                {
                    return false;
                }
                NotificationDraft draft = Container(animator)?.GetDraft(NotificationType.NoWorkers);
                PlayWarning(animator, bolt, draft != null && draft.scaleMultiplayer > 0f ? draft.scaleMultiplayer : 1f);
                return true;
            }
            catch (Exception e)
            {
                _failed = true;
                Plugin.Log.LogWarning("Sentry no-power map warning failed, it won't be shown: " + e.Message);
                return false;
            }
        }

        private static Sprite BoltSprite()
        {
            if (_bolt != null)
            {
                return _bolt;
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = "Arsenal_NoPower",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / Samples) / Size, (y + (sy + 0.5f) / Samples) / Size);
                            if (Inside(p))
                            {
                                inside++;
                            }
                        }
                    }
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (Samples * Samples)));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            _bolt = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            _bolt.name = "Arsenal_NoPower";
            return _bolt;
        }

        private static bool Inside(Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = Bolt.Length - 1; i < Bolt.Length; j = i++)
            {
                Vector2 a = Bolt[i], b = Bolt[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }
            return inside;
        }
    }
}
