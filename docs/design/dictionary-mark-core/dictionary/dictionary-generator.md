### DictionaryGenerator

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`DictionaryGenerator` is a static class that orchestrates the full dictionary generation pipeline.
The `Generate` static method runs every job and returns the result of each one; it writes nothing to the console.
For each job, `GenerateJob` resolves
input file paths (using `GlobMatcher` for wildcard patterns and every command-line pattern), loads entries from each
file via `YamlDictionaryLoader`,
detects conflicts with `ConflictDetector`, formats output with `MarkdownFormatter`, and writes the
result to the output file, or returns it as the job's Markdown. A configuration-table job is judged by the run's
file-access policy: its input files are read, and its output path is checked, through one `FileReferenceResolver`
per job.

#### Data Model

`DictionaryGenerator` is a static class with no instance state. It returns its outcome in two result types:

**JobResult**: `Job` (`TableJob`); `Markdown` (`string?`) — the formatted output when the job succeeded, also when it
was written to the output file, `null` on failure; `Errors` (`IReadOnlyList<string>`) — the job's messages without
the `Error: ` prefix, empty on success; `Succeeded` (`Markdown != null`).

**GenerationResult**: `Jobs` (`IReadOnlyList<JobResult>`) in job order; `Errors` (`IReadOnlyList<string>`) — the
run-level messages without the `Error: ` prefix; `Succeeded` (no run error and every job succeeded). Both result types
store read-only copies of their collections, so they stay immutable.

#### Key Methods

**Generate**: Runs every job.

- *Parameters*: `IReadOnlyList<TableJob> jobs`; `FileAccessOptions fileAccess` — the file access of the run;
  `string? configFilePath` — the configuration file the jobs came from, whose folder is the trusted base directory of
  the judged paths; `Action<JobResult>? jobCompleted` — called with each job's result in job order, before the next
  job starts.
- *Returns*: `GenerationResult`.
- *Preconditions*: `jobs` and `fileAccess` are non-null; `configFilePath` is non-null when any job has judged paths
  (`HasJudgedPaths`), otherwise `ArgumentException` is thrown before any job runs.
- *Postconditions*: Every job has run. When there are no jobs, the run error
  `No input files found matching the specified patterns.` is returned. When at least one job with an `Index` (a
  configuration-table job) failed, the run error `{failed} of {total} table jobs failed.` is returned, where
  `{failed}` and `{total}` count only the jobs with an `Index`; a job without one is never counted.

**GenerateJob** *(internal)*: Runs one job and returns its `JobResult`.

- *Parameters*: `TableJob job`; `FileAccessPolicy fileAccess` (the policy of the `FileAccessOptions`);
  `string? configFilePath`.
- *Returns*: `JobResult` — the Markdown, or the errors.
- *Preconditions*: `job` and `fileAccess` are non-null.
- *Postconditions*: Output written to the output file and returned, or returned only when the job has no output
  file, or errors reported and no output written.

Processing steps: (0) For a job with judged paths (`job.HasJudgedPaths`: a configuration-table job, or a command-line
job whose relative paths the configuration `root` key moves, see `TableJob.IsJudged`), create one
`FileReferenceResolver` with `BaseDirectory` = the configuration file's folder (never `--root` or the
configuration `root` key, so a configuration file cannot move its own trusted origin) and `FileAccess` =
the policy of the run; any other command-line job gets none and is not judged. (0a) For such a job, check
each judged input pattern before anything is listed (`CheckPatterns`). (1) Resolve input file paths — call
`ResolveInputs(job)`, which returns the files and a map from each file a judged pattern named to the text shown for it in
messages;
return early on `ArgumentException`, `InvalidOperationException`, `IOException`, `UnauthorizedAccessException` or empty
result. (2) Load entries — with a resolver, read every
judged literal input and every judged matched file with `resolver.Resolve(file)` (every judged file is judged;
nothing is skipped) and call
`YamlDictionaryLoader.Load(file, content)` (or `LoadDeprecated(file, content)`) on the bytes it returned; any other file
is read by name with `YamlDictionaryLoader.Load(file)` (or `LoadDeprecated(file)`). Return early at the first failure:
`FileReferenceException`, a literal input or match that is not found, `IOException`, `UnauthorizedAccessException`,
`YamlException` or `InvalidOperationException`. (3) Detect
conflicts — call
`ConflictDetector.Detect(approved, deprecated)` for this job's files; if any conflicts found, report each and return.
(4) Format output — call `MarkdownFormatter.Format` or `FormatDeprecated` with `job.Options` (already merged by
`TableJob`, including the `Not used` deprecated term header and the column widths) using only entries from the primary
input files. (5) Write output — if `job.OutputFile` is set, expand and root it as text with
`PathResolver.Combine(job.OutputFile, job.BaseDirectoryText, "output path")` and normalize it with
`PathResolver.ResolvePath(job.OutputFile, job.BaseDirectoryText, "output path")`, check the text (not the normalized
path) with `resolver.CheckOutputPath(pathText)` when the job has a resolver and the output is judged
(`job.IsJudged` of the expanded output path; before anything is created), because
normalization can hide a never-list path (on Linux and macOS a leading `//` collapses to `/`), then use the
normalized path to create missing parent directories with `Directory.CreateDirectory` on the folder of the full path,
and write via `File.WriteAllText`; in both cases return the Markdown. The base
directory may be a root directory, the configuration file's directory, or the working directory; the generator does
not distinguish them.

**ResolveInputs** *(private)*: Resolves a job's input patterns to the sorted (ordinal, case-insensitive),
deduplicated list of full file paths to read, and the map (case-insensitive) from each file that a judged pattern named
to the text to show for it. A pattern is
judged when `job.IsJudged(PathResolver.ExpandEnvironmentVariables(pattern, "glossary path"))`. A trusted pattern (every
pattern of a command-line job without a configuration `root`, and an absolute pattern of one with it) goes to
`GlobMatcher.Resolve`, which requires each literal file to exist. A judged pattern is untrusted content: it is expanded
and rooted with
`PathResolver.Combine(pattern, job.BaseDirectory, "glossary path")`; one without `*` or `?` is a literal input, which
is only normalized with `Path.GetFullPath` (text arithmetic) and never looked up, because the resolver applies the
policy before it looks for the file and reports a missing file as not found; its text is the pattern as written
(`FileReferenceException.Printable`). The others are real wildcard patterns,
which have already passed `CheckPatterns` and are each resolved on their own with `GlobMatcher.Resolve([pattern], base)`
(the same strict semantics as the batch; one call per pattern so that the matches can be attributed to it); the text of
a match is `ShownMatch`: the match relative to the job's base directory with `/` separators
(`Path.GetRelativePath`), or the full match path when the expanded pattern is itself rooted (the author already wrote
that prefix). When two judged patterns reach the same file the first one's text is kept (`TryAdd`). Listing
the folders of a judged wildcard pattern is the one access made for untrusted content outside the resolver. A file
reached by both a trusted and a judged pattern is judged.

**Redact** *(private)*: Replaces each full path in a map by its shown text in a message (ordinal, case-insensitive,
longest path first so a path that prefixes another cannot garble it). It is applied to the messages of the YAML loader
(`Invalid YAML in file ...`, which quote the full path of the file), to each conflict string (which names two files by
full path), to the text of an I/O exception for a judged input, and, with the single pair output full path to output
as written, to the text of an I/O exception while writing a judged output. Operating-system text that names other paths
(for example a missing parent folder) is not rewritten; that residual is documented, not claimed fixed.

**CheckPatterns** *(private)*: For a job with judged paths, roots each judged input pattern with
`PathResolver.Combine(pattern, job.BaseDirectoryText, "glossary path")` (the path that would be listed, rooted at the
base directory's text before normalization so a `root` key such as `//host/share` stays a network path on Linux and
macOS) and passes it, and
its `Path.GetFullPath` form with `.` and `..` collapsed, to `FileReferenceResolver.CheckPatternText`. A
`FileReferenceException` fails the job with
`DescribeRefusal(ex, pattern, "Failed to resolve input pattern '{pattern}'")`, naming the pattern as written, not the
expanded and rooted text that was checked,
before any folder is listed, so a network, device, reserved Windows device-name or URL-like pattern never contacts a
host or device. An undefined `${VAR}` or a
malformed path is left to `ResolveInputs`, which reports it as before. Trusted patterns are not checked.

**DescribeRefusal** *(private)*: Turns a `FileReferenceException` and the path as written into the error text. The
resolver reports the (absolute) path it was given, so the refusal is rebuilt as
`new FileReferenceException(ex.Kind, written, ex.Reason) { PolicyName = ex.PolicyName }`, whose `Message` echoes the
written text (control characters still replaced) and names the policy; a policy's own reason is never part of the
message. Every handler is on a judged path, because the resolver exists only for jobs with judged paths, so no
trusted/judged branching is needed. A policy denial or a policy
that cannot be applied (`AccessDenied` or `RealPathUnavailable`) reads
`file-access-denied: {message} Allow the file in the file-access policy, or reference a file it allows.` (CanvasNet's
mapping and hint); any other refusal reads `Failed to read file '{file}': {message}` or
`Failed to write output file '{file}': {message}`, where `{file}` is the written text.

**Report** *(private)*: Adds `{text}` for the command-line job, or `{label}: {text}` for a configuration job, to the
job's errors. Every job error goes through this method, so command-line messages are unchanged; the tool writes each
one as `Error: {message}`.

#### Error Handling

`GenerateJob` applies an early-return-on-error strategy within a job: each error condition calls
`Report` (which adds the message to the job's errors) and the job stops without Markdown. `Generate`
continues with the next job, so one run reports the failures of every job. Every expected exception
is caught inside `GenerateJob`, so no job failure escapes to stop the jobs that follow it; there is no
catch-all for unexpected exceptions.

Error cases (shown as the tool prints them; in the results they have no `Error: ` prefix):

- **Invalid or unresolved input** — `InvalidOperationException` or a path-validation exception
  (`PathResolver.IsInvalidPathException`: `ArgumentException`, `NotSupportedException` or
  `PathTooLongException`) from `ResolveInputs` (`PathResolver.Combine`, `Path.GetFullPath` or
  `GlobMatcher.Resolve`). An `InvalidOperationException` reports
  `"Error: {message}"` (pattern matched no files, a command-line file or directory not found, undefined `${VAR}`).
  A path-validation exception reports `"Error: Invalid input pattern: {message}"` (for example a
  glob rejected by the globbing library, or a null character in a command-line pattern).
- **Refused input pattern** — `FileReferenceException` from `CheckPatterns` (a configuration-table pattern that breaks
  a never-list rule, including a control character); reports
  `"Error: Failed to resolve input pattern '{pattern}': {message}"` (control characters shown as `?`) before any
  folder is listed.
- **I/O or access error resolving input** — `IOException` or `UnauthorizedAccessException` from
  `GlobMatcher.Resolve` (directory enumeration); reports
  `"Error: Failed to resolve input patterns: {message}"`.
- **No files found** — no jobs, or an empty list from `GlobMatcher.Resolve`; reports
  `"Error: No input files found matching the specified patterns."`.
- **File-access denial** — `FileReferenceException` of kind `AccessDenied` or `RealPathUnavailable` from
  `Resolve` or `CheckOutputPath`; reports `"Error: file-access-denied: {message} Allow the file in the file-access
  policy, or reference a file it allows."`. Nothing is read, and for an output nothing is created.
- **Other refusal of a judged path** — any other `FileReferenceException` (a never-list path, a file that is not a
  regular file, a file larger than 16 MiB, a file that cannot be opened); reports
  `"Error: Failed to read file '{file}': {message}"` or `"Error: Failed to write output file '{file}': {message}"`.
- **Input not found** — `Resolve` returned no file for a configuration-table input: a literal input that does not
  exist (in a folder the policy allows), or a glob match that vanished after the glob ran; reports
  `"Error: Input file '{file}' was not found."` with the file as written for a judged path (a glob match relative to
  the base directory), and the full path for a trusted path, the same message the command-line job gets for a
  missing literal file.
- **I/O or access error reading YAML** — `IOException`, `UnauthorizedAccessException` or a
  path-validation exception from `YamlDictionaryLoader.Load`; reports
  `"Error: Failed to read file '{file}': {message}"`.
- **Malformed YAML** — `YamlException` from `YamlDictionaryLoader.Load` (syntax error); reports
  `"Error: Invalid YAML in file '{file}': {message}"`, with a judged file shown as written (the message's own quotation
  of its full path is redacted).
- **Invalid YAML structure** — `InvalidOperationException` from `YamlDictionaryLoader.Load`;
  reports `"Error: Invalid YAML in file '{file}': {message}"` with the same redaction.
- **Unresolvable output path** — `InvalidOperationException` from `PathResolver.ResolvePath`, for
  an undefined variable or a malformed or overlong path (for example a null character); reports
  `"Error: {message}"`, which for a malformed path reads
  `"Error: Invalid output path '{file}': {message}"` with the output path as written.
- **I/O or access error writing output** — `IOException`, `UnauthorizedAccessException` or a
  path-validation exception (`ArgumentException`, `NotSupportedException`, `PathTooLongException`) from
  `Directory.CreateDirectory` or `File.WriteAllText`. A path that
  normalizes cleanly can still be rejected on write, for example a wildcard in a Windows file name.
  Reports `"Error: Failed to write output file '{file}': {message}"` with the output path as
  written (and, for a judged output, the operating system's quotation of its full path replaced by it).

For configuration jobs, every message above is prefixed with the job label, for example
`"Error: table job 2 ('docs/deprecated.md'): Input pattern 'x/*.yaml' matched no files."`. A conflict message names the
two files by full path, redacted to the written text for judged files.

#### Dependencies

- **TableJob** — library unit; one job's inputs, output, base directory, label and options.
- **FileAccessOptions** — Files subsystem; the file access of the run.
- **GlobMatcher** — Utilities subsystem; resolves the trusted patterns and the judged wildcard patterns to concrete
  file paths.
- **FileReferenceResolver**, **FileReferenceOptions**, **FileReference**, **FileReferenceException** — Files
  subsystem; read and judge the judged input files (of a configuration-table job, or moved by the configuration
  `root` key) and check the judged output path.
- **PathResolver** — Utilities subsystem; expands and roots the input patterns of a configuration-table job and
  resolves the output path against the job's base directory.
- **YamlDictionaryLoader** — Dictionary subsystem unit; loads approved-term and deprecated-term entries
  from each YAML file.
- **ConflictDetector** — Dictionary subsystem unit; detects term conflicts across loaded entries.
- **MarkdownFormatter** — Dictionary subsystem unit; formats deduplicated entries as a Markdown
  string.

#### Callers

- **Program.Generate** (tool) — calls `Generate(context.Jobs, context.FileAccess, context.ConfigFilePath, callback)`
  when `context.Jobs` is non-empty, writing each job's errors as `Error: {message}` and the Markdown of a job without
  an output file as the job finishes, then the run errors. `Generate` is the sole public entry point of the Dictionary
  subsystem pipeline; library callers call it the same way.
