using System;
using DubsBadHygiene;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Allen.DBHAnimalPortableWater
{
    [StaticConstructorOnStartup]
    internal static class Bootstrap
    {
        static Bootstrap()
        {
            var harmony = new Harmony("allen.dbh.animalportablewater");
            var map = AccessTools.DeclaredMethod(typeof(Need_Thirst), "NeedInterval", Type.EmptyTypes);
            var world = AccessTools.DeclaredMethod(typeof(Caravan_NeedsTracker), "TrySatisfyPawnsNeeds", Type.EmptyTypes);
            if (map != null)
                harmony.Patch(map, postfix: new HarmonyMethod(typeof(PortableWater), nameof(PortableWater.MapAfter)) { priority = Priority.Last });
            else Log.Warning("[DBH Animal Portable Water] NeedInterval not found; map hook unavailable.");
            if (world != null)
                harmony.Patch(world, postfix: new HarmonyMethod(typeof(PortableWater), nameof(PortableWater.CaravanAfter)) { priority = Priority.Last });
            else Log.Warning("[DBH Animal Portable Water] Caravan needs hook unavailable.");
        }
    }

    internal static class PortableWater
    {
        // Restrict consumption to DBH's actual water item, not beer, meals or washing supplies.
        private static readonly ThingDef Bottle = DefDatabase<ThingDef>.GetNamedSilentFail("DBH_WaterBottle");
        private static bool warnedNoEffect;
        private static bool warnedException;

        private static bool WantsWater(Pawn p, Need_Thirst need)
        {
            return !warnedNoEffect && Bottle != null && p != null && !p.Dead && !p.Downed &&
                p.RaceProps.Animal && need != null &&
                (need.CurCategory == ThirstCategory.Thirsty || need.CurLevelPercentage <= 0.20f);
        }

        public static void MapAfter(Need_Thirst __instance, Pawn ___pawn)
        {
            var p = ___pawn;
            if (!WantsWater(p, __instance) || !p.Spawned || p.Faction != Faction.OfPlayer ||
                !p.Awake()) return;
            TryOwner(p, p, __instance);
        }

        public static void CaravanAfter(Caravan ___caravan)
        {
            var caravan = ___caravan;
            if (caravan == null || caravan.Faction != Faction.OfPlayer || warnedNoEffect) return;
            var pawns = caravan.PawnsListForReading;
            for (int i = 0; i < pawns.Count; i++)
            {
                var p = pawns[i];
                if (p == null || p.Spawned || p.Dead || !p.RaceProps.Animal) continue;
                var need = p.needs?.TryGetNeed<Need_Thirst>();
                if (!WantsWater(p, need)) continue;
                if (TryOwner(p, p, need)) continue;
                // Other members' inventories are shared only in the same world caravan.
                for (int j = 0; j < pawns.Count; j++)
                {
                    var carrier = pawns[j];
                    if (carrier == null || carrier == p || carrier.Dead) continue;
                    if (TryOwner(p, carrier, need)) break;
                }
            }
        }

        private static bool TryOwner(Pawn drinker, Pawn carrier, Need_Thirst need)
        {
            if (!WantsWater(drinker, need)) return false;
            var owner = carrier.inventory?.innerContainer;
            if (owner == null) return false;
            Thing selected = null;
            int best = int.MaxValue;
            for (int i = 0; i < owner.Count; i++)
            {
                var t = owner[i];
                if (t == null || t.Destroyed || t.def != Bottle || t.stackCount < 1) continue;
                var contamination = t.TryGetComp<CompContamination>();
                int rank = 1;
                if (contamination != null)
                {
                    if (contamination.level == ContaminationLevel.Treated) rank = 0;
                    else if (contamination.level == ContaminationLevel.Contaminated)
                    {
                        if (need.CurLevelPercentage > 0.10f) continue;
                        rank = 2;
                    }
                }
                if (rank >= best) continue;
                selected = t;
                best = rank;
                if (rank == 0) break;
            }
            if (selected == null) return false;

            float before = need.CurLevel;
            Thing unit = null;
            try
            {
                // Detach precisely one unit. Native Thing.Ingested invokes DBH's
                // existing thirst and contamination processing; never set CurLevel here.
                unit = owner.Take(selected, 1);
                if (unit == null) return false;
                unit.Ingested(drinker, 1f);
                if (!unit.Destroyed && unit.stackCount > 0)
                {
                    if (!owner.TryAdd(unit, true))
                        Log.Error("[DBH Animal Portable Water] Could not restore unconsumed water to inventory.");
                }
                if (need.CurLevel <= before)
                {
                    // Avoid repeatedly wasting resources if this DBH build's native
                    // ingestion hook does not support animal consumption.
                    warnedNoEffect = true;
                    Log.Warning("[DBH Animal Portable Water] Native ingestion did not restore animal thirst; further supplemental drinks disabled for this session.");
                }
                return true; // Never attempt a second bottle in this invocation.
            }
            catch (Exception ex)
            {
                if (unit != null && !unit.Destroyed && unit.stackCount > 0 && unit.holdingOwner == null)
                    owner.TryAdd(unit, true);
                warnedNoEffect = true;
                if (!warnedException)
                {
                    warnedException = true;
                    Log.Warning("[DBH Animal Portable Water] Supplemental ingestion failed: " + ex);
                }
                return true;
            }
        }
    }
}
