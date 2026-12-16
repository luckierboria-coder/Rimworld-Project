using MSC.Core;
using RimWorld;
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
        private Vector2 staminaScroll;
        private string sourceDefName = "";

        public MSCMod(ModContentPack content) : base(content)
        {
            MeleeSettingsCatalog.EnsureRegistered();
            Settings = GetSettings<MSCSettings>();
            CombatStamina.Depleted += pawn => GameComponent_RangedStanceRegistry.Instance?.ClearStance(pawn);
            // Keep the settings instance available even if an optional runtime hook fails.
            try { MeleeBootstrap.Initialize(); }
            catch (System.Exception e) { Log.Error("[MSC] Bootstrap failed; some combat features unavailable: " + e); }
            Log.Message("[MSC] Unified combat mod initialized.");
        }

        public override string SettingsCategory() => "MSC";

        public override void DoSettingsWindowContents(Rect rect)
        {
            string[] labels = { "MSC_UI_StaminaTab".Translate(), "MSC_UI_Melee".Translate(), "MSC_UI_Range".Translate() };
            float width = rect.width / 3f;
            for (int i = 0; i < labels.Length; i++)
                if (Widgets.ButtonText(new Rect(rect.x + width * i, rect.y, width - 4f, 32f), labels[i]))
                    page = i;
            Rect body = new Rect(rect.x, rect.y + 40f, rect.width, rect.height - 40f);
            if (page == 1) Settings.melee.DoWindowContents(body);
            else if (page == 2) Settings.range.DoSettingsWindowContents(body);
            else DrawStamina(body);
        }

        private void DrawStamina(Rect rect)
        {
            var view = new Rect(0f, 0f, rect.width - 20f, 1850f);
            Widgets.BeginScrollView(rect, ref staminaScroll, view);
            var l = new Listing_Standard();
            l.Begin(view);
            l.Label("MSC_Set_Max".Translate() + CombatStamina.Maximum.ToString("0.0"));
            Settings.core.maximum = l.Slider(CombatStamina.Maximum, 1f, 1000f);
            l.Label("MSC_Set_Activate".Translate() + CombatStamina.ActivationMinimum.ToString("0.0"));
            Settings.core.activationMinimum = l.Slider(CombatStamina.ActivationMinimum, 0f, CombatStamina.Maximum);
            l.Label("MSC_Set_Recover".Translate() + CombatStamina.Recovery.ToString("0.00"));
            Settings.core.recoveryPerSecond = l.Slider(CombatStamina.Recovery, 0f, 100f);
            l.Label("MSC_Set_CombatRecover".Translate() + CombatStamina.CombatRecoveryFactor.ToString("0.00"));
            Settings.core.combatRecoveryFactor = l.Slider(CombatStamina.CombatRecoveryFactor, 0f, 1f);
            l.Label("MSC_Set_StanceRecover".Translate() + CombatStamina.StanceCombatRecoveryFactor.ToString("0.00"));
            Settings.core.stanceCombatRecoveryFactor = l.Slider(CombatStamina.StanceCombatRecoveryFactor, 0f, Mathf.Max(0.0001f, CombatStamina.CombatRecoveryFactor));
            l.Label("MSC_Set_RecoveryMemory".Translate() + CombatStamina.RecoveryCombatMemoryTicks);
            Settings.core.recoveryCombatMemoryTicks = Mathf.RoundToInt(l.Slider(CombatStamina.RecoveryCombatMemoryTicks, 1f, 36000f));
            l.Label("MSC_Set_MinParry".Translate() + CombatStamina.MinimumParryEfficiency.ToString("0.00"));
            Settings.core.minimumParryEfficiency = l.Slider(CombatStamina.MinimumParryEfficiency, 0.01f, 1f);
            l.Label("MSC_Set_N".Translate() + CombatStamina.AttackMinimum.ToString("0.00"));
            Settings.core.attackMinimum = l.Slider(CombatStamina.AttackMinimum, 0.01f, CombatStamina.Maximum - 0.01f);
            l.Label("MSC_Set_M".Translate() + CombatStamina.SlowThreshold.ToString("0.00"));
            Settings.core.slowThreshold = l.Slider(CombatStamina.SlowThreshold, CombatStamina.AttackMinimum + 0.01f, CombatStamina.Maximum);
            l.Label("MSC_Set_LowMove".Translate() + CombatStamina.LowMovementFactor.ToString("0.00"));
            Settings.core.lowMovementFactor = l.Slider(CombatStamina.LowMovementFactor, 0.05f, 1f);
            l.GapLine();
            l.Label("MSC_Set_WeaponModel".Translate());
            var w = Settings.core.weaponCosts;
            float Slider(string label, float value, float min, float max)
            {
                value = Mathf.Clamp(value, min, max);
                l.Label(label + ": " + value.ToString("0.00"));
                return l.Slider(value, min, max);
            }
            w.massReference = Slider("MSC_Set_MassRef".Translate(), w.massReference, 0.1f, 30f);
            w.damageReference = Slider("MSC_Set_DamageRef".Translate(), w.damageReference, 1f, 100f);
            w.recoilReference = Slider("MSC_Set_RecoilRef".Translate(), w.recoilReference, 0.05f, 20f);
            w.sharpPenetrationReference = Slider("MSC_Set_SharpRef".Translate(), w.sharpPenetrationReference, 0.1f, 100f);
            w.bluntPenetrationReference = Slider("MSC_Set_BluntRef".Translate(), w.bluntPenetrationReference, 0.1f, 200f);
            w.meleeMassWeight = Slider("MSC_Set_MeleeMass".Translate(), w.meleeMassWeight, 0f, 2f);
            w.meleeDamageWeight = Slider("MSC_Set_MeleeDamage".Translate(), w.meleeDamageWeight, 0f, 2f);
            w.rangedMassWeight = Slider("MSC_Set_RangeMass".Translate(), w.rangedMassWeight, 0f, 2f);
            w.rangedRecoilWeight = Slider("MSC_Set_RangeRecoil".Translate(), w.rangedRecoilWeight, 0f, 2f);
            w.meleeHitDamageWeight = Slider("MSC_Set_MeleeHitDamage".Translate(), w.meleeHitDamageWeight, 0f, 2f);
            w.meleeHitPenetrationWeight = Slider("MSC_Set_MeleeHitAP".Translate(), w.meleeHitPenetrationWeight, 0f, 2f);
            w.rangedHitDamageWeight = Slider("MSC_Set_RangeHitDamage".Translate(), w.rangedHitDamageWeight, 0f, 2f);
            w.rangedHitPenetrationWeight = Slider("MSC_Set_RangeHitAP".Translate(), w.rangedHitPenetrationWeight, 0f, 2f);
            w.minimumFactor = Slider("MSC_Set_MinFactor".Translate(), w.minimumFactor, 0.05f, 10f);
            w.maximumFactor = Slider("MSC_Set_MaxFactor".Translate(), w.maximumFactor, w.minimumFactor, 20f);
            l.GapLine();
            l.Label("MSC_Set_Override".Translate());
            sourceDefName = Widgets.TextField(l.GetRect(28f), sourceDefName ?? "");
            string key = sourceDefName.Trim();
            var def = string.IsNullOrEmpty(key) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(key);
            if (def != null)
            {
                l.Label(def.LabelCap + " (" + key + ")");
                float old = w.sourceFactors.TryGetValue(key, out float saved) ? saved : 1f;
                float value = Slider("MSC_Set_SourceFactor".Translate(), old, 0.05f, 10f);
                if (!Mathf.Approximately(value, old)) w.sourceFactors[key] = value;
                if (l.ButtonText("MSC_Set_ResetSource".Translate())) w.sourceFactors.Remove(key);
            }
            else l.Label("MSC_Set_EnterDef".Translate());
            l.GapLine();
            if (Current.Game != null && !SafeUninstall.Prepared && l.ButtonText("MSC_Uninstall_Button".Translate()))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("MSC_Uninstall_Confirm".Translate(), SafeUninstall.Prepare, true));
            if (SafeUninstall.Prepared) l.Label((SafeUninstall.Failed ? "MSC_Uninstall_Failed" : "MSC_Uninstall_Done").Translate());
            l.End();
            Widgets.EndScrollView();
        }
    }
}
