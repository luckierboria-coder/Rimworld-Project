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

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.CheckboxLabeled(
                "MSF_Settings_Enabled".Translate(),
                ref Settings.Enabled,
                "MSF_Settings_EnabledDesc".Translate());

            listing.CheckboxLabeled(
                "MSF_Settings_ShowDetectionMeters".Translate(),
                ref Settings.ShowDetectionMeters,
                "MSF_Settings_ShowDetectionMetersDesc".Translate());

            listing.Gap();
            listing.Label("MSF_Settings_SneakSpeed".Translate(Mathf.RoundToInt(Settings.SneakSpeedFactor * 100f)));
            Settings.SneakSpeedFactor = listing.Slider(Settings.SneakSpeedFactor, 0.35f, 0.9f);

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
            listing.End();
        }
    }
}
