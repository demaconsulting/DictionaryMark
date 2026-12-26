### DictionaryGenerator

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`DictionaryGenerator` is the public static entry point of the library for whole generation jobs. `Generate` runs
a list of `TableJob` instances under one `FileAccessPolicy` and returns a `GenerationResult`; `GenerateJob` runs
one job and returns a `JobResult`. For each job it resolves the input paths (using `GlobMatcher` for the trusted
patterns and the judged wildcard patterns), loads the entries of each file with `YamlDictionaryLoader`, detects
conflicts with `ConflictDetector`, formats the Markdown with `MarkdownFormatter`, and writes it to the job's
output file when the job has one, creating missing parent folders itself. The paths that a job judges (every path
of a configuration-table job, and the relative paths that a configuration `root` key moves) are read and checked
through one `FileReferenceResolver` per job, which asks the policy.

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
  the errors that stopped the job (usually one, but a `Conflict` failure reports every conflict).
- `GenerationError.JobLabel` is the job's `TableJob.Label`, or `null` for a job without a label and for a run-level
  error.

**JobRun** *(private nested class)*: The job being run and the list of its errors; `Report(kind, text)` adds a
`GenerationError` labeled with the job's label, so every step reports its errors the same way.

**InvalidPatternException** *(private nested class)*: Derives from `InvalidOperationException`; marks an undefined
or empty environment variable in an input pattern so that it is reported as `InvalidPattern` rather than as a
missing input. It never leaves the generator.

#### Key Methods

**Generate**: Runs every job and returns the outcome of each.

- *Parameters*: `IReadOnlyList<TableJob> jobs` — the jobs, for example from `TableJob.FromConfigFile`;
  `FileAccessPolicy fileAccess` — the policy that judges the judged paths (`FileAccessPolicy.AllowAll` applies
  only the never-list refusals).
- *Returns*: `GenerationResult`.
- *Preconditions*: `jobs` and `fileAccess` are not null; `jobs` contains no null element.
- *Postconditions*: Every job has run, in order, even after an earlier job failed. An empty job list gives the
  run-level error `NoJobs` (`No input files found matching the specified patterns.`). When at least one
  configuration-table job (a job with an `Index`) failed, the run-level error `JobsFailed`
  (`{failed table jobs} of {table jobs} table jobs failed.`) follows the job errors. Both numbers count table jobs
  only: a caller-built job without an index (a trusted job) is never counted, and its failure alone adds no summary.
  The DictionaryMark tool never mixes the two kinds in one run, so its output is the same either way.

**GenerateJob**: Runs one job.

- *Parameters*: `TableJob job`; `FileAccessPolicy fileAccess`.
- *Returns*: `JobResult` — the Markdown, or the errors that stopped the job.
- *Preconditions*: Arguments are not null.
- *Postconditions*: Either the job succeeded (`Markdown` set; the output file written when the job has one), or it
  failed at its first problem with at least one error and no output file was created or changed.

**GenerateJob(job, fileAccess, hooks)** *(internal)*: The test seam behind the public `GenerateJob`, which calls it
with `null` hooks; production code never supplies hooks.

- *Parameters*: `TableJob job`; `FileAccessPolicy fileAccess`; `FileOpenHooks? hooks` — the internal seams around
  each judged open of the Files subsystem (see *FileReferenceResolver Design*).
- *Returns*: `JobResult`, exactly as the public overload.
- *Postconditions*: The hooks are passed to the job's `FileReferenceResolver` (`new FileReferenceResolver(options,
  hooks)`), so they act only on judged inputs; a fully trusted job has no resolver and ignores them. This lets the
  test projects prove deterministically, without timing, that the bytes the policy approved on the open handle are
  the bytes that are parsed, even when the file is changed by name after the open. It is reachable only through
  `InternalsVisibleTo` of the library's own test project.

Processing steps (private `RunJob`, which stops at the first problem):

1. For a job with judged paths (`job.HasJudgedPaths`), check each judged input pattern against the never list before
   anything is listed (`CheckPatterns`).
2. Resolve the input patterns (`ResolveInputs`), which returns the files and a map from each file a judged pattern
   named to the text shown for it in messages. An empty list fails the job with `NoInputs`.
3. For a job with judged paths, create one `FileReferenceResolver` with `BaseDirectory` = `job.ConfigDirectory`
   (else `job.BaseDirectory`) and `FileAccess` = `fileAccess`. The configuration file's folder is the trusted
   origin, never the configuration `root` key, so a configuration file cannot move its own trusted origin. A fully
   trusted job gets no resolver and is not judged.
4. Load the entries of the selected kind (`job.Options.Kind`) with `LoadFiles`: each judged file is read with
   `resolver.Resolve(file)` (every judged file is judged; a refused match fails the job, it is never skipped) and the
   loader parses the bytes the resolver returned (`YamlDictionaryLoader.Load(file, content)` or
   `LoadDeprecated(file, content)`); any other file is read by name (`Load(file)` or `LoadDeprecated(file)`).
5. Call `ConflictDetector.Detect(approved, deprecated)` for this job's entries; report each conflict and stop if any
   are found. Different jobs may use different or overlapping dictionaries.
6. Format with `MarkdownFormatter.Format` (approved terms) or `FormatDeprecated` (deprecated terms) with
   `job.Options` (already merged by `TableJob`, including the `Not used` deprecated term header and the column
   widths), using only entries from the job's own input files.
7. Without an output file, return the Markdown. Otherwise write it with `WriteOutputFile`.

**WriteOutputFile** *(private)*: Expands and roots the output path as text with
`PathResolver.Combine(job.OutputFile, job.BaseDirectoryText, "output path")` and normalizes it with
`PathResolver.ResolvePath(job.OutputFile, job.BaseDirectoryText, "output path")`. When the job has a resolver and
the output is judged (`job.IsJudged` of the expanded output path), it checks the text (not the normalized path)
with `resolver.CheckOutputPath(pathText)` before anything is created, because normalization can hide a never-list
path (on Linux and macOS a leading `//` collapses to `/`). It then creates the missing parent folders of the
normalized path with `Directory.CreateDirectory` and writes the file with `File.WriteAllText`. The base directory
may be a root folder, the configuration file's folder, or a folder the caller chose; the generator does not
distinguish them.

**ResolveInputs** *(private)*: Resolves a job's input patterns to the sorted (`PathResolver.SortPaths`: case-insensitive
ordinal order, exact ordinal order breaking ties), deduplicated list of full file paths to read, and the map from each
file that a judged pattern named to the text to show for it. The file set and the map compare paths by the host
letter-case rule (`PathResolver.PathComparer`): two files that differ only in letter case are one file on Windows and
macOS and two files elsewhere, so on Linux both are loaded and neither is silently dropped. The same comparer selects
each file's entries for formatting (by `Source`). Each pattern is first expanded with
`PathResolver.ExpandEnvironmentVariables(pattern, "glossary path")` (an undefined variable becomes
`InvalidPatternException`); it is judged when `job.IsJudged(expanded)` is true. A trusted pattern goes to
`GlobMatcher.Resolve`, which requires each literal file to exist. A judged pattern is untrusted content: it is rooted
with `PathResolver.Combine(pattern, job.BaseDirectory, "glossary path")`; one without `*` and without `?` is a literal
input, which is only normalized with `Path.GetFullPath` (text arithmetic) and never looked up, because the resolver
applies the policy before it looks for the file and reports a missing file as not found; its text is the pattern as
written (`FileReferenceException.Printable`). The others (any pattern that contains `*` or `?`) are handled as wildcard
patterns, which have already passed `CheckPatterns` and are each resolved on their own with
`GlobMatcher.Resolve([pattern], base)`; the matcher treats only `*` and `**` as wildcards and compares `?` as a literal
character (see *GlobMatcher Design*) (one call per pattern, so the matches can be attributed to it); the text of a match
is `ShownMatch`: the match relative to the job's base directory with `/` separators, or the full match path when the
expanded pattern is itself rooted (the author already wrote that prefix). When two judged patterns reach the same file
the first one's text is kept. Listing the folders of a judged wildcard pattern is the one access made for untrusted
content outside the resolver. A file reached by both a trusted and a judged pattern is judged.

**CheckPatterns** *(private)*: For a job with judged paths, roots each judged input pattern with
`PathResolver.Combine(pattern, job.BaseDirectoryText, "glossary path")` (rooted at the base directory's text
before normalization, so a `root` key such as `//host/share` stays a network path on Linux and macOS) and passes
it, and its `Path.GetFullPath` form, to `FileReferenceResolver.CheckPatternText`. A refusal fails the job before any
folder is listed, naming the pattern as written, so a network, device, reserved Windows device-name or URL-like
pattern never contacts a host or device. An undefined `${VAR}` or a malformed path is left to `ResolveInputs`.
Trusted patterns are not checked.

**DescribeRefusal** *(private)*: Turns an internal `FileReferenceException` and the path as written into an error
kind and text. The resolver reports the absolute path it was given, so the refusal is rebuilt as
`new FileReferenceException(ex.Kind, written, ex.Reason) { PolicyName = ex.PolicyName }`, whose `Message` echoes
the written text (control characters replaced) and names the policy; a policy's own reason is never part of the
message. A policy denial or a policy that cannot be applied (failure kind `AccessDenied` or `RealPathUnavailable`)
becomes `FileAccessDenied` with the text
`file-access-denied: {message} Allow the file in the file-access policy, or reference a file it allows.`; any
other refusal becomes the caller-given kind (`InvalidPattern`, `ReadFailed` or `OutputFailed`) with the text
`{prefix}: {message}`. This is where the internal failure kinds of the Files subsystem are mapped to the public
`GenerationErrorKind`, so no Files exception type crosses the public API.

**Redact** *(private)*: Replaces each full path of a judged file in a message by its shown text (ordinal,
case-insensitive, longest path first so a path that prefixes another cannot garble it). It is applied to the
`DictionaryFormatException` messages (which quote the full path of the file), to each conflict string (which names
two files by full path), to the text of an I/O exception for a judged input, and, with the single pair output full
path to output as written, to the text of an I/O exception while writing a judged output. Operating-system text
that names other paths (for example a missing parent folder) is not rewritten; that residual is documented, not
claimed fixed.

#### Error Handling

`Generate` and `GenerateJob` throw only for programming errors: `ArgumentNullException` for a null argument, and
`ArgumentException` when `jobs` contains a null job. Every expected exception is caught inside `RunJob` and
reported to the job's `JobRun`; there is no catch-all for unexpected exceptions. The job stops at its first
problem, and `Generate` continues with the next job, so one run reports the failures of every job.

Mapping of failures to error kinds (messages shown without the label):

| Failure | Kind | Message |
| :--- | :--- | :--- |
| No jobs given to `Generate` (run-level) | `NoJobs` | `No input files found matching the specified patterns.` |
| A judged pattern breaks a never-list rule | `InvalidPattern` | `Failed to resolve input pattern '{p}': {message}` |
| Malformed pattern, or glob syntax the library rejects | `InvalidPattern` | `Invalid input pattern: {message}` |
| Undefined or empty `${VAR}` in a pattern | `InvalidPattern` | the `PathResolver` message |
| Glob without match, missing literal file or folder | `InputNotFound` | the `GlobMatcher` message |
| Judged input not found by the resolver | `InputNotFound` | `Input file '{file}' was not found.` |
| Folder listing fails (I/O or permission) | `ReadFailed` | `Failed to resolve input patterns: {message}` |
| Patterns resolve to no files | `NoInputs` | `No input files found matching the specified patterns.` |
| Policy denies a judged input or output | `FileAccessDenied` | `file-access-denied: {message} Allow the file ...` |
| Other refusal of a judged input | `ReadFailed` | `Failed to read file '{file}': {message}` |
| I/O, permission or path error reading an input | `ReadFailed` | `Failed to read file '{file}': {message}` |
| `DictionaryFormatException` from the loader | `InvalidDictionary` | `Invalid YAML in file '{file}': {message}` |
| Two inputs define a term differently (one per conflict) | `Conflict` | the `ConflictDetector` message |
| Undefined variable, malformed or overlong output path | `OutputFailed` | the `PathResolver` message |
| Other refusal of a judged output | `OutputFailed` | `Failed to write output file '{file}': {message}` |
| Folder creation or write fails | `OutputFailed` | `Failed to write output file '{file}': {message}` |
| A table job failed; counts table jobs only (run-level) | `JobsFailed` | `{failed} of {total} table jobs failed.` |

"Other refusal" means a `FileReferenceException` whose failure kind is not a policy denial: a never-list path, a file
that is not a regular file, a file larger than 16 MiB, or a file that cannot be opened. A path-validation exception is
one for which the internal `PathResolver.IsInvalidPathException` is true (`ArgumentException`,
`NotSupportedException` or `PathTooLongException`). A path that normalizes cleanly can still be rejected on write,
for example a wildcard in a Windows file name; it is an `OutputFailed` error.

Every message about a judged path names the path as written, never its absolute host path: a literal input as the
pattern was written, a glob match relative to the job's base directory (in full when the pattern itself is
absolute), an output as written, and a never-list pattern as written rather than expanded and rooted. Messages about
trusted paths keep their full paths, exactly as before the library existed. For a configuration-table job,
`GenerationError.ToString()` prefixes the label, for example
`Error: table job 2 ('docs/deprecated.md'): Input pattern 'x/*.yaml' matched no files.`

#### Dependencies

- **TableJob** — Configuration subsystem; one job's inputs, output, base directory, trust model, label and options.
- **GenerationResult**, **JobResult**, **GenerationError**, **GenerationErrorKind** — Dictionary subsystem supporting
  types; the results and errors the generator returns.
- **FileOpenHooks** — Files subsystem (internal); the test seams of the internal `GenerateJob` overload.
- **FileAccessPolicy** — Files subsystem; the policy given by the caller, passed to the resolver.
- **FileReferenceResolver**, **FileReferenceOptions**, **FileReference**, **FileReferenceException** — Files
  subsystem (internal); read and judge the judged input files and check the judged output path.
- **GlobMatcher** — Paths subsystem (internal); resolves the trusted patterns and the judged wildcard patterns to
  file paths.
- **PathResolver** — Paths subsystem; expands and roots the patterns and the output path, classifies
  path-validation exceptions, and provides the host letter-case comparer and sort order of the input files
  (`Combine`, `IsInvalidPathException`, `PathComparer` and `SortPaths` are internal members).
- **YamlDictionaryLoader** — Dictionary subsystem unit; loads the entries of each file.
- **ConflictDetector** — Dictionary subsystem unit; detects term conflicts across the loaded entries.
- **MarkdownFormatter** — Dictionary subsystem unit; formats the entries as a Markdown string.

#### Callers

- **Library callers** — any caller of the public API runs jobs with `Generate` or `GenerateJob`.
- **Program.RunToolLogic** (DictionaryMark tool) — calls `DictionaryGenerator.Generate(context.Jobs,
  context.FileAccess)` when the tool has jobs, then prints the result (see *Program Design*).
