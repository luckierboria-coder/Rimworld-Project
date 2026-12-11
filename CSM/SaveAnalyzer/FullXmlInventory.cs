using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace CSM.SaveAnalyzer;

// Structural inventory independent of Scribe Class/Def heuristics.
// All source bytes are retained; decoded XML events are not runtime object semantics.
internal static class FullXmlInventory
{
    internal sealed record Manifest(string FormatVersion, string SourceSha256, long SourceBytes,
        string EventsSha256, long EventsBytes, long Events, long Elements, long Attributes,
        long ValueChunks, Dictionary<string, long> NodeTypes, string NormalizedModelSha256,
        long NormalizedModelBytes, long NormalizedModelRecords, string ObjectIndexSha256,
        long ObjectIndexBytes, long ObjectIndexRecords, string ScalarIndexSha256,
        long ScalarIndexBytes, long ScalarIndexRecords, string CollectionIndexSha256,
        long CollectionIndexBytes, long CollectionIndexRecords, string FieldPathIndexSha256,
        long FieldPathIndexBytes, long FieldPathIndexRecords, bool RuntimeSemanticsVerified);

    public static Manifest Create(string sourcePath, string outputPath)
    {
        using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var sourceBytes = source.Length;
        var sourceHash = Convert.ToHexString(SHA256.HashData(source));
        source.Position = 0;
        bool created = false;
        string? normalizedTempPath = null;
        string? objectIndexTempPath = null;
        string? scalarIndexTempPath = null;
        string? collectionIndexTempPath = null;
        string? fieldPathIndexTempPath = null;
        try
        {
            Manifest manifest;
            using (var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                using var zip = new ZipArchive(output, ZipArchiveMode.Create);
                using (var raw = zip.CreateEntry("source.rws", CompressionLevel.Optimal).Open())
                    source.CopyTo(raw);
                source.Position = 0;
                long sequence = 0, nodes = 0, elements = 0, attributes = 0, chunks = 0, eventBytes = 0;
                long modelRecords = 0, modelBytes = 0;
                long objectIndexRecords = 0, objectIndexBytes = 0;
                long scalarIndexRecords = 0, scalarIndexBytes = 0;
                long collectionIndexRecords = 0, collectionIndexBytes = 0;
                long fieldPathIndexRecords = 0, fieldPathIndexBytes = 0;
                var fieldPathStatistics = new Dictionary<(string Path, string? ClassName), FieldPathAccumulator>();
                var types = new Dictionary<string, long>(StringComparer.Ordinal);
                var elementFrames = new Stack<ElementFrame>();
                using var eventHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using var modelHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using var objectIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using var scalarIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using var collectionIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using var fieldPathIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                normalizedTempPath = outputPath + "." + Guid.NewGuid().ToString("N") + ".normalized.tmp";
                objectIndexTempPath = outputPath + "." + Guid.NewGuid().ToString("N") + ".objects.tmp";
                scalarIndexTempPath = outputPath + "." + Guid.NewGuid().ToString("N") + ".scalars.tmp";
                collectionIndexTempPath = outputPath + "." + Guid.NewGuid().ToString("N") + ".collections.tmp";
                fieldPathIndexTempPath = outputPath + "." + Guid.NewGuid().ToString("N") + ".fieldpaths.tmp";
                using (var eventStream = zip.CreateEntry("xml-events.jsonl", CompressionLevel.Optimal).Open())
                using (var modelTempStream = new FileStream(normalizedTempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var objectIndexTempStream = new FileStream(objectIndexTempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var scalarIndexTempStream = new FileStream(scalarIndexTempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var collectionIndexTempStream = new FileStream(collectionIndexTempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var reader = XmlReader.Create(source, new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                    IgnoreComments = false, IgnoreWhitespace = false,
                    IgnoreProcessingInstructions = false, CloseInput = false
                }))
                {
                    var buffer = new char[8192];
                    void Emit(object record)
                    {
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(record);
                        eventStream.Write(bytes);
                        eventStream.WriteByte(10);
                        eventHash.AppendData(bytes);
                        eventHash.AppendData(new byte[] { 10 });
                        eventBytes += bytes.LongLength + 1;
                        sequence++;
                    }
                    void EmitModel(object record)
                    {
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(record);
                        modelTempStream.Write(bytes);
                        modelTempStream.WriteByte(10);
                        modelHash.AppendData(bytes);
                        modelHash.AppendData(new byte[] { 10 });
                        modelBytes += bytes.LongLength + 1;
                        modelRecords++;
                    }
                    void EmitObjectIndex(object record)
                    {
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(record);
                        objectIndexTempStream.Write(bytes);
                        objectIndexTempStream.WriteByte(10);
                        objectIndexHash.AppendData(bytes);
                        objectIndexHash.AppendData(new byte[] { 10 });
                        objectIndexBytes += bytes.LongLength + 1;
                        objectIndexRecords++;
                    }
                    void EmitScalarIndex(object record)
                    {
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(record);
                        scalarIndexTempStream.Write(bytes);
                        scalarIndexTempStream.WriteByte(10);
                        scalarIndexHash.AppendData(bytes);
                        scalarIndexHash.AppendData(new byte[] { 10 });
                        scalarIndexBytes += bytes.LongLength + 1;
                        scalarIndexRecords++;
                    }
                    void EmitCollectionIndex(object record)
                    {
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(record);
                        collectionIndexTempStream.Write(bytes);
                        collectionIndexTempStream.WriteByte(10);
                        collectionIndexHash.AppendData(bytes);
                        collectionIndexHash.AppendData(new byte[] { 10 });
                        collectionIndexBytes += bytes.LongLength + 1;
                        collectionIndexRecords++;
                    }
                    FieldPathAccumulator? GetFieldPathAccumulator(string? fieldPath, string? className)
                    {
                        if (string.IsNullOrWhiteSpace(fieldPath)) return null;
                        var key = (fieldPath, className);
                        if (!fieldPathStatistics.TryGetValue(key, out var accumulator))
                        {
                            accumulator = new FieldPathAccumulator();
                            fieldPathStatistics.Add(key, accumulator);
                        }
                        return accumulator;
                    }
                    long Node(long? parent, string? fieldPath = null, long? nearestObjectNodeId = null,
                        string? nearestObjectClassCandidate = null, long? closesNodeId = null)
                    {
                        var id = ++nodes;
                        var type = reader.NodeType.ToString();
                        types[type] = types.GetValueOrDefault(type) + 1;
                        var candidateClass = reader.NodeType == XmlNodeType.Element ? reader.GetAttribute("Class") : null;
                        var xmlRole = type switch
                        {
                            "Element" when candidateClass is not null => "object-candidate",
                            "Element" => "element",
                            "Attribute" => "attribute",
                            "Text" => "text",
                            "CDATA" => "cdata",
                            "Whitespace" => "whitespace",
                            "SignificantWhitespace" => "significant-whitespace",
                            "EndElement" => "end-element",
                            "Comment" => "comment",
                            "ProcessingInstruction" => "processing-instruction",
                            _ => "other-xml-node"
                        };
                        Emit(new { kind = "node", id, parent, type, depth = reader.Depth,
                            name = reader.LocalName, prefix = reader.Prefix, ns = reader.NamespaceURI,
                            empty = reader.NodeType == XmlNodeType.Element && reader.IsEmptyElement });
                        var owningObjectNodeId = candidateClass is not null ? id : nearestObjectNodeId;
                        var owningObjectClass = candidateClass ?? nearestObjectClassCandidate;
                        var pathAccumulator = GetFieldPathAccumulator(fieldPath, owningObjectClass);
                        if (pathAccumulator is not null)
                            pathAccumulator.NodeTypeCounts[type] = pathAccumulator.NodeTypeCounts.GetValueOrDefault(type) + 1;
                        if (candidateClass is not null)
                            EmitObjectIndex(new { recordType = "object-candidate", objectNodeId = id,
                                parentObjectNodeId = nearestObjectNodeId, classNameCandidate = candidateClass,
                                fieldPath, namespaceUri = reader.NamespaceURI,
                                semanticStatus = "unverified-class-candidate" });
                        EmitModel(new { recordType = "xml-node", sourceNodeId = id,
                            parentNodeId = parent, closesNodeId, fieldPath,
                            nearestObjectNodeId = owningObjectNodeId,
                            nearestObjectClassCandidate = owningObjectClass,
                            nodeType = type, xmlRole, depth = reader.Depth, name = reader.LocalName,
                            fieldName = reader.NodeType is XmlNodeType.Element or XmlNodeType.Attribute ? reader.LocalName : null,
                            prefix = reader.Prefix, namespaceUri = reader.NamespaceURI,
                            isEmptyElement = reader.NodeType == XmlNodeType.Element && reader.IsEmptyElement,
                            candidateObjectClass = candidateClass, semanticStatus = "unverified-xml-structure" });
                        if (reader.HasValue)
                        {
                            var scalarEligible = reader.NodeType is XmlNodeType.Attribute or XmlNodeType.Text or XmlNodeType.CDATA;
                            var scalarValue = new StringBuilder();
                            var scalarTooLong = false;
                            void CaptureScalar(string value)
                            {
                                if (!scalarEligible || scalarTooLong) return;
                                if (scalarValue.Length + value.Length > 256)
                                {
                                    scalarTooLong = true;
                                    scalarValue.Clear();
                                    return;
                                }
                                scalarValue.Append(value);
                            }
                            var part = 0;
                            if (reader.CanReadValueChunk && reader.NodeType is XmlNodeType.Text or
                                XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace or XmlNodeType.Attribute)
                            {
                                int count;
                                while ((count = reader.ReadValueChunk(buffer, 0, buffer.Length)) > 0)
                                {
                                    var value = new string(buffer, 0, count);
                                    CaptureScalar(value);
                                    Emit(new { kind = "value", id, part, value });
                                    EmitModel(new { recordType = "xml-value", sourceNodeId = id,
                                        chunkIndex = part, fieldPath, nearestObjectNodeId = owningObjectNodeId,
                                        nearestObjectClassCandidate = owningObjectClass,
                                        rawValue = value, semanticStatus = "unverified-xml-value" });
                                    if (pathAccumulator is not null) pathAccumulator.ValueChunks++;
                                    part++;
                                    chunks++;
                                }
                            }
                            else
                            {
                                CaptureScalar(reader.Value);
                                Emit(new { kind = "value", id, part, value = reader.Value });
                                EmitModel(new { recordType = "xml-value", sourceNodeId = id,
                                    chunkIndex = part, fieldPath, nearestObjectNodeId = owningObjectNodeId,
                                    nearestObjectClassCandidate = owningObjectClass,
                                    rawValue = reader.Value, semanticStatus = "unverified-xml-value" });
                                if (pathAccumulator is not null) pathAccumulator.ValueChunks++;
                                chunks++;
                            }
                            if (scalarEligible && !scalarTooLong)
                            {
                                var completeValue = scalarValue.ToString();
                                var lexicalType = ClassifyLexicalValue(completeValue);
                                EmitScalarIndex(new { recordType = "scalar-candidate", sourceNodeId = id,
                                    fieldPath, nearestObjectNodeId = owningObjectNodeId,
                                    nearestObjectClassCandidate = owningObjectClass,
                                    rawValue = completeValue, lexicalTypeCandidate = lexicalType,
                                    semanticStatus = "unverified-lexical-candidate" });
                                if (pathAccumulator is not null)
                                {
                                    pathAccumulator.ScalarCandidates++;
                                    pathAccumulator.LexicalTypeCounts[lexicalType] =
                                        pathAccumulator.LexicalTypeCounts.GetValueOrDefault(lexicalType) + 1;
                                }
                            }
                        }
                        return id;
                    }

                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element)
                        {
                            var empty = reader.IsEmptyElement;
                            var parentFrame = elementFrames.Count == 0 ? null : elementFrames.Peek();
                            var path = (parentFrame?.FieldPath ?? string.Empty) + "/" + reader.LocalName;
                            var candidateClass = reader.GetAttribute("Class");
                            if (parentFrame is not null)
                            {
                                parentFrame.ChildElementCounts[reader.LocalName] =
                                    parentFrame.ChildElementCounts.GetValueOrDefault(reader.LocalName) + 1;
                                if (parentFrame.Name.Equals("li", StringComparison.OrdinalIgnoreCase))
                                {
                                    if (reader.LocalName.Equals("key", StringComparison.OrdinalIgnoreCase))
                                        parentFrame.HasKeyChild = true;
                                    if (reader.LocalName.Equals("value", StringComparison.OrdinalIgnoreCase))
                                        parentFrame.HasValueChild = true;
                                    if (candidateClass is not null)
                                        parentFrame.HasClassTypedChild = true;
                                }
                                if (reader.LocalName.Equals("li", StringComparison.OrdinalIgnoreCase) &&
                                    candidateClass is not null)
                                    parentFrame.HasClassTypedLi = true;
                            }
                            var id = Node(parentFrame?.NodeId, path,
                                parentFrame?.NearestObjectNodeId, parentFrame?.NearestObjectClassCandidate);
                            elements++;
                            var owningObjectNodeId = candidateClass is not null ? id : parentFrame?.NearestObjectNodeId;
                            var owningObjectClass = candidateClass ?? parentFrame?.NearestObjectClassCandidate;
                            if (reader.MoveToFirstAttribute())
                            {
                                do
                                {
                                    Node(id, path + "/@" + reader.LocalName,
                                        owningObjectNodeId, owningObjectClass);
                                    attributes++;
                                } while (reader.MoveToNextAttribute());
                                reader.MoveToElement();
                            }
                            if (!empty)
                                elementFrames.Push(new ElementFrame(id, path, reader.LocalName,
                                    owningObjectNodeId, owningObjectClass));
                        }
                        else if (reader.NodeType == XmlNodeType.EndElement)
                        {
                            if (elementFrames.Count == 0)
                                throw new InvalidDataException("Unexpected XML end element.");
                            var closingFrame = elementFrames.Pop();
                            var enclosingFrame = elementFrames.Count == 0 ? null : elementFrames.Peek();
                            Node(enclosingFrame?.NodeId, closingFrame.FieldPath,
                                closingFrame.NearestObjectNodeId, closingFrame.NearestObjectClassCandidate,
                                closingFrame.NodeId);
                            if (closingFrame.Name.Equals("li", StringComparison.OrdinalIgnoreCase) &&
                                enclosingFrame is not null)
                            {
                                if (closingFrame.HasKeyChild && closingFrame.HasValueChild)
                                    enclosingFrame.HasKeyValueLi = true;
                                if (closingFrame.HasClassTypedChild)
                                    enclosingFrame.HasClassTypedLi = true;
                            }
                            var liCount = closingFrame.ChildElementCounts.GetValueOrDefault("li");
                            var childCount = closingFrame.ChildElementCounts.Values.Sum();
                            string? collectionShape = null;
                            if (closingFrame.ChildElementCounts.GetValueOrDefault("keys") > 0 &&
                                closingFrame.ChildElementCounts.GetValueOrDefault("values") > 0)
                                collectionShape = "parallel-key-value-container-candidate";
                            else if (liCount > 0 && closingFrame.HasKeyValueLi)
                                collectionShape = "key-value-entry-list-candidate";
                            else if (liCount > 0 && closingFrame.HasClassTypedLi)
                                collectionShape = "deep-object-list-candidate";
                            else if (liCount > 0 && liCount == childCount)
                                collectionShape = "repeated-li-container-candidate";
                            else if (liCount > 0)
                                collectionShape = "mixed-li-container-candidate";
                            if (collectionShape is not null)
                            {
                                var collectionAccumulator = GetFieldPathAccumulator(
                                    closingFrame.FieldPath, closingFrame.NearestObjectClassCandidate);
                                if (collectionAccumulator is not null)
                                {
                                    collectionAccumulator.CollectionCandidates++;
                                    collectionAccumulator.CollectionShapeCounts[collectionShape] =
                                        collectionAccumulator.CollectionShapeCounts.GetValueOrDefault(collectionShape) + 1;
                                }
                                EmitCollectionIndex(new { recordType = "collection-shape-candidate",
                                    containerNodeId = closingFrame.NodeId, fieldPath = closingFrame.FieldPath,
                                    elementName = closingFrame.Name, shapeCandidate = collectionShape,
                                    childElementCount = childCount, liItemCount = liCount,
                                    childElementCounts = closingFrame.ChildElementCounts,
                                    nearestObjectNodeId = closingFrame.NearestObjectNodeId,
                                    nearestObjectClassCandidate = closingFrame.NearestObjectClassCandidate,
                                    hasKeyValueEntry = closingFrame.HasKeyValueLi,
                                    hasClassTypedListItem = closingFrame.HasClassTypedLi,
                                    semanticStatus = "unverified-xml-collection-shape" });
                            }
                        }
                        else
                        {
                            var parentFrame = elementFrames.Count == 0 ? null : elementFrames.Peek();
                            var suffix = reader.NodeType switch
                            {
                                XmlNodeType.Text => "#text",
                                XmlNodeType.CDATA => "#cdata",
                                XmlNodeType.Whitespace => "#whitespace",
                                XmlNodeType.SignificantWhitespace => "#significant-whitespace",
                                XmlNodeType.Comment => "#comment",
                                XmlNodeType.ProcessingInstruction => "#pi:" + reader.Name,
                                XmlNodeType.XmlDeclaration => "#xml-declaration",
                                XmlNodeType.DocumentType => "#doctype",
                                _ => "#"+reader.NodeType.ToString().ToLowerInvariant()
                            };
                            var path = (parentFrame?.FieldPath ?? string.Empty) + "/" + suffix;
                            Node(parentFrame?.NodeId, path,
                                parentFrame?.NearestObjectNodeId, parentFrame?.NearestObjectClassCandidate);
                        }
                    }
                    if (elementFrames.Count != 0) throw new InvalidDataException("Unclosed XML elements.");
                }
                using (var normalizedEntry = zip.CreateEntry("normalized-records.jsonl", CompressionLevel.Optimal).Open())
                using (var normalizedInput = File.OpenRead(normalizedTempPath))
                    normalizedInput.CopyTo(normalizedEntry);
                File.Delete(normalizedTempPath);
                normalizedTempPath = null;
                using (var objectIndexEntry = zip.CreateEntry("object-candidates.jsonl", CompressionLevel.Optimal).Open())
                using (var objectIndexInput = File.OpenRead(objectIndexTempPath))
                    objectIndexInput.CopyTo(objectIndexEntry);
                File.Delete(objectIndexTempPath);
                objectIndexTempPath = null;
                using (var scalarIndexEntry = zip.CreateEntry("scalar-candidates.jsonl", CompressionLevel.Optimal).Open())
                using (var scalarIndexInput = File.OpenRead(scalarIndexTempPath))
                    scalarIndexInput.CopyTo(scalarIndexEntry);
                File.Delete(scalarIndexTempPath);
                scalarIndexTempPath = null;
                using (var collectionIndexEntry = zip.CreateEntry("collection-candidates.jsonl", CompressionLevel.Optimal).Open())
                using (var collectionIndexInput = File.OpenRead(collectionIndexTempPath))
                    collectionIndexInput.CopyTo(collectionIndexEntry);
                File.Delete(collectionIndexTempPath);
                collectionIndexTempPath = null;
                using (var fieldPathWriter = new StreamWriter(fieldPathIndexTempPath, false, new UTF8Encoding(false)))
                {
                    foreach (var item in fieldPathStatistics.OrderBy(x => x.Key.Path, StringComparer.Ordinal)
                                 .ThenBy(x => x.Key.ClassName, StringComparer.Ordinal))
                    {
                        var record = new
                        {
                            recordType = "field-path-statistics",
                            fieldPath = item.Key.Path,
                            nearestObjectClassCandidate = item.Key.ClassName,
                            nodeTypeCounts = item.Value.NodeTypeCounts,
                            valueChunks = item.Value.ValueChunks,
                            scalarCandidates = item.Value.ScalarCandidates,
                            lexicalTypeCounts = item.Value.LexicalTypeCounts,
                            collectionCandidates = item.Value.CollectionCandidates,
                            collectionShapeCounts = item.Value.CollectionShapeCounts,
                            semanticStatus = "unverified-aggregate-xml-evidence"
                        };
                        var bytes = JsonSerializer.SerializeToUtf8Bytes(record);
                        fieldPathWriter.BaseStream.Write(bytes);
                        fieldPathWriter.BaseStream.WriteByte(10);
                    }
                }
                using (var fieldPathInput = File.OpenRead(fieldPathIndexTempPath))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = fieldPathInput.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        fieldPathIndexHash.AppendData(buffer, 0, read);
                        fieldPathIndexBytes += read;
                        for (var i = 0; i < read; i++) if (buffer[i] == 10) fieldPathIndexRecords++;
                    }
                }
                using (var fieldPathEntry = zip.CreateEntry("field-path-statistics.jsonl", CompressionLevel.Optimal).Open())
                using (var fieldPathInput = File.OpenRead(fieldPathIndexTempPath))
                    fieldPathInput.CopyTo(fieldPathEntry);
                File.Delete(fieldPathIndexTempPath);
                fieldPathIndexTempPath = null;

                manifest = new Manifest("1.5", sourceHash, sourceBytes,
                    Convert.ToHexString(eventHash.GetHashAndReset()), eventBytes, sequence, elements,
                    attributes, chunks, types, Convert.ToHexString(modelHash.GetHashAndReset()),
                    modelBytes, modelRecords, Convert.ToHexString(objectIndexHash.GetHashAndReset()),
                    objectIndexBytes, objectIndexRecords, Convert.ToHexString(scalarIndexHash.GetHashAndReset()),
                    scalarIndexBytes, scalarIndexRecords, Convert.ToHexString(collectionIndexHash.GetHashAndReset()),
                    collectionIndexBytes, collectionIndexRecords,
                    Convert.ToHexString(fieldPathIndexHash.GetHashAndReset()), fieldPathIndexBytes,
                    fieldPathIndexRecords, false);
                using var manifestStream = zip.CreateEntry("manifest.json", CompressionLevel.Optimal).Open();
                JsonSerializer.Serialize(manifestStream, manifest, new JsonSerializerOptions { WriteIndented = true });
            }
            source.Position = 0;
            if (source.Length != sourceBytes || Convert.ToHexString(SHA256.HashData(source)) != sourceHash)
                throw new InvalidDataException("Source changed during inventory.");
            using (var zip = ZipFile.OpenRead(outputPath))
            {
                var raw = zip.GetEntry("source.rws") ?? throw new InvalidDataException("Missing source entry.");
                using (var stream = raw.Open())
                    if (raw.Length != manifest.SourceBytes ||
                        Convert.ToHexString(SHA256.HashData(stream)) != manifest.SourceSha256)
                        throw new InvalidDataException("Source entry failed byte integrity verification.");
                var events = zip.GetEntry("xml-events.jsonl") ?? throw new InvalidDataException("Missing XML events.");
                using var eventStream = events.Open();
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                var bytes = new byte[81920];
                long length = 0, lines = 0;
                int read;
                while ((read = eventStream.Read(bytes, 0, bytes.Length)) > 0)
                {
                    hash.AppendData(bytes, 0, read);
                    length += read;
                    for (var i = 0; i < read; i++) if (bytes[i] == 10) lines++;
                }
                if (length != manifest.EventsBytes || lines != manifest.Events ||
                    Convert.ToHexString(hash.GetHashAndReset()) != manifest.EventsSha256)
                    throw new InvalidDataException("XML event inventory integrity verification failed.");

                var model = zip.GetEntry("normalized-records.jsonl") ??
                    throw new InvalidDataException("Missing normalized XML model.");
                using var modelStream = model.Open();
                using var modelHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long modelLength = 0, modelLines = 0;
                while ((read = modelStream.Read(bytes, 0, bytes.Length)) > 0)
                {
                    modelHash.AppendData(bytes, 0, read);
                    modelLength += read;
                    for (var i = 0; i < read; i++) if (bytes[i] == 10) modelLines++;
                }
                if (modelLength != manifest.NormalizedModelBytes ||
                    modelLines != manifest.NormalizedModelRecords ||
                    Convert.ToHexString(modelHash.GetHashAndReset()) != manifest.NormalizedModelSha256 ||
                    modelLines != manifest.Events)
                    throw new InvalidDataException("Normalized XML model integrity/count verification failed.");

                var objectIndex = zip.GetEntry("object-candidates.jsonl") ??
                    throw new InvalidDataException("Missing object candidate index.");
                using var objectIndexStream = objectIndex.Open();
                using var objectIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long objectIndexLength = 0, objectIndexLines = 0;
                while ((read = objectIndexStream.Read(bytes, 0, bytes.Length)) > 0)
                {
                    objectIndexHash.AppendData(bytes, 0, read);
                    objectIndexLength += read;
                    for (var i = 0; i < read; i++) if (bytes[i] == 10) objectIndexLines++;
                }
                if (objectIndexLength != manifest.ObjectIndexBytes ||
                    objectIndexLines != manifest.ObjectIndexRecords ||
                    Convert.ToHexString(objectIndexHash.GetHashAndReset()) != manifest.ObjectIndexSha256)
                    throw new InvalidDataException("Object candidate index integrity/count verification failed.");

                var scalarIndex = zip.GetEntry("scalar-candidates.jsonl") ??
                    throw new InvalidDataException("Missing scalar candidate index.");
                using var scalarIndexStream = scalarIndex.Open();
                using var scalarIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long scalarIndexLength = 0, scalarIndexLines = 0;
                while ((read = scalarIndexStream.Read(bytes, 0, bytes.Length)) > 0)
                {
                    scalarIndexHash.AppendData(bytes, 0, read);
                    scalarIndexLength += read;
                    for (var i = 0; i < read; i++) if (bytes[i] == 10) scalarIndexLines++;
                }
                if (scalarIndexLength != manifest.ScalarIndexBytes ||
                    scalarIndexLines != manifest.ScalarIndexRecords ||
                    Convert.ToHexString(scalarIndexHash.GetHashAndReset()) != manifest.ScalarIndexSha256)
                    throw new InvalidDataException("Scalar candidate index integrity/count verification failed.");

                var collectionIndex = zip.GetEntry("collection-candidates.jsonl") ??
                    throw new InvalidDataException("Missing collection shape candidate index.");
                using var collectionIndexStream = collectionIndex.Open();
                using var collectionIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long collectionIndexLength = 0, collectionIndexLines = 0;
                while ((read = collectionIndexStream.Read(bytes, 0, bytes.Length)) > 0)
                {
                    collectionIndexHash.AppendData(bytes, 0, read);
                    collectionIndexLength += read;
                    for (var i = 0; i < read; i++) if (bytes[i] == 10) collectionIndexLines++;
                }
                if (collectionIndexLength != manifest.CollectionIndexBytes ||
                    collectionIndexLines != manifest.CollectionIndexRecords ||
                    Convert.ToHexString(collectionIndexHash.GetHashAndReset()) != manifest.CollectionIndexSha256)
                    throw new InvalidDataException("Collection shape candidate index integrity/count verification failed.");

                var fieldPathIndex = zip.GetEntry("field-path-statistics.jsonl") ??
                    throw new InvalidDataException("Missing field path statistics index.");
                using var fieldPathIndexStream = fieldPathIndex.Open();
                using var fieldPathIndexHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long fieldPathIndexLength = 0, fieldPathIndexLines = 0;
                while ((read = fieldPathIndexStream.Read(bytes, 0, bytes.Length)) > 0)
                {
                    fieldPathIndexHash.AppendData(bytes, 0, read);
                    fieldPathIndexLength += read;
                    for (var i = 0; i < read; i++) if (bytes[i] == 10) fieldPathIndexLines++;
                }
                if (fieldPathIndexLength != manifest.FieldPathIndexBytes ||
                    fieldPathIndexLines != manifest.FieldPathIndexRecords ||
                    Convert.ToHexString(fieldPathIndexHash.GetHashAndReset()) != manifest.FieldPathIndexSha256)
                    throw new InvalidDataException("Field path statistics integrity/count verification failed.");
            }
            return manifest;
        }
        catch
        {
            if (normalizedTempPath is not null && File.Exists(normalizedTempPath))
                File.Delete(normalizedTempPath);
            if (objectIndexTempPath is not null && File.Exists(objectIndexTempPath))
                File.Delete(objectIndexTempPath);
            if (scalarIndexTempPath is not null && File.Exists(scalarIndexTempPath))
                File.Delete(scalarIndexTempPath);
            if (collectionIndexTempPath is not null && File.Exists(collectionIndexTempPath))
                File.Delete(collectionIndexTempPath);
            if (fieldPathIndexTempPath is not null && File.Exists(fieldPathIndexTempPath))
                File.Delete(fieldPathIndexTempPath);
            if (created) File.Delete(outputPath);
            throw;
        }
    }

    private sealed class FieldPathAccumulator
    {
        public Dictionary<string, long> NodeTypeCounts { get; } = new(StringComparer.Ordinal);
        public long ValueChunks { get; set; }
        public long ScalarCandidates { get; set; }
        public Dictionary<string, long> LexicalTypeCounts { get; } = new(StringComparer.Ordinal);
        public long CollectionCandidates { get; set; }
        public Dictionary<string, long> CollectionShapeCounts { get; } = new(StringComparer.Ordinal);
    }

    private sealed class ElementFrame(long nodeId, string fieldPath, string name,
        long? nearestObjectNodeId, string? nearestObjectClassCandidate)
    {
        public long NodeId { get; } = nodeId;
        public string FieldPath { get; } = fieldPath;
        public string Name { get; } = name;
        public long? NearestObjectNodeId { get; } = nearestObjectNodeId;
        public string? NearestObjectClassCandidate { get; } = nearestObjectClassCandidate;
        public Dictionary<string, int> ChildElementCounts { get; } = new(StringComparer.Ordinal);
        public bool HasKeyChild { get; set; }
        public bool HasValueChild { get; set; }
        public bool HasClassTypedChild { get; set; }
        public bool HasKeyValueLi { get; set; }
        public bool HasClassTypedLi { get; set; }
    }

    private static string ClassifyLexicalValue(string value)
    {
        if (value.Length == 0) return "empty-string-candidate";
        if (string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
            return "null-token-candidate";
        if (bool.TryParse(value, out _)) return "boolean-candidate";
        if (long.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign,
            System.Globalization.CultureInfo.InvariantCulture, out _))
            return "integer-candidate";
        const System.Globalization.NumberStyles numberStyles =
            System.Globalization.NumberStyles.AllowLeadingSign |
            System.Globalization.NumberStyles.AllowDecimalPoint |
            System.Globalization.NumberStyles.AllowExponent;
        if (decimal.TryParse(value, numberStyles, System.Globalization.CultureInfo.InvariantCulture, out _))
            return "decimal-candidate";
        if (double.TryParse(value, numberStyles, System.Globalization.CultureInfo.InvariantCulture, out var number) &&
            double.IsFinite(number))
            return "floating-point-candidate";
        return "string-candidate";
    }

    public static void SelfTest(string directory)
    {
        var source = Path.Combine(directory, "full-xml-test.rws");
        var output = Path.Combine(directory, "full-xml-test.zip");
        var value = new string('x', 20000) + "汉字😀";
        File.WriteAllText(source, "<?xml version='1.0'?><savegame xmlns:m='urn:mod' flag='x' boolFlag='true' intFlag='42'><m:unknown Class='Example.Mod'>" +
            value + "<health>42.5</health><enabled>true</enabled><label>example</label><inheritedField>9</inheritedField>" +
            "<nested Class='Nested.Mod'>child</nested><list><li>one</li><li>two</li></list>" +
            "<dict><li><key>k</key><value>v</value></li></dict>" +
            "<parallel><keys><li>k</li></keys><values><li>v</li></values></parallel>" +
            "<deep><li><item Class='NestedItem.Mod'>x</item></li></deep>" +
            "<![CDATA[<data>]]><!--comment--><?test data?><empty/></m:unknown></savegame>", new UTF8Encoding(false));
        var before = File.ReadAllBytes(source);
        var result = Create(source, output);
        if (result.Elements != 23 || result.Attributes != 7 || result.ValueChunks < 16 ||
            result.NormalizedModelRecords != result.Events || result.NormalizedModelBytes <= 0 ||
            result.NormalizedModelSha256.Length != 64 || result.ObjectIndexRecords != 3 ||
            result.ObjectIndexBytes <= 0 || result.ObjectIndexSha256.Length != 64 ||
            result.ScalarIndexRecords < 7 || result.ScalarIndexBytes <= 0 ||
            result.ScalarIndexSha256.Length != 64 || result.CollectionIndexRecords < 6 ||
            result.CollectionIndexBytes <= 0 || result.CollectionIndexSha256.Length != 64 ||
            result.FieldPathIndexRecords <= 0 || result.FieldPathIndexBytes <= 0 ||
            result.FieldPathIndexSha256.Length != 64 ||
            result.NodeTypes.GetValueOrDefault("Comment") != 1 ||
            result.NodeTypes.GetValueOrDefault("ProcessingInstruction") != 1 ||
            result.RuntimeSemanticsVerified || !before.SequenceEqual(File.ReadAllBytes(source)))
            throw new InvalidOperationException("Full XML inventory coverage failed.");
        using (var zip = ZipFile.OpenRead(output))
        using (var events = zip.GetEntry("xml-events.jsonl")!.Open())
        using (var reader = new StreamReader(events))
        {
            var text = new StringBuilder();
            long? textId = null;
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.GetProperty("kind").GetString() == "node" &&
                    root.GetProperty("type").GetString() == "Text" && textId is null)
                    textId = root.GetProperty("id").GetInt64();
                if (root.GetProperty("kind").GetString() == "value" &&
                    root.GetProperty("id").GetInt64() == textId)
                    text.Append(root.GetProperty("value").GetString());
            }
            if (text.ToString() != value) throw new InvalidOperationException("Full XML text chunk reconstruction failed.");
        }
        using (var zip = ZipFile.OpenRead(output))
        using (var model = zip.GetEntry("normalized-records.jsonl")!.Open())
        using (var reader = new StreamReader(model))
        {
            var foundUnknownClass = false;
            var seenNodeIds = new HashSet<long>();
            long modelNodes = 0, modelValues = 0;
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                var type = root.GetProperty("recordType").GetString();
                if (type == "xml-node")
                {
                    modelNodes++;
                    var nodeId = root.GetProperty("sourceNodeId").GetInt64();
                    if (!seenNodeIds.Add(nodeId))
                        throw new InvalidOperationException("Duplicate source node ID in normalized model.");
                    if (root.TryGetProperty("parentNodeId", out var parent) &&
                        parent.ValueKind != JsonValueKind.Null && !seenNodeIds.Contains(parent.GetInt64()))
                        throw new InvalidOperationException("Normalized model parent does not precede its child.");
                    if (root.TryGetProperty("closesNodeId", out var closes) &&
                        closes.ValueKind != JsonValueKind.Null && !seenNodeIds.Contains(closes.GetInt64()))
                        throw new InvalidOperationException("Normalized end-element record has no matching open element.");
                    if (root.TryGetProperty("candidateObjectClass", out var cls) &&
                        cls.GetString() == "Example.Mod" &&
                        root.GetProperty("xmlRole").GetString() == "object-candidate")
                    {
                        foundUnknownClass = true;
                        if (root.GetProperty("fieldPath").GetString() != "/savegame/unknown" ||
                            root.GetProperty("nearestObjectNodeId").GetInt64() != nodeId)
                            throw new InvalidOperationException("Object root path/ownership indexing failed.");
                    }
                    if (root.GetProperty("nodeType").GetString() == "Attribute" &&
                        root.GetProperty("name").GetString() == "Class")
                    {
                        var ownerClass = root.GetProperty("nearestObjectClassCandidate").GetString();
                        var expectedPath = ownerClass switch
                        {
                            "Example.Mod" => "/savegame/unknown/@Class",
                            "Nested.Mod" => "/savegame/unknown/nested/@Class",
                            "NestedItem.Mod" => "/savegame/unknown/deep/li/item/@Class",
                            _ => null
                        };
                        if (expectedPath is null || root.GetProperty("fieldPath").GetString() != expectedPath)
                            throw new InvalidOperationException("Class attribute field path indexing failed.");
                    }
                    if (root.GetProperty("nodeType").GetString() == "EndElement" &&
                        root.GetProperty("name").GetString() == "unknown" &&
                        root.GetProperty("fieldPath").GetString() != "/savegame/unknown")
                        throw new InvalidOperationException("End-element field path indexing failed.");
                    if (root.GetProperty("nodeType").GetString() == "Attribute" &&
                        root.GetProperty("xmlRole").GetString() != "attribute")
                        throw new InvalidOperationException("Attribute role classification failed.");
                }
                else if (type == "xml-value")
                {
                    modelValues++;
                    if (!seenNodeIds.Contains(root.GetProperty("sourceNodeId").GetInt64()))
                        throw new InvalidOperationException("Normalized value has no preceding source node.");
                    if (!root.TryGetProperty("fieldPath", out var valuePath) ||
                        string.IsNullOrWhiteSpace(valuePath.GetString()))
                        throw new InvalidOperationException("Normalized value has no field path.");
                    if (valuePath.GetString() == "/savegame/unknown/#text" &&
                        (root.GetProperty("nearestObjectClassCandidate").GetString() != "Example.Mod" ||
                         root.GetProperty("nearestObjectNodeId").GetInt64() <= 0))
                        throw new InvalidOperationException("Nested scalar did not retain its owning object identity.");
                }
                else throw new InvalidOperationException("Unexpected normalized record type.");
            }
            if (!foundUnknownClass || modelNodes != result.NodeTypes.Values.Sum() ||
                modelValues != result.ValueChunks || modelNodes + modelValues != result.NormalizedModelRecords)
                throw new InvalidOperationException("Normalized model did not retain all source node/value records.");
        }
        using (var zip = ZipFile.OpenRead(output))
        using (var objectIndex = zip.GetEntry("object-candidates.jsonl")!.Open())
        using (var reader = new StreamReader(objectIndex))
        {
            var candidates = new List<JsonElement>();
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                using var doc = JsonDocument.Parse(line);
                candidates.Add(doc.RootElement.Clone());
            }
            if (candidates.Count != 3 ||
                candidates[0].GetProperty("classNameCandidate").GetString() != "Example.Mod" ||
                candidates[0].GetProperty("parentObjectNodeId").ValueKind != JsonValueKind.Null ||
                candidates[1].GetProperty("classNameCandidate").GetString() != "Nested.Mod" ||
                candidates[1].GetProperty("parentObjectNodeId").GetInt64() != candidates[0].GetProperty("objectNodeId").GetInt64() ||
                candidates[1].GetProperty("fieldPath").GetString() != "/savegame/unknown/nested" ||
                candidates[2].GetProperty("classNameCandidate").GetString() != "NestedItem.Mod" ||
                candidates[2].GetProperty("parentObjectNodeId").GetInt64() != candidates[0].GetProperty("objectNodeId").GetInt64())
                throw new InvalidOperationException("Object candidate index hierarchy/identity failed.");
        }
        using (var zip = ZipFile.OpenRead(output))
        using (var scalarIndex = zip.GetEntry("scalar-candidates.jsonl")!.Open())
        using (var reader = new StreamReader(scalarIndex))
        {
            var foundBoolean = false;
            var foundInteger = false;
            var foundNestedText = false;
            var foundOversizeText = false;
            long scalarRecords = 0;
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                scalarRecords++;
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                var path = root.GetProperty("fieldPath").GetString();
                var raw = root.GetProperty("rawValue").GetString();
                var lexical = root.GetProperty("lexicalTypeCandidate").GetString();
                if (path == "/savegame/@boolFlag" && raw == "true" && lexical == "boolean-candidate")
                    foundBoolean = true;
                if (path == "/savegame/@intFlag" && raw == "42" && lexical == "integer-candidate")
                    foundInteger = true;
                if (path == "/savegame/unknown/nested/#text" && raw == "child" &&
                    root.GetProperty("nearestObjectClassCandidate").GetString() == "Nested.Mod")
                    foundNestedText = true;
                if (raw is not null && raw.Length > 256) foundOversizeText = true;
            }
            if (scalarRecords != result.ScalarIndexRecords || !foundBoolean || !foundInteger ||
                !foundNestedText || foundOversizeText)
                throw new InvalidOperationException("Bounded lexical scalar candidate index failed.");
        }
        using (var zip = ZipFile.OpenRead(output))
        using (var collectionIndex = zip.GetEntry("collection-candidates.jsonl")!.Open())
        using (var reader = new StreamReader(collectionIndex))
        {
            var shapes = new Dictionary<string, string>(StringComparer.Ordinal);
            long records = 0;
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                records++;
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                shapes[root.GetProperty("fieldPath").GetString()!] =
                    root.GetProperty("shapeCandidate").GetString()!;
            }
            if (records != result.CollectionIndexRecords ||
                shapes.GetValueOrDefault("/savegame/unknown/list") != "repeated-li-container-candidate" ||
                shapes.GetValueOrDefault("/savegame/unknown/dict") != "key-value-entry-list-candidate" ||
                shapes.GetValueOrDefault("/savegame/unknown/parallel") != "parallel-key-value-container-candidate" ||
                shapes.GetValueOrDefault("/savegame/unknown/deep") != "deep-object-list-candidate")
                throw new InvalidOperationException("Conservative collection shape inference failed.");
        }
        var fieldStatsOutput = Path.Combine(directory, "full-xml-field-stats.jsonl");
        var fieldStats = FullXmlFieldStatistics.Run(output, fieldStatsOutput, "Example.Mod", "/savegame/unknown/list");
        if (fieldStats.MatchedFieldPathRecords <= 1 ||
            fieldStats.MatchedFieldPathRecords >= fieldStats.ScannedFieldPathRecords ||
            fieldStats.ScannedFieldPathRecords != result.FieldPathIndexRecords)
            throw new InvalidOperationException("Field path statistics class/path filtering failed.");
        using (var statsReader = new StreamReader(fieldStatsOutput))
        {
            string? line;
            var foundListStats = false;
            while ((line = statsReader.ReadLine()) is not null)
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.TryGetProperty("recordType", out var type) &&
                    type.GetString() == "field-path-statistics" &&
                    root.GetProperty("fieldPath").GetString() == "/savegame/unknown/list")
                {
                    foundListStats = root.GetProperty("collectionCandidates").GetInt64() == 1 &&
                        root.GetProperty("collectionShapeCounts").GetProperty("repeated-li-container-candidate").GetInt64() == 1 &&
                        root.GetProperty("nearestObjectClassCandidate").GetString() == "Example.Mod";
                }
            }
            if (!foundListStats)
                throw new InvalidOperationException("Field path aggregate statistics content failed.");
        }
        var catalogPath = Path.Combine(directory, "synthetic-assembly-catalog.json");
        File.WriteAllText(catalogPath, JsonSerializer.Serialize(new
        {
            AssemblyName = "SyntheticRimWorld",
            AssemblyVersion = "1.7.4985.0",
            Sha256 = new string('A', 64),
            Types = new object[]
            {
                new
                {
                    FullName = "Example.Mod",
                    BaseType = "Base.Mod",
                    Fields = new[]
                    {
                        new { Name = "health", FieldType = "System.Single", Attributes = "Public" },
                        new { Name = "enabled", FieldType = "System.Boolean", Attributes = "Public" }
                    },
                    Properties = new[]
                    {
                        new { Name = "label", PropertyType = "System.String", Attributes = "None",
                            Getter = "get_label", Setter = "set_label" }
                    }
                },
                new { FullName = "Base.Mod", BaseType = "System.Object",
                    Fields = new[] { new { Name = "inheritedField", FieldType = "System.Int32", Attributes = "Public" } },
                    Properties = Array.Empty<object>() },
                new { FullName = "Nested.Mod", BaseType = "System.Object",
                    Fields = Array.Empty<object>(), Properties = Array.Empty<object>() }
            }
        }), new UTF8Encoding(false));
        var correlationOutput = Path.Combine(directory, "full-xml-field-correlation.jsonl");
        var correlation = FullXmlFieldCorrelation.Run(output, catalogPath, correlationOutput);
        if (correlation.MatchedFieldNames != 3 || correlation.MatchedPropertyNames != 1 ||
            correlation.ExactClassMatches < 4 || correlation.UnmatchedMemberNames == 0)
            throw new InvalidOperationException("XML-to-CLR metadata field correlation failed.");
        using (var correlationReader = new StreamReader(correlationOutput))
        {
            string? line;
            var foundInherited = false;
            while ((line = correlationReader.ReadLine()) is not null)
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.TryGetProperty("fieldName", out var name) && name.GetString() == "inheritedField")
                {
                    var members = root.GetProperty("memberCandidates");
                    foundInherited = members.GetArrayLength() == 1 &&
                        members[0].GetProperty("declaringType").GetString() == "Base.Mod" &&
                        members[0].GetProperty("inheritanceDepth").GetInt32() == 1;
                }
            }
            if (!foundInherited)
                throw new InvalidOperationException("Inherited CLR field correlation did not retain declaring type/depth.");
        }

        var classQueryOutput = Path.Combine(directory, "full-xml-query-class.jsonl");
        var classQuery = FullXmlQuery.Run(output, classQueryOutput, "Example.Mod", null);
        if (classQuery.MatchedObjectCount != 1 || classQuery.IncludedObjectCount != 3 ||
            classQuery.MatchedRecordCount == 0)
            throw new InvalidOperationException("Class-filtered query did not include the nested object subtree.");
        var pathQueryOutput = Path.Combine(directory, "full-xml-query-path.jsonl");
        var pathQuery = FullXmlQuery.Run(output, pathQueryOutput, null, "/savegame/unknown/nested");
        if (pathQuery.MatchedObjectCount != 2 || pathQuery.IncludedObjectCount != 2 ||
            pathQuery.MatchedRecordCount == 0)
            throw new InvalidOperationException("Structural path query did not isolate the nested object.");
        var fieldQueryOutput = Path.Combine(directory, "full-xml-query-field.jsonl");
        var fieldQuery = FullXmlQuery.Run(output, fieldQueryOutput, null, "/savegame/unknown/nested/#text");
        if (fieldQuery.MatchedObjectCount != 2 || fieldQuery.IncludedObjectCount != 2 ||
            fieldQuery.MatchedRecordCount != 3 || fieldQuery.MatchedNormalizedRecordCount != 2 ||
            fieldQuery.MatchedScalarCandidateCount != 1 || fieldQuery.MatchedCollectionCandidateCount != 0)
            throw new InvalidOperationException("Exact scalar field-path query did not isolate the field value and its node.");
        var collectionQueryOutput = Path.Combine(directory, "full-xml-query-collection.jsonl");
        var collectionQuery = FullXmlQuery.Run(output, collectionQueryOutput, "Example.Mod", "/savegame/unknown/list");
        if (collectionQuery.MatchedCollectionCandidateCount != 1 ||
            collectionQuery.MatchedNormalizedRecordCount == 0)
            throw new InvalidOperationException("Query did not return collection shape candidate evidence.");
        var boundaryQueryOutput = Path.Combine(directory, "full-xml-query-boundary.jsonl");
        var boundaryQuery = FullXmlQuery.Run(output, boundaryQueryOutput, null, "/savegame/unknownish");
        if (boundaryQuery.IncludedObjectCount != 0 || boundaryQuery.MatchedRecordCount != 0)
            throw new InvalidOperationException("Structural path prefix matching crossed an element boundary.");

        var originalOutputHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output)));
        bool rejected = false;
        try { Create(source, output); } catch (IOException) { rejected = true; }
        if (!rejected || originalOutputHash != Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output))))
            throw new InvalidOperationException("Existing inventory output was overwritten.");
        Console.WriteLine("- Full XML event coverage, long text, source bytes and output immutability: PASS");
        Console.WriteLine("- Full XML class/path query, scalar and collection evidence, nested-object inclusion and path-boundary filtering: PASS");
        Console.WriteLine("- Authenticated field-path aggregate statistics, class/path filters and collection evidence: PASS");
        Console.WriteLine("- XML-to-CLR exact/simple-name candidate field/property correlation: PASS");
    }
}
