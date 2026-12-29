using System;

namespace MSC.Core
{
    // Runtime-independent policy shared by the mod and the CI regression runner.
    internal static class StaminaMath
    {
        internal const float ThresholdGap = 0.01f;
        internal static float FiniteOr(float value, float fallback) => float.IsFinite(value) ? value : fallback;
        internal static float AttackThreshold(float configured, float maximum)
            => Math.Clamp(configured, ThresholdGap, maximum - ThresholdGap);
        internal static float SlowThreshold(float configured, float attack, float maximum)
            => Math.Clamp(configured, attack + ThresholdGap, maximum);
        internal static bool CanAttack(float remaining, float threshold) => remaining >= threshold;
        internal static float RiposteChance(float nativeChance, float offset, float fit, bool eligible)
            => eligible ? Math.Clamp(nativeChance + offset * Math.Max(0f, fit), 0f, 1f) : 0f;
        internal static bool CanRiposteAfterDefense(float remaining, float defenseCost, float threshold)
            => CanAttack(remaining - Math.Max(0f, defenseCost), threshold);
        internal static float ReserveThreshold(float maximum, float n, float fraction)
            => Math.Clamp(maximum * Math.Clamp(fraction, 0f, 1f), n, maximum - ThresholdGap);
        internal static float ResumeThreshold(float maximum, float reserve, float gapFraction, float activation)
            => Math.Min(maximum, Math.Max(reserve + maximum * Math.Clamp(gapFraction, 0.01f, 1f), activation));
        internal static bool ShouldConserve(bool active, float remaining, float reserve, float resume)
            => active ? remaining <= reserve : remaining < resume;
        internal static float MovementFactor(float remaining, float threshold, float factor)
            => remaining < threshold ? factor : 1f;
        internal static bool CanActivate(float remaining, float threshold)
            => remaining > 0f && remaining >= threshold;
        internal static float Recover(float remaining, int elapsed, float perSecond, float maximum)
            => Math.Clamp(remaining + Math.Max(0, elapsed) * (perSecond / 60f), 0f, maximum);
        internal static float ParryEfficiency(float remaining, float threshold, float minimum)
        {
            float floor = Math.Clamp(minimum, 0.01f, 1f);
            float fraction = Math.Clamp(remaining / Math.Max(ThresholdGap, threshold), 0f, 1f);
            return floor + (1f - floor) * fraction;
        }
        internal static float CombatRecoveryFactor(float combatFactor, float stanceFactor, bool activeStance)
            => activeStance ? Math.Clamp(stanceFactor, 0f, Math.Clamp(combatFactor, 0f, 1f))
                : Math.Clamp(combatFactor, 0f, 1f);
        internal static float RecoverSegmented(float remaining, int lastTick, int now, int combatUntil,
            float perSecond, float combatFactor, float stanceFactor, bool activeStance, float maximum)
        {
            int elapsed = Math.Max(0, now - lastTick);
            int combatTicks = Math.Clamp(combatUntil - lastTick, 0, elapsed);
            float weightedTicks = elapsed - combatTicks +
                combatTicks * CombatRecoveryFactor(combatFactor, stanceFactor, activeStance);
            return Math.Clamp(remaining + weightedTicks * (perSecond / 60f), 0f, maximum);
        }
        internal static float Adjust(float remaining, float delta, float maximum)
            => Math.Clamp(remaining + delta, 0f, maximum);
        internal static float StanceMultiplier(float melee, float ranged) => Math.Max(melee, ranged);
        internal static float WeightedTerm(float value, float reference, float weight)
        {
            if (!float.IsFinite(value) || value < 0f) return 0f;
            return Math.Clamp(weight, 0f, 2f) * (MathF.Sqrt(value / Math.Max(0.01f, reference)) - 1f);
        }
    }
}
