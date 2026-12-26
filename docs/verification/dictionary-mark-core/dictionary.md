## Dictionary

### Verification Approach

The Dictionary subsystem is verified through integration tests in `DictionarySubsystemTests.cs` that exercise the
complete pipeline from YAML loading through conflict detection to Markdown formatting, and the generation of table jobs
under FileScope scope options (built with the test helper `TestScopes`). Pipeline scenarios call `YamlDictionaryLoader`,
`ConflictDetector` and `MarkdownFormatter` directly, composing them as the subsystem does in production. Generation
scenarios build their jobs through the public API of the library - `TableJob.ForInputs` for a caller's job,
`ConfigFile.Load` with `TableJob.FromConfigFile` for configuration tables, and `TableJob.Create` for a job relocated by
a configuration `root` key - and call `DictionaryGenerator.Generate`, asserting on the returned `GenerationResult` (its
job results, their `GenerationErrorKind` and the error text of `GenerationError.ToString()`) and on the files written.
No mocking is applied at the subsystem boundary: the Configuration and Paths subsystems and the FileScope scopes of
`JobFileAccess` run their real logic against real files. The unreadable-input scenario removes the read permission of a
real file, which Linux and macOS enforce for the file's owner.

Individual units are additionally covered by unit-level tests in `YamlDictionaryLoaderTests.cs`,
`ConflictDetectorTests.cs`, `MarkdownFormatterTests.cs`, `DictionaryGeneratorTests.cs` and `JobFileAccessTests.cs`. The
`DictionaryEntry` data type is verified here by `DictionaryEntryTests.cs`, because it has no behavior beyond its
constructors; the other data types (`DeprecatedEntry`, `MarkdownOptions`, `InputKind`, `OutputFormat`, `SortOrder`) and
the supporting result and error types (`GenerationResult`, `JobResult`, `GenerationError`, `GenerationErrorKind` and
`DictionaryFormatException`) are exercised through the tests of the units that create or use them: the result types by
every `DictionaryGenerator` and generation scenario, which assert on their members, and `DictionaryFormatException` by
the `YamlDictionaryLoader` tests.

### Test Environment

Tests that load YAML files use `TestDirectory` to create temporary files that are cleaned up automatically after each
test; the test classes run in the `Sequential` collection. The unreadable-input scenario needs a Linux or macOS host
whose permissions are enforced for the test process (not a process running as root).

### Acceptance Criteria

- All integration tests in `DictionarySubsystemTests.cs` and all tests in `DictionaryEntryTests.cs` pass with zero
  failures.
- All subsystem requirements have at least one passing test scenario.
- No test is marked as an expected failure. Three bounded skips exist:
  - `DictionarySubsystem_FileAccess_UnreadableJudgedInput_MessageShowsWrittenPath` skips on Windows (where removing a
    file's read permission would mean changing access-control lists) and where file permissions are not enforced for
    the test process; it runs on the Linux and macOS CI machines, and its requirement links it only with the
    `ubuntu@` and `macos@` source filters, so a skip on Windows leaves nothing unverified.
  - `DictionarySubsystem_Output_ExistingFileAndHardLink_ReplacedAtomically` skips only when the machine cannot create
    a hard link; every CI file system can, so it runs in CI.
  - `DictionarySubsystem_FileAccess_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees` needs Linux's
    `/proc`, a real file system that FileScope does not treat as local; it skips elsewhere and its requirement links it
    with the `ubuntu@` source filter, so the Linux CI result is the evidence.

### Test Scenarios

**DictionarySubsystem_BulletGeneration_ValidYaml_GeneratesBulletMarkdown**: A temporary YAML
file containing two entries (`API` and `CI`) is loaded via `YamlDictionaryLoader.Load`;
`MarkdownFormatter.Format` is called with `OutputFormat.Bullets`. The output must contain
`"- **API**: Application Programming Interface"` and `"- **CI**: Continuous Integration"`,
confirming the bullet-list formatting pipeline produces correct Markdown.
This scenario is tested by `DictionarySubsystem_BulletGeneration_ValidYaml_GeneratesBulletMarkdown`.

**DictionarySubsystem_TableGeneration_ValidYaml_GeneratesTableMarkdown**: A temporary YAML file
containing one entry (`API`) is loaded via `YamlDictionaryLoader.Load`; `MarkdownFormatter.Format`
is called with `OutputFormat.Table`. The output must contain `"| Term |"`, `"| API |"`, and
`"Application Programming Interface"`, confirming the table formatting pipeline produces correct
Markdown.
This scenario is tested by `DictionarySubsystem_TableGeneration_ValidYaml_GeneratesTableMarkdown`.

**DictionarySubsystem_ConflictDetection_ConflictingEntries_ReturnsConflicts**: Two temporary
YAML files each defining `API` with a different definition are loaded separately via
`YamlDictionaryLoader.Load`; entries are merged and passed to `ConflictDetector.Detect`. The
result must be a non-empty conflict list containing a message referencing `"API"`, confirming
that cross-file conflicts are detected.
This scenario is tested by
`DictionarySubsystem_ConflictDetection_ConflictingEntries_ReturnsConflicts`.

**DictionarySubsystem_Generation_ValidYaml_GeneratesMarkdown**: A temporary YAML file containing two entries (`API`
and `CI`) is the only input of a job built with `TableJob.ForInputs` and no output file, which is passed to
`DictionaryGenerator.Generate`. The Markdown returned in the job result must contain `"API"` and `"CI"` and the run
must report `Succeeded`, confirming the full generation pipeline operates end-to-end.
This scenario is tested by `DictionarySubsystem_Generation_ValidYaml_GeneratesMarkdown`.

**DictionarySubsystem_TableGeneration_ColumnWidths_GeneratesProportionalSeparator**: A temporary YAML
file is loaded with `YamlDictionaryLoader.Load` and formatted by `MarkdownFormatter.Format` as a table
with column widths `1,3`. The output must contain a separator with 25 and 75 dashes followed by the
entry row, confirming that column widths flow from the options through the formatter.
This scenario is tested by
`DictionarySubsystem_TableGeneration_ColumnWidths_GeneratesProportionalSeparator`.

**DictionarySubsystem_Generation_MultipleJobs_GeneratesEachOutput**: A configuration file with two tables (table and
bullets) writing into a missing `out` directory is loaded with `ConfigFile.Load`, turned into jobs with
`TableJob.FromConfigFile` and passed to `DictionaryGenerator.Generate`. Both outputs must exist with their own formats
and the run must report `Succeeded`, confirming per-job generation, path resolution against the job's base directory
and output directory creation.
This scenario is tested by `DictionarySubsystem_Generation_MultipleJobs_GeneratesEachOutput`.

**DictionarySubsystem_FileAccess_ConfigJobOutsideRoots_DeniedAndOtherJobsRun**: With the configuration folder as the
only allowed root (the within link mode), a table whose input `../other/secret.yaml` lies outside it must
fail with one `FileAccessDenied` error and write nothing, while the other table still generates its output and the
run reports failure. This scenario is tested by
`DictionarySubsystem_FileAccess_ConfigJobOutsideRoots_DeniedAndOtherJobsRun`.

**DictionarySubsystem_FileAccess_NetworkPattern_RefusedAndOtherJobsRun**: In the follow mode (no roots), a
configuration table whose input pattern names the network share `//dictionarymark-test.invalid/share/*.yaml` must
fail with one `InvalidPattern` error before anything is listed and write nothing, while the other table still
generates its output and the run reports failure. This scenario is tested by
`DictionarySubsystem_FileAccess_NetworkPattern_RefusedAndOtherJobsRun`.

**DictionarySubsystem_FileAccess_LiteralInputs_JudgedBeforeLookup**: With the configuration folder as the only
allowed root, a missing literal input outside it must fail its table with `FileAccessDenied`
(`Error: table job 1 ('outside.md'): file-access-denied:`), a missing literal input inside it must fail its table
with `InputNotFound` (`Error: table job 2 ('inside.md'): Input file 'missing.yaml' was not found.`), no error may
contain the allowed folder, and a third table must still generate its output. This scenario is tested by
`DictionarySubsystem_FileAccess_LiteralInputs_JudgedBeforeLookup`.

**DictionarySubsystem_FileAccess_DeniedConfigPaths_MessagesShowWrittenPaths**: With the configuration folder as the only
allowed root, a denied table input (`../other/more.yaml`), a glob that starts outside the root (`../other/*.yaml`) and a
denied output (`../out/c.md`) must each be reported as `file-access-denied` after the job label with the path as written
(`The file '../other/more.yaml' was denied`, `The path '../other' was denied` for the folder where the glob walk is
refused, so no file name outside is revealed, and `The file '../out/c.md' was denied`), no error may contain the
temporary folder, and the denied output's folder must not be created. This scenario is tested by
`DictionarySubsystem_FileAccess_DeniedConfigPaths_MessagesShowWrittenPaths`.

**DictionarySubsystem_FileAccess_ConfigRootRelocatedCommandLineJob_DeniedOutsideRoots**: A configuration file without
tables has a `root` key naming a folder outside the only allowed root. A caller's job built with `TableJob.Create`
on that root (relocated, so its relative paths are judged) with the relative input `secret.yaml`, and a second job
with the relative output `result.md`, must each fail with one `FileAccessDenied` error and write nothing. This
scenario is tested by `DictionarySubsystem_FileAccess_ConfigRootRelocatedCommandLineJob_DeniedOutsideRoots`.

**DictionarySubsystem_DeprecatedTable_ColumnWidths_RescaledWithoutWhereAndAllThreeWithWhere**: Two deprecated-terms
jobs with the widths `20,30,50` are generated: one whose entry has a `where` value must use all three weights (a
separator of 20, 30 and 50 dashes and the row `| bench mode | Test Mode | Product A |`), and one without `where` must
drop the Where column and rescale the first two weights over their own total (a separator of 40 and 60 dashes, the row
`| bench mode | Test Mode |`, and no `Where` header). This scenario is tested by
`DictionarySubsystem_DeprecatedTable_ColumnWidths_RescaledWithoutWhereAndAllThreeWithWhere`.

**DictionarySubsystem_FileAccess_InvalidYamlInJudgedInput_MessageShowsWrittenPath**: In the within mode over the
configuration folder, a table whose glob `glossary/*.yaml` matches a malformed glossary must fail with
`InvalidDictionary`, a message starting with `Invalid YAML in file 'glossary/bad.yaml': ` (the match as written
relative to the base folder, although the loader quotes the full path), and no temporary-folder path in the message.
This scenario is tested by `DictionarySubsystem_FileAccess_InvalidYamlInJudgedInput_MessageShowsWrittenPath`.

**DictionarySubsystem_FileAccess_ConflictBetweenJudgedInputs_MessageShowsWrittenPaths**: A table whose glob matches two
glossaries defining `API` differently must fail with `Conflict` and exactly the message
`Conflict: term 'API' differs in definition between glossary/a.yaml and glossary/b.yaml.`, writing no output. This
scenario is tested by `DictionarySubsystem_FileAccess_ConflictBetweenJudgedInputs_MessageShowsWrittenPaths`.

**DictionarySubsystem_FileAccess_UnreadableJudgedInput_MessageShowsWrittenPath**: A table job whose judged input
exists but whose owner may not read it (mode `000`, Linux and macOS) must fail in the within mode with `ReadFailed`
and exactly the message `Failed to read file 'terms.yaml': The file 'terms.yaml' cannot be read.` - a read failure,
not a missing input, named as written - and write no output. This scenario is tested by
`DictionarySubsystem_FileAccess_UnreadableJudgedInput_MessageShowsWrittenPath`.

**DictionarySubsystem_FileAccess_RootRelocatedJobFailures_MessagesShowWrittenPaths**: Five caller's jobs relocated by
a configuration file's `root: ../shared` key, run in the follow mode, must each name their paths as written and never
the root folder: a missing input (`Input file 'missing.yaml' was not found.`), invalid YAML (`Invalid YAML in file
'bad.yaml': `), a conflict (`Conflict: term 'API' differs in definition between a.yaml and b.yaml.`), an input that
is a folder (`Failed to read file 'folder.yaml': The file 'folder.yaml' is not a regular file.`) and an output that
is an existing folder (`Failed to write output file 'out.md': `). This scenario is tested by
`DictionarySubsystem_FileAccess_RootRelocatedJobFailures_MessagesShowWrittenPaths`.

**DictionarySubsystem_FileAccess_FailedJudgedOutput_MessageShowsWrittenPath**: A table whose output `out/terms.md` is an
existing folder, so the write fails, must fail with `OutputFailed`, a message starting with
`Failed to write output file 'out/terms.md': `, and no temporary-folder path in the message. This scenario is tested
by `DictionarySubsystem_FileAccess_FailedJudgedOutput_MessageShowsWrittenPath`.

**DictionarySubsystem_FileAccess_TrustedJobPaths_MessagesShowFullPath**: Four caller's jobs given absolute paths must
name their files by full path: a missing input (`Input file '{full path}' was not found.`), invalid YAML
(`Invalid YAML in file '{full path}': `), a conflict (`... between {full path a} and {full path b}.`) and an output
that is an existing folder (`Failed to write output file '{full path}': `). This scenario is tested by
`DictionarySubsystem_FileAccess_TrustedJobPaths_MessagesShowFullPath`.

**DictionarySubsystem_FileAccess_TrustedPaths_AreNotJudged**: In the within mode over the configuration folder, a
caller's job built with `TableJob.ForInputs`, and a job relocated by the configuration file's `root` key whose input
and output are absolute, must both read a dictionary outside the allowed folder and write their outputs outside it;
the run must succeed. This scenario is tested by `DictionarySubsystem_FileAccess_TrustedPaths_AreNotJudged`.

**DictionarySubsystem_FileAccess_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees**: On Linux, a
configuration file whose table reads `/proc/meminfo` and writes `memory.md` in the configuration folder runs under a
`Within` scope over `/proc` and the configuration folder with `AcceptReducedGuarantees`. The run must succeed, write
`memory.md` containing `MemTotal`, and report `ReducedGuarantees` on the job result and on the run result. This
scenario is tested by `DictionarySubsystem_FileAccess_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees`.

**DictionarySubsystem_Output_ExistingFileAndHardLink_ReplacedAtomically**: A job whose output already exists, and a job
whose output path is a second hard link of `keep.md`, must both write the new Markdown to their output paths, while
`keep.md` keeps its text, so an output replaces the file as a whole instead of writing through the link. The scenario
skips only when the machine cannot create a hard link. This scenario is tested by
`DictionarySubsystem_Output_ExistingFileAndHardLink_ReplacedAtomically`.
**DictionaryEntry_Constructor_ValidArgs_SetsProperties** and
**DictionaryEntry_Constructor_EmptyStrings_SetsProperties**: The constructor must keep the term and definition as given,
including empty strings. These scenarios are tested by the tests of the same names.

**DictionaryEntry_Constructor_TermAndDefinition_HasDefaultMetadata** and
**DictionaryEntry_Constructor_FullMetadata_SetsProperties**: The short constructor must apply the default metadata
(part of speech `noun`, no variants, visible, no source), and the full constructor must keep the part of speech,
variants, visibility and source it is given. These scenarios are tested by the tests of the same names.

**DictionaryEntry_Constructor_Collections_AreReadOnlyCopies**: Changing the source lists after construction must not
change the entry, and adding to `Pos` or `Variants` through a cast must throw `NotSupportedException`. This scenario
is tested by `DictionaryEntry_Constructor_Collections_AreReadOnlyCopies`.

**DictionaryEntry_Constructor_NullDefinition_ThrowsArgumentNullException**: A null definition must be rejected with
`ArgumentNullException`. This scenario is tested by
`DictionaryEntry_Constructor_NullDefinition_ThrowsArgumentNullException`.
