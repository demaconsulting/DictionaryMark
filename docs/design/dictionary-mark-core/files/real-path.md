### RealPath

![Files Subsystem Structure](FilesView.svg)

The `RealPath` unit is the only place in the DictionaryMarkCore library that asks the operating system directly
about files. It is adapted from CanvasNet's `RealPath` unit and comprises five internal source files in the
`DemaConsulting.DictionaryMark.Files` namespace:

- `RealPath.cs` - `RealPath` (internal static partial class): the dispatch per operating system, the open, the handle
  facts (`HandleFacts`), the real location of a folder, short-name expansion, the path comparison rules, and the
  stored-case spelling of a path (`GetExactPathName`)
- `RealPath.Windows.cs` - the Windows facts of an open handle, and whether a path is a network location
- `RealPath.Unix.cs` - the Linux facts of an open handle
- `NativeMethods.cs` - `NativeMethods` (internal static class): the private `DllImport` declarations and the wrappers
  that add buffer growth, prefix stripping, error translation, and structure offsets
- `FileOpenHooks.cs` - `FileOpenHooks` (internal sealed class): the test seams around the open (`BeforeOpen`, `Open`,
  `AfterOpen`, `RealPathOf`, `IsRegularFileOf`, `DirectoryLocationOf`)

#### Purpose

A file-access decision is free of races only when it is made about the file that is read, so the real path must come
from the open handle rather than from the name. .NET has no API for this (`FileSystemInfo.LinkTarget` and
`ResolveLinkTarget` work by name, and the path of a `SafeFileHandle` is internal), so this unit asks the operating
system. It also opens files without blocking on Linux and macOS and tells a regular file from a directory, a device or
a named pipe, which .NET cannot do for an open handle either.

The unit's behavior is specified by the `DictionaryMarkCore-RealPath-*` requirements (`FinalPath`, `Unavailable`,
`RegularFile`, `NonBlockingOpen`, `CanonicalDirectory`, `NetworkLocation`, `Comparison`, and `ExactCase`) in
`docs/reqstream/dictionary-mark-core/files/real-path.yaml`.

#### Data Model

**`HandleFacts`** (readonly record struct): `IsRegularFile` (`bool?`) and `FinalPath` (`string?`); `null` means the
platform cannot tell. **`KeyComparer`**: the comparer of every cache or set keyed by a path in the subsystem (the
resolver's outcome and folder-location caches and the anchor locations of a pre-open snapshot) - `Ordinal` on every
platform, so paths that differ only in letter case are never one entry. **`PathComparison`** (private): the comparison
of the as-written pre-filter `IsUnder` only - `OrdinalIgnoreCase` on Windows and macOS, `Ordinal` elsewhere; it never
decides and never keys a cache. Real paths are always compared `Ordinal`, after both sides are brought to the letter
case stored on disk (`GetExactPathName`), because whether a folder is case-sensitive cannot be told reliably (a Windows
folder, a macOS volume and a Linux folder can each be either). The unit is stateless except for one cached flag in
`NativeMethods` that remembers whether the C library exports `fstat`.

#### Key Methods

- `OpenForRead` - Windows: `File.OpenHandle` read-only with read, write and delete sharing. Linux and macOS:
  `open` with `O_RDONLY | O_NONBLOCK | O_NOCTTY | O_CLOEXEC` (the values of each system).
- `Inspect` (type) - Windows: `GetFileType` is `FILE_TYPE_DISK` and the handle is not a directory. Linux: `fstat`, with
  `S_IFMT` equal to `S_IFREG`. macOS: `vst_mode` from `proc_pidfdinfo`.
- `Inspect` (path) - Windows: `GetFinalPathNameByHandleW` (normalized name, DOS volume). Linux: the link of
  `/proc/self/fd/<fd>`. macOS: `vip_path` from `proc_pidfdinfo`.
- `TryGetCanonicalDirectory` - Windows: `CreateFileW` with backup semantics and no access rights, then the final path
  of that handle. Linux: `open` with `O_PATH | O_CLOEXEC` (no read permission needed), then the `/proc` link. macOS:
  `realpath(3)` with a caller-owned buffer of `PATH_MAX` (1024) bytes; it resolves by name and needs only search
  permission on the components, never read permission, so a folder that may be searched but not read (execute-only)
  has a real location too. `NULL` (failure) is no location.
- `IsNetworkLocation` - Windows only (`false` elsewhere): a path that starts with `\\` and is not in a device
  namespace (`\\.\`, `\\?\`) is a UNC path, and so is `\\?\UNC\`; an ordinary extended-length drive path (`\\?\Z:\`)
  is classified by its drive; a path on a drive whose `DriveInfo.DriveType` is `Network` (a mapped
  network drive) is a network location too, so a host working on `Z:\` keeps working; a drive that cannot be asked is
  treated as local. The classification is in an internal overload
  `IsNetworkLocation(string fullPath, Func<string, DriveType> driveTypeOf)`, which asks the given probe for the drive
  type of the path's root; the production method delegates to it with `root => new DriveInfo(root).DriveType`. A
  mapped drive cannot be created on CI, so the mapped-drive branch is tested through the overload with a probe that
  stands in for `DriveInfo` (it reports `Network` or `Fixed` for the drive).
- `IsWindowsDeviceNamespace` - pure text: the path starts with `\\.\`, `\\?\` or `\??\` (either slash).
- `IsOrdinaryExtendedPath` - pure text: `\\?\` followed by a drive (`\\?\C:` or `\\?\C:\...`) or a volume GUID
  (`\\?\Volume{GUID}` or `\\?\Volume{GUID}\...`, the GUID in the 36-character form); the one rule the resolver uses to
  exempt an extended-length directory, and that `UnderRoots` uses to reject any other device-namespace root.
- `ExpandShortNames` - Windows: `GetLongPathNameW`; elsewhere the path is returned unchanged.

Per system:

- **Windows**: the final path buffer starts at 512 characters and grows to the size the call asks for (at most 32,768);
  `\\?\UNC\` becomes `\\` and the `\\?\` prefix is stripped from a drive path; any other spelling (which the
  `VOLUME_NAME_DOS` flag should never yield) is no path (unknown, fail closed). The result resolves symbolic links,
  junctions, substituted and mapped drives, and short (8.3) names.
- **Linux**: `open` is imported without its optional mode argument, which is only read with `O_CREAT` (never passed),
  so the call is correct on every ABI; `EINTR` is retried. `errno` maps to the framework's exceptions (`ENOENT` to
  `FileNotFoundException`, `ENOTDIR` to `DirectoryNotFoundException`, `EACCES`/`EPERM` to
  `UnauthorizedAccessException`, `ENAMETOOLONG` to `PathTooLongException`, others to `IOException`). The flags are
  `O_NONBLOCK` 0x800, `O_NOCTTY` 0x100, `O_CLOEXEC` 0x80000, `O_PATH` 0x200000 (x64 and Arm64). `fstat` fills a
  256-byte `struct stat` buffer; on x64 `st_nlink` is 64 bits at offset 16 and `st_mode` 32 bits at offset 24, on Arm64
  (the generic layout) `st_mode` is at offset 16 and `st_nlink` 32 bits at offset 20 (other architectures: type and
  link count unknown); where an older glibc does not export `fstat`, `__fxstat` is used with `_STAT_VER` 1 (x64) or 0
  (Arm64). The `/proc` link is read before `fstat`; a file whose link count is zero (deleted while open), whose link
  count is unknown, or whose link does not start with `/` has no path. Deletion is never inferred from the `(deleted)`
  suffix Linux appends, because a live file may carry that text in its name; the link text is kept verbatim.
- **macOS**: `proc_pidfdinfo(pid, fd, PROC_PIDFDVNODEPATHINFO = 2, buffer, 1200)` fills `struct vnode_fdinfowithpath`:
  `proc_fileinfo` (24 bytes) followed by `vnode_info_path` (`vnode_info` of 152 bytes - `vinfo_stat` 136, `vi_type`,
  `vi_pad`, `vi_fsid` - and a 1024-byte path). The mode (16 bits) is at offset 28 and the NUL-terminated UTF-8 path at
  offset 176. The structure has no pointer- or `long`-sized field, so the layout is the same on x64 and Arm64; a call
  that fills fewer than 1200 bytes gives no path, and the type then comes from `fstat` (on Arm64, whose `struct stat`
  has the 16-bit `st_mode` at offset 4), so a device or named pipe is still recognized. The flags are `O_NONBLOCK` 0x4,
  `O_NOCTTY` 0x20000, `O_CLOEXEC` 0x01000000 (`OpenNonBlocking` ignores its `pathOnly` argument on macOS, which has no
  `O_PATH`; folders are canonicalized with `realpath` instead). `realpath` is imported non-variadic as
  `realpath(byte[] path, byte[] resolved)` returning a pointer; the result is decoded as UTF-8 up to the first NUL of
  the caller's buffer, and nothing is freed. Paths are compared in Unicode composed form.
- **Other systems**: `File.OpenHandle` (blocking) and unknown facts; a restrictive policy then fails closed.
- `NativeMethods.WithDescriptor` is the one place that reads the raw descriptor of a handle (for the C calls and the
  `/proc` link), inside `DangerousAddRef`/`DangerousRelease`, so the descriptor cannot be closed and reused meanwhile.
- `IsUnder(path, root)` implements the as-written pre-filter: the separator is the boundary, trailing separators do
  not matter, and components are compared whole under `PathComparison`. `CommonAncestor` finds the deepest folder two
  paths share by whole components compared `Ordinal` on every platform, because `no-symlinks` trusts that folder: a
  component that differs only in letter case is not shared (on a case-insensitive folder this only makes the shared
  folder shallower, so more of the path is checked). `IsUnderExactly(path, root)` and `PathsEqualExactly` apply the
  same rules to real paths with an `Ordinal` comparison on every platform (in Unicode composed form on macOS); both
  arguments must already be in stored case. In these three exact comparisons a Windows drive letter is upper-cased on
  both sides first (`UpperDriveLetter`), because `c:` and `C:` always name the same drive; every component after the
  root stays exact.
- `GetExactPathName(path)` - a .NET-only helper (no native call) that spells a path in the letter case stored on disk.
  The path is made full (`Path.GetFullPath`); a root keeps its spelling except a drive letter, which is upper-cased
  (`c:\` to `C:\`), so `/` and UNC roots (server and share names) are kept as written. Each other component is
  resolved recursively from the root down: when its parent folder does not exist, the name is kept as written (with
  the existing part above still normalized); otherwise the parent is listed for the name with
  `EnumerationOptions { MatchCasing = CaseInsensitive, MatchType = Simple, IgnoreInaccessible = true,
  AttributesToSkip = 0 }`, and the entries are filtered to those equal to the name ignoring case (dropping wildcard
  and short-name matches). An entry equal to the name exactly wins (several entries differing only in case means a
  case-sensitive folder). A single entry in another case is used only when the name as written also exists
  (`Path.Exists`), which is how a case-insensitive folder resolves it; on a case-sensitive folder that spelling is a
  missing entry and is kept as written, so a missing folder is never mapped onto an existing folder whose name
  differs only in case. The result differs from the full path only in letter case, so comparing two results exactly
  is never looser than comparing the inputs ignoring case. Links are not resolved. It reads the file system by name,
  but it changes nothing and its answer only affects letter case.

**Imports**: `kernel32.dll` with `DefaultDllImportSearchPaths(System32)` and explicit `CharSet.Unicode`; `libc` (the
runtime maps it to the C library on Linux and to `/usr/lib/libc.dylib`, which re-exports `libSystem`, on macOS) with
`SafeDirectories`. The macOS imports are `open`, `proc_pidfdinfo`, `fstat` (fallback for the type), and `realpath`.
Strings for the C library are passed as NUL-terminated UTF-8 byte arrays; no unsafe code is used.

#### Error Handling

`OpenForRead` throws the framework's file exceptions so callers tell a missing file from an unreadable one. `Inspect`,
`TryGetCanonicalDirectory`, and `ExpandShortNames` never throw for a platform failure: a failing or missing native call
(`IOException`, `UnauthorizedAccessException`, `ExternalException`, `DllNotFoundException`,
`EntryPointNotFoundException`) yields unknown facts or no location, and the caller decides (fail closed for a
restrictive policy). `GetExactPathName` throws `ArgumentException` for an invalid path and lets an `IOException` or
`UnauthorizedAccessException` of the listing propagate (a parent that may not be listed yields no entries, so its
names are kept); a policy that calls it is denied by the resolver when it throws (fail closed).

#### Dependencies

- **.NET base class library** - `System.IO`, `System.Runtime.InteropServices`, `Microsoft.Win32.SafeHandles`.
- **Operating system** - `kernel32.dll` (Windows), the C library and `/proc` (Linux), the C library / `libSystem`
  (macOS). These are platform components present on every supported system, not packages.

#### Callers

`FileReferenceResolver` (open and handle facts, and the real location of the deepest existing folder of an output) and
`FileAccessPolicy` (comparison, stored-case spelling, real folder locations, short names). The tests reach the unit
through the library's `InternalsVisibleTo` grant to its own test project (`DemaConsulting.DictionaryMark.Core.Tests`).
