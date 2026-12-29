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

using DemaConsulting.DictionaryMark.Files;

namespace DemaConsulting.DictionaryMark.Utilities;

/// <summary>
///     The input files of a job: a set of full paths that merges two spellings only when they are the same file, and
///     records every merge.
/// </summary>
/// <remarks>
///     <para>
///         <b>Why it exists.</b> A set keyed by path with a case-insensitive comparer silently drops one of two files
///         that differ only in letter case (<c>Terms.yaml</c> and <c>terms.yaml</c>) on a case-sensitive file system,
///         where they are two files. A set with an ordinal comparer would read the same file twice under two spellings
///         on a case-insensitive one. Which of the two a path is cannot be told from the operating system's name (a
///         Linux mount can be case-insensitive, and a macOS volume or a Windows folder case-sensitive), so the file
///         system is asked about the files themselves.
///     </para>
///     <para>
///         <b>Rule.</b> Two paths that are the same text are one input. Two paths that differ only in letter case are
///         one input only when the file system gives both the same stored-case spelling
///         (<see cref="RealPath.GetExactPathName"/>: a case-insensitive folder resolves both to the one entry it
///         stores, a case-sensitive folder keeps each as it is). Anything else is a separate input. The file system is
///         asked only for such a pair, so ordinary inputs cost no file-system access. Every merge of two different
///         spellings is recorded in <see cref="Merged"/>, so a caller can report that an input was not read separately;
///         the same text added twice is not a merge. Not thread-safe.
///     </para>
/// </remarks>
internal sealed class InputFileSet
{
    /// <summary>The spellings added so far, grouped by their text compared ignoring case.</summary>
    private readonly Dictionary<string, List<string>> _spellings = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The merges recorded so far, in the order they were found.</summary>
    private readonly List<MergedInput> _merged = [];

    /// <summary>
    ///     Gets the paths of the set, sorted by ordinal comparison ignoring case, then ordinal so that two files that
    ///     differ only in letter case have a fixed order.
    /// </summary>
    public IReadOnlyList<string> Paths =>
        [.. _spellings.Values.SelectMany(group => group)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ThenBy(path => path, StringComparer.Ordinal)];

    /// <summary>
    ///     Gets every merge of two different spellings of one file, in the order they were found, without repeats.
    /// </summary>
    public IReadOnlyList<MergedInput> Merged => _merged;

    /// <summary>
    ///     Adds a full path, merging it into the input it is the same file as, if any.
    /// </summary>
    /// <remarks>
    ///     Reads the file system, listing the folders of the path, when another spelling of the same text ignoring case
    ///     is already in the set.
    /// </remarks>
    /// <param name="fullPath">The full path of an input file. Must not be null.</param>
    /// <returns>The path the input is kept as: <paramref name="fullPath"/>, or the spelling it was merged into.</returns>
    /// <exception cref="IOException">Thrown when a folder cannot be listed while telling two spellings apart.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when access to a folder is refused in a way the listing cannot skip.</exception>
    public string Add(string fullPath)
    {
        // A name seen for the first time, or the same text again, is never a merge
        if (!_spellings.TryGetValue(fullPath, out var group))
        {
            _spellings[fullPath] = [fullPath];
            return fullPath;
        }

        if (group.Contains(fullPath, StringComparer.Ordinal))
        {
            return fullPath;
        }

        // Another letter case of a name that is already in the set: the same file only when the file system stores
        // both spellings as one entry
        var stored = RealPath.GetExactPathName(fullPath);
        var same = group.Find(kept => string.Equals(RealPath.GetExactPathName(kept), stored, StringComparison.Ordinal));
        if (same != null)
        {
            var merge = new MergedInput(same, fullPath);
            if (!_merged.Contains(merge))
            {
                _merged.Add(merge);
            }

            return same;
        }

        // Two entries that differ only in letter case, as a case-sensitive file system holds them
        group.Add(fullPath);
        return fullPath;
    }
}

/// <summary>
///     Two spellings of one input file that an <see cref="InputFileSet"/> merged.
/// </summary>
/// <param name="Kept">The spelling the input is kept as.</param>
/// <param name="Spelling">The other spelling, which is not kept.</param>
internal readonly record struct MergedInput(string Kept, string Spelling);
