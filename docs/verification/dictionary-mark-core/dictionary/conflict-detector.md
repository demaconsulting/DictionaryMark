### ConflictDetector

#### Verification Approach

`ConflictDetector` is a `static` class with no external dependencies beyond `DictionaryEntry`, which is a
simple immutable data model with no side effects. Tests construct `DictionaryEntry` arrays inline with
controlled term and definition values and pass them directly to `ConflictDetector.Detect`. No mocking or
stubbing is required because all behavior is self-contained within the method.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests in `ConflictDetectorTests.cs` pass with zero failures.
- No tests are skipped or marked as expected failures.

#### Test Scenarios

**ConflictDetector_Detect_NoEntries_ReturnsEmpty**: Verifies that passing an empty entry collection to
`Detect` produces an empty result list, confirming the base-case behavior when there is nothing to scan.
This scenario is tested by `ConflictDetector_Detect_NoEntries_ReturnsEmpty`.

**ConflictDetector_Detect_UniqueTerms_ReturnsEmpty**: Verifies that two entries with distinct terms
produce no conflict messages, confirming that the detector does not generate false positives when all
terms are unique. This scenario is tested by `ConflictDetector_Detect_UniqueTerms_ReturnsEmpty`.

**ConflictDetector_Detect_ExactDuplicate_ReturnsEmpty**: Verifies that two entries with the same term
and the same definition produce no conflict messages, confirming that identical deduplication is
explicitly allowed and is not treated as a conflict. This scenario is tested by
`ConflictDetector_Detect_ExactDuplicate_ReturnsEmpty`.

**ConflictDetector_Detect_SameTermDifferentDefinition_ReturnsConflict**: Verifies that two entries
sharing the same term but with different definitions produce exactly one conflict message containing the
term name, confirming the primary conflict-detection path. This scenario is tested by
`ConflictDetector_Detect_SameTermDifferentDefinition_ReturnsConflict`.

**ConflictDetector_Detect_CaseInsensitiveConflict_Detected**: Verifies that entries with the same term
in different letter cases (e.g., `"term1"` and `"TERM1"`) but with different definitions are reported as
conflicting, confirming that term comparison is case-insensitive. This scenario is tested by
`ConflictDetector_Detect_CaseInsensitiveConflict_Detected`.

**ConflictDetector_Detect_MultipleConflicts_ReturnsAll**: Verifies that when two independent conflicting
term pairs are present, both conflicts are reported, confirming that conflict detection is not limited to
the first conflict found. This scenario is tested by
`ConflictDetector_Detect_MultipleConflicts_ReturnsAll`.

**ConflictDetector_Detect_NullEntries_ThrowsArgumentNullException**: Verifies that passing `null` as
the `entries` argument causes `Detect` to throw `ArgumentNullException`, confirming that the method
enforces a non-null precondition. This scenario is tested by
`ConflictDetector_Detect_NullEntries_ThrowsArgumentNullException`.

**ConflictDetector_Detect_IdenticalRichEntries_ReturnsEmpty**: Identical rich duplicates are not
conflicts. This scenario is tested by `ConflictDetector_Detect_IdenticalRichEntries_ReturnsEmpty`.

**ConflictDetector_Detect_DifferingField_ReportsFieldAndBothSources**: A difference in definition,
pos, variants or visible is reported naming the field and both sources. This scenario is tested by
`ConflictDetector_Detect_DifferingField_ReportsFieldAndBothSources`.

**ConflictDetector_Detect_SeveralFields_ListsInFixedOrder**: Several differing fields are listed in
a fixed order. This scenario is tested by `ConflictDetector_Detect_SeveralFields_ListsInFixedOrder`.

**ConflictDetector_Detect_InputOrder_DoesNotChangeResult**: Input order does not change the result.
This scenario is tested by `ConflictDetector_Detect_InputOrder_DoesNotChangeResult`.

**ConflictDetector_Detect_TiedSourcesInEitherOrder_GiveIdenticalMessages**: Three approved and two deprecated entries
of one term, all without a source, give identical messages whether they are passed in order or reversed, and the
messages name the first entry of the total order (term `API` before `api`, `Bench mode` before `bench mode`) with
`<unknown>` sources. This is the boundary where ordering by source alone would leave the result to the input order.
This scenario is tested by `ConflictDetector_Detect_TiedSourcesInEitherOrder_GiveIdenticalMessages`.

**ConflictDetector_Detect_HiddenEntry_StillConflicts**: Hidden entries take part in conflict
detection. This scenario is tested by `ConflictDetector_Detect_HiddenEntry_StillConflicts`.

**ConflictDetector_Detect_DeprecatedDiffer_ReportsUseAndWhere**: Differing deprecated entries are
reported. This scenario is tested by `ConflictDetector_Detect_DeprecatedDiffer_ReportsUseAndWhere`.

**ConflictDetector_Detect_DeprecatedIdentical_ReturnsEmpty**: Identical deprecated duplicates are
not conflicts. This scenario is tested by
`ConflictDetector_Detect_DeprecatedIdentical_ReturnsEmpty`.

**ConflictDetector_Detect_NoSource_RendersUnknown**: A missing source renders as `<unknown>`. This
scenario is tested by `ConflictDetector_Detect_NoSource_RendersUnknown`.

**ConflictDetector_Detect_TermsDifferingOnlyInWhitespace_AreComparedAsOneTerm**: Three approved entries
`API Key` (a.yaml), `  API   Key ` (b.yaml) and `api<TAB>key` (c.yaml) - spellings that differ only in leading,
trailing and internal whitespace and letter case - are grouped as one term after normalization (trimmed,
whitespace runs collapsed to one space, compared case-insensitively). The differing definition of b.yaml must
give exactly the message `Conflict: term 'API Key' differs in definition between a.yaml and b.yaml.`, naming
the term as written in the first entry by source; c.yaml, identical to a.yaml, is not a conflict. This
scenario is tested by `ConflictDetector_Detect_TermsDifferingOnlyInWhitespace_AreComparedAsOneTerm`.

**ConflictDetector_Detect_IdenticalAfterWhitespaceNormalization_NoConflict**: The entries `Test Mode` and
` test  mode` with the same definition must give no conflict, because they are one term after normalization
and identical. This scenario is tested by
`ConflictDetector_Detect_IdenticalAfterWhitespaceNormalization_NoConflict`.

**ConflictDetector_Detect_DeprecatedTermsDifferingOnlyInWhitespace_AreComparedAsOneTerm**: The deprecated
entries `bench mode` (use `Test Mode`) and `bench   mode` (use `Other`) must be grouped as one term and give
exactly `Conflict: deprecated term 'bench mode' differs in use between a.yaml and b.yaml.` This scenario is
tested by `ConflictDetector_Detect_DeprecatedTermsDifferingOnlyInWhitespace_AreComparedAsOneTerm`.
