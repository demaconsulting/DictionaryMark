### RealPath

The `RealPath` unit (`RealPath`, `NativeMethods` and `FileOpenHooks`) is verified with unit tests in
`RealPathTests.cs`, adapted from CanvasNet's; the seams in `FileOpenHooks` are exercised by the resolver tests (see
*FileReferenceResolver Verification*).

#### Verification Approach

The unit is verified against the real operating system, because its purpose is to call it: real temporary files and
folders are opened with `RealPath.OpenForRead`, and the facts reported by `RealPath.Inspect` and
`RealPath.TryGetCanonicalDirectory` are compared with what the test created. The tests reach the internal unit through
the library's `InternalsVisibleTo` grant. Every scenario that exists on one operating system only runs there and skips
elsewhere with the reason; the CI matrix (Windows, Linux and macOS) runs each of them, and the requirements link them
with source filters, so only runs on the right system count. The one substitute for the operating system is the
drive-type probe of the internal `IsNetworkLocation(fullPath, driveTypeOf)` overload: a mapped network drive cannot be
created on CI, so a test probe stands in for `DriveInfo` and reports the drive type of the path's root. The named-pipe
open runs with no time limit and no
duration is asserted: an open that blocked would never return, which the time limit of the CI job reports.

#### Test Environment

- **Files**: per-test temporary directories, deleted by the test; `/dev/null` on Linux and macOS. No file-system or
  system setting is changed: the letter-case scenarios use the temporary folder as it is, never switch its case
  sensitivity, and base their expectations on its observed case behavior (whether a name in another letter case
  resolves), not on the operating system.
- **Tools**: `mkfifo` (Linux and macOS) for named pipes; `cmd.exe` (Windows) for junctions and short names;
  `mountvol.exe` (Windows) for the volume GUID path.

#### Acceptance Criteria

- All tests in `RealPathTests.cs` that run on an operating system pass there with zero failures.
- No test is marked as an expected failure. A test may skip only in these bounded cases, each with its reason, and
  each requirement links its tests with the source filter of the systems where they run, so the CI result of those
  systems is the evidence (ReqStream counts a skipped test as not executed): a scenario that exists on one operating
  system only (Windows-only, Linux-only, macOS-only, or Linux and macOS only) skips on the others; a scenario that
  needs a directory link skips when the host cannot create one (not expected on CI); the short-name scenarios skip
  where the volume creates no short (8.3) names; the execute-only scenario skips where permissions are not enforced
  (when the tests run as root); and the letter-case scenario skips where the temporary folder is case-insensitive.
- Every `DictionaryMarkCore-RealPath-*` requirement has at least one passing test scenario on each system it names.
- A wrong or missing real path where the system can tell it, a real path for a deleted file, a device or pipe reported
  as a regular file, or a blocked open constitutes a failure.

#### Test Scenarios

**RealPath_Inspect_PlainFile_ReportsItsCanonicalPathAndARegularFile**: Validates that a plain file opened for reading is
a regular file whose final path is its full path in the real location of its folder. This scenario is tested by
`RealPath_Inspect_PlainFile_ReportsItsCanonicalPathAndARegularFile`.

**RealPath_Inspect_FileThroughADirectoryLink_ReportsTheTarget**: Validates that a file opened through a directory link
reports the path of the link's target. This scenario is tested by
`RealPath_Inspect_FileThroughADirectoryLink_ReportsTheTarget`.

**RealPath_Inspect_ShortNameSpelling_IsExpanded**: Validates on Windows that a file opened by its short (8.3) spelling
reports its long spelling, and that short names are expanded. Skips where the volume does not create short names. This
scenario is tested by `RealPath_Inspect_ShortNameSpelling_IsExpanded`.

**RealPath_Inspect_TempFileOnMacOS_ReportsThePrivateLocation**: Validates on macOS that the final path comes back
through `proc_pidfdinfo` in the real location of the temporary folder (`/var` and `/tmp` are links to `/private`), which
pins the offset of the path in the kernel's structure. This scenario is tested by
`RealPath_Inspect_TempFileOnMacOS_ReportsThePrivateLocation`.

**RealPath_Inspect_DeletedFile_IsUnavailable**: Validates on Linux that a file deleted after it was opened has no real
path any more (fail closed for a restrictive policy), while it is still a regular file. This scenario is tested by
`RealPath_Inspect_DeletedFile_IsUnavailable`.

**RealPath_Inspect_LiveFileNamedLikeADeletedOne_ReportsItsRealPath**: Validates that a live file whose name ends with
the text Linux appends to a deleted file's link still reports its real path, suffix included: deletion is told from the
open file, not from its name. This scenario is tested by
`RealPath_Inspect_LiveFileNamedLikeADeletedOne_ReportsItsRealPath`.

**RealPath_Inspect_DirectoryAndDevice_AreNotRegularFiles**: Validates that a device and a directory are not regular
files: on Linux and macOS both open without blocking and are reported as such; on Windows the null device is a character
device and a directory cannot be opened as a file at all. This scenario is tested by
`RealPath_Inspect_DirectoryAndDevice_AreNotRegularFiles`.

**RealPath_OpenForRead_Fifo_DoesNotBlockAndIsNotRegular**: Validates on Linux and macOS that opening a named pipe
without a writer returns at once and the handle is not a regular file. The open runs on the test thread with no time
limit: an open that blocked would never return, which the time limit of the CI job reports. This scenario is tested by
`RealPath_OpenForRead_Fifo_DoesNotBlockAndIsNotRegular`.

**RealPath_OpenForRead_MissingFileAndMissingFolder_MapToNotFoundExceptions**: Validates that a missing file and a
missing folder fail with the "not found" exceptions a caller treats as a missing candidate. This scenario is tested by
`RealPath_OpenForRead_MissingFileAndMissingFolder_MapToNotFoundExceptions`.

**RealPath_TryGetCanonicalDirectory_LinkedDirectory_ReturnsTheTarget**: Validates that the real location of a linked
folder is its target, and that a missing folder has none. This scenario is tested by
`RealPath_TryGetCanonicalDirectory_LinkedDirectory_ReturnsTheTarget`.

**RealPath_TryGetCanonicalDirectory_ExecuteOnlyDirectory_ReturnsItsLocation**: Validates on Linux and macOS that a
folder the process may search but not read (execute-only) still has a real location, the same one it has while it is
readable. Skips when permissions are not enforced (root). This scenario is tested by
`RealPath_TryGetCanonicalDirectory_ExecuteOnlyDirectory_ReturnsItsLocation`.

**RealPath_IsNetworkLocation_UncAndLocalPaths_AreClassified**: Validates on Windows that a UNC path is a network
location, while a local path and the device namespaces are not. This scenario is tested by
`RealPath_IsNetworkLocation_UncAndLocalPaths_AreClassified`.

**RealPath_IsNetworkLocation_MappedNetworkDrive_IsNetworkLocation**: Validates on Windows the mapped-drive branch
through the internal overload, with a drive-type probe standing in for `DriveInfo`: `Z:\x` and the extended-length
`\\?\Z:\x` are network locations when the probe reports `Network`, are not when it reports `Fixed`, and are treated
as local when the probe fails (`IOException`); the probe is asked with the drive root `Z:\`. Skips on Linux and macOS
(Windows only); linked with `windows@`. This scenario is tested by
`RealPath_IsNetworkLocation_MappedNetworkDrive_IsNetworkLocation`.

**RealPath_IsUnder_BoundaryIsTheSeparator**: Validates the comparison rules: a folder contains itself and what lies
below its separator but not a sibling that shares its name as a prefix, trailing separators do not matter, and the
deepest shared folder is found by whole components. This scenario is tested by
`RealPath_IsUnder_BoundaryIsTheSeparator`.

**RealPath_KeyComparer_PathsDifferingOnlyInCase_AreSeparateKeys**: Validates on path strings, without touching the
disk, that `.../Allowed/a.txt` and `.../allowed/a.txt` are not equal under the cache key comparer and are two entries
of a dictionary keyed with it, each with its own value, on every platform. This scenario is tested by
`RealPath_KeyComparer_PathsDifferingOnlyInCase_AreSeparateKeys`.

**RealPath_CommonAncestor_ComponentsDifferingOnlyInCase_AreNotShared**: Validates on path strings, without touching the
disk, that the deepest folder shared by `.../allowed/a.txt` and the base `.../Allowed` is their parent, while
`.../Allowed/a.txt` shares the base itself. This scenario is tested by
`RealPath_CommonAncestor_ComponentsDifferingOnlyInCase_AreNotShared`.

**RealPath_IsUnderExactly_StoredCasePaths_AreComparedExactly**: Validates on stored-case path strings, without touching
the disk, that real paths are compared exactly on every platform: `C:\work\ALLOWED\x` is outside `C:\work\allowed` and
`C:\work\allowed\x` is inside it (Windows), with the same for `/work/ALLOWED/x` and `/work/allowed` elsewhere; the
separator is the boundary and trailing separators do not matter. This scenario is tested by
`RealPath_IsUnderExactly_StoredCasePaths_AreComparedExactly`.

**RealPath_CommonAncestor_DriveLettersDifferingOnlyInCase_AreTheSameRoot**: Validates on Windows, on path strings
without touching the disk, that `C:\a\b` and `c:\a\c` share `C:\a`, that `C:\A\b` and `c:\a\c` share only `C:\`, and
that paths on different drives share nothing. This scenario is tested by
`RealPath_CommonAncestor_DriveLettersDifferingOnlyInCase_AreTheSameRoot`.

**RealPath_IsUnderExactly_DriveLettersDifferingOnlyInCase_AreTheSameRoot**: Validates on Windows, on path strings
without touching the disk, that `c:\root\x` is inside `C:\root` (and the reverse) and `c:\root` equals `C:\root`, while
`C:\Root\x` is outside `C:\root` and `c:\Root` does not equal `C:\root`. This scenario is tested by
`RealPath_IsUnderExactly_DriveLettersDifferingOnlyInCase_AreTheSameRoot`.

**RealPath_GetExactPathName_FolderInOtherCase_ReturnsTheStoredCaseWhereItExists**: Validates that a temporary folder
stored as `Docs` and named as `docs` is returned as `Docs` where the folder is observed to be case-insensitive, and as
`docs`, unchanged, where it is observed to be case-sensitive, because that spelling does not exist. This scenario is
tested by `RealPath_GetExactPathName_FolderInOtherCase_ReturnsTheStoredCaseWhereItExists`.

**RealPath_GetExactPathName_MissingTail_KeepsItsNamesAndNormalizesTheExistingPart**: Validates that the missing tail
`Missing/File.TXT` below an existing folder keeps its names as written while the existing part is brought to the stored
case. This scenario is tested by `RealPath_GetExactPathName_MissingTail_KeepsItsNamesAndNormalizesTheExistingPart`.

**RealPath_GetExactPathName_LowerCaseDriveLetter_IsUpperCased**: Validates on Windows that a drive letter written in
lower case is returned in upper case, for a drive root and for a path on the drive. This scenario is tested by
`RealPath_GetExactPathName_LowerCaseDriveLetter_IsUpperCased`.

**RealPath_GetExactPathName_NameWithWildcards_ReturnsTheExactEntry**: Validates on Linux and macOS that a name
containing `*` or `?` returns the entry with exactly that name, not another entry it matches as a pattern, and that a
missing name with a wildcard is kept as written. This scenario is tested by
`RealPath_GetExactPathName_NameWithWildcards_ReturnsTheExactEntry`.

**RealPath_GetExactPathName_CaseSensitiveFolder_PrefersTheExactEntry**: Validates on a case-sensitive temporary folder
(the Linux default) that, of the entries `Docs` and `docs`, the one named exactly is returned, and that the spelling
`DOCS`, which neither has, is kept as written. Skips where the temporary folder is case-insensitive. This scenario is
tested by `RealPath_GetExactPathName_CaseSensitiveFolder_PrefersTheExactEntry`.

**RealPath_IsOrdinaryExtendedPath_AcceptsOnlyDriveAndVolumeRoots**: Validates the classification of extended-length and
device-namespace paths (pure text, so it runs on every system): only `\\?\` followed by a drive or a volume GUID is an
ordinary extended-length path; every device-namespace spelling is recognized as one. This scenario is tested by
`RealPath_IsOrdinaryExtendedPath_AcceptsOnlyDriveAndVolumeRoots`.

**RealPath_IsWindowsDeviceName_RecognizesEveryReservedSpelling**: Validates that the reserved Windows device names are
recognized in every spelling Windows accepts, in a single component and anywhere in a path, and that names that merely
resemble them are not. The check is pure text, so it runs on every system. This scenario is tested by
`RealPath_IsWindowsDeviceName_RecognizesEveryReservedSpelling`.
