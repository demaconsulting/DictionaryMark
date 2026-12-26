## Files

The Files subsystem is verified at subsystem level by `FilesSubsystemTests.cs`, which exercises the
`FileReferenceResolver`, `FileAccessPolicy` and `RealPath` units together through their types over real temporary
trees. Each unit is additionally verified by its own unit tests (see *FileReferenceResolver Verification*,
*FileAccessPolicy Verification* and *RealPath Verification*). The tests are adapted from CanvasNet's Files tests.

### Verification Approach

The subsystem tests use a resolver with the default policy and with combined built-in policies over real temporary
trees, the race-free check with the tree changed inside the open seams (`FileOpenHooks`, real implementations supplied
by the tests) both for a denied and for an allowed open, the paths that are refused under each built-in policy, the byte
limit, an open that fails (an open hook that throws as a locked or protected file would), the cache across equivalent
spellings (an open hook that counts the opens), the facts a denial carries, and the output-path check. No mocking is
applied at the subsystem boundary: the units call the real operating system. Only `FileAccessPolicy` is public; the
resolver and the real-path unit are internal to the library and are reached through its `InternalsVisibleTo` grant to
the test project. The consumer of the subsystem in the library, `DictionaryGenerator`, verifies in its own tests that it
maps every refusal to a `GenerationError` of its job; it does not repeat the subsystem's mechanics. The dictionarymark
tool builds a policy from its options with the public factories and verifies that in its own tests.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK in `DemaConsulting.DictionaryMark.Core.Tests`, invoked by
  `build.ps1` and the CI pipeline on Windows, Linux and macOS with .NET 10 and 11.
- **Files**: per-test temporary directories (`FileTestDirectory`), deleted by the test.
- **Links**: directory links fall back to an NTFS junction on Windows, which needs no privilege, so link and race
  scenarios run everywhere; a file symbolic link needs a privilege on Windows, so the one scenario that needs only
  it skips there with the reason.
- **Operating-system scenarios**: named pipes (`mkfifo`) and devices (`/dev/null`) on Linux and macOS, the null device
  and short (8.3) names on Windows, the `/private` location of the temporary folder on macOS, and execute-only folders
  on Linux and macOS (skipped where permissions are not enforced, as root); each skips on the other systems and is
  linked to its requirement with a source filter.

### Acceptance Criteria

- All tests in `FilesSubsystemTests.cs` pass with zero failures on each operating system of the CI matrix.
- Every Files subsystem requirement has at least one passing test scenario.
- No test is marked as an expected failure. A subsystem test may skip only in this bounded case, with the reason: the
  link and race scenarios (`FilesSubsystem_AccessPolicy_RootsAndNoSymlinksCombined_ReadsInsideAndDeniesEscapeAndLink`,
  `FilesSubsystem_RaceFreeCheck_SwapAfterOpen_DecisionFollowsTheOpenedFile` and
  `FilesSubsystem_RaceFreeCheck_AllowedOpenThenSwap_ReturnsTheOpenedFilesBytes`) skip when the host cannot create a
  directory link. Every CI machine can (an NTFS junction on Windows needs no privilege), and the race requirements link
  these tests with the `windows@`, `ubuntu@` and `macos@` source filters, so each CI platform's result is the evidence
  and a skip would leave the requirement unsatisfied.
- Platform branches inside a test (for example the Windows device-name and share-link checks, and the `/dev/zero`
  check on Linux and macOS, in the always-refused theory) are not skips: the test asserts the platform's own behavior.

### Test Scenarios

**FilesSubsystem_ReferenceResolution_RelativeDotDotAndAbsoluteReferences_AreReadUnderTheDefaultPolicy**: Validates that
relative, dot-dot and absolute references are read under the default policy, and that a missing reference is no file
rather than a failure. This scenario is tested by
`FilesSubsystem_ReferenceResolution_RelativeDotDotAndAbsoluteReferences_AreReadUnderTheDefaultPolicy`.

**FilesSubsystem_AccessPolicy_RootsAndNoSymlinksCombined_ReadsInsideAndDeniesEscapeAndLink**: Validates that roots and
no-symlinks combined read a plain file inside the root and deny an escape with dot-dot and a file reached through a link
inside the root. This scenario is tested by
`FilesSubsystem_AccessPolicy_RootsAndNoSymlinksCombined_ReadsInsideAndDeniesEscapeAndLink`.

**FilesSubsystem_ReferenceResolution_EquivalentSpellings_ReadOncePerResolver**: Validates both cache rules (one read
for equivalent spellings, and separate lookups for spellings that differ only in letter case) with an open hook that
records every open. Five spellings that normalize to the same full path (`a.txt`, `./a.txt`, `sub/../a.txt`,
`sub\..\a.txt` and the absolute path) must all return the file's content with exactly one open; the spelling `A.TXT`,
which differs only in letter case, must be a separate entry (a second open, on every platform); and a new resolver
must open the file again (a third open). This scenario is tested by
`FilesSubsystem_ReferenceResolution_EquivalentSpellings_ReadOncePerResolver`.

**FilesSubsystem_RaceFreeCheck_SwapAfterOpen_DecisionFollowsTheOpenedFile**: Validates that a change of the tree around
the open does not change the decision: it follows the file that was opened. `root/sub` is a link to an outside folder
when the file is opened; right after the open, a hook replaces the link with a real folder holding a benign file of the
same name. The resolve must still be denied (`AccessDenied`), because the opened file lies outside the root. This
scenario is tested by `FilesSubsystem_RaceFreeCheck_SwapAfterOpen_DecisionFollowsTheOpenedFile`.

**FilesSubsystem_RaceFreeCheck_AllowedOpenThenSwap_ReturnsTheOpenedFilesBytes**: Validates the bytes half of the
race-free check under `UnderRoots(root)`: right after `root/sub/a.txt` (holding `opened inside`) is opened and allowed,
an open hook moves the file away and replaces `root/sub` with a link to an outside folder holding an `a.txt` of
`outside`. The returned content must be `opened inside`, although the name now leads to the outside file. This
scenario is tested by `FilesSubsystem_RaceFreeCheck_AllowedOpenThenSwap_ReturnsTheOpenedFilesBytes`.

**FilesSubsystem_AlwaysRefused_NetworkDeviceAndNonRegularReferences_AreRefusedUnderEveryPolicy**: Validates, once for
each built-in policy (`any`, `roots`, `no-symlinks` and `roots+no-symlinks`), that a UNC and a `//host` reference are
refused as `NetworkPath`, a device-namespace path and an alternate data stream as `InvalidPath`, and a folder as
`NotARegularFile`. On Windows, the reserved device names `folder/NUL`, `folder/con.txt`, `folder/COM1` and `NUL/a.txt`
are refused as `InvalidPath` before anything is opened, and a local path whose opened file lies on a share (the real
path reported by an open hook) as `NetworkPath`. On Linux and macOS, `/dev/zero` is never read: a roots policy refuses
it by its written path before the open (`AccessDenied`, because it lies outside the root), and every other policy
refuses it as `NotARegularFile`. This scenario is tested by
`FilesSubsystem_AlwaysRefused_NetworkDeviceAndNonRegularReferences_AreRefusedUnderEveryPolicy` (one case per policy).

**FilesSubsystem_BoundedReading_SizeLimit_ReadsAtTheLimitAndRefusesALongerFile**: Validates that a file at the size
limit is read and a file one byte longer is refused as too large, while a file held open by a writer is still read. This
scenario is tested by `FilesSubsystem_BoundedReading_SizeLimit_ReadsAtTheLimitAndRefusesALongerFile`. A stream that
never ends is not a subsystem scenario: no regular file is endless, and devices and named pipes are refused as not
regular files before any byte is read; the resolver's bounded read stops such a stream after the limit plus one byte,
which *FileReferenceResolver Verification* tests at unit level.

**FilesSubsystem_BoundedReading_UnreadableFile_IsCannotReadNotMissing**: Validates, with an open hook that fails as a
locked file (`IOException`) and as a protected file (`UnauthorizedAccessException`) would, that each existing file that
cannot be opened is refused as `CannotRead` naming the reference (`locked.txt`, `protected.txt`), while a file that does
not exist is a miss (`null`). This scenario is tested by
`FilesSubsystem_BoundedReading_UnreadableFile_IsCannotReadNotMissing`.

**FilesSubsystem_ReferenceFailureReporting_DenialCarriesFactsWithoutHostPathInMessage**: Validates that a denial carries
the reference, the policy, the reason and the paths, while its message names the reference and the policy but no host
directory. This scenario is tested by
`FilesSubsystem_ReferenceFailureReporting_DenialCarriesFactsWithoutHostPathInMessage`.

**FilesSubsystem_OutputPaths_NeverListAndPolicyApplyBeforeAnyWrite**: Validates that an output path gets the never-list
rules under the default policy and the policy under a restrictive one, before anything is created: an output inside the
roots (in a folder that does not exist yet) is allowed, and an output outside them, a network output and a directory are
refused, with nothing created. This scenario is tested by
`FilesSubsystem_OutputPaths_NeverListAndPolicyApplyBeforeAnyWrite`.

**FilesSubsystem_PatternText_NeverListRefusesPatternsBeforeListing**: Validates that an input pattern gets the
never-list text rules without touching the file system: a local glob passes, a `//host/share` pattern is refused as a
network path and a URL-like pattern is refused by the colon rule. This scenario is tested by
`FilesSubsystem_PatternText_NeverListRefusesPatternsBeforeListing`.
