## Paths

### Verification Approach

The Paths subsystem is verified through integration tests in `PathsSubsystemTests.cs` that exercise the public
members of `PathResolver` together, as a caller uses them: the paths a user wrote are resolved against a base
directory, with `..` segments and `${VAR}` references, directories are resolved as text or with an existence check,
and the path forms that FileScope's `FsPath.Resolve` refuses are reported. `PathResolver` is public API of the
library, used by callers such as the dictionarymark tool to resolve a root folder or a configuration file path. No
mocking is applied at the subsystem boundary: the unit runs its real logic, including FileScope's `FsPath.Resolve`,
against the real file system. Matching glob patterns against files is not part of this subsystem; it is done through
FileScope by the Dictionary subsystem's `JobFileAccess` and verified there (see *JobFileAccess Verification*).

The public path-resolution behavior is additionally verified through the public API alone by the system scenario
**PathResolution** (see *DictionaryMarkCore Verification Design*), and the unit by its unit tests in
`PathResolverTests.cs`.

### Test Environment

Tests use `TestDirectory` to create real file-system fixtures that are cleaned up automatically. The test of `${VAR}`
expansion saves a uniquely named environment variable, removes it for the detection step, and restores it in a
`finally` block; the test class runs in the `Sequential` collection.

### Acceptance Criteria

- All integration tests in `PathsSubsystemTests.cs` pass with zero failures.
- All subsystem requirements have at least one passing test scenario.
- No test is marked as an expected failure. One bounded skip exists:
  `PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused` skips on Linux and macOS, where drive-relative
  and root-relative paths do not exist; the Windows CI result is the evidence.

### Test Scenarios

**PathsSubsystem_PathResolution_ParentSegments_ResolvedOutsideBase**: `PathResolver.ResolvePath` with
`sub/../../out/terms.md` relative to a `config` directory must return the normalized sibling path outside the
`config` directory, which is how users reference shared files. This scenario is tested by
`PathsSubsystem_PathResolution_ParentSegments_ResolvedOutsideBase`.

**PathsSubsystem_PathResolution_RootDirectoryWithParentSegments_ServesAsBase**:
`PathResolver.ResolveExistingDirectory("a/../b", tmp, ...)` must return the normalized `b` directory, and
`PathResolver.ResolvePath("../c/terms.yaml", root, ...)` must then name the dictionary in `c`, confirming that a root
directory with `..` serves as the base of a path that also contains `..`. This scenario is tested by
`PathsSubsystem_PathResolution_RootDirectoryWithParentSegments_ServesAsBase`.

**PathsSubsystem_EnvironmentVariables_DetectedWhileUnsetThenExpanded**: The path `${VAR}/terms.yaml` must be detected
by `PathResolver.ContainsEnvironmentReference` while the variable is not defined (the check a caller makes before
trusting the text, which never reads the environment), and the same path, once trusted and the variable defined,
must be expanded by `PathResolver.ResolvePath` to the dictionary in the folder the variable names. This scenario is
tested by `PathsSubsystem_EnvironmentVariables_DetectedWhileUnsetThenExpanded`.

**PathsSubsystem_DirectoryResolution_UntrustedNotProbedTrustedMustExist**: `PathResolver.ResolveDirectory` must
resolve the untrusted `missing/../shared` as text, without probing it, although the folder does not exist, while
`PathResolver.ResolveExistingDirectory` must report the trusted `shared` as missing
(`... specified by --root option 'shared' does not exist.`). This scenario is tested by
`PathsSubsystem_DirectoryResolution_UntrustedNotProbedTrustedMustExist`.

**PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused**: On Windows, `PathResolver.ResolvePath` must
refuse the drive-relative `C:docs` and the root-relative `\docs` with an `InvalidOperationException` starting
`Invalid output path '{path}': `, the path as written. This scenario is tested by
`PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused`.
