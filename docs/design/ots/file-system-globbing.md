## FileSystemGlobbing

Microsoft.Extensions.FileSystemGlobbing is a .NET library that provides glob-pattern file
discovery. It is used only inside the DictionaryMarkCore library, exclusively in the internal
`GlobMatcher` unit, to resolve user-supplied input patterns to concrete file paths. The
DictionaryMark tool has no direct reference to it and receives it transitively through the library.

### Purpose

Microsoft.Extensions.FileSystemGlobbing is used exclusively in `GlobMatcher` to match relative
and absolute glob patterns against the file system. Its wildcards are `*` and `**`; `?` is not a
wildcard for the matcher (see *Features Used*). It provides cross-platform-consistent matching
behavior backed by the real file system.

### Features Used

DictionaryMarkCore creates a default `Matcher`, adds one include pattern with
`Matcher.AddInclude(string)`, executes it with `Matcher.Execute(DirectoryInfoBase)` against a
`DirectoryInfoWrapper` of a base folder, and reads `PatternMatchingResult.Files`. It relies on these
features of the matcher:

- **`*` wildcard** — matches any run of characters within one name, in the base folder only
- **`**` wildcard** — matches the base folder and every folder below it
- **Relative paths** — `FilePatternMatch.Path` is the path of the file relative to the base folder,
  with `/` separators on every platform, so `GlobMatcher` combines it with the base folder to form
  the full path
- **No match** — a pattern that matches no file gives an empty `Files` collection without an error;
  `GlobMatcher` decides whether that is an error

Each feature is qualified by `test/OtsSoftwareTests/FileSystemGlobbingTests.cs` (see
*OTS Dependencies*). The same file pins three behaviors that `GlobMatcher` must allow for without
relying on them, so that a change in an upgrade is noticed:

- `?` is compared as a literal character, not as a wildcard. `GlobMatcher` treats a pattern that
  contains `?` as a glob, so such a pattern matches only a name that holds the literal `?`, and a
  strict resolution reports that it matched no file.
- The default `Matcher` compares names ignoring letter case on every platform.
- A `..` segment after a wildcard is rejected by `Matcher.AddInclude` with `ArgumentException`.

Literal paths, missing base folders, sorting and de-duplication are handled by `GlobMatcher` itself
and are not features of the package (see *GlobMatcher*).

Features not used: exclude patterns, `Matcher.Match` static helpers, custom `IFileSystem`
implementations, and file attribute filtering.

### Integration Pattern

`GlobMatcher.Resolve`, used for all generation inputs, first roots every relative pattern at a
base directory — the job's base directory: a folder the caller chose, the configuration file's
directory, or a root directory —
so the pattern reaches the matcher as an absolute pattern (see below). This supports `..` segments
anywhere before the first wildcard: `Matcher` itself accepts `..` only at the beginning of a
pattern and enumerates each parent directory for a leading `..`, which rooting avoids. A `..`
after a wildcard is still rejected by `Matcher.AddInclude` with `ArgumentException`.

For relative patterns passed directly to `GetFiles`, `GlobMatcher` creates a `Matcher` rooted at
`Environment.CurrentDirectory`:

```csharp
var matcher = new Matcher();
matcher.AddInclude(pattern);
var result = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(Environment.CurrentDirectory)));
```

For absolute patterns containing wildcards, `GlobMatcher` first extracts the non-wildcard base directory from the
pattern (normalizing any `..` segments with `Path.GetFullPath`), then creates a `Matcher` rooted at that directory with
the remaining pattern segment as the include rule. In both cases, matched relative paths are combined with the base
directory and resolved to absolute paths via `Path.GetFullPath` before being added to the results set.

### Error Handling

`GlobMatcher.GetFiles` throws `ArgumentNullException` when `patterns` is null and
`ArgumentException` when any individual pattern is null or empty; both are checked before
invoking any FileSystemGlobbing APIs. File-system errors encountered during glob execution
propagate as-is from `Matcher.Execute`. Non-matching patterns return an empty
`PatternMatchingResult.Files` collection; `GlobMatcher` treats this as a normal outcome and
returns an empty list to its caller.

### Design Constraints

- Relative patterns passed to `GetFiles` are resolved relative to `Environment.CurrentDirectory`
  at the time of the call; `Resolve` roots relative patterns at a caller-supplied base directory
  before matching.
- De-duplication (by the host path comparison rule) and sorting of the results are done by
  `GlobMatcher`, not by the package (see *GlobMatcher*).
- Only `AddInclude` is used; exclude patterns are not supported in the current design.
- The package reference is declared only in the DictionaryMarkCore project, and no
  FileSystemGlobbing type appears in the library's public API.
