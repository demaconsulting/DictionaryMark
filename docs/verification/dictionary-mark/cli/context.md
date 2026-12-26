### Context

The `Context` unit is verified with unit tests in `ContextTests.cs`. Tests create `Context`
instances from controlled argument arrays and assert on property values, console output, log
file content, and exception types.

#### Verification Approach

`Context` has no unit-level dependencies that require mocking. All dependencies are exercised
directly:

- **`Console`** — stdout and stderr streams are temporarily redirected to `StringWriter`
  instances so that tests can assert on the exact content written without producing console
  noise. This is a test infrastructure technique, not mocking.
- **File system** — tests that exercise log file writing, configuration files and root
  directories create temporary files via `TemporaryDirectory` for automatic cleanup. No
  file-system behavior is stubbed or replaced.
- **ConfigFile, TableJob, PathResolver** — documented dependencies of `Context` from the public API of the
  DictionaryMarkCore library; they run their real logic, so the configuration and root tests confirm how `Context`
  combines them. The tool tests see only this public API.
- **File-access scope options** — `Context` builds FileScope `ScopeOptions`, a public immutable record, so the tests
  assert its `LinkMode`, `Roots` and `BaseDirectory` directly. What the options allow is also observed through
  generation: a test helper (`Allows`) writes a one-term dictionary at the probed path when no file is there, runs a
  configuration-table job (one with an index, so its input is judged) reading that path, written relative to the base
  folder, through `DictionaryGenerator.GenerateJob` under the options, and treats the path as allowed when no error of
  kind `FileAccessDenied` is reported (any other failure fails the test); it deletes the file again only when it
  created it. FileScope makes the decision on the opened file with its real implementation.

#### Test Environment

Tests that write log or configuration files use `TemporaryDirectory` for automatic cleanup. The file-access probe of
the working directory uses a uniquely named file, which the helper deletes when it created it.
Tests of a relative `--root` or `--config` must not change `Environment.CurrentDirectory`: they
create a uniquely named directory under the working directory (the test output folder) and delete
it in a `finally` block. Tests of `${VAR}` expansion set a uniquely named environment variable and
remove it in a `finally` block. The test class runs in the `Sequential` collection.

#### Acceptance Criteria

- All unit tests in `ContextTests.cs` pass with zero failures.
- All requirements linked to the `Context` unit have at least one passing test scenario.
- No test is marked as an expected failure. Two bounded skips exist:
  `Context_ReadFileAccess_AllowRootOnFileSystemNotLocal_IsUsageError` and
  `Context_ReadFileAccess_AcceptReducedGuaranteesWithRootNotLocal_IsAccepted` skip on Windows and macOS, because they
  need Linux and its `/proc` file system (a file system FileScope does not know to be local); they are linked with the
  `ubuntu@` source filter, so the Linux CI result is the evidence.

#### Test Scenarios

**Context_Create_NoArguments_ReturnsDefaultContext**: Verifies that a `Context` created with an
empty argument array has all flags false, `ResultsFile` null, `HeadingDepth` 1, and `ExitCode`
0, confirming the default state is well-defined. This scenario is tested by
`Context_Create_NoArguments_ReturnsDefaultContext`.

**Context_Create_VersionFlag_SetsVersionTrue**: Verifies that `--version` sets `Version` to
true while all other flags remain false and `ExitCode` is 0. This scenario is tested by
`Context_Create_VersionFlag_SetsVersionTrue`.

**Context_Create_ShortVersionFlag_SetsVersionTrue**: Verifies that the short alias `-v` also
sets `Version` to true with `ExitCode` 0. This scenario is tested by
`Context_Create_ShortVersionFlag_SetsVersionTrue`.

**Context_Create_HelpFlag_SetsHelpTrue**: Verifies that `--help` sets `Help` to true while
`Version` remains false and `ExitCode` is 0. This scenario is tested by
`Context_Create_HelpFlag_SetsHelpTrue`.

**Context_Create_ShortHelpFlag_H_SetsHelpTrue**: Verifies that `-h` sets `Help` to true with
`ExitCode` 0. This scenario is tested by `Context_Create_ShortHelpFlag_H_SetsHelpTrue`.

**Context_Create_ShortHelpFlag_Question_SetsHelpTrue**: Verifies that `-?` sets `Help` to true
with `ExitCode` 0. This scenario is tested by
`Context_Create_ShortHelpFlag_Question_SetsHelpTrue`.

**Context_Create_SilentFlag_SetsSilentTrue**: Verifies that `--silent` sets `Silent` to true
with `ExitCode` 0. This scenario is tested by `Context_Create_SilentFlag_SetsSilentTrue`.

**Context_Create_ValidateFlag_SetsValidateTrue**: Verifies that `--validate` sets `Validate` to
true with `ExitCode` 0. This scenario is tested by `Context_Create_ValidateFlag_SetsValidateTrue`.

**Context_Create_ResultsFlag_SetsResultsFile**: Verifies that `--results test.trx` sets
`ResultsFile` to `"test.trx"` with `ExitCode` 0. This scenario is tested by
`Context_Create_ResultsFlag_SetsResultsFile`.

**Context_Create_LogFlag_OpensLogFile**: Verifies that `--log <path>` creates the log file on
disk and that a subsequent `WriteLine` call produces content in that file after `Dispose`. This
scenario is tested by `Context_Create_LogFlag_OpensLogFile`.

**Context_Create_UnknownArgument_ThrowsArgumentException**: Verifies that an unrecognized flag
causes `Create` to throw `ArgumentException` with "Unsupported argument" in the message. This
scenario is tested by `Context_Create_UnknownArgument_ThrowsArgumentException`.

**Context_Create_LogFlag_WithoutValue_ThrowsArgumentException**: Verifies that `--log` supplied
without a following value causes `Create` to throw `ArgumentException` mentioning `"--log"`.
This scenario is tested by `Context_Create_LogFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException**: Verifies that `--results`
supplied without a following value causes `Create` to throw `ArgumentException` mentioning
`"--results"`. This scenario is tested by
`Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ResultAliasFlag_SetsResultsFile**: Verifies that the `--result` alias (without
the trailing `s`) sets `ResultsFile` to `"test.trx"` with `ExitCode` 0. This scenario is
tested by `Context_Create_ResultAliasFlag_SetsResultsFile`.

**Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException**: Verifies that `--result`
supplied without a following value causes `Create` to throw `ArgumentException` mentioning
`"--result"`. This scenario is tested by
`Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_SetsHeadingDepth**: Verifies that `--depth 3` sets `HeadingDepth` to
3. This scenario is tested by `Context_Create_DepthFlag_SetsHeadingDepth`.

**Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth**: Verifies that when `--depth` is not
supplied, `HeadingDepth` defaults to 1. This scenario is tested by
`Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth`.

**Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException**: Verifies that `--depth`
supplied without a following value causes `Create` to throw `ArgumentException` mentioning
`"--depth"`. This scenario is tested by
`Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException**: Verifies that `--depth`
supplied with a non-integer value causes `Create` to throw `ArgumentException`. This scenario
is tested by `Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException**: Verifies that `--depth 0` is
rejected as out-of-range with `ArgumentException`. This scenario is tested by
`Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException`.

**Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException**: Verifies that `--depth 7`
is rejected as out-of-range with `ArgumentException` (valid range is 1–6). This scenario is
tested by `Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException`.

**Context_WriteLine_NotSilent_WritesToConsole**: Verifies that `WriteLine` writes the message to
captured stdout when `Silent` is false. This scenario is tested by
`Context_WriteLine_NotSilent_WritesToConsole`.

**Context_WriteLine_Silent_DoesNotWriteToConsole**: Verifies that `WriteLine` suppresses console
output when `Silent` is true. This scenario is tested by
`Context_WriteLine_Silent_DoesNotWriteToConsole`.

**Context_WriteError_Silent_DoesNotWriteToConsole**: Verifies that `WriteError` suppresses
console output when `Silent` is true. This scenario is tested by
`Context_WriteError_Silent_DoesNotWriteToConsole`.

**Context_WriteWarning_WritesErrorStreamAndLogWithoutSettingExitCode**: Verifies that `WriteWarning` writes the warning
to the captured error output and to the `--log` file and leaves `ExitCode` at 0, and that with `--silent` the warning
is kept off the error output but still written to the log, again with `ExitCode` 0. This scenario is tested by
`Context_WriteWarning_WritesErrorStreamAndLogWithoutSettingExitCode`.

**Context_WriteError_SetsErrorExitCode**: Verifies that calling `WriteError` sets `ExitCode` to
1 regardless of other flags. This scenario is tested by `Context_WriteError_SetsErrorExitCode`.

**Context_WriteError_NotSilent_WritesToConsole**: Verifies that `WriteError` writes the error
message to captured stderr when `Silent` is false. This scenario is tested by
`Context_WriteError_NotSilent_WritesToConsole`.

**Context_WriteError_WritesToLogFile**: Verifies that `WriteError` writes the error message to
the open log file even in silent mode. This scenario is tested by
`Context_WriteError_WritesToLogFile`.

**Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException**: Verifies that specifying
a directory path as the log file path causes `Create` to throw `InvalidOperationException`. This
scenario is tested by `Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException`.

**Context_Create_InputFlag_AddsPattern**: Verifies that `--input *.yaml` adds `"*.yaml"` to
`InputPatterns`. This scenario is tested by `Context_Create_InputFlag_AddsPattern`.

**Context_Create_ShortInputFlag_AddsPattern**: Verifies that the short alias `-i *.yaml` also
adds `"*.yaml"` to `InputPatterns`. This scenario is tested by
`Context_Create_ShortInputFlag_AddsPattern`.

**Context_Create_MultipleInputFlags_AddsAllPatterns**: Verifies that supplying `--input` twice
produces two entries in `InputPatterns`. This scenario is tested by
`Context_Create_MultipleInputFlags_AddsAllPatterns`.

**Context_Create_OutputFlag_SetsOutputFile**: Verifies that `--output output.md` sets
`OutputFile` to `"output.md"`. This scenario is tested by
`Context_Create_OutputFlag_SetsOutputFile`.

**Context_Create_FormatFlag_Table_SetsTableFormat**: Verifies that `--format table` sets
`Format` to `OutputFormat.Table`. This scenario is tested by
`Context_Create_FormatFlag_Table_SetsTableFormat`.

**Context_Create_FormatFlag_Bullets_SetsBulletsFormat**: Verifies that `--format bullets` sets
`Format` to `OutputFormat.Bullets`. This scenario is tested by
`Context_Create_FormatFlag_Bullets_SetsBulletsFormat`.

**Context_Create_SectionFlag_SetsSectionHeading**: Verifies that `--section Glossary` sets
`SectionHeading` to `"Glossary"`. This scenario is tested by
`Context_Create_SectionFlag_SetsSectionHeading`.

**Context_Create_TermHeaderFlag_SetsTermHeader**: Verifies that `--term-header Word` sets
`TermHeader` to `"Word"`. This scenario is tested by `Context_Create_TermHeaderFlag_SetsTermHeader`.

**Context_Create_DefinitionHeaderFlag_SetsDefinitionHeader**: Verifies that `--def-header
Meaning` sets `DefinitionHeader` to `"Meaning"`. This scenario is tested by
`Context_Create_DefinitionHeaderFlag_SetsDefinitionHeader`.

**Context_Create_SortFlag_Alpha_SetsAlphabetical**: Verifies that `--sort alpha` sets `SortBy`
to `SortOrder.Alphabetical`. This scenario is tested by `Context_Create_SortFlag_Alpha_SetsAlphabetical`.

**Context_Create_SortFlag_File_SetsFileOrder**: Verifies that `--sort file` sets `SortBy` to
`SortOrder.FileOrder`. This scenario is tested by `Context_Create_SortFlag_File_SetsFileOrder`.

**Context_Create_InputFlag_WithoutValue_ThrowsArgumentException**: Verifies that `--input`
supplied without a following value causes `Create` to throw `ArgumentException` mentioning
`"--input"`. This scenario is tested by
`Context_Create_InputFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_OutputFlag_WithoutValue_ThrowsArgumentException**: Verifies that `--output`
supplied without a following value causes `Create` to throw `ArgumentException` mentioning
`"--output"`. This scenario is tested by
`Context_Create_OutputFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_FormatFlag_InvalidValue_ThrowsArgumentException**: Verifies that `--format`
supplied with an unrecognized value causes `Create` to throw `ArgumentException`. This scenario
is tested by `Context_Create_FormatFlag_InvalidValue_ThrowsArgumentException`.

**Context_Create_SortFlag_InvalidValue_ThrowsArgumentException**: Verifies that `--sort`
supplied with an unrecognized value causes `Create` to throw `ArgumentException`. This scenario
is tested by `Context_Create_SortFlag_InvalidValue_ThrowsArgumentException`.

**Context_Create_NoInputFlag_InputPatternsEmpty**: Verifies that `InputPatterns` is an empty
list when no `--input` flag is supplied. This scenario is tested by
`Context_Create_NoInputFlag_InputPatternsEmpty`.

**Context_Create_NoOutputFlag_OutputFileNull**: Verifies that `OutputFile` is null when no
`--output` flag is supplied. This scenario is tested by `Context_Create_NoOutputFlag_OutputFileNull`.

**Context_Create_DefaultFormat_IsBullets**: Verifies that `Format` defaults to
`OutputFormat.Bullets` when `--format` is not supplied. This scenario is tested by
`Context_Create_DefaultFormat_IsBullets`.

**Context_Create_DefaultSort_IsFileOrder**: Verifies that `SortBy` defaults to
`SortOrder.FileOrder` when `--sort` is not supplied. This scenario is tested by
`Context_Create_DefaultSort_IsFileOrder`.

**Context_Create_Defaults_KindTermsAndHeaders**: Verifies `Kind` defaults to terms and the use/where
headers take their defaults. This scenario is tested by
`Context_Create_Defaults_KindTermsAndHeaders`.

**Context_Create_DeprecatedOptions_AreParsed**: Verifies `--kind deprecated`, `--use-header`,
and `--where-header` are parsed. This scenario is tested by
`Context_Create_DeprecatedOptions_AreParsed`.

**Context_Create_KindOption_SelectsInputKind**: Verifies that `--kind DEPRECATED` selects the deprecated kind and
`--kind terms` the terms kind, so the value is accepted in any letter case. This scenario is tested by
`Context_Create_KindOption_SelectsInputKind`.

**Context_Create_UseAndWhereHeaderOptions_SetHeaders**: Verifies that `--use-header Prefer` and
`--where-header "Seen in"` set the replacement and usage column headers. This scenario is tested by
`Context_Create_UseAndWhereHeaderOptions_SetHeaders`.

**Context_Create_TermHeaderOption_TrackedAsSpecified**: Verifies that `--term-header Avoid` is recorded as given with
its value, and that a run without `--term-header` (here with `--kind deprecated`) records it as not given, so the
default header can depend on the kind. This scenario is tested by
`Context_Create_TermHeaderOption_TrackedAsSpecified`.

**Context_Create_InvalidKind_ThrowsArgumentException**: Verifies an unrecognized `--kind` value is rejected with an
`ArgumentException` whose message names the accepted values (`--kind requires 'terms' or 'deprecated'`). This
scenario is tested by `Context_Create_InvalidKind_ThrowsArgumentException`.

**Context_Create_ColumnWidthsFlag_SetsColumnWidths**: Verifies that `--column-widths 25,75` and
`20 , 50 , 30` (with spaces) are parsed in order and recorded in the command-line layer. This
scenario is tested by `Context_Create_ColumnWidthsFlag_SetsColumnWidths`.

**Context_Create_ColumnWidthsFlag_InvalidValue_ThrowsArgumentException**: Verifies that `0,1`,
`-1,2`, `1.5,2`, `a,b`, `25,`, an empty value, `1` and `1,2,3,4` are each rejected with the
"2 or 3 comma-separated positive integers" message. This scenario is tested by
`Context_Create_ColumnWidthsFlag_InvalidValue_ThrowsArgumentException`.

**Context_Create_ColumnWidthsFlag_WithoutValue_ThrowsArgumentException**: Verifies that
`--column-widths` without a value is rejected. This scenario is tested by
`Context_Create_ColumnWidthsFlag_WithoutValue_ThrowsArgumentException`.

**Context_Create_ColumnWidthsCountMismatch_ThrowsArgumentException**: Verifies that three widths
for a terms table are rejected when the jobs are built. This scenario is tested by
`Context_Create_ColumnWidthsCountMismatch_ThrowsArgumentException`.

**Context_Create_ConfigFlag_LoadsTableJobs**: Verifies that `--config` with two tables gives two
jobs with merged formats, the sequence input, and the label `table job 2 ('b.md')`. This scenario
is tested by `Context_Create_ConfigFlag_LoadsTableJobs`.

**Context_Create_ConfigFlagTwice_ThrowsArgumentException**: Verifies that a repeated `--config`
is rejected. This scenario is tested by `Context_Create_ConfigFlagTwice_ThrowsArgumentException`.

**Context_Create_ConfigWithTablesAndInput_ThrowsArgumentException** and
**Context_Create_ConfigWithTablesAndOutput_ThrowsArgumentException**: Verify that `--input` and
`--output` are rejected, naming the configuration file, when the file defines tables. These
scenarios are tested by `Context_Create_ConfigWithTablesAndInput_ThrowsArgumentException` and
`Context_Create_ConfigWithTablesAndOutput_ThrowsArgumentException`.

**Context_Create_ConfigWithoutTables_AppliesDefaultsToCommandLineJob**: Verifies that a
configuration file without tables supplies defaults to the single command-line job, while an
explicit `--depth` still wins. This scenario is tested by
`Context_Create_ConfigWithoutTables_AppliesDefaultsToCommandLineJob`.

**Context_Create_FormattingFlags_RecordedAsCommandLineLayer** and
**Context_Create_NoFormattingFlags_CommandLineLayerEmpty**: Verify that exactly the formatting
options given are recorded in `CommandLineFormatting`, and that it is empty when none are given.
These scenarios are tested by `Context_Create_FormattingFlags_RecordedAsCommandLineLayer` and
`Context_Create_NoFormattingFlags_CommandLineLayerEmpty`.

**Context_Create_ConfigPathEnvironmentVariable_Expanded**: Verifies that `${VAR}` in the
`--config` path is expanded. This scenario is tested by
`Context_Create_ConfigPathEnvironmentVariable_Expanded`.

**Context_Create_RootFlag_SetsRootDirectory**,
**Context_Create_RootFlagRelativeWithParentSegments_ResolvedAgainstWorkingDirectory** and
**Context_Create_RootFlagEnvironmentVariable_Expanded**: Verify that `--root` resolves an absolute
path, a relative `sub/../{name}` path against the working directory, and a `${VAR}` reference to
the full path of the directory. These scenarios are tested by
`Context_Create_RootFlag_SetsRootDirectory`,
`Context_Create_RootFlagRelativeWithParentSegments_ResolvedAgainstWorkingDirectory` and
`Context_Create_RootFlagEnvironmentVariable_Expanded`.

**Context_Create_RootFlagMissingDirectory_ThrowsInvalidOperationException**,
**Context_Create_RootFlagTwice_ThrowsArgumentException**,
**Context_Create_RootFlagWithoutValue_ThrowsArgumentException** and
**Context_Create_RootFlagEmpty_ThrowsArgumentException**: Verify the error paths of `--root`: a
missing directory (message naming the directory and option), a repeated option, a missing value
and a whitespace value. These scenarios are tested by the tests of the same names.

**Context_Create_RootFlagInvalidCharacter_ThrowsInvalidOperationException** and
**Context_Create_ConfigFlagInvalidCharacter_ThrowsInvalidOperationException**: Verify that a
`--root` or `--config` value containing a null character (invalid on every platform) is reported
as `InvalidOperationException` naming the option and the value (`Invalid --root option '...'`,
`Invalid config file path '...'`), so `Program.Main` prints a clean error. These scenarios are
tested by the tests of the same names.

**Context_Create_RootFlag_AppliedToCommandLineJob**,
**Context_Create_RootFlag_AppliedToConfigTables**, **Context_Create_RootFlag_OverridesConfigRoot**,
**Context_Create_ConfigRoot_AppliedToConfigTables**, **Context_Create_ConfigRoot_AppliedToCommandLineJob**,
**Context_Create_NoRoot_ConfigTablesUseConfigDirectory** and
**Context_Create_NoRoot_CommandLineJobUsesWorkingDirectory**: Verify every cell of the
base-directory precedence table by checking `TableJob.BaseDirectory` of the created jobs. These
scenarios are tested by the tests of the same names.

**Context_Create_RootFlag_ConfigPathNotResolvedAgainstRoot**: Verifies that a relative `--config`
is resolved against the working directory even when `--root` names a different directory. This
scenario is tested by `Context_Create_RootFlag_ConfigPathNotResolvedAgainstRoot`.

**Context_Create_ConfigRootWithoutTables_CommandLineJobPathsAreJudged**: Verifies that with `--config` naming a file
with a `root` key and no tables, and no `--root`, the command-line job is marked so that its relative paths are judged
and its absolute paths are not. This scenario is tested by
`Context_Create_ConfigRootWithoutTables_CommandLineJobPathsAreJudged`.

**Context_Create_ConfigRootAndRootFlag_CommandLineJobStaysTrusted**: Verifies that `--root` keeps the command-line job
trusted even when the file has a `root` key. This scenario is tested by
`Context_Create_ConfigRootAndRootFlag_CommandLineJobStaysTrusted`.

**Context_Create_ConfigWithoutRoot_CommandLineJobStaysTrusted**: Verifies that the command-line job is trusted when the
configuration file has no `root` key and when there is no configuration file. This scenario is tested by
`Context_Create_ConfigWithoutRoot_CommandLineJobStaysTrusted`.

**Context_Create_ConfigRoot_CommandLineJobKeepsRootTextBeforeNormalization**: Verifies that the command-line job that
the configuration file's root key relocates is given the root key as written, with its `..` segments kept, while its
resolved base directory is normalized; a root key such as `//host/share` therefore keeps the form that the
file-access check refuses as a network path. This scenario is tested by
`Context_Create_ConfigRoot_CommandLineJobKeepsRootTextBeforeNormalization`.

**Context_Create_RestrictiveModeWithEnvironmentOutput_ThrowsWithoutLeak**,
**Context_Create_RestrictiveModeWithEnvironmentInput_ThrowsWithoutLeak** and
**Context_Create_RestrictiveModeWithEnvironmentRoot_ThrowsWhetherDefinedOrNot**: Verifies, for each of `--file-access
roots`, `no-symlinks`, `roots,no-symlinks` and `--allow-root .` (implied roots), that a `${VAR}` reference in the
configuration's table output, table input or `root` makes `Context.Create` throw `InvalidOperationException` that names
the file, the job and the key and contains neither the value of the (defined) variable nor its name; the output case
also checks that nothing was created, and the root case that the message is identical when the variable is defined
and when it is not, and never says that it is not defined. These scenarios are tested by the tests of the same names.

**Context_Create_RootsWithEnvironmentRootAndCommandLinePaths_Throws**: Verifies that the root refusal also stops a run
with a command-line `--input` and `--output` that the key would relocate, and one with `--root` (the file is checked
regardless). This scenario is tested by `Context_Create_RootsWithEnvironmentRootAndCommandLinePaths_Throws`.

**Context_Create_AnyModeWithEnvironmentConfigPaths_Expands**: Verifies that with no file-access option, and with
`--file-access any`, the `root` reference is expanded and the job keeps its `${VAR}` paths for expansion when it runs.
This scenario is tested by `Context_Create_AnyModeWithEnvironmentConfigPaths_Expands`.

**Context_Create_RootsWithCommandLineEnvironmentPaths_StillExpanded**: Verifies that under `--file-access roots`
`${VAR}` in `--config` and `--root` is still expanded and `--input` and `--output` are accepted. This scenario is
tested by `Context_Create_RootsWithCommandLineEnvironmentPaths_StillExpanded`.

**Context_ReadFileAccess_WithoutOptions_IsFollowModeWithoutRoots**: Test that without either option the scope options
are FileScope's follow mode (`LinkMode.Follow`) without roots, with the full path of the working directory as base
folder. This scenario is tested by `Context_ReadFileAccess_WithoutOptions_IsFollowModeWithoutRoots`.

**Context_ReadFileAccess_EachMode_MapsOntoItsLinkMode**: Test that each mode, in any letter case and with spaces around
its tokens, maps onto its link mode: `any` onto `Follow` without roots, `roots` onto `Within`, and `no-symlinks`,
`roots,no-symlinks` and `NO-SYMLINKS, roots` onto `Block`, the contained modes with the working directory as the only
default root. This scenario is tested by `Context_ReadFileAccess_EachMode_MapsOntoItsLinkMode`.

**Context_ReadFileAccess_InvalidMode_IsUsageErrorListingTheModes**: Test that a value that is not a mode is a usage
error that lists the modes. This scenario is tested by `Context_ReadFileAccess_InvalidMode_IsUsageErrorListingTheModes`.

**Context_ReadFileAccess_AllowRootAlone_ConfinesToTheNamedFolders**: Test that `--allow-root` alone builds the `roots`
(within) options confined to the folders it names (a relative folder taken from the working directory), which replace
the default folders: observed through generation, a file in each named folder is read, while a file in the folder of the
input and a file in the working directory are denied. This scenario is tested by
`Context_ReadFileAccess_AllowRootAlone_ConfinesToTheNamedFolders`.

**Context_ReadFileAccess_AllowRootWithNoSymlinks_IsBlockModeWithTheNamedFolders**: Test that `--allow-root` with
`--file-access no-symlinks` is accepted and gives the block mode confined to the named folder, the same options as
`roots,no-symlinks`. This scenario is tested by
`Context_ReadFileAccess_AllowRootWithNoSymlinks_IsBlockModeWithTheNamedFolders`.

**Context_ReadFileAccess_AllowRootWithAny_IsUsageErrorNamingTheConflict**: Test that `--allow-root` with
`--file-access any` (in any letter case), which confines nothing, is a usage error that names the conflict and how to
fix it. This scenario is tested by `Context_ReadFileAccess_AllowRootWithAny_IsUsageErrorNamingTheConflict`.

**Context_ReadFileAccess_AllowRootThatDoesNotExist_IsUsageError**: Test that an `--allow-root` folder that does not
exist (or is a file) is a usage error. This scenario is tested by
`Context_ReadFileAccess_AllowRootThatDoesNotExist_IsUsageError`.

**Context_ReadFileAccess_AllowRootNetworkLocation_IsUsageError**: Test that an `--allow-root` naming a network location
(`//dictionarymark-test.invalid/share`, and the backslash UNC spelling) is a usage error, decided from its text so no
host is contacted, with the message that the contained modes allow only folders on a local file system. This scenario
is tested by `Context_ReadFileAccess_AllowRootNetworkLocation_IsUsageError`.

**Context_ReadFileAccess_AllowRootOnFileSystemNotLocal_IsUsageError**: Test on Linux that `--allow-root /proc` with
`--file-access roots` is a usage error starting `The folder '/proc' of --allow-root is not on a file system known to be
local` and naming the workarounds `--accept-reduced-guarantees` and `use --file-access any.` This scenario is tested by
`Context_ReadFileAccess_AllowRootOnFileSystemNotLocal_IsUsageError`.

**Context_ReadFileAccess_AcceptReducedGuaranteesInContainedMode_SetsTheOption**: Test that `ReadFileAccess` in the
`roots` mode over a temporary folder sets `AcceptReducedGuarantees` when the option is given and leaves it unset when
it is not. This scenario is tested by `Context_ReadFileAccess_AcceptReducedGuaranteesInContainedMode_SetsTheOption`.

**Context_ReadFileAccess_AcceptReducedGuaranteesWithRootNotLocal_IsAccepted**: Test on Linux that `--allow-root /proc`
in the `roots` mode with the option is accepted, with `/proc` as the root and `AcceptReducedGuarantees` set, instead of
being a usage error. This scenario is tested by
`Context_ReadFileAccess_AcceptReducedGuaranteesWithRootNotLocal_IsAccepted`.

**Context_ReadFileAccess_AcceptReducedGuaranteesWithoutContainedMode_IsUsageError**: Test that the option without a
contained mode (no `--file-access`, and `--file-access any`) is a usage error with the exact message
`The option --accept-reduced-guarantees applies only to the contained file-access modes. ...`, which names the ways out.
This scenario is tested by `Context_ReadFileAccess_AcceptReducedGuaranteesWithoutContainedMode_IsUsageError`.

**Context_DefaultRoots_AreTheWorkingDirectoryAndEachInputFolderOutsideIt**: Test that the default folders of the
contained modes are
the working directory and the folder of each input outside it, once each. This scenario is tested by
`Context_DefaultRoots_AreTheWorkingDirectoryAndEachInputFolderOutsideIt`.

**Context_ReadFileAccess_RootsWithoutAllowRoot_UsesTheDefaultRoots**: Test that `--file-access roots` without
`--allow-root` allows the working directory and the folder of the input, and nothing else: observed through
generation, a file in each of the two folders is read and a file in their parent folder is denied. This scenario is
tested by `Context_ReadFileAccess_RootsWithoutAllowRoot_UsesTheDefaultRoots`.

**Context_ReadFileAccess_NoSymlinksWithoutAllowRoot_ConfinesToTheDefaultRoots**: Test that `--file-access no-symlinks`
without `--allow-root` gives the block mode confined to the default folders: observed through generation, a file in
the working directory is read and a file in its parent folder is denied. This scenario is tested by
`Context_ReadFileAccess_NoSymlinksWithoutAllowRoot_ConfinesToTheDefaultRoots`.

**Context_Create_NoFileAccessOptions_IsFollowMode**: Test that without `--file-access` and `--allow-root` the context's
`FileAccess` is the follow mode without roots. This scenario is tested by
`Context_Create_NoFileAccessOptions_IsFollowMode`.

**Context_Create_FileAccessRepeated_LastValueWins**: Test that a repeated --file-access keeps the value of its last
occurrence. This scenario is tested by `Context_Create_FileAccessRepeated_LastValueWins`.

**Context_Create_AllowRootRepeated_AllFoldersAllowed**: Test that a repeated `--allow-root` allows every folder it
names: observed through generation, a file in each named folder is read and a file in their parent folder is denied.
This scenario is tested by `Context_Create_AllowRootRepeated_AllFoldersAllowed`.

**Context_Create_FileAccessMistake_ReportedBeforeConfigIsLoaded**: Test that a mistake in the file-access options is
reported before the config file is loaded. This scenario is tested by
`Context_Create_FileAccessMistake_ReportedBeforeConfigIsLoaded`.

**Context_Create_RootsWithConfig_DefaultRootsIncludeConfigFolder**: Test that `--file-access roots` without
`--allow-root` allows the working directory and the config file's folder: observed through generation, a file in the
configuration folder and a uniquely named file in the working directory are read, and a file in another folder is
denied. This scenario is tested by
`Context_Create_RootsWithConfig_DefaultRootsIncludeConfigFolder`.

**Context_Create_UnknownArgument_MessageHasNoParameterName**: Verifies that the message of the
`ArgumentException` for an unknown argument is exactly `Unsupported argument '--unknown'`. This
scenario is tested by `Context_Create_UnknownArgument_MessageHasNoParameterName`.

**Context_Create_InvalidFormatValue_MessageHasNoParameterName**: Verifies that an invalid `--format`
value is reported exactly as `--format requires 'table' or 'bullets'`. This scenario is tested by
`Context_Create_InvalidFormatValue_MessageHasNoParameterName`.

**Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException**: Verifies that `--log --silent`
is reported as `--log requires a filename argument` instead of taking `--silent` as the file name.
This scenario is tested by `Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException`.

**Context_Create_ResultsFlag_FollowedByOption_ThrowsArgumentException**: Verifies that
`--results --validate` is reported as a missing results file name. This scenario is tested by
`Context_Create_ResultsFlag_FollowedByOption_ThrowsArgumentException`.

**Context_Create_OutputFlag_FollowedByShortOption_ThrowsArgumentException**: Verifies that a short
option of the tool (`-i`) in place of the `--output` value is reported as a missing output path.
This scenario is tested by `Context_Create_OutputFlag_FollowedByShortOption_ThrowsArgumentException`.

**Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile**: Verifies that a value that starts
with `-` but is not an option of the tool (`-results.trx`) is still accepted as the results file.
This scenario is tested by `Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile`.

**Context_Create_LogFlag_MissingFolder_CreatesLogFile**: Verifies that `--log` below a folder that
does not exist creates the folder and writes the log file. This scenario is tested by
`Context_Create_LogFlag_MissingFolder_CreatesLogFile`.

**Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException**: Verifies that a
`--log` path whose parent is an existing file throws `InvalidOperationException` starting with
`Failed to open log file`. This scenario is tested by
`Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException`.
