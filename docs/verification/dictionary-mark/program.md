## Program

### Verification Approach

`Program` is verified through unit tests in `ProgramTests.cs`. Because `Program` directly
instantiates `Context` from real argument arrays and calls `Validation.Run` when the validate
flag is set, no mocking is required. Tests pass controlled argument arrays and assert on
captured standard output content and exit codes. The real collaborators (`Context`,
`Validation`, and the DictionaryMarkCore library's `DictionaryGenerator`) execute their full logic, which is
appropriate for this orchestration unit whose responsibility is dispatching to those collaborators based on the parsed
flags and reporting the `GenerationResult` the library returns: the Markdown of each job without an output file on
standard output, each error line on standard error in job order followed by the run-level errors, and a non-zero exit
code when the run failed.

### Test Environment

No setup is needed beyond the standard test runner. Tests that write temporary YAML input or configuration files
use `TemporaryDirectory` for automatic cleanup; `Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne` also
writes the file that blocks the log folder inside a `TemporaryDirectory`. Tests that capture standard output or
standard error restore the original streams in a `finally` block.

### Acceptance Criteria

- All unit tests in `ProgramTests.cs` pass with zero failures.
- The `help` command is answered before the options are parsed, and the usage text ends with a
  pointer to it.
- All unit requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures; none of the tests calls `Assert.Skip`.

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

**Program_Run_NoArguments_DisplaysUsageHint**: `Program.Run` is called with a context created from an empty argument
array. Standard output must contain the banner (`DictionaryMark version` and the copyright notice) and both lines of
the usage hint, `No input files specified. Use --input (-i) to specify input YAML files.` and
`Run with --help for usage information.`, and the exit code must be zero, confirming that the default path without
inputs prints the banner and the usage hint and does not count the hint as an error.
This scenario is tested by `Program_Run_NoArguments_DisplaysUsageHint`.

**Program_Run_WithInputPatterns_InvokesDictionaryGeneration**: `Program.Run` is called with a
context created from `["--input", tmpFile]` where `tmpFile` is a temporary YAML file containing
a dictionary entry. Standard output must contain the entry term and exit code must be zero,
confirming the input flag dispatches to the library's `DictionaryGenerator.Generate` and that the returned Markdown
is written to standard output.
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

**Program_Run_SuccessfulJobWithoutOutput_MarkdownWritten**: `Program.Run` is called with a context created from
`["--input", input]` without `--output`. The Markdown bullet `- **API**: Application Programming Interface` must be
written to standard output after the banner, standard error must be empty, and the exit code must be zero,
confirming that a successful job without an output file is reported by writing its Markdown.
This scenario is tested by `Program_Run_SuccessfulJobWithoutOutput_MarkdownWritten`.

**Program_Run_MultipleTableJobs_ReportsErrorsInJobOrderThenRunErrors**: `Program.Run` is called with a context
created from a configuration file with three table jobs, where jobs 1 and 3 name inputs that do not exist. Standard
error must contain `Error: table job 1 ('a.md'): Input file 'first.yaml' was not found.`, then
`Error: table job 3 ('c.md'): Input file 'third.yaml' was not found.`, then the run-level summary
`Error: 2 of 3 table jobs failed.`, in that order, and nothing about job 2; job 2's output file must be written, no
Markdown may reach standard output, and the exit code must be 1. This confirms that the errors are reported in job
order, followed by the run-level errors, and that a failed job does not stop the others.
This scenario is tested by `Program_Run_MultipleTableJobs_ReportsErrorsInJobOrderThenRunErrors`.

**Program_Run_ActionFlagWithInputs_SkipsGeneration**: `Program.Run` is called with a context created from an action
flag together with a valid `--input` and an `--output` file, once for each of `--version`, `--help` and `--validate`.
The action's own output must appear (the version string, `Usage:`, or `Total Tests:`), the output file must not be
written, no Markdown bullet may be printed, and the exit code must be zero. This confirms that an action flag takes
precedence over generation.
This scenario is tested by `Program_Run_ActionFlagWithInputs_SkipsGeneration`.

**Program_Main_InvalidDictionaryInput_ReportsErrorOnStderrAndExitsOne**: `Program.Main` is invoked with
`["--input", input]`, where the input is malformed YAML. The exit code must be 1; standard error must start with
`Error: `, name the input file, and contain no `Unexpected error`; and standard output must contain no Markdown. This
confirms end to end that an invalid dictionary file is reported through `ReportGeneration` as an expected failure.
This scenario is tested by `Program_Main_InvalidDictionaryInput_ReportsErrorOnStderrAndExitsOne`.

The help scenario `Program_Run_WithHelpFlag_DisplaysUsageInformation` also asserts that the usage
text lists `--config FILE`, `--column-widths LIST`, `--root DIR`, `--file-access MODE` (with all
four modes, including `roots,no-symlinks`), `--allow-root DIR` and `--accept-reduced-guarantees`.

**Program_ReducedGuaranteesWarning_NamesTheJobAndTheOption**: `ReducedGuaranteesWarning` is called with the label
`table job 1 ('out.md')` and with no label. The labeled warning must equal the full documented text, starting
`Warning: table job 1 ('out.md'): file access ran with reduced guarantees (--accept-reduced-guarantees): `, and the
unlabeled one must start `Warning: file access ran with reduced guarantees (--accept-reduced-guarantees): `. This
scenario is tested by `Program_ReducedGuaranteesWarning_NamesTheJobAndTheOption`.

**Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName**: `Program.Main` is invoked with
`["--invalid-argument"]`. Exit code must be 1 and standard error must be exactly
`Error: Unsupported argument '--invalid-argument'`, with no `(Parameter 'args')` suffix.
This scenario is tested by `Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName`.

**Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne**: `Program.Main` is invoked with a
`--log` path whose parent is an existing file, so the log folder cannot be created. Exit code must
be 1 and standard error must be a single `Error: Failed to open log file` line, not a crash.
This scenario is tested by `Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne`.

**Program_IsExpectedError_ExpectedFailure_ReturnsTrue**: `Program.IsExpectedError` is called with
one exception of every expected kind (argument, operation, I/O and its subclasses, access, format, and
invalid data). Each must be classed as expected. No YAML parser exception reaches the tool: the library wraps or
reports every YAML problem, so none is listed. Only the
classification is verified here; the report and exit code are verified end to end by the
`Program_Main_*` scenarios.
This scenario is tested by `Program_IsExpectedError_ExpectedFailure_ReturnsTrue`.

**Program_IsExpectedError_UnexpectedFailure_ReturnsFalse**: `Program.IsExpectedError` is called with
a `NullReferenceException`. It must not be classed as expected, so a defect stays on the
unexpected-error path.
This scenario is tested by `Program_IsExpectedError_UnexpectedFailure_ReturnsFalse`.
