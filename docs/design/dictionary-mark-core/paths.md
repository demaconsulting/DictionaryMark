## Paths

![Paths Subsystem Structure](PathsView.svg)

### Overview

The Paths subsystem (namespace `DemaConsulting.DictionaryMark.Paths`) turns the paths that a person wrote into paths
the file system can use, with one set of rules for every caller. It contains one unit:

- `PathResolver` (public) expands `${NAME}` environment-variable references, roots relative paths at a base
  directory, resolves directories as text or with an existence check, detects `${NAME}` references without reading
  the environment, and provides the stable sort order of file lists; see *PathResolver Design*.

The lexical validation is DemaConsulting.FileScope's `FsPath.Resolve`, which refuses a drive-relative path (`C:docs`),
a root-relative path (`\docs`) and a device path. Glob matching is not part of this subsystem: wildcard patterns are
listed through FileScope scopes by the Dictionary subsystem's `JobFileAccess` (see *JobFileAccess Design*).

Boundaries: the subsystem does not decide which files may be read or written (that is decided by the FileScope scope
options a caller passes to `DictionaryGenerator`), allows `..` segments on purpose, and never writes anything. It
depends on no other subsystem of the library. It was the path part of the DictionaryMark tool's former Utilities
subsystem; the tool keeps its own `PathHelpers` (a path-traversal guard) and `TemporaryDirectory`.

### Interfaces

**PathResolver**: Public path resolution.

- *Type*: In-process .NET public API
- *Role*: Provider — library callers (for the DictionaryMark tool, `Context`), `ConfigFile` and `JobFileAccess`
- *Contract*: `ExpandEnvironmentVariables(path, description)`, `ContainsEnvironmentReference(path)`,
  `ResolvePath(path, baseDirectory, description)`, `ResolveDirectory(path, baseDirectory, description)` (text only,
  rejects wildcards, never probes) and `ResolveExistingDirectory(path, baseDirectory, description)` (rejects wildcards
  and missing directories). Internal to the library: `Combine(path, baseDirectory, description)` (rooted, not
  normalized), `IsInvalidPathException(exception)` and `SortPaths(paths)`.
- *Constraints*: Throws `InvalidOperationException` with a message naming the description and the path as written,
  and `ArgumentNullException` for a null argument. Only the path argument is expanded, never the base directory.
  Absolute paths ignore the base directory. Stateless and thread-safe; only `ResolveExistingDirectory` touches the file
  system.

**FsPath**: Lexical path validation from the runtime OTS item DemaConsulting.FileScope.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — `PathResolver` validates every resolved path with `FsPath.Resolve`
- *Contract*: `FsPath.Resolve(base, path)` resolves a relative path against a full base and throws `PathException`
  (an `ArgumentException`) for a path form it refuses.
- *Constraints*: See *FileScope*.

### Design

`PathResolver` expands the path (never the base directory), validates the combination with `FsPath.Resolve` and
returns the `Path.GetFullPath` spelling, so a share root keeps the spelling it always had. A FileScope refusal is a
`PathException`, an `ArgumentException`, so `IsInvalidPathException` catches it with every other path-validation
exception and the caller sees one `InvalidOperationException` (`Invalid {description} '{path}': {reason}`).
`PathResolver.ResolveDirectory` refuses a directory (for example a root) that contains `*` or `?`, because both are
glob wildcards of the input patterns and such a folder would become the literal base of every rooted pattern.

Its public members let a caller resolve its own paths exactly as the jobs will: the DictionaryMark tool resolves
`--root` with `ResolveExistingDirectory` and `--config` with `ResolvePath`, and `ConfigFile` resolves the untrusted
`root` key with `ResolveDirectory` and refuses `${VAR}` with `ContainsEnvironmentReference` when expansion is disabled.
`JobFileAccess` expands each input pattern and the output path with `ExpandEnvironmentVariables`, resolves the output
path with `ResolvePath`, and sorts the resolved input files with `SortPaths` (case-insensitive ordinal order, exact
ordinal order breaking ties), so the order is the same on every platform and two files that differ only in letter case
on Linux are both kept in a deterministic order.
