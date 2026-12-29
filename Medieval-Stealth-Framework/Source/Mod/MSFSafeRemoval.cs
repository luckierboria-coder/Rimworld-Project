using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    // Explicit user action, never a tick scanner or a save-file editor.
    internal static class MSFSafeRemoval
    {
        private sealed class Plan
        {
            internal readonly HashSet<Pawn> Pawns = new HashSet<Pawn>();
            internal readonly HashSet<Thing> Facilities = new HashSet<Thing>();
            internal readonly HashSet<IThingHolder> Visited = new HashSet<IThingHolder>();
            internal readonly List<string> Blockers = new List<string>();
            internal int Jobs;
            internal void Block(string reason)
            {
                if (Blockers.Count < 20) Blockers.Add(reason);
            }
        }

        private static bool OwnedFacility(Thing thing) =>
            thing != null && (RemovalOwnershipPolicy.IsFacility(thing.def?.defName) ||
                (thing is Blueprint || thing is Frame) &&
                RemovalOwnershipPolicy.IsFacility(thing.def?.entityDefToBuild?.defName));

        private static bool OwnedJob(Job job) => RemovalOwnershipPolicy.IsJob(job?.def?.defName);

        // Fail closed if a supported queue cannot be inspected. Do not clear
        // vanilla/third-party queued orders, or edit their backing list.
        private static bool InspectQueue(Pawn pawn, Plan plan)
        {
            if (pawn.jobs == null) return true;
            var queue = ReadMember(pawn.jobs, "jobQueue", "JobQueue");
            if (queue == null) return false;
            var sequence = ReadMember(queue, "jobs", "Jobs") as IEnumerable ?? queue as IEnumerable;
            if (sequence == null)
            {
                if (ReadMember(queue, "Count", "count") is int count && count == 0) return true;
                return false;
            }
            foreach (var queued in sequence)
            {
                var job = queued as Job ?? ReadMember(queued, "job", "Job") as Job;
                if (job == null) return false;
                if (OwnedJob(job)) plan.Block("MFSF_RemovalQueuedJob".Translate(pawn.LabelShortCap));
            }
            return true;
        }

        private static object ReadMember(object instance, string first, string second)
        {
            if (instance == null) return null;
            var type = instance.GetType();
            foreach (var name in new[] { first, second })
            {
                var field = AccessTools.Field(type, name);
                if (field != null) return field.GetValue(instance);
                var property = AccessTools.Property(type, name);
                if (property != null && property.GetIndexParameters().Length == 0)
                    return property.GetValue(instance);
            }
            return null;
        }

        private static void VisitThing(Thing thing, Plan plan)
        {
            if (thing == null || thing.Destroyed) return;
            if (OwnedFacility(thing))
            {
                if (thing.Spawned && thing.Map != null &&
                    (thing is Building || thing is Blueprint || thing is Frame))
                    plan.Facilities.Add(thing);
                else plan.Block("MFSF_RemovalPackedFacility".Translate(thing.LabelCap));
            }
            if (thing is MinifiedThing minified && OwnedFacility(minified.InnerThing))
                plan.Block("MFSF_RemovalPackedFacility".Translate(minified.LabelCap));
            if (thing is Pawn pawn) plan.Pawns.Add(pawn);
            if (thing is IThingHolder holder) VisitHolder(holder, plan);
        }

        private static void VisitHolder(IThingHolder holder, Plan plan)
        {
            if (holder == null || !plan.Visited.Add(holder)) return;
            var contents = holder.GetDirectlyHeldThings();
            if (contents != null)
                foreach (Thing thing in contents) VisitThing(thing, plan);
            var children = new List<IThingHolder>();
            holder.GetChildHolders(children);
            foreach (var child in children) VisitHolder(child, plan);
        }

        private static Plan Scan()
        {
            var plan = new Plan();
            foreach (Map map in Find.Maps)
            {
                foreach (Thing thing in map.listerThings.AllThings) VisitThing(thing, plan);
                foreach (Pawn pawn in map.mapPawns.AllPawns) VisitThing(pawn, plan);
            }
            foreach (Pawn pawn in Find.WorldPawns.AllPawnsAliveOrDead) VisitThing(pawn, plan);
            foreach (var worldObject in Find.WorldObjects.AllWorldObjects)
                if (worldObject is IThingHolder holder) VisitHolder(holder, plan);
            foreach (Pawn pawn in plan.Pawns)
            {
                if (OwnedJob(pawn.CurJob)) plan.Jobs++;
                if (!InspectQueue(pawn, plan))
                    plan.Block("MFSF_RemovalUnknownQueue".Translate(pawn.LabelShortCap));
            }
            return plan;
        }

        internal static void Open()
        {
            if (Current.ProgramState != ProgramState.Playing || Current.Game == null) return;
            try
            {
                var plan = Scan();
                if (plan.Blockers.Count != 0)
                {
                    Find.WindowStack.Add(new Dialog_MessageBox("MFSF_RemovalBlocked".Translate(
                        string.Join("\n", plan.Blockers))));
                    return;
                }
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "MFSF_RemovalConfirm".Translate(plan.Facilities.Count, plan.Jobs), Execute, true));
            }
            catch (Exception ex)
            {
                Log.Error("[MFSF] Safe removal preflight failed: " + ex);
                Find.WindowStack.Add(new Dialog_MessageBox("MFSF_RemovalScanFailed".Translate()));
            }
        }

        private static void Execute()
        {
            if (Current.ProgramState != ProgramState.Playing || Current.Game == null) return;
            // Rescan after user confirmation, because the game may have changed.
            Find.TickManager.Pause();
            try
            {
                var plan = Scan();
                if (plan.Blockers.Count != 0)
                {
                    Find.WindowStack.Add(new Dialog_MessageBox("MFSF_RemovalBlocked".Translate(
                        string.Join("\n", plan.Blockers))));
                    return;
                }

                // Disable globally before ending jobs so normal work selection
                // cannot immediately regenerate an MFSF job. No Harmony unpatch
                // while the game is running; existing hooks respect Enabled.
                MedievalStealthMod.Config.Enabled = false;
                MedievalStealthMod.Instance?.WriteSettings();

                foreach (Map map in Find.Maps)
                    MSFPatrolMapComponent.Get(map)?.ClearForRemoval();
                MSFGameComponent.Instance?.ClearForRemoval();

                foreach (Pawn pawn in plan.Pawns)
                {
                    if (OwnedJob(pawn.CurJob))
                        pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
                    if (pawn.workSettings == null || !pawn.IsColonistPlayerControlled) continue;
                    foreach (var type in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                        if (RemovalOwnershipPolicy.IsWorkType(type.defName))
                            pawn.workSettings.SetPriority(type, 0);
                }

                foreach (Thing thing in plan.Facilities)
                {
                    if (thing.Destroyed) continue;
                    // Vanilla cancellation/deconstruction owns the material
                    // refunds. No extra material spawning or multiplication.
                    thing.Destroy(thing is Blueprint || thing is Frame
                        ? DestroyMode.Cancel : DestroyMode.Deconstruct);
                }

                int restoredNotices = 0;
                foreach (Map map in Find.Maps)
                    restoredNotices += MSFSightMapComponent.Get(map)?.ClearForRemoval() ?? 0;
                PawnPresentationPolicy.Clear();

                // Refuse to label the operation complete if custom objects or
                // jobs remain. The user retains their original save regardless.
                var after = Scan();
                if (after.Blockers.Count != 0 || after.Facilities.Count != 0 || after.Jobs != 0)
                {
                    Find.WindowStack.Add(new Dialog_MessageBox("MFSF_RemovalIncomplete".Translate(
                        after.Facilities.Count, after.Jobs, string.Join("\n", after.Blockers))));
                    return;
                }
                Find.WindowStack.Add(new Dialog_MessageBox("MFSF_RemovalReady".Translate(restoredNotices)));
            }
            catch (Exception ex)
            {
                Log.Error("[MFSF] Safe removal stopped: " + ex);
                Find.WindowStack.Add(new Dialog_MessageBox("MFSF_RemovalFailed".Translate()));
            }
        }
    }
}
