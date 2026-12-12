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
            if (!config.Enabled || !config.ExperimentalCombatTargeting ||
                !IsHostileAttackQuery(__instance)) return true;

            Pawn observer = FloatMenuMakerMap.makingFor;
            Pawn target = targ.Thing as Pawn;
            if (observer == null || target == null || !observer.Spawned ||
                !target.Spawned || observer.Map == null || target.Map != observer.Map ||
                observer.Faction == null || target.Faction == observer.Faction ||
                !observer.HostileTo(target)) return true;

            var component = MSFSightMapComponent.Get(observer.Map);
            if (component == null || !component.Ready) return true;
            if (component.IsFactionContactConfirmed(observer.Faction, target)) return true;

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
