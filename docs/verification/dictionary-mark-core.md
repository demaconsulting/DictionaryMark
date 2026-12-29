# DictionaryMark Core

## Verification Approach

System requirements of the library are verified through system tests in `DictionaryMarkCoreTests.cs` (located in
`test/DemaConsulting.DictionaryMark.Core.Tests/`) that call only the public API of the
`DemaConsulting.DictionaryMark.Core` assembly, as a calling .NET program does. They exercise the full library stack -
YAML loading, conflict detection, Markdown formatting, configuration-file jobs, file access and the returned results -
against real files, without mocking any internal component. The tool's integration tests additionally verify the
library through the `dictionarymark` command (see *DictionaryMark*).

## Test Environment

- **Test framework**: xUnit v3 with `[Collection("Sequential")]` to prevent parallel execution.
- **Temporary files**: the tool's `TemporaryDirectory` helper, compiled into the library test project, creates a
  unique subdirectory under `Environment.CurrentDirectory` and deletes it on disposal.
- **External dependencies**: no external service or installed tool; the library runs with its NuGet dependencies
  (SharpYaml and Microsoft.Extensions.FileSystemGlobbing) copied beside the tests by the build.

## Acceptance Criteria

- All tests in `DictionaryMarkCoreTests.cs` pass with zero failures.
- No tests may be skipped or marked as expected failures.
- Every `DictionaryMarkCore-System-*` requirement has at least one passing test scenario.

## Test Scenarios

**LoadAndFormat**: Two dictionary files are loaded with `YamlDictionaryLoader.Load`, merged, and formatted with
`MarkdownFormatter.Format` as bullets and as a table; both terms must appear in both outputs.
This scenario is tested by `DictionaryMarkCore_LoadAndFormat_DictionaryFiles_ProducesBulletsAndTable`.

**DetectConflicts**: Two files that define the same term differently are loaded and merged; `ConflictDetector.Detect`
must return one conflict naming the term and the definition.
This scenario is tested by `DictionaryMarkCore_DetectConflicts_ConflictingFiles_ReturnsConflict`.

**FormatDeprecated**: A deprecated-terms file is loaded with `YamlDictionaryLoader.LoadDeprecated` and formatted with
`MarkdownFormatter.FormatDeprecated` as a table; the headers and the entry must appear.
This scenario is tested by `DictionaryMarkCore_FormatDeprecated_DeprecatedFile_ProducesTable`.

**ConfigFileJobs**: A configuration file with two tables is loaded with `ConfigFile.Load`, its jobs are built with
`TableJob.FromConfigFile` and run with `DictionaryGenerator.Generate` under `FileAccessOptions.Any`; the run must
succeed with no errors, the callback must receive each job result once in order, and both output files must hold the
expected Markdown.
This scenario is tested by `DictionaryMarkCore_Generate_ConfigFileJobs_WritesEachOutput`.

**RootsDenyOutside**: A configuration file whose table reads a file outside its folder is run under
`FileAccessOptions.Roots` with only that folder allowed; the job must fail with one `file-access-denied` error that
starts with its label, the run must report `1 of 1 table jobs failed.`, and no output file may be written.
This scenario is tested by `DictionaryMarkCore_Generate_RootsDenyOutside_ReportsErrorsInResult`.

**StructuredProblems**: Three command-line jobs are run in-process through the public API: one over two files that
define `API` differently, one over a malformed file, and one over a missing file. Each job must have exactly one
problem, with the severity `Error`, whose code, files and position say what failed: `conflict` with the term `API` and
both full paths, `invalid-yaml` with the file at line 2, column 4, and `input-not-found` with the full path of the
missing file; and the `Errors` of each job must be the messages of its problems.
This scenario is tested by `DictionaryMarkCore_Generate_FailingJobs_ReturnsStructuredProblems`.

**CaseDistinctFiles**: `Terms.yaml` and `terms.yaml` define different terms, and a job's glob `*.yaml` matches both; the
run must succeed with the terms of both files in the Markdown. The test asks the file system under its temporary
folder whether it keeps letter case and skips itself, with a reason, when it does not; it runs on Linux, which the
requirement's `ubuntu@` source filter names as the evidence.
This scenario is tested by `DictionaryMarkCore_Generate_CaseDistinctFiles_CaseSensitiveFileSystem_ReadsBothFiles`.
