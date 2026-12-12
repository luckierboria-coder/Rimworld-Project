using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CSM.SaveAnalyzer;

internal sealed record ScribeIlInspectionResult(
    string AssemblyName,
    string AssemblyVersion,
    string AssemblySha256,
    string ModuleVersionId,
    int MethodRecordCount,
    long InstructionCount,
    long StringLiteralCount,
    long ScribeCallCount,
    long DefDatabaseCallCount,
    long StateFieldAccessCount,
    int EnumConstantCount,
    int ApiCatalogMethodCount,
    int ApiCatalogEnumConstantCount,
    string? ApiCatalogPath,
    string? ApiCatalogSha256,
    int CallGraphRootCount,
    int CallGraphNodeCount,
    int CallGraphEdgeCount,
    int CallGraphIssueCount,
    bool CallGraphTruncated,
    string CallGraphPath,
    string CallGraphIssuesPath,
    string? CallGraphSha256,
    int IssueCount,
    string MethodsPath,
    string ManifestPath);

/// <summary>
/// Reads IL and metadata from a managed PE without loading or executing the inspected assembly.
/// Nearby literals/constants are evidence candidates only; they are not proven Scribe argument bindings.
/// </summary>
internal static partial class ScribeIlAnalyzer
{
    private sealed record MethodTarget(string DeclaringType, string Name, string Signature,
        List<string> ParameterTypes, List<string> ParameterNames, string ReturnType,
        bool HasThis, bool ReturnsValue, int GenericParameterCount, string ResolutionStatus, string? SourceAssemblyName,
        string? SourceAssemblyVersion, string? SourceAssemblySha256, string? SourceModuleVersionId,
        string? SourceRelativePath, List<string> SourceAssemblyCandidates)
    {
        public string Display => DeclaringType + "::" + Name;
        public int? MetadataToken { get; init; }
    }

    private sealed record FieldTarget(string DeclaringType, string Name)
    {
        public string Display => DeclaringType + "::" + Name;
    }

    private sealed record Instruction(
        int Offset,
        string OpCode,
        string? StringLiteral,
        int? IntegerConstant,
        string? TokenKind,
        string? TokenTarget,
        string? TokenSignature,
        List<string>? TokenParameterNames,
        MethodTarget? ResolvedMethod,
        OpCode OpCodeInfo,
        List<int> BranchTargets);
    private sealed record StackValue(string Kind, string? Value, int SourceOffset);
    private sealed record CallArgumentCandidate(int ParameterIndex, string ParameterName,
        string ParameterType, string ValueKind, string? Value, int SourceInstructionOffset,
        List<EnumValueCandidate> EnumValueCandidates);
    private sealed record CallArgumentAnalysis(string Status, List<CallArgumentCandidate> Arguments);
    private sealed record EnumValueCandidate(string EnumType, string Name, string AssemblyName,
        string AssemblyVersion, string AssemblySha256, string ModuleVersionId, string RelativePath);
    private sealed record ApiCatalog(
        Dictionary<string, List<MethodTarget>> Methods,
        Dictionary<string, List<EnumValueCandidate>> EnumConstants,
        string Sha256,
        int AssemblyCount,
        int TypeCount,
        int MethodCount,
        int EnumConstantCount);

    private static readonly HashSet<string> LifecycleMethodNames = new(StringComparer.Ordinal)
    {
        "ExposeData", "ResolveReferences", "PostLoadInit", "PostLoad", "PostExposeData", "FinalizeInit"
    };

    private static readonly IReadOnlyDictionary<ushort, OpCode> OpCodeMap =
        typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(OpCode))
            .Select(field => (OpCode)field.GetValue(null)!)
            .ToDictionary(opcode => unchecked((ushort)opcode.Value));

    public static ScribeIlInspectionResult Run(string assemblyPath, string outputPrefix, bool allMethods, string? apiCatalogPath = null)
    {
        var fullPath = Path.GetFullPath(assemblyPath);
        var info = new FileInfo(fullPath);
        if (!info.Exists) throw new FileNotFoundException("Assembly file not found.", fullPath);

        string assemblyHash;
        using (var hashStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            assemblyHash = Convert.ToHexString(SHA256.HashData(hashStream));

        var prefix = Path.GetFullPath(outputPrefix);
        var outputDirectory = Path.GetDirectoryName(prefix);
        if (!string.IsNullOrWhiteSpace(outputDirectory)) Directory.CreateDirectory(outputDirectory);
        var methodsPath = prefix + ".methods.jsonl";
        var issuesPath = prefix + ".issues.jsonl";
        var manifestPath = prefix + ".manifest.json";

        using var peStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var peReader = new PEReader(peStream);
        if (!peReader.HasMetadata) throw new BadImageFormatException("The PE file has no managed metadata.", fullPath);
        var reader = peReader.GetMetadataReader();
        if (!reader.IsAssembly) throw new BadImageFormatException("The PE metadata is not an assembly.", fullPath);

        var assembly = reader.GetAssemblyDefinition();
        var module = reader.GetModuleDefinition();
        var assemblyName = reader.GetString(assembly.Name);
        var assemblyVersion = assembly.Version.ToString();
        var mvid = module.Mvid.IsNil ? string.Empty : reader.GetGuid(module.Mvid).ToString("D");

        var localEnumConstants = ReadEnumConstants(reader, assemblyName, assemblyVersion, assemblyHash, mvid, info.Name);
        var apiCatalog = string.IsNullOrWhiteSpace(apiCatalogPath) ? null : LoadApiCatalog(apiCatalogPath);
        var enumConstants = MergeEnumConstants(localEnumConstants, apiCatalog?.EnumConstants);
        var enumValuesByInteger = BuildRelevantEnumValueCandidates(enumConstants);
        var enumConstantCount = enumConstants.Values.Sum(names => names.Count);
        var methodOwners = new Dictionary<MethodDefinitionHandle, string>();
        var fieldOwners = new Dictionary<FieldDefinitionHandle, string>();
        foreach (var typeHandle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(typeHandle);
            var typeName = FormatTypeHandle(reader, typeHandle);
            foreach (var methodHandle in type.GetMethods())
                methodOwners[methodHandle] = typeName;
            foreach (var fieldHandle in type.GetFields())
                fieldOwners[fieldHandle] = typeName;
        }

        long instructionCount = 0;
        long stringLiteralCount = 0;
        long scribeCallCount = 0;
        long defDatabaseCallCount = 0;
        long stateFieldAccessCount = 0;
        var methodRecordCount = 0;
        var issueCount = 0;

        using (var methodsWriter = new StreamWriter(methodsPath, false, new UTF8Encoding(false)))
        using (var issuesWriter = new StreamWriter(issuesPath, false, new UTF8Encoding(false)))
        {
            foreach (var typeHandle in reader.TypeDefinitions)
            {
                var type = reader.GetTypeDefinition(typeHandle);
                var typeName = FormatTypeHandle(reader, typeHandle);
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = reader.GetMethodDefinition(methodHandle);
                    var methodName = reader.GetString(method.Name);
                    if (!allMethods && !LifecycleMethodNames.Contains(methodName)) continue;
                    if (method.RelativeVirtualAddress == 0) continue;

                    try
                    {
                        var body = peReader.GetMethodBody(method.RelativeVirtualAddress);
                        var il = body.GetILBytes() ?? Array.Empty<byte>();
                        var instructions = DecodeInstructions(reader, il, methodOwners, fieldOwners, apiCatalog?.Methods);
                        var callArgumentAnalyses = AnalyzeCallArguments(instructions, enumConstants);
                        var methodStringLiteralCount = instructions.Count(item => item.StringLiteral is not null);
                        var stringLiterals = instructions
                            .Where(item => item.StringLiteral is not null)
                            .Select(item => new { offset = item.Offset, value = item.StringLiteral })
                            .Take(256).ToList();

                        var calls = new List<object>();
                        var fields = new List<object>();
                        for (var i = 0; i < instructions.Count; i++)
                        {
                            var item = instructions[i];
                            if (item.TokenKind == "method" && item.TokenTarget is not null &&
                                item.OpCode is "call" or "callvirt" or "newobj" or "ldftn" or "ldvirtftn")
                            {
                                var target = item.TokenTarget;
                                if (TrySplitTarget(target, out var owner, out var name))
                                {
                                    var family = ClassifyMethod(owner, name);
                                    if (family is not null)
                                    {
                                        var nearby = instructions.Skip(Math.Max(0, i - 8)).Take(i - Math.Max(0, i - 8))
                                            .Where(previous => previous.StringLiteral is not null)
                                            .Select(previous => new { offset = previous.Offset, value = previous.StringLiteral })
                                            .ToList();
                                        var nearbyInts = instructions.Skip(Math.Max(0, i - 8)).Take(i - Math.Max(0, i - 8))
                                            .Where(previous => previous.IntegerConstant is not null)
                                            .Select(previous => new { offset = previous.Offset, value = previous.IntegerConstant })
                                            .ToList();
                                        calls.Add(new
                                        {
                                            offset = item.Offset,
                                            opcode = item.OpCode,
                                            target = item.TokenTarget,
                                            targetSignature = item.TokenSignature,
                                            targetParameterNames = item.TokenParameterNames ?? [],
                                            targetResolutionStatus = item.ResolvedMethod?.ResolutionStatus ?? "unresolved-method-reference",
                                            targetSourceAssembly = item.ResolvedMethod?.SourceAssemblyName is null ? null : new
                                            {
                                                assemblyName = item.ResolvedMethod.SourceAssemblyName,
                                                assemblyVersion = item.ResolvedMethod.SourceAssemblyVersion,
                                                assemblySha256 = item.ResolvedMethod.SourceAssemblySha256,
                                                moduleVersionId = item.ResolvedMethod.SourceModuleVersionId,
                                                relativePath = item.ResolvedMethod.SourceRelativePath
                                            },
                                            targetSourceAssemblyCandidates = item.ResolvedMethod?.SourceAssemblyCandidates ?? [],
                                            argumentMappingStatus = callArgumentAnalyses.TryGetValue(item.Offset, out var argumentAnalysis)
                                                ? argumentAnalysis.Status : "unavailable",
                                            argumentCandidates = callArgumentAnalyses.TryGetValue(item.Offset, out argumentAnalysis)
                                                ? argumentAnalysis.Arguments.Select(argument => new
                                                {
                                                    parameterIndex = argument.ParameterIndex,
                                                    parameterName = argument.ParameterName,
                                                    parameterType = argument.ParameterType,
                                                    valueKind = argument.ValueKind,
                                                    value = argument.Value,
                                                    sourceInstructionOffset = argument.SourceInstructionOffset,
                                                    enumValueCandidates = argument.EnumValueCandidates.Select(candidate => new
                                                    {
                                                        enumType = candidate.EnumType,
                                                        name = candidate.Name,
                                                        assemblyName = candidate.AssemblyName,
                                                        assemblyVersion = candidate.AssemblyVersion,
                                                        assemblySha256 = candidate.AssemblySha256,
                                                        moduleVersionId = candidate.ModuleVersionId,
                                                        relativePath = candidate.RelativePath
                                                    }).ToList()
                                                }).ToList()
                                                : [],
                                            family,
                                            nearbyStringLiteralCandidates = nearby,
                                            nearbyIntegerConstantCandidates = nearbyInts
                                        });
                                        if (family.StartsWith("Scribe_", StringComparison.Ordinal)) scribeCallCount++;
                                        if (family == "DefDatabase") defDatabaseCallCount++;
                                    }
                                }
                            }

                            if (item.TokenKind == "field" && item.TokenTarget is not null &&
                                item.OpCode is "ldfld" or "ldflda" or "stfld" or "ldsfld" or "ldsflda" or "stsfld")
                            {
                                if (TrySplitTarget(item.TokenTarget, out var owner, out var name) &&
                                    (owner.Contains("Scribe", StringComparison.Ordinal) ||
                                     owner.Contains("LookMode", StringComparison.Ordinal) ||
                                     owner.Contains("LoadSaveMode", StringComparison.Ordinal) ||
                                     owner.Contains("DefDatabase", StringComparison.Ordinal)))
                                {
                                    fields.Add(new { offset = item.Offset, opcode = item.OpCode, target = item.TokenTarget });
                                    stateFieldAccessCount++;
                                }
                            }
                        }

                        instructionCount += instructions.Count;
                        stringLiteralCount += methodStringLiteralCount;
                        methodsWriter.WriteLine(JsonSerializer.Serialize(new
                        {
                            recordType = "il-method",
                            declaringType = typeName,
                            methodName,
                            methodToken = MetadataTokens.GetToken(methodHandle),
                            relativeVirtualAddress = method.RelativeVirtualAddress,
                            bodySize = il.Length,
                            instructionCount = instructions.Count,
                            stringLiteralCount = methodStringLiteralCount,
                            stringLiterals,
                            enumValueConstantCandidates = instructions
                                .Where(item => item.IntegerConstant is not null)
                                .Select(item => new
                                {
                                    offset = item.Offset,
                                    value = item.IntegerConstant,
                                    candidates = enumValuesByInteger.TryGetValue(item.IntegerConstant!.Value, out var enumCandidates)
                                        ? enumCandidates.Select(candidate => new
                                        {
                                            enumType = candidate.EnumType,
                                            name = candidate.Name,
                                            assemblyName = candidate.AssemblyName,
                                            assemblyVersion = candidate.AssemblyVersion,
                                            assemblySha256 = candidate.AssemblySha256,
                                            moduleVersionId = candidate.ModuleVersionId,
                                            relativePath = candidate.RelativePath
                                        }).ToList()
                                        : []
                                }).ToList(),
                            scribeAndDefCallSites = calls,
                            scribeStateFieldAccesses = fields,
                            evidenceStatus = "static-il-callsite-candidate-not-runtime-verified",
                            argumentMappingWarning = "Arguments are a conservative linear/basic-block stack approximation. Branch merges, exception paths, indirect calls and unknown variable stack effects may leave mappings unavailable.",
                            labelMappingWarning = "Nearby string literals and integer constants are candidates only; argument-to-parameter mapping is not proven by proximity."
                        }));
                        methodRecordCount++;
                    }
                    catch (Exception ex)
                    {
                        issueCount++;
                        issuesWriter.WriteLine(JsonSerializer.Serialize(new
                        {
                            declaringType = typeName,
                            methodName,
                            methodToken = MetadataTokens.GetToken(methodHandle),
                            status = "method-body-unreadable",
                            exceptionType = ex.GetType().FullName,
                            message = ex.Message
                        }));
                    }
                }
            }
        }

        var callGraph = BuildLifecycleCallGraph(reader, peReader, methodOwners, fieldOwners,
            apiCatalog?.Methods, assemblyName, assemblyVersion, assemblyHash, mvid, prefix);

        static (long Bytes, string Sha256) FileEvidence(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream.Length, Convert.ToHexString(SHA256.HashData(stream)));
        }

        var methodsEvidence = FileEvidence(methodsPath);
        var issuesEvidence = FileEvidence(issuesPath);
        var manifest = new
        {
            schemaVersion = 1,
            generatedUtc = DateTimeOffset.UtcNow,
            analyzerVersion = "0.4.0-alpha",
            fileName = info.Name,
            fileSizeBytes = info.Length,
            assemblyName,
            assemblyVersion,
            assemblySha256 = assemblyHash,
            moduleVersionId = mvid,
            selectedMethodMode = allMethods ? "all-method-bodies" : "lifecycle-methods",
            methodRecordCount,
            instructionCount,
            stringLiteralCount,
            scribeCallCount,
            defDatabaseCallCount,
            stateFieldAccessCount,
            enumConstantCount,
            apiCatalogMethodCount = apiCatalog?.MethodCount ?? 0,
            apiCatalogEnumConstantCount = apiCatalog?.EnumConstantCount ?? 0,
            apiCatalogPath,
            apiCatalogSha256 = apiCatalog?.Sha256,
            callGraphRootCount = callGraph.RootCount,
            callGraphNodeCount = callGraph.NodeCount,
            callGraphEdgeCount = callGraph.EdgeCount,
            callGraphIssueCount = callGraph.IssueCount,
            callGraphTruncated = callGraph.Truncated,
            callGraphTruncationReason = callGraph.TruncationReason,
            issueCount,
            records = new
            {
                methods = new { fileName = Path.GetFileName(methodsPath), bytes = methodsEvidence.Bytes, sha256 = methodsEvidence.Sha256, recordCount = methodRecordCount },
                issues = new { fileName = Path.GetFileName(issuesPath), bytes = issuesEvidence.Bytes, sha256 = issuesEvidence.Sha256, recordCount = issueCount },
                callGraph = new { fileName = Path.GetFileName(callGraph.GraphPath), bytes = callGraph.GraphBytes, sha256 = callGraph.GraphSha256, recordCount = callGraph.NodeCount + callGraph.EdgeCount },
                callGraphIssues = new { fileName = Path.GetFileName(callGraph.IssuesPath), bytes = callGraph.IssuesBytes, sha256 = callGraph.IssuesSha256, recordCount = callGraph.IssueCount }
            },
            evidenceLimitations = new[]
            {
                "PE metadata and IL bytes were inspected without loading or executing the assembly.",
                "The lifecycle call graph follows exact same-assembly direct-call targets and records delegate function pointers as callback candidates; it does not prove runtime invocation, reflection registration, Harmony patching or dynamic virtual dispatch.",
                "External API catalog entries provide signatures and provenance only; external method bodies are not traversed by a single-assembly call graph.",
                "Call-graph safety limits are reported explicitly in the manifest; a truncated graph is incomplete and must not be treated as a complete call graph.",
                "Call sites identify statically referenced methods; indirect calls, delegates, reflection and runtime patching may alter behavior.",
                "Nearby string literals and integer constants are not proven argument bindings.",
                "A Scribe API call does not alone prove the runtime object was successfully serialized or loaded.",
                "Enum value names can be resolved from this assembly or a supplied semantic assembly-set API catalog; unresolved and ambiguous external definitions remain explicit.",
                "Use assemblies matching the current game and Mod build; no RimWorld patch version is hard-coded."
            }
        };
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
        File.WriteAllText(prefix + ".md",
            "# CSM Scribe / DefDatabase IL Inspection\n\n" +
            "- Assembly: " + assemblyName + " " + assemblyVersion + "\n" +
            "- SHA-256: " + assemblyHash + "\n" +
            "- MVID: " + mvid + "\n" +
            "- Method bodies: " + methodRecordCount + "\n" +
            "- IL instructions: " + instructionCount + "\n" +
            "- String literals: " + stringLiteralCount + "\n" +
            "- Scribe call-site candidates: " + scribeCallCount + "\n" +
            "- DefDatabase call-site candidates: " + defDatabaseCallCount + "\n" +
            "- Scribe/LookMode/LoadSaveMode field access candidates: " + stateFieldAccessCount + "\n" +
            "- API catalog methods: " + (apiCatalog?.MethodCount ?? 0) + "\n" +
            "- API catalog enum constants: " + (apiCatalog?.EnumConstantCount ?? 0) + "\n" +
            "- API catalog SHA-256: " + (apiCatalog?.Sha256 ?? "not supplied") + "\n" +
            "- Lifecycle roots: " + callGraph.RootCount + "\n" +
            "- Reachable call-graph methods: " + callGraph.NodeCount + "\n" +
            "- Call-graph edges: " + callGraph.EdgeCount + "\n" +
            "- Call-graph issues: " + callGraph.IssueCount + "\n" +
            "- Call graph truncated: " + callGraph.Truncated + (callGraph.TruncationReason is null ? string.Empty : " (" + callGraph.TruncationReason + ")") + "\n" +
            "- Call graph JSONL: " + Path.GetFileName(callGraph.GraphPath) + " (SHA-256 " + callGraph.GraphSha256 + ")\\n" +
            "- Unreadable methods: " + issueCount + "\n\n" +
            "This is static IL evidence only. It does not certify Scribe argument bindings or runtime behavior.\n",
            new UTF8Encoding(false));

        return new ScribeIlInspectionResult(assemblyName, assemblyVersion, assemblyHash, mvid,
            methodRecordCount, instructionCount, stringLiteralCount, scribeCallCount,
            defDatabaseCallCount, stateFieldAccessCount, enumConstantCount,
            apiCatalog?.MethodCount ?? 0, apiCatalog?.EnumConstantCount ?? 0,
            apiCatalogPath, apiCatalog?.Sha256,
            callGraph.RootCount, callGraph.NodeCount, callGraph.EdgeCount, callGraph.IssueCount,
            callGraph.Truncated, callGraph.GraphPath, callGraph.IssuesPath, callGraph.GraphSha256,
            issueCount, methodsPath, manifestPath);
    }

    public static void SelfTest(string assemblyPath, string outputPrefix, string? apiCatalogPath = null)
    {
        var allMethods = Run(assemblyPath, outputPrefix + "-all", allMethods: true);
        if (allMethods.MethodRecordCount == 0 || allMethods.InstructionCount == 0 || allMethods.StringLiteralCount == 0)
            throw new InvalidOperationException("PE IL body decoding self-test did not produce method/instruction/string-literal records.");

        var foundTargetMethod = false;
        foreach (var line in File.ReadLines(allMethods.MethodsPath))
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (root.TryGetProperty("methodName", out var name) &&
                name.GetString() == "RunAssemblySetInspection" &&
                root.GetProperty("stringLiteralCount").GetInt32() > 0)
            {
                foundTargetMethod = true;
                break;
            }
        }
        if (!foundTargetMethod)
            throw new InvalidOperationException("PE IL token/ldstr decoding self-test did not find its synthetic target method.");

        var lifecycle = Run(assemblyPath, outputPrefix + "-lifecycle", allMethods: false, apiCatalogPath: apiCatalogPath);
        var foundScribeCall = false;
        var foundEnumValue = false;
        var foundLoadSaveModeState = false;
        var foundPostLoadEnumValue = false;
        foreach (var line in File.ReadLines(lifecycle.MethodsPath))
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (!root.TryGetProperty("methodName", out var name) || name.GetString() != "ExposeData")
                continue;
            if (root.GetProperty("scribeStateFieldAccesses").EnumerateArray().Any(field =>
                    field.GetProperty("target").GetString()!.Contains("SyntheticScribeState::mode", StringComparison.Ordinal)))
                foundLoadSaveModeState = true;
            if (root.GetProperty("enumValueConstantCandidates").EnumerateArray().Any(item =>
                    item.GetProperty("value").GetInt32() == 4 &&
                    item.GetProperty("candidates").EnumerateArray().Any(candidate =>
                        candidate.GetProperty("name").GetString() == "PostLoadInit" &&
                        candidate.GetProperty("enumType").GetString()!.Contains("SyntheticLoadSaveMode", StringComparison.Ordinal))))
                foundPostLoadEnumValue = true;
            foreach (var call in root.GetProperty("scribeAndDefCallSites").EnumerateArray())
            {
                if (call.GetProperty("family").GetString() == "Scribe_Values" &&
                    call.GetProperty("targetSignature").GetString()!.Contains("string", StringComparison.Ordinal) &&
                    call.GetProperty("targetParameterNames").EnumerateArray().Any(parameter => parameter.GetString() == "label") &&
                    call.GetProperty("argumentCandidates").EnumerateArray().Any(argument =>
                        argument.GetProperty("parameterName").GetString() == "label" &&
                        argument.GetProperty("valueKind").GetString() == "string-literal" &&
                        argument.GetProperty("value").GetString() == "synthetic-scribe-label"))
                    foundScribeCall = true;

                if (call.GetProperty("family").GetString() == "Scribe_Collections" &&
                    call.GetProperty("argumentCandidates").EnumerateArray().Any(argument =>
                        argument.GetProperty("parameterName").GetString() == "lookMode" &&
                        argument.GetProperty("enumValueCandidates").EnumerateArray().Any(value => value.GetProperty("name").GetString() == "Deep")))
                    foundEnumValue = true;
            }
        }
        if (!foundScribeCall || !foundEnumValue || !foundLoadSaveModeState || !foundPostLoadEnumValue ||
            lifecycle.ScribeCallCount < 2 || lifecycle.EnumConstantCount < 6)
            throw new InvalidOperationException("Scribe callsite, argument mapping or enum-value IL self-test failed.");

        var foundDirectHelper = false;
        var foundDelegateCallback = false;
        var foundDirectHelperEdge = false;
        var foundDelegateCallbackEdge = false;
        foreach (var line in File.ReadLines(lifecycle.CallGraphPath))
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            var recordType = root.GetProperty("recordType").GetString();
            if (recordType == "node")
            {
                var declaringType = root.GetProperty("declaringType").GetString() ?? string.Empty;
                if (!declaringType.Contains("SyntheticScribeFixture", StringComparison.Ordinal))
                    continue;
                var methodName = root.GetProperty("methodName").GetString();
                var reachability = root.GetProperty("reachabilityStatus").GetString();
                if (methodName == "SyntheticHelper" && reachability == "direct-call-reachable")
                    foundDirectHelper = true;
                if (methodName == "SyntheticCallback" && reachability == "delegate-target-candidate")
                    foundDelegateCallback = true;
            }
            else if (recordType == "edge")
            {
                var declaringType = root.GetProperty("sourceDeclaringType").GetString() ?? string.Empty;
                if (!declaringType.Contains("SyntheticScribeFixture", StringComparison.Ordinal) ||
                    root.GetProperty("sourceMethodName").GetString() != "ExposeData")
                    continue;
                var edgeKind = root.GetProperty("edgeKind").GetString();
                var targetName = root.GetProperty("targetMethodName").GetString();
                if (edgeKind == "direct-call" && targetName == "SyntheticHelper")
                    foundDirectHelperEdge = true;
                if (edgeKind == "delegate-function-pointer-candidate" && targetName == "SyntheticCallback")
                    foundDelegateCallbackEdge = true;
            }
        }
        if (!foundDirectHelper || !foundDelegateCallback || !foundDirectHelperEdge || !foundDelegateCallbackEdge)
            throw new InvalidOperationException("Lifecycle call-graph direct-helper or delegate-callback tracing self-test failed.");

        if (!string.IsNullOrWhiteSpace(apiCatalogPath))
        {
            var catalog = LoadApiCatalog(apiCatalogPath);
            if (catalog.MethodCount == 0 || catalog.EnumConstantCount == 0)
                throw new InvalidOperationException("External semantic API catalog did not load method/enum records.");

            var externalReference = new MethodTarget(
                "CSM.SaveAnalyzer.ScribeIlAnalyzer+SyntheticScribe_Values", "Look",
                "void Look(int&, string)", ["int&", "string"], [], "void",
                false, false, 0, "member-reference-signature-only",
                null, null, null, null, null, []);
            var resolved = ResolveExternalMethod(externalReference, catalog.Methods);
            if (resolved.ResolutionStatus != "resolved-from-api-catalog" ||
                !resolved.ParameterNames.Contains("label", StringComparer.Ordinal) ||
                string.IsNullOrWhiteSpace(resolved.SourceAssemblySha256))
                throw new InvalidOperationException("External API catalog method/parameter/provenance resolution test failed.");

            var key = BuildMethodKey(externalReference.DeclaringType, externalReference.Name,
                externalReference.ParameterTypes, externalReference.GenericParameterCount,
                externalReference.HasThis, externalReference.ReturnType);
            var ambiguousMethods = catalog.Methods.ToDictionary(item => item.Key, item => item.Value.ToList(), StringComparer.Ordinal);
            var duplicateCandidate = resolved with
            {
                SourceAssemblySha256 = "SYNTHETIC-DIFFERENT-ASSEMBLY",
                SourceAssemblyCandidates = ["synthetic-second-assembly"]
            };
            ambiguousMethods[key].Add(duplicateCandidate);
            var ambiguous = ResolveExternalMethod(externalReference, ambiguousMethods);
            if (ambiguous.ResolutionStatus != "ambiguous-api-catalog-definitions" ||
                ambiguous.SourceAssemblyCandidates.Count < 2 || ambiguous.ParameterNames.Count != 0)
                throw new InvalidOperationException("Ambiguous external method definitions were not preserved.");

            var enumKey = "CSM.SaveAnalyzer.ScribeIlAnalyzer+SyntheticLookMode|2";
            if (!catalog.EnumConstants.TryGetValue(enumKey, out var enumCandidates) ||
                !enumCandidates.Any(candidate => candidate.Name == "Deep" && !string.IsNullOrWhiteSpace(candidate.AssemblySha256)))
                throw new InvalidOperationException("External API catalog enum constant/provenance resolution test failed.");
        }
    }

    private static class SyntheticScribe_Values
    {
        public static void Look(ref int value, string label)
        {
            _ = value;
            _ = label;
        }
    }

    private enum SyntheticLookMode
    {
        Value = 0,
        Reference = 1,
        Deep = 2
    }

    private enum SyntheticLoadSaveMode
    {
        Inactive = 0,
        Saving = 1,
        LoadingVars = 2,
        ResolvingCrossRefs = 3,
        PostLoadInit = 4
    }

    private static class SyntheticScribeState
    {
        public static SyntheticLoadSaveMode mode;
    }

    private static class SyntheticScribe_Collections
    {
        public static void Look(ref int value, string label, SyntheticLookMode lookMode)
        {
            _ = value;
            _ = label;
            _ = lookMode;
        }
    }

    private static class SyntheticScribeFixture
    {
        private static int value;

        private static void SyntheticHelper()
        {
            value++;
        }

        private static void SyntheticCallback()
        {
            value += 2;
        }

        public static void ExposeData()
        {
            SyntheticHelper();
            Action callback = SyntheticCallback;
            callback();
            SyntheticScribe_Values.Look(ref value, "synthetic-scribe-label");
            SyntheticScribe_Collections.Look(ref value, "synthetic-collection-label", SyntheticLookMode.Deep);
            SyntheticScribeState.mode = SyntheticLoadSaveMode.Inactive;
            if (SyntheticScribeState.mode == SyntheticLoadSaveMode.PostLoadInit)
                _ = value;
        }
    }

    private static Dictionary<string, List<EnumValueCandidate>> ReadEnumConstants(
        MetadataReader reader, string assemblyName, string assemblyVersion, string assemblySha256,
        string moduleVersionId, string relativePath)
    {
        var result = new Dictionary<string, List<EnumValueCandidate>>(StringComparer.Ordinal);
        foreach (var typeHandle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(typeHandle);
            if (FormatTypeHandle(reader, type.BaseType) != "System.Enum") continue;
            var enumName = FormatTypeHandle(reader, typeHandle);
            foreach (var fieldHandle in type.GetFields())
            {
                var field = reader.GetFieldDefinition(fieldHandle);
                if (!field.Attributes.HasFlag(FieldAttributes.Literal)) continue;
                var constantHandle = field.GetDefaultValue();
                if (constantHandle.IsNil) continue;
                var constant = reader.GetConstant(constantHandle);
                var numericValue = ReadIntegralConstant(reader, constant);
                if (numericValue is null) continue;
                var key = enumName + "|" + numericValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!result.TryGetValue(key, out var candidates))
                    result.Add(key, candidates = []);
                candidates.Add(new EnumValueCandidate(enumName, reader.GetString(field.Name),
                    assemblyName, assemblyVersion, assemblySha256, moduleVersionId, relativePath));
            }
        }
        return result;
    }

    private static Dictionary<string, List<EnumValueCandidate>> MergeEnumConstants(
        IReadOnlyDictionary<string, List<EnumValueCandidate>> local,
        IReadOnlyDictionary<string, List<EnumValueCandidate>>? external)
    {
        var merged = local.ToDictionary(item => item.Key, item => item.Value.ToList(), StringComparer.Ordinal);
        if (external is null) return merged;
        foreach (var item in external)
        {
            if (!merged.TryGetValue(item.Key, out var candidates))
                merged.Add(item.Key, candidates = []);
            foreach (var candidate in item.Value)
                if (!candidates.Any(existing => SameAssemblyIdentity(existing, candidate) &&
                    existing.EnumType == candidate.EnumType && existing.Name == candidate.Name))
                    candidates.Add(candidate);
        }
        return merged;
    }

    private static ApiCatalog LoadApiCatalog(string catalogPath)
    {
        var fullPath = Path.GetFullPath(catalogPath);
        if (!File.Exists(fullPath)) throw new FileNotFoundException("API catalog JSONL not found.", fullPath);
        var methods = new Dictionary<string, List<MethodTarget>>(StringComparer.Ordinal);
        var enumConstants = new Dictionary<string, List<EnumValueCandidate>>(StringComparer.Ordinal);
        var assemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var typeCount = 0;
        var methodCount = 0;
        var enumConstantCount = 0;

        using (var reader = new StreamReader(fullPath, Encoding.UTF8, true))
        {
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                using var document = JsonDocument.Parse(line);
                var root = document.RootElement;
                if (!root.TryGetProperty("sourceAssembly", out var source) ||
                    !root.TryGetProperty("type", out var type))
                    throw new InvalidDataException("API catalog JSONL records must contain sourceAssembly and type.");

                var sourceName = RequiredString(source, "AssemblyName");
                var sourceVersion = RequiredString(source, "AssemblyVersion");
                var sourceSha = RequiredString(source, "Sha256");
                var sourceMvid = OptionalString(source, "ModuleVersionId");
                var sourcePath = RequiredString(source, "relativePath");
                assemblies.Add(sourceName + "|" + sourceVersion + "|" + sourceSha + "|" + sourceMvid);
                var typeName = RequiredString(type, "FullName");
                typeCount++;

                if (type.TryGetProperty("Methods", out var methodArray) && methodArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var method in methodArray.EnumerateArray())
                    {
                        var name = RequiredString(method, "Name");
                        var signature = RequiredString(method, "Signature");
                        var parameterTypes = ReadStringArray(method, "ParameterTypes");
                        var parameterNames = ReadStringArray(method, "ParameterNames");
                        var returnType = RequiredString(method, "ReturnType");
                        var hasThis = method.GetProperty("HasThis").GetBoolean();
                        var genericCount = method.GetProperty("GenericParameterCount").GetInt32();
                        var target = new MethodTarget(typeName, name, signature, parameterTypes,
                            parameterNames, returnType, hasThis, !IsVoidType(returnType), genericCount,
                            "api-catalog-definition", sourceName, sourceVersion, sourceSha,
                            sourceMvid, sourcePath, [sourceName + "|" + sourceVersion + "|" + sourceSha + "|" + sourceMvid + "|" + sourcePath]);
                        var key = BuildMethodKey(typeName, name, parameterTypes, genericCount, hasThis, returnType);
                        if (!methods.TryGetValue(key, out var candidates))
                            methods.Add(key, candidates = []);
                        if (!candidates.Any(existing => SameAssemblyIdentity(existing, target)))
                        {
                            candidates.Add(target);
                            methodCount++;
                        }
                    }
                }

                if (type.TryGetProperty("EnumConstants", out var enumArray) && enumArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var constant in enumArray.EnumerateArray())
                    {
                        var name = RequiredString(constant, "Name");
                        var value = constant.GetProperty("Value").GetInt32();
                        var key = typeName + "|" + value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        if (!enumConstants.TryGetValue(key, out var candidates))
                            enumConstants.Add(key, candidates = []);
                        var candidate = new EnumValueCandidate(typeName, name, sourceName, sourceVersion,
                            sourceSha, sourceMvid, sourcePath);
                        if (!candidates.Any(existing => SameAssemblyIdentity(existing, candidate) &&
                            existing.EnumType == candidate.EnumType && existing.Name == candidate.Name))
                        {
                            candidates.Add(candidate);
                            enumConstantCount++;
                        }
                    }
                }
            }
        }

        using var hashStream = File.OpenRead(fullPath);
        var hash = Convert.ToHexString(SHA256.HashData(hashStream));
        return new ApiCatalog(methods, enumConstants, hash, assemblies.Count, typeCount, methodCount, enumConstantCount);
    }

    private static string RequiredString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("Required string property missing from API catalog: " + propertyName);
        return value.GetString() ?? string.Empty;
    }

    private static string OptionalString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty : string.Empty;
    }

    private static List<string> ReadStringArray(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var array) || array.ValueKind != JsonValueKind.Array)
            return [];
        return array.EnumerateArray().Select(item => item.GetString() ?? string.Empty).ToList();
    }

    private static string BuildMethodKey(string declaringType, string name, IReadOnlyList<string> parameterTypes,
        int genericParameterCount, bool hasThis, string returnType)
    {
        var normalizedType = NormalizeDeclaringType(declaringType);
        return normalizedType + "::" + name + "`" + genericParameterCount.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            "|" + (hasThis ? "instance" : "static") + "|" + returnType + "|" + string.Join("|", parameterTypes);
    }

    private static string NormalizeDeclaringType(string typeName)
    {
        var genericStart = typeName.IndexOf('<');
        return genericStart < 0 ? typeName : typeName[..genericStart];
    }

    private static Dictionary<int, List<EnumValueCandidate>> BuildRelevantEnumValueCandidates(
        IReadOnlyDictionary<string, List<EnumValueCandidate>> enumConstants)
    {
        var result = new Dictionary<int, List<EnumValueCandidate>>();
        foreach (var item in enumConstants)
        {
            var separator = item.Key.LastIndexOf('|');
            if (separator <= 0 ||
                (!item.Key.Contains("LookMode", StringComparison.Ordinal) &&
                 !item.Key.Contains("LoadSaveMode", StringComparison.Ordinal)) ||
                !int.TryParse(item.Key[(separator + 1)..], System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var numericValue))
                continue;

            if (!result.TryGetValue(numericValue, out var candidates))
                result.Add(numericValue, candidates = []);
            candidates.AddRange(item.Value);
        }
        return result;
    }

    private static int? ReadIntegralConstant(MetadataReader reader, Constant constant)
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

    private static Dictionary<int, CallArgumentAnalysis> AnalyzeCallArguments(
        IReadOnlyList<Instruction> instructions, IReadOnlyDictionary<string, List<EnumValueCandidate>> enumConstants)
    {
        var branchTargets = instructions.SelectMany(item => item.BranchTargets).ToHashSet();
        var stack = new List<StackValue>();
        var result = new Dictionary<int, CallArgumentAnalysis>();

        foreach (var instruction in instructions)
        {
            if (branchTargets.Contains(instruction.Offset))
                stack.Clear();

            var opcode = instruction.OpCodeInfo;
            if (instruction.TokenKind == "method" && instruction.ResolvedMethod is { } target &&
                opcode.Name is "call" or "callvirt" or "newobj")
            {
                var instanceSlots = opcode.Name == "newobj" || !target.HasThis ? 0 : 1;
                var popCount = target.ParameterTypes.Count + instanceSlots;
                var arguments = new List<CallArgumentCandidate>();
                var enoughStack = stack.Count >= popCount;
                if (enoughStack)
                {
                    var argumentStart = stack.Count - popCount + instanceSlots;
                    for (var parameterIndex = 0; parameterIndex < target.ParameterTypes.Count; parameterIndex++)
                    {
                        var value = stack[argumentStart + parameterIndex];
                        var parameterName = parameterIndex < target.ParameterNames.Count &&
                            !string.IsNullOrWhiteSpace(target.ParameterNames[parameterIndex])
                            ? target.ParameterNames[parameterIndex] : "arg" + parameterIndex;
                        var parameterType = target.ParameterTypes[parameterIndex];
                        var enumValueCandidates = new List<EnumValueCandidate>();
                        if (value.Kind == "integer-constant" &&
                            int.TryParse(value.Value, System.Globalization.NumberStyles.Integer,
                                System.Globalization.CultureInfo.InvariantCulture, out var enumValue) &&
                            enumConstants.TryGetValue(parameterType + "|" + enumValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
                                out var enumNames))
                            enumValueCandidates.AddRange(enumNames);
                        arguments.Add(new CallArgumentCandidate(parameterIndex, parameterName,
                            parameterType, value.Kind, value.Value, value.SourceOffset, enumValueCandidates));
                    }
                    if (popCount > 0)
                        stack.RemoveRange(stack.Count - popCount, popCount);
                }
                else
                {
                    stack.Clear();
                }

                result[instruction.Offset] = new CallArgumentAnalysis(
                    enoughStack ? "linear-stack-candidates-basic-block" : "insufficient-stack-context",
                    arguments);

                if (opcode.Name == "newobj" || target.ReturnsValue)
                    stack.Add(new StackValue("unknown", null, instruction.Offset));
            }
            else if (opcode.Name == "dup")
            {
                if (stack.Count == 0) stack.Clear();
                else stack.Add(stack[^1]);
            }
            else if (instruction.StringLiteral is not null)
            {
                stack.Add(new StackValue("string-literal", instruction.StringLiteral, instruction.Offset));
            }
            else if (instruction.IntegerConstant is not null)
            {
                stack.Add(new StackValue("integer-constant", instruction.IntegerConstant.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), instruction.Offset));
            }
            else if (opcode.Name == "ldnull")
            {
                stack.Add(new StackValue("null", null, instruction.Offset));
            }
            else
            {
                var popCount = FixedPopCount(opcode.StackBehaviourPop);
                var pushCount = FixedPushCount(opcode.StackBehaviourPush);
                if (popCount is null || pushCount is null || stack.Count < popCount.Value)
                {
                    stack.Clear();
                }
                else
                {
                    if (popCount.Value > 0)
                        stack.RemoveRange(stack.Count - popCount.Value, popCount.Value);
                    for (var i = 0; i < pushCount.Value; i++)
                        stack.Add(new StackValue("unknown", null, instruction.Offset));
                }
            }

            if (opcode.FlowControl is FlowControl.Branch or FlowControl.Cond_Branch or FlowControl.Return or FlowControl.Throw)
                stack.Clear();
        }

        return result;
    }

    private static int? FixedPopCount(StackBehaviour behaviour) => behaviour switch
    {
        StackBehaviour.Pop0 => 0,
        StackBehaviour.Pop1 or StackBehaviour.Popi or StackBehaviour.Popref => 1,
        StackBehaviour.Pop1_pop1 or StackBehaviour.Popi_pop1 or StackBehaviour.Popi_popi or
            StackBehaviour.Popi_popi8 or StackBehaviour.Popi_popr4 or StackBehaviour.Popi_popr8 or
            StackBehaviour.Popref_pop1 or StackBehaviour.Popref_popi => 2,
        StackBehaviour.Popi_popi_popi or StackBehaviour.Popref_popi_popi or
            StackBehaviour.Popref_popi_popi8 or StackBehaviour.Popref_popi_popr4 or
            StackBehaviour.Popref_popi_popr8 or StackBehaviour.Popref_popi_popref => 3,
        _ => null
    };

    private static int? FixedPushCount(StackBehaviour behaviour) => behaviour switch
    {
        StackBehaviour.Push0 => 0,
        StackBehaviour.Push1 or StackBehaviour.Pushi or StackBehaviour.Pushi8 or
            StackBehaviour.Pushr4 or StackBehaviour.Pushr8 or StackBehaviour.Pushref => 1,
        StackBehaviour.Push1_push1 => 2,
        _ => null
    };

    private static List<int> GetBranchTargets(OpCode opcode, ReadOnlySpan<byte> operand, int operandStart, int operandLength)
    {
        var targets = new List<int>();
        var nextOffset = operandStart + operandLength;
        if (opcode.OperandType == OperandType.ShortInlineBrTarget)
            targets.Add(nextOffset + unchecked((sbyte)operand[0]));
        else if (opcode.OperandType == OperandType.InlineBrTarget)
            targets.Add(nextOffset + BinaryPrimitives.ReadInt32LittleEndian(operand));
        else if (opcode.OperandType == OperandType.InlineSwitch)
        {
            var count = BinaryPrimitives.ReadInt32LittleEndian(operand[..4]);
            for (var i = 0; i < count; i++)
            {
                var delta = BinaryPrimitives.ReadInt32LittleEndian(operand.Slice(4 + i * 4, 4));
                targets.Add(nextOffset + delta);
            }
        }
        return targets;
    }

    private static List<Instruction> DecodeInstructions(
        MetadataReader reader, byte[] il,
        IReadOnlyDictionary<MethodDefinitionHandle, string> methodOwners,
        IReadOnlyDictionary<FieldDefinitionHandle, string> fieldOwners,
        IReadOnlyDictionary<string, List<MethodTarget>>? externalMethods,
        IReadOnlyDictionary<string, List<MethodTarget>>? localMethods = null)
    {
        var instructions = new List<Instruction>();
        var position = 0;
        while (position < il.Length)
        {
            var offset = position;
            ushort value = il[position++];
            if (value == 0xFE)
            {
                if (position >= il.Length) throw new InvalidDataException("Truncated two-byte IL opcode.");
                value = (ushort)(0xFE00 | il[position++]);
            }
            if (!OpCodeMap.TryGetValue(value, out var opcode))
                throw new InvalidDataException("Unknown IL opcode 0x" + value.ToString("X4") + " at offset " + offset + ".");

            string? literal = null;
            int? integer = null;
            string? tokenKind = null;
            string? tokenTarget = null;
            string? tokenSignature = null;
            List<string>? tokenParameterNames = null;
            MethodTarget? resolvedMethod = null;
            var operandStart = position;
            var operandLength = GetOperandLength(opcode, il, position);
            if (position + operandLength > il.Length)
                throw new InvalidDataException("Truncated IL operand at offset " + offset + ".");
            var operand = il.AsSpan(position, operandLength);

            if (opcode.OperandType == OperandType.InlineString)
            {
                var token = BinaryPrimitives.ReadInt32LittleEndian(operand);
                var handle = MetadataTokens.UserStringHandle(token & 0x00FFFFFF);
                literal = reader.GetUserString(handle);
            }
            else if (opcode.OperandType == OperandType.InlineMethod)
            {
                var handle = MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(operand));
                tokenKind = "method";
                var target = ResolveMethod(reader, handle, methodOwners, externalMethods, localMethods);
                resolvedMethod = target;
                tokenTarget = target?.Display;
                tokenSignature = target?.Signature;
                tokenParameterNames = target?.ParameterNames;
            }
            else if (opcode.OperandType == OperandType.InlineField)
            {
                var handle = MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(operand));
                tokenKind = "field";
                tokenTarget = ResolveField(reader, handle, fieldOwners);
            }
            else if (opcode.OperandType == OperandType.InlineTok)
            {
                var handle = MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(operand));
                if (handle.Kind is HandleKind.MethodDefinition or HandleKind.MethodSpecification)
                {
                    tokenKind = "method";
                    var target = ResolveMethod(reader, handle, methodOwners, externalMethods, localMethods);
                    resolvedMethod = target;
                    tokenTarget = target?.Display;
                    tokenSignature = target?.Signature;
                    tokenParameterNames = target?.ParameterNames;
                }
                else if (handle.Kind is HandleKind.MemberReference)
                {
                    var member = reader.GetMemberReference((MemberReferenceHandle)handle);
                    tokenKind = "member-reference";
                    tokenTarget = FormatTypeHandle(reader, member.Parent) + "::" + reader.GetString(member.Name);
                }
                else if (handle.Kind is HandleKind.FieldDefinition)
                {
                    tokenKind = "field";
                    tokenTarget = ResolveField(reader, handle, fieldOwners);
                }
                else
                {
                    tokenKind = "type";
                    tokenTarget = FormatTypeHandle(reader, handle);
                }
            }
            else if (opcode.OperandType == OperandType.InlineType)
            {
                var handle = MetadataTokens.EntityHandle(BinaryPrimitives.ReadInt32LittleEndian(operand));
                tokenKind = "type";
                tokenTarget = FormatTypeHandle(reader, handle);
            }
            else if (opcode.Name is "ldc.i4" or "ldc.i4.s")
            {
                integer = opcode.Name == "ldc.i4"
                    ? BinaryPrimitives.ReadInt32LittleEndian(operand)
                    : unchecked((sbyte)operand[0]);
            }
            else
            {
                integer = opcode.Name switch
                {
                    "ldc.i4.m1" => -1,
                    "ldc.i4.0" => 0,
                    "ldc.i4.1" => 1,
                    "ldc.i4.2" => 2,
                    "ldc.i4.3" => 3,
                    "ldc.i4.4" => 4,
                    "ldc.i4.5" => 5,
                    "ldc.i4.6" => 6,
                    "ldc.i4.7" => 7,
                    "ldc.i4.8" => 8,
                    _ => null
                };
            }

            var branchTargets = GetBranchTargets(opcode, operand, operandStart, operandLength);
            instructions.Add(new Instruction(offset, opcode.Name ?? value.ToString("X4"),
                literal, integer, tokenKind, tokenTarget, tokenSignature, tokenParameterNames,
                resolvedMethod, opcode, branchTargets));
            position = operandStart + operandLength;
        }
        return instructions;
    }

    private static int GetOperandLength(OpCode opcode, byte[] il, int position) =>
        opcode.OperandType switch
        {
            OperandType.InlineNone => 0,
            OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
            OperandType.InlineVar => 2,
            OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineI or
                OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString or
                OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR => 4,
            OperandType.InlineI8 or OperandType.InlineR => 8,
            OperandType.InlineSwitch => GetSwitchOperandLength(il, position),
            _ => throw new InvalidDataException("Unsupported IL operand type: " + opcode.OperandType)
        };

    private static int GetSwitchOperandLength(byte[] il, int position)
    {
        if (position + 4 > il.Length) throw new InvalidDataException("Truncated IL switch operand.");
        var count = BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(position, 4));
        if (count < 0 || count > (il.Length - position - 4) / 4)
            throw new InvalidDataException("Invalid IL switch target count.");
        return checked(4 + count * 4);
    }

    private static MethodTarget? ResolveMethod(
        MetadataReader reader, EntityHandle handle,
        IReadOnlyDictionary<MethodDefinitionHandle, string> methodOwners,
        IReadOnlyDictionary<string, List<MethodTarget>>? externalMethods,
        IReadOnlyDictionary<string, List<MethodTarget>>? localMethods = null)
    {
        var provider = new SignatureNameProvider();
        if (handle.Kind == HandleKind.MethodSpecification)
            return ResolveMethod(reader, reader.GetMethodSpecification((MethodSpecificationHandle)handle).Method,
                methodOwners, externalMethods, localMethods);
        if (handle.Kind == HandleKind.MethodDefinition)
        {
            var methodHandle = (MethodDefinitionHandle)handle;
            var method = reader.GetMethodDefinition(methodHandle);
            var owner = methodOwners.TryGetValue(methodHandle, out var typeName) ? typeName : "<unknown-type>";
            var name = reader.GetString(method.Name);
            var signature = method.DecodeSignature(provider, genericContext: null);
            var parameterNames = method.GetParameters()
                .Select(parameterHandle => reader.GetParameter(parameterHandle))
                .Where(parameter => parameter.SequenceNumber > 0 && !parameter.Name.IsNil)
                .OrderBy(parameter => parameter.SequenceNumber)
                .Select(parameter => reader.GetString(parameter.Name))
                .ToList();
            var formatted = signature.ReturnType + " " + name + "(" +
                string.Join(", ", signature.ParameterTypes) + ")";
            return new MethodTarget(owner, name, formatted, signature.ParameterTypes.ToList(), parameterNames,
                signature.ReturnType, signature.Header.IsInstance, !IsVoidType(signature.ReturnType), method.GetGenericParameters().Count,
                "same-assembly-method-definition", null, null, null, null, null, [])
            {
                MetadataToken = MetadataTokens.GetToken(methodHandle)
            };
        }
        if (handle.Kind == HandleKind.MemberReference)
        {
            var member = reader.GetMemberReference((MemberReferenceHandle)handle);
            var name = reader.GetString(member.Name);
            var signature = member.DecodeMethodSignature(provider, genericContext: null);
            var formatted = signature.ReturnType + " " + name + "(" +
                string.Join(", ", signature.ParameterTypes) + ")";
            var declaringType = FormatTypeHandle(reader, member.Parent);
            var parameterTypes = signature.ParameterTypes.ToList();
            var referenceTarget = new MethodTarget(declaringType, name, formatted, parameterTypes, [],
                signature.ReturnType, signature.Header.IsInstance, !IsVoidType(signature.ReturnType), signature.GenericParameterCount,
                "member-reference-signature-only", null, null, null, null, null, []);
            var key = BuildMethodKey(declaringType, name, parameterTypes,
                signature.GenericParameterCount, signature.Header.IsInstance, signature.ReturnType);
            if (localMethods is not null && localMethods.TryGetValue(key, out var localCandidates))
            {
                if (localCandidates.Count == 1)
                    return localCandidates[0] with { ResolutionStatus = "same-assembly-member-reference" };
                if (localCandidates.Count > 1)
                    return referenceTarget with
                    {
                        ResolutionStatus = "ambiguous-same-assembly-member-reference",
                        SourceAssemblyCandidates = localCandidates
                            .Select(candidate => candidate.MetadataToken?.ToString("X8") ?? candidate.Signature)
                            .Distinct(StringComparer.Ordinal).ToList()
                    };
            }
            return ResolveExternalMethod(referenceTarget, externalMethods);
        }
        return null;
    }

    private static MethodTarget ResolveExternalMethod(
        MethodTarget referenceTarget, IReadOnlyDictionary<string, List<MethodTarget>>? externalMethods)
    {
        if (externalMethods is null) return referenceTarget;
        var key = BuildMethodKey(referenceTarget.DeclaringType, referenceTarget.Name,
            referenceTarget.ParameterTypes, referenceTarget.GenericParameterCount,
            referenceTarget.HasThis, referenceTarget.ReturnType);
        if (!externalMethods.TryGetValue(key, out var candidates) || candidates.Count == 0)
            return referenceTarget;
        if (candidates.Count == 1)
            return candidates[0] with { ResolutionStatus = "resolved-from-api-catalog" };
        return referenceTarget with
        {
            ResolutionStatus = "ambiguous-api-catalog-definitions",
            SourceAssemblyCandidates = candidates.SelectMany(candidate => candidate.SourceAssemblyCandidates)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    private static bool SameAssemblyIdentity(MethodTarget left, MethodTarget right) =>
        string.Equals(left.SourceAssemblyName, right.SourceAssemblyName, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.SourceAssemblyVersion, right.SourceAssemblyVersion, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.SourceAssemblySha256, right.SourceAssemblySha256, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.SourceModuleVersionId, right.SourceModuleVersionId, StringComparison.OrdinalIgnoreCase);

    private static bool SameAssemblyIdentity(EnumValueCandidate left, EnumValueCandidate right) =>
        string.Equals(left.AssemblyName, right.AssemblyName, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.AssemblyVersion, right.AssemblyVersion, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.AssemblySha256, right.AssemblySha256, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.ModuleVersionId, right.ModuleVersionId, StringComparison.OrdinalIgnoreCase);

    private static string? ResolveField(
        MetadataReader reader, EntityHandle handle,
        IReadOnlyDictionary<FieldDefinitionHandle, string> fieldOwners)
    {
        if (handle.Kind == HandleKind.MemberReference)
        {
            var member = reader.GetMemberReference((MemberReferenceHandle)handle);
            return FormatTypeHandle(reader, member.Parent) + "::" + reader.GetString(member.Name);
        }
        if (handle.Kind == HandleKind.FieldDefinition)
        {
            var fieldHandle = (FieldDefinitionHandle)handle;
            var owner = fieldOwners.TryGetValue(fieldHandle, out var typeName) ? typeName : "<unknown-type>";
            return owner + "::" + reader.GetString(reader.GetFieldDefinition(fieldHandle).Name);
        }
        return null;
    }

    private static string? ClassifyMethod(string declaringType, string methodName)
    {
        if (declaringType.Contains("Scribe_Values", StringComparison.Ordinal)) return "Scribe_Values";
        if (declaringType.Contains("Scribe_References", StringComparison.Ordinal)) return "Scribe_References";
        if (declaringType.Contains("Scribe_Defs", StringComparison.Ordinal)) return "Scribe_Defs";
        if (declaringType.Contains("Scribe_Deep", StringComparison.Ordinal)) return "Scribe_Deep";
        if (declaringType.Contains("Scribe_Collections", StringComparison.Ordinal)) return "Scribe_Collections";
        if (declaringType.Contains("Scribe", StringComparison.Ordinal)) return "Scribe";
        if (declaringType.Contains("DefDatabase", StringComparison.Ordinal)) return "DefDatabase";
        if (methodName is "ExposeData" or "ResolveReferences" or "PostLoadInit") return "LifecycleCallback";
        return null;
    }

    private static bool TrySplitTarget(string target, out string declaringType, out string name)
    {
        var separator = target.LastIndexOf("::", StringComparison.Ordinal);
        if (separator <= 0 || separator + 2 >= target.Length)
        {
            declaringType = string.Empty;
            name = string.Empty;
            return false;
        }
        declaringType = target[..separator];
        name = target[(separator + 2)..];
        return true;
    }

    private static string FormatTypeHandle(MetadataReader reader, EntityHandle handle)
    {
        if (handle.IsNil) return string.Empty;
        if (handle.Kind == HandleKind.TypeDefinition)
        {
            var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
            var name = reader.GetString(type.Name);
            var declaring = type.GetDeclaringType();
            if (!declaring.IsNil) return FormatTypeHandle(reader, declaring) + "+" + name;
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
                .DecodeSignature(new SignatureNameProvider(), genericContext: null);
        return handle.Kind.ToString();
    }

    private static bool IsVoidType(string returnType) =>
        returnType is "void" or "Void" or "System.Void";

    private sealed class SignatureNameProvider : ISignatureTypeProvider<string, object?>
    {
        public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', Math.Max(0, shape.Rank - 1)) + "]";
        public string GetByReferenceType(string elementType) => elementType + "&";
        public string GetFunctionPointerType(MethodSignature<string> signature) =>
            "methodptr " + signature.ReturnType + "(" + string.Join(", ", signature.ParameterTypes) + ")";
        public string GetGenericInstantiation(string genericType, System.Collections.Immutable.ImmutableArray<string> typeArguments) =>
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
            _ => typeCode.ToString()
        };
        public string GetSZArrayType(string elementType) => elementType + "[]";
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => FormatTypeHandle(reader, handle);
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => FormatTypeHandle(reader, handle);
        public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) =>
            reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
    }
}
