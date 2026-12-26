### PathHelpers

The `PathHelpers` unit is verified with unit tests in `PathHelpersTests.cs`. The `SafePathCombine` tests exercise
the method directly with in-memory path strings and need no file-system I/O. The `CreateParentDirectory` tests use
real folders and files under the system temporary folder, because creating a folder is the behavior under test.

#### Verification Approach

`PathHelpers` has no external dependencies beyond `System.IO.Path` and `System.IO.Directory` from the .NET base class
library. No mocking or stubbing is required:

- **`System.IO.Path`** — Used directly and without interception. `SafePathCombine` normalizes paths in memory by
  string manipulation; its tests read and write no file-system state, and their inputs and expected outputs are pure
  strings, so they are deterministic and environment-independent.
- **`System.IO.Directory`** — Used directly and without interception by `CreateParentDirectory`. Its tests create a
  uniquely named folder or file (`path_helpers_test_{GUID}`) under `Path.GetTempPath()`, call the method, check the
  folders and files on disk, and delete what they created in a `finally` block. The argument-validation tests (null,
  empty and malformed paths) fail before any file-system access.

#### Test Environment

- **Temporary files**: the `CreateParentDirectory` tests need a writable system temporary folder
  (`Path.GetTempPath()`); each test uses its own uniquely named folder or file and deletes it on completion, so the
  tests do not interfere with one another or leave files behind.
- No other setup is needed beyond the standard test runner.

#### Acceptance Criteria

- All unit tests in `PathHelpersTests.cs` pass with zero failures.
- All requirements linked to the `PathHelpers` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures; none of the tests calls `Assert.Skip`.
- Every folder or file a `CreateParentDirectory` test creates is deleted when the test completes.

#### Test Scenarios

**PathHelpers_SafePathCombine_ValidPaths_CombinesCorrectly**: Verifies that a valid base path
and a simple relative path are combined and the result equals `Path.Combine(basePath,
relativePath)`, confirming the normal-operation contract. This scenario is tested by
`PathHelpers_SafePathCombine_ValidPaths_CombinesCorrectly`.

**PathHelpers_SafePathCombine_PathTraversalWithDoubleDots_ThrowsArgumentException**: Verifies
that a relative path with a leading `../` traversal causes `SafePathCombine` to throw
`ArgumentException` with "Invalid path component" in the message, blocking the traversal. This
scenario is tested by
`PathHelpers_SafePathCombine_PathTraversalWithDoubleDots_ThrowsArgumentException`.

**PathHelpers_SafePathCombine_DoubleDotsInMiddle_ThrowsArgumentException**: Verifies that a
relative path containing `/../../../` in the middle causes `SafePathCombine` to throw
`ArgumentException` with "Invalid path component" in the message. This scenario is tested by
`PathHelpers_SafePathCombine_DoubleDotsInMiddle_ThrowsArgumentException`.

**PathHelpers_SafePathCombine_AbsolutePath_ThrowsArgumentException**: Verifies that supplying
an absolute path that lies outside the base folder (`/etc/passwd` under `/home/user/project`, and on Windows
`C:\Windows\System32\file.txt` under `C:\Users\project`) as the `relativePath` argument causes
`SafePathCombine` to throw `ArgumentException` with "Invalid path component" in the message, because the
path resolves outside the base directory. This scenario is tested by
`PathHelpers_SafePathCombine_AbsolutePath_ThrowsArgumentException`.

**PathHelpers_SafePathCombine_AbsolutePathInsideBase_ReturnsIt**: Verifies that an absolute path below the base
folder is accepted and returned unchanged, because only a path that resolves outside the base is rejected.
This scenario is tested by `PathHelpers_SafePathCombine_AbsolutePathInsideBase_ReturnsIt`.

**PathHelpers_SafePathCombine_CurrentDirectoryReference_CombinesCorrectly**: Verifies that a
relative path starting with `./` is accepted and the result equals `Path.Combine(basePath,
relativePath)`. This scenario is tested by
`PathHelpers_SafePathCombine_CurrentDirectoryReference_CombinesCorrectly`.

**PathHelpers_SafePathCombine_NestedPaths_CombinesCorrectly**: Verifies that a deeply nested
relative path with multiple segments is accepted and combined correctly. This scenario is tested
by `PathHelpers_SafePathCombine_NestedPaths_CombinesCorrectly`.

**PathHelpers_SafePathCombine_EmptyRelativePath_ReturnsBasePath**: Verifies that an empty
string supplied as `relativePath` produces a result equivalent to `Path.Combine(basePath, "")`,
which resolves to the base path. This scenario is tested by
`PathHelpers_SafePathCombine_EmptyRelativePath_ReturnsBasePath`.

**PathHelpers_SafePathCombine_DotDotPrefixedName_CombinesCorrectly**: Verifies that a directory
name that starts with `..` but is not a traversal (e.g. `..data/`) is accepted and combined
correctly, confirming the traversal check is precise and does not over-reject valid names. This
scenario is tested by `PathHelpers_SafePathCombine_DotDotPrefixedName_CombinesCorrectly`.

**PathHelpers_SafePathCombine_NullBasePath_ThrowsArgumentNullException**: Verifies that
supplying `null` as `basePath` throws `ArgumentNullException`. This scenario is tested by
`PathHelpers_SafePathCombine_NullBasePath_ThrowsArgumentNullException`.

**PathHelpers_SafePathCombine_NullRelativePath_ThrowsArgumentNullException**: Verifies that
supplying `null` as `relativePath` throws `ArgumentNullException`. This scenario is tested by
`PathHelpers_SafePathCombine_NullRelativePath_ThrowsArgumentNullException`.

**PathHelpers_CreateParentDirectory_MissingFolder_CreatesFolder**: Verifies that every missing
folder of an output file path is created and the file itself is not. This scenario is tested by
`PathHelpers_CreateParentDirectory_MissingFolder_CreatesFolder`.

**PathHelpers_CreateParentDirectory_ExistingFolder_KeepsContents**: Verifies that an existing folder
and its files are left unchanged. This scenario is tested by
`PathHelpers_CreateParentDirectory_ExistingFolder_KeepsContents`.

**PathHelpers_CreateParentDirectory_FolderIsFile_ThrowsIOException**: Verifies that a path whose
parent is an existing file throws `IOException`. This scenario is tested by
`PathHelpers_CreateParentDirectory_FolderIsFile_ThrowsIOException`.

**PathHelpers_CreateParentDirectory_NullPath_ThrowsArgumentNullException**: Verifies that a null path
throws `ArgumentNullException`. This scenario is tested by
`PathHelpers_CreateParentDirectory_NullPath_ThrowsArgumentNullException`.

**PathHelpers_CreateParentDirectory_EmptyPath_ThrowsArgumentException**: Verifies that an empty or
blank path throws `ArgumentException`. This scenario is tested by
`PathHelpers_CreateParentDirectory_EmptyPath_ThrowsArgumentException`.

**PathHelpers_CreateParentDirectory_MalformedPath_ThrowsArgumentException**: Verifies that a path
with a null character throws `ArgumentException`, which callers report as an error. This scenario
is tested by `PathHelpers_CreateParentDirectory_MalformedPath_ThrowsArgumentException`.
