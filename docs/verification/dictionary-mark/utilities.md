## Utilities

### Verification Approach

The Utilities subsystem of the tool consists of the `PathHelpers` and `TemporaryDirectory` units. It is verified
through integration tests in `UtilitiesSubsystemTests.cs` that exercise `PathHelpers` and `TemporaryDirectory`
together, using real file-system fixtures created via `TemporaryDirectory`. Individual units are additionally covered
by unit-level tests in `PathHelpersTests.cs` and `TemporaryDirectoryTests.cs`. No mocking is applied at the subsystem
boundary; all units execute their real logic against the actual file system. Glob matching and path resolution
against a base directory are library behavior, verified by the Paths subsystem of the DictionaryMarkCore library (see
*Paths Verification*).

### Test Environment

No setup is needed beyond the standard test runner and a writable system temporary folder. Tests use
`TemporaryDirectory` to create real file-system fixtures for path combination, directory creation and disposal
scenarios; all fixtures are cleaned up automatically after each test. The output-file workflow scenario prepares an
output path below a folder that does not exist yet inside a `TemporaryDirectory` with `PathHelpers.SafePathCombine`
(not `GetFilePath`, which would create the folder), because `CreateParentDirectory` must create that folder.

### Acceptance Criteria

- All integration tests in `UtilitiesSubsystemTests.cs` pass with zero failures.
- All subsystem requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures; none of the tests calls `Assert.Skip`.

### Test Scenarios

**UtilitiesSubsystem_PathResolutionWorkflow_ValidPaths_ResolvesCorrectly**:
`PathHelpers.SafePathCombine` is called with a base path and several valid relative paths. Each
resolved path must be a fully-qualified absolute path that remains within the base directory and
no exception must be thrown, confirming safe path combination works for legitimate inputs.
This scenario is tested by
`UtilitiesSubsystem_PathResolutionWorkflow_ValidPaths_ResolvesCorrectly`.

**UtilitiesSubsystem_PathTraversalValidation_DangerousPaths_ThrowsException**:
`PathHelpers.SafePathCombine` is called with a path-traversal sequence such as
`"../escape.txt"`. An `ArgumentException` must be thrown and no file-system access must be
attempted, confirming that path-traversal attempts are rejected before any I/O occurs.
This scenario is tested by
`UtilitiesSubsystem_PathTraversalValidation_DangerousPaths_ThrowsException`.

**UtilitiesSubsystem_AbsolutePathRejection_ThrowsException**: `PathHelpers.SafePathCombine` is
called with an absolute second argument such as `"/etc/passwd"` on Unix or `C:\Windows\...` on
Windows, outside the base folder. An `ArgumentException` must be thrown, confirming that an absolute path that
resolves outside the base folder is rejected.
This scenario is tested by `UtilitiesSubsystem_AbsolutePathRejection_ThrowsException`.

**UtilitiesSubsystem_DirectoryCreationWorkflow_ValidPaths_CreatesDirectories**:
Two `TemporaryDirectory` instances are created to supply real base directories. One path is
taken directly from `TemporaryDirectory.DirectoryPath` and a second is computed by calling
`PathHelpers.SafePathCombine` with a subdirectory name. `Directory.CreateDirectory` is then
called with both paths. All directories must be created successfully with no exception thrown,
confirming that `TemporaryDirectory` construction and `PathHelpers.SafePathCombine` integrate
correctly with directory creation.
This scenario is tested by
`UtilitiesSubsystem_DirectoryCreationWorkflow_ValidPaths_CreatesDirectories`.

**UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile**: Verifies that a safe
output path below a folder that does not exist can be prepared with `CreateParentDirectory`, which creates the
folder, and then written. This scenario is tested by
`UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile`.

**UtilitiesSubsystem_TemporaryDirectory_GetFilePath_ResolvesInsideAndCreatesFolders**: A `TemporaryDirectory` resolves
the nested relative path `reports/daily/result.txt` with `GetFilePath`, and a file is written to the returned path at
once. The returned path, made relative to `DirectoryPath`, must equal the requested relative path; the intermediate
folders `reports/daily` must exist; and the file must hold the written text. This confirms that the facility resolves
paths inside its folder and creates the folders they need. This scenario is tested by
`UtilitiesSubsystem_TemporaryDirectory_GetFilePath_ResolvesInsideAndCreatesFolders`.

**UtilitiesSubsystem_TemporaryDirectory_TraversalPath_ThrowsArgumentException**: A `TemporaryDirectory` created inside
an outer `TemporaryDirectory` is asked for `../escape/file.txt` and for a rooted path in the outer folder. Each call
must throw `ArgumentException`, and the outer folder must contain nothing but the inner temporary folder afterwards.
This confirms that a path is combined with the base folder only when the result stays inside it, and that a rooted or
escaping path is rejected before anything is created. This scenario is tested by
`UtilitiesSubsystem_TemporaryDirectory_TraversalPath_ThrowsArgumentException`.

**UtilitiesSubsystem_TemporaryDirectory_Dispose_DeletesFolderAndContents**: A `TemporaryDirectory` holding a file and a
file in a nested folder is disposed. Its folder must no longer exist, confirming that disposal deletes the folder
together with its files and sub-folders. This scenario is tested by
`UtilitiesSubsystem_TemporaryDirectory_Dispose_DeletesFolderAndContents`.
