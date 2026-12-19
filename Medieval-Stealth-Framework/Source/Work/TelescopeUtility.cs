using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Runtime helpers shared by the telescope Gizmo, JobDriver, NPC
    /// controller and inventory generation. All queries are read-only.
    /// </summary>
    internal static class TelescopeUtility
    {
        internal static bool HasTelescope(Pawn pawn)
        {
            if (pawn?.inventory?.innerContainer == null || MSFDefOf.MFSF_Telescope == null) return false;
            return pawn.inventory.innerContainer.Contains(MSFDefOf.MFSF_Telescope);
        }

        internal static int CountTelescopes(Pawn pawn)
        {
            if (pawn?.inventory?.innerContainer == null || MSFDefOf.MFSF_Telescope == null) return 0;
            int count = 0;
            foreach (Thing thing in pawn.inventory.innerContainer)
                if (thing != null && thing.def == MSFDefOf.MFSF_Telescope) count++;
            return count;
        }

        // Gizmo / job eligibility: not downed, not incapacitated, sight and
        // manipulation above the configured thresholds, telescope in inventory.
        internal static bool CanUseTelescope(Pawn pawn, MedievalStealthSettings config)
        {
            if (config == null || !config.Enabled || pawn == null || !pawn.Spawned || pawn.Map == null || pawn.Dead ||
                pawn.Downed || pawn.InMentalState || !HasTelescope(pawn)) return false;
            var capacities = pawn.health?.capacities;
            if (capacities == null) return false;
            float sight = capacities.GetLevel(PawnCapacityDefOf.Sight);
            float manipulation = capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            if (!(sight > 0f) || !(manipulation > 0f)) return false;
            if (sight < Mathf.Clamp(config.TelescopeMinSight, 0.001f, 1f)) return false;
            if (manipulation < Mathf.Clamp(config.TelescopeMinManipulation, 0.001f, 1f)) return false;
            return true;
        }

        internal static bool IsObserving(Pawn pawn) =>
            pawn?.CurJob != null && pawn.CurJob.def == MSFDefOf.MFSF_UseTelescope;

        // A telescope user standing on an enabled lookout tower inherits the
        // tower's elevated line-of-sight rule (hard opacity only).
        internal static bool IsElevatedLookout(Pawn pawn, MedievalStealthSettings config)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null || config == null ||
                !config.ExperimentalLookout || !config.LookoutPenetrateWalls) return false;
            if (pawn.Position.GetEdifice(pawn.Map) is not Building_MSFLookout tower) return false;
            var comp = tower.TryGetComp<CompMSFLookout>();
            return comp != null && comp.Enabled && pawn.Position == tower.Position;
        }

        internal static bool IsValidTarget(Pawn pawn, IntVec3 cell, MedievalStealthSettings config)
        {
            if (config == null || pawn == null || !pawn.Spawned || pawn.Map == null ||
                !cell.IsValid || !cell.InBounds(pawn.Map)) return false;
            return TelescopePolicy.WithinMaxRange(pawn.Position.x, pawn.Position.z, cell.x, cell.z,
                Mathf.Clamp(config.TelescopeMaxRange, 0, 512));
        }

        internal static bool TryStartObserving(Pawn pawn, IntVec3 target)
        {
            var config = MedievalStealthMod.Config;
            if (MSFDefOf.MFSF_UseTelescope == null || !CanUseTelescope(pawn, config) ||
                !IsValidTarget(pawn, target, config)) return false;
            var component = MSFSightMapComponent.Get(pawn.Map);
            if (component != null && component.TelescopeOnCooldown(pawn, out _)) return false;
            // A guard currently working a lookout post may observe through a
            // telescope without giving up the post; the lookout component
            // keeps the post and resumes the watch when observation ends.
            CompMSFLookout lookout = null;
            if (pawn.CurJob != null && pawn.CurJob.def == MSFDefOf.MFSF_ManLookout)
                lookout = pawn.CurJob.targetA.Thing?.TryGetComp<CompMSFLookout>();
            bool lookoutTelescope = lookout != null && lookout.NotifyTelescopeStarted(pawn);
            Job job = JobMaker.MakeJob(MSFDefOf.MFSF_UseTelescope, target);
            job.playerForced = true;
            bool started = pawn.jobs != null && pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            if (!started && lookoutTelescope) lookout.NotifyTelescopeStartFailed(pawn);
            return started;
        }

        internal static void TryStopObserving(Pawn pawn)
        {
            if (pawn?.jobs == null || !IsObserving(pawn)) return;
            pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }

        internal static bool CanPickUp(Pawn pawn, Thing item)
        {
            if (pawn == null || item == null || !pawn.Spawned || pawn.Map == null ||
                !pawn.IsColonistPlayerControlled || pawn.Dead || pawn.Downed || pawn.InMentalState ||
                pawn.IsPrisoner || item.def != MSFDefOf.MFSF_Telescope || item.Map != pawn.Map ||
                !item.Spawned || HasTelescope(pawn)) return false;
            if (pawn.health?.capacities == null) return false;
            return pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation) > 0f &&
                pawn.CanReach(item, PathEndMode.ClosestTouch, Danger.Some);
        }

        internal static bool TryStartPickUp(Pawn pawn, Thing item)
        {
            if (!CanPickUp(pawn, item) || JobDefOf.TakeInventory == null) return false;
            Job job = JobMaker.MakeJob(JobDefOf.TakeInventory, item);
            job.count = 1;
            return pawn.jobs != null && pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
        }

        // Adds a telescope to a Pawn's inventory and notifies Combat Extended's
        // inventory component when that optional mod is loaded. No compile-time
        // dependency on CE; reflection is cached and only runs on item pickup.
        internal static bool GiveTelescope(Pawn pawn, bool notifyCe = true)
        {
            if (pawn?.inventory?.innerContainer == null || MSFDefOf.MFSF_Telescope == null) return false;
            if (HasTelescope(pawn)) return false;
            Thing thing = ThingMaker.MakeThing(MSFDefOf.MFSF_Telescope);
            if (thing == null || !pawn.inventory.innerContainer.TryAdd(thing)) return false;
            if (notifyCe) CeInventoryCompat.NotifyChanged(pawn);
            return true;
        }
    }

    // Best-effort optional bridge: CE recalculates carried mass/encumbrance
    // when its CompInventory.UpdateInventory method is available.
    internal static class CeInventoryCompat
    {
        private static bool resolved;
        private static Type compType;
        private static MethodInfo updateMethod;

        internal static void NotifyChanged(Pawn pawn)
        {
            if (pawn == null) return;
            if (!resolved)
            {
                resolved = true;
                try
                {
                    compType = Type.GetType("CombatExtended.CompInventory, CombatExtended");
                    if (compType != null)
                        updateMethod = compType.GetMethod("UpdateInventory", BindingFlags.Public | BindingFlags.Instance,
                            null, Type.EmptyTypes, null);
                }
                catch
                {
                    compType = null;
                    updateMethod = null;
                }
            }
            if (compType == null || updateMethod == null) return;
            try
            {
                var comps = pawn.AllComps;
                if (comps == null) return;
                for (int i = 0; i < comps.Count; i++)
                {
                    if (comps[i] != null && compType.IsInstanceOfType(comps[i]))
                    {
                        updateMethod.Invoke(comps[i], null);
                        return;
                    }
                }
            }
            catch
            {
                // Optional integration must never break pawn generation or pickup.
            }
        }
    }
}
