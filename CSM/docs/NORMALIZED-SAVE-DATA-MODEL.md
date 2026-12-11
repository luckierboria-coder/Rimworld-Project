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

M1.5.2 follow-up work will add semantic field paths and query indexes while retaining source-node provenance. M1.5.3 will add versioned RimWorld type metadata and distinguish verified types from unresolved/custom types. Runtime validation remains a separate milestone.
