using System.Collections.Generic;
using BepInEx.Configuration;
using Gameplay.Buildings;
using Gameplay.Units.Characters;
using Gameplay.Units.Combat.Projectiles;
using Gameplay.Units.Interfaces;
using Gameplay.Units.LineOfSlight;
using UnityEngine;
using Utilities.Extensions;

namespace Arsenal.Kit
{
    /// <summary>
    /// Rounds in flight hit the buildings in their way. The game flies a round along a fixed curve to the point it aimed at
    /// (where it expects the target to be) and lets it pass through anything, so a badly led shot sails through a corner.
    /// The curve is fixed at launch, so it is traced once then, a few raycasts per round and nothing per frame, and when it
    /// strikes a building first the round's flight is cut short there: it goes off against the wall (no crater up a wall).
    /// Rounds also have an arming distance: one that strikes anything closer than that to the muzzle is a dud, with no blast.
    /// Only buildings stop a round: the game fires rounds from the shooter's feet, so the ground and roads would catch
    /// every flat shot, and the player's own walls, gates and towers are left out on purpose.
    /// </summary>
    internal static class ShellImpacts
    {
        private static ConfigEntry<bool> _enabled, _mortar;
        private static ConfigEntry<float> _arming, _dudDamage;

        private const float Step = 5f;          // metres of flight per traced segment
        private const int MaxSteps = 20;
        private const float LaunchClear = 2f;   // nothing is hit this close to the muzzle...
        private const float AimClear = 1.5f;    // ...or to the aim point (it lands there anyway)
        private const float StandOff = 0.3f;    // goes off this far short of the wall
        private const float BoundsPad = 1f;     // a building around the muzzle or the aim point is not in the way

        private sealed class Impact
        {
            public bool Dud;
            public bool OnWall;
        }

        private static readonly Dictionary<Projectile, Impact> Impacts = new Dictionary<Projectile, Impact>();
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        private static readonly HarmonyLib.AccessTools.FieldRef<ShotRaycaster, Collider> InsideOf =
            HarmonyLib.AccessTools.FieldRefAccess<ShotRaycaster, Collider>("_enterableCollider");

        // The round that has just landed, for the explosion and crater calls the game makes straight after.
        private static Vector3 _landedAt;
        private static int _landedFrame = -1;
        private static Impact _landed;

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Shells", "HitBuildingsInFlight", true,
                "Rounds from Arsenal's launchers and the GAU-8 Sentry burst on a building in their flight path instead of flying " +
                "through it (a badly led shot hits the corner, not the target). Only buildings stop a round. " +
                "Off = the game's rule: rounds fly through everything to where they were aimed.");
            _mortar = config.Bind("Shells", "GameMortarHitsBuildings", false,
                "The game's own mortar rounds burst on buildings in their path too. Off by default: the game balances the " +
                "mortar as indirect fire over cover.");
            _arming = config.Bind("Shells", "ArmingDistance", 10f,
                "Metres a round from Arsenal's hand-held launchers flies before its warhead arms. One that strikes anything " +
                "(a wall, or its target) closer than this is a dud: no blast. 0 = always armed. The GAU-8 Sentry is always armed.");
            _dudDamage = config.Bind("Shells", "DudDamage", 0.25f,
                "Share of the weapon's direct-hit damage a dud still deals to what it strikes (0 to 1).");
        }

        /// <summary>
        /// A round is about to fly this curve: trace it, cut it short at the first building in its way, and note whether
        /// it will be a dud.
        /// </summary>
        public static void BeforeFlight(Projectile round, ref CurveMovementData curve)
        {
            if (round == null)
            {
                return;
            }
            Impacts.Remove(round); // rounds are pooled: forget the last flight's
            bool sentry = round.Owner is Sentries.SentryRound;
            bool arsenal = sentry || Launchers.TryGetRound(round.Draft, out _);
            bool collides = _enabled != null && _enabled.Value
                && (arsenal || (round.ProjectileType == ProjectileType.Mortar && _mortar.Value));
            bool arms = arsenal && !sentry && _arming != null && _arming.Value > 0f;
            if ((!collides && !arms) || curve.FlightDuration <= 0f)
            {
                return;
            }

            Vector3 landing = curve.TargetPosition;
            bool onWall = false;
            if (collides && Trace(round, curve, out Vector3 point, out float time))
            {
                curve = new CurveMovementData(curve.StartPosition, point, curve.LaunchVelocity, time, curve.Gravity);
                landing = point;
                onWall = true;
            }
            bool dud = arms && (landing - curve.StartPosition).sqrMagnitude < _arming.Value * _arming.Value;
            if (dud || onWall)
            {
                Impacts[round] = new Impact { Dud = dud, OnWall = onWall };
            }
        }

        /// <summary>The first building the curve strikes, short of the aim point: where, and when in the flight.</summary>
        private static bool Trace(Projectile round, CurveMovementData curve, out Vector3 point, out float time)
        {
            point = default;
            time = 0f;
            Vector3 start = curve.StartPosition;
            Vector3 aim = curve.TargetPosition;
            Vector3 velocity = curve.LaunchVelocity;
            float gravity = curve.Gravity;
            float duration = curve.FlightDuration;

            Collider inside = null;
            HashSet<Collider> ignored = null;
            if ((round.Owner as CharacterDamageAreaApplier)?.Character is Character shooter && shooter && shooter.ShotRaycaster)
            {
                inside = InsideOf(shooter.ShotRaycaster);
                ignored = shooter.ShotRaycaster.IgnoredColliders;
            }

            float length = Mathf.Max(velocity.magnitude * duration, (aim - start).magnitude);
            int steps = Mathf.Clamp(Mathf.CeilToInt(length / Step), 2, MaxSteps);
            int mask = LayersUtils.BuildingMask.value;
            Vector3 from = start;
            float fromTime = 0f;
            for (int i = 1; i <= steps; i++)
            {
                float toTime = duration * i / steps;
                Vector3 to = start + velocity * toTime + 0.5f * gravity * toTime * toTime * Vector3.up;
                Vector3 segment = to - from;
                float distance = segment.magnitude;
                if (distance > 0.001f)
                {
                    Vector3 direction = segment / distance;
                    int count = Physics.RaycastNonAlloc(from, direction, Hits, distance, mask);
                    float best = float.MaxValue;
                    for (int h = 0; h < count; h++)
                    {
                        RaycastHit hit = Hits[h];
                        if (hit.distance < best && Blocks(hit, start, aim, inside, ignored))
                        {
                            best = hit.distance;
                        }
                    }
                    if (best < float.MaxValue)
                    {
                        float back = Mathf.Min(StandOff, best);
                        point = from + direction * (best - back);
                        time = Mathf.Max(fromTime + (toTime - fromTime) * ((best - back) / distance), 0.01f);
                        return true;
                    }
                }
                from = to;
                fromTime = toTime;
            }
            return false;
        }

        private static bool Blocks(RaycastHit hit, Vector3 start, Vector3 aim, Collider inside, HashSet<Collider> ignored)
        {
            Collider collider = hit.collider;
            if (!collider || collider == inside || (ignored != null && ignored.Contains(collider))
                || (hit.point - start).sqrMagnitude < LaunchClear * LaunchClear
                || (hit.point - aim).sqrMagnitude < AimClear * AimClear)
            {
                return false;
            }
            Building building = collider.GetComponentInParent<Building>();
            if (!building)
            {
                return true;
            }
            Collider walls = building.ShotBlockingCollider;
            if (!walls || !walls.enabled || walls == inside)
            {
                return false; // the game's own line of fire passes it too
            }
            Bounds bounds = walls.bounds;
            bounds.Expand(BoundsPad * 2f);
            return !bounds.Contains(start) && !bounds.Contains(aim); // fired from it, or at it or something in it
        }

        /// <summary>
        /// A round has landed (before the game sets off its blast). Returns the share of its direct-hit damage it deals:
        /// 1, or DudDamage for a dud.
        /// </summary>
        public static float Landed(Projectile round)
        {
            _landed = null;
            if (round == null || !Impacts.TryGetValue(round, out Impact impact))
            {
                return 1f;
            }
            Impacts.Remove(round);
            _landed = impact;
            _landedAt = round.Position;
            _landedFrame = Time.frameCount;
            return impact.Dud ? Mathf.Clamp01(_dudDamage.Value) : 1f;
        }

        private static bool JustLanded(Vector3 position) =>
            _landed != null && _landedFrame == Time.frameCount && (position - _landedAt).sqrMagnitude < 0.01f;

        /// <summary>A dud sets off no blast.</summary>
        public static bool SkipExplosion(Vector3 position) => JustLanded(position) && _landed.Dud;

        /// <summary>No crater for a dud, nor for a round that went off against a wall.</summary>
        public static bool SkipCrater(Vector3 position)
        {
            if (!JustLanded(position))
            {
                return false;
            }
            _landed = null; // the crater call is the last of the landing
            return true;
        }
    }
}
