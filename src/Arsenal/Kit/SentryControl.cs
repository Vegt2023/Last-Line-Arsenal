using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Controllers.Time;
using Data.Building;
using Gameplay.Rebuilding;
using Gameplay.Rebuilding.Towers;
using Gameplay.Weather;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arsenal.Kit
{
    /// <summary>
    /// Sentry Control: a building (the repairman building's model) whose staff operate the colony's sentries. Each operator
    /// at work mans SentriesPerOperator sentries; a sentry tower that opens fire takes as many as it has (and the pool
    /// has left), and holds them until HoldSeconds after its last shot, so the operators follow the fight from tower to
    /// tower. A sentry with no operator free doesn't fire.
    /// Under the hood the building runs the game's weather-station work, minus the forecasting: that keeps its staff
    /// assignment, saving and power use the game's own. Its panel is the forecast panel, showing the operator count.
    /// </summary>
    internal static class SentryControl
    {
        public const string Id = "bld_arsenal_sentry_control";

        public static PlaceableObjectDraft Draft { get; private set; }

        private static ConfigEntry<bool> _enabled;
        private static ConfigEntry<int> _perOperator;
        private static ConfigEntry<float> _hold;
        private static ConfigEntry<string> _research;
        private static ConfigEntry<int> _minOperators;

        /// <summary>The fewest operators any Sentry Control takes, however small its building (the game gives small ones 1).</summary>
        public static int MinOperators => _minOperators?.Value ?? 1;

        private sealed class Lease
        {
            public int Count;
            public float Until; // game time
        }

        private static readonly HashSet<ForecastWork> Works = new HashSet<ForecastWork>();
        private static readonly Dictionary<StructureDefenceModule, Lease> Leases = new Dictionary<StructureDefenceModule, Lease>();
        private static readonly List<StructureDefenceModule> Expired = new List<StructureDefenceModule>();
        private static int _capacity, _operators;
        private static float _nextCount;

        public static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("SentryControl", "NeedsOperators", true,
                "Sentries need operators: staff at work in a Sentry Control building. Without one, sentries don't fire. " +
                "Off = sentries work on their own (and the building isn't added; takes effect on restart).");
            _perOperator = config.Bind("SentryControl", "SentriesPerOperator", 6,
                new ConfigDescription("Sentries one operator at work can man at a time.", new AcceptableValueRange<int>(1, 50)));
            if (Plugin.NewBalance)
            {
                _perOperator.BoxedValue = _perOperator.DefaultValue;
            }
            _hold = config.Bind("SentryControl", "HoldSeconds", 5f,
                new ConfigDescription("A tower keeps its operators this long (game seconds) after its last shot, then they're " +
                                      "free for another tower.", new AcceptableValueRange<float>(0f, 60f)));
            _minOperators = config.Bind("SentryControl", "MinOperators", 2,
                new ConfigDescription("The fewest operators a Sentry Control takes, however small its building (bigger buildings take more, " +
                                      "as the game sizes any workplace). Applies to a building when it's built or the save is loaded.",
                    new AcceptableValueRange<int>(1, 20)));
            _research = config.Bind("SentryControl", "UnlockedBy", "AutomatedDefences",
                "The Arsenal research that unlocks Sentry Control (its Key).");
        }

        public static bool Active => _enabled != null && _enabled.Value && Draft != null;

        public static bool IsOurs(Structure structure) =>
            Draft != null && structure != null && structure.Draft != null && structure.Draft.Id == Id;

        // ------------------------------------------------------------ the building

        /// <summary>Called once the game's building data is ready.</summary>
        public static void Create(BuildingsDatas buildings)
        {
            if (_enabled == null || !_enabled.Value || buildings == null)
            {
                return;
            }
            List<PlaceableObjectDraft> all = Reflect.Get<List<PlaceableObjectDraft>>(buildings, "allBuildingsDatas");
            PlaceableObjectDraft existing = all.FirstOrDefault(d => d != null && d.Id == Id);
            if (existing != null)
            {
                Draft = existing; // the building data outlives a scene
                return;
            }
            PlaceableObjectDraft source = all.FirstOrDefault(d => d != null && d.HasHandymanModule);
            if (source == null)
            {
                Plugin.Log.LogWarning("Sentry Control: the game's repairman building wasn't found, so there's no Sentry Control " +
                                      "and sentries need no operators.");
                return;
            }

            PlaceableObjectDraft draft = Object.Instantiate(source);
            draft.name = Id;
            Reflect.Set(draft, "id", Id);
            Reflect.Set(draft, "hasHandymanModule", false); // no repairs...
            Reflect.Set(draft, "hasWeatherModule", true);   // ...the weather station's work instead (forecasting off, see Patches.SentryControlPatches)
            Reflect.Set(draft, "_tooltipDescriptionTranslationKey", DescriptionKey);
            Sprite icon = Items.ItemRegistry.LoadIcon("SentryControl");
            if (icon != null)
            {
                Reflect.Set(draft, "poiSprite", icon);
            }
            Sprite concept = Items.ItemRegistry.LoadIcon("SentryControl_concept");
            if (concept != null)
            {
                Reflect.Set(draft, "conceptSprite", concept);
            }

            all.Insert(all.IndexOf(source) + 1, draft);
            foreach (BuildingMenu.BuildingMenuSection section in buildings.BuildingMenuSections)
            {
                List<PlaceableObjectDraft> listed = Reflect.Get<List<PlaceableObjectDraft>>(section, "placeableObjects");
                int at = listed?.IndexOf(source) ?? -1;
                if (at >= 0 && !listed.Contains(draft))
                {
                    listed.Insert(at + 1, draft);
                }
            }

            Items.ItemRegistry.Texts["Code.buildings_" + Id + "_name"] = "Sentry Control";
            Items.ItemRegistry.Texts[DescriptionKey] =
                "Screens, joysticks and radios for the colony's sentry guns. Each operator at work mans " + _perOperator.Value +
                " sentries at a time, moving to whichever towers are fighting. Sentries with no operator don't fire.";
            Items.ItemRegistry.Texts["Code.buildings_" + Id + "_description"] = Items.ItemRegistry.Texts[DescriptionKey]; // the building menu's tooltip
            Items.ItemRegistry.UnlockResearch[Id] = _research?.Value ?? "AutomatedDefences";
            Items.ItemRegistry.UnlockAlias[Id] = source.Id; // with that research unknown, it opens with the repairman building
            AccessTools.Method(typeof(PlaceableObjectDraft), "MyInit")?.Invoke(draft, null); // reads its name
            Draft = draft;
            Plugin.Log.LogInfo($"Sentry Control: added, a copy of {source.Id}.");
        }

        private static string DescriptionKey => "Code.buildings_" + Id + "_tooltip";

        public static void Register(ForecastWork work)
        {
            if (work != null && IsOurs(work.Structure))
            {
                Works.Add(work);
                _nextCount = 0f;
            }
        }

        public static void Unregister(ForecastWork work)
        {
            if (work != null && Works.Remove(work))
            {
                _nextCount = 0f;
            }
        }

        // ------------------------------------------------------------ the operators

        /// <summary>Sentries the operators at work can man (recounted twice a second).</summary>
        public static int Capacity
        {
            get
            {
                Recount();
                return _capacity;
            }
        }

        public static int Operators
        {
            get
            {
                Recount();
                return _operators;
            }
        }

        private static void Recount()
        {
            if (Time.unscaledTime < _nextCount)
            {
                return;
            }
            _nextCount = Time.unscaledTime + 0.5f;
            Works.RemoveWhere(w => w == null || !w.Structure);
            _operators = Works.Sum(w => w.WorkersWorking);
            _capacity = _operators * (_perOperator?.Value ?? 4);
        }

        /// <summary>
        /// A sentry tower about to fire wants <paramref name="wanted"/> sentries manned: returns how many are (all of them
        /// when operators aren't needed), and holds those operators for HoldSeconds.
        /// </summary>
        public static int Claim(StructureDefenceModule module, int wanted)
        {
            if (!Active)
            {
                return wanted;
            }
            float now = TimeController.GameplayTime;
            int used = InUse(module, now);
            int grant = Mathf.Clamp(Mathf.Min(wanted, Capacity - used), 0, wanted);
            if (grant > 0)
            {
                if (!Leases.TryGetValue(module, out Lease lease))
                {
                    Leases[module] = lease = new Lease();
                }
                lease.Count = grant;
                lease.Until = now + (_hold?.Value ?? 5f);
            }
            else
            {
                Leases.Remove(module);
            }
            return grant;
        }

        /// <summary>Sentries manned now (by towers other than <paramref name="except"/>); drops leases that ran out.</summary>
        private static int InUse(StructureDefenceModule except, float now)
        {
            int used = 0;
            Expired.Clear();
            foreach (KeyValuePair<StructureDefenceModule, Lease> pair in Leases)
            {
                if (pair.Key == null || pair.Value.Until < now)
                {
                    Expired.Add(pair.Key);
                }
                else if (pair.Key != except)
                {
                    used += pair.Value.Count;
                }
            }
            foreach (StructureDefenceModule gone in Expired)
            {
                Leases.Remove(gone);
            }
            return used;
        }

        public static int Manned => InUse(null, TimeController.GameplayTime);

        // ------------------------------------------------------------ its panel (the forecast panel, re-labelled)

        public static string PanelLabel => "Sentry operators:";

        public static string PanelText()
        {
            int capacity = Capacity;
            string text = $"{Operators} at work, manning {Manned} of {capacity} sentries ({Sentries.InstalledCount()} installed)";
            string power = SentryPower.TotalLine();
            if (power != null)
            {
                text += ". " + power;
            }
            string problems = Sentries.Problems();
            return problems == null ? text : text + ". " + problems;
        }

        /// <summary>Share of the operators' capacity in use, for the building's map icon.</summary>
        public static float Load()
        {
            int capacity = Capacity;
            return capacity > 0 ? Mathf.Clamp01((float)Manned / capacity) : 0f;
        }
    }
}
