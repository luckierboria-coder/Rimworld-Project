using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth.Patches
{
    /// <summary>
    /// Filters hidden Pawn candidates before vanilla target scoring/selection.
    /// This composes with the original validator rather than clearing the
    /// already-selected winner, so visible alternatives remain eligible.
    /// Direct ITargetingSource targeters and drafted right-click attack menus have a separate opt-in filter;
    /// other manual targeting orders and third-party target-finding APIs remain outside this hook.
    /// </summary>
    [HarmonyPatch]
    internal static class Patch_AttackTargetFinder_BestAttackTarget
    {
        private static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(AttackTargetFinder), nameof(AttackTargetFinder.BestAttackTarget),
                new[]
                {
                    typeof(IAttackTargetSearcher), typeof(TargetScanFlags),
                    typeof(Predicate<Thing>), typeof(float), typeof(float),
                    typeof(IntVec3), typeof(float), typeof(bool), typeof(bool)
                });

        private static bool Prepare() => TargetMethod() != null;

        [HarmonyPriority(Priority.Last)]
        private static void Prefix(IAttackTargetSearcher searcher, ref Predicate<Thing> validator)
        {
            var config = MedievalStealthMod.Config;
            if (!config.Enabled || !config.ExperimentalCombatTargeting) return;

            Thing observerThing = searcher?.Thing;
            if (observerThing == null || !observerThing.Spawned ||
                observerThing.Map == null || observerThing.Faction == null) return;

            Map map = observerThing.Map;
            Faction observerFaction = observerThing.Faction;
            var component = MSFSightMapComponent.Get(map);
            if (component == null || !component.Ready) return;

            Predicate<Thing> previous = validator;
            validator = thing =>
            {
                if (previous != null && !previous(thing)) return false;
                if (thing is Pawn target && target.Spawned && target.Map == map &&
                    target.Faction != observerFaction)
                    return component.IsFactionContactConfirmed(observerFaction, target);
                return true;
            };
        }
    }
}
