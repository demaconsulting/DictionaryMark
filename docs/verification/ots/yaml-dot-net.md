## YamlDotNet

### Verification Approach

YamlDotNet is a runtime OTS item used by both YAML readers of the DictionaryMarkCore library: the dictionary loader
(`YamlDictionaryLoader`) and the configuration file reader (`ConfigFile`). It is qualified by the integration tests in
`test/OtsSoftwareTests/YamlDotNetTests.cs`, which call the YamlDotNet representation model directly (`YamlStream`,
`YamlMappingNode`, `YamlSequenceNode`, `YamlScalarNode` and `YamlException`), in the same way both readers do, with the
package version that ships. No local code is involved and nothing is mocked, so the evidence isolates the parser from
the rules that the readers apply on top of it. Each OTS requirement in `docs/reqstream/ots/yaml-dot-net.yaml` names one
parser feature and links only these tests.

The tests of the two readers are supplemental evidence that the integration works through the production path; they
are listed under *Supplemental Evidence* and are linked to the reader requirements, not to the OTS requirements. When
this OTS dependency is updated, the version in the OTS test project is updated with it and all scenarios must pass
before the update is accepted.

### Test Environment

The tests parse YAML text held in memory. They need no files, network access or configuration beyond the standard
test runner, and run on every operating system and target framework of the CI matrix.

### Acceptance Criteria

The OTS item is accepted when every test in `YamlDotNetTests.cs` passes with zero failures and zero skips on every
platform and target framework of the CI run.

### Test Scenarios

**Block mapping keeps keys and values in order**: a block mapping of three terms that are not in alphabetical order
loads as a mapping whose scalar keys and values keep the document order. This scenario is tested by
`YamlDotNet_YamlStream_BlockMapping_LoadsScalarKeysAndValuesInOrder`.

**Nested mappings**: a block mapping of fields and a flow mapping with `use` and `where`, each written as the value of a
key, load as nested mappings with their fields in order. This scenario is tested by
`YamlDotNet_YamlStream_NestedBlockMapping_LoadsMappingNode` and
`YamlDotNet_YamlStream_NestedFlowMapping_LoadsMappingNode`.

**Sequences**: a block sequence and a flow sequence load as sequences whose scalar items keep the document order, and
a sequence of mappings (as table jobs are written) loads as a sequence of mappings, one with a nested sequence value.
This scenario is tested by `YamlDotNet_YamlStream_Sequence_LoadsScalarItemsInOrder` and
`YamlDotNet_YamlStream_SequenceOfMappings_LoadsMappingItems`.

**Scalar text kept as written**: the values `02`, `1.50`, `False` and `yes` keep their exact text. This scenario is
tested by `YamlDotNet_YamlScalarNode_NumbersAndBooleans_KeepsTextAsWritten`.

**Scalar style**: an empty value, `~` and an unquoted `null` are plain scalars, and `'null'` and `"null"` are
single-quoted and double-quoted scalars with the text `null`. This scenario is tested by
`YamlDotNet_YamlScalarNode_UnquotedNullForms_HavePlainStyle` and `YamlDotNet_YamlScalarNode_QuotedNull_HasQuotedStyle`.

**Syntax errors**: the fixed text `first: ok` / `second: [a, b}`, whose flow sequence is closed by a stray brace,
throws `YamlException` with a message and a start mark at line 2, column 14 (the stray brace), and the fixed text
`first: one` / `second: two` / `   third: three`, whose third key is indented under a scalar value, throws
`YamlException` with a start mark at line 3, column 9 (the colon after the over-indented key). This scenario is tested
by `YamlDotNet_YamlStream_SyntaxError_ThrowsYamlExceptionWithLineAndColumn` and
`YamlDotNet_YamlStream_BadIndentation_ReportsLineAndColumnOfError`.

**Empty text**: empty text and text with only a comment load with no document. This scenario is tested by
`YamlDotNet_YamlStream_NoContent_LoadsNoDocument`.

**Duplicate keys**: a mapping that repeats the key `tables` throws `YamlException` on the line of the repeated key.
This scenario is tested by `YamlDotNet_YamlStream_DuplicateKey_ThrowsYamlException`.

**Keys differing in letter case (pinned, no requirement)**: `API` and `api` load as two distinct keys, which is why the
dictionary loader needs its own case-insensitive duplicate check. This scenario is tested by
`YamlDotNet_YamlStream_KeysDifferingInCase_LoadsBothKeys`.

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
