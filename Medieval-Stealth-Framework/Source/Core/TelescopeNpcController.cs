using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Low-frequency NPC telescope behaviour. Runs only for Pawns already
    /// visited by the bounded sight sampling lane (no extra full-Pawn scan).
    /// NPCs only choose static cells derived from their own facing or the map
    /// centre; hidden Pawn positions are never read.
    /// </summary>
    internal sealed class TelescopeNpcController
    {
        private sealed class NpcTelescopeState
        {
            internal int CooldownUntil;
            internal int Cycle;
        }

        private readonly Map map;
        private readonly PerformanceDiagnostics diagnostics;
        private readonly Dictionary<int, NpcTelescopeState> states = new Dictionary<int, NpcTelescopeState>();
        private readonly List<int> stale = new List<int>();
        private int nextPruneTick;

        internal TelescopeNpcController(Map map, PerformanceDiagnostics diagnostics)
        {
            this.map = map;
            this.diagnostics = diagnostics;
        }

        internal void ClearRuntime()
        {
            states.Clear();
            stale.Clear();
            nextPruneTick = 0;
        }

        private NpcTelescopeState StateFor(Pawn pawn, int now)
        {
            int id = pawn.thingIDNumber;
            if (!states.TryGetValue(id, out var state))
            {
                if (states.Count > 512) Prune(now, true);
                states[id] = state = new NpcTelescopeState();
            }
            return state;
        }

        private void Prune(int now, bool force = false)
        {
            if (!force && now < nextPruneTick) return;
            nextPruneTick = now + 600;
            stale.Clear();
            foreach (var pair in states)
                if (pair.Value.CooldownUntil > 0 && pair.Value.CooldownUntil <= now &&
                    pair.Value.Cycle > 0 && states.Count > 256)
                    stale.Add(pair.Key);
            for (int i = 0; i < stale.Count; i++) states.Remove(stale[i]);
        }

        internal void UpdatePawn(Pawn pawn, MedievalStealthSettings config, int now)
        {
            if (config == null || !config.Enabled || pawn == null || pawn.Map != map || !pawn.Spawned ||
                pawn.Dead || pawn.Downed || pawn.InMentalState || pawn.IsPrisoner ||
                pawn.RaceProps?.Humanlike != true || pawn.Faction == null ||
                pawn.Faction == Faction.OfPlayer || pawn.IsColonistPlayerControlled) return;
            if (!TelescopeUtility.HasTelescope(pawn)) return;
            diagnostics?.Add(PerfCounter.TelescopeNpcChecks);
            Prune(now);

            bool auto = config.TelescopeNpcAutoUse;
            Job current = pawn.CurJob;
            bool observing = current != null && current.def == MSFDefOf.MFSF_UseTelescope;
            bool autoJob = observing && current.count > 0;
            bool inCombat = pawn.Drafted || pawn.stances?.curStance is Stance_Busy ||
                (current != null && CombatContactLease.IsAttackJob(current.def?.defName));

            if (autoJob)
            {
                var state = StateFor(pawn, now);
                int duration = Mathf.Clamp(current.count, 120, 6000);
                if (!auto || inCombat || now - current.startTick >= duration ||
                    !TelescopeUtility.CanUseTelescope(pawn, config))
                    EndObservation(pawn, state, now, config);
                return;
            }
            // Player-ordered or non-telescope jobs are never replaced here.
            if (observing || !auto || inCombat) return;
            if (!TelescopeUtility.CanUseTelescope(pawn, config)) return;
            if (!TelescopeNpcPolicy.IsIdleJobName(pawn.CurJobDef?.defName)) return;
            var observationState = StateFor(pawn, now);
            if (observationState.CooldownUntil > now) return;
            if (!TelescopeNpcPolicy.CanStartObservation(auto, true, inCombat, false, false, false)) return;
            if (MSFDefOf.MFSF_UseTelescope == null) return;

            IntVec3 origin = pawn.Position;
            int baseX = pawn.Rotation.FacingCell.x, baseZ = pawn.Rotation.FacingCell.z;
            TelescopeNpcPolicy.RotateDirection(observationState.Cycle, baseX, baseZ,
                out int dirX, out int dirZ);
            IntVec3 center = map.Center;
            int distance = Mathf.Clamp(TelescopePolicy.ClampRadius(config.TelescopeRadius) * 3, 3, 18);
            TelescopeNpcPolicy.StaticAimCell(origin.x, origin.z, dirX, dirZ, center.x, center.z,
                map.Size.x, map.Size.z, distance, out int targetX, out int targetZ);
            IntVec3 target = new IntVec3(targetX, 0, targetZ);
            if (!TelescopeUtility.IsValidTarget(pawn, target, config))
            {
                observationState.CooldownUntil = now + 120;
                return;
            }
            Job job = JobMaker.MakeJob(MSFDefOf.MFSF_UseTelescope, target);
            job.count = Mathf.Clamp(config.TelescopeNpcObserveTicks, 120, 6000);
            job.playerForced = false;
            if (pawn.jobs != null && pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc))
            {
                observationState.Cycle++;
                diagnostics?.Add(PerfCounter.TelescopeNpcStarts);
            }
            else
            {
                observationState.CooldownUntil = now + 120;
            }
        }

        private void EndObservation(Pawn pawn, NpcTelescopeState state, int now,
            MedievalStealthSettings config)
        {
            if (pawn.CurJob != null && pawn.CurJob.def == MSFDefOf.MFSF_UseTelescope)
                pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced);
            state.CooldownUntil = now + Mathf.Clamp(config.TelescopeNpcCooldownTicks, 0, 60000);
            diagnostics?.Add(PerfCounter.TelescopeNpcStops);
        }
    }
}
