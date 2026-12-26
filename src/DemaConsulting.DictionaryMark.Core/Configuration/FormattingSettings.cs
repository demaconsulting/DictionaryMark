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

namespace DemaConsulting.DictionaryMark.Configuration;

/// <summary>
///     One precedence layer of formatting settings, in which every member is optional.
/// </summary>
/// <remarks>
///     <para>
///         The formatting of a table job is assembled from layers: settings the caller supplies (for example from a
///         command line), the keys of one table in a configuration file (<see cref="ConfigTable.Settings"/>), the
///         configuration file's top-level defaults (<see cref="ConfigFile.Defaults"/>), and finally the built-in
///         defaults that <see cref="TableJob.Create"/> fills in. Each of the first three sources is one instance of
///         this record, where a <see langword="null"/> member means "not specified at this layer".
///     </para>
///     <para>
///         <see cref="Over"/> merges two layers so that the higher-precedence layer wins wherever it specifies a
///         value. Build a layer with an object initializer, for example
///         <c>new FormattingSettings { Format = OutputFormat.Table, SortBy = SortOrder.Alphabetical }</c>.
///         Values are not validated here: <see cref="TableJob.Create"/> checks the column-width count against the
///         effective table shape, and <see cref="MarkdownFormatter"/> clamps the heading depth to 1-6.
///     </para>
///     <para>
///         Instances are immutable and therefore thread-safe. Record equality compares
///         <see cref="ColumnWidths"/> by reference, not by content.
///     </para>
/// </remarks>
public sealed record FormattingSettings
{
    /// <summary>Gets an empty layer that specifies no settings; merging it changes nothing.</summary>
    public static FormattingSettings Empty { get; } = new();

    /// <summary>Gets the output format (bullet list or table), or null when not specified.</summary>
    public OutputFormat? Format { get; init; }

    /// <summary>
    ///     Gets the section heading text written above the dictionary, or null when not specified (no heading).
    /// </summary>
    public string? SectionHeading { get; init; }

    /// <summary>
    ///     Gets the Markdown heading level of the section heading (1-6; the built-in default is 1), or null when not
    ///     specified.
    /// </summary>
    public int? HeadingDepth { get; init; }

    /// <summary>Gets the sort order of the entries, or null when not specified (the built-in default is file order).</summary>
    public SortOrder? SortBy { get; init; }

    /// <summary>
    ///     Gets the term column header of a table, or null when not specified (the built-in default is <c>Term</c>, or
    ///     <c>Not used</c> for deprecated terms).
    /// </summary>
    public string? TermHeader { get; init; }

    /// <summary>
    ///     Gets the definition column header of an approved-terms table, or null when not specified (the built-in
    ///     default is <c>Definition</c>).
    /// </summary>
    public string? DefinitionHeader { get; init; }

    /// <summary>
    ///     Gets the kind of dictionary the inputs hold (approved or deprecated terms), or null when not specified (the
    ///     built-in default is approved terms).
    /// </summary>
    public InputKind? Kind { get; init; }

    /// <summary>
    ///     Gets the "use instead" column header of a deprecated-terms table, or null when not specified (the built-in
    ///     default is <c>Use instead</c>).
    /// </summary>
    public string? UseHeader { get; init; }

    /// <summary>
    ///     Gets the "where used" column header of a deprecated-terms table, or null when not specified (the built-in
    ///     default is <c>Where it was used</c>).
    /// </summary>
    public string? WhereHeader { get; init; }

    /// <summary>
    ///     Gets the relative table column widths, or null when not specified.
    /// </summary>
    /// <remarks>
    ///     Positive weights, one per table column: 2 for an approved-terms table, 3 for a deprecated-terms table. They
    ///     set the proportions of the dashes in the table's separator row. Bullet lists ignore them.
    /// </remarks>
    public IReadOnlyList<int>? ColumnWidths { get; init; }

    /// <summary>
    ///     Merges this layer over a lower-precedence layer.
    /// </summary>
    /// <remarks>
    ///     Each member of the result is this layer's value when it is not null, and otherwise the
    ///     lower layer's value. Neither input is modified. Pure and thread-safe.
    /// </remarks>
    /// <param name="lower">The lower-precedence layer. Must not be null.</param>
    /// <returns>A new layer in which this layer's non-null values win.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="lower"/> is null.</exception>
    public FormattingSettings Over(FormattingSettings lower)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(lower);

        // Take each member from this layer when specified, otherwise from the lower layer
        return new FormattingSettings
        {
            Format = Format ?? lower.Format,
            SectionHeading = SectionHeading ?? lower.SectionHeading,
            HeadingDepth = HeadingDepth ?? lower.HeadingDepth,
            SortBy = SortBy ?? lower.SortBy,
            TermHeader = TermHeader ?? lower.TermHeader,
            DefinitionHeader = DefinitionHeader ?? lower.DefinitionHeader,
            Kind = Kind ?? lower.Kind,
            UseHeader = UseHeader ?? lower.UseHeader,
            WhereHeader = WhereHeader ?? lower.WhereHeader,
            ColumnWidths = ColumnWidths ?? lower.ColumnWidths
        };
    }
}
