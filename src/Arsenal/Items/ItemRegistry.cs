using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using Data.Building;
using Data.Resorces;
using Gameplay.GameResources;
using Gameplay.InGameResources;
using Gameplay.Units.Combat;
using Gameplay.Units.Combat.Projectiles;
using Gameplay.Units.Equipment;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arsenal.Items
{
    /// <summary>
    /// Creates Arsenal's items inside the game's data containers. Every Inject* method is
    /// idempotent: the game's ScriptableObjects survive between save loads, so these can run
    /// many times per session.
    /// </summary>
    internal static class ItemRegistry
    {
        /// <summary>Our item id -> vanilla id whose attack animations it borrows.</summary>
        public static readonly Dictionary<ResourceID, ResourceID> LooksLike = new Dictionary<ResourceID, ResourceID>();

        /// <summary>Our item id -> vanilla id whose model the soldier holds.</summary>
        public static readonly Dictionary<ResourceID, ResourceID> ModelLike = new Dictionary<ResourceID, ResourceID>();

        /// <summary>Translation key -> English text.</summary>
        public static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();

        /// <summary>Our production id -> the vanilla production id whose unlock state it follows ("" = always unlocked).</summary>
        public static readonly Dictionary<string, string> UnlockAlias = new Dictionary<string, string>();

        /// <summary>Our production id -> the Arsenal research (ResearchID name) that unlocks it, if any.</summary>
        public static readonly Dictionary<string, string> UnlockResearch = new Dictionary<string, string>();

        /// <summary>Our item id -> vanilla id whose muzzle flash it uses.</summary>
        public static readonly Dictionary<ResourceID, ResourceID> FlashLike = new Dictionary<ResourceID, ResourceID>();

        /// <summary>Our item id -> vanilla id whose sounds it borrows.</summary>
        public static readonly Dictionary<ResourceID, ResourceID> SoundLike = new Dictionary<ResourceID, ResourceID>();

        /// <summary>Our weapons that show no muzzle flash.</summary>
        public static readonly HashSet<ResourceID> NoMuzzleFlash = new HashSet<ResourceID>();

        /// <summary>Hybrid weapon id -> its hidden melee profile (not a registered item).</summary>
        public static readonly Dictionary<ResourceID, Weapon> HybridMelee = new Dictionary<ResourceID, Weapon>();

        private static readonly Dictionary<ResourceID, WeaponDef> DefsById = new Dictionary<ResourceID, WeaponDef>();

        private static readonly Dictionary<ResourceID, GearDef> GearDefsById = new Dictionary<ResourceID, GearDef>();

        /// <summary>Stats block of each Arsenal weapon -> its definition (hit chance is computed on the stats alone).</summary>
        private static readonly Dictionary<CombatStats, WeaponDef> DefsByStats = new Dictionary<CombatStats, WeaponDef>();

        public static bool TryGetDef(CombatStats stats, out WeaponDef def)
        {
            def = null;
            return stats != null && DefsByStats.TryGetValue(stats, out def);
        }

        /// <summary>Our id -> the item data we created (the latest instance).</summary>
        private static readonly Dictionary<ResourceID, ResourceData> Created = new Dictionary<ResourceID, ResourceData>();

        private static readonly HashSet<ResourcePanelData> InjectedPanels = new HashSet<ResourcePanelData>();

        /// <summary>Game items Arsenal only gives a recipe (Electronics): shown like the game's own, not as Arsenal items.</summary>
        public static readonly HashSet<ResourceID> GameItems = new HashSet<ResourceID>();

        /// <summary>Listed in the top bar even when the colony has none: game items and Arsenal's materials.</summary>
        public static bool ShowsWhenEmpty(ItemDef def) =>
            GameItems.Contains(def.Id) || (def is MaterialDef material && material.PanelGroup.HasValue);

        private static bool _dumped;

        public static IEnumerable<ItemDef> ActiveItems => Definitions.AllItems.Where(d => d.Available);

        public static IEnumerable<WeaponDef> ActiveWeapons => Definitions.Weapons.Where(d => d.Available);

        public static bool IsArsenalItem(ResourceID id) => Created.ContainsKey(id);

        public static bool TryGetDef(ResourceID id, out WeaponDef def) => DefsById.TryGetValue(id, out def);

        public static bool TryGetGear(ResourceID id, out GearDef def) => GearDefsById.TryGetValue(id, out def);

        public static bool HasGear => GearDefsById.Count > 0;
        public static bool HasWeapons => DefsById.Count > 0;

        public static bool IsSilenced(Weapon weapon) =>
            weapon != null && DefsById.TryGetValue(weapon.ResourceType, out WeaponDef def) && def.IsSilenced;

        public static void Init()
        {
            foreach (ItemDef def in Definitions.AllItems)
            {
                if (!Enum.TryParse(def.IdName, out ResourceID id) || !Enum.IsDefined(typeof(ResourceID), id))
                {
                    Plugin.Log.LogError($"Item ID '{def.IdName}' is missing from the game. Is Arsenal.Patcher.dll in BepInEx/patchers?");
                    continue;
                }
                if (def.Template == ResourceID.None)
                {
                    Plugin.Log.LogError($"{def.Key}: its template item is missing; item skipped.");
                    continue;
                }
                def.Id = id;
                def.Available = true;
                Texts[def.TranslationKey] = def.Name;
                Texts[def.TranslationKey + "_description"] = def.Description;
                Texts[def.IdName] = def.Name; // warnings name an item by its bare ID ("No resources: ...")

                if (def is GearDef gear)
                {
                    GearDefsById[id] = gear;
                }
                if (def is WeaponDef weapon)
                {
                    DefsById[id] = weapon;
                    LooksLike[id] = ParseVanillaId(weapon.CfgAnimation.Value, weapon.LooksLike, def.Key);
                    ModelLike[id] = ParseVanillaId(weapon.CfgModel.Value, weapon.EffectiveModelLike, def.Key);
                    SoundLike[id] = weapon.EffectiveSoundLike;
                    FlashLike[id] = weapon.EffectiveFlashLike;
                    if (!weapon.MuzzleFlash)
                    {
                        NoMuzzleFlash.Add(id);
                    }
                }
            }
        }

        private static ResourceID ParseVanillaId(string text, ResourceID fallback, string key)
        {
            if (Enum.TryParse(text?.Trim(), out ResourceID id) && Enum.IsDefined(typeof(ResourceID), id) && !id.ToString().Contains("arsenal"))
            {
                return id;
            }
            Plugin.Log.LogWarning($"{key}: '{text}' is not a vanilla weapon id; using {fallback}.");
            return fallback;
        }

        // ------------------------------------------------------------------ items

        public static void InjectResources(ResourcesDataContainer container)
        {
            if (container == null)
            {
                return;
            }
            var resources = Reflect.Get<ResourceData[]>(container, "resources").ToList();
            _lookup = resources;
            bool weaponsSetup = Reflect.Get<bool>(container, "_weaponsSetup");
            bool gearsSetup = Reflect.Get<bool>(container, "_gearsSetup");
            int added = 0;

            foreach (ItemDef item in ActiveItems)
            {
                if (item is MaterialDef material)
                {
                    if (resources.FirstOrDefault(r => r != null && r.ResourceType == material.Id) is ResourceData existingMaterial)
                    {
                        // A game item we only give a recipe (Electronics): add our icon and description once.
                        if (existingMaterial.SpriteUI == null || !existingMaterial.SpriteUI.name.StartsWith("Arsenal_"))
                        {
                            Reflect.Set(existingMaterial, "idTranslation", material.TranslationKey);
                            Sprite icon = LoadIcon(material.Key);
                            if (icon != null)
                            {
                                icon.name = "Arsenal_" + material.Key;
                                Reflect.Set(existingMaterial, "spriteUI", icon);
                            }
                        }
                        Created[material.Id] = existingMaterial;
                        GameItems.Add(material.Id);
                        continue;
                    }
                    int materialIndex = resources.FindIndex(r => r != null && r.ResourceType == material.Template);
                    if (materialIndex < 0)
                    {
                        Plugin.Log.LogError($"{material.Key}: template item {material.Template} not found; item skipped.");
                        continue;
                    }
                    ResourceData created = CreateMaterial(material, resources[materialIndex]);
                    resources.Insert(materialIndex + 1, created);
                    Created[material.Id] = created;
                    added++;
                    continue;
                }

                if (item is GearDef gearDef)
                {
                    if (resources.FirstOrDefault(r => r != null && r.ResourceType == gearDef.Id) is ResourceData existingGear)
                    {
                        Created[gearDef.Id] = existingGear;
                        continue;
                    }
                    int gearIndex = resources.FindIndex(r => r != null && r.ResourceType == gearDef.Template);
                    if (gearIndex < 0 || !(resources[gearIndex] is Gear gearTemplate))
                    {
                        Plugin.Log.LogError($"{gearDef.Key}: template armour {gearDef.Template} not found; item skipped.");
                        continue;
                    }
                    Gear gear = CreateGear(gearDef, gearTemplate);
                    resources.Insert(gearIndex + 1, gear);
                    Created[gearDef.Id] = gear;
                    added++;
                    if (gearsSetup)
                    {
                        container.GearsData[gearDef.Id] = gear;
                    }
                    continue;
                }

                var def = (WeaponDef)item;
                if (def.HasMeleeMode && !HybridMelee.ContainsKey(def.Id))
                {
                    if (resources.FirstOrDefault(r => r != null && r.ResourceType == def.MeleeTemplate) is Weapon meleeTemplate)
                    {
                        HybridMelee[def.Id] = CreateMeleeProfile(def, meleeTemplate);
                    }
                    else
                    {
                        Plugin.Log.LogError($"{def.Key}: melee template {def.MeleeTemplate} not found; it will have no melee mode.");
                    }
                }

                ResourceData existing = resources.FirstOrDefault(r => r != null && r.ResourceType == def.Id);
                if (existing != null)
                {
                    Created[def.Id] = existing;
                    if (existing is Weapon existingWeapon && existingWeapon.Stats != null)
                    {
                        DefsByStats[existingWeapon.Stats] = def;
                    }
                    continue;
                }

                int templateIndex = resources.FindIndex(r => r != null && r.ResourceType == def.Template);
                if (templateIndex < 0 || !(resources[templateIndex] is Weapon template))
                {
                    Plugin.Log.LogError($"{def.Key}: template weapon {def.Template} not found; item skipped.");
                    continue;
                }

                Weapon weapon = CreateWeapon(def, template);
                resources.Insert(templateIndex + 1, weapon);
                Created[def.Id] = weapon;
                added++;

                if (weaponsSetup)
                {
                    container.WeaponsData[def.Id] = weapon;
                }
            }

            if (added > 0)
            {
                Reflect.Set(container, "resources", resources.ToArray());
                Plugin.Log.LogInfo($"Registered {added} new items.");
            }
            ReplaceVanillaIcons(resources);
        }

        /// <summary>The game's resources while ours are being added: ammo and explosion settings are borrowed from them.</summary>
        private static List<ResourceData> _lookup;

        private static Weapon CreateWeapon(WeaponDef def, Weapon template)
        {
            Weapon weapon = Object.Instantiate(template);
            weapon.name = def.IdName;
            weapon.hideFlags = HideFlags.DontUnloadUnusedAsset;

            Reflect.Set(weapon, "id", def.IdName);
            Reflect.Set(weapon, "idTranslation", def.TranslationKey);
            Reflect.Set(weapon, "resourceType", def.Id);
            Reflect.Set(weapon, "couldBeDuplicatedDuringScavenge", false);
            Reflect.Set(weapon, "speedDecreaseValue", def.CfgSpeedPenalty.Value);
            if (!def.IsUsableInVehicle)
            {
                Reflect.Set(weapon, "canUseInsideVehicle", false);
            }

            CombatStats stats = OwnStats(weapon, template);
            DefsByStats[stats] = def;
            ScaleStats(stats, def.CfgDamage.Value, def.CfgReach.Value, def.CfgAttackSpeed.Value, def.CfgInitiative.Value);
            Reflect.Set(stats, "choiceWeaponPriority", template.Stats.ChoiceWeaponPriority + def.CfgPriorityBonus.Value);
            if (def.CfgFarDamage != null)
            {
                Reflect.Scale(stats, "maxDmgReachDistance", def.CfgFarDamage.Value);
                Reflect.Scale(stats, "sharpshooterMaxDmgReachDistance", def.CfgFarDamage.Value);
            }

            if (def.CfgCloseRange != null)
            {
                foreach ((string close, string reach) in new[] { ("_closeRange", "_reach"), ("_closeRangeOnExpedition", "_reachOnExpedition") })
                {
                    float scaled = Reflect.Get<float>(stats, close) * def.CfgCloseRange.Value;
                    Reflect.Set(stats, close, Mathf.Min(scaled, Reflect.Get<float>(stats, reach) * 0.8f));
                }
            }
            if (def.CfgHitChance != null)
            {
                Reflect.Set(stats, "_minHitChance", Mathf.Clamp01(Reflect.Get<float>(stats, "_minHitChance") + def.CfgHitChance.Value));
            }
            ApplyAmmo(weapon, def);
            if (def.CfgExplosionRadius != null)
            {
                ApplyExplosive(weapon, def);
            }
            if (def.CfgMagazine != null)
            {
                int magazine = Reflect.Get<int>(weapon, "magazineCapacity");
                if (magazine > 0) // 0 = no magazine at all (the bow): keep it that way
                {
                    Reflect.Set(weapon, "magazineCapacity", Mathf.Max(1, Mathf.RoundToInt(magazine * def.CfgMagazine.Value)));
                }
            }
            if (def.CfgAmmoPerShot != null)
            {
                int ammoUsed = Reflect.Get<int>(weapon, "ammoAmountUsed");
                if (ammoUsed > 0)
                {
                    Reflect.Set(weapon, "ammoAmountUsed", Mathf.Max(1, Mathf.RoundToInt(ammoUsed * def.CfgAmmoPerShot.Value)));
                }
            }

            ApplyIdentity(weapon, def, template);
            return weapon;
        }

        private static Gear CreateGear(GearDef def, Gear template)
        {
            Gear gear = Object.Instantiate(template);
            gear.name = def.IdName;
            gear.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Reflect.Set(gear, "id", def.IdName);
            Reflect.Set(gear, "idTranslation", def.TranslationKey);
            Reflect.Set(gear, "resourceType", def.Id);
            Reflect.Set(gear, "couldBeDuplicatedDuringScavenge", false);
            Reflect.Set(gear, "distanceProtectionProbability", Mathf.Clamp01(def.CfgRanged.Value));
            Reflect.Set(gear, "meleeProtectionProbability", Mathf.Clamp01(def.CfgMelee.Value));
            Reflect.Set(gear, "hpInOneCrate", Mathf.Max(1f, def.CfgDurability.Value));
            Reflect.Set(gear, "speedDecreaseValue", def.CfgSpeedPenalty.Value);
            ApplyIdentity(gear, def, template);
            return gear;
        }

        private static ResourceData CreateMaterial(MaterialDef def, ResourceData template)
        {
            ResourceData item = Object.Instantiate(template);
            item.name = def.IdName;
            item.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Reflect.Set(item, "id", def.IdName);
            Reflect.Set(item, "idTranslation", def.TranslationKey);
            Reflect.Set(item, "resourceType", def.Id);
            Reflect.Set(item, "couldBeDuplicatedDuringScavenge", false);
            Reflect.Set(item, "dismountOutput", Array.Empty<ResourceQuantity>());
            // Only obtainable by crafting: keep it off traders' stock.
            Reflect.Set(item, "marketAvailable", false);
            Reflect.Set(item, "vendorSpawningAmountWeight", 0f);
            Reflect.Set(item, "vendorSpawningAmountWeightWhenOnSupplyList", 0f);
            ApplyIdentity(item, def, template);
            return item;
        }

        private static void ApplyIdentity(ResourceData item, ItemDef def, ResourceData template)
        {
            Reflect.Set(item, "uiDisplayOrder", template.UiDisplayOrder + 1);
            Sprite icon = LoadIcon(def.Key);
            if (icon != null)
            {
                icon.name = "Arsenal_" + def.Key;
                Reflect.Set(item, "spriteUI", icon);
            }
        }

        /// <summary>
        /// The melee half of a hybrid weapon. It keeps the melee template's item id, so swings use that
        /// weapon's animation and sounds; it is never added to storage or the item list.
        /// </summary>
        private static Weapon CreateMeleeProfile(WeaponDef def, Weapon template)
        {
            Weapon melee = Object.Instantiate(template);
            melee.name = def.IdName + "_melee";
            melee.hideFlags = HideFlags.DontUnloadUnusedAsset;
            CombatStats stats = OwnStats(melee, template);
            ScaleStats(stats, def.CfgMeleeDamage.Value, def.CfgMeleeReach.Value, def.CfgMeleeAttackSpeed.Value, 1f);
            return melee;
        }

        /// <summary>Instantiate normally deep-copies serialized classes, but make sure we never edit the template's stats.</summary>
        private static CombatStats OwnStats(Weapon weapon, Weapon template)
        {
            CombatStats stats = Reflect.Get<CombatStats>(weapon, "stats");
            if (ReferenceEquals(stats, template.Stats))
            {
                stats = Reflect.ShallowClone(stats);
                Reflect.Set(weapon, "stats", stats);
            }
            return stats;
        }

        /// <summary>Launchers: their own ammo (tank shells), magazine and rounds per shot, set outright.</summary>
        private static void ApplyAmmo(Weapon weapon, WeaponDef def)
        {
            if (def.AmmoType != ResourceID.None)
            {
                ResourceData ammo = _lookup?.FirstOrDefault(r => r != null && r.ResourceType == def.AmmoType);
                if (ammo != null)
                {
                    Reflect.Set(weapon, "ammoDraft", ammo);
                }
                else
                {
                    Plugin.Log.LogWarning($"{def.Key}: ammo {def.AmmoType} not found; it keeps {def.Template}'s ammo.");
                }
            }
            if (def.MagazineSize >= 0)
            {
                Reflect.Set(weapon, "magazineCapacity", def.MagazineSize);
            }
            if (def.AmmoUsed >= 0)
            {
                Reflect.Set(weapon, "ammoAmountUsed", def.AmmoUsed);
            }
        }

        /// <summary>
        /// Launchers explode where they hit, like the tank cannon. The layers an explosion hurts come from the tank
        /// cannon when it has them, else the game's own list for explosions, without the player's people.
        /// </summary>
        private static void ApplyExplosive(Weapon weapon, WeaponDef def)
        {
            if (def.IsArcing && ApplyArc(weapon, def))
            {
                return;
            }
            LayerMask mask = 0;
            bool fromCannon = false;
            if (_lookup?.FirstOrDefault(r => r != null && r.ResourceType == ResourceID.eq_tank_cannon) is Weapon cannon
                && cannon.ExplodeAfterHit && cannon.ExplosionSettings.mask != 0)
            {
                mask = cannon.ExplosionSettings.mask;
                fromCannon = true;
            }
            if (mask == 0)
            {
                mask = LayerMask.GetMask("Enemy", "Vehicles", "Building", "Tower", "Wall", "Gate");
            }
            var settings = new Gameplay.Explosives.Explosions.ExplosionSettings
            {
                delay = 0f, // set per shot from the flight time
                duration = 3f,
                radius = def.CfgExplosionRadius.Value,
                damage = def.CfgExplosionDamage.Value,
                mask = mask,
            };
            Reflect.Set(weapon, "useProjectile", false);
            Reflect.Set(weapon, "explodeAfterHit", true);
            Reflect.Set(weapon, "explosionSettings", settings);
            if (!_loggedMask)
            {
                _loggedMask = true;
                Plugin.Log.LogInfo($"Launcher blasts hit layers {mask.value} ({(fromCannon ? "the tank cannon's" : "Arsenal's list")}).");
            }
        }

        private static bool _loggedMask;

        /// <summary>
        /// Grenade launchers fire the mortar's projectile, re-tuned: a flatter, slower lob and a grenade-sized blast.
        /// It flies and explodes where it lands (the mortar's own hit prediction, with some scatter). False = no mortar
        /// to copy; the launcher then explodes on hit instead.
        /// </summary>
        private static bool ApplyArc(Weapon weapon, WeaponDef def)
        {
            Weapon mortar = _lookup?.FirstOrDefault(r => r != null && r.ResourceType == ResourceID.eq_mortar) as Weapon;
            var mortarSettings = mortar != null ? Reflect.Get<ProjectileResourceSettings>(mortar, "projectileResourceSettings") : null;
            if (mortarSettings?.ProjectileDraft == null)
            {
                Plugin.Log.LogWarning($"{def.Key}: the mortar's projectile wasn't found; it explodes on hit instead.");
                return false;
            }
            ProjectileDraft source = mortarSettings.ProjectileDraft;
            ProjectileDraft draft = Object.Instantiate(source);
            draft.name = def.IdName + "_round";
            draft.hideFlags = HideFlags.DontUnloadUnusedAsset;
            var blast = source.ExplosionSettings;
            blast.radius = def.CfgExplosionRadius.Value;
            blast.damage = def.CfgExplosionDamage.Value;
            blast.delay = 0f;
            Reflect.Set(draft, "explosionSettings", blast);
            Reflect.Set(draft, "explodeOnCollision", true);
            Reflect.Set(draft, "launchAngle", def.CfgLaunchAngle.Value);
            Reflect.Set(draft, "gravityFactor", -9.81f);
            Reflect.Set(draft, "speedModifier", 1f);
            Reflect.Set(draft, "delayOnLaunch", 0f);

            var settings = Reflect.ShallowClone(mortarSettings);
            Reflect.Set(settings, "projectileDraft", draft);
            float reach = weapon.Stats != null ? weapon.Stats.GetReach(false, 0f) : 85f;
            Reflect.Set(settings, "radiusOffsetToHitPrediction", def.BlastScatterValue * reach);

            Reflect.Set(weapon, "projectileResourceSettings", settings);
            Reflect.Set(weapon, "useProjectile", true);
            Arsenal.Kit.Launchers.RegisterRound(draft, def);
            Reflect.Set(weapon, "explodeAfterHit", false);
            if (!_loggedArc)
            {
                _loggedArc = true;
                Plugin.Log.LogInfo($"Arcing launchers copy the mortar's round (its angle {source.LaunchAngle}°, gravity {source.GravityFactor}, " +
                                   $"speed ×{source.SpeedModifier}, launch delay {source.DelayOnLaunch} s, blast {source.ExplosionRadius} m / " +
                                   $"{source.ExplosionDamage}, hit offset {mortarSettings.RadiusOffsetToHitPrediction}).");
            }
            return true;
        }

        private static bool _loggedArc;

        private static void ScaleStats(CombatStats stats, float damage, float reach, float attackSpeed, float initiative)
        {
            Reflect.Scale(stats, "_damage", damage);
            Reflect.Scale(stats, "maxDmgCloseDistance", damage);
            Reflect.Scale(stats, "maxDmgReachDistance", damage);
            Reflect.Scale(stats, "sharpshooterMaxDmgReachDistance", damage);

            Reflect.Scale(stats, "_reach", reach);
            Reflect.Scale(stats, "_reachOnExpedition", reach);

            Reflect.Scale(stats, "attackCooldownGTS", 1f / Mathf.Max(0.05f, attackSpeed));

            Reflect.Scale(stats, "_initiative", initiative);
            Reflect.Scale(stats, "minInitiativeRandomValue", initiative);
            Reflect.Scale(stats, "maxInitiativeRandomValue", initiative);
        }

        /// <summary>Loads icons/[folder/]key.png (or .jpg, for pictures) as a sprite; null when there is no such file.</summary>
        internal static Sprite LoadIcon(string key, string folder = null)
        {
            string dir = Path.Combine(Paths.PluginPath, "Arsenal", "icons");
            string path = Path.Combine(folder == null ? dir : Path.Combine(dir, folder), key + ".png");
            if (!File.Exists(path))
            {
                path = Path.ChangeExtension(path, ".jpg");
                if (!File.Exists(path))
                {
                    return null;
                }
            }
            try
            {
                var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!decoded.LoadImage(File.ReadAllBytes(path)))
                {
                    Object.Destroy(decoded);
                    return null;
                }
                // Icons are drawn far smaller than the file. Like the game's own icons, give them mipmaps
                // (pre-shrunk copies), or the GPU samples the full-size image and the edges come out jagged.
                var texture = new Texture2D(decoded.width, decoded.height, TextureFormat.RGBA32, true)
                {
                    name = "Arsenal_" + key,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    anisoLevel = 1,
                };
                texture.SetPixels32(decoded.GetPixels32());
                texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
                Object.Destroy(decoded);
                return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not load icon {path}: {e.Message}");
                return null;
            }
        }

        // ------------------------------------------------------------- recipes

        public static void InjectProductions(BuildingsDatas buildings)
        {
            if (buildings == null)
            {
                return;
            }
            int added = 0;

            foreach (ItemDef def in ActiveItems)
            {
                ResourceID recipeTemplate = def.EffectiveRecipeTemplate;
                bool found = false;
                foreach (PlaceableObjectDraft draft in buildings.GetAllBuildings())
                {
                    List<ProductionData> productions = draft?.ProductionsData?.productions;
                    if (productions == null)
                    {
                        continue;
                    }
                    if (productions.Any(p => p.Id == def.ProductionId))
                    {
                        found = true;
                        continue;
                    }

                    int index = productions.FindIndex(p => p.profit != null && p.profit.Any(part => part.type == recipeTemplate));
                    if (index < 0)
                    {
                        continue;
                    }

                    ProductionData template = productions[index];
                    int at = index + 1;
                    productions.Insert(at, CreateProduction(def, template, recipeTemplate, def.ProductionId, def.CfgRecipeCost.Value));
                    added++;
                    string alt = def.CfgAltRecipeCost?.Value;
                    if (!string.IsNullOrWhiteSpace(alt) && !productions.Any(p => p.Id == def.AltProductionId))
                    {
                        List<ProductionDataPart> altCost = ParseCost(alt, def.Key);
                        if (altCost != null)
                        {
                            productions.Insert(++at, CreateProduction(def, template, recipeTemplate, def.AltProductionId, alt));
                            added++;
                        }
                    }
                    List<ProductionDataPart> parts = ParseCost(def.CfgRecipeCost.Value, def.Key);
                    if (parts != null && Arsenal.Kit.Repairs.CanStrip(def, parts.Select(p => p.type)) && !productions.Any(p => p.Id == def.StripProductionId))
                    {
                        productions.Insert(++at, CreateStrip(def, template, parts));
                        added++;
                    }
                    found = true;
                }

                if (!found)
                {
                    Plugin.Log.LogWarning($"{def.Key}: no building crafts {recipeTemplate}, so {def.Name} can't be crafted.");
                }
            }

            added += InjectVanillaRecipes(buildings);
            added += ReworkSniperRecipe(buildings);
            Arsenal.Kit.KitTimes.Apply(buildings);

            if (added > 0)
            {
                Plugin.Log.LogInfo($"Added {added} crafting recipes.");
            }
        }

        /// <summary>Recipes that make a vanilla item from Arsenal parts, next to that item's own recipe.</summary>
        private static int InjectVanillaRecipes(BuildingsDatas buildings)
        {
            int added = 0;
            foreach (var recipe in Definitions.VanillaRecipes)
            {
                if (recipe.Id == ScopeBoltRifleId && CfgSniperFromBolt != null && CfgSniperFromBolt.Value)
                {
                    continue; // the game's own sniper recipe is this now
                }
                List<ProductionDataPart> cost = ParseCost(recipe.Cost, recipe.Id);
                if (cost == null || cost.Any(p => !Enum.IsDefined(typeof(ResourceID), p.type)))
                {
                    continue;
                }
                foreach (PlaceableObjectDraft draft in buildings.GetAllBuildings())
                {
                    List<ProductionData> productions = draft?.ProductionsData?.productions;
                    if (productions == null || productions.Any(p => p.Id == recipe.Id))
                    {
                        continue;
                    }
                    int index = productions.FindIndex(p => p.profit != null && p.profit.Any(part => part.type == recipe.Output));
                    if (index < 0)
                    {
                        continue;
                    }
                    ProductionData template = productions[index];
                    var production = new ProductionData
                    {
                        cost = cost.Select(CopyPart).ToList(),
                        totalProductionTime = template.totalProductionTime * recipe.Time,
                        TimeModificators = template.TimeModificators ?? new List<ModificatorDataPart>(),
                        isVirtual = template.isVirtual,
                        maxDayProductionPer100m3 = template.maxDayProductionPer100m3,
                        profit = template.profit.Where(p => p.type == recipe.Output).Select(CopyPart).ToList(),
                    };
                    Reflect.Set(production, "id", recipe.Id);
                    UnlockAlias[recipe.Id] = template.Id ?? "";
                    if (!string.IsNullOrEmpty(recipe.Research))
                    {
                        UnlockResearch[recipe.Id] = recipe.Research;
                    }
                    productions.Insert(index + 1, production);
                    added++;
                }
            }
            return added;
        }

        /// <summary>Draw the game's sniper rifle with the Bolt Rifle family's art (the bolt rifle with a scope).</summary>
        public static ConfigEntry<bool> CfgSniperArt;

        /// <summary>The game's sniper rifle recipe becomes Bolt Rifle + Scope, and gets a strip recipe.</summary>
        public static ConfigEntry<bool> CfgSniperFromBolt;

        /// <summary>Game recipes that also need an Arsenal research (content id -> research id name).</summary>
        public static readonly Dictionary<string, string> ExtraResearch = new Dictionary<string, string>();

        private const string ScopeBoltRifleId = "arsenal_prod_scope_bolt_rifle";
        private const string SniperRecipeId = "prod_sniper_rifle";
        private const string SniperStripId = "arsenal_prod_sniper_rifle_strip";
        private const float SniperFromBoltTime = 0.3f; // fitting a scope: 30% of the old recipe's time, like the kit builds

        /// <summary>
        /// The sniper rifle is the Bolt Rifle with a Scope, so its own recipe (wood and metal) becomes Bolt Rifle + Scope.
        /// The recipe keeps its id and its unlock (saves and other recipes refer to it) and also needs Optics.
        /// </summary>
        private static int ReworkSniperRecipe(BuildingsDatas buildings)
        {
            if (CfgSniperFromBolt == null || !CfgSniperFromBolt.Value
                || !Enum.TryParse(ArsenalIds.BoltRifle, out ResourceID bolt) || !Enum.TryParse(ArsenalIds.Scope, out ResourceID scope)
                || !Enum.IsDefined(typeof(ResourceID), bolt) || !Enum.IsDefined(typeof(ResourceID), scope))
            {
                return 0;
            }
            int added = 0;
            foreach (PlaceableObjectDraft draft in buildings.GetAllBuildings())
            {
                List<ProductionData> productions = draft?.ProductionsData?.productions;
                int index = productions?.FindIndex(p => p.Id == SniperRecipeId) ?? -1;
                if (index < 0)
                {
                    continue;
                }
                ProductionData sniper = productions[index];
                if (sniper.cost == null || !sniper.cost.Any(c => c.type == bolt))
                {
                    sniper.cost = new List<ProductionDataPart>
                    {
                        new ProductionDataPart { type = bolt, amount = 1, resourceModificators = new List<ModificatorDataPart>() },
                        new ProductionDataPart { type = scope, amount = 1, resourceModificators = new List<ModificatorDataPart>() },
                    };
                    sniper.totalProductionTime *= SniperFromBoltTime;
                    Plugin.Log.LogInfo("The sniper rifle is now made from a Bolt Rifle and a Scope.");
                }
                ExtraResearch[SniperRecipeId] = ArsenalIds.OpticsResearch;

                if (Arsenal.Kit.Repairs.CfgStripRecipes != null && Arsenal.Kit.Repairs.CfgStripRecipes.Value
                    && !productions.Any(p => p.Id == SniperStripId))
                {
                    var strip = new ProductionData
                    {
                        cost = new List<ProductionDataPart>
                        {
                            new ProductionDataPart { type = ResourceID.eq_sniper_rifle, amount = 1, resourceModificators = new List<ModificatorDataPart>() },
                        },
                        totalProductionTime = sniper.totalProductionTime * Arsenal.Kit.Repairs.CfgStripTime.Value,
                        TimeModificators = sniper.TimeModificators ?? new List<ModificatorDataPart>(),
                        isVirtual = sniper.isVirtual,
                        maxDayProductionPer100m3 = sniper.maxDayProductionPer100m3,
                        profit = sniper.cost.Select(CopyPart).ToList(),
                    };
                    Reflect.Set(strip, "id", SniperStripId);
                    UnlockAlias[SniperStripId] = SniperRecipeId;
                    productions.Insert(index + 1, strip);
                    added++;
                }
            }
            return added;
        }

        /// <summary>Draw the game's heavy MG with Arsenal's art, to match the Marksman Heavy MG and the sentries.</summary>
        public static ConfigEntry<bool> CfgHeavyMgArt;

        private static void ReplaceVanillaIcons(List<ResourceData> resources)
        {
            if (CfgSniperArt != null && CfgSniperArt.Value)
            {
                ReplaceIcon(resources, ResourceID.eq_sniper_rifle, "SniperRifle");
            }
            if (CfgHeavyMgArt != null && CfgHeavyMgArt.Value)
            {
                ReplaceIcon(resources, ResourceID.eq_hcal, "HeavyMG");
            }
        }

        /// <summary>A vanilla item's icon from icons/&lt;key&gt;.png (named Arsenal_&lt;key&gt;, so the banner swap finds it too).</summary>
        private static void ReplaceIcon(List<ResourceData> resources, ResourceID id, string key)
        {
            ResourceData data = resources.FirstOrDefault(r => r != null && r.ResourceType == id);
            if (data == null || (data.SpriteUI != null && data.SpriteUI.name == "Arsenal_" + key))
            {
                return;
            }
            Sprite icon = LoadIcon(key);
            if (icon != null)
            {
                icon.name = "Arsenal_" + key;
                Reflect.Set(data, "spriteUI", icon);
            }
        }

        private static ProductionData CreateProduction(ItemDef def, ProductionData template, ResourceID recipeTemplate, string id, string costText)
        {
            var production = new ProductionData
            {
                cost = ParseCost(costText, def.Key) ?? template.cost.Select(CopyPart).ToList(),
                totalProductionTime = template.totalProductionTime * def.CfgRecipeTime.Value,
                TimeModificators = template.TimeModificators ?? new List<ModificatorDataPart>(),
                isVirtual = template.isVirtual,
                maxDayProductionPer100m3 = template.maxDayProductionPer100m3,
                profit = new List<ProductionDataPart>
                {
                    new ProductionDataPart
                    {
                        type = def.Id,
                        amount = template.profit.First(p => p.type == recipeTemplate).amount,
                        resourceModificators = new List<ModificatorDataPart>(),
                    }
                },
            };
            Reflect.Set(production, "id", id);

            UnlockAlias[id] = template.Id ?? "";
            if (!string.IsNullOrEmpty(def.Research))
            {
                UnlockResearch[id] = def.Research;
            }
            return production;
        }

        /// <summary>Takes a kitted gun apart: the gun goes in, the gun and kits it was built from come out.</summary>
        private static ProductionData CreateStrip(ItemDef def, ProductionData template, List<ProductionDataPart> parts)
        {
            var production = new ProductionData
            {
                cost = new List<ProductionDataPart>
                {
                    new ProductionDataPart { type = def.Id, amount = 1, resourceModificators = new List<ModificatorDataPart>() },
                },
                totalProductionTime = template.totalProductionTime * def.CfgRecipeTime.Value * Arsenal.Kit.Repairs.CfgStripTime.Value,
                TimeModificators = template.TimeModificators ?? new List<ModificatorDataPart>(),
                isVirtual = template.isVirtual,
                maxDayProductionPer100m3 = template.maxDayProductionPer100m3,
                profit = parts.Select(CopyPart).ToList(),
            };
            Reflect.Set(production, "id", def.StripProductionId);
            UnlockAlias[def.StripProductionId] = template.Id ?? "";
            if (!string.IsNullOrEmpty(def.Research))
            {
                UnlockResearch[def.StripProductionId] = def.Research;
            }
            return production;
        }

        private static ProductionDataPart CopyPart(ProductionDataPart part) => new ProductionDataPart
        {
            type = part.type,
            amount = part.amount,
            resourceModificators = part.resourceModificators ?? new List<ModificatorDataPart>(),
        };

        private static List<ProductionDataPart> ParseCost(string text, string key)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }
            var parts = new List<ProductionDataPart>();
            foreach (string entry in text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = entry.Split(':');
                if (pair.Length != 2 || !Enum.TryParse(pair[0].Trim(), out ResourceID type) || !int.TryParse(pair[1].Trim(), out int amount))
                {
                    Plugin.Log.LogWarning($"{key}: can't read CraftCost entry '{entry}'; using the template recipe instead.");
                    return null;
                }
                parts.Add(new ProductionDataPart { type = type, amount = amount, resourceModificators = new List<ModificatorDataPart>() });
            }
            return parts.Count > 0 ? parts : null;
        }

        // ------------------------------------------------------------ UI lists

        /// <summary>
        /// Adds our items to the resource panel groups (top bar, storage panel, squad weapon picker) next to their templates;
        /// a material with a PanelGroup goes in that group instead (after its template if that is there, else last).
        /// </summary>
        public static void InjectPanel(ResourcePanelData panel)
        {
            if (panel == null || Created.Count == 0 || InjectedPanels.Contains(panel))
            {
                return;
            }
            InjectedPanels.Add(panel);

            var groups = Reflect.Get<List<ResourcePanelData.ResourcePanelGroup>>(panel, "resourceGroups");
            for (int i = 0; i < groups.Count; i++)
            {
                object boxed = groups[i];
                var items = Reflect.Get<ResourceData[]>(boxed, "resources");
                if (items == null)
                {
                    continue;
                }
                var list = items.ToList();
                bool changed = false;
                ResourcePanelData.ResourcesGroupType groupType = groups[i].GroupType;
                foreach (ItemDef def in ActiveItems)
                {
                    if (!Created.TryGetValue(def.Id, out ResourceData data) || list.Any(r => r != null && r.ResourceType == def.Id))
                    {
                        continue;
                    }
                    var own = (def as MaterialDef)?.PanelGroup;
                    if (own.HasValue && own.Value != groupType)
                    {
                        continue;
                    }
                    int index = list.FindIndex(r => r != null && r.ResourceType == def.Template);
                    if (index < 0)
                    {
                        if (!own.HasValue)
                        {
                            continue;
                        }
                        index = list.Count - 1;
                    }
                    else if (own.HasValue)
                    {
                        while (index + 1 < list.Count && list[index + 1] != null && Created.ContainsValue(list[index + 1]))
                        {
                            index++; // after the ones already added, so they keep their order
                        }
                    }
                    list.Insert(index + 1, data);
                    changed = true;
                    if (own.HasValue && groups[i].UseRepresentativeResources)
                    {
                        // The group's headline number adds up only its representative items: count this one too.
                        var counted = Reflect.Get<ResourceData[]>(boxed, "representativeResources");
                        if (counted != null && !counted.Any(r => r != null && r.ResourceType == def.Id))
                        {
                            Reflect.Set(boxed, "representativeResources", counted.Concat(new[] { data }).ToArray());
                        }
                    }
                }
                if (changed)
                {
                    Reflect.Set(boxed, "resources", list.ToArray());
                    groups[i] = (ResourcePanelData.ResourcePanelGroup)boxed;
                }
            }
        }

        // ---------------------------------------------------------------- dump

        /// <summary>Writes vanilla weapon/armour stats and weapon recipes to BepInEx/Arsenal_dump.txt, for balancing.</summary>
        public static void DumpOnce(ResourcesDataContainer container, BuildingsDatas buildings)
        {
            if (_dumped || container == null)
            {
                return;
            }
            _dumped = true;
            try
            {
                container.GetWeaponById(ResourceID.eq_pistol); // makes the container build its weapon/ammo tables
                var lines = new List<string> { "Arsenal data dump  (" + DateTime.Now + ")", "", "== Weapons ==" };
                string[] statFields =
                {
                    "_damage", "maxDmgCloseDistance", "maxDmgReachDistance", "_reach", "_reachOnExpedition", "_closeRange",
                    "_minHitChance", "attackCooldownGTS", "_initiative", "choiceWeaponPriority", "priorityInMeleeCombat",
                };
                foreach (Weapon w in container.Resources.OfType<Weapon>())
                {
                    CombatStats s = w.Stats;
                    string stats = s == null ? "" : string.Join(", ", statFields.Select(f => f + "=" + SafeGet(s, f)));
                    lines.Add($"{w.ResourceType}: melee={w.IsMelee} mag={SafeGet(w, "magazineCapacity")} ammoUsed={SafeGet(w, "ammoAmountUsed")} " +
                              $"ammo={(w.AmmoDraft != null ? w.AmmoDraft.ResourceType.ToString() : "-")} slow={w.SpeedDecreaseValue} " +
                              $"projectile={w.UseProjectile} inVehicle={w.CanUseInsideVehicle} | {stats}");
                }

                lines.Add("");
                lines.Add("== Gear ==");
                foreach (Gear g in container.Resources.OfType<Gear>())
                {
                    lines.Add($"{g.ResourceType}: ranged={g.DistanceProtectionProbability} melee={g.MeleeProtectionProbability} hpPerCrate={g.HpInOneCrate} slow={g.SpeedDecreaseValue}");
                }

                lines.Add("");
                lines.Add("== Recipes that make weapons, gear or ammo ==");
                if (buildings != null)
                {
                    foreach (PlaceableObjectDraft draft in buildings.GetAllBuildings())
                    {
                        List<ProductionData> productions = draft?.ProductionsData?.productions;
                        if (productions == null)
                        {
                            continue;
                        }
                        foreach (ProductionData p in productions)
                        {
                            if (p.profit == null || !p.profit.Any(part => IsGearOrWeaponOrAmmo(container, part.type)))
                            {
                                continue;
                            }
                            string cost = string.Join(", ", (p.cost ?? new List<ProductionDataPart>()).Select(c => c.type + ":" + c.amount));
                            string profit = string.Join(", ", p.profit.Select(c => c.type + ":" + c.amount));
                            lines.Add($"[{draft.Id}] {p.Id}: {cost} -> {profit}  time={p.totalProductionTime}");
                        }
                    }
                }

                File.WriteAllLines(Path.Combine(Paths.BepInExRootPath, "Arsenal_dump.txt"), lines);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Data dump failed: " + e);
            }
        }

        private static bool IsGearOrWeaponOrAmmo(ResourcesDataContainer container, ResourceID id)
        {
            ResourceData data = container.GetResourceDataByType(id);
            return data is Weapon || data is Gear || container.IsAmmo(id);
        }

        private static string SafeGet(object obj, string field)
        {
            try
            {
                return Reflect.Field(obj.GetType(), field).GetValue(obj)?.ToString() ?? "null";
            }
            catch
            {
                return "?";
            }
        }
    }
}
