### GlobMatcher

![Utilities Subsystem Structure](CoreUtilitiesView.svg)

#### Purpose

`GlobMatcher.GetFiles` resolves a list of glob patterns to a sorted, deduplicated list of
absolute file paths. It handles three path categories: absolute paths without wildcards (checked
via `File.Exists`), absolute paths with wildcards (base directory extracted before the first
wildcard character), and relative patterns (matched against `Environment.CurrentDirectory`).
`GlobMatcher` is a static class. The unit also holds `InputFileSet`, the set of input files it collects them in, and
`InputNotFoundException`, the failure for an input that does not exist.

#### Data Model

`GlobMatcher` is a static class with no instance state.

**InputFileSet** (internal sealed class): a set of full paths that merges two spellings only when they are the same
file, and records every merge. Why it exists: a set keyed by path with a case-insensitive comparer (as the matcher and
the generator once used) silently drops one of two files that differ only in letter case (`Terms.yaml` and `terms.yaml`)
on a case-sensitive file system, where they are two files and the dropped file's terms and conflicts vanish; an ordinal
set would read one file twice under two spellings on a case-insensitive one. Whether a folder is case-sensitive cannot
be told from the operating system (a Linux mount can be case-insensitive, a macOS volume or a Windows folder
case-sensitive), so the file system is asked about the files themselves. The set keeps the spellings grouped by their
text ignoring case. `Add(fullPath)` returns the spelling the input is kept as: a name seen for the first time, and the
same text again, are one input and cost no file-system access; for another spelling of a name that is already in the
group, `RealPath.GetExactPathName` gives each spelling the letter case the file system stores, and the two are the same
file exactly when those stored spellings are equal (a case-insensitive folder resolves both to the one entry it stores;
a case-sensitive folder keeps each as it is, so both are kept). A merge of two different spellings is recorded once in
`Merged` (`MergedInput(Kept, Spelling)`); `Paths` is sorted by ordinal comparison ignoring case, then ordinal, so two
files that differ only in letter case have a fixed order. Not thread-safe; one set per resolution.

**InputNotFoundException** (internal sealed class, an `InvalidOperationException`): thrown by `Resolve` for a glob that
matches no file, a missing directory and a missing file, with `Path` the full path of a missing file. It is a subclass
so that existing handlers of `InvalidOperationException` keep working, and so that the generator can tell a missing
input from an undefined variable without reading the message.

#### Key Methods

**GetFiles**: Returns a sorted, deduplicated list of absolute file paths matching the supplied
patterns.

- *Parameters*: `IEnumerable<string> patterns` — collection of file path patterns (absolute or
  relative, with or without wildcards).
- *Returns*: `IReadOnlyList<string>` — sorted, deduplicated list of absolute file paths; empty
  list when no patterns match.
- *Preconditions*: `patterns` is non-null; each individual pattern is non-null and non-empty.
- *Postconditions*: Returned list is sorted with `StringComparer.OrdinalIgnoreCase` then ordinal; each path
  is absolute; no duplicates (a path that differs only in letter case is a duplicate only when the file system
  stores both spellings as one file, see `InputFileSet`).

For each pattern: (1) reject null or empty with `ArgumentException`; (2) absolute path without
wildcards — check `File.Exists`, add if present; (3) absolute path with wildcards — locate the
non-wildcard base (segment before first `*` or `?`), create `Matcher` with remaining relative
pattern, execute against that base; (4) relative pattern — create `Matcher`, execute against
`Environment.CurrentDirectory`. Results accumulate in an `InputFileSet` and are then sorted.

**Resolve**: Strict variant of `GetFiles` used by the generator. Three overloads exist:
`Resolve(patterns)` delegates to `Resolve(patterns, Environment.CurrentDirectory)`, which resolves into a new
`InputFileSet` and returns its `Paths`; `Resolve(patterns, baseDirectory, InputFileSet files)` does the work into a
caller's set, so the caller (the generator) sees the merges and can report them.

- *Parameters*: `IEnumerable<string> patterns`; `string baseDirectory` — the directory relative
  patterns resolve against (the working directory, the configuration file's directory, or a root
  directory).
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
  pattern that matches nothing, a literal file that does not exist or a missing directory throws
  `InputNotFoundException` (an `InvalidOperationException`) with a message naming the pattern or path; an undefined
  variable throws a plain `InvalidOperationException`. Windows UNC paths are supported as literals and as glob bases.

#### Error Handling

- `InputNotFoundException` — thrown by `Resolve` for an input that does not exist, as described above;
  `DictionaryGenerator` reports it as `Error: {message}` with the code `input-not-found`.
- `InvalidOperationException` — thrown by `Resolve` for an undefined variable; `DictionaryGenerator` reports it as
  `Error: {message}` with the code `invalid-input-pattern`.
- `ArgumentNullException` — thrown when `patterns` is null.
- `ArgumentException` — thrown when any individual pattern is null or empty; caller must validate
  pattern values before passing them. `Path.GetFullPath` also throws it (or `PathTooLongException`)
  for a malformed or overlong literal pattern, for example one containing a null character.
- Non-matching patterns return no error — empty result is returned silently; `DictionaryGenerator`
  is responsible for detecting and reporting the "no files found" condition.
- File-system errors from `Matcher.Execute` propagate as-is. `DictionaryGenerator` catches
  path-validation exceptions (`PathResolver.IsInvalidPathException`), `IOException` and
  `UnauthorizedAccessException` around `GlobMatcher.Resolve` and reports them as a failure of that
  job only.

#### Dependencies

- **Microsoft.Extensions.FileSystemGlobbing** — OTS package; `Matcher` and `DirectoryInfoWrapper`
  APIs used to evaluate glob patterns against the file system.
- **PathResolver** — Utilities unit; expands `${VAR}` references and roots patterns at the base
  directory.
- **RealPath** — Files subsystem unit; `GetExactPathName` gives a path the letter case the file system stores, which
  `InputFileSet` compares to tell two spellings of one file from two files. This is the one dependency of the
  Utilities subsystem on another subsystem, and it is on an `internal` member of the same assembly.

#### Callers

- **DictionaryGenerator.GenerateJob** — calls `GlobMatcher.Resolve(patterns, job.BaseDirectory, files)` for the trusted
  patterns and `GlobMatcher.Resolve([pattern], job.BaseDirectory)` for each judged wildcard pattern, collecting every
  file in one `InputFileSet`, to resolve user-supplied glob patterns to a
  sorted, deduplicated list of concrete file paths and to learn which spellings were merged.
