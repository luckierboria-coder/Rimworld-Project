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

            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            if (state == null || state.stance == MeleeStance.None)
                return;

            float fit = 1f; // Weapon-category fit is connected when the 11-category classifier lands.
            float offset;
            float factor;

            switch (statName)
            {
                case "MeleeParryChance":
                    offset = ParryOffset(state.stance);
                    if (offset != 0f) val += offset * fit;
                    break;

                case "MeleeDodgeChance":
                    offset = DodgeOffset(state.stance);
                    if (offset != 0f) val += offset * fit;
                    break;

                case "MeleeHitChance":
                    if (state.stance == MeleeStance.Master)
                        val += Setting("Stance.Master.HitChanceOffset", 0.10f) * fit;
                    break;

                case "MeleeCritChance":
                    if (state.stance == MeleeStance.Master)
                        val += Setting("Stance.Master.CritChanceOffset", 0.10f) * fit;
                    break;

                case "MeleeDamageFactor":
                    factor = DamageFactor(state.stance);
                    if (factor != 1f) val *= 1f + (factor - 1f) * fit;
                    break;

                case "MeleeWeapon_CooldownMultiplier":
                    factor = CooldownFactor(state.stance);
                    if (factor != 1f) val *= 1f + (factor - 1f) * fit;
                    break;

                case "MoveSpeed":
                    factor = MoveSpeedFactor(state.stance);
                    if (factor != 1f) val *= factor;
                    break;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            Pawn pawn = req.Thing as Pawn;
            if (pawn == null || !pawn.RaceProps.Humanlike)
                return null;

            PawnMeleeState state = MeleeGameComponent.Instance?.GetState(pawn);
            if (state == null || state.stance == MeleeStance.None)
                return null;

            float value = 0f;
            switch (statName)
            {
                case "MeleeParryChance": value = ParryOffset(state.stance); break;
                case "MeleeDodgeChance": value = DodgeOffset(state.stance); break;
                case "MeleeHitChance": if (state.stance == MeleeStance.Master) value = Setting("Stance.Master.HitChanceOffset", 0.10f); break;
                case "MeleeCritChance": if (state.stance == MeleeStance.Master) value = Setting("Stance.Master.CritChanceOffset", 0.10f); break;
                case "MeleeDamageFactor": value = DamageFactor(state.stance) - 1f; break;
                case "MeleeWeapon_CooldownMultiplier": value = CooldownFactor(state.stance) - 1f; break;
                case "MoveSpeed": value = MoveSpeedFactor(state.stance) - 1f; break;
            }

            if (value == 0f)
                return null;

            return "MSC: Melee (" + state.stance + ")";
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
