using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth.Patches
{
    /// <summary>
    /// M0 safety gate: the standard target finder may not select a hostile Pawn that this
    /// observer has neither detected nor seen recently. Other omniscient AI entry points
    /// remain an explicit M0 audit item and must not be considered fixed by this patch alone.
    /// </summary>
    [HarmonyPatch(typeof(AttackTargetFinder), nameof(AttackTargetFinder.BestAttackTarget))]
    internal static class Patch_AttackTargetFinder_BestAttackTarget
    {
        // Retired post-selection filter; replacement must validate candidates, not clear the winner.
        private static bool Prepare() => false;

        [HarmonyPriority(Priority.Low)]
        private static void Postfix(ref IAttackTarget __result, IAttackTargetSearcher searcher)
        {
            if (__result == null || !(searcher?.Thing is Pawn observer) || !observer.Spawned)
                return;

            if (!(__result.Thing is Pawn target) || !target.Spawned || target.Map != observer.Map)
                return;

            MSFMapComponent component = MSFMapComponent.Get(observer.Map);
            if (component == null || !component.IsActive)
                return;

            if (!component.Knows(observer, target))
                __result = null;
        }
    }
}
