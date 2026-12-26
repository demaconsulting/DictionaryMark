### ConfigFile

The `ConfigFile` unit and its `ConfigTable` records are verified with unit tests in `ConfigFileTests.cs`. Tests write
configuration files into temporary directories, call the public `ConfigFile.Load`, and assert on the loaded defaults,
root directory and its text, and tables (`ConfigTable` index, inputs, output and settings), or on the exception
message.

#### Verification Approach

`ConfigFile` reads real files and uses its documented dependencies directly:

- **YamlDotNet** — the real parser is used, so malformed YAML produces the real `YamlException` that `ConfigFile` must
  wrap in an `InvalidOperationException` naming the file.
- **PathResolver** — the real resolver of the Paths subsystem is used for the `root` key, so the root tests confirm
  `${VAR}` expansion, `..` normalization and that the key is resolved as text only (a folder that does not exist, or a
  network share, is accepted without being probed) through `ConfigFile`.
- **File system** — configuration files and root directories are created in a `TestDirectory` and read through the
  real trusted FileScope scope. Nothing is mocked.
- **ConfigTable** — the record's invariants are tested by constructing it directly with each invalid value and by
  `with` expressions, because `ConfigFile` itself only ever builds valid tables.

The refusal of environment references is checked for what it names - the file and the key `root` for the top-level root,
which belongs to no table, and the file, the table and the key for a table input or output - and for the absence of the
variable; its library-neutral wording (no caller option) is checked by the Configuration subsystem tests. Turning the
tables into jobs is verified by the TableJob unit tests and the Configuration subsystem tests.

#### Test Environment

Tests use `TestDirectory` for automatic cleanup. Tests of `${VAR}` expansion set a uniquely
named environment variable and remove it in a `finally` block; the test class runs in the
`Sequential` collection.

#### Acceptance Criteria

- All unit tests in `ConfigFileTests.cs` pass with zero failures.
- All requirements linked to the `ConfigFile` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures.

#### Test Scenarios

**ConfigFile_Load_DefaultsAndTables_ParsesAllKeys**: A file using every top-level formatting key
(with `format: TABLE` to check case-insensitivity) and one job overriding `format`, `kind` and
`column-widths` is loaded; every value, the file path, the base directory and the table index must
be read. This scenario is tested by `ConfigFile_Load_DefaultsAndTables_ParsesAllKeys`.

**ConfigFile_Load_InputAsString_ReturnsSinglePattern** and
**ConfigFile_Load_InputAsSequence_ReturnsAllPatterns**: A string input gives one pattern kept as
written (`../shared/*.yaml`); a sequence input gives every pattern in order; tables are numbered
from 1. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_DefinitionHeaderAlias_IsAccepted** and
**ConfigFile_Load_BothDefHeaderAliases_Throws**: `definition-header` sets the definition header,
and giving both aliases in one mapping is an error naming both keys. These scenarios are tested by
the tests of the same names.

**ConfigFile_Load_MissingFile_ThrowsNamingFile**, **ConfigFile_Load_InvalidYaml_ThrowsNamingFile**,
**ConfigFile_Load_NonMappingRoot_Throws** and **ConfigFile_Load_EmptyFile_Throws**: A missing
file, malformed YAML, a sequence root and an empty file are each rejected with a message that
starts with `Config file '{path}': `. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_TablesNotSequence_Throws** and **ConfigFile_Load_TablesEmpty_Throws**: `tables`
as a mapping and as an empty sequence are rejected naming the key. These scenarios are tested by
the tests of the same names.

**ConfigFile_Load_JobNotMapping_ThrowsNamingJob**, **ConfigFile_Load_JobMissingInput_ThrowsNamingJob**
and **ConfigFile_Load_JobMissingOutput_ThrowsNamingJob**: A scalar job, a second job without
`input` and a job without `output` are rejected with `table job {n}: ` naming the job. These
scenarios are tested by the tests of the same names.

**ConfigFile_Load_DisallowedTopLevelKey_ThrowsNamingKey**: Each of `input`, `output`, `log`,
`results`, `validate`, `silent`, `version` and `help` at the top level is rejected naming the key.
This scenario is tested by `ConfigFile_Load_DisallowedTopLevelKey_ThrowsNamingKey`.

**ConfigFile_Load_UnknownTopLevelKey_ThrowsNamingKey** and
**ConfigFile_Load_UnknownJobKey_ThrowsNamingKeyAndJob**: An unknown top-level key and an unknown
job key (`log`) are rejected with exact messages naming the file, the job and the key. These
scenarios are tested by the tests of the same names.

**ConfigFile_Load_InvalidDepth_Throws** and **ConfigFile_Load_InvalidFormatSortKind_Throws**:
Depth values `0`, `7` and `x`, and unsupported `format`, `sort` and `kind` values, are rejected
naming the key (boundary values of the 1–6 range). These scenarios are tested by the tests of the
same names.

**ConfigFile_Load_ColumnWidthsNotSequence_Throws** and
**ConfigFile_Load_ColumnWidthsInvalidValues_Throws**: A comma-separated string, and the sequences
`[0, 1]`, `[-1, 2]`, `[1.5, 2]`, `[a, b]`, `[1]` and `[1, 2, 3, 4]`, are rejected naming the key.
These scenarios are tested by the tests of the same names.

**ConfigFile_Load_Root_ResolvedRelativeToConfigDirectory**,
**ConfigFile_Load_RootWithParentSegments_Normalized** and
**ConfigFile_Load_RootEnvironmentVariable_Expanded**: `root: docs`, `root: ../..` and
`root: ${VAR}` resolve to the full path of the directory, relative to the configuration
file. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_RootUndefinedVariable_ThrowsNamingFile**: An undefined variable is rejected with the file prefix and
the resolver's message. This scenario is tested by `ConfigFile_Load_RootUndefinedVariable_ThrowsNamingFile`.

**ConfigFile_Load_RootMissingDirectory_ResolvedAsTextWithoutError** and
**ConfigFile_Load_RootNetworkShare_ResolvedAsTextWithoutError**: `root: missing` (a folder that does not exist) loads
without error, `RootDirectory` is its full path and nothing is created; `root: //dictionarymark-test.invalid/share`
loads without contacting the host, `RootText` keeps the unnormalized `//dictionarymark-test.invalid/share`, and on
Windows `RootDirectory` is the UNC path `\\dictionarymark-test.invalid\share`. These scenarios are tested by the tests
of the same names.

**ConfigFile_Load_RootInvalidCharacter_ThrowsNamingFile** and
**ConfigFile_Load_PathInvalidCharacter_ThrowsNamingFile**: A `root` value and a configuration file
path containing a null character (invalid on every platform) are rejected as
`InvalidOperationException` with the `Config file '...': ` prefix instead of escaping as a raw
path-validation exception. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_RootInvalidValue_Throws**: A sequence, a mapping and an empty string `root` are
rejected with `key 'root' must be a non-empty string`. This scenario is tested by
`ConfigFile_Load_RootInvalidValue_Throws`.

**ConfigFile_Load_RootInTableJob_ThrowsNamingJob**: A `root` key inside a job is rejected with
`table job 1: key 'root' is only allowed at the top level`. This scenario is tested by
`ConfigFile_Load_RootInTableJob_ThrowsNamingJob`.

**ConfigFile_Load_NoRoot_RootDirectoryIsNull**: Without a `root` key, `RootDirectory` is `null`.
This scenario is tested by `ConfigFile_Load_NoRoot_RootDirectoryIsNull`.

**ConfigFile_Load_EnvironmentReferencesNotAllowed_RootReference_ThrowsNamingFileAndKeyWithoutLeak**: With
`allowEnvironmentVariables: false`, `root: ${VAR}/docs` is refused with `key 'root' must not contain environment
variable references` after the file prefix; the message is identical when the variable is defined (with a distinctive
value) and when it is undefined, contains neither the value nor the name, and is not the resolver's "is not defined"
message (the check runs before the root is resolved). This scenario is tested by
`ConfigFile_Load_EnvironmentReferencesNotAllowed_RootReference_ThrowsNamingFileAndKeyWithoutLeak`.

**ConfigFile_Load_EnvironmentReferencesNotAllowed_InputReference_ThrowsNamingJobAndKey** and
**ConfigFile_Load_EnvironmentReferencesNotAllowed_OutputReference_ThrowsNamingJobAndKey**: A reference in a string
`input`, in a sequence `input`, and in an `output` (of an undefined variable) of the second job is refused naming
`table job 2` and the key, without the variable name. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_EnvironmentReferencesNotAllowed_NoReferences_Loads**: With references not allowed, literal paths load
as written, including `$NAME/b.yaml` and `%NAME%.md`, which are not references. This scenario is tested by
`ConfigFile_Load_EnvironmentReferencesNotAllowed_NoReferences_Loads`.

**ConfigFile_Load_EnvironmentReferencesAllowed_RootReferenceExpanded**: With `allowEnvironmentVariables: true`, a
`root` reference is expanded and a job input keeps its reference as written. This scenario is tested by
`ConfigFile_Load_EnvironmentReferencesAllowed_RootReferenceExpanded`.

**ConfigTable_Constructor_InputList_IsCopied**: Changing the caller's input list after building a table must not
change the table's `Inputs`, and two tables built from separate equal lists must be equal with the same hash code
(a defensive check of the immutable record). This scenario is tested by `ConfigTable_Constructor_InputList_IsCopied`.

**ConfigTable_Constructor_InvalidValues_Throw**: The positional constructor must reject each invalid member with the
exact exception type and the member as `ParamName`: an index of `0` or `-1` (`ArgumentOutOfRangeException`, `Index`;
boundary: `1` is the smallest valid index), an empty input list or one holding a null or blank entry
(`ArgumentException`, `Inputs`), a null output (`ArgumentNullException`, `Output`), an empty or blank output
(`ArgumentException`, `Output`), and null settings (`ArgumentNullException`, `Settings`). This scenario is tested by
`ConfigTable_Constructor_InvalidValues_Throw` (one case per invalid value).

**ConfigTable_Constructor_NullInputs_ThrowsArgumentNullException**: A null input list must be rejected with an
`ArgumentNullException` whose `ParamName` is `Inputs`. This scenario is tested by
`ConfigTable_Constructor_NullInputs_ThrowsArgumentNullException`.

**ConfigTable_With_InvalidValue_Throws**: A `with` expression on a valid table must enforce the same invariants: an
index of `0`, an empty input list, a list with an empty entry, a null input list, a blank output, a null output and
null settings must each throw, while a valid change (`Output = "b.md"`) still gives the new value. This scenario is
tested by `ConfigTable_With_InvalidValue_Throws`.

**ConfigFile_Load_NumberAndBooleanScalars_ReadAsWrittenText**: A file whose `root`, `section`, `term-header`, table
`input` (as a scalar and as a sequence), table `output` and table `section` are written as plain numbers and booleans
(`2024`, `true`, `1.5`, `false`, `10`, `2024.md`) must load without error, and every value must be the scalar's text
exactly as written (for example the input `2024`, the output `10`, the inputs `1.5` and `false`, and a root folder
named `2024`). This scenario is tested by `ConfigFile_Load_NumberAndBooleanScalars_ReadAsWrittenText`.

**ConfigFile_Load_ContainedScopeOptions_LoadsFileInsideRootsFromBaseDirectory**: Verifies that `Load` with block-mode
scope options whose base folder and only root is the configuration folder loads `dictionarymark.yaml` written as a
relative path: `FilePath` is the full path in that folder, the defaults and the table are read, and
`ReducedGuarantees` is false on a local folder. This scenario is tested by
`ConfigFile_Load_ContainedScopeOptions_LoadsFileInsideRootsFromBaseDirectory`.

**ConfigFile_Load_ContainedScopeOptions_FileOutsideRoots_ThrowsNamingFile**: Verifies that `Load` with within-mode scope
options whose only root is a sibling folder refuses the configuration file with an `InvalidOperationException`
starting `Config file '{full path}': cannot be read: ` and naming the roots, and that options whose root does not exist
give `Config file '{full path}': the file-access settings cannot be applied: ` with FileScope's `PathException` as the
inner exception. This scenario is tested by `ConfigFile_Load_ContainedScopeOptions_FileOutsideRoots_ThrowsNamingFile`.

**ConfigFile_FromContent_ReducedRead_ReportsReducedGuarantees**: Verifies, through the internal `FromContent` seam
that both `Load` overloads end in, that content read with reduced guarantees gives a `ConfigFile` whose
`ReducedGuarantees` is true and content read with full guarantees one whose flag is false, with the tables parsed in
both cases. A real read with reduced guarantees needs a file system that is not known to be local, so the seam proves
the flag on every platform. This scenario is tested by `ConfigFile_FromContent_ReducedRead_ReportsReducedGuarantees`.
