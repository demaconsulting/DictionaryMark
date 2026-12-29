## Dictionary

![Dictionary Subsystem Structure](DictionaryView.svg)

### Overview

The Dictionary subsystem handles loading, validating, and formatting dictionary entries. It contains
four processing units: `DictionaryGenerator` (pipeline orchestrator), `YamlDictionaryLoader` (YAML
file reader), `ConflictDetector` (cross-file conflict validator), and `MarkdownFormatter` (output
renderer). It also defines six supporting value types: `DictionaryEntry` (immutable approved term
with definition, part of speech, variants, visibility and source), `DeprecatedEntry` (deprecated
term with replacement), `MarkdownOptions` (formatter options bag), `OutputFormat` (output format
enum), `InputKind` (terms or deprecated enum), and `SortOrder` (sort order enum). The boundary spans
everything from resolving input file paths through formatting the final Markdown string.

### Interfaces

**DictionaryGenerator.Generate**: The single public entry point for dictionary generation.

- *Type*: In-process .NET public API
- *Role*: Provider — the tool's `Program` and library callers invoke this to run the full pipeline
- *Contract*: `Generate(jobs, fileAccess, configFilePath, jobCompleted)` runs every job; each job writes its
  output to its output file and returns the Markdown, or returns its errors and stops on its first error; the
  remaining jobs still run. Returns a `GenerationResult` and passes each `JobResult` to `jobCompleted` as the job
  finishes; nothing is written to the console. Every error and warning is also a structured `GenerationProblem`
  (`JobResult.Problems`, `GenerationResult.Problems`) with a stable code, whose message is the string of `Errors`.
- *Constraints*: A job that fails produces no output.

**OutputFormat**: Enum defining the available output formats.

- *Type*: In-process .NET public API
- *Role*: Provider — shared with the tool's Cli subsystem as the type of `context.Format`
- *Contract*: Values `Bullets` (default) and `Table`.
- *Constraints*: N/A

**SortOrder**: Enum defining the available sort orders.

- *Type*: In-process .NET public API
- *Role*: Provider — shared with the tool's Cli subsystem as the type of `context.SortBy`
- *Contract*: Values `FileOrder` (default) and `Alphabetical`.
- *Constraints*: N/A

**FileAccessOptions**: The file access of the run, from the Files subsystem.

- *Type*: In-process .NET public API
- *Role*: Consumer — `DictionaryGenerator` hands its policy to each job's resolver
- *Contract*: see *FileAccessPolicy Design*.
- *Constraints*: N/A

**TableJob**: One generation job, a unit of the library.

- *Type*: In-process .NET API
- *Role*: Consumer — `DictionaryGenerator` runs each job
- *Contract*: Uses `InputPatterns`, `OutputFile`, `BaseDirectory`, `Label` and `Options`.
- *Constraints*: N/A

**PathResolver.ResolvePath**: Literal path resolution from the Utilities subsystem.

- *Type*: In-process .NET API
- *Role*: Consumer — `DictionaryGenerator` resolves each job's output path against its base
  directory
- *Contract*: Returns the normalized full path after `${VAR}` expansion; throws
  `InvalidOperationException` for an undefined variable.
- *Constraints*: N/A

**GlobMatcher.Resolve**: Strict file pattern resolution from the Utilities subsystem.

- *Type*: In-process .NET public API
- *Role*: Consumer — `DictionaryGenerator` calls this to resolve every trusted pattern and the judged wildcard patterns
  to file paths
- *Contract*: `Resolve(IEnumerable<string> patterns, string baseDirectory)` returns a sorted,
  deduplicated list of absolute file paths after expanding `${VAR}` references and rooting relative
  patterns at the base directory.
- *Constraints*: Throws `ArgumentException` on empty patterns and `InvalidOperationException` when a
  pattern matches nothing, a literal path does not exist, or a variable is undefined.

**FileReferenceResolver**: The file-access engine from the Files subsystem.

- *Type*: In-process .NET API
- *Role*: Consumer — `DictionaryGenerator` reads the judged input files (of a configuration-table job, or moved by the
  configuration `root` key) and checks the judged output path through one resolver per job
- *Contract*: `Resolve(path)` returns the approved bytes or `null`; `CheckOutputPath(path)` returns when the output
  may be written; both throw `FileReferenceException` (see *FileReferenceResolver Design*)
- *Constraints*: The resolver's base directory is the configuration file's folder; the policy of the run's
  `FileAccessOptions` is its policy.

**SharpYaml**: OTS YAML parsing library.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — used by `YamlDictionaryLoader` to parse YAML text
- *Contract*: `YamlSerializer.Deserialize<YamlElement>`, `YamlMapping`, `YamlSequence`, `YamlValue`, the parsing events
  of `Parser.CreateParser`, and `YamlException`, from the `SharpYaml`, `SharpYaml.Model` and `SharpYaml.Events`
  namespaces.
- *Constraints*: See *SharpYaml Integration Design*.

### Design

`DictionaryGenerator.Generate` runs every job in order, continuing after a failed
job, and drives the pipeline of each job (`GenerateJob`) in five steps:

1. Resolve the job's input patterns against its base directory. A trusted pattern (every pattern of a command-line
   job, except the relative ones a configuration `root` key moves) goes to
   `GlobMatcher.Resolve` (strict: `${VAR}` expansion, every pattern must match,
   literal paths must exist). A judged pattern (a configuration-table pattern, or a relative command-line pattern moved
   by the configuration `root` key) is untrusted content: a literal
   pattern (no wildcard after `${VAR}` expansion) is only expanded, rooted and normalized as text and
   is never looked up, because its file is read through the resolver in step 2, which applies the
   policy before it looks for the file; only its wildcard patterns go to `GlobMatcher.Resolve`. Return
   early on `ArgumentException` or `InvalidOperationException`, or when no files are found.
2. Load each resolved file: input files as the selected kind (`job.Options.Kind`, approved terms via
   `YamlDictionaryLoader.Load` or deprecated terms via `LoadDeprecated`); return early on `IOException` or
   `InvalidOperationException`. Each judged literal input and each judged match is first read
   through the job's `FileReferenceResolver` (every such file is judged by the file-access policy; a refused match fails
   the job, it is never skipped; a literal input that does not exist is reported as not found) and the loader parses
   the bytes the resolver returned.
3. Call `ConflictDetector.Detect(approved, deprecated)` to apply the shared conflict rule within the
   job; report each conflict and return early if any are found. Different jobs may use different or
   overlapping dictionaries.
4. Call `MarkdownFormatter.Format` (approved terms) or `MarkdownFormatter.FormatDeprecated`
   (deprecated terms) with `job.Options`, using only entries from the primary input files, to
   produce the Markdown string. When `job.Options.ColumnWidths` is set, table separators are sized
   in proportion to the widths.
5. Write the string to the job's output file — rooted at the job's base directory as text and checked, before
   normalization, with `CheckOutputPath` for a judged output (a configuration-table output, or a relative command-line
   output moved by the configuration `root` key) before anything is created, then normalized
   with `PathResolver.ResolvePath`, creating missing parent directories — and return it as the job's Markdown (a job
   without an output file only returns it); on `IOException` or `UnauthorizedAccessException` during file write,
   report the error and return.

Every job error is added to the job's result, prefixed with the job label (`table job {n} ('{output}')`) for
configuration jobs. A judged path is named in its messages as written, never by its absolute path: a literal input as
the pattern was written, a glob match relative to the job's base directory with `/` separators (in full when the pattern
itself is absolute), an output as written, and a never-list pattern as written rather than expanded and rooted.
`ResolveInputs` therefore returns a map from each judged file's full path to the text shown for it (the first judged
pattern that reaches a file wins; each judged glob is resolved on its own so its matches can be attributed),
`DescribeRefusal` rebuilds a `FileReferenceException` around the written text (keeping the kind, the rule and the policy
name) so the wording and the `file-access-denied` keyword are unchanged, and a private `Redact` replaces the full path
of a judged file in the YAML-loader, conflict and input/output exception messages (longest path first). Text that names
other paths (for example a missing parent folder in an operating-system message) is not rewritten. Trusted command-line
paths never reach this code and keep their full paths. When the jobs come from configuration tables and any failed, a
final `Error: {failed} of {total} table jobs failed.` is reported. A file-access refusal of a policy reads
`file-access-denied: {message} Allow the file in the file-access policy, or reference a file it allows.`; any other
refusal of a judged path (a never-list path, a non-regular file, an input over 16 MiB) reads
`Failed to read file '{file}': {message}` or `Failed to write output file '{file}': {message}`.

#### Column widths

`MarkdownOptions.ColumnWidths` holds one positive weight per table column, or `null`. Without
widths the separator is the fixed `| :--- | :--- |` row, so default output is unchanged. With
widths, each column gets `max(3, round_half_up(weight * 100 / total))` dashes after the `:`
alignment marker (see *MarkdownFormatter Design*).

#### Rich entries and deprecated terms

An approved-term entry is a definition string or an object with `definition` (required, non-empty,
regardless of `visible`), `pos`, `variants` and `visible`. A deprecated-term entry is an object with
a required `use` and an optional `where`. `DeprecatedEntry` and `InputKind` model the deprecated
kind and the `--kind` selection.
