## Utilities

### Verification Approach

The Utilities subsystem of the library is verified through integration tests in `UtilitiesSubsystemTests.cs` of the
library test project that exercise `GlobMatcher` and `PathResolver` together, using real file-system fixtures created
via the tool's `TemporaryDirectory` (compiled into the library tests). Individual units are additionally covered by
unit-level tests in `GlobMatcherTests.cs` and `PathResolverTests.cs`. No mocking is applied at the subsystem boundary;
all units execute their real logic against the actual file system and the `Microsoft.Extensions.FileSystemGlobbing`
library.

### Test Environment

N/A - standard test environment. Tests use `TemporaryDirectory` to create real file-system
fixtures for glob pattern matching and path resolution scenarios; all fixtures are cleaned up
automatically after each test.

### Acceptance Criteria

- All integration tests in `UtilitiesSubsystemTests.cs` pass with zero failures.
- All subsystem requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures.

### Test Scenarios

**UtilitiesSubsystem_GlobMatcher_ResolvesFiles**: `GlobMatcher.GetFiles` is called with an
absolute wildcard pattern such as `{tempDir}/*.yaml` that matches one or more temporary files
created in a temporary directory. The returned list must contain the expected file paths with no
exception thrown, confirming glob pattern resolution operates correctly against a real file
system.
This scenario is tested by `UtilitiesSubsystem_GlobMatcher_ResolvesFiles`.

**UtilitiesSubsystem_PathResolution_ParentSegments_ResolvesFiles**: `GlobMatcher.Resolve` is called with
`sub/../../shared/*.yaml` and `PathResolver.ResolvePath` with `../out/terms.md`, both relative to a
`config` directory. The glob must find the shared dictionary and the output path must be the normalized
sibling path, confirming that the two units resolve `..` consistently.
This scenario is tested by `UtilitiesSubsystem_PathResolution_ParentSegments_ResolvesFiles`.

**UtilitiesSubsystem_PathResolution_RootDirectoryWithParentSegments_ResolvesFiles**:
`PathResolver.ResolveExistingDirectory("a/../b", tmp)` must return the normalized `b` directory, and
`GlobMatcher.Resolve(["../c/*.yaml"], root)` must then find the dictionary in `c`, confirming that a
root directory with `..` serves as the base for globs that also contain `..`.
This scenario is tested by
`UtilitiesSubsystem_PathResolution_RootDirectoryWithParentSegments_ResolvesFiles`.
