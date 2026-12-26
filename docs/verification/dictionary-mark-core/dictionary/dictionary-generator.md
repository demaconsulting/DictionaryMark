### DictionaryGenerator

#### Verification Approach

`DictionaryGenerator` is a `static` class that runs table jobs by coordinating `JobFileAccess` (which resolves, reads
and writes the files of a job through FileScope scopes), `YamlDictionaryLoader`, `ConflictDetector` and
`MarkdownFormatter`, and returns the outcome as
a `GenerationResult` of `JobResult` values with `GenerationError` entries (`GenerationErrorKind`, message and job
label). The unit tests in `DictionaryGeneratorTests.cs` drive it through the library's own job types and observe the
returned result, the files written, and the error text of `GenerationError.ToString()`:

- **Trusted jobs** are built with `TableJob.ForInputs` (no index, so no path is judged), with absolute inputs or
  inputs relative to the current directory.
- **Configuration-table jobs** are built by loading a real configuration file with `ConfigFile.Load` (environment
  references allowed only in the follow mode) and calling `TableJob.FromConfigFile`; every path of such a job is
  judged by the scope options.
- **Relocated jobs** are built with `TableJob.Create` on the configuration file's `root` key (no index, base marked as
  the configuration root), so their relative paths are judged and their absolute paths stay trusted; a variant
  builds the job on a caller-chosen trusted folder instead of the `root` key.

A test helper renders a result the way a command-line front end shows it - the Markdown of each successful job
without an output file, every error line in job order followed by the run-level errors - and treats a result whose
`Succeeded` is false as a failed run; the asserted error texts are those of `GenerationError.ToString()`. All
collaborating units and FileScope run with their real implementations against real files; no mocking or stubbing is
used. The internal `Redact(text, shown, comparison)` overload is called directly by one scenario, so that the
case-sensitive redaction rule is proven on every host.

#### Test Environment

Tests write temporary YAML and configuration files using `TestDirectory` for automatic cleanup after each test.
Scope options are built with the test helper `TestScopes` (`Any`, `Within(roots)` and `Block(roots)`). Scenarios
that need a directory link create one with the test support (a junction on Windows) and skip with the reason where
the host cannot create one. Scenarios for Windows-only behavior skip with `Assert.Skip` on other systems (listed under
*Acceptance Criteria*). The case-distinct scenario writes two files whose names differ only in
letter case with `TestDirectory.WriteCaseDistinctFilesOrSkip`. The test class is
marked `[Collection("Sequential")]` because some scenarios set environment variables or use the current directory.

#### Acceptance Criteria

- All unit tests in `DictionaryGeneratorTests.cs` pass with zero failures.
- All requirements linked to the `DictionaryGenerator` unit have at least one passing test scenario.
- No test is marked as an expected failure. A test may be skipped only in these bounded cases; each is linked from its
  requirement with a source filter, so the CI run of the named platform is the evidence (ReqStream counts a skipped test
  as not executed, and a filtered link ignores the other platforms):
  - Link capability: `DictionaryGenerator_Generate_ConfigGlobMatchThroughLinkInBlockMode_FileAccessDenied`,
    `DictionaryGenerator_Generate_ConfigRootRelocatedInputThroughLinkInBlockMode_FileAccessDenied` and
    `DictionaryGenerator_Generate_ConfigGlobMatchOutsideRoots_IsDeniedNotSkipped` skip when the host cannot create a
    directory link. Every CI machine can (a junction needs no privilege on Windows), so they run
    in CI.
  - Windows only (`Assert.Skip` elsewhere):
    `DictionaryGenerator_Generate_ConfigDeviceNamePatternOnWindows_RefusedBeforeListing`, because reserved device names
    exist only on Windows; linked with `windows@`.
  - Windows only (`Assert.Skip` elsewhere, where the tested input is an ordinary file name):
    `DictionaryGenerator_Generate_WildcardOutputFileNameOnWindows_ContinuesWithLaterJob` and
    `DictionaryGenerator_Generate_ConfigNetworkPatternBackslashesOnWindows_RefusedBeforeListing`; linked with
    `windows@`, so only the Windows result is evidence.
  - Case-sensitive host only: `DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded` and
    `DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten` skip on Windows
    and macOS, whose host rule treats the two names as one file by design, and where the temporary folder is
    case-insensitive; linked with `ubuntu@`, so the Linux CI result is the evidence.
  - Linux only (`Assert.Skip` elsewhere):
    `DictionaryGenerator_GenerateJob_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees` needs Linux's
    `/proc`, a real file system that FileScope does not treat as local and that exists on every Linux machine; linked
    with `ubuntu@`, so the Linux CI result is the evidence.

#### Test Scenarios

**DictionaryGenerator_Generate_SingleYamlFile_ReturnsMarkdown**: Verifies that a trusted job with a single YAML input
and no output file returns Markdown containing the entry term in its job result, reports `Succeeded`, and does not
write a file (`OutputWritten` false). This scenario is tested by
`DictionaryGenerator_Generate_SingleYamlFile_ReturnsMarkdown`.

**DictionaryGenerator_Generate_ConflictingEntries_ReportsError**: Verifies that when the two inputs of a job define the
same term with different definitions, the run fails with exactly one error of kind `Conflict` whose text starts
`Conflict: term 'API' differs in definition between` and names both files. This scenario is tested by
`DictionaryGenerator_Generate_ConflictingEntries_ReportsError`.

**DictionaryGenerator_Generate_NoInputPatterns_ReportsError**: Verifies that generating an empty job list fails with a
"No input files found" error, confirming the empty-run error path. This scenario is tested by
`DictionaryGenerator_Generate_NoInputPatterns_ReportsError`.

**DictionaryGenerator_Generate_OutputFile_WritesToFile**: Verifies that a job with an output file writes the formatted
Markdown to that file, reports `Succeeded` and `OutputWritten`, and returns the same text as `Markdown`. This scenario
is tested by `DictionaryGenerator_Generate_OutputFile_WritesToFile`.

**DictionaryGenerator_Generate_InvalidArguments_Throw**: Verifies that `Generate` rejects a null job list and null
scope options with `ArgumentNullException` and a null job inside the list with `ArgumentException`, and that
`GenerateJob` rejects a null job and null scope options with `ArgumentNullException`. This scenario is tested by
`DictionaryGenerator_Generate_InvalidArguments_Throw`.

**DictionaryGenerator_GenerateJob_Failures_ReportErrorKinds**: Verifies through `GenerateJob` that a missing input is
reported with kind `InputNotFound`, an undefined `${VAR}` in an input pattern with kind `InvalidPattern` and a message
naming the variable, and an output below an existing file with kind `OutputFailed`; each failed job has exactly one
error, no Markdown, `OutputWritten` false and `Succeeded` false. This scenario is tested by
`DictionaryGenerator_GenerateJob_Failures_ReportErrorKinds`.

**DictionaryGenerator_Generate_TrustedJobFails_NoSummary**: Verifies that when the only job of a run is a trusted job
that fails, the run has no run-level error (no summary), and the job's error has no label and reads
`Error: Input file '...`. This scenario is tested by `DictionaryGenerator_Generate_TrustedJobFails_NoSummary`.

**GenerationError_ToString_LabeledJob_PrefixesErrorAndLabel**: Verifies that the error of a configuration-table job
with index 3 and output `out.md` has the label `table job 3 ('out.md')`, the message
`Input pattern 'none*.yaml' matched no files.` without prefix, and the text
`Error: table job 3 ('out.md'): Input pattern 'none*.yaml' matched no files.` This scenario is tested by
`GenerationError_ToString_LabeledJob_PrefixesErrorAndLabel`.

**DictionaryGenerator_Generate_HiddenEntry_OmittedFromOutput**: A `visible: false` entry is omitted from the returned
Markdown while the visible entry is kept. This scenario is tested by
`DictionaryGenerator_Generate_HiddenEntry_OmittedFromOutput`.

**DictionaryGenerator_Generate_HiddenEntryWithoutDefinition_ReportsError**: A hidden entry without a definition fails
the job, since a definition is required regardless of visibility. This scenario is tested by
`DictionaryGenerator_Generate_HiddenEntryWithoutDefinition_ReportsError`.

**DictionaryGenerator_Generate_DeprecatedKind_WritesTable**: A job with `Kind = Deprecated` and `Format = Table`
returns the deprecated-terms table. This scenario is tested by
`DictionaryGenerator_Generate_DeprecatedKind_WritesTable`.

**DictionaryGenerator_Generate_DeprecatedKindCustomHeaders_AreUsed**: The custom headers `Avoid`, `Prefer` and
`Seen in` of a deprecated-terms job are used in the table header row. This scenario is tested by
`DictionaryGenerator_Generate_DeprecatedKindCustomHeaders_AreUsed`.

**DictionaryGenerator_Generate_MissingInputs_ReportErrors**: A missing literal file and an unmatched glob are each
reported with their own error naming the pattern. This scenario is tested by
`DictionaryGenerator_Generate_MissingInputs_ReportErrors`.

**DictionaryGenerator_Generate_OneMissingPattern_Fails**: One unmatched pattern among several fails the job even
though another pattern matches. This scenario is tested by `DictionaryGenerator_Generate_OneMissingPattern_Fails`.

**DictionaryGenerator_Generate_MultipleJobs_WritesEachOutput**: Verifies that a configuration file with two tables
writes both outputs, each with its own content and format. This scenario is tested by
`DictionaryGenerator_Generate_MultipleJobs_WritesEachOutput`.

**DictionaryGenerator_Generate_OneJobFails_ContinuesAndReportsJobLabel**: Verifies that when the first table matches
no files, its error reads `Error: table job 1 ('a.md'): Input pattern 'none*.yaml' matched no files.`, it writes no
output, and the second table still writes its output. This scenario is tested by
`DictionaryGenerator_Generate_OneJobFails_ContinuesAndReportsJobLabel`.

**DictionaryGenerator_Generate_InvalidOutputPathCharacter_ContinuesWithLaterJob**: Verifies that when the first
table's output path contains a null character, the job is reported as `Invalid output path` with its label, the
run-level error `Error: 1 of 2 table jobs failed.` follows, the run fails, and the second table still writes its
output. This scenario is tested by `DictionaryGenerator_Generate_InvalidOutputPathCharacter_ContinuesWithLaterJob`.

**DictionaryGenerator_Generate_InvalidInputPathCharacter_ContinuesWithLaterJob**: Verifies that when the first
table's input pattern contains a null character, the job is refused by the never-list control-character rule before
anything is listed (the character shown as `?`), with its label, the run fails, and the second table still writes its
output. This scenario is tested by `DictionaryGenerator_Generate_InvalidInputPathCharacter_ContinuesWithLaterJob`.

**DictionaryGenerator_Generate_OutputParentIsFile_ContinuesWithLaterJob**: Verifies that when the first table's output
lies beneath an existing file, the write failure is reported with the job label and the output path as written, the
run fails, and the second table still writes its output. This scenario is tested by
`DictionaryGenerator_Generate_OutputParentIsFile_ContinuesWithLaterJob`.

**DictionaryGenerator_Generate_WildcardOutputFileNameOnWindows_ContinuesWithLaterJob**: Verifies on Windows (the test
skips on other platforms, where `*` is a valid file-name character) that an output path such as `out/*.md`,
which normalizes cleanly but is rejected on write, fails only its own job and the second table still writes its
output. This scenario is tested by
`DictionaryGenerator_Generate_WildcardOutputFileNameOnWindows_ContinuesWithLaterJob`.

**DictionaryGenerator_Generate_MalformedYaml_ContinuesWithLaterJob**: Verifies that when the first table reads a
syntactically malformed YAML file, the job is reported as `Error: table job 1 ('a.md'): Invalid YAML in file 'a.yaml':`
(the file as written, never its full path), writes no output, the run-level summary `Error: 1 of 2 table jobs failed.`
follows, and the second table still writes its output. This scenario is tested by
`DictionaryGenerator_Generate_MalformedYaml_ContinuesWithLaterJob`.

**DictionaryGenerator_Generate_MalformedDeprecatedYaml_ContinuesWithLaterJob**: Verifies the same behavior for a
malformed deprecated-terms file loaded by a table with `kind: deprecated`. This scenario is tested by
`DictionaryGenerator_Generate_MalformedDeprecatedYaml_ContinuesWithLaterJob`.

An unreadable trusted input file (`UnauthorizedAccessException`) is not tested here, because file permissions cannot
be denied reliably on every platform (for example when tests run as root); it is handled by the same code path as other
read errors. An unreadable judged input is tested at subsystem level on Linux and macOS
(`DictionarySubsystem_FileAccess_UnreadableJudgedInput_MessageShowsWrittenPath`, see *Dictionary Verification*).

**DictionaryGenerator_Generate_JobsFailed_WritesSummaryAndExitCodeOne**: Verifies that when both tables of a
configuration file fail, both are reported with their labels, the run-level summary `Error: 2 of 2 table jobs
failed.` follows, and the run fails. This scenario is tested by
`DictionaryGenerator_Generate_JobsFailed_WritesSummaryAndExitCodeOne`.

**DictionaryGenerator_Generate_MixedTrustedAndTableJobs_SummaryCountsTableJobsOnly**: Verifies that in a run of a
failing trusted job, a succeeding table job and a failing table job, the single run-level error is `JobsFailed` with
the message `1 of 2 table jobs failed.`: the trusted job is counted in neither number, and its failure is reported only
as its own job error. This scenario is tested by
`DictionaryGenerator_Generate_MixedTrustedAndTableJobs_SummaryCountsTableJobsOnly`.

**DictionaryGenerator_Generate_TrustedJobFailsAmongSucceedingTableJobs_NoSummary**: Verifies that when a trusted job
fails and every table job succeeds, the run fails (`Succeeded` false) with no run-level error, and its only error is
the trusted job's `InputNotFound`. This scenario is tested by
`DictionaryGenerator_Generate_TrustedJobFailsAmongSucceedingTableJobs_NoSummary`.

**DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded**: On a case-sensitive host (Linux), two files
`terms.yaml` and `Terms.yaml` with different terms are read by a trusted glob `*.yaml` and by a table job naming both
literally; both jobs must succeed and hold both terms, so neither file is dropped by the host letter-case rule. This
scenario is tested by `DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded`.

**DictionaryGenerator_Redact_CaseSensitiveRule_ReplacesEachCaseDistinctPathByItsOwnText**: Verifies with the ordinal
(case-sensitive) comparison that a message naming `/work/glossary/Terms.yaml` and `/work/glossary/terms.yaml` becomes
`Term 'Alpha' in 'Terms.yaml' conflicts with 'terms.yaml'.`: each case-distinct full path is replaced by its own shown
text. It runs on every host, because the comparison is given rather than taken from the host. This scenario is tested
by `DictionaryGenerator_Redact_CaseSensitiveRule_ReplacesEachCaseDistinctPathByItsOwnText`.

**DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten**: On a case-sensitive host
(Linux), a table job reading `terms.yaml` and `Terms.yaml` that define `Alpha` differently fails with one `Conflict`
error that names `'terms.yaml'` and `'Terms.yaml'` as written and no full path. This scenario is tested by
`DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten`.

**DictionaryGenerator_Generate_OutputInMissingDirectory_CreatesDirectory**: Verifies that an output path inside two
missing directories is written after the directories are created. This scenario is tested by
`DictionaryGenerator_Generate_OutputInMissingDirectory_CreatesDirectory`.

**DictionaryGenerator_Generate_JobBaseDirectory_ResolvesRelativeInputsAndOutput**: Verifies that a table's
`sub/../../shared/*.yaml` input and `../out/terms.md` output resolve against the job's base directory (the
configuration file's directory). This scenario is tested by
`DictionaryGenerator_Generate_JobBaseDirectory_ResolvesRelativeInputsAndOutput`.

**DictionaryGenerator_Generate_ConflictsDetectedPerJob**: Verifies that two conflicting dictionaries used by separate
tables produce no error, while one table reading both reports the conflict prefixed with its label. This scenario is
tested by `DictionaryGenerator_Generate_ConflictsDetectedPerJob`.

**DictionaryGenerator_Generate_ColumnWidths_AppliedToOutput**: Verifies that a trusted job with table format and the
column widths `25,75` produces a table separator with 25 and 75 dashes. This scenario is tested by
`DictionaryGenerator_Generate_ColumnWidths_AppliedToOutput`.

**DictionaryGenerator_Generate_ConfigInputOutsideRoots_FileAccessDenied**: Test that a configuration-table input
outside the allowed roots fails its job with file-access-denied. This scenario is tested by
`DictionaryGenerator_Generate_ConfigInputOutsideRoots_FileAccessDenied`.

**DictionaryGenerator_Generate_ConfigLiteralInputOutsideRoots_DeniedWithoutLookup**: Test that a literal
configuration-table input that does not exist, outside the allowed roots, fails its job with file-access-denied rather
than a not-found error, so its existence is never probed. This scenario is tested by
`DictionaryGenerator_Generate_ConfigLiteralInputOutsideRoots_DeniedWithoutLookup`.

**DictionaryGenerator_Generate_ConfigLiteralMissingInputInsideRoots_ReportsNotFound**: Test that a literal
configuration-table input inside the allowed roots that does not exist (in a folder that does not exist either) fails
its job with `Input file 'sub/missing.yaml' was not found.` (the path as written, not the full path), the scope's
outcome when the file is opened, and writes no output. This scenario is tested by
`DictionaryGenerator_Generate_ConfigLiteralMissingInputInsideRoots_ReportsNotFound`.

**DictionaryGenerator_Generate_ConfigGlobMatchOutsideRoots_IsDeniedNotSkipped**: Test that a glob whose walk meets both
a match inside the allowed roots and a folder link `linked` leading out of them fails its job in the within mode: the
link is denied (`file-access-denied: The path 'linked' was denied by the file-access settings`) rather than skipped,
no file name outside is revealed, and the match inside is not used alone. This scenario is tested by
`DictionaryGenerator_Generate_ConfigGlobMatchOutsideRoots_IsDeniedNotSkipped`.

**DictionaryGenerator_Generate_ConfigGlobMatchThroughLinkInBlockMode_FileAccessDenied**: Test that a glob match
reached through a directory link inside the root is denied in the block link mode (`symbolic link or junction`) and
nothing is written. This scenario is tested by
`DictionaryGenerator_Generate_ConfigGlobMatchThroughLinkInBlockMode_FileAccessDenied`.

**DictionaryGenerator_Generate_ConfigOutputOutsideRoots_DeniedAndNothingCreated**: Test that a configuration-table
output outside the allowed roots is denied and nothing is created. This scenario is tested by
`DictionaryGenerator_Generate_ConfigOutputOutsideRoots_DeniedAndNothingCreated`.

**DictionaryGenerator_Generate_ConfigNeverListOutputUnderAny_RefusedWithoutAccess**: Test that in the follow mode a
configuration-table output that breaks a never-list rule (a colon outside a drive, and
on Windows a network path) is refused before anything is accessed or created. This scenario is tested by
`DictionaryGenerator_Generate_ConfigNeverListOutputUnderAny_RefusedWithoutAccess`.

**DictionaryGenerator_Generate_ConfigNetworkOutput_RefusedBeforeNormalization**: Test that a configuration-table output
naming a network share (`//dictionarymark-test.invalid/share/out.md` on every platform, and on Windows also the
backslash spelling) is refused by the network-path rule before anything is accessed or created, because the never list
sees the path before a leading `//` can collapse to `/` on Linux and macOS. This scenario is tested by
`DictionaryGenerator_Generate_ConfigNetworkOutput_RefusedBeforeNormalization`.

**DictionaryGenerator_Generate_ConfigNetworkRootRelativeOutput_RefusedBeforeNormalization**: Test that a relative
configuration-table output under a `root` key naming a network share (`//dictionarymark-test.invalid/share`, and on
Windows also `\\dictionarymark-test.invalid\share`) is refused by the network-path rule on every platform, because the
root is joined with the output as text before normalization. This scenario is tested by
`DictionaryGenerator_Generate_ConfigNetworkRootRelativeOutput_RefusedBeforeNormalization`.

**DictionaryGenerator_Generate_ConfigNetworkRootRelativeInput_RefusedBeforeNormalization**: Test that a relative
configuration-table input under a `root` key naming a network share is refused by the network-path rule on every
platform before it is looked up, because the root is joined with the pattern as text before normalization. This
scenario is tested by `DictionaryGenerator_Generate_ConfigNetworkRootRelativeInput_RefusedBeforeNormalization`.

**DictionaryGenerator_Generate_ConfigDeviceNamePatternOnWindows_RefusedBeforeListing**: Test on Windows that a
configuration-table pattern with a reserved device-name component (`NUL`, `C:/NUL`, `CON`, `AUX`, `COM1`, `LPT1`) is
refused by the device-name rule before any folder is listed, and the other table still runs. This scenario is tested
by `DictionaryGenerator_Generate_ConfigDeviceNamePatternOnWindows_RefusedBeforeListing`.

**DictionaryGenerator_Generate_ConfigInputOverSizeLimit_ReadError**: Test that a configuration-table input longer
than the 16 MiB size limit is an ordinary read error, `Failed to read file 'big.yaml': The file 'big.yaml' is larger
than the allowed size.`, naming the file as written and not by its full path. This scenario is tested by
`DictionaryGenerator_Generate_ConfigInputOverSizeLimit_ReadError`.

**DictionaryGenerator_Generate_ConfigInputOutsideRoots_MessageShowsWrittenPath**: Test that the denial of
`../shared/terms.yaml` reads
`file-access-denied: The file '../shared/terms.yaml' was denied by the file-access settings: it is outside the allowed folders.`
after the job label, and that neither the temporary folder nor `Path.GetTempPath()` appears. This scenario is tested by
`DictionaryGenerator_Generate_ConfigInputOutsideRoots_MessageShowsWrittenPath`.

**DictionaryGenerator_Generate_ConfigGlobOutsideRoots_DeniedNamingFolderRelativeToBase**: Test that the glob
`../*/terms-*.yaml`, whose walk starts outside the only allowed root, is denied at its start before any folder outside
is listed: the message reads `file-access-denied: The path '..' was denied by the file-access settings: it is outside
the allowed folders.`, relative to the base directory, without the name of the file outside (`terms-b.yaml`) or any
host path, and no output is written. This scenario is tested by
`DictionaryGenerator_Generate_ConfigGlobOutsideRoots_DeniedNamingFolderRelativeToBase`.

**DictionaryGenerator_Generate_ConfigOutputOutsideRoots_MessageShowsWrittenPath**: Test that the denial of the output
`../out/terms.md` shows it as written, with no host path, and that its folder is not created. This scenario is tested
by `DictionaryGenerator_Generate_ConfigOutputOutsideRoots_MessageShowsWrittenPath`.

**DictionaryGenerator_Generate_ConfigNetworkRootPattern_MessageShowsWrittenPattern**: Test that a relative input under
a `root` naming `//dictionarymark-test.invalid/share` is refused as
`Failed to resolve input pattern 'terms.yaml': The path 'terms.yaml' is not allowed: network paths are not permitted.`,
without the host name (the pattern as written, not the root joined with it). This scenario is tested by
`DictionaryGenerator_Generate_ConfigNetworkRootPattern_MessageShowsWrittenPattern`.

**DictionaryGenerator_Generate_RootRelocatedCommandLineInputDenied_MessageShowsWrittenPath**: Test that the relative
input `terms.yaml` of a relocated job whose `root` key lies outside the allowed roots is denied as
`Error: file-access-denied: The file 'terms.yaml' was denied by the file-access settings: it is outside the allowed
folders.` (no job label) with no host path. This scenario is tested by
`DictionaryGenerator_Generate_RootRelocatedCommandLineInputDenied_MessageShowsWrittenPath`.

**DictionaryGenerator_Generate_ConfigInputsConflict_MessageShowsWrittenPaths**: Test that a conflict between two
configuration-table inputs names them as `a.yaml and b.yaml`, not by full path. This scenario is tested by
`DictionaryGenerator_Generate_ConfigInputsConflict_MessageShowsWrittenPaths`.

**DictionaryGenerator_Generate_ConfigOutputWriteFailure_MessageShowsWrittenPath**: Test that when the write of a
configuration-table output fails because the output path names an existing folder, the message starts
`Failed to write output file 'out.md':` and contains no host path (the operating system's quotation of the full path
is redacted). This scenario is tested by
`DictionaryGenerator_Generate_ConfigOutputWriteFailure_MessageShowsWrittenPath`.

**DictionaryGenerator_Generate_TrustedAbsoluteInputMissing_MessageKeepsFullPath**: Test that a missing absolute input
of a trusted job is still reported with its full path (`Input file '{full path}' was not found`): only paths supplied
by a configuration file are shown as written. This scenario is tested by
`DictionaryGenerator_Generate_TrustedAbsoluteInputMissing_MessageKeepsFullPath`.

**DictionaryGenerator_Generate_DeniedJob_OtherJobsRunAndExitCodeIsOne**: Test that a denied configuration-table job
fails only itself: the other tables run and the run fails. This scenario is tested by
`DictionaryGenerator_Generate_DeniedJob_OtherJobsRunAndExitCodeIsOne`.

**DictionaryGenerator_Generate_CommandLineJob_IsNeverJudged**: Test that a trusted job whose absolute input and output
lie outside the only allowed root is not judged by the scope options: it succeeds with no error and writes its output.
This scenario is tested by `DictionaryGenerator_Generate_CommandLineJob_IsNeverJudged`.

**DictionaryGenerator_Generate_ConfigRootRelocatedInputOutsideRoots_FileAccessDenied**: Test that the relative input of
a relocated job whose `root` key lies outside the allowed folder is denied with `Error: file-access-denied:` and its
content is not read. This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedInputOutsideRoots_FileAccessDenied`.

**DictionaryGenerator_Generate_ConfigRootRelocatedLiteralInputOutsideRoots_DeniedWithoutLookup**: Test that a
relocated literal input outside the allowed folder that does not exist is denied, not reported as not found. This
scenario is tested by `DictionaryGenerator_Generate_ConfigRootRelocatedLiteralInputOutsideRoots_DeniedWithoutLookup`.

**DictionaryGenerator_Generate_ConfigRootRelocatedGlobMatchOutsideRoots_IsDeniedNotSkipped**: Test that a relocated
glob `*/terms.yaml` whose walk reaches outside the allowed folder is denied and produces no output from the match
inside alone. This scenario is
tested by `DictionaryGenerator_Generate_ConfigRootRelocatedGlobMatchOutsideRoots_IsDeniedNotSkipped`.

**DictionaryGenerator_Generate_ConfigRootRelocatedOutputOutsideRoots_DeniedAndNothingCreated**: Test that the relative
output of a relocated job that the `root` key moves outside the allowed folder is denied and no file or folder is
created. This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedOutputOutsideRoots_DeniedAndNothingCreated`.

**DictionaryGenerator_Generate_ConfigRootRelocatedPathsInsideRoots_AreGenerated**: Test that a relocated input and
output inside the allowed folder are generated. This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedPathsInsideRoots_AreGenerated`.

**DictionaryGenerator_Generate_ConfigRootRelocatedAbsolutePaths_StayTrusted**: Test that absolute inputs and an
absolute output outside the allowed folder stay trusted in a relocated job, also next to a relative input that is
judged and allowed: both inputs load and the output is written. This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedAbsolutePaths_StayTrusted`.

**DictionaryGenerator_Generate_RootFlagWithConfigRoot_PathsStayTrusted**: Test that a job based on a trusted folder
chosen by the caller instead of the configuration file's `root` key keeps every path trusted: its relative input and
output outside the allowed folder are read and written without error. This scenario is tested by
`DictionaryGenerator_Generate_RootFlagWithConfigRoot_PathsStayTrusted`.

**DictionaryGenerator_Generate_ConfigRootRelocatedNetworkRoot_RefusedBeforeNormalization**: Test that the relative
input of a relocated job whose `root` key names a network share is refused by the network-path rule before any
lookup, in the follow mode. This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedNetworkRoot_RefusedBeforeNormalization`.

**DictionaryGenerator_Generate_ConfigRootRelocatedInputThroughLinkInBlockMode_FileAccessDenied**: Test that a
relocated input reached through a directory link is denied in the block link mode (`symbolic link or junction`;
skipped where links cannot be created). This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedInputThroughLinkInBlockMode_FileAccessDenied`.

**DictionaryGenerator_Generate_ConfigRootRelocatedInputUnderAny_IsRead**: Test that in the follow mode
a relocated input outside the working directory is read, so the `root` key keeps working. This scenario is tested by
`DictionaryGenerator_Generate_ConfigRootRelocatedInputUnderAny_IsRead`.

**DictionaryGenerator_Generate_ConfigNetworkPatternForwardSlashes_RefusedBeforeListing**: Test that a
configuration-table pattern naming a network share with forward slashes is refused by the network-path rule before
any folder is listed (not with "matched no files"), writes nothing, and the other table still runs. This scenario is
tested by `DictionaryGenerator_Generate_ConfigNetworkPatternForwardSlashes_RefusedBeforeListing`.

**DictionaryGenerator_Generate_ConfigNetworkPatternBackslashesOnWindows_RefusedBeforeListing**: Test on Windows that a
configuration-table pattern naming a network share with backslashes is refused before any folder is listed, and the
other table still runs. This scenario is tested by
`DictionaryGenerator_Generate_ConfigNetworkPatternBackslashesOnWindows_RefusedBeforeListing`.

**DictionaryGenerator_Generate_ConfigUrlPattern_RefusedBeforeListing**: Test that a URL-like configuration-table
pattern is refused by the colon rule before any folder is listed, with the ordinary error rather than
`file-access-denied`, and the other table still runs. This scenario is tested by
`DictionaryGenerator_Generate_ConfigUrlPattern_RefusedBeforeListing`.

**DictionaryGenerator_GenerateJob_ContainedScopeOnLocalFolder_ReportsNoReducedGuarantees**: Verifies that a
configuration-table job in the `Block` mode over a local temporary root, with `AcceptReducedGuarantees` set, succeeds
and reports no reduced guarantees, both from `GenerateJob` and from `Generate`, so accepting reduced guarantees alone
never reports them. This scenario is tested by
`DictionaryGenerator_GenerateJob_ContainedScopeOnLocalFolder_ReportsNoReducedGuarantees`.

**DictionaryGenerator_GenerateJob_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees**: Verifies, on
Linux, that a configuration-table job reading `/proc/meminfo` under a `Within` scope over `/proc` with
`AcceptReducedGuarantees` reads the file (its Markdown contains `MemTotal`), succeeds, and reports
`ReducedGuarantees` on the job result and on the run result. This scenario is tested by
`DictionaryGenerator_GenerateJob_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees`.
