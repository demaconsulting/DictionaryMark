### DictionaryGenerator

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`DictionaryGenerator` is the public static entry point of the library for whole generation jobs. `Generate` runs
a list of `TableJob` instances under one set of DemaConsulting.FileScope `ScopeOptions` and returns a
`GenerationResult`; `GenerateJob` runs one job and returns a `JobResult`. For each job it opens the job's file access
(`JobFileAccess`), which resolves the input patterns, reads each file and writes the output through FileScope scopes;
it loads the entries of each file with `YamlDictionaryLoader`, detects conflicts with `ConflictDetector`, formats the
Markdown with `MarkdownFormatter`, and has the Markdown written to the job's output file when the job has one. The
paths that a job judges (every path of a configuration-table job, and the relative paths that a configuration `root`
key moves) are decided by a scope built from the caller's options; the other paths go through a trusted scope.

Expected failures are data, not exceptions: every problem of a job is returned as a `GenerationError` with a
`GenerationErrorKind`, a failing job never stops the jobs that follow it, and a failed job writes no output file.
The generator never writes to the console and has no dependency on the tool's `Context`; the caller decides how
the result is shown.

#### Data Model

N/A - static class with no instance state. The unit returns the public, immutable result types
`GenerationResult`, `JobResult`, `GenerationError` and `GenerationErrorKind`, which are documented as supporting types
of the Dictionary subsystem (see *Dictionary Design*, *Supporting types*). Their constructors are internal, so only the
generator creates them. How the generator fills them:

- `GenerationResult.Jobs` holds one `JobResult` per job, in the order the jobs were given; `GenerationResult.Errors`
  holds the run-level errors (`NoJobs`, or the `JobsFailed` summary).
- `JobResult.Markdown` is set whether or not the job has an output file, and is `null` when the job failed;
  `JobResult.OutputWritten` is `true` only when the Markdown was written to `Job.OutputFile`; `JobResult.Errors` holds
  the errors that stopped the job (usually one, but a `Conflict` failure reports every conflict);
  `JobResult.ReducedGuarantees` is the job's `JobFileAccess.ReducedGuarantees` after its last step, so it is also set
  on a failed job and is always false when the job's file access could not be opened.
- `GenerationResult.ReducedGuarantees` is true when any `JobResult.ReducedGuarantees` is true, so a caller can tell at
  once whether a run needs a warning.
- `GenerationError.JobLabel` is the job's `TableJob.Label`, or `null` for a job without a label and for a run-level
  error.

**JobRun** *(private nested class)*: The job being run and the list of its errors; `Report(kind, text)` adds a
`GenerationError` labeled with the job's label, so every step (and `JobFileAccess`, which receives `Report` as its
reporting callback) reports its errors the same way. Its `ReducedGuarantees` is set from the job's file access after
the job's steps, and `GenerateJob` passes it to the `JobResult`.

#### Key Methods

**Generate**: Runs every job and returns the outcome of each.

- *Parameters*: `IReadOnlyList<TableJob> jobs` — the jobs, for example from `TableJob.FromConfigFile`;
  `ScopeOptions fileAccess` — the FileScope options that decide the judged paths of every job
  (`new ScopeOptions { BaseDirectory = folder }`, the `LinkMode.Follow` mode, applies only the never-list refusals;
  `LinkMode.Within` or `LinkMode.Block` with `Roots` confines them).
- *Returns*: `GenerationResult`.
- *Preconditions*: `jobs` and `fileAccess` are not null; `jobs` contains no null element.
- *Postconditions*: Every job has run, in order, even after an earlier job failed. An empty job list gives the
  run-level error `NoJobs` (`No input files found matching the specified patterns.`). When at least one
  configuration-table job (a job with an `Index`) failed, the run-level error `JobsFailed`
  (`{failed table jobs} of {table jobs} table jobs failed.`) follows the job errors. Both numbers count table jobs
  only: a caller-built job without an index (a trusted job) is never counted, and its failure alone adds no summary.
  The DictionaryMark tool never mixes the two kinds in one run, so its output is the same either way.

**GenerateJob**: Runs one job.

- *Parameters*: `TableJob job`; `ScopeOptions fileAccess`.
- *Returns*: `JobResult` — the Markdown, or the errors that stopped the job.
- *Preconditions*: Arguments are not null.
- *Postconditions*: Either the job succeeded (`Markdown` set; the output file written when the job has one), or it
  failed at its first problem with at least one error and no output file was created or changed.

How `fileAccess` is applied: for each job `JobFileAccess` creates one scope from the options with `BaseDirectory`
replaced by the job's base directory (the roots are first resolved against the base folder of the options) and
disposes it when the job ends; it decides every judged path, which is handed to it as written. In `LinkMode.Follow`
links are followed and no roots apply; in `LinkMode.Within` every judged path must lie under a root and a link may
only lead to a root; in `LinkMode.Block` no link is followed below a root. The contained modes also refuse a file with
more than one hard link (unless `AllowHardLinks`), a file system that is not known to be local, another mounted file
system inside a root and a Windows 8.3 short name in the written path. With `AcceptReducedGuarantees` a file system
that is not known to be local is accepted and reported in `JobResult.ReducedGuarantees`; another mounted file system is
refused even then, so the caller adds the mounted folder itself to `Roots`. Paths the job does not judge go through a
trusted scope (FileScope's `Scope.Trusted` semantics: follow mode, no roots, no locality checks); `ReadOnly` and
`Durability` apply to both scopes (see *JobFileAccess Design*).

Processing steps (private `RunJob`, and `RunSteps` once the file access is open; each stops at the first problem and
`RunJob` then copies `JobFileAccess.ReducedGuarantees` into the `JobRun`):

1. For a job with judged paths (`job.HasJudgedPaths`), check each judged input pattern against the never list before
   any scope is opened or any folder is listed (`JobFileAccess.CheckPatterns`).
2. Open the job's file access (`JobFileAccess.Open`, disposed when the job ends) and resolve the input patterns
   (`ResolveInputs`): every wildcard pattern must match at least one file, a refused match fails the job, and the files
   come back in the stable order of `PathResolver.SortPaths`, each once by the host letter-case rule. An empty list
   fails the job with `NoInputs`.
3. Load the entries of the selected kind (`job.Options.Kind`) with `LoadFiles`: each file is read with
   `JobFileAccess.Read` (a judged file decided on the opened handle and limited to 16 MiB) and the loader parses the
   bytes that were read (`YamlDictionaryLoader.Load(fullPath, content)` or `LoadDeprecated(fullPath, content)`), so the
   source of every entry is the file's full path.
4. Call `ConflictDetector.Detect(approved, deprecated)` for this job's entries; report each conflict (redacted with
   `Redact`) and stop if any are found. Different jobs may use different or overlapping dictionaries.
5. Format with `MarkdownFormatter.Format` (approved terms) or `FormatDeprecated` (deprecated terms) with
   `job.Options` (already merged by `TableJob`, including the `Not used` deprecated term header and the column
   widths), using only entries whose `Source` is one of the job's own input files (compared with
   `PathIdentity.Comparer`).
6. Without an output file, return the Markdown. Otherwise write it with `JobFileAccess.Write`, which checks a judged
   output against the never list before anything is created and writes the file atomically, creating missing folders.
   The base directory may be a root folder, the configuration file's folder, or a folder the caller chose; the
   generator does not distinguish them.

**LoadFiles** *(private)*: Reads and parses each input file in order through the job's file access; the first file
that cannot be read or parsed fails the job, so a denied match is never skipped. A `DictionaryFormatException` is an
`InvalidDictionary` error `Invalid YAML in file '{shown}': {message}`, with the message redacted; the loader's message
names the file too (for a syntax error `File '{file}' is not valid YAML at line {L}, column {C}: ...`), so a judged
file is named as written there as well.

**Redact** *(internal)*: Replaces each full path of a judged file in a message by its shown text
(`JobFileAccess.Shown`), longest path first and paths of equal length in ordinal order, so a path that prefixes another
cannot garble it and the result never depends on map order. Paths are matched by the host letter-case rule
(`PathIdentity.Comparison`: ignoring case on Windows and macOS, exactly elsewhere), so two judged files that differ only
in letter case on a case-sensitive file system are each replaced by their own text. An internal overload takes the
`StringComparison`, so that a test can prove the case-sensitive rule on any host. It is applied to the
`DictionaryFormatException` messages (which quote the full path of the file) and to each conflict string (which names
two files by full path).

#### Error Handling

`Generate` and `GenerateJob` throw only for programming errors: `ArgumentNullException` for a null argument, and
`ArgumentException` when `jobs` contains a null job. Every expected failure is reported to the job's `JobRun`, by the
generator or by `JobFileAccess`; there is no catch-all for unexpected exceptions. The job stops at its first problem,
and `Generate` continues with the next job, so one run reports the failures of every job.

Mapping of failures to error kinds (messages shown without the label; `JobFileAccess` reports every file failure):

| Failure | Kind | Message |
| :--- | :--- | :--- |
| No jobs given to `Generate` (run-level) | `NoJobs` | `No input files found matching the specified patterns.` |
| A judged pattern breaks a never-list rule | `InvalidPattern` | `Failed to resolve input pattern '{p}': The path ...` |
| Glob syntax FileScope rejects | `InvalidPattern` | `Invalid input pattern: {message}` |
| Undefined or empty `${VAR}` in a pattern | `InvalidPattern` | the `PathResolver` message |
| Wildcard pattern without a match | `InputNotFound` | `Input pattern '{p}' matched no files.` |
| Literal input not found | `InputNotFound` | `Input file '{file}' was not found.` |
| A folder met by a glob cannot be read | `ReadFailed` | `Failed to resolve input pattern '{p}': the folder ...` |
| Patterns resolve to no files | `NoInputs` | `No input files found matching the specified patterns.` |
| Scope options cannot be applied | `FileAccessDenied` | `file-access-denied: The file-access settings cannot ...` |
| Scope denies a judged input, match or output | `FileAccessDenied` | `file-access-denied: The file '{f}' was ...` |
| Not a regular file, too large, or cannot be read | `ReadFailed` | `Failed to read file '{file}': {sentence}` |
| `DictionaryFormatException` from the loader | `InvalidDictionary` | `Invalid YAML in file '{file}': {message}` |
| Two inputs define a term differently (one per conflict) | `Conflict` | the `ConflictDetector` message |
| Undefined variable, malformed or overlong output path | `OutputFailed` | the `PathResolver` message |
| Output refused (never list or scope) or write failed | `OutputFailed` | `Failed to write output file '{file}': ...` |
| A table job failed; counts table jobs only (run-level) | `JobsFailed` | `{failed} of {total} table jobs failed.` |

The exact denial reasons and the fault mapping are listed in *JobFileAccess Design*.

Every message about a judged path names the path as written, never its absolute host path: a literal input as the
pattern was written, a glob match or a refused folder relative to the job's base directory (in full when the pattern
itself is absolute), an output as written, and a never-list pattern as written rather than expanded and rooted.
Messages about trusted paths keep their full paths, exactly as before the library existed. For a configuration-table
job, `GenerationError.ToString()` prefixes the label, for example
`Error: table job 2 ('docs/deprecated.md'): Input pattern 'x/*.yaml' matched no files.`

#### Dependencies

- **TableJob** — Configuration subsystem; one job's inputs, output, base directory, trust model, label and options.
- **GenerationResult**, **JobResult**, **GenerationError**, **GenerationErrorKind** — Dictionary subsystem supporting
  types; the results and errors the generator returns.
- **JobFileAccess** — Dictionary subsystem unit (internal); checks the judged patterns, resolves the inputs, reads each
  file and writes the output of one job through FileScope scopes.
- **YamlDictionaryLoader** — Dictionary subsystem unit; loads the entries of each file.
- **ConflictDetector** — Dictionary subsystem unit; detects term conflicts across the loaded entries.
- **MarkdownFormatter** — Dictionary subsystem unit; formats the entries as a Markdown string.
- **FileScope** — runtime OTS item; `ScopeOptions` and `LinkMode` in the public signatures, and `PathIdentity` for the
  host letter-case rule (see *FileScope*).

#### Callers

- **Library callers** — any caller of the public API runs jobs with `Generate` or `GenerateJob`.
- **Program.RunToolLogic** (DictionaryMark tool) — calls `DictionaryGenerator.Generate(context.Jobs,
  context.FileAccess)` when the tool has jobs, then prints the result (see *Program Design*).
