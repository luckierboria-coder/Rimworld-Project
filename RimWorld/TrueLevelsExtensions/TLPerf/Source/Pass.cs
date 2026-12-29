using System;
using System.Collections.Generic;
namespace TLPerf;
// A pooled snapshot lives for one EnsureIslands call, never across ticks.
internal sealed class Pass<T> {
    readonly List<T> rows = new();
    object owner;
    int depth, calls;
    bool enabled;
    internal bool Used {get;private set;}
    internal int Calls => calls;
    internal void Begin(bool on) {
        if (++depth == 1) enabled = on;
    }
    internal IEnumerable<T> Read(object grid, Func<IEnumerable<T>> source) {
        if (depth != 1 || grid == null) return source();
        calls++;
        if (!enabled || calls > 2) return source();
        if (calls == 1) {
            rows.AddRange(source());
            owner = grid;
        } else {
            if (!ReferenceEquals(owner, grid)) return source();
            Used = true;
        }
        return rows;
    }
    internal void End() {
        if (--depth != 0) return;
        owner = null;
        rows.Clear();
        calls = 0;
        Used = false;
    }
}
