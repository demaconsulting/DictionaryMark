### YamlDictionaryLoader

#### Verification Approach

`YamlDictionaryLoader` is a `static` class whose behavior depends on the file system and the
`SharpYaml` library. Tests create temporary YAML files with controlled content using
`Path.GetTempFileName`, invoke `YamlDictionaryLoader.Load`, and assert on the returned entry list or the
expected exception type. The file system and `SharpYaml` run with their real implementations; no
mocking or stubbing is used.

#### Test Environment

Tests create temporary files using `Path.GetTempFileName` and delete them in `finally` blocks after each
test. No other environment setup beyond the standard test runner is required.

#### Acceptance Criteria

- All unit tests in `YamlDictionaryLoaderTests.cs` pass with zero failures.
- No tests are skipped or marked as expected failures.

#### Test Scenarios

**YamlDictionaryLoader_Load_ValidFlatYaml_ReturnsEntries**: Verifies that a YAML file containing two
flat key-value pairs is loaded into two `DictionaryEntry` objects in file order with correct term and
definition values, confirming the primary success path. This scenario is tested by
`YamlDictionaryLoader_Load_ValidFlatYaml_ReturnsEntries`.

**YamlDictionaryLoader_Load_EmptyFile_ReturnsEmptyList**: Verifies that loading an empty YAML file
returns an empty list rather than throwing, confirming that the absence of entries is a valid input.
This scenario is tested by `YamlDictionaryLoader_Load_EmptyFile_ReturnsEmptyList`.

**YamlDictionaryLoader_Load_NonExistentFile_ThrowsFileNotFoundException**: Verifies that loading a
path that does not exist on disk causes `Load` to throw `FileNotFoundException`, confirming that I/O
errors from the file system are surfaced to the caller as documented. This scenario is tested by
`YamlDictionaryLoader_Load_NonExistentFile_ThrowsFileNotFoundException`.

**YamlDictionaryLoader_Load_NestedYaml_ThrowsInvalidOperationException**: Verifies that a YAML file
containing a nested mapping with an unsupported key causes `Load` to throw
`InvalidOperationException`, confirming that invalid entry objects are rejected as invalid structure.
This scenario is tested by `YamlDictionaryLoader_Load_NestedYaml_ThrowsInvalidOperationException`.

**YamlDictionaryLoader_Load_ListYaml_ThrowsInvalidOperationException**: Verifies that a YAML file
whose root node is a sequence rather than a mapping causes `Load` to throw `InvalidOperationException`,
confirming that non-mapping root nodes are rejected. This scenario is tested by
`YamlDictionaryLoader_Load_ListYaml_ThrowsInvalidOperationException`.

**YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry**: Verifies that a YAML file containing a
single key-value pair returns a list with exactly one `DictionaryEntry` bearing the correct term and
definition, confirming correct parsing at the minimum non-empty input size. This scenario is tested by
`YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry`.

**YamlDictionaryLoader_Load_NullFilePath_ThrowsArgumentNullException**: Verifies that passing `null`
as the `filePath` argument causes `Load` to throw `ArgumentNullException`, confirming that the method
enforces a non-null precondition. This scenario is tested by
`YamlDictionaryLoader_Load_NullFilePath_ThrowsArgumentNullException`.

**YamlDictionaryLoader_Load_DuplicateKey_ThrowsInvalidOperationException**: Verifies that a YAML file
containing two entries with the same key (case-insensitive, e.g., `"Term1"` and `"term1"`) causes `Load`
to throw `InvalidOperationException`, confirming that duplicate keys within the same file are rejected.
This scenario is tested by `YamlDictionaryLoader_Load_DuplicateKey_ThrowsInvalidOperationException`.

**YamlDictionaryLoader_Load_PlainString_HasDefaultMetadata**: A plain string yields the default
`pos` and visibility. This scenario is tested by
`YamlDictionaryLoader_Load_PlainString_HasDefaultMetadata`.

**YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields**: An object entry's fields are read. This
scenario is tested by `YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields`.

**YamlDictionaryLoader_Load_PosString_Accepted**: A single-string `pos` and a plain boolean `visible` are accepted.
This scenario is tested by `YamlDictionaryLoader_Load_PosString_Accepted`.

**YamlDictionaryLoader_Load_VisibleCoreBoolean_IsRead**, **YamlDictionaryLoader_Load_VisibleNotCoreBoolean_Throws**
and **YamlDictionaryLoader_Load_NullSpellings_FollowTheCoreSchema**: `visible` is read only when it is plain and one of
`true`, `True`, `TRUE`, `false`, `False`, `FALSE` (with no tag or `!!bool`); `tRuE`, `yes`, `on`, `1`, a quoted value,
a padded value, a `!!str` tagged value, and a null are refused naming the term and file; `Null` and `NULL` are nulls
(so refused as a definition) and `nULL` is text. These scenarios are tested by the tests of the same names.

**YamlDictionaryLoader_Load_Term_IsWhitespaceNormalized**: Terms are whitespace-normalized. This
scenario is tested by `YamlDictionaryLoader_Load_Term_IsWhitespaceNormalized`.

**YamlDictionaryLoader_Load_EmptyDefinitionString_ThrowsNamingTermAndFile**: An empty plain-string
definition is an error naming the term and file. This scenario is tested by
`YamlDictionaryLoader_Load_EmptyDefinitionString_ThrowsNamingTermAndFile`.

**YamlDictionaryLoader_Load_NullValue_Throws**: Null values are errors. This scenario is tested by
`YamlDictionaryLoader_Load_NullValue_Throws`.

**YamlDictionaryLoader_Load_ObjectWithoutDefinition_Throws**: A missing or empty object `definition`
is an error regardless of `visible`. This scenario is tested by
`YamlDictionaryLoader_Load_ObjectWithoutDefinition_Throws`.

**YamlDictionaryLoader_Load_UnknownKey_Throws**: Unknown keys are rejected. This scenario is tested
by `YamlDictionaryLoader_Load_UnknownKey_Throws`.

**YamlDictionaryLoader_Load_InvalidFieldValue_Throws**: Invalid `pos`, `variants` or `visible`
values are rejected. This scenario is tested by `YamlDictionaryLoader_Load_InvalidFieldValue_Throws`.

**YamlDictionaryLoader_Load_EmptyTerm_Throws**: An empty term is rejected. This scenario is tested
by `YamlDictionaryLoader_Load_EmptyTerm_Throws`.

**YamlDictionaryLoader_Load_SequenceValue_Throws**: A sequence value is rejected. This scenario is
tested by `YamlDictionaryLoader_Load_SequenceValue_Throws`.

**YamlDictionaryLoader_LoadDeprecated_ValidEntries_ReturnsEntries**: Valid deprecated entries load.
This scenario is tested by `YamlDictionaryLoader_LoadDeprecated_ValidEntries_ReturnsEntries`.

**YamlDictionaryLoader_LoadDeprecated_Invalid_Throws**: A missing `use`, unknown key or non-object
value is rejected. This scenario is tested by `YamlDictionaryLoader_LoadDeprecated_Invalid_Throws`.

**YamlDictionaryLoader_Load_Content_EqualsPathOverload**: Test that loading approved terms from the bytes of a file
gives the same entries as loading the file by path, for each supported encoding. This scenario is tested by
`YamlDictionaryLoader_Load_Content_EqualsPathOverload`.

**YamlDictionaryLoader_LoadDeprecated_Content_EqualsPathOverload**: Test that loading deprecated terms from the bytes of
a file gives the same entries as loading the file by path, for each supported encoding. This scenario is tested by
`YamlDictionaryLoader_LoadDeprecated_Content_EqualsPathOverload`.

**SharpYaml_YamlRules (dictionary files)**: A syntax error is a `YamlException` whose message is the reason alone and
whose inner exception is the SharpYaml failure; a key repeated in a mapping (plain, quoted, nested, in a flow mapping,
through an alias, or as a sequence key) is a `YamlException` that begins `Duplicate key`; keys that
differ by tag or by shape are not repeated keys; an alias of an undefined anchor (as a value or as a key) is a
`YamlException`; aliases read as the node they name; scalars keep the text that was written; `<<` is an
ordinary key; a second document, whether valid, empty, malformed, repeating a key or aliasing the first, is a
`YamlException` `Expected 'StreamEnd', got 'DocumentStart'` at the line where it starts, and `---` and `...` markers
around one document are not a second document; a tag outside the Core schema is a `YamlException` that names it
(`Encountered an unresolved tag`); a Core tag that does not match its value is a `YamlException` saying that the tag
does not match the value, while one that matches is accepted and keeps the written text; and a control
character outside the YAML character set is a `YamlException`. These scenarios are tested by
`YamlDictionaryLoader_Load_SyntaxError_ThrowsYamlExceptionWithReasonOnly`,
`YamlDictionaryLoader_Load_RepeatedKey_ThrowsYamlException`,
`YamlDictionaryLoader_Load_KeysThatDiffer_AreNotRepeatedKeys`,
`YamlDictionaryLoader_Load_UnknownAnchor_ThrowsYamlException`, `YamlDictionaryLoader_Load_Aliases_ShareTheNamedNode`,
`YamlDictionaryLoader_Load_ScalarValues_KeepWrittenText`, `YamlDictionaryLoader_Load_MergeKey_IsNotExpanded`,
`YamlDictionaryLoader_Load_SecondDocument_ThrowsYamlExceptionAtItsStart`,
`YamlDictionaryLoader_Load_DocumentMarkers_AreOneDocument`,
`YamlDictionaryLoader_Load_TagOutsideCoreSchema_ThrowsYamlException`,
`YamlDictionaryLoader_Load_CoreTagNotMatchingValue_ThrowsYamlException`,
`YamlDictionaryLoader_Load_CoreTagMatchingValue_KeepsWrittenText`,
`YamlDictionaryLoader_Load_CoreTagsOnCollectionsAndKeys_AreAccepted` and
`YamlDictionaryLoader_Load_ControlCharacter_ThrowsYamlException`.

**SharpYaml_YamlLimits (dictionary files)**: A document nested so that it is 64 levels deep is read and one that is 65
levels deep is a `YamlException` that names the limit; forty levels of aliases that would expand to far more nodes are a
`YamlException` that names 100,000; a collection that contains itself through an alias is a `YamlException`. These
scenarios are tested by `YamlDictionaryLoader_Load_NestingBeyondLimit_ThrowsYamlException`,
`YamlDictionaryLoader_Load_AliasBomb_ThrowsYamlException` and
`YamlDictionaryLoader_Load_RecursiveAlias_ThrowsYamlException`.

**YamlDictionaryLoader_LocationOf_YamlException_ReturnsOneBasedLineAndColumn**: A syntax error (a mapping value that is
not allowed, and an unclosed flow sequence), a repeated key and a second document each raise a `YamlException` whose
`LocationOf` is the one-based line and column of the failure (`2:4`, `3:1`, `3:1` and `2:1` for the four inputs of the
theory), whether the parser or one of the loader's own checks found it. This scenario is tested by
`YamlDictionaryLoader_LocationOf_YamlException_ReturnsOneBasedLineAndColumn`.

**YamlDictionaryLoader_Load_InvalidEntry_ExceptionCarriesTerm**: A theory over every way the loader names a term for an
invalid entry, for approved and deprecated files: an empty definition, a repeated term (the second spelling is named),
an unknown key, a missing definition, a value of the wrong shape, an invalid `visible`, a deprecated entry that is not
an object, has an unknown key, has no `use` or an empty one, and a repeated deprecated term. Each throws an
`InvalidEntryException` whose `Term` is the term, and whose message names it. This scenario is tested by
`YamlDictionaryLoader_Load_InvalidEntry_ExceptionCarriesTerm`; the failures that name no single term (an empty term, a
root that is not a mapping, a key that is not a scalar) are plain `InvalidOperationException`s, tested by
`YamlDictionaryLoader_Load_EmptyTerm_Throws` and `YamlDictionaryLoader_Load_ListYaml_ThrowsInvalidOperationException`.
