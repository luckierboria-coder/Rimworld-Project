using System;

namespace MedievalStealth
{
    public enum NpcSneakDecision { Keep, Enter, Exit }
    public enum NpcSneakPhase { Other, AssaultApproach }

    // Deliberately no Pawn, Map, target Thing or coordinates in the policy contract.
    public readonly struct NpcSneakContext
    {
        public readonly NpcSneakPhase Phase;
        public readonly bool GroupChoseSneak, GroupEngaged, OwnCombat, CurrentlySneaking;
        public NpcSneakContext(NpcSneakPhase phase, bool groupChoseSneak,
            bool groupEngaged, bool ownCombat, bool currentlySneaking)
        {
            Phase = phase;
            GroupChoseSneak = groupChoseSneak;
            GroupEngaged = groupEngaged;
            OwnCombat = ownCombat;
            CurrentlySneaking = currentlySneaking;
        }
    }

    public interface INpcSneakPolicy
    {
        NpcSneakDecision Decide(in NpcSneakContext context);
    }

    public sealed class GroupNpcSneakPolicy : INpcSneakPolicy
    {
        public NpcSneakDecision Decide(in NpcSneakContext context)
        {
            bool desired = context.Phase == NpcSneakPhase.AssaultApproach &&
                context.GroupChoseSneak && !context.GroupEngaged && !context.OwnCombat;
            return desired == context.CurrentlySneaking ? NpcSneakDecision.Keep :
                desired ? NpcSneakDecision.Enter : NpcSneakDecision.Exit;
        }
    }

    public static class NpcSneakPolicies
    {
        private static readonly INpcSneakPolicy DefaultPolicy = new GroupNpcSneakPolicy();
        private static INpcSneakPolicy active = DefaultPolicy;
        public static INpcSneakPolicy Active
        {
            get => active;
            set => active = value ?? DefaultPolicy;
        }
    }

    public static class NpcSneakGroupChoice
    {
        // Stable pseudo-random draw per map/lord, without consuming vanilla Rand.
        public static bool Choose(int mapId, int lordId, float probability)
        {
            float p = float.IsFinite(probability) ? Math.Clamp(probability, 0f, 1f) : 0.25f;
            uint value;
            unchecked
            {
                value = (uint)mapId * 0x9E3779B9u ^ (uint)lordId * 0x85EBCA6Bu ^ 0xC2B2AE35u;
                value ^= value >> 16; value *= 0x7FEB352Du;
                value ^= value >> 15; value *= 0x846CA68Bu;
                value ^= value >> 16;
            }
            return value / 4294967296.0 < p;
        }

        public static bool Apply(NpcSneakDecision decision, bool previous) =>
            decision == NpcSneakDecision.Enter || (decision == NpcSneakDecision.Keep && previous);
    }
}
