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
///         Values are not validated here: <see cref="TableJob.Create"/> checks the column widths against the
///         effective table shape (the count) and requires every width to be positive, and
///         <see cref="MarkdownFormatter"/> clamps the heading depth to 1-6.
///     </para>
///     <para>
///         Instances are immutable and therefore thread-safe: <see cref="ColumnWidths"/> keeps its own copy of the list
///         it is given. Record equality compares <see cref="ColumnWidths"/> by content, not by reference.
///     </para>
/// </remarks>
public sealed record FormattingSettings
{
    /// <summary>The layer's own copy of the column widths, or null when not specified.</summary>
    private readonly IReadOnlyList<int>? _columnWidths;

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
    ///     set the proportions of the dashes in the table's separator row. Bullet lists ignore them. This layer accepts
    ///     any values; <see cref="TableJob.Create"/> checks the count and rejects a width of zero or less for a table.
    ///     The list given is copied, so changing it afterwards does not change this layer.
    /// </remarks>
    public IReadOnlyList<int>? ColumnWidths
    {
        get => _columnWidths;
        init => _columnWidths = CopyWidths(value);
    }

    /// <summary>
    ///     Determines whether another layer specifies the same settings.
    /// </summary>
    /// <remarks>
    ///     Compares every member by value; <see cref="ColumnWidths"/> is compared by content, so two layers built from
    ///     equal width lists are equal. Pure and thread-safe.
    /// </remarks>
    /// <param name="other">The layer to compare with, or null.</param>
    /// <returns>True when <paramref name="other"/> is not null and every member is equal; otherwise false.</returns>
    public bool Equals(FormattingSettings? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other is not null
            && Format == other.Format
            && SectionHeading == other.SectionHeading
            && HeadingDepth == other.HeadingDepth
            && SortBy == other.SortBy
            && TermHeader == other.TermHeader
            && DefinitionHeader == other.DefinitionHeader
            && Kind == other.Kind
            && UseHeader == other.UseHeader
            && WhereHeader == other.WhereHeader
            && SameWidths(ColumnWidths, other.ColumnWidths);
    }

    /// <summary>
    ///     Gets a hash code that is consistent with <see cref="Equals(FormattingSettings)"/>.
    /// </summary>
    /// <returns>A hash code combining every member, with <see cref="ColumnWidths"/> hashed by content.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Format);
        hash.Add(SectionHeading, StringComparer.Ordinal);
        hash.Add(HeadingDepth);
        hash.Add(SortBy);
        hash.Add(TermHeader, StringComparer.Ordinal);
        hash.Add(DefinitionHeader, StringComparer.Ordinal);
        hash.Add(Kind);
        hash.Add(UseHeader, StringComparer.Ordinal);
        hash.Add(WhereHeader, StringComparer.Ordinal);
        hash.Add(ColumnWidths?.Count ?? -1);
        foreach (var width in ColumnWidths ?? [])
        {
            hash.Add(width);
        }

        return hash.ToHashCode();
    }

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

    /// <summary>
    ///     Copies a column-width list into a read-only array the caller cannot change.
    /// </summary>
    /// <param name="widths">The widths given, or null.</param>
    /// <returns>A read-only copy of <paramref name="widths"/>, or null when it is null.</returns>
    private static IReadOnlyList<int>? CopyWidths(IReadOnlyList<int>? widths) =>
        widths == null ? null : Array.AsReadOnly(widths.ToArray());

    /// <summary>
    ///     Compares two column-width lists by content.
    /// </summary>
    /// <param name="left">The first list, or null.</param>
    /// <param name="right">The second list, or null.</param>
    /// <returns>True when both are null, or both hold the same widths in the same order.</returns>
    private static bool SameWidths(IReadOnlyList<int>? left, IReadOnlyList<int>? right) =>
        left == null || right == null ? left == right : left.SequenceEqual(right);
}
