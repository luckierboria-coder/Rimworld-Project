using System;

namespace MedievalStealth
{
    // Transient, per existing observer. Never retain live target references.
    internal sealed class CombatContactLease
    {
        private int targetId = -1, unseenSince = -1, nextCheck;

        internal static bool IsAttackJob(string defName) =>
            defName == "AttackMelee" || defName == "AttackStatic";

        internal bool ShouldCheck(int id, int now) => id != targetId || now >= nextCheck;

        internal bool Sample(int id, int now, bool confirmed, bool busy, int grace, int interval)
        {
            if (id != targetId)
            {
                targetId = id;
                unseenSince = -1;
            }
            nextCheck = End(now, Math.Clamp(interval, 1, 600));
            if (confirmed)
            {
                unseenSince = -1;
                return false;
            }
            if (unseenSince < 0 || now < unseenSince) unseenSince = now;
            if (busy || (long)now - unseenSince < Math.Clamp(grace, 0, 6000)) return false;
            return true;
        }

        internal void Reset()
        {
            targetId = unseenSince = -1;
            nextCheck = 0;
        }

        private static int End(int now, int delay) =>
            (int)Math.Min(int.MaxValue, (long)now + delay);
    }
}
