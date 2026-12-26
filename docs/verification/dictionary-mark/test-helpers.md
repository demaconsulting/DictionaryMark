## TestHelpers

### Verification Approach

N/A - `TestHelpers` is test-only infrastructure, not a production software unit under
verification. The `Runner` class in `test/DemaConsulting.DictionaryMark.Tests/Helpers/Runner.cs`
provides a shared helper that launches DictionaryMark as an external operating-system process and
returns the exit code. It exposes two overloads: one that captures stdout and stderr as separate
strings, and a convenience overload that concatenates them (stdout before stderr) into a single
string. A third method, `RunInDirectory`, starts the process in a given working directory and
returns the concatenated output; it has a distinct name so string arguments cannot bind to the
wrong overload, and it lets tests of working-directory-relative paths run without changing the
working directory of the test process. Its correctness is demonstrated transitively: every
integration test that calls `Runner.Run` or `Runner.RunInDirectory`
and correctly asserts on process output or exit code implicitly proves that `Runner` launched the
process, drained both output streams without deadlock, and returned the exit code faithfully. No
dedicated tests exist for `Runner` itself.

The `LinkSupport` class in `test/DemaConsulting.DictionaryMark.Tests/Helpers/LinkSupport.cs` creates a directory link
for the integration test that checks that an input reached through a link is denied under `--file-access
no-symlinks`: it creates a symbolic link, or on Windows a junction when a symbolic link needs a privilege, and skips
the test with the reason when the host can create neither. The tool tests see only the public API of the
DictionaryMarkCore library, so they keep this small copy of the link helper of the library tests. Its correctness is
demonstrated transitively by that integration test, which observes the denial of the linked input; no dedicated tests
exist for it.

### Test Environment

N/A - `TestHelpers` is test-only infrastructure.

### Acceptance Criteria

N/A - `TestHelpers` is test-only infrastructure and carries no independent verification
requirements. Its reliability is demonstrated by the passing integration tests in
`IntegrationTests.cs` that depend on it.

### Test Scenarios

N/A - `TestHelpers` is test-only infrastructure. All scenarios that exercise the tool via
`Runner` are defined in `IntegrationTests.cs` under the system-level verification.
