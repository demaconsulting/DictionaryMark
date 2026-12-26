### MarkdownFormatter

#### Verification Approach

`MarkdownFormatter` is a `static` class with no external I/O dependencies. Tests construct
`DictionaryEntry` arrays and `MarkdownOptions` objects inline with controlled values and pass them
directly to `MarkdownFormatter.Format`, asserting on the content and ordering of the returned string.
No mocking or stubbing is required because all behavior is self-contained and deterministic.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests in `MarkdownFormatterTests.cs` pass with zero failures.
- No tests are skipped or marked as expected failures.

#### Test Scenarios

**MarkdownFormatter_Format_BulletsFormat_GeneratesBulletList**: Verifies that `OutputFormat.Bullets`
with two entries produces correctly formatted bullet lines in `- **Term**: Definition` form, confirming
the basic bullet rendering path. This scenario is tested by
`MarkdownFormatter_Format_BulletsFormat_GeneratesBulletList`.

**MarkdownFormatter_Format_BulletsWithSectionHeading_IncludesHeading**: Verifies that bullet format
with `SectionHeading = "Glossary"` and the default `HeadingDepth` of 1 produces a `# Glossary` heading
above the bullet entries, confirming that a level-1 section heading is emitted correctly. This scenario
is tested by `MarkdownFormatter_Format_BulletsWithSectionHeading_IncludesHeading`.

**MarkdownFormatter_Format_TableFormat_GeneratesTable**: Verifies that `OutputFormat.Table` with two
entries produces a complete Markdown table including the header row, alignment row, and data rows,
confirming the basic table rendering path. This scenario is tested by
`MarkdownFormatter_Format_TableFormat_GeneratesTable`.

**MarkdownFormatter_Format_TableWithSectionHeading_IncludesHeading**: Verifies that table format with
`SectionHeading = "Glossary"` and the default `HeadingDepth` of 1 produces a `# Glossary` heading above
the table, confirming that section headings work consistently across output formats. This scenario is
tested by `MarkdownFormatter_Format_TableWithSectionHeading_IncludesHeading`.

**MarkdownFormatter_Format_TableWithCustomHeaders_UsesCustomHeaders**: Verifies that specifying
`TermHeader = "Word"` and `DefinitionHeader = "Meaning"` causes those values to appear as the table
column headers in place of the defaults, confirming that custom header names are honored. This scenario
is tested by `MarkdownFormatter_Format_TableWithCustomHeaders_UsesCustomHeaders`.

**MarkdownFormatter_Format_AlphabeticalSort_SortsEntries**: Verifies that entries supplied in reverse
alphabetical order with `SortOrder.Alphabetical` are reordered so that `"Alpha"` appears before `"Zeta"`
in the output, confirming alphabetical sort behavior. This scenario is tested by
`MarkdownFormatter_Format_AlphabeticalSort_SortsEntries`.

**MarkdownFormatter_Format_FileOrder_PreservesOrder**: Verifies that entries supplied with `"Zeta"`
first and `SortOrder.FileOrder` preserve that original order in the output, confirming that file-order
sort does not reorder entries. This scenario is tested by
`MarkdownFormatter_Format_FileOrder_PreservesOrder`.

**MarkdownFormatter_Format_TableWithPipeInValue_EscapesPipe**: Verifies that pipe characters (`|`) in
term and definition values are replaced with `\|` in table output, confirming that the cell escaping prevents
malformed Markdown table cells. This scenario is tested by
`MarkdownFormatter_Format_TableWithPipeInValue_EscapesPipe`.

**MarkdownFormatter_Format_BackslashBeforePipeInTable_PipeStaysEscaped**: Verifies that a run of n backslashes
directly before a pipe in a table cell becomes 2n backslashes followed by `\|` (`a\|b` is written `a\\\|b` and
`c\\|d` is written `c\\\\\|d`), that a plain pipe becomes `\|`, and that a backslash elsewhere (`g\h`) is kept as
written, so the pipe stays escaped and cannot split the cell. This scenario is tested by
`MarkdownFormatter_Format_BackslashBeforePipeInTable_PipeStaysEscaped`.

**MarkdownFormatter_Format_BackslashRunsInTable_ExactCellText**: Verifies the exact cell text for backslash runs with
and without a pipe after them, at the start, in the middle and at the end of a value: a run with no pipe after it
(`\\\`, `a\\\b`, a trailing `\`, or a run with a space before the pipe) is kept unchanged, while a run directly before a
pipe is doubled and followed by `\|` (`a\\\|b` is written `a\\\\\\\|b` and `\|\|` is written `\\\|\\\|`). This scenario
is tested by `MarkdownFormatter_Format_BackslashRunsInTable_ExactCellText`.

**MarkdownFormatter_Format_HugeBackslashRunInTable_EscapedQuicklyAndExactly**: Verifies that a table cell holding a run
of 4 M backslashes is escaped within a generous 30-second bound that a quadratic escape cannot meet (a backtracking
regular expression took minutes on 3 MB), and that the output is exact: the run is kept unchanged when no pipe follows
it and doubled before `\|` when one does. This scenario is tested by
`MarkdownFormatter_Format_HugeBackslashRunInTable_EscapedQuicklyAndExactly`.

**MarkdownFormatter_Format_MultilineValuesInBullets_StayOnOneLine**: Verifies that an approved term with a CR LF and a
definition with LF, CR, U+2028 and indentation after a break are written as one bullet line, each break with the white
space around it replaced by one space. This scenario is tested by
`MarkdownFormatter_Format_MultilineValuesInBullets_StayOnOneLine`.

**MarkdownFormatter_Format_MultilineValuesInTable_StayOnOneRow**: Verifies that a definition written as a YAML literal
block (`Application\nProgramming\nInterface\n`) is written as one table row, `| API | Application Programming
Interface |`, with no stray space from the final line break and no extra rows. This scenario is tested by
`MarkdownFormatter_Format_MultilineValuesInTable_StayOnOneRow`.

**MarkdownFormatter_FormatDeprecated_MultilineValuesInBullets_StayOnOneLine**: Verifies that line breaks in a
deprecated term, use and where become one space, giving one bullet line. This scenario is tested by
`MarkdownFormatter_FormatDeprecated_MultilineValuesInBullets_StayOnOneLine`.

**MarkdownFormatter_FormatDeprecated_MultilineValuesInTable_StayOnOneRow**: Verifies that line breaks in a deprecated
term, use and where (LF, U+0085 and U+2029) become one space, giving one table row below the header and separator.
This scenario is tested by `MarkdownFormatter_FormatDeprecated_MultilineValuesInTable_StayOnOneRow`.

**MarkdownFormatter_Format_DuplicateEntries_DeduplicatesKeepingFirst**: Verifies that when two entries
share the same term (case-insensitive) but have different definitions, only the first definition appears
in the output and the second is discarded, confirming that deduplication keeps the first occurrence.
This scenario is tested by `MarkdownFormatter_Format_DuplicateEntries_DeduplicatesKeepingFirst`.

**MarkdownFormatter_Format_EmptyEntries_ReturnsEmptyOutput**: Verifies that an empty entry list with
bullet format and no section heading produces no entry lines - empty or whitespace-only output - rather
than an error or an `N/A` row (the `N/A` row is for table output only), confirming graceful handling of
the empty-input case. This scenario is tested by
`MarkdownFormatter_Format_EmptyEntries_ReturnsEmptyOutput`.

**MarkdownFormatter_Format_EmptyTableEntries_EmitsNaRow**: Verifies that an empty entry list with table
format produces a `| N/A | N/A |` placeholder data row rather than an empty table body, confirming that
a structurally valid non-empty table is always emitted. This scenario is tested by
`MarkdownFormatter_Format_EmptyTableEntries_EmitsNaRow`.

**MarkdownFormatter_Format_HeadingDepth1_EmitsLevelOneHeading**: Verifies that `HeadingDepth = 1` with
`SectionHeading = "Glossary"` produces `# Glossary` and not `## Glossary`, confirming that the heading
level is applied correctly at the minimum depth. This scenario is tested by
`MarkdownFormatter_Format_HeadingDepth1_EmitsLevelOneHeading`.

**MarkdownFormatter_Format_HeadingDepth2_EmitsLevelTwoHeading**: Verifies that `HeadingDepth = 2` with
`SectionHeading = "Glossary"` produces `## Glossary` and not `### Glossary`, confirming that the heading
level is applied correctly at depth 2. This scenario is tested by
`MarkdownFormatter_Format_HeadingDepth2_EmitsLevelTwoHeading`.

**MarkdownFormatter_Format_HeadingDepth6_EmitsLevelSixHeading**: Verifies that `HeadingDepth = 6` with
`SectionHeading = "Glossary"` produces `###### Glossary`, confirming that the maximum heading depth is
rendered correctly and clamping to the valid range of 1–6 does not corrupt the output. This scenario is
tested by `MarkdownFormatter_Format_HeadingDepth6_EmitsLevelSixHeading`.

**MarkdownFormatter_Format_InvisibleEntry_IsOmitted**: Invisible entries are not rendered. This
scenario is tested by `MarkdownFormatter_Format_InvisibleEntry_IsOmitted`.

**MarkdownFormatter_Format_Metadata_IsNotRendered**: `pos` and `variants` are not rendered. This
scenario is tested by `MarkdownFormatter_Format_Metadata_IsNotRendered`.

**MarkdownFormatter_FormatDeprecated_TableWithWhere_HasThreeColumns**: The `where` column appears
when any entry has a value. This scenario is tested by
`MarkdownFormatter_FormatDeprecated_TableWithWhere_HasThreeColumns`.

**MarkdownFormatter_FormatDeprecated_TableWithoutWhere_HasTwoColumns**: The `where` column is
omitted otherwise. This scenario is tested by
`MarkdownFormatter_FormatDeprecated_TableWithoutWhere_HasTwoColumns`.

**MarkdownFormatter_FormatDeprecated_CustomHeaders_AreUsed**: Custom headers are used. This scenario
is tested by `MarkdownFormatter_FormatDeprecated_CustomHeaders_AreUsed`.

**MarkdownFormatter_FormatDeprecated_BulletsAndPipes_AreRendered**: Deprecated bullets render exactly as
`- **{Term}**: {Use}` with the optional ` (where: {Where})` suffix, and pipe characters in a deprecated
table's cells are escaped as `\|`. Pipe escaping applies to table cells only: bullet text is written as is,
by design, so this scenario checks escaping on the table output. This scenario is tested by
`MarkdownFormatter_FormatDeprecated_BulletsAndPipes_AreRendered`.

**MarkdownFormatter_FormatDeprecated_Empty_HasNotApplicableRow**: An empty list yields an `N/A` row.
This scenario is tested by `MarkdownFormatter_FormatDeprecated_Empty_HasNotApplicableRow`.

**MarkdownFormatter_Format_TableWithColumnWidths_ProportionalSeparator**: Verifies that weights 25 and 75
give exactly 25 and 75 dashes directly after the header row, with the `:` markers kept. This scenario is
tested by `MarkdownFormatter_Format_TableWithColumnWidths_ProportionalSeparator`.

**MarkdownFormatter_Format_NonPositiveColumnWidths_ThrowsArgumentException**: Verifies that a terms table
with the widths `0,0` (a total of zero), `-1,2` or `0,100` is rejected with an `ArgumentException` whose
message starts with `Column widths must be positive integers, but {width} was given.` and whose `ParamName`
is `options`, before any separator is built (boundary: zero is rejected; see the TableJob boundary test for
`1`). This scenario is tested by `MarkdownFormatter_Format_NonPositiveColumnWidths_ThrowsArgumentException`
(one case per width list).

**MarkdownFormatter_FormatDeprecated_NonPositiveColumnWidths_ThrowsArgumentException**: Verifies that a
deprecated table with the widths `0,0,0` is rejected, and that `20,50,0` is rejected even for entries without
a `where` value, whose table drops the Where column and so would not use the zero weight. This scenario is
tested by `MarkdownFormatter_FormatDeprecated_NonPositiveColumnWidths_ThrowsArgumentException`.

**MarkdownFormatter_Format_BulletsWithNonPositiveWidths_IgnoresWidths**: Verifies that bullet output with the
widths `0,-1` (approved) and `0,0,0` (deprecated) does not throw and equals the bullet output without widths,
because bullet output ignores every width. This scenario is tested by
`MarkdownFormatter_Format_BulletsWithNonPositiveWidths_IgnoresWidths`.

**MarkdownOptions_ColumnWidths_IsCopied**: Verifies that changing the caller's width list after building the options
changes neither `ColumnWidths` nor the separator of the formatted table (a defensive check of the immutable options).
This scenario is tested by `MarkdownOptions_ColumnWidths_IsCopied`.

**MarkdownFormatter_Format_TableWithSmallWeight_UsesMinimumThreeDashes**: Verifies the boundary cases
`1,1000` (the minimum of 3 dashes wins, giving 3 and 100) and `1,2` (rounded to 33 and 67). This
scenario is tested by `MarkdownFormatter_Format_TableWithSmallWeight_UsesMinimumThreeDashes`.

**MarkdownFormatter_Format_TableWithoutColumnWidths_UsesDefaultSeparator**: Verifies that a table without
widths is byte-for-byte the default output. This scenario is tested by
`MarkdownFormatter_Format_TableWithoutColumnWidths_UsesDefaultSeparator`. The existing exact-string tests
of the default table and deprecated table also guard this.

**MarkdownFormatter_Format_BulletsWithColumnWidths_Unchanged**: Verifies that bullet output with
(mismatched) widths is identical to bullet output without widths. This scenario is tested by
`MarkdownFormatter_Format_BulletsWithColumnWidths_Unchanged`.

**MarkdownFormatter_FormatDeprecated_WithWhereAndWidths_UsesThreeWeights**: Verifies that a deprecated
table with a Where column uses all three weights (20, 50, 30 dashes). This scenario is tested by
`MarkdownFormatter_FormatDeprecated_WithWhereAndWidths_UsesThreeWeights`.

**MarkdownFormatter_FormatDeprecated_WithoutWhereAndWidths_RescalesFirstTwo**: Verifies that without a
Where column the third weight is dropped and 20:50 is rescaled to 29:71. This scenario is tested by
`MarkdownFormatter_FormatDeprecated_WithoutWhereAndWidths_RescalesFirstTwo`.

**MarkdownFormatter_Format_ColumnWidthCountMismatch_ThrowsArgumentException**: Verifies the defensive
contract: three widths for a terms table and two for a deprecated table throw `ArgumentException`. This
scenario is tested by `MarkdownFormatter_Format_ColumnWidthCountMismatch_ThrowsArgumentException`.
