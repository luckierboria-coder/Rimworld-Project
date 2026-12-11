using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CSM.SaveAnalyzer;

internal sealed record FullXmlFieldStatisticsResult(
    string SourceSha256,
    string InventoryFormatVersion,
    string? ClassFilter,
    string? PathFilter,
    long ScannedFieldPathRecords,
    long MatchedFieldPathRecords);

internal static class FullXmlFieldStatistics
{
    public static FullXmlFieldStatisticsResult Run(string inventoryPath, string outputPath,
        string? classFilter, string? pathFilter)
    {
        if (pathFilter is not null && !pathFilter.StartsWith("/", StringComparison.Ordinal))
            throw new ArgumentException("--path must be an absolute structural path beginning with '/'.");
        bool created = false;
        try
        {
            using var archive = ZipFile.OpenRead(inventoryPath);
            using var manifestStream = RequiredEntry(archive, "manifest.json").Open();
            using var manifest = JsonDocument.Parse(manifestStream);
            var root = manifest.RootElement;
            var version = RequiredString(root, "FormatVersion");
            if (version != "1.5")
                throw new InvalidDataException($"Field path statistics require inventory format 1.5; found {version}.");
            var sourceHash = RequiredString(root, "SourceSha256");
            var entry = RequiredEntry(archive, "field-path-statistics.jsonl");
            using (var verify = entry.Open())
            using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var buffer = new byte[81920];
                long bytes = 0, lines = 0;
                int read;
                while ((read = verify.Read(buffer, 0, buffer.Length)) > 0)
                {
                    hash.AppendData(buffer, 0, read);
                    bytes += read;
                    for (var i = 0; i < read; i++) if (buffer[i] == 10) lines++;
                }
                if (bytes != RequiredInt64(root, "FieldPathIndexBytes") ||
                    lines != RequiredInt64(root, "FieldPathIndexRecords") ||
                    Convert.ToHexString(hash.GetHashAndReset()) != RequiredString(root, "FieldPathIndexSha256"))
                    throw new InvalidDataException("Field path statistics index integrity/count verification failed.");
            }

            using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            created = true;
            using var writer = new StreamWriter(output, new UTF8Encoding(false));
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "field-statistics-query-header",
                inventoryFormatVersion = version,
                sourceSha256 = sourceHash,
                classFilter,
                pathFilter,
                matchingRule = "Exact candidate Class filter and structural field-path prefix filter; all counts are XML evidence, not verified runtime field semantics."
            }));
            long scanned = 0, matched = 0;
            using (var stream = RequiredEntry(archive, "field-path-statistics.jsonl").Open())
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    scanned++;
                    using var document = JsonDocument.Parse(line);
                    var item = document.RootElement;
                    var fieldPath = RequiredString(item, "fieldPath");
                    var className = item.GetProperty("nearestObjectClassCandidate").ValueKind == JsonValueKind.Null
                        ? null : item.GetProperty("nearestObjectClassCandidate").GetString();
                    if (classFilter is not null &&
                        !string.Equals(className, classFilter, StringComparison.Ordinal))
                        continue;
                    if (pathFilter is not null && !IsPathWithin(fieldPath, pathFilter))
                        continue;
                    writer.WriteLine(line);
                    matched++;
                }
            }
            var result = new FullXmlFieldStatisticsResult(sourceHash, version, classFilter, pathFilter, scanned, matched);
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "field-statistics-query-summary",
                result.SourceSha256,
                result.InventoryFormatVersion,
                result.ClassFilter,
                result.PathFilter,
                result.ScannedFieldPathRecords,
                result.MatchedFieldPathRecords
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
            throw new InvalidDataException($"Missing or invalid field: {name}.");
        return value.GetString()!;
    }

    private static long RequiredInt64(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || !value.TryGetInt64(out var result) || result < 0)
            throw new InvalidDataException($"Missing or invalid field: {name}.");
        return result;
    }
}
