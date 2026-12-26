### PathResolver

The `PathResolver` unit is verified with unit tests in `PathResolverTests.cs`. Tests call each method with controlled
paths, base directories and environment variables, and assert on the returned path or the exception message.
`PathResolver` is public API of the library: `ResolvePath`, `ResolveDirectory`, `ResolveExistingDirectory`,
`ExpandEnvironmentVariables` and `ContainsEnvironmentReference` are public, while `Combine`, `IsInvalidPathException`
and `SortPaths` are internal and are reached through the library's `InternalsVisibleTo` grant to its test project;
`SortPaths` is verified through the results of its caller (see *JobFileAccess Verification* and *DictionaryGenerator
Verification*, whose case-distinct scenarios run on Linux and whose order scenarios run everywhere). The refusal of
Windows drive-relative and root-relative paths by FileScope's `FsPath.Resolve` is verified at subsystem level (see
*Paths Verification*). The public members are also verified through the public API alone by the system scenario
**PathResolution** (see *DictionaryMarkCore Verification Design*).

#### Verification Approach

`PathResolver` has no dependencies to mock. Its collaborators are the .NET path and environment
APIs, FileScope's lexical `FsPath.Resolve` (used with its real implementation), and, for `ResolveExistingDirectory`,
the real file system (`ResolveDirectory` never touches it). Directories and
files are created in a `TestDirectory` so that existence checks run against real paths.

#### Test Environment

Tests use `TestDirectory` for automatic cleanup. Tests of `${VAR}` expansion set a uniquely
named environment variable and remove it in a `finally` block; the test class runs in the
`Sequential` collection.

#### Acceptance Criteria

- All unit tests in `PathResolverTests.cs` pass with zero failures.
- All requirements linked to the `PathResolver` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures; the unit tests have no platform or capability skip.

#### Test Scenarios

**PathResolver_ResolvePath_RelativePath_RootedAtBaseDirectory**: A relative path must be rooted
at the base directory. This scenario is tested by
`PathResolver_ResolvePath_RelativePath_RootedAtBaseDirectory`.

**PathResolver_ResolvePath_ParentSegments_Normalized**: `../../c/file.md` from a base two levels
deep must be normalized to the ancestor path. This scenario is tested by
`PathResolver_ResolvePath_ParentSegments_Normalized`.

**PathResolver_ResolvePath_AbsolutePath_IgnoresBaseDirectory**: An absolute path must be returned
unchanged regardless of the base directory. This scenario is tested by
`PathResolver_ResolvePath_AbsolutePath_IgnoresBaseDirectory`.

**PathResolver_ResolvePath_EnvironmentVariable_Expanded**: A `${VAR}` reference must be replaced by
the variable value before rooting. This scenario is tested by
`PathResolver_ResolvePath_EnvironmentVariable_Expanded`.

**PathResolver_ExpandEnvironmentVariables_Undefined_ThrowsNamingVariableAndDescription**: An
undefined variable must give the exact message naming the variable, the description and the path.
This scenario is tested by
`PathResolver_ExpandEnvironmentVariables_Undefined_ThrowsNamingVariableAndDescription`.

**PathResolver_ExpandEnvironmentVariables_EmptyValue_ThrowsNamingVariable**: A variable set to an empty value (which
.NET removes, so it reaches the resolver as not set) must never expand to an empty path segment: `${VAR}/file.md` must
be refused with exactly `Environment variable '{VAR}' referenced by glossary path '{path}' is not defined.` This
scenario is tested by `PathResolver_ExpandEnvironmentVariables_EmptyValue_ThrowsNamingVariable`.

**PathResolver_ResolvePath_EmptyValue_ThrowsNamingVariable**: Resolving `${VAR}` with an empty value must be refused
with the same message (description `output path`) rather than resolving to the base directory. This scenario is tested
by `PathResolver_ResolvePath_EmptyValue_ThrowsNamingVariable`.

**PathResolver_ContainsEnvironmentReference_Text_DetectsOnlyExpandedForm**: `a/${X}/b`, `${X}` and `${_a1}` must be
detected; `$X`, `%X%`, `${}`, `${1a}`, `$`, `{X}` and the empty string must not. This scenario is tested by
`PathResolver_ContainsEnvironmentReference_Text_DetectsOnlyExpandedForm`.

**PathResolver_ContainsEnvironmentReference_UndefinedVariable_DetectedWithoutError**: A reference to an undefined
variable must be detected without an exception, proving the environment is not read. This scenario is tested by
`PathResolver_ContainsEnvironmentReference_UndefinedVariable_DetectedWithoutError`.

**PathResolver_ContainsEnvironmentReference_NullPath_ThrowsArgumentNullException**: A null path must be rejected with
`ArgumentNullException`. This scenario is tested by
`PathResolver_ContainsEnvironmentReference_NullPath_ThrowsArgumentNullException`.

**PathResolver_Combine_GlobPattern_NotNormalized**: `../shared/**/*.yaml` must be rooted with its
`..` segment left in place. This scenario is tested by
`PathResolver_Combine_GlobPattern_NotNormalized`.

**PathResolver_Combine_BaseDirectory_NotExpanded**: A base directory containing a `${VAR}` text
must be used literally even when the variable is defined. This scenario is tested by
`PathResolver_Combine_BaseDirectory_NotExpanded`.

**PathResolver_ResolvePath_NullArgument_ThrowsNamingParameter**,
**PathResolver_ResolveDirectory_NullArgument_ThrowsNamingParameter**,
**PathResolver_ResolveExistingDirectory_NullArgument_ThrowsNamingParameter** and
**PathResolver_ExpandEnvironmentVariables_NullArgument_ThrowsNamingParameter**: Every parameter of every public method
that takes one (`path`, `baseDirectory` and `description` of the three resolve methods; `path` and `description` of
`ExpandEnvironmentVariables`) must, when null, be rejected with an `ArgumentNullException` whose `ParamName` is that
parameter; `ContainsEnvironmentReference` is covered by its own null-path scenario above. These scenarios are tested by
the theories of the same names (one case per parameter).

**PathResolver_ResolveExistingDirectory_RelativeDirectory_ReturnsFullPath**,
**PathResolver_ResolveExistingDirectory_ParentSegments_Normalized** and
**PathResolver_ResolveExistingDirectory_EnvironmentVariable_Expanded**: A relative directory, a
sibling reached through `..`, and a `${VAR}` reference must each resolve to the full path of the
existing directory. These scenarios are tested by the tests of the same names.

**PathResolver_ResolveExistingDirectory_MissingDirectory_ThrowsNamingDirectory**: A missing
directory must give the exact message naming the full path, the description and the value. This
scenario is tested by `PathResolver_ResolveExistingDirectory_MissingDirectory_ThrowsNamingDirectory`.

**PathResolver_ResolveExistingDirectory_PathIsFile_Throws**: A path naming an existing file must
be rejected. This scenario is tested by `PathResolver_ResolveExistingDirectory_PathIsFile_Throws`.

**PathResolver_ResolveExistingDirectory_Wildcard_Throws**: A value containing `*` must be rejected
with the capitalized description in the message. This scenario is tested by
`PathResolver_ResolveExistingDirectory_Wildcard_Throws`.

**PathResolver_ResolveDirectory_MissingDirectory_ReturnsNormalizedFullPath**: `a/../missing`, a folder that does not
exist, must resolve as text to the normalized full path, with no error and nothing created. This scenario is tested by
`PathResolver_ResolveDirectory_MissingDirectory_ReturnsNormalizedFullPath`.

**PathResolver_ResolveDirectory_EnvironmentVariable_Expanded**: `${VAR}/docs` must be expanded and rooted at the base
directory without the folder existing. This scenario is tested by
`PathResolver_ResolveDirectory_EnvironmentVariable_Expanded`.

**PathResolver_ResolveDirectory_Wildcard_Throws**: A value containing `?` must be rejected with the capitalized
description in the message. A directory is refused for `?` as well as `*`, because both are glob wildcards of the
input patterns, so such a folder would almost always be a mistake as the base of a rooted pattern. This scenario is
tested by
`PathResolver_ResolveDirectory_Wildcard_Throws`.

**PathResolver_ResolvePath_NullCharacter_ThrowsInvalidOperationExceptionNamingPath** and
**PathResolver_ResolveExistingDirectory_NullCharacter_ThrowsInvalidOperationExceptionNamingPath**:
A path containing a null character (invalid on every platform) must be reported as
`InvalidOperationException` with `Invalid {description} '{path}': ` and not escape as a raw
path-validation exception. These scenarios are tested by the tests of the same names.

**PathResolver_IsInvalidPathException_PathValidationExceptions_ReturnsTrue** and
**PathResolver_IsInvalidPathException_OtherExceptions_ReturnsFalse**: `ArgumentException`,
`NotSupportedException` and `PathTooLongException` must be classified as path-validation
exceptions; `ArgumentNullException`, `IOException` and `InvalidOperationException` must not. These
scenarios are tested by the tests of the same names.
