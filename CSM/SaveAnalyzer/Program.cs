using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Reflection;
using System.Reflection.Metadata;
using System.Collections.Immutable;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace CSM.SaveAnalyzer;

internal static class Program
{
    private static readonly string[] Sections =
    [
        "meta", "game", "world", "maps", "map", "mapInfo", "mapParent",
        "uniqueIDsManager", "researchManager", "tickManager", "factionManager",
        "worldPawns", "worldObjects", "questManager", "history", "storyWatcher",
        "ideoManager", "terrainGrid", "roofGrid", "zoneManager", "areaManager",
        "designationManager", "storageGroupManager", "planManager", "billStack"
    ];

    private static readonly HashSet<string> ScalarNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "gameVersion", "versionString", "currentProj", "ticksGame", "ticksAbs",
        "gameStartAbsTick", "progress", "techprints", "anomalyKnowledge",
        "thingIDNumber", "uniqueID", "mapID", "loadID", "def", "defName",
        "packageId", "packageID", "name", "tile", "size"
    };

    private static readonly HashSet<string> IdNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "id", "loadID", "thingIDNumber", "uniqueID", "mapID", "worldObjectID",
        "billID", "lordID", "zoneID", "areaID", "questID"
    };

    private static readonly Regex ReferencePattern = new(
        @"\b(?<prefix>Thing|Map|WorldObject|Faction|Hediff|Gene|Bill|Zone|Area|Lord|Quest|Pawn|Battle|Tale)_[A-Za-z0-9_:-]+\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly List<MigrationDomainPolicy> ModeBMigrationPolicy =
    [
        new("MapContainer", "B", "Preserve B's destination Map and natural environment.",
            "Do not replace the B Map container in Mode B."),
        new("ColonyMapContentCandidate", "A candidate", "Transfer selected colony/artificial content from A.",
            "Path classification is not enough: verify Thing/Def properties, natural-vs-player-created state, ownership, placement and dependencies."),
        new("WorldAuthorityCandidate", "B", "Preserve B's world, factions, diplomacy, quests, history and world objects.",
            "Do not import A world-level authority into B."),
        new("ResearchMergeCandidate", "A + B", "Merge completed research and preserve unfinished progress from both saves.",
            "Verify exact runtime research fields and merge semantics before writing."),
        new("SharedIdeologyDependency", "B pending adapter", "Preserve B ideology/precepts unless an explicit colony dependency adapter is required.",
            "Do not replace B ideology wholesale."),
        new("WorldPawnCandidate", "A Pawn candidate + registry adapter", "Transfer colony Pawns while reconciling WorldPawns registration and references.",
            "Requires runtime Pawn ownership and registry validation."),
        new("SharedOrGlobalDependencyCandidate", "Source object/raw payload candidate", "Preserve source data where possible; classify and report unknown Mod components/references.",
            "Block output if loss may corrupt the save; do not assume source or target authority without an adapter."),
        new("UnclassifiedRequiresAudit", "None", "Do not write output until classified.",
            "Unknown ownership or semantics block migration.")
    ];

    private static readonly string[] AssemblyAuditTypeTokens =
    [
        "LoadedObjectDirectory", "CrossRefHandler", "Scribe", "DefDatabase", "LookMode", "LoadSaveMode", "ThingOwner",
        "UniqueIDsManager", "WorldPawns", "ResearchManager", "BillStack", "ZoneManager",
        "AreaManager", "StorageGroup", "FactionManager", "WorldObject", "MapComponent",
        "GameComponent", "Ideo", "Precept", "GameCondition", "Hediff", "Gene", "Ability",
        "Quest", "Lord", "Caravan", "Pawn", "Map", "World", "Thing", "MetadataSignatureProvider"
    ];

    public static int Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "--help" or "-h")
        {
            PrintHelp();
            return 0;
        }

        if (args[0].Equals("--self-test", StringComparison.OrdinalIgnoreCase))
            return RunSelfTest();

        if (args[0].Equals("inventory-xml", StringComparison.OrdinalIgnoreCase))
            return RunFullXmlInventory(args.Skip(1).ToArray());

        if (args[0].Equals("query-xml", StringComparison.OrdinalIgnoreCase))
            return RunFullXmlQuery(args.Skip(1).ToArray());

        if (args[0].Equals("field-stats-xml", StringComparison.OrdinalIgnoreCase))
            return RunFullXmlFieldStatistics(args.Skip(1).ToArray());

        if (args[0].Equals("correlate-xml", StringComparison.OrdinalIgnoreCase))
            return RunFullXmlFieldCorrelation(args.Skip(1).ToArray());

        if (args[0].Equals("analyze-source", StringComparison.OrdinalIgnoreCase))
            return RunSingleSource(args.Skip(1).ToArray());

        if (args[0].Equals("inspect-assembly", StringComparison.OrdinalIgnoreCase))
            return RunAssemblyInspection(args.Skip(1).ToArray());

        if (args[0].Equals("inspect-assembly-set", StringComparison.OrdinalIgnoreCase))
            return RunAssemblySetInspection(args.Skip(1).ToArray());

        if (args[0].Equals("inspect-scribe", StringComparison.OrdinalIgnoreCase))
            return RunScribeInspection(args.Skip(1).ToArray());

        if (args[0].Equals("inspect-defs", StringComparison.OrdinalIgnoreCase))
            return RunDefCatalogInspection(args.Skip(1).ToArray());

        if (!args[0].Equals("analyze", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Unknown command: " + args[0]);
            PrintHelp();
            return 2;
        }

        try
        {
            var options = Parse(args.Skip(1).ToArray());
            if (string.IsNullOrWhiteSpace(options.Source) || string.IsNullOrWhiteSpace(options.Target))
                throw new ArgumentException("Both --source and --target are required.");

            Console.WriteLine("CSM Save Analyzer — READ ONLY");
            Console.WriteLine("The input save files will not be modified.");
            var prefix = options.Output ?? Path.Combine(Environment.CurrentDirectory,
                "CSM-Analysis-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            var fullPrefix = Path.GetFullPath(prefix);
            var directory = Path.GetDirectoryName(fullPrefix);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            var opaqueDirectory = fullPrefix + ".opaque";
            var report = Compare(options, opaqueDirectory);

            var jsonPath = fullPrefix + ".json";
            var markdownPath = fullPrefix + ".md";
            File.WriteAllText(jsonPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            File.WriteAllText(markdownPath, ToMarkdown(report), new UTF8Encoding(false));

            Console.WriteLine("Analysis complete.");
            Console.WriteLine("JSON: " + jsonPath);
            Console.WriteLine("Markdown: " + markdownPath);
            if (Directory.Exists(opaqueDirectory))
            {
                Console.WriteLine("Opaque Mod XML archive: " + Path.Combine(opaqueDirectory,
                    report.Source.ScribeInventory?.OpaqueArchiveFileName ?? (Path.GetFileName(opaqueDirectory) + "-opaque-nodes.zip")));
                if (report.Source.ScribeInventory?.IndexArchiveFileName is { } sourceIndex)
                    Console.WriteLine("Source A complete index archive: " + Path.Combine(opaqueDirectory, sourceIndex));
                if (report.Target.ScribeInventory?.IndexArchiveFileName is { } targetIndex)
                    Console.WriteLine("Target B complete index archive: " + Path.Combine(opaqueDirectory, targetIndex));
            }
            Console.WriteLine("No migration or save modification was performed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Analysis failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunFullXmlQuery(string[] args)
    {
        try
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < args.Length; i++)
            {
                var key = args[i];
                if (key is not ("--inventory" or "--class" or "--path" or "--out"))
                    throw new ArgumentException("Unknown query-xml option: " + key);
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException("Missing value for " + key);
                if (!values.TryAdd(key, args[++i]))
                    throw new ArgumentException("Duplicate option: " + key);
            }

            if (!values.TryGetValue("--inventory", out var inventory) ||
                !values.TryGetValue("--out", out var output))
                throw new ArgumentException("query-xml requires --inventory and --out.");
            values.TryGetValue("--class", out var classFilter);
            values.TryGetValue("--path", out var pathFilter);
            var result = FullXmlQuery.Run(inventory, output, classFilter, pathFilter);
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("Query results: " + Path.GetFullPath(output));
            Console.WriteLine("No source save or inventory archive was modified.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Full XML query failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunFullXmlFieldStatistics(string[] args)
    {
        try
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < args.Length; i++)
            {
                var key = args[i];
                if (key is not ("--inventory" or "--class" or "--path" or "--out"))
                    throw new ArgumentException("Unknown field-stats-xml option: " + key);
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException("Missing value for " + key);
                if (!values.TryAdd(key, args[++i]))
                    throw new ArgumentException("Duplicate option: " + key);
            }
            if (!values.TryGetValue("--inventory", out var inventory) ||
                !values.TryGetValue("--out", out var output))
                throw new ArgumentException("field-stats-xml requires --inventory and --out.");
            values.TryGetValue("--class", out var classFilter);
            values.TryGetValue("--path", out var pathFilter);
            var result = FullXmlFieldStatistics.Run(inventory, output, classFilter, pathFilter);
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("Field path statistics: " + Path.GetFullPath(output));
            Console.WriteLine("No source save or inventory archive was modified.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Field path statistics query failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunFullXmlFieldCorrelation(string[] args)
    {
        try
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < args.Length; i++)
            {
                var key = args[i];
                if (key is not ("--inventory" or "--catalog" or "--out"))
                    throw new ArgumentException("Unknown correlate-xml option: " + key);
                if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    throw new ArgumentException("Missing value for " + key);
                if (!values.TryAdd(key, args[++i]))
                    throw new ArgumentException("Duplicate option: " + key);
            }
            if (!values.TryGetValue("--inventory", out var inventory) ||
                !values.TryGetValue("--catalog", out var catalog) ||
                !values.TryGetValue("--out", out var output))
                throw new ArgumentException("correlate-xml requires --inventory, --catalog and --out.");
            var result = FullXmlFieldCorrelation.Run(inventory, catalog, output);
            Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("XML-to-CLR field correlation candidates: " + Path.GetFullPath(output));
            Console.WriteLine("Metadata correlation only; Scribe/runtime semantics are not certified.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("XML field correlation failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunFullXmlInventory(string[] args)
    {
        try
        {
            var options = Parse(args);
            if (string.IsNullOrWhiteSpace(options.Source) || string.IsNullOrWhiteSpace(options.Output))
                throw new ArgumentException("inventory-xml requires --source and --out (new ZIP file).");
            var output = Path.GetFullPath(options.Output);
            var directory = Path.GetDirectoryName(output);
            if (directory is not null) Directory.CreateDirectory(directory);
            var manifest = FullXmlInventory.Create(options.Source, output);
            Console.WriteLine(JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine("Verified XML inventory: " + output);
            Console.WriteLine("Runtime semantics not verified; no save modification performed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Full XML inventory failed: " + ex.Message);
            return 2;
        }
    }

    private static Options Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            var key = args[i];
            if (!key.StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException("Unexpected argument: " + key);
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException("Missing value for " + key);
            values[key] = args[++i];
        }
        string? Get(string key) => values.TryGetValue(key, out var value) ? value : null;
        return new Options(Get("--source"), Get("--target"), Get("--source-mods-config"), Get("--target-mods-config"), Get("--out"));
    }

    private static Report Compare(Options options, string opaqueDirectory)
    {
        var source = ScanSave(options.Source!);
        var target = ScanSave(options.Target!);
        source.ScribeInventory = ScribeInventoryAnalyzer.Analyze(options.Source!, "A", opaqueDirectory);
        ScribeInventoryAnalyzer.TrimTransientRecordsForComparison(source.ScribeInventory);
        source.ScribeInventory.ReleaseLoadIdIdentityIndexes();
        target.ScribeInventory = ScribeInventoryAnalyzer.Analyze(options.Target!, "B", opaqueDirectory);
        target.ScribeInventory.ReleaseLoadIdIdentityIndexes();
        var sourceMods = options.SourceMods is null ? null : ScanMods(options.SourceMods);
        var targetMods = options.TargetMods is null ? null : ScanMods(options.TargetMods);

        var sectionRows = Sections.Select(section =>
        {
            var a = source.SectionCounts.TryGetValue(section, out var ac) ? ac : 0;
            var b = target.SectionCounts.TryGetValue(section, out var bc) ? bc : 0;
            return new SectionRow(section, a, b);
        }).ToList();

        ModDiff? modDiff = null;
        if (sourceMods is not null && targetMods is not null)
        {
            var a = new HashSet<string>(sourceMods.ActiveMods, StringComparer.OrdinalIgnoreCase);
            var b = new HashSet<string>(targetMods.ActiveMods, StringComparer.OrdinalIgnoreCase);
            var sourceExpansions = new HashSet<string>(sourceMods.KnownExpansions, StringComparer.OrdinalIgnoreCase);
            var targetExpansions = new HashSet<string>(targetMods.KnownExpansions, StringComparer.OrdinalIgnoreCase);
            modDiff = new ModDiff(
                a.Except(b, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                b.Except(a, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                sourceMods.ActiveMods.SequenceEqual(targetMods.ActiveMods, StringComparer.OrdinalIgnoreCase),
                sourceExpansions.Except(targetExpansions, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                targetExpansions.Except(sourceExpansions, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
                sourceMods.KnownExpansions.SequenceEqual(targetMods.KnownExpansions, StringComparer.OrdinalIgnoreCase),
                FindDuplicates(sourceMods.ActiveMods), FindDuplicates(targetMods.ActiveMods));
        }

        var sourceSaveIds = new HashSet<string>(source.SaveModIds, StringComparer.OrdinalIgnoreCase);
        var targetSaveIds = new HashSet<string>(target.SaveModIds, StringComparer.OrdinalIgnoreCase);
        var embeddedModDiff = new EmbeddedModDiff(
            sourceSaveIds.Except(targetSaveIds, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            targetSaveIds.Except(sourceSaveIds, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            source.SaveModIds.SequenceEqual(target.SaveModIds, StringComparer.OrdinalIgnoreCase),
            FindDuplicates(source.SaveModIds), FindDuplicates(target.SaveModIds));
        var sourceSaveModComparison = sourceMods is null ? null : CompareSaveMods(source, sourceMods);
        var targetSaveModComparison = targetMods is null ? null : CompareSaveMods(target, targetMods);

        var loadIdDiff = CompareLoadIds(source.ScribeInventory, target.ScribeInventory);
        source.ScribeInventory.ReleaseLoadIdIdentityIndexes();
        target.ScribeInventory.ReleaseLoadIdIdentityIndexes();
        var sourceDefNames = source.ScribeInventory.DefNameCounts.Keys.ToHashSet(StringComparer.Ordinal);
        var targetDefNames = target.ScribeInventory.DefNameCounts.Keys.ToHashSet(StringComparer.Ordinal);
        var defUsageDiff = new DefUsageDiff(
            sourceDefNames.Except(targetDefNames, StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            targetDefNames.Except(sourceDefNames, StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            sourceDefNames.Intersect(targetDefNames, StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList());

        var warnings = new List<string>
        {
            "Read-only structural scan only. This tool does not edit, merge, repair, or write either input save.",
            "XML structure does not prove that a save can be loaded or safely migrated.",
            "Supported compressed map payloads are decoded for structural inspection; grid semantics and shortHash-to-Def resolution are not runtime-verified.",
            "ID uniqueness, Scribe cross-reference resolution, Def availability and runtime component restoration are not certified."
        };
        if (sourceMods is null || targetMods is null)
            warnings.Add("One or both ModsConfig.xml files were not supplied; Mod/Def compatibility analysis is incomplete.");
        if (sourceSaveModComparison is not null && (!sourceSaveModComparison.LoadOrderEqual || sourceSaveModComparison.DuplicateInSave.Count > 0 || sourceSaveModComparison.DuplicateInConfig.Count > 0))
            warnings.Add("Source A embedded meta/modIds and ModsConfig.xml differ or contain duplicate PackageIds.");
        if (targetSaveModComparison is not null && (!targetSaveModComparison.LoadOrderEqual || targetSaveModComparison.DuplicateInSave.Count > 0 || targetSaveModComparison.DuplicateInConfig.Count > 0))
            warnings.Add("Target B embedded meta/modIds and ModsConfig.xml differ or contain duplicate PackageIds.");
        if (loadIdDiff.SharedIdCollisions.Count > 0 || loadIdDiff.SourceDuplicateIds.Count > 0 || loadIdDiff.TargetDuplicateIds.Count > 0)
            warnings.Add("Cross-save LoadID collisions and within-save duplicate IDs are static identity candidates only. No object replacement or conflict resolution was performed.");
        if (defUsageDiff.SourceOnly.Count > 0 || defUsageDiff.TargetOnly.Count > 0)
            warnings.Add("A/B Def-name usage differences are based only on serialized scalar candidates. They do not indicate whether a Def is loaded or missing from either runtime.");
        if (source.Payloads.Count + target.Payloads.Count > 0)
            warnings.Add("Large or compressed-looking text nodes were found; their internal object data remains opaque in this pass.");
        if (source.VersionCandidates.Count == 0 || target.VersionCandidates.Count == 0)
            warnings.Add("A clear game-version token was not found in one or both saves.");
        if (source.VersionCandidates.Count > 0 && target.VersionCandidates.Count > 0 &&
            !source.VersionCandidates.Select(x => x.Value).Intersect(target.VersionCandidates.Select(x => x.Value), StringComparer.OrdinalIgnoreCase).Any())
            warnings.Add("Source and target version-token samples differ; confirm compatibility before migration.");
        if (!source.SectionPaths.ContainsKey("researchManager") || !target.SectionPaths.ContainsKey("researchManager"))
            warnings.Add("ResearchManager was not identified in both saves; research merge analysis remains incomplete.");
        if (!source.SectionPaths.ContainsKey("map") && !source.SectionPaths.ContainsKey("maps"))
            warnings.Add("No obvious map section was identified in source A; a schema adapter may be needed.");
        if (!target.SectionPaths.ContainsKey("map") && !target.SectionPaths.ContainsKey("maps"))
            warnings.Add("No obvious map section was identified in target B; a schema adapter may be needed.");

        var preflight = BuildMigrationPreflight(source, target, sourceMods, targetMods,
            sourceSaveModComparison, targetSaveModComparison, modDiff, embeddedModDiff, loadIdDiff, defUsageDiff);
        ScribeInventoryAnalyzer.TrimForReport(source.ScribeInventory);
        ScribeInventoryAnalyzer.TrimForReport(target.ScribeInventory);

        return new Report(DateTimeOffset.UtcNow, "0.4.0-alpha",
            "Static read-only XML inventory. Not a migration-readiness certification.",
            source, target, sourceMods, targetMods, modDiff, embeddedModDiff,
            sourceSaveModComparison, targetSaveModComparison, loadIdDiff, ModeBMigrationPolicy.ToList(),
            preflight, defUsageDiff, sectionRows, warnings);
    }

    private static MigrationPreflightSummary BuildMigrationPreflight(
        SaveSummary source,
        SaveSummary target,
        ModsSummary? sourceMods,
        ModsSummary? targetMods,
        ModSaveComparison? sourceSaveModComparison,
        ModSaveComparison? targetSaveModComparison,
        ModDiff? modDiff,
        EmbeddedModDiff embeddedMods,
        LoadIdDiff loadIds,
        DefUsageDiff defUsage)
    {
        var findings = new List<MigrationPreflightFinding>();
        var sourceInventory = source.ScribeInventory!;
        var targetInventory = target.ScribeInventory!;

        void Add(string code, string severity, string scope, int count, string evidence, string requiredAction)
        {
            if (count > 0)
                findings.Add(new MigrationPreflightFinding(code, severity, scope, count, evidence, requiredAction));
        }

        static int Count(Dictionary<string, int> counts, string key) =>
            counts.TryGetValue(key, out var value) ? value : 0;

        Add("DUPLICATE_LOADIDS_SOURCE", "Blocker candidate", "Source A",
            sourceInventory.DuplicateLoadIds.Count,
            string.Join(", ", sourceInventory.DuplicateLoadIds.Take(20).Select(x => x.LoadId)),
            "Resolve duplicate source identities with exact runtime object ownership before any migration output.");
        Add("DUPLICATE_LOADIDS_TARGET", "Blocker candidate", "Target B",
            targetInventory.DuplicateLoadIds.Count,
            string.Join(", ", targetInventory.DuplicateLoadIds.Take(20).Select(x => x.LoadId)),
            "Resolve duplicate target identities before selecting or replacing any target object.");
        var ambiguousCollisions = loadIds.SharedIdCollisions
            .Where(x => x.Status.Contains("Ambiguous", StringComparison.OrdinalIgnoreCase)).ToList();
        Add("AMBIGUOUS_CROSS_SAVE_COLLISIONS", "Blocker candidate", "A/B",
            ambiguousCollisions.Count,
            string.Join(", ", ambiguousCollisions.Take(20).Select(x => x.LoadId)),
            "Do not select an arbitrary source or target definition; resolve each duplicate identity set first.");

        var unclassifiedSource = Count(sourceInventory.MigrationDomainCounts, "UnclassifiedRequiresAudit");
        var unclassifiedTarget = Count(targetInventory.MigrationDomainCounts, "UnclassifiedRequiresAudit");
        Add("UNCLASSIFIED_OBJECTS_SOURCE", "Blocker candidate", "Source A", unclassifiedSource,
            "Objects have no reliable static migration-domain classification.",
            "Classify ownership and semantics using the exact runtime type/Def and a verified adapter; preserve raw data or block if loss may corrupt the save.");
        Add("UNCLASSIFIED_OBJECTS_TARGET", "Blocker candidate", "Target B", unclassifiedTarget,
            "Objects have no reliable static migration-domain classification.",
            "Classify target authority and ownership before any write; unknown target data must not be silently discarded.");

        if (!source.SectionPaths.ContainsKey("map") && !source.SectionPaths.ContainsKey("maps"))
            Add("SOURCE_MAP_SECTION_MISSING", "Blocker candidate", "Source A", 1,
                "No obvious map/maps section was identified.",
                "Identify the source map serialization root with an exact schema adapter before migration.");
        if (!target.SectionPaths.ContainsKey("map") && !target.SectionPaths.ContainsKey("maps"))
            Add("TARGET_MAP_SECTION_MISSING", "Blocker candidate", "Target B", 1,
                "No obvious map/maps section was identified.",
                "Identify the destination map serialization root before migration.");
        if (!source.SectionPaths.ContainsKey("researchManager") || !target.SectionPaths.ContainsKey("researchManager"))
            Add("RESEARCH_MANAGER_MISSING", "Blocker candidate", "A/B", 1,
                "ResearchManager was not identified in both saves.",
                "Do not proceed until the research state is located and its A+B merge behavior can be validated.");

        if (sourceMods is null)
            Add("SOURCE_MODSCONFIG_MISSING", "Manual review", "Source A", 1,
                "No source ModsConfig.xml was supplied.",
                "Supply the exact ModsConfig used with source A and compare it with embedded meta/modIds.");
        if (targetMods is null)
            Add("TARGET_MODSCONFIG_MISSING", "Manual review", "Target B", 1,
                "No target ModsConfig.xml was supplied.",
                "Supply the exact ModsConfig used with target B and compare it with embedded meta/modIds.");

        if (sourceSaveModComparison is not null &&
            (!sourceSaveModComparison.LoadOrderEqual || sourceSaveModComparison.MissingFromSave.Count > 0 ||
             sourceSaveModComparison.MissingFromConfig.Count > 0 || sourceSaveModComparison.DuplicateInSave.Count > 0 ||
             sourceSaveModComparison.DuplicateInConfig.Count > 0))
            Add("SOURCE_MOD_METADATA_MISMATCH", "Manual review", "Source A",
                sourceSaveModComparison.MissingFromSave.Count + sourceSaveModComparison.MissingFromConfig.Count +
                sourceSaveModComparison.DuplicateInSave.Count + sourceSaveModComparison.DuplicateInConfig.Count +
                (sourceSaveModComparison.LoadOrderEqual ? 0 : 1),
                "Embedded meta/modIds and supplied source ModsConfig differ in order, membership or duplicate entries.",
                "Confirm the exact source load order and resolve missing, extra or duplicate PackageIds.");
        if (targetSaveModComparison is not null &&
            (!targetSaveModComparison.LoadOrderEqual || targetSaveModComparison.MissingFromSave.Count > 0 ||
             targetSaveModComparison.MissingFromConfig.Count > 0 || targetSaveModComparison.DuplicateInSave.Count > 0 ||
             targetSaveModComparison.DuplicateInConfig.Count > 0))
            Add("TARGET_MOD_METADATA_MISMATCH", "Manual review", "Target B",
                targetSaveModComparison.MissingFromSave.Count + targetSaveModComparison.MissingFromConfig.Count +
                targetSaveModComparison.DuplicateInSave.Count + targetSaveModComparison.DuplicateInConfig.Count +
                (targetSaveModComparison.LoadOrderEqual ? 0 : 1),
                "Embedded meta/modIds and supplied target ModsConfig differ in order, membership or duplicate entries.",
                "Confirm the exact target load order and resolve missing, extra or duplicate PackageIds.");

        if (modDiff is not null && (!modDiff.LoadOrderEqual || modDiff.SourceOnly.Count > 0 || modDiff.TargetOnly.Count > 0 ||
            modDiff.SourceDuplicates.Count > 0 || modDiff.TargetDuplicates.Count > 0))
            Add("A_B_MOD_CONFIG_DIFFERENCE", "Manual review", "A/B",
                modDiff.SourceOnly.Count + modDiff.TargetOnly.Count + modDiff.SourceDuplicates.Count +
                modDiff.TargetDuplicates.Count + (modDiff.LoadOrderEqual ? 0 : 1),
                "Source and target active PackageIds or load order differ.",
                "Audit every differing Mod, dependency and serialized component before deciding whether it can be preserved or adapted.");
        if (!embeddedMods.LoadOrderEqual || embeddedMods.SourceOnly.Count > 0 || embeddedMods.TargetOnly.Count > 0 ||
            embeddedMods.SourceDuplicates.Count > 0 || embeddedMods.TargetDuplicates.Count > 0)
            Add("A_B_EMBEDDED_MOD_DIFFERENCE", "Manual review", "A/B",
                embeddedMods.SourceOnly.Count + embeddedMods.TargetOnly.Count + embeddedMods.SourceDuplicates.Count +
                embeddedMods.TargetDuplicates.Count + (embeddedMods.LoadOrderEqual ? 0 : 1),
                "Embedded meta/modIds differ between A and B.",
                "Separate intentional Mod-set differences from missing or stale metadata; verify the matching ModsConfig for each save.");

        var unresolvedReferences = sourceInventory.UnresolvedReferenceCandidateCount + targetInventory.UnresolvedReferenceCandidateCount;
        Add("UNRESOLVED_REFERENCE_CANDIDATES", "Manual review", "A/B", unresolvedReferences,
            "Static LoadID-shaped values have no unique indexed definition in the same save.",
            "Validate candidates against exact Scribe_References declarations and the runtime CrossRefHandler; do not assume every regex match is a real reference.");
        var ambiguousReferences = sourceInventory.AmbiguousReferenceCandidateCount + targetInventory.AmbiguousReferenceCandidateCount;
        Add("AMBIGUOUS_REFERENCE_CANDIDATES", "Manual review", "A/B", ambiguousReferences,
            "Static reference candidates match multiple definitions.",
            "Resolve the exact runtime target or classify the field as incidental; never choose the first matching object.");
        var closureIssues = sourceInventory.DependencyClosures.Sum(x => x.AmbiguousReferenceEdgeCount + x.UnresolvedReferenceEdgeCount) +
            targetInventory.DependencyClosures.Sum(x => x.AmbiguousReferenceEdgeCount + x.UnresolvedReferenceEdgeCount);
        Add("MAP_DEPENDENCY_CLOSURE_INCOMPLETE", "Manual review", "A/B", closureIssues,
            "Map-rooted candidate closure contains ambiguous or unresolved reference edges.",
            "Validate ownership and references in the game runtime before treating the static closure as a transfer set.");

        Add("XML_TEXT_CAPTURE_LIMIT_EXCEEDED", "Manual review", "A/B",
            sourceInventory.TruncatedTextNodeCount + targetInventory.TruncatedTextNodeCount,
            string.Join(", ", sourceInventory.TruncatedTextNodes.Concat(targetInventory.TruncatedTextNodes).Take(20).Select(x => x.ElementName + "@" + x.Path)),
            "Inspect the affected fields/payloads in the original save and increase the capture limit or add a streaming field-specific decoder before relying on the affected identity/reference analysis.");
        Add("SOURCE_OPAQUE_MOD_DATA", "Manual review", "Source A", sourceInventory.OpaqueNodeCount,
            "Fully qualified non-core Class subtrees were archived as XML sidecars.",
            "Audit the opaque archive and verify that source Mod components can be restored; sidecars are XML re-serializations, not byte-for-byte source slices.");
        Add("TARGET_OPAQUE_MOD_DATA", "Manual review", "Target B", targetInventory.OpaqueNodeCount,
            "Fully qualified non-core Class subtrees were found in target B.",
            "Verify target Mod data that must remain authoritative and ensure destination state is not silently removed.");
        Add("AMBIGUOUS_UNQUALIFIED_CLASSES", "Manual review", "A/B",
            sourceInventory.AmbiguousClassCounts.Values.Sum() + targetInventory.AmbiguousClassCounts.Values.Sum(),
            "Unqualified Class names cannot be attributed to core or Mod types from XML alone.",
            "Resolve class identity through the exact loaded assemblies/runtime type registry.");

        var colonyCandidates = Count(sourceInventory.MigrationDomainCounts, "ColonyMapContentCandidate");
        Add("COLONY_CONTENT_CLASSIFICATION_UNVERIFIED", "Manual review", "Source A", colonyCandidates,
            "Objects are classified as colony-map content from serialized path heuristics only.",
            "Verify natural-vs-player-created state, ownership, Def properties, multi-cell footprint and destination legality using runtime data.");
        var researchPresentInBoth = source.SectionPaths.ContainsKey("researchManager") && target.SectionPaths.ContainsKey("researchManager");
        Add("RESEARCH_MERGE_ADAPTER_REQUIRED", "Manual review", "A/B",
            researchPresentInBoth ? 1 : 0,
            "ResearchManager data is present but its runtime field-level merge semantics are not verified.",
            "Union completed research and preserve unfinished progress only after exact runtime fields and conflict semantics are audited.");
        Add("WORLD_PAWN_ADAPTER_REQUIRED", "Manual review", "A/B",
            Count(sourceInventory.MigrationDomainCounts, "WorldPawnCandidate") +
            Count(targetInventory.MigrationDomainCounts, "WorldPawnCandidate"),
            "WorldPawns registry dependencies require explicit Pawn ownership and registration handling.",
            "Use a runtime Pawn adapter to reconcile map membership, WorldPawns registration and cross-references.");
        Add("IDEOLOGY_ADAPTER_REQUIRED", "Manual review", "A/B",
            Count(sourceInventory.MigrationDomainCounts, "SharedIdeologyDependency") +
            Count(targetInventory.MigrationDomainCounts, "SharedIdeologyDependency"),
            "Ideology/precept dependencies may be shared or world-authoritative.",
            "Preserve B ideology by default and introduce only explicitly required, runtime-validated dependencies.");
        Add("SHARED_GLOBAL_MOD_DATA_REVIEW", "Manual review", "A/B",
            Count(sourceInventory.MigrationDomainCounts, "SharedOrGlobalDependencyCandidate") +
            Count(targetInventory.MigrationDomainCounts, "SharedOrGlobalDependencyCandidate"),
            "Shared/global component data is a static candidate and may contain unknown Mod state.",
            "Preserve source payload where possible; classify every component and block output if loss may corrupt the save.");
        Add("DEF_DATABASE_RUNTIME_CHECK_REQUIRED", "Manual review", "A/B",
            sourceInventory.DefReferenceCandidateCount + targetInventory.DefReferenceCandidateCount,
            "A/B serialized Def-name usage differs; this is not proof that a Def is loaded or missing.",
            "Check each referenced Def against the exact active DefDatabase and BackCompatibility resolution in the game runtime.");
        var failedPayloads = sourceInventory.CompressedPayloads.Count(x => x.Status != "decoded") +
            targetInventory.CompressedPayloads.Count(x => x.Status != "decoded");
        Add("COMPRESSED_PAYLOAD_DECODE_FAILURE", "Manual review", "A/B", failedPayloads,
            "One or more supported-looking Base64/Deflate payload candidates could not be decoded.",
            "Inspect payload format and version-specific compression behavior; do not rewrite or discard undecoded source data.");

        var versionMismatch = source.VersionCandidates.Count == 0 || target.VersionCandidates.Count == 0 ||
            !source.VersionCandidates.Select(x => x.Value)
                .Intersect(target.VersionCandidates.Select(x => x.Value), StringComparer.OrdinalIgnoreCase).Any();
        Add("GAME_VERSION_COMPATIBILITY_UNVERIFIED", "Manual review", "A/B", versionMismatch ? 1 : 0,
            "Version tokens are absent or no shared token was found between A and B.",
            "Verify both saves against the exact running game build; matching or newer version strings alone do not certify compatibility.");

        var mapLocalCollisions = loadIds.SharedIdCollisions.Count(x =>
            x.ModeBConflictDisposition.Contains("Map-local collision candidate", StringComparison.Ordinal));
        Add("MAP_LOCAL_CONFLICT_CLASSIFICATION_REQUIRED", "Manual review", "Mode B",
            mapLocalCollisions,
            "A/B map-local collisions are not yet distinguished as natural environment or player-created colony content.",
            "Preserve B natural terrain, rocks, natural roofs and wild plants. Only after exact runtime classification may an explicit Source Override preview be offered.");

        Add("RUNTIME_CAPABILITY_PROFILE_MISSING", "Manual review", "A/B",
            1,
            "This report was produced by a standalone XML/PE metadata analyzer; no in-game runtime capability profile was supplied.",
            "Run the future Runtime Bridge against the exact game build to validate Scribe, CrossRefHandler, LoadedObjectDirectory, DefDatabase, component restoration and placement capabilities.");

        findings = findings
            .OrderBy(x => x.Severity == "Blocker candidate" ? 0 : x.Severity == "Manual review" ? 1 : 2)
            .ThenBy(x => x.Code, StringComparer.Ordinal)
            .ToList();
        var blockers = findings.Count(x => x.Severity == "Blocker candidate");
        var manual = findings.Count(x => x.Severity == "Manual review");
        var status = blockers > 0 ? "Static blocker candidates present" :
            manual > 0 ? "Manual review required; runtime certification missing" :
            "No static blocker candidates detected; runtime certification still required";

        return new MigrationPreflightSummary(status, false, false, blockers, manual, findings);
    }

    private static SaveSummary ScanSave(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var info = new FileInfo(fullPath);
        if (!info.Exists) throw new FileNotFoundException("Save file not found.", fullPath);

        string hash;
        using (var hashStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            hash = Convert.ToHexString(SHA256.HashData(hashStream));

        var result = new SaveSummary(info.Name, info.Length, hash);
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
            MaxCharactersInDocument = 2_000_000_000,
            MaxCharactersFromEntities = 1024
        };

        using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = XmlReader.Create(stream, settings);
        var stack = new List<string>(64);

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                var name = reader.LocalName;
                if (reader.Depth == 0) result.Root ??= name;
                result.MaxDepth = Math.Max(result.MaxDepth, reader.Depth);
                Inc(result.ElementCounts, name);
                var elementPath = string.Join("/", stack.Append(name));
                if (Sections.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    AddSample(result.SectionPaths, name, elementPath);
                    Inc(result.SectionCounts, name);
                }

                if (reader.HasAttributes)
                {
                    while (reader.MoveToNextAttribute())
                    {
                        if (reader.LocalName.Equals("Class", StringComparison.OrdinalIgnoreCase))
                            Inc(result.ClassCounts, reader.Value);
                        if (reader.LocalName.Contains("version", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(reader.Value))
                            AddVersion(result, elementPath + "/@" + reader.LocalName, reader.Value);
                    }
                    reader.MoveToElement();
                }
                if (!reader.IsEmptyElement) stack.Add(name);
            }
            else if (reader.NodeType is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace)
            {
                if (stack.Count == 0) continue;
                var value = reader.Value;
                if (string.IsNullOrWhiteSpace(value)) continue;
                var leaf = stack[^1];
                var currentPath = string.Join("/", stack);
                var trimmed = value.Trim();

                if (stack.Count >= 3 && stack[^3].Equals("meta", StringComparison.OrdinalIgnoreCase) &&
                    stack[^1].Equals("li", StringComparison.OrdinalIgnoreCase))
                {
                    if (stack[^2].Equals("modIds", StringComparison.OrdinalIgnoreCase))
                        result.SaveModIds.Add(trimmed);
                    else if (stack[^2].Equals("modSteamIds", StringComparison.OrdinalIgnoreCase))
                        result.SaveModSteamIds.Add(trimmed);
                    else if (stack[^2].Equals("modNames", StringComparison.OrdinalIgnoreCase))
                        result.SaveModNames.Add(trimmed);
                }

                if (ScalarNames.Contains(leaf) && trimmed.Length <= 4096)
                    AddSample(result.ScalarSamples, leaf, currentPath + " = " + Truncate(trimmed));
                if ((leaf.Equals("gameVersion", StringComparison.OrdinalIgnoreCase) ||
                     leaf.Equals("versionString", StringComparison.OrdinalIgnoreCase)) && trimmed.Length <= 128)
                    AddVersion(result, currentPath, trimmed);

                if (IdNames.Contains(leaf))
                {
                    Inc(result.IdFieldCounts, leaf);
                    if (trimmed.Length <= 256) AddSample(result.IdFieldSamples, leaf, currentPath + " = " + Truncate(trimmed));
                }

                if (value.Length <= 16384)
                {
                    foreach (Match match in ReferencePattern.Matches(value))
                    {
                        Inc(result.ReferencePrefixCounts, match.Groups["prefix"].Value);
                        if (result.ReferenceSamples.Count < 100 && !result.ReferenceSamples.Contains(match.Value, StringComparer.Ordinal))
                            result.ReferenceSamples.Add(match.Value);
                    }
                }

                if (value.Length >= 4096 && result.Payloads.Count < 100)
                {
                    var reason = leaf.Contains("compress", StringComparison.OrdinalIgnoreCase) ? "compressed-like element name" :
                        leaf.Contains("data", StringComparison.OrdinalIgnoreCase) || leaf.Contains("grid", StringComparison.OrdinalIgnoreCase) ? "large data/grid text" :
                        IsBase64Like(value) ? "large base64-like text" : null;
                    if (reason is not null) result.Payloads.Add(new PayloadRow(currentPath, leaf, value.Length, reason));
                }
            }
            else if (reader.NodeType == XmlNodeType.EndElement && stack.Count > 0)
            {
                stack.RemoveAt(stack.Count - 1);
            }
        }
        return result;
    }

    private static LoadIdDiff CompareLoadIds(ScribeInventoryResult source, ScribeInventoryResult target)
    {
        var sourceArchivePath = source.IndexArchivePath
            ?? throw new InvalidOperationException("Source LoadID index archive path is unavailable for streaming comparison.");
        var targetArchivePath = target.IndexArchivePath
            ?? throw new InvalidOperationException("Target LoadID index archive path is unavailable for streaming comparison.");

        using var sourceArchiveStream = new FileStream(sourceArchivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var targetArchiveStream = new FileStream(targetArchivePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var sourceArchive = new ZipArchive(sourceArchiveStream, ZipArchiveMode.Read);
        using var targetArchive = new ZipArchive(targetArchiveStream, ZipArchiveMode.Read);
        var sourceEntry = sourceArchive.GetEntry("loadid-definitions-sorted.jsonl")
            ?? throw new InvalidDataException("Source sorted LoadID definition entry is missing.");
        var targetEntry = targetArchive.GetEntry("loadid-definitions-sorted.jsonl")
            ?? throw new InvalidDataException("Target sorted LoadID definition entry is missing.");
        using var sourceEntryStream = sourceEntry.Open();
        using var targetEntryStream = targetEntry.Open();
        using var sourceGroups = ReadLoadIdDefinitionGroups(sourceEntryStream).GetEnumerator();
        using var targetGroups = ReadLoadIdDefinitionGroups(targetEntryStream).GetEnumerator();

        var sourceOnly = new List<string>();
        var targetOnly = new List<string>();
        var collisions = new List<LoadIdCollisionRecord>();
        var hasSource = sourceGroups.MoveNext();
        var hasTarget = targetGroups.MoveNext();

        // Both archives are sorted by LoadID and object path. Merge them in one pass without
        // keeping A's identity dictionary alive while B is scanned or duplicating both key sets.
        while (hasSource && hasTarget)
        {
            var sourceGroup = sourceGroups.Current;
            var targetGroup = targetGroups.Current;
            var compare = StringComparer.Ordinal.Compare(sourceGroup.LoadId, targetGroup.LoadId);
            if (compare < 0)
            {
                sourceOnly.Add(sourceGroup.LoadId);
                hasSource = sourceGroups.MoveNext();
                continue;
            }
            if (compare > 0)
            {
                targetOnly.Add(targetGroup.LoadId);
                hasTarget = targetGroups.MoveNext();
                continue;
            }

            var a = sourceGroup.Definitions;
            var b = targetGroup.Definitions;
            var uniqueOnBothSides = a.Count == 1 && b.Count == 1;
            var sameClass = uniqueOnBothSides ? string.Equals(a[0].ClassName, b[0].ClassName, StringComparison.Ordinal) : (bool?)null;
            var sameKind = uniqueOnBothSides ? string.Equals(a[0].Kind, b[0].Kind, StringComparison.OrdinalIgnoreCase) : (bool?)null;
            var sameDef = uniqueOnBothSides && a[0].DefName is not null && b[0].DefName is not null
                ? string.Equals(a[0].DefName, b[0].DefName, StringComparison.Ordinal)
                : (bool?)null;
            var status = uniqueOnBothSides ? "Unique cross-save ID collision" : "Ambiguous within-save duplicate collision";
            var modeBDisposition = ClassifyModeBConflictDisposition(a, b, uniqueOnBothSides);
            collisions.Add(new LoadIdCollisionRecord(
                sourceGroup.LoadId,
                a[0].LoadIdNamespace,
                a.Count,
                b.Count,
                a.Select(x => x.ClassName).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                b.Select(x => x.ClassName).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                a.Select(x => x.Kind).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                b.Select(x => x.Kind).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                a.Select(x => x.Path).ToList(),
                b.Select(x => x.Path).ToList(),
                a.Select(x => x.MigrationDomain).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                b.Select(x => x.MigrationDomain).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList(),
                sameClass,
                sameKind,
                sameDef,
                status,
                modeBDisposition));
            hasSource = sourceGroups.MoveNext();
            hasTarget = targetGroups.MoveNext();
        }

        while (hasSource)
        {
            sourceOnly.Add(sourceGroups.Current.LoadId);
            hasSource = sourceGroups.MoveNext();
        }
        while (hasTarget)
        {
            targetOnly.Add(targetGroups.Current.LoadId);
            hasTarget = targetGroups.MoveNext();
        }

        return new LoadIdDiff(
            source.UniqueLoadIdDefinitionIdCount,
            target.UniqueLoadIdDefinitionIdCount,
            sourceOnly,
            targetOnly,
            source.DuplicateLoadIds.Select(x => x.LoadId).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            target.DuplicateLoadIds.Select(x => x.LoadId).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            collisions);
    }

    private static IEnumerable<(string LoadId, List<LoadIdDefinitionRecord> Definitions)> ReadLoadIdDefinitionGroups(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 81920, leaveOpen: true);
        string? line;
        string? currentLoadId = null;
        List<LoadIdDefinitionRecord>? currentDefinitions = null;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0) continue;
            var definition = JsonSerializer.Deserialize<LoadIdDefinitionRecord>(line)
                ?? throw new InvalidDataException("Sorted LoadID definition stream contains a null record.");
            if (currentLoadId is null)
            {
                currentLoadId = definition.LoadId;
                currentDefinitions = [definition];
                continue;
            }

            if (StringComparer.Ordinal.Equals(currentLoadId, definition.LoadId))
            {
                currentDefinitions!.Add(definition);
                continue;
            }

            yield return (currentLoadId, currentDefinitions!);
            currentLoadId = definition.LoadId;
            currentDefinitions = [definition];
        }

        if (currentLoadId is not null)
            yield return (currentLoadId, currentDefinitions!);
    }

    private static string? GetNamedArgument(string[] args, string name)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException("Missing value for " + name);
            return args[i + 1];
        }
        return null;
    }

    private static List<string> GetNamedArguments(string[] args, string name)
    {
        var values = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException("Missing value for " + name);
            values.Add(args[i + 1]);
            i++;
        }
        return values;
    }

    private static int RunAssemblyInspection(string[] args)
    {
        try
        {
            var assemblyPath = GetNamedArgument(args, "--assembly");
            if (string.IsNullOrWhiteSpace(assemblyPath))
                throw new ArgumentException("--assembly is required for inspect-assembly.");

            var prefix = GetNamedArgument(args, "--out") ?? Path.Combine(Environment.CurrentDirectory,
                "CSM-Assembly-Audit-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            var fullPrefix = Path.GetFullPath(prefix);
            var directory = Path.GetDirectoryName(fullPrefix);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

            var includeAllTypes = args.Contains("--all-types", StringComparer.OrdinalIgnoreCase);
            var report = InspectAssembly(assemblyPath, includeAllTypes);
            File.WriteAllText(fullPrefix + ".json",
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            File.WriteAllText(fullPrefix + ".md", ToAssemblyMarkdown(report), new UTF8Encoding(false));
            Console.WriteLine("Assembly metadata inspection complete (NO CODE EXECUTED).");
            Console.WriteLine("JSON: " + fullPrefix + ".json");
            Console.WriteLine("Markdown: " + fullPrefix + ".md");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Assembly inspection failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunDefCatalogInspection(string[] args)
    {
        try
        {
            var savePath = GetNamedArgument(args, "--save");
            var modsConfigPath = GetNamedArgument(args, "--mods-config");
            var modsRoots = GetNamedArguments(args, "--mods-root");
            var gameVersion = GetNamedArgument(args, "--game-version");
            var assemblyCatalogPaths = GetNamedArguments(args, "--assembly-catalog");
            var prefix = GetNamedArgument(args, "--out") ?? Path.Combine(Environment.CurrentDirectory,
                "CSM-Def-Catalog-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));

            if (string.IsNullOrWhiteSpace(savePath))
                throw new ArgumentException("--save is required for inspect-defs.");
            if (string.IsNullOrWhiteSpace(modsConfigPath))
                throw new ArgumentException("--mods-config is required for inspect-defs.");
            if (modsRoots.Count == 0)
                throw new ArgumentException("At least one --mods-root is required; pass the Core root and every active Mod source root.");

            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "--save", "--mods-config", "--mods-root", "--game-version", "--assembly-catalog", "--out"
            };
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--", StringComparison.Ordinal) && !allowed.Contains(args[i]))
                    throw new ArgumentException("Unknown inspect-defs option: " + args[i]);
                if (allowed.Contains(args[i]) && i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    i++;
            }

            var fullPrefix = Path.GetFullPath(prefix);
            var outputDirectory = Path.GetDirectoryName(fullPrefix);
            if (!string.IsNullOrWhiteSpace(outputDirectory))
                Directory.CreateDirectory(outputDirectory);
            var inventoryDirectory = fullPrefix + ".inventory";
            Directory.CreateDirectory(inventoryDirectory);

            using var saveGuard = new FileStream(Path.GetFullPath(savePath), FileMode.Open, FileAccess.Read, FileShare.Read);
            var save = ScanSave(savePath);
            var mods = ScanMods(modsConfigPath);
            var inventory = ScribeInventoryAnalyzer.Analyze(savePath, "SAVE", inventoryDirectory);
            if (Convert.ToHexString(SHA256.HashData(saveGuard)) != save.Sha256)
                throw new InvalidDataException("Save changed during Def catalog analysis.");
            if (!inventory.IndexArchiveVerified || inventory.IndexArchivePath is null ||
                inventory.IndexArchiveSha256 is null)
                throw new InvalidDataException("Scribe inventory did not produce a verified complete index archive.");

            var result = DefCatalogAnalyzer.Run(
                save.Sha256,
                mods.Sha256,
                save.SaveModIds,
                mods.ActiveMods,
                modsRoots,
                gameVersion,
                inventory.IndexArchivePath,
                inventory.IndexArchiveSha256,
                inventory.IndexArchiveVerified,
                inventory.DefReferenceCandidateCount,
                fullPrefix,
                assemblyCatalogPaths);
            inventory.ReleaseLoadIdIdentityIndexes();

            Console.WriteLine("Def source catalog complete (READ ONLY; pre-patch candidates only).");
            Console.WriteLine("Save embedded Mod load order matches ModsConfig: " + result.SaveLoadOrderMatchesConfig);
            Console.WriteLine("Active package roots matched: " + result.MatchedActivePackageRootCount + " / " + result.ConfigActiveModCount);
            Console.WriteLine("Missing active package roots: " + result.MissingActivePackageRootCount);
            Console.WriteLine("Ambiguous active package roots: " + result.AmbiguousActivePackageRootCount);
            Console.WriteLine("Duplicate discovered PackageIds: " + result.DuplicateDiscoveredPackageIdCount);
            Console.WriteLine("Active packages without selected Def sources: " + result.ActivePackagesWithoutDefSourcesCount);
            Console.WriteLine("Active Mod assembly DLL files: " + result.ActiveAssemblyDllFileCount);
            Console.WriteLine("Assembly DLLs matched to supplied catalogs: " + result.AssemblyCatalogMatchedDllCount);
            Console.WriteLine("Assembly DLLs not matched to supplied catalogs: " + result.AssemblyCatalogUnmatchedDllCount);
            Console.WriteLine("Catalog-declared Mod assemblies: " + result.AssemblyCatalogExpectedAssemblyCount);
            Console.WriteLine("Catalog-declared assemblies absent from supplied Mod roots: " + result.AssemblyCatalogExpectedAssembliesMissingFromRootCount);
            Console.WriteLine("Assembly catalogs supplied/verified: " + result.AssemblyCatalogCount + " / " + result.AssemblyCatalogComplete);
            Console.WriteLine("Source catalog complete: " + result.SourceCatalogComplete);
            Console.WriteLine("Patch inventory complete: " + result.PatchInventoryComplete);
            Console.WriteLine("Direct Def declarations: " + result.DefDefinitionCount);
            Console.WriteLine("Unique DefName keys: " + result.UniqueDefNameCount);
            Console.WriteLine("Duplicate DefName groups: " + result.DuplicateDefNameGroupCount);
            Console.WriteLine("PatchOperation records inventoried: " + result.PatchOperationCount);
            Console.WriteLine("Patch effects simulated in memory: " + result.PatchEffectsSimulated);
            Console.WriteLine("Patch simulation complete: " + result.PatchSimulationComplete);
            Console.WriteLine("Patch operations applied: " + result.AppliedPatchOperationCount);
            Console.WriteLine("Patch operations failed as known no-ops: " + result.FailedPatchOperationCount);
            Console.WriteLine("Unsupported patch operations: " + result.UnsupportedPatchOperationCount);
            Console.WriteLine("Operations skipped after unknown effects: " + result.SkippedPatchOperationCount);
            Console.WriteLine("Effective Def declarations: " + result.EffectiveDefDefinitionCount);
            Console.WriteLine("Full serialized Def-reference candidates: " + result.CandidateCount);
            Console.WriteLine("Unique pre-patch candidates: " + result.UniquePrePatchCandidateCount);
            Console.WriteLine("Duplicate candidates: " + result.DuplicateCandidateCount);
            Console.WriteLine("Not found in pre-patch catalog: " + result.MissingCandidateCount);
            Console.WriteLine("Unique post-patch candidates: " + result.UniquePostPatchCandidateCount);
            Console.WriteLine("Duplicate post-patch candidates: " + result.DuplicatePostPatchCandidateCount);
            Console.WriteLine("Missing post-patch candidates: " + result.MissingPostPatchCandidateCount);
            Console.WriteLine("Inactive-source-only candidates: " + result.InactiveSourceCandidateCount);
            Console.WriteLine("Patch-affected candidates: " + result.PatchAffectedCandidateCount);
            Console.WriteLine("Definitions JSONL: " + result.DefinitionsPath);
            Console.WriteLine("Patch operations JSONL: " + result.PatchOperationsPath);
            Console.WriteLine("Effective Defs JSONL: " + result.EffectiveDefinitionsPath);
            Console.WriteLine("Effective Defs XML: " + result.EffectiveDefinitionsXmlPath);
            Console.WriteLine("Patch effects JSONL: " + result.PatchEffectsPath);
            Console.WriteLine("Pre-patch Def-reference correlations JSONL: " + result.ResolutionsPath);
            Console.WriteLine("Post-patch Def-reference correlations JSONL: " + result.PostPatchResolutionsPath);
            Console.WriteLine("Mod/Def/assembly coverage JSONL: " + result.ModCoveragePath);
            Console.WriteLine("Manifest: " + result.ManifestPath);
            Console.WriteLine("Markdown: " + result.MarkdownPath);
            Console.WriteLine("Complete Scribe index archive: " + result.IndexArchivePath);
            Console.WriteLine("Patch effects applied to source files/runtime: " + result.PatchEffectsApplied);
            Console.WriteLine("Runtime DefDatabase resolution verified: false");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Def catalog inspection failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunScribeInspection(string[] args)
    {
        try
        {
            var assemblyPath = GetNamedArgument(args, "--assembly");
            if (string.IsNullOrWhiteSpace(assemblyPath))
                throw new ArgumentException("--assembly is required for inspect-scribe.");
            var prefix = GetNamedArgument(args, "--out") ?? Path.Combine(Environment.CurrentDirectory,
                "CSM-Scribe-IL-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            var apiCatalogPath = GetNamedArgument(args, "--api-catalog");
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "--assembly", "--out", "--all-methods", "--api-catalog" };
            for (var i = 0; i < args.Length; i++)
                if (args[i].StartsWith("--", StringComparison.Ordinal) && !allowed.Contains(args[i]))
                    throw new ArgumentException("Unknown inspect-scribe option: " + args[i]);
            var result = ScribeIlAnalyzer.Run(assemblyPath, prefix,
                allMethods: args.Contains("--all-methods", StringComparer.OrdinalIgnoreCase),
                apiCatalogPath: apiCatalogPath);
            Console.WriteLine("Static IL inspection complete (NO CODE EXECUTED).");
            Console.WriteLine("Assembly: " + result.AssemblyName + " " + result.AssemblyVersion);
            Console.WriteLine("Method bodies: " + result.MethodRecordCount);
            Console.WriteLine("Scribe call-site candidates: " + result.ScribeCallCount);
            Console.WriteLine("DefDatabase call-site candidates: " + result.DefDatabaseCallCount);
            Console.WriteLine("Lifecycle roots: " + result.CallGraphRootCount);
            Console.WriteLine("Reachable call-graph methods: " + result.CallGraphNodeCount);
            Console.WriteLine("Call-graph edges: " + result.CallGraphEdgeCount);
            Console.WriteLine("Call-graph issues: " + result.CallGraphIssueCount);
            Console.WriteLine("Call graph truncated: " + result.CallGraphTruncated);
            Console.WriteLine("Call graph JSONL: " + result.CallGraphPath);
            Console.WriteLine("Call graph issues JSONL: " + result.CallGraphIssuesPath);
            Console.WriteLine("Call graph SHA-256: " + (result.CallGraphSha256 ?? "unavailable"));
            Console.WriteLine("Methods JSONL: " + result.MethodsPath);
            Console.WriteLine("Manifest: " + result.ManifestPath);
            Console.WriteLine("API catalog methods loaded: " + result.ApiCatalogMethodCount);
            Console.WriteLine("API catalog enum constants loaded: " + result.ApiCatalogEnumConstantCount);
            Console.WriteLine("API catalog SHA-256: " + (result.ApiCatalogSha256 ?? "not supplied"));
            Console.WriteLine("Nearby literals/constants and stack values are static candidates, not runtime proof.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Scribe IL inspection failed: " + ex.Message);
            return 2;
        }
    }

    private static int RunAssemblySetInspection(string[] args)
    {
        try
        {
            var directory = GetNamedArgument(args, "--directory");
            if (string.IsNullOrWhiteSpace(directory))
                throw new ArgumentException("--directory is required for inspect-assembly-set.");
            var prefix = GetNamedArgument(args, "--out") ?? Path.Combine(Environment.CurrentDirectory,
                "CSM-Assembly-Set-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            var result = InspectAssemblySet(directory, prefix,
                recursive: !args.Contains("--top-level-only", StringComparer.OrdinalIgnoreCase),
                includeSemanticMembers: args.Contains("--include-semantic-members", StringComparer.OrdinalIgnoreCase));
            Console.WriteLine("Assembly-set metadata catalog complete (NO CODE EXECUTED).");
            Console.WriteLine("Assemblies inspected: " + result.InspectedAssemblyCount);
            Console.WriteLine("Type definitions: " + result.TypeDefinitionCount);
            Console.WriteLine("Duplicate full type names: " + result.DuplicateTypeNameCount);
            Console.WriteLine("Rejected/unreadable files: " + result.IssueCount);
            Console.WriteLine("Manifest: " + result.ManifestPath);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Assembly-set inspection failed: " + ex.Message);
            return 2;
        }
    }

    private static AssemblySetInspectionResult InspectAssemblySet(string directory, string outputPrefix, bool recursive, bool includeSemanticMembers = false)
    {
        var root = Path.GetFullPath(directory);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Assembly directory not found: " + root);
        var prefix = Path.GetFullPath(outputPrefix);
        var outputDirectory = Path.GetDirectoryName(prefix);
        if (!string.IsNullOrWhiteSpace(outputDirectory)) Directory.CreateDirectory(outputDirectory);
        var files = Directory.EnumerateFiles(root, "*.dll",
                recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
            .OrderBy(path => Path.GetRelativePath(root, path), StringComparer.OrdinalIgnoreCase).ToList();
        if (files.Count == 0) throw new InvalidOperationException("No .dll files were found in the supplied directory.");

        var assembliesPath = prefix + ".assemblies.jsonl";
        var typesPath = prefix + ".types.jsonl";
        var duplicatesPath = prefix + ".duplicate-types.jsonl";
        var unresolvedPath = prefix + ".unresolved-references.jsonl";
        var issuesPath = prefix + ".issues.jsonl";
        var manifestPath = prefix + ".manifest.json";
        var identityPaths = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var typePaths = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var references = new List<(string Source, string Path, AssemblyReferenceAudit Reference)>();
        var inspected = 0;
        var typeCount = 0;
        var issueCount = 0;

        using (var assemblies = new StreamWriter(assembliesPath, false, new UTF8Encoding(false)))
        using (var types = new StreamWriter(typesPath, false, new UTF8Encoding(false)))
        using (var issues = new StreamWriter(issuesPath, false, new UTF8Encoding(false)))
        {
            foreach (var file in files)
            {
                var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                try
                {
                    var report = InspectAssembly(file, includeAllTypes: true, includeSemanticMembers: includeSemanticMembers);
                    var packageId = FindOwningPackageId(file, root);
                    var identity = report.AssemblyName + "|" + report.AssemblyVersion + "|" + report.Culture;
                    identities.Add(identity);
                    if (!identityPaths.TryGetValue(identity, out var paths))
                        identityPaths[identity] = paths = [];
                    paths.Add(relative);

                    assemblies.WriteLine(JsonSerializer.Serialize(new
                    {
                        relativePath = relative, PackageId = packageId, report.FileName, report.SizeBytes, report.Sha256,
                        report.AssemblyName, report.AssemblyVersion, report.Culture, report.ModuleVersionId,
                        report.AssemblyReferences, typeDefinitionCount = report.Types.Count
                    }));
                    foreach (var reference in report.AssemblyReferences)
                        references.Add((report.AssemblyName, relative, reference));
                    foreach (var type in report.Types)
                    {
                        types.WriteLine(JsonSerializer.Serialize(new
                        {
                            sourceAssembly = new { relativePath = relative, PackageId = packageId, report.AssemblyName,
                                report.AssemblyVersion, report.Sha256, report.ModuleVersionId },
                            type
                        }));
                        if (!typePaths.TryGetValue(type.FullName, out var locations))
                            typePaths[type.FullName] = locations = [];
                        locations.Add(relative);
                        typeCount++;
                    }
                    inspected++;
                }
                catch (Exception ex)
                {
                    issueCount++;
                    issues.WriteLine(JsonSerializer.Serialize(new
                    {
                        relativePath = relative, status = "rejected-or-unreadable",
                        exceptionType = ex.GetType().FullName, message = ex.Message
                    }));
                }
            }
        }

        var duplicateCount = 0;
        using (var writer = new StreamWriter(duplicatesPath, false, new UTF8Encoding(false)))
        {
            foreach (var item in typePaths.Where(x => x.Value.Count > 1).OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                duplicateCount++;
                writer.WriteLine(JsonSerializer.Serialize(new { fullName = item.Key, definitionCount = item.Value.Count, sourceAssemblies = item.Value }));
            }
        }

        var unresolvedCount = 0;
        using (var writer = new StreamWriter(unresolvedPath, false, new UTF8Encoding(false)))
        {
            foreach (var item in references.Where(x => !identities.Contains(x.Reference.Name + "|" + x.Reference.Version + "|" + x.Reference.Culture))
                         .OrderBy(x => x.Source, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(x => x.Reference.Name, StringComparer.OrdinalIgnoreCase))
            {
                unresolvedCount++;
                writer.WriteLine(JsonSerializer.Serialize(new
                {
                    sourceAssembly = item.Source, sourcePath = item.Path, reference = item.Reference,
                    status = "not-present-in-supplied-assembly-set",
                    note = "May be a framework or external runtime dependency; not proof of a missing game dependency."
                }));
            }
        }

        static (long Bytes, string Sha256) FileEvidence(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream.Length, Convert.ToHexString(SHA256.HashData(stream)));
        }
        var duplicateIdentities = identityPaths.Where(x => x.Value.Count > 1)
            .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .Select(x => new { nameVersionCulture = x.Key, sourcePaths = x.Value }).ToList();
        var evidence = new Dictionary<string, object>();
        foreach (var pair in new[]
        {
            ("assemblies", assembliesPath, inspected), ("types", typesPath, typeCount),
            ("duplicateTypes", duplicatesPath, duplicateCount), ("unresolvedReferences", unresolvedPath, unresolvedCount),
            ("issues", issuesPath, issueCount)
        })
        {
            var file = FileEvidence(pair.Item2);
            evidence[pair.Item1] = new { fileName = Path.GetFileName(pair.Item2), bytes = file.Bytes,
                sha256 = file.Sha256, recordCount = pair.Item3 };
        }
        var manifest = new
        {
            schemaVersion = 1, generatedUtc = DateTimeOffset.UtcNow, analyzerVersion = "0.4.0-alpha",
            inputDirectoryName = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
            recursive, includeSemanticMembers, candidateDllFileCount = files.Count, inspectedAssemblyCount = inspected,
            rejectedOrUnreadableFileCount = issueCount, typeDefinitionCount = typeCount,
            duplicateFullTypeNameCount = duplicateCount, duplicateNameVersionCultureTupleCount = duplicateIdentities.Count,
            unresolvedReferenceCount = unresolvedCount, duplicateNameVersionCultureTuples = duplicateIdentities,
            records = evidence,
            evidenceLimitations = new[]
            {
                "PE metadata only: assemblies were not loaded or executed.",
                "Every type record retains source file SHA-256 and module MVID provenance.",
                "When semantic members are requested, lifecycle methods and methods declared by Scribe/DefDatabase/LookMode/LoadSaveMode types are included with parameter metadata.",
                "Enum literal constants are metadata candidates only and are not proof of runtime registration.",
                "Duplicate full type names are retained; no arbitrary winner is selected.",
                "References absent from this supplied set may be framework or external dependencies.",
                "This catalog does not establish Scribe semantics, DefDatabase registration or runtime load success."
            }
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
        File.WriteAllText(prefix + ".md",
            "# CSM Assembly Set Catalog\n\n" +
            "- Candidate DLL files: " + files.Count + "\n" +
            "- Inspected managed assemblies: " + inspected + "\n" +
            "- Rejected/unreadable files: " + issueCount + "\n" +
            "- Type definitions: " + typeCount + "\n" +
            "- Duplicate full type names: " + duplicateCount + "\n" +
            "- Semantic method metadata included: " + includeSemanticMembers + "\n" +
            "- Duplicate name/version/culture tuples: " + duplicateIdentities.Count + "\n" +
            "- References not found in supplied set: " + unresolvedCount + "\n\n" +
            "Complete JSONL records are authenticated by the manifest byte counts and SHA-256 values. " +
            "Assemblies were not loaded or executed. Unresolved references may be framework dependencies. " +
            "Duplicate type definitions are preserved without selecting a winner.\n", new UTF8Encoding(false));
        if (inspected == 0) throw new BadImageFormatException("No managed assemblies were inspected. See " + issuesPath);
        return new AssemblySetInspectionResult(inspected, typeCount, duplicateCount, issueCount,
            manifestPath, assembliesPath, typesPath);
    }

    private static string? FindOwningPackageId(string assemblyPath, string scanRoot)
    {
        var fullRoot = Path.GetFullPath(scanRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var directory = Path.GetDirectoryName(Path.GetFullPath(assemblyPath));
        while (!string.IsNullOrWhiteSpace(directory))
        {
            var aboutPath = Path.Combine(directory, "About", "About.xml");
            if (File.Exists(aboutPath))
            {
                try
                {
                    var settings = new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit,
                        XmlResolver = null,
                        IgnoreComments = true,
                        IgnoreWhitespace = true,
                        MaxCharactersInDocument = 16 * 1024 * 1024
                    };
                    using var reader = XmlReader.Create(aboutPath, settings);
                    var document = XDocument.Load(reader, LoadOptions.None);
                    var packageId = document.Descendants()
                        .FirstOrDefault(element => element.Name.LocalName.Equals("packageId", StringComparison.OrdinalIgnoreCase))
                        ?.Value.Trim();
                    return string.IsNullOrWhiteSpace(packageId) ? null : packageId;
                }
                catch
                {
                    return null;
                }
            }

            if (directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Equals(fullRoot, StringComparison.OrdinalIgnoreCase))
                break;
            directory = Path.GetDirectoryName(directory);
        }
        return null;
    }

    private static List<AssemblyEnumConstantAudit> ReadAssemblyEnumConstants(
        MetadataReader reader, TypeDefinition type)
    {
        if (FormatTypeHandle(reader, type.BaseType) != "System.Enum")
            return [];
        var constants = new List<AssemblyEnumConstantAudit>();
        foreach (var fieldHandle in type.GetFields())
        {
            var field = reader.GetFieldDefinition(fieldHandle);
            if (!field.Attributes.HasFlag(FieldAttributes.Literal))
                continue;
            var constantHandle = field.GetDefaultValue();
            if (constantHandle.IsNil)
                continue;
            var constant = reader.GetConstant(constantHandle);
            var value = ReadAssemblyIntegralConstant(reader, constant);
            if (value is null)
                continue;
            constants.Add(new AssemblyEnumConstantAudit(
                reader.GetString(field.Name), value.Value, constant.TypeCode.ToString()));
        }
        return constants.OrderBy(item => item.Value).ThenBy(item => item.Name, StringComparer.Ordinal).ToList();
    }

    private static int? ReadAssemblyIntegralConstant(MetadataReader reader, Constant constant)
    {
        var bytes = reader.GetBlobBytes(constant.Value);
        return constant.TypeCode switch
        {
            ConstantTypeCode.SByte when bytes.Length >= 1 => unchecked((sbyte)bytes[0]),
            ConstantTypeCode.Byte when bytes.Length >= 1 => bytes[0],
            ConstantTypeCode.Int16 when bytes.Length >= 2 => BinaryPrimitives.ReadInt16LittleEndian(bytes),
            ConstantTypeCode.UInt16 when bytes.Length >= 2 => BinaryPrimitives.ReadUInt16LittleEndian(bytes),
            ConstantTypeCode.Int32 when bytes.Length >= 4 => BinaryPrimitives.ReadInt32LittleEndian(bytes),
            ConstantTypeCode.UInt32 when bytes.Length >= 4 &&
                BinaryPrimitives.ReadUInt32LittleEndian(bytes) <= int.MaxValue =>
                    (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes),
            _ => null
        };
    }

    private static AssemblyAuditReport InspectAssembly(string path, bool includeAllTypes = false, bool includeSemanticMembers = false)
    {
        var fullPath = Path.GetFullPath(path);
        var info = new FileInfo(fullPath);
        if (!info.Exists) throw new FileNotFoundException("Assembly file not found.", fullPath);

        string hash;
        using (var hashStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            hash = Convert.ToHexString(SHA256.HashData(hashStream));

        using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var peReader = new PEReader(stream);
        if (!peReader.HasMetadata)
            throw new BadImageFormatException("The PE file does not contain .NET metadata.", fullPath);

        var reader = peReader.GetMetadataReader();
        if (!reader.IsAssembly)
            throw new BadImageFormatException("The PE metadata is not a managed assembly.", fullPath);

        var assembly = reader.GetAssemblyDefinition();
        var module = reader.GetModuleDefinition();
        var references = reader.AssemblyReferences
            .Select(handle =>
            {
                var reference = reader.GetAssemblyReference(handle);
                return new AssemblyReferenceAudit(
                    reader.GetString(reference.Name),
                    reference.Version.ToString(),
                    reference.Culture.IsNil ? string.Empty : reader.GetString(reference.Culture));
            })
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Version, StringComparer.Ordinal)
            .ToList();

        var types = new List<AssemblyTypeAudit>();
        foreach (var handle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(handle);
            var fullName = FormatTypeHandle(reader, handle);
            if (!includeAllTypes &&
                !AssemblyAuditTypeTokens.Any(token => fullName.Contains(token, StringComparison.OrdinalIgnoreCase)))
                continue;

            var signatureProvider = new MetadataSignatureProvider();
            var methodHandles = type.GetMethods();
            var selectedMethodHandles = !includeAllTypes
                ? methodHandles
                : includeSemanticMembers
                    ? methodHandles.Where(methodHandle =>
                    {
                        var name = reader.GetString(reader.GetMethodDefinition(methodHandle).Name);
                        return fullName.Contains("Scribe", StringComparison.Ordinal) ||
                               fullName.Contains("DefDatabase", StringComparison.Ordinal) ||
                               fullName.Contains("LookMode", StringComparison.Ordinal) ||
                               fullName.Contains("LoadSaveMode", StringComparison.Ordinal) ||
                               name is "ExposeData" or "ResolveReferences" or "PostLoadInit" or "PostLoad" or "PostExposeData" or "FinalizeInit";
                    })
                    : Enumerable.Empty<MethodDefinitionHandle>();
            var methods = selectedMethodHandles
                .Select(methodHandle =>
                {
                    var method = reader.GetMethodDefinition(methodHandle);
                    var name = reader.GetString(method.Name);
                    var signature = method.DecodeSignature(signatureProvider, genericContext: null);
                    var genericParameterCount = method.GetGenericParameters().Count;
                    var genericSuffix = genericParameterCount == 0 ? string.Empty : "<" + genericParameterCount + " generic parameter(s)>";
                    var parameterNames = method.GetParameters()
                        .Select(parameterHandle => reader.GetParameter(parameterHandle))
                        .Where(parameter => parameter.SequenceNumber > 0 && !parameter.Name.IsNil)
                        .ToDictionary(parameter => (int)parameter.SequenceNumber,
                            parameter => reader.GetString(parameter.Name));
                    var orderedParameterNames = signature.ParameterTypes
                        .Select((_, index) => parameterNames.TryGetValue(index + 1, out var parameterName)
                            ? parameterName : string.Empty).ToList();
                    var formattedParameters = signature.ParameterTypes
                        .Select((parameterType, index) => parameterNames.TryGetValue(index + 1, out var parameterName)
                            ? parameterType + " " + parameterName
                            : parameterType);
                    var formatted = signature.ReturnType + " " + name + genericSuffix + "(" +
                        string.Join(", ", formattedParameters) + ")";
                    return new AssemblyMethodAudit(name, formatted, method.Attributes.ToString(),
                        method.ImplAttributes.ToString(), genericParameterCount,
                        signature.ParameterTypes.ToList(), orderedParameterNames,
                        signature.ReturnType, signature.Header.IsInstance);
                })
                .OrderBy(x => x.Name, StringComparer.Ordinal)
                .ThenBy(x => x.Signature, StringComparer.Ordinal)
                .ToList();
            var fields = type.GetFields()
                .Select(fieldHandle =>
                {
                    var field = reader.GetFieldDefinition(fieldHandle);
                    return new AssemblyFieldAudit(
                        reader.GetString(field.Name),
                        field.DecodeSignature(signatureProvider, genericContext: null),
                        field.Attributes.ToString());
                })
                .OrderBy(x => x.Name, StringComparer.Ordinal)
                .ToList();

            var properties = type.GetProperties()
                .Select(propertyHandle =>
                {
                    var property = reader.GetPropertyDefinition(propertyHandle);
                    var signature = property.DecodeSignature(signatureProvider, genericContext: null);
                    var accessors = property.GetAccessors();
                    string AccessorName(MethodDefinitionHandle methodHandle) =>
                        methodHandle.IsNil ? string.Empty : reader.GetString(reader.GetMethodDefinition(methodHandle).Name);
                    return new AssemblyPropertyAudit(
                        reader.GetString(property.Name), signature.ReturnType, property.Attributes.ToString(),
                        AccessorName(accessors.Getter), AccessorName(accessors.Setter));
                })
                .OrderBy(x => x.Name, StringComparer.Ordinal)
                .ToList();

            var interfaces = type.GetInterfaceImplementations()
                .Select(interfaceHandle => FormatTypeHandle(reader, reader.GetInterfaceImplementation(interfaceHandle).Interface))
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();
            var nestedTypes = type.GetNestedTypes()
                .Select(nestedHandle => FormatTypeHandle(reader, nestedHandle))
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();

            var enumConstants = ReadAssemblyEnumConstants(reader, type);
            types.Add(new AssemblyTypeAudit(
                fullName,
                FormatTypeHandle(reader, type.BaseType),
                type.Attributes.ToString(),
                type.GetGenericParameters().Count,
                interfaces,
                nestedTypes,
                methods,
                fields,
                properties,
                enumConstants));
        }

        types.Sort((a, b) => StringComparer.Ordinal.Compare(a.FullName, b.FullName));
        return new AssemblyAuditReport(
            DateTimeOffset.UtcNow,
            "0.4.0-alpha",
            info.Name,
            info.Length,
            hash,
            reader.GetString(assembly.Name),
            assembly.Version.ToString(),
            assembly.Culture.IsNil ? string.Empty : reader.GetString(assembly.Culture),
            module.Mvid.IsNil ? string.Empty : reader.GetGuid(module.Mvid).ToString("D"),
            references,
            types,
            [
                "PE metadata inspection only: the assembly was not loaded or executed.",
                includeAllTypes
                    ? includeSemanticMembers
                        ? "All type definitions, fields/properties, enum constants and selected lifecycle/Scribe/DefDatabase methods are included."
                        : "All type definitions and fields/properties are included; semantic method metadata is omitted unless --include-semantic-methods is used."
                    : "The default audit includes selected type-name matches and their methods; use --all-types for a complete field/property catalog.",
                "Type/member names are exact metadata evidence; this report does not prove runtime behavior or Mod compatibility.",
                "Use an Assembly-CSharp.dll matching the exact RimWorld build before treating signatures as authoritative."
            ]);
    }

    private sealed class MetadataSignatureProvider : ISignatureTypeProvider<string, object?>
    {
        public string GetArrayType(string elementType, ArrayShape shape) =>
            elementType + "[" + new string(',', Math.Max(0, shape.Rank - 1)) + "]";

        public string GetByReferenceType(string elementType) => elementType + "&";

        public string GetFunctionPointerType(MethodSignature<string> signature) =>
            "methodptr " + signature.ReturnType + "(" + string.Join(", ", signature.ParameterTypes) + ")";

        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) =>
            genericType + "<" + string.Join(", ", typeArguments) + ">";

        public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;

        public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;

        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) =>
            unmodifiedType + (isRequired ? " modreq(" : " modopt(") + modifier + ")";

        public string GetPinnedType(string elementType) => elementType + " pinned";

        public string GetPointerType(string elementType) => elementType + "*";

        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
        {
            PrimitiveTypeCode.Void => "void",
            PrimitiveTypeCode.Boolean => "bool",
            PrimitiveTypeCode.Char => "char",
            PrimitiveTypeCode.SByte => "sbyte",
            PrimitiveTypeCode.Byte => "byte",
            PrimitiveTypeCode.Int16 => "short",
            PrimitiveTypeCode.UInt16 => "ushort",
            PrimitiveTypeCode.Int32 => "int",
            PrimitiveTypeCode.UInt32 => "uint",
            PrimitiveTypeCode.Int64 => "long",
            PrimitiveTypeCode.UInt64 => "ulong",
            PrimitiveTypeCode.Single => "float",
            PrimitiveTypeCode.Double => "double",
            PrimitiveTypeCode.String => "string",
            PrimitiveTypeCode.IntPtr => "nint",
            PrimitiveTypeCode.UIntPtr => "nuint",
            PrimitiveTypeCode.Object => "object",
            PrimitiveTypeCode.TypedReference => "TypedReference",
            _ => typeCode.ToString()
        };

        public string GetSZArrayType(string elementType) => elementType + "[]";

        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) =>
            FormatTypeHandle(reader, handle);

        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) =>
            FormatTypeHandle(reader, handle);

        public string GetTypeFromSpecification(MetadataReader reader, object? genericContext,
            TypeSpecificationHandle handle, byte rawTypeKind) =>
            reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
    }

    private static string FormatTypeHandle(MetadataReader reader, EntityHandle handle)
    {
        if (handle.IsNil) return string.Empty;
        if (handle.Kind == HandleKind.TypeDefinition)
        {
            var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
            var name = reader.GetString(type.Name);
            var declaringType = type.GetDeclaringType();
            if (!declaringType.IsNil)
                return FormatTypeHandle(reader, declaringType) + "+" + name;
            var ns = type.Namespace.IsNil ? string.Empty : reader.GetString(type.Namespace);
            return string.IsNullOrEmpty(ns) ? name : ns + "." + name;
        }
        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = reader.GetTypeReference((TypeReferenceHandle)handle);
            var name = reader.GetString(type.Name);
            if (type.ResolutionScope.Kind == HandleKind.TypeReference)
                return FormatTypeHandle(reader, type.ResolutionScope) + "+" + name;
            var ns = type.Namespace.IsNil ? string.Empty : reader.GetString(type.Namespace);
            return string.IsNullOrEmpty(ns) ? name : ns + "." + name;
        }
        if (handle.Kind == HandleKind.TypeSpecification)
            return reader.GetTypeSpecification((TypeSpecificationHandle)handle)
                .DecodeSignature(new MetadataSignatureProvider(), genericContext: null);
        return handle.Kind.ToString();
    }

    private static string ToAssemblyMarkdown(AssemblyAuditReport report)
    {
        var b = new StringBuilder();
        b.AppendLine("# CSM Game Assembly Metadata Audit");
        b.AppendLine();
        b.AppendLine("- Generated UTC: " + report.GeneratedUtc.ToString("O"));
        b.AppendLine("- Analyzer: " + report.AnalyzerVersion);
        b.AppendLine("- Assembly: " + report.AssemblyName + " " + report.AssemblyVersion);
        b.AppendLine("- File: " + report.FileName);
        b.AppendLine("- Size: " + report.SizeBytes.ToString("N0") + " bytes");
        b.AppendLine("- SHA-256: " + report.Sha256);
        b.AppendLine("- Module MVID: " + report.ModuleVersionId);
        b.AppendLine("- Culture: " + report.Culture);
        b.AppendLine("- Assembly references: " + report.AssemblyReferences.Count);
        b.AppendLine("- Matched relevant types: " + report.Types.Count);
        b.AppendLine();
        b.AppendLine("## Assembly references");
        b.AppendLine();
        b.AppendLine("| Name | Version | Culture |");
        b.AppendLine("|---|---|---|");
        foreach (var reference in report.AssemblyReferences)
            b.AppendLine($"| {reference.Name} | {reference.Version} | {reference.Culture} |");
        b.AppendLine();
        b.AppendLine("## Relevant types and members");
        b.AppendLine();
        foreach (var type in report.Types)
        {
            b.AppendLine("### " + type.FullName);
            b.AppendLine("- Base type: " + (string.IsNullOrEmpty(type.BaseType) ? "—" : type.BaseType));
            b.AppendLine("- Attributes: " + type.Attributes);
            b.AppendLine("- Generic parameters: " + type.GenericParameterCount);
            b.AppendLine("- Interfaces: " + (type.Interfaces.Count == 0 ? "—" : string.Join(", ", type.Interfaces)));
            b.AppendLine("- Nested types: " + (type.NestedTypes.Count == 0 ? "—" : string.Join(", ", type.NestedTypes)));
            b.AppendLine("- Methods:");
            foreach (var method in type.Methods)
                b.AppendLine("  - `" + method.Signature + "` [" + method.Attributes + "; " + method.ImplementationAttributes + "]");
            b.AppendLine("- Fields:");
            foreach (var field in type.Fields)
                b.AppendLine("  - `" + field.FieldType + " " + field.Name + "` [" + field.Attributes + "]");
            b.AppendLine("- Properties:");
            foreach (var property in type.Properties)
                b.AppendLine("  - `" + property.PropertyType + " " + property.Name + "` [" +
                    property.Attributes + "; get: " + (property.Getter.Length == 0 ? "—" : property.Getter) +
                    "; set: " + (property.Setter.Length == 0 ? "—" : property.Setter) + "]");
            b.AppendLine();
        }
        b.AppendLine("## Limitations");
        b.AppendLine();
        foreach (var warning in report.Warnings)
            b.AppendLine("- " + warning);
        return b.ToString();
    }

    private static string ClassifyModeBConflictDisposition(
        IReadOnlyList<LoadIdDefinitionRecord> sourceDefinitions,
        IReadOnlyList<LoadIdDefinitionRecord> targetDefinitions,
        bool uniqueOnBothSides)
    {
        if (!uniqueOnBothSides)
            return sourceDefinitions.Count != 1
                ? "Source A identity ambiguous; no source object selected"
                : "Target B conflict set ambiguous; no target object selected";

        var sourceDomain = sourceDefinitions[0].MigrationDomain;
        var targetDomain = targetDefinitions[0].MigrationDomain;

        if (targetDomain == "WorldAuthorityCandidate")
            return "B world authority; preserve B and do not apply Source Override";
        if (targetDomain == "MapContainer")
            return "B destination Map container; preserve B";
        if (sourceDomain == "WorldAuthorityCandidate")
            return "A world-authority object is outside the colony transfer; do not import from A";
        if (sourceDomain == "MapContainer")
            return "A Map container is not a Mode B colony object; preserve B destination Map";
        if (sourceDomain == "ResearchMergeCandidate" || targetDomain == "ResearchMergeCandidate")
            return "Research merge adapter required; direct overwrite prohibited";
        if (sourceDomain == "SharedIdeologyDependency" || targetDomain == "SharedIdeologyDependency")
            return "Shared ideology dependency; preserve B pending explicit adapter";
        if (sourceDomain == "WorldPawnCandidate" || targetDomain == "WorldPawnCandidate")
            return "World-pawn registry dependency; explicit Pawn adapter required";
        if (sourceDomain == "SharedOrGlobalDependencyCandidate" || targetDomain == "SharedOrGlobalDependencyCandidate")
            return "Shared/unknown Mod dependency; preserve source raw payload where possible and block if loss may corrupt the save";
        if (sourceDomain == "ColonyMapContentCandidate" && targetDomain == "ColonyMapContentCandidate")
            return "Map-local collision candidate; verify natural-vs-player-created status before Source Override can be considered";
        return "Unclassified migration domain; block output pending audit";
    }

    private static ModSaveComparison CompareSaveMods(SaveSummary save, ModsSummary config)
    {
        var saveIds = new HashSet<string>(save.SaveModIds, StringComparer.OrdinalIgnoreCase);
        var configIds = new HashSet<string>(config.ActiveMods, StringComparer.OrdinalIgnoreCase);
        return new ModSaveComparison(
            save.SaveModIds.Count,
            config.ActiveMods.Count,
            save.SaveModIds.SequenceEqual(config.ActiveMods, StringComparer.OrdinalIgnoreCase),
            configIds.Except(saveIds, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            saveIds.Except(configIds, StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            FindDuplicates(save.SaveModIds), FindDuplicates(config.ActiveMods));
    }

    private static SingleReport AnalyzeSource(Options options, string opaqueDirectory)
    {
        // Hold a read-only handle for the entire single-source analysis and cross-check input hashes.
        using var sourceGuard = new FileStream(options.Source!, FileMode.Open, FileAccess.Read, FileShare.Read);
        var source = ScanSave(options.Source!);
        Directory.CreateDirectory(opaqueDirectory);
        var inventoryName = "A-full-xml.zip";
        source.FullXml = FullXmlInventory.Create(options.Source!, Path.Combine(opaqueDirectory, inventoryName));
        source.FullXmlArchiveFileName = inventoryName;
        if (source.FullXml.SourceSha256 != source.Sha256 || source.FullXml.SourceBytes != source.SizeBytes)
            throw new InvalidDataException("Source changed between structural and full XML scans.");
        source.ScribeInventory = ScribeInventoryAnalyzer.Analyze(options.Source!, "A", opaqueDirectory);
        if (Convert.ToHexString(SHA256.HashData(sourceGuard)) != source.Sha256)
            throw new InvalidDataException("Source changed during single-source analysis.");
        var sourceMods = options.SourceMods is null ? null : ScanMods(options.SourceMods);
        ModSaveComparison? comparison = null;
        var warnings = new List<string>
        {
            "Single-save structural analysis only. No target B save was supplied, so A/B compatibility and migration preflight are not evaluated.",
            "This report does not certify that the save can be loaded, migrated or reconstructed without loss."
        };

        if (sourceMods is null)
        {
            warnings.Add("ModsConfig.xml was not supplied; the save's embedded Mod list cannot be cross-checked.");
        }
        else
        {
            comparison = CompareSaveMods(source, sourceMods);
            if (comparison.MissingFromSave.Count > 0 || comparison.MissingFromConfig.Count > 0 || comparison.DuplicateInSave.Count > 0 || comparison.DuplicateInConfig.Count > 0)
                warnings.Add("The embedded Mod list and supplied ModsConfig.xml differ or contain duplicate PackageIds. Verify the intended load order before using this save as a migration source.");
        }

        ScribeInventoryAnalyzer.TrimForReport(source.ScribeInventory);
        source.ScribeInventory.ReleaseLoadIdIdentityIndexes();
        return new SingleReport(DateTimeOffset.UtcNow, "0.4.0-alpha",
            "Read-only single-source inventory. Not a migration-readiness certification.",
            source, sourceMods, comparison, warnings);
    }

    private static int RunSingleSource(string[] args)
    {
        try
        {
            var options = Parse(args);
            if (string.IsNullOrWhiteSpace(options.Source))
                throw new ArgumentException("--source is required for analyze-source.");

            var prefix = options.Output ?? Path.Combine(Environment.CurrentDirectory,
                "CSM-Source-Analysis-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
            var fullPrefix = Path.GetFullPath(prefix);
            var directory = Path.GetDirectoryName(fullPrefix);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            var opaqueDirectory = fullPrefix + ".opaque";
            var report = AnalyzeSource(options, opaqueDirectory);
            File.WriteAllText(fullPrefix + ".json",
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            File.WriteAllText(fullPrefix + ".md", ToSingleMarkdown(report), new UTF8Encoding(false));

            Console.WriteLine("CSM single-source analysis complete (READ ONLY).");
            Console.WriteLine("Complete XML inventory (contains private source): " + Path.Combine(opaqueDirectory, report.Source.FullXmlArchiveFileName!));
            Console.WriteLine("JSON: " + fullPrefix + ".json");
            Console.WriteLine("Markdown: " + fullPrefix + ".md");
            if (Directory.Exists(opaqueDirectory))
            {
                Console.WriteLine("Opaque Mod XML archive: " + Path.Combine(opaqueDirectory,
                    report.Source.ScribeInventory?.OpaqueArchiveFileName ?? (Path.GetFileName(opaqueDirectory) + "-opaque-nodes.zip")));
                if (report.Source.ScribeInventory?.IndexArchiveFileName is { } indexName)
                    Console.WriteLine("Complete source index archive: " + Path.Combine(opaqueDirectory, indexName));
            }
            Console.WriteLine("No migration or save modification was performed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Single-source analysis failed: " + ex.Message);
            return 2;
        }
    }

    private static void AppendSaveModComparison(StringBuilder b, string title, ModSaveComparison? comparison)
    {
        b.AppendLine("- " + title + ": " + (comparison is null ? "not compared (ModsConfig missing)" :
            "order identical=" + comparison.LoadOrderEqual + "; missing from save=" + string.Join(", ", comparison.MissingFromSave) +
            "; missing from config=" + string.Join(", ", comparison.MissingFromConfig) +
            "; duplicate save IDs=" + string.Join(", ", comparison.DuplicateInSave) +
            "; duplicate config IDs=" + string.Join(", ", comparison.DuplicateInConfig)));
    }

    private static string ToSingleMarkdown(SingleReport report)
    {
        var b = new StringBuilder();
        b.AppendLine("# CSM Single Save Analysis Report");
        b.AppendLine();
        b.AppendLine("- Generated UTC: " + report.GeneratedUtc.ToString("O"));
        b.AppendLine("- Analyzer: " + report.AnalyzerVersion);
        b.AppendLine("- Scope: " + report.Scope);
        b.AppendLine("- Migration safety: **not certified**");
        AppendSave(b, "Source A", report.Source);
        if (report.Source.FullXml is { } full)
        {
            b.AppendLine();
            b.AppendLine("## Complete serialized XML inventory");
            b.AppendLine("- Archive: " + report.Source.FullXmlArchiveFileName);
            b.AppendLine("- Source SHA-256: " + full.SourceSha256);
            b.AppendLine("- Verified XML events: " + full.Events);
            b.AppendLine("- Elements: " + full.Elements + "; attributes: " + full.Attributes + "; value chunks: " + full.ValueChunks);
            b.AppendLine("- Normalized object/field records: " + full.NormalizedModelRecords);
            b.AppendLine("- Normalized model SHA-256: " + full.NormalizedModelSha256);
            b.AppendLine("- Normalized model bytes: " + full.NormalizedModelBytes);
            b.AppendLine("- Class object candidates: " + full.ObjectIndexRecords);
            b.AppendLine("- Object candidate index SHA-256: " + full.ObjectIndexSha256);
            b.AppendLine("- Object candidate index bytes: " + full.ObjectIndexBytes);
            b.AppendLine("- Bounded lexical scalar candidates: " + full.ScalarIndexRecords);
            b.AppendLine("- Scalar candidate index SHA-256: " + full.ScalarIndexSha256);
            b.AppendLine("- Scalar candidate index bytes: " + full.ScalarIndexBytes);
            b.AppendLine("- Collection-shape candidates: " + full.CollectionIndexRecords);
            b.AppendLine("- Collection candidate index SHA-256: " + full.CollectionIndexSha256);
            b.AppendLine("- Collection candidate index bytes: " + full.CollectionIndexBytes);
            b.AppendLine("- Scalar type labels and collection shapes are structural candidates only; raw values remain authoritative.");
            b.AppendLine("- Normalized records retain source node IDs, parent IDs, structural field paths, nearest candidate object ownership, XML names/namespaces and raw value chunks.");
            b.AppendLine("- Runtime semantic verification: " + full.RuntimeSemanticsVerified);
            b.AppendLine("- Archive contains the complete private input save; keep it local.");
        }
        b.AppendLine();
        b.AppendLine("## Embedded Mod list vs ModsConfig.xml");
        b.AppendLine();
        if (report.SourceMods is null || report.ModComparison is null)
        {
            b.AppendLine("Not checked: provide --source-mods-config to compare the save's embedded Mod list.");
        }
        else
        {
            b.AppendLine("- Save meta PackageIds: " + report.ModComparison.SaveMetaCount);
            b.AppendLine("- ModsConfig active PackageIds: " + report.ModComparison.ConfigCount);
            b.AppendLine("- Exact load-order match: " + report.ModComparison.LoadOrderEqual);
            b.AppendLine("- Present in config but missing from save meta: " + string.Join(", ", report.ModComparison.MissingFromSave));
            b.AppendLine("- Present in save meta but missing from config: " + string.Join(", ", report.ModComparison.MissingFromConfig));
            b.AppendLine("- Duplicate PackageIds in save meta: " + string.Join(", ", report.ModComparison.DuplicateInSave));
            b.AppendLine("- Duplicate PackageIds in ModsConfig: " + string.Join(", ", report.ModComparison.DuplicateInConfig));
        }
        b.AppendLine();
        b.AppendLine("## Scribe object and reference inventory");
        b.AppendLine();
        AppendScribeInventory(b, "Source A", report.Source.ScribeInventory);
        b.AppendLine("## Warnings");
        b.AppendLine();
        foreach (var warning in report.Warnings) b.AppendLine("- " + warning);
        b.AppendLine();
        b.AppendLine("> This is a static single-save inventory. It does not authorize migration or guarantee runtime reference resolution.");
        return b.ToString();
    }

    private static ModsSummary ScanMods(string path)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full)) throw new FileNotFoundException("ModsConfig file not found.", full);
        string hash;
        using (var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read))
            hash = Convert.ToHexString(SHA256.HashData(stream));
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var input = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = XmlReader.Create(input, settings);
        var doc = XDocument.Load(reader);
        return new ModsSummary(Path.GetFileName(full), hash, ReadList(doc, "activeMods"), ReadList(doc, "knownExpansions"));
    }

    private static List<string> ReadList(XDocument doc, string name)
    {
        var node = doc.Descendants().FirstOrDefault(x => x.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase));
        // Preserve source order and duplicates: they are evidence for diagnostics, not noise to normalize away.
        return node?.Elements().Select(x => x.Value.Trim()).Where(x => x.Length > 0).ToList() ?? [];
    }

    private static List<string> FindDuplicates(IEnumerable<string> values) => values
        .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
        .Where(x => x.Count() > 1)
        .Select(x => x.Key)
        .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
        .ToList();

    private static bool IsBase64Like(string value)
    {
        var sample = value.AsSpan(0, Math.Min(value.Length, 512)).Trim();
        if (sample.Length < 128) return false;
        var valid = 0;
        foreach (var c in sample)
            if (char.IsAsciiLetterOrDigit(c) || c is '+' or '/' or '=' or '\r' or '\n') valid++;
        return valid >= sample.Length * 0.98;
    }

    private static void AddVersion(SaveSummary result, string path, string value)
    {
        if (result.VersionCandidates.Count >= 20) return;
        if (!result.VersionCandidates.Any(x => x.Path == path && x.Value == value))
            result.VersionCandidates.Add(new VersionRow(path, value.Length <= 128 ? value : value[..128]));
    }

    private static void AddSample(Dictionary<string, List<string>> target, string key, string value)
    {
        if (!target.TryGetValue(key, out var list)) target[key] = list = [];
        if (list.Count < 20 && !list.Contains(value, StringComparer.Ordinal)) list.Add(value);
    }

    private static void Inc(Dictionary<string, int> target, string key)
    {
        target.TryGetValue(key, out var count);
        target[key] = count + 1;
    }

    private static string Truncate(string value) => value.Length <= 240 ? value : value[..240] + "…";

    private static string ToMarkdown(Report report)
    {
        var b = new StringBuilder();
        b.AppendLine("# CSM Save Analysis Report");
        b.AppendLine();
        b.AppendLine("- Generated UTC: " + report.GeneratedUtc.ToString("O"));
        b.AppendLine("- Analyzer: " + report.AnalyzerVersion);
        b.AppendLine("- Scope: " + report.Scope);
        b.AppendLine("- Migration safety: **not certified**");
        AppendSave(b, "Source A", report.Source);
        AppendSave(b, "Target B", report.Target);
        b.AppendLine("## Section presence");
        b.AppendLine();
        b.AppendLine("| Section | A occurrences | B occurrences |");
        b.AppendLine("|---|---:|---:|");
        foreach (var row in report.Sections) b.AppendLine($"| {row.Name} | {row.SourceCount} | {row.TargetCount} |");
        b.AppendLine();
        b.AppendLine("## Mod configuration");
        b.AppendLine();
        if (report.SourceMods is null || report.TargetMods is null)
            b.AppendLine("Incomplete: both ModsConfig.xml files are needed for a complete Mod comparison.");
        else
        {
            b.AppendLine("- Source active Mods: " + report.SourceMods.ActiveMods.Count);
            b.AppendLine("- Target active Mods: " + report.TargetMods.ActiveMods.Count);
            b.AppendLine("- Load order identical: " + report.Mods?.LoadOrderEqual);
            b.AppendLine("- A-only PackageIds: " + string.Join(", ", report.Mods?.SourceOnly ?? []));
            b.AppendLine("- Duplicate PackageIds in A ModsConfig: " + string.Join(", ", report.Mods?.SourceDuplicates ?? []));
            b.AppendLine("- Duplicate PackageIds in B ModsConfig: " + string.Join(", ", report.Mods?.TargetDuplicates ?? []));
            b.AppendLine("- B-only PackageIds: " + string.Join(", ", report.Mods?.TargetOnly ?? []));
            b.AppendLine("- Expansion list identical: " + report.Mods?.ExpansionListEqual);
            b.AppendLine("- A-only expansions: " + string.Join(", ", report.Mods?.SourceOnlyExpansions ?? []));
            b.AppendLine("- B-only expansions: " + string.Join(", ", report.Mods?.TargetOnlyExpansions ?? []));
        }
        b.AppendLine();
        b.AppendLine("## Embedded save Mod metadata");
        b.AppendLine();
        b.AppendLine("- A embedded PackageIds: " + report.Source.SaveModIds.Count);
        b.AppendLine("- B embedded PackageIds: " + report.Target.SaveModIds.Count);
        b.AppendLine("- Embedded lists identical in order: " + report.EmbeddedMods.LoadOrderEqual);
        b.AppendLine("- A-only embedded PackageIds: " + string.Join(", ", report.EmbeddedMods.SourceOnly));
        b.AppendLine("- B-only embedded PackageIds: " + string.Join(", ", report.EmbeddedMods.TargetOnly));
        b.AppendLine("- Duplicate IDs in A metadata: " + string.Join(", ", report.EmbeddedMods.SourceDuplicates));
        b.AppendLine("- Duplicate IDs in B metadata: " + string.Join(", ", report.EmbeddedMods.TargetDuplicates));
        AppendSaveModComparison(b, "A metadata vs A ModsConfig", report.SourceSaveModComparison);
        AppendSaveModComparison(b, "B metadata vs B ModsConfig", report.TargetSaveModComparison);
        b.AppendLine();
        b.AppendLine("## Cross-save LoadID collision inventory");
        b.AppendLine();
        b.AppendLine("- A unique LoadID definitions: " + report.LoadIds.SourceUniqueIdCount);
        b.AppendLine("- B unique LoadID definitions: " + report.LoadIds.TargetUniqueIdCount);
        b.AppendLine("- A-only LoadIDs: " + report.LoadIds.SourceOnlyIds.Count);
        b.AppendLine("- B-only LoadIDs: " + report.LoadIds.TargetOnlyIds.Count);
        b.AppendLine("- Shared LoadID collisions: " + report.LoadIds.SharedIdCollisions.Count);
        b.AppendLine("- Duplicate LoadIDs inside A: " + string.Join(", ", report.LoadIds.SourceDuplicateIds));
        b.AppendLine("- Duplicate LoadIDs inside B: " + string.Join(", ", report.LoadIds.TargetDuplicateIds));
        if (report.LoadIds.SharedIdCollisions.Count > 0)
        {
            b.AppendLine();
            b.AppendLine("| LoadID | A class/kind/domain | B class/kind/domain | Same class | Same kind | Same DefName | Status | Mode B conflict disposition |");
            b.AppendLine("|---|---|---|---|---|---|---|---|");
            foreach (var item in report.LoadIds.SharedIdCollisions.Take(50))
                b.AppendLine($"| {item.LoadId} | {string.Join(", ", item.SourceClassNames)} / {string.Join(", ", item.SourceKinds)} / {string.Join(", ", item.SourceMigrationDomains)} | {string.Join(", ", item.TargetClassNames)} / {string.Join(", ", item.TargetKinds)} / {string.Join(", ", item.TargetMigrationDomains)} | {item.SameClassName?.ToString() ?? "unknown"} | {item.SameObjectKind?.ToString() ?? "unknown"} | {item.SameDefName?.ToString() ?? "unknown"} | {item.Status} | {item.ModeBConflictDisposition} |");
        }
        b.AppendLine("> These are candidate identity collisions. They do not authorize overwriting B until runtime identity and ownership are validated.");
        b.AppendLine();
        b.AppendLine("## Mode B data ownership policy (frozen M0)");
        b.AppendLine();
        b.AppendLine("| Data domain | Default authority | Required action | Safety gate |");
        b.AppendLine("|---|---|---|---|");
        foreach (var policy in report.ModeBPolicy)
            b.AppendLine($"| {policy.Domain} | {policy.ModeBDefaultAuthority} | {policy.RequiredAction} | {policy.SafetyGate} |");
        b.AppendLine();
        b.AppendLine("## Migration preflight risk matrix (static candidates; not a certification)");
        b.AppendLine();
        b.AppendLine("- Status: **" + report.Preflight.Status + "**");
        b.AppendLine("- Migration certified: " + report.Preflight.MigrationCertified);
        b.AppendLine("- Migration output allowed: " + report.Preflight.MigrationOutputAllowed);
        b.AppendLine("- Blocker candidates: " + report.Preflight.BlockerCandidateCount);
        b.AppendLine("- Manual-review findings: " + report.Preflight.ManualReviewCount);
        b.AppendLine();
        b.AppendLine("| Code | Severity | Scope | Count | Evidence | Required action |");
        b.AppendLine("|---|---|---|---:|---|---|");
        foreach (var finding in report.Preflight.Findings)
            b.AppendLine($"| {finding.Code} | {finding.Severity} | {finding.Scope} | {finding.Count} | {finding.Evidence.Replace("|", "/")} | {finding.RequiredAction.Replace("|", "/")} |");
        b.AppendLine();
        b.AppendLine("> The preflight matrix prioritizes static evidence. A blocker candidate is not a runtime diagnosis; absence of findings never authorizes migration. The analyzer always keeps migration certification and output disabled.");
        b.AppendLine();
        b.AppendLine("## Serialized Def-name usage comparison");
        b.AppendLine();
        b.AppendLine("- A-only serialized Def-name candidates: " + report.DefUsage.SourceOnly.Count);
        b.AppendLine("- B-only serialized Def-name candidates: " + report.DefUsage.TargetOnly.Count);
        b.AppendLine("- Shared serialized Def-name candidates: " + report.DefUsage.Shared.Count);
        b.AppendLine("- A-only sample: " + string.Join(", ", report.DefUsage.SourceOnly.Take(50)));
        b.AppendLine("- B-only sample: " + string.Join(", ", report.DefUsage.TargetOnly.Take(50)));
        b.AppendLine("> These are values found in each save, not a DefDatabase availability check.");
        b.AppendLine();
        b.AppendLine("## Reference indicators");
        b.AppendLine();
        AppendCounts(b, "Source A", report.Source.ReferencePrefixCounts);
        AppendCounts(b, "Target B", report.Target.ReferencePrefixCounts);
        b.AppendLine();
        b.AppendLine("## Scribe object and reference inventory");
        b.AppendLine();
        AppendScribeInventory(b, "Source A", report.Source.ScribeInventory);
        AppendScribeInventory(b, "Target B", report.Target.ScribeInventory);
        b.AppendLine();
        b.AppendLine("## Warnings");
        b.AppendLine();
        foreach (var warning in report.Warnings) b.AppendLine("- " + warning);
        b.AppendLine();
        b.AppendLine("> This is a preliminary structural inventory only. It does not authorize a migration or guarantee that Mod components can be restored.");
        return b.ToString();
    }

    private static void AppendSave(StringBuilder b, string title, SaveSummary save)
    {
        b.AppendLine();
        b.AppendLine("## " + title);
        b.AppendLine();
        b.AppendLine("- File: " + save.FileName);
        b.AppendLine("- Size: " + save.SizeBytes.ToString("N0") + " bytes");
        b.AppendLine("- SHA-256: " + save.Sha256);
        b.AppendLine("- XML root: " + (save.Root ?? "unknown"));
        b.AppendLine("- Maximum XML depth: " + save.MaxDepth);
        b.AppendLine("- Distinct element names: " + save.ElementCounts.Count);
        b.AppendLine("- Version candidates: " + string.Join(", ", save.VersionCandidates.Select(x => x.Value).Distinct()));
        b.AppendLine("- ID-like field values observed: " + save.IdFieldCounts.Values.Sum());
        b.AppendLine("- Reference-shaped tokens observed: " + save.ReferencePrefixCounts.Values.Sum());
        b.AppendLine("- Large/compressed-looking payload candidates: " + save.Payloads.Count);
        b.AppendLine("- Scribe serialized objects indexed: " + (save.ScribeInventory?.SerializedObjectCount ?? 0));
        b.AppendLine("- LoadID definitions indexed: " + (save.ScribeInventory?.LoadIdDefinitionCount ?? 0));
        b.AppendLine("- Unresolved reference candidates: " + (save.ScribeInventory?.UnresolvedReferenceCandidateCount ?? 0));
        b.AppendLine("- Opaque Mod Class subtrees preserved: " + (save.ScribeInventory?.OpaqueNodeCount ?? 0));
        b.AppendLine();
        b.AppendLine("Top serialized Class attributes:");
        b.AppendLine();
        b.AppendLine("| Class | Count |");
        b.AppendLine("|---|---:|");
        foreach (var item in save.ClassCounts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Take(15))
            b.AppendLine($"| {item.Key} | {item.Value} |");
        b.AppendLine();
        b.AppendLine("| XML element | Count |");
        b.AppendLine("|---|---:|");
        foreach (var item in save.ElementCounts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Take(30))
            b.AppendLine($"| {item.Key} | {item.Value} |");
    }

    private static void AppendCounts(StringBuilder b, string title, Dictionary<string, int> counts)
    {
        b.AppendLine("### " + title);
        if (counts.Count == 0) b.AppendLine("- No matching reference-shaped tokens found.");
        foreach (var item in counts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("- " + item.Key + "_…: " + item.Value);
    }

    private static int RunSelfTest()
    {
        var temp = Path.Combine(Path.GetTempPath(), "csm-analyzer-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var a = Path.Combine(temp, "A.rws");
            var b = Path.Combine(temp, "B.rws");
            var ma = Path.Combine(temp, "A-ModsConfig.xml");
            var mb = Path.Combine(temp, "B-ModsConfig.xml");
            File.WriteAllText(a, "<savegame><meta><gameVersion>test-build-A</gameVersion><modIds><li>ludeon.rimworld</li><li>example.source</li></modIds></meta><orphanRoot Class=\"Example.UnknownSerializedRoot\"><value>unknown</value></orphanRoot><game><tickManager><ticksGame>10</ticksGame></tickManager><researchManager><currentProj>Smithing</currentProj></researchManager><gameComponents><li Class=\"Verse.GameComponentTest\"><loadID>Thing_GlobalComp</loadID></li></gameComponents><world><worldObjects><li>Map_12</li></worldObjects><factions><li Class=\"Faction\"><loadID>Faction_99</loadID></li></factions></world><maps><li><things><li Class=\"Pawn\"><id>Thing_Human123</id><def>PawnKind_Human</def><thingDef>ThingDef_Common</thingDef></li><li Class=\"Verse.Building\"><id>Thing_CrossDup</id><def>ThingDef_Source</def></li></things></li></maps></game></savegame>");
            File.WriteAllText(b, "<savegame><meta><gameVersion>test-build-B</gameVersion><modIds><li>ludeon.rimworld</li><li>example.target</li><li>example.target</li></modIds></meta><game><tickManager><ticksGame>20</ticksGame></tickManager><researchManager /><gameComponents><li Class=\"Verse.GameComponentTest\"><loadID>Thing_GlobalComp</loadID></li></gameComponents><world><worldObjects /><factions><li Class=\"Faction\"><loadID>Faction_99</loadID></li></factions></world><maps><li><things><li Class=\"Verse.Building\"><id>Thing_Human123</id><def>ThingDef_TargetWall</def></li><li Class=\"Pawn\"><id>Thing_Human999</id><def>PawnKind_Alien</def><thingDef>ThingDef_Common</thingDef></li><li Class=\"Verse.Building\"><id>Thing_CrossDup</id><def>ThingDef_TargetA</def></li><li Class=\"Verse.Building\"><id>Thing_CrossDup</id><def>ThingDef_TargetB</def></li></things></li></maps></game></savegame>");
            File.WriteAllText(ma, "<ModsConfigData><activeMods><li>ludeon.rimworld</li><li>example.source</li></activeMods><knownExpansions><li>royalty</li></knownExpansions></ModsConfigData>");
            File.WriteAllText(mb, "<ModsConfigData><activeMods><li>ludeon.rimworld</li><li>example.target</li></activeMods><knownExpansions><li>royalty</li><li>ideology</li></knownExpansions></ModsConfigData>");

            var beforeA = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a)));
            var beforeB = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(b)));
            var report = Compare(new Options(a, b, ma, mb, null), Path.Combine(temp, "self-test-opaque"));
            if (report.Source.Root != "savegame") throw new InvalidOperationException("Root element test failed.");
            if (!report.Source.SectionPaths.ContainsKey("researchManager")) throw new InvalidOperationException("ResearchManager detection failed.");
            if (!report.Source.ReferencePrefixCounts.ContainsKey("Thing")) throw new InvalidOperationException("Reference extraction failed.");
            if (report.Mods is null || !report.Mods.SourceOnly.Contains("example.source") || !report.Mods.TargetOnly.Contains("example.target"))
                throw new InvalidOperationException("ModsConfig PackageId difference test failed.");
            if (report.Mods is null || !report.Mods.TargetOnlyExpansions.Contains("ideology"))
                throw new InvalidOperationException("Known expansion difference test failed.");
            if (!report.EmbeddedMods.SourceOnly.Contains("example.source", StringComparer.OrdinalIgnoreCase) ||
                !report.EmbeddedMods.TargetOnly.Contains("example.target", StringComparer.OrdinalIgnoreCase) ||
                !report.EmbeddedMods.TargetDuplicates.Contains("example.target", StringComparer.OrdinalIgnoreCase) ||
                report.SourceSaveModComparison?.LoadOrderEqual != true ||
                report.TargetSaveModComparison?.LoadOrderEqual != false ||
                !(report.TargetSaveModComparison?.DuplicateInSave.Contains("example.target", StringComparer.OrdinalIgnoreCase) ?? false))
                throw new InvalidOperationException("A/B embedded Mod metadata and ModsConfig comparison test failed.");
            if (!report.ModeBPolicy.Any(x => x.Domain == "WorldAuthorityCandidate" && x.ModeBDefaultAuthority == "B") ||
                !report.ModeBPolicy.Any(x => x.Domain == "ResearchMergeCandidate" && x.ModeBDefaultAuthority == "A + B") ||
                !report.ModeBPolicy.Any(x => x.Domain == "UnclassifiedRequiresAudit" && x.ModeBDefaultAuthority == "None"))
                throw new InvalidOperationException("Frozen Mode B data ownership policy report test failed.");
            if (report.Preflight.MigrationCertified || report.Preflight.MigrationOutputAllowed ||
                report.Preflight.BlockerCandidateCount == 0 ||
                !report.Preflight.Findings.Any(x => x.Code == "DUPLICATE_LOADIDS_TARGET" && x.Severity == "Blocker candidate") ||
                !report.Preflight.Findings.Any(x => x.Code == "AMBIGUOUS_CROSS_SAVE_COLLISIONS" && x.Severity == "Blocker candidate") ||
                !report.Preflight.Findings.Any(x => x.Code == "UNCLASSIFIED_OBJECTS_SOURCE" && x.Severity == "Blocker candidate") ||
                !report.Preflight.Findings.Any(x => x.Code == "RESEARCH_MERGE_ADAPTER_REQUIRED" && x.Count == 1) ||
                !report.Preflight.Findings.Any(x => x.Code == "DEF_DATABASE_RUNTIME_CHECK_REQUIRED" && x.Count > 0) ||
                !report.Preflight.Findings.Any(x => x.Code == "MAP_LOCAL_CONFLICT_CLASSIFICATION_REQUIRED" && x.Count == 1))
                throw new InvalidOperationException("Migration preflight must expose static blockers and never certify output.");

            var humanCollision = report.LoadIds.SharedIdCollisions.FirstOrDefault(x => x.LoadId == "Thing_Human123");
            if (humanCollision is null || humanCollision.Status != "Unique cross-save ID collision" ||
                humanCollision.SourceDefinitionCount != 1 || humanCollision.TargetDefinitionCount != 1 ||
                humanCollision.SameClassName != false || humanCollision.SameObjectKind != false || humanCollision.SameDefName != false ||
                !humanCollision.ModeBConflictDisposition.Contains("Map-local collision candidate; verify natural-vs-player-created status", StringComparison.Ordinal) ||
                !humanCollision.SourceMigrationDomains.Contains("ColonyMapContentCandidate", StringComparer.Ordinal) ||
                !humanCollision.TargetMigrationDomains.Contains("ColonyMapContentCandidate", StringComparer.Ordinal))
                throw new InvalidOperationException("Cross-save LoadID collision and Mode B overwrite candidate test failed.");
            var sharedGlobalCollision = report.LoadIds.SharedIdCollisions.FirstOrDefault(x => x.LoadId == "Thing_GlobalComp");
            if (sharedGlobalCollision is null ||
                !sharedGlobalCollision.SourceMigrationDomains.Contains("SharedOrGlobalDependencyCandidate", StringComparer.Ordinal) ||
                !sharedGlobalCollision.TargetMigrationDomains.Contains("SharedOrGlobalDependencyCandidate", StringComparer.Ordinal) ||
                !sharedGlobalCollision.ModeBConflictDisposition.Contains("preserve source raw payload", StringComparison.Ordinal))
                throw new InvalidOperationException("Shared/unknown Mod dependency must be preserved as raw source evidence and block unsafe loss.");
            var factionCollision = report.LoadIds.SharedIdCollisions.FirstOrDefault(x => x.LoadId == "Faction_99");
            if (factionCollision is null ||
                !factionCollision.SourceMigrationDomains.Contains("WorldAuthorityCandidate", StringComparer.Ordinal) ||
                !factionCollision.TargetMigrationDomains.Contains("WorldAuthorityCandidate", StringComparer.Ordinal) ||
                !factionCollision.ModeBConflictDisposition.Contains("B world authority; preserve B", StringComparison.Ordinal))
                throw new InvalidOperationException("Mode B must preserve B's world-authoritative faction collision.");
            var ambiguousCollision = report.LoadIds.SharedIdCollisions.FirstOrDefault(x => x.LoadId == "Thing_CrossDup");
            if (ambiguousCollision is null || ambiguousCollision.Status != "Ambiguous within-save duplicate collision" ||
                ambiguousCollision.SourceDefinitionCount != 1 || ambiguousCollision.TargetDefinitionCount != 2 ||
                ambiguousCollision.SameClassName is not null ||
                !ambiguousCollision.ModeBConflictDisposition.Contains("Target B conflict set ambiguous", StringComparison.Ordinal) ||
                !report.LoadIds.TargetDuplicateIds.Contains("Thing_CrossDup", StringComparer.Ordinal))
                throw new InvalidOperationException("Ambiguous cross-save LoadID collision must not select a target object.");
            if (!report.DefUsage.SourceOnly.Contains("PawnKind_Human", StringComparer.Ordinal) ||
                !report.DefUsage.TargetOnly.Contains("PawnKind_Alien", StringComparer.Ordinal) ||
                !report.DefUsage.Shared.Contains("ThingDef_Common", StringComparer.Ordinal))
                throw new InvalidOperationException("A/B serialized Def-name usage comparison test failed.");

            var single = AnalyzeSource(new Options(a, null, ma, null, null), Path.Combine(temp, "single-source-opaque"));
            if (single.ModComparison is null || !single.ModComparison.LoadOrderEqual ||
                single.ModComparison.SaveMetaCount != 2 || single.ModComparison.ConfigCount != 2)
                throw new InvalidOperationException("Single-source embedded Mod list comparison test failed.");
            if (single.Source.FullXml is not { } full || full.SourceSha256 != beforeA || full.Elements == 0 ||
                !File.Exists(Path.Combine(temp, "single-source-opaque", single.Source.FullXmlArchiveFileName!)) ||
                !ToSingleMarkdown(single).Contains("Complete serialized XML inventory", StringComparison.Ordinal))
                throw new InvalidOperationException("Integrated full XML inventory test failed.");
            if (beforeA != Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a))) ||
                beforeB != Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(b))))
                throw new InvalidOperationException("An input fixture was modified.");

            var outputPrefix = Path.Combine(temp, "self-test-report");
            File.WriteAllText(outputPrefix + ".json", JsonSerializer.Serialize(report));
            File.WriteAllText(outputPrefix + ".md", ToMarkdown(report));
            if (!File.Exists(outputPrefix + ".json") || !File.Exists(outputPrefix + ".md"))
                throw new InvalidOperationException("Report output test failed.");

            var duplicateConfig = Path.Combine(temp, "duplicate-ModsConfig.xml");
            File.WriteAllText(duplicateConfig, "<ModsConfigData><activeMods><li>ludeon.rimworld</li><li>example.dup</li><li>EXAMPLE.DUP</li></activeMods></ModsConfigData>");
            var duplicateSummary = ScanMods(duplicateConfig);
            if (!FindDuplicates(duplicateSummary.ActiveMods).Contains("example.dup", StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("Duplicate ModsConfig PackageId detection test failed.");
            var duplicateSingle = AnalyzeSource(new Options(a, null, duplicateConfig, null, null), Path.Combine(temp, "duplicate-single-opaque"));
            if (duplicateSingle.ModComparison is null || !duplicateSingle.ModComparison.DuplicateInConfig.Contains("example.dup", StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("Single-source report did not expose duplicate ModsConfig PackageIds.");

            var ownAssemblyPath = Path.Combine(AppContext.BaseDirectory, "CSM.SaveAnalyzer.dll");
            if (!string.IsNullOrWhiteSpace(ownAssemblyPath) && File.Exists(ownAssemblyPath))
            {
                var ownAssemblyAudit = InspectAssembly(ownAssemblyPath);
                if (ownAssemblyAudit.AssemblyName != "CSM.SaveAnalyzer" ||
                    !ownAssemblyAudit.Types.Any(x => x.FullName == "CSM.SaveAnalyzer.ScribeInventoryAnalyzer" &&
                        x.Methods.Any(method => method.Name == "Analyze" && method.Signature.Contains("ScribeInventoryResult", StringComparison.Ordinal))) ||
                    !ownAssemblyAudit.Types.Any(x => x.FullName == "CSM.SaveAnalyzer.ScribeInventoryAnalyzer+NodeFrame") ||
                    !ownAssemblyAudit.Types.Any(x => x.FullName == "CSM.SaveAnalyzer.Program+MetadataSignatureProvider" &&
                        x.Interfaces.Any(name => name.Contains("ISignatureTypeProvider", StringComparison.Ordinal)) &&
                        x.Methods.Any(method => method.Name == "GetGenericInstantiation" &&
                            method.Signature.Contains("genericType", StringComparison.Ordinal) &&
                            method.Signature.Contains("typeArguments", StringComparison.Ordinal))))
                    throw new InvalidOperationException("PE metadata assembly inspection test failed.");
                Console.WriteLine("- Managed PE metadata assembly inspection: PASS");
                var assemblySetDirectory = Path.Combine(temp, "assembly-set-input");
                var assemblySetNested = Path.Combine(assemblySetDirectory, "nested");
                Directory.CreateDirectory(assemblySetNested);
                Directory.CreateDirectory(Path.Combine(assemblySetDirectory, "About"));
                File.WriteAllText(Path.Combine(assemblySetDirectory, "About", "About.xml"),
                    "<ModMetaData><name>Assembly Set Fixture</name><packageId>example.csm.assembly-set-fixture</packageId></ModMetaData>");
                File.Copy(ownAssemblyPath, Path.Combine(assemblySetDirectory, "first.dll"));
                File.Copy(ownAssemblyPath, Path.Combine(assemblySetNested, "duplicate-copy.dll"));
                File.WriteAllText(Path.Combine(assemblySetDirectory, "not-managed.dll"), "not a managed PE");
                var assemblySet = InspectAssemblySet(assemblySetDirectory,
                    Path.Combine(temp, "assembly-set-output"), recursive: true, includeSemanticMembers: true);
                if (assemblySet.InspectedAssemblyCount != 2 || assemblySet.IssueCount != 1 ||
                    assemblySet.TypeDefinitionCount == 0 || assemblySet.DuplicateTypeNameCount == 0 ||
                    !File.Exists(assemblySet.ManifestPath) || !File.Exists(assemblySet.AssembliesPath) ||
                    !File.Exists(assemblySet.TypesPath))
                    throw new InvalidOperationException("Multi-assembly catalog inventory/duplicate/error handling test failed.");
                var assemblySetPackageIdFound = File.ReadLines(assemblySet.AssembliesPath).Any(line =>
                {
                    using var document = JsonDocument.Parse(line);
                    return document.RootElement.TryGetProperty("PackageId", out var packageId) &&
                        packageId.GetString() == "example.csm.assembly-set-fixture";
                });
                if (!assemblySetPackageIdFound)
                    throw new InvalidOperationException("Assembly-set catalog did not infer the owning Mod PackageId from the nearest About.xml.");
                var catalogHasEnumConstants = false;
                var catalogHasMethodParameters = false;
                foreach (var catalogLine in File.ReadLines(assemblySet.TypesPath))
                {
                    using var catalogDocument = JsonDocument.Parse(catalogLine);
                    var typeRecord = catalogDocument.RootElement.GetProperty("type");
                    var fullName = typeRecord.GetProperty("FullName").GetString() ?? string.Empty;
                    if (fullName.Contains("SyntheticLookMode", StringComparison.Ordinal) &&
                        typeRecord.GetProperty("EnumConstants").EnumerateArray().Any(item =>
                            item.GetProperty("Name").GetString() == "Deep" &&
                            item.GetProperty("Value").GetInt32() == 2))
                        catalogHasEnumConstants = true;
                    if (fullName.Contains("SyntheticScribe_Values", StringComparison.Ordinal) &&
                        typeRecord.GetProperty("Methods").EnumerateArray().Any(method =>
                            method.GetProperty("Name").GetString() == "Look" &&
                            method.GetProperty("ParameterNames").EnumerateArray().Any(name => name.GetString() == "label")))
                        catalogHasMethodParameters = true;
                }
                if (!catalogHasEnumConstants || !catalogHasMethodParameters)
                    throw new InvalidOperationException("Assembly-set semantic member catalog did not retain enum constants and Scribe method parameter metadata.");
                Console.WriteLine("- Multi-assembly catalog, nested scan, duplicate preservation and invalid DLL reporting: PASS");
                ScribeIlAnalyzer.SelfTest(ownAssemblyPath, Path.Combine(temp, "scribe-il-self-test"), assemblySet.TypesPath);
                Console.WriteLine("- Metadata-only IL decoding, Scribe argument mapping, external API resolution and lifecycle call-graph/delegate callback tracing: PASS");
            }
            else
            {
                Console.WriteLine("- Managed PE metadata assembly inspection: skipped (single-file host has no assembly path)");
            }

            var malformed = Path.Combine(temp, "malformed.rws");
            File.WriteAllText(malformed, "<savegame><broken></savegame>");
            var malformedRejected = false;
            try { _ = ScanSave(malformed); }
            catch (XmlException) { malformedRejected = true; }
            if (!malformedRejected) throw new InvalidOperationException("Malformed XML was not rejected.");

            Console.WriteLine("CSM Save Analyzer self-test: PASS");
            Console.WriteLine("- XML inventory and section detection: PASS");
            Console.WriteLine("- Reference-token extraction: PASS");
            Console.WriteLine("- ModsConfig comparison: PASS");
            Console.WriteLine("- A/B serialized Def-name usage comparison (not runtime availability): PASS");
            Console.WriteLine("- Embedded A/B Mod metadata and per-save ModsConfig comparison: PASS");
            Console.WriteLine("- Cross-save LoadID collision and domain-aware Mode B conflict policy: PASS");
            Console.WriteLine("- Frozen Mode B data ownership policy report: PASS");
            Console.WriteLine("- Static migration preflight risk matrix and fail-closed gate: PASS");
            Console.WriteLine("- Input immutability: PASS");
            ScribeInventoryAnalyzer.RunSelfTests();
            Console.WriteLine("- Scribe inventory tests: PASS");
            DefCatalogAnalyzer.SelfTest(temp);
            Console.WriteLine("- Active Mod Def catalog, duplicate resolution and patch inventory tests: PASS");
            FullXmlInventory.SelfTest(temp);

            var multiCatalogSource = Path.Combine(temp, "multi-catalog-source.rws");
            var multiCatalogInventory = Path.Combine(temp, "multi-catalog-source.zip");
            File.WriteAllText(multiCatalogSource,
                "<savegame><object Class='Example.Mod'><health>42</health><inheritedField>9</inheritedField></object>" +
                "<duplicate Class='Duplicate.Type'><value>x</value></duplicate></savegame>");
            FullXmlInventory.Create(multiCatalogSource, multiCatalogInventory);
            var multiCatalogPath = Path.Combine(temp, "multi-assembly-types.jsonl");
            using (var catalogWriter = new StreamWriter(multiCatalogPath, false, new UTF8Encoding(false)))
            {
                const string gameMvid = "11111111-1111-4111-8111-111111111111";
                const string modOneMvid = "22222222-2222-4222-8222-222222222222";
                const string modTwoMvid = "33333333-3333-4333-8333-333333333333";
                void WriteType(string relativePath, string assemblyName, string sha, string mvid,
                    string fullName, string baseType, object[] fields)
                {
                    catalogWriter.WriteLine(JsonSerializer.Serialize(new
                    {
                        sourceAssembly = new
                        {
                            relativePath,
                            AssemblyName = assemblyName,
                            AssemblyVersion = "1.0.0.0",
                            Sha256 = sha,
                            ModuleVersionId = mvid
                        },
                        type = new
                        {
                            FullName = fullName,
                            BaseType = baseType,
                            Fields = fields,
                            Properties = Array.Empty<object>()
                        }
                    }));
                }
                WriteType("game/Assembly-CSharp.dll", "Game.Core", new string('A', 64), gameMvid,
                    "Example.Mod", "Base.Mod",
                    [new { Name = "health", FieldType = "System.Int32", Attributes = "Private" }]);
                WriteType("game/Assembly-CSharp.dll", "Game.Core", new string('A', 64), gameMvid,
                    "Base.Mod", "",
                    [new { Name = "inheritedField", FieldType = "System.Int32", Attributes = "Private" }]);
                WriteType("mods/One.dll", "Mod.One", new string('B', 64), modOneMvid,
                    "Duplicate.Type", "",
                    [new { Name = "value", FieldType = "System.String", Attributes = "Private" }]);
                WriteType("mods/Two.dll", "Mod.Two", new string('C', 64), modTwoMvid,
                    "Duplicate.Type", "",
                    [new { Name = "value", FieldType = "System.String", Attributes = "Private" }]);
            }
            var multiCorrelationPath = Path.Combine(temp, "multi-catalog-correlation.jsonl");
            var multiCorrelation = FullXmlFieldCorrelation.Run(
                multiCatalogInventory, multiCatalogPath, multiCorrelationPath);
            var foundAmbiguousExactType = false;
            var foundInheritedAssemblyProvenance = false;
            foreach (var correlationLine in File.ReadLines(multiCorrelationPath))
            {
                using var correlationDocument = JsonDocument.Parse(correlationLine);
                var correlationRecord = correlationDocument.RootElement;
                if (correlationRecord.GetProperty("recordType").GetString() != "field-type-correlation")
                    continue;
                if (correlationRecord.GetProperty("classMatchStatus").GetString() == "ambiguous-exact-type-name")
                    foundAmbiguousExactType = true;
                if (correlationRecord.GetProperty("fieldName").GetString() == "inheritedField" &&
                    correlationRecord.GetProperty("memberCandidates").EnumerateArray().Any(member =>
                        member.GetProperty("declaringType").GetString() == "Base.Mod" &&
                        member.GetProperty("inheritanceDepth").GetInt32() == 1 &&
                        member.GetProperty("declaringAssembly").GetProperty("AssemblyName").GetString() == "Game.Core"))
                    foundInheritedAssemblyProvenance = true;
            }
            if (multiCorrelation.CatalogSourceKind != "assembly-set-jsonl" ||
                multiCorrelation.CatalogAssemblyCount != 3 || multiCorrelation.CatalogTypeDefinitionCount != 4 ||
                multiCorrelation.ExactClassMatches != 2 || multiCorrelation.UnresolvedClassCandidates != 2 ||
                multiCorrelation.MatchedFieldNames != 2 || !foundAmbiguousExactType ||
                !foundInheritedAssemblyProvenance)
                throw new InvalidOperationException("Multi-assembly XML correlation test failed: source=" + multiCorrelation.CatalogSourceKind + ", assemblies=" + multiCorrelation.CatalogAssemblyCount + ", types=" + multiCorrelation.CatalogTypeDefinitionCount + ", exact=" + multiCorrelation.ExactClassMatches + ", unresolved=" + multiCorrelation.UnresolvedClassCandidates + ", fields=" + multiCorrelation.MatchedFieldNames + ", ambiguous=" + foundAmbiguousExactType + ", inheritedProvenance=" + foundInheritedAssemblyProvenance + ".");
            Console.WriteLine("- Multi-assembly XML correlation, duplicate ambiguity and inherited member provenance: PASS");
            var assemblyPath = Path.Combine(AppContext.BaseDirectory,
                typeof(Program).Assembly.GetName().Name + ".dll");
            if (File.Exists(assemblyPath))
            {
                var assemblyCatalog = InspectAssembly(assemblyPath, includeAllTypes: true);
                if (assemblyCatalog.Types.Count == 0 ||
                    assemblyCatalog.Types.Any(type => type.Methods.Count != 0) ||
                    !assemblyCatalog.Types.Any(type => type.Fields.Count > 0) ||
                    !assemblyCatalog.Types.Any(type => type.Properties.Count > 0))
                    throw new InvalidOperationException("All-types assembly field/property catalog self-test failed.");
                Console.WriteLine("- Complete PE type/field/property catalog mode (methods omitted): PASS");
            }
            else
                Console.WriteLine("- Complete PE type/field/property catalog self-test: SKIPPED (single-file bundle has no sidecar assembly)");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("CSM Save Analyzer self-test: FAIL");
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }

    private static void PrintHelp()
    {
        Console.WriteLine("CSM Save Analyzer (read-only)");
        Console.WriteLine("  analyze-source --source A.rws [--source-mods-config A.xml] [--out report-prefix]");
        Console.WriteLine("  inspect-assembly --assembly Assembly-CSharp.dll [--all-types] [--out report-prefix]");
        Console.WriteLine("  inspect-assembly-set --directory Managed-or-Mod-Assemblies [--top-level-only] [--include-semantic-members] [--out report-prefix]");
        Console.WriteLine("  inspect-scribe --assembly Assembly-CSharp.dll [--api-catalog assembly-set.types.jsonl] [--all-methods] [--out report-prefix]");
        Console.WriteLine("  inspect-defs --save colony.rws --mods-config ModsConfig.xml --mods-root Mods-or-Core-root [--mods-root another-root] [--game-version 1.7.4985] [--assembly-catalog ModAssemblies.assemblies.jsonl] [--assembly-catalog CoreAssemblies.assemblies.jsonl] [--out report-prefix]");
        Console.WriteLine("  analyze --source A.rws --target B.rws [--source-mods-config A.xml] [--target-mods-config B.xml] [--out report-prefix]");
        Console.WriteLine("  inventory-xml --source A.rws --out new-inventory.zip");
        Console.WriteLine("  query-xml --inventory A-full-xml.zip (--class Verse.Pawn | --path /savegame/maps) --out query.jsonl");
        Console.WriteLine("  field-stats-xml --inventory A-full-xml.zip [--class Verse.Pawn] [--path /savegame/maps] --out field-stats.jsonl");
        Console.WriteLine("  correlate-xml --inventory A-full-xml.zip --catalog RimWorld-TypeCatalog.json --out field-correlations.jsonl");
        Console.WriteLine("  --self-test");
        Console.WriteLine("Assembly inspection reads PE metadata only; it does not load or execute the inspected assembly.");
        Console.WriteLine("Save analysis remains read-only and does not certify migration safety.");
    }

    private sealed record Options(string? Source, string? Target, string? SourceMods, string? TargetMods, string? Output);
    private sealed record AssemblyReferenceAudit(string Name, string Version, string Culture);
    private sealed record AssemblyMethodAudit(string Name, string Signature, string Attributes,
        string ImplementationAttributes, int GenericParameterCount, List<string> ParameterTypes,
        List<string> ParameterNames, string ReturnType, bool HasThis);
    private sealed record AssemblyFieldAudit(string Name, string FieldType, string Attributes);
    private sealed record AssemblyPropertyAudit(string Name, string PropertyType, string Attributes,
        string Getter, string Setter);
    private sealed record AssemblyEnumConstantAudit(string Name, int Value, string ConstantType);
    private sealed record AssemblyTypeAudit(string FullName, string BaseType, string Attributes,
        int GenericParameterCount, List<string> Interfaces, List<string> NestedTypes,
        List<AssemblyMethodAudit> Methods, List<AssemblyFieldAudit> Fields,
        List<AssemblyPropertyAudit> Properties, List<AssemblyEnumConstantAudit> EnumConstants);
    private sealed record AssemblySetInspectionResult(int InspectedAssemblyCount, int TypeDefinitionCount,
        int DuplicateTypeNameCount, int IssueCount, string ManifestPath, string AssembliesPath, string TypesPath);
    private sealed record AssemblyAuditReport(DateTimeOffset GeneratedUtc, string AnalyzerVersion, string FileName,
        long SizeBytes, string Sha256, string AssemblyName, string AssemblyVersion, string Culture, string ModuleVersionId,
        List<AssemblyReferenceAudit> AssemblyReferences, List<AssemblyTypeAudit> Types, List<string> Warnings);
    private sealed record VersionRow(string Path, string Value);
    private sealed record PayloadRow(string Path, string Element, int Characters, string Reason);
    private sealed record SectionRow(string Name, int SourceCount, int TargetCount);
    private sealed record MigrationDomainPolicy(string Domain, string ModeBDefaultAuthority, string RequiredAction, string SafetyGate);
    private sealed record MigrationPreflightFinding(string Code, string Severity, string Scope, int Count, string Evidence, string RequiredAction);
    private sealed record MigrationPreflightSummary(string Status, bool MigrationCertified, bool MigrationOutputAllowed,
        int BlockerCandidateCount, int ManualReviewCount, List<MigrationPreflightFinding> Findings);
    private sealed record LoadIdCollisionRecord(string LoadId, string LoadIdNamespace,
        int SourceDefinitionCount, int TargetDefinitionCount, List<string> SourceClassNames, List<string> TargetClassNames,
        List<string> SourceKinds, List<string> TargetKinds, List<string> SourcePaths, List<string> TargetPaths,
        List<string> SourceMigrationDomains, List<string> TargetMigrationDomains,
        bool? SameClassName, bool? SameObjectKind, bool? SameDefName, string Status, string ModeBConflictDisposition);
    private sealed record LoadIdDiff(int SourceUniqueIdCount, int TargetUniqueIdCount,
        List<string> SourceOnlyIds, List<string> TargetOnlyIds, List<string> SourceDuplicateIds,
        List<string> TargetDuplicateIds, List<LoadIdCollisionRecord> SharedIdCollisions);
    private sealed record EmbeddedModDiff(List<string> SourceOnly, List<string> TargetOnly, bool LoadOrderEqual,
        List<string> SourceDuplicates, List<string> TargetDuplicates);
    private sealed record DefUsageDiff(List<string> SourceOnly, List<string> TargetOnly, List<string> Shared);
    private sealed record ModDiff(List<string> SourceOnly, List<string> TargetOnly, bool LoadOrderEqual,
        List<string> SourceOnlyExpansions, List<string> TargetOnlyExpansions, bool ExpansionListEqual,
        List<string> SourceDuplicates, List<string> TargetDuplicates);
    private sealed record ModsSummary(string FileName, string Sha256, List<string> ActiveMods, List<string> KnownExpansions);
    private sealed record Report(DateTimeOffset GeneratedUtc, string AnalyzerVersion, string Scope,
        SaveSummary Source, SaveSummary Target, ModsSummary? SourceMods, ModsSummary? TargetMods,
        ModDiff? Mods, EmbeddedModDiff EmbeddedMods, ModSaveComparison? SourceSaveModComparison,
        ModSaveComparison? TargetSaveModComparison, LoadIdDiff LoadIds, List<MigrationDomainPolicy> ModeBPolicy,
        MigrationPreflightSummary Preflight, DefUsageDiff DefUsage, List<SectionRow> Sections, List<string> Warnings);
    private sealed record ModSaveComparison(int SaveMetaCount, int ConfigCount, bool LoadOrderEqual,
        List<string> MissingFromSave, List<string> MissingFromConfig, List<string> DuplicateInSave, List<string> DuplicateInConfig);
    private sealed record SingleReport(DateTimeOffset GeneratedUtc, string AnalyzerVersion, string Scope,
        SaveSummary Source, ModsSummary? SourceMods, ModSaveComparison? ModComparison, List<string> Warnings);

    private sealed class SaveSummary(string fileName, long sizeBytes, string sha256)
    {
        public string FileName { get; } = fileName;
        public long SizeBytes { get; } = sizeBytes;
        public string Sha256 { get; } = sha256;
        public string? Root { get; set; }
        public int MaxDepth { get; set; }
        public Dictionary<string, int> ElementCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> ClassCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> SectionCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<string>> SectionPaths { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<string>> ScalarSamples { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> IdFieldCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<string>> IdFieldSamples { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<VersionRow> VersionCandidates { get; } = [];
        public Dictionary<string, int> ReferencePrefixCounts { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> ReferenceSamples { get; } = [];
        public List<PayloadRow> Payloads { get; } = [];
        public List<string> SaveModIds { get; } = [];
        public List<string> SaveModSteamIds { get; } = [];
        public List<string> SaveModNames { get; } = [];
        public ScribeInventoryResult? ScribeInventory { get; set; }
        public FullXmlInventory.Manifest? FullXml { get; set; }
        public string? FullXmlArchiveFileName { get; set; }
    }

    private static void AppendScribeInventory(StringBuilder b, string title, ScribeInventoryResult? inventory)
    {
        b.AppendLine("### " + title);
        if (inventory is null)
        {
            b.AppendLine("- Scribe inventory unavailable.");
            return;
        }

        b.AppendLine("- Serialized Class nodes: " + inventory.SerializedObjectCount);
        b.AppendLine("- XML text nodes skipped at bounded capture limit: " + inventory.TruncatedTextNodeCount);
        foreach (var truncated in inventory.TruncatedTextNodes.Take(20))
            b.AppendLine("  - " + truncated.ElementName + " at " + truncated.Path + " (" + truncated.CapturedCharacters + "/" + truncated.CaptureLimitCharacters + " chars" + (truncated.PayloadCandidate ? ", payload" : "") + ")");
        b.AppendLine("- Candidate LoadID definitions: " + inventory.LoadIdDefinitionCount);
        b.AppendLine("- Complete record index archive: " + (inventory.IndexArchiveFileName ?? "not generated"));
        b.AppendLine("- Index format version: " + (inventory.IndexManifest?.FormatVersion ?? "—"));
        b.AppendLine("- Index manifest SHA-256: " + (inventory.IndexManifestSha256 ?? "—"));
        b.AppendLine("- Index archive integrity verified from disk: " + inventory.IndexArchiveVerified);
        b.AppendLine("- Index archive SHA-256: " + (inventory.IndexArchiveSha256 ?? "—"));
        if (inventory.ResourceProfile is { } profile)
        {
            b.AppendLine("- Analyzer elapsed: " + profile.ElapsedMilliseconds + " ms");
            b.AppendLine("- Process-lifetime peak working set: " + profile.ProcessPeakWorkingSetBytes + " bytes");
            b.AppendLine("- Peak sampled working set: " + profile.PeakSampledWorkingSetBytes + " bytes");
            b.AppendLine("- Peak sampled managed heap: " + profile.PeakSampledManagedHeapBytes + " bytes");
            b.AppendLine("- Peak temporary spool usage: " + profile.PeakTemporaryDiskBytes + " bytes across " + profile.PeakTemporaryFileCount + " files");
            b.AppendLine("- Resource samples: " + profile.MemorySampleCount);
            if (profile.StageSamples.Count > 0)
            {
                b.AppendLine();
                b.AppendLine("Resource profile by analysis stage (sampled):");
                b.AppendLine();
                b.AppendLine("| Stage | Elapsed ms | Working set bytes | Managed heap bytes | Temporary disk bytes | Files |");
                b.AppendLine("|---|---:|---:|---:|---:|---:|");
                foreach (var sample in profile.StageSamples)
                    b.AppendLine($"| {sample.Stage} | {sample.ElapsedMilliseconds} | {sample.WorkingSetBytes} | {sample.ManagedHeapBytes} | {sample.TemporaryDiskBytes} | {sample.TemporaryFileCount} |");
            }
            b.AppendLine("- Measurement limits: " + profile.MeasurementNotes);
        }
        b.AppendLine("- Index manifest entries: " + (inventory.IndexManifest?.Entries.Count ?? 0));
        foreach (var item in inventory.IndexRecordCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("  - " + item.Key + ": " + item.Value);
        b.AppendLine("- Candidate reference values: " + inventory.CandidateReferenceCount);
        b.AppendLine("- Unresolved reference candidates: " + inventory.UnresolvedReferenceCandidateCount);
        b.AppendLine("- Ambiguous reference candidates: " + inventory.AmbiguousReferenceCandidateCount);
        foreach (var item in inventory.ReferenceResolutionCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("- Reference resolution (" + item.Key + "): " + item.Value);
        b.AppendLine("- Duplicate LoadID candidates: " + inventory.DuplicateLoadIds.Count);
        b.AppendLine("- Candidate dependency edges with a Class owner: " + inventory.DependencyEdgeCandidateCount);
        b.AppendLine("- Dependency-edge samples retained in JSON: " + inventory.DependencyEdges.Count + " / " + inventory.DependencyEdgeRecordCount);
        b.AppendLine("- Structural Class containment samples retained in JSON: " + inventory.StructuralContainment.Count + " / " + inventory.StructuralContainmentCount);
        b.AppendLine("- Object samples retained in JSON: " + inventory.Objects.Count + " / " + inventory.ObjectRecordCount);
        b.AppendLine("- Reference candidate samples retained in JSON: " + inventory.ReferenceCandidates.Count + " / " + inventory.ReferenceCandidateRecordCount);
        b.AppendLine("- Def reference samples retained in JSON: " + inventory.DefReferenceCandidates.Count + " / " + inventory.DefReferenceCandidateCount);
        b.AppendLine("- Opaque Mod node samples retained in JSON: " + inventory.OpaqueNodes.Count + " / " + inventory.OpaqueNodeCount);
        b.AppendLine("- Structural containment is not proof of Scribe deep ownership.");
        b.AppendLine("- Migration data-domain candidates (path heuristic):");
        foreach (var item in inventory.MigrationDomainCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("  - " + item.Key + ": " + item.Value);
        b.AppendLine("- Object relationship candidates:");
        foreach (var item in inventory.ObjectRelationshipCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("  - " + item.Key + ": " + item.Value);
        b.AppendLine("- Object subsystem candidates:");
        foreach (var item in inventory.ObjectSubsystemCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("  - " + item.Key + ": " + item.Value);
        if (inventory.DependencyClosures.Count > 0)
        {
            b.AppendLine();
            b.AppendLine("Map-rooted candidate dependency closure (not runtime-verified):");
            b.AppendLine();
            b.AppendLine("| Map root | Reachable objects | Structural edges | Unique refs | Ambiguous refs | Unresolved refs | Incidental refs excluded | Repeated links |");
            b.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|");
            foreach (var item in inventory.DependencyClosures)
                b.AppendLine($"| {item.RootClassName} {item.RootLoadId ?? item.RootObjectPath} | {item.ReachableObjectCount} | {item.StructuralContainmentEdgeCount} | {item.UniqueReferenceEdgeCount} | {item.AmbiguousReferenceEdgeCount} | {item.UnresolvedReferenceEdgeCount} | {item.IncidentalReferenceCandidateCount} | {item.RepeatedNodeLinkCount} |");
        }
        if (inventory.Objects.Count > 0)
        {
            b.AppendLine();
            b.AppendLine("Sample serialized object nodes (first 25 in XML order):");
            b.AppendLine();
            b.AppendLine("| Class | Kind | Candidate LoadID | Parent Class | Relationship | Migration domain | Subsystem |");
            b.AppendLine("|---|---|---|---|---|---|---|");
            foreach (var item in inventory.Objects.Take(25))
                b.AppendLine($"| {item.ClassName} | {item.Kind} | {item.CandidateLoadId ?? "—"} | {item.ParentObjectClassName ?? "—"} | {item.ObjectRelationship} | {item.MigrationDomain} | {item.SubsystemCandidate} |");
        }
        b.AppendLine("- Serialized Def-name scalar candidates: " + inventory.DefReferenceCandidateCount);
        foreach (var item in inventory.DefTypeHintCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("  - " + item.Key + ": " + item.Value);
        if (inventory.DefNameCounts.Count > 0)
        {
            b.AppendLine();
            b.AppendLine("Most frequent serialized Def-name candidates (not DefDatabase validation):");
            b.AppendLine();
            b.AppendLine("| Value | Count |");
            b.AppendLine("|---|---:|");
            foreach (var item in inventory.DefNameCounts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Take(25))
                b.AppendLine($"| {item.Key} | {item.Value} |");
        }
        if (inventory.DefReferenceCandidates.Count > 0)
        {
            b.AppendLine();
            b.AppendLine("Sample owner-associated Def-name candidates:");
            b.AppendLine();
            b.AppendLine("| Owner class | Owner LoadID | Field | Value | Type hint |");
            b.AppendLine("|---|---|---|---|---|");
            foreach (var item in inventory.DefReferenceCandidates.Take(25))
                b.AppendLine($"| {item.OwnerClassName ?? "unowned"} | {item.OwnerLoadId ?? "no indexed LoadID"} | {item.FieldName} | {item.DefName} | {item.DefTypeHint} |");
        }
        foreach (var item in inventory.ReferenceEvidenceCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine("- Reference evidence: " + item.Key + ": " + item.Value);
        b.AppendLine("- Reference candidates without a Class owner: " + inventory.UnownedReferenceCandidateCount);
        b.AppendLine("- Ambiguous unqualified Class nodes: " + inventory.AmbiguousClassCounts.Values.Sum());
        b.AppendLine("- Opaque Mod XML nodes: " + inventory.OpaqueNodes.Count);
        if (!string.IsNullOrWhiteSpace(inventory.OpaqueArchiveFileName))
            b.AppendLine("- Opaque XML archive: " + inventory.OpaqueArchiveFileName);
        b.AppendLine();

        if (inventory.DependencyScopeCounts.Count > 0 || inventory.DependencySeverityCounts.Count > 0)
        {
            b.AppendLine("Static dependency candidate summary (heuristic, not runtime-confirmed):");
            b.AppendLine();
            b.AppendLine("| Category | Candidate edges |");
            b.AppendLine("|---|---:|");
            foreach (var item in inventory.DependencyGroupCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                b.AppendLine($"| Group: {item.Key} | {item.Value} |");
            foreach (var item in inventory.DependencyScopeCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                b.AppendLine($"| Scope: {item.Key} | {item.Value} |");
            foreach (var item in inventory.DependencySeverityCounts.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                b.AppendLine($"| Potential impact: {item.Key} | {item.Value} |");
            b.AppendLine();
        }

        if (inventory.AmbiguousClassCounts.Count > 0)
        {
            b.AppendLine("Unqualified Class names (ambiguous core-vs-Mod identity; not copied as Mod sidecars):");
            foreach (var item in inventory.AmbiguousClassCounts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Take(15))
                b.AppendLine("- " + item.Key + ": " + item.Value);
            b.AppendLine();
        }

        if (inventory.DependencyEdges.Count > 0)
        {
            b.AppendLine("Sample owner-associated dependency candidates:");
            b.AppendLine();
            b.AppendLine("| Owner class | Source subsystem | Field | Target namespace | Target LoadID | Unique target node | Dependency group | Potential impact | Scope | Evidence | Resolution |");
            b.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var edge in inventory.DependencyEdges.Take(25))
                b.AppendLine($"| {edge.SourceClassName ?? "unknown"} | {edge.SourceSubsystemCandidate} | {edge.FieldName} | {edge.TargetNamespace} | {edge.TargetLoadId} | {edge.TargetResolved} ({edge.TargetDefinitionCount}){(edge.TargetObjectPath is null ? string.Empty : " → " + edge.TargetObjectPath)} | {edge.DependencyGroup} | {edge.Severity} | {edge.MigrationScope} | {edge.FieldEvidence} | {edge.ResolutionStatus} |");
            b.AppendLine();
        }

        b.AppendLine("| Object kind | Count |");
        b.AppendLine("|---|---:|");
        foreach (var item in inventory.ObjectKindCounts.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            b.AppendLine($"| {item.Key} | {item.Value} |");
        b.AppendLine();

        if (inventory.DuplicateLoadIds.Count > 0)
        {
            b.AppendLine("Duplicate LoadID candidates:");
            foreach (var item in inventory.DuplicateLoadIds.Take(20))
                b.AppendLine("- " + item.LoadId + " (" + item.DefinitionCount + " definitions)");
            b.AppendLine();
        }

        if (inventory.CompressedPayloads.Count > 0)
        {
            b.AppendLine("| Payload | Status | Format / shape candidate | Decoded bytes | Expected cells | Thing-map cells | Non-zero Thing-map cells | Map-size match |");
            b.AppendLine("|---|---|---|---:|---:|---:|---:|---|");
            foreach (var item in inventory.CompressedPayloads)
                b.AppendLine($"| {item.ElementName} | {item.Status} | {item.Format} | {item.DecodedBytes} | {item.ExpectedCellCount?.ToString() ?? "—"} | {item.DecodedCellCount?.ToString() ?? "—"} | {item.NonZeroCellCount?.ToString() ?? "—"} | {item.LengthMatchesMapSize?.ToString() ?? "—"} |");
            b.AppendLine();
        }

        if (inventory.OpaqueNodes.Count > 0)
        {
            b.AppendLine("Opaque Mod XML archive entries (first 20):");
            foreach (var item in inventory.OpaqueNodes.Take(20))
                b.AppendLine("- " + item.ClassName + " — " + item.FileName + " (SHA-256 " + item.Sha256 + ")");
            b.AppendLine();
        }

        foreach (var warning in inventory.Warnings)
            b.AppendLine("- " + warning);
        b.AppendLine();
    }
}