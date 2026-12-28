## ConfigFile

The `ConfigFile` unit is verified with unit tests in `ConfigFileTests.cs`. Tests write
configuration files into temporary directories, call `ConfigFile.Load`, and assert on the
loaded defaults, root directory and table jobs, or on the exception message.

### Verification Approach

`ConfigFile` reads real files and uses its documented dependencies directly:

- **SharpYaml** — the real parser is used, so malformed YAML produces the real `YamlException`
  that `ConfigFile` must wrap.
- **PathResolver** — the real resolver is used for the `root` key, so the root tests confirm
  `${VAR}` expansion, `..` normalization and that the key is resolved as text only (a folder that
  does not exist, or a network share, is accepted without being probed) through `ConfigFile`.
- **File system** — configuration files and root directories are created in a
  `TemporaryDirectory`. Nothing is mocked.

### Test Environment

Tests use `TemporaryDirectory` for automatic cleanup. Tests of `${VAR}` expansion set a uniquely
named environment variable and remove it in a `finally` block; the test class runs in the
`Sequential` collection.

### Acceptance Criteria

- All unit tests in `ConfigFileTests.cs` pass with zero failures.
- All requirements linked to the `ConfigFile` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures.

### Test Scenarios

**ConfigFile_Load_DefaultsAndTables_ParsesAllKeys**: A file using every top-level formatting key
(with `format: TABLE` to check case-insensitivity) and one job overriding `format`, `kind` and
`column-widths` is loaded; every value, the file path, the base directory and the job index must
be read. This scenario is tested by `ConfigFile_Load_DefaultsAndTables_ParsesAllKeys`.

**ConfigFile_Load_InputAsString_ReturnsSinglePattern** and
**ConfigFile_Load_InputAsSequence_ReturnsAllPatterns**: A string input gives one pattern kept as
written (`../shared/*.yaml`); a sequence input gives every pattern in order; jobs are numbered from

1. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_DefinitionHeaderAlias_IsAccepted** and
**ConfigFile_Load_BothDefHeaderAliases_Throws**: `definition-header` sets the definition header,
and giving both aliases in one mapping is an error naming both keys. These scenarios are tested by
the tests of the same names.

**ConfigFile_Tables_ReadOnlyCopies_CannotBeChanged**: The tables of a loaded file and the inputs of a table built from a
list the caller then changes must be read-only copies that keep their original values. This scenario is tested by
`ConfigFile_Tables_ReadOnlyCopies_CannotBeChanged`.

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

**ConfigFile_Load_RepeatedKey_ThrowsInvalidYaml**, **ConfigFile_Load_UnknownAnchor_ThrowsInvalidYaml** and
**ConfigFile_Load_ControlCharacter_ThrowsInvalidYaml**: A key repeated at the top level or in a job (plain or quoted),
an alias of an undefined anchor, and a control character outside the YAML character set are each reported as
`Config file '{path}': invalid YAML: {reason}`. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_Aliases_ReadAsTheNamedNode**, **ConfigFile_Load_DepthWrittenAnotherWay_IsRefused** and
**ConfigFile_Load_MergeKey_IsNotExpanded**: A scalar alias and a whole job named twice read as the node they name; a
depth written as `0x3`, `0o3`, `0b11`, `1_0`, `3.0`, `+3`, `1:30`, quoted (`"3"`), or tagged `!!str` is refused because
only a plain decimal integer is an integer; `<<` is an ordinary key, so it is reported as an unknown job key. These
scenarios are tested by the tests of the same names. **ConfigFile_Load_TopLevelMergeKey_IsUnknownKey** shows the same
at the top level.

**ConfigFile_Load_ColumnWidthNotPlainInteger_IsRefused**, **ConfigFile_Load_NullSpellings_AreNullNotText** and
**ConfigFile_Load_NullSpellingsAsPaths_AreRefused**: A column
width that is quoted, written as `0x19` or `7_5`, or tagged `!!str` or `!!int` while quoted is refused, `Null` and
`NULL` are nulls of the Core schema, so a heading written that way is refused like an empty one, and `~`, `null`, `Null`
and `NULL` are refused as the `root`, as an `input` (alone or in a list) and as an `output`. These scenarios are
tested by the tests of the same names.

**ConfigFile_Load_SecondDocument_ThrowsInvalidYaml** and **ConfigFile_Load_DocumentMarkers_AreOneDocument**: A second
document, whether valid, empty or malformed, is reported as `Config file '{path}': invalid YAML: Expected 'StreamEnd',
got 'DocumentStart'` at the line where it starts, and a document with a `---` start marker and a `...` end marker is one
document. These scenarios are tested by the tests of the same names.

**ConfigFile_Load_TagOutsideCoreSchema_ThrowsInvalidYaml**,
**ConfigFile_Load_CoreTagNotMatchingValue_ThrowsInvalidYaml** and **ConfigFile_Load_CoreTagMatchingValue_IsAccepted**: A
tag outside the Core schema (`!foo`, `!!timestamp`) is invalid YAML that names the tag; a Core tag that does not match
its value (`!!int abc`, `!!bool yes`, `!!int 1_000`, `!!null x`, `!!seq` on a scalar) is invalid YAML saying that the
tag does not match the value; a Core tag that matches its value is accepted and the text is kept as written. These
scenarios are tested by the tests of the same names.

**ConfigFile_Load_NestingBeyondLimit_ThrowsInvalidYaml** and **ConfigFile_Load_AliasBomb_ThrowsInvalidYaml**: A
configuration that is 64 levels deep is read and one that is 65 levels deep is reported as invalid YAML that names the
limit; forty levels of aliases that would expand to far more than 100,000 nodes are reported as invalid YAML that names
that limit, without being expanded. These scenarios are tested by the tests of the same names.
