using System;
using HarmonyLib;
using RimWorld;
using Verse;
using MSC.Melee;
using MSC.Range;

namespace MSC.Core
{
    // Compact permanent bits, never clear on skill loss. Skill changes,
    // spawn and explicit unlock queries update them without skill polling.
    internal static class PermanentStanceUnlocks
    {
        internal static int RangeBit(RangedStanceDef def) => def?.defName switch
        {
            "MSC_Range_Precision" => 1, "MSC_Range_Rapid" => 2,
            "MSC_Range_Skirmish" => 4, "MSC_Range_Steady" => 8,
            "MSC_Range_Master" => 16, _ => 0
        };
        internal static bool Valid(Pawn pawn) => CombatStamina.Eligible(pawn) &&
            pawn.thingIDNumber >= 0 && Current.Game != null;
        internal static bool MeleeUnlocked(Pawn pawn, MeleeStance stance)
        {
            if (!Valid(pawn) || stance == MeleeStance.None) return false;
            var component = MeleeGameComponent.Instance;
            var state = component?.GetState(pawn);
            if (state?.IsPermanentlyUnlocked(stance) == true) return true;
            if ((pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? -1) < MeleeLevel(stance)) return false;
            component?.GetState(pawn, true)?.GrantPermanentUnlock(stance);
            return true;
        }
        internal static bool RangeUnlocked(Pawn pawn, RangedStanceDef def)
        {
            int bit = RangeBit(def);
            if (!Valid(pawn) || bit == 0) return false;
            var component = MeleeGameComponent.Instance;
            var state = component?.GetState(pawn);
            if (state != null && (state.permanentRangeUnlockMask & bit) != 0) return true;
            if ((pawn.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? -1) < RangeLevel(def)) return false;
            state = component?.GetState(pawn, true);
            if (state != null) state.permanentRangeUnlockMask |= bit;
            return true;
        }
        private static float MeleeLevel(MeleeStance stance) => stance switch
        {
            MeleeStance.Guard or MeleeStance.Offense => MeleeMod.Settings?.GetValue("Unlock.GuardOffense") ?? 6f,
            MeleeStance.Skirmish or MeleeStance.Counter => MeleeMod.Settings?.GetValue("Unlock.SkirmishCounter") ?? 12f,
            MeleeStance.Master => MeleeMod.Settings?.GetValue("Unlock.Master") ?? 18f, _ => 21f
        };
        private static float RangeLevel(RangedStanceDef def)
            => CombatStandsRangedMod.CurrentSettings?.GetEffect(def, "unlock") ?? def.requiredShootingLevel;
        internal static void Capture(Pawn pawn, SkillDef skill, int level)
        {
            if (!Valid(pawn) || (skill != SkillDefOf.Melee && skill != SkillDefOf.Shooting)) return;
            var component = MeleeGameComponent.Instance;
            if (component == null) return;
            int mask = 0;
            if (skill == SkillDefOf.Melee)
            {
                for (int i = 1; i <= 5; i++) if (level >= MeleeLevel((MeleeStance)i)) mask |= 1 << i;
                if (mask != 0) component.GetState(pawn, true).permanentUnlockMask |= mask;
            }
            else
            {
                foreach (var def in DefDatabase<RangedStanceDef>.AllDefsListForReading)
                    if (level >= RangeLevel(def)) mask |= RangeBit(def);
                if (mask != 0) component.GetState(pawn, true).permanentRangeUnlockMask |= mask;
            }
        }
        internal static void CaptureCurrent(Pawn pawn)
        {
            if (!Valid(pawn)) return;
            Capture(pawn, SkillDefOf.Melee, pawn.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? -1);
            Capture(pawn, SkillDefOf.Shooting, pawn.skills?.GetSkill(SkillDefOf.Shooting)?.Level ?? -1);
        }
        public static void BeforeSkillChange(SkillRecord __instance, out int __state)
        {
            __state = __instance.def == SkillDefOf.Melee || __instance.def == SkillDefOf.Shooting ? __instance.Level : -1;
        }
        public static void AfterSkillChange(SkillRecord __instance, Pawn ___pawn, int __state)
        {
            if (__state < 0 || __instance.Level == __state) return;
            Capture(___pawn, __instance.def, Math.Max(__state, __instance.Level));
        }
        internal static void Install(Harmony harmony)
        {
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(SkillRecord)))
            {
                if (method.Name != "Learn" && method.Name != "set_Level") continue;
                try { harmony.Patch(method,
                    prefix: new HarmonyMethod(typeof(PermanentStanceUnlocks), nameof(BeforeSkillChange)),
                    postfix: new HarmonyMethod(typeof(PermanentStanceUnlocks), nameof(AfterSkillChange))); }
                catch (Exception e) { Log.Error("[MSC] Skill unlock event unavailable: " + method + " " + e.Message); }
            }
        }
    }
}
