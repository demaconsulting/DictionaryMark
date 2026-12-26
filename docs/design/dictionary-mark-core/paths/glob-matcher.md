### GlobMatcher

![Paths Subsystem Structure](PathsView.svg)

#### Purpose

`GlobMatcher.GetFiles` resolves a list of glob patterns to a sorted, deduplicated list of
absolute file paths. It handles three path categories: absolute paths without wildcards (checked
via `File.Exists`), absolute paths with wildcards (base directory extracted before the first
wildcard character), and relative patterns (matched against `Environment.CurrentDirectory`).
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
- *Postconditions*: Returned list is sorted with `StringComparer.OrdinalIgnoreCase`; each path
  is absolute; no duplicates (case-insensitive).

For each pattern: (1) reject null or empty with `ArgumentException`; (2) absolute path without
wildcards — check `File.Exists`, add if present; (3) absolute path with wildcards — locate the
non-wildcard base (segment before first `*` or `?`), create `Matcher` with remaining relative
pattern, execute against that base; (4) relative pattern — create `Matcher`, execute against
`Environment.CurrentDirectory`. Results accumulated in a `HashSet<string>` (case-insensitive)
then sorted.

**Resolve**: Strict variant of `GetFiles` used by the generator. Two overloads exist:
`Resolve(patterns)` delegates to `Resolve(patterns, Environment.CurrentDirectory)`.

- *Parameters*: `IEnumerable<string> patterns`; `string baseDirectory` — the directory relative
  patterns resolve against (the job's base directory: a folder the caller chose, the configuration
  file's directory, or a root directory).
- *Returns*: `IReadOnlyList<string>` — sorted, deduplicated absolute paths.
- *Postconditions*: Each pattern is first passed to `PathResolver.Combine(pattern, baseDirectory,
  "glossary path")`, which expands `${VAR}` references and roots a relative pattern at the base
  directory without normalizing it. A rooted pattern with a wildcard is then matched as an absolute
  glob by `GetFiles`: the literal part before the first wildcard becomes the matcher's base
  directory (normalized with `Path.GetFullPath`), so `..` segments anywhere before the first
  wildcard work, whether they are leading (`../shared/*.yaml`) or follow a normal segment
  (`sub/../../shared/*.yaml`). Rooting first also avoids the matcher enumerating parent
  directories for a leading `..`. A `..` after a wildcard is not supported; the globbing library
  rejects it with `ArgumentException`. A literal pattern is resolved with `Path.GetFullPath`. A
  pattern that matches nothing, a literal file that does not exist, a missing directory, or an
  undefined variable throws `InvalidOperationException` with a message naming the pattern or
  path. Windows UNC paths are supported as literals and as glob bases.

#### Error Handling

- `InvalidOperationException` — thrown by `Resolve` as described above; `DictionaryGenerator`
  returns it as an `InputNotFound` error of the job (an undefined variable is detected by the
  generator first and returned as `InvalidPattern`).
- `ArgumentNullException` — thrown when `patterns` is null.
- `ArgumentException` — thrown when any individual pattern is null or empty; caller must validate
  pattern values before passing them. `Path.GetFullPath` also throws it (or `PathTooLongException`)
  for a malformed or overlong literal pattern, for example one containing a null character.
- Non-matching patterns return no error — empty result is returned silently; `DictionaryGenerator`
  is responsible for detecting and reporting the "no files found" condition.
- File-system errors from `Matcher.Execute` propagate as-is. `DictionaryGenerator` catches
  path-validation exceptions (`PathResolver.IsInvalidPathException`), `IOException` and
  `UnauthorizedAccessException` around `GlobMatcher.Resolve` and returns them as an
  `InvalidPattern` or `ReadFailed` error of that job only.

#### Dependencies

- **Microsoft.Extensions.FileSystemGlobbing** — OTS package; `Matcher` and `DirectoryInfoWrapper`
  APIs used to evaluate glob patterns against the file system.
- **PathResolver** — Paths unit; expands `${VAR}` references and roots patterns at the base
  directory (internal `Combine`).

#### Callers

- **DictionaryGenerator.GenerateJob** — calls `GlobMatcher.Resolve(trustedPatterns,
  job.BaseDirectory)` for the trusted patterns of a job, and `GlobMatcher.Resolve([pattern],
  job.BaseDirectory)` for each judged wildcard pattern, to resolve the patterns to a sorted,
  deduplicated list of concrete file paths.
