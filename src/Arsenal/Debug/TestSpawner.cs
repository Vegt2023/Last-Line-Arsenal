using System;
using System.Collections.Generic;
using System.Linq;
using Arsenal.Items;
using BepInEx.Configuration;
using Commands;
using Data.Resorces;
using GameInput;
using GameInput.Debug;
using Gameplay.Buildings;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Characters;
using Gameplay.Units.Enemy;
using Gameplay.Units.Equipment;
using HarmonyLib;
using UnityEngine;

namespace Arsenal.Debug
{
    /// <summary>
    /// In-game testing window: spawn infected / bandit / other groups at the cursor (optionally
    /// armed with any weapon, including Arsenal ones), re-arm selected squads, and add Arsenal
    /// items to buildings. Uses the game's own developer-console spawning code.
    /// </summary>
    internal static class TestSpawner
    {
        private const int WindowId = 0x41525345; // "ARSE"

        private static readonly string[] Tabs = { "Infected", "Hostile humans", "Other", "Player" };
        private static readonly Fraction[][] TabFractions =
        {
            new[] { Fraction.Infected },
            new[] { Fraction.Bandits, Fraction.Bandits_ransom, Fraction.Army, Fraction.Provirus },
            new[] { Fraction.Survivors, Fraction.Immigrants, Fraction.Vendor, Fraction.Animals, Fraction.None },
            new[] { Fraction.Player },
        };

        private static GameConsoleCommandHandler _console;
        private static readonly List<Group> Spawned = new List<Group>();

        private static bool _visible;
        private static Rect _rect = new Rect(20, 80, 380, 620);
        private static Vector2 _draftScroll;
        private static int _tab;
        private static string _selectedDraft;
        private static int _size = 5;
        private static int _spawnWeapon; // 0 = group default
        private static int _armWeapon;
        private static int _gear;
        private static int _lookGear;
        private static string _status = "";
        private static bool _showAmmo;

        private static List<Weapon> _weapons = new List<Weapon>();
        private static List<Gear> _gears = new List<Gear>();
        private static string[] _weaponNames = Array.Empty<string>();
        private static string[] _gearNames = Array.Empty<string>();

        public static void Capture(GameConsoleCommandHandler handler)
        {
            _console = handler;
            Spawned.Clear();
        }

        public static void Toggle()
        {
            _visible = !_visible;
            if (_visible)
            {
                RefreshItemLists();
            }
        }

        public static void OnGUI(float scale)
        {
            if (!_visible)
            {
                return;
            }
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            _rect.height = 0f; // fit the contents (the ammo section opens and closes)
            _rect = GUILayout.Window(WindowId, _rect, DrawWindow, Debug ? "Arsenal test spawner" : "Arsenal");
            GUI.matrix = previous;
        }

        // ------------------------------------------------------------------ UI

        /// <summary>Shows the testing tools (spawning, arming squads, items, ammo). Off: only the armour look editor.</summary>
        public static ConfigEntry<bool> CfgDebug;

        public static bool Debug => CfgDebug != null && CfgDebug.Value;

        private static void DrawWindow(int id)
        {
            if (CfgDebug != null)
            {
                bool debug = GUILayout.Toggle(CfgDebug.Value, " Debug: show testing tools");
                if (debug != CfgDebug.Value)
                {
                    CfgDebug.Value = debug;
                }
            }
            if (!InGame(out GroupBuilder builder, out GroupsConfig groupsConfig))
            {
                GUILayout.Label("Load a game first.");
                DrawFooter();
                return;
            }

            if (Debug)
            {
                DrawTestTools(builder, groupsConfig);
            }
            DrawLookEditor();
            if (Debug)
            {
                DrawAmmo();
                GUILayout.Space(8);
                GUILayout.Label("— Items —");
                if (GUILayout.Button("Add 3 of each Arsenal item to a building — then click it"))
                {
                    BeginAddItems();
                }
            }

            DrawFooter();
        }

        /// <summary>Spawning groups and arming selected squads: testing only (shown with Debug on).</summary>
        private static void DrawTestTools(GroupBuilder builder, GroupsConfig groupsConfig)
        {
            GUILayout.Label("— Spawn a group —");
            _tab = GUILayout.Toolbar(_tab, Tabs);

            GroupDraft[] drafts = groupsConfig.GroupDrafts
                .Where(d => d != null && TabFractions[_tab].Contains(d.Fraction))
                .OrderBy(d => d.name)
                .ToArray();
            _draftScroll = GUILayout.BeginScrollView(_draftScroll, GUILayout.Height(170));
            foreach (GroupDraft draft in drafts)
            {
                bool selected = draft.name == _selectedDraft;
                if (GUILayout.Toggle(selected, draft.name, "Button") && !selected)
                {
                    _selectedDraft = draft.name;
                }
            }
            if (drafts.Length == 0)
            {
                GUILayout.Label("(none)");
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Size: " + _size, GUILayout.Width(60));
            _size = Mathf.RoundToInt(GUILayout.HorizontalSlider(_size, 1, 40));
            GUILayout.EndHorizontal();

            _spawnWeapon = ItemPicker("Weapon", _spawnWeapon, _weaponNames, "group default");

            GUI.enabled = _selectedDraft != null;
            if (GUILayout.Button(_selectedDraft == null ? "Pick a group type" : $"Spawn {_size} × {_selectedDraft} — then click the map"))
            {
                BeginSpawn(builder, groupsConfig.GetDraftByName(_selectedDraft));
            }
            GUI.enabled = true;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Kill spawned ({Spawned.Count(g => g != null)})"))
            {
                KillSpawned();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("— Selected squads —");
            _armWeapon = ItemPicker("Weapon", _armWeapon, _weaponNames, "none");
            GUI.enabled = _armWeapon > 0;
            if (GUILayout.Button("Give weapon to selected squads"))
            {
                ArmSelected(_weapons[_armWeapon - 1]);
            }
            GUI.enabled = true;
            _gear = ItemPicker("Armour", _gear, _gearNames, "none");
            GUI.enabled = _gear > 0;
            if (GUILayout.Button("Give armour to selected squads"))
            {
                EquipSelected(_gears[_gear - 1]);
            }
            GUI.enabled = true;

        }

        private static void DrawFooter()
        {
            GUILayout.FlexibleSpace();
            if (!string.IsNullOrEmpty(_status))
            {
                GUILayout.Label(_status);
            }
            if (GUILayout.Button("Close"))
            {
                _visible = false;
            }
            GUI.DragWindow();
        }

        /// <summary>
        /// Tries outfit / armour model / head combinations for Arsenal armour on the selected squads
        /// (they must wear it). Changes are saved to the config straight away.
        /// </summary>
        private static void DrawLookEditor()
        {
            GearDef[] defs = ItemRegistry.ActiveItems.OfType<GearDef>().ToArray();
            if (defs.Length == 0)
            {
                return;
            }
            GUILayout.Space(8);
            GUILayout.Label("— Armour look (selected squads wearing it) —");
            _lookGear = Mathf.Clamp(_lookGear, 0, defs.Length - 1);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◄", GUILayout.Width(28)))
            {
                _lookGear = (_lookGear - 1 + defs.Length) % defs.Length;
            }
            GUILayout.Label(defs[_lookGear].Name, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("►", GUILayout.Width(28)))
            {
                _lookGear = (_lookGear + 1) % defs.Length;
            }
            GUILayout.EndHorizontal();
            GearDef def = defs[_lookGear];
            bool changed = false;
            changed |= Stepper("Outfit", def.CfgLookClothes, -1, 10, "own clothes");
            changed |= Stepper("Armour", def.CfgLookChest, -1, 6, "riot gear");
            changed |= Stepper("Head", def.CfgLookHead, -1, 7, "game decides");
            if (changed)
            {
                int count = ForEachSelectedCharacter(c => Kit.OperatorKit.RefreshLook(c.CharacterTextureRandomizer));
                if (count > 0)
                {
                    _status = $"Look: outfit {def.CfgLookClothes.Value}, armour {def.CfgLookChest.Value}, head {def.CfgLookHead.Value} (saved)";
                }
            }
        }

        private static bool Stepper(string label, BepInEx.Configuration.ConfigEntry<int> entry, int min, int max, string minLabel)
        {
            int value = entry.Value;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label + ":", GUILayout.Width(60));
            if (GUILayout.Button("◄", GUILayout.Width(28)))
            {
                value = value <= min ? max : value - 1;
            }
            GUILayout.Label(value == min ? $"({minLabel})" : value.ToString(), GUILayout.ExpandWidth(true));
            if (GUILayout.Button("►", GUILayout.Width(28)))
            {
                value = value >= max ? min : value + 1;
            }
            GUILayout.EndHorizontal();
            if (value == entry.Value)
            {
                return false;
            }
            entry.Value = value;
            return true;
        }

        private static int ItemPicker(string label, int index, string[] names, string noneLabel)
        {
            int count = names.Length + 1;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label + ":", GUILayout.Width(60));
            if (GUILayout.Button("◄", GUILayout.Width(28)))
            {
                index = (index - 1 + count) % count;
            }
            GUILayout.Label(index == 0 ? $"({noneLabel})" : names[index - 1], GUILayout.ExpandWidth(true));
            if (GUILayout.Button("►", GUILayout.Width(28)))
            {
                index = (index + 1) % count;
            }
            GUILayout.EndHorizontal();
            return Mathf.Clamp(index, 0, names.Length);
        }

        // ------------------------------------------------------------- actions

        private static void BeginSpawn(GroupBuilder builder, GroupDraft draft)
        {
            if (draft == null)
            {
                return;
            }
            ResourceID weapon = _spawnWeapon == 0 ? ResourceID.None : _weapons[_spawnWeapon - 1].ResourceType;
            int size = _size;
            string label = $"{size} × {draft.name}" + (weapon == ResourceID.None ? "" : $" with {weapon}");

            CursorsManager.SelectCursor(new InstantiateObjectCursor(position =>
            {
                try
                {
                    Group group = builder.SpawnGroupAt(position, draft, size, weapon);
                    if (group != null)
                    {
                        Spawned.Add(group);
                    }
                    _status = "Spawned " + label;
                    Plugin.Log.LogInfo("Test spawner: spawned " + label);
                }
                catch (Exception e)
                {
                    _status = "Spawn failed: " + e.Message;
                    Plugin.Log.LogError("Test spawner: spawn failed: " + e);
                }
            }));
            _status = "Click the map to spawn " + label;
        }

        private static void KillSpawned()
        {
            int killed = 0;
            foreach (Group group in Spawned.Where(g => g != null).ToList())
            {
                try
                {
                    group.KillAllCharacters();
                    killed++;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Test spawner: could not kill a group: " + e.Message);
                }
            }
            Spawned.Clear();
            _status = $"Killed {killed} spawned group(s).";
        }

        private static void ArmSelected(Weapon weapon)
        {
            int count = ForEachSelectedCharacter(c => c.ItemsContainer.WeaponHandler.AssignWeapon(weapon, dropPreviousWeapon: false));
            _status = $"Gave {weapon.GetName()} to {count} squad member(s).";
        }

        private static void EquipSelected(Gear gear)
        {
            int count = ForEachSelectedCharacter(c => c.ItemsContainer.GearHandler.AssignGear(gear, 1f, dropPreviousGear: false));
            _status = $"Gave {gear.GetName()} to {count} squad member(s).";
        }

        private static int ForEachSelectedCharacter(Action<Character> action)
        {
            SquadsController squads = _console != null ? Reflect.Get<SquadsController>(_console, "_squadsController") : null;
            if (squads == null || squads.SelectedSquads.Count == 0)
            {
                _status = "Select a squad first.";
                return 0;
            }
            int count = 0;
            foreach (Group group in squads.SelectedSquads)
            {
                foreach (Character character in group.Characters)
                {
                    if (character?.ItemsContainer == null)
                    {
                        continue;
                    }
                    try
                    {
                        action(character);
                        count++;
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.LogWarning("Test spawner: " + e.Message);
                    }
                }
            }
            return count;
        }

        public static void BeginAddItems()
        {
            try
            {
                CursorsManager.SelectCursor(new InvokeActionOnClickable<Building>(building =>
                {
                    foreach (ItemDef def in ItemRegistry.ActiveItems)
                    {
                        building.ResourcesContainer.AddResource(def.Id, 3f, ResourceAddReason.None);
                    }
                    _status = "Added Arsenal items to " + building.name;
                    Plugin.Log.LogInfo("Test spawner: added Arsenal items to " + building.name);
                }));
                _status = "Click a building to add Arsenal items.";
            }
            catch (Exception e)
            {
                _status = "Only available during a game.";
                Plugin.Log.LogWarning("Test spawner: " + e.Message);
            }
        }

        // ------------------------------------------------------------- ammo

        private static readonly ResourceID[] AmmoTypes =
            { ResourceID.res_ammo, ResourceID.res_ammotank, ResourceID.res_fuel, ResourceID.res_grenades };

        private const int MaxAmmoRows = 12;

        /// <summary>Live ammo of the selected squads' members, with buttons to refill, empty or nearly empty it.</summary>
        private static void DrawAmmo()
        {
            GUILayout.Space(8);
            _showAmmo = GUILayout.Toggle(_showAmmo, _showAmmo ? " — Ammo (selected squads) —" : " — Ammo (click to show) —");
            if (!_showAmmo)
            {
                return;
            }
            List<Character> members = SelectedCharacters();
            if (members.Count == 0)
            {
                GUILayout.Label("Select a squad to see its ammo.");
            }
            for (int i = 0; i < members.Count && i < MaxAmmoRows; i++)
            {
                GUILayout.Label($"{i + 1}. {AmmoLine(members[i])}");
            }
            if (members.Count > MaxAmmoRows)
            {
                GUILayout.Label($"… and {members.Count - MaxAmmoRows} more");
            }

            GUI.enabled = members.Count > 0;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Refill"))
            {
                SetAmmo(members, AmmoFill.Full);
            }
            if (GUILayout.Button("1 shot left"))
            {
                SetAmmo(members, AmmoFill.OneShot);
            }
            if (GUILayout.Button("Empty"))
            {
                SetAmmo(members, AmmoFill.Empty);
            }
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            if (SaveHandler.SaveData != null)
            {
                bool infinite = GUILayout.Toggle(SaveHandler.SaveData.InfiniteAmmo, " Infinite ammo (the game's cheat; saved with the game)");
                if (infinite != SaveHandler.SaveData.InfiniteAmmo)
                {
                    SaveHandler.SaveData.InfiniteAmmo = infinite;
                    _status = infinite ? "Infinite ammo on." : "Infinite ammo off.";
                }
            }
            if (GUILayout.Button("Add 10 crates of every ammo type to a building — then click it"))
            {
                BeginAddAmmo();
            }
        }

        private static string AmmoLine(Character character)
        {
            Weapon weapon = character.ItemsContainer.WeaponHandler.CurrentWeapon;
            if (weapon == null)
            {
                return "(no weapon)";
            }
            string name = Label(weapon);
            if (weapon.IsMelee || !weapon.UsesAmmunition())
            {
                return $"{name}: no ammo needed";
            }
            ResourceCrate ammo = character.ItemsContainer.AmmunitionHandler?.Ammunition;
            if (ammo == null)
            {
                return $"{name}: ?";
            }
            float rounds = ammo.GetTrueQuantity();
            int shots = Mathf.FloorToInt(rounds / Mathf.Max(1, weapon.ammoAmountUsed));
            string unlimited = character.Draft != null && character.Draft.UnlimitedAmmo ? ", unlimited" : "";
            return $"{name}: {rounds:0}/{weapon.magazineCapacity} {AmmoName(ammo.ResourceID)} ({shots} shots, {weapon.ammoAmountUsed}/shot{unlimited})";
        }

        private static string AmmoName(ResourceID id)
        {
            switch (id)
            {
                case ResourceID.res_ammo: return "bullets";
                case ResourceID.res_ammotank: return "shells";
                case ResourceID.res_fuel: return "fuel";
                case ResourceID.res_grenades: return "grenades";
                default: return id.ToString();
            }
        }

        private enum AmmoFill { Full, OneShot, Empty }

        private static void SetAmmo(List<Character> members, AmmoFill fill)
        {
            int count = 0;
            foreach (Character character in members)
            {
                try
                {
                    Weapon weapon = character.ItemsContainer.WeaponHandler.CurrentWeapon;
                    ResourceCrate ammo = character.ItemsContainer.AmmunitionHandler?.Ammunition;
                    if (weapon == null || ammo == null || weapon.IsMelee || !weapon.UsesAmmunition())
                    {
                        continue;
                    }
                    float perRound = 1f / Mathf.Max(1f, ammo.ResourceID.GetTrueMaxQuantity());
                    switch (fill)
                    {
                        case AmmoFill.Full:
                            character.ItemsContainer.AmmunitionHandler.SetMaxAmmo();
                            break;
                        case AmmoFill.OneShot:
                            ammo.SetQuantity(Mathf.Min(ammo.MaxQuantity, weapon.ammoAmountUsed * perRound));
                            break;
                        case AmmoFill.Empty:
                            ammo.SetQuantity(0f);
                            break;
                    }
                    count++;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Test spawner ammo: " + e.Message);
                }
            }
            string what = fill == AmmoFill.Full ? "Refilled" : fill == AmmoFill.OneShot ? "Left one shot for" : "Emptied";
            _status = $"{what} {count} member(s). Squads refill from their stock, vehicle and nearby storage on their own.";
        }

        private static void BeginAddAmmo()
        {
            try
            {
                CursorsManager.SelectCursor(new InvokeActionOnClickable<Building>(building =>
                {
                    foreach (ResourceID id in AmmoTypes)
                    {
                        building.ResourcesContainer.AddResource(id, 10f, ResourceAddReason.None);
                    }
                    _status = "Added ammo to " + building.name;
                }));
                _status = "Click a building to add ammo.";
            }
            catch (Exception e)
            {
                _status = "Only available during a game.";
                Plugin.Log.LogWarning("Test spawner: " + e.Message);
            }
        }

        private static List<Character> SelectedCharacters()
        {
            var members = new List<Character>();
            SquadsController squads = _console != null ? Reflect.Get<SquadsController>(_console, "_squadsController") : null;
            if (squads == null)
            {
                return members;
            }
            foreach (Group group in squads.SelectedSquads)
            {
                if (group == null)
                {
                    continue;
                }
                foreach (Character character in group.Characters)
                {
                    if (character?.ItemsContainer != null && !character.IsDead())
                    {
                        members.Add(character);
                    }
                }
            }
            return members;
        }

        // ------------------------------------------------------------- helpers

        private static bool InGame(out GroupBuilder builder, out GroupsConfig groupsConfig)
        {
            builder = null;
            groupsConfig = null;
            if (_console == null)
            {
                return false;
            }
            builder = Reflect.Get<GroupBuilder>(_console, "_groupBuilder");
            groupsConfig = AccessTools.Field(typeof(GameConsoleCommandHandler), "_groupsConfig").GetValue(null) as GroupsConfig;
            return builder != null && groupsConfig != null && groupsConfig.GroupDrafts != null;
        }

        private static void RefreshItemLists()
        {
            ResourcesDataContainer container = ResourcesDataContainer.Instance;
            if (container == null)
            {
                return;
            }
            _weapons = container.Resources.OfType<Weapon>()
                .Where(w => !w.ResourceType.ToString().StartsWith("eq_inf_") && !w.ResourceType.ToString().StartsWith("eq_animal_"))
                .OrderBy(w => ItemRegistry.IsArsenalItem(w.ResourceType) ? 0 : 1)
                .ThenBy(w => w.UiDisplayOrder)
                .ToList();
            _gears = container.Resources.OfType<Gear>().OrderBy(g => g.UiDisplayOrder).ToList();
            _weaponNames = _weapons.Select(w => Label(w)).ToArray();
            _gearNames = _gears.Select(g => Label(g)).ToArray();
            _spawnWeapon = Mathf.Clamp(_spawnWeapon, 0, _weapons.Count);
            _armWeapon = Mathf.Clamp(_armWeapon, 0, _weapons.Count);
            _gear = Mathf.Clamp(_gear, 0, _gears.Count);
        }

        private static string Label(ResourceData data)
        {
            string name = data.GetName();
            string id = data.ResourceType.ToString();
            string prefix = ItemRegistry.IsArsenalItem(data.ResourceType) ? "★ " : "";
            return string.IsNullOrEmpty(name) || name == id ? prefix + id : $"{prefix}{name}";
        }
    }

    /// <summary>Grabs the game's developer-console handler when a game scene creates it.</summary>
    [HarmonyPatch]
    internal static class ConsoleHandlerCapturePatch
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods() =>
            AccessTools.GetDeclaredConstructors(typeof(GameConsoleCommandHandler));

        private static void Postfix(GameConsoleCommandHandler __instance) => TestSpawner.Capture(__instance);
    }
}
