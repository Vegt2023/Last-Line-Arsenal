using Arsenal.Debug;
using Arsenal.Items;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Arsenal
{
    [BepInPlugin(Guid, "Arsenal", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.arsenal.ifz";
        public const string Version = "0.28.0";

        private const int SoundDefaultsVersion = 10; // 10: GAU-8 impacts: gau8_impact.mp3 only, pitch and volume varied; 9: GAU-8 impacts: gau8_impact_01-02, a new one every second while shells land; 8: GAU-8 impacts play gau8_impact.mp3 once per burst; 7: the 90 mm plays cannon.mp3; 5: RPG and 90 mm play launch_01-03; 4: suppressed SMG plays supressed_smg_01-03
        private const int LookDefaultsVersion = 1; // 1: the user's picks from the look editor (0.18.3)
        private const int BalanceVersion = 22; // 22: Tactical Grip and Ghillie Suit take wood instead of planks; 21: one Sentry Control operator mans 6 sentries; 20: the Gun-Halberd is built from a polearm; 19: USAS-12 fires 5-shell bursts at its cyclic rate; 18: research tiers Optics and Automated Defences, research multipliers reset; 17: GAU-8 friendly fire as the game has it (SpareColony off); 16: GAU-8 safe zone 20 m; 15: sentry guns are built with a Scope and a Bipod (camera box, tripod); 14: GAU-8 shells fly straight (0.5° above the line to the target); 13: GAU-8 shells fly at 150 m/s; 12: GAU-8 Sentry bursts of 100 shells, sentry laser colours swapped; 11: the Marksman sniper is built from the Bolt Rifle (extended magazine, polymer chassis); 4: anti-materiel rifles need a Scope & Bipod; 5: the plain 20 mm rifle has a bipod; 6: grenade launchers fire arcing rounds; 7: exoskeleton draws fire 20 m, -10% indoors; 8: Scope and Bipod are separate kits; 9: guns are built with the kits their icons show; 10: rockets, 90 mm and 20 mm fire visible rounds

        internal static ManualLogSource Log;

        private ConfigEntry<bool> _debugTools;
        private ConfigEntry<KeyboardShortcut> _spawnerKey;
        private ConfigEntry<KeyboardShortcut> _addItemsKey;
        private ConfigEntry<float> _uiScale;
        private bool _tickFailed;

        private void Awake()
        {
            Log = Logger;

            _debugTools = Config.Bind("Debug", "EnableTestTools", true,
                "The Arsenal window (Ctrl+F8): the armour look editor, plus the testing tools when Debug is on.");
            TestSpawner.CfgDebug = Config.Bind("Debug", "ShowTestingTools", false,
                "Debug: show the testing tools in the Arsenal window (spawning groups, arming squads, adding items, ammo " +
                "cheats), enable the add-items hotkey and write BepInEx/Arsenal_dump.txt. Also a checkbox at the top of the window.");
            _spawnerKey = Config.Bind("Debug", "TestSpawnerHotkey", new KeyboardShortcut(KeyCode.F8, KeyCode.LeftControl),
                "Opens the test spawner: spawn infected/bandits at the cursor, arm selected squads with any weapon or armour.");
            _addItemsKey = Config.Bind("Debug", "AddItemsHotkey", new KeyboardShortcut(KeyCode.F9, KeyCode.LeftControl),
                "Press, then click a building to add 3 of every Arsenal item to it.");
            _uiScale = Config.Bind("Debug", "TestSpawnerScale", 1f,
                new ConfigDescription("Size of the test spawner window. Raise it on high-resolution screens.", new AcceptableValueRange<float>(0.75f, 3f)));

            foreach (ItemDef def in Definitions.AllItems)
            {
                def.Bind(Config);
            }
            // Bump when the default sound files change, so saved configs pick up the new sounds once.
            ConfigEntry<int> soundDefaults = Config.Bind("Internal", "SoundDefaultsVersion", 0,
                "Arsenal uses this to apply its new default sound settings after an update. Don't edit.");
            bool newSoundDefaults = soundDefaults.Value < SoundDefaultsVersion;
            if (newSoundDefaults)
            {
                foreach (WeaponDef def in Definitions.Weapons)
                {
                    def.ResetSoundSettings();
                }
                soundDefaults.Value = SoundDefaultsVersion;
                Log.LogInfo("Applied Arsenal's updated default weapon sounds.");
            }
            // Bump when item stats or recipes are rebalanced, so saved configs pick up the new numbers once.
            ConfigEntry<int> balance = Config.Bind("Internal", "BalanceVersion", 0,
                "Arsenal uses this to apply its rebalanced item stats and recipes after an update. Don't edit.");
            bool newBalance = balance.Value < BalanceVersion;
            NewBalance = newBalance;
            if (newBalance)
            {
                foreach (ItemDef def in Definitions.AllItems)
                {
                    def.ResetBalance();
                }
                balance.Value = BalanceVersion;
                Log.LogInfo("Applied Arsenal's rebalanced item stats and crafting costs.");
            }
            // Bump when armour look defaults change, so saved configs pick up the new looks once.
            ConfigEntry<int> looks = Config.Bind("Internal", "LookDefaultsVersion", 0,
                "Arsenal uses this to apply its updated armour looks after an update. Don't edit.");
            if (looks.Value < LookDefaultsVersion)
            {
                foreach (GearDef def in Definitions.Gears)
                {
                    def.ResetLook();
                }
                looks.Value = LookDefaultsVersion;
                Log.LogInfo("Applied Arsenal's updated armour looks.");
            }
            foreach (Tech.ResearchDef def in Definitions.Researches)
            {
                def.Bind(Config);
                if (newBalance)
                {
                    def.CfgTime.BoxedValue = def.CfgTime.DefaultValue;
                    def.CfgCost.BoxedValue = def.CfgCost.DefaultValue;
                }
            }
            Sounds.CustomSounds.Bind(Config);
            Kit.OperatorKit.BindLasers(Config);

            Kit.Repairs.Bind(Config);
            Kit.WorldLoot.Bind(Config);
            Kit.LawButton.Bind(Config);
            Kit.Launchers.Bind(Config);
            Kit.ShellImpacts.Bind(Config);
            Kit.UpperFloors.Bind(Config);
            Patches.WindTurbinePatches.Bind(Config);
            Kit.Sentries.Bind(Config, newSoundDefaults, newBalance);
            ItemRegistry.CfgSniperArt = Config.Bind("Interface", "BoltRifleArtForSniperRifle", true,
                "Draw the game's sniper rifle with Arsenal's bolt rifle art (the Bolt Rifle with a scope), to match its family.");
            ItemRegistry.CfgSniperFromBolt = Config.Bind("Recipes", "SniperRifleFromBoltRifle", true,
                "The game's sniper rifle recipe becomes Bolt Rifle + Scope (after Optics), with a recipe to take it apart again. " +
                "Off: the game's wood and metal recipe, plus a separate Bolt Rifle + Scope recipe.");
            ItemRegistry.CfgHeavyMgArt = Config.Bind("Interface", "NewArtForHeavyMG", true,
                "Draw the game's heavy MG with Arsenal's art, to match the Marksman Heavy MG and the sentry guns.");
            Tech.ResearchRegistry.CfgWeaponResearchArt = Config.Bind("Interface", "ArsenalArtForWeaponResearch", true,
                "The game's weapon researches show Arsenal's art for their gun (pistol, sniper rifle, heavy MG), like Arsenal's own researches.");
            Patches.TopBarPatches.Bind(Config);
            Patches.BannerPatches.Bind(Config);
            Kit.GroundIcons.Bind(Config);
            Kit.Gunsmith.Bind(Config);
            Kit.GunsmithScreen.Bind(Config);
            Kit.KitTimes.Bind(Config);
            Kit.SentryControl.Bind(Config);
            ItemRegistry.Init();
            Tech.ResearchRegistry.Init();
            int failed = ApplyPatches(new Harmony(Guid));
            Log.LogInfo(failed == 0 ? $"Arsenal {Version} loaded." : $"Arsenal {Version} loaded; {failed} hook(s) could not be installed (see warnings above) — the game may have changed.");
        }

        /// <summary>True on the first start after a BalanceVersion bump: settings bound later reset their balance values then.</summary>
        public static bool NewBalance { get; private set; }

        private static bool _sentryFailed;

        /// <summary>
        /// Installs each hook class on its own, so one the game has renamed or changed (a new build) costs only that
        /// feature instead of every hook after it.
        /// </summary>
        private static int ApplyPatches(Harmony harmony)
        {
            int failed = 0;
            foreach (System.Type type in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
            {
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (System.Exception e)
                {
                    failed++;
                    System.Exception inner = e.InnerException ?? e;
                    Log.LogWarning($"Hook {type.FullName} not installed: {inner.Message}");
                }
            }
            return failed;
        }

        private void Update()
        {
            Sounds.CustomSounds.Tick();
            Patches.ShotEchoes.Tick();
            try
            {
                Patches.SentryControlPatches.Refresh();
                Patches.SentryPowerPanels.Refresh();
            }
            catch (System.Exception e)
            {
                Log.LogWarning("Sentry Control panel update failed: " + e.Message);
            }
            try
            {
                Kit.Gunsmith.TryDumpUi();
            }
            catch (System.Exception e)
            {
                Log.LogWarning("Gunsmith screen dump failed: " + e.Message);
            }
            try
            {
                Kit.Launchers.Tick();
            }
            catch (System.Exception e)
            {
                Log.LogWarning("Launcher update failed: " + e.Message);
            }
            try
            {
                Kit.Sentries.Update();
            }
            catch (System.Exception e)
            {
                if (!_sentryFailed)
                {
                    _sentryFailed = true;
                    Log.LogWarning("Sentry update failed: " + e);
                }
            }
            try
            {
                Kit.OperatorKit.Tick();
            }
            catch (System.Exception e)
            {
                if (!_tickFailed)
                {
                    _tickFailed = true;
                    Log.LogWarning("Aiming lasers failed: " + e);
                }
            }
            if (!_debugTools.Value)
            {
                return;
            }
            if (_spawnerKey.Value.IsDown())
            {
                TestSpawner.Toggle();
            }
            if (TestSpawner.Debug && _addItemsKey.Value.IsDown())
            {
                TestSpawner.BeginAddItems();
            }
        }

        private void OnGUI()
        {
            if (_debugTools.Value)
            {
                TestSpawner.OnGUI(_uiScale.Value);
            }
        }
    }
}
