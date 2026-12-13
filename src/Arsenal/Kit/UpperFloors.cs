using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using Gameplay.Buildings;
using Gameplay.Units.Characters;
using Gameplay.Units.LineOfSlight;
using UnityEngine;

namespace Arsenal.Kit
{
    /// <summary>
    /// A unit inside a building walks the building's ground-floor path mesh, and the game shoots from there: its line of
    /// fire and tracers start at ground level, as if from the basement. While it's inside, Arsenal lifts the point it
    /// shoots from (its ShotRaycaster) to a window on one of the building's upper floors, picked per unit so a squad
    /// spreads over a few floors. Leaving puts it back.
    /// </summary>
    internal static class UpperFloors
    {
        private static ConfigEntry<bool> _enabled;
        private static ConfigEntry<float> _floorHeight, _eyeHeight, _maxHeight;

        /// <summary>Where each lifted shooter's point normally sits.</summary>
        private static readonly Dictionary<ShotRaycaster, Vector3> Lifted = new Dictionary<ShotRaycaster, Vector3>();

        /// <summary>The own building's walls each lifted shooter ignores (removed again when it leaves).</summary>
        private static readonly Dictionary<ShotRaycaster, Collider> OwnWalls = new Dictionary<ShotRaycaster, Collider>();

        // The High Ground mod does the same (its ElevatedFiring). Both lifting the same point stacks the lifts and leaves
        // it raised after the unit walks out, so with High Ground's on, Arsenal leaves the shooting height to it.
        private const string HighGroundGuid = "com.ifzmod.highground";
        private static bool _lookedForHighGround;
        private static ConfigEntry<bool> _hgEnabled, _hgElevated;
        private static bool _toldDeferred;

        private static bool HighGroundLifts()
        {
            if (!_lookedForHighGround)
            {
                _lookedForHighGround = true;
                if (Chainloader.PluginInfos.TryGetValue(HighGroundGuid, out PluginInfo info) && info.Instance != null)
                {
                    ConfigFile config = info.Instance.Config;
                    config.TryGetEntry("General", "Enabled", out _hgEnabled);
                    config.TryGetEntry("ElevatedFiring", "Enabled", out _hgElevated);
                    if (_hgElevated == null)
                    {
                        Plugin.Log.LogWarning("Upper floors: High Ground is installed but its [ElevatedFiring] Enabled setting " +
                                              "wasn't found; Arsenal leaves the shooting height to it anyway.");
                    }
                }
            }
            if (!Chainloader.PluginInfos.ContainsKey(HighGroundGuid))
            {
                return false;
            }
            bool lifts = _hgElevated == null || (_hgElevated.Value && (_hgEnabled == null || _hgEnabled.Value));
            if (lifts && !_toldDeferred)
            {
                _toldDeferred = true;
                Plugin.Log.LogInfo("Upper floors: the High Ground mod raises units' shots in buildings, so Arsenal leaves it to that " +
                                   "(turn off High Ground's [ElevatedFiring] Enabled to use Arsenal's instead).");
            }
            return lifts;
        }

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Buildings", "ShootFromUpperFloors", true,
                "Units inside a building shoot from a window on its upper half (top floor of a small house) instead of " +
                "from ground level. The line of fire and tracers start there; rockets launch from there too.");
            _floorHeight = config.Bind("Buildings", "FloorHeight", 3f, "Height of one floor, in metres.");
            _eyeHeight = config.Bind("Buildings", "WindowHeight", 1.5f, "How far above its floor a unit shoots from, in metres.");
            _maxHeight = config.Bind("Buildings", "MaxShootingHeight", 30f,
                "The highest a unit shoots from, in metres above the ground (a tower block's 10th floor or so).");
        }

        public static bool IsLifted(ShotRaycaster raycaster) => raycaster != null && Lifted.ContainsKey(raycaster);

        /// <summary>After the unit's shot point entered a building (Patches.UpperFloorPatches).</summary>
        public static void Entered(ShotRaycaster raycaster, object enterable)
        {
            if (_enabled == null || !_enabled.Value || raycaster == null || !(enterable is Building building) || HighGroundLifts())
            {
                return;
            }
            Collider body = building.ShotBlockingCollider != null ? building.ShotBlockingCollider : building.Collider;
            Character character = raycaster.GetComponentInParent<Character>();
            if (body == null || character == null)
            {
                return;
            }
            Transform point = raycaster.CachedTransform;
            if (!Lifted.TryGetValue(raycaster, out Vector3 normal))
            {
                if (Lifted.Count >= 256)
                {
                    Sweep(); // units that died inside never left
                }
                normal = point.localPosition;
                Lifted[raycaster] = normal;
            }
            point.localPosition = normal;

            Bounds bounds = body.bounds;
            float ground = Mathf.Max(bounds.min.y, character.Position.y);
            float height = bounds.max.y - ground;
            float floorHeight = Mathf.Max(1f, _floorHeight.Value);
            int floors = Mathf.Max(1, Mathf.FloorToInt(height / floorHeight));
            // The upper half: a 2-floor house its top floor, a 10-floor block floors 6 to 10. Fixed per unit and building.
            int lowest = floors / 2;
            int pick = lowest + (int)((uint)(character.GetInstanceID() * 397 ^ building.GetInstanceID()) % (uint)(floors - lowest));
            float above = pick * floorHeight + _eyeHeight.Value;
            above = Mathf.Min(above, height - 1f, _maxHeight.Value);
            float target = ground + above;
            if (target > point.position.y)
            {
                point.position += Vector3.up * (target - point.position.y); // it's a child of the unit, so it follows it around
                // The game only ignores the unit's own building on the ray coming back; once the point is off the
                // ground floor (or outside a sloped roof's shape), the outgoing ray can hit the own walls.
                Collider walls = building.ShotBlockingCollider;
                if (walls != null && !OwnWalls.ContainsKey(raycaster) && raycaster.IgnoredColliders.Add(walls))
                {
                    OwnWalls[raycaster] = walls;
                }
            }
        }

        private static void Sweep()
        {
            var gone = new List<ShotRaycaster>();
            foreach (ShotRaycaster key in Lifted.Keys)
            {
                if (key == null)
                {
                    gone.Add(key);
                }
            }
            foreach (ShotRaycaster key in gone)
            {
                Lifted.Remove(key);
                OwnWalls.Remove(key);
            }
        }

        /// <summary>After the unit's shot point left its building.</summary>
        public static void Left(ShotRaycaster raycaster)
        {
            if (raycaster != null && OwnWalls.TryGetValue(raycaster, out Collider walls))
            {
                OwnWalls.Remove(raycaster);
                raycaster.IgnoredColliders.Remove(walls);
            }
            if (raycaster != null && Lifted.TryGetValue(raycaster, out Vector3 normal))
            {
                Lifted.Remove(raycaster);
                raycaster.CachedTransform.localPosition = normal;
            }
        }
    }
}
