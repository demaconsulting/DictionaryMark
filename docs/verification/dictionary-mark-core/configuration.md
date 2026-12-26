## Configuration

### Verification Approach

The Configuration subsystem is verified through integration tests in `ConfigurationSubsystemTests.cs` that load real
configuration files with `ConfigFile.Load` and turn them into runnable jobs with `TableJob.FromConfigFile` (or, for a
file without tables, a caller's job built with `TableJob.Create` on the file's defaults and `root` key). The tests
assert on the resulting jobs - index, label, input patterns, base directory and its unnormalized text, trusted
configuration folder, merged formatting options and which paths are judged - and on the exceptions raised for an
invalid table or a refused environment reference. No mocking is applied at the subsystem boundary: the real YAML parser
and the real `PathResolver` of the Paths subsystem run, so `${VAR}` expansion and `..` normalization are exercised as
in production. Generation of the jobs is outside this subsystem and is verified by the Dictionary subsystem tests.

The units are additionally covered by unit-level tests in `ConfigFileTests.cs` and `TableJobTests.cs`. The
`FormattingSettings` layer type is verified by `FormattingSettings_Over_NonNullWins` in `TableJobTests.cs` (see
*TableJob Verification*), and the `ConfigTable` records by the `ConfigFile` unit tests that read `Tables`.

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
`table job 1 ('a.md')`, the input patterns as written, judged paths, and the file's folder as both base directory and
trusted configuration folder. This scenario is tested by `ConfigurationSubsystem_FromConfigFile_TablesBecomeJudgedJobs`.

**ConfigurationSubsystem_FromConfigFile_Precedence_OverridesThenTableThenDefaults**: Defaults setting
`format: table`, `section: Defaults` and `sort: alpha`, a table setting `section: Table` and `format: bullets`, and
caller overrides setting the table format must give a job with the table format (caller), the `Table` heading (table),
alphabetical sort (defaults) and the `Definition` header (built-in default). This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_Precedence_OverridesThenTableThenDefaults`.

**ConfigurationSubsystem_FromConfigFile_RootKeyAndTrustedRoot_SetBaseDirectory**: A `root: ../shared` key must become
the base directory of the table jobs (the normalized `shared` folder, with the key's text kept as
`BaseDirectoryText`); a trusted root folder passed by the caller must replace it as base directory and base text,
while the trusted configuration folder of both jobs stays the file's folder. This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_RootKeyAndTrustedRoot_SetBaseDirectory`.

**ConfigurationSubsystem_FromConfigFile_NoTables_CallerBuildsRelocatedJob**: A configuration file with `format: table`
and `root: ../shared` but no tables must give no jobs, while a caller's job built on its `root` key and defaults must
take the table format, report `RelativePathsJudged`, judge the relative path `terms.yaml` and not judge an absolute
path. This scenario is tested by `ConfigurationSubsystem_FromConfigFile_NoTables_CallerBuildsRelocatedJob`.

**ConfigurationSubsystem_FromConfigFile_ColumnWidthMismatch_ThrowsNamingFileAndTable**: A terms table with three column
widths must make `TableJob.FromConfigFile` throw an `ArgumentException` whose message starts with
`Config file '{path}': table job 1 ('a.md'): Column widths for terms tables`. This scenario is tested by
`ConfigurationSubsystem_FromConfigFile_ColumnWidthMismatch_ThrowsNamingFileAndTable`.

**ConfigurationSubsystem_EnvironmentReferences_ExpandedOrRefused**: A `root` key written as `${VAR}` must be expanded
to the variable's folder when references are allowed, and must be refused with an `InvalidOperationException` when
they are not; the message must end with the library-neutral text `key 'root' must not contain environment variable
references such as '${NAME}' while environment-variable expansion is disabled for this configuration file; write the
path literally`, and must contain neither a command-line option (`--`) nor the variable name. This scenario is tested
by `ConfigurationSubsystem_EnvironmentReferences_ExpandedOrRefused`.
