## FileScope

### Verification Approach

DemaConsulting.FileScope is a runtime OTS item used by the DictionaryMarkCore library (every file access of a table job,
trusted reads of named files and path validation) and by the DictionaryMark tool (building and validating its scope
options). It is qualified by the integration tests in `test/OtsSoftwareTests/FileScopeTests.cs`, which call the package
directly, in the way the library and the tool use it: trusted and contained scopes (`Scope.Trusted`, `Scope.Contained`,
`Scope.Create`), `TryOpenRead`, `Glob` with `GlobOptions { FollowLinks = true }`, `GlobPattern.Parse`,
`TryWriteAllText`, `FsPath.Classify`, `FsPath.Resolve` and `PathIdentity.Comparer`, each against a real folder tree. No
local code is involved and nothing is mocked. Each OTS requirement in `docs/reqstream/ots/file-scope.yaml` names one
guarantee and links only these tests.

The never list, the 16 MiB limit, the mapping of faults to generation errors and the written-path messages are
DictionaryMarkCore's own rules, so they are not claimed as OTS behavior; they are verified with the `JobFileAccess`
unit (see *JobFileAccess Verification*). The tests of the consuming units, which run FileScope through the production
path, are supplemental evidence and are listed under *Supplemental Evidence*. When this OTS dependency is updated, the
version in the OTS test project is updated with the version in the DictionaryMarkCore project, and all scenarios must
pass before the update is accepted.

### Test Environment

Each test works in its own FileScope `ScratchDirectory` under the system temporary folder, which removes the tree,
links included, when the test is disposed, so the tests are independent. Folder links are created with
`ScratchDirectory.TryCreateLink` as symbolic links, falling back to a junction on Windows, which needs no privilege;
hard links are created with `LinkKind.HardLink`. The tests need no network access and run on every operating system
and target framework of the CI matrix. The contained-mode tests rely on FileScope's race-safe platform support and on
a temporary folder on a local file system, which every CI machine provides.

### Acceptance Criteria

The OTS item is accepted when every test in `FileScopeTests.cs` passes with zero failures on every platform and target
framework of the CI run. A test may be skipped only when the host cannot create the link it needs: the folder-link
tests skip with the reason when neither a symbolic link nor a junction can be created, and the hard-link tests skip
with the reason when the file system cannot hold a hard link. Every CI machine can create both, so no test is skipped
in CI. Two tests assert platform-specific behavior in one body: `FileScope_FsPath_Classify_NetworkForms` asserts the
Windows UNC form on Windows and the `//host` form on Linux and macOS, and
`FileScope_FsPath_Resolve_RelativeAgainstBaseAndDriveRelativeRefused` asserts the drive-relative refusal on Windows
only, so the CI run of each platform is the evidence for its form.

### Test Scenarios

**Trusted scope follows a folder link**: a trusted scope opens `alias/terms.yaml` through the folder link `alias` and
reads the whole file. This scenario is tested by `FileScope_Scope_TrustedThroughFolderLink_ReadsTheFile`.

**Within mode follows a link inside the roots**: a scope in `LinkMode.Within` over the scratch folder opens a file
through a folder link whose target lies under the root. This scenario is tested by
`FileScope_Scope_WithinLinkInsideRoot_Followed`.

**Within mode refuses a link leaving the roots**: a scope in `LinkMode.Within` over `root` refuses a file reached
through the folder link `root/leaving`, whose target lies outside, with the fault `OutsideRoots` or `LinkRefused`. This
scenario is tested by `FileScope_Scope_WithinLinkLeavingRoot_Refused`.

**Block mode refuses every link below a root**: a scope in `LinkMode.Block` refuses a file reached through a folder link
even when its target lies inside the root, with the fault `LinkRefused`. This scenario is tested by
`FileScope_Scope_BlockLinkBelowRoot_RefusedAsLink`.

**Hard-linked file**: a contained scope refuses a file with a second hard link (`HardLinkRefused`), while a trusted
scope reads it. This scenario is tested by `FileScope_Scope_HardLinkedFile_RefusedContainedReadTrusted`.

**Folder and missing file**: `TryOpenRead` refuses a folder with `NotRegularFile` and reports a missing file with
`NotFound`, without throwing. This scenario is tested by
`FileScope_Scope_TryOpenRead_FolderAndMissing_RefusedWithTheirFaults`.

**Missing root**: `Scope.Create` with `LinkMode.Within` and a root that does not exist throws `PathException` with the
fault `NotFound`. This scenario is tested by `FileScope_Scope_CreateWithMissingRoot_ThrowsNotFound`.

**Glob wildcards, letter case and order**: `*.yaml`, `**/*.yaml`, `a?.yaml` and `[ab]1.yaml` select the expected files,
`A2.YAML` matches the lower-case patterns, and the matches come in ordinal order of their relative paths. This scenario
is tested by `FileScope_Scope_Glob_WildcardsIgnoreCaseInOrdinalOrder`.

**Glob without a match**: a pattern that matches nothing gives no match and a `MatchCounts` entry of zero, so a caller
can require a match. This scenario is tested by `FileScope_Scope_GlobWithoutMatch_CountIsZero`.

**Glob through a folder link**: with `FollowLinks`, a trusted glob enters the folder link and reports the file once
(the second visit of the same folder is a `CycleSkipped` diagnostic), and a block-mode glob reports the link as a
`Refused` diagnostic with `LinkRefused` instead of skipping it silently. This scenario is tested by
`FileScope_Scope_GlobFollowLinks_EntersLinkOrReportsRefusal`.

**Pattern parsing**: `GlobPattern.Parse` reports no wildcard for a literal path and a wildcard for `t?rms.yaml`, and
rejects `a**b.yaml` with `PathException` and the fault `InvalidPattern`. This scenario is tested by
`FileScope_GlobPattern_Parse_WildcardsAndInvalidPattern`.

**Atomic write**: `TryWriteAllText` creates the missing folders of `docs/out/terms.md` and replaces the file on a
second write. This scenario is tested by `FileScope_Scope_TryWriteAllText_CreatesFoldersAndReplaces`.

**Write replaces a hard link**: writing to a name that is a second hard link of another file replaces the name and
leaves the other file unchanged. This scenario is tested by
`FileScope_Scope_TryWriteAllText_HardLinkAtDestination_Replaced`.

**Network path forms**: on Windows a UNC path classifies as `Network`; on Linux and macOS a path starting with `//`
classifies as an ordinary fully qualified path, which is why DictionaryMarkCore keeps its own `//host` rule; a relative
path classifies as `Relative`. This scenario is tested by `FileScope_FsPath_Classify_NetworkForms`.

**Lexical resolution**: `FsPath.Resolve` resolves `sub/../terms.yaml` against the base folder, and on Windows refuses
the drive-relative `C:terms.yaml` with `DriveRelative`. This scenario is tested by
`FileScope_FsPath_Resolve_RelativeAgainstBaseAndDriveRelativeRefused`.

**Host letter-case rule**: `PathIdentity.Comparer` treats two paths differing only in letter case as equal on Windows
and macOS and as different on Linux. This scenario is tested by `FileScope_PathIdentity_Comparer_FollowsTheHostRule`.

### Supplemental Evidence

These tests run FileScope through the production path and are verified with their consuming units: the
`JobFileAccess` unit tests (for example `JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied`,
`JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied`,
`JobFileAccess_ResolveInputs_QuestionMarkAndCharacterClass_AreWildcards` and
`JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough`), the library system tests
`DictionaryMarkCore_Generate_BlockMode_LiteralAndGlobLinksDenied`,
`DictionaryMarkCore_Generate_WithinMode_LinkInsideFollowedLinkLeavingDenied` and
`DictionaryMarkCore_Generate_ContainedMode_HardLinkedInputDenied`, and the tool tests
`Context_ReadFileAccess_EachMode_MapsOntoItsLinkMode` and
`DictionaryMark_Output_HardLinkAtOutputAsProcess_ReplacedNotWrittenThrough`.
