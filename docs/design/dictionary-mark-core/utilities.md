## Utilities

![Utilities Subsystem Structure](CoreUtilitiesView.svg)

### Overview

The Utilities subsystem of the library provides the path services shared by its units. It contains two units:
`GlobMatcher`, which resolves glob patterns to sorted, deduplicated file-path lists (keeping files that differ only in
letter case apart when the file system does, and merging two spellings of one file when it does not); and
`PathResolver`, which
resolves user-supplied paths against a base directory with `${VAR}` expansion and `..` support. `PathResolver` depends
on no other library subsystem; `GlobMatcher` depends on the Files subsystem's `RealPath` only, to tell two spellings of
one file from two files.

### Interfaces

**GlobMatcher.GetFiles**: Resolves glob patterns to file paths.

- *Type*: In-process .NET internal API (`GlobMatcher` is internal to the library)
- *Role*: Provider — `DictionaryGenerator` consumes this to resolve input patterns
- *Contract*: `GetFiles(IEnumerable<string> patterns)` returns a sorted, deduplicated
  `IReadOnlyList<string>` of absolute file paths. Throws `ArgumentNullException` when `patterns`
  is null; throws `ArgumentException` when any pattern is null or empty.
- *Constraints*: Results are sorted with `StringComparer.OrdinalIgnoreCase`, then ordinal. Paths that differ only in
  letter case are all kept when the file system holds them as different files.

**GlobMatcher.Resolve**: Strictly resolves input patterns against a base directory.

- *Type*: In-process .NET internal API (`GlobMatcher` is internal to the library)
- *Role*: Provider — `DictionaryGenerator` consumes this to resolve each job's input patterns
- *Contract*: `Resolve(IEnumerable<string> patterns, string baseDirectory)` (and
  `Resolve(patterns)`, which uses the working directory) returns the sorted, deduplicated absolute
  paths; every pattern must match. `Resolve(patterns, baseDirectory, InputFileSet files)` adds them to a caller's set
  instead, so the caller can read `files.Merged`. Throws `InputNotFoundException` (an `InvalidOperationException`)
  naming the pattern or path when a pattern matches nothing or a file or directory is missing, and
  `InvalidOperationException` when a variable is undefined.
- *Constraints*: `..` segments are supported anywhere before the first wildcard.

**PathResolver**: Resolves user-supplied paths against a base directory.

- *Type*: In-process .NET API: `ResolvePath` and `ResolveExistingDirectory` are public; the other members are internal
- *Role*: Provider — `GlobMatcher`, `DictionaryGenerator` and `ConfigFile` consume this; the tool's `Context`
  uses the public `ResolvePath` and `ResolveExistingDirectory`
- *Contract*: `ExpandEnvironmentVariables(path, description)`, `Combine(path, baseDirectory,
  description)` (rooted, not normalized; for globs), `ResolvePath(path, baseDirectory,
  description)` (rooted and normalized; for literal paths), `ResolveDirectory(path, baseDirectory,
  description)` (for the configuration `root` key; text only, rejects wildcards, never probes) and
  `ResolveExistingDirectory(path, baseDirectory, description)` (for `--root`; rejects wildcards and
  missing directories).
  Throws `InvalidOperationException` with a message naming the description and path.
- *Constraints*: Only the path argument is expanded, never the base directory. Absolute paths
  ignore the base directory.

**Microsoft.Extensions.FileSystemGlobbing**: OTS library consumed by `GlobMatcher`.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — `GlobMatcher` uses `Matcher` and `DirectoryInfoWrapper` for glob pattern
  evaluation
- *Contract*: `Matcher`, `DirectoryInfoWrapper`, `PatternMatchingResult.Files` APIs.
- *Constraints*: See *Microsoft.Extensions.FileSystemGlobbing Integration Design*.

### Design

`GlobMatcher.Resolve` uses `PathResolver.Combine` to expand and root every pattern before
matching, so every glob is matched as an absolute glob whose literal base directory may contain
`..` segments.
`GlobMatcher.GetFiles` handles three path categories in order: (1) absolute path without
wildcards — checks `File.Exists` directly; (2) absolute path with wildcards — extracts the
deepest wildcard-free directory segment as the base, constructs a `Matcher` with the remaining
relative pattern; (3) relative path — constructs a `Matcher` against `Environment.CurrentDirectory`.
Results accumulate in an `InputFileSet` for deduplication, then are sorted before
returning. The set compares two spellings that differ only in letter case by asking the file system
(`RealPath.GetExactPathName`), not the operating system, so the files of a case-sensitive folder are all kept.
