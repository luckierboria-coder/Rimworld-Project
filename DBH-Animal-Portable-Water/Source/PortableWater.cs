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
            if (map != null)
                harmony.Patch(map, postfix: new HarmonyMethod(typeof(PortableWater), nameof(PortableWater.MapAfter)) { priority = Priority.Last });
            else Log.Warning("[DBH Animal Portable Water] NeedInterval not found; map hook unavailable.");

            // DBH's own caravan needs prefix operates per Pawn. Run first, so
            // it sees the native thirst value after our real bottle consumption.
            var world = AccessTools.DeclaredMethod(typeof(Caravan_NeedsTracker), "TrySatisfyPawnNeeds", new[] { typeof(Pawn) });
            if (world != null)
                harmony.Patch(world, prefix: new HarmonyMethod(typeof(PortableWater), nameof(PortableWater.CaravanBeforePawn)) { priority = Priority.First });
            else
            {
                var batch = AccessTools.DeclaredMethod(typeof(Caravan_NeedsTracker), "TrySatisfyPawnsNeeds", Type.EmptyTypes);
                if (batch != null)
                    harmony.Patch(batch, prefix: new HarmonyMethod(typeof(PortableWater), nameof(PortableWater.CaravanBeforeBatch)) { priority = Priority.First });
                else Log.Warning("[DBH Animal Portable Water] Caravan needs hook unavailable.");
            }
        }
    }

    internal static class PortableWater
    {
        private static readonly ThingDef Bottle = DefDatabase<ThingDef>.GetNamedSilentFail("DBH_WaterBottle");

        private static bool WantsWater(Pawn p, Need_Thirst need, bool onMap)
        {
            if (Bottle == null || p == null || p.Dead || p.Downed ||
                !p.RaceProps.Animal || need == null || need.IsFrozen) return false;
            // Verified DBH 3.2.3260: ordinary map drinking min level = 0.30;
            // world thirst categories are Thirsty (<0.20) and Parched (0).
            return onMap ? need.CurLevel <= 0.30f : need.CurCategory != ThirstCategory.Hydrated;
        }

        public static void MapAfter(Need_Thirst __instance, Pawn ___pawn)
        {
            var p = ___pawn;
            if (!WantsWater(p, __instance, true) || !p.Spawned || p.Faction != Faction.OfPlayer ||
                !p.Awake()) return;
            TryOwner(p, p, __instance);
        }

        public static void CaravanBeforePawn(Pawn __0, Caravan ___caravan)
        {
            if (TryCaravanPawn(__0, ___caravan))
                ___caravan.RecacheInventory();
        }

        public static void CaravanBeforeBatch(Caravan ___caravan)
        {
            if (___caravan == null || ___caravan.Faction != Faction.OfPlayer) return;
            bool changed = false;
            var pawns = ___caravan.PawnsListForReading;
            for (int i = 0; i < pawns.Count; i++)
                changed |= TryCaravanPawn(pawns[i], ___caravan);
            if (changed) ___caravan.RecacheInventory();
        }

        private static bool TryCaravanPawn(Pawn p, Caravan caravan)
        {
            if (caravan == null || caravan.Faction != Faction.OfPlayer || p == null || p.Spawned || p.Dead || !p.RaceProps.Animal)
                return false;
            var need = p.needs?.TryGetNeed<Need_Thirst>();
            if (!WantsWater(p, need, false)) return false;
            if (TryOwner(p, p, need)) return true;
            var pawns = caravan.PawnsListForReading;
            for (int j = 0; j < pawns.Count; j++)
            {
                var carrier = pawns[j];
                if (carrier == null || carrier == p || carrier.Dead) continue;
                if (TryOwner(p, carrier, need)) return true;
            }
            return false;
        }

        private static bool TryOwner(Pawn drinker, Pawn carrier, Need_Thirst need)
        {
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
                        if (need.CurLevel > 0.10f) continue;
                        rank = 2;
                    }
                }
                if (rank >= best) continue;
                selected = t;
                best = rank;
                if (rank == 0) break;
            }
            if (selected == null) return false;
            var ext = selected.def.GetModExtension<WaterExt>();
            if (ext == null || !ext.SeekForThirst || !(ext.water > 0f) || float.IsInfinity(ext.water)) return false;

            // Read contamination before consuming. The actual DBH 1.7
            // IngestedPostfix calls Need_Thirst.Drink(WaterExt.water) and
            // SanitationUtil.ContaminationCheckDrinking for a water item.
            // Use those native effects directly; do not call the food
            // ingestion API, whose count is based on nutrition wanted.
            var comp = selected.TryGetComp<CompContamination>();
            ContaminationLevel? purity = comp == null ? null : comp.level;
            var unit = owner.Take(selected, 1);
            if (unit == null) return false;
            unit.Destroy(DestroyMode.Vanish);
            need.Drink(ext.water);
            if (purity.HasValue)
                SanitationUtil.ContaminationCheckDrinking(drinker, purity.Value);
            return true;
        }
    }
}
