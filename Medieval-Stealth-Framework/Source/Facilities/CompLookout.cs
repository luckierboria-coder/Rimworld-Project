using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    public sealed class CompProperties_MSFLookout : CompProperties
    {
        public CompProperties_MSFLookout() { compClass = typeof(CompMSFLookout); }
    }

    // One explicitly assigned guard. No AI or shooting loop.
    public sealed class CompMSFLookout : ThingComp
    {
        private Pawn guard;
        private bool arrived, registered;
        private int arrivalDeadline;
        private Func<bool> operationalCallback;
        private MedievalStealthSettings Config => MedievalStealthMod.Config;
        private bool Enabled => Config.Enabled && Config.ExperimentalLookout && parent.Spawned && parent.Faction != null;
        private bool SameMap => guard != null && guard.Spawned && guard.Map == parent.Map &&
            guard.Faction == parent.Faction;
        private bool Capable => guard != null && !guard.Dead && !guard.Downed && !guard.InMentalState &&
            !guard.IsPrisoner && RestUtility.Awake(guard) &&
            (guard.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 0f) > 0.01f;
        private bool AtPost => guard != null && guard.Position == parent.Position;
        private bool WorkJob => guard?.CurJob != null && guard.CurJob.def == MSFDefOf.MFSF_ManLookout &&
            guard.CurJob.targetA.Thing == parent;

        internal bool AssignedTo(Pawn pawn) => guard == pawn && Enabled;
        private bool Operational() => LookoutStaffingPolicy.Operational(Enabled, guard != null,
            Capable, SameMap, AtPost, guard?.pather?.MovingNow == true, guard?.Drafted == true, WorkJob);

        private void Withdraw()
        {
            if (!registered) return;
            MSFSightMapComponent.Get(parent.Map)?.WithdrawFacility(parent);
            registered = false;
        }

        internal void Release(Pawn pawn)
        {
            if (guard != pawn) return;
            Withdraw();
            guard = null;
            arrived = false;
            arrivalDeadline = 0;
        }

        private bool CanAssign(Pawn pawn) => Enabled && pawn != null && pawn.Spawned &&
            pawn.Map == parent.Map && pawn.Faction == parent.Faction && pawn.IsColonistPlayerControlled &&
            !pawn.Dead && !pawn.Downed && !pawn.InMentalState && !pawn.IsPrisoner &&
            (guard == null || guard == pawn) &&
            (pawn.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 0f) > 0.01f &&
            parent.Position.Standable(parent.Map);

        private bool TryAssign(Pawn pawn)
        {
            if (!CanAssign(pawn)) return false;
            if (!pawn.CanReserveAndReach(parent, PathEndMode.OnCell, Danger.Some)) return false;
            if (guard == pawn && (Operational() || WorkJob)) return true;
            Job job;
            if (pawn.Drafted)
            {
                // Vanilla Goto followed by vanilla drafted idle/combat. No
                // custom attack verb, target command, or LOS bypass.
                job = JobMaker.MakeJob(JobDefOf.Goto, parent.Position);
            }
            else
            {
                if (MSFDefOf.MFSF_ManLookout == null) return false;
                job = JobMaker.MakeJob(MSFDefOf.MFSF_ManLookout, parent, parent.Position);
                job.expiryInterval = Math.Clamp(Config.LookoutShiftTicks, 60, 60000);
                job.checkOverrideOnExpire = true;
            }
            if (!pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return false;
            guard = pawn;
            arrived = AtPost;
            arrivalDeadline = (int)Math.Min(int.MaxValue, (long)Find.TickManager.TicksGame + 2500);
            return true;
        }

        public override void CompTick()
        {
            base.CompTick();
            if (guard == null) { Withdraw(); return; }
            int now = Find.TickManager.TicksGame;
            if (LookoutStaffingPolicy.Release(Enabled, Capable, SameMap, AtPost, arrived,
                guard.Drafted, WorkJob, now >= arrivalDeadline))
            {
                Release(guard);
                return;
            }
            if (AtPost) arrived = true;
            if (!Operational()) { Withdraw(); return; }
            // Stagger retries and setting refreshes. The contact adapter also
            // checks Operational live before any contact can authorize a target.
            if (!parent.IsHashIntervalTick(30)) return;
            operationalCallback ??= Operational;
            var component = MSFSightMapComponent.Get(parent.Map);
            float sight = guard.health.capacities.GetLevel(PawnCapacityDefOf.Sight);
            registered = component?.RegisterSensingFacility(parent, Config.LookoutRadius,
                Config.LookoutPenetrateWalls, Config.LookoutEfficiency * sight, operationalCallback,
                Config.LookoutAlarmEnabled, Config.LookoutAlarmCooldownTicks) == true;
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            // Use the original map, not parent.Map after despawn.
            MSFSightMapComponent.Get(map)?.WithdrawFacility(parent);
            registered = false;
            guard = null;
            arrived = false;
            arrivalDeadline = 0;
            base.PostDeSpawn(map, mode);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref guard, "MFSF_lookoutGuard");
            Scribe_Values.Look(ref arrived, "MFSF_lookoutArrived", false);
            Scribe_Values.Look(ref arrivalDeadline, "MFSF_lookoutArrivalDeadline", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit) registered = false;
        }

        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            foreach (var option in base.CompFloatMenuOptions(selPawn)) yield return option;
            if (!CanAssign(selPawn)) yield break;
            yield return new FloatMenuOption("MFSF_ManLookout".Translate(), () =>
            {
                if (!TryAssign(selPawn))
                    Messages.Message("MFSF_LookoutAssignFailed".Translate(), MessageTypeDefOf.RejectInput, false);
            });
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
            if (parent.Faction != Faction.OfPlayer) yield break;
            if (Enabled && guard == null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "MFSF_ManLookout".Translate(),
                    defaultDesc = "MFSF_ManLookoutDesc".Translate(),
                    icon = TexCommand.GatherSpotActive,
                    action = () =>
                    {
                        var options = new List<FloatMenuOption>();
                        foreach (var pawn in parent.Map.mapPawns.FreeColonistsSpawned)
                        {
                            if (!CanAssign(pawn)) continue;
                            Pawn candidate = pawn;
                            options.Add(new FloatMenuOption(candidate.LabelShortCap, () =>
                            {
                                if (!TryAssign(candidate))
                                    Messages.Message("MFSF_LookoutAssignFailed".Translate(), MessageTypeDefOf.RejectInput, false);
                            }));
                        }
                        if (options.Count == 0)
                            options.Add(new FloatMenuOption("MFSF_LookoutNoGuard".Translate(), null));
                        Find.WindowStack.Add(new FloatMenu(options));
                    }
                };
            }
            if (guard != null)
            {
                yield return new Command_Action
                {
                    defaultLabel = "MFSF_ReleaseLookout".Translate(),
                    defaultDesc = "MFSF_ReleaseLookoutDesc".Translate(),
                    icon = TexCommand.GatherSpotActive,
                    action = () => Release(guard)
                };
            }
        }

        public override string CompInspectStringExtra()
        {
            if (!Enabled) return "MFSF_LookoutDisabled".Translate();
            if (guard == null) return "MFSF_LookoutNoGuard".Translate();
            return (Operational() ? "MFSF_LookoutActive" : "MFSF_LookoutPending").Translate(guard.LabelShortCap);
        }
    }
}
