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
- `test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileFixtureSupport.cs`: `FileTestDirectory` (a temporary folder
  that writes text and byte files), `EndlessStream` (a readable stream of spaces that never ends and counts the bytes
  read, for the size-limit scenarios), `CountingStream` (a readable stream of a given length that does not report its
  length and counts the bytes read, for the bounded-read boundary scenarios) and `FileLinkSupport` (creates directory
  and file links, falling back to a junction on Windows when a symbolic link needs a privilege).
- `test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileTestSupport.cs`: operating-system helpers for the Files tests
  (execute-only folders, named pipes, short and volume paths on Windows, creating a directory link or skipping with the
  reason when the host cannot, removing a directory link, canonical path comparison), the shared skip reasons
  (`WindowsOnly`, `UnixOnly`, `PermissionsNotEnforced`) used by the bounded platform and capability skips, and the test
  policies `RecordingPolicy` and `AnchoredPolicy`, which derive from the closed `FileAccessPolicy` through the library's
  `InternalsVisibleTo` grant to record what the resolver asks.
- `test/DemaConsulting.DictionaryMark.Core.Tests/AssemblyInfo.cs`: defines the `Sequential` test collection with
  parallel execution disabled, so test classes that share process state (environment variables, the console streams,
  the working directory) never run at the same time.

Their correctness is demonstrated transitively: every library test that uses them and correctly asserts on the files,
links, streams or policy requests it set up proves that the helper did its part. No dedicated tests exist for them.

### Test Environment

N/A - the test support is test-only infrastructure.

### Acceptance Criteria

N/A - the test support is test-only infrastructure and carries no independent verification requirements. Its
reliability is demonstrated by the passing system, subsystem and unit tests of the library that depend on it.

### Test Scenarios

N/A - the test support is test-only infrastructure. All scenarios that use it are defined in the system, subsystem
and unit verification sections of the DictionaryMarkCore library.
