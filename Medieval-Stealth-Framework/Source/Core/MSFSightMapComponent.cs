using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Experimental game adapter for the unified sight registry. Main-thread only.
    /// The fog renderer and combat target policy do not consume this grid yet.
    /// No original FogGrid, WorkGiver, reservation or path changes.
    /// </summary>
    public sealed class MSFSightMapComponent : MapComponent
    {
        private MapSightRegistry registry;
        private bool[] initialOpacity;
        private int initCursor, pawnCursor, cleanupCursor, auditCursor;
        private readonly List<Pawn> registered = new List<Pawn>();
        private readonly Dictionary<int, int> slots = new Dictionary<int, int>();
        private readonly Queue<int> pendingCells = new Queue<int>();
        private readonly HashSet<int> queuedCells = new HashSet<int>();

        public MSFSightMapComponent(Map map) : base(map) { }

        internal static MSFSightMapComponent Get(Map map) => map?.GetComponent<MSFSightMapComponent>();
        internal bool Ready => registry != null && MedievalStealthMod.Config.Enabled;
        internal int RegisteredPawnCount => registered.Count;
        internal long MaskBuildCount => registry?.MaskBuildCount ?? 0;

        // Input for the later renderer/target policy. Read only; never changes FogGrid.
        internal bool TryGetVisibility(Faction faction, IntVec3 cell, out bool visible, out bool explored)
        {
            visible = explored = false;
            if (!Ready || faction == null || !InBounds(cell)) return false;
            int index = Index(cell);
            if (!registry.TryGetGrid(faction.loadID, out var grid)) return true;
            visible = grid.IsVisible(index);
            explored = grid.IsExplored(index);
            return true;
        }

        internal void NotifyOpacityChanged(IntVec3 cell)
        {
            // During initial scan queue changes only for cells already read.
            if (!MedievalStealthMod.Config.Enabled || !InBounds(cell)) return;
            if (registry == null && (initialOpacity == null || Index(cell) >= initCursor)) return;
            int index = Index(cell);
            if (queuedCells.Add(index)) pendingCells.Enqueue(index);
        }

        internal void WithdrawPawn(Pawn pawn)
        {
            if (pawn == null) return;
            int id = pawn.thingIDNumber;
            registry?.Remove(id);
            if (slots.TryGetValue(id, out int index)) RemoveSlot(index);
        }

        // Shared entry point for future staffed lookout and watchcrow buildings.
        // This only publishes sight geometry; no Pawn detection or food logic.
        internal bool UpsertFacility(Thing facility, int radius, bool penetrateWalls)
        {
            if (!Ready || facility == null || !facility.Spawned || facility.Map != map ||
                facility.Faction == null || !InBounds(facility.Position)) return false;
            var p = facility.Position;
            registry.Upsert(facility.thingIDNumber, facility.Faction.loadID, p.x, p.z,
                Mathf.Clamp(radius, 0, SightMaskBuilder.MaxRadius), penetrateWalls);
            return true;
        }

        internal void WithdrawFacility(Thing facility)
        {
            if (facility != null) registry?.Remove(facility.thingIDNumber);
        }

        public override void MapComponentTick()
        {
            var config = MedievalStealthMod.Config;
            if (!config.Enabled)
            {
                if (registry != null || initialOpacity != null) ResetTransient();
                return;
            }
            if (registry == null)
            {
                InitializeSlice(Mathf.Clamp(config.OpacityInitCellsPerTick, 32, 4096));
                if (registry == null) return;
            }

            int opacityBudget = Mathf.Clamp(config.OpacityChangesPerTick, 1, 512);
            DrainChangedCells(opacityBudget);
            // Low-cost fallback for mods that change blockers without standard
            // lifecycle hooks. A complete pass is deliberately spread across ticks.
            AuditSlice(Mathf.Clamp(config.OpacityAuditCellsPerTick, 0, 256));
            registry.RefreshDirty(Mathf.Clamp(config.OpacitySourceRefreshPerTick, 1, 32));

            // Do not enumerate every Pawn on every tick. Bound examinations and
            // mask rebuilds. Existing saves bootstrap from the live map pawn list.
            var pawns = map.mapPawns.AllPawnsSpawned;
            int checks = Math.Min(pawns.Count, Mathf.Clamp(config.SightPawnChecksPerTick, 1, 64));
            for (int i = 0; i < checks && pawns.Count > 0; i++)
            {
                if (pawnCursor >= pawns.Count) pawnCursor = 0;
                Pawn pawn = pawns[pawnCursor++];
                if (!CanObserve(pawn))
                {
                    WithdrawPawn(pawn);
                    continue;
                }
                if (!slots.ContainsKey(pawn.thingIDNumber))
                {
                    slots.Add(pawn.thingIDNumber, registered.Count);
                    registered.Add(pawn);
                }
                int radius = Mathf.Clamp(Mathf.CeilToInt(MSFPerception.ViewRange(pawn, config)), 0, 128);
                var p = pawn.Position;
                registry.Upsert(pawn.thingIDNumber, pawn.Faction.loadID, p.x, p.z, radius, false);
            }

            // A bounded reconciliation catches despawns and invalid references
            // even if a third-party lifecycle hook was missed.
            int cleanup = Math.Min(registered.Count, Mathf.Clamp(config.SightCleanupPerTick, 1, 64));
            for (int i = 0; i < cleanup && registered.Count > 0; i++)
            {
                if (cleanupCursor >= registered.Count) cleanupCursor = 0;
                Pawn pawn = registered[cleanupCursor];
                if (!CanObserve(pawn)) WithdrawPawn(pawn);
                else cleanupCursor++;
            }
        }

        private void InitializeSlice(int budget)
        {
            if (initialOpacity == null)
            {
                initialOpacity = new bool[checked(map.Size.x * map.Size.z)];
                initCursor = 0;
            }
            int end = Math.Min(initialOpacity.Length, initCursor + budget);
            for (; initCursor < end; initCursor++)
                initialOpacity[initCursor] = CellIsOpaque(Cell(initCursor));
            if (initCursor == initialOpacity.Length)
            {
                registry = new MapSightRegistry(map.Size.x, map.Size.z, initialOpacity);
                initialOpacity = null;
                // Pending cells already sampled during bootstrap will be reconciled.
            }
        }

        private void DrainChangedCells(int budget)
        {
            for (int i = 0; i < budget && pendingCells.Count > 0; i++)
            {
                int index = pendingCells.Dequeue();
                queuedCells.Remove(index);
                var cell = Cell(index);
                registry.SetOpaque(cell.x, cell.z, CellIsOpaque(cell));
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
            }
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

        private bool CanObserve(Pawn pawn)
        {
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

        private void ResetTransient()
        {
            registry = null;
            initialOpacity = null;
            initCursor = pawnCursor = cleanupCursor = auditCursor = 0;
            registered.Clear();
            slots.Clear();
            pendingCells.Clear();
            queuedCells.Clear();
        }
    }
}
