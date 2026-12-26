## Configuration

![Configuration Subsystem Structure](ConfigurationView.svg)

### Overview

The Configuration subsystem (namespace `DemaConsulting.DictionaryMark.Configuration`) describes what to generate. It
turns a DictionaryMark YAML configuration file, or paths and settings the caller chose, into validated `TableJob`
instances that the Dictionary subsystem runs. It contains two units and two supporting value types, all public:

- `ConfigFile` loads and validates a YAML configuration file: formatting defaults, the optional `root` key, and
  optional table jobs; see *ConfigFile Design*.
- `TableJob` is one resolved generation job: input patterns, output path, base directory, trust model (which paths the
  file-access scope options judge), and the effective Markdown options after the formatting precedence is applied; see
  *TableJob Design*.
- `ConfigTable` is a supporting record: one table of a configuration file as written (documented with `ConfigFile`).
  Its constructor and every `with` expression validate its members, so no caller can hold a table with an index below
  1, no inputs, a blank input or output, or no settings.
- `FormattingSettings` is a supporting record: one precedence layer of formatting settings in which every member is
  optional (documented below).

Boundaries: the subsystem reads only the configuration file (and the process environment, when `${VAR}` expansion is
allowed); it never reads an input dictionary, writes a file, or writes to the console. It knows nothing about command
lines: a caller such as the DictionaryMark tool maps its options to `FormattingSettings` layers and a trusted root.

### Interfaces

**ConfigFile.Load**: Loads and validates a configuration file.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers (for the DictionaryMark tool, `Context`)
- *Contract*: `ConfigFile.Load(string path, bool allowEnvironmentVariables = true)` returns an immutable `ConfigFile`
  with `FilePath`, `BaseDirectory`, `RootDirectory`, `RootText`, `Defaults` and `Tables`. With
  `allowEnvironmentVariables: false`, a `${VAR}` reference in `root`, a table `input` or a table `output` is refused
  before anything is expanded. A key whose value is text (`root`, `input`, `output`, `section` and the header keys)
  accepts any YAML scalar and reads it as its text exactly as written, so `2024` or `true` is the text `2024` or
  `true`.
- *Constraints*: Fail-fast: the first problem throws `InvalidOperationException` with a message that starts with
  `Config file '{full path}': `; a problem inside a table adds `table job {n}: `, and the message names the key. A
  refused `${VAR}` reference in the top-level `root` names the file and the key `root` (there is no table); one in a
  table `input` or `output` names the file, the table and the key. `ArgumentNullException` for a null path. Reads the
  file through a trusted FileScope scope.
- *Overload*: `ConfigFile.Load(string path, ScopeOptions fileAccess, bool allowEnvironmentVariables)` reads the file
  through a scope built from the caller's options (a relative path is taken from their base folder), so a contained
  scope refuses a file outside its roots (`Config file '{full path}': cannot be read: {reason}`) and options that
  cannot be applied (`... the file-access settings cannot be applied: {reason}`); `ConfigFile.ReducedGuarantees`
  reports a file read with reduced guarantees.

**TableJob.ForInputs**, **TableJob.FromConfigFile** and **TableJob.Create**: Build jobs.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers build jobs; `DictionaryGenerator` runs them
- *Contract*: `ForInputs(inputPatterns, baseDirectory, settings, outputFile)` gives a trusted job;
  `FromConfigFile(config, overrides, rootDirectory)` gives one judged job per table; `Create(index, inputPatterns,
  outputFile, baseDirectory, layers, baseDirectoryText, baseIsConfigRoot)` gives full control. The job exposes
  `Index`, `InputPatterns`, `OutputFile`, `BaseDirectory`, `BaseDirectoryText`, `Label`, `Options`,
  `RelativePathsJudged`, `HasJudgedPaths` and `IsJudged(expandedPath)`.
- *Constraints*: Pure; touches no file. Throws `ArgumentNullException` for a null argument,
  `ArgumentOutOfRangeException` for an index below 1, and `ArgumentException` for an empty input list, a null input
  pattern, or, for table output, a column-width count that does not match the table shape or a width of zero or less.
  `InputPatterns` is exposed read-only: writing through the list throws `NotSupportedException`.

**FormattingSettings**: One precedence layer of formatting settings.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers build layers; `ConfigFile` produces the defaults and table layers; `TableJob`
  merges them
- *Contract*: Nullable init-only members `Format`, `SectionHeading`, `HeadingDepth`, `SortBy`, `TermHeader`,
  `DefinitionHeader`, `Kind`, `UseHeader`, `WhereHeader` and `ColumnWidths`; `Empty`; `Over(lower)`.
- *Constraints*: Immutable (`ColumnWidths` is copied); equality compares `ColumnWidths` by content; values are not
  validated by the record (`TableJob.Create` validates the effective widths).

**OutputFormat**, **SortOrder**, **InputKind** and **MarkdownOptions**: Types from the Dictionary subsystem.

- *Type*: In-process .NET public API
- *Role*: Consumer — `ConfigFile`, `FormattingSettings` and `TableJob` reference these types
- *Contract*: see *Dictionary Design*.
- *Constraints*: N/A

**PathResolver**: Path resolution from the Paths subsystem.

- *Type*: In-process .NET API
- *Role*: Consumer — `ConfigFile` resolves the `root` key as text only (`ResolveDirectory`, internal `Combine`) and
  detects `${VAR}` references (`ContainsEnvironmentReference`)
- *Contract*: see *PathResolver Design*
- *Constraints*: N/A

**YamlDotNet**: OTS YAML parsing library.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — `ConfigFile` parses the configuration file
- *Contract*: `YamlStream`, `YamlMappingNode`, `YamlSequenceNode`, `YamlScalarNode` and `YamlException`.
- *Constraints*: `YamlException` is wrapped in `InvalidOperationException` and never escapes; see *YamlDotNet
  Integration Design*.

**FileScope**: OTS confined file-access library.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — `ConfigFile` reads the configuration file the caller names through a trusted scope
  (`Scope.Trusted(folder).ReadAllBytes`)
- *Contract*: see *FileScope*.
- *Constraints*: Its read exceptions are wrapped in `InvalidOperationException` (`file not found` or `cannot be
  read: {reason}`) and never escape.

### Design

A caller loads the configuration file with `ConfigFile.Load`, deciding whether `${VAR}` references in its paths may
be expanded, and turns it into jobs with `TableJob.FromConfigFile`. A caller without a configuration file, or with a
file that has no tables, builds its own job with `TableJob.ForInputs` or `TableJob.Create`, optionally applying the
file's `Defaults` as a layer and its `root` key as the base directory (`baseDirectoryText` = `RootText`,
`baseIsConfigRoot` = `true`), which makes the relative paths that key moves judged by the file-access scope options.

The formatting precedence is applied in one place, `TableJob.Create`:

```mermaid
flowchart LR
    OVR[Caller overrides] --> JOB[Table keys]
    JOB --> DEF[Config file defaults]
    DEF --> BUILTIN[Built-in defaults]
```

The base directory of a job built by `FromConfigFile` follows this precedence:

| Path origin | 1st | 2nd | 3rd (default) |
| :--- | :--- | :--- | :--- |
| Configuration table `input` / `output` | `rootDirectory` argument | config `root` | configuration file folder |

The allowed folders of the file-access checks are always the roots of the caller's `ScopeOptions`, never the `root`
key, so a configuration file cannot move its own allowed folders. Configuration validation is fail-fast: a caller
learns about an invalid file before any job runs.

**FormattingSettings** (supporting value type): an immutable public sealed record with the nullable init-only members
`Format`, `SectionHeading`, `HeadingDepth`, `SortBy`, `TermHeader`, `DefinitionHeader`, `Kind`, `UseHeader`,
`WhereHeader` and `ColumnWidths`. A `null` member means "not specified at this layer". `Over(lower)` returns a new layer
in which this layer's non-null members win and the lower layer fills the rest; it throws `ArgumentNullException` for a
null `lower`. `Empty` is the layer that specifies nothing. Values are not validated here: `TableJob.Create` checks the
column-width count against the effective table shape and requires every width to be positive (for table output), and
`MarkdownFormatter` clamps the heading depth to 1-6. `ColumnWidths` keeps a read-only copy of the list it is given, so a
caller changing its list afterwards does not change the layer, and record equality compares `ColumnWidths` by content.
