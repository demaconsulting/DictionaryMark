## SharpYaml

### Verification Approach

SharpYaml parses YAML dictionary files and the configuration file into an in-memory representation. DictionaryMark
relies on `YamlSerializer.Deserialize<YamlElement>` with its `YamlMapping`, `YamlSequence`, and `YamlValue` nodes, and
on the parsing events of `Parser.CreateParser`, to convert raw YAML text into term-keyed entries (plain-string
definitions, object-form approved-term entries, and deprecated-term entries) and into formatting defaults and table
jobs. SharpYaml is a runtime dependency on the critical path of every load, so it is verified by transitive evidence
from the `YamlDictionaryLoaderTests` and `ConfigFileTests` unit tests rather than by a dedicated OTS test project: the
tests parse real YAML text with the real library, and each scenario below names a specific test whose outcome can only
be correct if the library behaves as required. SharpYaml is not mocked anywhere in the tests. A passing run of those
tests across all supported OS and .NET version matrix combinations confirms that SharpYaml is functioning correctly in
each environment, and satisfies all three requirements. The version is a plain (minimum) version, so a newer
release is checked by re-running these tests, which fail when the behavior changes.

### Test Scenarios

**YamlDictionaryLoader_Load_ValidFlatYaml_ReturnsEntries**: `YamlDictionaryLoader.Load` is called with a temporary YAML
file containing two plain-string entries, verifying that the node tree, its mapping pairs, and the text of its scalars
operate correctly. A list of two `DictionaryEntry` objects with the correct terms and definitions is expected. This
scenario is tested by `YamlDictionaryLoader_Load_ValidFlatYaml_ReturnsEntries` (requirement
`DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry**: `YamlDictionaryLoader.Load` is called with a YAML file
containing one plain-string entry, verifying basic scalar retrieval. A single-element list with the correct term and
definition is expected. This scenario is tested by `YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry`
(requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_EmptyFile_ReturnsEmptyList**: `YamlDictionaryLoader.Load` is called with an empty YAML file,
verifying that an empty text has no document. An empty list without error is expected. This scenario is tested by
`YamlDictionaryLoader_Load_EmptyFile_ReturnsEmptyList` (requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields**: `YamlDictionaryLoader.Load` is called with an object-form
entry whose `definition`, `pos`, `variants`, and `visible` fields are set, with `pos` and `variants` written as flow
sequences, verifying that SharpYaml parses a nested `YamlMapping` entry value and its `YamlSequence` and `YamlValue`
field values. An entry with every field read, normalized, and de-duplicated is expected. This scenario is tested by
`YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields` (requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_NestedYaml_ThrowsInvalidOperationException**: `YamlDictionaryLoader.Load` is called with a
YAML file whose entry value is a nested mapping with a key that is not an object-form field, verifying that SharpYaml
exposes the nested `YamlMapping` keys for validation. An `InvalidOperationException` is expected. This scenario is
tested by `YamlDictionaryLoader_Load_NestedYaml_ThrowsInvalidOperationException` (requirement
`DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_SequenceValue_Throws**: `YamlDictionaryLoader.Load` is called with a YAML file whose entry
value is a sequence, verifying that SharpYaml parses the value as a `YamlSequence`, which is neither a definition
string nor an object. An `InvalidOperationException` is expected. This scenario is tested by
`YamlDictionaryLoader_Load_SequenceValue_Throws` (requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_ListYaml_ThrowsInvalidOperationException**: `YamlDictionaryLoader.Load` is called with a
YAML file whose root node is a sequence rather than a mapping, verifying that the root node of the first document is a
`YamlSequence` and that pattern-matching rejects non-mapping root nodes. An `InvalidOperationException` is expected.
This scenario is tested by `YamlDictionaryLoader_Load_ListYaml_ThrowsInvalidOperationException` (requirement
`DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_Load_DuplicateKey_ThrowsInvalidOperationException**: `YamlDictionaryLoader.Load` is called with a
YAML file containing a case-insensitively duplicate key, verifying that the duplicate-key detection layer built on top
of the node enumeration operates correctly. An `InvalidOperationException` is expected. This scenario is tested by
`YamlDictionaryLoader_Load_DuplicateKey_ThrowsInvalidOperationException` (requirement
`DictionaryMark-OTS-SharpYaml-ParseYaml`).

**YamlDictionaryLoader_LoadDeprecated_ValidEntries_ReturnsEntries**: `YamlDictionaryLoader.LoadDeprecated` is called
with a YAML file of deprecated-term entries written as flow mappings with `use` and an optional `where`, verifying that
SharpYaml parses flow-style `YamlMapping` entry values. Two `DeprecatedEntry` objects with the correct `use` and `where`
values are expected. This scenario is tested by `YamlDictionaryLoader_LoadDeprecated_ValidEntries_ReturnsEntries`
(requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_ResolvesAnchorsAndAliases**: A scalar and a mapping are each anchored and reused through an alias in a
dictionary file, and a scalar and a whole table job are anchored and reused in a configuration file, confirming that
SharpYaml resolves aliases and keeps pairs in document order. This scenario is verified by
`YamlDictionaryLoader_Load_Aliases_ShareTheNamedNode` and `ConfigFile_Load_Aliases_ReadAsTheNamedNode` (requirement
`DictionaryMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_KeepsScalarText**: A number, a hexadecimal number, a boolean word, and an underscored number are read as the
text that was written, and a depth written as `0x3`, `0o3`, `1_0`, `3.0` or `+3` is refused as a depth, confirming that
SharpYaml presents the text of each scalar rather than a converted value. This scenario is verified by
`YamlDictionaryLoader_Load_ScalarValues_KeepWrittenText` and `ConfigFile_Load_DepthWrittenAnotherWay_IsRefused`
(requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_MergeKeyIsOrdinaryKey**: An entry whose first field is `<<: *base` is not expanded: the key is an ordinary
key and is refused as an unknown key, in a dictionary file and as an unknown job key in a configuration file. This
scenario is verified by `YamlDictionaryLoader_Load_MergeKey_IsNotExpanded` and `ConfigFile_Load_MergeKey_IsNotExpanded`
(requirement `DictionaryMark-OTS-SharpYaml-ParseYaml`).

**ConfigFile_Load_DefaultsAndTables_ParsesAllKeys**: `ConfigFile.Load` is called with a configuration file that has
every formatting key and a table, confirming that SharpYaml parses the mappings, sequences and scalars of a
configuration. This scenario is tested by `ConfigFile_Load_DefaultsAndTables_ParsesAllKeys` (requirement
`DictionaryMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_ReportsSyntaxError**: A flow sequence that is never closed fails with a `YamlException` whose message is the
reason alone and whose inner exception is the SharpYaml failure; a configuration file with invalid YAML is reported as
invalid YAML naming the file. These scenarios are verified by
`YamlDictionaryLoader_Load_SyntaxError_ThrowsYamlExceptionWithReasonOnly` and
`ConfigFile_Load_InvalidYaml_ThrowsNamingFile` (requirement `DictionaryMark-OTS-SharpYaml-Events`).

**SharpYaml_ReportsRepeatedKeys**: A key given twice in a mapping is refused, whether the repeat is plain, quoted,
written through an alias, nested, in a flow mapping, or a sequence key; keys that differ by tag or
by shape are not repeated keys. These scenarios are verified by
`YamlDictionaryLoader_Load_RepeatedKey_ThrowsYamlException`,
`YamlDictionaryLoader_Load_KeysThatDiffer_AreNotRepeatedKeys` and `ConfigFile_Load_RepeatedKey_ThrowsInvalidYaml`
(requirement `DictionaryMark-OTS-SharpYaml-Events`).

**SharpYaml_ReportsUnknownAlias**: An alias with no matching anchor fails, as a value and as a key. These scenarios are
verified by `YamlDictionaryLoader_Load_UnknownAnchor_ThrowsYamlException` and
`ConfigFile_Load_UnknownAnchor_ThrowsInvalidYaml` (requirement `DictionaryMark-OTS-SharpYaml-Events`).

**SharpYaml_RefusesSecondDocumentAndBadTags**: A second document is refused where it starts, whether valid, empty or
malformed, because SharpYaml's tree loader ignores it; a tag outside the Core schema, and a Core tag that does not fit
its value, fail with a reason, because the tree loader does not check tags. These scenarios are verified by
`YamlDictionaryLoader_Load_SecondDocument_ThrowsYamlExceptionAtItsStart`,
`YamlDictionaryLoader_Load_TagOutsideCoreSchema_ThrowsYamlException`,
`YamlDictionaryLoader_Load_CoreTagNotMatchingValue_ThrowsYamlException`,
`ConfigFile_Load_SecondDocument_ThrowsInvalidYaml`, `ConfigFile_Load_TagOutsideCoreSchema_ThrowsInvalidYaml` and
`ConfigFile_Load_CoreTagNotMatchingValue_ThrowsInvalidYaml` (requirement `DictionaryMark-OTS-SharpYaml-Events`).

**SharpYaml_RefusesControlCharacters**: A control character outside the YAML character set, in plain text and in a
quoted scalar, fails the load. These scenarios are verified by
`YamlDictionaryLoader_Load_ControlCharacter_ThrowsYamlException` and
`ConfigFile_Load_ControlCharacter_ThrowsInvalidYaml` (requirement `DictionaryMark-OTS-SharpYaml-Events`).

**SharpYaml_RefusesNestingBeyondLimit**: With the nesting limit of 64 levels, a value that makes the document 64 levels
deep is read and a value that makes it 65 levels deep fails with a reason that names the limit. These scenarios are
verified by `YamlDictionaryLoader_Load_NestingBeyondLimit_ThrowsYamlException` and
`ConfigFile_Load_NestingBeyondLimit_ThrowsInvalidYaml` (requirement `DictionaryMark-OTS-SharpYaml-Limits`).

**SharpYaml_RefusesAliasExpansionBeyondLimit**: Forty levels of aliases, each repeating the level below ten times, fail
with a reason that names the limit of 100,000 nodes instead of building millions of nodes. This scenario is verified by
`YamlDictionaryLoader_Load_AliasBomb_ThrowsYamlException` and `ConfigFile_Load_AliasBomb_ThrowsInvalidYaml` (requirement
`DictionaryMark-OTS-SharpYaml-Limits`).

**SharpYaml_RefusesRecursiveAlias**: A collection that contains itself through an alias fails instead of recursing. This
scenario is verified by `YamlDictionaryLoader_Load_RecursiveAlias_ThrowsYamlException` (requirement
`DictionaryMark-OTS-SharpYaml-Limits`).
