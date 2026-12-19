using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Per-map symmetric perception. Every eligible Pawn can observe hostile Pawns;
    /// observers are staggered and only inspect cells in their local view radius.
    /// </summary>
    public sealed class MSFMapComponent : MapComponent
    {
        private readonly Dictionary<int, MSFObserverData> observers = new Dictionary<int, MSFObserverData>();

        public MSFMapComponent(Map map) : base(map)
        {
        }

        public static MSFMapComponent Get(Map map)
        {
            return map?.GetComponent<MSFMapComponent>();
        }

        // Retired prototype: the new sight adapter is not yet a combat policy.
        public bool IsActive => false;

        public float MeterFor(Pawn observer, Pawn target)
        {
            if (observer == null || !observers.TryGetValue(observer.thingIDNumber, out var data))
                return 0f;
            return data.MeterFor(target);
        }

        public bool Knows(Pawn observer, Pawn target)
        {
            if (observer == null || target == null || !observers.TryGetValue(observer.thingIDNumber, out var data))
                return false;

            if (data.MeterFor(target) >= 0.999f)
                return true;

            if (data.LastSeenTicks.TryGetValue(target.thingIDNumber, out int seenTick))
                return Find.TickManager.TicksGame - seenTick <= MedievalStealthMod.Config.KnowledgeMemoryTicks;

            return false;
        }


        public override void MapComponentOnGUI()
        {
            if (!IsActive || !MedievalStealthMod.Config.ShowDetectionMeters || Find.CurrentMap != map)
                return;

            foreach (KeyValuePair<int, MSFObserverData> pair in observers)
            {
                MSFObserverData data = pair.Value;
                Pawn pawn = data.Observer;
                if (pawn == null || !pawn.Spawned || pawn.Position.Fogged(map))
                    continue;

                if (data.FocusMeter <= 0.01f && data.State == MSFAwarenessState.Unaware)
                    continue;

                Vector2 pos = GenMapUI.LabelDrawPosFor(pawn, 0.75f);
                Rect rect = new Rect(pos.x - 21f, pos.y - 3f, 42f, 6f);
                Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.65f));

                Rect fill = rect.ContractedBy(1f);
                fill.width *= Mathf.Clamp01(data.FocusMeter);
                if (fill.width > 0f)
                    Widgets.DrawBoxSolid(fill, ColorForState(data.State));

                if (Find.Selector.IsSelected(pawn))
                {
                    GameFont oldFont = Text.Font;
                    TextAnchor oldAnchor = Text.Anchor;
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.UpperCenter;
                    string stateLabel = StateLabel(data.State).Translate().ToString();
                    Widgets.Label(
                        new Rect(pos.x - 75f, pos.y + 4f, 150f, 22f),
                        stateLabel + " " + Mathf.RoundToInt(data.FocusMeter * 100f) + "%");
                    Text.Anchor = oldAnchor;
                    Text.Font = oldFont;
                }
            }
        }

        private static Color ColorForState(MSFAwarenessState state)
        {
            switch (state)
            {
                case MSFAwarenessState.Suspicious:
                    return new Color(1f, 0.82f, 0.2f, 0.95f);
                case MSFAwarenessState.Searching:
                    return new Color(1f, 0.48f, 0.12f, 0.95f);
                case MSFAwarenessState.Alert:
                    return new Color(0.95f, 0.12f, 0.12f, 1f);
                default:
                    return new Color(0.85f, 0.85f, 0.85f, 0.9f);
            }
        }

        private static string StateLabel(MSFAwarenessState state)
        {
            switch (state)
            {
                case MSFAwarenessState.Suspicious: return "MSF_State_Suspicious";
                case MSFAwarenessState.Searching: return "MSF_State_Searching";
                case MSFAwarenessState.Alert: return "MSF_State_Alert";
                default: return "MSF_State_Unaware";
            }
        }

        public override void MapComponentTick()
        {
            if (!IsActive || Find.TickManager == null)
                return;

            int now = Find.TickManager.TicksGame;
            int interval = Mathf.Clamp(MedievalStealthMod.Config.UpdateIntervalTicks, 5, 120);
            float dtSeconds = interval / 60f;
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn observer = pawns[i];
                if (observer == null)
                    continue;

                if ((observer.thingIDNumber + now) % interval != 0)
                    continue;

                if (!CanObserve(observer))
                {
                    observers.Remove(observer.thingIDNumber);
                    continue;
                }

                if (!observers.TryGetValue(observer.thingIDNumber, out MSFObserverData data))
                {
                    data = new MSFObserverData(observer);
                    observers.Add(observer.thingIDNumber, data);
                }

                UpdateObserver(data, now, dtSeconds, interval);
            }
        }

        private bool CanObserve(Pawn pawn)
        {
            if (MSFObserverFilter.IsExcludedObserver(pawn)) return false;
            if (!pawn.Spawned || pawn.Dead || pawn.Downed || pawn.IsPrisoner || pawn.Faction == null)
                return false;

            if (!RestUtility.Awake(pawn))
                return false;

            float sight = pawn.health?.capacities?.GetLevel(PawnCapacityDefOf.Sight) ?? 1f;
            return sight > 0.01f;
        }

        private void UpdateObserver(MSFObserverData data, int now, float dtSeconds, int interval)
        {
            Pawn observer = data.Observer;
            MSFPerception.UpdateFacing(data, dtSeconds, now);
            data.ProcessedTargets.Clear();

            int radius = Mathf.CeilToInt(MSFPerception.ViewRange(observer, MedievalStealthMod.Config));
            IntVec3 origin = observer.Position;

            int minX = Mathf.Max(0, origin.x - radius);
            int maxX = Mathf.Min(map.Size.x - 1, origin.x + radius);
            int minZ = Mathf.Max(0, origin.z - radius);
            int maxZ = Mathf.Min(map.Size.z - 1, origin.z + radius);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    IntVec3 cell = new IntVec3(x, 0, z);
                    List<Thing> things = map.thingGrid.ThingsListAtFast(cell);
                    for (int j = 0; j < things.Count; j++)
                    {
                        if (!(things[j] is Pawn target) || target == observer || target.Dead || target.Downed || target.Faction == null)
                            continue;

                        if (!observer.HostileTo(target.Faction))
                            continue;

                        int targetId = target.thingIDNumber;
                        data.ProcessedTargets.Add(targetId);
                        UpdateTargetMeter(data, observer, target, now, dtSeconds);
                    }
                }
            }

            data.TemporaryKeys.Clear();
            foreach (KeyValuePair<int, float> pair in data.Meters)
            {
                if (!data.ProcessedTargets.Contains(pair.Key))
                    data.TemporaryKeys.Add(pair.Key);
            }

            for (int i = 0; i < data.TemporaryKeys.Count; i++)
                DecayMeter(data, data.TemporaryKeys[i], dtSeconds);

            RecalculateFocus(data, now);
            PruneMemory(data, now, interval);
        }

        private void UpdateTargetMeter(MSFObserverData data, Pawn observer, Pawn target, int now, float dtSeconds)
        {
            int id = target.thingIDNumber;
            float current = data.MeterFor(target);
            float rate = MSFPerception.DetectionRate(observer, target, map, MedievalStealthMod.Config, data.Facing);

            if (rate > 0f)
            {
                current += rate * dtSeconds;
                if (current >= 1f)
                {
                    data.LastSeenTicks[id] = now;
                    data.LastKnownPosition = target.Position;
                }
            }
            else
            {
                current -= MedievalStealthMod.Config.DetectionDecayPerSecond * dtSeconds;
            }

            current = Mathf.Clamp01(current);
            if (current <= 0.001f)
                data.Meters.Remove(id);
            else
                data.Meters[id] = current;
        }

        private void DecayMeter(MSFObserverData data, int targetId, float dtSeconds)
        {
            if (!data.Meters.TryGetValue(targetId, out float current))
                return;

            current = Mathf.Max(0f, current - MedievalStealthMod.Config.DetectionDecayPerSecond * dtSeconds);
            if (current <= 0.001f)
                data.Meters.Remove(targetId);
            else
                data.Meters[targetId] = current;
        }

        private static void RecalculateFocus(MSFObserverData data, int now)
        {
            data.FocusMeter = 0f;
            foreach (float meter in data.Meters.Values)
            {
                if (meter > data.FocusMeter)
                    data.FocusMeter = meter;
            }

            if (data.FocusMeter >= 0.999f)
            {
                data.State = MSFAwarenessState.Alert;
                data.AlertUntilTick = now + 300;
            }
            else if (now < data.AlertUntilTick)
            {
                data.State = MSFAwarenessState.Searching;
            }
            else if (data.FocusMeter >= 0.30f)
            {
                data.State = MSFAwarenessState.Suspicious;
            }
            else
            {
                data.State = MSFAwarenessState.Unaware;
            }
        }

        private static void PruneMemory(MSFObserverData data, int now, int interval)
        {
            if (now % 250 != 0)
                return;

            data.TemporaryKeys.Clear();
            foreach (KeyValuePair<int, int> pair in data.LastSeenTicks)
            {
                if (now - pair.Value > MedievalStealthMod.Config.KnowledgeMemoryTicks * 3)
                    data.TemporaryKeys.Add(pair.Key);
            }

            for (int i = 0; i < data.TemporaryKeys.Count; i++)
                data.LastSeenTicks.Remove(data.TemporaryKeys[i]);
        }
    }
}
