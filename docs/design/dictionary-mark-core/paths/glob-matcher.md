### GlobMatcher

![Paths Subsystem Structure](PathsView.svg)

#### Purpose

`GlobMatcher.GetFiles` resolves a list of glob patterns to a sorted, deduplicated list of
absolute file paths. It handles three path categories: absolute paths without wildcards (checked
via `File.Exists`), absolute paths with wildcards (base directory extracted before the first
wildcard character), and relative patterns (matched against `Environment.CurrentDirectory`).
`GetFiles` is not strict: a pattern that matches nothing adds no file. `Resolve` is the strict
variant that the generator uses: every pattern must match, or it throws.

The wildcards are `*` (any run of characters within one name) and `**` (the base folder and every
folder below it). A pattern that contains `?` is still handled as a pattern (the glob path below),
but Microsoft.Extensions.FileSystemGlobbing compares `?` as a literal character, so `?` is not a
wildcard: such a pattern matches only a name that holds a literal `?` (see *FileSystemGlobbing*).
`GlobMatcher` is an internal static class of the library: its matching rules are part of how a
`TableJob` runs, so library callers reach it only through `DictionaryGenerator` and never depend on
it directly. Its members are stateless and thread-safe.

#### Data Model

N/A - static class with no instance state.

#### Key Methods

**GetFiles**: Returns a sorted, deduplicated list of absolute file paths matching the supplied
patterns.

- *Parameters*: `IEnumerable<string> patterns` — collection of file path patterns (absolute or
  relative, with or without wildcards).
- *Returns*: `IReadOnlyList<string>` — sorted, deduplicated list of absolute file paths; empty
  list when no patterns match.
- *Preconditions*: `patterns` is non-null; each individual pattern is non-null and non-empty.
- *Postconditions*: Returned list is sorted by `PathResolver.SortPaths` (case-insensitive ordinal
  order, with exact ordinal order breaking ties, so the order is the same on every platform); each
  path is absolute; no duplicates by the host letter-case rule (`PathResolver.PathComparer`: paths
  that differ only in letter case are one file on Windows and macOS, whose default file systems
  ignore case, and two distinct files elsewhere). A pattern that matches nothing adds nothing; no
  error is raised.

For each pattern: (1) reject null or empty with `ArgumentException`; (2) absolute path without
wildcards (no `*` and no `?`) — check `File.Exists`, add if present; (3) absolute path with
wildcards — locate the non-wildcard base (the folder before the segment holding the first `*` or
`?`), create `Matcher` with remaining relative pattern, execute against that base, where only `*`
and `**` act as wildcards and `?` matches itself; (4) relative pattern — create `Matcher`, execute
against `Environment.CurrentDirectory`. Results accumulated in a `HashSet<string>` that uses
`PathResolver.PathComparer`, then sorted with `PathResolver.SortPaths`.

**Resolve**: Strict variant of `GetFiles` used by the generator. Two overloads exist:
`Resolve(patterns)` delegates to `Resolve(patterns, Environment.CurrentDirectory)`.

- *Parameters*: `IEnumerable<string> patterns`; `string baseDirectory` — the directory relative
  patterns resolve against (the job's base directory: a folder the caller chose, the configuration
  file's directory, or a root directory).
- *Returns*: `IReadOnlyList<string>` — sorted, deduplicated absolute paths, with the same order and
  host letter-case rule as `GetFiles`.
- *Postconditions*: Each pattern is first passed to `PathResolver.Combine(pattern, baseDirectory,
  "glossary path")`, which expands `${VAR}` references and roots a relative pattern at the base
  directory without normalizing it. A rooted pattern that contains `*` or `?` is then matched as an
  absolute glob by `GetFiles`: the literal part before the first such character becomes the matcher's base
  directory (normalized with `Path.GetFullPath`), so `..` segments anywhere before the first
  wildcard work, whether they are leading (`../shared/*.yaml`) or follow a normal segment
  (`sub/../../shared/*.yaml`). Rooting first also avoids the matcher enumerating parent
  directories for a leading `..`. A `..` after a wildcard is not supported; the globbing library
  rejects it with `ArgumentException`. A literal pattern is resolved with `Path.GetFullPath`.
  Strict check: a glob that matches nothing throws `InvalidOperationException`
  (`Input pattern '{pattern}' matched no files.`, naming the pattern as written); a literal whose
  folder does not exist throws `Input directory '{directory}' was not found (pattern '{pattern}').`;
  a literal file that does not exist throws `Input file '{full path}' was not found.`; an undefined
  or empty variable throws the `PathResolver` message naming the variable. Resolve never returns an
  empty result for a pattern. On Windows, UNC paths (`\\server\share\...`) are supported as
  literals and as glob bases.

#### Error Handling

- `InvalidOperationException` — thrown by `Resolve` (strict) for a glob without a match, a
  missing literal file or folder, or an undefined or empty variable, as described above;
  `DictionaryGenerator` returns it as an `InputNotFound` error of the job (an undefined variable is
  detected by the generator first and returned as `InvalidPattern`).
- `ArgumentNullException` — thrown when `patterns` is null.
- `ArgumentException` — thrown when any individual pattern is null or empty; caller must validate
  pattern values before passing them. `Path.GetFullPath` also throws it (or `PathTooLongException`)
  for a malformed or overlong literal pattern, for example one containing a null character.
- `GetFiles` (not strict) raises no error for a pattern that matches nothing; it returns the
  matches of the other patterns, or an empty list. The generator never relies on that: it calls
  `Resolve`, whose strict check reports the pattern.
- File-system errors from `Matcher.Execute` propagate as-is. `DictionaryGenerator` catches
  path-validation exceptions (`PathResolver.IsInvalidPathException`), `IOException` and
  `UnauthorizedAccessException` around `GlobMatcher.Resolve` and returns them as an
  `InvalidPattern` or `ReadFailed` error of that job only.

#### Dependencies

- **Microsoft.Extensions.FileSystemGlobbing** — OTS package; `Matcher` and `DirectoryInfoWrapper`
  APIs used to evaluate glob patterns against the file system.
- **PathResolver** — Paths unit; expands `${VAR}` references and roots patterns at the base
  directory (internal `Combine`), and provides the host letter-case comparer and the sort order of
  the results (internal `PathComparer` and `SortPaths`).

#### Callers

- **DictionaryGenerator.GenerateJob** — calls `GlobMatcher.Resolve(trustedPatterns,
  job.BaseDirectory)` for the trusted patterns of a job, and `GlobMatcher.Resolve([pattern],
  job.BaseDirectory)` for each judged wildcard pattern, to resolve the patterns to a sorted,
  deduplicated list of concrete file paths.
