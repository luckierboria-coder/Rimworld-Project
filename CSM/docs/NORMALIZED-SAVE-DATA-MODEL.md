# CSM Normalized Save Data Model

## Status

Schema v1 is the structural normalization layer introduced by M1.5.2. It is deliberately lossless with respect to the XML event inventory, but it does not claim to reconstruct RimWorld runtime types or Scribe semantics.

## Archive entry

Every full XML inventory ZIP contains:

- `source.rws`: exact original input bytes.
- `xml-events.jsonl`: ordered parser events.
- `normalized-records.jsonl`: normalized node and value records.
- `manifest.json`: source, event and normalized-model counts and SHA-256 hashes.

The manifest's `NormalizedModelSha256`, `NormalizedModelBytes` and `NormalizedModelRecords` authenticate the normalized JSONL stream. The model record count must equal the event count: each source node and each emitted value chunk has exactly one normalized record.

## Record kinds

### `xml-node`

Fields:

- `sourceNodeId`: monotonically increasing ID matching the source node ID in `xml-events.jsonl`.
- `fieldPath`: structural path from the XML document root, with attributes represented as `/@name` and non-element nodes represented by explicit markers such as `/#text`, `/#cdata` or `/#comment`. Repeated sibling names may share a path; use `sourceNodeId` for unique identity. Namespace URI remains a separate field and must be considered when comparing same-local-name fields across namespaces.
- `nearestObjectNodeId`: nearest ancestor-or-self element carrying a candidate `Class` attribute, or null when no candidate object owns the node.
- `nearestObjectClassCandidate`: the candidate class string associated with `nearestObjectNodeId`; it is not a verified runtime type.
- `parentNodeId`: parent source node ID, or null for document-level nodes. End-element records point to the enclosing parent and use `closesNodeId` to identify the matching start-element record.
- `nodeType`: XmlReader node kind (Element, Attribute, Text, CDATA, Comment, EndElement, etc.).
- `xmlRole`: conservative XML-structural label (object-candidate, element, attribute, text, cdata, whitespace, significant-whitespace, end-element, comment, processing-instruction or other-xml-node). It is not a game semantic type.
- `fieldName`: local XML name for Element and Attribute nodes; null for other node kinds.
- `depth`: XML reader depth.
- `name`, `prefix`, `namespaceUri`: XML qualified-name components.
- `isEmptyElement`: empty-element marker.
- `closesNodeId`: present on EndElement records; points to the corresponding opening element record.
- `candidateObjectClass`: unqualified `Class` attribute on an element, when present. This is only a candidate class label, not proof that the game can instantiate the type.
- `semanticStatus`: currently `unverified-xml-structure`.

### `xml-value`

Fields:

- `sourceNodeId`: source node whose value this chunk belongs to.
- `chunkIndex`: zero-based chunk index within the node.
- `fieldPath`, `nearestObjectNodeId`, `nearestObjectClassCandidate`: copied from the owning XML node so scalar values can be queried by structural path and candidate object without reconstructing the XML tree.
- `rawValue`: exact decoded character data returned by XmlReader for this chunk.
- `semanticStatus`: currently `unverified-xml-value`.

Values are chunked to bound large text allocations. Consumers reconstruct a node value by concatenating its chunks in ascending `chunkIndex` order. Attribute values are represented as Attribute nodes plus their value chunks. Whitespace, comments, processing instructions, CDATA and end-element events remain represented.

## Invariants

1. Original input bytes remain in `source.rws` and are SHA-256 verified.
2. Every parser node is represented exactly once as `xml-node`.
3. Every parser value chunk is represented exactly once as `xml-value`.
4. A non-null parent ID must refer to a node emitted earlier in document order.
5. Every value record refers to a previously emitted node.
6. Unknown classes, namespaces, elements and attributes are preserved, not discarded.
7. Candidate type labels and semantic status are never promoted to verified runtime facts by this layer.

## Deliberate limitations

- XML parser output is normalized character/event data, not original lexical tokenization. The raw source entry is the byte-exact authority.
- The model does not yet map XML nodes to canonical RimWorld fields, infer collection semantics, resolve Defs or execute Scribe.
- `candidateObjectClass` is a hint from XML, not an assembly-qualified runtime type resolution.
- Data absent from the save cannot be reconstructed.
- The model is JSONL and streamable; consumers should not load the entire record stream into memory.

## Next schema work

M1.5.3 adds structural field paths and nearest candidate-object ownership to normalized node/value records. The paths are structural hints, not unique keys where sibling names repeat. Next work will add typed collection/scalar interpretation and efficient field/object query indexes while retaining source-node provenance. Versioned RimWorld type metadata must still distinguish verified types from unresolved/custom types. Runtime validation remains a separate milestone.


## Object candidate index (M1.5.3)

The archive also contains `object-candidates.jsonl`, a compact streaming index of every XML element carrying a `Class` attribute. Each record includes the candidate object's source node ID, nearest enclosing candidate object's node ID, candidate class string, structural field path and namespace URI. The manifest stores the index SHA-256, byte count and record count, and archive verification checks all three.

This is intentionally an index of XML class candidates, not a list of successfully instantiated RimWorld objects. Custom Mod classes, unknown classes and malformed class labels remain visible. Parent candidate links are structural containment evidence only; they do not prove that the parent owns the child in runtime semantics.


## Querying the archive

Use the read-only `query-xml` command to inspect the full inventory without extracting it:

```
CSM.SaveAnalyzer query-xml --inventory A-full-xml.zip --class Verse.Pawn --out pawn-query.jsonl
CSM.SaveAnalyzer query-xml --inventory A-full-xml.zip --path /savegame/maps --out map-fields.jsonl
```

The class filter is exact and case-sensitive. Matching candidate objects include nested candidate objects. The path filter applies to normalized node/value field paths and respects path-segment boundaries. Path-only queries include candidate object headers for candidate ancestors of the selected field path. When both filters are supplied, both conditions constrain the selected object subtree and field records.

The query verifies source bytes, XML events, normalized records and object-candidate index against the manifest before returning results. It writes JSONL records (query header, candidate object headers, matching XML node/value records and summary) and never modifies the input archive or save. Existing output files are not overwritten.

The query keeps selected candidate object IDs in memory when an exact class filter is used. It streams the normalized record entry and does not materialize the complete save or record stream in memory.


## Scalar lexical candidate index (M1.5.5)

The archive includes `scalar-candidates.jsonl`, containing complete short XML Attribute, Text and CDATA values up to 256 characters. Each record preserves the source node ID, field path, nearest candidate object owner, raw value and a conservative lexical type label.

Current labels include:
- `empty-string-candidate`
- `null-token-candidate`
- `boolean-candidate`
- `integer-candidate`
- `decimal-candidate`
- `floating-point-candidate`
- `string-candidate`

These labels describe lexical shape only. For example, the string `true` may be a string field rather than a boolean field, and `null` may be an ordinary string or a Scribe reference null token. Enum names and Def names remain strings. Values longer than 256 characters are omitted from this auxiliary scalar index but remain fully present in the normalized value stream.

The manifest (format 1.4) authenticates the scalar candidate index and collection-shape candidate index with SHA-256, byte length and record count. The query command verifies this entry before producing results.


## Collection-shape candidate index (M1.5.5)

The archive includes `collection-candidates.jsonl`, which records conservative XML shape patterns observed when a container element closes:

- `repeated-li-container-candidate`: all direct child elements are `li` entries.
- `key-value-entry-list-candidate`: one or more direct `li` entries contain both `key` and `value` child elements.
- `parallel-key-value-container-candidate`: the container has both `keys` and `values` child elements.
- `deep-object-list-candidate`: one or more `li` entries contain a child element with a candidate `Class` attribute.
- `mixed-li-container-candidate`: direct `li` entries exist alongside other direct child elements and no stronger pattern above applies.

Each record retains the container node ID, field path, child-name counts and the structural evidence flags. Empty containers without children are not classified. These are not claims about runtime generic types: a repeated `li` shape may represent a list, array or another custom serialization pattern. The manifest authenticates this candidate index.


## CLR member type-shape candidates (M1.5.10)

The `correlate-xml` output now retains the original CLR field/property signature and adds a recursive `declaredTypeShape` candidate. It distinguishes named types, generic instances, arrays (including rank), by-reference types, pointers, generic parameters, function pointers and malformed/unparsed signatures.

A limited allowlist identifies standard .NET sequence and dictionary types. Unknown generic Mod containers are deliberately left unclassified. This is metadata-shape analysis only: it does not prove that a field is serialized through Scribe_Collections, determine the serialized key/value mapping, or establish runtime ownership. Always retain the original signature and assembly SHA-256 as the evidence source.
