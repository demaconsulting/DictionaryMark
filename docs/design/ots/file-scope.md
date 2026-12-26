## FileScope

DemaConsulting.FileScope is a .NET library from DEMA Consulting that confines file access to allowed folders and link
rules, decided on the opened file and not on the path text. The DictionaryMarkCore library uses it for every file
access of its table jobs (glob listings, reads and atomic writes) and for path validation, and exposes its
`ScopeOptions` type in its public API. The DictionaryMark tool uses it to map its file-access options onto scope
options and to validate them. FileScope is produced outside the DictionaryMark program, so it is a runtime OTS item.

### Purpose

FileScope replaces the file-access engine, the glob matcher and the operating-system path code that DictionaryMarkCore
would otherwise have to maintain itself. It provides:

- three link modes that decide which files a judged path may reach: `LinkMode.Follow` (trusted: links followed, no
  roots), `LinkMode.Within` (paths and link targets must lie under a root) and `LinkMode.Block` (paths must lie under a
  root and no link below a root is followed);
- race-safe checks on the opened handle, so the bytes that are read are the bytes of the file that was approved;
- glob listing with `*`, `**`, `?` and `[...]` through the same rules;
- atomic writes that never write through a link;
- lexical path helpers (`FsPath`) and the host letter-case rule (`PathIdentity`).

### Features Used

DictionaryMarkCore and the DictionaryMark tool rely on these features of the `DemaConsulting.FileScope` namespace:

- **Scope creation** — `Scope.Create(ScopeOptions)` with `BaseDirectory`, `LinkMode`, `Roots`, `ReadOnly` and
  `Durability`; a contained scope opens and holds its roots and throws `PathException` with the fault `NotFound` for a
  root that does not exist, `PathAccessException` with `NetworkRefused` for a root on a file system not known to be
  local, and `PathException` with `Unsupported` on a platform without race-safe operations. `Scope.Trusted()` and
  `Scope.Trusted(baseDirectory)` give a trusted scope. A scope is disposed to release its root handles.
- **Trusted mode** — the follow mode reads through file and folder links.
- **Within mode** — a link whose target lies under a root is followed; a path or link that leaves every root is
  refused (`OutsideRoots` or `LinkRefused`).
- **Block mode** — every link below a root is refused (`LinkRefused`), even one that stays inside it.
- **Contained-mode refusals** — a file with more than one hard link (`HardLinkRefused`, as `AllowHardLinks` is not
  set), a file or root on a file system not known to be local (`NetworkRefused`, unless `AcceptReducedGuarantees` is
  set), another mounted file system inside a root (`MountCrossing`, refused even with `AcceptReducedGuarantees`; the
  mounted folder itself must be a root) and a Windows 8.3 short-name segment in the written path (`ShortName`).
- **Reduced guarantees** — with `ScopeOptions.AcceptReducedGuarantees` a contained scope is created over a root that is
  not on a known local file system (and, on a platform without race-safe operations, on name-based checks), and
  `Scope.HasRaceSafety` is then false. The `Try` forms and result-object forms that DictionaryMarkCore uses
  (`TryOpenRead`, `Glob`, `TryWriteAllText`) run such operations and mark them with `PathDecision.ReducedGuarantees`,
  `ScopedFile.ReducedGuarantees` or `GlobResult.ReducedGuarantees`; the convenience forms would refuse them, so the
  library never calls them on a contained scope. The tool sets the option from `--accept-reduced-guarantees`.
- **Opening and reading** — `Scope.TryOpenRead(path, out ScopedFile, out PathDecision)` refuses a folder or device
  (`NotRegularFile`) and reports a missing file (`NotFound`) without throwing; `ScopedFile` gives `Stream`, `Length`
  and `FinalPath`. `Scope.ReadAllBytes(path)` reads a trusted file whole.
- **Path resolution in a scope** — `Scope.Resolve(path)` gives the full path of a written path, and
  `Scope.TryGetRealPath(path, ...)` the real path of an existing folder.
- **Glob listing** — `GlobPattern.Parse(text).HasWildcard` tells a pattern apart from a literal path and rejects an
  invalid pattern (`**` that is not a whole segment) with `PathException`; `Scope.Glob(PatternList, GlobOptions)`
  matches `*`, `**`, `?` and `[...]`, ignoring letter case by default, with the matches in ordinal order. A pattern
  that matches nothing has a count of zero, so the caller can require a match. With `GlobOptions.FollowLinks` a folder
  link met while walking is entered as the link mode allows, each folder once (a second visit is a `CycleSkipped`
  diagnostic), and a refused link or unreadable folder is reported as a `Refused` or `Unreadable` `PathDiagnostic`
  instead of being skipped silently.
- **Atomic writes** — `Scope.TryWriteAllText(path, text, out PathDecision)` writes a temporary file next to the
  destination and renames it over the destination, creating missing folders; a link or hard link at the destination
  is replaced, never written through.
- **Path helpers** — `FsPath.Resolve(base, path)` resolves a relative path lexically and refuses a drive-relative,
  root-relative or device path; `FsPath.Classify(path)` gives the `PathForm` (for example `Network` for a UNC path on
  Windows, while on Linux and macOS a path starting with `//` is an ordinary path); `FsPath.IsUnder(root, path)`
  compares lexically; `PathIdentity.Comparer` and `PathIdentity.Comparison` follow the host letter-case rule
  (ignoring case on Windows and macOS, exact on Linux).

The features are verified through the tool's self-validation, whose `DictionaryMark_FileAccess*` and
`DictionaryMark_AtomicOutput` self-tests run real table jobs through them, and the exact letter-case comparison on Linux
through an integration test of the tool (see *FileScope Verification*).
The self-tests also use `ScratchDirectory` and its `TryCreateLink` to create the folder-link (junction on Windows,
symbolic link elsewhere) and hard-link fixtures without elevated rights, so the tool's `Validation` unit depends on
FileScope directly as well.

Features not used: `AllowHardLinks`, exclusion patterns, the write and delete operations other than
`TryWriteAllText`, the internal `OutputWriter`, and FileScope's own command-line option parsing.

### Integration Pattern

FileScope is a **public dependency** of DictionaryMarkCore: `DictionaryGenerator.Generate` and `GenerateJob` take a
`ScopeOptions`, so a consumer of the library references FileScope types directly and receives the package
transitively. The package reference is declared in the DictionaryMarkCore project without `PrivateAssets`; the
DictionaryMark tool receives it through its project reference to the library and bundles it in the tool package.
Both projects conclude its license as MIT in their `SbomMarkConclude` items, because both packages ship it.

The integration points, each declared in the SysML2 model:

- **JobFileAccess** (DictionaryMarkCore) creates, per job, a trusted scope and a scope from the caller's options with
  the job's base folder, and lists, reads and writes every file of the job through them (see *JobFileAccess Design*).
- **DictionaryGenerator** takes the caller's `ScopeOptions` and uses `PathIdentity` to compare and redact paths.
- **YamlDictionaryLoader** and **ConfigFile** read a file the caller names through `Scope.Trusted`.
- **PathResolver** validates a written path with `FsPath.Resolve`.
- **Context** (the tool) builds the run's `ScopeOptions` from `--file-access`, `--allow-root` and
  `--accept-reduced-guarantees`, creates a contained scope once to validate them, and uses `FsPath.IsUnder` and
  `FsPath.Classify` for the default and network roots.

Scope options are immutable, so the tool keeps one value per run and the library creates and disposes the scopes of
each job itself; no caller has a scope lifetime to manage. The library never enables `AllowHardLinks` or
`AcceptReducedGuarantees` on its own, so the contained modes fail closed unless the caller opts in; with the opt-in
each job reports its reduced guarantees in `JobResult.ReducedGuarantees`.

### Error Handling

FileScope reports a refusal of an operation as a `PathDecision` with a `PathFault`, or, for scope creation and path
syntax, as `PathException` (an `ArgumentException`) or `PathAccessException` (an `UnauthorizedAccessException`).
No FileScope message text and no FileScope exception crosses the result API of `DictionaryGenerator`: `JobFileAccess`
maps each fault to a `GenerationErrorKind` and its own reason phrase (see *JobFileAccess Design*), except a glob
syntax error, whose FileScope message is quoted after `Invalid input pattern: `. The tool turns the scope-creation
exceptions into usage errors that name the folder and the fix (see *Context Design*). `YamlDictionaryLoader` and
`ConfigFile` keep their documented exception types, because `PathException` derives from `ArgumentException`,
`PathAccessException` from `UnauthorizedAccessException` and `FileNotFoundException` is an `IOException`.

### Design Constraints

- The contained modes need race-safe platform support (Windows, and Linux and macOS on x64 and Arm64, with `/proc`
  on Linux); elsewhere the options cannot be applied and the tool reports a usage error.
- The contained modes allow only folders and files on a file system known to be local (on Linux ext2/3/4, XFS, Btrfs,
  F2FS, tmpfs, ramfs and ZFS); network shares, overlayfs, FUSE, FAT and exFAT, 9P (a WSL `/mnt` drive) and HFS+ are
  refused unless `AcceptReducedGuarantees` is set.
- Every atomic write (`TryWriteAllText`, in every link mode, trusted included) confirms after the rename, by file
  identity, that the destination holds the written file. On a WSL `/mnt` drive that confirmation fails, so writing an
  output there fails with `Changed` whatever the mode or the opt-in; FileScope offers no write form without the
  confirmation, so DictionaryMark documents this as a known limit.
- **Upgrade rule**: the package is referenced only by the DictionaryMarkCore project (the tool gets it through the
  library), so the self-validation of the tool runs the version that ships; an upgrade changes that reference, keeps
  the license conclusions in both `src` projects in range, requires the self-validation of every CI integration job to
  pass, and is reviewed against this design because `ScopeOptions` is part of the public API of DictionaryMarkCore.
