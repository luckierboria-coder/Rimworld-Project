using System;
using System.Collections.Generic;

namespace Allen.HDSO
{
    // No game state, no retained results. Iteration and strict tie-breaking match HD v1.25.0.
    public static class ExactRoute
    {
        private const int MaxStops = 14;
        private static readonly int[] BitIndex = MakeBitIndex();
        [ThreadStatic] private static Scratch scratch;
        private sealed class Scratch
        {
            internal bool Busy;
            internal float[] Dp = new float[0];
            internal int[] Parent = new int[0];
            internal readonly float[] Edges = new float[MaxStops * MaxStops];
        }
        private static int[] MakeBitIndex()
        {
            var result = new int[1 << MaxStops];
            for (int j = 0; j < MaxStops; j++) result[1 << j] = j;
            return result;
        }
        private static bool FiniteNonnegative(float v) => v >= 0f && !float.IsInfinity(v);
        public static bool TryOrder(float[,] d, int start, int end, List<int> stops, out int[] order)
        {
            order = null;
            if (d == null || stops == null) return false;
            int k = stops.Count, n = d.GetLength(0);
            if (k < 2 || k > MaxStops || n > MaxStops + 2 || d.GetLength(1) != n ||
                start < 0 || start >= n || end < -1 || end >= n || end == start) return false;
            // Unknown/non-finite/negative matrices take HD's original path.
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (!FiniteNonnegative(d[i,j])) return false;
            int seen = 0;
            for (int j = 0; j < k; j++)
            {
                int s = stops[j];
                if (s < 0 || s >= n || s == start || s == end || (seen & (1 << s)) != 0) return false;
                seen |= 1 << s;
            }
            var w = scratch ?? (scratch = new Scratch());
            if (w.Busy) return false; // reentrant calls use original
            w.Busy = true;
            try
            {
                int full = 1 << k, length = full * k;
                if (w.Dp.Length < length) w.Dp = new float[length];
                if (w.Parent.Length < length) w.Parent = new int[length];
                var dp = w.Dp; var par = w.Parent; var edge = w.Edges;
                for (int i = 0; i < length; i++) dp[i] = float.PositiveInfinity;
                for (int j = 0; j < k; j++)
                {
                    int idx = (1 << j) * k + j;
                    dp[idx] = d[start, stops[j]]; par[idx] = -1;
                    for (int p = 0; p < k; p++) edge[j*k+p] = d[stops[j], stops[p]];
                }
                int fullMask = full - 1;
                for (int m = 0; m < full; m++)
                {
                    int row = m * k, remaining = fullMask ^ m;
                    for (int bits = m; bits != 0; bits &= bits - 1)
                    {
                        int j = BitIndex[bits & -bits];
                        float current = dp[row + j];
                        if (float.IsPositiveInfinity(current)) continue;
                        for (int rest = remaining; rest != 0; rest &= rest - 1)
                        {
                            int bit = rest & -rest, p = BitIndex[bit];
                            int next = (m | bit) * k + p;
                            float cost = current + edge[j*k+p];
                            if (cost < dp[next]) { dp[next] = cost; par[next] = j; }
                        }
                    }
                }
                int last = -1; float best = float.PositiveInfinity;
                for (int j = 0; j < k; j++)
                {
                    float v = dp[fullMask*k+j];
                    if (float.IsPositiveInfinity(v)) continue;
                    float total = v + (end >= 0 ? d[stops[j], end] : 0f);
                    if (total < best) { best = total; last = j; }
                }
                if (last < 0) { order = stops.ToArray(); return true; }
                var answer = new int[k]; int mask = fullMask, cur = last;
                for (int i = k-1; i >= 0; i--)
                {
                    if (cur < 0 || cur >= k || (mask & (1 << cur)) == 0) return false;
                    answer[i] = stops[cur];
                    int prev = par[mask*k+cur];
                    mask &= ~(1 << cur); cur = prev;
                }
                order = answer; return true;
            }
            finally { w.Busy = false; }
        }
    }
}