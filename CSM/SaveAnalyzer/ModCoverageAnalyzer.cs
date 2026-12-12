using System.Text;
using System.Text.Json;

namespace CSM.SaveAnalyzer;

internal static partial class DefCatalogAnalyzer
{
    private sealed record ModAssemblyCatalogEntry(
        string RelativePath,
        string? PackageId,
        string AssemblyName,
        string AssemblyVersion,
        string Sha256,
        string ModuleVersionId);

    private sealed record ModCoverageResult(
        int PackageRecordCount,
        int DuplicatePackageIdCount,
        int MissingActivePackageRootCount,
        int AmbiguousActivePackageRootCount,
        int ActivePackagesWithoutDefSourcesCount,
        int ActiveAssemblyDllFileCount,
        int AssemblyCatalogMatchedDllCount,
        int AssemblyCatalogUnmatchedDllCount,
        int AssemblyCatalogExpectedAssemblyCount,
        int AssemblyCatalogExpectedAssembliesMissingFromRootCount,
        int AssemblyCatalogCount,
        bool AssemblyCatalogComplete,
        List<string> AssemblyCatalogSha256,
        string Path);

    private static ModCoverageResult AnalyzeModCoverage(
        IReadOnlyList<ModRoot> discoveredRoots,
        IReadOnlyList<string> embeddedModIds,
        IReadOnlyList<string> activeModIds,
        bool loadOrderMatchesConfig,
        IReadOnlyList<(ModRoot Root, ContentFolder Folder, int PackageOrder)> activeContentFolders,
        IReadOnlyList<string> assemblyCatalogPaths,
        string outputPrefix,
        List<object> issues)
    {
        var catalogHashes = new Dictionary<string, List<ModAssemblyCatalogEntry>>(StringComparer.OrdinalIgnoreCase);
        var catalogHashesSeen = new List<string>();
        var assemblyCatalogComplete = assemblyCatalogPaths.Count > 0;

        foreach (var suppliedCatalogPath in assemblyCatalogPaths)
        {
            var catalogPath = Path.GetFullPath(suppliedCatalogPath);
            try
            {
                if (!File.Exists(catalogPath))
                    throw new FileNotFoundException("Assembly catalog JSONL was not found.", catalogPath);

                var manifestPath = catalogPath.EndsWith(".assemblies.jsonl", StringComparison.OrdinalIgnoreCase)
                    ? catalogPath[..^".assemblies.jsonl".Length] + ".manifest.json"
                    : string.Empty;
                if (manifestPath.Length == 0 || !File.Exists(manifestPath))
                    throw new InvalidDataException("The assembly catalog must have its sibling .manifest.json file.");

                var actualSha256 = HashFile(catalogPath);
                var actualBytes = new FileInfo(catalogPath).Length;
                long expectedBytes;
                int expectedRecords;
                string expectedSha256;
                using (var manifestDocument = JsonDocument.Parse(File.ReadAllText(manifestPath, Encoding.UTF8)))
                {
                    var assemblyEvidence = manifestDocument.RootElement.GetProperty("records").GetProperty("assemblies");
                    expectedBytes = assemblyEvidence.GetProperty("bytes").GetInt64();
                    expectedRecords = assemblyEvidence.GetProperty("recordCount").GetInt32();
                    expectedSha256 = assemblyEvidence.GetProperty("sha256").GetString() ?? string.Empty;
                }
                if (actualBytes != expectedBytes ||
                    !actualSha256.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Assembly catalog byte count or SHA-256 does not match its manifest.");

                var rowsRead = 0;
                using var reader = new StreamReader(catalogPath, Encoding.UTF8, true);
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    using var document = JsonDocument.Parse(line);
                    var row = document.RootElement;
                    var sha256 = ReadOptionalString(row, "Sha256");
                    var assemblyName = ReadOptionalString(row, "AssemblyName");
                    var assemblyVersion = ReadOptionalString(row, "AssemblyVersion");
                    var relativePath = ReadOptionalString(row, "relativePath");
                    var packageId = ReadOptionalString(row, "PackageId");
                    var mvid = ReadOptionalString(row, "ModuleVersionId");
                    if (string.IsNullOrWhiteSpace(sha256) || sha256.Length != 64 ||
                        string.IsNullOrWhiteSpace(assemblyName) ||
                        string.IsNullOrWhiteSpace(assemblyVersion) ||
                        string.IsNullOrWhiteSpace(relativePath))
                        throw new InvalidDataException("An assembly catalog row is missing identity or SHA-256 fields.");

                    if (!catalogHashes.TryGetValue(sha256, out var entries))
                        catalogHashes.Add(sha256, entries = []);
                    entries.Add(new ModAssemblyCatalogEntry(relativePath, packageId, assemblyName, assemblyVersion,
                        sha256, mvid ?? string.Empty));
                    rowsRead++;
                }
                if (rowsRead != expectedRecords)
                    throw new InvalidDataException("Assembly catalog record count does not match its manifest.");
                catalogHashesSeen.Add(actualSha256);
            }
            catch (Exception ex)
            {
                assemblyCatalogComplete = false;
                issues.Add(new
                {
                    status = "assembly-catalog-unreadable-or-unverified",
                    sourceFile = Path.GetFileName(catalogPath),
                    exceptionType = ex.GetType().FullName,
                    message = ex.Message
                });
            }
        }

        var rootsByPackage = discoveredRoots
            .GroupBy(root => root.PackageId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key,
                group => group.OrderBy(root => root.Path, StringComparer.OrdinalIgnoreCase).ToList(),
                StringComparer.OrdinalIgnoreCase);
        var activeSet = new HashSet<string>(activeModIds, StringComparer.OrdinalIgnoreCase);
        var saveSet = new HashSet<string>(embeddedModIds, StringComparer.OrdinalIgnoreCase);
        var duplicateSaveSet = new HashSet<string>(FindDuplicates(embeddedModIds), StringComparer.OrdinalIgnoreCase);
        var duplicateConfigSet = new HashSet<string>(FindDuplicates(activeModIds), StringComparer.OrdinalIgnoreCase);
        var packageIds = activeModIds.Concat(discoveredRoots.Select(root => root.PackageId))
            .Where(packageId => !string.IsNullOrWhiteSpace(packageId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var duplicatePackageIdCount = rootsByPackage.Count(pair => pair.Value.Count > 1);
        var missingActiveRootCount = activeModIds.Count(packageId =>
            !rootsByPackage.TryGetValue(packageId, out var roots) || roots.Count == 0);
        var ambiguousActiveRootCount = activeModIds.Count(packageId =>
            rootsByPackage.TryGetValue(packageId, out var roots) && roots.Count > 1);
        var activePackagesWithoutDefSourcesCount = 0;
        var activeAssemblyDllFileCount = 0;
        var assemblyCatalogMatchedDllCount = 0;
        var assemblyCatalogUnmatchedDllCount = 0;
        var assemblyCatalogExpectedAssemblyCount = 0;
        var assemblyCatalogExpectedAssembliesMissingFromRootCount = 0;
        var outputPath = outputPrefix + ".mod-coverage.jsonl";

        using (var writer = new StreamWriter(outputPath, false, new UTF8Encoding(false)))
        {
            foreach (var packageId in packageIds)
            {
                var isActive = activeSet.Contains(packageId);
                rootsByPackage.TryGetValue(packageId, out var rootCandidates);
                rootCandidates ??= [];
                var rootStatus = !isActive ? "discovered-inactive-root" :
                    rootCandidates.Count == 0 ? "active-root-missing" :
                    rootCandidates.Count > 1 ? "active-root-ambiguous" : "active-root-matched";
                var rootRows = new List<object>();
                var packageDefFiles = 0;
                var packagePatchFiles = 0;
                var packageAssemblyFiles = 0;
                var packageAssemblyMatched = 0;
                var packageAssemblyUnmatched = 0;
                var packageExpectedAssemblyCount = 0;
                var packageExpectedAssembliesMissing = 0;

                foreach (var root in rootCandidates)
                {
                    List<(ModRoot Root, ContentFolder Folder, int PackageOrder)> selectedFolders = isActive
                        ? activeContentFolders.Where(item =>
                            item.Root.PackageId.Equals(packageId, StringComparison.OrdinalIgnoreCase) &&
                            item.Root.Path.Equals(root.Path, StringComparison.OrdinalIgnoreCase))
                            .OrderBy(item => item.PackageOrder)
                            .ThenBy(item => item.Folder.RelativePath, StringComparer.OrdinalIgnoreCase)
                            .ToList()
                        : [];

                    var defFiles = selectedFolders
                        .SelectMany(item => EnumerateXmlFiles(Path.Combine(item.Folder.FullPath, "Defs")))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
                    var patchFiles = selectedFolders
                        .SelectMany(item => EnumerateXmlFiles(Path.Combine(item.Folder.FullPath, "Patches")))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();

                    var assemblyDirectories = new List<string> { Path.Combine(root.Path, "Assemblies") };
                    assemblyDirectories.AddRange(selectedFolders.Select(item =>
                        Path.Combine(item.Folder.FullPath, "Assemblies")));
                    var assemblyFiles = assemblyDirectories
                        .Where(Directory.Exists)
                        .SelectMany(directory => Directory.EnumerateFiles(directory, "*.dll", SearchOption.AllDirectories))
                        .Select(Path.GetFullPath)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var assemblyFileRows = new List<object>();
                    var localAssemblyHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var matched = 0;
                    var unmatched = 0;
                    foreach (var assemblyFile in assemblyFiles)
                    {
                        try
                        {
                            var sha256 = HashFile(assemblyFile);
                            localAssemblyHashes.Add(sha256);
                            List<ModAssemblyCatalogEntry> catalogMatches;
                            if (catalogHashes.TryGetValue(sha256, out var entries))
                                catalogMatches = entries;
                            else
                                catalogMatches = [];
                            if (assemblyCatalogPaths.Count > 0)
                            {
                                if (catalogMatches.Count > 0)
                                    matched++;
                                else
                                    unmatched++;
                            }
                            assemblyFileRows.Add(new
                            {
                                relativePath = Path.GetRelativePath(root.Path, assemblyFile).Replace('\\', '/'),
                                fileName = Path.GetFileName(assemblyFile),
                                sha256,
                                catalogMatched = assemblyCatalogPaths.Count > 0 && catalogMatches.Count > 0,
                                catalogMatches = catalogMatches.Select(entry => new
                                {
                                    entry.AssemblyName,
                                    entry.AssemblyVersion,
                                    entry.ModuleVersionId,
                                    entry.RelativePath
                                }).ToList()
                            });
                        }
                        catch (Exception ex)
                        {
                            unmatched++;
                            issues.Add(new
                            {
                                status = "mod-assembly-file-unreadable",
                                packageId,
                                fileName = Path.GetFileName(assemblyFile),
                                exceptionType = ex.GetType().FullName,
                                message = ex.Message
                            });
                        }
                    }

                    var expectedCatalogAssemblies = catalogHashes.Values
                        .SelectMany(entries => entries)
                        .Where(entry => entry.PackageId is not null &&
                            entry.PackageId.Equals(root.PackageId, StringComparison.OrdinalIgnoreCase))
                        .GroupBy(entry => entry.Sha256, StringComparer.OrdinalIgnoreCase)
                        .Select(group => group.First())
                        .ToList();
                    var expectedMissing = expectedCatalogAssemblies.Count(entry =>
                        !localAssemblyHashes.Contains(entry.Sha256));
                    packageExpectedAssemblyCount += expectedCatalogAssemblies.Count;
                    packageExpectedAssembliesMissing += assemblyCatalogComplete ? expectedMissing : 0;

                    var assemblyCoverageStatus = assemblyCatalogPaths.Count == 0
                        ? "assembly-catalog-not-supplied"
                        : !assemblyCatalogComplete
                            ? "assembly-catalog-incomplete"
                            : expectedMissing > 0
                                ? "catalog-expected-assemblies-not-present-in-root"
                                : assemblyFiles.Count == 0
                                    ? "no-assembly-files-observed"
                                    : unmatched > 0
                                        ? "assembly-files-not-matched-to-supplied-catalog"
                                        : "all-assembly-files-matched-to-supplied-catalog";
                    var defSourceStatus = !isActive
                        ? "inactive-root-def-sources-not-load-order-selected"
                        : defFiles.Count == 0 ? "no-def-source-files-observed" : "def-source-files-present";

                    packageDefFiles += defFiles.Count;
                    packagePatchFiles += patchFiles.Count;
                    packageAssemblyFiles += assemblyFiles.Count;
                    packageAssemblyMatched += matched;
                    packageAssemblyUnmatched += unmatched;

                    rootRows.Add(new
                    {
                        rootName = Path.GetFileName(root.Path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                        root.AboutSha256,
                        root.ModName,
                        selectedContentFolders = selectedFolders.Select(item => item.Folder.RelativePath).ToList(),
                        defSourceStatus,
                        defXmlFileCount = defFiles.Count,
                        patchXmlFileCount = patchFiles.Count,
                        assemblyCoverageStatus,
                        assemblyDllFileCount = assemblyFiles.Count,
                        assemblyCatalogMatchedDllCount = matched,
                        assemblyCatalogUnmatchedDllCount = unmatched,
                        assemblyCatalogExpectedAssemblyCount = expectedCatalogAssemblies.Count,
                        assemblyCatalogExpectedAssembliesMissingFromRootCount = assemblyCatalogComplete ? expectedMissing : 0,
                        assemblyFiles = assemblyFileRows
                    });
                }

                if (isActive)
                {
                    activeAssemblyDllFileCount += packageAssemblyFiles;
                    assemblyCatalogMatchedDllCount += packageAssemblyMatched;
                    assemblyCatalogUnmatchedDllCount += packageAssemblyUnmatched;
                    assemblyCatalogExpectedAssemblyCount += packageExpectedAssemblyCount;
                    assemblyCatalogExpectedAssembliesMissingFromRootCount += packageExpectedAssembliesMissing;
                    if (rootCandidates.Count == 1 && packageDefFiles == 0)
                        activePackagesWithoutDefSourcesCount++;
                }

                writer.WriteLine(JsonSerializer.Serialize(new
                {
                    recordType = "mod-package-coverage",
                    packageId,
                    active = isActive,
                    packageOrder = isActive ? activeModIds.ToList().FindIndex(id =>
                        id.Equals(packageId, StringComparison.OrdinalIgnoreCase)) : (int?)null,
                    saveEmbeddedOrder = saveSet.Contains(packageId) ? embeddedModIds.ToList().FindIndex(id =>
                        id.Equals(packageId, StringComparison.OrdinalIgnoreCase)) : (int?)null,
                    presentInSaveEmbeddedList = saveSet.Contains(packageId),
                    presentInModsConfig = isActive,
                    duplicateInSaveEmbeddedList = duplicateSaveSet.Contains(packageId),
                    duplicateInModsConfig = duplicateConfigSet.Contains(packageId),
                    loadOrderMatchesConfig,
                    rootStatus,
                    rootMatchCount = rootCandidates.Count,
                    duplicatePackageId = rootCandidates.Count > 1,
                    defSourceFileCount = packageDefFiles,
                    patchSourceFileCount = packagePatchFiles,
                    assemblyDllFileCount = packageAssemblyFiles,
                    assemblyCatalogMatchedDllCount = packageAssemblyMatched,
                    assemblyCatalogUnmatchedDllCount = packageAssemblyUnmatched,
                    assemblyCatalogExpectedAssemblyCount = packageExpectedAssemblyCount,
                    assemblyCatalogExpectedAssembliesMissingFromRootCount = packageExpectedAssembliesMissing,
                    roots = rootRows
                }));
            }
        }

        return new ModCoverageResult(
            packageIds.Count,
            duplicatePackageIdCount,
            missingActiveRootCount,
            ambiguousActiveRootCount,
            activePackagesWithoutDefSourcesCount,
            activeAssemblyDllFileCount,
            assemblyCatalogMatchedDllCount,
            assemblyCatalogUnmatchedDllCount,
            assemblyCatalogExpectedAssemblyCount,
            assemblyCatalogExpectedAssembliesMissingFromRootCount,
            assemblyCatalogPaths.Count,
            assemblyCatalogComplete,
            catalogHashesSeen,
            outputPath);
    }

    private static IEnumerable<string> EnumerateXmlFiles(string directory)
    {
        if (!Directory.Exists(directory))
            return [];
        return Directory.EnumerateFiles(directory, "*.xml", SearchOption.AllDirectories);
    }
}
