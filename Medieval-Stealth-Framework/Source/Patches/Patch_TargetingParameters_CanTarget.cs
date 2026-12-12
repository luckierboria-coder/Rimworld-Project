using HarmonyLib;
using RimWorld;
using Verse;

namespace MedievalStealth.Patches
{
    /// <summary>
    /// Filters hidden hostile Pawns from the vanilla drafted right-click attack
    /// target query. FloatMenuMakerMap.makingFor scopes this to map-order menus;
    /// arrest, rescue, trade and ordinary work interactions keep vanilla rules.
    /// </summary>
    [HarmonyPatch(typeof(TargetingParameters), nameof(TargetingParameters.CanTarget))]
    internal static class Patch_TargetingParameters_CanTarget
    {
        private static bool Prefix(TargetingParameters __instance, TargetInfo targ, ref bool __result)
        {
            var config = MedievalStealthMod.Config;
            if (!config.Enabled || !config.ExperimentalCombatTargeting) return true;

            var targeter = Find.Targeter;
            bool directVerbTargeting = targeter?.targetingVerb != null;
            bool draftedRightClick = FloatMenuMakerMap.makingFor != null;
            if (!directVerbTargeting &&
                (!draftedRightClick || !IsHostileAttackQuery(__instance))) return true;

            Thing observerThing = FloatMenuMakerMap.makingFor;
            if (observerThing == null && directVerbTargeting)
                observerThing = targeter.targetingVerb.caster;

            Pawn target = targ.Thing as Pawn;
            if (observerThing == null || !observerThing.Spawned ||
                target == null || !target.Spawned || observerThing.Map == null ||
                target.Map != observerThing.Map || observerThing.Faction == null ||
                target.Faction == observerThing.Faction || !observerThing.HostileTo(target))
                return true;

            var component = MSFSightMapComponent.Get(observerThing.Map);
            if (component == null || !component.Ready) return true;
            if (component.IsFactionContactConfirmed(observerThing.Faction, target)) return true;

            __result = false;
            return false;
        }

        private static bool IsHostileAttackQuery(TargetingParameters parameters)
        {
            return parameters != null &&
                parameters.canTargetPawns &&
                parameters.canTargetBuildings &&
                parameters.canTargetItems &&
                parameters.mapObjectTargetsMustBeAutoAttackable &&
                parameters.validator != null &&
                !parameters.canTargetLocations &&
                !parameters.canTargetFires &&
                parameters.onlyTargetFactions == null &&
                parameters.targetSpecificThing == null &&
                !parameters.onlyTargetFlammables &&
                !parameters.mustBeSelectable &&
                !parameters.neverTargetDoors &&
                !parameters.neverTargetIncapacitated &&
                !parameters.onlyTargetThingsAffectingRegions &&
                !parameters.onlyTargetDamagedThings &&
                !parameters.onlyTargetIncapacitatedPawns;
        }
    }
}
