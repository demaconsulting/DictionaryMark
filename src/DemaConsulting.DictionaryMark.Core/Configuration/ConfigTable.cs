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
///         Every table satisfies the invariants a configuration file guarantees, however it was built: the
///         constructor and every <c>with</c> expression validate each member, so a caller can never hold a table
///         with an index below 1, no inputs, a blank input or output, or no settings.
///     </para>
///     <para>
///         Instances are immutable and therefore thread-safe: <see cref="Inputs"/> keeps its own copy of the list it
///         is given. Record equality compares <see cref="Inputs"/> by content, not by reference.
///     </para>
/// </remarks>
/// <param name="Index">The 1-based position of the table in the <c>tables</c> sequence; 1 or greater.</param>
/// <param name="Inputs">
///     The input file paths or glob patterns as written; at least one, each non-null and not blank. They may contain
///     <c>${NAME}</c> environment-variable references unless the file was loaded with environment variables
///     disallowed. Must not be null; the list is copied.
/// </param>
/// <param name="Output">The output file path as written; must not be null or blank.</param>
/// <param name="Settings">
///     The formatting keys given in the table; members that were not given are null. Must not be null (use
///     <see cref="FormattingSettings.Empty"/> for none).
/// </param>
/// <exception cref="ArgumentNullException">
///     Thrown when <paramref name="Inputs"/>, <paramref name="Output"/> or <paramref name="Settings"/> is null.
/// </exception>
/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="Index"/> is less than 1.</exception>
/// <exception cref="ArgumentException">
///     Thrown when <paramref name="Inputs"/> is empty or holds a null or blank entry, or <paramref name="Output"/> is
///     blank.
/// </exception>
public sealed record ConfigTable(int Index, IReadOnlyList<string> Inputs, string Output, FormattingSettings Settings)
{
    /// <summary>The validated 1-based index.</summary>
    private readonly int _index = ValidateIndex(Index);

    /// <summary>The table's own copy of the input patterns.</summary>
    private readonly IReadOnlyList<string> _inputs = CopyInputs(Inputs);

    /// <summary>The validated output path.</summary>
    private readonly string _output = ValidateOutput(Output);

    /// <summary>The validated formatting settings.</summary>
    private readonly FormattingSettings _settings = ValidateSettings(Settings);

    /// <summary>
    ///     Gets the 1-based position of the table in the <c>tables</c> sequence; always 1 or greater.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown on initialization with a value less than 1.</exception>
    public int Index
    {
        get => _index;
        init => _index = ValidateIndex(value);
    }

    /// <summary>
    ///     Gets the input file paths or glob patterns as written; a read-only copy of the list given, never empty, with
    ///     no null or blank entry.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown on initialization with null.</exception>
    /// <exception cref="ArgumentException">Thrown on initialization with an empty list or a null or blank entry.</exception>
    public IReadOnlyList<string> Inputs
    {
        get => _inputs;
        init => _inputs = CopyInputs(value);
    }

    /// <summary>
    ///     Gets the output file path as written; never null or blank.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown on initialization with null.</exception>
    /// <exception cref="ArgumentException">Thrown on initialization with a blank value.</exception>
    public string Output
    {
        get => _output;
        init => _output = ValidateOutput(value);
    }

    /// <summary>
    ///     Gets the formatting keys given in the table; members that were not given are null. Never null.
    /// </summary>
    /// <exception cref="ArgumentNullException">Thrown on initialization with null.</exception>
    public FormattingSettings Settings
    {
        get => _settings;
        init => _settings = ValidateSettings(value);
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
    ///     Requires a table index to be 1 or greater.
    /// </summary>
    /// <param name="index">The index given.</param>
    /// <returns>The index.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is less than 1.</exception>
    private static int ValidateIndex(int index) =>
        index >= 1
            ? index
            : throw new ArgumentOutOfRangeException(nameof(Index), index, "A configuration table index must be 1 or greater.");

    /// <summary>
    ///     Validates an input list and copies it into a read-only array the caller cannot change.
    /// </summary>
    /// <param name="inputs">The input patterns given.</param>
    /// <returns>A read-only copy of <paramref name="inputs"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="inputs"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the list is empty or holds a null or blank entry.</exception>
    private static IReadOnlyList<string> CopyInputs(IReadOnlyList<string> inputs)
    {
        if (inputs is null)
        {
            throw new ArgumentNullException(nameof(Inputs));
        }

        // Copy first, so the checks and the stored list see the same entries
        var copy = inputs.ToArray();
        if (copy.Length == 0)
        {
            throw new ArgumentException("A configuration table requires at least one input.", nameof(Inputs));
        }

        if (copy.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("A configuration table input must not be null or blank.", nameof(Inputs));
        }

        return Array.AsReadOnly(copy);
    }

    /// <summary>
    ///     Requires an output path that is not null or blank.
    /// </summary>
    /// <param name="output">The output path given.</param>
    /// <returns>The output path.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="output"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="output"/> is blank.</exception>
    private static string ValidateOutput(string output)
    {
        if (output is null)
        {
            throw new ArgumentNullException(nameof(Output));
        }

        return string.IsNullOrWhiteSpace(output)
            ? throw new ArgumentException("A configuration table output must not be blank.", nameof(Output))
            : output;
    }

    /// <summary>
    ///     Requires formatting settings that are not null.
    /// </summary>
    /// <param name="settings">The settings given.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
    private static FormattingSettings ValidateSettings(FormattingSettings settings)
    {
        return settings ?? throw new ArgumentNullException(nameof(Settings));
    }
}
