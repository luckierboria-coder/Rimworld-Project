namespace MedievalStealth
{
    // A conservative attribution rule: only text emitted synchronously during
    // damage to a hidden Pawn, on its map and close to its sampled position.
    internal static class DamageTextPolicy
    {
        internal static bool Suppress(bool active, bool hiddenVictim, bool sameMap, float dx, float dz) =>
            active && hiddenVictim && sameMap && float.IsFinite(dx) && float.IsFinite(dz) &&
            dx * dx + dz * dz <= 1.5625f;
    }
}
