using MedievalStealth;

internal static class LostContactSearchTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        var m = new LostContactSearchMemory();
        Check(!m.TryClaim(10, false, 180, 600, 300, -1, -1, out _, out _), "No knowledge no search");
        m.Observe(42, 25, 20);
        Check(!m.TryClaim(30, true, 180, 600, 300, 80, 100, out _, out _), "Current contact suppresses search");
        Check(m.TryClaim(40, false, 180, 600, 300, 80, 100, out int cell, out int token) && cell == 25,
            "Last seen preferred over sound");
        Check(m.Active(token, 339) && !m.Active(token, 340), "Hard deadline");
        m.Finish(token);
        Check(!m.TryClaim(100, false, 180, 600, 300, 80, 100, out _, out _), "Cooldown");
        m.Observe(42, 30, 640);
        Check(m.TryClaim(641, false, 180, 600, 300, -1, -1, out cell, out token) && cell == 30, "New observation permits new search");
        m.Observe(42, 31, 650);
        Check(!m.Active(token, 650), "Reacquisition cancels search");
        var heard = new LostContactSearchMemory();
        Check(heard.TryClaim(10, false, 180, 1, 1, 70, 100, out cell, out token) && cell == 70, "Sound-only approximate cell");
        heard.Finish(token);
        Check(!heard.TryClaim(12, false, 180, 1, 1, 70, 100, out _, out _), "Same sound cannot repeat");
        var expired = new LostContactSearchMemory();
        expired.Observe(1, 30, 5);
        Check(!expired.TryClaim(500, false, 180, 1, 1, -1, -1, out _, out _), "Expired history not used");
        Console.WriteLine("MFSF lost-contact search: immutable evidence, one-shot claim, cooldown, deadline and reacquisition passed.");
    }
}
