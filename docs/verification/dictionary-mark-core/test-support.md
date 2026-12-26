## Test Support

### Verification Approach

N/A - the test support of the library tests is test-only infrastructure, not a production software unit under
verification. It consists of:

- `test/DemaConsulting.DictionaryMark.Core.Tests/TestSupport/TestDirectory.cs`: `TestDirectory` creates a uniquely
  named folder (under the working directory or a given base folder), gives paths of files inside it while creating
  their parent folders and refusing any path that would leave it, and deletes the folder with everything in it on
  disposal. It mirrors the tool's `TemporaryDirectory` unit, which stays in the tool, so the library tests do not
  depend on the tool. Its `WriteCaseDistinctFilesOrSkip` writes two files whose names differ only in letter case and
  skips the calling test, with its reason, on Windows and macOS (whose host rule treats the names as one file) and
  wherever the folder is observed to be case-insensitive; it changes no file-system setting.
- `test/DemaConsulting.DictionaryMark.Core.Tests/TestSupport/TestScopes.cs`: `TestScopes` gives the FileScope
  `ScopeOptions` the tests pass to the generator and to `JobFileAccess`: `Any` (the follow mode without roots, only the
  never-list refusals apply), `Within(roots)` and `Block(roots)` (the two contained link modes over the given roots),
  each with the current directory as base folder.
- `test/DemaConsulting.DictionaryMark.Core.Tests/TestSupport/FileFixtureSupport.cs`: `FileLinkSupport` creates
  directory and file links, falling back to a junction on Windows (made with `mklink /J`) when a symbolic link needs a
  privilege.
- `test/DemaConsulting.DictionaryMark.Core.Tests/TestSupport/FileTestSupport.cs`: `FileTestSupport` gives the
  operating-system fixtures of the file-access tests (execute-only folders and restoring owner access on Linux and
  macOS, named pipes made with `mkfifo`, creating a directory or file link or skipping with the reason when the host
  cannot, removing a directory link) and the shared skip reasons (`WindowsOnly`, `UnixOnly`, `PermissionsNotEnforced`)
  used by the bounded platform and capability skips.
- FileScope's `ScratchDirectory` (from the runtime OTS package, not a local helper): the tests that need a hard link
  create their fixture in a `ScratchDirectory` with `TryCreateLink(LinkKind.HardLink, ...)`, skipping with the reason
  where the file system cannot hold one; the folder is removed, links included, on disposal.
- `test/DemaConsulting.DictionaryMark.Core.Tests/TestSupport/NoCommandLineTextRule.cs`: `NoCommandLineTextRule` is the
  HelpCards card rule that reports a library card whose title, summary, body, example descriptions or example contents
  name the `dictionarymark` tool or a command-line option, and every command example of a library card; `CheckLibrary`
  applies it to every card of the library catalog. The scenario `DictionaryMarkHelp_Cards_ContainNoCommandLineText`
  also checks that its patterns find the tool name and an option and do not match the product name or a table rule.
- `test/DemaConsulting.DictionaryMark.Core.Tests/AssemblyInfo.cs`: defines the `Sequential` test collection with
  parallel execution disabled, so test classes that share process state (environment variables, the console streams,
  the working directory) never run at the same time.

Their correctness is demonstrated transitively: every library test that uses them and correctly asserts on the files,
links and scope decisions it set up proves that the helper did its part. No dedicated tests exist for them.

### Test Environment

N/A - the test support is test-only infrastructure.

### Acceptance Criteria

N/A - the test support is test-only infrastructure and carries no independent verification requirements. Its
reliability is demonstrated by the passing system, subsystem and unit tests of the library that depend on it.

### Test Scenarios

N/A - the test support is test-only infrastructure. All scenarios that use it are defined in the system, subsystem
and unit verification sections of the DictionaryMarkCore library.
