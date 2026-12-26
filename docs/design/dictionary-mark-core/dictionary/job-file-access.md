### JobFileAccess

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`JobFileAccess` is an internal sealed class of the Dictionary subsystem that handles every file access of one table
job through DemaConsulting.FileScope: it resolves the job's input patterns, reads its input files and writes its output
file, and reports every refusal and failure as an error of the job. It keeps the file-access rules in one place, so
`DictionaryGenerator` only orchestrates the steps of a job.

Its guarantees are:

- every judged path (see *TableJob Design*, `IsJudged`) is decided by a FileScope scope built from the caller's
  `ScopeOptions`, on the opened file and not on the path text;
- the never list of DictionaryMark is applied in every link mode before any folder is listed or any file is created;
- every message about a judged path names the path as the author wrote it, never a host path.

#### Data Model

- `MaxInputBytes` (`const long`, 16 MiB): the largest judged input that is read. Being a constant, the bounded read of
  one byte more cannot overflow.
- `GlossaryPathDescription` (`const string`, `glossary path`): the description of an input pattern in the messages of
  `PathResolver`.
- `_job` (`TableJob`): the job whose files are accessed.
- `_report` (`Action<GenerationErrorKind, string>`): reports one error of the job (the generator's `JobRun.Report`).
- `_baseDirectory` (`string`): the full path of `TableJob.BaseDirectory`, the base folder of both scopes.
- `_trusted` (`Scope`): the trusted scope for the paths the job does not judge.
- `_judged` (`Scope?`): the scope from the caller's options for the judged paths; `null` when the job judges none
  (`TableJob.HasJudgedPaths` is false).
- `_shown` (`Dictionary<string, string>`, by `PathIdentity.Comparer`): the map from the full path of each judged input
  and output file to the text shown for it; exposed read-only as `Shown`, which `DictionaryGenerator.Redact` uses.
- `_reducedGuarantees` (`bool`): true once the judged scope or a judged operation reported reduced guarantees; exposed
  read-only as `ReducedGuarantees`, which `DictionaryGenerator` copies into the job's result. It starts as true when the
  judged scope has no race safety (`Scope.HasRaceSafety` is false) and only ever changes from false to true.
- `Input` (internal nested sealed record): one resolved input file with `FullPath` (the source of its entries),
  `Shown` (the text shown in messages), `Judged` and `OpenPath` (the path handed to the scope).

Invariants: both scopes have `_baseDirectory` as base folder; the scopes are owned by the instance and released by
`Dispose`; one instance serves one job and is not thread-safe.

**Two scopes per job.** The trusted scope is FileScope's trusted mode, what `Scope.Trusted(baseDirectory)` creates
(`LinkMode.Follow`, no roots), with the caller's `ReadOnly` and `Durability` copied in. It makes no locality,
race-safety or root checks, so the paths a job does not judge are read on any file system, including a container's
overlay file system and a WSL `/mnt` drive. The judged scope is the caller's options with `BaseDirectory` replaced by
the job's base folder and each root first resolved against the caller's base folder with `FsPath.Resolve`, so a relative
root such as `docs` means the same folder for every job. The link mode, the roots, `AllowHardLinks` and
`AcceptReducedGuarantees` therefore apply to the judged paths only. Every path is handed to a scope as written, after
`${NAME}` expansion, so FileScope judges the written text and the opened handle; this also keeps the Windows 8.3
short-name rule of the contained modes on the written path only, not on a short-named base or root folder.

**Reduced guarantees.** Every judged operation uses a FileScope `Try` form or a result-object form
(`Scope.TryOpenRead`, `Scope.Glob`, `Scope.TryWriteAllText`), so a contained scope created with
`AcceptReducedGuarantees` runs on a file system that is not known to be local instead of refusing it. Each report is
recorded in `_reducedGuarantees`: `PathDecision.ReducedGuarantees` and `ScopedFile.ReducedGuarantees` of a read,
`GlobResult.ReducedGuarantees` of a listing, and `PathDecision.ReducedGuarantees` of a write, whether or not the
operation was allowed. Another mounted file system inside a root (`MountCrossing`) is refused by FileScope even then.

#### Key Methods

**Open** (static): Opens the file access of one job.

- *Parameters*: `TableJob job`; `ScopeOptions fileAccess` — the caller's options; `Action<GenerationErrorKind, string>
  report`.
- *Returns*: `JobFileAccess?` — the instance, which the caller disposes, or `null` after reporting an error.
- *Algorithm*: Takes the full path of the job's base directory (an invalid base is an `InvalidPattern` error), creates
  the trusted scope, then the judged scope when the job has judged paths. A contained scope opens and holds its roots
  here; `_reducedGuarantees` starts as true when the judged scope has no race safety. When a scope cannot be created,
  the scope already opened is released and one `FileAccessDenied` error is
  reported that names no folder: `file-access-denied: The file-access settings cannot be applied: {reason}. Allow the
  file in the file-access settings, or reference a file they allow.`, with the reason from the FileScope fault:
  `an allowed folder does not exist or is not a folder` (`NotFound`), `an allowed folder is not on a file system known
  to be local` (`NetworkRefused`), `this platform cannot enforce the contained link modes` (`Unsupported`), `the
  options are not valid` (`InvalidOption`), otherwise `an allowed folder cannot be opened`.

**CheckPatterns** (static): Checks the judged input patterns of a job against the never list before any scope is
opened or any folder is listed.

- *Parameters*: `TableJob job`; `Action<GenerationErrorKind, string> report`.
- *Returns*: `bool` — `true` when every judged pattern passes; `false` after reporting the first refusal.
- *Algorithm*: Each pattern is expanded (a pattern whose expansion fails is skipped here, because the resolution that
  follows reports it); a pattern the job trusts is not checked. A judged pattern is rooted at
  `TableJob.BaseDirectoryText` and checked as text and again after `Path.GetFullPath`, because normalization can hide a
  never-list path (on Linux and macOS a leading `//` collapses to `/`). A refusal is an `InvalidPattern` error
  `Failed to resolve input pattern '{p}': The path '{p}' is not allowed: {reason}.` Touches no file.

**The never list** (`NeverListReason`, internal static): A pure text check, with backslashes counted as separators on
every platform, that refuses in this order:

1. an empty path (`the path is empty`);
2. a control character (`the path contains a control character`);
3. a device path: `\\?\`, `\\.\`, and on Windows also `\??\`, with either slash (`device paths are not permitted`);
4. a network path: any path that starts with two separators, UNC on Windows and `//host` on every OS (`network paths
   are not permitted`);
5. a colon anywhere except in the drive of an absolute Windows path, which covers an alternate data stream, a
   drive-relative path and a URL-like text (`the path contains a colon`);
6. on Windows, a reserved device name in any segment: `CON`, `PRN`, `AUX`, `NUL`, `COM0` to `COM9`, `LPT0` to `LPT9`,
   `COM` or `LPT` with a superscript 1, 2 or 3, `CONIN$` and `CONOUT$`, in any letter case, with any extension,
   trailing spaces or stream suffix (`the path names a device`).

FileScope's trusted mode allows network paths, so this rule stays DictionaryMark's and applies in every link mode.

**ResolveInputs**: Resolves the input patterns of the job to the files to read.

- *Returns*: `IReadOnlyList<Input>?` — the files in the order of `PathResolver.SortPaths`, each once by the host
  letter-case rule (`PathIdentity.Comparer`); `null` after reporting an error.
- *Algorithm*: Each pattern, in order, is expanded with `PathResolver.ExpandEnvironmentVariables(pattern, "glossary
  path")` (an undefined or empty variable is an `InvalidPattern` error with the `PathResolver` message) and parsed with
  `GlobPattern.Parse`; a parse failure is `Invalid input pattern: {FileScope message}` (`InvalidPattern`).
  - A pattern without a wildcard (`GlobPattern.HasWildcard` is false; the wildcards are `*`, `**`, `?` and `[...]`)
    names one file. It is only resolved as text with `Scope.Resolve` here and opened by `Read`, so a judged file's
    existence is decided by the scope. A judged literal is shown as written; a trusted one by its full path.
  - A wildcard pattern is listed with `Scope.Glob(PatternList.Of(pattern), GlobOptions { FollowLinks = true })`. A
    pattern that starts with `!` is listed as `./!...`, so the leading `!` stays an ordinary character and never makes
    the pattern an exclusion. Matching ignores letter case on every platform (FileScope's default). Folder links met
    during `**` are entered as the link mode allows, and each folder is entered once.
  - The first `Refused` or `Unreadable` diagnostic of the walk fails the job, so a denied match is never skipped: a
    `Refused` diagnostic of a judged pattern is a `FileAccessDenied` error `file-access-denied: The path '{entry}' was
    denied by the file-access settings: {reason}. ...` (for example a folder `../other` outside the roots, or a folder
    link `linked` in the block mode, named relative to the base folder so that no name outside the roots is revealed);
    an `Unreadable` diagnostic is a `ReadFailed` error `Failed to resolve input pattern '{p}': the folder '{entry}'
    cannot be read.`
  - A pattern that matches no file is an `InputNotFound` error `Input pattern '{p}' matched no files.`
  - A judged match is opened by its path relative to the base folder and shown that way (in full when the expanded
    pattern is absolute); a trusted match keeps its full path.
- *Postconditions*: A file reached by a trusted and a judged pattern is judged, and the first judged pattern's text is
  shown for it; every judged file is recorded in `Shown`.

**Read**: Reads the content of one input file through the scope that serves it.

- *Parameters*: `Input input` — a file from `ResolveInputs`.
- *Returns*: `byte[]?` — the bytes of the opened file that the scope approved; `null` after reporting an error.
- *Algorithm*: Opens the file with `Scope.TryOpenRead`. A `NotFound` fault is `Input file '{f}' was not found.`
  (`InputNotFound`); any other refusal is reported as described under *Error Handling*. A trusted file is read whole.
  For a judged file, in the follow mode a `FinalPath` that classifies as a network path (`FsPath.Classify`, including
  `\\?\UNC\`) is refused, which covers a local link that leads to a share
  (`... The path '{f}' is not allowed: network paths are not permitted.`); then a `Length` above `MaxInputBytes` is
  refused, and the read itself stops at `MaxInputBytes + 1` bytes in case the file grew after it was opened
  (`Failed to read file '{f}': The file '{f}' is larger than the allowed size.`).

**Write**: Writes the job's Markdown to its output file atomically.

- *Parameters*: `string markdown`.
- *Returns*: `bool` — `true` when the file was written; `false` after reporting an error.
- *Algorithm*: Expands and resolves the output path with `PathResolver` (its `InvalidOperationException` message is an
  `OutputFailed` error). A judged output is checked against the never list before anything is created
  (`Failed to write output file '{o}': The path '{o}' is not allowed: {reason}.`) and recorded in `Shown`. In the
  follow mode, a judged output whose nearest existing folder (found with `Scope.TryGetRealPath`, skipping missing
  folders, which the write creates) is on a network share is refused with `network paths are not permitted`. The text
  is then written with `Scope.TryWriteAllText`: to a temporary file next to the output that is renamed over it, with
  missing folders created, so readers never see a partial file and a symbolic link, junction or hard link at the output
  path is replaced and never written through. On Linux and macOS FileScope keeps the permissions of a replaced file
  (except the setuid, setgid and sticky bits), while the file identity (inode) and owner change.

**Printable** (internal static): Replaces each control character of a text with `?`, so a path shown in a message
cannot inject terminal control sequences. No FileScope message text and no host path is copied into a judged message.

**Dispose**: Releases both scopes, which closes the root handles of a contained scope.

#### Error Handling

Expected failures are never thrown: each is reported once through `report`, and the method returns `null` or `false`
so that the job stops. Operating-system `IOException` and `UnauthorizedAccessException` are caught; for a judged path
the message never carries the host path the system named (`The file '{f}' cannot be read.`, `a folder cannot be read`,
and on write the full path in the system text is replaced by the path as written).

Mapping of a FileScope `PathFault` for a judged path:

| Fault | Kind | Reason in the message |
| :--- | :--- | :--- |
| `OutsideRoots` | `FileAccessDenied` | `it is outside the allowed folders` |
| `LinkRefused` | `FileAccessDenied` | `it is reached through a symbolic link or junction` |
| `HardLinkRefused` | `FileAccessDenied` | `it has more than one hard link` |
| `NetworkRefused` | `FileAccessDenied` | `it is not on a file system known to be local` |
| `MountCrossing` | `FileAccessDenied` | `it is on another mounted file system` |
| `ShortName` | `FileAccessDenied` | `the path uses a short (8.3) name` |
| `Changed` | `FileAccessDenied` | `it changed while it was being checked` |
| `Denied` | `FileAccessDenied` | `the access is not allowed` |
| `NotRegularFile` | `ReadFailed` or `OutputFailed` | `The file '{f}' is not a regular file.` |
| `NotFound` on read | `InputNotFound` | `Input file '{f}' was not found.` |
| Path-form fault (`DriveRelative`, ...) | `ReadFailed`, `OutputFailed` | `The path '{f}' is not allowed: {reason}.` |
| Any other fault | `ReadFailed` or `OutputFailed` | `The file '{f}' cannot be accessed.` |

A denial of a judged path has the text `file-access-denied: The file '{f}' was denied by the file-access settings:
{reason}. Allow the file in the file-access settings, or reference a file they allow.` (`The path '{p}'` for an entry
met by a glob). A denial fault for a trusted path is never a `file-access-denied` error: it is reported as an
ordinary error of the given kind (`The file '{f}' cannot be used: {reason}.`). Read errors start with
`Failed to read file '{f}': `, output errors with
`Failed to write output file '{o}': `.

Every message about a judged path names it as written: a literal input or output as written (control characters
replaced), a glob match or a refused folder relative to the job's base folder, with `/` separators, or in full when
the expanded pattern is absolute. Messages about trusted paths keep their full paths.

#### Dependencies

- **TableJob** — Configuration subsystem; the job's input patterns, output, base directory, `BaseDirectoryText`,
  `HasJudgedPaths` and `IsJudged`.
- **PathResolver** — Paths subsystem; `ExpandEnvironmentVariables`, `ResolvePath`, `SortPaths` and
  `IsInvalidPathException`.
- **GenerationErrorKind** — Dictionary subsystem supporting type; the kind of each reported error.
- **FileScope** — runtime OTS item; `Scope`, `ScopeOptions`, `LinkMode`, `GlobPattern`, `PatternList`, `GlobOptions`,
  `GlobResult`, `PathDiagnostic`, `ScopedFile`, `PathFault`, `PathException`, `PathAccessException`, `FsPath` and
  `PathIdentity` (see *FileScope*).

#### Callers

- **DictionaryGenerator** — Dictionary subsystem; for each job calls `CheckPatterns` (for a job with judged paths),
  `Open`, `ResolveInputs`, `Read` for each file, `Shown` to redact loader and conflict messages, `Write` when the job
  has an output file, and `Dispose` when the job ends.
