using System;

namespace MedievalStealth
{
    /// <summary>
    /// Pure-data NPC telescope policies. No Verse types so the rules remain
    /// deterministic and testable without the game assembly.
    /// Tech levels follow RimWorld's TechLevel ordering: 0 Undefined,
    /// 1 Neolithic, 2 Medieval, 3 Industrial, 4 Spacer, 5 Ultra, 6 Archotech.
    /// </summary>
    internal static class TelescopeNpcPolicy
    {
        internal const int MedievalTechLevel = 2;

        // Raiders, defenders, patrols and lookout guards are fighters. Traders,
        // caravans and ordinary visitors are excluded by default.
        internal static bool EligibleCarrier(bool humanlike, bool isFighter, bool isTrader,
            bool isPrisoner, bool isPlayerFaction, bool isColonist, int factionTechLevel) =>
            humanlike && isFighter && !isTrader && !isPrisoner &&
            !isPlayerFaction && !isColonist && factionTechLevel >= MedievalTechLevel;

        internal static bool ShouldCarry(bool eligible, float chance, float roll) =>
            eligible && chance > 0f && roll >= 0f && roll < chance;

        // Deterministic per-Pawn roll so generated inventory never depends on
        // global RNG ordering. Returns [0, 1).
        internal static float RollFor(int pawnThingId, int kindShortHash)
        {
            unchecked
            {
                uint mixed = (uint)pawnThingId * 73856093u ^ (uint)kindShortHash * 19349663u;
                mixed ^= mixed >> 13;
                mixed *= 1274126177u;
                mixed ^= mixed >> 16;
                return (mixed % 10000u) / 10000f;
            }
        }

        // Rotates a base aim direction by 90 degrees per observation cycle so
        // idle NPCs switch sectors instead of staring at one cell forever.
        internal static void RotateDirection(int cycle, int baseX, int baseZ,
            out int dirX, out int dirZ)
        {
            switch (((cycle % 4) + 4) % 4)
            {
                case 1: dirX = -baseZ; dirZ = baseX; break;
                case 2: dirX = -baseX; dirZ = -baseZ; break;
                case 3: dirX = baseZ; dirZ = -baseX; break;
                default: dirX = baseX; dirZ = baseZ; break;
            }
        }

        internal static bool CanStartObservation(bool autoUseEnabled, bool capable, bool inCombat,
            bool busy, bool alreadyObserving, bool onCooldown) =>
            autoUseEnabled && capable && !inCombat && !busy && !alreadyObserving && !onCooldown;

        internal static int ClampObservationTicks(int configured) =>
            Math.Clamp(configured, 120, 6000);

        internal static int CooldownUntil(int now, int observationTicks, int cooldownTicks) =>
            (int)Math.Min(int.MaxValue, (long)now + ClampObservationTicks(observationTicks) +
                Math.Clamp(cooldownTicks, 0, 60000));

        internal static bool IsIdleJobName(string jobDefName) =>
            string.IsNullOrEmpty(jobDefName) || jobDefName == "Wait" || jobDefName == "Wait_Wander" ||
            jobDefName == "Wait_MaintainPosture" || jobDefName == "GotoWander" || jobDefName == "Wait_Combat";

        // Deterministic static aim point for NPCs without a legal target. Never
        // reads hidden Pawn positions: it only projects from the Pawn's own
        // position, its facing or the public map center, clamped into bounds.
        internal static void StaticAimCell(int originX, int originZ, int dirX, int dirZ,
            int centerX, int centerZ, int width, int height, int distance,
            out int targetX, out int targetZ)
        {
            int dx = dirX, dz = dirZ;
            if (dx == 0 && dz == 0)
            {
                dx = centerX - originX;
                dz = centerZ - originZ;
            }
            if (dx == 0 && dz == 0) { dx = 0; dz = 1; }
            double length = Math.Sqrt((double)dx * dx + (double)dz * dz);
            if (length < 1e-6) { dx = 0; dz = 1; length = 1; }
            if (distance < 1) distance = 1;
            targetX = originX + (int)Math.Round(dx / length * distance);
            targetZ = originZ + (int)Math.Round(dz / length * distance);
            targetX = Math.Clamp(targetX, 0, Math.Max(0, width - 1));
            targetZ = Math.Clamp(targetZ, 0, Math.Max(0, height - 1));
            if (targetX == originX && targetZ == originZ)
            {
                // The projection was clamped back onto the origin (map edge).
                // Step back along the opposite direction so the aim cell stays
                // distinct whenever the map has more than one cell.
                int backX = dx > 0 ? -1 : dx < 0 ? 1 : 0;
                int backZ = dz > 0 ? -1 : dz < 0 ? 1 : 0;
                targetX = Math.Clamp(originX + backX, 0, Math.Max(0, width - 1));
                if (targetX == originX)
                    targetZ = Math.Clamp(originZ + backZ, 0, Math.Max(0, height - 1));
                if (targetX == originX && targetZ == originZ)
                {
                    targetX = Math.Clamp(originX + 1, 0, Math.Max(0, width - 1));
                    if (targetX == originX)
                        targetZ = Math.Clamp(originZ + 1, 0, Math.Max(0, height - 1));
                }
            }
        }
    }
}
