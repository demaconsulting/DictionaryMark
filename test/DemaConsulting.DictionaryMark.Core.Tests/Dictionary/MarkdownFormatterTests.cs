// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.DictionaryMark.Dictionary;

namespace DemaConsulting.DictionaryMark.Core.Tests.Dictionary;

/// <summary>
///     Unit tests for the MarkdownFormatter class.
/// </summary>
public class MarkdownFormatterTests
{
    private static readonly DictionaryEntry[] TwoEntries =
    [
        new DictionaryEntry("Alpha", "First letter"),
        new DictionaryEntry("Beta", "Second letter")
    ];

    /// <summary>
    ///     Test that bullet format generates a bullet list.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_BulletsFormat_GeneratesBulletList()
    {
        // Arrange: two entries and bullet format options
        var options = new MarkdownOptions { Format = OutputFormat.Bullets };

        // Act: format the entries as bullets
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: output contains both bullet lines
        Assert.Contains("- **Alpha**: First letter", result);
        Assert.Contains("- **Beta**: Second letter", result);
    }

    /// <summary>
    ///     Test that bullets with section heading includes the heading at default depth (1).
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_BulletsWithSectionHeading_IncludesHeading()
    {
        // Arrange: bullet options with section heading set
        var options = new MarkdownOptions { Format = OutputFormat.Bullets, SectionHeading = "Glossary" };

        // Act: format the entries with a section heading
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: heading at depth 1 present; depth-2 variant absent; bullet content present
        Assert.Contains("# Glossary", result);
        Assert.DoesNotContain("## Glossary", result);
        Assert.Contains("- **Alpha**: First letter", result);
    }

    /// <summary>
    ///     Test that table format generates a Markdown table.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_TableFormat_GeneratesTable()
    {
        // Arrange: two entries and table format options
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act: format the entries as a table
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: header row, alignment row, and data rows are present
        Assert.Contains("| Term | Definition |", result);
        Assert.Contains("| :--- | :--- |", result);
        Assert.Contains("| Alpha | First letter |", result);
        Assert.Contains("| Beta | Second letter |", result);
    }

    /// <summary>
    ///     Test that table with section heading includes the heading at default depth (1).
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_TableWithSectionHeading_IncludesHeading()
    {
        // Arrange: table options with section heading set
        var options = new MarkdownOptions { Format = OutputFormat.Table, SectionHeading = "Glossary" };

        // Act: format the entries as a table with a section heading
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: heading at depth 1 and table header row present
        Assert.Contains("# Glossary", result);
        Assert.Contains("| Term | Definition |", result);
    }

    /// <summary>
    ///     Test that table with custom headers uses those headers.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_TableWithCustomHeaders_UsesCustomHeaders()
    {
        // Arrange: table options with custom column headers
        var options = new MarkdownOptions
        {
            Format = OutputFormat.Table,
            TermHeader = "Word",
            DefinitionHeader = "Meaning"
        };

        // Act: format the entries with custom headers
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: custom header names appear in the output
        Assert.Contains("| Word | Meaning |", result);
    }

    /// <summary>
    ///     Test that alphabetical sort orders entries alphabetically.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_AlphabeticalSort_SortsEntries()
    {
        // Arrange: entries in reverse alphabetical order with alphabetical sort requested
        var entries = new[]
        {
            new DictionaryEntry("Zeta", "Last"),
            new DictionaryEntry("Alpha", "First")
        };
        var options = new MarkdownOptions { Format = OutputFormat.Bullets, SortOrder = SortOrder.Alphabetical };

        // Act: format with alphabetical sorting
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: Alpha appears before Zeta in the output
        var alphaIndex = result.IndexOf("Alpha", StringComparison.Ordinal);
        var zetaIndex = result.IndexOf("Zeta", StringComparison.Ordinal);
        Assert.True(alphaIndex < zetaIndex, "Alpha should come before Zeta in alphabetical order");
    }

    /// <summary>
    ///     Test that file order preserves the original order.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_FileOrder_PreservesOrder()
    {
        // Arrange: entries with Zeta first and file-order sort requested
        var entries = new[]
        {
            new DictionaryEntry("Zeta", "Last"),
            new DictionaryEntry("Alpha", "First")
        };
        var options = new MarkdownOptions { Format = OutputFormat.Bullets, SortOrder = SortOrder.FileOrder };

        // Act: format with file-order sorting
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: Zeta appears before Alpha (original order preserved)
        var zetaIndex = result.IndexOf("Zeta", StringComparison.Ordinal);
        var alphaIndex = result.IndexOf("Alpha", StringComparison.Ordinal);
        Assert.True(zetaIndex < alphaIndex, "Zeta should come before Alpha in file order");
    }

    /// <summary>
    ///     Test that pipe characters in values are escaped in table format.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_TableWithPipeInValue_EscapesPipe()
    {
        // Arrange: entry with pipe characters in both term and definition
        var entries = new[] { new DictionaryEntry("Term|WithPipe", "Def|WithPipe") };
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act: format the entry as a table row
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: pipe characters are escaped with backslash
        Assert.Contains(@"Term\|WithPipe", result);
        Assert.Contains(@"Def\|WithPipe", result);
    }

    /// <summary>
    ///     Test that duplicate entries are deduplicated, keeping the first occurrence.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_DuplicateEntries_DeduplicatesKeepingFirst()
    {
        // Arrange: two entries with the same term (case-insensitive) but different definitions
        var entries = new[]
        {
            new DictionaryEntry("Term1", "First definition"),
            new DictionaryEntry("term1", "Second definition")  // duplicate (case-insensitive)
        };
        var options = new MarkdownOptions { Format = OutputFormat.Bullets };

        // Act: format with deduplication applied
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: only the first definition appears; second is absent
        Assert.Contains("First definition", result);
        Assert.DoesNotContain("Second definition", result);
    }

    /// <summary>
    ///     Test that empty entries produce empty or whitespace-only output.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_EmptyEntries_ReturnsEmptyOutput()
    {
        // Arrange: empty entry list with bullet format
        var options = new MarkdownOptions { Format = OutputFormat.Bullets };

        // Act: format empty entries
        var result = MarkdownFormatter.Format([], options);

        // Assert: output is empty or whitespace-only
        Assert.True(string.IsNullOrWhiteSpace(result) || result == string.Empty);
    }

    /// <summary>
    ///     Test that empty table entries emit a N/A row.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_EmptyTableEntries_EmitsNaRow()
    {
        // Arrange: empty entry list with table format
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act: format empty entries as table
        var result = MarkdownFormatter.Format([], options);

        // Assert: N/A placeholder row is emitted
        Assert.Contains("| N/A | N/A |", result);
    }

    /// <summary>
    ///     Test that HeadingDepth 1 emits a level-1 heading.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_HeadingDepth1_EmitsLevelOneHeading()
    {
        // Arrange: options with section heading at depth 1
        var options = new MarkdownOptions { Format = OutputFormat.Bullets, SectionHeading = "Glossary", HeadingDepth = 1 };

        // Act: format with heading depth 1
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: level-1 heading present; level-2 heading absent
        Assert.Contains("# Glossary", result);
        Assert.DoesNotContain("## Glossary", result);
    }

    /// <summary>
    ///     Test that HeadingDepth 2 emits a level-2 heading.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_HeadingDepth2_EmitsLevelTwoHeading()
    {
        // Arrange: options with section heading at depth 2
        var options = new MarkdownOptions { Format = OutputFormat.Bullets, SectionHeading = "Glossary", HeadingDepth = 2 };

        // Act: format with heading depth 2
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: level-2 heading present; level-3 heading absent
        Assert.Contains("## Glossary", result);
        Assert.DoesNotContain("### Glossary", result);
    }

    /// <summary>
    ///     Test that HeadingDepth 6 emits a level-6 heading.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_HeadingDepth6_EmitsLevelSixHeading()
    {
        // Arrange: options with section heading at depth 6
        var options = new MarkdownOptions { Format = OutputFormat.Bullets, SectionHeading = "Glossary", HeadingDepth = 6 };

        // Act: format with heading depth 6
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: level-6 heading present
        Assert.Contains("###### Glossary", result);
    }

    /// <summary>Test that invisible entries are omitted from bullets and table.</summary>
    [Fact]
    public void MarkdownFormatter_Format_InvisibleEntry_IsOmitted()
    {
        // Arrange: one visible and one hidden entry
        DictionaryEntry[] entries =
        [
            new("Alpha", "First", null, null, true, "a.yaml"),
            new("prime", "Hidden", ["verb"], null, false, "a.yaml")
        ];

        // Act
        var bullets = MarkdownFormatter.Format(entries, new MarkdownOptions());
        var table = MarkdownFormatter.Format(entries, new MarkdownOptions { Format = OutputFormat.Table });

        // Assert
        Assert.Contains("Alpha", bullets);
        Assert.DoesNotContain("prime", bullets);
        Assert.DoesNotContain("prime", table);
    }

    /// <summary>Test that metadata is never rendered.</summary>
    [Fact]
    public void MarkdownFormatter_Format_Metadata_IsNotRendered()
    {
        // Act
        var result = MarkdownFormatter.Format(
            [new DictionaryEntry("bleed valve", "Releases air.", ["noun"], ["bleed-valve"], true, "a.yaml")],
            new MarkdownOptions());

        // Assert
        Assert.Equal($"- **bleed valve**: Releases air.{Environment.NewLine}", result);
    }

    /// <summary>Deprecated entries used by the deprecated formatter tests.</summary>
    private static readonly DeprecatedEntry[] DeprecatedEntries =
    [
        new("bench mode", "Test Mode", "Product A", "a.yaml"),
        new("E-stop", "emergency stop", null, "a.yaml")
    ];

    /// <summary>Test the deprecated table with a Where column.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_TableWithWhere_HasThreeColumns()
    {
        // Act
        var result = MarkdownFormatter.FormatDeprecated(
            DeprecatedEntries, new MarkdownOptions { Format = OutputFormat.Table, TermHeader = "Not used" });

        // Assert
        var nl = Environment.NewLine;
        Assert.Equal(
            $"| Not used | Use instead | Where it was used |{nl}| :--- | :--- | :--- |{nl}| bench mode | Test Mode | Product A |{nl}| E-stop | emergency stop |  |{nl}",
            result);
    }

    /// <summary>Test the deprecated table omits the Where column when no entry has one.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_TableWithoutWhere_HasTwoColumns()
    {
        // Act
        var result = MarkdownFormatter.FormatDeprecated(
            [DeprecatedEntries[1]], new MarkdownOptions { Format = OutputFormat.Table, TermHeader = "Not used" });

        // Assert
        var nl = Environment.NewLine;
        Assert.Equal($"| Not used | Use instead |{nl}| :--- | :--- |{nl}| E-stop | emergency stop |{nl}", result);
    }

    /// <summary>Test custom deprecated headers, heading and alpha sort.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_CustomHeaders_AreUsed()
    {
        // Act
        var result = MarkdownFormatter.FormatDeprecated(
            DeprecatedEntries,
            new MarkdownOptions
            {
                Format = OutputFormat.Table,
                TermHeader = "Avoid",
                UseHeader = "Prefer",
                WhereHeader = "Seen in",
                SectionHeading = "Deprecated",
                SortOrder = SortOrder.Alphabetical
            });

        // Assert: heading, headers and alphabetical order (bench mode before E-stop)
        Assert.StartsWith("# Deprecated", result);
        Assert.Contains("| Avoid | Prefer | Seen in |", result);
        Assert.True(result.IndexOf("bench mode", StringComparison.Ordinal) < result.IndexOf("E-stop", StringComparison.Ordinal));
    }

    /// <summary>Test the deprecated bullet rendering and pipe escaping.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_BulletsAndPipes_AreRendered()
    {
        // Act
        var bullets = MarkdownFormatter.FormatDeprecated(DeprecatedEntries, new MarkdownOptions());
        var table = MarkdownFormatter.FormatDeprecated(
            [new DeprecatedEntry("a|b", "c|d", null, "x.yaml")], new MarkdownOptions { Format = OutputFormat.Table });

        // Assert
        var nl = Environment.NewLine;
        Assert.Equal($"- **bench mode**: Test Mode (where: Product A){nl}- **E-stop**: emergency stop{nl}", bullets);
        Assert.Contains(@"| a\|b | c\|d |", table);
    }

    /// <summary>Test the empty deprecated table keeps an N/A row.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_Empty_HasNotApplicableRow()
    {
        // Act
        var result = MarkdownFormatter.FormatDeprecated([], new MarkdownOptions { Format = OutputFormat.Table });

        // Assert
        Assert.Contains("| N/A | N/A |", result);
    }

    /// <summary>Builds the expected separator row for the given dash counts.</summary>
    /// <param name="dashes">The dash count of each column.</param>
    /// <returns>The separator row.</returns>
    private static string Separator(params int[] dashes) =>
        "|" + string.Concat(dashes.Select(d => $" :{new string('-', d)} |"));

    /// <summary>Test that weights 25 and 75 give exactly 25 and 75 dashes.</summary>
    [Fact]
    public void MarkdownFormatter_Format_TableWithColumnWidths_ProportionalSeparator()
    {
        // Arrange: table options with column widths 25,75
        var options = new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [25, 75] };

        // Act: format the entries as a table
        var result = MarkdownFormatter.Format(TwoEntries, options);

        // Assert: the exact proportional separator follows the header row
        var nl = Environment.NewLine;
        Assert.Contains($"| Term | Definition |{nl}{Separator(25, 75)}{nl}| Alpha | First letter |", result);
    }

    /// <summary>Test that the options keep their own copy of the column widths, so a later change of the caller's list does not change them.</summary>
    [Fact]
    public void MarkdownOptions_ColumnWidths_IsCopied()
    {
        // Arrange: a width list the caller keeps
        var widths = new List<int> { 25, 75 };

        // Act: build the options, then change the caller's list
        var options = new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = widths };
        widths[0] = 50;

        // Assert: the options and their output keep the original widths
        Assert.Equal([25, 75], options.ColumnWidths);
        Assert.Contains(Separator(25, 75), MarkdownFormatter.Format(TwoEntries, options));
    }

    /// <summary>Test that small weights get at least three dashes and that weights are rounded.</summary>
    [Fact]
    public void MarkdownFormatter_Format_TableWithSmallWeight_UsesMinimumThreeDashes()
    {
        // Act: format with a tiny weight and with weights that need rounding
        var minimum = MarkdownFormatter.Format(TwoEntries, new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [1, 1000] });
        var rounded = MarkdownFormatter.Format(TwoEntries, new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [1, 2] });

        // Assert: the minimum of 3 wins over 0, and 1:2 rounds to 33:67
        Assert.Contains(Separator(3, 100), minimum);
        Assert.Contains(Separator(33, 67), rounded);
    }

    /// <summary>Test that tables without column widths keep the default separator.</summary>
    [Fact]
    public void MarkdownFormatter_Format_TableWithoutColumnWidths_UsesDefaultSeparator()
    {
        // Act: format without column widths
        var result = MarkdownFormatter.Format(TwoEntries, new MarkdownOptions { Format = OutputFormat.Table });

        // Assert: the output is byte-for-byte the default table
        var nl = Environment.NewLine;
        Assert.Equal($"| Term | Definition |{nl}| :--- | :--- |{nl}| Alpha | First letter |{nl}| Beta | Second letter |{nl}", result);
    }

    /// <summary>Test that bullet output ignores column widths.</summary>
    [Fact]
    public void MarkdownFormatter_Format_BulletsWithColumnWidths_Unchanged()
    {
        // Act: format bullets with and without (mismatched) widths
        var withWidths = MarkdownFormatter.Format(TwoEntries, new MarkdownOptions { ColumnWidths = [1, 2, 3] });
        var withoutWidths = MarkdownFormatter.Format(TwoEntries, new MarkdownOptions());

        // Assert: the outputs are identical
        Assert.Equal(withoutWidths, withWidths);
    }

    /// <summary>Test that a deprecated table with a Where column uses all three weights.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_WithWhereAndWidths_UsesThreeWeights()
    {
        // Act: format deprecated entries that include a where value
        var result = MarkdownFormatter.FormatDeprecated(
            DeprecatedEntries, new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [20, 50, 30] });

        // Assert: three proportional columns
        Assert.Contains(Separator(20, 50, 30), result);
    }

    /// <summary>Test that a deprecated table without a Where column rescales the first two weights.</summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_WithoutWhereAndWidths_RescalesFirstTwo()
    {
        // Act: format a deprecated entry without a where value
        var result = MarkdownFormatter.FormatDeprecated(
            [DeprecatedEntries[1]],
            new MarkdownOptions { Format = OutputFormat.Table, TermHeader = "Not used", ColumnWidths = [20, 50, 30] });

        // Assert: the third weight is dropped and 20:50 is rescaled to 29:71
        var nl = Environment.NewLine;
        Assert.Contains($"| Not used | Use instead |{nl}{Separator(29, 71)}{nl}", result);
    }

    /// <summary>Test that a column-width count that does not match the table is rejected.</summary>
    [Fact]
    public void MarkdownFormatter_Format_ColumnWidthCountMismatch_ThrowsArgumentException()
    {
        // Act / Assert: three widths for a terms table and two for a deprecated table are rejected
        Assert.Throws<ArgumentException>(
            () => MarkdownFormatter.Format(TwoEntries, new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [1, 2, 3] }));
        Assert.Throws<ArgumentException>(
            () => MarkdownFormatter.FormatDeprecated(DeprecatedEntries, new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [1, 2] }));
    }

    /// <summary>Test that a terms table with a width of zero or less is rejected instead of dividing by zero.</summary>
    /// <param name="first">The first width.</param>
    /// <param name="second">The second width.</param>
    /// <param name="shown">The non-positive width the message names.</param>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 2, -1)]
    [InlineData(0, 100, 0)]
    public void MarkdownFormatter_Format_NonPositiveColumnWidths_ThrowsArgumentException(int first, int second, int shown)
    {
        // Arrange
        var options = new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [first, second] };

        // Act
        var ex = Assert.Throws<ArgumentException>(() => MarkdownFormatter.Format(TwoEntries, options));

        // Assert: the message names the offending width and the options
        Assert.StartsWith($"Column widths must be positive integers, but {shown} was given.", ex.Message);
        Assert.Equal("options", ex.ParamName);
    }

    /// <summary>
    ///     Test that a deprecated table with a width of zero or less is rejected, also when that width belongs to the
    ///     dropped Where column.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_NonPositiveColumnWidths_ThrowsArgumentException()
    {
        // Arrange: weights that total zero, and a zero Where weight for a table without a Where column
        var allZero = new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [0, 0, 0] };
        var zeroWhere = new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [20, 50, 0] };

        // Act
        var allZeroEx = Assert.Throws<ArgumentException>(() => MarkdownFormatter.FormatDeprecated(DeprecatedEntries, allZero));
        var zeroWhereEx = Assert.Throws<ArgumentException>(() => MarkdownFormatter.FormatDeprecated([DeprecatedEntries[1]], zeroWhere));

        // Assert
        Assert.StartsWith("Column widths must be positive integers, but 0 was given.", allZeroEx.Message);
        Assert.StartsWith("Column widths must be positive integers, but 0 was given.", zeroWhereEx.Message);
    }

    /// <summary>Test that bullet output ignores non-positive widths, as it ignores every width.</summary>
    [Fact]
    public void MarkdownFormatter_Format_BulletsWithNonPositiveWidths_IgnoresWidths()
    {
        // Act: format bullets with zero and negative widths, and without widths
        var approved = MarkdownFormatter.Format(TwoEntries, new MarkdownOptions { ColumnWidths = [0, -1] });
        var deprecated = MarkdownFormatter.FormatDeprecated(DeprecatedEntries, new MarkdownOptions { ColumnWidths = [0, 0, 0] });

        // Assert: the outputs equal those without widths
        Assert.Equal(MarkdownFormatter.Format(TwoEntries, new MarkdownOptions()), approved);
        Assert.Equal(MarkdownFormatter.FormatDeprecated(DeprecatedEntries, new MarkdownOptions()), deprecated);
    }

    /// <summary>
    ///     Test that line breaks in an approved term and definition (including the white space around them) become one
    ///     space in bullet output, so each entry stays one bullet line.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_MultilineValuesInBullets_StayOnOneLine()
    {
        // Arrange: a term with a CR LF and a definition with LF, CR, U+2028 and indentation after a break
        var entries = new[] { new DictionaryEntry("Two\r\nWords", "First line\n    second line\rthird\u2028fourth") };
        var options = new MarkdownOptions { Format = OutputFormat.Bullets };

        // Act
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: one bullet line with every break replaced by one space
        Assert.Equal($"- **Two Words**: First line second line third fourth{Environment.NewLine}", result);
    }

    /// <summary>
    ///     Test that line breaks in an approved term and definition become one space in table output, so each entry
    ///     stays one table row.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_MultilineValuesInTable_StayOnOneRow()
    {
        // Arrange: a definition from a YAML literal block, ending with a line break
        var entries = new[] { new DictionaryEntry("API", "Application\nProgramming\nInterface\n") };
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: the row is one line without a stray space from the final break; header, separator and one row only
        var lines = result.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.Equal("| API | Application Programming Interface |", lines[2]);
    }

    /// <summary>
    ///     Test that line breaks in a deprecated term, use and where become one space in bullet output.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_MultilineValuesInBullets_StayOnOneLine()
    {
        // Arrange
        var entries = new[] { new DeprecatedEntry("bench\nmode", "Test\r\nMode", "Product A\nand B") };
        var options = new MarkdownOptions { Format = OutputFormat.Bullets };

        // Act
        var result = MarkdownFormatter.FormatDeprecated(entries, options);

        // Assert
        Assert.Equal($"- **bench mode**: Test Mode (where: Product A and B){Environment.NewLine}", result);
    }

    /// <summary>
    ///     Test that line breaks in a deprecated term, use and where become one space in table output.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_FormatDeprecated_MultilineValuesInTable_StayOnOneRow()
    {
        // Arrange
        var entries = new[] { new DeprecatedEntry("bench\nmode", "Test\u0085Mode", "Product A\u2029and B") };
        var options = new MarkdownOptions { Format = OutputFormat.Table, TermHeader = "Not used" };

        // Act
        var result = MarkdownFormatter.FormatDeprecated(entries, options);

        // Assert
        var lines = result.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(3, lines.Length);
        Assert.Equal("| bench mode | Test Mode | Product A and B |", lines[2]);
    }

    /// <summary>
    ///     Test that a backslash run right before a pipe in a table cell is doubled before the pipe is escaped, so the
    ///     pipe stays escaped and cannot split the cell, while other backslashes are kept as written.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_BackslashBeforePipeInTable_PipeStaysEscaped()
    {
        // Arrange: one backslash before a pipe, two backslashes before a pipe, a plain pipe and a lone backslash
        var entries = new[] { new DictionaryEntry(@"a\|b", @"c\\|d e|f g\h") };
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: n backslashes and a pipe become 2n backslashes, a backslash and the pipe
        Assert.Contains(@"| a\\\|b | c\\\\\|d e\|f g\h |", result);
    }

    /// <summary>
    ///     Test the exact table-cell text for backslash runs with and without a pipe after them, at the start, in the
    ///     middle and at the end of a value.
    /// </summary>
    /// <param name="definition">The definition as written in the dictionary.</param>
    /// <param name="cell">The expected table cell text.</param>
    [Theory]
    [InlineData(@"\\\", @"\\\")]
    [InlineData(@"a\\\b|c", @"a\\\b\|c")]
    [InlineData(@"a\\\|b", @"a\\\\\\\|b")]
    [InlineData(@"\|start", @"\\\|start")]
    [InlineData(@"end\\|", @"end\\\\\|")]
    [InlineData(@"||", @"\|\|")]
    [InlineData(@"\|\|", @"\\\|\\\|")]
    [InlineData(@"|end\", @"\|end\")]
    [InlineData(@"a\\ |b", @"a\\ \|b")]
    public void MarkdownFormatter_Format_BackslashRunsInTable_ExactCellText(string definition, string cell)
    {
        // Arrange
        var entries = new[] { new DictionaryEntry("T", definition) };
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: the data row holds exactly the expected cell text
        var lines = result.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal($"| T | {cell} |", lines[2]);
    }

    /// <summary>
    ///     Test that a table cell holding a run of several million backslashes is escaped in linear time and with the
    ///     exact expected text, both when no pipe follows the run and when one does.
    /// </summary>
    [Fact]
    public void MarkdownFormatter_Format_HugeBackslashRunInTable_EscapedQuicklyAndExactly()
    {
        // Arrange: 4 M backslashes after a pipe with no pipe after them, and 4 M backslashes followed by a pipe. A
        // backtracking escape took minutes on 3 MB of backslashes; the linear escape takes well under a second.
        const int runLength = 4 * 1024 * 1024;
        var run = new string('\\', runLength);
        var entries = new[]
        {
            new DictionaryEntry("NoPipeAfter", "|" + run + "x"),
            new DictionaryEntry("PipeAfter", run + "|")
        };
        var options = new MarkdownOptions { Format = OutputFormat.Table };

        // Act
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var result = MarkdownFormatter.Format(entries, options);
        stopwatch.Stop();

        // Assert: a generous bound that a quadratic escape cannot meet, and the exact cell text of both rows
        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(30), $"Escaping took {stopwatch.Elapsed}.");
        var lines = result.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Equal($"| NoPipeAfter | \\|{run}x |", lines[2]);
        Assert.Equal($"| PipeAfter | {run}{run}\\| |", lines[3]);
    }
}
