### Validation

The `Validation` unit is verified with unit tests in `ValidationTests.cs`. Tests create
`Context` instances in silent mode and invoke `Validation.Run`, asserting on exit codes, log
file content, and results file content.

#### Verification Approach

`Validation` is tested with its real dependencies. No mocking is applied:

- **`Context`** — Created from argument arrays in silent mode to suppress console noise during
  tests. Log files are captured via `TemporaryDirectory` to assert on written content and
  summary lines.
- **`Program`** — Exercised directly by `Validation.Run`, which calls `Program.Run` internally
  for every self-test except `DictionaryMark_ResultsFormats`, which serializes an in-memory sample of results. The
  full tool execution path is exercised, not a stub.
- **`TemporaryDirectory`** — Used by `Validation` itself during the self-tests that write files (the link self-tests
  use FileScope's `ScratchDirectory` instead), and also used by the test infrastructure to hold log and results files
  for assertion.

#### Test Environment

Standard test environment, with the system temporary folder on a local file system: the file-access self-tests use
`--allow-root` there, which the contained modes accept only on a file system known to be local. The link self-test
creates junctions on Windows and symbolic links elsewhere, and the hard-link self-test creates hard links; none of
them needs elevated rights. Tests that write log or results files use `TemporaryDirectory` for automatic cleanup.

#### Acceptance Criteria

- All unit tests in `ValidationTests.cs` pass with zero failures.
- All requirements linked to the `Validation` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures.

#### Test Scenarios

**Validation_Run_NullContext_ThrowsArgumentNullException**: Verifies that calling
`Validation.Run(null!)` throws `ArgumentNullException`, enforcing the precondition that a
valid context must be supplied. This scenario is tested by
`Validation_Run_NullContext_ThrowsArgumentNullException`.

**Validation_Run_WithSilentContext_PrintsSummary**: Verifies that after `Validation.Run`
completes, the log file reports `Total Tests: 18`, `Passed: 18` and `Failed: 0` as numbers, and that the
total equals the passed count plus the failed count. This scenario is tested by
`Validation_Run_WithSilentContext_PrintsSummary`.

**Validation_Run_WithSilentContext_ExitCodeIsZero**: Verifies that `Validation.Run` completes
with exit code 0 when all self-tests pass, confirming no spurious error conditions are
introduced. This scenario is tested by `Validation_Run_WithSilentContext_ExitCodeIsZero`.

**Validation_Run_WithSilentContext_VersionDisplayTestPasses**: Verifies that the version-display
self-test passes by checking that the log file contains
"DictionaryMark_VersionDisplay - Passed". This scenario is tested by
`Validation_Run_WithSilentContext_VersionDisplayTestPasses`.

**Validation_Run_WithSilentContext_HelpDisplayTestPasses**: Verifies that the help-display
self-test passes by checking that the log file contains "DictionaryMark_HelpDisplay - Passed".
This scenario is tested by `Validation_Run_WithSilentContext_HelpDisplayTestPasses`.

**Validation_Run_WithSilentContext_BulletGenerationTestPasses**: Verifies that the bullet
generation self-test passes by checking that the log file contains
"DictionaryMark_BulletGeneration - Passed". This scenario is tested by
`Validation_Run_WithSilentContext_BulletGenerationTestPasses`.

**Validation_Run_WithSilentContext_TableGenerationTestPasses**: Verifies that the table
generation self-test passes by checking that the log file contains
"DictionaryMark_TableGeneration - Passed". This scenario is tested by
`Validation_Run_WithSilentContext_TableGenerationTestPasses`.

**Validation_Run_WithSilentContext_CustomHeadersTestPasses**: Verifies that the custom-headers
self-test passes by checking that the log file contains
"DictionaryMark_CustomHeaders - Passed". This scenario is tested by
`Validation_Run_WithSilentContext_CustomHeadersTestPasses`.

**Validation_Run_WithSilentContext_ConflictDetectionTestPasses**: Verifies that the conflict
detection self-test passes by checking that the log file contains
"DictionaryMark_ConflictDetection - Passed". This scenario is tested by
`Validation_Run_WithSilentContext_ConflictDetectionTestPasses`.

**Validation_Run_WithTrxResultsFile_WritesTrxFile**: Verifies that when `--results` points to a `.trx` file,
`Validation.Run` creates a file that parses as XML, whose root element is `TestRun` and which holds eighteen
`UnitTestResult` elements, one per self-test. This scenario is tested by
`Validation_Run_WithTrxResultsFile_WritesTrxFile`.

**Validation_Run_WithXmlResultsFile_WritesXmlFile**: Verifies that when `--results` points to a `.xml` file,
`Validation.Run` creates a file that parses as XML, whose root element is `testsuites` and which holds eighteen
`testcase` elements, one per self-test. This scenario is tested by `Validation_Run_WithXmlResultsFile_WritesXmlFile`.

**Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile**: Verifies that when `--results`
points to a file with an unsupported extension (e.g. `.json`), no results file is created, exit
code becomes 1, and the log contains "Unsupported results file format". This scenario is tested
by `Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile`.

**Validation_Run_WithSilentContext_HiddenEntryTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_HiddenEntry` as passed, confirming that an entry with `visible: false` is omitted from the generated
Markdown while a visible entry is written. This scenario is tested by
`Validation_Run_WithSilentContext_HiddenEntryTestPasses`.

**Validation_Run_WithSilentContext_DeprecatedTableTestPasses**: Verifies the deprecated-table
self-test passes (log contains "DictionaryMark_DeprecatedTable - Passed"). This scenario is tested
by `Validation_Run_WithSilentContext_DeprecatedTableTestPasses`.

**Validation_Run_WithSilentContext_ColumnWidthsTestPasses**: Runs `Validation.Run` and verifies the log
reports `DictionaryMark_ColumnWidths` as passed, confirming proportional column widths work in the
deployment environment. This scenario is tested by
`Validation_Run_WithSilentContext_ColumnWidthsTestPasses`.

**Validation_Run_WithSilentContext_ConfigTablesTestPasses**: Runs `Validation.Run` and verifies the log
reports `DictionaryMark_ConfigTables` as passed, confirming configuration table jobs with
config-relative `..` paths and output directory creation work in the deployment environment. This
scenario is tested by `Validation_Run_WithSilentContext_ConfigTablesTestPasses`.

**Validation_Run_WithSilentContext_FileAccessRootsTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_FileAccessRoots` as passed, confirming that with `--allow-root` a table writing inside the allowed
folder is generated while a table writing outside it is denied with `file-access-denied`, writes nothing and makes the
run exit with code 1. This scenario is tested by `Validation_Run_WithSilentContext_FileAccessRootsTestPasses`.

**Validation_Run_WithSilentContext_FileAccessGlobTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_FileAccessGlob` as passed, confirming that a contained glob selects exactly the files its wildcards
match, ignoring letter case and in ordinal order, and that a pattern with no match, an invalid `**` and a pattern
outside the allowed folder fail their tables. This scenario is tested by
`Validation_Run_WithSilentContext_FileAccessGlobTestPasses`.

**Validation_Run_WithSilentContext_FileAccessRefusalsTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_FileAccessRefusals` as passed, confirming that an input outside the allowed folder is denied, a folder
is not a regular file, a missing file is not found and a network pattern is refused, while a table inside the folder is
generated. This scenario is tested by `Validation_Run_WithSilentContext_FileAccessRefusalsTestPasses`.

**Validation_Run_WithSilentContext_FileAccessLinksTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_FileAccessLinks` as passed, confirming that folder links are followed inside the allowed folder (also
by a `**` walk, where a link loop yields the file once), denied when they leave it, denied in the no-symlinks mode and
followed in the default mode. This scenario is tested by `Validation_Run_WithSilentContext_FileAccessLinksTestPasses`.

**Validation_Run_WithSilentContext_FileAccessHardLinksTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_FileAccessHardLinks` as passed, confirming that the roots mode denies a hard-linked input, the default
mode reads it, and a hard link at the output is replaced without changing the other name. This scenario is tested by
`Validation_Run_WithSilentContext_FileAccessHardLinksTestPasses`.

**Validation_Run_WithSilentContext_AtomicOutputTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_AtomicOutput` as passed, confirming that a contained output is written into missing folders, replaced
on a second run, and leaves no temporary file. This scenario is tested by
`Validation_Run_WithSilentContext_AtomicOutputTestPasses`.

**Validation_Run_WithSilentContext_YamlParsingTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_YamlParsing` as passed, confirming that dictionary entries are written in document order from block and
flow mappings and sequences, plain numbers and booleans and a quoted `'null'` keep their text, a comment-only file
holds no entries, `~`, an empty value and malformed YAML fail their tables, and a repeated configuration key is
refused. This scenario is tested by `Validation_Run_WithSilentContext_YamlParsingTestPasses`.

**Validation_Run_WithSilentContext_ResultsFormatsTestPasses**: Runs `Validation.Run` and verifies the log reports
`DictionaryMark_ResultsFormats` as passed, confirming that the TRX and JUnit serializations of one passed and one
failed result hold the names, outcomes and order of the results, the message of the failure and the suite counts. This
scenario is tested by `Validation_Run_WithSilentContext_ResultsFormatsTestPasses`.

**Validation_Run_InformationTable_AllRowsHaveSameWidth**: Verifies that the header, separator, and
all five rows of the system information table have the same width and the same column break.
This scenario is tested by `Validation_Run_InformationTable_AllRowsHaveSameWidth`.

**Validation_Run_WithResultsFileInMissingFolder_WritesFile**: Verifies that a `--results` path below
a folder that does not exist creates the folder, writes the TRX file, and leaves the exit code at 0.
This scenario is tested by `Validation_Run_WithResultsFileInMissingFolder_WritesFile`.

**Validation_Run_WithResultsFolderBlockedByFile_ReportsError**: Verifies that a `--results` path
whose parent is an existing file is reported as `Error: Failed to write results file:` with exit
code 1. This scenario is tested by `Validation_Run_WithResultsFolderBlockedByFile_ReportsError`.
