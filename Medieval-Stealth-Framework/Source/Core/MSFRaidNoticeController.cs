using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MedievalStealth
{
    // No live Pawn references are retained by the pending notice ledger.
    public sealed class MSFPendingRaidNotice : IExposable
    {
        internal List<int> Members = new List<int>();
        internal string Label, Text, FactionLabel;
        internal int Created, SeenX = -1, SeenZ = -1;
        internal bool Discovered;

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Members, "members", LookMode.Value);
            Scribe_Values.Look(ref Label, "label");
            Scribe_Values.Look(ref Text, "text");
            Scribe_Values.Look(ref FactionLabel, "factionLabel");
            Scribe_Values.Look(ref Created, "created", 0);
            Scribe_Values.Look(ref SeenX, "seenX", -1);
            Scribe_Values.Look(ref SeenZ, "seenZ", -1);
            Scribe_Values.Look(ref Discovered, "discovered", false);
        }
    }

    internal sealed class MSFRaidNoticeController
    {
        private readonly Map map;
        private List<MSFPendingRaidNotice> pending = new List<MSFPendingRaidNotice>();
        private readonly Dictionary<int, MSFPendingRaidNotice> byPawn = new Dictionary<int, MSFPendingRaidNotice>();
        private int nextAllowed, cursor;
        internal MSFRaidNoticeController(Map map) { this.map = map; }

        internal bool TryQueue(List<int> members, string label, string text, int now)
        {
            if (members == null || members.Count == 0 || pending.Count >= 32 || members.Count > 2048)
                return false;
            foreach (int id in members)
                if (byPawn.ContainsKey(id)) return false;
            var raid = new MSFPendingRaidNotice
            { Members = new List<int>(members), Label = label, Text = text, Created = now };
            pending.Add(raid);
            foreach (int id in raid.Members) byPawn[id] = raid;
            return true;
        }

        internal bool WaitingFor(int pawnId) => byPawn.TryGetValue(pawnId, out var raid) && !raid.Discovered;

        internal void Discover(int pawnId, bool sharedWitness, bool confirmed, IntVec3 cell, string factionLabel)
        {
            if (!byPawn.TryGetValue(pawnId, out var raid) || raid.Discovered ||
                !RaidNoticePolicy.CanDiscover(sharedWitness, confirmed, true) || !cell.InBounds(map)) return;
            raid.Discovered = true;
            raid.SeenX = cell.x; raid.SeenZ = cell.z;
            raid.FactionLabel = factionLabel;
        }

        internal void Tick(MedievalStealthSettings config, bool enabled, int now)
        {
            if (pending.Count == 0) { cursor = 0; return; }
            // At most one ledger entry inspected per tick; never scans map Pawns.
            if (cursor >= pending.Count) cursor = 0;
            var raid = pending[cursor];
            if (enabled && RaidNoticePolicy.IsExpired(raid.Discovered, now, raid.Created, config.RaidNoticeRetentionTicks))
            {
                RemoveAt(cursor);
                return;
            }
            if (!RaidNoticePolicy.CanDeliver(raid.Discovered, enabled, now, nextAllowed))
            {
                cursor++;
                return;
            }
            string label = "MFSF_RaidDiscoveredLabel".Translate();
            string text = raid.Discovered && config.RaidNoticeShowFaction && !string.IsNullOrEmpty(raid.FactionLabel)
                ? "MFSF_RaidDiscoveredFaction".Translate(raid.FactionLabel)
                : "MFSF_RaidDiscoveredText".Translate();
            if (!enabled || config.RaidNoticeOriginalText)
            {
                if (!string.IsNullOrEmpty(raid.Label)) label = raid.Label;
                if (!string.IsNullOrEmpty(raid.Text)) text = raid.Text;
            }
            var cell = new IntVec3(raid.SeenX, 0, raid.SeenZ);
            // Never attach original live enemy look targets, even with original text enabled.
            var targets = raid.Discovered && cell.InBounds(map)
                ? new LookTargets(new TargetInfo(cell, map)) : null;
            RemoveAt(cursor);
            nextAllowed = RaidNoticePolicy.NextDelivery(now, config.RaidNoticeIntervalTicks);
            Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.ThreatBig, targets);
            if (enabled && config.RaidNoticePause) Find.TickManager.Pause();
        }

        private void RemoveAt(int index)
        {
            var raid = pending[index];
            foreach (int id in raid.Members)
                if (byPawn.TryGetValue(id, out var current) && current == raid) byPawn.Remove(id);
            pending.RemoveAt(index);
        }

        internal int FlushForRemoval()
        {
            int count = 0;
            // Restore deferred warnings as native letters, no live targets.
            while (pending.Count > 0)
            {
                var raid = pending[0];
                string label = string.IsNullOrEmpty(raid.Label) ? "MFSF_RaidDiscoveredLabel".Translate().ToString() : raid.Label;
                string text = string.IsNullOrEmpty(raid.Text) ? "MFSF_RemovalRestoredRaid".Translate().ToString() : raid.Text;
                Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.ThreatBig);
                RemoveAt(0);
                count++;
            }
            byPawn.Clear();
            nextAllowed = cursor = 0;
            return count;
        }

        internal void ExposeData()
        {
            Scribe_Collections.Look(ref pending, "MFSF_pendingRaidNotices_v1", LookMode.Deep);
            Scribe_Values.Look(ref nextAllowed, "MFSF_nextRaidNoticeTick", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                pending ??= new List<MSFPendingRaidNotice>();
                byPawn.Clear(); cursor = 0;
                pending.RemoveAll(raid => raid == null || raid.Members == null || raid.Members.Count == 0);
                foreach (var raid in pending)
                    foreach (int id in raid.Members) byPawn[id] = raid;
            }
        }
    }
}
