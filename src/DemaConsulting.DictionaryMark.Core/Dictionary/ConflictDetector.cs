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
///     Detects conflicting definitions of the same term among dictionary entries loaded from several files.
/// </summary>
/// <remarks>
///     Several glossary files are often merged into one dictionary; this class finds the terms they disagree on before
///     the Markdown is written, so a reader never sees two meanings. All members are static, stateless and
///     thread-safe.
/// </remarks>
public static partial class ConflictDetector
{
    /// <summary>
    ///     Detects conflicts among dictionary entries and, optionally, deprecated entries.
    /// </summary>
    /// <remarks>
    ///     Terms are compared after whitespace normalization (leading and trailing whitespace trimmed, every run of
    ///     internal whitespace collapsed to one space) and case-insensitively, so <c>API  Key</c>, <c> api key</c> and
    ///     <c>API Key</c> are one term; this matches the normalization the YAML loader applies to terms, so entries
    ///     built directly by a caller are compared the same way as loaded ones. A message names the term as written in
    ///     the first entry of its group (by source order). The same term in several places is not a conflict
    ///     when the entries are identical; it is a conflict when any of definition, pos, variants or
    ///     visible differs (definition by ordinal comparison; pos and variants as case-insensitive sets).
    ///     Deprecated entries conflict when use or where differ. A term that is both approved and deprecated is not
    ///     checked here. Each group is put in a total order before comparison, so the first entry and every message are
    ///     the same whatever the input order, even when several entries share a source (or have none): approved entries
    ///     by source, then term, definition, pos, variants and visible; deprecated entries by source, then term, use and
    ///     where (all text by ordinal comparison; pos and variants as their values joined in the order given, false
    ///     before true). The returned messages are sorted by ordinal comparison. Each message is a complete sentence
    ///     that names the term, the fields that differ and both source files, for example
    ///     <c>Conflict: term 'API' differs in definition between /repo/a.yaml and /repo/b.yaml.</c>
    ///     Pure and thread-safe; all state is method-local.
    /// </remarks>
    /// <param name="entries">The approved entries to check, typically the concatenated results of several <see cref="YamlDictionaryLoader.Load(string)"/> calls. Must not be null.</param>
    /// <param name="deprecated">Optional deprecated entries to check among themselves; null means none.</param>
    /// <returns>The sorted conflict messages; empty when there are no conflicts.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="entries"/> is null.</exception>
    public static IReadOnlyList<string> Detect(
        IEnumerable<DictionaryEntry> entries,
        IEnumerable<DeprecatedEntry>? deprecated = null)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(entries);

        var messages = new HashSet<string>(StringComparer.Ordinal);

        // Group approved entries by their normalized term, each group in a total order so the result is stable
        var approvedGroups = entries
            .GroupBy(e => NormalizeTerm(e.Term), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => OrderApproved(g), StringComparer.OrdinalIgnoreCase);

        foreach (var group in approvedGroups.Values)
        {
            DetectApprovedConflicts(group, messages);
        }

        // Group deprecated entries the same way, separately from the approved ones
        var deprecatedGroups = (deprecated ?? [])
            .GroupBy(e => NormalizeTerm(e.Term), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => OrderDeprecated(g), StringComparer.OrdinalIgnoreCase);

        foreach (var group in deprecatedGroups.Values)
        {
            DetectDeprecatedConflicts(group, messages);
        }

        return [.. messages.Order(StringComparer.Ordinal)];
    }

    /// <summary>
    ///     Puts the approved entries of a same-term group in a total order: source, then term, definition, pos,
    ///     variants and visible.
    /// </summary>
    /// <remarks>
    ///     Ordering by source alone would leave entries with the same source (or none) in input order, so the entry
    ///     compared against, and the message, would depend on the order the caller passed; the tie-breakers make every
    ///     field part of the key.
    /// </remarks>
    /// <param name="group">The entries of one term.</param>
    /// <returns>The entries in their total order.</returns>
    private static List<DictionaryEntry> OrderApproved(IEnumerable<DictionaryEntry> group) =>
    [
        .. group
            .OrderBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Term, StringComparer.Ordinal)
            .ThenBy(e => e.Definition, StringComparer.Ordinal)
            .ThenBy(e => string.Join('\n', e.Pos), StringComparer.Ordinal)
            .ThenBy(e => string.Join('\n', e.Variants), StringComparer.Ordinal)
            .ThenBy(e => e.Visible)
    ];

    /// <summary>
    ///     Puts the deprecated entries of a same-term group in a total order: source, then term, use and where.
    /// </summary>
    /// <param name="group">The entries of one term.</param>
    /// <returns>The entries in their total order.</returns>
    private static List<DeprecatedEntry> OrderDeprecated(IEnumerable<DeprecatedEntry> group) =>
    [
        .. group
            .OrderBy(e => e.Source, StringComparer.Ordinal)
            .ThenBy(e => e.Term, StringComparer.Ordinal)
            .ThenBy(e => e.Use, StringComparer.Ordinal)
            .ThenBy(e => e.Where ?? string.Empty, StringComparer.Ordinal)
    ];

    /// <summary>
    ///     Compares every entry of a same-term group with the first one.
    /// </summary>
    private static void DetectApprovedConflicts(List<DictionaryEntry> group, HashSet<string> messages)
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
                messages.Add(
                    $"Conflict: term '{first.Term}' differs in {string.Join(", ", fields)} between {Name(first.Source)} and {Name(other.Source)}.");
            }
        }
    }

    /// <summary>
    ///     Compares every deprecated entry of a same-term group with the first one.
    /// </summary>
    private static void DetectDeprecatedConflicts(List<DeprecatedEntry> group, HashSet<string> messages)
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
                messages.Add(
                    $"Conflict: deprecated term '{first.Term}' differs in {string.Join(", ", fields)} between {Name(first.Source)} and {Name(other.Source)}.");
            }
        }
    }

    /// <summary>
    ///     Renders a source path for a message.
    /// </summary>
    private static string Name(string source) => string.IsNullOrEmpty(source) ? "<unknown>" : source;

    /// <summary>
    ///     Normalizes a term into the key it is grouped by: trimmed, with every run of internal whitespace collapsed
    ///     to one space.
    /// </summary>
    /// <remarks>
    ///     Terms that differ only in spacing name the same concept, so they must be compared as one term; letter case
    ///     is handled by the case-insensitive comparer of the grouping, not here.
    /// </remarks>
    /// <param name="term">The term as stored in the entry.</param>
    /// <returns>The normalized term; the empty string for a null or empty term.</returns>
    private static string NormalizeTerm(string? term) =>
        string.IsNullOrEmpty(term) ? string.Empty : WhitespaceRegex().Replace(term.Trim(), " ");

    /// <summary>Matches runs of whitespace.</summary>
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
