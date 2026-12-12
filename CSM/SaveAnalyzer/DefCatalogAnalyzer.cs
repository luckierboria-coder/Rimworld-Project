using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace CSM.SaveAnalyzer;

internal sealed record DefCatalogInspectionResult(
    string SaveSha256,
    string ModsConfigSha256,
    string IndexArchiveSha256,
    string? GameVersion,
    int EmbeddedModCount,
    int ConfigActiveModCount,
    bool SaveLoadOrderMatchesConfig,
    List<string> MissingFromSave,
    List<string> MissingFromConfig,
    List<string> DuplicateInSave,
    List<string> DuplicateInConfig,
    int DiscoveredModRootCount,
    int MatchedActivePackageRootCount,
    int MissingActivePackageRootCount,
    int AmbiguousActivePackageRootCount,
    bool SourceCatalogComplete,
    bool PatchInventoryComplete,
    bool PatchEffectsApplied,
    bool PatchEffectsSimulated,
    bool PatchSimulationComplete,
    int AppliedPatchOperationCount,
    int FailedPatchOperationCount,
    int UnsupportedPatchOperationCount,
    int SkippedPatchOperationCount,
    int EffectiveDefDefinitionCount,
    int EffectiveUniqueDefNameCount,
    int EffectiveDuplicateDefNameGroupCount,
    int DefFileCount,
    int DefDefinitionCount,
    int UniqueDefNameCount,
    int DuplicateDefNameGroupCount,
    int PatchFileCount,
    int PatchOperationCount,
    int CandidateCount,
    int UniquePrePatchCandidateCount,
    int DuplicateCandidateCount,
    int MissingCandidateCount,
    int TypeHintMismatchCount,
    int UniquePostPatchCandidateCount,
    int DuplicatePostPatchCandidateCount,
    int MissingPostPatchCandidateCount,
    int InactiveSourceCandidateCount,
    int PatchAffectedCandidateCount,
    int ModCoveragePackageRecordCount,
    int DuplicateDiscoveredPackageIdCount,
    int ActivePackagesWithoutDefSourcesCount,
    int ActiveAssemblyDllFileCount,
    int AssemblyCatalogMatchedDllCount,
    int AssemblyCatalogUnmatchedDllCount,
    int AssemblyCatalogExpectedAssemblyCount,
    int AssemblyCatalogExpectedAssembliesMissingFromRootCount,
    int AssemblyCatalogCount,
    bool AssemblyCatalogComplete,
    string IndexArchivePath,
    string DefinitionsPath,
    string PatchOperationsPath,
    string EffectiveDefinitionsPath,
    string EffectiveDefinitionsXmlPath,
    string PatchEffectsPath,
    string ResolutionsPath,
    string PostPatchResolutionsPath,
    string ModCoveragePath,
    string IssuesPath,
    string ManifestPath,
    string MarkdownPath);

internal static partial class DefCatalogAnalyzer
{
    private sealed record ModRoot(string PackageId, string? ModName, string Path, string AboutSha256);
    private sealed record ContentFolder(string RelativePath, string FullPath);
    private sealed record DefDefinition(
        string? DefName,
        string? DefinitionName,
        string DefType,
        string PackageId,
        string? ModName,
        int PackageOrder,
        string SourceFile,
        string SourceFileSha256,
        string LoadFolder,
        bool IsAbstract,
        string? ParentName);
    private sealed record EffectiveDefCandidate(
        string? DefName,
        string? DefinitionName,
        string DefType,
        string? PackageId,
        string? ModName,
        int? PackageOrder,
        string? SourceFile,
        string? SourceFileSha256,
        string? LoadFolder,
        bool IsAbstract,
        string? ParentName,
        List<JsonElement> PatchHistory,
        string EffectiveXmlSha256);
    private sealed record PatchOperation(
        string OperationClass,
        string? XPath,
        List<string> ConditionModNames,
        bool HasValue,
        int NestedOperationCount,
        string PackageId,
        string? ModName,
        int PackageOrder,
        string SourceFile,
        string SourceFileSha256,
        string LoadFolder,
        string OperationPath,
        string ApplicationStatus);

    public static DefCatalogInspectionResult Run(
        string saveSha256,
        string modsConfigSha256,
        IReadOnlyList<string> embeddedModIds,
        IReadOnlyList<string> activeModIds,
        IReadOnlyList<string> modsRoots,
        string? gameVersion,
        string indexArchivePath,
        string indexArchiveSha256,
        bool indexArchiveVerified,
        int expectedCandidateCount,
        string outputPrefix,
        IReadOnlyList<string>? assemblyCatalogPaths = null)
    {
        if (!indexArchiveVerified)
            throw new InvalidDataException("The Scribe index archive was not verified; Def correlation cannot proceed.");
        var fullIndexPath = Path.GetFullPath(indexArchivePath);
        if (!File.Exists(fullIndexPath))
            throw new FileNotFoundException("Scribe index archive not found.", fullIndexPath);
        var actualIndexSha = HashFile(fullIndexPath);
        if (!actualIndexSha.Equals(indexArchiveSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Scribe index archive SHA-256 changed before Def catalog analysis.");

        var prefix = Path.GetFullPath(outputPrefix);
        var outputDirectory = Path.GetDirectoryName(prefix);
        if (!string.IsNullOrWhiteSpace(outputDirectory))
            Directory.CreateDirectory(outputDirectory);

        var definitionsPath = prefix + ".defs.jsonl";
        var patchOperationsPath = prefix + ".patches.jsonl";
        var resolutionsPath = prefix + ".def-references.jsonl";
        var postPatchResolutionsPath = prefix + ".postpatch-def-references.jsonl";
        var issuesPath = prefix + ".issues.jsonl";
        var manifestPath = prefix + ".manifest.json";
        var markdownPath = prefix + ".md";

        var issues = new List<object>();
        var sourceCatalogComplete = true;
        var patchInventoryComplete = true;
        var discoveredRoots = DiscoverModRoots(modsRoots, issues, ref sourceCatalogComplete);
        var rootsByPackage = discoveredRoots
            .GroupBy(root => root.PackageId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderBy(root => root.Path, StringComparer.OrdinalIgnoreCase).ToList(),
                StringComparer.OrdinalIgnoreCase);

        var duplicateInSave = FindDuplicates(embeddedModIds);
        var duplicateInConfig = FindDuplicates(activeModIds);
        var saveSet = new HashSet<string>(embeddedModIds, StringComparer.OrdinalIgnoreCase);
        var configSet = new HashSet<string>(activeModIds, StringComparer.OrdinalIgnoreCase);
        var missingFromSave = configSet.Except(saveSet, StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
        var missingFromConfig = saveSet.Except(configSet, StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
        var loadOrderMatches = embeddedModIds.SequenceEqual(activeModIds, StringComparer.OrdinalIgnoreCase) &&
            duplicateInSave.Count == 0 && duplicateInConfig.Count == 0;
        if (!loadOrderMatches)
        {
            issues.Add(new
            {
                status = "save-mod-list-does-not-match-modsconfig",
                embeddedModCount = embeddedModIds.Count,
                configActiveModCount = activeModIds.Count,
                missingFromSave,
                missingFromConfig,
                duplicateInSave,
                duplicateInConfig
            });
        }

        var definitionsByName = new Dictionary<string, List<DefDefinition>>(StringComparer.Ordinal);
        var matchedRoots = 0;
        var missingRoots = 0;
        var ambiguousRoots = 0;
        var defFileCount = 0;
        var definitionCount = 0;
        var patchFileCount = 0;
        var patchOperationCount = 0;
        var activeSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var activeContentFolders = new List<(ModRoot Root, ContentFolder Folder, int PackageOrder)>();

        using (var definitionsWriter = new StreamWriter(definitionsPath, false, new UTF8Encoding(false)))
        using (var patchesWriter = new StreamWriter(patchOperationsPath, false, new UTF8Encoding(false)))
        {
            for (var packageOrder = 0; packageOrder < activeModIds.Count; packageOrder++)
            {
                var packageId = activeModIds[packageOrder].Trim();
                if (packageId.Length == 0)
                    continue;
                if (!activeSeen.Add(packageId))
                {
                    sourceCatalogComplete = false;
                    issues.Add(new { status = "duplicate-active-package-id", packageId, packageOrder });
                    continue;
                }

                if (!rootsByPackage.TryGetValue(packageId, out var rootCandidates) || rootCandidates.Count == 0)
                {
                    missingRoots++;
                    sourceCatalogComplete = false;
                    issues.Add(new { status = "active-package-root-missing", packageId, packageOrder });
                    continue;
                }
                if (rootCandidates.Count > 1)
                {
                    ambiguousRoots++;
                    sourceCatalogComplete = false;
                    issues.Add(new
                    {
                        status = "active-package-root-ambiguous",
                        packageId,
                        packageOrder,
                        candidateRoots = rootCandidates.Select(root => root.Path).ToList()
                    });
                    continue;
                }

                matchedRoots++;
                var root = rootCandidates[0];
                var contentFolders = ResolveContentFolders(root, gameVersion, issues, ref sourceCatalogComplete);
                foreach (var folder in contentFolders)
                {
                    activeContentFolders.Add((root, folder, packageOrder));
                    var defsDirectory = Path.Combine(folder.FullPath, "Defs");
                    if (Directory.Exists(defsDirectory))
                    {
                        foreach (var file in Directory.EnumerateFiles(defsDirectory, "*.xml", SearchOption.AllDirectories)
                                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                        {
                            defFileCount++;
                            try
                            {
                                ScanDefFile(file, root, folder, packageOrder, definitionsWriter,
                                    definitionsByName, ref definitionCount);
                            }
                            catch (Exception ex)
                            {
                                sourceCatalogComplete = false;
                                issues.Add(new
                                {
                                    status = "def-xml-unreadable",
                                    packageId,
                                    packageOrder,
                                    sourceFile = Path.GetRelativePath(root.Path, file).Replace('\\', '/'),
                                    exceptionType = ex.GetType().FullName,
                                    message = ex.Message
                                });
                            }
                        }
                    }

                    var patchesDirectory = Path.Combine(folder.FullPath, "Patches");
                    if (Directory.Exists(patchesDirectory))
                    {
                        foreach (var file in Directory.EnumerateFiles(patchesDirectory, "*.xml", SearchOption.AllDirectories)
                                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                        {
                            patchFileCount++;
                            try
                            {
                                patchOperationCount += ScanPatchFile(file, root, folder, packageOrder, patchesWriter);
                            }
                            catch (Exception ex)
                            {
                                patchInventoryComplete = false;
                                issues.Add(new
                                {
                                    status = "patch-xml-unreadable",
                                    packageId,
                                    packageOrder,
                                    sourceFile = Path.GetRelativePath(root.Path, file).Replace('\\', '/'),
                                    exceptionType = ex.GetType().FullName,
                                    message = ex.Message
                                });
                            }
                        }
                    }
                }
            }
        }

        var modCoverage = AnalyzeModCoverage(
            discoveredRoots, embeddedModIds, activeModIds, loadOrderMatches, activeContentFolders,
            assemblyCatalogPaths ?? [], prefix, issues);
        var patchSimulation = SimulatePatchOperations(activeContentFolders, discoveredRoots, sourceCatalogComplete, prefix);
        issues.AddRange(patchSimulation.Issues);

        var duplicateDefNameGroupCount = definitionsByName.Values.Count(items => items.Count > 1);
        var uniqueDefNameCount = definitionsByName.Count;
        var uniqueCandidateCount = 0;
        var duplicateCandidateCount = 0;
        var missingCandidateCount = 0;
        var typeHintMismatchCount = 0;
        var candidateCount = 0;
        var candidateDefNames = new HashSet<string>(StringComparer.Ordinal);

        using (var archiveStream = new FileStream(fullIndexPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read))
        {
            var candidateEntry = archive.GetEntry("def-reference-candidates.jsonl")
                ?? throw new InvalidDataException("Scribe index archive is missing def-reference-candidates.jsonl.");
            using var candidateStream = candidateEntry.Open();
            using var candidateReader = new StreamReader(candidateStream, Encoding.UTF8, true);
            using var resolutionsWriter = new StreamWriter(resolutionsPath, false, new UTF8Encoding(false));

            string? line;
            while ((line = candidateReader.ReadLine()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                var candidate = JsonSerializer.Deserialize<DefReferenceCandidateRecord>(line)
                    ?? throw new InvalidDataException("A Def-reference candidate record could not be deserialized.");
                candidateCount++;
                candidateDefNames.Add(candidate.DefName);

                definitionsByName.TryGetValue(candidate.DefName, out var matches);
                matches ??= [];
                var typeHint = ExtractDefTypeHint(candidate.DefTypeHint);
                var typeHintMatchCount = typeHint is null
                    ? 0
                    : matches.Count(definition => definition.DefType.Equals(typeHint, StringComparison.OrdinalIgnoreCase));

                string resolutionStatus;
                if (matches.Count == 0)
                {
                    missingCandidateCount++;
                    resolutionStatus = sourceCatalogComplete
                        ? "not-found-in-prepatch-def-catalog"
                        : "not-found-in-incomplete-prepatch-def-catalog";
                }
                else if (matches.Count > 1)
                {
                    duplicateCandidateCount++;
                    resolutionStatus = "ambiguous-multiple-prepatch-definitions";
                }
                else if (!string.IsNullOrWhiteSpace(typeHint) &&
                         !matches[0].DefType.Equals(typeHint, StringComparison.OrdinalIgnoreCase))
                {
                    typeHintMismatchCount++;
                    resolutionStatus = "unique-name-match-field-type-hint-mismatch";
                }
                else if (typeHint is not null)
                {
                    uniqueCandidateCount++;
                    resolutionStatus = sourceCatalogComplete
                        ? "unique-name-and-field-type-hint-match-candidate"
                        : "unique-match-in-incomplete-prepatch-def-catalog";
                }
                else
                {
                    uniqueCandidateCount++;
                    resolutionStatus = sourceCatalogComplete
                        ? "unique-name-match-type-unverified"
                        : "unique-match-in-incomplete-prepatch-def-catalog";
                }

                var patchEffectStatus = patchFileCount > 0
                    ? "patch-effects-not-applied"
                    : "no-patch-files-found-in-scanned-active-content-folders";
                resolutionsWriter.WriteLine(JsonSerializer.Serialize(new
                {
                    recordType = "def-reference-resolution-candidate",
                    defName = candidate.DefName,
                    fieldName = candidate.FieldName,
                    fieldNameTypeHint = candidate.DefTypeHint,
                    normalizedTypeHint = typeHint,
                    serializedPath = candidate.Path,
                    ownerClassName = candidate.OwnerClassName,
                    ownerKind = candidate.OwnerKind,
                    ownerPath = candidate.OwnerPath,
                    ownerLoadId = candidate.OwnerLoadId,
                    evidence = candidate.Evidence,
                    resolutionStatus,
                    matchCount = matches.Count,
                    typeHintMatchCount,
                    matches = matches.Select(definition => new
                    {
                        defName = definition.DefName,
                        defType = definition.DefType,
                        packageId = definition.PackageId,
                        packageOrder = definition.PackageOrder,
                        sourceFile = definition.SourceFile,
                        sourceFileSha256 = definition.SourceFileSha256,
                        loadFolder = definition.LoadFolder,
                        isAbstract = definition.IsAbstract,
                        parentName = definition.ParentName
                    }).ToList(),
                    sourceCatalogComplete,
                    saveLoadOrderMatchesConfig = loadOrderMatches,
                    patchEffectStatus,
                    runtimeResolutionStatus = "not-runtime-verified",
                    evidenceStatus = "serialized-scalar-and-field-name-candidate-only"
                }));
            }
        }

        if (candidateCount != expectedCandidateCount)
            throw new InvalidDataException("Def-reference archive record count changed: expected " +
                expectedCandidateCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", read " +
                candidateCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");

        var inactiveDefinitionsByName = new Dictionary<string, List<DefDefinition>>(StringComparer.Ordinal);
        var activePackageSet = new HashSet<string>(activeModIds, StringComparer.OrdinalIgnoreCase);
        var inactiveSourceCatalogComplete = true;
        var inactiveDefinitionCount = 0;
        using (var inactiveSink = new StreamWriter(Stream.Null, new UTF8Encoding(false)))
        {
            foreach (var inactiveRoot in discoveredRoots.Where(root => !activePackageSet.Contains(root.PackageId)))
            {
                var inactiveFolders = ResolveContentFolders(inactiveRoot, gameVersion, issues,
                    ref inactiveSourceCatalogComplete);
                foreach (var folder in inactiveFolders)
                {
                    var defsDirectory = Path.Combine(folder.FullPath, "Defs");
                    if (!Directory.Exists(defsDirectory))
                        continue;
                    foreach (var file in Directory.EnumerateFiles(defsDirectory, "*.xml", SearchOption.AllDirectories)
                                 .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                    {
                        try
                        {
                            ScanDefFile(file, inactiveRoot, folder, -1, inactiveSink,
                                inactiveDefinitionsByName, ref inactiveDefinitionCount, candidateDefNames);
                        }
                        catch (Exception ex)
                        {
                            inactiveSourceCatalogComplete = false;
                            issues.Add(new
                            {
                                status = "inactive-def-source-unreadable",
                                packageId = inactiveRoot.PackageId,
                                sourceFile = Path.GetRelativePath(inactiveRoot.Path, file).Replace('\\', '/'),
                                exceptionType = ex.GetType().FullName,
                                message = ex.Message
                            });
                        }
                    }
                }
            }
        }

        var effectiveDefinitionsByName = ReadEffectiveDefinitionsByName(patchSimulation.EffectiveDefinitionsPath);
        var uniquePostPatchCandidateCount = 0;
        var duplicatePostPatchCandidateCount = 0;
        var missingPostPatchCandidateCount = 0;
        var inactiveSourceCandidateCount = 0;
        var patchAffectedCandidateCount = 0;
        using (var archiveStream = new FileStream(fullIndexPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read))
        {
            var candidateEntry = archive.GetEntry("def-reference-candidates.jsonl")
                ?? throw new InvalidDataException("Scribe index archive is missing def-reference-candidates.jsonl.");
            using var candidateStream = candidateEntry.Open();
            using var candidateReader = new StreamReader(candidateStream, Encoding.UTF8, true);
            using var postPatchWriter = new StreamWriter(postPatchResolutionsPath, false, new UTF8Encoding(false));

            string? line;
            while ((line = candidateReader.ReadLine()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                var candidate = JsonSerializer.Deserialize<DefReferenceCandidateRecord>(line)
                    ?? throw new InvalidDataException("A Def-reference candidate record could not be deserialized.");
                definitionsByName.TryGetValue(candidate.DefName, out var preMatches);
                preMatches ??= [];
                effectiveDefinitionsByName.TryGetValue(candidate.DefName, out var postMatches);
                postMatches ??= [];
                inactiveDefinitionsByName.TryGetValue(candidate.DefName, out var inactiveMatches);
                inactiveMatches ??= [];

                var typeHint = ExtractDefTypeHint(candidate.DefTypeHint);
                var preTypeHintMatchCount = typeHint is null ? 0 :
                    preMatches.Count(definition => definition.DefType.Equals(typeHint, StringComparison.OrdinalIgnoreCase));
                var postTypeHintMatchCount = typeHint is null ? 0 :
                    postMatches.Count(definition => definition.DefType.Equals(typeHint, StringComparison.OrdinalIgnoreCase));
                var postPatchCatalogComplete = sourceCatalogComplete && patchSimulation.Complete;
                var patchAffected = postMatches.Any(definition => definition.PatchHistory.Count > 0) ||
                    (postMatches.Count == 0 && preMatches.Count > 0 && postPatchCatalogComplete);

                string prePatchResolutionStatus;
                if (preMatches.Count == 0)
                    prePatchResolutionStatus = sourceCatalogComplete
                        ? "not-found-in-prepatch-def-catalog" : "not-found-in-incomplete-prepatch-def-catalog";
                else if (preMatches.Count > 1)
                    prePatchResolutionStatus = "ambiguous-multiple-prepatch-definitions";
                else if (typeHint is not null && !preMatches[0].DefType.Equals(typeHint, StringComparison.OrdinalIgnoreCase))
                    prePatchResolutionStatus = "unique-name-match-field-type-hint-mismatch";
                else if (typeHint is not null)
                    prePatchResolutionStatus = sourceCatalogComplete
                        ? "unique-name-and-field-type-hint-match-candidate" : "unique-match-in-incomplete-prepatch-def-catalog";
                else
                    prePatchResolutionStatus = sourceCatalogComplete
                        ? "unique-name-match-type-unverified" : "unique-match-in-incomplete-prepatch-def-catalog";

                string postPatchResolutionStatus;
                if (postMatches.Count == 0)
                {
                    missingPostPatchCandidateCount++;
                    if (preMatches.Count > 0 && postPatchCatalogComplete)
                        postPatchResolutionStatus = "removed-or-replaced-by-patch";
                    else if (inactiveMatches.Count > 0)
                    {
                        inactiveSourceCandidateCount++;
                        postPatchResolutionStatus = postPatchCatalogComplete && inactiveSourceCatalogComplete
                            ? "inactive-source-only-candidate"
                            : "inactive-source-candidate-catalog-incomplete";
                    }
                    else if (!postPatchCatalogComplete)
                        postPatchResolutionStatus = "not-found-in-incomplete-postpatch-def-catalog";
                    else if (!inactiveSourceCatalogComplete)
                        postPatchResolutionStatus = "not-found-active-defs-inactive-source-catalog-incomplete";
                    else
                        postPatchResolutionStatus = "not-found-in-postpatch-and-inactive-source-catalog";
                }
                else if (postMatches.Count > 1)
                {
                    duplicatePostPatchCandidateCount++;
                    postPatchResolutionStatus = postPatchCatalogComplete
                        ? "ambiguous-multiple-postpatch-definitions"
                        : "ambiguous-matches-in-incomplete-postpatch-def-catalog";
                }
                else if (!postPatchCatalogComplete)
                {
                    postPatchResolutionStatus = "candidate-match-in-incomplete-postpatch-def-catalog";
                }
                else if (typeHint is not null &&
                         !postMatches[0].DefType.Equals(typeHint, StringComparison.OrdinalIgnoreCase))
                {
                    uniquePostPatchCandidateCount++;
                    postPatchResolutionStatus = "unique-name-match-field-type-hint-mismatch-postpatch";
                }
                else if (typeHint is not null)
                {
                    uniquePostPatchCandidateCount++;
                    postPatchResolutionStatus = "unique-name-and-field-type-hint-match-postpatch-candidate";
                }
                else
                {
                    uniquePostPatchCandidateCount++;
                    postPatchResolutionStatus = "unique-name-match-type-unverified-postpatch-candidate";
                }

                if (patchAffected)
                    patchAffectedCandidateCount++;

                postPatchWriter.WriteLine(JsonSerializer.Serialize(new
                {
                    recordType = "postpatch-def-reference-resolution-candidate",
                    defName = candidate.DefName,
                    fieldName = candidate.FieldName,
                    fieldNameTypeHint = candidate.DefTypeHint,
                    normalizedTypeHint = typeHint,
                    serializedPath = candidate.Path,
                    ownerClassName = candidate.OwnerClassName,
                    ownerKind = candidate.OwnerKind,
                    ownerPath = candidate.OwnerPath,
                    ownerLoadId = candidate.OwnerLoadId,
                    evidence = candidate.Evidence,
                    prePatchResolutionStatus,
                    prePatchMatchCount = preMatches.Count,
                    postPatchResolutionStatus,
                    postPatchMatchCount = postMatches.Count,
                    postPatchTypeHintMatchCount = postTypeHintMatchCount,
                    postPatchMatches = postMatches.Select(definition => new
                    {
                        defName = definition.DefName,
                        definitionName = definition.DefinitionName,
                        defType = definition.DefType,
                        packageId = definition.PackageId,
                        modName = definition.ModName,
                        packageOrder = definition.PackageOrder,
                        sourceFile = definition.SourceFile,
                        sourceFileSha256 = definition.SourceFileSha256,
                        loadFolder = definition.LoadFolder,
                        isAbstract = definition.IsAbstract,
                        parentName = definition.ParentName,
                        patchHistory = definition.PatchHistory,
                        effectiveXmlSha256 = definition.EffectiveXmlSha256
                    }).ToList(),
                    inactiveSourceMatchCount = inactiveMatches.Count,
                    inactiveSourceMatches = inactiveMatches.Select(definition => new
                    {
                        defName = definition.DefName,
                        definitionName = definition.DefinitionName,
                        defType = definition.DefType,
                        packageId = definition.PackageId,
                        modName = definition.ModName,
                        sourceFile = definition.SourceFile,
                        sourceFileSha256 = definition.SourceFileSha256,
                        loadFolder = definition.LoadFolder,
                        isAbstract = definition.IsAbstract,
                        parentName = definition.ParentName
                    }).ToList(),
                    sourceCatalogComplete,
                    patchSimulationComplete = patchSimulation.Complete,
                    inactiveSourceCatalogComplete,
                    inactiveSourceScope = "supplied-mod-roots-only",
                    postPatchCatalogComplete,
                    patchAffected,
                    runtimeResolutionStatus = "not-runtime-verified",
                    evidenceStatus = "post-patch-static-xml-candidate-not-runtime-defdatabase"
                }));
            }
        }

        using (var issuesWriter = new StreamWriter(issuesPath, false, new UTF8Encoding(false)))
        {
            foreach (var issue in issues)
                issuesWriter.WriteLine(JsonSerializer.Serialize(issue));
        }

        static (long Bytes, string Sha256) Evidence(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream.Length, Convert.ToHexString(SHA256.HashData(stream)));
        }

        var definitionsEvidence = Evidence(definitionsPath);
        var patchesEvidence = Evidence(patchOperationsPath);
        var resolutionsEvidence = Evidence(resolutionsPath);
        var postPatchResolutionsEvidence = Evidence(postPatchResolutionsPath);
        var modCoverageEvidence = Evidence(modCoverage.Path);
        var issuesEvidence = Evidence(issuesPath);
        var effectiveDefinitionsEvidence = Evidence(patchSimulation.EffectiveDefinitionsPath);
        var effectiveDefinitionsXmlEvidence = Evidence(patchSimulation.EffectiveDefinitionsXmlPath);
        var patchEffectsEvidence = Evidence(patchSimulation.PatchEffectsPath);
        var manifest = new
        {
            schemaVersion = 1,
            generatedUtc = DateTimeOffset.UtcNow,
            analyzerVersion = "0.4.0-alpha",
            saveSha256,
            modsConfigSha256,
            indexArchivePath = fullIndexPath,
            indexArchiveSha256 = actualIndexSha,
            gameVersion,
            embeddedModCount = embeddedModIds.Count,
            configActiveModCount = activeModIds.Count,
            saveLoadOrderMatchesConfig = loadOrderMatches,
            missingFromSave,
            missingFromConfig,
            duplicateInSave,
            duplicateInConfig,
            discoveredModRootCount = discoveredRoots.Count,
            matchedActivePackageRootCount = matchedRoots,
            missingActivePackageRootCount = missingRoots,
            ambiguousActivePackageRootCount = ambiguousRoots,
            sourceCatalogComplete,
            patchInventoryComplete,
            patchEffectsApplied = false,
            patchEffectsSimulated = patchSimulation.SimulatedAny,
            patchSimulationComplete = patchSimulation.Complete,
            appliedPatchOperationCount = patchSimulation.AppliedCount,
            failedPatchOperationCount = patchSimulation.FailedCount,
            unsupportedPatchOperationCount = patchSimulation.UnsupportedCount,
            skippedPatchOperationCount = patchSimulation.SkippedCount,
            effectiveDefDefinitionCount = patchSimulation.EffectiveDefinitionCount,
            effectiveUniqueDefNameCount = patchSimulation.EffectiveUniqueDefNameCount,
            effectiveDuplicateDefNameGroupCount = patchSimulation.EffectiveDuplicateDefNameGroupCount,
            effectiveDefDatabaseVerified = false,
            defFileCount,
            defDefinitionCount = definitionCount,
            uniqueDefNameCount,
            duplicateDefNameGroupCount,
            patchFileCount,
            patchOperationCount,
            candidateCount,
            uniquePrePatchCandidateCount = uniqueCandidateCount,
            duplicateCandidateCount,
            missingCandidateCount,
            typeHintMismatchCount,
            uniquePostPatchCandidateCount,
            duplicatePostPatchCandidateCount,
            missingPostPatchCandidateCount,
            inactiveSourceCandidateCount,
            patchAffectedCandidateCount,
            modCoveragePackageRecordCount = modCoverage.PackageRecordCount,
            duplicateDiscoveredPackageIdCount = modCoverage.DuplicatePackageIdCount,
            activePackagesWithoutDefSourcesCount = modCoverage.ActivePackagesWithoutDefSourcesCount,
            activeAssemblyDllFileCount = modCoverage.ActiveAssemblyDllFileCount,
            assemblyCatalogMatchedDllCount = modCoverage.AssemblyCatalogMatchedDllCount,
            assemblyCatalogUnmatchedDllCount = modCoverage.AssemblyCatalogUnmatchedDllCount,
            assemblyCatalogExpectedAssemblyCount = modCoverage.AssemblyCatalogExpectedAssemblyCount,
            assemblyCatalogExpectedAssembliesMissingFromRootCount = modCoverage.AssemblyCatalogExpectedAssembliesMissingFromRootCount,
            assemblyCatalogCount = modCoverage.AssemblyCatalogCount,
            assemblyCatalogComplete = modCoverage.AssemblyCatalogComplete,
            assemblyCatalogSha256 = modCoverage.AssemblyCatalogSha256,
            inactiveSourceCatalogComplete,
            inactiveSourceScope = "supplied-mod-roots-only",
            records = new
            {
                definitions = new { fileName = Path.GetFileName(definitionsPath), bytes = definitionsEvidence.Bytes, sha256 = definitionsEvidence.Sha256, recordCount = definitionCount },
                patchOperations = new { fileName = Path.GetFileName(patchOperationsPath), bytes = patchesEvidence.Bytes, sha256 = patchesEvidence.Sha256, recordCount = patchOperationCount },
                effectiveDefinitions = new { fileName = Path.GetFileName(patchSimulation.EffectiveDefinitionsPath), bytes = effectiveDefinitionsEvidence.Bytes, sha256 = effectiveDefinitionsEvidence.Sha256, recordCount = patchSimulation.EffectiveDefinitionCount },
                effectiveDefinitionsXml = new { fileName = Path.GetFileName(patchSimulation.EffectiveDefinitionsXmlPath), bytes = effectiveDefinitionsXmlEvidence.Bytes, sha256 = effectiveDefinitionsXmlEvidence.Sha256 },
                patchEffects = new { fileName = Path.GetFileName(patchSimulation.PatchEffectsPath), bytes = patchEffectsEvidence.Bytes, sha256 = patchEffectsEvidence.Sha256, recordCount = patchSimulation.AppliedCount + patchSimulation.FailedCount + patchSimulation.UnsupportedCount + patchSimulation.SkippedCount },
                defReferences = new { fileName = Path.GetFileName(resolutionsPath), bytes = resolutionsEvidence.Bytes, sha256 = resolutionsEvidence.Sha256, recordCount = candidateCount },
                postPatchDefReferences = new { fileName = Path.GetFileName(postPatchResolutionsPath), bytes = postPatchResolutionsEvidence.Bytes, sha256 = postPatchResolutionsEvidence.Sha256, recordCount = candidateCount },
                modCoverage = new { fileName = Path.GetFileName(modCoverage.Path), bytes = modCoverageEvidence.Bytes, sha256 = modCoverageEvidence.Sha256, recordCount = modCoverage.PackageRecordCount },
                issues = new { fileName = Path.GetFileName(issuesPath), bytes = issuesEvidence.Bytes, sha256 = issuesEvidence.Sha256, recordCount = issues.Count }
            },
            evidenceLimitations = new[]
            {
                "The source catalog contains direct XML Def declarations from the supplied active Mod roots; it is not the runtime DefDatabase.",
                "ModsConfig load order is preserved and compared with the save's embedded meta/modIds list. Missing or ambiguous package roots make the source catalog incomplete.",
                "loadFolders.xml content is selected only when an explicit game version is supplied; version-folder selection is not guessed.",
                "The C.2.1–C.2.2 safe PatchOperation subset is simulated against an in-memory aggregate Def XML document; source files are never modified and this is not game-runtime patch execution.",
                "Sequence, Conditional, Test and Mod-display-name FindMod are simulated; unsupported operations, unknown Mod identities, MayRequire and custom patch operations remain unresolved. Simulation stops after an unsupported operation because its possible effects could invalidate later results.",
                "An incomplete active Def source catalog blocks patch simulation. A sequence that fails after earlier child mutations retains the known partial effects and is not classified as a no-op.",
                "PatchOperationFindMod condition values are Mod display names, not PackageIds. Unmapped names that may represent DLC expansion labels are not inferred.",
                "Post-patch candidate classifications use the static effective XML candidate set and inactive Mod source scan; they do not prove runtime DefDatabase resolution.",
                "Mod assembly coverage is a hash-based comparison against the supplied, manifest-verified assembly catalogs. No DLL is loaded or executed; absence of a catalog match does not prove that an assembly is required or missing.",
                "Inactive-source and package coverage are limited to the supplied Mod roots; they cannot establish completeness for unsupplied installation directories.",
                "Field-name hints and serialized scalar values are candidates only; they do not prove that a field is a Def reference or that Scribe resolved it.",
                "BackCompatibility, code-generated Defs, Harmony changes, runtime registration and actual DefDatabase lookup are not executed or verified."
            }
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));

        var markdown = new StringBuilder();
        markdown.AppendLine("# CSM Def Source Catalog and Save Candidate Correlation");
        markdown.AppendLine();
        markdown.AppendLine("- Save SHA-256: " + saveSha256);
        markdown.AppendLine("- ModsConfig SHA-256: " + modsConfigSha256);
        markdown.AppendLine("- Scribe index SHA-256: " + actualIndexSha);
        markdown.AppendLine("- Game version selector: " + (gameVersion ?? "not supplied"));
        markdown.AppendLine("- Save embedded Mod load order matches ModsConfig: " + loadOrderMatches);
        markdown.AppendLine("- Active package roots matched: " + matchedRoots + " / " + activeModIds.Count);
        markdown.AppendLine("- Missing active package roots: " + missingRoots);
        markdown.AppendLine("- Ambiguous active package roots: " + ambiguousRoots);
        markdown.AppendLine("- Source Def catalog complete: " + sourceCatalogComplete);
        markdown.AppendLine("- Patch inventory complete: " + patchInventoryComplete);
        markdown.AppendLine("- Def XML files: " + defFileCount);
        markdown.AppendLine("- Direct Def declarations: " + definitionCount);
        markdown.AppendLine("- Unique DefName keys: " + uniqueDefNameCount);
        markdown.AppendLine("- Duplicate DefName groups: " + duplicateDefNameGroupCount);
        markdown.AppendLine("- Patch XML files: " + patchFileCount);
        markdown.AppendLine("- PatchOperation records: " + patchOperationCount);
        markdown.AppendLine("- Patch effects applied to source files/runtime: false");
        markdown.AppendLine("- Patch effects simulated in memory: " + patchSimulation.SimulatedAny);
        markdown.AppendLine("- Patch simulation complete: " + patchSimulation.Complete);
        markdown.AppendLine("- Patch operations applied: " + patchSimulation.AppliedCount);
        markdown.AppendLine("- Patch operations failed as known no-ops: " + patchSimulation.FailedCount);
        markdown.AppendLine("- Unsupported patch operations: " + patchSimulation.UnsupportedCount);
        markdown.AppendLine("- Later operations skipped after unknown effects: " + patchSimulation.SkippedCount);
        markdown.AppendLine("- Effective Def declarations in simulated XML: " + patchSimulation.EffectiveDefinitionCount);
        markdown.AppendLine("- Effective unique DefName keys: " + patchSimulation.EffectiveUniqueDefNameCount);
        markdown.AppendLine("- Effective duplicate DefName groups: " + patchSimulation.EffectiveDuplicateDefNameGroupCount);
        markdown.AppendLine("- Full serialized Def-reference candidates: " + candidateCount);
        markdown.AppendLine("- Unique pre-patch name candidates: " + uniqueCandidateCount);
        markdown.AppendLine("- Duplicate/ambiguous candidates: " + duplicateCandidateCount);
        markdown.AppendLine("- Not found in pre-patch catalog: " + missingCandidateCount);
        markdown.AppendLine("- Field-type-hint mismatches: " + typeHintMismatchCount);
        markdown.AppendLine("- Unique post-patch candidates: " + uniquePostPatchCandidateCount);
        markdown.AppendLine("- Duplicate post-patch candidates: " + duplicatePostPatchCandidateCount);
        markdown.AppendLine("- Missing post-patch candidates: " + missingPostPatchCandidateCount);
        markdown.AppendLine("- Inactive-source-only candidates: " + inactiveSourceCandidateCount);
        markdown.AppendLine("- Patch-affected candidates: " + patchAffectedCandidateCount);
        markdown.AppendLine("- Inactive source catalog complete for supplied Mod roots: " + inactiveSourceCatalogComplete);
        markdown.AppendLine("- Mod coverage package records: " + modCoverage.PackageRecordCount);
        markdown.AppendLine("- Duplicate discovered PackageIds: " + modCoverage.DuplicatePackageIdCount);
        markdown.AppendLine("- Active packages without selected Def XML sources: " + modCoverage.ActivePackagesWithoutDefSourcesCount);
        markdown.AppendLine("- Active Mod assembly DLL files: " + modCoverage.ActiveAssemblyDllFileCount);
        markdown.AppendLine("- Assembly DLLs matched to supplied catalogs: " + modCoverage.AssemblyCatalogMatchedDllCount);
        markdown.AppendLine("- Assembly DLLs not matched to supplied catalogs: " + modCoverage.AssemblyCatalogUnmatchedDllCount);
        markdown.AppendLine("- Catalog-declared Mod assemblies: " + modCoverage.AssemblyCatalogExpectedAssemblyCount);
        markdown.AppendLine("- Catalog-declared assemblies absent from supplied Mod roots: " + modCoverage.AssemblyCatalogExpectedAssembliesMissingFromRootCount);
        markdown.AppendLine("- Assembly catalogs supplied/verified: " + modCoverage.AssemblyCatalogCount + " / " + modCoverage.AssemblyCatalogComplete);
        markdown.AppendLine();
        markdown.AppendLine("## Output files");
        markdown.AppendLine("- Definitions: " + Path.GetFileName(definitionsPath));
        markdown.AppendLine("- Patch operations: " + Path.GetFileName(patchOperationsPath));
        markdown.AppendLine("- Simulated effective Defs JSONL: " + Path.GetFileName(patchSimulation.EffectiveDefinitionsPath));
        markdown.AppendLine("- Simulated effective Defs XML: " + Path.GetFileName(patchSimulation.EffectiveDefinitionsXmlPath));
        markdown.AppendLine("- Patch effects: " + Path.GetFileName(patchSimulation.PatchEffectsPath));
        markdown.AppendLine("- Pre-patch save candidate correlations: " + Path.GetFileName(resolutionsPath));
        markdown.AppendLine("- Post-patch save candidate correlations: " + Path.GetFileName(postPatchResolutionsPath));
        markdown.AppendLine("- Mod/Def/assembly coverage: " + Path.GetFileName(modCoverage.Path));
        markdown.AppendLine("- Issues: " + Path.GetFileName(issuesPath));
        markdown.AppendLine();
        markdown.AppendLine("## Evidence limits");
        markdown.AppendLine("- Direct definitions are the pre-patch source catalog; the effective XML and post-patch correlations are static candidates, not the final runtime DefDatabase.");
        markdown.AppendLine("- C.2.1–C.2.2 simulate the documented safe node/attribute subset plus Sequence, Conditional, Test and known Mod-display-name FindMod branches. Original source XML files are never modified.");
        markdown.AppendLine("- AddModExtension, MayRequire/MayRequireAnyOf, unknown FindMod identities (including unmapped DLC labels) and custom operations remain unresolved; the simulator stops after an unsupported operation and marks the effective Def catalog incomplete.");
        markdown.AppendLine("- Inactive-source matches are scanned from supplied inactive Mod roots using the explicit game version. Missing or ambiguous inactive source coverage is reported separately.");
        markdown.AppendLine("- The simulated effective Def catalog is not the final runtime DefDatabase and is not validated against exact RimWorld 1.7.4985 assemblies.");
        markdown.AppendLine("- A unique name match is still only a candidate. Field-name hints are not verified Scribe semantics.");
        markdown.AppendLine("- Missing candidates are meaningful only when the supplied active package roots form a complete source catalog.");
        markdown.AppendLine("- Runtime BackCompatibility, DefDatabase registration and cross-reference resolution are not executed.");
        File.WriteAllText(markdownPath, markdown.ToString(), new UTF8Encoding(false));

        return new DefCatalogInspectionResult(
            saveSha256, modsConfigSha256, actualIndexSha, gameVersion,
            embeddedModIds.Count, activeModIds.Count, loadOrderMatches,
            missingFromSave, missingFromConfig, duplicateInSave, duplicateInConfig,
            discoveredRoots.Count, matchedRoots, missingRoots, ambiguousRoots,
            sourceCatalogComplete, patchInventoryComplete, false,
            patchSimulation.SimulatedAny, patchSimulation.Complete,
            patchSimulation.AppliedCount, patchSimulation.FailedCount,
            patchSimulation.UnsupportedCount, patchSimulation.SkippedCount,
            patchSimulation.EffectiveDefinitionCount, patchSimulation.EffectiveUniqueDefNameCount,
            patchSimulation.EffectiveDuplicateDefNameGroupCount,
            defFileCount, definitionCount, uniqueDefNameCount, duplicateDefNameGroupCount,
            patchFileCount, patchOperationCount, candidateCount, uniqueCandidateCount,
            duplicateCandidateCount, missingCandidateCount, typeHintMismatchCount,
            uniquePostPatchCandidateCount, duplicatePostPatchCandidateCount,
            missingPostPatchCandidateCount, inactiveSourceCandidateCount, patchAffectedCandidateCount,
            modCoverage.PackageRecordCount, modCoverage.DuplicatePackageIdCount,
            modCoverage.ActivePackagesWithoutDefSourcesCount, modCoverage.ActiveAssemblyDllFileCount,
            modCoverage.AssemblyCatalogMatchedDllCount, modCoverage.AssemblyCatalogUnmatchedDllCount,
            modCoverage.AssemblyCatalogExpectedAssemblyCount,
            modCoverage.AssemblyCatalogExpectedAssembliesMissingFromRootCount,
            modCoverage.AssemblyCatalogCount, modCoverage.AssemblyCatalogComplete,
            fullIndexPath, definitionsPath, patchOperationsPath,
            patchSimulation.EffectiveDefinitionsPath, patchSimulation.EffectiveDefinitionsXmlPath,
            patchSimulation.PatchEffectsPath, resolutionsPath, postPatchResolutionsPath,
            modCoverage.Path, issuesPath, manifestPath, markdownPath);
    }

    public static void SelfTest(string tempDirectory)
    {
        var root = Path.Combine(tempDirectory, "def-catalog-fixture");
        var versionedRoot = Path.Combine(tempDirectory, "def-catalog-versioned-fixture");
        var inventoryDirectory = Path.Combine(tempDirectory, "def-catalog-index");
        var inactiveRoot = Path.Combine(tempDirectory, "def-catalog-inactive-mod-fixture");
        Directory.CreateDirectory(Path.Combine(root, "About"));
        Directory.CreateDirectory(Path.Combine(root, "Defs"));
        Directory.CreateDirectory(Path.Combine(root, "Patches"));
        Directory.CreateDirectory(Path.Combine(root, "Assemblies"));
        File.WriteAllText(Path.Combine(root, "Assemblies", "Fixture.dll"), "synthetic-assembly-catalog-match");
        File.WriteAllText(Path.Combine(root, "Assemblies", "Uncatalogued.dll"), "synthetic-assembly-not-in-catalog");
        File.WriteAllText(Path.Combine(root, "About", "About.xml"),
            "<ModMetaData><name>CSM Def Fixture</name><packageId>example.csm.def-fixture</packageId></ModMetaData>");
        File.WriteAllText(Path.Combine(root, "Defs", "ThingDefs.xml"),
            "<Defs><ThingDef><defName>Thing_Alpha</defName><label>original</label><obsolete>remove</obsolete><statBases /></ThingDef><ThingDef><defName>Thing_Duplicate</defName></ThingDef><ThingDef><defName>Thing_ToRemove</defName></ThingDef></Defs>");
        File.WriteAllText(Path.Combine(root, "Defs", "Duplicate.xml"),
            "<Defs><ThingDef><defName>Thing_Duplicate</defName></ThingDef></Defs>");
        File.WriteAllText(Path.Combine(root, "Patches", "Patch.xml"),
            """
            <Patch>
            <Operation Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><MarketValue>12</MarketValue></value></Operation>
            <Operation Class="PatchOperationReplace"><xpath>Defs/ThingDef[defName='Thing_Alpha']/label</xpath><value><label>patched</label></value></Operation>
            <Operation Class="PatchOperationRemove"><xpath>Defs/ThingDef[defName='Thing_Alpha']/obsolete</xpath></Operation>
            <Operation Class="PatchOperationRemove"><xpath>Defs/ThingDef[defName='Thing_ToRemove']</xpath></Operation>
            <Operation Class="PatchOperationAttributeSet"><xpath>Defs/ThingDef[defName='Thing_Alpha']</xpath><attribute>ParentName</attribute><value>CSMBase</value></Operation>
            <Operation Class="PatchOperationInsert"><xpath>Defs/ThingDef[defName='Thing_Alpha']/label</xpath><order>Append</order><value><description>inserted</description></value></Operation>
            <Operation Class="PatchOperationFindMod"><mods><li>CSM Def Fixture</li></mods></Operation>
            <Operation Class="PatchOperationSequence"><operations>
            <li Class="PatchOperationTest"><xpath>Defs/ThingDef[defName='Thing_Alpha']</xpath></li>
            <li Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><Mass>1.5</Mass></value></li>
            <li Class="PatchOperationAttributeAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']</xpath><attribute>IsStuff</attribute><value>true</value></li>
            </operations></Operation>
            <Operation Class="PatchOperationConditional"><xpath>Defs/ThingDef[defName='Thing_Alpha']</xpath><match Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><ConditionalMatched>true</ConditionalMatched></value></match></Operation>
            <Operation Class="PatchOperationConditional"><xpath>Defs/ThingDef[defName='Thing_NotPresent']</xpath><nomatch Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><ConditionalNoMatch>true</ConditionalNoMatch></value></nomatch></Operation>
            <Operation Class="PatchOperationFindMod"><mods><li>CSM Def Fixture</li></mods><match Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><FindModActive>true</FindModActive></value></match></Operation>
            <Operation Class="PatchOperationFindMod"><mods><li>Inactive CSM Fixture</li></mods><match Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><FindModInactiveMatch>true</FindModInactiveMatch></value></match><nomatch Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><FindModInactiveNoMatch>true</FindModInactiveNoMatch></value></nomatch></Operation>
            <Operation Class="PatchOperationTest"><xpath>Defs/ThingDef[defName='Thing_Alpha']</xpath></Operation>
            <Operation Class="PatchOperationSequence"><operations>
            <li Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><SequenceBeforeFailure>true</SequenceBeforeFailure></value></li>
            <li Class="PatchOperationTest"><xpath>Defs/ThingDef[defName='Thing_NotPresent']</xpath></li>
            <li Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><SequenceAfterFailure>true</SequenceAfterFailure></value></li>
            </operations></Operation>
            <Operation Class="PatchOperationFindMod"><mods><li>Biotech</li></mods><match Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><DlcShouldRemainUnresolved>true</DlcShouldRemainUnresolved></value></match></Operation>
            <Operation Class="PatchOperationAdd"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><AfterUnknownPatch>true</AfterUnknownPatch></value></Operation>
            </Patch>
            """);

        Directory.CreateDirectory(Path.Combine(inactiveRoot, "About"));
        File.WriteAllText(Path.Combine(inactiveRoot, "About", "About.xml"),
            "<ModMetaData><name>Inactive CSM Fixture</name><packageId>example.csm.inactive-fixture</packageId></ModMetaData>");
        Directory.CreateDirectory(Path.Combine(inactiveRoot, "Defs"));
        File.WriteAllText(Path.Combine(inactiveRoot, "Defs", "Inactive.xml"),
            "<Defs><ThingDef><defName>Thing_1_6</defName><label>inactive-only</label></ThingDef></Defs>");

        Directory.CreateDirectory(Path.Combine(versionedRoot, "About"));
        Directory.CreateDirectory(Path.Combine(versionedRoot, "Common"));
        Directory.CreateDirectory(Path.Combine(versionedRoot, "1.7", "Defs"));
        Directory.CreateDirectory(Path.Combine(versionedRoot, "1.6", "Defs"));
        File.WriteAllText(Path.Combine(versionedRoot, "About", "About.xml"),
            "<ModMetaData><name>CSM Versioned Fixture</name><packageId>example.csm.versioned-fixture</packageId></ModMetaData>");
        File.WriteAllText(Path.Combine(versionedRoot, "loadFolders.xml"),
            "<loadFolders><v1.7><li>Common</li><li>1.7</li></v1.7><v1.6><li>1.6</li></v1.6></loadFolders>");
        File.WriteAllText(Path.Combine(versionedRoot, "1.7", "Defs", "Versioned.xml"),
            "<Defs><ThingDef><defName>Thing_1_7</defName></ThingDef></Defs>");
        File.WriteAllText(Path.Combine(versionedRoot, "1.6", "Defs", "Versioned.xml"),
            "<Defs><ThingDef><defName>Thing_1_6</defName></ThingDef></Defs>");

        var savePath = Path.Combine(tempDirectory, "def-catalog-fixture.rws");
        File.WriteAllText(savePath,
            "<savegame><game><thingMap><li Class=\"Thing\"><def>Thing_Alpha</def></li><li Class=\"Thing\"><def>Thing_Duplicate</def></li><li Class=\"Thing\"><def>Thing_Missing</def></li><li Class=\"Thing\"><def>Thing_1_7</def></li><li Class=\"Thing\"><def>Thing_1_6</def></li><li Class=\"Thing\"><def>Thing_ToRemove</def></li></thingMap></game><meta><modIds><li>example.csm.def-fixture</li><li>example.csm.versioned-fixture</li></modIds></meta></savegame>");

        var inventory = ScribeInventoryAnalyzer.Analyze(savePath, "DEF-FIXTURE", inventoryDirectory);
        if (!inventory.IndexArchiveVerified || inventory.IndexArchivePath is null ||
            inventory.IndexArchiveSha256 is null || inventory.DefReferenceCandidateCount != 6)
            throw new InvalidOperationException("Synthetic Def catalog fixture did not produce a complete verified Def-reference index.");

        var outputPrefix = Path.Combine(tempDirectory, "def-catalog-output", "fixture");
        var assemblyCatalogPath = Path.Combine(tempDirectory, "CSM-Synthetic-Assemblies.assemblies.jsonl");
        var catalogFixturePath = Path.Combine(root, "Assemblies", "Fixture.dll");
        var assemblyCatalogRows = new object[]
        {
            new
            {
                relativePath = "CSM Def Fixture/Assemblies/Fixture.dll",
                PackageId = "example.csm.def-fixture",
                FileName = "Fixture.dll",
                SizeBytes = new FileInfo(catalogFixturePath).Length,
                Sha256 = HashFile(catalogFixturePath),
                AssemblyName = "CSM.Fixture",
                AssemblyVersion = "1.0.0.0",
                Culture = "neutral",
                ModuleVersionId = "SYNTHETIC-MVID",
                AssemblyReferences = Array.Empty<object>(),
                typeDefinitionCount = 0
            },
            new
            {
                relativePath = "CSM Def Fixture/Assemblies/MissingExpected.dll",
                PackageId = "example.csm.def-fixture",
                FileName = "MissingExpected.dll",
                SizeBytes = 32L,
                Sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("synthetic-missing-expected-assembly"))),
                AssemblyName = "CSM.ExpectedMissing",
                AssemblyVersion = "1.0.0.0",
                Culture = "neutral",
                ModuleVersionId = "SYNTHETIC-MISSING-MVID",
                AssemblyReferences = Array.Empty<object>(),
                typeDefinitionCount = 0
            }
        };
        File.WriteAllLines(assemblyCatalogPath,
            assemblyCatalogRows.Select(row => JsonSerializer.Serialize(row)));
        var assemblyCatalogHash = HashFile(assemblyCatalogPath);
        File.WriteAllText(Path.Combine(tempDirectory, "CSM-Synthetic-Assemblies.manifest.json"),
            JsonSerializer.Serialize(new
            {
                records = new
                {
                    assemblies = new
                    {
                        bytes = new FileInfo(assemblyCatalogPath).Length,
                        sha256 = assemblyCatalogHash,
                        recordCount = 2
                    }
                }
            }));
        var result = Run(
            HashFile(savePath),
            "SYNTHETIC-MODSCONFIG-SHA256",
            ["example.csm.def-fixture", "example.csm.versioned-fixture"],
            ["example.csm.def-fixture", "example.csm.versioned-fixture"],
            [root, versionedRoot, inactiveRoot],
            gameVersion: "1.7.4985",
            inventory.IndexArchivePath,
            inventory.IndexArchiveSha256,
            inventory.IndexArchiveVerified,
            inventory.DefReferenceCandidateCount,
            outputPrefix,
            [assemblyCatalogPath]);

        var foundFindModDisplayName = false;
        foreach (var line in File.ReadLines(result.PatchOperationsPath))
        {
            using var document = JsonDocument.Parse(line);
            var operation = document.RootElement;
            if (operation.GetProperty("OperationClass").GetString() == "PatchOperationFindMod" &&
                operation.GetProperty("ModName").GetString() == "CSM Def Fixture" &&
                operation.GetProperty("ConditionModNames").EnumerateArray()
                    .Any(item => item.GetString() == "CSM Def Fixture"))
                foundFindModDisplayName = true;
        }

        var statuses = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(result.ResolutionsPath))
        {
            using var document = JsonDocument.Parse(line);
            var rootElement = document.RootElement;
            statuses[rootElement.GetProperty("defName").GetString()!] =
                rootElement.GetProperty("resolutionStatus").GetString()!;
        }
        if (!result.SourceCatalogComplete || !result.SaveLoadOrderMatchesConfig ||
            result.DefDefinitionCount != 5 || result.UniqueDefNameCount != 4 || result.DuplicateDefNameGroupCount != 1 ||
            result.ModCoveragePackageRecordCount != 3 || result.DuplicateDiscoveredPackageIdCount != 0 ||
            result.ActivePackagesWithoutDefSourcesCount != 0 || result.ActiveAssemblyDllFileCount != 2 ||
            result.AssemblyCatalogMatchedDllCount != 1 || result.AssemblyCatalogUnmatchedDllCount != 1 ||
            result.AssemblyCatalogExpectedAssemblyCount != 2 || result.AssemblyCatalogExpectedAssembliesMissingFromRootCount != 1 ||
            result.AssemblyCatalogCount != 1 || !result.AssemblyCatalogComplete ||
            result.MatchedActivePackageRootCount != 2 || result.PatchOperationCount != 28 ||
            !foundFindModDisplayName || result.PatchEffectsApplied ||
            !result.PatchEffectsSimulated || result.PatchSimulationComplete ||
            result.AppliedPatchOperationCount != 13 || result.FailedPatchOperationCount != 1 ||
            result.UnsupportedPatchOperationCount != 1 || result.SkippedPatchOperationCount != 1 ||
            result.EffectiveDefDefinitionCount != 4 || result.EffectiveUniqueDefNameCount != 3 ||
            result.EffectiveDuplicateDefNameGroupCount != 1 ||
            statuses.GetValueOrDefault("Thing_Alpha") != "unique-name-match-type-unverified" ||
            statuses.GetValueOrDefault("Thing_Duplicate") != "ambiguous-multiple-prepatch-definitions" ||
            statuses.GetValueOrDefault("Thing_Missing") != "not-found-in-prepatch-def-catalog" ||
            statuses.GetValueOrDefault("Thing_1_7") != "unique-name-match-type-unverified" ||
            statuses.GetValueOrDefault("Thing_1_6") != "not-found-in-prepatch-def-catalog" ||
            statuses.GetValueOrDefault("Thing_ToRemove") != "unique-name-match-type-unverified")
            throw new InvalidOperationException(
                "Synthetic Def catalog assertions failed: " +
                $"SourceCatalogComplete={result.SourceCatalogComplete}; SaveLoadOrderMatchesConfig={result.SaveLoadOrderMatchesConfig}; " +
                $"DefDefinitionCount={result.DefDefinitionCount}; DuplicateDefNameGroupCount={result.DuplicateDefNameGroupCount}; " +
                $"MatchedActivePackageRootCount={result.MatchedActivePackageRootCount}; PatchOperationCount={result.PatchOperationCount}; " +
                $"FindModDisplayName={foundFindModDisplayName}; PatchEffectsApplied={result.PatchEffectsApplied}; " +
                $"PatchEffectsSimulated={result.PatchEffectsSimulated}; PatchSimulationComplete={result.PatchSimulationComplete}; " +
                $"Applied={result.AppliedPatchOperationCount}; Failed={result.FailedPatchOperationCount}; " +
                $"Unsupported={result.UnsupportedPatchOperationCount}; Skipped={result.SkippedPatchOperationCount}; " +
                $"EffectiveDefs={result.EffectiveDefDefinitionCount}; Unique={result.EffectiveUniqueDefNameCount}; " +
                $"Duplicate={result.EffectiveDuplicateDefNameGroupCount}; CandidateStatuses={string.Join(",", statuses.Select(item => item.Key + "=" + item.Value))}.");

        var coverageRows = File.ReadLines(result.ModCoveragePath)
            .Select(line => JsonDocument.Parse(line))
            .ToList();
        var activeFixtureCoverage = coverageRows.Single(document =>
            document.RootElement.GetProperty("packageId").GetString() == "example.csm.def-fixture");
        var activeFixtureRoot = activeFixtureCoverage.RootElement.GetProperty("roots")[0].Clone();
        var inactiveFixtureCoverage = coverageRows.Single(document =>
            document.RootElement.GetProperty("packageId").GetString() == "example.csm.inactive-fixture");
        var inactiveFixtureIsMarkedInactive = !inactiveFixtureCoverage.RootElement.GetProperty("active").GetBoolean();
        var assemblyCoverageMatches = activeFixtureRoot.GetProperty("assemblyCoverageStatus").GetString() ==
            "catalog-expected-assemblies-not-present-in-root";
        if (!inactiveFixtureIsMarkedInactive ||
            activeFixtureRoot.GetProperty("assemblyDllFileCount").GetInt32() != 2 ||
            activeFixtureRoot.GetProperty("assemblyCatalogMatchedDllCount").GetInt32() != 1 ||
            activeFixtureRoot.GetProperty("assemblyCatalogUnmatchedDllCount").GetInt32() != 1 ||
            activeFixtureRoot.GetProperty("assemblyCatalogExpectedAssemblyCount").GetInt32() != 2 ||
            activeFixtureRoot.GetProperty("assemblyCatalogExpectedAssembliesMissingFromRootCount").GetInt32() != 1 ||
            activeFixtureRoot.GetProperty("assemblyCoverageStatus").GetString() != "catalog-expected-assemblies-not-present-in-root" ||
            !assemblyCoverageMatches)
            throw new InvalidOperationException("Mod coverage did not distinguish active/inactive packages or hash-match DLLs to a verified assembly catalog.");
        foreach (var document in coverageRows)
            document.Dispose();

        var duplicatePackageRoot = Path.Combine(tempDirectory, "def-catalog-duplicate-package-root");
        Directory.CreateDirectory(Path.Combine(duplicatePackageRoot, "About"));
        var duplicateAboutPath = Path.Combine(duplicatePackageRoot, "About", "About.xml");
        File.WriteAllText(duplicateAboutPath,
            "<ModMetaData><name>Duplicate CSM Fixture</name><packageId>example.csm.def-fixture</packageId></ModMetaData>");
        var duplicateCoverageResult = AnalyzeModCoverage(
            [
                new ModRoot("example.csm.def-fixture", "CSM Def Fixture", root,
                    HashFile(Path.Combine(root, "About", "About.xml"))),
                new ModRoot("example.csm.def-fixture", "Duplicate CSM Fixture", duplicatePackageRoot,
                    HashFile(duplicateAboutPath))
            ],
            ["example.csm.def-fixture", "example.csm.missing-fixture"],
            ["example.csm.def-fixture", "example.csm.missing-fixture"],
            true,
            [],
            [],
            Path.Combine(tempDirectory, "def-catalog-output", "duplicate-package-coverage"),
            []);
        var duplicateCoverageRows = File.ReadLines(duplicateCoverageResult.Path)
            .Select(line => JsonDocument.Parse(line))
            .ToList();
        var duplicatePackageRow = duplicateCoverageRows.Single(document =>
            document.RootElement.GetProperty("packageId").GetString() == "example.csm.def-fixture");
        var missingPackageRow = duplicateCoverageRows.Single(document =>
            document.RootElement.GetProperty("packageId").GetString() == "example.csm.missing-fixture");
        var duplicateRootIsAmbiguous = duplicatePackageRow.RootElement.GetProperty("rootStatus").GetString() ==
            "active-root-ambiguous" && duplicatePackageRow.RootElement.GetProperty("duplicatePackageId").GetBoolean();
        var missingPackageIsReported = missingPackageRow.RootElement.GetProperty("rootStatus").GetString() ==
            "active-root-missing";
        foreach (var document in duplicateCoverageRows)
            document.Dispose();
        if (duplicateCoverageResult.DuplicatePackageIdCount != 1 ||
            duplicateCoverageResult.MissingActivePackageRootCount != 1 ||
            duplicateCoverageResult.AmbiguousActivePackageRootCount != 1 ||
            !duplicateRootIsAmbiguous || !missingPackageIsReported)
            throw new InvalidOperationException("M2 package coverage did not report duplicate PackageIds and missing active roots.");

        var tamperedCatalogPath = Path.Combine(tempDirectory, "CSM-Tampered-Assemblies.assemblies.jsonl");
        File.WriteAllText(tamperedCatalogPath, File.ReadAllText(assemblyCatalogPath, Encoding.UTF8) + Environment.NewLine);
        File.Copy(Path.Combine(tempDirectory, "CSM-Synthetic-Assemblies.manifest.json"),
            Path.Combine(tempDirectory, "CSM-Tampered-Assemblies.manifest.json"));
        var tamperedCoverageIssues = new List<object>();
        var tamperedCoverage = AnalyzeModCoverage(
            [new ModRoot("example.csm.def-fixture", "CSM Def Fixture", root,
                HashFile(Path.Combine(root, "About", "About.xml")))],
            ["example.csm.def-fixture"],
            ["example.csm.def-fixture"],
            true,
            [],
            [tamperedCatalogPath],
            Path.Combine(tempDirectory, "def-catalog-output", "tampered-assembly-catalog"),
            tamperedCoverageIssues);
        using (var tamperedRow = JsonDocument.Parse(File.ReadAllText(tamperedCoverage.Path, Encoding.UTF8)))
        {
            var rootCoverage = tamperedRow.RootElement.GetProperty("roots")[0];
            if (tamperedCoverage.AssemblyCatalogComplete ||
                rootCoverage.GetProperty("assemblyCoverageStatus").GetString() != "assembly-catalog-incomplete" ||
                !tamperedCoverageIssues.Any(issue =>
                    JsonSerializer.Serialize(issue).Contains("assembly-catalog-unreadable-or-unverified", StringComparison.Ordinal)))
                throw new InvalidOperationException("Tampered assembly catalog was not rejected by manifest integrity validation.");
        }

        var effectiveXml = File.ReadAllText(result.EffectiveDefinitionsXmlPath);
        var effectDocuments = File.ReadLines(result.PatchEffectsPath)
            .Select(line => JsonDocument.Parse(line))
            .ToList();
        var effectStatuses = effectDocuments
            .Select(document => document.RootElement.GetProperty("status").GetString())
            .ToList();
        var sequenceHasThreeChildEffects = effectDocuments.Any(document =>
            document.RootElement.GetProperty("operationClass").GetString() == "PatchOperationSequence" &&
            document.RootElement.GetProperty("status").GetString() == "applied-static-simulation" &&
            document.RootElement.GetProperty("childEffects").GetArrayLength() == 3);
        var failedSequenceStoppedAtSecondChild = effectDocuments.Any(document =>
            document.RootElement.GetProperty("operationClass").GetString() == "PatchOperationSequence" &&
            document.RootElement.GetProperty("status").GetString() == "failed-sequence-after-partial-effects" &&
            document.RootElement.GetProperty("childEffects").GetArrayLength() == 2);
        foreach (var document in effectDocuments)
            document.Dispose();

        var hasPartialSequenceIssue = File.ReadLines(result.IssuesPath).Any(line =>
        {
            using var document = JsonDocument.Parse(line);
            return document.RootElement.GetProperty("status").GetString() ==
                "patch-operation-failed-after-partial-effects";
        });

        if (!hasPartialSequenceIssue)
            throw new InvalidOperationException("A sequence that failed after a known child mutation was incorrectly classified as a no-op.");

        if (!effectiveXml.Contains("<MarketValue>12</MarketValue>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<label>patched</label>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<description>inserted</description>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("ParentName=\"CSMBase\"", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<Mass>1.5</Mass>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("IsStuff=\"true\"", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<ConditionalMatched>true</ConditionalMatched>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<ConditionalNoMatch>true</ConditionalNoMatch>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<FindModActive>true</FindModActive>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<FindModInactiveNoMatch>true</FindModInactiveNoMatch>", StringComparison.Ordinal) ||
            !effectiveXml.Contains("<SequenceBeforeFailure>true</SequenceBeforeFailure>", StringComparison.Ordinal) ||
            effectiveXml.Contains("<SequenceAfterFailure>", StringComparison.Ordinal) ||
            effectiveXml.Contains("<FindModInactiveMatch>", StringComparison.Ordinal) ||
            effectiveXml.Contains("<DlcShouldRemainUnresolved>", StringComparison.Ordinal) ||
            effectiveXml.Contains("<AfterUnknownPatch>", StringComparison.Ordinal) ||
            effectiveXml.Contains("<obsolete>", StringComparison.Ordinal) ||
            effectStatuses.Count != 16 ||
            effectStatuses.Count(status => status == "applied-static-simulation") != 11 ||
            effectStatuses.Count(status => status == "applied-static-simulation-noop") != 1 ||
            effectStatuses.Count(status => status == "applied-static-test-passed") != 1 ||
            effectStatuses.Count(status => status == "failed-sequence-after-partial-effects") != 1 ||
            effectStatuses.Count(status => status == "unsupported-findmod-unresolved-display-name") != 1 ||
            effectStatuses.Count(status => status == "skipped-after-unsupported-or-unreadable-patch-effect") != 1 ||
            !sequenceHasThreeChildEffects || !failedSequenceStoppedAtSecondChild)
            throw new InvalidOperationException("Synthetic PatchOperation safe subset, nested Sequence/Conditional/FindMod/Test semantics or fail-closed DLC identity behavior test failed.");

        var incompletePostPatchStatuses = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines(result.PostPatchResolutionsPath))
        {
            using var document = JsonDocument.Parse(line);
            var item = document.RootElement;
            incompletePostPatchStatuses[item.GetProperty("defName").GetString()!] =
                item.GetProperty("postPatchResolutionStatus").GetString()!;
            if (item.GetProperty("postPatchCatalogComplete").GetBoolean())
                throw new InvalidOperationException("Post-patch candidates were marked complete despite an unresolved FindMod/DLC identity.");
        }
        if (incompletePostPatchStatuses.Count != 6 ||
            result.UniquePostPatchCandidateCount != 0 ||
            result.DuplicatePostPatchCandidateCount != 1 ||
            result.MissingPostPatchCandidateCount != 3 ||
            result.InactiveSourceCandidateCount != 1 ||
            result.PatchAffectedCandidateCount != 1 ||
            incompletePostPatchStatuses.GetValueOrDefault("Thing_Alpha") != "candidate-match-in-incomplete-postpatch-def-catalog" ||
            incompletePostPatchStatuses.GetValueOrDefault("Thing_1_6") != "inactive-source-candidate-catalog-incomplete" ||
            incompletePostPatchStatuses.GetValueOrDefault("Thing_ToRemove") != "not-found-in-incomplete-postpatch-def-catalog")
            throw new InvalidOperationException("Incomplete post-patch catalog did not preserve uncertainty and inactive-source candidates.");

        var completeRoot = Path.Combine(tempDirectory, "def-catalog-complete-patch-fixture");
        Directory.CreateDirectory(Path.Combine(completeRoot, "About"));
        Directory.CreateDirectory(Path.Combine(completeRoot, "Defs"));
        Directory.CreateDirectory(Path.Combine(completeRoot, "Patches"));
        File.Copy(Path.Combine(root, "About", "About.xml"), Path.Combine(completeRoot, "About", "About.xml"));
        File.Copy(Path.Combine(root, "Defs", "ThingDefs.xml"), Path.Combine(completeRoot, "Defs", "ThingDefs.xml"));
        File.Copy(Path.Combine(root, "Defs", "Duplicate.xml"), Path.Combine(completeRoot, "Defs", "Duplicate.xml"));
        var completePatchLines = File.ReadLines(Path.Combine(root, "Patches", "Patch.xml"))
            .Where(line => !line.Contains("<li>Biotech</li>", StringComparison.Ordinal) &&
                           !line.Contains("<AfterUnknownPatch>", StringComparison.Ordinal))
            .ToList();
        File.WriteAllLines(Path.Combine(completeRoot, "Patches", "Patch.xml"), completePatchLines);

        var completePostPatchResult = Run(
            HashFile(savePath),
            "SYNTHETIC-MODSCONFIG-SHA256",
            ["example.csm.def-fixture", "example.csm.versioned-fixture"],
            ["example.csm.def-fixture", "example.csm.versioned-fixture"],
            [completeRoot, versionedRoot, inactiveRoot],
            gameVersion: "1.7.4985",
            inventory.IndexArchivePath,
            inventory.IndexArchiveSha256,
            inventory.IndexArchiveVerified,
            inventory.DefReferenceCandidateCount,
            Path.Combine(tempDirectory, "def-catalog-output", "postpatch-complete"));
        var completePostPatchStatuses = new Dictionary<string, string>(StringComparer.Ordinal);
        var alphaPatchHistoryCount = 0;
        var inactivePackageId = string.Empty;
        foreach (var line in File.ReadLines(completePostPatchResult.PostPatchResolutionsPath))
        {
            using var document = JsonDocument.Parse(line);
            var item = document.RootElement;
            var name = item.GetProperty("defName").GetString()!;
            completePostPatchStatuses[name] = item.GetProperty("postPatchResolutionStatus").GetString()!;
            if (name == "Thing_Alpha")
            {
                if (!item.GetProperty("patchAffected").GetBoolean())
                    throw new InvalidOperationException("Patch-modified Thing_Alpha was not marked patch-affected.");
                alphaPatchHistoryCount = item.GetProperty("postPatchMatches")[0]
                    .GetProperty("patchHistory").GetArrayLength();
            }
            if (name == "Thing_1_6")
                inactivePackageId = item.GetProperty("inactiveSourceMatches")[0].GetProperty("packageId").GetString() ?? string.Empty;
        }
        if (!completePostPatchResult.SourceCatalogComplete || !completePostPatchResult.PatchSimulationComplete ||
            completePostPatchResult.UniquePostPatchCandidateCount != 2 ||
            completePostPatchResult.DuplicatePostPatchCandidateCount != 1 ||
            completePostPatchResult.MissingPostPatchCandidateCount != 3 ||
            completePostPatchResult.InactiveSourceCandidateCount != 1 ||
            completePostPatchResult.PatchAffectedCandidateCount != 2 ||
            alphaPatchHistoryCount == 0 ||
            inactivePackageId != "example.csm.inactive-fixture" ||
            completePostPatchStatuses.GetValueOrDefault("Thing_Alpha") != "unique-name-match-type-unverified-postpatch-candidate" ||
            completePostPatchStatuses.GetValueOrDefault("Thing_Duplicate") != "ambiguous-multiple-postpatch-definitions" ||
            completePostPatchStatuses.GetValueOrDefault("Thing_Missing") != "not-found-in-postpatch-and-inactive-source-catalog" ||
            completePostPatchStatuses.GetValueOrDefault("Thing_1_7") != "unique-name-match-type-unverified-postpatch-candidate" ||
            completePostPatchStatuses.GetValueOrDefault("Thing_1_6") != "inactive-source-only-candidate" ||
            completePostPatchStatuses.GetValueOrDefault("Thing_ToRemove") != "removed-or-replaced-by-patch")
            throw new InvalidOperationException("Complete post-patch Def resolution, patch provenance or inactive-source classification test failed.");

        var mayRequireDocument = new XDocument(new XElement("Defs",
            new XElement("ThingDef", new XElement("defName", "MayRequire_Target"))));
        var mayRequireOperation = XElement.Parse(
            "<Operation Class=\"PatchOperationAdd\"><xpath>Defs/ThingDef</xpath><value><ThingDef MayRequire=\"example.dlc\"><defName>MayRequire_Added</defName></ThingDef></value></Operation>");
        var mayRequireResult = ApplyPatchOperation(
            mayRequireOperation,
            "PatchOperationAdd",
            mayRequireDocument,
            new Dictionary<XElement, DefProvenance>(),
            new PatchSource("example.csm.fixture", "CSM Def Fixture", 0,
                "Patches/MayRequire.xml", "SYNTHETIC-SHA256", "."),
            new PatchConditionContext(
                new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)),
            depth: 0);
        if (mayRequireResult.Supported ||
            mayRequireResult.Status != "unsupported-may-require-condition-not-applied" ||
            mayRequireDocument.Root!.Elements().Count() != 1)
            throw new InvalidOperationException("Nested MayRequire on a PatchOperation value node was not preserved as unresolved.");

        var wrongVersionResult = Run(
            HashFile(savePath),
            "SYNTHETIC-MODSCONFIG-SHA256",
            ["example.csm.def-fixture", "example.csm.versioned-fixture"],
            ["example.csm.def-fixture", "example.csm.versioned-fixture"],
            [root, versionedRoot, inactiveRoot],
            gameVersion: "1.8.0",
            inventory.IndexArchivePath,
            inventory.IndexArchiveSha256,
            inventory.IndexArchiveVerified,
            inventory.DefReferenceCandidateCount,
            Path.Combine(tempDirectory, "def-catalog-output", "wrong-version"));
        var wrongVersionStatus = File.ReadLines(wrongVersionResult.ResolutionsPath)
            .Select(line => JsonDocument.Parse(line))
            .Select(document =>
            {
                using (document)
                {
                    var item = document.RootElement;
                    return (Name: item.GetProperty("defName").GetString(),
                        Status: item.GetProperty("resolutionStatus").GetString());
                }
            })
            .FirstOrDefault(item => item.Name == "Thing_1_7").Status;
        if (wrongVersionResult.SourceCatalogComplete ||
            wrongVersionStatus != "not-found-in-incomplete-prepatch-def-catalog")
            throw new InvalidOperationException("A missing loadFolders version group was guessed instead of failing the source-catalog completeness gate.");

        var brokenRoot = Path.Combine(tempDirectory, "def-catalog-broken-source-fixture");
        Directory.CreateDirectory(Path.Combine(brokenRoot, "About"));
        Directory.CreateDirectory(Path.Combine(brokenRoot, "Defs"));
        Directory.CreateDirectory(Path.Combine(brokenRoot, "Patches"));
        File.WriteAllText(Path.Combine(brokenRoot, "About", "About.xml"),
            "<ModMetaData><name>Broken CSM Fixture</name><packageId>example.csm.broken-fixture</packageId></ModMetaData>");
        File.WriteAllText(Path.Combine(brokenRoot, "Defs", "Broken.xml"),
            "<Defs><ThingDef><defName>Broken_Def</defName>");
        File.WriteAllText(Path.Combine(brokenRoot, "Patches", "Patch.xml"),
            "<Patch><Operation Class=\"PatchOperationAdd\"><xpath>Defs/ThingDef[defName='Thing_Alpha']/statBases</xpath><value><BrokenPatchEffect>true</BrokenPatchEffect></value></Operation></Patch>");

        var brokenSavePath = Path.Combine(tempDirectory, "def-catalog-broken-source-fixture.rws");
        File.WriteAllText(brokenSavePath,
            "<savegame><meta><modIds><li>example.csm.def-fixture</li><li>example.csm.versioned-fixture</li><li>example.csm.broken-fixture</li></modIds></meta></savegame>");
        var brokenInventory = ScribeInventoryAnalyzer.Analyze(
            brokenSavePath, "DEF-BROKEN-SOURCE-FIXTURE",
            Path.Combine(tempDirectory, "def-catalog-broken-source-index"));
        if (!brokenInventory.IndexArchiveVerified || brokenInventory.IndexArchivePath is null ||
            brokenInventory.IndexArchiveSha256 is null)
            throw new InvalidOperationException("Broken-source fixture did not produce a verified Scribe index archive.");

        var brokenSourceResult = Run(
            HashFile(brokenSavePath),
            "SYNTHETIC-MODSCONFIG-SHA256",
            ["example.csm.def-fixture", "example.csm.versioned-fixture", "example.csm.broken-fixture"],
            ["example.csm.def-fixture", "example.csm.versioned-fixture", "example.csm.broken-fixture"],
            [root, versionedRoot, inactiveRoot, brokenRoot],
            gameVersion: "1.7.4985",
            brokenInventory.IndexArchivePath,
            brokenInventory.IndexArchiveSha256,
            brokenInventory.IndexArchiveVerified,
            brokenInventory.DefReferenceCandidateCount,
            Path.Combine(tempDirectory, "def-catalog-output", "broken-source"));
        var brokenPatchStatuses = File.ReadLines(brokenSourceResult.PatchEffectsPath)
            .Select(line => JsonDocument.Parse(line))
            .Select(document =>
            {
                using (document)
                    return document.RootElement.GetProperty("status").GetString();
            })
            .ToList();
        var brokenEffectiveXml = File.ReadAllText(brokenSourceResult.EffectiveDefinitionsXmlPath);
        if (brokenSourceResult.SourceCatalogComplete || brokenSourceResult.PatchSimulationComplete ||
            brokenSourceResult.PatchEffectsSimulated || brokenSourceResult.PatchEffectsApplied ||
            brokenSourceResult.AppliedPatchOperationCount != 0 ||
            brokenSourceResult.SkippedPatchOperationCount != brokenPatchStatuses.Count ||
            brokenPatchStatuses.Count == 0 ||
            brokenPatchStatuses.Any(status => status != "skipped-after-unsupported-or-unreadable-patch-effect") ||
            brokenEffectiveXml.Contains("<BrokenPatchEffect>", StringComparison.Ordinal))
            throw new InvalidOperationException("Patch simulation did not fail closed when an active Def source XML was unreadable.");
    }

    private static List<ModRoot> DiscoverModRoots(
        IReadOnlyList<string> modsRoots, List<object> issues, ref bool sourceCatalogComplete)
    {
        var discoveredPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<ModRoot>();
        foreach (var suppliedPath in modsRoots)
        {
            var full = Path.GetFullPath(suppliedPath);
            if (!Directory.Exists(full))
            {
                sourceCatalogComplete = false;
                issues.Add(new { status = "mods-root-directory-missing", suppliedPath = full });
                continue;
            }

            var candidates = new List<string>();
            if (File.Exists(Path.Combine(full, "About", "About.xml")))
            {
                candidates.Add(full);
            }
            else
            {
                foreach (var child in Directory.EnumerateDirectories(full).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                    if (File.Exists(Path.Combine(child, "About", "About.xml")))
                        candidates.Add(child);
            }

            if (candidates.Count == 0)
            {
                issues.Add(new { status = "no-mod-about-files-found-under-root", suppliedPath = full });
                sourceCatalogComplete = false;
                continue;
            }

            foreach (var candidatePath in candidates)
            {
                var rootPath = Path.GetFullPath(candidatePath);
                if (!discoveredPaths.Add(rootPath))
                    continue;
                var aboutPath = Path.Combine(rootPath, "About", "About.xml");
                try
                {
                    var document = LoadSafeDocument(aboutPath);
                    var packageId = document.Descendants()
                        .FirstOrDefault(element => element.Name.LocalName.Equals("packageId", StringComparison.OrdinalIgnoreCase))
                        ?.Value.Trim();
                    var modName = document.Descendants()
                        .FirstOrDefault(element => element.Name.LocalName.Equals("name", StringComparison.OrdinalIgnoreCase))
                        ?.Value.Trim();
                    if (string.IsNullOrWhiteSpace(packageId))
                    {
                        sourceCatalogComplete = false;
                        issues.Add(new { status = "mod-package-id-missing", rootPath, aboutFile = aboutPath });
                        continue;
                    }
                    result.Add(new ModRoot(packageId, string.IsNullOrWhiteSpace(modName) ? null : modName, rootPath, HashFile(aboutPath)));
                }
                catch (Exception ex)
                {
                    sourceCatalogComplete = false;
                    issues.Add(new
                    {
                        status = "mod-about-xml-unreadable",
                        rootPath,
                        aboutFile = aboutPath,
                        exceptionType = ex.GetType().FullName,
                        message = ex.Message
                    });
                }
            }
        }
        return result;
    }

    private static List<ContentFolder> ResolveContentFolders(
        ModRoot root, string? gameVersion, List<object> issues, ref bool sourceCatalogComplete)
    {
        var loadFoldersPath = Path.Combine(root.Path, "loadFolders.xml");
        if (!File.Exists(loadFoldersPath))
            return [new ContentFolder(".", root.Path)];

        if (string.IsNullOrWhiteSpace(gameVersion))
        {
            sourceCatalogComplete = false;
            issues.Add(new
            {
                status = "game-version-required-for-loadFolders",
                packageId = root.PackageId,
                loadFoldersFile = loadFoldersPath
            });
            return [];
        }

        try
        {
            var document = LoadSafeDocument(loadFoldersPath);
            var versionToken = GetMajorMinorVersion(gameVersion);
            var groupName = "v" + versionToken;
            var group = document.Root?.Elements()
                .FirstOrDefault(element => element.Name.LocalName.Equals(groupName, StringComparison.OrdinalIgnoreCase));
            if (group is null)
            {
                group = document.Root?.Elements().FirstOrDefault(element =>
                    element.Name.LocalName.StartsWith(groupName + ".", StringComparison.OrdinalIgnoreCase));
            }
            if (group is null)
            {
                sourceCatalogComplete = false;
                issues.Add(new
                {
                    status = "loadFolders-version-group-not-found",
                    packageId = root.PackageId,
                    gameVersion,
                    expectedGroup = groupName,
                    loadFoldersFile = loadFoldersPath
                });
                return [];
            }

            var result = new List<ContentFolder>();
            foreach (var item in group.Elements().Where(element =>
                         element.Name.LocalName.Equals("li", StringComparison.OrdinalIgnoreCase)))
            {
                var relative = item.Value.Trim();
                if (relative.Length == 0)
                    continue;
                var normalizedRelative = relative.Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar);
                if (Path.IsPathRooted(normalizedRelative) ||
                    normalizedRelative.Split(Path.DirectorySeparatorChar).Any(part => part == ".."))
                {
                    sourceCatalogComplete = false;
                    issues.Add(new
                    {
                        status = "loadFolders-path-rejected",
                        packageId = root.PackageId,
                        gameVersion,
                        relativeFolder = relative
                    });
                    continue;
                }

                var fullFolder = Path.GetFullPath(Path.Combine(root.Path, normalizedRelative));
                var rootPrefix = Path.GetFullPath(root.Path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                if (!fullFolder.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) &&
                    !fullFolder.Equals(Path.GetFullPath(root.Path), StringComparison.OrdinalIgnoreCase))
                {
                    sourceCatalogComplete = false;
                    issues.Add(new { status = "loadFolders-path-escaped-root", packageId = root.PackageId, relativeFolder = relative });
                    continue;
                }
                if (!Directory.Exists(fullFolder))
                {
                    sourceCatalogComplete = false;
                    issues.Add(new { status = "loadFolders-content-folder-missing", packageId = root.PackageId, relativeFolder = relative });
                    continue;
                }
                result.Add(new ContentFolder(relative.Replace('\\', '/'), fullFolder));
            }

            if (result.Count == 0)
            {
                sourceCatalogComplete = false;
                issues.Add(new { status = "loadFolders-version-group-has-no-usable-folders", packageId = root.PackageId, gameVersion });
            }
            return result;
        }
        catch (Exception ex)
        {
            sourceCatalogComplete = false;
            issues.Add(new
            {
                status = "loadFolders-xml-unreadable",
                packageId = root.PackageId,
                loadFoldersFile = loadFoldersPath,
                exceptionType = ex.GetType().FullName,
                message = ex.Message
            });
            return [];
        }
    }

    private static void ScanDefFile(
        string filePath,
        ModRoot root,
        ContentFolder folder,
        int packageOrder,
        StreamWriter definitionsWriter,
        Dictionary<string, List<DefDefinition>> definitionsByName,
        ref int definitionCount,
        IReadOnlySet<string>? includeDefNames = null)
    {
        var fileSha256 = HashFile(filePath);
        var relativeFile = Path.GetRelativePath(root.Path, filePath).Replace('\\', '/');
        var settings = SafeXmlSettings();
        using var reader = XmlReader.Create(filePath, settings);
        reader.MoveToContent();
        if (reader.NodeType != XmlNodeType.Element)
            return;

        if (reader.LocalName.Equals("Defs", StringComparison.OrdinalIgnoreCase))
        {
            var rootDepth = reader.Depth;
            if (reader.IsEmptyElement)
                return;
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == rootDepth)
                    break;
                if (reader.NodeType != XmlNodeType.Element || reader.Depth != rootDepth + 1)
                    continue;
                using var subtree = reader.ReadSubtree();
                var document = XDocument.Load(subtree, LoadOptions.None);
                if (document.Root is not null)
                    WriteDefDefinition(document.Root, root, folder, packageOrder, relativeFile,
                        fileSha256, definitionsWriter, definitionsByName, ref definitionCount, includeDefNames);
            }
        }
        else
        {
            using var subtree = reader.ReadSubtree();
            var document = XDocument.Load(subtree, LoadOptions.None);
            if (document.Root is not null)
                WriteDefDefinition(document.Root, root, folder, packageOrder, relativeFile,
                    fileSha256, definitionsWriter, definitionsByName, ref definitionCount, includeDefNames);
        }
    }

    private static void WriteDefDefinition(
        XElement element,
        ModRoot root,
        ContentFolder folder,
        int packageOrder,
        string relativeFile,
        string fileSha256,
        StreamWriter writer,
        Dictionary<string, List<DefDefinition>> definitionsByName,
        ref int definitionCount,
        IReadOnlySet<string>? includeDefNames = null)
    {
        var defName = ChildValue(element, "defName");
        var definitionName = AttributeValue(element, "Name") ?? ChildValue(element, "Name");
        var parentName = AttributeValue(element, "ParentName") ?? ChildValue(element, "ParentName");
        var isAbstract = bool.TryParse(AttributeValue(element, "Abstract") ?? ChildValue(element, "Abstract"), out var abstractValue) &&
                         abstractValue;
        var record = new DefDefinition(
            string.IsNullOrWhiteSpace(defName) ? null : defName,
            string.IsNullOrWhiteSpace(definitionName) ? null : definitionName,
            element.Name.LocalName,
            root.PackageId,
            root.ModName,
            packageOrder,
            relativeFile,
            fileSha256,
            folder.RelativePath,
            isAbstract,
            string.IsNullOrWhiteSpace(parentName) ? null : parentName);
        var includeRecord = includeDefNames is null ||
            (!string.IsNullOrWhiteSpace(record.DefName) && includeDefNames.Contains(record.DefName));
        if (includeRecord)
            writer.WriteLine(JsonSerializer.Serialize(new
        {
            recordType = "def-declaration",
            record.DefName,
            record.DefinitionName,
            record.DefType,
            record.PackageId,
            record.ModName,
            record.PackageOrder,
            record.SourceFile,
            record.SourceFileSha256,
            record.LoadFolder,
            record.IsAbstract,
            record.ParentName,
            resolutionEligible = !record.IsAbstract && !string.IsNullOrWhiteSpace(record.DefName)
        }));
        definitionCount++;
        if (!record.IsAbstract && !string.IsNullOrWhiteSpace(record.DefName) && includeRecord)
        {
            if (!definitionsByName.TryGetValue(record.DefName, out var matches))
                definitionsByName.Add(record.DefName, matches = []);
            matches.Add(record);
        }
    }

    private static int ScanPatchFile(
        string filePath,
        ModRoot root,
        ContentFolder folder,
        int packageOrder,
        StreamWriter writer)
    {
        var document = LoadSafeDocument(filePath);
        var fileSha256 = HashFile(filePath);
        var relativeFile = Path.GetRelativePath(root.Path, filePath).Replace('\\', '/');
        var operations = document.Descendants()
            .Where(element => IsPatchOperation(element))
            .ToList();
        foreach (var operation in operations)
        {
            var className = AttributeValue(operation, "Class") ?? operation.Name.LocalName;
            var xpath = ChildValue(operation, "xpath");
            var conditionModNames = operation.Descendants()
                .Where(element => element.Name.LocalName.Equals("li", StringComparison.OrdinalIgnoreCase) &&
                                  element.Parent?.Name.LocalName.Equals("mods", StringComparison.OrdinalIgnoreCase) == true)
                .Select(element => element.Value.Trim())
                .Where(value => value.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var nestedCount = operation.Descendants().Count(IsPatchOperation);
            var operationPath = string.Join("/", operation.AncestorsAndSelf().Reverse().Select(item => item.Name.LocalName));
            var record = new PatchOperation(
                className,
                string.IsNullOrWhiteSpace(xpath) ? null : xpath,
                conditionModNames,
                operation.Elements().Any(element => element.Name.LocalName.Equals("value", StringComparison.OrdinalIgnoreCase)),
                nestedCount,
                root.PackageId,
                root.ModName,
                packageOrder,
                relativeFile,
                fileSha256,
                folder.RelativePath,
                operationPath,
                "catalogued-not-applied");
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "patch-operation",
                record.OperationClass,
                record.XPath,
                record.ConditionModNames,
                record.HasValue,
                record.NestedOperationCount,
                record.PackageId,
                record.ModName,
                record.PackageOrder,
                record.SourceFile,
                record.SourceFileSha256,
                record.LoadFolder,
                record.OperationPath,
                record.ApplicationStatus
            }));
        }
        return operations.Count;
    }

    private static bool IsPatchOperation(XElement element)
    {
        var className = AttributeValue(element, "Class");
        return (className?.StartsWith("PatchOperation", StringComparison.OrdinalIgnoreCase) ?? false) ||
               element.Name.LocalName.StartsWith("PatchOperation", StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, List<EffectiveDefCandidate>> ReadEffectiveDefinitionsByName(string path)
    {
        var result = new Dictionary<string, List<EffectiveDefCandidate>>(StringComparer.Ordinal);
        using var reader = new StreamReader(path, Encoding.UTF8, true);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            var defName = ReadOptionalString(root, "defName");
            if (string.IsNullOrWhiteSpace(defName))
                continue;
            var patchHistory = root.TryGetProperty("patchHistory", out var history) &&
                history.ValueKind == JsonValueKind.Array
                    ? history.EnumerateArray().Select(item => item.Clone()).ToList()
                    : [];
            var definition = new EffectiveDefCandidate(
                defName,
                ReadOptionalString(root, "definitionName"),
                ReadOptionalString(root, "defType") ?? "Unknown",
                ReadOptionalString(root, "packageId"),
                ReadOptionalString(root, "modName"),
                root.TryGetProperty("packageOrder", out var packageOrder) && packageOrder.ValueKind == JsonValueKind.Number
                    ? packageOrder.GetInt32() : null,
                ReadOptionalString(root, "sourceFile"),
                ReadOptionalString(root, "sourceFileSha256"),
                ReadOptionalString(root, "loadFolder"),
                root.TryGetProperty("isAbstract", out var isAbstract) && isAbstract.ValueKind == JsonValueKind.True,
                ReadOptionalString(root, "parentName"),
                patchHistory,
                ReadOptionalString(root, "effectiveXmlSha256") ?? string.Empty);
            if (definition.IsAbstract)
                continue;
            if (!result.TryGetValue(defName, out var matches))
                result.Add(defName, matches = []);
            matches.Add(definition);
        }
        return result;
    }

    private static string? ReadOptionalString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;

    private static string? ExtractDefTypeHint(string hint)
    {
        const string suffix = " (field-name hint)";
        if (!hint.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            return null;
        var value = hint[..^suffix.Length].Trim();
        return value.Length == 0 || value.Equals("Unspecified Def type", StringComparison.OrdinalIgnoreCase)
            ? null : value;
    }

    private static string GetMajorMinorVersion(string gameVersion)
    {
        var parts = gameVersion.Trim().Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
            throw new ArgumentException("Game version must include major and minor components, such as 1.7.4985.");
        return parts[0] + "." + parts[1];
    }

    private static string? ChildValue(XElement element, string name) =>
        element.Elements().FirstOrDefault(child => child.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?.Value.Trim();

    private static string? AttributeValue(XElement element, string name) =>
        element.Attributes().FirstOrDefault(attribute => attribute.Name.LocalName.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?.Value.Trim();

    private static XDocument LoadSafeDocument(string path)
    {
        using var reader = XmlReader.Create(path, SafeXmlSettings());
        return XDocument.Load(reader, LoadOptions.None);
    }

    private static XmlReaderSettings SafeXmlSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreWhitespace = false,
        MaxCharactersInDocument = 256L * 1024 * 1024,
        MaxCharactersFromEntities = 1024
    };

    private static string HashFile(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static List<string> FindDuplicates(IEnumerable<string> values) => values
        .GroupBy(value => value, StringComparer.OrdinalIgnoreCase)
        .Where(group => group.Count() > 1)
        .Select(group => group.Key)
        .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
        .ToList();
}
