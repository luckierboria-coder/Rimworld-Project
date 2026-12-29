using System.Collections.Generic;

namespace MedievalStealth
{
    // Pure, allocation-free policy helper. The game adapter supplies only
    // factions whose current relation is Ally; neutral factions are excluded.
    internal static class FactionSharingPolicy
    {
        internal static void Fill(int ownerFactionId, bool shareAllies,
            List<int> alliedFactionIds, List<int> output)
        {
            output.Clear();
            output.Add(ownerFactionId);
            if (!shareAllies || alliedFactionIds == null) return;
            for (int i = 0; i < alliedFactionIds.Count; i++)
            {
                int id = alliedFactionIds[i];
                if (id == ownerFactionId || output.Contains(id)) continue;
                output.Add(id);
            }
        }
    }
}
