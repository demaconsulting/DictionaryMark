## Cli

### Verification Approach

The Cli subsystem consists of the `Context` and `HelpCommand` units. It is verified through integration tests in
`CliSubsystemTests.cs` that exercise `Context` and `Program` together. Tests pass controlled argument arrays to
`Context.Create`, then invoke `Program.Run` with the resulting context; captured console output and exit codes are
asserted. No mocking is applied at the subsystem boundary: the tool's units (`Context`, `Program`, `Validation`) and the
public types of the DictionaryMarkCore library that `Context` builds and `Program` calls (`ConfigFile`, `TableJob`,
`DictionaryGenerator`, and the FileScope `ScopeOptions` the library takes) execute their real logic, exercising the
argument-parsing, configuration, job-building and output-routing paths in combination. Error paths that must stop the
run are exercised through `Program.Main` so that the exit code and stderr message are asserted. Tests that write log or
results files use `TemporaryDirectory` to create and clean up temporary file-system fixtures automatically. The help
command is verified through `HelpCommand.Create`, which writes to in-memory writers.

The configuration file format, the table jobs and their formatting precedence are library behavior: their unit and
subsystem scenarios are described in *ConfigFile Verification*, *TableJob Verification* and *Configuration
Verification* of the DictionaryMarkCore library. The scenarios below verify how the command line combines with them.

### Test Environment

No setup is needed beyond the standard test runner. Tests that write log, results, configuration, dictionary or
output files use `TemporaryDirectory` for automatic cleanup. Tests of `${VAR}` handling set the uniquely named variable
`DICTIONARYMARK_CLI_SUBSYSTEM_TEST` in the test process and remove it in a `finally` block; tests that capture the
console streams restore them in a `finally` block.

### Acceptance Criteria

- All integration tests in `CliSubsystemTests.cs` pass with zero failures.
- The `help` command prints a requested topic from the built-in help cards.
- All subsystem requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures; none of the tests calls `Assert.Skip`.

### Test Scenarios

**CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits**: `Context.Create` is
called with `["--version"]` and `Program.Run` is invoked with the resulting context. The output
must contain the version string and exit code must be zero, confirming the version flag is
parsed and dispatched correctly.
This scenario is tested by `CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits`.

**CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag**:
`Context.Create` is called with `["-v"]` and `Program.Run` is invoked. The short alias `-v`
must behave identically to `--version`, producing the version string with exit code zero.
This scenario is tested by
`CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits**: `Context.Create` is called
with `["--help"]` and `Program.Run` is invoked. The output must contain `"Usage:"` and
`"Options:"`, and the exit code must be zero.
This scenario is tested by `CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag**:
`Context.Create` is called with `["-?"]` and `Program.Run` is invoked. The `-?` alias must
produce the same help output as `--help` with exit code zero.
This scenario is tested by
`CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag`.

**CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag**: `Context.Create`
is called with `["-h"]` and `Program.Run` is invoked. The `-h` alias must produce the same help
output as `--help` with exit code zero.
This scenario is tested by
`CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag`.

**CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits**: `Context.Create` is
called with `["--validate"]` and `Program.Run` is invoked. The output must contain
`"Total Tests:"`, confirming the validation workflow was executed, and exit code must be zero.
This scenario is tested by `CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits`.

**CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput**: `Context.Create` is called with
`["--version", "--silent"]` and `Program.Run` is invoked. No console output must be produced
and exit code must be zero, confirming the silent flag suppresses all output.
This scenario is tested by `CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput`.

**CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile**: `Context.Create` is called
with `["--validate", "--silent", "--results", trxFile]` and `Program.Run` is invoked. A results
file must be created at the specified path and exit code must be zero.
This scenario is tested by `CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile`.

**CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile**: `Context.Create` is called with
`["--version", "--log", logFile]` and `Program.Run` is invoked. A log file must be created and
contain the version output, and exit code must be zero.
This scenario is tested by `CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile`.

**CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero**:
`Program.Main` is invoked with `["--unknown-flag"]`. Exit code must be 1 and stderr must
contain `"--unknown-flag"`, confirming that unrecognized arguments are rejected.
This scenario is tested by
`CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero`.

**CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr**: `context.WriteError` is
called with `"Test error message"` on a default context. The message must appear on stderr and
exit code must be 1, confirming that error output sets the error flag.
This scenario is tested by `CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr`.

**CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile**: `Context.Create` is
called with `["--validate", "--silent", "--result", trxFile]` using the legacy `--result` alias.
A results file must be created and exit code must be zero, confirming the alias is accepted.
This scenario is tested by `CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile`.

**CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth**: A YAML input file is written
to a temporary directory; `Context.Create` is called with `["--input", inputFile, "--section",
"CLI Depth", "--depth", "2", "--silent", "--log", logFile]` and `Program.Run` is invoked. The
log file must contain `"## CLI Depth"`, confirming that `--depth 2` produces a level-two
heading.
This scenario is tested by `CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth`.

**CliSubsystem_ColumnWidthsFlow_ContextAndProgram_WritesProportionalTable**: A table is generated
with `--column-widths 25,75`. `context.ColumnWidths` must be `[25, 75]` and the output file must
contain a separator with 25 and 75 dashes.
This scenario is tested by `CliSubsystem_ColumnWidthsFlow_ContextAndProgram_WritesProportionalTable`.

**CliSubsystem_ColumnWidthsFlow_InvalidValue_ExitsNonZero**: `Program.Main` is invoked with
`--column-widths 0,1`. Exit code must be 1 and stderr must explain the valid format.
This scenario is tested by `CliSubsystem_ColumnWidthsFlow_InvalidValue_ExitsNonZero`.

**CliSubsystem_ConfigFlow_TableJobs_GeneratesEachOutput**: A configuration file with a top-level
`format: table` and two jobs (the second overriding `format: bullets`) reading `../shared` is
run. Both outputs must exist, in a newly created `out` directory, with their own formats.
This scenario is tested by `CliSubsystem_ConfigFlow_TableJobs_GeneratesEachOutput`.

**CliSubsystem_ConfigFlow_CommandLineOverride_AppliesToEveryJob**: A configuration file whose
default and job both set `bullets` is run with `--format table --column-widths 1,3`. Both outputs
must be tables with 25 and 75 dashes, confirming the command line wins for every job.
This scenario is tested by `CliSubsystem_ConfigFlow_CommandLineOverride_AppliesToEveryJob`.

**CliSubsystem_ConfigFlow_InvalidConfig_ExitsNonZero**: `Program.Main` is invoked with a
configuration file containing an unknown key. Exit code must be 1 and stderr must name the file
and the key.
This scenario is tested by `CliSubsystem_ConfigFlow_InvalidConfig_ExitsNonZero`.

**CliSubsystem_ConfigFlow_TablesWithInput_ExitsNonZero**: `Program.Main` is invoked with a
configuration file that defines tables and with `--input`. Exit code must be 1 and stderr must
explain the conflict.
This scenario is tested by `CliSubsystem_ConfigFlow_TablesWithInput_ExitsNonZero`.

**CliSubsystem_RootFlow_CommandLineRoot_ResolvesInputsAndOutput**: `--root` names a directory;
the relative `--input dict/*.yaml` and `--output out/terms.md` must resolve under it.
This scenario is tested by `CliSubsystem_RootFlow_CommandLineRoot_ResolvesInputsAndOutput`.

**CliSubsystem_RootFlow_ConfigRoot_ResolvesTableJobs**: A configuration file two levels below the
directory named by its `root: ../..` key is run; its job paths must resolve against that root.
This scenario is tested by `CliSubsystem_RootFlow_ConfigRoot_ResolvesTableJobs`.

**CliSubsystem_RootFlow_CommandLineRootOverridesConfigRoot_ResolvesTableJobs**: The configuration
`root` names an empty directory and `--root` names the directory with the dictionary; the job must
resolve against `--root`.
This scenario is tested by `CliSubsystem_RootFlow_CommandLineRootOverridesConfigRoot_ResolvesTableJobs`.

**CliSubsystem_RootFlow_MissingRoot_ExitsNonZero**: `Program.Main` is invoked with a `--root`
that does not exist. Exit code must be 1 and stderr must name the directory and the option.
This scenario is tested by `CliSubsystem_RootFlow_MissingRoot_ExitsNonZero`.

**CliSubsystem_RootFlow_NonexistentConfigRoot_FailsJobNotLoad**: A configuration file whose `root` key names a folder
that does not exist is loaded without error, because the key is resolved as text only; the context's root and the
table job's base directory must be that folder, the job must fail when it runs (exit code 1), and nothing may be
created. This scenario is tested by `CliSubsystem_RootFlow_NonexistentConfigRoot_FailsJobNotLoad`.

**CliSubsystem_FileAccessFlow_AllowRoot_ConfinesConfigTableJobs**: Test that --allow-root confines the config-file table
jobs: a table inside the folder is generated and a table writing outside it fails with file-access-denied and a non-zero
exit code. This scenario is tested by `CliSubsystem_FileAccessFlow_AllowRoot_ConfinesConfigTableJobs`.

**CliSubsystem_FileAccessFlow_InvalidOptions_ExitsNonZero**: Test that a mistake in the file-access options (an unknown
mode, `--allow-root` with `any`, and `--accept-reduced-guarantees` without a contained mode) exits non-zero with its
usage error before any job runs. This scenario is tested by `CliSubsystem_FileAccessFlow_InvalidOptions_ExitsNonZero`.

**CliSubsystem_FileAccessFlow_AcceptReducedGuarantees_ReachesScopeOptions**: Test that `--config` with
`--allow-root` and `--accept-reduced-guarantees` sets `AcceptReducedGuarantees` on the context's file-access options,
and that the run over a local folder exits 0, writes the table's output and prints no `Warning:` line, because nothing
ran with reduced guarantees. This scenario is tested by
`CliSubsystem_FileAccessFlow_AcceptReducedGuarantees_ReachesScopeOptions`.

**CliSubsystem_FileAccessFlow_ConfigRootRelocatedCommandLinePaths_AreJudged**: Test that with a configuration file that
has a `root` key and no tables, a relative `--input` and a relative `--output` that the key moves outside the allowed
folder each exit non-zero with file-access-denied and write nothing. This scenario is tested by
`CliSubsystem_FileAccessFlow_ConfigRootRelocatedCommandLinePaths_AreJudged`.

**CliSubsystem_FileAccessFlow_RootFlagOrAbsolutePaths_StayTrustedUnderConfigRoot**: Test that `--root`, and absolute
`--input` and `--output` paths, stay trusted under a configuration `root` key: both runs succeed outside the allowed
folder. This scenario is tested by `CliSubsystem_FileAccessFlow_RootFlagOrAbsolutePaths_StayTrustedUnderConfigRoot`.

**CliSubsystem_RestrictiveModeConfigEnvironment_RefusedAndNothingCreated**: Test that for each restrictive spelling
(`--file-access roots`, `no-symlinks`, `roots,no-symlinks` and `--allow-root .`) a configuration table whose output is
named by a `${VAR}` holding a secret-looking value exits with code 1 and the error
`Error: Config file '{config}': table job 1: key 'output' must not contain environment variable references`, which
names the configuration file, the table job and the key; standard error must contain neither the value nor the name of
the variable, and no file named by the value may be created. This scenario is tested by
`CliSubsystem_RestrictiveModeConfigEnvironment_RefusedAndNothingCreated`.

**CliSubsystem_RestrictiveModeConfigRootEnvironment_RefusedNamingFileAndRoot**: Test that for each restrictive
spelling (`--file-access roots`, `no-symlinks`, `roots,no-symlinks` and `--allow-root .`) a configuration file whose
`root` key is a `${VAR}` holding a secret-looking value exits with code 1 and the error
`Error: Config file '{config}': key 'root' must not contain environment variable references`, which names the
configuration file and the `root` key and no table job; standard error must contain neither the value nor the name of
the variable, and the table's output may not be created. This scenario is tested by
`CliSubsystem_RestrictiveModeConfigRootEnvironment_RefusedNamingFileAndRoot`.

**CliSubsystem_AnyModeConfigEnvironment_ExpandedAsBefore**: Test that with no file-access option and with
`--file-access any` the same kind of reference is expanded and the output is written with exit code 0. This scenario is
tested by `CliSubsystem_AnyModeConfigEnvironment_ExpandedAsBefore`.

**CliSubsystem_RestrictiveModeCommandLineEnvironment_StillExpanded**: Test that under `--file-access roots` a `${VAR}`
reference in each of the command-line `--config`, `--root` and `--output` values (with a relative `--input` resolved
against the expanded root) is still expanded: the run exits with code 0 and no error, the configuration file's
`format: table` applies, and the output file is written as a table in the folder the variable names. This scenario is
tested by `CliSubsystem_RestrictiveModeCommandLineEnvironment_StillExpanded`.

**CliSubsystem_HelpCommand_TopicRequested_PrintsTopic**: `HelpCommand.TryRun` is offered
`["help", "command-line"]` through a help command created with `HelpCommand.Create`. It must
answer with the command-line topic, whose heading is `# Command-line options`, and exit code zero.
This scenario is tested by `CliSubsystem_HelpCommand_TopicRequested_PrintsTopic`.
