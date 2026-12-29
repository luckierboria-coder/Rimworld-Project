namespace MedievalStealth
{
    internal static class PresentationBoundaryPolicy
    {
        // Missing or out-of-scope adapter preserves native presentation.
        // A supported map rebuilding its caches must not flash hidden Pawns.
        internal static bool Allows(bool active, bool ownPawn, bool inScope, bool ready,
            bool vanillaFogged, bool confirmed) =>
            !active || ownPawn || !inScope || (ready && !vanillaFogged && confirmed);
    }
}
