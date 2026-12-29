### DictionaryGenerator

#### Verification Approach

`DictionaryGenerator` is a `static` class that orchestrates the full dictionary pipeline by coordinating
`GlobMatcher`, `YamlDictionaryLoader`, `ConflictDetector`, and `MarkdownFormatter`. Its unit tests live in the Core test
project (`test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/DictionaryGeneratorTests.cs`) and call
`DictionaryGenerator.Generate` directly with jobs built by `TableJob.Create` or `TableJob.FromConfigFile` (documented
dependencies) and a `FileAccessOptions` value, then inspect the returned `GenerationResult`, the `JobResult` passed to
the job callback, and the files written. They write temporary YAML files to disk using `TemporaryDirectory`. All
collaborating units (`GlobMatcher`, `PathResolver`, `YamlDictionaryLoader`, `ConflictDetector`, `MarkdownFormatter`
and the Files subsystem) run with their real implementations against real files; no mocking or stubbing is used.

#### Test Environment

Tests write temporary YAML files using `TemporaryDirectory` for automatic cleanup after each test. The test class is
marked `[Collection("Sequential")]` so that its temporary folders and file-access checks do not interleave with other
tests. No other environment setup is required beyond the standard test runner.

#### Acceptance Criteria

- All unit tests in `DictionaryGeneratorTests.cs` of the Core test project pass with zero failures.
- Every `DictionaryMarkCore-DictionaryGenerator-*` requirement has at least one passing test scenario.
- No tests are skipped or marked as expected failures, except the scenarios on input files that differ only in letter
  case (see *Input files that differ only in letter case* below), which skip themselves, with a reason, on a file
  system that cannot present them.

#### Test Scenarios

**DictionaryGenerator_Generate_NoJobs_ReportsError**: Verifies that generating an empty job list fails the run with
`No input files found matching the specified patterns.` and no job results. This scenario is tested by
`DictionaryGenerator_Generate_NoJobs_ReportsError`.

**DictionaryGenerator_Generate_JudgedJobsWithoutConfigPath_ThrowsArgumentException**: Verifies that configuration-file
table jobs, which have judged paths, are rejected with an `ArgumentException` naming `configFilePath` when no
configuration file path is given, and that no output is written. This scenario is tested by
`DictionaryGenerator_Generate_JudgedJobsWithoutConfigPath_ThrowsArgumentException`.

**DictionaryGenerator_Generate_NoOutputFile_ReturnsMarkdownOfMatchedFiles**: Verifies that a job without an output file
loads both files its glob matches and returns their entries as Markdown without writing any file. This scenario is
tested by `DictionaryGenerator_Generate_NoOutputFile_ReturnsMarkdownOfMatchedFiles`.

**DictionaryGenerator_Generate_RelativePaths_ResolvedAgainstBaseAndFolderCreated**: Verifies that a relative input and
a relative output in a missing folder resolve against the job's base directory, that the folder is created and the
file written, and that the written Markdown is also returned. This scenario is tested by
`DictionaryGenerator_Generate_RelativePaths_ResolvedAgainstBaseAndFolderCreated`.

**DictionaryGenerator_Generate_ConflictingInputs_ReportsErrorWithoutMarkdown**: Verifies that two inputs defining `API`
differently fail the job with an error naming `'API'` and no Markdown. This scenario is tested by
`DictionaryGenerator_Generate_ConflictingInputs_ReportsErrorWithoutMarkdown`.

**DictionaryGenerator_Generate_OneMissingPattern_ReportsErrorNamingPattern**: Verifies that a glob matching no file
fails the job, naming the pattern, even though the other input exists. This scenario is tested by
`DictionaryGenerator_Generate_OneMissingPattern_ReportsErrorNamingPattern`.

**DictionaryGenerator_Generate_HiddenEntry_OmittedFromMarkdown**: Verifies that an entry with `visible: false` is
omitted from the Markdown while the visible entry appears. This scenario is tested by
`DictionaryGenerator_Generate_HiddenEntry_OmittedFromMarkdown`.

**DictionaryGenerator_Generate_DeprecatedKind_ReturnsDeprecatedTable**: Verifies that a deprecated table job returns a
deprecated-terms table with the default `Not used` and `Use instead` headers and the entry. This scenario is tested by
`DictionaryGenerator_Generate_DeprecatedKind_ReturnsDeprecatedTable`.

**DictionaryGenerator_Generate_ColumnWidths_AppliedToMarkdown**: Verifies that a table job with column widths `25,75`
returns a separator row of 25 and 75 dashes. This scenario is tested by
`DictionaryGenerator_Generate_ColumnWidths_AppliedToMarkdown`.

**DictionaryGenerator_Generate_MultipleJobs_EachFromOwnInputs**: Verifies that two jobs whose inputs define `API`
differently both succeed, each writing its own definition, because conflicts are detected within each job only. This
scenario is tested by `DictionaryGenerator_Generate_MultipleJobs_EachFromOwnInputs`.

**DictionaryGenerator_Generate_OneJobFails_OtherJobsRunAndResultsReported**: Verifies that when the first of two
configuration-file jobs matches no file, the second still runs and writes its output; that the first job's error is
`table job 1 ('a.md'): Input pattern 'none*.yaml' matched no files.` (labeled, without an `Error:` prefix); that the
run reports `1 of 2 table jobs failed.`; and that the callback received every job result in job order, equal to the
returned results. This scenario is tested by `DictionaryGenerator_Generate_OneJobFails_OtherJobsRunAndResultsReported`.

**DictionaryGenerator_Generate_MixedJobKinds_SummaryCountsOnlyTableJobs**: Verifies that when two configuration-file
jobs (the first matching no file) run in one list with a command-line job that also fails, the run reports
`1 of 2 table jobs failed.`, counting only the configuration-file jobs in both the failed count and the total. This
scenario is tested by `DictionaryGenerator_Generate_MixedJobKinds_SummaryCountsOnlyTableJobs`.

**DictionaryGenerator_Generate_ConfigInputOutsideRoots_DeniedNamingWrittenPath**: Verifies that, with the configuration
folder as the only allowed root, a configuration-file input `../shared/terms.yaml` fails its job with
`file-access-denied`, naming the path as written, adding the file-access hint, naming no part of the temporary folder,
and writing nothing. This scenario is tested by
`DictionaryGenerator_Generate_ConfigInputOutsideRoots_DeniedNamingWrittenPath`.

**DictionaryGenerator_Generate_ConfigOutputOutsideRoots_DeniedBeforeFolderCreated**: Verifies that a configuration-file
output `../out/table.md` outside the only allowed root fails its job with `file-access-denied` before the `out` folder
is created. This scenario is tested by
`DictionaryGenerator_Generate_ConfigOutputOutsideRoots_DeniedBeforeFolderCreated`.

**DictionaryGenerator_Generate_ConfigNetworkPattern_RefusedBeforeListing**: Verifies that a configuration-file pattern
`//dictionarymark-test.invalid/share/*.yaml` is refused by the network-path rule (not reported as matching no files),
so the share is never listed, while the other job succeeds. This scenario is tested by
`DictionaryGenerator_Generate_ConfigNetworkPattern_RefusedBeforeListing`.

**DictionaryGenerator_Generate_ConfigRootRelocatedInputOutsideRoots_Denied**: Verifies that a relative command-line
input whose base directory is the configuration `root` key, outside the only allowed root, is denied with
`file-access-denied` without its content being read, while the same job with a trusted base directory is read and
generated. This scenario is tested by `DictionaryGenerator_Generate_ConfigRootRelocatedInputOutsideRoots_Denied`.

**Structured problems**: Each failure of a job or of the run is a `GenerationProblem` whose message is the error string,
so the strings are checked through the problems.
`DictionaryGenerator_Generate_InvalidDeprecatedEntryAndRepeatedTerm_ReportsTermOfProblem` checks that a deprecated entry
without `use` and a repeated approved term give an `invalid-content` problem with the term, and
`DictionaryGenerator_Generate_InvalidEntry_ReportsInvalidContentProblem` that a root that is not a mapping gives none.
Every code of `GenerationProblemCodes` has a scenario that causes the failure it names and asserts the code, the
severity, the files and, where it applies, the position: `no-input-files` by
`DictionaryGenerator_Generate_NoJobs_ReportsNoInputFilesProblem`; `input-not-found` by
`DictionaryGenerator_Generate_MissingInput_ReportsInputNotFoundProblem` (a literal file, naming its full path, and a
glob without a match, naming no file) and
`DictionaryGenerator_Generate_ConfigLiteralMissing_ReportsInputNotFoundNamingWrittenPath` (a judged file, named as
written and never by its full path); `invalid-input-pattern` by
`DictionaryGenerator_Generate_UndefinedVariableInInput_ReportsInvalidInputPatternProblem` and
`DictionaryGenerator_Generate_ConfigNetworkPattern_ReportsInvalidInputPatternProblem`; `file-access-denied` by
`DictionaryGenerator_Generate_ConfigInputOutsideRoots_ReportsFileAccessDeniedProblem` and
`DictionaryGenerator_Generate_ConfigOutputOutsideRoots_ReportsFileAccessDeniedProblem`; `read-failed` by
`DictionaryGenerator_Generate_ConfigInputIsDirectory_ReportsReadFailedProblem`; `invalid-yaml` by
`DictionaryGenerator_Generate_MalformedYaml_ReportsInvalidYamlProblemWithLocation` (file, line 2, column 4);
`invalid-content` by `DictionaryGenerator_Generate_InvalidEntry_ReportsInvalidContentProblem`; `conflict` by
`DictionaryGenerator_Generate_ConflictingInputs_ReportsConflictProblemListingBothFiles` (the term, both files with full
paths for a command-line job, and as written for a configuration-table job); `invalid-output-path` by
`DictionaryGenerator_Generate_UndefinedVariableInOutput_ReportsInvalidOutputPathProblem`; `write-failed` by
`DictionaryGenerator_Generate_OutputParentIsFile_ReportsWriteFailedProblem`; `table-jobs-failed` by
`DictionaryGenerator_Generate_TableJobFails_ReportsTableJobsFailedProblemOfTheRun`, which also checks that the run holds
only the summary and that the strings of the job and of the run are derived from the problems; and `duplicate-input` by
`DictionaryGenerator_Generate_SpellingsOfOneInput_CaseInsensitiveFileSystem_ReadsOnceAndWarns`.

**Input files that differ only in letter case**: Where the file system keeps letter case,
`DictionaryGenerator_Generate_CaseDistinctInputs_CaseSensitiveFileSystem_ReadsBothFiles` runs a glob over `Terms.yaml`
and `terms.yaml` and expects the terms of both in the Markdown, and
`DictionaryGenerator_Generate_CaseDistinctInputsConflict_CaseSensitiveFileSystem_NamesBothFiles` gives the files one
term with two definitions and expects a conflict that lists both, naming each by its own text for a command-line job and
for a configuration-table job. Where the file system ignores letter case,
`DictionaryGenerator_Generate_SpellingsOfOneInput_CaseInsensitiveFileSystem_ReadsOnceAndWarns` names one file by two
spellings and expects one entry, a successful job, and a `duplicate-input` warning that is not in `Errors`, and
`DictionaryGenerator_Generate_SpellingsOfOneInputThenFailingPattern_CaseInsensitiveFileSystem_KeepsWarning` names one
file by two spellings followed by a pattern that fails (a missing file, a glob without a match, an undefined variable),
for a command-line job and a configuration-table job, and expects the warning before the error in `Problems` and only
the error in `Errors`; a command-line job whose pattern names an undefined variable fails while the patterns are
classified, before any file is resolved, so it has found no merge and reports the error alone. Each of
these tests decides whether it applies from the file system under its temporary folder (a probe file looked up in
another letter case), not from the operating system, and skips itself with a reason where it does not: the first two run
on the Linux job of CI, the others on the Windows and macOS jobs, and requirement source filters (`ubuntu@`, `windows@`,
`macos@`) name the platform whose result is the evidence.

The tool's own `DictionaryGeneratorTests.cs`, which run the generator through `Context` and `Program.Generate` with
many further file-access scenarios, remain in the tool test project as evidence that the tool prints these results
unchanged, and that it writes a warning to standard error without changing the exit code.
