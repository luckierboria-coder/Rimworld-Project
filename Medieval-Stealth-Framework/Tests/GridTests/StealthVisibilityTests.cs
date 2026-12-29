using MedievalStealth;

internal static class StealthVisibilityTests
{
    internal static void Run()
    {
        static float V(bool sneak, bool move, float glow = 1f, float plants = 0f,
            float cover = 0f, float body = 1f, float minimum = 0.05f) =>
            StealthVisibilityPolicy.Evaluate(sneak, move,
                1f, 0.6f, 0.4f, 0.25f, glow, 0.25f, plants, 0.35f,
                cover, 0.5f, body, 0.3f, 2f, minimum);
        static void Equal(float expected, float actual)
        {
            if (!float.IsFinite(actual) || Math.Abs(expected - actual) > 0.0001f)
                throw new InvalidOperationException($"Visibility expected {expected}, actual {actual}");
        }
        Equal(1f, V(false, true));
        Equal(0.6f, V(false, false));
        Equal(0.4f, V(true, true));
        Equal(0.25f, V(true, false));
        Equal(0.25f, V(false, true, glow: 0f));
        Equal(0.35f, V(false, true, plants: 1f));
        Equal(0.5f, V(false, true, cover: 1f));
        Equal(0.0875f, V(false, true, glow: 0f, plants: 1f));
        Equal(0.05f, V(true, false, glow: 0f, plants: 1f, cover: 1f));
        Equal(0.15f, V(true, false, glow: 0f, plants: 1f, cover: 1f, minimum: 0.15f));
        Equal(2f, V(false, true, body: 100f));
        Equal(0.3f, V(false, true, body: 0f));
        Equal(1f, V(false, true, glow: float.NaN, plants: float.NaN, cover: float.NaN, body: float.NaN));
        Equal(0.25f, V(false, true, glow: -10f, plants: -2f, cover: -3f));
        float custom = StealthVisibilityPolicy.Evaluate(true, false,
            1f, 0.6f, 0.4f, 0.8f, 1f, 0.25f, 0f, 0.35f,
            0f, 0.5f, 1f, 0.3f, 2f, 0.05f);
        Equal(0.8f, custom);
        Console.WriteLine("MFSF stealth visibility: four movement states, environment composition, floor, body size and invalid-input checks passed.");
    }
}
