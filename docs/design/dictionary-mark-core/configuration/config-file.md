### ConfigFile

![Configuration Subsystem Structure](ConfigurationView.svg)

#### Purpose

`ConfigFile` is a public sealed class of the library that loads and validates a DictionaryMark YAML
configuration file (for the DictionaryMark tool, the file named by `--config`). It is the only code
that knows the configuration file schema. It turns the file into three parts: the top-level
formatting defaults, the optional root directory, and the optional table jobs. It keeps the
input and output strings of each job exactly as written, because they are resolved when the job
runs, so that a bad path in one job does not stop the others. `TableJob.FromConfigFile` turns the
tables into runnable jobs. Instances are immutable and therefore thread-safe; `Load` is the only
way to get one.

The schema is:

| Key | Where | Value |
| :--- | :--- | :--- |
| `format` | top level or job | `table` or `bullets` (case-insensitive) |
| `section` | top level or job | section heading text |
| `depth` | top level or job | integer from 1 to 6 |
| `sort` | top level or job | `file` or `alpha` (case-insensitive) |
| `term-header` | top level or job | term column header |
| `def-header` / `definition-header` | top level or job | definition column header (one alias per mapping) |
| `kind` | top level or job | `terms` or `deprecated` (case-insensitive) |
| `use-header` | top level or job | "use instead" column header |
| `where-header` | top level or job | "where used" column header |
| `column-widths` | top level or job | sequence of 2 or 3 positive integers |
| `root` | top level only | non-empty directory path |
| `tables` | top level only | non-empty sequence of job mappings |
| `input` | job only (required) | non-empty string or non-empty sequence of non-empty strings |
| `output` | job only (required) | non-empty string |

A key whose value is text (`root`, `input`, `output`, `section`, `term-header`, `def-header`,
`definition-header`, `use-header` and `where-header`) accepts any YAML scalar and reads it as its
text exactly as written: a number or boolean such as `2024` or `true` is the text `2024` or `true`,
not an error. This lets a configuration name a file such as `2024.md` or a section such as `2024`
without quoting. Only a blank scalar (where a non-empty value is required), a mapping or a sequence
is an error. The choice keys (`format`, `sort`, `kind`) and the integer keys (`depth`,
`column-widths`) are parsed from that text.

The keys `input` and `output` are rejected at the top level, and the command-line-only keys `log`,
`results`, `validate`, `silent`, `version` and `help` are rejected anywhere. Any other unknown key
is rejected at the top level and in a job. `root` inside a job is rejected with its own message.

#### Data Model

**FilePath**: `string` — Full path of the configuration file.

**BaseDirectory**: `string` — Directory that contains the configuration file. Default base
directory for the paths of table jobs. It is not an allowed folder of the file-access checks by
itself: the roots of the contained link modes are always the caller's (the DictionaryMark tool
includes this folder in its default roots when it lies outside the working directory).

**RootDirectory**: `string?` — Full path of the top-level `root` key, resolved as text only; `null`
when the key is absent. The folder is never probed, so it may not exist.

**RootText**: `string?` — The `root` key with `${VAR}` expanded and rooted at the file's directory, but
not normalized; `null` when the key is absent. Normalization can change what the text names (on Linux
and macOS a leading `//` collapses to `/`), so the never-list rules of the file-access checks are
given the job paths built on this text.

**Defaults**: `FormattingSettings` — Top-level formatting defaults; members not given are `null`.

**Tables**: `IReadOnlyList<ConfigTable>` — Table jobs in file order; empty when there is no
`tables` key.

**ReducedGuarantees**: `bool` — `true` when the file was read by `Load(path, fileAccess, ...)` through a scope without
race safety, or the open was marked `PathDecision.ReducedGuarantees` or `ScopedFile.ReducedGuarantees` (only possible
with `AcceptReducedGuarantees` in a contained mode); always `false` for `Load(path, allowEnvironmentVariables)`.

**ConfigTable**: a public sealed record of the Configuration namespace, in its own source file
(`ConfigTable.cs`), documented here because `ConfigFile` is the library code that creates it:
`ConfigTable(int Index, IReadOnlyList<string> Inputs, string Output, FormattingSettings Settings)`.

- `Index`: `int` — the 1-based position in `tables`.
- `Inputs`: `IReadOnlyList<string>` — the input paths or patterns, kept as written (not expanded,
  not rooted, not checked for existence); a read-only copy of the list given, compared by content
  in record equality.
- `Output`: `string` — the output path, kept as written.
- `Settings`: `FormattingSettings` — the table's formatting keys, with the members that were not
  given set to `null` (`FormattingSettings.Empty` for none).

Invariants, enforced by validated `init` accessors, so they hold for the positional constructor and
for every `with` expression: `Index` is 1 or greater (`ArgumentOutOfRangeException`); `Inputs` is
not null (`ArgumentNullException`), not empty, and holds no null or blank entry
(`ArgumentException`); `Output` is not null (`ArgumentNullException`) and not blank
(`ArgumentException`); `Settings` is not null (`ArgumentNullException`). The inputs and output may
contain `${NAME}` references unless the file was loaded with environment variables disallowed.
Instances are immutable; record equality compares `Inputs` by content. `ConfigFile` always passes
valid values, so these checks matter only to a library caller that builds a table itself.

#### Key Methods

**Load**: Loads and validates a configuration file.

- *Parameters*: `string path` — path of the configuration file (normally already a full path);
  `bool allowEnvironmentVariables` — optional, default `true`; `false` refuses `${VAR}` references in the root,
  input and output paths. Pass `false` whenever the file may come from someone the caller does not fully
  trust (typically whenever a contained FileScope link mode, `LinkMode.Within` or `LinkMode.Block`, is used).
- *Returns*: `ConfigFile` — the validated configuration.
- *Preconditions*: `path` is not null.
- *Postconditions*: Every key has been validated; `RootDirectory`, when set, is a normalized full
  path that has not been checked on disk. When `allowEnvironmentVariables` is `false`, no `${VAR}` reference
  was expanded and none is present in the root, the inputs or the outputs.

Algorithm:

1. Read the bytes of the file through a trusted FileScope scope (`Scope.Trusted(folder).ReadAllBytes`), decode them
   as UTF-8 unless a byte order mark names another encoding, and parse the text with `YamlStream`.
2. Take the first document. It must not be empty and its root must be a `YamlMappingNode`.
3. For each top-level key: `tables` is read by `ReadTables`; `root` is read as a non-empty
   scalar (its text as written); `input` and `output` throw; command-line-only keys throw; formatting keys are applied
   to the defaults layer by `ApplyFormattingKey` (a `switch` over the key name that returns
   `null` for an unknown key, which then throws).
4. `ReadTables` requires a non-empty `YamlSequenceNode`; `ReadTable` requires each item to be a
   mapping, reads `input` (a scalar or a sequence of scalars, each read as its text), `output` (a
   scalar) and formatting keys, rejects `root` and unknown keys, and requires `input` and `output`.
5. When `allowEnvironmentVariables` is `false`, refuse `${VAR}` references before anything is expanded:
   `RejectEnvironmentReferences` checks, in file order, the `root` key, then for each table its inputs (in order)
   and its output, with `PathResolver.ContainsEnvironmentReference`, and throws at the first hit. The check
   runs before step 6 because resolving the root would otherwise throw
   `Environment variable 'X' ... is not defined`, which would let the file learn whether a variable is set. The
   file's content is untrusted, so expanding a reference in it would let it read the process environment (for
   example a secret) and leak it through a created file name or a message. The caller decides (the DictionaryMark
   tool passes `false` whenever its link mode is not `LinkMode.Follow`). The check is a rule of the path text,
   like an unknown key, so the whole file is refused rather than only one job; this also fails closed, because a
   hostile file runs none of its jobs.
6. When `root` was given, resolve it with `PathResolver.ResolveDirectory(root, BaseDirectory, "root key")`. This expands
   `${VAR}`, roots the value at the file's directory, normalizes `..` and rejects wildcards, as text only. The expanded
   and rooted text before normalization is kept as `RootText` (`PathResolver.Combine(root, BaseDirectory, "root key")`).
   The key is untrusted content whose only role is the base that relative job paths are combined with, so it is never
   probed: a folder that does not exist, or a network share, is left to the file access of each job (the never list and
   the FileScope scope of the caller's options), which decides each job's inputs and outputs when the job runs (refused,
   denied or not found). The root is validated even when the caller will replace it with a trusted folder (the
   `rootDirectory` argument of `TableJob.FromConfigFile`), so a file's validity does not depend on the caller.

Value parsing uses the same rules as the DictionaryMark tool's command line: choices are
case-insensitive; `depth` and the `column-widths` items are parsed with `NumberStyles.None` and the
invariant culture, which rejects signs, decimal points and blanks.

**Load (with scope options)**: `Load(string path, ScopeOptions fileAccess, bool allowEnvironmentVariables)` loads a
configuration file whose location is not fully trusted.

- *Parameters*: `string path` — a relative path is taken from `fileAccess.BaseDirectory`; `ScopeOptions fileAccess` —
  the caller's FileScope options; `bool allowEnvironmentVariables` — required (no default), so a confining caller
  decides explicitly.
- *Returns*: `ConfigFile`, with `ReducedGuarantees` set as described under *Data Model*.
- *Preconditions*: `path` and `fileAccess` are not null.
- *Algorithm*: `Path.GetFullPath(path, fileAccess.BaseDirectory)` gives the full path for the messages; `Scope.Create`
  creates the scope (a `PathException`, `PathAccessException`, `IOException` or `UnauthorizedAccessException` is
  `the file-access settings cannot be applied: {reason}`); `Scope.TryOpenRead` opens `path` as written, so a contained
  scope judges the written text and the opened handle (`NotFound` is `file not found`; any other refusal is
  `cannot be read: {decision message}`); the stream is decoded as in step 1 and the scope is disposed. The text then
  goes through the same steps 2 to 6 as `Load`. Only the `Try` form is used, so a scope that accepts reduced guarantees
  reads the file and reports it instead of refusing it.

Both overloads end in the internal `FromContent(fullPath, content, allowEnvironmentVariables, reducedGuarantees)`,
which runs steps 2 to 6, so a file is validated the same way however it was read.

#### Error Handling

Loading is fail-fast: the first problem throws `InvalidOperationException`. Every message starts
with `Config file '{full path}': `, then `table job {n}: ` for a problem inside a job, and names
the key. Examples:

- `file not found`, `cannot be read: {reason}`, `invalid YAML: {reason}`, `file is empty`,
  `root must be a YAML mapping, but found {node type}`.
- `key 'tables' must be a non-empty sequence of table jobs`, `table job 2: must be a mapping`,
  `table job 1: missing required key 'output'`.
- `unknown key 'style'`, `key 'input' is only allowed inside a table job`,
  `key 'log' is a command-line option and is not allowed in a config file`,
  `table job 1: key 'root' is only allowed at the top level`.
- `key 'depth' must be an integer between 1 and 6`,
  `key 'column-widths' must be a sequence of 2 or 3 positive integers (e.g. [25, 75])`,
  `key 'root' must be a non-empty string`.
- Root errors name the file and the key `root`; a `root` key inside a table names the file and the
  table (`table job {n}: key 'root' is only allowed at the top level`). Root resolution errors from
  `PathResolver` are re-thrown with the file prefix and the original as the inner exception, for example
  `Config file '...': Root key 'docs/*' must not contain wildcard characters.` This includes a
  malformed or overlong root (for example a null character), which `PathResolver` reports as
  `Config file '...': Invalid root key '{root}': {reason}`. A root that does not exist is not an
  error of the file.
- A `${VAR}` reference in a path key while environment references are not allowed. The top-level
  `root` is not part of any table, so its message names the file and the key only:
  `Config file '{path}': key 'root' must not contain environment variable references such as '${NAME}' while
  environment-variable expansion is disabled for this configuration file; write the path literally`. A table path
  names the file, the table and the key: the same text after `table job {n}: ` for `key 'input'` and
  `key 'output'`. The message names no option of any caller, because the
  caller decides why expansion is disabled. It never contains a variable name or value and does not echo the
  offending text, so it is identical whether the variable is defined or not.
- A configuration file path that `Path.GetFullPath` rejects is reported as
  `Config file '{path}': invalid path: {reason}`, and a path-validation exception while reading
  the file (including FileScope's `PathException`, an `ArgumentException`) is reported as `cannot be read: {reason}`.
- With scope options: `the file-access settings cannot be applied: {reason}` when the scope cannot be created, and
  `cannot be read: {reason}` when the scope refuses the file (for example a file outside the roots), with the FileScope
  exception, when there is one, as the inner exception.
- `ArgumentNullException` — `path` (or `fileAccess`) is null (a programming error, not wrapped).

File-system and YAML parser exceptions are wrapped, so callers handle only `InvalidOperationException` for every
problem of the file; the parser's `YamlException` is kept as the inner exception and never escapes the library. A
YAML syntax error of a configuration file stays an `InvalidOperationException` (unlike a dictionary file, whose
problems are `DictionaryFormatException`), because the whole configuration is refused before any job runs. The
DictionaryMark tool reports it as `Error: {message}` with exit code 1.

#### Dependencies

- **FormattingSettings** — Configuration supporting type; the defaults and job layers.
- **ConfigTable** — Configuration supporting type; one table as written.
- **PathResolver** — Paths unit; `ResolveDirectory` resolves the `root` key, `ContainsEnvironmentReference`
  detects `${VAR}` references, and the internal `Combine` and `IsInvalidPathException` give the unnormalized root
  text and classify path-validation exceptions.
- **OutputFormat**, **SortOrder**, **InputKind** — Dictionary subsystem enums; the values of the formatting keys.
- **YamlDotNet** — OTS library; `YamlStream`, `YamlMappingNode`, `YamlSequenceNode`,
  `YamlScalarNode` and `YamlException`.
- **FileScope** — OTS library; `Scope.Trusted` and `ReadAllBytes` read the file, and with scope options
  `Scope.Create`, `Scope.TryOpenRead`, `Scope.HasRaceSafety` and the reduced-guarantee flags (see *FileScope*).

#### Callers

- **TableJob.FromConfigFile** — reads `FilePath`, `BaseDirectory`, `RootDirectory`, `RootText`, `Defaults` and
  `Tables` to build one job per table.
- **Library callers** — load a configuration file with `ConfigFile.Load`, choosing whether `${VAR}` references are
  allowed, and with scope options when the location of the file is not fully trusted.
- **Context.Create** (DictionaryMark tool) — loads the file named by `--config` with
  `allowEnvironmentVariables: FileAccess.LinkMode == LinkMode.Follow`, so `${VAR}` references are refused under
  every contained file-access mode.
