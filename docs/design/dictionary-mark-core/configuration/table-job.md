### TableJob

![Configuration Subsystem Structure](ConfigurationView.svg)

#### Purpose

`TableJob` is a public sealed class of the library: one fully resolved unit of generation work, and the input of
`DictionaryGenerator`. It says which inputs to read, where to write (or that the Markdown is only returned), which
directory relative paths resolve against, which paths the file-access policy judges, and how to format the output.
A caller builds a trusted job from its own paths with `ForInputs`, one job per table of a configuration file with
`FromConfigFile`, or any job with `Create`. `TableJob` is the single place where the formatting precedence (the
layers given, highest first, then the built-in defaults) is applied and where the column widths are checked against
the effective table shape (their count, and that every width is positive), so every job is validated the same way
regardless of where it came from.
Instances are immutable and therefore thread-safe; paths are kept as written and `${VAR}` references in them are
expanded only when the job runs.

#### Data Model

**Index**: `int?` — 1-based position of the job in the configuration file (1 or greater); `null` for a job that did
not come from a configuration table. A non-null index makes every path of the job judged.

**InputPatterns**: `IReadOnlyList<string>` — Input paths and glob patterns exactly as written; at least one. The list
given to `Create` is copied and the copy is exposed read-only (`Array.AsReadOnly`), so neither the caller's list nor a
cast of the exposed list can change the job: writing through `IList<string>` throws `NotSupportedException`.

**OutputFile**: `string?` — Output path as written; `null` when the Markdown is only returned in `JobResult.Markdown`.

**BaseDirectory**: `string` — Directory that relative input patterns and the relative output resolve against, kept as
given: a root folder, the configuration file's folder, or a folder the caller chose (normally a full path; a relative
one is taken from the current directory when the job runs).

**BaseDirectoryText**: `string` — The base directory as text before normalization (`${VAR}` expanded and rooted, `.`,
`..` and repeated separators kept); equal to `BaseDirectory` unless the base is a configuration file's `root` key. The
never-list rules of the file-access checks are applied to the job's paths rooted at this text, because normalization
can hide a network path (on Linux and macOS a leading `//` collapses to `/`).

**ConfigDirectory**: `string?` — Full path of the trusted folder that the file-access checks of the job start from
(normally the folder of the configuration file the job came from); `null` when the job is not tied to a configuration
file, in which case the generator uses `BaseDirectory`. It never comes from the content of a configuration file (unlike
its `root` key), so a policy such as `NoSymlinks` can trust it and everything above it.

**Label**: `string?` — `table job {index} ('{output}')` for a job with an index; `null` otherwise, so the error
messages of such a job have no prefix.

**Options**: `MarkdownOptions` — Effective formatting options of the job: the merged layers with the built-in defaults
filled in. `FormattingSettings` and `MarkdownOptions` each keep their own read-only copy of the column widths they are
given, and `FormattingSettings` equality compares the widths by content.

**RelativePathsJudged**: `bool` — `true` when the base directory is a configuration file's `root` key that the caller
did not override with a trusted folder, so a relative path the job names is moved by that untrusted key. It matters
only for a job without an index.

**HasJudgedPaths**: `bool` — `Index != null || RelativePathsJudged`: the file-access policy judges at least one path of
the job, so the generator creates a resolver for it.

Invariants: `InputPatterns` is never empty and holds no null pattern; `Index` is `null` or at least 1;
`Options.ColumnWidths` is either `null` or has exactly the number of table columns (2 for terms, 3 for deprecated),
each of them 1 or greater; `InputPatterns` cannot be changed after creation; `Label` is non-null exactly when `Index` is
non-null.

`BaseDirectoryText`, `RelativePathsJudged`, `HasJudgedPaths` and `IsJudged` are public so that a caller can see which
paths the policy judges; they are read-only and pure.

#### Key Methods

**ForInputs**: Creates a trusted job from paths the caller chose.

- *Parameters*: `IReadOnlyList<string> inputPatterns` — paths or glob patterns (wildcards `*` and `**`; a pattern that
  contains `?` is handled as a pattern, but `?` matches only a literal `?`, see *GlobMatcher Design*), absolute or
  relative to the base directory, optionally with `${NAME}` references; `string baseDirectory`;
  `FormattingSettings? settings` — optional, `null` for the built-in defaults (a bullet list); `string? outputFile` —
  optional, `null` to only return the Markdown.
- *Returns*: `TableJob` — equivalent to `Create(null, inputPatterns, outputFile, baseDirectory, [settings])`: no
  index, no label, and no path judged by the file-access policy.
- *Preconditions*: `inputPatterns` and `baseDirectory` are not null; `inputPatterns` is not empty and holds no
  null pattern.
- *Postconditions*: As for `Create`. Touches no file.

**FromConfigFile**: Creates one job per table of a configuration file.

- *Parameters*: `ConfigFile config`; `FormattingSettings? overrides` — optional settings that win over the file's
  keys (for the DictionaryMark tool, the command-line options); `string? rootDirectory` — optional trusted folder that
  replaces the file's `root` key and folder as the base of relative table paths, used literally (no expansion, no
  normalization).
- *Returns*: `IReadOnlyList<TableJob>` — the jobs in table order; empty when the file defines no tables (its defaults
  and `root` key can still be applied to jobs built with `Create`).
- *Preconditions*: `config` is not null.
- *Postconditions*: Each job has the table's `Index` (so every path is judged), the layers `[overrides,
  table.Settings, config.Defaults]`, the base directory `rootDirectory`, else `config.RootDirectory`, else
  `config.BaseDirectory`, the base directory text `rootDirectory`, else `config.RootText`, else
  `config.BaseDirectory`, and `ConfigDirectory` = `config.BaseDirectory`. Touches no file.

**Create**: Creates a job by merging formatting layers and validating the result.

- *Parameters*: `int? index`; `IReadOnlyList<string> inputPatterns`; `string? outputFile`; `string baseDirectory`;
  `IReadOnlyList<FormattingSettings?> layers` — highest precedence first, `null` elements skipped;
  `string? baseDirectoryText` — optional, the base directory as text before normalization (`null` means
  `baseDirectory`); `bool baseIsConfigRoot` — optional, `true` when the base directory is a configuration file's
  `root` key that the caller did not override (sets `RelativePathsJudged`); `string? configDirectory` — optional,
  the trusted folder of the configuration file the job is tied to (sets `ConfigDirectory`).
- *Returns*: `TableJob`.
- *Preconditions*: `inputPatterns`, `baseDirectory` and `layers` are not null; `inputPatterns` is not empty and
  holds no null pattern; `index` is `null` or at least 1.
- *Postconditions*: `Options` holds a value for every setting; `Options.ColumnWidths` is either `null` or has exactly
  the number of table columns, each positive; `InputPatterns` is a read-only copy. Touches no file.

Algorithm:

1. Merge the layers from lowest to highest with `FormattingSettings.Over`, so the first non-null value in precedence
   order wins.
2. Fill unspecified members with the built-in defaults: `Bullets`, no section heading, depth 1, `FileOrder`, `Terms`,
   term header `Term` (or `Not used` when the effective kind is `Deprecated` and no layer gave a term header),
   `Definition`, `Use instead`, `Where it was used`, and no column widths.
3. When the effective format is `Table` and widths were given, require exactly 2 widths for `Terms` and exactly 3 for
   `Deprecated`, then require every width to be 1 or greater (a width is a relative weight; zero or negative weights
   have no meaningful share, and weights that total zero would divide by zero when the separator is built). When the
   effective format is `Bullets`, the widths are dropped (set to `null`) without checking their count or values.
4. Build the `MarkdownOptions`, the label, and the job.

**IsJudged**: Tells whether the file-access policy judges a path the job names.

- *Parameters*: `string expandedPath` — an input pattern or output path after `${VAR}` expansion and before it is
  rooted at the base directory.
- *Returns*: `true` for every path of a configuration-table job (`Index != null`); for a job with
  `RelativePathsJudged`, `true` only when the path is not rooted (`!Path.IsPathRooted`), because a rooted path ignores
  the base directory and so is not moved by the `root` key; `false` otherwise.
- *Preconditions*: `expandedPath` is not null.

#### Error Handling

- `ArgumentNullException` — a required argument is null (also `FromConfigFile` with a null configuration and
  `IsJudged` with a null path).
- `ArgumentOutOfRangeException` — `index` is less than 1 (`A table job index must be 1 or greater.`).
- `ArgumentException` — `inputPatterns` is empty (`A table job requires at least one input pattern.`), contains
  null (`A table job input pattern must not be null.`), the column-width count does not match
  (`{label}: Column widths for terms tables require exactly 2 values, but 3 were given.`), or a width is zero or less
  (`{label}: Column widths must be positive integers, but 0 was given.`); the label prefix is omitted for a job without
  an index. `FromConfigFile` catches it and re-throws it with the prefix
  `Config file '{path}': ` and the original as the inner exception, so the message names the file and the table.

Nothing else is thrown: building a job touches no file, so path problems are reported by `DictionaryGenerator` when
the job runs.

#### Dependencies

- **FormattingSettings** — Configuration supporting type; the precedence layers.
- **ConfigFile**, **ConfigTable** — Configuration unit and supporting type; the source of `FromConfigFile`.
- **MarkdownOptions**, **OutputFormat**, **SortOrder**, **InputKind** — Dictionary subsystem types that describe the
  effective formatting.

#### Callers

- **Library callers** — build jobs with `ForInputs`, `FromConfigFile` or `Create` and pass them to
  `DictionaryGenerator`.
- **DictionaryGenerator.GenerateJob** — reads `InputPatterns`, `OutputFile`, `BaseDirectory`, `BaseDirectoryText`,
  `ConfigDirectory`, `Label` and `Options` to run the job, and `HasJudgedPaths` and `IsJudged` to decide which paths
  go through the file-access resolver.
- **Context.Create** (DictionaryMark tool) — builds the jobs of a run with `FromConfigFile` (configuration tables) or
  `Create` (the command-line job, with `baseIsConfigRoot` and `configDirectory` when a configuration file's `root`
  key moves its relative paths).
