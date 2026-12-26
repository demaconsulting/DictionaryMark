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

Exact path comparison on a case-sensitive file system is not set up by self-validation: a self-test is never skipped,
and the temporary folder ignores letter case on Windows and macOS. It is verified by the integration test
`DictionaryMark_FileAccess_AllowRootCaseDistinctFolder_DeniesConfigJobsOutside`, which runs the built tool as a process
and is recorded from the Linux CI runs. On a file system that ignores letter case, the test skips. The reduced
guarantees of a contained scope over a folder that is not on a known local file system are not set up by
self-validation either, because the temporary folder is local. They are verified by the integration test
`DictionaryMark_FileAccess_AcceptReducedGuaranteesRootNotLocal_WarnsAndRunsJob`, which uses Linux's `/proc` (a real
file system that FileScope does not treat as local and that exists on every Linux machine) and is recorded from the
Linux CI runs; elsewhere it skips. Two guarantees have
no evidence in self-validation or the integration tests, so their claims were removed from the OTS requirements:

- The refusal of a contained scope over an allowed folder that disappears during a run. The tool checks that every
  `--allow-root` folder exists before it builds the scope, and the library maps a refused scope to `file-access-denied`
  in its own `JobFileAccess` requirement.
- The refusal of a drive-relative path on Windows. The Paths requirement that states this refusal is verified by its own
  test.

The classification of the real path of a link that leads to a network share as a network path cannot be produced on a
test machine without a network share. It is defense in depth behind DictionaryMark's own never list, which refuses a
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
results of every CI integration job, and the integration tests named above pass in the Linux CI runs. A self-test is
never skipped: a link that cannot be created fails the self-test with its reason.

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

**Hard-linked file refused in a contained mode**: in the `roots` mode, an input with a second hard link is denied with
the reason `it has more than one hard link` and its table writes nothing. This scenario is tested by
`DictionaryMark_FileAccessHardLinks`.

**Hard-linked file read in a trusted scope**: in the default `any` mode, the same input with a second hard link is read
and its table is generated. This scenario is tested by `DictionaryMark_FileAccessHardLinks`.

**Folder is not a regular file**: a folder named as an input is refused as `not a regular file`. This scenario is
tested by `DictionaryMark_FileAccessRefusals`.

**Missing file is not found**: a missing input is reported as `was not found`. This scenario is tested by
`DictionaryMark_FileAccessRefusals`.

**Glob wildcards, letter case and order**: `terms/**/*-[12].YAML` and `terms/Z?TA.yaml` select exactly
`a/alpha-1.yaml`, `b/beta-2.yaml`, `b/deep/gamma-1.yaml` and `zeta.yaml` (not `delta-9.yaml` or `epsilon-1.txt`)
although the wildcard segments differ in letter case, and with `sort: file` the entries come in the ordinal order of the
relative paths. This scenario is tested by `DictionaryMark_FileAccessGlob`.

**Glob without a match**: `terms/*.none` fails its table with `matched no files`. This scenario is tested by
`DictionaryMark_FileAccessGlob`.

**Glob enters a folder link**: in the `roots` mode, `walk/**/*.yaml` enters the folder link `walk/in`, whose target
lies inside the allowed folder, and generates its table from the file found there. This scenario is tested by
`DictionaryMark_FileAccessLinks`.

**Glob enters each folder once**: the same walk yields the file once, although the folder link `loop` inside the linked
folder leads back to that folder. This scenario is tested by `DictionaryMark_FileAccessLinks`.

**Glob reports a refused link**: in the `roots` mode, `walk-out/**/*.yaml` reports the link `walk-out/out`, which
leaves the allowed folder, as denied instead of skipping it silently, and its table writes nothing. This scenario is
tested by `DictionaryMark_FileAccessLinks`.

**Literal path or wildcard pattern**: literal inputs (`terms.yaml`, `folder`, `missing.yaml`) are opened as one file
each, so a missing one is reported as `was not found`, while wildcard patterns are listed, so one that selects nothing
is reported as `matched no files`. This scenario is tested by `DictionaryMark_FileAccessGlob` and
`DictionaryMark_FileAccessRefusals`.

**Invalid pattern**: `terms/a**/x.yaml` (a `**` that is not a whole segment) fails its table as an invalid input
pattern and writes nothing. This scenario is tested by `DictionaryMark_FileAccessGlob`.

**Atomic write**: a contained table output is written into missing folders, replaced with the new content on a second
run, and no temporary file is left beside it; a configuration file's outputs are also written into a missing folder in
the default mode. This scenario is tested by `DictionaryMark_AtomicOutput` and `DictionaryMark_ConfigTables`.

**Write replaces a hard link**: an output that is a second hard link of `keep.md` is replaced by the new output, and
`keep.md` keeps its content. This scenario is tested by `DictionaryMark_FileAccessHardLinks`.

**Local paths are not network paths**: every judged read in the default mode checks the classification of the file's
real path, and the `--allow-root` folder is classified before use; the reads of the link and hard-link self-tests and
the allowed folder of the roots self-test succeed, so local paths are not classified as network paths. This scenario is
tested by `DictionaryMark_FileAccessLinks`, `DictionaryMark_FileAccessHardLinks` and `DictionaryMark_FileAccessRoots`.

**Relative paths above the base folder**: the configuration-file paths `../shared/*.yaml` and `../out/table.md`, whose
`..` segments lead above the configuration folder, are accepted and resolved against it. This scenario is tested by
`DictionaryMark_ConfigTables`.

**Exact letter case on Linux**: with `--allow-root Site`, a table whose input or output lies in the sibling folder
`site` is denied with `file-access-denied`, while a table inside `Site` is generated. This scenario is tested by
`DictionaryMark_FileAccess_AllowRootCaseDistinctFolder_DeniesConfigJobsOutside`.

**Reduced guarantees**: on Linux, with `--accept-reduced-guarantees`, a configuration table whose allowed folder is
`/proc` reads `/proc/meminfo` instead of being refused, writes its output, exits 0, and is named in a reduced-guarantee
warning, which the tool prints only because FileScope reported the reduced guarantees. This scenario is tested by
`DictionaryMark_FileAccess_AcceptReducedGuaranteesRootNotLocal_WarnsAndRunsJob`.

### Supplemental Evidence

These tests also run FileScope through the production path and are verified with their consuming units: the
`JobFileAccess` unit tests (for example `JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied`,
`JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied`,
`JobFileAccess_ResolveInputs_QuestionMarkAndCharacterClass_AreWildcards` and
`JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough`), the library system tests
`DictionaryMarkCore_Generate_BlockMode_LiteralAndGlobLinksDenied`,
`DictionaryMarkCore_Generate_WithinMode_LinkInsideFollowedLinkLeavingDenied` and
`DictionaryMarkCore_Generate_ContainedMode_HardLinkedInputDenied`, the DictionaryMarkCore tests that depend on the
guarantees removed from the OTS requirements (`JobFileAccess_Open_MissingRoot_ReportsFileAccessDenied`,
`PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused`,
`DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded` and
`DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten`), and the tool tests
`Context_ReadFileAccess_EachMode_MapsOntoItsLinkMode` and
`DictionaryMark_Output_HardLinkAtOutputAsProcess_ReplacedNotWrittenThrough`.
