using System;

namespace MedievalStealth
{
    [Flags]
    internal enum SettingsWarning
    {
        None = 0, FogRequired = 1, ConcealmentRequired = 2, SneakRequired = 4,
        CombatRequired = 8, NoMapScope = 16, SampleGap = 32, ZeroDetection = 64,
        CrowFood = 128, CrowConsumption = 256
    }

    // Advice only. The caller does not change flags, defaults, leases or saves.
    internal static class SettingsWarningPolicy
    {
        internal static SettingsWarning Evaluate(bool enabled, bool fog, bool concealment,
            bool presentationExtras, bool sneak, bool npcSneak, bool combat, bool combatExtras,
            bool anyMapScope, int updateInterval, int contactMaxGap, float detectionRate,
            bool crow, bool crowHasFood, float crowConsumption)
        {
            if (!enabled) return SettingsWarning.None;
            var result = SettingsWarning.None;
            if ((concealment || presentationExtras) && !fog) result |= SettingsWarning.FogRequired;
            if (presentationExtras && !concealment) result |= SettingsWarning.ConcealmentRequired;
            if (npcSneak && !sneak) result |= SettingsWarning.SneakRequired;
            if (combatExtras && !combat) result |= SettingsWarning.CombatRequired;
            if (!anyMapScope) result |= SettingsWarning.NoMapScope;
            // At equality there is no room for rotation or scheduling delay.
            if (updateInterval >= contactMaxGap) result |= SettingsWarning.SampleGap;
            if (detectionRate <= 0f) result |= SettingsWarning.ZeroDetection;
            if (crow && !crowHasFood) result |= SettingsWarning.CrowFood;
            if (crow && crowConsumption <= 0f) result |= SettingsWarning.CrowConsumption;
            return result;
        }
    }
}
