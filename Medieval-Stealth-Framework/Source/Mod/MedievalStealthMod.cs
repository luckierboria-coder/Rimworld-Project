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

        private static readonly MedievalStealthSettings FallbackConfig = new MedievalStealthSettings();
        public static MedievalStealthSettings Config =>
            Instance != null ? Instance.Settings : FallbackConfig;

        public MedievalStealthMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<MedievalStealthSettings>();
            new Harmony(HarmonyId).PatchAll();
        }

        public override string SettingsCategory() => "MSF_ModName".Translate();

        private Vector2 settingsScroll;
        private float settingsContentHeight = 1500f;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var viewRect = new Rect(0f, 0f, Mathf.Max(1f, inRect.width - 20f),
                Mathf.Max(inRect.height, settingsContentHeight));
            Widgets.BeginScrollView(inRect, ref settingsScroll, viewRect);
            var listing = new Listing_Standard();
            listing.Begin(viewRect);

            listing.CheckboxLabeled(
                "MSF_Settings_Enabled".Translate(),
                ref Settings.Enabled,
                "MSF_Settings_EnabledDesc".Translate());

            listing.CheckboxLabeled(
                "MSF_Settings_ShowDetectionMeters".Translate(),
                ref Settings.ShowDetectionMeters,
                "MSF_Settings_ShowDetectionMetersDesc".Translate());

            listing.Gap();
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
            listing.Label("MSF_Settings_ViewRange".Translate(Settings.ViewRange.ToString("0")));
            Settings.ViewRange = listing.Slider(Settings.ViewRange, 8f, 40f);

            listing.Gap();
            listing.CheckboxLabeled("MFSF_FogPreview".Translate(), ref Settings.ExperimentalFogOverlay,
                "MFSF_FogPreviewDesc".Translate());
            listing.CheckboxLabeled("MFSF_PawnConcealment".Translate(), ref Settings.ExperimentalPawnConcealment,
                "MFSF_PawnConcealmentDesc".Translate());
            listing.CheckboxLabeled("MFSF_CombatTargeting".Translate(), ref Settings.ExperimentalCombatTargeting,
                "MFSF_CombatTargetingDesc".Translate());
            listing.CheckboxLabeled("MFSF_ExperimentalLostContactSearch".Translate(), ref Settings.ExperimentalLostContactSearch,
                "MFSF_ExperimentalLostContactSearchDesc".Translate());
            IntegerSlider(listing, "MFSF_LostContactSearchTicks", ref Settings.LostContactSearchTicks, 1, 60000);
            IntegerSlider(listing, "MFSF_LostContactCooldownTicks", ref Settings.LostContactCooldownTicks, 1, 60000);
            IntegerSlider(listing, "MFSF_LostContactSearchRadius", ref Settings.LostContactSearchRadius, 1, 8);
            IntegerSlider(listing, "MFSF_LostContactDwellTicks", ref Settings.LostContactDwellTicks, 1, 600);
            listing.CheckboxLabeled("MFSF_ExperimentalDelayedRaidNotice".Translate(), ref Settings.ExperimentalDelayedRaidNotice,
                "MFSF_ExperimentalDelayedRaidNoticeDesc".Translate());
            listing.CheckboxLabeled("MFSF_RaidNoticePause".Translate(), ref Settings.RaidNoticePause);
            listing.CheckboxLabeled("MFSF_RaidNoticeShowFaction".Translate(), ref Settings.RaidNoticeShowFaction);
            listing.CheckboxLabeled("MFSF_RaidNoticeOriginalText".Translate(), ref Settings.RaidNoticeOriginalText,
                "MFSF_RaidNoticeOriginalTextDesc".Translate());
            IntegerSlider(listing, "MFSF_RaidNoticeIntervalTicks", ref Settings.RaidNoticeIntervalTicks, 0, 60000);
            IntegerSlider(listing, "MFSF_RaidNoticeRetentionTicks", ref Settings.RaidNoticeRetentionTicks, 6000, 6000000);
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
            listing.CheckboxLabeled("MFSF_WorkPatrolEnabled".Translate(), ref Settings.WorkPatrolEnabled,
                "MFSF_WorkPatrolEnabledDesc".Translate());
            listing.Label("MFSF_PatrolDwellTicks".Translate(Settings.PatrolDwellTicks));
            Settings.PatrolDwellTicks = Mathf.RoundToInt(listing.Slider(Settings.PatrolDwellTicks, 0f, 600f));
            listing.CheckboxLabeled("MFSF_ForceCloseDetection".Translate(), ref Settings.ForceCloseDetection,
                "MFSF_ForceCloseDetectionDesc".Translate());
            listing.Label("MFSF_CloseSightRadius".Translate(Settings.CloseSightRadius));
            Settings.CloseSightRadius = Mathf.RoundToInt(listing.Slider(Settings.CloseSightRadius, 0f, 8f));
            listing.Label("MFSF_KnownFogAlpha".Translate(Settings.KnownFogAlpha));
            Settings.KnownFogAlpha = Mathf.RoundToInt(listing.Slider(Settings.KnownFogAlpha, 0f, 255f));
            settingsContentHeight = listing.CurHeight + 10f;
            listing.End();
            Widgets.EndScrollView();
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
