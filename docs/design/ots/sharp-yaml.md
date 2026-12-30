## SharpYaml

SharpYaml is a YAML parser for .NET. DictionaryMark uses it in `YamlDictionaryLoader` to parse YAML dictionary files,
and in `ConfigFile` to parse the YAML configuration file, into an in-memory node tree for traversal. It is chosen
because it exposes a node tree (mappings, sequences, and scalars) and parsing events without relying on reflection, and
because it lets the loader bound what it reads: a nesting limit, a limit on alias expansion, and the YAML 1.2 Core
schema. It is faster and uses less memory than the library it replaced, which has no limit on nesting (a deeply nested
file overflows the stack, which ends the process and cannot be caught). It is a runtime dependency that ships with the
tool and the library.

### Purpose

SharpYaml converts raw file content into a structured node tree. `YamlDictionaryLoader` traverses the tree to extract
dictionary entries; `ConfigFile` traverses it to read formatting defaults, the root directory and table jobs.

### Features Used

DictionaryMark uses the following APIs, all from the `SharpYaml`, `SharpYaml.Model` and `SharpYaml.Events` namespaces:

- **`YamlSerializer.Deserialize<YamlElement>(string, YamlSerializerOptions)`** — builds the node tree of the document,
  with `MaxDepth`, `MaxAliasExpansion`, and `Schema = YamlSchemaKind.Core` set explicitly
- **`YamlMapping`** — pattern-matched to verify the root is a mapping of terms and to read object-form entries; its
  key and value pairs are enumerated in document order
- **`YamlSequence`** — pattern-matched for `pos` and `variants` lists by `YamlDictionaryLoader`, and for `tables`,
  sequence `input` values and `column-widths` by `ConfigFile`
- **`YamlValue`** — pattern-matched to verify keys are scalars and to read definition strings and field values;
  `Scalar.Value` is the text as written and `Scalar.Style` tells a plain scalar from a quoted one
- **`Parser.CreateParser(TextReader, int)`** and its events (`DocumentStart`, `Scalar`, `AnchorAlias`,
  `MappingStart`, `MappingEnd`, `SequenceStart`, `SequenceEnd`) — read the whole text with the same nesting limit,
  without building a tree, to find a repeated key, an alias of an unknown anchor, a second document, a tag that is not
  in the Core schema or does not fit its node, and a syntax error
- **`YamlException`** (`Reason`) — raised by the parser and by the loader itself, and caught by `DictionaryGenerator`
  and `ConfigFile` to report invalid YAML

Features not used: serialization, YAML writing, the unbounded model loader (`YamlStream.Load`), which has no limit on
alias expansion, the overloads that take a `Stream`, which decode strictly, the typed deserializer, which would make
the loader reflection-dependent, and merge keys (`<<` is an ordinary key).

### Integration Pattern

SharpYaml is consumed as a package reference with a plain (minimum) version in the library and in the tool.
`YamlDictionaryLoader` is the only unit that calls it, in its `YamlDictionaryLoader.Yaml.cs` part, and `ConfigFile`
loads its text through that part: each load reads the text as events once, to find what the tree does not check, and
then builds the tree with the bounded deserializer, and the rest of each unit reads the nodes by hand. No state is
shared between loads and nothing needs disposal or initialization. `YamlException` is the only SharpYaml type that
appears in a signature, as the exception that the loaders document, and the only one that `DictionaryGenerator` and
`Program` name.

1. The file is decoded before SharpYaml is invoked (`File.ReadAllText`, or the same decoding of the bytes that the
   file-access resolver read) and the text is given to SharpYaml as a string. The nesting limit is 64 levels, on the
   event parser and on the deserializer, and the alias expansion limit is 100,000 nodes; both are stated explicitly
   because a fresh `YamlSerializerOptions` means the defaults of the library. The nesting limit is the only
   protection between a hostile file and a stack overflow.
2. `Deserialize` reads the first document and ignores the rest, accepts a repeated key, and does not check tags. The
   loader therefore reads the whole text as events first, as strict YAML 1.2 with the Core schema: a second document is
   refused where it starts (`Expected 'StreamEnd', got 'DocumentStart'`), a syntax error fails the load, an alias must
   name an anchor defined earlier (an anchor is known from the start of its node, so a collection can
   name itself, which the deserializer then refuses), and a repeated key in any mapping is refused. Keys are compared
   by their text and tag, plain or quoted, an alias of a scalar key included (an alias is not a `NodeEvent` in
   SharpYaml, so it is checked explicitly); two sequence keys are the same key when their elements are; a mapping key is
   the same key only as itself, through an alias. A tag outside the Core schema (`tag:yaml.org,2002:null`, `bool`,
   `int`, `float`, `str`, `seq`, `map`) is refused as unresolved, and a Core tag must fit the node it is on (`!!int`
   only on text that is a Core integer, `!!seq` only on a sequence, and so on), so a tag never converts a value.
3. A failure is raised as a `YamlException` whose message is the SharpYaml `Reason` alone, with the SharpYaml failure,
   which carries the zero-based position, as its inner exception. The reason is used rather than the message because
   the message of SharpYaml starts with a position of its own, which the messages of this tool have never shown. The
   loader raises the repeated-key failure (`Duplicate key {key}`) and the unknown-anchor failure (`The anchor '{name}'
   does not exists`) itself, with the wording that they have always had.
4. The document root is expected to be a `YamlMapping`; an empty document (no document, or a plain scalar with no text)
   has no entries. Scalars are read as the text that was written, whatever their type, and the style of a scalar is
   used to tell an unquoted empty or null value from a quoted one.

The package reference is a plain (minimum) version. The behavior that the loaders rely on (the limits, the reasons
of errors, the YAML version) can change between releases, so the tests that the OTS requirements name check that
behavior, and a release that changes it fails them. The license conclusion of the project files carries no version, and
its declared license is the guard: if a release declares another license, the build warns and the license is reviewed
again.

### Error Handling

`DictionaryGenerator` catches `YamlException` from `YamlDictionaryLoader` and reports it as an invalid YAML error naming
the dictionary file. `ConfigFile` catches `YamlException` and wraps it in an `InvalidOperationException` whose message
names the configuration file, so an invalid configuration file is reported as an expected error with exit code 1.
Structural violations — non-mapping root, non-scalar keys, or entry values that are neither a string nor an object — are
detected by `YamlDictionaryLoader` and thrown as `InvalidOperationException` with a descriptive message identifying the
file and the offending element.

### Design Constraints

- Only the node tree and the parsing events are used; the typed deserializer is not used, avoiding any
  reflection-based type mapping.
- A file is exactly one YAML document: the parser accepts a multi-document stream, so the loader refuses a second
  document, and refuses a tag outside the Core schema and a Core tag that does not match its value, before the tree is
  built.
- YAML anchors and aliases are resolved transparently by SharpYaml before the loaders traverse the node tree.
- The YAML text is read as YAML 1.2 within fixed bounds: a document nested deeper than 64 levels, aliases that expand to
  more than 100,000 nodes, a collection that contains itself, and a character outside the YAML character set are YAML
  errors.
