using MedievalStealth;

static void Require(bool result, string message)
{
    if (!result) throw new InvalidOperationException(message);
}
static void Equal(int[] expected, List<int> actual)
{
    Require(expected.SequenceEqual(actual), "Unexpected dirty cells/order");
}
var grid = new FactionVisibilityGrid(8, 5);
var dirty = new List<int>();
grid.ReplaceSource(1, new[] { 1, 2, 3 });
grid.ReplaceSource(2, new[] { 2, 3, 4 });
Require(grid.IsVisible(2) && grid.IsExplored(4), "Overlapping visibility");
Require(grid.DrainDirty(dirty, 2) == 2, "Dirty budget");
Equal(new[] { 1, 2 }, dirty);
dirty.Clear();
grid.RemoveSource(1);
Require(!grid.IsVisible(1) && grid.IsExplored(1) && grid.IsVisible(2), "Overlap removal and exploration");
grid.DrainDirty(dirty, 20);
Equal(new[] { 3, 4, 1 }, dirty);
dirty.Clear();
grid.ReplaceSource(2, new[] { 2, 3, 4 });
Require(grid.DrainDirty(dirty, 20) == 0, "Unchanged mask is clean");
try
{
    grid.ReplaceSource(2, new[] { 2, 2 });
    throw new InvalidOperationException("Invalid mask accepted");
}
catch (ArgumentException) { }
Require(grid.IsVisible(4), "Invalid input must not mutate source");
grid.RemoveSource(2);
Require(!grid.IsVisible(4) && grid.IsExplored(4), "Last source removed");
grid.RemoveSource(2);
dirty.Clear();
grid.DrainDirty(dirty, 100);
Equal(new[] { 2, 3, 4 }, dirty);

// Differential test against a simple independent union of current source masks.
var rng = new Random(20261212);
var g = new FactionVisibilityGrid(17, 11);
var sources = new Dictionary<int, int[]>();
var seen = new bool[g.CellCount];
for (int step = 0; step < 3000; step++)
{
    int id = rng.Next(0, 12);
    if (rng.Next(4) == 0)
    {
        g.RemoveSource(id);
        sources.Remove(id);
    }
    else
    {
        var cells = Enumerable.Range(0, rng.Next(0, 40))
            .Select(_ => rng.Next(g.CellCount)).Distinct().OrderBy(x => x).ToArray();
        g.ReplaceSource(id, cells);
        sources[id] = cells;
    }
    var current = sources.Values.SelectMany(x => x).ToHashSet();
    for (int cell = 0; cell < g.CellCount; cell++)
    {
        bool visible = current.Contains(cell);
        seen[cell] |= visible;
        Require(g.IsVisible(cell) == visible, $"Visibility at step {step}, cell {cell}");
        Require(g.IsExplored(cell) == seen[cell], $"Exploration at step {step}, cell {cell}");
    }
    dirty.Clear();
    int budget = rng.Next(0, 30);
    Require(g.DrainDirty(dirty, budget) <= budget, "Budget exceeded");
    Require(dirty.Count == dirty.Distinct().Count(), "Duplicate dirty cells");
}
Console.WriteLine("MFSF visibility grid: deterministic and differential checks passed.");

SightMaskTests.Run();

MapSightRegistryTests.Run();

// Exploration snapshot must preserve memory, not live sight or source identity.
var snapshotGrid = new FactionVisibilityGrid(9, 7);
snapshotGrid.ReplaceSource(1, new[] { 0, 7, 8, 31, 62 });
snapshotGrid.RemoveSource(1);
snapshotGrid.ReplaceSource(2, new[] { 9, 15, 40 });
var snapshot = snapshotGrid.ExportExploration();
var restoredGrid = new FactionVisibilityGrid(9, 7);
restoredGrid.ImportExplorationRange(snapshot, 0, 32);
restoredGrid.ImportExplorationRange(snapshot, 32, 31);
for (int i = 0; i < restoredGrid.CellCount; i++)
{
    Require(restoredGrid.IsExplored(i) == snapshotGrid.IsExplored(i), "Snapshot round trip");
    Require(!restoredGrid.IsVisible(i), "Snapshot must not restore live vision");
}
restoredGrid.ReplaceSource(3, new[] { 22 });
restoredGrid.ImportExploration(snapshot);
Require(restoredGrid.IsVisible(22) && restoredGrid.IsExplored(22), "Restore must merge memory");
try
{
    restoredGrid.ImportExploration(new byte[1]);
    throw new InvalidOperationException("Invalid snapshot accepted");
}
catch (ArgumentException) { }
Require(restoredGrid.IsExplored(62), "Invalid snapshot must not destroy memory");
Console.WriteLine("MFSF exploration snapshot: round-trip, merge, partial restore and invalid input checks passed.");

PerceptionTests.Run();
