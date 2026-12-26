### GlobMatcher

The `GlobMatcher` unit is verified with unit tests in `GlobMatcherTests.cs`. Tests use real
temporary files and directories to exercise file-system glob matching behavior. `GlobMatcher` is internal to the
library; the tests reach it through the library's `InternalsVisibleTo` grant to its test project.

#### Verification Approach

`GlobMatcher` is an internal static class with no injectable dependencies. Tests exercise `GetFiles` and `Resolve`
directly against the real file system:

- **`Microsoft.Extensions.FileSystemGlobbing`** — The `Matcher` and `DirectoryInfoWrapper`
  types are exercised through real file-system fixtures created with `TestDirectory`
  (for multi-file directory tests) or `Path.GetTempFileName()` (for single-file tests). No
  mocking is applied; the OTS library must behave correctly against real paths.
- **File system** — Real files and directories are created as test fixtures to verify actual
  matching, deduplication, and sorting behavior. `TestDirectory` provides automatic
  cleanup for directory-based tests.

The wildcards verified are `*` and `**`. The matcher compares `?` as a literal character, so `?` is
not a wildcard; that package behavior is pinned by the OTS test
`FileSystemGlobbing_Matcher_QuestionMark_IsNotAWildcard` (see *FileSystemGlobbing Verification*) and
is not claimed by any GlobMatcher requirement.

#### Test Environment

Standard test environment. Tests use `TestDirectory` to create real file-system fixtures for glob
pattern matching. Two scenarios need more: the UNC scenario needs Windows and a reachable
administrative share of the temporary folder's drive (`\\localhost\C$`), and the case-distinct
scenarios need a case-sensitive host and temporary folder (Linux), where `TestDirectory` writes two
files whose names differ only in letter case (`WriteCaseDistinctFilesOrSkip`).

#### Acceptance Criteria

- All unit tests in `GlobMatcherTests.cs` pass with zero failures.
- All requirements linked to the `GlobMatcher` unit have at least one passing test scenario.
- No test may be marked as an expected failure. A test may skip only in these bounded cases, each with
  its reason; each is linked from its requirement with a source filter, so the CI run of that platform
  is the evidence, and ReqStream counts a skipped test as not executed, so a skip leaves the requirement
  unsatisfied rather than falsely passed:
  - `GlobMatcher_Resolve_UncPath_ResolvesOnWindows` skips on Linux and macOS (UNC paths exist only on
    Windows), and on Windows when the administrative share `\\localhost\{drive}$` cannot be reached;
    linked with `windows@` from `DictionaryMarkCore-GlobMatcher-UncPaths`.
  - `GlobMatcher_GetFiles_FilesDifferingOnlyInCase_AreBothReturned` and
    `GlobMatcher_Resolve_FilesDifferingOnlyInCase_AreBothReturned` skip on Windows and macOS, whose
    host rule treats the two names as one file by design, and wherever the temporary folder is
    case-insensitive; linked with `ubuntu@`, so the Linux CI result is the evidence.

#### Test Scenarios

**GlobMatcher_GetFiles_NullPatterns_ThrowsArgumentNullException**: Verifies that passing a
null reference as the patterns collection throws `ArgumentNullException`, confirming the null
guard is in place. This scenario is tested by
`GlobMatcher_GetFiles_NullPatterns_ThrowsArgumentNullException`.

**GlobMatcher_GetFiles_ExistingAbsolutePath_ReturnsFile**: Verifies that a single absolute
path to an existing temp file is returned as the sole result, confirming direct file resolution
without glob expansion. This scenario is tested by
`GlobMatcher_GetFiles_ExistingAbsolutePath_ReturnsFile`.

**GlobMatcher_GetFiles_NonExistentAbsolutePath_ReturnsEmpty**: Verifies that a single absolute
path to a non-existent file produces an empty result list rather than an exception, confirming
the "no match is not an error" contract. This scenario is tested by
`GlobMatcher_GetFiles_NonExistentAbsolutePath_ReturnsEmpty`.

**GlobMatcher_GetFiles_EmptyPatternList_ReturnsEmpty**: Verifies that an empty pattern list
produces an empty result list, confirming the method handles the zero-pattern edge case
gracefully. This scenario is tested by `GlobMatcher_GetFiles_EmptyPatternList_ReturnsEmpty`.

**GlobMatcher_GetFiles_NullOrEmptyPattern_ThrowsArgumentException**: Verifies that a list
containing a null element or an empty-string element throws `ArgumentException`, covering both
cases via `[Theory]`. This scenario is tested by
`GlobMatcher_GetFiles_NullOrEmptyPattern_ThrowsArgumentException`.

**GlobMatcher_GetFiles_DuplicateAbsolutePaths_DeduplicatesResults**: Verifies that passing the
same absolute path twice returns exactly one entry in the result, confirming deduplication is
applied (by the host letter-case rule). This scenario is tested by
`GlobMatcher_GetFiles_DuplicateAbsolutePaths_DeduplicatesResults`.

**GlobMatcher_GetFiles_AbsolutePathGlobPattern_ReturnsMatchingFiles**: Verifies that an
absolute path glob pattern (e.g. `C:\tmp\abc\*.yaml`) returns matching files found under a
`TestDirectory` fixture, confirming wildcard expansion works for absolute base paths. This
scenario is tested by `GlobMatcher_GetFiles_AbsolutePathGlobPattern_ReturnsMatchingFiles`.

**GlobMatcher_GetFiles_AbsolutePathGlobPattern_NoMatches_ReturnsEmpty**: Verifies that an
absolute path glob pattern pointing to a non-existent directory returns an empty list without
error. This scenario is tested by
`GlobMatcher_GetFiles_AbsolutePathGlobPattern_NoMatches_ReturnsEmpty`.

**GlobMatcher_GetFiles_RelativeGlobPattern_ReturnsMatchingFiles**: Verifies that a relative
glob pattern such as `*.yaml` matches files in `Environment.CurrentDirectory` when a matching
file exists there, and that the returned path is absolute. This scenario is tested by
`GlobMatcher_GetFiles_RelativeGlobPattern_ReturnsMatchingFiles`.

**GlobMatcher_Resolve_LiteralAndGlob_ReturnsFiles**: Literal paths and globs resolve to files. This
scenario is tested by `GlobMatcher_Resolve_LiteralAndGlob_ReturnsFiles`.

**GlobMatcher_Resolve_GlobWithNoMatch_ThrowsNamingPattern**: A glob matching nothing fails naming
the pattern. This scenario is tested by `GlobMatcher_Resolve_GlobWithNoMatch_ThrowsNamingPattern`.

**GlobMatcher_Resolve_MissingFileOrDirectory_ThrowsDistinctErrors**: Missing files and directories
give distinct errors. This scenario is tested by
`GlobMatcher_Resolve_MissingFileOrDirectory_ThrowsDistinctErrors`.

**GlobMatcher_Resolve_RelativeLiteral_ResolvesFullPath**: A relative literal resolves to a full
path. This scenario is tested by `GlobMatcher_Resolve_RelativeLiteral_ResolvesFullPath`.

**GlobMatcher_Resolve_EnvironmentVariable_IsExpandedOrFails**: `${VAR}` is expanded, and an
undefined variable fails. This scenario is tested by
`GlobMatcher_Resolve_EnvironmentVariable_IsExpandedOrFails`.

**GlobMatcher_Resolve_UncPath_ResolvesOnWindows**: On Windows, a temporary file expressed through the
local administrative share (`\\localhost\{drive}$\...`) must resolve as a literal path to exactly
one file, and a glob in the same UNC folder (`...\*.yaml`) to exactly one match. Skips with its reason
on other systems and when the share cannot be reached (see *Acceptance Criteria*). This scenario is
tested by `GlobMatcher_Resolve_UncPath_ResolvesOnWindows`.

**GlobMatcher_GetFiles_FilesDifferingOnlyInCase_AreBothReturned**: On a case-sensitive host (Linux),
`terms.yaml` and `Terms.yaml` must both be returned by `GetFiles`, once for a glob and once for the two
literal paths, in case-insensitive order with the exact order breaking the tie (`Terms.yaml` first).
This scenario is tested by `GlobMatcher_GetFiles_FilesDifferingOnlyInCase_AreBothReturned`.

**GlobMatcher_Resolve_FilesDifferingOnlyInCase_AreBothReturned**: On a case-sensitive host (Linux), the
strict `Resolve` must return both files, each once and in the same order, for the glob `*.yaml`, for
the two literal names, and for the glob together with a literal that repeats one match. This scenario
is tested by `GlobMatcher_Resolve_FilesDifferingOnlyInCase_AreBothReturned`.

**GlobMatcher_Resolve_BaseDirectory_ResolvesRelativePatterns**: A literal and a glob that are relative
to a base directory other than the working directory must resolve to the files under that base
directory. This scenario is tested by `GlobMatcher_Resolve_BaseDirectory_ResolvesRelativePatterns`.

**GlobMatcher_Resolve_LeadingParentSegmentGlob_ReturnsFiles**: `../shared/*.yaml` from a base
directory must match the file in the sibling `shared` directory. This scenario is tested by
`GlobMatcher_Resolve_LeadingParentSegmentGlob_ReturnsFiles`.

**GlobMatcher_Resolve_NestedParentSegmentGlob_ReturnsFiles**: `../../a/**/*.yaml` (a recursive glob
after two `..` segments) and `sub/../../../shared/*.yaml` (`..` after a normal segment, which the
globbing library alone rejects) must both match. This scenario is tested by
`GlobMatcher_Resolve_NestedParentSegmentGlob_ReturnsFiles`.

**GlobMatcher_Resolve_ParentSegmentLiteral_ReturnsFile**: The literal `../shared/terms.yaml` must
resolve against the base directory. This scenario is tested by
`GlobMatcher_Resolve_ParentSegmentLiteral_ReturnsFile`.

**GlobMatcher_GetFiles_RootedPathWithDotSegments_ReturnsFullyQualifiedPath**: A rooted path that contains `.` and
`..` segments must be returned as the fully qualified path of the file. This scenario is tested by
`GlobMatcher_GetFiles_RootedPathWithDotSegments_ReturnsFullyQualifiedPath`.
