# DictionaryMarkCore

## Verification Approach

The DictionaryMarkCore library system is verified at three levels, all with xUnit v3 running under the
Microsoft Testing Platform (MTP) in the test project `test/DemaConsulting.DictionaryMark.Core.Tests/`, which
references only the library:

- **System tests** in `DictionaryMarkCoreTests.cs` (namespace `DemaConsulting.DictionaryMark.Core.Tests`) are
  written as a library consumer would write them: they use only the public API of the four public namespaces (the root
  namespace with `DictionaryMarkHelp`, `Configuration`, `Dictionary` and `Paths`), the FileScope `ScopeOptions` that
  API takes (through the test helper `TestScopes`) and the HelpCards types of the help-card members, and observe
  returned values, thrown exceptions and the files written. Each system requirement maps to
  one or more named system scenarios below.
- **Subsystem tests** (`DictionarySubsystemTests.cs`, `ConfigurationSubsystemTests.cs` and `PathsSubsystemTests.cs`)
  exercise the units of each subsystem together; see the subsystem verification sections.
- **Unit tests** (one or more `{Item}Tests.cs` files per unit, in the folder of its subsystem, or in the project root
  for `DictionaryMarkHelp`, the unit directly under the system) verify each unit in isolation; see the unit
  verification sections.

The test project folders mirror the source folders: `Dictionary/`, `Configuration/` and `Paths/`, plus
`TestSupport/` for the shared test helpers (see *DictionaryMarkCore Test Support Verification Design*). The library
grants `InternalsVisibleTo` only to this test project, so subsystem and unit tests may reach internal members (for
example `JobFileAccess` and `PathResolver.SortPaths`), while the system tests deliberately do not.

The library never writes to the console: generation results are data (`GenerationResult`, `JobResult` and
`GenerationError` with a `GenerationErrorKind`), and problems with an input the caller loads directly are documented
exceptions. The system tests therefore assert on these values and exceptions rather than on console output, and one
scenario captures the console to prove that nothing is written to it. No mocking is used at the system boundary: the
real YAML parser, FileScope scopes and file system run against files created by the test.

The dictionarymark tool relies on this system for every dictionary capability; the tool's own system tests run the
compiled tool and are described in *DictionaryMark Verification Design*.

## Test Environment

- **Test framework**: xUnit v3 under the Microsoft Testing Platform, run by `dotnet test` from `build.ps1` and the CI
  pipeline. The CI writes one TRX file per test assembly, target framework and machine, named
  `{os}_{asm}_{tfm}_{arch}.trx` (for example `windows-latest_DemaConsulting.DictionaryMark.Core.Tests_net10.0_x64.trx`).
- **Operating systems**: Windows, Ubuntu and macOS, the platforms the library requirements name, each a machine of
  the CI build matrix.
- **Runtimes**: .NET 10.0 and .NET 11.0; the test project targets `net10.0` and `net11.0`, so every test runs on both.
- **Temporary files**: every test that needs files creates a uniquely named folder with `TestDirectory` (or, where a
  hard link is needed, a FileScope `ScratchDirectory`) and deletes it on disposal; no repository file is read.
- **Environment variables**: tests of `${VAR}` expansion set a uniquely named variable in the test process and remove
  it in a `finally` block. Test classes that change process state (environment variables, the console streams) run in
  the `Sequential` collection, which is not run in parallel.
- **Runtime dependencies**: the runtime OTS packages YamlDotNet (YAML parsing), DemaConsulting.FileScope (confined
  file access, glob listing and atomic writes) and DemaConsulting.HelpCards (the help cards), which the library
  references; the tests exercise YamlDotNet only
  through the library, use FileScope directly only for the `ScopeOptions` the public API takes and for
  `ScratchDirectory` hard-link fixtures, and use HelpCards directly for host sources and its catalog checks. Their own
  verification is described in *OTS Verification*.
- **External services**: none. The library needs no network service, database or other running process; network paths
  in the tests use the reserved `.invalid` host name and are refused before any connection is attempted.
- **File-system capabilities**: the link scenarios create folder links (a symbolic link, or a junction on Windows)
  and a hard link; the contained-mode scenarios need FileScope's race-safe platform support and a temporary folder on
  a local file system, which every CI machine provides; the alternate-data-stream scenario needs NTFS on Windows; the
  size-limit scenario writes one file of 16 MiB + 1 bytes to the temporary folder.

## Acceptance Criteria

- All system tests in `DictionaryMarkCoreTests.cs` pass with zero failures on every operating system and target
  framework of the CI matrix.
- No system test may be marked as an expected failure. A system test may be skipped only in one of these bounded
  cases, each with an explicit `Assert.Skip` reason:
  - `DictionaryMarkCore_Generate_AlternateDataStreamInput_Refused` skips on Linux and macOS, because alternate data
    streams exist only on Windows (NTFS). Its requirement links it with the `windows@` source filter, so the Windows
    CI result is the evidence; a skip elsewhere leaves nothing unverified.
  - `DictionaryMarkCore_Generate_GlobMatchThroughLinkLeavingRoots_DeniedByRealPath`,
    `DictionaryMarkCore_Generate_BlockMode_LiteralAndGlobLinksDenied` and
    `DictionaryMarkCore_Generate_WithinMode_LinkInsideFollowedLinkLeavingDenied` skip only when the machine cannot
    create a folder link, and `DictionaryMarkCore_Generate_ContainedMode_HardLinkedInputDenied` and
    `DictionaryMarkCore_Generate_OutputHardLink_ReplacedNotWrittenThrough` only when it cannot create a hard link. Every
    CI machine can (a junction on Windows needs no privilege; symbolic links on Linux and macOS; hard links on every CI
    file system), so the tests run in CI; ReqStream counts a skipped test as not executed, so a skip would leave its
    requirement unsatisfied rather than falsely passed.
  - `DictionaryMarkCore_Generate_RootNotLocalWithAcceptReducedGuarantees_RunsAndReportsEachJob` skips on Windows and
    macOS, because it uses Linux's `/proc`, a real file system that FileScope does not treat as local and that exists
    on every Linux machine. Its requirement links it with the `ubuntu@` source filter, so the Linux CI result is the
    evidence.
  - Platform branches inside a test (for example `NUL` on Windows and `/dev/null` elsewhere in
    `DictionaryMarkCore_Generate_DeviceInput_Refused`) are not skips: the test asserts the platform's own behavior.
- The system tests use only the public API of the library and the FileScope types it takes.
- Every system requirement is linked to at least one passing system test in the ReqStream trace matrix, and each
  platform requirement to passing system tests from TRX files of its platform or runtime (source filters
  `windows@`, `ubuntu@`, `macos@`, `net10.0@` and `net11.0@`).
- All subsystem and unit tests of the library pass, as described in their verification sections, with only the
  bounded skips listed there.

## Test Scenarios

**LoadDictionaries**: A simple glossary and a rich glossary (part of speech, variants and a hidden term) are loaded
from their paths with `YamlDictionaryLoader.Load` and merged; both entry forms must load. This scenario is tested by
`DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading`.

**LoadDictionariesFromBytes**: An approved glossary with a plain and a rich entry, and a deprecated-terms file with and
without `where`, are each loaded from their paths and from the bytes the caller read with `File.ReadAllBytes`
(`Load(path, content)` and `LoadDeprecated(path, content)`). Both loads must give the same entries, field by field
(term, definition, part of speech, variants, visibility, use, where and source), in the same order. This scenario is
tested by `DictionaryMarkCore_LoadDictionaries_FromBytes_SameEntriesAsFromPath`.

**DictionaryFormatErrors**: Loading a malformed glossary directly must throw a `DictionaryFormatException` whose
`FilePath` is the full path of the file, whose message names that path, and whose inner exception is the parser's error,
so the caller handles invalid content without depending on the YAML parser. This scenario is tested by
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**LoadDeprecated**: A deprecated-terms file with `where` and one without it are loaded, from the path and from bytes,
with the term to use instead and the optional `where`. This scenario is tested by
`DictionaryMarkCore_LoadDictionaries_FromBytes_SameEntriesAsFromPath` and
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`.

**GenerateDeprecated**: A deprecated-terms file (`bench mode: { use: Test Mode, where: Product A }`) is generated
through a job with `Kind = Deprecated` and `Format = Table`. The written table must contain the row
`| bench mode | Test Mode | Product A |` under the deprecated-terms headers. This scenario is tested by
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`.

**DetectConflicts**: A job that reads two glossaries defining `API` differently must fail with exactly one error of
kind `Conflict` and return no Markdown. This scenario is tested by
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**CheckConflicts**: `ConflictDetector.Detect` must report no conflict for two glossaries without a shared term, and
exactly one message naming `'API'` for two glossaries that define it differently. This scenario is tested by
`DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading` and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**FormatMarkdown**: The merged entries are formatted by `MarkdownFormatter.Format` as a table sorted alphabetically
under a level-2 `Glossary` heading; the output must equal the expected table exactly, with the hidden term omitted. A
glob job without an output file must return a bullet list of both matched glossaries. This scenario is tested by
`DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading` and
`DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown`.

**FormattingOptions**: The deprecated-terms table is generated with the headers `Avoid`, `Prefer` and `Seen in`; the
header row must appear. This scenario is tested by `DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`.

**ColumnWidths**: The same table is generated with the column widths `20,50,30`; a separator of 20, 50 and 30 dashes
must appear. This scenario is tested by `DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`.

**ColumnWidthsValidation**: A terms table with three column widths must be rejected by `TableJob.ForInputs` with an
`ArgumentException` that says the table requires exactly 2 values, and a terms table with the widths `0,100` with an
`ArgumentException` saying `Column widths must be positive integers, but 0 was given.` This scenario is tested by
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**Jobs**: A job whose relative glob `glossary/*.yaml` resolves against its base folder must return the entries of both
matched files, and a configuration table's relative literal input must resolve against the configuration file's folder.
This scenario is tested by `DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown` and
`DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob`.

**JobOutput**: A job without an output file must return its Markdown with `OutputWritten` false and create no file; a
job with an output file in a folder that does not exist must create the folder and write the file. This scenario is
tested by `DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown` and
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`.

**JobIsolation**: In a run whose first jobs fail (a refused network pattern, a denied output, an oversized input, or
an input pattern that breaks a text rule), every later job must still run and succeed. This scenario is tested by
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`,
`DictionaryMarkCore_Generate_JudgedInputOverSizeLimit_FailsJobWithReadError` and
`DictionaryMarkCore_Generate_InvalidPatternText_RefusedBeforeListing`.

**InputNotFound**: A job whose literal input does not exist must fail with one error of kind `InputNotFound` and have
no Markdown, while a succeeding job of the same run still succeeds. This scenario is tested by
`DictionaryMarkCore_Generate_FailuresAndSuccesses_WriteNothingToConsole`.

**ConfigFile**: A configuration file with two tables is loaded with `ConfigFile.Load` and turned into jobs with
`TableJob.FromConfigFile`; the relative paths of each table must resolve against the file's folder, and the job
labels must name the table (`table job 2 ('docs/secret.md')`). A file with defaults and a table must give a job that
runs. This scenario is tested by `DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob` and
`DictionaryMarkCore_FromConfigFile_CallerOverrides_TakePrecedence`.

**LoadConfigConfined**: The confined configuration example of `DictionaryGenerator` is run as documented: a
configuration file in the `tools` folder of a repository, with top-level defaults, `root: ..`, an approved table, a
deprecated table and a table reaching `../outside.yaml`, is loaded with `ConfigFile.Load(path, fileAccess, false)` and
its jobs are run with the same block-mode options over the repository. The approved and deprecated tables must be
written, the third table must fail with `FileAccessDenied` and write nothing, the run must report
`1 of 3 table jobs failed.`, and neither the file nor any job may report reduced guarantees. This scenario is tested by
`DictionaryMarkCore_ConfinedConfigExample_LoadsAndGeneratesUnderConfinement`.

**ConfigRoot**: A configuration file in a `tools` folder with `root: ../repo` and a table reading `terms.yaml` and
writing `docs/terms.md` must read the input below `repo` and write `repo/docs/terms.md`, and nothing may be written
below the `tools` folder. This scenario is tested by
`DictionaryMarkCore_ConfigFile_RootKey_RelativeTablePathsResolveAgainstRoot`.

**ConfigFileErrors**: Each invalid configuration file must be rejected by `ConfigFile.Load` with an
`InvalidOperationException` whose message starts with `Config file '{full path}': ` followed by the problem: malformed
YAML (`invalid YAML: `), an unknown top-level key (`unknown key 'palette'`, and `unknown key 'unknown'`), a table
without an output (`table job 1: missing required key 'output'`) and a `root` key inside a table
(`table job 1: key 'root' is only allowed at the top level`). A problem inside a table names the table; a top-level
problem names only the file and the key. This scenario is tested by
`DictionaryMarkCore_ConfigFile_InvalidFiles_ThrowNamingFileAndKeyOrTable` (one case per file) and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**ConfigPrecedence**: A configuration file whose defaults set `format: bullets`, `section: Defaults` and
`sort: alpha`, and whose table sets `section: Glossary` and `format: bullets`, is run with caller overrides that set
the table format. The written file must be an alphabetically sorted table under `# Glossary` with the built-in
`Term` and `Definition` headers, proving the order caller overrides, table, defaults, built-in defaults. This
scenario is tested by `DictionaryMarkCore_FromConfigFile_CallerOverrides_TakePrecedence`.

**ConfigEnvironmentRefused**: With environment references disallowed, a table whose output folder is named by `${VAR}`
must be refused by `ConfigFile.Load` with an `InvalidOperationException` starting with
`Config file '{path}': table job 1: key 'output'`, and a table whose input is `${VAR}/terms.yaml` with one starting
with `Config file '{path}': table job 1: key 'input' must not contain environment variable references`. This scenario
is tested by `DictionaryMarkCore_ConfigFile_EnvironmentReferences_ExpandedOrRefusedWithoutLeak` and
`DictionaryMarkCore_ConfigFile_RootAndInputEnvironmentReferences_RefusedBeforeAnyAccess`.

**ConfigEnvironmentRefusedRoot**: With environment references disallowed, a file whose top-level `root` is `${VAR}`
must be refused with a message starting with `Config file '{path}': key 'root' must not contain environment variable
references`, naming the file and the key but no table. This scenario is tested by
`DictionaryMarkCore_ConfigFile_RootAndInputEnvironmentReferences_RefusedBeforeAnyAccess`.

**ConfigEnvironmentNoLeak**: None of the refusal messages above (output, input, root) may contain the variable's name
or its value (`secret-folder`). This scenario is tested by
`DictionaryMarkCore_ConfigFile_EnvironmentReferences_ExpandedOrRefusedWithoutLeak` and
`DictionaryMarkCore_ConfigFile_RootAndInputEnvironmentReferences_RefusedBeforeAnyAccess`.

**ConfigEnvironmentBeforeAccess**: Each refusal is thrown by `ConfigFile.Load`, before any job exists; afterwards no
output folder may exist, neither the folder the value names nor the tables' `out` folders. This scenario is tested by
`DictionaryMarkCore_ConfigFile_EnvironmentReferences_ExpandedOrRefusedWithoutLeak` and
`DictionaryMarkCore_ConfigFile_RootAndInputEnvironmentReferences_RefusedBeforeAnyAccess`.

**ConfigEnvironmentExpanded**: With environment references allowed, the table whose output folder is `${VAR}` (holding
`secret-folder`) must be expanded and its file written into `secret-folder`. This scenario is tested by
`DictionaryMarkCore_ConfigFile_EnvironmentReferences_ExpandedOrRefusedWithoutLeak`.

**FileAccessModes**: A configuration file inside a repository folder has a table inside the folder and a table that
reads `../outside/secret.yaml`; it is run in the block link mode (`LinkMode.Block` with the repository as root) with
environment variables refused. The inside table must be written and the outside table denied. A second configuration
is run in the within mode (`LinkMode.Within`) with a table that writes outside the folder, which must be denied. This
scenario is tested by `DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob` and
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**FileAccessLinkModes**: In the block mode, a configuration input reached through a folder link inside the
repository is denied as a link (`symbolic link or junction`), whether it is named literally (`alias/terms.yaml`) or
matched by a glob (`alias/*.yaml`), while the same file read directly (`real/terms.yaml`) succeeds. In the within mode,
a literal input through a link to a folder inside the repository is read, and one through a link leading out of it
(`leaving/terms.yaml`) is denied, named as written, without the temporary folder's path, and with no output written.
This scenario is tested by `DictionaryMarkCore_Generate_BlockMode_LiteralAndGlobLinksDenied` and
`DictionaryMarkCore_Generate_WithinMode_LinkInsideFollowedLinkLeavingDenied`.

**FileAccessHardLinks**: A configuration input with a second hard link is denied in the within mode (`more than one
hard link`) and read in the follow mode, so a hard link cannot give a file outside the allowed folder a second name
inside it. This scenario is tested by `DictionaryMarkCore_Generate_ContainedMode_HardLinkedInputDenied`.

**FileAccessReducedGuarantees**: On Linux, a configuration table reads `/proc/meminfo` and the caller's own trusted job
reads a local glossary, under a `Within` scope over `/proc` and the local folder with `AcceptReducedGuarantees`. Both
jobs must succeed (the table's output contains `MemTotal`); the table job must report `ReducedGuarantees`, the trusted
job must not, and the run must report it. This scenario is tested by
`DictionaryMarkCore_Generate_RootNotLocalWithAcceptReducedGuarantees_RunsAndReportsEachJob`.

**AtomicOutput**: A configuration table whose output path is a second hard link of another file (`out.md` and
`keep.md`) writes the Markdown to the output path, while the other name keeps its text (`kept`), in the follow mode
and in a contained mode, so the output replaces the file at its path instead of writing through the link. The scenario
skips only when the machine cannot create a hard link, like the hard-link input scenario. This scenario is tested by
`DictionaryMarkCore_Generate_OutputHardLink_ReplacedNotWrittenThrough`.

**EnvironmentExpansionInJobs**: In a trusted configuration file, `root: ${VAR}` and a table input
`glossary/${VAR}` are expanded from the environment when the jobs run: the expanded input is read and the output is
written below the expanded root. This scenario is tested by
`DictionaryMarkCore_Generate_EnvironmentReferencesInRootAndInput_Expanded`.

**FileAccessRelocatedPaths**: A configuration file without tables whose `root: ../shared` leads out of the allowed
repository folder is turned into a caller's job with `TableJob.Create` (base directory and text from the root key,
`baseIsConfigRoot` true). In the within mode over the repository, the job's relative input
`terms.yaml`, relocated below `shared`, must be denied with `FileAccessDenied`. This scenario is tested by
`DictionaryMarkCore_Generate_RootRelocatedCallerJob_RelativePathsJudgedAbsolutePathsTrusted`.

**TrustedPathsNotJudged**: In the within mode over an empty allowed folder, a caller's job built with
`TableJob.ForInputs` that reads and writes outside that folder must succeed and write its output; the relocated job
above must read an absolute input outside the allowed folder, because an absolute path is not moved by the root key.
This scenario is tested by `DictionaryMarkCore_Generate_CallerJobOutsideRoots_IsNotJudged` and
`DictionaryMarkCore_Generate_RootRelocatedCallerJob_RelativePathsJudgedAbsolutePathsTrusted`.

**FileAccessJudged**: A configuration table inside the repository reads `linked/*.yaml`, where `linked` is a folder link
to a folder outside the repository. In the within mode over the repository, the glob walk must be denied as
`FileAccessDenied` where the link leads out of the allowed folder, although its path as written lies inside the
repository; the denial names the link `'linked'` as written and no name found outside (not `secret.yaml`), and nothing
may be written. This scenario is tested by
`DictionaryMarkCore_Generate_GlobMatchThroughLinkLeavingRoots_DeniedByRealPath`.

**FileAccessBeforeLookup**: Two tables name a literal input outside the repository, one that exists and one that does
not. Both must be denied with `FileAccessDenied`, and the two messages must be equal apart from the file name, so a
denial reveals nothing about whether the file exists. This scenario is tested by
`DictionaryMarkCore_Generate_LiteralInputOutsideRoots_DeniedWhetherOrNotItExists`.

**FileAccessSizeLimit**: A judged input of 16 MiB + 1 bytes (a YAML comment) must fail its job with `ReadFailed` and
the message `Failed to read file 'big.yaml': The file 'big.yaml' is larger than the allowed size.`, writing no output,
while a later job of the same run succeeds. This scenario is tested by
`DictionaryMarkCore_Generate_JudgedInputOverSizeLimit_FailsJobWithReadError`.

**FileAccessOutputs**: A table whose output `../outside/out/terms.md` lies outside the allowed folder must fail with
`FileAccessDenied`, and neither the file nor the `outside` folder may exist afterwards. This scenario is tested by
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**FileAccessNeverList**: In the follow mode (no roots), each never-list category must be refused, and no output written:

- a device input: `NUL` on Windows is refused as `InvalidPattern` before anything is listed, and `/dev/null` on Linux
  and macOS is refused as `ReadFailed` with `The file '/dev/null' is not a regular file.`;
- an alternate data stream (`terms.yaml:hidden`, a real NTFS stream holding another term, Windows only) is refused as
  `InvalidPattern`, so the stream's content never reaches the output;
- a control character (a BEL in the input name) is refused as `InvalidPattern`, shown as `?` in the message, which
  never contains the control character itself;
- a folder named as an input is refused as `ReadFailed` with `The file 'glossary' is not a regular file.`;
- an output on a network share (`//dictionarymark-test.invalid/share/terms.md`) and an output with a colon outside a
  drive (`terms.md:stream`) are refused as `OutputFailed` naming the path as written, and nothing is created.

This scenario is tested by `DictionaryMarkCore_Generate_DeviceInput_Refused`,
`DictionaryMarkCore_Generate_AlternateDataStreamInput_Refused` (Windows),
`DictionaryMarkCore_Generate_ControlCharacterInput_Refused`, `DictionaryMarkCore_Generate_NonRegularInput_Refused` and
`DictionaryMarkCore_Generate_NeverListOutput_RefusedUnderAllowAll`.

**FileAccessPatternNeverList**: In the follow mode, the input patterns `glossary/a:b/*.yaml` (a colon outside a drive)
and `//./pipe/*.yaml` (a device path) must each fail with `InvalidPattern` naming the pattern as written, before any
folder is listed, while a valid table of the same run succeeds. In the within mode, the network pattern
`//dictionarymark-test.invalid/share/*.yaml` must fail with `InvalidPattern` before anything is listed. This scenario
is tested by `DictionaryMarkCore_Generate_InvalidPatternText_RefusedBeforeListing` and
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**FileAccessDenial**: The denied table must report one error of kind `FileAccessDenied`, whose message starts with
`file-access-denied: `, with the job label `table job 2 ('docs/secret.md')`, while the other tables still run and write
their output; the run must report `Succeeded` false and the run-level summary `Error: 1 of 2 table jobs failed.` of kind
`JobsFailed`. This scenario is tested by `DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob` and
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**WrittenPathMessages**: The denial message of the outside table must name `'../outside/secret.yaml'` as written,
must not contain the full path of the repository folder, and must keep the `file-access-denied:` keyword and the job
label; the denial of the glob walk through a link must name the link `'linked'` relative to the base folder and must
not contain the temporary folder's path or a name found outside. This scenario is tested by
`DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob` and
`DictionaryMarkCore_Generate_GlobMatchThroughLinkLeavingRoots_DeniedByRealPath`.

**TrustedPathMessages**: The `InputNotFound` error of a caller's job must name the missing file by its full path. This
scenario is tested by `DictionaryMarkCore_Generate_FailuresAndSuccesses_WriteNothingToConsole`.

**ResultsNotConsole**: With the console output and error streams captured, a run of a succeeding job and a job whose
input is missing must leave both streams empty. This scenario is tested by
`DictionaryMarkCore_Generate_FailuresAndSuccesses_WriteNothingToConsole`.

**ResultsAsData**: The results must carry each job's Markdown (`JobResult.Markdown`), whether its output was written
(`OutputWritten`), and each error with its kind, message and job label, plus the run-level errors and `AllErrors`.
This scenario is tested by `DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown`,
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths` and
`DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob`.

**ArgumentExceptionsOnly**: Problems the caller loads directly (a malformed glossary, an invalid configuration file, a
column-width mismatch, a zero width) must be thrown, while the same kind of problem inside generation (a malformed
glossary, a conflict) must be returned as an error of kind `InvalidDictionary` or `Conflict` with no Markdown. This
scenario is tested by `DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**PathResolution**: `PathResolver.ResolvePath("repo/../${VAR}/terms.md", base, "output path")` must return the
normalized full path below the base folder with the variable expanded, and `ResolveExistingDirectory("repo", base, ...)`
must return the full path of the existing folder. An undefined variable must be reported as an
`InvalidOperationException` with exactly the message
`Environment variable '{name}' referenced by output path '{path}' is not defined.` This scenario is tested by
`DictionaryMarkCore_PathResolver_ResolvesAgainstBaseDirectory` and
`DictionaryMarkCore_PathResolver_UndefinedVariable_Throws`.

**EnvironmentReferenceDetection**: `PathResolver.ContainsEnvironmentReference` must detect the `${VAR}` reference in the
path, and must also detect a reference to an undefined variable. This scenario is tested by
`DictionaryMarkCore_PathResolver_ResolvesAgainstBaseDirectory`.

**HelpCardsHostImportsAndExtends**: A host source held in memory imports `DictionaryMarkHelp.Source`, extends the
library card `configuration` with an overlay, and has a card that links to the library card `file-access`. The
catalog composed with `DictionaryMarkHelp.Configure` must build, the `configuration` card must hold both the library
text and the host text, and the roots must be `DictionaryMarkHelp.RootIds` followed by the host card. This scenario is
tested by `DictionaryMarkCore_HelpCards_HostImportsAndExtendsLibraryCards`.

**Package**: After the CI build job packs the library into the flat `packages` folder, FileAssert opens
`packages/DemaConsulting.DictionaryMark.Core.*.nupkg` (exactly one) and checks that it holds the library assembly and
its XML documentation for `net10.0` and `net11.0` and nothing else under `lib/`, a nuspec with the package id, the
authors, the MIT license expression, the README and icon and the dependencies on DemaConsulting.FileScope and
DemaConsulting.HelpCards, the README and icon files, and the API reference `api/api.md`; and that one symbols package of
the library (two in the folder, with the tool's) was written next to it. This scenario runs in CI only, not in the test
project. This scenario is tested by `DictionaryMarkCore_Package_Packed_HasLibraryContents`.

**CrossPlatform**: The system tests `DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading`,
`DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown` and
`DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob` must pass, without a source filter, in every
TRX file that contains them; the platform children below require them on each platform and runtime.

**PlatformWindows**: The system tests `DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading`,
`DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown`,
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`,
`DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob` and
`DictionaryMarkCore_PathResolver_ResolvesAgainstBaseDirectory` must pass in a TRX file of a Windows machine (source
filter `windows@`).

**PlatformUbuntu**: The same five system tests must pass in a TRX file of an Ubuntu machine (source filter
`ubuntu@`).

**PlatformMacOS**: The same five system tests must pass in a TRX file of a macOS machine (source filter `macos@`).

**PlatformDotNet10**: The same five system tests must pass in a TRX file of the `net10.0` target framework (source
filter `net10.0@`).

**PlatformDotNet11**: The same five system tests must pass in a TRX file of the `net11.0` target framework (source
filter `net11.0@`).
