using MedievalStealth;

internal static class WitnessHintTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var hints = new WitnessHintCache(1);
        Check(!hints.TryGet(1, 2, out _, out _), "Empty cache");
        hints.Remember(1, 2, 3, 4);
        Check(hints.TryGet(1, 2, out int faction, out int witness) && faction == 3 && witness == 4,
            "Successful witness hint");
        Check(!hints.TryGet(2, 2, out _, out _), "Faction key isolation");
        Check(!hints.TryGet(1, 3, out _, out _), "Target key isolation");
        hints.Remember(9, 8, 7, 6);
        Check(!hints.TryGet(1, 2, out _, out _), "Collision evicts without returning a false match");
        hints.Forget(1, 2);
        Check(hints.TryGet(9, 8, out faction, out witness) && faction == 7 && witness == 6,
            "Forget cannot delete unrelated collision");
        hints.Forget(9, 8);
        Check(!hints.TryGet(9, 8, out _, out _), "Forget");
        hints.Remember(1, 2, 3, 4);
        hints.Clear();
        Check(!hints.TryGet(1, 2, out _, out _), "Map reset");
        // Independent reverse index withdrawal: a stored hint is not proof.
        var index = new FactionContactIndex();
        index.Replace(4, 3, new HashSet<int> { 2 });
        hints.Remember(1, 2, 3, 4);
        index.Remove(4);
        Check(hints.TryGet(1, 2, out faction, out witness) &&
            !index.TryGetWitnesses(faction, 2, out _), "Stale hint requires index revalidation");
        Console.WriteLine("MFSF witness hint tests passed.");
    }
}
