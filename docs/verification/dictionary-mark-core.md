# DictionaryMarkCore

## Verification Approach

The DictionaryMarkCore library system is verified at three levels, all with xUnit v3 running under the
Microsoft Testing Platform (MTP) in the test project `test/DemaConsulting.DictionaryMark.Core.Tests/`, which
references only the library:

- **System tests** in `DictionaryMarkCoreTests.cs` (namespace `DemaConsulting.DictionaryMark.Core.Tests`) are
  written as a library consumer would write them: they use only the public API of the four public namespaces
  (`Configuration`, `Dictionary`, `Files` and `Paths`), never an internal member, and observe returned values,
  thrown exceptions and the files written. Each system requirement maps to one or more named system scenarios
  below.
- **Subsystem tests** (`DictionarySubsystemTests.cs`, `ConfigurationSubsystemTests.cs`, `FilesSubsystemTests.cs` and
  `PathsSubsystemTests.cs`) exercise the units of each subsystem together; see the subsystem verification sections.
- **Unit tests** (one or more `{Item}Tests.cs` files per unit, in the folder of its subsystem) verify each unit in
  isolation; see the unit verification sections.

The test project folders mirror the source folders: `Dictionary/`, `Configuration/`, `Files/` and `Paths/`, plus
`TestSupport/` for the shared test folder helper (see *DictionaryMarkCore Test Support Verification Design*). The
library grants `InternalsVisibleTo` only to this test project, so subsystem and unit tests may reach internal members
(for example `GlobMatcher` and the `FileReferenceResolver`), while the system tests deliberately do not.

The library never writes to the console: generation results are data (`GenerationResult`, `JobResult` and
`GenerationError` with a `GenerationErrorKind`), and problems with an input the caller loads directly are documented
exceptions. The system tests therefore assert on these values and exceptions rather than on console output, and one
scenario captures the console to prove that nothing is written to it. No mocking is used at the system boundary: the
real YAML parser, glob matcher and file system run against files created by the test.

The dictionarymark tool relies on this system for every dictionary capability; the tool's own system tests run the
compiled tool and are described in *DictionaryMark Verification Design*.

## Test Environment

- **Test framework**: xUnit v3 under the Microsoft Testing Platform, run by `dotnet test` from `build.ps1` and the CI
  pipeline. The CI writes one TRX file per test assembly, target framework and machine, named
  `{os}_{asm}_{tfm}_{arch}.trx` (for example `windows-latest_DemaConsulting.DictionaryMark.Core.Tests_net10.0_x64.trx`).
- **Operating systems**: Windows and Ubuntu, the platforms the library requirements name, plus macOS in the CI
  build matrix.
- **Runtimes**: .NET 10.0 and .NET 11.0; the test project targets `net10.0` and `net11.0`, so every test runs on both.
- **Temporary files**: every test that needs files creates a uniquely named folder with `TestDirectory` (or, in the
  Files tests, `FileTestDirectory`) and deletes it on disposal; no repository file is read.
- **Environment variables**: tests of `${VAR}` expansion set a uniquely named variable in the test process and remove
  it in a `finally` block. Test classes that change process state (environment variables, the console streams) run in
  the `Sequential` collection, which is not run in parallel.
- **External dependencies**: none. Network paths in the tests use the reserved `.invalid` host name and are refused
  before any connection is attempted.

## Acceptance Criteria

- All system tests in `DictionaryMarkCoreTests.cs` pass with zero failures on every operating system and target
  framework of the CI matrix.
- No system test may be skipped or marked as an expected failure.
- The system tests use only the public API of the library.
- Every system requirement is linked to at least one passing system test in the ReqStream trace matrix, and each
  platform requirement to passing system tests from TRX files of its platform or runtime (source filters
  `windows@`, `ubuntu@`, `net10.0@` and `net11.0@`).
- All subsystem and unit tests of the library pass, as described in their verification sections.

## Test Scenarios

**LoadDictionaries**: A simple glossary and a rich glossary (part of speech, variants and a hidden term) are loaded
with `YamlDictionaryLoader.Load` and merged. Loading a malformed glossary directly must throw a
`DictionaryFormatException` whose `FilePath` is the full path of the file and whose inner exception is the parser's
error, so the caller handles invalid content without depending on the YAML parser. This scenario is tested by
`DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading` and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**LoadDeprecated**: A deprecated-terms file (`bench mode: { use: Test Mode, where: Product A }`) is generated through
a job with `Kind = Deprecated` and `Format = Table`. The written table must contain the row
`| bench mode | Test Mode | Product A |` under the deprecated-terms headers. This scenario is tested by
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`.

**DetectConflicts**: `ConflictDetector.Detect` must report no conflict for two glossaries without a shared term, and a
job that reads two glossaries defining `API` differently must fail with one error of kind `Conflict` and return no
Markdown. This scenario is tested by `DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading` and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**FormatMarkdown**: The merged entries are formatted by `MarkdownFormatter.Format` as a table sorted alphabetically
under a level-2 `Glossary` heading; the output must equal the expected table exactly, with the hidden term omitted. A
glob job without an output file must return a bullet list of both matched glossaries. This scenario is tested by
`DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading` and
`DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown`.

**FormattingOptions**: The deprecated-terms table is generated with the headers `Avoid`, `Prefer` and `Seen in` and
the column widths `20,50,30`; the header row and a separator of 20, 50 and 30 dashes must appear. A terms table with
three column widths must be rejected by `TableJob.ForInputs` with an `ArgumentException` that says the table requires
exactly 2 values. This scenario is tested by `DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths` and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**Jobs**: A job whose relative glob `glossary/*.yaml` resolves against its base folder must return its Markdown with
`OutputWritten` false and create no file; a job with an output file in a folder that does not exist must create the
folder and write the file; a configuration file with two tables must run both jobs even though one fails; and a run
of a succeeding and a failing job must report both results. This scenario is tested by
`DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown`,
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`,
`DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob` and
`DictionaryMarkCore_Generate_FailuresAndSuccesses_WriteNothingToConsole`.

**ConfigFile**: A configuration file with two tables is loaded with `ConfigFile.Load` and turned into jobs with
`TableJob.FromConfigFile`; the relative paths of each table must resolve against the file's folder, and the job
labels must name the table (`table job 2 ('docs/secret.md')`). A configuration file with an unknown key must be
rejected with an `InvalidOperationException` whose message starts with `Config file '{path}': unknown key 'unknown'`.
This scenario is tested by `DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob` and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**ConfigPrecedence**: A configuration file whose defaults set `format: bullets`, `section: Defaults` and
`sort: alpha`, and whose table sets `section: Glossary` and `format: bullets`, is run with caller overrides that set
the table format. The written file must be an alphabetically sorted table under `# Glossary` with the built-in
`Term` and `Definition` headers, proving the order caller overrides, table, defaults, built-in defaults. This
scenario is tested by `DictionaryMarkCore_FromConfigFile_CallerOverrides_TakePrecedence`.

**ConfigEnvironmentRefused**: A table whose output folder is named by `${VAR}` (holding `secret-folder`) must be
expanded and written when the caller allows environment references, and must be refused by `ConfigFile.Load` with an
`InvalidOperationException` naming `key 'output'` when the caller disallows them. The refusal message must contain
neither the variable name nor its value, and no folder named by the value may exist afterwards. This scenario is
tested by `DictionaryMarkCore_ConfigFile_EnvironmentReferences_ExpandedOrRefusedWithoutLeak`.

**FileAccessPolicies**: A configuration file inside a repository folder has a table inside the folder and a table
that reads `../outside/secret.yaml`; it is run under `FileAccessPolicy.Combine(UnderRoots(repo), NoSymlinks)`, whose
name must be `roots+no-symlinks`. The inside table must be written and the outside table denied. A second
configuration is run under `UnderRoots(repo)` with a table that writes outside the folder, which must be denied. This
scenario is tested by `DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob` and
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**FileAccessJudged**: The judged input `../outside/secret.yaml` of a configuration table must be refused as
`FileAccessDenied` and its content never reaches the output. The details of the judgment (real path of the opened
file, judgment before lookup, bytes parsed as judged, 16 MiB limit) are proven by the Dictionary and Files subsystem
scenarios that this requirement lists as children. This scenario is tested by
`DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob`.

**FileAccessOutputs**: A table whose output `../outside/out/terms.md` lies outside the allowed folder must fail with
`FileAccessDenied`, and neither the file nor the `outside` folder may exist afterwards. This scenario is tested by
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**FileAccessNeverList**: A table whose input pattern names the network share
`//dictionarymark-test.invalid/share/*.yaml` must fail with `InvalidPattern` before anything is listed and write no
output. This scenario is tested by
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**FileAccessDenial**: The denied table must report one error of kind `FileAccessDenied` with the job label, while the
other tables still run and write their output; the run must report `Succeeded` false and the run-level summary
`Error: 1 of 2 table jobs failed.` of kind `JobsFailed`. This scenario is tested by
`DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob` and
`DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated`.

**WrittenPathMessages**: The denial message of the outside table must name `'../outside/secret.yaml'` as written,
must not contain the full path of the repository folder, and must keep the job label. This scenario is tested by
`DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob`.

**ResultsNotConsole**: With the console output and error streams captured, a run of a succeeding job and a job whose
input is missing must leave both streams empty while the results report the success and an `InputNotFound` error.
Problems the caller loads directly (a malformed glossary, an invalid configuration file, a column-width mismatch)
must be thrown, while the same kind of problem inside generation (a malformed glossary, a conflict) must be returned
as an error of kind `InvalidDictionary` or `Conflict`. This scenario is tested by
`DictionaryMarkCore_Generate_FailuresAndSuccesses_WriteNothingToConsole` and
`DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator`.

**PathResolution**: `PathResolver.ResolvePath("repo/../${VAR}/terms.md", base, "output path")` must return the
normalized full path below the base folder with the variable expanded, `ResolveExistingDirectory("repo", base, ...)`
must return the full path of the existing folder, and `ContainsEnvironmentReference` must detect the reference. An
undefined variable must be reported as an `InvalidOperationException` with exactly the message
`Environment variable '{name}' referenced by output path '{path}' is not defined.` This scenario is tested by
`DictionaryMarkCore_PathResolver_ResolvesAgainstBaseDirectory` and
`DictionaryMarkCore_PathResolver_UndefinedVariable_Throws`.

**CrossPlatform**: This requirement is satisfied by its four platform children below; it has no test of its own.

**PlatformWindows**: The system tests `DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading`,
`DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown`,
`DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths`,
`DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob` and
`DictionaryMarkCore_PathResolver_ResolvesAgainstBaseDirectory` must pass in a TRX file of a Windows machine (source
filter `windows@`).

**PlatformUbuntu**: The same five system tests must pass in a TRX file of an Ubuntu machine (source filter
`ubuntu@`).

**PlatformDotNet10**: The same five system tests must pass in a TRX file of the `net10.0` target framework (source
filter `net10.0@`).

**PlatformDotNet11**: The same five system tests must pass in a TRX file of the `net11.0` target framework (source
filter `net11.0@`).
