### Validation

![SelfTest Subsystem Structure](SelfTestView.svg)

#### Purpose

`Validation.Run` prints a system information header, executes sixteen fixed in-process self-tests,
prints a pass/fail summary, and optionally writes results to a TRX or JUnit XML file. Each test
runs the real `Program` logic in a temporary folder with its own silent inner context. The version and help
tests capture the inner output in a log file; the generation tests read the Markdown output files they
asked for; the conflict test checks the exit code; and the file-access tests check their output files and the
log files of their inner runs. The outer context passed to `Run` receives the progress lines and the summary,
and writes them to a log file only when the user configured one with `--log`. `Validation` is an internal
static class with no instance state.

#### Data Model

N/A - static class with no instance state.

#### Key Methods

**Run**: Entry point. Prints the validation header, runs each self-test, prints a summary, and
optionally writes a results file.

- *Parameters*: `Context context` — provides output channels and the optional results file path.
- *Returns*: `void`.
- *Preconditions*: `context` is non-null.
- *Postconditions*: All sixteen tests executed; summary printed; results file written if
  `context.ResultsFile` is set; `context.WriteError` called for each failed test.

Throws `ArgumentNullException` when `context` is null.

**PrintValidationHeader** *(private)*: Writes a Markdown table of system information (tool
version, machine name, OS, .NET runtime, timestamp) to `context`. The rows are collected first;
the name column is as wide as its longest entry (at least 19 characters) and the value column as
wide as its longest value (at least 50 characters), and the header, separator, and every row are
padded to those two widths, so every line of the table has the same width.

- *Parameters*: `Context context` — output channel.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: System info table written to context output.

**RunVersionTest** *(private)*: Runs `Program.Run` with `["--silent", "--log", logFile,
"--version"]`, verifies the log contains a version string matching `\d+\.\d+\.\d+`, and records
the outcome in `testResults`.

- *Parameters*: `Context context` — outer context for error reporting; `TestResults testResults`
  — accumulator for test outcomes.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added to `testResults`.

**RunHelpTest** *(private)*: Runs `Program.Run` with `["--silent", "--log", logFile, "--help"]`,
verifies the log contains `"Usage:"` and `"Options:"`, and records the outcome.

- *Parameters*: `Context context` — outer context; `TestResults testResults` — accumulator.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunBulletGenerationTest** *(private)*: Writes a temporary YAML file, runs `Program.Run` with
`--format bullets`, and verifies the output file contains the expected bold-term bullet entries.

- *Parameters*: `Context context` — outer context; `TestResults testResults` — accumulator.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunTableGenerationTest** *(private)*: Writes a temporary YAML file, runs `Program.Run` with
`--format table`, and verifies the output file contains the expected table header row and entry
row.

- *Parameters*: `Context context` — outer context; `TestResults testResults` — accumulator.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunCustomHeadersTest** *(private)*: Writes a temporary YAML file, runs `Program.Run` with
`--format table --term-header Abbreviation --def-header Meaning`, and verifies the output
contains the custom header text.

- *Parameters*: `Context context` — outer context; `TestResults testResults` — accumulator.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunConflictDetectionTest** *(private)*: Writes two YAML files with the same term but different
definitions, runs `Program.Run`, and verifies the exit code is non-zero (conflict detected).

- *Parameters*: `Context context` — outer context; `TestResults testResults` — accumulator.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunHiddenEntryTest** *(private)*: Generates output from a glossary with a `visible: false` entry
and verifies the entry is omitted while visible entries remain.

- *Parameters*: `Context context`; `TestResults testResults`.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunDeprecatedTableTest** *(private)*: Generates a deprecated-terms table with `--kind deprecated`
and verifies the `Not used`/`Use instead` columns and rows.

- *Parameters*: `Context context`; `TestResults testResults`.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunColumnWidthsTest** *(private)* (`DictionaryMark_ColumnWidths`): Generates a table with
`--format table --column-widths 25,75` and verifies the separator row has exactly 25 and 75 dashes
and the entry row is present.

- *Parameters*: `Context context`; `TestResults testResults`.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunConfigTablesTest** *(private)* (`DictionaryMark_ConfigTables`): Writes a dictionary in
`shared/`, and in `config/` a configuration file with a top-level `format: table` and two jobs that
read `../shared/*.yaml` and `../shared/terms.yaml` and write `../out/table.md` and
`../out/bullets.md` (the second job overrides `format: bullets`). The `out/` directory is not
created beforehand. Runs `Program.Run` with `--config` and verifies both outputs exist with the
table and bullet content. This exercises configuration loading, the formatting precedence,
config-relative `..` path resolution and output directory creation on each deployment platform.

- *Parameters*: `Context context`; `TestResults testResults`.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**RunFileAccessRootsTest** *(private)* (`DictionaryMark_FileAccessRoots`): Writes a dictionary and a configuration
file in `config/` with two jobs that read `terms.yaml`: the first writes `inside.md` (inside the folder), the second
writes `../out/table.md` (outside it). Runs `Program.Run` with `--log`, `--config` and `--allow-root config` and
verifies that the exit code is 1, `config/inside.md` holds the bullet entry (a positive control proving the allowed
folder is not simply refusing everything, which matters where the temporary folder is reached through a link, as on
macOS), neither `out/table.md` nor the `out` folder exists, and the log contains `file-access-denied`. This exercises
the file-access confinement of configuration-table outputs on each deployment platform.

- *Parameters*: `Context context`; `TestResults testResults`.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: One `TestResult` added.

**CheckFileAccessGlob** *(private)* (`DictionaryMark_FileAccessGlob`): Writes dictionaries in `config/terms/`
(`a/alpha-1.yaml`, `b/beta-2.yaml`, `b/deep/gamma-1.yaml`, `zeta.yaml`, and `b/delta-9.yaml` and `b/epsilon-1.txt`
that the patterns must not select) and one in `outside/`, and a configuration file with `sort: file` and four jobs:
`["terms/**/*-[12].YAML", "terms/Z?TA.yaml"]` (wildcard segments in another letter case than the files),
`terms/*.none` (selects nothing), `terms/a**/x.yaml` (a `**` that is not a whole segment) and `../outside/*.yaml`
(starts outside the allowed folder). Runs the tool with `--log`, `--config` and `--allow-root config` and verifies the
exit code is 1, the first output holds exactly the Alpha, Beta, Gamma and Zeta bullets in that order (the ordinal order
of the relative paths), the log holds the no-match error, the invalid-pattern error and the `file-access-denied` denial
of `'../outside'`, and the three failed jobs wrote nothing.

- *Returns*: `string?` — `null` when every check passed; otherwise the failed checks.

**CheckFileAccessRefusals** *(private)* (`DictionaryMark_FileAccessRefusals`): Writes `config/terms.yaml`, a folder
`config/folder` and `outside/secret.yaml`, and a configuration file whose jobs read `terms.yaml` (a positive control),
`../outside/secret.yaml`, `folder`, `missing.yaml` and `//dictionarymark-test.invalid/share/*.yaml`. Runs the tool with
`--allow-root config` and verifies the exit code is 1, the control output holds its bullet, the log holds the
`file-access-denied` denial of the outside file, `is not a regular file` for the folder, `was not found` for the
missing file and `network paths are not permitted` for the network pattern, and the failed jobs wrote nothing.

- *Returns*: `string?` — `null` when every check passed; otherwise the failed checks.

**CheckFileAccessLinks** *(private)* (`DictionaryMark_FileAccessLinks`): In a FileScope `ScratchDirectory`, writes
`config/real/inside.yaml` and `outside/far.yaml` and creates folder links (a junction on Windows, which needs no
privilege; a symbolic link elsewhere): `config/in-link` and `config/walk/in` to `config/real`, `config/real/loop` back
to `config/real` (a link loop), and `config/out-link` and `config/walk-out/out` to `outside`. Runs the tool three
times: in the roots mode (`--allow-root config`), it verifies that `in-link/inside.yaml` is read, `out-link/far.yaml`
is denied, `walk/**/*.yaml` yields the Alpha entry exactly once (entering the link, and the loop not repeating a
folder), and `walk-out/**/*.yaml` is denied naming `'walk-out/out'`; in the no-symlinks mode, that
`in-link/inside.yaml` is denied as reached through a symbolic link or junction; and in the default mode, that
`out-link/far.yaml` is read.

- *Returns*: `string?` — `null` when every check passed; otherwise the failed checks.

**CheckFileAccessHardLinks** *(private)* (`DictionaryMark_FileAccessHardLinks`): In a `ScratchDirectory`, writes
`config/terms.yaml` and `config/out/keep.md` and creates the hard links `config/alias.yaml` (to `terms.yaml`) and
`config/out/linked.md` (to `keep.md`). Runs the tool in the roots mode, verifying that `alias.yaml` is denied because
it has more than one hard link and nothing is written, and in the default mode with `out/linked.md` as output,
verifying that `alias.yaml` is read, `linked.md` holds the new bullet and `keep.md` still holds `kept`.

- *Returns*: `string?` — `null` when every check passed; otherwise the failed checks.

**CheckAtomicOutput** *(private)* (`DictionaryMark_AtomicOutput`): Runs the tool twice with `--allow-root config` on a
job that writes `out/a/b/terms.md` (the folders do not exist), changing the dictionary between the runs, and verifies
that the first run creates the folders and the output, the second replaces the output with the new content, and the
output folder holds no other entry (no temporary file is left).

- *Returns*: `string?` — `null` when every check passed; otherwise the failed checks.

**RunCheckedTest** *(private)*: Runs one check, records `Passed` when it returns `null` and `Failed` with the
returned text otherwise, records an exception as `Failed` through `HandleTestException`, and adds the timed
`TestResult` to `testResults`.

- *Parameters*: `Context context`; `TestResults testResults`; `string testName`; `Func<string?> check`.
- *Returns*: `void`.
- *Postconditions*: One `TestResult` added.

**RunTool** *(private)*: Creates an inner `Context` from the arguments, runs `Program.Run` with it and returns its
exit code. A usage error whose cause is FileScope's `PathAccessException` with the `NetworkRefused` fault (an allowed
folder, here the temporary folder, that is not on a file system known to be local) is rethrown as an
`InvalidOperationException` that adds the advice to place the temporary folder on a local file system (in a
container, `TMPDIR` on a bind-mounted volume or a tmpfs), so the failed self-test says why.

- *Parameters*: `string[] args`.
- *Returns*: `int` — the exit code of the inner run.

**WriteResultsFile** *(private)*: Serializes `testResults` to the path in `context.ResultsFile`.
Supports `.trx` (TRX format) and `.xml` (JUnit format). Calls `context.WriteError` for
unsupported extensions. Calls `PathHelpers.CreateParentDirectory` before writing, so the folder
of the results file is created when it does not exist.

- *Parameters*: `Context context` — provides `ResultsFile` path and error channel;
  `TestResults testResults` — results to serialize.
- *Returns*: `void`.
- *Preconditions*: `context.ResultsFile` is non-null.
- *Postconditions*: Results file written, or error reported for unsupported extension.

#### Error Handling

- `ArgumentNullException` — `Run` throws when `context` is null; the caller (`Program.Run`) must
  supply a valid context.
- Test failures — each private test method (and `RunCheckedTest` for the file-access checks) catches all exceptions
  internally, records them as `Failed` outcomes, and calls `context.WriteError`. No exception propagates out of
  individual test methods.
- A temporary folder that is not on a file system known to be local (for example `/tmp` on a container's overlay file
  system) makes the self-tests that use `--allow-root` fail; `RunTool` adds the advice to set `TMPDIR` (`TEMP` on
  Windows) to a local folder to the recorded failure.
- Unsupported results file extension — `WriteResultsFile` calls `context.WriteError` (setting
  exit code to 1) rather than throwing.
- Serialization errors from `TrxSerializer` or `JUnitSerializer`, and a results folder or file
  that cannot be created or written (`IOException`, `UnauthorizedAccessException`, or a malformed
  path's `ArgumentException` or `NotSupportedException`) — caught within
  `WriteResultsFile` by a top-level `catch (Exception)` handler; `context.WriteError` is called
  with the error message, setting the exit code to 1. No exception propagates to `Program.Main`.

#### Dependencies

- **Context** — CLI subsystem; provides output channels (`WriteLine`, `WriteError`) and
  `ResultsFile` path.
- **Program** — Program unit; `Program.Run` is invoked by each test method to exercise the full
  tool path.
- **TemporaryDirectory** — Utilities subsystem; creates temp folders and resolves safe self-test
  file paths.
- **PathHelpers** — Utilities subsystem; `CreateParentDirectory` creates the folder of the results
  file.
- **DemaConsulting.FileScope** — OTS package; `ScratchDirectory` and `LinkKind` create the folder links and hard
  links of the link self-tests without elevated rights, and `PathAccessException` with `PathFault.NetworkRefused`
  identifies a temporary folder that is not on a local file system.
- **DemaConsulting.TestResults** — OTS package; `TestResults` and `TestResult` types accumulate
  self-test outcomes; `TrxSerializer` and `JUnitSerializer` serialize results.

#### Callers

- **Program.Run** — calls `Validation.Run(context)` when `context.Validate` is `true`. This is
  the sole production caller. `Validation.Run` itself calls `Program.Run` internally during each
  self-test, making `Program` and `Validation` mutually recursive at test time.
