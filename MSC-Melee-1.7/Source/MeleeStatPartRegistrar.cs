using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MSC.Melee
{
    internal static class MeleeStatPartRegistrar
    {
        private static bool scheduled;

        private static readonly string[] targetStats =
        {
            "MeleeHitChance",
            "MeleeCritChance",
            "MeleeDodgeChance",
            "MeleeParryChance",
            "MeleeDamageFactor",
            "MeleeWeapon_CooldownMultiplier",
            "MoveSpeed"
        };

        public static void Schedule()
        {
            if (scheduled)
                return;

            scheduled = true;
            LongEventHandler.ExecuteWhenFinished(RegisterStatParts);
        }

        private static void RegisterStatParts()
        {
            foreach (string statName in targetStats)
            {
                StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(statName);
                if (stat == null)
                {
                    Log.Warning("[MSC: Melee] StatDef not found; stance modifiers will not affect " + statName + ".");
                    continue;
                }

                if (stat.parts == null)
                    stat.parts = new List<StatPart>();

                bool alreadyRegistered = false;
                for (int i = 0; i < stat.parts.Count; i++)
                {
                    if (stat.parts[i] is StatPart_MeleeStance existing && existing.statName == statName)
                    {
                        alreadyRegistered = true;
                        break;
                    }
                }

                if (!alreadyRegistered)
                    stat.parts.Add(new StatPart_MeleeStance { statName = statName });
            }

            Log.Message("[MSC: Melee] Stance StatParts registered.");
        }
    }
}
