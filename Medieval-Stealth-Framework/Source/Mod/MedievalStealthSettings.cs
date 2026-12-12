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
        public bool ExperimentalCombatTargeting = false;
        public bool ExperimentalSneak = false;
        public bool ExperimentalNpcSneak = false;
        public float NpcSneakRaidProbability = 0.25f;
        public int NpcSneakDecisionTicks = 120;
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

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Enabled, "enabled", true);
            Scribe_Values.Look(ref ShowDetectionMeters, "showDetectionMeters", true);
            Scribe_Values.Look(ref SneakSpeedFactor, "sneakSpeedFactor", 0.65f);
            Scribe_Values.Look(ref ViewRange, "viewRange", 24f);
            Scribe_Values.Look(ref BaseDetectionRate, "baseDetectionRate", 0.22f);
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
            Scribe_Values.Look(ref ExperimentalCombatTargeting, "experimentalCombatTargeting", false);
            Scribe_Values.Look(ref ExperimentalSneak, "experimentalSneak", false);
            Scribe_Values.Look(ref ExperimentalNpcSneak, "experimentalNpcSneak", false);
            Scribe_Values.Look(ref NpcSneakRaidProbability, "npcSneakRaidProbability", 0.25f);
            Scribe_Values.Look(ref NpcSneakDecisionTicks, "npcSneakDecisionTicks", 120);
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
        }
    }
}
