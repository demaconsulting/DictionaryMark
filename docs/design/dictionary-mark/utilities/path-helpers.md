### PathHelpers

![Utilities Subsystem Structure](UtilitiesView.svg)

#### Purpose

`PathHelpers.SafePathCombine` combines a base path with a relative path and verifies that the
resolved result remains within the base directory, preventing path-traversal attacks; it performs
no file-system I/O, only string-level path normalization. `PathHelpers.CreateParentDirectory`
creates the missing folder of an output file before the file is written. `PathHelpers` is an
internal static class of the tool.

`PathHelpers` is a different kind of path service from the public `PathResolver` of the
DictionaryMarkCore library (see *PathResolver Design*): `PathResolver` resolves paths that users
wrote, expanding `${VAR}` and deliberately allowing `..`, while `SafePathCombine` is a security
boundary that rejects any path leaving its base folder. The tool keeps `PathHelpers` because only
its own files (temporary folders, the log file and the results file) need it.

#### Data Model

N/A - static class with no instance state.

#### Key Methods

**SafePathCombine**: Combines `basePath` and `relativePath` and returns the result when it stays
within `basePath`.

- *Parameters*: `string basePath` — the trusted base directory path; `string relativePath` — the
  caller-supplied path to combine, usually relative; an absolute path is accepted when it lies inside
  `basePath`.
- *Returns*: `string` — the combined path (in original, non-resolved form) when the check passes.
- *Preconditions*: `basePath` and `relativePath` are non-null.
- *Postconditions*: Returns a path that, when resolved to absolute form, remains within `basePath`.
  Throws on any escape attempt or invalid input.

Steps: (1) Validate that neither argument is null (throws `ArgumentNullException`). (2) Combine
the paths with `Path.Combine`. (3) Resolve both the base path and the combined path to absolute
form via `Path.GetFullPath`. (4) Call `Path.GetRelativePath(base, combined)` — if the result
starts with `..` or is rooted, the combined path escapes the base and `ArgumentException` is
thrown. (5) Return the combined path when the check passes.

Because `Path.Combine` returns `relativePath` unchanged when it is absolute, an absolute `relativePath` is
judged only by where it resolves: one inside `basePath` is accepted and returned, and one outside it (for example
`/etc/passwd` under `/home/user/project`) is rejected. No rule rejects an absolute path merely for being absolute.

**CreateParentDirectory**: Creates the folder that will hold an output file.

- *Parameters*: `string filePath` — path of the output file, absolute or relative to the
  current directory.
- *Returns*: `void`.
- *Preconditions*: `filePath` is non-null and not empty or blank.
- *Postconditions*: The folder of `filePath` exists; the file itself is not created.

Steps: (1) reject a null, empty, or blank path via `ArgumentException.ThrowIfNullOrWhiteSpace`;
(2) resolve the path with `Path.GetFullPath` and take its folder with `Path.GetDirectoryName`,
returning when there is none (a root path); (3) call `Directory.CreateDirectory`, which creates
every missing folder and leaves an existing folder unchanged. The log file and the results file
pass through this method; the folder of a Markdown output file is created by the library's
`DictionaryGenerator` in the same way (`Directory.CreateDirectory` on the folder of the normalized
output path).

#### Error Handling

- `ArgumentNullException` — thrown when `basePath` or `relativePath` is null.
- `ArgumentException` — thrown when the resolved combined path escapes the base directory
  (path-traversal attempt), or when a supplied path string is otherwise invalid.
- `NotSupportedException` — thrown when a supplied path contains a format not supported by the
  current platform.
- `PathTooLongException` — thrown when the combined or resolved path exceeds the system-defined
  maximum length.

`CreateParentDirectory` throws `ArgumentNullException` for a null path and `ArgumentException` for
an empty or blank path, and propagates `ArgumentException` or `NotSupportedException` (malformed
path), `IOException` (for example, a file has the folder's name), and
`UnauthorizedAccessException` from the BCL.

All exceptions propagate to the caller; callers are expected to catch and handle or report them.
Each caller of `CreateParentDirectory` reports all four failure kinds as an `Error:` message with
exit code 1.

#### Dependencies

N/A - no dependencies on other DictionaryMark units or OTS packages; uses only `System.IO.Path`
and `System.IO.Directory` from the .NET base class library.

#### Callers

- **TemporaryDirectory** — calls `PathHelpers.SafePathCombine` on construction to build the
  unique directory path, and in `GetFilePath` to enforce the directory boundary for each
  caller-supplied relative path.
- **Context** — calls `PathHelpers.CreateParentDirectory` before opening the log file.
- **Validation** — calls `PathHelpers.CreateParentDirectory` before writing the results file.
