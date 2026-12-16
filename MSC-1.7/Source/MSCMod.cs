using MSC.Core;
using MSC.Melee;
using MSC.Range;
using UnityEngine;
using Verse;

namespace MSC
{
    public sealed class MSCSettings : ModSettings
    {
        public CoreSettings core = new CoreSettings();
        public MeleeSettings melee = new MeleeSettings();
        public CombatStandsRangedSettings range = new CombatStandsRangedSettings();

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref core, "stamina");
            Scribe_Deep.Look(ref melee, "melee");
            Scribe_Deep.Look(ref range, "range");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                core ??= new CoreSettings();
                melee ??= new MeleeSettings();
                range ??= new CombatStandsRangedSettings();
            }
        }
    }

    public sealed class MSCMod : Mod
    {
        public static MSCSettings Settings { get; private set; }
        private int page;

        public MSCMod(ModContentPack content) : base(content)
        {
            MeleeSettingsCatalog.EnsureRegistered();
            Settings = GetSettings<MSCSettings>();
            CombatStamina.Depleted += pawn => GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
            MeleeBootstrap.Initialize();
            Log.Message("[MSC] Unified combat mod initialized.");
        }

        public override string SettingsCategory() => "MSC";

        public override void DoSettingsWindowContents(Rect rect)
        {
            string[] labels = { "Stamina / 耐力", "Melee / 近战", "Range / 远程" };
            float width = rect.width / 3f;
            for (int i = 0; i < labels.Length; i++)
                if (Widgets.ButtonText(new Rect(rect.x + width * i, rect.y, width - 4f, 32f), labels[i]))
                    page = i;
            Rect body = new Rect(rect.x, rect.y + 40f, rect.width, rect.height - 40f);
            if (page == 1) Settings.melee.DoWindowContents(body);
            else if (page == 2) Settings.range.DoSettingsWindowContents(body);
            else DrawStamina(body);
        }

        private static void DrawStamina(Rect rect)
        {
            var l = new Listing_Standard();
            l.Begin(rect);
            l.Label("Combat stamina maximum / 战斗耐力上限: " + CombatStamina.Maximum.ToString("0.0"));
            Settings.core.maximum = l.Slider(CombatStamina.Maximum, 1f, 1000f);
            l.Label("Minimum stamina to activate / 启动最低耐力: " + CombatStamina.ActivationMinimum.ToString("0.0"));
            Settings.core.activationMinimum = l.Slider(CombatStamina.ActivationMinimum, 0f, CombatStamina.Maximum);
            l.Label("Recovery per 60 simulation ticks / 每60游戏Tick恢复: " + CombatStamina.Recovery.ToString("0.00"));
            Settings.core.recoveryPerSecond = l.Slider(CombatStamina.Recovery, 0f, 100f);
            l.End();
        }
    }
}
