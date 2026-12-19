using Verse;

namespace MedievalStealth
{
    public sealed class MedievalStealthSettings : ModSettings
    {
        public bool Enabled = true;
        public bool ShowDetectionMeters = true;
        public float SneakSpeedFactor = 0.65f;
        public float ViewRange = 24f;
        public float BaseDetectionRate = 0.22f;
        public float MaxDetectionSeconds = 3f;
        public float DetectionDecayPerSecond = 0.12f;
        public float DarknessVisibilityFloor = 0.25f;
        public float SneakVisibilityFactor = 0.30f;
        public float MovingVisibilityFactor = 0.85f;
        public float StationaryVisibilityFactor = 0.55f;
        public float PlantConcealmentWeight = 0.75f;
        public float CoverWeight = 0.75f;
        // Approved MFSF factors. Legacy prototype fields are retained separately to avoid double application.
        public float NormalMovingVisibility = 1f;
        public float NormalStationaryVisibility = 0.60f;
        public float SneakMovingVisibility = 0.40f;
        public float SneakStationaryVisibility = 0.25f;
        public float PlantVisibilityFloor = 0.35f;
        public float CoverVisibilityFloor = 0.50f;
        public float MinimumTargetVisibility = 0.05f;
        public float BodySizeVisibilityMin = 0.30f;
        public float BodySizeVisibilityMax = 2f;
        public int UpdateIntervalTicks = 30;
        public int KnowledgeMemoryTicks = 180;
        // Experimental map adapter budgets; final defaults require profiling.
        public bool PreserveVanillaExploration = true;
        public int OpacityInitCellsPerTick = 1024;
        public int OpacityChangesPerTick = 32;
        public int OpacityAuditCellsPerTick = 8;
        public int OpacitySourceRefreshPerTick = 2;
        public int MaskWorkUnitsPerLane = 24000;
        public int SightPawnChecksPerTick = 4;
        public int SightCleanupPerTick = 4;
        public int ViewHalfAngle = 100;
        public int CloseSightRadius = 2;
        public bool ForceCloseDetection = true;
        public bool WorkPatrolEnabled = true;
        public int PatrolDwellTicks = 120;
        public int ContactMaxGapTicks = 180;
        public int ContactCandidatesPerUpdate = 32;
        public int MaxContactsPerObserver = 128;
        // Experimental overlay; no object filtering or hidden-world snapshot yet.
        public bool ExperimentalFogOverlay = false;
        public bool ExperimentalPawnConcealment = false;
        public bool ExperimentalHiddenDamageText = false;
        public bool ExperimentalHiddenTargetMarkers = false;
        public bool ExperimentalCombatTargeting = false;
        public bool ExperimentalExistingAttackGuard = false;
        public int ExistingAttackGraceTicks = 60;
        public int ExistingAttackCheckTicks = 30;
        public bool ExperimentalLostContactSearch = false;
        public bool ExperimentalDelayedRaidNotice = false;
        public bool ExperimentalLookout = false;
        public int LookoutRadius = 40;
        public float LookoutEfficiency = 1.5f;
        public bool LookoutPenetrateWalls = true;
        public int LookoutShiftTicks = 2500;
        public bool LookoutAutoStaffing = true;
        public int LookoutRestTicks = 600;
        public bool LookoutAlarmEnabled = true;
        public int LookoutAlarmCooldownTicks = 6000;
        public bool WatchcrowAlarmEnabled = true;
        public int WatchcrowAlarmCooldownTicks = 6000;
        public int FacilityAlarmIntervalTicks = 120;
        public bool ExperimentalWatchcrow = false;
        public int WatchcrowRadius = 30;
        public float WatchcrowEfficiency = 1.2f;
        public bool WatchcrowPenetrateWalls = true;
        public float WatchcrowCapacity = 2f;
        public float WatchcrowDailyNutrition = 0.5f;
        public float WatchcrowRefillThreshold = 1f;
        public bool WatchcrowAllowPlants = true;
        public bool WatchcrowAllowMeat = true;
        public bool WatchcrowAllowMeals = false;
        public bool RaidNoticePause = true;
        public bool RaidNoticeShowFaction = true;
        public bool RaidNoticeOriginalText = false;
        public int RaidNoticeIntervalTicks = 120;
        public int RaidNoticeRetentionTicks = 180000;
        public int LostContactSearchTicks = 300;
        public int LostContactCooldownTicks = 600;
        public int LostContactSearchRadius = 3;
        public int LostContactDwellTicks = 30;
        public bool ExperimentalSneak = false;
        public bool ExperimentalNpcSneak = false;
        public float NpcSneakRaidProbability = 0.25f;
        public int NpcSneakDecisionTicks = 120;
        public bool ExperimentalAttackExposure = false;
        public bool ExperimentalMeleeContact = false;
        public int MeleeContactRadius = 2;
        public int MeleeContactTicks = 120;
        public bool ExperimentalHearing = false;
        public float AttackExposureMultiplier = 2f;
        public int AttackExposureTicks = 180;
        public int NoiseMeleeRadius = 8;
        public int NoiseBowRadius = 3;
        public int NoiseCrossbowRadius = 5;
        public int NoiseFirearmRadius = 30;
        public int NoiseUnknownRangedRadius = 0;
        public int NoiseFootstepRadius = 2;
        public int NoiseSneakFootstepRadius = 1;
        public int NoiseExplosionRadius = 35;
        public int NoiseDoorRadius = 3;
        public int NoiseFootstepInterval = 60;
        public int NoiseMemoryTicks = 180;
        public int NoiseUncertaintyCells = 3;
        public int NoiseQueueCapacity = 128;
        public int NoiseEventsPerTick = 4;
        public int NoiseListenersPerEvent = 128;
        public string NoiseBowOverrides = "";
        public string NoiseCrossbowOverrides = "";
        public string NoiseFirearmOverrides = "";
        // Map-type scope: preserve current all-map behavior by default.
        public bool FogScopePlayerHome = true;
        public bool FogScopeHostileSettlements = true;
        public bool FogScopeOtherSettlements = true;
        public bool FogScopeQuestOrEncounter = true;
        public bool FogScopeOtherMaps = true;
        public bool ShareVisionWithAllies = true;
        public int FactionSharingRefreshTicks = 60;
        public int KnownFogAlpha = 150;
        public int FogDirtyCellsPerFrame = 2048;
        public int FogChunksPerFrame = 4;
        public bool OverrideFacilityCosts = false;
        public string LookoutMaterialDef = "WoodLog";
        public int LookoutMaterialCount = 90;
        public string WatchcrowMaterialDef = "WoodLog";
        public int WatchcrowMaterialCount = 150;
        public bool PerformanceDiagnosticsEnabled = false;
        public int FacilityChecksPerTick = 2;
        public int FacilityCandidatesPerCheck = 256;
        public int PawnCandidatesPerCheck = 256;
        // Telescope tool settings (defaults follow the MFSF telescope spec).
        public int TelescopeAimTicks = 180;
        public int TelescopeRadius = 7;
        public int TelescopeMaxRange = 0;
        public int TelescopeCooldownTicks = 0;
        public float TelescopeMinSight = 0.01f;
        public float TelescopeMinManipulation = 0.01f;
        public bool TelescopeNpcAutoUse = true;
        public bool TelescopeShareWithAllies = true;
        public bool TelescopeHandheldRender = true;
        public float TelescopeNpcCarryChance = 0.35f;
        public int TelescopeNpcObserveTicks = 900;
        public int TelescopeNpcCooldownTicks = 1200;
        public int TelescopeChecksPerTick = 4;

        // Keep the ModSettings instance alive: Scribe and existing consumers
        // reference it. Defaults have one authoritative source: field initializers.
        public void ResetDefaults()
        {
            var defaults = new MedievalStealthSettings();
            Enabled = defaults.Enabled;
            ShowDetectionMeters = defaults.ShowDetectionMeters;
            SneakSpeedFactor = defaults.SneakSpeedFactor;
            ViewRange = defaults.ViewRange;
            BaseDetectionRate = defaults.BaseDetectionRate;
            MaxDetectionSeconds = defaults.MaxDetectionSeconds;
            DetectionDecayPerSecond = defaults.DetectionDecayPerSecond;
            DarknessVisibilityFloor = defaults.DarknessVisibilityFloor;
            SneakVisibilityFactor = defaults.SneakVisibilityFactor;
            MovingVisibilityFactor = defaults.MovingVisibilityFactor;
            StationaryVisibilityFactor = defaults.StationaryVisibilityFactor;
            PlantConcealmentWeight = defaults.PlantConcealmentWeight;
            CoverWeight = defaults.CoverWeight;
            NormalMovingVisibility = defaults.NormalMovingVisibility;
            NormalStationaryVisibility = defaults.NormalStationaryVisibility;
            SneakMovingVisibility = defaults.SneakMovingVisibility;
            SneakStationaryVisibility = defaults.SneakStationaryVisibility;
            PlantVisibilityFloor = defaults.PlantVisibilityFloor;
            CoverVisibilityFloor = defaults.CoverVisibilityFloor;
            MinimumTargetVisibility = defaults.MinimumTargetVisibility;
            BodySizeVisibilityMin = defaults.BodySizeVisibilityMin;
            BodySizeVisibilityMax = defaults.BodySizeVisibilityMax;
            UpdateIntervalTicks = defaults.UpdateIntervalTicks;
            KnowledgeMemoryTicks = defaults.KnowledgeMemoryTicks;
            PreserveVanillaExploration = defaults.PreserveVanillaExploration;
            OpacityInitCellsPerTick = defaults.OpacityInitCellsPerTick;
            OpacityChangesPerTick = defaults.OpacityChangesPerTick;
            OpacityAuditCellsPerTick = defaults.OpacityAuditCellsPerTick;
            OpacitySourceRefreshPerTick = defaults.OpacitySourceRefreshPerTick;
            MaskWorkUnitsPerLane = defaults.MaskWorkUnitsPerLane;
            SightPawnChecksPerTick = defaults.SightPawnChecksPerTick;
            SightCleanupPerTick = defaults.SightCleanupPerTick;
            ViewHalfAngle = defaults.ViewHalfAngle;
            CloseSightRadius = defaults.CloseSightRadius;
            ForceCloseDetection = defaults.ForceCloseDetection;
            WorkPatrolEnabled = defaults.WorkPatrolEnabled;
            PatrolDwellTicks = defaults.PatrolDwellTicks;
            ContactMaxGapTicks = defaults.ContactMaxGapTicks;
            ContactCandidatesPerUpdate = defaults.ContactCandidatesPerUpdate;
            MaxContactsPerObserver = defaults.MaxContactsPerObserver;
            ExperimentalFogOverlay = defaults.ExperimentalFogOverlay;
            ExperimentalPawnConcealment = defaults.ExperimentalPawnConcealment;
            ExperimentalHiddenDamageText = defaults.ExperimentalHiddenDamageText;
            ExperimentalHiddenTargetMarkers = defaults.ExperimentalHiddenTargetMarkers;
            ExperimentalCombatTargeting = defaults.ExperimentalCombatTargeting;
            ExperimentalExistingAttackGuard = defaults.ExperimentalExistingAttackGuard;
            ExistingAttackGraceTicks = defaults.ExistingAttackGraceTicks;
            ExistingAttackCheckTicks = defaults.ExistingAttackCheckTicks;
            ExperimentalLostContactSearch = defaults.ExperimentalLostContactSearch;
            ExperimentalDelayedRaidNotice = defaults.ExperimentalDelayedRaidNotice;
            ExperimentalLookout = defaults.ExperimentalLookout;
            LookoutRadius = defaults.LookoutRadius;
            LookoutEfficiency = defaults.LookoutEfficiency;
            LookoutPenetrateWalls = defaults.LookoutPenetrateWalls;
            LookoutShiftTicks = defaults.LookoutShiftTicks;
            LookoutAutoStaffing = defaults.LookoutAutoStaffing;
            LookoutRestTicks = defaults.LookoutRestTicks;
            LookoutAlarmEnabled = defaults.LookoutAlarmEnabled;
            LookoutAlarmCooldownTicks = defaults.LookoutAlarmCooldownTicks;
            WatchcrowAlarmEnabled = defaults.WatchcrowAlarmEnabled;
            WatchcrowAlarmCooldownTicks = defaults.WatchcrowAlarmCooldownTicks;
            FacilityAlarmIntervalTicks = defaults.FacilityAlarmIntervalTicks;
            ExperimentalWatchcrow = defaults.ExperimentalWatchcrow;
            WatchcrowRadius = defaults.WatchcrowRadius;
            WatchcrowEfficiency = defaults.WatchcrowEfficiency;
            WatchcrowPenetrateWalls = defaults.WatchcrowPenetrateWalls;
            WatchcrowCapacity = defaults.WatchcrowCapacity;
            WatchcrowDailyNutrition = defaults.WatchcrowDailyNutrition;
            WatchcrowRefillThreshold = defaults.WatchcrowRefillThreshold;
            WatchcrowAllowPlants = defaults.WatchcrowAllowPlants;
            WatchcrowAllowMeat = defaults.WatchcrowAllowMeat;
            WatchcrowAllowMeals = defaults.WatchcrowAllowMeals;
            RaidNoticePause = defaults.RaidNoticePause;
            RaidNoticeShowFaction = defaults.RaidNoticeShowFaction;
            RaidNoticeOriginalText = defaults.RaidNoticeOriginalText;
            RaidNoticeIntervalTicks = defaults.RaidNoticeIntervalTicks;
            RaidNoticeRetentionTicks = defaults.RaidNoticeRetentionTicks;
            LostContactSearchTicks = defaults.LostContactSearchTicks;
            LostContactCooldownTicks = defaults.LostContactCooldownTicks;
            LostContactSearchRadius = defaults.LostContactSearchRadius;
            LostContactDwellTicks = defaults.LostContactDwellTicks;
            ExperimentalSneak = defaults.ExperimentalSneak;
            ExperimentalNpcSneak = defaults.ExperimentalNpcSneak;
            NpcSneakRaidProbability = defaults.NpcSneakRaidProbability;
            NpcSneakDecisionTicks = defaults.NpcSneakDecisionTicks;
            ExperimentalAttackExposure = defaults.ExperimentalAttackExposure;
            ExperimentalMeleeContact = defaults.ExperimentalMeleeContact;
            MeleeContactRadius = defaults.MeleeContactRadius;
            MeleeContactTicks = defaults.MeleeContactTicks;
            ExperimentalHearing = defaults.ExperimentalHearing;
            AttackExposureMultiplier = defaults.AttackExposureMultiplier;
            AttackExposureTicks = defaults.AttackExposureTicks;
            NoiseMeleeRadius = defaults.NoiseMeleeRadius;
            NoiseBowRadius = defaults.NoiseBowRadius;
            NoiseCrossbowRadius = defaults.NoiseCrossbowRadius;
            NoiseFirearmRadius = defaults.NoiseFirearmRadius;
            NoiseUnknownRangedRadius = defaults.NoiseUnknownRangedRadius;
            NoiseFootstepRadius = defaults.NoiseFootstepRadius;
            NoiseSneakFootstepRadius = defaults.NoiseSneakFootstepRadius;
            NoiseExplosionRadius = defaults.NoiseExplosionRadius;
            NoiseDoorRadius = defaults.NoiseDoorRadius;
            NoiseFootstepInterval = defaults.NoiseFootstepInterval;
            NoiseMemoryTicks = defaults.NoiseMemoryTicks;
            NoiseUncertaintyCells = defaults.NoiseUncertaintyCells;
            NoiseQueueCapacity = defaults.NoiseQueueCapacity;
            NoiseEventsPerTick = defaults.NoiseEventsPerTick;
            NoiseListenersPerEvent = defaults.NoiseListenersPerEvent;
            NoiseBowOverrides = defaults.NoiseBowOverrides;
            NoiseCrossbowOverrides = defaults.NoiseCrossbowOverrides;
            NoiseFirearmOverrides = defaults.NoiseFirearmOverrides;
            FogScopePlayerHome = defaults.FogScopePlayerHome;
            FogScopeHostileSettlements = defaults.FogScopeHostileSettlements;
            FogScopeOtherSettlements = defaults.FogScopeOtherSettlements;
            FogScopeQuestOrEncounter = defaults.FogScopeQuestOrEncounter;
            FogScopeOtherMaps = defaults.FogScopeOtherMaps;
            ShareVisionWithAllies = defaults.ShareVisionWithAllies;
            FactionSharingRefreshTicks = defaults.FactionSharingRefreshTicks;
            KnownFogAlpha = defaults.KnownFogAlpha;
            FogDirtyCellsPerFrame = defaults.FogDirtyCellsPerFrame;
            FogChunksPerFrame = defaults.FogChunksPerFrame;
            OverrideFacilityCosts = defaults.OverrideFacilityCosts;
            LookoutMaterialDef = defaults.LookoutMaterialDef;
            LookoutMaterialCount = defaults.LookoutMaterialCount;
            WatchcrowMaterialDef = defaults.WatchcrowMaterialDef;
            WatchcrowMaterialCount = defaults.WatchcrowMaterialCount;
            PerformanceDiagnosticsEnabled = defaults.PerformanceDiagnosticsEnabled;
            FacilityChecksPerTick = defaults.FacilityChecksPerTick;
            FacilityCandidatesPerCheck = defaults.FacilityCandidatesPerCheck;
            PawnCandidatesPerCheck = defaults.PawnCandidatesPerCheck;
            TelescopeAimTicks = defaults.TelescopeAimTicks;
            TelescopeRadius = defaults.TelescopeRadius;
            TelescopeMaxRange = defaults.TelescopeMaxRange;
            TelescopeCooldownTicks = defaults.TelescopeCooldownTicks;
            TelescopeMinSight = defaults.TelescopeMinSight;
            TelescopeMinManipulation = defaults.TelescopeMinManipulation;
            TelescopeNpcAutoUse = defaults.TelescopeNpcAutoUse;
            TelescopeShareWithAllies = defaults.TelescopeShareWithAllies;
            TelescopeHandheldRender = defaults.TelescopeHandheldRender;
            TelescopeNpcCarryChance = defaults.TelescopeNpcCarryChance;
            TelescopeNpcObserveTicks = defaults.TelescopeNpcObserveTicks;
            TelescopeNpcCooldownTicks = defaults.TelescopeNpcCooldownTicks;
            TelescopeChecksPerTick = defaults.TelescopeChecksPerTick;
            Normalize();
        }

        public void Normalize()
        {
            SneakSpeedFactor = SettingsValuePolicy.Clamp(SneakSpeedFactor, 0.05f, 1f, 0.65f);
            ViewRange = SettingsValuePolicy.Clamp(ViewRange, 1f, 128f, 24f);
            BaseDetectionRate = SettingsValuePolicy.Clamp(BaseDetectionRate, 0f, 10f, 0.22f);
            MaxDetectionSeconds = SettingsValuePolicy.Clamp(MaxDetectionSeconds, 0.5f, 30f, 3f);
            DetectionDecayPerSecond = SettingsValuePolicy.Clamp(DetectionDecayPerSecond, 0f, 10f, 0.12f);
            DarknessVisibilityFloor = SettingsValuePolicy.Clamp(DarknessVisibilityFloor, 0f, 1f, 0.25f);
            SneakVisibilityFactor = SettingsValuePolicy.Clamp(SneakVisibilityFactor, 0f, 1f, 0.30f);
            MovingVisibilityFactor = SettingsValuePolicy.Clamp(MovingVisibilityFactor, 0f, 1f, 0.85f);
            StationaryVisibilityFactor = SettingsValuePolicy.Clamp(StationaryVisibilityFactor, 0f, 1f, 0.55f);
            PlantConcealmentWeight = SettingsValuePolicy.Clamp(PlantConcealmentWeight, 0f, 1f, 0.75f);
            CoverWeight = SettingsValuePolicy.Clamp(CoverWeight, 0f, 1f, 0.75f);
            NormalMovingVisibility = SettingsValuePolicy.Clamp(NormalMovingVisibility, 0f, 1f, 1f);
            NormalStationaryVisibility = SettingsValuePolicy.Clamp(NormalStationaryVisibility, 0f, 1f, 0.60f);
            SneakMovingVisibility = SettingsValuePolicy.Clamp(SneakMovingVisibility, 0f, 1f, 0.40f);
            SneakStationaryVisibility = SettingsValuePolicy.Clamp(SneakStationaryVisibility, 0f, 1f, 0.25f);
            PlantVisibilityFloor = SettingsValuePolicy.Clamp(PlantVisibilityFloor, 0f, 1f, 0.35f);
            CoverVisibilityFloor = SettingsValuePolicy.Clamp(CoverVisibilityFloor, 0f, 1f, 0.50f);
            MinimumTargetVisibility = SettingsValuePolicy.Clamp(MinimumTargetVisibility, 0.001f, 1f, 0.05f);
            BodySizeVisibilityMin = SettingsValuePolicy.Clamp(BodySizeVisibilityMin, 0.01f, 4f, 0.30f);
            BodySizeVisibilityMax = SettingsValuePolicy.Clamp(BodySizeVisibilityMax, 0.01f, 4f, 2f);
            UpdateIntervalTicks = System.Math.Clamp(UpdateIntervalTicks, 1, 600);
            KnowledgeMemoryTicks = System.Math.Clamp(KnowledgeMemoryTicks, 0, 60000);
            OpacityInitCellsPerTick = System.Math.Clamp(OpacityInitCellsPerTick, 32, 4096);
            OpacityChangesPerTick = System.Math.Clamp(OpacityChangesPerTick, 1, 512);
            OpacityAuditCellsPerTick = System.Math.Clamp(OpacityAuditCellsPerTick, 0, 256);
            OpacitySourceRefreshPerTick = System.Math.Clamp(OpacitySourceRefreshPerTick, 1, 32);
            MaskWorkUnitsPerLane = System.Math.Clamp(MaskWorkUnitsPerLane, 4096, 262144);
            SightPawnChecksPerTick = System.Math.Clamp(SightPawnChecksPerTick, 1, 64);
            SightCleanupPerTick = System.Math.Clamp(SightCleanupPerTick, 1, 64);
            ViewHalfAngle = System.Math.Clamp(ViewHalfAngle, 0, 180);
            CloseSightRadius = System.Math.Clamp(CloseSightRadius, 0, 8);
            PatrolDwellTicks = System.Math.Clamp(PatrolDwellTicks, 0, 600);
            ContactMaxGapTicks = System.Math.Clamp(ContactMaxGapTicks, 1, 3600);
            ExistingAttackGraceTicks = System.Math.Clamp(ExistingAttackGraceTicks, 0, 6000);
            ExistingAttackCheckTicks = System.Math.Clamp(ExistingAttackCheckTicks, 1, 600);
            ContactCandidatesPerUpdate = System.Math.Clamp(ContactCandidatesPerUpdate, 1, 256);
            MaxContactsPerObserver = System.Math.Clamp(MaxContactsPerObserver, 1, 1024);
            LookoutRadius = System.Math.Clamp(LookoutRadius, 1, 128);
            LookoutEfficiency = SettingsValuePolicy.Clamp(LookoutEfficiency, 0f, 10f, 1.5f);
            LookoutShiftTicks = System.Math.Clamp(LookoutShiftTicks, 60, 60000);
            LookoutRestTicks = System.Math.Clamp(LookoutRestTicks, 0, 60000);
            LookoutAlarmCooldownTicks = System.Math.Clamp(LookoutAlarmCooldownTicks, 1, 6000000);
            WatchcrowAlarmCooldownTicks = System.Math.Clamp(WatchcrowAlarmCooldownTicks, 1, 6000000);
            FacilityAlarmIntervalTicks = System.Math.Clamp(FacilityAlarmIntervalTicks, 0, 60000);
            WatchcrowRadius = System.Math.Clamp(WatchcrowRadius, 1, 128);
            WatchcrowEfficiency = SettingsValuePolicy.Clamp(WatchcrowEfficiency, 0f, 10f, 1.2f);
            WatchcrowCapacity = SettingsValuePolicy.Clamp(WatchcrowCapacity, 0.01f, 100f, 2f);
            WatchcrowDailyNutrition = SettingsValuePolicy.Clamp(WatchcrowDailyNutrition, 0f, 100f, 0.5f);
            WatchcrowRefillThreshold = SettingsValuePolicy.Clamp(WatchcrowRefillThreshold, 0f, 100f, 1f);
            RaidNoticeIntervalTicks = System.Math.Clamp(RaidNoticeIntervalTicks, 0, 60000);
            RaidNoticeRetentionTicks = System.Math.Clamp(RaidNoticeRetentionTicks, 6000, 6000000);
            LostContactSearchTicks = System.Math.Clamp(LostContactSearchTicks, 1, 60000);
            LostContactCooldownTicks = System.Math.Clamp(LostContactCooldownTicks, 1, 60000);
            LostContactSearchRadius = System.Math.Clamp(LostContactSearchRadius, 1, 8);
            LostContactDwellTicks = System.Math.Clamp(LostContactDwellTicks, 1, 600);
            NpcSneakRaidProbability = SettingsValuePolicy.Clamp(NpcSneakRaidProbability, 0f, 1f, 0.25f);
            NpcSneakDecisionTicks = System.Math.Clamp(NpcSneakDecisionTicks, 1, 6000);
            MeleeContactRadius = System.Math.Clamp(MeleeContactRadius, 1, 8);
            MeleeContactTicks = System.Math.Clamp(MeleeContactTicks, 1, 6000);
            AttackExposureMultiplier = SettingsValuePolicy.Clamp(AttackExposureMultiplier, 1f, 20f, 2f);
            AttackExposureTicks = System.Math.Clamp(AttackExposureTicks, 1, 6000);
            NoiseMeleeRadius = System.Math.Clamp(NoiseMeleeRadius, 0, 128);
            NoiseBowRadius = System.Math.Clamp(NoiseBowRadius, 0, 128);
            NoiseCrossbowRadius = System.Math.Clamp(NoiseCrossbowRadius, 0, 128);
            NoiseFirearmRadius = System.Math.Clamp(NoiseFirearmRadius, 0, 128);
            NoiseUnknownRangedRadius = System.Math.Clamp(NoiseUnknownRangedRadius, 0, 128);
            NoiseFootstepRadius = System.Math.Clamp(NoiseFootstepRadius, 0, 128);
            NoiseSneakFootstepRadius = System.Math.Clamp(NoiseSneakFootstepRadius, 0, 128);
            NoiseExplosionRadius = System.Math.Clamp(NoiseExplosionRadius, 0, 128);
            NoiseDoorRadius = System.Math.Clamp(NoiseDoorRadius, 0, 128);
            NoiseFootstepInterval = System.Math.Clamp(NoiseFootstepInterval, 1, 6000);
            NoiseMemoryTicks = System.Math.Clamp(NoiseMemoryTicks, 1, 6000);
            NoiseUncertaintyCells = System.Math.Clamp(NoiseUncertaintyCells, 1, 64);
            NoiseQueueCapacity = System.Math.Clamp(NoiseQueueCapacity, 1, 1024);
            NoiseEventsPerTick = System.Math.Clamp(NoiseEventsPerTick, 1, 64);
            NoiseListenersPerEvent = System.Math.Clamp(NoiseListenersPerEvent, 1, 1024);
            FactionSharingRefreshTicks = System.Math.Clamp(FactionSharingRefreshTicks, 1, 600);
            KnownFogAlpha = System.Math.Clamp(KnownFogAlpha, 0, 255);
            FogDirtyCellsPerFrame = System.Math.Clamp(FogDirtyCellsPerFrame, 1, 8192);
            FogChunksPerFrame = System.Math.Clamp(FogChunksPerFrame, 1, 32);
            LookoutMaterialCount = System.Math.Clamp(LookoutMaterialCount, 1, 10000);
            WatchcrowMaterialCount = System.Math.Clamp(WatchcrowMaterialCount, 1, 10000);
            FacilityChecksPerTick = System.Math.Clamp(FacilityChecksPerTick, 1, 32);
            FacilityCandidatesPerCheck = System.Math.Clamp(FacilityCandidatesPerCheck, 1, 1024);
            PawnCandidatesPerCheck = System.Math.Clamp(PawnCandidatesPerCheck, 1, 1024);
            TelescopeAimTicks = System.Math.Clamp(TelescopeAimTicks, 1, 6000);
            TelescopeRadius = System.Math.Clamp(TelescopeRadius, TelescopePolicy.MinRadius, TelescopePolicy.MaxRadius);
            TelescopeMaxRange = System.Math.Clamp(TelescopeMaxRange, 0, 512);
            TelescopeCooldownTicks = System.Math.Clamp(TelescopeCooldownTicks, 0, 60000);
            TelescopeMinSight = SettingsValuePolicy.Clamp(TelescopeMinSight, 0.001f, 1f, 0.01f);
            TelescopeMinManipulation = SettingsValuePolicy.Clamp(TelescopeMinManipulation, 0.001f, 1f, 0.01f);
            TelescopeNpcCarryChance = SettingsValuePolicy.Clamp(TelescopeNpcCarryChance, 0f, 1f, 0.35f);
            TelescopeNpcObserveTicks = System.Math.Clamp(TelescopeNpcObserveTicks, 120, 6000);
            TelescopeNpcCooldownTicks = System.Math.Clamp(TelescopeNpcCooldownTicks, 0, 60000);
            TelescopeChecksPerTick = System.Math.Clamp(TelescopeChecksPerTick, 1, 32);
            BodySizeVisibilityMax = System.Math.Max(BodySizeVisibilityMin, BodySizeVisibilityMax);
            WatchcrowRefillThreshold = System.Math.Min(WatchcrowCapacity, WatchcrowRefillThreshold);
            NoiseBowOverrides ??= "";
            NoiseCrossbowOverrides ??= "";
            NoiseFirearmOverrides ??= "";
            LookoutMaterialDef = string.IsNullOrWhiteSpace(LookoutMaterialDef) ? "WoodLog" : LookoutMaterialDef.Trim();
            WatchcrowMaterialDef = string.IsNullOrWhiteSpace(WatchcrowMaterialDef) ? "WoodLog" : WatchcrowMaterialDef.Trim();
        }

        // Comparing typed fields rather than a lossy hash: no false cache hits.
        internal bool SamePerceptionAs(MedievalStealthSettings other) =>
            other != null &&
            Enabled == other.Enabled &&
            ViewRange == other.ViewRange &&
            BaseDetectionRate == other.BaseDetectionRate &&
            MaxDetectionSeconds == other.MaxDetectionSeconds &&
            DetectionDecayPerSecond == other.DetectionDecayPerSecond &&
            DarknessVisibilityFloor == other.DarknessVisibilityFloor &&
            NormalMovingVisibility == other.NormalMovingVisibility &&
            NormalStationaryVisibility == other.NormalStationaryVisibility &&
            SneakMovingVisibility == other.SneakMovingVisibility &&
            SneakStationaryVisibility == other.SneakStationaryVisibility &&
            PlantVisibilityFloor == other.PlantVisibilityFloor &&
            CoverVisibilityFloor == other.CoverVisibilityFloor &&
            MinimumTargetVisibility == other.MinimumTargetVisibility &&
            BodySizeVisibilityMin == other.BodySizeVisibilityMin &&
            BodySizeVisibilityMax == other.BodySizeVisibilityMax &&
            KnowledgeMemoryTicks == other.KnowledgeMemoryTicks &&
            PreserveVanillaExploration == other.PreserveVanillaExploration &&
            ViewHalfAngle == other.ViewHalfAngle &&
            CloseSightRadius == other.CloseSightRadius &&
            ForceCloseDetection == other.ForceCloseDetection &&
            ContactMaxGapTicks == other.ContactMaxGapTicks &&
            ExperimentalCombatTargeting == other.ExperimentalCombatTargeting &&
            ExperimentalExistingAttackGuard == other.ExperimentalExistingAttackGuard &&
            ExperimentalLookout == other.ExperimentalLookout &&
            LookoutRadius == other.LookoutRadius &&
            LookoutEfficiency == other.LookoutEfficiency &&
            LookoutPenetrateWalls == other.LookoutPenetrateWalls &&
            ExperimentalWatchcrow == other.ExperimentalWatchcrow &&
            WatchcrowRadius == other.WatchcrowRadius &&
            WatchcrowEfficiency == other.WatchcrowEfficiency &&
            WatchcrowPenetrateWalls == other.WatchcrowPenetrateWalls &&
            ExperimentalSneak == other.ExperimentalSneak &&
            ExperimentalNpcSneak == other.ExperimentalNpcSneak &&
            ExperimentalAttackExposure == other.ExperimentalAttackExposure &&
            ExperimentalMeleeContact == other.ExperimentalMeleeContact &&
            ExperimentalHearing == other.ExperimentalHearing &&
            FogScopePlayerHome == other.FogScopePlayerHome &&
            FogScopeHostileSettlements == other.FogScopeHostileSettlements &&
            FogScopeOtherSettlements == other.FogScopeOtherSettlements &&
            FogScopeQuestOrEncounter == other.FogScopeQuestOrEncounter &&
            FogScopeOtherMaps == other.FogScopeOtherMaps &&
            ShareVisionWithAllies == other.ShareVisionWithAllies;

        internal MedievalStealthSettings Snapshot() => (MedievalStealthSettings)MemberwiseClone();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Enabled, "enabled", true);
            Scribe_Values.Look(ref ShowDetectionMeters, "showDetectionMeters", true);
            Scribe_Values.Look(ref SneakSpeedFactor, "sneakSpeedFactor", 0.65f);
            Scribe_Values.Look(ref ViewRange, "viewRange", 24f);
            Scribe_Values.Look(ref BaseDetectionRate, "baseDetectionRate", 0.22f);
            Scribe_Values.Look(ref MaxDetectionSeconds, "maxDetectionSeconds", 3f);
            Scribe_Values.Look(ref DetectionDecayPerSecond, "detectionDecayPerSecond", 0.12f);
            Scribe_Values.Look(ref DarknessVisibilityFloor, "darknessVisibilityFloor", 0.25f);
            Scribe_Values.Look(ref SneakVisibilityFactor, "sneakVisibilityFactor", 0.30f);
            Scribe_Values.Look(ref MovingVisibilityFactor, "movingVisibilityFactor", 0.85f);
            Scribe_Values.Look(ref StationaryVisibilityFactor, "stationaryVisibilityFactor", 0.55f);
            Scribe_Values.Look(ref PlantConcealmentWeight, "plantConcealmentWeight", 0.75f);
            Scribe_Values.Look(ref CoverWeight, "coverWeight", 0.75f);
            Scribe_Values.Look(ref NormalMovingVisibility, "normalMovingVisibility", 1f);
            Scribe_Values.Look(ref NormalStationaryVisibility, "normalStationaryVisibility", 0.60f);
            Scribe_Values.Look(ref SneakMovingVisibility, "sneakMovingVisibility", 0.40f);
            Scribe_Values.Look(ref SneakStationaryVisibility, "sneakStationaryVisibility", 0.25f);
            Scribe_Values.Look(ref PlantVisibilityFloor, "plantVisibilityFloor", 0.35f);
            Scribe_Values.Look(ref CoverVisibilityFloor, "coverVisibilityFloor", 0.50f);
            Scribe_Values.Look(ref MinimumTargetVisibility, "minimumTargetVisibility", 0.05f);
            Scribe_Values.Look(ref BodySizeVisibilityMin, "bodySizeVisibilityMin", 0.30f);
            Scribe_Values.Look(ref BodySizeVisibilityMax, "bodySizeVisibilityMax", 2f);
            Scribe_Values.Look(ref UpdateIntervalTicks, "updateIntervalTicks", 30);
            Scribe_Values.Look(ref KnowledgeMemoryTicks, "knowledgeMemoryTicks", 180);
            Scribe_Values.Look(ref PreserveVanillaExploration, "preserveVanillaExploration", true);
            Scribe_Values.Look(ref OpacityInitCellsPerTick, "opacityInitCellsPerTick", 1024);
            Scribe_Values.Look(ref OpacityChangesPerTick, "opacityChangesPerTick", 32);
            Scribe_Values.Look(ref OpacityAuditCellsPerTick, "opacityAuditCellsPerTick", 8);
            Scribe_Values.Look(ref OpacitySourceRefreshPerTick, "opacitySourceRefreshPerTick", 2);
            Scribe_Values.Look(ref MaskWorkUnitsPerLane, "maskWorkUnitsPerLane", 24000);
            Scribe_Values.Look(ref SightPawnChecksPerTick, "sightPawnChecksPerTick", 4);
            Scribe_Values.Look(ref SightCleanupPerTick, "sightCleanupPerTick", 4);
            Scribe_Values.Look(ref ViewHalfAngle, "viewHalfAngle", 100);
            Scribe_Values.Look(ref CloseSightRadius, "closeSightRadius", 2);
            Scribe_Values.Look(ref ForceCloseDetection, "forceCloseDetection", true);
            Scribe_Values.Look(ref WorkPatrolEnabled, "workPatrolEnabled", true);
            Scribe_Values.Look(ref PatrolDwellTicks, "patrolDwellTicks", 120);
            Scribe_Values.Look(ref ContactMaxGapTicks, "contactMaxGapTicks", 180);
            Scribe_Values.Look(ref ContactCandidatesPerUpdate, "contactCandidatesPerUpdate", 32);
            Scribe_Values.Look(ref MaxContactsPerObserver, "maxContactsPerObserver", 128);
            Scribe_Values.Look(ref ExperimentalFogOverlay, "experimentalFogOverlay", false);
            Scribe_Values.Look(ref ExperimentalPawnConcealment, "experimentalPawnConcealment", false);
            Scribe_Values.Look(ref ExperimentalHiddenDamageText, "experimentalHiddenDamageText", false);
            Scribe_Values.Look(ref ExperimentalHiddenTargetMarkers, "experimentalHiddenTargetMarkers", false);
            Scribe_Values.Look(ref ExperimentalCombatTargeting, "experimentalCombatTargeting", false);
            Scribe_Values.Look(ref ExperimentalExistingAttackGuard, "experimentalExistingAttackGuard", false);
            Scribe_Values.Look(ref ExistingAttackGraceTicks, "existingAttackGraceTicks", 60);
            Scribe_Values.Look(ref ExistingAttackCheckTicks, "existingAttackCheckTicks", 30);
            Scribe_Values.Look(ref ExperimentalLostContactSearch, "experimentalLostContactSearch", false);
            Scribe_Values.Look(ref ExperimentalDelayedRaidNotice, "experimentalDelayedRaidNotice", false);
            Scribe_Values.Look(ref ExperimentalLookout, "experimentalLookout", false);
            Scribe_Values.Look(ref LookoutRadius, "lookoutRadius", 40);
            Scribe_Values.Look(ref LookoutEfficiency, "lookoutEfficiency", 1.5f);
            Scribe_Values.Look(ref LookoutPenetrateWalls, "lookoutPenetrateWalls", true);
            Scribe_Values.Look(ref LookoutShiftTicks, "lookoutShiftTicks", 2500);
            Scribe_Values.Look(ref LookoutAutoStaffing, "lookoutAutoStaffing", true);
            Scribe_Values.Look(ref LookoutRestTicks, "lookoutRestTicks", 600);
            Scribe_Values.Look(ref LookoutAlarmEnabled, "lookoutAlarmEnabled", true);
            Scribe_Values.Look(ref LookoutAlarmCooldownTicks, "lookoutAlarmCooldownTicks", 6000);
            Scribe_Values.Look(ref WatchcrowAlarmEnabled, "watchcrowAlarmEnabled", true);
            Scribe_Values.Look(ref WatchcrowAlarmCooldownTicks, "watchcrowAlarmCooldownTicks", 6000);
            Scribe_Values.Look(ref FacilityAlarmIntervalTicks, "facilityAlarmIntervalTicks", 120);
            Scribe_Values.Look(ref ExperimentalWatchcrow, "experimentalWatchcrow", false);
            Scribe_Values.Look(ref WatchcrowRadius, "watchcrowRadius", 30);
            Scribe_Values.Look(ref WatchcrowEfficiency, "watchcrowEfficiency", 1.2f);
            Scribe_Values.Look(ref WatchcrowPenetrateWalls, "watchcrowPenetrateWalls", true);
            Scribe_Values.Look(ref WatchcrowCapacity, "watchcrowCapacity", 2f);
            Scribe_Values.Look(ref WatchcrowDailyNutrition, "watchcrowDailyNutrition", 0.5f);
            Scribe_Values.Look(ref WatchcrowRefillThreshold, "watchcrowRefillThreshold", 1f);
            Scribe_Values.Look(ref WatchcrowAllowPlants, "watchcrowAllowPlants", true);
            Scribe_Values.Look(ref WatchcrowAllowMeat, "watchcrowAllowMeat", true);
            Scribe_Values.Look(ref WatchcrowAllowMeals, "watchcrowAllowMeals", false);
            Scribe_Values.Look(ref RaidNoticePause, "raidNoticePause", true);
            Scribe_Values.Look(ref RaidNoticeShowFaction, "raidNoticeShowFaction", true);
            Scribe_Values.Look(ref RaidNoticeOriginalText, "raidNoticeOriginalText", false);
            Scribe_Values.Look(ref RaidNoticeIntervalTicks, "raidNoticeIntervalTicks", 120);
            Scribe_Values.Look(ref RaidNoticeRetentionTicks, "raidNoticeRetentionTicks", 180000);
            Scribe_Values.Look(ref LostContactSearchTicks, "lostContactSearchTicks", 300);
            Scribe_Values.Look(ref LostContactCooldownTicks, "lostContactCooldownTicks", 600);
            Scribe_Values.Look(ref LostContactSearchRadius, "lostContactSearchRadius", 3);
            Scribe_Values.Look(ref LostContactDwellTicks, "lostContactDwellTicks", 30);
            Scribe_Values.Look(ref ExperimentalSneak, "experimentalSneak", false);
            Scribe_Values.Look(ref ExperimentalNpcSneak, "experimentalNpcSneak", false);
            Scribe_Values.Look(ref NpcSneakRaidProbability, "npcSneakRaidProbability", 0.25f);
            Scribe_Values.Look(ref NpcSneakDecisionTicks, "npcSneakDecisionTicks", 120);
            Scribe_Values.Look(ref ExperimentalAttackExposure, "experimentalAttackExposure", false);
            Scribe_Values.Look(ref ExperimentalMeleeContact, "experimentalMeleeContact", false);
            Scribe_Values.Look(ref MeleeContactRadius, "meleeContactRadius", 2);
            Scribe_Values.Look(ref MeleeContactTicks, "meleeContactTicks", 120);
            Scribe_Values.Look(ref ExperimentalHearing, "experimentalHearing", false);
            Scribe_Values.Look(ref AttackExposureMultiplier, "attackExposureMultiplier", 2f);
            Scribe_Values.Look(ref AttackExposureTicks, "attackExposureTicks", 180);
            Scribe_Values.Look(ref NoiseMeleeRadius, "noiseMeleeRadius", 8);
            Scribe_Values.Look(ref NoiseBowRadius, "noiseBowRadius", 3);
            Scribe_Values.Look(ref NoiseCrossbowRadius, "noiseCrossbowRadius", 5);
            Scribe_Values.Look(ref NoiseFirearmRadius, "noiseFirearmRadius", 30);
            Scribe_Values.Look(ref NoiseUnknownRangedRadius, "noiseUnknownRangedRadius", 0);
            Scribe_Values.Look(ref NoiseFootstepRadius, "noiseFootstepRadius", 2);
            Scribe_Values.Look(ref NoiseSneakFootstepRadius, "noiseSneakFootstepRadius", 1);
            Scribe_Values.Look(ref NoiseExplosionRadius, "noiseExplosionRadius", 35);
            Scribe_Values.Look(ref NoiseDoorRadius, "noiseDoorRadius", 3);
            Scribe_Values.Look(ref NoiseFootstepInterval, "noiseFootstepInterval", 60);
            Scribe_Values.Look(ref NoiseMemoryTicks, "noiseMemoryTicks", 180);
            Scribe_Values.Look(ref NoiseUncertaintyCells, "noiseUncertaintyCells", 3);
            Scribe_Values.Look(ref NoiseQueueCapacity, "noiseQueueCapacity", 128);
            Scribe_Values.Look(ref NoiseEventsPerTick, "noiseEventsPerTick", 4);
            Scribe_Values.Look(ref NoiseListenersPerEvent, "noiseListenersPerEvent", 128);
            Scribe_Values.Look(ref NoiseBowOverrides, "noiseBowOverrides", "");
            Scribe_Values.Look(ref NoiseCrossbowOverrides, "noiseCrossbowOverrides", "");
            Scribe_Values.Look(ref NoiseFirearmOverrides, "noiseFirearmOverrides", "");
            Scribe_Values.Look(ref FogScopePlayerHome, "fogScopePlayerHome", true);
            Scribe_Values.Look(ref FogScopeHostileSettlements, "fogScopeHostileSettlements", true);
            Scribe_Values.Look(ref FogScopeOtherSettlements, "fogScopeOtherSettlements", true);
            Scribe_Values.Look(ref FogScopeQuestOrEncounter, "fogScopeQuestOrEncounter", true);
            Scribe_Values.Look(ref FogScopeOtherMaps, "fogScopeOtherMaps", true);
            Scribe_Values.Look(ref ShareVisionWithAllies, "shareVisionWithAllies", true);
            Scribe_Values.Look(ref FactionSharingRefreshTicks, "factionSharingRefreshTicks", 60);
            Scribe_Values.Look(ref KnownFogAlpha, "knownFogAlpha", 150);
            Scribe_Values.Look(ref FogDirtyCellsPerFrame, "fogDirtyCellsPerFrame", 2048);
            Scribe_Values.Look(ref FogChunksPerFrame, "fogChunksPerFrame", 4);
            Scribe_Values.Look(ref OverrideFacilityCosts, "overrideFacilityCosts", false);
            Scribe_Values.Look(ref LookoutMaterialDef, "lookoutMaterialDef", "WoodLog");
            Scribe_Values.Look(ref LookoutMaterialCount, "lookoutMaterialCount", 90);
            Scribe_Values.Look(ref WatchcrowMaterialDef, "watchcrowMaterialDef", "WoodLog");
            Scribe_Values.Look(ref WatchcrowMaterialCount, "watchcrowMaterialCount", 150);
            Scribe_Values.Look(ref PerformanceDiagnosticsEnabled, "performanceDiagnosticsEnabled", false);
            Scribe_Values.Look(ref FacilityChecksPerTick, "facilityChecksPerTick", 2);
            Scribe_Values.Look(ref FacilityCandidatesPerCheck, "facilityCandidatesPerCheck", 256);
            Scribe_Values.Look(ref PawnCandidatesPerCheck, "pawnCandidatesPerCheck", 256);
            Scribe_Values.Look(ref TelescopeAimTicks, "telescopeAimTicks", 180);
            Scribe_Values.Look(ref TelescopeRadius, "telescopeRadius", 7);
            Scribe_Values.Look(ref TelescopeMaxRange, "telescopeMaxRange", 0);
            Scribe_Values.Look(ref TelescopeCooldownTicks, "telescopeCooldownTicks", 0);
            Scribe_Values.Look(ref TelescopeMinSight, "telescopeMinSight", 0.01f);
            Scribe_Values.Look(ref TelescopeMinManipulation, "telescopeMinManipulation", 0.01f);
            Scribe_Values.Look(ref TelescopeNpcAutoUse, "telescopeNpcAutoUse", true);
            Scribe_Values.Look(ref TelescopeShareWithAllies, "telescopeShareWithAllies", true);
            Scribe_Values.Look(ref TelescopeHandheldRender, "telescopeHandheldRender", true);
            Scribe_Values.Look(ref TelescopeNpcCarryChance, "telescopeNpcCarryChance", 0.35f);
            Scribe_Values.Look(ref TelescopeNpcObserveTicks, "telescopeNpcObserveTicks", 900);
            Scribe_Values.Look(ref TelescopeNpcCooldownTicks, "telescopeNpcCooldownTicks", 1200);
            Scribe_Values.Look(ref TelescopeChecksPerTick, "telescopeChecksPerTick", 4);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) Normalize();
        }
    }
}
