using System.Collections.Generic;

namespace MSC.Melee
{
    public static class MeleeSettingsCatalog
    {
        private static readonly List<NumericSettingDefinition> entries = new List<NumericSettingDefinition>();
        private static readonly Dictionary<string, NumericSettingDefinition> byKey = new Dictionary<string, NumericSettingDefinition>();
        private static bool registered;

        public static IReadOnlyList<NumericSettingDefinition> All
        {
            get
            {
                EnsureRegistered();
                return entries;
            }
        }

        public static void EnsureRegistered()
        {
            if (registered)
                return;

            registered = true;

            Add("Unlocks", "Unlock.GuardOffense", "Guard / Offense unlock: Melee level", 6f, 1f, 20f, 1f);
            Add("Unlocks", "Unlock.SkirmishCounter", "Skirmish / Counter unlock: Melee level", 12f, 1f, 20f, 1f);
            Add("Unlocks", "Unlock.Master", "Master unlock: Melee level", 18f, 1f, 20f, 1f);

            Add("Combat stamina", "Fatigue.DodgeBase", "Stamina cost per successful dodge", 1f, 0.1f, 100f, 0.1f);
            Add("Combat stamina", "Fatigue.BlockBase", "Stamina cost per successful shield block", 0.35f, 0.1f, 100f, 0.1f);
            Add("Combat stamina", "Fatigue.RiposteBase", "Base stamina cost per executed riposte", 2f, 0.1f, 100f, 0.1f);
            Add("Combat stamina", "Fatigue.MeleeAttackBase", "Stamina cost per initiated melee attack", 2f, 0.1f, 100f, 0.1f);
            Add("Combat stamina", "Fatigue.ReceivedMeleeHitBase", "Stamina cost per received melee hit", 1.5f, 0.1f, 100f, 0.1f);
            Add("Combat stamina", "Fatigue.Multiplier.Guard", "Guard stamina cost multiplier", 1.25f, 1.05f, 10f, 0.05f);
            Add("Combat stamina", "Fatigue.Multiplier.Skirmish", "Skirmish stamina cost multiplier", 1.5f, 1.05f, 10f, 0.05f);
            Add("Combat stamina", "Fatigue.Multiplier.Master", "Master stamina cost multiplier", 1.25f, 1.05f, 10f, 0.05f);
            Add("Combat stamina", "Fatigue.Master.DownedRecoveryPercent", "Master recovery on a melee down event (% of maximum)", 10f, 0f, 100f, 1f);
            Add("Combat stamina", "Fatigue.Master.KillRecoveryPercent", "Master recovery on a melee kill event (% of maximum)", 10f, 0f, 100f, 1f);

            Add("Stance: Guard / Offense", "Stance.Guard.ParryOffset", "Guard: melee parry offset (Offense mirrored)", 0.15f, 0f, 3f, 0.01f);
            Add("Stance: Guard / Offense", "Stance.Guard.DodgeOffset", "Guard: melee dodge offset (Offense mirrored)", 0.10f, 0f, 3f, 0.01f);
            Add("Stance: Guard / Offense", "Stance.Guard.CooldownMultiplier", "Guard: melee cooldown multiplier (Offense mirrored)", 1.10f, 1f, 1.9f, 0.01f);
            Add("Stance: Guard / Offense", "Stance.Guard.DamageFactor", "Guard: melee damage factor (Offense mirrored)", 0.90f, 0.1f, 1f, 0.01f);

            Add("Stance: Skirmish / Counter", "Stance.Skirmish.DodgeOffset", "Skirmish: melee dodge offset (Counter mirrored)", 0.15f, 0f, 3f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.MoveSpeedFactor", "Skirmish: movement speed factor (Counter mirrored)", 1.10f, 1f, 1.9f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.CooldownMultiplier", "Skirmish: melee cooldown multiplier", 0.90f, 0.1f, 1f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Counter.CooldownMultiplier", "Counter: active melee attack cooldown multiplier", 1.25f, 1f, 3f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.ParryOffset", "Skirmish: melee parry offset (Counter mirrored)", -0.10f, -3f, 0f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.RiposteChanceOffset", "Skirmish: riposte chance offset (Counter mirrored)", -0.10f, -1f, 0f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.HeavyWeaponFactor", "Skirmish: heavy weapon fit factor", 0.80f, 0f, 5f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.HeavyArmorFactor", "Skirmish: heavy armor fit factor", 0.80f, 0f, 5f, 0.01f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.HeavyWeaponMassThreshold", "Skirmish: heavy weapon mass threshold", 3f, 0f, 100f, 0.1f);
            Add("Stance: Skirmish / Counter", "Stance.Skirmish.HeavyArmorMassThreshold", "Skirmish: heavy armor total apparel mass threshold", 10f, 0f, 200f, 0.5f);

            Add("Stance: Master", "Stance.Master.HitChanceOffset", "Master: melee hit chance offset", 0.10f, -3f, 3f, 0.01f);
            Add("Stance: Master", "Stance.Master.CritChanceOffset", "Master: melee critical chance offset", 0.10f, -3f, 3f, 0.01f);
            Add("Stance: Master", "Stance.Master.ParryOffset", "Master: melee parry chance offset", 0.10f, -3f, 3f, 0.01f);

            Add("NPC AI", "AI.ReserveFraction", "NPC stamina reserve fraction", 0.35f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.ResumeGapFraction", "NPC stance resume hysteresis fraction", 0.15f, 0.01f, 1f, 0.01f);
            Add("NPC AI", "AI.SnapshotStep", "Dynamic evaluation change step", 0.025f, 0.001f, 0.25f, 0.001f);
            Add("NPC AI", "AI.ArmorProtectionReference", "CE armor protection reference", 10f, 0.01f, 100f, 0.1f);
            Add("NPC AI", "AI.PressureReference", "Melee pressure reference", 3f, 0.01f, 20f, 0.1f);
            Add("NPC AI", "AI.GroupThreatReference", "Melee group threat reference", 3f, 0.01f, 20f, 0.1f);
            Add("NPC AI", "AI.GuardSkillFactor", "Guard skill influence", 0.35f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.SkirmishThreatMix", "Skirmish pressure vs group threat mix", 0.65f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.CounterWeaponMix", "Counter melee vs heavy threat mix", 0.6f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.CounterSkillFactor", "Counter skill influence", 0.7f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.MasterThreatFactor", "Master pressure sensitivity", 0.5f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.WeaponFitReference", "Weapon fit normalization", 2f, 0.01f, 10f, 0.01f);
            Add("NPC AI: Range", "AI.Range.UnknownDistanceFraction", "Unknown target distance fraction", 0.5f, 0f, 1f, 0.01f);
            Add("NPC AI: Range", "AI.Range.MobilityWeaponMix", "Mobility weapon vs armor mass mix", 0.5f, 0f, 1f, 0.01f);
            Add("NPC AI: Range", "AI.Range.MasterThreatFactor", "Ranged master threat sensitivity", 0.5f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.EvaluationIntervalTicks", "NPC AI minimum evaluation interval (ticks)", 30f, 1f, 600f, 1f);
            Add("NPC AI", "AI.CombatRadius", "NPC AI local combat assessment radius", 8f, 2f, 30f, 1f);
            Add("NPC AI", "AI.CombatMemoryTicks", "NPC AI combat memory after last engagement (ticks)", 180f, 0f, 1200f, 15f);
            Add("NPC AI", "AI.MaximumNearbyPawns", "NPC AI maximum nearby Pawns to inspect per evaluation", 24f, 4f, 100f, 1f);
            Add("NPC AI", "AI.SwitchAdvantageThreshold", "NPC AI stance switch advantage threshold", 0.15f, 0f, 1f, 0.01f);
            Add("NPC AI", "AI.Weight.LocalNumbers", "AI weight: local ally/enemy numbers", 1f, 0f, 10f, 0.05f);
            Add("NPC AI", "AI.Weight.WeaponMatch", "AI weight: weapon matchup", 1f, 0f, 10f, 0.05f);
            Add("NPC AI", "AI.Weight.Armor", "AI weight: armor matchup", 1f, 0f, 10f, 0.05f);
            Add("NPC AI", "AI.Weight.Health", "AI weight: own health", 1f, 0f, 10f, 0.05f);
            Add("NPC AI", "AI.Weight.Fatigue", "AI weight: current stamina deficit", 1f, 0f, 10f, 0.05f);
            Add("NPC AI", "AI.Weight.MeleeSkill", "AI weight: Melee skill", 1f, 0f, 10f, 0.05f);
            Add("NPC AI", "AI.Weight.WeaponFit", "AI weight: weapon/stance fit", 1f, 0f, 10f, 0.05f);

            Add("NPC AI: Range", "AI.Range.CloseThreatDistance", "Range AI: nearby melee threat distance", 5f, 1f, 30f, 0.5f);
            Add("NPC AI: Range", "AI.Range.DistanceReference", "Range AI: long-distance reference", 20f, 1f, 100f, 1f);
            Add("NPC AI: Range", "AI.Range.WeaponMassReference", "Range AI: weapon mass reference", 3f, 0.1f, 50f, 0.1f);
            Add("NPC AI: Range", "AI.Range.PressureReference", "Range AI: pressure normalization", 3f, 1f, 20f, 0.1f);
            Add("NPC AI: Range", "AI.Range.CloseThreatCount", "Range AI: close threat normalization", 2f, 1f, 20f, 0.1f);
            Add("NPC AI: Range", "AI.Range.Weight.ShootingSkill", "Range AI: Shooting skill weight", 1f, 0f, 10f, 0.05f);
            Add("NPC AI: Range", "AI.Range.Weight.Distance", "Range AI: target distance weight", 1f, 0f, 10f, 0.05f);
            Add("NPC AI: Range", "AI.Range.Weight.Mobility", "Range AI: mobility weight", 1f, 0f, 10f, 0.05f);



            string[] categories =
            {
                "OneHandedSword", "TwoHandedSword", "OneHandedAxe", "TwoHandedAxe",
                "OneHandedBlunt", "TwoHandedBlunt", "Spear", "Polearm", "Dagger",
                "Other", "Unarmed"
            };
            string[] stances = { "Guard", "Offense", "Skirmish", "Counter", "Master" };
            for (int i = 0; i < categories.Length; i++)
            {
                for (int j = 0; j < stances.Length; j++)
                {
                    string key = "WeaponFit." + categories[i] + "." + stances[j];
                    Add("Weapon Fit", key, categories[i] + " / " + stances[j] + " fit coefficient", 1f, 0f, 5f, 0.01f);
                }
            }
        }

        public static NumericSettingDefinition Get(string key)
        {
            EnsureRegistered();
            return byKey.TryGetValue(key, out NumericSettingDefinition setting) ? setting : null;
        }

        private static void Add(string group, string key, string label, float defaultValue, float minValue, float maxValue, float step)
        {
            if (byKey.ContainsKey(key))
                return;

            NumericSettingDefinition setting = new NumericSettingDefinition(group, key, label, defaultValue, minValue, maxValue, step);
            byKey.Add(key, setting);
            entries.Add(setting);
        }
    }
}
