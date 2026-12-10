using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;

namespace CSM.SaveAnalyzer;

internal sealed class ScribeInventoryResult
{
    public int SerializedObjectCount { get; set; }
    public int ObjectRecordCount { get; set; }
    public int LoadIdDefinitionCount { get; set; }
    public int UniqueLoadIdDefinitionIdCount { get; set; }
    public int DuplicateLoadIdGroupCount { get; set; }
    public int ReferenceCandidateRecordCount { get; set; }
    public int DependencyEdgeRecordCount { get; set; }
    public int StructuralContainmentCount { get; set; }
    public int DefReferenceCandidateCount { get; set; }
    public int UnresolvedReferenceRecordCount { get; set; }
    public int OpaqueNodeCount { get; set; }
    public string? IndexArchiveFileName { get; set; }
    public string? IndexManifestSha256 { get; set; }
    public string? IndexArchiveSha256 { get; set; }
    public bool IndexArchiveVerified { get; set; }
    public AnalysisResourceProfile? ResourceProfile { get; set; }
    internal long ResourceMemorySampleCount { get; set; }
    internal long PeakSampledManagedHeapBytes { get; set; }
    internal long PeakSampledWorkingSetBytes { get; set; }
    internal long PeakTemporaryDiskBytes { get; set; }
    internal int PeakTemporaryFileCount { get; set; }
    internal List<ResourceStageSample> ResourceStageSamples { get; } = [];
    public IndexArchiveManifest? IndexManifest { get; set; }
    public Dictionary<string, int> IndexRecordCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int TruncatedTextNodeCount { get; set; }
    public List<TruncatedTextNodeRecord> TruncatedTextNodes { get; } = [];
    internal StreamWriter? ReferenceCandidateWriter { get; set; }
    internal string? ReferenceCandidateSpoolPath { get; set; }
    internal string? ResolvedReferenceCandidateSpoolPath { get; set; }
    internal string? SortedReferenceCandidateSpoolPath { get; set; }
    internal string? DependencyEdgeSpoolPath { get; set; }
    internal StreamWriter? ObjectWriter { get; set; }
    internal StreamWriter? StructuralContainmentWriter { get; set; }
    internal string? ObjectSpoolPath { get; set; }
    internal string? StructuralContainmentSpoolPath { get; set; }
    internal List<MapRootCandidate> MapRoots { get; } = [];
    internal StreamWriter? LoadIdDefinitionWriter { get; set; }
    internal string? LoadIdDefinitionSpoolPath { get; set; }
    internal long LoadIdDefinitionSpoolBytesWritten { get; set; }
    internal string? SortedLoadIdDefinitionSpoolPath { get; set; }
    internal string? IndexArchivePath { get; set; }
    internal Dictionary<string, LoadIdDefinitionRecord> UniqueLoadIdDefinitions { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, List<LoadIdDefinitionRecord>> DuplicateLoadIdDefinitions { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, long> LoadIdDefinitionOffsetByObjectPath { get; } = new(StringComparer.Ordinal);
    internal StreamWriter? DefReferenceCandidateWriter { get; set; }
    internal string? DefReferenceCandidateSpoolPath { get; set; }
    internal string? ResolvedDefReferenceCandidateSpoolPath { get; set; }
    internal StreamWriter? OpaqueNodeWriter { get; set; }
    internal string? OpaqueNodeSpoolPath { get; set; }
    internal string? UnresolvedReferenceSpoolPath { get; set; }

    internal IReadOnlyList<LoadIdDefinitionRecord> GetLoadIdDefinitions(string loadId)
    {
        if (DuplicateLoadIdDefinitions.TryGetValue(loadId, out var duplicates)) return duplicates;
        if (UniqueLoadIdDefinitions.TryGetValue(loadId, out var definition)) return new[] { definition };
        return Array.Empty<LoadIdDefinitionRecord>();
    }

    internal void ReleaseLoadIdIdentityIndexes()
    {
        UniqueLoadIdDefinitions.Clear();
        DuplicateLoadIdDefinitions.Clear();
    }
    public int CandidateReferenceCount { get; set; }
    public int UnresolvedReferenceCandidateCount { get; set; }
    public int AmbiguousReferenceCandidateCount { get; set; }
    public Dictionary<string, int> ReferenceResolutionCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> ClassCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> ObjectKindCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> MigrationDomainCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> ObjectRelationshipCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> ObjectSubsystemCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> DefNameCounts { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> DefTypeHintCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<DefReferenceCandidateRecord> DefReferenceCandidates { get; } = [];
    public List<ScribeObjectRecord> Objects { get; } = [];
    public List<StructuralContainmentRecord> StructuralContainment { get; } = [];
    public Dictionary<string, int> ReferenceEvidenceCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<LoadIdDefinitionRecord> LoadIdDefinitions { get; } = [];
    public List<LoadIdDuplicateRecord> DuplicateLoadIds { get; } = [];
    public Dictionary<string, int> ReferencePrefixCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<LoadIdReferenceRecord> ReferenceCandidates { get; } = [];
    public List<LoadIdReferenceRecord> UnresolvedReferenceCandidates { get; } = [];
    public int DependencyEdgeCandidateCount { get; set; }
    public int UnownedReferenceCandidateCount { get; set; }
    public List<DependencyEdgeRecord> DependencyEdges { get; } = [];
    public List<DependencyClosureRecord> DependencyClosures { get; } = [];
    public Dictionary<string, int> DependencySeverityCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> DependencyScopeCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> DependencyGroupCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> AmbiguousClassCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<CompressedPayloadRecord> CompressedPayloads { get; } = [];
    public List<OpaqueNodeRecord> OpaqueNodes { get; } = [];
    public string? OpaqueArchiveFileName { get; set; }
    public List<string> Warnings { get; } = [];
}

internal sealed record AnalysisResourceProfile(long ElapsedMilliseconds, long ProcessPeakWorkingSetBytes,
    long PeakSampledWorkingSetBytes, long PeakSampledManagedHeapBytes, long PeakTemporaryDiskBytes,
    int PeakTemporaryFileCount, long MemorySampleCount, List<ResourceStageSample> StageSamples,
    string MeasurementNotes);
internal sealed record ResourceStageSample(string Stage, long ElapsedMilliseconds, long WorkingSetBytes,
    long ManagedHeapBytes, long TemporaryDiskBytes, int TemporaryFileCount);
internal sealed record StructuralContainmentRecord(string ParentClassPath, string ChildClassPath, string ChildKind, string? ChildLoadId, string Evidence);
internal sealed record MapRootCandidate(string Path, string ClassName, string? CandidateLoadId);
internal sealed record ScribeObjectRecord(string ClassName, string Kind, string Path, string? DefName, string? CandidateLoadId, string? IdentityBasis)
{
    public string MigrationDomain { get; init; } = "Unknown";
    public string DomainEvidence { get; init; } = "Path-based static heuristic; not runtime ownership proof";
    public string? ParentObjectPath { get; init; }
    public string? ParentObjectClassName { get; init; }
    public string ObjectRelationship { get; init; } = "Unknown";
    public string RelationshipEvidence { get; init; } = "Structural XML containment only; not verified Scribe ownership";
    public string CandidateLoadIdNamespace { get; init; } = "Unknown";
    public string SubsystemCandidate { get; init; } = "UnclassifiedRequiresAudit";
}
internal sealed record DefReferenceCandidateRecord(string DefName, string FieldName, string DefTypeHint, string Path,
    string? OwnerClassName, string? OwnerKind, string? OwnerPath, string Evidence)
{
    public string? OwnerLoadId { get; init; }
}
internal sealed record LoadIdDefinitionRecord(string LoadId, string LoadIdNamespace, string ClassName, string Kind,
    string Path, string? DefName, string MigrationDomain, string SubsystemCandidate, string IdentityBasis);
internal sealed record LoadIdDuplicateRecord(string LoadId, int DefinitionCount, List<string> Paths);
internal sealed record LoadIdReferenceRecord(string LoadId, string Prefix, string Path, bool Resolved,
    string? OwnerClassName, string? OwnerKind, string? OwnerPath, string FieldName, int TargetDefinitionCount)
{
    public string FieldEvidence { get; init; } = "Unclassified candidate";
    public string TargetNamespace { get; init; } = "Unknown";
    public bool IsUniquelyResolved => TargetDefinitionCount == 1;
    public string ResolutionStatus => TargetDefinitionCount switch { 0 => "Not indexed", 1 => "Unique candidate", _ => "Ambiguous duplicate candidates" };
}
internal sealed record DependencyEdgeRecord(string? SourceLoadId, string? SourceClassName, string? SourceKind,
    string? SourcePath, string FieldName, string TargetLoadId, string TargetKind, bool TargetResolved,
    int TargetDefinitionCount, string Confidence, string Severity, string MigrationScope, string DependencyGroup)
{
    public string FieldEvidence { get; init; } = "Unclassified candidate";
    public string SourceNamespace { get; init; } = "Unknown";
    public string TargetNamespace { get; init; } = "Unknown";
    public string? TargetObjectPath { get; init; }
    public bool IsUniquelyResolved => TargetDefinitionCount == 1;
    public string ResolutionStatus => TargetDefinitionCount switch { 0 => "Not indexed", 1 => "Unique candidate", _ => "Ambiguous duplicate candidates" };
    public string SourceMigrationDomain { get; init; } = "Unknown";
    public string SourceSubsystemCandidate { get; init; } = "UnclassifiedRequiresAudit";
}
internal sealed record DependencyClosureRecord(string RootObjectPath, string RootClassName, string? RootLoadId,
    int ReachableObjectCount, int StructuralContainmentEdgeCount, int UniqueReferenceEdgeCount,
    int AmbiguousReferenceEdgeCount, int UnresolvedReferenceEdgeCount, int IncidentalReferenceCandidateCount,
    int RepeatedNodeLinkCount, string Evidence);
internal sealed record OpaqueNodeRecord(string ClassName, string Path, string FileName, long Utf8Bytes, string Sha256);
internal sealed record CompressedPayloadRecord(string ElementName, string Path, string Status, string Format, int EncodedBytes, int DecodedBytes, string? DecodedSha256, int? MapWidth, int? MapVerticalSize, int? MapHeight, int? ExpectedCellCount, int? DecodedCellCount, int? NonZeroCellCount, int? UniqueShortHashCount, bool? LengthMatchesMapSize, List<ShortHashCount> TopShortHashes, string? Detail);
internal sealed record ShortHashCount(ushort ShortHash, int Count);
internal sealed record TruncatedTextNodeRecord(string ElementName, string Path, int CapturedCharacters, int CaptureLimitCharacters, bool PayloadCandidate);
internal sealed record IndexArchiveEntryManifest(string EntryName, int RecordCount, long UncompressedBytes, string Sha256);
internal sealed record IndexArchiveManifest(string FormatVersion, string SourceLabel, DateTimeOffset GeneratedUtc,
    string? OpaqueArchiveFileName, string? OpaqueArchiveSha256, List<IndexArchiveEntryManifest> Entries);

internal static class ScribeInventoryAnalyzer
{
    private const int MaxDecodedPayloadBytes = 64 * 1024 * 1024;
    private const int MaxReportSamples = 500;
    private const int MaxCapturedScalarTextCharacters = 4096;
    private const int MaxCapturedPayloadTextCharacters = 16 * 1024 * 1024;

    private static readonly HashSet<string> RetainedDirectValueNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "loadID", "uniqueID", "ID", "thingIDNumber", "def", "defName", "recipe", "label"
    };

    private static readonly Regex LoadIdPattern = new(
        @"^(?<prefix>Thing|Map|WorldObject|Faction|Zone|Area|Lord|Bill|Quest|Hediff|Gene|Ability|Battle|Tale|Caravan|Job|Letter|Message|Log|Plan|StorageGroup|GameCondition|Ideo|Precept|RitualObligation|PassingShip|TransportShip|ShipJob|Room|StructureSketch|AnimalPen|CocoonGroup|TransporterGroup)_(?<suffix>[A-Za-z0-9_:-]+)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly HashSet<string> NonReferenceDirectFieldNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "loadID", "loadId", "uniqueID", "ID", "thingIDNumber",
        "def", "defName", "recipe"
    };

    private static readonly HashSet<string> ReferenceLikeFieldNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "pawn", "otherPawn", "faction", "map", "mapParent", "worldObject", "parent", "parentHolder",
        "owner", "holder", "holdingOwner", "thingOwner", "innerContainer", "heldThings",
        "thing", "containedThing", "containedThings", "target", "destination", "caravan",
        "transportShip", "passingShip", "quest", "lord", "bill", "job", "currentJob",
        "trader", "giver", "host", "guest", "zone", "area", "storageGroup",
        "gameCondition", "condition", "tale", "battle", "hediff", "gene", "ability",
        "ideo", "ideology", "precept", "ritualObligation", "researchProject"
    };

    private static readonly Regex Vec3SizePattern = new(
        @"^\s*\(?\s*(?<x>\d+)\s*,\s*(?<y>\d+)\s*,\s*(?<z>\d+)\s*\)?\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static ScribeInventoryResult Analyze(string path, string sourceLabel, string? opaqueDirectory)
    {
        var result = new ScribeInventoryResult();
        var analysisTimer = Stopwatch.StartNew();
        var spoolDirectory = Path.Combine(Path.GetTempPath(), "CSM-Scribe-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(spoolDirectory);
        result.ReferenceCandidateSpoolPath = Path.Combine(spoolDirectory, "reference-candidates.raw.jsonl");
        result.ResolvedReferenceCandidateSpoolPath = Path.Combine(spoolDirectory, "reference-candidates.resolved.jsonl");
        result.SortedReferenceCandidateSpoolPath = Path.Combine(spoolDirectory, "reference-candidates.sorted.jsonl");
        result.DependencyEdgeSpoolPath = Path.Combine(spoolDirectory, "dependency-edges.jsonl");
        result.ObjectSpoolPath = Path.Combine(spoolDirectory, "objects.jsonl");
        result.StructuralContainmentSpoolPath = Path.Combine(spoolDirectory, "structural-containment.jsonl");
        result.LoadIdDefinitionSpoolPath = Path.Combine(spoolDirectory, "loadid-definitions.jsonl");
        result.SortedLoadIdDefinitionSpoolPath = Path.Combine(spoolDirectory, "loadid-definitions.sorted.jsonl");
        result.DefReferenceCandidateSpoolPath = Path.Combine(spoolDirectory, "def-reference-candidates.raw.jsonl");
        result.ResolvedDefReferenceCandidateSpoolPath = Path.Combine(spoolDirectory, "def-reference-candidates.resolved.jsonl");
        result.OpaqueNodeSpoolPath = Path.Combine(spoolDirectory, "opaque-node-metadata.jsonl");
        result.UnresolvedReferenceSpoolPath = Path.Combine(spoolDirectory, "unresolved-reference-candidates.jsonl");

        try
        {
            SampleResourceStage(result, "initialized", spoolDirectory, analysisTimer);
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = false,
                MaxCharactersInDocument = 2_000_000_000,
                MaxCharactersFromEntities = 1024
            };

            using (var stream = new FileStream(Path.GetFullPath(path), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var reader = XmlReader.Create(stream, settings))
            using (var objectWriter = new StreamWriter(
                new FileStream(result.ObjectSpoolPath!, FileMode.Create, FileAccess.Write, FileShare.None),
                new UTF8Encoding(false)))
            using (var containmentWriter = new StreamWriter(
                new FileStream(result.StructuralContainmentSpoolPath!, FileMode.Create, FileAccess.Write, FileShare.None),
                new UTF8Encoding(false)))
            using (var loadIdDefinitionWriter = new StreamWriter(
                new FileStream(result.LoadIdDefinitionSpoolPath!, FileMode.Create, FileAccess.Write, FileShare.None),
                new UTF8Encoding(false)))
            using (var defReferenceWriter = new StreamWriter(
                new FileStream(result.DefReferenceCandidateSpoolPath!, FileMode.Create, FileAccess.Write, FileShare.None),
                new UTF8Encoding(false)))
            using (var opaqueNodeWriter = new StreamWriter(
                new FileStream(result.OpaqueNodeSpoolPath!, FileMode.Create, FileAccess.Write, FileShare.None),
                new UTF8Encoding(false)))
            using (var referenceWriter = new StreamWriter(
                new FileStream(result.ReferenceCandidateSpoolPath!, FileMode.Create, FileAccess.Write, FileShare.None),
                new UTF8Encoding(false)))
            {
                result.ObjectWriter = objectWriter;
                result.StructuralContainmentWriter = containmentWriter;
                result.LoadIdDefinitionWriter = loadIdDefinitionWriter;
                result.DefReferenceCandidateWriter = defReferenceWriter;
                result.OpaqueNodeWriter = opaqueNodeWriter;
                result.ReferenceCandidateWriter = referenceWriter;
                if (!string.IsNullOrWhiteSpace(opaqueDirectory))
                {
                    Directory.CreateDirectory(opaqueDirectory);
                    var archivePath = Path.Combine(opaqueDirectory, sourceLabel + "-opaque-nodes.zip");
                    result.OpaqueArchiveFileName = Path.GetFileName(archivePath);
                    using var archiveStream = new FileStream(archivePath, FileMode.Create, FileAccess.Write, FileShare.None);
                    using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create);
                    ScanReader(reader, [], null, result, sourceLabel, opaqueDirectory, archive, allowOpaqueCapture: true);
                }
                else
                {
                    ScanReader(reader, [], null, result, sourceLabel, opaqueDirectory, null, allowOpaqueCapture: true);
                }
            }

            result.ReferenceCandidateWriter = null;
            result.ObjectWriter = null;
            result.StructuralContainmentWriter = null;
            result.LoadIdDefinitionWriter = null;
            result.DefReferenceCandidateWriter = null;
            result.OpaqueNodeWriter = null;
            SampleResourceStage(result, "xml-scan-complete", spoolDirectory, analysisTimer);
            SortLoadIdReferences(result.ReferenceCandidateSpoolPath!, result.SortedReferenceCandidateSpoolPath!, spoolDirectory,
                profileResult: result);
            SampleResourceStage(result, "reference-sort-complete", spoolDirectory, analysisTimer);
            BuildReferenceResolution(result);
            SampleResourceStage(result, "reference-resolution-complete", spoolDirectory, analysisTimer);
            BuildDependencyClosures(result);
            SampleResourceStage(result, "dependency-closure-complete", spoolDirectory, analysisTimer);
            if (!string.IsNullOrWhiteSpace(opaqueDirectory))
            {
                SortLoadIdDefinitions(result.LoadIdDefinitionSpoolPath!, result.SortedLoadIdDefinitionSpoolPath!, spoolDirectory,
                    profileResult: result);
                SampleResourceStage(result, "loadid-external-sort-complete", spoolDirectory, analysisTimer);
                WriteIndexArchive(result, opaqueDirectory, sourceLabel);
                SampleResourceStage(result, "index-archive-complete", spoolDirectory, analysisTimer);
            }
            if (result.SerializedObjectCount == 0)
                result.Warnings.Add("No Scribe nodes with a Class attribute were identified. Object indexing may be incomplete for this save schema.");
            if (result.LoadIdDefinitions.Count == 0)
                result.Warnings.Add("No supported LoadID definitions could be reconstructed from serialized object fields.");
            if (result.UnresolvedReferenceCandidateCount > 0)
                result.Warnings.Add("Unresolved LoadID values are candidates only. Some referenced types may not be indexed, may be outside the serialized object set, or may use version/Mod-specific identity rules.");
            if (result.OpaqueNodes.Count > 0)
                result.Warnings.Add("Opaque sidecars contain standalone XML re-serializations of fully qualified non-core Class-typed subtrees, not byte-for-byte source slices. The original .rws remains unchanged. This heuristic does not capture every unknown child element embedded inside a core Class node.");
            if (result.AmbiguousClassCounts.Count > 0)
                result.Warnings.Add("Unqualified Class names are reported as ambiguous and are not copied to Mod sidecars: vanilla RimWorld commonly serializes core types without namespaces, and static XML alone cannot safely distinguish those from Mod types.");
            if (result.CompressedPayloads.Any(x => x.Status != "decoded"))
                result.Warnings.Add("One or more Deflate/base64 payload candidates could not be decoded or exceeded the bounded text-capture limit. Their original save nodes remain untouched.");
            if (result.TruncatedTextNodeCount > 0)
                result.Warnings.Add("Some XML text nodes exceeded the analyzer's bounded capture limit. Their full text was not retained in memory; affected payloads are explicitly marked and must be audited before migration.");
            if (result.DefReferenceCandidates.Count > 0)
                result.Warnings.Add("Def-name entries are static scalar-field candidates with field-name hints only. No DefDatabase lookup, Mod assembly availability check or BackCompatibility resolution was performed.");
            result.Warnings.Add("This static index does not execute Scribe ExposeData, PostLoadInit, BackCompatibility, DefDatabase lookup or CrossRefHandler. It is not a proof that references resolve in the game runtime.");
            SampleResourceStage(result, "analysis-complete-before-cleanup", spoolDirectory, analysisTimer);
            result.ResourceProfile = BuildResourceProfile(result, analysisTimer);
            return result;
        }
        finally
        {
            result.ReferenceCandidateWriter = null;
            result.ObjectWriter = null;
            result.StructuralContainmentWriter = null;
            result.LoadIdDefinitionWriter = null;
            result.DefReferenceCandidateWriter = null;
            result.OpaqueNodeWriter = null;
            try { Directory.Delete(spoolDirectory, recursive: true); } catch { }
        }
    }

    private static void WriteIndexArchive(ScribeInventoryResult result, string outputDirectory, string sourceLabel)
    {
        Directory.CreateDirectory(outputDirectory);
        var archivePath = Path.Combine(outputDirectory, sourceLabel + "-index.zip");
        List<IndexArchiveEntryManifest> entries;
        IndexArchiveManifest manifest;
        string manifestJson;

        using (var archiveStream = new FileStream(archivePath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create))
        {
            entries =
            [
                WriteJsonLinesFromFile(archive, "objects.jsonl", result.ObjectSpoolPath ?? throw new InvalidOperationException("Object spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "loadid-definitions.jsonl", result.LoadIdDefinitionSpoolPath ?? throw new InvalidOperationException("LoadID definition spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "loadid-definitions-sorted.jsonl", result.SortedLoadIdDefinitionSpoolPath ?? throw new InvalidOperationException("Sorted LoadID definition spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "structural-containment.jsonl", result.StructuralContainmentSpoolPath ?? throw new InvalidOperationException("Structural containment spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "def-reference-candidates.jsonl", result.ResolvedDefReferenceCandidateSpoolPath ?? throw new InvalidOperationException("Resolved Def reference spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "loadid-reference-candidates.jsonl", result.ResolvedReferenceCandidateSpoolPath ?? throw new InvalidOperationException("Resolved reference spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "dependency-edges.jsonl", result.DependencyEdgeSpoolPath ?? throw new InvalidOperationException("Dependency edge spool is unavailable.")),
                WriteJsonLinesFromFile(archive, "unresolved-reference-candidates.jsonl", result.UnresolvedReferenceSpoolPath ?? throw new InvalidOperationException("Unresolved reference spool is unavailable.")),
                WriteJsonLines(archive, "duplicate-loadids.jsonl", result.DuplicateLoadIds),
                WriteJsonLinesFromFile(archive, "opaque-node-metadata.jsonl", result.OpaqueNodeSpoolPath ?? throw new InvalidOperationException("Opaque metadata spool is unavailable.")),
                WriteJsonLines(archive, "compressed-payloads.jsonl", result.CompressedPayloads),
                WriteJsonLines(archive, "dependency-closures.jsonl", result.DependencyClosures),
                WriteJsonLines(archive, "truncated-text-nodes.jsonl", result.TruncatedTextNodes)
            ];

            string? opaqueHash = null;
            if (!string.IsNullOrWhiteSpace(result.OpaqueArchiveFileName))
            {
                var opaquePath = Path.Combine(outputDirectory, result.OpaqueArchiveFileName);
                if (File.Exists(opaquePath))
                {
                    using var opaqueStream = new FileStream(opaquePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    opaqueHash = Convert.ToHexString(SHA256.HashData(opaqueStream));
                }
            }

            manifest = new IndexArchiveManifest("1.1", sourceLabel, DateTimeOffset.UtcNow,
                result.OpaqueArchiveFileName, opaqueHash, entries);
            manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
            var manifestEntry = archive.CreateEntry("index-manifest.json", CompressionLevel.Optimal);
            using var manifestStream = manifestEntry.Open();
            using var manifestWriter = new StreamWriter(manifestStream, new UTF8Encoding(false));
            manifestWriter.Write(manifestJson);
        }

        // Verify the completed ZIP from disk, not the in-memory records used to create it.
        // This catches missing entries, truncated writes, record-count drift and hash mismatches.
        VerifyIndexArchive(archivePath, manifest, manifestJson);

        result.IndexArchiveFileName = Path.GetFileName(archivePath);
        result.IndexArchivePath = archivePath;
        result.IndexManifest = manifest;
        result.IndexManifestSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(manifestJson)));
        using (var archiveFile = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            result.IndexArchiveSha256 = Convert.ToHexString(SHA256.HashData(archiveFile));
        result.IndexArchiveVerified = true;
        result.IndexRecordCounts["objects"] = result.ObjectRecordCount;
        result.IndexRecordCounts["loadIdDefinitions"] = result.LoadIdDefinitionCount;
        result.IndexRecordCounts["loadIdDefinitionsSorted"] = result.LoadIdDefinitionCount;
        result.IndexRecordCounts["structuralContainment"] = result.StructuralContainmentCount;
        result.IndexRecordCounts["defReferenceCandidates"] = result.DefReferenceCandidateCount;
        result.IndexRecordCounts["loadIdReferenceCandidates"] = result.ReferenceCandidateRecordCount;
        result.IndexRecordCounts["dependencyEdges"] = result.DependencyEdgeRecordCount;
        result.IndexRecordCounts["unresolvedReferenceCandidates"] = result.UnresolvedReferenceRecordCount;
        result.IndexRecordCounts["duplicateLoadIds"] = result.DuplicateLoadIds.Count;
        result.IndexRecordCounts["opaqueNodes"] = result.OpaqueNodeCount;
        result.IndexRecordCounts["compressedPayloads"] = result.CompressedPayloads.Count;
        result.IndexRecordCounts["dependencyClosures"] = result.DependencyClosures.Count;
        result.IndexRecordCounts["truncatedTextNodes"] = result.TruncatedTextNodeCount;
    }

    private static void VerifyIndexArchive(string archivePath, IndexArchiveManifest manifest, string expectedManifestJson)
    {
        using var archiveStream = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);

        foreach (var expected in manifest.Entries)
        {
            var entry = archive.GetEntry(expected.EntryName)
                ?? throw new InvalidDataException("Index archive entry is missing: " + expected.EntryName);
            using var entryStream = entry.Open();
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920];
            long byteCount = 0;
            long newlineCount = 0;
            var lastByte = -1;
            int read;
            while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                hash.AppendData(buffer, 0, read);
                byteCount += read;
                for (var i = 0; i < read; i++)
                    if (buffer[i] == 10)
                        newlineCount++;
                lastByte = buffer[read - 1];
            }

            var lineCount = newlineCount + (byteCount > 0 && lastByte != 10 ? 1 : 0);
            var actualHash = Convert.ToHexString(hash.GetHashAndReset());
            if (byteCount != expected.UncompressedBytes || lineCount != expected.RecordCount ||
                !string.Equals(actualHash, expected.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "Index archive integrity check failed for " + expected.EntryName +
                    ": expected " + expected.RecordCount + " records / " + expected.UncompressedBytes +
                    " bytes / " + expected.Sha256 + ", got " + lineCount + " / " + byteCount + " / " + actualHash + ".");
            }
        }

        var manifestEntry = archive.GetEntry("index-manifest.json")
            ?? throw new InvalidDataException("Index archive manifest is missing.");
        using var manifestStream = manifestEntry.Open();
        using var manifestReader = new StreamReader(manifestStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
        var actualManifestJson = manifestReader.ReadToEnd();
        if (!string.Equals(actualManifestJson, expectedManifestJson, StringComparison.Ordinal))
            throw new InvalidDataException("Index archive manifest content does not match the manifest used to create the archive.");
    }

    private static IndexArchiveEntryManifest WriteJsonLinesFromFile(ZipArchive archive, string entryName, string sourcePath)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
        using var entryStream = entry.Open();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long byteCount = 0;
        long newlineCount = 0;
        var lastByte = -1;
        int read;
        while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
        {
            entryStream.Write(buffer, 0, read);
            hash.AppendData(buffer, 0, read);
            byteCount += read;
            for (var i = 0; i < read; i++)
                if (buffer[i] == 10)
                    newlineCount++;
            lastByte = buffer[read - 1];
        }

        var recordCount = newlineCount + (byteCount > 0 && lastByte != 10 ? 1 : 0);
        return new IndexArchiveEntryManifest(entryName, checked((int)recordCount), byteCount,
            Convert.ToHexString(hash.GetHashAndReset()));
    }

    private const int LoadIdSortChunkSize = 50000;
    private const int LoadIdSortMergeFanIn = 32;

    private static void SortLoadIdDefinitions(string inputPath, string outputPath, string tempDirectory,
        int chunkSize = LoadIdSortChunkSize, int mergeFanIn = LoadIdSortMergeFanIn,
        ScribeInventoryResult? profileResult = null)
    {
        if (chunkSize < 1) throw new ArgumentOutOfRangeException(nameof(chunkSize));
        if (mergeFanIn < 2) throw new ArgumentOutOfRangeException(nameof(mergeFanIn));
        var runs = new List<string>();
        var batch = new List<LoadIdDefinitionRecord>(chunkSize);
        var runIndex = 0;

        foreach (var definition in ReadJsonLines<LoadIdDefinitionRecord>(inputPath))
        {
            batch.Add(definition);
            if (batch.Count < chunkSize) continue;
            var runPath = Path.Combine(tempDirectory, "loadid-definitions-sort-" + (runIndex++).ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
            WriteSortedLoadIdRun(batch, runPath);
            runs.Add(runPath);
            if (profileResult is not null)
            {
                SampleMemory(profileResult);
                SampleTemporaryDisk(profileResult, tempDirectory);
            }
            batch.Clear();
        }

        if (batch.Count > 0)
        {
            var runPath = Path.Combine(tempDirectory, "loadid-definitions-sort-" + (runIndex++).ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
            WriteSortedLoadIdRun(batch, runPath);
            runs.Add(runPath);
            if (profileResult is not null)
            {
                SampleMemory(profileResult);
                SampleTemporaryDisk(profileResult, tempDirectory);
            }
            batch.Clear();
        }

        if (runs.Count == 0)
        {
            File.WriteAllText(outputPath, string.Empty, new UTF8Encoding(false));
            return;
        }

        var pass = 0;
        while (runs.Count > 1)
        {
            var nextRuns = new List<string>();
            for (var start = 0; start < runs.Count; start += mergeFanIn)
            {
                var group = runs.Skip(start).Take(mergeFanIn).ToList();
                if (group.Count == 1)
                {
                    nextRuns.Add(group[0]);
                    continue;
                }

                var mergedPath = Path.Combine(tempDirectory,
                    "loadid-definitions-merge-" + pass.ToString("D2", System.Globalization.CultureInfo.InvariantCulture) +
                    "-" + nextRuns.Count.ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
                MergeSortedLoadIdRuns(group, mergedPath);
                if (profileResult is not null)
                {
                    SampleMemory(profileResult);
                    SampleTemporaryDisk(profileResult, tempDirectory);
                }
                foreach (var runPath in group)
                    File.Delete(runPath);
                nextRuns.Add(mergedPath);
            }
            runs = nextRuns;
            pass++;
        }

        if (File.Exists(outputPath))
            File.Delete(outputPath);
        File.Move(runs[0], outputPath);
    }

    private static void WriteSortedLoadIdRun(List<LoadIdDefinitionRecord> records, string path)
    {
        records.Sort((left, right) =>
        {
            var compare = StringComparer.Ordinal.Compare(left.LoadId, right.LoadId);
            if (compare != 0) return compare;
            return StringComparer.Ordinal.Compare(left.Path, right.Path);
        });
        using var writer = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None), new UTF8Encoding(false));
        foreach (var record in records)
            writer.WriteLine(JsonSerializer.Serialize(record));
    }

    private static void MergeSortedLoadIdRuns(IReadOnlyList<string> runPaths, string outputPath)
    {
        var readers = new List<StreamReader>(runPaths.Count);
        var comparer = Comparer<(string LoadId, string Path, int ReaderIndex)>.Create((left, right) =>
        {
            var compare = StringComparer.Ordinal.Compare(left.LoadId, right.LoadId);
            if (compare != 0) return compare;
            compare = StringComparer.Ordinal.Compare(left.Path, right.Path);
            if (compare != 0) return compare;
            return left.ReaderIndex.CompareTo(right.ReaderIndex);
        });
        var queue = new PriorityQueue<(LoadIdDefinitionRecord Record, int ReaderIndex), (string LoadId, string Path, int ReaderIndex)>(comparer);

        try
        {
            for (var i = 0; i < runPaths.Count; i++)
            {
                var reader = new StreamReader(new FileStream(runPaths[i], FileMode.Open, FileAccess.Read, FileShare.Read), Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
                readers.Add(reader);
                var first = ReadNextLoadIdDefinition(reader);
                if (first is not null)
                    queue.Enqueue((first, i), (first.LoadId, first.Path, i));
            }

            using var writer = new StreamWriter(new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None), new UTF8Encoding(false));
            while (queue.TryDequeue(out var item, out _))
            {
                writer.WriteLine(JsonSerializer.Serialize(item.Record));
                var next = ReadNextLoadIdDefinition(readers[item.ReaderIndex]);
                if (next is not null)
                    queue.Enqueue((next, item.ReaderIndex), (next.LoadId, next.Path, item.ReaderIndex));
            }
        }
        finally
        {
            foreach (var reader in readers)
                reader.Dispose();
        }
    }

    private static LoadIdDefinitionRecord? ReadNextLoadIdDefinition(StreamReader reader)
    {
        var line = reader.ReadLine();
        if (line is null) return null;
        return JsonSerializer.Deserialize<LoadIdDefinitionRecord>(line)
            ?? throw new InvalidDataException("A sorted LoadID definition run contains a null record.");
    }

    private static void SortLoadIdReferences(string inputPath, string outputPath, string tempDirectory,
        int chunkSize = LoadIdSortChunkSize, int mergeFanIn = LoadIdSortMergeFanIn,
        ScribeInventoryResult? profileResult = null)
    {
        if (chunkSize < 1) throw new ArgumentOutOfRangeException(nameof(chunkSize));
        if (mergeFanIn < 2) throw new ArgumentOutOfRangeException(nameof(mergeFanIn));
        var runs = new List<string>();
        var batch = new List<LoadIdReferenceRecord>(chunkSize);
        var runIndex = 0;
        foreach (var candidate in ReadJsonLines<LoadIdReferenceRecord>(inputPath))
        {
            batch.Add(candidate);
            if (batch.Count < chunkSize) continue;
            var runPath = Path.Combine(tempDirectory, "loadid-references-sort-" +
                (runIndex++).ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
            WriteSortedLoadIdReferenceRun(batch, runPath);
            runs.Add(runPath);
            if (profileResult is not null)
            {
                SampleMemory(profileResult);
                SampleTemporaryDisk(profileResult, tempDirectory);
            }
            batch.Clear();
        }

        if (batch.Count > 0)
        {
            var runPath = Path.Combine(tempDirectory, "loadid-references-sort-" +
                (runIndex++).ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
            WriteSortedLoadIdReferenceRun(batch, runPath);
            runs.Add(runPath);
            if (profileResult is not null)
            {
                SampleMemory(profileResult);
                SampleTemporaryDisk(profileResult, tempDirectory);
            }
            batch.Clear();
        }

        if (runs.Count == 0)
        {
            File.WriteAllText(outputPath, string.Empty, new UTF8Encoding(false));
            return;
        }

        var pass = 0;
        while (runs.Count > 1)
        {
            var nextRuns = new List<string>();
            for (var start = 0; start < runs.Count; start += mergeFanIn)
            {
                var group = runs.Skip(start).Take(mergeFanIn).ToList();
                if (group.Count == 1)
                {
                    nextRuns.Add(group[0]);
                    continue;
                }

                var mergedPath = Path.Combine(tempDirectory,
                    "loadid-references-merge-" + pass.ToString("D2", System.Globalization.CultureInfo.InvariantCulture) +
                    "-" + nextRuns.Count.ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".jsonl");
                MergeSortedLoadIdReferenceRuns(group, mergedPath);
                if (profileResult is not null)
                {
                    SampleMemory(profileResult);
                    SampleTemporaryDisk(profileResult, tempDirectory);
                }
                foreach (var runPath in group)
                    File.Delete(runPath);
                nextRuns.Add(mergedPath);
            }
            runs = nextRuns;
            pass++;
        }

        if (File.Exists(outputPath))
            File.Delete(outputPath);
        File.Move(runs[0], outputPath);
    }

    private static void WriteSortedLoadIdReferenceRun(List<LoadIdReferenceRecord> records, string path)
    {
        records.Sort((left, right) =>
        {
            var compare = StringComparer.Ordinal.Compare(left.LoadId, right.LoadId);
            if (compare != 0) return compare;
            compare = StringComparer.Ordinal.Compare(left.Path, right.Path);
            if (compare != 0) return compare;
            return StringComparer.Ordinal.Compare(left.FieldName, right.FieldName);
        });
        using var writer = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None), new UTF8Encoding(false));
        foreach (var record in records)
            writer.WriteLine(JsonSerializer.Serialize(record));
    }

    private static void MergeSortedLoadIdReferenceRuns(IReadOnlyList<string> runPaths, string outputPath)
    {
        var readers = new List<StreamReader>(runPaths.Count);
        var comparer = Comparer<(string LoadId, string Path, string FieldName, int ReaderIndex)>.Create((left, right) =>
        {
            var compare = StringComparer.Ordinal.Compare(left.LoadId, right.LoadId);
            if (compare != 0) return compare;
            compare = StringComparer.Ordinal.Compare(left.Path, right.Path);
            if (compare != 0) return compare;
            compare = StringComparer.Ordinal.Compare(left.FieldName, right.FieldName);
            if (compare != 0) return compare;
            return left.ReaderIndex.CompareTo(right.ReaderIndex);
        });
        var queue = new PriorityQueue<(LoadIdReferenceRecord Record, int ReaderIndex),
            (string LoadId, string Path, string FieldName, int ReaderIndex)>(comparer);

        try
        {
            for (var i = 0; i < runPaths.Count; i++)
            {
                var reader = new StreamReader(new FileStream(runPaths[i], FileMode.Open, FileAccess.Read, FileShare.Read), Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
                readers.Add(reader);
                var first = ReadNextLoadIdReference(reader);
                if (first is not null)
                    queue.Enqueue((first, i), (first.LoadId, first.Path, first.FieldName, i));
            }

            using var writer = new StreamWriter(new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None), new UTF8Encoding(false));
            while (queue.TryDequeue(out var item, out _))
            {
                writer.WriteLine(JsonSerializer.Serialize(item.Record));
                var next = ReadNextLoadIdReference(readers[item.ReaderIndex]);
                if (next is not null)
                    queue.Enqueue((next, item.ReaderIndex), (next.LoadId, next.Path, next.FieldName, item.ReaderIndex));
            }
        }
        finally
        {
            foreach (var reader in readers)
                reader.Dispose();
        }
    }

    private static LoadIdReferenceRecord? ReadNextLoadIdReference(StreamReader reader)
    {
        var line = reader.ReadLine();
        if (line is null) return null;
        return JsonSerializer.Deserialize<LoadIdReferenceRecord>(line)
            ?? throw new InvalidDataException("A sorted LoadID reference run contains a null record.");
    }

    private static IEnumerable<(string LoadId, LoadIdReferenceRecord FirstCandidate, int Count)> ReadLoadIdReferenceGroups(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
        string? line;
        string? currentLoadId = null;
        LoadIdReferenceRecord? firstCandidate = null;
        var candidateCount = 0;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0) continue;
            var candidate = JsonSerializer.Deserialize<LoadIdReferenceRecord>(line)
                ?? throw new InvalidDataException("Sorted LoadID reference stream contains a null record.");
            if (currentLoadId is null)
            {
                currentLoadId = candidate.LoadId;
                firstCandidate = candidate;
                candidateCount = 1;
                continue;
            }

            if (StringComparer.Ordinal.Equals(currentLoadId, candidate.LoadId))
            {
                candidateCount++;
                continue;
            }

            yield return (currentLoadId, firstCandidate!, candidateCount);
            currentLoadId = candidate.LoadId;
            firstCandidate = candidate;
            candidateCount = 1;
        }

        if (currentLoadId is not null)
            yield return (currentLoadId, firstCandidate!, candidateCount);
    }

    private static IEnumerable<T> ReadJsonLines<T>(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0) continue;
            var record = JsonSerializer.Deserialize<T>(line);
            if (record is null)
                throw new InvalidDataException("A JSONL index spool contains a null record: " + path);
            yield return record;
        }
    }

    private static IEnumerable<(T Record, long Offset)> ReadJsonLinesWithOffsets<T>(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
        string? line;
        long offset = 0;
        while ((line = reader.ReadLine()) is not null)
        {
            var lineOffset = offset;
            // All internal JSONL spools are written as UTF-8 without BOM and LF line endings.
            offset += Encoding.UTF8.GetByteCount(line) + 1L;
            if (line.Length == 0) continue;
            var record = JsonSerializer.Deserialize<T>(line);
            if (record is null)
                throw new InvalidDataException("A JSONL index spool contains a null record: " + path);
            yield return (record, lineOffset);
        }
    }

    private static T ReadJsonLineAt<T>(FileStream stream, long offset)
    {
        stream.Seek(offset, SeekOrigin.Begin);
        using var line = new MemoryStream();
        int value;
        while ((value = stream.ReadByte()) >= 0 && value != 10)
            line.WriteByte((byte)value);

        var bytes = line.ToArray();
        if (bytes.Length > 0 && bytes[^1] == 13)
            Array.Resize(ref bytes, bytes.Length - 1);
        var record = JsonSerializer.Deserialize<T>(bytes);
        if (record is null)
            throw new InvalidDataException("A JSONL index spool contains a null record at byte offset " +
                offset.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
        return record;
    }

    private static IndexArchiveEntryManifest WriteJsonLines<T>(ZipArchive archive, string entryName, IEnumerable<T> records)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var entryStream = entry.Open();
        using var writer = new StreamWriter(entryStream, new UTF8Encoding(false));
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var recordCount = 0;
        long byteCount = 0;
        foreach (var record in records)
        {
            var line = JsonSerializer.Serialize(record) + "\n";
            var bytes = Encoding.UTF8.GetBytes(line);
            writer.Write(line);
            hash.AppendData(bytes);
            byteCount += bytes.LongLength;
            recordCount++;
        }
        writer.Flush();
        return new IndexArchiveEntryManifest(entryName, recordCount, byteCount,
            Convert.ToHexString(hash.GetHashAndReset()));
    }

    public static void TrimTransientRecordsForComparison(ScribeInventoryResult result)
    {
        TrimSample(result.Objects);
        TrimSample(result.StructuralContainment);
        TrimSample(result.DefReferenceCandidates);
        TrimSample(result.ReferenceCandidates);
        TrimSample(result.DependencyEdges);
        TrimSample(result.UnresolvedReferenceCandidates);
        TrimSample(result.OpaqueNodes);
    }

    public static void TrimForReport(ScribeInventoryResult result)
    {
        TrimTransientRecordsForComparison(result);
        TrimSample(result.LoadIdDefinitions);
    }

    private static void TrimSample<T>(List<T> records)
    {
        if (records.Count <= MaxReportSamples) return;
        var sample = records.Take(MaxReportSamples).ToArray();
        records.Clear();
        records.AddRange(sample);
        records.TrimExcess();
    }

    private static void SampleMemory(ScribeInventoryResult result)
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var workingSet = process.WorkingSet64;
        var managedHeap = GC.GetTotalMemory(forceFullCollection: false);
        result.ResourceMemorySampleCount++;
        if (workingSet > result.PeakSampledWorkingSetBytes)
            result.PeakSampledWorkingSetBytes = workingSet;
        if (managedHeap > result.PeakSampledManagedHeapBytes)
            result.PeakSampledManagedHeapBytes = managedHeap;
    }

    private static (long Bytes, int FileCount) MeasureTemporaryFiles(string directory)
    {
        long bytes = 0;
        var count = 0;
        if (!Directory.Exists(directory)) return (0, 0);
        foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            try
            {
                bytes += new FileInfo(path).Length;
                count++;
            }
            catch (FileNotFoundException) { }
        }
        return (bytes, count);
    }

    private static void SampleTemporaryDisk(ScribeInventoryResult result, string spoolDirectory)
    {
        var (bytes, count) = MeasureTemporaryFiles(spoolDirectory);
        if (bytes > result.PeakTemporaryDiskBytes)
            result.PeakTemporaryDiskBytes = bytes;
        if (count > result.PeakTemporaryFileCount)
            result.PeakTemporaryFileCount = count;
    }

    private static void SampleResourceStage(ScribeInventoryResult result, string stage,
        string spoolDirectory, Stopwatch timer)
    {
        SampleMemory(result);
        SampleTemporaryDisk(result, spoolDirectory);
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var (diskBytes, fileCount) = MeasureTemporaryFiles(spoolDirectory);
        result.ResourceStageSamples.Add(new ResourceStageSample(stage, timer.ElapsedMilliseconds,
            process.WorkingSet64, GC.GetTotalMemory(forceFullCollection: false), diskBytes, fileCount));
    }

    private static AnalysisResourceProfile BuildResourceProfile(ScribeInventoryResult result, Stopwatch timer)
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        return new AnalysisResourceProfile(timer.ElapsedMilliseconds, process.PeakWorkingSet64,
            result.PeakSampledWorkingSetBytes, result.PeakSampledManagedHeapBytes,
            result.PeakTemporaryDiskBytes, result.PeakTemporaryFileCount, result.ResourceMemorySampleCount,
            result.ResourceStageSamples.ToList(),
            "Working-set peak is the process-lifetime OS high-water mark, not isolated per-save memory. Managed heap is the maximum sampled value, sampled at XML/reference scan intervals and phase boundaries, not a GC event trace. Temporary disk is sampled from the analyzer's per-save spool directory; output ZIP archives are reported separately.");
    }

    private static void ScanReader(
        XmlReader reader,
        List<NodeFrame> stack,
        string? rootPath,
        ScribeInventoryResult result,
        string sourceLabel,
        string? opaqueDirectory,
        ZipArchive? opaqueArchive,
        bool allowOpaqueCapture, NodeFrame? fragmentParent = null)
    {
        var memorySampleNodeCounter = 0;
        while (reader.Read())
        {
            if ((++memorySampleNodeCounter & 2047) == 0)
                SampleMemory(result);
            if (reader.NodeType == XmlNodeType.Element)
            {
                var name = reader.LocalName;
                var isRoot = stack.Count == 0;
                var parent = isRoot ? fragmentParent : stack[^1];
                var nodePath = isRoot && rootPath is not null ? rootPath : parent is null ? "/" + name + "[1]" : parent.NextChildPath(name);
                var className = reader.GetAttribute("Class");

                if (!string.IsNullOrWhiteSpace(className))
                {
                    var normalizedClass = className.Split(',')[0].Trim();
                    if (normalizedClass.IndexOf('.') < 0)
                        Increment(result.AmbiguousClassCounts, normalizedClass);
                }

                if (allowOpaqueCapture && !string.IsNullOrWhiteSpace(className) && IsNonCoreClass(className))
                {
                    var xml = CaptureSubtree(reader);
                    PreserveOpaqueNode(xml, className, nodePath, sourceLabel, opaqueDirectory, opaqueArchive, result);
                    using var fragment = XmlReader.Create(new StringReader(xml), SecureReaderSettings());
                    ScanReader(fragment, [], nodePath, result, sourceLabel, opaqueDirectory, opaqueArchive, allowOpaqueCapture: false, fragmentParent: parent);
                    continue;
                }

                var frame = new NodeFrame(name, nodePath, className, parent);
                stack.Add(frame);
                if (reader.IsEmptyElement)
                {
                    stack.RemoveAt(stack.Count - 1);
                    CompleteFrame(frame, parent, result);
                }
            }
            else if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace)
            {
                if (stack.Count > 0)
                    stack[^1].AppendText(reader.Value);
            }
            else if (reader.NodeType == XmlNodeType.EndElement && stack.Count > 0)
            {
                var frame = stack[^1];
                stack.RemoveAt(stack.Count - 1);
                var parent = stack.Count > 0 ? stack[^1] : fragmentParent;
                CompleteFrame(frame, parent, result);
            }
        }
    }

    private static XmlReaderSettings SecureReaderSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreWhitespace = false,
        MaxCharactersInDocument = 2_000_000_000,
        MaxCharactersFromEntities = 1024
    };

    private static string CaptureSubtree(XmlReader reader)
    {
        using var subtree = reader.ReadSubtree();
        var builder = new StringBuilder();
        using var writer = XmlWriter.Create(builder, new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            ConformanceLevel = ConformanceLevel.Fragment,
            Indent = false,
            NewLineHandling = NewLineHandling.None
        });
        writer.WriteNode(subtree, defattr: true);
        writer.Flush();
        return builder.ToString();
    }

    private static void PreserveOpaqueNode(
        string xml,
        string className,
        string path,
        string sourceLabel,
        string? opaqueDirectory,
        ZipArchive? opaqueArchive,
        ScribeInventoryResult result)
    {
        var bytes = Encoding.UTF8.GetBytes(xml);
        var hash = Convert.ToHexString(SHA256.HashData(bytes));
        var index = result.OpaqueNodeCount + 1;
        var fileName = sourceLabel + "-opaque-" + index.ToString("D5", System.Globalization.CultureInfo.InvariantCulture) + ".xml";

        if (opaqueArchive is not null)
        {
            var entry = opaqueArchive.CreateEntry(fileName, CompressionLevel.Optimal);
            using var entryStream = entry.Open();
            entryStream.Write(bytes, 0, bytes.Length);
        }
        else
        {
            result.Warnings.Add("Opaque class node was identified but no sidecar archive was configured: " + path);
        }

        result.OpaqueNodeCount++;
        var record = new OpaqueNodeRecord(className, path, fileName, bytes.LongLength, hash);
        var metadataWriter = result.OpaqueNodeWriter
            ?? throw new InvalidOperationException("Opaque metadata spool writer is not available during XML scanning.");
        metadataWriter.Write(JsonSerializer.Serialize(record));
        metadataWriter.Write((char)10);
        if (result.OpaqueNodes.Count < MaxReportSamples)
            result.OpaqueNodes.Add(record);
    }

    private static bool IsNonCoreClass(string className)
    {
        var typeName = className.Split(',')[0].Trim();
        // Unqualified Class names are ambiguous: vanilla RimWorld serializes many core types this way.
        // Without the active runtime type registry, do not treat them as Mod classes or emit thousands of false sidecars.
        if (typeName.IndexOf('.') < 0)
            return false;
        if (typeName.StartsWith("Verse.", StringComparison.Ordinal) || typeName.Equals("Verse", StringComparison.Ordinal))
            return false;
        if (typeName.StartsWith("RimWorld.", StringComparison.Ordinal) || typeName.Equals("RimWorld", StringComparison.Ordinal))
            return false;
        if (typeName.StartsWith("System.", StringComparison.Ordinal) || typeName.Equals("System", StringComparison.Ordinal))
            return false;
        if (typeName.StartsWith("UnityEngine.", StringComparison.Ordinal) || typeName.Equals("UnityEngine", StringComparison.Ordinal))
            return false;
        return true;
    }

    private static void CompleteFrame(NodeFrame frame, NodeFrame? parent, ScribeInventoryResult result)
    {
        var text = frame.DirectTextTruncated ? string.Empty : frame.DirectText.ToString().Trim();
        if (frame.DirectTextTruncated)
        {
            result.TruncatedTextNodeCount++;
            var captureLimit = IsPayloadFieldName(frame.Name) ? MaxCapturedPayloadTextCharacters : MaxCapturedScalarTextCharacters;
            if (result.TruncatedTextNodes.Count < 1000)
                result.TruncatedTextNodes.Add(new TruncatedTextNodeRecord(frame.Name, frame.Path, frame.DirectText.Length,
                    captureLimit, IsPayloadFieldName(frame.Name)));
            if (IsPayloadFieldName(frame.Name))
                result.CompressedPayloads.Add(new CompressedPayloadRecord(frame.Name, frame.Path, "skipped-input-limit",
                    "base64 payload exceeded bounded text-capture limit", frame.DirectText.Length, 0, null,
                    parent?.MapWidth, parent?.MapVerticalSize, parent?.MapHeight, null, null, null, null, null, [],
                    "The encoded text exceeded the analyzer's configured capture limit. The source XML was not modified."));
        }
        if (parent is not null && text.Length > 0 &&
            (RetainedDirectValueNames.Contains(frame.Name) ||
             (parent.Name.Equals("mapInfo", StringComparison.OrdinalIgnoreCase) && frame.Name.Equals("size", StringComparison.OrdinalIgnoreCase))))
            parent.DirectValues[frame.Name] = text;

        if (frame.Name.Equals("mapInfo", StringComparison.OrdinalIgnoreCase) && parent is not null &&
            frame.DirectValues.TryGetValue("size", out var sizeText) && TryParseMapSize(sizeText, out var width, out var verticalSize, out var height))
        {
            parent.MapWidth = width;
            parent.MapVerticalSize = verticalSize;
            parent.MapHeight = height;
        }

        if (text.Length > 0)
        {
            if (IsDefReferenceField(frame.Name) && text.Length <= MaxCapturedScalarTextCharacters)
            {
                var typeHint = InferDefTypeHint(frame.Name);
                Increment(result.DefNameCounts, text);
                Increment(result.DefTypeHintCounts, typeHint);
                result.DefReferenceCandidateCount++;
                var candidate = new DefReferenceCandidateRecord(
                    text, frame.Name, typeHint, frame.Path, frame.OwnerClassName, frame.OwnerKind, frame.OwnerPath,
                    "Serialized scalar field-name candidate; not validated against DefDatabase.");
                var writer = result.DefReferenceCandidateWriter
                    ?? throw new InvalidOperationException("Def reference spool writer is not available during XML scanning.");
                writer.Write(JsonSerializer.Serialize(candidate));
                writer.Write((char)10);
                if (result.DefReferenceCandidates.Count < MaxReportSamples)
                    result.DefReferenceCandidates.Add(candidate);
            }

            // Direct identity fields belong to the owning Class node; they define an object,
            // they are not outgoing references from that object.
            var isDirectOwnerIdentity = parent is not null &&
                string.Equals(parent.Path, frame.OwnerPath, StringComparison.Ordinal) &&
                NonReferenceDirectFieldNames.Contains(frame.Name);
            var isScalarDef = frame.Name.Equals("def", StringComparison.OrdinalIgnoreCase) ||
                frame.Name.Equals("defName", StringComparison.OrdinalIgnoreCase) || frame.Name.Equals("recipe", StringComparison.OrdinalIgnoreCase);
            var match = isDirectOwnerIdentity || isScalarDef || text.Length > 256 ? Match.Empty : LoadIdPattern.Match(text);
            if (match.Success)
                AddReference(result, text, match.Groups["prefix"].Value, frame.Path, frame.Name,
                    frame.OwnerClassName, frame.OwnerKind, frame.OwnerPath);

            if (IsPayloadFieldName(frame.Name) && !frame.DirectTextTruncated)
                result.CompressedPayloads.Add(AnalyzePayload(frame.Name, frame.Path, text, parent));
        }

        if (!string.IsNullOrWhiteSpace(frame.ClassName))
            IndexObject(frame, result);
    }

    private static void IndexObject(NodeFrame frame, ScribeInventoryResult result)
    {
        var className = frame.ClassName!.Split(',')[0].Trim();
        Increment(result.ClassCounts, className);
        result.SerializedObjectCount++;

        var kind = Classify(className, frame.Path);
        Increment(result.ObjectKindCounts, kind);
        var defName = GetValue(frame, "def") ?? GetValue(frame, "defName");
        var (loadId, basis) = DeriveLoadId(frame, kind, defName);
        var migrationDomain = ClassifyMigrationDomain(frame.Path, kind);
        var objectRelationship = ClassifyObjectRelationship(frame, kind);
        var subsystem = ClassifyObjectSubsystem(frame, kind);
        Increment(result.MigrationDomainCounts, migrationDomain);
        Increment(result.ObjectRelationshipCounts, objectRelationship);
        Increment(result.ObjectSubsystemCounts, subsystem);
        result.ObjectRecordCount++;

        var objectRecord = new ScribeObjectRecord(className, kind, frame.Path, defName, loadId, basis)
        {
            MigrationDomain = migrationDomain,
            CandidateLoadIdNamespace = loadId is null ? "Unknown" : GetLoadIdNamespace(loadId),
            ParentObjectPath = frame.EnclosingClassPath,
            ParentObjectClassName = frame.EnclosingClassName,
            ObjectRelationship = objectRelationship,
            SubsystemCandidate = subsystem
        };
        var objectWriter = result.ObjectWriter
            ?? throw new InvalidOperationException("Object spool writer is not available during XML scanning.");
        objectWriter.Write(JsonSerializer.Serialize(objectRecord));
        objectWriter.Write((char)10);
        if (result.Objects.Count < MaxReportSamples)
            result.Objects.Add(objectRecord);

        if (kind == "Map" && migrationDomain == "MapContainer")
            result.MapRoots.Add(new MapRootCandidate(frame.Path, className, loadId));

        if (frame.EnclosingClassPath is not null)
        {
            result.StructuralContainmentCount++;
            var containment = new StructuralContainmentRecord(frame.EnclosingClassPath, frame.Path, kind, loadId,
                "Nested serialized Class node; structural containment only, not verified Scribe deep ownership");
            var containmentWriter = result.StructuralContainmentWriter
                ?? throw new InvalidOperationException("Structural containment spool writer is not available during XML scanning.");
            containmentWriter.Write(JsonSerializer.Serialize(containment));
            containmentWriter.Write((char)10);
            if (result.StructuralContainment.Count < MaxReportSamples)
                result.StructuralContainment.Add(containment);

        }

        if (!string.IsNullOrWhiteSpace(loadId))
        {
            var definition = new LoadIdDefinitionRecord(loadId, GetLoadIdNamespace(loadId), className, kind,
                frame.Path, defName, migrationDomain, subsystem, basis ?? "inferred identity");
            result.LoadIdDefinitionCount++;
            var definitionWriter = result.LoadIdDefinitionWriter
                ?? throw new InvalidOperationException("LoadID definition spool writer is not available during XML scanning.");
            var serializedDefinition = JsonSerializer.Serialize(definition);
            var definitionOffset = result.LoadIdDefinitionSpoolBytesWritten;
            definitionWriter.Write(serializedDefinition);
            definitionWriter.Write((char)10);
            result.LoadIdDefinitionSpoolBytesWritten += Encoding.UTF8.GetByteCount(serializedDefinition) + 1L;
            if (result.LoadIdDefinitions.Count < MaxReportSamples)
                result.LoadIdDefinitions.Add(definition);
            result.LoadIdDefinitionOffsetByObjectPath.TryAdd(frame.Path, definitionOffset);

            if (!result.UniqueLoadIdDefinitions.TryAdd(loadId, definition))
            {
                if (result.DuplicateLoadIdDefinitions.TryGetValue(loadId, out var duplicates))
                {
                    duplicates.Add(definition);
                }
                else
                {
                    var first = result.UniqueLoadIdDefinitions[loadId];
                    result.UniqueLoadIdDefinitions.Remove(loadId);
                    result.DuplicateLoadIdDefinitions.Add(loadId, [first, definition]);
                }
            }
        }
    }

    private static string Classify(string className, string path)
    {
        // Prefer structural list context where the runtime subtype name is not descriptive.
        if (Regex.IsMatch(path, @"/worldObjects\[\d+\]/li\[\d+\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return "WorldObject";
        if (Regex.IsMatch(path, @"/factions\[\d+\]/li\[\d+\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return "Faction";
        if (Regex.IsMatch(path, @"/maps\[\d+\]/li\[\d+\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return "Map";
        if (Regex.IsMatch(path, @"/zones\[\d+\]/li\[\d+\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return "Zone";
        if (Regex.IsMatch(path, @"/areas\[\d+\]/li\[\d+\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return "Area";
        if (Regex.IsMatch(path, @"/things\[\d+\]/(?:thing|li)\[\d+\]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            if (className.Contains("Pawn", StringComparison.OrdinalIgnoreCase) &&
                !className.Contains("PawnComp", StringComparison.OrdinalIgnoreCase))
                return "Pawn";
            return "Thing";
        }

        if (className.Contains("ResearchManager", StringComparison.OrdinalIgnoreCase)) return "ResearchManager";
        if (className.Contains("MapComponent", StringComparison.OrdinalIgnoreCase)) return "MapComponent";
        if (className.Contains("ThingComp", StringComparison.OrdinalIgnoreCase)) return "ThingComp";
        if (className.Contains("PawnComp", StringComparison.OrdinalIgnoreCase)) return "PawnComp";
        if (className.Contains("HediffComp", StringComparison.OrdinalIgnoreCase)) return "HediffComp";
        if (className.Contains("WorldObjectComp", StringComparison.OrdinalIgnoreCase)) return "WorldObjectComp";
        if (className.EndsWith(".Lord", StringComparison.OrdinalIgnoreCase)) return "Lord";
        if (className.EndsWith(".Quest", StringComparison.OrdinalIgnoreCase)) return "Quest";
        if (className.EndsWith(".Gene", StringComparison.OrdinalIgnoreCase)) return "Gene";
        if (className.EndsWith(".Ability", StringComparison.OrdinalIgnoreCase)) return "Ability";
        if (className.EndsWith(".Tale", StringComparison.OrdinalIgnoreCase) ||
            className.Contains(".Tale_", StringComparison.OrdinalIgnoreCase)) return "Tale";
        if (className.EndsWith(".Battle", StringComparison.OrdinalIgnoreCase)) return "Battle";
        if (className.EndsWith(".Plan", StringComparison.OrdinalIgnoreCase)) return "Plan";
        if (className.Contains(".GameCondition_", StringComparison.OrdinalIgnoreCase) ||
            className.EndsWith(".GameCondition", StringComparison.OrdinalIgnoreCase)) return "GameCondition";
        if (className.Contains("Hediff", StringComparison.OrdinalIgnoreCase)) return "Hediff";
        if (className.Contains("Pawn", StringComparison.OrdinalIgnoreCase)) return "Pawn";
        if (className.EndsWith(".Map", StringComparison.OrdinalIgnoreCase) || className.Equals("Map", StringComparison.OrdinalIgnoreCase)) return "Map";
        if (className.Contains("WorldObject", StringComparison.OrdinalIgnoreCase) || className.Contains("MapParent", StringComparison.OrdinalIgnoreCase)) return "WorldObject";
        if (className.EndsWith(".Faction", StringComparison.OrdinalIgnoreCase) || className.Equals("Faction", StringComparison.OrdinalIgnoreCase)) return "Faction";
        if ((className.Contains("Zone_", StringComparison.OrdinalIgnoreCase) || className.EndsWith(".Zone", StringComparison.OrdinalIgnoreCase)) &&
            !className.Contains("ZoneManager", StringComparison.OrdinalIgnoreCase)) return "Zone";
        if ((className.Contains("Area_", StringComparison.OrdinalIgnoreCase) || className.EndsWith(".Area", StringComparison.OrdinalIgnoreCase)) &&
            !className.Contains("AreaManager", StringComparison.OrdinalIgnoreCase)) return "Area";
        if (className.Contains("Bill", StringComparison.OrdinalIgnoreCase) &&
            !className.Contains("BillStack", StringComparison.OrdinalIgnoreCase)) return "Bill";
        if (className.EndsWith("Thing", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("ThingWithComps", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Building_", StringComparison.OrdinalIgnoreCase) ||
            className.EndsWith(".Building", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Plant_", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Corpse", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Filth", StringComparison.OrdinalIgnoreCase))
            return "Thing";
        return "Other";
    }

    private static (string? LoadId, string? Basis) DeriveLoadId(NodeFrame frame, string kind, string? defName)
    {
        var explicitLoadId = GetValue(frame, "loadID");
        if (!string.IsNullOrWhiteSpace(explicitLoadId) && LoadIdPattern.IsMatch(explicitLoadId))
            return (explicitLoadId, "serialized loadID");

        if (kind is "Thing" or "Pawn")
        {
            var thingId = GetValue(frame, "id");
            if (!string.IsNullOrWhiteSpace(thingId))
                return (thingId.StartsWith("Thing_", StringComparison.Ordinal) ? thingId : "Thing_" + thingId, "Thing.GetUniqueLoadID from serialized id");
            var numericId = GetValue(frame, "thingIDNumber");
            if (!string.IsNullOrWhiteSpace(numericId) && !string.IsNullOrWhiteSpace(defName))
                return ("Thing_" + defName + numericId, "inferred from def and thingIDNumber");
        }
        else if (kind == "Map")
        {
            var uniqueId = GetValue(frame, "uniqueID");
            if (!string.IsNullOrWhiteSpace(uniqueId))
                return ("Map_" + uniqueId, "Map.GetUniqueLoadID from uniqueID");
        }
        else if (kind == "WorldObject")
        {
            var id = GetValue(frame, "ID") ?? GetValue(frame, "id");
            if (!string.IsNullOrWhiteSpace(id))
                return ("WorldObject_" + id, "WorldObject.GetUniqueLoadID from ID");
        }
        else if (kind == "Faction")
        {
            var id = GetValue(frame, "loadID");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Faction_" + id, "Faction.GetUniqueLoadID from loadID");
        }
        else if (kind == "Zone")
        {
            var id = GetValue(frame, "ID") ?? GetValue(frame, "id");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Zone_" + id, "Zone.GetUniqueLoadID from ID");
        }
        else if (kind == "Area")
        {
            var id = GetValue(frame, "ID") ?? GetValue(frame, "id");
            if (string.IsNullOrWhiteSpace(id)) return (null, null);
            var typeName = frame.ClassName!.Split(',')[0].Trim();
            var shortName = typeName[(typeName.LastIndexOf('.') + 1)..];
            if (shortName.Equals("Area_Home", StringComparison.OrdinalIgnoreCase))
                return ("Area_" + id + "_Home", "Area_Home.GetUniqueLoadID");
            if (shortName.Equals("Area_BuildRoof", StringComparison.OrdinalIgnoreCase))
                return ("Area_" + id + "_BuildRoof", "Area_BuildRoof.GetUniqueLoadID");
            if (shortName.Equals("Area_NoRoof", StringComparison.OrdinalIgnoreCase))
                return ("Area_" + id + "_NoRoof", "Area_NoRoof.GetUniqueLoadID");
            if (shortName.Equals("Area_PollutionClear", StringComparison.OrdinalIgnoreCase))
                return ("Area_" + id + "_PollutionClear", "Area_PollutionClear.GetUniqueLoadID");
            if (shortName.Equals("Area_SnowOrSandClear", StringComparison.OrdinalIgnoreCase))
                return ("Area_" + id + "_SnowClear", "Area_SnowOrSandClear.GetUniqueLoadID");
            if (shortName.Equals("Area_Allowed", StringComparison.OrdinalIgnoreCase))
            {
                var label = GetValue(frame, "label");
                if (!string.IsNullOrWhiteSpace(label))
                    return ("Area_" + id + "_Named_" + label, "Area_Allowed.GetUniqueLoadID");
            }
            return (null, null);
        }
        else if (kind == "Bill")
        {
            var recipe = GetValue(frame, "recipe");
            var id = GetValue(frame, "loadID");
            if (!string.IsNullOrWhiteSpace(recipe) && !string.IsNullOrWhiteSpace(id))
                return ("Bill_" + recipe + "_" + id, "Bill.GetUniqueLoadID from recipe and loadID");
        }
        else if (kind == "Lord")
        {
            var id = GetValue(frame, "loadID");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Lord_" + id, "Lord.GetUniqueLoadID from loadID");
        }
        else if (kind == "Quest")
        {
            var id = GetValue(frame, "id");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Quest_" + id, "Quest.GetUniqueLoadID from id");
        }
        else if (kind == "Hediff")
        {
            var id = GetValue(frame, "loadID");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Hediff_" + id, "Hediff.GetUniqueLoadID from loadID");
        }
        else if (kind == "Gene")
        {
            var id = GetValue(frame, "loadID");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Gene_" + id, "Gene.GetUniqueLoadID from loadID");
        }
        else if (kind == "Ability")
        {
            var id = GetValue(frame, "Id");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Ability_" + id, "Ability.GetUniqueLoadID from Id");
        }
        else if (kind == "Tale")
        {
            var id = GetValue(frame, "id");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Tale_" + id, "Tale.GetUniqueLoadID from id");
        }
        else if (kind == "Battle")
        {
            var id = GetValue(frame, "loadID");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Battle_" + id, "Battle.GetUniqueLoadID from loadID");
        }
        else if (kind == "GameCondition")
        {
            var id = GetValue(frame, "uniqueID");
            if (!string.IsNullOrWhiteSpace(id))
            {
                var typeName = frame.ClassName!.Split(',')[0].Trim();
                var shortName = typeName[(typeName.LastIndexOf('.') + 1)..];
                return (shortName + "_" + id, "GameCondition.GetUniqueLoadID from runtime type name and uniqueID");
            }
        }
        else if (kind == "Plan")
        {
            var id = GetValue(frame, "ID") ?? GetValue(frame, "id");
            if (!string.IsNullOrWhiteSpace(id))
                return ("Plan_" + id, "Plan.GetUniqueLoadID from ID");
        }

        return (null, null);
    }

    private static string? GetValue(NodeFrame frame, string name) =>
        frame.DirectValues.TryGetValue(name, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    private static void AddReference(ScribeInventoryResult result, string loadId, string prefix, string path,
        string fieldName, string? ownerClassName, string? ownerKind, string? ownerPath)
    {
        result.CandidateReferenceCount++;
        result.ReferenceCandidateRecordCount++;
        Increment(result.ReferencePrefixCounts, prefix);
        var candidate = new LoadIdReferenceRecord(loadId, prefix, path, false,
            ownerClassName, ownerKind, ownerPath, fieldName, 0)
        {
            FieldEvidence = ClassifyFieldEvidence(fieldName, path),
            TargetNamespace = CanonicalLoadIdNamespace(prefix)
        };
        Increment(result.ReferenceEvidenceCounts, candidate.FieldEvidence);
        if (ownerPath is null)
        {
            result.UnownedReferenceCandidateCount++;
        }
        else
        {
            result.DependencyEdgeCandidateCount++;
            Increment(result.DependencySeverityCounts, ClassifyReferenceSeverity(fieldName, prefix));
            Increment(result.DependencyScopeCounts, ClassifyMigrationScope(ownerPath));
            Increment(result.DependencyGroupCounts, ClassifyDependencyGroup(ownerClassName, ownerKind, ownerPath, fieldName));
        }

        var writer = result.ReferenceCandidateWriter
            ?? throw new InvalidOperationException("Reference candidate spool writer is not available during XML scanning.");
        writer.Write(JsonSerializer.Serialize(candidate));
        writer.Write((char)10);
    }

    private static void BuildReferenceResolution(ScribeInventoryResult result)
    {
        foreach (var item in result.DuplicateLoadIdDefinitions.OrderBy(x => x.Key, StringComparer.Ordinal))
            result.DuplicateLoadIds.Add(new LoadIdDuplicateRecord(item.Key, item.Value.Count,
                item.Value.Select(x => x.Path).OrderBy(x => x, StringComparer.Ordinal).ToList()));
        result.UniqueLoadIdDefinitionIdCount = result.UniqueLoadIdDefinitions.Count;
        result.DuplicateLoadIdGroupCount = result.DuplicateLoadIdDefinitions.Count;


        var definitionsByPath = result.LoadIdDefinitionOffsetByObjectPath;
        using var definitionStream = new FileStream(
            result.LoadIdDefinitionSpoolPath ?? throw new InvalidOperationException("LoadID definition spool path is unavailable."),
            FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.RandomAccess);

        var resolvedDefPath = result.ResolvedDefReferenceCandidateSpoolPath
            ?? throw new InvalidOperationException("Resolved Def reference spool path is unavailable.");
        result.DefReferenceCandidates.Clear();
        var defSampleIndex = 0;
        using (var defWriter = new StreamWriter(
            new FileStream(resolvedDefPath, FileMode.Create, FileAccess.Write, FileShare.None),
            new UTF8Encoding(false)))
        {
            foreach (var candidate in ReadJsonLines<DefReferenceCandidateRecord>(
                result.DefReferenceCandidateSpoolPath ?? throw new InvalidOperationException("Raw Def reference spool path is unavailable.")))
            {
                var ownerLoadId = candidate.OwnerPath is not null && definitionsByPath.TryGetValue(candidate.OwnerPath, out var ownerOffset)
                    ? ReadJsonLineAt<LoadIdDefinitionRecord>(definitionStream, ownerOffset).LoadId
                    : null;
                var resolvedCandidate = candidate with { OwnerLoadId = ownerLoadId };
                defWriter.Write(JsonSerializer.Serialize(resolvedCandidate));
                defWriter.Write((char)10);
                if (defSampleIndex < MaxReportSamples)
                    result.DefReferenceCandidates.Add(resolvedCandidate);
                defSampleIndex++;
            }
        }

        var resolvedReferencePath = result.ResolvedReferenceCandidateSpoolPath
            ?? throw new InvalidOperationException("Resolved reference spool path is unavailable.");
        var dependencyEdgePath = result.DependencyEdgeSpoolPath
            ?? throw new InvalidOperationException("Dependency edge spool path is unavailable.");
        var sampleIndex = 0;
        using (var referenceWriter = new StreamWriter(
            new FileStream(resolvedReferencePath, FileMode.Create, FileAccess.Write, FileShare.None),
            new UTF8Encoding(false)))
        using (var edgeWriter = new StreamWriter(
            new FileStream(dependencyEdgePath, FileMode.Create, FileAccess.Write, FileShare.None),
            new UTF8Encoding(false)))
        {
            foreach (var rawCandidate in ReadJsonLines<LoadIdReferenceRecord>(
                result.ReferenceCandidateSpoolPath ?? throw new InvalidOperationException("Raw reference spool path is unavailable.")))
            {
                var candidate = rawCandidate;
                LoadIdDefinitionRecord? uniqueMatch = null;
                int definitionCount;
                if (result.DuplicateLoadIdDefinitions.TryGetValue(candidate.LoadId, out var duplicateMatches))
                    definitionCount = duplicateMatches.Count;
                else if (result.UniqueLoadIdDefinitions.TryGetValue(candidate.LoadId, out var foundDefinition))
                {
                    uniqueMatch = foundDefinition;
                    definitionCount = 1;
                }
                else
                {
                    definitionCount = 0;
                }

                var uniquelyResolved = definitionCount == 1;
                var resolution = definitionCount switch
                {
                    0 => "Unresolved",
                    1 => "Unique",
                    _ => "Ambiguous"
                };
                Increment(result.ReferenceResolutionCounts, resolution);
                if (definitionCount > 1)
                    result.AmbiguousReferenceCandidateCount++;

                candidate = candidate with
                {
                    Resolved = uniquelyResolved,
                    TargetDefinitionCount = definitionCount,
                    TargetNamespace = GetLoadIdNamespace(candidate.LoadId)
                };
                referenceWriter.Write(JsonSerializer.Serialize(candidate));
                referenceWriter.Write((char)10);
                if (sampleIndex < MaxReportSamples)
                    result.ReferenceCandidates.Add(candidate);
                sampleIndex++;

                if (candidate.OwnerPath is null)
                    continue;

                var sourceLoadId = definitionsByPath.TryGetValue(candidate.OwnerPath, out var ownerOffset)
                    ? ReadJsonLineAt<LoadIdDefinitionRecord>(definitionStream, ownerOffset).LoadId
                    : null;
                var severity = ClassifyReferenceSeverity(candidate.FieldName, candidate.Prefix);
                var scope = ClassifyMigrationScope(candidate.OwnerPath);
                var dependencyGroup = ClassifyDependencyGroup(candidate.OwnerClassName, candidate.OwnerKind, candidate.OwnerPath, candidate.FieldName);
                var edge = new DependencyEdgeRecord(
                    sourceLoadId,
                    candidate.OwnerClassName,
                    candidate.OwnerKind,
                    candidate.OwnerPath,
                    candidate.FieldName,
                    candidate.LoadId,
                    PrefixToKind(candidate.Prefix),
                    uniquelyResolved,
                    definitionCount,
                    "Static LoadID-shaped text associated with nearest Class node; not runtime-confirmed Scribe_References",
                    severity,
                    scope,
                    dependencyGroup)
                {
                    FieldEvidence = candidate.FieldEvidence,
                    SourceNamespace = sourceLoadId is null ? "Unknown" : GetLoadIdNamespace(sourceLoadId),
                    TargetNamespace = candidate.TargetNamespace,
                    TargetObjectPath = uniqueMatch?.Path,
                    SourceMigrationDomain = ClassifyMigrationDomain(candidate.OwnerPath, candidate.OwnerKind ?? string.Empty),
                    SourceSubsystemCandidate = ClassifyObjectSubsystem(candidate.OwnerPath, candidate.OwnerClassName, candidate.OwnerKind)
                };
                edgeWriter.Write(JsonSerializer.Serialize(edge));
                edgeWriter.Write((char)10);
                result.DependencyEdgeRecordCount++;
                if (result.DependencyEdges.Count < MaxReportSamples)
                    result.DependencyEdges.Add(edge);
            }
        }

        using (var unresolvedWriter = new StreamWriter(
            new FileStream(result.UnresolvedReferenceSpoolPath ?? throw new InvalidOperationException("Unresolved reference spool path is unavailable."),
                FileMode.Create, FileAccess.Write, FileShare.None),
            new UTF8Encoding(false)))
        {
            foreach (var group in ReadLoadIdReferenceGroups(
                result.SortedReferenceCandidateSpoolPath ?? throw new InvalidOperationException("Sorted reference spool path is unavailable.")))
            {
                var definitionCount = result.DuplicateLoadIdDefinitions.TryGetValue(group.LoadId, out var duplicateMatches)
                    ? duplicateMatches.Count
                    : result.UniqueLoadIdDefinitions.ContainsKey(group.LoadId) ? 1 : 0;
                if (definitionCount > 0) continue;

                result.UnresolvedReferenceCandidateCount += group.Count;
                var unresolved = group.FirstCandidate with { Resolved = false, TargetDefinitionCount = 0 };
                unresolvedWriter.Write(JsonSerializer.Serialize(unresolved));
                unresolvedWriter.Write((char)10);
                result.UnresolvedReferenceRecordCount++;
                if (result.UnresolvedReferenceCandidates.Count < MaxReportSamples)
                    result.UnresolvedReferenceCandidates.Add(unresolved);
            }
        }

        // Owner-path lookup is no longer needed once Def/reference candidates and edges are resolved.
        result.LoadIdDefinitionOffsetByObjectPath.Clear();
    }

    private static bool IsPayloadFieldName(string fieldName) =>
        fieldName.EndsWith("Deflate", StringComparison.OrdinalIgnoreCase) ||
        fieldName.Equals("compressedThingMap", StringComparison.OrdinalIgnoreCase);

    private static bool IsDefReferenceField(string fieldName)
    {
        if (fieldName.Equals("def", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("defName", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("recipe", StringComparison.OrdinalIgnoreCase))
            return true;
        return fieldName.EndsWith("Def", StringComparison.OrdinalIgnoreCase);
    }

    private static string InferDefTypeHint(string fieldName)
    {
        if (fieldName.Equals("recipe", StringComparison.OrdinalIgnoreCase))
            return "RecipeDef (field-name hint)";
        if (fieldName.Equals("def", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("defName", StringComparison.OrdinalIgnoreCase))
            return "Unspecified Def type";
        if (fieldName.EndsWith("Def", StringComparison.OrdinalIgnoreCase))
            return char.ToUpperInvariant(fieldName[0]) + fieldName[1..] + " (field-name hint)";
        return "Unknown Def type";
    }

    private static void BuildDependencyClosures(ScribeInventoryResult result)
    {
        if (result.MapRoots.Count == 0)
        {
            result.MapRoots.Clear();
            return;
        }

        // Keep only source/parent path -> compact JSONL offsets in memory. Full object,
        // containment and dependency-edge records remain on disk and are loaded on demand.
        var containmentOffsetsByParent = new Dictionary<string, List<long>>(StringComparer.Ordinal);
        var containmentSpoolPath = result.StructuralContainmentSpoolPath
            ?? throw new InvalidOperationException("Structural containment spool path is unavailable.");
        foreach (var indexed in ReadJsonLinesWithOffsets<StructuralContainmentRecord>(containmentSpoolPath))
        {
            if (!containmentOffsetsByParent.TryGetValue(indexed.Record.ParentClassPath, out var offsets))
            {
                offsets = [];
                containmentOffsetsByParent.Add(indexed.Record.ParentClassPath, offsets);
            }
            offsets.Add(indexed.Offset);
        }

        var edgeOffsetsBySource = new Dictionary<string, List<(string FieldName, string TargetLoadId, long Offset)>>(StringComparer.Ordinal);
        var edgeSpoolPath = result.DependencyEdgeSpoolPath
            ?? throw new InvalidOperationException("Dependency edge spool path is unavailable.");
        foreach (var indexed in ReadJsonLinesWithOffsets<DependencyEdgeRecord>(edgeSpoolPath))
        {
            var edge = indexed.Record;
            if (edge.SourcePath is null) continue;
            if (!edgeOffsetsBySource.TryGetValue(edge.SourcePath, out var sourceOffsets))
            {
                sourceOffsets = [];
                edgeOffsetsBySource.Add(edge.SourcePath, sourceOffsets);
            }
            sourceOffsets.Add((edge.FieldName, edge.TargetLoadId, indexed.Offset));
        }

        foreach (var sourceOffsets in edgeOffsetsBySource.Values)
            sourceOffsets.Sort((left, right) =>
            {
                var compare = StringComparer.Ordinal.Compare(left.FieldName, right.FieldName);
                if (compare != 0) return compare;
                return StringComparer.Ordinal.Compare(left.TargetLoadId, right.TargetLoadId);
            });

        using (var containmentStream = new FileStream(containmentSpoolPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.RandomAccess))
        using (var edgeStream = new FileStream(edgeSpoolPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.RandomAccess))
        {
            foreach (var root in result.MapRoots.OrderBy(x => x.Path, StringComparer.Ordinal))
            {
                var pending = new Queue<string>();
                var visited = new HashSet<string>(StringComparer.Ordinal);
                pending.Enqueue(root.Path);
                var structuralCount = 0;
                var uniqueCount = 0;
                var ambiguousCount = 0;
                var unresolvedCount = 0;
                var incidentalCount = 0;
                var repeatedCount = 0;

                while (pending.Count > 0)
                {
                    var currentPath = pending.Dequeue();
                    if (!visited.Add(currentPath))
                    {
                        repeatedCount++;
                        continue;
                    }

                    if (containmentOffsetsByParent.TryGetValue(currentPath, out var childOffsets))
                    {
                        foreach (var childOffset in childOffsets)
                        {
                            var containment = ReadJsonLineAt<StructuralContainmentRecord>(containmentStream, childOffset);
                            structuralCount++;
                            var childPath = containment.ChildClassPath;
                            if (!visited.Contains(childPath))
                                pending.Enqueue(childPath);
                            else
                                repeatedCount++;
                        }
                    }

                    if (!edgeOffsetsBySource.TryGetValue(currentPath, out var edgeOffsets))
                        continue;

                    foreach (var edgeOffset in edgeOffsets)
                    {
                        var edge = ReadJsonLineAt<DependencyEdgeRecord>(edgeStream, edgeOffset.Offset);
                        if (edge.FieldEvidence == "Likely incidental scalar text")
                        {
                            incidentalCount++;
                            continue;
                        }

                        if (edge.TargetDefinitionCount == 0)
                        {
                            unresolvedCount++;
                            continue;
                        }

                        if (edge.TargetDefinitionCount > 1)
                        {
                            ambiguousCount++;
                            continue;
                        }

                        uniqueCount++;
                        // TargetObjectPath is set only from the unique LoadID definition selected
                        // during reference resolution; a second all-object path set is redundant.
                        if (edge.TargetObjectPath is null)
                            continue;
                        if (!visited.Contains(edge.TargetObjectPath))
                            pending.Enqueue(edge.TargetObjectPath);
                        else
                            repeatedCount++;
                    }
                }

                result.DependencyClosures.Add(new DependencyClosureRecord(
                    root.Path,
                    root.ClassName,
                    root.CandidateLoadId,
                    visited.Count,
                    structuralCount,
                    uniqueCount,
                    ambiguousCount,
                    unresolvedCount,
                    incidentalCount,
                    repeatedCount,
                    "Map-rooted static closure over structural Class containment and unique LoadID-shaped reference candidates; not runtime ownership or Scribe cross-reference proof."));
            }
        }

        containmentOffsetsByParent.Clear();
        edgeOffsetsBySource.Clear();
        result.MapRoots.Clear();
    }

    private static string GetLoadIdNamespace(string loadId)
    {
        var match = LoadIdPattern.Match(loadId);
        return match.Success ? CanonicalLoadIdNamespace(match.Groups["prefix"].Value) : "Unknown";
    }

    private static string CanonicalLoadIdNamespace(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix)) return "Unknown";
        return prefix.ToLowerInvariant() switch
        {
            "worldobject" => "WorldObject",
            "gamecondition" => "GameCondition",
            "storagegroup" => "StorageGroup",
            "ritualobligation" => "RitualObligation",
            "passingship" => "PassingShip",
            "transportship" => "TransportShip",
            "shipjob" => "ShipJob",
            "structuresketch" => "StructureSketch",
            "animalpen" => "AnimalPen",
            "cocoongroup" => "CocoonGroup",
            "transportergroup" => "TransporterGroup",
            _ => char.ToUpperInvariant(prefix[0]) + prefix[1..].ToLowerInvariant()
        };
    }

    private static string ClassifyObjectRelationship(NodeFrame frame, string kind)
    {
        var className = frame.ClassName?.Split(',')[0].Trim() ?? string.Empty;
        var parentClass = frame.EnclosingClassName ?? string.Empty;
        if (parentClass.Contains("ThingOwner", StringComparison.OrdinalIgnoreCase) ||
            frame.Path.Contains("/innerContainer[", StringComparison.OrdinalIgnoreCase) ||
            frame.Path.Contains("/innerList[", StringComparison.OrdinalIgnoreCase) ||
            frame.Path.Contains("/contents[", StringComparison.OrdinalIgnoreCase))
            return "ContainerChildCandidate";
        var componentCollection = frame.Path.Contains("/comps[", StringComparison.OrdinalIgnoreCase) ||
            frame.Path.Contains("/components[", StringComparison.OrdinalIgnoreCase) ||
            frame.Path.Contains("/modComponents[", StringComparison.OrdinalIgnoreCase);
        if (kind is "ThingComp" or "PawnComp" or "HediffComp" or "WorldObjectComp" or "MapComponent" ||
            (componentCollection && (className.EndsWith("Comp", StringComparison.OrdinalIgnoreCase) ||
                                     className.Contains("Component", StringComparison.OrdinalIgnoreCase))))
            return "ComponentOfParentCandidate";
        if (frame.Path.Contains("/maps[", StringComparison.OrdinalIgnoreCase) && (kind is "Thing" or "Pawn"))
            return "MapResidentCandidate";
        if (frame.Path.Contains("/worldPawns[", StringComparison.OrdinalIgnoreCase))
            return "WorldPawnRegistryMemberCandidate";
        if (frame.Path.Contains("/worldObjects[", StringComparison.OrdinalIgnoreCase))
            return "WorldObjectRegistryMemberCandidate";
        if (frame.Path.Contains("/factions[", StringComparison.OrdinalIgnoreCase))
            return "FactionRegistryMemberCandidate";
        return frame.EnclosingClassPath is null ? "TopLevelSerializedObjectCandidate" : "NestedSerializedObjectCandidate";
    }

    private static string ClassifyObjectSubsystem(NodeFrame frame, string kind) =>
        ClassifyObjectSubsystem(frame.Path, frame.ClassName, kind, frame.EnclosingClassName);

    private static string ClassifyObjectSubsystem(string path, string? className, string? kind, string? parentClassName = null)
    {
        var typeName = (className ?? string.Empty).Split(',')[0].Trim();
        var parentType = (parentClassName ?? string.Empty).Split(',')[0].Trim();

        if (kind == "Map")
            return "MapContainers";
        if (path.Contains("/worldPawns[", StringComparison.OrdinalIgnoreCase))
            return "WorldPawnsRegistry";
        if (path.Contains("/worldObjects[", StringComparison.OrdinalIgnoreCase))
            return "WorldObjectsRegistry";
        if (path.Contains("/factionManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/factions[", StringComparison.OrdinalIgnoreCase))
            return "FactionRegistry";
        if (path.Contains("/ideoManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/ideologyManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/precepts[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/ritualObligations[", StringComparison.OrdinalIgnoreCase) ||
            typeName.Contains("Ideo", StringComparison.OrdinalIgnoreCase) ||
            typeName.Contains("Precept", StringComparison.OrdinalIgnoreCase))
            return "IdeologyAndPrecepts";
        if (path.Contains("/researchManager[", StringComparison.OrdinalIgnoreCase))
            return "ResearchManager";
        if (path.Contains("/billStack[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/bills[", StringComparison.OrdinalIgnoreCase) || kind == "Bill" ||
            typeName.Contains("BillStack", StringComparison.OrdinalIgnoreCase))
            return "BillStack";
        if (path.Contains("/zoneManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/zones[", StringComparison.OrdinalIgnoreCase) || kind == "Zone")
            return "Zones";
        if (path.Contains("/areaManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/areas[", StringComparison.OrdinalIgnoreCase) || kind == "Area")
            return "Areas";
        if (path.Contains("/storageGroup", StringComparison.OrdinalIgnoreCase) ||
            typeName.Contains("StorageGroup", StringComparison.OrdinalIgnoreCase))
            return "StorageGroups";
        if (kind == "MapComponent" || typeName.Contains("MapComponent", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/mapComponents[", StringComparison.OrdinalIgnoreCase))
            return "MapComponents";
        if (kind is "ThingComp" or "PawnComp" or "HediffComp" or "WorldObjectComp")
            return "ThingAndPawnComponents";
        if (typeName.Contains("WorldComponent", StringComparison.OrdinalIgnoreCase) ||
            typeName.Contains("GameComponent", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/gameComponents[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/worldComponents[", StringComparison.OrdinalIgnoreCase))
            return "WorldOrGameComponents";

        string[] pawnTrackerSegments =
        [
            "/needs[", "/healthTracker[", "/skills[", "/apparel[", "/equipment[", "/inventory[",
            "/genes[", "/abilities[", "/relations[", "/story[", "/records[", "/mindState[",
            "/jobs[", "/stances[", "/workSettings[", "/guest[", "/royalty[", "/ideo[",
            "/ageTracker[", "/carryTracker[", "/drafter[", "/timetable[", "/training[",
            "/foodRestriction[", "/drugPolicy[", "/outfits[", "/mechanitor["
        ];
        if (pawnTrackerSegments.Any(segment => path.Contains(segment, StringComparison.OrdinalIgnoreCase)) ||
            parentType.Equals("Pawn", StringComparison.OrdinalIgnoreCase))
            return "PawnTrackersAndState";

        if (typeName.Contains("ThingOwner", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/innerContainer[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/innerList[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/contents[", StringComparison.OrdinalIgnoreCase))
            return "ThingOwnerContainers";
        if (path.Contains("/maps[", StringComparison.OrdinalIgnoreCase) && (kind is "Thing" or "Pawn"))
            return "MapThingsAndPawns";
        return "UnclassifiedRequiresAudit";
    }

    private static string ClassifyMigrationDomain(string path, string kind)
    {
        if (kind.Equals("Map", StringComparison.OrdinalIgnoreCase)) return "MapContainer";
        if (path.Contains("/researchManager[", StringComparison.OrdinalIgnoreCase)) return "ResearchMergeCandidate";
        if (path.Contains("/worldPawns[", StringComparison.OrdinalIgnoreCase)) return "WorldPawnCandidate";
        if (path.Contains("/ideoManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/ideologyManager[", StringComparison.OrdinalIgnoreCase)) return "SharedIdeologyDependency";
        if (path.Contains("/maps[", StringComparison.OrdinalIgnoreCase)) return "ColonyMapContentCandidate";
        if (path.Contains("/worldObjects[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/factionManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/factions[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/questManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/history[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/tickManager[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/diplomacy[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/world[", StringComparison.OrdinalIgnoreCase)) return "WorldAuthorityCandidate";
        if (path.Contains("/game[", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/components[", StringComparison.OrdinalIgnoreCase)) return "SharedOrGlobalDependencyCandidate";
        return "UnclassifiedRequiresAudit";
    }

    private static string ClassifyFieldEvidence(string field, string path)
    {
        if (field.Equals("label", StringComparison.OrdinalIgnoreCase) || field.Equals("name", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("description", StringComparison.OrdinalIgnoreCase) || field.Equals("text", StringComparison.OrdinalIgnoreCase))
            return "Likely incidental scalar text";
        if (field.Equals("id", StringComparison.OrdinalIgnoreCase) || field.Equals("loadID", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("uniqueID", StringComparison.OrdinalIgnoreCase) || field.Equals("thingIDNumber", StringComparison.OrdinalIgnoreCase))
            return "Ambiguous identity-like field";
        if (field.Equals("li", StringComparison.OrdinalIgnoreCase) || field.Equals("key", StringComparison.OrdinalIgnoreCase) || field.Equals("value", StringComparison.OrdinalIgnoreCase))
            return "Collection entry candidate; lookup mode unknown";
        if (ReferenceLikeFieldNames.Contains(field))
            return "Reference-like field name; runtime unverified";
        if (field.EndsWith("ID", StringComparison.OrdinalIgnoreCase) || field.EndsWith("LoadID", StringComparison.OrdinalIgnoreCase))
            return "Identity/reference-like suffix; runtime unverified";
        return "LoadID-shaped text only";
    }

    private static string PrefixToKind(string prefix) => prefix.ToLowerInvariant() switch
    {
        "thing" => "Thing/Pawn",
        "map" => "Map",
        "worldobject" => "WorldObject",
        "faction" => "Faction",
        "zone" => "Zone",
        "area" => "Area",
        "lord" => "Lord",
        "bill" => "Bill",
        "quest" => "Quest",
        "hediff" => "Hediff",
        "gene" => "Gene",
        "ability" => "Ability",
        "battle" => "Battle",
        "tale" => "Tale",
        "job" => "Job",
        "storagegroup" => "StorageGroup",
        _ => prefix
    };

    private static string ClassifyReferenceSeverity(string fieldName, string prefix)
    {
        var field = fieldName.Trim();
        if (field.Equals("map", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("faction", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("pawn", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("otherPawn", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("thing", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("parent", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("parentHolder", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("owner", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("holder", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("holdingOwner", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("thingOwner", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("innerContainer", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("heldThings", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("containedThing", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("containedThings", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("claimant", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("target", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("destination", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("caravan", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("transportShip", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("passingShip", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("job", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("currentJob", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("quest", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("lord", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("bill", StringComparison.OrdinalIgnoreCase) ||
            field.Equals("mapParent", StringComparison.OrdinalIgnoreCase))
            return "High-potential-impact";

        if (prefix.Equals("Thing", StringComparison.OrdinalIgnoreCase) ||
            prefix.Equals("Map", StringComparison.OrdinalIgnoreCase) ||
            prefix.Equals("Faction", StringComparison.OrdinalIgnoreCase) ||
            prefix.Equals("WorldObject", StringComparison.OrdinalIgnoreCase))
            return "Medium-potential-impact";

        return "Low-potential-impact";
    }

    private static string ClassifyMigrationScope(string ownerPath)
    {
        if (ownerPath.Contains("/maps[", StringComparison.OrdinalIgnoreCase)) return "Map-local";
        if (ownerPath.Contains("/worldPawns[", StringComparison.OrdinalIgnoreCase)) return "World-pawn";
        if (ownerPath.Contains("/worldObjects[", StringComparison.OrdinalIgnoreCase)) return "World-object";
        if (ownerPath.Contains("/factionManager[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/factions[", StringComparison.OrdinalIgnoreCase)) return "Faction/global";
        if (ownerPath.Contains("/researchManager[", StringComparison.OrdinalIgnoreCase)) return "Research";
        if (ownerPath.Contains("/components[", StringComparison.OrdinalIgnoreCase)) return "Game/map component";
        return "Game-global";
    }

    private static string ClassifyDependencyGroup(string? ownerClassName, string? ownerKind, string ownerPath, string fieldName)
    {
        var className = (ownerClassName ?? string.Empty).Split(',')[0];
        if (className.Contains("ThingOwner", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/innerContainer[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/innerList[", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Equals("innerContainer", StringComparison.OrdinalIgnoreCase))
            return "ThingOwner/container contents";

        if (ownerPath.Contains("/worldPawns[", StringComparison.OrdinalIgnoreCase))
            return "World-pawn references";

        if (ownerPath.Contains("/ideoManager[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/ideologyManager[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/precepts[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/ritualObligations[", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Ideo", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Precept", StringComparison.OrdinalIgnoreCase))
            return "Ideology/precept state";

        if (ownerKind == "Pawn" ||
            ownerPath.Contains("/needs[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/healthTracker[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/skills[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/apparel[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/equipment[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/inventory[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/genes[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/abilities[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/relations[", StringComparison.OrdinalIgnoreCase))
            return "Pawn trackers/state";

        if (ownerKind == "Bill" || className.Contains("Bill", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/billStack[", StringComparison.OrdinalIgnoreCase))
            return "Bills/work orders";

        if (ownerPath.Contains("/zoneManager[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/zones[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/areaManager[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/areas[", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Zone_", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("Area_", StringComparison.OrdinalIgnoreCase))
            return "Zones/areas";

        if (ownerPath.Contains("/storageGroup", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("StorageGroup", StringComparison.OrdinalIgnoreCase))
            return "Storage groups";

        if (ownerPath.Contains("/components[", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("MapComponent", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("WorldComponent", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("GameComponent", StringComparison.OrdinalIgnoreCase))
            return "Map/game components";

        if (ownerPath.Contains("/worldObjects[", StringComparison.OrdinalIgnoreCase))
            return "World-object references";
        if (ownerPath.Contains("/factionManager[", StringComparison.OrdinalIgnoreCase) ||
            ownerPath.Contains("/factions[", StringComparison.OrdinalIgnoreCase))
            return "Faction state";
        if (ownerPath.Contains("/researchManager[", StringComparison.OrdinalIgnoreCase))
            return "Research state";
        if (ownerKind is "Thing" or "Pawn" || ownerPath.Contains("/maps[", StringComparison.OrdinalIgnoreCase))
            return "Map Things/buildings";
        return "Global state/other";
    }

    private static CompressedPayloadRecord AnalyzePayload(string elementName, string path, string text, NodeFrame? parent)
    {
        var width = parent?.MapWidth;
        var verticalSize = parent?.MapVerticalSize;
        var height = parent?.MapHeight;
        int? expectedCells = null;
        try
        {
            if (width.HasValue && verticalSize.HasValue && height.HasValue)
                expectedCells = checked(width.Value * verticalSize.Value * height.Value);
            var encoded = Convert.FromBase64String(text);
            var isDeflate = elementName.EndsWith("Deflate", StringComparison.OrdinalIgnoreCase);
            var decoded = isDeflate ? Inflate(encoded) : encoded;
            var decodedHash = Convert.ToHexString(SHA256.HashData(decoded));
            var isThingMap = elementName.Equals("compressedThingMap", StringComparison.OrdinalIgnoreCase) ||
                             elementName.Equals("compressedThingMapDeflate", StringComparison.OrdinalIgnoreCase);

            if (!isThingMap)
                return new CompressedPayloadRecord(elementName, path, "decoded",
                    "base64 + " + (isDeflate ? "Deflate" : "raw bytes") + "; " + DescribeGridShape(decoded.Length, expectedCells),
                    encoded.Length, decoded.Length, decodedHash, width, verticalSize, height, expectedCells, null, null, null, null, [], null);

            if (decoded.Length > 0 && decoded[0] == (byte)'<')
                return new CompressedPayloadRecord(elementName, path, "decoded", "XML-like payload (not interpreted as native ushort grid)",
                    encoded.Length, decoded.Length, decodedHash, width, verticalSize, height, expectedCells, null, null, null, null, [],
                    "Payload begins with XML markup. Kept as opaque decoded bytes; no schema assumption was applied.");

            if ((decoded.Length & 1) != 0)
                return new CompressedPayloadRecord(elementName, path, "decoded", "binary; odd byte count, not a complete ushort grid",
                    encoded.Length, decoded.Length, decodedHash, width, verticalSize, height, expectedCells, null, null, null, null, [],
                    "Native MapFileCompressor uses ushort-per-cell data; decoded byte count is odd.");

            var counts = new Dictionary<ushort, int>();
            var nonZero = 0;
            for (var offset = 0; offset < decoded.Length; offset += 2)
            {
                var value = BinaryPrimitives.ReadUInt16LittleEndian(decoded.AsSpan(offset, 2));
                if (value == 0) continue;
                nonZero++;
                counts.TryGetValue(value, out var count);
                counts[value] = count + 1;
            }

            var cellCount = decoded.Length / 2;
            var matches = expectedCells.HasValue ? cellCount == expectedCells.Value : (bool?)null;
            var topHashes = counts.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(20)
                .Select(x => new ShortHashCount(x.Key, x.Value)).ToList();
            return new CompressedPayloadRecord(elementName, path, "decoded", "ushort little-endian per-cell grid candidate",
                encoded.Length, decoded.Length, decodedHash, width, verticalSize, height, expectedCells, cellCount, nonZero, counts.Count,
                matches, topHashes,
                matches == false ? "Decoded cell count does not match mapInfo.Size.x × Size.y × Size.z. Do not interpret this payload as a validated native map grid." :
                "Short hashes are ThingDef.shortHash candidates. Resolving them to DefName requires the active runtime DefDatabase and back-compat table.");
        }
        catch (Exception ex) when (ex is FormatException or IOException or ArgumentException or OverflowException)
        {
            return new CompressedPayloadRecord(elementName, path, "failed", "unknown", 0, 0, null, width, verticalSize, height,
                expectedCells, null, null, null, null, [], ex.Message);
        }
    }

    private static string DescribeGridShape(int decodedBytes, int? expectedCells)
    {
        if (!expectedCells.HasValue || expectedCells.Value <= 0)
            return "map dimensions unavailable; payload layout unknown";

        var cells = (long)expectedCells.Value;
        if (decodedBytes == cells)
            return "1 byte per cell size candidate";
        if (decodedBytes == cells * 2)
            return "2 bytes per cell size candidate";
        if (decodedBytes == cells * 4)
            return "4 bytes per cell size candidate";
        if (decodedBytes == cells * 8)
            return "8 bytes per cell size candidate";
        if (decodedBytes == (cells + 7) / 8)
            return "packed bit-grid size candidate";

        return "decoded length does not match common per-cell or packed-bit sizes";
    }

    private static byte[] Inflate(byte[] input)
    {
        if (input.Length == 0) return [];
        if (HasZlibHeader(input))
        {
            try
            {
                using var source = new MemoryStream(input, writable: false);
                using var zlib = new ZLibStream(source, CompressionMode.Decompress);
                return ReadLimited(zlib);
            }
            catch (Exception ex) when (ex is InvalidDataException || ex is IOException)
            {
                // Some legacy DeflateStream readers expect the raw stream after the two-byte zlib header.
            }
        }

        try
        {
            using var source = new MemoryStream(input, writable: false);
            using var deflate = new DeflateStream(source, CompressionMode.Decompress);
            return ReadLimited(deflate);
        }
        catch (Exception ex) when (HasZlibHeader(input) && input.Length > 6 && (ex is InvalidDataException || ex is IOException))
        {
            using var source = new MemoryStream(input, 2, input.Length - 2, writable: false);
            using var deflate = new DeflateStream(source, CompressionMode.Decompress);
            return ReadLimited(deflate);
        }
    }

    private static byte[] ReadLimited(Stream decompressor)
    {
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = decompressor.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + read > MaxDecodedPayloadBytes)
                throw new InvalidDataException("Decoded payload exceeds the configured safety limit.");
            output.Write(buffer, 0, read);
        }
        return output.ToArray();
    }

    private static bool HasZlibHeader(byte[] bytes)
    {
        if (bytes.Length < 2) return false;
        var cmf = bytes[0];
        var flg = bytes[1];
        return (cmf & 0x0F) == 8 && (cmf >> 4) <= 7 && (((cmf << 8) | flg) % 31) == 0;
    }

    private static bool TryParseMapSize(string value, out int width, out int verticalSize, out int height)
    {
        var match = Vec3SizePattern.Match(value);
        if (match.Success &&
            int.TryParse(match.Groups["x"].Value, out width) &&
            int.TryParse(match.Groups["y"].Value, out verticalSize) &&
            int.TryParse(match.Groups["z"].Value, out height))
            return width > 0 && verticalSize > 0 && height > 0;

        width = 0;
        verticalSize = 0;
        height = 0;
        return false;
    }

    private static void Increment(Dictionary<string, int> counts, string key)
    {
        counts.TryGetValue(key, out var current);
        counts[key] = current + 1;
    }

    public static void RunSelfTests()
    {
        var temp = Path.Combine(Path.GetTempPath(), "csm-scribe-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var boundedResult = new ScribeInventoryResult();
            var boundedOwner = new NodeFrame("thing", "/thing[1]", "Verse.Thing", null);
            var identityField = new NodeFrame("id", "/thing[1]/id[1]", null, boundedOwner);
            identityField.AppendText("Thing_Bounded42");
            CompleteFrame(identityField, boundedOwner, boundedResult);
            var largeScalarField = new NodeFrame("description", "/thing[1]/description[1]", null, boundedOwner);
            largeScalarField.AppendText(new string('x', MaxCapturedScalarTextCharacters + 32));
            CompleteFrame(largeScalarField, boundedOwner, boundedResult);
            var largePayloadField = new NodeFrame("compressedThingMap", "/thing[1]/compressedThingMap[1]", null, boundedOwner);
            largePayloadField.AppendText(new string('A', MaxCapturedPayloadTextCharacters + 32));
            CompleteFrame(largePayloadField, boundedOwner, boundedResult);
            if (!boundedOwner.DirectValues.TryGetValue("id", out var boundedId) || boundedId != "Thing_Bounded42" ||
                boundedOwner.DirectValues.ContainsKey("description") || boundedResult.TruncatedTextNodeCount != 2 ||
                boundedResult.CompressedPayloads.Count != 1 || boundedResult.CompressedPayloads[0].Status != "skipped-input-limit" ||
                boundedResult.TruncatedTextNodes.Count != 2 ||
                boundedResult.TruncatedTextNodes[0].Path != "/thing[1]/description[1]" ||
                !boundedResult.TruncatedTextNodes[1].PayloadCandidate)
                throw new InvalidOperationException("Bounded XML text capture and identity-only parent value retention test failed.");

            var savePath = Path.Combine(temp, "synthetic.rws");
            var opaquePath = Path.Combine(temp, "opaque");
            var rawGrid = new byte[12];
            BinaryPrimitives.WriteUInt16LittleEndian(rawGrid.AsSpan(0, 2), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(rawGrid.AsSpan(2, 2), 42);
            BinaryPrimitives.WriteUInt16LittleEndian(rawGrid.AsSpan(4, 2), 42);
            BinaryPrimitives.WriteUInt16LittleEndian(rawGrid.AsSpan(6, 2), 7);
            BinaryPrimitives.WriteUInt16LittleEndian(rawGrid.AsSpan(8, 2), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(rawGrid.AsSpan(10, 2), 7);

            byte[] compressed;
            using (var output = new MemoryStream())
            {
                using (var zlib = new ZLibStream(output, CompressionLevel.Optimal, leaveOpen: true))
                    zlib.Write(rawGrid, 0, rawGrid.Length);
                compressed = output.ToArray();
            }

            var legacyDeflate = compressed.Length > 6 ? compressed[2..] : compressed;
            var xml = "<savegame><game><maps>" +
                "<li Class=\"Verse.Map\"><uniqueID>7</uniqueID>" +
                "<mapInfo Class=\"Verse.MapInfo\"><size>(3, 1, 2)</size></mapInfo>" +
                "<terrainGrid><topGridDeflate>" + Convert.ToBase64String(compressed) + "</topGridDeflate></terrainGrid>" +
                "<compressedThingMapDeflate>" + Convert.ToBase64String(compressed) + "</compressedThingMapDeflate>" +
                "<things><thing Class=\"Verse.Building\"><def>Thing_SteelWall</def><id>Thing_SteelWall42</id><faction>Faction_1</faction><map>Map_7</map><target>Thing_Missing998</target></thing><li Class=\"Pawn\"><id>Thing_Human77</id><faction>Faction_1</faction></li></things>" +
                "<modComponent Class=\"MedievalOverhaul.SomeComponent\"><state>opaque-value</state><nested Class=\"Pawn\"><id>Thing_Human88</id><label>Thing_Human77</label><faction>Faction_1</faction></nested></modComponent>" +
                "</li>" +
                "<li Class=\"Verse.Map\"><uniqueID>8</uniqueID><mapInfo Class=\"Verse.MapInfo\"><size>(3, 1, 2)</size></mapInfo>" +
                "<compressedThingMap>" + Convert.ToBase64String(rawGrid) + "</compressedThingMap></li>" +
                "<li Class=\"Verse.Map\"><uniqueID>9</uniqueID><mapInfo Class=\"Verse.MapInfo\"><size>(3, 1, 2)</size></mapInfo>" +
                "<compressedThingMapDeflate>" + Convert.ToBase64String(legacyDeflate) + "</compressedThingMapDeflate></li>" +
                "</maps><worldPawns><li Class=\"Pawn\"><other>Thing_Human77</other></li></worldPawns>" +
                "<factions><li Class=\"RimWorld.Faction\"><loadID>1</loadID></li>" +
                "<li Class=\"RimWorld.Faction\"><loadID>1</loadID></li></factions>" +
                "<billStack><bills><li Class=\"RimWorld.Bill_Production\"><recipe>MakeSteel</recipe><loadID>2</loadID></li></bills></billStack>" +
                "<lordManager><lords><li Class=\"Verse.AI.Group.Lord\"><loadID>3</loadID></li></lords></lordManager>" +
                "<questManager><quests><li Class=\"RimWorld.Quest\"><id>4</id></li></quests></questManager>" +
                "<hediffSet><hediffs><li Class=\"Verse.HediffWithComps\"><loadID>5</loadID></li></hediffs></hediffSet>" +
                "<geneSet><genes><li Class=\"Verse.Gene\"><loadID>6</loadID></li></genes></geneSet>" +
                "<abilities><li Class=\"RimWorld.Ability\"><Id>7</Id></li></abilities>" +
                "<tales><li Class=\"RimWorld.Tale_DoublePawn\"><id>8</id></li></tales>" +
                "<battles><li Class=\"Verse.Battle\"><loadID>9</loadID></li></battles>" +
                "<activeConditions><li Class=\"RimWorld.GameCondition_ToxicFallout\"><uniqueID>10</uniqueID></li></activeConditions>" +
                "<plans><li Class=\"Verse.Plan\"><ID>11</ID></li></plans>" +
                "<areas><li Class=\"RimWorld.Area_Home\"><ID>12</ID></li></areas>" +
                "<target>Thing_Missing999</target></game></savegame>";
            File.WriteAllText(savePath, xml, new UTF8Encoding(false));

            var before = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(savePath)));
            var inventory = Analyze(savePath, "T", opaquePath);
            var after = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(savePath)));

            if (before != after) throw new InvalidOperationException("Scribe analyzer modified its input fixture.");
            if (!inventory.LoadIdDefinitions.Any(x => x.LoadId == "Thing_SteelWall42"))
                throw new InvalidOperationException("Thing LoadID reconstruction test failed.");
            if (!inventory.LoadIdDefinitions.Any(x => x.LoadId == "Map_7"))
                throw new InvalidOperationException("Map LoadID reconstruction test failed.");
            if (!inventory.LoadIdDefinitions.Any(x => x.LoadId == "Faction_1"))
                throw new InvalidOperationException("Faction LoadID reconstruction test failed.");
            var extendedIds = new[] { "Bill_MakeSteel_2", "Lord_3", "Quest_4", "Hediff_5", "Gene_6", "Ability_7", "Tale_8", "Battle_9", "GameCondition_ToxicFallout_10", "Plan_11", "Area_12_Home" };
            foreach (var expectedId in extendedIds)
                if (!inventory.LoadIdDefinitions.Any(x => x.LoadId == expectedId))
                    throw new InvalidOperationException("Extended LoadID reconstruction test failed for " + expectedId + ".");
            if (inventory.ReferenceCandidates.Count(x => x.Resolved) < 2)
                throw new InvalidOperationException("Scribe reference resolution candidate test failed.");
            if (inventory.UnresolvedReferenceCandidateCount < 1)
                throw new InvalidOperationException("Unresolved reference candidate test failed.");
            var mapEdge = inventory.DependencyEdges.FirstOrDefault(x => x.SourceClassName == "Verse.Building" &&
                x.FieldName == "map" && x.TargetLoadId == "Map_7");
            if (mapEdge is null || !mapEdge.TargetResolved || !mapEdge.IsUniquelyResolved ||
                mapEdge.TargetNamespace != "Map" || mapEdge.TargetObjectPath is null ||
                !mapEdge.TargetObjectPath.EndsWith("/maps[1]/li[1]", StringComparison.Ordinal) ||
                mapEdge.DependencyGroup != "Map Things/buildings")
                throw new InvalidOperationException("Owner-associated unique Map dependency edge resolution test failed.");
            if (!inventory.DependencyEdges.Any(x => x.SourceClassName == "Pawn" && x.FieldName == "other" &&
                x.DependencyGroup == "World-pawn references"))
                throw new InvalidOperationException("World-pawn dependency grouping test failed.");
            if (!inventory.DependencyEdges.Any(x => x.SourceClassName == "Verse.Building" && x.FieldName == "target" && x.TargetLoadId == "Thing_Missing998" && !x.TargetResolved))
                throw new InvalidOperationException("Owner-associated unresolved dependency edge test failed.");
            if (inventory.DependencyEdges.Any(x =>
                (x.FieldName.Equals("id", StringComparison.OrdinalIgnoreCase) ||
                 x.FieldName.Equals("def", StringComparison.OrdinalIgnoreCase)) &&
                (x.TargetLoadId == "Thing_SteelWall42" || x.TargetLoadId == "Thing_Human77" || x.TargetLoadId == "Thing_SteelWall")))
                throw new InvalidOperationException("Owner identity/Def fields were incorrectly emitted as dependency edges.");
            if (!inventory.StructuralContainment.Any(x => x.ChildLoadId == "Thing_Human88" && x.ParentClassPath.Contains("modComponent", StringComparison.Ordinal)))
                throw new InvalidOperationException("Nested Class containment inside opaque subtree was lost.");
            if (!inventory.StructuralContainment.Any(x => x.ChildClassPath.Contains("modComponent[1]", StringComparison.Ordinal) && x.ParentClassPath.EndsWith("/maps[1]/li[1]", StringComparison.Ordinal)))
                throw new InvalidOperationException("Opaque root lost its enclosing map Class context.");
            if (!inventory.DependencyEdges.Any(x => x.SourceLoadId == "Thing_Human88" && x.FieldName == "label" && x.FieldEvidence == "Likely incidental scalar text"))
                throw new InvalidOperationException("Incidental scalar evidence classification failed.");
            var ambiguousFactionEdge = inventory.DependencyEdges.FirstOrDefault(x => x.TargetLoadId == "Faction_1");
            if (ambiguousFactionEdge is null || ambiguousFactionEdge.TargetResolved ||
                ambiguousFactionEdge.IsUniquelyResolved || ambiguousFactionEdge.TargetObjectPath is not null ||
                ambiguousFactionEdge.TargetNamespace != "Faction" ||
                ambiguousFactionEdge.ResolutionStatus != "Ambiguous duplicate candidates")
                throw new InvalidOperationException("Duplicate target must remain ambiguous and must not be linked to an arbitrary node.");
            if (!inventory.ReferenceResolutionCounts.TryGetValue("Ambiguous", out var ambiguousCount) || ambiguousCount == 0)
                throw new InvalidOperationException("Ambiguous reference-resolution summary was not populated.");
            var mapClosure = inventory.DependencyClosures.FirstOrDefault(x =>
                x.RootObjectPath.EndsWith("/maps[1]/li[1]", StringComparison.Ordinal));
            if (mapClosure is null || mapClosure.ReachableObjectCount < 4 ||
                mapClosure.AmbiguousReferenceEdgeCount == 0 || mapClosure.UnresolvedReferenceEdgeCount == 0 ||
                mapClosure.IncidentalReferenceCandidateCount == 0 || mapClosure.RepeatedNodeLinkCount == 0)
                throw new InvalidOperationException("Map-rooted dependency closure must retain unique, ambiguous, unresolved, incidental and repeated-link evidence.");
            var domainSave = Path.Combine(temp, "domains.rws");
            File.WriteAllText(domainSave, "<savegame><game><maps><li Class=\"Verse.Map\"><uniqueID>7</uniqueID><things><li Class=\"Verse.Building\"><id>Thing_Wall1</id></li></things></li></maps><researchManager Class=\"ResearchManager\"><currentProj>Smithing</currentProj></researchManager><world><factions><li Class=\"Faction\"><loadID>4</loadID></li></factions><worldObjects><li Class=\"WorldObject\"><id>9</id></li></worldObjects></world><thingOwner Class=\"Verse.ThingOwner\"><innerList><li Class=\"Verse.Thing\"><id>Thing_Contained</id><thingDef>thing_steelwall</thingDef></li></innerList></thingOwner><thing Class=\"Verse.Building\"><id>Thing_ComponentParent</id><def>Thing_SteelWall</def><thingDef>Thing_SteelWall</thingDef><parentHolder>Thing_Contained</parentHolder><comps><li Class=\"Verse.ThingComp\"><state>1</state></li></comps></thing><billStack><bills><li Class=\"RimWorld.Bill_Production\"><recipe>MakeSteel</recipe><loadID>2</loadID><target>Thing_ComponentParent</target></li></bills></billStack><zoneManager><zones><li Class=\"RimWorld.Zone_Growing\"><ID>3</ID><target>Thing_ComponentParent</target></li></zones></zoneManager><areaManager><areas><li Class=\"RimWorld.Area_Home\"><ID>4</ID></li></areas></areaManager><storageGroups><li Class=\"Verse.StorageGroup\"><loadID>StorageGroup_5</loadID></li></storageGroups><mapComponents><li Class=\"RimWorld.MapComponentTest\"><target>Thing_ComponentParent</target></li></mapComponents><gameComponents><li Class=\"Verse.GameComponentTest\"><target>Thing_ComponentParent</target></li></gameComponents><ideoManager><ideologies><li Class=\"RimWorld.Ideo\"><loadID>Ideo_7</loadID><precepts><li Class=\"RimWorld.Precept\"><loadID>Precept_8</loadID><target>Thing_ComponentParent</target></li></precepts></li></ideologies></ideoManager><pawn Class=\"Pawn\"><id>Thing_TrackedPawn</id><healthTracker Class=\"Pawn_HealthTracker\"><state>1</state></healthTracker></pawn></game></savegame>");
            var domains = Analyze(domainSave, "domains", null);
            var compObject = domains.Objects.FirstOrDefault(x => x.ClassName == "Verse.ThingComp");
            if (!domains.Objects.Any(x => x.Kind == "Map" && x.MigrationDomain == "MapContainer") ||
                !domains.Objects.Any(x => x.Kind == "Thing" && x.MigrationDomain == "ColonyMapContentCandidate") ||
                !domains.Objects.Any(x => x.Kind == "ResearchManager" && x.MigrationDomain == "ResearchMergeCandidate") ||
                !domains.Objects.Any(x => x.Kind == "Faction" && x.MigrationDomain == "WorldAuthorityCandidate") ||
                !domains.Objects.Any(x => x.CandidateLoadId == "Thing_Contained" && x.ObjectRelationship == "ContainerChildCandidate") ||
                compObject is null || compObject.ObjectRelationship != "ComponentOfParentCandidate" ||
                compObject.ParentObjectClassName != "Verse.Building" ||
                compObject.ParentObjectPath is null || !compObject.ParentObjectPath.EndsWith("thing[1]", StringComparison.Ordinal))
                throw new InvalidOperationException("Migration-domain and parent-object relationship test failed.");
            var billObject = domains.Objects.FirstOrDefault(x => x.Kind == "Bill");
            var zoneObject = domains.Objects.FirstOrDefault(x => x.Kind == "Zone");
            var areaObject = domains.Objects.FirstOrDefault(x => x.Kind == "Area");
            if (billObject?.SubsystemCandidate != "BillStack" || zoneObject?.SubsystemCandidate != "Zones" ||
                areaObject?.SubsystemCandidate != "Areas" ||
                !domains.Objects.Any(x => x.CandidateLoadId == "StorageGroup_5" && x.SubsystemCandidate == "StorageGroups") ||
                !domains.Objects.Any(x => x.Kind == "MapComponent" && x.SubsystemCandidate == "MapComponents") ||
                !domains.Objects.Any(x => x.ClassName == "Verse.GameComponentTest" && x.SubsystemCandidate == "WorldOrGameComponents") ||
                !domains.Objects.Any(x => x.ClassName == "Pawn_HealthTracker" && x.SubsystemCandidate == "PawnTrackersAndState") ||
                !domains.DependencyEdges.Any(x => x.SourceClassName == "RimWorld.Bill_Production" && x.SourceSubsystemCandidate == "BillStack") ||
                !domains.DependencyEdges.Any(x => x.SourceClassName == "RimWorld.MapComponentTest" && x.SourceSubsystemCandidate == "MapComponents") ||
                !domains.Objects.Any(x => x.ClassName == "RimWorld.Ideo" && x.SubsystemCandidate == "IdeologyAndPrecepts" && x.MigrationDomain == "SharedIdeologyDependency") ||
                !domains.DependencyEdges.Any(x => x.SourceClassName == "RimWorld.Precept" && x.SourceSubsystemCandidate == "IdeologyAndPrecepts" && x.DependencyGroup == "Ideology/precept state" && x.SourceMigrationDomain == "SharedIdeologyDependency"))
                throw new InvalidOperationException("Bill/zone/area/storage/component/Pawn subsystem candidate test failed.");
            if (!domains.DefReferenceCandidates.Any(x => x.DefName == "Thing_SteelWall" && x.FieldName == "def" &&
                    x.OwnerLoadId == "Thing_ComponentParent" && x.DefTypeHint == "Unspecified Def type") ||
                !domains.DefReferenceCandidates.Any(x => x.DefName == "Thing_SteelWall" && x.FieldName == "thingDef" &&
                    x.OwnerLoadId == "Thing_ComponentParent" && x.DefTypeHint == "ThingDef (field-name hint)") ||
                !domains.DefReferenceCandidates.Any(x => x.DefName == "MakeSteel" && x.FieldName == "recipe" &&
                    x.OwnerLoadId == "Bill_MakeSteel_2" && x.DefTypeHint.StartsWith("RecipeDef", StringComparison.Ordinal)) ||
                !domains.DefNameCounts.ContainsKey("Thing_SteelWall") ||
                !domains.DefNameCounts.ContainsKey("thing_steelwall") ||
                !domains.DefReferenceCandidates.Any(x => x.DefName == "thing_steelwall" && x.OwnerLoadId == "Thing_Contained"))
                throw new InvalidOperationException("DefName candidate indexing and owner linkage test failed.");
            if (!domains.DependencyEdges.Any(x => x.SourceClassName == "Verse.Building" &&
                    x.FieldName == "parentHolder" && x.TargetLoadId == "Thing_Contained" && x.TargetResolved &&
                    x.TargetObjectPath is not null && x.TargetObjectPath.Contains("innerList[1]", StringComparison.Ordinal) &&
                    x.FieldEvidence == "Reference-like field name; runtime unverified" && x.Severity == "High-potential-impact"))
                throw new InvalidOperationException("Parent/holder reference provenance and unique target link test failed.");

            var namespaceSave = Path.Combine(temp, "namespace-identity.rws");
            File.WriteAllText(namespaceSave, "<savegame><game><maps><li Class=\"Verse.Map\"><uniqueID>42</uniqueID></li></maps><things><li Class=\"Verse.Building\"><id>Thing_42</id><map>Map_42</map></li></things><worldObjects><li Class=\"WorldObject\"><id>42</id></li></worldObjects></game></savegame>");
            var namespaces = Analyze(namespaceSave, "namespaces", null);
            var namespaceEdge = namespaces.DependencyEdges.Single(x => x.TargetLoadId == "Map_42");
            if (namespaceEdge.SourceNamespace != "Thing" || namespaceEdge.TargetNamespace != "Map" ||
                namespaceEdge.TargetObjectPath is null || !namespaceEdge.TargetObjectPath.Contains("/maps[1]/li[1]", StringComparison.Ordinal) ||
                !namespaces.LoadIdDefinitions.Any(x => x.LoadId == "Thing_42" && x.LoadIdNamespace == "Thing") ||
                !namespaces.LoadIdDefinitions.Any(x => x.LoadId == "Map_42" && x.LoadIdNamespace == "Map") ||
                !namespaces.LoadIdDefinitions.Any(x => x.LoadId == "WorldObject_42" && x.LoadIdNamespace == "WorldObject"))
                throw new InvalidOperationException("LoadID namespace isolation and graph-node linking test failed.");

            var sortInput = Path.Combine(temp, "loadid-sort-input.jsonl");
            var sortOutput = Path.Combine(temp, "loadid-sort-output.jsonl");
            var sortRecords = new[]
            {
                new LoadIdDefinitionRecord("Thing_9", "Thing", "Verse.Building", "Thing", "/z", null, "ColonyMapContentCandidate", "Things", "test"),
                new LoadIdDefinitionRecord("Thing_2", "Thing", "Verse.Building", "Thing", "/c", null, "ColonyMapContentCandidate", "Things", "test"),
                new LoadIdDefinitionRecord("Thing_2", "Thing", "Verse.Building", "Thing", "/a", null, "ColonyMapContentCandidate", "Things", "test"),
                new LoadIdDefinitionRecord("Thing_1", "Thing", "Verse.Building", "Thing", "/b", null, "ColonyMapContentCandidate", "Things", "test"),
                new LoadIdDefinitionRecord("Thing_8", "Thing", "Verse.Building", "Thing", "/x", null, "ColonyMapContentCandidate", "Things", "test"),
                new LoadIdDefinitionRecord("Thing_3", "Thing", "Verse.Building", "Thing", "/d", null, "ColonyMapContentCandidate", "Things", "test"),
                new LoadIdDefinitionRecord("Thing_7", "Thing", "Verse.Building", "Thing", "/y", null, "ColonyMapContentCandidate", "Things", "test")
            };
            using (var sortWriter = new StreamWriter(sortInput, false, new UTF8Encoding(false)))
                foreach (var record in sortRecords)
                    sortWriter.WriteLine(JsonSerializer.Serialize(record));
            SortLoadIdDefinitions(sortInput, sortOutput, temp, chunkSize: 2, mergeFanIn: 2);
            var sortedDefinitions = ReadJsonLines<LoadIdDefinitionRecord>(sortOutput).ToList();
            var sortedKeys = sortedDefinitions.Select(x => (x.LoadId, x.Path)).ToList();
            var expectedSortedKeys = sortRecords.OrderBy(x => x.LoadId, StringComparer.Ordinal)
                .ThenBy(x => x.Path, StringComparer.Ordinal).Select(x => (x.LoadId, x.Path)).ToList();
            if (!sortedKeys.SequenceEqual(expectedSortedKeys))
                throw new InvalidOperationException("External LoadID definition sorting and multi-pass merge test failed.");

            var referenceSortInput = Path.Combine(temp, "reference-sort-input.jsonl");
            var referenceSortOutput = Path.Combine(temp, "reference-sort-output.jsonl");
            var referenceSortRecords = new[]
            {
                new LoadIdReferenceRecord("Thing_9", "Thing", "/z", false, null, null, null, "target", 0),
                new LoadIdReferenceRecord("Thing_1", "Thing", "/z", false, null, null, null, "target", 0),
                new LoadIdReferenceRecord("Thing_1", "Thing", "/a", false, null, null, null, "target", 0),
                new LoadIdReferenceRecord("Thing_2", "Thing", "/b", false, null, null, null, "target", 0),
                new LoadIdReferenceRecord("Thing_1", "Thing", "/a", false, null, null, null, "thing", 0),
                new LoadIdReferenceRecord("Thing_8", "Thing", "/x", false, null, null, null, "target", 0),
                new LoadIdReferenceRecord("Thing_3", "Thing", "/d", false, null, null, null, "target", 0)
            };
            using (var referenceSortWriter = new StreamWriter(referenceSortInput, false, new UTF8Encoding(false)))
                foreach (var record in referenceSortRecords)
                    referenceSortWriter.WriteLine(JsonSerializer.Serialize(record));
            SortLoadIdReferences(referenceSortInput, referenceSortOutput, temp, chunkSize: 2, mergeFanIn: 2);
            var sortedReferenceRecords = ReadJsonLines<LoadIdReferenceRecord>(referenceSortOutput).ToList();
            var sortedReferenceKeys = sortedReferenceRecords.Select(x => (x.LoadId, x.Path, x.FieldName)).ToList();
            var expectedReferenceKeys = referenceSortRecords.OrderBy(x => x.LoadId, StringComparer.Ordinal)
                .ThenBy(x => x.Path, StringComparer.Ordinal).ThenBy(x => x.FieldName, StringComparer.Ordinal)
                .Select(x => (x.LoadId, x.Path, x.FieldName)).ToList();
            if (!sortedReferenceKeys.SequenceEqual(expectedReferenceKeys))
                throw new InvalidOperationException("External LoadID reference sorting and multi-pass merge test failed.");
            var referenceGroups = ReadLoadIdReferenceGroups(referenceSortOutput).ToList();
            var repeatedReferenceGroup = referenceGroups.Single(x => x.LoadId == "Thing_1");
            if (repeatedReferenceGroup.Count != 3 || repeatedReferenceGroup.FirstCandidate.Path != "/a")
                throw new InvalidOperationException("Unresolved reference grouping must retain only a first candidate and occurrence count per LoadID.");

            var repeatedUnresolvedSave = Path.Combine(temp, "repeated-unresolved.rws");
            File.WriteAllText(repeatedUnresolvedSave,
                "<savegame><game><thing Class='Verse.Building'><id>Thing_Repeat</id><target>Thing_Missing</target><target>Thing_Missing</target></thing></game></savegame>");
            var repeatedUnresolved = Analyze(repeatedUnresolvedSave, "repeated-unresolved", null);
            if (repeatedUnresolved.UnresolvedReferenceCandidateCount != 2 ||
                repeatedUnresolved.UnresolvedReferenceRecordCount != 1 ||
                repeatedUnresolved.UnresolvedReferenceCandidates.Count != 1 ||
                repeatedUnresolved.UnresolvedReferenceCandidates[0].LoadId != "Thing_Missing")
                throw new InvalidOperationException("External unresolved-reference grouping must preserve occurrence counts while emitting one record per missing LoadID.");

            var largeSave = Path.Combine(temp, "large-index.rws");
            using (var largeWriter = new StreamWriter(largeSave, false, new UTF8Encoding(false)))
            {
                largeWriter.Write("<savegame><game><maps><li><things>");
                for (var i = 0; i < 5001; i++)
                {
                    var id = "Thing_Test" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    largeWriter.Write("<li Class=\"Verse.Building\"><id>");
                    largeWriter.Write(id);
                    largeWriter.Write("</id><def>Thing_SteelWall</def><target>");
                    largeWriter.Write(id);
                    largeWriter.Write("</target><owner>");
                    largeWriter.Write(id);
                    largeWriter.Write("</owner><target>Thing_Missing");
                    largeWriter.Write(id);
                    largeWriter.Write("</target></li>");
                }
                largeWriter.Write("</things></li></maps></game></savegame>");
            }
            var large = Analyze(largeSave, "large", null);
            if (large.ResourceProfile is not { } largeProfile ||
                largeProfile.ElapsedMilliseconds < 0 ||
                largeProfile.ProcessPeakWorkingSetBytes <= 0 ||
                largeProfile.PeakSampledWorkingSetBytes <= 0 ||
                largeProfile.PeakSampledManagedHeapBytes <= 0 ||
                largeProfile.PeakTemporaryDiskBytes <= 0 ||
                largeProfile.PeakTemporaryFileCount <= 0 ||
                largeProfile.MemorySampleCount <= 0 ||
                !largeProfile.StageSamples.Any(x => x.Stage == "xml-scan-complete") ||
                !largeProfile.StageSamples.Any(x => x.Stage == "analysis-complete-before-cleanup"))
                throw new InvalidOperationException("Large-save resource profiling did not capture elapsed time, memory and temporary-disk samples.");
            if (large.MapRoots.Count != 0 || large.LoadIdDefinitionOffsetByObjectPath.Count != 0)
                throw new InvalidOperationException("Transient object/reference lookup indexes were not released after analysis.");
            if (large.ObjectRecordCount != 5001 || large.Objects.Count != MaxReportSamples ||
                large.LoadIdDefinitionCount != 5001 || large.LoadIdDefinitions.Count != MaxReportSamples)
                throw new InvalidOperationException("Disk-backed object/LoadID indexing did not preserve all records while bounding report samples.");
            if (large.DefReferenceCandidateCount != 5001 || large.DefReferenceCandidates.Count != MaxReportSamples)
                throw new InvalidOperationException("Disk-backed Def-reference indexing did not preserve all records while bounding report samples.");
            if (large.ReferenceCandidateRecordCount != 15003 || large.ReferenceCandidates.Count != MaxReportSamples ||
                large.DependencyEdgeRecordCount != 15003 || large.DependencyEdges.Count != MaxReportSamples ||
                large.UnresolvedReferenceCandidateCount != 5001 || large.UnresolvedReferenceRecordCount != 5001 ||
                large.UnresolvedReferenceCandidates.Count != MaxReportSamples)
                throw new InvalidOperationException("Disk-backed reference/edge indexing did not preserve all records while bounding report samples.");
            if (File.Exists(large.ReferenceCandidateSpoolPath!) || File.Exists(large.ResolvedReferenceCandidateSpoolPath!) ||
                File.Exists(large.SortedReferenceCandidateSpoolPath!) || File.Exists(large.DependencyEdgeSpoolPath!) || File.Exists(large.ObjectSpoolPath!) ||
                File.Exists(large.StructuralContainmentSpoolPath!) || File.Exists(large.LoadIdDefinitionSpoolPath!) ||
                (large.SortedLoadIdDefinitionSpoolPath is not null && File.Exists(large.SortedLoadIdDefinitionSpoolPath)) ||
                File.Exists(large.DefReferenceCandidateSpoolPath!) || File.Exists(large.ResolvedDefReferenceCandidateSpoolPath!) ||
                File.Exists(large.OpaqueNodeSpoolPath!) || File.Exists(large.UnresolvedReferenceSpoolPath!))
                throw new InvalidOperationException("Temporary JSONL index spool files were not cleaned up after analysis.");

            if (large.UniqueLoadIdDefinitions.Count != 5001)
                throw new InvalidOperationException("Synthetic large fixture did not retain its complete identity index before release.");
            large.ReleaseLoadIdIdentityIndexes();
            if (large.UniqueLoadIdDefinitions.Count != 0 || large.DuplicateLoadIdDefinitions.Count != 0)
                throw new InvalidOperationException("LoadID identity indexes were not released on request.");

            var largeIndexDirectory = Path.Combine(temp, "large-index-output");
            var largeIndexed = Analyze(largeSave, "large-indexed", largeIndexDirectory);
            if (!largeIndexed.IndexArchiveVerified || string.IsNullOrWhiteSpace(largeIndexed.IndexArchiveSha256) ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("objects") != 5001 ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("loadIdDefinitions") != 5001 ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("loadIdDefinitionsSorted") != 5001 ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("defReferenceCandidates") != 5001 ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("loadIdReferenceCandidates") != 15003 ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("dependencyEdges") != 15003 ||
                largeIndexed.IndexRecordCounts.GetValueOrDefault("unresolvedReferenceCandidates") != 5001)
                throw new InvalidOperationException("Full JSONL index archive record-count test failed.");
            TrimForReport(largeIndexed);
            if (largeIndexed.Objects.Count != MaxReportSamples || largeIndexed.ReferenceCandidates.Count != MaxReportSamples ||
                largeIndexed.DependencyEdges.Count != MaxReportSamples || largeIndexed.LoadIdDefinitions.Count != MaxReportSamples ||
                largeIndexed.DefReferenceCandidates.Count != MaxReportSamples ||
                largeIndexed.UnresolvedReferenceCandidates.Count != MaxReportSamples ||
                largeIndexed.ObjectRecordCount != 5001 || largeIndexed.LoadIdDefinitionCount != 5001 ||
                largeIndexed.DefReferenceCandidateCount != 5001 || largeIndexed.ReferenceCandidateRecordCount != 15003 ||
                largeIndexed.DependencyEdgeRecordCount != 15003 || largeIndexed.UnresolvedReferenceRecordCount != 5001)
                throw new InvalidOperationException("Bounded report samples did not retain full record counts after archive generation.");
            using (var indexStream = new FileStream(Path.Combine(largeIndexDirectory, largeIndexed.IndexArchiveFileName!), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var indexArchive = new ZipArchive(indexStream, ZipArchiveMode.Read))
            {
                static int CountLines(ZipArchive archive, string name)
                {
                    var entry = archive.GetEntry(name) ?? throw new InvalidOperationException("Missing index entry: " + name);
                    using var stream = entry.Open();
                    using var reader = new StreamReader(stream);
                    var count = 0;
                    while (reader.ReadLine() is not null) count++;
                    return count;
                }
                if (CountLines(indexArchive, "objects.jsonl") != 5001 ||
                    CountLines(indexArchive, "loadid-definitions.jsonl") != 5001 ||
                    CountLines(indexArchive, "loadid-definitions-sorted.jsonl") != 5001 ||
                    CountLines(indexArchive, "def-reference-candidates.jsonl") != 5001 ||
                    CountLines(indexArchive, "loadid-reference-candidates.jsonl") != 15003 ||
                    CountLines(indexArchive, "dependency-edges.jsonl") != 15003 ||
                    CountLines(indexArchive, "unresolved-reference-candidates.jsonl") != 5001)
                    throw new InvalidOperationException("Full JSONL index archive completeness test failed.");
                using (var sortedEntry = indexArchive.GetEntry("loadid-definitions-sorted.jsonl")!.Open())
                using (var sortedReader = new StreamReader(sortedEntry))
                {
                    LoadIdDefinitionRecord? previous = null;
                    string? line;
                    while ((line = sortedReader.ReadLine()) is not null)
                    {
                        var current = JsonSerializer.Deserialize<LoadIdDefinitionRecord>(line)
                            ?? throw new InvalidOperationException("Sorted LoadID definition entry contains a null record.");
                        if (previous is not null)
                        {
                            var compare = StringComparer.Ordinal.Compare(previous.LoadId, current.LoadId);
                            if (compare > 0 || (compare == 0 && StringComparer.Ordinal.Compare(previous.Path, current.Path) > 0))
                                throw new InvalidOperationException("Sorted LoadID definition archive entry is not ordered.");
                        }
                        previous = current;
                    }
                }
            }

            // Exercise opaque metadata spooling beyond the report sample cap and verify that the
            // sidecar XML archive and the index JSONL both preserve every opaque node.
            var opaqueStressSave = Path.Combine(temp, "opaque-stress.rws");
            using (var opaqueWriter = new StreamWriter(opaqueStressSave, false, new UTF8Encoding(false)))
            {
                opaqueWriter.Write("<savegame><game><things>");
                for (var i = 0; i < 501; i++)
                {
                    opaqueWriter.Write("<li Class=\"TestMod.CustomThing, TestMod\"><id>Thing_Custom");
                    opaqueWriter.Write(i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    opaqueWriter.Write("</id></li>");
                }
                opaqueWriter.Write("</things></game></savegame>");
            }

            var opaqueStressDirectory = Path.Combine(temp, "opaque-stress-output");
            var opaqueStress = Analyze(opaqueStressSave, "opaque-stress", opaqueStressDirectory);
            if (opaqueStress.OpaqueNodeCount != 501 || opaqueStress.OpaqueNodes.Count != MaxReportSamples ||
                !opaqueStress.IndexArchiveVerified ||
                opaqueStress.IndexRecordCounts.GetValueOrDefault("opaqueNodes") != 501 ||
                File.Exists(opaqueStress.OpaqueNodeSpoolPath!))
                throw new InvalidOperationException("Opaque metadata disk spooling, bounded samples or cleanup test failed.");

            var opaqueSidecarPath = Path.Combine(opaqueStressDirectory, opaqueStress.OpaqueArchiveFileName
                ?? throw new InvalidOperationException("Opaque stress sidecar filename missing."));
            using (var opaqueSidecarStream = new FileStream(opaqueSidecarPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var opaqueSidecar = new ZipArchive(opaqueSidecarStream, ZipArchiveMode.Read))
            {
                if (opaqueSidecar.Entries.Count != 501)
                    throw new InvalidOperationException("Opaque XML sidecar did not preserve every stress fixture node.");
            }

            using (var opaqueIndexStream = new FileStream(
                Path.Combine(opaqueStressDirectory, opaqueStress.IndexArchiveFileName
                    ?? throw new InvalidOperationException("Opaque stress index filename missing.")),
                FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var opaqueIndex = new ZipArchive(opaqueIndexStream, ZipArchiveMode.Read))
            {
                var metadataEntry = opaqueIndex.GetEntry("opaque-node-metadata.jsonl")
                    ?? throw new InvalidOperationException("Opaque metadata JSONL index entry missing.");
                using var metadataStream = metadataEntry.Open();
                using var metadataReader = new StreamReader(metadataStream);
                var metadataCount = 0;
                while (metadataReader.ReadLine() is not null) metadataCount++;
                if (metadataCount != 501)
                    throw new InvalidOperationException("Opaque metadata JSONL archive did not preserve every stress fixture record.");
            }

            if (!inventory.AmbiguousClassCounts.ContainsKey("Pawn"))
                throw new InvalidOperationException("Unqualified Class ambiguity detection test failed.");
            if (inventory.DuplicateLoadIds.Count != 1 || inventory.DuplicateLoadIds[0].LoadId != "Faction_1")
                throw new InvalidOperationException("Duplicate LoadID detection test failed.");
            var thingMapPayloads = inventory.CompressedPayloads
                .Where(x => x.ElementName.Equals("compressedThingMapDeflate", StringComparison.OrdinalIgnoreCase) ||
                            x.ElementName.Equals("compressedThingMap", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (thingMapPayloads.Count != 3 ||
                thingMapPayloads.Any(x => x.DecodedCellCount != 6 || x.NonZeroCellCount != 4 || x.LengthMatchesMapSize != true))
                throw new InvalidOperationException("Compressed/raw ushort map payload decode test failed.");
            if (inventory.CompressedPayloads.Any(x => x.Status != "decoded"))
                throw new InvalidOperationException("A supported map payload encoding failed to decode.");
            if (!inventory.CompressedPayloads.Any(x => x.ElementName == "topGridDeflate" && x.ExpectedCellCount == 6 &&
                x.Format.Contains("2 bytes per cell size candidate", StringComparison.Ordinal)))
                throw new InvalidOperationException("Map dimensions or nested grid shape detection failed.");
            if (inventory.OpaqueNodes.Count != 1 || string.IsNullOrWhiteSpace(inventory.OpaqueArchiveFileName))
                throw new InvalidOperationException("Unknown Mod XML archive metadata test failed.");
            var archivePath = Path.Combine(opaquePath, inventory.OpaqueArchiveFileName);
            if (!File.Exists(archivePath))
                throw new InvalidOperationException("Unknown Mod XML archive file test failed.");
            if (string.IsNullOrWhiteSpace(inventory.IndexArchiveFileName) || inventory.IndexManifest is null ||
                inventory.IndexManifest.FormatVersion != "1.1" ||
                inventory.IndexManifest.Entries.Count < 10 ||
                string.IsNullOrWhiteSpace(inventory.IndexManifestSha256) ||
                string.IsNullOrWhiteSpace(inventory.IndexArchiveSha256) ||
                !inventory.IndexArchiveVerified ||
                !File.Exists(Path.Combine(opaquePath, inventory.IndexArchiveFileName)) ||
                inventory.IndexRecordCounts.GetValueOrDefault("objects") != inventory.ObjectRecordCount ||
                inventory.IndexRecordCounts.GetValueOrDefault("dependencyEdges") != inventory.DependencyEdgeRecordCount)
                throw new InvalidOperationException("Complete JSONL index archive metadata and on-disk integrity verification test failed.");
            using (var indexStream = new FileStream(Path.Combine(opaquePath, inventory.IndexArchiveFileName), FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var indexArchive = new ZipArchive(indexStream, ZipArchiveMode.Read))
            {
                var objectsEntry = indexArchive.GetEntry("objects.jsonl")
                    ?? throw new InvalidOperationException("Object JSONL index entry missing.");
                using var objectStream = objectsEntry.Open();
                using var objectReader = new StreamReader(objectStream);
                var objectJson = objectReader.ReadToEnd();
                if (!objectJson.Contains("Thing_SteelWall42", StringComparison.Ordinal))
                    throw new InvalidOperationException("Full object JSONL index content test failed.");
                var objectManifest = inventory.IndexManifest.Entries.Single(x => x.EntryName == "objects.jsonl");
                if (objectManifest.RecordCount != inventory.ObjectRecordCount ||
                    objectManifest.Sha256 != Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(objectJson))))
                    throw new InvalidOperationException("Index manifest record count or SHA-256 validation failed.");
                if (inventory.IndexManifest.OpaqueArchiveFileName != inventory.OpaqueArchiveFileName ||
                    inventory.IndexManifest.OpaqueArchiveSha256 != Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(archivePath))))
                    throw new InvalidOperationException("Opaque archive SHA-256 manifest validation failed.");
            }
            using (var archiveStream = new FileStream(archivePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read))
            {
                var entry = archive.GetEntry(inventory.OpaqueNodes[0].FileName)
                    ?? throw new InvalidOperationException("Unknown Mod XML archive entry missing.");
                using var entryStream = entry.Open();
                using var entryReader = new StreamReader(entryStream);
                if (!entryReader.ReadToEnd().Contains("opaque-value", StringComparison.Ordinal))
                    throw new InvalidOperationException("Unknown Mod XML archive entry content test failed.");
            }

            Console.WriteLine("CSM Scribe inventory self-test: PASS");
            Console.WriteLine("- Thing/Map/Faction LoadID candidate indexing: PASS");
            Console.WriteLine("- Unique, ambiguous and unresolved reference candidates: PASS");
            Console.WriteLine("- LoadID namespace identity and target-node linking: PASS");
            Console.WriteLine("- Deterministic owner-associated dependency graph edges: PASS");
            Console.WriteLine("- Parent-object and component/container relationship candidates: PASS");
            Console.WriteLine("- BillStack, zone/area, storage, map/game component and Pawn tracker subsystem candidates: PASS");
            Console.WriteLine("- DefName/RecipeDef field-hint indexing and owner linkage: PASS");
            Console.WriteLine("- Unqualified Class ambiguity handling: PASS");
            Console.WriteLine("- Duplicate LoadID detection: PASS");
            Console.WriteLine("- Base64 + zlib/raw Deflate + raw Base64 ushort-grid decoding: PASS");
            Console.WriteLine("- Unknown Mod Class subtree archive: PASS");
            Console.WriteLine("- Bounded XML text capture and identity-only parent value retention: PASS");
            Console.WriteLine("- Complete JSONL index archive generation: PASS");
            Console.WriteLine("- Full index archive completeness with bounded report samples: PASS");
            Console.WriteLine("- JSONL entry SHA-256 manifest and opaque archive integrity: PASS");
            Console.WriteLine("- Input immutability: PASS");
        }
        finally
        {
            try { Directory.Delete(temp, recursive: true); } catch { }
        }
    }

    private sealed class NodeFrame
    {
        public NodeFrame(string name, string path, string? className, NodeFrame? parent)
        {
            Name = name;
            Path = path;
            ClassName = className;
            EnclosingClassPath = parent?.OwnerPath;
            EnclosingClassName = parent?.OwnerClassName;
            MapWidth = parent?.MapWidth;
            MapVerticalSize = parent?.MapVerticalSize;
            MapHeight = parent?.MapHeight;
            if (!string.IsNullOrWhiteSpace(className))
            {
                OwnerClassName = className;
                OwnerPath = path;
                OwnerKind = Classify(className, path);
            }
            else
            {
                OwnerClassName = parent?.OwnerClassName;
                OwnerPath = parent?.OwnerPath;
                OwnerKind = parent?.OwnerKind;
            }
        }

        public string Name { get; }
        public string Path { get; }
        public string? ClassName { get; }
        public string? EnclosingClassPath { get; }
        public string? EnclosingClassName { get; }
        public string? OwnerClassName { get; }
        public string? OwnerKind { get; }
        public string? OwnerPath { get; }
        public StringBuilder DirectText { get; } = new();
        public bool DirectTextTruncated { get; private set; }
        public Dictionary<string, string> DirectValues { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void AppendText(string value)
        {
            var limit = IsPayloadFieldName(Name) ? MaxCapturedPayloadTextCharacters : MaxCapturedScalarTextCharacters;
            var remaining = limit - DirectText.Length;
            if (remaining > 0)
                DirectText.Append(value, 0, Math.Min(remaining, value.Length));
            if (value.Length > Math.Max(0, remaining))
                DirectTextTruncated = true;
        }
        public Dictionary<string, int> ChildCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
        public int? MapWidth { get; set; }
        public int? MapVerticalSize { get; set; }
        public int? MapHeight { get; set; }

        public string NextChildPath(string childName)
        {
            ChildCounts.TryGetValue(childName, out var count);
            count++;
            ChildCounts[childName] = count;
            return Path + "/" + childName + "[" + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
        }
    }
}
