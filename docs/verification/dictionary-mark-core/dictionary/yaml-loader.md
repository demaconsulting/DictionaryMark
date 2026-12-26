### YamlDictionaryLoader

#### Verification Approach

`YamlDictionaryLoader` is a public `static` class whose behavior depends on the file system and the `YamlDotNet`
library; it reports every syntax or structure problem of a file as a `DictionaryFormatException` (which derives from
`FormatException`, names the file in `FilePath` and keeps the parser's error as its inner exception), so a caller never
sees a YamlDotNet type. Tests create temporary YAML files with controlled content using `Path.GetTempFileName`, invoke
`YamlDictionaryLoader.Load` or `LoadDeprecated` (by path, or with the bytes of a file for the content overloads), and
assert on the returned entry list or on the expected exception type, `FilePath` and message. The constructors of
`DictionaryFormatException` are verified in the same test class. The file system and `YamlDotNet` run with their real
implementations; no mocking or stubbing is used.

#### Test Environment

Tests create temporary files using `Path.GetTempFileName` and delete them in `finally` blocks after each test; two
exception scenarios pass bytes to a content overload with a file path in the temporary folder that is never created.
No other environment setup beyond the standard test runner is required.

#### Acceptance Criteria

- All unit tests in `YamlDictionaryLoaderTests.cs` pass with zero failures.
- All requirements linked to the `YamlDictionaryLoader` unit have at least one passing test scenario.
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

**YamlDictionaryLoader_Load_NestedYaml_ThrowsDictionaryFormatException**: Verifies that a YAML file
containing a nested mapping with an unsupported key causes `Load` to throw
`DictionaryFormatException`, confirming that invalid entry objects are rejected as invalid structure.
This scenario is tested by `YamlDictionaryLoader_Load_NestedYaml_ThrowsDictionaryFormatException`.

**YamlDictionaryLoader_Load_ListYaml_ThrowsDictionaryFormatException**: Verifies that a YAML file
whose root node is a sequence rather than a mapping causes `Load` to throw `DictionaryFormatException`,
confirming that non-mapping root nodes are rejected. This scenario is tested by
`YamlDictionaryLoader_Load_ListYaml_ThrowsDictionaryFormatException`.

**YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry**: Verifies that a YAML file containing a
single key-value pair returns a list with exactly one `DictionaryEntry` bearing the correct term and
definition, confirming correct parsing at the minimum non-empty input size. This scenario is tested by
`YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry`.

**YamlDictionaryLoader_Load_NullFilePath_ThrowsArgumentNullException**: Verifies that passing `null`
as the `filePath` argument causes `Load` to throw `ArgumentNullException`, confirming that the method
enforces a non-null precondition. This scenario is tested by
`YamlDictionaryLoader_Load_NullFilePath_ThrowsArgumentNullException`.

**YamlDictionaryLoader_Load_DuplicateKey_ThrowsDictionaryFormatException**: Verifies that a YAML file
containing two entries with the same key (case-insensitive, e.g., `"Term1"` and `"term1"`) causes `Load`
to throw `DictionaryFormatException`, confirming that duplicate keys within the same file are rejected.
This scenario is tested by `YamlDictionaryLoader_Load_DuplicateKey_ThrowsDictionaryFormatException`.

**YamlDictionaryLoader_Load_PlainString_HasDefaultMetadata**: A plain string yields the default
`pos` and visibility. This scenario is tested by
`YamlDictionaryLoader_Load_PlainString_HasDefaultMetadata`.

**YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields**: An object entry's fields are read. This
scenario is tested by `YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields`.

**YamlDictionaryLoader_Load_PosString_VisibleString_Accepted**: A single-string `pos` and a string
`visible` are accepted. This scenario is tested by
`YamlDictionaryLoader_Load_PosString_VisibleString_Accepted`.

**YamlDictionaryLoader_Load_VariantsAsSingleString_IsOneVariant**: A `variants` value written as one
string (`" priming  pump "`) is accepted as a single variant, whitespace-normalized to `priming pump`,
because `variants` is one string or a list of strings. This scenario is tested by
`YamlDictionaryLoader_Load_VariantsAsSingleString_IsOneVariant`.

**YamlDictionaryLoader_Load_UnquotedNumbersAndBooleans_ReadAsText**: Unquoted numbers and booleans are accepted as
approved-term values and kept as written: `Answer: 42` gives the definition `42`, an object `definition: true`
the definition `true`, and `variants: [3.14, false]` the variants `3.14` and `false`. This confirms the
backward-compatible scalar rule kept by owner decision. This scenario is tested by
`YamlDictionaryLoader_Load_UnquotedNumbersAndBooleans_ReadAsText`.

**YamlDictionaryLoader_LoadDeprecated_UnquotedNumbersAndBooleans_ReadAsText**: `old: { use: 2024, where: true }`
loads one deprecated entry with the use `2024` and the where `true`. This scenario is tested by
`YamlDictionaryLoader_LoadDeprecated_UnquotedNumbersAndBooleans_ReadAsText`.

**YamlDictionaryLoader_Load_VariantsAsMapping_ThrowsNamingStringOrList**: A `variants` value written as
a mapping is rejected with a `DictionaryFormatException` whose message names the term (`Term 'prime'`)
and both accepted shapes (`'variants' must be a string or a list of strings`). This scenario is tested by
`YamlDictionaryLoader_Load_VariantsAsMapping_ThrowsNamingStringOrList`.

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

**YamlDictionaryLoader_Load_MalformedYaml_ThrowsDictionaryFormatExceptionWithParserCause**: Loading the bytes
`Alpha: [unclosed` must throw `DictionaryFormatException` whose `FilePath` is the full path of the file, whose inner
exception is YamlDotNet's `YamlException`, and whose message starts with
`File '{full path}' is not valid YAML at line 2, column 1: ` and ends with the parser's message. This scenario is
tested by
`YamlDictionaryLoader_Load_MalformedYaml_ThrowsDictionaryFormatExceptionWithParserCause`.

**YamlDictionaryLoader_LoadDeprecated_MissingUse_ExceptionNamesFile**: Loading a deprecated term without `use` must
throw `DictionaryFormatException` whose `FilePath` is the full path of the file and whose message is exactly
`Deprecated term 'old' in '{path}' must have a non-empty 'use' value.` This scenario is tested by
`YamlDictionaryLoader_LoadDeprecated_MissingUse_ExceptionNamesFile`.

**DictionaryFormatException_Constructors_KeepMessageFileAndCause**: The parameterless, message, message-and-cause and
message-file-and-cause constructors must keep the message, the file path (null when not given) and the inner
exception. This scenario is tested by `DictionaryFormatException_Constructors_KeepMessageFileAndCause`.
