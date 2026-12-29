using MedievalStealth;

internal static class SneakMovementTests
{
    internal static void Run()
    {
        static void Equal(float expected, float actual)
        {
            if (Math.Abs(expected - actual) > 0.0001f || !float.IsFinite(actual))
                throw new InvalidOperationException($"Expected {expected}, actual {actual}");
        }
        Equal(20f, SneakMovementPolicy.Apply(20f, false, 0.65f));
        Equal(20f / 0.65f, SneakMovementPolicy.Apply(20f, true, 0.65f));
        Equal(20f, SneakMovementPolicy.Apply(20f, true, 1f));
        Equal(20f, SneakMovementPolicy.Apply(20f, true, 2f));
        Equal(400f, SneakMovementPolicy.Apply(20f, true, 0f));
        Equal(20f / 0.65f, SneakMovementPolicy.Apply(20f, true, float.NaN));
        Equal(0f, SneakMovementPolicy.Apply(0f, true, 0.65f));
        Equal(-1f, SneakMovementPolicy.Apply(-1f, true, 0.65f));
        Console.WriteLine("MFSF sneak movement: vanilla pass-through, speed scaling and safe input bounds passed.");
    }
}
