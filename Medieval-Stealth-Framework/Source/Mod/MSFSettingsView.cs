using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Draws the MFSF mod settings panel without the standard listing helper or the engine
    /// scroll view. RimWorld 1.7's UI backend does not paint engine scrollbars, and wrapping
    /// the listing in nested GUI groups left the panel blank. Every control is therefore placed
    /// at an absolute rect inside the viewport and only rows that fit completely are rendered;
    /// the scroll offset, scrollbar and page-step buttons come from MSFScrollPane.
    /// </summary>
    internal sealed class MSFSettingsView
    {
        private const float BarHeight = 34f;
        private const float BarGap = 6f;
        private const float RowGap = 4f;
        private const float CheckboxRowHeight = 28f;
        private const float ButtonRowHeight = 30f;
        private const float SliderRowHeight = 24f;
        private const float HeaderRowHeight = 32f;
        private const float TextFieldRowHeight = 30f;
        private const float LabelLineHeight = 20f;
        private const float GapHeight = 10f;

        private sealed class Row
        {
            public float Top;
            public float Height;
            public Action<float, float, float> Draw;
        }

        private readonly MSFScrollPane scrollPane = new MSFScrollPane();
        private readonly List<Row> rows = new List<Row>();
        private float contentWidth = 600f;
        private float totalHeight;
        private bool wasDragging;

        public void Draw(MedievalStealthMod mod, Rect inRect)
        {
            MedievalStealthSettings settings = mod.Settings;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            float width = Mathf.Max(320f, inRect.width);
            Rect viewport = new Rect(inRect.x, inRect.y + BarHeight + BarGap, width,
                Mathf.Max(60f, inRect.height - BarHeight - BarGap));
            contentWidth = Mathf.Max(200f, viewport.width - MSFScrollPane.WidthReserve - 12f);

            BuildRows(mod, settings);
            LayoutRows();
            scrollPane.SetContent(totalHeight, viewport.height);

            bool changed = scrollPane.HandleInput(viewport);
            if (!scrollPane.Dragging && (changed || wasDragging))
                scrollPane.ScrollTo(SnapScroll(scrollPane.ScrollY));
            wasDragging = scrollPane.Dragging;

            DrawTopBar(mod, settings, new Rect(inRect.x, inRect.y, width, BarHeight));

            float scrollY = scrollPane.ScrollY;
            float left = viewport.x + 4f;
            float bottom = scrollY + viewport.height;
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                if (row.Top + row.Height <= scrollY + 0.01f)
                    continue;
                if (row.Top >= bottom - 0.01f)
                    break;
                // Partial rows are skipped so no control can draw or receive clicks outside the viewport.
                if (row.Top < scrollY - 0.01f || row.Top + row.Height > bottom + 0.01f)
                    continue;
                row.Draw?.Invoke(left, viewport.y + row.Top - scrollY, contentWidth);
            }
            scrollPane.DrawScrollbar(viewport);
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private void DrawTopBar(MedievalStealthMod mod, MedievalStealthSettings settings, Rect bar)
        {
            float x = bar.x;
            float y = bar.y;
            if (Widgets.ButtonText(new Rect(x, y, 200f, 30f), "MFSF_ResetDefaults".Translate()))
            {
                settings.ResetDefaults();
                mod.WriteSettings();
                scrollPane.ScrollTo(0f);
            }
            if (scrollPane.MaxScroll <= 0.5f)
                return;
            if (Widgets.ButtonText(new Rect(x + 208f, y, 128f, 30f), "MFSF_ScrollUp".Translate()))
                ScrollPage(-1);
            if (Widgets.ButtonText(new Rect(x + 342f, y, 128f, 30f), "MFSF_ScrollDown".Translate()))
                ScrollPage(1);
            if (Widgets.ButtonText(new Rect(x + 476f, y, 112f, 30f), "MFSF_ScrollTop".Translate()))
                scrollPane.ScrollTo(0f);
            int percent = Mathf.RoundToInt(
                Mathf.Clamp01(scrollPane.ScrollY / Mathf.Max(1f, scrollPane.MaxScroll)) * 100f);
            Widgets.Label(new Rect(x + 596f, y + 4f, Mathf.Max(40f, bar.width - 600f), 24f),
                "MFSF_ScrollPosition".Translate(percent));
        }

        private void LayoutRows()
        {
            float y = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                row.Top = y;
                y += row.Height;
            }
            totalHeight = y;
        }

        private float SnapScroll(float desired)
        {
            if (rows.Count == 0)
                return 0f;
            float max = scrollPane.MaxScroll;
            desired = Mathf.Clamp(desired, 0f, max);
            float snapped = 0f;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Top <= desired + 0.5f)
                    snapped = rows[i].Top;
                else
                    break;
            }
            return Mathf.Clamp(snapped, 0f, max);
        }

        private void ScrollPage(int direction)
        {
            if (rows.Count == 0)
                return;
            float scrollY = scrollPane.ScrollY;
            float limit = scrollY + scrollPane.ViewHeight + 0.5f;
            int first = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Top <= scrollY + 0.5f)
                    first = i;
                else
                    break;
            }
            int visible = 0;
            for (int i = first; i < rows.Count; i++)
            {
                if (rows[i].Top + rows[i].Height <= limit)
                    visible++;
                else
                    break;
            }
            if (visible < 1)
                visible = 1;
            int target = Mathf.Clamp(first + direction * visible, 0, rows.Count - 1);
            scrollPane.ScrollTo(SnapScroll(rows[target].Top));
        }

        private void BuildRows(MedievalStealthMod mod, MedievalStealthSettings s)
        {
            rows.Clear();

            AddLabel("MFSF_SettingsRestartHint".Translate());

            AddGroup("MFSF_GroupGeneral");
            AddButton("MFSF_RuntimeAudit".Translate(), () => MSFRuntimeAudit.WriteReport());
            AddLabel("MFSF_RuntimeAuditDesc".Translate());
            if (Current.ProgramState == ProgramState.Playing && Current.Game != null)
            {
                AddLabel("MFSF_RemovalHint".Translate());
                AddButton("MFSF_SafeRemoval".Translate(), () => MSFSafeRemoval.Open());
            }
            AddCheckbox("MSF_Settings_Enabled".Translate(), "MSF_Settings_EnabledDesc".Translate(),
                () => s.Enabled, v => s.Enabled = v);
            AddCheckbox("MSF_Settings_ShowDetectionMeters".Translate(),
                "MSF_Settings_ShowDetectionMetersDesc".Translate(),
                () => s.ShowDetectionMeters, v => s.ShowDetectionMeters = v);
            AddGap();

            AddGroup("MFSF_GroupStealth");
            AddCheckbox("MFSF_SneakEnabled".Translate(), "MFSF_SneakEnabledDesc".Translate(),
                () => s.ExperimentalSneak, v => s.ExperimentalSneak = v);
            AddPercentSlider("MSF_Settings_SneakSpeed", () => s.SneakSpeedFactor, v => s.SneakSpeedFactor = v,
                0.05f, 1f);
            AddCheckbox("MFSF_NpcSneakEnabled".Translate(), "MFSF_NpcSneakEnabledDesc".Translate(),
                () => s.ExperimentalNpcSneak, v => s.ExperimentalNpcSneak = v);
            AddVisibilitySlider("MFSF_NpcSneakRaidProbability", () => s.NpcSneakRaidProbability,
                v => s.NpcSneakRaidProbability = v);
            AddIntegerSlider("MFSF_NpcSneakDecisionTicks", () => s.NpcSneakDecisionTicks,
                v => s.NpcSneakDecisionTicks = v, 1, 6000);
            AddVisibilitySlider("MFSF_VisibilityNormalMoving", () => s.NormalMovingVisibility,
                v => s.NormalMovingVisibility = v);
            AddVisibilitySlider("MFSF_VisibilityNormalStationary", () => s.NormalStationaryVisibility,
                v => s.NormalStationaryVisibility = v);
            AddVisibilitySlider("MFSF_VisibilitySneakMoving", () => s.SneakMovingVisibility,
                v => s.SneakMovingVisibility = v);
            AddVisibilitySlider("MFSF_VisibilitySneakStationary", () => s.SneakStationaryVisibility,
                v => s.SneakStationaryVisibility = v);
            AddVisibilitySlider("MFSF_VisibilityDarkness", () => s.DarknessVisibilityFloor,
                v => s.DarknessVisibilityFloor = v);
            AddVisibilitySlider("MFSF_VisibilityPlants", () => s.PlantVisibilityFloor,
                v => s.PlantVisibilityFloor = v);
            AddVisibilitySlider("MFSF_VisibilityCover", () => s.CoverVisibilityFloor,
                v => s.CoverVisibilityFloor = v);
            AddVisibilitySlider("MFSF_VisibilityMinimum", () => s.MinimumTargetVisibility,
                v => s.MinimumTargetVisibility = v, 0.001f);
            AddVisibilitySlider("MFSF_VisibilityBodyMin", () => s.BodySizeVisibilityMin,
                v => s.BodySizeVisibilityMin = v, 0.01f, 4f);
            AddVisibilitySlider("MFSF_VisibilityBodyMax", () => s.BodySizeVisibilityMax,
                v => s.BodySizeVisibilityMax = v, s.BodySizeVisibilityMin, 4f);
            AddGap();

            AddGroup("MFSF_GroupNoise");
            AddCheckbox("MFSF_ExperimentalAttackExposure".Translate(), null,
                () => s.ExperimentalAttackExposure, v => s.ExperimentalAttackExposure = v);
            AddCheckbox("MFSF_ExperimentalMeleeContact".Translate(),
                "MFSF_ExperimentalMeleeContactDesc".Translate(),
                () => s.ExperimentalMeleeContact, v => s.ExperimentalMeleeContact = v);
            AddIntegerSlider("MFSF_MeleeContactRadius", () => s.MeleeContactRadius,
                v => s.MeleeContactRadius = v, 1, 8);
            AddIntegerSlider("MFSF_MeleeContactTicks", () => s.MeleeContactTicks,
                v => s.MeleeContactTicks = v, 1, 6000);
            AddCheckbox("MFSF_ExperimentalHearing".Translate(), "MFSF_ExperimentalHearingDesc".Translate(),
                () => s.ExperimentalHearing, v => s.ExperimentalHearing = v);
            AddVisibilitySlider("MFSF_AttackExposureMultiplier", () => s.AttackExposureMultiplier,
                v => s.AttackExposureMultiplier = v, 1f, 20f);
            AddIntegerSlider("MFSF_AttackExposureTicks", () => s.AttackExposureTicks,
                v => s.AttackExposureTicks = v, 1, 6000);
            AddIntegerSlider("MFSF_NoiseMeleeRadius", () => s.NoiseMeleeRadius, v => s.NoiseMeleeRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseBowRadius", () => s.NoiseBowRadius, v => s.NoiseBowRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseCrossbowRadius", () => s.NoiseCrossbowRadius,
                v => s.NoiseCrossbowRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseFirearmRadius", () => s.NoiseFirearmRadius,
                v => s.NoiseFirearmRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseExplosionRadius", () => s.NoiseExplosionRadius,
                v => s.NoiseExplosionRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseDoorRadius", () => s.NoiseDoorRadius, v => s.NoiseDoorRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseUnknownRangedRadius", () => s.NoiseUnknownRangedRadius,
                v => s.NoiseUnknownRangedRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseFootstepRadius", () => s.NoiseFootstepRadius,
                v => s.NoiseFootstepRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseSneakFootstepRadius", () => s.NoiseSneakFootstepRadius,
                v => s.NoiseSneakFootstepRadius = v, 0, 128);
            AddIntegerSlider("MFSF_NoiseFootstepInterval", () => s.NoiseFootstepInterval,
                v => s.NoiseFootstepInterval = v, 1, 6000);
            AddIntegerSlider("MFSF_NoiseMemoryTicks", () => s.NoiseMemoryTicks, v => s.NoiseMemoryTicks = v, 1, 6000);
            AddIntegerSlider("MFSF_NoiseUncertaintyCells", () => s.NoiseUncertaintyCells,
                v => s.NoiseUncertaintyCells = v, 1, 64);
            AddIntegerSlider("MFSF_NoiseQueueCapacity", () => s.NoiseQueueCapacity,
                v => s.NoiseQueueCapacity = v, 1, 1024);
            AddIntegerSlider("MFSF_NoiseEventsPerTick", () => s.NoiseEventsPerTick,
                v => s.NoiseEventsPerTick = v, 1, 64);
            AddIntegerSlider("MFSF_NoiseListenersPerEvent", () => s.NoiseListenersPerEvent,
                v => s.NoiseListenersPerEvent = v, 1, 1024);
            AddTextField("MFSF_NoiseBowOverrides".Translate(), () => s.NoiseBowOverrides,
                v => s.NoiseBowOverrides = v);
            AddTextField("MFSF_NoiseCrossbowOverrides".Translate(), () => s.NoiseCrossbowOverrides,
                v => s.NoiseCrossbowOverrides = v);
            AddTextField("MFSF_NoiseFirearmOverrides".Translate(), () => s.NoiseFirearmOverrides,
                v => s.NoiseFirearmOverrides = v);
            AddGap();

            AddGroup("MFSF_GroupPerception");
            AddVisibilitySlider("MSF_Settings_ViewRange", () => s.ViewRange, v => s.ViewRange = v, 1f, 128f);
            AddVisibilitySlider("MFSF_BaseDetectionRate", () => s.BaseDetectionRate,
                v => s.BaseDetectionRate = v, 0f, 10f);
            AddVisibilitySlider("MFSF_MaxDetectionSeconds", () => s.MaxDetectionSeconds,
                v => s.MaxDetectionSeconds = v, 0.5f, 30f);
            AddVisibilitySlider("MFSF_DetectionDecay", () => s.DetectionDecayPerSecond,
                v => s.DetectionDecayPerSecond = v, 0f, 10f);
            AddIntegerSlider("MFSF_ViewHalfAngle", () => s.ViewHalfAngle, v => s.ViewHalfAngle = v, 0, 180);
            AddIntegerSlider("MFSF_UpdateInterval", () => s.UpdateIntervalTicks, v => s.UpdateIntervalTicks = v, 1, 600);
            AddIntegerSlider("MFSF_KnowledgeMemory", () => s.KnowledgeMemoryTicks,
                v => s.KnowledgeMemoryTicks = v, 0, 60000);
            AddIntegerSlider("MFSF_ContactMaxGap", () => s.ContactMaxGapTicks, v => s.ContactMaxGapTicks = v, 1, 3600);
            AddCheckbox("MFSF_ForceCloseDetection".Translate(), "MFSF_ForceCloseDetectionDesc".Translate(),
                () => s.ForceCloseDetection, v => s.ForceCloseDetection = v);
            AddIntegerSlider("MFSF_CloseSightRadius", () => s.CloseSightRadius, v => s.CloseSightRadius = v, 0, 8);
            AddCheckbox("MFSF_PreserveVanillaExploration".Translate(), null,
                () => s.PreserveVanillaExploration, v => s.PreserveVanillaExploration = v);
            AddGap();

            AddGroup("MFSF_GroupFog");
            AddCheckbox("MFSF_FogPreview".Translate(), "MFSF_FogPreviewDesc".Translate(),
                () => s.ExperimentalFogOverlay, v => s.ExperimentalFogOverlay = v);
            AddCheckbox("MFSF_PawnConcealment".Translate(), "MFSF_PawnConcealmentDesc".Translate(),
                () => s.ExperimentalPawnConcealment, v => s.ExperimentalPawnConcealment = v);
            AddCheckbox("MFSF_HiddenDamageText".Translate(), "MFSF_HiddenDamageTextDesc".Translate(),
                () => s.ExperimentalHiddenDamageText, v => s.ExperimentalHiddenDamageText = v);
            AddCheckbox("MFSF_HiddenTargetMarkers".Translate(), "MFSF_HiddenTargetMarkersDesc".Translate(),
                () => s.ExperimentalHiddenTargetMarkers, v => s.ExperimentalHiddenTargetMarkers = v);
            AddCheckbox("MFSF_CombatTargeting".Translate(), "MFSF_CombatTargetingDesc".Translate(),
                () => s.ExperimentalCombatTargeting, v => s.ExperimentalCombatTargeting = v);

            AddGroup("MFSF_GroupAI");
            AddCheckbox("MFSF_ExistingAttackGuard".Translate(), "MFSF_ExistingAttackGuardDesc".Translate(),
                () => s.ExperimentalExistingAttackGuard, v => s.ExperimentalExistingAttackGuard = v);
            AddIntegerSlider("MFSF_ExistingAttackGrace", () => s.ExistingAttackGraceTicks,
                v => s.ExistingAttackGraceTicks = v, 0, 6000);
            AddIntegerSlider("MFSF_ExistingAttackCheck", () => s.ExistingAttackCheckTicks,
                v => s.ExistingAttackCheckTicks = v, 1, 600);
            AddCheckbox("MFSF_ExperimentalLostContactSearch".Translate(),
                "MFSF_ExperimentalLostContactSearchDesc".Translate(),
                () => s.ExperimentalLostContactSearch, v => s.ExperimentalLostContactSearch = v);
            AddIntegerSlider("MFSF_LostContactSearchTicks", () => s.LostContactSearchTicks,
                v => s.LostContactSearchTicks = v, 1, 60000);
            AddIntegerSlider("MFSF_LostContactCooldownTicks", () => s.LostContactCooldownTicks,
                v => s.LostContactCooldownTicks = v, 1, 60000);
            AddIntegerSlider("MFSF_LostContactSearchRadius", () => s.LostContactSearchRadius,
                v => s.LostContactSearchRadius = v, 1, 8);
            AddIntegerSlider("MFSF_LostContactDwellTicks", () => s.LostContactDwellTicks,
                v => s.LostContactDwellTicks = v, 1, 600);

            AddGroup("MFSF_GroupRaid");
            AddCheckbox("MFSF_ExperimentalDelayedRaidNotice".Translate(),
                "MFSF_ExperimentalDelayedRaidNoticeDesc".Translate(),
                () => s.ExperimentalDelayedRaidNotice, v => s.ExperimentalDelayedRaidNotice = v);
            AddCheckbox("MFSF_RaidNoticePause".Translate(), null, () => s.RaidNoticePause, v => s.RaidNoticePause = v);
            AddCheckbox("MFSF_RaidNoticeShowFaction".Translate(), null,
                () => s.RaidNoticeShowFaction, v => s.RaidNoticeShowFaction = v);
            AddCheckbox("MFSF_RaidNoticeOriginalText".Translate(), "MFSF_RaidNoticeOriginalTextDesc".Translate(),
                () => s.RaidNoticeOriginalText, v => s.RaidNoticeOriginalText = v);
            AddIntegerSlider("MFSF_RaidNoticeIntervalTicks", () => s.RaidNoticeIntervalTicks,
                v => s.RaidNoticeIntervalTicks = v, 0, 60000);
            AddIntegerSlider("MFSF_RaidNoticeRetentionTicks", () => s.RaidNoticeRetentionTicks,
                v => s.RaidNoticeRetentionTicks = v, 6000, 6000000);

            AddGroup("MFSF_GroupLookout");
            AddCheckbox("MFSF_ExperimentalLookout".Translate(), "MFSF_ExperimentalLookoutDesc".Translate(),
                () => s.ExperimentalLookout, v => s.ExperimentalLookout = v);
            AddIntegerSlider("MFSF_LookoutRadius", () => s.LookoutRadius, v => s.LookoutRadius = v, 1, 128);
            AddVisibilitySlider("MFSF_LookoutEfficiency", () => s.LookoutEfficiency,
                v => s.LookoutEfficiency = v, 0f, 10f);
            AddCheckbox("MFSF_LookoutPenetrateWalls".Translate(), null,
                () => s.LookoutPenetrateWalls, v => s.LookoutPenetrateWalls = v);
            AddIntegerSlider("MFSF_LookoutShiftTicks", () => s.LookoutShiftTicks, v => s.LookoutShiftTicks = v, 60, 60000);
            AddCheckbox("MFSF_LookoutAutoStaffing".Translate(), "MFSF_LookoutAutoStaffingDesc".Translate(),
                () => s.LookoutAutoStaffing, v => s.LookoutAutoStaffing = v);
            AddIntegerSlider("MFSF_LookoutRestTicks", () => s.LookoutRestTicks, v => s.LookoutRestTicks = v, 0, 60000);
            AddCheckbox("MFSF_LookoutAlarmEnabled".Translate(), null,
                () => s.LookoutAlarmEnabled, v => s.LookoutAlarmEnabled = v);
            AddIntegerSlider("MFSF_LookoutAlarmCooldownTicks", () => s.LookoutAlarmCooldownTicks,
                v => s.LookoutAlarmCooldownTicks = v, 1, 6000000);

            AddGroup("MFSF_GroupWatchcrow");
            AddCheckbox("MFSF_ExperimentalWatchcrow".Translate(), "MFSF_ExperimentalWatchcrowDesc".Translate(),
                () => s.ExperimentalWatchcrow, v => s.ExperimentalWatchcrow = v);
            AddIntegerSlider("MFSF_WatchcrowRadius", () => s.WatchcrowRadius, v => s.WatchcrowRadius = v, 1, 128);
            AddVisibilitySlider("MFSF_WatchcrowEfficiency", () => s.WatchcrowEfficiency,
                v => s.WatchcrowEfficiency = v, 0f, 10f);
            AddCheckbox("MFSF_WatchcrowPenetrateWalls".Translate(), null,
                () => s.WatchcrowPenetrateWalls, v => s.WatchcrowPenetrateWalls = v);
            AddVisibilitySlider("MFSF_WatchcrowCapacity", () => s.WatchcrowCapacity,
                v => s.WatchcrowCapacity = v, 0.01f, 100f);
            AddVisibilitySlider("MFSF_WatchcrowDailyNutrition", () => s.WatchcrowDailyNutrition,
                v => s.WatchcrowDailyNutrition = v, 0f, 100f);
            AddVisibilitySlider("MFSF_WatchcrowRefillThreshold", () => s.WatchcrowRefillThreshold,
                v => s.WatchcrowRefillThreshold = v, 0f, CrowNutritionPolicy.Capacity(s.WatchcrowCapacity));
            AddCheckbox("MFSF_WatchcrowAllowPlants".Translate(), null,
                () => s.WatchcrowAllowPlants, v => s.WatchcrowAllowPlants = v);
            AddCheckbox("MFSF_WatchcrowAllowMeat".Translate(), null,
                () => s.WatchcrowAllowMeat, v => s.WatchcrowAllowMeat = v);
            AddCheckbox("MFSF_WatchcrowAllowMeals".Translate(), null,
                () => s.WatchcrowAllowMeals, v => s.WatchcrowAllowMeals = v);
            AddCheckbox("MFSF_WatchcrowAlarmEnabled".Translate(), null,
                () => s.WatchcrowAlarmEnabled, v => s.WatchcrowAlarmEnabled = v);
            AddIntegerSlider("MFSF_WatchcrowAlarmCooldownTicks", () => s.WatchcrowAlarmCooldownTicks,
                v => s.WatchcrowAlarmCooldownTicks = v, 1, 6000000);
            AddIntegerSlider("MFSF_FacilityAlarmIntervalTicks", () => s.FacilityAlarmIntervalTicks,
                v => s.FacilityAlarmIntervalTicks = v, 0, 60000);

            AddGroup("MFSF_GroupConstruction");
            AddCheckbox("MFSF_OverrideFacilityCosts".Translate(), null,
                () => s.OverrideFacilityCosts, v => s.OverrideFacilityCosts = v);
            AddLabel("MFSF_CostRestart".Translate());
            if (s.OverrideFacilityCosts)
            {
                AddTextField("MFSF_LookoutMaterial".Translate(), () => s.LookoutMaterialDef,
                    v => s.LookoutMaterialDef = v);
                AddIntegerSlider("MFSF_LookoutMaterialCount", () => s.LookoutMaterialCount,
                    v => s.LookoutMaterialCount = v, 1, 10000);
                AddTextField("MFSF_WatchcrowMaterial".Translate(), () => s.WatchcrowMaterialDef,
                    v => s.WatchcrowMaterialDef = v);
                AddIntegerSlider("MFSF_WatchcrowMaterialCount", () => s.WatchcrowMaterialCount,
                    v => s.WatchcrowMaterialCount = v, 1, 10000);
            }

            AddGroup("MFSF_GroupScope");
            AddLabel("MFSF_FogMapScope".Translate());
            AddCheckbox("MFSF_FogScopeHome".Translate(), null,
                () => s.FogScopePlayerHome, v => s.FogScopePlayerHome = v);
            AddCheckbox("MFSF_FogScopeHostile".Translate(), null,
                () => s.FogScopeHostileSettlements, v => s.FogScopeHostileSettlements = v);
            AddCheckbox("MFSF_FogScopeSettlement".Translate(), null,
                () => s.FogScopeOtherSettlements, v => s.FogScopeOtherSettlements = v);
            AddCheckbox("MFSF_FogScopeQuest".Translate(), null,
                () => s.FogScopeQuestOrEncounter, v => s.FogScopeQuestOrEncounter = v);
            AddCheckbox("MFSF_FogScopeOther".Translate(), null,
                () => s.FogScopeOtherMaps, v => s.FogScopeOtherMaps = v);
            AddCheckbox("MFSF_ShareVisionWithAllies".Translate(), "MFSF_ShareVisionWithAlliesDesc".Translate(),
                () => s.ShareVisionWithAllies, v => s.ShareVisionWithAllies = v);
            AddIntegerSlider("MFSF_FactionSharingRefresh", () => s.FactionSharingRefreshTicks,
                v => s.FactionSharingRefreshTicks = v, 1, 600);

            AddGroup("MFSF_GroupPatrol");
            AddCheckbox("MFSF_WorkPatrolEnabled".Translate(), "MFSF_WorkPatrolEnabledDesc".Translate(),
                () => s.WorkPatrolEnabled, v => s.WorkPatrolEnabled = v);
            AddIntegerSlider("MFSF_PatrolDwellTicks", () => s.PatrolDwellTicks, v => s.PatrolDwellTicks = v, 0, 600);

            AddGroup("MFSF_GroupTelescope");
            AddIntegerSlider("MFSF_TelescopeAimTicks", () => s.TelescopeAimTicks,
                v => s.TelescopeAimTicks = v, 1, 6000);
            // The setting stores the radius; the UI shows the observation diameter
            // (diameter = 2 * radius + 1, so radius 7 = diameter 15 cells).
            AddSliderRow("MFSF_TelescopeRadius".Translate(s.TelescopeRadius * 2 + 1),
                () => Mathf.Clamp(s.TelescopeRadius, TelescopePolicy.MinRadius, TelescopePolicy.MaxRadius),
                v =>
                {
                    int rounded = Mathf.Clamp(Mathf.RoundToInt(v), TelescopePolicy.MinRadius, TelescopePolicy.MaxRadius);
                    if (rounded != s.TelescopeRadius) s.TelescopeRadius = rounded;
                }, TelescopePolicy.MinRadius, TelescopePolicy.MaxRadius, true);
            AddIntegerSlider("MFSF_TelescopeMaxRange", () => s.TelescopeMaxRange,
                v => s.TelescopeMaxRange = v, 0, 512);
            AddIntegerSlider("MFSF_TelescopeCooldownTicks", () => s.TelescopeCooldownTicks,
                v => s.TelescopeCooldownTicks = v, 0, 60000);
            AddVisibilitySlider("MFSF_TelescopeMinSight", () => s.TelescopeMinSight,
                v => s.TelescopeMinSight = v, 0.001f, 1f);
            AddVisibilitySlider("MFSF_TelescopeMinManipulation", () => s.TelescopeMinManipulation,
                v => s.TelescopeMinManipulation = v, 0.001f, 1f);
            AddCheckbox("MFSF_TelescopeNpcAutoUse".Translate(), "MFSF_TelescopeNpcAutoUseDesc".Translate(),
                () => s.TelescopeNpcAutoUse, v => s.TelescopeNpcAutoUse = v);
            AddCheckbox("MFSF_TelescopeShareWithAllies".Translate(), null,
                () => s.TelescopeShareWithAllies, v => s.TelescopeShareWithAllies = v);
            AddCheckbox("MFSF_TelescopeHandheldRender".Translate(), "MFSF_TelescopeHandheldRenderDesc".Translate(),
                () => s.TelescopeHandheldRender, v => s.TelescopeHandheldRender = v);
            AddPercentSlider("MFSF_TelescopeNpcCarryChance", () => s.TelescopeNpcCarryChance,
                v => s.TelescopeNpcCarryChance = v, 0f, 1f);
            AddIntegerSlider("MFSF_TelescopeNpcObserveTicks", () => s.TelescopeNpcObserveTicks,
                v => s.TelescopeNpcObserveTicks = v, 120, 6000);
            AddIntegerSlider("MFSF_TelescopeNpcCooldownTicks", () => s.TelescopeNpcCooldownTicks,
                v => s.TelescopeNpcCooldownTicks = v, 0, 60000);
            AddIntegerSlider("MFSF_TelescopeChecksPerTick", () => s.TelescopeChecksPerTick,
                v => s.TelescopeChecksPerTick = v, 1, 32);

            AddGroup("MFSF_GroupPerformance");
            AddCheckbox("MFSF_PerfEnabled".Translate(), "MFSF_PerfEnabledDesc".Translate(),
                () => s.PerformanceDiagnosticsEnabled,
                v =>
                {
                    if (s.PerformanceDiagnosticsEnabled == v)
                        return;
                    s.PerformanceDiagnosticsEnabled = v;
                    if (Current.ProgramState == ProgramState.Playing && Current.Game != null)
                    {
                        int now = Find.TickManager.TicksGame;
                        foreach (Map map in Find.Maps)
                            MSFSightMapComponent.Get(map)?.SetPerformanceEnabled(v, now);
                    }
                });
            if (Current.ProgramState == ProgramState.Playing && Current.Game != null)
            {
                AddButton("MFSF_PerfReset".Translate(), () =>
                {
                    int now = Find.TickManager.TicksGame;
                    foreach (Map map in Find.Maps)
                        MSFSightMapComponent.Get(map)?.ResetPerformance(now);
                });
                AddButton("MFSF_PerfReport".Translate(), () =>
                {
                    int now = Find.TickManager.TicksGame;
                    var report = new System.Text.StringBuilder("[MFSF] performance capture (per loaded map)\n");
                    foreach (Map map in Find.Maps)
                        report.AppendLine(MSFSightMapComponent.Get(map)?.PerformanceReport(now) ??
                            "No MFSF map component.");
                    Log.Message(report.ToString());
                });
            }
            AddIntegerSlider("MFSF_KnownFogAlpha", () => s.KnownFogAlpha, v => s.KnownFogAlpha = v, 0, 255);
            AddIntegerSlider("MFSF_OpacityInitBudget", () => s.OpacityInitCellsPerTick,
                v => s.OpacityInitCellsPerTick = v, 32, 4096);
            AddIntegerSlider("MFSF_OpacityChangeBudget", () => s.OpacityChangesPerTick,
                v => s.OpacityChangesPerTick = v, 1, 512);
            AddIntegerSlider("MFSF_OpacityAuditBudget", () => s.OpacityAuditCellsPerTick,
                v => s.OpacityAuditCellsPerTick = v, 0, 256);
            AddIntegerSlider("MFSF_OpacityRefreshBudget", () => s.OpacitySourceRefreshPerTick,
                v => s.OpacitySourceRefreshPerTick = v, 1, 32);
            AddIntegerSlider("MFSF_MaskWorkBudget", () => s.MaskWorkUnitsPerLane,
                v => s.MaskWorkUnitsPerLane = v, 4096, 262144);
            AddLabel("MFSF_MaskWorkBudgetDesc".Translate());
            AddIntegerSlider("MFSF_SightPawnBudget", () => s.SightPawnChecksPerTick,
                v => s.SightPawnChecksPerTick = v, 1, 64);
            AddIntegerSlider("MFSF_SightCleanupBudget", () => s.SightCleanupPerTick,
                v => s.SightCleanupPerTick = v, 1, 64);
            AddIntegerSlider("MFSF_ContactCandidates", () => s.ContactCandidatesPerUpdate,
                v => s.ContactCandidatesPerUpdate = v, 1, 256);
            AddIntegerSlider("MFSF_PawnIndexCandidates", () => s.PawnCandidatesPerCheck,
                v => s.PawnCandidatesPerCheck = v, 1, 1024);
            AddIntegerSlider("MFSF_MaxContacts", () => s.MaxContactsPerObserver,
                v => s.MaxContactsPerObserver = v, 1, 1024);
            AddIntegerSlider("MFSF_FogDirtyBudget", () => s.FogDirtyCellsPerFrame,
                v => s.FogDirtyCellsPerFrame = v, 1, 8192);
            AddIntegerSlider("MFSF_FogChunkBudget", () => s.FogChunksPerFrame,
                v => s.FogChunksPerFrame = v, 1, 32);
            AddIntegerSlider("MFSF_FacilityChecks", () => s.FacilityChecksPerTick,
                v => s.FacilityChecksPerTick = v, 1, 32);
            AddIntegerSlider("MFSF_FacilityCandidates", () => s.FacilityCandidatesPerCheck,
                v => s.FacilityCandidatesPerCheck = v, 1, 1024);

            AddWarnings(s);
        }

        private void AddWarnings(MedievalStealthSettings s)
        {
            SettingsWarning warnings = SettingsWarningPolicy.Evaluate(s.Enabled,
                s.ExperimentalFogOverlay, s.ExperimentalPawnConcealment,
                s.ExperimentalHiddenDamageText || s.ExperimentalHiddenTargetMarkers,
                s.ExperimentalSneak, s.ExperimentalNpcSneak,
                s.ExperimentalCombatTargeting,
                s.ExperimentalExistingAttackGuard || s.ExperimentalLostContactSearch,
                s.FogScopePlayerHome || s.FogScopeHostileSettlements ||
                    s.FogScopeOtherSettlements || s.FogScopeQuestOrEncounter || s.FogScopeOtherMaps,
                s.UpdateIntervalTicks, s.ContactMaxGapTicks, s.BaseDetectionRate,
                s.ExperimentalWatchcrow,
                s.WatchcrowAllowPlants || s.WatchcrowAllowMeat || s.WatchcrowAllowMeals,
                s.WatchcrowDailyNutrition);
            AddGroup("MFSF_SettingsWarnings");
            AddLabel("MFSF_SettingsWarningsDesc".Translate());
            if (warnings == SettingsWarning.None)
                AddLabel("MFSF_SettingsWarningsNone".Translate());
            if ((warnings & SettingsWarning.FogRequired) != 0)
                AddLabel("MFSF_WarnFogRequired".Translate());
            if ((warnings & SettingsWarning.ConcealmentRequired) != 0)
                AddLabel("MFSF_WarnConcealmentRequired".Translate());
            if ((warnings & SettingsWarning.SneakRequired) != 0)
                AddLabel("MFSF_WarnSneakRequired".Translate());
            if ((warnings & SettingsWarning.CombatRequired) != 0)
                AddLabel("MFSF_WarnCombatRequired".Translate());
            if ((warnings & SettingsWarning.NoMapScope) != 0)
                AddLabel("MFSF_WarnNoMapScope".Translate());
            if ((warnings & SettingsWarning.SampleGap) != 0)
                AddLabel("MFSF_WarnSampleGap".Translate(s.UpdateIntervalTicks, s.ContactMaxGapTicks));
            if ((warnings & SettingsWarning.ZeroDetection) != 0)
                AddLabel("MFSF_WarnZeroDetection".Translate());
            if ((warnings & SettingsWarning.CrowFood) != 0)
                AddLabel("MFSF_WarnCrowFood".Translate());
            if ((warnings & SettingsWarning.CrowConsumption) != 0)
                AddLabel("MFSF_WarnCrowConsumption".Translate());
        }

        private float MeasureLabel(string text)
        {
            if (string.IsNullOrEmpty(text))
                return LabelLineHeight;
            return Mathf.Max(LabelLineHeight, Text.CalcHeight(text, Mathf.Max(40f, contentWidth - 8f)));
        }

        private void AddGroup(string key)
        {
            string text = key.Translate();
            rows.Add(new Row
            {
                Height = HeaderRowHeight,
                Draw = (x, y, w) =>
                {
                    Widgets.DrawLineHorizontal(x, y + 4f, Mathf.Max(10f, w - 8f), new Color(1f, 1f, 1f, 0.18f));
                    Widgets.Label(new Rect(x, y + 9f, w - 8f, 22f), text);
                }
            });
        }

        private void AddLabel(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            float height = MeasureLabel(text);
            rows.Add(new Row
            {
                Height = height + 2f,
                Draw = (x, y, w) => Widgets.Label(new Rect(x, y, w - 8f, height), text)
            });
        }

        private void AddGap()
        {
            rows.Add(new Row { Height = GapHeight });
        }

        private void AddButton(string label, Action onClick)
        {
            rows.Add(new Row
            {
                Height = ButtonRowHeight + RowGap,
                Draw = (x, y, w) =>
                {
                    if (Widgets.ButtonText(new Rect(x, y, Mathf.Min(w, 420f), 28f), label))
                        onClick?.Invoke();
                }
            });
        }

        private void AddCheckbox(string label, string tooltip, Func<bool> get, Action<bool> set)
        {
            float height = Mathf.Max(CheckboxRowHeight,
                Text.CalcHeight(label, Mathf.Max(40f, contentWidth - 28f)) + 4f);
            rows.Add(new Row
            {
                Height = height + RowGap,
                Draw = (x, y, w) =>
                {
                    var rect = new Rect(x, y, w, height);
                    if (!string.IsNullOrEmpty(tooltip))
                    {
                        if (Mouse.IsOver(rect))
                            Widgets.DrawHighlight(rect);
                        TooltipHandler.TipRegion(rect, tooltip);
                    }
                    bool value = get();
                    Widgets.CheckboxLabeled(rect, label, ref value, false, null, null, false, false);
                    if (value != get())
                        set(value);
                }
            });
        }

        private void AddIntegerSlider(string key, Func<int> get, Action<int> set, int min, int max)
        {
            int value = Mathf.Clamp(get(), min, max);
            AddSliderRow(key.Translate(value),
                () => Mathf.Clamp(get(), min, max),
                v =>
                {
                    int rounded = Mathf.Clamp(Mathf.RoundToInt(v), min, max);
                    if (rounded != get())
                        set(rounded);
                }, min, max, true);
        }

        private void AddVisibilitySlider(string key, Func<float> get, Action<float> set,
            float min = 0f, float max = 1f)
        {
            float value = get();
            value = float.IsFinite(value) ? Mathf.Clamp(value, min, max) : min;
            AddSliderRow(key.Translate(value.ToString("0.###")),
                () =>
                {
                    float current = get();
                    return float.IsFinite(current) ? Mathf.Clamp(current, min, max) : min;
                },
                v =>
                {
                    if (!float.IsFinite(v))
                        v = min;
                    v = Mathf.Clamp(v, min, max);
                    if (!Mathf.Approximately(v, get()))
                        set(v);
                }, min, max, false);
        }

        private void AddPercentSlider(string key, Func<float> get, Action<float> set, float min, float max)
        {
            float value = get();
            value = float.IsFinite(value) ? Mathf.Clamp(value, min, max) : min;
            AddSliderRow(key.Translate(Mathf.RoundToInt(value * 100f)),
                () =>
                {
                    float current = get();
                    return float.IsFinite(current) ? Mathf.Clamp(current, min, max) : min;
                },
                v =>
                {
                    if (!float.IsFinite(v))
                        v = min;
                    v = Mathf.Clamp(v, min, max);
                    if (!Mathf.Approximately(v, get()))
                        set(v);
                }, min, max, false);
        }

        private void AddSliderRow(string label, Func<float> get, Action<float> set,
            float min, float max, bool integer)
        {
            float labelHeight = MeasureLabel(label);
            rows.Add(new Row
            {
                Height = labelHeight + SliderRowHeight + RowGap,
                Draw = (x, y, w) =>
                {
                    Widgets.Label(new Rect(x, y, w - 8f, labelHeight), label);
                    float current = get();
                    float next = Widgets.HorizontalSlider(
                        new Rect(x + 2f, y + labelHeight, Mathf.Max(40f, w - 12f), SliderRowHeight),
                        current, min, max, false, null, null, null, integer ? 1f : -1f);
                    if (!float.IsFinite(next))
                        next = min;
                    set(Mathf.Clamp(next, min, max));
                }
            });
        }

        private void AddTextField(string label, Func<string> get, Action<string> set)
        {
            float labelHeight = MeasureLabel(label);
            rows.Add(new Row
            {
                Height = labelHeight + TextFieldRowHeight + RowGap,
                Draw = (x, y, w) =>
                {
                    Widgets.Label(new Rect(x, y, w - 8f, labelHeight), label);
                    string current = get() ?? string.Empty;
                    string next = Widgets.TextField(
                        new Rect(x + 2f, y + labelHeight, Mathf.Min(Mathf.Max(80f, w - 12f), 460f), 28f),
                        current);
                    if (!string.Equals(next, current, StringComparison.Ordinal))
                        set(next ?? string.Empty);
                }
            });
        }
    }
}
