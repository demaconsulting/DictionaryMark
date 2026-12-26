## Utilities

![Utilities Subsystem Structure](UtilitiesView.svg)

### Overview

The Utilities subsystem provides the tool's own helper functionality, consumed by the Cli and
SelfTest subsystems. It contains two units: `PathHelpers`, which enforces a path-traversal security
boundary when combining a trusted base path with a caller-supplied relative path and creates the
missing folder of an output file; and `TemporaryDirectory`, a disposable helper for creating and
cleaning up temporary working folders. None of these units depends on any other DictionaryMark
subsystem or on the DictionaryMarkCore library.

Path resolution and file matching are not part of this subsystem: path resolution belongs to the public Paths subsystem
of the DictionaryMarkCore library (`PathResolver`; see *Paths Design*), and file matching to the library's
`JobFileAccess` unit, which lists glob patterns through DemaConsulting.FileScope (see *JobFileAccess Design*). The two
kinds of path service differ on purpose: the library's `PathResolver` expands `${VAR}` references and deliberately
allows `..`, because users reference shared files outside the folder that holds their configuration, while
`PathHelpers.SafePathCombine` rejects any path that leaves its base folder, because it protects the tool's own temporary
files.

### Interfaces

**PathHelpers.CreateParentDirectory**: Creates the missing folder of an output file.

- *Type*: In-process .NET internal API
- *Role*: Provider — `Context` and `Validation` call it before writing the log and results files
- *Contract*: `CreateParentDirectory(string filePath)` creates every missing folder of
  `filePath` and leaves an existing folder unchanged. Throws `ArgumentNullException` for null and
  `ArgumentException` for an empty or blank path, and propagates `ArgumentException` or
  `NotSupportedException` (malformed path), `IOException`, and `UnauthorizedAccessException`;
  every caller reports them as an `Error:` message with exit code 1.
- *Constraints*: The folder of a Markdown output file is created by the library's
  `DictionaryGenerator`, not by this method.

**PathHelpers.SafePathCombine**: Enforces path-traversal security boundary.

- *Type*: In-process .NET internal API
- *Role*: Provider — `TemporaryDirectory` consumes this to enforce directory boundaries
- *Contract*: `SafePathCombine(string basePath, string relativePath)` returns the combined path,
  guaranteed to remain within `basePath`. Throws `ArgumentNullException` when either argument is
  null; throws `ArgumentException` only when the resolved path escapes the base directory, whether
  through `..` segments or as an absolute `relativePath` outside the base. An absolute `relativePath`
  that lies inside the base is accepted and returned.
- *Constraints*: No file-system I/O performed; string-level path normalization only.

**TemporaryDirectory**: Disposable temporary directory helper.

- *Type*: In-process .NET internal API
- *Role*: Provider — `Validation` consumes this for isolated per-test working directories
- *Contract*: Constructor creates a uniquely-named temporary directory under `baseDirectory` (or
  `Environment.CurrentDirectory` when not provided). `GetFilePath(string relativePath)` returns a
  safe file path inside the directory and creates intermediate directories. `Dispose()` performs
  best-effort recursive cleanup.
- *Constraints*: Must be used in a `using` block; `IOException` and `UnauthorizedAccessException`
  from `Dispose` are suppressed.

### Design

`PathHelpers.SafePathCombine` calls `Path.Combine`, resolves both paths to absolute form via
`Path.GetFullPath`, then calls `Path.GetRelativePath(base, combined)` and rejects the result if
it starts with `..` or is itself rooted (a path on another drive). The check depends only on where the
combined path resolves, so an absolute path inside the base passes and an absolute path outside it is
rejected.

`TemporaryDirectory` composes these: its constructor uses `PathHelpers.SafePathCombine` to build
the unique directory path, and `GetFilePath` delegates to `SafePathCombine` to enforce the
boundary. `PathHelpers.CreateParentDirectory` is independent of the other two.
