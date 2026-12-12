using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CSM.SaveAnalyzer;

internal static partial class ScribeIlAnalyzer
{
    private sealed record LifecycleCallGraphMethod(
        MethodDefinitionHandle Handle,
        int MetadataToken,
        string DeclaringType,
        string MethodName,
        int RelativeVirtualAddress,
        string MethodAttributes,
        string ImplementationAttributes,
        MethodTarget Target);

    private sealed record LifecycleCallGraphEdge(
        int SourceMethodToken,
        int IlOffset,
        string OpCode,
        string EdgeKind,
        string? TargetDisplay,
        string? TargetSignature,
        List<string> TargetParameterTypes,
        List<string> TargetParameterNames,
        int TargetGenericParameterCount,
        string TargetResolutionStatus,
        int? TargetMethodToken,
        string? TargetDeclaringType,
        string? TargetMethodName,
        string TargetTraversalStatus,
        string? TargetAssemblyName,
        string? TargetAssemblyVersion,
        string? TargetAssemblySha256,
        string? TargetModuleVersionId,
        List<string> TargetAssemblyCandidates,
        string? TargetFamily,
        bool InvocationConfirmed,
        bool RuntimeDispatchTargetResolved);

    private sealed record LifecycleCallGraphResult(
        int RootCount,
        int NodeCount,
        int EdgeCount,
        int IssueCount,
        bool Truncated,
        string? TruncationReason,
        string GraphPath,
        string IssuesPath,
        long GraphBytes,
        string GraphSha256,
        long IssuesBytes,
        string IssuesSha256);

    private static LifecycleCallGraphResult BuildLifecycleCallGraph(
        MetadataReader reader,
        PEReader peReader,
        IReadOnlyDictionary<MethodDefinitionHandle, string> methodOwners,
        IReadOnlyDictionary<FieldDefinitionHandle, string> fieldOwners,
        IReadOnlyDictionary<string, List<MethodTarget>>? externalMethods,
        string assemblyName,
        string assemblyVersion,
        string assemblySha256,
        string moduleVersionId,
        string outputPrefix)
    {
        const int maximumReachableMethods = 100_000;
        const int maximumEdges = 1_000_000;
        const int maximumDepth = 96;

        var graphPath = outputPrefix + ".callgraph.jsonl";
        var issuesPath = outputPrefix + ".callgraph-issues.jsonl";
        var methodsByToken = new Dictionary<int, LifecycleCallGraphMethod>();
        var localMethods = new Dictionary<string, List<MethodTarget>>(StringComparer.Ordinal);

        foreach (var typeHandle in reader.TypeDefinitions)
        {
            var typeName = FormatTypeHandle(reader, typeHandle);
            var type = reader.GetTypeDefinition(typeHandle);
            foreach (var methodHandle in type.GetMethods())
            {
                var method = reader.GetMethodDefinition(methodHandle);
                var token = MetadataTokens.GetToken(methodHandle);
                var target = ResolveMethod(reader, methodHandle, methodOwners, externalMethods);
                if (target is null)
                    continue;

                target = target with { MetadataToken = token };
                var info = new LifecycleCallGraphMethod(
                    methodHandle,
                    token,
                    typeName,
                    reader.GetString(method.Name),
                    method.RelativeVirtualAddress,
                    method.Attributes.ToString(),
                    method.ImplAttributes.ToString(),
                    target);
                methodsByToken.Add(token, info);

                var key = BuildMethodKey(target.DeclaringType, target.Name, target.ParameterTypes,
                    target.GenericParameterCount, target.HasThis, target.ReturnType);
                if (!localMethods.TryGetValue(key, out var candidates))
                    localMethods.Add(key, candidates = []);
                candidates.Add(target);
            }
        }

        var roots = methodsByToken.Values
            .Where(method => LifecycleMethodNames.Contains(method.MethodName))
            .OrderBy(method => method.MetadataToken)
            .ToList();

        var bestReachability = new Dictionary<int, int>();
        var bestDepth = new Dictionary<int, int>();
        var processedReachability = new Dictionary<int, int>();
        var queue = new Queue<(int Token, int Depth, int ReachabilityRank)>();
        foreach (var root in roots)
        {
            bestReachability[root.MetadataToken] = 0;
            bestDepth[root.MetadataToken] = 0;
            queue.Enqueue((root.MetadataToken, 0, 0));
        }

        var edges = new Dictionary<(int SourceToken, int Offset), LifecycleCallGraphEdge>();
        var unreadableMethods = new HashSet<int>();
        var issues = new List<object>();
        var truncated = false;
        string? truncationReason = null;
        var edgeLimitReported = false;
        var methodLimitReported = false;
        var depthLimitReported = false;

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (processedReachability.TryGetValue(current.Token, out var processedRank) &&
                processedRank <= current.ReachabilityRank)
                continue;
            processedReachability[current.Token] = current.ReachabilityRank;

            if (!methodsByToken.TryGetValue(current.Token, out var source))
                continue;
            if (source.RelativeVirtualAddress == 0)
                continue;

            try
            {
                var body = peReader.GetMethodBody(source.RelativeVirtualAddress);
                var il = body.GetILBytes() ?? Array.Empty<byte>();
                var instructions = DecodeInstructions(reader, il, methodOwners, fieldOwners,
                    externalMethods, localMethods);

                foreach (var instruction in instructions)
                {
                    var opcode = instruction.OpCodeInfo.Name ?? instruction.OpCode;
                    if (opcode == "calli")
                    {
                        var indirectEdge = new LifecycleCallGraphEdge(
                            source.MetadataToken,
                            instruction.Offset,
                            opcode,
                            "unresolved-indirect-call",
                            null,
                            null,
                            [],
                            [],
                            0,
                            "unresolved-indirect-call-signature",
                            null,
                            null,
                            null,
                            "not-traversed-indirect-target",
                            null,
                            null,
                            null,
                            null,
                            [],
                            null,
                            false,
                            false);
                        edges[(source.MetadataToken, instruction.Offset)] = indirectEdge;
                        if (edges.Count >= maximumEdges)
                        {
                            truncated = true;
                            truncationReason ??= "maximum-edge-count-reached";
                            if (!edgeLimitReported)
                            {
                                issues.Add(new
                                {
                                    status = "call-graph-edge-limit-reached",
                                    maximumEdges,
                                    sourceMethodToken = source.MetadataToken,
                                    source.DeclaringType,
                                    source.MethodName,
                                    ilOffset = instruction.Offset
                                });
                                edgeLimitReported = true;
                            }
                            break;
                        }
                        continue;
                    }

                    if (instruction.TokenKind != "method" ||
                        opcode is not ("call" or "callvirt" or "newobj" or "jmp" or "ldftn" or "ldvirtftn"))
                        continue;

                    var target = instruction.ResolvedMethod;
                    var isDelegateTarget = opcode is "ldftn" or "ldvirtftn";
                    var edgeKind = opcode switch
                    {
                        "call" => "direct-call",
                        "callvirt" => "virtual-call-static-target",
                        "newobj" => "constructor-call",
                        "jmp" => "tail-jump-call",
                        "ldftn" => "delegate-function-pointer-candidate",
                        "ldvirtftn" => "virtual-delegate-function-pointer-candidate",
                        _ => "method-reference"
                    };

                    var targetToken = target?.MetadataToken;
                    var targetTraversalStatus = "unresolved-or-external-not-traversed";
                    if (targetToken is int localToken && methodsByToken.TryGetValue(localToken, out var localTarget))
                    {
                        targetTraversalStatus = localTarget.RelativeVirtualAddress == 0
                            ? "same-assembly-definition-without-method-body"
                            : opcode == "callvirt"
                                ? "same-assembly-static-target-traversed-runtime-override-unresolved"
                                : isDelegateTarget
                                    ? "delegate-target-candidate-traversed-not-runtime-confirmed"
                                    : "same-assembly-method-body-traversed";

                        var targetRank = isDelegateTarget || current.ReachabilityRank == 2 ? 2 : 1;
                        var targetDepth = current.Depth + 1;
                        if (targetDepth > maximumDepth)
                        {
                            targetTraversalStatus = "maximum-call-depth-reached-not-traversed";
                            truncated = true;
                            truncationReason ??= "maximum-call-depth-reached";
                            if (!depthLimitReported)
                            {
                                issues.Add(new
                                {
                                    status = "call-graph-depth-limit-reached",
                                    maximumDepth,
                                    sourceMethodToken = source.MetadataToken,
                                    source.DeclaringType,
                                    source.MethodName,
                                    targetMethodToken = localToken,
                                    targetDeclaringType = localTarget.DeclaringType,
                                    targetMethodName = localTarget.MethodName
                                });
                                depthLimitReported = true;
                            }
                        }
                        else if (!bestReachability.TryGetValue(localToken, out var priorRank) ||
                                 targetRank < priorRank)
                        {
                            if (bestReachability.Count >= maximumReachableMethods)
                            {
                                targetTraversalStatus = "maximum-reachable-method-count-reached-not-traversed";
                                truncated = true;
                                truncationReason ??= "maximum-reachable-method-count-reached";
                                if (!methodLimitReported)
                                {
                                    issues.Add(new
                                    {
                                        status = "call-graph-method-limit-reached",
                                        maximumReachableMethods,
                                        sourceMethodToken = source.MetadataToken,
                                        source.DeclaringType,
                                        source.MethodName,
                                        targetMethodToken = localToken,
                                        targetDeclaringType = localTarget.DeclaringType,
                                        targetMethodName = localTarget.MethodName
                                    });
                                    methodLimitReported = true;
                                }
                            }
                            else
                            {
                                bestReachability[localToken] = targetRank;
                                bestDepth[localToken] = targetDepth;
                                queue.Enqueue((localToken, targetDepth, targetRank));
                            }
                        }
                        else if (targetDepth < bestDepth.GetValueOrDefault(localToken, int.MaxValue))
                        {
                            bestDepth[localToken] = targetDepth;
                        }
                    }
                    else if (target?.ResolutionStatus == "resolved-from-api-catalog")
                    {
                        targetTraversalStatus = "external-api-definition-resolved-body-not-in-current-assembly";
                    }
                    else if (target?.ResolutionStatus.Contains("ambiguous", StringComparison.Ordinal) == true)
                    {
                        targetTraversalStatus = "ambiguous-definition-not-traversed";
                    }
                    else if (target is not null)
                    {
                        targetTraversalStatus = "signature-only-or-unresolved-definition-not-traversed";
                    }

                    var edge = new LifecycleCallGraphEdge(
                        source.MetadataToken,
                        instruction.Offset,
                        opcode,
                        edgeKind,
                        target?.Display ?? instruction.TokenTarget,
                        target?.Signature ?? instruction.TokenSignature,
                        target?.ParameterTypes ?? [],
                        target?.ParameterNames ?? [],
                        target?.GenericParameterCount ?? 0,
                        target?.ResolutionStatus ?? "unresolved-method-token",
                        targetToken,
                        target?.DeclaringType,
                        target?.Name,
                        targetTraversalStatus,
                        target?.SourceAssemblyName,
                        target?.SourceAssemblyVersion,
                        target?.SourceAssemblySha256,
                        target?.SourceModuleVersionId,
                        target?.SourceAssemblyCandidates ?? [],
                        target is null || !TrySplitTarget(target.Display, out var owner, out var name)
                            ? null : ClassifyMethod(owner, name),
                        !isDelegateTarget && opcode is "call" or "callvirt" or "newobj" or "jmp",
                        opcode is not ("callvirt" or "ldvirtftn"));
                    edges[(source.MetadataToken, instruction.Offset)] = edge;

                    if (edges.Count >= maximumEdges)
                    {
                        truncated = true;
                        truncationReason ??= "maximum-edge-count-reached";
                        if (!edgeLimitReported)
                        {
                            issues.Add(new
                            {
                                status = "call-graph-edge-limit-reached",
                                maximumEdges,
                                sourceMethodToken = source.MetadataToken,
                                source.DeclaringType,
                                source.MethodName,
                                ilOffset = instruction.Offset
                            });
                            edgeLimitReported = true;
                        }
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                unreadableMethods.Add(source.MetadataToken);
                issues.Add(new
                {
                    status = "call-graph-method-body-unreadable",
                    sourceMethodToken = source.MetadataToken,
                    source.DeclaringType,
                    source.MethodName,
                    source.RelativeVirtualAddress,
                    exceptionType = ex.GetType().FullName,
                    message = ex.Message
                });
            }

            if (truncated && (edgeLimitReported || methodLimitReported))
                break;
        }

        using (var writer = new StreamWriter(graphPath, false, new UTF8Encoding(false)))
        {
            foreach (var token in bestReachability.Keys.OrderBy(value => value))
            {
                var method = methodsByToken[token];
                var rank = bestReachability[token];
                writer.WriteLine(JsonSerializer.Serialize(new
                {
                    recordType = "node",
                    assemblyName,
                    assemblyVersion,
                    assemblySha256,
                    moduleVersionId,
                    declaringType = method.DeclaringType,
                    methodName = method.MethodName,
                    methodSignature = method.Target.Signature,
                    metadataToken = method.MetadataToken,
                    relativeVirtualAddress = method.RelativeVirtualAddress,
                    methodAttributes = method.MethodAttributes,
                    implementationAttributes = method.ImplementationAttributes,
                    isLifecycleRoot = LifecycleMethodNames.Contains(method.MethodName),
                    reachabilityStatus = rank switch
                    {
                        0 => "lifecycle-root-candidate",
                        1 => "direct-call-reachable",
                        _ => "delegate-target-candidate"
                    },
                    reachabilityDepth = bestDepth.GetValueOrDefault(token),
                    methodBodyStatus = method.RelativeVirtualAddress == 0
                        ? "no-managed-method-body"
                        : unreadableMethods.Contains(method.MetadataToken)
                            ? "method-body-unreadable"
                            : "managed-method-body-present",
                    evidenceStatus = "static-il-reachability-candidate-not-runtime-confirmed"
                }));
            }

            foreach (var edge in edges.Values
                         .OrderBy(item => item.SourceMethodToken)
                         .ThenBy(item => item.IlOffset))
            {
                var source = methodsByToken[edge.SourceMethodToken];
                var sourceRank = bestReachability.GetValueOrDefault(edge.SourceMethodToken, 0);
                writer.WriteLine(JsonSerializer.Serialize(new
                {
                    recordType = "edge",
                    assemblyName,
                    assemblyVersion,
                    assemblySha256,
                    moduleVersionId,
                    sourceMethodToken = edge.SourceMethodToken,
                    sourceDeclaringType = source.DeclaringType,
                    sourceMethodName = source.MethodName,
                    sourceReachabilityStatus = sourceRank switch
                    {
                        0 => "lifecycle-root-candidate",
                        1 => "direct-call-reachable",
                        _ => "delegate-target-candidate"
                    },
                    ilOffset = edge.IlOffset,
                    opcode = edge.OpCode,
                    edgeKind = edge.EdgeKind,
                    target = edge.TargetDisplay,
                    targetSignature = edge.TargetSignature,
                    targetParameterTypes = edge.TargetParameterTypes,
                    targetParameterNames = edge.TargetParameterNames,
                    targetGenericParameterCount = edge.TargetGenericParameterCount,
                    targetResolutionStatus = edge.TargetResolutionStatus,
                    targetMethodToken = edge.TargetMethodToken,
                    targetDeclaringType = edge.TargetDeclaringType,
                    targetMethodName = edge.TargetMethodName,
                    targetTraversalStatus = edge.TargetTraversalStatus,
                    targetAssemblyName = edge.TargetAssemblyName,
                    targetAssemblyVersion = edge.TargetAssemblyVersion,
                    targetAssemblySha256 = edge.TargetAssemblySha256,
                    targetModuleVersionId = edge.TargetModuleVersionId,
                    targetAssemblyCandidates = edge.TargetAssemblyCandidates,
                    targetFamily = edge.TargetFamily,
                    invocationConfirmedByIlOpcode = edge.InvocationConfirmed,
                    runtimeDispatchTargetResolved = edge.RuntimeDispatchTargetResolved,
                    evidenceStatus = "static-il-edge-candidate-not-runtime-confirmed"
                }));
            }
        }

        using (var writer = new StreamWriter(issuesPath, false, new UTF8Encoding(false)))
        {
            foreach (var issue in issues)
                writer.WriteLine(JsonSerializer.Serialize(issue));
        }

        static (long Bytes, string Sha256) Evidence(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return (stream.Length, Convert.ToHexString(SHA256.HashData(stream)));
        }

        var graphEvidence = Evidence(graphPath);
        var issuesEvidence = Evidence(issuesPath);
        return new LifecycleCallGraphResult(
            roots.Count,
            bestReachability.Count,
            edges.Count,
            issues.Count,
            truncated,
            truncationReason,
            graphPath,
            issuesPath,
            graphEvidence.Bytes,
            graphEvidence.Sha256,
            issuesEvidence.Bytes,
            issuesEvidence.Sha256);
    }
}
