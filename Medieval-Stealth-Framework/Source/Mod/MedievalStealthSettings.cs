using Verse;

namespace MedievalStealth
{
    public sealed class MedievalStealthSettings : ModSettings
    {
        public bool Enabled = true;
        public bool ShowDetectionMeters = true;
        public float SneakSpeedFactor = 0.65f;
        public float ViewRange = 24f;
        public float BaseDetectionRate = 0.22f;
        public float DetectionDecayPerSecond = 0.12f;
        public float DarknessVisibilityFloor = 0.25f;
        public float SneakVisibilityFactor = 0.30f;
        public float MovingVisibilityFactor = 0.85f;
        public float StationaryVisibilityFactor = 0.55f;
        public float PlantConcealmentWeight = 0.75f;
        public float CoverWeight = 0.75f;
        public int UpdateIntervalTicks = 30;
        public int KnowledgeMemoryTicks = 180;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Enabled, "enabled", true);
            Scribe_Values.Look(ref ShowDetectionMeters, "showDetectionMeters", true);
            Scribe_Values.Look(ref SneakSpeedFactor, "sneakSpeedFactor", 0.65f);
            Scribe_Values.Look(ref ViewRange, "viewRange", 24f);
            Scribe_Values.Look(ref BaseDetectionRate, "baseDetectionRate", 0.22f);
            Scribe_Values.Look(ref DetectionDecayPerSecond, "detectionDecayPerSecond", 0.12f);
            Scribe_Values.Look(ref DarknessVisibilityFloor, "darknessVisibilityFloor", 0.25f);
            Scribe_Values.Look(ref SneakVisibilityFactor, "sneakVisibilityFactor", 0.30f);
            Scribe_Values.Look(ref MovingVisibilityFactor, "movingVisibilityFactor", 0.85f);
            Scribe_Values.Look(ref StationaryVisibilityFactor, "stationaryVisibilityFactor", 0.55f);
            Scribe_Values.Look(ref PlantConcealmentWeight, "plantConcealmentWeight", 0.75f);
            Scribe_Values.Look(ref CoverWeight, "coverWeight", 0.75f);
            Scribe_Values.Look(ref UpdateIntervalTicks, "updateIntervalTicks", 30);
            Scribe_Values.Look(ref KnowledgeMemoryTicks, "knowledgeMemoryTicks", 180);
        }
    }
}
