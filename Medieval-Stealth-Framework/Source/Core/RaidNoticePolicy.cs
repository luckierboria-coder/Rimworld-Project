using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // Pure notice gate. Only a verified player/allied witness can release it.
    internal static class RaidNoticePolicy
    {
        internal static bool CanDiscover(bool eligibleWitness, bool confirmed, bool member) =>
            eligibleWitness && confirmed && member;

        internal static bool CanDeliver(bool discovered, bool enabled, int now, int nextAllowed) =>
            (!enabled || discovered) && now >= nextAllowed;

        internal static bool IsExpired(bool discovered, int now, int created, int retention) =>
            !discovered && (long)now - created > Math.Clamp(retention, 1, 6000000);

        internal static int NextDelivery(int now, int interval) =>
            (int)Math.Min(int.MaxValue, (long)now + Math.Clamp(interval, 0, 60000));
    }
}
