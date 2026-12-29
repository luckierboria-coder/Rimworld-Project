using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace MedievalStealth
{
    /// <summary>
    /// Experimental game adapter for the unified sight registry. Main-thread only.
    /// Experimental overlay reads the player grid; combat policy remains disabled.
    /// No original FogGrid, WorkGiver, reservation or path changes.
    /// </summary>
    public sealed class MSFSightMapComponent : MapComponent
    {
        private MapSightRegistry registry;
        private readonly PerformanceDiagnostics diagnostics = new PerformanceDiagnostics();
        // Temporary unattended diagnosis: capture phase timings and emit a
        // compact report to the game log every AutoPerfReportIntervalTicks.
        private const bool AutoPerfCapture = true;
        private const int AutoPerfReportIntervalTicks = 900;
        private readonly Dictionary<int, int> exposureMemo = new Dictionary<int, int>();
        private int exposureMemoTick = -1;
        private readonly MaskWorkBudget dirtyMaskWork = new MaskWorkBudget();
        private readonly MaskWorkBudget pawnMaskWork = new MaskWorkBudget();
        private readonly MaskWorkBudget facilityMaskWork = new MaskWorkBudget();

        internal PerformanceDiagnostics Diagnostics => diagnostics;
        internal string PerformanceReport(int now) => "map=" + map.uniqueID + " size=" + map.Size.x + "x" + map.Size.z +
            " sources=" + (registry?.SourceCount ?? 0) + " dirtyMasks=" + (registry?.PendingOpacityRefreshes ?? 0) +
            " pendingCells=" + (pendingCells?.Count ?? 0) + " observers=" + contactBooks.Count + " facilities=" + facilities.Count +
            " telescopes=" + telescopes.Count + "\n" + diagnostics.Report(now);
        internal void ResetPerformance(int now) => diagnostics.Reset(now);
        internal void SetPerformanceEnabled(bool enabled, int now) => diagnostics.SetEnabled(enabled, now);
        private MSFTacticalFogRenderer fogRenderer;
        private SharedTerrainView playerTerrain;
        private readonly List<FactionVisibilityGrid> alliedTerrainGrids = new();
        private LocalPawnIndex<Pawn> pawnIndex;
        private readonly List<Pawn> nearby = new List<Pawn>();
        private readonly Dictionary<int, ObserverContacts> contactBooks = new Dictionary<int, ObserverContacts>();
        private readonly FactionContactIndex factionContacts = new FactionContactIndex();
        private readonly WitnessHintCache witnessHints = new WitnessHintCache(2048);
        private readonly Dictionary<int, FactionShareCache> factionShareCaches = new Dictionary<int, FactionShareCache>();
        // Per-tick memo of target-only visibility factors (movement, light,
        // plants, size). Cover still depends on the observer origin and is
        // evaluated per pair. Cleared when state changes or the map resets.
        private readonly Dictionary<int, VisibilityMemo> visibilityMemo = new Dictionary<int, VisibilityMemo>();
        private struct VisibilityMemo
        {
            internal int Tick, X, Z;
            internal bool Sneaking, Moving;
            internal float Value;
        }
        private bool[] initialOpacity, initialHardOpacity;
        private int initCursor, pawnCursor, cleanupCursor, auditCursor;
        private string savedExploration;
        private byte[] restoreBits;
        private int explorationCursor;
        private bool explorationInitialized, explorationReady;
        private readonly List<Pawn> registered = new List<Pawn>();
        private readonly Dictionary<int, int> slots = new Dictionary<int, int>();
        private PendingOpacityQueue pendingCells;
        private PendingOpacityQueue PendingOpacity =>
            pendingCells ??= new PendingOpacityQueue(map.Size.x, map.Size.z);

        private bool HasPendingOpacity(IntVec3 origin, int radius) =>
            pendingCells != null && pendingCells.Overlaps(origin.x, origin.z, radius);

        private readonly NpcSneakController npcSneak;
        private readonly MSFNoiseController noise;
        private readonly MSFRaidNoticeController raidNotices;
        private readonly TelescopeNpcController telescopeNpc;

        // Telescope observers are explicit registry sources. Their geometry is
        // recomputed only on registration, target/origin/config change or when
        // opacity invalidation notifies them; no per-tick full-map scan.
        private sealed class TelescopeState
        {
            internal Pawn Pawn;
            internal int SourceId;
            internal IntVec3 Target;
            internal int GridFactionId;
            internal int BoundsX, BoundsZ, BoundsRadius;
            internal int OriginX, OriginZ, Radius;
            internal bool Penetrates;
            internal bool Registered, DirtyQueued;
            internal readonly List<int> Cells = new List<int>();
            internal readonly List<int> Region = new List<int>();
        }
        private readonly Dictionary<int, TelescopeState> telescopes = new Dictionary<int, TelescopeState>();
        private readonly Dictionary<int, int> telescopeSources = new Dictionary<int, int>();
        private readonly List<int> telescopeIds = new List<int>();
        private readonly Queue<int> telescopeDirty = new Queue<int>();
        private readonly Dictionary<int, int> telescopeCooldownUntil = new Dictionary<int, int>();
        private readonly List<int> telescopeOverlayRegion = new List<int>();
        private readonly List<IntVec3> telescopeOverlayCells = new List<IntVec3>();
        private int telescopeCursor;

        public MSFSightMapComponent(Map map) : base(map)
        {
            npcSneak = new NpcSneakController(map);
            noise = new MSFNoiseController(map);
            raidNotices = new MSFRaidNoticeController(map);
            telescopeNpc = new TelescopeNpcController(map, diagnostics);
        }

        internal bool TryQueueRaidNotice(List<int> members, string label, string text)
        {
            var config = MedievalStealthMod.Config;
            return Ready && config.ExperimentalDelayedRaidNotice &&
                raidNotices.TryQueue(members, label, text, Find.TickManager.TicksGame);
        }

        private void NotifyRaidContact(Pawn observer, Pawn target, int now, MedievalStealthSettings config)
        {
            if (!config.ExperimentalDelayedRaidNotice || Faction.OfPlayer == null ||
                !raidNotices.WaitingFor(target.thingIDNumber) || observer.Faction == null ||
                target.Faction == null || !target.Faction.HostileTo(Faction.OfPlayer)) return;
            bool sharedWitness = observer.Faction == Faction.OfPlayer ||
                (config.ShareVisionWithAllies &&
                    Faction.OfPlayer.RelationKindWith(observer.Faction) == FactionRelationKind.Ally);
            if (!sharedWitness || !IsContactConfirmed(observer, target)) return;
            raidNotices.Discover(target.thingIDNumber, true, true, target.Position, target.Faction.Name);
        }

        internal void RecordAttack(Pawn pawn, NoiseKind kind)
        {
            if (Ready) noise.Attack(pawn, kind, MedievalStealthMod.Config, Find.TickManager.TicksGame);
        }

        internal void RecordEnvironmentalNoise(IntVec3 cell, NoiseKind kind)
        {
            if (Ready) noise.Environmental(cell, kind, MedievalStealthMod.Config, Find.TickManager.TicksGame);
        }

        internal void RecordMeleeContact(Pawn victim, Pawn attacker)
        {
            var config = MedievalStealthMod.Config;
            if (!Ready || !config.ExperimentalMeleeContact || !CanObserve(victim) ||
                !CanBeDetected(attacker) || victim == attacker || !victim.HostileTo(attacker)) return;
            int dx = attacker.Position.x - victim.Position.x, dz = attacker.Position.z - victim.Position.z;
            int radius = Mathf.Clamp(config.MeleeContactRadius, 1, 8);
            if (!NoisePolicy.AllowsMeleeContact(dx, dz, radius, true, true, true, true, true) ||
                !GenSight.LineOfSight(victim.Position, attacker.Position, map)) return;
            int id = victim.thingIDNumber, faction = victim.Faction.loadID;
            int now = Find.TickManager.TicksGame;
            if (!contactBooks.TryGetValue(id, out var state) || state.FactionId != faction)
            {
                factionContacts.Remove(id);
                contactBooks[id] = state = new ObserverContacts { FactionId = faction };
            }
            if (!state.Book.ForceConfirm(attacker.thingIDNumber, Index(victim.Position),
                Index(attacker.Position), now, Mathf.Clamp(config.MaxContactsPerObserver, 1, 1024))) return;
            if (config.ExperimentalLostContactSearch)
                state.Search.Observe(attacker.thingIDNumber, Index(attacker.Position), now);
            state.MeleeAttackerId = attacker.thingIDNumber;
            state.MeleeContactExpiry = NoisePolicy.Expiry(now, config.MeleeContactTicks);
            if (!slots.ContainsKey(id))
            {
                slots.Add(id, registered.Count);
                registered.Add(victim);
            }
            PublishContacts(id, faction, state, now, Mathf.Clamp(config.ContactMaxGapTicks, 1, 3600));
            NotifyRaidContact(victim, attacker, now, config);
        }

        // Only an approximate historical sound cell; never a Pawn or confirmation.
        internal bool TryGetHeardCell(Pawn listener, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            return Ready && MedievalStealthMod.Config.ExperimentalHearing &&
                listener != null && listener.Spawned && listener.Map == map &&
                noise.TryHint(listener, Find.TickManager.TicksGame, out cell);
        }

        internal bool IsNpcSneaking(Pawn pawn) =>
            Ready && npcSneak.IsSneaking(pawn, MedievalStealthMod.Config);

        internal static MSFSightMapComponent Get(Map map) => map?.GetComponent<MSFSightMapComponent>();
        internal bool Ready => registry != null && explorationReady && InFogScope(MedievalStealthMod.Config.Enabled ? MedievalStealthMod.Config : null);
        internal int RegisteredPawnCount => registered.Count;
        internal long MaskBuildCount => registry?.MaskBuildCount ?? 0;

        // Input for the later renderer/target policy. Read only; never changes FogGrid.
        internal bool TryGetVisibility(Faction faction, IntVec3 cell, out bool visible, out bool explored)
        {
            visible = explored = false;
            if (!Ready || faction == null || !InBounds(cell)) return false;
            int index = Index(cell);
            if (registry.TryGetGrid(faction.loadID, out var grid))
            {
                visible = grid.IsVisible(index);
                explored = grid.IsExplored(index);
            }
            var config = MedievalStealthMod.Config;
            var sharing = SharingFactionIds(faction, config, Find.TickManager.TicksGame);
            for (int i = 0; !visible && i < sharing.Count; i++)
            {
                int sourceId = sharing[i];
                if (sourceId == faction.loadID || !CanShareFrom(faction, sourceId, config)) continue;
                if (registry.TryGetGrid(sourceId, out var ally) && ally.IsVisible(index))
                    visible = true;
            }
            // Private telescope grid is always readable by its owning faction.
            if (!visible && registry.TryGetGrid(TelescopePolicy.TelescopeFactionId(faction.loadID), out var ownTelescope) &&
                ownTelescope.IsVisible(index))
                visible = true;
            if (visible && faction == Faction.OfPlayer)
            {
                registry.GridFor(faction.loadID).MarkExplored(index);
                explored = true;
            }
            return true;
        }

        internal void NotifyOpacityChanged(IntVec3 cell)
        {
            // During initial scan queue changes only for cells already read.
            if (!MedievalStealthMod.Config.Enabled || !InBounds(cell)) return;
            if (registry == null && (initialOpacity == null || Index(cell) >= initCursor)) return;
            int index = Index(cell);
            PendingOpacity.Enqueue(index);
        }

        internal void WithdrawPawn(Pawn pawn)
        {
            if (pawn == null) return;
            int id = pawn.thingIDNumber;
            npcSneak.RemovePawn(pawn);
            noise.Remove(pawn);
            registry?.Remove(id);
            WithdrawTelescope(pawn);
            pawnIndex?.Remove(id);
            RemoveContacts(id);
            if (slots.TryGetValue(id, out int index)) RemoveSlot(index);
        }

        internal void NotifyTelescopeObserving(Pawn pawn, IntVec3 target)
        {
            if (!Ready || pawn == null || pawn.Map != map || !InBounds(target)) return;
            int id = pawn.thingIDNumber;
            if (!telescopes.TryGetValue(id, out var state))
            {
                state = new TelescopeState { Pawn = pawn, SourceId = TelescopePolicy.SourceIdForPawn(id), Target = target };
                telescopes.Add(id, state);
                telescopeIds.Add(id);
                telescopeSources[state.SourceId] = id;
                MarkTelescopeDirty(id);
            }
            else if (state.Pawn != pawn || state.Target != target)
            {
                state.Pawn = pawn;
                state.Target = target;
                MarkTelescopeDirty(id);
            }
        }

        internal void WithdrawTelescope(Pawn pawn)
        {
            if (pawn == null) return;
            int id = pawn.thingIDNumber;
            if (!telescopes.TryGetValue(id, out var state)) return;
            if (state.Registered) registry?.Remove(state.SourceId);
            telescopeSources.Remove(state.SourceId);
            telescopes.Remove(id);
            int index = telescopeIds.IndexOf(id);
            if (index >= 0)
            {
                telescopeIds.RemoveAt(index);
                if (index < telescopeCursor) telescopeCursor--;
            }
            int cooldown = Mathf.Clamp(MedievalStealthMod.Config.TelescopeCooldownTicks, 0, 60000);
            if (cooldown > 0)
            {
                if (telescopeCooldownUntil.Count > 512) telescopeCooldownUntil.Clear();
                telescopeCooldownUntil[id] = TelescopePolicy.CooldownUntil(Find.TickManager.TicksGame, cooldown);
            }
        }

        internal bool TelescopeOnCooldown(Pawn pawn, out int ticksLeft)
        {
            ticksLeft = 0;
            if (pawn == null || telescopeCooldownUntil.Count == 0) return false;
            if (!telescopeCooldownUntil.TryGetValue(pawn.thingIDNumber, out int until)) return false;
            int now = Find.TickManager.TicksGame;
            if (now >= until)
            {
                telescopeCooldownUntil.Remove(pawn.thingIDNumber);
                return false;
            }
            ticksLeft = until - now;
            return true;
        }

        internal bool IsTelescopeObserving(Pawn pawn) =>
            pawn != null && telescopes.ContainsKey(pawn.thingIDNumber);

        internal bool TryGetTelescopeTarget(Pawn pawn, out IntVec3 target)
        {
            target = IntVec3.Invalid;
            if (pawn == null || pawn.Map != map) return false;
            if (telescopes.TryGetValue(pawn.thingIDNumber, out var state))
            {
                target = state.Target;
                return true;
            }
            Job job = pawn.CurJob;
            if (job != null && job.def == MSFDefOf.MFSF_UseTelescope && job.targetA.IsValid && job.targetA.Cell.IsValid &&
                InBounds(job.targetA.Cell))
            {
                target = job.targetA.Cell;
                return true;
            }
            return false;
        }

        private void MarkTelescopeDirty(int id)
        {
            if (!telescopes.TryGetValue(id, out var state) || state.DirtyQueued) return;
            state.DirtyQueued = true;
            telescopeDirty.Enqueue(id);
        }

        // Called by MapSightRegistry when an opacity cell inside a telescope
        // source's bounds changes. Only flags the observer; recomputation runs
        // in the bounded map-tick lane (same tick when budget allows).
        private void NotifyTelescopeSourceInvalidated(int sourceId)
        {
            if (telescopeSources.TryGetValue(sourceId, out int pawnId))
                MarkTelescopeDirty(pawnId);
        }

        private bool TelescopeShared(MedievalStealthSettings config) =>
            config.ShareVisionWithAllies && config.TelescopeShareWithAllies;

        private bool TelescopeValid(TelescopeState state, MedievalStealthSettings config)
        {
            var pawn = state.Pawn;
            return Ready && pawn != null && pawn.Spawned && pawn.Map == map && !pawn.Dead &&
                !pawn.Downed && pawn.Faction != null && InBounds(pawn.Position) &&
                InBounds(state.Target) && CanObserve(pawn) &&
                TelescopeUtility.CanUseTelescope(pawn, config) &&
                pawn.CurJob != null && pawn.CurJob.def == MSFDefOf.MFSF_UseTelescope;
        }

        private bool TelescopeNeedsEvaluation(TelescopeState state, MedievalStealthSettings config)
        {
            var pawn = state.Pawn;
            int radius = TelescopePolicy.ClampRadius(config.TelescopeRadius);
            bool penetrating = TelescopeUtility.IsElevatedLookout(pawn, config);
            int gridFaction = TelescopeShared(config) ? pawn.Faction.loadID : TelescopePolicy.TelescopeFactionId(pawn.Faction.loadID);
            return !state.Registered || state.Radius != radius || state.Penetrates != penetrating ||
                state.GridFactionId != gridFaction || state.OriginX != pawn.Position.x ||
                state.OriginZ != pawn.Position.z;
        }

        private void EvaluateTelescope(TelescopeState state, MedievalStealthSettings config)
        {
            var pawn = state.Pawn;
            var origin = pawn.Position;
            var target = state.Target;
            int radius = TelescopePolicy.ClampRadius(config.TelescopeRadius);
            bool penetrating = TelescopeUtility.IsElevatedLookout(pawn, config);
            int gridFaction = TelescopeShared(config) ? pawn.Faction.loadID : TelescopePolicy.TelescopeFactionId(pawn.Faction.loadID);
            bool[] blocked = penetrating ? registry.HardOpacity : registry.OrdinaryOpacity;
            TelescopePolicy.ComputeVisibleCells(map.Size.x, map.Size.z, origin.x, origin.z,
                target.x, target.z, radius, blocked, penetrating, state.Cells, state.Region);
            // Bounds square covering both observer origin and observed region.
            int minX = Math.Min(origin.x, target.x - radius), maxX = Math.Max(origin.x, target.x + radius);
            int minZ = Math.Min(origin.z, target.z - radius), maxZ = Math.Max(origin.z, target.z + radius);
            int bx = (minX + maxX) / 2, bz = (minZ + maxZ) / 2;
            int bRadius = Math.Min(SightMaskBuilder.MaxRadius, Math.Max((maxX - minX + 1) / 2 + 1, (maxZ - minZ + 1) / 2 + 1));
            registry.UpsertCells(state.SourceId, gridFaction, bx, bz, bRadius, penetrating, state.Cells);
            state.Registered = true;
            state.GridFactionId = gridFaction;
            state.BoundsX = bx; state.BoundsZ = bz; state.BoundsRadius = bRadius;
            state.OriginX = origin.x; state.OriginZ = origin.z;
            state.Radius = radius;
            state.Penetrates = penetrating;
            diagnostics.Add(PerfCounter.TelescopeMaskBuilds);
        }

        private void UpdateTelescopes(MedievalStealthSettings config)
        {
            if (telescopes.Count == 0 && telescopeDirty.Count == 0) return;
            using var timing = diagnostics.Measure(PerfPhase.TelescopeUpdate);
            int budget = Mathf.Clamp(config.TelescopeChecksPerTick, 1, 32);
            int processed = 0;
            while (processed < budget && telescopeDirty.Count > 0)
            {
                int id = telescopeDirty.Dequeue();
                if (!telescopes.TryGetValue(id, out var state)) continue;
                state.DirtyQueued = false;
                diagnostics.Add(PerfCounter.TelescopeUpdates);
                if (!TelescopeValid(state, config))
                {
                    RemoveTelescopeState(id);
                    continue;
                }
                EvaluateTelescope(state, config);
                processed++;
            }
            int checks = Math.Min(telescopeIds.Count, Mathf.Max(1, budget - processed));
            for (int i = 0; i < checks && telescopeIds.Count > 0; i++)
            {
                if (telescopeCursor >= telescopeIds.Count) telescopeCursor = 0;
                int id = telescopeIds[telescopeCursor++];
                diagnostics.Add(PerfCounter.TelescopeChecks);
                var state = telescopes[id];
                if (!TelescopeValid(state, config))
                {
                    RemoveTelescopeState(id);
                    continue;
                }
                if (TelescopeNeedsEvaluation(state, config))
                {
                    diagnostics.Add(PerfCounter.TelescopeUpdates);
                    EvaluateTelescope(state, config);
                }
            }
        }

        private void RemoveTelescopeState(int id)
        {
            if (!telescopes.TryGetValue(id, out var state)) return;
            if (state.Registered) registry?.Remove(state.SourceId);
            telescopeSources.Remove(state.SourceId);
            telescopes.Remove(id);
            int index = telescopeIds.IndexOf(id);
            if (index >= 0)
            {
                telescopeIds.RemoveAt(index);
                if (index < telescopeCursor) telescopeCursor--;
            }
        }

        private void DrawTelescopeSelection(MedievalStealthSettings config)
        {
            var selected = Find.Selector?.SelectedObjectsListForReading;
            if (selected == null) return;
            for (int i = 0; i < selected.Count; i++)
            {
                if (selected[i] is not Pawn pawn || pawn.Map != map || !InBounds(pawn.Position)) continue;
                if (!TryGetTelescopeTarget(pawn, out var target) || !InBounds(target)) continue;
                int radius = TelescopePolicy.ClampRadius(config.TelescopeRadius);
                TelescopePolicy.CollectRegionCells(map.Size.x, map.Size.z, target.x, target.z, radius,
                    telescopeOverlayRegion);
                telescopeOverlayCells.Clear();
                for (int c = 0; c < telescopeOverlayRegion.Count; c++)
                    telescopeOverlayCells.Add(map.cellIndices.IndexToCell(telescopeOverlayRegion[c]));
                GenDraw.DrawFieldEdges(telescopeOverlayCells, new Color(0.45f, 0.85f, 1f, 0.85f));
                GenDraw.DrawLineBetween(
                    pawn.Position.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                    target.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays),
                    SimpleColor.Cyan, 0.18f);
            }
        }

        // Shared facility adapter. The building supplies operating eligibility
        // and the sensing multiplier; normal weapon LOS remains untouched.
        private sealed class FacilityContactState
        {
            internal Thing Source;
            internal Func<bool> Operational;
            internal int FactionId, Radius, LastSample = -1;
            internal LocalPawnIndex<Pawn>.QueryCursor CandidateCursor;
            internal bool Penetrates;
            internal float Efficiency;
            internal bool AlarmEnabled;
            internal int AlarmCooldown;
            internal readonly ContactBook Book = new ContactBook();
            internal readonly HashSet<int> Confirmed = new HashSet<int>();
        }
        private readonly Dictionary<int, FacilityContactState> facilities = new Dictionary<int, FacilityContactState>();
        private readonly List<int> facilityIds = new List<int>();
        private readonly List<Pawn> facilityNearby = new List<Pawn>();
        private int facilityCursor;
        private int appliedPerceptionRevision = MedievalStealthMod.PerceptionRevision;
        private readonly FacilityAlarmPolicy facilityAlarmPolicy = new FacilityAlarmPolicy();
        private Dictionary<string, int> facilityAlarmGroups = new Dictionary<string, int>();
        private int facilityAlarmNextAllowed;

        private bool FacilityActive(FacilityContactState state)
        {
            var source = state.Source;
            return Ready && source != null && source.Spawned && source.Map == map &&
                source.Faction != null && source.Faction.loadID == state.FactionId &&
                InBounds(source.Position) && state.Operational != null && state.Operational();
        }

        // Called from a building lifecycle adapter; no per-building full-map scan.
        internal bool RegisterSensingFacility(Thing source, int radius, bool penetrateWalls,
            float efficiency, Func<bool> operational, bool alarmEnabled = false, int alarmCooldown = 6000)
        {
            if (!Ready || source == null || !source.Spawned || source.Map != map ||
                source.Faction == null || operational == null || !operational() ||
                !InBounds(source.Position)) return false;
            int id = source.thingIDNumber;
            radius = Mathf.Clamp(radius, 1, 128);
            if (!facilities.TryGetValue(id, out var state) || state.FactionId != source.Faction.loadID)
            {
                factionContacts.Remove(id);
                registry.Remove(id); // withdraw previous ownership before deferred registration
                if (state == null) facilityIds.Add(id);
                facilities[id] = state = new FacilityContactState { Source = source, FactionId = source.Faction.loadID };
            }
            state.Operational = operational;
            state.AlarmEnabled = alarmEnabled;
            state.AlarmCooldown = alarmCooldown;
            state.Radius = radius;
            state.Penetrates = penetrateWalls;
            state.Efficiency = float.IsFinite(efficiency) ? Mathf.Clamp(efficiency, 0f, 10f) : 1f;
            // Lifecycle callbacks enroll the source only. All geometry builds
            // occur in the map tick's bounded facility lane.
            return true;
        }

        private bool FacilitySees(FacilityContactState state, Pawn target)
        {
            if (!FacilityActive(state) || !CanBeDetected(target) || target.Faction == state.Source.Faction) return false;
            var origin = state.Source.Position;
            var cell = target.Position;
            if (state.Penetrates && (CellIsHardOpaque(origin) || CellIsHardOpaque(cell))) return false;
            // During queued geometry changes fail closed rather than exposing a
            // stale facility mask. No additional per-target raycasting.
            return !HasPendingOpacity(origin, state.Radius) &&
                registry.HasCurrentMask(state.Source.thingIDNumber, state.FactionId, origin.x, origin.z,
                    state.Radius, state.Penetrates) &&
                registry.SourceSees(state.Source.thingIDNumber, origin.x, origin.z, -1, Index(cell));
        }

        private void NotifyFacilityAlarm(FacilityContactState state, Pawn target, int now, MedievalStealthSettings config)
        {
            if (!state.AlarmEnabled || !FacilityActive(state) ||
                Faction.OfPlayer == null || target.Faction == null ||
                !target.Faction.HostileTo(Faction.OfPlayer)) return;
            var faction = state.Source.Faction;
            bool shared = faction == Faction.OfPlayer ||
                (config.ShareVisionWithAllies &&
                    Faction.OfPlayer.RelationKindWith(faction) == FactionRelationKind.Ally);
            if (!shared) return;
            // Group by the original Lord where available; faction-level
            // fallback is deliberately conservative when no group is known.
            int lord = target.GetLord()?.loadID ?? -1;
            string group = FacilityAlarmPolicy.GroupKey(target.Faction.loadID, lord);
            if (!facilityAlarmPolicy.TryClaim(facilityAlarmGroups, group, now,
                state.AlarmCooldown, config.FacilityAlarmIntervalTicks, ref facilityAlarmNextAllowed)) return;
            var cell = target.Position;
            Messages.Message("MFSF_FacilityHostileAlarm".Translate(state.Source.LabelCap, target.Faction.Name),
                new LookTargets(new TargetInfo(cell, map)), MessageTypeDefOf.ThreatSmall, false);
        }

        private void UpdateFacilities(MedievalStealthSettings config, int now)
        {
            using var timing = diagnostics.Measure(PerfPhase.FacilityUpdate);
            int checks = Math.Min(facilityIds.Count, Mathf.Clamp(config.FacilityChecksPerTick, 1, 32));
            for (int i = 0; i < checks && facilityIds.Count > 0; i++)
            {
                if (facilityCursor >= facilityIds.Count) facilityCursor = 0;
                diagnostics.Add(PerfCounter.FacilityChecks);
                int id = facilityIds[facilityCursor++];
                var state = facilities[id];
                if (!FacilityActive(state))
                {
                    RemoveSensingFacility(id);
                    continue;
                }
                var source = state.Source;
                if (!UpsertFacility(source, state.Radius, state.Penetrates))
                {
                    // Resume this deferred facility first on the next tick.
                    facilityCursor--;
                    break;
                }
                if (state.LastSample >= 0 && (long)now - state.LastSample < Mathf.Clamp(config.UpdateIntervalTicks, 1, 600))
                    continue;
                if (HasPendingOpacity(source.Position, state.Radius))
                {
                    diagnostics.Add(PerfCounter.OpacityContactDeferrals);
                    continue;
                }
                state.LastSample = now;
                int maxAge = Mathf.Clamp(config.ContactMaxGapTicks, 1, 3600);
                int maxContacts = Mathf.Clamp(config.MaxContactsPerObserver, 1, 1024);
                state.Book.Prune(now, Mathf.Clamp(config.KnowledgeMemoryTicks, 0, 60000), maxAge);
                var origin = source.Position;
                int originIndex = Index(origin);
                float decay = float.IsFinite(config.DetectionDecayPerSecond)
                    ? Mathf.Max(0f, config.DetectionDecayPerSecond) : 0f;
                // Facility-level geometry checks are identical for every target
                // in this sample: evaluate once instead of once per candidate.
                bool originBlocked = state.Penetrates && CellIsHardOpaque(origin);
                bool geometryFresh = !originBlocked && registry.HasCurrentMask(id, state.FactionId,
                    origin.x, origin.z, state.Radius, state.Penetrates);
                int examined = pawnIndex.QueryRotating(origin.x, origin.z, state.Radius,
                    Mathf.Clamp(config.FacilityCandidatesPerCheck, 1, 1024), 128,
                    Mathf.Clamp(config.ContactCandidatesPerUpdate, 1, 256),
                    ref state.CandidateCursor, facilityNearby, out int bucketVisits);
                diagnostics.Add(PerfCounter.FacilityIndexEntriesExamined, examined);
                diagnostics.Add(PerfCounter.FacilityIndexBucketsVisited, bucketVisits);
                diagnostics.Add(PerfCounter.FacilityCandidatesReturned, facilityNearby.Count);
                diagnostics.Add(PerfCounter.FacilityPairsExamined, facilityNearby.Count);
                for (int j = 0; j < facilityNearby.Count; j++)
                {
                    var target = facilityNearby[j];
                    if (!CanBeDetected(target) || target.Faction == source.Faction) continue;
                    float rate = 0f;
                    if (geometryFresh && !(state.Penetrates && CellIsHardOpaque(target.Position)) &&
                        registry.SourceSees(id, origin.x, origin.z, -1, Index(target.Position)))
                    {
                        // Detection time inside a live sight source does not depend on distance.
                        rate = DetectionRate(target, origin, config, now, state.Efficiency);
                    }
                    bool wasConfirmed = state.Book.HasRecentConfirmation(target.thingIDNumber, now, maxAge);
                    int maxExposureTicks = rate > 0f ? MaxDetectionExposureTicks(config, target.Position) : 0;
                    state.Book.Sample(target.thingIDNumber, originIndex, Index(target.Position), now,
                        float.IsFinite(rate) ? Mathf.Max(0f, rate) : 0f, decay,
                        maxAge, maxContacts, maxExposureTicks);
                    bool confirmed = rate > 0f && state.Book.HasRecentConfirmation(target.thingIDNumber, now, maxAge);
                    if (confirmed && !wasConfirmed) NotifyFacilityAlarm(state, target, now, config);
                    if (confirmed &&
                        config.ExperimentalDelayedRaidNotice && Faction.OfPlayer != null &&
                        target.Faction != null && target.Faction.HostileTo(Faction.OfPlayer) &&
                        raidNotices.WaitingFor(target.thingIDNumber))
                    {
                        bool shared = source.Faction == Faction.OfPlayer ||
                            (config.ShareVisionWithAllies && Faction.OfPlayer.RelationKindWith(source.Faction) == FactionRelationKind.Ally);
                        if (shared) raidNotices.Discover(target.thingIDNumber, true, true, target.Position, target.Faction.Name);
                    }
                }
                state.Book.CollectRecentConfirmations(now, maxAge, state.Confirmed);
                factionContacts.Replace(id, state.FactionId, state.Confirmed);
            }
        }

        private void RemoveSensingFacility(int id)
        {
            registry?.Remove(id);
            factionContacts.Remove(id);
            if (!facilities.Remove(id)) return;
            int index = facilityIds.IndexOf(id);
            if (index < 0) return;
            facilityIds.RemoveAt(index);
            if (index < facilityCursor) facilityCursor--;
        }

        // Geometry registration is deliberately separate from the detection state.
        private bool UpsertFacility(Thing facility, int radius, bool penetrateWalls)
        {
            if (!Ready || facility == null || !facility.Spawned || facility.Map != map ||
                facility.Faction == null || !InBounds(facility.Position)) return false;
            var p = facility.Position;
            return registry.TryUpsert(facility.thingIDNumber, facility.Faction.loadID, p.x, p.z,
                Mathf.Clamp(radius, 0, SightMaskBuilder.MaxRadius), penetrateWalls, facilityMaskWork);
        }

        internal void WithdrawFacility(Thing facility)
        {
            if (facility != null) RemoveSensingFacility(facility.thingIDNumber);
        }

        public override void MapComponentUpdate()
        {
            diagnostics.SetEnabled(AutoPerfCapture || MedievalStealthMod.Config.PerformanceDiagnosticsEnabled,
                Find.TickManager.TicksGame);
            diagnostics.AddFrame(Time.unscaledDeltaTime);
            using var timing = diagnostics.Measure(PerfPhase.MapFrame);
            PawnPresentationPolicy.ReconcileSelection(map);
            var config = MedievalStealthMod.Config;
            if (config.Enabled && Find.CurrentMap == map && (config.TelescopeRadius > 0))
                DrawTelescopeSelection(config);
            if (!Ready || !config.ExperimentalFogOverlay)
            {
                ReleaseFogRenderer();
                return;
            }
            if (Find.CurrentMap != map || Faction.OfPlayer == null) return;
            RefreshPlayerTerrain(config);
            if (playerTerrain == null) return;
            fogRenderer ??= new MSFTacticalFogRenderer(map);
            using (diagnostics.Measure(PerfPhase.FogUpdate))
                fogRenderer.Update(playerTerrain, (byte)Mathf.Clamp(config.KnownFogAlpha, 0, 255),
                    Mathf.Clamp(config.FogDirtyCellsPerFrame, 1, 8192),
                    Mathf.Clamp(config.FogChunksPerFrame, 1, 32));
            using (diagnostics.Measure(PerfPhase.FogDraw)) fogRenderer.Draw();
        }

        private void RefreshPlayerTerrain(MedievalStealthSettings config)
        {
            var player = Faction.OfPlayer;
            if (!Ready || player == null) return;
            var owner = registry.GridFor(player.loadID);
            if (playerTerrain == null || playerTerrain.Owner != owner)
                playerTerrain = new SharedTerrainView(owner);
            alliedTerrainGrids.Clear();
            var sharing = SharingFactionIds(player, config, Find.TickManager.TicksGame);
            for (int i = 0; i < sharing.Count; i++)
            {
                int sourceId = sharing[i];
                if (sourceId != player.loadID && CanShareFrom(player, sourceId, config) &&
                    registry.TryGetGrid(sourceId, out var ally))
                    alliedTerrainGrids.Add(ally);
            }
            // Private telescope masks (ally sharing disabled for telescopes)
            // still contribute to the owner's fog and remembered exploration.
            if (!TelescopeShared(config) &&
                registry.TryGetGrid(TelescopePolicy.TelescopeFactionId(player.loadID), out var ownTelescope) &&
                !alliedTerrainGrids.Contains(ownTelescope))
                alliedTerrainGrids.Add(ownTelescope);
            playerTerrain.SetAllies(alliedTerrainGrids);
        }

        private void RememberAlliedMask(int sourceId, FactionVisibilityGrid grid, List<int> cells)
        {
            var player = Faction.OfPlayer;
            var config = MedievalStealthMod.Config;
            if (player == null || playerTerrain == null || sourceId == player.loadID) return;
            if (sourceId == TelescopePolicy.TelescopeFactionId(player.loadID))
            {
                if (!alliedTerrainGrids.Contains(grid)) RefreshPlayerTerrain(config);
                playerTerrain.RememberMask(grid, cells);
                return;
            }
            if (!CanShareFrom(player, sourceId, config)) return;
            // A new allied faction grid may have been created during this tick.
            // Refresh membership before remembering its first visible mask.
            if (!alliedTerrainGrids.Contains(grid)) RefreshPlayerTerrain(config);
            playerTerrain.RememberMask(grid, cells);
        }

        public override void MapRemoved()
        {
            ResetTransient();
            PawnPresentationPolicy.Clear();
            facilityAlarmGroups.Clear();
            base.MapRemoved();
        }

        private void ReleaseFogRenderer()
        {
            fogRenderer?.Dispose();
            fogRenderer = null;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) CaptureExploration();
            Scribe_Values.Look(ref savedExploration, "MFSF_exploration_v1", null);
            npcSneak.ExposeData();
            raidNotices.ExposeData();
            Scribe_Collections.Look(ref facilityAlarmGroups, "MFSF_facilityAlarmGroups_v1", LookMode.Value, LookMode.Value);
            Scribe_Values.Look(ref facilityAlarmNextAllowed, "MFSF_facilityAlarmNextAllowed", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                facilityAlarmGroups ??= new Dictionary<string, int>();
        }

        private void CaptureExploration()
        {
            if (!explorationReady || registry == null || Faction.OfPlayer == null ||
                !registry.TryGetGrid(Faction.OfPlayer.loadID, out var grid)) return;
            savedExploration = map.Size.x + "x" + map.Size.z + ":" +
                Convert.ToBase64String(grid.ExportExploration());
        }

        private void RestoreExplorationSlice(int budget, bool seedVanilla)
        {
            if (explorationReady || Faction.OfPlayer == null) return;
            var grid = registry.GridFor(Faction.OfPlayer.loadID);
            if (!explorationInitialized)
            {
                explorationInitialized = true;
                string prefix = map.Size.x + "x" + map.Size.z + ":";
                if (!string.IsNullOrEmpty(savedExploration))
                {
                    try
                    {
                        int encodedLength = ((grid.ExplorationByteCount + 2) / 3) * 4;
                        if (!savedExploration.StartsWith(prefix, StringComparison.Ordinal) ||
                            savedExploration.Length != prefix.Length + encodedLength)
                            throw new FormatException("Dimensions or length mismatch.");
                        restoreBits = Convert.FromBase64String(savedExploration.Substring(prefix.Length));
                        if (restoreBits.Length != grid.ExplorationByteCount)
                            throw new FormatException("Bitset size mismatch.");
                    }
                    catch (FormatException)
                    {
                        restoreBits = null;
                        Log.Warning("[MFSF] Exploration snapshot could not be restored; using configured initialization.");
                    }
                }
                if (restoreBits == null && !seedVanilla)
                {
                    explorationReady = true;
                    return;
                }
            }

            int count = Math.Min(budget, grid.CellCount - explorationCursor);
            if (restoreBits != null)
                grid.ImportExplorationRange(restoreBits, explorationCursor, count);
            else
            {
                for (int i = explorationCursor, end = explorationCursor + count; i < end; i++)
                    if (!Cell(i).Fogged(map)) grid.MarkExplored(i);
            }
            explorationCursor += count;
            if (explorationCursor >= grid.CellCount)
            {
                explorationReady = true;
                restoreBits = null;
            }
        }

        public override void MapComponentTick()
        {
            var config = MedievalStealthMod.Config;
            diagnostics.SetEnabled(AutoPerfCapture || config.PerformanceDiagnosticsEnabled,
                Find.TickManager.TicksGame);
            using var totalTiming = diagnostics.Measure(PerfPhase.MapTick);
            if (appliedPerceptionRevision != MedievalStealthMod.PerceptionRevision)
            {
                // Preserve explored cells, pending raid notices and alarm
                // cooldowns. Rebuild geometry and contacts using existing tick budgets.
                ResetTransient();
                appliedPerceptionRevision = MedievalStealthMod.PerceptionRevision;
            }
            raidNotices.Tick(config, config.Enabled && config.ExperimentalDelayedRaidNotice && InFogScope(config),
                Find.TickManager.TicksGame);
            if (!config.Enabled || !config.ExperimentalSneak || !config.ExperimentalNpcSneak)
                npcSneak.ClearRuntime();
            if (!config.Enabled || !InFogScope(config))
            {
                if (registry != null || initialOpacity != null) ResetTransient();
                return;
            }
            if (registry == null)
            {
                using (diagnostics.Measure(PerfPhase.Initialization))
                    InitializeSlice(Mathf.Clamp(config.OpacityInitCellsPerTick, 32, 4096));
                if (registry == null) return;
            }

            if (!explorationReady)
            {
                using (diagnostics.Measure(PerfPhase.Initialization))
                    RestoreExplorationSlice(Mathf.Clamp(config.OpacityInitCellsPerTick, 32, 4096),
                        config.PreserveVanillaExploration);
                if (!explorationReady) return;
            }

            RefreshPlayerTerrain(config);
            if (playerTerrain != null)
                diagnostics.Add(PerfCounter.AlliedExplorationCellsExamined,
                    playerTerrain.ImportVisible(Mathf.Clamp(config.OpacityInitCellsPerTick, 32, 4096)));
            int maskLimit = Mathf.Clamp(config.MaskWorkUnitsPerLane, 4096, 262144);
            dirtyMaskWork.Reset(maskLimit);
            pawnMaskWork.Reset(maskLimit);
            facilityMaskWork.Reset(maskLimit);
            int opacityBudget = Mathf.Clamp(config.OpacityChangesPerTick, 1, 512);
            using (diagnostics.Measure(PerfPhase.OpacityDrainAudit))
            {
                DrainChangedCells(opacityBudget);
                // Bounded fallback for missed third-party lifecycle hooks.
                AuditSlice(Mathf.Clamp(config.OpacityAuditCellsPerTick, 0, 256));
            }
            using (diagnostics.Measure(PerfPhase.DirtyMaskRefresh))
                diagnostics.Add(PerfCounter.DirtyMasksRefreshed,
                    registry.RefreshDirty(Mathf.Clamp(config.OpacitySourceRefreshPerTick, 1, 32), dirtyMaskWork));

            // Do not enumerate every Pawn on every tick. Bound examinations and
            // mask rebuilds. Existing saves bootstrap from the live map pawn list.
            var pawns = map.mapPawns.AllPawnsSpawned;
            int checks = Math.Min(pawns.Count, Mathf.Clamp(config.SightPawnChecksPerTick, 1, 64));
            using (diagnostics.Measure(PerfPhase.PawnSampling))
            for (int i = 0; i < checks && pawns.Count > 0; i++)
            {
                diagnostics.Add(PerfCounter.PawnChecks);
                if (pawnCursor >= pawns.Count) pawnCursor = 0;
                Pawn pawn = pawns[pawnCursor++];
                if (!CanBeDetected(pawn))
                {
                    WithdrawPawn(pawn);
                    continue;
                }
                var p = pawn.Position;
                int id = pawn.thingIDNumber;
                // Index every spawned Pawn as a possible target, including
                // factionless wildlife. Only faction-bearing capable Pawns
                // become observers and publish contacts.
                pawnIndex.Upsert(id, p.x, p.z, pawn);
                npcSneak.UpdatePawn(pawn, config, Find.TickManager.TicksGame);
                noise.SamplePawn(pawn, config, Find.TickManager.TicksGame);
                if (pawn.Faction == null)
                {
                    if (slots.TryGetValue(id, out int oldSlot)) RemoveSlot(oldSlot);
                    registry.Remove(id);
                    RemoveContacts(id);
                    continue;
                }
                if (!slots.ContainsKey(id))
                {
                    slots.Add(id, registered.Count);
                    registered.Add(pawn);
                }
                if (!CanObserve(pawn))
                {
                    registry.Remove(id);
                    RemoveContacts(id);
                    continue;
                }
                int radius = Mathf.Clamp(Mathf.CeilToInt(MSFPerception.ViewRange(pawn, config)), 0, 128);
                int sector = FacingSector(pawn);
                if (!registry.TryUpsert(id, pawn.Faction.loadID, p.x, p.z, radius, false,
                    pawnMaskWork, sector, Mathf.Clamp(config.ViewHalfAngle, 0, 180),
                    Mathf.Clamp(config.CloseSightRadius, 0, radius)))
                {
                    // No false negative detection sample from a deferred mask.
                    // Resume the same Pawn instead of skipping it each tick.
                    pawnCursor--;
                    break;
                }
                UpdateContacts(pawn, radius, sector, config);
                CheckExistingAttack(pawn, config, Find.TickManager.TicksGame);
                telescopeNpc.UpdatePawn(pawn, config, Find.TickManager.TicksGame);
            }

            using (diagnostics.Measure(PerfPhase.NoiseDrain))
                noise.Drain(pawnIndex, config, Find.TickManager.TicksGame);
            UpdateFacilities(config, Find.TickManager.TicksGame);
            UpdateTelescopes(config);

            // A bounded reconciliation catches despawns and invalid references
            // even if a third-party lifecycle hook was missed.
            int cleanup = Math.Min(registered.Count, Mathf.Clamp(config.SightCleanupPerTick, 1, 64));
            using (diagnostics.Measure(PerfPhase.Cleanup))
            for (int i = 0; i < cleanup && registered.Count > 0; i++)
            {
                if (cleanupCursor >= registered.Count) cleanupCursor = 0;
                Pawn pawn = registered[cleanupCursor];
                if (!CanBeDetected(pawn)) WithdrawPawn(pawn);
                else if (!CanObserve(pawn))
                {
                    registry.Remove(pawn.thingIDNumber);
                    RemoveContacts(pawn.thingIDNumber);
                    if (slots.TryGetValue(pawn.thingIDNumber, out int oldSlot)) RemoveSlot(oldSlot);
                }
                else cleanupCursor++;
            }
            LogAutoPerformance(Find.TickManager.TicksGame);
        }

        private void LogAutoPerformance(int now)
        {
            if (!diagnostics.TryTakeAutoReport(now, AutoPerfReportIntervalTicks, out string report)) return;
            Log.Message("[MFSF][perf] map=" + map.uniqueID + " size=" + map.Size.x + "x" + map.Size.z +
                " sources=" + (registry?.SourceCount ?? 0) + " observers=" + contactBooks.Count +
                " facilities=" + facilities.Count + " telescopes=" + telescopes.Count +
                " pawns=" + (map.mapPawns?.AllPawnsSpawned?.Count ?? 0) +
                " fogPending=" + (fogRenderer?.PendingChunks ?? 0) +
                " dirtyCells=" + (playerTerrain?.Owner.PendingDirty ?? 0) + "\n" + report);
        }

        internal bool InFogScope(MedievalStealthSettings config)
        {
            if (config == null || !config.Enabled) return false;
            FogMapKind kind;
            if (map.IsPlayerHome) kind = FogMapKind.PlayerHome;
            else if (map.Parent is Settlement settlement)
            {
                var player = Faction.OfPlayer;
                kind = player != null && settlement.Faction != null &&
                    player.HostileTo(settlement.Faction)
                    ? FogMapKind.HostileSettlement : FogMapKind.OtherSettlement;
            }
            else if (map.Parent != null) kind = FogMapKind.QuestOrEncounter;
            else kind = FogMapKind.Other;
            return FogMapScopePolicy.IsEnabled(kind,
                config.FogScopePlayerHome,
                config.FogScopeHostileSettlements,
                config.FogScopeOtherSettlements,
                config.FogScopeQuestOrEncounter,
                config.FogScopeOtherMaps);
        }

        private void InitializeSlice(int budget)
        {
            if (initialOpacity == null)
            {
                initialOpacity = new bool[checked(map.Size.x * map.Size.z)];
                initialHardOpacity = new bool[initialOpacity.Length];
                initCursor = 0;
            }
            int end = Math.Min(initialOpacity.Length, initCursor + budget);
            for (; initCursor < end; initCursor++)
            {
                var cell = Cell(initCursor);
                initialOpacity[initCursor] = CellIsOpaque(cell);
                initialHardOpacity[initCursor] = CellIsHardOpaque(cell);
            }
            if (initCursor == initialOpacity.Length)
            {
                registry = new MapSightRegistry(map.Size.x, map.Size.z, initialOpacity, initialHardOpacity)
                {
                    Diagnostics = diagnostics,
                    MaskBuilt = RememberAlliedMask,
                    ExplicitSourceInvalidated = NotifyTelescopeSourceInvalidated
                };
                pawnIndex = new LocalPawnIndex<Pawn>(map.Size.x, map.Size.z, 12);
                initialOpacity = null;
                initialHardOpacity = null;
                // Pending cells already sampled during bootstrap will be reconciled.
            }
        }

        private void DrainChangedCells(int budget)
        {
            for (int i = 0; i < budget && pendingCells != null && pendingCells.Count > 0; i++)
            {
                int index = pendingCells.Dequeue();
                var cell = Cell(index);
                registry.SetOpaque(cell.x, cell.z, CellIsOpaque(cell));
                registry.SetHardOpaque(cell.x, cell.z, CellIsHardOpaque(cell));
            }
        }

        private void AuditSlice(int budget)
        {
            int total = map.Size.x * map.Size.z;
            for (int i = 0; i < budget; i++)
            {
                if (auditCursor >= total) auditCursor = 0;
                var cell = Cell(auditCursor++);
                registry.SetOpaque(cell.x, cell.z, CellIsOpaque(cell));
                registry.SetHardOpaque(cell.x, cell.z, CellIsHardOpaque(cell));
            }
        }

        private bool CellIsHardOpaque(IntVec3 cell)
        {
            var roof = map.roofGrid.RoofAt(cell);
            if (roof != null && roof.isThickRoof) return true;
            var things = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < things.Count; i++)
                if (things[i] is Building b && b.def.building?.isNaturalRock == true &&
                    b.def.blockLight) return true;
            return false;
        }

        private bool CellIsOpaque(IntVec3 cell)
        {
            // Use original building visibility semantics (including open doors),
            // not an independent terrain/pathability rule. Trees/roofs are not
            // hard blockers in this initial adapter; final policy is pending.
            var things = map.thingGrid.ThingsListAtFast(cell);
            for (int i = 0; i < things.Count; i++)
                if (things[i] is Building b && b.def.blockLight && !b.CanBeSeenOver())
                    return true;
            return false;
        }

        private bool CanBeDetected(Pawn pawn) =>
            pawn != null && pawn.Spawned && pawn.Map == map && !pawn.Dead && InBounds(pawn.Position);

        private bool CanIndex(Pawn pawn) => CanBeDetected(pawn) && pawn.Faction != null;

        private static int FacingSector(Pawn pawn)
        {
            // Eight-way heading (45-degree directions) from the actual aim/movement
            // direction so diagonal facing turns the view cone; otherwise fall back
            // to the vanilla body orientation. No idle sweep: deterministic per state.
            if (pawn.stances?.curStance is Stance_Busy busy && busy.focusTarg.IsValid)
            {
                IntVec3 focus = busy.focusTarg.Cell;
                if (focus != pawn.Position)
                    return SightDirectionPolicy.SectorFromOffset(focus.x - pawn.Position.x, focus.z - pawn.Position.z);
            }
            if (pawn.pather != null && pawn.pather.MovingNow)
            {
                IntVec3 next = pawn.pather.nextCell;
                if (next.IsValid && next != pawn.Position)
                    return SightDirectionPolicy.SectorFromOffset(next.x - pawn.Position.x, next.z - pawn.Position.z);
            }
            return SightDirectionPolicy.SectorFromAngle(pawn.Rotation.AsAngle);
        }

        private void RemoveContacts(int id)
        {
            factionContacts.Remove(id);
            contactBooks.Remove(id);
        }

        private sealed class FactionShareCache
        {
            internal int LastRefreshTick = int.MinValue;
            internal readonly List<int> FactionIds = new List<int>();
            internal readonly List<int> AllyIds = new List<int>();
            internal readonly Dictionary<int, Faction> AllyFactions = new();
            internal bool LastShareAllies;
        }

        private IReadOnlyList<int> SharingFactionIds(Faction faction, MedievalStealthSettings config, int now)
        {
            if (!factionShareCaches.TryGetValue(faction.loadID, out var cache))
                factionShareCaches.Add(faction.loadID, cache = new FactionShareCache());
            int interval = Mathf.Clamp(config.FactionSharingRefreshTicks, 1, 6000);
            if (cache.LastRefreshTick != int.MinValue && cache.LastShareAllies == config.ShareVisionWithAllies &&
                (long)now - cache.LastRefreshTick < interval)
                return cache.FactionIds;
            cache.AllyIds.Clear();
            cache.AllyFactions.Clear();
            if (config.ShareVisionWithAllies && Find.FactionManager != null)
            {
                var all = Find.FactionManager.AllFactionsListForReading;
                for (int i = 0; i < all.Count; i++)
                {
                    var other = all[i];
                    if (other == null || other == faction) continue;
                    if (faction.RelationKindWith(other) == FactionRelationKind.Ally)
                    {
                        cache.AllyIds.Add(other.loadID);
                        cache.AllyFactions[other.loadID] = other;
                    }
                }
            }
            cache.LastShareAllies = config.ShareVisionWithAllies;
            FactionSharingPolicy.Fill(faction.loadID, config.ShareVisionWithAllies, cache.AllyIds, cache.FactionIds);
            cache.LastRefreshTick = now;
            return cache.FactionIds;
        }

        // The cached list discovers new allies on its configured interval.
        // Every authorization revalidates the current relation: a revoked
        // alliance never remains valid merely because the list is old.
        private bool CanShareFrom(Faction receiver, int sourceId, MedievalStealthSettings config)
        {
            if (receiver.loadID == sourceId) return true;
            return config.ShareVisionWithAllies &&
                factionShareCaches.TryGetValue(receiver.loadID, out var cache) &&
                cache.AllyFactions.TryGetValue(sourceId, out var source) &&
                receiver.RelationKindWith(source) == FactionRelationKind.Ally;
        }

        private sealed class ObserverContacts
        {
            internal readonly ContactBook Book = new ContactBook();
            internal readonly HashSet<int> Confirmed = new HashSet<int>();
            internal int FactionId, LastSample = -1;
            internal LocalPawnIndex<Pawn>.QueryCursor CandidateCursor;
            internal int MeleeAttackerId = -1, MeleeContactExpiry;
            internal readonly LostContactSearchMemory Search = new LostContactSearchMemory();
            internal CombatContactLease AttackLease;
        }

        private void CheckExistingAttack(Pawn pawn, MedievalStealthSettings config, int now)
        {
            if (!config.ExperimentalCombatTargeting || !config.ExperimentalExistingAttackGuard) return;
            if (!contactBooks.TryGetValue(pawn.thingIDNumber, out var state)) return;

            Job job = pawn.CurJob;
            // Narrow scope: autonomous humanlike NPC combat only. Do not
            // terminate player orders, hunting, arrest, rescue, or mod jobs.
            if (pawn.IsColonistPlayerControlled || pawn.Drafted || pawn.InMentalState ||
                pawn.IsPrisoner || !pawn.RaceProps.Humanlike || job == null || job.playerForced ||
                !CombatContactLease.IsAttackJob(job.def?.defName) ||
                job.targetA.Thing is not Pawn target || !target.Spawned || target.Map != map ||
                target.Dead || !pawn.HostileTo(target))
            {
                state.AttackLease?.Reset();
                return;
            }

            state.AttackLease ??= new CombatContactLease();
            var lease = state.AttackLease;
            int targetId = target.thingIDNumber;
            if (!lease.ShouldCheck(targetId, now)) return;
            using var timing = diagnostics.Measure(PerfPhase.AttackContactCheck);
            diagnostics.Add(PerfCounter.AttackChecks);
            bool confirmed = IsFactionContactConfirmed(pawn.Faction, target);
            bool busy = pawn.stances?.curStance is Stance_Busy;
            if (!lease.Sample(targetId, now, confirmed, busy, config.ExistingAttackGraceTicks,
                config.ExistingAttackCheckTicks)) return;

            // No replacement attack or search job is forced. Native job
            // selection resumes; the existing candidate filter prevents
            // reacquiring hidden targets through its supported vanilla path.
            // Keep the lease until a new target or non-attack job is observed.
            if (pawn.CurJob == job)
            {
                pawn.jobs.EndCurrentJob(JobCondition.Incompletable);
                diagnostics.Add(PerfCounter.AttackJobsEnded);
            }
        }

        // Guarantee a maximum detection latency while continuously visible.
        // Normal light uses MaxDetectionSeconds; darkness scales the window by
        // the light factor, so darker targets take longer up to the cap.
        private int MaxDetectionExposureTicks(MedievalStealthSettings config, IntVec3 targetCell)
        {
            int now = Find.TickManager.TicksGame;
            if (exposureMemoTick != now)
            {
                exposureMemo.Clear();
                exposureMemoTick = now;
            }
            int index = targetCell.z * map.Size.x + targetCell.x;
            if (exposureMemo.TryGetValue(index, out int cached)) return cached;
            float glow = map.glowGrid.GroundGlowAt(targetCell);
            float light = DetectionLatencyPolicy.LightFactor(glow, config.DarknessVisibilityFloor);
            int value = DetectionLatencyPolicy.MaxExposureTicks(config.MaxDetectionSeconds, light,
                config.UpdateIntervalTicks);
            if (exposureMemo.Count >= 4096) exposureMemo.Clear();
            exposureMemo[index] = value;
            return value;
        }

        private float DetectionRate(Pawn target, IntVec3 origin, MedievalStealthSettings config,
            int now, float efficiency)
        {
            float coverChance = CoverUtility.CalculateOverallBlockChance(target, origin, map);
            float baseVisibility = BaseTargetVisibility(target, config, now);
            float visibility = Mathf.Max(StealthVisibilityPolicy.VisibilityFloor(config.MinimumTargetVisibility),
                baseVisibility * StealthVisibilityPolicy.CoverFactor(coverChance, config.CoverVisibilityFloor));
            visibility = noise.ApplyExposure(target, visibility, config, now);
            // Any target inside the live sight mask is exposed even when the
            // accumulated rate is configured to zero: the max-exposure window
            // still guarantees confirmation, while stealth only hides targets
            // in blind spots outside the cone or behind blockers.
            float baseRate = float.IsFinite(config.BaseDetectionRate)
                ? Mathf.Max(0f, config.BaseDetectionRate) : 0f;
            // Every target inside the live sight mask is exposed equally: distance
            // to the observer is deliberately not part of the detection rate.
            return Mathf.Max(0.0001f, baseRate) * efficiency * visibility;
        }

        // Evaluate every target-only factor once per tick per target. Equivalent
        // to calling StealthVisibilityPolicy.Evaluate with the current cover.
        private float BaseTargetVisibility(Pawn target, MedievalStealthSettings config, int now)
        {
            int id = target.thingIDNumber;
            var cell = target.Position;
            bool sneaking = MSFGameComponent.IsSneaking(target);
            bool moving = target.pather != null && target.pather.MovingNow;
            if (visibilityMemo.TryGetValue(id, out var memo) && memo.Tick == now &&
                memo.X == cell.x && memo.Z == cell.z && memo.Sneaking == sneaking && memo.Moving == moving)
                return memo.Value;
            Plant plant = cell.GetPlant(map);
            float plantCoverage = plant == null ? 0f : plant.def.fillPercent * plant.Growth;
            float value = StealthVisibilityPolicy.Evaluate(
                sneaking, moving,
                config.NormalMovingVisibility, config.NormalStationaryVisibility,
                config.SneakMovingVisibility, config.SneakStationaryVisibility,
                map.glowGrid.GroundGlowAt(cell), config.DarknessVisibilityFloor,
                plantCoverage, config.PlantVisibilityFloor, 0f, config.CoverVisibilityFloor,
                target.BodySize, config.BodySizeVisibilityMin, config.BodySizeVisibilityMax,
                config.MinimumTargetVisibility);
            if (visibilityMemo.Count >= 4096) visibilityMemo.Clear();
            visibilityMemo[id] = new VisibilityMemo
            {
                Tick = now, X = cell.x, Z = cell.z, Sneaking = sneaking, Moving = moving, Value = value
            };
            return value;
        }

        private void UpdateContacts(Pawn observer, int radius, int sector, MedievalStealthSettings config)
        {
            int now = Find.TickManager.TicksGame;
            int id = observer.thingIDNumber;
            int faction = observer.Faction.loadID;
            if (!contactBooks.TryGetValue(id, out var state) || state.FactionId != faction)
            {
                factionContacts.Remove(id);
                state = new ObserverContacts { FactionId = faction };
                contactBooks[id] = state;
            }
            if (state.LastSample >= 0 && (long)now - state.LastSample < Mathf.Clamp(config.UpdateIntervalTicks, 1, 600))
                return;
            if (HasPendingOpacity(observer.Position, radius))
            {
                diagnostics.Add(PerfCounter.OpacityContactDeferrals);
                return;
            }
            using var timing = diagnostics.Measure(PerfPhase.PawnContacts);
            state.LastSample = now;
            int memory = Mathf.Clamp(config.KnowledgeMemoryTicks, 0, 60000);
            int maxAge = Mathf.Clamp(config.ContactMaxGapTicks, 1, 3600);
            state.Book.Prune(now, memory, maxAge);

            var origin = observer.Position;
            int originIndex = Index(origin);
            int examined = pawnIndex.QueryRotating(origin.x, origin.z, radius,
                Mathf.Clamp(config.PawnCandidatesPerCheck, 1, 1024), 128,
                Mathf.Clamp(config.ContactCandidatesPerUpdate, 1, 256),
                ref state.CandidateCursor, nearby, out int bucketVisits);
            diagnostics.Add(PerfCounter.PawnIndexEntriesExamined, examined);
            diagnostics.Add(PerfCounter.PawnIndexBucketsVisited, bucketVisits);
            diagnostics.Add(PerfCounter.PawnCandidatesReturned, nearby.Count);
            if (nearby.Count == 0)
            {
                PublishContacts(id, faction, state, now, maxAge);
                return;
            }
            bool watchNpcContact = npcSneak.WantsContact(observer, config);
            diagnostics.Add(PerfCounter.PawnPairsExamined, nearby.Count);
            // Loop-invariant settings and observer state are read once per
            // sample instead of once per candidate pair.
            float sight = -1f;
            float decay = float.IsFinite(config.DetectionDecayPerSecond)
                ? Mathf.Max(0f, config.DetectionDecayPerSecond) : 0f;
            int maxContacts = Mathf.Clamp(config.MaxContactsPerObserver, 1, 1024);
            bool lostContactSearch = config.ExperimentalLostContactSearch;
            for (int i = 0; i < nearby.Count; i++)
            {
                var target = nearby[i];
                if (!CanBeDetected(target) || target == observer || target.Faction == observer.Faction) continue;
                int cell = Index(target.Position);
                float rate = 0f;
                if (registry.SourceSees(id, origin.x, origin.z, sector, cell))
                {
                    if (sight < 0f)
                        sight = Mathf.Clamp01(observer.health.capacities.GetLevel(PawnCapacityDefOf.Sight));
                    rate = DetectionRate(target, origin, config, now, sight);
                }
                int maxExposureTicks = rate > 0f ? MaxDetectionExposureTicks(config, target.Position) : 0;
                state.Book.Sample(target.thingIDNumber, originIndex, cell, now,
                    float.IsFinite(rate) ? Mathf.Max(0f, rate) : 0f, decay,
                    maxAge, maxContacts, maxExposureTicks);
                if (rate > 0f)
                    NotifyRaidContact(observer, target, now, config);
                if ((watchNpcContact || lostContactSearch) &&
                    rate > 0f &&
                    observer.HostileTo(target) && IsContactConfirmed(observer, target))
                {
                    if (lostContactSearch)
                        state.Search.Observe(target.thingIDNumber, cell, now);
                    if (watchNpcContact)
                    {
                        npcSneak.MarkContact(observer);
                        watchNpcContact = false;
                    }
                }
            }
            PublishContacts(id, faction, state, now, maxAge);
        }

        private void PublishContacts(int id, int faction, ObserverContacts state, int now, int age)
        {
            state.Book.CollectRecentConfirmations(now, age, state.Confirmed);
            factionContacts.Replace(id, faction, state.Confirmed);
        }

        // Experimental read-only interfaces; no combat/render consumer yet.
        internal bool IsContactConfirmed(Pawn observer, Pawn target)
        {
            if (!Ready || !CanObserve(observer) || !CanBeDetected(target) ||
                observer == target || target.Faction == observer.Faction ||
                !contactBooks.TryGetValue(observer.thingIDNumber, out var state) ||
                state.FactionId != observer.Faction.loadID) return false;
            var config = MedievalStealthMod.Config;
            if (!state.Book.HasRecentConfirmation(target.thingIDNumber, Find.TickManager.TicksGame,
                Mathf.Clamp(config.ContactMaxGapTicks, 1, 3600))) return false;
            if (LiveGeometryAllows(observer, target, config)) return true;
            // Direct contact permits a brief facing exception, not tracking
            // an attacker after it leaves close range or goes behind cover.
            if (!config.ExperimentalMeleeContact || state.MeleeAttackerId != target.thingIDNumber ||
                !NoisePolicy.IsLive(Find.TickManager.TicksGame, state.MeleeContactExpiry)) return false;
            int dx = target.Position.x - observer.Position.x, dz = target.Position.z - observer.Position.z;
            int radius = Mathf.Clamp(config.MeleeContactRadius, 1, 8);
            return (long)dx * dx + (long)dz * dz <= (long)radius * radius &&
                GenSight.LineOfSight(observer.Position, target.Position, map);
        }

        // Only sampled, recently confirmed witnesses are considered. A faction
        // never obtains contact just because a target stands in explored terrain.
        internal bool IsFactionContactConfirmed(Faction faction, Pawn target)
        {
            if (!Ready || faction == null || !CanBeDetected(target)) return false;
            using var timing = diagnostics.Measure(PerfPhase.FactionContactQuery);
            diagnostics.Add(PerfCounter.FactionContactQueries);
            var config = MedievalStealthMod.Config;
            int now = Find.TickManager.TicksGame;
            int targetId = target.thingIDNumber;
            int age = Mathf.Clamp(config.ContactMaxGapTicks, 1, 3600);
            var sharingFactions = SharingFactionIds(faction, config, now);

            // A previously successful witness is only a preferred lookup order.
            // Recheck sharing membership, reverse index, live lease and geometry
            // every time. Never reuse a previous true/false answer.
            bool triedHint = false;
            bool hasHint = witnessHints.TryGet(faction.loadID, targetId,
                out int hintFaction, out int hintId);
            if (hasHint)
            {
                for (int f = 0; f < sharingFactions.Count; f++)
                {
                    if (sharingFactions[f] != hintFaction || !CanShareFrom(faction, hintFaction, config)) continue;
                    if (factionContacts.TryGetWitnesses(hintFaction, targetId, out var indexed) &&
                        indexed.Contains(hintId))
                    {
                        triedHint = true;
                        if (LiveWitnessConfirms(hintFaction, hintId, target, now, age))
                        {
                            diagnostics.Add(PerfCounter.FactionWitnessHintHits);
                            return true;
                        }
                    }
                    break;
                }
                witnessHints.Forget(faction.loadID, targetId);
                diagnostics.Add(PerfCounter.FactionWitnessHintMisses);
            }

            // Preserve exhaustive fallback: no new false negatives from a
            // witness cap, no skipped witnesses except the one just checked.
            for (int f = 0; f < sharingFactions.Count; f++)
            {
                int sourceFactionId = sharingFactions[f];
                if (!CanShareFrom(faction, sourceFactionId, config)) continue;
                if (!factionContacts.TryGetWitnesses(sourceFactionId, targetId, out var witnesses))
                    continue;
                foreach (int id in witnesses)
                {
                    if (triedHint && id == hintId && sourceFactionId == hintFaction) continue;
                    if (!LiveWitnessConfirms(sourceFactionId, id, target, now, age)) continue;
                    witnessHints.Remember(faction.loadID, targetId, sourceFactionId, id);
                    return true;
                }
            }
            return false;
        }

        private bool LiveWitnessConfirms(int sourceFactionId, int id, Pawn target, int now, int age)
        {
            diagnostics.Add(PerfCounter.FactionWitnessChecks);
            if (facilities.TryGetValue(id, out var facility))
                return facility.FactionId == sourceFactionId &&
                    facility.Book.HasRecentConfirmation(target.thingIDNumber, now, age) &&
                    FacilitySees(facility, target);
            if (!slots.TryGetValue(id, out int slot)) return false;
            var observer = registered[slot];
            return observer.Faction != null && observer.Faction.loadID == sourceFactionId &&
                IsContactConfirmed(observer, target);
        }

        private bool LiveGeometryAllows(Pawn observer, Pawn target, MedievalStealthSettings config)
        {
            var origin = observer.Position;
            var position = target.Position;
            int dx = position.x - origin.x, dz = position.z - origin.z;
            int distance2 = dx * dx + dz * dz;
            float range = Mathf.Clamp(MSFPerception.ViewRange(observer, config), 0f, 128f);
            if (distance2 > range * range) return false;
            int sector = FacingSector(observer);
            int halfAngle = Mathf.Clamp(config.ViewHalfAngle, 0, 180);
            int near = Mathf.Clamp(config.CloseSightRadius, 0, Mathf.CeilToInt(range));
            if (halfAngle < 180 && distance2 > near * near)
            {
                double angle = sector * (Math.PI / 8);
                double dot = dx * Math.Sin(angle) + dz * Math.Cos(angle);
                if (dot + 1e-9 < Math.Cos(halfAngle * Math.PI / 180) * Math.Sqrt(distance2))
                    return false;
            }

            // Fast path for current cached geometry; moving or turning witnesses
            // can keep a confirmed target if a fresh vanilla LOS check succeeds.
            // Pending changes elsewhere must not globally veto combat. A queue
            // backlog instead requires live LOS for this specific confirmed pair.
            int maskRadius = Mathf.CeilToInt(range);
            if (!HasPendingOpacity(origin, maskRadius) &&
                registry.HasCurrentMask(observer.thingIDNumber, observer.Faction.loadID,
                    origin.x, origin.z, maskRadius, false, sector, halfAngle,
                    Mathf.Clamp(config.CloseSightRadius, 0, maskRadius)) &&
                registry.TrySourceSees(observer.thingIDNumber, origin.x, origin.z, sector,
                    Index(position), out bool visible)) return visible;
            diagnostics.Add(PerfCounter.FactionLiveLosFallbacks);
            return GenSight.LineOfSight(origin, position, map);
        }

        private bool EligibleLostContactSearch(Pawn pawn)
        {
            var config = MedievalStealthMod.Config;
            if (!Ready || !config.ExperimentalLostContactSearch || !config.ExperimentalCombatTargeting ||
                !CanObserve(pawn) || !pawn.RaceProps.Humanlike || pawn.Drafted || pawn.InMentalState ||
                Faction.OfPlayer == null || pawn.Faction == Faction.OfPlayer ||
                !pawn.Faction.HostileTo(Faction.OfPlayer) || pawn.stances?.curStance is Stance_Busy)
                return false;
            var lord = pawn.GetLord();
            return lord != null && lord.LordJob is LordJob_AssaultColony &&
                lord.CurLordToil is LordToil_AssaultColony;
        }

        private bool TrySearchState(Pawn pawn, out ObserverContacts state)
        {
            state = null;
            return EligibleLostContactSearch(pawn) &&
                contactBooks.TryGetValue(pawn.thingIDNumber, out state) &&
                state.FactionId == pawn.Faction.loadID;
        }

        private bool HasRecentSearchContact(ObserverContacts state, int now, MedievalStealthSettings config) =>
            state.Search.TargetId >= 0 && state.Book.HasRecentConfirmation(state.Search.TargetId, now,
                Mathf.Clamp(config.ContactMaxGapTicks, 1, 3600));

        private bool SearchCellReachable(Pawn pawn, IntVec3 cell) =>
            InBounds(cell) && cell.Standable(map) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some);

        internal bool TryGiveLostContactSearch(Pawn pawn, out Job job)
        {
            job = null;
            if (!TrySearchState(pawn, out var state) || MSFDefOf.MFSF_LostContactSearch == null) return false;
            var config = MedievalStealthMod.Config;
            int now = Find.TickManager.TicksGame;
            int soundCell = -1, soundStamp = -1;
            if (config.ExperimentalHearing && noise.TrySearchHint(pawn, now, out var sound, out soundStamp))
                soundCell = Index(sound);
            if (!state.Search.TryClaim(now, HasRecentSearchContact(state, now, config),
                config.KnowledgeMemoryTicks, config.LostContactCooldownTicks, config.LostContactSearchTicks,
                soundCell, soundStamp, out int cell, out int token)) return false;

            IntVec3 center = Cell(cell);
            IntVec3 first = IntVec3.Invalid, second = IntVec3.Invalid;
            if (SearchCellReachable(pawn, center)) first = center;
            int radius = Mathf.Clamp(config.LostContactSearchRadius, 1, 8);
            // Maximum five reachability checks; no full-area scans or target lookup.
            for (int i = 0; i < 4 && !second.IsValid; i++)
            {
                int direction = (i + (pawn.thingIDNumber & 3)) & 3;
                IntVec3 candidate = center + new IntVec3(
                    direction == 0 ? radius : direction == 2 ? -radius : 0, 0,
                    direction == 1 ? radius : direction == 3 ? -radius : 0);
                if (!SearchCellReachable(pawn, candidate)) continue;
                if (!first.IsValid) first = candidate;
                else if (candidate != first) second = candidate;
            }
            if (!first.IsValid)
            {
                state.Search.Finish(token);
                return false;
            }
            job = JobMaker.MakeJob(MSFDefOf.MFSF_LostContactSearch, first);
            if (second.IsValid) job.targetB = second;
            job.count = token;
            job.expiryInterval = Mathf.Clamp(config.LostContactSearchTicks, 1, 60000);
            job.checkOverrideOnExpire = true;
            job.locomotionUrgency = LocomotionUrgency.Walk;
            diagnostics.Add(PerfCounter.SearchJobsCreated);
            return true;
        }

        internal bool IsLostContactSearchActive(Pawn pawn, int token)
        {
            if (!TrySearchState(pawn, out var state)) return false;
            int now = Find.TickManager.TicksGame;
            return state.Search.Active(token, now) &&
                !HasRecentSearchContact(state, now, MedievalStealthMod.Config);
        }

        internal void FinishLostContactSearch(Pawn pawn, int token)
        {
            if (pawn != null && contactBooks.TryGetValue(pawn.thingIDNumber, out var state))
                state.Search.Finish(token);
        }

        internal bool TryLastKnownCell(Pawn observer, int targetId, out IntVec3 position)
        {
            position = IntVec3.Invalid;
            if (!Ready || !CanObserve(observer) ||
                !contactBooks.TryGetValue(observer.thingIDNumber, out var state) ||
                state.FactionId != observer.Faction.loadID ||
                !state.Book.TryLastKnown(targetId, Find.TickManager.TicksGame,
                    Mathf.Clamp(MedievalStealthMod.Config.KnowledgeMemoryTicks, 0, 60000), out int cell))
                return false;
            position = Cell(cell);
            return true;
        }

        private bool CanObserve(Pawn pawn)
        {
            // Animals and vehicle/airship pawns never observe for a faction.
            if (MSFObserverFilter.IsExcludedObserver(pawn)) return false;
            if (pawn == null || !pawn.Spawned || pawn.Map != map || pawn.Dead ||
                pawn.Downed || pawn.IsPrisoner || pawn.Faction == null ||
                !InBounds(pawn.Position) || !RestUtility.Awake(pawn)) return false;
            return (pawn.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 0f) > 0.01f;
        }

        private bool InBounds(IntVec3 p) =>
            (uint)p.x < (uint)map.Size.x && (uint)p.z < (uint)map.Size.z;
        private int Index(IntVec3 p) => p.z * map.Size.x + p.x;
        private IntVec3 Cell(int index) => new IntVec3(index % map.Size.x, 0, index / map.Size.x);

        private void RemoveSlot(int index)
        {
            int last = registered.Count - 1;
            slots.Remove(registered[index].thingIDNumber);
            if (index != last)
            {
                Pawn moved = registered[last];
                registered[index] = moved;
                slots[moved.thingIDNumber] = index;
            }
            registered.RemoveAt(last);
            if (index < cleanupCursor) cleanupCursor = index;
        }

        internal int ClearForRemoval()
        {
            ResetTransient();
            npcSneak.ClearForRemoval();
            int restored = raidNotices.FlushForRemoval();
            facilityAlarmGroups.Clear();
            facilityAlarmNextAllowed = 0;
            savedExploration = null;
            return restored;
        }

        private void ResetTransient()
        {
            CaptureExploration();
            npcSneak.ClearRuntime();
            noise.Clear();
            ReleaseFogRenderer();
            registry = null;
            playerTerrain = null;
            alliedTerrainGrids.Clear();
            pawnIndex = null;
            nearby.Clear();
            contactBooks.Clear();
            factionContacts.Clear();
            witnessHints.Clear();
            visibilityMemo.Clear();
            exposureMemo.Clear();
            exposureMemoTick = -1;
            facilities.Clear();
            facilityIds.Clear();
            facilityNearby.Clear();
            facilityCursor = 0;
            telescopes.Clear();
            telescopeSources.Clear();
            telescopeIds.Clear();
            telescopeDirty.Clear();
            telescopeCooldownUntil.Clear();
            telescopeCursor = 0;
            telescopeNpc.ClearRuntime();
            factionShareCaches.Clear();
            initialOpacity = null;
            initialHardOpacity = null;
            restoreBits = null;
            explorationInitialized = explorationReady = false;
            explorationCursor = 0;
            initCursor = pawnCursor = cleanupCursor = auditCursor = 0;
            registered.Clear();
            slots.Clear();
            pendingCells?.Clear();
        }
    }
}
