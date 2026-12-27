using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ChildApparelFilter
{
    // 1) Apparel-level PawnCanWear (checked by JobGiver_OptimizeApparel.ApparelScoreRaw, Pawn_ApparelTracker.Wear,
    //    prisoner dressing, precept apparel, outfit stands, etc.)
    [HarmonyPatch(typeof(Apparel), "PawnCanWear", new Type[] { typeof(Pawn), typeof(bool) })]
    public static class Patch_Apparel_PawnCanWear
    {
        [HarmonyPostfix]
        public static void Postfix(Apparel __instance, Pawn pawn, ref bool __result)
        {
            try
            {
                if (__result && ChildApparelFilterUtility.IsDisallowed(pawn, __instance != null ? __instance.def : null))
                {
                    __result = false;
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] PawnCanWear postfix error: " + ex.Message, 918273601);
            }
        }
    }

    // 2) Hard gate at the tracker wear entry point (blocks manual equip, caravan gear, dev wear, forced wear, etc.)
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "Wear", new Type[] { typeof(Apparel), typeof(bool), typeof(bool) })]
    public static class Patch_ApparelTracker_Wear
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Pawn_ApparelTracker __instance, Apparel newApparel)
        {
            try
            {
                if (newApparel != null && ChildApparelFilterUtility.IsDisallowed(__instance != null ? __instance.pawn : null, newApparel.def))
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] Wear prefix error: " + ex.Message, 918273602);
            }
            return true;
        }
    }

    // 3) Make sure optimizer score for disallowed items is -Infinity regardless of other postfixes (like CWA's).
    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), "ApparelScoreRaw")]
    public static class Patch_OptimizeApparel_ScoreRaw
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        public static void Postfix(Pawn pawn, Apparel ap, ref float __result)
        {
            try
            {
                if (ap != null && ChildApparelFilterUtility.IsDisallowed(pawn, ap.def))
                {
                    __result = float.NegativeInfinity;
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] ApparelScoreRaw postfix error: " + ex.Message, 918273603);
            }
        }
    }

    // 4) Pawn apparel generation: filter candidate pairs so kids generate with allowed clothes where possible.
    [HarmonyPatch(typeof(PawnApparelGenerator), "CanUsePair")]
    public static class Patch_PawnApparelGenerator_CanUsePair
    {
        [HarmonyPostfix]
        public static void Postfix(ThingStuffPair pair, Pawn pawn, ref bool __result)
        {
            try
            {
                if (__result && pair.thing != null && ChildApparelFilterUtility.IsDisallowed(pawn, pair.thing))
                {
                    __result = false;
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] CanUsePair postfix error: " + ex.Message, 918273604);
            }
        }
    }

    // 5) Safety net after starting apparel generation / pawn refresh (spawn, re-generation, etc.).
    [HarmonyPatch(typeof(PawnApparelGenerator), "GenerateStartingApparelFor")]
    public static class Patch_PawnApparelGenerator_GenerateStartingApparelFor
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn pawn)
        {
            try
            {
                if (pawn != null && pawn.DevelopmentalStage.Child())
                {
                    ChildApparelFilterUtility.StripDisallowedFromTracker(pawn.apparel, pawn);
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] GenerateStartingApparelFor postfix error: " + ex.Message, 918273605);
            }
        }
    }

    // 6) Hide disallowed "wear" options from right-click menu for children so jobs don't silently fail.
    [HarmonyPatch(typeof(FloatMenuOptionProvider_Wear), "GetSingleOptionFor")]
    public static class Patch_FloatMenuOptionProvider_Wear
    {
        [HarmonyPostfix]
        public static void Postfix(Thing clickedThing, FloatMenuContext context, ref FloatMenuOption __result)
        {
            try
            {
                if (__result != null && context != null && clickedThing != null && ChildApparelFilterUtility.IsDisallowed(context.FirstSelectedPawn, clickedThing.def))
                {
                    __result = null;
                }
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] FloatMenuOptionProvider_Wear postfix error: " + ex.Message, 918273606);
            }
        }
    }

    // 7) Rare tick safety net: strip disallowed apparel that got on a child via scripts/mods/loading/filter changes.
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "ApparelTrackerTickRare")]
    public static class Patch_ApparelTracker_TickRare
    {
        [HarmonyPostfix]
        public static void Postfix(Pawn_ApparelTracker __instance)
        {
            try
            {
                var settings = ChildApparelFilterMod.Settings;
                if (settings == null || !settings.enabled || !settings.autoStrip) return;
                if (__instance == null || __instance.pawn == null) return;
                if (!__instance.pawn.DevelopmentalStage.Child()) return;
                ChildApparelFilterUtility.StripDisallowedFromTracker(__instance, __instance.pawn);
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[ChildApparelFilter] ApparelTrackerTickRare postfix error: " + ex.Message, 918273607);
            }
        }
    }
}
