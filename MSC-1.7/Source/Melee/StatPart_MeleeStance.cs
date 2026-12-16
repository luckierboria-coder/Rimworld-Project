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

            if (statName == "MoveSpeed") val *= global::MSC.Core.CombatStamina.MovementFactor(pawn) *
                global::MSC.Range.RangedStanceEffects.MovementFactor(pawn);
            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            MeleeStance stance = state?.stance ?? MeleeStance.None;
            if (stance == MeleeStance.None) return;
            float fit = MeleeWeaponMastery.GetWeaponFitCoefficient(pawn, stance);
            float offset;
            float factor;

            switch (statName)
            {
                case "MeleeParryChance":
                    offset = ParryOffset(stance);
                    if (offset != 0f) val += offset * fit;
                    break;

                case "MeleeDodgeChance":
                    offset = DodgeOffset(stance);
                    if (offset != 0f) val += offset * fit;
                    break;

                case "MeleeHitChance":
                    if (stance == MeleeStance.Master)
                        val += Setting("Stance.Master.HitChanceOffset", 0.10f) * fit;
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
                    // Counter's slower active attack must not also slow native
                    // parry tracker recharge or the instantaneous CE riposte.
                    factor = stance == MeleeStance.Counter && MeleeHarmonyPatches.InDefenseScope(pawn)
                        ? 1f : CooldownFactor(stance);
                    if (factor != 1f) val *= 1f + (factor - 1f) * fit;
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
            string result = state == null || state.stance == MeleeStance.None ? null : "MSC: " + ("MSC_Melee_" + state.stance).Translate();
            if (statName == "MoveSpeed" && global::MSC.Core.CombatStamina.MovementFactor(pawn) < 1f)
                result = (result == null ? "" : result + "\n") + "MSC_UI_LowStamina".Translate();
            return result;
        }

        private static float ParryOffset(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return Setting("Stance.Guard.ParryOffset", 0.15f);
                case MeleeStance.Offense: return Setting("Stance.Offense.ParryOffset", -0.15f);
                case MeleeStance.Skirmish: return Setting("Stance.Skirmish.ParryOffset", -0.10f);
                case MeleeStance.Counter: return Setting("Stance.Counter.ParryOffset", 0.10f);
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
                case MeleeStance.Counter: return Setting("Stance.Counter.DodgeOffset", -0.15f);
                default: return 0f;
            }
        }

        private static float DamageFactor(MeleeStance stance)
        {
            switch (stance)
            {
                case MeleeStance.Guard: return Setting("Stance.Guard.DamageFactor", 0.90f);
                case MeleeStance.Offense: return Setting("Stance.Offense.DamageFactor", 1.10f);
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
                case MeleeStance.Counter: return Setting("Stance.Counter.CooldownMultiplier", 1.25f);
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
