using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CSM.SaveAnalyzer;

internal sealed record FullXmlQueryResult(
    string SourceSha256,
    string InventoryFormatVersion,
    string? ClassFilter,
    string? PathFilter,
    long MatchedObjectCount,
    long IncludedObjectCount,
    long MatchedRecordCount,
    long ScannedRecordCount,
    long MatchedNormalizedRecordCount,
    long MatchedScalarCandidateCount,
    long MatchedCollectionCandidateCount);

internal static class FullXmlQuery
{
    public static FullXmlQueryResult Run(string inventoryPath, string outputPath,
        string? classFilter, string? pathFilter)
    {
        if (string.IsNullOrWhiteSpace(classFilter) && string.IsNullOrWhiteSpace(pathFilter))
            throw new ArgumentException("At least one of --class or --path is required.");
        if (pathFilter is not null && !pathFilter.StartsWith("/", StringComparison.Ordinal))
            throw new ArgumentException("--path must be an absolute structural path beginning with '/'.");

        bool created = false;
        try
        {
            using var archive = ZipFile.OpenRead(inventoryPath);
            using var manifestStream = RequiredEntry(archive, "manifest.json").Open();
            using var manifest = JsonDocument.Parse(manifestStream);
            var root = manifest.RootElement;
            var formatVersion = RequiredString(root, "FormatVersion");
            if (formatVersion is not ("1.4" or "1.5"))
                throw new InvalidDataException($"Unsupported full XML inventory format: {formatVersion}.");
            var sourceHash = RequiredString(root, "SourceSha256");
            var eventCount = RequiredInt64(root, "Events");
            var normalizedRecordCount = RequiredInt64(root, "NormalizedModelRecords");
            if (normalizedRecordCount != eventCount)
                throw new InvalidDataException("Manifest event and normalized record counts disagree.");
            VerifyEntry(archive, "source.rws", sourceHash, RequiredInt64(root, "SourceBytes"), null);
            VerifyEntry(archive, "xml-events.jsonl", RequiredString(root, "EventsSha256"),
                RequiredInt64(root, "EventsBytes"), eventCount);
            VerifyEntry(archive, "normalized-records.jsonl", RequiredString(root, "NormalizedModelSha256"),
                RequiredInt64(root, "NormalizedModelBytes"), normalizedRecordCount);
            VerifyEntry(archive, "object-candidates.jsonl", RequiredString(root, "ObjectIndexSha256"),
                RequiredInt64(root, "ObjectIndexBytes"), RequiredInt64(root, "ObjectIndexRecords"));
            VerifyEntry(archive, "scalar-candidates.jsonl", RequiredString(root, "ScalarIndexSha256"),
                RequiredInt64(root, "ScalarIndexBytes"), RequiredInt64(root, "ScalarIndexRecords"));
            VerifyEntry(archive, "collection-candidates.jsonl", RequiredString(root, "CollectionIndexSha256"),
                RequiredInt64(root, "CollectionIndexBytes"), RequiredInt64(root, "CollectionIndexRecords"));
            if (formatVersion == "1.5")
                VerifyEntry(archive, "field-path-statistics.jsonl", RequiredString(root, "FieldPathIndexSha256"),
                    RequiredInt64(root, "FieldPathIndexBytes"), RequiredInt64(root, "FieldPathIndexRecords"));

            using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            created = true;
            using var writer = new StreamWriter(output, new UTF8Encoding(false));
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "query-header",
                inventoryFormatVersion = formatVersion,
                sourceSha256 = sourceHash,
                classFilter,
                pathFilter,
                matchingRule = "Exact candidate class filter; structural field-path prefix filter; candidate object ancestors are included in path-only queries and descendants are included for class-filtered object queries."
            }));

            var selectedObjectIds = new HashSet<long>();
            var seenObjectIds = new HashSet<long>();
            long matchedObjects = 0, includedObjects = 0;
            using (var objectIndex = RequiredEntry(archive, "object-candidates.jsonl").Open())
            using (var reader = new StreamReader(objectIndex, Encoding.UTF8, true))
            {
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    using var document = JsonDocument.Parse(line);
                    var item = document.RootElement;
                    var objectId = RequiredInt64(item, "objectNodeId");
                    if (!seenObjectIds.Add(objectId))
                        throw new InvalidDataException($"Duplicate object candidate node ID: {objectId}.");
                    long? parentObjectId = item.GetProperty("parentObjectNodeId").ValueKind == JsonValueKind.Null
                        ? null : item.GetProperty("parentObjectNodeId").GetInt64();
                    if (parentObjectId is not null && !seenObjectIds.Contains(parentObjectId.Value))
                        throw new InvalidDataException($"Object candidate parent {parentObjectId} was not indexed before its child.");

                    var className = RequiredString(item, "classNameCandidate");
                    var fieldPath = RequiredString(item, "fieldPath");
                    var classMatches = classFilter is null ||
                        string.Equals(className, classFilter, StringComparison.Ordinal);
                    var pathIntersects = pathFilter is null ||
                        IsPathWithin(fieldPath, pathFilter) || IsPathWithin(pathFilter, fieldPath);
                    var isMatch = classMatches && pathIntersects;
                    var isDescendant = classFilter is not null && parentObjectId is not null &&
                        selectedObjectIds.Contains(parentObjectId.Value) && pathIntersects;
                    if (!isMatch && !isDescendant) continue;

                    selectedObjectIds.Add(objectId);
                    includedObjects++;
                    if (isMatch) matchedObjects++;
                    writer.WriteLine(JsonSerializer.Serialize(new
                    {
                        recordType = "query-object",
                        objectNodeId = objectId,
                        parentObjectNodeId = parentObjectId,
                        classNameCandidate = className,
                        fieldPath,
                        namespaceUri = item.GetProperty("namespaceUri").GetString(),
                        matchedByFilter = isMatch
                    }));
                }
            }

            long scannedRecords = 0, matchedRecords = 0;
            long matchedNormalized = 0, matchedScalars = 0, matchedCollections = 0;
            void CopyMatchingRecords(string entryName, bool requiresOwner, string recordType)
            {
                using var records = RequiredEntry(archive, entryName).Open();
                using var reader = new StreamReader(records, Encoding.UTF8, true);
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    scannedRecords++;
                    using var document = JsonDocument.Parse(line);
                    var item = document.RootElement;
                    if (classFilter is not null && requiresOwner &&
                        (!item.TryGetProperty("nearestObjectNodeId", out var owner) ||
                         owner.ValueKind == JsonValueKind.Null ||
                         !selectedObjectIds.Contains(owner.GetInt64())))
                        continue;
                    if (pathFilter is not null &&
                        (!item.TryGetProperty("fieldPath", out var recordPath) ||
                         recordPath.ValueKind != JsonValueKind.String ||
                         !IsPathWithin(recordPath.GetString()!, pathFilter)))
                        continue;
                    writer.WriteLine(line);
                    matchedRecords++;
                    if (recordType == "normalized") matchedNormalized++;
                    else if (recordType == "scalar") matchedScalars++;
                    else if (recordType == "collection") matchedCollections++;
                }
            }
            CopyMatchingRecords("normalized-records.jsonl", true, "normalized");
            CopyMatchingRecords("scalar-candidates.jsonl", true, "scalar");
            CopyMatchingRecords("collection-candidates.jsonl", true, "collection");

            var result = new FullXmlQueryResult(sourceHash, formatVersion, classFilter, pathFilter,
                matchedObjects, includedObjects, matchedRecords, scannedRecords,
                matchedNormalized, matchedScalars, matchedCollections);
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "query-summary",
                result.SourceSha256,
                result.InventoryFormatVersion,
                result.ClassFilter,
                result.PathFilter,
                result.MatchedObjectCount,
                result.IncludedObjectCount,
                result.MatchedRecordCount,
                result.ScannedRecordCount,
                result.MatchedNormalizedRecordCount,
                result.MatchedScalarCandidateCount,
                result.MatchedCollectionCandidateCount
            }));
            writer.Flush();
            return result;
        }
        catch
        {
            if (created && File.Exists(outputPath)) File.Delete(outputPath);
            throw;
        }
    }

    private static bool IsPathWithin(string candidate, string prefix)
    {
        var normalizedPrefix = prefix.Length > 1 ? prefix.TrimEnd('/') : prefix;
        return string.Equals(candidate, normalizedPrefix, StringComparison.Ordinal) ||
            candidate.StartsWith(normalizedPrefix == "/" ? "/" : normalizedPrefix + "/", StringComparison.Ordinal);
    }

    private static ZipArchiveEntry RequiredEntry(ZipArchive archive, string name) =>
        archive.GetEntry(name) ?? throw new InvalidDataException($"Missing inventory entry: {name}.");

    private static string RequiredString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
            throw new InvalidDataException($"Missing or invalid manifest field: {name}.");
        return value.GetString()!;
    }

    private static long RequiredInt64(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || !value.TryGetInt64(out var result) || result < 0)
            throw new InvalidDataException($"Missing or invalid manifest field: {name}.");
        return result;
    }

    private static void VerifyEntry(ZipArchive archive, string name, string expectedHash,
        long expectedBytes, long? expectedLines)
    {
        var entry = RequiredEntry(archive, name);
        using var stream = entry.Open();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long bytes = 0, lines = 0;
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            hash.AppendData(buffer, 0, read);
            bytes += read;
            for (var i = 0; i < read; i++) if (buffer[i] == 10) lines++;
        }
        if (bytes != expectedBytes || (expectedLines is not null && lines != expectedLines.Value) ||
            !string.Equals(Convert.ToHexString(hash.GetHashAndReset()), expectedHash, StringComparison.Ordinal))
            throw new InvalidDataException($"Inventory entry failed integrity/count verification: {name}.");
    }
}
