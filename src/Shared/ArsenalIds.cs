namespace Arsenal
{
    /// <summary>
    /// New members for the game's enums. Shared by the preloader patcher (which adds them to the
    /// game's enums) and the plugin (which creates the data behind them).
    ///
    /// RULES:
    ///  - Never rename or renumber an entry once released: saves store these by NAME.
    ///  - Only add an ID once the thing behind it is actually implemented in the plugin.
    /// </summary>
    internal static class ArsenalIds
    {
        public const string ResourceEnum = "Gameplay.GameResources.ResourceID";
        public const string ResearchEnum = "Gameplay.Research.ResearchID";

        // Far above vanilla's values so a game update adding entries can't collide.
        public const int Base = 7100;

        // Items (ResourceID)
        public const string FireAxe = "eq_arsenal_fire_axe";
        public const string Sledgehammer = "eq_arsenal_sledgehammer";
        public const string RiotBaton = "eq_arsenal_riot_baton";
        public const string Pike = "eq_arsenal_pike";
        public const string GunHalberd = "eq_arsenal_gun_halberd";
        public const string OperatorRifle = "eq_arsenal_operator_rifle";
        public const string Smg = "eq_arsenal_smg";
        public const string Suppressor = "res_arsenal_suppressor";
        public const string SuppressedPistol = "eq_arsenal_suppressed_pistol";
        public const string SuppressedAssaultRifle = "eq_arsenal_suppressed_assault_rifle";
        public const string SuppressedSniperRifle = "eq_arsenal_suppressed_sniper_rifle";
        public const string SuppressedSmg = "eq_arsenal_suppressed_smg";
        public const string Minigun = "eq_arsenal_minigun";
        public const string SuppressedShotgun = "eq_arsenal_suppressed_shotgun";
        public const string OperatorArmor = "eq_arsenal_operator_armor";
        public const string GhillieSuit = "eq_arsenal_ghillie_suit";
        public const string MedicVest = "eq_arsenal_medic_vest";
        public const string HazmatSuit = "eq_arsenal_hazmat_suit";
        public const string EodSuit = "eq_arsenal_eod_suit";
        public const string CompoundBow = "eq_arsenal_compound_bow";
        public const string AntiMaterielRifle = "eq_arsenal_anti_materiel_rifle";
        public const string AntiMaterielCarbine = "eq_arsenal_anti_materiel_carbine";
        public const string Scope = "res_arsenal_scope";
        public const string TacticalGrip = "res_arsenal_tactical_grip";
        public const string SuppressedOperatorRifle = "eq_arsenal_suppressed_operator_rifle";
        public const string TacticalPistol = "eq_arsenal_tactical_pistol";
        public const string TacticalSmg = "eq_arsenal_tactical_smg";
        public const string TacticalShotgun = "eq_arsenal_tactical_shotgun";
        public const string TacticalAssaultRifle = "eq_arsenal_tactical_assault_rifle";
        public const string TacticalSniperRifle = "eq_arsenal_tactical_sniper_rifle";
        public const string TacticalOperatorRifle = "eq_arsenal_tactical_operator_rifle";
        public const string SuppressedTacticalPistol = "eq_arsenal_suppressed_tactical_pistol";
        public const string SuppressedTacticalSmg = "eq_arsenal_suppressed_tactical_smg";
        public const string SuppressedTacticalShotgun = "eq_arsenal_suppressed_tactical_shotgun";
        public const string SuppressedTacticalAssaultRifle = "eq_arsenal_suppressed_tactical_assault_rifle";
        public const string SuppressedTacticalSniperRifle = "eq_arsenal_suppressed_tactical_sniper_rifle";
        public const string SuppressedTacticalOperatorRifle = "eq_arsenal_suppressed_tactical_operator_rifle";
        // (the "tactical" ids above are the CQB builds; the tactical sniper is its Marksman build)
        public const string RedDot = "res_arsenal_red_dot";
        public const string Bayonet = "res_arsenal_bayonet";
        public const string MarksmanAssaultRifle = "eq_arsenal_marksman_assault_rifle";
        public const string SuppressedMarksmanAssaultRifle = "eq_arsenal_suppressed_marksman_assault_rifle";
        public const string MarksmanOperatorRifle = "eq_arsenal_marksman_operator_rifle";
        public const string SuppressedMarksmanOperatorRifle = "eq_arsenal_suppressed_marksman_operator_rifle";
        public const string SniperSmock = "eq_arsenal_sniper_smock";
        public const string SnubRevolver = "eq_arsenal_snub_revolver";
        public const string MagnumRevolver = "eq_arsenal_magnum_revolver";
        public const string MarksmanRevolver = "eq_arsenal_marksman_revolver";
        public const string MarksmanShotgun = "eq_arsenal_marksman_shotgun";
        public const string SuppressedMarksmanShotgun = "eq_arsenal_suppressed_marksman_shotgun";
        public const string Rpg = "eq_arsenal_rpg";
        public const string Law = "eq_arsenal_law";
        public const string GrenadeLauncher = "eq_arsenal_grenade_launcher";
        public const string RevolverGrenadeLauncher = "eq_arsenal_revolver_grenade_launcher";
        public const string Rifle20mm = "eq_arsenal_20mm_rifle";
        public const string MarksmanRifle20mm = "eq_arsenal_marksman_20mm_rifle";
        public const string HeavyGunnerArmor = "eq_arsenal_heavy_gunner_armor";
        public const string PoweredExoskeleton = "eq_arsenal_powered_exoskeleton";
        public const string RecoillessRifle90mm = "eq_arsenal_90mm_recoilless";
        public const string EodExoskeleton = "eq_arsenal_eod_exoskeleton";
        public const string Bipod = "res_arsenal_bipod"; // (Scope was "Scope & Bipod" until 0.18.0)
        public const string ReconGhillie = "eq_arsenal_recon_ghillie";
        public const string RepairKit = "res_arsenal_armour_repair_kit";
        public const string BoltRifle = "eq_arsenal_bolt_rifle"; // the sniper rifle without its scope
        public const string SuppressedBoltRifle = "eq_arsenal_suppressed_bolt_rifle";
        public const string CqbBoltRifle = "eq_arsenal_cqb_bolt_rifle";
        public const string SuppressedCqbBoltRifle = "eq_arsenal_suppressed_cqb_bolt_rifle";
        public const string SentryGun = "eq_arsenal_sentry_gun";
        public const string GauSentry = "eq_arsenal_gau8_sentry";
        public const string MarksmanHeavyMG = "eq_arsenal_marksman_hmg";
        public const string BullpupRifle = "eq_arsenal_bullpup_rifle";
        public const string SuppressedBullpupRifle = "eq_arsenal_suppressed_bullpup_rifle";
        public const string MarksmanBullpupRifle = "eq_arsenal_marksman_bullpup_rifle";
        public const string SuppressedMarksmanBullpupRifle = "eq_arsenal_suppressed_marksman_bullpup_rifle";
        public const string Usas12 = "eq_arsenal_usas12";
        public const string CqbUsas12 = "eq_arsenal_cqb_usas12";

        // Research (ResearchID)
        public const string SuppressorsResearch = "tech_arsenal_suppressors";
        public const string NightOpticsResearch = "tech_arsenal_night_optics";
        public const string ArcheryResearch = "tech_arsenal_archery";
        public const string ExoskeletonResearch = "tech_arsenal_exoskeleton";
        public const string AntiMaterielResearch = "tech_arsenal_anti_materiel";
        public const string LaunchersResearch = "tech_arsenal_launchers";
        public const string GunsmithingResearch = "tech_arsenal_gunsmithing";
        public const string OpticsResearch = "tech_arsenal_optics";
        public const string AutomatedDefencesResearch = "tech_arsenal_automated_defences";

        public static readonly IdEntry[] All =
        {
            new IdEntry(ResourceEnum, FireAxe, Base + 0),
            new IdEntry(ResourceEnum, Sledgehammer, Base + 1),
            new IdEntry(ResourceEnum, RiotBaton, Base + 2),
            new IdEntry(ResourceEnum, Pike, Base + 3),
            new IdEntry(ResourceEnum, GunHalberd, Base + 4),
            new IdEntry(ResourceEnum, OperatorRifle, Base + 5),
            new IdEntry(ResourceEnum, Smg, Base + 6),
            new IdEntry(ResourceEnum, Suppressor, Base + 7),
            new IdEntry(ResourceEnum, SuppressedPistol, Base + 8),
            new IdEntry(ResourceEnum, SuppressedAssaultRifle, Base + 9),
            new IdEntry(ResourceEnum, SuppressedSniperRifle, Base + 10),
            new IdEntry(ResourceEnum, SuppressedSmg, Base + 11),
            new IdEntry(ResourceEnum, Minigun, Base + 12),
            new IdEntry(ResourceEnum, SuppressedShotgun, Base + 13),
            new IdEntry(ResourceEnum, OperatorArmor, Base + 14),
            new IdEntry(ResourceEnum, GhillieSuit, Base + 15),
            new IdEntry(ResourceEnum, MedicVest, Base + 16),
            new IdEntry(ResourceEnum, HazmatSuit, Base + 17),
            new IdEntry(ResourceEnum, EodSuit, Base + 18),
            new IdEntry(ResourceEnum, CompoundBow, Base + 19),
            new IdEntry(ResourceEnum, AntiMaterielRifle, Base + 20),
            new IdEntry(ResourceEnum, AntiMaterielCarbine, Base + 21),
            new IdEntry(ResourceEnum, Scope, Base + 22),
            new IdEntry(ResourceEnum, TacticalGrip, Base + 23),
            new IdEntry(ResourceEnum, SuppressedOperatorRifle, Base + 24),
            new IdEntry(ResourceEnum, TacticalPistol, Base + 25),
            new IdEntry(ResourceEnum, TacticalSmg, Base + 26),
            new IdEntry(ResourceEnum, TacticalShotgun, Base + 27),
            new IdEntry(ResourceEnum, TacticalAssaultRifle, Base + 28),
            new IdEntry(ResourceEnum, TacticalSniperRifle, Base + 29),
            new IdEntry(ResourceEnum, TacticalOperatorRifle, Base + 30),
            new IdEntry(ResourceEnum, SuppressedTacticalPistol, Base + 31),
            new IdEntry(ResourceEnum, SuppressedTacticalSmg, Base + 32),
            new IdEntry(ResourceEnum, SuppressedTacticalShotgun, Base + 33),
            new IdEntry(ResourceEnum, SuppressedTacticalAssaultRifle, Base + 34),
            new IdEntry(ResourceEnum, SuppressedTacticalSniperRifle, Base + 35),
            new IdEntry(ResourceEnum, SuppressedTacticalOperatorRifle, Base + 36),
            new IdEntry(ResourceEnum, RedDot, Base + 37),
            new IdEntry(ResourceEnum, Bayonet, Base + 38),
            new IdEntry(ResourceEnum, MarksmanAssaultRifle, Base + 39),
            new IdEntry(ResourceEnum, SuppressedMarksmanAssaultRifle, Base + 40),
            new IdEntry(ResourceEnum, MarksmanOperatorRifle, Base + 41),
            new IdEntry(ResourceEnum, SuppressedMarksmanOperatorRifle, Base + 42),
            new IdEntry(ResourceEnum, SniperSmock, Base + 43),
            new IdEntry(ResourceEnum, SnubRevolver, Base + 44),
            new IdEntry(ResourceEnum, MagnumRevolver, Base + 45),
            new IdEntry(ResourceEnum, MarksmanRevolver, Base + 46),
            new IdEntry(ResourceEnum, MarksmanShotgun, Base + 47),
            new IdEntry(ResourceEnum, SuppressedMarksmanShotgun, Base + 48),
            new IdEntry(ResourceEnum, Rpg, Base + 49),
            new IdEntry(ResourceEnum, Law, Base + 50),
            new IdEntry(ResourceEnum, GrenadeLauncher, Base + 51),
            new IdEntry(ResourceEnum, RevolverGrenadeLauncher, Base + 52),
            new IdEntry(ResourceEnum, Rifle20mm, Base + 53),
            new IdEntry(ResourceEnum, MarksmanRifle20mm, Base + 54),
            new IdEntry(ResourceEnum, HeavyGunnerArmor, Base + 55),
            new IdEntry(ResourceEnum, PoweredExoskeleton, Base + 56),
            new IdEntry(ResourceEnum, RecoillessRifle90mm, Base + 57),
            new IdEntry(ResourceEnum, EodExoskeleton, Base + 58),
            new IdEntry(ResourceEnum, Bipod, Base + 59),
            new IdEntry(ResourceEnum, ReconGhillie, Base + 60),
            new IdEntry(ResourceEnum, RepairKit, Base + 61),
            new IdEntry(ResourceEnum, BoltRifle, Base + 62),
            new IdEntry(ResourceEnum, SuppressedBoltRifle, Base + 63),
            new IdEntry(ResourceEnum, CqbBoltRifle, Base + 64),
            new IdEntry(ResourceEnum, SuppressedCqbBoltRifle, Base + 65),
            new IdEntry(ResourceEnum, SentryGun, Base + 66),
            new IdEntry(ResourceEnum, GauSentry, Base + 67),
            new IdEntry(ResourceEnum, MarksmanHeavyMG, Base + 68),
            new IdEntry(ResourceEnum, BullpupRifle, Base + 69),
            new IdEntry(ResourceEnum, SuppressedBullpupRifle, Base + 70),
            new IdEntry(ResourceEnum, MarksmanBullpupRifle, Base + 71),
            new IdEntry(ResourceEnum, SuppressedMarksmanBullpupRifle, Base + 72),
            new IdEntry(ResourceEnum, Usas12, Base + 73),
            new IdEntry(ResourceEnum, CqbUsas12, Base + 74),

            new IdEntry(ResearchEnum, SuppressorsResearch, Base + 0),
            new IdEntry(ResearchEnum, NightOpticsResearch, Base + 1),
            new IdEntry(ResearchEnum, ArcheryResearch, Base + 2),
            new IdEntry(ResearchEnum, AntiMaterielResearch, Base + 3),
            new IdEntry(ResearchEnum, LaunchersResearch, Base + 5),
            new IdEntry(ResearchEnum, GunsmithingResearch, Base + 4),
            new IdEntry(ResearchEnum, ExoskeletonResearch, Base + 6),
            new IdEntry(ResearchEnum, OpticsResearch, Base + 7),
            new IdEntry(ResearchEnum, AutomatedDefencesResearch, Base + 8),
        };
    }

    internal readonly struct IdEntry
    {
        public readonly string EnumType;
        public readonly string Name;
        public readonly int Value;

        public IdEntry(string enumType, string name, int value)
        {
            EnumType = enumType;
            Name = name;
            Value = value;
        }
    }
}
