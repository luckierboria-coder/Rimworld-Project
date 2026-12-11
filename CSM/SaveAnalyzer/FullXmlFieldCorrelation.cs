using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CSM.SaveAnalyzer;

internal sealed record FullXmlFieldCorrelationResult(
    string SourceSha256,
    string CatalogAssemblyName,
    string CatalogAssemblyVersion,
    string CatalogAssemblySha256,
    long ScannedNormalizedRecords,
    long CorrelatedXmlFieldNodes,
    long ExactClassMatches,
    long SimpleNameClassCandidates,
    long UnresolvedClassCandidates,
    long MatchedFieldNames,
    long MatchedPropertyNames,
    long UnmatchedMemberNames,
    string CatalogSourceKind,
    int CatalogAssemblyCount,
    int CatalogTypeDefinitionCount);

internal static class FullXmlFieldCorrelation
{
    private sealed record CatalogProvenance(string AssemblyName, string AssemblyVersion,
        string AssemblySha256, string ModuleVersionId, string RelativePath);
    private sealed record MemberCandidate(string Kind, string DeclaredType, string Attributes,
        string DeclaringType, int InheritanceDepth, CatalogProvenance Provenance);
    private sealed class TypeCandidate(string fullName, string baseType, CatalogProvenance provenance)
    {
        public string FullName { get; } = fullName;
        public string BaseType { get; } = baseType;
        public CatalogProvenance Provenance { get; } = provenance;
        public Dictionary<string, List<MemberCandidate>> Members { get; } = new(StringComparer.Ordinal);
    }
    private sealed record CatalogLoadResult(string SourceKind, string AssemblyName, string AssemblyVersion,
        string Sha256, int AssemblyCount, int TypeCount,
        Dictionary<string, List<TypeCandidate>> ExactTypes,
        Dictionary<string, List<TypeCandidate>> SimpleTypes);

    public static FullXmlFieldCorrelationResult Run(string inventoryPath, string catalogPath, string outputPath)
    {
        bool created = false;
        try
        {
            using var archive = ZipFile.OpenRead(inventoryPath);
            using var manifestStream = RequiredEntry(archive, "manifest.json").Open();
            using var manifest = JsonDocument.Parse(manifestStream);
            var manifestRoot = manifest.RootElement;
            var formatVersion = RequiredString(manifestRoot, "FormatVersion");
            if (formatVersion != "1.5")
                throw new InvalidDataException($"Field correlation requires inventory format 1.5; found {formatVersion}.");
            var sourceHash = RequiredString(manifestRoot, "SourceSha256");
            var normalizedEntry = RequiredEntry(archive, "normalized-records.jsonl");
            VerifyEntry(normalizedEntry, RequiredString(manifestRoot, "NormalizedModelSha256"),
                RequiredInt64(manifestRoot, "NormalizedModelBytes"),
                RequiredInt64(manifestRoot, "NormalizedModelRecords"));

            var catalog = LoadCatalog(catalogPath);
            var assemblyName = catalog.AssemblyName;
            var assemblyVersion = catalog.AssemblyVersion;
            var assemblyHash = catalog.Sha256;
            var exactTypes = catalog.ExactTypes;
            var simpleTypes = catalog.SimpleTypes;

            using var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            created = true;
            using var writer = new StreamWriter(output, new UTF8Encoding(false));
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "field-correlation-header",
                inventoryFormatVersion = formatVersion,
                sourceSha256 = sourceHash,
                catalogAssemblyName = assemblyName,
                catalogAssemblyVersion = assemblyVersion,
                catalogAssemblySha256 = assemblyHash,
                catalogSourceKind = catalog.SourceKind,
                catalogAssemblyCount = catalog.AssemblyCount,
                catalogTypeDefinitionCount = catalog.TypeCount,
                matchingRule = "Unique exact CLR type names and exact field/property names are preferred. Duplicate exact definitions and non-unique simple names remain ambiguous; no arbitrary assembly/type winner is selected. This is metadata correlation only, not proof of Scribe binding."
            }));

            long scanned = 0, correlated = 0, exactClass = 0, simpleClass = 0, unresolvedClass = 0;
            long matchedFields = 0, matchedProperties = 0, unmatchedMembers = 0;
            using (var stream = normalizedEntry.Open())
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    scanned++;
                    using var document = JsonDocument.Parse(line);
                    var item = document.RootElement;
                    if (RequiredString(item, "recordType") != "xml-node") continue;
                    var nodeType = RequiredString(item, "nodeType");
                    if (nodeType is not ("Element" or "Attribute")) continue;
                    if (item.TryGetProperty("candidateObjectClass", out var candidateObject) &&
                        candidateObject.ValueKind == JsonValueKind.String) continue;
                    if (!item.TryGetProperty("fieldName", out var fieldElement) ||
                        fieldElement.ValueKind != JsonValueKind.String) continue;
                    var fieldName = fieldElement.GetString()!;
                    if (fieldName.Equals("Class", StringComparison.Ordinal)) continue;

                    var fieldPath = RequiredString(item, "fieldPath");
                    var className = item.TryGetProperty("nearestObjectClassCandidate", out var classElement) &&
                        classElement.ValueKind == JsonValueKind.String ? classElement.GetString() : null;
                    var sourceNodeId = RequiredInt64(item, "sourceNodeId");
                    var namespaceUri = OptionalString(item, "namespaceUri");
                    correlated++;

                    TypeCandidate? type = null;
                    string classMatchStatus;
                    if (className is null)
                    {
                        classMatchStatus = "no-owner-class-candidate";
                        unresolvedClass++;
                    }
                    else if (exactTypes.TryGetValue(className, out var exactMatches))
                    {
                        if (exactMatches.Count == 1)
                        {
                            type = exactMatches[0];
                            classMatchStatus = "exact-type-name";
                            exactClass++;
                        }
                        else
                        {
                            classMatchStatus = "ambiguous-exact-type-name";
                            unresolvedClass++;
                        }
                    }
                    else
                    {
                        var simpleName = className[(className.LastIndexOf('.') + 1)..];
                        if (simpleTypes.TryGetValue(simpleName, out var matches))
                        {
                            if (matches.Count == 1)
                            {
                                type = matches[0];
                                classMatchStatus = "unique-simple-name-candidate";
                                simpleClass++;
                            }
                            else
                            {
                                classMatchStatus = "ambiguous-simple-name-candidate";
                                unresolvedClass++;
                            }
                        }
                        else
                        {
                            classMatchStatus = "type-not-found-in-catalog";
                            unresolvedClass++;
                        }
                    }

                    var memberMatches = new List<MemberCandidate>();
                    var inheritanceDepth = 0;
                    var visitedBaseTypes = new HashSet<string>(StringComparer.Ordinal);
                    var currentType = type;
                    var baseTypeResolutionStatus = type is null ? "not-applicable" : "root-no-base-type";
                    while (currentType is not null)
                    {
                        if (!visitedBaseTypes.Add(currentType.FullName))
                        {
                            baseTypeResolutionStatus = "base-type-cycle";
                            break;
                        }
                        if (currentType.Members.TryGetValue(fieldName, out var found))
                            memberMatches.AddRange(found.Select(member => member with
                            {
                                InheritanceDepth = inheritanceDepth
                            }));
                        if (string.IsNullOrWhiteSpace(currentType.BaseType))
                        {
                            baseTypeResolutionStatus = inheritanceDepth > 0 ? "resolved-to-root" : "root-no-base-type";
                            break;
                        }
                        if (inheritanceDepth >= 64)
                        {
                            baseTypeResolutionStatus = "base-type-depth-limit";
                            break;
                        }
                        if (!exactTypes.TryGetValue(currentType.BaseType, out var baseMatches))
                        {
                            baseTypeResolutionStatus = "base-type-not-in-catalog";
                            break;
                        }
                        if (baseMatches.Count != 1)
                        {
                            baseTypeResolutionStatus = "ambiguous-base-type";
                            break;
                        }
                        currentType = baseMatches[0];
                        inheritanceDepth++;
                        baseTypeResolutionStatus = "resolved";
                    }
                    var memberStatus = memberMatches.Count switch
                    {
                        0 => "member-name-not-found",
                        1 when memberMatches[0].Kind == "field" => "field-name-match",
                        1 => "property-name-match",
                        _ => "multiple-member-kind-matches"
                    };
                    if (memberMatches.Any(x => x.Kind == "field")) matchedFields++;
                    if (memberMatches.Any(x => x.Kind == "property")) matchedProperties++;
                    if (memberMatches.Count == 0) unmatchedMembers++;

                    writer.WriteLine(JsonSerializer.Serialize(new
                    {
                        recordType = "field-type-correlation",
                        sourceNodeId,
                        fieldPath,
                        fieldName,
                        nodeType,
                        namespaceUri,
                        classNameCandidate = className,
                        catalogTypeName = type?.FullName,
                        classMatchStatus,
                        baseTypeResolutionStatus,
                        typeSourceAssembly = type is null ? null : new
                        {
                            type.Provenance.AssemblyName,
                            type.Provenance.AssemblyVersion,
                            type.Provenance.AssemblySha256,
                            type.Provenance.ModuleVersionId,
                            type.Provenance.RelativePath
                        },
                        memberMatchStatus = memberStatus,
                        memberCandidates = memberMatches.Select(member => new
                        {
                            kind = member.Kind,
                            declaredType = member.DeclaredType,
                            attributes = member.Attributes,
                            declaringType = member.DeclaringType,
                            inheritanceDepth = member.InheritanceDepth,
                            declaringAssembly = new
                            {
                                member.Provenance.AssemblyName,
                                member.Provenance.AssemblyVersion,
                                member.Provenance.AssemblySha256,
                                member.Provenance.ModuleVersionId,
                                member.Provenance.RelativePath
                            }
                        }),
                        semanticStatus = "unverified-xml-to-clr-metadata-correlation"
                    }));
                }
            }
            var result = new FullXmlFieldCorrelationResult(sourceHash, assemblyName, assemblyVersion,
                assemblyHash, scanned, correlated, exactClass, simpleClass, unresolvedClass,
                matchedFields, matchedProperties, unmatchedMembers, catalog.SourceKind,
                catalog.AssemblyCount, catalog.TypeCount);
            writer.WriteLine(JsonSerializer.Serialize(new
            {
                recordType = "field-correlation-summary",
                result.SourceSha256,
                result.CatalogAssemblyName,
                result.CatalogAssemblyVersion,
                result.CatalogAssemblySha256,
                result.CatalogSourceKind,
                result.CatalogAssemblyCount,
                result.CatalogTypeDefinitionCount,
                result.ScannedNormalizedRecords,
                result.CorrelatedXmlFieldNodes,
                result.ExactClassMatches,
                result.SimpleNameClassCandidates,
                result.UnresolvedClassCandidates,
                result.MatchedFieldNames,
                result.MatchedPropertyNames,
                result.UnmatchedMemberNames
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

    private static CatalogLoadResult LoadCatalog(string catalogPath)
    {
        var exactTypes = new Dictionary<string, List<TypeCandidate>>(StringComparer.Ordinal);
        var simpleTypes = new Dictionary<string, List<TypeCandidate>>(StringComparer.Ordinal);
        var assemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var typeCount = 0;

        void AddType(JsonElement typeElement, CatalogProvenance provenance)
        {
            var fullName = RequiredString(typeElement, "FullName");
            var type = new TypeCandidate(fullName, OptionalString(typeElement, "BaseType"), provenance);
            if (typeElement.TryGetProperty("Fields", out var fields) && fields.ValueKind == JsonValueKind.Array)
            {
                foreach (var field in fields.EnumerateArray())
                    AddMember(type, RequiredString(field, "Name"),
                        new MemberCandidate("field", RequiredString(field, "FieldType"),
                            OptionalString(field, "Attributes"), fullName, 0, provenance));
            }
            if (typeElement.TryGetProperty("Properties", out var properties) && properties.ValueKind == JsonValueKind.Array)
            {
                foreach (var property in properties.EnumerateArray())
                    AddMember(type, RequiredString(property, "Name"),
                        new MemberCandidate("property", RequiredString(property, "PropertyType"),
                            OptionalString(property, "Attributes"), fullName, 0, provenance));
            }
            if (!exactTypes.TryGetValue(fullName, out var exact))
                exactTypes.Add(fullName, exact = []);
            exact.Add(type);
            var simpleName = fullName[(fullName.LastIndexOf('.') + 1)..];
            if (!simpleTypes.TryGetValue(simpleName, out var simple))
                simpleTypes.Add(simpleName, simple = []);
            simple.Add(type);
            assemblies.Add(provenance.AssemblyName + "|" + provenance.AssemblyVersion + "|" +
                provenance.AssemblySha256 + "|" + provenance.ModuleVersionId);
            typeCount++;
        }

        if (Path.GetExtension(catalogPath).Equals(".jsonl", StringComparison.OrdinalIgnoreCase))
        {
            using (var stream = File.OpenRead(catalogPath))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    using var document = JsonDocument.Parse(line);
                    var root = document.RootElement;
                    if (!root.TryGetProperty("sourceAssembly", out var source) ||
                        !root.TryGetProperty("type", out var typeElement))
                        throw new InvalidDataException("Assembly-set JSONL record must contain sourceAssembly and type.");
                    var provenance = new CatalogProvenance(
                        RequiredString(source, "AssemblyName"),
                        RequiredString(source, "AssemblyVersion"),
                        RequiredString(source, "Sha256"),
                        OptionalString(source, "ModuleVersionId"),
                        RequiredString(source, "relativePath"));
                    AddType(typeElement, provenance);
                }
            }
            if (typeCount == 0)
                throw new InvalidDataException("Assembly-set JSONL catalog contains no type definitions.");
            using var hashStream = File.OpenRead(catalogPath);
            var hash = Convert.ToHexString(SHA256.HashData(hashStream));
            return new CatalogLoadResult("assembly-set-jsonl", "<assembly-set>", "<multiple>",
                hash, assemblies.Count, typeCount, exactTypes, simpleTypes);
        }

        using (var stream = File.OpenRead(catalogPath))
        using (var document = JsonDocument.Parse(stream))
        {
            var root = document.RootElement;
            var assemblyName = RequiredString(root, "AssemblyName");
            var assemblyVersion = RequiredString(root, "AssemblyVersion");
            var assemblyHash = RequiredString(root, "Sha256");
            var moduleVersionId = OptionalString(root, "ModuleVersionId");
            if (!root.TryGetProperty("Types", out var types) || types.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Assembly catalog has no Types array.");
            var provenance = new CatalogProvenance(assemblyName, assemblyVersion, assemblyHash,
                moduleVersionId, Path.GetFileName(catalogPath));
            foreach (var type in types.EnumerateArray())
                AddType(type, provenance);
            if (typeCount == 0)
                throw new InvalidDataException("Assembly catalog contains no type definitions.");
            return new CatalogLoadResult("single-assembly-json", assemblyName, assemblyVersion,
                assemblyHash, 1, typeCount, exactTypes, simpleTypes);
        }
    }

    private static void AddMember(TypeCandidate type, string name, MemberCandidate candidate)
    {
        if (!type.Members.TryGetValue(name, out var list))
            type.Members.Add(name, list = []);
        list.Add(candidate);
    }

    private static void VerifyEntry(ZipArchiveEntry entry, string expectedHash, long expectedBytes, long expectedLines)
    {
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
        if (bytes != expectedBytes || lines != expectedLines ||
            Convert.ToHexString(hash.GetHashAndReset()) != expectedHash)
            throw new InvalidDataException("Normalized XML model integrity/count verification failed.");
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

    private static string OptionalString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty : string.Empty;

    private static long RequiredInt64(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || !value.TryGetInt64(out var result) || result < 0)
            throw new InvalidDataException($"Missing or invalid field: {name}.");
        return result;
    }
}
