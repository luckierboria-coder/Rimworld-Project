using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace CSM.SaveAnalyzer;

internal static partial class DefCatalogAnalyzer
{
    private sealed record PatchSimulationResult(
        bool SimulatedAny,
        bool Complete,
        int AppliedCount,
        int FailedCount,
        int UnsupportedCount,
        int SkippedCount,
        int EffectiveDefinitionCount,
        int EffectiveUniqueDefNameCount,
        int EffectiveDuplicateDefNameGroupCount,
        string EffectiveDefinitionsPath,
        string EffectiveDefinitionsXmlPath,
        string PatchEffectsPath,
        List<object> Issues);

    private sealed record PatchSource(
        string PackageId,
        string? ModName,
        int PackageOrder,
        string SourceFile,
        string SourceFileSha256,
        string LoadFolder);

    private sealed record PatchApplicationResult(
        bool Supported,
        bool Applied,
        string Status,
        string? Reason,
        int MatchedNodeCount,
        List<string> AffectedDefNames,
        string BeforeSha256,
        string AfterSha256,
        List<object> ChildEffects);

    private sealed record PatchConditionContext(
        HashSet<string> ActiveModNames,
        HashSet<string> KnownInstalledModNames);

    private sealed class DefProvenance
    {
        public required string PackageId { get; init; }
        public string? ModName { get; init; }
        public required int PackageOrder { get; init; }
        public required string SourceFile { get; init; }
        public required string SourceFileSha256 { get; init; }
        public required string LoadFolder { get; init; }
        public List<object> PatchHistory { get; } = [];
    }

    private static PatchSimulationResult SimulatePatchOperations(
        IReadOnlyList<(ModRoot Root, ContentFolder Folder, int PackageOrder)> activeContentFolders,
        IReadOnlyList<ModRoot> discoveredRoots,
        bool sourceCatalogComplete,
        string outputPrefix)
    {
        var effectiveDefinitionsPath = outputPrefix + ".effective-defs.jsonl";
        var effectiveDefinitionsXmlPath = outputPrefix + ".effective-defs.xml";
        var patchEffectsPath = outputPrefix + ".patch-effects.jsonl";
        var issues = new List<object>();
        var definitionsDocument = new XDocument(new XElement("Defs"));
        var provenance = new Dictionary<XElement, DefProvenance>();
        var definitionSourceComplete = true;
        var conditionContext = new PatchConditionContext(
            activeContentFolders.Select(item => item.Root.ModName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase),
            discoveredRoots.Select(root => root.ModName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase));

        foreach (var content in activeContentFolders)
        {
            var defsDirectory = Path.Combine(content.Folder.FullPath, "Defs");
            if (!Directory.Exists(defsDirectory))
                continue;

            foreach (var file in Directory.EnumerateFiles(defsDirectory, "*.xml", SearchOption.AllDirectories)
                         .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var sourceDocument = LoadSafeDocument(file);
                    var sourceElements = sourceDocument.Root is null
                        ? []
                        : sourceDocument.Root.Name.LocalName.Equals("Defs", StringComparison.OrdinalIgnoreCase)
                            ? sourceDocument.Root.Elements().ToList()
                            : [sourceDocument.Root];
                    var fileHash = HashFile(file);
                    var relativeFile = Path.GetRelativePath(content.Root.Path, file).Replace('\\', '/');
                    foreach (var sourceElement in sourceElements)
                    {
                        var clone = new XElement(sourceElement);
                        definitionsDocument.Root!.Add(clone);
                        provenance[clone] = new DefProvenance
                        {
                            PackageId = content.Root.PackageId,
                            ModName = content.Root.ModName,
                            PackageOrder = content.PackageOrder,
                            SourceFile = relativeFile,
                            SourceFileSha256 = fileHash,
                            LoadFolder = content.Folder.RelativePath
                        };
                    }
                }
                catch (Exception ex)
                {
                    definitionSourceComplete = false;
                    issues.Add(new
                    {
                        status = "patch-simulation-def-source-unreadable",
                        packageId = content.Root.PackageId,
                        sourceFile = Path.GetRelativePath(content.Root.Path, file).Replace('\\', '/'),
                        exceptionType = ex.GetType().FullName,
                        message = ex.Message
                    });
                }
            }
        }

        var appliedCount = 0;
        var failedCount = 0;
        var unsupportedCount = 0;
        var skippedCount = 0;
        var simulationComplete = sourceCatalogComplete && definitionSourceComplete;
        var simulationBlocked = !simulationComplete;

        using (var effectsWriter = new StreamWriter(patchEffectsPath, false, new UTF8Encoding(false)))
        {
            foreach (var content in activeContentFolders)
            {
                var patchesDirectory = Path.Combine(content.Folder.FullPath, "Patches");
                if (!Directory.Exists(patchesDirectory))
                    continue;

                foreach (var file in Directory.EnumerateFiles(patchesDirectory, "*.xml", SearchOption.AllDirectories)
                             .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
                {
                    XDocument patchDocument;
                    string patchFileHash;
                    try
                    {
                        patchDocument = LoadSafeDocument(file);
                        patchFileHash = HashFile(file);
                    }
                    catch (Exception ex)
                    {
                        simulationComplete = false;
                        simulationBlocked = true;
                        issues.Add(new
                        {
                            status = "patch-simulation-file-unreadable",
                            packageId = content.Root.PackageId,
                            sourceFile = Path.GetRelativePath(content.Root.Path, file).Replace('\\', '/'),
                            exceptionType = ex.GetType().FullName,
                            message = ex.Message
                        });
                        continue;
                    }

                    var operations = patchDocument.Root is null
                        ? []
                        : IsPatchOperation(patchDocument.Root)
                            ? [patchDocument.Root]
                            : patchDocument.Root.Elements().Where(IsPatchOperation).ToList();

                    var relativeFile = Path.GetRelativePath(content.Root.Path, file).Replace('\\', '/');
                    for (var operationIndex = 0; operationIndex < operations.Count; operationIndex++)
                    {
                        var operation = operations[operationIndex];
                        var operationClass = AttributeValue(operation, "Class") ?? operation.Name.LocalName;
                        var xpath = ChildValue(operation, "xpath");
                        string status;
                        string? reason = null;
                        var matchedNodeCount = 0;
                        var affectedDefNames = new List<string>();
                        var beforeSha256 = HashText(string.Empty);
                        var afterSha256 = HashText(string.Empty);
                        var resultChildEffectsForOutput = new List<object>();

                        if (simulationBlocked)
                        {
                            skippedCount++;
                            status = "skipped-after-unsupported-or-unreadable-patch-effect";
                            reason = "The aggregate Def XML is incomplete or an earlier unsupported/unreadable patch may have changed it; later operations are not simulated.";
                        }
                        else
                        {
                            var source = new PatchSource(
                                content.Root.PackageId,
                                content.Root.ModName,
                                content.PackageOrder,
                                relativeFile,
                                patchFileHash,
                                content.Folder.RelativePath);
                            var result = ApplyPatchOperation(operation, operationClass,
                                definitionsDocument, provenance, source, conditionContext, depth: 0);
                            matchedNodeCount = result.MatchedNodeCount;
                            affectedDefNames = result.AffectedDefNames;
                            beforeSha256 = result.BeforeSha256;
                            afterSha256 = result.AfterSha256;
                            resultChildEffectsForOutput = result.ChildEffects;
                            status = result.Status;
                            reason = result.Reason;

                            if (!result.Supported)
                            {
                                unsupportedCount++;
                                simulationComplete = false;
                                simulationBlocked = true;
                            }
                            else if (result.Applied)
                            {
                                appliedCount++;
                            }
                            else
                            {
                                failedCount++;
                            }
                        }

                        effectsWriter.WriteLine(JsonSerializer.Serialize(new
                        {
                            recordType = "patch-effect",
                            packageId = content.Root.PackageId,
                            modName = content.Root.ModName,
                            packageOrder = content.PackageOrder,
                            sourceFile = relativeFile,
                            sourceFileSha256 = patchFileHash,
                            loadFolder = content.Folder.RelativePath,
                            operationIndex,
                            operationClass,
                            xpath,
                            status,
                            reason,
                            matchedNodeCount,
                            affectedDefNames,
                            beforeSha256,
                            afterSha256,
                            childEffects = resultChildEffectsForOutput,
                            effectEvidence = "static-xml-simulation-not-runtime-patch-execution"
                        }));
                        if (status == "failed-sequence-after-partial-effects")
                        {
                            issues.Add(new
                            {
                                status = "patch-operation-failed-after-partial-effects",
                                packageId = content.Root.PackageId,
                                sourceFile = relativeFile,
                                operationIndex,
                                operationClass,
                                xpath,
                                reason
                            });
                        }
                        else if (!resultIsKnownNoOp(status) && status.StartsWith("failed-", StringComparison.Ordinal))
                        {
                            issues.Add(new
                            {
                                status = "patch-operation-known-no-op",
                                packageId = content.Root.PackageId,
                                sourceFile = relativeFile,
                                operationIndex,
                                operationClass,
                                xpath,
                                reason
                            });
                        }
                        if (!resultIsKnownNoOp(status) && status.StartsWith("unsupported-", StringComparison.Ordinal))
                        {
                            issues.Add(new
                            {
                                status = "patch-operation-unsupported",
                                packageId = content.Root.PackageId,
                                sourceFile = relativeFile,
                                operationIndex,
                                operationClass,
                                xpath,
                                reason
                            });
                        }
                    }
                }
            }
        }

        var effectiveDefinitionCount = definitionsDocument.Root!.Elements().Count();
        var effectiveDefNames = definitionsDocument.Root.Elements()
            .Select(element => ChildValue(element, "defName"))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .ToList();
        var effectiveUniqueDefNameCount = effectiveDefNames.Distinct(StringComparer.Ordinal).Count();
        var effectiveDuplicateDefNameGroupCount = effectiveDefNames
            .GroupBy(value => value, StringComparer.Ordinal)
            .Count(group => group.Count() > 1);

        using (var writer = new StreamWriter(effectiveDefinitionsPath, false, new UTF8Encoding(false)))
        {
            foreach (var element in definitionsDocument.Root.Elements())
            {
                provenance.TryGetValue(element, out var source);
                var xml = element.ToString(SaveOptions.DisableFormatting);
                var defName = ChildValue(element, "defName");
                var definitionName = AttributeValue(element, "Name") ?? ChildValue(element, "Name");
                var isAbstract = bool.TryParse(AttributeValue(element, "Abstract") ?? ChildValue(element, "Abstract"), out var abstractValue) &&
                                 abstractValue;
                writer.WriteLine(JsonSerializer.Serialize(new
                {
                    recordType = "effective-def",
                    defName,
                    definitionName,
                    defType = element.Name.LocalName,
                    packageId = source?.PackageId,
                    modName = source?.ModName,
                    packageOrder = source?.PackageOrder,
                    sourceFile = source?.SourceFile,
                    sourceFileSha256 = source?.SourceFileSha256,
                    loadFolder = source?.LoadFolder,
                    isAbstract,
                    parentName = AttributeValue(element, "ParentName") ?? ChildValue(element, "ParentName"),
                    patchHistory = source?.PatchHistory ?? [],
                    effectiveXmlSha256 = HashText(xml),
                    evidenceStatus = "static-patch-simulation-candidate-not-runtime-defdatabase"
                }));
            }
        }

        File.WriteAllText(effectiveDefinitionsXmlPath,
            definitionsDocument.ToString(SaveOptions.DisableFormatting), new UTF8Encoding(false));

        return new PatchSimulationResult(
            appliedCount > 0,
            simulationComplete,
            appliedCount,
            failedCount,
            unsupportedCount,
            skippedCount,
            effectiveDefinitionCount,
            effectiveUniqueDefNameCount,
            effectiveDuplicateDefNameGroupCount,
            effectiveDefinitionsPath,
            effectiveDefinitionsXmlPath,
            patchEffectsPath,
            issues);
    }

    private static PatchApplicationResult ApplyPatchOperation(
        XElement operation,
        string operationClass,
        XDocument definitionsDocument,
        Dictionary<XElement, DefProvenance> provenance,
        PatchSource source,
        PatchConditionContext conditionContext,
        int depth)
    {
        if (depth > 64)
            return Unsupported("unsupported-operation-depth-limit", "Nested PatchOperation depth exceeded the static safety limit of 64.");
        if (operation.DescendantsAndSelf().Any(element =>
                AttributeValue(element, "MayRequire") is not null ||
                AttributeValue(element, "MayRequireAnyOf") is not null))
            return Unsupported("unsupported-may-require-condition-not-applied",
                "MayRequire/MayRequireAnyOf on an operation or value node needs exact game-version and DLC identity evaluation.");

        switch (operationClass)
        {
            case "PatchOperationSequence":
            {
                var operationsElement = operation.Elements().FirstOrDefault(element =>
                    element.Name.LocalName.Equals("operations", StringComparison.OrdinalIgnoreCase));
                var children = operationsElement?.Elements().ToList() ?? [];
                if (children.Count == 0)
                    return Failed("failed-empty-sequence", "PatchOperationSequence has no child operations.");

                var before = Snapshot(definitionsDocument.Root!.Elements());
                var affected = new HashSet<string>(StringComparer.Ordinal);
                var childEffects = new List<object>();
                var matched = 0;
                foreach (var child in children)
                {
                    if (!IsPatchOperation(child))
                        return Unsupported("unsupported-sequence-child",
                            "Every sequence item must declare a PatchOperation Class.");
                    var childClass = AttributeValue(child, "Class") ?? child.Name.LocalName;
                    var childResult = ApplyPatchOperation(child, childClass, definitionsDocument,
                        provenance, source, conditionContext, depth + 1);
                    childEffects.Add(CreateChildEffect(child, childClass, childResult));
                    matched += childResult.MatchedNodeCount;
                    affected.UnionWith(childResult.AffectedDefNames);
                    if (!childResult.Supported)
                        return new PatchApplicationResult(false, false, "unsupported-sequence-child",
                            childResult.Reason ?? "A nested sequence operation is unsupported.",
                            matched, affected.OrderBy(value => value, StringComparer.Ordinal).ToList(),
                            HashText(before), HashText(Snapshot(definitionsDocument.Root!.Elements())), childEffects);
                    if (!childResult.Applied)
                    {
                        var beforeHash = HashText(before);
                        var afterHash = HashText(Snapshot(definitionsDocument.Root!.Elements()));
                        var status = beforeHash.Equals(afterHash, StringComparison.Ordinal)
                            ? "failed-sequence-child"
                            : "failed-sequence-after-partial-effects";
                        var reason = childResult.Reason ??
                            "A nested sequence operation failed; later sequence items were not executed.";
                        if (status == "failed-sequence-after-partial-effects")
                            reason += " Earlier sequence items changed the aggregate Def XML and those known changes remain in the simulation.";
                        return new PatchApplicationResult(true, false, status, reason,
                            matched, affected.OrderBy(value => value, StringComparer.Ordinal).ToList(),
                            beforeHash, afterHash, childEffects);
                    }
                }
                return new PatchApplicationResult(true, true, "applied-static-simulation", null,
                    matched, affected.OrderBy(value => value, StringComparer.Ordinal).ToList(),
                    HashText(before), HashText(Snapshot(definitionsDocument.Root!.Elements())), childEffects);
            }
            case "PatchOperationConditional":
            {
                var xpath = ChildValue(operation, "xpath");
                if (string.IsNullOrWhiteSpace(xpath))
                    return Failed("failed-missing-xpath", "PatchOperationConditional has no XPath selector.");
                bool matched;
                try
                {
                    matched = definitionsDocument.XPathSelectElements(xpath).Any();
                }
                catch (Exception ex)
                {
                    return Failed("failed-invalid-xpath", ex.Message);
                }
                return ApplyConditionalBranch(operation, matched ? "match" : "nomatch",
                    matched ? "conditional-xpath-matched" : "conditional-xpath-did-not-match",
                    definitionsDocument, provenance, source, conditionContext, depth);
            }
            case "PatchOperationFindMod":
            {
                var modsElement = operation.Elements().FirstOrDefault(element =>
                    element.Name.LocalName.Equals("mods", StringComparison.OrdinalIgnoreCase));
                var requestedNames = modsElement?.Elements()
                    .Where(element => element.Name.LocalName.Equals("li", StringComparison.OrdinalIgnoreCase))
                    .Select(element => element.Value.Trim())
                    .Where(value => value.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList() ?? [];
                if (requestedNames.Count == 0)
                    return Failed("failed-findmod-empty-mod-list", "PatchOperationFindMod has no display names in its mods list.");

                var matchedName = requestedNames.FirstOrDefault(conditionContext.ActiveModNames.Contains);
                if (matchedName is not null)
                    return ApplyConditionalBranch(operation, "match", "findmod-active-display-name-match:" + matchedName,
                        definitionsDocument, provenance, source, conditionContext, depth);

                var unknownNames = requestedNames.Where(name => !conditionContext.KnownInstalledModNames.Contains(name)).ToList();
                if (unknownNames.Count > 0)
                    return Unsupported("unsupported-findmod-unresolved-display-name",
                        "No active Mod display-name match was found, but these names are not mapped to supplied Mod roots and may be DLC expansion labels: " +
                        string.Join(", ", unknownNames));

                return ApplyConditionalBranch(operation, "nomatch", "findmod-no-active-display-name-match",
                    definitionsDocument, provenance, source, conditionContext, depth);
            }
            case "PatchOperationTest":
            {
                var xpath = ChildValue(operation, "xpath");
                if (string.IsNullOrWhiteSpace(xpath))
                    return Failed("failed-missing-xpath", "PatchOperationTest has no XPath selector.");
                try
                {
                    var count = definitionsDocument.XPathSelectElements(xpath).Count();
                    return count > 0
                        ? new PatchApplicationResult(true, true, "applied-static-test-passed", null,
                            count, [], HashText(string.Empty), HashText(string.Empty), [])
                        : Failed("failed-test-no-xpath-match", "PatchOperationTest XPath selected no XML elements.");
                }
                catch (Exception ex)
                {
                    return Failed("failed-invalid-xpath", ex.Message);
                }
            }
            default:
                return ApplySimplePatchOperation(operation, operationClass,
                    definitionsDocument, provenance, source);
        }
    }

    private static PatchApplicationResult ApplyConditionalBranch(
        XElement operation,
        string branchName,
        string conditionStatus,
        XDocument definitionsDocument,
        Dictionary<XElement, DefProvenance> provenance,
        PatchSource source,
        PatchConditionContext conditionContext,
        int depth)
    {
        var branch = operation.Elements().FirstOrDefault(element =>
            element.Name.LocalName.Equals(branchName, StringComparison.OrdinalIgnoreCase));
        if (branch is null)
            return new PatchApplicationResult(true, true, "applied-static-simulation-noop",
                conditionStatus + "; no " + branchName + " branch was supplied.",
                0, [], HashText(string.Empty), HashText(string.Empty), []);
        if (!IsPatchOperation(branch))
            return Unsupported("unsupported-condition-branch",
                "The " + branchName + " branch must itself declare a PatchOperation Class.");

        var branchClass = AttributeValue(branch, "Class") ?? branch.Name.LocalName;
        var result = ApplyPatchOperation(branch, branchClass, definitionsDocument,
            provenance, source, conditionContext, depth + 1);
        return result with
        {
            Reason = conditionStatus + "; " + (result.Reason ?? "selected branch evaluated."),
            ChildEffects = [CreateChildEffect(branch, branchClass, result)]
        };
    }

    private static object CreateChildEffect(
        XElement operation, string operationClass, PatchApplicationResult result) => new
    {
        operationClass,
        xpath = ChildValue(operation, "xpath"),
        result.Status,
        result.Reason,
        result.MatchedNodeCount,
        result.AffectedDefNames,
        result.BeforeSha256,
        result.AfterSha256,
        result.ChildEffects
    };

    private static PatchApplicationResult ApplySimplePatchOperation(
        XElement operation,
        string operationClass,
        XDocument definitionsDocument,
        Dictionary<XElement, DefProvenance> provenance,
        PatchSource source)
    {
        var supportedOperation = operationClass is "PatchOperationAdd" or "PatchOperationReplace" or
            "PatchOperationRemove" or "PatchOperationInsert" or "PatchOperationAttributeAdd" or
            "PatchOperationAttributeSet" or "PatchOperationAttributeRemove" or "PatchOperationSetName";
        if (!supportedOperation)
            return Unsupported("unsupported-patch-operation", "This operation class is not in the C.2.1 safe simulation subset.");

        var xpath = ChildValue(operation, "xpath");
        if (string.IsNullOrWhiteSpace(xpath))
            return Failed("failed-missing-xpath", "The operation has no XPath selector.");

        List<XElement> targets;
        try
        {
            targets = definitionsDocument.XPathSelectElements(xpath).ToList();
        }
        catch (Exception ex)
        {
            return Failed("failed-invalid-xpath", ex.Message);
        }

        if (targets.Count == 0)
            return Failed("failed-no-xpath-match", "The XPath selected no XML elements.");
        var before = Snapshot(targets);
        var affectedNames = new HashSet<string>(StringComparer.Ordinal);
        var afterElements = new List<XElement>();

        switch (operationClass)
        {
            case "PatchOperationAdd":
            {
                var values = ReadValueElements(operation);
                if (values.Count == 0)
                    return Failed("failed-empty-value", "PatchOperationAdd has no child elements under value.");
                var order = ChildValue(operation, "order") ?? "Append";
                if (!order.Equals("Append", StringComparison.OrdinalIgnoreCase) &&
                    !order.Equals("Prepend", StringComparison.OrdinalIgnoreCase))
                    return Unsupported("unsupported-add-order", "Only Append and Prepend are simulated for PatchOperationAdd.");

                foreach (var target in targets)
                {
                    if (target == definitionsDocument.Root)
                    {
                        AddElements(target, values, order);
                        foreach (var added in order.Equals("Prepend", StringComparison.OrdinalIgnoreCase)
                                     ? target.Elements().Take(values.Count) : target.Elements().TakeLast(values.Count))
                        {
                            provenance[added] = CreatePatchProvenance(source, operationClass, xpath);
                            afterElements.Add(added);
                        }
                    }
                    else
                    {
                        var top = FindTopLevelDef(target, definitionsDocument.Root!);
                        AddElements(target, values, order);
                        if (top is not null)
                        {
                            AddPatchHistory(provenance, top, source, operationClass, xpath);
                            afterElements.Add(top);
                            AddAffectedName(affectedNames, top);
                        }
                    }
                }
                break;
            }
            case "PatchOperationReplace":
            {
                var values = ReadValueElements(operation);
                if (values.Count == 0)
                    return Failed("failed-empty-value", "PatchOperationReplace has no child elements under value.");
                if (targets.Any(target => target.Parent is null))
                    return Unsupported("unsupported-root-replacement", "Replacing the aggregate Defs document root is not supported.");

                foreach (var target in targets)
                {
                    var top = FindTopLevelDef(target, definitionsDocument.Root!);
                    AddAffectedName(affectedNames, top);
                    var replacements = values.Select(element => new XElement(element)).ToList();
                    target.ReplaceWith(replacements.Cast<object>().ToArray());
                    if (top == target)
                    {
                        provenance.Remove(top);
                        foreach (var replacement in replacements)
                        {
                            provenance[replacement] = CreatePatchProvenance(source, operationClass, xpath);
                            afterElements.Add(replacement);
                            AddAffectedName(affectedNames, replacement);
                        }
                    }
                    else if (top is not null)
                    {
                        AddPatchHistory(provenance, top, source, operationClass, xpath);
                        afterElements.Add(top);
                    }
                }
                break;
            }
            case "PatchOperationRemove":
            {
                if (targets.Any(target => target.Parent is null))
                    return Unsupported("unsupported-root-removal", "Removing the aggregate Defs document root is not supported.");
                foreach (var target in targets)
                {
                    var top = FindTopLevelDef(target, definitionsDocument.Root!);
                    AddAffectedName(affectedNames, top);
                    if (top == target)
                        provenance.Remove(top);
                    else if (top is not null)
                    {
                        AddPatchHistory(provenance, top, source, operationClass, xpath);
                        afterElements.Add(top);
                    }
                    target.Remove();
                }
                break;
            }
            case "PatchOperationInsert":
            {
                var values = ReadValueElements(operation);
                if (values.Count == 0)
                    return Failed("failed-empty-value", "PatchOperationInsert has no child elements under value.");
                if (targets.Any(target => target.Parent is null))
                    return Unsupported("unsupported-root-insert", "Inserting siblings beside the aggregate Defs root is not supported.");
                var order = ChildValue(operation, "order") ?? "Prepend";
                if (!order.Equals("Append", StringComparison.OrdinalIgnoreCase) &&
                    !order.Equals("Prepend", StringComparison.OrdinalIgnoreCase))
                    return Unsupported("unsupported-insert-order", "Only Append and Prepend are simulated for PatchOperationInsert.");

                foreach (var target in targets)
                {
                    var top = FindTopLevelDef(target, definitionsDocument.Root!);
                    AddAffectedName(affectedNames, top);
                    var inserted = values.Select(element => new XElement(element)).ToList();
                    if (order.Equals("Prepend", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (var element in inserted.AsEnumerable().Reverse())
                            target.AddBeforeSelf(element);
                    }
                    else
                    {
                        XNode anchor = target;
                        foreach (var element in inserted)
                        {
                            anchor.AddAfterSelf(element);
                            anchor = element;
                        }
                    }

                    if (target.Parent == definitionsDocument.Root)
                    {
                        foreach (var element in inserted)
                        {
                            provenance[element] = CreatePatchProvenance(source, operationClass, xpath);
                            afterElements.Add(element);
                            AddAffectedName(affectedNames, element);
                        }
                    }
                    else if (top is not null)
                    {
                        AddPatchHistory(provenance, top, source, operationClass, xpath);
                        afterElements.Add(top);
                    }
                }
                break;
            }
            case "PatchOperationAttributeAdd":
            case "PatchOperationAttributeSet":
            case "PatchOperationAttributeRemove":
            {
                var attributeName = ChildValue(operation, "attribute");
                if (string.IsNullOrWhiteSpace(attributeName))
                    return Failed("failed-missing-attribute-name", "Attribute operation has no attribute name.");
                try
                {
                    XmlConvert.VerifyName(attributeName);
                }
                catch (Exception ex)
                {
                    return Failed("failed-invalid-attribute-name", ex.Message);
                }

                var value = ChildValue(operation, "value");
                if (operationClass != "PatchOperationAttributeRemove" && value is null)
                    return Failed("failed-missing-attribute-value", "AttributeAdd/Set has no value.");
                if (operationClass == "PatchOperationAttributeAdd" &&
                    targets.Any(target => target.Attribute(attributeName) is not null))
                    return Failed("failed-attribute-already-exists", "At least one selected element already has the attribute.");
                if (operationClass == "PatchOperationAttributeRemove" &&
                    targets.Any(target => target.Attribute(attributeName) is null))
                    return Failed("failed-attribute-not-found", "At least one selected element does not have the attribute.");

                foreach (var target in targets)
                {
                    if (operationClass == "PatchOperationAttributeRemove")
                        target.Attribute(attributeName)!.Remove();
                    else
                        target.SetAttributeValue(attributeName, value);
                    var top = FindTopLevelDef(target, definitionsDocument.Root!);
                    if (top is not null)
                    {
                        AddPatchHistory(provenance, top, source, operationClass, xpath);
                        afterElements.Add(top);
                        AddAffectedName(affectedNames, top);
                    }
                    else
                    {
                        afterElements.Add(target);
                    }
                }
                break;
            }
            case "PatchOperationSetName":
            {
                var newName = ChildValue(operation, "name");
                if (string.IsNullOrWhiteSpace(newName))
                    return Failed("failed-missing-new-name", "PatchOperationSetName has no name value.");
                try
                {
                    XmlConvert.VerifyName(newName);
                }
                catch (Exception ex)
                {
                    return Failed("failed-invalid-new-name", ex.Message);
                }
                foreach (var target in targets)
                {
                    var top = FindTopLevelDef(target, definitionsDocument.Root!);
                    AddAffectedName(affectedNames, top);
                    target.Name = XName.Get(newName, target.Name.NamespaceName);
                    if (top is not null)
                    {
                        AddPatchHistory(provenance, top, source, operationClass, xpath);
                        afterElements.Add(top);
                    }
                    else
                    {
                        afterElements.Add(target);
                    }
                }
                break;
            }
            default:
                return Unsupported("unsupported-patch-operation", "This operation class is not in the C.2.1 safe simulation subset.");
        }

        var after = Snapshot(afterElements.Distinct());
        return new PatchApplicationResult(true, true, "applied-static-simulation", null,
            targets.Count, affectedNames.OrderBy(value => value, StringComparer.Ordinal).ToList(),
            HashText(before), HashText(after), []);
    }

    private static PatchApplicationResult Failed(string status, string reason) =>
        new(true, false, status, reason, 0, [], HashText(string.Empty), HashText(string.Empty), []);

    private static PatchApplicationResult Unsupported(string status, string reason) =>
        new(false, false, status, reason, 0, [], HashText(string.Empty), HashText(string.Empty), []);

    private static List<XElement> ReadValueElements(XElement operation) =>
        operation.Elements().FirstOrDefault(element =>
            element.Name.LocalName.Equals("value", StringComparison.OrdinalIgnoreCase))
            ?.Elements().Select(element => new XElement(element)).ToList() ?? [];

    private static void AddElements(XElement target, IReadOnlyList<XElement> values, string order)
    {
        var clones = values.Select(element => new XElement(element)).ToList();
        if (order.Equals("Prepend", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var element in clones.AsEnumerable().Reverse())
                target.AddFirst(element);
        }
        else
        {
            target.Add(clones);
        }
    }

    private static XElement? FindTopLevelDef(XElement element, XElement defsRoot)
    {
        var current = element;
        while (current.Parent is XElement parent && parent != defsRoot)
            current = parent;
        return current.Parent == defsRoot ? current : null;
    }

    private static void AddAffectedName(HashSet<string> names, XElement? element)
    {
        if (element is null)
            return;
        var defName = ChildValue(element, "defName");
        if (!string.IsNullOrWhiteSpace(defName))
            names.Add(defName);
    }

    private static void AddPatchHistory(
        Dictionary<XElement, DefProvenance> provenance,
        XElement topLevel,
        PatchSource source,
        string operationClass,
        string xpath)
    {
        if (!provenance.TryGetValue(topLevel, out var record))
            return;
        record.PatchHistory.Add(new
        {
            packageId = source.PackageId,
            modName = source.ModName,
            packageOrder = source.PackageOrder,
            sourceFile = source.SourceFile,
            sourceFileSha256 = source.SourceFileSha256,
            loadFolder = source.LoadFolder,
            operationClass,
            xpath,
            status = "applied-static-simulation"
        });
    }

    private static DefProvenance CreatePatchProvenance(
        PatchSource source, string operationClass, string xpath)
    {
        var record = new DefProvenance
        {
            PackageId = source.PackageId,
            ModName = source.ModName,
            PackageOrder = source.PackageOrder,
            SourceFile = source.SourceFile,
            SourceFileSha256 = source.SourceFileSha256,
            LoadFolder = source.LoadFolder
        };
        record.PatchHistory.Add(new
        {
            packageId = source.PackageId,
            modName = source.ModName,
            packageOrder = source.PackageOrder,
            sourceFile = source.SourceFile,
            sourceFileSha256 = source.SourceFileSha256,
            loadFolder = source.LoadFolder,
            operationClass,
            xpath,
            status = "created-by-static-patch-simulation"
        });
        return record;
    }

    private static string Snapshot(IEnumerable<XElement> elements) =>
        string.Join("\n", elements.Select(element => element.ToString(SaveOptions.DisableFormatting)));

    private static string HashText(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static bool resultIsKnownNoOp(string status) =>
        status is "applied-static-simulation" or "applied-static-simulation-noop" or
            "applied-static-test-passed" or "skipped-after-unsupported-or-unreadable-patch-effect";
}
