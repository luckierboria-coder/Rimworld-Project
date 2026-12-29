using MedievalStealth;

internal static class NpcSneakPolicyTests
{
    internal static void Run()
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        var policy = new GroupNpcSneakPolicy();
        var approach = new NpcSneakContext(NpcSneakPhase.AssaultApproach, true, false, false, false);
        Check(policy.Decide(in approach) == NpcSneakDecision.Enter, "Selected raid must enter");
        var steady = new NpcSneakContext(NpcSneakPhase.AssaultApproach, true, false, false, true);
        Check(policy.Decide(in steady) == NpcSneakDecision.Keep, "No redundant state change");
        foreach (var context in new[] {
            new NpcSneakContext(NpcSneakPhase.AssaultApproach, false, false, false, true),
            new NpcSneakContext(NpcSneakPhase.AssaultApproach, true, true, false, true),
            new NpcSneakContext(NpcSneakPhase.AssaultApproach, true, false, true, true),
            new NpcSneakContext(NpcSneakPhase.Other, true, false, false, true) })
        {
            Check(policy.Decide(in context) == NpcSneakDecision.Exit, "Normal/contact/combat/other phase must exit");
        }
        Check(!NpcSneakGroupChoice.Choose(1, 2, 0f), "Zero probability");
        Check(NpcSneakGroupChoice.Choose(1, 2, 1f), "Full probability");
        int hits = 0;
        for (int i = 0; i < 10000; i++)
        {
            bool first = NpcSneakGroupChoice.Choose(7, i, 0.25f);
            Check(first == NpcSneakGroupChoice.Choose(7, i, 0.25f), "Stable group draw");
            if (first) hits++;
        }
        Check(hits > 2200 && hits < 2800, "Group draws should approximate the configured probability");
        Check(NpcSneakGroupChoice.Apply(NpcSneakDecision.Keep, true), "Keep active");
        Check(!NpcSneakGroupChoice.Apply(NpcSneakDecision.Keep, false), "Keep inactive");
        Check(NpcSneakGroupChoice.Apply(NpcSneakDecision.Enter, false), "Enter");
        Check(!NpcSneakGroupChoice.Apply(NpcSneakDecision.Exit, true), "Exit");
        NpcSneakPolicies.Active = null;
        Check(NpcSneakPolicies.Active is GroupNpcSneakPolicy, "Reset policy");
        Console.WriteLine("MFSF NPC sneak policy: stable group draw, phase/contact exits and explicit state transitions passed.");
    }
}
