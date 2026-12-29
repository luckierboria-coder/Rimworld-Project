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
        private bool arrived, registered, autoStaff;
        private int lastGuardId = -1, restUntil;
        private int arrivalDeadline;
        // A guard may leave the lookout job temporarily to use a telescope.
        // While the telescope job runs the guard keeps the post (WorkJob stays
        // true) and resumes the lookout watch when observation ends.
        private int telescopeGuardId = -1;
        private bool resumeAfterTelescope, telescopeAuto;
        private Func<bool> operationalCallback;
        private MedievalStealthSettings Config => MedievalStealthMod.Config;
        internal bool Enabled => Config.Enabled && Config.ExperimentalLookout && parent.Spawned && parent.Faction != null;
        private bool SameMap => guard != null && guard.Spawned && guard.Map == parent.Map &&
            guard.Faction == parent.Faction;
        private bool Capable => guard != null && !guard.Dead && !guard.Downed && !guard.InMentalState &&
            !guard.IsPrisoner && RestUtility.Awake(guard) &&
            (guard.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 0f) > 0.01f;
        private bool AtPost => guard != null && guard.Position == parent.Position;
        private bool ManLookoutJob => guard?.CurJob != null &&
            guard.CurJob.def == MSFDefOf.MFSF_ManLookout && guard.CurJob.targetA.Thing == parent;
        private bool TelescopeJob => guard != null && MSFDefOf.MFSF_UseTelescope != null &&
            telescopeGuardId == guard.thingIDNumber && guard.CurJob != null &&
            guard.CurJob.def == MSFDefOf.MFSF_UseTelescope;
        private bool WorkJob => ManLookoutJob || TelescopeJob;

        internal bool AssignedTo(Pawn pawn) => guard == pawn && Enabled;

        // Called before the telescope job replaces the lookout job. Only a guard
        // standing at the post and currently working the lookout job qualifies.
        internal bool NotifyTelescopeStarted(Pawn pawn)
        {
            if (pawn == null || guard != pawn || !Enabled || !AtPost || !ManLookoutJob) return false;
            telescopeGuardId = pawn.thingIDNumber;
            resumeAfterTelescope = false;
            telescopeAuto = guard.CurJob.count == 1;
            return true;
        }

        internal void NotifyTelescopeStartFailed(Pawn pawn)
        {
            if (pawn != null && telescopeGuardId == pawn.thingIDNumber)
            {
                telescopeGuardId = -1;
                telescopeAuto = false;
            }
        }

        // Called from the telescope job's finish action (any end condition).
        internal void NotifyTelescopeFinished(Pawn pawn)
        {
            if (pawn == null || guard != pawn || telescopeGuardId != pawn.thingIDNumber) return;
            resumeAfterTelescope = true;
        }

        // Presentation-only occupancy: the pawn remains on the native center cell
        // for pathing, reservations, jobs and combat simulation.
        internal bool HasElevatedGuard(Pawn pawn) => guard == pawn && Enabled && AtPost && (pawn.Drafted || WorkJob);
        internal bool AutoStaffingAllowed => Enabled && Config.LookoutAutoStaffing && autoStaff;

        // WorkGiver is a pure query. It does not reserve the post or set guard.
        internal bool CanAutoAssign(Pawn pawn) => pawn != null &&
            LookoutStaffingPolicy.AutoEligible(Config.LookoutAutoStaffing, autoStaff,
                CanAssign(pawn), guard == null, pawn.Drafted, pawn.thingIDNumber,
                lastGuardId, Find.TickManager.TicksGame, restUntil);

        internal bool TryClaimWork(Pawn pawn, bool automatic)
        {
            if (pawn == null || pawn.Drafted || !CanAssign(pawn) || !RestUtility.Awake(pawn) ||
                pawn.CurJob?.def != MSFDefOf.MFSF_ManLookout || pawn.CurJob.targetA.Thing != parent ||
                (automatic && guard != pawn && !CanAutoAssign(pawn)) ||
                (automatic && !AutoStaffingAllowed)) return false;
            SetGuard(pawn);
            return true;
        }

        private void SetGuard(Pawn pawn)
        {
            guard = pawn;
            arrived = AtPost;
            arrivalDeadline = LookoutStaffingPolicy.RestUntil(Find.TickManager.TicksGame, 2500);
        }

        internal Job MakeWatchJob(bool automatic)
        {
            if (MSFDefOf.MFSF_ManLookout == null) return null;
            Job job = JobMaker.MakeJob(MSFDefOf.MFSF_ManLookout, parent, parent.Position);
            job.count = automatic ? 1 : 0;
            // Travel is separately bounded; the watch Toil controls shift duration.
            job.expiryInterval = Math.Clamp(Config.LookoutShiftTicks, 60, 60000) + 2500;
            job.checkOverrideOnExpire = true;
            return job;
        }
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
            if (guard == null || guard != pawn) return;
            lastGuardId = guard.thingIDNumber;
            restUntil = LookoutStaffingPolicy.RestUntil(Find.TickManager.TicksGame, Config.LookoutRestTicks);
            Withdraw();
            guard = null;
            arrived = false;
            arrivalDeadline = 0;
            telescopeGuardId = -1;
            resumeAfterTelescope = false;
            telescopeAuto = false;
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
            // A 3x3 building has nine occupied cells; the actual guard
            // destination remains its center, not an arbitrary edge cell.
            if (!pawn.CanReserve(parent) || !pawn.CanReach(parent.Position, PathEndMode.OnCell, Danger.Some)) return false;
            if (guard == pawn && (Operational() || WorkJob)) return true;
            Job job;
            if (pawn.Drafted)
            {
                // Vanilla Goto followed by vanilla drafted idle/combat. No
                // custom attack verb, target command, or LOS bypass.
                job = JobMaker.MakeJob(JobDefOf.Goto, parent.Position);
            }
            else job = MakeWatchJob(false);
            if (job == null || !pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc)) return false;
            // Undrafted jobs claim in their first Toil after reservation.
            if (pawn.Drafted) SetGuard(pawn);
            return true;
        }

        public override void CompTick()
        {
            base.CompTick();
            if (guard == null) { Withdraw(); return; }
            int now = Find.TickManager.TicksGame;
            if (telescopeGuardId == guard.thingIDNumber && !TelescopeJob)
            {
                bool resume = resumeAfterTelescope;
                bool wasAuto = telescopeAuto;
                telescopeGuardId = -1;
                resumeAfterTelescope = false;
                telescopeAuto = false;
                if (resume && !guard.Drafted && Enabled && Capable && SameMap && AtPost &&
                    (!wasAuto || AutoStaffingAllowed) &&
                    (guard.CurJob == null || TelescopeNpcPolicy.IsIdleJobName(guard.CurJobDef?.defName)))
                {
                    Job resumeJob = MakeWatchJob(false);
                    if (resumeJob != null && guard.jobs != null &&
                        guard.jobs.TryTakeOrderedJob(resumeJob, JobTag.Misc))
                        return;
                }
            }
            if ((ManLookoutJob && guard.CurJob.count == 1 && !AutoStaffingAllowed) ||
                LookoutStaffingPolicy.Release(Enabled, Capable, SameMap, AtPost, arrived,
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
            telescopeGuardId = -1;
            resumeAfterTelescope = false;
            telescopeAuto = false;
            base.PostDeSpawn(map, mode);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_References.Look(ref guard, "MFSF_lookoutGuard");
            Scribe_Values.Look(ref arrived, "MFSF_lookoutArrived", false);
            Scribe_Values.Look(ref arrivalDeadline, "MFSF_lookoutArrivalDeadline", 0);
            Scribe_Values.Look(ref autoStaff, "MFSF_lookoutAutoStaff", false);
            Scribe_Values.Look(ref lastGuardId, "MFSF_lookoutLastGuard", -1);
            Scribe_Values.Look(ref restUntil, "MFSF_lookoutRestUntil", 0);
            Scribe_Values.Look(ref telescopeGuardId, "MFSF_lookoutTelescopeGuard", -1);
            Scribe_Values.Look(ref resumeAfterTelescope, "MFSF_lookoutResumeAfterTelescope", false);
            Scribe_Values.Look(ref telescopeAuto, "MFSF_lookoutTelescopeAuto", false);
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
            if (Enabled && Config.LookoutAutoStaffing)
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "MFSF_LookoutAutoStaff".Translate(),
                    defaultDesc = "MFSF_LookoutAutoStaffDesc".Translate(),
                    icon = TexCommand.GatherSpotActive,
                    isActive = () => autoStaff,
                    toggleAction = () =>
                    {
                        autoStaff = !autoStaff;
                        if (!autoStaff && ((ManLookoutJob && guard.CurJob.count == 1) ||
                            (TelescopeJob && telescopeAuto))) Release(guard);
                    }
                };
            }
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
            if (guard == null) return (AutoStaffingAllowed ? "MFSF_LookoutAwaitingShift" : "MFSF_LookoutNoGuard").Translate();
            return (Operational() ? "MFSF_LookoutActive" : "MFSF_LookoutPending").Translate(guard.LabelShortCap);
        }
    }
}
