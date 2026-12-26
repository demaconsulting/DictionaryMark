## Dictionary

![Dictionary Subsystem Structure](DictionaryView.svg)

### Overview

The Dictionary subsystem (namespace `DemaConsulting.DictionaryMark.Dictionary`) loads, validates, and formats
dictionary entries and runs whole generation jobs. It contains four processing units: `DictionaryGenerator` (job
runner and main entry point of the library), `YamlDictionaryLoader` (YAML file reader), `ConflictDetector`
(cross-file conflict validator), and `MarkdownFormatter` (Markdown renderer). All four are public static classes.

It also defines these public supporting types:

- Data: `DictionaryEntry` (immutable approved term with definition, part of speech, variants, visibility and
  source), `DeprecatedEntry` (deprecated term with replacement), `MarkdownOptions` (formatter options with
  init-only properties), and the enums `OutputFormat`, `InputKind` and `SortOrder`.
- Results: `GenerationResult`, `JobResult`, `GenerationError` and the enum `GenerationErrorKind`, the outcome of
  generation returned as data (see *DictionaryGenerator Design*).
- Errors: `DictionaryFormatException`, the single exception for an invalid dictionary file (see
  *YamlDictionaryLoader Design*).

The boundary spans everything from resolving the input paths of a job through writing or returning the final
Markdown. The subsystem never writes to the console: it returns the Markdown and the errors to its caller.

### Interfaces

**DictionaryGenerator.Generate** and **DictionaryGenerator.GenerateJob**: The entry points for whole jobs.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers (and the DictionaryMark tool's `Program`) run jobs
- *Contract*: `Generate(IReadOnlyList<TableJob> jobs, FileAccessPolicy fileAccess)` runs every job in order and
  returns a `GenerationResult`; `GenerateJob(TableJob job, FileAccessPolicy fileAccess)` runs one job and returns
  a `JobResult`. Each job returns its Markdown (and writes it to its output file when it has one, creating missing
  parent folders), or stops at its first problem and returns its errors; the remaining jobs still run.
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
  `UnauthorizedAccessException` when a file cannot be read; YamlDotNet exceptions never escape.

**OutputFormat**, **SortOrder**, **InputKind** and **MarkdownOptions**: Formatting types.

- *Type*: In-process .NET public API
- *Role*: Provider — used by the Configuration subsystem (`FormattingSettings`, `TableJob.Options`) and by
  library callers
- *Contract*: `OutputFormat` is `Bullets` (default) or `Table`; `SortOrder` is `FileOrder` (default) or
  `Alphabetical`; `InputKind` is `Terms` (default) or `Deprecated`; `MarkdownOptions` holds the effective
  formatting of one job, including `ColumnWidths`.
- *Constraints*: Immutable after initialization; `MarkdownOptions.ColumnWidths` keeps a read-only copy of the list it
  is given.

**TableJob**: One generation job from the Configuration subsystem.

- *Type*: In-process .NET public API
- *Role*: Consumer — `DictionaryGenerator` runs each job
- *Contract*: Uses `InputPatterns`, `OutputFile`, `BaseDirectory`, `BaseDirectoryText`, `ConfigDirectory`,
  `Label`, `Options`, `HasJudgedPaths` and `IsJudged`.
- *Constraints*: N/A

**FileAccessPolicy** and **FileReferenceResolver**: The file-access engine from the Files subsystem.

- *Type*: In-process .NET API (the policy is public; the resolver is internal)
- *Role*: Consumer — `DictionaryGenerator` reads the judged input files and checks the judged output path through
  one resolver per job, configured with the caller's policy
- *Contract*: `Resolve(path)` returns the approved bytes or `null`; `CheckOutputPath(path)` returns when the output
  may be written; `CheckPatternText(text)` checks a pattern against the never list; all three throw the internal
  `FileReferenceException` (see *FileReferenceResolver Design*)
- *Constraints*: The resolver's base directory is `TableJob.ConfigDirectory` (else `TableJob.BaseDirectory`).

**PathResolver** and **GlobMatcher**: Path services from the Paths subsystem.

- *Type*: In-process .NET API (`PathResolver` is public with internal members `Combine` and
  `IsInvalidPathException`; `GlobMatcher` is internal)
- *Role*: Consumer — `DictionaryGenerator` expands and roots the patterns and the output path, and resolves the
  trusted patterns and the judged wildcard patterns to files
- *Contract*: see *PathResolver Design* and *GlobMatcher Design*
- *Constraints*: `GlobMatcher.Resolve` throws `InvalidOperationException` when a pattern matches nothing, a literal
  path does not exist, or a variable is undefined.

**YamlDotNet**: OTS YAML parsing library.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — used by `YamlDictionaryLoader` to parse YAML streams
- *Contract*: `YamlStream`, `YamlMappingNode`, `YamlScalarNode` and `YamlException` from YamlDotNet.
- *Constraints*: See *YamlDotNet Integration Design*.

### Design

`DictionaryGenerator.Generate` runs every job in order, continuing after a failed job, and drives the pipeline of
each job (`GenerateJob`) in five steps:

1. Resolve the job's input patterns against its base directory. A trusted pattern goes to `GlobMatcher.Resolve`
   (strict: `${VAR}` expansion, every pattern must match, literal paths must exist). A judged pattern (every
   pattern of a configuration-table job, or a relative pattern that a configuration `root` key moves) is untrusted
   content: it is first checked against the never list, a literal pattern is only expanded, rooted and normalized
   as text and is never looked up, and only its wildcard patterns are listed by `GlobMatcher.Resolve`.
2. Load each resolved file as the selected kind (`job.Options.Kind`) with `YamlDictionaryLoader`. Each judged file
   is first read through the job's `FileReferenceResolver` (judged by the file-access policy; a refused match fails
   the job, it is never skipped) and the loader parses the bytes the resolver returned.
3. Call `ConflictDetector.Detect(approved, deprecated)` to apply the shared conflict rule within the job; report
   each conflict and stop if any are found.
4. Call `MarkdownFormatter.Format` (approved terms) or `MarkdownFormatter.FormatDeprecated` (deprecated terms)
   with `job.Options`, using only entries from the job's own input files.
5. Return the Markdown in the `JobResult`, and, when the job has an output file, check a judged output with
   `CheckOutputPath` before anything is created, create the missing parent folders and write the file.

Each failure becomes a `GenerationError` with a `GenerationErrorKind` and the job's label; the internal
`FileReferenceException` failure kinds of the Files subsystem are mapped to `FileAccessDenied`, `InvalidPattern`,
`ReadFailed` or `OutputFailed` in one place (`DescribeRefusal`). A judged path is named in its messages as written,
never by its absolute host path. When any job failed and the jobs came from configuration tables, a run-level
`JobsFailed` summary `{failed} of {total} table jobs failed.` follows the job errors (see *DictionaryGenerator
Design* for the full mapping).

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
Design*).

#### Rich entries and deprecated terms

An approved-term entry is a definition string or an object with `definition` (required, non-empty, regardless of
`visible`), `pos`, `variants` and `visible`. A deprecated-term entry is an object with a required `use` and an
optional `where`. `DeprecatedEntry` and `InputKind` model the deprecated kind and its selection.
