using HarmonyLib;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    public sealed class MedievalStealthMod : Mod
    {
        public const string HarmonyId = "allen.medievalstealthframework";

        public static MedievalStealthMod Instance { get; private set; }
        public MedievalStealthSettings Settings { get; }
        private MedievalStealthSettings committedPerception;
        internal static int PerceptionRevision { get; private set; }

        private static readonly MedievalStealthSettings FallbackConfig = new MedievalStealthSettings();
        public static MedievalStealthSettings Config =>
            Instance != null ? Instance.Settings : FallbackConfig;

        public MedievalStealthMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<MedievalStealthSettings>();
            Settings.Normalize();
            committedPerception = Settings.Snapshot();
            LongEventHandler.ExecuteWhenFinished(() => FacilityConstructionSettings.ApplyAtStartup(Settings));
            new Harmony(HarmonyId).PatchAll();
        }

        public override string SettingsCategory() => "MSF_ModName".Translate();

        private readonly MSFScrollPane settingsScroll = new MSFScrollPane(1500f);

        public override void WriteSettings()
        {
            Settings.Normalize();
            if (!Settings.SamePerceptionAs(committedPerception))
            {
                committedPerception = Settings.Snapshot();
                unchecked { PerceptionRevision++; }
            }
            base.WriteSettings();
        }

        private static void Group(Listing_Standard listing, string key)
        {
            listing.GapLine();
            listing.Label(key.Translate());
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var viewRect = new Rect(0f, 0f, Mathf.Max(1f, inRect.width - MSFScrollPane.WidthReserve),
                Mathf.Max(inRect.height, settingsScroll.ContentHeight));
            settingsScroll.Begin(inRect, viewRect);
            var listing = new Listing_Standard();
            listing.Begin(viewRect);
            if (listing.ButtonText("MFSF_ResetDefaults".Translate()))
            {
                Settings.ResetDefaults();
                WriteSettings();
            }
            listing.Label("MFSF_SettingsRestartHint".Translate());
            Group(listing, "MFSF_GroupGeneral");
            if (listing.ButtonText("MFSF_RuntimeAudit".Translate()))
                MSFRuntimeAudit.WriteReport();
            listing.Label("MFSF_RuntimeAuditDesc".Translate());
            if (Current.ProgramState == ProgramState.Playing && Current.Game != null)
            {
                listing.Label("MFSF_RemovalHint".Translate());
                if (listing.ButtonText("MFSF_SafeRemoval".Translate()))
                    MSFSafeRemoval.Open();
            }

            listing.CheckboxLabeled(
                "MSF_Settings_Enabled".Translate(),
                ref Settings.Enabled,
                "MSF_Settings_EnabledDesc".Translate());

            listing.CheckboxLabeled(
                "MSF_Settings_ShowDetectionMeters".Translate(),
                ref Settings.ShowDetectionMeters,
                "MSF_Settings_ShowDetectionMetersDesc".Translate());

            listing.Gap();
            Group(listing, "MFSF_GroupStealth");
            listing.CheckboxLabeled("MFSF_SneakEnabled".Translate(), ref Settings.ExperimentalSneak,
                "MFSF_SneakEnabledDesc".Translate());
            listing.Label("MSF_Settings_SneakSpeed".Translate(Mathf.RoundToInt(Settings.SneakSpeedFactor * 100f)));
            Settings.SneakSpeedFactor = listing.Slider(Settings.SneakSpeedFactor, 0.05f, 1f);
            listing.CheckboxLabeled("MFSF_NpcSneakEnabled".Translate(), ref Settings.ExperimentalNpcSneak,
                "MFSF_NpcSneakEnabledDesc".Translate());
            VisibilitySlider(listing, "MFSF_NpcSneakRaidProbability", ref Settings.NpcSneakRaidProbability);
            listing.Label("MFSF_NpcSneakDecisionTicks".Translate(Settings.NpcSneakDecisionTicks));
            Settings.NpcSneakDecisionTicks = Mathf.RoundToInt(listing.Slider(Settings.NpcSneakDecisionTicks, 1f, 6000f));
            VisibilitySlider(listing, "MFSF_VisibilityNormalMoving", ref Settings.NormalMovingVisibility);
            VisibilitySlider(listing, "MFSF_VisibilityNormalStationary", ref Settings.NormalStationaryVisibility);
            VisibilitySlider(listing, "MFSF_VisibilitySneakMoving", ref Settings.SneakMovingVisibility);
            VisibilitySlider(listing, "MFSF_VisibilitySneakStationary", ref Settings.SneakStationaryVisibility);
            VisibilitySlider(listing, "MFSF_VisibilityDarkness", ref Settings.DarknessVisibilityFloor);
            VisibilitySlider(listing, "MFSF_VisibilityPlants", ref Settings.PlantVisibilityFloor);
            VisibilitySlider(listing, "MFSF_VisibilityCover", ref Settings.CoverVisibilityFloor);
            VisibilitySlider(listing, "MFSF_VisibilityMinimum", ref Settings.MinimumTargetVisibility, 0.001f);
            VisibilitySlider(listing, "MFSF_VisibilityBodyMin", ref Settings.BodySizeVisibilityMin, 0.01f, 4f);
            VisibilitySlider(listing, "MFSF_VisibilityBodyMax", ref Settings.BodySizeVisibilityMax, Settings.BodySizeVisibilityMin, 4f);

            listing.Gap();
            Group(listing, "MFSF_GroupNoise");
            listing.CheckboxLabeled("MFSF_ExperimentalAttackExposure".Translate(), ref Settings.ExperimentalAttackExposure);
            listing.CheckboxLabeled("MFSF_ExperimentalMeleeContact".Translate(), ref Settings.ExperimentalMeleeContact,
                "MFSF_ExperimentalMeleeContactDesc".Translate());
            IntegerSlider(listing, "MFSF_MeleeContactRadius", ref Settings.MeleeContactRadius, 1, 8);
            IntegerSlider(listing, "MFSF_MeleeContactTicks", ref Settings.MeleeContactTicks, 1, 6000);
            listing.CheckboxLabeled("MFSF_ExperimentalHearing".Translate(), ref Settings.ExperimentalHearing,
                "MFSF_ExperimentalHearingDesc".Translate());
            VisibilitySlider(listing, "MFSF_AttackExposureMultiplier", ref Settings.AttackExposureMultiplier, 1f, 20f);
            IntegerSlider(listing, "MFSF_AttackExposureTicks", ref Settings.AttackExposureTicks, 1, 6000);
            IntegerSlider(listing, "MFSF_NoiseMeleeRadius", ref Settings.NoiseMeleeRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseBowRadius", ref Settings.NoiseBowRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseCrossbowRadius", ref Settings.NoiseCrossbowRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseFirearmRadius", ref Settings.NoiseFirearmRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseExplosionRadius", ref Settings.NoiseExplosionRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseDoorRadius", ref Settings.NoiseDoorRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseUnknownRangedRadius", ref Settings.NoiseUnknownRangedRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseFootstepRadius", ref Settings.NoiseFootstepRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseSneakFootstepRadius", ref Settings.NoiseSneakFootstepRadius, 0, 128);
            IntegerSlider(listing, "MFSF_NoiseFootstepInterval", ref Settings.NoiseFootstepInterval, 1, 6000);
            IntegerSlider(listing, "MFSF_NoiseMemoryTicks", ref Settings.NoiseMemoryTicks, 1, 6000);
            IntegerSlider(listing, "MFSF_NoiseUncertaintyCells", ref Settings.NoiseUncertaintyCells, 1, 64);
            IntegerSlider(listing, "MFSF_NoiseQueueCapacity", ref Settings.NoiseQueueCapacity, 1, 1024);
            IntegerSlider(listing, "MFSF_NoiseEventsPerTick", ref Settings.NoiseEventsPerTick, 1, 64);
            IntegerSlider(listing, "MFSF_NoiseListenersPerEvent", ref Settings.NoiseListenersPerEvent, 1, 1024);
            listing.Label("MFSF_NoiseBowOverrides".Translate());
            Settings.NoiseBowOverrides = listing.TextEntry(Settings.NoiseBowOverrides ?? "");
            listing.Label("MFSF_NoiseCrossbowOverrides".Translate());
            Settings.NoiseCrossbowOverrides = listing.TextEntry(Settings.NoiseCrossbowOverrides ?? "");
            listing.Label("MFSF_NoiseFirearmOverrides".Translate());
            Settings.NoiseFirearmOverrides = listing.TextEntry(Settings.NoiseFirearmOverrides ?? "");
            listing.Gap();
            Group(listing, "MFSF_GroupPerception");
            VisibilitySlider(listing, "MSF_Settings_ViewRange", ref Settings.ViewRange, 1f, 128f);
            VisibilitySlider(listing, "MFSF_BaseDetectionRate", ref Settings.BaseDetectionRate, 0f, 10f);
            VisibilitySlider(listing, "MFSF_DetectionDecay", ref Settings.DetectionDecayPerSecond, 0f, 10f);
            IntegerSlider(listing, "MFSF_ViewHalfAngle", ref Settings.ViewHalfAngle, 0, 180);
            IntegerSlider(listing, "MFSF_UpdateInterval", ref Settings.UpdateIntervalTicks, 1, 600);
            IntegerSlider(listing, "MFSF_KnowledgeMemory", ref Settings.KnowledgeMemoryTicks, 0, 60000);
            IntegerSlider(listing, "MFSF_ContactMaxGap", ref Settings.ContactMaxGapTicks, 1, 3600);
            listing.CheckboxLabeled("MFSF_ForceCloseDetection".Translate(), ref Settings.ForceCloseDetection,
                "MFSF_ForceCloseDetectionDesc".Translate());
            IntegerSlider(listing, "MFSF_CloseSightRadius", ref Settings.CloseSightRadius, 0, 8);
            listing.CheckboxLabeled("MFSF_PreserveVanillaExploration".Translate(), ref Settings.PreserveVanillaExploration);

            listing.Gap();
            Group(listing, "MFSF_GroupFog");
            listing.CheckboxLabeled("MFSF_FogPreview".Translate(), ref Settings.ExperimentalFogOverlay,
                "MFSF_FogPreviewDesc".Translate());
            listing.CheckboxLabeled("MFSF_PawnConcealment".Translate(), ref Settings.ExperimentalPawnConcealment,
                "MFSF_PawnConcealmentDesc".Translate());
            listing.CheckboxLabeled("MFSF_HiddenDamageText".Translate(), ref Settings.ExperimentalHiddenDamageText,
                "MFSF_HiddenDamageTextDesc".Translate());
            listing.CheckboxLabeled("MFSF_HiddenTargetMarkers".Translate(), ref Settings.ExperimentalHiddenTargetMarkers,
                "MFSF_HiddenTargetMarkersDesc".Translate());
            listing.CheckboxLabeled("MFSF_CombatTargeting".Translate(), ref Settings.ExperimentalCombatTargeting,
                "MFSF_CombatTargetingDesc".Translate());
            Group(listing, "MFSF_GroupAI");
            listing.CheckboxLabeled("MFSF_ExistingAttackGuard".Translate(), ref Settings.ExperimentalExistingAttackGuard,
                "MFSF_ExistingAttackGuardDesc".Translate());
            IntegerSlider(listing, "MFSF_ExistingAttackGrace", ref Settings.ExistingAttackGraceTicks, 0, 6000);
            IntegerSlider(listing, "MFSF_ExistingAttackCheck", ref Settings.ExistingAttackCheckTicks, 1, 600);
            listing.CheckboxLabeled("MFSF_ExperimentalLostContactSearch".Translate(), ref Settings.ExperimentalLostContactSearch,
                "MFSF_ExperimentalLostContactSearchDesc".Translate());
            IntegerSlider(listing, "MFSF_LostContactSearchTicks", ref Settings.LostContactSearchTicks, 1, 60000);
            IntegerSlider(listing, "MFSF_LostContactCooldownTicks", ref Settings.LostContactCooldownTicks, 1, 60000);
            IntegerSlider(listing, "MFSF_LostContactSearchRadius", ref Settings.LostContactSearchRadius, 1, 8);
            IntegerSlider(listing, "MFSF_LostContactDwellTicks", ref Settings.LostContactDwellTicks, 1, 600);
            Group(listing, "MFSF_GroupRaid");
            listing.CheckboxLabeled("MFSF_ExperimentalDelayedRaidNotice".Translate(), ref Settings.ExperimentalDelayedRaidNotice,
                "MFSF_ExperimentalDelayedRaidNoticeDesc".Translate());
            listing.CheckboxLabeled("MFSF_RaidNoticePause".Translate(), ref Settings.RaidNoticePause);
            listing.CheckboxLabeled("MFSF_RaidNoticeShowFaction".Translate(), ref Settings.RaidNoticeShowFaction);
            listing.CheckboxLabeled("MFSF_RaidNoticeOriginalText".Translate(), ref Settings.RaidNoticeOriginalText,
                "MFSF_RaidNoticeOriginalTextDesc".Translate());
            IntegerSlider(listing, "MFSF_RaidNoticeIntervalTicks", ref Settings.RaidNoticeIntervalTicks, 0, 60000);
            IntegerSlider(listing, "MFSF_RaidNoticeRetentionTicks", ref Settings.RaidNoticeRetentionTicks, 6000, 6000000);
            Group(listing, "MFSF_GroupLookout");
            listing.CheckboxLabeled("MFSF_ExperimentalLookout".Translate(), ref Settings.ExperimentalLookout,
                "MFSF_ExperimentalLookoutDesc".Translate());
            IntegerSlider(listing, "MFSF_LookoutRadius", ref Settings.LookoutRadius, 1, 128);
            VisibilitySlider(listing, "MFSF_LookoutEfficiency", ref Settings.LookoutEfficiency, 0f, 10f);
            listing.CheckboxLabeled("MFSF_LookoutPenetrateWalls".Translate(), ref Settings.LookoutPenetrateWalls);
            IntegerSlider(listing, "MFSF_LookoutShiftTicks", ref Settings.LookoutShiftTicks, 60, 60000);
            listing.CheckboxLabeled("MFSF_LookoutAutoStaffing".Translate(), ref Settings.LookoutAutoStaffing,
                "MFSF_LookoutAutoStaffingDesc".Translate());
            IntegerSlider(listing, "MFSF_LookoutRestTicks", ref Settings.LookoutRestTicks, 0, 60000);
            listing.CheckboxLabeled("MFSF_LookoutAlarmEnabled".Translate(), ref Settings.LookoutAlarmEnabled);
            IntegerSlider(listing, "MFSF_LookoutAlarmCooldownTicks", ref Settings.LookoutAlarmCooldownTicks, 1, 6000000);
            Group(listing, "MFSF_GroupWatchcrow");
            listing.CheckboxLabeled("MFSF_ExperimentalWatchcrow".Translate(), ref Settings.ExperimentalWatchcrow,
                "MFSF_ExperimentalWatchcrowDesc".Translate());
            IntegerSlider(listing, "MFSF_WatchcrowRadius", ref Settings.WatchcrowRadius, 1, 128);
            VisibilitySlider(listing, "MFSF_WatchcrowEfficiency", ref Settings.WatchcrowEfficiency, 0f, 10f);
            listing.CheckboxLabeled("MFSF_WatchcrowPenetrateWalls".Translate(), ref Settings.WatchcrowPenetrateWalls);
            VisibilitySlider(listing, "MFSF_WatchcrowCapacity", ref Settings.WatchcrowCapacity, 0.01f, 100f);
            VisibilitySlider(listing, "MFSF_WatchcrowDailyNutrition", ref Settings.WatchcrowDailyNutrition, 0f, 100f);
            VisibilitySlider(listing, "MFSF_WatchcrowRefillThreshold", ref Settings.WatchcrowRefillThreshold, 0f,
                CrowNutritionPolicy.Capacity(Settings.WatchcrowCapacity));
            listing.CheckboxLabeled("MFSF_WatchcrowAllowPlants".Translate(), ref Settings.WatchcrowAllowPlants);
            listing.CheckboxLabeled("MFSF_WatchcrowAllowMeat".Translate(), ref Settings.WatchcrowAllowMeat);
            listing.CheckboxLabeled("MFSF_WatchcrowAllowMeals".Translate(), ref Settings.WatchcrowAllowMeals);
            listing.CheckboxLabeled("MFSF_WatchcrowAlarmEnabled".Translate(), ref Settings.WatchcrowAlarmEnabled);
            IntegerSlider(listing, "MFSF_WatchcrowAlarmCooldownTicks", ref Settings.WatchcrowAlarmCooldownTicks, 1, 6000000);
            IntegerSlider(listing, "MFSF_FacilityAlarmIntervalTicks", ref Settings.FacilityAlarmIntervalTicks, 0, 60000);
            Group(listing, "MFSF_GroupConstruction");
            listing.CheckboxLabeled("MFSF_OverrideFacilityCosts".Translate(), ref Settings.OverrideFacilityCosts);
            listing.Label("MFSF_CostRestart".Translate());
            if (Settings.OverrideFacilityCosts)
            {
                listing.Label("MFSF_LookoutMaterial".Translate());
                Settings.LookoutMaterialDef = listing.TextEntry(Settings.LookoutMaterialDef ?? "");
                IntegerSlider(listing, "MFSF_LookoutMaterialCount", ref Settings.LookoutMaterialCount, 1, 10000);
                listing.Label("MFSF_WatchcrowMaterial".Translate());
                Settings.WatchcrowMaterialDef = listing.TextEntry(Settings.WatchcrowMaterialDef ?? "");
                IntegerSlider(listing, "MFSF_WatchcrowMaterialCount", ref Settings.WatchcrowMaterialCount, 1, 10000);
            }
            Group(listing, "MFSF_GroupScope");
            listing.Label("MFSF_FogMapScope".Translate());
            listing.CheckboxLabeled("MFSF_FogScopeHome".Translate(), ref Settings.FogScopePlayerHome);
            listing.CheckboxLabeled("MFSF_FogScopeHostile".Translate(), ref Settings.FogScopeHostileSettlements);
            listing.CheckboxLabeled("MFSF_FogScopeSettlement".Translate(), ref Settings.FogScopeOtherSettlements);
            listing.CheckboxLabeled("MFSF_FogScopeQuest".Translate(), ref Settings.FogScopeQuestOrEncounter);
            listing.CheckboxLabeled("MFSF_FogScopeOther".Translate(), ref Settings.FogScopeOtherMaps);
            listing.CheckboxLabeled("MFSF_ShareVisionWithAllies".Translate(), ref Settings.ShareVisionWithAllies,
                "MFSF_ShareVisionWithAlliesDesc".Translate());
            listing.Label("MFSF_FactionSharingRefresh".Translate(Settings.FactionSharingRefreshTicks));
            Settings.FactionSharingRefreshTicks = Mathf.RoundToInt(listing.Slider(Settings.FactionSharingRefreshTicks, 1f, 600f));
            Group(listing, "MFSF_GroupPatrol");
            listing.CheckboxLabeled("MFSF_WorkPatrolEnabled".Translate(), ref Settings.WorkPatrolEnabled,
                "MFSF_WorkPatrolEnabledDesc".Translate());
            listing.Label("MFSF_PatrolDwellTicks".Translate(Settings.PatrolDwellTicks));
            Settings.PatrolDwellTicks = Mathf.RoundToInt(listing.Slider(Settings.PatrolDwellTicks, 0f, 600f));
            Group(listing, "MFSF_GroupPerformance");
            bool previouslyEnabled = Settings.PerformanceDiagnosticsEnabled;
            listing.CheckboxLabeled("MFSF_PerfEnabled".Translate(), ref Settings.PerformanceDiagnosticsEnabled,
                "MFSF_PerfEnabledDesc".Translate());
            if (Current.ProgramState == ProgramState.Playing && Current.Game != null)
            {
                int now = Find.TickManager.TicksGame;
                if (previouslyEnabled != Settings.PerformanceDiagnosticsEnabled)
                    foreach (Map map in Find.Maps)
                        MSFSightMapComponent.Get(map)?.SetPerformanceEnabled(Settings.PerformanceDiagnosticsEnabled, now);
                if (listing.ButtonText("MFSF_PerfReset".Translate()))
                    foreach (Map map in Find.Maps)
                        MSFSightMapComponent.Get(map)?.ResetPerformance(now);
                if (listing.ButtonText("MFSF_PerfReport".Translate()))
                {
                    var report = new System.Text.StringBuilder("[MFSF] performance capture (per loaded map)\n");
                    foreach (Map map in Find.Maps)
                        report.AppendLine(MSFSightMapComponent.Get(map)?.PerformanceReport(now) ?? "No MFSF map component.");
                    Log.Message(report.ToString());
                }
            }
            IntegerSlider(listing, "MFSF_KnownFogAlpha", ref Settings.KnownFogAlpha, 0, 255);
            IntegerSlider(listing, "MFSF_OpacityInitBudget", ref Settings.OpacityInitCellsPerTick, 32, 4096);
            IntegerSlider(listing, "MFSF_OpacityChangeBudget", ref Settings.OpacityChangesPerTick, 1, 512);
            IntegerSlider(listing, "MFSF_OpacityAuditBudget", ref Settings.OpacityAuditCellsPerTick, 0, 256);
            IntegerSlider(listing, "MFSF_OpacityRefreshBudget", ref Settings.OpacitySourceRefreshPerTick, 1, 32);
            IntegerSlider(listing, "MFSF_MaskWorkBudget", ref Settings.MaskWorkUnitsPerLane, 4096, 262144);
            listing.Label("MFSF_MaskWorkBudgetDesc".Translate());
            IntegerSlider(listing, "MFSF_SightPawnBudget", ref Settings.SightPawnChecksPerTick, 1, 64);
            IntegerSlider(listing, "MFSF_SightCleanupBudget", ref Settings.SightCleanupPerTick, 1, 64);
            IntegerSlider(listing, "MFSF_ContactCandidates", ref Settings.ContactCandidatesPerUpdate, 1, 256);
            IntegerSlider(listing, "MFSF_PawnIndexCandidates", ref Settings.PawnCandidatesPerCheck, 1, 1024);
            IntegerSlider(listing, "MFSF_MaxContacts", ref Settings.MaxContactsPerObserver, 1, 1024);
            IntegerSlider(listing, "MFSF_FogDirtyBudget", ref Settings.FogDirtyCellsPerFrame, 1, 8192);
            IntegerSlider(listing, "MFSF_FogChunkBudget", ref Settings.FogChunksPerFrame, 1, 32);
            IntegerSlider(listing, "MFSF_FacilityChecks", ref Settings.FacilityChecksPerTick, 1, 32);
            IntegerSlider(listing, "MFSF_FacilityCandidates", ref Settings.FacilityCandidatesPerCheck, 1, 1024);
            DrawSettingsWarnings(listing);
            settingsScroll.SetContentHeight(listing.CurHeight + 10f);
            listing.End();
            settingsScroll.End(inRect);
        }

        private void DrawSettingsWarnings(Listing_Standard listing)
        {
            var warnings = SettingsWarningPolicy.Evaluate(Settings.Enabled,
                Settings.ExperimentalFogOverlay, Settings.ExperimentalPawnConcealment,
                Settings.ExperimentalHiddenDamageText || Settings.ExperimentalHiddenTargetMarkers,
                Settings.ExperimentalSneak, Settings.ExperimentalNpcSneak,
                Settings.ExperimentalCombatTargeting,
                Settings.ExperimentalExistingAttackGuard || Settings.ExperimentalLostContactSearch,
                Settings.FogScopePlayerHome || Settings.FogScopeHostileSettlements ||
                    Settings.FogScopeOtherSettlements || Settings.FogScopeQuestOrEncounter || Settings.FogScopeOtherMaps,
                Settings.UpdateIntervalTicks, Settings.ContactMaxGapTicks, Settings.BaseDetectionRate,
                Settings.ExperimentalWatchcrow,
                Settings.WatchcrowAllowPlants || Settings.WatchcrowAllowMeat || Settings.WatchcrowAllowMeals,
                Settings.WatchcrowDailyNutrition);
            Group(listing, "MFSF_SettingsWarnings");
            listing.Label("MFSF_SettingsWarningsDesc".Translate());
            if (warnings == SettingsWarning.None)
                listing.Label("MFSF_SettingsWarningsNone".Translate());
            if ((warnings & SettingsWarning.FogRequired) != 0)
                listing.Label("MFSF_WarnFogRequired".Translate());
            if ((warnings & SettingsWarning.ConcealmentRequired) != 0)
                listing.Label("MFSF_WarnConcealmentRequired".Translate());
            if ((warnings & SettingsWarning.SneakRequired) != 0)
                listing.Label("MFSF_WarnSneakRequired".Translate());
            if ((warnings & SettingsWarning.CombatRequired) != 0)
                listing.Label("MFSF_WarnCombatRequired".Translate());
            if ((warnings & SettingsWarning.NoMapScope) != 0)
                listing.Label("MFSF_WarnNoMapScope".Translate());
            if ((warnings & SettingsWarning.SampleGap) != 0)
                listing.Label("MFSF_WarnSampleGap".Translate(Settings.UpdateIntervalTicks, Settings.ContactMaxGapTicks));
            if ((warnings & SettingsWarning.ZeroDetection) != 0)
                listing.Label("MFSF_WarnZeroDetection".Translate());
            if ((warnings & SettingsWarning.CrowFood) != 0)
                listing.Label("MFSF_WarnCrowFood".Translate());
            if ((warnings & SettingsWarning.CrowConsumption) != 0)
                listing.Label("MFSF_WarnCrowConsumption".Translate());
        }

        private static void IntegerSlider(Listing_Standard listing, string key, ref int value, int min, int max)
        {
            value = Mathf.Clamp(value, min, max);
            listing.Label(key.Translate(value));
            value = Mathf.RoundToInt(listing.Slider(value, min, max));
        }

        private static void VisibilitySlider(Listing_Standard listing, string key, ref float value,
            float min = 0f, float max = 1f)
        {
            value = float.IsFinite(value) ? Mathf.Clamp(value, min, max) : min;
            listing.Label(key.Translate(value.ToString("0.###")));
            value = listing.Slider(value, min, max);
        }
    }
}
