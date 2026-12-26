# DictionaryMark

## Verification Approach

System requirements are verified through integration tests in `IntegrationTests.cs` (located in
`test/DemaConsulting.DictionaryMark.Tests/`) that invoke the compiled DLL as an out-of-process
`dotnet` command. This approach exercises the full system stack — argument parsing, subsystem
dispatch, and output generation — without mocking any internal components. Each system
requirement maps to one or more named integration test scenarios. The tests use two fixture mechanisms for their
files: the integration tests create their files in a `TemporaryDirectory` (the tool's Utilities unit, which the test
project reaches as an internal type), and the help-example test uses the scratch folder that the HelpCards example
runner creates for each card (see below).

The built-in `help` command is verified by running the compiled tool with `help` arguments. The
command examples of the help cards are verified with the example runner of
`DemaConsulting.HelpCards`: it gives each card a fresh scratch folder that holds the card's saved
`source` examples, and calls a test delegate for each command example. The delegate copies the
input files of `test/DemaConsulting.DictionaryMark.Tests/TestData/HelpExamples/` into that folder
before every command, runs the compiled tool there with `Runner.RunInDirectory`, and the runner
compares the exit code and the output with the `exit` and `expect` values of the example.

The tool is a thin front end over the public API of the DictionaryMarkCore library: it parses the command line, builds
the file-access scope options (FileScope `ScopeOptions`) and the table jobs with the library's public types, calls the
library's generator, and reports the returned results.

DictionaryMarkCore is a *dependency system*: a separate software system in this repository that the tool references
and ships, but does not contain. It is verified by its own system, subsystem and unit tests, described in
*DictionaryMarkCore Verification Design*, and reviewed in its own review sets. The library behavior behind the tool -
loading and formatting dictionaries, conflict detection, configuration files, table jobs, file-access confinement and
path resolution - is therefore not re-verified here at library level.

By user decision, some tool system requirements list the `DictionaryMarkCore-System-*` requirements of the capability
they reuse as children. These links record traceable reuse; they do not move Core verification into this document:

- Every DictionaryMark requirement is verified by tool-level tests of its own. Each system requirement is linked to
  `DictionaryMark_*` integration tests (or, for a platform requirement, to source-filtered self-validation results)
  that run the compiled tool, and the scenarios below describe them. No tool requirement relies only on
  DictionaryMarkCore tests.
- Each `DictionaryMarkCore-System-*` child is satisfied by the DictionaryMarkCore tests linked to it and is judged in
  the DictionaryMarkCore review sets, not in the DictionaryMark sets.

## Test Environment

- **Test framework**: xUnit v3 under the Microsoft Testing Platform, with `[Collection("Sequential")]` to prevent
  parallel execution. The CI writes one TRX file per test assembly, target framework and machine, named
  `{os}_{asm}_{tfm}_{arch}.trx`.
- **Operating systems and runtimes**: Windows, Ubuntu and macOS, each a machine of the CI build matrix; the test
  project targets `net10.0` and `net11.0`, so every test runs on both. The CI integration jobs also install the
  packaged tool on each operating system with .NET 10 and .NET 11 and run `dictionarymark --validate --results
  validation-{os}-dotnet{N}.trx`; these results are the evidence for the platform requirements.
- **Execution method**: `dotnet <DLL> <args>` via `Runner.Run` helper. Tests of working-directory
  relative paths (relative `..` globs, a relative `--root`, command-line paths without a root) use
  `Runner.RunInDirectory` to start the tool in a temporary working directory without changing the
  working directory of the test process.
- **Environment variables**: tests of `${VAR}` expansion set a uniquely named variable in the test
  process (inherited by the started tool) and remove it in a `finally` block.
- **DLL location**: `AppContext.BaseDirectory` (resolved in the test class constructor).
- **Temporary files**: two fixture mechanisms, each with its own cleanup:
  - The integration tests use `TemporaryDirectory`, the tool's Utilities unit, which creates a unique subdirectory
    under `Environment.CurrentDirectory` and deletes it with its contents when the test disposes it (best effort: a
    folder that cannot be deleted is left behind). Its creation, path resolution and disposal are verified in the
    *TemporaryDirectory* section of the *Utilities* verification. The size-limit scenario writes one
    file of 16 MiB + 1 bytes there.
  - `DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults` uses the scratch folder that the HelpCards
    example runner creates for each card under the system temporary folder; the runner deletes it after the card's
    examples have run, also when the test delegate throws (a folder that cannot be deleted is left behind). This
    behavior belongs to the runtime OTS item HelpCards and is covered by the *HelpCards* section of *OTS Verification*.
- **Runtime dependencies**: the DictionaryMarkCore library (the dependency system described above), the runtime OTS
  packages `DemaConsulting.TestResults` (results files of self-validation) and `DemaConsulting.HelpCards` (the `help`
  command), and, inside the library, YamlDotNet and DemaConsulting.FileScope (whose `ScopeOptions` the tool builds).
  All of them are built
  into or shipped with the tool, and their own verification is described in *DictionaryMarkCore Verification Design*
  and *OTS Verification*.
- **External services**: none. The tool needs no network service, database or other running process; network paths in
  the tests use the reserved `.invalid` host name and are refused before any connection is attempted.
- **File-system capabilities**: the scenarios that deny an input reached through a directory link create the link
  with the `LinkSupport` test helper (a symbolic link, or a junction on Windows, which needs no privilege), and the
  hard-link scenarios create their fixture in a FileScope `ScratchDirectory` with `TryCreateLink(LinkKind.HardLink,
  ...)`. The contained file-access modes need FileScope's race-safe platform support and a temporary folder on a local
  file system, which every CI machine provides. The
  letter-case scenarios need opposite folders: `DictionaryMark_FileAccess_AllowRootInOtherCase_AllowsConfigJobsInside`
  needs a case-insensitive temporary folder (Windows and macOS by default), and
  `DictionaryMark_FileAccess_AllowRootCaseDistinctFolder_DeniesConfigJobsOutside` needs a case-sensitive one (Ubuntu
  by default).

## Acceptance Criteria

- All integration tests pass with zero failures on every operating system and target framework of the CI matrix.
- No test may be marked as an expected failure. A test may be skipped only in one of these bounded cases, each with an
  explicit `Assert.Skip` reason:
  - `DictionaryMark_FileAccess_AllowRootInOtherCase_AllowsConfigJobsInside` skips where the temporary folder is
    observed to be case-sensitive (Ubuntu by default), because the other spelling then names no folder. Its
    requirement links it only with the `windows@` and `macos@` source filters, so the Windows and macOS CI results are
    the evidence; a skip on Ubuntu leaves nothing unverified.
  - `DictionaryMark_FileAccess_AllowRootCaseDistinctFolder_DeniesConfigJobsOutside` skips where the temporary folder is
    observed to be case-insensitive (Windows and macOS by default), because the two spellings then name one folder.
    Its requirement links it only with the `ubuntu@` source filter, so the Linux CI result is the evidence; a skip on
    Windows or macOS leaves nothing unverified.
  - `DictionaryMark_FileAccess_NoSymlinksAsProcess_DeniesLinkedConfigInput`,
    `DictionaryMark_FileAccess_GlobMatchOutsideRoots_IsDeniedNotSkipped` and
    `DictionaryMark_FileAccess_RootsAndNoSymlinksAsProcess_DeniesLinksAndOutsideFolders` skip only when the machine
    cannot create a directory link (`LinkSupport.CreateDirectoryLinkOrSkip`), and
    `DictionaryMark_FileAccess_HardLinkedInputUnderAllowRootAsProcess_IsDenied` and
    `DictionaryMark_Output_HardLinkAtOutputAsProcess_ReplacedNotWrittenThrough` only when it cannot create a hard link.
    Every CI machine can (a junction on Windows needs no privilege; symbolic links on Linux and macOS; hard links on
    every CI file system), so the tests run in CI. ReqStream counts a skipped
    test as not executed, so a skip would leave its requirements unsatisfied rather than falsely passed.
  - `DictionaryMark_FileAccess_AllowRootNotLocalAsProcess_IsUsageError`,
    `DictionaryMark_FileAccess_AcceptReducedGuaranteesRootNotLocal_WarnsAndRunsJob` and
    `DictionaryMark_FileAccess_TrustedInputOnFileSystemNotLocal_ReadUnderContainedMode` skip where the machine is not
    Linux with a `/proc` file system, because they need a folder on a file system that is not known to be local. Their
    requirements link them only with the `ubuntu@` source filter, so the Linux CI result is the evidence; a skip on
    Windows or macOS leaves nothing unverified.
  - Platform branches inside a test (for example `NUL` on Windows and `/dev/null` elsewhere for a device input, or the
    backslash network path that only Windows reads as a network location) are not skips: the test asserts the
    platform's own behavior.
- The `DictionaryMark_ValidateFlag_Provided_RunsValidation` test must find `Failed: 0` in the embedded self-validation
  summary.
- File-based integration tests use `TemporaryDirectory`, and the help-example test uses the HelpCards example
  runner's scratch folder, so all temporary files are cleaned up on completion.
- The `help` command lists the topics with exit code 0, and exits with code 2 for an unknown topic.
- Every command example in the help cards gives the exit code and output that its card states.
- Every system requirement is linked to at least one passing `DictionaryMark_*` test in the ReqStream trace matrix,
  and each platform requirement to passing self-validation results from TRX files of its platform or runtime (source
  filters `windows@`, `ubuntu@`, `macos@`, `dotnet10@` and `dotnet11@`).

## Test Scenarios

**VersionDisplay**: When the `--version` flag is provided, the tool must print a valid semantic
version string and exit with code zero. This ensures the version requirement is satisfied and the
tool self-identifies correctly for audit trails.
This scenario is tested by `DictionaryMark_VersionFlag_Provided_OutputsVersion`.

**HelpDisplay**: When the `--help` flag is provided, the tool must print usage information
listing all key command-line options and exit with code zero. This ensures users and automated
pipelines can discover the tool's interface.
This scenario is tested by `DictionaryMark_HelpFlag_Provided_OutputsUsageInformation`.

**HelpTopics**: Invoke the tool with `help` as the sole argument; it must exit with code zero,
list the topic header and every topic with its description, and print no banner. This ensures users and AI
agents that have only the installed tool can find the help topics.
This scenario is tested by `DictionaryMark_HelpTopics_HelpVerb_ListsTopics`.

**HelpUnknownTopic**: Invoke the tool with `help no-such-topic`; it must exit with code 2 and the
output must name the topic, so that scripts can tell a mistyped topic from a failed tool run.
This scenario is tested by `DictionaryMark_HelpTopics_UnknownTopic_ReturnsUsageError`.

**HelpExamples**: Build the catalog that the tool ships and run every command example of every card
against the compiled tool in a scratch folder that holds the card's saved source examples and the
files of `TestData/HelpExamples`; at least one command example must exist, and each must give the
exit code and output fragments that its card states.
This scenario is tested by `DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**SelfValidation**: When the `--validate` flag is provided, the tool must run all built-in
self-validation tests and print a summary with `Total Tests:`, `Passed:` and a `Failed: 0` line, and exit with code
zero. This ensures the tool is fit for use in regulated environments that require qualification evidence.
This scenario is tested by `DictionaryMark_ValidateFlag_Provided_RunsValidation`.

**ValidationDepth**: When `--validate` is combined with `--depth 3`, the self-validation report must use level-three
headings. This scenario is tested by `DictionaryMark_ValidateWithDepth_DepthThree_OutputsCorrectHeadingLevel`.

**NoInputHint**: When the tool is run without arguments, it must print its banner (`DictionaryMark version` and the
copyright notice) and both lines of the usage hint, `No input files specified. Use --input (-i) to specify input YAML
files.` and `Run with --help for usage information.`, and exit with code zero. This scenario is tested by
`DictionaryMark_NoArguments_Invoked_DisplaysBannerAndUsageHint`.

**SilentMode**: When the `--silent` flag is provided on a command line that parses, the tool must write nothing to the
console and exit with code zero. This ensures the tool integrates quietly into automated pipelines.
This scenario is tested by `DictionaryMark_SilentFlag_Provided_SuppressesOutput`.

**LogFile**: When the `--log` flag is provided with a file path on a command line that parses, the tool must create
the log file, write its output (the `DictionaryMark version` banner) to it as well as to the console, and exit with
code zero. This ensures pipeline runs can capture tool output for audit evidence.
This scenario is tested by `DictionaryMark_LogFlag_Provided_WritesOutputToFile`.

**EarlyErrors**: An argument or configuration error found before `--silent` and `--log` take effect must be written
to standard error only. With `--silent`, an unknown argument (`Error: Unsupported argument '--bogus'`) and a missing
configuration file (`Error: Config file '...': file not found`) must each appear on standard error with nothing on
standard output and exit code 1. With `--log`, a malformed configuration file (`Error: Config file '...': invalid
YAML`) and an unknown argument must each appear on standard error with exit code 1, and the log file, if it exists,
must not contain the error. This scenario is tested by
`DictionaryMark_SilentFlag_WithArgumentError_StillWritesErrorToStderr` and
`DictionaryMark_LogFlag_WithConfigError_ErrorNotWrittenToLog`.

**BulletGeneration**: When a valid YAML input file is supplied and the output format is `bullets`
(the default), the tool must produce a Markdown bullet list of term–definition pairs in the
correct format. This is the primary output mode of DictionaryMark.
This scenario is tested by `DictionaryMark_Generate_BulletsFormat_OutputsBulletList`.

**TableGeneration**: When a valid YAML input file is supplied and `--format table` is specified,
the tool must produce a Markdown table of term–definition pairs with the correct column
separators and alignment. This ensures the table output mode meets formatting requirements.
This scenario is tested by `DictionaryMark_Generate_TableFormat_OutputsTable`.

**DeprecatedKind**: When `--kind deprecated` is provided with a YAML file of deprecated entries,
the tool must produce a table with the "Use instead" and "Where it was used" columns and exit
with code zero. This ensures the deprecated-terms output requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_DeprecatedKind_OutputsDeprecatedTable`.

**OutputFile**: When the `--output` flag is provided with a file path, the tool must write the
generated Markdown to that file rather than to stdout. This ensures the tool can be integrated
into file-based documentation pipelines.
This scenario is tested by `DictionaryMark_Generate_WithOutputFile_WritesFile`.

**GlobPatternInput**: When the `--input` flag specifies a glob pattern, the tool must expand
the pattern and process all matching YAML files. This ensures the glob-expansion requirement
is satisfied for batch-processing workflows.
This scenario is tested by `DictionaryMark_Generate_GlobInput_ProcessesMatches`.

**GlobWildcards**: The wildcards `?` (one character) and `[...]` (one character of a set) in `--input` patterns must
select exactly the matching files (`Alpha` and `Beta`, not `Gamma`), with exit code 0.
This scenario is tested by `DictionaryMark_Input_QuestionMarkAndCharacterClassAsProcess_AreWildcards`.

**MultipleInputs**: When multiple `--input` flags are provided with non-conflicting YAML files,
the tool must merge all entries into a single output. This ensures the multi-file merge
requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_MultipleInputs_MergesEntries`.

**ConflictDetection**: When two or more input files define the same term differently, the tool
must report the conflict, write nothing to the output, and exit with a non-zero code. This
ensures conflicting definitions are never silently accepted.
This scenario is tested by `DictionaryMark_Generate_ConflictingEntries_ReportsError` and
`DictionaryMark_Generate_ConflictingEntries_ExitCodeIsNonZero`.

**SectionHeading**: When the `--section` flag is provided with heading text, the tool must
prefix the output with a Markdown heading at the configured depth. This ensures the optional
heading requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_WithSectionHeading_OutputsHeading`.

**CustomTermHeader**: When the `--term-header` flag is provided, the tool must use the
specified string as the term column header in table output instead of the default "Term". This
ensures the customizable column header requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_WithTermHeader_OutputsCustomHeader`.

**CustomDefinitionHeader**: When the `--def-header` flag is provided, the tool must use the
specified string as the definition column header in table output instead of the default
"Definition". This ensures the customizable column header requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_WithDefHeader_OutputsCustomHeader`.

**AlphabeticalSort**: When `--sort alpha` is specified, the tool must output entries in
case-insensitive alphabetical order regardless of their order in the source files. This ensures
the alphabetical sort requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_WithSortAlpha_OutputsAlphabeticOrder`.

**FileOrderSort**: When no `--sort` flag is specified (or `--sort file` is used), the tool
must preserve the order in which entries appear across the input files. This ensures the
default file-order preservation requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_DefaultSort_PreservesFileOrder`.

**HeadingDepth**: When the `--depth` flag is provided, the tool must generate section
headings at the specified Markdown level (e.g., depth 2 produces `##`). This ensures the
configurable heading depth requirement is satisfied.
This scenario is tested by `DictionaryMark_Generate_SectionWithDepth_OutputsHeading`.

**ValidationResultsTRX**: When `--validate --results <file.trx>` is provided, the tool must
write self-validation results in TRX (MSTest) format to the specified file. This ensures the
tool can supply qualification evidence compatible with .NET test tooling.
The legacy `--result` alias must write the same results file.
This scenario is tested by `DictionaryMark_ValidateWithTrxResults_Requested_GeneratesTrxFile` and
`DictionaryMark_ResultAlias_LegacyFlag_WritesResultsFile`.

**ValidationResultsBadExtension**: When `--validate --results` names a file with an unsupported extension, the tool
must exit with a non-zero exit code. This scenario is tested by
`DictionaryMark_ValidateWithBadExtension_ExtensionInvalid_ReturnsNonZero`.

**ValidationResultsJUnit**: When `--validate --results <file.xml>` is provided, the tool must
write self-validation results in JUnit XML format to the specified file. This ensures the tool
can supply qualification evidence compatible with JUnit-compatible CI systems.
This scenario is tested by
`DictionaryMark_ValidateWithXmlResults_Requested_GeneratesJUnitFile`.

**ErrorExitCode**: When an unrecognized argument is provided, or a value option is followed by another option instead
of its value, the tool must exit with a non-zero exit code. This ensures integration scripts can detect and handle tool
failures reliably.
This scenario is tested by `DictionaryMark_UnknownArgument_Provided_ReturnsError` and
`DictionaryMark_LogFlag_FollowedByOption_ReportsMissingValue`.

**ErrorMessageToStderr**: When an unrecognized argument is provided, the tool must write a
descriptive error message identifying the unrecognized argument to stderr. This ensures the
error is visible to users and pipeline logs.
This scenario is tested by `DictionaryMark_UnrecognizedArgument_WritesErrorToStderr`.

**NoMarkdownOutputOnError**: When an unrecognized argument is provided, the tool must not
write any Markdown output — neither to stdout nor to any output file. This ensures partial
or corrupt output is never produced when the tool is misconfigured.
This scenario is tested by `DictionaryMark_UnrecognizedArgument_WritesNoMarkdownOutput`.

**ErrorReporting**: An expected failure must be reported as an `Error:` message with exit code 1, never as a crash.
The tool runs with `--log --silent` in an empty folder: the exit code must be 1, the output must be exactly
`Error: --log requires a filename argument`, and no file may be created. The tool runs with a `--log` path whose parent
is an existing file: the exit code must be 1 and the output must be one `Error: Failed to open log file` line, without
`Unexpected error`. This scenario is tested by `DictionaryMark_LogFlag_FollowedByOption_ReportsMissingValue` and
`DictionaryMark_LogFlag_FolderCannotBeCreated_ReportsError`.

**CrossPlatform**: The compiled tool must report its version, generate a bullet list from a YAML file, and write the
outputs of a configuration file with two table jobs, on every operating system and target framework of the CI matrix.
These tests carry no source filter, so their results from every CI machine and runtime count. This scenario is tested
by `DictionaryMark_VersionFlag_Provided_OutputsVersion`, `DictionaryMark_Generate_BulletsFormat_OutputsBulletList` and
`DictionaryMark_Config_MultipleTableJobs_WritesEachOutput`.

**Platform**: The packaged tool's self-validation must pass on each supported platform and runtime. The self-tests
`DictionaryMark_VersionDisplay`, `DictionaryMark_HelpDisplay`, `DictionaryMark_BulletGeneration`,
`DictionaryMark_TableGeneration`, `DictionaryMark_CustomHeaders`, `DictionaryMark_ConflictDetection`,
`DictionaryMark_ColumnWidths`, `DictionaryMark_ConfigTables`, `DictionaryMark_FileAccessRoots`,
`DictionaryMark_FileAccessGlob`, `DictionaryMark_FileAccessRefusals`, `DictionaryMark_FileAccessLinks`,
`DictionaryMark_FileAccessHardLinks`, `DictionaryMark_AtomicOutput`, `DictionaryMark_YamlParsing` and`
`DictionaryMark_ResultsFormats` (see *Validation Verification*) must be recorded
as passed in the `validation-{os}-dotnet{N}.trx` results of the CI integration jobs. The platform requirements select
them by source filter: `windows@`, `ubuntu@`and`macos@` for the operating systems (`DictionaryMark-Platform-Windows`,
`-Ubuntu`and`-MacOS`), and `dotnet10@`and`dotnet11@` for the runtimes (`DictionaryMark-Platform-DotNet10` and
`-DotNet11`). The macOS results also cover the temporary folder reached through a link and the case-insensitive file
system.

**ColumnWidths**: When `--column-widths 25,75` is given with table output, the separator row must contain exactly 25
and 75 dashes after the `:` markers. Bullet output must be byte-for-byte identical with and without widths.
This scenario is tested by `DictionaryMark_Generate_ColumnWidths_OutputsProportionalSeparator` and
`DictionaryMark_Generate_ColumnWidthsWithBullets_OutputUnchanged`.

**ColumnWidthsDeprecated**: When three weights are given for a deprecated table whose entries have no Where value, the
third weight must be dropped and the first two rescaled (20,50 becomes 29,71).
This scenario is tested by `DictionaryMark_Generate_ColumnWidthsDeprecatedWithoutWhere_RescalesTwoColumns`.

**ColumnWidthsValidation**: Zero, negative and non-integer weights on the command line, an empty value, a value with an
empty weight (`25,`), and a weight count that does not match the table (2 weights for a deprecated table), must be
rejected with an error and exit code 1; the empty values give the documented message `--column-widths requires 2 or 3
comma-separated positive integers`. In a configuration file, a zero weight in the top-level `column-widths` and a
negative weight in a table job must each be rejected with `Error: Config file '...': key 'column-widths' must be a
sequence of 2 or 3 positive integers` (with `table job 1:` before the key for the table), exit code 1, no `Unexpected
error`, and no output. This scenario is tested by `DictionaryMark_Generate_ColumnWidthsInvalidValue_ReturnsError`,
`DictionaryMark_Generate_ColumnWidthsEmptyValue_ReturnsError`,
`DictionaryMark_Generate_ColumnWidthsWrongCount_ReturnsError` and
`DictionaryMark_Config_NonPositiveColumnWidths_ReturnsErrorNamingFileAndKey`.

**ConfigDefaults**: A configuration file with only formatting defaults must apply them to a
command-line `--input` run (section heading, table format and column widths).
This scenario is tested by `DictionaryMark_Config_FormattingDefaults_AppliedToCommandLineRun`.

**ConfigPrecedence**: A command-line option must override both the job key and the top-level
default of the configuration file, for every job.
This scenario is tested by `DictionaryMark_Config_CommandLineOption_OverridesFileValues`.

**ConfigTableJobs**: A configuration file with two table jobs (approved terms and deprecated terms,
each with its own widths) must produce both output files.
This scenario is tested by `DictionaryMark_Config_MultipleTableJobs_WritesEachOutput`.

**ConfigRelativePaths**: Relative inputs (a leading `..` recursive glob and a mid-pattern `..`
literal) and a relative output in a missing directory, all in a configuration file, must resolve
against the configuration file's directory regardless of the working directory.
This scenario is tested by
`DictionaryMark_Config_RelativePathsWithParentSegments_ResolvedFromConfigDirectory`.

**ConfigEnvironmentVariables**: A `${VAR}` reference in the `--config` path must be expanded, so the configuration
file is found and its table written.
This scenario is tested by `DictionaryMark_Config_EnvironmentVariablesInPaths_AreExpanded`.

**ConfigPathsExpanded**: With no file-access option, `${VAR}` references in the input and output paths of a table job
must be expanded; and a `root` key built from a `${VAR}` naming the temporary folder must be expanded both with no
file-access option and with `--file-access any`, so the table resolves against the expanded folder and is written
with exit code 0.
This scenario is tested by `DictionaryMark_Config_EnvironmentVariablesInPaths_AreExpanded` and
`DictionaryMark_Config_EnvironmentVariableInRootKey_ExpandedInDefaultAndAnyModes`.

**ConfigJobFailures**: When the second of three jobs matches no files, jobs 1 and 3 must still be written; when a
table is denied by the file-access mode, the other table must still be written.
This scenario is tested by `DictionaryMark_Config_OneJobFails_OtherJobsWrittenAndExitNonZero` and
`DictionaryMark_FileAccess_DeniedJob_OtherJobsRunAndExitCodeIsOne`.

**ConfigJobFailureReports**: The failed second job of three must be reported as `table job 2 ('b.md')`, naming the
job's index and output, followed by the summary `1 of 3 table jobs failed`.
This scenario is tested by `DictionaryMark_Config_OneJobFails_OtherJobsWrittenAndExitNonZero`.

**ConfigJobFailureExitCode**: A run in which any table job failed (a job matching no files, or a job the file-access
mode denies) must exit with code 1.
This scenario is tested by `DictionaryMark_Config_OneJobFails_OtherJobsWrittenAndExitNonZero` and
`DictionaryMark_FileAccess_DeniedJob_OtherJobsRunAndExitCodeIsOne`.

**ConfigMissing** and **ConfigInvalidYaml**: A configuration file that does not exist must be rejected with
`Config file '{path}': file not found`, and malformed YAML with `Config file '{path}': invalid YAML`, each with exit
code 1.
This scenario is tested by `DictionaryMark_Config_InvalidFile_ReturnsErrorNamingFile`.

**ConfigUnreadable**: A configuration path that names a folder must be rejected with `Config file '{path}': cannot be
read` and exit code 1, before any table runs.
This scenario is tested by `DictionaryMark_Config_UnreadableFile_ReturnsErrorNamingFile`.

**ConfigWrongStructure**: A configuration file whose root is a list, one whose root is a scalar, and one whose
`tables` key holds a number must each be rejected with the file and the structural problem (`root must be a YAML
mapping, but found Sequence`, `... found Scalar`, `key 'tables' must be a non-empty sequence of table jobs`) and
exit code 1.
This scenario is tested by `DictionaryMark_Config_WrongStructure_ReturnsErrorNamingFileAndProblem`.

**ConfigUnknownKey** and **ConfigDisallowedKey**: An unknown table-job key must be rejected with
`Config file '{path}': table job 1: unknown key 'theme'`, and the command-line-only top-level key `log` with
`Config file '{path}': key 'log' ...`, each with exit code 1.
This scenario is tested by `DictionaryMark_Config_UnknownKey_ReturnsErrorNamingKey`.

**ConfigInvalidValue**: A non-positive column weight in the top-level defaults and in a table job must each be rejected
with an error naming the file, the key and, for the table, the job, and exit code 1.
This scenario is tested by `DictionaryMark_Config_NonPositiveColumnWidths_ReturnsErrorNamingFileAndKey`.

**ConfigCommandLineConflict**: `--input` and `--output` with a configuration file that defines tables must be
rejected with exit code 1.
This scenario is tested by `DictionaryMark_Config_TablesWithCommandLineInput_ReturnsError`.

**ConfigRepeated**: A repeated `--config`, also for a configuration file without tables, must be rejected with
`Error: --config can only be specified once` and exit code 1.
This scenario is tested by `DictionaryMark_Config_ConfigSpecifiedTwice_ReturnsError`.

**ParentDirectoryPatterns**: Relative command-line globs with a leading `..` and with `..` after a
normal segment must match files outside the working directory.
This scenario is tested by `DictionaryMark_Generate_ParentDirectoryGlob_ProcessesMatches`.

**OutputDirectoryCreation**: An `--output` path inside directories that do not exist must be written after the
directories are created. The tool runs `--validate` with `--log` and `--results` paths below folders that do not
exist; the exit code must be 0 and both files must be written into the new folders.
This scenario is tested by `DictionaryMark_Generate_OutputInMissingDirectory_CreatesDirectory` and
`DictionaryMark_OutputFiles_MissingFolder_CreatesFolders`.

**OutputAtomicReplace**: An `--output` path that is a second hard link of another file must be replaced by a new file
holding the dictionary, while the other file keeps its content, so the tool never writes through a link.
This scenario is tested by `DictionaryMark_Output_HardLinkAtOutputAsProcess_ReplacedNotWrittenThrough`.

**OutputDirectoryFailure**: When the folder of an output file cannot be created because its parent is an existing
file, the tool must report an `Error:` line and exit with code 1, without `Unexpected error`: `Error: Failed to open
log file` for `--log` (and nothing else is printed); `Error: Failed to write results file:` for `--results`, after the
self-tests ran; and `Error: Failed to write output file` for `--output`.
This scenario is tested by `DictionaryMark_LogFlag_FolderCannotBeCreated_ReportsError`,
`DictionaryMark_ResultsFlag_FolderCannotBeCreated_ReportsError` and
`DictionaryMark_OutputFlag_FolderCannotBeCreated_ReportsError`.

**RootDirectory**: With `--root`, relative command-line inputs and outputs, and relative
configuration table paths, must resolve against the root; a relative root with `..` must resolve
against the working directory; `${VAR}` in the root must be expanded; and absolute inputs and
outputs must ignore the root.
This scenario is tested by `DictionaryMark_Root_CommandLineInputsAndOutput_ResolvedAgainstRoot`,
`DictionaryMark_Root_RelativeRootWithParentSegments_ResolvedAgainstWorkingDirectory`,
`DictionaryMark_Root_ConfigTables_ResolvedAgainstRoot`, `DictionaryMark_Root_EnvironmentVariable_Expanded`
and `DictionaryMark_Root_AbsoluteInputAndOutput_IgnoreRoot`.

**ConfigRoot**: A configuration file's `root: ../..` key must be the base for its table jobs, and a
`root` key in a file without tables must be the base for command-line inputs.
This scenario is tested by `DictionaryMark_Config_Root_TablesResolvedAgainstRoot` and
`DictionaryMark_Config_Root_CommandLineInputsResolvedAgainstRoot`.

**ConfigRootAsText**: A configuration `root` key is resolved as text and never probed. A `root` naming a folder that
does not exist must not be rejected when the file is loaded; its table must fail with `Input file '...' was not found.`
reported by the job's file access, and nothing may be created. A `root` naming a network share
(`//dictionarymark-test.invalid/share`, and on Windows also `\\dictionarymark-test.invalid\share`) must fail its table
through the never list - refused as a network path on every platform, because the root is joined with the table's paths
as text before normalization - with no "does not exist" or "not found" error.
The same network `root` in a configuration file without tables must make a relative `--input` it relocates fail as a
network path, naming the input as written, rather than taking the share as a local folder.
This scenario is tested by `DictionaryMark_Config_NonexistentRoot_JobFailsThroughResolver`,
`DictionaryMark_Config_NetworkRoot_JobFailsThroughResolverWithoutProbing` and
`DictionaryMark_Config_NetworkRoot_RelocatedCommandLineInputRefusedAsProcess`.

**RootPrecedence**: `--root` must override the configuration `root` key; without any root,
configuration paths must resolve against the configuration file's directory and command-line
paths against the working directory.
This scenario is tested by `DictionaryMark_Root_CommandLineRoot_OverridesConfigRoot`,
`DictionaryMark_Config_RelativePathsWithParentSegments_ResolvedFromConfigDirectory` and
`DictionaryMark_Config_NoRoot_CommandLinePathsUseWorkingDirectory`.

**RootValidation**: A missing `--root` directory, and a repeated or empty `--root`, must each be rejected with an error
and exit code 1.
This scenario is tested by `DictionaryMark_Root_MissingDirectory_ReturnsError` and
`DictionaryMark_Root_SpecifiedTwice_ReturnsError`.

**RootKeyInTable**: A `root` key inside a table job must be rejected with an error naming the configuration file and
the table job, and exit code 1.
This scenario is tested by `DictionaryMark_Config_RootInTableJob_ReturnsErrorNamingJob`.

The file-access scenarios below run the compiled tool with configuration files whose tables read and write inside and
outside the allowed folders. A denied table reports `Error: table job {n} ('{output}'): file-access-denied:` and the
run exits with code 1.

**FileAccessModes**: With `--allow-root` (the `roots` mode, `LinkMode.Within`), a table inside the folder must be
generated while a table whose input or output lies outside it is denied and writes nothing. With
`--file-access no-symlinks` (`LinkMode.Block` over the default folders), a table whose input is reached through a
directory link must be denied while the same input by its real path is read. With
`--file-access roots,no-symlinks` and `--allow-root config`, a table read through a link and a table reading
`../other/secret.yaml` must both be denied, the content of the outside file must not appear, and the table by its real
path must be generated. The two link scenarios carry the bounded link-capability skip (see *Acceptance Criteria*).
This scenario is tested by `DictionaryMark_FileAccess_AllowRootAsProcess_ConfinesConfigJobs`,
`DictionaryMark_FileAccess_NoSymlinksAsProcess_DeniesLinkedConfigInput` and
`DictionaryMark_FileAccess_RootsAndNoSymlinksAsProcess_DeniesLinksAndOutsideFolders`.

**FileAccessInvalidMode**: `--file-access everything` must be a usage error,
`Error: 'everything' is not a value of --file-access.`, with exit code 1, reported before the (missing)
configuration file is opened.
This scenario is tested by `DictionaryMark_FileAccess_MistakesAsProcess_AreUsageErrors`.

**FileAccessAllowRoot**: An `--allow-root` folder must confine the tables to it: a table inside it is generated, a
table outside it is denied. A relative `--allow-root site` given in the working directory `work` must be resolved from
the working directory and replace the default folders: tables reading from the configuration file's folder and from
the working directory must be denied (`2 of 3 table jobs failed`), and the table inside `site` must be generated.
This scenario is tested by `DictionaryMark_FileAccess_AllowRootAsProcess_ConfinesConfigJobs` and
`DictionaryMark_FileAccess_RelativeAllowRootAsProcess_ReplacesDefaultFolders`.

**FileAccessAllowRootValidation**: `--allow-root` combined with `--file-access any`
(`Error: The options --file-access any and --allow-root cannot be used together.`) and an `--allow-root` folder that
does not exist (`Error: The folder '...' of --allow-root does not exist.`) must each be a usage error with exit code 1.
`--allow-root` combined with `--file-access no-symlinks` must be accepted (no `cannot be used together`) and confine
the tables to the named folder: the table inside it is generated and a table reading `../other/secret.yaml` is denied.
This scenario is tested by `DictionaryMark_FileAccess_MistakesAsProcess_AreUsageErrors` and
`DictionaryMark_FileAccess_AllowRootWithNoSymlinksAsProcess_ConfinesToTheFolder`.

**FileAccessAllowedFolderNotLocal**: An `--allow-root` naming the network share `//dictionarymark-test.invalid/share`
must be a usage error, `Error: The folder '//dictionarymark-test.invalid/share' of --allow-root is a network
location`, with exit code 1 and no host contacted; on Linux, an `--allow-root /proc` must be a usage error,
`Error: The folder '/proc' of --allow-root is not on a file system known to be local`, naming the workarounds
`--accept-reduced-guarantees` and `use --file-access any.`, with exit code 1.
This scenario is tested by `DictionaryMark_FileAccess_NetworkAllowRootAsProcess_IsUsageError` and
`DictionaryMark_FileAccess_AllowRootNotLocalAsProcess_IsUsageError`.

**FileAccessAcceptReducedGuarantees**: On Linux, a configuration table that reads `/proc/meminfo` and writes `out.md`
next to the configuration file is run with `--allow-root /proc`, `--allow-root` for its folder and
`--accept-reduced-guarantees`. The run must exit 0, write `out.md` containing `MemTotal`, and print
`Warning: table job 1 ('out.md'): file access ran with reduced guarantees`. This scenario is tested by
`DictionaryMark_FileAccess_AcceptReducedGuaranteesRootNotLocal_WarnsAndRunsJob`.

**FileAccessCommandLineTrustedOnFileSystemNotLocal**: On Linux, `--input /proc/meminfo` with `--allow-root` naming a
local temporary folder (a contained mode) must exit 0 and print Markdown containing `MemTotal`, with no `Warning:` line
and no `file-access-denied` error, because a command-line path goes through the trusted scope, which works on a file
system that is not known to be local without any opt-in. This scenario is tested by
`DictionaryMark_FileAccess_TrustedInputOnFileSystemNotLocal_ReadUnderContainedMode`.

**FileAccessDefaultRoots**: `--file-access roots` without `--allow-root` must allow table inputs in the working
directory and in the configuration file's folder, and deny an input in another folder; `--file-access no-symlinks`
without `--allow-root` must also confine the tables to those default folders, so a table reading
`../other/secret.yaml` outside both is denied and writes nothing.
This scenario is tested by `DictionaryMark_FileAccess_RootsWithoutAllowRoot_AllowsWorkingAndConfigFolders` and
`DictionaryMark_FileAccess_NoSymlinksWithoutAllowRootAsProcess_ConfinesToTheDefaultFolders`.

**FileAccessHardLinks**: With `--allow-root`, a table input that has a second hard link must be denied with
`file-access-denied` and write nothing, so a hard link cannot give a file outside the folder a name inside it.
This scenario is tested by `DictionaryMark_FileAccess_HardLinkedInputUnderAllowRootAsProcess_IsDenied`.

**FileAccessLetterCase**: An `--allow-root` folder named `site` for a folder stored on disk as `Site` must still allow
the table inside it (exit code 0, no `file-access-denied`) on a case-insensitive file system. The test is linked with
the `windows@` and `macos@` source filters and carries the bounded case-sensitivity skip (see *Acceptance Criteria*).
This scenario is tested by `DictionaryMark_FileAccess_AllowRootInOtherCase_AllowsConfigJobsInside`.

**FileAccessLetterCaseDistinct**: On a case-sensitive file system, with `--allow-root` naming the folder `Site`, a
sibling folder `site` must be outside it: a table whose input lies in `site` and a table whose output lies in `site`
must each fail with `file-access-denied` and write nothing, while the table inside `Site` is generated (exit code 1).
The test is linked with the `ubuntu@` source filter and carries the bounded case-insensitivity skip (see *Acceptance
Criteria*).
This scenario is tested by `DictionaryMark_FileAccess_AllowRootCaseDistinctFolder_DeniesConfigJobsOutside`.

**FileAccessConfigPathsJudged**: Every input file of a table must be judged by the file actually opened: a literal
input outside the allowed folder is denied; everything a glob pattern meets is judged, so a folder link leading outside
the folder fails its table (`The path 'linked' was denied`) instead of being skipped; and an input reached through a
directory link is denied under `no-symlinks`.
This scenario is tested by `DictionaryMark_FileAccess_AllowRootAsProcess_ConfinesConfigJobs`,
`DictionaryMark_FileAccess_GlobMatchOutsideRoots_IsDeniedNotSkipped` and
`DictionaryMark_FileAccess_NoSymlinksAsProcess_DeniesLinkedConfigInput`.

**FileAccessBeforeLookup**: A literal input must be judged before it is looked up: a missing file outside the allowed
folder must be reported as `file-access-denied`, while a missing file inside it is reported as not found.
This scenario is tested by `DictionaryMark_FileAccess_LiteralConfigInputs_JudgedBeforeLookup`.

**FileAccessSizeLimit**: A table input of 16 MiB + 1 bytes must fail its table with
`Error: table job 1 ('big.md'): Failed to read file 'big.yaml': The file 'big.yaml' is larger than the allowed size.`;
the other table must still be written, the summary must be `1 of 2 table jobs failed.`, the exit code must be 1, and
no `Unexpected error` may appear.
This scenario is tested by `DictionaryMark_FileAccess_ConfigInputOverSizeLimit_FailsTableWithReadError`.

**FileAccessOutputs**: A table output outside the allowed folder must be denied before anything is created: neither
the file nor its folder may exist afterwards, while the other tables still run.
This scenario is tested by `DictionaryMark_FileAccess_AllowRootAsProcess_ConfinesConfigJobs` and
`DictionaryMark_FileAccess_DeniedJob_OtherJobsRunAndExitCodeIsOne`.

**FileAccessNeverList**: In the default mode, a table output with a colon outside a Windows drive (`out.md:stream`)
must be refused (`the path contains a colon`) before anything is written, and on Windows a table output
`//server/share/out.md` must be refused (`network paths are not permitted`); the network-path rule is checked on every
platform by **FileAccessPatternNeverList** and **ConfigRootAsText**. A device
input (`NUL` on Windows, `/dev/null` elsewhere), an input with a control character (`the path contains a control
character`) and an input that is a folder (`The file 'sub' is not a regular file.`) must each fail their table; the
valid table must still be written, the summary must be `3 of 4 table jobs failed.`, and no refused output may be
created.
This scenario is tested by `DictionaryMark_FileAccess_DefaultMode_NeverListRefusesConfigPaths` and
`DictionaryMark_FileAccess_DefaultMode_NeverListRefusesDeviceControlCharacterAndFolderInputs`.

**FileAccessPatternNeverList**: A table input pattern `//dictionarymark-test.invalid/share/*.yaml` must be refused by
the network-path rule (`Failed to resolve input pattern '...'` with `network paths are not permitted`) before anything
is listed, not reported as an empty listing; the other table must still run.
This scenario is tested by `DictionaryMark_FileAccess_NetworkInputPattern_RefusedBeforeListing`.

**FileAccessDenial**: With `--allow-root` naming the configuration file's folder, a table writing `../out/a.md` must be
reported as `Error: table job 1 ('../out/a.md'): file-access-denied:`.
This scenario is tested by `DictionaryMark_FileAccess_DeniedJob_OtherJobsRunAndExitCodeIsOne`.

**FileAccessCommandLineTrusted**: Command-line paths must not be judged: absolute `--input`, `--output` and `--log`
paths outside the allowed folder must be generated and written; relative paths with `--root`, and absolute paths,
must stay trusted under a configuration `root` key; and a `--config` file outside the allowed folder must be read,
and a `--results` file outside it written.
This scenario is tested by `DictionaryMark_FileAccess_CommandLinePaths_AreNotJudged`,
`DictionaryMark_FileAccess_CommandLineRootOrAbsolutePaths_StayTrustedUnderConfigRoot` and
`DictionaryMark_FileAccess_ConfigAndResultsPaths_AreNotJudged`.

**FileAccessConfigRootDoesNotWiden**: With `--allow-root` naming the configuration file's folder and a `root` key
naming another folder, the table under the root key must be denied and write nothing.
This scenario is tested by `DictionaryMark_FileAccess_ConfigRootKey_DoesNotWidenAllowedFolders`.

**FileAccessConfigRootRelocated**: A relative `--input` pattern or `--output` path that a configuration `root` key
moves (no `--root`, a configuration file with a `root` key and no `tables`) must be judged by the file-access mode
exactly like a table path. With `--allow-root` naming the configuration file's folder and a `root` naming a folder
outside it, a relative `--input` and a relative `--output` must be denied; with a `root` inside the allowed folder both
must be generated.
This scenario is tested by `DictionaryMark_FileAccess_ConfigRootRelocatedInput_IsDenied`,
`DictionaryMark_FileAccess_ConfigRootRelocatedOutput_IsDenied` and
`DictionaryMark_FileAccess_ConfigRootRelocatedPathsInsideRoots_AreGenerated`.

**FileAccessRelocatedRefusal**: A denied relocated `--input` must be reported with `Error: file-access-denied:` and a
non-zero exit code without its content being read; a denied relocated `--output` (with an absolute, trusted input)
must be refused before anything is written, not even the folder.
This scenario is tested by `DictionaryMark_FileAccess_ConfigRootRelocatedInput_IsDenied` and
`DictionaryMark_FileAccess_ConfigRootRelocatedOutput_IsDenied`.

**FileAccessRelocatedDefaultRoots**: With `--file-access roots` and no `--allow-root`, a configuration `root: ..` that
moves relative command-line inputs to the parent folder must allow inputs in the configuration file's folder and in the
working directory (exit code 0, both entries generated), and deny an input in another folder with
`Error: file-access-denied:` without showing its content.
This scenario is tested by
`DictionaryMark_FileAccess_ConfigRootRelocatedUnderRootsWithoutAllowRoot_AllowsWorkingAndConfigFolders`.

The `${VAR}` scenarios below run under each contained mode: `roots`, `no-symlinks`, and `--allow-root`, which
implies `roots`.

**FileAccessConfigEnvironmentRefused**: A `${VAR}` reference in a configuration table `output` and in a table `input`
must be refused with exit code 1 and an error naming the configuration file, the job (`table job 1`) and the key
(`key 'output'`, `key 'input'`); no file or folder named by the variable may be created.
This scenario is tested by `DictionaryMark_FileAccess_ConfigOutputEnvironmentVariableAsProcess_RefusedWithoutLeak` and
`DictionaryMark_FileAccess_ConfigInputEnvironmentVariableAsProcess_RefusedWithoutLeak`.

**FileAccessConfigEnvironmentRefusedRoot**: A `${VAR}` reference in the `root` key must be refused with an error naming
the configuration file and `key 'root'`, both for a configuration with tables and for a command-line `--input` and
`--output` that the key would relocate.
This scenario is tested by
`DictionaryMark_FileAccess_ConfigRootEnvironmentVariableAsProcess_RefusedForTablesAndRelocatedCommandLine`.

**FileAccessConfigEnvironmentNoLeak**: In every refusal above, a variable that holds a distinctive secret value must
not appear anywhere in the output, nor in the `--log` file when it exists; the error for a defined and for an
undefined variable must be identical, and must not say that the variable is not defined.
This scenario is tested by `DictionaryMark_FileAccess_ConfigOutputEnvironmentVariableAsProcess_RefusedWithoutLeak`,
`DictionaryMark_FileAccess_ConfigInputEnvironmentVariableAsProcess_RefusedWithoutLeak` and
`DictionaryMark_FileAccess_ConfigRootEnvironmentVariableAsProcess_RefusedForTablesAndRelocatedCommandLine`.

**FileAccessConfigEnvironmentBeforeRead**: Under `--file-access roots`, a configuration whose first table is valid and
writes into a new folder and whose second table names its output by a `${VAR}` must be refused naming the file,
`table job 2` and `key 'output'`, before any table runs: no report of table 1 may appear, and neither table 1's folder
nor the second output may be created.
This scenario is tested by `DictionaryMark_FileAccess_ConfigEnvironmentVariableAsProcess_StopsRunBeforeAnyJob`.

**FileAccessConfigEnvironmentExpandedInAnyMode**: With `--file-access any`, `${VAR}` references in table inputs and
outputs and in the `root` key must still be expanded and the output written with exit code 0.
This scenario is tested by `DictionaryMark_FileAccess_ConfigEnvironmentVariablesAsProcess_AnyModeStillExpands` and
`DictionaryMark_Config_EnvironmentVariableInRootKey_ExpandedInDefaultAndAnyModes`.

**FileAccessCommandLineEnvironmentExpanded**: Under `--file-access roots`, `${VAR}` in `--root` and `--output` on the
command line must still be expanded and the output written with exit code 0. (The tool expands `${VAR}` in
`--config`, `--root`, `--input` and `--output`; `--log` and `--results` paths are used as typed.)
This scenario is tested by `DictionaryMark_FileAccess_CommandLineEnvironmentVariablesAsProcess_StillExpandedUnderRoots`.

**FileAccessWrittenPathMessages**: With `--allow-root` naming the configuration file's folder, a table whose input is
`../other/more.yaml`, a table whose glob `../other/*.yaml` starts outside, a table whose literal input does not exist,
and a table whose output is `../out/d.md` must report their failures with the path as written
(`The file '../other/more.yaml' was denied`, `The path '../other' was denied`,
`Input file 'missing.yaml' was not found.`, `The file '../out/d.md' was denied`), keeping `file-access-denied` and the
job label; neither the console output nor the `--log` file may contain the temporary folder or the working directory.
This scenario is tested by `DictionaryMark_FileAccess_DeniedAndMissingConfigPathsAsProcess_ShowNoHostPath`.

**FileAccessWrittenPathFailures**: Four tables whose input is a folder (`folder.yaml`), whose input is invalid YAML
(`bad.yaml`), whose inputs conflict (`a.yaml` and `b.yaml`) and whose output `out/blocked.md` is a folder must report
`Failed to read file 'folder.yaml': The file 'folder.yaml' is not a regular file.`, `Invalid YAML in file 'bad.yaml'`,
`Conflict: term 'API' differs in definition between a.yaml and b.yaml.` and `Failed to write output file
'out/blocked.md'`, each after its job label, with exit code 1; neither the console output nor the `--log` file may
contain the temporary folder. This covers the unreadable, invalid-YAML, conflict and write-failure message classes.
This scenario is tested by `DictionaryMark_FileAccess_FailureMessagesAsProcess_ShowWrittenPathsOnly`.

**FileAccessCommandLinePathsInFull**: A missing command-line input `missing.yaml` under `--root` must be reported by
its full path, `Error: Input file '{root}/missing.yaml' was not found.` (in the host's path form), with exit code 1.
This scenario is tested by `DictionaryMark_Generate_MissingCommandLineInput_MessageShowsFullPath`.
