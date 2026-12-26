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

using System.Text.RegularExpressions;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Formats dictionary entries as Markdown: a bullet list or a table, with an optional section heading.
/// </summary>
/// <remarks>
///     <para>
///         The formatter takes already loaded and checked entries (see <see cref="YamlDictionaryLoader"/> and
///         <see cref="ConflictDetector"/>) and returns the Markdown text as a string, for the caller to write or show. The layout is
///         chosen by <see cref="MarkdownOptions"/>. All members are static, stateless and thread-safe.
///     </para>
///     <para>
///         <b>Every value stays on one line.</b> A term, definition, <c>use</c>, <c>where</c>, header or heading may
///         hold line breaks (for example from a YAML literal block <c>|</c>); each run of white space that contains a
///         line break (<c>\r\n</c>, <c>\r</c>, <c>\n</c>, U+0085, U+2028 or U+2029) is replaced by one space, or removed
///         at the start or end of the value, so every entry stays one bullet or one table row and the heading one line.
///         <b>Table cells</b> escape each pipe as
///         <c>\|</c>; a run of backslashes right before a pipe is doubled first (<c>a\|b</c> becomes <c>a\\\|b</c>), so
///         the pipe stays escaped under Markdown's backslash rules. Other backslashes are written as is.
///     </para>
/// </remarks>
public static partial class MarkdownFormatter
{
    /// <summary>
    ///     Approximate total number of separator dashes when column widths are given; chosen so a
    ///     weight reads naturally as a percentage of the table width.
    /// </summary>
    private const int TargetDashes = 100;

    /// <summary>
    ///     Minimum number of separator dashes per column; three dashes is the conventional minimum
    ///     that keeps the separator readable and recognized by all Markdown renderers.
    /// </summary>
    private const int MinimumDashes = 3;

    /// <summary>
    ///     Formats approved dictionary entries as Markdown text.
    /// </summary>
    /// <param name="entries">The approved entries to format, in the order to keep for file order. Must not be null.</param>
    /// <param name="options">The formatting options. Must not be null.</param>
    /// <returns>
    ///     The Markdown text, every line ending with <see cref="Environment.NewLine"/>: the optional heading
    ///     (<c>## {SectionHeading}</c> with <see cref="MarkdownOptions.HeadingDepth"/> hashes, then a blank line),
    ///     then either one <c>- **{Term}**: {Definition}</c> line per entry, or a table with the
    ///     <see cref="MarkdownOptions.TermHeader"/> and <see cref="MarkdownOptions.DefinitionHeader"/> columns
    ///     (a single <c>| N/A | N/A |</c> row when there are no entries).
    /// </returns>
    /// <remarks>
    ///     Entries with <see cref="DictionaryEntry.Visible"/> false are omitted. Duplicates are removed first (the
    ///     first occurrence of each term wins, compared case-insensitively), then the entries are sorted when
    ///     <see cref="MarkdownOptions.SortOrder"/> is <see cref="SortOrder.Alphabetical"/>. Heading depths outside 1-6
    ///     are clamped. Line breaks in every value become one space (see <see cref="MarkdownFormatter"/>). Pipe
    ///     characters in table cells are escaped as <c>\|</c>, with a backslash run before a pipe doubled; bullet text
    ///     is otherwise written as is. When
    ///     <see cref="MarkdownOptions.ColumnWidths"/> is set, the table separator row uses dash counts proportional to
    ///     the weights; bullet output ignores the widths. Pure and thread-safe.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> or <paramref name="options"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when the table format is used with <see cref="MarkdownOptions.ColumnWidths"/> whose count is not 2, or
    ///     that holds a width of zero or less (bullet output ignores the widths, so it never throws for them).
    /// </exception>
    public static string Format(IReadOnlyList<DictionaryEntry> entries, MarkdownOptions options)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(options);

        // Omit invisible entries, then deduplicate (first occurrence wins, case-insensitive)
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deduped = entries.Where(e => e.Visible).Where(e => seen.Add(e.Term)).ToList();

        // Sort if requested
        IEnumerable<DictionaryEntry> ordered = options.SortOrder == SortOrder.Alphabetical
            ? deduped.OrderBy(e => e.Term, StringComparer.OrdinalIgnoreCase)
            : deduped;

        var sb = new System.Text.StringBuilder();
        AppendHeading(sb, options);

        if (options.Format == OutputFormat.Table)
        {
            ValidatePositiveWidths(options);
            FormatTable(sb, ordered, options);
        }
        else
        {
            FormatBullets(sb, ordered);
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Formats deprecated entries as Markdown text: the terms not to use, with their replacements.
    /// </summary>
    /// <param name="entries">The deprecated entries to format, in the order to keep for file order. Must not be null.</param>
    /// <param name="options">The formatting options. Must not be null.</param>
    /// <returns>
    ///     The Markdown text, every line ending with <see cref="Environment.NewLine"/>: the optional heading, then either
    ///     one <c>- **{Term}**: {Use}</c> line per entry (followed by <c> (where: {Where})</c> when present), or a table
    ///     with the <see cref="MarkdownOptions.TermHeader"/> and <see cref="MarkdownOptions.UseHeader"/> columns plus
    ///     the <see cref="MarkdownOptions.WhereHeader"/> column only when any entry has a where value.
    /// </returns>
    /// <remarks>
    ///     Duplicates are removed (first occurrence wins, case-insensitive), the entries are optionally sorted, line
    ///     breaks become one space, and pipe characters are escaped in table cells, as for <see cref="Format"/>. The
    ///     term header is taken from
    ///     <see cref="MarkdownOptions.TermHeader"/> as given; <see cref="Configuration.TableJob"/> sets it to
    ///     <c>Not used</c> for deprecated tables when no header was chosen. With
    ///     <see cref="MarkdownOptions.ColumnWidths"/> set (3 values), the separator uses all 3 weights when the where
    ///     column is shown, and otherwise the first 2 weights rescaled over their own total. Pure and thread-safe.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> or <paramref name="options"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when the table format is used with <see cref="MarkdownOptions.ColumnWidths"/> whose count is not 3, or
    ///     that holds a width of zero or less (bullet output ignores the widths, so it never throws for them).
    /// </exception>
    /// <example>
    ///     Format a deprecated-terms file as a table. <see cref="MarkdownOptions.TermHeader"/> defaults to <c>Term</c>,
    ///     so a direct call sets <c>Not used</c> itself (<see cref="Configuration.TableJob"/> does this for deprecated
    ///     jobs), and names the column of replacements with <see cref="MarkdownOptions.UseHeader"/>. With the file
    ///     <code language="yaml">
    ///     whitelist: { use: allowlist, where: Product A }
    ///     master branch: { use: main branch }
    ///     </code>
    ///     the call
    ///     <code language="csharp">
    ///     using DemaConsulting.DictionaryMark.Dictionary;
    ///
    ///     var entries = YamlDictionaryLoader.LoadDeprecated("deprecated.yaml");
    ///     var markdown = MarkdownFormatter.FormatDeprecated(entries, new MarkdownOptions
    ///     {
    ///         Format = OutputFormat.Table,
    ///         TermHeader = "Not used",
    ///         UseHeader = "Use instead",
    ///         WhereHeader = "Where it was used",
    ///     });
    ///     </code>
    ///     returns this table; the where column is shown because one entry has a where value:
    ///     <code language="markdown">
    ///     | Not used | Use instead | Where it was used |
    ///     | :--- | :--- | :--- |
    ///     | whitelist | allowlist | Product A |
    ///     | master branch | main branch |  |
    ///     </code>
    /// </example>
    public static string FormatDeprecated(IReadOnlyList<DeprecatedEntry> entries, MarkdownOptions options)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(options);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deduped = entries.Where(e => seen.Add(e.Term)).ToList();

        IEnumerable<DeprecatedEntry> ordered = options.SortOrder == SortOrder.Alphabetical
            ? deduped.OrderBy(e => e.Term, StringComparer.OrdinalIgnoreCase)
            : deduped;
        var list = ordered.ToList();

        var sb = new System.Text.StringBuilder();
        AppendHeading(sb, options);

        if (options.Format == OutputFormat.Table)
        {
            ValidatePositiveWidths(options);
            var showWhere = list.Any(e => !string.IsNullOrEmpty(e.Where));
            var widths = DeprecatedColumnWidths(options.ColumnWidths, showWhere);
            if (showWhere)
            {
                sb.AppendLine($"| {Cell(options.TermHeader)} | {Cell(options.UseHeader)} | {Cell(options.WhereHeader)} |");
                sb.AppendLine(BuildSeparator(widths, 3));
            }
            else
            {
                sb.AppendLine($"| {Cell(options.TermHeader)} | {Cell(options.UseHeader)} |");
                sb.AppendLine(BuildSeparator(widths, 2));
            }

            if (list.Count == 0)
            {
                sb.AppendLine(showWhere ? "| N/A | N/A | N/A |" : "| N/A | N/A |");
            }

            foreach (var entry in list)
            {
                sb.AppendLine(showWhere
                    ? $"| {Cell(entry.Term)} | {Cell(entry.Use)} | {Cell(entry.Where ?? string.Empty)} |"
                    : $"| {Cell(entry.Term)} | {Cell(entry.Use)} |");
            }
        }
        else
        {
            foreach (var entry in list)
            {
                var suffix = string.IsNullOrEmpty(entry.Where) ? string.Empty : $" (where: {OneLine(entry.Where)})";
                sb.AppendLine($"- **{OneLine(entry.Term)}**: {OneLine(entry.Use)}{suffix}");
            }
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Appends the optional section heading (depth clamped to 1-6) followed by a blank line.
    /// </summary>
    private static void AppendHeading(System.Text.StringBuilder sb, MarkdownOptions options)
    {
        if (!string.IsNullOrEmpty(options.SectionHeading))
        {
            var depth = Math.Clamp(options.HeadingDepth, 1, 6);
            sb.AppendLine($"{new string('#', depth)} {OneLine(options.SectionHeading)}");
            sb.AppendLine();
        }
    }

    /// <summary>
    ///     Formats entries as a bullet list.
    /// </summary>
    /// <param name="sb">The output string builder to append to.</param>
    /// <param name="entries">The deduplicated and sorted entries to format.</param>
    /// <remarks>
    ///     Each entry is emitted as a single line: <c>- **{Term}**: {Definition}</c>, with line breaks in the values
    ///     replaced by one space (<see cref="OneLine"/>). No other escaping is applied in bullet format.
    /// </remarks>
    private static void FormatBullets(System.Text.StringBuilder sb, IEnumerable<DictionaryEntry> entries)
    {
        foreach (var entry in entries)
        {
            sb.AppendLine($"- **{OneLine(entry.Term)}**: {OneLine(entry.Definition)}");
        }
    }

    /// <summary>
    ///     Formats entries as a Markdown table.
    /// </summary>
    /// <param name="sb">The output string builder to append to.</param>
    /// <param name="entries">The deduplicated and sorted entries to format.</param>
    /// <param name="options">The formatting options providing column header names.</param>
    /// <remarks>
    ///     Emits a header row, an alignment row (<c>| :--- | :--- |</c>, or proportional dash counts
    ///     when <see cref="MarkdownOptions.ColumnWidths"/> is set), and one data row per entry.
    ///     When the entry list is empty, a single <c>| N/A | N/A |</c> row is emitted in place of
    ///     data rows to produce a valid non-empty table.
    ///     Every header and value is written through <see cref="Cell"/>, so it stays on one row with its pipes escaped.
    /// </remarks>
    private static void FormatTable(System.Text.StringBuilder sb, IEnumerable<DictionaryEntry> entries, MarkdownOptions options)
    {
        sb.AppendLine($"| {Cell(options.TermHeader)} | {Cell(options.DefinitionHeader)} |");
        sb.AppendLine(BuildSeparator(options.ColumnWidths, 2));
        var entryList = entries.ToList();
        if (entryList.Count == 0)
        {
            sb.AppendLine("| N/A | N/A |");
        }
        else
        {
            foreach (var entry in entryList)
            {
                sb.AppendLine($"| {Cell(entry.Term)} | {Cell(entry.Definition)} |");
            }
        }
    }

    /// <summary>
    ///     Rejects column widths of zero or less before a table separator is built from them.
    /// </summary>
    /// <remarks>
    ///     The widths are relative weights, so every one must be positive: a zero or negative weight has no meaningful
    ///     share of the table, and weights that total zero would divide by zero when the dash counts are scaled. The
    ///     check runs only for table output, because bullet output ignores the widths.
    /// </remarks>
    /// <param name="options">The formatting options whose <see cref="MarkdownOptions.ColumnWidths"/> are checked.</param>
    /// <exception cref="ArgumentException">Thrown when any configured width is zero or less.</exception>
    private static void ValidatePositiveWidths(MarkdownOptions options)
    {
        var widths = options.ColumnWidths;
        if (widths != null && widths.Any(w => w <= 0))
        {
            var width = widths.First(w => w <= 0);
            throw new ArgumentException(
                $"Column widths must be positive integers, but {width} was given.", nameof(options));
        }
    }

    /// <summary>
    ///     Selects the deprecated-table column widths that apply to the columns actually shown.
    /// </summary>
    /// <param name="widths">The configured widths (3 values) or null.</param>
    /// <param name="showWhere">Whether the Where column is shown.</param>
    /// <returns>
    ///     Null when no widths are configured; all 3 widths when the Where column is shown; otherwise
    ///     the first 2 widths, which <see cref="BuildSeparator"/> rescales over their own total.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when widths are configured but their count is not 3.</exception>
    private static IReadOnlyList<int>? DeprecatedColumnWidths(IReadOnlyList<int>? widths, bool showWhere)
    {
        if (widths == null)
        {
            return null;
        }

        // A deprecated table always has 3 configured weights, even when the Where column is dropped
        if (widths.Count != 3)
        {
            throw new ArgumentException(
                $"Column widths for deprecated tables require exactly 3 values, but {widths.Count} were given.",
                nameof(widths));
        }

        return showWhere ? widths : [widths[0], widths[1]];
    }

    /// <summary>
    ///     Builds the table alignment (separator) row.
    /// </summary>
    /// <remarks>
    ///     Without widths the fixed <c>| :--- |</c> row is returned so the default output is
    ///     unchanged byte for byte. With widths, each column gets a dash count proportional to its
    ///     weight, scaled so the counts total about <see cref="TargetDashes"/>:
    ///     <c>dashes = max(MinimumDashes, round_half_up(weight * TargetDashes / total))</c>, computed
    ///     with 64-bit integer arithmetic so the result is deterministic and cannot overflow. The
    ///     <c>:</c> left-alignment marker is kept on every column, so the row is always a valid pipe
    ///     table separator. For example, weights 25 and 75 give 25 and 75 dashes.
    /// </remarks>
    /// <param name="widths">The positive column weights, or null for the default separator.</param>
    /// <param name="columns">The number of table columns.</param>
    /// <returns>The separator row without a trailing newline.</returns>
    /// <exception cref="ArgumentException">Thrown when widths are given but their count differs from <paramref name="columns"/>.</exception>
    private static string BuildSeparator(IReadOnlyList<int>? widths, int columns)
    {
        // Default: the fixed separator used before column widths existed
        if (widths == null)
        {
            return columns == 3 ? "| :--- | :--- | :--- |" : "| :--- | :--- |";
        }

        if (widths.Count != columns)
        {
            throw new ArgumentException(
                $"Expected {columns} column widths, but {widths.Count} were given.", nameof(widths));
        }

        // Scale each weight to its share of the target, rounding half up, with a minimum per column
        var total = widths.Sum(w => (long)w);
        var sb = new System.Text.StringBuilder("|");
        foreach (var weight in widths)
        {
            var dashes = Math.Max(MinimumDashes, (int)((weight * 2L * TargetDashes + total) / (2L * total)));
            sb.Append(" :").Append('-', dashes).Append(" |");
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Prepares a value for a Markdown table cell: on one line, with every pipe escaped.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The cell text.</returns>
    /// <remarks>
    ///     Line breaks are replaced first (<see cref="OneLine"/>), so a cell never ends its row. Each pipe then becomes
    ///     <c>\|</c>, and a run of backslashes right before it is doubled, because Markdown reads <c>\\</c> as one
    ///     literal backslash: <c>a|b</c> becomes <c>a\|b</c> and <c>a\|b</c> becomes <c>a\\\|b</c>, so the pipe is
    ///     escaped in both and cannot split the cell. Backslashes elsewhere are kept, so existing output does not change.
    ///     The text is escaped in one pass that counts each backslash run once, so the work stays linear in the length
    ///     of the value even for a very long run of backslashes.
    /// </remarks>
    private static string Cell(string value) => EscapePipes(OneLine(value));

    /// <summary>
    ///     Escapes every pipe in a single line of text, doubling the run of backslashes right before each pipe.
    /// </summary>
    /// <param name="text">The text, already on one line.</param>
    /// <returns>The escaped text; the text itself when it holds no pipe.</returns>
    /// <remarks>
    ///     One left-to-right scan: a backslash run is counted, then written doubled followed by <c>\|</c> when a pipe
    ///     comes next, or written unchanged otherwise. Every character is visited once, so the run time is linear.
    /// </remarks>
    private static string EscapePipes(string text)
    {
        if (!text.Contains('|'))
        {
            return text;
        }

        var sb = new System.Text.StringBuilder(text.Length + 16);
        var index = 0;
        while (index < text.Length)
        {
            // Count the run of backslashes (possibly empty) that starts here.
            var runStart = index;
            while (index < text.Length && text[index] == '\\')
            {
                index++;
            }

            var runLength = index - runStart;
            if (index < text.Length && text[index] == '|')
            {
                // A pipe follows: double the run so each backslash stays literal, then escape the pipe.
                sb.Append('\\', runLength * 2).Append(@"\|");
                index++;
            }
            else
            {
                // No pipe follows: keep the run as is, then copy the next character (if any).
                sb.Append('\\', runLength);
                if (index < text.Length)
                {
                    sb.Append(text[index]);
                    index++;
                }
            }
        }

        return sb.ToString();
    }

    /// <summary>
    ///     Replaces each run of white space that contains a line break by one space.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The value on one line; the value itself when it holds no line break.</returns>
    /// <remarks>
    ///     A bullet or a table row is one line of Markdown, so a value with a line break (for example from a YAML
    ///     literal block) would end it early. Joining the lines with one space keeps the words and the entry intact.
    ///     The line breaks are <c>\r\n</c>, <c>\r</c>, <c>\n</c>, U+0085, U+2028 and U+2029. A run at the very start or
    ///     end of the value (such as the final line break a YAML literal block keeps) is removed instead, so no stray
    ///     space is written.
    /// </remarks>
    private static string OneLine(string value) =>
        LineBreakRegex().Replace(value, match => match.Index == 0 || match.Index + match.Length == value.Length ? string.Empty : " ");

    /// <summary>Matches a run of white space that contains at least one line break.</summary>
    [GeneratedRegex(@"\s*[\r\n\u0085\u2028\u2029]\s*")]
    private static partial Regex LineBreakRegex();
}
