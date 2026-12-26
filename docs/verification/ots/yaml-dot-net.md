## YamlDotNet

### Verification Approach

YamlDotNet is a runtime OTS item used by both YAML readers of the DictionaryMarkCore library: the dictionary loader
(`YamlDictionaryLoader`) and the configuration file reader (`ConfigFile`). It has no self-validation of its own, so it
is verified through evidence that CI already produces for the tool that ships it:

- **Self-validation**: the `DictionaryMark_YamlParsing` self-test, and the generation self-tests that read dictionary
  and configuration files, run the tool on real files in every CI integration job, on every operating system and .NET
  version, with the package version that ships. Their results are in the `validation-{os}-dotnet{N}.trx` files.
- **Integration tests of the tool**: tests in `IntegrationTests.cs` run the built tool as a process on real files.

Each OTS requirement in `docs/reqstream/ots/yaml-dot-net.yaml` names one parser feature and links the self-tests and
integration tests that depend on it. These tests check the output of the tool, so they also run the rules that the
readers add on top of the parser. A broken parser feature fails them all the same. When this OTS dependency is updated,
the self-validation of every CI integration job and the linked integration tests must pass before the update is
accepted.

### Test Environment

The self-tests write their files in the system temporary folder of the CI machine and run the tool in-process. The
integration tests run the built tool in a temporary folder. No network access is needed.

### Acceptance Criteria

The OTS item is accepted when the linked self-tests pass in the self-validation results of every CI integration job,
and the linked integration tests pass on every platform and target framework of the CI run.

### Test Scenarios

**Block mapping keeps keys and values in order**: the entries Gamma and Alpha of a dictionary are written in document
order, not in alphabetical order. This scenario is tested by `DictionaryMark_YamlParsing` and
`DictionaryMark_Generate_DefaultSort_PreservesFileOrder`.

**Nested mappings**: an entry written as a block mapping of fields, an entry written as a flow mapping, a deprecated
term written as a flow mapping with `use` and `where`, and the table jobs of a configuration file are each read as a
mapping. This scenario is tested by `DictionaryMark_YamlParsing`, `DictionaryMark_HiddenEntry` and
`DictionaryMark_DeprecatedTable`.

**Sequences**: a block `pos` sequence, flow `pos` and `variants` sequences and flow sequences of input patterns are
read, and the block sequence of table-job mappings keeps its order: the fourth job is reported as table job 4. This
scenario is tested by
`DictionaryMark_YamlParsing`, `DictionaryMark_FileAccessGlob` and `DictionaryMark_ConfigTables`.

**Scalar text kept as written**: the plain values `042` and `yes` are written as `042` and `yes`, and the
configuration value `column-widths: [25, 75]` is parsed by the reader as the weights 25 and 75. This scenario is tested
by `DictionaryMark_YamlParsing` and `DictionaryMark_Config_FormattingDefaults_AppliedToCommandLineRun`.

**Scalar style**: the quoted value `'null'` is written as the text `null`, while the plain `~` and an empty value are
reported as missing definitions. This scenario is tested by `DictionaryMark_YamlParsing`.

**Syntax errors**: a dictionary with an unclosed flow sequence fails its table, and a malformed configuration file is
reported as `invalid YAML` with its name. This scenario is tested by `DictionaryMark_YamlParsing` and
`DictionaryMark_Config_InvalidFile_ReturnsErrorNamingFile`.

**Empty text**: a dictionary that holds only a comment adds no entries to its table. This scenario is tested by
`DictionaryMark_YamlParsing`.

**Duplicate keys**: a configuration file that repeats the `format` key is refused as `invalid YAML` with the parser's
`Duplicate key` message, and nothing is written. This scenario is tested by `DictionaryMark_YamlParsing`.

### Supplemental Evidence

These tests of the consuming units run the real parser through the production path. They prove the rules of the
readers (normalization, de-duplication of terms, structural rules and error wrapping), which are DictionaryMarkCore
behavior and not YamlDotNet behavior, and they are verified as part of the reader units:

- *YamlDictionaryLoader*: `YamlDictionaryLoader_Load_ValidFlatYaml_ReturnsEntries`,
  `YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields`, `YamlDictionaryLoader_Load_EmptyFile_ReturnsEmptyList`,
  `YamlDictionaryLoader_Load_NullValue_Throws`, `YamlDictionaryLoader_Load_DuplicateKey_ThrowsDictionaryFormatException`
  and `YamlDictionaryLoader_Load_MalformedYaml_ThrowsDictionaryFormatExceptionWithParserCause`.
- *ConfigFile*: `ConfigFile_Load_DefaultsAndTables_ParsesAllKeys`, `ConfigFile_Load_InputAsSequence_ReturnsAllPatterns`,
  `ConfigFile_Load_NumberAndBooleanScalars_ReadAsWrittenText`, `ConfigFile_Load_EmptyFile_Throws` and
  `ConfigFile_Load_InvalidYaml_ThrowsNamingFile`.
