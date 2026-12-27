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
- No tests are skipped or marked as expected failures.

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

The tool's own `DictionaryGeneratorTests.cs`, which run the generator through `Context` and `Program.Generate` with
many further file-access scenarios, remain in the tool test project as evidence that the tool prints these results
unchanged.
