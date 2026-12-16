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
        private Vector2 staminaScroll;
        private string sourceDefName = "";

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

        private void DrawStamina(Rect rect)
        {
            var view = new Rect(0f, 0f, rect.width - 20f, 1500f);
            Widgets.BeginScrollView(rect, ref staminaScroll, view);
            var l = new Listing_Standard();
            l.Begin(view);
            l.Label("Combat stamina maximum / 战斗耐力上限: " + CombatStamina.Maximum.ToString("0.0"));
            Settings.core.maximum = l.Slider(CombatStamina.Maximum, 1f, 1000f);
            l.Label("Minimum stamina to activate / 启动最低耐力: " + CombatStamina.ActivationMinimum.ToString("0.0"));
            Settings.core.activationMinimum = l.Slider(CombatStamina.ActivationMinimum, 0f, CombatStamina.Maximum);
            l.Label("Recovery per 60 simulation ticks / 每60游戏Tick恢复: " + CombatStamina.Recovery.ToString("0.00"));
            Settings.core.recoveryPerSecond = l.Slider(CombatStamina.Recovery, 0f, 100f);
            l.Label("N — attack lock / 禁止攻击阈值: " + CombatStamina.AttackMinimum.ToString("0.00"));
            Settings.core.attackMinimum = l.Slider(CombatStamina.AttackMinimum, 0.01f, CombatStamina.Maximum - 0.01f);
            l.Label("M — movement penalty / 减速阈值: " + CombatStamina.SlowThreshold.ToString("0.00"));
            Settings.core.slowThreshold = l.Slider(CombatStamina.SlowThreshold, CombatStamina.AttackMinimum + 0.01f, CombatStamina.Maximum);
            l.Label("Low stamina movement factor / 低耐力移速倍率: " + CombatStamina.LowMovementFactor.ToString("0.00"));
            Settings.core.lowMovementFactor = l.Slider(CombatStamina.LowMovementFactor, 0.05f, 1f);
            l.GapLine();
            l.Label("Weapon stamina model / 武器耐力模型");
            var w = Settings.core.weaponCosts;
            float Slider(string label, float value, float min, float max)
            {
                value = Mathf.Clamp(value, min, max);
                l.Label(label + ": " + value.ToString("0.00"));
                return l.Slider(value, min, max);
            }
            w.massReference = Slider("Mass reference (kg) / 质量参考", w.massReference, 0.1f, 30f);
            w.damageReference = Slider("Damage reference / 伤害参考", w.damageReference, 1f, 100f);
            w.recoilReference = Slider("CE recoil reference / 后坐力参考", w.recoilReference, 0.05f, 20f);
            w.sharpPenetrationReference = Slider("Sharp penetration reference / 锐器穿甲参考", w.sharpPenetrationReference, 0.1f, 100f);
            w.bluntPenetrationReference = Slider("Blunt penetration reference / 钝器穿甲参考", w.bluntPenetrationReference, 0.1f, 200f);
            w.meleeMassWeight = Slider("Melee attack mass weight / 近战攻击质量权重", w.meleeMassWeight, 0f, 2f);
            w.meleeDamageWeight = Slider("Melee attack damage weight / 近战攻击伤害权重", w.meleeDamageWeight, 0f, 2f);
            w.rangedMassWeight = Slider("Ranged attack mass weight / 远程攻击质量权重", w.rangedMassWeight, 0f, 2f);
            w.rangedRecoilWeight = Slider("Ranged attack recoil weight / 远程攻击后坐力权重", w.rangedRecoilWeight, 0f, 2f);
            w.meleeHitDamageWeight = Slider("Melee hit damage weight / 近战受击伤害权重", w.meleeHitDamageWeight, 0f, 2f);
            w.meleeHitPenetrationWeight = Slider("Melee hit penetration weight / 近战受击穿甲权重", w.meleeHitPenetrationWeight, 0f, 2f);
            w.rangedHitDamageWeight = Slider("Ranged hit damage weight / 远程受击伤害权重", w.rangedHitDamageWeight, 0f, 2f);
            w.rangedHitPenetrationWeight = Slider("Ranged hit penetration weight / 远程受击穿甲权重", w.rangedHitPenetrationWeight, 0f, 2f);
            w.minimumFactor = Slider("Minimum weapon factor / 武器系数下限", w.minimumFactor, 0.05f, 10f);
            w.maximumFactor = Slider("Maximum weapon factor / 武器系数上限", w.maximumFactor, w.minimumFactor, 20f);
            l.GapLine();
            l.Label("Optional source override / 武器或弹丸 DefName 独立倍率");
            sourceDefName = Widgets.TextField(l.GetRect(28f), sourceDefName ?? "");
            string key = sourceDefName.Trim();
            var def = string.IsNullOrEmpty(key) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(key);
            if (def != null)
            {
                l.Label(def.LabelCap + " (" + key + ")");
                float old = w.sourceFactors.TryGetValue(key, out float saved) ? saved : 1f;
                float value = Slider("Source multiplier / 来源倍率", old, 0.05f, 10f);
                if (!Mathf.Approximately(value, old)) w.sourceFactors[key] = value;
                if (l.ButtonText("Reset this source / 重置此来源")) w.sourceFactors.Remove(key);
            }
            else l.Label("Enter exact loaded ThingDef name / 输入已加载的准确 DefName");
            l.End();
            Widgets.EndScrollView();
        }
    }
}
