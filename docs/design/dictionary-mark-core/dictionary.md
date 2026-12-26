## Dictionary

![Dictionary Subsystem Structure](DictionaryView.svg)

### Overview

The Dictionary subsystem (namespace `DemaConsulting.DictionaryMark.Dictionary`) loads, validates, and formats
dictionary entries and runs whole generation jobs. It contains five processing units: `DictionaryGenerator` (job
runner and main entry point of the library), `YamlDictionaryLoader` (YAML file reader), `ConflictDetector`
(cross-file conflict validator), `MarkdownFormatter` (Markdown renderer), and `JobFileAccess` (the file access of one
job through DemaConsulting.FileScope). The first four are public static classes; `JobFileAccess` is an internal
sealed class.

It also defines these public supporting types:

- Data: `DictionaryEntry` (immutable approved term with definition, part of speech, variants, visibility and
  source), `DeprecatedEntry` (deprecated term with replacement), `MarkdownOptions` (formatter options with
  init-only properties), and the enums `OutputFormat`, `InputKind` and `SortOrder`.
- Results: `GenerationResult`, `JobResult`, `GenerationError` and the enum `GenerationErrorKind`, the outcome of
  generation returned as data (see *Supporting types* below).
- Errors: `DictionaryFormatException`, the single exception for an invalid dictionary file (see *Supporting types*
  below).

These public types are modeled as supporting data types of the subsystem; they have no design document of their own
and are described in *Supporting types*.

The boundary spans everything from resolving the input paths of a job through writing or returning the final
Markdown. The subsystem never writes to the console: it returns the Markdown and the errors to its caller.

### Interfaces

**DictionaryGenerator.Generate** and **DictionaryGenerator.GenerateJob**: The entry points for whole jobs.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers (and the DictionaryMark tool's `Program`) run jobs
- *Contract*: `Generate(IReadOnlyList<TableJob> jobs, ScopeOptions fileAccess)` runs every job in order and
  returns a `GenerationResult`; `GenerateJob(TableJob job, ScopeOptions fileAccess)` runs one job and returns
  a `JobResult`. Each job returns its Markdown (and writes it atomically to its output file when it has one, creating
  missing parent folders), or stops at its first problem and returns its errors; the remaining jobs still run. When any
  configuration-table job failed, a run-level `JobsFailed` error follows, counting table jobs only.
- *Constraints*: Throws only `ArgumentNullException` (null argument) and `ArgumentException` (a null job). A job
  that fails writes no output file. Concurrent jobs that write the same output file race; avoiding that is the
  caller's responsibility.

**YamlDictionaryLoader**, **ConflictDetector** and **MarkdownFormatter**: The building blocks for callers that work
with entries directly.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers and `DictionaryGenerator`
- *Contract*: `YamlDictionaryLoader.Load` and `LoadDeprecated` (path and bytes overloads) return the entries of
  one file; `ConflictDetector.Detect(entries, deprecated)` returns the conflict messages (empty when none);
  `MarkdownFormatter.Format(entries, options)` and `FormatDeprecated(entries, options)` return the Markdown.
- *Constraints*: The loader throws `DictionaryFormatException` for any content problem, and `IOException` or
  `UnauthorizedAccessException` when a file cannot be read (the path overloads read through a trusted FileScope
  scope, whose `PathException` is an `ArgumentException`); YamlDotNet exceptions never escape.

**OutputFormat**, **SortOrder**, **InputKind** and **MarkdownOptions**: Formatting types.

- *Type*: In-process .NET public API
- *Role*: Provider — used by the Configuration subsystem (`FormattingSettings`, `TableJob.Options`) and by
  library callers
- *Contract*: `OutputFormat` is `Bullets` (default) or `Table`; `SortOrder` is `FileOrder` (default) or
  `Alphabetical`; `InputKind` is `Terms` (default) or `Deprecated`; `MarkdownOptions` holds the effective
  formatting of one job, including `ColumnWidths`.
- *Constraints*: Immutable after initialization; `MarkdownOptions.ColumnWidths` keeps a read-only copy of the list it
  is given; each width must be positive when the table format is used (`MarkdownFormatter` throws
  `ArgumentException` otherwise).

**TableJob**: One generation job from the Configuration subsystem.

- *Type*: In-process .NET public API
- *Role*: Consumer — `DictionaryGenerator` and `JobFileAccess` run each job
- *Contract*: Uses `InputPatterns`, `OutputFile`, `BaseDirectory`, `BaseDirectoryText`, `Label`, `Options`,
  `HasJudgedPaths` and `IsJudged`.
- *Constraints*: N/A

**ScopeOptions** and the FileScope scopes: The file-access decisions from the runtime OTS item DemaConsulting.FileScope.

- *Type*: In-process .NET public API (NuGet package; `ScopeOptions` appears in the public signatures of
  `DictionaryGenerator`)
- *Role*: Consumer — `JobFileAccess` creates, per job, a trusted scope and a scope from the caller's `ScopeOptions`
  with the job's base folder, and lists (`Glob`), opens (`TryOpenRead`) and writes (`TryWriteAllText`) every file of
  the job through them
- *Contract*: see *FileScope* and *JobFileAccess Design*
- *Constraints*: A refusal is a `PathFault`, which `JobFileAccess` maps to a `GenerationErrorKind`; no FileScope
  message text reaches a judged message, except the syntax message of an invalid glob pattern.

**PathResolver**: Path services from the Paths subsystem.

- *Type*: In-process .NET API (`PathResolver` is public with internal members `Combine`, `IsInvalidPathException`
  and `SortPaths`)
- *Role*: Consumer — `JobFileAccess` expands the patterns and the output path, resolves the output path, and sorts the
  resolved files
- *Contract*: see *PathResolver Design*
- *Constraints*: Every problem of a path a user wrote is an `InvalidOperationException`, which `JobFileAccess`
  reports as an `InvalidPattern` or `OutputFailed` error.

**YamlDotNet**: OTS YAML parsing library.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — used by `YamlDictionaryLoader` to parse YAML streams
- *Contract*: `YamlStream`, `YamlMappingNode`, `YamlScalarNode` and `YamlException` from YamlDotNet.
- *Constraints*: See *YamlDotNet Integration Design*.

### Design

`DictionaryGenerator.Generate` runs every job in order, continuing after a failed job, and drives the pipeline of
each job (`GenerateJob`) in five steps:

1. Check the judged input patterns against the never list (`JobFileAccess.CheckPatterns`), then open the job's scopes
   (`JobFileAccess.Open`) and resolve its input patterns against its base directory (`ResolveInputs`). A pattern
   without a wildcard names one file and is only resolved as text; a wildcard pattern (`*`, `**`, `?` or `[...]`,
   matched ignoring letter case) is listed through the scope that serves it, must match at least one file, and fails
   the job on a refused or unreadable entry. A judged pattern (every pattern of a configuration-table job, or a
   relative pattern that a configuration `root` key moves) is untrusted content served by the scope from the caller's
   options; any other pattern is served by the trusted scope.
2. Load each resolved file as the selected kind (`job.Options.Kind`) with `YamlDictionaryLoader`. Each file is read
   through the scope that serves it (`JobFileAccess.Read`; a judged file is decided on the opened handle and limited
   to 16 MiB; a refused file fails the job, it is never skipped) and the loader parses the bytes that were read.
3. Call `ConflictDetector.Detect(approved, deprecated)` to apply the shared conflict rule within the job; report
   each conflict and stop if any are found.
4. Call `MarkdownFormatter.Format` (approved terms) or `MarkdownFormatter.FormatDeprecated` (deprecated terms)
   with `job.Options`, using only entries from the job's own input files.
5. Return the Markdown in the `JobResult`, and, when the job has an output file, write it with `JobFileAccess.Write`:
   a judged output is checked against the never list before anything is created, and the file is written atomically
   with missing folders created.

Each failure becomes a `GenerationError` with a `GenerationErrorKind` and the job's label; the FileScope faults are
mapped to `FileAccessDenied`, `InvalidPattern`, `InputNotFound`, `ReadFailed` or `OutputFailed` in one place
(`JobFileAccess`). A judged path is named in its messages as written,
never by its absolute host path. When any configuration-table job (a job with an index) failed, a run-level
`JobsFailed` summary `{failed table jobs} of {table jobs} table jobs failed.` follows the job errors; a caller-built
job without an index is not counted in either number (see *DictionaryGenerator Design* for the full mapping).

Messages about paths fall into two classes:

- **Judged paths** (every path of a configuration-table job, and a relative path that a configuration `root` key
  moves) are named as written, never by their absolute host path. This holds for every message class: a denied or
  never-list input or output, an input that is not found, invalid YAML in an input, a conflict between two inputs, an
  input that cannot be read, and an output that cannot be written. A literal input is shown as the pattern was
  written, a glob match relative to the job's base directory (in full when the pattern itself is absolute), and an
  output as written. `JobFileAccess` builds each refusal text from the written path, and the generator replaces each
  judged full path in loader and conflict messages by its shown text (`Redact`, matching by the host letter-case
  rule).
- **Trusted paths** (the paths of a job a caller built for its own paths) keep their full paths in every message,
  because the caller already knows them.

```mermaid
flowchart LR
    JOB[TableJob] --> RES[Resolve inputs]
    RES --> LOAD[YamlDictionaryLoader]
    LOAD --> CON[ConflictDetector]
    CON --> FMT[MarkdownFormatter]
    FMT --> OUT[JobResult and optional output file]
```

#### Column widths

`MarkdownOptions.ColumnWidths` holds one positive weight per table column, or `null`. Without widths the separator
is the fixed `| :--- | :--- |` row, so default output is unchanged. With widths, each column gets
`max(3, round_half_up(weight * 100 / total))` dashes after the `:` alignment marker (see *MarkdownFormatter
Design*). A deprecated table always takes 3 weights (term, use, where). When at least one entry has a `where` value,
all three columns are shown and all three weights are used; otherwise the Where column is dropped and the first two
weights are rescaled over their own total (for example `20,30,50` gives 20, 30 and 50 dashes with the Where column and
40 and 60 without it). Zero or negative widths are rejected with `ArgumentException` (by `TableJob.Create` for a job,
and by `MarkdownFormatter` for a direct caller); bullet output ignores the widths.

#### Rich entries and deprecated terms

An approved-term entry is a definition string or an object with `definition` (required, non-empty, regardless of
`visible`), `pos`, `variants` (one string or a list of strings) and `visible`. A deprecated-term entry is an object with
a required `use` and an optional `where`. `DeprecatedEntry` and `InputKind` model the deprecated kind and its selection.

#### Supporting types

These public types have no design document of their own; they are modeled as supporting data types of the
Dictionary subsystem. The four result types are immutable, their constructors are internal (only
`DictionaryGenerator` creates them), and they are safe to share between threads.

**GenerationResult** (sealed class): the outcome of `DictionaryGenerator.Generate`.

- `Jobs`: `IReadOnlyList<JobResult>` — one result per job, in the order the jobs were given; every job ran.
- `Errors`: `IReadOnlyList<GenerationError>` — the run-level errors (`NoJobs`, or the `JobsFailed` summary).
- `AllErrors`: `IReadOnlyList<GenerationError>` — the errors of each job in job order, then the run-level errors;
  computed once in the constructor.
- `Succeeded`: `bool` — `true` when there is no run-level error and every job succeeded.
- `ReducedGuarantees`: `bool` — `true` when any job's `ReducedGuarantees` is `true`.
- Invariants: the lists are copies and never null.

**JobResult** (sealed class): the outcome of one job.

- `Job`: `TableJob` — the job that ran.
- `Markdown`: `string?` — the generated Markdown, set whether or not the job has an output file; `null` when the job
  failed.
- `OutputWritten`: `bool` — `true` when the Markdown was written to `Job.OutputFile`; `false` for a job without an
  output file and for a failed job.
- `Errors`: `IReadOnlyList<GenerationError>` — the errors that stopped the job, in the order found; usually one, but a
  `Conflict` failure reports every conflict.
- `Succeeded`: `bool` — `Errors.Count == 0`.
- `ReducedGuarantees`: `bool` — `true` when the job's file access ran with reduced guarantees: the judged scope had no
  race safety, or a judged read, listing or write met a file system that is not known to be local. Only possible when
  the caller's options accept reduced guarantees in a contained mode; also set on a failed job.
- Invariants: `Job` and `Errors` are never null; a failed job has no Markdown and wrote no output.

**GenerationError** (sealed class): one problem of a job or of the run.

- `Kind`: `GenerationErrorKind` — what went wrong; callers branch on it, never on the message text.
- `Message`: `string` — a complete English sentence without any `Error:` or job prefix; never null.
- `JobLabel`: `string?` — the job's `TableJob.Label` (`table job {n} ('{output}')`), or `null` for a job without a
  label and for a run-level error.
- `ToString()` — `Error: {JobLabel}: {Message}`, or `Error: {Message}` without a label; exactly the line the
  `dictionarymark` tool prints.

**GenerationErrorKind** (enum): `NoJobs` and `JobsFailed` (run-level), and `NoInputs`, `InvalidPattern`,
`InputNotFound`, `FileAccessDenied`, `ReadFailed`, `InvalidDictionary`, `Conflict` and `OutputFailed` (job-level).
New values may be added later, so callers treat an unknown value as a generic failure. *DictionaryGenerator Design*
gives the mapping from each failure to its kind.

**DictionaryFormatException** (sealed class, derives from `FormatException`): the single exception for every content
problem of a dictionary file, thrown by `YamlDictionaryLoader`, so a caller tells "the file is wrong" apart from "the
file cannot be read" with one `catch`.

- `FilePath`: `string?` — the full path of the file, when known.
- Constructors: the three standard exception constructors, and `DictionaryFormatException(string? message,
  string? filePath, Exception? innerException = null)`, which the loader uses. For a YAML syntax error the inner
  exception is the parser's exception, so no YamlDotNet type crosses the public API.
- Invariants: immutable after construction.
