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

        private readonly MSFSettingsView settingsView = new MSFSettingsView();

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

        public override void DoSettingsWindowContents(Rect inRect)
        {
            settingsView.Draw(this, inRect);
        }
    }
}
