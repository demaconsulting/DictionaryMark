### YamlDictionaryLoader

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`YamlDictionaryLoader.Load` reads and parses a YAML file of approved terms, verifies the root node is a
`YamlMappingNode`, and converts each key-value pair to a `DictionaryEntry`. A value is either a
definition string or an object with `definition`, `pos`, `variants` and `visible`. `LoadDeprecated`
does the same for deprecated terms (objects with `use` and optional `where`). Terms are
whitespace-normalized and duplicate keys within a file are detected case-insensitively.
`YamlDictionaryLoader` is a public static class of the library: a caller can load glossary files
itself, and `DictionaryGenerator` uses it for every job. All members are stateless and thread-safe.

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
`noun`, `verb`, `adjective`, `adverb` and `proper-noun` (case-insensitive); `variants` is one string
(a single variant) or a list of strings (whitespace-normalized, de-duplicated case-insensitively), and
any other value is an error whose message says it must be `a string or a list of strings`; `visible` is a boolean or the
strings `true`/`false`. Unknown keys are errors.

Every text value (a plain definition, an object's `definition`, each variant, and a deprecated entry's `use` and
`where`) accepts any YAML scalar and keeps its text exactly as written, without resolving its YAML type: an unquoted
number or boolean is read as text, so `Answer: 42` gives the definition `42`, `variants: [3.14, false]` the variants
`3.14` and `false`, and `use: 2024` the replacement `2024`. Only `visible` is interpreted as a boolean. This was kept by
owner decision for backward compatibility with existing glossaries, as for configuration files (see
*ConfigFile Design*); a review finding that asked for string-only scalars was rejected for that reason. Quoting is
needed only where YAML syntax requires it.

**LoadDeprecated**: Same structure for deprecated terms: each value must be an object with a
required non-empty `use` and an optional `where`; no definition. Returns
`IReadOnlyList<DeprecatedEntry>`.

**Load(filePath, content)** and **LoadDeprecated(filePath, content)**: The same parsing and validation as the path
overloads, applied to the bytes of a file that were already read, so a caller that read a file through a FileScope
scope parses exactly the bytes of the file the scope approved. The bytes are decoded as `File.ReadAllText` decodes a
file (UTF-8 unless a byte order mark names another encoding, via `StreamReader` with
`detectEncodingFromByteOrderMarks`). `filePath` is used only as the entry `Source` (made full) and in messages. The
path overloads read the bytes of the file through a trusted FileScope scope (`Scope.Trusted().ReadAllBytes`, which
follows links, enforces no roots and refuses anything that is not a regular file) and decode them the same way; all
four share the private `ReadRootMapping(content, source)` and the entry parsers.

#### Error Handling

- `ArgumentNullException` — thrown when `filePath` is null; must be supplied by the caller.
- `ArgumentException` — thrown when `filePath` is empty or not a valid path (including FileScope's `PathException`).
- `IOException` (including `FileNotFoundException` and `DirectoryNotFoundException`) and
  `UnauthorizedAccessException` (including FileScope's `PathAccessException`) — thrown by the path overloads when the
  file cannot be read.
- `DictionaryFormatException` — the single exception for every content problem, so a caller tells "the file is wrong"
  apart from "the file cannot be read" with one `catch`. It is thrown when the content is not syntactically valid YAML,
  the YAML root is not a mapping node, a key is non-scalar or empty, a value is neither a scalar nor an object (an
  unquoted number or boolean is a scalar and is accepted), a field is invalid, an unknown key is present, a definition
  or `use` is missing, or a duplicate key is found within the same file. The message names the file by its full path
  and, for an entry problem, the term (for example
  `Term 'API' in '/repo/terms.yaml' is invalid: 'definition' is required and must be a non-empty string.`).
  `FilePath` holds the full path of the file. For a YAML syntax error the private `ReadRootMapping` catches YamlDotNet's
  `YamlException` and wraps it: the message is `File '{full path}' is not valid YAML at line {L}, column {C}: {parser's
  message}`, with the position taken from the exception's `Start` mark because the parser's message carries none, and
  `InnerException` is the parser's exception, so no YamlDotNet type crosses the public API.

`DictionaryFormatException` is a public sealed class of the Dictionary namespace that derives from
`FormatException`. Besides the three standard constructors it has
`DictionaryFormatException(string? message, string? filePath, Exception? innerException = null)`,
which the loader uses. Instances are immutable after construction.

The caller (`DictionaryGenerator`) reads every input through its `JobFileAccess` (which reports a
read failure as a `ReadFailed` error) and passes the bytes to the content overloads; it catches
`DictionaryFormatException` and returns it as an `InvalidDictionary` error of the job without
generating output.

#### Dependencies

- **YamlDotNet** — OTS package; `YamlStream`, `YamlMappingNode`, `YamlScalarNode` and
  `YamlException` are used to parse the YAML input file. They are used only inside this unit.
- **DictionaryEntry**, **DeprecatedEntry** — Dictionary subsystem data models; output types
  constructed for each valid entry.
- **FileScope** — OTS package; the path overloads read the file through `Scope.Trusted()` and
  `ReadAllBytes` (see *FileScope*).

#### Callers

- **DictionaryGenerator.GenerateJob** — calls the content overloads `YamlDictionaryLoader.Load(filePath, content)` (or
  `LoadDeprecated`) once per resolved input file of a job, trusted or judged, with the bytes read through the job's
  `JobFileAccess`; accumulates the returned lists for conflict detection.
- **Library callers** — any caller of the public API may load glossary files directly and combine the result with
  `ConflictDetector` and `MarkdownFormatter`.
