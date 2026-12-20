using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace MedievalStealth
{
    internal enum PerfPhase
    {
        MapTick, Initialization, OpacityDrainAudit, DirtyMaskRefresh, MaskBuild,
        PawnSampling, PawnContacts, AttackContactCheck, NoiseDrain, FacilityUpdate,
        Cleanup, MapFrame, FogUpdate, FogDraw, FactionContactQuery, TelescopeUpdate, PresentationCull, Count
    }

    internal enum PerfCounter
    {
        PawnChecks, PawnCandidatesReturned, PawnPairsExamined, FacilityChecks,
        FacilityCandidatesReturned, FacilityPairsExamined, MaskBuilds, DirtyMasksRefreshed,
        AttackChecks, AttackJobsEnded, SearchJobsCreated,
        PawnIndexEntriesExamined, PawnIndexBucketsVisited,
        FacilityIndexEntriesExamined, FacilityIndexBucketsVisited,
        FactionContactQueries, FactionWitnessChecks, FactionWitnessHintHits,
        FactionWitnessHintMisses, FactionLiveLosFallbacks,
        OpacitySourceCandidates, OpacitySourcesQueued, MaskWorkUnits, MaskBuildDeferrals,
        OpacityContactDeferrals, AlliedExplorationCellsExamined,
        TelescopeChecks, TelescopeUpdates, TelescopeMaskBuilds, TelescopeNpcChecks,
        TelescopeNpcStarts, TelescopeNpcStops, Count
    }

    // Fixed-size histogram, exact mean/max, percentile upper bounds.
    // No retention of individual timings and no per-sample allocations.
    internal sealed class TimingHistogram
    {
        private static readonly double[] bounds =
        {
            .001, .005, .01, .025, .05, .1, .25, .5, 1, 2, 4, 8, 16,
            25, 33, 50, 75, 100, 150, 250, 500, 1000, 2000, 5000
        };
        private readonly long[] bins = new long[bounds.Length + 1];
        internal long Count { get; private set; }
        internal double Sum { get; private set; }
        internal double Max { get; private set; }
        internal double Mean => Count == 0 ? 0 : Sum / Count;

        internal void Add(double ms)
        {
            if (!double.IsFinite(ms) || ms < 0) return;
            int lo = 0, hi = bounds.Length;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (ms <= bounds[mid]) hi = mid;
                else lo = mid + 1;
            }
            bins[lo]++;
            Count++;
            Sum += ms;
            Max = Math.Max(Max, ms);
        }

        internal double PercentileUpper(double fraction)
        {
            if (Count == 0) return 0;
            long rank = Math.Max(1, (long)Math.Ceiling(Math.Clamp(fraction, 0d, 1d) * Count));
            long seen = 0;
            for (int i = 0; i < bins.Length; i++)
            {
                seen += bins[i];
                if (seen >= rank) return i < bounds.Length ? Math.Min(bounds[i], Max) : Max;
            }
            return Max;
        }
    }

    // Main-thread map-owned instrumentation. Disabled scopes take no
    // timestamps and allocate no histograms. Reports are explicit user actions.
    internal sealed class PerformanceDiagnostics
    {
        private TimingHistogram[] timings;
        private long[] counters;
        private long started, ended;
        private int startTick, endTick;
        private int gc0, gc1, gc2, endGc0, endGc1, endGc2;
        private long frameCount;
        private double frameSeconds;
        private int lastAutoReportTick;
        internal bool Enabled { get; private set; }

        internal void SetEnabled(bool enabled, int now)
        {
            if (Enabled == enabled) return;
            if (enabled)
            {
                Enabled = true;
                Reset(now);
            }
            else
            {
                CaptureEnd(now);
                Enabled = false;
            }
        }

        internal void Reset(int now)
        {
            timings = null;
            counters = null;
            startTick = endTick = now;
            started = ended = Stopwatch.GetTimestamp();
            gc0 = endGc0 = GC.CollectionCount(0);
            gc1 = endGc1 = GC.CollectionCount(1);
            gc2 = endGc2 = GC.CollectionCount(2);
            frameCount = 0;
            frameSeconds = 0d;
            lastAutoReportTick = now;
        }

        // Lightweight frame pacing sample from the map update loop.
        internal void AddFrame(double seconds)
        {
            if (!Enabled || !double.IsFinite(seconds) || seconds < 0d) return;
            frameCount++;
            frameSeconds += seconds;
        }

        // Rolling capture for unattended diagnosis: returns a report once per
        // interval and starts a fresh window. Pure data, no Verse dependency.
        internal bool TryTakeAutoReport(int now, int intervalTicks, out string report)
        {
            report = null;
            if (!Enabled || intervalTicks < 1) return false;
            if ((long)now - lastAutoReportTick < intervalTicks) return false;
            report = Report(now);
            Reset(now);
            return true;
        }

        private void CaptureEnd(int now)
        {
            endTick = now;
            ended = Stopwatch.GetTimestamp();
            endGc0 = GC.CollectionCount(0);
            endGc1 = GC.CollectionCount(1);
            endGc2 = GC.CollectionCount(2);
        }

        internal Scope Measure(PerfPhase phase) => Enabled
            ? new Scope(this, phase, Stopwatch.GetTimestamp()) : default;

        internal readonly struct Scope : IDisposable
        {
            private readonly PerformanceDiagnostics owner;
            private readonly PerfPhase phase;
            private readonly long start;
            internal Scope(PerformanceDiagnostics owner, PerfPhase phase, long start)
            { this.owner = owner; this.phase = phase; this.start = start; }
            public void Dispose()
            {
                if (owner != null && owner.Enabled)
                    owner.Record(phase, (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency);
            }
        }

        internal void Record(PerfPhase phase, double ms)
        {
            if (!Enabled || phase < 0 || phase >= PerfPhase.Count) return;
            timings ??= new TimingHistogram[(int)PerfPhase.Count];
            (timings[(int)phase] ??= new TimingHistogram()).Add(ms);
        }

        internal void Add(PerfCounter counter, int count = 1)
        {
            if (!Enabled || count <= 0 || counter < 0 || counter >= PerfCounter.Count) return;
            counters ??= new long[(int)PerfCounter.Count];
            counters[(int)counter] += count;
        }

        internal string Report(int now)
        {
            if (started == 0) return "No capture. Enable performance diagnostics first.";
            if (Enabled) CaptureEnd(now);
            double seconds = Math.Max(0d, (ended - started) / (double)Stopwatch.Frequency);
            long ticks = Math.Max(0L, (long)endTick - startTick);
            var output = new StringBuilder();
            output.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "capture={0}, wall={1:F2}s, gameTicks={2}, effective TPS={3:F2} (includes pauses/menus), process-wide GC collections={4}/{5}/{6}",
                Enabled ? "running" : "stopped", seconds, ticks, seconds > 0 ? ticks / seconds : 0,
                endGc0 - gc0, endGc1 - gc1, endGc2 - gc2));
            output.AppendLine("Elapsed milliseconds; P95/P99 histogram upper bounds. Phases are nested, not additive.");
            if (frameCount > 0)
                output.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "frames={0}, avgFrameMs={1:F2}, avgFPS={2:F1}",
                    frameCount, frameSeconds * 1000d / frameCount,
                    frameSeconds > 0d ? frameCount / frameSeconds : 0d));
            if (timings != null)
                for (int i = 0; i < timings.Length; i++)
                {
                    var h = timings[i];
                    if (h == null || h.Count == 0) continue;
                    output.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "{0}: n={1}, mean={2:F4}, p95<={3:F4}, p99<={4:F4}, max={5:F4}, total={6:F2}",
                        (PerfPhase)i, h.Count, h.Mean, h.PercentileUpper(.95), h.PercentileUpper(.99), h.Max, h.Sum));
                }
            for (int i = 0; i < (int)PerfCounter.Count; i++)
                output.AppendLine((PerfCounter)i + "=" + (counters == null ? 0L : counters[i]));
            return output.ToString();
        }
    }
}
