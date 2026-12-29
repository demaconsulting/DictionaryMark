## Program

### Verification Approach

`Program` is verified through unit tests in `ProgramTests.cs`. Because `Program` directly
instantiates `Context` from real argument arrays and calls `Validation.Run` when the validate
flag is set, no mocking is required. Tests pass controlled argument arrays and assert on
captured standard output content and exit codes. The real collaborators (`Context`,
`Validation`, `DictionaryGenerator`) execute their full logic, which is appropriate for this
orchestration unit whose sole responsibility is dispatching to those collaborators based on
the parsed flags.

### Test Environment

N/A - standard test environment. Tests that write temporary YAML input files use
`TemporaryDirectory` for automatic cleanup.

### Acceptance Criteria

- All unit tests in `ProgramTests.cs` pass with zero failures.
- The `help` command is answered before the options are parsed, and the usage text ends with a
  pointer to it.
- All unit requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures.

### Test Scenarios

**Program_Run_WithVersionFlag_DisplaysVersionOnly**: `Program.Run` is called with a context
created from `["--version"]`. Standard output must contain the version string; the word
`"Copyright"` must not appear; exit code must be zero. This confirms that the version flag
short-circuits the banner and dispatches to version-only output.
This scenario is tested by `Program_Run_WithVersionFlag_DisplaysVersionOnly`.

**Program_Run_WithHelpFlag_DisplaysUsageInformation**: `Program.Run` is called with a context
created from `["--help"]`. Standard output must contain `"Usage:"`, `"Options:"`,
`"--version"`, `"--help"`, and the usage line `dictionarymark help [topic]`, and must end with
the footer that points to the help command; exit code must be zero. This confirms the help flag
dispatches to full usage output.
This scenario is tested by `Program_Run_WithHelpFlag_DisplaysUsageInformation`.

**Program_Run_WithHelpFlag_FitsEightyColumns**: `Program.Run` is called with a context created
from `["--help"]`. Every line of standard output, the banner included, must be 80 columns or
less. This confirms that the usage text reads well in an 80-column terminal.
This scenario is tested by `Program_Run_WithHelpFlag_FitsEightyColumns`.

**Program_Main_WithHelpVerb_PrintsHelpIndex**: `Program.Main` is invoked with `["help"]`. Exit
code must be zero, standard output must contain the topic header and the first help topic in the topic list, and the
banner (`"Copyright"`) must not appear. This confirms that the help command is answered before
the options are parsed.
This scenario is tested by `Program_Main_WithHelpVerb_PrintsHelpIndex`.

**Program_Run_WithValidateFlag_RunsValidation**: `Program.Run` is called with a context created
from `["--validate"]`. Standard output must contain `"Total Tests:"` and exit code must be zero,
confirming the validate flag dispatches to `Validation.Run`.
This scenario is tested by `Program_Run_WithValidateFlag_RunsValidation`.

**Program_Run_NoArguments_DisplaysDefaultBehavior**: `Program.Run` is called with a context
created from an empty argument array. Standard output must contain the tool name and copyright
notice and exit code must be zero, confirming the default path prints the banner and usage hint.
This scenario is tested by `Program_Run_NoArguments_DisplaysDefaultBehavior`.

**Program_Run_WithInputPatterns_InvokesDictionaryGeneration**: `Program.Run` is called with a
context created from `["--input", tmpFile]` where `tmpFile` is a temporary YAML file containing
a dictionary entry. Standard output must contain the entry term and exit code must be zero,
confirming the input flag dispatches to `DictionaryGenerator.Generate`.
This scenario is tested by `Program_Run_WithInputPatterns_InvokesDictionaryGeneration`.

**Program_Version_Read_ReturnsNonEmptyString**: The `Program.Version` static property is read.
The returned string must be non-null and non-empty, confirming the assembly version is resolved
from assembly attributes at runtime.
This scenario is tested by `Program_Version_Read_ReturnsNonEmptyString`.

**Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode**: `Program.Main` is invoked with
`["--invalid-argument"]`. Exit code must be 1, confirming that `ArgumentException` from
`Context.Create` is caught and mapped to a non-zero exit code.
This scenario is tested by `Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode`.

**Program_Run_WithShortVersionFlag_DisplaysVersion**: `Program.Run` is called with a context
created from `["-v"]`. Standard output must contain the version string and exit code must be
zero, confirming the short `-v` alias for `--version` is accepted.
This scenario is tested by `Program_Run_WithShortVersionFlag_DisplaysVersion`.

**Program_Run_WithShortHelpFlag_DisplaysUsage**: `Program.Run` is called with a context
created from `["-h"]`. Standard output must contain `"Usage:"` and `"Options:"` and exit code
must be zero, confirming the short `-h` alias for `--help` is accepted.
This scenario is tested by `Program_Run_WithShortHelpFlag_DisplaysUsage`.

**Program_Run_WithQuestionMarkFlag_DisplaysUsage**: `Program.Run` is called with a context
created from `["-?"]`. Standard output must contain `"Usage:"` and `"Options:"` and exit code
must be zero, confirming the `-?` alias for `--help` is accepted.
This scenario is tested by `Program_Run_WithQuestionMarkFlag_DisplaysUsage`.

**Program_Run_WithConfigTables_InvokesDictionaryGeneration**: `Program.Run` is called with a context
created from `["--silent", "--config", config]`, where the configuration file defines one table job.
The job's output file must be written and the exit code must be zero, confirming that configuration
table jobs dispatch to dictionary generation.
This scenario is tested by `Program_Run_WithConfigTables_InvokesDictionaryGeneration`.

The help scenario `Program_Run_WithHelpFlag_DisplaysUsageInformation` also asserts that the usage
text lists `--config FILE`, `--column-widths LIST`, `--root DIR`, `--file-access MODE` (with all
four modes, including `roots,no-symlinks`) and `--allow-root DIR`.

**Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName**: `Program.Main` is invoked with
`["--invalid-argument"]`. Exit code must be 1 and standard error must be exactly
`Error: Unsupported argument '--invalid-argument'`, with no `(Parameter 'args')` suffix.
This scenario is tested by `Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName`.

**Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne**: `Program.Main` is invoked with a
`--log` path whose parent is an existing file, so the log folder cannot be created. Exit code must
be 1 and standard error must be a single `Error: Failed to open log file` line, not a crash.
This scenario is tested by `Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne`.

**Program_IsExpectedError_ExpectedFailure_ReturnsTrue**: `Program.IsExpectedError` is called with
one exception of every expected kind (argument, operation, I/O and its subclasses, access, format,
invalid data, and SharpYaml's `YamlException`). Each must be classed as expected. Only the
classification is verified here; the report and exit code are verified end to end by the
`Program_Main_*` scenarios.
This scenario is tested by `Program_IsExpectedError_ExpectedFailure_ReturnsTrue`.

**Program_IsExpectedError_UnexpectedFailure_ReturnsFalse**: `Program.IsExpectedError` is called with
a `NullReferenceException`. It must not be classed as expected, so a defect stays on the
unexpected-error path.
This scenario is tested by `Program_IsExpectedError_UnexpectedFailure_ReturnsFalse`.

**Generation warnings and case-distinct inputs**: `Program.Generate` writes each problem of a job and of the run in the
order the generator found it, an error as `Error: {message}` and a warning as `Warning: {message}` on standard error,
and a warning leaves the exit code at 0. It is verified through the tool's `DictionaryGeneratorTests.cs`, which run it
through `Context`: `DictionaryGenerator_Generate_SpellingsOfOneInput_CaseInsensitiveFileSystem_WarnsAndExitsZero` names
one file by two spellings on a file system that ignores letter case and expects one entry, exactly one `Warning:` line,
and exit code 0 (it skips itself, with a reason, where the file system keeps letter case; it runs on Windows and macOS);
`DictionaryGenerator_Generate_CaseDistinctInputsOnCommandLine_CaseSensitiveFileSystem_ListsBothFilesAndNamesConflict`
runs a glob over `Terms.yaml` and `terms.yaml` and expects both terms, and then a conflict naming both files with exit
code 1 (it skips itself, with a reason, where the file system ignores letter case; it runs on Linux).
