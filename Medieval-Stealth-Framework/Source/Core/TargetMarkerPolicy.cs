namespace MedievalStealth
{
    // Only visual markers explicitly attached to a living, hidden Pawn on
    // the current map. Cell/world markers and other evidence remain native.
    internal static class TargetMarkerPolicy
    {
        internal static bool Suppress(bool enabled, bool currentMapPawn, bool visible) =>
            enabled && currentMapPawn && !visible;
    }
}
