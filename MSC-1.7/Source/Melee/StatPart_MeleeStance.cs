using UnityEngine;
using RimWorld;
using Verse;

namespace MSC.Melee
{
    public sealed class StatPart_MeleeStance : StatPart
    {
        public string statName;

        public override void TransformValue(StatRequest req, ref float val)
        {
            Pawn pawn = req.Thing as Pawn;
            if (pawn == null || !pawn.RaceProps.Humanlike)
                return;

            if (statName == "MoveSpeed") val *= global::MSC.Range.RangedStanceEffects.MovementFactor(pawn);
            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            // Mastery effects are independent of active stance, as specified.
            MeleeStance stance = state?.stance ?? MeleeStance.None;
            if (stance == MeleeStance.None && (state == null ||
                (statName != "MeleeHitChance" && statName != "MeleeParryChance" &&
                 statName != "MeleeWeapon_CooldownMultiplier"))) return;
            float fit = MeleeWeaponMastery.GetWeaponFitCoefficient(pawn, stance);
            float offset;
            float factor;

            switch (statName)
            {
                case "MeleeParryChance":
                    offset = ParryOffset(stance);
                    if (offset != 0f) val += offset * fit;
                    if (MeleeWeaponClassifier.IsParryCapable(pawn))
                    {
                        int parryLevel = MeleeWeaponMastery.GetCurrentLevel(pawn);
                        val += Mathf.Max(0, parryLevel - 1) * Setting("Mastery.Effect.ParryPerLevel", 0.01f);
                    }
                    break;

                case "MeleeDodgeChance":
                    offset = DodgeOffset(stance);
                    if (offset != 0f) val += offset * fit;
                    break;

                case "MeleeHitChance":
                    if (stance == MeleeStance.Master)
                        val += Setting("Stance.Master.HitChanceOffset", 0.10f) * fit;
                    int hitLevel = MeleeWeaponMastery.GetCurrentLevel(pawn);
                    val += Mathf.Max(0, hitLevel - 1) * Setting("Mastery.Effect.HitChancePerLevel", 0.02f);
                    break;

                case "MeleeCritChance":
                    if (stance == MeleeStance.Master)
                        val += Setting("Stance.Master.CritChanceOffset", 0.10f) * fit;
                    break;

                case "MeleeDamageFactor":
                    factor = DamageFactor(stance);
                    if (factor != 1f) val *= 1f + (factor - 1f) * fit;
                    break;

                case "MeleeWeapon_CooldownMultiplier":
                    factor = CooldownFactor(stance);
                    if (factor != 1f) val *= 1f + (factor - 1f) * fit;
                    int cooldownLevel = MeleeWeaponMastery.GetCurrentLevel(pawn);
                    float reduction = Mathf.Max(0, cooldownLevel - 1) *
                        Setting("Mastery.Effect.CooldownReductionPerLevel", 0.01f);
                    val *= Mathf.Max(0.1f, 1f - reduction);
                    break;

                case "MoveSpeed":
                    factor = pawn.equipment?.Primary?.def?.IsRangedWeapon == true ? 1f : MoveSpeedFactor(stance);
                    if (factor != 1f) val *= 1f + (factor - 1f) * fit;
                    break;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            Pawn pawn = req.Thing as Pawn;
            if (pawn == null || !pawn.RaceProps.Humanlike)
                return null;

            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            if (state == null)
                return null;

            int level = MeleeWeaponMastery.GetCurrentLevel(pawn);
            if (state.stance == MeleeStance.None && level <= 1)
                return null;

            return "MSC: Melee — " +
                (state.stance == MeleeStance.None ? "Weapon Mastery" : state.stance.ToString()) +
                " / " + MeleeWeaponMastery.GetCurrentCategory(pawn) + " Lv." + level;
        }

        private static float ParryOffset(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return Setting("Stance.Guard.ParryOffset", 0.15f);
                case MeleeStance.Offense: return Setting("Stance.Offense.ParryOffset", -0.15f);
                case MeleeStance.Skirmish: return Setting("Stance.Skirmish.ParryOffset", -0.10f);
                case MeleeStance.Counter: return Setting("Stance.Counter.ParryOffset", 0.15f);
                case MeleeStance.Master: return Setting("Stance.Master.ParryOffset", 0.10f);
                default: return 0f;
            }
        }

        private static float DodgeOffset(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return Setting("Stance.Guard.DodgeOffset", 0.10f);
                case MeleeStance.Offense: return Setting("Stance.Offense.DodgeOffset", -0.10f);
                case MeleeStance.Skirmish: return Setting("Stance.Skirmish.DodgeOffset", 0.15f);
                case MeleeStance.Counter: return Setting("Stance.Counter.DodgeOffset", -0.10f);
                default: return 0f;
            }
        }

        private static float DamageFactor(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return Setting("Stance.Guard.DamageFactor", 0.90f);
                case MeleeStance.Offense: return Setting("Stance.Offense.DamageFactor", 1.10f);
                case MeleeStance.Skirmish: return Setting("Stance.Skirmish.DamageFactor", 0.90f);
                default: return 1f;
            }
        }

        private static float CooldownFactor(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return Setting("Stance.Guard.CooldownMultiplier", 1.10f);
                case MeleeStance.Offense: return Setting("Stance.Offense.CooldownMultiplier", 0.90f);
                case MeleeStance.Skirmish: return Setting("Stance.Skirmish.CooldownMultiplier", 0.90f);
                case MeleeStance.Counter: return Setting("Stance.Counter.CooldownMultiplier", 1.10f);
                default: return 1f;
            }
        }

        private static float MoveSpeedFactor(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Skirmish: return Setting("Stance.Skirmish.MoveSpeedFactor", 1.10f);
                case MeleeStance.Counter: return Setting("Stance.Counter.MoveSpeedFactor", 0.90f);
                default: return 1f;
            }
        }

        private static float Setting(string key, float fallback)
        {
            return MeleeMod.Settings == null ? fallback : MeleeMod.Settings.GetValue(key);
        }
    }
}
