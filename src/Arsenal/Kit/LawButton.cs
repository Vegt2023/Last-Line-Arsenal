using System;
using System.Collections.Generic;
using System.Linq;
using Arsenal.Items;
using BepInEx.Configuration;
using Data.Resorces;
using GameInput.Installers;
using Gameplay.GameResources;
using Gameplay.Units;
using Gameplay.Units.Cursors;
using Gameplay.Units.Equipment;
using Gameplay.Units.Equipment.AccessoryResources;
using HarmonyLib;
using ScriptableObjectScripts.ResorceData;
using UI.InfoPanels;
using UI.InfoPanels.NestedUIElements;
using UI.Tooltips;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Arsenal.Kit
{
    /// <summary>
    /// The LAW as a squad item, like the game's grenades: LAWs sit in the squad's hold (not in a soldier's hands), and the squad
    /// panel gets a "Fire LAW" button next to "Throw grenade". Click it, then click the ground: one soldier fires one LAW there
    /// and the tube is used up. Under the hood it is a grenade-style accessory, and the game's grenade targeting cursor is
    /// lent to it while it is armed.
    /// NPCs (army soldiers) still carry the LAW as their gun and throw the tube away after one shot.
    /// </summary>
    internal static class LawButton
    {
        public static ConfigEntry<bool> CfgEnabled;
        public static ConfigEntry<float> CfgCooldown;

        public static void Bind(ConfigFile config)
        {
            CfgEnabled = config.Bind("Weapon.Law", "SquadItem", true,
                "The LAW is carried in the squad's hold and fired with its own button on the squad panel, like grenades. " +
                "Off = a soldier carries it as their gun. Takes effect after a restart.");
            CfgCooldown = config.Bind("Weapon.Law", "SquadCooldownSeconds", 3f,
                "After firing a LAW from the squad panel, the same soldier waits this long (game time) before firing another; " +
                "other squad members can fire meanwhile.");
        }

        public static ResourceID LawId { get; private set; } = ResourceID.None;
        public static bool Active => LawId != ResourceID.None;

        /// <summary>Registers the LAW as a squad accessory. Runs after Arsenal's items are added to the game's data.</summary>
        public static void Register(ResourcesDataContainer container)
        {
            if (container == null || !CfgEnabled.Value)
            {
                return;
            }
            WeaponDef def = Definitions.Weapons.FirstOrDefault(w => w.Key == "Law" && w.Available);
            if (def == null)
            {
                return;
            }
            var accessories = Reflect.Get<List<AccessoryResourceData>>(container, "accessories");
            if (accessories.Any(a => a != null && a.ResourceData != null && a.ResourceType == def.Id))
            {
                LawId = def.Id;
                return;
            }
            // Let the game index its weapons now, while the LAW is only a weapon: indexing later would list it twice.
            Weapon weapon = container.GetWeaponById(def.Id);
            if (weapon == null)
            {
                Plugin.Log.LogWarning("LAW button: the LAW isn't registered, so it stays a weapon.");
                return;
            }
            Reflect.Set(weapon, "accessoryUseOnly", true); // firing it uses up a LAW from the squad's hold, not ammo
            var data = ScriptableObject.CreateInstance<WeaponAccessoryResourceData>();
            data.name = "arsenal_law_accessory";
            Reflect.Set(data, "resourceData", weapon);
            Reflect.Set(data, "weapon", weapon);
            Reflect.Set(data, "minAmountToUse", 1f);
            Reflect.Set(data, "useAmountDecreaseOnUse", false);
            Reflect.Set(data, "singleUsePerCharacter", false);
            Reflect.Set(data, "checkOnResourceContainer", true); // the game makes the accessory when LAWs reach the hold (experimental build)
            Reflect.Set(data, "cooldownOnUse", Mathf.Max(0f, CfgCooldown.Value));
            accessories.Add(data);
            LawId = def.Id;
            Plugin.Log.LogInfo("LAW button: the LAW is a squad item.");
        }

        // ------------------------------------------------------------ the squad's LAWs

        private static readonly AccessTools.FieldRef<AccessoryHandler, Dictionary<ResourceID, AccessoryResource>> Accessories =
            AccessTools.FieldRefAccess<AccessoryHandler, Dictionary<ResourceID, AccessoryResource>>("_accessories");
        internal static readonly AccessTools.FieldRef<AccessoryHandler, Group> HandlerGroup =
            AccessTools.FieldRefAccess<AccessoryHandler, Group>("_group");
        internal static readonly Action<AccessoryResource, bool> SetReady =
            AccessTools.MethodDelegate<Action<AccessoryResource, bool>>(AccessTools.Method(typeof(AccessoryResource), "SetReadyToUse"));

        public static LawAccessoryResource GetLaw(AccessoryHandler handler) =>
            handler != null && Active && Accessories(handler).TryGetValue(LawId, out AccessoryResource law) ? law as LawAccessoryResource : null;

        public static AccessoryResource GetGrenades(AccessoryHandler handler) =>
            handler != null && Accessories(handler).TryGetValue(ResourceID.res_grenades, out AccessoryResource grenades) ? grenades : null;

        // ------------------------------------------------------------ the button

        private const string ButtonName = "ArsenalFireLawButton";
        private const string TooltipText = "Fire LAW\nClick the ground: one soldier fires a LAW from the squad's hold there. " +
                                           "Right-click to cancel.";

        private static readonly AccessTools.FieldRef<SquadPanelInfo, Button> GrenadeButton =
            AccessTools.FieldRefAccess<SquadPanelInfo, Button>("throwGrenadeButton");
        private static readonly Action<TooltipTriggerUI, string> SetTooltipText =
            AccessTools.MethodDelegate<Action<TooltipTriggerUI, string>>(AccessTools.Method(typeof(TooltipTriggerUI), "SetId"));

        private static readonly Dictionary<SquadPanelInfo, Button> Buttons = new Dictionary<SquadPanelInfo, Button>();

        /// <summary>The squad panel was built: add a copy of its grenade button, for the LAW.</summary>
        public static void AddButton(SquadPanelInfo panel)
        {
            if (!Active || panel == null || Buttons.ContainsKey(panel))
            {
                return;
            }
            Button grenade = GrenadeButton(panel);
            if (grenade == null)
            {
                return;
            }
            GameObject copy = Object.Instantiate(grenade.gameObject, grenade.transform.parent);
            copy.name = ButtonName;
            copy.transform.SetSiblingIndex(grenade.transform.GetSiblingIndex() + 1);
            Button button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => OnClicked(panel));

            Sprite icon = ResourcesDataContainer.Instance.GetWeaponById(LawId)?.SpriteUI;
            Image image = copy.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i != button.targetGraphic && i.sprite != null)
                          ?? button.targetGraphic as Image;
            if (image != null && icon != null)
            {
                image.sprite = icon;
                image.preserveAspect = true;
            }

            TooltipTextButtonAdder adder = copy.GetComponentInChildren<TooltipTextButtonAdder>(true);
            TooltipTriggerUI trigger = adder != null ? adder.TooltipTriggerUI : copy.GetComponentInChildren<TooltipTriggerUI>(true);
            if (adder != null)
            {
                Object.DestroyImmediate(adder); // it would put the grenade text back
            }
            if (trigger != null)
            {
                SetTooltipText?.Invoke(trigger, TooltipText);
            }
            copy.SetActive(false);
            Buttons[panel] = button;
            if (Arsenal.Debug.TestSpawner.Debug)
            {
                Plugin.Log.LogInfo($"LAW button added under '{grenade.transform.parent?.name}', icon on '{image?.name}'.");
            }
        }

        public static void RemoveButton(SquadPanelInfo panel) => Buttons.Remove(panel);

        /// <summary>Every frame the panel is open: the button shows while the squad has LAWs, greyed out on expeditions.</summary>
        public static void Refresh(SquadPanelInfo panel)
        {
            if (!Buttons.TryGetValue(panel, out Button button) || button == null)
            {
                return;
            }
            Group squad = panel.Squad;
            LawAccessoryResource law = squad != null ? GetLaw(squad.AccessoryHandler) : null;
            bool show = law != null && law.IsActive;
            if (button.gameObject.activeSelf != show)
            {
                button.gameObject.SetActive(show);
            }
            if (show)
            {
                bool usable = !squad.IsOnExpedition();
                if (button.interactable != usable)
                {
                    button.interactable = usable;
                }
            }
        }

        private static void OnClicked(SquadPanelInfo panel)
        {
            Group squad = panel != null ? panel.Squad : null;
            if (squad == null || squad.IsOnExpedition())
            {
                return;
            }
            GetLaw(squad.AccessoryHandler)?.Arm();
        }
    }

    /// <summary>
    /// The squad's LAWs. While armed, the game's grenade targeting works with the LAW instead (see the TryGetAccessoryResource
    /// patch): it draws the LAW's flight, and the click orders a soldier to fire one.
    /// </summary>
    internal sealed class LawAccessoryResource : AttackableAccessoryResource
    {
        private const SquadWeaponCursor.ControlState Targeting = SquadWeaponCursor.ControlState.AccessoryGrenadeManualTargeting;

        private readonly Zenject.SignalBus _signals;
        private readonly Controllers.InfoPanelController _panels;

        public LawAccessoryResource(Group group, AccessoryResourceData data, AccessoryHandler handler) : base(group, data, handler)
        {
            _signals = group.SignalBus;
            _panels = group.InfoPanelController;
            _signals?.Subscribe<SquadWeaponCursorSelectSignal>(OnCursorSignal);
            if (_panels != null)
            {
                _panels.PanelActionTriggered += OnPanelAction;
            }
        }

        public void Arm()
        {
            if (!IsActive)
            {
                return;
            }
            AccessoryResource grenades = LawButton.GetGrenades(Group.AccessoryHandler);
            if (grenades != null && grenades.IsReadyToUse)
            {
                LawButton.SetReady?.Invoke(grenades, false);
            }
            SetReadyToUse(true);
            _signals?.Fire(new SquadWeaponCursorSelectSignal(Targeting));
        }

        // The targeting cursor closed or switched to something else: disarm.
        private void OnCursorSignal(SquadWeaponCursorSelectSignal signal)
        {
            if (IsReadyToUse && signal.ControlState != Targeting)
            {
                SetReadyToUse(false);
            }
        }

        // The grenade button was pressed for this squad: grenades take over the cursor.
        private void OnPanelAction(UI.InfoPanels.SpecificPanelInfo panel, InfoPanelAction action)
        {
            if (IsReadyToUse && action == InfoPanelAction.ThrowGrenadeInfoPanelButton && panel is SquadPanelInfo squadPanel && squadPanel.Squad == Group)
            {
                SetReadyToUse(false);
            }
        }

        public override void Clear()
        {
            _signals?.TryUnsubscribe<SquadWeaponCursorSelectSignal>(OnCursorSignal);
            if (_panels != null)
            {
                _panels.PanelActionTriggered -= OnPanelAction;
            }
            base.Clear();
        }
    }
}
