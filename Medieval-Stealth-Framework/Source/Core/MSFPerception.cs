using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace MedievalStealth
{
    /// <summary>
    /// Pure-ish visual perception calculations. This file deliberately contains no
    /// faction-wide knowledge or alert propagation.
    /// </summary>
    public static class MSFPerception
    {
        private const float CentralHalfAngle = 55f;
        private const float PeripheralHalfAngle = 105f;
        private const float CloseRange = 2.5f;
        private const float SuspiciousBehindFactor = 0.20f;

        public static float ViewRange(Pawn observer, MedievalStealthSettings settings)
        {
            float sight = observer.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 1f;
            float range = settings.ViewRange * Mathf.Clamp01(sight);
            // Darkness shortens how far an observer can notice targets. Uses
            // ground glow at the observer's cell so every caller (mask radius,
            // contact sampling, live geometry) sees the same effective range.
            if (observer.Spawned && observer.Map != null)
            {
                float glow = observer.Map.glowGrid.GroundGlowAt(observer.Position, false, false);
                range *= DetectionLatencyPolicy.LightFactor(glow, settings.DarknessVisibilityFloor);
            }
            return range;
        }

        public static void UpdateFacing(MSFObserverData data, float dtSeconds, int now)
        {
            Pawn observer = data.Observer;
            float desired = DesiredFacing(data, now);

            if (!data.FacingInitialized)
            {
                data.Facing = desired;
                data.FacingInitialized = true;
                return;
            }

            data.Facing = Mathf.Repeat(
                Mathf.MoveTowardsAngle(data.Facing, desired, 270f * dtSeconds),
                360f);
        }

        private static float DesiredFacing(MSFObserverData data, int now)
        {
            Pawn observer = data.Observer;

            if (observer.stances?.curStance is Stance_Busy busy && busy.focusTarg.IsValid)
            {
                IntVec3 focusCell = busy.focusTarg.Cell;
                if (focusCell != observer.Position)
                    return AngleTo(observer.Position, focusCell);
            }

            if (observer.pather != null && observer.pather.MovingNow)
            {
                IntVec3 nextCell = observer.pather.nextCell;
                if (nextCell.IsValid && nextCell != observer.Position)
                    return AngleTo(observer.Position, nextCell);
            }

            if (data.State != MSFAwarenessState.Unaware && data.LastKnownPosition.IsValid
                && data.LastKnownPosition != observer.Position)
            {
                return AngleTo(observer.Position, data.LastKnownPosition);
            }

            float time = now / 60f;
            return Mathf.Repeat(
                observer.Rotation.AsAngle + Mathf.Sin(time * 0.9f + data.SweepPhase) * 40f,
                360f);
        }

        public static float DetectionRate(Pawn observer, Pawn target, Map map, MedievalStealthSettings settings, float facing)
        {
            if (observer == null || target == null || map == null || !observer.Spawned || !target.Spawned)
                return 0f;

            if (!RestUtility.Awake(observer))
                return 0f;

            float range = ViewRange(observer, settings);
            if (range <= 0f)
                return 0f;

            float distance = (target.Position - observer.Position).LengthHorizontal;
            if (distance > range)
                return 0f;

            float angle = AngleTo(observer.Position, target.Position);
            float delta = Mathf.Abs(Mathf.DeltaAngle(facing, angle));
            float geometry;

            if (distance <= CloseRange)
            {
                if (delta <= PeripheralHalfAngle)
                    geometry = 0.9f;
                else if (MSFGameComponent.IsSneaking(target))
                    geometry = 0f;
                else
                    geometry = SuspiciousBehindFactor;
            }
            else if (delta <= CentralHalfAngle)
            {
                geometry = 1f - (distance / range);
            }
            else if (delta <= PeripheralHalfAngle)
            {
                geometry = 0.35f * (1f - (distance / range));
            }
            else
            {
                return 0f;
            }

            if (geometry <= 0f || !GenSight.LineOfSight(observer.Position, target.Position, map))
                return 0f;

            float visibility = TargetVisibility(target, map, settings);
            if (visibility <= 0f)
                return 0f;

            float blockChance = CoverUtility.CalculateOverallBlockChance(target, observer.Position, map);
            float cover = 1f - Mathf.Clamp01(blockChance * settings.CoverWeight);
            float observerSight = Mathf.Clamp01(observer.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 1f);

            return settings.BaseDetectionRate * geometry * visibility * cover * observerSight;
        }

        public static float TargetVisibility(Pawn target, Map map, MedievalStealthSettings settings)
        {
            float glow = Mathf.Clamp01(map.glowGrid.GroundGlowAt(target.Position));
            float light = Mathf.Lerp(settings.DarknessVisibilityFloor, 1f, glow);

            float movement;
            if (MSFGameComponent.IsSneaking(target))
                movement = settings.SneakVisibilityFactor;
            else if (target.pather != null && target.pather.MovingNow)
                movement = settings.MovingVisibilityFactor;
            else
                movement = settings.StationaryVisibilityFactor;

            float plants = 1f;
            Plant plant = target.Position.GetPlant(map);
            if (plant != null && plant.def.fillPercent > 0f)
            {
                float concealment = Mathf.Clamp(plant.def.fillPercent * plant.Growth * settings.PlantConcealmentWeight, 0f, 0.85f);
                plants = 1f - concealment;
            }

            float size = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.05f, target.BodySize)), 0.3f, 2f);
            return light * movement * plants * size;
        }

        private static float AngleTo(IntVec3 from, IntVec3 to)
        {
            float angle = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
            return angle < 0f ? angle + 360f : angle;
        }
    }
}
