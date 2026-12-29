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
///     Detects conflicts among approved or deprecated dictionary entries.
/// </summary>
public static class ConflictDetector
{
    /// <summary>
    ///     A conflict between two sources: its message, and the parts of it that a caller needs without parsing the
    ///     message.
    /// </summary>
    /// <param name="Message">The conflict message that <see cref="Detect"/> returns.</param>
    /// <param name="Term">The term of the first entry.</param>
    /// <param name="Sources">The first and the other source, in the order the message names them, without an empty source.</param>
    internal readonly record struct Conflict(string Message, string Term, IReadOnlyList<string> Sources);

    /// <summary>
    ///     Detects conflicts among dictionary entries and, optionally, deprecated entries.
    /// </summary>
    /// <remarks>
    ///     Terms are compared case-insensitively. The same term in several places is not a conflict
    ///     when the entries are identical; it is a conflict when any of definition, pos, variants or
    ///     visible differs (definition by ordinal comparison; pos and variants as case-insensitive sets).
    ///     Deprecated entries conflict when use or where differ. Approved-versus-deprecated
    ///     conflicts are not checked here (Ste100Mark enforces them). Entries are ordered
    ///     by source before comparison so the result does not depend on input order, and the returned
    ///     messages are sorted by ordinal comparison. Thread-safe; all state is method-local.
    /// </remarks>
    /// <param name="entries">The approved entries to check. Must not be null.</param>
    /// <param name="deprecated">Optional deprecated entries to check.</param>
    /// <returns>Sorted list of conflict messages (empty if no conflicts).</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> is null.</exception>
    public static IReadOnlyList<string> Detect(
        IEnumerable<DictionaryEntry> entries,
        IEnumerable<DeprecatedEntry>? deprecated = null) =>
        [.. FindConflicts(entries, deprecated).Select(conflict => conflict.Message)];

    /// <summary>
    ///     Finds conflicts among dictionary entries and, optionally, deprecated entries, with the term and sources of
    ///     each.
    /// </summary>
    /// <remarks>
    ///     The one place that finds conflicts: <see cref="Detect"/> returns the messages of these conflicts, so the two
    ///     never differ. Compared and sorted exactly as <see cref="Detect"/> describes. Thread-safe; all state is
    ///     method-local.
    /// </remarks>
    /// <param name="entries">The approved entries to check. Must not be null.</param>
    /// <param name="deprecated">Optional deprecated entries to check.</param>
    /// <returns>The conflicts, sorted by ordinal comparison of their messages (empty if no conflicts).</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> is null.</exception>
    internal static IReadOnlyList<Conflict> FindConflicts(
        IEnumerable<DictionaryEntry> entries,
        IEnumerable<DeprecatedEntry>? deprecated = null)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(entries);

        // Keyed and sorted by message, so the same conflict is reported once
        var messages = new SortedDictionary<string, Conflict>(StringComparer.Ordinal);

        var approvedGroups = entries
            .GroupBy(e => e.Term, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(e => e.Source, StringComparer.Ordinal).ToList(),
                StringComparer.OrdinalIgnoreCase);

        foreach (var group in approvedGroups.Values)
        {
            DetectApprovedConflicts(group, messages);
        }

        var deprecatedGroups = (deprecated ?? [])
            .GroupBy(e => e.Term, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(e => e.Source, StringComparer.Ordinal).ToList(),
                StringComparer.OrdinalIgnoreCase);

        foreach (var group in deprecatedGroups.Values)
        {
            DetectDeprecatedConflicts(group, messages);
        }

        return [.. messages.Values];
    }

    /// <summary>
    ///     Compares every entry of a same-term group with the first one.
    /// </summary>
    private static void DetectApprovedConflicts(List<DictionaryEntry> group, SortedDictionary<string, Conflict> messages)
    {
        var first = group[0];
        foreach (var other in group.Skip(1))
        {
            var fields = new List<string>();
            if (!string.Equals(first.Definition, other.Definition, StringComparison.Ordinal))
            {
                fields.Add("definition");
            }

            if (!first.Pos.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(other.Pos))
            {
                fields.Add("pos");
            }

            if (!first.Variants.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(other.Variants))
            {
                fields.Add("variants");
            }

            if (first.Visible != other.Visible)
            {
                fields.Add("visible");
            }

            if (fields.Count > 0)
            {
                Add(
                    messages,
                    $"Conflict: term '{first.Term}' differs in {string.Join(", ", fields)} between {Name(first.Source)} and {Name(other.Source)}.",
                    first.Term,
                    first.Source,
                    other.Source);
            }
        }
    }

    /// <summary>
    ///     Compares every deprecated entry of a same-term group with the first one.
    /// </summary>
    private static void DetectDeprecatedConflicts(List<DeprecatedEntry> group, SortedDictionary<string, Conflict> messages)
    {
        var first = group[0];
        foreach (var other in group.Skip(1))
        {
            var fields = new List<string>();
            if (!string.Equals(first.Use, other.Use, StringComparison.Ordinal))
            {
                fields.Add("use");
            }

            if (!string.Equals(first.Where ?? string.Empty, other.Where ?? string.Empty, StringComparison.Ordinal))
            {
                fields.Add("where");
            }

            if (fields.Count > 0)
            {
                Add(
                    messages,
                    $"Conflict: deprecated term '{first.Term}' differs in {string.Join(", ", fields)} between {Name(first.Source)} and {Name(other.Source)}.",
                    first.Term,
                    first.Source,
                    other.Source);
            }
        }
    }

    /// <summary>
    ///     Adds a conflict, unless the same message is already there.
    /// </summary>
    private static void Add(
        SortedDictionary<string, Conflict> messages, string message, string term, string first, string other) =>
        messages.TryAdd(
            message,
            new Conflict(message, term, [.. new[] { first, other }.Where(source => !string.IsNullOrEmpty(source))]));

    /// <summary>
    ///     Renders a source path for a message.
    /// </summary>
    private static string Name(string source) => string.IsNullOrEmpty(source) ? "<unknown>" : source;
}
