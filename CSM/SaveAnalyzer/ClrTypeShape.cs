namespace CSM.SaveAnalyzer;

/// <summary>
/// Conservative parser for the display signatures emitted by the PE metadata catalog.
/// This describes CLR signature shape only; it does not prove Scribe or runtime semantics.
/// </summary>
internal sealed record ClrTypeShape(
    string RawSignature,
    string Kind,
    string? Name,
    string? GenericTypeDefinition,
    IReadOnlyList<ClrTypeShape> GenericArguments,
    int? ArrayRank,
    ClrTypeShape? ElementType,
    string? GenericParameterKind,
    int? GenericParameterIndex,
    bool IsSequenceLikeCandidate,
    bool IsDictionaryLikeCandidate)
{
    private static readonly HashSet<string> SequenceTypes = new(StringComparer.Ordinal)
    {
        "System.Collections.Generic.IEnumerable`1",
        "System.Collections.Generic.ICollection`1",
        "System.Collections.Generic.IReadOnlyCollection`1",
        "System.Collections.Generic.IList`1",
        "System.Collections.Generic.IReadOnlyList`1",
        "System.Collections.Generic.List`1",
        "System.Collections.Generic.HashSet`1",
        "System.Collections.Generic.Queue`1",
        "System.Collections.Generic.Stack`1"
    };

    private static readonly HashSet<string> DictionaryTypes = new(StringComparer.Ordinal)
    {
        "System.Collections.Generic.IDictionary`2",
        "System.Collections.Generic.IReadOnlyDictionary`2",
        "System.Collections.Generic.Dictionary`2",
        "System.Collections.Generic.SortedDictionary`2",
        "System.Collections.Generic.SortedList`2"
    };

    public static ClrTypeShape Parse(string? signature)
    {
        var raw = signature ?? string.Empty;
        var value = raw.Trim();
        if (value.Length == 0)
            return Leaf(raw, "unknown", null);

        if (value.StartsWith("methodptr ", StringComparison.Ordinal))
            return Leaf(raw, "function-pointer", value);

        if (value.EndsWith("&", StringComparison.Ordinal))
            return Wrapper(raw, "by-reference", value[..^1]);

        if (value.EndsWith("*", StringComparison.Ordinal))
            return Wrapper(raw, "pointer", value[..^1]);

        if (TryGetArrayRank(value, out var arrayElement, out var rank))
            return new ClrTypeShape(raw, "array", null, null, Array.Empty<ClrTypeShape>(),
                rank, Parse(arrayElement), null, null, true, false);

        if (value.StartsWith("!!", StringComparison.Ordinal) || value.StartsWith("!", StringComparison.Ordinal))
        {
            var markerLength = value.StartsWith("!!", StringComparison.Ordinal) ? 2 : 1;
            if (int.TryParse(value.AsSpan(markerLength), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var index))
                return new ClrTypeShape(raw, "generic-parameter", null, null, Array.Empty<ClrTypeShape>(),
                    null, null, markerLength == 2 ? "method" : "type", index, false, false);
        }

        var open = value.IndexOf('<');
        if (open >= 0 && TryGetGenericArguments(value, open, out var definition, out var arguments))
        {
            var parsedArguments = arguments.Select(Parse).ToArray();
            return new ClrTypeShape(raw, "generic-instance", null, definition, parsedArguments,
                null, null, null, null, SequenceTypes.Contains(definition), DictionaryTypes.Contains(definition));
        }

        if (value.Contains('<') || value.Contains('>'))
            return Leaf(raw, "unparsed-signature", value);

        return Leaf(raw, "named", value);
    }

    private static ClrTypeShape Wrapper(string raw, string kind, string element) =>
        new(raw, kind, null, null, Array.Empty<ClrTypeShape>(), null, Parse(element),
            null, null, false, false);

    private static ClrTypeShape Leaf(string raw, string kind, string? name) =>
        new(raw, kind, name, null, Array.Empty<ClrTypeShape>(), null, null,
            null, null, false, false);

    private static bool TryGetArrayRank(string value, out string element, out int rank)
    {
        element = string.Empty;
        rank = 0;
        var open = value.LastIndexOf('[');
        if (open <= 0 || !value.EndsWith("]", StringComparison.Ordinal)) return false;
        var dimensions = value.AsSpan(open + 1, value.Length - open - 2);
        if (dimensions.Length == 0) rank = 1;
        else
        {
            rank = 1;
            foreach (var ch in dimensions)
            {
                if (ch != ',') return false;
                rank++;
            }
        }
        element = value[..open];
        return true;
    }

    private static bool TryGetGenericArguments(string value, int open, out string definition,
        out List<string> arguments)
    {
        definition = value[..open].Trim();
        arguments = [];
        var depth = 0;
        var start = open + 1;
        var close = -1;
        for (var i = open; i < value.Length; i++)
        {
            if (value[i] == '<') depth++;
            else if (value[i] == '>')
            {
                depth--;
                if (depth < 0) return false;
                if (depth == 0)
                {
                    close = i;
                    break;
                }
            }
            else if (value[i] == ',' && depth == 1)
            {
                arguments.Add(value[start..i].Trim());
                start = i + 1;
            }
        }
        if (close != value.Length - 1 || depth != 0) return false;
        var final = value[start..close].Trim();
        if (final.Length == 0) return false;
        arguments.Add(final);
        return definition.Length > 0 && arguments.All(x => x.Length > 0);
    }
}
