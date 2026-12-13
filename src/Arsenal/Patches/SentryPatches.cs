using Arsenal.Kit;
using Gameplay.GameResources;
using Gameplay.Rebuilding.Towers;
using Gameplay.Units;
using Gameplay.Units.Equipment;
using Gameplay.Units.Player;
using Gameplay.Units.Workers.WorkSystem.Works;
using Gameplay.Units.Virtual;
using HarmonyLib;

namespace Arsenal.Patches
{
    /// <summary>The Sentry Gun (see Kit.Sentries): towers fire it without guards, and soldiers never take it.</summary>
    [HarmonyPatch]
    internal static class SentryPatches
    {
        // ------------------------------------------------------------ towers and gates

        /// <summary>Every defence work updates each frame, guards or not: fire the sentries from here.</summary>
        [HarmonyPatch(typeof(DefenseWork), nameof(DefenseWork.CustomUpdate))]
        [HarmonyPostfix]
        private static void Tick(DefenseWork __instance)
        {
            Sentries.Tick(__instance);
        }

        // ------------------------------------------------------------ electricity (Kit.SentryPower)

        /// <summary>A tower or gate set to a sentry can join a power grid (the game lets only buildings and searchlights).</summary>
        [HarmonyPatch(typeof(PowerGridsController), nameof(PowerGridsController.CanBeConnectedAsElectricityConsumer))]
        [HarmonyPostfix]
        private static void SentryTowerIsConsumer(Gameplay.Rebuilding.Structure __0, ref bool __result)
        {
            if (!__result && __0 != null && SentryPower.IsConsumer(__0))
            {
                __result = true;
            }
        }

        /// <summary>A tower or gate whose sentries man its posts doesn't call for guards (Kit.SentryIcons).</summary>
        [HarmonyPatch(typeof(Gameplay.Notifications.Notificator), nameof(Gameplay.Notifications.Notificator.ShouldShowNoWorkers))]
        [HarmonyPostfix]
        private static void SentriesHoldPosts(Gameplay.Notifications.INotificationSource __0, ref bool __result)
        {
            if (__result && SentryIcons.PostsManned(__0))
            {
                __result = false;
            }
        }

        /// <summary>A sentry tower or gate without power shows a lightning bolt, when it has no other warning.</summary>
        [HarmonyPatch(typeof(Gameplay.Notifications.Notificator), nameof(Gameplay.Notifications.Notificator.CheckConditionsForSource))]
        [HarmonyPostfix]
        private static void NoPowerWarning(Gameplay.Notifications.INotificationSource __0, ref Gameplay.Notifications.NotificationType __result)
        {
            if (__result == Gameplay.Notifications.NotificationType.RegularNoWarnings && SentryIcons.ShowNoPower(__0))
            {
                __result = Gameplay.Notifications.NotificationType.None; // not "all clear", or the game puts the normal icon back
            }
        }

        /// <summary>A gate's power cable runs to the roof of its nearer tower, not over the middle of its doors.</summary>
        [HarmonyPatch(typeof(MapEssentials.MapObjects.Electricity.ElectricConnection), "GetConsumerCableSegment")]
        [HarmonyPrefix]
        private static bool CableToTower(MapEssentials.MapObjects.Electricity.ElectricPole __0, Gameplay.Rebuilding.Structure __1,
                                         System.Collections.Generic.List<MapOperator.Runtime.Utils.Geometry.Segment3> __2)
        {
            if (__0 == null || __1 == null || __1 is Gameplay.Buildings.Building || __0.CablePositions.Count == 0 || __2 == null)
            {
                return true;
            }
            try
            {
                if (!Sentries.TryCableEnd(__1, __0.transform.position, out UnityEngine.Vector3 end))
                {
                    return true;
                }
                UnityEngine.Vector3 start = __0.CablePositions[0].position;
                for (int i = 1; i < __0.CablePositions.Count; i++)
                {
                    UnityEngine.Vector3 p = __0.CablePositions[i].position;
                    if ((p - end).sqrMagnitude < (start - end).sqrMagnitude)
                    {
                        start = p;
                    }
                }
                __2.Add(new MapOperator.Runtime.Utils.Geometry.Segment3(start, end));
                return false;
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("Sentry power cable: " + e.Message);
                return true;
            }
        }

                        /// <summary>Its installed sentries' draw, on top of whatever else the structure uses.</summary>
        [HarmonyPatch(typeof(Gameplay.Rebuilding.Structure), nameof(Gameplay.Rebuilding.Structure.GetElectricDemandConsumption))]
        [HarmonyPostfix]
        private static void SentryDemand(Gameplay.Rebuilding.Structure __instance, ref float __result)
        {
            if (__instance.AssignedToPowerGrid)
            {
                __result += SentryPower.Demand(__instance);
            }
        }

        [HarmonyPatch(typeof(Gameplay.Rebuilding.Structure), nameof(Gameplay.Rebuilding.Structure.GetMaxElectricConsumption))]
        [HarmonyPostfix]
        private static void SentryMaxDemand(Gameplay.Rebuilding.Structure __instance, ref float __result)
        {
            __result += SentryPower.Demand(__instance);
        }

        /// <summary>
        /// Guards inside a tower with sentries installed don't fire themselves: the sentries do (one shot each, not one per
        /// guard). With none installed yet, the game's own fire goes on (its basic weapon).
        /// </summary>
        [HarmonyPatch(typeof(StructureDefenceModule), nameof(StructureDefenceModule.TryToAttack))]
        [HarmonyPrefix]
        private static bool GuardsHoldFire(StructureDefenceModule __instance) => !Sentries.HasSentries(__instance);

        /// <summary>
        /// A sentry shell's blast on something of yours does only FriendlyDamage of the game's blast damage
        /// (Sentries.FriendlyScale). The game still decides whether it's hit at all (its friendly fire rules).
        /// </summary>
        [HarmonyPatch]
        private static class FriendlyDamage
        {
            private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                System.Type[] types =
                {
                    typeof(Gameplay.Rebuilding.Structure), typeof(Gameplay.Buildings.Building), typeof(Gameplay.Units.Group),
                    typeof(Gameplay.Units.Characters.Character), typeof(Gameplay.Vehicles.Vehicle),
                };
                foreach (System.Type type in types)
                {
                    System.Reflection.MethodInfo method = AccessTools.DeclaredMethod(type, "ApplyAreaDamage");
                    if (method != null)
                    {
                        yield return method;
                    }
                }
            }

            private static void Prefix(object __instance, Gameplay.Units.Interfaces.IAreaDamageApplier __4)
            {
                Sentries.DamageScaleNow = __instance is Gameplay.Units.Interfaces.IAreaDamageAttackable target
                    ? Sentries.FriendlyScale(target, __4)
                    : 1f;
            }

            private static void Finalizer()
            {
                Sentries.DamageScaleNow = 1f;
            }
        }

        [HarmonyPatch(typeof(Core.Configs.AreaDamageConfig), nameof(Core.Configs.AreaDamageConfig.GetDamage))]
        [HarmonyPostfix]
        private static void ScaleBlastDamage(ref float __result)
        {
            if (Sentries.DamageScaleNow != 1f)
            {
                __result *= Sentries.DamageScaleNow;
            }
        }

        /// <summary>Each explosion gets its applier just before it goes off: a GAU-8 shell's is shrunk.</summary>
        [HarmonyPatch(typeof(Gameplay.Explosives.Explosions.Explosion), nameof(Gameplay.Explosives.Explosions.Explosion.SetDamageApplier))]
        [HarmonyPostfix]
        private static void ExplosionSize(Gameplay.Explosives.Explosions.Explosion __instance, Gameplay.Units.Interfaces.IAreaDamageApplier __0)
        {
            Sentries.StyleExplosion(__instance, __0);
        }

        [HarmonyPatch(typeof(StructureDefenceModule), nameof(StructureDefenceModule.SetupWeapon))]
        [HarmonyPostfix]
        private static void WeaponChanged(StructureDefenceModule __instance)
        {
            Sentries.OnWeaponChanged(__instance);
        }

        // ------------------------------------------------------------ soldiers

        /// <summary>Last guard: a soldier handed a sentry by any route keeps their weapon, and the sentry is dropped.</summary>
        [HarmonyPatch(typeof(WeaponHandler), nameof(WeaponHandler.AssignWeapon))]
        [HarmonyPrefix]
        private static bool RefuseSentry(WeaponHandler __instance, Weapon __0)
        {
            if (!Sentries.IsSentry(__0))
            {
                return true;
            }
            __instance.DropWeapon(__0);
            return false;
        }

        /// <summary>A sentry in a squad's hold stays cargo instead of going to a soldier.</summary>
        [HarmonyPatch(typeof(GroupWeaponsHandler), nameof(GroupWeaponsHandler.AssignWeaponToGroup), typeof(ResourceID), typeof(float))]
        [HarmonyPrefix]
        private static bool SkipSentryCargo(ResourceID __0) => !Sentries.IsSentry(__0);

        [HarmonyPatch(typeof(GroupWeaponsHandler), nameof(GroupWeaponsHandler.AssignWeaponToGroup), typeof(Resource))]
        [HarmonyPrefix]
        private static bool SkipSentryPickup(Resource __0) =>
            __0?.ResourceCrate == null || !Sentries.IsSentry(__0.ResourceCrate.ResourceID);

        /// <summary>A soldier picking up a sentry from the ground doesn't take it as their weapon.</summary>
        [HarmonyPatch(typeof(ItemsContainer), nameof(ItemsContainer.TryTakeFromResource))]
        [HarmonyPrefix]
        private static bool SkipSentryTake(Resource __0, ref bool __result)
        {
            if (__0?.ResourceCrate == null || !Sentries.IsSentry(__0.ResourceCrate.ResourceID))
            {
                return true;
            }
            __result = false;
            return false;
        }

        /// <summary>Re-arming from a container: the best weapon that isn't the sentry.</summary>
        [HarmonyPatch(typeof(ResourcesContainer), nameof(ResourcesContainer.GetBestWeapon))]
        [HarmonyPostfix]
        private static void BestWeapon(ResourcesContainer __instance, ref Weapon __result)
        {
            if (Sentries.IsSentry(__result))
            {
                __result = Sentries.BestWeaponWithoutSentry(__instance);
            }
        }
    }
}
