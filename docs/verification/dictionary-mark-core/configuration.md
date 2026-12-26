## Configuration

### Verification Approach

The Configuration subsystem is verified through integration tests in `ConfigurationSubsystemTests.cs` that load real
configuration files with `ConfigFile.Load` and turn them into runnable jobs with `TableJob.FromConfigFile` (or, for a
file without tables, a caller's job built with `TableJob.Create` on the file's defaults and `root` key). The tests
assert on the resulting jobs - index, label, input patterns, base directory and its unnormalized text, merged
formatting options and which paths are judged - and on the exceptions raised for an
invalid table or a refused environment reference. No mocking is applied at the subsystem boundary: the real YAML parser
and the real `PathResolver` of the Paths subsystem run, so `${VAR}` expansion and `..` normalization are exercised as
in production. Generation of the jobs is outside this subsystem and is verified by the Dictionary subsystem tests.

The units are additionally covered by unit-level tests in `ConfigFileTests.cs` and `TableJobTests.cs`. The
`FormattingSettings` layer type is verified by `FormattingSettings_Over_NonNullWins` in `TableJobTests.cs` (see
*TableJob Verification*), and the `ConfigTable` records by the `ConfigFile` unit tests that read `Tables` and by the
`ConfigTable_*` invariant tests in `ConfigFileTests.cs` (see *ConfigFile Verification*).

### Test Environment

Configuration files are written into a `config` folder of a `TestDirectory` and deleted with it. Tests of `${VAR}`
expansion set a uniquely named environment variable and remove it in a `finally` block; the test class runs in the
`Sequential` collection.

### Acceptance Criteria

- All integration tests in `ConfigurationSubsystemTests.cs` pass with zero failures.
- All subsystem requirements have at least one passing test scenario.
- No tests are skipped or marked as expected failures.

### Test Scenarios

**ConfigurationSubsystem_FromConfigFile_TablesBecomeJudgedJobs**: A configuration file with two tables (the second
with the inputs `b.yaml` and `c/*.yaml`) must give two jobs in file order with the indexes 1 and 2, the label
`table job 1 ('a.md')`, the input patterns as written, judged paths, and the file's folder as base directory. This
scenario is tested by `ConfigurationSubsystem_FromConfigFile_TablesBecomeJudgedJobs`.

**ConfigurationSubsystem_FromConfigFile_Precedence_OverridesThenTableThenDefaults**: Defaults setting
`format: table`, `section: Defaults` and `sort: alpha`, a table setting `section: Table` and `format: bullets`, and
caller overrides setting the table format must give a job with the table format (caller), the `Table` heading (table),
alphabetical sort (defaults) and the `Definition` header (built-in default). This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_Precedence_OverridesThenTableThenDefaults`.

**ConfigurationSubsystem_FromConfigFile_RootKeyAndTrustedRoot_SetBaseDirectory**: A `root: ../shared` key must become
the base directory of the table jobs (the normalized `shared` folder, with the key's text kept as
`BaseDirectoryText`); a trusted root folder passed by the caller must replace it as base directory and base text.
This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_RootKeyAndTrustedRoot_SetBaseDirectory`.

**ConfigurationSubsystem_FromConfigFile_NoTables_CallerBuildsRelocatedJob**: A configuration file with `format: table`
and `root: ../shared` but no tables must give no jobs, while a caller's job built on its `root` key and defaults must
take the table format, report `RelativePathsJudged`, judge the relative path `terms.yaml` and not judge an absolute
path. This scenario is tested by `ConfigurationSubsystem_FromConfigFile_NoTables_CallerBuildsRelocatedJob`.

**ConfigurationSubsystem_FromConfigFile_ColumnWidthMismatch_ThrowsNamingFileAndTable**: A terms table with three column
widths must make `TableJob.FromConfigFile` throw an `ArgumentException` whose message starts with
`Config file '{path}': table job 1 ('a.md'): Column widths for terms tables`. This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_ColumnWidthMismatch_ThrowsNamingFileAndTable`.

**ConfigurationSubsystem_FromConfigFile_NonPositiveColumnWidth_ThrowsNamingFileAndTable**: A table rendered as a
table, with caller overrides that set the column widths `0,100`, must make `TableJob.FromConfigFile` throw an
`ArgumentException` whose message is exactly `Config file '{path}': table job 1 ('a.md'): Column widths must be
positive integers, but 0 was given.` (boundary: zero is the largest rejected width). This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_NonPositiveColumnWidth_ThrowsNamingFileAndTable`.

**ConfigurationSubsystem_EnvironmentReferences_RootRefusalNamesFileAndKey**: With references disallowed, a top-level
`root: ${VAR}/docs` must be refused with an `InvalidOperationException` whose message starts with
`Config file '{path}': key 'root' must not contain environment variable references`, does not contain `table job`
(a top-level root belongs to no table) and does not contain the variable name. This scenario is tested by
`ConfigurationSubsystem_EnvironmentReferences_RootRefusalNamesFileAndKey`.

**ConfigurationSubsystem_EnvironmentReferences_TableRefusalNamesFileTableAndKey**: With references disallowed, a file
whose second table lists `b.yaml` and `${VAR}/c.yaml` as inputs must be refused with a message starting with
`Config file '{path}': table job 2: key 'input' must not contain environment variable references`, and a file whose
first table writes `${VAR}/a.md` with one starting with `Config file '{path}': table job 1: key 'output' must not
contain environment variable references`; neither message may contain the variable name. This scenario is tested by
`ConfigurationSubsystem_EnvironmentReferences_TableRefusalNamesFileTableAndKey`.

**ConfigurationSubsystem_EnvironmentReferences_ExpandedOrRefused**: A `root` key written as `${VAR}` must be expanded
to the variable's folder when references are allowed, and must be refused with an `InvalidOperationException` when
they are not; the message must end with the library-neutral text `key 'root' must not contain environment variable
references such as '${NAME}' while environment-variable expansion is disabled for this configuration file; write the
path literally`, and must contain neither a command-line option (`--`) nor the variable name. This scenario is tested
by `ConfigurationSubsystem_EnvironmentReferences_ExpandedOrRefused`.

**ConfigurationSubsystem_LoadConfig_ContainedScopeOptions_ConfinesTheFile**: A configuration file inside the only root
of within-mode scope options is loaded with `ConfigFile.Load(path, fileAccess, false)` and its table becomes one judged
job based on the file's folder; a copy of the file outside the root is refused with an `InvalidOperationException`
starting `Config file '{full path}': cannot be read: `. This scenario is tested by
`ConfigurationSubsystem_LoadConfig_ContainedScopeOptions_ConfinesTheFile`.
