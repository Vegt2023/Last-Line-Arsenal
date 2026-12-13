using System.Collections.Generic;
using Controllers.Time;
using Gameplay.Units.Combat.Projectiles;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// Rocket smoke. Every round the game flies has a trail (the mortar's); a rocket's is restyled into a widening grey
    /// smoke trail with a bright exhaust at its head. The rounds are pooled and shared with the mortar and the grenade
    /// launchers, so a trail is put back as it was when its round is reused for something else. When a rocket lands, its
    /// smoke stays behind for a moment and fades, instead of vanishing with the round.
    /// </summary>
    internal static class Smoke
    {
        private const float TrailTime = 1f;      // seconds a puff stays in the trail
        private const float LingerTime = 1.5f;   // seconds the trail takes to fade after the rocket lands
        private const float LingerAlpha = 0.45f; // how thick the leftover smoke starts

        private sealed class Look
        {
            public float Time;
            public float Width;
            public AnimationCurve Curve;
            public Gradient Colours;
            public Material Material;
        }

        private static readonly AccessTools.FieldRef<Projectile, TrailRenderer> TrailOf =
            AccessTools.FieldRefAccess<Projectile, TrailRenderer>("_trailRenderer");

        private static readonly Dictionary<TrailRenderer, Look> Restyled = new Dictionary<TrailRenderer, Look>();

        // Along a trail, 0 is its head (at the round) and 1 its oldest end.
        private static readonly AnimationCurve Width = new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(1f, 1.4f));

        private static readonly Gradient Colours = MakeGradient(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.8f, 0.45f), 0f),   // exhaust
                new GradientColorKey(new Color(0.85f, 0.85f, 0.85f), 0.06f),
                new GradientColorKey(new Color(0.7f, 0.7f, 0.7f), 1f),
            },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.4f), new GradientAlphaKey(0f, 1f) });

        private static Material _material;
        private static bool _materialTried;

        public static void Style(Projectile round, bool smoke)
        {
            TrailRenderer trail = TrailOf(round);
            if (trail == null)
            {
                return;
            }
            bool restyled = Restyled.TryGetValue(trail, out Look plain);
            if (smoke && !restyled)
            {
                Restyled[trail] = new Look
                {
                    Time = trail.time,
                    Width = trail.widthMultiplier,
                    Curve = trail.widthCurve,
                    Colours = trail.colorGradient,
                    Material = trail.sharedMaterial,
                };
                trail.time = TrailTime;
                trail.widthMultiplier = 1f;
                trail.widthCurve = Width;
                trail.colorGradient = Colours;
                Material material = SmokeMaterial();
                if (material != null)
                {
                    trail.sharedMaterial = material;
                }
            }
            else if (!smoke && restyled)
            {
                trail.time = plain.Time;
                trail.widthMultiplier = plain.Width;
                trail.widthCurve = plain.Curve;
                trail.colorGradient = plain.Colours;
                trail.sharedMaterial = plain.Material;
                Restyled.Remove(trail);
            }
        }

        /// <summary>A rocket has landed: leave its smoke behind, fading (the game clears the trail with the round).</summary>
        public static void Linger(Projectile round)
        {
            TrailRenderer trail = TrailOf(round);
            if (trail == null || !Restyled.ContainsKey(trail) || trail.positionCount < 2)
            {
                return;
            }
            var points = new Vector3[trail.positionCount];
            int count = trail.GetPositions(points);
            if (count < 2)
            {
                return;
            }
            // Head first, like the trail's own width and colours.
            if ((points[0] - round.Position).sqrMagnitude > (points[count - 1] - round.Position).sqrMagnitude)
            {
                System.Array.Reverse(points, 0, count);
            }
            var go = new GameObject("Arsenal rocket smoke");
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = count;
            line.SetPositions(points);
            line.widthMultiplier = 1f;
            line.widthCurve = Width;
            line.sharedMaterial = trail.sharedMaterial;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            go.AddComponent<Fade>().Line = line;
        }

        private static Material SmokeMaterial()
        {
            if (!_materialTried)
            {
                _materialTried = true;
                Shader shader = Shader.Find("Sprites/Default"); // alpha-blended, takes the trail's colours
                if (shader != null)
                {
                    _material = new Material(shader) { name = "Arsenal rocket smoke", hideFlags = HideFlags.DontUnloadUnusedAsset };
                }
                else
                {
                    Plugin.Log.LogInfo("Rocket smoke: no smoke shader found, using the mortar trail's material.");
                }
            }
            return _material;
        }

        private static Gradient MakeGradient(GradientColorKey[] colours, GradientAlphaKey[] alphas)
        {
            var gradient = new Gradient();
            gradient.SetKeys(colours, alphas);
            return gradient;
        }

        /// <summary>Leftover smoke: thins out, spreads a little, then goes.</summary>
        private sealed class Fade : MonoBehaviour
        {
            public LineRenderer Line;
            private float _age;
            private readonly Gradient _gradient = new Gradient();
            private readonly GradientColorKey[] _colours = { new GradientColorKey(new Color(0.72f, 0.72f, 0.72f), 0f), new GradientColorKey(new Color(0.72f, 0.72f, 0.72f), 1f) };
            private readonly GradientAlphaKey[] _alphas = new GradientAlphaKey[3];

            private void Update()
            {
                _age += TimeController.GameplayDeltaTime;
                float left = 1f - _age / LingerTime;
                if (Line == null || left <= 0f)
                {
                    Destroy(gameObject);
                    return;
                }
                float alpha = LingerAlpha * left;
                _alphas[0] = new GradientAlphaKey(alpha, 0f);
                _alphas[1] = new GradientAlphaKey(alpha * 0.5f, 0.4f);
                _alphas[2] = new GradientAlphaKey(0f, 1f);
                _gradient.SetKeys(_colours, _alphas);
                Line.colorGradient = _gradient;
                Line.widthMultiplier = 1f + _age / LingerTime * 0.6f;
            }
        }
    }
}
