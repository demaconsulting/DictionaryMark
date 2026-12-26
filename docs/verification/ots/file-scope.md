## FileScope

### Verification Approach

DemaConsulting.FileScope is a runtime OTS item used by the DictionaryMarkCore library (every file access of a table job,
trusted reads of named files and path validation) and by the DictionaryMark tool (building and validating its scope
options). It is verified through the evidence CI already produces: the tool's self-validation
(`dictionarymark --validate --results validation-{os}-dotnet{N}.trx`), which every integration job of the CI matrix runs
with the packaged tool on Windows, Linux and macOS and on .NET 10 and 11. The self-tests
`DictionaryMark_FileAccessGlob`, `DictionaryMark_FileAccessRefusals`, `DictionaryMark_FileAccessLinks`,
`DictionaryMark_FileAccessHardLinks`, `DictionaryMark_AtomicOutput`, `DictionaryMark_FileAccessRoots` and
`DictionaryMark_ConfigTables` (see *Validation Verification*) run real configuration-file table jobs, in-process,
against real folder trees in the temporary folder, with folder links and hard links where a guarantee concerns links.
Every read, glob listing and write of those jobs goes through FileScope (`Scope.Create`, `TryOpenRead`, `Glob` with
`GlobOptions { FollowLinks = true }`, `GlobPattern.Parse`, `TryWriteAllText`, `FsPath.Classify` and `FsPath.Resolve`),
so each self-test proves the FileScope guarantees its checks depend on, in the deployment environment and with the
FileScope version that ships. No OTS test project is used for FileScope and nothing is mocked.

Three guarantees cannot be set up by self-validation, and are verified by the DictionaryMarkCore tests that depend on
them, which run FileScope through the production path: an allowed folder that disappears during a run
(`JobFileAccess_Open_MissingRoot_ReportsFileAccessDenied`), the refusal of a drive-relative path on Windows
(`PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused`, from the Windows CI runs), and exact path
comparison on a case-sensitive file system (`DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded` and
`DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten`, from the Linux CI runs). The
classification of the real path of a link that leads to a network share as a network path cannot be produced on a test
machine without a network share; it is defense in depth behind DictionaryMark's own never list, which refuses a
network path written in a configuration file from its text, so the requirement claims only that local paths are not
classified as network paths.

The never list, the 16 MiB limit, the mapping of faults to generation errors and the written-path messages are
DictionaryMarkCore's own rules, so they are not claimed as OTS behavior; they are verified with the `JobFileAccess`
unit (see *JobFileAccess Verification*). When this OTS dependency is updated, the version in the DictionaryMarkCore
project is updated, and the self-validation of every CI integration job must pass before the update is accepted.

### Test Environment

The self-tests run in the CI integration jobs (every operating system and .NET version of the matrix) with the
installed tool, and locally in `ValidationTests.cs`. They work below the system temporary folder, which must be on a
local file system, because the contained modes accept only folders on a file system known to be local; every CI machine
provides one. The link self-tests work in a FileScope `ScratchDirectory`, which removes the tree, links included,
without following the links. Folder links are created with `ScratchDirectory.TryCreateLink` as junctions on Windows,
which need no privilege, and as symbolic links on Linux and macOS; hard links are created with `LinkKind.HardLink`. No
test needs elevated rights or network access; the network pattern used by `DictionaryMark_FileAccessRefusals` is refused
from its text before any host could be contacted.

### Acceptance Criteria

The OTS item is accepted when the self-tests named above are recorded as passed in the `validation-{os}-dotnet{N}.trx`
results of every CI integration job, and the three DictionaryMarkCore tests named above pass on the platform their
requirement filters select. A self-test is never skipped: a link that cannot be created fails the self-test with its
reason.

### Test Scenarios

**Root containment**: a contained table refuses a literal input outside the allowed folder (which exists) with
`file-access-denied` and the reason `it is outside the allowed folders`, refuses a glob that starts outside the allowed
folder before listing it, and refuses an output outside the folder without creating it. This scenario is tested by
`DictionaryMark_FileAccessRefusals`, `DictionaryMark_FileAccessGlob` and `DictionaryMark_FileAccessRoots`.

**Trusted scope follows a folder link**: in the default `any` mode, a table reads `out-link/far.yaml` through a folder
link that leads outside the configuration folder. This scenario is tested by `DictionaryMark_FileAccessLinks`.

**Within mode follows a link inside the roots**: in the `roots` mode, a table reads `in-link/inside.yaml` through a
folder link whose target lies inside the allowed folder. This scenario is tested by `DictionaryMark_FileAccessLinks`.

**Within mode refuses a link leaving the roots**: in the `roots` mode, a table that reads `out-link/far.yaml` through a
folder link leading outside the allowed folder is denied with `file-access-denied` and writes nothing. This scenario is
tested by `DictionaryMark_FileAccessLinks`.

**Block mode refuses every link below a root**: in the `no-symlinks` mode, `in-link/inside.yaml` is denied with the
reason `it is reached through a symbolic link or junction`, although the link leads inside the allowed folder. This
scenario is tested by `DictionaryMark_FileAccessLinks`.

**Hard-linked file**: in the `roots` mode, an input with a second hard link is denied with the reason `it has more than
one hard link`, while the default mode reads it. This scenario is tested by `DictionaryMark_FileAccessHardLinks`.

**Folder and missing file**: a folder named as an input is refused as `not a regular file`, and a missing input is
reported as `was not found`. This scenario is tested by `DictionaryMark_FileAccessRefusals`.

**Missing root**: an allowed folder that no longer exists when a job opens its scope fails the job with
`file-access-denied` (FileScope's `NotFound` from `Scope.Create`). This scenario is tested by
`JobFileAccess_Open_MissingRoot_ReportsFileAccessDenied`.

**Glob wildcards, letter case and order**: `terms/**/*-[12].YAML` and `terms/Z?TA.yaml` select exactly
`a/alpha-1.yaml`, `b/beta-2.yaml`, `b/deep/gamma-1.yaml` and `zeta.yaml` (not `delta-9.yaml` or `epsilon-1.txt`)
although the wildcard segments differ in letter case, and with `sort: file` the entries come in the ordinal order of the
relative paths. This scenario is tested by `DictionaryMark_FileAccessGlob`.

**Glob without a match**: `terms/*.none` fails its table with `matched no files`. This scenario is tested by
`DictionaryMark_FileAccessGlob`.

**Glob through a folder link**: in the `roots` mode, `walk/**/*.yaml` enters the folder link `walk/in` and yields the
file once, although a link loop below it leads back to the same folder, and `walk-out/**/*.yaml` reports the link
`walk-out/out`, which leaves the allowed folder, as denied instead of skipping it silently. This scenario is tested by
`DictionaryMark_FileAccessLinks`.

**Pattern parsing**: literal inputs (`terms.yaml`, `folder`, `missing.yaml`) are opened as one file each, wildcard
patterns are listed, and `terms/a**/x.yaml` (a `**` that is not a whole segment) fails its table as an invalid input
pattern. This scenario is tested by `DictionaryMark_FileAccessGlob` and `DictionaryMark_FileAccessRefusals`.

**Atomic write**: a contained table output is written into missing folders, replaced with the new content on a second
run, and no temporary file is left beside it; a configuration file's outputs are also written into a missing folder in
the default mode. This scenario is tested by `DictionaryMark_AtomicOutput` and `DictionaryMark_ConfigTables`.

**Write replaces a hard link**: an output that is a second hard link of `keep.md` is replaced by the new output, and
`keep.md` keeps its content. This scenario is tested by `DictionaryMark_FileAccessHardLinks`.

**Local paths are not network paths**: every judged read in the default mode checks the classification of the file's
real path, and the `--allow-root` folder is classified before use; the reads of the link and hard-link self-tests and
the allowed folder of the roots self-test succeed, so local paths are not classified as network paths. This scenario is
tested by `DictionaryMark_FileAccessLinks`, `DictionaryMark_FileAccessHardLinks` and `DictionaryMark_FileAccessRoots`.

**Lexical resolution**: the configuration-file paths `../shared/*.yaml` and `../out/table.md` resolve against the
configuration folder with `..` collapsed, and on Windows a drive-relative path is refused. This scenario is tested by
`DictionaryMark_ConfigTables` and `PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused`.

**Exact letter case on Linux**: two input files whose names differ only in letter case are loaded as two files and named
by their own text. This scenario is tested by `DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded` and
`DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten`.

### Supplemental Evidence

These tests also run FileScope through the production path and are verified with their consuming units: the
`JobFileAccess` unit tests (for example `JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied`,
`JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied`,
`JobFileAccess_ResolveInputs_QuestionMarkAndCharacterClass_AreWildcards` and
`JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough`), the library system tests
`DictionaryMarkCore_Generate_BlockMode_LiteralAndGlobLinksDenied`,
`DictionaryMarkCore_Generate_WithinMode_LinkInsideFollowedLinkLeavingDenied` and
`DictionaryMarkCore_Generate_ContainedMode_HardLinkedInputDenied`, and the tool tests
`Context_ReadFileAccess_EachMode_MapsOntoItsLinkMode` and
`DictionaryMark_Output_HardLinkAtOutputAsProcess_ReplacedNotWrittenThrough`.
