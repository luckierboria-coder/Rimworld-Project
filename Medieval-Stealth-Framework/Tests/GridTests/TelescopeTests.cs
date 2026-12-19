using System;
using System.Collections.Generic;
using System.Linq;
using MedievalStealth;

internal static class TelescopeTests
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void TestRegion()
    {
        var cells = new List<int>();
        TelescopePolicy.CollectRegionCells(20, 20, 10, 10, 5, cells);
        Require(cells.Count == 81, "Radius 5 Euclidean region must contain 81 cells");
        Require(cells.Distinct().Count() == cells.Count, "Region cells must be unique");
        for (int i = 1; i < cells.Count; i++)
            Require(cells[i] > cells[i - 1], "Region cells must be row-major sorted");
        Require(TelescopePolicy.ContainsCell(cells, 10 * 20 + 10), "Region contains centre");
        Require(!TelescopePolicy.ContainsCell(cells, 10 * 20 + 16), "Region excludes distance 6");
        TelescopePolicy.CollectRegionCells(8, 8, 0, 0, 5, cells);
        Require(cells.Count == 26 && cells.Contains(0) && !cells.Contains(7), "Region clips to map bounds");
        Require(TelescopePolicy.ClampRadius(0) == TelescopePolicy.MinRadius &&
            TelescopePolicy.ClampRadius(999) == TelescopePolicy.MaxRadius, "Radius clamp");
        Require(TelescopePolicy.WithinMaxRange(0, 0, 3, 4, 5) &&
            !TelescopePolicy.WithinMaxRange(0, 0, 3, 4, 4) &&
            TelescopePolicy.WithinMaxRange(0, 0, 200, 200, 0), "Max range check");
        Require(TelescopePolicy.SourceIdForPawn(1) < 0 && TelescopePolicy.SourceIdForPawn(1) != TelescopePolicy.SourceIdForPawn(2),
            "Telescope source ids must be negative and unique per pawn");
        Require(TelescopePolicy.TelescopeFactionId(1) < 0 && TelescopePolicy.TelescopeFactionId(1) != TelescopePolicy.TelescopeFactionId(2),
            "Private telescope faction grid keys must be negative and unique");
        Require(TelescopePolicy.CooldownUntil(100, 0) == 0 && TelescopePolicy.CooldownUntil(100, 30) == 130,
            "Cooldown arithmetic");
    }

    private static void TestLineOfSight()
    {
        int w = 12, h = 7;
        var blocked = new bool[w * h];
        // Vertical wall at x = 5.
        for (int z = 0; z < h; z++) blocked[z * w + 5] = true;
        Require(TelescopePolicy.HasLineOfSight(2, 3, 5, 3, blocked, w, h),
            "Wall cell itself is visible from its exposed face");
        Require(!TelescopePolicy.HasLineOfSight(2, 3, 6, 3, blocked, w, h),
            "Wall blocks rays past it");
        Require(!TelescopePolicy.HasLineOfSight(2, 3, 9, 5, blocked, w, h),
            "Wall blocks diagonal rays past it");
        Require(TelescopePolicy.HasLineOfSight(2, 3, 4, 3, blocked, w, h),
            "Open cells before wall remain visible");
        Require(!TelescopePolicy.HasLineOfSight(-1, 3, 4, 3, blocked, w, h),
            "Out of bounds ray is rejected");
        // Origin and target never act as blockers themselves.
        var wallOrigin = new bool[w * h];
        wallOrigin[3 * w + 2] = true;
        wallOrigin[3 * w + 4] = true;
        Require(TelescopePolicy.HasLineOfSight(2, 3, 4, 3, wallOrigin, w, h),
            "Origin and target cells do not block their own ray");
    }

    private static void TestVisibleCells()
    {
        int w = 24, h = 11;
        var open = new bool[w * h];
        var output = new List<int>();
        var region = new List<int>();
        // Long unobstructed observation across the map.
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 17, 5, 5, open, false, output, region);
        Require(output.Count == 81, "Unobstructed radius 5 reveals the full region");
        Require(output.Contains(5 * w + 17), "Target cell is visible");
        Require(!output.Contains(5 * w + 1), "Cells outside the radius are not revealed");

        // Closed wall / mountain blocks the entire far side; partial occlusion
        // keeps unoccluded cells visible.
        var blocked = new bool[w * h];
        for (int z = 0; z < h; z++) blocked[z * w + 12] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 5, blocked, false, output, region);
        Require(output.Count == 0, "Fully occluded target region reveals nothing");
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 12, 5, 2, blocked, false, output, region);
        Require(output.Count > 0 && output.Contains(5 * w + 12), "Wall cell is revealed from its exposed face");
        Require(!output.Any(c => c % w > 12), "Cells behind the wall are not revealed");

        // Partial occlusion: wall only on the upper half of the region.
        Array.Clear(blocked, 0, blocked.Length);
        for (int z = 0; z < 4; z++) blocked[z * w + 18] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 6, 18, 6, 4, blocked, false, output, region);
        Require(output.Count > 0 && output.Count < 49, "Partial occlusion reveals only unoccluded cells");
        Require(output.Contains(6 * w + 18) && output.Contains(6 * w + 22), "Lower visible cells are revealed");
        Require(!output.Contains(2 * w + 19), "Upper occluded cell is not revealed");

        // Temporary obstacle removal restores vision without re-aiming.
        Array.Clear(blocked, 0, blocked.Length);
        for (int z = 0; z < h; z++) blocked[z * w + 12] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, blocked, false, output, region);
        int blockedCount = output.Count;
        Array.Clear(blocked, 0, blocked.Length);
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, open, false, output, region);
        Require(blockedCount == 0 && output.Count == 29, "Removing a temporary obstacle restores vision");
        for (int z = 0; z < h; z++) blocked[z * w + 12] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, blocked, false, output, region);
        Require(output.Count == 0, "Adding a temporary obstacle withdraws vision");

        // Elevated lookout penetrates ordinary walls but still respects hard
        // opacity (thick roof / natural rock) and excludes hard cells.
        var hard = new bool[w * h];
        for (int z = 0; z < h; z++) hard[z * w + 12] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, hard, true, output, region);
        Require(output.Count == 0, "Hard opacity blocks elevated telescope observation");
        Array.Clear(hard, 0, hard.Length);
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, hard, true, output, region);
        Require(output.Count == 29, "Elevated observation ignores ordinary walls");
        hard[5 * w + 18] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, hard, true, output, region);
        Require(!output.Contains(5 * w + 18) && output.Count == 25, "Hard opaque cells are excluded from output");
        hard[5 * w + 2] = true;
        TelescopePolicy.ComputeVisibleCells(w, h, 2, 5, 18, 5, 3, hard, true, output, region);
        Require(output.Count == 0, "Hard opaque observer origin reveals nothing");
    }

    private static void TestNpcPolicy()
    {
        Require(TelescopeNpcPolicy.EligibleCarrier(true, true, false, false, false, false, 2),
            "Medieval raider is eligible");
        Require(TelescopeNpcPolicy.EligibleCarrier(true, true, false, false, false, false, 3),
            "Industrial defender is eligible");
        Require(!TelescopeNpcPolicy.EligibleCarrier(true, true, false, false, false, false, 1),
            "Neolithic faction is not eligible");
        Require(!TelescopeNpcPolicy.EligibleCarrier(true, false, false, false, false, false, 2),
            "Non-fighter is not eligible");
        Require(!TelescopeNpcPolicy.EligibleCarrier(true, true, true, false, false, false, 2),
            "Trader is not eligible");
        Require(!TelescopeNpcPolicy.EligibleCarrier(true, true, false, true, false, false, 2),
            "Prisoner is not eligible");
        Require(!TelescopeNpcPolicy.EligibleCarrier(true, true, false, false, true, true, 2),
            "Player faction colonist is not auto-equipped");
        Require(!TelescopeNpcPolicy.EligibleCarrier(false, true, false, false, false, false, 2),
            "Non-humanlike is not eligible");

        Require(TelescopeNpcPolicy.ShouldCarry(true, 0.35f, 0.2f) && !TelescopeNpcPolicy.ShouldCarry(true, 0.35f, 0.35f) &&
            !TelescopeNpcPolicy.ShouldCarry(false, 0.35f, 0.1f) && !TelescopeNpcPolicy.ShouldCarry(true, 0f, 0f),
            "Carry roll boundaries");
        for (int id = 0; id < 200; id++)
        {
            float roll = TelescopeNpcPolicy.RollFor(id, 1234);
            Require(roll >= 0f && roll < 1f, "Carry roll range");
            Require(roll == TelescopeNpcPolicy.RollFor(id, 1234), "Carry roll deterministic");
        }
        Require(TelescopeNpcPolicy.CanStartObservation(true, true, false, false, false, false) &&
            !TelescopeNpcPolicy.CanStartObservation(false, true, false, false, false, false) &&
            !TelescopeNpcPolicy.CanStartObservation(true, true, true, false, false, false) &&
            !TelescopeNpcPolicy.CanStartObservation(true, true, false, true, false, false) &&
            !TelescopeNpcPolicy.CanStartObservation(true, true, false, false, true, false) &&
            !TelescopeNpcPolicy.CanStartObservation(true, true, false, false, false, true),
            "NPC observation start gating");
        Require(TelescopeNpcPolicy.ClampObservationTicks(1) == 120 && TelescopeNpcPolicy.ClampObservationTicks(99999) == 6000,
            "NPC observation duration is bounded");
        Require(TelescopeNpcPolicy.CooldownUntil(100, 300, 200) == 600, "NPC cooldown");
        Require(TelescopeNpcPolicy.IsIdleJobName("Wait") && TelescopeNpcPolicy.IsIdleJobName("GotoWander") &&
            !TelescopeNpcPolicy.IsIdleJobName("AttackMelee") && !TelescopeNpcPolicy.IsIdleJobName("MFSF_UseTelescope"),
            "Idle job classification");
        TelescopeNpcPolicy.StaticAimCell(5, 5, 1, 0, 10, 10, 20, 20, 8, out int tx, out int tz);
        Require(tx == 13 && tz == 5, "Static aim projects along facing");
        TelescopeNpcPolicy.StaticAimCell(19, 19, 1, 1, 0, 0, 20, 20, 50, out tx, out tz);
        Require(tx >= 0 && tx < 20 && tz >= 0 && tz < 20 && (tx != 19 || tz != 19), "Static aim is clamped in bounds");
        TelescopeNpcPolicy.RotateDirection(1, 1, 0, out int rx, out int rz);
        Require(rx == 0 && rz == 1, "Direction rotates per cycle");
        TelescopeNpcPolicy.RotateDirection(4, 1, 0, out rx, out rz);
        Require(rx == 1 && rz == 0, "Direction cycle wraps");
    }

    private static void TestRegistryExplicitSources()
    {
        int w = 12, h = 8;
        var registry = new MapSightRegistry(w, h, new bool[w * h], new bool[w * h]);
        var invalidated = new List<int>();
        registry.ExplicitSourceInvalidated = id => invalidated.Add(id);
        var cells = new List<int> { 1, 2, 3, 13 };
        int sourceId = TelescopePolicy.SourceIdForPawn(7);
        int factionId = 9;
        registry.UpsertCells(sourceId, factionId, 2, 2, 3, false, cells);
        Require(registry.SourceCount == 1 && registry.MaskBuildCount == 1, "Explicit source registered");
        Require(registry.TryGetGrid(factionId, out var grid) && grid.IsVisible(2) && grid.IsVisible(13) && !grid.IsVisible(4),
            "Explicit cells contribute to faction visibility");
        Require(registry.SourceSees(sourceId, 2, 2, -1, 2) && !registry.SourceSees(sourceId, 2, 2, -1, 4),
            "Explicit source lookup");
        Require(!registry.HasCurrentMask(sourceId, factionId, 2, 2, 3, false), "Explicit source is not a disk mask");

        // Opacity changes inside bounds notify the owner but never enter the
        // shadowcasting dirty queue.
        Require(registry.SetOpaque(1, 1, true), "Opacity changed");
        Require(invalidated.Count == 1 && invalidated[0] == sourceId, "Explicit source notified on opacity change");
        Require(registry.PendingOpacityRefreshes == 0, "Explicit source must not enter dirty FIFO");
        Require(!registry.SetOpaque(1, 1, true) && invalidated.Count == 1, "Repeated opacity value does not notify");
        registry.SetOpaque(11, 7, true);
        Require(invalidated.Count == 1, "Opacity change outside bounds does not notify");
        registry.SetHardOpaque(2, 2, true);
        Require(invalidated.Count == 1, "Hard opacity does not notify ordinary explicit source");

        // Updating the explicit cell set replaces coverage and removes old cells.
        var updated = new List<int> { 40, 41 };
        registry.UpsertCells(sourceId, factionId, 4, 3, 2, false, updated);
        Require(grid.IsVisible(40) && grid.IsVisible(41) && !grid.IsVisible(2), "Explicit source replacement");
        Require(registry.MaskBuildCount == 2, "Mask build counted");
        registry.SetOpaque(4, 3, true);
        Require(invalidated.Count == 2, "Updated bounds are indexed");

        // Penetrating explicit sources use hard-opacity invalidation.
        var penetratingCells = new List<int> { 50, 51 };
        int penetratingId = TelescopePolicy.SourceIdForPawn(8);
        registry.UpsertCells(penetratingId, factionId, 5, 4, 2, true, penetratingCells);
        registry.SetHardOpaque(5, 4, true);
        Require(invalidated.Contains(penetratingId), "Penetrating explicit source notified by hard opacity");
        registry.SetHardOpaque(0, 0, true);
        Require(invalidated.Count(id => id == penetratingId) == 1, "Hard opacity outside bounds does not notify");

        // Removing the source withdraws all of its cells and callbacks.
        int countBeforeRemove = invalidated.Count;
        registry.Remove(sourceId);
        Require(!grid.IsVisible(40) && registry.SourceCount == 1, "Explicit source removed");
        registry.SetOpaque(4, 3, false);
        Require(invalidated.Count == countBeforeRemove, "Removed explicit source is not notified");
        Require(!registry.SourceSees(sourceId, 4, 3, -1, 40), "Removed source cannot see");
    }

    internal static void Run()
    {
        TestRegion();
        TestLineOfSight();
        TestVisibleCells();
        TestNpcPolicy();
        TestRegistryExplicitSources();
        Console.WriteLine("MFSF telescope: geometry, LOS, occlusion, NPC policy and explicit registry source checks passed.");
    }
}
