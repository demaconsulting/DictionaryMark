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

namespace DemaConsulting.DictionaryMark.Configuration;

/// <summary>
///     One table job as written in a configuration file's <c>tables</c> sequence.
/// </summary>
/// <remarks>
///     <para>
///         A <see cref="ConfigFile"/> exposes its tables in file order through <see cref="ConfigFile.Tables"/>. The
///         input and output strings are kept exactly as written (not expanded, not rooted, not checked for existence),
///         because they are resolved only when the job runs, so a problem in one job never stops the others.
///         <see cref="TableJob.FromConfigFile"/> turns every table into a runnable <see cref="TableJob"/>.
///     </para>
///     <para>
///         Instances are immutable and therefore thread-safe: <see cref="Inputs"/> keeps its own copy of the list it
///         is given. Record equality compares <see cref="Inputs"/> by content, not by reference.
///     </para>
/// </remarks>
/// <param name="Index">The 1-based position of the table in the <c>tables</c> sequence.</param>
/// <param name="Inputs">
///     The input file paths or glob patterns as written; at least one, each non-empty. They may contain <c>${NAME}</c>
///     environment-variable references unless the file was loaded with environment variables disallowed. Must not be
///     null; the list is copied.
/// </param>
/// <param name="Output">The output file path as written; non-empty.</param>
/// <param name="Settings">The formatting keys given in the table; members that were not given are null.</param>
/// <exception cref="ArgumentNullException">Thrown when <paramref name="Inputs"/> is null.</exception>
public sealed record ConfigTable(int Index, IReadOnlyList<string> Inputs, string Output, FormattingSettings Settings)
{
    /// <summary>The table's own copy of the input patterns.</summary>
    private readonly IReadOnlyList<string> _inputs = CopyInputs(Inputs);

    /// <summary>
    ///     Gets the input file paths or glob patterns as written; a read-only copy of the list given.
    /// </summary>
    public IReadOnlyList<string> Inputs
    {
        get => _inputs;
        init => _inputs = CopyInputs(value);
    }

    /// <summary>
    ///     Determines whether another table has the same index, inputs, output and settings.
    /// </summary>
    /// <remarks>
    ///     <see cref="Inputs"/> is compared by content, so two tables built from equal input lists are equal. Pure and
    ///     thread-safe.
    /// </remarks>
    /// <param name="other">The table to compare with, or null.</param>
    /// <returns>True when <paramref name="other"/> is not null and every member is equal; otherwise false.</returns>
    public bool Equals(ConfigTable? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other is not null
            && Index == other.Index
            && Inputs.SequenceEqual(other.Inputs, StringComparer.Ordinal)
            && Output == other.Output
            && Equals(Settings, other.Settings);
    }

    /// <summary>
    ///     Gets a hash code that is consistent with <see cref="Equals(ConfigTable)"/>.
    /// </summary>
    /// <returns>A hash code combining every member, with <see cref="Inputs"/> hashed by content.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Index);
        hash.Add(Inputs.Count);
        foreach (var input in Inputs)
        {
            hash.Add(input, StringComparer.Ordinal);
        }

        hash.Add(Output, StringComparer.Ordinal);
        hash.Add(Settings);
        return hash.ToHashCode();
    }

    /// <summary>
    ///     Copies an input list into a read-only array the caller cannot change.
    /// </summary>
    /// <param name="inputs">The input patterns given.</param>
    /// <returns>A read-only copy of <paramref name="inputs"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="inputs"/> is null.</exception>
    private static IReadOnlyList<string> CopyInputs(IReadOnlyList<string> inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        return Array.AsReadOnly(inputs.ToArray());
    }
}
