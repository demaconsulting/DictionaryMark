## Paths

![Paths Subsystem Structure](PathsView.svg)

### Overview

The Paths subsystem (namespace `DemaConsulting.DictionaryMark.Paths`) turns the paths and glob patterns that a person
wrote into paths and file lists the file system can use, with one set of rules for every caller. It contains two
units:

- `PathResolver` (public) expands `${NAME}` environment-variable references, roots relative paths at a base
  directory, resolves directories as text or with an existence check, and detects `${NAME}` references without
  reading the environment; see *PathResolver Design*.
- `GlobMatcher` (internal) resolves glob patterns (wildcards `*` and `**`) and literal paths to sorted, deduplicated
  lists of full file paths, strictly (every pattern must match) or without the strict check; see *GlobMatcher Design*.
  A pattern that contains `?` is still handled as a pattern (the glob path), but the matcher compares `?` as a literal
  character, so `?` is not a wildcard.

Boundaries: the subsystem does not decide which files may be read or written (that is the Files subsystem's
`FileAccessPolicy`), allows `..` segments on purpose, and never writes anything. It depends on no other subsystem of
the library. It was the path part of the DictionaryMark tool's former Utilities subsystem; the tool keeps its own
`PathHelpers` (a path-traversal guard) and `TemporaryDirectory`.

### Interfaces

**PathResolver**: Public path resolution.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers (for the DictionaryMark tool, `Context`), `ConfigFile`, `DictionaryGenerator`
  and `GlobMatcher`
- *Contract*: `ExpandEnvironmentVariables(path, description)`, `ContainsEnvironmentReference(path)`,
  `ResolvePath(path, baseDirectory, description)`, `ResolveDirectory(path, baseDirectory, description)` (text only,
  rejects wildcards, never probes) and `ResolveExistingDirectory(path, baseDirectory, description)` (rejects wildcards
  and missing directories). Internal to the library: `Combine(path, baseDirectory, description)` (rooted, not
  normalized; for globs and never-list checks) and `IsInvalidPathException(exception)`.
- *Constraints*: Throws `InvalidOperationException` with a message naming the description and the path as written,
  and `ArgumentNullException` for a null argument. Only the path argument is expanded, never the base directory.
  Absolute paths ignore the base directory. Stateless and thread-safe; only `ResolveExistingDirectory` touches the file
  system.

**GlobMatcher.Resolve** and **GlobMatcher.GetFiles**: Internal file matching.

- *Type*: In-process .NET internal API
- *Role*: Provider — `DictionaryGenerator` resolves each job's trusted patterns and judged wildcard patterns
- *Contract*: `Resolve(IEnumerable<string> patterns, string baseDirectory)` (and `Resolve(patterns)`, which uses the
  current directory) is strict: it returns the sorted, deduplicated full paths, and every pattern must match.
  `GetFiles(patterns)` is not strict: it leaves out a pattern that matches nothing and returns an empty list when
  nothing matches. Both deduplicate by the host letter-case rule (`PathResolver.PathComparer`): paths that differ only
  in letter case are one file on Windows and macOS and two files elsewhere.
- *Constraints*: `..` segments are supported anywhere before the first wildcard. `Resolve` throws
  `InvalidOperationException` naming the pattern when a glob matches nothing, naming the full path when a literal file
  or its folder does not exist, and naming the variable when a variable is undefined or empty.

**Microsoft.Extensions.FileSystemGlobbing**: OTS library consumed by `GlobMatcher`.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — `GlobMatcher` uses `Matcher` and `DirectoryInfoWrapper` for glob pattern evaluation
- *Contract*: `Matcher`, `DirectoryInfoWrapper`, `PatternMatchingResult.Files` APIs.
- *Constraints*: See *Microsoft.Extensions.FileSystemGlobbing Integration Design*.

### Design

`GlobMatcher.Resolve` uses `PathResolver.Combine` to expand and root every pattern before matching, so every glob is
matched as an absolute glob whose literal base directory may contain `..` segments. `GlobMatcher.GetFiles` handles
three path categories in order: (1) an absolute path without wildcards is checked with `File.Exists`; (2) for an
absolute path with wildcards the deepest wildcard-free directory becomes the base of a `Matcher` with the remaining
relative pattern; (3) a relative pattern is matched against the current directory. Results accumulate in a
`HashSet<string>` that uses the host letter-case rule (`PathResolver.PathComparer`) and are sorted with
`PathResolver.SortPaths` (case-insensitive ordinal order, exact ordinal order breaking ties) before returning, so the
order is the same on every platform and two files that differ only in letter case on Linux are both kept.

A pattern is handled as a glob when it contains `*` or `?`; the literal part before the first of these characters
becomes the matcher's base folder. Microsoft.Extensions.FileSystemGlobbing treats only `*` and `**` as wildcards and
compares `?` as a literal character, so a pattern whose only special character is `?` matches only a name that holds
a literal `?`, and `Resolve` reports that it matched no file (see *FileSystemGlobbing*). `PathResolver.ResolveDirectory`
refuses a directory (for example a root) that contains `*` or `?`, because it would become the literal base of every
rooted glob.

`PathResolver` is independent of `GlobMatcher`. Its public members let a caller resolve its own paths exactly as the
jobs will: the DictionaryMark tool resolves `--root` with `ResolveExistingDirectory` and `--config` with
`ResolvePath`, and `ConfigFile` resolves the untrusted `root` key with `ResolveDirectory` and refuses `${VAR}` with
`ContainsEnvironmentReference` when expansion is disabled. `GlobMatcher` stays internal because its matching rules are
part of how a job runs, not a separate service of the library.
