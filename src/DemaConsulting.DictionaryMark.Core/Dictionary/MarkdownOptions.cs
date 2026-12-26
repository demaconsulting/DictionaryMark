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

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     The layout of the Markdown that <see cref="MarkdownFormatter"/> produces: bullets or a table, headers, heading,
///     sort order and column widths.
/// </summary>
/// <remarks>
///     Every property has a default, so <c>new MarkdownOptions()</c> gives an unsorted bullet list without a heading.
///     When generating through <see cref="DictionaryGenerator"/>, the options come from
///     <see cref="Configuration.TableJob.Options"/>, which merges <see cref="Configuration.FormattingSettings"/> layers.
///     Instances are immutable once initialized and therefore thread-safe: <see cref="ColumnWidths"/> keeps its own
///     copy of the list it is given.
/// </remarks>
public sealed class MarkdownOptions
{
    /// <summary>The options' own copy of the column widths, or null for the default separator.</summary>
    private readonly IReadOnlyList<int>? _columnWidths;

    /// <summary>Gets or initializes the output format; the default is <see cref="OutputFormat.Bullets"/>.</summary>
    public OutputFormat Format { get; init; } = OutputFormat.Bullets;

    /// <summary>Gets or initializes the optional section heading text; null or empty writes no heading.</summary>
    public string? SectionHeading { get; init; }

    /// <summary>Gets or initializes the Markdown heading level of the section heading (1-6, default: 1; other values are clamped).</summary>
    public int HeadingDepth { get; init; } = 1;

    /// <summary>
    ///     Gets or initializes the term column header (table format only); default <c>Term</c>. For deprecated terms
    ///     set <c>Not used</c> yourself, as the <see cref="MarkdownFormatter.FormatDeprecated"/> example shows.
    /// </summary>
    public string TermHeader { get; init; } = "Term";

    /// <summary>Gets or initializes the definition column header (table format only).</summary>
    public string DefinitionHeader { get; init; } = "Definition";

    /// <summary>Gets or initializes the kind of entries being formatted; the default is <see cref="InputKind.Terms"/>.</summary>
    public InputKind Kind { get; init; } = InputKind.Terms;

    /// <summary>
    ///     Gets or initializes the "use instead" column header (deprecated kind, table format only); see the
    ///     <see cref="MarkdownFormatter.FormatDeprecated"/> example.
    /// </summary>
    public string UseHeader { get; init; } = "Use instead";

    /// <summary>Gets or initializes the "where used" column header (deprecated kind, table format only).</summary>
    public string WhereHeader { get; init; } = "Where it was used";

    /// <summary>Gets or initializes the sort order; the default keeps the order the entries were given in.</summary>
    public SortOrder SortOrder { get; init; } = SortOrder.FileOrder;

    /// <summary>
    ///     Gets or initializes the relative table column widths, or null for the default separator.
    /// </summary>
    /// <remarks>
    ///     When null (the default), tables use the fixed <c>| :--- | :--- |</c> separator so output
    ///     is unchanged. When set, it holds one positive weight (greater than zero) per table column (2 for terms
    ///     tables, 3 for deprecated tables); <see cref="MarkdownFormatter"/> rejects a table whose widths have the wrong
    ///     count or hold a value of zero or less with an <see cref="ArgumentException"/>, and bullet output ignores the
    ///     widths. The list given is copied, so changing it afterwards does not change these options.
    /// </remarks>
    public IReadOnlyList<int>? ColumnWidths
    {
        get => _columnWidths;
        init => _columnWidths = value == null ? null : Array.AsReadOnly(value.ToArray());
    }
}
