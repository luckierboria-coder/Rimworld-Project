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
        long ValueChunks, Dictionary<string, long> NodeTypes, bool RuntimeSemanticsVerified);

    public static Manifest Create(string sourcePath, string outputPath)
    {
        using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var sourceBytes = source.Length;
        var sourceHash = Convert.ToHexString(SHA256.HashData(source));
        source.Position = 0;
        bool created = false;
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
                var types = new Dictionary<string, long>(StringComparer.Ordinal);
                var parents = new Stack<long>();
                using var eventHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using (var eventStream = zip.CreateEntry("xml-events.jsonl", CompressionLevel.Optimal).Open())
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
                    long Node(long? parent)
                    {
                        var id = ++nodes;
                        var type = reader.NodeType.ToString();
                        types[type] = types.GetValueOrDefault(type) + 1;
                        Emit(new { kind = "node", id, parent, type, depth = reader.Depth,
                            name = reader.LocalName, prefix = reader.Prefix, ns = reader.NamespaceURI,
                            empty = reader.NodeType == XmlNodeType.Element && reader.IsEmptyElement });
                        if (reader.HasValue)
                        {
                            var part = 0;
                            if (reader.CanReadValueChunk && reader.NodeType is XmlNodeType.Text or
                                XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace or XmlNodeType.Attribute)
                            {
                                int count;
                                while ((count = reader.ReadValueChunk(buffer, 0, buffer.Length)) > 0)
                                {
                                    Emit(new { kind = "value", id, part = part++, value = new string(buffer, 0, count) });
                                    chunks++;
                                }
                            }
                            else
                            {
                                Emit(new { kind = "value", id, part, value = reader.Value });
                                chunks++;
                            }
                        }
                        return id;
                    }

                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element)
                        {
                            var empty = reader.IsEmptyElement;
                            var id = Node(parents.Count == 0 ? null : parents.Peek());
                            elements++;
                            if (reader.MoveToFirstAttribute())
                            {
                                do { Node(id); attributes++; } while (reader.MoveToNextAttribute());
                                reader.MoveToElement();
                            }
                            if (!empty) parents.Push(id);
                        }
                        else if (reader.NodeType == XmlNodeType.EndElement)
                        {
                            Node(parents.Pop());
                        }
                        else
                        {
                            Node(parents.Count == 0 ? null : parents.Peek());
                        }
                    }
                    if (parents.Count != 0) throw new InvalidDataException("Unclosed XML elements.");
                }
                manifest = new Manifest("1.0", sourceHash, sourceBytes,
                    Convert.ToHexString(eventHash.GetHashAndReset()), eventBytes, sequence, elements,
                    attributes, chunks, types, false);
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
            }
            return manifest;
        }
        catch
        {
            if (created) File.Delete(outputPath);
            throw;
        }
    }

    public static void SelfTest(string directory)
    {
        var source = Path.Combine(directory, "full-xml-test.rws");
        var output = Path.Combine(directory, "full-xml-test.zip");
        var value = new string('x', 20000) + "汉字😀";
        File.WriteAllText(source, "<?xml version='1.0'?><savegame xmlns:m='urn:mod' flag='x'><m:unknown Class='Example.Mod'>" +
            value + "<![CDATA[<data>]]><!--comment--><?test data?><empty/></m:unknown></savegame>", new UTF8Encoding(false));
        var before = File.ReadAllBytes(source);
        var result = Create(source, output);
        if (result.Elements != 3 || result.Attributes != 3 || result.ValueChunks < 3 ||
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
                    root.GetProperty("type").GetString() == "Text")
                    textId = root.GetProperty("id").GetInt64();
                if (root.GetProperty("kind").GetString() == "value" &&
                    root.GetProperty("id").GetInt64() == textId)
                    text.Append(root.GetProperty("value").GetString());
            }
            if (text.ToString() != value) throw new InvalidOperationException("Full XML text chunk reconstruction failed.");
        }
        var originalOutputHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output)));
        bool rejected = false;
        try { Create(source, output); } catch (IOException) { rejected = true; }
        if (!rejected || originalOutputHash != Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output))))
            throw new InvalidOperationException("Existing inventory output was overwritten.");
        Console.WriteLine("- Full XML event coverage, long text, source bytes and output immutability: PASS");
    }
}
