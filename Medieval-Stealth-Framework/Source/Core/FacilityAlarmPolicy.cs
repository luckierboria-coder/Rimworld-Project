using System;
using System.Collections.Generic;

namespace MedievalStealth
{
    // A map-level group ledger merges discoveries from multiple facilities.
    // Keys are faction/Lord IDs only; no Pawn reference or position survives.
    internal sealed class FacilityAlarmPolicy
    {
        internal const int MaxGroups = 256;
        private readonly List<string> expired = new List<string>();

        internal bool TryClaim(Dictionary<string, int> groups, string group, int now,
            int cooldown, int interval, ref int nextAllowed)
        {
            if (groups == null || string.IsNullOrEmpty(group) || now < nextAllowed) return false;
            if (groups.TryGetValue(group, out int until) && now < until) return false;
            if (groups.Count >= MaxGroups && !groups.ContainsKey(group))
            {
                expired.Clear();
                foreach (var pair in groups)
                    if (now >= pair.Value) expired.Add(pair.Key);
                foreach (string key in expired) groups.Remove(key);
                if (groups.Count >= MaxGroups) return false;
            }
            groups[group] = End(now, Math.Clamp(cooldown, 1, 6000000));
            nextAllowed = End(now, Math.Clamp(interval, 0, 60000));
            return true;
        }

        internal static string GroupKey(int faction, int lord) => faction + ":" + lord;

        private static int End(int now, int ticks) =>
            (int)Math.Min(int.MaxValue, (long)now + ticks);
    }
}
