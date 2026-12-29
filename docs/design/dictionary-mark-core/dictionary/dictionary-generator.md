### DictionaryGenerator

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`DictionaryGenerator` is a static class that orchestrates the full dictionary generation pipeline.
The `Generate` static method runs every job and returns the result of each one; it writes nothing to the console.
Every error and warning it finds is a `GenerationProblem` (a stable code, a severity, the message, the files, and where
it applies the position and the term), created in one place (`GenerationProblems`); the error strings of the results
are derived from those records.
For each job, `GenerateJob` resolves
input file paths (using `GlobMatcher` for wildcard patterns and every command-line pattern), loads entries from each
file via `YamlDictionaryLoader`,
detects conflicts with `ConflictDetector`, formats output with `MarkdownFormatter`, and writes the
result to the output file, or returns it as the job's Markdown. A configuration-table job is judged by the run's
file-access policy: its input files are read, and its output path is checked, through one `FileReferenceResolver`
per job.

#### Data Model

`DictionaryGenerator` is a static class with no instance state. It returns its outcome in two result types, which hold
the same facts as text and as structured records:

**JobResult**: `Job` (`TableJob`); `Markdown` (`string?`) — the formatted output when the job succeeded, also when it
was written to the output file, `null` on failure; `Problems` (`IReadOnlyList<GenerationProblem>`) — every error, and
the warnings found while the job ran (a warning found before a failure stays next to the error), in the order they were
found; `Errors` (`IReadOnlyList<string>`) — the `Message` of
each problem with severity `Error`, without the `Error: ` prefix, empty on success, derived in the constructor so it
cannot differ from `Problems`; `Succeeded` (`Markdown != null`).

**GenerationResult**: `Jobs` (`IReadOnlyList<JobResult>`) in job order; `Problems` (`IReadOnlyList<GenerationProblem>`)
— the problems of the run as a whole (never those of a job, which are in `JobResult.Problems`); `Errors`
(`IReadOnlyList<string>`) — the run-level messages without the `Error: ` prefix, derived from `Problems` as for a job;
`Succeeded` (no run error and every job succeeded; a warning never fails a run). Both result types store read-only
copies of their collections, so they stay immutable.

**GenerationProblem** (sealed class, immutable, internal constructor): `Code` (`string`, one of the
`GenerationProblemCodes`); `Severity` (`ProblemSeverity`: `Warning` or `Error`); `Message` (`string`, the text the tool
writes after `Error: ` or `Warning: `, including the job label of a configuration job); `Files`
(`IReadOnlyList<string>`, every file the problem concerns as the message shows it — a conflict lists both files — and
`File`, its first element or `null`); `Line` and `Column` (`int?`, one-based, set for `invalid-yaml`); `Term`
(`string?`, set for `conflict`, and for `invalid-content` when the invalid entry has a term: the loader throws an
`InvalidEntryException`, an `InvalidOperationException` that carries it, for an unknown key, a missing or invalid value,
and a repeated term, and a plain `InvalidOperationException` for a root that is not a mapping, a key that is not a
scalar and an empty term, which have none). A path that came from a configuration file is shown as the author wrote it,
never as an absolute host path (see `Redact`). `GenerationProblemCodes` is a static class of `const string` codes, a
documented and stable set: `no-input-files`, `input-not-found`, `invalid-input-pattern`, `file-access-denied`,
`read-failed`, `invalid-yaml` (a syntax error or another parser refusal, with the line and column of the SharpYaml
error), `invalid-content` (valid YAML that is not a valid dictionary), `conflict`, `invalid-output-path`,
`write-failed`, `table-jobs-failed` and `duplicate-input` (the one warning). A code never changes its meaning and is
never reused; the wording of a `Message` is not stable.

**GenerationProblems** (internal static class): the one place that creates a `GenerationProblem`. Each factory takes the
parts that vary and formats the text exactly as the tool has always written it, so no error text is composed anywhere
else, and the strings of `Errors` cannot drift from the records. It also owns the `file-access-denied` hint and the
mapping of a `FileReferenceException` to a problem (`Refusal`, formerly `DescribeRefusal`).

#### Key Methods

**Generate**: Runs every job.

- *Parameters*: `IReadOnlyList<TableJob> jobs`; `FileAccessOptions fileAccess` — the file access of the run;
  `string? configFilePath` — the configuration file the jobs came from, whose folder is the trusted base directory of
  the judged paths; `Action<JobResult>? jobCompleted` — called with each job's result in job order, before the next
  job starts.
- *Returns*: `GenerationResult`.
- *Preconditions*: `jobs` and `fileAccess` are non-null; `configFilePath` is non-null when any job has judged paths
  (`HasJudgedPaths`), otherwise `ArgumentException` is thrown before any job runs.
- *Postconditions*: Every job has run. When there are no jobs, the run error `no-input-files`
  (`No input files found matching the specified patterns.`) is returned. When at least one job with an `Index` (a
  configuration-table job) failed, the run error `table-jobs-failed` (`{failed} of {total} table jobs failed.`) is
  returned, where
  `{failed}` and `{total}` count only the jobs with an `Index`; a job without one is never counted.

**GenerateJob** *(internal)*: Runs one job and returns its `JobResult`.

- *Parameters*: `TableJob job`; `FileAccessPolicy fileAccess` (the policy of the `FileAccessOptions`);
  `string? configFilePath`.
- *Returns*: `JobResult` — the Markdown, or the problems.
- *Preconditions*: `job` and `fileAccess` are non-null.
- *Postconditions*: Output written to the output file and returned, or returned only when the job has no output
  file, or errors reported and no output written. The job's problems are collected in one list, which the
  `JobResult` keeps and derives its `Errors` from.

Processing steps: (0) For a job with judged paths (`job.HasJudgedPaths`: a configuration-table job, or a command-line
job whose relative paths the configuration `root` key moves, see `TableJob.IsJudged`), create one
`FileReferenceResolver` with `BaseDirectory` = the configuration file's folder (never `--root` or the
configuration `root` key, so a configuration file cannot move its own trusted origin) and `FileAccess` =
the policy of the run; any other command-line job gets none and is not judged. (0a) For such a job, check
each judged input pattern before anything is listed (`CheckPatterns`). (1) Resolve input file paths — call
`TryResolveInputs(job, files, judged)`, which fills one `InputFileSet` and one map (from each file a judged pattern
named, and each spelling merged into it, to the text shown for it in messages) as the patterns are resolved, and returns
the problem for the failure of a pattern instead of throwing:
`ArgumentException`, `InvalidOperationException` (`InputNotFoundException` for a missing input),
`IOException`, `UnauthorizedAccessException`, or an empty
result. Every spelling the set merged, also before a failing pattern, is reported as a `duplicate-input` warning
before the failure, and the job goes on unless a pattern failed. (2) Load entries — with a resolver, read every
judged literal input and every judged matched file with `resolver.Resolve(file)` (every judged file is judged;
nothing is skipped) and call
`YamlDictionaryLoader.Load(file, content)` (or `LoadDeprecated(file, content)`) on the bytes it returned; any other file
is read by name with `YamlDictionaryLoader.Load(file)` (or `LoadDeprecated(file)`). Return early at the first failure:
`FileReferenceException`, a literal input or match that is not found, `IOException`, `UnauthorizedAccessException`,
`YamlException` or `InvalidOperationException`. (3) Detect
conflicts — call
`ConflictDetector.FindConflicts(approved, deprecated)` for this job's files; if any conflicts found, report each (as a
`conflict` problem made by `GenerationProblems`) and
return.
(4) Format output — call `MarkdownFormatter.Format` or `FormatDeprecated` with `job.Options` (already merged by
`TableJob`, including the `Not used` deprecated term header and the column widths) on every loaded entry: each came
from one of the job's input files, so no filter by source is needed. (5) Write output — if `job.OutputFile` is set, expand and root it as text with
`PathResolver.Combine(job.OutputFile, job.BaseDirectoryText, "output path")` and normalize it with
`PathResolver.ResolvePath(job.OutputFile, job.BaseDirectoryText, "output path")`, check the text (not the normalized
path) with `resolver.CheckOutputPath(pathText)` when the job has a resolver and the output is judged
(`job.IsJudged` of the expanded output path; before anything is created), because
normalization can hide a never-list path (on Linux and macOS a leading `//` collapses to `/`), then use the
normalized path to create missing parent directories with `Directory.CreateDirectory` on the folder of the full path,
and write via `File.WriteAllText`; in both cases return the Markdown. The base
directory may be a root directory, the configuration file's directory, or the working directory; the generator does
not distinguish them.

**ResolveInputs** *(private)*: Resolves a job's input patterns into the `InputFileSet` and the map (ordinal, from each
file that a judged pattern named to the text to show for it) that the caller passes in, so both hold what was found
before a pattern that fails; the set also records the spellings that were merged. Every file goes through one
`InputFileSet` (a unit-level
helper of `GlobMatcher`), which keeps two files that differ only in letter case apart when the file system holds them
apart, and merges two spellings of one file when it does not (see *GlobMatcher*); the generator never compares paths
itself. A pattern is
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
that prefix). When two judged patterns reach the same file the first one's text is kept (`TryAdd`), recorded for the
spelling the set kept and for the spelling that was given, so a message about a merge never shows an absolute path.
Listing the folders of a judged wildcard pattern is the one access made for untrusted content outside the resolver. A
file reached by both a trusted and a judged pattern is judged.

**Redact** *(private)*: Replaces each full path in a map by its shown text in a message (ordinal, longest path first so
a path that prefixes another cannot garble it). The comparison is ordinal because a message quotes a path exactly as the
library was given it, and on a case-sensitive file system two files that differ only in letter case must each keep their
own text; comparing ignoring case would replace both with the text of the first. It is applied to the messages of the
YAML loader
(`Invalid YAML in file ...`, which quote the full path of the file), to each conflict problem (its message, and its
files are mapped to the shown text, by `Shown`), to the `duplicate-input` warning, to the text of an I/O exception for a
judged input, and, with the single pair output full path to output
as written, to the text of an I/O exception while writing a judged output. Operating-system text that names other paths
(for example a missing parent folder) is not rewritten; that residual is documented, not claimed fixed.

**CheckPatterns** *(private)*: For a job with judged paths, roots each judged input pattern with
`PathResolver.Combine(pattern, job.BaseDirectoryText, "glossary path")` (the path that would be listed, rooted at the
base directory's text before normalization so a `root` key such as `//host/share` stays a network path on Linux and
macOS) and passes it, and
its `Path.GetFullPath` form with `.` and `..` collapsed, to `FileReferenceResolver.CheckPatternText`. A
`FileReferenceException` fails the job with
`GenerationProblems.Refusal(ex, pattern, "Failed to resolve input pattern '{pattern}'", invalid-input-pattern)`, naming
the pattern as written, not the
expanded and rooted text that was checked,
before any folder is listed, so a network, device, reserved Windows device-name or URL-like pattern never contacts a
host or device. An undefined `${VAR}` or a
malformed path is left to `ResolveInputs`, which reports it as before. Trusted patterns are not checked.

**Refusal** *(`GenerationProblems`, internal)*: Turns a `FileReferenceException` and the path as written into a problem.
The
resolver reports the (absolute) path it was given, so the refusal is rebuilt as
`new FileReferenceException(ex.Kind, written, ex.Reason) { PolicyName = ex.PolicyName }`, whose `Message` echoes the
written text (control characters still replaced) and names the policy; a policy's own reason is never part of the
message. Every handler is on a judged path, because the resolver exists only for jobs with judged paths, so no
trusted/judged branching is needed. A policy denial or a policy
that cannot be applied (`AccessDenied` or `RealPathUnavailable`) is a `file-access-denied` problem reading
`file-access-denied: {message} Allow the file in the file-access policy, or reference a file it allows.` (CanvasNet's
mapping and hint); any other refusal has the code its caller gives (`read-failed`, `write-failed` or
`invalid-input-pattern`) and reads `Failed to read file '{file}': {message}` or
`Failed to write output file '{file}': {message}`, where `{file}` is the written text.

**Report** *(private)*: Adds the problem, with `{label}: ` put before its message for a configuration job, to the
job's problems. Every job problem goes through this method, so command-line messages are unchanged; the tool writes each
error as `Error: {message}` and each warning as `Warning: {message}`.

#### Error Handling

`GenerateJob` applies an early-return-on-error strategy within a job: each error condition calls
`Report` (which adds the problem to the job's problems) and the job stops without Markdown. `Generate`
continues with the next job, so one run reports the failures of every job. Every expected exception
is caught inside `GenerateJob`, so no job failure escapes to stop the jobs that follow it; there is no
catch-all for unexpected exceptions.

Error cases (shown as the tool prints them; in the results they have no `Error: ` prefix; the code of the problem is in
brackets):

- **Invalid or unresolved input** — `InvalidOperationException` or a path-validation exception
  (`PathResolver.IsInvalidPathException`: `ArgumentException`, `NotSupportedException` or
  `PathTooLongException`) from `ResolveInputs` (`PathResolver.Combine`, `Path.GetFullPath` or
  `GlobMatcher.Resolve`). An `InputNotFoundException` (a pattern that matched no files, a command-line file or
  directory not found) reports `"Error: {message}"` [`input-not-found`, with the full path of a missing file as
  `File`]; any other `InvalidOperationException` (undefined `${VAR}`) reports `"Error: {message}"`
  [`invalid-input-pattern`].
  A path-validation exception reports `"Error: Invalid input pattern: {message}"` [`invalid-input-pattern`] (for example
  a glob rejected by the globbing library, or a null character in a command-line pattern).
- **Refused input pattern** — `FileReferenceException` from `CheckPatterns` (a configuration-table pattern that breaks
  a never-list rule, including a control character); reports
  `"Error: Failed to resolve input pattern '{pattern}': {message}"` (control characters shown as `?`)
  [`invalid-input-pattern`] before any
  folder is listed.
- **I/O or access error resolving input** — `IOException` or `UnauthorizedAccessException` from
  `GlobMatcher.Resolve` (directory enumeration); reports
  `"Error: Failed to resolve input patterns: {message}"` [`read-failed`].
- **No files found** — no jobs, or an empty list from `GlobMatcher.Resolve`; reports
  `"Error: No input files found matching the specified patterns."` [`no-input-files`].
- **File-access denial** — `FileReferenceException` of kind `AccessDenied` or `RealPathUnavailable` from
  `Resolve` or `CheckOutputPath`; reports `"Error: file-access-denied: {message} Allow the file in the file-access
  policy, or reference a file it allows."` [`file-access-denied`]. Nothing is read, and for an output nothing is
  created.
- **Other refusal of a judged path** — any other `FileReferenceException` (a never-list path, a file that is not a
  regular file, a file larger than 16 MiB, a file that cannot be opened); reports
  `"Error: Failed to read file '{file}': {message}"` [`read-failed`] or
  `"Error: Failed to write output file '{file}': {message}"` [`write-failed`].
- **Input not found** — `Resolve` returned no file for a configuration-table input: a literal input that does not
  exist (in a folder the policy allows), or a glob match that vanished after the glob ran; reports
  `"Error: Input file '{file}' was not found."` [`input-not-found`] with the file as written for a judged path (a glob
  match relative to
  the base directory), and the full path for a trusted path, the same message the command-line job gets for a
  missing literal file.
- **I/O or access error reading YAML** — `IOException`, `UnauthorizedAccessException` or a
  path-validation exception from `YamlDictionaryLoader.Load`; reports
  `"Error: Failed to read file '{file}': {message}"` [`read-failed`].
- **Malformed YAML** — `YamlException` from `YamlDictionaryLoader.Load` (syntax error); reports
  `"Error: Invalid YAML in file '{file}': {message}"` [`invalid-yaml`], with a judged file shown as written (the
  message's own quotation of its full path is redacted). `Line` and `Column` are the one-based position of the
  SharpYaml error, from `YamlDictionaryLoader.LocationOf`, which owns the knowledge that the loader keeps the parser's
  failure, with its zero-based position, as the inner exception.
- **Invalid YAML structure** — `InvalidOperationException` from `YamlDictionaryLoader.Load`;
  reports `"Error: Invalid YAML in file '{file}': {message}"` [`invalid-content`] with the same redaction. It has no
  position, because the node tree does not keep one. An `InvalidEntryException` (an unknown key, a missing or invalid
  value, a repeated term, a malformed deprecated entry) also gives its `Term`, copied to `GenerationProblem.Term`; a
  plain `InvalidOperationException` (a root that is not a mapping, a key that is not a scalar, an empty term) has none.
- **Conflict** — `ConflictDetector.FindConflicts`; reports each conflict message [`conflict`] as a problem with `Term`
  and both
  files in `Files` (shown as written for a judged file).
- **Unresolvable output path** — `InvalidOperationException` from `PathResolver.ResolvePath`, for
  an undefined variable or a malformed or overlong path (for example a null character); reports
  `"Error: {message}"` [`invalid-output-path`], which for a malformed path reads
  `"Error: Invalid output path '{file}': {message}"` with the output path as written.
- **I/O or access error writing output** — `IOException`, `UnauthorizedAccessException` or a
  path-validation exception (`ArgumentException`, `NotSupportedException`, `PathTooLongException`) from
  `Directory.CreateDirectory` or `File.WriteAllText`. A path that
  normalizes cleanly can still be rejected on write, for example a wildcard in a Windows file name.
  Reports `"Error: Failed to write output file '{file}': {message}"` [`write-failed`] with the output path as
  written (and, for a judged output, the operating system's quotation of its full path replaced by it).
- **Two spellings of one input** — a warning, not an error: `InputFileSet` merged two inputs that differ only in
  letter case because the file system holds them as one file (see *GlobMatcher*); reports
  `"Warning: Input file '{other}' is the same file as '{kept}' on this case-insensitive file system; it is read once."`
  [`duplicate-input`], and the job goes on. On a case-sensitive file system the two inputs are two files and are both
  read, so nothing is merged and nothing is reported.

For configuration jobs, every message above is prefixed with the job label, for example
`"Error: table job 2 ('docs/deprecated.md'): Input pattern 'x/*.yaml' matched no files."`. A conflict message names the
two files by full path, redacted to the written text for judged files.

#### Dependencies

- **TableJob** — library unit; one job's inputs, output, base directory, label and options.
- **FileAccessOptions** — Files subsystem; the file access of the run.
- **GlobMatcher** — Utilities subsystem; resolves the trusted patterns and the judged wildcard patterns to concrete
  file paths, and its `InputFileSet` merges spellings of one file.
- **FileReferenceResolver**, **FileReferenceOptions**, **FileReference**, **FileReferenceException** — Files
  subsystem; read and judge the judged input files (of a configuration-table job, or moved by the configuration
  `root` key) and check the judged output path.
- **PathResolver** — Utilities subsystem; expands and roots the input patterns of a configuration-table job and
  resolves the output path against the job's base directory.
- **YamlDictionaryLoader** — Dictionary subsystem unit; loads approved-term and deprecated-term entries
  from each YAML file.
- **ConflictDetector** — Dictionary subsystem unit; finds term conflicts across loaded entries
  (`FindConflicts`, with the term and sources of each).
- **MarkdownFormatter** — Dictionary subsystem unit; formats deduplicated entries as a Markdown
  string.

#### Callers

- **Program.Generate** (tool) — calls `Generate(context.Jobs, context.FileAccess, context.ConfigFilePath, callback)`
  when `context.Jobs` is non-empty, writing each job's problems as `Error: {message}` or `Warning: {message}` (in the
  order they were found) and the Markdown of a job without
  an output file as the job finishes, then the problems of the run. `Generate` is the sole public entry point of the
  Dictionary
  subsystem pipeline; library callers call it the same way.
