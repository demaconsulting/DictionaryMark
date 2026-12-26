### PathResolver

![Paths Subsystem Structure](PathsView.svg)

#### Purpose

`PathResolver` turns a path written by a user — in a configuration file, on a command line, or in a caller's own
settings — into a path the file system can use. It expands `${VAR}` environment-variable references and roots
relative paths at a base directory, exactly as table jobs do when they run. It deliberately allows `..` segments,
because users reference shared files outside the directory that holds their configuration; it is therefore not a
path-traversal guard, and the files that untrusted content may read or write are confined by a contained
DemaConsulting.FileScope link mode (`LinkMode.Within` or `LinkMode.Block`) instead.

`PathResolver` is a public static, stateless class of the library (namespace `DemaConsulting.DictionaryMark.Paths`)
so that a caller resolves its own paths with the same rules as the jobs: for example a trusted root folder
(`ResolveExistingDirectory`), a configuration file path (`ResolvePath`), or a root taken from untrusted text without
probing it (`ResolveDirectory`), and so that it can refuse `${VAR}` in untrusted text without reading the environment
(`ContainsEnvironmentReference`). Five members are public; `Combine`, `IsInvalidPathException` and `SortPaths` are
internal helpers used only inside the library. The lexical validation is FileScope's `FsPath.Resolve`; the host
letter-case rule for sets of paths is FileScope's `PathIdentity`, which the callers use directly.

#### Data Model

N/A - static class with no instance state. The static data is the source-generated regular expression
`\$\{([A-Za-z_][A-Za-z0-9_]*)\}` shared by expansion and detection.

#### Key Methods

**ExpandEnvironmentVariables** *(public)*: Replaces each `${NAME}` reference with the variable value.

- *Parameters*: `string path`; `string description` — caller text naming where the path came from, used in messages,
  for example `glossary path`, `output path`, `config file path`, `--root option` or `root key`.
- *Returns*: `string` — the expanded path.
- *Preconditions*: Arguments are not null.
- *Postconditions*: Every `${NAME}` reference that was in the input text is replaced by the value of that variable.
  Values are inserted literally and are not expanded again (expansion is a single pass), so the result may still
  contain `${...}` text when a variable's value itself contains it. NAME must match `[A-Za-z_][A-Za-z0-9_]*`; other `$`
  text is unchanged. The process environment is read at call time. This is not `Environment.ExpandEnvironmentVariables`,
  which expands `%NAME%`.

**ContainsEnvironmentReference** *(public)*: Reports whether a path contains a `${NAME}` reference.

- *Parameters*: `string path`.
- *Returns*: `bool` — `true` when the text contains at least one reference of the form `ExpandEnvironmentVariables`
  would expand.
- *Preconditions*: `path` is not null.
- *Postconditions*: The environment was not read, so the answer is the same whether or not the variable is defined.
  It uses the same regular expression as `ExpandEnvironmentVariables`, so what counts as a reference can never
  diverge between detection and expansion. `$NAME`, `%NAME%`, `${}`, `${1a}` and a bare `$` are not references.

The member exists so that a caller that must not let untrusted text read the environment (`ConfigFile` with
`allowEnvironmentVariables: false`) can refuse a reference without expanding it, and without the undefined-variable
error that would reveal whether the variable is set.

**ResolvePath** *(public)*: Expands `path`, takes the full path of `baseDirectory` (a relative base is taken from the
current directory), validates the combination with `FsPath.Resolve(fullBase, expanded)` and returns
`Path.GetFullPath(Path.Combine(fullBase, expanded))`. Used for literal paths: output files and configuration files.
The result is a full path with `.` and `..` collapsed. FileScope decides which path forms are refused: a Windows
drive-relative path (`C:docs`), a root-relative path (`\docs`) and a device path (`\\.\COM1`, `\\?\GLOBALROOT\...`),
because they would be resolved against a hidden per-drive folder or reach a device. The returned spelling is the
.NET one, so a share root keeps the spelling it always had (no trailing separator). No file-system access.

**ResolveDirectory** *(public)*: Resolves a directory as text only, for a folder taken from untrusted text such as a
configuration file's `root` key.

- *Parameters*: `string path`; `string baseDirectory`; `string description`.
- *Returns*: `string` — the normalized full path; the directory may or may not exist.
- *Postconditions*: No file-system access was made.

Algorithm: expand and root the path; reject the result if it contains `*` or `?`, because both are glob wildcards of
the input patterns and a folder that serves as a base is almost always a mistake when it holds one; then resolve and
validate it as `ResolvePath` does. The folder is never probed; the FileScope scope of each job decides the paths the
jobs reach through it.

**ResolveExistingDirectory** *(public)*: Resolves a trusted directory that must exist (for the DictionaryMark tool,
`--root`).

- *Parameters*: `string path`; `string baseDirectory`; `string description`.
- *Returns*: `string` — the normalized full path of the existing directory.
- *Postconditions*: The directory existed when it was checked; the check is a snapshot, not a security decision.

Algorithm: compute `ResolveDirectory`; require `Directory.Exists`, which is `false` for files and missing paths. This
is the only member that touches the file system.

**Combine** *(internal)*: Expands `path` and roots it at `baseDirectory` without normalizing it.

- *Parameters*: `string path`; `string baseDirectory`; `string description`.
- *Returns*: `string` — `Path.Combine(baseDirectory, expanded)`. An absolute expanded path is returned unchanged, so
  absolute paths ignore the base directory.
- *Postconditions*: Only `path` is expanded; `baseDirectory` is used literally, so an already resolved root is never
  expanded a second time. Segments are not normalized, because normalizing a glob would change its meaning (for
  example collapsing `**/..`) and normalization can hide a never-list path.

**SortPaths** *(internal)*: Sorts full paths with `StringComparer.OrdinalIgnoreCase` and then `StringComparer.Ordinal`
as the tie-break, so every file list has the same order on every platform and two case-distinct files have a
deterministic order. Pure.

**IsInvalidPathException** *(internal)*: Returns `true` for `ArgumentException` (other than `ArgumentNullException`),
`NotSupportedException` and `PathTooLongException`. This is the single definition of a path-validation exception.
FileScope's `PathException` derives from `ArgumentException`, so a FileScope refusal is caught by it too.
`ResolvePath`, `ResolveDirectory` and `ResolveExistingDirectory` use it, and so do the exception filters of
`JobFileAccess` and `ConfigFile` around their own path calls.

The public members carry complete XML documentation (summary, remarks, parameters, return value and exceptions), which
ApiMark turns into the API reference; their documentation does not reference the internal members or any type of the
DictionaryMark tool.

#### Error Handling

All errors with a path the user wrote are `InvalidOperationException`, one type on purpose, so a caller handles every
such problem the same way; null arguments throw `ArgumentNullException`. `ContainsEnvironmentReference` throws only
`ArgumentNullException`. The message formats are part of the public contract:

- Undefined or empty variable:
  `Environment variable '{name}' referenced by {description} '{path}' is not defined.`
- Wildcard in a directory: `{Description} '{path}' must not contain wildcard characters.` (the description is
  capitalized).
- Missing directory (`ResolveExistingDirectory` only):
  `Directory '{full}' specified by {description} '{path}' does not exist.`
- Malformed, overlong, drive-relative, root-relative or device path (a path-validation exception from
  `FsPath.Resolve` or `Path.GetFullPath`, for example a null character): `Invalid {description} '{path}': {reason}`,
  with the original exception as the inner exception.

Callers either return the message as a per-job error (`JobFileAccess` for `DictionaryGenerator`) or throw it before any
job runs (`ConfigFile` adds its `Config file '{path}': ` prefix; the DictionaryMark tool's
`Context` lets it stop the run).

#### Dependencies

- **FileScope** — runtime OTS item; `FsPath.Resolve` validates every resolved path (see *FileScope*).
- .NET base class library path, regular-expression and environment APIs.

#### Callers

- **JobFileAccess** — `ExpandEnvironmentVariables` for the input patterns (description `glossary path`) and the output
  file (description `output path`), `ResolvePath` for the output file, `IsInvalidPathException` in its exception
  filters, and `SortPaths` for a job's input files.
- **ConfigFile.Load** — `ResolveDirectory` and `Combine` for the `root` key, `ContainsEnvironmentReference` for the
  root, input and output text when environment references are not allowed, and `IsInvalidPathException` for the
  configuration file path.
- **Library callers** — any of the five public members.
- **Context.Create** (DictionaryMark tool) — the public `ResolvePath` for `--config` and `ResolveExistingDirectory`
  for `--root`, both against the working directory.
