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

Both readers of DictionaryMarkCore rely on the same YamlDotNet features, from the `YamlDotNet.RepresentationModel` and
`YamlDotNet.Core` namespaces:

- **Block mappings** — `YamlStream.Load(TextReader)` parses the text, `YamlStream.Documents[0].RootNode` gives the
  root, and a root `YamlMappingNode` enumerates its scalar keys and values through `Children` in document order (the
  terms of a dictionary file, the keys of a configuration file)
- **Nested mappings** — a block or flow mapping written as a value is a nested `YamlMappingNode` (an object-form or
  deprecated-term entry, a table job of the configuration file)
- **Sequences** — a block or flow sequence is a `YamlSequenceNode` whose `Children` keep the document order,
  including a sequence of mappings (`pos` and `variants` lists; the `tables`, `input` and `column-widths` lists)
- **Scalar text** — `YamlScalarNode.Value` gives the text as written, without converting numbers or booleans, so each
  reader applies its own rules to values such as `visible`, `depth` and `column-widths`
- **Scalar style** — `YamlScalarNode.Style` is `ScalarStyle.Plain` for an empty value, `~` and an unquoted `null`, and
  a quoted style for a quoted `'null'`, so that both readers treat only the unquoted forms as a missing value
- **Syntax errors** — invalid text throws `YamlException`, whose message describes the error and whose `Start` mark
  gives the line and column; the readers keep the message, and the dictionary reader adds the file and the position
- **Empty text** — text that is empty or holds only comments loads with no document
- **Duplicate keys** — a mapping that repeats a key throws `YamlException`; the
  configuration file reader has no duplicate check of its own, and the dictionary loader adds only its check for terms
  that differ in letter case or white space

Each feature is verified through the tool's self-validation, whose `DictionaryMark_YamlParsing` self-test and generation
self-tests read real dictionary and configuration files, and through the integration tests of the tool (see
*YamlDotNet Verification*). Keys that differ only in letter case are distinct keys for the parser, which is why the
dictionary loader needs its own case-insensitive check.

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
  `DictionaryFormatException` whose message names the file and the line and column of `YamlException.Start`, followed
  by the parser's message, whose `FilePath` is the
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
- The production package reference is declared only in the DictionaryMarkCore project
  (`src/DemaConsulting.DictionaryMark.Core/DemaConsulting.DictionaryMark.Core.csproj`); the
  DictionaryMark tool receives YamlDotNet transitively through its project reference to the library,
  so the self-validation of the tool exercises the version that ships.
- Multi-document YAML files are accepted by the parser but only the first document is processed;
  additional documents are silently ignored.
- YAML anchors and aliases are resolved transparently by YamlDotNet before `YamlDictionaryLoader`
  traverses the node tree.
