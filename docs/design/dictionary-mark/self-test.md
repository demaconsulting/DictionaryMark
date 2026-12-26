## SelfTest

![SelfTest Subsystem Structure](SelfTestView.svg)

### Overview

The SelfTest subsystem provides self-validation functionality for DictionaryMark. It enables the
tool to verify its own correct operation in the deployment environment, which is a requirement for
tool qualification in regulated environments. The subsystem contains one unit, `Validation`, which
implements the `--validate` CLI behavior. It runs a fixed suite of eighteen in-process self-tests,
collects results into a `TestResults` object, optionally serializes results to a file, and reports
pass/fail counts. `Validation` has no persistent state and is safe to call multiple times in the
same process.

### Interfaces

**Validation.Run**: Static entry point for the self-validation suite.

- *Type*: Internal in-process entry point (the `Validation` class is internal to the tool assembly)
- *Role*: Provider — `Program.Run` invokes this when `--validate` is set
- *Contract*: `Validation.Run(Context context)` runs all eighteen self-tests, prints a summary, and
  optionally writes a results file. Calls `context.WriteError` for each failed test, setting
  `context.ExitCode` to 1.
- *Constraints*: `context` must be non-null; throws `ArgumentNullException` otherwise.

**Context**: Output and results file path from the Cli subsystem.

- *Type*: Internal in-process interface (the `Context` class is internal to the tool assembly)
- *Role*: Consumer — `Validation` calls `context.WriteLine`, `context.WriteError`, and reads
  `context.ResultsFile`
- *Contract*: `WriteLine(string)`, `WriteError(string)`, `ResultsFile` property (string? path to
  results file).
- *Constraints*: N/A

**Program.Run**: Full tool execution entry point from the Program unit.

- *Type*: Internal in-process entry point (the `Program` class is internal to the tool assembly)
- *Role*: Consumer — every self-test except `DictionaryMark_ResultsFormats` calls `Program.Run` with a crafted
  context to exercise the full tool path
- *Contract*: `Program.Run(Context context)` executes the tool with the supplied context.
- *Constraints*: N/A

**TemporaryDirectory**: Disposable temporary directory helper from the Utilities subsystem.

- *Type*: Internal in-process interface (the `TemporaryDirectory` class is internal to the tool assembly)
- *Role*: Consumer — each self-test that writes files creates a `TemporaryDirectory` for isolated working files,
  except the link self-tests, which use FileScope's `ScratchDirectory`; `DictionaryMark_ResultsFormats` writes no
  files and uses no folder
- *Contract*: Constructor creates a temp directory; `GetFilePath(string)` returns safe paths
  inside it; `Dispose()` cleans up.
- *Constraints*: Must be used in a `using` block to ensure cleanup.
- *Traceability*: The temporary-folder requirement belongs to the Utilities subsystem
  (`DictionaryMark-Utilities-TempDirectory`), which the self-validation system requirement
  (`DictionaryMark-System-Validate`) lists as a child next to the SelfTest subsystem requirement. The
  SelfTest subsystem depends on it but does not own it.

**DemaConsulting.FileScope**: OTS confined file access package.

- *Type*: In-process .NET public API (NuGet package, reached through the DictionaryMarkCore library)
- *Role*: Consumer — the link self-tests create their folder links (a junction on Windows, a symbolic link elsewhere)
  and hard links with `ScratchDirectory.TryCreateLink`, which needs no elevated rights, in a `ScratchDirectory` that
  removes links without following them; `Validation` also recognizes FileScope's `PathAccessException` with the
  `NetworkRefused` fault to explain a temporary folder that is not on a local file system
- *Contract*: `ScratchDirectory`, `LinkKind`, `PathAccessException`, `PathFault` APIs.
- *Constraints*: See *DemaConsulting.FileScope Integration Design*. The file-access self-tests are the verification
  evidence of the FileScope OTS requirements, so self-validation needs a temporary folder on a local file system.

**DemaConsulting.TestResults**: OTS test result collection and serialization package.

- *Type*: In-process .NET public API (NuGet package)
- *Role*: Consumer — used to collect self-test outcomes and serialize to TRX or JUnit XML
- *Contract*: `TestResults`, `TestResult`, `TrxSerializer`, `JUnitSerializer` APIs.
- *Constraints*: See *DemaConsulting.TestResults Integration Design*.

### Design

`Validation.Run` creates a `TestResults` collection, then runs eighteen self-tests
sequentially: the private test methods `RunVersionTest`, `RunHelpTest`, `RunBulletGenerationTest`,
`RunTableGenerationTest`, `RunCustomHeadersTest`, `RunConflictDetectionTest`,
`RunHiddenEntryTest`, `RunDeprecatedTableTest`, `RunColumnWidthsTest`, `RunConfigTablesTest` and
`RunFileAccessRootsTest`, followed by the file-access checks `CheckFileAccessGlob`, `CheckFileAccessRefusals`,
`CheckFileAccessLinks`, `CheckFileAccessHardLinks` and `CheckAtomicOutput`, and the checks `CheckYamlParsing` and
`CheckResultsFormats`, each run through `RunCheckedTest`. The file-access checks drive real table jobs through
DemaConsulting.FileScope, `CheckYamlParsing` drives them through YamlDotNet, and `CheckResultsFormats` serializes a
sample of results through DemaConsulting.TestResults; they are the verification evidence of the OTS requirements of
these packages.
Each test method except `CheckResultsFormats`:

1. Creates a `TemporaryDirectory` scoped to the test (the link checks `CheckFileAccessLinks` and
   `CheckFileAccessHardLinks` use FileScope's `ScratchDirectory` instead, which removes links without following them).
2. Constructs a string-array argument list (and, for `RunConfigTablesTest`, `RunFileAccessRootsTest`, the
   file-access checks and `CheckYamlParsing`, a configuration file) and an in-memory `Context` (with `--silent`).
3. Calls `Program.Run(context)` to exercise the tool, directly or through the `RunTool` helper, one or more times.
4. Asserts expected output or exit-code behavior; records a `Passed` or `Failed` `TestResult` (the checks run
   through `RunCheckedTest` return the failed assertions, and `RunCheckedTest` records the outcome).

`CheckResultsFormats` uses no folder and does not call `Program.Run`: it builds an in-memory sample of one passed and
one failed result, serializes it to TRX and to JUnit XML in memory, and asserts the content of both documents.

After all tests complete, `Validation.Run` prints pass/fail totals, calls `context.WriteError`
for each failure, and writes the results file if `context.ResultsFile` is set (format inferred
from extension: `.trx` for TRX, `.xml` for JUnit XML).
