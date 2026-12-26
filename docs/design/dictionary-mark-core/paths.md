## Paths

![Paths Subsystem Structure](PathsView.svg)

### Overview

The Paths subsystem (namespace `DemaConsulting.DictionaryMark.Paths`) turns the paths and glob patterns that a person
wrote into paths and file lists the file system can use, with one set of rules for every caller. It contains two
units:

- `PathResolver` (public) expands `${NAME}` environment-variable references, roots relative paths at a base
  directory, resolves directories as text or with an existence check, and detects `${NAME}` references without
  reading the environment; see *PathResolver Design*.
- `GlobMatcher` (internal) resolves glob patterns (`*`, `?`, `**`) and literal paths to sorted, deduplicated lists of
  full file paths, strictly (every pattern must match); see *GlobMatcher Design*.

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
  current directory) returns the sorted, deduplicated full paths; every pattern must match. `GetFiles(patterns)`
  returns the matches without the strict check.
- *Constraints*: `..` segments are supported anywhere before the first wildcard. Throws `InvalidOperationException`
  naming the pattern or path when a pattern matches nothing, a literal path does not exist, or a variable is undefined.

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
case-insensitive `HashSet<string>` for deduplication and are sorted before returning.

`PathResolver` is independent of `GlobMatcher`. Its public members let a caller resolve its own paths exactly as the
jobs will: the DictionaryMark tool resolves `--root` with `ResolveExistingDirectory` and `--config` with
`ResolvePath`, and `ConfigFile` resolves the untrusted `root` key with `ResolveDirectory` and refuses `${VAR}` with
`ContainsEnvironmentReference` when expansion is disabled. `GlobMatcher` stays internal because its matching rules are
part of how a job runs, not a separate service of the library.
