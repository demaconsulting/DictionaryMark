## Paths

### Verification Approach

The Paths subsystem is verified through integration tests in `PathsSubsystemTests.cs` that exercise `PathResolver`
and `GlobMatcher` together: the paths and glob patterns a user wrote are resolved against a base directory, with `..`
segments and `${VAR}` references, and matched against real files. `PathResolver` is public API of the library, used
by callers such as the dictionarymark tool to resolve a root folder or a configuration file path; `GlobMatcher` is
internal and is reached through the library's `InternalsVisibleTo` grant to its test project. No mocking is applied at
the subsystem boundary: both units run their real logic against the real file system and the
`Microsoft.Extensions.FileSystemGlobbing` library.

The public path-resolution behavior is additionally verified through the public API alone by the system scenario
**PathResolution** (see *DictionaryMarkCore Verification Design*), and each unit by its unit tests in
`GlobMatcherTests.cs` and `PathResolverTests.cs`.

### Test Environment

Tests use `TestDirectory` to create real file-system fixtures that are cleaned up automatically. The test of `${VAR}`
expansion sets a uniquely named environment variable and removes it in a `finally` block; the test class runs in the
`Sequential` collection.

### Acceptance Criteria

- All integration tests in `PathsSubsystemTests.cs` pass with zero failures.
- All subsystem requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures; the subsystem tests have no platform or capability skip.

### Test Scenarios

**PathsSubsystem_FileMatching_LiteralAndGlob_ResolvedAgainstBaseDirectory**: Strict resolution
(`GlobMatcher.Resolve`) of the literal `main.yaml` and the glob `glossary/*.yaml` against a `base` folder must return
the full paths of the literal file and both matched files, rooted at the base folder and in sorted order. This
scenario is tested by `PathsSubsystem_FileMatching_LiteralAndGlob_ResolvedAgainstBaseDirectory`.

**PathsSubsystem_FileMatching_DuplicatesAndOrder_SortedAndDeduplicated**: Strict resolution of the patterns
`gamma.yaml`, `*.yaml`, `alpha.yaml` and `./gamma.yaml`, which name three files out of order and two of them more than
once, must return each file once in case-insensitive order (`alpha.yaml`, `Beta.yaml`, `gamma.yaml`). This scenario
is tested by `PathsSubsystem_FileMatching_DuplicatesAndOrder_SortedAndDeduplicated`.

**PathsSubsystem_FileMatching_UnmatchedPattern_FailsNamingThePattern**: Strict resolution must fail with an
`InvalidOperationException` for a glob that matches nothing, with exactly the message
`Input pattern 'glossary/*.json' matched no files.` (the pattern as written, even though another pattern of the same
call matched), and for a literal file that does not exist, with exactly `Input file '{full path}' was not found.`
This scenario is tested by `PathsSubsystem_FileMatching_UnmatchedPattern_FailsNamingThePattern`.

**PathsSubsystem_GlobMatcher_ResolvesFiles**: `GlobMatcher.GetFiles` (not strict) is called with an absolute wildcard
pattern `{tempDir}/*.yaml` that matches a file created in a temporary directory. The returned list must contain the
file, confirming glob pattern resolution operates correctly against a real file system. This scenario is tested by
`PathsSubsystem_GlobMatcher_ResolvesFiles`.

**PathsSubsystem_PathResolution_ParentSegments_ResolvesFiles**: `GlobMatcher.Resolve` is called with
`sub/../../shared/*.yaml` and `PathResolver.ResolvePath` with `../out/terms.md`, both relative to a `config`
directory. The glob must find the shared dictionary and the output path must be the normalized sibling path,
confirming that the two units resolve `..` consistently. This scenario is tested by
`PathsSubsystem_PathResolution_ParentSegments_ResolvesFiles`.

**PathsSubsystem_PathResolution_RootDirectoryWithParentSegments_ResolvesFiles**:
`PathResolver.ResolveExistingDirectory("a/../b", tmp, ...)` must return the normalized `b` directory, and
`GlobMatcher.Resolve(["../c/*.yaml"], root)` must then find the dictionary in `c`, confirming that a root directory
with `..` serves as the base for globs that also contain `..`. This scenario is tested by
`PathsSubsystem_PathResolution_RootDirectoryWithParentSegments_ResolvesFiles`.

**PathsSubsystem_EnvironmentVariables_DetectedThenExpandedForMatching**: The pattern `${VAR}/*.yaml` must be detected
by `PathResolver.ContainsEnvironmentReference` (the check a caller makes before trusting the text), and the same
pattern, once trusted,
must be expanded by `GlobMatcher.Resolve` to the folder named by the variable and find the dictionary in it. This
scenario is tested by `PathsSubsystem_EnvironmentVariables_DetectedThenExpandedForMatching`.
