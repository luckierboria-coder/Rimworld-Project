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
        private readonly NumericSettingEditor numeric = new();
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
                { if (page != i) numeric.CommitPending(); page = i; }
            Rect body = new Rect(rect.x, rect.y + 40f, rect.width, rect.height - 40f);
            if (page == 1) Settings.melee.DoWindowContents(body, numeric);
            else if (page == 2) Settings.range.DoSettingsWindowContents(body, numeric);
            else DrawStamina(body);
        }

        public override void WriteSettings()
        {
            numeric.CommitPending();
            base.WriteSettings();
        }

        private void DrawStamina(Rect rect)
        {
            var view = new Rect(0f, 0f, rect.width - 20f, 2100f);
            Widgets.BeginScrollView(rect, ref staminaScroll, view);
            var l = new Listing_Standard();
            l.Begin(view);
            void Row(string key, string label, float value, float min, float max, System.Action<float> set, bool integer = false)
            {
                l.Label(label);
                numeric.Row("core." + key, l.GetRect(28f), value, min, max, set, integer: integer);
            }
            var core = Settings.core;
            Row("maximum", "MSC_Set_Max".Translate(), CombatStamina.Maximum, 1f, 1000f, v => core.maximum = v);
            Row("activationMinimum", "MSC_Set_Activate".Translate(), CombatStamina.ActivationMinimum, 0f, CombatStamina.Maximum, v => core.activationMinimum = v);
            Row("recoveryPerSecond", "MSC_Set_Recover".Translate(), CombatStamina.Recovery, 0f, 100f, v => core.recoveryPerSecond = v);
            Row("combatRecoveryFactor", "MSC_Set_CombatRecover".Translate(), CombatStamina.CombatRecoveryFactor, 0f, 1f, v => core.combatRecoveryFactor = v);
            Row("stanceCombatRecoveryFactor", "MSC_Set_StanceRecover".Translate(), CombatStamina.StanceCombatRecoveryFactor, 0f, CombatStamina.CombatRecoveryFactor, v => core.stanceCombatRecoveryFactor = v);
            Row("recoveryCombatMemoryTicks", "MSC_Set_RecoveryMemory".Translate(), CombatStamina.RecoveryCombatMemoryTicks, 1f, 36000f, v => core.recoveryCombatMemoryTicks = Mathf.RoundToInt(v), true);
            Row("minimumParryEfficiency", "MSC_Set_MinParry".Translate(), CombatStamina.MinimumParryEfficiency, 0.01f, 1f, v => core.minimumParryEfficiency = v);
            Row("attackMinimum", "MSC_Set_N".Translate(), CombatStamina.AttackMinimum, 0.01f, CombatStamina.Maximum - 0.01f, v => core.attackMinimum = v);
            Row("slowThreshold", "MSC_Set_M".Translate(), CombatStamina.SlowThreshold, CombatStamina.AttackMinimum + 0.01f, CombatStamina.Maximum, v => core.slowThreshold = v);
            Row("lowMovementFactor", "MSC_Set_LowMove".Translate(), CombatStamina.LowMovementFactor, 0.05f, 1f, v => core.lowMovementFactor = v);
            l.GapLine();
            l.Label("MSC_Set_WeaponModel".Translate());
            var w = Settings.core.weaponCosts;
            Row("massReference", "MSC_Set_MassRef".Translate(), w.massReference, 0.1f, 30f, v => w.massReference = v);
            Row("damageReference", "MSC_Set_DamageRef".Translate(), w.damageReference, 1f, 100f, v => w.damageReference = v);
            Row("recoilReference", "MSC_Set_RecoilRef".Translate(), w.recoilReference, 0.05f, 20f, v => w.recoilReference = v);
            Row("sharpPenetrationReference", "MSC_Set_SharpRef".Translate(), w.sharpPenetrationReference, 0.1f, 100f, v => w.sharpPenetrationReference = v);
            Row("bluntPenetrationReference", "MSC_Set_BluntRef".Translate(), w.bluntPenetrationReference, 0.1f, 200f, v => w.bluntPenetrationReference = v);
            Row("meleeMassWeight", "MSC_Set_MeleeMass".Translate(), w.meleeMassWeight, 0f, 2f, v => w.meleeMassWeight = v);
            Row("meleeDamageWeight", "MSC_Set_MeleeDamage".Translate(), w.meleeDamageWeight, 0f, 2f, v => w.meleeDamageWeight = v);
            Row("rangedMassWeight", "MSC_Set_RangeMass".Translate(), w.rangedMassWeight, 0f, 2f, v => w.rangedMassWeight = v);
            Row("rangedRecoilWeight", "MSC_Set_RangeRecoil".Translate(), w.rangedRecoilWeight, 0f, 2f, v => w.rangedRecoilWeight = v);
            Row("meleeHitDamageWeight", "MSC_Set_MeleeHitDamage".Translate(), w.meleeHitDamageWeight, 0f, 2f, v => w.meleeHitDamageWeight = v);
            Row("meleeHitPenetrationWeight", "MSC_Set_MeleeHitAP".Translate(), w.meleeHitPenetrationWeight, 0f, 2f, v => w.meleeHitPenetrationWeight = v);
            Row("rangedHitDamageWeight", "MSC_Set_RangeHitDamage".Translate(), w.rangedHitDamageWeight, 0f, 2f, v => w.rangedHitDamageWeight = v);
            Row("rangedHitPenetrationWeight", "MSC_Set_RangeHitAP".Translate(), w.rangedHitPenetrationWeight, 0f, 2f, v => w.rangedHitPenetrationWeight = v);
            Row("minimumFactor", "MSC_Set_MinFactor".Translate(), w.minimumFactor, 0.05f, 10f, v => w.minimumFactor = v);
            Row("maximumFactor", "MSC_Set_MaxFactor".Translate(), w.maximumFactor, w.minimumFactor, 20f, v => w.maximumFactor = v);
            l.GapLine();
            l.Label("MSC_Set_Override".Translate());
            string nextDefName = Widgets.TextField(l.GetRect(28f), sourceDefName ?? "");
            if (nextDefName != sourceDefName) { numeric.CommitPending(); sourceDefName = nextDefName; }
            string key = sourceDefName.Trim();
            var def = string.IsNullOrEmpty(key) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(key);
            if (def != null)
            {
                l.Label(def.LabelCap + " (" + key + ")");
                float old = w.sourceFactors.TryGetValue(key, out float saved) ? saved : 1f;
                Row("source." + key, "MSC_Set_SourceFactor".Translate(), old, 0.05f, 10f, v => w.sourceFactors[key] = v);
                if (l.ButtonText("MSC_Set_ResetSource".Translate())) { numeric.CommitPending(); w.sourceFactors.Remove(key); }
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
