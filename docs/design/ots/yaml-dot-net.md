## YamlDotNet

YamlDotNet is a .NET YAML parsing and serialization library. It is used only inside the
DictionaryMarkCore library: in `YamlDictionaryLoader` to parse YAML dictionary files, and in
`ConfigFile` to parse the YAML configuration file, into an in-memory representation for traversal.
The DictionaryMark tool has no direct reference to it and receives it transitively through the
library.

### Purpose

YamlDotNet provides YAML 1.1/1.2 compliant parsing that converts raw file content into a
structured node tree. `YamlDictionaryLoader` traverses the tree to extract dictionary entries;
`ConfigFile` traverses it to read formatting defaults, the root directory and table jobs.

### Features Used

DictionaryMarkCore uses the following APIs from the `YamlDotNet.RepresentationModel` and
`YamlDotNet.Core` namespaces:

- **`YamlStream`** — loads and parses a YAML document from a `TextReader`
- **`YamlStream.Load(TextReader)`** — parses the YAML text into a document collection
- **`YamlStream.Documents`** — accesses the list of parsed YAML documents (only the first is read)
- **`YamlDocument.RootNode`** — retrieves the root node of the parsed document
- **`YamlMappingNode`** — pattern-matched to verify the root is a mapping of terms and to read
  object-form entries
- **`YamlMappingNode.Children`** — enumerates the key-value pairs within the mapping
- **`YamlScalarNode`** — pattern-matched to verify keys are scalars and to read definition strings and
  field values
- **`YamlScalarNode.Value`** — reads the string value of a scalar key or definition
- **`YamlSequenceNode`** — pattern-matched by `YamlDictionaryLoader` for `pos` and `variants` lists,
  and by `ConfigFile` for `tables`, sequence `input` values and `column-widths`
- **`YamlException`** — caught by `YamlDictionaryLoader` and `ConfigFile` and wrapped, so it never
  leaves the library

Features not used: serialization, YAML writing, anchors/aliases traversal, merge keys, custom
type converters, schema validation, and streaming deserialization.

### Integration Pattern

YamlDotNet is invoked via direct API calls with no wrapper class:

```csharp
var yaml = new YamlStream();
using var reader = new StringReader(content);
yaml.Load(reader);
```

After loading, `YamlDictionaryLoader` pattern-matches each node type and throws
`DictionaryFormatException` for any structure that is not a mapping of scalar terms to a
definition string or an entry object (`ConfigFile` throws `InvalidOperationException` for its own
structure rules):

```csharp
if (root is not YamlMappingNode mappingNode) { throw ... }
if (key is not YamlScalarNode keyNode) { throw ... }
switch (value) { case YamlScalarNode: ...; case YamlMappingNode: ...; default: throw ...; }
```

### Error Handling

No YamlDotNet exception crosses the public API of DictionaryMarkCore, so its callers never depend on a YamlDotNet
type:

- `YamlDictionaryLoader` catches the `YamlException` thrown by `YamlStream.Load` and wraps it in a
  `DictionaryFormatException` whose message is the parser's message (with line and column), whose `FilePath` is the
  dictionary file, and whose inner exception is the parser's exception. `DictionaryGenerator` returns it as an
  `InvalidDictionary` error of the job (`Invalid YAML in file '{file}': {message}`).
- `ConfigFile` catches `YamlException` and wraps it in an `InvalidOperationException` whose message names the
  configuration file (`Config file '{path}': invalid YAML: {message}`), with the parser's exception as the inner
  exception. The DictionaryMark tool reports it as an expected error with exit code 1; it does not reference
  YamlDotNet and does not list `YamlException` among its expected errors.

Structural violations — non-mapping root, non-scalar keys, or entry values that are neither a string nor an object —
are detected by `YamlDictionaryLoader` and thrown as `DictionaryFormatException` with a descriptive message
identifying the file and the offending element.

### Design Constraints

- Only the `YamlDotNet.RepresentationModel` namespace (and `YamlException` and `ScalarStyle` from
  `YamlDotNet.Core`) is used; the deserializer API is not used, avoiding any reflection-based type
  mapping.
- The package reference is declared only in the DictionaryMarkCore project.
- Multi-document YAML files are accepted by the parser but only the first document is processed;
  additional documents are silently ignored.
- YAML anchors and aliases are resolved transparently by YamlDotNet before `YamlDictionaryLoader`
  traverses the node tree.
