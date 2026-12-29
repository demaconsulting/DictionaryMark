### YamlDictionaryLoader

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`YamlDictionaryLoader.Load` reads and parses a YAML file of approved terms, verifies the root node is a
`YamlMapping`, and converts each key-value pair to a `DictionaryEntry`. A value is either a
definition string or an object with `definition`, `pos`, `variants` and `visible`. `LoadDeprecated`
does the same for deprecated terms (objects with `use` and optional `where`). Terms are
whitespace-normalized and duplicate keys within a file are detected case-insensitively.
`YamlDictionaryLoader` is a static class.

#### Data Model

N/A - static class with no instance state.

#### Key Methods

**Load**: Reads the file at `filePath`, parses the YAML, and returns the entries in file order.

- *Parameters*: `string filePath` — absolute or relative path to a YAML file.
- *Returns*: `IReadOnlyList<DictionaryEntry>` — ordered list of immutable `DictionaryEntry` objects
  holding `Term`, `Definition`, `Pos` (default `noun`), `Variants`, `Visible` (default true) and
  `Source` (full path).
- *Preconditions*: `filePath` is non-null.
- *Postconditions*: Returns a list of all entries from the file in document order; throws on any
  structural, validation or I/O error.

`definition` is required for every approved term, regardless of `visible`: a plain-string value must
be non-empty, and an object value must have a non-empty `definition`. Null values and missing or
empty definitions are errors naming the term and file. `pos` is one string or a list drawn from
`noun`, `verb`, `adjective`, `adverb` and `proper-noun` (case-insensitive); `variants` is a list of
strings (whitespace-normalized, de-duplicated case-insensitively); `visible` is a boolean of the YAML Core schema
(`true`, `True`, `TRUE`, `false`, `False` or `FALSE`), written plain, with no tag or the `!!bool` tag, read by
`YamlDictionaryLoader.TryReadBool`: a quoted value (`"false"`), a padded value, another spelling (`tRuE`, `yes`, `on`)
and a value with another tag are refused. Unknown keys are errors.

**LoadDeprecated**: Same structure for deprecated terms: each value must be an object with a
required non-empty `use` and an optional `where`; no definition. Returns
`IReadOnlyList<DeprecatedEntry>`.

**Load(filePath, content)** and **LoadDeprecated(filePath, content)**: The same parsing and validation as the path
overloads, applied to the bytes of a file that were already read, so a caller that judged a file through the
file-access resolver parses exactly the bytes it judged. The bytes are decoded as `File.ReadAllText` decodes a file
(UTF-8 unless a byte order mark names another encoding, via `StreamReader` with
`detectEncodingFromByteOrderMarks`). `filePath` is used only as the entry `Source` (made full) and in messages. The
path overloads read the file with `File.ReadAllText`; all four share the private `ReadRootMapping(content, source)`
and the entry parsers.

#### Error Handling

- `ArgumentNullException` — thrown when `filePath` is null; must be supplied by the caller.
- `IOException` — thrown by the path overloads when the file cannot be read (not found, access denied, etc.).
- `InvalidOperationException` — thrown when the YAML root is not a mapping node, a key is
  non-scalar or empty, a value is not a string or object, a field is invalid, an unknown key is
  present, a definition or `use` is missing, or a duplicate key is found within the same file. The
  message names the term and the file. When the failure names a term (every case above except a root that is not a
  mapping, a key that is non-scalar or empty), the exception is the public `InvalidEntryException`, a sealed subclass
  whose `Term` is the term as the loader normalized it; `DictionaryGenerator` copies it to `GenerationProblem.Term`
  without reading the message.

The caller (`DictionaryGenerator`) catches `IOException` and `InvalidOperationException`, adds a problem for each to
the job's `JobResult`, and returns that result without generating output.

#### YAML Reading

All YAML text of the library, that of the dictionary files and that of the configuration file, is loaded by the
`YamlDictionaryLoader.Yaml.cs` part of this unit, so that everything that depends on how SharpYaml loads text is in one
place. The text is read as strict YAML 1.2 with the Core schema within fixed bounds. The input is never relaxed or
pre-processed:

- The whole text is first read as parsing events, in the order of the text, to find a syntax error or a character
  outside the YAML character set, a second document (refused where it starts, `Expected 'StreamEnd', got
  'DocumentStart'`, so a file is exactly one document), a tag outside the Core schema (`Encountered an unresolved tag
  '{tag}'`), a Core tag that does not match the node it is on (`The tag '{tag}' does not match the value`: `!!int abc`,
  `!!bool yes`, `!!int 1_000`, `!!null x`, `!!seq` on a mapping), an alias of an unknown anchor
  (`The anchor '{name}' does not exists`), and a key that a mapping holds twice (`Duplicate key {key}`). Keys are
  the same when their text and tag are the same, whether plain or quoted, and an alias of a scalar key counts as that
  scalar; sequence keys are the same when their elements are; a mapping key is the same key only as itself.
- The tree of the document is then built with the bounded deserializer: nesting of 64 levels (the root mapping
  is the first level) and alias expansion of 100,000 nodes, both stated explicitly. A deeper or larger document, and a
  collection that contains itself through an alias, are a `YamlException` instead of a stack overflow or an exhausted
  memory.
- Scalars are read as the text that was written, and the style tells an unquoted empty or null value from a quoted one;
  a tag never converts a value. `<<` is an ordinary key, not a merge, so it is reported as an unknown key.
- The typed readers accept only a scalar written plain, with no tag or the tag of the type, and matching the Core
  schema exactly: `TryReadBool` (the six Core booleans), `TryReadInt` (decimal digits) and `IsCoreNull` (`~`, `null`,
  `Null`, `NULL` or empty). A quoted scalar is text even when tagged, so `!!str true` and `"true"` are text.
- Every failure leaves as a `YamlException` whose message is the SharpYaml reason alone (the message of SharpYaml starts
  with a zero-based position that this tool has never shown), with the SharpYaml failure as its inner exception.
  `DictionaryGenerator` reports it as `Invalid YAML in file '{file}': {reason}`. The position that the message leaves
  out is available as one-based numbers from the internal `LocationOf(YamlException)`, which reads the `Start` of the
  inner failure (or of the failure itself when it was not rewrapped); the generator puts it in the `Line` and `Column`
  of the `invalid-yaml` problem, so only this unit knows how its failures wrap the parser's.

#### Dependencies

- **SharpYaml** — OTS package; the bounded node tree (`YamlMapping`, `YamlSequence`, `YamlValue`) and the parsing events
  used to parse the YAML input file, in the `YamlDictionaryLoader.Yaml.cs` part of the unit.
- **DictionaryEntry**, **DeprecatedEntry** — Dictionary subsystem data models; output types
  constructed for each valid entry.

#### Callers

- **DictionaryGenerator.Generate** — calls `YamlDictionaryLoader.Load(filePath)` (or `LoadDeprecated`) once per
  resolved input file of a job read by name (a command-line job, except the relative inputs a configuration `root` key
  moves), and the content overloads once per judged input file (a configuration-table job, or a relative command-line
  input moved by the configuration `root` key), with the bytes returned by the job's `FileReferenceResolver`;
  accumulates the returned lists for conflict
  detection.
