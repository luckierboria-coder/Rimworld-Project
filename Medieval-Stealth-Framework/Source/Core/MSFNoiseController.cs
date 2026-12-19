using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MedievalStealth
{
    // Map-local, transient events. No Pawn references in pending events or hints.
    internal sealed class MSFNoiseController
    {
        private readonly Map map;
        private readonly Queue<NoiseEvent> pending = new Queue<NoiseEvent>();
        private readonly List<Pawn> listeners = new List<Pawn>();
        private readonly NoiseHintBook hints = new NoiseHintBook();
        private readonly Dictionary<int, int> exposedUntil = new Dictionary<int, int>();
        private readonly Dictionary<int, StepState> steps = new Dictionary<int, StepState>();
        private readonly Dictionary<int, float> hearingCache = new Dictionary<int, float>();
        private struct StepState { internal IntVec3 Cell; internal int LastNoise; }
        private readonly struct NoiseEvent
        {
            internal readonly IntVec3 Cell;
            internal readonly int Radius, SourceFaction, SourceId, Tick;
            internal NoiseEvent(IntVec3 cell, int radius, int faction, int sourceId, int tick)
            { Cell = cell; Radius = radius; SourceFaction = faction; SourceId = sourceId; Tick = tick; }
        }
        internal MSFNoiseController(Map map) { this.map = map; }

        internal void Attack(Pawn pawn, NoiseKind kind, MedievalStealthSettings config, int now)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map != map) return;
            if (config.ExperimentalAttackExposure)
                exposedUntil[pawn.thingIDNumber] = NoisePolicy.Expiry(now, config.AttackExposureTicks);
            if (config.ExperimentalHearing)
                Emit(pawn.Position, pawn.Faction?.loadID ?? -1, pawn.thingIDNumber, Radius(kind, config), now, config);
        }

        internal float ApplyExposure(Pawn pawn, float visibility, MedievalStealthSettings config, int now) =>
            NoisePolicy.Exposure(visibility, config.ExperimentalAttackExposure &&
                exposedUntil.TryGetValue(pawn.thingIDNumber, out int expiry) && NoisePolicy.IsLive(now, expiry),
                config.AttackExposureMultiplier);

        internal void SamplePawn(Pawn pawn, MedievalStealthSettings config, int now)
        {
            int id = pawn.thingIDNumber;
            if (exposedUntil.TryGetValue(id, out int until) && !NoisePolicy.IsLive(now, until))
                exposedUntil.Remove(id);
            hints.Prune(id, now);
            if (!config.ExperimentalHearing) return;
            var cell = pawn.Position;
            if (!steps.TryGetValue(id, out var state))
            {
                steps[id] = new StepState { Cell = cell, LastNoise = now };
                return;
            }
            bool moved = state.Cell != cell;
            state.Cell = cell;
            if (moved && pawn.pather?.MovingNow == true &&
                (long)now - state.LastNoise >= Math.Clamp(config.NoiseFootstepInterval, 1, 6000))
            {
                state.LastNoise = now;
                var kind = MSFGameComponent.IsSneaking(pawn) ? NoiseKind.SneakFootstep : NoiseKind.Footstep;
                Emit(cell, pawn.Faction?.loadID ?? -1, id, Radius(kind, config), now, config);
            }
            steps[id] = state;
        }

        internal void Environmental(IntVec3 cell, NoiseKind kind, MedievalStealthSettings config, int now)
        {
            // An environmental sound is anonymous; door ownership is not the actor.
            Emit(cell, -1, -1, Radius(kind, config), now, config);
        }

        internal void Emit(IntVec3 cell, int faction, int sourceId, int radius, int now, MedievalStealthSettings config)
        {
            if (!config.ExperimentalHearing || radius <= 0 || !cell.InBounds(map)) return;
            int cap = Math.Clamp(config.NoiseQueueCapacity, 1, 1024);
            while (pending.Count >= cap) pending.Dequeue();
            pending.Enqueue(new NoiseEvent(cell, Math.Clamp(radius, 1, 128), faction, sourceId, now));
        }

        internal void Drain(LocalPawnIndex<Pawn> index, MedievalStealthSettings config, int now)
        {
            if (!config.ExperimentalAttackExposure) exposedUntil.Clear();
            if (!config.ExperimentalHearing)
            {
                pending.Clear(); hints.Clear(); steps.Clear(); return;
            }
            int count = Math.Min(pending.Count, Math.Clamp(config.NoiseEventsPerTick, 1, 64));
            int maxListeners = Math.Clamp(config.NoiseListenersPerEvent, 1, 1024);
            int span = Math.Clamp(config.NoiseUncertaintyCells, 1, 64);
            hearingCache.Clear();
            for (int i = 0; i < count; i++)
            {
                var e = pending.Dequeue();
                int expiry = NoisePolicy.Expiry(e.Tick, config.NoiseMemoryTicks);
                if (!NoisePolicy.IsLive(now, expiry)) continue;
                index.QueryBounded(e.Cell.x, e.Cell.z, e.Radius, maxListeners, listeners);
                if (listeners.Count == 0) continue;
                long r2 = (long)e.Radius * e.Radius;
                int approxX = NoisePolicy.ApproximateCoordinate(e.Cell.x, span, map.Size.x);
                int approxZ = NoisePolicy.ApproximateCoordinate(e.Cell.z, span, map.Size.z);
                for (int j = 0; j < listeners.Count; j++)
                {
                    var listener = listeners[j];
                    if (listener == null || !listener.Spawned || listener.Map != map ||
                        listener.Dead || listener.Downed || listener.Faction == null ||
                        listener.thingIDNumber == e.SourceId || listener.Faction.loadID == e.SourceFaction)
                        continue;
                    var p = listener.Position;
                    int dx = p.x - e.Cell.x, dz = p.z - e.Cell.z;
                    // Reject listeners outside the maximum sound radius before
                    // touching sleep or capacity lookups.
                    if ((long)dx * dx + (long)dz * dz > r2) continue;
                    if (!RestUtility.Awake(listener)) continue;
                    int id = listener.thingIDNumber;
                    if (!hearingCache.TryGetValue(id, out float hearing))
                    {
                        hearing = listener.health?.capacities?.GetLevel(PawnCapacityDefOf.Hearing) ?? 0f;
                        hearingCache[id] = hearing;
                    }
                    if (!NoisePolicy.InHearingRange(dx, dz, e.Radius, hearing)) continue;
                    hints.Set(id, new NoiseHint(approxX, approxZ, expiry));
                }
                listeners.Clear();
            }
        }

        internal bool TrySearchHint(Pawn listener, int now, out IntVec3 cell, out int stamp)
        {
            cell = IntVec3.Invalid; stamp = -1;
            if (listener == null || !hints.TryGet(listener.thingIDNumber, now, out var hint)) return false;
            cell = new IntVec3(hint.X, 0, hint.Z);
            stamp = hint.ExpiryTick;
            return true;
        }

        internal bool TryHint(Pawn listener, int now, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (listener == null || !hints.TryGet(listener.thingIDNumber, now, out var hint)) return false;
            cell = new IntVec3(hint.X, 0, hint.Z);
            return true;
        }

        internal void Remove(Pawn pawn)
        {
            int id = pawn.thingIDNumber;
            hints.Remove(id); exposedUntil.Remove(id); steps.Remove(id); hearingCache.Remove(id);
        }

        internal void Clear()
        {
            pending.Clear(); listeners.Clear(); hints.Clear(); exposedUntil.Clear(); steps.Clear(); hearingCache.Clear();
        }

        private static int Radius(NoiseKind kind, MedievalStealthSettings config) => kind switch
        {
            NoiseKind.Melee => config.NoiseMeleeRadius,
            NoiseKind.Bow => config.NoiseBowRadius,
            NoiseKind.Crossbow => config.NoiseCrossbowRadius,
            NoiseKind.Firearm => config.NoiseFirearmRadius,
            NoiseKind.Footstep => config.NoiseFootstepRadius,
            NoiseKind.SneakFootstep => config.NoiseSneakFootstepRadius,
            NoiseKind.Explosion => config.NoiseExplosionRadius,
            NoiseKind.Door => config.NoiseDoorRadius,
            _ => config.NoiseUnknownRangedRadius
        };
    }
}
